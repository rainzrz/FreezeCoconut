using System;

/// <summary>
/// Interface que abstrai a leitura de memória do processo alvo.
/// Permite trocar entre RPM (ReadProcessMemory), driver kernel, etc.
/// </summary>
public interface IDataProvider : IDisposable
{
    string Name { get; }
    bool IsAttached { get; }

    bool Attach();
    void Detach();

    // Leitura genérica de memória do processo
    bool ReadMemory(IntPtr address, byte[] buffer, int size);

    // Helpers tipados (implementação padrão)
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

    byte ReadByte(IntPtr address)
    {
        var buf = new byte[1];
        if (!ReadMemory(address, buf, 1)) return 0;
        return buf[0];
    }

    bool ReadBool(IntPtr address)
    {
        return ReadByte(address) != 0;
    }

    Vector3 ReadVector3(IntPtr address)
    {
        var buf = new byte[12];
        if (!ReadMemory(address, buf, 12)) return new Vector3(0, 0, 0);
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

    // Info do processo (base de client.dll, handle, pid)
    IntPtr ClientBase { get; }
    int ProcessId { get; }
}
