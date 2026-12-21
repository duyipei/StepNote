namespace StepNote;
partial class PanelWindow
{
    static readonly Regex ShellLine = new(@"^(?:[a-zA-Z_]\w*(?:\+)?=|[#$]\s|[|&;<>]|(?:\./|~/|/)\S+|(?:echo|printf|tr|grep|pgrep|awk|sed|tail|head|cat|cut|sort|uniq|find|xargs|ps|ss|ls|cd|pwd|env|export|unset|source|set|test|if|then|else|elif|fi|for|do|done|while|case|esac|exit|return|read|eval|exec|bash|sh|zsh|git|npm|npx|node|python3?|pip3?|docker|kubectl|curl|wget|sudo|mkdir|cp|mv|rm|chmod|touch|ssh|scp|systemctl|journalctl|which|whoami|date|sleep|tee|wc|tar|unzip|make|dotnet|cargo|go|java|conda|yarn|pnpm|lsblk|ip|netstat|kill|pkill|clear|code)(?:\s|$)|[\w.-]+\s+--?[\w]|[})])");
    static bool IsShell(string lang) => lang.ToLowerInvariant() is "bash" or "sh" or "shell" or "zsh";
    static bool Continues(string lang, string prev, string raw)
    {
        var s = raw.Trim();
        if (s.Length == 0 || Lang(s) != "" || s.StartsWith("~~~") || s.StartsWith(new string((char)96, 3)) || Regex.IsMatch(s, @"^(?:#{1,6}\s+)?(?:第\s*[\d一二三四五六七八九十]+步|步骤|step\s*\d+|\d+[.、)）]|注意|提示|说明|备注)", RegexOptions.IgnoreCase)) return false;
        if (!IsShell(lang)) return false;
        var last = prev.TrimEnd();
        return ShellLine.IsMatch(s) || last.EndsWith("\\") || last.EndsWith("|") || last.EndsWith("&&");
    }
    // A missing closing fence is common when copying a rendered answer.
    internal static void GroupCommands(List<Part> parts, Note? legacy = null)
    {
        for (int i = 0; i + 1 < parts.Count; i++)
        {
            var label = parts[i]; var first = parts[i + 1];
            if (!CodePair(label, first) || label.Step || first.Step || first.Kind == "code" && legacy != null) continue;
            var lang = label.Text.Trim(); int end = i + 2;
            if (first.Kind != "code")
            {
                while (end < parts.Count && parts[end].Kind == "text" && Continues(lang, parts[end - 1].Text, parts[end].Text)) end++;
            }
            if (legacy != null && end == i + 2) continue;
            string content = string.Join(Environment.NewLine, parts.Skip(i + 1).Take(end - i - 1).Select(x => x.Text));
            if (legacy != null)
            {
                if (legacy.Index >= end) legacy.Index -= end - i - 1;
                else if (legacy.Index > i) legacy.Index = i;
            }
            var block = new Part(content, "code") { Language = lang, Raw = label.Raw ?? lang + "\n" + content };
            parts.RemoveRange(i, end - i); parts.Insert(i, block);
        }
    }
    static string RestoreFences(string input)
    {
        var lines = input.Split('\n'); string? fence = null;
        for (int i = 0; i < lines.Length; i++)
        {
            string t = lines[i].TrimStart();
            if (fence != null) { if (t.StartsWith(fence)) fence = null; continue; }
            if (t.StartsWith("~~~") || t.StartsWith(new string((char)96, 3))) { fence = t[..3]; continue; }
            var lang = Lang(t); if (lang == "") continue;
            int j = i + 1; while (j < lines.Length && lines[j].Trim() == "") j++;
            if (j >= lines.Length || !CodePair(new Part(lang), new Part(lines[j])) || lines[j].TrimStart().StartsWith("~~~")) continue;
            int last = j;
            while (last + 1 < lines.Length)
            {
                int next = last + 1;
                while (next < lines.Length && lines[next].Trim() == "") next++;
                if (next == lines.Length || !Continues(lang, lines[last], lines[next])) break;
                last = next;
            }
            lines[i] = "~~~" + lang; lines[last] += "\n~~~"; i = last;
        }
        return string.Join("\n", lines);
    }
}
