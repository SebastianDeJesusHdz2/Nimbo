namespace Nimbo.Storage;

public sealed record MediaItem(string Key, string Name, string Labels);

public sealed partial class Shelf
{
    public HashSet<string> Backlinks(string id)
    {
        using var db = Connect();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT id FROM works WHERE EXISTS (
                SELECT 1 FROM json_each(content,'$.Links') WHERE json_extract(value,'$.WorkId')=$id
            )
            """;
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        var ids = new HashSet<string>();
        while (reader.Read()) ids.Add(reader.GetString(0));
        return ids;
    }

    public List<string> Uses(string key)
    {
        using var db=Connect();using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT title FROM works WHERE instr(content,$key)>0
            UNION ALL SELECT 'Universo · '||json_extract(content,'$.Name') FROM universes WHERE instr(content,$key)>0
            ORDER BY 1
            """;
        cmd.Parameters.AddWithValue("$key",key);
        using var rows=cmd.ExecuteReader();
        var result=new List<string>();
        while(rows.Read())result.Add(rows.GetString(0));
        return result;
    }

    public List<MediaItem> Images()
    {
        using var db = Connect();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT key,name,labels FROM resources";
        using var reader = cmd.ExecuteReader();
        var data = new Dictionary<string,MediaItem>();
        while (reader.Read())
            data[reader.GetString(0)] = new(reader.GetString(0), reader.GetString(1), reader.GetString(2));
        return Directory.EnumerateFiles(Media)
            .Where(p => Path.GetExtension(p).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Select(p => Path.GetFileName(p))
            .Select(key => data.TryGetValue(key, out var item) ? item : new MediaItem(key, key, ""))
            .ToList();
    }

    public void Describe(string key, string name, string labels, bool replace = true)
    {
        if (key != Path.GetFileName(key) || !File.Exists(Path.Combine(Media,key)))
            throw new InvalidDataException("La imagen ya no está disponible.");
        using var db = Connect();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO resources VALUES($key,$name,$labels) ON CONFLICT(key) DO " +
            (replace ? "UPDATE SET name=excluded.name,labels=excluded.labels" : "NOTHING");
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$name", string.IsNullOrWhiteSpace(name) ? key : name.Trim());
        cmd.Parameters.AddWithValue("$labels", string.Join(", ", Core.Organization.Tags(labels)));
        cmd.ExecuteNonQuery();
    }
}
