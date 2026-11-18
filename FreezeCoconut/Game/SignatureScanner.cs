using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;

namespace FreezeCoconut.Game;

/// <summary>
/// Assinaturas no formato do a2x/cs2-dumper e busca numa imagem PE disposta por RVA
/// (byte[] onde o índice = RVA). Puro: não lê memória, testável com o arquivo em disco.
///
/// Tokens: <c>hh</c> byte literal · <c>?</c> byte qualquer · <c>${'}</c> disp32 RIP-relativo
/// cujo ALVO é o resultado · <c>${}</c> disp32 só para casar · <c>[N]</c> N bytes quaisquer ·
/// <c>u4</c> inteiro de 4 bytes capturado como valor.
/// </summary>
public sealed class Signature
{
    private enum CaptureKind { RipTarget, Value }

    public string Text { get; }
    private readonly byte[] _bytes;
    private readonly bool[] _mask;          // true = byte precisa casar
    private readonly int _captureOffset;
    private readonly CaptureKind _captureKind;
    private readonly int _anchorOffset;     // início do maior trecho literal (para IndexOf)
    private readonly byte[] _anchor;

    public int Length => _bytes.Length;

    public Signature(string text)
    {
        Text = text;
        var bytes = new List<byte>();
        var mask = new List<bool>();
        int captureOffset = -1;
        var captureKind = CaptureKind.RipTarget;
        string s = text.Replace(" ", "");
        int i = 0;
        while (i < s.Length)
        {
            if (s.AsSpan(i).StartsWith("${'}"))
            {
                SetCapture(bytes.Count, CaptureKind.RipTarget);
                AddWild(bytes, mask, 4);
                i += 4;
            }
            else if (s.AsSpan(i).StartsWith("${}"))
            {
                AddWild(bytes, mask, 4);
                i += 3;
            }
            else if (s[i] == '[')
            {
                int end = s.IndexOf(']', i);
                if (end < 0) throw new FormatException($"'[' sem ']' em {text}");
                AddWild(bytes, mask, int.Parse(s.AsSpan(i + 1, end - i - 1), CultureInfo.InvariantCulture));
                i = end + 1;
            }
            else if (s[i] == 'u' && i + 1 < s.Length && s[i + 1] == '4')
            {
                SetCapture(bytes.Count, CaptureKind.Value);
                AddWild(bytes, mask, 4);
                i += 2;
            }
            else if (s[i] == '?')
            {
                AddWild(bytes, mask, 1);
                i += 1;
            }
            else
            {
                if (i + 1 >= s.Length) throw new FormatException($"byte incompleto em {text}");
                bytes.Add(byte.Parse(s.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                mask.Add(true);
                i += 2;
            }
        }
        if (captureOffset < 0) throw new FormatException($"assinatura sem captura: {text}");
        _captureOffset = captureOffset;
        _captureKind = captureKind;

        _bytes = bytes.ToArray();
        _mask = mask.ToArray();

        // Âncora = maior sequência de bytes literais consecutivos.
        int bestStart = 0, bestLen = 0;
        for (int a = 0; a < _mask.Length;)
        {
            if (!_mask[a]) { a++; continue; }
            int b = a;
            while (b < _mask.Length && _mask[b]) b++;
            if (b - a > bestLen) { bestStart = a; bestLen = b - a; }
            a = b;
        }
        if (bestLen == 0) throw new FormatException($"assinatura sem bytes literais: {text}");
        _anchorOffset = bestStart;
        _anchor = _bytes.AsSpan(bestStart, bestLen).ToArray();

        void SetCapture(int at, CaptureKind kind)
        {
            if (captureOffset >= 0) throw new FormatException($"mais de uma captura em {text}");
            captureOffset = at;
            captureKind = kind;
        }
    }

    private static void AddWild(List<byte> bytes, List<bool> mask, int n)
    {
        for (int k = 0; k < n; k++) { bytes.Add(0); mask.Add(false); }
    }

    /// <summary>
    /// Procura em <paramref name="image"/>[start, end) (índices = RVA). Para cada ocorrência
    /// devolve o valor capturado: RVA do alvo (para <c>${'}</c>) ou o inteiro lido (para <c>u4</c>).
    /// </summary>
    public List<long> Scan(byte[] image, int start, int end, int maxHits = 8)
    {
        var hits = new List<long>();
        end = Math.Min(end, image.Length);
        int pos = start + _anchorOffset;
        while (hits.Count < maxHits && pos < end)
        {
            int rel = image.AsSpan(pos, end - pos).IndexOf(_anchor);
            if (rel < 0) break;
            int anchorAt = pos + rel;
            int matchAt = anchorAt - _anchorOffset;
            pos = anchorAt + 1;
            if (matchAt < start || matchAt + _bytes.Length > end) continue;
            if (!Matches(image, matchAt)) continue;

            int cap = matchAt + _captureOffset;
            int raw = BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(cap, 4));
            hits.Add(_captureKind == CaptureKind.RipTarget
                ? (long)cap + 4 + raw      // RIP aponta para o fim do campo disp32
                : (uint)raw);
        }
        return hits;
    }

    private bool Matches(byte[] image, int at)
    {
        for (int k = 0; k < _bytes.Length; k++)
            if (_mask[k] && image[at + k] != _bytes[k]) return false;
        return true;
    }
}

/// <summary>Seções de um PE64 lidas dos cabeçalhos (layout de memória).</summary>
public readonly record struct PeSection(string Name, int VirtualAddress, int VirtualSize, uint Characteristics)
{
    public const uint MemExecute = 0x20000000;
    public const uint MemWrite = 0x80000000;
    public bool IsExecutable => (Characteristics & MemExecute) != 0;
    public bool IsWritableData => (Characteristics & MemWrite) != 0 && !IsExecutable;
    public bool ContainsRva(long rva) => rva >= VirtualAddress && rva < (long)VirtualAddress + VirtualSize;
}

public static class PeHeaders
{
    /// <summary>
    /// Lê SizeOfImage e as seções a partir dos primeiros bytes do módulo (cabeçalhos).
    /// Retorna false se não for um PE64 x64 válido.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> headers, out int sizeOfImage, out List<PeSection> sections)
    {
        sizeOfImage = 0;
        sections = new List<PeSection>();
        if (headers.Length < 0x400 || headers[0] != (byte)'M' || headers[1] != (byte)'Z') return false;

        int e = BinaryPrimitives.ReadInt32LittleEndian(headers[0x3C..]);
        if (e <= 0 || e + 0x108 > headers.Length) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(headers[e..]) != 0x00004550) return false;      // "PE\0\0"
        if (BinaryPrimitives.ReadUInt16LittleEndian(headers[(e + 4)..]) != 0x8664) return false;     // AMD64
        int nsec = BinaryPrimitives.ReadUInt16LittleEndian(headers[(e + 6)..]);
        int optSize = BinaryPrimitives.ReadUInt16LittleEndian(headers[(e + 20)..]);
        int opt = e + 24;
        if (BinaryPrimitives.ReadUInt16LittleEndian(headers[opt..]) != 0x20B) return false;          // PE32+
        sizeOfImage = BinaryPrimitives.ReadInt32LittleEndian(headers[(opt + 56)..]);
        if (nsec is <= 0 or > 96 || sizeOfImage <= 0) return false;

        int sh = opt + optSize;
        if (sh + nsec * 40 > headers.Length) return false;
        for (int i = 0; i < nsec; i++)
        {
            var h = headers.Slice(sh + i * 40, 40);
            string name = System.Text.Encoding.ASCII.GetString(h[..8]).TrimEnd('\0');
            int vsize = BinaryPrimitives.ReadInt32LittleEndian(h[8..]);
            int va = BinaryPrimitives.ReadInt32LittleEndian(h[12..]);
            uint ch = BinaryPrimitives.ReadUInt32LittleEndian(h[36..]);
            if (va < 0 || vsize < 0 || (long)va + vsize > sizeOfImage) return false;
            sections.Add(new PeSection(name, va, vsize, ch));
        }
        return true;
    }
}
