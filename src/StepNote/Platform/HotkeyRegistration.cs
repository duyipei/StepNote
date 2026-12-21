namespace StepNote;

/// <summary>Owns the two global hotkeys bound to the panel window.</summary>
sealed class HotkeyRegistration
{
    public const int ShowId = 1;
    public const int PassId = 2;
    readonly IntPtr hwnd;
    readonly bool testMode;

    public bool ShowRegistered { get; private set; }
    public bool PassRegistered { get; private set; }

    public HotkeyRegistration(IntPtr hwnd, bool testMode)
    {
        this.hwnd = hwnd;
        this.testMode = testMode;
    }

    public void Bind(string showKey, string passKey)
    {
        Native.UnregisterHotKey(hwnd, ShowId);
        Native.UnregisterHotKey(hwnd, PassId);
        uint mod = testMode ? 0x4007u : 0x4001u;
        ShowRegistered = Native.RegisterHotKey(hwnd, ShowId, mod, testMode ? 0x86u : showKey[0]);
        PassRegistered = Native.RegisterHotKey(hwnd, PassId, mod, testMode ? 0x87u : passKey[0]);
    }

    public void Unregister()
    {
        Native.UnregisterHotKey(hwnd, ShowId);
        Native.UnregisterHotKey(hwnd, PassId);
        ShowRegistered = PassRegistered = false;
    }
}
