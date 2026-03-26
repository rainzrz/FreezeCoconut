using System;

/// <summary>
/// Fachada estática para leitura de memória.
/// Delega para o RpmProvider (stealth).
/// </summary>
public static class MemoryReader
{
    private static RpmProvider _provider;

    public static RpmProvider Provider => _provider;
    public static bool IsAttached => _provider?.IsAttached == true;
    public static IntPtr ClientBase => _provider?.ClientBase ?? IntPtr.Zero;

    // Offset da ViewMatrix (atualizado automaticamente via OffsetUpdater)
    public static long ViewMatrixOffset => OffsetUpdater.dwViewMatrix;

    public static bool Attach()
    {
        if (_provider == null)
            _provider = new RpmProvider();

        return _provider.Attach();
    }

    public static void Detach()
    {
        _provider?.Detach();
    }

    public static Matrix4x4 ReadViewMatrix()
    {
        if (!IsAttached) return Identity();

        IntPtr addr = IntPtr.Add(ClientBase, (int)ViewMatrixOffset);
        var buffer = new byte[64];

        if (!_provider.ReadMemory(addr, buffer, 64))
            return Identity();

        var m = new Matrix4x4();
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
                m[row, col] = BitConverter.ToSingle(buffer, (row * 4 + col) * 4);

        return m;
    }

    public static float ReadFloat(long offset)
    {
        var buf = new byte[4];
        _provider?.ReadMemory(IntPtr.Add(ClientBase, (int)offset), buf, 4);
        return BitConverter.ToSingle(buf, 0);
    }

    public static Vector3 ReadVector3(long offset)
    {
        var buf = new byte[12];
        _provider?.ReadMemory(IntPtr.Add(ClientBase, (int)offset), buf, 12);
        return new Vector3(
            BitConverter.ToSingle(buf, 0),
            BitConverter.ToSingle(buf, 4),
            BitConverter.ToSingle(buf, 8));
    }

    private static Matrix4x4 Identity()
    {
        var m = new Matrix4x4();
        m[0, 0] = 1f; m[1, 1] = 1f; m[2, 2] = 1f; m[3, 3] = 1f;
        return m;
    }
}
