using System;
using System.Numerics;

namespace FreezeCoconut.Core;

/// <summary>
/// Utilitários matemáticos compartilhados. Usa System.Numerics em vez de
/// structs Vector3/Matrix4x4 escritos à mão.
/// </summary>
public static class MathUtil
{
    private const float RadToDeg = 180f / MathF.PI;

    /// <summary>
    /// Matriz identidade (fallback quando a leitura da ViewMatrix falha).
    /// </summary>
    public static Matrix4x4 Identity => Matrix4x4.Identity;

    /// <summary>
    /// Projeta um ponto do mundo para coordenadas de tela usando a ViewMatrix
    /// (row-major, como lida da memória do CS2).
    /// </summary>
    public static bool WorldToScreen(
        Vector3 world, Matrix4x4 m, int screenW, int screenH, out Vector2 screen)
    {
        screen = default;

        // Linha 4 (w). System.Numerics.Matrix4x4 é M{row}{col}, 1-based.
        float w = m.M41 * world.X + m.M42 * world.Y + m.M43 * world.Z + m.M44;
        if (w < 0.001f) return false;

        float x = m.M11 * world.X + m.M12 * world.Y + m.M13 * world.Z + m.M14;
        float y = m.M21 * world.X + m.M22 * world.Y + m.M23 * world.Z + m.M24;

        screen = new Vector2(
            (screenW / 2f) * (1f + x / w),
            (screenH / 2f) * (1f - y / w));
        return true;
    }

    /// <summary>
    /// Lê uma ViewMatrix (16 floats, row-major) de um buffer de 64 bytes.
    /// </summary>
    public static Matrix4x4 ReadMatrix(byte[] buffer)
    {
        if (buffer.Length < 64) return Matrix4x4.Identity;
        var f = new float[16];
        for (int i = 0; i < 16; i++)
            f[i] = BitConverter.ToSingle(buffer, i * 4);
        return new Matrix4x4(
            f[0],  f[1],  f[2],  f[3],
            f[4],  f[5],  f[6],  f[7],
            f[8],  f[9],  f[10], f[11],
            f[12], f[13], f[14], f[15]);
    }
}
