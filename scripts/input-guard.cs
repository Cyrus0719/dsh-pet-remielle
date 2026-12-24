// Compiled by the existing Windows watcher. No global hooks or synthetic input.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

public sealed class PetInputGuard {
    const int Style = -16, SystemMenu = 0x80000, Caption = 0xC00000;
    const uint MenuFlags = 0xC; // GUI_INMENUMODE | GUI_SYSTEMMENUMODE
    const uint CancelMode = 0x1F, AbortIfHung = 2;
    [StructLayout(LayoutKind.Sequential)]
    struct Gui {
        public int Size;
        public uint Flags;
        public IntPtr Active, Focus, Capture, Menu, Move, Caret;
        public int Left, Top, Right, Bottom;
    }
    delegate bool WindowCallback(IntPtr h, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback cb, IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid, ref Gui info);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder text, int n);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder text, int n);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr result);

    readonly string binary;
    IntPtr target;
    int processId;
    bool pending;
    public PetInputGuard(string path) { binary = path; }

    bool Find(IntPtr h, IntPtr unused) {
        var text = new StringBuilder(80);
        GetClassName(h, text, text.Capacity);
        if (text.ToString() != "Neutralinojs_webview") return true;
        GetWindowText(h, text, text.Capacity);
        if (text.ToString() != "desktop-pet") return true;
        int pid;
        if (GetWindowThreadProcessId(h, out pid) == 0) return true;
        try {
            using (var proc = Process.GetProcessById(pid)) {
                if (!String.Equals(proc.MainModule.FileName, binary, StringComparison.OrdinalIgnoreCase)) return true;
            }
        } catch (Exception) { return true; } // exited or inaccessible
        target = h;
        processId = pid;
        return false;
    }

    public static bool Stuck(uint flags, IntPtr h, IntPtr menu, IntPtr capture, bool buttonDown) {
        return h != IntPtr.Zero && menu == h && capture == h && (flags & MenuFlags) == MenuFlags && !buttonDown;
    }

    public string Tick() {
        int pid;
        if (target == IntPtr.Zero || GetWindowThreadProcessId(target, out pid) == 0 || pid != processId) {
            target = IntPtr.Zero;
            pending = false;
            EnumWindows(Find, IntPtr.Zero);
            if (target == IntPtr.Zero) return null;
        }
        uint tid = GetWindowThreadProcessId(target, out pid);
        if (tid == 0 || pid != processId) return null;
        var gui = new Gui { Size = Marshal.SizeOf(typeof(Gui)) };
        if (!GetGUIThreadInfo(tid, ref gui)) { pending = false; return null; }
        // Never interrupt a drag, a normal popup, or a different window's menu.
        if ((gui.Flags & MenuFlags) != 0) {
            bool down = GetAsyncKeyState(1) < 0 || GetAsyncKeyState(2) < 0 || GetAsyncKeyState(4) < 0 ||
                        GetAsyncKeyState(5) < 0 || GetAsyncKeyState(6) < 0;
            bool cancel = pending;
            pending = Stuck(gui.Flags, target, gui.Menu, gui.Capture, down);
            if (cancel && pending && GetWindowThreadProcessId(target, out pid) == tid && pid == processId) {
                pending = false;
                IntPtr result;
                return SendMessageTimeoutW(target, CancelMode, IntPtr.Zero, IntPtr.Zero,
                    AbortIfHung, 250, out result) != IntPtr.Zero ? "cancelled" : "timeout";
            }
            return null;
        }
        pending = false;
        // Neutralino's borderless window can still carry WS_SYSMENU.
        // The custom WebView context menu does not use this style.
        int style = GetWindowLongW(target, Style);
        if ((style & (Caption | SystemMenu)) == SystemMenu && gui.Capture == IntPtr.Zero &&
            GetWindowThreadProcessId(target, out pid) == tid && pid == processId) {
            SetWindowLongW(target, Style, style & ~SystemMenu);
            return (GetWindowLongW(target, Style) & SystemMenu) == 0 ? "protected" : "style-failed";
        }
        return null;
    }
}
