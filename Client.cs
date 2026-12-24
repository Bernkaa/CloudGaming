// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Prefs
{
    public string Host = ""; public int Res = 1, Fps = 1, Mbps = 15, Codec, Mode; public bool Desktop, Keys = true, Overlay, FMap = true;
    static string F { get { return Path.Combine(Sys.DataDir, "client.json"); } }
    public static Prefs Load() { try { return Sys.Json.Deserialize<Prefs>(File.ReadAllText(F)) ?? new Prefs(); } catch { return new Prefs(); } }
    public void Save() { try { File.WriteAllText(F, Sys.Json.Serialize(this)); } catch { } }
}

static class Moonlight
{
#if TEST
    public static string Exe { get { return Environment.GetEnvironmentVariable("CG_ML"); } }
#else
    public static string Exe { get { var p = Path.Combine(Sys.PF, "Moonlight Game Streaming", "Moonlight.exe"); return File.Exists(p) ? p : null; } }
#endif
    public static readonly string[] Res = { "1280x720", "1920x1080", "2560x1440", "3840x2160" }, Fps = { "30", "60", "90", "120" }, Codec = { "auto", "H.264", "HEVC", "AV1" }, Mode = { "fullscreen", "borderless", "windowed" };
    static string Pick(string[] a, int i) { return a[Math.Max(0, Math.Min(a.Length - 1, i))]; }
    public static string StreamArgs(string host, string app, Prefs p)
    {
        return string.Join(" ", new[] { "stream", host, app, "--resolution", Pick(Res, p.Res), "--fps", Pick(Fps, p.Fps), "--bitrate", (p.Mbps * 1000).ToString(), "--video-codec", Pick(Codec, p.Codec), "--display-mode", Pick(Mode, p.Mode),
            p.Desktop ? "--absolute-mouse" : "--no-absolute-mouse", "--capture-system-keys", p.Keys ? "fullscreen" : "never", p.Overlay ? "--performance-overlay" : "--no-performance-overlay", "--no-vsync" }.Select(Sys.Q));
    }
    public static List<string> Apps(string host)
    {
        var all = new List<string>(); int code = Sys.Run(Exe, "list " + Sys.Q(host), 45000, l => all.Add(l.Trim()));
        if (code != 0)
        {
            var t = string.Join(" ", all); if (t.Contains("not been paired")) throw new Exception("Laptop ini belum diizinkan oleh host. Klik Hubungkan.");
            throw new Exception("Host tidak terjangkau. Pastikan PC host menyala, Sunshine berjalan, dan Tailscale aktif di kedua sisi.");
        }
        return all.Where(x => x != "").ToList();
    }
}

class Bars : Control
{
    public readonly List<double> V = new List<double>(); public Bars() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Ui.Panel); int n = 15, gap = Ui.S(8), pad = Ui.S(20), w = (Width - pad * 2 - gap * (n - 1)) / n, h = Height - Ui.S(54); double max = Math.Max(50, V.Count == 0 ? 0 : V.Max());
        using (var f = Ui.F(8)) for (int i = 0; i < n; i++)
        {
            int x = pad + i * (w + gap); if (i >= V.Count) { using (var b = new SolidBrush(Ui.Line)) e.Graphics.FillRectangle(b, x, Height - Ui.S(20), w, Ui.S(2)); continue; }
            int bh = Math.Max(Ui.S(3), (int)(h * V[i] / max)); using (var b = new SolidBrush(ClientForm.Grade(V[i]))) e.Graphics.FillRectangle(b, x, Height - Ui.S(18) - bh, w, bh);
            TextRenderer.DrawText(e.Graphics, V[i].ToString("0"), f, new Rectangle(x - gap, Height - Ui.S(38) - bh, w + gap * 2, Ui.S(18)), Ui.Muted, TextFormatFlags.HorizontalCenter);
        }
    }
}

class ClientForm : Shell
{
    readonly Prefs prefs = Prefs.Load(); TextBox host, log; ItemList games; Label lState, lPin, lPinInfo, lLag, lBit, lMl, lTs; Btn bPlay, bPair, bLoad, bQuit, bPing, bSetup; Bars bars; Dot dMl, dTs;
    public static Color Grade(double ms) { return ms <= 40 ? Ui.Good : ms <= 100 ? Ui.Warn : Ui.Bad; }

    public ClientForm() : base("Cloud Gaming Client", "Client: tempat bermain")
    {
        var p = Page("Main", "Main dari laptop ini", "Alamat host tampil di PC host (menu Status), diawali 100.");
        Ui.Lbl(p, "Alamat host", 28, 96, 200, 20); host = Ui.Box(p, 28, 117, 270); host.Font = Ui.F(12); host.Text = prefs.Host;
        bPair = Ui.Button(p, "Hubungkan", 310, 114, 120, Pair, true); bLoad = Ui.Button(p, "Muat daftar game", 440, 114, 160, LoadGames);
        lState = Ui.Lbl(p, "", 28, 158, 644, 22, 9.5f, false, Ui.Muted);
        games = Ui.List(p, 28, 184, 644, 350); games.EmptyText = "Isi alamat host lalu klik Hubungkan (pertama kali) atau Muat daftar game."; games.DoubleClick += (s, e) => Play();
        lPin = Ui.At(new Label { BackColor = Ui.Panel, ForeColor = Ui.Accent, Font = Ui.F(44, FontStyle.Bold), TextAlign = ContentAlignment.BottomCenter, Visible = false }, 28, 184, 644, 170);
        lPinInfo = Ui.At(new Label { BackColor = Ui.Panel, ForeColor = Ui.Text, Font = Ui.F(10.5f), TextAlign = ContentAlignment.TopCenter, Padding = new Padding(Ui.S(60), Ui.S(14), Ui.S(60), 0), Visible = false }, 28, 354, 644, 180);
        lPinInfo.Text = "Ketik PIN ini di PC host: buka Cloud Gaming sebagai Host, menu Pairing, lalu klik Izinkan perangkat.\n\nJendela Moonlight ikut terbuka. Biarkan sampai pairing selesai, lalu tutup.";
        p.Controls.Add(lPin); p.Controls.Add(lPinInfo);
        bPlay = Ui.Button(p, "Main", 28, 548, 200, Play, true); bQuit = Ui.Button(p, "Tutup game di host", 502, 548, 170, QuitGame);

        p = Page("Gambar dan kontrol", "Gambar dan kontrol", "Keyboard, mouse, dan controller di laptop ini langsung mengendalikan game di host.");
        Opt(p, 0, 0, "Resolusi", new[] { "720p", "1080p", "1440p", "4K" }, prefs.Res, i => prefs.Res = i); Opt(p, 1, 0, "Frame per detik", Moonlight.Fps, prefs.Fps, i => prefs.Fps = i);
        Opt(p, 0, 1, "Codec video", new[] { "Otomatis", "H.264", "HEVC", "AV1" }, prefs.Codec, i => prefs.Codec = i); Opt(p, 1, 1, "Tampilan", new[] { "Layar penuh", "Tanpa bingkai", "Jendela" }, prefs.Mode, i => prefs.Mode = i);
        lBit = Ui.Lbl(p, "", 28, 236, 640, 22); var tb = Ui.At(new TrackBar { Minimum = 3, Maximum = 80, Value = Math.Max(3, Math.Min(80, prefs.Mbps)), TickFrequency = 10, BackColor = Ui.Bg }, 22, 258, 650, 45); p.Controls.Add(tb);
        Action bit = () => lBit.Text = "Bitrate: " + tb.Value + " Mbps. Turunkan kalau gambar patah-patah, naikkan kalau buram."; bit(); tb.ValueChanged += (s, e) => { prefs.Mbps = tb.Value; bit(); prefs.Save(); };
        Chk(p, 312, "Mode mouse desktop (untuk game strategi atau mengatur Windows; matikan untuk game FPS)", prefs.Desktop, v => prefs.Desktop = v);
        Chk(p, 342, "Kirim Alt+Tab dan tombol Windows ke host saat layar penuh", prefs.Keys, v => prefs.Keys = v); Chk(p, 372, "Tampilkan statistik lag saat bermain", prefs.Overlay, v => prefs.Overlay = v);
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 416, 644, 152); p.Controls.Add(c); Ui.Lbl(c, "Pintasan saat bermain", 18, 12, 400, 22, 10, true);
        var sc = new[] { "Ctrl + Alt + Shift + Q", "Keluar dari sesi", "Ctrl + Alt + Shift + Z", "Lepas atau tangkap mouse dan keyboard", "Ctrl + Alt + Shift + X", "Ganti layar penuh atau jendela", "Ctrl + Alt + Shift + S", "Tampilkan statistik" };
        for (int i = 0; i < 4; i++) { Ui.Lbl(c, sc[i * 2], 18, 40 + i * 26, 190, 22, 9.5f, true, Ui.Accent); Ui.Lbl(c, sc[i * 2 + 1], 216, 40 + i * 26, 410, 22); }

        p = Page("Cek lag", "Cek lag ke host", "Mengukur waktu bolak-balik ke host lewat Tailscale sebanyak 15 kali, dalam milidetik.");
        bars = Ui.At(new Bars(), 28, 100, 644, 260); p.Controls.Add(bars); bPing = Ui.Button(p, "Mulai cek", 28, 376, 150, Ping, true); lLag = Ui.Lbl(p, "", 28, 428, 644, 120, 11);

        p = Page("Komponen", "Komponen", "Moonlight menampilkan gambar dan mengirim kontrol. Tailscale menghubungkan laptop ini dengan host.");
        c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 92); p.Controls.Add(c); dMl = Row(c, 14, "Moonlight", out lMl); dTs = Row(c, 50, "Tailscale", out lTs);
        bSetup = Ui.Button(p, "Siapkan laptop ini", 28, 206, 200, Setup, true);
        Ui.Lbl(p, "Kalau ini laptop kantor, minta izin tim IT dulu sebelum memasang Tailscale.", 28, 252, 640, 22, 9, false, Ui.Warn);
        log = Ui.At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Ui.Panel, ForeColor = Ui.Muted, Font = Ui.F(9.5f), ScrollBars = ScrollBars.Vertical }, 28, 284, 644, 290); p.Controls.Add(log);

        KeyboardPage();
        AddUpdatePage();
        FormClosing += (s, e) => SaveHost();
        Shown += (s, e) => Comp(ok => { if (!ok) Go(3); else if (Sys.ValidHost(prefs.Host)) LoadGames(); });
    }
    Dot Row(Panel c, int y, string name, out Label val)
    { var d = Ui.At(new Dot(), 18, y + 6, 12, 12); c.Controls.Add(d); Ui.Lbl(c, name, 42, y, 120, 24, 10, false, Ui.Muted); val = Ui.Lbl(c, "memeriksa", 170, y, 460, 24, 10, true); return d; }
    // Tes tombol F: menunjukkan apa yang sebenarnya dikirim keyboard laptop ini
    readonly Label[] tiles = new Label[12]; Label lKey;
    void KeyboardPage()
    {
        var p = Page("Tombol F1-F12", "Tombol F1 sampai F12", "Banyak laptop mengirim volume atau kecerahan saat F1-F12 ditekan. Tes di sini sebelum bermain.");
        Ui.Lbl(p, "Tekan F1, F2, F3, dan seterusnya sekarang:", 28, 100, 640, 22, 10, true);
        for (int i = 0; i < 12; i++) { tiles[i] = Ui.At(new Label { Text = "F" + (i + 1), TextAlign = ContentAlignment.MiddleCenter, Font = Ui.F(10, FontStyle.Bold), BackColor = Ui.Field, ForeColor = Ui.Muted }, 28 + i * 54, 130, 50, 44); p.Controls.Add(tiles[i]); }
        lKey = Ui.Lbl(p, "Belum ada tombol F yang terbaca.", 28, 186, 644, 44, 10, false, Ui.Muted);
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 240, 644, 128); p.Controls.Add(c);
        Ui.Lbl(c, "Cara 1: ubah mode Fn di laptop", 18, 12, 600, 24, 10.5f, true);
        Ui.Lbl(c, "Tekan Fn + Esc sekali (di banyak laptop ini mengunci mode F1-F12), lalu tes lagi di atas. Kalau tidak berubah, coba tahan Fn sambil menekan F1. Di beberapa merek, pengaturannya ada di BIOS dengan nama Action Keys Mode, Hotkey Mode, atau Function Key Behavior.", 18, 40, 608, 80, 9.5f, false, Ui.Muted);
        c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 380, 644, 150); p.Controls.Add(c);
        Ui.Lbl(c, "Cara 2: pakai Caps Lock sebagai pengganti", 18, 12, 600, 24, 10.5f, true);
        Ui.Lbl(c, "Tahan Caps Lock lalu tekan 1 untuk F1, 2 untuk F2, sampai 0 untuk F10, - untuk F11, dan = untuk F12. Hanya berlaku di dalam layar game. Caps Lock yang ditekan sendiri tetap berfungsi biasa.", 18, 40, 608, 62, 9.5f, false, Ui.Muted);
        Chk(c, 110, "Aktifkan Caps Lock + angka saat bermain", prefs.FMap, v => prefs.FMap = v, 18);
    }
    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        if (Current == 4 && KeyTest(k)) return true;
        return base.ProcessCmdKey(ref m, k);
    }
    bool KeyTest(Keys k)
    {
        if (k >= System.Windows.Forms.Keys.F1 && k <= System.Windows.Forms.Keys.F12)
        {
            int i = k - System.Windows.Forms.Keys.F1; tiles[i].BackColor = Ui.Good; tiles[i].ForeColor = Ui.Bg;
            lKey.ForeColor = Ui.Good; lKey.Text = "F" + (i + 1) + " terbaca. Tombol yang menyala hijau akan diteruskan ke host saat bermain."; return true;
        }
        if ((int)k >= 0xA6 && (int)k <= 0xB7) { lKey.ForeColor = Ui.Warn; lKey.Text = "Keyboard mengirim tombol media, bukan tombol F. Itu sebabnya host tidak menerima F1-F12. Pakai Cara 1 atau Cara 2."; }
        return false;
    }
    void Opt(Panel p, int col, int row, string t, string[] items, int sel, Action<int> set)
    { int x = 28 + col * 330, y = 98 + row * 68; Ui.Lbl(p, t, x, y, 300, 20); var c = Ui.Combo(p, x, y + 22, 314, items, sel); c.SelectedIndexChanged += (s, e) => { set(c.SelectedIndex); prefs.Save(); }; }
    void Chk(Panel p, int y, string t, bool on, Action<bool> set, int x = 28) { var c = Ui.Check(p, t, x, y, 610, on); c.CheckedChanged += (s, e) => { set(c.Checked); prefs.Save(); }; }
    void Log(string t) { Post(() => log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + t + Environment.NewLine)); }
    void SaveHost() { prefs.Host = host.Text.Trim(); prefs.Save(); }
    protected override void OnPage(int i) { if (i == 3) Comp(null); }

    void Comp(Action<bool> done)
    {
        Bg(() => new[] { Moonlight.Exe, Sys.Tailscale, Sys.TailscaleIp() }, r =>
        {
            lMl.Text = r[0] != null ? "Terpasang" : "Belum terpasang"; dMl.Col = r[0] != null ? Ui.Good : Ui.Bad;
            lTs.Text = r[2] != null ? "Tersambung (" + r[2] + ")" : r[1] != null ? "Belum login atau terputus" : "Belum terpasang"; dTs.Col = r[2] != null ? Ui.Good : r[1] != null ? Ui.Warn : Ui.Bad;
            if (done != null) done(r[0] != null && r[2] != null);
        });
    }
    void Setup()
    {
        bSetup.Enabled = false;
        Bg(() =>
        {
            Sys.Winget("MoonlightGameStreamingProject.Moonlight", "Moonlight", "https://github.com/moonlight-stream/moonlight-qt/releases/latest", () => Moonlight.Exe != null, Log); Sys.Winget("Tailscale.Tailscale", "Tailscale", "https://tailscale.com/download/windows", () => Sys.Tailscale != null, Log); Sys.TailscaleLogin(Log); return 0;
        }, r => { bSetup.Enabled = true; Log("Selesai. Buka menu Main untuk menghubungkan ke host."); Comp(null); }, x => { bSetup.Enabled = true; Log("GAGAL: " + x.Message); Comp(null); });
    }
    bool Ready()
    {
        SaveHost(); if (Moonlight.Exe == null) { Ui.Error(this, "Moonlight belum terpasang. Buka menu Komponen."); return false; }
        if (!Sys.ValidHost(prefs.Host)) { Ui.Error(this, "Isi alamat host dulu, contohnya 100.101.102.103."); return false; } return true;
    }
    void State(string t, Color c) { lState.Text = t; lState.ForeColor = c; }
    void ShowPin(string pin) { lPin.Visible = lPinInfo.Visible = pin != null; games.Visible = pin == null; if (pin != null) lPin.Text = pin; }

    void Pair()
    {
        if (!Ready()) return; string pin; using (var r = RandomNumberGenerator.Create()) { var b = new byte[4]; r.GetBytes(b); pin = (BitConverter.ToUInt32(b, 0) % 10000).ToString("0000"); }
        ShowPin(pin); bPair.Enabled = bLoad.Enabled = bPlay.Enabled = false; State("Menunggu persetujuan di PC host.", Ui.Warn); var h = prefs.Host;
        Bg(() => { using (var p = Process.Start(new ProcessStartInfo(Moonlight.Exe, "pair " + Sys.Q(h) + " --pin " + pin) { UseShellExecute = false })) p.WaitForExit(); return 0; },
            r => { PairEnd(); LoadGames(); }, x => { PairEnd(); Ui.Error(this, x.Message); });
    }
    void PairEnd() { ShowPin(null); bPair.Enabled = bLoad.Enabled = bPlay.Enabled = true; }
    void LoadGames()
    {
        if (!Ready()) return; bLoad.Enabled = false; State("Menghubungi host.", Ui.Muted); var h = prefs.Host;
        Bg(() => Moonlight.Apps(h), r => { bLoad.Enabled = true; games.Fill(r.Select(x => new Item { Title = x })); if (games.SelectedIndex < 0 && r.Count > 0) games.SelectedIndex = 0; State("Terhubung. " + r.Count + " pilihan tersedia.", Ui.Good); },
            x => { bLoad.Enabled = true; games.Fill(new Item[0]); State(x.Message, Ui.Bad); });
    }
    void Play()
    {
        if (!Ready()) return; if (games.Sel == null) { Ui.Error(this, "Pilih game dulu."); return; }
        var args = Moonlight.StreamArgs(prefs.Host, games.Sel.Title, prefs); var name = games.Sel.Title; bPlay.Enabled = false; State("Sedang memainkan " + name + ". Keluar dengan Ctrl + Alt + Shift + Q.", Ui.Accent);
        bool fmap = prefs.FMap;
        Bg(() => { using (var p = Process.Start(new ProcessStartInfo(Moonlight.Exe, args) { UseShellExecute = false })) using (fmap ? new FHook(p.Id) : null) p.WaitForExit(); return 0; }, r => { bPlay.Enabled = true; State("Sesi selesai. Game mungkin masih berjalan di host.", Ui.Muted); }, x => { bPlay.Enabled = true; Ui.Error(this, x.Message); });
    }
    void QuitGame()
    {
        if (!Ready() || !Ui.Ask(this, "Tutup game yang sedang berjalan di host? Progres yang belum disimpan bisa hilang.")) return; bQuit.Enabled = false; var h = prefs.Host;
        Bg(() => Sys.Run(Moonlight.Exe, "quit " + Sys.Q(h), 45000, l => { }), r => { bQuit.Enabled = true; State(r == 0 ? "Game di host ditutup." : "Tidak ada game yang bisa ditutup.", Ui.Muted); }, x => { bQuit.Enabled = true; State(x.Message, Ui.Bad); });
    }
    public static double? ParsePong(string l) { var m = Regex.Match(l, @" in (\d+(?:\.\d+)?)ms"); return m.Success ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : (double?)null; }
    void Ping()
    {
        SaveHost(); if (Sys.Tailscale == null) { Ui.Error(this, "Tailscale belum terpasang. Buka menu Komponen."); return; }
        if (!Sys.ValidHost(prefs.Host)) { Ui.Error(this, "Isi alamat host di menu Main dulu."); return; }
        bars.V.Clear(); bars.Invalidate(); bPing.Enabled = false; lLag.ForeColor = Ui.Muted; lLag.Text = "Mengukur..."; var h = prefs.Host; bool relay = false;
        Bg(() => Sys.Run(Sys.Tailscale, "ping --until-direct=false -c 15 " + Sys.Q(h), 120000, l => { var v = ParsePong(l); if (v != null) { relay = l.Contains("DERP"); Post(() => { bars.V.Add(v.Value); bars.Invalidate(); }); } }), r =>
        {
            bPing.Enabled = true; if (bars.V.Count == 0) { lLag.ForeColor = Ui.Bad; lLag.Text = "Tidak ada balasan. Pastikan host menyala dan Tailscale aktif di kedua sisi."; return; }
            double a = bars.V.Average(); lLag.ForeColor = Grade(a); lLag.Text = "Rata-rata " + a.ToString("0") + " ms. " + (a <= 40 ? "Nyaman untuk hampir semua game." : a <= 100 ? "Cukup untuk RPG dan strategi, berat untuk FPS kompetitif." : "Hanya cocok untuk game santai.")
                + "\n" + (relay ? "Koneksi masih lewat relay, jadi lag lebih tinggi dari seharusnya. Coba jaringan lain." : "Koneksi langsung ke host.");
        }, x => { bPing.Enabled = true; lLag.ForeColor = Ui.Bad; lLag.Text = x.Message; });
    }
    protected override bool CanLeave() { if (!bSetup.Enabled) Ui.Error(this, "Tunggu sampai penyiapan selesai."); return bSetup.Enabled; }
}
