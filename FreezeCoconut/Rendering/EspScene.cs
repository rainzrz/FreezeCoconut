using System;
using System.Numerics;
using FreezeCoconut.Core;
using FreezeCoconut.Game;
using FreezeCoconut.State;
using SharpDX.Direct2D1;
using SharpDX.Mathematics.Interop;

namespace FreezeCoconut.Rendering;

/// <summary>
/// Cena ESP: desenha marcadores, barra de HP, nome, distância e esqueleto para
/// cada jogador. Stateless quanto a configuração — recebe GameSnapshot e Settings.
/// </summary>
public sealed class EspScene : IOverlayScene
{
    public void Draw(OverlayWindow overlay, GameSnapshot snapshot, OverlaySettings settings)
    {
        if (!settings.ShowOverlay) return;

        var local = snapshot.LocalPlayerPos;

        foreach (var p in snapshot.Players)
        {
            bool isEnemy = p.Team != snapshot.LocalTeam;
            if (isEnemy && !settings.ShowEnemies) continue;
            if (!isEnemy && !settings.ShowAllies) continue;

            var color = isEnemy ? settings.EnemyColor : settings.AllyColor;

            float dist = Vector3.Distance(p.Origin, local) / 39.37f;
            bool inRange = dist >= settings.VisDistMin && dist <= settings.VisDistMax;
            if (!inRange) continue;

            if (settings.ShowBox)
                DrawBox(overlay, p, settings.BoxColor, settings.BoxStyle, snapshot.ViewMatrix);

            if (settings.ShowMarker)
                DrawPlayer(overlay, p, color, settings, dist, snapshot.ViewMatrix);

            if (settings.ShowSkeleton && p.Bones != null && !IsLocalPlayer(p.Origin, local))
                DrawSkeleton(overlay, p.Bones, snapshot.ViewMatrix, settings.SkeletonColor);
        }
    }

    private static bool IsLocalPlayer(Vector3 origin, Vector3 local)
        => Math.Abs(origin.X - local.X) < 0.1f
        && Math.Abs(origin.Y - local.Y) < 0.1f
        && Math.Abs(origin.Z - local.Z) < 0.1f;

    private void DrawPlayer(OverlayWindow overlay, PlayerSnapshot p, RawColor4 color, OverlaySettings s, float dist, Matrix4x4 view)
    {
        if (!MathUtil.WorldToScreen(p.HeadPos, view, overlay.ScreenW, overlay.ScreenH, out var sp2))
            return;
        var sp = new RawVector2(sp2.X, sp2.Y);
        var rt = overlay.RenderTarget;
        var res = overlay.Resources;
        var outline = res.Brush(new RawColor4(0f, 0f, 0f, 0.8f));

        DrawMarker(rt, res, sp, color, s.DotRadius, s.Marker, outline);

        float infoY = sp.Y + s.DotRadius + 4f;

        if (s.ShowHpBar && p.Health > 0)
        {
            float barW = Math.Max(s.DotRadius * 4f, 30f);
            float barH = 4f;
            float barX = sp.X - barW / 2f;

            rt.FillRectangle(new RawRectangleF(barX, infoY, barX + barW, infoY + barH),
                res.Brush(new RawColor4(0f, 0f, 0f, 0.6f)));

            float hpPct = Math.Clamp(p.Health / 100f, 0f, 1f);
            float r = hpPct < 0.5f ? 1f : 1f - (hpPct - 0.5f) * 2f;
            float g = hpPct > 0.5f ? 1f : hpPct * 2f;
            rt.FillRectangle(new RawRectangleF(barX, infoY, barX + barW * hpPct, infoY + barH),
                res.Brush(new RawColor4(r, g, 0.1f, s.Opacity)));

            rt.DrawRectangle(new RawRectangleF(barX, infoY, barX + barW, infoY + barH),
                res.Brush(new RawColor4(0f, 0f, 0f, 0.4f)), 0.8f);

            infoY += barH + 2f;
        }

        if (s.ShowName && !string.IsNullOrEmpty(p.Name))
        {
            var rect = new RawRectangleF(sp.X - 60f, infoY, sp.X + 60f, infoY + 14f);
            rt.DrawText(p.Name, res.TextFormat, rect, res.Brush(new RawColor4(1f, 1f, 1f, s.Opacity)));
            infoY += 14f;
        }

        if (s.ShowDistance && dist > 0f)
        {
            var rect = new RawRectangleF(sp.X - 30f, infoY, sp.X + 30f, infoY + 14f);
            rt.DrawText($"{dist:F0}m", res.TextFormat, rect,
                res.Brush(new RawColor4(0.7f, 0.7f, 0.7f, s.Opacity * 0.8f)));
        }
    }

    private void DrawBox(OverlayWindow overlay, PlayerSnapshot p, RawColor4 color, BoxStyle style, Matrix4x4 view)
    {
        // Base = pés (origin), topo = cabeça + folga. Projeta ambos.
        var feet = p.Origin;
        var head = new Vector3(p.Origin.X, p.Origin.Y, p.HeadPos.Z + 12f);
        if (!MathUtil.WorldToScreen(feet, view, overlay.ScreenW, overlay.ScreenH, out var sFeet)) return;
        if (!MathUtil.WorldToScreen(head, view, overlay.ScreenW, overlay.ScreenH, out var sHead)) return;

        float height = MathF.Abs(sFeet.Y - sHead.Y);
        if (height < 2f) return;
        float width = height * 0.42f; // proporção humanoide aproximada
        float top = MathF.Min(sHead.Y, sFeet.Y);
        float cx = (sHead.X + sFeet.X) / 2f;
        float left = cx - width / 2f;
        float right = cx + width / 2f;
        float bottom = top + height;

        var rt = overlay.RenderTarget;
        var res = overlay.Resources;
        var brush = res.Brush(color);
        var outline = res.Brush(new RawColor4(0f, 0f, 0f, 0.85f));
        var rect = new RawRectangleF(left, top, right, bottom);

        switch (style)
        {
            case BoxStyle.Filled:
                var fill = res.Brush(new RawColor4(color.R, color.G, color.B, 0.22f));
                rt.FillRectangle(rect, fill);
                rt.DrawRectangle(rect, outline, 2.5f);
                rt.DrawRectangle(rect, brush, 1.2f);
                break;

            case BoxStyle.Corners:
                float len = MathF.Max(width * 0.28f, 4f);
                // outline preto por baixo + cor por cima, nos 4 cantos
                DrawCorners(rt, left, top, right, bottom, len, outline, 3f);
                DrawCorners(rt, left, top, right, bottom, len, brush, 1.4f);
                break;

            case BoxStyle.Outline:
            default:
                rt.DrawRectangle(rect, outline, 2.5f);
                rt.DrawRectangle(rect, brush, 1.2f);
                break;
        }
    }

    private static void DrawCorners(WindowRenderTarget rt, float l, float t, float r, float b,
        float len, SolidColorBrush brush, float thick)
    {
        // Superior-esquerdo
        rt.DrawLine(new RawVector2(l, t), new RawVector2(l + len, t), brush, thick);
        rt.DrawLine(new RawVector2(l, t), new RawVector2(l, t + len), brush, thick);
        // Superior-direito
        rt.DrawLine(new RawVector2(r, t), new RawVector2(r - len, t), brush, thick);
        rt.DrawLine(new RawVector2(r, t), new RawVector2(r, t + len), brush, thick);
        // Inferior-esquerdo
        rt.DrawLine(new RawVector2(l, b), new RawVector2(l + len, b), brush, thick);
        rt.DrawLine(new RawVector2(l, b), new RawVector2(l, b - len), brush, thick);
        // Inferior-direito
        rt.DrawLine(new RawVector2(r, b), new RawVector2(r - len, b), brush, thick);
        rt.DrawLine(new RawVector2(r, b), new RawVector2(r, b - len), brush, thick);
    }

    private void DrawMarker(WindowRenderTarget rt, D2DResources res, RawVector2 pos,
        RawColor4 color, float radius, MarkerType type, SolidColorBrush outline)
    {
        var brush = res.Brush(color);
        switch (type)
        {
            case MarkerType.Circle:
                var ellipse = new Ellipse(pos, radius, radius);
                rt.FillEllipse(ellipse, brush);
                rt.DrawEllipse(ellipse, outline, 1.2f);
                break;
            case MarkerType.Cross:
                float cr = radius * 0.9f;
                float thick = Math.Max(radius * 0.35f, 1.5f);
                rt.DrawLine(new RawVector2(pos.X - cr, pos.Y), new RawVector2(pos.X + cr, pos.Y), outline, thick + 1.5f);
                rt.DrawLine(new RawVector2(pos.X, pos.Y - cr), new RawVector2(pos.X, pos.Y + cr), outline, thick + 1.5f);
                rt.DrawLine(new RawVector2(pos.X - cr, pos.Y), new RawVector2(pos.X + cr, pos.Y), brush, thick);
                rt.DrawLine(new RawVector2(pos.X, pos.Y - cr), new RawVector2(pos.X, pos.Y + cr), brush, thick);
                break;
            case MarkerType.Diamond:
                float dr = radius;
                using (var geo = new PathGeometry(rt.Factory))
                {
                    var sink = geo.Open();
                    sink.BeginFigure(new RawVector2(pos.X, pos.Y - dr), FigureBegin.Filled);
                    sink.AddLine(new RawVector2(pos.X + dr, pos.Y));
                    sink.AddLine(new RawVector2(pos.X, pos.Y + dr));
                    sink.AddLine(new RawVector2(pos.X - dr, pos.Y));
                    sink.EndFigure(FigureEnd.Closed);
                    sink.Close();
                    rt.FillGeometry(geo, brush);
                    rt.DrawGeometry(geo, outline, 1.2f);
                }
                break;
            case MarkerType.Square:
                float sr = radius * 0.8f;
                var srect = new RawRectangleF(pos.X - sr, pos.Y - sr, pos.X + sr, pos.Y + sr);
                rt.FillRectangle(srect, brush);
                rt.DrawRectangle(srect, outline, 1.2f);
                break;
        }
    }

    private void DrawSkeleton(OverlayWindow overlay, Vector3[] bones, Matrix4x4 view, RawColor4 color)
    {
        var rt = overlay.RenderTarget;
        var brush = overlay.Resources.Brush(color);

        void Line(int a, int b)
        {
            if (a >= bones.Length || b >= bones.Length) return;
            if (float.IsNaN(bones[a].X) || float.IsNaN(bones[b].X)) return;
            if (!MathUtil.WorldToScreen(bones[a], view, overlay.ScreenW, overlay.ScreenH, out var sa)) return;
            if (!MathUtil.WorldToScreen(bones[b], view, overlay.ScreenW, overlay.ScreenH, out var sb)) return;
            rt.DrawLine(new RawVector2(sa.X, sa.Y), new RawVector2(sb.X, sb.Y), brush, 1.2f);
        }

        Line(EntityReader.BoneIndex.Head, EntityReader.BoneIndex.Neck);
        Line(EntityReader.BoneIndex.Neck, EntityReader.BoneIndex.SpineTop);
        Line(EntityReader.BoneIndex.SpineTop, EntityReader.BoneIndex.SpineMid);
        Line(EntityReader.BoneIndex.SpineMid, EntityReader.BoneIndex.Pelvis);

        Line(EntityReader.BoneIndex.SpineTop, EntityReader.BoneIndex.ShoulderL);
        Line(EntityReader.BoneIndex.ShoulderL, EntityReader.BoneIndex.ElbowL);
        Line(EntityReader.BoneIndex.ElbowL, EntityReader.BoneIndex.HandL);

        Line(EntityReader.BoneIndex.SpineTop, EntityReader.BoneIndex.ShoulderR);
        Line(EntityReader.BoneIndex.ShoulderR, EntityReader.BoneIndex.ElbowR);
        Line(EntityReader.BoneIndex.ElbowR, EntityReader.BoneIndex.HandR);

        Line(EntityReader.BoneIndex.Pelvis, EntityReader.BoneIndex.HipL);
        Line(EntityReader.BoneIndex.HipL, EntityReader.BoneIndex.KneeL);
        Line(EntityReader.BoneIndex.KneeL, EntityReader.BoneIndex.FootL);

        Line(EntityReader.BoneIndex.Pelvis, EntityReader.BoneIndex.HipR);
        Line(EntityReader.BoneIndex.HipR, EntityReader.BoneIndex.KneeR);
        Line(EntityReader.BoneIndex.KneeR, EntityReader.BoneIndex.FootR);
    }
}
