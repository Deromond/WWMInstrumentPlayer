using System.Runtime.InteropServices;
namespace WWMInstrumentPlayer.WinForms;

internal static class GameWindow
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? cls, string title);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int mode);
    public static IntPtr Find() => FindWindow(null, "Where Winds Meet");
    public static void Focus(IntPtr window)
    {
        if (IsIconic(window)) ShowWindow(window, 9);
        SetForegroundWindow(window);
    }
    public static void Check(IntPtr window)
    {
        if (window == IntPtr.Zero || GetForegroundWindow() != window)
            throw new InvalidOperationException("Stopped: game is not in focus.");
    }
}

internal static class KeyInjection
{
    // INPUT includes a MOUSEINPUT-sized union, even for keyboard events.
    [StructLayout(LayoutKind.Sequential)]
    private struct Mouse { public int X,Y; public uint Data,Flags,Time; public nuint Extra; }
    [StructLayout(LayoutKind.Explicit)]
    private struct Union
    {
        [FieldOffset(0)] public Mouse Mouse;
        [FieldOffset(2)] public ushort Scan;
        [FieldOffset(4)] public uint Flags;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public Union Data;
        public static Input Key(ushort scan, bool up) =>
            new() { Type = 1, Data = new Union { Scan = scan, Flags = up ? 10u : 8u } };
    }
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] events, int size);
    public static void Tap(IntPtr window, KeyCombo combo, int hold)
    {
        const string keys = "qwertyu.asdfghj.zxcvbnm";
        int index = keys.IndexOf(combo.Key);
        if (index < 0 || combo.Key == ".") throw new InvalidOperationException("Unknown key.");
        ushort scan = (ushort)(new[] {16,30,44}[index / 8] + index % 8);
        ushort[] codes = combo.Shift ? [42, scan] : combo.Ctrl ? [29, scan] : [scan];
        var down = codes.Select(c => Input.Key(c, false)).ToArray();
        var up = codes.Reverse().Select(c => Input.Key(c, true)).ToArray();
        int size = Marshal.SizeOf<Input>();
        GameWindow.Check(window);
        uint sent = SendInput((uint)down.Length, down, size);
        try
        {
            if (sent != down.Length) throw new InvalidOperationException("Keyboard input rejected.");
            Thread.Sleep(hold);
        }
        finally
        {
            if (sent > 0 && SendInput(sent, up[(up.Length-(int)sent)..], size) != sent)
                throw new InvalidOperationException("Key release failed. Check Shift and Ctrl.");
        }
    }
}
