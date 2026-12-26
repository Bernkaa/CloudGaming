// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;
using Dict = System.Collections.Generic.Dictionary<string, object>;

class AuthException : Exception { public AuthException() : base("Username atau password Sunshine salah.") { } }
class SetupException : Exception { public SetupException() : base("Sunshine belum punya akun.") { } }

// Klien API Sunshine. Hanya berbicara ke PC ini sendiri.
class Sunshine
{
#if TEST
    static readonly string Base = Environment.GetEnvironmentVariable("CG_SUN");
#else
    const string Base = "https://localhost:47990";
#endif
    public string User = "", Pass = "";
    static Sunshine()
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; ServicePointManager.Expect100Continue = false;
    }
    public object Call(string method, string path, object body = null)
    {
        var r = (HttpWebRequest)WebRequest.Create(Base + path);
        r.Method = method; r.AllowAutoRedirect = false; r.Timeout = r.ReadWriteTimeout = 30000; r.Proxy = null;
        // Sertifikat Sunshine dibuat sendiri oleh PC ini; alamatnya selalu localhost
        r.ServerCertificateValidationCallback = (s, c, ch, e) => true;
        if (User != "") r.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(User + ":" + Pass));
        if (method != "GET")
        {
            if (User != "" && path != "/api/password")
                try { var t = Call("GET", "/api/csrf-token") as Dict; if (t != null && t.ContainsKey("csrf_token")) r.Headers["X-CSRF-Token"] = (string)t["csrf_token"]; } catch (AuthException) { throw; } catch (SetupException) { throw; } catch { }
            r.ContentType = "application/json"; var b = Encoding.UTF8.GetBytes(body == null ? "{}" : Sys.Json.Serialize(body)); r.ContentLength = b.Length;
            using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
        }
        HttpWebResponse resp;
        try { resp = (HttpWebResponse)r.GetResponse(); }
        catch (WebException e) { if (e.Response == null) throw new Exception("Sunshine tidak menjawab. Pastikan layanannya berjalan (" + e.Status + ")."); resp = (HttpWebResponse)e.Response; }
        using (resp) using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
        {
            int code = (int)resp.StatusCode; string text = sr.ReadToEnd();
            if (code == 401) throw new AuthException(); if (code >= 300 && code < 400) throw new SetupException();
            object j = null; try { j = Sys.Json.DeserializeObject(text); } catch { }
            if (code >= 400) { var d = j as Dict; throw new Exception("Sunshine menolak: " + (d != null && d.ContainsKey("error") ? d["error"] : "kode " + code)); }
            return j;
        }
    }
    public static bool True(object j) { var d = j as Dict; return d != null && d.ContainsKey("status") && string.Equals(Convert.ToString(d["status"]), "true", StringComparison.OrdinalIgnoreCase); }
    public static List<Dict> Arr(object j, string key)
    { var d = j as Dict; if (d == null || !d.ContainsKey(key)) return null; var a = d[key] as IEnumerable; return a == null ? null : a.OfType<Dict>().ToList(); }
    public static string Str(Dict d, string k) { return d.ContainsKey(k) ? Convert.ToString(d[k]) : ""; }

    // Versi baru mengirim daftar permintaan; versi lama tidak (null) dan cukup PIN saja
    public List<Dict> Pending() { try { return Arr(Call("GET", "/api/pin"), "pairings"); } catch (AuthException) { throw; } catch (SetupException) { throw; } catch { return null; } }
    public bool Pin(string id, string pin, string name)
    { var b = new Dict { { "pin", pin }, { "name", name } }; if (id != null) b["pairing_id"] = id; return True(Call("POST", "/api/pin", b)); }
    public void AddApp(string name, string cmd, string dir, string image = null)
    {
        var b = new Dict { { "name", name }, { "cmd", cmd }, { "index", -1 }, { "output", "" }, { "exclude-global-prep-cmd", false }, { "elevated", false }, { "auto-detach", true }, { "wait-all", true }, { "exit-timeout", 5 }, { "prep-cmd", new object[0] }, { "detached", new object[0] }, { "image-path", "" } };
        if (dir != null) b["working-dir"] = dir; if (image != null) b["image-path"] = image; Call("POST", "/api/apps", b);
    }
    public void DeleteApp(string name, string cmd)
    {
        // Urutan bisa berubah, jadi cari ulang posisinya tepat sebelum menghapus
        var apps = Arr(Call("GET", "/api/apps"), "apps") ?? new List<Dict>(); int i = apps.FindIndex(a => Str(a, "name") == name && Str(a, "cmd") == cmd);
        if (i < 0) throw new Exception("Game itu sudah tidak ada di daftar."); Call("DELETE", "/api/apps/" + i);
    }
}

static class HostSetup
{
    public const string Svc = "SunshineService";
    public static string Dir()
    {
#if TEST
        if (Environment.GetEnvironmentVariable("CG_SUNDIR") != null) return Environment.GetEnvironmentVariable("CG_SUNDIR");
#endif
        using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + Svc))
        {
            var v = k == null ? null : k.GetValue("ImagePath") as string;
            if (v != null) { var d = Path.GetDirectoryName(Path.GetDirectoryName(v.Trim('"'))); if (d != null && File.Exists(Path.Combine(d, "sunshine.exe"))) return d; }
        }
        var p = Path.Combine(Sys.PF, "Sunshine"); return File.Exists(Path.Combine(p, "sunshine.exe")) ? p : null;
    }
    public static string State()
    { try { using (var s = new ServiceController(Svc)) return s.Status == ServiceControllerStatus.Running ? "on" : "off"; } catch { return "none"; } }
    public static void Toggle(bool on)
    {
        using (var s = new ServiceController(Svc))
        {
            if (on && s.Status != ServiceControllerStatus.Running) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30)); }
            if (!on && s.Status != ServiceControllerStatus.Stopped) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30)); }
        }
    }
    public static string Conf { get { var d = Dir(); return d == null ? null : Path.Combine(d, "config", "sunshine.conf"); } }
    public static string LogFile { get { var d = Dir(); return d == null ? null : Path.Combine(d, "config", "sunshine.log"); } }
    public static bool Vigem()
    {
#if TEST
        if (Environment.GetEnvironmentVariable("CG_VIGEM") != null) return Environment.GetEnvironmentVariable("CG_VIGEM") == "1";
#endif
        try { return ServiceController.GetDevices().Any(d => d.ServiceName.Equals("ViGEmBus", StringComparison.OrdinalIgnoreCase) && d.Status == ServiceControllerStatus.Running); } catch { return false; }
    }
    public static string GetOutput() { try { var m = Regex.Match(File.ReadAllText(Conf), @"(?m)^\s*output_name\s*=\s*(\S+)\s*$"); return m.Success ? m.Groups[1].Value : null; } catch { return null; } }
    // Pilih monitor: null berarti biarkan Sunshine memakai monitor utama
    public static string SetOutputText(string t, string id)
    {
        t = Regex.Replace(t, @"(?m)^\s*output_name\s*=.*(\r?\n|$)", "");
        if (id == null) return t;
        return t + (t != "" && !t.EndsWith("\n") ? "\r\n" : "") + "output_name = " + id + "\r\n";
    }
    public static void SetOutput(string id)
    {
        if (id != null && !Regex.IsMatch(id, @"^\{[0-9a-fA-F\-]{36}\}$")) throw new Exception("ID monitor tidak dikenal.");
        var conf = Conf; var old = File.Exists(conf) ? File.ReadAllText(conf) : ""; File.WriteAllText(conf, SetOutputText(old, id), new UTF8Encoding(false));
        Toggle(false); Toggle(true);
    }
    public static bool LowLatencyOn() { try { var t = File.ReadAllText(Conf); return global::Conf.LowLatency.All(k => Regex.IsMatch(t, @"(?m)^\s*" + k.Key + @"\s*=\s*" + Regex.Escape(k.Value) + @"\s*$")); } catch { return false; } }
    public static void SetLowLatency(bool on)
    {
        var kv = global::Conf.LowLatency.ToDictionary(k => k.Key, k => on ? k.Value : null);
        var f = Conf; var old = File.Exists(f) ? File.ReadAllText(f) : ""; File.WriteAllText(f, global::Conf.Set(old, kv), new UTF8Encoding(false));
        Toggle(false); Toggle(true);
    }
    public static string MergeConf(string t)
    {
        var add = "";
        if (!Regex.IsMatch(t, @"(?m)^\s*origin_web_ui_allowed\s*=")) add += "origin_web_ui_allowed = pc\r\n";
        if (!Regex.IsMatch(t, @"(?m)^\s*upnp\s*=")) add += "upnp = disabled\r\n";
        return add == "" ? t : t + (t != "" && !t.EndsWith("\n") ? "\r\n" : "") + add;
    }
    static void Tool(string exe, string args, bool must = true)
    { var o = new StringBuilder(); int c = Sys.Run(Path.Combine(Environment.SystemDirectory, exe), args, 30000, l => o.AppendLine(l)); if (must && c != 0) throw new Exception(exe + " gagal: " + o.ToString().Trim()); }

    public static void All(Action<string> log, bool home)
    {
        Sys.Winget("LizardByte.Sunshine", "Sunshine", "https://github.com/LizardByte/Sunshine/releases/latest", () => Dir() != null, log);
        if (!home) { Sys.Winget("Tailscale.Tailscale", "Tailscale", "https://tailscale.com/download/windows", () => Sys.Tailscale != null, log); Sys.TailscaleLogin(log); }
        else log("Mode jaringan rumah: Tailscale dilewati.");

        log("Membatasi akses ke jaringan rumah" + (home ? "." : " dan Tailscale."));
        var dir = Dir(); var conf = Path.Combine(dir, "config", "sunshine.conf"); var old = File.Exists(conf) ? File.ReadAllText(conf) : "";
        var now = MergeConf(old);
        if (now != old) { Directory.CreateDirectory(Path.GetDirectoryName(conf)); if (old != "" && !File.Exists(conf + ".bak-cloudgaming")) File.Copy(conf, conf + ".bak-cloudgaming"); File.WriteAllText(conf, now, new UTF8Encoding(false)); }
        // Ganti semua aturan masuk milik sunshine.exe dengan aturan yang lebih sempit
        var exe = Path.Combine(dir, "sunshine.exe");
        Tool("netsh.exe", "advfirewall firewall delete rule name=all dir=in program=\"" + exe + "\"", false);
        foreach (var pr in new[] { "tcp", "udp" })
            Tool("netsh.exe", "advfirewall firewall add rule name=\"Sunshine\" dir=in action=allow protocol=" + pr + " program=\"" + exe + "\" remoteip=LocalSubnet,100.64.0.0/10,fd7a:115c:a1e0::/48 enable=yes");

        log("Menyalakan Sunshine.");
        Tool("sc.exe", "config " + Svc + " start= auto"); Toggle(false); Toggle(true);
        if (!Vigem()) log("Catatan: driver controller ViGEmBus belum terpasang. Keyboard dan mouse tetap bisa; untuk controller, lihat menu Diagnosis.");
        log("Selesai. Lanjut ke menu Pairing untuk menghubungkan client.");
    }

    public static List<Item> SteamGames()
    {
        var res = new List<Item>(); string steam;
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) steam = k == null ? null : k.GetValue("SteamPath") as string;
        if (steam == null) return res;
        var libs = new List<string> { steam }; var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf)) libs.AddRange(Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value.Replace("\\\\", "\\")));
        foreach (var l in libs)
        {
            var d = Path.Combine(l, "steamapps"); if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.GetFiles(d, "appmanifest_*.acf")) { var i = ParseAcf(File.ReadAllText(f)); if (i != null && !res.Any(x => (string)x.Tag == (string)i.Tag)) res.Add(i); }
        }
        return res.OrderBy(x => x.Title).ToList();
    }
    public static Item ParseAcf(string t)
    {
        var id = Regex.Match(t, "\"appid\"\\s+\"(\\d+)\""); var n = Regex.Match(t, "\"name\"\\s+\"([^\"]+)\"");
        if (!id.Success || !n.Success || n.Groups[1].Value.StartsWith("Steamworks Common")) return null;
        return new Item { Title = n.Groups[1].Value, Sub = "Steam", Tag = "steam://rungameid/" + id.Groups[1].Value };
    }
}

class LoginForm : Form
{
    public TextBox U, P, P2; public CheckBox Keep;
    public LoginForm(bool create)
    {
        Text = "Cloud Gaming Host"; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
        int y = create ? 300 : 228; ClientSize = new Size(Ui.S(420), Ui.S(y + 62));
        Ui.Lbl(this, create ? "Buat akun Sunshine" : "Masuk ke Sunshine", 24, 18, 370, 28, 13, true);
        Ui.Lbl(this, create ? "Akun ini melindungi PC Anda. Simpan baik-baik." : "Pakai akun yang Anda buat untuk Sunshine di PC ini.", 24, 48, 375, 22, 9, false, Ui.Muted);
        Ui.Lbl(this, "Username", 24, 78, 200, 20); U = Ui.Box(this, 24, 98, 372);
        Ui.Lbl(this, create ? "Password (minimal 10 karakter)" : "Password", 24, 136, 300, 20); P = Ui.Box(this, 24, 156, 372, true);
        if (create) { Ui.Lbl(this, "Ulangi password", 24, 194, 200, 20); P2 = Ui.Box(this, 24, 214, 372, true); }
        Keep = Ui.Check(this, "Ingat di akun Windows ini", 24, y - 38, 300, false);
        var ok = Ui.Button(this, create ? "Buat akun" : "Masuk", 256, y, 140, () =>
        {
            if (U.Text.Trim() == "" || U.Text.Contains(":") || P.Text == "") { Ui.Error(this, "Isi username (tanpa titik dua) dan password."); return; }
            if (create && P.Text.Length < 10) { Ui.Error(this, "Password minimal 10 karakter."); return; }
            if (create && P.Text != P2.Text) { Ui.Error(this, "Kedua password tidak sama."); return; }
            DialogResult = DialogResult.OK;
        }, true);
        AcceptButton = ok; Ui.Button(this, "Batal", 140, y, 106, () => DialogResult = DialogResult.Cancel);
    }
}

class PickForm : Form
{
    public CheckedListBox L;
    public PickForm(List<Item> games)
    {
        Text = "Game Steam di PC ini"; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(Ui.S(440), Ui.S(460));
        Ui.Lbl(this, "Pilih game yang ingin dimainkan dari jauh", 20, 16, 400, 24, 11, true);
        L = Ui.At(new CheckedListBox { BackColor = Ui.Panel, ForeColor = Ui.Text, BorderStyle = BorderStyle.None, CheckOnClick = true, Font = Ui.F(10.5f), IntegralHeight = false }, 20, 48, 400, 344);
        foreach (var g in games) L.Items.Add(g.Title); Controls.Add(L);
        Ui.Button(this, "Tambahkan", 280, 406, 140, () => DialogResult = DialogResult.OK, true); Ui.Button(this, "Batal", 164, 406, 106, () => DialogResult = DialogResult.Cancel);
    }
}

class HostForm : Shell
{
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
    readonly Sunshine api = new Sunshine(); bool asking, busy;
    Dot dSun, dTs, dPad; Label lSun, lTs, lIp, lGpu, lPad;
    class HostPrefs { public bool Home, Tray, Guided; }
    HostPrefs hp; readonly string hpFile = Path.Combine(Sys.DataDir, "host.json"); readonly bool startHidden;
    void SaveHp() { try { File.WriteAllText(hpFile, Sys.Json.Serialize(hp)); } catch { } } TextBox log, pin, cname; Btn bSetup, bToggle, bPin; ItemList pend, paired, apps;
    readonly string credFile = Path.Combine(Sys.DataDir, "host.dat"); readonly Timer tick = new Timer { Interval = 3000 };

    public HostForm(bool tray = false) : base("Cloud Gaming Host", "Host: tempat game")
    {
        LoadCred(); startHidden = tray;
        try { hp = Sys.Json.Deserialize<HostPrefs>(File.ReadAllText(hpFile)) ?? new HostPrefs(); } catch { hp = new HostPrefs(); }
        var p = Page("Status", "Status PC ini", "Host tetap aktif walaupun jendela ini ditutup, selama PC menyala.");
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 196); p.Controls.Add(c);
        dSun = Row(c, 14, "Sunshine", out lSun); dTs = Row(c, 46, "Tailscale", out lTs); dPad = Row(c, 78, "Controller", out lPad);
        Ui.Lbl(c, "Alamat host", 42, 118, 120, 24, 10, false, Ui.Muted); lIp = Ui.Lbl(c, "belum ada", 170, 114, 300, 30, 14, true);
        Ui.Button(c, "Salin alamat", 504, 112, 124, () => { if (Regex.IsMatch(lIp.Text, @"^\d")) Clipboard.SetText(lIp.Text); });
        Ui.Lbl(c, "Kartu grafis", 42, 160, 120, 24, 10, false, Ui.Muted); lGpu = Ui.Lbl(c, "memeriksa", 170, 160, 460, 24, 10);
        bSetup = Ui.Button(p, "Siapkan PC ini sebagai host", 28, 306, 250, Setup, true);
        bToggle = Ui.Button(p, "Hentikan host", 290, 306, 150, Toggle); bToggle.Enabled = false;
        var awake = Ui.Check(p, "Cegah PC tidur selama aplikasi ini terbuka", 28, 350, 640, false);
        awake.CheckedChanged += (s, e) => { try { SetThreadExecutionState(awake.Checked ? 0x80000001u : 0x80000000u); } catch { } };
        var home = Ui.Check(p, "Jaringan rumah saja (tanpa Tailscale)", 28, 376, 640, hp.Home);
        home.CheckedChanged += (s, e) => { hp.Home = home.Checked; SaveHp(); Refresh0(); };
        var trayChk = Ui.Check(p, "Mulai bersama Windows dan tetap berjalan di tray saat jendela ditutup", 28, 402, 640, hp.Tray);
        trayChk.CheckedChanged += (s, e) => { bool on = trayChk.Checked; Bg(() => { Autostart.Set(on); return 0; }, x => { hp.Tray = on; SaveHp(); }, x => { Ui.Error(this, x.Message); trayChk.Checked = false; }); };
        log = Ui.At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Ui.Panel, ForeColor = Ui.Muted, Font = Ui.F(9.5f), ScrollBars = ScrollBars.Vertical }, 28, 436, 644, 138); p.Controls.Add(log);
        log.Text = "Klik \"Siapkan PC ini sebagai host\" untuk memasang dan mengatur semuanya.";

        p = Page("Pairing", "Hubungkan client", "Di laptop bermain, masukkan alamat host lalu klik Hubungkan. Ketik PIN yang muncul di sana ke sini.");
        Ui.Lbl(p, "Permintaan masuk", 28, 100, 640, 22, 10, true);
        pend = Ui.List(p, 28, 124, 644, 100); pend.EmptyText = "Belum ada permintaan. Daftar ini diperbarui otomatis.";
        Ui.Lbl(p, "PIN", 28, 240, 100, 20); pin = Ui.Box(p, 28, 260, 110); pin.MaxLength = 4; pin.Font = Ui.F(14, FontStyle.Bold);
        Ui.Lbl(p, "Nama perangkat", 152, 240, 200, 20); cname = Ui.Box(p, 152, 260, 290); cname.Font = Ui.F(14); cname.Text = "Laptop client"; cname.MaxLength = 60;
        bPin = Ui.Button(p, "Izinkan perangkat", 456, 260, 216, ApprovePin, true);
        Ui.Lbl(p, "Izinkan hanya perangkat milik Anda. Perangkat yang diizinkan bisa mengendalikan PC ini sepenuhnya.", 28, 306, 644, 22, 9, false, Ui.Warn);
        Ui.Lbl(p, "Perangkat yang diizinkan", 28, 340, 400, 22, 10, true);
        paired = Ui.List(p, 28, 364, 644, 168); paired.EmptyText = "Belum ada perangkat.";
        Ui.Button(p, "Cabut akses", 532, 546, 140, Unpair);

        p = Page("Daftar game", "Daftar game", "Game di sini akan muncul di laptop yang dipakai bermain.");
        apps = Ui.List(p, 28, 98, 644, 430); apps.EmptyText = "Daftar belum dimuat.";
        Ui.Button(p, "Tambah dari Steam", 28, 546, 170, AddSteam, true); Ui.Button(p, "Tambah file .exe", 210, 546, 150, AddExe); Ui.Button(p, "Hapus dari daftar", 522, 546, 150, DelApp);

        DiagPage();
        NetPage();
        HistoryPage();
        GuidePage();
        AddUpdatePage();
        TraySetup();
        tick.Tick += (s, e) => { Refresh0(); if (Current == 1) LoadPair(false); Watch(); };
        Shown += (s, e) =>
        {
            Refresh0(); tick.Start(); Bg(Gpu, t => lGpu.Text = t, x => lGpu.Text = "tidak terbaca"); Watch();
            if (startHidden) BeginInvoke(new Action(Hide));
            else if (!hp.Guided) { hp.Guided = true; SaveHp(); Go(6); }
        };
    }
    Dot Row(Panel c, int y, string name, out Label val)
    { var d = Ui.At(new Dot(), 18, y + 6, 12, 12); c.Controls.Add(d); Ui.Lbl(c, name, 42, y, 120, 24, 10, false, Ui.Muted); val = Ui.Lbl(c, "memeriksa", 170, y, 460, 24, 10, true); return d; }
    static string Gpu()
    { using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController")) return string.Join(", ", s.Get().Cast<ManagementObject>().Select(o => Convert.ToString(o["Name"]))); }
    void Log(string t) { Post(() => log.AppendText(Environment.NewLine + DateTime.Now.ToString("HH:mm:ss") + "  " + t)); }

    bool refreshing;
    void Refresh0()
    {
        if (refreshing) return; refreshing = true;
        bool home = hp.Home;
        Bg(() => new[] { HostSetup.State(), Sys.Tailscale == null ? "none" : "ok", home ? null : Sys.TailscaleIp(), HostSetup.Vigem() ? "1" : "0", Net.LocalIp() }, r =>
        {
            refreshing = false;
            lSun.Text = r[0] == "on" ? "Berjalan, siap menerima client" : r[0] == "off" ? "Berhenti" : "Belum terpasang"; dSun.Col = r[0] == "on" ? Ui.Good : r[0] == "off" ? Ui.Warn : Ui.Bad;
            lTs.Text = r[2] != null ? "Tersambung" : r[1] == "ok" ? "Belum login atau terputus" : "Belum terpasang"; dTs.Col = r[2] != null ? Ui.Good : r[1] == "ok" ? Ui.Warn : Ui.Bad;
            if (home) { lTs.Text = "Tidak dipakai (jaringan rumah saja)"; dTs.Col = Ui.Muted; }
            lPad.Text = r[3] == "1" ? "Driver ViGEmBus aktif" : "Driver ViGEmBus belum terpasang"; dPad.Col = r[3] == "1" ? Ui.Good : Ui.Warn;
            lIp.Text = (home ? r[4] : r[2]) ?? "belum ada"; bToggle.Enabled = !busy && r[0] != "none"; bToggle.Text = r[0] == "on" ? "Hentikan host" : "Nyalakan host";
        }, x => refreshing = false);
    }
    void Setup()
    {
        busy = true; bSetup.Enabled = bToggle.Enabled = false; log.Text = "Memulai penyiapan.";
        bool home = hp.Home;
        Bg(() => { HostSetup.All(Log, home); return 0; }, r => { busy = false; bSetup.Enabled = true; Refresh0(); }, x => { busy = false; bSetup.Enabled = true; Log("GAGAL: " + x.Message); });
    }
    void Toggle()
    {
        bool on = bToggle.Text.StartsWith("Nyala"); if (!on && !Ui.Ask(this, "Hentikan host? Sesi bermain yang sedang berjalan akan terputus.")) return;
        bToggle.Enabled = false; Bg(() => { HostSetup.Toggle(on); return 0; }, r => Refresh0());
    }
    protected override void OnPage(int i) { if (i == 1) LoadPair(true); if (i == 2) LoadApps(); if (i == 3) LoadDiag(); if (i == 4) LoadLow(); if (i == 5) LoadHistory(); if (i == 6) guide.Refresh(this); }
    void LoadLow() { Bg(() => HostSetup.LowLatencyOn(), on => { lowLoading = true; chLow.Checked = on; lowLoading = false; }); }

    // Panggilan API; kalau perlu login, minta akun dulu lalu ulangi
    void Api<T>(Func<T> f, Action<T> done, bool ask = true, Action always = null)
    {
        Bg(f, r => { if (always != null) always(); done(r); }, x =>
        {
            if (always != null) always();
            if ((x is AuthException || x is SetupException)) { if (ask && !asking && Login(x is SetupException)) Api(f, done); }
            else if (ask) Ui.Error(this, x.Message);
        });
    }
    bool Login(bool create)
    {
        asking = true;
        try
        {
            using (var f = new LoginForm(create))
            {
                while (f.ShowDialog(this) == DialogResult.OK)
                {
                    var u = f.U.Text.Trim(); var pw = f.P.Text;
                    try
                    {
                        if (create) { api.User = api.Pass = ""; if (!Sunshine.True(api.Call("POST", "/api/password", new Dict { { "currentUsername", "" }, { "currentPassword", "" }, { "newUsername", u }, { "newPassword", pw }, { "confirmNewPassword", pw } }))) throw new Exception("Akun gagal dibuat."); }
                        api.User = u; api.Pass = pw; api.Call("GET", "/api/apps");
                        if (f.Keep.Checked) SaveCred(); else File.Delete(credFile); return true;
                    }
                    catch (Exception e) { api.User = api.Pass = ""; Ui.Error(f, e.Message); }
                }
                return false;
            }
        }
        finally { asking = false; }
    }
    void SaveCred() { File.WriteAllBytes(credFile, System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(api.User + "\n" + api.Pass), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); }
    void LoadCred()
    { try { var s = Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(credFile), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)).Split(new[] { '\n' }, 2); api.User = s[0]; api.Pass = s[1]; } catch { } }

    bool legacy, loadingPair;
    void LoadPair(bool ask)
    {
        if (loadingPair || (!ask && api.User == "")) return; loadingPair = true;
        Api(() => Tuple.Create(api.Pending(), Sunshine.Arr(api.Call("GET", "/api/clients/list"), "named_certs") ?? new List<Dict>()), r =>
        {
            legacy = r.Item1 == null; pend.EmptyText = legacy ? "Versi Sunshine ini tidak menampilkan daftar. Langsung ketik PIN dari client." : "Belum ada permintaan. Daftar ini diperbarui otomatis.";
            pend.Fill((r.Item1 ?? new List<Dict>()).Select(d => new Item { Title = Sunshine.Str(d, "name") == "" ? "Perangkat baru" : Sunshine.Str(d, "name"), Sub = Sunshine.Str(d, "address"), Tag = Sunshine.Str(d, "id") }));
            if (pend.Items.Count == 1) pend.SelectedIndex = 0;
            paired.Fill(r.Item2.Select(d => new Item { Title = Sunshine.Str(d, "name"), Sub = "Diizinkan", Tag = Sunshine.Str(d, "uuid") }));
        }, ask, () => loadingPair = false);
    }
    void ApprovePin()
    {
        var n = cname.Text.Trim(); var code = pin.Text.Trim();
        if (!Regex.IsMatch(code, "^[0-9]{4}$")) { Ui.Error(this, "PIN harus 4 angka, sesuai yang tampil di aplikasi Client."); return; }
        if (n == "") { Ui.Error(this, "Isi nama perangkat."); return; }
        if (!legacy && pend.Sel == null) { Ui.Error(this, "Pilih dulu permintaan yang masuk."); return; }
        var id = legacy ? null : (string)pend.Sel.Tag; bPin.Enabled = false;
        Api(() => api.Pin(id, code, n), ok => { if (ok) { pin.Text = ""; LoadPair(true); MessageBox.Show(this, n + " sudah terhubung.", "Cloud Gaming"); } else Ui.Error(this, "Pairing gagal. Periksa PIN, lalu klik Hubungkan lagi di Client."); }, true, () => bPin.Enabled = true);
    }
    void Unpair()
    {
        var s = paired.Sel; if (s == null) { Ui.Error(this, "Pilih perangkat dulu."); return; }
        if (Ui.Ask(this, "Cabut akses \"" + s.Title + "\"? Perangkat itu harus pairing ulang untuk bisa masuk lagi.")) Api(() => Sunshine.True(api.Call("POST", "/api/clients/unpair", new Dict { { "uuid", s.Tag } })), ok => { if (!ok) Ui.Error(this, "Akses gagal dicabut."); LoadPair(true); });
    }
    void LoadApps()
    { Api(() => Sunshine.Arr(api.Call("GET", "/api/apps"), "apps") ?? new List<Dict>(), r => { apps.EmptyText = "Belum ada game."; apps.Fill(r.Select(d => new Item { Title = Sunshine.Str(d, "name"), Sub = Sunshine.Str(d, "cmd") == "" ? "Layar desktop" : Sunshine.Str(d, "cmd"), Tag = Sunshine.Str(d, "cmd") })); }); }
    void AddSteam()
    {
        var have = apps.Items.Cast<Item>().Select(i => (string)i.Tag).ToList(); var g = HostSetup.SteamGames().Where(x => !have.Contains((string)x.Tag)).ToList();
        if (g.Count == 0) { Ui.Error(this, "Tidak ada game Steam baru yang ditemukan di PC ini."); return; }
        using (var f = new PickForm(g)) if (f.ShowDialog(this) == DialogResult.OK)
            {
                var pick = f.L.CheckedIndices.Cast<int>().Select(i => g[i]).ToList(); var dir = HostSetup.Dir();
                Api(() => { foreach (var x in pick) api.AddApp(x.Title, (string)x.Tag, null, Covers.Steam(((string)x.Tag).Split('/').Last(), dir)); return 0; }, r => LoadApps());
            }
    }
    void AddExe()
    {
        using (var d = new OpenFileDialog { Filter = "Program (*.exe)|*.exe", Title = "Pilih file game" }) if (d.ShowDialog(this) == DialogResult.OK)
            { var f = d.FileName; Api(() => { api.AddApp(Path.GetFileNameWithoutExtension(f), "\"" + f + "\"", Path.GetDirectoryName(f)); return 0; }, r => LoadApps()); }
    }
    void DelApp()
    {
        var s = apps.Sel; if (s == null) { Ui.Error(this, "Pilih game dulu."); return; }
        if (Ui.Ask(this, "Hapus \"" + s.Title + "\" dari daftar? File game tidak ikut terhapus.")) Api(() => { api.DeleteApp(s.Title, (string)s.Tag); return 0; }, r => LoadApps());
    }
    // ---------- Diagnosis: masalah dari log, driver controller, monitor, MAC ----------
    Panel findBox; ComboBox cMon; Label lMac, lDrv; Btn bDrv; List<Display> mons = new List<Display>();
    void DiagPage()
    {
        var p = Page("Diagnosis", "Diagnosis", "Dibaca dari log Sunshine sejak terakhir menyala. Diperbarui setiap kali halaman ini dibuka.");
        Ui.Lbl(p, "Yang perlu diperhatikan", 28, 96, 400, 22, 10, true);
        findBox = Ui.At(new Panel { BackColor = Ui.Panel, AutoScroll = true }, 28, 120, 644, 150); p.Controls.Add(findBox);
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 282, 644, 56); p.Controls.Add(c);
        Ui.Lbl(c, "Driver controller", 18, 16, 150, 24, 10, false, Ui.Muted); lDrv = Ui.Lbl(c, "memeriksa", 170, 16, 300, 24, 10, true);
        bDrv = Ui.Button(c, "Unduh ViGEmBus", 484, 10, 144, () => Sys.Open("https://github.com/nefarius/ViGEmBus/releases/latest"));
        c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 350, 644, 96); p.Controls.Add(c);
        Ui.Lbl(c, "Monitor yang di-stream", 18, 12, 300, 22, 10, true);
        cMon = Ui.Combo(c, 18, 44, 440, new[] { "Otomatis (monitor utama)" }, 0); Ui.Button(c, "Terapkan", 470, 42, 158, ApplyMonitor, true);
        c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 458, 644, 56); p.Controls.Add(c);
        Ui.Lbl(c, "Alamat MAC", 18, 16, 150, 24, 10, false, Ui.Muted); lMac = Ui.Lbl(c, Net.Mac() ?? "tidak terbaca", 170, 14, 300, 28, 12, true);
        Ui.Button(c, "Salin", 484, 10, 144, () => { if (Net.Mac() != null) Clipboard.SetText(Net.Mac()); });
        Ui.Button(p, "Buat laporan masalah", 28, 548, 200, MakeReport);
        Ui.Button(p, "Latensi dan jaringan", 240, 548, 200, () => Go(netIndex), true);
    }
    void LoadDiag()
    {
        Bg(() => { var log = LogScan.Read(HostSetup.LogFile); bool v = HostSetup.Vigem(); return Tuple.Create(LogScan.Findings(log, v), LogScan.Displays(log), HostSetup.GetOutput(), v); }, r =>
        {
            findBox.Controls.Clear(); int y = 10;
            foreach (var f in r.Item1)
            {
                var d = Ui.At(new Dot { Col = f.Col }, 18, y + 6, 10, 10); findBox.Controls.Add(d);
                var l = Ui.Lbl(findBox, f.Text, 38, y, 590, 40, 9.5f); y += 46;
            }
            lDrv.Text = r.Item4 ? "ViGEmBus aktif" : "ViGEmBus belum terpasang"; lDrv.ForeColor = r.Item4 ? Ui.Good : Ui.Warn; bDrv.Visible = !r.Item4;
            mons = r.Item2; cMon.Items.Clear(); cMon.Items.Add("Otomatis (monitor utama)"); int sel = 0;
            for (int i = 0; i < mons.Count; i++)
            {
                var m = mons[i]; cMon.Items.Add((m.Friendly == "" ? m.Name : m.Friendly) + "  " + m.W + "x" + m.H + (m.Primary ? "  (utama)" : ""));
                if (string.Equals(m.Id, r.Item3, StringComparison.OrdinalIgnoreCase)) sel = i + 1;
            }
            if (r.Item3 != null && sel == 0) { cMon.Items.Add("Monitor tersimpan (sedang tidak tersambung)"); sel = cMon.Items.Count - 1; }
            cMon.SelectedIndex = sel; cMon.Tag = sel;
        });
    }
    void ApplyMonitor()
    {
        int i = cMon.SelectedIndex; if (i < 0 || i == (int)(cMon.Tag ?? 0)) return; if (i > mons.Count) return;
        string id = i == 0 ? null : mons[i - 1].Id;
        if (!Ui.Ask(this, "Sunshine akan dinyalakan ulang untuk memakai monitor ini. Sesi bermain yang sedang berjalan akan terputus. Lanjutkan?")) return;
        Bg(() => { HostSetup.SetOutput(id); return 0; }, x => { MessageBox.Show(this, "Monitor diterapkan. Sambungkan ulang dari laptop.", "Cloud Gaming"); LoadDiag(); });
    }
    void MakeReport()
    {
        var info = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("Sunshine", HostSetup.State() + " - " + (HostSetup.Dir() ?? "tidak ditemukan")),
            new KeyValuePair<string, string>("Tailscale", hp.Home ? "tidak dipakai" : (Sys.TailscaleIp() ?? "belum tersambung")),
            new KeyValuePair<string, string>("ViGEmBus", HostSetup.Vigem() ? "aktif" : "belum terpasang"),
            new KeyValuePair<string, string>("Kartu grafis", lGpu.Text),
            new KeyValuePair<string, string>("Monitor dipilih", HostSetup.GetOutput() ?? "otomatis"),
        };
        var dir = HostSetup.Dir(); var files = dir == null ? new string[0] : new[] { "sunshine.log", "sunshine.log.1", "sunshine.conf", "apps.json" }.Select(f => Path.Combine(dir, "config", f)).ToArray();
        Bg(() => Report.Make("Host", info, files), f => { MessageBox.Show(this, "Laporan disimpan di Desktop:\n" + f + "\n\nIsinya log dan pengaturan Sunshine, tanpa kata sandi, sertifikat, atau daftar perangkat. Periksa dulu sebelum dibagikan.", "Cloud Gaming"); Report.Show(f); });
    }

    // ---------- Latensi dan jaringan ----------
    int netIndex; CheckBox chLow; Label lNat, lNatTip; bool lowLoading;
    void NetPage()
    {
        netIndex = 4;
        var p = Page("Latensi", "Latensi dan jaringan", "Target realistis lewat internet: 20-30 ms. Dua hal di PC ini paling berpengaruh: encoder dan jalur jaringan.");
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 150); p.Controls.Add(c);
        Ui.Lbl(c, "Encoder latensi rendah", 18, 12, 600, 24, 10.5f, true);
        Ui.Lbl(c, "Mengatur Sunshine ke preset tercepat (Nvidia P1 satu tahap, AMD ultra low latency, Intel veryfast). Waktu encode turun beberapa milidetik; kualitas gambar sedikit turun pada bitrate yang sama.", 18, 40, 608, 60, 9.5f, false, Ui.Muted);
        chLow = Ui.Check(c, "Aktifkan encoder latensi rendah (Sunshine dinyalakan ulang)", 18, 108, 600, false);
        chLow.CheckedChanged += (s, e) =>
        {
            if (lowLoading) return; bool on = chLow.Checked;
            if (!Ui.Ask(this, "Sunshine akan dinyalakan ulang. Sesi bermain yang sedang berjalan akan terputus. Lanjutkan?")) { lowLoading = true; chLow.Checked = !on; lowLoading = false; return; }
            Bg(() => { HostSetup.SetLowLatency(on); return 0; }, x => { }, x => { Ui.Error(this, x.Message); lowLoading = true; chLow.Checked = !on; lowLoading = false; });
        };
        c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 260, 644, 270); p.Controls.Add(c);
        Ui.Lbl(c, "Jalur jaringan PC ini", 18, 12, 400, 24, 10.5f, true); Ui.Button(c, "Periksa", 508, 8, 120, LoadNet, true);
        lNat = Ui.Lbl(c, "Klik Periksa untuk menguji jaringan lewat Tailscale.", 18, 46, 608, 66, 10);
        lNatTip = Ui.Lbl(c, "", 18, 116, 608, 146, 9.5f, false, Ui.Muted);
    }
    void LoadNet()
    {
        if (hp.Home) { lNat.Text = "Mode jaringan rumah: Tailscale tidak dipakai, jadi tidak ada relay. Lag ditentukan Wi-Fi atau LAN rumah (biasanya 1-5 ms)."; lNatTip.Text = ""; return; }
        lNat.Text = "Memeriksa... (sekitar 10 detik)"; lNatTip.Text = ""; var ip = Net.LocalIp() ?? "IP lokal PC ini";
        Bg(() => NetCheck.Run(), n =>
        {
            if (n == null) { lNat.Text = "Tailscale belum terpasang atau belum tersambung."; return; }
            lNat.ForeColor = n.HardNat || !n.Udp ? Ui.Warn : Ui.Good;
            lNat.Text = "NAT: " + n.NatText + "   |   Pembuka port otomatis: " + (n.PortMap == "" ? "tidak ada" : n.PortMap) + "\nIP publik: " + n.PublicIp + "   |   Relay terdekat: " + n.Nearest + (n.NearestMs != null ? " (" + n.NearestMs.Value.ToString("0") + " ms)" : "");
            lNatTip.Text = HostTips(n, ip);
        }, x => { lNat.Text = "Gagal memeriksa: " + x.Message; });
    }
    public static string HostTips(NetCheck n, string ip)
    {
        if (!n.Udp) return "UDP diblokir di jaringan ini, jadi koneksi selalu lewat relay. Periksa firewall router atau minta provider membuka UDP.";
        if (!n.HardNat || n.PortMap != "") return "Jaringan PC ini mendukung koneksi langsung. Kalau laptop masih lewat relay, penghalangnya kemungkinan di jaringan laptop.";
        return "NAT di jaringan PC ini ketat, jadi laptop terpaksa lewat relay" + (n.Nearest == "" ? "" : " " + n.Nearest) + ". Cara membuat jalur langsung:\n"
            + "1. Aktifkan UPnP di router (biasanya 192.168.1.1, menu Advanced atau NAT), lalu klik Periksa lagi.\n"
            + "2. Atau buat port forwarding UDP 41641 ke " + ip + " (kunci IP itu lewat DHCP reservation).\n"
            + "3. Kalau WAN IP di halaman router berbeda dari " + n.PublicIp + ", provider memakai CGNAT: minta IP publik ke provider.";
    }

    // ---------- Riwayat sesi ----------
    ItemList hist;
    void HistoryPage()
    {
        var p = Page("Riwayat", "Riwayat sesi", "Siapa yang tersambung, kapan, dan berapa lama. Disimpan di PC ini, paling banyak 300 sesi terakhir.");
        hist = Ui.List(p, 28, 98, 644, 470); hist.EmptyText = "Belum ada sesi yang tercatat.";
    }
    List<Session> sessions = new List<Session>();
    void LoadHistory()
    {
        hist.Fill(sessions.Select(x => new Item
        {
            Title = x.Start.ToString("dd MMM yyyy  HH:mm", new System.Globalization.CultureInfo("id-ID")) + "   " + (x.App == "" ? "Sesi bermain" : x.App),
            Sub = History.Dur(x) + (x.From == "" ? "" : "   |   dari " + x.From)
        }));
    }

    // ---------- Pantau log: riwayat dan notifikasi ----------
    NotifyIcon trayIcon; DateTime lastSeen = DateTime.MinValue; HashSet<string> seenPair = new HashSet<string>(); bool watching, quitting; int watchN;
    void Watch()
    {
        if (watching) return; watching = true; bool checkPair = api.User != "" && (watchN++ % 2 == 0);
        Bg(() => Tuple.Create(History.Merge(LogScan.Sessions(LogScan.Read(HostSetup.LogFile))), checkPair ? api.Pending() : null), r =>
        {
            watching = false; bool first = lastSeen == DateTime.MinValue; sessions = r.Item1;
            var fresh = sessions.Where(x => x.Start > lastSeen).OrderBy(x => x.Start).ToList();
            if (sessions.Count > 0) lastSeen = sessions.Max(x => x.Start);
            if (!first) foreach (var x in fresh) Notify("Perangkat tersambung", (x.From == "" ? "Sebuah perangkat" : x.From) + " mulai bermain" + (x.App == "" ? "." : " " + x.App + "."), 5);
            if (r.Item2 != null) foreach (var d in r.Item2)
            {
                var id = Sunshine.Str(d, "id"); if (id == "" || !seenPair.Add(id)) continue;
                Notify("Permintaan pairing baru", (Sunshine.Str(d, "name") == "" ? "Perangkat baru" : Sunshine.Str(d, "name")) + " ingin terhubung. Klik untuk membuka.", 1);
            }
            if (Current == 5) LoadHistory();
        }, x => watching = false);
    }
    int notifyPage;
    void Notify(string title, string text, int page) { if (trayIcon == null) return; notifyPage = page; trayIcon.ShowBalloonTip(5000, title, text, ToolTipIcon.Info); }
    void TraySetup()
    {
        trayIcon = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = "Cloud Gaming Host", Visible = true };
        var m = new ContextMenuStrip(); m.Items.Add("Buka Cloud Gaming", null, (s, e) => ShowMe(-1)); m.Items.Add("Keluar", null, (s, e) => { quitting = true; Close(); });
        trayIcon.ContextMenuStrip = m; trayIcon.DoubleClick += (s, e) => ShowMe(-1); trayIcon.BalloonTipClicked += (s, e) => ShowMe(notifyPage);
        FormClosing += (s, e) =>
        {
            if (hp.Tray && !quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); Notify("Cloud Gaming tetap berjalan", "Host masih aktif di tray. Klik kanan ikonnya untuk keluar.", 0); return; }
            trayIcon.Visible = false;
        };
    }
    void ShowMe(int page) { Show(); WindowState = FormWindowState.Normal; Activate(); if (page >= 0) Go(page); }

    // ---------- Panduan ----------
    Guide guide;
    void GuidePage()
    {
        var p = Page("Panduan", "Panduan penyiapan", "Ikuti langkah ini dari atas. Titik hijau berarti langkah itu sudah beres.");
        guide = new Guide(p);
        guide.Add("Siapkan PC ini sebagai host", "Memasang Sunshine dan mengatur firewall.", () => HostSetup.State() == "on", "Buka Status", () => Go(0));
        guide.Add("Sambungkan Tailscale", "Untuk main dari jauh. Lewati kalau memilih jaringan rumah saja.", () => hp.Home || Sys.TailscaleIp() != null, "Buka Status", () => Go(0));
        guide.Add("Buat akun Sunshine dan tambah game", "Buka Daftar game; aplikasi akan meminta akun lalu menampilkan daftar.", () => api.User == "" ? (bool?)false : (Sunshine.Arr(api.Call("GET", "/api/apps"), "apps") ?? new List<Dict>()).Count > 2, "Daftar game", () => Go(2));
        guide.Add("Pasang driver controller", "ViGEmBus, supaya joystick dari laptop terbaca. Restart PC setelahnya.", () => HostSetup.Vigem(), "Unduh", () => Sys.Open("https://github.com/nefarius/ViGEmBus/releases/latest"));
        guide.Add("Izinkan laptop bermain", "Di laptop klik Hubungkan, lalu ketik PIN-nya di menu Pairing.", () => api.User == "" ? (bool?)false : (Sunshine.Arr(api.Call("GET", "/api/clients/list"), "named_certs") ?? new List<Dict>()).Count > 0, "Pairing", () => Go(1));
        guide.Add("Buat jalur langsung (opsional)", "Supaya laptop tidak lewat relay dan lag mendekati 20-30 ms.", () => null, "Latensi", () => Go(4));
        guide.Add("Pilih monitor (kalau lebih dari satu)", "Supaya gambar dan keyboard tidak masuk ke monitor yang salah.", () => LogScan.Displays(LogScan.Read(HostSetup.LogFile)).Count <= 1 ? (bool?)true : HostSetup.GetOutput() != null ? (bool?)true : null, "Diagnosis", () => Go(3));
        Ui.Button(p, "Periksa ulang", 28, 528, 150, () => guide.Refresh(this), true);
    }

    protected override bool CanLeave() { if (busy) Ui.Error(this, "Tunggu sampai penyiapan selesai."); return !busy; }
}
