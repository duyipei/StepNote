namespace StepNote;
partial class PanelWindow
{
    // A level-1 row belongs to the closest top-level step above it, even after its own check
    // box was ticked. Only another top-level step ends the range.
    (int start, int end) ChildRange(int parent)
    {
        if (parent < 0 || parent >= note.Rows.Count || note.Rows[parent].ChildStep) return (-1, -1);
        int start = parent + 1;
        if (start >= note.Rows.Count || !note.Rows[start].ChildStep) return (-1, -1);
        int end = start;
        while (end < note.Rows.Count && note.Rows[end].ChildStep) end++;
        return (start, end);
    }
    (int start, int end) DrillChildRange() => drillParent == null ? (-1, -1) : ChildRange(note.Rows.IndexOf(drillParent));
    int NoteChildTotal() => note.Rows.Count(x => x.ChildStep);
    int NoteChildCount() => note.Rows.Count(x => x.ChildStep && x.Done);
    int ChildCount(Part parent)
    {
        var (start, end) = ChildRange(note.Rows.IndexOf(parent));
        return start < 0 ? 0 : end - start;
    }
    int DoneChildCount(Part parent)
    {
        var (start, end) = ChildRange(note.Rows.IndexOf(parent));
        return start < 0 ? 0 : note.Rows.GetRange(start, end - start).Count(x => x.Done);
    }
    void EnterDrill(Part parent)
    {
        if (parent.ChildStep || !parent.TopStep || library || mini || Paragraph || IsMemo) return;
        var (start, end) = ChildRange(note.Rows.IndexOf(parent));
        drillParent = parent;
        note.Offset = 0; note.ChildIndex = 0;
        if (start >= 0)
        {
            int current = note.Rows.ElementAtOrDefault(note.Index) is Part p && note.Rows.IndexOf(p) >= start && note.Rows.IndexOf(p) < end
                ? note.Index : start + Math.Clamp(note.ChildIndex, 0, end - start - 1);
            note.Index = current;
        }
        else note.Index = note.Rows.IndexOf(parent);
        Build();
        Dirty(false);
    }
    void LeaveDrill(bool rebuild = true)
    {
        if (drillParent == null) return;
        note.Offset = 0;
        note.Index = Math.Max(0, note.Rows.IndexOf(drillParent));
        drillParent = null;
        if (rebuild) Build();
    }
    void ToggleLevel(Part p)
    {
        if (p.ChildStep) Promote(p);
        else
        {
            int parent = -1;
            for (int j = note.Rows.IndexOf(p) - 1; j >= 0; j--) if (note.Rows[j].TopStep) { parent = j; break; }
            if (parent < 0) Status("第一步不能降为子步骤");
            else Demote(p);
        }
    }
    void Promote(Part p)
    {
        if (!p.ChildStep) return;
        int i = note.Rows.IndexOf(p);
        if (i < 0) return;
        var (start, end) = ChildRange(note.Rows.IndexOf(DirectParent(p)));
        Snapshot();
        // Keep the remaining siblings attached to the original parent: place the promoted step
        // immediately after the whole child group. A last child therefore keeps its position.
        int insert = end >= 0 && i >= start && i < end ? end : i;
        if (insert != i)
        {
            note.Rows.RemoveAt(i);
            note.Rows.Insert(Math.Clamp(insert - 1, 0, note.Rows.Count), p);
        }
        p.Level = 0;
        if (drillParent != null && (drillParent == p || !note.Rows.Contains(drillParent))) drillParent = null;
        note.Index = note.Rows.IndexOf(p);
        Changed(p);
    }
    Part DirectParent(Part child)
    {
        int i = note.Rows.IndexOf(child);
        for (int j = i - 1; j >= 0; j--) if (note.Rows[j].TopStep) return note.Rows[j];
        return child;
    }
    void Demote(Part p)
    {
        if (p.ChildStep) return;
        int i = note.Rows.IndexOf(p);
        if (i < 0) return;
        // The first main step has no parent; turning it into a child would orphan it.
        int parent = -1;
        for (int j = i - 1; j >= 0; j--) if (note.Rows[j].TopStep) { parent = j; break; }
        if (parent < 0) return;
        bool wasDrillParent = drillParent == p;
        if (wasDrillParent) LeaveDrill(false);
        Snapshot();
        p.Level = 1;
        // Keep the new child immediately after the previous main step so it stays in its group.
        if (parent != i - 1)
        {
            var (_, end) = ChildRange(parent);
            int insert = end < 0 ? parent + 1 : end;
            if (insert > i) insert--;
            note.Rows.RemoveAt(i); note.Rows.Insert(insert >= 0 ? insert : i, p);
        }
        note.Index = note.Rows.IndexOf(p); Changed();
        if (wasDrillParent) LeaveDrill();
    }
}
