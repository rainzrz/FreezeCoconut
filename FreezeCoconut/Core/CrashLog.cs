using System;
using System.IO;

namespace FreezeCoconut;

/// <summary>
/// Grava exceções não tratadas em crash.log ao lado do executável, para que
/// falhas nunca sejam silenciosas.
/// </summary>
public static class CrashLog
{
    private static readonly string Path =
        System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");

    public static void Write(string origem, Exception? ex)
    {
        try
        {
            string msg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {origem}\n{ex}\n\n";
            File.AppendAllText(Path, msg);
        }
        catch { }
    }
}
