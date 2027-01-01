namespace StepNote;

/// <summary>Single place for the directories the app reads and writes.</summary>
static class AppPaths
{
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StepNote");

    /// <summary>An open deadline feed shared with Windows Calendar, rewritten on every deadline change.</summary>
    public static string RemindersCalendar => Path.Combine(_data, "StepNote-截止日期.ics");

    static string _data = DataDirectory;

    /// <summary>Verification runs keep their calendar feed inside the throwaway data folder.</summary>
    public static void Use(string directory) => _data = directory;

    public static string VerificationDataDirectory() => Path.Combine(Environment.CurrentDirectory, "verification-data", Guid.NewGuid().ToString("N"));
}
