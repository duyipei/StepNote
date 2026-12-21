namespace StepNote;

/// <summary>Single place for the directories the app reads and writes.</summary>
static class AppPaths
{
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StepNote");

    public static string VerificationDataDirectory() => Path.Combine(Environment.CurrentDirectory, "verification-data", Guid.NewGuid().ToString("N"));
}
