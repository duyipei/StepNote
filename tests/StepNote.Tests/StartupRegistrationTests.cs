using System;
using System.IO;
using Microsoft.Win32;
using Xunit;

namespace StepNote.Tests;

public sealed class StartupRegistrationTests : IDisposable
{
    const string ExePath = @"C:\Program Files\StepNote App\StepNote.exe";
    readonly string keyPath = @"Software\StepNote.Tests." + Guid.NewGuid().ToString("N");
    readonly RegistryKey key;

    public StartupRegistrationTests()
    {
        key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true)
            ?? throw new InvalidOperationException("无法创建测试注册表项。");
    }

    public void Dispose()
    {
        key.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
    }

    [Fact]
    public void SetEnabled_writes_quoted_command_with_tray_argument()
    {
        using var startup = new StartupRegistration(key, ExePath);

        Assert.False(startup.IsEnabled);
        startup.SetEnabled(true);

        Assert.Equal("\"C:\\Program Files\\StepNote App\\StepNote.exe\" --tray", key.GetValue(StartupRegistration.ValueName));
        Assert.True(startup.IsEnabled);

        startup.SetEnabled(false);
        Assert.False(startup.HasEntry);
    }

    [Fact]
    public void Repair_rewrites_entry_when_previous_target_is_missing()
    {
        key.SetValue(StartupRegistration.ValueName, "\"D:\\Old\\StepNote.exe\" --tray");
        using var startup = new StartupRegistration(key, ExePath);

        Assert.True(startup.RepairStaleEntry());
        Assert.True(startup.IsEnabled);
        Assert.Equal(startup.Command, key.GetValue(StartupRegistration.ValueName));
    }

    [Fact]
    public void Repair_leaves_entry_alone_when_previous_target_still_exists()
    {
        var current = Environment.ProcessPath!;
        Assert.True(File.Exists(current));
        var original = $"\"{current}\" --tray";
        key.SetValue(StartupRegistration.ValueName, original);
        using var startup = new StartupRegistration(key, ExePath);

        Assert.False(startup.RepairStaleEntry());
        Assert.Equal(original, key.GetValue(StartupRegistration.ValueName));
    }

    [Theory]
    [InlineData("\"C:\\Elsewhere\\StepNote.exe\" --tray")]
    [InlineData("\"C:\\Program Files\\StepNote App\\StepNote.exe\" --custom")]
    [InlineData("\"C:\\OtherApp.exe\" --tray")]
    public void Cleanup_preserves_other_commands(string command)
    {
        key.SetValue(StartupRegistration.ValueName, command);
        using var startup = new StartupRegistration(key, ExePath);
        startup.SetEnabled(false);
        Assert.Equal(command, key.GetValue(StartupRegistration.ValueName));
    }

    [Fact]
    public void Repair_and_enable_do_not_overwrite_a_foreign_registration()
    {
        const string foreign = "\"D:\\Old\\OtherApp.exe\" --tray";
        key.SetValue(StartupRegistration.ValueName, foreign);
        using var startup = new StartupRegistration(key, ExePath);
        Assert.False(startup.RepairStaleEntry());
        Assert.Throws<InvalidOperationException>(() => startup.SetEnabled(true));
        Assert.Equal(foreign, key.GetValue(StartupRegistration.ValueName));
    }

    [Theory]
    [InlineData(true, "--tray")]
    [InlineData(false, "--tray")]
    [InlineData(true, "--custom")]
    public void Legacy_shortcut_is_recognized_only_for_its_owner(bool sameCopy, string args)
    {
        var folder = Directory.CreateTempSubdirectory("StepNoteTest-");
        var link = Path.Combine(folder.FullName, "StepNote.lnk");
        var exe = Path.Combine(folder.FullName, "StepNote.exe");
        File.WriteAllBytes(exe, Array.Empty<byte>());
        try
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true)!)!;
            dynamic shortcut = shell.CreateShortcut(link);
            shortcut.TargetPath = exe;
            shortcut.Arguments = args;
            shortcut.Save();
            using var startup = new StartupRegistration(key, sameCopy ? exe : ExePath, folder.FullName);
            bool owned = sameCopy && args == "--tray";
            Assert.Equal(owned, startup.IsEnabled);
            if (owned)
            {
                startup.SetEnabled(true);
                Assert.Null(key.GetValue(StartupRegistration.ValueName));
                key.SetValue(StartupRegistration.ValueName, startup.Command);
            }
            if (!sameCopy)
            {
                Assert.Equal(exe, startup.OtherCopy());
                Assert.Throws<InvalidOperationException>(() => startup.SetEnabled(true));
            }
            startup.SetEnabled(false);
            Assert.Equal(!owned, File.Exists(link));
            Assert.Null(key.GetValue(StartupRegistration.ValueName));
        }
        finally
        {
            File.Delete(link);
            File.Delete(exe);
            folder.Delete();
        }
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\StepNote\\StepNote.exe\" --tray", "C:\\Program Files\\StepNote\\StepNote.exe")]
    [InlineData("C:\\Tools\\StepNote.exe --tray", "C:\\Tools\\StepNote.exe")]
    [InlineData("\"C:\\StepNote.exe\"", "C:\\StepNote.exe")]
    [InlineData("C:\\StepNote.exe", "C:\\StepNote.exe")]
    [InlineData("", null)]
    public void ParseExecutablePath_reads_quoted_and_unquoted_commands(string command, string? expected)
    {
        Assert.Equal(expected, StartupRegistration.ParseExecutablePath(command));
    }
}
