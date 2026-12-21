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
