using Microsoft.Data.Sqlite;
using Nimbo.Core;
using System.Text.Json;

namespace Nimbo.Storage;

public sealed partial class Shelf
{
    string RecoveryFolder=>Path.Combine(Root,"Recuperación");

    public string[] RecoveryDates()=>Directory.Exists(RecoveryFolder)?
        Directory.EnumerateFiles(RecoveryFolder,"????-??-??.sqlite").Select(p=>Path.GetFileNameWithoutExtension(p))
            .Where(s=>DateOnly.TryParseExact(s,"yyyy-MM-dd",out _)).OrderDescending().ToArray():[];

    public void DailyBackup()
    {
        var date=Organization.Day(DateTime.Today);
        Directory.CreateDirectory(RecoveryFolder);
        var final=Path.Combine(RecoveryFolder,date+".sqlite");
        if(File.Exists(final))return;
        var tmp=final+"."+Guid.NewGuid().ToString("N");
        try
        {
            using(var db=Connect())
            {
                using var exists=db.CreateCommand();
                exists.CommandText="SELECT 1 FROM works LIMIT 1";
                if(exists.ExecuteScalar()==null)return;
                using var dest=new SqliteConnection(new SqliteConnectionStringBuilder {DataSource=tmp,Pooling=false}.ToString());
                dest.Open();db.BackupDatabase(dest);
                using var check=dest.CreateCommand();
                check.CommandText="PRAGMA quick_check";
                if(check.ExecuteScalar() as string!="ok")throw new IOException("La copia automática no superó la verificación.");
            }
            try {File.Move(tmp,final);} catch(IOException) when(File.Exists(final)){return;}
            foreach(var old in RecoveryDates().Skip(3))File.Delete(Path.Combine(RecoveryFolder,old+".sqlite"));
        }
        finally{File.Delete(tmp);}
    }

    SqliteConnection RecoveryDb(string day)
    {
        if(!RecoveryDates().Contains(day))throw new InvalidDataException("Copia no disponible.");
        var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(RecoveryFolder,day+".sqlite"),Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString());
        db.Open();return db;
    }
    public Dictionary<string,string> RecoveryTitles(string day)
    {
        using var db=RecoveryDb(day);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT id,title FROM works ORDER BY title";
        using var reader=cmd.ExecuteReader();
        var titles=new Dictionary<string,string>();
        while(reader.Read())titles[reader.GetString(0)]=reader.GetString(1);
        return titles;
    }
    public Work RecoverWork(string day,string id)
    {
        using var db=RecoveryDb(day);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT content FROM works WHERE id=$id";cmd.Parameters.AddWithValue("$id",id);
        var work=JsonSerializer.Deserialize<Work>((string)cmd.ExecuteScalar()!,Json)!;
        work.Id=Guid.NewGuid().ToString();work.Title+=" (recuperada "+day+")";
        work.DailyChange.Clear();Save(work,0);return work;
    }
}
