using Nimbo.Core;
using System.Text.Json;

namespace Nimbo.Storage;

public record Snapshot(long Id,long Revision,DateTime Time,string Label)
{
    public override string ToString() => $"{Time:g}   ·   r{Revision}   ·   {(Label==""?"Automática":Label)}";
}

public sealed partial class Shelf
{
    public List<(Universe World,long Revision)> Worlds(string work)
    {
        using var db=Connect(); using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT content,revision FROM universes
            WHERE EXISTS(SELECT 1 FROM json_each(content,'$.Works') WHERE value=$work)
            ORDER BY json_extract(content,'$.Name')
            """;
        cmd.Parameters.AddWithValue("$work",work);
        using var rows=cmd.ExecuteReader();
        var result=new List<(Universe,long)>();
        while(rows.Read()) result.Add((JsonSerializer.Deserialize<Universe>(rows.GetString(0),Json)!,rows.GetInt64(1)));
        return result;
    }

    public long SaveWorld(Universe world,long revision)
    {
        if (string.IsNullOrWhiteSpace(world.Name) || world.Works.Count==0)
            throw new InvalidDataException("Indica el nombre y al menos una obra.");
        using var db=Connect(); using var cmd=db.CreateCommand();
        cmd.CommandText=revision==0 ? "INSERT INTO universes VALUES($id,1,$data)" :
            "UPDATE universes SET content=$data,revision=revision+1 WHERE id=$id AND revision=$rev";
        cmd.Parameters.AddWithValue("$id",world.Id);
        cmd.Parameters.AddWithValue("$data",JsonSerializer.Serialize(world,Json));
        cmd.Parameters.AddWithValue("$rev",revision);
        if(cmd.ExecuteNonQuery()!=1) throw new IOException("El universo cambió en otra ventana. Vuelve a abrirlo.");
        return revision+1;
    }

    public void Checkpoint(string work,long revision,string label)
    {
        using var db=Connect(); using var cmd=db.CreateCommand();
        cmd.CommandText="""
            INSERT INTO snapshots(work,revision,stamp,label,content)
            SELECT id,revision,unixepoch(),$name,content FROM works WHERE id=$work AND revision=$rev
            """;
        cmd.Parameters.AddWithValue("$work",work);
        cmd.Parameters.AddWithValue("$rev",revision);
        cmd.Parameters.AddWithValue("$name",string.IsNullOrWhiteSpace(label)?"Borrador":label.Trim());
        if(cmd.ExecuteNonQuery()!=1) throw new IOException("La obra cambió en otra ventana. Vuelve a abrirla.");
    }

    public List<Snapshot> History(string work)
    {
        using var db=Connect(); using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT id,revision,stamp,label FROM snapshots WHERE work=$work ORDER BY id DESC";
        cmd.Parameters.AddWithValue("$work",work);
        using var rows=cmd.ExecuteReader();
        var result=new List<Snapshot>();
        while(rows.Read()) result.Add(new(rows.GetInt64(0),rows.GetInt64(1),
            DateTimeOffset.FromUnixTimeSeconds(rows.GetInt64(2)).LocalDateTime,rows.GetString(3)));
        return result;
    }

    public Work Previous(string work,long id)
    {
        using var db=Connect(); using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT content FROM snapshots WHERE id=$id AND work=$work";
        cmd.Parameters.AddWithValue("$work",work); cmd.Parameters.AddWithValue("$id",id);
        return JsonSerializer.Deserialize<Work>((string?)cmd.ExecuteScalar() ??
            throw new InvalidDataException("La versión ya no está disponible."),Json)!;
    }

    public Work RestoreCopy(string work,long id)
    {
        var copy=Previous(work,id);
        copy.Id=Guid.NewGuid().ToString();
        copy.Title+=" (restaurada)";
        copy.DailyChange.Clear();
        Save(copy,0);
        return copy;
    }
}
