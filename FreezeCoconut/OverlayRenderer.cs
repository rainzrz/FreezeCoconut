using System;
using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.Mathematics.Interop;

public static class OverlayRenderer
{
    // ── WorldToScreen ──
    public static bool WorldToScreen(
        Vector3 worldPos, Matrix4x4 viewMatrix,
        int screenWidth, int screenHeight, out RawVector2 screenPos)
    {
        screenPos = default;
        float w = viewMatrix[3, 0] * worldPos.X + viewMatrix[3, 1] * worldPos.Y
                + viewMatrix[3, 2] * worldPos.Z + viewMatrix[3, 3];
        if (w < 0.001f) return false;

        float x = viewMatrix[0, 0] * worldPos.X + viewMatrix[0, 1] * worldPos.Y
                + viewMatrix[0, 2] * worldPos.Z + viewMatrix[0, 3];
        float y = viewMatrix[1, 0] * worldPos.X + viewMatrix[1, 1] * worldPos.Y
                + viewMatrix[1, 2] * worldPos.Z + viewMatrix[1, 3];

        screenPos = new RawVector2(
            (screenWidth / 2f) * (1f + x / w),
            (screenHeight / 2f) * (1f - y / w));
        return true;
    }

    // ── Draw full player ESP ──
    public static bool DrawPlayer(
        DirectXOverlay overlay,
        Vector3        headPos,
        Matrix4x4      viewMatrix,
        RawColor4      color,
        float          radius,
        MarkerType     marker,
        string         name,
        int            health,
        float          distance)
    {
        if (!WorldToScreen(headPos, viewMatrix, overlay.ScreenW, overlay.ScreenH, out var sp))
            return false;

        var rt = overlay.RenderTarget;

        // ── Marker ──
        DrawMarker(rt, sp, color, radius, marker, overlay.OutlineBrush);

        // Info y offset (abaixo do marcador)
        float infoY = sp.Y + radius + 4f;

        // ── HP Bar ──
        if (Settings.ShowHpBar && health > 0)
        {
            float barW = Math.Max(radius * 4f, 30f);
            float barH = 4f;
            float barX = sp.X - barW / 2f;

            // Background
            using var bgBrush = new SolidColorBrush(rt, new RawColor4(0f, 0f, 0f, 0.6f));
            rt.FillRectangle(new RawRectangleF(barX, infoY, barX + barW, infoY + barH), bgBrush);

            // HP fill
            float hpPct = Math.Clamp(health / 100f, 0f, 1f);
            // Green to red gradient based on HP
            float r = hpPct < 0.5f ? 1f : 1f - (hpPct - 0.5f) * 2f;
            float g = hpPct > 0.5f ? 1f : hpPct * 2f;
            using var hpBrush = new SolidColorBrush(rt, new RawColor4(r, g, 0.1f, Settings.Opacity));
            rt.FillRectangle(new RawRectangleF(barX, infoY, barX + barW * hpPct, infoY + barH), hpBrush);

            // Border
            using var borderBrush = new SolidColorBrush(rt, new RawColor4(0f, 0f, 0f, 0.4f));
            rt.DrawRectangle(new RawRectangleF(barX, infoY, barX + barW, infoY + barH), borderBrush, 0.8f);

            infoY += barH + 2f;
        }

        // ── Name ──
        if (Settings.ShowName && !string.IsNullOrEmpty(name))
        {
            var rect = new RawRectangleF(sp.X - 60f, infoY, sp.X + 60f, infoY + 14f);
            using var nameBrush = new SolidColorBrush(rt, new RawColor4(1f, 1f, 1f, Settings.Opacity));
            rt.DrawText(name, overlay.TextFormat, rect, nameBrush);
            infoY += 14f;
        }

        // ── Distance ──
        if (Settings.ShowDistance && distance > 0f)
        {
            string distText = $"{distance:F0}m";
            var rect = new RawRectangleF(sp.X - 30f, infoY, sp.X + 30f, infoY + 14f);
            using var distBrush = new SolidColorBrush(rt, new RawColor4(0.7f, 0.7f, 0.7f, Settings.Opacity * 0.8f));
            rt.DrawText(distText, overlay.TextFormat, rect, distBrush);
        }

        return true;
    }

    // ── Marker shapes ──
    private static void DrawMarker(RenderTarget rt, RawVector2 pos, RawColor4 color,
        float radius, MarkerType type, SolidColorBrush outline)
    {
        using var brush = new SolidColorBrush(rt, color);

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
                rt.DrawLine(new RawVector2(pos.X - cr, pos.Y), new RawVector2(pos.X + cr, pos.Y), brush, thick);
                rt.DrawLine(new RawVector2(pos.X, pos.Y - cr), new RawVector2(pos.X, pos.Y + cr), brush, thick);
                // Outline
                rt.DrawLine(new RawVector2(pos.X - cr, pos.Y), new RawVector2(pos.X + cr, pos.Y), outline, thick + 1.5f);
                rt.DrawLine(new RawVector2(pos.X, pos.Y - cr), new RawVector2(pos.X, pos.Y + cr), outline, thick + 1.5f);
                // Redraw color on top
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
                var rect = new RawRectangleF(pos.X - sr, pos.Y - sr, pos.X + sr, pos.Y + sr);
                rt.FillRectangle(rect, brush);
                rt.DrawRectangle(rect, outline, 1.2f);
                break;
        }
    }

    // ── Legacy methods for compatibility ──
    public static void DrawDot(DirectXOverlay overlay, RawVector2 screenPos,
        RawColor4? color = null, float radius = 5f, string label = null)
    {
        var rt = overlay.RenderTarget;
        var fill = color.HasValue ? new SolidColorBrush(rt, color.Value) : overlay.DotBrush;
        bool owned = color.HasValue;
        var ellipse = new Ellipse(screenPos, radius, radius);
        rt.FillEllipse(ellipse, fill);
        rt.DrawEllipse(ellipse, overlay.OutlineBrush, 1.2f);
        if (owned) fill.Dispose();
        if (label != null)
        {
            var rect = new RawRectangleF(screenPos.X + radius + 3f, screenPos.Y - radius,
                screenPos.X + radius + 200f, screenPos.Y + radius + 4f);
            rt.DrawText(label, overlay.TextFormat, rect, overlay.LabelBrush);
        }
    }

    public static bool DrawWorldDot(DirectXOverlay overlay, Vector3 worldPos, Matrix4x4 viewMatrix,
        RawColor4? dotColor = null, float dotRadius = 5f, string label = null)
    {
        if (!WorldToScreen(worldPos, viewMatrix, overlay.ScreenW, overlay.ScreenH, out var sp))
            return false;
        DrawDot(overlay, sp, dotColor, dotRadius, label);
        return true;
    }

    public static void DrawTracer(DirectXOverlay overlay, RawVector2 from, RawVector2 to,
        RawColor4? color = null, float thickness = 1.5f, bool capDots = true)
    {
        var rt = overlay.RenderTarget;
        var brush = color.HasValue ? new SolidColorBrush(rt, color.Value) : overlay.TracerBrush;
        bool owned = color.HasValue;
        rt.DrawLine(from, to, brush, thickness);
        if (capDots)
        {
            rt.FillEllipse(new Ellipse(from, 2.5f, 2.5f), brush);
            rt.FillEllipse(new Ellipse(to, 3.5f, 3.5f), brush);
        }
        if (owned) brush.Dispose();
    }

    public static void DrawTracerFromCamera(DirectXOverlay overlay, RawVector2 targetScreenPos,
        RawColor4? color = null, float thickness = 1.5f)
    {
        DrawTracer(overlay, overlay.ScreenCenter, targetScreenPos, color, thickness);
    }

    public static bool DrawWorldPoint(DirectXOverlay overlay, Vector3 worldPos, Matrix4x4 viewMatrix,
        RawColor4? dotColor = null, RawColor4? lineColor = null,
        float dotRadius = 5f, float lineThick = 1.5f, string label = null)
    {
        if (!WorldToScreen(worldPos, viewMatrix, overlay.ScreenW, overlay.ScreenH, out var sp))
            return false;
        DrawTracerFromCamera(overlay, sp, lineColor);
        DrawDot(overlay, sp, dotColor, dotRadius, label);
        return true;
    }

    private static SolidColorBrush TempBrush(RenderTarget rt, RawColor4 color)
        => new SolidColorBrush(rt, color);

    // ── Skeleton ──
    // Desenha linhas entre os bones projetados na tela
    public static void DrawSkeleton(
        DirectXOverlay overlay,
        Vector3[] bones,
        Matrix4x4 viewMatrix,
        RawColor4 color)
    {
        if (bones == null) return;
        var rt = overlay.RenderTarget;
        using var brush = new SolidColorBrush(rt, color);

        void Line(int a, int b)
        {
            if (a >= bones.Length || b >= bones.Length) return;
            if (!WorldToScreen(bones[a], viewMatrix, overlay.ScreenW, overlay.ScreenH, out var sa)) return;
            if (!WorldToScreen(bones[b], viewMatrix, overlay.ScreenW, overlay.ScreenH, out var sb)) return;
            rt.DrawLine(sa, sb, brush, 1.2f);
        }

        // Coluna vertebral
        Line(EntityReader.BoneIndex.Head,     EntityReader.BoneIndex.Neck);
        Line(EntityReader.BoneIndex.Neck,     EntityReader.BoneIndex.SpineTop);
        Line(EntityReader.BoneIndex.SpineTop, EntityReader.BoneIndex.SpineMid);
        Line(EntityReader.BoneIndex.SpineMid, EntityReader.BoneIndex.Pelvis);

        // Braço esquerdo
        Line(EntityReader.BoneIndex.SpineTop,  EntityReader.BoneIndex.ShoulderL);
        Line(EntityReader.BoneIndex.ShoulderL, EntityReader.BoneIndex.ElbowL);
        Line(EntityReader.BoneIndex.ElbowL,    EntityReader.BoneIndex.HandL);

        // Braço direito
        Line(EntityReader.BoneIndex.SpineTop,  EntityReader.BoneIndex.ShoulderR);
        Line(EntityReader.BoneIndex.ShoulderR, EntityReader.BoneIndex.ElbowR);
        Line(EntityReader.BoneIndex.ElbowR,    EntityReader.BoneIndex.HandR);

        // Perna esquerda
        Line(EntityReader.BoneIndex.Pelvis, EntityReader.BoneIndex.HipL);
        Line(EntityReader.BoneIndex.HipL,   EntityReader.BoneIndex.KneeL);
        Line(EntityReader.BoneIndex.KneeL,  EntityReader.BoneIndex.FootL);

        // Perna direita
        Line(EntityReader.BoneIndex.Pelvis, EntityReader.BoneIndex.HipR);
        Line(EntityReader.BoneIndex.HipR,   EntityReader.BoneIndex.KneeR);
        Line(EntityReader.BoneIndex.KneeR,  EntityReader.BoneIndex.FootR);
    }

    // ── Radar 2D ──
    // Desenha um mini-mapa no canto inferior direito com a posição dos inimigos
    public static void DrawRadar(
        DirectXOverlay overlay,
        Vector3 localPos,
        System.Collections.Generic.List<EntityReader.PlayerInfo> players,
        int localTeam)
    {
        var rt = overlay.RenderTarget;
        float size   = Settings.RadarSize;
        float scale  = Settings.RadarScale;
        float margin = 16f;
        float rx = overlay.ScreenW - size - margin;
        float ry = overlay.ScreenH - size - margin;

        // Fundo
        using var bgBrush = new SolidColorBrush(rt, new RawColor4(0f, 0f, 0f, 0.55f));
        rt.FillRectangle(new RawRectangleF(rx, ry, rx + size, ry + size), bgBrush);

        // Borda
        using var borderBrush = new SolidColorBrush(rt, new RawColor4(0.2f, 0.8f, 0.4f, 0.7f));
        rt.DrawRectangle(new RawRectangleF(rx, ry, rx + size, ry + size), borderBrush, 1f);

        // Ponto do jogador local (centro)
        float cx = rx + size / 2f;
        float cy = ry + size / 2f;
        using var selfBrush = new SolidColorBrush(rt, new RawColor4(0.2f, 1f, 0.4f, 1f));
        rt.FillEllipse(new Ellipse(new RawVector2(cx, cy), 4f, 4f), selfBrush);

        // Players
        foreach (var p in players)
        {
            bool isEnemy = p.Team != localTeam;
            float dx =  (p.Origin.X - localPos.X) * scale;
            float dy = -(p.Origin.Y - localPos.Y) * scale; // Y invertido na tela

            float px = cx + dx;
            float py = cy + dy;

            // Clamp dentro do radar
            px = Math.Clamp(px, rx + 3f, rx + size - 3f);
            py = Math.Clamp(py, ry + 3f, ry + size - 3f);

            var dotColor = isEnemy ? Settings.EnemyColor : Settings.AllyColor;
            using var dotBrush = new SolidColorBrush(rt, dotColor);
            rt.FillEllipse(new Ellipse(new RawVector2(px, py), 3.5f, 3.5f), dotBrush);
        }
    }
}
