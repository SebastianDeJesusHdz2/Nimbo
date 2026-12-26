using Nimbo.Core;
using Microsoft.Data.Sqlite;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nimbo.Storage;

public sealed partial class Shelf
{
    static IEnumerable<string> Assets(Work w)=>w.Chapters.SelectMany(c=>c.Images)
        .Concat(w.Glossary.Select(n=>n.ImagePath)).Append(w.CoverImage).Append(w.BackImage)
        .Concat(w.TexResources.Values).Concat(w.Editions.Select(f=>f.Key)).Where(k=>k!="").Distinct();

    static void CheckKey(string key)
    {
        if(!Regex.IsMatch(key,@"\A[0-9a-f]{64}(?:\.[a-z0-9_-]{1,20})?\z"))
            throw new InvalidDataException("Referencia de recurso no válida.");
    }

    public void Pack(Work work,string path)
    {
        using var zip=ZipFile.Open(path,ZipArchiveMode.Create);
        using(var json=zip.CreateEntry("obra.json").Open())JsonSerializer.Serialize(json,work,Json);
        foreach(var key in Assets(work))
        {
            CheckKey(key);
            zip.CreateEntryFromFile(Path.Combine(Media,key),"media/"+key,CompressionLevel.NoCompression);
        }
    }

    public Work Unpack(string path)
    {
        using var zip=ZipFile.OpenRead(path);
        var entry=zip.GetEntry("obra.json")??throw new InvalidDataException("Falta la obra.");
        if(entry.Length>64000000)throw new InvalidDataException("Manuscrito demasiado grande.");
        using var content=entry.Open();
        var work=JsonSerializer.Deserialize<Work>(content,Json)??throw new InvalidDataException("Obra vacía.");
        if(string.IsNullOrWhiteSpace(work.Title)||work.Chapters.Count==0 ||
            work.Chapters.Select(c=>c.Id).Distinct().Count()!=work.Chapters.Count ||
            work.Glossary.Select(n=>n.Id).Distinct().Count()!=work.Glossary.Count)
            throw new InvalidDataException("Revisa el título y los identificadores del proyecto.");
        if(work.Chapters.Any(c=>string.IsNullOrEmpty(c.Id) || c.PlainText==null || c.Title==null || c.Images==null)
            || work.Glossary.Any(n=>string.IsNullOrEmpty(n.Id) || n.Name==null) || work.Publication==null || work.Metadata==null
            || work.Profiles==null || work.Contact==null || work.DocumentFacts==null || work.Links==null || work.DailyChange==null
            || work.Description==null || work.Author==null || work.CoverImage==null || work.CoverColor==null || work.Labels==null)
            throw new InvalidDataException("El proyecto contiene datos incompletos.");
        work.Id=Guid.NewGuid().ToString();
        work.UseTexSource=false;
        work.TexDirectory="";
        var dir=Directory.CreateTempSubdirectory("nimbo-import-");
        try
        {
            long remaining=2147483648;
            var files=new List<string>();
            foreach(var key in Assets(work))
            {
                CheckKey(key);
                var resource=zip.GetEntry("media/"+key)??throw new InvalidDataException("Falta un recurso.");
                remaining-=resource.Length;
                if(remaining<0)throw new InvalidDataException("El proyecto supera 2 GB de recursos.");
                var file=Path.Combine(dir.FullName,key);
                resource.ExtractToFile(file);
                using var source=File.OpenRead(file);
                if(!key.StartsWith(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(source)),StringComparison.Ordinal))
                    throw new InvalidDataException("Un recurso está dañado.");
                files.Add(file);
            }
            foreach(var file in files)AddAsset(file);
        }
        finally {dir.Delete(true);}
        return work;
    }

    public void Backup(string path)
    {
        var stage=Directory.CreateTempSubdirectory("nimbo-snapshot-");
        try
        {
            var dbFile=Path.Combine(stage.FullName,"nimbo.sqlite");
            using(var db=Connect())
            using(var copy=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=dbFile,Pooling=false}.ToString()))
            {
                copy.Open();db.BackupDatabase(copy);
                using var check=copy.CreateCommand();check.CommandText="PRAGMA integrity_check";
                if(check.ExecuteScalar() as string!="ok")throw new IOException("La copia no superó la comprobación de integridad.");
            }
            using var zip=ZipFile.Open(path,ZipArchiveMode.Create);
            zip.CreateEntryFromFile(dbFile,"Biblioteca/nimbo.sqlite");
            foreach(var file in Directory.EnumerateFiles(Media))
                if(Regex.IsMatch(Path.GetFileName(file),@"^[0-9a-f]{64}(?:\.[^.]+)?$"))
                    zip.CreateEntryFromFile(file,"Biblioteca/media/"+Path.GetFileName(file),CompressionLevel.NoCompression);
            foreach(var file in Directory.EnumerateFiles(Root,"*.txt"))
                if(Path.GetFileName(file)!="diagnostico.log")zip.CreateEntryFromFile(file,"Biblioteca/"+Path.GetFileName(file));
        }
        finally {stage.Delete(true);}
    }

    public void RecoverSection(Work work,long snapshotId,string sectionId)
    {
        var past=Previous(work.Id,snapshotId);
        var old=past.Chapters.Single(c=>c.Id==sectionId);
        var index=work.Chapters.FindIndex(c=>c.Id==sectionId);
        if(index<0)work.Chapters.Add(old);
        else
        {
            old.ParentId=work.Chapters[index].ParentId;old.Order=work.Chapters[index].Order;
            work.Chapters[index]=old;
        }
        if(!work.Chapters.Any(c=>c.Id==old.ParentId))old.ParentId="";
    }
}
