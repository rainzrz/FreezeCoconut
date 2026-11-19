using System;
using System.Numerics;

namespace FreezeCoconut.Memory;

/// <summary>
/// Abstrai a leitura de memória do processo alvo. Permite trocar a implementação
/// (RPM/ReadProcessMemory, driver kernel, etc.) sem afetar as camadas superiores.
/// </summary>
public interface IDataProvider : IDisposable
{
    string Name { get; }
    bool IsAttached { get; }
    IntPtr ClientBase { get; }
    int ProcessId { get; }

    bool Attach();
    void Detach();

    bool ReadMemory(IntPtr address, byte[] buffer, int size);

    // ── Helpers tipados (default interface methods) ──
    IntPtr ReadPtr(IntPtr address)
    {
        var buf = new byte[8];
        if (!ReadMemory(address, buf, 8)) return IntPtr.Zero;
        return (IntPtr)BitConverter.ToInt64(buf, 0);
    }

    int ReadInt32(IntPtr address)
    {
        var buf = new byte[4];
        if (!ReadMemory(address, buf, 4)) return 0;
        return BitConverter.ToInt32(buf, 0);
    }

    float ReadFloat(IntPtr address)
    {
        var buf = new byte[4];
        if (!ReadMemory(address, buf, 4)) return 0f;
        return BitConverter.ToSingle(buf, 0);
    }

    ushort ReadUInt16(IntPtr address)
    {
        var buf = new byte[2];
        if (!ReadMemory(address, buf, 2)) return 0;
        return BitConverter.ToUInt16(buf, 0);
    }

    byte ReadByte(IntPtr address)
    {
        var buf = new byte[1];
        if (!ReadMemory(address, buf, 1)) return 0;
        return buf[0];
    }

    /// <summary>Leitura com resultado explícito (distingue falha de um zero real).</summary>
    bool TryReadUInt64(IntPtr address, out ulong value)
    {
        var buf = new byte[8];
        bool ok = ReadMemory(address, buf, 8);
        value = ok ? BitConverter.ToUInt64(buf, 0) : 0;
        return ok;
    }

    bool ReadBool(IntPtr address) => ReadByte(address) != 0;

    Vector3 ReadVector3(IntPtr address)
    {
        var buf = new byte[12];
        if (!ReadMemory(address, buf, 12)) return Vector3.Zero;
        return new Vector3(
            BitConverter.ToSingle(buf, 0),
            BitConverter.ToSingle(buf, 4),
            BitConverter.ToSingle(buf, 8));
    }

    string ReadString(IntPtr address, int maxLen = 128)
    {
        var buf = new byte[maxLen];
        if (!ReadMemory(address, buf, maxLen)) return string.Empty;
        int len = Array.IndexOf(buf, (byte)0);
        return len > 0 ? System.Text.Encoding.UTF8.GetString(buf, 0, len) : string.Empty;
    }
}
