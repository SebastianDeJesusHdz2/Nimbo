using Nimbo.Core;
using System.Text.Json;

namespace Nimbo.Application;

public interface IWorkRepository
{
    (Work Work, long Revision) Open(string id);
    long Save(Work work, long expectedRevision);
}

public sealed class ManuscriptSession(IWorkRepository repository)
{
    readonly Dictionary<Chapter,(string Text,int Count)> counts = new();
    int savedWords;
    int Count(Work work)
    {
        foreach (var removed in counts.Keys.Except(work.Chapters).ToArray()) counts.Remove(removed);
        return work.Chapters.Sum(section =>
        {
            if (!counts.TryGetValue(section, out var old) || old.Text != section.PlainText)
                counts[section] = (section.PlainText, Organization.Words(section.PlainText));
            return counts[section].Count;
        });
    }
    public Work? Current { get; private set; }
    public long Revision { get; private set; }
    public bool HasChanges { get; private set; }
    public void Open(Work work, long revision)
    {
        counts.Clear(); savedWords = Count(work);
        Current = work; Revision = revision; HasChanges = false;
    }
    public void Close()
    {
        Save();
        counts.Clear(); Current = null;
    }
    public void MarkChanged() => HasChanges = Current != null;
    public void Save()
    {
        if (Current == null || !HasChanges) return;
        Current.ModifiedAt = DateTimeOffset.Now.ToString("O");
        var words = Count(Current);
        var day = Organization.Day(DateTime.Today);
        var history = Current.DailyChange;
        if (words != savedWords)
            Current.DailyChange = new(history) { [day] = history.GetValueOrDefault(day) + words - savedWords };
        try { Revision = repository.Save(Current, Revision); }
        catch { Current.DailyChange = history; throw; }
        savedWords = words;
        HasChanges = false;
    }
    public Work Snapshot() => JsonSerializer.Deserialize<Work>(JsonSerializer.Serialize(Current ?? throw new InvalidOperationException("Abre una obra.")))!;
    public Work SaveCopy()
    {
        var copy = Snapshot();
        copy.DailyChange.Clear();
        copy.Id = Guid.NewGuid().ToString(); copy.Title += " (copia)";
        Open(copy, repository.Save(copy, 0)); return copy;
    }
}
