using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nimbo.Core;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    async Task SearchWork(Work work)
    {
        if(!TrySave())return;
        var form=Column(8);
        var query=new TextBox{Watermark="Buscar en todo el manuscrito"};
        var replacement=new TextBox{Watermark="Sustituir por…"};
        var pattern=new CheckBox{Content="Expresión regular"};
        var info=Label("",13);
        var matches=Column(4);
        var pending=new Dictionary<Chapter,string>();
        void Compute()
        {
            pending.Clear();matches.Children.Clear();info.Text="";
            var term=query.Text??"";
            if(term=="")return;
            try
            {
                var regex=new Regex(pattern.IsChecked==true?term:Regex.Escape(term),RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(100));
                int count=0;
                foreach(var c in work.Chapters)
                {
                    var original=c.PlainText;
                    var updated=regex.Replace(original,m=>{
                        if(++count>50000)throw new InvalidDataException("Demasiadas coincidencias. Acota la búsqueda.");
                        return replacement.Text??"";
                    });
                    if(updated==original)continue;
                    var marker=Illustrations.Marker();
                    if(!marker.Matches(original).Select(m=>m.Value).SequenceEqual(marker.Matches(updated).Select(m=>m.Value)))
                        throw new InvalidDataException("El cambio alteraría referencias de imágenes.");
                    pending[c]=updated;
                    if(pending.Count<=25)matches.Children.Add(Label(c.Title));
                }
                info.Text=$"{count} coincidencias · {pending.Count} secciones con cambios";
            }
            catch(Exception ex){pending.Clear();matches.Children.Clear();info.Text=ex.Message;}
        }
        form.Children.Add(query);form.Children.Add(replacement);form.Children.Add(pattern);
        form.Children.Add(Label("El reemplazo es literal. Se guarda una versión antes de modificar el texto.",13));
        form.Children.Add(Action("Revisar coincidencias",Compute));form.Children.Add(info);form.Children.Add(matches);
        void Reset(){pending.Clear();matches.Children.Clear();info.Text="";}
        query.TextChanged+=(_,_)=>Reset();replacement.TextChanged+=(_,_)=>Reset();pattern.IsCheckedChanged+=(_,_)=>Reset();
        if(await WorldForm("Buscar en la obra",form,()=>{
            if(pending.Count==0)throw new InvalidOperationException("Revisa las coincidencias antes de aplicar.");
            shelf.Checkpoint(work.Id,session.Revision,"Antes de reemplazar en la obra");
            return true;
        },"Reemplazar en la obra"))
        {
            foreach(var (section,text) in pending)section.PlainText=text;
            Changed();TrySave();Editor();
        }
    }

    async Task TextResources(Action<string>? insert=null,string selection="")
    {
        var file=Config("fragmentos");
        var items=File.Exists(file)?JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(file))??[]:new Dictionary<string,string>();
        var form=Column(8);
        var names=new ComboBox {PlaceholderText="Elegir fragmento guardado",HorizontalAlignment=HorizontalAlignment.Stretch};
        var title=new TextBox{Watermark="Nombre del fragmento"};
        var text=new TextBox{Watermark="Texto, plantilla o paleta",Text=selection,AcceptsReturn=true,MinHeight=145,TextWrapping=TextWrapping.Wrap};
        var feedback=Label("",12);
        names.ItemsSource=items.Keys.Order().ToArray();
        names.SelectionChanged+=(_,_)=>{if(names.SelectedItem is string key){title.Text=key;text.Text=items[key];}};
        form.Children.Add(names);form.Children.Add(title);form.Children.Add(text);
        form.Children.Add(Action("Guardar como fragmento nuevo",()=>{
            try
            {
                var key=title.Text?.Trim()??"";
                if(key=="" || string.IsNullOrWhiteSpace(text.Text)||items.ContainsKey(key)){feedback.Text="Usa un nombre nuevo y escribe el contenido.";return;}
                items.Add(key,text.Text);
                File.WriteAllText(file+".tmp",JsonSerializer.Serialize(items));
                File.Move(file+".tmp",file,true);
                names.ItemsSource=items.Keys.Order().ToArray();names.SelectedItem=key;feedback.Text="Guardado en la biblioteca.";
            }catch(Exception ex){feedback.Text=ex.Message;}
        }));
        form.Children.Add(feedback);
        if(await WorldForm("Fragmentos reutilizables",form,()=>true,insert==null?"Cerrar":"Insertar") && !string.IsNullOrEmpty(text.Text))
            insert?.Invoke(text.Text);
    }

    async Task InsertReference(Work work,Action<string> insert)
    {
        var entries=shelf.List().Where(e=>e.Id!=work.Id).ToArray();
        var form=Column(8);
        var books=new ComboBox{ItemsSource=entries,PlaceholderText="Selecciona otra obra",HorizontalAlignment=HorizontalAlignment.Stretch};
        var targets=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch};
        var caption=new TextBox{Watermark="Texto visible"};
        books.SelectionChanged+=(_,_)=>Run(()=>{
            if(books.SelectedItem is not Nimbo.Storage.Entry entry)return;
            targets.ItemsSource=Destinations(shelf.Open(entry.Id).Work).ToArray();targets.SelectedIndex=0;
        });
        targets.SelectionChanged+=(_,_)=>{
            if(targets.SelectedItem is Destination target)
                caption.Text=target.Caption=="Obra completa"?books.SelectedItem?.ToString():target.Caption.Split(" · ",2)[^1];
        };
        form.Children.Add(Label("Inserta un texto y registra el destino en Organizar. Los enlaces se consultan desde ese apartado."));
        form.Children.Add(books);form.Children.Add(targets);form.Children.Add(caption);
        if(entries.Length>0)books.SelectedIndex=0;
        if(await WorldForm("Enlace a otra obra",form,()=>targets.SelectedItem!=null&&!string.IsNullOrWhiteSpace(caption.Text),"Insertar enlace")
            && targets.SelectedItem is Destination selected)
        {
            if(!work.Links.Contains(selected.Link))work.Links.Add(selected.Link);
            insert(caption.Text!);Changed();
        }
    }

    void DuplicateSection(Work work,Chapter source)
    {
        var copy=JsonSerializer.Deserialize<Chapter>(JsonSerializer.Serialize(source))!;
        copy.Id=Guid.NewGuid().ToString();copy.Title+=" (copia)";
        var siblings=WorldModel.Ordered(work).Where(c=>c.ParentId==source.ParentId).ToList();
        siblings.Insert(siblings.IndexOf(source)+1,copy);
        for(int i=0;i<siblings.Count;i++)siblings[i].Order=i;
        work.Chapters.Add(copy);chapter=copy;RememberSection(work,copy);Changed();Editor();
    }
}
