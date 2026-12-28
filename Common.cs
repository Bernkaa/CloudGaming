// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Ui
{
    public static float K = 1f, FontK = 1f;
    // Ikuti skala Windows, tetapi kecilkan bila jendela tidak muat di layar
    public static void Init()
    {
        float dpi; using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f);
        var a = Screen.PrimaryScreen.WorkingArea; float want = dpi;
#if TEST
        var t = Environment.GetEnvironmentVariable("CG_K"); if (t != null) want = float.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
#endif
        K = Math.Max(.7f, Math.Min(want, Math.Min((a.Width - 16) / 890f, (a.Height - 40 * dpi) / 600f))); FontK = K / dpi;
    }
    public static readonly Color Bg = Color.FromArgb(19, 21, 26), Panel = Color.FromArgb(29, 32, 39),
        Field = Color.FromArgb(40, 44, 53), Line = Color.FromArgb(58, 64, 76), Text = Color.FromArgb(236, 238, 242),
        Muted = Color.FromArgb(160, 168, 182), Accent = Color.FromArgb(182, 227, 75),
        Good = Color.FromArgb(120, 210, 120), Bad = Color.FromArgb(255, 122, 110), Warn = Color.FromArgb(245, 190, 80);
    public static int S(int v) { return (int)Math.Round(v * K); }
    public static Font F(float size, FontStyle st = FontStyle.Regular) { return new Font("Segoe UI", size * FontK, st); }

    public static T At<T>(T c, int x, int y, int w, int h) where T : Control
    { c.SetBounds(S(x), S(y), S(w), S(h)); return c; }

    public static Label Lbl(Control p, string t, int x, int y, int w, int h, float size = 9.5f, bool bold = false, Color? col = null)
    {
        var l = At(new Label { Text = t, Font = F(size, bold ? FontStyle.Bold : FontStyle.Regular), ForeColor = col ?? Text, BackColor = Color.Transparent, UseMnemonic = false }, x, y, w, h);
        p.Controls.Add(l); return l;
    }
    public static Btn Button(Control p, string t, int x, int y, int w, Action click, bool primary = false)
    {
        var b = At(new Btn { Text = t, Primary = primary, Font = F(9.5f, primary ? FontStyle.Bold : FontStyle.Regular) }, x, y, w, 36);
        b.Click += (s, e) => click(); p.Controls.Add(b); return b;
    }
    public static TextBox Box(Control p, int x, int y, int w, bool password = false)
    {
        var t = At(new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Field, ForeColor = Text, Font = F(11), UseSystemPasswordChar = password }, x, y, w, 30);
        p.Controls.Add(t); return t;
    }
    public static ComboBox Combo(Control p, int x, int y, int w, string[] items, int sel)
    {
        var c = At(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Text, Font = F(10) }, x, y, w, 30);
        c.Items.AddRange(items); c.SelectedIndex = sel >= 0 && sel < items.Length ? sel : 0; p.Controls.Add(c); return c;
    }
    public static CheckBox Check(Control p, string t, int x, int y, int w, bool on)
    {
        var c = At(new CheckBox { Text = t, Checked = on, Font = F(9.5f), ForeColor = Text, BackColor = Color.Transparent }, x, y, w, 26);
        p.Controls.Add(c); return c;
    }
    public static ItemList List(Control p, int x, int y, int w, int h)
    { var l = At(new ItemList(), x, y, w, h); p.Controls.Add(l); return l; }

    public static void Error(IWin32Window o, string m) { MessageBox.Show(o, m, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    public static bool Ask(IWin32Window o, string m) { return MessageBox.Show(o, m, AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }
}

class Btn : Button
{
    public bool Primary; bool hover;
    public Btn() { FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent == null ? Ui.Bg : Parent.BackColor);
        var fill = !Enabled ? Ui.Panel : Primary ? (hover ? ControlPaint.Light(Ui.Accent, .4f) : Ui.Accent) : (hover ? Ui.Line : Ui.Field);
        var r = new Rectangle(1, 1, Width - 3, Height - 3); int d = Ui.S(12);
        using (var p = new GraphicsPath())
        {
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            if (Focused || !Enabled) using (var pen = new Pen(Focused ? Ui.Text : Ui.Line)) g.DrawPath(pen, p);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, !Enabled ? Ui.Muted : Primary ? Ui.Bg : Ui.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

class Item { public string Title, Sub; public object Tag; }

class ItemList : ListBox
{
    public string EmptyText = "";
    public ItemList()
    {
        DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = Ui.S(48); BorderStyle = BorderStyle.None;
        BackColor = Ui.Panel; ForeColor = Ui.Text; IntegralHeight = false;
    }
    public Item Sel { get { return SelectedItem as Item; } }
    public void Fill(IEnumerable<Item> items)
    {
        var old = Sel == null ? null : Sel.Title;
        BeginUpdate(); Items.Clear(); foreach (var i in items) Items.Add(i); EndUpdate();
        for (int i = 0; i < Items.Count; i++) if (((Item)Items[i]).Title == old) SelectedIndex = i;
        Invalidate();
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        var it = (Item)Items[e.Index]; bool sel = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(sel ? Ui.Field : Ui.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
        if (sel) using (var b = new SolidBrush(Ui.Accent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y, Ui.S(3), e.Bounds.Height);
        int x = e.Bounds.X + Ui.S(14), w = e.Bounds.Width - Ui.S(20); var f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
        bool sub = !string.IsNullOrEmpty(it.Sub);
        using (var t = Ui.F(10.5f, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, it.Title, t, new Rectangle(x, e.Bounds.Y + Ui.S(sub ? 4 : 0), w, sub ? Ui.S(23) : e.Bounds.Height), Ui.Text, f);
        if (sub) using (var t = Ui.F(8.5f)) TextRenderer.DrawText(e.Graphics, it.Sub, t, new Rectangle(x, e.Bounds.Y + Ui.S(26), w, Ui.S(18)), Ui.Muted, f);
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x000F && Items.Count == 0 && EmptyText != "")
            using (var g = CreateGraphics()) using (var t = Ui.F(9.5f))
                TextRenderer.DrawText(g, EmptyText, t, Rectangle.Inflate(ClientRectangle, -Ui.S(24), 0), Ui.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}

class Dot : Control
{
    Color c = Ui.Muted;
    public Color Col { set { c = value; Invalidate(); } }
    protected override void OnPaint(PaintEventArgs e)
    { e.Graphics.Clear(Parent.BackColor); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var b = new SolidBrush(c)) e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1); }
}

// Jendela utama: navigasi kiri + halaman kanan
class Shell : Form
{
    readonly List<Button> navs = new List<Button>(); readonly List<Panel> pages = new List<Panel>(); readonly Panel side;
    protected const int CW = 700, CH = 600;
    public Shell(string title, string role)
    {
        Text = title; BackColor = Ui.Bg; ForeColor = Ui.Text; Font = Ui.F(9.5f); AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(Ui.S(190 + CW), Ui.S(CH)); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        side = Ui.At(new Panel { BackColor = Ui.Panel }, 0, 0, 190, CH); Controls.Add(side);
#if !STORE
        badge = Ui.Button(side, "", 12, CH - 96, 166, () => { if (upd != null) Go(updIndex); }, true); badge.Visible = false;
#endif
#if STORE
        Ui.Lbl(side, "Versi " + AppInfo.Version, 21, CH - 36, 160, 20, 8.5f, false, Ui.Muted);
#else
        Ui.Lbl(side, "Versi " + AppInfo.Version, 21, CH - 128, 160, 20, 8.5f, false, Ui.Muted);
#endif
#if !STORE
        Ui.Button(side, "Ganti peran", 12, CH - 50, 166, () => { if (CanLeave()) { Program.Home(); Close(); } });
#endif
        
#if STORE
        Ui.Lbl(side, "Bernka", 20, 22, 168, 26, 13, true);
#else
        Ui.Lbl(side, "Cloud Gaming", 20, 22, 168, 26, 13, true);
#endif
        Ui.Lbl(side, role, 21, 49, 160, 20, 9.5f, false, Ui.Accent);
    }
    protected Panel Page(string name, string heading, string sub)
    {
        int i = pages.Count; var p = Ui.At(new Panel { BackColor = Ui.Bg, Visible = i == 0 }, 190, 0, CW, CH); Controls.Add(p); pages.Add(p);
        Ui.Lbl(p, heading, 28, 20, 640, 34, 16, true); Ui.Lbl(p, sub, 29, 56, 640, 38, 9.5f, false, Ui.Muted);
        var b = Ui.At(new Button { Text = name, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Font = Ui.F(10), ForeColor = Ui.Text, BackColor = i == 0 ? Ui.Field : Ui.Panel, Cursor = Cursors.Hand, Padding = new Padding(Ui.S(12), 0, 0, 0) }, 8, 92 + i * 44, 174, 40);
        b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => Go(i); side.Controls.Add(b); navs.Add(b); return p;
    }
#if STORE
    // Pembaruan diurus Microsoft Store, jadi halaman ini hanya berisi informasi
    protected void AddUpdatePage()
    {
        var p = Page("Tentang", "Tentang aplikasi", "Pembaruan dipasang otomatis oleh Microsoft Store.");
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 118); p.Controls.Add(c);
        Ui.Lbl(c, "Versi terpasang", 18, 14, 160, 22, 10, false, Ui.Muted); Ui.Lbl(c, AppInfo.Version, 180, 10, 200, 30, 14, true);
        Ui.Button(c, "Cek di Microsoft Store", 18, 62, 200, () => Sys.Open("ms-windows-store://downloadsandupdates"), true);
        Ui.Button(c, "Kebijakan privasi", 230, 62, 160, () => Sys.Open(AppInfo.PrivacyUrl));
        Ui.Button(c, "Lisensi", 402, 62, 110, () => { using (var d = new NotesForm("Lisensi MIT", AppInfo.LicenseText)) d.ShowDialog(this); });
        Ui.Lbl(p, "Butuh PC host", 28, 236, 640, 24, 11, true);
        Ui.Lbl(p, "Aplikasi ini menampilkan game dari PC lain milik Anda yang menjalankan Sunshine. Gambar dan kontrol diteruskan oleh Moonlight. Untuk bermain di luar rumah, kedua komputer juga perlu Tailscale. Sunshine, Moonlight, dan Tailscale adalah program terpisah dari pembuatnya masing-masing.", 28, 264, 640, 96, 10, false, Ui.Muted);
        Ui.Button(p, "Bantuan dan kode sumber", 28, 366, 220, () => Sys.Open(AppInfo.HomeUrl));
    }
#else
    Btn badge; UpdatePage upd; int updIndex;
    // Dipanggil di akhir konstruktor Host dan Client
    protected void AddUpdatePage()
    {
        updIndex = pages.Count; upd = new UpdatePage(this, Page("Pembaruan", "Pembaruan", "Versi terbaru diambil dari GitHub Releases " + Updater.Repo + "."), badge);
        Shown += (s, e) =>
        {
            var prev = Updater.PreviousRun();
            if (prev != null) using (var d = new NotesForm("Yang baru di versi " + AppInfo.Version, AppInfo.NotesText(prev))) d.ShowDialog(this);
            upd.Auto();
        };
    }
#endif
    protected int Current { get { return pages.FindIndex(p => p.Visible); } }
    public void Go(int i)
    {
        for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == i; navs[k].BackColor = k == i ? Ui.Field : Ui.Panel; }
        OnPage(i);
    }
    protected virtual void OnPage(int i) { }
    protected virtual bool CanLeave() { return true; }
    // Kerjakan di latar, hasilnya kembali ke layar
    public void Bg<T>(Func<T> work, Action<T> done, Action<Exception> fail = null)
    {
        Task.Run(() =>
        {
            T r = default(T); Exception err = null;
            try { r = work(); } catch (Exception e) { err = e; }
            Post(() => { if (err == null) done(r); else if (fail != null) fail(err); else Ui.Error(this, err.Message); });
        });
    }
    public void Post(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { } }
}

static class Sys
{
    public static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 32000000 };
    public static string PF { get { return Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); } }
    public static string DataDir { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CloudGaming"); Directory.CreateDirectory(d); return d; } }
#if TEST
    public static string Tailscale { get { return Environment.GetEnvironmentVariable("CG_TS"); } }
#else
    public static string Tailscale { get { var p = Path.Combine(PF, "Tailscale", "tailscale.exe"); return File.Exists(p) ? p : null; } }
#endif

    // Aturan kutip argumen Windows (CommandLineToArgvW)
    public static string Q(string a)
    {
        if (a.Length > 0 && Regex.IsMatch(a, @"^[A-Za-z0-9_\-.:/=\\]+$") && !a.EndsWith("\\")) return a;
        return "\"" + Regex.Replace(Regex.Replace(a, @"(\\*)""", "$1$1\\\""), @"(\\+)$", "$1$1") + "\"";
    }
    public static int Run(string exe, string args, int timeoutMs, Action<string> line, bool withErr = true)
    {
        var si = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        using (var p = new Process { StartInfo = si })
        {
            object k = new object();
            p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (k) line(e.Data); };
            p.ErrorDataReceived += (s, e) => { if (e.Data != null && withErr) lock (k) line(e.Data); };
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } throw new Exception(Path.GetFileName(exe) + " tidak merespons dalam " + timeoutMs / 1000 + " detik."); }
            p.WaitForExit(); return p.ExitCode;
        }
    }
    public static string Out(string exe, string args, int timeoutMs = 15000, bool withErr = false)
    { var sb = new StringBuilder(); Run(exe, args, timeoutMs, l => sb.AppendLine(l), withErr); return sb.ToString().Trim(); }

    public static string TailscaleIp()
    {
        if (Tailscale == null) return null;
        try { var m = Regex.Match(Out(Tailscale, "ip -4", 8000), @"^100\.\d{1,3}\.\d{1,3}\.\d{1,3}", RegexOptions.Multiline); return m.Success ? m.Value : null; } catch { return null; }
    }
    public static void TailscaleLogin(Action<string> log)
    {
        if (TailscaleIp() != null) return;
        log("Login Tailscale di browser. Pakai akun yang sama di Host dan Client."); bool opened = false;
        Run(Tailscale, "up", 300000, l =>
        {
            var m = Regex.Match(l, @"https://login\.tailscale\.com/\S+");
            if (m.Success && !opened) { opened = true; Open(m.Value); } else if (l.Trim() != "" && !m.Success) log(l.Trim());
        });
        if (TailscaleIp() == null) throw new Exception("Tailscale belum tersambung. Buka ikon Tailscale di taskbar, login, lalu coba lagi.");
    }
    public static void Open(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { } }

#if !STORE
    // Winget sengaja tampil: ketentuan lisensi dibaca dan disetujui pengguna sendiri
    public static void Winget(string id, string name, string url, Func<bool> installed, Action<string> log)
    {
        if (installed()) { log(name + " sudah terpasang."); return; }
        log("Memasang " + name + ". Jika jendela winget bertanya soal ketentuan, jawab di sana.");
        try
        {
            using (var p = Process.Start(new ProcessStartInfo("winget.exe", "install --id " + id + " --exact --source winget") { UseShellExecute = true }))
            {
                p.WaitForExit();
                if (!installed()) throw new Exception(name + " belum terpasang (kode winget " + p.ExitCode + "). Coba lagi, atau pasang manual dari situs resminya.");
            }
        }
        catch (System.ComponentModel.Win32Exception) { Open(url); throw new Exception("winget tidak ada di PC ini. Halaman unduhan resmi " + name + " dibuka di browser. Pasang dari sana, lalu klik tombol siapkan lagi."); }
        log(name + " terpasang.");
    }
#endif
    public static bool ValidHost(string h) { return Regex.IsMatch(h, @"^[A-Za-z0-9][A-Za-z0-9.\-]{0,252}$"); }

    // Nomor build Windows; 22000 ke atas berarti Windows 11
    public static int Build
    {
        get
        {
#if TEST
            var t = Environment.GetEnvironmentVariable("CG_BUILD"); if (t != null) return int.Parse(t);
#endif
            try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) return int.Parse((string)k.GetValue("CurrentBuildNumber")); } catch { return 0; }
        }
    }
    public static bool Arm { get { return (Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432") ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "").ToUpperInvariant().StartsWith("ARM"); } }
}
