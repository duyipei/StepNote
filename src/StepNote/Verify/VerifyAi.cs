using System.Threading.Tasks;
namespace StepNote;

partial class PanelWindow
{
    async Task VerifyAi(string dir, Action<bool, string> check, Action<string, FrameworkElement?> capture)
    {
        void Shot(string id, AiSheet window, Action? test = null)
        {
            window.Show();
            capture("ai-" + id, window);
            check(window.ActualHeight <= SystemParameters.WorkArea.Height && window.ActualWidth <= 409, "AI dialog fits: " + id);
            test?.Invoke();
            if (window.IsVisible) window.Close();
        }
        check(!Ai.Enabled && !Ai.AutoPaste && Ai.Active == null, "Offline by default");
        var p = new AiProfile(Guid.NewGuid().ToString("N"), "日常分步", "DeepSeek", "https://api.deepseek.com", "deepseek-flash");
        var q = new AiProfile(Guid.NewGuid().ToString("N"), "工作清单", "OpenAI", "https://api.openai.com/v1", "gpt-4.1-mini");
        Ai.Profiles.AddRange([p, q]);
        Ai.Enabled = true;
        Ai.ActiveId = p.Id;
        Ai.AutoPaste = true;
        Shape(386, 514, Left, Top);
        static T Find<T>(DependencyObject parent) where T : DependencyObject
        {
            var queue = new Queue<DependencyObject>();
            queue.Enqueue(parent);
            while (queue.TryDequeue(out var next))
            {
                if (next is T hit) return hit;
                foreach (var child in LogicalTreeHelper.GetChildren(next).OfType<DependencyObject>()) queue.Enqueue(child);
            }
            throw new InvalidOperationException("Missing " + typeof(T).Name);
        }
        verifyService = (sample, _) =>
        {
            check(sample == AiInput.Sample, "Connection test sends only built-in sample");
            return Task.FromResult(AiSteps.Parse("""{"steps":[{"text":"准备","children":["确认"]}]}""", false));
        };
        var profile = ProfileSheet(this, null);
        Shot("profile", profile, () =>
        {
            Find<PasswordBox>(profile.BodyPanel).Password = "test-only";
            ((Button)profile.Actions.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            check(profile.Message.Text.Contains("连接成功"), "Connection test presents hierarchy");
        });
        var settings = SettingsSheet();
        Shot("settings", settings, () =>
        {
            var choose = Find<Button>(((DockPanel)((Border)settings.BodyPanel.Children[4]).Child).Children[1]);
            choose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            check(Ai.Active == q, "Select a different service");
            var previous = Find<Button>(((DockPanel)((Border)settings.BodyPanel.Children[3]).Child).Children[1]);
            previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            check(Ai.Active == p, "Switch profiles without changing model");
        });
        NewNote();
        capture("ai-blank", this);
        var anthropic = new AiProfile(Guid.NewGuid().ToString("N"), "自定义服务", AiProfile.Messages, "https://example.com", "deepseek-flash");
        Shot("compatible", ProfileSheet(this, anthropic));
        const string original = "准备周五的团队会议，确认时间并预订会议室。\n\n发送会议邀请。";
        const string json = """{"steps":[{"text":"准备团队会议","children":["确认时间","预订会议室"]},{"text":"发送会议邀请","children":[]}]}""";
        var pending = new TaskCompletionSource<List<Part>>();
        int calls = 0;
        verifyService = (source, _) => { calls++; check(source.Text == original, "Exact paste source"); return pending.Task; };
        void PasteTask() => HandlePaste(editors[note.Rows[0]], () => new DataObject(DataFormats.UnicodeText, original));
        Ai.AutoPaste = false;
        NewNote();
        Shape(338, 550, Left, Top);
        capture("draft-local", this);
        var overrideBox = Find<CheckBox>(welcome!);
        check(!overrideBox.IsChecked!.Value && !UseAiForPaste, "New draft defaults to local");
        overrideBox.IsChecked = true;
        capture("draft-ai", this);
        check(UseAiForPaste && !Ai.AutoPaste, "Draft opt-in does not enable global auto");
        Shape(288, 276, Left, Top);
        capture("draft-compact", this);
        check(Find<CheckBox>(welcome!).IsChecked == true, "Override survives resize");
        Shape(338, 550, Left, Top);
        foreach (var theme in Appearance.All.Skip(1))
        {
            SelectTheme(theme);
            capture("draft-ai-" + theme.Id, this);
        }
        SelectTheme(Appearance.All[0]);
        PasteTask();
        check(calls == 1 && aiRequest != null, "Draft opt-in sends this paste");
        CancelAi();
        pending.SetResult(AiSteps.Parse(json, false)); await aiTask;
        pending = new();
        calls = 0;
        NewNote();
        check(!UseAiForPaste, "New note resets draft opt-in");
        Ai.AutoPaste = true;
        NewNote();
        Find<CheckBox>(welcome!).IsChecked = false;
        PasteTask();
        check(calls == 0 && Ai.AutoPaste, "Draft opt-out overrides global auto");
        NewNote();
        check(UseAiForPaste, "Global auto restored on next note");
        Shape(386, 514, Left, Top);
        NewMemo(); PasteTask();
        check(calls == 0, "Memo paste stays local");
        NewNote(); SwitchMode(true); PasteTask();
        check(calls == 0, "Paragraph paste stays local");
        NewNote(); HandlePaste(title, () => new DataObject(DataFormats.UnicodeText, original));
        check(calls == 0, "Title paste stays local");
        NewNote();
        Ai.AutoPaste = false;
        PasteTask();
        check(calls == 0 && lastPaste?.Text == original, "Manual keeps original without sending");
        var manual = InputSheet(null, false);
        Shot("input", manual, () =>
        {
            check(Find<TextBox>(manual.BodyPanel).Text.Replace("\r", "") == original, "Manual input uses exact original");
        });
        Ai.AutoPaste = true;
        PasteTask();
        check(calls == 0, "Nonblank paste stays local");
        NewNote(); PasteTask();
        check(calls == 1 && aiRequest != null && note.Rows.Single().Text == original, "Auto paste stages original");
        capture("ai-wait", this);
        CancelAi();
        pending.SetResult(AiSteps.Parse(json, false)); await aiTask;
        check(note.AiOriginal == null && note.Rows.Single().Text == original, "Cancellation ignores late response");
        pending = new();
        NewNote(); PasteTask();
        var prior = note;
        NewNote();
        pending.SetResult(AiSteps.Parse(json, false)); await aiTask;
        check(note.Blank && prior.Rows.Single().Text == original, "Switching notes ignores stale result");

        pending = new();
        NewNote(); PasteTask();
        editors[note.Rows[0]].AppendText("已修改");
        pending.SetResult(AiSteps.Parse(json, false)); await aiTask;
        capture("ai-changed", this);
        check(note.AiOriginal == null && note.Rows.Single().Text.EndsWith("已修改") && aiStrip.IsVisible, $"Edits during request require preview [count={note.Rows.Count},original={note.AiOriginal != null},modified={note.Rows[0].Text.EndsWith("已修改")},strip={aiStrip.Visibility}/{aiStrip.IsVisible},calls={calls}]");
        CancelAi();

        verifyService = (_, _) => Task.FromException<List<Part>>(new AiException("请求超时，请检查网络或稍后重试。"));
        NewNote(); PasteTask(); await aiTask; capture("ai-error", this);
        check(aiStrip.IsVisible && note.Rows.Single().Text == original, "AI error retains source");
        var buttons = (StackPanel)((StackPanel)aiStrip.Child).Children[1];
        ((Button)buttons.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check(!aiStrip.IsVisible && note.Rows.Count > 0, "Local fallback works");
        verifyService = (_, _) => Task.FromResult(AiSteps.Parse(json, false));
        NewNote(); PasteTask(); await aiTask;
        check(note.AiOriginal == original && note.Total == 2 && note.SubTotal == 2, "AI main and child steps");
        note.Title = "周五团队会议";
        note.Rows[1].Done = true;
        Build(); capture("ai-list", this);
        var parent = note.Rows[0];
        var input = AiInput.ForStep(note, parent, "会议需支持远程参会。", true, false);
        var job = new Analysis(note, p, input, parent, revision, false);
        Shot("refine", InputSheet(parent, false));
        var suggestions = AiSteps.Parse("""{"children":["确认时间","准备视频会议链接","测试音频设备","准备视频会议链接"]}""", true);
        var pick = ResultSheet(job, suggestions);
        Shot("children", pick, () =>
        {
            var last = (DockPanel)((Border)pick.BodyPanel.Children[^1]).Child;
            var cb = last.Children.OfType<CheckBox>().Single();
            var peer = new System.Windows.Automation.Peers.CheckBoxAutomationPeer(cb);
            ((System.Windows.Automation.Provider.IToggleProvider)peer).Toggle();
            ((Button)pick.Actions.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        check(note.SubTotal == 3 && note.SubCount == 1 && note.Rows[3].Text == "准备视频会议链接" && note.Rows[4].TopStep, "Selective deduped append with progress");
        var whole = new Analysis(note, p, new AiInput(original, true), null, revision, false);
        var preview = ResultSheet(whole, AiSteps.Parse(json, false));
        Shot("preview", preview, () => ((Button)preview.Actions.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
        check(note.Previous != null && note.SubCount == 0 && note.AiOriginal == original, "Reanalysis keeps previous version");
        Shot("source", InputSheet(null, true));
        using (var db = new Store(dir))
        {
            var reopened = db.Notes.Single(n => n.Id == note.Id);
            reopened.Previous!.Restore(reopened);
            check(reopened.SubTotal == 3 && reopened.SubCount == 1 && reopened.AiOriginal == original &&
                reopened.Previous == null && db.P.Ai.Active?.Model == p.Model, "Persist source, profiles and recover checklist after restart");
        }
        foreach (var theme in Appearance.All)
        {
            SelectTheme(theme);
            Shot("settings-" + theme.Id, SettingsSheet());
            Shot("refine-" + theme.Id, InputSheet(parent, false));
            if (theme.Id == "D") Shot("profile-dark", ProfileSheet(this, p));
        }
        Shape(288, 325, Left, Top); capture("ai-narrow", this);
        foreach (var width in new[] { 340, 368, 430 })
        {
            Shape(width, 450, Left, Top); capture("ai-width-" + width, this);
        }
        SelectTheme(Appearance.All[0]);
        verifyService = null;
    }
}
