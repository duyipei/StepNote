using System.Text.Json;
using System.Text.Json.Serialization;
namespace StepNote;

public sealed class AiOptions
{
    public bool Enabled { get; set; }
    public bool AutoPaste { get; set; }
    public bool Expand { get; set; }
    public string ActiveId { get; set; } = "";
    public List<AiProfile> Profiles { get; set; } = new();
    [JsonIgnore] public AiProfile? Active => Profiles.FirstOrDefault(p => p.Id == ActiveId);
}

public sealed record AiProfile(string Id, string Name, string Provider, string Address, string Model)
{
    public const string Messages = "Anthropic 兼容";
    public const string Custom = "OpenAI 兼容";
    public const string Qwen = "通义千问";
    public static readonly Dictionary<string, (string Address, string[] Models)> Presets = new()
    {
        ["DeepSeek"] = ("https://api.deepseek.com", ["deepseek-flash", "deepseek-v4-pro"]),
        ["OpenAI"] = ("https://api.openai.com/v1", ["gpt-4.1-mini", "gpt-4.1", "gpt-4o-mini"]),
        [Qwen] = ("https://dashscope.aliyuncs.com/compatible-mode/v1", ["qwen-plus", "qwen-flash", "qwen-max"]),
        [Custom] = ("", []),
        [Messages] = ("", ["deepseek-flash", "deepseek-v4-pro"])
    };

    public Uri Endpoint()
    {
        if (!Presets.TryGetValue(Provider, out var preset) || string.IsNullOrWhiteSpace(Model)
            || Model.Length > 160 || Model.Any(char.IsControl))
            throw new AiException("请选择服务并填写模型名称。");
        if (Provider is "DeepSeek" or "OpenAI" && Address != preset.Address)
            throw new AiException("预设服务地址不匹配，请重新配置。");
        if (!Uri.TryCreate(Address.TrimEnd('/'), UriKind.Absolute, out var uri) ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
            throw new AiException("请填写 HTTPS 接口地址，不含密钥、查询参数或片段。仅本机允许 HTTP。");
        string url = uri.AbsoluteUri.TrimEnd('/');
        string suffix = Provider == Messages ? "/messages" : "/chat/completions";
        if (!url.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            if (uri.AbsolutePath == "/") url += Provider == "DeepSeek" ? "" : "/v1";
            url += suffix;
        }
        return new Uri(url);
    }
}

public sealed class ChecklistVersion
{
    public string Title { get; set; } = "";
    public List<Part> Rows { get; set; } = new();
    public int Index { get; set; }
    public double Offset { get; set; }
    public bool Finished { get; set; }
    public int ChildIndex { get; set; }
    public static ChecklistVersion Capture(Note n) => new()
    {
        Title = n.Title, Rows = n.Rows.Select(p => p.Clone(true)).ToList(),
        Index = n.Index, Offset = n.Offset, Finished = n.Finished, ChildIndex = n.ChildIndex
    };

    public void Restore(Note n)
    {
        n.Title = Title; n.Rows = Rows; n.Index = Index; n.Offset = Offset;
        n.Finished = Finished; n.ChildIndex = ChildIndex;
        n.BeforeParagraph = n.ProseIndex = 0; n.OtherOffset = 0;
        n.Previous = null;
    }
}

sealed class AiException(string message) : Exception(message);
sealed record AiInput(string Text, bool Expand, bool Refine = false, string Supplement = "", string? Context = null)
{
    public static AiInput Sample => new("1. 准备会议\n  - 确认时间\n  - 预订会议室\n2. 发送邀请", false);

    public static AiInput ForStep(Note note, Part step, string extra, bool expand, bool includeList)
    {
        var context = includeList ? string.Join("\n", note.Rows.Where(r => r.Step)
            .Select(r => (r.ChildStep ? "  - " : "- ") + r.Text)) : null;
        return new(step.Text, expand, true, extra, context);
    }
}

static class AiSteps
{
    public static bool AutoEligible(AiOptions ai, Note n, bool body, string text, bool? draftOptIn = null) =>
        ai.Enabled && (draftOptIn ?? ai.AutoPaste) && ai.Active != null && body && n.Type == "草稿" && !n.Paragraph &&
        n.Blank && n.Rows.Count == 1 && n.Rows[0].Step && n.AiOriginal == null && !string.IsNullOrWhiteSpace(text);

    public static List<Part> Parse(string json, bool refine)
    {
        json = json.Trim();
        if (json.StartsWith("```") && json.EndsWith("```") && json.IndexOf('\n') is int i && i >= 0 && i < json.Length - 4)
            json = json[(i + 1)..^3];
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 10 });
        var result = new List<Part>();
        void Add(JsonElement value, int level)
        {
            if (value.ValueKind != JsonValueKind.String || value.GetString()?.Trim() is not { Length: > 0 and <= 4000 } text ||
                text.Contains('\0') || result.Count >= 300) throw Invalid();
            result.Add(new Part(text, "step") { Level = level });
        }
        void Children(JsonElement group)
        {
            if (!group.TryGetProperty("children", out var children) || children.ValueKind != JsonValueKind.Array) throw Invalid();
            foreach (var child in children.EnumerateArray()) Add(child, 1);
        }
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw Invalid();
        if (refine) Children(root);
        else
        {
            if (!root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array) throw Invalid();
            foreach (var main in steps.EnumerateArray())
            {
                if (main.ValueKind != JsonValueKind.Object || !main.TryGetProperty("text", out var text)) throw Invalid();
                Add(text, 0);
                Children(main);
            }
        }
        if (result.Count == 0) throw Invalid();
        return result;
    }

    public static AiException Invalid() => new("返回的步骤为空、格式有误或不完整，请重试或更换模型。");

    public static List<Part> Unique(Note n, Part parent, IEnumerable<Part> suggestions)
    {
        var index = n.Rows.IndexOf(parent);
        if (index < 0 || !parent.TopStep) return new();
        var existing = n.Rows.Skip(index + 1).TakeWhile(p => !p.TopStep)
            .Where(p => p.ChildStep).Select(p => p.Text.Trim()).ToHashSet(StringComparer.Ordinal);
        return suggestions.Where(p => p.ChildStep && existing.Add(p.Text.Trim())).ToList();
    }

    public static void Replace(Note n, string original, List<Part> rows, bool backup)
    {
        if (backup) n.Previous = ChecklistVersion.Capture(n);
        n.AiOriginal = original;
        n.Rows = rows;
        n.Finished = false;
        n.Index = n.ChildIndex = n.ProseIndex = n.BeforeParagraph = 0;
        n.Offset = n.OtherOffset = 0;
    }
}
