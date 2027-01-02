using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    readonly Image wallpaper=new(){IsHitTestVisible=false,Stretch=Stretch.UniformToFill};
    readonly Border shade=new(){IsHitTestVisible=false};
    readonly SolidColorBrush glass=new();
    int wallRevision;
    string? displayed,previous;
    readonly HashSet<string> shown=new(StringComparer.Ordinal);
    TextBlock? backgroundInfo;
    int Level(string key,int fallback,int max=100)=>
        int.TryParse(ReadPref(key,""),out var value)?Math.Clamp(value,0,max):fallback;
    void ReleaseBackground(){
        wallRevision++;
        var old=wallpaper.Source as Bitmap;
        wallpaper.Source=null;old?.Dispose();
    }
    void UpdateGlass(){
        var light=RequestedThemeVariant==Avalonia.Styling.ThemeVariant.Light;
        var color=((ISolidColorBrush)PanelColor).Color;
        if(palette.Source.EndsWith("AMOLED")&&!light) Background=Brushes.Black;
        if(Content is Grid canvas)canvas.Background=Background;
        var visible=wallpaper.Source!=null && ReadPref("ocultar-fondo","0")!="1";
        wallpaper.IsVisible=shade.IsVisible=visible;
        glass.Color=color;
        glass.Opacity=visible?Level("paneles",64)/100d:1;
        shade.Background=light?Brushes.White:Brushes.Black;
        var dim=Level("oscurecer",33)/100d;
        if(sectionName=="Manuscrito"&&ReadPref("atenuar","1")=="1")dim=Math.Max(dim,.70);
        shade.Opacity=dim;
        wallpaper.Opacity=Level("intensidad",90)/100d;
        var blur=ReadPref("calidad","Equilibrado")=="Ahorro"?0:Level("difuminar",0,18);
        wallpaper.Effect=blur==0?null:new BlurEffect{Radius=blur};
        wallpaper.Stretch=ReadPref("encaje","Cubrir")=="Ajustar"?Stretch.Uniform:Stretch.UniformToFill;
        if(backgroundInfo!=null)backgroundInfo.Text=displayed==null?"Elige una imagen o una carpeta.":Path.GetFileName(displayed)+(visible?"":"  ·  Oculto");
    }
    static bool SupportedImage(string path)=>Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp";
    static Bitmap DecodeBackground(string path,int width,int height){
        using var file=File.OpenRead(path);
        if(file.Length is 0 or > 41943040)throw new IOException("Imagen vacía o mayor de 40 MB.");
        using var probe=Bitmap.DecodeToWidth(file,64);
        file.Position=0;
        return probe.PixelSize.AspectRatio<width/(double)height
            ?Bitmap.DecodeToHeight(file,height):Bitmap.DecodeToWidth(file,width);
    }
    async Task LoadBackground(bool initial=false,bool shuffle=false,string? folder=null,string? file=null)
    {
        var ticket=++wallRevision;
        var directory=folder??(file==null?ReadPref("carpeta-fondos",""):"");
        var last=ReadPref("imagen-fondo","");
        if(last==""&&File.Exists(Config("fondo")))last=Path.Combine(shelf.Media,Path.GetFileName(ReadPref("fondo","")));
        if(initial&&last==""&&directory=="")return;
        if(shuffle&&directory==""){await ChooseFolder();return;}
        var quality=ReadPref("calidad","Equilibrado");
        var width=quality=="Ahorro"?960:quality=="Calidad"?2560:1920;
        var ratio=Math.Clamp(Bounds.Height/Math.Max(1,Bounds.Width),.45,1.8);
        var height=(int)(width*ratio);
        var candidates=await Task.Run(()=>directory==""?new[]{file??last}:
            Directory.EnumerateFiles(directory).Where(SupportedImage).ToArray());
        if(ticket!=wallRevision)return;
        if(candidates.Length==0)throw new IOException("No hay imágenes compatibles en esta carpeta.");
        if(folder!=null&&file==null)shown.Clear();
        Random.Shared.Shuffle(candidates);
        if(!candidates.Any(x=>x!=displayed&&!shown.Contains(x)))shown.Clear();
        var preferred=file??(initial&&ReadPref("azar-inicio","0")=="0"?last:null);
        var order=candidates.OrderBy(x=>x==preferred?0:x==displayed?3:shown.Contains(x)?2:1);
        foreach(var path in order){
            if(ticket!=wallRevision)return;
            if(path==displayed&&shuffle&&candidates.Length>1)continue;
            Bitmap image;
            try{image=await Task.Run(()=>DecodeBackground(path,width,height));}
            catch(Exception ex) when(ex is not OutOfMemoryException){continue;}
            if(ticket!=wallRevision){image.Dispose();return;}
            var old=wallpaper.Source as Bitmap;
            wallpaper.Source=image;old?.Dispose();
            if(displayed!=path)previous=folder==null&&file==null||file!=null&&folder!=null?displayed:null;
            displayed=path;shown.Add(path);
            if(!initial){
                File.WriteAllText(Config("ocultar-fondo"),"0");
                if(Level("intensidad",90)==0)File.WriteAllText(Config("intensidad"),"90");
            }
            if(!initial||last!=path){
                File.WriteAllText(Config("imagen-fondo"),path);
                File.WriteAllText(Config("carpeta-fondos"),directory);
            }
            UpdateGlass();
            if(!initial)status.Text=$"{Path.GetFileName(path)}   ·   {candidates.Length} en la selección";
            return;
        }
        throw new IOException("No se pudo leer otro fondo. Revisa la carpeta o elige otra imagen.");
    }
    async Task ChooseFolder(){
        var folder=(await StorageProvider.OpenFolderPickerAsync(new(){Title="Carpeta de fondos"})).FirstOrDefault()?.TryGetLocalPath();
        if(folder!=null)await LoadBackground(folder:folder);
    }
    void BackgroundSettings(StackPanel body){
        body.Children.Add(Display("Fondo de la aplicación",25));
        backgroundInfo=Label("");body.Children.Add(backgroundInfo);UpdateGlass();
        var picks=new WrapPanel();
        void Pick(string label,Func<Task> action){
            var button=Action(label,async()=>await Guard(action));
            button.Margin=new Thickness(0,0,7,6);picks.Children.Add(button);
        }
        Pick("Elegir carpeta…",ChooseFolder);
        Pick("Imagen…",async()=>{
            var path=(await StorageProvider.OpenFilePickerAsync(new(){Title="Selecciona una imagen"})).FirstOrDefault()?.TryGetLocalPath();
            if(path!=null)await LoadBackground(file:path);
        });
        Pick("Anterior",async()=>{
            if(previous==null){status.Text="Todavía no hay otro fondo.";return;}
            var path=previous;
            await LoadBackground(file:path,folder:ReadPref("carpeta-fondos",""));
        });
        Pick("Aleatoria",()=>LoadBackground(shuffle:true));
        Pick("Mostrar u ocultar",()=>{
            File.WriteAllText(Config("ocultar-fondo"),wallpaper.IsVisible?"1":"0");UpdateGlass();return Task.CompletedTask;
        });
        body.Children.Add(picks);
        body.Children.Add(Label("Ctrl + Mayús + B cambia el fondo sin salir de la obra. Las imágenes permanecen en su carpeta.",13));
        void Setting(string key,string value){File.WriteAllText(Config(key),value);UpdateGlass();}
        void Range(string key,string title,int fallback,int max=100){
            var row=new Grid{ColumnDefinitions=new ColumnDefinitions("185,*,60"),ColumnSpacing=12};
            var value=Level(key,fallback,max);
            var number=Label(value+(max==100?" %":" px"));
            var slider=new Slider{Minimum=0,Maximum=max,Value=value,TickFrequency=1,IsSnapToTickEnabled=true};
            var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
            void Save(){delay.Stop();Run(()=>Setting(key,((int)slider.Value).ToString()));}
            delay.Tick+=(_,_)=>Save();
            slider.DetachedFromVisualTree+=(_,_)=>{if(delay.IsEnabled)Save();};
            slider.ValueChanged+=(_,_)=>{
                number.Text=(int)slider.Value+(max==100?" %":" px");
                delay.Stop();delay.Start();
            };
            row.Children.Add(Label(title));Grid.SetColumn(slider,1);row.Children.Add(slider);
            Grid.SetColumn(number,2);row.Children.Add(number);body.Children.Add(row);
        }
        var profiles=new WrapPanel();
        void Preset(string name,int strength,int dim,int opacity,int blur){
            var button=QuietAction(name,()=>Run(()=>{
                foreach(var (key,value) in new[]{("intensidad",strength),("oscurecer",dim),("paneles",opacity),("difuminar",blur)})
                    File.WriteAllText(Config(key),value.ToString());
                UpdateGlass();PreferencesAt(1);
            }));
            profiles.Children.Add(button);
        }
        Preset("Cristal",90,33,64,0);Preset("Inmersivo",100,22,50,0);
        Preset("Equilibrado",80,42,74,3);Preset("Escritura",55,60,88,6);Preset("Sólido",0,0,100,0);
        body.Children.Add(profiles);
        Range("intensidad","Intensidad de imagen",90);
        Range("oscurecer","Velo del tema",33);
        Range("paneles","Opacidad de barras",64);
        Range("difuminar","Desenfoque",0,18);
        Choice(body,"Ajuste de la imagen",["Cubrir","Ajustar"],ReadPref("encaje","Cubrir"),v=>Setting("encaje",v));
        void Toggle(string key,string title,string initial){
            var box=new CheckBox{Content=title,IsChecked=ReadPref(key,initial)=="1"};
            box.IsCheckedChanged+=(_,_)=>Setting(key,box.IsChecked==true?"1":"0");body.Children.Add(box);
        }
        Toggle("atenuar","Atenuar automáticamente durante la escritura","1");
        Toggle("azar-inicio","Elegir al azar al abrir la aplicación","0");
        body.Children.Add(QuietAction("Quitar fondo y desvincular carpeta",()=>Run(()=>{
            ReleaseBackground();displayed=previous=null;shown.Clear();
            foreach(var key in new[]{"imagen-fondo","carpeta-fondos","fondo"})File.Delete(Config(key));
            UpdateGlass();
        })));
    }
}
