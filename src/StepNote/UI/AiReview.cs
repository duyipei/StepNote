namespace StepNote;
partial class PanelWindow
{
    AiSheet InputSheet(Part? parent, bool original)
    {
        bool refine = parent != null;
        bool expand = refine || original ? Ai.Expand : DraftExpand;
        bool context = false;
        var d = new AiSheet(this, refine ? "AI 细化步骤" : original ? "查看原文" : "AI 分析");
        if (refine)
        {
            d.AddBody(Txt("当前步骤", 12, false, Muted));
            d.AddBody(Well(Caption(parent!.Text, Ink, 14)), 5);
        }
        var source = original ? note.AiOriginal ?? "" :
            lastPaste is { } raw && raw.Note == note && raw.Revision == revision ? raw.Text :
            string.Join("\n", note.Rows.Where(r => r.Kind != "image").Select(r => r.Text));
        string label = refine ? "补充内容（选填）" : original ? "生成清单时提交的文字" : "本次发送的文字";
        d.AddBody(Txt(label, 13, true), refine ? 14 : 0);
        var input = AiField(label, refine ? "" : source, refine ? 101 : 165);
        input.IsReadOnly = original;
        bool edited = false;
        input.TextChanged += (_, _) => edited = true;
        var grid = new Grid();
        grid.Children.Add(input);
        var hint = Caption(refine ? "可粘贴教程，或说明你的环境和遇到的问题…" : "输入目标，或粘贴需要拆分的文字…");
        hint.IsHitTestVisible = false;
        hint.VerticalAlignment = VerticalAlignment.Top;
        grid.Children.Add(hint);
        void Hint() => hint.Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        input.TextChanged += (_, _) => Hint();
        Hint();
        d.AddBody(Well(grid), 7);
        if (!original) d.Loaded += (_, _) => { input.Focus(); input.CaretIndex = input.Text.Length; };
        if (refine)
            d.AddBody(AiToggle("同时参考当前清单的其他步骤", false, on => context = on, out _), 11);
        if (Ready)
        {
            d.AddBody(Txt("分析模式", 13, true), 15);
            d.AddBody(AiMode(expand, on => expand = on), 7);
            var p = Ai.Active!;
            d.AddBody(Caption($"发送至 {p.Name}  ·  {p.Model}\n{p.Address}"), 12);
        }
        if (original && note.Previous != null)
            d.ActionKey("恢复上一版", () => { d.Close(); RestoreChecklist(); });
        d.ActionKey("取消", d.Close);
        if (!Ready)
        {
            d.ActionKey("AI 设置", () => { d.Close(); AiSettings(); }, true);
            return d;
        }
        d.ActionKey(refine ? "生成子步骤" : original ? "重新分析" : "开始分析", () =>
        {
            if (string.IsNullOrWhiteSpace(parent?.Text ?? input.Text)) { d.Say("请先输入文字。", true); return; }
            var request = parent != null ? AiInput.ForStep(note, parent, input.Text, expand, context) :
                new AiInput(edited ? input.Text : source, expand);
            bool direct = !refine && !original && IsFresh;
            d.Close();
            StartAnalysis(request, parent, direct);
        }, true);
        return d;
    }

    AiSheet ResultSheet(Analysis job, List<Part> result)
    {
        var parent = job.Parent;
        var d = new AiSheet(this, parent != null ? "预览子步骤" : "预览新清单");
        var chosen = new HashSet<Part>();
        List<Part> items = parent == null ? result : AiSteps.Unique(note, parent, result);
        var captured = revision;
        if (parent != null)
        {
            d.AddBody(Caption(parent.Text, Ink, 15));
            var existing = note.Rows.Skip(note.Rows.IndexOf(parent) + 1).TakeWhile(p => !p.TopStep).Where(p => p.ChildStep).ToList();
            if (existing.Count > 0)
            {
                d.AddBody(Txt($"已有子步骤    {existing.Count(x => x.Done)}/{existing.Count} 完成", 12, false, Muted), 11);
                foreach (var p in existing) d.AddBody(Caption((p.Done ? "✓  " : "○  ") + p.Text, Body, 13), 5);
                d.AddBody(new Border { Height = 1, Background = Rule }, 14);
            }
            d.AddBody(Txt("建议新增   " + items.Count, 13, true), 14);
            if (items.Count < result.Count) d.AddBody(Caption($"已过滤 {result.Count - items.Count} 个重复项。"), 4);
            if (items.Count == 0) { d.ActionKey("关闭", d.Close, true); return d; }
        }
        else
        {
            d.AddBody(Well(Caption("确认后替换当前清单，新步骤从未完成开始。你可以在「查看原文」里恢复上一版。", Strong)));
            d.AddBody(Txt($"{items.Count(p => p.TopStep)} 个主步骤   ·   {items.Count(p => p.ChildStep)} 个子步骤", 13, true), 16);
        }
        d.ActionKey("取消", d.Close);
        var confirm = d.ActionKey("替换当前清单", () =>
        {
            if (!StillHere(job) || captured != revision) { d.Say("内容已变更，请取消后重新分析。", true); return; }
            d.Close();
            ApplyResult(job, parent == null ? items : items.Where(chosen.Contains).ToList());
        }, true);
        void Count()
        {
            confirm.Content = $"添加选中的 {chosen.Count} 项";
            confirm.IsEnabled = chosen.Count > 0;
            confirm.Opacity = chosen.Count > 0 ? 1 : .5;
        }
        int number = 0;
        foreach (var p in items)
        {
            if (parent != null)
            {
                chosen.Add(p);
                var row = AiToggle(p.Text, true, on => { if (on) chosen.Add(p); else chosen.Remove(p); Count(); }, out _);
                d.AddBody(Well(row, 9, 6), 7);
            }
            else
            {
                var text = Caption(p.ChildStep ? "·  " + p.Text : $"{++number}.  {p.Text}", p.ChildStep ? Body : Ink, p.ChildStep ? 13 : 14);
                if (p.TopStep) text.FontWeight = FontWeights.Medium;
                text.SetResourceReference(FontFamilyProperty, "ReadingFont");
                text.Padding = new Thickness(p.ChildStep ? 22 : 0, 0, 0, 0);
                d.AddBody(text, p.ChildStep ? 5 : 12);
            }
        }
        if (parent != null) Count();
        return d;
    }
}
