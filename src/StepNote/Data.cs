global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using System.Windows;
global using System.Windows.Media;
global using System.Windows.Controls;
global using System.Windows.Input;
global using System.Runtime.InteropServices;
global using System.Text.RegularExpressions;
global using System.Windows.Media.Imaging;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using HtmlAgilityPack;
namespace StepNote;

public class Part
{
    public string Text { get; set; } = "";
    public string Language { get; set; } = "";
    public string Kind { get; set; } = "text";
    public bool Done { get; set; }
    public string? Raw { get; set; }
    public List<Part>? Original { get; set; }
    public Part Clone(bool progress) => new Part(Text, Kind) { Language = Language, Raw = Raw, Done = progress && Done, Original = Original?.Select(r => r.Clone(progress)).ToList() };
    public Part() { }
    public Part(string t, string k = "text") { Text = t; Kind = k; }
    public bool Step => Kind == "step";
}
public class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Type { get; set; } = "草稿";
    public bool Paragraph { get; set; }
    public double OtherOffset { get; set; }
    public int BeforeParagraph { get; set; }
    public int ProseIndex { get; set; }
    public bool Pinned { get; set; }
    public string Source { get; set; } = "";
    public DateTime Changed { get; set; } = DateTime.Now;
    public List<Part> Rows { get; set; } = new() { new() };
    public int Index { get; set; }
    public double Offset { get; set; }
    public bool Finished { get; set; }
    public int Total => Rows.Sum(x => x.Original?.Count(p => p.Step) ?? (x.Step ? 1 : 0));
    public int Count => Rows.Sum(x => x.Original?.Count(p => p.Step && p.Done) ?? (x.Step && x.Done ? 1 : 0));
    public bool Complete => Finished || (Total > 0 && Total == Count);
    public string Label => Title.Trim().Length > 0 ? Title.Trim() : new string((Rows.FirstOrDefault(r => r.Kind != "image" && r.Text.Trim().Length > 0)?.Text.Trim() ?? "新草稿").Take(28).ToArray());
    public bool Blank => Title == "" && Rows.All(r => r.Text == "");
    public Note Copy(string type) => new() { Title = Label, Type = type, Source = type == "任务" ? Id : "", Paragraph = type != "备忘录" && Paragraph, Rows = Rows.Select(r => r.Clone(false)).ToList() };
}
public class Prefs
{
    public double X { get; set; } = -1;
    public double Y { get; set; } = 40;
    public double Width { get; set; } = 386;
    public double Height { get; set; } = 514;
    public double MiniWidth { get; set; } = 340;
    public double MiniHeight { get; set; } = 220;
    public string Last { get; set; } = "";
    public string ShowKey { get; set; } = "Q";
    public string PassKey { get; set; } = "W";
    public bool Pin { get; set; } = true;
}
public sealed class Store : IDisposable
{
    readonly SqliteConnection db;
    public List<Note> Notes = new();
    public Prefs P;
    public Store(string path)
    {
        Directory.CreateDirectory(path);
        db = new(new SqliteConnectionStringBuilder { DataSource = Path.Combine(path, "StepNote.db"), Pooling = false }.ToString());
        db.Open();
        using var c = db.CreateCommand();
        c.CommandText = "CREATE TABLE IF NOT EXISTS entries(id TEXT PRIMARY KEY, data TEXT NOT NULL);CREATE TABLE IF NOT EXISTS pictures(id TEXT PRIMARY KEY,png BLOB NOT NULL)";
        c.ExecuteNonQuery();
        c.CommandText = "SELECT id,data FROM entries";
        P = new();
        using var rd = c.ExecuteReader();
        while (rd.Read())
        {
            if (rd.GetString(0) == "prefs") P = JsonSerializer.Deserialize<Prefs>(rd.GetString(1))!;
            else Notes.Add(JsonSerializer.Deserialize<Note>(rd.GetString(1))!);
        }
    }
    public void Save(Note? n = null)
    {
        using var c = db.CreateCommand();
        c.CommandText = "INSERT OR REPLACE INTO entries VALUES($id,$d)";
        c.Parameters.AddWithValue("$id", n?.Id ?? "prefs");
        c.Parameters.AddWithValue("$d", n == null ? JsonSerializer.Serialize(P) : JsonSerializer.Serialize(n));
        c.ExecuteNonQuery();
    }
    public void Remove(IEnumerable<Note> targets)
    {
        var list = targets.ToList();
        using var tr = db.BeginTransaction();
        foreach (var n in list)
        {
            using var c = db.CreateCommand(); c.Transaction = tr;
            c.CommandText = "DELETE FROM entries WHERE id=$id"; c.Parameters.AddWithValue("$id", n.Id); c.ExecuteNonQuery();
        }
        using var clean = db.CreateCommand(); clean.Transaction = tr;
        clean.CommandText = "DELETE FROM pictures WHERE NOT EXISTS(SELECT 1 FROM entries WHERE instr(entries.data,pictures.id)>0)";
        clean.ExecuteNonQuery(); tr.Commit(); Notes.RemoveAll(list.Contains);
    }
    public Part Picture(BitmapSource bitmap, bool legacyTest = false)
    {
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bitmap));
        using var ms = new MemoryStream(); enc.Save(ms);
        var id = (legacyTest ? "" : "v2_") + Guid.NewGuid().ToString("N");
        using var c = db.CreateCommand(); c.CommandText = "INSERT INTO pictures VALUES($id,$png)";
        c.Parameters.AddWithValue("$id", id); c.Parameters.AddWithValue("$png", ms.ToArray()); c.ExecuteNonQuery();
        return new(id, "image");
    }
    public BitmapSource Image(string key)
    {
        using var c = db.CreateCommand(); c.CommandText = "SELECT png FROM pictures WHERE id=$id"; c.Parameters.AddWithValue("$id", key);
        using var ms = new MemoryStream((byte[])c.ExecuteScalar()!);
        var source = Import.Decode(ms);
        return key.Length == 32 ? Import.FixBitmap(source, true) : source;
    }
    public List<string> DetachedScreenshots()
    {
        using var c = db.CreateCommand();
        c.CommandText = "SELECT id FROM pictures WHERE length(id)=32 AND NOT EXISTS(SELECT 1 FROM entries WHERE instr(entries.data,pictures.id)>0) ORDER BY rowid";
        var keys = new List<string>();
        using (var rd = c.ExecuteReader()) while (rd.Read()) keys.Add(rd.GetString(0));
        return keys.Where(k => Image(k) is not BitmapImage).ToList();
    }
    public void Dispose() => db.Dispose();
}
static partial class Import
{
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
            bool step = (raw.Length == raw.TrimStart().Length || title) && Regex.IsMatch(label.TrimStart(), @"^(?:第\s*[零〇一二三四五六七八九十百\d]+\s*步|步骤\s*[一二三四五六七八九十\d]+|step\s*\d+(?!\d)|[（(]\d+[)）]|[一二三四五六七八九十]+[、．.]|[①-⑳]|\d+[、．)）]|\d+\.(?!\d)|[-*] \[[ xX]\])", RegexOptions.IgnoreCase);
            parts.Add(new(step || title ? label : raw, step ? "step" : title ? "head" : "text"));
        }
        if (fence) Emit();
        return parts;
    }
    public static List<Part> Html(string html, Store db)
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
                    try { using var ms = new MemoryStream(Convert.FromBase64String(src.Split(',')[1])); a.Add(db.Picture(Decode(ms))); return; } catch (FormatException) { }
                }
                a.Add(new("[图片] " + x.GetAttributeValue("alt", "") + " " + src)); return;
            }
            if (name == "li")
            {
                Flush();
                var n = x.ParentNode.ChildNodes.TakeWhile(y => y != x).Count(y => y.Name == "li") + x.ParentNode.GetAttributeValue("start", 1);
                buf.Append(new string(' ', depth * 2) + (x.ParentNode.Name == "ol" ? n + ". " : "• "));
                depth++;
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

