using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace StepNote;

/// <summary>Each preset couples the paper and ink colors with the matching Chinese reading face.</summary>
sealed record Appearance(
    string Id, string Name, string FontName, FontFamily Face, FontWeight TitleWeight,
    string Paper, string Ink, string Body, string Accent, string Tint, string Rule, string OnAccent,
    string Chrome, string Soft, string Strong, string Outline, string Idle, string Muted)
{
    static readonly FontFamily Sans = new("Noto Sans SC, DengXian, Microsoft YaHei UI");
    public static readonly IReadOnlyList<Appearance> All = new[]
    {
        new Appearance("A", "石墨白", "Noto Sans SC", Sans, FontWeights.Medium,
            "#FFFFFF", "#20201E", "#62625E", "#30302E", "#F4F4F2", "#E7E7E4", "#FFFFFF",
            "#FBFBFA", "#EFEFEC", "#171716", "#D0D0CB", "#B5B6B1", "#71716C"),
        new Appearance("B", "松叶绿", "等线", new FontFamily("DengXian, Noto Sans SC, Microsoft YaHei UI"), FontWeights.Bold,
            "#FAFCF8", "#24382D", "#50675A", "#3F725B", "#E5F0E7", "#DDE5DC", "#FFFFFF",
            "#F5F8F2", "#E8EFE8", "#28543F", "#C4D2C8", "#9AAF9F", "#617669"),
        new Appearance("C", "暖纸陶红", "Noto Serif SC", new FontFamily("Noto Serif SC, STZhongsong, SimSun"), FontWeights.SemiBold,
            "#FFFAF1", "#3B3026", "#716153", "#A14F39", "#F8EBDD", "#EEE2D1", "#FFFFFF",
            "#FBF4E9", "#F4EBDE", "#843B27", "#DBCBB7", "#BDA993", "#7D695A"),
        new Appearance("D", "深炭灰", "Noto Sans SC", Sans, FontWeights.Medium,
            "#242423", "#F3F2EB", "#BFBEB7", "#E3D8BA", "#343430", "#464642", "#292721",
            "#282827", "#333332", "#F2E6C6", "#51514D", "#817F76", "#ADACA5")
    };

    public static Appearance FromId(string? id) => All.FirstOrDefault(t => t.Id == id) ?? All[0];

    public string Success => Id == "D" ? "#ABD2B5" : Accent;
    public string PassPaper => (Id == "D" ? "#85" : "#2E") + Paper[1..];
    public string Danger => Id == "D" ? "#FFAC9C" : "#AE3C31";
    public string Hover => Id == "D" ? "#19FFFFFF" : "#10000000";
    public string Pressed => Id == "D" ? "#2AFFFFFF" : "#20000000";

    // Bound brushes remain live even in WPF resources. Switching the source updates
    // existing controls and drawings without replacing the editor or its undo stack.
    sealed class ThemeSource(Appearance initial) : INotifyPropertyChanged
    {
        public Appearance Current { get; private set; } = initial;
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Set(Appearance theme)
        {
            Current = theme;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current)));
        }
    }

    public void Apply()
    {
        var resources = Application.Current.Resources;
        if (resources[typeof(ThemeSource)] is ThemeSource source) source.Set(this);
        else
        {
            source = new ThemeSource(this);
            resources[typeof(ThemeSource)] = source;
            foreach (var key in new[]
            {
                nameof(Paper), nameof(Chrome), nameof(Soft), nameof(Rule), nameof(Outline), nameof(Idle),
                nameof(Ink), nameof(Body), nameof(Muted), nameof(Accent), nameof(OnAccent), nameof(Strong),
                nameof(Tint), nameof(Success), nameof(Danger), nameof(Hover), nameof(Pressed), nameof(PassPaper)
            })
            {
                var brush = new SolidColorBrush();
                BindingOperations.SetBinding(brush, SolidColorBrush.ColorProperty,
                    new Binding("Current." + key) { Source = source, Mode = BindingMode.OneWay });
                resources[key] = brush;
            }
        }
        resources["ReadingFont"] = Face;
        resources["TitleWeight"] = TitleWeight;
        // Center DengXian's shorter glyphs against the same checkbox baseline.
        resources["EditorPadding"] = Id == "B" ? new Thickness(2, 5, 2, 0) : new Thickness(2);
    }
}

partial class PanelWindow
{
    void SelectTheme(Appearance choice)
    {
        if (prefs.Theme == choice.Id) return;
        var old = prefs.Theme;
        prefs.Theme = choice.Id;
        try { store.Save(); }
        catch (Exception ex)
        {
            prefs.Theme = old;
            if (testing) throw;
            MessageBox.Show(this, "无法保存主题设置。\n" + ex.Message, "StepNote", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        choice.Apply();
    }

    ContextMenu ThemeMenu(FrameworkElement anchor)
    {
        var menu = Popup(anchor);
        menu.Placement = PlacementMode.Bottom;
        menu.HorizontalOffset = Math.Max(0, anchor.ActualWidth - 262);
        AutomationProperties.SetName(menu, "切换主题");
        foreach (var theme in Appearance.All)
        {
            bool selected = theme.Id == prefs.Theme;
            var row = new DockPanel { Width = 208, Height = 44 };
            var sample = Txt("Aa", 16, true, Brush(theme.OnAccent));
            sample.FontFamily = theme.Face;
            sample.HorizontalAlignment = HorizontalAlignment.Center;
            var swatch = Rounded(sample, Brush(theme.Accent), 6);
            swatch.Width = 35;
            swatch.Height = 30;
            var tile = Rounded(swatch, Brush(theme.Paper), 9);
            tile.Width = 51;
            tile.Height = 42;
            tile.BorderThickness = new Thickness(1);
            tile.BorderBrush = Tone("Outline");
            tile.Margin = new Thickness(0, 0, 12, 0);
            Add(row, tile, Dock.Left);
            if (selected) Add(row, DrawIcon("saved", Accent, 19), Dock.Right);
            var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var title = Txt($"{theme.Id}   {theme.Name}", 14, true);
            title.FontFamily = theme.Face;
            labels.Children.Add(title);
            labels.Children.Add(Txt(theme.FontName, 11.5, false, Muted));
            row.Children.Add(labels);
            var item = new MenuItem { Header = row, IsChecked = selected, Tag = theme.Id };
            AutomationProperties.SetName(item, $"{theme.Id} {theme.Name}" + (selected ? "，当前主题" : ""));
            item.Click += (_, _) => SelectTheme(theme);
            menu.Items.Add(item);
        }
        return menu;
    }
}
