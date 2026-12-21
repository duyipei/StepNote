using Microsoft.Data.Sqlite;
using System.Text.Json;
namespace StepNote;

/// <summary>Local SQLite persistence for notes, preferences and embedded screenshots.</summary>
public sealed class Store : IDisposable
{
    readonly SqliteConnection db;
    public List<Note> Notes = new();
    public Prefs P;
    public Store(string path)
    {
        Directory.CreateDirectory(path);
        db = new(new SqliteConnectionStringBuilder { DataSource = Path.Combine(path, "StepNote.db"), Pooling = false }.ToString());
        db.Open();
        using var c = db.CreateCommand();
        c.CommandText = "CREATE TABLE IF NOT EXISTS entries(id TEXT PRIMARY KEY, data TEXT NOT NULL);CREATE TABLE IF NOT EXISTS pictures(id TEXT PRIMARY KEY,png BLOB NOT NULL)";
        c.ExecuteNonQuery();
        c.CommandText = "SELECT id,data FROM entries";
        P = new();
        using var rd = c.ExecuteReader();
        while (rd.Read())
        {
            if (rd.GetString(0) == "prefs") P = JsonSerializer.Deserialize<Prefs>(rd.GetString(1))!;
            else Notes.Add(JsonSerializer.Deserialize<Note>(rd.GetString(1))!);
        }
    }
    public void Save(Note? n = null)
    {
        using var c = db.CreateCommand();
        c.CommandText = "INSERT OR REPLACE INTO entries VALUES($id,$d)";
        c.Parameters.AddWithValue("$id", n?.Id ?? "prefs");
        c.Parameters.AddWithValue("$d", n == null ? JsonSerializer.Serialize(P) : JsonSerializer.Serialize(n));
        c.ExecuteNonQuery();
    }
    public void Remove(IEnumerable<Note> targets)
    {
        var list = targets.ToList();
        using var tr = db.BeginTransaction();
        foreach (var n in list)
        {
            using var c = db.CreateCommand(); c.Transaction = tr;
            c.CommandText = "DELETE FROM entries WHERE id=$id"; c.Parameters.AddWithValue("$id", n.Id); c.ExecuteNonQuery();
        }
        using var clean = db.CreateCommand(); clean.Transaction = tr;
        clean.CommandText = "DELETE FROM pictures WHERE NOT EXISTS(SELECT 1 FROM entries WHERE instr(entries.data,pictures.id)>0)";
        clean.ExecuteNonQuery(); tr.Commit(); Notes.RemoveAll(list.Contains);
    }
    public Part Picture(BitmapSource bitmap, bool legacyTest = false)
    {
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bitmap));
        using var ms = new MemoryStream(); enc.Save(ms);
        var id = (legacyTest ? "" : "v2_") + Guid.NewGuid().ToString("N");
        using var c = db.CreateCommand(); c.CommandText = "INSERT INTO pictures VALUES($id,$png)";
        c.Parameters.AddWithValue("$id", id); c.Parameters.AddWithValue("$png", ms.ToArray()); c.ExecuteNonQuery();
        return new(id, "image");
    }
    public BitmapSource Image(string key)
    {
        using var c = db.CreateCommand(); c.CommandText = "SELECT png FROM pictures WHERE id=$id"; c.Parameters.AddWithValue("$id", key);
        using var ms = new MemoryStream((byte[])c.ExecuteScalar()!);
        var source = Import.Decode(ms);
        return key.Length == 32 ? Import.FixBitmap(source, true) : source;
    }
    public List<string> DetachedScreenshots()
    {
        using var c = db.CreateCommand();
        c.CommandText = "SELECT id FROM pictures WHERE length(id)=32 AND NOT EXISTS(SELECT 1 FROM entries WHERE instr(entries.data,pictures.id)>0) ORDER BY rowid";
        var keys = new List<string>();
        using (var rd = c.ExecuteReader()) while (rd.Read()) keys.Add(rd.GetString(0));
        return keys.Where(k => Image(k) is not BitmapImage).ToList();
    }
    public void Dispose() => db.Dispose();
}
