using System.Net.Http;
using System.Text.Json;
namespace StepNote;

sealed record ReleaseInfo(Version Version, string Tag, string Url);

/// <summary>Checks GitHub Releases for a newer StepNote version. Only runs when the user asks.</summary>
static class UpdateChecker
{
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static string LatestApiUrl => $"https://api.github.com/repos/{AppInfo.Repository}/releases/latest";

    public static Version ParseTag(string tag)
    {
        var text = tag.Trim().TrimStart('v', 'V');
        var suffix = text.IndexOfAny(new[] { '-', '+' });
        if (suffix >= 0) text = text[..suffix];
        if (!Version.TryParse(text, out var version)) throw new FormatException("无法解析版本号：" + tag);
        return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
    }

    public static bool IsNewer(Version current, Version latest) => latest > current;

    public static async System.Threading.Tasks.Task<ReleaseInfo> FetchLatestAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestApiUrl);
        request.Headers.UserAgent.ParseAdd("StepNote/" + AppInfo.DisplayVersion);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tag_name", out var tagElement) || tagElement.ValueKind != JsonValueKind.String)
            throw new FormatException("发布信息缺少版本号。");
        var tag = tagElement.GetString() ?? "";
        var url = root.TryGetProperty("html_url", out var link) && link.ValueKind == JsonValueKind.String ? link.GetString() : null;
        return new ReleaseInfo(ParseTag(tag), tag, string.IsNullOrWhiteSpace(url) ? AppInfo.LatestReleaseUrl : url!);
    }
}
