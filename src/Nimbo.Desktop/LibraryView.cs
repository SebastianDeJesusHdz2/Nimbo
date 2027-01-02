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
    string libraryQuery="",libraryType="",libraryTag="",libraryCollection="",lastWork="";
    int libraryOrder,libraryLimit;
    bool onlyFavorites;
    Vector libraryOffset;
    void Library()
    {
        if(!TrySave())return;
        if(current!=null)lastWork=current.Id;
        session.Close();chapter=null;Navigate("Biblioteca");
        var entries=shelf.List();
        var quality=ReadPref("calidad","Equilibrado");
        SetBitmapBudget(quality);
        int batch=quality=="Ahorro"?12:quality=="Calidad"?48:24;
        int limit=Math.Max(batch,libraryLimit);
        var scroll=new ScrollViewer();
        var searchIndex=entries.ToDictionary(e=>e.Id,e=>string.Join(" ",e.Title,e.Author,e.Labels,e.Description));
        var tagsById=entries.ToDictionary(e=>e.Id,e=>Organization.Tags(e.Labels));
        bool loading=true;
        var oldOffset=libraryOffset;

        var content=Column(16);content.MaxWidth=1460;content.Margin=new Thickness(10,6);
        var tray=Column(10);
        content.Children.Add(new Border{Child=tray,Background=glass,CornerRadius=new CornerRadius(16),Padding=new Thickness(20,14,20,10)});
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
        var import=new Button{Content="Archivos  ▾",Flyout=transfer,Background=Sheet,CornerRadius=new CornerRadius(9)};
        var creator=new Flyout{Placement=PlacementMode.BottomEdgeAlignedRight};
        var add=Action("＋  Nueva obra",()=>{});
        add.Flyout=creator;Emphasize(add);
        add.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(add,Dock.Right);titleBar.Children.Add(add);
        DockPanel.SetDock(import,Dock.Right);titleBar.Children.Add(import);

        var mast=Column(3);

        mast.Children.Add(Display("Biblioteca",34));
        titleBar.Children.Add(mast);tray.Children.Add(titleBar);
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
            var revision=shelf.Save(work,0);
            creator.Hide();Open(work,revision);
        }));
        createButton.Background=Accent;createButton.Foreground=ActualThemeVariant==Avalonia.Styling.ThemeVariant.Light?Brushes.White:Brushes.Black;
        var createFields=new Grid{ColumnDefinitions=new ColumnDefinitions("1.2*,2*,Auto"),ColumnSpacing=8};
        createFields.Children.Add(format);Grid.SetColumn(title,1);createFields.Children.Add(title);Grid.SetColumn(createButton,2);createFields.Children.Add(createButton);
        create.Children.Add(createFields);create.Children.Add(templateLabel);create.Children.Add(templates);
        {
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
        create.Width=570;
        create.Children.Insert(0,Display("Nueva obra",26));
        creator.Content=new ScrollViewer{Content=create,MaxHeight=395};
        creator.Opened+=(_,_)=>title.Focus();
        if(entries.Count>0){
            var recent=entries.FirstOrDefault(x=>x.Id==lastWork)??entries[0];
            var resume=QuietAction("",()=>Run(()=>{var item=shelf.Open(recent.Id);Open(item.Work,item.Revision);}));
            var caption=Label("Continuar   ·   "+recent.Title+"   →",14);
            caption.TextTrimming=TextTrimming.CharacterEllipsis;caption.TextWrapping=TextWrapping.NoWrap;
            caption.Foreground=Accent;resume.Content=caption;resume.MaxWidth=370;
            resume.Padding=new Thickness(0,3);ToolTip.SetTip(resume,recent.Title);
            mast.Children.Add(resume);
        }
        var search=new TextBox{Name="BuscarBiblioteca",Watermark="Buscar título, autor, etiqueta o sinopsis",Text=libraryQuery,MinWidth=190};
        var groupTitle=Label("",13);
        search.CornerRadius=new CornerRadius(9);search.Background=Sheet;
        var filterPanel=Column(8);filterPanel.Width=245;
        var filterButton=new Button{Content="Filtros",Background=Sheet,CornerRadius=new CornerRadius(9),Flyout=new Flyout{Content=filterPanel}};
        var toolbar=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto,Auto"),ColumnSpacing=10};
        toolbar.Children.Add(search);
        Grid.SetColumn(filterButton,1);toolbar.Children.Add(filterButton);
        tray.Children.Add(toolbar);
        var summaryRow=new WrapPanel();
        tray.Children.Add(summaryRow);
        var listings=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch};content.Children.Add(listings);
        var browse=filterPanel;
        var types=new ComboBox{ItemsSource=new[]{"Todos los formatos"}.Concat(entries.Select(e=>e.Type).Distinct().Order()).ToArray(),SelectedIndex=0};
        string[] modes=["Portadas","Catálogo","Lista"];
        var view=new ComboBox{ItemsSource=modes,SelectedIndex=Math.Max(0,Array.IndexOf(modes,ReadPref("vista","Portadas")))};
        var scale=ReadPref("tamano-libros","Mediano") switch {"Pequeño"=>.86,"Grande"=>1.33,_=>1.1};
        var material=ReadPref("material","Según paleta");
        var rackPalette=palette with { Wood=material switch {
            "Nogal"=>"#754735", "Abedul"=>"#D8B88A", "Ébano"=>"#302C30", _=>palette.Wood
        }};
        browse.Children.Add(Kicker("Filtros de biblioteca"));
        browse.Children.Add(types);Grid.SetColumn(view,3);toolbar.Children.Add(view);
        var order=new ComboBox{ItemsSource=new[]{"Más recientes","Título A–Z","Autor A–Z","Más secciones"},SelectedIndex=0};
        Grid.SetColumn(order,2);toolbar.Children.Add(order);
        order.SelectedIndex=libraryOrder;
        foreach(var box in new[]{order,view}){box.CornerRadius=new CornerRadius(9);box.Background=Sheet;}
        var favorites=new CheckBox{Content="★ Favoritas"};
        var labels=new ComboBox{MaxWidth=185,ItemsSource=new[]{"Todas las etiquetas"}.Concat(
            entries.SelectMany(e=>Organization.Tags(e.Labels)).Distinct(StringComparer.OrdinalIgnoreCase).Order()).ToArray(),SelectedIndex=0};
        browse.Children.Add(labels);
        favorites.IsChecked=onlyFavorites;favorites.Margin=new Thickness(0,0,14,0);
        groupTitle.MaxWidth=420;groupTitle.TextTrimming=TextTrimming.CharacterEllipsis;groupTitle.MaxLines=2;
        groupTitle.VerticalAlignment=VerticalAlignment.Center;
        summaryRow.Children.Add(favorites);summaryRow.Children.Add(groupTitle);
        ComboBox collections=new();
        var resetFilters=QuietAction("Limpiar filtros",()=>{});
        summaryRow.Children.Add(resetFilters);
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
        var groups=Column(12);
        var rows=new Dictionary<string,Panel>();
        Button? more=null;
        void Filter(bool reset=true,bool append=false){
            if(loading)return;
            if(reset)scroll.Offset=default;
            libraryQuery=search.Text??"";
            libraryType=types.SelectedIndex>0?(string)types.SelectedItem!:"";
            libraryTag=labels.SelectedIndex>0?(string)labels.SelectedItem!:"";
            libraryCollection=selected;onlyFavorites=favorites.IsChecked==true;libraryOrder=order.SelectedIndex;
            var filters=new[]{selected,libraryType,libraryTag}.Where(x=>x.Length>0).ToArray();
            filterButton.Content=filters.Length==0?"Filtros  ▾":$"Filtros ({filters.Length})  ▾";
            resetFilters.IsVisible=filters.Length>0||onlyFavorites||libraryQuery!="";
            if(!append){groups=new StackPanel{Spacing=12};rows.Clear();}
            if(more!=null)groups.Children.Remove(more);
            listings.Content=groups;
            var start=append?libraryLimit:0;
            if(reset)limit=batch;
            libraryLimit=limit;
            var filtered=entries.Where(e=>(selected==""||e.Collection==selected) && (types.SelectedIndex==0||e.Type==types.SelectedItem as string) && (favorites.IsChecked!=true||e.Favorite)
                && (labels.SelectedIndex<1||tagsById[e.Id].Contains((string)labels.SelectedItem!,StringComparer.OrdinalIgnoreCase))
                && searchIndex[e.Id].Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase));
            var matches=(order.SelectedIndex switch {
                1=>filtered.OrderBy(e=>e.Title,StringComparer.CurrentCultureIgnoreCase),
                2=>filtered.OrderBy(e=>e.Author,StringComparer.CurrentCultureIgnoreCase).ThenBy(e=>e.Title),
                3=>filtered.OrderByDescending(e=>e.ChapterCount),
                _=>filtered
            }).ToList();
            groupTitle.Text=matches.Count+(matches.Count==1?" obra":" obras")+(filters.Length==0?"":"    ·    "+string.Join("   /   ",filters));
            foreach(var group in matches.Take(limit).Skip(start).GroupBy(e=>e.Collection)){
            if(!rows.TryGetValue(group.Key,out var host)){
                if(group.Key!=""||names.Length>0)groups.Children.Add(Kicker(group.Key==""?"Sin colección":group.Key));
                if(view.SelectedIndex==2)host=Column(4);
                else {
                    var wrap=new WrapPanel();host=wrap;
                    if(view.SelectedIndex==0){
                        wrap.ItemWidth=Bookcase.Slot*scale;wrap.ItemHeight=Bookcase.Pitch*scale;
                        var rack=new Grid{ClipToBounds=true};
                        rack.Children.Add(new Bookcase(rackPalette,material,scale));rack.Children.Add(wrap);
                        groups.Children.Add(new Border{Child=rack,CornerRadius=new CornerRadius(12),ClipToBounds=true});
                    }
                }
                if(view.SelectedIndex!=0)groups.Children.Add(host);
                rows[group.Key]=host;
            }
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
                    host.Children.Add(line);
                    host.Children.Add(Rule(Edge));
                }
                continue;
            }
            var books=host;
            foreach(var entry in group){
                if(view.SelectedIndex==0){
                    var book=Miniature(entry,()=>Run(()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));
                    var slot=Column(0);var miniature=new Viewbox{Child=book,Height=163*scale,Width=Bookcase.Slot*scale,Stretch=Stretch.Uniform};
                    slot.Children.Add(miniature);
                    var caption=Label((entry.Favorite?"★ ":"")+entry.Title,11);caption.TextWrapping=TextWrapping.NoWrap;caption.TextTrimming=TextTrimming.CharacterEllipsis;
                    var tag=Action(entry.Title,()=>Run(()=>Ficha(entry)));
                    tag.Content=caption;tag.HorizontalAlignment=HorizontalAlignment.Center;tag.MaxWidth=Bookcase.Slot*scale-8;tag.Padding=new Thickness(5,1);tag.MinHeight=18;
                    tag.Background=Brush.Parse("#9912111C");tag.Foreground=Brushes.White;slot.Children.Add(tag);
                    if(book is BookCover volume)volume.ContextMenu=new ContextMenu{ItemsSource=new[]{MenuAction("Ver portada",()=>volume.ShowJacket(false)),MenuAction("Ver contraportada",()=>volume.ShowJacket(true)),MenuAction("Leer sinopsis completa",()=>InspectBook(entry))}};
                    else if(book is TurningSheet sheet)sheet.ContextMenu=new ContextMenu{ItemsSource=new[]{MenuAction("Ver anverso",()=>sheet.ShowFace(false)),MenuAction("Ver reverso",()=>sheet.ShowFace(true)),MenuAction("Leer sinopsis completa",()=>InspectBook(entry))}};
                    var menu=book.ContextMenu??new ContextMenu();
                    var favorite=entry.Favorite;
                    var star=QuietAction(favorite?"★":"☆",()=>{});
                    star.Padding=new Thickness(2,0);star.MinHeight=18;star.Foreground=Brush.Parse("#FFE7A7");
                    star.Background=Brush.Parse("#BB14131C");star.Width=22;star.Height=21;
                    star.HorizontalContentAlignment=HorizontalAlignment.Center;
                    star.VerticalAlignment=VerticalAlignment.Top;star.HorizontalAlignment=HorizontalAlignment.Right;
                    star.Margin=new Thickness(0,6,4,0);
                    var hover=new Grid();hover.Children.Add(slot);hover.Children.Add(star);
                    ToolTip.SetTip(star,"Cambiar favorita");
                    star.IsVisible=favorite;
                    hover.PointerEntered+=(_,_)=>star.IsVisible=true;
                    hover.PointerExited+=(_,_)=>star.IsVisible=favorite||star.IsFocused;
                    var favoriteMenu=new MenuItem{Header=favorite?"Quitar de favoritas":"Marcar como favorita"};
                    void ToggleFavorite()=>Run(()=>{
                        var item=shelf.Open(entry.Id);item.Work.Favorite=!favorite;
                        var revision=shelf.Save(item.Work,item.Revision);
                        favorite=item.Work.Favorite;
                        entries[entries.FindIndex(x=>x.Id==entry.Id)]=entry with{Favorite=favorite,Revision=revision};
                        star.Content=favorite?"★":"☆";
                        caption.Text=(favorite?"★ ":"")+entry.Title;
                        favoriteMenu.Header=favorite?"Quitar de favoritas":"Marcar como favorita";
                        if(onlyFavorites)Filter(false);
                    });
                    star.Click+=(_,_)=>ToggleFavorite();favoriteMenu.Click+=(_,_)=>ToggleFavorite();
                    var commands=new List<MenuItem>{favoriteMenu,
                        MenuAction("Ficha de la obra",()=>Run(()=>Ficha(entry))),MenuAction("Cambiar colección…",async()=>await Guard(()=>Organize(entry)))};
                    if(menu.ItemsSource is IEnumerable<MenuItem> previous)commands.AddRange(previous);
                    menu.ItemsSource=commands;book.ContextMenu=menu;
                    caption.Foreground=Brushes.White;ToolTip.SetTip(tag,entry.Title+"  ·  Abrir ficha");
                    if(scale>1)tag.Margin=new Thickness(0,2,0,0);
                    var lift=new TranslateTransform();
                    miniature.RenderTransform=lift;
                    hover.PointerEntered+=(_,_)=>lift.Y=-4;
                    hover.PointerExited+=(_,_)=>lift.Y=0;
                    books.Children.Add(hover);
                }else{var record=Column(4);record.Width=215;record.Children.Add(Label(entry.Type));record.Children.Add(Display((entry.Favorite?"★ ":"")+entry.Title,20));if(entry.Author!="")record.Children.Add(Label(entry.Author));var open=Action("",()=>Run(()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));open.Content=record;open.Margin=new Thickness(0,0,8,8);open.Content=record;open.Margin=new Thickness(0,0,8,4);var item=Column(2);item.Children.Add(open);item.Children.Add(QuietAction("Ficha de la obra",()=>Run(()=>Ficha(entry))));books.Children.Add(item);}
            }
            }
            if(matches.Count>limit){
                more=Action($"Mostrar {Math.Min(batch,matches.Count-limit)} más   ·   {limit} de {matches.Count}",()=>{limit+=batch;Filter(false,true);});
                groups.Children.Add(more);
            }
            if(groups.Children.Count==0){
                var empty=Column(12);empty.Margin=new Thickness(18,32);
                empty.Children.Add(Display(entries.Count==0?"Tu primera obra":"Sin coincidencias",30));
                empty.Children.Add(Label(entries.Count==0?"Elige un formato para comenzar o importa un documento que ya tengas.":"Prueba con otra búsqueda o limpia los filtros."));
                if(entries.Count==0){
                    var startButtons=Row();
                    startButtons.Children.Add(Action("Crear obra",()=>creator.ShowAt(add)));
                    startButtons.Children.Add(QuietAction("Importar documento…",async()=>await Guard(ImportTransfer)));
                    empty.Children.Add(startButtons);
                }
                listings.Content=Card(empty);
            }
        }
        collections=new ComboBox{ItemsSource=new[]{"Todas las colecciones"}.Concat(names).ToArray(),SelectedIndex=0,MaxWidth=200};
        void Restore(ComboBox box,string value){
            if(value!=""&&box.Items.Contains(value))box.SelectedItem=value;
            box.MaxWidth=245;box.HorizontalAlignment=HorizontalAlignment.Stretch;
        }
        Restore(collections,libraryCollection);Restore(labels,libraryTag);Restore(types,libraryType);
        selected=collections.SelectedIndex>0?(string)collections.SelectedItem!:"";
        collections.SelectionChanged+=(_,_)=>{selected=collections.SelectedIndex<1?"":(string)collections.SelectedItem!;Filter();};browse.Children.Insert(1,collections);
        labels.SelectionChanged+=(_,_)=>Filter();favorites.IsCheckedChanged+=(_,_)=>Filter();
        types.SelectionChanged+=(_,_)=>Filter();view.SelectionChanged+=(_,_)=>Run(()=>{File.WriteAllText(Config("vista"),view.SelectedItem!.ToString());Filter();});order.SelectionChanged+=(_,_)=>Filter();
        var debounce=new Avalonia.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};
        debounce.Tick+=(_,_)=>{debounce.Stop();Filter();};
        search.TextChanged+=(_,_)=>{debounce.Stop();debounce.Start();};
        search.DetachedFromVisualTree+=(_,_)=>debounce.Stop();
        resetFilters.Click+=(_,_)=>{
            loading=true;types.SelectedIndex=labels.SelectedIndex=collections.SelectedIndex=0;
            favorites.IsChecked=false;search.Text="";loading=false;Filter();
        };
        loading=false;Filter(false);
        scroll.Content=content;
        scroll.ScrollChanged+=(_,_)=>{if(page.Content==scroll)libraryOffset=scroll.Offset;};
        page.Content=scroll;
        scroll.Loaded+=(_,_)=>scroll.Offset=oldOffset;
    }
}
