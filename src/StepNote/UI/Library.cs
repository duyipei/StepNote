namespace StepNote;
partial class PanelWindow
{
    bool dirty;
    void Dirty(bool content = true)
    {
        if (content) { revision++; undoImage = false; lastPaste = null; }
        if (!loaded || closing) return;
        if (content) { if (welcome != null) welcome.Visibility = Visibility.Collapsed; note.Changed = DateTime.Now; if (!mini) Status("正在保存…"); }
        dirty = true; timer.Stop(); timer.Start();
    }
    bool Flush()
    {
        timer.Stop();
        try
        {
            if (!note.Blank || dirty) store.Save(note);
            if (note.Type != "模板" && !note.Blank) prefs.Last = note.Id;
            store.Save(); dirty = false;
            if (!mini && !passing) Status(note.Type + " · 已保存");
            RefreshStepHint();
            return true;
        }
        catch (Exception ex)
        {
            Status("保存失败");
            if (!testing) MessageBox.Show(this, "请检查磁盘空间和写入权限。\n" + ex.Message, "未能保存，当前内容仍在窗口中");
            else throw;
            return false;
        }
    }
    void Open(Note n)
    {
        if (!Flush()) return;
        if (!store.Notes.Contains(n)) store.Notes.Add(n);
        ResetDraftChoice();
        fresh = n.Blank ? n : null;
        lastPaste = null;
        note = n; undo.Clear(); undoImage = false; library = clean = false; drillParent = null;
        if (mini) Mini(); else Build();
        Dirty(false);
    }
    void NewNote() => Open(new());
    void Collect()
    {
        if (note.Blank) { Status("请先输入内容"); return; }
        if (note.Type == "模板") { Start(note); return; }
        if (!Flush()) return;
        var t = note.Copy("模板"); store.Save(t); store.Notes.Add(t);
        Status("已收藏至步骤库");
    }
    void Start(Note n)
    {
        var x = n.Copy("任务"); x.Title += " · " + (store.Notes.Count(r => r.Source == n.Id) + 1);
        Open(x); Flush();
    }
    void Library()
    {
        if (!Flush()) return;
        if (Drill) LeaveDrill(false);
        if (mini) Mini();
        library = !library; if (library) { memoTab = IsMemo; query = ""; }
        Build();
    }
    void Clear(IEnumerable<Note> targets)
    {
        var all = targets.ToList(); if (all.Count == 0) return;
        if (MessageBox.Show(this, "将永久删除选中的 " + all.Count + " 条记录。其他独立任务和模板会保留。", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (!Flush()) return;
        store.Remove(all);
        if (all.Contains(note)) { ResetDraftChoice(); note = new(); store.Notes.Add(note); undo.Clear(); }
        Build();
    }
}
