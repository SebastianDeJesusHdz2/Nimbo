using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    readonly Border masthead = new();
    static IBrush Edge = Brush.Parse("#44515B");
    static IBrush Sheet = Brush.Parse("#24292C");

    void Navigate(string active)
    {
        editingCommands.Clear();NavigateSidebar(active);
    }
    readonly Border header = new(){Padding=new Thickness(18,9),BorderThickness=new Thickness(0,0,0,1)};
    string sectionName="";
    void NavigateSidebar(string active)
    {
        sectionName=active;
        var writing=active=="Manuscrito" && current is {FocusWriting:true,UseTexSource:false};
        header.IsVisible=!writing;
        var bar=new DockPanel{LastChildFill=true};
        var left=Row();left.Margin=default;left.Spacing=6;
        var right=Row();right.HorizontalAlignment=HorizontalAlignment.Right;right.Margin=default;right.Spacing=5;
        var mark=Display("Nimbo",26);
        mark.FontStyle=FontStyle.Italic;mark.Foreground=Accent;
        mark.Margin=new Thickness(4,0,18,0);
        left.Children.Add(mark);
        DockPanel.SetDock(left,Dock.Left);bar.Children.Add(left);
        DockPanel.SetDock(right,Dock.Right);bar.Children.Add(right);if(current==null)bar.Children.Add(new Border());
        header.Child=bar;header.Background=glass;header.BorderBrush=Edge;
        bool compact=ReadPref("barra","Compacta")=="Compacta";
        Button Link(string title,Action go,bool iconOnly=false)
        {
            var button=QuietAction(title,()=>Run(go));
            var line=Row();line.Margin=default;line.Spacing=8;
            line.Children.Add(Glyph(title,18));
            if(!iconOnly)line.Children.Add(Label(title,13));
            button.Name="Nav"+title;
            button.Content=line;button.MinHeight=36;
            button.Padding=new Thickness(iconOnly?7:11,7);
            button.HorizontalContentAlignment=HorizontalAlignment.Center;
            button.Foreground=active==title?Accent:Foreground;
            if(active==title)button.Background=Sheet;
            ToolTip.SetTip(button,title);
            Avalonia.Automation.AutomationProperties.SetName(button,title);
            return button;
        }
        left.Children.Add(Link("Biblioteca",Library));
        left.Children.Add(Link("Recursos",async()=>await Guard(()=>ShowResources())));
        if(current is {} work){
            var label=Label(work.Title+"   /   "+active,13);
            label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;
            label.VerticalAlignment=VerticalAlignment.Center;label.HorizontalAlignment=HorizontalAlignment.Center;
            label.Margin=new Thickness(10,0);ToolTip.SetTip(label,work.Title);
            bar.Children.Add(label);
            right.Children.Add(Link("Publicar",Publication));
        }
        var next=Link("Cambiar fondo",async()=>await Guard(()=>LoadBackground(shuffle:true)),true);
        ToolTip.SetTip(next,"Cambiar fondo aleatoriamente · Ctrl + Mayús + B");
        right.Children.Add(next);
        var backgrounds=Link("Fondos",()=>PreferencesAt(1),true);
        right.Children.Add(backgrounds);
        right.Children.Add(Link("Preferencias",Preferences,true));

        masthead.IsVisible=current!=null&&!writing;
        masthead.Child=null;
        UpdateGlass();
        if(current==null)return;
        masthead.Width=compact?54:184;
        masthead.Padding=new Thickness(compact?5:9,9);
        masthead.Background=glass;masthead.BorderBrush=Edge;masthead.BorderThickness=new Thickness(0,0,1,0);
        var rail=Column(5);
        var toggle=QuietAction(compact?"»":"‹   Contraer",()=>Run(()=>{
            File.WriteAllText(Config("barra"),compact?"Completa":"Compacta");
            NavigateSidebar(active);
        }));
        toggle.HorizontalAlignment=HorizontalAlignment.Center;
        ToolTip.SetTip(toggle,compact?"Ver apartados de la obra":"Solo iconos");
        rail.Children.Add(toggle);
        void Group(string title){
            if(compact)rail.Children.Add(Rule(Edge));
            else {var caption=Kicker(title);caption.Margin=new Thickness(10,12,0,4);rail.Children.Add(caption);}
        }
        void Add(string title,Action go){
            var link=Link(title,go,compact);
            link.HorizontalAlignment=HorizontalAlignment.Stretch;
            if(!compact)link.HorizontalContentAlignment=HorizontalAlignment.Left;
            if(active==title){link.BorderBrush=Accent;link.BorderThickness=new Thickness(2,0,0,0);}
            rail.Children.Add(link);
        }
        Group("Escritura");
        Add("Manuscrito",Editor);Add("Lectura",()=>ReadSection(chapter));
        if(current.IsNovel)Add("Glosario",()=>Glossary(null));
        if(current.Type=="Revista" && chapter is {} article)
            Add("Mesa de revista",async()=>await Guard(()=>DesignSpread(article)));
        Group("Obra");
        Add("Ficha",Details);Add("Diseño",Design);Add("Organizar",Overview);
        Add("Universo",()=>UniversePage());
        Group("Seguimiento");
        Add("Estadísticas",Statistics);Add("Historial",Editions);
        masthead.Child=new ScrollViewer{Content=rail};
    }
    static Control Glyph(string name,double size)
    {
        var path=name switch{
            "Cambiar fondo"=>"M3 6 H7 C11 6 13 18 17 18 H22 M18 14 L22 18 L18 22 M3 18 H7 L10 14 M14 10 L17 6 H22 M18 2 L22 6 L18 10",
            "Fondos"=>"M2 4 H22 V20 H2 Z M2 16 L8 10 L14 16 L17 13 L22 18 M15 8 A1.5 1.5 0 1 0 18 8 A1.5 1.5 0 1 0 15 8",
            "Diseño"=>"M4 16 L16 4 L20 8 L8 20 H4 Z M13 7 L17 11",
            "Mesa de revista"=>"M3 4 H21 V20 H3 Z M12 4 V20 M6 9 H9 M6 13 H9 M15 9 H18",
            "Recursos"=>"M3 4 H21 V20 H3 Z M3 17 L9 11 L14 16 L17 13 L21 17 M15 8 H17 V10 H15 Z",
            "Organizar"=>"M3 6 H8 L10 9 H21 V20 H3 Z M3 11 H21",
            "Biblioteca"=>"M3 4 L6 4 L6 20 L3 20 Z M9 4 H12 V20 H9 Z M14 5 L17 4 L21 19 L18 20 Z",
            "Manuscrito"=>"M4 20 L5 15 L17 3 L21 7 L9 19 Z M6 15 L10 18 M15 5 L19 9",
            "Lectura"=>"M12 6 Q7 3 2 5 L2 19 Q7 17 12 20 Q17 17 22 19 L22 5 Q17 3 12 6 L12 20",
            "Glosario"=>"M3 4 H17 V19 H3 Z M7 4 V19 M17 8 H21 V22 H7 V19 M10 9 H14 M10 12 H14",
            "Universo"=>"M4 6 H9 V11 H4 Z M15 14 H20 V19 H15 Z M9 9 L15 16 M15 4 H20 V9 H15 Z M9 7 H15",
            "Historial"=>"M3 11 A9 9 0 1 1 5 18 M3 5 V11 H9 M12 7 V12 L16 15",
            "Publicar"=>"M4 14 V20 H20 V14 M12 16 V3 M6 9 L12 3 L18 9",
            "Estadísticas"=>"M4 18 V12 H7 V18 Z M10 18 V5 H13 V18 Z M16 18 V9 H19 V18 Z",
            "Ficha"=>"M4 5 H20 V19 H4 Z M8 10 H11 M8 14 H16",
            _=>"M3 6 H12 M16 6 H21 M3 12 H6 M10 12 H21 M3 18 H14 M18 18 H21 M12 3 V9 H16 V3 Z M6 9 V15 H10 V9 Z M14 15 V21 H18 V15 Z"
        };
        var drawing=new Avalonia.Controls.Shapes.Path{Data=StreamGeometry.Parse(path),Stroke=Accent,StrokeThickness=1.5,Width=24,Height=24};
        return new Viewbox{Child=drawing,Width=size,Height=size};
    }
    static readonly Lazy<Bitmap> Observatorio=new(()=>{
        using var art=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Nimbo.Desktop/Art/observatorio.jpg"));
        return new Bitmap(art);
    });
    Image WorkArt(Nimbo.Core.Work work,int width,double height)
    {
        var art=work.CoverImage==""?null:Thumbnail(Path.Combine(shelf.Media,Path.GetFileName(work.CoverImage)),width,height);
        if(art==null)art=new Image{Source=Observatorio.Value,Height=height,Stretch=Stretch.UniformToFill};
        art.HorizontalAlignment=HorizontalAlignment.Stretch;return art;
    }
    bool IsLight => RequestedThemeVariant==Avalonia.Styling.ThemeVariant.Light;
    IBrush Quiet => Brush.Parse(IsLight?"#586260":"#AFB7B0");
    Button QuietAction(string text, Action action)
    {
        var button=Action(text,action);button.Background=Brushes.Transparent;button.BorderThickness=new Thickness(0);button.Foreground=Quiet;
        button.Padding=new Thickness(9,6);return button;
    }
    static Border Rule(IBrush ink)=>new(){Height=1,Background=ink,Opacity=.5};
    static MenuItem MenuAction(string text,Action action){var item=new MenuItem{Header=text};item.Click+=(_,_)=>action();return item;}

    static readonly object BitmapCacheLock = new();
    static readonly Dictionary<(string Path, int Width, long Ticks), Bitmap> DecodedBitmaps = [];
    static readonly LinkedList<(string Path, int Width, long Ticks)> DecodedOrder = new();
    const int MaxCachedBitmaps = 64;
    static long maxBitmapBytes = 96L * 1024 * 1024;

    static void SetBitmapBudget(string quality)
    {
        lock(BitmapCacheLock){
            maxBitmapBytes = (quality switch { "Ahorro"=>48L, "Calidad"=>144L, _=>96L }) * 1024 * 1024;
            TrimBitmaps();
        }
    }

    static void TrimBitmaps()
    {
        while(DecodedOrder.Count>MaxCachedBitmaps || bitmapBytes>maxBitmapBytes){
            var oldest=DecodedOrder.First!.Value;
            DecodedOrder.RemoveFirst();
            // Las vistas que aún muestran una imagen conservan su propia referencia.
            bitmapBytes-=SizeOf(DecodedBitmaps[oldest]);
            DecodedBitmaps.Remove(oldest);
        }
    }
    static long bitmapBytes;
    static long SizeOf(Bitmap bitmap) => 4L * bitmap.PixelSize.Width * bitmap.PixelSize.Height;

    static Bitmap DecodeArtwork(string full,int width,long ticks)
    {
        Bitmap Decode() { using var source=File.OpenRead(full); return Bitmap.DecodeToWidth(source,width); }
        if(width!=360) return Decode();
        // Caché regenerable fuera de media. La biblioteca nunca depende de estos PNG.
        var media=Path.GetDirectoryName(full)!;
        var folder=Path.Combine(Path.GetDirectoryName(media)!,"miniaturas");
        var key=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{full}|{ticks}|{new FileInfo(full).Length}|{width}")));
        var dest=Path.Combine(folder,key+".png");
        if(File.Exists(dest)){
            try { using var input=File.OpenRead(dest); return new Bitmap(input); }
            catch(Exception e) when(e is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException or InvalidOperationException) { }
        }
        var image=Decode();
        var tmp=dest+"."+Guid.NewGuid().ToString("N");
        try {
            Directory.CreateDirectory(folder);
            using(var stream=File.Create(tmp)) image.Save(stream);
            File.Move(tmp,dest,true);
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException) {
            try { File.Delete(tmp); } catch(IOException){} catch(UnauthorizedAccessException){}
        }
        return image;
    }

    static readonly SemaphoreSlim CoverWorkers=new(3);
    internal static async Task LoadCover(Control owner,string path,Action<Bitmap> apply)
    {
        await CoverWorkers.WaitAsync();
        try{
            if(TopLevel.GetTopLevel(owner)==null)return;
            var image=await Task.Run(()=>GetCachedBitmap(path,360));
            if(image!=null&&TopLevel.GetTopLevel(owner)!=null){apply(image);owner.InvalidateVisual();}
        }catch(Exception ex) when(ex is not OutOfMemoryException){
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }finally{CoverWorkers.Release();}
    }

    internal static Bitmap? GetCachedBitmap(string path, int width)
    {
        try
        {
            var full = Path.GetFullPath(path);
            if (!File.Exists(full)) return null;
            long ticks = File.GetLastWriteTimeUtc(full).Ticks;
            int bucketWidth = width <= 240 ? 240 : width == 360 ? 360 : width <= 480 ? 480 : width <= 780 ? 780 : 1200;
            var key = (full, bucketWidth, ticks);
            lock (BitmapCacheLock)
            {
                if (DecodedBitmaps.TryGetValue(key, out var existing))
                {
                    DecodedOrder.Remove(key);
                    DecodedOrder.AddLast(key);
                    return existing;
                }
            }
            var decoded = DecodeArtwork(full,bucketWidth,ticks);
            lock (BitmapCacheLock)
            {
                if (DecodedBitmaps.TryGetValue(key, out var race))
                {
                    decoded.Dispose();
                    return race;
                }
                DecodedBitmaps[key] = decoded;
                DecodedOrder.AddLast(key);
                bitmapBytes+=SizeOf(decoded);
                TrimBitmaps();
                return decoded;
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    static Image? Thumbnail(string path, int width, double height)
    {
        var bitmap = GetCachedBitmap(path, width);
        if (bitmap == null) return null;
        return new Image
        {
            Source = bitmap,
            Height = height,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }
    static readonly Lazy<CroppedBitmap[]> Emblems=new(()=>{
        using var file=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Nimbo.Desktop/Art/coleccion.jpg"));
        var atlas=new Bitmap(file);int width=atlas.PixelSize.Width/3,height=atlas.PixelSize.Height/2;
        return Enumerable.Range(0,6).Select(i=>new CroppedBitmap(atlas,new PixelRect(i%3*width,i/3*height,width,height))).ToArray();
    });
    static Border ClassEmblem(string kind)
    {
        int index=kind switch{"Personaje"=>0,"Lugar"=>1,"Mundo"=>2,"Raza"=>3,"Organización"=>4,_=>5};
        return new Border{Height=168,ClipToBounds=true,CornerRadius=new CornerRadius(3),
            Child=new Image{Source=Emblems.Value[index],Stretch=Stretch.UniformToFill}};
    }
    internal static CroppedBitmap JacketStamp(string id){
        uint hash=0;
        foreach(char letter in id)hash=unchecked(hash*31+letter);
        return Emblems.Value[hash%(uint)Emblems.Value.Length];
    }
    void Emphasize(Button button)
    {
        button.Background=Accent;button.Foreground=ActualThemeVariant==Avalonia.Styling.ThemeVariant.Light?Brushes.White:Brush.Parse("#122321");
        button.FontWeight=FontWeight.SemiBold;
    }
    static Control SheetOf(Control content,double width)
        => new Border {Child=content, MaxWidth=width,Padding=new Thickness(30,22),Background=Sheet,BorderBrush=Edge,BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(15)};
    static TextBlock Kicker(string text)
        => new(){Text=text.ToUpperInvariant(),FontSize=11,LetterSpacing=1.5,Foreground=Accent,FontWeight=FontWeight.SemiBold};
}
