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
    static TextBlock Display(string text,double size) => new(){
        Text=text,FontSize=size,FontFamily=new FontFamily("Palatino Linotype, Liberation Serif, serif"),TextWrapping=TextWrapping.Wrap
    };
    async void InspectBook(Entry entry)
    {
        var body=Column(12);body.Margin=new Thickness(26);body.Children.Add(Kicker(entry.Type));body.Children.Add(Display(entry.Title,30));
        if(entry.Author!="")body.Children.Add(Label(entry.Author));
        body.Children.Add(new SelectableTextBlock{Text=entry.Description==""?"Sin sinopsis":entry.Description,FontFamily=WritingFamily,FontSize=17,TextWrapping=TextWrapping.Wrap});
        var dialog=new Window{Title="Contraportada",Width=465,Height=450,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Sheet,Content=new ScrollViewer{Content=body}};
        await dialog.ShowDialog(this);
    }
    void Home()
    {
        if(!TrySave())return;
        var entries=shelf.List();
        if(entries.Count==0)
        {
            Navigate("Inicio");
            var welcome=Column(14);
            welcome.Children.Add(Kicker("Inicio"));
            welcome.Children.Add(Display("Tu primera obra",32));
            welcome.Children.Add(Label("Elige un formato y una plantilla en Biblioteca o abre un proyecto que ya tengas."));
            var start=Row();
            start.Children.Add(Action("Crear obra",()=>Browse(true)));
            start.Children.Add(QuietAction("Importar…",async()=>await Guard(ImportTransfer)));
            welcome.Children.Add(start);
            page.Content=new ScrollViewer{Content=SheetOf(welcome,780)};
            return;
        }
        Navigate("Inicio");
        var body=Column(14);
        body.Children.Add(Kicker("Inicio   /   "+entries.Count+" obras"));
        body.Children.Add(Display("Continuar escribiendo",33));
        var main=current==null?entries[0]:entries.FirstOrDefault(e=>e.Id==current.Id)??entries[0];
        void Resume(Entry e)=>Run(()=>{
            if(!TrySave())return;
            if(current?.Id==e.Id){Editor();return;}
            var saved=shelf.Open(e.Id);Open(saved.Work,saved.Revision);
        });
        var hero=Row();hero.Spacing=26;
        hero.Children.Add(Miniature(main,()=>Resume(main)));
        var info=Column(8);info.VerticalAlignment=VerticalAlignment.Center;info.MaxWidth=360;
        info.Children.Add(Kicker(main.Type));
        info.Children.Add(Display(main.Title,26));
        info.Children.Add(Label($"{main.ChapterCount} secciones   ·   Revisión {main.Revision}",13));
        var open=Action("Abrir manuscrito →",()=>Resume(main));Emphasize(open);
        info.Children.Add(open);hero.Children.Add(info);body.Children.Add(Card(hero));
        var shortcuts=new WrapPanel();
        shortcuts.Children.Add(Action("Crear obra",()=>Browse(true)));
        shortcuts.Children.Add(QuietAction("Importar…",async()=>await Guard(ImportTransfer)));
        shortcuts.Children.Add(QuietAction("Ver biblioteca",Library));
        body.Children.Add(shortcuts);
        void ListEntries(string title,IEnumerable<Entry> rows)
        {
            var items=rows.Take(5).ToArray();
            if(items.Length==0)return;
            body.Children.Add(Kicker(title));
            foreach(var item in items)
            {
                var button=QuietAction("",()=>Resume(item));
                button.Content=Label(item.Title+"   ·   "+item.Type);
                button.HorizontalAlignment=HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment=HorizontalAlignment.Left;
                body.Children.Add(button);
            }
        }
        ListEntries("Favoritas",entries.Where(e=>e.Favorite));
        ListEntries("Otras obras recientes",entries.Where(e=>e.Id!=main.Id&&!e.Favorite));
        page.Content=new ScrollViewer{Content=SheetOf(body,900)};
    }

    void Library()=>Browse(false);
    void Browse(bool createOpen)
    {
        if(!TrySave())return;
        session.Close();chapter=null;Navigate("Biblioteca");
        var entries=shelf.List();
        var quality=ReadPref("calidad","Equilibrado");
        SetBitmapBudget(quality);
        int batch=quality=="Ahorro"?12:quality=="Calidad"?48:24;
        int limit=batch;
        var layout=new DockPanel();
        var content=Column(16);content.MaxWidth=1460;content.Margin=new Thickness(10,6);
        var titleBar=new DockPanel();
        var transfer=new MenuFlyout();
        transfer.Items.Add(MenuAction("Importar obra o documento…",async()=>await Guard(ImportTransfer)));
        transfer.Items.Add(MenuAction("Fragmentos de texto…",async()=>await Guard(()=>TextResources())));
        transfer.Items.Add(MenuAction("Recuperar obra de copia diaria…",async()=>await Guard(Recovery)));
        transfer.Items.Add(MenuAction("Respaldar biblioteca completa…",async()=>await Guard(()=>SaveTransfer("zip"))));
        transfer.Items.Add(MenuAction("Importar biblioteca de LumenWriter…",async()=>await Guard(async()=>{
            var folder=(await StorageProvider.OpenFolderPickerAsync(new(){Title="Carpeta de LumenWriter"})).FirstOrDefault()?.TryGetLocalPath();
            if(folder==null)return;
            var count=await Task.Run(()=>Legacy.Import(shelf,folder));Library();status.Text=$"{count} obras importadas.";
        })));
        var import=new Button{Content="Archivos  ▾",Flyout=transfer};
        DockPanel.SetDock(import,Dock.Right);titleBar.Children.Add(import);

        var mast=Column(3);
        mast.Children.Add(Kicker("Nimbo   /   Primera edición"));
        mast.Children.Add(Display("Mi biblioteca",38));
        titleBar.Children.Add(mast);content.Children.Add(titleBar);
        var create=Column(10);
        var title=new TextBox{Watermark="Título de tu obra"};
        var format=new ComboBox{ItemsSource=Format.All,SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        var templates=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch};
        var templateLabel=Label("Plantilla");
        void SetTemplates(){
            var selectedFormat=(Format)format.SelectedItem!;
            if(selectedFormat.Name=="Novela"){
                templateLabel.Text="Formato de portada";
                templates.ItemsSource=EditorialTemplate.NovelCoverStyles;
                templates.SelectedIndex=0;
            }else{
                templateLabel.Text="Formato y plantilla";
                templates.ItemsSource=EditorialTemplate.For(selectedFormat).Cast<object>().Append("Manuscrito en blanco").ToArray();
                templates.SelectedIndex=0;
            }
        }
        format.SelectionChanged+=(_,_)=>SetTemplates();SetTemplates();
        var createButton=Action("Crear obra",()=>Run(()=>{
            if(string.IsNullOrWhiteSpace(title.Text)){title.Focus();return;}
            var selectedFormat=(Format)format.SelectedItem!;
            Work work;
            if(selectedFormat.Name=="Novela"){
                work=EditorialTemplate.For(selectedFormat)[0].Create(selectedFormat,title.Text);
                if(templates.SelectedItem is string coverStyle)work.CoverStyle=coverStyle;
            }else{
                if(templates.SelectedItem is EditorialTemplate preset)work=preset.Create(selectedFormat,title.Text);
                else{work=selectedFormat.Create(title.Text);work.Chapters=[new Chapter{Title=selectedFormat.Section+" 1"}];}
            }
            if(File.Exists(Config("autor")))work.Author=File.ReadAllText(Config("autor"));
            Open(work,shelf.Save(work,0));
        }));
        createButton.Background=Accent;createButton.Foreground=ActualThemeVariant==Avalonia.Styling.ThemeVariant.Light?Brushes.White:Brushes.Black;
        var createFields=new Grid{ColumnDefinitions=new ColumnDefinitions("1.2*,2*,Auto"),ColumnSpacing=8};
        createFields.Children.Add(format);Grid.SetColumn(title,1);createFields.Children.Add(title);Grid.SetColumn(createButton,2);createFields.Children.Add(createButton);
        create.Children.Add(createFields);create.Children.Add(templateLabel);create.Children.Add(templates);
        if(entries.Count==0){
            var gallery=new WrapPanel();
            foreach(var (kind,color) in new[]{("Novela","#435D61"),("Apuntes","#686342"),("CV","#664D61"),("Revista","#934D41"),("Presentación","#435877")}){
                var tile=new StackPanel{Spacing=8};var miniature=new Canvas{Width=102,Height=64};
                void Shape(double x,double y,double w,double h,string ink){
                    var block=new Border{Width=w,Height=h,Background=Brush.Parse(ink),CornerRadius=new CornerRadius(1)};
                    Canvas.SetLeft(block,x);Canvas.SetTop(block,y);miniature.Children.Add(block);
                }
                Shape(0,0,102,64,color);
                if(kind=="Novela"){Shape(29,7,44,51,"#EFE6D5");Shape(32,7,2,51,"#C1A97E");Shape(40,26,24,2,color);Shape(44,31,16,1,color);}
                else if(kind=="Revista"){Shape(29,5,44,54,"#F6E9D6");Shape(32,8,38,8,color);Shape(32,19,38,23,"#B5A492");Shape(32,46,26,2,color);Shape(32,51,33,1,color);}
                else if(kind=="Apuntes"){Shape(20,7,62,51,"#EEE8CE");Shape(35,12,1,38,color);for(int y=19;y<48;y+=7)Shape(25,y,50,1,"#AEA887");}
                else if(kind=="CV"){Shape(27,5,48,54,"#F0E6E8");Shape(27,5,14,54,"#BFAAB7");for(int y=16;y<49;y+=8)Shape(46,y,22,2,color);}
                else{Shape(9,11,84,42,"#E7EBF3");Shape(15,17,34,3,color);Shape(15,27,30,2,"#A9B7BF");Shape(53,19,32,25,"#92A8A3");}
                tile.Children.Add(miniature);tile.Children.Add(Label(kind));
                var preset=new Button{Content=tile,Margin=new Thickness(0,0,8,6),Padding=new Thickness(8),CornerRadius=new CornerRadius(6)};
                preset.Click+=(_,_)=>{format.SelectedItem=Format.All.Single(f=>f.Name==kind);title.Focus();};gallery.Children.Add(preset);
            }
            create.Children.Insert(1,gallery);
        }
        content.Children.Add(new Expander{Header="Crear una obra",Content=create,IsExpanded=createOpen||entries.Count==0,HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch});
        var search=new TextBox{Watermark="Título, autor o etiqueta",Width=250,HorizontalAlignment=HorizontalAlignment.Right};
        var section=new DockPanel();DockPanel.SetDock(search,Dock.Right);section.Children.Add(search);
        var groupTitle=Display("Tu estantería",26);section.Children.Add(groupTitle);content.Children.Add(section);
        var listings=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch};content.Children.Add(listings);
        var browse=new WrapPanel();
        var types=new ComboBox{ItemsSource=new[]{"Todos los formatos"}.Concat(entries.Select(e=>e.Type).Distinct().Order()).ToArray(),SelectedIndex=0};
        string[] modes=["Portadas","Catálogo","Lista"];
        var view=new ComboBox{ItemsSource=modes,SelectedIndex=Math.Max(0,Array.IndexOf(modes,ReadPref("vista","Portadas")))};
        var material=ReadPref("material","Según paleta");
        var rackPalette=palette with { Wood=material switch {
            "Nogal"=>"#754735", "Abedul"=>"#D8B88A", "Ébano"=>"#302C30", _=>palette.Wood
        }};
        browse.Children.Add(types);browse.Children.Add(view);content.Children.Insert(content.Children.IndexOf(listings),browse);
        var order=new ComboBox{ItemsSource=new[]{"Más recientes","Título A–Z","Autor A–Z","Más secciones"},SelectedIndex=0};
        browse.Children.Add(order);
        var favorites=new CheckBox{Content="★ Favoritas"};
        var labels=new ComboBox{MaxWidth=185,ItemsSource=new[]{"Todas las etiquetas"}.Concat(
            entries.SelectMany(e=>Organization.Tags(e.Labels)).Distinct(StringComparer.OrdinalIgnoreCase).Order()).ToArray(),SelectedIndex=0};
        browse.Children.Add(labels);browse.Children.Add(favorites);
        string selected="";
        var savedCollections=File.Exists(Config("estantes"))?File.ReadAllLines(Config("estantes")):[];
        var names=savedCollections.Concat(entries.Select(e=>e.Collection)).Where(s=>s!="").Distinct(StringComparer.CurrentCultureIgnoreCase).Order().ToArray();
        async Task Organize(Entry? target=null){
            var panel=Column(10);panel.Margin=new Thickness(20);
            var name=new TextBox{Watermark="Nombre de la colección",Text=target?.Collection??selected};
            panel.Children.Add(name);
            var known=new ComboBox{ItemsSource=names,PlaceholderText="Elegir colección existente",HorizontalAlignment=HorizontalAlignment.Stretch};
            known.SelectionChanged+=(_,_)=>name.Text=known.SelectedItem as string;panel.Children.Add(known);
            var works=new ListBox{ItemsSource=entries,SelectionMode=SelectionMode.Multiple,Height=230};panel.Children.Add(works);
            if(target!=null)works.SelectedItem=target;
            var window=new Window{Title="Organizar estanterías",Width=450,Height=450,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            panel.Children.Add(Label("Selecciona las obras. Un nombre vacío las deja sin colección."));
            panel.Children.Add(Action("Guardar colección",()=>Run(()=>{
                var value=(name.Text??"").Trim();
                value=names.FirstOrDefault(s=>s.Equals(value,StringComparison.CurrentCultureIgnoreCase))??value;
                if(value!="" && !names.Contains(value))File.WriteAllLines(Config("estantes"),names.Append(value));
                foreach(var e in works.SelectedItems!.OfType<Entry>()){var item=shelf.Open(e.Id);item.Work.CollectionId=value;shelf.Save(item.Work,item.Revision);}
                window.Close(true);
            })));
            if(await window.ShowDialog<bool>(this))Library();
        }
        browse.Children.Add(Action("Organizar colecciones…",async()=>await Guard(()=>Organize())));
        void Ficha(Entry e){var item=shelf.Open(e.Id);Open(item.Work,item.Revision);Details();}
        void Filter(bool reset=true){
            if(reset)limit=batch;
            var groups=Column(10);listings.Content=groups;
            var filtered=entries.Where(e=>(selected==""||e.Collection==selected) && (types.SelectedIndex==0||e.Type==types.SelectedItem as string) && (favorites.IsChecked!=true||e.Favorite)
                && (labels.SelectedIndex<1||Organization.Tags(e.Labels).Contains((string)labels.SelectedItem!,StringComparer.OrdinalIgnoreCase))
                && (e.Title+" "+e.Author+" "+e.Labels).Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase));
            var matches=(order.SelectedIndex switch {
                1=>filtered.OrderBy(e=>e.Title,StringComparer.CurrentCultureIgnoreCase),
                2=>filtered.OrderBy(e=>e.Author,StringComparer.CurrentCultureIgnoreCase).ThenBy(e=>e.Title),
                3=>filtered.OrderByDescending(e=>e.ChapterCount),
                _=>filtered
            }).ToList();
            groupTitle.Text=(selected==""?"Tu estantería":selected)+"   ·   "+matches.Count;
            foreach(var group in matches.Take(limit).GroupBy(e=>e.Collection)){
            groups.Children.Add(Label(group.Key==""?"Sin colección":group.Key,18));
            if(view.SelectedIndex==2){
                foreach(var entry in group){
                    var line=new Grid {ColumnDefinitions=new ColumnDefinitions("5,*,105,Auto"),ColumnSpacing=12};
                    line.Children.Add(new Border{Background=Color.TryParse(entry.Color,out var color)?new SolidColorBrush(color):Accent,CornerRadius=new CornerRadius(3)});
                    var open=QuietAction(entry.Title,()=>Run(()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));
                    open.HorizontalAlignment=HorizontalAlignment.Stretch;
                    open.HorizontalContentAlignment=HorizontalAlignment.Left;
                    var summary=Column(2);
                    summary.Children.Add(Label((entry.Favorite?"★ ":"")+entry.Title,16));
                    var meta=Label((entry.Author==""?"":entry.Author+"    ·    ")+entry.ChapterCount+" secciones",12);
                    meta.Foreground=Quiet;
                    summary.Children.Add(meta);
                    open.Content=summary;
                    open.Foreground=Foreground;
                    Grid.SetColumn(open,1);line.Children.Add(open);
                    var kind=Kicker(entry.Type);
                    kind.VerticalAlignment=VerticalAlignment.Center;
                    Grid.SetColumn(kind,2);line.Children.Add(kind);
                    var edit=QuietAction("Ficha",()=>Run(()=>Ficha(entry)));
                    Grid.SetColumn(edit,3);line.Children.Add(edit);
                    groups.Children.Add(line);
                    groups.Children.Add(Rule(Edge));
                }
                continue;
            }
            var books=new WrapPanel();
            if(view.SelectedIndex==0){
                books.ItemWidth=Bookcase.Slot;books.ItemHeight=Bookcase.Pitch;
                var rack=new Grid{ClipToBounds=true};rack.Children.Add(new Bookcase(rackPalette));rack.Children.Add(books);groups.Children.Add(rack);
            }else groups.Children.Add(books);

            foreach(var entry in group){
                if(view.SelectedIndex==0){
                    var book=Miniature(entry,()=>Run(()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));
                    var slot=Column(0);var miniature=new Viewbox{Child=book,Height=163,Width=Bookcase.Slot,Stretch=Stretch.Uniform};
                    slot.Children.Add(miniature);
                    var caption=Label((entry.Favorite?"★ ":"")+entry.Title,11);caption.TextWrapping=TextWrapping.NoWrap;caption.TextTrimming=TextTrimming.CharacterEllipsis;
                    var tag=Action(entry.Title,()=>Run(()=>Ficha(entry)));
                    tag.Content=caption;tag.HorizontalAlignment=HorizontalAlignment.Center;tag.MaxWidth=Bookcase.Slot-8;tag.Padding=new Thickness(5,1);tag.MinHeight=18;
                    tag.Background=Brush.Parse("#E6D8BC");tag.Foreground=Brush.Parse("#352A24");slot.Children.Add(tag);
                    if(book is BookCover volume)volume.ContextMenu=new ContextMenu{ItemsSource=new[]{MenuAction("Ver portada",()=>volume.ShowJacket(false)),MenuAction("Ver contraportada",()=>volume.ShowJacket(true)),MenuAction("Leer sinopsis completa",()=>InspectBook(entry))}};
                    else if(book is TurningSheet sheet)sheet.ContextMenu=new ContextMenu{ItemsSource=new[]{MenuAction("Ver anverso",()=>sheet.ShowFace(false)),MenuAction("Ver reverso",()=>sheet.ShowFace(true)),MenuAction("Leer sinopsis completa",()=>InspectBook(entry))}};
                    var menu=book.ContextMenu??new ContextMenu();
                    var commands=new List<MenuItem>{MenuAction(entry.Favorite?"Quitar de favoritas":"Marcar como favorita",()=>Run(()=>{
                        var item=shelf.Open(entry.Id);item.Work.Favorite=!entry.Favorite;shelf.Save(item.Work,item.Revision);Library();
                    })),MenuAction("Ficha de la obra",()=>Run(()=>Ficha(entry))),MenuAction("Cambiar colección…",async()=>await Guard(()=>Organize(entry)))};
                    if(menu.ItemsSource is IEnumerable<MenuItem> previous)commands.AddRange(previous);
                    menu.ItemsSource=commands;book.ContextMenu=menu;
                    caption.Foreground=Brush.Parse("#352A24");ToolTip.SetTip(tag,"Abrir ficha de la obra");
                    books.Children.Add(slot);
                }else{var record=Column(4);record.Width=215;record.Children.Add(Label(entry.Type));record.Children.Add(Display((entry.Favorite?"★ ":"")+entry.Title,20));if(entry.Author!="")record.Children.Add(Label(entry.Author));var open=Action("",()=>Run(()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));open.Content=record;open.Margin=new Thickness(0,0,8,8);open.Content=record;open.Margin=new Thickness(0,0,8,4);var item=Column(2);item.Children.Add(open);item.Children.Add(QuietAction("Ficha de la obra",()=>Run(()=>Ficha(entry))));books.Children.Add(item);}
            }
            }
            if(matches.Count>limit)groups.Children.Add(Action($"Mostrar {Math.Min(batch,matches.Count-limit)} más   ·   {limit} de {matches.Count}",()=>{limit+=batch;Filter(false);}));
            if(groups.Children.Count==0)listings.Content=Label(entries.Count==0?"Aquí aparecerá tu primera obra.":"Ninguna obra coincide con la búsqueda.");
        }
        var collections=new ComboBox{ItemsSource=new[]{"Todas las colecciones"}.Concat(names).ToArray(),SelectedIndex=0,MaxWidth=200};
        collections.SelectionChanged+=(_,_)=>{selected=collections.SelectedIndex<1?"":(string)collections.SelectedItem!;Filter();};browse.Children.Insert(0,collections);
        labels.SelectionChanged+=(_,_)=>Filter();favorites.IsCheckedChanged+=(_,_)=>Filter();
        types.SelectionChanged+=(_,_)=>Filter();view.SelectionChanged+=(_,_)=>Run(()=>{File.WriteAllText(Config("vista"),view.SelectedItem!.ToString());Filter();});order.SelectionChanged+=(_,_)=>Filter();
        var debounce=new Avalonia.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};
        debounce.Tick+=(_,_)=>{debounce.Stop();Filter();};
        search.TextChanged+=(_,_)=>{debounce.Stop();debounce.Start();};
        search.DetachedFromVisualTree+=(_,_)=>debounce.Stop();
        Filter();
                layout.Children.Add(new ScrollViewer{Content=content});
        var surface=new Grid();
        if(File.Exists(Config("fondo"))){
            try{
                var path=File.ReadAllText(Config("fondo"));using var file=File.OpenRead(Path.Combine(shelf.Media,Path.GetFileName(path)));
                var image=Avalonia.Media.Imaging.Bitmap.DecodeToWidth(file,quality=="Ahorro"?960:quality=="Calidad"?2560:1920);
                var background=new Image{Source=image,Stretch=Stretch.Uniform,Opacity=.23,Effect=quality=="Ahorro"?null:new BlurEffect{Radius=6},IsHitTestVisible=false};
                background.DetachedFromVisualTree+=(_,_)=>image.Dispose();surface.Children.Add(background);
            }catch(IOException){}
        }
        surface.Background=Background;surface.Children.Add(layout);page.Content=surface;
    }
}


