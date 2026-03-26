using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

/// <summary>
/// Provider RPM com técnicas anti-detecção:
/// - Permissões mínimas (só PROCESS_VM_READ)
/// - Handle aberto apenas com VM_READ (sem QUERY_INFORMATION)
/// </summary>
public sealed class RpmProvider : IDataProvider
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(
        IntPtr hProcess, IntPtr lpBase, byte[] buf, int size, out int read);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    private const uint PROCESS_VM_READ = 0x0010;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    private IntPtr _handle;
    private IntPtr _clientBase;
    private int _pid;

    public string Name => "RPM (Stealth)";
    public bool IsAttached => _handle != IntPtr.Zero;
    public IntPtr ClientBase => _clientBase;
    public int ProcessId => _pid;

    public bool Attach()
    {
        var procs = Process.GetProcessesByName("cs2");
        if (procs.Length == 0)
        {
            Console.WriteLine("[RPM] cs2.exe nao encontrado.");
            return false;
        }

        var proc = procs[0];
        _pid = proc.Id;

        // Pega module base com permissão limitada
        IntPtr tmpHandle = OpenProcess(PROCESS_VM_READ | PROCESS_QUERY_LIMITED_INFORMATION, false, _pid);
        if (tmpHandle == IntPtr.Zero)
        {
            Console.WriteLine($"[RPM] OpenProcess falhou. Execute como admin. Erro: {Marshal.GetLastWin32Error()}");
            return false;
        }

        _clientBase = GetModuleBase(proc, "client.dll");
        CloseHandle(tmpHandle);

        if (_clientBase == IntPtr.Zero)
        {
            Console.WriteLine("[RPM] client.dll nao encontrada.");
            return false;
        }

        // Handle de leitura com permissão mínima
        _handle = OpenProcess(PROCESS_VM_READ, false, _pid);
        if (_handle == IntPtr.Zero)
        {
            Console.WriteLine($"[RPM] OpenProcess (read) falhou. Erro: {Marshal.GetLastWin32Error()}");
            return false;
        }

        Console.WriteLine($"[RPM] Conectado PID {_pid}, client.dll=0x{_clientBase:X}");
        return true;
    }

    public void Detach()
    {
        if (_handle != IntPtr.Zero)
        {
            CloseHandle(_handle);
            _handle = IntPtr.Zero;
            _clientBase = IntPtr.Zero;
            _pid = -1;
        }
    }

    public bool ReadMemory(IntPtr address, byte[] buffer, int size)
    {
        if (_handle == IntPtr.Zero) return false;
        return ReadProcessMemory(_handle, address, buffer, size, out int read) && read == size;
    }

    public void Dispose() => Detach();

    private static IntPtr GetModuleBase(Process proc, string moduleName)
    {
        try
        {
            foreach (ProcessModule mod in proc.Modules)
                if (mod.ModuleName.Equals(moduleName, StringComparison.OrdinalIgnoreCase))
                    return mod.BaseAddress;
        }
        catch { }
        return IntPtr.Zero;
    }
}
