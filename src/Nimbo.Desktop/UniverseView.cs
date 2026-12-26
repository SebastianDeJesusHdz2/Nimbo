using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Nimbo.Core;
using Nimbo.Storage;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    static readonly string[] WorldKinds=["Nota","Personaje","Lugar","Cultura","Organización","Acontecimiento","Imagen","Documento"];
    static readonly string[] RelationshipKinds=["Relacionado","Progenitor","Pareja","Amistad","Rivalidad","Pertenece a","Participa en","Causa","Viaja a"];

    async Task<bool> WorldForm(string title,StackPanel form,Func<bool> accept,string submit="Guardar")
    {
        var dialog=new Window { Title=title,Width=510,Height=560,Background=Sheet,WindowStartupLocation=WindowStartupLocation.CenterOwner };
        var error=Label("",13);
        var body=new DockPanel { Margin=new Thickness(22) };
        var footer=Column(6);
        var buttons=Row();
        buttons.Children.Add(Action(submit,()=>{
            try { if(accept())dialog.Close(true); }
            catch(Exception e){error.Text=e.Message;}
        }));
        buttons.Children.Add(QuietAction("Cancelar",()=>dialog.Close(false)));
        footer.Children.Add(error);footer.Children.Add(buttons);
        DockPanel.SetDock(footer,Dock.Bottom);body.Children.Add(footer);
        form.Children.Insert(0,Display(title,25));
        body.Children.Add(new ScrollViewer{Content=form});dialog.Content=body;
        return await dialog.ShowDialog<bool>(this);
    }

    async Task ConfigureWorld(Universe? existing=null,long revision=0)
    {
        var work=current!;
        var world=existing??new Universe { Name=work.Title,Works=[work.Id] };
        var form=Column();
        var name=new TextBox {Text=world.Name,Watermark="Nombre del universo"};
        form.Children.Add(name);
        form.Children.Add(Label("Obras que comparten este universo. Las tarjetas existentes conservan su vínculo si quitas una obra."));
        var members=new Dictionary<string,CheckBox>();
        foreach(var entry in shelf.List())
        {
            var box=new CheckBox {Content=entry.Title+"   ·   "+entry.Type,IsChecked=world.Works.Contains(entry.Id),IsEnabled=entry.Id!=work.Id};
            members.Add(entry.Id,box);form.Children.Add(box);
        }
        if(await WorldForm(existing==null?"Crear universo":"Obras del universo",form,()=>{
            if(string.IsNullOrWhiteSpace(name.Text))throw new InvalidDataException("Escribe un nombre.");
            var updated=new Universe {Id=world.Id,Name=name.Text.Trim(),Cards=world.Cards,Edges=world.Edges,
                Zoom=world.Zoom,X=world.X,Y=world.Y,Works=members.Where(m=>m.Value.IsChecked==true).Select(m=>m.Key).ToHashSet()};
            shelf.SaveWorld(updated,revision);return true;
        })) UniversePage(world.Id);
    }

    void UniversePage(string? id=null,string mode="Lienzo")
    {
        if(!TrySave() || current is not {} work)return;
        var worlds=shelf.Worlds(work.Id);
        Navigate("Universo");
        if(worlds.Count==0)
        {
            var welcome=Column(16);
            welcome.Children.Add(Kicker("Universo   /   "+work.Title));
            welcome.Children.Add(Display("Un mundo para tus historias",33));
            welcome.Children.Add(Label("Traza relaciones entre personajes, reúne imágenes y ordena acontecimientos. Puedes compartir el mismo universo con varias obras y abrir sus fichas desde el lienzo."));
            welcome.Children.Add(Action("Crear universo",async()=>await Guard(()=>ConfigureWorld())));
            page.Content=new ScrollViewer{Content=SheetOf(welcome,720)}; return;
        }
        var index=Math.Max(0,worlds.FindIndex(w=>w.World.Id==id));
        var (world,revision)=worlds[index];
        var entries=shelf.List().ToDictionary(e=>e.Id);
        var sources=new Dictionary<string,Work>();
        Work? Source(string key)
        {
            if(!entries.ContainsKey(key))return null;
            if(!sources.TryGetValue(key,out var source))sources[key]=source=key==work.Id?work:shelf.Open(key).Work;
            return source;
        }
        var targets=new Dictionary<WorkLink,string>();
        var nodes=new Dictionary<WorkLink,Node>();
        foreach(var key in world.Works.Concat(world.Cards.Select(c=>c.Source?.WorkId).OfType<string>()).Distinct())
        {
            if(Source(key) is not {} target)continue;
            targets[new(key)]=target.Title;
            foreach(var c in target.Chapters)targets[new(key,c.Id)]=c.Title;
            if(target.IsNovel)foreach(var node in target.Glossary)
            {
                var link=new WorkLink(key,"",node.Id);
                targets[link]=node.Name; nodes[link]=node;
            }
        }
        string Caption(WorldCard c)=>c.Source==null?c.Title:!targets.TryGetValue(c.Source,out var title)?
            "⚠ "+c.Title:c.Kind=="Acontecimiento"?c.Title:title;
        void Save()
        {
            try {revision=shelf.SaveWorld(world,revision);status.Text="Universo guardado";}
            catch {UniversePage(world.Id,mode);throw;}
        }
        void Refresh(){Save();UniversePage(world.Id,mode);}
        var root=new DockPanel();
        var top=Column(6);
        top.Margin=new Thickness(0,0,0,9);
        DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        var header=new WrapPanel();
        var picker=new ComboBox {ItemsSource=worlds.Select(w=>w.World.Name).ToArray(),SelectedIndex=index,MaxWidth=240};
        picker.SelectionChanged+=(_,_)=>Run(()=>{if(picker.SelectedIndex>=0)UniversePage(worlds[picker.SelectedIndex].World.Id,mode);});
        header.Children.Add(picker);
        header.Children.Add(QuietAction("Obras…",async()=>await Guard(()=>ConfigureWorld(world,revision))));
        header.Children.Add(QuietAction("+ Universo",async()=>await Guard(()=>ConfigureWorld())));
        foreach(var tab in new[]{"Lienzo","Relaciones","Familia","Cronología"})
        {
            var button=QuietAction(tab,()=>Run(()=>UniversePage(world.Id,tab)));
            if(tab==mode){button.Background=Sheet;button.Foreground=Accent;}
            header.Children.Add(button);
        }
        top.Children.Add(header);
        var tools=new WrapPanel();top.Children.Add(tools);
        WorldBoard? board=null;
        async Task Edit(WorldCard? card=null,string image="")
        {
            var isNew=card==null;
            var center=board?.Center??new Point(60,60);
            card??=new WorldCard {Kind=image!=""?"Imagen":mode=="Cronología"?"Acontecimiento":mode=="Familia"?"Personaje":"Nota",
                X=center.X,Y=center.Y,Image=image,Order=world.Cards.Count+1};
            if(isNew)while(world.Cards.Any(c=>Math.Abs(c.X-card.X)<210 && Math.Abs(c.Y-card.Y)<110))card.X+=260;
            var form=Column(8);
            var kind=new ComboBox {ItemsSource=WorldKinds,SelectedItem=card.Kind};
            var name=new TextBox {Text=card.Title,Watermark="Título o nombre"};
            var memo=new TextBox {Text=card.Text,Watermark="Notas, contexto o descripción",AcceptsReturn=true,MinHeight=72,TextWrapping=TextWrapping.Wrap};
            var group=new TextBox {Text=card.Group,Watermark="Grupo de tarjetas"};
            form.Children.Add(kind);form.Children.Add(name);form.Children.Add(memo);form.Children.Add(group);
            var tone=card.Tone;
            Choice(form,"Color de tarjeta",["Azul","Oliva","Vino","Violeta","Cobre","Grafito"],tone,v=>tone=v);
            var dates=Column(6);
            var start=new TextBox {Text=card.Start,Watermark="Inicio · AAAA, AAAA-MM o AAAA-MM-DD"};
            var end=new TextBox {Text=card.End,Watermark="Fin opcional"};
            var order=new NumericUpDown {Minimum=0,Maximum=int.MaxValue,Value=card.Order,FormatString="0"};
            dates.Children.Add(start);dates.Children.Add(end);dates.Children.Add(Label("Orden narrativo"));dates.Children.Add(order);
            dates.IsVisible=card.Kind=="Acontecimiento";kind.SelectionChanged+=(_,_)=>dates.IsVisible=kind.SelectedItem as string=="Acontecimiento";
            form.Children.Add(dates);
            form.Children.Add(Label("Origen · obra, sección o ficha. Los eventos conservan su propio título.",12));
            var links=targets.Where(t=>world.Works.Contains(t.Key.WorkId)||t.Key==card.Source).Select(t=>new Destination(
                entries[t.Key.WorkId].Title+" / "+(t.Key.NodeId!=""?"Ficha · ":t.Key.ChapterId!=""?"Sección · ":"")+t.Value,t.Key)).ToList();
            if(card.Source!=null && !targets.ContainsKey(card.Source))links.Add(new("Destino ausente · "+card.Title,card.Source));
            var sourceBox=new ComboBox {ItemsSource=new[]{"Sin enlace"}.Concat(links.Select(l=>l.Caption)).ToArray(),
                SelectedIndex=links.FindIndex(d=>d.Link==card.Source)+1,HorizontalAlignment=HorizontalAlignment.Stretch};
            form.Children.Add(sourceBox);
            if(card.Image!="" && Thumbnail(Path.Combine(shelf.Media,Path.GetFileName(card.Image)),220,90) is {} art)form.Children.Add(art);
            if(await WorldForm(isNew?"Nueva tarjeta":"Editar tarjeta",form,()=>{
                var source=sourceBox.SelectedIndex>0?links[sourceBox.SelectedIndex-1].Link:null;
                var title=name.Text?.Trim()??"";
                if(title=="" && source!=null)title=targets.GetValueOrDefault(source,"");
                if(title=="")throw new InvalidDataException("Escribe un título o elige un origen.");
                var type=(string)kind.SelectedItem!;
                if(type=="Acontecimiento")
                {
                    static bool DateOk(string? value)=>string.IsNullOrWhiteSpace(value) || DateTime.TryParseExact(value.Trim(),
                        ["yyyy","yyyy-MM","yyyy-MM-dd"],System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _);
                    if(!DateOk(start.Text)||!DateOk(end.Text))throw new InvalidDataException("Usa AAAA, AAAA-MM o AAAA-MM-DD.");
                    if(!string.IsNullOrWhiteSpace(end.Text) && string.CompareOrdinal(start.Text?.Trim(),end.Text.Trim().PadRight(10,'9'))>0)
                        throw new InvalidDataException("El inicio debe preceder al fin.");
                }
                card.Tone=tone;card.Source=source;card.Title=title;card.Kind=type;card.Group=group.Text?.Trim()??"";card.Text=memo.Text??"";
                card.Start=dates.IsVisible?start.Text?.Trim()??"":"";
                card.End=dates.IsVisible?end.Text?.Trim()??"":"";
                card.Order=(int)(order.Value??0);
                if(isNew)world.Cards.Add(card);
                return true;
            }))
            {
                if(isNew && board!=null && mode=="Lienzo"){world.X=board.Bounds.Width/2-(card.X+104)*world.Zoom;world.Y=board.Bounds.Height/2-(card.Y+53)*world.Zoom;Refresh();}
                else Refresh();
            }
        }
        void Launch(WorldCard c)=>Run(()=>Follow(c.Source!));
        tools.Children.Add(Action("+ Tarjeta",async()=>await Guard(()=>Edit())));
        if(mode=="Lienzo")
        {
            tools.Children.Add(QuietAction("+ Imagen",async()=>await Guard(()=>ShowResources(key=>_ = Guard(()=>Edit(null,key))))));
            tools.Children.Add(QuietAction("Documentos…",async()=>await Guard(async()=>{
                var form=Column(4);
                var options=new Dictionary<WorkLink,CheckBox>();
                foreach(var source in world.Works.Select(Source).OfType<Work>())
                {
                    foreach(var link in source.Links.Prepend(new WorkLink(source.Id)))
                    {
                        if(options.ContainsKey(link) || world.Cards.Any(c=>c.Source==link) || !targets.ContainsKey(link))continue;
                        var label=entries[link.WorkId].Title;
                        if(link.NodeId!="" || link.ChapterId!="")label+="   /   "+targets[link];
                        options[link]=new CheckBox {Content=label};
                        form.Children.Add(options[link]);
                    }
                }
                if(options.Count==0) form.Children.Add(Label("Las obras disponibles ya tienen tarjeta. Añade más obras desde Obras…"));
                if(await WorldForm("Obras y destinos enlazados",form,()=>options.Values.Any(b=>b.IsChecked==true),"Añadir"))
                {
                    var start=board!.Center;
                    var i=0;
                    foreach(var pair in options.Where(o=>o.Value.IsChecked==true))
                    {
                        var x=start.X-285+285*(i%3);
                        var y=start.Y+170*(i/3);
                        while(world.Cards.Any(c=>Math.Abs(c.X-x)<210 && Math.Abs(c.Y-y)<110))y+=170;
                        world.Cards.Add(new WorldCard {Kind="Documento",Title=targets[pair.Key],Source=pair.Key,X=x,Y=y});
                        i++;
                    }
                    Refresh();
                }
            })));
            tools.Children.Add(QuietAction("Fichas del glosario…",async()=>await Guard(async()=>{
                var form=Column(4);
                var choices=new Dictionary<WorkLink,CheckBox>();
                foreach(var (link,node) in nodes.Where(n=>world.Works.Contains(n.Key.WorkId)&&world.Cards.All(c=>c.Source!=n.Key)))
                {
                    var check=new CheckBox {Content=entries[link.WorkId].Title+"   /   "+node.Name};
                    choices[link]=check;form.Children.Add(check);
                }
                if(choices.Count==0)form.Children.Add(Label("No quedan fichas por añadir. Comparte el universo con una novela que tenga glosario."));
                if(await WorldForm("Vincular fichas",form,()=>choices.Values.Any(c=>c.IsChecked==true),"Vincular"))
                {
                    int i=0;
                    var origin=board!.Center;
                    foreach(var (link,check) in choices.Where(p=>p.Value.IsChecked==true))
                    {
                        var node=nodes[link];
                        var x=origin.X-260+(i%3)*260;var y=origin.Y-100+(i/3)*155;
                        while(world.Cards.Any(c=>Math.Abs(c.X-x)<210 && Math.Abs(c.Y-y)<110))y+=155;
                        world.Cards.Add(new WorldCard {Title=node.Name,Source=link,Kind=WorldKinds.Contains(node.NodeKind)?node.NodeKind:"Nota",X=x,Y=y});
                        i++;
                    }
                    Refresh();
                }
            })));
        }
        var view=new Universe {Cards=world.Cards,Edges=[..world.Edges],Zoom=world.Zoom,X=world.X,Y=world.Y};
        var documents=world.Cards.Where(c=>c.Source!=null).GroupBy(c=>c.Source!).ToDictionary(g=>g.Key,g=>g.First());
        foreach(var source in sources.Values)
        {
            if(!documents.TryGetValue(new(source.Id),out var origin))continue;
            foreach(var link in source.Links)
                if(documents.TryGetValue(link,out var dest) && origin!=dest)
                    view.Edges.Add(new(origin.Id,dest.Id,"Enlace","Desde Organizar"));
        }
        var linked=world.Cards.Where(c=>c.Source?.NodeId.Length>0).GroupBy(c=>c.Source!).ToDictionary(g=>g.Key,g=>g.First());
        foreach(var (link,c) in linked)
        {
            if(!nodes.TryGetValue(link,out var n))continue;
            foreach(var related in n.RelatedIds)
                if(linked.TryGetValue(new(link.WorkId,"",related),out var other) && !view.Edges.Any(e=>e.From==c.Id&&e.To==other.Id))
                    view.Edges.Add(new(c.Id,other.Id,n.RelationRoles.GetValueOrDefault(related,"Glosario"),"Del glosario"));
        }
        if(mode=="Cronología")
        {
            var byWork=world.Works.Where(entries.ContainsKey).ToList();
            var people=world.Cards.Where(c=>c.Kind=="Personaje").ToArray();
            var book=new ComboBox {ItemsSource=new[]{"Todas las obras"}.Concat(byWork.Select(k=>entries[k].Title)).ToArray(),SelectedIndex=0,MaxWidth=180};
            var person=new ComboBox {ItemsSource=new[]{"Todos los personajes"}.Concat(people.Select(Caption)).ToArray(),SelectedIndex=0,MaxWidth=180};
            var sort=new ComboBox {ItemsSource=new[]{"Fecha","Orden narrativo"},SelectedIndex=0};
            tools.Children.Add(book);tools.Children.Add(person);tools.Children.Add(sort);
            var list=Column();
            void Timeline()
            {
                list.Children.Clear();
                foreach(var c in view.Timeline(book.SelectedIndex>0?byWork[book.SelectedIndex-1]:null,
                    person.SelectedIndex>0?people[person.SelectedIndex-1].Id:null,sort.SelectedIndex==1))
                {
                    var row=Column(6);
                    row.Children.Add(Kicker($"N.º {c.Order}   /   {(c.Start==""?"Sin fecha":c.Start)}"+(c.End==""?"":" — "+c.End)));
                    row.Children.Add(Display(Caption(c),24));row.Children.Add(Label(c.Text));
                    var buttons=Row();buttons.Children.Add(QuietAction("Editar",async()=>await Guard(()=>Edit(c))));
                    if(c.Source!=null && targets.ContainsKey(c.Source))buttons.Children.Add(QuietAction("Abrir origen",()=>Launch(c)));
                    row.Children.Add(buttons);list.Children.Add(Card(row));
                }
                if(list.Children.Count==0)list.Children.Add(Label("Sin acontecimientos para esta selección. Añade una tarjeta de acontecimiento y vincúlala con personajes desde el lienzo."));
            }
            book.SelectionChanged+=(_,_)=>Timeline();person.SelectionChanged+=(_,_)=>Timeline();sort.SelectionChanged+=(_,_)=>Timeline();
            Timeline();root.Children.Add(new ScrollViewer{Content=list});page.Content=root;return;
        }
        var family=mode=="Familia";
        var originals=world.Cards.ToDictionary(c=>c.Id);
        if(family)
        {
            view.X=view.Y=15;view.Zoom=.95;
            view.Edges=world.Edges.Where(e=>e.Kind is "Progenitor" or "Pareja").ToList();
            var members=view.Edges.SelectMany(e=>new[]{e.From,e.To}).ToHashSet();
            var columns=new Dictionary<int,int>();
            var levels=new Dictionary<string,int>();
            int Level(string key)
            {
                if(levels.TryGetValue(key,out var value))return value;
                return levels[key]=view.Edges.Where(e=>e.Kind=="Progenitor"&&e.To==key)
                    .Select(e=>Level(e.From)+1).DefaultIfEmpty(0).Max();
            }
            view.Cards=[];
            foreach(var card in world.Cards.Where(c=>members.Contains(c.Id)||c.Kind=="Personaje"))
            {
                int level=Level(card.Id),col=columns.GetValueOrDefault(level);
                columns[level]=col+1;
                view.Cards.Add(new WorldCard {Id=card.Id,Title=card.Title,Source=card.Source,Text=card.Text,
                    Kind=card.Kind,Tone=card.Tone,Image=card.Image,X=col*295,Y=level*190});
            }
        }
        var search=new TextBox {Watermark="Filtrar tarjetas o grupos",Width=190};
        tools.Children.Add(search);
        var bottom=Column(5);bottom.Margin=new Thickness(0,8,0,0);
        DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
        async Task Relate(WorldCard a,WorldCard b)
        {
            var form=Column();
            form.Children.Add(Label(Caption(a)+"   →   "+Caption(b),17));
            var type=new ComboBox {ItemsSource=RelationshipKinds,SelectedIndex=family?1:0};
            var description=new TextBox { Watermark="Descripción opcional",AcceptsReturn=true,MinHeight=80 };
            form.Children.Add(type);
            form.Children.Add(Label("Progenitor va del padre o madre al descendiente. Pareja funciona en ambos sentidos.",13));
            form.Children.Add(description);
            if(await WorldForm("Nueva relación",form,()=>{
                world.Connect(new(a.Id,b.Id,(string)type.SelectedItem!,description.Text??""));return true;
            }))Refresh();
        }
        void Selection()
        {
            bottom.Children.Clear();
            var selected=board!.Selected.Select(c=>originals[c.Id]).ToList();
            if(selected.Count==0)
            {
                bottom.Children.Add(Label(family?"Progenitores arriba y descendientes debajo. Ctrl + clic en dos personas para enlazarlas.":
                    "Arrastra el fondo para desplazarte y usa la rueda para acercar. Ctrl + clic selecciona varias tarjetas. Mayús + clic selecciona un grupo.",13));
                return;
            }
            var buttons=new WrapPanel();
            if(selected.Count==1)
            {
                var c=selected[0];
                var summary=c.Text;
                if(summary=="" && c.Source!=null && nodes.TryGetValue(c.Source,out var original))summary=original.Background;
                var detail=Label(Caption(c)+"   ·   "+c.Kind+"   "+summary);
                detail.MaxLines=2;detail.TextTrimming=TextTrimming.CharacterEllipsis;
                bottom.Children.Add(detail);
                buttons.Children.Add(Action("Editar",async()=>await Guard(()=>Edit(c))));
                if(c.Source!=null && targets.ContainsKey(c.Source))buttons.Children.Add(QuietAction("Abrir origen",()=>Launch(c)));
                buttons.Children.Add(QuietAction("Quitar tarjeta…",async()=>await Guard(async()=>{
                    var form=Column();
                    form.Children.Add(Label("Se quitarán la tarjeta «"+Caption(c)+"» y sus relaciones del universo. Se conservan los documentos y las fichas originales."));
                    if(await WorldForm("Quitar tarjeta",form,()=>true,"Quitar"))
                    {
                        world.Edges.RemoveAll(e=>e.From==c.Id||e.To==c.Id); world.Cards.Remove(c);Refresh();
                    }
                })));
            }
            else
            {
                if(selected.Count==2)buttons.Children.Add(Action("Relacionar →",async()=>await Guard(()=>Relate(selected[0],selected[1]))));
                buttons.Children.Add(QuietAction($"Agrupar {selected.Count}…",async()=>await Guard(async()=>{
                    var form=Column();var name=new TextBox {Watermark="Nombre vacío para desagrupar"};form.Children.Add(name);
                    if(await WorldForm("Grupo",form,()=>true))
                    {
                        foreach(var c in selected)c.Group=name.Text?.Trim()??"";
                        Refresh();
                    }
                })));
            }
            bottom.Children.Add(buttons);
        }
        void PersistView()=>Run(()=>{
            if(family)return;
            world.X=view.X;world.Y=view.Y;world.Zoom=view.Zoom;Save();
        });
        board=new WorldBoard(view,shelf.Media,PersistView,Selection,c=>_ = Guard(()=>Edit(originals[c.Id])),Caption,family);
        search.TextChanged+=(_,_)=>{board.Filter=search.Text??"";board.Selected.Clear();Selection();board.InvalidateVisual();};
        tools.Children.Add(QuietAction("−",()=>board.Zoom(.8,new Point(board.Bounds.Width/2,board.Bounds.Height/2))));
        tools.Children.Add(QuietAction("100 %",board.Reset));
        tools.Children.Add(QuietAction("+",()=>board.Zoom(1.25,new Point(board.Bounds.Width/2,board.Bounds.Height/2))));
        tools.Children.Add(QuietAction("Encuadrar",board.Fit));
        tools.Children.Add(QuietAction("PNG…",async()=>await Guard(async()=>{
            var file=await StorageProvider.SaveFilePickerAsync(new(){Title="Guardar vista del universo",SuggestedFileName="Universo.png",DefaultExtension="png"});
            if(file?.TryGetLocalPath() is not string path)return;
            using var bitmap=new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize((int)board.Bounds.Width*2,(int)board.Bounds.Height*2),new Vector(192,192));
            bitmap.Render(board);bitmap.Save(path);status.Text="Vista guardada · "+path;
        })));
        var find=new ComboBox {ItemsSource=view.Cards.Select(Caption).ToArray(),PlaceholderText="Localizar…",MaxWidth=165};
        find.SelectionChanged+=(_,_)=>{if(find.SelectedIndex>=0){search.Text="";board.FocusCard(view.Cards[find.SelectedIndex]);}};
        tools.Children.Add(find);
        if(mode=="Relaciones")
        {
            var side=Column(8);side.Width=270;side.Margin=new Thickness(10,0,0,0);
            var filter=new ComboBox {ItemsSource=new[]{"Todas las relaciones"}.Concat(view.Edges.Select(e=>e.Kind).Distinct()).ToArray(),SelectedIndex=0};
            var list=Column();
            void Relations()
            {
                board.Relation=filter.SelectedIndex>0?(string)filter.SelectedItem!:"";board.InvalidateVisual();
                list.Children.Clear();
                foreach(var edge in view.Edges.Where(e=>board.Relation==""||e.Kind==board.Relation))
                {
                    var a=originals[edge.From]; var b=originals[edge.To];
                    var row=Column(4);
                    row.Children.Add(Kicker(edge.Kind));row.Children.Add(Label(Caption(a)+(edge.Kind=="Pareja"?" ↔ ":" → ")+Caption(b)));
                    if(edge.Description!="")row.Children.Add(Label(edge.Description,12));
                    var links=Row();
                    links.Children.Add(QuietAction("Ver",()=>{search.Text="";board.FocusCard(a);}));
                    if(world.Edges.Any(e=>ReferenceEquals(e,edge)))links.Children.Add(QuietAction("Quitar…",async()=>await Guard(async()=>{
                        var form=Column();form.Children.Add(Label(Caption(a)+" · "+edge.Kind+" · "+Caption(b)));
                        if(await WorldForm("Quitar relación",form,()=>true,"Quitar")){world.Edges.Remove(edge);Refresh();}
                    })));
                    row.Children.Add(links);list.Children.Add(Card(row));
                }
                if(list.Children.Count==0)list.Children.Add(Label("Selecciona dos tarjetas con Ctrl + clic y elige Relacionar."));
            }
            filter.SelectionChanged+=(_,_)=>Relations();Relations();side.Children.Add(filter);side.Children.Add(list);
            var pane=new ScrollViewer{Content=side};DockPanel.SetDock(pane,Dock.Right);root.Children.Add(pane);
        }
        Selection();root.Children.Add(board);page.Content=root;
    }
}
