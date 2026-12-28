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

class Prefs : Quality
{
    public string Host = "", Mac = ""; public bool Keys = true, Overlay, FMap = true, Home = AppInfo.HomeDefault, Guided;
    public Dictionary<string, Quality> PerGame = new Dictionary<string, Quality>(); public List<string> Games = new List<string>();
    public Quality For(string game) { Quality q; return game != null && PerGame != null && PerGame.TryGetValue(game, out q) ? q : this; }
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
    public static string StreamArgs(string host, string app, Quality q, Prefs p)
    {
        return string.Join(" ", new[] { "stream", host, app, "--resolution", Pick(Res, q.Res), "--fps", Pick(Fps, q.Fps), "--bitrate", (q.Mbps * 1000).ToString(), "--video-codec", Pick(Codec, q.Codec), "--display-mode", Pick(Mode, q.Mode),
            q.Desktop ? "--absolute-mouse" : "--no-absolute-mouse", q.Pacing ? "--frame-pacing" : "--no-frame-pacing", "--video-decoder", q.Hw ? "hardware" : "auto", "--capture-system-keys", p.Keys ? "fullscreen" : "never", p.Overlay ? "--performance-overlay" : "--no-performance-overlay", "--no-vsync" }.Select(Sys.Q));
    }
    public static List<string> Apps(string host)
    {
        var all = new List<string>(); int code = Sys.Run(Exe, "list " + Sys.Q(host), 45000, l => all.Add(l.Trim()));
        if (code != 0)
        {
            var t = string.Join(" ", all); if (t.Contains("not been paired")) throw new Exception("Laptop ini belum diizinkan oleh host. Klik Hubungkan.");
            throw new Exception("Host tidak terjangkau. Pastikan PC host menyala dan Sunshine berjalan, serta Tailscale aktif di kedua sisi (atau keduanya di Wi-Fi yang sama).");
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
    readonly Prefs prefs = Prefs.Load(); TextBox host, log; Btn bWake; bool connected; ItemList games; Label lState, lPin, lPinInfo, lLag, lPath, lBit, lMl, lTs; Btn bPlay, bPair, bLoad, bQuit, bPing, bSetup; Bars bars; Dot dMl, dTs;
    // Target realistis lewat internet: 20-30 ms
    public static Color Grade(double ms) { return ms <= 30 ? Ui.Good : ms <= 60 ? Ui.Warn : Ui.Bad; }

#if STORE
    public ClientForm() : base(AppInfo.Title, "Cloud Gaming")
#else
    public ClientForm() : base("Cloud Gaming Client", "Client: tempat bermain")
#endif
    {
        var p = Page("Main", "Main dari laptop ini", "Alamat host tampil di PC host, menu Status (Tailscale: 100.x, jaringan rumah: 192.168.x).");
        Ui.Lbl(p, "Alamat host", 28, 96, 200, 20); host = Ui.Box(p, 28, 117, 270); host.Font = Ui.F(12); host.Text = prefs.Host;
        bPair = Ui.Button(p, "Hubungkan", 310, 114, 120, Pair, true); bLoad = Ui.Button(p, "Muat daftar game", 440, 114, 160, LoadGames);
        lState = Ui.Lbl(p, "", 28, 158, 644, 22, 9.5f, false, Ui.Muted);
        games = Ui.List(p, 28, 184, 644, 350); games.EmptyText = "Isi alamat host lalu klik Hubungkan (pertama kali) atau Muat daftar game."; games.DoubleClick += (s, e) => Play(false);
        lPin = Ui.At(new Label { BackColor = Ui.Panel, ForeColor = Ui.Accent, Font = Ui.F(44, FontStyle.Bold), TextAlign = ContentAlignment.BottomCenter, Visible = false }, 28, 184, 644, 170);
        lPinInfo = Ui.At(new Label { BackColor = Ui.Panel, ForeColor = Ui.Text, Font = Ui.F(10.5f), TextAlign = ContentAlignment.TopCenter, Padding = new Padding(Ui.S(60), Ui.S(14), Ui.S(60), 0), Visible = false }, 28, 354, 644, 180);
        lPinInfo.Text = "Ketik PIN ini di PC host: buka Cloud Gaming sebagai Host, menu Pairing, lalu klik Izinkan perangkat. Tanpa aplikasi itu, ketik di halaman PIN milik Sunshine.\n\nJendela Moonlight ikut terbuka. Biarkan sampai pairing selesai, lalu tutup.";
        p.Controls.Add(lPin); p.Controls.Add(lPinInfo);
        bPlay = Ui.Button(p, "Main", 28, 548, 200, () => Play(false), true); bWake = Ui.Button(p, "Nyalakan host", 240, 548, 150, Wake); bQuit = Ui.Button(p, "Tutup game di host", 502, 548, 170, QuitGame);

        QualityPage();

        p = Page("Cek lag", "Cek lag ke host", "Mengukur waktu bolak-balik ke host 15 kali. Target realistis lewat internet: 20-30 ms; di jaringan rumah: 1-5 ms.");
        bars = Ui.At(new Bars(), 28, 100, 644, 260); p.Controls.Add(bars); bPing = Ui.Button(p, "Mulai cek", 28, 376, 150, Ping, true); lLag = Ui.Lbl(p, "", 28, 422, 644, 50, 11); lPath = Ui.Lbl(p, "", 28, 474, 644, 110, 9.5f, false, Ui.Muted);

        p = Page("Komponen", "Komponen", "Moonlight menampilkan gambar dan mengirim kontrol. Tailscale menghubungkan laptop ini dengan host dari jauh.");
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 92); p.Controls.Add(c); dMl = Row(c, 14, "Moonlight", out lMl); dTs = Row(c, 50, "Tailscale", out lTs);
        bSetup = Ui.Button(p, "Siapkan laptop ini", 28, 206, 200, Setup, true); Ui.Button(p, "Buat laporan masalah", 240, 206, 200, MakeReport);
        Chk(p, 252, "Jaringan rumah saja (tanpa Tailscale): host dan laptop ini di Wi-Fi atau LAN yang sama", prefs.Home, v => { prefs.Home = v; Comp(null); });
        Ui.Lbl(p, "Kalau ini laptop kantor, minta izin tim IT dulu sebelum memasang Tailscale.", 28, 282, 640, 22, 9, false, Ui.Warn);
        log = Ui.At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Ui.Panel, ForeColor = Ui.Muted, Font = Ui.F(9.5f), ScrollBars = ScrollBars.Vertical }, 28, 312, 644, 262); p.Controls.Add(log);

        KeyboardPage();
        PadPage();
        GuidePage();
#if STORE
        HostPage();
#endif
        AddUpdatePage();
        FormClosing += (s, e) => SaveHost();
        Shown += (s, e) => Comp(ok => { if (!prefs.Guided) { prefs.Guided = true; prefs.Save(); Go(6); } else if (!ok) Go(3); else if (Sys.ValidHost(prefs.Host)) LoadGames(); });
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
    // Kualitas gambar: bawaan untuk semua game, atau profil sendiri per game
    ComboBox cProfile, cRes, cFps, cCodec, cMode; TrackBar tbBit; CheckBox chDesk, chPace, chHw; Btn bDelProfile; Quality cur; string curGame; bool loading;
    void QualityPage()
    {
        var p = Page("Gambar dan kontrol", "Gambar dan kontrol", "Keyboard, mouse, dan controller di laptop ini langsung mengendalikan game di host.");
        Ui.Lbl(p, "Berlaku untuk", 28, 96, 300, 20); cProfile = Ui.Combo(p, 28, 118, 480, new[] { "Semua game (bawaan)" }, 0);
        bDelProfile = Ui.Button(p, "Pakai bawaan", 520, 115, 152, DeleteProfile); cProfile.SelectedIndexChanged += (s, e) => SelectProfile();
        cRes = Opt(p, 0, 0, "Resolusi", new[] { "720p", "1080p", "1440p", "4K" }, v => cur.Res = v); cFps = Opt(p, 1, 0, "Frame per detik", Moonlight.Fps, v => cur.Fps = v);
        cCodec = Opt(p, 0, 1, "Codec video", new[] { "Otomatis", "H.264", "HEVC", "AV1" }, v => cur.Codec = v); cMode = Opt(p, 1, 1, "Tampilan", new[] { "Layar penuh", "Tanpa bingkai", "Jendela" }, v => cur.Mode = v);
        lBit = Ui.Lbl(p, "", 28, 296, 640, 22); tbBit = Ui.At(new TrackBar { Minimum = 3, Maximum = 80, TickFrequency = 10, BackColor = Ui.Bg }, 22, 318, 650, 45); p.Controls.Add(tbBit);
        tbBit.ValueChanged += (s, e) => { lBit.Text = "Bitrate: " + tbBit.Value + " Mbps. Turunkan kalau gambar patah-patah, naikkan kalau buram."; if (!loading) { Touch(); cur.Mbps = tbBit.Value; prefs.Save(); } };
        chDesk = Ui.Check(p, "Mode mouse desktop (untuk game strategi atau mengatur Windows; matikan untuk game FPS)", 28, 364, 644, false);
        chDesk.CheckedChanged += (s, e) => { if (!loading) { Touch(); cur.Desktop = chDesk.Checked; prefs.Save(); } };
        chPace = Ui.Check(p, "Frame pacing (gerakan lebih halus, tetapi menambah jeda; matikan untuk latensi terendah)", 28, 390, 644, false);
        chPace.CheckedChanged += (s, e) => { if (!loading) { Touch(); cur.Pacing = chPace.Checked; prefs.Save(); } };
        chHw = Ui.Check(p, "Paksa decoder perangkat keras (lebih cepat; matikan kalau layar hitam)", 28, 416, 644, true);
        chHw.CheckedChanged += (s, e) => { if (!loading) { Touch(); cur.Hw = chHw.Checked; prefs.Save(); } };
        Chk(p, 442, "Kirim Alt+Tab dan tombol Windows ke host saat layar penuh (semua game)", prefs.Keys, v => prefs.Keys = v); Chk(p, 468, "Tampilkan statistik lag saat bermain (semua game)", prefs.Overlay, v => prefs.Overlay = v);
        Ui.Button(p, "Terapkan profil Kompetitif", 28, 504, 240, () =>
        {
            Touch(); cur.Competitive(); prefs.Save(); LoadQ();
            MessageBox.Show(this, "Profil Kompetitif diterapkan" + (curGame == null ? " untuk semua game" : " untuk " + curGame) + ":\n120 FPS, H.264, layar penuh, tanpa frame pacing, decoder perangkat keras, bitrate minimal 20 Mbps.\n\nKalau layar laptop hanya 60 Hz atau host tidak kuat 120 FPS, turunkan Frame per detik.", AppInfo.Title);
        }, true);
        Ui.Lbl(p, "Pintasan Ctrl+Alt+Shift: Q keluar, Z lepas mouse,\nX layar penuh, S statistik.", 280, 506, 392, 40, 9, false, Ui.Muted);
        cur = prefs; LoadQ();
    }
    ComboBox Opt(Panel p, int col, int row, string t, string[] items, Action<int> set)
    {
        int x = 28 + col * 330, y = 160 + row * 66; Ui.Lbl(p, t, x, y, 300, 20); var c = Ui.Combo(p, x, y + 22, 314, items, 0);
        c.SelectedIndexChanged += (s, e) => { if (!loading) { Touch(); set(c.SelectedIndex); prefs.Save(); } }; return c;
    }
    void RefreshProfiles()
    {
        var names = prefs.Games.Concat(prefs.PerGame.Keys).Distinct().Where(x => x != "Desktop" || true).ToList();
        loading = true; var keep = curGame; cProfile.Items.Clear(); cProfile.Items.Add("Semua game (bawaan)");
        foreach (var n in names) cProfile.Items.Add(n + (prefs.PerGame.ContainsKey(n) ? "  (profil sendiri)" : ""));
        int i = keep == null ? 0 : names.IndexOf(keep) + 1; cProfile.SelectedIndex = Math.Max(0, i); loading = false; SelectProfile();
    }
    void SelectProfile()
    {
        if (loading) return; int i = cProfile.SelectedIndex; var names = prefs.Games.Concat(prefs.PerGame.Keys).Distinct().ToList();
        curGame = i <= 0 || i > names.Count ? null : names[i - 1];
        cur = curGame == null ? prefs : (prefs.PerGame.ContainsKey(curGame) ? prefs.PerGame[curGame] : prefs.Copy()); LoadQ();
    }
    // Profil game baru dibuat saat setelannya pertama kali diubah
    void Touch() { if (curGame != null && !prefs.PerGame.ContainsKey(curGame)) { prefs.PerGame[curGame] = cur; MarkProfile(); } }
    void MarkProfile() { int i = cProfile.SelectedIndex; if (i > 0) { loading = true; cProfile.Items[i] = curGame + (prefs.PerGame.ContainsKey(curGame) ? "  (profil sendiri)" : ""); loading = false; } bDelProfile.Visible = curGame != null && prefs.PerGame.ContainsKey(curGame); }
    void DeleteProfile() { if (curGame == null) return; prefs.PerGame.Remove(curGame); prefs.Save(); cur = prefs.Copy(); LoadQ(); }
    void LoadQ()
    {
        loading = true; cRes.SelectedIndex = Clamp(cur.Res, 3); cFps.SelectedIndex = Clamp(cur.Fps, 3); cCodec.SelectedIndex = Clamp(cur.Codec, 3); cMode.SelectedIndex = Clamp(cur.Mode, 2);
        tbBit.Value = Math.Max(3, Math.Min(80, cur.Mbps)); lBit.Text = "Bitrate: " + tbBit.Value + " Mbps. Turunkan kalau gambar patah-patah, naikkan kalau buram."; chDesk.Checked = cur.Desktop; chPace.Checked = cur.Pacing; chHw.Checked = cur.Hw; loading = false; MarkProfile();
    }
    static int Clamp(int v, int max) { return Math.Max(0, Math.Min(max, v)); }

    // Tes controller yang terhubung ke laptop ini
    ItemList pads; Label lPad; readonly Timer padTimer = new Timer { Interval = 80 };
    void PadPage()
    {
        var p = Page("Controller", "Tes controller", "Colokkan controller ke laptop ini, lalu tekan tombolnya. Yang tampil di sini akan diteruskan ke host saat bermain.");
        pads = Ui.List(p, 28, 100, 644, 250); pads.ItemHeight = Ui.S(56); pads.EmptyText = "Belum ada controller terdeteksi. Colokkan lewat USB atau sambungkan Bluetooth, lalu tunggu beberapa detik.";
        lPad = Ui.Lbl(p, "", 28, 360, 644, 40, 9.5f, false, Ui.Muted);
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 410, 644, 150); p.Controls.Add(c);
        Ui.Lbl(c, "Supaya controller bekerja di game host", 18, 12, 600, 24, 10.5f, true);
        Ui.Lbl(c, "1. PC host perlu driver ViGEmBus. Cek di aplikasi host, menu Diagnosis.\n2. Colokkan controller sebelum klik Main.\n3. Controller Xbox dan PlayStation paling cocok. Setir atau flight stick belum tentu dikenali.", 18, 42, 608, 100, 9.5f, false, Ui.Muted);
        padTimer.Tick += (s, e) => PadTick();
    }
    void PadTick()
    {
        var list = Pads.Scan(); var sig = string.Join("|", list.Select(x => x.Title + x.Sub));
        if ((string)pads.Tag != sig) { pads.Tag = sig; pads.Fill(list); }
        lPad.Text = list.Count == 0 ? "" : list.Count + " controller terdeteksi. Tombol yang ditekan muncul langsung di daftar.";
    }

#if STORE
    const string HostHint = "Pasang edisi lengkap di PC tempat game berjalan (gratis).";
#else
    const string HostHint = "Di PC host, buka Cloud Gaming lalu pilih Jadikan host.";
#endif
    Guide guide;
    void GuidePage()
    {
        var p = Page("Panduan", "Panduan penyiapan", "Ikuti langkah ini dari atas. Titik hijau berarti langkah itu sudah beres.");
        guide = new Guide(p);
        guide.Add("Pasang Moonlight dan Tailscale", "Klik Siapkan. Untuk jaringan rumah saja, Tailscale boleh dilewati.", () => Moonlight.Exe != null && (prefs.Home || Sys.TailscaleIp() != null), "Siapkan", () => Go(3));
        guide.Add("Siapkan PC host", HostHint, () => null,
#if STORE
            "Siapkan host", () => Go(7));
#else
            null, null);
#endif
        guide.Add("Isi alamat host dan hubungkan", "Alamatnya tampil di aplikasi host. Ketik PIN yang muncul ke host.", () => connected, "Buka Main", () => Go(0));
        guide.Add("Atur kualitas gambar", "Mulai dari 1080p, 60 FPS, 15 Mbps. Bisa dibuat per game.", () => null, "Buka", () => Go(1));
        guide.Add("Cek lag", "Hasil di bawah 40 ms terasa nyaman untuk hampir semua game.", () => null, "Cek", () => Go(2));
        guide.Add("Tes keyboard dan controller (opsional)", "Pastikan F1-F12 dan tombol controller terbaca sebelum bermain.", () => null, "Tes", () => Go(5));
        Ui.Button(p, "Periksa ulang", 28, 528, 150, () => guide.Refresh(this), true); Ui.Button(p, "Buat laporan masalah", 190, 528, 200, MakeReport);
    }
#if STORE
    // Peran host tidak ada di edisi Store. Installer edisi lengkap diunduh lewat browser dan dijalankan sendiri oleh pengguna.
    void HostPage()
    {
        var p = Page("PC host", "Siapkan PC host", "PC host adalah PC tempat game berjalan. Peran ini ada di edisi lengkap, yang dipasang dari GitHub.");
        string[][] t =
        {
            new[] { "1. Unduh installer di PC host", "Kalau PC host adalah komputer lain, salin tautannya lalu buka di sana." },
            new[] { "2. Jalankan CloudGaming-Setup.exe", "Butuh izin Administrator. Windows bisa meminta konfirmasi karena installernya belum dikenal luas." },
            new[] { "3. Pilih Jadikan host", "Buka Cloud Gaming di PC host, lalu ikuti panduannya untuk memasang Sunshine." },
            new[] { "4. Hubungkan dari sini", "Ketik alamat yang tampil di PC host, lalu klik Hubungkan." },
        };
        for (int i = 0; i < t.Length; i++)
        {
            var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98 + i * 82, 644, 74); p.Controls.Add(c);
            Ui.Lbl(c, t[i][0], 18, 12, 600, 24, 11, true); Ui.Lbl(c, t[i][1], 18, 40, 612, 22, 9.5f, false, Ui.Muted);
        }
        Ui.Button(p, "Unduh installer host", 28, 438, 200, () => Sys.Open(AppInfo.SetupUrl), true);
        Button copy = null; copy = Ui.Button(p, "Salin tautan", 240, 438, 150, () => { try { Clipboard.SetText(AppInfo.SetupUrl); copy.Text = "Tersalin"; } catch { Ui.Error(this, "Tautan gagal disalin. Alamatnya:\n" + AppInfo.SetupUrl); } });
        Ui.Button(p, "Buka Main", 402, 438, 130, () => Go(0));
        Ui.Lbl(p, "Host disarankan memakai Windows 11 dengan kartu grafis Nvidia, AMD, atau Intel. Edisi Store ini tidak perlu dihapus: keduanya bisa terpasang di komputer yang sama. Edisi lengkap diperbarui dari menu Pembaruan di dalamnya.", 28, 492, 640, 64, 9.5f, false, Ui.Muted);
    }
#endif
    void MakeReport()
    {
        var info = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("Moonlight", Moonlight.Exe ?? "belum terpasang"),
            new KeyValuePair<string, string>("Tailscale", Sys.Tailscale == null ? "belum terpasang" : (Sys.TailscaleIp() ?? "belum login")),
            new KeyValuePair<string, string>("Jaringan rumah saja", prefs.Home ? "ya" : "tidak"),
            new KeyValuePair<string, string>("Alamat host", prefs.Host),
            new KeyValuePair<string, string>("Terhubung ke host", connected ? "ya" : "belum"),
            new KeyValuePair<string, string>("Controller terdeteksi", string.Join("; ", Pads.Scan().Select(x => x.Title))),
        };
        Bg(() => Report.Make("Bermain (client)", info, new string[0]), f => { MessageBox.Show(this, "Laporan disimpan di Desktop:\n" + f + "\n\nIsinya info versi dan status, tanpa kata sandi.", AppInfo.Title); Report.Show(f); });
    }
    void Chk(Panel p, int y, string t, bool on, Action<bool> set, int x = 28) { var c = Ui.Check(p, t, x, y, 644 - x + 28, on); c.CheckedChanged += (s, e) => { set(c.Checked); prefs.Save(); }; }
    void Log(string t) { Post(() => log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + t + Environment.NewLine)); }
    void SaveHost() { prefs.Host = host.Text.Trim(); prefs.Save(); }
    protected override void OnPage(int i) { if (i == 3) Comp(null); padTimer.Enabled = i == 5; if (i == 5) PadTick(); if (i == 6) guide.Refresh(this); if (i == 1) RefreshProfiles(); }

    void Comp(Action<bool> done)
    {
        Bg(() => new[] { Moonlight.Exe, Sys.Tailscale, Sys.TailscaleIp() }, r =>
        {
            lMl.Text = r[0] != null ? "Terpasang" : "Belum terpasang"; dMl.Col = r[0] != null ? Ui.Good : Ui.Bad;
            lTs.Text = r[2] != null ? "Tersambung (" + r[2] + ")" : r[1] != null ? "Belum login atau terputus" : "Belum terpasang"; dTs.Col = r[2] != null ? Ui.Good : r[1] != null ? Ui.Warn : Ui.Bad;
            if (prefs.Home) { lTs.Text = "Tidak dipakai (jaringan rumah saja)"; dTs.Col = Ui.Muted; }
            if (done != null) done(r[0] != null && (r[2] != null || prefs.Home));
        });
    }
    void Setup()
    {
        bSetup.Enabled = false; bool home = prefs.Home;
        Bg(() =>
        {
#if STORE
            // Edisi Store tidak memasang program lain; pengguna mengunduh sendiri dari situs resminya
            if (Moonlight.Exe == null) { Sys.Open("https://moonlight-stream.org/"); throw new Exception("Moonlight belum terpasang. Situs resminya dibuka di browser: pasang versi Windows, lalu klik tombol ini lagi."); }
            Log("Moonlight sudah terpasang.");
            if (!home) { if (Sys.Tailscale == null) { Sys.Open("https://tailscale.com/download/windows"); throw new Exception("Tailscale belum terpasang. Situs resminya dibuka di browser. Kalau host berada di jaringan rumah yang sama, centang Jaringan rumah saja."); } Sys.TailscaleLogin(Log); }
            return 0;
#else
            Sys.Winget("MoonlightGameStreamingProject.Moonlight", "Moonlight", "https://github.com/moonlight-stream/moonlight-qt/releases/latest", () => Moonlight.Exe != null, Log); if (!home) { Sys.Winget("Tailscale.Tailscale", "Tailscale", "https://tailscale.com/download/windows", () => Sys.Tailscale != null, Log); Sys.TailscaleLogin(Log); } return 0;
#endif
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
        Bg(() => Moonlight.Apps(h), r =>
        {
            bLoad.Enabled = true; connected = true; prefs.Games = r; prefs.Save();
            games.Fill(r.Select(x => new Item { Title = x, Sub = prefs.PerGame.ContainsKey(x) ? "Profil kualitas sendiri" : null })); if (games.SelectedIndex < 0 && r.Count > 0) games.SelectedIndex = 0; State("Terhubung. " + r.Count + " pilihan tersedia.", Ui.Good);
        }, x => { bLoad.Enabled = true; connected = false; games.Fill(new Item[0]); State(x.Message + (Net.ParseMac(prefs.Mac) != null ? " Coba klik Nyalakan host." : ""), Ui.Bad); });
    }
    void Play(bool again)
    {
        if (!Ready()) return; if (games.Sel == null) { Ui.Error(this, "Pilih game dulu."); return; }
        var name = games.Sel.Title; var args = Moonlight.StreamArgs(prefs.Host, name, prefs.For(name), prefs); bPlay.Enabled = false;
        State((again ? "Menyambung ulang ke " : "Sedang memainkan ") + name + ". Keluar dengan Ctrl + Alt + Shift + Q.", Ui.Accent);
        bool fmap = prefs.FMap; var start = DateTime.Now;
        Bg(() => { using (var p = Process.Start(new ProcessStartInfo(Moonlight.Exe, args) { UseShellExecute = false })) using (fmap ? new FHook(p.Id) : null) { p.WaitForExit(); return p.ExitCode; } }, code =>
        {
            bPlay.Enabled = true; State("Sesi selesai. Game mungkin masih berjalan di host.", Ui.Muted);
            // Sesi yang berjalan cukup lama lalu berhenti dengan kode gagal biasanya terputus, bukan ditutup pengguna
            if (Reconnect(code, DateTime.Now - start) && Ui.Ask(this, "Sesi " + name + " tampaknya terputus (kode " + code + ").\n\nSambungkan lagi? Game di host biasanya masih berjalan.")) Play(true);
        }, x => { bPlay.Enabled = true; Ui.Error(this, x.Message); });
    }
    public static bool Reconnect(int code, TimeSpan ran) { return code != 0 && ran.TotalSeconds >= 20; }
    void Wake()
    {
        var mac = Net.ParseMac(prefs.Mac);
        if (mac == null)
            using (var f = new InputForm("Alamat MAC host", "Lihat di PC host: menu Diagnosis, baris Alamat MAC. Contoh: 1C-69-7A-12-34-56. Wake-on-LAN juga harus aktif di BIOS dan driver kartu jaringan host.", prefs.Mac))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return; mac = Net.ParseMac(f.Box.Text);
                if (mac == null) { Ui.Error(this, "Alamat MAC tidak valid. Isinya 12 angka/huruf heksadesimal."); return; }
                prefs.Mac = f.Box.Text.Trim().ToUpperInvariant(); prefs.Save();
            }
        try { Net.Wake(mac); State("Sinyal Wake-on-LAN terkirim. Tunggu sekitar 30-60 detik, lalu klik Muat daftar game.", Ui.Accent); }
        catch (Exception e) { Ui.Error(this, "Gagal mengirim sinyal: " + e.Message); }
        if (!prefs.Home && !(prefs.Host ?? "").StartsWith("192.168.") && !(prefs.Host ?? "").StartsWith("10.")) Ui.Error(this, "Catatan: Wake-on-LAN hanya sampai ke host kalau laptop ini berada di jaringan rumah yang sama. Dari luar rumah, sinyal ini tidak bisa menembus internet.");
    }
    void QuitGame()
    {
        if (!Ready() || !Ui.Ask(this, "Tutup game yang sedang berjalan di host? Progres yang belum disimpan bisa hilang.")) return; bQuit.Enabled = false; var h = prefs.Host;
        Bg(() => Sys.Run(Moonlight.Exe, "quit " + Sys.Q(h), 45000, l => { }), r => { bQuit.Enabled = true; State(r == 0 ? "Game di host ditutup." : "Tidak ada game yang bisa ditutup.", Ui.Muted); }, x => { bQuit.Enabled = true; State(x.Message, Ui.Bad); });
    }
    public static string Verdict(double a)
    {
        return a <= 30 ? "Sesuai target 20-30 ms." : a <= 60 ? "Di atas target 20-30 ms, tetapi masih nyaman untuk kebanyakan game." : "Jauh di atas target; terasa pada game cepat.";
    }
    public static string PathAdvice(bool relay, double avg, NetCheck n)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(relay ? "Jalur: lewat relay" + (n != null && n.Nearest != "" ? " " + n.Nearest : "") + ", belum langsung ke host." : "Jalur: langsung ke host (tanpa relay).");
        if (n != null) sb.Append("\nLaptop ini: " + n.NatText + (n.NearestMs != null ? ", " + n.NearestMs.Value.ToString("0") + " ms ke relay terdekat" : "") + ".");
        if (relay)
        {
            if (n != null && n.NearestMs != null && avg > n.NearestMs.Value) sb.Append(" Sisanya (sekitar " + (avg - n.NearestMs.Value).ToString("0") + " ms) dari relay ke host.");
            sb.Append("\nCara terbaik menurunkan lag: buat jalur langsung lewat router PC host (aplikasi host, menu Latensi).");
            if (n != null && n.HardNat) sb.Append(" NAT laptop ini juga ketat; coba jaringan lain atau aktifkan UPnP di routernya.");
        }
        else if (avg > 30) sb.Append("\nJalur sudah langsung, jadi sisa lag berasal dari jaringan internet kedua sisi. Kabel LAN dan fiber membantu; Wi-Fi atau jaringan seluler menambah lag.");
        return sb.ToString();
    }
    public static double? ParsePong(string l) { var m = Regex.Match(l, @" in (\d+(?:\.\d+)?)ms"); return m.Success ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : (double?)null; }
    void Ping()
    {
        SaveHost(); bool ts = !prefs.Home && Sys.Tailscale != null && prefs.Host.StartsWith("100.");
        if (!Sys.ValidHost(prefs.Host)) { Ui.Error(this, "Isi alamat host di menu Main dulu."); return; }
        bars.V.Clear(); bars.Invalidate(); bPing.Enabled = false; lLag.ForeColor = Ui.Muted; lLag.Text = "Mengukur..."; lPath.Text = ""; var h = prefs.Host; bool relay = false;
        Action<double> add = v => Post(() => { bars.V.Add(v); bars.Invalidate(); });
        // Lewat Tailscale pakai ping Tailscale (bisa menunjukkan relay); selain itu ping biasa
        Bg(() => ts ? Sys.Run(Sys.Tailscale, "ping --until-direct=false -c 15 " + Sys.Q(h), 120000, l => { var v = ParsePong(l); if (v != null) { relay = l.Contains("DERP"); add(v.Value); } }) : Net.Ping(h, 15, add).Count, r =>
        {
            bPing.Enabled = true; if (bars.V.Count == 0) { lLag.ForeColor = Ui.Bad; lLag.Text = (ts ? "Tidak ada balasan. Pastikan host menyala dan Tailscale aktif di kedua sisi." : "Tidak ada balasan. Pastikan host menyala dan berada di jaringan yang sama. Firewall Windows di host juga bisa menolak ping."); return; }
            double a = bars.V.Average(), lo = bars.V.Min(), jit = bars.V.Max() - lo; lLag.ForeColor = Grade(a);
            lLag.Text = "Rata-rata " + a.ToString("0") + " ms (terendah " + lo.ToString("0") + ", naik-turun " + jit.ToString("0") + " ms). " + Verdict(a);
            if (!ts) { lPath.Text = "Diukur dengan ping biasa di jaringan yang sama."; return; }
            lPath.Text = relay ? "Jalur: lewat relay Tailscale. Memeriksa jaringan laptop ini..." : "Jalur: langsung ke host (tanpa relay). Memeriksa jaringan laptop ini...";
            Bg(() => NetCheck.Run(), n => lPath.Text = PathAdvice(relay, a, n), x => lPath.Text = relay ? "Jalur: lewat relay. Buka menu Latensi di aplikasi host untuk membuat jalur langsung." : "Jalur: langsung ke host.");
        }, x => { bPing.Enabled = true; lLag.ForeColor = Ui.Bad; lLag.Text = x.Message; });
    }
    protected override bool CanLeave() { if (!bSetup.Enabled) Ui.Error(this, "Tunggu sampai penyiapan selesai."); return bSetup.Enabled; }
}
