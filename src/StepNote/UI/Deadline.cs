using System.Windows.Threading;
namespace StepNote;

partial class PanelWindow
{
    readonly DispatcherTimer dueTicker = new() { Interval = TimeSpan.FromSeconds(20) };

    void StartDueTicker()
    {
        if (dueTicker.IsEnabled) return;
        dueTicker.Tick += (_, _) => RefreshDueCues();
        dueTicker.Start();
    }

    /// <summary>Keeps "还剩 3 小时" style cues and the tray tooltip honest as time passes.</summary>
    void RefreshDueCues()
    {
        if (dueChip.Parent != null) RefreshDue();
        foreach (var (part, text) in stepDueText.ToList())
            if (part.RowOpen && part.Due is { } due) text.Text = DueStepLabel(part, due);
        RefreshDueBadges();
        if (tray != null) RefreshTrayText();
    }

    /// <summary>
    /// The deadline chip under the title: "今天 18:00" while it is ahead, "逾期 2 小时" once it is
    /// gone. It is only shown for open notes with a deadline, so new notes stay uncluttered.
    /// </summary>
    void RefreshDue()
    {
        // A deadline is shown whenever it exists, on memos and untitled notes too: hiding the chip
        // made a deadline the user had set look lost.
        bool show = !mini && !library && note.Due.HasValue && !note.Complete;
        if (note.Due is { } planned)
        {
            var now = DateTime.Now;
            bool late = planned < now;
            var text = late ? $"逾期 {Deadlines.Age(planned, now)}" : $"{Deadlines.When(planned, now)} {planned:HH:mm}";
            dueChipText.Text = text;
            dueChipText.Foreground = late ? Tone("Danger") : Strong;
            dueChip.SetResourceReference(Border.BackgroundProperty, late ? "Tint" : "Soft");
            dueChip.ToolTip = $"{Deadlines.Describe(planned, now)}\n点击修改；提醒可在「提醒与日历」中设置";
            System.Windows.Automation.AutomationProperties.SetName(dueChip, "截止日期 " + text);
        }
        dueChip.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    void DueMenu(FrameworkElement anchor, Note n)
    {
        var menu = Popup(anchor);
        var now = DateTime.Now;
        void Preset(string label, DateTime when) => Item(menu, label, () => SetDue(n, when));
        Preset("今天 18:00", now.Date.AddHours(18));
        Preset("今天 21:00", now.Date.AddHours(21));
        Preset("明天 09:00", now.Date.AddDays(1).AddHours(9));
        Preset("明天 18:00", now.Date.AddDays(1).AddHours(18));
        Preset("3 天后 18:00", now.Date.AddDays(3).AddHours(18));
        Preset("下周一 09:00", NextMonday(now).AddHours(9));
        Preset("下月 1 号 09:00", new DateTime(now.Year, now.Month, 1).AddMonths(1).AddHours(9));
        menu.Items.Add(new Separator());
        // Named for what it does: the presets above only cover the next few days, and this is the
        // way to pick any date and time, including months or years ahead.
        Item(menu, "选择日期和时间…（可跨月、跨年）", () => DueDialog(n));
        if (n.Due.HasValue) Item(menu, "清除截止日期", () => SetDue(n, null));
        menu.Items.Add(new Separator());
        Item(menu, "提醒与日历设置…", ReminderSettings);
        menu.IsOpen = true;
    }

    static DateTime NextMonday(DateTime now)
    {
        int ahead = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
        return now.Date.AddDays(ahead == 0 ? 7 : ahead);
    }

    void DueDialog(Note n)
    {
        var dialog = new Window
        {
            Title = "StepNote · 截止日期", Owner = this, Width = 400, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Paper, FontFamily = FontFamily, UseLayoutRounding = true
        };
        var p = new StackPanel { Margin = new Thickness(22, 19, 22, 20) };
        dialog.Content = p;
        p.Children.Add(Txt("设置截止日期", 18, true));
        var caption = Txt("支持「3月5日 18:00」「明天下午3点」「18:30」等写法，只填日期时默认 18:00。", 12, false, Muted);
        caption.Margin = new Thickness(0, 5, 0, 13);
        caption.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(caption);
        var start = n.Due ?? (DateTime.Now < DateTime.Today.AddHours(18) ? DateTime.Today.AddHours(18) : DateTime.Today.AddDays(1).AddHours(9));
        // Jump straight to any month instead of paging the calendar one month at a time.
        var monthRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 9) };
        p.Children.Add(monthRow);
        var date = new DatePicker
        {
            SelectedDate = start.Date, Width = 188, Height = 30, FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        System.Windows.Automation.AutomationProperties.SetName(date, "截止日期");
        var months = DateTime.Now.Date;
        foreach (var day in MonthJumps(months))
        {
            bool sameMonth = day.Year == months.Year && day.Month == months.Month;
            bool nextYearOnly = day.Month == 1 && day.Year == months.Year + 1;
            var label = nextYearOnly ? $"{day.Year} 年" : sameMonth ? "本月" : $"{day.Month} 月";
            var target = day;
            var jump = Btn(label, () => date.SelectedDate = DefaultDayForMonth(target, DateTime.Now));
            jump.FontSize = 12;
            jump.Padding = new Thickness(9, 4, 9, 4);
            jump.Margin = new Thickness(0, 0, 5, 5);
            jump.Foreground = Strong;
            jump.Background = Soft;
            System.Windows.Automation.AutomationProperties.SetName(jump,
                nextYearOnly ? "跳转到明年" : "跳转到 " + day.ToString("yyyy年M月"));
            monthRow.Children.Add(jump);
        }
        p.Children.Add(date);
        var timeRow = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        p.Children.Add(timeRow);
        var hour = new ComboBox
        {
            ItemsSource = Enumerable.Range(0, 24).Select(h => h.ToString("00")).ToList(),
            SelectedItem = start.Hour.ToString("00"), Width = 62, Height = 30,
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
        };
        var minute = new ComboBox
        {
            ItemsSource = Enumerable.Range(0, 60 / Deadlines.TimeStep).Select(i => (i * Deadlines.TimeStep).ToString("00")).ToList(),
            SelectedItem = (start.Minute / Deadlines.TimeStep * Deadlines.TimeStep).ToString("00"), Width = 62, Height = 30,
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
        };
        System.Windows.Automation.AutomationProperties.SetName(hour, "截止小时");
        System.Windows.Automation.AutomationProperties.SetName(minute, "截止分钟");
        Add(timeRow, hour, Dock.Left);
        var colon = Txt(" : ", 14, true, Muted);
        colon.Margin = Pad(4, 0);
        Add(timeRow, colon, Dock.Left);
        Add(timeRow, minute, Dock.Left);
        var quick = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        foreach (var lead in Deadlines.Leads)
        {
            var label = lead == TimeSpan.Zero ? "1 小时后" : Deadlines.Lead(lead).Replace("前", "") + "后";
            var offset = lead == TimeSpan.Zero ? TimeSpan.FromHours(1) : lead;
            var b = Btn(label, () =>
            {
                var when = Deadlines.RoundToFive(DateTime.Now.Add(offset));
                date.SelectedDate = when.Date;
                hour.SelectedItem = when.Hour.ToString("00");
                minute.SelectedItem = when.Minute.ToString("00");
            });
            b.FontSize = 12;
            b.Margin = new Thickness(0, 0, 6, 6);
            b.Foreground = Strong;
            b.Background = Soft;
            quick.Children.Add(b);
        }
        p.Children.Add(quick);
        var hint = Txt("", 12, false, Muted);
        hint.TextWrapping = TextWrapping.Wrap;
        hint.Margin = new Thickness(0, 2, 0, 0);
        p.Children.Add(hint);
        void Preview()
        {
            if (date.SelectedDate is not { } day) { hint.Text = "请选择日期"; return; }
            var when = Combine(day, hour.SelectedItem as string, minute.SelectedItem as string);
            hint.Text = Deadlines.Describe(when, DateTime.Now);
        }
        date.SelectedDateChanged += (_, _) => Preview();
        hour.SelectionChanged += (_, _) => Preview();
        minute.SelectionChanged += (_, _) => Preview();
        Preview();
        var text = new TextBox
        {
            Margin = new Thickness(0, 12, 0, 0), Padding = Pad(9, 7), FontSize = 13, BorderThickness = new Thickness(1),
            BorderBrush = Rule, Background = Chrome, Foreground = Ink, CaretBrush = Accent, MinHeight = 32
        };
        System.Windows.Automation.AutomationProperties.SetName(text, "截止时间文本");
        text.TextChanged += (_, _) =>
        {
            if (text.Text.Trim().Length == 0) { Preview(); return; }
            if (Deadlines.Parse(text.Text, DateTime.Now) is not { } when) { hint.Text = "无法识别，试试「明天 18:00」或「3月5日 18:00」"; return; }
            date.SelectedDate = when.Date;
            hour.SelectedItem = when.Hour.ToString("00");
            minute.SelectedItem = (when.Minute / Deadlines.TimeStep * Deadlines.TimeStep).ToString("00");
        };
        p.Children.Add(text);
        var row = Line();
        row.HorizontalAlignment = HorizontalAlignment.Right;
        row.Margin = new Thickness(0, 15, 0, 0);
        var cancel = Btn("取消", dialog.Close);
        cancel.Margin = new Thickness(0, 0, 8, 0);
        cancel.IsCancel = true;
        row.Children.Add(cancel);
        var save = Btn("保存", () =>
        {
            // A typed phrase wins over the pickers, so the user can just press Enter.
            var when = text.Text.Trim().Length > 0 ? Deadlines.Parse(text.Text, DateTime.Now) : date.SelectedDate is { } d ? Combine(d, hour.SelectedItem as string, minute.SelectedItem as string) : (DateTime?)null;
            if (when == null) { MessageBox.Show(dialog, "请选择一个日期和时间。"); return; }
            dialog.Close();
            SetDue(n, when);
        }, true);
        save.IsDefault = true;
        row.Children.Add(save);
        p.Children.Add(row);
        dialog.ShowDialog();
    }

    /// <summary>Deadline dialog for a note that is not the one being edited (opened from the library).</summary>
    void DueDialogFor(Note n)
    {
        if (n == note) { DueDialog(n); return; }
        var previous = note;
        note = n;
        try { DueDialog(n); }
        finally { note = previous; }
        if (library) { library = false; Build(); Library(); }
    }

    static DateTime Combine(DateTime day, string? hour, string? minute) =>
        new(day.Year, day.Month, day.Day, int.TryParse(hour, out var h) ? h : 18, int.TryParse(minute, out var m) ? m : 0, 0);

    /// <summary>
    /// The months the dialog offers as one-click jumps: this month plus the next eleven, then the
    /// following year. Pure so the set can be checked without opening the window.
    /// </summary>
    public static IReadOnlyList<DateTime> MonthJumps(DateTime today) =>
        Enumerable.Range(0, 12)
            .Select(i => new DateTime(today.Year, today.Month, 1).AddMonths(i))
            .Append(new DateTime(today.Year + 1, 1, 1))
            .ToList();

    /// <summary>
    /// The day a month jump should land on: keep today's day number when that month is long enough,
    /// otherwise its last day, so the 31st does not overflow into the following month.
    /// </summary>
    public static DateTime DefaultDayForMonth(DateTime month, DateTime today)
    {
        int day = Math.Min(today.Day, DateTime.DaysInMonth(month.Year, month.Month));
        return new DateTime(month.Year, month.Month, day);
    }

    /// <summary>Writes the deadline, saves both the note and the calendar feed, then redraws what is on screen.</summary>
    void SetDue(Note n, DateTime? when)
    {
        bool was = n.Due.HasValue;
        n.Due = when;
        if (n == note)
        {
            if (when.HasValue) n.Changed = DateTime.Now;
            Dirty(when.HasValue != was); Flush();
            Build();
        }
        else
        {
            try { store.Save(n); } catch (Exception) { Status("保存失败"); return; }
            if (library) { library = false; Build(); Library(); }
        }
        Status(when is { } d ? "截止 " + Deadlines.Describe(d, DateTime.Now) : "已清除截止日期");
        PushCalendar();
        RefreshTrayText();
    }

    /// <summary>A step deadline typed straight into the editor, e.g. "18:00" or "明天 09:30".</summary>
    void QuickStepDue(Part p)
    {
        var box = new Window
        {
            Title = "StepNote · 步骤截止时间", Owner = this, Width = 380, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Paper, FontFamily = FontFamily, UseLayoutRounding = true
        };
        var stack = new StackPanel { Margin = new Thickness(22, 19, 22, 20) };
        box.Content = stack;
        stack.Children.Add(Txt("这一步什么时候完成？", 17, true));
        var caption = Txt("例如「12:00」「明天 9:30」「周五 18:00」，也可以写「3月5日 18:00」或「2027-09-01 9:00」，留空取消。", 12, false, Muted);
        caption.Margin = new Thickness(0, 5, 0, 11);
        caption.TextWrapping = TextWrapping.Wrap;
        stack.Children.Add(caption);
        var field = new TextBox
        {
            Padding = Pad(9, 7), FontSize = 14, MinHeight = 32, BorderThickness = new Thickness(1),
            BorderBrush = Rule, Background = Chrome, Foreground = Ink, CaretBrush = Accent,
            Text = p.Due is { } due ? $"{Deadlines.When(due, DateTime.Now)} {due:HH:mm}" : ""
        };
        System.Windows.Automation.AutomationProperties.SetName(field, "步骤截止时间");
        stack.Children.Add(field);
        var hint = Txt("", 12, false, Muted);
        hint.Margin = new Thickness(0, 7, 0, 0);
        stack.Children.Add(hint);
        void Preview()
        {
            if (field.Text.Trim().Length == 0) { hint.Text = "将清除该步骤的截止时间"; return; }
            hint.Text = Deadlines.Parse(field.Text, DateTime.Now) is { } when ? "→ " + Deadlines.Describe(when, DateTime.Now) : "无法识别，试试「明天 9:30」或「3月5日 18:00」";
        }
        field.TextChanged += (_, _) => Preview();
        Preview();
        var buttons = Line();
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Margin = new Thickness(0, 14, 0, 0);
        var cancel = Btn("取消", box.Close);
        cancel.Margin = new Thickness(0, 0, 8, 0);
        cancel.IsCancel = true;
        buttons.Children.Add(cancel);
        var save = Btn("保存", () =>
        {
            var text = field.Text.Trim();
            if (text.Length == 0) { Snapshot(); p.Due = null; p.DueDone = false; box.Close(); Changed(); Flush(); return; }
            if (Deadlines.Parse(text, DateTime.Now) is not { } when) { MessageBox.Show(box, "请填写可识别的时间，例如「明天 9:30」。"); return; }
            box.Close();
            Snapshot(); p.Due = Deadlines.RoundToFive(when); p.DueDone = false; Changed(); Flush();
            Status("步骤截止 " + Deadlines.Describe(p.Due, DateTime.Now));
        }, true);
        save.IsDefault = true;
        buttons.Children.Add(save);
        stack.Children.Add(buttons);
        box.ShowDialog();
    }

    static string DueStepLabel(Part p, DateTime due) => due < DateTime.Now
        ? (p.DueDone ? "已过期完成" : "逾期 " + Deadlines.Age(due, DateTime.Now))
        : Deadlines.When(due, DateTime.Now) + " " + due.ToString("HH:mm");

    /// <summary>A small chip along the bottom-right of a step that carries its own deadline.</summary>
    FrameworkElement StepDueChip(Part p, DateTime due)
    {
        var text = Txt(DueStepLabel(p, due), 11, true);
        stepDueText[p] = text;
        bool late = due < DateTime.Now && !p.DueDone;
        text.Foreground = late ? Tone("Danger") : Strong;
        var chip = Rounded(Line(DrawIcon(late ? "clock" : "calendar", late ? Tone("Danger") : Body, 11), Spaced(text, 3)), late ? Tint : Soft, 6);
        chip.Padding = new Thickness(6, 0, 6, 0);
        chip.Margin = new Thickness(0, 2, 4, 2);
        chip.HorizontalAlignment = HorizontalAlignment.Right;
        chip.VerticalAlignment = VerticalAlignment.Bottom;
        chip.Cursor = Cursors.Hand;
        chip.Tag = p;
        chip.ToolTip = Deadlines.Describe(due, DateTime.Now) + (p.DueDone ? "（步骤已完成）" : "") + "\n点击修改这一步的截止时间";
        System.Windows.Automation.AutomationProperties.SetName(chip, "步骤截止 " + text.Text);
        chip.MouseLeftButtonUp += (_, e) => { e.Handled = true; QuickStepDue(p); };
        chip.Opacity = p.DueDone ? .45 : 1;
        stepDueChips.Add(chip);
        return chip;
    }

    /// <summary>Writes the open-notes deadline feed as a calendar file Windows Calendar can import.</summary>
    void PushCalendar()
    {
        try
        {
            var notes = CalendarExport.Eligible(store.Notes).ToList();
            if (notes.Count == 0)
            {
                if (File.Exists(AppPaths.RemindersCalendar)) File.Delete(AppPaths.RemindersCalendar);
                return;
            }
            CalendarExport.Save(AppPaths.RemindersCalendar, CalendarExport.Feed(notes, DateTime.Now, prefs.Lead.ToString()));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // The in-app reminders do not depend on the file; a read-only folder must not break saving.
        }
    }

    void RefreshDueBadges()
    {
        foreach (var chip in stepDueChips)
            if (chip.Tag is Part p) chip.Opacity = p.DueDone ? .45 : 1;
    }

    /// <summary>Mentions step deadlines that are already late or coming up in the open note.</summary>
    string StepSummary(Note n)
    {
        var late = n.LateSteps.ToList();
        var soon = n.OpenSteps.Where(p => p.Due >= DateTime.Now).OrderBy(p => p.Due).ToList();
        if (late.Count > 0) return $"{late.Count} 个步骤已逾期";
        if (soon.Count > 0)
        {
            var first = soon[0].Due!.Value;
            return first.Date == DateTime.Today ? $"{first:HH:mm} 有步骤到期" : $"步骤 {Deadlines.When(first, DateTime.Now)} {first:HH:mm} 到期";
        }
        return "";
    }
}
