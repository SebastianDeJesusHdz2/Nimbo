using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Nimbo.Core;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    static readonly FontFamily HeadlineSerif = new("Georgia, Liberation Serif, serif");

    // La copia permite explorar diseños sin que el autoguardado confirme un ensayo.
    async Task DesignSpread(Chapter original)
    {
        var proof = session.Snapshot();
        var section = proof.Chapters.Single(x => x.Id == original.Id);
        var host = new Grid { Background=Sheet, ColumnDefinitions = new ColumnDefinitions("268,*"), ColumnSpacing = 18, Margin = new Thickness(18) };
        var tools = Column(8);
        var preview = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var pages = Label("", 12);
        int index = 0;
        var all=new CheckBox{Content="Aplicar estilo a toda la revista"};
        var pair=new CheckBox{Content="Doble página"};

        var dialog = new Window {
            Title = "Mesa de revista", RequestedThemeVariant=RequestedThemeVariant, Background = Sheet, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(1100, Bounds.Width * .95), Height = Math.Min(800, Bounds.Height * .95),
            MinWidth = 640, MinHeight = 440, Content = host
        };
        var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
        void Render()
        {
            wait.Stop();
            var sheets = BuildDocumentPages(proof,780).Where(p => p.Section == section).ToList();
            if (sheets.Count == 0) return;
            index = Math.Clamp(index, 0, sheets.Count - 1);
            pages.Text = $"Hoja {index+1} de {sheets.Count}   ·   {section.ColumnCount} col.";
            var spread=Row();
            spread.Children.Add(sheets[index].BuildSheet());
            if(pair.IsChecked==true && index+1<sheets.Count)spread.Children.Add(sheets[index+1].BuildSheet());
            preview.Content = new Viewbox { Stretch = Stretch.Uniform, Child = spread };
        }
        void Schedule() { wait.Stop(); wait.Start(); }
        wait.Tick += (_,_) => Render();
        dialog.Closed += (_,_) => wait.Stop();
        var panel = new DockPanel();
        var actions = new WrapPanel();
        var apply = Action("Aplicar", () => dialog.Close(true));
        Emphasize(apply);
        actions.Children.Add(all);actions.Children.Add(apply);
        actions.Children.Add(QuietAction("Cancelar", () => dialog.Close(false)));
        DockPanel.SetDock(actions,Dock.Bottom);
        panel.Children.Add(actions);
        panel.Children.Add(new ScrollViewer { Content = tools });
        host.Children.Add(panel);
        var right = new DockPanel();
        var nav = Row();
        nav.Children.Add(QuietAction("‹", () => { index--; Render(); }));
        nav.Children.Add(pages);nav.Children.Add(pair);pair.IsCheckedChanged+=(_,_)=>Render();
        nav.Children.Add(QuietAction("›", () => { index++; Render(); }));
        DockPanel.SetDock(nav,Dock.Bottom);
        right.Children.Add(nav);
        right.Children.Add(preview);
        Grid.SetColumn(right,1);
        host.Children.Add(right);

        void Fields()
        {
            tools.Children.Clear();
            tools.Children.Add(Kicker("Mesa de revista"));
            tools.Children.Add(Display(section.Title,23));
            var presets = new WrapPanel();
            foreach (var layout in MagazineLayout.All)
            {
                var tile = QuietAction(layout.Name, () => { layout.Apply(section); index=0; Fields(); Render(); });
                ToolTip.SetTip(tile, $"{layout.Columns} col. · " + (layout.LeadImage ? "Foto de apertura" : "Fotos en el texto"));
                presets.Children.Add(tile);
            }
            tools.Children.Add(presets);
            var otherSections=proof.Chapters.Where(c=>c!=section).ToArray();
            if(otherSections.Length>0){
                var copy=new ComboBox{PlaceholderText="Copiar diseño de otra sección",ItemsSource=otherSections,HorizontalAlignment=HorizontalAlignment.Stretch};
                copy.SelectionChanged+=(_,_)=>{
                    if(copy.SelectedItem is not Chapter source) return;
                    MagazineLayout.CopyStyle(source,section);
                    index=0;
                    Fields();
                    Render();
                };
                tools.Children.Add(copy);
            }
            void Input(string name, string value, Action<string> update)
            {
                var box = new TextBox { Watermark=name, Text=value, TextWrapping=TextWrapping.Wrap };
                tools.Children.Add(Label(name,12));
                tools.Children.Add(box);
                box.TextChanged += (_,_) => { update(box.Text ?? ""); Schedule(); };
            }
            Input("Antetítulo", section.Kicker, v=>section.Kicker=v);
            Input("Firma y créditos", section.Byline, v=>section.Byline=v);
            Choice(tools,"Titular",["Normal","Grande · sans","Grande · serif"],
                !section.DisplayHeadline?"Normal":section.SerifHeadline?"Grande · serif":"Grande · sans",
                v=>{ section.DisplayHeadline=v!="Normal"; section.SerifHeadline=v=="Grande · serif"; Schedule(); });
            Choice(tools,"Columnas",["1","2","3","4"], section.ColumnCount.ToString(),
                v=>{ section.TextColumns=int.Parse(v); Schedule(); });
            void Toggle(string name, bool value, Action<bool> set)
            {
                var check = new CheckBox { Content=name, IsChecked=value };
                check.IsCheckedChanged += (_,_) => { set(check.IsChecked==true); Schedule(); };
                tools.Children.Add(check);
            }
            void Scale(string name, int min, int max, int value, Action<int> set)
            {
                var caption = Label($"{name} · {value}",12);
                var slider = new Slider { Minimum=min, Maximum=max, TickFrequency=1, IsSnapToTickEnabled=true, Value=value };
                slider.ValueChanged += (_,_) => {
                    var n=(int)Math.Round(slider.Value);
                    caption.Text=$"{name} · {n}"; set(n); Schedule();
                };
                tools.Children.Add(caption);
                tools.Children.Add(slider);
            }
            Scale("Separación en puntos",8,32,section.Gap,v=>section.ColumnGap=v);
            Toggle("Filete entre columnas", section.ColumnRule, v=>section.ColumnRule=v);
            Toggle("Comenzar en página nueva",section.StartOnNewPage,v=>section.StartOnNewPage=v);
            Toggle("Foto a todo el ancho",section.FullWidthLeadImage,v=>section.FullWidthLeadImage=v);
            if (section.Images.Count == 0) tools.Children.Add(Label("Inserta una imagen en el manuscrito para ver la apertura.",12));
            Scale("Altura máxima de foto (%)",15,60,section.PhotoPercent,v=>section.LeadHeight=v);
        }
        Fields();
        Render();
        if (!await dialog.ShowDialog<bool>(this)) return;
        if(all.IsChecked==true)
        {
            if(!TrySave())return;
            shelf.Checkpoint(current!.Id,session.Revision,"Antes del diseño global de revista");
            foreach(var item in current.Chapters)MagazineLayout.CopyStyle(section,item);
        }
        original.Kicker=section.Kicker.Trim();
        original.Byline=section.Byline.Trim();
        MagazineLayout.CopyStyle(section,original);
        Changed();
        Editor();
    }
}
