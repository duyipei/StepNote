namespace StepNote;
partial class PanelWindow
{
    /// <summary>Reminder lead time, scope, and the ways a deadline reaches Windows.</summary>
    void ReminderSettings()
    {
        var dialog = new Window
        {
            Title = "StepNote · 提醒与日历", Owner = this, Width = 372, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Paper, FontFamily = FontFamily, UseLayoutRounding = true
        };
        var p = new StackPanel { Margin = new Thickness(22, 19, 22, 18) };
        dialog.Content = p;
        p.Children.Add(Txt("提醒与日历", 18, true));
        var caption = Txt("到期前，StepNote 会在 Windows 通知中心弹出提醒；也可以把截止日期同步到系统日历。", 12, false, Muted);
        caption.Margin = new Thickness(0, 5, 0, 13);
        caption.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(caption);

        var on = new CheckBox { Content = "在 Windows 通知中心提醒我", IsChecked = prefs.Remind, FontSize = 13, Margin = new Thickness(0, 2, 0, 10), VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(on, "启用提醒");
        p.Children.Add(on);

        var leadRow = new DockPanel { Margin = new Thickness(0, 2, 0, 10) };
        p.Children.Add(leadRow);
        Add(leadRow, Txt("提前提醒", 13), Dock.Left);
        // Leads reach a week out so a deadline months away can still give notice in useful time.
        var leads = new[] { 0, 10, 30, 60, 180, 1440, 4320, 10080 };
        var leadLabels = leads.Select(m => m == 0 ? "到点时提醒"
            : m % 1440 == 0 && m / 1440 == 7 ? "提前 1 周"
            : m % 1440 == 0 && m / 1440 == 3 ? "提前 3 天"
            : m == 1440 ? "提前 1 天"
            : m < 60 ? $"提前 {m} 分钟"
            : $"提前 {m / 60} 小时").ToList();
        var lead = new ComboBox
        {
            Width = 128, HorizontalAlignment = HorizontalAlignment.Right, Height = 28,
            VerticalContentAlignment = VerticalAlignment.Center,
            ItemsSource = leadLabels,
            SelectedIndex = Math.Max(0, Array.IndexOf(leads, prefs.Lead))
        };
        System.Windows.Automation.AutomationProperties.SetName(lead, "提前提醒时间");
        Add(leadRow, lead, Dock.Right);

        var scopeRow = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        p.Children.Add(scopeRow);
        Add(scopeRow, Txt("重复提醒", 13), Dock.Left);
        var scope = new ComboBox
        {
            Width = 128, HorizontalAlignment = HorizontalAlignment.Right, Height = 28,
            VerticalContentAlignment = VerticalAlignment.Center,
            ItemsSource = new[] { "每次启动重新提醒", "提醒过就不再提醒" }.ToList(),
            SelectedIndex = prefs.RemindScope == "session" ? 0 : 1
        };
        System.Windows.Automation.AutomationProperties.SetName(scope, "提醒是否跨启动保留");
        Add(scopeRow, scope, Dock.Right);
        void Sync() { lead.IsEnabled = scope.IsEnabled = on.IsChecked == true; }
        on.Checked += (_, _) => Sync();
        on.Unchecked += (_, _) => Sync();
        Sync();

        p.Children.Add(new Border { Height = 1, Background = Rule, Margin = new Thickness(0, 2, 0, 11) });
        var calendar = new WrapPanel();
        p.Children.Add(calendar);
        var copy = Btn("复制全部截止日期", CopyFeed, false, "粘贴到 Windows 日历或其他日历");
        var save = Btn("导出 .ics 文件…", SaveFeed, false, "保存为日历文件，可双击导入");
        var openCalendar = Btn("打开 Windows 日历", () => OpenUrl("outlookcal:"));
        var openFolder = Btn("打开数据文件夹", OpenDataFolder);
        foreach (var b in new[] { copy, save, openCalendar, openFolder })
        {
            b.FontSize = 12.5;
            b.Margin = new Thickness(0, 0, 6, 8);
            b.Foreground = Strong;
            b.Background = Soft;
            calendar.Children.Add(b);
        }
        var note = Txt("复制后可在 Windows 日历中「粘贴」，或双击导出的 .ics 文件导入。完成后请按「保存设置」刷新日历文件。", 11.5, false, Muted);
        note.TextWrapping = TextWrapping.Wrap;
        note.Margin = new Thickness(0, 2, 0, 0);
        p.Children.Add(note);

        var buttons = Line();
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Margin = new Thickness(0, 14, 0, 0);
        var cancel = Btn("取消", dialog.Close);
        cancel.Margin = new Thickness(0, 0, 8, 0);
        cancel.IsCancel = true;
        buttons.Children.Add(cancel);
        var apply = Btn("保存设置", () =>
        {
            prefs.Remind = on.IsChecked == true;
            prefs.Lead = leads[Math.Max(0, lead.SelectedIndex)];
            prefs.RemindScope = scope.SelectedIndex == 0 ? "session" : "remembered";
            if (prefs.RemindScope == "session") reminders?.Reset();
            if (reminders != null)
            {
                reminders.Lead = prefs.Lead;
                reminders.Scope = prefs.RemindScope;
            }
            Dirty(false);
            PushCalendar();
            dialog.Close();
            Build();
            Status(prefs.Remind ? $"提醒已开启：{leadLabels[Math.Max(0, lead.SelectedIndex)]}" : "提醒已关闭");
        }, true);
        apply.IsDefault = true;
        buttons.Children.Add(apply);
        p.Children.Add(buttons);
        dialog.ShowDialog();
    }

    /// <summary>Puts the calendar feed on the clipboard, where Windows Calendar can paste it as appointments.</summary>
    void CopyFeed()
    {
        try
        {
            var feed = CalendarExport.Feed(CalendarExport.Eligible(store.Notes), DateTime.Now, prefs.Lead.ToString());
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, feed);
            data.SetData("text/calendar", feed);
            Clipboard.SetDataObject(data, true);
            Status(CalendarExport.Eligible(store.Notes).Any() ? "已复制截止日期，可粘贴到 Windows 日历" : "没有需要同步的截止日期");
        }
        catch (ExternalException)
        {
            Status("剪贴板被占用，请稍后再试");
        }
    }

    static bool AndroidVerbal(string _) => false;

    void SaveFeed()
    {
        var items = CalendarExport.Eligible(store.Notes).ToList();
        if (items.Count == 0) { Status("没有需要同步的截止日期"); return; }
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "日历文件 (*.ics)|*.ics", FileName = "StepNote-截止日期.ics",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dlg.ShowDialog(this) != true) return;
        CalendarExport.Save(dlg.FileName, CalendarExport.Feed(items, DateTime.Now, prefs.Lead.ToString()));
        Status($"已导出 {items.Count} 个截止日期");
    }

    static void OpenDataFolder()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", '"' + AppPaths.DataDirectory + '"') { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show("无法打开数据文件夹。\n" + ex.Message, "StepNote", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
