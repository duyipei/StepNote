using System.Runtime.InteropServices;
namespace StepNote;

static class Native
{
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr w, int id, uint mod, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr w, int id);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int Get(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] public static extern int Set(IntPtr h, int i, int value);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
    public static uint ActivateId = RegisterWindowMessage("StepNote.Restore.938712");
}
