// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Dict = System.Collections.Generic.Dictionary<string, object>;

// Satu-satunya tempat nomor versi. build.sh membacanya untuk file dan installer.
static class AppInfo
{
    public const string Version = "2.4.0";
    // Rilis diambil dari GitHub Releases repo ini. Bisa diganti lewat %APPDATA%\CloudGaming\update.json
    public const string DefaultRepo = "Bernkaa/CloudGaming";

    public const string License = "MIT License\n\nCopyright (c) 2026 Alvian William Yudhistira\n\nPermission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software, and to permit persons to whom the Software is\nfurnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all\ncopies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR\nIMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,\nFITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE\nAUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER\nLIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,\nOUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE\nSOFTWARE.\n";
#if STORE
    // Harus sama dengan displayName di store/identitas.json
    public const string Title = "Bernka Cloud Gaming"; public const bool HomeDefault = true;
    public const string ThirdParty = "Bernka Cloud Gaming tidak menyertakan program lain di dalam paketnya. Program berikut dipasang sendiri oleh pengguna dari situs resminya dan tunduk pada lisensinya masing-masing:\n\n  •  Moonlight (Moonlight Game Streaming Project): GPL-3.0\n  •  Sunshine (LizardByte), di PC host: GPL-3.0\n  •  Tailscale, opsional: lisensi dan ketentuan layanan Tailscale";
#else
    public const string Title = "Cloud Gaming"; public const bool HomeDefault = false;
    public const string ThirdParty = "Cloud Gaming tidak menyertakan program lain di dalam installer-nya. Program berikut dipasang terpisah dari sumber resminya dan tunduk pada lisensinya masing-masing:\n\n  •  Sunshine (LizardByte): GPL-3.0\n  •  Moonlight (Moonlight Game Streaming Project): GPL-3.0\n  •  Tailscale: lisensi dan ketentuan layanan Tailscale\n  •  ViGEmBus (Nefarius Software Solutions): lisensi dari pembuatnya";
#endif
    public const string HomeUrl = "https://github.com/Bernkaa/CloudGaming";
    // Nama file tetap, selalu menunjuk ke installer versi terbaru
    public const string SetupUrl = HomeUrl + "/releases/latest/download/CloudGaming-Setup.exe";
    public const string PrivacyUrl = "https://github.com/Bernkaa/CloudGaming/blob/main/PRIVACY.md";
    // Teks MIT dibungkus ulang supaya mengikuti lebar jendela
    public static string LicenseText { get { return Regex.Replace(License, @"(?<!\n)\n(?!\n)", " ") + "\n\n----------\n\nKomponen pihak ketiga\n\n" + ThirdParty; } }
    public static readonly string[][] Notes =
    {
        new[] { "2.4.0", "26 Desember 2026",
            "Host: menu Latensi dengan encoder latensi rendah (Nvidia P1, AMD ultra low latency, Intel veryfast).",
            "Host: pemeriksaan jalur jaringan (jenis NAT, pembuka port, relay) beserta langkah membuat jalur langsung.",
            "Bermain: profil Kompetitif, pilihan frame pacing, dan decoder perangkat keras.",
            "Bermain: Cek lag menunjukkan jalur (langsung atau relay), naik-turun lag, dan sisi yang paling lambat, dengan target 20-30 ms." },
        new[] { "2.3.1", "26 Desember 2026",
            "Installer dan aplikasi ditandatangani secara digital dengan nama penerbit Bernka (sertifikat buatan sendiri).",
            "Pembaruan kini diperiksa setiap kali aplikasi dibuka, bukan sekali sehari, supaya rilis baru langsung terlihat." },
        new[] { "2.3.0", "25 Desember 2026",
            "Host: status driver controller (ViGEmBus) dan tombol unduhnya.",
            "Host: menu Diagnosis membaca log Sunshine dan menjelaskan masalah yang dikenali.",
            "Host: pilih monitor yang di-stream bila PC punya lebih dari satu monitor.",
            "Host: riwayat sesi, notifikasi saat perangkat tersambung atau meminta pairing, ikon tray, dan mulai bersama Windows.",
            "Host: sampul game Steam otomatis saat menambah game.",
            "Client: tes controller, profil kualitas per game, tawaran sambung ulang saat sesi terputus.",
            "Client: tombol Nyalakan host (Wake-on-LAN, di jaringan yang sama).",
            "Mode jaringan rumah tanpa Tailscale di kedua peran.",
            "Menu Panduan untuk penyiapan pertama dan tombol Buat laporan masalah." },
        new[] { "2.2.1", "25 Desember 2026",
            "Aplikasi kini berlisensi MIT. Teks lisensinya ada di menu Pembaruan dan di folder instalasi.",
            "Pemberitahuan tentang komponen pihak ketiga (Sunshine, Moonlight, Tailscale, ViGEmBus)." },
        new[] { "2.2.0", "25 Desember 2026",
            "Halaman Pembaruan berisi catatan rilis semua versi.",
            "Cek versi terbaru otomatis sekali sehari, lalu pasang dengan sekali klik.",
            "File pembaruan diperiksa keasliannya (SHA-256) sebelum dijalankan.",
            "Setelah diperbarui, aplikasi menampilkan daftar yang baru." },
        new[] { "2.1.0", "20 Desember 2026",
            "Halaman tes tombol F1-F12 di peran Bermain.",
            "Caps Lock + angka sebagai pengganti F1-F12 untuk laptop yang baris F-nya mengirim tombol media.",
            "Installer meminta aplikasi ditutup dulu sebelum menimpa versi lama." },
        new[] { "2.0.0", "19 Desember 2026",
            "Host dan Client digabung menjadi satu aplikasi dengan layar pilih peran.",
            "Tombol Ganti peran di setiap layar.",
            "Pemeriksaan versi Windows untuk peran host dan bermain.",
            "Ukuran jendela menyesuaikan layar kecil.",
            "Halaman unduhan resmi dibuka bila winget tidak tersedia." },
        new[] { "1.0.0", "19 Desember 2026",
            "Rilis pertama: aplikasi Host dan Client terpisah.",
            "Penyiapan Sunshine, Moonlight, dan Tailscale otomatis.",
            "Pairing dengan PIN, daftar game dari Steam atau file .exe, dan cek lag." },
    };
    public static string NotesText(string from = null)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var n in Notes)
        {
            if (from != null && Cmp(n[0], from) <= 0) break;
            sb.AppendLine("Versi " + n[0] + "  (" + n[1] + ")");
            for (int i = 2; i < n.Length; i++) sb.AppendLine("  •  " + n[i]);
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }
    public static Version Parse(string v)
    {
        var m = Regex.Match(v ?? "", @"(\d+)\.(\d+)(?:\.(\d+))?");
        return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0) : new Version(0, 0, 0);
    }
    public static int Cmp(string a, string b) { return Parse(a).CompareTo(Parse(b)); }
}

#if !STORE
class Release { public string Version, Notes, Url, Name, Sha256, Page; public long Size; }

static class Updater
{
    static string ConfFile { get { return Path.Combine(Sys.DataDir, "update.json"); } }
    class Conf { public string Repo = AppInfo.DefaultRepo; public string LastCheck = "", LastSeen = "", Skip = ""; }
    static Conf Load() { try { return Sys.Json.Deserialize<Conf>(File.ReadAllText(ConfFile)) ?? new Conf(); } catch { return new Conf(); } }
    static void Save(Conf c) { try { File.WriteAllText(ConfFile, Sys.Json.Serialize(c)); } catch { } }
    public static string Repo { get { var r = Load().Repo; return Regex.IsMatch(r ?? "", @"^[A-Za-z0-9_.\-]+/[A-Za-z0-9_.\-]+$") ? r : AppInfo.DefaultRepo; } }
    static string Api
    {
        get
        {
#if TEST
            var t = Environment.GetEnvironmentVariable("CG_UPD"); if (t != null) return t;
#endif
            return "https://api.github.com/repos/" + Repo + "/releases/latest";
        }
    }
    static Updater() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }

    static HttpWebRequest Req(string url)
    {
        var r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "CloudGaming/" + AppInfo.Version; r.Accept = "application/vnd.github+json"; r.Timeout = r.ReadWriteTimeout = 30000;
        return r;
    }
    // null = belum ada rilis apa pun di repo
    public static Release Latest()
    {
        string text;
        try { using (var resp = (HttpWebResponse)Req(Api).GetResponse()) using (var sr = new StreamReader(resp.GetResponseStream())) text = sr.ReadToEnd(); }
        catch (WebException e)
        {
            var h = e.Response as HttpWebResponse;
            if (h != null && h.StatusCode == HttpStatusCode.NotFound) return null;
            if (h != null && (int)h.StatusCode == 403) throw new Exception("GitHub sedang membatasi permintaan. Coba lagi dalam satu jam.");
            throw new Exception("Tidak bisa menghubungi server pembaruan. Periksa koneksi internet.");
        }
        var d = Sys.Json.DeserializeObject(text) as Dict; if (d == null) throw new Exception("Jawaban server pembaruan tidak terbaca.");
        var rel = new Release { Version = AppInfo.Parse(S(d, "tag_name")).ToString(3), Notes = S(d, "body").Trim(), Page = S(d, "html_url") };
        var assets = d.ContainsKey("assets") ? ((IEnumerable)d["assets"]).OfType<Dict>() : Enumerable.Empty<Dict>();
        var a = assets.FirstOrDefault(x => Regex.IsMatch(S(x, "name"), @"^CloudGaming-Setup.*\.exe$", RegexOptions.IgnoreCase));
        if (a != null)
        {
            rel.Name = S(a, "name"); rel.Url = S(a, "browser_download_url"); rel.Size = a.ContainsKey("size") ? Convert.ToInt64(a["size"]) : 0;
            var dg = S(a, "digest"); if (dg.StartsWith("sha256:")) rel.Sha256 = dg.Substring(7).ToLowerInvariant();
        }
        // Cadangan: hash yang ditulis di catatan rilis, "SHA-256: <64 hex>"
        if (rel.Sha256 == null) { var m = Regex.Match(rel.Notes, @"SHA-?256\s*:?\s*([0-9a-fA-F]{64})"); if (m.Success) rel.Sha256 = m.Groups[1].Value.ToLowerInvariant(); }
        return rel;
    }
    static string S(Dict d, string k) { return d.ContainsKey(k) && d[k] != null ? Convert.ToString(d[k]) : ""; }
    // Rilis yang installer-nya belum dilampirkan dianggap belum siap
    public static bool Newer(Release r) { return r != null && r.Url != null && AppInfo.Cmp(r.Version, AppInfo.Version) > 0; }

    public static string Download(Release r, Action<int> progress)
    {
        bool okUrl = r.Url != null && r.Url.StartsWith("https://");
#if TEST
        okUrl |= r.Url != null && r.Url.StartsWith("http://127.0.0.1:");
#endif
        if (!okUrl) throw new Exception("Rilis ini belum punya file installer.");
        if (r.Sha256 == null) throw new Exception("Rilis ini tidak mencantumkan hash SHA-256, jadi keasliannya tidak bisa diperiksa. Unduh manual dari halaman rilis.");
        var dir = Path.Combine(Path.GetTempPath(), "CloudGamingUpdate"); Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "CloudGaming-Setup-" + r.Version + ".exe");
        using (var resp = Req(r.Url).GetResponse()) using (var src = resp.GetResponseStream()) using (var dst = File.Create(file))
        {
            long total = resp.ContentLength > 0 ? resp.ContentLength : r.Size, done = 0; var buf = new byte[81920]; int n, last = -1;
            while ((n = src.Read(buf, 0, buf.Length)) > 0)
            { dst.Write(buf, 0, n); done += n; int p = total > 0 ? (int)(done * 100 / total) : 0; if (p != last) { last = p; progress(p); } }
        }
        string hash; using (var s = File.OpenRead(file)) using (var h = SHA256.Create()) hash = BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
        if (hash != r.Sha256) { try { File.Delete(file); } catch { } throw new Exception("File pembaruan tidak cocok dengan hash resmi, jadi dibatalkan dan dihapus."); }
        return file;
    }

    // Cek otomatis paling sering sekali sehari
    public static bool DueToday() { var c = Load(); return c.LastCheck != DateTime.Today.ToString("yyyy-MM-dd"); }
    public static void MarkChecked() { var c = Load(); c.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Save(c); }
    public static bool Skipped(Release r) { return Load().Skip == r.Version; }
    public static void Skip(Release r) { var c = Load(); c.Skip = r.Version; Save(c); }
    // Versi yang terakhir dibuka; dipakai untuk menampilkan "Yang baru" sekali setelah pembaruan
    public static string PreviousRun()
    {
        var c = Load(); var prev = c.LastSeen; if (prev == AppInfo.Version) return null;
        c.LastSeen = AppInfo.Version; Save(c); return prev == "" ? null : prev;
    }
}

#endif
class NotesForm : Form
{
    public NotesForm(string title, string text, string okText = "Tutup", string cancelText = null)
    {
        Text = AppInfo.Title; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
        ClientSize = new Size(Ui.S(520), Ui.S(440));
        Ui.Lbl(this, title, 24, 18, 470, 30, 14, true);
        var t = Ui.At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Ui.Panel, ForeColor = Ui.Text, Font = Ui.F(10), ScrollBars = ScrollBars.Vertical, Text = text.Replace("\r", "").Replace("\n", "\r\n") }, 24, 58, 472, 312);
        Controls.Add(t); t.Select(0, 0);
        var ok = Ui.Button(this, okText, 336, 386, 160, () => DialogResult = DialogResult.OK, true); AcceptButton = ok;
        if (cancelText != null) CancelButton = Ui.Button(this, cancelText, 196, 386, 130, () => DialogResult = DialogResult.Cancel);
    }
}

#if !STORE
// Halaman Pembaruan, dipakai oleh Host dan Client
class UpdatePage
{
    readonly Shell f; readonly Label state; readonly Btn bCheck, bInstall; readonly ProgressBar bar; readonly TextBox notes; readonly Btn badge;
    Release found; bool busy;
    public UpdatePage(Shell owner, Panel p, Btn sideBadge)
    {
        f = owner; badge = sideBadge;
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, 28, 98, 644, 118); p.Controls.Add(c);
        Ui.Lbl(c, "Versi terpasang", 18, 14, 160, 22, 10, false, Ui.Muted); Ui.Lbl(c, AppInfo.Version, 180, 10, 200, 30, 14, true);
        state = Ui.Lbl(c, "Belum diperiksa.", 18, 46, 610, 22, 10);
        bCheck = Ui.Button(c, "Periksa pembaruan", 18, 72, 180, () => Check(true), true);
        bInstall = Ui.Button(c, "Unduh dan pasang", 210, 72, 180, Install); bInstall.Visible = false;
        Ui.Button(p, "Lisensi", 552, 224, 120, () => { using (var d = new NotesForm("Lisensi MIT", Regex.Replace(AppInfo.License, @"(?<!\n)\n(?!\n)", " ") + "\n\n----------\n\nKomponen pihak ketiga\n\n" + AppInfo.ThirdParty)) d.ShowDialog(f); });
        bar = Ui.At(new ProgressBar { Visible = false }, 402, 80, 224, 20); c.Controls.Add(bar);
        Ui.Lbl(p, "Catatan rilis", 28, 230, 640, 24, 11, true);
        notes = Ui.At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Ui.Panel, ForeColor = Ui.Text, Font = Ui.F(10), ScrollBars = ScrollBars.Vertical }, 28, 258, 644, 316);
        notes.Text = AppInfo.NotesText().Replace("\n", "\r\n").Replace("\r\r", "\r"); p.Controls.Add(notes);
    }
    public void Auto() { Check(false); }
    public void Check(bool manual)
    {
        if (busy) return; busy = true; bCheck.Enabled = false; state.ForeColor = Ui.Muted; state.Text = "Memeriksa versi terbaru...";
        f.Bg(() => Updater.Latest(), r =>
        {
            busy = false; bCheck.Enabled = true; Updater.MarkChecked(); found = Updater.Newer(r) ? r : null;
            if (r == null) { state.Text = "Belum ada rilis yang diterbitkan di " + Updater.Repo + "."; return; }
            if (found == null) { state.ForeColor = Ui.Good; state.Text = "Anda sudah memakai versi terbaru."; bInstall.Visible = false; badge.Visible = false; return; }
            state.ForeColor = Ui.Accent; state.Text = "Versi " + found.Version + " tersedia."; bInstall.Visible = true; badge.Visible = true; badge.Text = "Versi " + found.Version + " tersedia";
            if (manual || !Updater.Skipped(found)) Offer();
        }, x => { busy = false; bCheck.Enabled = true; state.ForeColor = manual ? Ui.Bad : Ui.Muted; state.Text = manual ? x.Message : "Pembaruan belum bisa diperiksa."; });
    }
    void Offer()
    {
        var t = (found.Notes == "" ? "Tidak ada catatan untuk rilis ini." : Plain(found.Notes)) + (found.Size > 0 ? "\n\nUkuran unduhan: " + (found.Size / 1048576.0).ToString("0.0") + " MB" : "");
        using (var d = new NotesForm("Versi " + found.Version + " tersedia", t, "Unduh dan pasang", "Nanti saja"))
        {
            var r = d.ShowDialog(f); if (r == DialogResult.OK) Install(); else Updater.Skip(found);
        }
    }
    // Catatan rilis GitHub ditulis dalam Markdown; tampilkan sebagai teks biasa
    public static string Plain(string md)
    {
        md = Regex.Replace(md.Replace("\r", ""), @"(?m)^#{1,6}\s*", "");
        md = Regex.Replace(md, @"(?m)^\s*[-*]\s+", "  •  ");
        md = Regex.Replace(md, @"\*\*(.+?)\*\*|`(.+?)`", m => m.Groups[1].Value + m.Groups[2].Value);
        return Regex.Replace(md, @"(?m)^SHA-?256\s*:.*$\n?", "").Trim();
    }
    void Install()
    {
        if (found == null || busy) return;
        if (!Ui.Ask(f, "Unduh versi " + found.Version + " dan pasang sekarang?\n\nAplikasi akan ditutup, lalu Windows meminta izin Administrator untuk installer. Sesi bermain atau host yang sedang aktif akan terputus.")) return;
        busy = true; bCheck.Enabled = bInstall.Enabled = false; bar.Visible = true; bar.Value = 0; state.ForeColor = Ui.Muted; state.Text = "Mengunduh...";
        var rel = found;
        f.Bg(() => Updater.Download(rel, pc => f.Post(() => { bar.Value = Math.Min(100, pc); state.Text = "Mengunduh " + pc + "%"; })), file =>
        {
            state.Text = "Menjalankan installer...";
            try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true, Verb = "runas" }); Application.Exit(); }
            catch (System.ComponentModel.Win32Exception) { busy = false; bCheck.Enabled = bInstall.Enabled = true; bar.Visible = false; state.ForeColor = Ui.Warn; state.Text = "Izin Administrator ditolak, pembaruan dibatalkan."; }
        }, x => { busy = false; bCheck.Enabled = bInstall.Enabled = true; bar.Visible = false; state.ForeColor = Ui.Bad; state.Text = x.Message; });
    }
}
#endif
