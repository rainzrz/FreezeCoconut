using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public sealed class ControlPanel : Form
{
    // ── Win32 para drag ──
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 2;

    // ── Paleta neon/futurista ──
    private static readonly Color BgMain       = Color.FromArgb(8,  10,  18);
    private static readonly Color BgCard       = Color.FromArgb(12, 15,  26);
    private static readonly Color BgCardBorder = Color.FromArgb(0,  180, 255);
    private static readonly Color BgRow        = Color.FromArgb(16, 20,  34);
    private static readonly Color BgRowHover   = Color.FromArgb(20, 30,  55);
    private static readonly Color NeonBlue     = Color.FromArgb(0,  200, 255);
    private static readonly Color NeonPurple   = Color.FromArgb(110, 60, 255);
    private static readonly Color NeonGreen    = Color.FromArgb(0,  255, 160);
    private static readonly Color NeonRed      = Color.FromArgb(255, 60,  80);
    private static readonly Color Accent       = Color.FromArgb(0,  180, 255);
    private static readonly Color AccentDim    = Color.FromArgb(30,  80, 120);
    private static readonly Color TextWhite    = Color.FromArgb(220, 235, 255);
    private static readonly Color TextGray     = Color.FromArgb(90,  110, 150);
    private static readonly Color TextDark     = Color.FromArgb(45,  55,  80);
    private static readonly Color Border       = Color.FromArgb(25,  35,  60);
    private static readonly Color SepColor     = Color.FromArgb(0,   80, 120);

    private static readonly Color[] PreviewColors =
    {
        Color.FromArgb(255, 60,  80),
        Color.FromArgb(0,   255, 160),
        Color.FromArgb(0,   200, 255),
        Color.FromArgb(255, 230, 50),
        Color.FromArgb(255, 130, 30),
        Color.FromArgb(255, 60,  200),
        Color.FromArgb(220, 235, 255),
        Color.FromArgb(140, 70,  255),
    };

    private const int W      = 480;
    private const int RADIUS = 18;

    // ── Log ──
    private readonly System.Collections.Generic.List<string> _logs = new();
    private readonly object _logLock = new();
    private Label _logLabel;

    // ── Refresh fields ──
    private Label _lblOverlayVal, _lblEnemiesVal, _lblAlliesVal;
    private Label _lblHpBarVal, _lblNameVal, _lblDistVal, _lblSkeletonVal, _lblMarkerVal;
    private PictureBox _togOverlay, _togEnemies, _togAllies;
    private PictureBox _togHpBar, _togName, _togDist, _togSkeleton, _togMarker;
    private Label _lblEnemyColorName, _lblAllyColorName, _lblSkeletonColorName;
    private PictureBox _prevEnemy, _prevAlly, _prevSkeleton;
    private Label _lblMarkerName;
    private Label _lblSizeVal, _lblOpacityVal;
    private Label _lblVisDistMinVal, _lblVisDistMaxVal;
    private TrackBar _trackSize, _trackOpacity, _trackVisDistMin, _trackVisDistMax;
    private System.Windows.Forms.Timer _timer;

    // ── Collapsible cards ──
    private class SectionInfo
    {
        public Panel Card;
        public Label Arrow;
        public int ExpandedHeight;
        public bool Collapsed;
        public const int HEADER_H = 36;
    }
    private readonly System.Collections.Generic.List<SectionInfo> _sections = new();
    private Panel _titleBar;
    private Label _footer;

    // ── Animação glow header ──
    private System.Windows.Forms.Timer _glowTimer;
    private float _glowPhase = 0f;
    private Panel _headerGlowLine;

    public ControlPanel()
    {
        SuspendLayout();
        SetupForm();
        BuildUI();

        foreach (var sec in _sections)
            ToggleSection(sec);

        ResumeLayout();

        _timer = new System.Windows.Forms.Timer { Interval = 150 };
        _timer.Tick += (_, _) => RefreshValues();
        _timer.Start();

        // Animação glow na linha do header
        _glowTimer = new System.Windows.Forms.Timer { Interval = 40 };
        _glowTimer.Tick += (_, _) =>
        {
            _glowPhase += 0.07f;
            if (_glowPhase > MathF.PI * 2) _glowPhase -= MathF.PI * 2;
            _headerGlowLine?.Invalidate();
        };
        _glowTimer.Start();
    }

    public void AddLog(string msg)
    {
        lock (_logLock)
        {
            _logs.Add($"{DateTime.Now:HH:mm:ss}  {msg}");
            if (_logs.Count > 50) _logs.RemoveAt(0);
        }
    }

    private void SetupForm()
    {
        Text            = "FreezeCoconut";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition   = FormStartPosition.CenterScreen;
        Size            = new Size(W, 600);
        BackColor       = BgMain;
        ForeColor       = TextWhite;
        TopMost         = true;
        ShowInTaskbar   = true;
        DoubleBuffered  = true;
        Opacity         = 0.97;
        Padding         = new Padding(1);

        Region = MakeRoundRegion(W, 600, RADIUS);
        Resize += (_, _) => Region = MakeRoundRegion(Width, Height, RADIUS);

        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
    }

    private void EnableDrag(Control c)
    {
        c.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            }
        };
    }

    // ── Build ──
    private void BuildUI()
    {
        int y = 0;

        // ── Title bar ──
        var titleBar = new Panel
        {
            Location  = new Point(0, 0),
            Size      = new Size(W, 68),
            BackColor = BgMain
        };
        titleBar.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Gradiente de fundo no header
            using var bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, W, 68),
                Color.FromArgb(20, 0, 60, 100),
                Color.FromArgb(0, BgMain),
                LinearGradientMode.Vertical);
            g.FillRectangle(bgBrush, 0, 0, W, 68);

            // Borda neon superior arredondada
            using var glowPen = new Pen(Color.FromArgb(180, 0, 180, 255), 1.5f);
            g.DrawLine(glowPen, RADIUS, 0, W - RADIUS, 0);
            using var glowPen2 = new Pen(Color.FromArgb(60, 0, 120, 200), 4f);
            g.DrawLine(glowPen2, RADIUS, 0, W - RADIUS, 0);
        };
        EnableDrag(titleBar);

        // Ícone ◆ neon
        var icon = new Label
        {
            Text      = "◈",
            Location  = new Point(16, 16),
            Size      = new Size(28, 28),
            ForeColor = NeonBlue,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 15f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        icon.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            // Glow atrás do ícone
            using var glowBrush = new SolidBrush(Color.FromArgb(40, 0, 180, 255));
            e.Graphics.FillEllipse(glowBrush, -4, -4, 36, 36);
        };
        EnableDrag(icon);

        var title = new Label
        {
            Text      = "FREEZE COCONUT",
            Location  = new Point(50, 14),
            Size      = new Size(220, 22),
            ForeColor = TextWhite,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 11f, FontStyle.Bold),
        };
        title.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            // Glow no texto
            using var glowBrush = new SolidBrush(Color.FromArgb(15, 0, 200, 255));
            for (int i = 1; i <= 3; i++)
                e.Graphics.FillRectangle(glowBrush, -i, -i, title.Width + i * 2, title.Height + i * 2);
            TextRenderer.DrawText(e.Graphics, title.Text, title.Font, new Point(0, 0), TextWhite);
        };
        EnableDrag(title);

        var sub = new Label
        {
            Text      = "CS2  OVERLAY  //  v1.0",
            Location  = new Point(50, 36),
            Size      = new Size(200, 16),
            ForeColor = Color.FromArgb(0, 140, 200),
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 7.5f, FontStyle.Regular),
        };
        EnableDrag(sub);

        var btnMin = HoverLabel("─", W - 64, 14, 26, 26, TextGray, Color.FromArgb(30, 30, 60));
        btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        var btnClose = HoverLabel("✕", W - 34, 14, 26, 26, TextGray, Color.FromArgb(150, 30, 40));
        btnClose.Click += (_, _) => Close();

        titleBar.Controls.AddRange(new Control[] { icon, title, sub, btnMin, btnClose });
        Controls.Add(titleBar);
        _titleBar = titleBar;
        y += 68;

        // Linha glow animada sob o header
        _headerGlowLine = new Panel
        {
            Location  = new Point(0, y),
            Size      = new Size(W, 3),
            BackColor = Color.Transparent
        };
        _headerGlowLine.Paint += (_, e) =>
        {
            float pulse = (MathF.Sin(_glowPhase) + 1f) / 2f; // 0..1
            int alpha = (int)(80 + pulse * 120);
            using var brush = new LinearGradientBrush(
                new Rectangle(0, 0, W, 3),
                Color.FromArgb(0, NeonBlue),
                Color.FromArgb(0, NeonBlue),
                LinearGradientMode.Horizontal);
            var blend = new ColorBlend(5);
            blend.Colors    = new[] { Color.FromArgb(0, NeonBlue), Color.FromArgb(alpha / 3, NeonBlue), Color.FromArgb(alpha, NeonBlue), Color.FromArgb(alpha / 3, NeonBlue), Color.FromArgb(0, NeonBlue) };
            blend.Positions = new[] { 0f, 0.2f, 0.5f, 0.8f, 1f };
            brush.InterpolationColors = blend;
            e.Graphics.FillRectangle(brush, 0, 0, W, 3);
        };
        Controls.Add(_headerGlowLine);
        y += 5;

        // ══════════════════════════════════════════
        // Card: VISIBILIDADE
        // ══════════════════════════════════════════
        int cardInner;
        var visCard = BeginSectionCard("VISIBILIDADE", "👁", ref y, out cardInner);
        (_togOverlay, _lblOverlayVal) = AddToggleRowInCard(visCard, "Overlay", ref cardInner, () => Settings.ShowOverlay, v => Settings.ShowOverlay = v);
        (_togEnemies, _lblEnemiesVal) = AddToggleRowInCard(visCard, "Inimigos", ref cardInner, () => Settings.ShowEnemies, v => Settings.ShowEnemies = v);
        (_togAllies,  _lblAlliesVal)  = AddToggleRowInCard(visCard, "Aliados",  ref cardInner, () => Settings.ShowAllies,  v => Settings.ShowAllies  = v);
        EndSectionCard(visCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: INFORMACOES
        // ══════════════════════════════════════════
        var infoCard = BeginSectionCard("INFORMACOES", "◉", ref y, out cardInner);
        (_togMarker,   _lblMarkerVal)   = AddToggleRowInCard(infoCard, "Marcador",    ref cardInner, () => Settings.ShowMarker,   v => Settings.ShowMarker   = v);
        (_togHpBar,    _lblHpBarVal)    = AddToggleRowInCard(infoCard, "Barra de HP", ref cardInner, () => Settings.ShowHpBar,    v => Settings.ShowHpBar    = v);
        (_togName,     _lblNameVal)     = AddToggleRowInCard(infoCard, "Nome",        ref cardInner, () => Settings.ShowName,     v => Settings.ShowName     = v);
        (_togDist,     _lblDistVal)     = AddToggleRowInCard(infoCard, "Distancia",   ref cardInner, () => Settings.ShowDistance, v => Settings.ShowDistance = v);
        (_togSkeleton, _lblSkeletonVal) = AddToggleRowInCard(infoCard, "Skeleton",    ref cardInner, () => Settings.ShowSkeleton, v => Settings.ShowSkeleton = v);
        AddColorRowInCard(infoCard, "Cor Skeleton", ref cardInner,
            () => Settings.SkeletonColorIndex, v => Settings.SkeletonColorIndex = v,
            out _prevSkeleton, out _lblSkeletonColorName);

        _trackVisDistMin = AddSliderRowInCard(infoCard, "Aparecer acima de (dist. min)", ref cardInner,
            Settings.VisDistAbsMin, Settings.VisDistAbsMax, Settings.VisDistMinM,
            v => { Settings.VisDistMinM = Math.Max(0, v); if (Settings.VisDistMinM >= Settings.VisDistMaxM) Settings.VisDistMaxM = Settings.VisDistMinM + 1; },
            v => $"{v}m", out _lblVisDistMinVal);

        _trackVisDistMax = AddSliderRowInCard(infoCard, "Sumir acima de (dist. max)", ref cardInner,
            Settings.VisDistAbsMin, Settings.VisDistAbsMax, Settings.VisDistMaxM,
            v => { Settings.VisDistMaxM = Math.Max(1, v); if (Settings.VisDistMaxM <= Settings.VisDistMinM) Settings.VisDistMinM = Math.Max(0, Settings.VisDistMaxM - 1); },
            v => $"{v}m", out _lblVisDistMaxVal);

        EndSectionCard(infoCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: APARENCIA
        // ══════════════════════════════════════════
        var appCard = BeginSectionCard("APARENCIA", "◈", ref y, out cardInner);

        AddColorRowInCard(appCard, "Cor Inimigo", ref cardInner,
            () => Settings.EnemyColorIndex, v => Settings.EnemyColorIndex = v,
            out _prevEnemy, out _lblEnemyColorName);
        AddColorRowInCard(appCard, "Cor Aliado", ref cardInner,
            () => Settings.AllyColorIndex, v => Settings.AllyColorIndex = v,
            out _prevAlly, out _lblAllyColorName);

        AddSelectorRowInCard(appCard, "Marcador", ref cardInner,
            () => (int)Settings.Marker, v => Settings.Marker = (MarkerType)v,
            Settings.MarkerNames.Length, i => Settings.MarkerNames[i],
            out _lblMarkerName);

        _trackSize = AddSliderRowInCard(appCard, "Tamanho", ref cardInner,
            (int)Settings.DotRadiusMin, (int)Settings.DotRadiusMax, (int)Settings.DotRadius,
            v => { Settings.DotRadius = v; }, v => $"{v}px", out _lblSizeVal);

        _trackOpacity = AddSliderRowInCard(appCard, "Opacidade", ref cardInner,
            20, 100, (int)(Settings.Opacity * 100),
            v => { Settings.Opacity = v / 100f; }, v => $"{v}%", out _lblOpacityVal);

        EndSectionCard(appCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: LOG
        // ══════════════════════════════════════════
        var logSec = BeginSectionCard("LOG", "≡", ref y, out cardInner);
        _logLabel = new Label
        {
            Location  = new Point(12, cardInner),
            Size      = new Size(W - 24 - 28, 68),
            ForeColor = Color.FromArgb(0, 160, 200),
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 7.5f, FontStyle.Regular, GraphicsUnit.Point),
            AutoSize  = false,
            TextAlign = ContentAlignment.BottomLeft
        };
        logSec.Controls.Add(_logLabel);
        cardInner += 72;

        var btnCopy = new Label
        {
            Text      = "[ COPIAR LOGS ]",
            Location  = new Point(CARD_PAD, cardInner),
            Size      = new Size(CARD_W - CARD_PAD * 2, 28),
            ForeColor = Color.FromArgb(0, 140, 180),
            BackColor = Color.FromArgb(8, 0, 30, 50),
            Font      = new Font("Consolas", 8.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor    = Cursors.Hand
        };
        btnCopy.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(50, 0, 140, 180), 1f);
            e.Graphics.DrawPath(pen, RoundRect(0, 0, btnCopy.Width - 1, btnCopy.Height - 1, 6));
        };
        btnCopy.MouseEnter += (_, _) =>
        {
            btnCopy.BackColor = Color.FromArgb(20, 0, 180, 255);
            btnCopy.ForeColor = NeonBlue;
            btnCopy.Invalidate();
        };
        btnCopy.MouseLeave += (_, _) =>
        {
            btnCopy.BackColor = Color.FromArgb(8, 0, 30, 50);
            btnCopy.ForeColor = Color.FromArgb(0, 140, 180);
            btnCopy.Invalidate();
        };
        btnCopy.Click += (_, _) =>
        {
            string text;
            lock (_logLock)
                text = _logs.Count > 0 ? string.Join("\n", _logs) : "(vazio)";
            Clipboard.SetText(text);
            AddLog("Logs copiados!");
        };
        logSec.Controls.Add(btnCopy);
        cardInner += 32;

        EndSectionCard(logSec, ref y, cardInner);

        // ── Footer ──
        _footer = new Label
        {
            Text      = "ESC  ·  fechar     ⠿  arraste para mover",
            Location  = new Point(0, y + 4),
            Size      = new Size(W, 18),
            ForeColor = TextDark,
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 7f),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(_footer);

        int totalH = y + 28;
        Size   = new Size(W, totalH);
        Region = MakeRoundRegion(W, totalH, RADIUS);
    }

    // ═══════════════════════════════════════════════════════════
    // Section Card
    // ═══════════════════════════════════════════════════════════

    private static readonly Color CardBg     = Color.FromArgb(11, 14, 24);
    private static readonly Color CardBorder = Color.FromArgb(20, 35, 60);
    private const int CARD_PAD = 12;
    private const int CARD_W   = W - 24;

    private Panel BeginSectionCard(string title, string badge, ref int y, out int innerY)
    {
        y += 8;
        var card = new Panel
        {
            Location  = new Point(12, y),
            Size      = new Size(CARD_W, 400),
            BackColor = CardBg
        };
        card.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Fundo com leve gradiente
            using var bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, card.Width, card.Height),
                Color.FromArgb(14, 18, 32),
                Color.FromArgb(9, 11, 20),
                LinearGradientMode.Vertical);
            var path = RoundRect(0, 0, card.Width - 1, card.Height - 1, 10);
            g.FillPath(bgBrush, path);

            // Borda com glow sutil
            using var borderPen = new Pen(Color.FromArgb(35, 0, 140, 200), 1f);
            g.DrawPath(borderPen, path);

            // Linha neon no topo do card
            using var topPen = new Pen(Color.FromArgb(80, 0, 180, 255), 1.5f);
            g.DrawLine(topPen, 10, 0, card.Width - 10, 0);
        };

        var headerRow = new Panel
        {
            Location  = new Point(0, 0),
            Size      = new Size(CARD_W, SectionInfo.HEADER_H),
            BackColor = Color.Transparent,
            Cursor    = Cursors.Hand,
            Tag       = title
        };

        // Badge/ícone da seção
        var badgeLbl = new Label
        {
            Text      = badge,
            Location  = new Point(CARD_PAD, 9),
            Size      = new Size(18, 18),
            ForeColor = NeonBlue,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor    = Cursors.Hand
        };

        var headerLbl = new Label
        {
            Text      = title,
            Location  = new Point(CARD_PAD + 22, 10),
            Size      = new Size(200, 16),
            ForeColor = Color.FromArgb(0, 180, 230),
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 8.5f, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };

        var arrow = new Label
        {
            Text      = "▾",
            Location  = new Point(CARD_W - 32, 7),
            Size      = new Size(20, 22),
            ForeColor = Color.FromArgb(0, 120, 170),
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 10f),
            Cursor    = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter
        };

        headerRow.Controls.AddRange(new Control[] { badgeLbl, headerLbl, arrow });

        // Hover no header — glow sutil
        EventHandler hoverEnter = (_, _) => headerRow.BackColor = Color.FromArgb(12, 0, 140, 200);
        EventHandler hoverLeave = (_, _) => headerRow.BackColor = Color.Transparent;
        headerRow.MouseEnter += hoverEnter; headerRow.MouseLeave += hoverLeave;
        foreach (Control c in headerRow.Controls) { c.MouseEnter += hoverEnter; c.MouseLeave += hoverLeave; }

        card.Controls.Add(headerRow);

        // Separador neon
        var sep = new Panel
        {
            Location  = new Point(0, SectionInfo.HEADER_H),
            Size      = new Size(CARD_W, 1),
            BackColor = Color.Transparent
        };
        sep.Paint += (_, e) =>
        {
            using var brush = new LinearGradientBrush(
                new Rectangle(0, 0, CARD_W, 1),
                Color.FromArgb(0, NeonBlue),
                Color.FromArgb(0, NeonBlue),
                LinearGradientMode.Horizontal);
            var blend = new ColorBlend(4);
            blend.Colors    = new[] { Color.FromArgb(0, NeonBlue), Color.FromArgb(60, NeonBlue), Color.FromArgb(60, NeonBlue), Color.FromArgb(0, NeonBlue) };
            blend.Positions = new[] { 0f, 0.3f, 0.7f, 1f };
            brush.InterpolationColors = blend;
            e.Graphics.FillRectangle(brush, 0, 0, CARD_W, 1);
        };
        card.Controls.Add(sep);

        var info = new SectionInfo { Card = card, Arrow = arrow, Collapsed = false };
        _sections.Add(info);

        Action toggleCollapse = () => ToggleSection(info);
        headerRow.Click  += (_, _) => toggleCollapse();
        headerLbl.Click  += (_, _) => toggleCollapse();
        badgeLbl.Click   += (_, _) => toggleCollapse();
        arrow.Click      += (_, _) => toggleCollapse();

        innerY = SectionInfo.HEADER_H + 6;
        return card;
    }

    private void EndSectionCard(Panel card, ref int y, int innerY)
    {
        int cardH = innerY + 8;
        card.Size = new Size(CARD_W, cardH);

        var info = _sections[_sections.Count - 1];
        info.ExpandedHeight = cardH;

        Controls.Add(card);
        y += cardH + 4;
    }

    private void ToggleSection(SectionInfo info)
    {
        info.Collapsed = !info.Collapsed;
        info.Arrow.Text = info.Collapsed ? "▸" : "▾";

        if (info.Collapsed)
        {
            info.Card.Size = new Size(CARD_W, SectionInfo.HEADER_H);
            for (int i = 1; i < info.Card.Controls.Count; i++)
                info.Card.Controls[i].Visible = false;
        }
        else
        {
            info.Card.Size = new Size(CARD_W, info.ExpandedHeight);
            for (int i = 1; i < info.Card.Controls.Count; i++)
                info.Card.Controls[i].Visible = true;
        }

        RelayoutCards();
    }

    private void RelayoutCards()
    {
        int y = _titleBar != null ? _titleBar.Bottom + 8 : 76;

        foreach (var sec in _sections)
        {
            y += 8;
            sec.Card.Location = new Point(12, y);
            int h = sec.Collapsed ? SectionInfo.HEADER_H : sec.ExpandedHeight;
            sec.Card.Size = new Size(CARD_W, h);
            y += h + 4;
        }

        if (_footer != null)
            _footer.Location = new Point(0, y + 4);

        int totalH = y + 28;
        Size   = new Size(W, totalH);
        Region = MakeRoundRegion(W, totalH, RADIUS);
    }

    // ═══════════════════════════════════════════════════════════
    // InCard row builders
    // ═══════════════════════════════════════════════════════════

    private (PictureBox toggle, Label val) AddToggleRowInCard(Panel card, string name, ref int iy, Func<bool> getter, Action<bool> setter)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var row = new Panel
        {
            Location  = new Point(CARD_PAD, iy),
            Size      = new Size(rowW, 34),
            BackColor = Color.Transparent,
            Cursor    = Cursors.Hand
        };

        var lbl = new Label
        {
            Text      = name,
            Location  = new Point(4, 8),
            Size      = new Size(130, 18),
            ForeColor = TextWhite,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9.5f),
            Cursor    = Cursors.Hand
        };

        var tog = new PictureBox
        {
            Location  = new Point(rowW - 76, 7),
            Size      = new Size(44, 20),
            BackColor = Color.Transparent,
            Cursor    = Cursors.Hand
        };
        tog.Paint += (_, e) =>
        {
            bool on = getter();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color trackColor = on ? Color.FromArgb(0, 160, 100) : Color.FromArgb(40, 20, 30);
            Color glowColor  = on ? NeonGreen : NeonRed;

            // Track
            using var tb = new SolidBrush(trackColor);
            g.FillPath(tb, RoundRect(0, 2, 44, 16, 8));

            // Glow sutil na track quando ON
            if (on)
            {
                using var glowBrush = new SolidBrush(Color.FromArgb(40, glowColor));
                g.FillPath(glowBrush, RoundRect(-1, 1, 46, 18, 9));
            }

            // Borda da track
            using var borderPen = new Pen(on ? Color.FromArgb(80, NeonGreen) : Color.FromArgb(60, NeonRed), 1f);
            g.DrawPath(borderPen, RoundRect(0, 2, 43, 15, 8));

            // Knob
            int kx = on ? 25 : 3;
            using var knob = new SolidBrush(Color.FromArgb(220, 235, 255));
            g.FillEllipse(knob, kx, 4, 14, 12);

            // Glow no knob
            using var knobGlow = new SolidBrush(Color.FromArgb(60, on ? NeonGreen : NeonRed));
            g.FillEllipse(knobGlow, kx - 1, 3, 16, 14);
        };

        var val = new Label
        {
            Text      = getter() ? "ON" : "OFF",
            Location  = new Point(rowW - 30, 8),
            Size      = new Size(30, 18),
            ForeColor = getter() ? NeonGreen : Color.FromArgb(100, 50, 60),
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 8f, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };

        row.Controls.AddRange(new Control[] { lbl, tog, val });

        Action toggle = () => { setter(!getter()); RefreshValues(); };
        row.Click  += (_, _) => toggle();
        lbl.Click  += (_, _) => toggle();
        tog.Click  += (_, _) => toggle();
        val.Click  += (_, _) => toggle();

        EventHandler enter = (_, _) => row.BackColor = BgRowHover;
        EventHandler leave = (_, _) => row.BackColor = Color.Transparent;
        row.MouseEnter += enter; row.MouseLeave += leave;
        foreach (Control c in row.Controls) { c.MouseEnter += enter; c.MouseLeave += leave; }

        card.Controls.Add(row);
        iy += 36;
        return (tog, val);
    }

    private void AddColorRowInCard(Panel card, string label, ref int iy, Func<int> getter, Action<int> setter,
        out PictureBox preview, out Label colorName)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var row = new Panel
        {
            Location  = new Point(CARD_PAD, iy),
            Size      = new Size(rowW, 34),
            BackColor = Color.Transparent
        };

        var lbl = new Label
        {
            Text      = label,
            Location  = new Point(4, 8),
            Size      = new Size(100, 18),
            ForeColor = TextWhite,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9.5f)
        };

        preview = new PictureBox
        {
            Location  = new Point(110, 8),
            Size      = new Size(18, 18),
            BackColor = Color.Transparent
        };
        preview.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var c = PreviewColors[getter()];
            // Glow
            using var glowBrush = new SolidBrush(Color.FromArgb(50, c));
            g.FillEllipse(glowBrush, -2, -2, 22, 22);
            using var b = new SolidBrush(c);
            g.FillEllipse(b, 2, 2, 14, 14);
            using var p = new Pen(Color.FromArgb(100, c), 1.5f);
            g.DrawEllipse(p, 1, 1, 16, 16);
        };

        colorName = new Label
        {
            Text      = Settings.ColorPresets[getter()].Name,
            Location  = new Point(134, 8),
            Size      = new Size(70, 18),
            ForeColor = TextGray,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9f)
        };

        int n = Settings.ColorPresets.Length;
        var btnL = ArrowBtn("◂", rowW - 76, 3);
        var btnR = ArrowBtn("▸", rowW - 38, 3);
        btnL.Click += (_, _) => { setter((getter() - 1 + n) % n); RefreshValues(); };
        btnR.Click += (_, _) => { setter((getter() + 1) % n);     RefreshValues(); };

        row.Controls.AddRange(new Control[] { lbl, preview, colorName, btnL, btnR });

        EventHandler enter = (_, _) => row.BackColor = BgRowHover;
        EventHandler leave = (_, _) => row.BackColor = Color.Transparent;
        row.MouseEnter += enter; row.MouseLeave += leave;
        foreach (Control c in row.Controls) { c.MouseEnter += enter; c.MouseLeave += leave; }

        card.Controls.Add(row);
        iy += 36;
    }

    private void AddSelectorRowInCard(Panel card, string label, ref int iy, Func<int> getter, Action<int> setter,
        int count, Func<int, string> nameOf, out Label nameLabel)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var row = new Panel
        {
            Location  = new Point(CARD_PAD, iy),
            Size      = new Size(rowW, 34),
            BackColor = Color.Transparent
        };

        var lbl = new Label
        {
            Text      = label,
            Location  = new Point(4, 8),
            Size      = new Size(100, 18),
            ForeColor = TextWhite,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9.5f)
        };

        nameLabel = new Label
        {
            Text      = nameOf(getter()),
            Location  = new Point(120, 8),
            Size      = new Size(90, 18),
            ForeColor = Color.FromArgb(0, 160, 200),
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 9f)
        };

        var btnL = ArrowBtn("◂", rowW - 76, 3);
        var btnR = ArrowBtn("▸", rowW - 38, 3);
        btnL.Click += (_, _) => { setter((getter() - 1 + count) % count); RefreshValues(); };
        btnR.Click += (_, _) => { setter((getter() + 1) % count);         RefreshValues(); };

        row.Controls.AddRange(new Control[] { lbl, nameLabel, btnL, btnR });

        EventHandler enter = (_, _) => row.BackColor = BgRowHover;
        EventHandler leave = (_, _) => row.BackColor = Color.Transparent;
        row.MouseEnter += enter; row.MouseLeave += leave;
        foreach (Control c in row.Controls) { c.MouseEnter += enter; c.MouseLeave += leave; }

        card.Controls.Add(row);
        iy += 36;
    }

    private TrackBar AddSliderRowInCard(Panel card, string label, ref int iy, int min, int max, int value,
        Action<int> setter, Func<int, string> format, out Label valLabel)
    {
        int rowW = CARD_W - CARD_PAD * 2;

        var lbl = new Label
        {
            Text      = label,
            Location  = new Point(CARD_PAD + 2, iy + 2),
            Size      = new Size(100, 18),
            ForeColor = TextWhite,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 9.5f)
        };

        valLabel = new Label
        {
            Text      = format(value),
            Location  = new Point(CARD_W - 60, iy + 2),
            Size      = new Size(48, 18),
            ForeColor = NeonBlue,
            BackColor = Color.Transparent,
            Font      = new Font("Consolas", 9.5f, FontStyle.Bold)
        };

        card.Controls.Add(lbl);
        card.Controls.Add(valLabel);
        iy += 22;

        var tb = new TrackBar
        {
            Location  = new Point(CARD_PAD, iy),
            Size      = new Size(rowW, 20),
            Minimum   = min,
            Maximum   = max,
            Value     = value,
            TickStyle = TickStyle.None,
            BackColor = CardBg
        };
        tb.ValueChanged += (_, _) => { setter(tb.Value); RefreshValues(); };
        card.Controls.Add(tb);
        iy += 28;
        return tb;
    }

    // ── Refresh ──
    private void RefreshValues()
    {
        UpdateToggleVisual(_togOverlay, _lblOverlayVal, Settings.ShowOverlay);
        UpdateToggleVisual(_togEnemies, _lblEnemiesVal, Settings.ShowEnemies);
        UpdateToggleVisual(_togAllies,  _lblAlliesVal,  Settings.ShowAllies);
        UpdateToggleVisual(_togMarker,   _lblMarkerVal,   Settings.ShowMarker);
        UpdateToggleVisual(_togHpBar,    _lblHpBarVal,    Settings.ShowHpBar);
        UpdateToggleVisual(_togName,     _lblNameVal,     Settings.ShowName);
        UpdateToggleVisual(_togDist,     _lblDistVal,     Settings.ShowDistance);
        UpdateToggleVisual(_togSkeleton, _lblSkeletonVal, Settings.ShowSkeleton);

        _prevEnemy.Invalidate();
        _lblEnemyColorName.Text = Settings.ColorPresets[Settings.EnemyColorIndex].Name;
        _prevAlly.Invalidate();
        _lblAllyColorName.Text = Settings.ColorPresets[Settings.AllyColorIndex].Name;
        _prevSkeleton.Invalidate();
        _lblSkeletonColorName.Text = Settings.ColorPresets[Settings.SkeletonColorIndex].Name;

        if (_lblMarkerName != null)
            _lblMarkerName.Text = Settings.MarkerNames[(int)Settings.Marker];

        _lblSizeVal.Text = $"{Settings.DotRadius:F0}px";
        if (_trackSize.Value != (int)Settings.DotRadius)
            _trackSize.Value = (int)Settings.DotRadius;

        _lblOpacityVal.Text = $"{(int)(Settings.Opacity * 100)}%";
        int opVal = (int)(Settings.Opacity * 100);
        if (_trackOpacity.Value != opVal)
            _trackOpacity.Value = opVal;

        _lblVisDistMinVal.Text = $"{Settings.VisDistMinM}m";
        if (_trackVisDistMin.Value != Settings.VisDistMinM)
            _trackVisDistMin.Value = Math.Clamp(Settings.VisDistMinM, Settings.VisDistAbsMin, Settings.VisDistAbsMax);

        _lblVisDistMaxVal.Text = $"{Settings.VisDistMaxM}m";
        if (_trackVisDistMax.Value != Settings.VisDistMaxM)
            _trackVisDistMax.Value = Math.Clamp(Settings.VisDistMaxM, Settings.VisDistAbsMin, Settings.VisDistAbsMax);

        lock (_logLock)
        {
            int show  = Math.Min(_logs.Count, 4);
            int start = _logs.Count - show;
            _logLabel.Text = show > 0 ? string.Join("\n", _logs.GetRange(start, show)) : "";
        }
    }

    private void UpdateToggleVisual(PictureBox tog, Label val, bool on)
    {
        tog.Invalidate();
        val.Text      = on ? "ON" : "OFF";
        val.ForeColor = on ? NeonGreen : Color.FromArgb(100, 50, 60);
    }

    // ── Helpers ──

    private Label HoverLabel(string text, int x, int y, int w, int h, Color fg, Color hoverBg)
    {
        var lbl = new Label
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(w, h),
            ForeColor = fg,
            BackColor = Color.Transparent,
            Font      = new Font("Segoe UI", 11f),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor    = Cursors.Hand
        };
        lbl.MouseEnter += (_, _) => { lbl.BackColor = hoverBg; lbl.ForeColor = TextWhite; lbl.Invalidate(); };
        lbl.MouseLeave += (_, _) => { lbl.BackColor = Color.Transparent; lbl.ForeColor = fg; lbl.Invalidate(); };
        return lbl;
    }

    private Label ArrowBtn(string text, int x, int y)
    {
        var btn = new Label
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(32, 28),
            ForeColor = Color.FromArgb(0, 140, 180),
            BackColor = Color.FromArgb(8, 0, 40, 60),
            Font      = new Font("Segoe UI", 12f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor    = Cursors.Hand
        };
        btn.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(50, 0, 140, 180), 1f);
            e.Graphics.DrawPath(pen, RoundRect(0, 0, 31, 27, 6));
        };
        btn.MouseEnter += (_, _) =>
        {
            btn.BackColor = Color.FromArgb(25, 0, 180, 255);
            btn.ForeColor = NeonBlue;
            btn.Invalidate();
        };
        btn.MouseLeave += (_, _) =>
        {
            btn.BackColor = Color.FromArgb(8, 0, 40, 60);
            btn.ForeColor = Color.FromArgb(0, 140, 180);
            btn.Invalidate();
        };
        return btn;
    }

    // ── Rounded rectangle path ──
    private static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
    {
        var path = new GraphicsPath();
        int d = r * 2;
        path.AddArc(x,         y,         d, d, 180, 90);
        path.AddArc(x + w - d, y,         d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d,   0, 90);
        path.AddArc(x,         y + h - d, d, d,  90, 90);
        path.CloseFigure();
        return path;
    }

    private static Region MakeRoundRegion(int w, int h, int r)
    {
        using var path = RoundRect(0, 0, w, h, r);
        return new Region(path);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
            return cp;
        }
    }
}
