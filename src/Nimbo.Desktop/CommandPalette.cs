using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Nimbo.Core;
using System.Globalization;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    sealed record Command(string Name, string Category, Action Execute)
    {
        public override string ToString() => Name + "    ·    " + Category;
    }

    readonly List<Command> editingCommands = [];

    async Task ShowCommands(bool insertOnly = false)
    {
        var items = editingCommands.Where(c=>insertOnly || c.Category!="Planificar").ToList();
        if (!insertOnly)
        {
            items.Add(new("Biblioteca","Ir a",Library));
            items.Add(new("Fondos y transparencia","Apariencia",()=>PreferencesAt(1)));
            items.Add(new("Cambiar fondo","Apariencia",async()=>await Guard(()=>LoadBackground(shuffle:true))));
            items.Add(new("Fragmentos de la biblioteca","Recursos",async()=>await Guard(()=>TextResources())));
            items.Add(new("Biblioteca de recursos","Ir a",async()=>await Guard(()=>ShowResources())));
            items.Add(new("Preferencias","Ir a",Preferences));
            if (current is {} work)
            {
                items.Add(new("Universo","Ir a",()=>UniversePage()));
                items.Add(new("Historial de versiones","Obra",Editions));
                items.Add(new("Centro de publicación","Publicar",Publication));
                items.Add(new("Organizar · colección, etiquetas y enlaces","Ir a",Overview));
                items.Add(new("Estadísticas y metas de escritura","Ir a",Statistics));
                items.Add(new("Diseño · cubierta, colores y estilo","Ir a",Design));
                items.Add(new("Configuración de página","Publicar",PrintDesk));
                items.Add(new("Exportar a otros formatos","Publicar",()=>PublicationPage(3)));
                items.Add(new("Manuscrito","Ir a",Editor));
                items.Add(new("Ficha de la obra","Ir a",Details));
                items.Add(new("Lectura","Ir a",()=>ReadSection(chapter)));
                if (work.IsNovel) items.Add(new("Glosario","Ir a",()=>Glossary(null)));
                items.Add(new("Guardar","Obra",()=>TrySave()));
                items.Add(new("Vista previa de impresión","Publicar",async()=>await Preview()));
                items.Add(new("Exportar PDF","Publicar",async()=>await Export(true)));
                items.Add(new("Proyecto LaTeX","Publicar",async()=>await Export(false)));
                foreach (var section in WorldModel.Ordered(work))
                    items.Add(new(section.Title,"Sección",()=>{chapter=section; RememberSection(work,section); Editor();}));
            }
            else
                foreach (var entry in shelf.List())
                    items.Add(new(entry.Title,entry.Type,()=>{var item=shelf.Open(entry.Id);Open(item.Work,item.Revision);}));
        }
        var body=Column(10);
        body.Margin=new Thickness(20);
        body.Children.Add(Kicker(insertOnly?"Insertar en el manuscrito":"Comandos de Nimbo"));
        var query=new TextBox { Watermark=insertOnly?"Tabla, imagen, cita…":"Busca una acción, obra o sección…" };
        var results=new ListBox { Height=272 };
        var hint=Label("",12);
        body.Children.Add(query);
        body.Children.Add(results);
        body.Children.Add(hint);
        var dialog=new Window { RequestedThemeVariant=RequestedThemeVariant, Title="Comandos", Content=body, Width=540, SizeToContent=SizeToContent.Height,
            CanResize=false, WindowStartupLocation=WindowStartupLocation.CenterOwner, Background=Sheet };
        void Search()
        {
            var text=(query.Text??"").Trim().TrimStart('/');
            var matches=items.Where(i=>CultureInfo.CurrentCulture.CompareInfo.IndexOf(i.ToString(),text,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace)>=0).ToArray();
            results.ItemsSource=matches;
            results.SelectedIndex=matches.Length==0?-1:0;
            hint.Text=matches.Length==0?"Sin coincidencias. Prueba otra palabra.":"↑ ↓  Elegir      Intro  Ejecutar      Esc  Cancelar";
        }
        void Pick() { if(results.SelectedItem is Command command) dialog.Close(command); }
        query.TextChanged+=(_,_)=>Search();
        results.DoubleTapped+=(_,_)=>Pick();
        var accept=Action(insertOnly?"Insertar":"Ejecutar",Pick);
        Emphasize(accept);
        body.Children.Add(accept);
        dialog.AddHandler(KeyDownEvent,(_,e)=>{
            if(e.Key==Key.Escape) dialog.Close();
            else if(e.Key==Key.Enter) Pick();
            else if(e.Key is Key.Down or Key.Up && results.ItemCount>0) {
                results.SelectedIndex=Math.Clamp(results.SelectedIndex+(e.Key==Key.Down?1:-1),0,results.ItemCount-1);
                results.ScrollIntoView(results.SelectedIndex);
            } else return;
            e.Handled=true;
        },RoutingStrategies.Tunnel);
        dialog.Opened+=(_,_)=>query.Focus();
        Search();
        if(await dialog.ShowDialog<Command?>(this) is {} picked) Run(picked.Execute);
    }

    void AddWritingTools(Work work,Chapter section,DraftSurface draft,Panel toolbar,MenuFlyout insert,
                         Action<string> put,Func<bool,Task> pictures)
    {
        void Snippet(string label,string text,string group)
        {
            editingCommands.Add(new(label,group,()=>put(text)));
            insert.Items.Add(MenuAction(label,()=>put(text)));
        }
        foreach(var item in WritingBlocks.For(work.Type)) Snippet(item.Label,item.Content,work.Type);
        foreach(var item in EditorialTemplate.QuickSnippets(work.Type))
            editingCommands.Add(new(item.Label,work.Type,()=>put(item.Content)));
        editingCommands.Add(new("Imagen","Insertar",async()=>await Guard(()=>pictures(false))));
        if(work.Type!="Presentación"){
            editingCommands.Add(new("Galería","Insertar",async()=>await Guard(()=>pictures(true))));
            editingCommands.Add(new("Salto de página","Insertar",()=>put("\n[[Página]]\n")));
        }
        if(work.Type=="Revista")
            editingCommands.Add(new("Mesa de revista","Diseño",async()=>await Guard(()=>DesignSpread(section))));
        editingCommands.Add(new("Tabla","Insertar",async()=>await Guard(()=>InsertTable(put))));
        editingCommands.Add(new("Cita","Insertar",()=>put("> ")));
        editingCommands.Add(new("Subapartado","Insertar",()=>put("### ")));
        editingCommands.Add(new("Lista","Insertar",()=>put("- ")));
        editingCommands.Add(new("Enlace a obra, sección o ficha","Insertar",async()=>await Guard(()=>InsertReference(work,put))));
        editingCommands.Add(new("Fragmentos y plantillas","Recursos",async()=>await Guard(()=>TextResources(put,draft.Active.SelectedText??""))));
        editingCommands.Add(new("Buscar y reemplazar en la obra","Editar",async()=>await Guard(()=>SearchWork(work))));
        editingCommands.Add(new("Duplicar sección","Editar",()=>DuplicateSection(work,section)));
        editingCommands.Add(new("Nota privada de la sección","Editar",async()=>await Guard(async()=>{
            var form=Column();var memo=new TextBox{Text=section.AuthorMemo,AcceptsReturn=true,MinHeight=220};form.Children.Add(memo);
            if(await WorldForm("Nota privada",form,()=>true)){section.AuthorMemo=memo.Text??"";Changed();Editor();}
        })));
        editingCommands.Add(new("Barra literal /","Insertar",()=>put("/")));
        toolbar.Children.Add(QuietAction("/ Bloques",async()=>await Guard(()=>ShowCommands(true))));
        foreach(var box in draft.Blocks)
            box.AddHandler(InputElement.TextInputEvent,(_,e)=>{
                if(e.Text!="/" || box.SelectionStart!=box.SelectionEnd) return;
                var offset=box.CaretIndex;
                if(offset>0 && (box.Text??"")[offset-1]!='\n') return;
                e.Handled=true;
                Dispatcher.UIThread.Post(async()=>await Guard(()=>ShowCommands(true)));
            },RoutingStrategies.Tunnel);
    }

    async Task InsertTable(Action<string> put)
    {
        var form=Column(10);
        form.Margin=new Thickness(20);
        var entries=new Dictionary<(int,int),TextBox>();
        var rows=new NumericUpDown{Minimum=1,Maximum=12,Value=3,FormatString="0",Width=98};
        var cols=new NumericUpDown{Minimum=2,Maximum=6,Value=3,FormatString="0",Width=98};
        var dimensions=Row();
        dimensions.Children.Add(Label("Filas")); dimensions.Children.Add(rows);
        dimensions.Children.Add(Label("Columnas")); dimensions.Children.Add(cols);
        form.Children.Add(dimensions);
        var cells=Column(4);
        form.Children.Add(new ScrollViewer{Content=cells,MaxHeight=288,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto});
        int height=0,width=0;
        void Build()
        {
            height=(int)(rows.Value??1); width=(int)(cols.Value??2);
            cells.Children.Clear();
            for(int i=0;i<=height;i++){
                var line=Row();
                for(int j=0;j<width;j++){
                    var old=entries.GetValueOrDefault((i,j))?.Text;
                    var input=new TextBox{Width=132,Text=old,Watermark=i==0?$"Título {j+1}":$"{i} · {j+1}"};
                    entries[(i,j)]=input;
                    line.Children.Add(input);
                }
                cells.Children.Add(line);
            }
        }
        rows.ValueChanged+=(_,_)=>Build(); cols.ValueChanged+=(_,_)=>Build(); Build();
        var dialog=new Window{RequestedThemeVariant=RequestedThemeVariant,Title="Crear tabla",Background=Sheet,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=590,SizeToContent=SizeToContent.Height,Content=form};
        form.Children.Add(Action("Insertar tabla",()=>dialog.Close(true)));
        if(!await dialog.ShowDialog<bool>(this))return;
        var lines=new List<string>();
        for(int i=0;i<=height;i++){
            string Cell(int j){
                string value=(entries[(i,j)].Text??"").Trim().Replace('|','¦').Replace('\n',' ').Replace('\r',' ');
                return i==0 && value==""?$"Título {j+1}":value;
            }
            lines.Add("| "+string.Join(" | ",Enumerable.Range(0,width).Select(Cell))+" |");
        }
        lines.Insert(1,"|"+string.Concat(Enumerable.Repeat("---|",width)));
        put("\n"+string.Join("\n",lines)+"\n");
    }
}
