using System;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using FreezeCoconut.Core;
using FreezeCoconut.Game;
using FreezeCoconut.State;

namespace FreezeCoconut.Services;

/// <summary>
/// Mira assistida externa: escolhe o alvo dentro do FOV e move o mouse com SendInput
/// (movimento relativo). Ângulos e posição da câmera vêm só da ViewMatrix (AimMath),
/// então não depende de offsets de view angles. Chamado pelo OverlayHost a cada frame.
/// Não compensa recoil (aim punch não é lido).
/// </summary>
public sealed class AimAssistService
{
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr FindWindow(string? cls, string? title);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, [In] INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public MOUSEINPUT mi; // x64: união alinhada em 8
    }

    private const uint INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const float StickyMargin = 1.5f;   // alvo travado sai só com 1.5× o FOV
    private const int MaxCountsPerStep = 400;   // limita um passo (leitura ruim não vira giro de 180°)

    // Bones usados por região (índices de EntityReader.BoneIndex).
    private static readonly (HitboxRegion Region, int Bone)[] Regions =
    {
        (HitboxRegion.Head, EntityReader.BoneIndex.Head),
        (HitboxRegion.Neck, EntityReader.BoneIndex.Neck),
        (HitboxRegion.Chest, EntityReader.BoneIndex.SpineTop),
        (HitboxRegion.Stomach, EntityReader.BoneIndex.SpineMid),
        (HitboxRegion.Pelvis, EntityReader.BoneIndex.Pelvis),
    };

    private readonly OverlaySettings _s;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _last;
    private int _lockedIndex = -1;
    private Vector2 _remainder;
    private IntPtr _gameHwnd;
    private double _hwndCheckedAt = -10;
    private bool _diagLogged;

    public Action<string>? Log;

    /// <summary>FOV (graus) a desenhar no círculo: o do alvo atual, ou o base sem alvo.</summary>
    public float DisplayFov { get; private set; }

    /// <summary>Índice do alvo travado nesta frame, -1 sem alvo (para destacar no ESP).</summary>
    public int TargetIndex => _lockedIndex;

    public AimAssistService(OverlaySettings settings)
    {
        _s = settings;
        DisplayFov = settings.AimFov;
    }

    public void Update(GameSnapshot snap)
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Clamp(now - _last, 0.0, 0.05);
        _last = now;

        var s = _s;
        DisplayFov = s.AimFovCurve ? s.AimFovFar : s.AimFov;

        if (!s.AimEnabled || !snap.IsAttached || s.AimKey <= 0 || s.AimKey > 0xFE) { Reset(); return; }
        if ((GetAsyncKeyState(s.AimKey) & 0x8000) == 0) { Reset(); return; }
        if (!GameHasFocus(now)) { Reset(); return; }
        if (!AimMath.TryCamera(snap.ViewMatrix, out var eye, out var fwd)) { Reset(); return; }

        if (!_diagLogged)
        {
            _diagLogged = true;
            LogDiag(snap);
        }

        int bestIdx = -1;
        float bestAng = float.MaxValue;
        Vector3 bestPoint = default;
        float bestFov = DisplayFov;
        bool lockedStillValid = false;
        Vector3 lockedPoint = default;
        float lockedFov = 0f;

        foreach (var p in snap.Players)
        {
            if (p.IsLocal || !p.IsAlive || p.Health <= 0 || p.Team == snap.LocalTeam) continue;
            if (p.Bones == null) continue; // sem bones não há ponto de mira confiável
            if (s.AimVisibleOnly && !IsVisible(p, snap.LocalIndex)) continue;

            if (!PickPoint(p, eye, fwd, out var point, out float ang)) continue;

            float distM = Vector3.Distance(eye, point) / AimMath.UnitsPerMeter;
            float fov = AimMath.EffectiveFov(s.AimFov, s.AimDynamicFov, s.AimFovCurve, s.AimFovNear, s.AimFovFar, distM);

            if (s.AimSticky && p.Index == _lockedIndex && ang <= fov * StickyMargin)
            {
                lockedStillValid = true;
                lockedPoint = point;
                lockedFov = fov;
            }

            if (ang <= fov && ang < bestAng)
            {
                bestAng = ang;
                bestIdx = p.Index;
                bestPoint = point;
                bestFov = fov;
            }
        }

        Vector3 aimPoint;
        if (lockedStillValid)
        {
            aimPoint = lockedPoint;
            DisplayFov = lockedFov;
        }
        else if (bestIdx >= 0)
        {
            if (bestIdx != _lockedIndex) _remainder = Vector2.Zero;
            _lockedIndex = bestIdx;
            aimPoint = bestPoint;
            DisplayFov = bestFov;
        }
        else
        {
            Reset();
            return;
        }

        var (dYaw, dPitch) = AimMath.Delta(eye, fwd, aimPoint);
        float k = AimMath.SmoothFactor(dt, s.AimSmooth);
        var counts = AimMath.MouseCounts(dYaw * k, dPitch * k, s.AimSensitivity) + _remainder;

        int ix = (int)MathF.Truncate(counts.X);
        int iy = (int)MathF.Truncate(counts.Y);
        _remainder = new Vector2(counts.X - ix, counts.Y - iy);
        ix = Math.Clamp(ix, -MaxCountsPerStep, MaxCountsPerStep);
        iy = Math.Clamp(iy, -MaxCountsPerStep, MaxCountsPerStep);
        if (ix != 0 || iy != 0) MoveMouse(ix, iy);
    }

    private bool PickPoint(PlayerSnapshot p, Vector3 eye, Vector3 fwd, out Vector3 point, out float angle)
    {
        point = default;
        angle = float.MaxValue;
        var bones = p.Bones!;

        int mask = _s.AimHitbox switch
        {
            AimHitbox.Head => (int)HitboxRegion.Head,
            AimHitbox.Neck => (int)HitboxRegion.Neck,
            AimHitbox.Chest => (int)HitboxRegion.Chest,
            AimHitbox.Stomach => (int)HitboxRegion.Stomach,
            AimHitbox.Pelvis => (int)HitboxRegion.Pelvis,
            _ => _s.AimHitboxMask,
        };
        if (mask == 0) mask = (int)HitboxRegion.Head;

        foreach (var (region, bone) in Regions)
        {
            if ((mask & (int)region) == 0 || bone >= bones.Length) continue;
            var b = bones[bone];
            if (!float.IsFinite(b.X)) continue; // bone marcado inválido (NaN) pelo EntityReader
            float a = AimMath.AngleTo(eye, fwd, b);
            if (a < angle)
            {
                angle = a;
                point = b;
            }
        }
        return angle < 180f;
    }

    private static bool IsVisible(PlayerSnapshot p, int localIndex)
    {
        if (!p.SpottedValid) return false;
        int bit = localIndex - OffsetUpdater.SPOTTED_BIT_BASE;
        if (bit < 0 || bit > 63) return false;
        return ((p.SpottedMask >> bit) & 1UL) != 0;
    }

    private bool GameHasFocus(double now)
    {
        if (now - _hwndCheckedAt > 1.0 || _gameHwnd == IntPtr.Zero)
        {
            _gameHwnd = FindWindow(null, "Counter-Strike 2");
            _hwndCheckedAt = now;
        }
        return _gameHwnd != IntPtr.Zero && GetForegroundWindow() == _gameHwnd;
    }

    private void Reset()
    {
        _lockedIndex = -1;
        _remainder = Vector2.Zero;
    }

    private static void MoveMouse(int dx, int dy)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = MOUSEEVENTF_MOVE },
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    private void LogDiag(GameSnapshot snap)
    {
        if (Log == null) return;
        Log($"Mira DIAG: indiceLocal={snap.LocalIndex} spottedState=0x{OffsetUpdater.m_entitySpottedState:X} spottedByMask=+0x{OffsetUpdater.m_bSpottedByMask:X} (bit = indice - {OffsetUpdater.SPOTTED_BIT_BASE})");
        int n = 0;
        foreach (var p in snap.Players)
        {
            if (p.IsLocal || p.Team == snap.LocalTeam) continue;
            Log($"Mira DIAG: inimigo #{p.Index} '{p.Name}' mask=0x{p.SpottedMask:X16} lido={p.SpottedValid} bones={(p.Bones != null)}");
            if (++n >= 5) break;
        }
    }
}
