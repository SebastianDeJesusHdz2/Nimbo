using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Layout;
using Avalonia.Media;
using Nimbo.Core;
using Nimbo.Publishing;
using System.Diagnostics;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    internal async Task<bool> VerifyEditorialViews()
    {
        var cv = Format.All.Single(f => f.Name == "CV"); var test = EditorialTemplate.For(cv)[1].Create(cv, "CV de prueba");
        test.Chapters[0].PlainText = "Un **perfil** con énfasis."; test.Glossary.Add(new() { Name = "Ejemplo" });
        Open(test, shelf.Save(test, 0));
        bool Visible(string text) => page.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text);
        void Layout() { Avalonia.Threading.Dispatcher.UIThread.RunJobs();UpdateLayout(); }
        void Capture(string name){
            if(Environment.GetEnvironmentVariable("NIMBO_VIEW_SAMPLES") is not string folder || Content is not Control view)return;
            using var bitmap=new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize((int)Math.Ceiling(view.Bounds.Width),(int)Math.Ceiling(view.Bounds.Height)));
            bitmap.Render(view);bitmap.Save(Path.Combine(folder,name+".png"));
        }
        bool Fail([System.Runtime.CompilerServices.CallerLineNumber] int line=0){
            Console.Error.WriteLine($"Fallo en la comprobación editorial (línea {line}, ventana {Bounds.Size}, área {page.Bounds.Size}).");
            Capture("Diagnostico");return false;
        }
        Layout();
        if (masthead.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "NavGlosario")) return Fail();
        Details(); Layout(); if (!Visible("Datos profesionales")) return Fail();
        ReadSection(chapter); Layout(); if (!Visible("CV de prueba")) return Fail();
        var novel=Format.All.First(f=>f.Name=="Novela").Create("Los jardines de invierno");
        novel.Description="La última carta llegó al puerto la noche en que desapareció el faro.";
        novel.Chapters[0].Title="La casa de cristal";
        novel.Chapters[0].PlainText="A las seis, la escarcha había borrado el nombre de todas las calles. Inés reconoció la suya por el único balcón donde aún quedaban geranios.";
        var town=new Node{Name="Puerto de Lumbre",NodeKind="Lugar"};
        var botanist=new Node{Name="Inés Salgado",NodeKind="Personaje",Role="Botánica municipal",Background="Custodia el último invernadero de la ciudad.",RelatedIds=[town.Id]};
        novel.Chapters[0].AuthorMemo="Volver al sonido del cristal cuando Inés abra el herbario.";
        novel.Chapters[0].PlainText+="\n\nHabía prometido dejar la llave en portería. Ahora la llevaba escondida en el puño, tan fría que le había dibujado cuatro dientes en la palma. Desde la acera de enfrente, la casa parecía una lámpara apagada.\n\nEmpujó la verja. Al otro lado del cristal alguien había regado las plantas. Bajo cada maceta quedaba un círculo de agua todavía temblando.\n\n—Has tardado —dijo una voz desde el fondo.";
        novel.Chapters.Add(new(){Title="El herbario",Order=1});novel.Chapters.Add(new(){Title="Cartas desde el puerto",Order=2});
        town.Background="Puerto de canales estrechos al pie de los invernaderos.";botanist.Age="32 años";botanist.Pinned=true;
        novel.Glossary.AddRange([town,botanist,new Node{Name="Casa de cristal",NodeKind="Lugar",ParentId=town.Id,Background="Invernadero orientado al este."}]);Open(novel,shelf.Save(novel,0));Layout();
        if(!Visible("Índice del manuscrito") || Icon==null || !masthead.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "NavGlosario"))return Fail();
        File.WriteAllText(Config("barra"),"Compacta");
        NavigateSidebar("Manuscrito");Layout();
        if(masthead.Width!=54 || editingCommands.Count==0)return Fail();
        File.WriteAllText(Config("barra"),"Completa");
        NavigateSidebar("Manuscrito");Layout();
        var sampleWorld=new Universe {Name="Puerto de Lumbre",Works=[novel.Id,test.Id],Cards=[
            new(){Id="a",Title="Inés",Kind="Personaje",Source=new(novel.Id,"",botanist.Id),X=60,Y=60},
            new(){Id="b",Title="El faro",Kind="Lugar",X=460,Y=60},
            new(){Id="c",Title="Última carta",Kind="Acontecimiento",Start="1924-05",X=260,Y=300},
            new(){Id="d",Title="Ángela",Kind="Personaje",X=65,Y=510}]};
        sampleWorld.Connect(new("a","b","Viaja a",""));
        sampleWorld.Connect(new("a","c","Participa en",""));
        sampleWorld.Connect(new("d","a","Progenitor",""));
        shelf.SaveWorld(sampleWorld,0);
        foreach(var mode in new[]{"Lienzo","Relaciones","Familia","Cronología"})
        {
            UniversePage(sampleWorld.Id,mode);Layout();Capture(mode);
            if(mode!="Cronología" && !page.GetVisualDescendants().OfType<WorldBoard>().Any())return Fail();
        }
        shelf.Checkpoint(novel.Id,session.Revision,"Primera edición");
        novel.Chapters[0].PlainText+="\nLa puerta se abrió.";
        Changed();Editions();Layout();
        var comparison=page.GetVisualDescendants().OfType<Expander>().FirstOrDefault();
        if(comparison==null)return Fail();
        comparison.IsExpanded=true;Layout();Capture("Historial");
        novel.Chapters[0].PlainText=novel.Chapters[0].PlainText.Split("\nLa puerta se abrió.")[0];
        Changed();
        if(!Visible("Versiones de la obra"))return Fail();
        Details();Layout();
        var identity=page.GetVisualDescendants().OfType<TabControl>().First();
        if(identity.Items.OfType<TabItem>().Any(t=>t.Header?.ToString()=="Impresión"))return Fail();
        if(identity.Items.OfType<TabItem>().Any(t=>t.Header?.ToString()=="Cubierta y estilo"))return Fail();
        Design();Layout();Capture("Cubierta");
        if(!Visible("Diseño de la obra"))return Fail();
        PrintDesk();Layout();Capture("Impresión");
        if(!Visible("Diseño de publicación"))return Fail();
        Publication();Layout();Capture("Publicación");
        var publishing=page.GetVisualDescendants().OfType<TabControl>().Single(t=>t.Name=="PublicationTabs");
        if(!publishing.Items.OfType<TabItem>().Select(t=>t.Header?.ToString()).SequenceEqual(
            new[]{"Revisión","Página","Composición","Exportar","Perfiles","LaTeX"}))return Fail();
        foreach(var tab in new[]{2,3,4,5}){publishing.SelectedIndex=tab;Layout();}
        if(!Visible("Fuente LaTeX"))return Fail();
        Overview();Layout();Capture("Organizar");
        if(!Visible("Etiquetas separadas por comas") || Visible("Meta de la obra"))return Fail();
        Statistics();Layout();Capture("Estadísticas");
        if(!Visible("Meta de la obra"))return Fail();
        foreach(var name in new[]{"Biblioteca","Recursos","Diseño","Ficha","Estadísticas","Publicar","Organizar","Fondos","Cambiar fondo"})
            if(!this.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="Nav"+name))return Fail();
        Follow(new(test.Id,test.Chapters[0].Id));Layout();
        if (current?.Id!=test.Id || chapter?.Id!=test.Chapters[0].Id) return Fail();
        var savedNovel=shelf.Open(novel.Id);
        Open(novel,savedNovel.Revision);Layout();
        var tools=page.GetVisualDescendants().OfType<StackPanel>().Single(v=>v.Name=="HerramientasDeEscritura");
        if(tools.GetVisualAncestors().OfType<ScrollViewer>().Any())return Fail();Capture("Manuscrito");
        var covers=page.GetVisualDescendants().OfType<Expander>().Single(v=>v.Name=="CubiertasNovela");
        covers.IsExpanded=true;Layout();
        var backStyle=covers.GetVisualDescendants().OfType<ComboBox>().Single(v=>v.Name=="BackCoverStyle");
        var frontStyle=novel.CoverStyle;
        double previousY=-1;
        foreach(var mode in new[]{"Cabecera","Centrada","Al pie"}){
            backStyle.SelectedItem=mode;Layout();
            var canvas=(Canvas)BuildNovelCoverCanvas(novel,true).Child!;
            var position=Canvas.GetTop(canvas.Children.Last());
            if(position<=previousY || novel.CoverStyle!=frontStyle || mode!=novel.BackCoverStyle)return Fail();
            previousY=position;
        }
        if(!TrySave() || shelf.List().Single(e=>e.Id==novel.Id).BackCoverStyle!="Al pie")return Fail();
        Capture("Contraportada-novela");
        covers.IsExpanded=false;Layout();
        static TextBox? NoteIn(Control root)=>root.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(b=>Avalonia.Automation.AutomationProperties.GetName(b)=="Notas de la sección");
        TextBox? OpenPocket(out Flyout? popup){
            popup=null;
            var button=page.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.IsEffectivelyVisible && Equals(b.Content,"Cuaderno"));
            if(button?.Flyout is not Flyout flyout)return null;
            flyout.ShowAt(button);Layout();popup=flyout;
            return flyout.Content is Control content?NoteIn(content):null;
        }
        Flyout? open=null;var note=NoteIn(page)??OpenPocket(out open);
        if(note==null)return Fail();note.Text="Nota de revisión guardada";Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        open?.Hide();
        if(!TrySave()||shelf.Open(novel.Id).Work.Chapters[0].AuthorMemo!="Nota de revisión guardada")return Fail();
        var sample=Path.Combine(shelf.Root,"Muestra.jpg");
        using(var image=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Nimbo.Desktop/Art/observatorio.jpg")))
        using(var file=File.Create(sample))image.CopyTo(file);
        var illustrated=novel.Chapters[1];illustrated.Images.Add(shelf.AddImage(sample));illustrated.Title="El observatorio";
        illustrated.PlainText="Desde el puente, Inés distinguió la cúpula entre los cipreses.\n"+Illustrations.At(0)+"\nLas ventanas reflejaban la última luz del puerto.";
        chapter=illustrated;Changed();Editor();Layout();
        var blocks=page.GetVisualDescendants().OfType<TextBox>().Where(b=>Avalonia.Automation.AutomationProperties.GetName(b)=="Texto del manuscrito").ToArray();
        if(blocks.Length!=2)return Fail();
        blocks[1].Text+=" En la terraza aguardaba una carta.";
        var placement=page.GetVisualDescendants().OfType<ComboBox>().Single(b=>b.Items.Contains("De la sección"));
        placement.SelectedItem="Lámina ilustrada";Layout();Capture("Escritura-ilustrada");
        if(!TrySave())return Fail();
        var restored=shelf.Open(novel.Id).Work.Chapters[1];
        if(!restored.PlainText.Contains(Illustrations.At(0))||!restored.PlainText.EndsWith("una carta.")||Illustrations.Layout(restored,0)!="Lámina ilustrada")return Fail();
        illustrated.Images.Add(illustrated.Images[0]);illustrated.ImageLayouts[0]=Illustrations.Gallery;illustrated.ImageLayouts[1]=Illustrations.Gallery;
        illustrated.PlainText=illustrated.PlainText.Replace(Illustrations.At(0),Illustrations.At(0)+Illustrations.At(1));
        illustrated.ImageCaptions[1]="El puerto";Changed();Editor();Layout();
        if(Illustrations.Rows(illustrated).Single().Count!=2 || !page.GetVisualDescendants().OfType<TextBox>().Any(t=>t.Text=="El puerto"))return Fail();
        Capture("Galería");ReadSection(illustrated);Layout();if(!Visible("El puerto"))return Fail();
        chapter=novel.Chapters[0];
        Glossary(botanist,2);Layout();if(!Visible("Relaciones"))return Fail();
        Glossary(botanist);Layout();Capture("Ficha");
        Glossary(null);Layout();Capture("Glosario");
        var search=page.GetVisualDescendants().OfType<TextBox>().Single(b=>b.Watermark=="Buscar nombre, alias o clase");
        search.Text="Salgado";Avalonia.Threading.Dispatcher.UIThread.RunJobs();Layout();
        if(page.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text=="Puerto de Lumbre"))return Fail();
        search.Text="";Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        page.Width=680;Editor();Layout();
        if(OpenPocket(out open)?.Text!="Nota de revisión guardada")return Fail();
        open?.Hide();Layout();
        page.Width=double.NaN;
        if(!TrySave() || shelf.Open(novel.Id).Work.Glossary[1].RelatedIds.Single()!=town.Id)return Fail();
        File.WriteAllText(Config("tema"),"Claro");ApplyTheme();Glossary(botanist);Layout();Capture("Ficha-clara");
        if(!Visible(botanist.Name))return Fail();
        PreferencesAt(1); Layout();if(!Visible("Fondo de la aplicación"))return Fail();
        File.WriteAllText(Config("tema"),"Oscuro");ApplyTheme();
        var slides=Format.All.Single(f=>f.Name=="Presentación").Create("El cielo en invierno");slides.CoverImage=illustrated.Images[0];slides.Author="Inés Salgado";slides.Description="Recorrido visual por las constelaciones de invierno desde el observatorio del puerto.";
        slides.Chapters[0].Layout="Portada";slides.Chapters[0].Images.Add(illustrated.Images[0]);
        slides.Chapters[1].Layout="Ficha de concepto";slides.Chapters[1].Detail="Aventura astronómica";slides.Chapters[1].Summary="Observa las constelaciones de invierno desde la cúpula.";slides.Chapters[1].Images.Add(illustrated.Images[0]);slides.Chapters[1].ImageLayouts[0]="Plataforma";
        Open(slides,shelf.Save(slides,0));Layout();
        if(masthead.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="NavGlosario") || !page.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text!=null && t.Text.Contains("VISTA PREVIA EN VIVO",StringComparison.OrdinalIgnoreCase)))return Fail();
        ReadSection(slides.Chapters[1]);Layout();Capture("Lectura-presentacion");
        if(!page.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text!=null && t.Text.Contains("MODO PRESENTACIÓN 16:9",StringComparison.OrdinalIgnoreCase)) || !Visible("Plataforma"))return Fail();
        foreach(var docFormat in Format.All.Where(f=>f.Name is not ("Novela" or "CV" or "Presentación"))){
            var docWork=docFormat.Create("Muestra de "+docFormat.Name);
            docWork.Author="Inés Salgado";
            docWork.Description="Síntesis editorial del documento con los puntos principales, acuerdos y notas de referencia para la colección.";
            shelf.Save(docWork,0);
        }
        var magazineFormat=Format.All.Single(f=>f.Name=="Revista");
        var magazine=EditorialTemplate.For(magazineFormat)[0].Create(magazineFormat,"La orilla");
        magazine.CoverImage=illustrated.Images[0];
        var lead=magazine.Chapters[0];
        lead.Title="Las luces del puerto";
        lead.Kicker="Ciudades costeras";
        lead.Byline="Texto y fotografía · Inés Salgado";
        lead.Images.Add(illustrated.Images[0]);
        lead.Detail="Una noche entre los muelles, las barcas y el mercado que despierta.";
        lead.PlainText="Al caer el sol, la bahía se llena de faroles.\n\nEn la lonja ya preparan las mesas para la llegada de la primera barca.";
        MagazineLayout.All.Single(x=>x.Name=="Panorámica").Apply(lead);
        Open(magazine,shelf.Save(magazine,0));Layout();
        if(!editingCommands.Any(c=>c.Name=="Mesa de revista") || !editingCommands.Any(c=>c.Name=="Entrevista"))return Fail();
        var commands=ShowCommands();
        Layout();
        var picker=OwnedWindows.Single(w=>w.Title=="Comandos");
        picker.GetVisualDescendants().OfType<TextBox>().Single().Text="entrevista";
        Layout();
        if(picker.GetVisualDescendants().OfType<ListBox>().Single().ItemCount<1) return Fail();
        picker.Close();
        Layout();
        if(!commands.IsCompletedSuccessfully)return Fail();
        var design=DesignSpread(lead);
        Layout();
        var desk=OwnedWindows.Single(w=>w.Title=="Mesa de revista");
        desk.UpdateLayout();
        if(Environment.GetEnvironmentVariable("NIMBO_VIEW_SAMPLES") is string folder && desk.Content is Control content){
            using var shot=new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize((int)content.Bounds.Width,(int)content.Bounds.Height));
            shot.Render(content);
            shot.Save(Path.Combine(folder,"Mesa-de-revista.png"));
        }
        desk.GetVisualDescendants().OfType<TextBox>().First().Text="Ensayo descartado";
        Layout();
        desk.Close(false);
        Layout();
        if(!design.IsCompletedSuccessfully)return Fail();
        if(lead.Kicker!="Ciudades costeras")return Fail();
        string? inserted=null;
        var table=InsertTable(value=>inserted=value);
        Layout();
        var grid=OwnedWindows.Single(w=>w.Title=="Crear tabla");
        grid.Close(true);Layout();
        if(!table.IsCompletedSuccessfully || inserted==null || !inserted.Contains("|---|---|---|"))return Fail();
        var galleryExpander=page.GetVisualDescendants().OfType<Expander>().Single(x=>x.Name=="DisenosRapidos");
        galleryExpander.IsExpanded=true; Layout();
        if(!Visible("Fotoensayo") || !Visible("Noticias breves"))return Fail();
        var issuePages=BuildDocumentPages(magazine,680);
        if(issuePages[0].Label!="Portada" || issuePages.Count!=magazine.Chapters.Count+2 || issuePages[1].Label!="Contenido")return Fail();
        foreach(var item in issuePages){
            var sheet=item.BuildSheet();
            if(sheet.Width!=680 || sheet.Height!=880)return Fail();
        }
        Capture("Revista-editor");
        var libretaWork=EditorialTemplate.For(Format.All.Single(f=>f.Name=="Apuntes"))[1].Create(Format.All.Single(f=>f.Name=="Apuntes"),"Libreta de prueba UASLP");
        libretaWork.DocumentFacts["Universidad"]="Universidad Autónoma de San Luis Potosí";
        libretaWork.DocumentFacts["Asignatura"]="Interacción de Redes";
        Open(libretaWork,shelf.Save(libretaWork,0));Layout();
        if(!Visible("Interacción de Redes"))return Fail();
        ReadSection(null);Layout();
        if(!Visible("Universidad Autónoma de San Luis Potosí") || !Visible("Apuntes:"))return Fail();
        ReadSection(libretaWork.Chapters[0]);Layout();
        if(Visible("Apuntes:") || !Visible("1   Tema 1"))return Fail();
        var libretaPages=BuildDocumentPages(libretaWork,680);
        foreach(var p in libretaPages){var s=p.BuildSheet();if(Math.Abs(s.Width-680)>0.1 || Math.Abs(s.Height-880)>0.1)return Fail();}
        foreach(var mode in new[]{1,2,3,2,1}){
            documentReadingMode=mode;
            for(int p=0;p<libretaPages.Count;p++){ReadDocumentPage(libretaWork,libretaPages,p);Layout();}
        }
        var novelPages=BuildDocumentPages(novel,680);
        if(novelPages.Count<4 || novelPages[0].Label!="Portada" || novelPages[1].Label!="Contenido" || novelPages[^1].Label!="Contraportada")return Fail();
        foreach(var p in novelPages){var s=p.BuildSheet();if(Math.Abs(s.Width-520)>0.1 || Math.Abs(s.Height-735)>0.1)return Fail();}
        foreach(var mode in new[]{1,2,3,2}){
            documentReadingMode=mode;
            for(int p=0;p<novelPages.Count;p++){ReadDocumentPage(novel,novelPages,p);Layout();}
        }
        var activeStrip=page.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(s=>s.Name=="FilmstripScrollViewer");
        if(activeStrip!=null)activeStrip.Tag=null;
        filmstripHorizontalOffsets[novel.Id]=180;
        ReadDocumentPage(novel,novelPages,2);Layout();
        if(Math.Abs(filmstripHorizontalOffsets[novel.Id]-180)>0.5)return Fail();
        var styles=BookCover.LetteringStyles;
        int styleIndex=0;
        foreach(var name in new[]{"Bajo el hielo","Manual de mareas","Cantos del sur","Las manos del reloj","La memoria del muelle","Voces del camino","La carta de Aro","Cuaderno de campo"}){
            var book=Format.All.First(f=>f.Name=="Novela").Create(name);
            book.CoverLettering=styles[styleIndex++%styles.Length];
            if(name=="Bajo el hielo"){book.CoverLettering="Carbón";book.CoverImage=illustrated.Images[0];}
            book.CoverColor=palette.Swatches[name.Length%palette.Swatches.Length];book.Author="Inés Salgado";
            book.Description="La carta llegó sin dirección. Inés reconoció el papel por las motas de sal que aún guardaba el pliegue. Alguien había trazado a lápiz la costa de una isla que solo se veía en bajamar. En la esquina, una letra diminuta indicaba la hora del último barco.";
            shelf.Save(book,0);
        }
        Library();Layout();
        if(masthead.IsVisible||!header.IsVisible||sectionName!="Biblioteca")return Fail();
        var backgroundFolder=Directory.CreateDirectory(Path.Combine(shelf.Root,"fondos")).FullName;
        var countBefore=shelf.Images().Count;
        var savedView=page.Content;
        foreach(var picture in new[]{"observatorio.jpg","coleccion.jpg"}){
            using var art=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Nimbo.Desktop/Art/"+picture));
            using var target=File.Create(Path.Combine(backgroundFolder,picture));art.CopyTo(target);
        }
        File.WriteAllText(Path.Combine(backgroundFolder,"archivo-roto.png"),"imagen dañada");
        await LoadBackground(folder:backgroundFolder);
        var firstWall=displayed;
        await LoadBackground(shuffle:true);
        if(displayed==null||firstWall==displayed||savedView!=page.Content||shelf.Images().Count!=countBefore)return Fail();
        if(Path.GetFileName(displayed)!="observatorio.jpg")await LoadBackground(shuffle:true);
        Layout();Capture("Estantería");
        var queryBox=page.GetVisualDescendants().OfType<TextBox>().Single(b=>b.Name=="BuscarBiblioteca");
        queryBox.Text="Bajo el hielo";
        await Task.Delay(300);Layout();
        if(page.GetVisualDescendants().OfType<BookCover>().Count()!=1)return Fail();
        Library();Layout();
        if(page.GetVisualDescendants().OfType<BookCover>().Count()!=1)return Fail();
        libraryQuery="";Library();Layout();
        var books=page.GetVisualDescendants().OfType<BookCover>().ToArray();
        if(books.Length!=shelf.List().Count(e=>e.Type is "Novela" or "Historia") || !page.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="MiniDocumento"))return Fail();
        if(!page.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="MiniDiapositiva"))return Fail();
        var sheets=page.GetVisualDescendants().OfType<TurningSheet>().ToArray();
        if(sheets.Select(s=>s.Tag as string).Distinct().Count()<9)return Fail();
        foreach(var angle in new[]{Math.PI/2,Math.PI,Math.PI*1.5,Math.Tau}){
            foreach(var sheet in sheets)sheet.Turn(angle);
            Layout();Capture("Giro-"+(int)Math.Round(angle*180/Math.PI));
        }
        foreach(var book in books.Take(3))book.ShowJacket(true);
        Layout();Capture("Contraportadas");
        File.WriteAllText(Config("vista"),"Lista");
        Library();Layout();
        if(!Visible("Bajo el hielo")) return Fail();
        File.WriteAllText(Config("vista"),"Portadas");
        await ShowResources();Layout();
        if(sectionName!="Recursos"||masthead.IsVisible)return Fail();
        await Task.Delay(250);Layout();Capture("Recursos");
        if(Environment.GetEnvironmentVariable("NIMBO_VERIFY_REAL_LIBRARY") is string realLib && Directory.Exists(realLib)){
            var realShelf=new Nimbo.Storage.Shelf(realLib);
            foreach(var entry in realShelf.List()){
                var opened=realShelf.Open(entry.Id);
                Open(opened.Work,opened.Revision);Layout();
                if(opened.Work.Type!="Presentación"){
                    var docPages=BuildDocumentPages(opened.Work,680);
                    double expW=opened.Work.IsNovel?520:680,expH=opened.Work.IsNovel?735:880;
                    foreach(var dp in docPages){
                        var sh=dp.BuildSheet();
                        if(Math.Abs(sh.Width-expW)>0.1 || Math.Abs(sh.Height-expH)>0.1)return Fail();
                    }
                }
                foreach(var ch in WorldModel.Ordered(opened.Work)){
                    chapter=ch;Editor();Layout();
                    ReadSection(ch);Layout();
                }
                Details();Layout();
            }
        }
        return true;
    }
    double WritingSize=>int.TryParse(ReadPref("cuerpo","18"),out var size)?Math.Clamp(size,14,28):18;
    FontFamily WritingFamily=>new(ReadPref("letra","Literaria") switch{
        "Sin serifas"=>"Arial, Liberation Sans, sans-serif",
        "Monoespaciada"=>"Consolas, Liberation Mono, monospace",
        _=>"Georgia, Liberation Serif, serif"
    });
    string ReadPref(string key, string fallback) => File.Exists(Config(key)) ? File.ReadAllText(Config(key)) : fallback;
    static ComboBox Choice(StackPanel parent, string label, string[] values, string current, Action<string> select)
    {
        parent.Children.Add(Label(label));
        var box = new ComboBox { ItemsSource = values, SelectedIndex = Math.Max(0, Array.IndexOf(values, current)), HorizontalAlignment = HorizontalAlignment.Stretch };
        box.SelectionChanged += (_, _) => { if (box.SelectedItem is string value) select(value); };
        parent.Children.Add(box); return box;
    }
    static readonly string[] Tones = ["Obsidiana","AMOLED","Océano", "Bosque", "Vino", "Grafito", "Aurora", "Porcelana", "Medianoche", "Sakura", "Pergamino", "Tinta"];
    static readonly string[] Inks = ["Por formato", "Color de portada", "Petróleo", "Vino", "Oliva", "Grafito"];
    void WritingPreferences(StackPanel panel)
    {
        Choice(panel, "Paleta de la interfaz", Tones, ReadPref("paleta", "Obsidiana"), v => Run(() => { File.WriteAllText(Config("paleta"), v); ApplyTheme(); Preferences(); }));
        var colorLine=new WrapPanel();
        var ink=new TextBox {Watermark="#RRGGBB",Text=ReadPref("acento",""),Width=120};
        colorLine.Children.Add(ink);
        colorLine.Children.Add(Action("Usar acento HEX",()=>Run(()=>{
            if(ink.Text is not {Length:7} hex || !hex.StartsWith('#') || !Color.TryParse(hex,out _)){status.Text="Usa #RRGGBB";return;}
            File.WriteAllText(Config("acento"),hex);ApplyTheme();Preferences();
        })));
        colorLine.Children.Add(QuietAction("Usar paleta",()=>Run(()=>{File.Delete(Config("acento"));ApplyTheme();Preferences();})));
        panel.Children.Add(colorLine);
        var strip=new WrapPanel();
        foreach(var hex in palette.Swatches){
            var sample=new Border{Width=42,Height=23,Background=Brush.Parse(hex),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,3,0)};
            ToolTip.SetTip(sample,hex);strip.Children.Add(sample);
        }
        panel.Children.Add(strip);panel.Children.Add(Label(palette.Source,12));
        Choice(panel, "Tipografía de escritura", ["Literaria", "Sin serifas", "Monoespaciada"], ReadPref("letra", "Literaria"), v => Run(() => File.WriteAllText(Config("letra"), v)));
        Choice(panel, "Tamaño del texto", ["16", "18", "20", "22", "24"], ReadPref("cuerpo", "18"), v => Run(() => File.WriteAllText(Config("cuerpo"), v)));
        Choice(panel, "Interlineado del editor", ["Compacto","Normal","Amplio"], ReadPref("interlineado","Normal"), v=>Run(()=>File.WriteAllText(Config("interlineado"),v)));
        Choice(panel, "Espaciado entre letras", ["Normal","Abierto","Muy abierto"], ReadPref("espaciado","Normal"), v=>Run(()=>File.WriteAllText(Config("espaciado"),v)));
        Choice(panel,"Tamaño de las obras",["Pequeño","Mediano","Grande"],ReadPref("tamano-libros","Mediano"),v=>Run(()=>File.WriteAllText(Config("tamano-libros"),v)));
        Choice(panel, "Material de los estantes", ["Según paleta","Nogal","Abedul","Ébano","Grafito","Cristal","Flotante"], ReadPref("material","Según paleta"), v=>Run(()=>File.WriteAllText(Config("material"),v)));
        Choice(panel, "Calidad gráfica", ["Ahorro","Equilibrado","Calidad"], ReadPref("calidad","Equilibrado"), v=>Run(()=>{File.WriteAllText(Config("calidad"),v); SetBitmapBudget(v);}));
        Choice(panel, "Ancho de escritura", ["Estrecho", "Medio", "Amplio"], ReadPref("ancho", "Medio"), v => Run(() => File.WriteAllText(Config("ancho"), v)));
    }
    void PrintSettings(StackPanel panel, StackPanel composition, Work work)
    {
        panel.Children.Add(Display("Diseño de publicación", 22));
        var format = Format.All.FirstOrDefault(f => f.Name == work.Type);
        if (format != null && !work.IsNovel)
        {
            var options = EditorialTemplate.For(format);
            Choice(composition, "Estilo de la plantilla", options.Select(t => t.Name).ToArray(), work.Template, v => { work.Template = v; work.DocumentStyle=""; Changed(); });
        }
        if (work.Type != "Presentación") Choice(panel, "Tamaño de página", work.IsNovel?["A4","Carta","A5","Bolsillo","A6","Oficio","Personalizado"]:["A4","Carta","A5","A6","Oficio","Personalizado"], work.Publication.Paper, v => { work.Publication.Paper = v; Changed(); });
        panel.Children.Add(QuietAction("Ajustar colores y cubierta en Diseño →",Design));
        if (work.Type != "Presentación")
        {
            Choice(panel, "Interlineado impreso", ["Normal", "Abierto", "Amplio"], work.PrintSpacing, v => { work.PrintSpacing = v; Changed(); });
            Choice(panel, "Sangría de párrafo", ["Automática", "Sin sangría", "5 mm", "8 mm"], work.PrintIndent, v => { work.PrintIndent = v; Changed(); });
            Choice(composition, "Encabezado de páginas", ["Automático", "Sin encabezado"], work.Publication.RunningHead == "Sin encabezado" ? "Sin encabezado" : "Automático", v => { work.Publication.RunningHead = v; Changed(); });
            var toc = new CheckBox { Content = "Incluir índice de contenido", IsChecked = work.Publication.Contents };
            toc.IsCheckedChanged += (_, _) => { work.Publication.Contents = toc.IsChecked == true; Changed(); }; composition.Children.Add(toc);
            var pgNums = new CheckBox { Content = "Numerar páginas al pie", IsChecked = work.Publication.PageNumbers };
            pgNums.IsCheckedChanged += (_, _) => { work.Publication.PageNumbers = pgNums.IsChecked == true; Changed(); }; composition.Children.Add(pgNums);
        }

    }
    bool composing;
    async Task Preview(bool glossary = false, string? nodeId = null, IReadOnlySet<string>? selection = null) => await Guard(async () =>
    {
        if (composing || !TrySave()) return;
        composing = true;
        try
        {
            var work = session.Snapshot(); var engine = Engine();
            var dir = Directory.CreateDirectory(Path.Combine(shelf.Root, "Vistas previas"));
            foreach (var old in dir.EnumerateFiles("nimbo-*.pdf").Where(f => f.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-7)))
            {
                try { old.Delete(); } catch (IOException) { }
            }
            var path = Path.Combine(dir.FullName, "nimbo-" + Guid.NewGuid().ToString("N") + ".pdf");
            status.Text = "Preparando vista previa…";
            await Task.Run(() => Publisher.Export(work, shelf.Media, path, true, glossary, engine, nodeId, selection));
            status.Text = "Vista previa lista"; await ViewPdf(path);
        }
        finally { composing = false; }
    });
    void ResumeProfile(StackPanel body, Work work)
    {
        var profile = Column(7); profile.Children.Add(Display("Datos profesionales", 24));
        foreach (var key in new[] { "Nombre profesional", "Profesión", "Correo", "Teléfono", "Ciudad", "Portafolio", "Perfil profesional en línea" })
            Field(profile, key, work.Contact.GetValueOrDefault(key, ""), v => work.Contact[key] = v);
        body.Children.Add(Card(profile));
    }
    void ResumeEntries(StackPanel body, Chapter c, Action? onChanged = null)
    {
        var list = Column(12);
        var headRow = new DockPanel();
        var addTop = Action("+ Añadir entrada", () => { c.Entries.Add(new()); Changed(); Editor(); });
        Emphasize(addTop);
        DockPanel.SetDock(addTop, Dock.Right);
        headRow.Children.Add(addTop);
        headRow.Children.Add(Display("Entradas de la sección (" + c.Entries.Count + ")", 22));
        list.Children.Add(headRow);
        for (int idx = 0; idx < c.Entries.Count; idx++)
        {
            int entryIdx = idx;
            var entry = c.Entries[idx];
            var card = Column(6);
            var bar = new DockPanel();
            var actions = Row();
            actions.Margin = new Thickness(0);
            if (entryIdx > 0)
            {
                actions.Children.Add(QuietAction("↑ Subir", () =>
                {
                    (c.Entries[entryIdx - 1], c.Entries[entryIdx]) = (c.Entries[entryIdx], c.Entries[entryIdx - 1]);
                    Changed(); Editor();
                }));
            }
            if (entryIdx < c.Entries.Count - 1)
            {
                actions.Children.Add(QuietAction("↓ Bajar", () =>
                {
                    (c.Entries[entryIdx + 1], c.Entries[entryIdx]) = (c.Entries[entryIdx], c.Entries[entryIdx + 1]);
                    Changed(); Editor();
                }));
            }
            var remove = QuietAction("Quitar entrada", () => { }); bool confirm = false;
            remove.Click += (_, _) => { if (!confirm) { confirm = true; remove.Content = "Confirmar eliminación"; return; } c.Entries.Remove(entry); Changed(); Editor(); };
            actions.Children.Add(remove);
            DockPanel.SetDock(actions, Dock.Right);
            bar.Children.Add(actions);
            bar.Children.Add(Kicker($"Entrada {entryIdx + 1:D2}"));
            card.Children.Add(bar);
            Field(card, "Puesto, título o logro", entry.Heading, v => { entry.Heading = v; onChanged?.Invoke(); });
            Field(card, "Organización o institución", entry.Organization, v => { entry.Organization = v; onChanged?.Invoke(); });
            Field(card, "Fechas", entry.Period, v => { entry.Period = v; onChanged?.Invoke(); });
            Field(card, "Descripción y resultados", entry.Description, v => { entry.Description = v; onChanged?.Invoke(); }, true);
            list.Children.Add(Card(card));
        }
        if (c.Entries.Count > 0)
            list.Children.Add(Action("+ Añadir entrada", () => { c.Entries.Add(new()); Changed(); Editor(); }));
        body.Children.Add(list);
    }
}
