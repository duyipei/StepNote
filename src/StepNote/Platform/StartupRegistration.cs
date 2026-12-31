using Microsoft.Win32;
namespace StepNote;

/// <summary>
/// New registrations use HKCU Run. Also recognize the legacy Startup folder shortcut.
/// </summary>
sealed class StartupRegistration : IDisposable
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "StepNote";
    public const string TrayArgument = "--tray";
    readonly RegistryKey key;
    readonly string? shortcut;

    public string ExecutablePath { get; }
    public string Command => $"\"{ExecutablePath}\" {TrayArgument}";

    public StartupRegistration(RegistryKey runKey, string executablePath, string? startupFolder = null)
    {
        key = runKey ?? throw new ArgumentNullException(nameof(runKey));
        ExecutablePath = Path.GetFullPath(executablePath);
        if (!string.IsNullOrEmpty(startupFolder)) shortcut = Path.Combine(startupFolder, "StepNote.lnk");
    }

    public static StartupRegistration ForCurrentUser()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前程序路径。");
        var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开登录启动注册表项。");
        return new StartupRegistration(runKey, exe, Environment.GetFolderPath(Environment.SpecialFolder.Startup));
    }

    public bool HasEntry => key.GetValue(ValueName) is string { Length: > 0 } || ShortcutTarget() != null;

    bool Owns(string? path) => string.Equals(path, ExecutablePath, StringComparison.OrdinalIgnoreCase);
    bool OwnsRun => key.GetValue(ValueName) is string value && string.Equals(value.Trim(), Command, StringComparison.OrdinalIgnoreCase);
    public bool IsEnabled => OwnsRun || Owns(ShortcutTarget());

    // Never treat a same-named shortcut to an unrelated command as ours.
    string? ShortcutTarget()
    {
        if (shortcut == null || !File.Exists(shortcut)) return null;
        object? shell = null, link = null;
        try
        {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true)!)!;
            link = ((dynamic)shell).CreateShortcut(shortcut);
            string path = ((dynamic)link).TargetPath;
            string args = ((dynamic)link).Arguments;
            return string.Equals(args.Trim(), TrayArgument, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Path.GetFileName(path), "StepNote.exe", StringComparison.OrdinalIgnoreCase)
                ? path : null;
        }
        catch (Exception ex) when (ex is COMException or TypeLoadException or MemberAccessException)
        {
            throw new InvalidOperationException("无法读取登录启动快捷方式。", ex);
        }
        finally
        {
            if (link != null && Marshal.IsComObject(link)) Marshal.ReleaseComObject(link);
            if (shell != null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
        }
    }

    public string? OtherCopy()
    {
        var path = ParseExecutablePath(key.GetValue(ValueName) as string);
        if (!Owns(path) && File.Exists(path) && string.Equals(Path.GetFileName(path), "StepNote.exe", StringComparison.OrdinalIgnoreCase))
            return path;
        path = ShortcutTarget();
        return !Owns(path) && File.Exists(path) ? path : null;
    }

    public void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            if (OwnsRun) key.DeleteValue(ValueName, false);
            if (Owns(ShortcutTarget())) File.Delete(shortcut!);
            return;
        }
        if (IsEnabled) return;
        if (OtherCopy() is string other)
            throw new InvalidOperationException("另一份 StepNote 已配置自启，请先从该副本关闭自启。\n" + other);
        if (key.GetValue(ValueName) != null && !StaleRun())
            throw new InvalidOperationException("存在其他同名启动项，未覆盖。");
        if (Command.Length > 260) throw new InvalidOperationException("程序路径过长，请安装到更短的路径。");
        key.SetValue(ValueName, Command, RegistryValueKind.String);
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

    // Repair only a missing target with the exact format written by StepNote.
    bool StaleRun()
    {
        if (key.GetValue(ValueName) is not string value) return false;
        var previous = ParseExecutablePath(value);
        return previous != null && !Owns(previous) && Path.IsPathFullyQualified(previous)
            && string.Equals(Path.GetFileName(previous), "StepNote.exe", StringComparison.OrdinalIgnoreCase)
            && string.Equals(value.Trim(), $"\"{previous}\" {TrayArgument}", StringComparison.OrdinalIgnoreCase)
            && !File.Exists(previous);
    }

    public bool RepairStaleEntry()
    {
        if (!StaleRun() || ShortcutTarget() != null || Command.Length > 260) return false;
        key.SetValue(ValueName, Command, RegistryValueKind.String);
        return true;
    }

    public void Dispose() => key.Dispose();
}
