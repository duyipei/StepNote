using HtmlAgilityPack;
namespace StepNote;

/// <summary>Format detection, Markdown/HTML import and screenshot repair helpers.</summary>
static class Import
{
    static readonly Regex Languages = new(@"^(bash|sh|zsh|shell|cmd|powershell|pwsh|sql|python|javascript|typescript|js|ts|html|css|json|yaml|csharp|c\+\+|java|rust|go|xml|dockerfile|toml|ini|plaintext)$", RegexOptions.IgnoreCase);
    static readonly Regex ShellLine = new(@"^(?:[a-zA-Z_]\w*(?:\+)?=|[#$]\s|[|&;<>]|(?:\./|~/|/)\S+|(?:echo|printf|tr|grep|pgrep|awk|sed|tail|head|cat|cut|sort|uniq|find|xargs|ps|ss|ls|cd|pwd|env|export|unset|source|set|test|if|then|else|elif|fi|for|do|done|while|case|esac|exit|return|read|eval|exec|bash|sh|zsh|git|npm|npx|node|python3?|pip3?|docker|kubectl|curl|wget|sudo|mkdir|cp|mv|rm|chmod|touch|ssh|scp|systemctl|journalctl|which|whoami|date|sleep|tee|wc|tar|unzip|make|dotnet|cargo|go|java|conda|yarn|pnpm|lsblk|ip|netstat|kill|pkill|clear|code)(?:\s|$)|[\w.-]+\s+--?[\w]|[})])");

    public static bool IsShell(string lang) => lang.ToLowerInvariant() is "bash" or "sh" or "shell" or "zsh";

    public static string Lang(string s) => Languages.IsMatch(s.Trim()) ? s.Trim() : "";

    public static bool CodePair(Part a, Part b) => a.Kind is "text" or "head" or "step" && Lang(a.Text) != "" && b.Kind is "text" or "code" or "step" && b.Text.Length > 0 && (b.Kind == "code" || (!Regex.IsMatch(b.Text, @"^[\d第]") && Regex.IsMatch(b.Text, @"^\s*[a-zA-Z0-9$#_./>@{[(~-]")));

    static bool Continues(string lang, string prev, string raw)
    {
        var s = raw.Trim();
        if (s.Length == 0 || Lang(s) != "" || s.StartsWith("~~~") || s.StartsWith(new string((char)96, 3)) || Regex.IsMatch(s, @"^(?:#{1,6}\s+)?(?:第\s*[\d一二三四五六七八九十]+步|步骤|step\s*\d+|\d+[.、)）]|注意|提示|说明|备注)", RegexOptions.IgnoreCase)) return false;
        if (!IsShell(lang)) return false;
        var last = prev.TrimEnd();
        return ShellLine.IsMatch(s) || last.EndsWith("\\") || last.EndsWith("|") || last.EndsWith("&&");
    }

    // A missing closing fence is common when copying a rendered answer.
    public static void GroupCommands(List<Part> parts, Note? legacy = null)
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

    public static string RestoreFences(string input)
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

    public static List<Part> Auto(string input, bool remember = true)
    {
        var s = input.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = s.Split('\n');
        var parts = Parse(s);
        Classify(parts);
        if (remember && parts.Count > 0) parts[0].Raw = input;
        return parts;
    }

    public static void Classify(List<Part> parts)
    {
        bool bullet(Part p) => p.Kind == "text" && Regex.IsMatch(p.Text, @"^(?:[-+*•●▪◦☐✅☑]\s*|\[[ xX]\]\s+)");
        bool action(Part p) => p.Kind == "text" && !string.IsNullOrWhiteSpace(p.Text) && !char.IsWhiteSpace(p.Text[0]) && !p.Text.StartsWith("[图片]") && !Regex.IsMatch(p.Text, @"^(注意|提示|说明|备注|警告|例如|示例|⚠|💡)\s*[:：]?");
        GroupCommands(parts);
        if (parts.Any(p => p.ChildStep))
        {
            foreach (var p in parts)
            {
                if (p.Level > 0)
                {
                    if (p.Kind != "code") p.Kind = "step";
                    p.Level = 1;
                }
            }
            foreach (var p in parts.Where(p => p.Level == 0 && p.Kind == "text" && Regex.IsMatch(p.Text, @"^\s*[-+*•]\s+"))) p.Kind = "step";
            return;
        }
        if (parts.Any(p => p.Step)) return;
        if (parts.Count(p => p.Kind == "head") >= 2)
        {
            foreach (var p in parts.Where(p => p.Kind == "head")) p.Kind = "step";
        }
        else if (parts.Any(bullet))
        {
            foreach (var p in parts.Where(bullet)) p.Kind = "step";
        }
        else
        {
            foreach (var p in parts.Where(action)) p.Kind = "step";
        }
    }

    // Win32 screenshots may store BGRX pixels in a BGRA bitmap, with a zero reserved byte.
    public static BitmapSource FixBitmap(BitmapSource src, bool legacy = false)
    {
        if (src.Format != PixelFormats.Bgra32 && src.Format != PixelFormats.Pbgra32) return src;
        int stride = checked(src.PixelWidth * 4);
        var row = new byte[stride];
        bool varied = false; int first = -1;
        for (int y = 0; y < src.PixelHeight; y++)
        {
            src.CopyPixels(new Int32Rect(0, y, src.PixelWidth, 1), row, stride, 0);
            for (int i = 0; i < stride; i += 4)
            {
                if (row[i + 3] != 0) return src;
                if (legacy && !varied)
                {
                    int rgb = row[i] | (row[i + 1] << 8) | (row[i + 2] << 16);
                    if (first < 0) first = rgb;
                    varied = first != rgb;
                }
            }
        }
        if (legacy && !varied) return src;
        var pixels = new byte[checked(stride * src.PixelHeight)];
        src.CopyPixels(pixels, stride, 0);
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        var repaired = BitmapSource.Create(src.PixelWidth, src.PixelHeight, src.DpiX, src.DpiY, PixelFormats.Bgra32, null, pixels, stride);
        repaired.Freeze(); return repaired;
    }

    public static BitmapSource? ClipboardPicture(IDataObject data)
    {
        foreach (string format in new[] { "PNG", "image/png" })
        {
            try
            {
                if (!data.GetDataPresent(format, false)) continue;
                var raw = data.GetData(format, false);
                if (raw is BitmapSource bitmap) return bitmap;
                if (raw is byte[] bytes) { using var buf = new MemoryStream(bytes); return Decode(buf); }
                if (raw is Stream stream)
                {
                    if (stream.CanSeek) stream.Position = 0;
                    using var buf = new MemoryStream(); stream.CopyTo(buf); buf.Position = 0; return Decode(buf);
                }
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or COMException or FormatException) { }
        }
        return data.GetData(DataFormats.Bitmap) is BitmapSource bmp ? FixBitmap(bmp) : null;
    }

    public static BitmapImage Decode(Stream s)
    {
        var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit(); b.Freeze(); return b;
    }

    public static List<Part> Parse(string s)
    {
        var parts = new List<Part>(); var code = new List<string>(); bool fence = false; string lang = "";
        void Emit() { parts.Add(new(string.Join(Environment.NewLine, code), "code") { Language = lang }); code.Clear(); }
        foreach (var raw in s.Replace("\r", "").Split('\n'))
        {
            var t = raw.Trim();
            if (t.StartsWith("~~~") || t.StartsWith(new string((char)96, 3))) { if (fence) Emit(); else lang = t[3..].Trim(); fence = !fence; continue; }
            if (fence) { code.Add(raw); continue; }
            if (t == "") continue;
            var title = Regex.IsMatch(t, @"^#{1,6}\s");
            var label = Regex.Replace(t, @"^#{1,6}\s+", "").Replace("**", "");
            bool indented = raw.Length > raw.TrimStart().Length;
            bool numbered = Regex.IsMatch(label.TrimStart(), @"^(?:第\s*[零〇一二三四五六七八九十百\d]+\s*步|步骤\s*[一二三四五六七八九十\d]+|step\s*\d+(?!\d)|[（(]\d+[)）]|[一二三四五六七八九十]+[、．.]|[①-⑳]|\d+[、．)）]|\d+\.(?!\d))", RegexOptions.IgnoreCase);
            bool checkbox = Regex.IsMatch(label.TrimStart(), @"^[-*]\s+\[[ xX]\]");
            bool bulletLine = !numbered && !checkbox && Regex.IsMatch(label.TrimStart(), @"^(?:[-+*•]\s+|\[[ xX]\]\s+)");
            bool childBullet = bulletLine && (indented || Regex.IsMatch(raw, @"^\s{2,}"));
            bool child = (indented && numbered && !title) || childBullet;
            bool step = (numbered || title || bulletLine || checkbox) && (!indented || numbered || bulletLine || checkbox);
            parts.Add(new(step || title ? label : raw, step ? "step" : title ? "head" : "text") { Level = step && child ? 1 : 0 });
        }
        if (fence) Emit();
        return parts;
    }

    public static List<Part> Html(string html, Func<BitmapSource, Part> saveImage)
    {
        var doc = new HtmlDocument(); doc.LoadHtml(html);
        var a = new List<Part>(); var buf = new System.Text.StringBuilder();
        void Flush()
        {
            var s = buf.ToString().TrimEnd(); buf.Clear();
            if (s.Trim().Length > 0) a.AddRange(Parse(s));
        }
        void Walk(HtmlNode x, int depth)
        {
            string name = x.Name;
            if (name is "style" or "script" or "head" or "svg" or "button" || x.NodeType == HtmlNodeType.Comment) return;
            if (x.NodeType == HtmlNodeType.Text) { buf.Append(Regex.Replace(HtmlEntity.DeEntitize(x.InnerText), @"\s+", " ")); return; }
            if (name == "pre")
            {
                Flush(); var code = x.Descendants("code").FirstOrDefault() ?? x;
                var language = Regex.Match(code.GetAttributeValue("class", ""), @"language-([\w+#-]+)").Groups[1].Value;
                a.Add(new(HtmlEntity.DeEntitize(code.InnerText).TrimEnd('\n', '\r'), "code") { Language = language }); return;
            }
            if (name is "code" or "strong" or "b" or "em")
            {
                var mark = name == "code" ? "`" : name == "em" ? "*" : "**";
                buf.Append(mark + HtmlEntity.DeEntitize(x.InnerText) + mark); return;
            }
            if (name == "img")
            {
                Flush(); var src = x.GetAttributeValue("src", "");
                if (src.StartsWith("data:image/") && src.Contains(";base64,"))
                {
                    try { using var ms = new MemoryStream(Convert.FromBase64String(src.Split(',')[1])); a.Add(saveImage(Decode(ms))); return; } catch (FormatException) { }
                }
                a.Add(new("[图片] " + x.GetAttributeValue("alt", "") + " " + src)); return;
            }
            if (name == "li")
            {
                Flush();
                int itemDepth = 0; for (var anc = x.ParentNode; anc != null; anc = anc.ParentNode) if (anc.Name == "li") itemDepth++;
                var n = x.ParentNode.ChildNodes.TakeWhile(y => y != x).Count(y => y.Name == "li") + x.ParentNode.GetAttributeValue("start", 1);
                var li = new Part("", "step") { Level = Math.Min(1, itemDepth) };
                a.Add(li);
                foreach (var y in x.ChildNodes)
                {
                    if (y.Name is "ul" or "ol")
                    {
                        Flush();
                        foreach (var child in y.ChildNodes.Where(z => z.Name == "li")) Walk(child, depth + 1);
                        continue;
                    }
                    if (li.Text == "" && y.NodeType == HtmlNodeType.Text)
                    {
                        var text = Regex.Replace(HtmlEntity.DeEntitize(y.InnerText), @"\s+", " ").Trim();
                        if (text != "") { li.Text = text; continue; }
                    }
                    if (li.Text == "" && y.Name is "p" or "div" or "span" or "strong" or "b" or "em" or "code")
                    {
                        var text = Regex.Replace(HtmlEntity.DeEntitize(y.InnerText), @"\s+", " ").Trim();
                        if (text != "") { li.Text = text; continue; }
                    }
                    if (y.NodeType == HtmlNodeType.Text) continue;
                    Walk(y, depth + 1);
                }
                if (li.Text == "") a.Remove(li);
                else if (itemDepth == 0 && x.ParentNode.Name == "ul")
                {
                    var prefix = x.ParentNode.Name == "ol" ? n + ". " : "• ";
                    li.Text = prefix + li.Text;
                }
                Flush(); return;
            }
            if (name is "h1" or "h2" or "h3" or "h4") { Flush(); buf.Append("## "); }
            if (name == "br") { Flush(); return; }
            foreach (var y in x.ChildNodes) Walk(y, depth);
            if (name is "p" or "div" or "li" or "h1" or "h2" or "h3" or "h4" or "tr" or "blockquote") Flush();
            if (name == "td") buf.Append("  ");
        }
        var start = html.IndexOf("<", StringComparison.Ordinal);
        if (start > 0) doc.LoadHtml(html.Substring(start));
        Walk(doc.DocumentNode, 0); Flush(); return a;
    }
}
