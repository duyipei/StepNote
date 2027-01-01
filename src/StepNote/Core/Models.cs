namespace StepNote;

public class Part
{
    public string Text { get; set; } = "";
    public string Language { get; set; } = "";
    public string Kind { get; set; } = "text";
    public bool Done { get; set; }
    public int Level { get; set; }
    public string? Raw { get; set; }
    public List<Part>? Original { get; set; }
    // Deadline on a single step, retired as soon as the step is checked off.
    public DateTime? Due { get; set; }
    public bool DueDone { get; set; }
    public Part Clone(bool progress) => new Part(Text, Kind) { Language = Language, Raw = Raw, Level = Level, Done = progress && Done, Original = Original?.Select(r => r.Clone(progress)).ToList(), Due = Due, DueDone = progress && DueDone };
    public Part() { }
    public Part(string t, string k = "text") { Text = t; Kind = k; }
    public bool Step => Kind == "step";
    public bool ChildStep => Step && Level > 0;
    public bool TopStep => Step && Level <= 0;
    // Any row can carry its own deadline, not only a step: a memo line is a reminder too.
    public bool RowOpen => Due.HasValue && !DueDone && !Done;
}

public class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string? AiOriginal { get; set; }
    public ChecklistVersion? Previous { get; set; }
    public string Type { get; set; } = "草稿";
    public bool Paragraph { get; set; }
    public double OtherOffset { get; set; }
    public int BeforeParagraph { get; set; }
    public int ProseIndex { get; set; }
    public bool Pinned { get; set; }
    public string Source { get; set; } = "";
    public DateTime Changed { get; set; } = DateTime.Now;
    public DateTime? Due { get; set; }
    public List<Part> Rows { get; set; } = new() { new() };
    public int Index { get; set; }
    public int ChildIndex { get; set; }
    public double Offset { get; set; }
    public bool Finished { get; set; }
    public int Total => Rows.Sum(x => x.Original?.Count(p => p.TopStep) ?? (x.TopStep ? 1 : 0));
    public int Count => Rows.Sum(x => x.Original?.Count(p => p.TopStep && p.Done) ?? (x.TopStep && x.Done ? 1 : 0));
    public int SubTotal => Rows.Sum(x => x.Original?.Count(p => p.ChildStep) ?? (x.ChildStep ? 1 : 0));
    public int SubCount => Rows.Sum(x => x.Original?.Count(p => p.ChildStep && p.Done) ?? (x.ChildStep && x.Done ? 1 : 0));
    public bool Complete => Finished || (Total > 0 && Total == Count);
    public bool Overdue => Due is { } due && !Complete && due < DateTime.Now;
    // A row deadline only matters while its note is still open.
    public IEnumerable<Part> OpenSteps => Complete ? Enumerable.Empty<Part>() : Rows.Where(r => r.RowOpen);
    public IEnumerable<Part> LateSteps => OpenSteps.Where(p => p.Due < DateTime.Now);
    public string Label => Title.Trim().Length > 0 ? Title.Trim() : new string((Rows.FirstOrDefault(r => r.Kind != "image" && r.Text.Trim().Length > 0)?.Text.Trim() ?? "新草稿").Take(28).ToArray());
    public bool Blank => Title == "" && Rows.All(r => r.Text == "");
    public Note Copy(string type) => new() { Title = Label, Type = type, Source = type == "任务" ? Id : "", Paragraph = type != "备忘录" && Paragraph, Due = type == "备忘录" ? null : Due, Rows = Rows.Select(r => r.Clone(false)).ToList() };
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
    public string Theme { get; set; } = "A";
    public bool Remind { get; set; } = true;
    // Minutes before a deadline for the built-in reminder: 0, 10, 30, 60, 180 or 1440.
    public int Lead { get; set; } = 60;
    // "remembered" keeps shown reminders across restarts; "session" re-arms them at each start.
    public string RemindScope { get; set; } = "remembered";
    public List<string> Raised { get; set; } = new();
    public AiOptions Ai { get; set; } = new();
}
