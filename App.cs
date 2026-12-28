// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

#if !STORE
// Layar awal: satu aplikasi, dua peran
class HomeForm : Form
{
    public string Choice;
    public HomeForm()
    {
        Text = "Cloud Gaming"; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(Ui.S(760), Ui.S(440));
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Ui.Lbl(this, "Komputer ini dipakai untuk apa?", 32, 28, 690, 38, 18, true);
        Ui.Lbl(this, "Pasang aplikasi yang sama di kedua komputer, lalu pilih peran yang berbeda. Versi " + AppInfo.Version, 33, 70, 690, 24, 10, false, Ui.Muted);
        int b = Sys.Build; bool win11 = b >= 22000;
        string hostNote = Sys.Arm ? "Dukungan host di Windows ARM masih eksperimental." : win11 ? "PC ini memenuhi syarat Windows untuk host." : "PC ini memakai Windows 10. Sunshine resminya meminta Windows 11, jadi host mungkin tidak berjalan.";
        Card(32, "Bermain di sini", "Laptop yang Anda pegang. Gambar game diterima dari jauh, sedangkan keyboard, mouse, dan controller dikirim ke host.", b >= 10240 ? "PC ini memenuhi syarat Windows untuk bermain." : "Butuh Windows 10 atau lebih baru.", b >= 10240, "Bermain", "client");
        Card(388, "Jadikan host", "PC kuat tempat game berjalan. PC ini harus tetap menyala. Windows akan meminta izin Administrator.", hostNote, win11 && !Sys.Arm, "Jadikan host", "host");
    }
    void Card(int x, string t, string desc, string note, bool ok, string btn, string mode)
    {
        var c = Ui.At(new Panel { BackColor = Ui.Panel }, x, 116, 340, 292); Controls.Add(c);
        Ui.Lbl(c, t, 22, 20, 300, 32, 14, true); Ui.Lbl(c, desc, 23, 58, 296, 84, 10, false, Ui.Muted);
        Ui.Lbl(c, note, 23, 150, 296, 66, 9.5f, false, ok ? Ui.Good : Ui.Warn);
        Ui.Button(c, btn, 22, 234, 296, () => { if (mode == "host" && !Program.IsAdmin) { if (Program.Elevate(this)) Close(); } else { Choice = mode; Close(); } }, true);
    }
}

#endif

#if STORE
// Edisi Microsoft Store: hanya peran Bermain. Peran host butuh Administrator, service, dan driver, yang tidak cocok dengan aturan Store.
static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Ui.Init();
        Application.ThreadException += (s, e) => MessageBox.Show("Terjadi kesalahan: " + e.Exception.Message, AppInfo.Title);
        bool first; using (new System.Threading.Mutex(true, "CloudGaming-client", out first))
        {
            if (!first) { MessageBox.Show(AppInfo.Title + " sudah terbuka.", AppInfo.Title); return; }
            Application.Run(new ClientForm());
        }
    }
}
#else
static class Program
{
#if TEST
    public static bool IsAdmin { get { return true; } }
#else
    public static bool IsAdmin { get { using (var i = System.Security.Principal.WindowsIdentity.GetCurrent()) return new System.Security.Principal.WindowsPrincipal(i).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } }
#endif
    public static bool Elevate(IWin32Window o)
    {
        try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--host") { UseShellExecute = true, Verb = "runas" }); return true; }
        catch (Win32Exception) { if (o != null) Ui.Error(o, "Peran host butuh izin Administrator."); return false; }
    }
    // Lewat explorer supaya layar awal tidak mewarisi hak Administrator dari host
    public static void Home()
    {
#if TEST
        Process.Start("mono", Application.ExecutablePath);
#else
        Process.Start("explorer.exe", "\"" + Application.ExecutablePath + "\"");
#endif
    }
    [STAThread]
    static void Main(string[] a)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Ui.Init();
        Application.ThreadException += (s, e) => MessageBox.Show("Terjadi kesalahan: " + e.Exception.Message, AppInfo.Title);
        string mode = a.Length == 0 ? null : a[0] == "--host" ? "host" : a[0] == "--client" ? "client" : null;
        if (mode == null) { var h = new HomeForm(); Application.Run(h); mode = h.Choice; }
        if (mode == null) return;
        if (mode == "host" && !IsAdmin) { Elevate(null); return; }
        bool first; using (new System.Threading.Mutex(true, "CloudGaming-" + mode, out first))
        {
            if (!first) { MessageBox.Show(mode == "host" ? "Cloud Gaming sudah terbuka sebagai host." : "Cloud Gaming sudah terbuka untuk bermain.", "Cloud Gaming"); return; }
            Application.Run(mode == "host" ? (Form)new HostForm(Array.IndexOf(a, "--tray") >= 0) : new ClientForm());
        }
    }
}
#endif
