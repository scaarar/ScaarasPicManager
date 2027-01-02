using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Forms;

// Steht in den Dateieigenschaften; die Update-Suche prueft daran die heruntergeladene Datei
[assembly: AssemblyFileVersion(MainForm.AppVersion)]

// Sprache Deutsch/Englisch. Jeder sichtbare Text steht als L.T("deutsch", "english") im Programm.
static class L
{
    static readonly Dictionary<string, string> toEn = new Dictionary<string, string>(), toDe = new Dictionary<string, string>();
    public static readonly string CfgPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScaarasPicManager.cfg");   // muss vor Load() stehen
    public static bool En = Load();

    // gespeicherte Wahl, sonst die Sprache von Windows
    static bool Load()
    {
        try
        {
            foreach (string l in File.ReadAllLines(CfgPath)) if (l.StartsWith("lang=")) return l == "lang=en";
        }
        catch { }
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "de";
    }

    public static string T(string de, string en)
    {
        lock (toEn)
        {
            toEn[de] = en;
            toDe[en] = de;
        }
        return En ? en : de;
    }

    // Schon angezeigten Text in die jetzige Sprache uebertragen (unbekannte Texte, z.B. Ordnerpfade, bleiben wie sie sind)
    public static string Swap(string text)
    {
        string r;
        lock (toEn) return text != null && (En ? toEn : toDe).TryGetValue(text, out r) ? r : text;
    }
}

// Flagge zum Umschalten der Sprache (wie bei Pixel Refresh); die gewaehlte leuchtet
class Flag : Control
{
    public bool English;
    public Color Accent = Color.White, Edge = Color.Gray, Back = Color.Black;
    public event EventHandler Picked;
    bool hover;

    public Flag()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
    }

    void Pick() { if (Picked != null) Picked(this, EventArgs.Empty); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) Pick(); base.OnMouseUp(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Pick(); base.OnKeyDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        float w = Width, h = Height;
        bool active = English == L.En, hot = hover || Focused;
        if (English)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(1, 33, 105));
            Color red = Color.FromArgb(200, 16, 46);
            Cross(g, Color.White, h * 0.22f, true); Cross(g, red, h * 0.09f, true);
            Cross(g, Color.White, h * 0.36f, false); Cross(g, red, h * 0.2f, false);
            g.SmoothingMode = SmoothingMode.None;
        }
        else
        {
            g.Clear(Color.Black);
            using (Brush b = new SolidBrush(Color.FromArgb(221, 0, 0))) g.FillRectangle(b, 0, h / 3, w, h / 3 + 1);
            using (Brush b = new SolidBrush(Color.FromArgb(255, 206, 0))) g.FillRectangle(b, 0, h * 2 / 3, w, h / 3 + 1);
        }
        if (!active) using (Brush b = new SolidBrush(Color.FromArgb(hot ? 60 : 150, Back))) g.FillRectangle(b, 0, 0, w, h);
        using (Pen pen = new Pen(active ? Accent : hot ? UI.Mix(Edge, Accent, 0.6) : Edge, 2))
        {
            pen.Alignment = PenAlignment.Inset;
            g.DrawRectangle(pen, 0, 0, Width, Height);
        }
    }

    void Cross(Graphics g, Color c, float size, bool diagonal)
    {
        float w = Width, h = Height;
        using (Pen p = new Pen(c, size))
        {
            if (diagonal) { g.DrawLine(p, 0, 0, w, h); g.DrawLine(p, 0, h, w, 0); }
            else { g.DrawLine(p, w / 2, 0, w / 2, h); g.DrawLine(p, 0, h / 2, w, h / 2); }
        }
    }
}

static class UI
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    // dunkle Scrollbalken (Windows 10/11)
    public static void DarkScroll(Control c)
    {
        try
        {
            if (c.IsHandleCreated) SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
            else c.HandleCreated += delegate
            {
                try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { }
            };
        }
        catch { }
    }

    public static Color Mix(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

// Abgerundeter Knopf mit Hover-Effekt (nutzt BackColor, ForeColor und FlatAppearance.BorderColor)
class RoundButton : Button
{
    public int Radius = 8;
    bool hover, down;

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 1;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color back = Parent != null ? Parent.BackColor : Color.Black;
        g.Clear(back);

        Color fill = BackColor;
        if (!Enabled) fill = UI.Mix(fill, back, 0.55);
        else if (down) fill = UI.Mix(fill, Color.Black, 0.20);
        else if (hover) fill = UI.Mix(fill, Color.White, 0.10);

        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UI.Round(r, Radius))
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
            if (FlatAppearance.BorderSize > 0)
            {
                Color edge = FlatAppearance.BorderColor;
                if (hover && Enabled) edge = UI.Mix(edge, Color.White, 0.30);
                using (Pen pen = new Pen(edge, 1)) g.DrawPath(pen, path);
            }
        }
        Color fore = Enabled ? ForeColor : UI.Mix(ForeColor, fill, 0.55);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

// Karte mit abgerundeten Ecken, feinem Rand und kleiner Titelzeile
class CardPanel : Panel
{
    public Color Fill = Color.Black, Edge = Color.Gray, TitleColor = Color.White, HintColor = Color.Gray;
    public string Title = "", Hint = "";
    public int Radius = 12;

    public CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UI.Round(r, Radius))
        {
            using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, path);
            using (Pen pen = new Pen(Edge, 1)) g.DrawPath(pen, path);
        }
        int x = 14;
        if (Title.Length > 0)
        {
            using (Font f = new Font("Segoe UI Semibold", 8.5f))
            {
                TextRenderer.DrawText(g, Title, f, new Point(x, 8), TitleColor, TextFormatFlags.NoPadding);
                Size ts = TextRenderer.MeasureText(g, Title, f, new Size(1000, 20), TextFormatFlags.NoPadding);
                x += ts.Width + 10;
            }
        }
        if (Hint.Length > 0)
        {
            using (Font f2 = new Font("Segoe UI", 8.5f))
                TextRenderer.DrawText(g, Hint, f2, new Point(x, 8), HintColor, TextFormatFlags.NoPadding);
        }
    }
}

// Abgerundeter Rahmen fuer ein Textfeld
class RoundBox : Panel
{
    public Color Fill = Color.Black, Edge = Color.Gray;
    public int Radius = 8;

    public RoundBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UI.Round(r, Radius))
        {
            using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, path);
            using (Pen pen = new Pen(Edge, 1)) g.DrawPath(pen, path);
        }
    }
}

class ComboItems
{
    internal List<string> list = new List<string>();
    public void Add(string s) { list.Add(s); }
    public void AddRange(string[] a) { list.AddRange(a); }
    public int Count { get { return list.Count; } }
}

class DarkColors : ProfessionalColorTable
{
    Color bg, hi, edge;
    public DarkColors(Color bg, Color hi, Color edge) { this.bg = bg; this.hi = hi; this.edge = edge; }
    public override Color ToolStripDropDownBackground { get { return bg; } }
    public override Color ImageMarginGradientBegin { get { return bg; } }
    public override Color ImageMarginGradientMiddle { get { return bg; } }
    public override Color ImageMarginGradientEnd { get { return bg; } }
    public override Color MenuItemSelected { get { return hi; } }
    public override Color MenuItemSelectedGradientBegin { get { return hi; } }
    public override Color MenuItemSelectedGradientEnd { get { return hi; } }
    public override Color MenuItemPressedGradientBegin { get { return hi; } }
    public override Color MenuItemPressedGradientMiddle { get { return hi; } }
    public override Color MenuItemPressedGradientEnd { get { return hi; } }
    public override Color MenuItemBorder { get { return hi; } }
    public override Color MenuBorder { get { return edge; } }
    public override Color SeparatorDark { get { return edge; } }
    public override Color SeparatorLight { get { return edge; } }
}

// Eigene Auswahlliste im dunklen, abgerundeten Stil (ersetzt die ComboBox)
class DarkCombo : Control
{
    public ComboItems Items = new ComboItems();
    public Color Fill = Color.Black, Edge = Color.Gray, Accent = Color.SkyBlue, MenuBack = Color.Black;
    public event EventHandler SelectedIndexChanged;
    int sel = -1;
    bool hover, open;

    public DarkCombo()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    public int SelectedIndex
    {
        get { return sel; }
        set
        {
            if (value < -1 || value >= Items.Count) value = -1;
            if (value == sel) return;
            sel = value;
            Invalidate();
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
        }
    }

    public object SelectedItem
    {
        get { return (sel >= 0 && sel < Items.Count) ? Items.list[sel] : null; }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        ShowMenu();
    }

    protected override bool IsInputKey(Keys keyData)
    {
        return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Up && sel > 0) SelectedIndex = sel - 1;
        else if (e.KeyCode == Keys.Down && sel < Items.Count - 1) SelectedIndex = sel + 1;
        else if (e.KeyCode == Keys.F4 || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) ShowMenu();
    }

    void ShowMenu()
    {
        if (Items.Count == 0) return;
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors(MenuBack, UI.Mix(MenuBack, Accent, 0.38), Edge));
        menu.BackColor = MenuBack;
        menu.ForeColor = ForeColor;
        menu.Font = Font;
        menu.ShowImageMargin = false;
        menu.ShowCheckMargin = false;
        for (int i = 0; i < Items.Count; i++)
        {
            int idx = i;
            ToolStripMenuItem mi = new ToolStripMenuItem(Items.list[i]);
            mi.ForeColor = i == sel ? Accent : ForeColor;
            mi.Padding = new Padding(8, 5, 8, 5);
            mi.Click += delegate { SelectedIndex = idx; };
            menu.Items.Add(mi);
        }
        menu.MinimumSize = new Size(Width, 0);
        menu.Closed += delegate { open = false; Invalidate(); };
        open = true;
        Invalidate();
        menu.Show(this, new Point(0, Height + 2));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color edge = (open || Focused) ? Accent : (hover ? UI.Mix(Edge, Color.White, 0.25) : Edge);
        using (GraphicsPath path = UI.Round(r, 8))
        {
            using (SolidBrush b = new SolidBrush(hover ? UI.Mix(Fill, Color.White, 0.04) : Fill)) g.FillPath(b, path);
            using (Pen pen = new Pen(edge, 1)) g.DrawPath(pen, path);
        }
        string text = SelectedItem as string;
        if (text == null) text = "";
        TextRenderer.DrawText(g, text, Font, new Rectangle(10, 0, Width - 32, Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        int cx = Width - 16, cy = Height / 2;
        using (Pen ap = new Pen(UI.Mix(ForeColor, Fill, 0.35), 1.8f))
        {
            ap.StartCap = LineCap.Round;
            ap.EndCap = LineCap.Round;
            g.DrawLines(ap, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
        }
    }
}

// Zahlenfeld mit - und + (ersetzt NumericUpDown)
class Stepper : Control
{
    public Color Fill = Color.Black, Edge = Color.Gray, Accent = Color.SkyBlue;
    decimal min = 0, max = 100, val = 0;
    int hot = 0;
    public event EventHandler ValueChanged;

    public Stepper()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    public decimal Minimum { get { return min; } set { min = value; if (val < min) val = min; Invalidate(); } }
    public decimal Maximum { get { return max; } set { max = value; if (val > max) val = max; Invalidate(); } }
    public decimal Value
    {
        get { return val; }
        set
        {
            if (value < min) value = min;
            if (value > max) value = max;
            if (value != val)
            {
                val = value;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = e.X < 30 ? -1 : (e.X > Width - 30 ? 1 : 0);
        if (h != hot) { hot = h; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hot = 0; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.X < 30) Value = val - 1;
        else if (e.X > Width - 30) Value = val + 1;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value = val + (e.Delta > 0 ? 1 : -1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UI.Round(r, 8))
        {
            using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, path);
            using (Pen pen = new Pen(Edge, 1)) g.DrawPath(pen, path);
        }
        int cy = Height / 2;
        using (Pen pm = new Pen(hot == -1 ? Accent : UI.Mix(ForeColor, Fill, 0.35), 1.8f))
            g.DrawLine(pm, 11, cy, 19, cy);
        using (Pen pp = new Pen(hot == 1 ? Accent : UI.Mix(ForeColor, Fill, 0.35), 1.8f))
        {
            g.DrawLine(pp, Width - 19, cy, Width - 11, cy);
            g.DrawLine(pp, Width - 15, cy - 4, Width - 15, cy + 4);
        }
        TextRenderer.DrawText(g, ((int)val).ToString(), Font, new Rectangle(28, 0, Width - 56, Height), ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

// Duenner, abgerundeter Fortschrittsbalken
class Bar : Control
{
    public Color Track = Color.Gray, Fillc = Color.SkyBlue;
    double v = 0;

    public Bar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public double Value
    {
        get { return v; }
        set { v = value < 0 ? 0 : (value > 1 ? 1 : value); Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UI.Round(r, Height / 2))
        using (SolidBrush b = new SolidBrush(Track))
            g.FillPath(b, path);
        if (v > 0)
        {
            int w = Math.Max(Height - 1, (int)((Width - 1) * v));
            using (GraphicsPath path2 = UI.Round(new Rectangle(0, 0, w, Height - 1), Height / 2))
            using (SolidBrush b2 = new SolidBrush(Fillc))
                g.FillPath(b2, path2);
        }
    }
}

// Haekchen im dunklen, abgerundeten Stil
class DarkCheck : CheckBox
{
    public Color Edge = Color.Gray, Accent = Color.SkyBlue, Dark = Color.Black;
    bool hover;

    public DarkCheck()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color back = Parent != null ? Parent.BackColor : BackColor;
        g.Clear(back);
        Rectangle box = new Rectangle(0, (Height - 18) / 2, 18, 18);
        using (GraphicsPath path = UI.Round(box, 5))
        {
            Color fill = Checked ? Accent : UI.Mix(back, Color.White, hover ? 0.12 : 0.07);
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
            Color edge = Checked ? Accent : (hover ? UI.Mix(Edge, Color.White, 0.30) : Edge);
            using (Pen pen = new Pen(edge, 1)) g.DrawPath(pen, path);
        }
        if (Checked)
        {
            using (Pen tick = new Pen(Dark, 2.2f))
            {
                tick.StartCap = LineCap.Round;
                tick.EndCap = LineCap.Round;
                tick.LineJoin = LineJoin.Round;
                g.DrawLines(tick, new PointF[] {
                    new PointF(box.X + 4.5f, box.Y + 9.5f),
                    new PointF(box.X + 7.6f, box.Y + 12.6f),
                    new PointF(box.X + 13.5f, box.Y + 5.8f) });
            }
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 26, Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

// Farbwahl in Form einer Tatze: grosser Ballen = Farbe 0, die vier Zehen = Farben 1 bis 4
class PawPicker : Control
{
    readonly Color[] colors;
    readonly string[] names;
    readonly GraphicsPath[] parts = new GraphicsPath[5];
    readonly ToolTip tip = new ToolTip();
    int hot = -1, selected = 0;
    public event Action<int> Picked;

    public PawPicker(Color[] colors, string[] names)
    {
        this.colors = colors;
        this.names = names;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public int Selected { get { return selected; } set { selected = value; Invalidate(); } }

    // Form auf einem Feld von 100 x 100, passend zur Groesse des Steuerelements
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        parts[0] = new GraphicsPath();
        parts[0].AddBeziers(new PointF[] {
            new PointF(50, 47), new PointF(66, 47), new PointF(82, 66), new PointF(82, 80),
            new PointF(82, 92), new PointF(72, 96), new PointF(62, 93), new PointF(54, 90), new PointF(46, 90), new PointF(38, 93),
            new PointF(28, 96), new PointF(18, 92), new PointF(18, 80), new PointF(18, 66), new PointF(34, 47), new PointF(50, 47) });
        parts[0].CloseFigure();
        float[,] toes = { { 14, 42, -24 }, { 36, 20, -8 }, { 64, 20, 8 }, { 86, 42, 24 } };
        for (int i = 0; i < 4; i++)
        {
            GraphicsPath g = new GraphicsPath();
            g.AddEllipse(toes[i, 0] - 12, toes[i, 1] - 16.5f, 24, 33);
            using (Matrix m = new Matrix())
            {
                m.RotateAt(toes[i, 2], new PointF(toes[i, 0], toes[i, 1]));
                g.Transform(m);
            }
            parts[i + 1] = g;
        }
        using (Matrix m = new Matrix())
        {
            float f = Math.Min(Width / 108f, Height / 100f);
            m.Scale(f, f);
            m.Translate(4, 0);
            foreach (GraphicsPath g in parts) g.Transform(m);
        }
        Invalidate();
    }

    int PartAt(Point p)
    {
        for (int i = 0; i < 5; i++) if (parts[i] != null && parts[i].IsVisible(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHot(PartAt(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHot(-1);
    }

    void SetHot(int i)
    {
        if (i == hot) return;
        hot = i;
        Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        tip.SetToolTip(this, i >= 0 ? names[i] : "");
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = PartAt(e.Location);
        if (e.Button == MouseButtons.Left && i >= 0 && Picked != null) Picked(i);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < 5; i++)
        {
            using (Brush b = new SolidBrush(i == hot ? UI.Mix(colors[i], Color.White, 0.30) : colors[i])) e.Graphics.FillPath(b, parts[i]);
            if (i == selected) using (Pen pen = new Pen(Color.White, 2.5f)) e.Graphics.DrawPath(pen, parts[i]);
        }
    }
}

class Job
{
    public string Name;
    public List<string> Files = new List<string>();
}

// Dialog: pro Unterordner einen eigenen Namen waehlen
class SubfolderForm : Form
{
    DataGridView grid;
    public List<string[]> Result = new List<string[]>();

    public SubfolderForm(List<string[]> rows, Color bg, Color panel, Color accent, Color fg, Icon icon)
    {
        Text = L.T("Namen pro Ordner", "Names per folder");
        ClientSize = new Size(620, 460);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 10);
        if (icon != null) Icon = icon;

        Label info = new Label();
        info.Text = L.T("Jeder Ordner bekommt seinen eigenen Namen f\u00fcr die Bilder und Videos, die direkt darin liegen. ", "Each folder gets its own name for the images and videos that are directly inside it. ") +
                    L.T("Standard ist der Ordnername. Entferne das H\u00e4kchen bei Ordnern, die \u00fcbersprungen werden sollen. ", "The default is the folder name. Untick any folders that should be skipped. ") +
                    L.T("Deine Eingaben werden gespeichert.", "Your entries are saved.");
        info.Location = new Point(15, 12);
        info.Size = new Size(590, 52);
        info.ForeColor = fg;
        Controls.Add(info);

        grid = new DataGridView();
        grid.Location = new Point(15, 70);
        grid.Size = new Size(590, 320);
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false;
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = bg;
        grid.GridColor = Color.FromArgb((bg.R * 3 + accent.R) / 4, (bg.G * 3 + accent.G) / 4, (bg.B * 3 + accent.B) / 4);
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = panel;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = accent;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = panel;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = accent;
        grid.DefaultCellStyle.BackColor = panel;
        grid.DefaultCellStyle.ForeColor = fg;
        grid.DefaultCellStyle.SelectionBackColor = accent;
        grid.DefaultCellStyle.SelectionForeColor = bg;
        grid.EditMode = DataGridViewEditMode.EditOnEnter;

        DataGridViewCheckBoxColumn cUse = new DataGridViewCheckBoxColumn();
        cUse.HeaderText = "";
        cUse.Width = 40;
        cUse.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        grid.Columns.Add(cUse);

        DataGridViewTextBoxColumn cFolder = new DataGridViewTextBoxColumn();
        cFolder.HeaderText = L.T("Ordner", "Folder");
        cFolder.ReadOnly = true;
        cFolder.FillWeight = 55;
        cFolder.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        grid.Columns.Add(cFolder);

        DataGridViewTextBoxColumn cName = new DataGridViewTextBoxColumn();
        cName.HeaderText = "Name";
        cName.FillWeight = 40;
        cName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        grid.Columns.Add(cName);

        DataGridViewTextBoxColumn cCount = new DataGridViewTextBoxColumn();
        cCount.HeaderText = L.T("Dateien", "Files");
        cCount.ReadOnly = true;
        cCount.Width = 70;
        cCount.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        grid.Columns.Add(cCount);

        foreach (string[] r in rows)
        {
            int count;
            int.TryParse(r[2], out count);
            string shown = r.Length > 3 ? r[3] : Path.GetFileName(r[0]);
            bool useRow = r.Length > 4 ? r[4] == "1" : count > 0;
            int idx = grid.Rows.Add(useRow, shown, r[1], r[2]);
            grid.Rows[idx].Tag = r[0];
        }
        Controls.Add(grid);
        UI.DarkScroll(grid);

        Button btnAll = MakeBtn(L.T("Alle an/aus", "All on/off"), 15, 405, 120, 38, panel, fg, accent);
        btnAll.Click += delegate
        {
            grid.EndEdit();
            bool anyOff = false;
            foreach (DataGridViewRow row in grid.Rows)
                if (!Convert.ToBoolean(row.Cells[0].Value)) { anyOff = true; break; }
            foreach (DataGridViewRow row in grid.Rows) row.Cells[0].Value = anyOff;
        };

        Button btnReset = MakeBtn(L.T("Name = Ordnername", "Name = folder name"), 145, 405, 170, 38, panel, fg, accent);
        btnReset.Click += delegate
        {
            grid.EndEdit();
            foreach (DataGridViewRow row in grid.Rows)
                row.Cells[2].Value = MainForm.SanitizeName(Path.GetFileName((string)row.Tag));
        };

        Button btnCancel = MakeBtn(L.T("Abbrechen", "Cancel"), 325, 405, 105, 38, panel, fg, accent);
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;

        Button btnOk = MakeBtn(L.T("Namen \u00fcbernehmen", "Apply names"), 430, 405, 175, 38, accent, bg, accent);
        btnOk.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnOk.Click += delegate { Confirm(); };
        AcceptButton = btnOk;
    }

    Button MakeBtn(string text, int x, int y, int w, int h, Color back, Color fore, Color border)
    {
        RoundButton b = new RoundButton();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, h);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = border;
        b.BackColor = back;
        b.ForeColor = fore;
        b.Cursor = Cursors.Hand;
        Controls.Add(b);
        return b;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int v = 1;
            DwmSetWindowAttribute(Handle, 20, ref v, 4);
            DwmSetWindowAttribute(Handle, 19, ref v, 4);
        }
        catch { }
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    void Confirm()
    {
        grid.EndEdit();
        List<string[]> chosen = new List<string[]>();
        foreach (DataGridViewRow row in grid.Rows)
        {
            bool use = Convert.ToBoolean(row.Cells[0].Value);
            string name = MainForm.SanitizeName(Convert.ToString(row.Cells[2].Value));
            if (name.Length == 0)
            {
                if (use)
                {
                    MessageBox.Show(L.T("Bitte gib f\u00fcr den Ordner \"", "Please enter a name for the folder \"") + Convert.ToString(row.Cells[1].Value) +
                                    L.T("\" einen Namen ein oder entferne das H\u00e4kchen.", "\" or untick it."),
                                    L.T("Name fehlt", "Name missing"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                name = MainForm.SanitizeName(Path.GetFileName(((string)row.Tag).TrimEnd('\\')));
                if (name.Length == 0) name = L.T("Bild", "Image");
            }
            chosen.Add(new string[] { (string)row.Tag, name, use ? "1" : "0" });
        }
        Result = chosen;
        DialogResult = DialogResult.OK;
        Close();
    }
}

// Frage-Fenster fuer Installieren / Deinstallieren (Ja-Knopf farbig, optional ein Haekchen)
class SetupForm : Form
{
    DarkCheck box;
    public bool Ticked { get { return box != null && box.Checked; } }

    public SetupForm(string title, string text, string tick, string yes, string no, Color bg, Color panel, Color accent, Color fg, Icon icon)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 10);
        if (icon != null) Icon = icon;

        Label info = new Label();
        info.Text = text;
        info.Location = new Point(18, 16);
        info.MaximumSize = new Size(444, 0);
        info.AutoSize = true;
        Controls.Add(info);
        int y = info.Top + info.GetPreferredSize(new Size(444, 0)).Height + 12;

        if (tick != null)
        {
            box = new DarkCheck();
            box.Text = tick;
            box.Location = new Point(20, y);
            box.Size = new Size(440, 28);
            box.ForeColor = fg;
            box.Accent = accent;
            box.Dark = bg;
            Controls.Add(box);
            y += 36;
        }

        RoundButton bNo = MakeBtn(no, 18, y + 4, 190, panel, fg);
        bNo.DialogResult = DialogResult.Cancel;
        CancelButton = bNo;
        RoundButton bYes = MakeBtn(yes, 220, y + 4, 242, accent, bg);
        bYes.DialogResult = DialogResult.OK;
        AcceptButton = bYes;
        ClientSize = new Size(480, y + 58);
        ActiveControl = bYes;
    }

    RoundButton MakeBtn(string text, int x, int y, int w, Color back, Color fore)
    {
        RoundButton b = new RoundButton();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, 38);
        b.BackColor = back;
        b.ForeColor = fore;
        b.FlatAppearance.BorderColor = back;
        b.Cursor = Cursors.Hand;
        Controls.Add(b);
        return b;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int v = 1; DwmSetWindowAttribute(Handle, 20, ref v, 4); }
        catch { }
    }
}

class ImgInfo
{
    public string Path;
    public long Size;
    public long Ticks;
    public ulong Hash;
    public bool HasHash;
    public int W, H;
    public int Role;      // 0 normal, 1 = gepruefte Datei, 2 = Fundstelle
    public string Note;
    public double Ratio { get { return H == 0 ? 1.0 : (double)W / H; } }
}

// Grosse, verstellbare Uebersicht aller Duplikat-Gruppen (Vorschau, Infos, Leuchteffekt, Auswahl zum Entfernen)
class DupForm : Form
{
    const int CW = 340;
    int ch = 296;
    List<List<bool>> defaults = new List<List<bool>>();
    public List<string> ToRemove = new List<string>();
    List<List<ImgInfo>> groups;
    List<List<CheckBox>> checks = new List<List<CheckBox>>();
    List<PictureBox> pics = new List<PictureBox>();
    List<Label> heads = new List<Label>();
    List<List<Panel>> cards = new List<List<Panel>>();
    List<Panel> bestCards = new List<Panel>();
    List<Panel> banners = new List<Panel>();
    public List<string[]> Moves = new List<string[]>();   // {Quelle, Ziel, altes Bild}: neues Bild uebernimmt Ordner und Namen
    List<int[]> plans = new List<int[]>();                // {Gruppe, behaltenes Bild, ersetztes Bild}   // "Ersetzen?"-Hinweise pro Gruppe (oder null)
    Panel scroll;
    Label count;
    Timer timer = new Timer();
    double phase = 0;

    public DupForm(List<List<ImgInfo>> groups, int totalGroups, string kind, bool checkMode, Color bg, Color panel, Color accent, Color fg, Icon icon)
    {
        this.groups = groups;
        bool exact = kind == "identisch";
        // Hoehe der Pfadzeile berechnen: der ganze Pfad soll sichtbar sein (darf mehrzeilig umbrechen)
        int pathH = 18;
        using (Font measureFont = new Font("Segoe UI", 8.5f))
        {
            foreach (List<ImgInfo> mgrp in groups)
                foreach (ImgInfo minfo in mgrp)
                {
                    string mdir = Path.GetDirectoryName(minfo.Path);
                    if (mdir == null) mdir = "";
                    Size msz = TextRenderer.MeasureText(mdir, measureFont, new Size(CW - 20, 2000),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    if (msz.Height + 4 > pathH) pathH = msz.Height + 4;
                }
        }
        int baseTop = checkMode ? 244 : 224;
        ch = baseTop + pathH + 72;
        Text = exact ? L.T("Doppelte Bilder gefunden", "Duplicate images found") : L.T("\u00c4hnliche Bilder gefunden", "Similar images found");
        ClientSize = new Size(1120, 740);
        MinimumSize = new Size(780, 540);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        MaximizeBox = true;
        ShowInTaskbar = false;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 10);
        DoubleBuffered = true;
        Opacity = 0;
        if (icon != null) Icon = icon;
        Color muted = Color.FromArgb(130, 145, 165);
        Color gold = Color.FromArgb(255, 196, 87);
        Color darker = Color.FromArgb(Math.Max(0, panel.R - 14), Math.Max(0, panel.G - 14), Math.Max(0, panel.B - 14));

        Label title = new Label();
        title.Text = checkMode ? L.T("Duplikat gefunden!", "Duplicate found!") : (exact ? L.T("Doppelte Bilder gefunden!", "Duplicate images found!") : L.T("\u00c4hnliche Bilder gefunden!", "Similar images found!"));
        title.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        title.ForeColor = accent;
        title.AutoSize = true;
        title.Location = new Point(18, 8);
        title.BackColor = Color.Transparent;
        Controls.Add(title);

        Label info = new Label();
        info.Text = (checkMode
            ? L.T("Das gepr\u00fcfte Bild gibt es schon im Ordner. In jeder Gruppe ist das gepr\u00fcfte Bild zum Entfernen vorgew\u00e4hlt, die leuchtenden Bilder sind die Fundstellen. Hat das gepr\u00fcfte Bild die h\u00f6here Aufl\u00f6sung, wirst du gefragt, ob du ersetzen willst. ", "The checked image already exists in the folder. In each group the checked image is preselected for removal, the glowing images are the matches. If the checked image has the higher resolution, you will be asked whether you want to replace. ")
            : exact
            ? L.T("Diese Dateien haben exakt denselben Inhalt. In jeder Gruppe bleibt die \u00e4lteste Datei erhalten (leuchtet), die neueren sind zum Entfernen markiert. Ist die neueste Datei h\u00f6her aufgel\u00f6st, wirst du gefragt, ob du ersetzen willst. ", "These files have exactly the same content. In each group the oldest file is kept (glowing), the newer ones are marked for removal. If the newest file has a higher resolution, you will be asked whether you want to replace. ")
            : L.T("Diese Bilder sehen gleich oder sehr \u00e4hnlich aus. In jeder Gruppe bleibt das \u00e4lteste Bild erhalten (leuchtet), die neueren sind zum Entfernen markiert. Hat das neueste Bild eine h\u00f6here Aufl\u00f6sung als das \u00e4lteste, wirst du gefragt, ob du ersetzen willst. ", "These images look the same or very similar. In each group the oldest image is kept (glowing), the newer ones are marked for removal. If the newest image has a higher resolution than the oldest, you will be asked whether you want to replace. ")) +
            L.T("Etiketten: Highest Res = h\u00f6chste Aufl\u00f6sung, Oldest = fr\u00fchestes Erstellungsdatum. Doppelklick auf ein Bild \u00f6ffnet es, \"Im Ordner zeigen\" markiert es im Explorer.", "Labels: Highest Res = highest resolution, Oldest = earliest creation date. Double-click an image to open it, \"Show in folder\" selects it in Explorer.") +
            (totalGroups > groups.Count ? L.T("  Angezeigt werden die ersten ", "  Showing the first ") + groups.Count + L.T(" von ", " of ") + totalGroups + L.T(" Gruppen.", " groups.") : "");
        info.Location = new Point(20, 52);
        info.Size = new Size(1080, 54);
        info.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        info.ForeColor = muted;
        info.BackColor = Color.Transparent;
        Controls.Add(info);

        scroll = new Panel();
        scroll.Location = new Point(15, 110);
        scroll.Size = new Size(1090, 570);
        scroll.AutoScroll = true;
        scroll.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        scroll.BackColor = bg;
        Controls.Add(scroll);
        UI.DarkScroll(scroll);

        ToolTip tt = new ToolTip();
        Cursor = Cursors.WaitCursor;
        for (int gi = 0; gi < groups.Count; gi++)
        {
            List<ImgInfo> g = groups[gi];
            if (!checkMode)
            {
                g.Sort(delegate(ImgInfo x1, ImgInfo y1)
                {
                    int cmp = File.GetCreationTime(x1.Path).CompareTo(File.GetCreationTime(y1.Path));
                    return cmp != 0 ? cmp : string.Compare(x1.Path, y1.Path, StringComparison.OrdinalIgnoreCase);
                });
            }
            Label head = new Label();
            string kindText = exact ? L.T("exakt gleich", "exactly identical") : L.T("\u00e4hnlich", "similar");
            if (checkMode)
                head.Text = L.T("Gepr\u00fcftes Bild ", "Checked image ") + (gi + 1) + L.T(" von ", " of ") + groups.Count + "   \u00b7   " +
                            (g.Count - 1) + L.T(" Fundstelle(n)   \u00b7   ", " match(es)   \u00b7   ") + kindText;
            else
                head.Text = L.T("Gruppe ", "Group ") + (gi + 1) + L.T(" von ", " of ") + groups.Count + "   \u00b7   " + g.Count + L.T(" Dateien   \u00b7   ", " files   \u00b7   ") + kindText;
            head.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            head.ForeColor = accent;
            head.AutoSize = true;
            head.BackColor = Color.Transparent;
            scroll.Controls.Add(head);
            heads.Add(head);

            List<CheckBox> row = new List<CheckBox>();
            List<Panel> cardRow = new List<Panel>();
            List<bool> defRow = new List<bool>();

            // Etiketten vorbereiten: hoechste Aufloesung / fruehestes Erstellungsdatum der Gruppe
            long minPx = long.MaxValue, maxPx = 0;
            DateTime minT = DateTime.MaxValue, maxT = DateTime.MinValue;
            DateTime[] created = new DateTime[g.Count];
            for (int qi = 0; qi < g.Count; qi++)
            {
                long pxl = (long)g[qi].W * g[qi].H;
                if (pxl < minPx) minPx = pxl;
                if (pxl > maxPx) maxPx = pxl;
                try { created[qi] = File.GetCreationTime(g[qi].Path); }
                catch { created[qi] = DateTime.MaxValue; }
                if (created[qi] < minT) minT = created[qi];
                if (created[qi] > maxT) maxT = created[qi];
            }

            // Standard: aelteste Datei bleibt, neuere werden zum Entfernen markiert.
            // Ausnahme: hat die neueste Datei eine hoehere Aufloesung als die aelteste -> beide bleiben, und es wird gefragt.
            int oldestIdx = 0, newestIdx = g.Count - 1;
            bool replaceOffer = false;
            string offerText = "";
            int keepIdx = 0;
            int replacedIdx = oldestIdx;
            if (checkMode)
            {
                long pickPx = (long)g[0].W * g[0].H;
                long foundMax = 0;
                int foundIdx = -1;
                for (int fq = 1; fq < g.Count; fq++)
                {
                    long fpx = (long)g[fq].W * g[fq].H;
                    if (foundIdx < 0 || fpx > foundMax) { foundMax = fpx; foundIdx = fq; }
                }
                replaceOffer = foundIdx > 0 && pickPx > foundMax;
                if (replaceOffer)
                    offerText = L.T("Das gepr\u00fcfte Bild hat eine h\u00f6here Aufl\u00f6sung (", "The checked image has a higher resolution (") + g[0].W + "\u00d7" + g[0].H +
                                L.T(" statt ", " instead of ") + g[foundIdx].W + "\u00d7" + g[foundIdx].H + L.T("). Ersetzen? Es \u00fcbernimmt Ordner und Namen der Fundstelle, die alte Datei kommt in den Papierkorb.", "). Replace? It takes over the folder and name of the match, the old file goes to the recycle bin.");
                keepIdx = 0;
                replacedIdx = foundIdx;
            }
            else
            {
                long oldPx = (long)g[oldestIdx].W * g[oldestIdx].H;
                long newPx = (long)g[newestIdx].W * g[newestIdx].H;
                replaceOffer = g.Count >= 2 && newPx > oldPx;
                if (replaceOffer)
                    offerText = L.T("Das neueste Bild hat eine h\u00f6here Aufl\u00f6sung (", "The newest image has a higher resolution (") + g[newestIdx].W + "\u00d7" + g[newestIdx].H +
                                L.T(" statt ", " instead of ") + g[oldestIdx].W + "\u00d7" + g[oldestIdx].H + L.T("). Ersetzen? Es \u00fcbernimmt Ordner und Namen des \u00e4ltesten, das alte kommt in den Papierkorb.", "). Replace? It takes over the folder and name of the oldest, the old one goes to the recycle bin.");
                keepIdx = newestIdx;
            }

            Panel banner = null;
            if (replaceOffer)
            {
                CardPanel bcard = new CardPanel();
                bcard.Radius = 10;
                bcard.Fill = panel;
                bcard.Edge = panel;
                banner = bcard;
                banner.Size = new Size(900, 54);
                banner.BackColor = panel;
                int gIdx = gi;
                int keepNow = keepIdx;
                int replacedNow = replacedIdx;
                Label bl = new Label();
                bl.Text = offerText;
                bl.AutoEllipsis = false;
                bl.Location = new Point(12, 5);
                bl.Size = new Size(550, 44);
                bl.ForeColor = gold;
                bl.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                tt.SetToolTip(bl, offerText);
                banner.Controls.Add(bl);

                Button yes = new RoundButton();
                yes.Text = L.T("Ja, ersetzen", "Yes, replace");
                yes.Location = new Point(575, 13);
                yes.Size = new Size(130, 28);
                yes.FlatStyle = FlatStyle.Flat;
                yes.FlatAppearance.BorderSize = 0;
                yes.BackColor = gold;
                yes.ForeColor = bg;
                yes.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                yes.Cursor = Cursors.Hand;
                Panel bannerRef = banner;
                yes.Click += delegate
                {
                    for (int kk = 0; kk < checks[gIdx].Count; kk++) checks[gIdx][kk].Checked = kk != keepNow;
                    plans.RemoveAll(delegate(int[] pl) { return pl[0] == gIdx; });
                    plans.Add(new int[] { gIdx, keepNow, replacedNow });
                    bannerRef.Visible = false;
                    Relayout();
                    UpdateCount();
                };
                banner.Controls.Add(yes);

                Button no = new RoundButton();
                no.Text = L.T("Nein, beide behalten", "No, keep both");
                no.Location = new Point(713, 13);
                no.Size = new Size(165, 28);
                no.FlatStyle = FlatStyle.Flat;
                no.FlatAppearance.BorderColor = gold;
                no.BackColor = panel;
                no.ForeColor = fg;
                no.Font = new Font("Segoe UI", 9);
                no.Cursor = Cursors.Hand;
                no.Click += delegate
                {
                    bannerRef.Visible = false;
                    Relayout();
                };
                banner.Controls.Add(no);

                banner.Paint += delegate(object bs, PaintEventArgs bp)
                {
                    Panel bpn = (Panel)bs;
                    double ba = (Math.Sin(phase * 1.3) + 1) / 2;
                    int bal = (int)(90 + 165 * ba);
                    if (bal > 255) bal = 255;
                    bp.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath bgp = UI.Round(new Rectangle(1, 1, bpn.Width - 3, bpn.Height - 3), 10))
                    using (Pen bpen = new Pen(Color.FromArgb(bal, gold), 2))
                        bp.Graphics.DrawPath(bpen, bgp);
                };
                scroll.Controls.Add(banner);
            }
            banners.Add(banner);
            for (int k = 0; k < g.Count; k++)
            {
                ImgInfo ii = g[k];
                string path = ii.Path;
                bool best = checkMode ? ii.Role == 2 : (k == oldestIdx || (replaceOffer && k == newestIdx));
                bool remove = !best;

                CardPanel card = new CardPanel();
                card.Size = new Size(CW, ch);
                card.BackColor = panel;
                card.Fill = panel;
                card.Edge = UI.Mix(bg, Color.White, 0.16);
                card.Radius = 10;
                card.Paint += delegate(object snd, PaintEventArgs pe)
                {
                    Panel pnl = (Panel)snd;
                    pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    if (best)
                    {
                        double a = (Math.Sin(phase) + 1) / 2;
                        for (int ring = 3; ring >= 1; ring--)
                        {
                            int al = (int)((50 + 150 * a) / ring);
                            if (al > 255) al = 255;
                            using (GraphicsPath gp = UI.Round(new Rectangle(2, 2, pnl.Width - 5, pnl.Height - 5), 10))
                            using (Pen pen = new Pen(Color.FromArgb(al, accent), 2 + ring * 3))
                                pe.Graphics.DrawPath(pen, gp);
                        }
                        using (GraphicsPath gp2 = UI.Round(new Rectangle(1, 1, pnl.Width - 3, pnl.Height - 3), 10))
                        using (Pen crisp = new Pen(accent, 2))
                            pe.Graphics.DrawPath(crisp, gp2);
                    }
                };
                scroll.Controls.Add(card);
                cardRow.Add(card);
                if (best) bestCards.Add(card);

                PictureBox pb = new PictureBox();
                pb.Location = new Point(10, 10);
                pb.Size = new Size(CW - 20, 150);
                pb.SizeMode = PictureBoxSizeMode.Zoom;
                pb.BackColor = darker;
                pb.Cursor = Cursors.Hand;
                pb.Image = MainForm.Thumb(path, CW - 20);
                pb.DoubleClick += delegate
                {
                    try { System.Diagnostics.Process.Start(path); } catch { }
                };
                tt.SetToolTip(pb, path + L.T("\n(Doppelklick \u00f6ffnet das Bild)", "\n(double-click opens the image)"));
                card.Controls.Add(pb);
                pics.Add(pb);

                bool hiRes = maxPx > minPx && (long)ii.W * ii.H == maxPx;
                bool oldest = minT < maxT && created[k] == minT;
                List<string> btxt = new List<string>();
                List<Color> bcol = new List<Color>();
                if (checkMode)
                {
                    btxt.Add(ii.Role == 1 ? L.T("Gepr\u00fcft", "Checked") : L.T("Schon da", "Existing"));
                    bcol.Add(ii.Role == 1 ? muted : accent);
                }
                if (hiRes) { btxt.Add("Highest Res"); bcol.Add(accent); }
                if (oldest) { btxt.Add("Oldest"); bcol.Add(gold); }
                int bx = 14, by = 14;
                for (int bi = 0; bi < btxt.Count; bi++)
                {
                    Label badge = new Label();
                    badge.AutoSize = false;
                    badge.Text = btxt[bi];
                    badge.TextAlign = ContentAlignment.MiddleCenter;
                    badge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                    int bw = TextRenderer.MeasureText(btxt[bi], badge.Font).Width + 10;
                    badge.Size = new Size(bw, 20);
                    if (bx + bw > 196) { bx = 14; by += 24; }
                    badge.Location = new Point(bx, by);
                    badge.BackColor = bcol[bi];
                    badge.ForeColor = bg;
                    card.Controls.Add(badge);
                    badge.BringToFront();
                    bx += bw + 4;
                }

                Label nm = new Label();
                nm.Text = Path.GetFileName(path);
                nm.AutoEllipsis = true;
                nm.Location = new Point(10, 164);
                nm.Size = new Size(CW - 20, 20);
                nm.ForeColor = fg;
                nm.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                tt.SetToolTip(nm, path);
                card.Controls.Add(nm);

                Label dim = new Label();
                dim.Text = (ii.W > 0 ? ii.W + "\u00d7" + ii.H + " \u00b7 " : "") + FormatSize(ii.Size);
                dim.Location = new Point(10, 184);
                dim.Size = new Size(CW - 20, 20);
                dim.ForeColor = muted;
                card.Controls.Add(dim);

                Label dt = new Label();
                dt.Text = L.T("Erstellt: ", "Created: ") + CreatedText(path);
                dt.Location = new Point(10, 204);
                dt.Size = new Size(CW - 20, 20);
                dt.ForeColor = muted;
                card.Controls.Add(dt);

                int ly = 224;
                if (checkMode)
                {
                    Label nt = new Label();
                    nt.Text = ii.Note != null ? ii.Note : "";
                    nt.AutoEllipsis = true;
                    nt.Location = new Point(10, 224);
                    nt.Size = new Size(CW - 20, 20);
                    nt.ForeColor = accent;
                    nt.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                    tt.SetToolTip(nt, nt.Text);
                    card.Controls.Add(nt);
                    ly = 244;
                }

                Label dir = new Label();
                dir.Text = Path.GetDirectoryName(path);
                dir.AutoEllipsis = false;
                dir.UseMnemonic = false;
                dir.Location = new Point(10, ly);
                dir.Size = new Size(CW - 20, pathH);
                dir.ForeColor = muted;
                dir.Font = new Font("Segoe UI", 8.5f);
                tt.SetToolTip(dir, Path.GetDirectoryName(path));
                card.Controls.Add(dir);

                Button show = new RoundButton();
                show.Text = L.T("Im Ordner zeigen", "Show in folder");
                show.Location = new Point(10, ly + pathH + 4);
                show.Size = new Size(CW - 20, 26);
                show.FlatStyle = FlatStyle.Flat;
                show.FlatAppearance.BorderColor = accent;
                show.BackColor = darker;
                show.ForeColor = fg;
                show.Font = new Font("Segoe UI", 9);
                show.Cursor = Cursors.Hand;
                show.Click += delegate { MainForm.ShowInExplorer(path); };
                card.Controls.Add(show);

                DarkCheck chk = new DarkCheck();
                chk.Accent = accent;
                chk.Edge = UI.Mix(bg, Color.White, 0.24);
                chk.Dark = bg;
                chk.Text = L.T("Entfernen", "Remove");
                chk.Checked = remove;
                chk.Location = new Point(10, ly + pathH + 36);
                chk.Size = new Size(CW - 20, 24);
                chk.ForeColor = fg;
                chk.CheckedChanged += delegate { UpdateCount(); };
                card.Controls.Add(chk);
                row.Add(chk);
                defRow.Add(remove);
            }
            checks.Add(row);
            cards.Add(cardRow);
            defaults.Add(defRow);
        }
        Cursor = Cursors.Default;

        count = new Label();
        count.Location = new Point(15, 702);
        count.Size = new Size(460, 28);
        count.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        count.ForeColor = muted;
        count.BackColor = Color.Transparent;
        Controls.Add(count);

        Button btnReset = new RoundButton();
        btnReset.Text = L.T("Vorauswahl zur\u00fccksetzen", "Reset selection");
        btnReset.Location = new Point(525, 696);
        btnReset.Size = new Size(200, 40);
        btnReset.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnReset.FlatStyle = FlatStyle.Flat;
        btnReset.FlatAppearance.BorderColor = accent;
        btnReset.BackColor = panel;
        btnReset.ForeColor = fg;
        btnReset.Click += delegate
        {
            for (int rg = 0; rg < checks.Count; rg++)
                for (int q = 0; q < checks[rg].Count; q++) checks[rg][q].Checked = defaults[rg][q];
            plans.Clear();
            foreach (Panel bn in banners) if (bn != null) bn.Visible = true;
            Relayout();
        };
        Controls.Add(btnReset);

        Button btnCancel = new RoundButton();
        btnCancel.Text = L.T("Abbrechen", "Cancel");
        btnCancel.Location = new Point(735, 696);
        btnCancel.Size = new Size(110, 40);
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.FlatStyle = FlatStyle.Flat;
        btnCancel.FlatAppearance.BorderColor = accent;
        btnCancel.BackColor = panel;
        btnCancel.ForeColor = fg;
        btnCancel.DialogResult = DialogResult.Cancel;
        Controls.Add(btnCancel);
        CancelButton = btnCancel;

        Button btnOk = new RoundButton();
        btnOk.Text = L.T("Markierte in den Papierkorb", "Move marked to recycle bin");
        btnOk.Location = new Point(855, 696);
        btnOk.Size = new Size(250, 40);
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.FlatStyle = FlatStyle.Flat;
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.BackColor = accent;
        btnOk.ForeColor = bg;
        btnOk.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnOk.Click += delegate { Confirm(); };
        Controls.Add(btnOk);

        scroll.SizeChanged += delegate { Relayout(); };
        Relayout();
        UpdateCount();

        timer.Interval = 40;
        timer.Tick += delegate
        {
            if (Opacity < 1) Opacity = Math.Min(1.0, Opacity + 0.08);
            phase += 0.15;
            foreach (Panel c in bestCards) c.Invalidate();
            foreach (Panel bn in banners) if (bn != null && bn.Visible) bn.Invalidate();
        };
        timer.Start();

        Shown += delegate
        {
            try { new ConfettiForm(this, accent, 45).Show(this); } catch { }
        };
    }

    // Karten je nach Fensterbreite neu anordnen
    void Relayout()
    {
        Point keepPos = new Point(-scroll.AutoScrollPosition.X, -scroll.AutoScrollPosition.Y);
        scroll.AutoScrollPosition = new Point(0, 0);
        int avail = scroll.ClientSize.Width;
        int per = Math.Max(1, (avail + 10) / (CW + 10));
        int y = 0;
        for (int gi = 0; gi < heads.Count; gi++)
        {
            heads[gi].Location = new Point(0, y);
            y += 30;
            if (banners[gi] != null && banners[gi].Visible)
            {
                banners[gi].Location = new Point(0, y);
                y += 62;
            }
            int x = 0;
            List<Panel> row = cards[gi];
            for (int k = 0; k < row.Count; k++)
            {
                if (k > 0 && k % per == 0) { x = 0; y += ch + 10; }
                row[k].Location = new Point(x, y);
                x += CW + 10;
            }
            y += ch + 26;
        }
        scroll.AutoScrollMinSize = new Size(0, y);
        scroll.AutoScrollPosition = keepPos;
    }

    static string CreatedText(string path)
    {
        try { return File.GetCreationTime(path).ToString(L.T("dd.MM.yyyy HH:mm", "yyyy-MM-dd HH:mm")); }
        catch { return L.T("unbekannt", "unknown"); }
    }

    static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024) return (bytes / (1024.0 * 1024.0)).ToString("0.0") + " MB";
        return Math.Max(1, bytes / 1024) + " KB";
    }

    void UpdateCount()
    {
        int n = 0;
        foreach (List<CheckBox> row in checks)
            foreach (CheckBox c in row) if (c.Checked) n++;
        count.Text = n + L.T(" Datei(en) zum Entfernen markiert", " file(s) marked for removal");
    }

    void Confirm()
    {
        List<string> remove = new List<string>();
        for (int gi = 0; gi < checks.Count; gi++)
        {
            int marked = 0;
            for (int k = 0; k < checks[gi].Count; k++)
            {
                if (checks[gi][k].Checked)
                {
                    marked++;
                    remove.Add(groups[gi][k].Path);
                }
            }
            if (marked == checks[gi].Count)
            {
                MessageBox.Show(L.T("In Gruppe ", "In group ") + (gi + 1) + L.T(" sind alle Bilder markiert. Mindestens ein Bild pro Gruppe muss bleiben.", " all images are marked. At least one image per group has to stay."),
                                L.T("Hinweis", "Note"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
        }
        if (remove.Count == 0)
        {
            MessageBox.Show(L.T("Es ist nichts zum Entfernen markiert.", "Nothing is marked for removal."), L.T("Hinweis", "Note"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        // "Ersetzen": das behaltene Bild uebernimmt Ordner und Namen des alten (Endung bleibt die des neuen Bildes)
        List<string[]> moves = new List<string[]>();
        foreach (int[] pl in plans)
        {
            int g2 = pl[0], keepI = pl[1], oldI = pl[2];
            if (g2 >= checks.Count) continue;
            if (checks[g2][keepI].Checked || !checks[g2][oldI].Checked) continue;
            string keepPath = groups[g2][keepI].Path;
            string oldPath = groups[g2][oldI].Path;
            string target = Path.Combine(Path.GetDirectoryName(oldPath),
                Path.GetFileNameWithoutExtension(oldPath) + Path.GetExtension(keepPath));
            if (string.Equals(keepPath, target, StringComparison.OrdinalIgnoreCase)) continue;
            moves.Add(new string[] { keepPath, target, oldPath });
        }
        Moves = moves;
        ToRemove = remove;
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        timer.Dispose();
        foreach (PictureBox pb in pics)
        {
            if (pb.Image != null) { pb.Image.Dispose(); pb.Image = null; }
        }
        base.OnFormClosed(e);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int v = 1;
            DwmSetWindowAttribute(Handle, 20, ref v, 4);
            DwmSetWindowAttribute(Handle, 19, ref v, 4);
        }
        catch { }
    }
}

class DupHit
{
    public string Pick;
    public List<string> Paths = new List<string>();
    public List<string> Notes = new List<string>();
}

// Kleiner Tatzen-Konfetti-Effekt (eigenes, durchsichtiges Fenster ueber dem Hauptfenster)
class ConfettiForm : Form
{
    class P { public float X, Y, Vx, Vy, A, Va, S; public Color C; }
    List<P> ps = new List<P>();
    Timer timer = new Timer();
    int ticks;

    public ConfettiForm(Form owner, Color accent, int count = 70)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = owner.RectangleToScreen(owner.ClientRectangle);
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;

        Random rnd = new Random();
        Color[] cols = { accent, Color.White, Color.FromArgb(255, 200, 120), Color.FromArgb(255, 150, 190) };
        for (int i = 0; i < count; i++)
        {
            P p = new P();
            p.X = rnd.Next(Width);
            p.Y = -rnd.Next(400);
            p.Vx = (float)(rnd.NextDouble() * 2 - 1);
            p.Vy = 3 + (float)rnd.NextDouble() * 4;
            p.A = rnd.Next(360);
            p.Va = (float)(rnd.NextDouble() * 10 - 5);
            p.S = 8 + rnd.Next(12);
            p.C = cols[rnd.Next(cols.Length)];
            ps.Add(p);
        }
        timer.Interval = 25;
        timer.Tick += delegate
        {
            ticks++;
            bool any = false;
            foreach (P p in ps)
            {
                p.X += p.Vx;
                p.Y += p.Vy;
                p.A += p.Va;
                if (p.Y < Height + 30) any = true;
            }
            Invalidate();
            if (!any || ticks > 160) { timer.Stop(); Close(); }
        };
        timer.Start();
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x80 | 0x20; // NOACTIVATE, TOOLWINDOW, TRANSPARENT
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        foreach (P p in ps)
        {
            if (p.Y > -20) MainForm.DrawPaw(e.Graphics, p.X, p.Y, p.S, p.A, p.C);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Dispose();
        base.OnFormClosed(e);
    }
}

public class MainForm : Form
{
    // Vor jeder Veroeffentlichung erhoehen; das Release auf GitHub muss dieselbe Nummer haben (z.B. v1.2)
    internal const string AppVersion = "1.2";

    static readonly string[] Exts = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".tif", ".tiff" };
    public static readonly string[] Formats = { L.T("Nicht umwandeln", "Don't convert"), "PNG", "JPG", "BMP", "GIF", "TIFF" };
    static string CfgPath = L.CfgPath;

    // Farbvarianten
    static readonly string[] ThemeNames = { L.T("Eisblau", "Ice blue"), L.T("Lila", "Purple"), L.T("Waldgr\u00fcn", "Forest green"), L.T("Sonnenuntergang", "Sunset"), L.T("Rosa", "Pink") };
    static readonly Color[] ThemeBg = {
        Color.FromArgb(24, 27, 34), Color.FromArgb(28, 24, 38), Color.FromArgb(20, 30, 26),
        Color.FromArgb(34, 24, 24), Color.FromArgb(34, 24, 32) };
    static readonly Color[] ThemePanel = {
        Color.FromArgb(40, 44, 56), Color.FromArgb(48, 42, 64), Color.FromArgb(34, 50, 44),
        Color.FromArgb(58, 40, 38), Color.FromArgb(58, 40, 54) };
    static readonly Color[] ThemeAccent = {
        Color.FromArgb(120, 195, 235), Color.FromArgb(190, 150, 240), Color.FromArgb(120, 220, 160),
        Color.FromArgb(255, 160, 90), Color.FromArgb(250, 150, 200) };

    static readonly Color Fg = Color.FromArgb(228, 233, 240);
    static readonly Color Muted = Color.FromArgb(130, 145, 165);

    Color Bg = ThemeBg[0];
    Color PanelCol = ThemePanel[0];
    Color Accent = ThemeAccent[0];
    Color CardCol = UI.Mix(ThemeBg[0], Color.White, 0.05);
    Color FieldCol = UI.Mix(ThemeBg[0], Color.White, 0.10);
    Color EdgeCol = UI.Mix(ThemeBg[0], Color.White, 0.17);
    int theme = 0;
    PawPicker paw;
    Label lblLang;
    Flag flagDe, flagEn;
    ToolTip hints;

    TextBox txtFolder, log;
    DarkCombo cmbMode, cmbFormat, cmbDup;
    int dupMode = 0;
    Dictionary<string, ImgInfo> hashCacheMem = null;
    Stepper numLen;
    RoundButton btnGo, btnDup, btnNames, btnCheck, btnSort, btnUndo, btnUndoRename, btnUpdate;
    RoundButton[] tabButtons;
    Control[][] tabPages;          // welche Karten zu welchem Karteireiter gehoeren
    DarkCheck chkMonth, chkWeek, chkDay, chkDateName, chkSortSub, chkVideo, chkVideoDir;
    DarkCombo cmbDate;
    // Fuer die Pruefung per Rechtsklick (CheckForm) laeuft dieses Fenster unsichtbar mit und meldet sich hierueber
    internal Action<double> ProgressHook;
    internal Action<List<DupHit>, bool> HitsHook;
    internal IWin32Window ModalOwner;
    internal Dictionary<string, string> CheckNotes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // warum ein Bild nicht pruefbar war
    bool busyNow = false;          // gerade laeuft eine Suche, Umbenennung oder Sortierung
    Label lblExample;
    string setSort = "1,0,0,0,0,0,0,0";   // Monate, Monatswochen, Tage, Datum im Namen, Unterordner, Datumsquelle, Videos, Video-Ordner
    Label lblLen;
    Bar bar;

    HashSet<string> skipFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    int setMode = 0, setLen = 12, setFmt = 0;
    Dictionary<string, string> folderNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    string lastFolder = "";
    bool loading = false;
    Size userSize = Size.Empty;   // Fenstergroesse, die der Nutzer eingestellt hat
    bool guardSize = false;

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int v = 1;
            DwmSetWindowAttribute(Handle, 20, ref v, 4);
            DwmSetWindowAttribute(Handle, 19, ref v, 4);
        }
        catch { }
    }

    // ---------- Tatzen ----------

    internal static void DrawPaw(Graphics g, float cx, float cy, float s, float angle, Color c)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angle);
        using (Brush b = new SolidBrush(c))
        {
            g.FillEllipse(b, -0.4f * s, -0.05f * s, 0.8f * s, 0.6f * s);
            float[,] toes = { { -0.5f, -0.25f }, { -0.18f, -0.55f }, { 0.18f, -0.55f }, { 0.5f, -0.25f } };
            for (int i = 0; i < 4; i++)
            {
                float x = toes[i, 0] * s, y = toes[i, 1] * s;
                g.FillEllipse(b, x - 0.14f * s, y - 0.18f * s, 0.28f * s, 0.36f * s);
            }
        }
        g.Restore(st);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int W = ClientSize.Width, H = ClientSize.Height;
        Color trail = Color.FromArgb(110, Accent);
        DrawPaw(g, 40, H - 24, 13, 20, trail);
        DrawPaw(g, 80, H - 32, 13, -20, trail);
        DrawPaw(g, 120, H - 24, 13, 20, trail);
        DrawPaw(g, W - 120, H - 32, 13, 20, trail);
        DrawPaw(g, W - 80, H - 24, 13, -20, trail);
        DrawPaw(g, W - 40, H - 32, 13, 20, trail);
    }

    // ---------- Oberflaeche ----------

    Label MakeLabel(string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(x, y);
        l.AutoSize = true;
        l.BackColor = Color.Transparent;
        l.Tag = "label";
        Controls.Add(l);
        return l;
    }

    TextBox MakeBox(int x, int y, int w)
    {
        TextBox t = new TextBox();
        t.Location = new Point(x, y);
        t.Size = new Size(w, 28);
        t.BorderStyle = BorderStyle.FixedSingle;
        t.Tag = "box";
        Controls.Add(t);
        return t;
    }

    ComboBox MakeCombo(int x, int y, int w, ComboBoxStyle style)
    {
        ComboBox c = new ComboBox();
        c.DropDownStyle = style;
        c.FlatStyle = FlatStyle.Flat;
        c.Location = new Point(x, y);
        c.Size = new Size(w, 28);
        c.Tag = "box";
        Controls.Add(c);
        return c;
    }

    Label Lbl(Control host, string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(x, y);
        l.AutoSize = true;
        l.BackColor = Color.Transparent;
        l.Font = new Font("Segoe UI", 9);
        l.Tag = "muted";
        host.Controls.Add(l);
        return l;
    }

    RoundButton Btn(Control host, string text, int x, int y, int w, int h, string role)
    {
        RoundButton b = new RoundButton();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, h);
        b.Font = new Font("Segoe UI Semibold", 9.5f);
        b.Cursor = Cursors.Hand;
        b.Tag = role;
        host.Controls.Add(b);
        return b;
    }

    CardPanel Card(string title, string hint, int y, int h)
    {
        CardPanel c = new CardPanel();
        c.Title = title;
        c.Hint = hint;
        c.Location = new Point(20, y);
        c.Size = new Size(500, h);
        c.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(c);
        return c;
    }

    DarkCombo Combo(Control host, int x, int y, int w, int h)
    {
        DarkCombo c = new DarkCombo();
        c.Location = new Point(x, y);
        c.Size = new Size(w, h);
        c.Font = Font;
        host.Controls.Add(c);
        return c;
    }

    // Textfeld in abgerundetem Rahmen
    TextBox Field(Control host, int x, int y, int w, int h, bool multi)
    {
        RoundBox box = new RoundBox();
        box.Location = new Point(x, y);
        box.Size = new Size(w, h);
        box.Tag = "field";
        TextBox t = new TextBox();
        t.BorderStyle = BorderStyle.None;
        if (multi)
        {
            t.Multiline = true;
            t.ReadOnly = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.Font = new Font("Consolas", 9);
            t.Location = new Point(10, 8);
            t.Size = new Size(w - 20, h - 16);
            t.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        }
        else
        {
            t.Font = Font;
            t.Location = new Point(10, Math.Max(2, (h - t.PreferredHeight) / 2));
            t.Width = w - 20;
            t.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        }
        t.Enter += delegate { box.Edge = Accent; box.Invalidate(); };
        t.Leave += delegate { box.Edge = EdgeCol; box.Invalidate(); };
        box.Controls.Add(t);
        host.Controls.Add(box);
        return t;
    }

    // Ueberschrift einer Kategorie mit duenner Linie darunter
    Label MakeSection(string text, int y)
    {
        Label l = MakeLabel(text, 20, y);
        l.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        l.Tag = "title";
        Panel line = new Panel();
        line.Location = new Point(20, y + 25);
        line.Size = new Size(500, 1);
        line.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        line.Tag = "line";
        Controls.Add(line);
        return l;
    }

    Button MakeButton(string text, int x, int y, int w, int h, string role)
    {
        Button b = new Button();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, h);
        b.FlatStyle = FlatStyle.Flat;
        b.Cursor = Cursors.Hand;
        b.Tag = role;
        Controls.Add(b);
        return b;
    }

    CheckBox MakeCheck(string text, int x, int y, int w)
    {
        CheckBox c = new CheckBox();
        c.Text = text;
        c.Location = new Point(x, y);
        c.Size = new Size(w, 26);
        c.BackColor = Color.Transparent;
        c.Tag = "check";
        Controls.Add(c);
        return c;
    }

    void StyleControl(Control c)
    {
        CardPanel cp = c as CardPanel;
        if (cp != null)
        {
            cp.Fill = CardCol;
            cp.BackColor = CardCol;
            cp.Edge = EdgeCol;
            cp.TitleColor = Accent;
            cp.HintColor = Muted;
            cp.Invalidate();
            foreach (Control ch in cp.Controls) StyleControl(ch);
            return;
        }
        RoundBox rb = c as RoundBox;
        if (rb != null)
        {
            Color f = (rb.Tag as string) == "logfield" ? UI.Mix(Bg, Color.Black, 0.30) : FieldCol;
            rb.Fill = f;
            rb.BackColor = f;
            rb.Edge = EdgeCol;
            foreach (Control ch in rb.Controls) { ch.BackColor = f; ch.ForeColor = Fg; }
            rb.Invalidate();
            return;
        }
        DarkCombo dc = c as DarkCombo;
        if (dc != null)
        {
            dc.Fill = FieldCol; dc.BackColor = FieldCol; dc.Edge = EdgeCol; dc.Accent = Accent;
            dc.MenuBack = FieldCol; dc.ForeColor = Fg;
            dc.Invalidate();
            return;
        }
        Stepper st = c as Stepper;
        if (st != null)
        {
            st.Fill = FieldCol; st.BackColor = FieldCol; st.Edge = EdgeCol; st.Accent = Accent; st.ForeColor = Fg;
            st.Invalidate();
            return;
        }
        Bar br = c as Bar;
        if (br != null)
        {
            br.Track = UI.Mix(Bg, Color.White, 0.10);
            br.Fillc = Accent;
            br.Invalidate();
            return;
        }

        Flag fl = c as Flag;
        if (fl != null)
        {
            fl.Accent = Accent; fl.Edge = EdgeCol; fl.Back = Bg;
            fl.Invalidate();
            return;
        }

        DarkCheck dk = c as DarkCheck;
        if (dk != null)
        {
            dk.BackColor = CardCol; dk.ForeColor = dk.Enabled ? Fg : UI.Mix(CardCol, Color.White, 0.30); dk.Edge = UI.Mix(EdgeCol, Color.White, dk.Enabled ? 0.15 : 0); dk.Accent = Accent; dk.Dark = Bg;
            dk.Invalidate();
            return;
        }

        string role = c.Tag as string;
        if (role == null) return;
        switch (role)
        {
            case "label": case "check": c.ForeColor = Fg; break;
            case "muted": c.ForeColor = Muted; break;
            case "line":
                c.BackColor = Color.FromArgb((Bg.R * 2 + Accent.R) / 3, (Bg.G * 2 + Accent.G) / 3, (Bg.B * 2 + Accent.B) / 3);
                break;
            case "title": c.ForeColor = Accent; break;
            case "box": c.BackColor = PanelCol; c.ForeColor = Fg; break;
            case "btn":
                c.BackColor = FieldCol; c.ForeColor = Fg;
                ((Button)c).FlatAppearance.BorderColor = EdgeCol;
                break;
            case "tab":   // ausgewaehlter Karteireiter: nur farbig umrandet
                c.BackColor = FieldCol; c.ForeColor = Fg;
                ((Button)c).FlatAppearance.BorderColor = Accent;
                break;
            case "go":
                c.BackColor = Accent; c.ForeColor = Bg;
                ((Button)c).FlatAppearance.BorderSize = 0;
                break;
            case "log":
                c.BackColor = Color.FromArgb(Math.Max(0, Bg.R - 8), Math.Max(0, Bg.G - 8), Math.Max(0, Bg.B - 8));
                c.ForeColor = Fg;
                break;
        }
    }

    void ApplyTheme(int idx)
    {
        if (idx < 0 || idx >= ThemeNames.Length) idx = 0;
        theme = idx;
        Bg = ThemeBg[idx];
        PanelCol = ThemePanel[idx];
        Accent = ThemeAccent[idx];
        CardCol = UI.Mix(Bg, Color.White, 0.05);
        FieldCol = UI.Mix(Bg, Color.White, 0.10);
        EdgeCol = UI.Mix(Bg, Color.White, 0.17);
        BackColor = Bg;
        ForeColor = Fg;
        foreach (Control c in Controls) StyleControl(c);
        paw.Selected = idx;
        Invalidate();
    }

    // Programmbild sauber auf die gewuenschte Groesse verkleinert (PictureBox selbst verkleinert zu grob)
    internal static Bitmap Sticker(int size)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("sticker.png"))
        {
            if (s == null) return null;
            using (Bitmap src = new Bitmap(s))
            {
                Bitmap b = new Bitmap(size, size);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, new Rectangle(0, 0, size, size));
                }
                return b;
            }
        }
    }

    public MainForm()
    {
        Text = "ScaarasPicManager";
        ClientSize = new Size(540, 780);
        MinimumSize = SizeFromClientSize(new Size(540, 780));
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        ResizeRedraw = true;
        Font = new Font("Segoe UI", 10);
        DoubleBuffered = true;
        AllowDrop = true;

        LoadConfig();

        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        PictureBox pic = new PictureBox();
        pic.Image = Sticker(148);
        pic.SizeMode = PictureBoxSizeMode.Zoom;
        pic.BackColor = Color.Transparent;
        pic.Location = new Point(14, 6);
        pic.Size = new Size(148, 148);
        Controls.Add(pic);

        Label title = MakeLabel("ScaarasPicManager", 168, 16);
        title.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        title.Tag = "title";

        Label sub = new Label();
        sub.Text = L.T("Bilder und Videos umbenennen und nach Datum sortieren, Bilder umwandeln und Duplikate finden. Mit R\u00fcckg\u00e4ngig-Funktion und Rechtsklick-Men\u00fc.", "Rename images and videos, sort them by date, convert images and find duplicates. With undo and right-click menu.");
        sub.Font = new Font("Segoe UI", 9.5f);
        sub.Location = new Point(170, 56);
        sub.Size = new Size(240, 70);
        sub.BackColor = Color.Transparent;
        sub.Tag = "muted";
        Controls.Add(sub);

        // Sprache
        ToolTip tt = hints = new ToolTip();
        lblLang = Lbl(this, L.T("Sprache:", "Language:"), 170, 130);
        lblLang.Font = sub.Font;
        flagDe = MakeFlag(false, "Deutsch");
        flagEn = MakeFlag(true, "English");
        PlaceFlags();

        // Farbwahl oben rechts
        Label choose = new Label();
        choose.Text = L.T("W\u00e4hle deine Farbe", "Choose Your Color");
        choose.Font = new Font("Segoe UI Semibold", 9);
        choose.TextAlign = ContentAlignment.MiddleCenter;
        choose.BackColor = Color.Transparent;
        choose.Location = new Point(412, 18);
        choose.Size = new Size(122, 20);
        choose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        choose.Tag = "title";
        Controls.Add(choose);

        paw = new PawPicker(ThemeAccent, ThemeNames);
        paw.Location = new Point(429, 44);
        paw.Size = new Size(89, 82);
        paw.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        paw.Picked += delegate(int idx) { ApplyTheme(idx); SaveConfig(); };
        Controls.Add(paw);
        ActiveControl = paw;   // sonst waere beim Start eine Flagge ausgewaehlt und ein Tastendruck koennte die Sprache umstellen

        // ----- Karte: Ordner -----
        CardPanel cardFolder = Card(L.T("ORDNER", "FOLDER"), L.T("einfach ins Fenster ziehen, mit + weitere dazunehmen", "just drag it into the window, add more with +"), 156, 64);
        txtFolder = Field(cardFolder, 14, 28, 326, 30, false);
        txtFolder.Parent.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        RoundButton btnBrowse = Btn(cardFolder, L.T("W\u00e4hlen...", "Browse..."), 386, 28, 100, 30, "btn");
        btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBrowse.Click += delegate
        {
            using (FolderBrowserDialog fb = new FolderBrowserDialog())
            {
                List<string> cur = SplitFolders(txtFolder.Text);
                if (cur.Count > 0 && Directory.Exists(cur[0])) fb.SelectedPath = cur[0];
                if (fb.ShowDialog() == DialogResult.OK)
                {
                    txtFolder.Text = fb.SelectedPath;
                    lastFolder = fb.SelectedPath;
                }
            }
        };
        tt.SetToolTip(btnBrowse, L.T("W\u00e4hlt einen Ordner aus (ersetzt die bisherige Auswahl)", "Selects a folder (replaces the current selection)"));

        RoundButton btnAdd = Btn(cardFolder, "+", 348, 28, 30, 30, "btn");
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Click += delegate
        {
            using (FolderBrowserDialog fb = new FolderBrowserDialog())
            {
                fb.Description = L.T("Weiteren Ordner dazunehmen (auch von einer anderen Festplatte)", "Add another folder (also from a different drive)");
                if (fb.ShowDialog() == DialogResult.OK) AddFolder(fb.SelectedPath);
            }
        };
        tt.SetToolTip(btnAdd, L.T("Nimmt einen weiteren Ordner dazu, auch von einer anderen Festplatte", "Adds another folder, also from a different drive"));
        txtFolder.TextChanged += delegate
        {
            tt.SetToolTip(txtFolder, string.Join("\n", SplitFolders(txtFolder.Text).ToArray()));
        };

        // ----- Karte: Namensgebung -----
        CardPanel cardNames = Card(L.T("NAMENSGEBUNG", "NAMING"), "", 268, 70);
        Lbl(cardNames, L.T("Benennung", "Naming"), 148, 35);
        cmbMode = Combo(cardNames, 218, 28, 124, 30);
        cmbMode.Items.Add(L.T("Zufallscode", "Random"));
        cmbMode.Items.Add(L.T("Laufende Nr.", "Numbered"));
        cmbMode.SelectedIndex = 0;

        lblLen = Lbl(cardNames, L.T("L\u00e4nge", "Length"), 352, 35);
        numLen = new Stepper();
        numLen.Minimum = 1;
        numLen.Maximum = 32;
        numLen.Value = 12;
        numLen.Font = Font;
        numLen.Location = new Point(394, 28);
        numLen.Size = new Size(92, 30);
        cardNames.Controls.Add(numLen);

        cmbMode.SelectedIndexChanged += delegate
        {
            UpdateModeUi();
            if (!loading) numLen.Value = cmbMode.SelectedIndex == 1 ? 3 : 12;
        };

        btnNames = Btn(cardNames, L.T("Namen anpassen", "Edit names"), 14, 28, 122, 30, "btn");
        btnNames.Click += delegate { EditNames(); };
        tt.SetToolTip(btnNames, L.T("Zeigt den Hauptordner und alle Unterordner. Jeder Ordner bekommt seinen eigenen Namen (Standard: der Ordnername).", "Shows the main folder and all subfolders. Each folder gets its own name (default: the folder name)."));

        // ----- Karte: Umwandlung -----
        CardPanel cardConv = Card(L.T("UMWANDLUNG", "CONVERSION"), L.T("Original kommt danach in den Papierkorb", "original goes to the recycle bin afterwards"), 346, 70);
        Lbl(cardConv, L.T("Umwandeln in", "Convert to"), 14, 35);
        cmbFormat = Combo(cardConv, 104, 28, 200, 30);
        cmbFormat.Items.AddRange(Formats);
        cmbFormat.SelectedIndex = 0;

        btnGo = Btn(this, L.T("Los geht's!", "Let's go!"), 20, 424, 500, 44, "go");
        btnGo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        btnGo.Font = new Font("Segoe UI Semibold", 11.5f);
        btnGo.Radius = 10;
        btnGo.Click += delegate { Run(); };
        tt.SetToolTip(btnGo, L.T("Benennt die Bilder und Videos im Hauptordner und in allen Unterordnern, jeder Ordner mit seinem eigenen Namen.", "Renames the images and videos in the main folder and all subfolders, each folder with its own name."));

        btnUndoRename = Btn(this, "", 20, 473, 500, 28, "btn");
        btnUndoRename.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        btnUndoRename.Click += delegate { UndoLast(true); };
        tt.SetToolTip(btnUndoRename, L.T("Gibt den Bildern ihre alten Namen zur\u00fcck. Umgewandelte Bilder kommen in den Papierkorb, die Originale werden von dort zur\u00fcckgeholt.", "Gives the images their old names back. Converted images go to the recycle bin and the originals are restored from there."));

        // ----- Karte: Duplikatsuche -----
        CardPanel cardDup = Card(L.T("DUPLIKATSUCHE", "DUPLICATE SEARCH"), "", 508, 108);
        cmbDup = Combo(cardDup, 14, 28, 472, 30);
        cmbDup.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        cmbDup.Items.Add(L.T("Exakt (nur identische Dateien)", "Exact (identical files only)"));
        cmbDup.Items.Add(L.T("\u00c4hnlich \u2013 streng (anderes Format/Gr\u00f6\u00dfe)", "Similar \u2013 strict (different format/size)"));
        cmbDup.Items.Add(L.T("\u00c4hnlich \u2013 normal", "Similar \u2013 normal"));
        cmbDup.Items.Add(L.T("\u00c4hnlich \u2013 locker (auch leicht bearbeitet)", "Similar \u2013 loose (also slightly edited)"));
        cmbDup.SelectedIndex = Math.Min(Math.Max(dupMode, 0), 3);
        tt.SetToolTip(cmbDup, L.T("Exakt: findet nur Dateien mit identischem Inhalt. \u00c4hnlich: erkennt dasselbe Bild auch in anderem Format oder anderer Gr\u00f6\u00dfe. Je lockerer, desto mehr Treffer (und mehr falsche).", "Exact: only finds files with identical content. Similar: also recognizes the same image in a different format or size. The looser, the more matches (and the more wrong ones)."));

        btnDup = Btn(cardDup, L.T("Duplikate", "Duplicates"), 14, 68, 230, 32, "go");
        btnDup.Click += delegate { FindDuplicates(); };
        tt.SetToolTip(btnDup, L.T("Sucht im Hauptordner und allen Unterordnern nach doppelten Bildern", "Searches the main folder and all subfolders for duplicate images"));

        btnCheck = Btn(cardDup, L.T("Bild pr\u00fcfen", "Check image"), 256, 68, 230, 32, "go");
        btnCheck.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCheck.Click += delegate { CheckImages(); };
        tt.SetToolTip(btnCheck, L.T("W\u00e4hle einzelne Bilder von irgendwo aus und pr\u00fcfe, ob es sie schon im Ordner (mit allen Unterordnern) gibt", "Pick individual images from anywhere and check whether they already exist in the folder (including all subfolders)"));

        BuildSortPage(tt, cardNames, cardConv, cardDup);

        bar = new Bar();
        bar.Location = new Point(20, 624);
        bar.Size = new Size(500, 6);
        bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(bar);

        log = Field(this, 20, 638, 500, 86, true);
        log.Parent.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        log.Parent.Tag = "logfield";
        UI.DarkScroll(log);

        btnUpdate = Btn(this, L.T("Nach Updates suchen", "Check for updates"), 185, 730, 170, 26, "btn");
        btnUpdate.Font = new Font("Segoe UI Semibold", 9);
        btnUpdate.Anchor = AnchorStyles.Bottom;
        btnUpdate.Click += delegate { CheckUpdate(); };
        tt.SetToolTip(btnUpdate, L.T("Schaut auf GitHub nach, ob es eine neuere Version gibt, und installiert sie auf Wunsch", "Checks GitHub for a newer version and installs it if you like"));

        Label footer = new Label();
        footer.Text = "Version " + AppVersion;
        footer.Font = new Font("Segoe UI", 9, FontStyle.Italic);
        footer.TextAlign = ContentAlignment.MiddleCenter;
        footer.BackColor = Color.Transparent;
        footer.Location = new Point(140, 757);
        footer.Size = new Size(260, 20);
        footer.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        footer.Tag = "muted";
        Controls.Add(footer);

        // gespeicherte Einstellungen anwenden
        txtFolder.Text = lastFolder;
        loading = true;
        cmbMode.SelectedIndex = setMode == 1 ? 1 : 0;
        UpdateModeUi();
        decimal lenValue = setLen;
        if (lenValue < numLen.Minimum) lenValue = numLen.Minimum;
        if (lenValue > numLen.Maximum) lenValue = numLen.Maximum;
        numLen.Value = lenValue;
        cmbFormat.SelectedIndex = (setFmt >= 0 && setFmt < Formats.Length) ? setFmt : 0;
        loading = false;

        ApplyTheme(theme);

        // gespeicherte Fenstergroesse wiederherstellen und gegen ungewolltes Schrumpfen absichern
        if (!userSize.IsEmpty)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w2 = Math.Min(Math.Max(userSize.Width, MinimumSize.Width), wa.Width);
            int h2 = Math.Min(Math.Max(userSize.Height, MinimumSize.Height), wa.Height);
            Size = new Size(w2, h2);
        }
        userSize = Size;
        SizeChanged += delegate
        {
            if (!guardSize && WindowState == FormWindowState.Normal && Visible) userSize = Size;
        };
        Shown += delegate { if (WindowState == FormWindowState.Normal) userSize = Size; };

        // Drag & Drop auf das Fenster und alle Bedienelemente
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        foreach (Control c in Controls) WireDrop(c);

        FormClosing += delegate { SaveConfig(); };

        // Benennung und Umwandlung sofort merken: "Ausschneiden mit Manager-Settings" im Rechtsklick-Menue liest die gespeicherten Werte
        EventHandler keep = delegate { SaveConfig(); };
        cmbMode.SelectedIndexChanged += keep;
        cmbFormat.SelectedIndexChanged += keep;
        numLen.ValueChanged += keep;
        // inzwischen kann per Rechtsklick etwas ausgeschnitten und eingefuegt worden sein
        Activated += delegate { if (!busyNow) UpdateUndo(); };
    }

    // ---------- Sprache ----------

    Flag MakeFlag(bool english, string name)
    {
        Flag f = new Flag();
        f.English = english;
        f.Size = new Size(27, 18);
        f.AccessibleName = name;
        f.Picked += delegate { SetLanguage(english); };
        hints.SetToolTip(f, name);
        Controls.Add(f);
        return f;
    }

    void PlaceFlags()
    {
        flagDe.Location = new Point(lblLang.Left + lblLang.PreferredWidth + 6, 130);
        flagEn.Location = new Point(flagDe.Right + 6, 130);
    }

    void SetLanguage(bool english)
    {
        if (busyNow || L.En == english) return;
        L.En = english;
        SuspendLayout();
        SwapTexts(this);
        for (int i = 0; i < ThemeNames.Length; i++) ThemeNames[i] = L.Swap(ThemeNames[i]);
        ShowVideoHint();
        PlaceFlags();
        UpdateUndo();
        UpdateExample();
        ResumeLayout();
        Invalidate(true);
        SaveConfig();
        try { if (SamePath(Application.ExecutablePath, InstalledExe) && MenuInstalled()) SetMenu(true); } catch { }   // Rechtsklick-Menue
    }

    void SwapTexts(Control host)
    {
        foreach (Control c in host.Controls)
        {
            if (c is TextBox) continue;   // Eingaben und Meldungsfeld
            string tip = hints.GetToolTip(c);
            if (tip.Length > 0) hints.SetToolTip(c, L.Swap(tip));
            DarkCombo combo = c as DarkCombo;
            CardPanel card = c as CardPanel;
            if (combo != null) { for (int i = 0; i < combo.Items.Count; i++) combo.Items.list[i] = L.Swap(combo.Items.list[i]); }
            else if (card != null) { card.Title = L.Swap(card.Title); card.Hint = L.Swap(card.Hint); }
            else if (c.Text.Length > 0) c.Text = L.Swap(c.Text);
            SwapTexts(c);
        }
    }

    void ShowVideoHint()
    {
        hints.SetToolTip(chkVideo, L.T("Videos kommen in dieselben Datumsordner wie die Bilder (", "Videos go into the same date folders as the images (") + string.Join(" ", VideoExts).Replace(".", "") + ")");
    }

    // ---------- Karteikarte "Nach Datum sortieren" ----------

    DarkCheck Check(Control host, string text, int x, int y, int w, bool on)
    {
        DarkCheck c = new DarkCheck();
        c.Text = text;
        c.Location = new Point(x, y);
        c.Size = new Size(w, 26);
        c.Font = Font;
        c.Checked = on;
        host.Controls.Add(c);
        return c;
    }

    void BuildSortPage(ToolTip tt, CardPanel cardNames, CardPanel cardConv, CardPanel cardDup)
    {
        string[] v = (setSort + ",0,0").Split(',');   // aeltere Einstellungen haben die Video-Felder noch nicht

        CardPanel cardDirs = Card(L.T("ORDNER ANLEGEN F\u00dcR", "CREATE FOLDERS FOR"), L.T("Wochen gibt es nur zusammen mit Monaten", "weeks are only available together with months"), 268, 92);
        chkMonth = Check(cardDirs, L.T("Monate", "Months"), 14, 28, 140, v[0] == "1");
        chkWeek = Check(cardDirs, L.T("Wochen", "Weeks"), 170, 28, 140, v[0] == "1" && v[1] == "1");
        chkWeek.Enabled = chkMonth.Checked;
        tt.SetToolTip(chkWeek, L.T("Teilt jeden Monat in 4 Wochen: 1.-7., 8.-14., 15.-21. und 22. bis Monatsende", "Splits each month into 4 weeks: 1-7, 8-14, 15-21 and 22 to the end of the month"));
        chkMonth.CheckedChanged += delegate
        {
            if (!chkMonth.Checked) chkWeek.Checked = false;
            chkWeek.Enabled = chkMonth.Checked;
            StyleControl(chkWeek);
        };
        chkDay = Check(cardDirs, L.T("Tage", "Days"), 326, 28, 140, v[2] == "1");
        lblExample = Lbl(cardDirs, "", 14, 63);
        lblExample.AutoSize = false;
        lblExample.AutoEllipsis = true;
        lblExample.UseMnemonic = false;
        lblExample.Size = new Size(472, 20);
        lblExample.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        CardPanel cardOpt = Card(L.T("OPTIONEN", "OPTIONS"), "", 368, 128);
        Lbl(cardOpt, L.T("Datum", "Date"), 14, 35);
        cmbDate = Combo(cardOpt, 64, 28, 422, 30);
        cmbDate.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        cmbDate.Items.Add(L.T("Erstellungsdatum der Datei (wie im Explorer)", "File creation date (as in Explorer)"));
        cmbDate.Items.Add(L.T("Aufnahmedatum, sonst Erstellungsdatum", "Date taken, otherwise creation date"));
        cmbDate.SelectedIndex = v[5] == "1" ? 1 : 0;
        tt.SetToolTip(cmbDate, L.T("Das Erstellungsdatum einer Datei kann sich beim Kopieren \u00e4ndern. Fotos und Videos von Kamera oder Handy haben oft zus\u00e4tzlich ein Aufnahmedatum gespeichert.", "A file's creation date can change when it is copied. Photos and videos from a camera or phone often also have the date they were taken stored inside."));
        chkDateName = Check(cardOpt, L.T("Datum vor den Dateinamen", "Date before the file name"), 14, 64, 236, v[3] == "1");
        tt.SetToolTip(chkDateName, L.T("Setzt Datum und Uhrzeit vor den Dateinamen. Dann stehen die Bilder auch bei Sortierung nach Namen in der richtigen Reihenfolge, auch ganz ohne Ordner.", "Puts date and time in front of the file name. That way the images are in the right order even when sorted by name, and even without any folders."));
        chkSortSub = Check(cardOpt, L.T("Auch Unterordner sortieren", "Sort subfolders too"), 256, 64, 230, v[4] == "1");
        tt.SetToolTip(chkSortSub, L.T("Jeder Unterordner wird f\u00fcr sich sortiert. Die Bilder verschiedener Unterordner werden nicht vermischt.", "Each subfolder is sorted on its own. Images from different subfolders are not mixed."));

        chkVideo = Check(cardOpt, L.T("Auch Videos sortieren", "Sort videos too"), 14, 94, 236, v[6] == "1");
        ShowVideoHint();
        chkVideoDir = Check(cardOpt, L.T("Videos in Extra-Ordner", "Videos in separate folder"), 256, 94, 230, v[7] == "1");
        tt.SetToolTip(chkVideoDir, L.T("Legt in jedem Datumsordner einen Unterordner \"Videos\" an. Geht nur zusammen mit \"Auch Videos sortieren\" und Monaten oder Tagen.", "Creates a subfolder \"Videos\" in each date folder. Only works together with \"Sort videos too\" and months or days."));
        EventHandler updVideo = delegate
        {
            bool can = chkVideo.Checked && (chkMonth.Checked || chkDay.Checked);
            if (!can) chkVideoDir.Checked = false;
            chkVideoDir.Enabled = can;
            StyleControl(chkVideoDir);
        };
        chkVideo.CheckedChanged += updVideo;
        chkMonth.CheckedChanged += updVideo;
        chkDay.CheckedChanged += updVideo;
        updVideo(null, null);

        btnSort = Btn(this, L.T("Nach Datum sortieren", "Sort by date"), 20, 520, 500, 44, "go");
        btnSort.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        btnSort.Font = new Font("Segoe UI Semibold", 11.5f);
        btnSort.Radius = 10;
        btnSort.Click += delegate { SortByDate(); };

        btnUndo = Btn(this, "", 20, 572, 500, 28, "btn");
        btnUndo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        btnUndo.Click += delegate { UndoLast(false); };
        tt.SetToolTip(btnUndo, L.T("Bringt die Bilder der letzten Sortierung zur\u00fcck an ihren alten Platz und entfernt die daf\u00fcr angelegten Ordner, wenn sie leer sind", "Moves the images of the last sorting back to where they were and removes the folders created for it if they are empty"));
        UpdateUndo();

        EventHandler upd = delegate { UpdateExample(); };
        chkMonth.CheckedChanged += upd;
        chkWeek.CheckedChanged += upd;
        chkDay.CheckedChanged += upd;
        chkDateName.CheckedChanged += upd;
        UpdateExample();

        RoundButton t1 = Btn(this, L.T("Verwalten", "Manage"), 20, 228, 246, 32, "btn");
        RoundButton t2 = Btn(this, L.T("Nach Datum sortieren", "Sort by date"), 274, 228, 246, 32, "btn");
        t2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        tabButtons = new RoundButton[] { t1, t2 };
        tabPages = new Control[][] {
            new Control[] { cardNames, cardConv, btnGo, btnUndoRename, cardDup },
            new Control[] { cardDirs, cardOpt, btnSort, btnUndo } };
        t1.Click += delegate { ShowTab(0); };
        t2.Click += delegate { ShowTab(1); };
        ShowTab(0);
    }

    void ShowTab(int idx)
    {
        for (int i = 0; i < tabPages.Length; i++)
        {
            foreach (Control c in tabPages[i]) c.Visible = i == idx;
            tabButtons[i].Tag = i == idx ? "tab" : "btn";
            StyleControl(tabButtons[i]);
            tabButtons[i].Invalidate();
        }
    }

    void UpdateExample()
    {
        DateTime now = DateTime.Now;
        string dir = DateFolder(now, chkMonth.Checked, chkWeek.Checked, chkDay.Checked);
        if (dir.Length == 0 && !chkDateName.Checked)
            lblExample.Text = L.T("Ohne Ordner: unten \"Datum vor den Dateinamen\" ankreuzen", "Without folders: tick \"Date before the file name\" below");
        else
            lblExample.Text = L.T("Beispiel: ", "Example: ") + Path.Combine(dir, (chkDateName.Checked ? DatePrefix(now) : "") + L.T("Bild.jpg", "Image.jpg"));
    }

    static readonly System.Globalization.CultureInfo German = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    static readonly System.Globalization.CultureInfo English = System.Globalization.CultureInfo.GetCultureInfo("en-US");

    static string DatePrefix(DateTime d) { return d.ToString("yyyy-MM-dd_HH-mm-ss_", System.Globalization.CultureInfo.InvariantCulture); }

    static string MonthName(DateTime d, bool en) { return d.ToString("yyyy-MM MMMM", en ? English : German); }
    static string DayName(DateTime d, bool en) { return d.ToString("yyyy-MM-dd dddd", en ? English : German); }


    // Jeder Monat hat genau 4 Wochen; die vierte geht vom 22. bis zum Monatsende
    static string WeekName(DateTime d)
    {
        int w = Math.Min((d.Day - 1) / 7, 3);
        int last = w == 3 ? DateTime.DaysInMonth(d.Year, d.Month) : w * 7 + 7;
        return L.T("Woche ", "Week ") + (w + 1) + " (" + (w * 7 + 1).ToString("00") + "-" + last.ToString("00") + ")";
    }

    static string DateFolder(DateTime d, bool month, bool week, bool day)
    {
        string r = "";
        if (month) r = Path.Combine(r, MonthName(d, L.En));
        if (month && week) r = Path.Combine(r, WeekName(d));
        if (day) r = Path.Combine(r, DayName(d, L.En));
        return r;
    }

    // Erkennt nur Ordner, deren Name genau so aussieht, wie dieses Programm ihn anlegt
    // (Kalenderwochen legte eine fruehere Version an, sie sollen weiter umsortiert werden koennen)
    static bool IsDateDir(string name)
    {
        if (System.Text.RegularExpressions.Regex.IsMatch(name, "^([0-9]{4}-KW[0-9]{2}|(Woche|Week) (1 \\(01-07\\)|2 \\(08-14\\)|3 \\(15-21\\)|4 \\(22-(28|29|30|31)\\)))$")) return true;
        DateTime d;
        if (name.Length > 8 && DateTime.TryParseExact(name.Substring(0, 7), "yyyy-MM", German,
            System.Globalization.DateTimeStyles.None, out d) && (name == MonthName(d, false) || name == MonthName(d, true))) return true;
        return name.Length > 11 && DateTime.TryParseExact(name.Substring(0, 10), "yyyy-MM-dd", German,
            System.Globalization.DateTimeStyles.None, out d) && (name == DayName(d, false) || name == DayName(d, true));
    }

    static readonly string[] VideoExts = { ".mp4", ".mov", ".m4v", ".avi", ".mkv", ".webm", ".wmv", ".mpg", ".mpeg", ".3gp", ".flv", ".mts", ".m2ts" };
    const string VideoDir = "Videos";

    static bool IsVideo(string path)
    {
        return Array.IndexOf(VideoExts, Path.GetExtension(path).ToLowerInvariant()) >= 0;
    }

    // Aufnahmezeitpunkt aus MP4/MOV-Videos (Block "mvhd", Sekunden seit 1904 in Weltzeit); null, wenn keiner gespeichert ist
    static DateTime? VideoDate(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".mp4" && ext != ".mov" && ext != ".m4v" && ext != ".3gp") return null;
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                long pos = 0, end = fs.Length;
                byte[] b = new byte[20];
                while (pos + 8 <= end)
                {
                    fs.Position = pos;
                    int got = fs.Read(b, 0, 20);
                    if (got < 8) return null;
                    long size = (long)BE(b, 0, 4);
                    int head = 8;
                    if (size == 1 && got >= 16) { size = (long)BE(b, 8, 8); head = 16; }
                    else if (size == 0) size = end - pos;
                    if (size < head || size > end - pos) return null;
                    string type = Encoding.ASCII.GetString(b, 4, 4);
                    if (type == "moov") { end = pos + size; pos += head; continue; }   // hinein
                    if (type == "mvhd")
                    {
                        if (got < 20) return null;
                        ulong sec = b[8] == 1 ? BE(b, 12, 8) : BE(b, 12, 4);
                        if (sec == 0 || sec > 10000000000) return null;
                        DateTime d = new DateTime(1904, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sec).ToLocalTime();
                        // 1970 und frueher bedeutet: Geraet hatte keine gestellte Uhr
                        return d.Year > 1970 && d < DateTime.Now.AddDays(2) ? (DateTime?)d : null;
                    }
                    pos += size;
                }
            }
        }
        catch { }
        return null;
    }

    static ulong BE(byte[] b, int at, int count)
    {
        ulong r = 0;
        for (int i = 0; i < count; i++) r = (r << 8) | b[at + i];
        return r;
    }

    // Sammelt {Bild, Ordner in dem sortiert wird}. Schon angelegte Datumsordner zaehlen zum Ordner darueber,
    // damit man spaeter z.B. von Monaten auf Tage wechseln kann.
    static void ScanSort(string dir, string home, bool sub, bool video, List<string[]> result)
    {
        List<string> imgs = new List<string>();
        ScanDir(dir, false, imgs);
        if (video)
        {
            try { foreach (string f in Directory.GetFiles(dir)) if (IsVideo(f)) imgs.Add(f); }
            catch { }
        }
        foreach (string f in imgs) result.Add(new string[] { f, home });
        List<string> dirs = new List<string>();
        ListDirs(dir, false, dirs);
        foreach (string d in dirs)
        {
            // "Videos" gehoert nur innerhalb eines Datumsordners zur Sortierung, sonst ist es ein Ordner des Nutzers
            if (IsDateDir(Path.GetFileName(d)) || (video && IsOwnVideoDir(d))) ScanSort(d, home, sub, video, result);
            else if (sub && !IsOwnVideoDir(d)) ScanSort(d, d, true, video, result);
        }
    }

    static bool IsOwnVideoDir(string dir)
    {
        return Path.GetFileName(dir).Equals(VideoDir, StringComparison.OrdinalIgnoreCase) &&
               IsDateDir(Path.GetFileName(Path.GetDirectoryName(dir)));
    }

    // Aufnahmedatum aus den Fotodaten (EXIF); null, wenn keines gespeichert ist
    static DateTime? TakenDate(string path)
    {
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                BitmapDecoder dec = BitmapDecoder.Create(fs,
                    BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                BitmapMetadata meta = dec.Frames[0].Metadata as BitmapMetadata;
                if (meta == null) return null;
                foreach (string q in new string[] { "/app1/ifd/exif/{ushort=36867}", "/ifd/exif/{ushort=36867}" })
                {
                    try
                    {
                        string s = meta.GetQuery(q) as string;
                        DateTime d;
                        if (s != null && DateTime.TryParseExact(s.Trim('\0', ' '), "yyyy:MM:dd HH:mm:ss",
                            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) &&
                            d.Year >= 1900) return d;
                    }
                    catch { }
                }
            }
        }
        catch { }
        return null;
    }

    // Liefert {alter Pfad, neuer Ordner, neuer Name} fuer alle Bilder, die noch nicht richtig liegen
    List<string[]> PlanSort(List<string[]> files, bool month, bool week, bool day, bool inName, bool taken, bool videoDir)
    {
        List<string[]> plan = new List<string[]>();
        int done = 0;
        foreach (string[] it in files)
        {
            try
            {
                bool isVideo = IsVideo(it[0]);
                DateTime? d = !taken ? null : (isVideo ? VideoDate(it[0]) : TakenDate(it[0]));
                DateTime date = d.HasValue ? d.Value : File.GetCreationTime(it[0]);
                bool dirs = month || day;
                string dir = dirs ? Path.Combine(it[1], DateFolder(date, month, week, day)) : Path.GetDirectoryName(it[0]);
                if (isVideo && dirs && videoDir) dir = Path.Combine(dir, VideoDir);
                string name = Path.GetFileName(it[0]);
                if (inName && !System.Text.RegularExpressions.Regex.IsMatch(name, "^[0-9]{4}-[0-9]{2}-[0-9]{2}_[0-9]{2}-[0-9]{2}-[0-9]{2}_"))
                    name = DatePrefix(date) + name;
                if (!string.Equals(Path.Combine(dir, name), it[0], StringComparison.OrdinalIgnoreCase))
                    plan.Add(new string[] { it[0], dir, name });
            }
            catch (Exception ex) { Log(L.T("Datum nicht lesbar: ", "Date not readable: ") + it[0] + " (" + ex.Message + ")"); }
            done++;
            if (done % 20 == 0 || done == files.Count) SetProgress((double)done / files.Count);
        }
        return plan;
    }

    // ---------- Rueckgaengig (Sortieren und Umbenennen/Umwandeln) ----------

    // Je ein Protokoll fuer Sortieren und Umbenennen, bleibt auch nach einem Neustart erhalten. Zeilen:
    // "#Zeitpunkt" = neuer Vorgang, "D|Ordner" = angelegter Ordner, "M|alter Pfad|neuer Pfad" = verschobene/umbenannte Datei,
    // "C|alter Pfad|neuer Pfad|Groesse" = umgewandeltes Bild (Original mit dieser Groesse liegt im Papierkorb)
    static string UndoPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScaarasPicManager.undo");
    static string RenameUndoPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScaarasPicManager.rename.undo");

    static List<List<string>> LoadUndo(string file)
    {
        List<List<string>> all = new List<List<string>>();
        if (!File.Exists(file)) return all;
        foreach (string line in File.ReadAllLines(file))
        {
            if (line.StartsWith("#")) all.Add(new List<string>());
            if (all.Count > 0) all[all.Count - 1].Add(line);
        }
        all.RemoveAll(delegate(List<string> b) { return CountMoves(b) == 0; });
        return all;
    }

    static int CountMoves(List<string> batch)
    {
        int n = 0;
        foreach (string l in batch) if (l.StartsWith("M|") || l.StartsWith("C|")) n++;
        return n;
    }

    static void SaveUndo(string file, List<List<string>> all)
    {
        List<string> lines = new List<string>();
        foreach (List<string> b in all) lines.AddRange(b);
        // erst daneben schreiben, dann austauschen: so geht das Protokoll bei einem Absturz nicht verloren
        string tmp = file + ".tmp";
        File.WriteAllLines(tmp, lines.ToArray());
        if (File.Exists(file)) File.Replace(tmp, file, null);
        else File.Move(tmp, file);
    }

    static long UndoTicks(List<string> batch)
    {
        long ticks;
        return long.TryParse(batch[0].Substring(1), out ticks) ? ticks : 0;
    }

    static string UndoDate(List<string> batch) { return new DateTime(UndoTicks(batch)).ToString(L.T("dd.MM.yyyy HH:mm", "yyyy-MM-dd HH:mm")); }

    static bool HasConverted(List<string> batch) { return batch.Exists(delegate(string l) { return l.StartsWith("C|"); }); }

    // wahr, wenn Dateien in einen anderen Ordner verschoben wurden (gab es kurz als Rechtsklick-Funktion, steht evtl. noch im Protokoll)
    static bool HasMoved(List<string> batch)
    {
        return batch.Exists(delegate(string l)
        {
            string[] p = l.Split('|');
            return p.Length >= 3 && !string.Equals(Path.GetDirectoryName(p[1]), Path.GetDirectoryName(p[2]), StringComparison.OrdinalIgnoreCase);
        });
    }

    static string UndoKind(bool rename, List<string> batch)
    {
        return !rename ? L.T("Sortierung", "sorting") : HasMoved(batch) ? L.T("Verschiebung", "move") : HasConverted(batch) ? L.T("Umwandlung", "conversion") : L.T("Umbenennung", "renaming");
    }

    void UpdateUndo()
    {
        UpdateUndo(btnUndo, false);
        UpdateUndo(btnUndoRename, true);
    }

    void UpdateUndo(RoundButton b, bool rename)
    {
        List<List<string>> all = new List<List<string>>();
        try { all = LoadUndo(rename ? RenameUndoPath : UndoPath); } catch { }
        b.Enabled = all.Count > 0;
        if (all.Count == 0) { b.Text = L.T("R\u00fcckg\u00e4ngig (noch nichts ", "Undo (nothing ") + (rename ? L.T("umbenannt)", "renamed yet)") : L.T("sortiert)", "sorted yet)")); return; }
        List<string> last = all[all.Count - 1];
        b.Text = L.T("R\u00fcckg\u00e4ngig: ", "Undo: ") + UndoKind(rename, last) + L.T(" vom ", " from ") + UndoDate(last) + " (" + CountMoves(last) + L.T(" Dateien)", " files)");
    }

    void UndoLast(bool rename)
    {
        log.Clear();
        try
        {
            string file = rename ? RenameUndoPath : UndoPath;
            List<List<string>> all = LoadUndo(file);
            if (all.Count == 0) { UpdateUndo(); return; }
            List<string> last = all[all.Count - 1];
            string msg = L.T("Die ", "Undo the ") + UndoKind(rename, last) + L.T(" vom ", " from ") + UndoDate(last) + L.T(" r\u00fcckg\u00e4ngig machen?\n\n", "?\n\n") + CountMoves(last) + L.T(" Datei(en) ", " file(s) ") +
                (rename && HasMoved(last) ? L.T("kommen zur\u00fcck an ihren alten Platz und bekommen ihren alten Namen.", "will be moved back to where they were and get their old names back.") :
                rename ? L.T("bekommen ihren alten Namen.", "will get their old names back.") : L.T("kommen zur\u00fcck an ihren alten Platz und bekommen ihren alten Namen. ", "will be moved back to where they were and get their old names back. ") +
                L.T("Die daf\u00fcr angelegten Ordner werden entfernt, wenn sie leer sind.", "The folders created for this are removed if they are empty."));
            if (HasConverted(last))
                msg += L.T("\n\nBei umgewandelten Bildern wird das Original aus dem Papierkorb zur\u00fcckgeholt, die umgewandelte Datei kommt daf\u00fcr in den Papierkorb.", "\n\nFor converted images the original is restored from the recycle bin and the converted file goes there instead.");
            // Wurde danach noch das jeweils andere gemacht, stimmen die Pfade womoeglich nicht mehr
            List<List<string>> other = LoadUndo(rename ? UndoPath : RenameUndoPath);
            if (other.Count > 0 && UndoTicks(other[other.Count - 1]) > UndoTicks(last))
                msg += L.T("\n\nAchtung: Danach wurde noch ", "\n\nAttention: After that you also ") + (rename ? L.T("nach Datum sortiert", "sorted by date") : L.T("umbenannt oder umgewandelt", "renamed or converted")) +
                    L.T(". Waren das dieselben Bilder, dann mach bitte zuerst das r\u00fcckg\u00e4ngig (Karteikarte \"", ". If those were the same images, please undo that first (tab \"") +
                    (rename ? L.T("Nach Datum sortieren", "Sort by date") : L.T("Verwalten", "Manage")) + L.T("\"), sonst werden sie nicht gefunden.", "\"), otherwise they will not be found.");
            if (MessageBox.Show(this, msg, L.T("R\u00fcckg\u00e4ngig", "Undo"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log(L.T("Abgebrochen.", "Cancelled."));
                return;
            }
            SetBusy(true);
            try { ApplyUndo(file, all); }
            finally { SetBusy(false); }
        }
        catch (Exception ex) { Log(L.T("R\u00fcckg\u00e4ngig fehlgeschlagen: ", "Undo failed: ") + ex.Message); }
    }

    // ----- Originale aus dem Papierkorb zurueckholen -----

    class BinItem { public string Info, Data; public long Size, Deleted; }

    // Windows legt pro geloeschter Datei zwei Dateien an: "$R..." (der Inhalt) und "$I..." (Groesse, Zeitpunkt, alter Pfad)
    static Dictionary<string, List<BinItem>> ReadBin(List<string> batch)
    {
        Dictionary<string, List<BinItem>> bin = new Dictionary<string, List<BinItem>>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> drives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string l in batch) if (l.StartsWith("C|")) drives.Add(Path.GetPathRoot(l.Split('|')[1]));
        string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        foreach (string drive in drives)
        {
            string[] infos;
            try { infos = Directory.GetFiles(Path.Combine(drive, "$Recycle.Bin", sid), "$I*"); }
            catch { continue; }
            foreach (string f in infos)
            {
                try
                {
                    byte[] d = File.ReadAllBytes(f);
                    long version = BitConverter.ToInt64(d, 0);
                    string path;
                    if (version == 2) path = Encoding.Unicode.GetString(d, 28, BitConverter.ToInt32(d, 24) * 2);
                    else if (version == 1) path = Encoding.Unicode.GetString(d, 24, d.Length - 24);
                    else continue;
                    int zero = path.IndexOf('\0');
                    if (zero >= 0) path = path.Substring(0, zero);
                    BinItem it = new BinItem();
                    it.Info = f;
                    it.Data = Path.Combine(Path.GetDirectoryName(f), "$R" + Path.GetFileName(f).Substring(2));
                    it.Size = BitConverter.ToInt64(d, 8);
                    it.Deleted = BitConverter.ToInt64(d, 16);
                    if (!File.Exists(it.Data)) continue;
                    if (!bin.ContainsKey(path)) bin[path] = new List<BinItem>();
                    bin[path].Add(it);
                }
                catch { }
            }
        }
        return bin;
    }

    static bool RestoreFromBin(Dictionary<string, List<BinItem>> bin, string old, long size)
    {
        List<BinItem> items;
        if (!bin.TryGetValue(old, out items)) return false;
        BinItem best = null;
        foreach (BinItem it in items)
            if (it.Size == size && (best == null || it.Deleted > best.Deleted)) best = it;
        if (best == null) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(old));
        File.Move(best.Data, old);
        items.Remove(best);
        try { File.Delete(best.Info); } catch { }   // nur der Papierkorb-Eintrag, das Bild selbst ist schon zurueck
        return true;
    }

    // Umwandlung eines Bildes zuruecknehmen: erst das Original zurueck, dann die umgewandelte Datei in den Papierkorb
    bool UndoConvert(Dictionary<string, List<BinItem>> bin, string old, string now, long size)
    {
        if (File.Exists(old))
        {
            if (new FileInfo(old).Length != size)
            {
                Log(L.T("Bleibt umgewandelt, am alten Platz gibt es schon eine andere Datei: ", "Stays converted, there is already a different file in the old place: ") + old);
                return false;
            }
        }
        else if (!RestoreFromBin(bin, old, size))
        {
            Log(L.T("Bleibt umgewandelt, das Original ist nicht mehr im Papierkorb: ", "Stays converted, the original is no longer in the recycle bin: ") + old);
            return false;
        }
        if (!File.Exists(now)) Log(L.T("Original zur\u00fcckgeholt, die umgewandelte Datei wurde nicht gefunden: ", "Original restored, the converted file was not found: ") + now);
        else if (!Recycle(now)) Log(L.T("Original zur\u00fcckgeholt, die umgewandelte Datei konnte aber nicht in den Papierkorb: ", "Original restored, but the converted file could not be moved to the recycle bin: ") + now);
        return true;
    }
    // Macht den letzten Vorgang in der Liste rueckgaengig
    void ApplyUndo(string file, List<List<string>> all)
    {
        List<string> batch = all[all.Count - 1];
        List<string> dirs = new List<string>(), retry = new List<string>();
        LoadHashCache();
        bool cacheChanged = false;
        int ok = 0, done = 0, total = CountMoves(batch);
        Dictionary<string, List<BinItem>> bin = HasConverted(batch) ? ReadBin(batch) : null;
        SetProgress(0);
        for (int i = batch.Count - 1; i > 0; i--)   // rueckwaerts, Zeile 0 ist der Zeitpunkt
        {
            string[] p = batch[i].Split('|');
            if (p[0] == "D" && p.Length == 2) { dirs.Add(p[1]); continue; }
            bool conv = p[0] == "C" && p.Length == 4;
            if (!conv && (p[0] != "M" || p.Length != 3)) continue;
            string old = p[1], now = p[2];
            try
            {
                if (!Directory.Exists(Path.GetPathRoot(now)) || !Directory.Exists(Path.GetPathRoot(old)))
                    throw new IOException(L.T("Festplatte nicht angeschlossen", "Drive not connected"));
                if (conv)
                {
                    if (UndoConvert(bin, old, now, long.Parse(p[3]))) ok++;
                }
                else if (!File.Exists(now))
                {
                    Log(L.T("Nicht mehr da (umbenannt, verschoben oder gel\u00f6scht): ", "No longer there (renamed, moved or deleted): ") + now);
                }
                else if (File.Exists(old))
                {
                    Log(L.T("Bleibt liegen, am alten Platz gibt es schon eine Datei mit dem Namen: ", "Left where it is, there is already a file with that name in the old place: ") + now);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(old));
                    File.Move(now, old);
                    ok++;
                    if (MoveInCache(now, old)) cacheChanged = true;
                }
            }
            catch (Exception ex)
            {
                retry.Insert(0, batch[i]);
                Log(L.T("Fehler bei ", "Error with ") + now + ": " + ex.Message);
            }
            done++;
            if (done % 10 == 0 || done == total) SetProgress((double)done / total);
        }

        // nur Ordner, die bei diesem Vorgang neu angelegt wurden, und nur wenn sie leer sind; innere zuerst
        dirs.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
        foreach (string d in dirs)
        {
            try { if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); }
            catch { }
        }

        all.RemoveAt(all.Count - 1);
        if (retry.Count > 0)
        {
            // Rest behalten, damit man es noch einmal versuchen kann
            List<string> rest = new List<string>();
            rest.Add(batch[0]);
            foreach (string d in dirs) rest.Add("D|" + d);
            rest.AddRange(retry);
            all.Add(rest);
        }
        SaveUndo(file, all);
        if (cacheChanged) SaveHashCache();
        Log(L.T("R\u00fcckg\u00e4ngig gemacht: ", "Undone: ") + ok + L.T(" von ", " of ") + total + L.T(" Datei(en) sind wieder wie vorher.", " file(s) are back to how they were."));
        if (retry.Count > 0) Log(retry.Count + L.T(" Datei(en) kannst du mit \"R\u00fcckg\u00e4ngig\" noch einmal versuchen.", " file(s) can be tried again with \"Undo\"."));
    }

    bool MoveInCache(string from, string to)
    {
        ImgInfo info;
        if (!hashCacheMem.TryGetValue(from, out info)) return false;
        hashCacheMem.Remove(from);
        info.Path = to;
        hashCacheMem[to] = info;
        return true;
    }

    // Neuen Vorgang im Protokoll beginnen; null (und nichts tun), wenn es sich nicht schreiben laesst
    StreamWriter BeginUndo(string file)
    {
        try
        {
            List<List<string>> old = LoadUndo(file);
            if (old.Count > 19) old.RemoveRange(0, old.Count - 19);
            SaveUndo(file, old);
            StreamWriter undo = new StreamWriter(file, true);
            undo.AutoFlush = true;
            undo.WriteLine("#" + DateTime.Now.Ticks);
            return undo;
        }
        catch (Exception ex)
        {
            Log(L.T("Nichts ge\u00e4ndert: Das R\u00fcckg\u00e4ngig-Protokoll l\u00e4sst sich nicht schreiben (", "Nothing changed: the undo log cannot be written (") + ex.Message + ").");
            return null;
        }
    }

    void MoveSorted(List<string[]> plan)
    {
        StreamWriter undo = BeginUndo(UndoPath);
        if (undo == null) return;
        using (undo) MoveSorted(plan, undo);
    }
    void MoveSorted(List<string[]> plan, StreamWriter undo)
    {
        LoadHashCache();
        bool cacheChanged = false;
        int ok = 0, errors = 0, done = 0;
        HashSet<string> left = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string[] m in plan)
        {
            try
            {
                for (string nd = m[1]; nd != null && !Directory.Exists(nd); nd = Path.GetDirectoryName(nd)) undo.WriteLine("D|" + nd);
                Directory.CreateDirectory(m[1]);
                string target = Path.Combine(m[1], m[2]);
                // nie ueberschreiben: bei gleichem Namen " (2)", " (3)" ... anhaengen
                for (int n = 2; File.Exists(target); n++)
                    target = Path.Combine(m[1], Path.GetFileNameWithoutExtension(m[2]) + " (" + n + ")" + Path.GetExtension(m[2]));
                // vor dem Verschieben notieren; klappt es nicht, wird der Eintrag beim Rueckgaengigmachen uebersprungen
                undo.WriteLine("M|" + m[0] + "|" + target);
                File.Move(m[0], target);
                ok++;
                left.Add(Path.GetDirectoryName(m[0]));
                if (MoveInCache(m[0], target)) cacheChanged = true;
            }
            catch (Exception ex)
            {
                errors++;
                Log(L.T("Fehler bei ", "Error with ") + m[0] + ": " + ex.Message);
            }
            done++;
            if (done % 10 == 0 || done == plan.Count) SetProgress((double)done / plan.Count);
        }
        // leer gewordene alte Datumsordner aufraeumen (nur wirklich leere, Delete loescht sonst nichts)
        foreach (string start in left)
        {
            string dir = start;
            try
            {
                while (dir != null && (IsDateDir(Path.GetFileName(dir)) || IsOwnVideoDir(dir)) && Directory.GetFileSystemEntries(dir).Length == 0)
                {
                    Directory.Delete(dir);
                    dir = Path.GetDirectoryName(dir);
                }
            }
            catch { }
        }
        if (cacheChanged) SaveHashCache();
        Log(L.T("Fertig: ", "Done: ") + ok + L.T(" Datei(en) sortiert", " file(s) sorted") + (errors > 0 ? ", " + errors + L.T(" Fehler", " error(s)") : "") + ".");
    }

    void SortByDate()
    {
        log.Clear();
        bool month = chkMonth.Checked, week = chkWeek.Checked, day = chkDay.Checked;
        bool inName = chkDateName.Checked, sub = chkSortSub.Checked, video = chkVideo.Checked;
        if (!month && !day && !inName)
        {
            Log(L.T("Bitte Monate oder Tage ankreuzen oder das Datum vor den Dateinamen setzen lassen.", "Please tick months or days, or have the date put in front of the file name."));
            return;
        }
        List<string> roots = GetRoots();
        if (roots == null) return;
        SaveConfig();

        List<string[]> files = new List<string[]>();
        foreach (string r in roots) ScanSort(r, r, sub, video, files);
        if (files.Count == 0)
        {
            Log((video ? L.T("Keine Bilder oder Videos gefunden.", "No images or videos found.") : L.T("Keine Bilder gefunden.", "No images found.")) + (sub ? "" : L.T(" Liegen sie in Unterordnern? Dann \"Auch Unterordner sortieren\" ankreuzen.", " Are they in subfolders? Then tick \"Sort subfolders too\".")));
            return;
        }

        SetBusy(true);
        try
        {
            SetProgress(0);
            Log(L.T("Lese das Datum von ", "Reading the date of ") + files.Count + L.T(" Dateien ...", " files ..."));
            List<string[]> plan = PlanSort(files, month, week, day, inName, cmbDate.SelectedIndex == 1, chkVideoDir.Checked);
            if (plan.Count == 0) { Log(L.T("Alles ist schon richtig einsortiert.", "Everything is already sorted correctly.")); return; }

            HashSet<string> targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int videos = 0;
            foreach (string[] m in plan) { targets.Add(m[1]); if (IsVideo(m[0])) videos++; }
            string msg = plan.Count + L.T(" von ", " of ") + files.Count + (video ? L.T(" Dateien (davon ", " files (including ") + videos + L.T(" Videos)", " videos)") : L.T(" Bild(ern)", " image(s)")) + L.T(" werden ", " will be ") +
                (month || day ? L.T("in ", "moved into ") + targets.Count + L.T(" Ordner verschoben", " folder(s)") + (inName ? L.T(" und umbenannt", " and renamed") : "") : L.T("umbenannt", "renamed")) +
                L.T(".\n\nBeispiel:\n", ".\n\nExample:\n") + plan[0][0] + L.T("\nwird zu\n", "\nbecomes\n") + Path.Combine(plan[0][1], plan[0][2]) +
                L.T("\n\nAusgew\u00e4hlt", "\n\nSelected") + (sub ? L.T(" (mit Unterordnern)", " (with subfolders)") : "") + ":\n" + string.Join("\n", roots.ToArray()) +
                L.T("\n\nDanach kannst du es mit dem R\u00fcckg\u00e4ngig-Knopf wieder zur\u00fccknehmen. Jetzt starten?", "\n\nYou can take it back afterwards with the undo button. Start now?");
            if (MessageBox.Show(this, msg, L.T("Nach Datum sortieren", "Sort by date"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log(L.T("Abgebrochen.", "Cancelled."));
                return;
            }
            MoveSorted(plan);
        }
        finally { SetBusy(false); }
    }

    void WireDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += OnDragEnter;
        c.DragDrop += OnDragDrop;
        foreach (Control ch in c.Controls) WireDrop(ch);
    }

    void OnDragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
    }

    void OnDragDrop(object sender, DragEventArgs e)
    {
        string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (paths == null || paths.Length == 0) return;
        List<string> dropped = new List<string>();
        foreach (string pth in paths)
            if (Directory.Exists(pth)) dropped.Add(pth);
        if (dropped.Count > 0)
        {
            txtFolder.Text = string.Join(" | ", dropped.ToArray());
            lastFolder = txtFolder.Text;
            return;
        }
        Log(L.T("Bitte einen Ordner hineinziehen (keine einzelnen Dateien).", "Please drag in a folder (not individual files)."));
    }

    void UpdateModeUi()
    {
        bool number = cmbMode.SelectedIndex == 1;
        lblLen.Text = number ? L.T("Stellen", "Digits") : L.T("L\u00e4nge", "Length");
        numLen.Maximum = number ? 9 : 32;
        if (numLen.Value > numLen.Maximum) numLen.Value = numLen.Maximum;
    }

    // ---------- Einstellungen ----------

    void LoadConfig()
    {
        try
        {
            foreach (string line in File.ReadAllLines(CfgPath))
            {
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq);
                string val = line.Substring(eq + 1);
                if (key == "folder" && SplitFolders(val).Exists(Directory.Exists)) lastFolder = val;
                else if (key == "theme") { int t; if (int.TryParse(val, out t)) theme = t; }
                else if (key == "size")
                {
                    string[] sz = val.Split(',');
                    int sw2, sh2;
                    if (sz.Length == 2 && int.TryParse(sz[0], out sw2) && int.TryParse(sz[1], out sh2))
                        userSize = new Size(sw2, sh2);
                }
                else if (key == "dup") { int dm; if (int.TryParse(val, out dm)) dupMode = dm; }
                else if (key == "mode") { int m1; if (int.TryParse(val, out m1)) setMode = m1; }
                else if (key == "len") { int l1; if (int.TryParse(val, out l1)) setLen = l1; }
                else if (key == "fmt") { int f1; if (int.TryParse(val, out f1)) setFmt = f1; }
                else if (key == "sub")
                {
                    int bar = val.LastIndexOf('|');
                    if (bar > 0) folderNames[val.Substring(0, bar)] = val.Substring(bar + 1);
                }
                else if (key == "skip") skipFolders.Add(val);
                else if (key == "sort" && val.Split(',').Length >= 6) setSort = val;
            }
        }
        catch { }
    }

    void SaveConfig()
    {
        try
        {
            List<string> lines = new List<string>();
            lines.Add("folder=" + txtFolder.Text);
            lines.Add("theme=" + theme);
            lines.Add("lang=" + (L.En ? "en" : "de"));
            lines.Add("dup=" + cmbDup.SelectedIndex);
            lines.Add("mode=" + cmbMode.SelectedIndex);
            lines.Add("len=" + (int)numLen.Value);
            lines.Add("fmt=" + cmbFormat.SelectedIndex);
            lines.Add("sort=" + (chkMonth.Checked ? "1," : "0,") + (chkWeek.Checked ? "1," : "0,") + (chkDay.Checked ? "1," : "0,") +
                      (chkDateName.Checked ? "1," : "0,") + (chkSortSub.Checked ? "1," : "0,") + cmbDate.SelectedIndex +
                      (chkVideo.Checked ? ",1" : ",0") + (chkVideoDir.Checked ? ",1" : ",0"));
            if (!userSize.IsEmpty) lines.Add("size=" + userSize.Width + "," + userSize.Height);
            foreach (KeyValuePair<string, string> kv in folderNames)
                lines.Add("sub=" + kv.Key + "|" + kv.Value);
            foreach (string sk in skipFolders)
                lines.Add("skip=" + sk);
            File.WriteAllLines(CfgPath, lines.ToArray());
        }
        catch { }
    }

    internal static string SanitizeName(string text)
    {
        string name = (text == null ? "" : text).Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c.ToString(), "");
        return name.Trim();
    }

    // ---------- Hilfsfunktionen ----------

    void Log(string text)
    {
        log.AppendText(text + "\r\n");
        Application.DoEvents();
    }

    void SetProgress(double f)
    {
        if (f < 0) f = 0;
        if (f > 1) f = 1;
        bar.Value = f;
        if (ProgressHook != null) ProgressHook(f);
        Application.DoEvents();
    }

    void EnforceSize()
    {
        if (WindowState == FormWindowState.Normal && !userSize.IsEmpty && Size != userSize) Size = userSize;
    }

    // Dialog anzeigen und danach die Fenstergroesse des Hauptfensters sicher beibehalten
    DialogResult ShowModal(Form dlg)
    {
        guardSize = true;
        DialogResult r = dlg.ShowDialog(ModalOwner != null ? ModalOwner : this);
        guardSize = false;
        EnforceSize();
        try { BeginInvoke(new MethodInvoker(EnforceSize)); } catch { }
        return r;
    }

    void SetBusy(bool busy)
    {
        busyNow = busy;
        if (busy) guardSize = true;
        else
        {
            guardSize = false;
            EnforceSize();
        }
        btnGo.Enabled = !busy;
        btnDup.Enabled = !busy;
        btnNames.Enabled = !busy;
        btnCheck.Enabled = !busy;
        btnSort.Enabled = !busy;
        btnUpdate.Enabled = !busy;
        if (busy) { btnUndo.Enabled = false; btnUndoRename.Enabled = false; }
        else UpdateUndo();
    }

    static bool IsImage(string path)
    {
        return Array.IndexOf(Exts, Path.GetExtension(path).ToLowerInvariant()) >= 0;
    }

    // Dateien direkt in diesem Ordner, die umbenannt werden: Bilder, Videos und die Bildarten JFIF und AVIF
    static void ScanRename(string dir, List<string> result)
    {
        try
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (IsImage(f) || IsVideo(f) || ext == ".jfif" || ext == ".avif") result.Add(f);
            }
        }
        catch { }
    }

    static void ScanDir(string dir, bool recursive, List<string> result)
    {
        try
        {
            foreach (string f in Directory.GetFiles(dir))
                if (IsImage(f)) result.Add(f);
            if (recursive)
                foreach (string d in Directory.GetDirectories(dir))
                    ScanDir(d, true, result);
        }
        catch { }
    }

    // Mehrere Ordner stehen im Textfeld durch "|" getrennt (dieses Zeichen kann in Ordnernamen nicht vorkommen)
    static List<string> SplitFolders(string text)
    {
        List<string> result = new List<string>();
        foreach (string part in text.Split('|'))
            if (part.Trim().Length > 0) result.Add(part.Trim());
        return result;
    }

    void AddFolder(string folder)
    {
        List<string> all = SplitFolders(txtFolder.Text);
        if (!all.Exists(delegate(string x) { return string.Equals(x.TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }))
            all.Add(folder);
        txtFolder.Text = string.Join(" | ", all.ToArray());
        lastFolder = txtFolder.Text;
        Log(L.T("Ausgew\u00e4hlte Ordner:", "Selected folders:"));
        foreach (string f in all) Log("   " + f);
    }

    // Alle gewaehlten Ordner. Liegt einer in einem anderen, zaehlt nur der aeussere (sonst kaeme er doppelt dran).
    List<string> GetRoots()
    {
        List<string> found = new List<string>();
        foreach (string f in SplitFolders(txtFolder.Text))
        {
            if (Directory.Exists(f)) found.Add(Path.GetFullPath(f));
            else Log(L.T("Der Ordner existiert nicht: ", "The folder does not exist: ") + f);
        }
        if (found.Count == 0) { Log(L.T("Bitte oben einen Ordner ausw\u00e4hlen.", "Please select a folder above.")); return null; }
        List<string> roots = new List<string>();
        for (int i = 0; i < found.Count; i++)
        {
            string me = found[i].TrimEnd('\\') + "\\";
            bool covered = false;
            for (int j = 0; j < found.Count && !covered; j++)
            {
                if (j == i) continue;
                string other = found[j].TrimEnd('\\') + "\\";
                if (me.StartsWith(other, StringComparison.OrdinalIgnoreCase) && (me.Length > other.Length || j < i)) covered = true;
            }
            if (!covered) roots.Add(found[i]);
        }
        lastFolder = txtFolder.Text;
        return roots;
    }

    List<string> CollectFiles(List<string> roots, bool recursive)
    {
        List<string> all = new List<string>();
        foreach (string r in roots)
        {
            if (Directory.Exists(r)) ScanDir(r, recursive, all);
            else if (File.Exists(r) && IsImage(r)) all.Add(r);
        }
        List<string> unique = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string f in all) if (seen.Add(f)) unique.Add(f);
        unique.Sort(StringComparer.OrdinalIgnoreCase);
        return unique;
    }

    static bool Recycle(string path)
    {
        try
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            return !File.Exists(path);
        }
        catch { return false; }
    }

    static int NextNumber(string dir, string name, Dictionary<string, int> next)
    {
        string key = dir + "|" + name;
        if (!next.ContainsKey(key))
        {
            int max = 0;
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    string n = Path.GetFileNameWithoutExtension(f);
                    if (!n.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase)) continue;
                    string rest = n.Substring(name.Length + 1);
                    if (rest.Length == 0 || rest.Length > 9) continue;
                    bool digits = true;
                    foreach (char c in rest) if (c < '0' || c > '9') { digits = false; break; }
                    if (!digits) continue;
                    int v = int.Parse(rest);
                    if (v > max) max = v;
                }
            }
            catch { }
            next[key] = max + 1;
        }
        int result = next[key];
        next[key] = result + 1;
        return result;
    }

    static string MakeTarget(string dir, string name, string ext, int mode, int len, Dictionary<string, int> next)
    {
        for (int tries = 0; tries < 10000; tries++)
        {
            string code;
            if (mode == 1) code = NextNumber(dir, name, next).ToString().PadLeft(len, '0');
            else code = Guid.NewGuid().ToString("N").Substring(0, Math.Min(Math.Max(len, 1), 32));
            string path = Path.Combine(dir, name + "_" + code + ext);
            if (!File.Exists(path)) return path;
        }
        throw new IOException(L.T("Kein freier Dateiname gefunden.", "No free file name found."));
    }

    // ---------- Hauptfunktion: umbenennen / umwandeln ----------

    static List<string> FilterNew(List<string> files, string name)
    {
        List<string> result = new List<string>();
        foreach (string f in files)
        {
            if (!Path.GetFileName(f).StartsWith(name + "_", StringComparison.OrdinalIgnoreCase))
                result.Add(f);
        }
        return result;
    }

    // Gewaehlte Ordner + alle Unterordner (alle Ebenen)
    List<string> AllFolders(List<string> roots)
    {
        List<string> all = new List<string>();
        foreach (string folder in roots)
        {
            all.Add(folder);
            ListDirs(folder, true, all);
        }
        return all;
    }

    // Name fuer einen Ordner: gemerkter Name, sonst der Ordnername selbst
    string NameFor(string dir)
    {
        string stored;
        if (folderNames.TryGetValue(dir, out stored) && SanitizeName(stored).Length > 0) return SanitizeName(stored);
        string n = SanitizeName(Path.GetFileName(dir.TrimEnd('\\')));
        return n.Length > 0 ? n : L.T("Bild", "Image");
    }

    void Run()
    {
        log.Clear();
        List<string> roots = GetRoots();
        if (roots == null) return;

        List<Job> jobs = new List<Job>();
        int totalFiles = 0;
        foreach (string dir in AllFolders(roots))
        {
            if (skipFolders.Contains(dir)) continue;
            string name = NameFor(dir);
            List<string> imgs = new List<string>();
            ScanRename(dir, imgs);
            imgs.Sort(StringComparer.OrdinalIgnoreCase);
            Job jb = new Job();
            jb.Name = name;
            jb.Files = FilterNew(imgs, name);
            if (jb.Files.Count > 0)
            {
                jobs.Add(jb);
                totalFiles += jb.Files.Count;
            }
        }
        if (jobs.Count == 0) { Log(L.T("Keine neuen Bilder oder Videos gefunden.", "No new images or videos found.")); return; }

        int videos = 0;
        foreach (Job j in jobs) foreach (string f in j.Files) if (IsVideo(f)) videos++;
        string msg = totalFiles + L.T(" Datei(en)", " file(s)") + (videos > 0 ? L.T(" (davon ", " (including ") + videos + L.T(" Videos)", " videos)") : "") + " in " + jobs.Count + L.T(" Ordner(n) werden umbenannt", " folder(s) will be renamed");
        if (cmbFormat.SelectedIndex != 0)
            msg += L.T(", Bilder au\u00dferdem in ", ", images will also be converted to ") + (string)cmbFormat.SelectedItem + L.T(" umgewandelt (die Originale kommen in den Papierkorb)", " (the originals go to the recycle bin)") +
                (videos > 0 ? L.T(". Videos und animierte Bilder bekommen nur den neuen Namen", ". Videos and animated images only get the new name") : L.T(". Animierte Bilder (z.B. GIFs) bekommen nur den neuen Namen", ". Animated images (e.g. GIFs) only get the new name"));
        msg += ".";
        if (roots.Count > 1) msg += L.T("\n\nBetroffen sind alle ausgew\u00e4hlten Ordner:\n", "\n\nThis affects all selected folders:\n") + string.Join("\n", roots.ToArray());
        msg += L.T("\n\nJeder Ordner bekommt seinen eigenen Namen (\u00e4nderbar \u00fcber \"Namen anpassen\").\n\nDanach kannst du es mit dem R\u00fcckg\u00e4ngig-Knopf wieder zur\u00fccknehmen. Jetzt starten?", "\n\nEach folder gets its own name (can be changed with \"Edit names\").\n\nYou can take it back afterwards with the undo button. Start now?");
        if (MessageBox.Show(msg, L.T("Umbenennen", "Rename"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log(L.T("Abgebrochen.", "Cancelled."));
            return;
        }

        SaveConfig();
        ProcessJobs(jobs);
    }

    static void ListDirs(string dir, bool recursive, List<string> result)
    {
        string[] subs;
        try { subs = Directory.GetDirectories(dir); }
        catch { return; }
        Array.Sort(subs, StringComparer.OrdinalIgnoreCase);
        foreach (string sub in subs)
        {
            result.Add(sub);
            if (recursive) ListDirs(sub, true, result);
        }
    }

    // Namen pro Ordner anpassen (Hauptordner und alle Unterordner)
    void EditNames()
    {
        List<string> roots = GetRoots();
        if (roots == null) return;

        List<string> dirs = AllFolders(roots);
        string folder = roots[0], prefix = "";
        List<string[]> rows = new List<string[]>();
        foreach (string dir in dirs)
        {
            List<string> imgs = new List<string>();
            ScanRename(dir, imgs);   // nur Dateien direkt in diesem Ordner
            string display;
            if (roots.Contains(dir)) { folder = dir; prefix = dir.TrimEnd('\\') + "\\"; }
            if (dir == folder)
            {
                string own = Path.GetFileName(folder.TrimEnd('\\'));
                display = L.T("(Hauptordner) ", "(main folder) ") + own;
            }
            else
            {
                display = dir.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? dir.Substring(prefix.Length) : dir;
            }
            bool use = imgs.Count > 0 && !skipFolders.Contains(dir);
            rows.Add(new string[] { dir, NameFor(dir), imgs.Count.ToString(), display, use ? "1" : "0" });
        }

        SubfolderForm dlg = new SubfolderForm(rows, Bg, PanelCol, Accent, Fg, Icon);
        if (ShowModal(dlg) != DialogResult.OK) return;

        int active = 0;
        foreach (string[] r in dlg.Result)
        {
            folderNames[r[0]] = r[1];
            if (r[2] == "1") { skipFolders.Remove(r[0]); active++; }
            else skipFolders.Add(r[0]);
        }
        SaveConfig();
        Log(L.T("Namen gespeichert (", "Names saved (") + active + L.T(" von ", " of ") + dlg.Result.Count + L.T(" Ordnern aktiv).", " folders active)."));
        Log(L.T("Mit \"Los geht's!\" werden die Bilder jetzt so benannt.", "\"Let's go!\" will now rename the images this way."));
    }

    void ProcessJobs(List<Job> jobs)
    {
        StreamWriter undo = BeginUndo(RenameUndoPath);
        if (undo == null) return;
        using (undo) ProcessJobs(jobs, undo);
    }

    void ProcessJobs(List<Job> jobs, StreamWriter undo)
    {
        string fmt = cmbFormat.SelectedIndex == 0 ? null : (string)cmbFormat.SelectedItem;
        int mode = cmbMode.SelectedIndex;
        int len = (int)numLen.Value;
        bool strip = false;
        Dictionary<string, int> next = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        int total = 0;
        foreach (Job jb in jobs) total += jb.Files.Count;

        SetBusy(true);
        SetProgress(0);
        int ok = 0, errors = 0, done = 0;
        foreach (Job jb in jobs)
        {
            string name = jb.Name;
            foreach (string f in jb.Files)
            {
                string dir = Path.GetDirectoryName(f);
                string oldName = Path.GetFileName(f);
                string oldExt = Path.GetExtension(f);
                try
                {
                    bool animated = fmt != null && !SameFormat(oldExt, fmt) && IsAnimated(f);
                    if (fmt != null && !IsVideo(f) && !animated && !SameFormat(oldExt, fmt))   // Videos und Animationen nur umbenennen
                    {
                        string newPath = MakeTarget(dir, name, TargetExt(fmt), mode, len, next);
                        if (ConvertImage(f, newPath, fmt))
                        {
                            undo.WriteLine("C|" + f + "|" + newPath + "|" + new FileInfo(f).Length);
                            bool r = Recycle(f);
                            Log(oldName + "  ->  " + Path.GetFileName(newPath) + " (" + fmt + ")" +
                                (r ? "" : L.T("  [Original konnte nicht in den Papierkorb]", "  [original could not be moved to the recycle bin]")));
                        }
                        else
                        {
                            string np = MakeTarget(dir, name, oldExt, mode, len, next);
                            undo.WriteLine("M|" + f + "|" + np);
                            File.Move(f, np);
                            Log(oldName + "  ->  " + Path.GetFileName(np) + L.T(" (nicht umwandelbar, nur umbenannt)", " (cannot be converted, only renamed)"));
                        }
                    }
                    else
                    {
                        string newPath = MakeTarget(dir, name, oldExt, mode, len, next);
                        string note = animated ? L.T(" (animiert, nur umbenannt)", " (animated, only renamed)") : "";
                        if (strip)
                        {
                            string e = oldExt.ToLowerInvariant();
                            byte[] data = null;
                            if (e == ".jpg" || e == ".jpeg") data = StripJpeg(File.ReadAllBytes(f));
                            else if (e == ".png") data = StripPng(File.ReadAllBytes(f));
                            if (data != null)
                            {
                                using (FileStream fs = new FileStream(newPath, FileMode.CreateNew))
                                    fs.Write(data, 0, data.Length);
                                bool r = Recycle(f);
                                note = L.T(" (Metadaten entfernt)", " (metadata removed)") + (r ? "" : L.T("  [Original konnte nicht in den Papierkorb]", "  [original could not be moved to the recycle bin]"));
                            }
                            else
                            {
                                File.Move(f, newPath);
                                note = L.T(" (Metadaten: bei diesem Format nicht m\u00f6glich)", " (metadata: not possible with this format)");
                            }
                        }
                        else
                        {
                            undo.WriteLine("M|" + f + "|" + newPath);
                            File.Move(f, newPath);
                        }
                        Log(oldName + "  ->  " + Path.GetFileName(newPath) + note);
                    }
                    ok++;
                }
                catch (Exception ex)
                {
                    errors++;
                    Log(L.T("Fehler bei ", "Error with ") + oldName + ": " + ex.Message);
                }
                done++;
                SetProgress((double)done / total);
            }
        }
        Log("");
        Log(L.T("Fertig: ", "Done: ") + ok + L.T(" von ", " of ") + total + L.T(" Datei(en) bearbeitet.", " file(s) processed."));
        undo.Close();   // vor SetBusy, weil dort das Protokoll fuer den Rueckgaengig-Knopf gelesen wird
        SetBusy(false);
        if (ok > 0 && errors == 0)
        {
            try { new ConfettiForm(this, Accent).Show(this); } catch { }
        }
    }

    // ----- Zugriff fuer "Ausschneiden mit Manager-Settings" (CopyForm) -----

    internal static DateTime SettingsTime { get { return File.GetLastWriteTimeUtc(CfgPath); } }
    internal string FormatText { get { return cmbFormat.SelectedIndex == 0 ? "" : (string)cmbFormat.SelectedItem; } }

    // Aendert sich, sobald die Bilder in diesem Ordner anders heissen wuerden
    internal string NamingKey(string dest)
    {
        return cmbMode.SelectedIndex + "|" + numLen.Value + "|" + (dest == null ? "" : dest + "|" + NameFor(dest));
    }

    // Naechster freier Dateiname nach den eingestellten Regeln
    internal string NextName(string dest, string ext, Dictionary<string, int> next)
    {
        return Path.GetFileName(MakeTarget(dest, NameFor(dest), ext, cmbMode.SelectedIndex, (int)numLen.Value, next));
    }

    internal static bool SameContent(string a, string b)
    {
        return new FileInfo(a).Length == new FileInfo(b).Length && FileHash(a) == FileHash(b);
    }

    // Ausgeschnittene Bilder sind angekommen: {Original, neue Datei} fuers Rueckgaengigmachen notieren, dann Originale in den Papierkorb
    internal static void RecycleCut(List<string[]> moved)
    {
        List<List<string>> all = LoadUndo(RenameUndoPath);
        if (all.Count > 19) all.RemoveRange(0, all.Count - 19);
        List<string> batch = new List<string>();
        batch.Add("#" + DateTime.Now.Ticks);
        foreach (string[] m in moved) batch.Add("C|" + m[0] + "|" + m[1] + "|" + new FileInfo(m[0]).Length);
        all.Add(batch);
        SaveUndo(RenameUndoPath, all);
        foreach (string[] m in moved) Recycle(m[0]);
    }

    // Zwischendatei fuers Kopieren anlegen (umgewandelt, wenn eingestellt und moeglich); liefert ihren Pfad
    internal static string PrepareCopy(string src, string destNoExt, string fmt)
    {
        string ext = Path.GetExtension(src);
        if (fmt.Length > 0 && !SameFormat(ext, fmt) && !IsAnimated(src) && ConvertImage(src, destNoExt + TargetExt(fmt), fmt)) return destNoExt + TargetExt(fmt);
        File.Copy(src, destNoExt + ext);
        File.SetAttributes(destNoExt + ext, FileAttributes.Normal);
        return destNoExt + ext;
    }

    // ---------- Aehnliche Bilder (Bild-Fingerabdruck / dHash) ----------

    int Threshold()
    {
        switch (cmbDup.SelectedIndex)
        {
            case 1: return 2;
            case 2: return 6;
            case 3: return 12;
            default: return 0;
        }
    }

    static int Hamming(ulong a, ulong b)
    {
        ulong x = a ^ b;
        int c = 0;
        while (x != 0) { x &= x - 1; c++; }
        return c;
    }

    static bool RatioClose(ImgInfo a, ImgInfo b)
    {
        double r1 = a.Ratio, r2 = b.Ratio;
        double m = Math.Max(r1, r2);
        return m <= 0 || Math.Abs(r1 - r2) / m < 0.08;
    }

    static string CachePath
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "ScaarasPicManager.hashes");
        }
    }

    void LoadHashCache()
    {
        if (hashCacheMem != null) return;
        hashCacheMem = new Dictionary<string, ImgInfo>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (string line in File.ReadAllLines(CachePath))
            {
                string[] p = line.Split('|');
                if (p.Length < 7) continue;
                ImgInfo i = new ImgInfo();
                i.Path = p[0];
                i.Size = long.Parse(p[1]);
                i.Ticks = long.Parse(p[2]);
                i.Hash = Convert.ToUInt64(p[3], 16);
                i.W = int.Parse(p[4]);
                i.H = int.Parse(p[5]);
                i.HasHash = p[6] == "1";
                hashCacheMem[i.Path] = i;
            }
        }
        catch { }
    }

    void SaveHashCache()
    {
        try
        {
            List<string> lines = new List<string>();
            foreach (ImgInfo i in hashCacheMem.Values)
            {
                lines.Add(i.Path + "|" + i.Size + "|" + i.Ticks + "|" + i.Hash.ToString("X") + "|" +
                          i.W + "|" + i.H + "|" + (i.HasHash ? "1" : "0"));
            }
            File.WriteAllLines(CachePath, lines.ToArray());
        }
        catch { }
    }

    // Liest ein Bild (inkl. WebP/HEIC mit Windows-Erweiterung) und berechnet den Fingerabdruck
    static ImgInfo ComputeInfo(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        string ext = Path.GetExtension(path).ToLowerInvariant();
        int orient = (ext == ".jpg" || ext == ".jpeg") ? JpegOrientation(data) : 1;

        int rawW, rawH;
        using (MemoryStream ms = new MemoryStream(data))
        {
            BitmapDecoder dec = BitmapDecoder.Create(ms,
                BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            rawW = dec.Frames[0].PixelWidth;
            rawH = dec.Frames[0].PixelHeight;
        }

        BitmapImage bi = new BitmapImage();
        using (MemoryStream ms2 = new MemoryStream(data))
        {
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (rawW > 72) bi.DecodePixelWidth = 72;
            bi.StreamSource = ms2;
            bi.EndInit();
            bi.Freeze();
        }

        BitmapSource src = bi;
        System.Windows.Media.PixelFormat pf = bi.Format;
        bool alpha = pf == System.Windows.Media.PixelFormats.Bgra32 || pf == System.Windows.Media.PixelFormats.Pbgra32 ||
                     pf == System.Windows.Media.PixelFormats.Rgba64 || pf == System.Windows.Media.PixelFormats.Prgba64 ||
                     bi.Palette != null;
        if (alpha) src = OnWhite(src);
        src = ApplyOrientation(src, orient);

        FormatConvertedBitmap gray = new FormatConvertedBitmap(src, System.Windows.Media.PixelFormats.Gray8, null, 0);
        int gw = gray.PixelWidth, gh = gray.PixelHeight;
        byte[] px = new byte[gw * gh];
        gray.CopyPixels(px, gw, 0);

        double[,] cell = new double[8, 9];
        double min = 255, max = 0;
        for (int cy = 0; cy < 8; cy++)
        {
            int y0 = cy * gh / 8;
            int y1 = Math.Max(y0 + 1, (cy + 1) * gh / 8);
            for (int cx = 0; cx < 9; cx++)
            {
                int x0 = cx * gw / 9;
                int x1 = Math.Max(x0 + 1, (cx + 1) * gw / 9);
                double sum = 0;
                int n = 0;
                for (int yy = y0; yy < y1 && yy < gh; yy++)
                    for (int xx = x0; xx < x1 && xx < gw; xx++) { sum += px[yy * gw + xx]; n++; }
                double v = n > 0 ? sum / n : 0;
                cell[cy, cx] = v;
                if (v < min) min = v;
                if (v > max) max = v;
            }
        }

        ImgInfo info = new ImgInfo();
        info.Path = path;
        info.W = orient >= 5 ? rawH : rawW;
        info.H = orient >= 5 ? rawW : rawH;
        ulong hash = 0;
        for (int cy = 0; cy < 8; cy++)
            for (int cx = 0; cx < 8; cx++)
            {
                hash <<= 1;
                if (cell[cy, cx] < cell[cy, cx + 1]) hash |= 1;
            }
        info.Hash = hash;
        info.HasHash = (max - min) >= 6;   // fast einfarbige Bilder lassen sich so nicht vergleichen
        return info;
    }

    List<ImgInfo> BuildInfos(List<string> files, out int failed)
    {
        LoadHashCache();
        List<ImgInfo> result = new List<ImgInfo>();
        failed = 0;
        int done = 0;
        foreach (string f in files)
        {
            try
            {
                FileInfo fi = new FileInfo(f);
                ImgInfo info;
                if (hashCacheMem.TryGetValue(f, out info) && info.Size == fi.Length && info.Ticks == fi.LastWriteTimeUtc.Ticks)
                {
                    // aus dem Speicher: schon berechnet
                }
                else
                {
                    info = ComputeInfo(f);
                    info.Size = fi.Length;
                    info.Ticks = fi.LastWriteTimeUtc.Ticks;
                    hashCacheMem[f] = info;
                }
                result.Add(info);
            }
            catch { failed++; }
            done++;
            if (done % 5 == 0 || done == files.Count) SetProgress((double)done / files.Count);
        }
        SaveHashCache();
        return result;
    }

    internal static Bitmap Thumb(string path, int width)
    {
        try
        {
            byte[] data = File.ReadAllBytes(path);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            int orient = (ext == ".jpg" || ext == ".jpeg") ? JpegOrientation(data) : 1;
            BitmapImage bi = new BitmapImage();
            using (MemoryStream ms = new MemoryStream(data))
            {
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.DecodePixelWidth = width;
                bi.StreamSource = ms;
                bi.EndInit();
                bi.Freeze();
            }
            BitmapSource src = ApplyOrientation(bi, orient);
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(src));
            using (MemoryStream o = new MemoryStream())
            {
                enc.Save(o);
                o.Position = 0;
                using (Bitmap tmp = new Bitmap(o)) return new Bitmap(tmp);
            }
        }
        catch { return null; }
    }

    static int FindRoot(int[] parent, int x)
    {
        while (parent[x] != x)
        {
            parent[x] = parent[parent[x]];
            x = parent[x];
        }
        return x;
    }

    void FindSimilar(int threshold)
    {
        log.Clear();
        List<string> roots = GetRoots();
        if (roots == null) return;
        List<string> files = CollectFiles(roots, true);
        if (files.Count < 2) { Log(L.T("Zu wenige Bilder zum Vergleichen.", "Too few images to compare.")); return; }

        SetBusy(true);
        SetProgress(0);
        Log(L.T("Berechne Bild-Fingerabdr\u00fccke f\u00fcr ", "Calculating image fingerprints for ") + files.Count + L.T(" Bilder (beim ersten Mal dauert das etwas) ...", " images (this takes a while the first time) ..."));
        int failed;
        List<ImgInfo> infos = BuildInfos(files, out failed);
        if (failed > 0) Log(failed + L.T(" Bild(er) konnten nicht gelesen werden (z.B. HEIC/WebP ohne Windows-Erweiterung).", " image(s) could not be read (e.g. HEIC/WebP without the Windows extension)."));

        int n = infos.Count;
        int[] parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        for (int i = 0; i < n; i++)
        {
            if (!infos[i].HasHash) continue;
            for (int j = i + 1; j < n; j++)
            {
                if (!infos[j].HasHash) continue;
                if (!RatioClose(infos[i], infos[j])) continue;
                if (Hamming(infos[i].Hash, infos[j].Hash) <= threshold)
                {
                    int a = FindRoot(parent, i), b = FindRoot(parent, j);
                    if (a != b) parent[b] = a;
                }
            }
            if (i % 50 == 0) Application.DoEvents();
        }

        Dictionary<int, List<ImgInfo>> byRoot = new Dictionary<int, List<ImgInfo>>();
        for (int i = 0; i < n; i++)
        {
            int r = FindRoot(parent, i);
            if (!byRoot.ContainsKey(r)) byRoot[r] = new List<ImgInfo>();
            byRoot[r].Add(infos[i]);
        }

        List<List<ImgInfo>> groups = new List<List<ImgInfo>>();
        foreach (List<ImgInfo> g in byRoot.Values)
        {
            if (g.Count < 2) continue;
            g.Sort(delegate(ImgInfo x, ImgInfo y)
            {
                long px = (long)x.W * x.H, py = (long)y.W * y.H;
                if (px != py) return py.CompareTo(px);
                if (x.Size != y.Size) return y.Size.CompareTo(x.Size);
                return string.Compare(x.Path, y.Path, StringComparison.OrdinalIgnoreCase);
            });
            groups.Add(g);
        }
        groups.Sort(delegate(List<ImgInfo> x, List<ImgInfo> y)
        {
            return string.Compare(x[0].Path, y[0].Path, StringComparison.OrdinalIgnoreCase);
        });

        SetProgress(1);
        SetBusy(false);
        if (groups.Count == 0)
        {
            Log(L.T("Keine \u00e4hnlichen Bilder gefunden.", "No similar images found."));
            return;
        }

        int total = groups.Count;
        int imgCount = 0;
        foreach (List<ImgInfo> g in groups) imgCount += g.Count;
        Log(total + L.T(" Gruppe(n) mit insgesamt ", " group(s) with a total of ") + imgCount + L.T(" \u00e4hnlichen Bildern gefunden.", " similar images found."));
        if (groups.Count > 80) groups = groups.GetRange(0, 80);
        ShowDupDialog(groups, total, "\u00e4hnlich", false);
    }

    void CheckImagesSimilar(string[] picks, List<string> pool, int threshold)
    {
        SetBusy(true);
        SetProgress(0);
        Log(L.T("Berechne Bild-Fingerabdr\u00fccke f\u00fcr ", "Calculating image fingerprints for ") + pool.Count + L.T(" Bilder im Ordner ...", " images in the folder ..."));
        int failed;
        List<ImgInfo> infos = BuildInfos(pool, out failed);
        if (failed > 0) Log(failed + L.T(" Bild(er) im Ordner konnten nicht gelesen werden.", " image(s) in the folder could not be read."));
        Log("");

        int found = 0;
        List<DupHit> hits = new List<DupHit>();
        foreach (string pick in picks)
        {
            try
            {
                ImgInfo pi = ComputeInfo(pick);
                if (!pi.HasHash)
                {
                    CheckNotes[pick] = L.T("Einfarbiges Bild, die \u00c4hnlichkeitssuche geht hier nicht", "Single-color image, the similarity search does not work here");
                    Log(L.T("Einfarbiges Bild, \u00c4hnlichkeitssuche nicht m\u00f6glich: ", "Single-color image, similarity search not possible: ") + Path.GetFileName(pick) +
                        L.T("  (nutze daf\u00fcr \"Exakt\")", "  (use \"Exact\" for this)"));
                    continue;
                }
                string pickFull = Path.GetFullPath(pick);
                List<ImgInfo> matches = new List<ImgInfo>();
                List<int> dist = new List<int>();
                foreach (ImgInfo c in infos)
                {
                    if (!c.HasHash) continue;
                    if (string.Equals(Path.GetFullPath(c.Path), pickFull, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!RatioClose(pi, c)) continue;
                    int d = Hamming(pi.Hash, c.Hash);
                    if (d > threshold) continue;
                    int pos = 0;
                    while (pos < dist.Count && dist[pos] <= d) pos++;
                    dist.Insert(pos, d);
                    matches.Insert(pos, c);
                }
                if (matches.Count > 0)
                {
                    found++;
                    DupHit hit = new DupHit();
                    hit.Pick = pick;
                    hits.Add(hit);
                    Log(L.T("\u00c4HNLICH VORHANDEN: ", "SIMILAR IMAGE EXISTS: ") + Path.GetFileName(pick) + " (" + pi.W + "\u00d7" + pi.H + ")");
                    for (int k = 0; k < matches.Count; k++)
                    {
                        hit.Paths.Add(matches[k].Path);
                        hit.Notes.Add(dist[k] == 0 ? L.T("sieht gleich aus", "looks the same") : L.T("\u00e4hnlich (Abstand ", "similar (distance ") + dist[k] + ")");
                        Log("   " + (dist[k] == 0 ? L.T("sieht gleich aus", "looks the same") : L.T("\u00e4hnlich (Abstand ", "similar (distance ") + dist[k] + ")") +
                            ": " + matches[k].Path + " (" + matches[k].W + "\u00d7" + matches[k].H + ")");
                    }
                }
                else
                {
                    Log(L.T("Kein \u00e4hnliches Bild: ", "No similar image: ") + Path.GetFileName(pick));
                }
            }
            catch (Exception ex)
            {
                CheckNotes[pick] = L.T("Das Bild konnte nicht gelesen werden", "The image could not be read");
                Log(L.T("Konnte nicht gelesen werden: ", "Could not be read: ") + Path.GetFileName(pick) + " (" + ex.Message + ")");
            }
        }
        Log("");
        Log(found + L.T(" von ", " of ") + picks.Length + L.T(" Bild(ern) gibt es schon \u00e4hnlich im Ordner.", " image(s) already have a similar one in the folder."));
        SetProgress(1);
        SetBusy(false);
        ShowHits(hits, false);
    }

    internal static void ShowInExplorer(string path)
    {
        try
        {
            System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"");
        }
        catch { }
    }

    internal static string Describe(string path)
    {
        string size = "";
        try
        {
            long b = new FileInfo(path).Length;
            size = b >= 1048576 ? (b / 1048576.0).ToString("0.0") + " MB" : Math.Max(1, b / 1024) + " KB";
        }
        catch { }
        string dims = "";
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                BitmapDecoder d = BitmapDecoder.Create(fs,
                    BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                dims = d.Frames[0].PixelWidth + "\u00d7" + d.Frames[0].PixelHeight;
            }
        }
        catch { }
        return dims.Length > 0 ? dims + " \u00b7 " + size : size;
    }

    // ---------- Duplikate ----------

    static string FileHash(string path)
    {
        using (SHA256 sha = SHA256.Create())
        using (FileStream fs = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(fs));
    }

    // Einzelne Bilder (von irgendwo) pruefen: gibt es sie schon im gewaehlten Ordner samt Unterordnern?
    void CheckImages()
    {
        log.Clear();
        List<string> roots = GetRoots();
        if (roots == null) return;

        string[] picks;
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = L.T("Bilder zum Pr\u00fcfen ausw\u00e4hlen", "Select images to check");
            ofd.Multiselect = true;
            ofd.Filter = L.T("Bilder|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp;*.heic;*.tif;*.tiff|Alle Dateien|*.*", "Images|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp;*.heic;*.tif;*.tiff|All files|*.*");
            if (ofd.ShowDialog() != DialogResult.OK) return;
            picks = ofd.FileNames;
        }
        CheckPicks(picks, roots);
    }

    // ----- Zugriff fuer das Rechtsklick-Fenster -----

    internal string LogText { get { return log.Text.Trim(); } }
    internal string DupModeText { get { return (string)cmbDup.SelectedItem; } }
    internal Color[] Palette { get { return new Color[] { Bg, PanelCol, Accent, CardCol, EdgeCol, Fg, Muted }; } }

    internal List<string> BeginCheck()
    {
        log.Clear();
        CheckNotes.Clear();
        return GetRoots();
    }

    // Grosse Uebersicht zu schon gefundenen Treffern; liefert, was dabei passiert ist
    internal string Compare(List<DupHit> hits, bool exact, IWin32Window owner)
    {
        Action<List<DupHit>, bool> hook = HitsHook;
        HitsHook = null;
        ModalOwner = owner;
        log.Clear();
        try { ShowHits(hits, exact); }
        finally { HitsHook = hook; }
        return LogText;
    }

    internal void CheckPicks(string[] picks, List<string> roots)
    {
        List<string> pool = CollectFiles(roots, true);
        if (pool.Count == 0) { Log(L.T("Im gew\u00e4hlten Ordner wurden keine Bilder gefunden.", "No images were found in the selected folder.")); return; }
        if (cmbDup.SelectedIndex != 0)
        {
            CheckImagesSimilar(picks, pool, Threshold());
            return;
        }

        Dictionary<long, List<string>> bySize = new Dictionary<long, List<string>>();
        foreach (string f in pool)
        {
            try
            {
                long size = new FileInfo(f).Length;
                if (!bySize.ContainsKey(size)) bySize[size] = new List<string>();
                bySize[size].Add(f);
            }
            catch { }
        }

        Dictionary<string, string> hashCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        SetBusy(true);
        SetProgress(0);
        Log(L.T("Pr\u00fcfe ", "Checking ") + picks.Length + L.T(" Bild(er) gegen ", " image(s) against ") + pool.Count + L.T(" Bilder im Ordner ...", " images in the folder ..."));
        int found = 0, done = 0;
        List<DupHit> hits = new List<DupHit>();
        foreach (string pick in picks)
        {
            try
            {
                string pickFull = Path.GetFullPath(pick);
                long size = new FileInfo(pick).Length;
                List<string> matches = new List<string>();
                List<string> cands;
                if (bySize.TryGetValue(size, out cands))
                {
                    string pickHash = null;
                    foreach (string c in cands)
                    {
                        if (string.Equals(Path.GetFullPath(c), pickFull, StringComparison.OrdinalIgnoreCase)) continue;
                        if (pickHash == null) pickHash = FileHash(pick);
                        string ch;
                        if (!hashCache.TryGetValue(c, out ch))
                        {
                            try { ch = FileHash(c); } catch { ch = ""; }
                            hashCache[c] = ch;
                        }
                        if (ch == pickHash) matches.Add(c);
                    }
                }
                if (matches.Count > 0)
                {
                    found++;
                    DupHit hit = new DupHit();
                    hit.Pick = pick;
                    hits.Add(hit);
                    Log(L.T("DUPLIKAT: ", "DUPLICATE: ") + Path.GetFileName(pick));
                    foreach (string m in matches)
                    {
                        Log(L.T("   schon vorhanden als: ", "   already exists as: ") + m);
                        hit.Paths.Add(m);
                        hit.Notes.Add(L.T("identischer Inhalt (Byte f\u00fcr Byte)", "identical content (byte for byte)"));
                    }
                }
                else
                {
                    Log(L.T("Kein Duplikat: ", "No duplicate: ") + Path.GetFileName(pick));
                }
            }
            catch (Exception ex)
            {
                CheckNotes[pick] = L.T("Das Bild konnte nicht gelesen werden", "The image could not be read");
                Log(L.T("Fehler bei ", "Error with ") + Path.GetFileName(pick) + ": " + ex.Message);
            }
            done++;
            SetProgress((double)done / picks.Length);
        }
        Log("");
        Log(found + L.T(" von ", " of ") + picks.Length + L.T(" Bild(ern) gibt es schon im Ordner.", " image(s) already exist in the folder."));
        SetBusy(false);
        ShowHits(hits, true);
    }


    void FindDuplicates()
    {
        if (cmbDup.SelectedIndex != 0) { FindSimilar(Threshold()); return; }
        log.Clear();
        List<string> roots = GetRoots();
        if (roots == null) return;
        List<string> files = CollectFiles(roots, true);
        if (files.Count < 2) { Log(L.T("Zu wenige Bilder zum Vergleichen.", "Too few images to compare.")); return; }

        SetBusy(true);
        SetProgress(0);
        Log(L.T("Suche Duplikate in ", "Searching for duplicates in ") + files.Count + L.T(" Bildern ...", " images ..."));

        Dictionary<long, List<string>> bySize = new Dictionary<long, List<string>>();
        foreach (string f in files)
        {
            try
            {
                long size = new FileInfo(f).Length;
                if (!bySize.ContainsKey(size)) bySize[size] = new List<string>();
                bySize[size].Add(f);
            }
            catch { }
        }

        List<string> candidates = new List<string>();
        foreach (KeyValuePair<long, List<string>> kv in bySize)
            if (kv.Value.Count > 1) candidates.AddRange(kv.Value);

        Dictionary<string, List<string>> byHash = new Dictionary<string, List<string>>();
        int done = 0;
        using (SHA256 sha = SHA256.Create())
        {
            foreach (string f in candidates)
            {
                try
                {
                    string h;
                    using (FileStream fs = File.OpenRead(f))
                        h = BitConverter.ToString(sha.ComputeHash(fs));
                    if (!byHash.ContainsKey(h)) byHash[h] = new List<string>();
                    byHash[h].Add(f);
                }
                catch { }
                done++;
                SetProgress((double)done / candidates.Count);
            }
        }

        List<List<ImgInfo>> groups = new List<List<ImgInfo>>();
        foreach (KeyValuePair<string, List<string>> kv in byHash)
        {
            if (kv.Value.Count < 2) continue;
            List<string> sorted = new List<string>(kv.Value);
            sorted.Sort(delegate(string a, string b)
            {
                int c = File.GetCreationTime(a).CompareTo(File.GetCreationTime(b));
                return c != 0 ? c : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });
            List<ImgInfo> g = new List<ImgInfo>();
            foreach (string path in sorted) g.Add(QuickInfo(path));
            groups.Add(g);
        }
        groups.Sort(delegate(List<ImgInfo> x, List<ImgInfo> y)
        {
            return string.Compare(x[0].Path, y[0].Path, StringComparison.OrdinalIgnoreCase);
        });

        SetProgress(1);
        SetBusy(false);
        if (groups.Count == 0)
        {
            Log(L.T("Keine Duplikate gefunden.", "No duplicates found."));
            return;
        }

        int total = groups.Count;
        int extra = 0;
        foreach (List<ImgInfo> g in groups) extra += g.Count - 1;
        Log(total + L.T(" Gruppe(n) mit exakt gleichen Dateien gefunden (", " group(s) of identical files found (") + extra + L.T(" \u00fcberz\u00e4hlige Datei(en)).", " surplus file(s))."));
        if (groups.Count > 80) groups = groups.GetRange(0, 80);
        ShowDupDialog(groups, total, "identisch", false);
    }

    static ImgInfo QuickInfo(string path)
    {
        ImgInfo i = new ImgInfo();
        i.Path = path;
        try { i.Size = new FileInfo(path).Length; } catch { }
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                BitmapDecoder d = BitmapDecoder.Create(fs,
                    BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                i.W = d.Frames[0].PixelWidth;
                i.H = d.Frames[0].PixelHeight;
            }
        }
        catch { }
        return i;
    }

    // Grosse Uebersicht zeigen und danach die markierten Dateien in den Papierkorb verschieben
    void ShowDupDialog(List<List<ImgInfo>> groups, int total, string kind, bool checkMode)
    {
        DupForm dlg = new DupForm(groups, total, kind, checkMode, Bg, PanelCol, Accent, Fg, Icon);
        if (ShowModal(dlg) != DialogResult.OK) { Log(L.T("Nichts ge\u00e4ndert.", "Nothing changed.")); return; }

        int moved = 0;
        foreach (string path in dlg.ToRemove)
        {
            if (Recycle(path))
            {
                moved++;
                if (hashCacheMem != null) hashCacheMem.Remove(path);
            }
            else Log(L.T("Konnte nicht in den Papierkorb: ", "Could not be moved to the recycle bin: ") + path);
        }
        Log(moved + L.T(" von ", " of ") + dlg.ToRemove.Count + L.T(" Datei(en) in den Papierkorb verschoben.", " file(s) moved to the recycle bin."));

        foreach (string[] mv in dlg.Moves)
        {
            string src = mv[0], target = mv[1], oldFile = mv[2];
            try
            {
                if (File.Exists(oldFile))
                {
                    Log(L.T("Nicht ersetzt (das alte Bild konnte nicht entfernt werden): ", "Not replaced (the old image could not be removed): ") + Path.GetFileName(oldFile));
                    continue;
                }
                if (File.Exists(target))
                {
                    Log(L.T("Nicht ersetzt (Zieldatei existiert schon): ", "Not replaced (target file already exists): ") + target);
                    continue;
                }
                File.Move(src, target);
                if (hashCacheMem != null) hashCacheMem.Remove(src);
                Log(L.T("Ersetzt: ", "Replaced: ") + Path.GetFileName(target) + "  <-  " + Path.GetFileName(src) + "   in " + Path.GetDirectoryName(target));
            }
            catch (Exception ex)
            {
                Log(L.T("Ersetzen fehlgeschlagen: ", "Replacing failed: ") + ex.Message);
            }
        }
        if (hashCacheMem != null) SaveHashCache();
        SetProgress(1);
    }

    // Treffer der Einzelbild-Pruefung in der grossen Uebersicht zeigen (kein Explorer, kein Extra-Fenster)
    internal void ShowHits(List<DupHit> hits, bool exact)
    {
        if (HitsHook != null) { HitsHook(hits, exact); return; }
        List<List<ImgInfo>> groups = new List<List<ImgInfo>>();
        foreach (DupHit h in hits)
        {
            if (!File.Exists(h.Pick) || h.Paths.Count == 0) continue;
            List<ImgInfo> g = new List<ImgInfo>();
            ImgInfo pi = QuickInfo(h.Pick);
            pi.Role = 1;
            g.Add(pi);
            for (int k = 0; k < h.Paths.Count; k++)
            {
                ImgInfo mi = QuickInfo(h.Paths[k]);
                mi.Role = 2;
                mi.Note = h.Notes[k];
                g.Add(mi);
            }
            groups.Add(g);
        }
        if (groups.Count == 0) return;
        int total = groups.Count;
        if (groups.Count > 80) groups = groups.GetRange(0, 80);
        ShowDupDialog(groups, total, exact ? "identisch" : "\u00e4hnlich", true);
    }

    // ---------- Windows-Rechtsklick-Menue ----------

    internal static string MenuText { get { return L.T("Auf Duplikate pr\u00fcfen", "Check for duplicates"); } }

    static string MenuRoot = "Software\\Classes\\SystemFileAssociations\\";

    internal static string CopyText { get { return L.T("Ausschneiden mit Manager-Settings", "Cut with manager settings"); } }

    static string MenuKey(string ext) { return MenuRoot + ext + "\\shell\\ScaarasPicManager"; }
    static string CopyKey(string ext) { return MenuRoot + ext + "\\shell\\ScaarasPicManagerCopy"; }
    static string OldMoveKey(string ext) { return MenuRoot + ext + "\\shell\\ScaarasPicManagerMove"; }   // fruehere Funktion, wird nur noch entfernt

    static string MenuCommand(string what) { return "\"" + InstalledExe + "\" " + what + " \"%1\""; }

    static bool MenuInstalled()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(MenuKey(Exts[0]))) return k != null;
        }
        catch { return false; }
    }
    // Eintrag nur fuer den angemeldeten Benutzer, daher sind keine Administratorrechte noetig
    static void SetMenu(bool on)
    {
        foreach (string ext in Exts)
        {
            // "Document" = bis 15 markierte Bilder, "Player" = bis 100 (Vorgabe von Windows)
            SetEntry(on, MenuKey(ext), MenuText, "Document", "--check");
            SetEntry(on, CopyKey(ext), CopyText, "Player", "--copy");
            SetEntry(false, OldMoveKey(ext), null, null, null);
        }
        foreach (string ext in new string[] { ".jfif", ".avif" })
        {
            SetEntry(on, CopyKey(ext), CopyText, "Player", "--copy");
            SetEntry(false, OldMoveKey(ext), null, null, null);
        }
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    static void SetEntry(bool on, string key, string text, string model, string what)
    {
        if (!on)
        {
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(key, false);
            return;
        }
        using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key))
        {
            k.SetValue(null, text);
            k.SetValue("Icon", "\"" + InstalledExe + "\"");
            k.SetValue("MultiSelectModel", model);
            using (Microsoft.Win32.RegistryKey c = k.CreateSubKey("command")) c.SetValue(null, MenuCommand(what));
        }
    }

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int id, uint flags, IntPtr a, IntPtr b);

    // ---------- Installieren / Deinstallieren ----------

    static string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs\\ScaarasPicManager");
    static string StartLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ScaarasPicManager.lnk");
    static string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ScaarasPicManager";

    internal static string InstalledExe { get { return Path.Combine(InstallDir, "ScaarasPicManager.exe"); } }

    static string InstallText = L.T("Das Programm kommt in einen festen Ordner und ins Startmen\u00fc. Au\u00dferdem bekommen Bilder im Rechtsklick-Men\u00fc die Eintr\u00e4ge \"", "The program is placed in a fixed folder and in the Start menu. Images also get the right-click menu entries \"") + MenuText + L.T("\" und \"", "\" and \"") + CopyText + L.T("\". Administratorrechte sind nicht n\u00f6tig.\n\n", "\". Administrator rights are not needed.\n\n") +
        L.T("Entfernen kannst du es jederzeit in den Windows-Einstellungen unter \"Installierte Apps\".", "You can remove it at any time in the Windows settings under \"Installed apps\".");

    static bool SamePath(string a, string b) { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }

    // Das Programm laeuft nur installiert. Wahr, wenn dies hier schon das installierte ist; sonst wird
    // installiert oder aktualisiert und danach das installierte Programm gestartet.
    static bool RunSetup()
    {
        string me = Application.ExecutablePath;
        if (SamePath(me, InstalledExe)) return true;
        bool update = File.Exists(InstalledExe);
        if (update && (File.GetLastWriteTimeUtc(me) <= File.GetLastWriteTimeUtc(InstalledExe) || FileHash(me) == FileHash(InstalledExe)))
        {
            System.Diagnostics.Process.Start(InstalledExe);
            return false;
        }
        Icon icon = null;
        try { icon = Icon.ExtractAssociatedIcon(me); } catch { }
        using (SetupForm dlg = new SetupForm(update ? L.T("ScaarasPicManager aktualisieren", "Update ScaarasPicManager") : L.T("ScaarasPicManager installieren", "Install ScaarasPicManager"), update
            ? L.T("Auf diesem Computer ist schon ein anderer Stand von ScaarasPicManager installiert.\n\nSoll er durch diesen hier ersetzt werden? Deine Einstellungen bleiben erhalten.", "A different version of ScaarasPicManager is already installed on this computer.\n\nReplace it with this one? Your settings are kept.")
            : L.T("ScaarasPicManager wird jetzt auf diesem Computer installiert.\n\n", "ScaarasPicManager will now be installed on this computer.\n\n") + InstallText,
            null, update ? L.T("Aktualisieren", "Update") : L.T("Installieren", "Install"), update ? L.T("Nicht jetzt", "Not now") : L.T("Abbrechen", "Cancel"), ThemeBg[0], ThemePanel[0], ThemeAccent[0], Fg, icon))
        {
            dlg.StartPosition = FormStartPosition.CenterScreen;
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                if (update) System.Diagnostics.Process.Start(InstalledExe);
                return false;
            }
        }
        try
        {
            if (!WaitUntilClosed(null)) return false;
            Install(me);
            SetMenu(true);
            System.Diagnostics.Process.Start(InstalledExe);
        }
        catch (Exception ex)
        {
            MessageBox.Show(L.T("Das Installieren hat nicht geklappt:\n", "The installation did not work:\n") + ex.Message, "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        return false;
    }
    // Laeuft das installierte Programm noch, bitten es zu schliessen (nie von selbst beenden, es koennte gerade arbeiten)
    static bool WaitUntilClosed(IWin32Window owner)
    {
        while (true)
        {
            if (CopyForm.StopAll()) System.Threading.Thread.Sleep(2500);   // unsichtbare Kopier-Helfer beenden sich selbst
            bool running = false;
            int me = System.Diagnostics.Process.GetCurrentProcess().Id;
            foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName("ScaarasPicManager"))
            {
                try { if (p.Id != me && SamePath(p.MainModule.FileName, InstalledExe)) running = true; }
                catch { }
            }
            if (!running) return true;
            if (MessageBox.Show(owner, L.T("Das installierte ScaarasPicManager ist noch offen. Bitte schlie\u00dfe es und klicke dann auf \"Wiederholen\".", "The installed ScaarasPicManager is still open. Please close it and then click \"Retry\"."),
                "ScaarasPicManager", MessageBoxButtons.RetryCancel, MessageBoxIcon.Information) != DialogResult.Retry) return false;
        }
    }

    static void Install(string source)
    {
        Directory.CreateDirectory(InstallDir);
        File.Copy(source, InstalledExe, true);

        // Startmenue-Verknuepfung
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(t);
        object link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { StartLink });
        Type lt = link.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { InstalledExe });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { InstallDir });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);

        // Eintrag unter "Installierte Apps"
        using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "ScaarasPicManager");
            k.SetValue("DisplayIcon", InstalledExe);
            k.SetValue("DisplayVersion", File.GetLastWriteTime(InstalledExe).ToString("yyyy.MM.dd", System.Globalization.CultureInfo.InvariantCulture));
            k.SetValue("InstallLocation", InstallDir);
            k.SetValue("UninstallString", "\"" + InstalledExe + "\" --uninstall");
            k.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024));
            k.SetValue("NoModify", 1);
            k.SetValue("NoRepair", 1);
        }
    }

    // Aufruf durch Windows beim Deinstallieren
    static void RunUninstall()
    {
        Icon icon = null;
        try { icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        bool settings;
        using (SetupForm dlg = new SetupForm(L.T("ScaarasPicManager deinstallieren", "Uninstall ScaarasPicManager"),
            L.T("ScaarasPicManager von diesem Computer entfernen?\n\nDas Programm, der Startmen\u00fc-Eintrag und die Eintr\u00e4ge im Rechtsklick-Men\u00fc werden entfernt. Deine Bilder und Videos bleiben unver\u00e4ndert.", "Remove ScaarasPicManager from this computer?\n\nThe program, the Start menu entry and the right-click menu entries will be removed. Your images and videos stay unchanged."),
            L.T("Auch Einstellungen und R\u00fcckg\u00e4ngig-Protokoll l\u00f6schen", "Also delete settings and undo log"), L.T("Deinstallieren", "Uninstall"), L.T("Abbrechen", "Cancel"),
            ThemeBg[0], ThemePanel[0], ThemeAccent[0], Fg, icon))
        {
            dlg.StartPosition = FormStartPosition.CenterScreen;
            if (dlg.ShowDialog() != DialogResult.OK) return;
            settings = dlg.Ticked;
        }
        if (!WaitUntilClosed(null)) return;
        try
        {
            Uninstall(settings);
            MessageBox.Show(L.T("ScaarasPicManager wurde entfernt.", "ScaarasPicManager has been removed."), "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(L.T("Das Entfernen hat nicht ganz geklappt:\n", "The removal did not fully work:\n") + ex.Message, "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DeleteInstalledExe();
    }

    static void Uninstall(bool settings)
    {
        SetMenu(false);
        if (File.Exists(StartLink)) File.Delete(StartLink);
        if (settings)
        {
            string dir = Path.GetDirectoryName(CfgPath);
            foreach (string n in new string[] { ".cfg", ".hashes", ".undo", ".rename.undo" })
                if (File.Exists(Path.Combine(dir, "ScaarasPicManager" + n))) File.Delete(Path.Combine(dir, "ScaarasPicManager" + n));
        }
        CopyForm.CleanUp();
        CleanUpdate();
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
    }

    // Ein laufendes Programm kann sich nicht selbst loeschen: ein unsichtbares Windows-Fenster wartet kurz und erledigt das.
    // Geloescht wird nur die Exe; der Ordner nur, wenn er danach leer ist.
    static void DeleteInstalledExe()
    {
        System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo();
        si.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        si.Arguments = "/d /c \"(for /l %i in (1,1,20) do if exist \"" + InstalledExe + "\" (ping -n 2 127.0.0.1 >nul & del /q \"" + InstalledExe +
            "\")) & rmdir \"" + InstallDir + "\"\"";
        si.WorkingDirectory = Path.GetTempPath();
        si.CreateNoWindow = true;
        si.UseShellExecute = false;
        System.Diagnostics.Process.Start(si);
    }

    // ---------- Update von GitHub ----------

    const string ReleaseUrl = "https://api.github.com/repos/scaarar/ScaarasPicManager/releases/latest";
    const string DownloadStart = "https://github.com/scaarar/ScaarasPicManager/releases/download/";
    static string UpdateDir = Path.Combine(Path.GetTempPath(), "ScaarasPicManager-Update");

    class Release { public Version Version; public string Url, Sha; }

    class WebLoader : System.Net.WebClient
    {
        protected override System.Net.WebRequest GetWebRequest(Uri address)
        {
            System.Net.WebRequest r = base.GetWebRequest(address);
            r.Timeout = 20000;
            System.Net.HttpWebRequest h = r as System.Net.HttpWebRequest;
            if (h != null) { h.UserAgent = "ScaarasPicManager"; h.ReadWriteTimeout = 20000; }   // GitHub verlangt einen Programmnamen
            return r;
        }
    }

    // "v1.2" und "1.2.0" sollen gleich viel bedeuten
    static Version ParseVersion(string text)
    {
        Version v;
        if (!Version.TryParse((text ?? "").Trim().TrimStart('v', 'V'), out v)) return new Version(0, 0, 0, 0);
        return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
    }

    static Release LatestRelease()
    {
        System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;   // TLS 1.2
        string json;
        using (WebLoader web = new WebLoader())
        {
            web.Encoding = Encoding.UTF8;
            json = web.DownloadString(ReleaseUrl);
        }
        Dictionary<string, object> root = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json);
        Release r = new Release();
        r.Version = ParseVersion(root["tag_name"] as string);
        foreach (object o in (object[])root["assets"])
        {
            Dictionary<string, object> a = (Dictionary<string, object>)o;
            if ((a["name"] as string) != "ScaarasPicManager.exe") continue;
            object digest;
            a.TryGetValue("digest", out digest);
            r.Url = a["browser_download_url"] as string;
            r.Sha = digest as string;
        }
        return r;
    }

    // Laedt die neue Exe in einen Zwischenordner. Sie wird nur benutzt, wenn Pruefsumme und Version stimmen.
    static string DownloadUpdate(Release r)
    {
        Directory.CreateDirectory(UpdateDir);
        string file = Path.Combine(UpdateDir, "ScaarasPicManager.exe");
        using (WebLoader web = new WebLoader()) web.DownloadFile(r.Url, file);
        string sha;
        using (SHA256 h = SHA256.Create())
        using (FileStream fs = File.OpenRead(file)) sha = "sha256:" + BitConverter.ToString(h.ComputeHash(fs)).Replace("-", "");
        if (!string.Equals(sha, r.Sha, StringComparison.OrdinalIgnoreCase))
            throw new Exception(L.T("Die heruntergeladene Datei ist besch\u00e4digt.", "The downloaded file is damaged."));
        if (ParseVersion(System.Diagnostics.FileVersionInfo.GetVersionInfo(file).FileVersion) != r.Version)
            throw new Exception(L.T("Die Datei auf GitHub passt nicht zur angegebenen Version.", "The file on GitHub does not match the stated version."));
        return file;
    }

    async void CheckUpdate()
    {
        if (busyNow) return;
        bool restart = false;
        SetBusy(true);
        btnUpdate.Text = L.T("Suche ...", "Searching ...");
        try
        {
            Release r = await System.Threading.Tasks.Task.Run(() => LatestRelease());
            if (IsDisposed) return;
            if (r.Version <= ParseVersion(AppVersion))
            {
                MessageBox.Show(this, L.T("Du hast schon die neueste Version (", "You already have the latest version (") + AppVersion + ").", "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (r.Url == null || r.Sha == null || !r.Url.StartsWith(DownloadStart, StringComparison.OrdinalIgnoreCase))
                throw new Exception(L.T("Bei der neuen Version fehlt die Programmdatei.", "The program file is missing from the new version."));
            string neu = r.Version.ToString(r.Version.Build > 0 ? 3 : 2);
            using (SetupForm dlg = new SetupForm(L.T("Update gefunden", "Update found"),
                "Version " + neu + L.T(" ist da. Du hast Version ", " is available. You have version ") + AppVersion + L.T(".\n\nSoll sie jetzt installiert werden? Das Programm schlie\u00dft sich kurz und startet dann neu. Deine Einstellungen bleiben erhalten.", ".\n\nInstall it now? The program closes briefly and then restarts. Your settings are kept."),
                null, L.T("Jetzt aktualisieren", "Update now"), L.T("Sp\u00e4ter", "Later"), Bg, PanelCol, Accent, Fg, Icon))
            {
                dlg.StartPosition = FormStartPosition.CenterParent;
                if (ShowModal(dlg) != DialogResult.OK) return;
            }
            btnUpdate.Text = L.T("Lade herunter ...", "Downloading ...");
            string file = await System.Threading.Tasks.Task.Run(() => DownloadUpdate(r));
            if (IsDisposed) return;
            btnUpdate.Text = L.T("Installiere ...", "Installing ...");
            // Der Virenschutz prueft die neue Datei beim Start einige Sekunden; das Fenster soll dabei nicht einfrieren
            await System.Threading.Tasks.Task.Run(() => System.Diagnostics.Process.Start(file, "--update"));
            restart = true;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            bool net = ex is System.Net.WebException;
            MessageBox.Show(this, (net ? L.T("GitHub ist gerade nicht erreichbar. Bitte pr\u00fcfe deine Internetverbindung und versuche es sp\u00e4ter noch einmal.", "GitHub cannot be reached right now. Please check your internet connection and try again later.") : L.T("Das Update hat nicht geklappt. Es wurde nichts ver\u00e4ndert.", "The update did not work. Nothing was changed."))
                + "\n\n" + ex.Message, "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed)
            {
                btnUpdate.Text = L.T("Nach Updates suchen", "Check for updates");
                SetBusy(false);
            }
        }
        if (restart) Close();
    }

    // Die heruntergeladene neue Exe laeuft hiermit: wartet, bis das alte Programm zu ist, ersetzt es und startet es neu
    static void RunUpdate()
    {
        string me = Application.ExecutablePath;
        if (SamePath(me, InstalledExe)) return;
        try
        {
            System.Threading.Thread.Sleep(2000);   // das alte Fenster schliesst sich gerade
            if (!WaitUntilClosed(null)) return;
            Install(me);
            SetMenu(true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(L.T("Das Update hat nicht geklappt:\n", "The update did not work:\n") + ex.Message, "ScaarasPicManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        if (File.Exists(InstalledExe)) System.Diagnostics.Process.Start(InstalledExe);
    }

    // Reste eines frueheren Updates entfernen (klappt es noch nicht, dann beim naechsten Start)
    static void CleanUpdate()
    {
        try { if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, true); } catch { }
    }

    // ---------- Bildumwandlung ----------

    static string TargetExt(string fmt)
    {
        switch (fmt)
        {
            case "JPG": return ".jpg";
            case "BMP": return ".bmp";
            case "GIF": return ".gif";
            case "TIFF": return ".tif";
            default: return ".png";
        }
    }

    // Animierte GIF- und WebP-Bilder: beim Umwandeln bliebe nur das erste Einzelbild uebrig, darum werden sie nie umgewandelt
    static bool IsAnimated(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".gif" && ext != ".webp") return false;
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                if (ext == ".gif")
                {
                    return System.Windows.Media.Imaging.BitmapDecoder.Create(fs, System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation, System.Windows.Media.Imaging.BitmapCacheOption.None).Frames.Count > 1;
                }
                byte[] b = new byte[21];
                return fs.Read(b, 0, 21) == 21 && Encoding.ASCII.GetString(b, 12, 4) == "VP8X" && (b[20] & 2) != 0;
            }
        }
        catch { return true; }   // nicht lesbar: lieber nicht umwandeln
    }

    static bool SameFormat(string oldExt, string fmt)
    {
        string e = oldExt.ToLowerInvariant();
        switch (fmt)
        {
            case "JPG": return e == ".jpg" || e == ".jpeg";
            case "TIFF": return e == ".tif" || e == ".tiff";
            default: return e == TargetExt(fmt);
        }
    }

    static BitmapSource OnWhite(BitmapSource src)
    {
        int w = src.PixelWidth, h = src.PixelHeight;
        System.Windows.Media.DrawingVisual dv = new System.Windows.Media.DrawingVisual();
        using (System.Windows.Media.DrawingContext dc = dv.RenderOpen())
        {
            System.Windows.Rect r = new System.Windows.Rect(0, 0, w, h);
            dc.DrawRectangle(System.Windows.Media.Brushes.White, null, r);
            dc.DrawImage(src, r);
        }
        RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        rtb.Render(dv);
        return rtb;
    }

    static BitmapSource Rot(BitmapSource s, double angle)
    {
        TransformedBitmap t = new TransformedBitmap();
        t.BeginInit();
        t.Source = s;
        t.Transform = new System.Windows.Media.RotateTransform(angle);
        t.EndInit();
        return t;
    }

    static BitmapSource Flip(BitmapSource s, double sx, double sy)
    {
        TransformedBitmap t = new TransformedBitmap();
        t.BeginInit();
        t.Source = s;
        t.Transform = new System.Windows.Media.ScaleTransform(sx, sy);
        t.EndInit();
        return t;
    }

    static BitmapSource ApplyOrientation(BitmapSource s, int o)
    {
        switch (o)
        {
            case 2: return Flip(s, -1, 1);
            case 3: return Rot(s, 180);
            case 4: return Flip(s, 1, -1);
            case 5: return Rot(Flip(s, -1, 1), 270);
            case 6: return Rot(s, 90);
            case 7: return Rot(Flip(s, -1, 1), 90);
            case 8: return Rot(s, 270);
            default: return s;
        }
    }

    // Windows-Bildbausteine (WIC, kennt auch WebP/HEIC mit Store-Erweiterung), danach klassisches GDI+.
    static bool ConvertImage(string src, string dest, string fmt)
    {
        try
        {
            byte[] data = File.ReadAllBytes(src);
            using (MemoryStream ms = new MemoryStream(data))
            {
                BitmapDecoder decoder = BitmapDecoder.Create(
                    ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                BitmapSource frame = decoder.Frames[0];

                string se = Path.GetExtension(src).ToLowerInvariant();
                if (se == ".jpg" || se == ".jpeg") frame = ApplyOrientation(frame, JpegOrientation(data));

                BitmapEncoder encoder;
                switch (fmt)
                {
                    case "JPG":
                        JpegBitmapEncoder j = new JpegBitmapEncoder();
                        j.QualityLevel = 92;
                        encoder = j;
                        frame = OnWhite(frame);
                        break;
                    case "BMP": encoder = new BmpBitmapEncoder(); break;
                    case "GIF": encoder = new GifBitmapEncoder(); break;
                    case "TIFF": encoder = new TiffBitmapEncoder(); break;
                    default: encoder = new PngBitmapEncoder(); break;
                }
                encoder.Frames.Add(BitmapFrame.Create(frame));
                using (FileStream fs = new FileStream(dest, FileMode.CreateNew))
                {
                    encoder.Save(fs);
                }
            }
            return true;
        }
        catch
        {
            try { if (File.Exists(dest)) File.Delete(dest); } catch { }
        }

        try
        {
            ImageFormat gdi = ImageFormat.Png;
            if (fmt == "JPG") gdi = ImageFormat.Jpeg;
            else if (fmt == "BMP") gdi = ImageFormat.Bmp;
            else if (fmt == "GIF") gdi = ImageFormat.Gif;
            else if (fmt == "TIFF") gdi = ImageFormat.Tiff;
            using (Image img = Image.FromFile(src))
            {
                img.Save(dest, gdi);
            }
            return true;
        }
        catch
        {
            try { if (File.Exists(dest)) File.Delete(dest); } catch { }
        }
        return false;
    }

    // ---------- Metadaten entfernen (verlustfrei) ----------

    static int U16(byte[] d, int p, bool le)
    {
        return le ? (d[p] | (d[p + 1] << 8)) : ((d[p] << 8) | d[p + 1]);
    }

    static long U32(byte[] d, int p, bool le)
    {
        if (le) return d[p] | ((long)d[p + 1] << 8) | ((long)d[p + 2] << 16) | ((long)d[p + 3] << 24);
        return ((long)d[p] << 24) | ((long)d[p + 1] << 16) | ((long)d[p + 2] << 8) | d[p + 3];
    }

    // Liest die Drehung (1-8) aus einem EXIF-Block, 0 = nicht gefunden
    static int ReadExifOrientation(byte[] d, int start, int len)
    {
        if (len < 14 || start + len > d.Length) return 0;
        if (d[start] != 'E' || d[start + 1] != 'x' || d[start + 2] != 'i' || d[start + 3] != 'f' ||
            d[start + 4] != 0 || d[start + 5] != 0) return 0;
        int t = start + 6;
        bool le;
        if (d[t] == 'I' && d[t + 1] == 'I') le = true;
        else if (d[t] == 'M' && d[t + 1] == 'M') le = false;
        else return 0;
        long off = U32(d, t + 4, le);
        long ifd = t + off;
        if (ifd + 2 > start + len) return 0;
        int n = U16(d, (int)ifd, le);
        for (int i = 0; i < n; i++)
        {
            long e = ifd + 2 + i * 12;
            if (e + 12 > start + len) break;
            if (U16(d, (int)e, le) == 0x0112)
            {
                int v = U16(d, (int)e + 8, le);
                return (v >= 1 && v <= 8) ? v : 0;
            }
        }
        return 0;
    }

    static int JpegOrientation(byte[] d)
    {
        try
        {
            if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return 1;
            int pos = 2;
            while (pos + 4 <= d.Length)
            {
                if (d[pos] != 0xFF) return 1;
                byte marker = d[pos + 1];
                if (marker == 0xFF) { pos++; continue; }
                if (marker == 0xDA) return 1;
                int len = (d[pos + 2] << 8) | d[pos + 3];
                if (len < 2) return 1;
                if (marker == 0xE1)
                {
                    int o = ReadExifOrientation(d, pos + 4, len - 2);
                    if (o > 0) return o;
                }
                pos += 2 + len;
            }
        }
        catch { }
        return 1;
    }

    static byte[] StripJpeg(byte[] d)
    {
        if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return null;
        List<byte[]> keep = new List<byte[]>();
        int orientation = 1;
        int pos = 2;
        while (true)
        {
            if (pos + 4 > d.Length || d[pos] != 0xFF) return null;
            byte marker = d[pos + 1];
            if (marker == 0xFF) { pos++; continue; }
            if (marker == 0xDA) break; // Bilddaten beginnen
            if (marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7)) return null;
            int len = (d[pos + 2] << 8) | d[pos + 3];
            if (len < 2 || pos + 2 + len > d.Length) return null;
            bool drop = false;
            if (marker == 0xE1)
            {
                int o = ReadExifOrientation(d, pos + 4, len - 2);
                if (o > 0) orientation = o;
                drop = true;
            }
            else if (marker == 0xED || marker == 0xFE)
            {
                drop = true;
            }
            if (!drop)
            {
                byte[] seg = new byte[2 + len];
                Array.Copy(d, pos, seg, 0, 2 + len);
                keep.Add(seg);
            }
            pos += 2 + len;
        }

        MemoryStream o2 = new MemoryStream();
        o2.WriteByte(0xFF);
        o2.WriteByte(0xD8);
        int idx = 0;
        if (keep.Count > 0 && keep[0][1] == 0xE0)
        {
            o2.Write(keep[0], 0, keep[0].Length);
            idx = 1;
        }
        if (orientation != 1)
        {
            // winziger EXIF-Block, der nur die Drehung enthaelt (sonst steht das Foto spaeter schief)
            byte[] exif = {
                0xFF, 0xE1, 0x00, 0x22, 0x45, 0x78, 0x69, 0x66, 0x00, 0x00,
                0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
                0x01, 0x00,
                0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00 };
            o2.Write(exif, 0, exif.Length);
        }
        for (int i = idx; i < keep.Count; i++) o2.Write(keep[i], 0, keep[i].Length);
        o2.Write(d, pos, d.Length - pos);
        return o2.ToArray();
    }

    static byte[] StripPng(byte[] d)
    {
        byte[] sig = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (d.Length < 8) return null;
        for (int i = 0; i < 8; i++) if (d[i] != sig[i]) return null;
        MemoryStream o = new MemoryStream();
        o.Write(d, 0, 8);
        int pos = 8;
        while (pos + 12 <= d.Length)
        {
            int len = (d[pos] << 24) | (d[pos + 1] << 16) | (d[pos + 2] << 8) | d[pos + 3];
            if (len < 0 || pos + 12 + len > d.Length) return null;
            string type = Encoding.ASCII.GetString(d, pos + 4, 4);
            bool drop = type == "eXIf" || type == "tEXt" || type == "iTXt" || type == "zTXt" || type == "tIME";
            if (!drop) o.Write(d, pos, 12 + len);
            pos += 12 + len;
            if (type == "IEND") break;
        }
        return o.ToArray();
    }

    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [DllImport("shcore.dll")]
    static extern int SetProcessDpiAwareness(int value);

    [STAThread]
    static void Main(string[] args)
    {
        // DPI-Verhalten gleich beim Start festlegen (unveraendert/"unaware" lassen). Sonst schaltet Windows es
        // spaeter beim ersten Zugriff auf die WPF-Bildbausteine um, und das Hauptfenster wird ploetzlich kleiner.
        try { SetProcessDpiAwarenessContext(new IntPtr(-1)); }
        catch
        {
            try { SetProcessDpiAwareness(0); } catch { }
        }
        if (args.Length > 0 && args[0] == "--uninstall")
        {
            Application.EnableVisualStyles();
            RunUninstall();
            return;
        }
        Application.EnableVisualStyles();
        // Aufruf aus dem Rechtsklick-Menue: --check "Bild" oder --copy "Bild"
        if (args.Length == 2 && (args[0] == "--check" || args[0] == "--copy")) { CheckForm.Start(args[1], args[0] == "--copy"); return; }
        if (args.Length == 1 && args[0] == "--update") { RunUpdate(); return; }
        if (!RunSetup()) return;
        CleanUpdate();
        Application.Run(new MainForm());
    }
}

// Zeile mit Dateipfad, die bei Platzmangel in der Mitte gekuerzt wird (Dateiname bleibt lesbar)
class PathLabel : Label
{
    protected override void OnPaint(PaintEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
            TextFormatFlags.PathEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}

// Fenster fuer "Auf Duplikate pruefen" im Rechtsklick-Menue: zeigt erst den Fortschritt, dann das Ergebnis.
// Die Suche selbst macht ein unsichtbares MainForm mit den gespeicherten Einstellungen.
class CheckForm : Form
{
    protected readonly MainForm engine = new MainForm();
    protected readonly Color bg, panel, accent, card, edge, fg, muted;
    protected static readonly Color Gold = Color.FromArgb(255, 196, 87), Green = Color.FromArgb(120, 220, 160);
    protected readonly List<string> pending = new List<string>();
    protected readonly Timer timer = new Timer();
    protected readonly ToolTip tips = new ToolTip();
    protected readonly Label title, sub;
    protected readonly Bar bar;
    protected readonly Panel list;
    readonly RoundButton btnClose, btnMore;
    protected bool running;
    Action more;                       // was der linke Knopf tut

    public CheckForm() : this(MainForm.MenuText) { }

    protected CheckForm(string caption)
    {
        Color[] c = engine.Palette;
        bg = c[0]; panel = c[1]; accent = c[2]; card = c[3]; edge = c[4]; fg = c[5]; muted = c[6];
        Text = caption;
        Icon = engine.Icon;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        PictureBox pic = new PictureBox();
        pic.Image = MainForm.Sticker(84);
        pic.SizeMode = PictureBoxSizeMode.Zoom;
        pic.BackColor = Color.Transparent;
        pic.Location = new Point(18, 12);
        pic.Size = new Size(84, 84);
        Controls.Add(pic);

        title = MakeLabel(this, 114, 16, 460, 34, accent, 16, FontStyle.Bold);
        title.BackColor = Color.Transparent;
        sub = MakeLabel(this, 116, 52, 458, 42, muted, 9, FontStyle.Regular);
        sub.BackColor = Color.Transparent;

        bar = new Bar();
        bar.Track = UI.Mix(bg, Color.White, 0.10);
        bar.Fillc = accent;
        bar.Location = new Point(20, 106);
        bar.Size = new Size(560, 6);
        Controls.Add(bar);

        list = new Panel();
        list.Location = new Point(20, 106);
        list.AutoScroll = true;
        list.BackColor = bg;
        Controls.Add(list);
        UI.DarkScroll(list);

        btnMore = MakeBtn(20, panel, fg);
        btnMore.Click += delegate { if (more != null) more(); };
        btnClose = MakeBtn(340, accent, bg);
        btnClose.Text = L.T("Schlie\u00dfen", "Close");
        btnClose.Click += delegate { Close(); };
        AcceptButton = btnClose;
        CancelButton = btnClose;

        engine.ProgressHook = delegate(double f) { bar.Value = f; };
        FormClosing += delegate(object o, FormClosingEventArgs e) { if (running) CloseWhileRunning(e); };
        timer.Interval = 700;
        timer.Tick += delegate { CheckPending(); };
        ShowProgress();
    }

    // Die Suche liest nur; beim Schliessen sofort beenden, sonst liefe sie unsichtbar weiter
    protected virtual void CloseWhileRunning(FormClosingEventArgs e) { Environment.Exit(0); }

    protected virtual bool Accepting { get { return true; } }   // nimmt noch weitere Bilder an

    protected virtual string BusyTitle { get { return L.T("Suche Duplikate ...", "Searching for duplicates ..."); } }

    protected Label MakeLabel(Control host, int x, int y, int w, int h, Color color, float size, FontStyle style)
    {
        return Setup(new Label(), host, x, y, w, h, color, size, style);
    }

    protected static Label Setup(Label l, Control host, int x, int y, int w, int h, Color color, float size, FontStyle style)
    {
        l.AutoSize = false;
        l.AutoEllipsis = true;
        l.UseMnemonic = false;
        l.Location = new Point(x, y);
        l.Size = new Size(w, h);
        l.Font = new Font("Segoe UI", size, style);
        l.ForeColor = color;
        l.BackColor = host.BackColor;
        host.Controls.Add(l);
        return l;
    }

    RoundButton MakeBtn(int x, Color back, Color fore)
    {
        RoundButton b = new RoundButton();
        b.Location = new Point(x, 0);
        b.Size = new Size(240, 38);
        b.BackColor = back;
        b.ForeColor = fore;
        b.FlatAppearance.BorderColor = back;
        b.Cursor = Cursors.Hand;
        Controls.Add(b);
        return b;
    }

    // Pfoten wie im Hauptfenster
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        MainForm.DrawPaw(e.Graphics, ClientSize.Width - 40, 34, 26, 25, Color.FromArgb(26, accent));
        MainForm.DrawPaw(e.Graphics, ClientSize.Width - 76, 72, 18, -20, Color.FromArgb(26, accent));
    }

    protected void ShowProgress()
    {
        title.Text = BusyTitle;
        sub.Text = L.T("Einen Moment bitte.", "One moment please.");
        bar.Value = 0;
        bar.Visible = true;
        list.Visible = btnMore.Visible = btnClose.Visible = false;
        ClientSize = new Size(600, 134);
    }

    // Ergebnis zeigen: Ueberschrift, Unterzeile und Hoehe der Liste (0 = keine Liste)
    protected void ShowDone(string head, string text, int listHeight, string moreText, Action moreAction)
    {
        title.Text = head;
        sub.Text = text;
        tips.SetToolTip(sub, text);
        bar.Visible = false;
        list.Visible = listHeight > 0;
        list.Size = new Size(560, Math.Min(listHeight, 400));
        int y = listHeight > 0 ? list.Bottom + 14 : 110;
        more = moreAction;
        btnMore.Text = moreText;
        btnMore.Visible = moreText != null;
        btnMore.Top = btnClose.Top = y;
        btnClose.Visible = true;
        ClientSize = new Size(600, y + 54);
        CenterToScreen();
        Activate();
        btnClose.Focus();
    }

    public virtual void Enqueue(string path)
    {
        pending.Add(path);
        timer.Stop();
        timer.Start();
    }

    [DllImport("user32.dll")]
    static extern bool IsWindowEnabled(IntPtr h);

    protected virtual void CheckPending()
    {
        // laeuft schon eine Pruefung oder ist die grosse Uebersicht offen, spaeter noch einmal versuchen
        if (running || !IsWindowEnabled(Handle)) return;
        timer.Stop();
        string[] picks = pending.ToArray();
        pending.Clear();
        ShowProgress();
        sub.Text = picks.Length == 1 ? Path.GetFileName(picks[0]) : picks.Length + L.T(" Bilder werden gepr\u00fcft", " images are being checked");
        Refresh();

        List<string> roots = engine.BeginCheck();
        if (roots == null)
        {
            ShowDone(L.T("Kein Ordner ausgew\u00e4hlt", "No folder selected"), L.T("W\u00e4hle im Programm oben den Ordner aus, mit dem verglichen werden soll.", "In the program, select the folder to compare with at the top."), 0, L.T("Programm \u00f6ffnen", "Open program"), OpenProgram);
            return;
        }
        List<DupHit> hits = null;
        bool exact = false;
        engine.HitsHook = delegate(List<DupHit> h, bool x) { hits = h; exact = x; };
        running = true;
        try { engine.CheckPicks(picks, roots); }
        finally { running = false; }
        if (hits == null) ShowDone(L.T("Pr\u00fcfung nicht m\u00f6glich", "Check not possible"), engine.LogText, 0, L.T("Programm \u00f6ffnen", "Open program"), OpenProgram);
        else ShowResult(picks, hits, exact, roots);
    }

    void OpenProgram()
    {
        try { System.Diagnostics.Process.Start(File.Exists(MainForm.InstalledExe) ? MainForm.InstalledExe : Application.ExecutablePath); }
        catch { }
        Close();
    }

    void ShowResult(string[] picks, List<DupHit> hits, bool exact, List<string> roots)
    {
        while (list.Controls.Count > 0) list.Controls[0].Dispose();
        list.AutoScrollPosition = Point.Empty;
        int total = 0;
        foreach (string p in picks) total += RowHeight(Find(hits, p)) + 8;
        total -= 8;
        int w = total > 400 ? 538 : 560;   // Platz fuer den Rollbalken
        int y = 0;
        foreach (string p in picks) y += AddRow(p, Find(hits, p), y, w) + 8;

        string head;
        if (picks.Length > 1) head = hits.Count == 0 ? L.T("Keine Duplikate gefunden", "No duplicates found") : hits.Count + L.T(" von ", " of ") + picks.Length + L.T(" Bildern gibt es schon", " images already exist");
        else if (hits.Count > 0) head = exact ? L.T("Duplikat gefunden!", "Duplicate found!") : L.T("\u00c4hnliches Bild gefunden!", "Similar image found!");
        else head = engine.CheckNotes.Count > 0 ? L.T("Pr\u00fcfung nicht m\u00f6glich", "Check not possible") : L.T("Kein Duplikat gefunden", "No duplicate found");
        ShowDone(head, L.T("Verglichen mit: ", "Compared with: ") + string.Join(", ", roots.ToArray()) + L.T("\nSuchart: ", "\nSearch type: ") + engine.DupModeText, total,
            hits.Count > 0 ? L.T("Vergleichen ...", "Compare ...") : null, delegate
            {
                string done = engine.Compare(hits, exact, this);
                if (done.Length > 0 && done != L.T("Nichts ge\u00e4ndert.", "Nothing changed.")) ShowDone(L.T("Erledigt", "Done"), done, 0, null, null);
            });
    }

    static DupHit Find(List<DupHit> hits, string pick)
    {
        foreach (DupHit h in hits) if (h.Pick == pick) return h;
        return null;
    }

    const int MaxPaths = 4;

    static int RowHeight(DupHit h)
    {
        int lines = h == null ? 0 : Math.Min(h.Paths.Count, MaxPaths) + (h.Paths.Count > MaxPaths ? 1 : 0);
        return Math.Max(88, 58 + lines * 22 + 10);
    }

    int AddRow(string pick, DupHit hit, int y, int w)
    {
        CardPanel row = new CardPanel();
        row.Fill = card;
        row.BackColor = card;
        row.Edge = hit != null ? Gold : edge;
        row.Location = new Point(0, y);
        row.Size = new Size(w, RowHeight(hit));

        PictureBox pic = new PictureBox();
        pic.Image = MainForm.Thumb(pick, 128);
        pic.SizeMode = PictureBoxSizeMode.Zoom;
        pic.BackColor = card;
        pic.Location = new Point(12, 12);
        pic.Size = new Size(64, 64);
        row.Controls.Add(pic);

        Label name = MakeLabel(row, 90, 10, w - 104, 22, fg, 10, FontStyle.Bold);
        name.Text = Path.GetFileName(pick);
        tips.SetToolTip(name, pick);

        string note;
        Label state = MakeLabel(row, 90, 33, w - 104, 20, Green, 9.5f, FontStyle.Regular);
        if (hit != null)
        {
            state.ForeColor = Gold;
            state.Text = L.T("Gibt es schon ", "Already exists ") + (hit.Paths.Count == 1 ? L.T("hier:", "here:") : L.T("an ", "in ") + hit.Paths.Count + L.T(" Stellen:", " places:"));
        }
        else if (engine.CheckNotes.TryGetValue(pick, out note)) { state.ForeColor = muted; state.Text = note; }
        else state.Text = L.T("Kein Duplikat vorhanden", "No duplicate exists");

        if (hit != null)
        {
            int ly = 58;
            for (int i = 0; i < hit.Paths.Count && i < MaxPaths; i++, ly += 22)
            {
                string path = hit.Paths[i];
                Label l = Setup(new PathLabel(), row, 90, ly, w - 214, 20, fg, 9, FontStyle.Regular);
                l.Text = path;
                tips.SetToolTip(l, path + "\n" + hit.Notes[i]);
                Label show = MakeLabel(row, w - 116, ly, 106, 20, accent, 9, FontStyle.Underline);
                show.Text = L.T("Im Ordner zeigen", "Show in folder");
                show.Cursor = Cursors.Hand;
                show.Click += delegate { MainForm.ShowInExplorer(path); };
            }
            if (hit.Paths.Count > MaxPaths)
                MakeLabel(row, 90, ly, w - 104, 20, muted, 9, FontStyle.Regular).Text = L.T("und ", "and ") + (hit.Paths.Count - MaxPaths) + L.T(" weitere, siehe \"Vergleichen\"", " more, see \"Compare\"");
        }
        list.Controls.Add(row);
        return row.Height;
    }

    // ----- Mehrere markierte Bilder: Windows startet das Programm fuer jedes einzeln, das erste sammelt alle -----

    [StructLayout(LayoutKind.Sequential)]
    struct CopyData { public IntPtr Id; public int Size; public IntPtr Text; }

    static readonly IntPtr CheckId = new IntPtr(0x53504D31);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, ref CopyData l, int flags, int ms, out IntPtr result);

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int pid);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int v = 1; DwmSetWindowAttribute(Handle, 20, ref v, 4); }
        catch { }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x4A)   // WM_COPYDATA
        {
            CopyData d = (CopyData)Marshal.PtrToStructure(m.LParam, typeof(CopyData));
            if (d.Id == CheckId && d.Size > 0 && Accepting)
            {
                Enqueue(Marshal.PtrToStringUni(d.Text, d.Size / 2));
                m.Result = new IntPtr(1);
                return;
            }
        }
        base.WndProc(ref m);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string caption);

    [DllImport("user32.dll")]
    static extern int GetWindowThreadProcessId(IntPtr h, out int pid);

    // Bild an ein schon offenes Fenster derselben Art weitergeben. Fremde Fenster mit gleichem Titel nehmen die Nachricht nicht an.
    static bool Send(string path, string caption)
    {
        IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, null, caption)) != IntPtr.Zero)
        {
            IntPtr mem = IntPtr.Zero;
            try
            {
                int pid;
                GetWindowThreadProcessId(h, out pid);
                AllowSetForegroundWindow(pid);
                CopyData d = new CopyData();
                d.Id = CheckId;
                d.Size = path.Length * 2;
                d.Text = mem = Marshal.StringToHGlobalUni(path);
                IntPtr res;
                if (SendMessageTimeout(h, 0x4A, IntPtr.Zero, ref d, 2, 3000, out res) != IntPtr.Zero && res == new IntPtr(1)) return true;
            }
            finally { if (mem != IntPtr.Zero) Marshal.FreeHGlobal(mem); }
        }
        return false;
    }

    public static void Start(string path, bool copy)
    {
        System.Threading.Mutex mutex = new System.Threading.Mutex(false, "Local\\ScaarasPicManager." + (copy ? "Copy" : "Check"));
        // Entweder dieses Programm uebernimmt, oder ein anderes nimmt das Bild an
        for (int tries = 0; tries < 200; tries++)
        {
            try { if (mutex.WaitOne(150)) break; }
            catch (System.Threading.AbandonedMutexException) { break; }
            string name = copy ? MainForm.CopyText : MainForm.MenuText;
            L.En = !L.En;
            string other = copy ? MainForm.CopyText : MainForm.MenuText;
            L.En = !L.En;
            if (Send(path, name) || Send(path, other)) return;
        }
        CheckForm form = copy ? new CopyForm(delegate { mutex.ReleaseMutex(); }) : new CheckForm();
        form.Enqueue(path);
        Application.Run(form);
        GC.KeepAlive(mutex);
    }
}

// "Ausschneiden mit Manager-Settings" im Rechtsklick-Menue. Laeuft unsichtbar, solange die Bilder in der Zwischenablage sind:
// Der Name haengt vom Zielordner ab, und den kennt man erst beim Einfuegen. Darum liefert LazyFiles die Dateien erst,
// wenn Windows sie abholt (Render). WICHTIG: Der Explorer steht in diesem Moment still. In Render() darf deshalb nichts
// beim Explorer nachgefragt, gewartet oder DoEvents aufgerufen werden, sonst kann er abstuerzen. Umwandeln,
// Einstellungen lesen (Rebuild) und Zielordner merken (WatchTarget) passieren alle vorher.
class CopyForm : CheckForm
{
    class Item { public string Source, Ready; public DateTime Stamp; public volatile bool Done; }

    // Ein Einfuege-Vorgang: welche Datei soll wo ankommen
    class Arrival { public Item Item; public string Temp, Target; }

    // Ordner, der im vorderen Explorer-Fenster offen ist
    class Target { public IntPtr Top, Tab; public string Title, Folder, Selected; }

    const string StopName = "Local\\ScaarasPicManager.CopyStop";
    static readonly string TempRoot = Path.Combine(Path.GetTempPath(), "ScaarasPicManager");

    readonly List<string> sources = new List<string>();
    readonly Queue<Item> todo = new Queue<Item>();
    readonly string dir = Path.Combine(TempRoot, Guid.NewGuid().ToString("N"));
    readonly FileStream inUse;            // haelt den Zwischenordner als "wird benutzt" fest
    readonly System.Threading.EventWaitHandle stop;
    readonly Action collected;
    readonly LazyFiles data;
    readonly System.Diagnostics.Stopwatch sinceFirst = new System.Diagnostics.Stopwatch(), sinceLast = new System.Diagnostics.Stopwatch();
    List<Item> preparing = new List<Item>(), ready = new List<Item>();   // in Arbeit / fertig zum Einfuegen
    MainForm settings;                    // Einstellungen zu "ready"
    MainForm nextSettings;
    DateTime cfgTime;
    volatile string formatText;           // Zielformat fuer "preparing", leer = nicht umwandeln
    int workers = 0, counter = 0;
    bool collecting = true, changed = false, mayShow = false, onClipboard = false, quitting = false;
    volatile Target seen = null;
    long lastPaste = 0;                   // Zeitpunkt des letzten Einfuegens (DateTime.Ticks)
    readonly Queue<List<Arrival>> pasted = new Queue<List<Arrival>>();   // noch zu pruefende Einfuege-Vorgaenge
    volatile bool cutDone = false;        // alles angekommen, Originale sind im Papierkorb
    string[] last = null;                 // zuletzt gelieferte Dateien
    string lastTarget = null, lastKey = null;

    public CopyForm(Action onCollected) : base(MainForm.CopyText)
    {
        collected = onCollected;
        ShowInTaskbar = false;
        settings = nextSettings = engine;
        formatText = settings.FormatText;
        cfgTime = MainForm.SettingsTime;
        RemoveOld();
        Directory.CreateDirectory(dir);
        inUse = new FileStream(Path.Combine(dir, "inuse"), FileMode.Create, FileAccess.Write, FileShare.None);
        stop = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.ManualReset, StopName);
        data = new LazyFiles(Render);
        timer.Interval = 100;
        sinceFirst.Start();
        StartThread(WatchTarget);
        StartThread(FinishCuts);
    }

    static void StartThread(System.Threading.ThreadStart what)
    {
        System.Threading.Thread t = new System.Threading.Thread(what);
        t.SetApartmentState(System.Threading.ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
    }

    protected override bool Accepting { get { return collecting; } }
    protected override string BusyTitle { get { return L.T("Bilder werden vorbereitet ...", "Preparing images ..."); } }
    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void SetVisibleCore(bool value)
    {
        if (!mayShow)
        {
            if (!IsHandleCreated) CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    // Schliessen waehrend der Vorbereitung: Kopieren abbrechen
    protected override void CloseWhileRunning(FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        BeginInvoke(new MethodInvoker(Quit));
    }

    // ----- Bilder annehmen und im Hintergrund vorbereiten -----

    public override void Enqueue(string path)
    {
        sinceLast.Restart();
        if (sources.Exists(delegate(string x) { return string.Equals(x, path, StringComparison.OrdinalIgnoreCase); })) return;
        sources.Add(path);
        if (sources.Count == 1)
        {
            // die alte Zwischenablage soll nicht versehentlich eingefuegt werden, bis alles bereit ist
            try { Clipboard.Clear(); } catch { }
            running = true;
        }
        Prepare(path);
        timer.Start();
    }

    void Prepare(string path)
    {
        Item it = new Item();
        it.Source = path;
        preparing.Add(it);
        changed = true;
        lock (todo)
        {
            todo.Enqueue(it);
            if (workers >= Math.Min(4, Environment.ProcessorCount)) return;
            workers++;
        }
        StartThread(Work);
    }

    void Work()
    {
        while (true)
        {
            Item it;
            string name;
            lock (todo)
            {
                if (todo.Count == 0) { workers--; return; }
                it = todo.Dequeue();
                name = "v" + System.Threading.Interlocked.Increment(ref counter);
            }
            try
            {
                it.Stamp = File.GetLastWriteTimeUtc(it.Source);
                it.Ready = MainForm.PrepareCopy(it.Source, Path.Combine(dir, name), formatText);
            }
            catch { it.Ready = null; }   // Bild inzwischen weg oder nicht lesbar: wird ausgelassen
            it.Done = true;
        }
    }

    protected override void CheckPending()
    {
        if (quitting) return;
        int done = 0;
        foreach (Item it in preparing) if (it.Done) done++;
        bool finished = done == preparing.Count;

        if (changed && finished && sinceLast.ElapsedMilliseconds > 700)
        {
            preparing.Sort(delegate(Item a, Item b) { return StringComparer.OrdinalIgnoreCase.Compare(a.Source, b.Source); });
            // bei Nachzueglern kommen die neuen dazu, nach geaenderten Einstellungen ersetzt die neue Liste die alte
            ready = new List<Item>(preparing);
            settings = nextSettings;
            last = null;
            changed = false;
            if (!onClipboard && !PutOnClipboard()) { Quit(); return; }
        }
        if (collecting && sinceLast.ElapsedMilliseconds > 2000)
        {
            collecting = false;
            collected();
        }
        if (!collecting && !changed) preparing.Clear();

        if (!onClipboard)
        {
            if (sinceFirst.ElapsedMilliseconds < 1800) return;
            if (!mayShow)
            {
                mayShow = true;
                ShowProgress();
                Show();
            }
            sub.Text = L.T("Danach kannst du sie einf\u00fcgen. (", "You can paste them afterwards. (") + done + L.T(" von ", " of ") + sources.Count + ")";
            bar.Value = (double)done / sources.Count;
            return;
        }
        if (mayShow) { Hide(); mayShow = false; }
        if (collecting) return;
        timer.Interval = 1000;

        bool current = OleIsCurrentClipboard(data) == 0;
        if (cutDone || stop.WaitOne(0))
        {
            if (current) try { Clipboard.Clear(); } catch { }
            Quit();
        }
        // etwas anderes wurde kopiert: Windows koennte gerade noch beim Einfuegen sein, daher nicht sofort aufraeumen
        else if (!current)
        {
            if (DateTime.Now.Ticks - System.Threading.Interlocked.Read(ref lastPaste) > TimeSpan.FromMinutes(15).Ticks) Quit();
        }
        else if (preparing.Count == 0 && MainForm.SettingsTime != cfgTime &&
                 DateTime.UtcNow - MainForm.SettingsTime > TimeSpan.FromSeconds(1)) Rebuild();   // nicht lesen, waehrend noch geschrieben wird
    }

    // Einstellungen wurden im Programm geaendert: neu lesen und, wenn noetig, neu umwandeln
    void Rebuild()
    {
        cfgTime = MainForm.SettingsTime;
        nextSettings = new MainForm();
        if (nextSettings.FormatText == formatText) { settings = nextSettings; last = null; return; }
        formatText = nextSettings.FormatText;
        foreach (string s in sources) Prepare(s);
    }

    bool PutOnClipboard()
    {
        running = false;
        if (!ready.Exists(delegate(Item it) { return it.Ready != null; })) return Failed(L.T("Die Bilder lassen sich nicht lesen.", "The images cannot be read."));
        try { Clipboard.SetDataObject(data, false, 20, 100); }
        catch (Exception ex) { return Failed(ex.Message); }
        return onClipboard = true;
    }

    bool Failed(string why)
    {
        timer.Stop();
        MessageBox.Show(L.T("Das Ausschneiden hat nicht geklappt:\n", "Cutting did not work:\n") + why, MainForm.CopyText, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    void Quit()
    {
        if (quitting) return;
        quitting = true;
        running = false;
        timer.Stop();
        inUse.Dispose();
        try { Directory.Delete(dir, true); } catch { }
        Application.ExitThread();
    }

    // ----- Einfuegen: Windows holt die Dateien ab (siehe WICHTIG oben) -----

    string[] Render()
    {
        long now = DateTime.Now.Ticks;
        bool again = now - System.Threading.Interlocked.Exchange(ref lastPaste, now) < TimeSpan.TicksPerSecond;
        string target = PasteTarget();
        string key = settings.NamingKey(target);
        // Windows fragt beim Einfuegen manchmal mehrfach: dann dieselben Dateien liefern, bis sie im Ordner angekommen sind
        if (last != null && key == lastKey && target == lastTarget && (again || !Arrived())) return last;

        string outDir = Path.Combine(dir, "p" + System.Threading.Interlocked.Increment(ref counter));
        Directory.CreateDirectory(outDir);
        Dictionary<string, int> next = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        List<string> result = new List<string>();
        List<Arrival> arrivals = new List<Arrival>();
        foreach (Item it in ready)
        {
            if (it.Ready == null) continue;
            try
            {
                // ausserhalb des Explorers (z.B. Chat-Programm) ist kein Ordner bekannt: Name des Herkunftsordners
                string home = target != null ? target : Path.GetDirectoryName(it.Source);
                string file;
                do file = Path.Combine(outDir, settings.NextName(home, Path.GetExtension(it.Ready), next)); while (File.Exists(file));
                // zweiter Name fuer dieselbe Datei, kostet weder Zeit noch Platz
                if (!CreateHardLink(file, it.Ready, IntPtr.Zero)) File.Copy(it.Ready, file);
                result.Add(file);
                Arrival a = new Arrival();
                a.Item = it;
                a.Temp = file;
                a.Target = Path.Combine(home, Path.GetFileName(file));
                arrivals.Add(a);
            }
            catch { }
        }
        // ausserhalb des Explorers (Chat usw.) bleiben die Originale liegen
        if (target != null) lock (pasted) pasted.Enqueue(arrivals);
        last = result.ToArray();
        lastTarget = target;
        lastKey = key;
        return last;
    }

    bool Arrived()
    {
        if (lastTarget == null) return true;
        foreach (string f in last) if (File.Exists(Path.Combine(lastTarget, Path.GetFileName(f)))) return true;
        return false;
    }

    // ----- Ausschneiden: Originale erst entfernen, wenn die neuen Dateien vollstaendig angekommen sind -----

    // Eigener Thread
    void FinishCuts()
    {
        while (!quitting)
        {
            System.Threading.Thread.Sleep(300);
            List<Arrival> batch;
            lock (pasted)
            {
                if (pasted.Count == 0) continue;
                batch = pasted.Dequeue();
            }
            List<Arrival> open = new List<Arrival>(batch);
            List<string[]> moved = new List<string[]>();
            System.Diagnostics.Stopwatch idle = System.Diagnostics.Stopwatch.StartNew();
            // Kommt 30 Sekunden nichts mehr dazu (abgebrochen, uebersprungen), bleiben die uebrigen Originale liegen
            while (open.Count > 0 && idle.ElapsedMilliseconds < 30000 && !quitting)
            {
                System.Threading.Thread.Sleep(300);
                for (int i = open.Count - 1; i >= 0; i--)
                {
                    if (!Complete(open[i])) continue;
                    if (Unchanged(open[i].Item)) moved.Add(new string[] { open[i].Item.Source, open[i].Target });
                    open.RemoveAt(i);
                    idle.Restart();
                }
                // inzwischen woanders noch einmal eingefuegt und hier kam gar nichts an: der neue Vorgang zaehlt
                if (open.Count == batch.Count) lock (pasted) if (pasted.Count > 0) break;
            }
            if (quitting) return;
            try { if (moved.Count > 0) MainForm.RecycleCut(moved); }
            catch { continue; }   // Protokoll nicht schreibbar: Originale bleiben liegen
            if (open.Count == 0 && batch.Count > 0) cutDone = true;
        }
    }

    static bool Complete(Arrival a)
    {
        try
        {
            if (!File.Exists(a.Target)) return false;
            // geht erst, wenn Windows die Datei fertig geschrieben hat
            using (new FileStream(a.Target, FileMode.Open, FileAccess.Read, FileShare.Read)) { }
            return MainForm.SameContent(a.Temp, a.Target);
        }
        catch { return false; }
    }

    static bool Unchanged(Item it)
    {
        try { return File.Exists(it.Source) && File.GetLastWriteTimeUtc(it.Source) == it.Stamp; }
        catch { return false; }
    }

    // ----- In welchen Ordner wird eingefuegt? (null = nicht im Explorer) -----

    // Fragt nur Windows selbst, nicht den Explorer; den Ordner hat WatchTarget schon vorher gemerkt
    string PasteTarget()
    {
        IntPtr top = GetForegroundWindow();
        string cls = ClassOf(top);
        if (cls == "Progman" || cls == "WorkerW") return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        Target s = seen;
        if (s == null || cls != "CabinetWClass" || s.Top != top || s.Tab != FrontTab(top) || s.Title != TitleOf(top)) return null;
        // Rechtsklick auf einen Ordner und dann "Einfuegen": gemeint ist dieser Ordner, nicht der angezeigte
        return s.Selected != null && GetAsyncKeyState(0x11) >= 0 ? s.Selected : s.Folder;
    }

    // Eigener Thread: merkt sich nach jeder Eingabe des Nutzers, welcher Ordner im vorderen Explorer-Fenster offen ist
    void WatchTarget()
    {
        uint checkedInput = 0;
        int repeat = 0;
        while (!quitting)
        {
            System.Threading.Thread.Sleep(200);
            try
            {
                // nicht dazwischenfunken, waehrend der Explorer gerade einfuegt
                if (DateTime.Now.Ticks - System.Threading.Interlocked.Read(ref lastPaste) < TimeSpan.TicksPerSecond) { repeat = 3; continue; }
                IntPtr top = GetForegroundWindow();
                if (ClassOf(top) != "CabinetWClass") { repeat = 3; continue; }
                LastInput li = new LastInput();
                li.Size = 8;
                GetLastInputInfo(ref li);
                // ein Ordnerwechsel dauert einen Moment, darum nach der letzten Eingabe noch ein paar Mal nachsehen
                if (li.Time != checkedInput) { checkedInput = li.Time; repeat = 5; }
                if (repeat <= 0) continue;
                repeat--;
                seen = ReadWindow(top);
            }
            catch { }
        }
    }

    static Target ReadWindow(IntPtr top)
    {
        Target r = new Target();
        r.Top = top;
        r.Tab = FrontTab(top);   // Windows 11: der vordere Reiter
        r.Title = TitleOf(top);
        object windows = Call(Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), "Windows");
        int count = Convert.ToInt32(Get(windows, "Count"));
        for (int i = 0; i < count; i++)
        {
            object w = Call(windows, "Item", i);
            if (w == null || Convert.ToInt64(Get(w, "HWND")) != top.ToInt64()) continue;
            if (r.Tab != IntPtr.Zero && TabWindow(w) != r.Tab) continue;
            object doc = Get(w, "Document");
            string path = (string)Get(Get(Get(doc, "Folder"), "Self"), "Path");
            if (!Directory.Exists(path)) return null;
            r.Folder = path;
            object sel = Call(doc, "SelectedItems");
            if (Convert.ToInt32(Get(sel, "Count")) == 1)
            {
                string one = (string)Get(Call(sel, "Item", 0), "Path");
                if (Directory.Exists(one)) r.Selected = one;
            }
            return r;
        }
        return null;
    }

    static IntPtr FrontTab(IntPtr top) { return FindWindowEx(top, IntPtr.Zero, "ShellTabWindowClass", null); }

    static string ClassOf(IntPtr h)
    {
        StringBuilder s = new StringBuilder(100);
        GetClassName(h, s, 100);
        return s.ToString();
    }

    static string TitleOf(IntPtr h)
    {
        StringBuilder s = new StringBuilder(500);
        InternalGetWindowText(h, s, 500);   // schickt im Gegensatz zu GetWindowText nie eine Nachricht an das Fenster
        return s.ToString();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct LastInput { public uint Size, Time; }

    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput li);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int InternalGetWindowText(IntPtr h, StringBuilder text, int max);
    static object Get(object o, string name) { return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null); }
    static object Call(object o, string name, params object[] args) { return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args); }

    static IntPtr TabWindow(object window)
    {
        Guid service = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), iid = new Guid("00000114-0000-0000-C000-000000000046");
        object o;
        IntPtr h;
        ((IServices)window).QueryService(ref service, ref iid, out o);
        ((IOleWindow)o).GetWindow(out h);
        return h;
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServices { void QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

    [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOleWindow { void GetWindow(out IntPtr h); }

    [DllImport("ole32.dll")]
    static extern int OleIsCurrentClipboard(System.Runtime.InteropServices.ComTypes.IDataObject o);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, StringBuilder text, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string caption);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateHardLink(string link, string file, IntPtr security);

    // ----- Aufraeumen -----

    // Laufende Kopier-Helfer beenden (vor Aktualisieren und Deinstallieren); wahr, wenn es welche gab
    public static bool StopAll()
    {
        try
        {
            using (System.Threading.EventWaitHandle h = System.Threading.EventWaitHandle.OpenExisting(StopName)) h.Set();
            return true;
        }
        catch { return false; }
    }

    // Zwischenordner entfernen, die kein laufender Helfer mehr benutzt (z.B. nach dem Ausschalten des Computers)
    static void RemoveOld()
    {
        if (!Directory.Exists(TempRoot)) return;
        foreach (string d in Directory.GetDirectories(TempRoot))
        {
            try
            {
                File.Delete(Path.Combine(d, "inuse"));   // geht nur, wenn ihn niemand mehr benutzt
                Directory.Delete(d, true);
            }
            catch { }
        }
    }

    public static void CleanUp()
    {
        try
        {
            RemoveOld();
            if (Directory.Exists(TempRoot)) Directory.Delete(TempRoot);
        }
        catch { }
    }
}

// Dateiliste fuer die Zwischenablage, die erst beim Einfuegen erzeugt wird
class LazyFiles : DataObject
{
    readonly Func<string[]> render;

    public LazyFiles(Func<string[]> r)
    {
        render = r;
        SetData(DataFormats.FileDrop, false, new string[] { "x" });
        SetData("Preferred DropEffect", false, new MemoryStream(new byte[] { 1, 0, 0, 0 }));   // kopieren, nicht verschieben
    }

    public override object GetData(string format, bool autoConvert)
    {
        if (format != DataFormats.FileDrop) return base.GetData(format, autoConvert);
        try { return render(); }
        catch { return new string[0]; }
    }
}
