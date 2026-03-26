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

    // ── Tema ──
    private static readonly Color BgMain      = Color.FromArgb(15, 15, 22);
    private static readonly Color BgCard      = Color.FromArgb(22, 22, 32);
    private static readonly Color BgRow       = Color.FromArgb(26, 26, 38);
    private static readonly Color BgRowHover  = Color.FromArgb(34, 34, 50);
    private static readonly Color Accent      = Color.FromArgb(90, 130, 255);
    private static readonly Color AccentGlow  = Color.FromArgb(40, 90, 130, 255);
    private static readonly Color AccentDim   = Color.FromArgb(55, 75, 140);
    private static readonly Color TextWhite   = Color.FromArgb(240, 242, 250);
    private static readonly Color TextGray    = Color.FromArgb(120, 125, 150);
    private static readonly Color TextDark    = Color.FromArgb(70, 72, 90);
    private static readonly Color Border      = Color.FromArgb(35, 35, 50);
    private static readonly Color GreenOn     = Color.FromArgb(50, 215, 120);
    private static readonly Color RedOff      = Color.FromArgb(100, 60, 70);
    private static readonly Color TrackBg     = Color.FromArgb(35, 35, 50);

    private static readonly Color[] PreviewColors =
    {
        Color.FromArgb(255, 70, 70),
        Color.FromArgb(70, 255, 100),
        Color.FromArgb(0, 230, 255),
        Color.FromArgb(255, 230, 50),
        Color.FromArgb(255, 140, 30),
        Color.FromArgb(255, 70, 190),
        Color.FromArgb(240, 240, 255),
        Color.FromArgb(140, 70, 255),
    };

    private const int W = 340;
    private const int RADIUS = 16;

    // ── Log ──
    private readonly System.Collections.Generic.List<string> _logs = new();
    private readonly object _logLock = new();
    private Label _logLabel;

    // ── Refresh fields ──
    private Label _lblOverlayVal, _lblEnemiesVal, _lblAlliesVal;
    private Label _lblHpBarVal, _lblNameVal, _lblDistVal;
    private PictureBox _togOverlay, _togEnemies, _togAllies;
    private PictureBox _togHpBar, _togName, _togDist;
    private Label _lblEnemyColorName, _lblAllyColorName;
    private PictureBox _prevEnemy, _prevAlly;
    private Label _lblMarkerName;
    private Label _lblSizeVal, _lblOpacityVal;
    private TrackBar _trackSize, _trackOpacity;
    private System.Windows.Forms.Timer _timer;

    // ── Collapsible cards ──
    private class SectionInfo
    {
        public Panel Card;
        public Label Arrow;
        public int ExpandedHeight;
        public bool Collapsed;
        public const int HEADER_H = 32;
    }
    private readonly System.Collections.Generic.List<SectionInfo> _sections = new();
    private Panel _titleBar;
    private Label _footer;

    public ControlPanel()
    {
        SuspendLayout();
        SetupForm();
        BuildUI();

        // Inicia com todos os cards minimizados
        foreach (var sec in _sections)
            ToggleSection(sec);

        ResumeLayout();

        _timer = new System.Windows.Forms.Timer { Interval = 150 };
        _timer.Tick += (_, _) => RefreshValues();
        _timer.Start();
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
        Text            = "Freeze Coconut";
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

        // Cantos arredondados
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
        var titleBar = Card(0, y, W, 56);
        titleBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Accent, 2f);
            e.Graphics.DrawLine(pen, RADIUS, 1, W - RADIUS, 1);
        };
        EnableDrag(titleBar);

        var icon = Lbl("◆", 16, 14, 20, 24, Accent, 14f, FontStyle.Bold);
        EnableDrag(icon);
        var title = Lbl("FREEZE COCONUT", 38, 10, 220, 22, TextWhite, 13f, FontStyle.Bold);
        EnableDrag(title);
        var sub = Lbl("CS2 Overlay", 38, 32, 200, 16, TextGray, 8.5f);
        EnableDrag(sub);

        var btnMin = HoverLabel("─", W - 62, 12, 24, 24, TextGray, BgRowHover);
        btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        var btnClose = HoverLabel("✕", W - 34, 12, 24, 24, TextGray, Color.FromArgb(180, 50, 50));
        btnClose.Click += (_, _) => Close();

        titleBar.Controls.AddRange(new Control[] { icon, title, sub, btnMin, btnClose });
        Controls.Add(titleBar);
        _titleBar = titleBar;
        y += 56;

        // ══════════════════════════════════════════
        // Card: VISIBILIDADE
        // ══════════════════════════════════════════
        int cardInner;
        var visCard = BeginSectionCard("VISIBILIDADE", ref y, out cardInner);
        (_togOverlay, _lblOverlayVal) = AddToggleRowInCard(visCard, "Overlay", ref cardInner, () => Settings.ShowOverlay, v => Settings.ShowOverlay = v);
        (_togEnemies, _lblEnemiesVal) = AddToggleRowInCard(visCard, "Inimigos", ref cardInner, () => Settings.ShowEnemies, v => Settings.ShowEnemies = v);
        (_togAllies, _lblAlliesVal)   = AddToggleRowInCard(visCard, "Aliados", ref cardInner, () => Settings.ShowAllies, v => Settings.ShowAllies = v);
        EndSectionCard(visCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: INFORMACOES
        // ══════════════════════════════════════════
        var infoCard = BeginSectionCard("INFORMACOES", ref y, out cardInner);
        (_togHpBar, _lblHpBarVal) = AddToggleRowInCard(infoCard, "Barra de HP", ref cardInner, () => Settings.ShowHpBar, v => Settings.ShowHpBar = v);
        (_togName, _lblNameVal)   = AddToggleRowInCard(infoCard, "Nome", ref cardInner, () => Settings.ShowName, v => Settings.ShowName = v);
        (_togDist, _lblDistVal)   = AddToggleRowInCard(infoCard, "Distancia", ref cardInner, () => Settings.ShowDistance, v => Settings.ShowDistance = v);
        EndSectionCard(infoCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: APARENCIA
        // ══════════════════════════════════════════
        var appCard = BeginSectionCard("APARENCIA", ref y, out cardInner);

        AddColorRowInCard(appCard, "Cor Inimigo", ref cardInner,
            () => Settings.EnemyColorIndex, v => Settings.EnemyColorIndex = v,
            out _prevEnemy, out _lblEnemyColorName);
        AddColorRowInCard(appCard, "Cor Aliado", ref cardInner,
            () => Settings.AllyColorIndex, v => Settings.AllyColorIndex = v,
            out _prevAlly, out _lblAllyColorName);

        // Marcador
        AddSelectorRowInCard(appCard, "Marcador", ref cardInner,
            () => (int)Settings.Marker, v => Settings.Marker = (MarkerType)v,
            Settings.MarkerNames.Length, i => Settings.MarkerNames[i],
            out _lblMarkerName);

        // Tamanho
        _trackSize = AddSliderRowInCard(appCard, "Tamanho", ref cardInner,
            (int)Settings.DotRadiusMin, (int)Settings.DotRadiusMax, (int)Settings.DotRadius,
            v => { Settings.DotRadius = v; }, v => $"{v}px", out _lblSizeVal);

        // Opacidade
        _trackOpacity = AddSliderRowInCard(appCard, "Opacidade", ref cardInner,
            20, 100, (int)(Settings.Opacity * 100),
            v => { Settings.Opacity = v / 100f; }, v => $"{v}%", out _lblOpacityVal);

        EndSectionCard(appCard, ref y, cardInner);

        // ══════════════════════════════════════════
        // Card: LOG
        // ══════════════════════════════════════════
        var logSec = BeginSectionCard("LOG", ref y, out cardInner);
        _logLabel = new Label
        {
            Location = new Point(12, cardInner), Size = new Size(W - 24 - 28, 68),
            ForeColor = TextDark, BackColor = Color.Transparent,
            Font = new Font("Cascadia Mono", 7.5f, FontStyle.Regular, GraphicsUnit.Point),
            AutoSize = false, TextAlign = ContentAlignment.BottomLeft
        };
        logSec.Controls.Add(_logLabel);
        cardInner += 72;

        // Botao copiar logs
        var btnCopy = new Label
        {
            Text = "Copiar Logs", Location = new Point(CARD_PAD, cardInner),
            Size = new Size(CARD_W - CARD_PAD * 2, 26),
            ForeColor = TextGray, BackColor = BgRow,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
        };
        btnCopy.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawPath(pen, RoundRect(0, 0, btnCopy.Width - 1, btnCopy.Height - 1, 6));
        };
        btnCopy.MouseEnter += (_, _) => { btnCopy.BackColor = Accent; btnCopy.ForeColor = Color.White; };
        btnCopy.MouseLeave += (_, _) => { btnCopy.BackColor = BgRow; btnCopy.ForeColor = TextGray; };
        btnCopy.Click += (_, _) =>
        {
            string text;
            lock (_logLock)
            {
                text = _logs.Count > 0 ? string.Join("\n", _logs) : "(vazio)";
            }
            Clipboard.SetText(text);
            AddLog("Logs copiados!");
        };
        logSec.Controls.Add(btnCopy);
        cardInner += 30;

        EndSectionCard(logSec, ref y, cardInner);

        // ── Footer ──
        _footer = Lbl("ESC fechar  ·  Arraste o topo para mover", 0, y + 4, W, 18, TextDark, 7.5f);
        _footer.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(_footer);

        int totalH = y + 28;
        Size = new Size(W, totalH);
        Region = MakeRoundRegion(W, totalH, RADIUS);
    }

    // ═══════════════════════════════════════════════════════════
    // Section Card — container com título e borda arredondada
    // ═══════════════════════════════════════════════════════════

    private static readonly Color CardBg = Color.FromArgb(22, 24, 34);
    private static readonly Color CardBorder = Color.FromArgb(38, 40, 56);
    private const int CARD_PAD = 12;
    private const int CARD_W = W - 24;

    private Panel BeginSectionCard(string title, ref int y, out int innerY)
    {
        y += 8;
        var card = new Panel
        {
            Location = new Point(12, y),
            Size = new Size(CARD_W, 400),
            BackColor = CardBg
        };
        card.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(CardBorder, 1f);
            e.Graphics.DrawPath(pen, RoundRect(0, 0, card.Width - 1, card.Height - 1, 10));
        };

        // Header clicável com seta
        var headerRow = new Panel
        {
            Location = new Point(0, 0), Size = new Size(CARD_W, SectionInfo.HEADER_H),
            BackColor = Color.Transparent, Cursor = Cursors.Hand, Tag = title
        };

        var headerLbl = Lbl(title, CARD_PAD, 7, 200, 18, Accent, 8.5f, FontStyle.Bold);
        headerLbl.Cursor = Cursors.Hand;

        var arrow = Lbl("▾", CARD_W - 32, 5, 20, 20, TextGray, 11f, FontStyle.Regular);
        arrow.Cursor = Cursors.Hand;
        arrow.TextAlign = ContentAlignment.MiddleCenter;

        headerRow.Controls.AddRange(new Control[] { headerLbl, arrow });

        // Hover no header
        headerRow.MouseEnter += (_, _) => headerRow.BackColor = BgRowHover;
        headerRow.MouseLeave += (_, _) => headerRow.BackColor = Color.Transparent;
        headerLbl.MouseEnter += (_, _) => headerRow.BackColor = BgRowHover;
        headerLbl.MouseLeave += (_, _) => headerRow.BackColor = Color.Transparent;
        arrow.MouseEnter += (_, _) => headerRow.BackColor = BgRowHover;
        arrow.MouseLeave += (_, _) => headerRow.BackColor = Color.Transparent;

        card.Controls.Add(headerRow);

        // Separador
        var sep = new Panel
        {
            Location = new Point(CARD_PAD, SectionInfo.HEADER_H),
            Size = new Size(CARD_W - CARD_PAD * 2, 1),
            BackColor = CardBorder
        };
        card.Controls.Add(sep);

        // Registra section info (arrow e click serão conectados em EndSectionCard)
        var info = new SectionInfo { Card = card, Arrow = arrow, Collapsed = false };
        _sections.Add(info);

        // Click para toggle
        Action toggleCollapse = () => ToggleSection(info);
        headerRow.Click += (_, _) => toggleCollapse();
        headerLbl.Click += (_, _) => toggleCollapse();
        arrow.Click += (_, _) => toggleCollapse();

        innerY = SectionInfo.HEADER_H + 4;
        return card;
    }

    private void EndSectionCard(Panel card, ref int y, int innerY)
    {
        int cardH = innerY + 8;
        card.Size = new Size(CARD_W, cardH);

        // Salva o expanded height na section info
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
            // Esconde todos os controles exceto o headerRow (index 0)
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
        // Reposiciona todos os section cards e o footer
        int y = _titleBar != null ? _titleBar.Bottom : 56;

        foreach (var sec in _sections)
        {
            y += 8;
            sec.Card.Location = new Point(12, y);
            int h = sec.Collapsed ? SectionInfo.HEADER_H : sec.ExpandedHeight;
            sec.Card.Size = new Size(CARD_W, h);
            y += h + 4;
        }

        if (_footer != null)
        {
            _footer.Location = new Point(0, y + 4);
        }

        int totalH = y + 28;
        Size = new Size(W, totalH);
        Region = MakeRoundRegion(W, totalH, RADIUS);
    }

    // ═══════════════════════════════════════════════════════════
    // InCard row builders — adicionam controles dentro do card
    // ═══════════════════════════════════════════════════════════

    private (PictureBox toggle, Label val) AddToggleRowInCard(Panel card, string name, ref int iy, Func<bool> getter, Action<bool> setter)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var row = new Panel
        {
            Location = new Point(CARD_PAD, iy), Size = new Size(rowW, 34),
            BackColor = Color.Transparent, Cursor = Cursors.Hand
        };

        var lbl = Lbl(name, 2, 6, 130, 22, TextWhite, 9.5f);
        lbl.Cursor = Cursors.Hand;

        var tog = new PictureBox
        {
            Location = new Point(rowW - 76, 6), Size = new Size(42, 22),
            BackColor = Color.Transparent, Cursor = Cursors.Hand
        };
        tog.Paint += (_, e) =>
        {
            bool on = getter();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var tb = new SolidBrush(on ? GreenOn : RedOff);
            e.Graphics.FillPath(tb, RoundRect(0, 2, 42, 18, 9));
            int kx = on ? 23 : 3;
            using var knob = new SolidBrush(Color.White);
            e.Graphics.FillEllipse(knob, kx, 4, 14, 14);
            if (on)
            {
                using var glow = new SolidBrush(Color.FromArgb(30, 50, 215, 120));
                e.Graphics.FillEllipse(glow, kx - 2, 2, 18, 18);
            }
        };

        var val = Lbl(getter() ? "ON" : "OFF", rowW - 32, 7, 30, 20,
            getter() ? GreenOn : TextGray, 8f, FontStyle.Bold);

        row.Controls.AddRange(new Control[] { lbl, tog, val });

        Action toggle = () => { setter(!getter()); RefreshValues(); };
        row.Click += (_, _) => toggle();
        lbl.Click += (_, _) => toggle();
        tog.Click += (_, _) => toggle();
        val.Click += (_, _) => toggle();

        // Hover
        row.MouseEnter += (_, _) => row.BackColor = BgRowHover;
        row.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        foreach (Control c in row.Controls)
        {
            c.MouseEnter += (_, _) => row.BackColor = BgRowHover;
            c.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        }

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
            Location = new Point(CARD_PAD, iy), Size = new Size(rowW, 34),
            BackColor = Color.Transparent
        };

        var lbl = Lbl(label, 2, 6, 100, 22, TextWhite, 9.5f);

        preview = new PictureBox
        {
            Location = new Point(108, 7), Size = new Size(18, 18),
            BackColor = Color.Transparent
        };
        preview.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var b = new SolidBrush(PreviewColors[getter()]);
            e.Graphics.FillEllipse(b, 1, 1, 15, 15);
            using var p = new Pen(Color.FromArgb(60, PreviewColors[getter()]), 1.5f);
            e.Graphics.DrawEllipse(p, 0, 0, 17, 17);
        };

        colorName = Lbl(Settings.ColorPresets[getter()].Name, 132, 6, 70, 22, TextGray, 9f);

        int n = Settings.ColorPresets.Length;
        var btnL = ArrowBtn("◂", rowW - 76, 3);
        var btnR = ArrowBtn("▸", rowW - 38, 3);
        btnL.Click += (_, _) => { setter((getter() - 1 + n) % n); RefreshValues(); };
        btnR.Click += (_, _) => { setter((getter() + 1) % n); RefreshValues(); };

        row.Controls.AddRange(new Control[] { lbl, preview, colorName, btnL, btnR });

        row.MouseEnter += (_, _) => row.BackColor = BgRowHover;
        row.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        foreach (Control c in row.Controls)
        {
            c.MouseEnter += (_, _) => row.BackColor = BgRowHover;
            c.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        }

        card.Controls.Add(row);
        iy += 36;
    }

    private void AddSelectorRowInCard(Panel card, string label, ref int iy, Func<int> getter, Action<int> setter,
        int count, Func<int, string> nameOf, out Label nameLabel)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var row = new Panel
        {
            Location = new Point(CARD_PAD, iy), Size = new Size(rowW, 34),
            BackColor = Color.Transparent
        };

        var lbl = Lbl(label, 2, 6, 100, 22, TextWhite, 9.5f);
        nameLabel = Lbl(nameOf(getter()), 120, 6, 90, 22, TextGray, 9f);

        var btnL = ArrowBtn("◂", rowW - 76, 3);
        var btnR = ArrowBtn("▸", rowW - 38, 3);
        btnL.Click += (_, _) => { setter((getter() - 1 + count) % count); RefreshValues(); };
        btnR.Click += (_, _) => { setter((getter() + 1) % count); RefreshValues(); };

        row.Controls.AddRange(new Control[] { lbl, nameLabel, btnL, btnR });

        row.MouseEnter += (_, _) => row.BackColor = BgRowHover;
        row.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        foreach (Control c in row.Controls)
        {
            c.MouseEnter += (_, _) => row.BackColor = BgRowHover;
            c.MouseLeave += (_, _) => row.BackColor = Color.Transparent;
        }

        card.Controls.Add(row);
        iy += 36;
    }

    private TrackBar AddSliderRowInCard(Panel card, string label, ref int iy, int min, int max, int value,
        Action<int> setter, Func<int, string> format, out Label valLabel)
    {
        int rowW = CARD_W - CARD_PAD * 2;
        var lbl = Lbl(label, CARD_PAD + 2, iy + 2, 100, 18, TextWhite, 9.5f);
        valLabel = Lbl(format(value), CARD_W - 60, iy + 2, 48, 18, Accent, 9.5f, FontStyle.Bold);
        card.Controls.Add(lbl);
        card.Controls.Add(valLabel);
        iy += 20;

        var tb = new TrackBar
        {
            Location = new Point(CARD_PAD, iy), Size = new Size(rowW, 20),
            Minimum = min, Maximum = max, Value = value,
            TickStyle = TickStyle.None, BackColor = CardBg
        };
        tb.ValueChanged += (_, _) => { setter(tb.Value); RefreshValues(); };
        card.Controls.Add(tb);
        iy += 26;
        return tb;
    }

    // ── Refresh ──
    private void RefreshValues()
    {
        UpdateToggleVisual(_togOverlay, _lblOverlayVal, Settings.ShowOverlay);
        UpdateToggleVisual(_togEnemies, _lblEnemiesVal, Settings.ShowEnemies);
        UpdateToggleVisual(_togAllies, _lblAlliesVal, Settings.ShowAllies);
        UpdateToggleVisual(_togHpBar, _lblHpBarVal, Settings.ShowHpBar);
        UpdateToggleVisual(_togName, _lblNameVal, Settings.ShowName);
        UpdateToggleVisual(_togDist, _lblDistVal, Settings.ShowDistance);

        _prevEnemy.Invalidate();
        _lblEnemyColorName.Text = Settings.ColorPresets[Settings.EnemyColorIndex].Name;
        _prevAlly.Invalidate();
        _lblAllyColorName.Text = Settings.ColorPresets[Settings.AllyColorIndex].Name;

        if (_lblMarkerName != null)
            _lblMarkerName.Text = Settings.MarkerNames[(int)Settings.Marker];

        _lblSizeVal.Text = $"{Settings.DotRadius:F0}px";
        if (_trackSize.Value != (int)Settings.DotRadius)
            _trackSize.Value = (int)Settings.DotRadius;

        _lblOpacityVal.Text = $"{(int)(Settings.Opacity * 100)}%";
        int opVal = (int)(Settings.Opacity * 100);
        if (_trackOpacity.Value != opVal)
            _trackOpacity.Value = opVal;

        lock (_logLock)
        {
            int show = Math.Min(_logs.Count, 4);
            int start = _logs.Count - show;
            _logLabel.Text = show > 0 ? string.Join("\n", _logs.GetRange(start, show)) : "";
        }
    }

    private void UpdateToggleVisual(PictureBox tog, Label val, bool on)
    {
        tog.Invalidate();
        val.Text = on ? "ON" : "OFF";
        val.ForeColor = on ? GreenOn : TextGray;
    }

    // ── Helpers ──

    private Panel Card(int x, int y, int w, int h)
    {
        var p = new Panel
        {
            Location = new Point(x, y), Size = new Size(w, h),
            BackColor = BgCard
        };
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Border, 1f);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawPath(pen, RoundRect(0, 0, w - 1, h - 1, 8));
        };
        return p;
    }

    private Label Lbl(string text, int x, int y, int w, int h, Color fg, float size, FontStyle style = FontStyle.Regular)
    {
        return new Label
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            ForeColor = fg, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", size, style), AutoSize = false
        };
    }

    private Label HoverLabel(string text, int x, int y, int w, int h, Color fg, Color hoverBg)
    {
        var lbl = new Label
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            ForeColor = fg, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 11f, FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
        };
        lbl.MouseEnter += (_, _) => { lbl.BackColor = hoverBg; lbl.ForeColor = TextWhite; };
        lbl.MouseLeave += (_, _) => { lbl.BackColor = Color.Transparent; lbl.ForeColor = fg; };
        return lbl;
    }

    private Label ArrowBtn(string text, int x, int y)
    {
        var btn = new Label
        {
            Text = text, Location = new Point(x, y), Size = new Size(32, 28),
            ForeColor = TextGray, BackColor = BgRow,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
        };
        btn.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawPath(pen, RoundRect(0, 0, 31, 27, 6));
        };
        btn.MouseEnter += (_, _) => { btn.BackColor = Accent; btn.ForeColor = Color.White; };
        btn.MouseLeave += (_, _) => { btn.BackColor = BgRow; btn.ForeColor = TextGray; };
        return btn;
    }

    private Label SectionHeader(string text, int y)
    {
        var lbl = Lbl(text, 20, y + 4, 200, 18, AccentDim, 8f, FontStyle.Bold);
        lbl.ForeColor = TextGray;
        return lbl;
    }

    private Panel Divider(int y)
    {
        return new Panel { Location = new Point(20, y), Size = new Size(W - 40, 1), BackColor = Border };
    }

    private void SetRowHover(Panel row)
    {
        EventHandler enter = (_, _) => row.BackColor = BgRowHover;
        EventHandler leave = (_, _) => row.BackColor = BgCard;
        row.MouseEnter += enter;
        row.MouseLeave += leave;
        foreach (Control c in row.Controls)
        {
            c.MouseEnter += enter;
            c.MouseLeave += leave;
        }
    }

    // ── Rounded rectangle path ──
    private static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
    {
        var path = new GraphicsPath();
        int d = r * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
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
