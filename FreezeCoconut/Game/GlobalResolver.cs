using System;
using System.Collections.Generic;
using FreezeCoconut.Memory;

namespace FreezeCoconut.Game;

/// <summary>
/// Resolve os globais do client.dll por assinatura sobre o módulo carregado no processo,
/// para não depender do JSON publicado (que fica para trás a cada patch).
/// Assinaturas: a2x/cs2-dumper src/analysis/offsets.rs (commit 6fe30c6d7c). Na build
/// 2000946 cada uma casa 1 vez — ver docs/re/offsets-verificados.md.
/// </summary>
public static class GlobalResolver
{
    private sealed record Target(string Name, Signature Sig, Action<long> Apply);

    private static readonly Target[] Targets =
    {
        new("dwEntityList",            new Signature("48890d${'} e9${} cc"),                      v => OffsetUpdater.dwEntityList = v),
        new("dwLocalPlayerController", new Signature("488b05${'} 4189be"),                        v => OffsetUpdater.dwLocalPlayerController = v),
        new("dwViewMatrix",            new Signature("488d0d${'} 48c1e006"),                      v => OffsetUpdater.dwViewMatrix = v),
        new("dwGlobalVars",            new Signature("488915${'} 488942"),                        v => OffsetUpdater.dwGlobalVars = v),
        new("dwPlantedC4",             new Signature("488b05${'} 4532c0 4885c0 74? 443880"),      v => OffsetUpdater.dwPlantedC4 = v),
    };

    private const int HeaderBytes = 0x1000;
    private const int ChunkBytes = 1 << 20;
    private const int MaxImageBytes = 256 << 20;

    /// <summary>
    /// Lê o client.dll do processo, resolve as assinaturas e aplica as que passarem na
    /// validação. Retorna quantas foram aplicadas. Falhas mantêm o valor atual (JSON/cache).
    /// </summary>
    public static int Resolve(IDataProvider prov, Action<string> log)
    {
        if (!prov.IsAttached || prov.ClientBase == IntPtr.Zero) return 0;
        long baseAddr = (long)prov.ClientBase;

        var headers = new byte[HeaderBytes];
        if (!prov.ReadMemory(prov.ClientBase, headers, headers.Length))
        {
            log("Assinaturas: falha ao ler cabeçalhos do client.dll");
            return 0;
        }
        if (!PeHeaders.TryParse(headers, out int sizeOfImage, out var sections) || sizeOfImage > MaxImageBytes)
        {
            log("Assinaturas: client.dll em memória não é um PE64 válido");
            return 0;
        }

        // Imagem indexada por RVA: só as seções executáveis são lidas (é onde as assinaturas moram).
        var image = new byte[sizeOfImage];
        var codeRanges = new List<(int Start, int End)>();
        int failedChunks = 0;
        foreach (var s in sections)
        {
            if (!s.IsExecutable) continue;
            int end = s.VirtualAddress + s.VirtualSize;
            for (int at = s.VirtualAddress; at < end; at += ChunkBytes)
            {
                int n = Math.Min(ChunkBytes, end - at);
                var chunk = new byte[n];
                if (prov.ReadMemory((IntPtr)(baseAddr + at), chunk, n))
                    Buffer.BlockCopy(chunk, 0, image, at, n);
                else
                    failedChunks++; // fica zerado: não casa literais, só reduz cobertura
            }
            codeRanges.Add((s.VirtualAddress, end));
        }
        if (codeRanges.Count == 0)
        {
            log("Assinaturas: nenhuma seção executável no client.dll");
            return 0;
        }
        if (failedChunks > 0) log($"Assinaturas: {failedChunks} bloco(s) de 1 MB ilegíveis no .text");

        int applied = 0;
        foreach (var t in Targets)
        {
            var hits = new List<long>();
            foreach (var (start, end) in codeRanges) hits.AddRange(t.Sig.Scan(image, start, end));

            if (hits.Count != 1)
            {
                log($"Assinatura {t.Name}: {hits.Count} ocorrência(s) — mantendo 0x{CurrentValue(t.Name):X} (JSON/cache)");
                continue;
            }
            long rva = hits[0];
            bool inData = sections.Exists(s => s.IsWritableData && s.ContainsRva(rva));
            if (!inData)
            {
                log($"Assinatura {t.Name}: alvo 0x{rva:X} fora de seção de dados — mantendo 0x{CurrentValue(t.Name):X}");
                continue;
            }

            long before = CurrentValue(t.Name);
            t.Apply(rva);
            applied++;
            log(before == rva
                ? $"{t.Name}=0x{rva:X} (assinatura confirma o JSON)"
                : $"{t.Name}=0x{rva:X} (assinatura; JSON tinha 0x{before:X})");
        }
        return applied;
    }

    private static long CurrentValue(string name) => name switch
    {
        "dwEntityList" => OffsetUpdater.dwEntityList,
        "dwLocalPlayerController" => OffsetUpdater.dwLocalPlayerController,
        "dwViewMatrix" => OffsetUpdater.dwViewMatrix,
        "dwGlobalVars" => OffsetUpdater.dwGlobalVars,
        "dwPlantedC4" => OffsetUpdater.dwPlantedC4,
        _ => 0,
    };
}
