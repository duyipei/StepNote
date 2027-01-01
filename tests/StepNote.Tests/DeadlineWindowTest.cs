using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Xunit;

namespace StepNote.Tests;

/// <summary>
/// Drives the real floating window in a throwaway data folder, the same way the app's --verify
/// switch does, and keeps screenshots so the deadline surfaces can be reviewed visually.
/// The whole file is one test: a single WPF Application and dispatcher thread per process.
/// </summary>
public class DeadlineWindowTest
{
    const string TaskType = "\u4efb\u52a1";
    static readonly string Output = Path.Combine(Path.GetTempPath(), "stepnote-ui");

    static void Capture(Window window, string name)
    {
        Directory.CreateDirectory(Output);
        window.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(window);
        var shot = new RenderTargetBitmap(
            (int)Math.Ceiling(window.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(window.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        shot.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(shot));
        using var stream = File.Create(Path.Combine(Output, name + ".png"));
        encoder.Save(stream);
    }

    static string NewDataFolder()
    {
        var dir = Path.Combine(Path.GetTempPath(), "stepnote-ui-data", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void DeadlineSurfacesRenderPersistAndList()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/StepNote;component/UI/Theme.xaml", UriKind.Relative) });
                Appearance.FromId("A").Apply();
                SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());

                // 0. The very first launch builds the editor for an empty draft, as Program does.
                var first = NewDataFolder();
                AppPaths.Use(first);
                using (var store = new Store(first))
                {
                    var splash = new PanelWindow(store, true);
                    splash.StartTray();
                    splash.Show();
                    splash.BuildFreshForTest();
                    Capture(splash, "deadline-first-launch");
                    Assert.True(splash.DueChipExists, "the progress line carries the deadline chip");
                    Assert.Equal("", splash.DueChipForTest);
                    splash.Close();
                }

                // 1. A note with a deadline shows it under the title, plus per-step chips.
                var dir = NewDataFolder();
                AppPaths.Use(dir);
                using (var store = new Store(dir))
                {
                    var window = new PanelWindow(store, true) { Left = 40, Top = 40, Width = 386, Height = 514 };
                    window.Show();
                    var note = new Note { Title = "月度报表导出", Type = TaskType, Rows = Import.Parse("1. 打开明细表\n2. 筛选本月\n3. 核对范围\n4. 保存工作簿") };
                    window.LoadNoteForTest(note);
                    note.Due = DateTime.Today.AddHours(18) > DateTime.Now ? DateTime.Today.AddHours(18) : DateTime.Today.AddHours(23);
                    note.Rows[1].Due = note.Due.Value.AddHours(-1);
                    note.Rows[2].Due = note.Due.Value.AddHours(-1);
                    window.RebuildForTest();
                    window.UpdateLayout();
                    Capture(window, "deadline-chip");
                    Assert.Equal($"{Deadlines.When(note.Due.Value, DateTime.Now)} {note.Due.Value:HH:mm}", window.DueChipForTest);
                    // Only the steps that carry a deadline get a chip: two of the four here.
                    Assert.Equal(2, window.StepChipCountForTest);

                    window.SaveForTest();
                    using (var reopened = new Store(dir))
                    {
                        var saved = reopened.Notes.Single(n => n.Id == note.Id);
                        Assert.Equal(note.Due, saved.Due);
                        Assert.Equal(note.Rows[1].Due, saved.Rows[1].Due);
                    }

                    // The calendar feed is written beside the database and names the note.
                    window.PushCalendarForTest();
                    Assert.True(File.Exists(AppPaths.RemindersCalendar), AppPaths.RemindersCalendar);
                    var feed = File.ReadAllText(AppPaths.RemindersCalendar);
                    Assert.Contains("BEGIN:VEVENT", feed);
                    Assert.Contains("SUMMARY:", feed);
                    Assert.Contains(note.Label, feed);

                    note.Due = DateTime.Now.AddHours(-2);
                    window.RebuildForTest();
                    window.UpdateLayout();
                    Capture(window, "deadline-late");
                    Assert.StartsWith("逾期", window.DueChipForTest);
                    window.Close();
                }

                // 2. A title typed in the first row (title field still empty) opens intact: the
                //    extra count refresh in Build() must not overwrite the title.
                dir = NewDataFolder();
                AppPaths.Use(dir);
                using (var store = new Store(dir))
                {
                    var window = new PanelWindow(store, true);
                    window.Show();
                    var typed = new Note { Type = TaskType, Rows = Import.Parse("核对数据") };
                    typed.Title = typed.Label;
                    window.LoadNoteForTest(typed);
                    Assert.Equal("核对数据", window.NoteForTest.Title);
                    Assert.Equal("核对数据", window.NoteForTest.Label);
                    window.Close();
                }

                // 3. A note without a deadline shows no chip at all.
                dir = NewDataFolder();
                AppPaths.Use(dir);
                using (var store = new Store(dir))
                {
                    var window = new PanelWindow(store, true);
                    window.Show();
                    Assert.Equal("", window.DueChipForTest);
                    window.Close();
                }

                // 4. The directory lists notes with a deadline in deadline order.
                dir = NewDataFolder();
                AppPaths.Use(dir);
                using (var store = new Store(dir))
                {
                    const string none = "no-deadline-note";
                    const string later = "later-note";
                    const string sooner = "sooner-note";
                    store.Notes.Add(new Note { Title = none, Type = TaskType, Rows = Import.Parse("1. something") });
                    store.Notes.Add(new Note { Title = later, Type = TaskType, Due = DateTime.Today.AddDays(3).AddHours(9), Rows = Import.Parse("1. later") });
                    store.Notes.Add(new Note { Title = sooner, Type = TaskType, Due = DateTime.Today.AddDays(1).AddHours(11), Rows = Import.Parse("1. sooner") });
                    var window = new PanelWindow(store, true) { Width = 420, Height = 600 };
                    window.Show();
                    window.OpenLibraryForTest();
                    window.UpdateLayout();
                    window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                    Capture(window, "deadline-library");

                    var rows = window.LibraryRowsForTest();
                    var headings = window.LibraryHeadingsForTest();
                    // Notes with a deadline come first, nearest first; the rest keep the recency order.
                    Assert.True(rows.IndexOf(sooner) < rows.IndexOf(later), string.Join(" | ", rows));
                    Assert.Contains(none, rows);
                    Assert.True(headings.Count > 0, "the directory still groups its notes");
                    window.Close();
                }
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw new Exception(failure.ToString());
    }
}
