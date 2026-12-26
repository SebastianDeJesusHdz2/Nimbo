namespace Nimbo.Core;

public sealed class Universe
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public HashSet<string> Works { get; set; } = [];
    public List<WorldCard> Cards { get; set; } = [];
    public List<WorldEdge> Edges { get; set; } = [];
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }

    public void Connect(WorldEdge edge)
    {
        if (edge.From==edge.To || !Cards.Any(c=>c.Id==edge.From) || !Cards.Any(c=>c.Id==edge.To))
            throw new InvalidDataException("Elige dos tarjetas distintas.");
        if (Edges.Any(e=>e.From==edge.From && e.To==edge.To && e.Kind==edge.Kind ||
            edge.Kind=="Pareja" && e.Kind==edge.Kind && e.From==edge.To && e.To==edge.From))
            throw new InvalidDataException("La relación ya existe.");
        if (edge.Kind=="Progenitor" && Ancestors(edge.From).Contains(edge.To))
            throw new InvalidDataException("La relación crearía un ciclo de ascendencia.");
        Edges.Add(edge);
    }

    public HashSet<string> Ancestors(string id)
    {
        var seen=new HashSet<string>();
        var pending=new Stack<string>();
        pending.Push(id);
        while (pending.TryPop(out var child))
            foreach (var e in Edges.Where(e=>e.Kind=="Progenitor" && e.To==child))
                if (seen.Add(e.From)) pending.Push(e.From);
        return seen;
    }

    public IEnumerable<WorldCard> Timeline(string? work, string? person, bool narrative)
    {
        var events=Cards.Where(c=>c.Kind=="Acontecimiento" &&
            (work==null || c.Source?.WorkId==work) &&
            (person==null || Edges.Any(e=>e.From==person && e.To==c.Id || e.To==person && e.From==c.Id)));
        return narrative ? events.OrderBy(c=>c.Order) :
            events.OrderBy(c=>string.IsNullOrWhiteSpace(c.Start)).ThenBy(c=>c.Start,StringComparer.Ordinal).ThenBy(c=>c.Order);
    }
}

public sealed record WorldEdge(string From,string To,string Kind,string Description);

public sealed class WorldCard
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public string Kind { get; set; } = "Nota";
    public string Text { get; set; } = "";
    public string Tone { get; set; } = "Azul";
    public string Group { get; set; } = "";
    public string Image { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public int Order { get; set; }
    public WorkLink? Source { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public override string ToString() => Title;
}
