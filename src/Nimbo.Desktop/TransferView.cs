using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Nimbo.Core;
using Nimbo.Publishing;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    async Task SaveTransfer(string ext)
    {
        if(!TrySave())return;
        var copy=ext=="zip"?null:session.Snapshot();
        var title=copy?.Title??("Biblioteca "+DateTime.Now.ToString("yyyy-MM-dd"));
        var file=await StorageProvider.SaveFilePickerAsync(new(){Title="Guardar "+ext.ToUpperInvariant(),DefaultExtension=ext,
            SuggestedFileName=string.Join("_",title.Split(Path.GetInvalidFileNameChars()))+"."+ext});
        if(file?.TryGetLocalPath() is not string path)return;
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        status.Text="Preparando archivo…";
        try
        {
            await Task.Run(()=>{
                if(copy==null)shelf.Backup(tmp);
                else if(ext=="nimbo")shelf.Pack(copy,tmp);
                else Exchange.Write(copy,tmp,shelf.Media,ext);
                File.Move(tmp,path,true);
            });
            status.Text="Guardado · "+path;
        }
        finally{File.Delete(tmp);}
    }

    async Task Recovery()
    {
        var dates=shelf.RecoveryDates();
        var form=Column();
        form.Children.Add(Label("Las tres copias más recientes de la base se guardan al abrir bibliotecas con obras en días distintos. Se reutilizan las imágenes locales. Para copiar también los archivos usa Respaldar biblioteca completa."));
        if(dates.Length==0){status.Text="Aún no hay copias diarias. Nimbo las crea al abrir una biblioteca con obras.";return;}
        var date=new ComboBox {ItemsSource=dates};
        var titles=new ListBox {Height=200};
        string[] ids=[];
        date.SelectionChanged+=(_,_)=>Run(()=>{
            var data=shelf.RecoveryTitles((string)date.SelectedItem!);
            ids=data.Keys.ToArray();titles.ItemsSource=data.Values.ToArray();titles.SelectedIndex=0;
        });
        form.Children.Add(date);form.Children.Add(titles);date.SelectedIndex=0;
        if(await WorldForm("Recuperación",form,()=>titles.SelectedIndex>=0,"Recuperar como copia"))
            Open(shelf.RecoverWork((string)date.SelectedItem!,ids[titles.SelectedIndex]),1);
    }

    async Task ImportTransfer()
    {
        if(!TrySave())return;
        var file=(await StorageProvider.OpenFilePickerAsync(new(){Title="Importar como obra nueva",
            FileTypeFilter=[new FilePickerFileType("Obra o documento"){Patterns=["*.nimbo","*.txt","*.md","*.html","*.htm","*.docx","*.odt"]}]})).FirstOrDefault();
        if(file?.TryGetLocalPath() is not string path)return;
        var project=Path.GetExtension(path).Equals(".nimbo",StringComparison.OrdinalIgnoreCase);
        var work=await Task.Run(()=>project?shelf.Unpack(path):Exchange.Read(path));
        if(!TrySave())return;
        Open(work,shelf.Save(work,0));
        status.Text=project?"Proyecto importado como copia · La fuente LaTeX personalizada queda desactivada.":"Se importaron el texto y los encabezados.";
    }

    StackPanel Formats()
    {
        var options=Column(8);
        options.Children.Add(Kicker("Intercambio y lectura digital"));
        var buttons=new WrapPanel();
        foreach(var ext in new[]{"nimbo","epub","html","docx","odt","md","txt"})
            buttons.Children.Add(Action(ext=="nimbo"?"Proyecto .nimbo":ext.ToUpperInvariant(),async()=>await Guard(()=>SaveTransfer(ext))));
        options.Children.Add(buttons);
        options.Children.Add(Label("El proyecto conserva la obra y sus archivos. EPUB y HTML integran las imágenes. DOCX, ODT, Markdown y TXT sirven para intercambiar texto. Para exportar PNG abre la vista previa.",13));
        return options;
    }
}
