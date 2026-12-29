using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;
namespace StepNote;
partial class PanelWindow
{
    sealed class Tokens : DocumentColorizingTransformer
    {
        static readonly Brush Cmd = Brush("#EACA97"), StringTone = Brush("#C3DFB0"), Number = Brush("#F5B892"),
            Comment = Brush("#ACA99F"), Variable = Brush("#A1D9C7"), Key = Brush("#F1AAAB"), Symbol = Brush("#D6CEBD");
        static readonly Regex lex = new("""(?<quote>"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\x60[^\x60]*\x60)|(?<var>\$(?:\{[^}]*\}|[\w:?@#]+))|(?<num>\b(?:0x[\da-fA-F]+|\d+(?:\.\d+)?)\b)|(?<flag>(?<!\S)--?[a-zA-Z][\w-]*)|(?<word>[\p{L}_][\p{L}\p{N}_]*)|(?<op>[/#=+*;|:<>!&$(){}\[\]-])""", RegexOptions.Compiled, TimeSpan.FromMilliseconds(65));
        static readonly Regex vars = new(@"\$(?:\{[^}]*\}|[\w:?@#]+)");
        static readonly HashSet<string> words = new(("def if elif then fi else do done for while in of break continue return yield export import from as not is and or pass assert with lambda range raise try catch except finally throw async await function fn let var const class struct interface namespace using package public private protected static virtual override void bool byte int char double float long string new this self super null none true false undefined type match case switch default end begin extends implements enum echo printf local readonly set unset source sudo select count sum avg min max where when group by order limit offset asc desc inner outer join left right on insert into values update delete table create drop alter having distinct all union like exists primary key database index top cast between coalesce").Split(' '), StringComparer.OrdinalIgnoreCase);
        readonly string lang;
        readonly bool shell, hash, sql;
        public Tokens(string name)
        {
            lang = name.ToLowerInvariant(); shell = Import.IsShell(lang) || lang is "pwsh" or "powershell" or "cmd"; sql = lang == "sql";
            hash = shell || lang is "py" or "python" or "yaml" or "yml" or "toml" or "dockerfile" or "ruby" or "r";
        }
        protected override void ColorizeLine(DocumentLine line)
        {
            var text = CurrentContext.Document.GetText(line);
            if (line.Length == 0 || line.Length > 16000 || lang == "plaintext") return;
            void Color(int start, int len, Brush c)
            {
                if (len > 0) ChangeLinePart(line.Offset + start, line.Offset + start + len, element => element.TextRunProperties.SetForegroundBrush(c));
            }
            bool command = shell;
            try
            {
                foreach (Match m in lex.Matches(text))
                {
                    var s = m.Value; int i = m.Index, end = i + m.Length;
                    if ((hash && s == "#" && (i == 0 || char.IsWhiteSpace(text[i - 1]))) || (sql && s == "-" && end < text.Length && text[end] == '-') || (!hash && !sql && s == "/" && end < text.Length && text[end] == '/'))
                    {
                        Color(i, text.Length - i, Comment); break;
                    }
                    if (m.Groups["quote"].Success)
                    {
                        Color(i, m.Length, lang == "json" && text[end..].TrimStart().StartsWith(":") ? Variable : StringTone);
                        if (shell && s[0] == '"') foreach (Match v in vars.Matches(s)) Color(i + v.Index, v.Length, Variable);
                        command = false;
                    }
                    else if (m.Groups["var"].Success || m.Groups["flag"].Success) { Color(i, m.Length, Variable); command = false; }
                    else if (m.Groups["num"].Success) Color(i, m.Length, Number);
                    else if (m.Groups["word"].Success)
                    {
                        if (shell && end < text.Length && text[end] == '=') Color(i, m.Length, Variable);
                        else if (command || end < text.Length && text[end] == '(') Color(i, m.Length, Cmd);
                        else if (words.Contains(s)) Color(i, m.Length, Key);
                        else if (lang is "html" or "xml" or "css" or "yaml" or "yml" && (i > 0 && text[i - 1] == '<' || end < text.Length && text[end] == ':')) Color(i, m.Length, Variable);
                        command = false;
                    }
                    else
                    {
                        Color(i, m.Length, Symbol);
                        command = shell && s is "|" or "(" or ";" or "&";
                    }
                }
            }
            catch (RegexMatchTimeoutException) { }
        }
    }
    static FontFamily CodeFont()
    {
        var family = new FontFamily { LineSpacing = 1.48, Baseline = .98 };
        family.FamilyMaps.Add(new FontFamilyMap { Unicode = "0000-02FF", Target = "Consolas" });
        family.FamilyMaps.Add(new FontFamilyMap { Target = "Noto Sans SC, Microsoft YaHei UI" });
        return family;
    }
    static readonly FontFamily CodeFace = CodeFont();
    static TextEditor CodePane(string language, string text, TextBox? source)
    {
        var editor = new TextEditor
        {
            Text = text,
            WordWrap = true,
            FontFamily = CodeFace,
            FontSize = 14,
            Foreground = Brush("#F2F1EB"),
            Background = Brushes.Transparent,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            MinHeight = 21,
            IsReadOnly = source == null,
            AllowDrop = false
        };
        editor.TextArea.AllowDrop = false;
        editor.TextArea.TextView.LineTransformers.Add(new Tokens(language));
        editor.TextArea.Caret.CaretBrush = Brushes.White;
        editor.TextArea.SelectionBrush = Brush("#5C5749"); editor.TextArea.SelectionForeground = Brushes.White;
        editor.Options.EnableHyperlinks = false; editor.Options.EnableEmailHyperlinks = false;
        editor.Options.EnableTextDragDrop = false; editor.Options.IndentationSize = 4;

        if (source != null)
        {
            editor.TextChanged += (_, _) => { if (source.Text != editor.Text) source.Text = editor.Text; };
            editor.TextArea.Caret.PositionChanged += (_, _) => source.CaretIndex = Math.Min(source.Text.Length, editor.CaretOffset);
        }
        editor.PreviewMouseWheel += (_, e) =>
        {
            if (Window.GetWindow(editor) is PanelWindow win)
            {
                win.scroll.ScrollToVerticalOffset(Math.Max(0, win.scroll.VerticalOffset - e.Delta * .42)); e.Handled = true;
            }
        };
        return editor;
    }
    bool PasteInCode()
    {
        if (Keyboard.FocusedElement is not ICSharpCode.AvalonEdit.Editing.TextArea area) return false;
        if (area.Document == null) return true;
        DependencyObject? parent = area;
        while (parent != null && parent is not TextEditor) parent = VisualTreeHelper.GetParent(parent);
        if (parent is not TextEditor ed || ed.IsReadOnly) return true;
        try
        {
            var text = Clipboard.GetText();
            if (text != "") { var pos = ed.SelectionStart; ed.SelectedText = text; ed.Select(pos + text.Length, 0); }
        }
        catch (COMException) { Status("剪贴板忙，请重试"); }
        return true;
    }
}
