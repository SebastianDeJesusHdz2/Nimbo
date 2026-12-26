using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Nimbo.Core;
using Nimbo.Storage;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    void Classification(StackPanel body, Work work)
    {
        var favorite = new CheckBox { Content = "★ Obra favorita", IsChecked = work.Favorite };
        favorite.IsCheckedChanged += (_, _) => { work.Favorite = favorite.IsChecked == true; Changed(); };
        body.Children.Add(favorite);
        Field(body, "Etiquetas separadas por comas", work.Labels,
            value => work.Labels = string.Join(", ", Organization.Tags(value)));
    }

    void Overview()
    {
        if (!TrySave() || current is not {} work) return;
        Navigate("Organizar");
        var body = Column(14);
        body.Children.Add(Kicker("Organizar   /   " + work.Type));
        body.Children.Add(Display(work.Title, 32));
        Classification(body, work);
        Field(body,"Colección",work.CollectionId,v=>work.CollectionId=v);
        body.Children.Add(Card(Connections(work)));
        page.Content=new ScrollViewer{Content=SheetOf(body,900)};
    }

    void Statistics()
    {
        if(!TrySave() || current is not {} work)return;
        Navigate("Estadísticas");
        var body=Column(14);
        body.Children.Add(Kicker("Estadísticas   /   "+work.Type));
        body.Children.Add(Display(work.Title,32));

        var sections = WorldModel.Ordered(work).Select(c => (Section:c, Words:Organization.Words(c.PlainText))).ToList();
        var total = sections.Sum(s => s.Words);
        var today = DateTime.Today;
        var delta = work.DailyChange.GetValueOrDefault(Organization.Day(today));
        var stats = Column(10);
        stats.Children.Add(Kicker("Escritura   /   Texto del manuscrito"));
        stats.Children.Add(Display($"{total:N0} palabras   ·   {Math.Ceiling(total/210d)} min de lectura", 23));
        var goals = new WrapPanel();
        void Goal(string caption, int value, int progress, Action<int> set)
        {
            var group = Column(5);
            group.Width = 245;
            group.Margin = new Thickness(0,0,20,8);
            var input = new NumericUpDown { Minimum = 0, Maximum = int.MaxValue, Increment = 100, Value = Math.Max(0,value), FormatString = "0" };
            var bar = new ProgressBar { Height = 5 };
            void Update(int goal)
            {
                bar.Maximum = Math.Max(1, goal);
                bar.Value = Math.Clamp(progress, 0, Math.Max(0,goal));
                bar.IsVisible = goal > 0;
            }
            Update(value);
            input.ValueChanged += (_, _) => {
                if (input.Value is not decimal number) return;
                set((int)number); Update((int)number); Changed();
            };
            group.Children.Add(Label(caption));
            group.Children.Add(input); group.Children.Add(bar);
            goals.Children.Add(group);
        }
        Goal("Meta de la obra",work.WordGoal,total,v=>work.WordGoal=v);
        Goal($"Meta diaria   ·   Hoy {delta:+#;-#;0}",work.DailyGoal,delta,v=>work.DailyGoal=v);
        stats.Children.Add(goals);
        stats.Children.Add(Label("Usa 0 para desactivar una meta. El balance diario suma las palabras añadidas y resta las eliminadas al guardar.",12));
        var week = new WrapPanel();
        for (var i=6; i>=0; i--)
        {
            var date = today.AddDays(-i);
            var value = work.DailyChange.TryGetValue(Organization.Day(date),out var change) ? $"{change:+#;-#;0}" : "—";
            var cell = Column(3); cell.Width=82;
            cell.Children.Add(Kicker(date.ToString("dd MMM")));
            cell.Children.Add(Label(value,17));
            week.Children.Add(cell);
        }
        stats.Children.Add(week);
        body.Children.Add(Card(stats));
        body.Children.Add(Kicker("Palabras por sección   /   Abrir en manuscrito"));
        foreach (var (section,count) in sections)
        {
            var goal = section.SectionGoal > 0 ? $" de {section.SectionGoal:N0}" : "";
            body.Children.Add(QuietAction($"{section.Title}   ·   {count:N0}{goal}",()=>{
                chapter=section; RememberSection(work,section); Editor();
            }));
        }
        page.Content = new ScrollViewer { Content = SheetOf(body, 900) };
    }

    record Destination(string Caption, WorkLink Link)
    {
        public override string ToString() => Caption;
    }

    static IEnumerable<Destination> Destinations(Work target)
    {
        yield return new("Obra completa",new(target.Id));
        foreach (var section in WorldModel.Ordered(target))
            yield return new("Sección · "+section.Title,new(target.Id,section.Id));
        if (target.IsNovel)
            foreach (var node in target.Glossary)
                yield return new("Ficha · "+node.Name,new(target.Id,"",node.Id));
    }

    void Follow(WorkLink link)
    {
        if (!TrySave()) return;
        var (target,revision) = shelf.Open(link.WorkId);
        if (!Destinations(target).Any(d=>d.Link==link))
            throw new InvalidDataException("La sección o ficha ya no existe.");
        if (link.ChapterId!="") RememberSection(target,target.Chapters.First(c=>c.Id==link.ChapterId));
        Open(target,revision);
        if (link.NodeId!="") Glossary(target.Glossary.First(n=>n.Id==link.NodeId));
    }

    StackPanel Connections(Work work)
    {
        var panel = Column(8);
        panel.Children.Add(Kicker("Enlaces entre documentos"));
        var entries = shelf.List().Where(e=>e.Id!=work.Id).OrderBy(e=>e.Title).ToList();
        var sources = shelf.Backlinks(work.Id);
        var cache = new Dictionary<string,Destination[]>();
        Destination[] Targets(string id)
        {
            if (!cache.TryGetValue(id,out var list))
                cache[id] = list = Destinations(shelf.Open(id).Work).ToArray();
            return list;
        }
        var choices = new WrapPanel();
        var titles = new ComboBox { Width=240, ItemsSource=entries.Select(e=>e.Title+" · "+e.Type+" · "+e.Author).ToArray(),PlaceholderText="Elige otra obra" };
        var details = new ComboBox { Width=260, PlaceholderText="Sección o ficha" };
        titles.SelectionChanged += (_,_) => Run(()=>{
            if (titles.SelectedIndex<0) return;
            details.ItemsSource=Targets(entries[titles.SelectedIndex].Id); details.SelectedIndex=0;
        });
        choices.Children.Add(titles); choices.Children.Add(details);
        var list = Column(5);
        void Refresh()
        {
            list.Children.Clear();
            foreach (var link in work.Links)
            {
                var entry = entries.Find(e=>e.Id==link.WorkId);
                var dest = entry==null ? null : Targets(link.WorkId).FirstOrDefault(d=>d.Link==link);
                var line = new DockPanel();
                var remove = QuietAction("Desvincular",()=>{work.Links.Remove(link);Changed();Refresh();});
                DockPanel.SetDock(remove,Dock.Right); line.Children.Add(remove);
                var go = QuietAction("",()=>Run(()=>Follow(link)));
                go.Content = Label((entry?.Title??"Obra ausente")+"   /   "+(dest?.Caption??"Destino no disponible"));
                go.IsEnabled=dest!=null;
                line.Children.Add(go); list.Children.Add(line);
            }
        }
        choices.Children.Add(Action("Enlazar",()=>{
            if (details.SelectedItem is not Destination selected || work.Links.Contains(selected.Link)) return;
            work.Links.Add(selected.Link); Changed(); Refresh();
        }));
        if (entries.Count>0) panel.Children.Add(choices);
        else panel.Children.Add(Label("Crea otra obra para enlazarla aquí."));
        panel.Children.Add(list); Refresh();
        panel.Children.Add(Kicker("Obras que enlazan aquí"));
        if (sources.Count==0) panel.Children.Add(Label("Sin enlaces entrantes.",12));
        foreach (var source in entries.Where(e=>sources.Contains(e.Id)))
            panel.Children.Add(QuietAction(source.Title,()=>Run(()=>Follow(new(source.Id)))));
        return panel;
    }
}
