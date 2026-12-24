// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Caps Lock + 1..0,-,= menjadi F1..F12. Untuk laptop yang baris F-nya mengirim tombol media.
class FMap
{
    const uint Caps = 0x3A; bool caps, used; readonly HashSet<uint> held = new HashSet<uint>();
    public Action<int, bool> F = (n, down) => { }; public Action TapCaps = () => { };
    // true = tombol asli ditelan. scan = scancode fisik, jadi tidak tergantung tata letak keyboard
    public bool Key(uint scan, bool down, bool active)
    {
        if (scan == Caps)
        {
            if (down) { if (!active && !caps) return false; if (!caps) { caps = true; used = false; } return true; }
            if (!caps) return false; caps = false; if (!used) TapCaps(); return true;
        }
        if (scan < 0x02 || scan > 0x0D) return false;
        int n = (int)scan - 1;
        if (down && (held.Contains(scan) || (caps && active))) { used = true; held.Add(scan); F(n, true); return true; }
        if (!down && held.Remove(scan)) { F(n, false); return true; }
        return false;
    }
    public void Release() { foreach (var s in held) F((int)s - 1, false); held.Clear(); caps = false; }
}

// Aktif hanya selama sesi bermain, dan hanya saat jendela Moonlight di depan
class FHook : IDisposable
{
    delegate IntPtr Proc(int code, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct KB { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KI { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MI { public int x, y; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct U { [FieldOffset(0)] public MI m; [FieldOffset(0)] public KI k; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public U u; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

    public static int InputSize { get { return Marshal.SizeOf(typeof(INPUT)); } }
    readonly FMap map = new FMap(); readonly int pid; Proc keep; IntPtr hook; ApplicationContext ctx; readonly Thread t;
    public FHook(int processId)
    {
        pid = processId; map.F = (n, d) => Send((ushort)(0x6F + n), (ushort)(n <= 10 ? 0x3A + n : 0x4C + n), d); map.TapCaps = () => { Send(0x14, 0x3A, true); Send(0x14, 0x3A, false); };
        ctx = new ApplicationContext();
        // Thread sendiri supaya ketikan tidak tertahan oleh tampilan aplikasi
        t = new Thread(() =>
        {
            try { keep = Hook; hook = SetWindowsHookEx(13, keep, GetModuleHandle(null), 0); if (hook != IntPtr.Zero) { Application.Run(ctx); UnhookWindowsHookEx(hook); map.Release(); } } catch { }
        }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static void Send(ushort vk, ushort scan, bool down)
    { var i = new INPUT { type = 1 }; i.u.k = new KI { vk = vk, scan = scan, flags = down ? 0u : 2u }; SendInput(1, new[] { i }, InputSize); }
    IntPtr Hook(int c, IntPtr w, IntPtr l)
    {
        if (c == 0)
        {
            var k = (KB)Marshal.PtrToStructure(l, typeof(KB));
            if ((k.flags & 0x10) == 0 && (k.flags & 1) == 0) // abaikan tombol buatan sendiri dan tombol extended
            { uint p; GetWindowThreadProcessId(GetForegroundWindow(), out p); if (map.Key(k.scan, (k.flags & 0x80) == 0, p == pid)) return (IntPtr)1; }
        }
        return CallNextHookEx(hook, c, w, l);
    }
    public void Dispose() { try { ctx.ExitThread(); } catch { } }
}
