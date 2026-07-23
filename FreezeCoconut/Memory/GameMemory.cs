using System;
using System.Numerics;
using FreezeCoconut.Core;
using FreezeCoconut.Game;

namespace FreezeCoconut.Memory;

/// <summary>
/// Fachada de leitura de memória do jogo. Instância injetável (não mais estática),
/// encapsula um IDataProvider e expõe leituras de alto nível (ViewMatrix).
/// </summary>
public sealed class GameMemory : IDisposable
{
    private readonly IDataProvider _provider;

    public GameMemory(IDataProvider provider) => _provider = provider;

    public IDataProvider Provider => _provider;
    public bool IsAttached => _provider.IsAttached;
    public IntPtr ClientBase => _provider.ClientBase;

    public bool Attach() => _provider.Attach();
    public void Detach() => _provider.Detach();

    public Matrix4x4 ReadViewMatrix()
    {
        if (!IsAttached) return Matrix4x4.Identity;

        IntPtr addr = IntPtr.Add(ClientBase, (int)OffsetUpdater.dwViewMatrix);
        var buffer = new byte[64];
        if (!_provider.ReadMemory(addr, buffer, 64))
            return Matrix4x4.Identity;

        return MathUtil.ReadMatrix(buffer);
    }

    public void Dispose() => _provider.Dispose();
}
