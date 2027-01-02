using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Platform.Storage;
using Nimbo.Core;
using Nimbo.Storage;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    readonly SemaphoreSlim resourceWorkers=new(3);
    async Task ShowResources(Action<string>? use = null)
    {
        var body = new DockPanel { Margin = new Thickness(20) };
        var dialog = use==null ? this : new Window { Title="Recursos de la biblioteca", Width=780, Height=600,
            WindowStartupLocation=WindowStartupLocation.CenterOwner, Content=body, Background=Sheet };
        var top = Column(8);
        var head=new DockPanel();
        var search = new TextBox { Watermark="Buscar por nombre o etiqueta" };
        var info = Label("",12);
        var cards = new WrapPanel();
        var scroll = new ScrollViewer { Content=cards };
        if(!TrySave())return;
        if(use==null)
        {
            Navigate("Recursos");page.Content=Label("Cargando recursos…");
            var snippets=QuietAction("Fragmentos de texto…",async()=>await Guard(()=>TextResources()));
            DockPanel.SetDock(snippets,Dock.Right);head.Children.Add(snippets);page.Content=body;
        }
        var images = await Task.Run(shelf.Images);
        var favorites=new CheckBox{Content="Solo favoritas"};
        if (!IsVisible) return;
        int limit=0,generation=0;
        Button? more=null;
        async Task Inspect(MediaItem item)
        {
            var panel=Column(10);
            panel.Margin=new Thickness(24);
            var editor=new Window{Title="Información de imagen",Width=480,Height=615,Background=Sheet,
                Content=new ScrollViewer{Content=panel},WindowStartupLocation=WindowStartupLocation.CenterOwner};
            panel.Children.Add(Display("Imagen",25));
            var preview=Thumbnail(Path.Combine(shelf.Media,item.Key),480,202);
            if(preview!=null){preview.HorizontalAlignment=HorizontalAlignment.Center;panel.Children.Add(preview);}
            var name=new TextBox{Text=item.Name};
            var tags=new TextBox{Text=string.Join(", ",Organization.Tags(item.Labels).Where(t=>t!="★"))};
            var star=new CheckBox{Content="Favorita",IsChecked=Organization.Tags(item.Labels).Contains("★")};
            var message=Label("",13);
            panel.Children.Add(Label("Nombre"));panel.Children.Add(name);
            panel.Children.Add(Label("Etiquetas separadas por comas"));panel.Children.Add(tags);panel.Children.Add(star);
            var actions=Row();
            actions.Children.Add(QuietAction("Ver usos",async()=>{
                try{
                    var titles=await Task.Run(()=>shelf.Uses(item.Key));
                    message.Text=titles.Count==0?"No se usa en obras ni universos actuales.":string.Join(" · ",titles);
                }catch(Exception ex){message.Text=ex.Message;}
            }));
            actions.Children.Add(QuietAction("Cancelar",()=>editor.Close()));
            var save=Action("Guardar",()=>{
                try{
                    var labels=Organization.Tags(tags.Text??"").Where(t=>t!="★").ToList();
                    if(star.IsChecked==true)labels.Insert(0,"★");
                    var title=string.IsNullOrWhiteSpace(name.Text)?item.Name:name.Text.Trim();
                    var updated=item with{Name=title,Labels=string.Join(", ",labels)};
                    shelf.Describe(item.Key,title,updated.Labels);
                    images[images.FindIndex(x=>x.Key==item.Key)]=updated;
                    editor.Close(true);
                }catch(Exception ex){message.Text=ex.Message;}
            });
            Emphasize(save);actions.Children.Add(save);
            panel.Children.Add(actions);panel.Children.Add(message);
            if(await editor.ShowDialog<bool>(dialog))Render(preserveLimit:true);
        }
        async Task Preview(MediaItem item,Button button,ContentControl picture,int version){
            await resourceWorkers.WaitAsync();
            try{
                if(version!=generation)return;
                var thumbnail=await Task.Run(()=>GetCachedBitmap(Path.Combine(shelf.Media,item.Key),360));
                if(version!=generation)return;
                if(thumbnail==null){picture.Content=Label("Imagen no disponible");return;}
                picture.Content=new Image{Source=thumbnail,Stretch=Stretch.UniformToFill,Height=132,Width=188};
                button.IsEnabled=true;
            }catch(Exception){picture.Content=Label("No se pudo leer la imagen");}
            finally{resourceWorkers.Release();}
        }
        void Render(bool append=false,bool preserveLimit=false)
        {
            var start=append?limit:0;
            if(!append){
                generation++;cards.Children.Clear();
                if(!preserveLimit){limit=0;scroll.Offset=default;}
            }
            if(more!=null)cards.Children.Remove(more);
            if(!preserveLimit)limit+=24;
            var matches=images.Where(i=>(favorites.IsChecked!=true||Organization.Tags(i.Labels).Contains("★"))&&
                (i.Name+" "+i.Labels).Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase)).ToList();
            info.Text=$"{matches.Count} imágenes   ·   "+(use==null?"Selecciona una imagen para editar sus datos o ver sus usos.":"Elige una imagen para insertarla.");
            if(matches.Count==0)cards.Children.Add(Label(images.Count==0?"Importa imágenes para usarlas en tus obras.":"No se encontraron imágenes con estos filtros."));
            foreach(var item in matches.Skip(start).Take(limit-start)){
                var tile=Column(8);tile.Width=188;
                var picture=new ContentControl{Height=132,Width=188,Content=Label("Cargando…")};
                tile.Children.Add(new Border{CornerRadius=new CornerRadius(8),Child=picture,ClipToBounds=true,Background=Sheet});
                var label=Label((Organization.Tags(item.Labels).Contains("★")?"★  ":"")+item.Name,13);
                label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;
                tile.Children.Add(label);
                var button=Action("",async()=>{
                    if(use==null)await Guard(()=>Inspect(item));
                    else dialog.Close(item.Key);
                });
                button.Content=tile;button.IsEnabled=use==null;
                button.Background=glass;button.Margin=new Thickness(0,0,12,12);
                button.Padding=new Thickness(9);ToolTip.SetTip(button,item.Name+"  ·  "+item.Labels);
                var group=Column(0);group.Children.Add(button);
                if(use!=null)group.Children.Add(QuietAction("Editar datos",async()=>await Guard(()=>Inspect(item))));
                cards.Children.Add(group);
                _=Preview(item,button,picture,generation);
            }
            if(matches.Count>limit){
                more=Action("Ver más",()=>Render(append:true));cards.Children.Add(more);
            }
        }
        var import=Action("Importar imágenes…",async()=>{
            try
            {
                var files=await dialog.StorageProvider.OpenFilePickerAsync(new(){AllowMultiple=true,
                    FileTypeFilter=[new FilePickerFileType("Imágenes"){Patterns=["*.jpg","*.jpeg","*.png"]}]});
                if (files.Count==0) return;
                var paths=files.Select(f=>f.TryGetLocalPath()).OfType<string>().ToArray();
                body.IsEnabled=false;
                images=await Task.Run(()=>{
                    foreach (var path in paths) shelf.AddImage(path);
                    return shelf.Images();
                });
                search.Text=""; Render();
            }
            catch(Exception ex) { info.Text=ex.Message; }
            finally { body.IsEnabled=true; }
        });
        Emphasize(import);DockPanel.SetDock(import,Dock.Right);head.Children.Add(import);
        head.Children.Add(Display("Recursos",30));
        top.Children.Add(head); top.Children.Add(search); top.Children.Add(info);
        top.Margin=new Thickness(0,0,0,12); DockPanel.SetDock(top,Dock.Top);
        body.Children.Add(top); body.Children.Add(scroll);
        top.Children.Add(favorites);favorites.IsCheckedChanged+=(_,_)=>Render();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
        timer.Tick+=(_,_)=>{timer.Stop();Render();};
        search.TextChanged+=(_,_)=>{timer.Stop();timer.Start();};
        body.DetachedFromVisualTree+=(_,_)=>{timer.Stop();generation++;};
        Render();
        if (use!=null && await dialog.ShowDialog<string?>(this) is {} key) use?.Invoke(key);
    }
}
