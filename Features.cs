// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Dict = System.Collections.Generic.Dictionary<string, object>;

// Setelan kualitas; dipakai sebagai default dan per game
class Quality
{
    public int Res = 1, Fps = 1, Mbps = 15, Codec, Mode; public bool Desktop, Pacing, Hw = true;
    public Quality Copy() { return (Quality)MemberwiseClone(); }
    public void From(Quality q) { Res = q.Res; Fps = q.Fps; Mbps = q.Mbps; Codec = q.Codec; Mode = q.Mode; Desktop = q.Desktop; Pacing = q.Pacing; Hw = q.Hw; }
    // Profil Kompetitif: buffer sesedikit mungkin
    public void Competitive() { Fps = 3; Codec = 1; Mode = 0; Pacing = false; Hw = true; Mbps = Math.Max(Mbps, 20); }
}

// Hasil "tailscale netcheck": jenis NAT dan jarak ke relay
class NetCheck
{
    public bool Udp, HardNat, HasV6; public string PortMap = "", PublicIp = "", Nearest = ""; public double? Sin, NearestMs;
    public static NetCheck Parse(string t)
    {
        var n = new NetCheck();
        n.Udp = Regex.IsMatch(t, @"(?m)^\s*\*\s*UDP:\s*true");
        n.HardNat = Regex.IsMatch(t, @"(?m)^\s*\*\s*MappingVariesByDestIP:\s*true");
        n.HasV6 = Regex.IsMatch(t, @"(?m)^\s*\*\s*IPv6:\s*yes");
        var m = Regex.Match(t, @"(?m)^\s*\*\s*PortMapping:[ \t]*(.*)$"); if (m.Success) n.PortMap = m.Groups[1].Value.Trim();
        m = Regex.Match(t, @"(?m)^\s*\*\s*IPv4:\s*yes,\s*([0-9.]+)"); if (m.Success) n.PublicIp = m.Groups[1].Value;
        m = Regex.Match(t, @"(?m)^\s*\*\s*Nearest DERP:\s*(.+)$"); if (m.Success) n.Nearest = m.Groups[1].Value.Trim();
        foreach (Match r in Regex.Matches(t, @"(?m)^\s*-\s*(\w+):\s*([0-9.]+)ms\s*\(([^)]*)\)"))
        {
            var ms = double.Parse(r.Groups[2].Value, CultureInfo.InvariantCulture);
            if (r.Groups[1].Value == "sin") n.Sin = ms;
            if (r.Groups[3].Value == n.Nearest && n.NearestMs == null) n.NearestMs = ms;
        }
        return n;
    }
    public static NetCheck Run()
    {
        if (Sys.Tailscale == null) return null;
        var o = Sys.Out(Sys.Tailscale, "netcheck", 60000, true); return o.Contains("Report:") ? Parse(o) : null;
    }
    public string NatText { get { return !Udp ? "UDP diblokir" : HardNat ? "NAT ketat (port berubah-ubah)" : "NAT bersahabat"; } }
}

static class Conf
{
    // Ubah atau hapus beberapa kunci di sunshine.conf sekaligus; nilai null berarti hapus
    public static string Set(string t, IDictionary<string, string> kv)
    {
        foreach (var k in kv) t = Regex.Replace(t, @"(?m)^\s*" + Regex.Escape(k.Key) + @"\s*=.*(\r?\n|$)", "");
        foreach (var k in kv.Where(x => x.Value != null)) t += (t != "" && !t.EndsWith("\n") ? "\r\n" : "") + k.Key + " = " + k.Value + "\r\n";
        return t;
    }
    public static readonly Dictionary<string, string> LowLatency = new Dictionary<string, string>
    {
        { "nvenc_preset", "1" }, { "nvenc_twopass", "disabled" },
        { "amd_usage", "ultralowlatency" }, { "amd_quality", "speed" }, { "amd_preanalysis", "disabled" },
        { "qsv_preset", "veryfast" },
    };
}

class Display { public string Id, Name, Friendly; public bool Primary; public int W, H; }
class Finding { public string Text; public Color Col; }
class Session { public DateTime Start; public DateTime? End; public string App = "", From = ""; }

// Membaca log Sunshine: monitor, masalah yang dikenal, dan sesi bermain
static class LogScan
{
    static readonly Regex Ts = new Regex(@"^\[(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)\.\d+\]: (\w+): (.*)$");
    public static string Read(string path)
    {
        if (path == null || !File.Exists(path)) return "";
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var sr = new StreamReader(fs, Encoding.UTF8)) return sr.ReadToEnd().Replace("\0", "").Replace("\r", "");
    }
    // Hanya bagian sejak Sunshine terakhir menyala
    public static string LastRun(string log)
    { int i = log.LastIndexOf("Info: Sunshine version:", StringComparison.Ordinal); if (i < 0) return log; int s = log.LastIndexOf('\n', i); return log.Substring(s < 0 ? 0 : s + 1); }

    public static List<Display> Displays(string log)
    {
        var res = new List<Display>(); int i = log.LastIndexOf("Currently available display devices:", StringComparison.Ordinal); if (i < 0) return res;
        int a = log.IndexOf('[', i); if (a < 0) return res;
        int depth = 0, b = -1; bool str = false;
        for (int k = a; k < log.Length; k++)
        {
            char c = log[k];
            if (str) { if (c == '\\') k++; else if (c == '"') str = false; continue; }
            if (c == '"') str = true; else if (c == '[' || c == '{') depth++; else if (c == ']' || c == '}') { depth--; if (depth == 0) { b = k; break; } }
        }
        if (b < 0) return res;
        try
        {
            var arr = Sys.Json.DeserializeObject(log.Substring(a, b - a + 1)) as IEnumerable; if (arr == null) return res;
            foreach (var o in arr.OfType<Dict>())
            {
                var d = new Display { Id = S(o, "device_id"), Name = S(o, "display_name"), Friendly = S(o, "friendly_name") };
                var info = o.ContainsKey("info") ? o["info"] as Dict : null;
                if (info == null || d.Id == "") continue; // monitor yang tidak aktif
                d.Primary = info.ContainsKey("primary") && info["primary"] is bool && (bool)info["primary"];
                var r = info.ContainsKey("resolution") ? info["resolution"] as Dict : null;
                if (r != null) { d.W = Convert.ToInt32(r["width"]); d.H = Convert.ToInt32(r["height"]); }
                res.Add(d);
            }
        }
        catch { }
        return res;
    }
    static string S(Dict d, string k) { return d.ContainsKey(k) && d[k] != null ? Convert.ToString(d[k]) : ""; }

    public static List<Finding> Findings(string log, bool vigemInstalled)
    {
        var f = new List<Finding>(); var run = LastRun(log);
        Action<string, Color> add = (t, c) => { if (!f.Any(x => x.Text == t)) f.Add(new Finding { Text = t, Col = c }); };
        if (!vigemInstalled && (run.Contains("ViGEmBus is not installed") || run.Contains("No gamepad input is available")))
            add("Controller tidak bisa dipakai: driver ViGEmBus belum terpasang di PC ini.", Ui.Bad);
        if (run.Contains("Previous active display")) add("Susunan monitor berubah saat sesi berjalan. Pilih monitor yang di-stream supaya gambar dan keyboard tidak tertukar.", Ui.Warn);
        if (run.Contains("DuplicateOutput() test failed")) add("Penangkapan layar sempat gagal, biasanya karena monitor berganti atau game layar penuh eksklusif. Kalau gambar hitam, coba mode Borderless di game.", Ui.Warn);
        if (Regex.IsMatch(run, @"(?i)address already in use|couldn't bind|failed to bind")) add("Port Sunshine dipakai program lain. Tutup program streaming lain lalu nyalakan ulang host.", Ui.Bad);
        if (Regex.IsMatch(run, @"(?i)no (suitable|working) encoder|Couldn't find any working encoder")) add("Tidak ada encoder video yang bekerja. Perbarui driver kartu grafis.", Ui.Bad);
        foreach (Match m in Regex.Matches(run, @"(?m)^\[[^\]]+\]: Fatal: (.*)$")) add("Kesalahan fatal Sunshine: " + m.Groups[1].Value.Trim(), Ui.Bad);
        if (f.Count == 0) add(run.Contains("Sunshine version") ? "Tidak ada masalah yang dikenali sejak Sunshine terakhir menyala." : "Log Sunshine belum ada.", Ui.Good);
        return f;
    }

    public static List<Session> Sessions(string log)
    {
        var res = new List<Session>(); Session cur = null; string app = "", ip = "";
        foreach (var line in log.Split('\n'))
        {
            var m = Ts.Match(line); if (!m.Success) continue;
            var t = DateTime.ParseExact(m.Groups[1].Value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture); var msg = m.Groups[3].Value;
            var ex = Regex.Match(msg, @"^Executing \[(.*)\]"); if (ex.Success) app = ex.Groups[1].Value;
            var mac = Regex.Match(msg, @"MAC address for (\S+)"); if (mac.Success) ip = mac.Groups[1].Value;
            if (msg.StartsWith("CLIENT CONNECTED")) { cur = new Session { Start = t, App = app, From = ip }; res.Add(cur); }
            else if (msg.StartsWith("CLIENT DISCONNECTED") && cur != null) { cur.End = t; cur = null; }
            else if (msg.StartsWith("Sunshine version")) { if (cur != null && cur.End == null) cur.End = t; cur = null; app = ip = ""; }
        }
        return res;
    }
}

// Riwayat sesi disimpan sendiri karena log Sunshine berganti setiap kali menyala
static class History
{
    static string F { get { return Path.Combine(Sys.DataDir, "history.json"); } }
    public static List<Session> Merge(List<Session> fresh)
    {
        List<Session> all; try { all = Sys.Json.Deserialize<List<Session>>(File.ReadAllText(F)) ?? new List<Session>(); } catch { all = new List<Session>(); }
        foreach (var s in fresh)
        {
            var old = all.FirstOrDefault(x => x.Start == s.Start);
            if (old == null) all.Add(s); else { if (s.End != null) old.End = s.End; if (s.App != "") old.App = s.App; if (s.From != "") old.From = s.From; }
        }
        all = all.OrderByDescending(x => x.Start).Take(300).ToList();
        try { File.WriteAllText(F, Sys.Json.Serialize(all)); } catch { }
        return all;
    }
    public static string Dur(Session s)
    {
        if (s.End == null) return "masih berlangsung"; var d = s.End.Value - s.Start;
        return d.TotalMinutes < 1 ? (int)d.TotalSeconds + " detik" : d.TotalHours < 1 ? (int)d.TotalMinutes + " menit" : (int)d.TotalHours + " jam " + d.Minutes + " menit";
    }
}

static class Net
{
    // Alamat IPv4 jaringan rumah (adapter aktif yang punya gateway)
    public static string LocalIp()
    {
        foreach (var n in Adapters()) foreach (var a in n.GetIPProperties().UnicastAddresses)
            if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)) return a.Address.ToString();
        return null;
    }
    public static string Mac()
    {
        var n = Adapters().FirstOrDefault(x => x.NetworkInterfaceType == NetworkInterfaceType.Ethernet) ?? Adapters().FirstOrDefault();
        return n == null ? null : string.Join("-", n.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
    }
    static IEnumerable<NetworkInterface> Adapters()
    {
        return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Any(g => !g.Address.Equals(IPAddress.Any))
            && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && !n.Description.ToLowerInvariant().Contains("tailscale") && n.GetPhysicalAddress().GetAddressBytes().Length == 6);
    }
    public static byte[] ParseMac(string s)
    {
        var hex = Regex.Replace(s ?? "", "[^0-9A-Fa-f]", ""); if (hex.Length != 12) return null;
        return Enumerable.Range(0, 6).Select(i => Convert.ToByte(hex.Substring(i * 2, 2), 16)).ToArray();
    }
    public static byte[] MagicPacket(byte[] mac)
    {
        var p = new byte[102]; for (int i = 0; i < 6; i++) p[i] = 0xFF;
        for (int i = 1; i <= 16; i++) Buffer.BlockCopy(mac, 0, p, i * 6, 6); return p;
    }
    public static void Wake(byte[] mac)
    {
        var pkt = MagicPacket(mac);
        using (var u = new UdpClient { EnableBroadcast = true })
            foreach (var port in new[] { 9, 7 }) u.Send(pkt, pkt.Length, new IPEndPoint(IPAddress.Broadcast, port));
    }
    public static List<double> Ping(string host, int count, Action<double> each)
    {
        var res = new List<double>();
        using (var p = new System.Net.NetworkInformation.Ping())
            for (int i = 0; i < count; i++)
            {
                try { var r = p.Send(host, 2000); if (r.Status == IPStatus.Success) { res.Add(r.RoundtripTime); each(r.RoundtripTime); } } catch (PingException) { }
                System.Threading.Thread.Sleep(200);
            }
        return res;
    }
}

// Controller yang terhubung ke laptop ini: XInput (Xbox) dan joystick Windows lainnya
static class Pads
{
    [StructLayout(LayoutKind.Sequential)] public struct XGamepad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [StructLayout(LayoutKind.Sequential)] public struct XState { public uint Packet; public XGamepad Pad; }
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint X14(uint i, out XState s);
    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] static extern uint X91(uint i, out XState s);
    [StructLayout(LayoutKind.Sequential)] struct JOYINFOEX { public uint size, flags, x, y, z, r, u, v, buttons, number, pov, res1, res2; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct JOYCAPS { public ushort mid, pid; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint xmin, xmax, ymin, ymax, zmin, zmax, nbuttons, pmin, pmax, rmin, rmax, umin, umax, vmin, vmax, caps, maxaxes, numaxes, maxbuttons; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string regkey; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string oem; }
    [DllImport("winmm.dll")] static extern uint joyGetNumDevs();
    [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JOYINFOEX ji);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern uint joyGetDevCapsW(UIntPtr id, ref JOYCAPS c, uint size);
    static int xi = 0;

    static readonly string[] XNames = { "Atas", "Bawah", "Kiri", "Kanan", "Start", "Back", "L3", "R3", "LB", "RB", "", "", "A", "B", "X", "Y" };
    public static string XButtons(ushort b, byte lt, byte rt)
    {
        var l = new List<string>(); for (int i = 0; i < 16; i++) if ((b & (1 << i)) != 0 && XNames[i] != "") l.Add(XNames[i]);
        if (lt > 30) l.Add("LT"); if (rt > 30) l.Add("RT"); return l.Count == 0 ? "tidak ada tombol ditekan" : string.Join(", ", l);
    }
    public static List<Item> Scan()
    {
        var res = new List<Item>();
        for (uint i = 0; i < 4; i++)
        {
            XState s; uint r;
            try { if (xi == 0) { try { r = X14(i, out s); xi = 1; } catch (DllNotFoundException) { xi = 2; r = X91(i, out s); } } else r = xi == 1 ? X14(i, out s) : X91(i, out s); }
            catch { break; }
            if (r != 0) continue;
            res.Add(new Item { Title = "Controller Xbox (XInput) " + (i + 1), Sub = XButtons(s.Pad.Buttons, s.Pad.LT, s.Pad.RT) + "   |   stik kiri " + Pct(s.Pad.LX) + ", " + Pct(s.Pad.LY) });
        }
        try
        {
            uint n = joyGetNumDevs();
            for (uint id = 0; id < Math.Min(n, 16u); id++)
            {
                var ji = new JOYINFOEX { size = (uint)Marshal.SizeOf(typeof(JOYINFOEX)), flags = 0xFF };
                if (joyGetPosEx(id, ref ji) != 0) continue;
                var caps = new JOYCAPS(); joyGetDevCapsW(new UIntPtr(id), ref caps, (uint)Marshal.SizeOf(typeof(JOYCAPS)));
                var pressed = Enumerable.Range(0, 32).Where(b => (ji.buttons & (1u << b)) != 0).Select(b => "B" + (b + 1)).ToList();
                var name = string.IsNullOrWhiteSpace(caps.name) ? "Joystick" : caps.name.Trim();
                if (name.Contains("XINPUT") || name.Contains("Xbox")) continue; // sudah tampil di atas
                res.Add(new Item { Title = name + " (joystick " + (id + 1) + ")", Sub = (pressed.Count == 0 ? "tidak ada tombol ditekan" : string.Join(", ", pressed)) + "   |   " + caps.nbuttons + " tombol" });
            }
        }
        catch { }
        return res;
    }
    static string Pct(short v) { return ((int)Math.Round(v / 327.67)).ToString("+0;-0;0") + "%"; }
}

#if !STORE
static class Autostart
{
    const string Task = "Cloud Gaming Host";
    static string Schtasks { get { return Path.Combine(Environment.SystemDirectory, "schtasks.exe"); } }
    public static bool On() { try { return Sys.Run(Schtasks, "/Query /TN " + Sys.Q(Task), 15000, l => { }) == 0; } catch { return false; } }
    // Host butuh hak Administrator, jadi dijalankan lewat Task Scheduler dengan hak tertinggi saat login
    public static void Set(bool on)
    {
        var o = new StringBuilder(); int c;
        if (on) c = Sys.Run(Schtasks, "/Create /F /TN " + Sys.Q(Task) + " /SC ONLOGON /RL HIGHEST /TR " + Sys.Q("\"" + Application.ExecutablePath + "\" --host --tray"), 15000, l => o.AppendLine(l));
        else c = Sys.Run(Schtasks, "/Delete /F /TN " + Sys.Q(Task), 15000, l => o.AppendLine(l));
        if (c != 0 && on) throw new Exception("Gagal mengatur mulai otomatis: " + o.ToString().Trim());
    }
}

#endif
#if !STORE
static class Covers
{
    // Gambar sampul dari CDN Steam, disimpan sebagai PNG agar dibaca Sunshine dan Moonlight
    public static string Steam(string appid, string sunshineDir)
    {
        if (!Regex.IsMatch(appid ?? "", @"^\d{1,10}$") || sunshineDir == null) return null;
        var dir = Path.Combine(sunshineDir, "config", "covers"); Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "steam_" + appid + ".png"); if (File.Exists(file)) return file;
        foreach (var name in new[] { "library_600x900.jpg", "header.jpg" })
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("https://cdn.cloudflare.steamstatic.com/steam/apps/" + appid + "/" + name); req.Timeout = 15000; req.UserAgent = "CloudGaming/" + AppInfo.Version;
                using (var resp = req.GetResponse()) using (var s = resp.GetResponseStream()) using (var ms = new MemoryStream())
                { s.CopyTo(ms); ms.Position = 0; using (var img = Image.FromStream(ms)) img.Save(file, ImageFormat.Png); }
                return file;
            }
            catch { }
        return null;
    }
}

#endif

// Laporan masalah: satu file ZIP berisi info dan log, tanpa kata sandi atau kunci
static class Report
{
    public static string Make(string role, IEnumerable<KeyValuePair<string, string>> info, IEnumerable<string> files)
    {
        var desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); if (!Directory.Exists(desk)) desk = Sys.DataDir;
        var zip = Path.Combine(desk, "CloudGaming-Laporan-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".zip");
        if (File.Exists(zip)) File.Delete(zip);
        using (var fs = File.Create(zip)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            var sb = new StringBuilder();
            sb.AppendLine(AppInfo.Title + " " + AppInfo.Version + " - laporan " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Peran: " + role); sb.AppendLine("Windows build: " + Sys.Build + (Sys.Arm ? " (ARM)" : "")); sb.AppendLine("Komputer: " + Environment.MachineName);
            foreach (var kv in info) sb.AppendLine(kv.Key + ": " + kv.Value);
            Put(z, "info.txt", sb.ToString());
            foreach (var f in files)
                try { if (File.Exists(f)) Put(z, Path.GetFileName(f), Redact(LogScan.Read(f))); } catch { }
        }
        return zip;
    }
    static void Put(ZipArchive z, string name, string text)
    { using (var w = new StreamWriter(z.CreateEntry(name).Open(), new UTF8Encoding(false))) w.Write(text); }
    // Jaga-jaga: buang baris yang mungkin berisi rahasia
    public static string Redact(string t)
    { return Regex.Replace(t, @"(?im)^.*(password|passwd|salt|private[_ ]key|credential|authorization|token|license[_ ]key).*$", "[baris disembunyikan]"); }
    public static void Show(string file) { try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch { } }
}

// Daftar periksa langkah penyiapan
class Guide
{
    public class Step { public string Text, Hint; public Func<bool?> Check; public Action Fix; public string FixText; }
    readonly List<Step> steps = new List<Step>(); readonly List<Tuple<Dot, Label, Label, Btn>> rows = new List<Tuple<Dot, Label, Label, Btn>>(); readonly Panel p;
    public Guide(Panel page) { p = page; }
    public void Add(string text, string hint, Func<bool?> check, string fixText, Action fix)
    {
        int y = 100 + steps.Count * 70; steps.Add(new Step { Text = text, Hint = hint, Check = check, Fix = fix, FixText = fixText });
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, y, 644, 62); p.Controls.Add(c);
        var d = Ui.At(new Dot(), 18, 25, 12, 12); c.Controls.Add(d);
        var t = Ui.Lbl(c, (steps.Count) + ". " + text, 42, 8, 440, 24, 10.5f, true); var h = Ui.Lbl(c, hint, 42, 32, 440, 22, 9, false, Ui.Muted);
        var b = fix == null ? null : Ui.Button(c, fixText, 494, 13, 136, fix); rows.Add(Tuple.Create(d, t, h, b));
    }
    // Pemeriksaan bisa lambat, jadi dijalankan di latar
    public void Refresh(Shell f)
    {
        var checks = steps.Select(s => s.Check).ToList();
        f.Bg(() => checks.Select(c => { try { return c(); } catch { return (bool?)false; } }).ToList(), r =>
        {
            for (int i = 0; i < r.Count; i++)
            {
                rows[i].Item1.Col = r[i] == true ? Ui.Good : r[i] == null ? Ui.Muted : Ui.Warn;
                if (rows[i].Item4 != null) rows[i].Item4.Visible = r[i] != true;
            }
        });
    }
}

class InputForm : Form
{
    public TextBox Box;
    public InputForm(string title, string hint, string value)
    {
        Text = AppInfo.Title; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
        ClientSize = new Size(Ui.S(440), Ui.S(200));
        Ui.Lbl(this, title, 24, 18, 390, 28, 12, true); Ui.Lbl(this, hint, 24, 50, 392, 44, 9, false, Ui.Muted);
        Box = Ui.Box(this, 24, 100, 392); Box.Text = value ?? "";
        AcceptButton = Ui.Button(this, "Simpan", 286, 146, 130, () => DialogResult = DialogResult.OK, true);
        CancelButton = Ui.Button(this, "Batal", 170, 146, 106, () => DialogResult = DialogResult.Cancel);
    }
}
