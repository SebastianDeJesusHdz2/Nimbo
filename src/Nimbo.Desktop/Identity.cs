using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nimbo.Core;
using System.Text.Json;

namespace Nimbo.Desktop;

public sealed partial class Studio
{
    void MeasureField(StackPanel panel,string caption,double initial,int min,int max,Action<int> set)
    {
        var row=new DockPanel();
        var number=new NumericUpDown {Width=128,Minimum=min,Maximum=max,Value=(decimal)Math.Clamp(initial,min,max),FormatString="0"};
        number.ValueChanged+=(_,_)=>{if(number.Value is decimal v){set((int)v);Changed();}};
        DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);
        var label=Label(caption);label.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(label);
        panel.Children.Add(row);
    }

    void Identity(StackPanel data,Work work)
    {
        data.Children.Add(Kicker("Identidad editorial"));
        Field(data,"Género",work.Genre,s=>work.Genre=s);
        Field(data,"Estado del proyecto",work.Status,s=>work.Status=s);
        string[] standard=["Seudónimo","Colaboradores","Editorial","Edición","ISBN","Idioma","Fecha de publicación","Licencia y derechos","Biografía"];
        foreach(var key in standard.Union(work.Metadata.Keys).ToArray())
            Field(data,key,work.Metadata.GetValueOrDefault(key,""),v=>work.Metadata[key]=v,key=="Biografía");
        var custom=new TextBox { Watermark="Nombre de un campo propio" };
        data.Children.Add(custom);
        data.Children.Add(QuietAction("+ Campo",()=>{
            var key=custom.Text?.Trim()??"";
            if(key.Length==0 || standard.Contains(key)||!work.Metadata.TryAdd(key,""))return;
            Field(data,key,"",v=>work.Metadata[key]=v).Focus();custom.Text="";Changed();
        }));
    }
    void Appearance(StackPanel style,Work work,Action jacket)
    {
        var preview=new ContentControl();
        bool back=false;
        void Render()
        {
            if(!work.IsNovel && work.Type!="Revista")return;
            preview.Content=new Viewbox { Height=330, Child=BuildNovelCoverCanvas(work,back,420) };
        }
        if(work.IsNovel || work.Type=="Revista")
        {
            var face=Row();
            face.Children.Add(Action("Portada",()=>{back=false;Render();}));
            if(work.IsNovel)face.Children.Add(Action("Contraportada",()=>{back=true;Render();}));
            style.Children.Add(face);style.Children.Add(preview);
            preview.AttachedToVisualTree+=(_,_)=>Render();
            Choice(style,"Tipografía de cubierta",["Serif","Sans"],work.CoverFont,v=>{work.CoverFont=v;Changed();Render();});
            MeasureField(style,"Título en puntos",work.CoverPoints,16,40,v=>{work.CoverPoints=v;Render();});
            MeasureField(style,"Opacidad de la placa (%)",work.CoverOpacity,0,100,v=>{work.CoverOpacity=v;Render();});
            var ink=new TextBox{Text=work.CoverInk,Width=115};
            var colors=new WrapPanel();colors.Children.Add(ink);
            void Apply(string text)
            {
                if(text.Length!=7 || !text.StartsWith('#') || !Color.TryParse(text,out _)){status.Text="Usa un color #RRGGBB";return;}
                work.CoverInk=ink.Text=text;Changed();Render();
            }
            colors.Children.Add(Action("Color de texto",()=>Apply(ink.Text??"")));
            foreach(var hex in new[]{"#FFFFFF","#FFF2D3","#F2C469","#A8E5D5","#22252A"})
            {
                var swatch=Action("",()=>Apply(hex));swatch.Background=Brush.Parse(hex);swatch.Width=34;ToolTip.SetTip(swatch,hex);colors.Children.Add(swatch);
            }
            style.Children.Add(colors);
        }
        if(work.CoverImage!="")
        {
            var swatches=new WrapPanel();
            style.Children.Add(QuietAction("Obtener paleta de la portada",()=>Run(()=>{
                using var image=SkiaSharp.SKBitmap.Decode(Path.Combine(shelf.Media,Path.GetFileName(work.CoverImage)));
                if(image==null)throw new InvalidDataException("Imagen no disponible.");
                var samples=new Dictionary<int,int>();
                for(int y=0;y<image.Height;y+=Math.Max(1,image.Height/100))
                    for(int x=0;x<image.Width;x+=Math.Max(1,image.Width/100))
                    {
                        var c=image.GetPixel(x,y);
                        if(c.Alpha<128)continue;
                        int key=(c.Red>>5)*64+(c.Green>>5)*8+(c.Blue>>5);
                        samples[key]=samples.GetValueOrDefault(key)+1;
                    }
                swatches.Children.Clear();
                foreach(var bin in samples.OrderByDescending(k=>k.Value).Take(8))
                {
                    var n=bin.Key;
                    var hex=$"#{(n/64)*32+16:X2}{(n/8%8)*32+16:X2}{(n%8)*32+16:X2}";
                    var tile=Action("",()=>{work.CoverColor=hex;Changed();jacket();Render();status.Text="Color de cubierta · "+hex;});
                    tile.Width=42;tile.Background=Brush.Parse(hex);ToolTip.SetTip(tile,"Usar "+hex+" en la cubierta");
                    swatches.Children.Add(tile);
                }
            })));
            style.Children.Add(swatches);
        }
        Choice(style,"Tinta de títulos interiores",Inks,work.PrintAccent,v=>{work.PrintAccent=v;Changed();});
        CoverSettings(style,work,()=>{jacket();Render();});
    }

    static Publication CloneLayout(Publication p)=>JsonSerializer.Deserialize<Publication>(JsonSerializer.Serialize(p))!;
    void PrintDesk()=>PublicationPage(1);
    TabItem[] PublicationTabs(Work w,StackPanel review,StackPanel output)
    {
        var layout=Column();var extras=Column();var source=Column();var profiles=Column();
        var p=w.Publication;
        PrintSettings(layout,extras,w);
        if(w.Type!="Presentación")
        {
            void Toggle(StackPanel group,string name,bool value,Action<bool> assign)
            {
                var box=new CheckBox {Content=name,IsChecked=value};
                box.IsCheckedChanged+=(_,_)=>{assign(box.IsChecked==true);Changed();};group.Children.Add(box);
            }
            layout.Children.Add(Kicker("Dimensiones para papel personalizado"));
            MeasureField(layout,"Ancho en mm",p.WidthMm,100,450,v=>p.WidthMm=v);
            MeasureField(layout,"Alto en mm",p.HeightMm,140,600,v=>p.HeightMm=v);
            Toggle(layout,"Orientación horizontal",p.Landscape,v=>p.Landscape=v);
            Toggle(layout,"Aplicar márgenes personalizados",p.CustomMargins,v=>p.CustomMargins=v);
            MeasureField(layout,"Superior (mm)",p.TopMm,10,38,v=>p.TopMm=v);
            MeasureField(layout,"Inferior (mm)",p.BottomMm,12,38,v=>p.BottomMm=v);
            MeasureField(layout,"Interior (mm)",p.InnerMm,8,30,v=>p.InnerMm=v);
            MeasureField(layout,"Exterior (mm)",p.OuterMm,8,30,v=>p.OuterMm=v);
            MeasureField(layout,"Encuadernación (mm)",p.GutterMm,0,12,v=>p.GutterMm=v);
            if(w.IsNovel||w.Type=="Revista")
            {
                Toggle(extras,"Incluir página de créditos con los datos de Ficha",p.Credits,v=>p.Credits=v);
                Field(extras,"Dedicatoria opcional",p.Dedication,v=>p.Dedication=v,true);
            }
        }
        ExportScope(extras,output,w);
        SourceSettings(source,w);
        if(w.Type=="Presentación")extras.Children.Add(Label("El formato de las diapositivas se ajusta en Manuscrito. La presentación utiliza páginas 16:9."));

        var name=new TextBox{Watermark="Nombre del perfil de esta obra"};
        profiles.Children.Add(name);
        profiles.Children.Add(Action("Guardar perfil nuevo",()=>{
            var key=name.Text?.Trim()??"";
            if(key=="" || w.Profiles.ContainsKey(key)){status.Text="Elige un nombre nuevo.";return;}
            w.Profiles[key]=new(CloneLayout(p),w.PrintSpacing,w.PrintIndent,w.PrintAccent);
            Changed();PublicationPage(4);
        }));
        foreach(var (key,profile) in w.Profiles)
            profiles.Children.Add(Action("Aplicar · "+key,()=>{
                w.Publication=CloneLayout(profile.Layout);w.PrintSpacing=profile.Spacing;w.PrintIndent=profile.Indent;w.PrintAccent=profile.Ink;
                Changed();PublicationPage(4);
            }));
        return [
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="Revisión",Content=review},
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="Página",Content=layout},
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="Composición",Content=extras},
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="Exportar",Content=output},
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="Perfiles",Content=profiles},
            new TabItem{FontSize=15,Padding=new Thickness(6),Header="LaTeX",Content=source}
        ];
    }
}
