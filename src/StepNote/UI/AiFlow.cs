using System.Threading;
using System.Threading.Tasks;
namespace StepNote;

partial class PanelWindow
{
    sealed record Analysis(Note Target, AiProfile Profile, AiInput Input, Part? Parent, long Revision, bool New);
    long revision;
    Note? fresh;
    (Note Note, long Revision, string Text)? lastPaste;
    Border aiStrip = new();
    CancellationTokenSource? aiRequest;
    Task aiTask = Task.CompletedTask;
    Func<AiInput, CancellationToken, Task<List<Part>>>? verifyService;
    bool CanAnalyze => !library && !mini && !edge && !Drill && !Paragraph && !IsMemo && note.Type != "模板";
    bool Ready => Ai.Enabled && Ai.Active != null;
    // Only this draft can override the global paste setting. Never serialize the override.
    bool? draftOptIn, draftExpand;
    bool UseAiForPaste => Ready && (draftOptIn ?? Ai.AutoPaste);
    bool DraftExpand => draftExpand ?? Ai.Expand;
    void ResetDraftChoice() => draftOptIn = draftExpand = null;
    bool IsFresh => (fresh == note || note.Blank) && note.AiOriginal == null && !note.Finished &&
        note.Rows.All(p => !p.Done && p.Kind != "image");

    void CancelAi()
    {
        var pending = aiRequest;
        aiRequest = null;
        pending?.Cancel();
        aiStrip.Visibility = Visibility.Collapsed;
        aiStrip.Child = null;
    }

    // Intercept only a plain-text paste into a blank body, before local import rewrites it.
    bool AutoAnalyze(TextBox? target, IDataObject data)
    {
        if (!UseAiForPaste || !CanAnalyze || passing || aiRequest != null ||
            target != null && !pasteHandlers.ContainsKey(target)) return false;
        var text = data.GetData(DataFormats.UnicodeText) as string ?? "";
        if (!AiSteps.AutoEligible(Ai, note, true, text, draftOptIn) ||
            data.GetDataPresent(DataFormats.Bitmap) || data.GetDataPresent(DataFormats.FileDrop) ||
            data.GetDataPresent("PNG") || data.GetData(DataFormats.Html) is string rich && rich.Contains("<img", StringComparison.OrdinalIgnoreCase)) return false;
        StartAnalysis(new AiInput(text, DraftExpand), null, true);
        return true;
    }

    void StartAnalysis(AiInput input, Part? parent, bool isNew)
    {
        if (!CanAnalyze || !Ready || Ai.Active is not AiProfile profile) return;
        CancelAi();
        if (isNew && note.Blank)
        {
            // The exact submitted text is durable even if the window closes during the request.
            fresh = note;
            note.Rows = new() { new(input.Text) };
            note.Offset = note.Index = 0;
            Dirty(); Render();
        }
        if (!Flush()) return;
        var job = new Analysis(note, profile, input, parent, revision, isNew);
        aiTask = RunAnalysis(job);
    }

    bool StillHere(Analysis job) => note == job.Target && CanAnalyze && !passing && !closing &&
        (job.Parent == null || job.Parent.TopStep && note.Rows.Contains(job.Parent));

    async Task RunAnalysis(Analysis job)
    {
        if (!StillHere(job) || !Ready || job.Profile != Ai.Active) return;
        CancelAi();
        using var request = new CancellationTokenSource();
        aiRequest = request;
        var row = new DockPanel();
        Add(row, Btn("取消", CancelAi), Dock.Right);
        Add(row, DrawIcon("spark", Strong, 16), Dock.Left);
        var text = Txt("  " + job.Profile.Name + " 正在分析…", 12, true, Strong);
        row.Children.Add(text);
        aiStrip.Child = row;
        aiStrip.Visibility = Visibility.Visible;
        List<Part> result;
        try
        {
            if (testing)
            {
                if (verifyService == null) throw new InvalidOperationException("Missing mock service");
                result = await verifyService(job.Input, request.Token);
            }
            else
            {
                var key = AiCredentials.Read(job.Profile);
                if (key == null) throw new AiException("没有找到此服务的密钥，请前往 AI 设置。");
                result = await AiClient.Default.Analyze(job.Profile, key, job.Input, request.Token);
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            if (aiRequest == request && StillHere(job))
            {
                aiRequest = null;
                AiFailure(job, ex is AiException ? ex.Message : "分析失败，请检查服务配置和本机凭据。");
            }
            return;
        }
        finally
        {
            if (aiRequest == request)
            {
                aiRequest = null;
                aiStrip.Visibility = Visibility.Collapsed;
            }
        }
        if (request.IsCancellationRequested || !StillHere(job)) return;
        if (job.New && job.Revision == revision) ApplyResult(job, result);
        else
        {
            void Preview()
            {
                CancelAi();
                if (!StillHere(job)) return;
                var preview = ResultSheet(job, result);
                preview.ShowDialog();
            }
            // Do not steal focus from another app when a remote response arrives.
            if (IsActive && IsEnabled && IsVisible && !testing) Preview();
            else ShowNotice("分析完成，等待确认。", Btn("预览结果", Preview, true), Btn("取消", CancelAi));
        }
    }

    void ShowNotice(string message, params Button[] actions)
    {
        var panel = new StackPanel();
        panel.Children.Add(Caption(message, Body));
        var buttons = Line(actions);
        buttons.Margin = new Thickness(0, 6, 0, 0);
        panel.Children.Add(buttons);
        aiStrip.Child = panel;
        aiStrip.Visibility = Visibility.Visible;
    }

    void AiFailure(Analysis job, string message)
    {
        var retry = Btn("重新分析", () => { aiTask = RunAnalysis(job); }, true);
        var other = Btn("AI 设置", AiSettings);
        if (job.New)
        {
            other = Btn("本地分步", () =>
            {
                if (!StillHere(job)) return;
                CancelAi();
                if (revision != job.Revision)
                {
                    Status("已保留修改");
                    MessageBox.Show(this, "等待期间内容有变化，已保留你的修改。可从「…」选择按行分步。", "StepNote");
                    return;
                }
                var parsed = Import.Auto(job.Input.Text);
                if (parsed.Count == 0) parsed.Add(new(job.Input.Text, "step"));
                Snapshot();
                note.Rows = parsed;
                note.Index = Math.Max(0, parsed.FindIndex(x => x.TopStep));
                Changed(); Flush();
            });
        }
        ShowNotice(message + (job.New ? " 原文已保留。" : " 清单未修改。"), retry, other,
            ActionButton("close", "", "关闭", CancelAi));
    }

    void ApplyResult(Analysis job, List<Part> parts)
    {
        if (!StillHere(job)) return;
        if (job.Parent != null)
        {
            var add = AiSteps.Unique(note, job.Parent, parts);
            if (add.Count == 0) return;
            Snapshot();
            int index = note.Rows.IndexOf(job.Parent);
            int after = index + 1 + ChildCount(job.Parent);
            note.Rows.InsertRange(after, add);
            note.Index = index;
            Changed(); Flush(); NavigateTo(index);
            Status($"新增 {add.Count} 项");
            return;
        }
        AiSteps.Replace(note, job.Input.Text, parts, !job.New || revision != job.Revision);
        fresh = null;
        ResetDraftChoice();
        ResetAfterAnalysis();
    }

    void ResetAfterAnalysis()
    {
        undo.Clear();
        undoImage = false;
        lastPaste = null;
        Dirty();
        Build(); Flush();
    }

    void RestoreChecklist()
    {
        if (!CanAnalyze || note.Previous == null) return;
        if (MessageBox.Show(this, "恢复替换前的步骤、修改和勾选进度？当前版本会被覆盖。", "恢复上一版",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        note.Previous.Restore(note);
        ResetAfterAnalysis();
    }

    void OpenAnalysis(Part? parent = null, bool original = false)
    {
        if (!CanAnalyze) return;
        if (!original && !Ready) { AiSettings(); return; }
        if (aiRequest != null) { Status("请先取消分析"); return; }
        var dialog = InputSheet(parent, original);
        dialog.ShowDialog();
    }
}
