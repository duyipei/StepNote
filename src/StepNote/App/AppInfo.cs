using System.Reflection;
namespace StepNote;

/// <summary>Build metadata shared by the UI and update checks.</summary>
static class AppInfo
{
    public const string Repository = "shark6438/StepNote";
    public const string ReleasesUrl = "https://github.com/" + Repository + "/releases";
    public const string LatestReleaseUrl = ReleasesUrl + "/latest";

    public static Version Version
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
            return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
        }
    }

    public static string DisplayVersion => $"{Version.Major}.{Version.Minor}.{Version.Build}";
}
