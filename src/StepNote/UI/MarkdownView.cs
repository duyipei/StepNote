using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Windows.Documents;
using MdBlock = Markdig.Syntax.Block;
using MdInline = Markdig.Syntax.Inlines.Inline;
namespace StepNote;
partial class PanelWindow
{
    static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().UseEmphasisExtras().Build();
    static readonly FontFamily Mono = new("Cascadia Mono, Consolas, Noto Sans SC, Microsoft YaHei UI");
    static string CodeLanguage(Part p) => p.Language.Length > 0 ? p.Language : "code";
    static void Inlines(InlineCollection target, ContainerInline? source)
    {
        if (source == null) return;
        foreach (MdInline x in source)
        {
            switch (x)
            {
                case LiteralInline l: target.Add(new Run(l.Content.ToString())); break;
                case CodeInline c: target.Add(new Run(c.Content) { FontFamily = Mono, Background = Tint, Foreground = Strong }); break;
                case LineBreakInline: target.Add(new LineBreak()); break;
                case EmphasisInline e:
                    var span = new Span();
                    if (e.DelimiterChar == '~') span.TextDecorations = TextDecorations.Strikethrough;
                    else if (e.DelimiterCount >= 2) span.FontWeight = FontWeights.Bold;
                    else span.FontStyle = FontStyles.Italic;
                    Inlines(span.Inlines, e); target.Add(span); break;
                case LinkInline link:
                    var label = new Span { Foreground = Accent, TextDecorations = TextDecorations.Underline, ToolTip = link.Url };
                    Inlines(label.Inlines, link); target.Add(label); break;
                case ContainerInline group: Inlines(target, group); break;
                default: target.Add(new Run(x.ToString())); break;
            }
        }
    }
    static Border CodeCard(string language, string text, UIElement content)
    {
        var col = new StackPanel();
        var head = new DockPanel { Margin = new Thickness(12, 2, 6, 2) };
        var lang = Txt(language.ToUpperInvariant(), 11.5, true, Brush("#E9E6DE"));
        lang.Margin = Pad(6, 0);
        var copy = ActionButton("copy", "复制", "复制代码", () => { }, Brush("#E9E6DE"));
        var label = (TextBlock)((StackPanel)copy.Content).Children[1];
        label.FontSize = 11.5;
        copy.Click += (_, _) => { try { Clipboard.SetText(content is TextBox box ? box.Text : text); label.Text = "已复制"; } catch (COMException) { label.Text = "请重试"; } };
        copy.MouseLeave += (_, _) => label.Text = "复制";
        Add(head, copy, Dock.Right);
        if (content is TextBox { Tag: Button menu }) Add(head, menu, Dock.Right);
        Add(head, DrawIcon("terminal", Brush("#D4C09A"), 15), Dock.Left); head.Children.Add(lang);
        col.Children.Add(new Border { Child = head, Background = Brush("#33332F"), CornerRadius = new CornerRadius(10, 10, 0, 0) });
        col.Children.Add(new Border { Child = CodePane(language, text, content as TextBox), Padding = new Thickness(12, 10, 12, 11) });
        var wrap = Rounded(col, Brush("#21211F"), 10); wrap.Margin = Pad(0, 5); return wrap;
    }
    static StackPanel ReadMarkdown(string text, Part part)
    {
        var output = new StackPanel { Margin = Pad(4, 1) };
        output.SetResourceReference(TextBlock.FontFamilyProperty, "ReadingFont");
        void RenderBlock(MdBlock block, Panel dest)
        {
            switch (block)
            {
                case CodeBlock code:
                    string lang = (code as FencedCodeBlock)?.Info ?? "code"; var value = code.Lines.ToString();
                    dest.Children.Add(CodeCard(lang, value, new TextBlock())); break;
                case QuoteBlock quote:
                    var group = new StackPanel();
                    foreach (var child in quote) RenderBlock(child, group);
                    dest.Children.Add(new Border { Child = group, Background = Chrome, BorderBrush = Accent, BorderThickness = new Thickness(2, 0, 0, 0), Padding = Pad(10, 1), Margin = Pad(0, 3) }); break;
                case ListBlock list:
                    int idx = int.TryParse(list.OrderedStart, out var start) ? start : 1;
                    foreach (var child in list)
                    {
                        var row = new DockPanel(); var marker = Txt(list.IsOrdered ? $"{idx++}." : "•", 14, true); marker.MinWidth = 21; marker.VerticalAlignment = VerticalAlignment.Top;
                        Add(row, marker, Dock.Left); var inner = new StackPanel(); row.Children.Add(inner); RenderBlock(child, inner); dest.Children.Add(row);
                    }
                    break;
                case ContainerBlock container: foreach (var child in container) RenderBlock(child, dest); break;
                case ThematicBreakBlock: dest.Children.Add(new Border { Height = 1, Background = Rule, Margin = Pad(0, 6) }); break;
                case LeafBlock leaf:
                    bool heading = part.Kind == "head" || block is HeadingBlock;
                    var t = new TextBlock
                    {
                        FontSize = block is HeadingBlock h ? Math.Max(15, 21 - h.Level) : part.Step && !part.ChildStep && !part.Done ? 16 : part.Step ? 15 : 14,
                        LineHeight = heading ? 28 : 23, TextWrapping = TextWrapping.Wrap,
                        Foreground = part.Step || heading ? Ink : Body,
                        FontWeight = (part.Step && !part.ChildStep && !part.Done || heading) ? FontWeights.Medium : FontWeights.Normal,
                        Margin = Pad(0, 2)
                    };
                    if (leaf.Inline != null) Inlines(t.Inlines, leaf.Inline); else t.Text = leaf.Lines.ToString();
                    if (part.Step && part.Done) { t.TextDecorations = TextDecorations.Strikethrough; t.Foreground = Muted; }
                    dest.Children.Add(t); break;
            }
        }
        var input = Import.RestoreFences(Normal(text));
        foreach (var block in Markdown.Parse(input, Pipeline)) RenderBlock(block, output);
        return output;
    }
    void MarkdownEditor(Grid grid, TextBox box, Part part, string language)
    {
        if (language != "")
        {
            box.Visibility = Visibility.Collapsed;
            box.FontFamily = Mono; box.FontSize = 13; box.Background = Brushes.Transparent;
            grid.Children.Add(CodeCard(language, box.Text, box)); return;
        }

        StackPanel? view = null;
        void Display()
        {
            if (view != null) grid.Children.Remove(view);
            view = null; box.Visibility = Visibility.Visible;
            if (box.Text.Trim() == "" || part.Kind == "code" || !Regex.IsMatch(box.Text, @"\*\*|(?<!\w)_[^_\n]+_|[*\x60~]|\]\(|(?m)^(?:#|>|[-+] |bash\s*$|python\s*$|powershell\s*$)")) return;
            try
            {
                var preview = ReadMarkdown(box.Text, part); if (preview.Children.Count == 0) return;
                preview.Background = Brushes.Transparent; preview.Cursor = Cursors.IBeam;
                preview.MouseLeftButtonDown += (_, e) =>
                {
                    if (e.Handled) return;
                    preview.Visibility = Visibility.Collapsed; box.Visibility = Visibility.Visible; box.Focus(); box.CaretIndex = box.Text.Length; e.Handled = true;
                };
                view = preview; grid.Children.Add(view); box.Visibility = Visibility.Collapsed;
            }
            catch (Exception) { box.Visibility = Visibility.Visible; }
        }
        box.LostKeyboardFocus += (_, _) => Display();
        Action refresh = Display;
        box.Tag = refresh;
        Display();
    }
    static void EditText(TextBox box)
    {
        if (box.Visibility != Visibility.Collapsed) return;
        if (box.Parent is Grid grid) foreach (var p in grid.Children.OfType<StackPanel>()) p.Visibility = Visibility.Collapsed;
        box.Visibility = Visibility.Visible;
    }
}
