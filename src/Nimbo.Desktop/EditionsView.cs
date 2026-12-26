using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nimbo.Core;
using Nimbo.Storage;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    void Editions()
    {
        if (!TrySave() || current is not {} work) return;
        Navigate("Historial");
        var body=Column();
        body.Children.Add(Kicker("Historial   /   "+work.Title));
        body.Children.Add(Display("Versiones de la obra",31));
        body.Children.Add(Label("Se conservan hasta 30 versiones automáticas, antes de guardar cambios y con al menos 15 minutos de separación. Los borradores con nombre se conservan aparte. El universo compartido tiene su propio guardado.",13));
        var name=new TextBox { Watermark="Nombre del borrador",Width=290 };
        var controls=new WrapPanel();
        controls.Children.Add(name);
        controls.Children.Add(Action("Guardar versión",()=>Run(()=>{
            shelf.Checkpoint(work.Id,session.Revision,name.Text??""); Editions();
        })));
        body.Children.Add(controls);
        var versions=shelf.History(work.Id);
        var selection=new ComboBox { ItemsSource=versions,HorizontalAlignment=HorizontalAlignment.Stretch };
        var changes=Column();
        void Compare()
        {
            if (selection.SelectedItem is not Snapshot chosen) return;
            var previous=shelf.Previous(work.Id,chosen.Id);
            changes.Children.Clear();
            changes.Children.Add(Label($"{previous.Title}   ·   {previous.Chapters.Count} secciones   ·   {previous.Glossary.Count} fichas"));
            changes.Children.Add(Action("Restaurar como obra nueva",()=>Run(()=>{
                var copy=shelf.RestoreCopy(work.Id,chosen.Id);
                Open(copy,1);
            })));
            changes.Children.Add(Kicker("Cambios por sección   /   Versión elegida y actual"));
            var before=previous.Chapters.ToDictionary(c=>c.Id);
            var after=work.Chapters.ToDictionary(c=>c.Id);
            foreach (var id in before.Keys.Union(after.Keys))
            {
                var old=before.GetValueOrDefault(id);
                var now=after.GetValueOrDefault(id);
                if (System.Text.Json.JsonSerializer.Serialize(old)==System.Text.Json.JsonSerializer.Serialize(now)) continue;
                var label=old==null?"Nueva":now==null?"Eliminada":"Modificada";
                var detail=new Expander { Header=label+"   ·   "+(now??old)!.Title,HorizontalAlignment=HorizontalAlignment.Stretch };
                detail.Expanded+=(_,_)=>{
                    if(detail.Content!=null)return;
                    var columns=new Grid {ColumnDefinitions=new ColumnDefinitions("*,*"),ColumnSpacing=15};
                    foreach(var (chapter,index) in new[]{(old,0),(now,1)})
                    {
                        var side=Column();
                        side.Children.Add(Kicker(index==0?"Antes":"Actual"));
                        if(chapter!=null)
                        {
                            side.Children.Add(Label($"{chapter.Title}   ·   {Organization.Words(chapter.PlainText)} palabras   ·   {chapter.Images.Count} imágenes"));
                            side.Children.Add(new SelectableTextBlock{Text=string.Join("\n",new[]{chapter.Kicker,chapter.Byline,chapter.PlainText,chapter.LatexContent,chapter.Summary,chapter.Detail,chapter.AuthorMemo}
                                .Concat(chapter.Entries.Select(e=>$"{e.Heading} · {e.Organization} · {e.Period}\n{e.Description}"))
                                .Concat(chapter.ImageCaptions.Values).Where(s=>s!="")),TextWrapping=TextWrapping.Wrap});
                        }
                        Grid.SetColumn(side,index); columns.Children.Add(side);
                    }
                    var comparison=Column();comparison.Children.Add(columns);
                    if(old!=null)comparison.Children.Add(Action("Recuperar esta sección y guardar el estado actual",()=>Run(()=>{
                        shelf.Checkpoint(work.Id,session.Revision,"Antes de recuperar "+old.Title);
                        shelf.RecoverSection(work,chosen.Id,id);
                        chapter=work.Chapters.First(c=>c.Id==id);
                        Changed();if(TrySave())Editor();
                    })));
                    detail.Content=comparison;
                };
                changes.Children.Add(detail);
            }
            if (changes.Children.Count==3) changes.Children.Add(Label("Las secciones siguen iguales. Pueden haber cambiado los datos de la obra o las fichas."));
        }
        if(versions.Count==0) body.Children.Add(Label("Guarda tu primer borrador para poder compararlo."));
        else
        {
            body.Children.Add(selection); body.Children.Add(changes);
            selection.SelectionChanged+=(_,_)=>Run(Compare);
            selection.SelectedIndex=0;
        }
        page.Content=new ScrollViewer{Content=SheetOf(body,940)};
    }

    void Publication()=>PublicationPage(0);
    void PublicationPage(int selected)
    {
        if (!TrySave() || current is not {} work) return;
        Navigate("Publicar");
        var body=Column(16);
        body.Children.Add(Kicker("Centro de publicación   /   "+work.Type));
        body.Children.Add(Display(work.Title,32));
        body.Children.Add(Label($"{work.Chapters.Count} secciones   ·   {work.Chapters.Sum(c=>Organization.Words(c.PlainText)):N0} palabras   ·   Revisión {session.Revision}"));
        var checks=Column(8);
        checks.Children.Add(Kicker("Revisión previa"));
        var images=work.Chapters.SelectMany(c=>c.Images).Concat(work.Glossary.Select(n=>n.ImagePath))
            .Append(work.CoverImage).Append(work.BackImage).Where(k=>k!="").Distinct().ToList();
        var missing=images.Where(key=>!File.Exists(Path.Combine(shelf.Media,Path.GetFileName(key)))).ToList();
        checks.Children.Add(Label($"{images.Count} imágenes distintas   ·   {missing.Count} ausentes"));
        foreach (var image in missing) checks.Children.Add(Label(image,12));
        var destinations=new Dictionary<string,HashSet<WorkLink>>();
        foreach(var link in work.Links)
        {
            if(!destinations.TryGetValue(link.WorkId,out var valid))
            {
                try{valid=Destinations(shelf.Open(link.WorkId).Work).Select(d=>d.Link).ToHashSet();}
                catch(InvalidDataException){valid=[];}
                destinations[link.WorkId]=valid;
            }
            if(!valid.Contains(link))
            {
                checks.Children.Add(QuietAction("Hay enlaces sin destino · Revisar en Organizar",()=>Run(Overview)));
                break;
            }
        }
        if (work.Author=="") checks.Children.Add(Label("Falta el autor en la ficha editorial."));
        if (work.UseTexSource) checks.Children.Add(Label("La publicación usa la fuente LaTeX personalizada."));
        else foreach (var c in work.Chapters.Where(c=>string.IsNullOrWhiteSpace(c.Title)))
            checks.Children.Add(QuietAction("Revisar sección sin título",()=>{chapter=c;Editor();}));
        var review=Column();
        review.Children.Add(Card(checks));
        review.Children.Add(QuietAction("Guardar un borrador en el historial →",()=>Run(Editions)));
        var output=Column();
        var actions=new WrapPanel();

        actions.Children.Add(Action("Vista previa y PNG",async()=>await Preview()));
        actions.Children.Add(Action("Exportar PDF…",async()=>await Export(true)));
        output.Children.Add(Action("Proyecto LaTeX…",async()=>await Export(false)));
        if(work.IsNovel)output.Children.Add(Action("Edición completa y fichas…",async()=>await Guard(CompleteEdition)));
        body.Children.Add(actions);
        output.Children.Add(Card(Formats()));
        body.Children.Add(new TabControl{Name="PublicationTabs",ItemsSource=PublicationTabs(work,review,output),SelectedIndex=selected});
        page.Content=new ScrollViewer{Content=SheetOf(body,860)};
    }
}
