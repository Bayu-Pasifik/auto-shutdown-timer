using System.Runtime.InteropServices;
using System.Text;

namespace AutoShutdownTimer.App.Services;

/// <summary>P/Invoke untuk menemukan jendela proses, memfokuskan, dan mengirim Ctrl+S.</summary>
internal static class NativeWindows
{
    private delegate bool EnumProc(IntPtr h, IntPtr l);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] private static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    private const uint GW_OWNER = 4;
    private const int SW_RESTORE = 9;

    public sealed record Win(IntPtr Handle, string Title, string ClassName);

    /// <summary>Jendela tingkat atas milik proses <paramref name="pid"/>. <paramref name="mainOnly"/> = hanya yang terlihat dan tanpa owner.</summary>
    public static List<Win> WindowsOf(int pid, bool mainOnly)
    {
        var list = new List<Win>();
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var p);
            if (p != (uint)pid || !IsWindowVisible(h)) return true;
            if (mainOnly && GetWindow(h, GW_OWNER) != IntPtr.Zero) return true;
            var title = Text(h);
            var cls = ClassOf(h);
            if (mainOnly && title.Length == 0) return true;
            list.Add(new Win(h, title, cls));
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static string Text(IntPtr h)
    {
        var sb = new StringBuilder(512);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string ClassOf(IntPtr h)
    {
        var sb = new StringBuilder(256);
        GetClassName(h, sb, sb.Capacity);
        return sb.ToString();
    }

    public static bool Exists(IntPtr h) => IsWindow(h);

    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] private static extern int GetDlgCtrlID(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, string l);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

    private const uint WM_SETTEXT = 0x000C;
    private const uint WM_COMMAND = 0x0111;

    /// <summary>Kontrol anak (rekursif) dengan ID dan kelas tertentu; IntPtr.Zero bila tidak ada.</summary>
    public static IntPtr FindChild(IntPtr parent, int ctrlId, string className)
    {
        var found = IntPtr.Zero;
        EnumChildWindows(parent, (h, _) =>
        {
            if (GetDlgCtrlID(h) == ctrlId && string.Equals(ClassOf(h), className, StringComparison.OrdinalIgnoreCase))
            {
                found = h;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static void SetText(IntPtr edit, string text) => SendMessage(edit, WM_SETTEXT, IntPtr.Zero, text);

    /// <summary>Menekan tombol dialog berdasarkan ID (1 = Simpan/OK, 2 = Batal).</summary>
    public static void PressDialogButton(IntPtr dialog, int id) => PostMessage(dialog, WM_COMMAND, new IntPtr(id), IntPtr.Zero);

    public static bool Focus(IntPtr h)
    {
        if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
        if (!SetForegroundWindow(h) || GetForegroundWindow() != h)
        {
            // Trik klasik: ketukan ALT mengizinkan SetForegroundWindow dari proses latar.
            keybd_event(0x12, 0, 0, UIntPtr.Zero);
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(h);
        }
        for (int i = 0; i < 10; i++)
        {
            if (GetForegroundWindow() == h) return true;
            Thread.Sleep(100);
        }
        return GetForegroundWindow() == h;
    }

    public static void CtrlS() => Chord(0x11 /* CTRL */, 0x53 /* S */);

    public static void CtrlA() => Chord(0x11, 0x41);

    public static void PressEnter()
    {
        var inputs = new[] { Key(0x0D, false), Key(0x0D, true) };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    /// <summary>Mengetik teks seperti pengguna (event Unicode), agar dialog menerima nama file lewat jalur normal.</summary>
    public static void TypeText(string text)
    {
        var inputs = new List<INPUT>();
        foreach (var ch in text)
        {
            inputs.Add(Unicode(ch, false));
            inputs.Add(Unicode(ch, true));
        }
        var arr = inputs.ToArray();
        SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
    }

    private static INPUT Unicode(char ch, bool up) => new()
    {
        type = 1,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = 0x4u | (up ? 2u : 0u) } },
    };

    private static void Chord(ushort modifier, ushort key)
    {
        var inputs = new[] { Key(modifier, false), Key(key, false), Key(key, true), Key(modifier, true) };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private static INPUT Key(ushort vk, bool up) => new()
    {
        type = 1,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? 2u : 0u } },
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint type; public InputUnion u; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public UIntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
}
