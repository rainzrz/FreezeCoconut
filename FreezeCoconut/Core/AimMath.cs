using System;
using System.Numerics;

namespace FreezeCoconut.Core;

/// <summary>
/// Matemática pura da mira assistida (testável sem o jogo).
/// Mundo Source 2: Z para cima, unidades de jogo (39.37 u = 1 m), ângulos em graus.
/// A ViewMatrix é a world→clip row-major lida do client.dll (mesma do WorldToScreen):
/// clip.x = linha1·p, clip.y = linha2·p, clip.w = linha4·p.
/// </summary>
public static class AimMath
{
    public const float UnitsPerMeter = 39.37f;

    /// <summary>
    /// Graus por count de mouse com sensitivity 1 (m_yaw / m_pitch do CS2).
    /// ASSUMIDO: valor padrão das convars; se o usuário mudou m_yaw/m_pitch a escala erra.
    /// </summary>
    public const float DegreesPerCount = 0.022f;

    // Distâncias do FOV dinâmico / curva near-far (escolha de projeto, não dado do jogo).
    public const float DynamicRefMeters = 10f;
    public const float CurveNearMeters = 5f;
    public const float CurveFarMeters = 40f;

    /// <summary>
    /// Recupera a posição da câmera e a direção para a frente a partir da world→clip.
    /// O olho é o único ponto com clip.x = clip.y = clip.w = 0; a frente é o gradiente de w.
    /// </summary>
    public static bool TryCamera(Matrix4x4 m, out Vector3 eye, out Vector3 forward)
    {
        eye = default;
        forward = default;

        var r0 = new Vector3(m.M11, m.M12, m.M13);
        var r1 = new Vector3(m.M21, m.M22, m.M23);
        var r3 = new Vector3(m.M41, m.M42, m.M43);
        float b0 = -m.M14, b1 = -m.M24, b2 = -m.M44;

        var c12 = Vector3.Cross(r1, r3);
        float det = Vector3.Dot(r0, c12);
        if (!float.IsFinite(det) || MathF.Abs(det) < 1e-9f) return false;

        eye = (b0 * c12 + b1 * Vector3.Cross(r3, r0) + b2 * Vector3.Cross(r0, r1)) / det;

        float len = r3.Length();
        if (!float.IsFinite(len) || len < 1e-9f) return false;
        forward = r3 / len;

        return IsFinite(eye) && MathF.Abs(eye.X) < 65536f && MathF.Abs(eye.Y) < 65536f && MathF.Abs(eye.Z) < 65536f;
    }

    /// <summary>(pitch para cima, yaw) em graus. Yaw cresce no sentido anti-horário visto de cima (+X → +Y).</summary>
    public static (float PitchUp, float Yaw) Angles(Vector3 dir)
    {
        float yaw = MathF.Atan2(dir.Y, dir.X) * (180f / MathF.PI);
        float pitch = MathF.Atan2(dir.Z, MathF.Sqrt(dir.X * dir.X + dir.Y * dir.Y)) * (180f / MathF.PI);
        return (pitch, yaw);
    }

    public static float WrapDegrees(float a)
    {
        a %= 360f;
        if (a > 180f) a -= 360f;
        else if (a < -180f) a += 360f;
        return a;
    }

    /// <summary>Quanto girar (yaw, pitch para cima) para a frente apontar para target.</summary>
    public static (float DYaw, float DPitch) Delta(Vector3 eye, Vector3 forward, Vector3 target)
    {
        var cur = Angles(forward);
        var want = Angles(target - eye);
        return (WrapDegrees(want.Yaw - cur.Yaw), want.PitchUp - cur.PitchUp);
    }

    /// <summary>Ângulo (graus) entre a frente da câmera e a direção até target.</summary>
    public static float AngleTo(Vector3 eye, Vector3 forward, Vector3 target)
    {
        var d = target - eye;
        float len = d.Length();
        if (len < 1e-3f) return 180f;
        float c = Math.Clamp(Vector3.Dot(forward, d / len), -1f, 1f);
        return MathF.Acos(c) * (180f / MathF.PI);
    }

    /// <summary>
    /// Counts de mouse (dx, dy) para girar dYaw/dPitch. Mouse para a direita reduz o yaw;
    /// mouse para baixo (dy &gt; 0) abaixa a mira.
    /// </summary>
    public static Vector2 MouseCounts(float dYaw, float dPitch, float sensitivity)
    {
        float k = sensitivity * DegreesPerCount;
        if (k <= 0f) return Vector2.Zero;
        return new Vector2(-dYaw / k, -dPitch / k);
    }

    /// <summary>Fração do erro corrigida neste passo (suavização exponencial por tempo).</summary>
    public static float SmoothFactor(float dt, float tau)
    {
        if (tau <= 0f) return 1f;
        if (dt <= 0f) return 0f;
        return 1f - MathF.Exp(-dt / tau);
    }

    /// <summary>FOV efetivo (graus) para um alvo a distMeters.</summary>
    public static float EffectiveFov(float baseFov, bool dynamic, bool curve, float fovNear, float fovFar, float distMeters)
    {
        if (curve)
        {
            float t = Math.Clamp((distMeters - CurveNearMeters) / (CurveFarMeters - CurveNearMeters), 0f, 1f);
            return fovNear + (fovFar - fovNear) * t;
        }
        if (dynamic)
        {
            float d = MathF.Max(distMeters, 0.5f);
            return baseFov * Math.Clamp(DynamicRefMeters / d, 0.5f, 3f);
        }
        return baseFov;
    }

    /// <summary>
    /// Raio em pixels de um cone de fovDeg em volta do centro da tela: projeta um ponto
    /// a fovDeg da frente da câmera, no plano horizontal da visão.
    /// </summary>
    public static bool FovRadiusPx(Matrix4x4 m, float fovDeg, int w, int h, out float radius)
    {
        radius = 0f;
        if (!TryCamera(m, out var eye, out var fwd)) return false;
        var right = Vector3.Cross(fwd, Vector3.UnitZ);
        if (right.LengthSquared() < 1e-6f) right = Vector3.UnitY; // olhando reto para cima/baixo
        right = Vector3.Normalize(right);

        float a = Math.Clamp(fovDeg, 0f, 80f) * (MathF.PI / 180f);
        var p = eye + (fwd * MathF.Cos(a) + right * MathF.Sin(a)) * 100f;
        if (!MathUtil.WorldToScreen(p, m, w, h, out var sp)) return false;
        radius = Vector2.Distance(sp, new Vector2(w / 2f, h / 2f));
        return float.IsFinite(radius);
    }

    private static bool IsFinite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
