using Microsoft.Win32;
namespace StepNote;

/// <summary>
/// Per-user logon launch via HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
/// No administrator rights are required; the entry starts the app hidden with --tray.
/// </summary>
sealed class StartupRegistration : IDisposable
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "StepNote";
    public const string TrayArgument = "--tray";
    readonly RegistryKey key;

    public string ExecutablePath { get; }
    public string Command => $"\"{ExecutablePath}\" {TrayArgument}";

    public StartupRegistration(RegistryKey runKey, string executablePath)
    {
        key = runKey ?? throw new ArgumentNullException(nameof(runKey));
        ExecutablePath = Path.GetFullPath(executablePath);
    }

    public static StartupRegistration ForCurrentUser()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前程序路径。");
        var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开登录启动注册表项。");
        return new StartupRegistration(runKey, exe);
    }

    public bool HasEntry => key.GetValue(ValueName) is string value && value.Length > 0;

    public bool IsEnabled => key.GetValue(ValueName) is string value && string.Equals(value, Command, StringComparison.OrdinalIgnoreCase);

    public void SetEnabled(bool enabled)
    {
        if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
        else if (key.GetValue(ValueName) != null) key.DeleteValue(ValueName, false);
    }

    /// <summary>
    /// Extracts the executable path from a Run-key command. The written form is always quoted,
    /// but older or hand-edited entries may omit quotes around paths without spaces.
    /// </summary>
    internal static string? ParseExecutablePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var text = command.Trim();
        if (text[0] == '"')
        {
            var end = text.IndexOf('"', 1);
            return end > 1 ? text[1..end] : null;
        }
        var exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe > 0) return text[..(exe + 4)].Trim();
        var space = text.IndexOf(' ');
        return space > 0 ? text[..space] : text;
    }

    /// <summary>
    /// Rewrites an existing entry after the executable moved. Returns true when it repaired the entry.
    /// A still-existing target is left alone so launching another copy (for example a portable build)
    /// cannot silently take over the installed copy's autostart entry.
    /// </summary>
    public bool RepairStaleEntry()
    {
        if (key.GetValue(ValueName) is not string value) return false;
        if (string.Equals(value, Command, StringComparison.OrdinalIgnoreCase)) return false;
        var previous = ParseExecutablePath(value);
        if (previous != null && File.Exists(previous)) return false;
        key.SetValue(ValueName, Command, RegistryValueKind.String);
        return true;
    }

    public void Dispose() => key.Dispose();
}
