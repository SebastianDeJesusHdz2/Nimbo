using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Nimbo.Core;
using Nimbo.Storage;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    async Task ShowResources(Action<string>? use = null)
    {
        var body = new DockPanel { Margin = new Thickness(20) };
        var dialog = use==null ? this : new Window { Title="Recursos de la biblioteca", Width=780, Height=600,
            WindowStartupLocation=WindowStartupLocation.CenterOwner, Content=body, Background=Sheet };
        var top = Column(8);
        var search = new TextBox { Watermark="Buscar por nombre o etiqueta" };
        var info = Label("",12);
        var cards = new WrapPanel();
        var scroll = new ScrollViewer { Content=cards };
        if(!TrySave())return;
        if(use==null)
        {
            Navigate("Recursos");page.Content=Label("Cargando recursos…");
            var snippets=QuietAction("Fragmentos de texto…",async()=>await Guard(()=>TextResources()));
            top.Children.Add(snippets);page.Content=body;
        }
        var images = await Task.Run(shelf.Images);
        var favorites=new CheckBox{Content="Solo favoritas"};
        if (!IsVisible) return;
        int limit = 18;
        void Render(bool reset=true)
        {
            if (reset) { limit=18; scroll.Offset=default; }
            cards.Children.Clear();
            var matches=images.Where(i=>(favorites.IsChecked!=true || Organization.Tags(i.Labels).Contains("★")) && (i.Name+" "+i.Labels).Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase)).ToList();
            info.Text=$"{matches.Count} imágenes   ·   Los nombres y etiquetas se comparten entre obras.";
            if(matches.Count==0)cards.Children.Add(Label(images.Count==0?"Importa imágenes para usarlas en tus obras.":"No se encontraron imágenes con estos filtros."));
            foreach (var image in matches.Take(limit))
            {
                var group=Column(5); group.Width=220; group.Margin=new Thickness(0,0,12,16);
                var thumb=Thumbnail(Path.Combine(shelf.Media,image.Key),340,115);
                if (thumb!=null) group.Children.Add(thumb);
                else group.Children.Add(Label("No se pudo leer la imagen"));
                var name=new TextBox { Text=image.Name, Watermark="Nombre" };
                var tags=new TextBox { Text=image.Labels, Watermark="Etiquetas con comas" };
                group.Children.Add(name); group.Children.Add(tags);
                var meta=Row();
                var star=new CheckBox{Content="★",IsChecked=Organization.Tags(image.Labels).Contains("★")};
                star.IsCheckedChanged+=(_,_)=>{
                    var labels=Organization.Tags(tags.Text??"").Where(l=>l!="★").ToList();
                    if(star.IsChecked==true)labels.Insert(0,"★");
                    tags.Text=string.Join(", ",labels);
                };
                meta.Children.Add(star);
                meta.Children.Add(QuietAction("Ver usos",async()=>{
                    try
                    {
                        var titles=await Task.Run(()=>shelf.Uses(image.Key));
                        info.Text=titles.Count==0?"Sin referencias en obras ni universos actuales.":string.Join("   ·   ",titles.Take(8))+(titles.Count>8?"…":"");
                    }catch(Exception ex){info.Text=ex.Message;}
                }));
                group.Children.Add(meta);
                var buttons=Row();
                var index=images.IndexOf(image);
                void Save()
                {
                    var updated=image with {Name=name.Text?.Trim() is { Length: >0 } title ? title : image.Key,
                        Labels=string.Join(", ",Organization.Tags(tags.Text??""))};
                    shelf.Describe(image.Key,updated.Name,updated.Labels);
                    images[index]=updated;
                    name.Text=updated.Name;
                    tags.Text=updated.Labels;
                }
                buttons.Children.Add(QuietAction("Guardar",()=>{
                    try { Save(); info.Text="Datos guardados."; }
                    catch(Exception ex) { info.Text=ex.Message; }
                }));
                if (use!=null && thumb!=null) buttons.Children.Add(Action("Usar imagen",()=>{
                    try
                    {
                        if (name.Text!=images[index].Name || tags.Text!=images[index].Labels) Save();
                        dialog.Close(image.Key);
                    }
                    catch(Exception ex) { info.Text=ex.Message; }
                }));
                group.Children.Add(buttons); cards.Children.Add(group);
            }
            if (matches.Count>limit) cards.Children.Add(Action("Ver más",()=>{limit+=18;Render(false);}));
        }
        var head = new DockPanel();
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
        DockPanel.SetDock(import,Dock.Right);head.Children.Add(import);
        head.Children.Add(Display("Recursos",30));
        top.Children.Add(head); top.Children.Add(search); top.Children.Add(info);
        top.Margin=new Thickness(0,0,0,12); DockPanel.SetDock(top,Dock.Top);
        body.Children.Add(top); body.Children.Add(scroll);
        top.Children.Add(favorites);favorites.IsCheckedChanged+=(_,_)=>Render();
        search.TextChanged+=(_,_)=>Render();
        Render();
        if (use!=null && await dialog.ShowDialog<string?>(this) is {} key) use?.Invoke(key);
    }
}
