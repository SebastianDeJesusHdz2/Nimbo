using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using SkiaSharp;

namespace Nimbo.Desktop;

// PDFium serializes access, including when a PNG export runs in the background.
internal sealed class PdfReader : IDisposable
{
    const string Lib="pdfium";
    [DllImport(Lib)] static extern void FPDF_InitLibrary();
    [DllImport(Lib)] static extern nint FPDF_LoadMemDocument(nint data,int length,nint password);
    [DllImport(Lib)] static extern int FPDF_GetPageCount(nint document);
    [DllImport(Lib)] static extern nint FPDF_LoadPage(nint document,int index);
    [DllImport(Lib)] static extern double FPDF_GetPageWidth(nint page);
    [DllImport(Lib)] static extern double FPDF_GetPageHeight(nint page);
    [DllImport(Lib)] static extern nint FPDFBitmap_CreateEx(int width,int height,int format,nint buffer,int stride);
    [DllImport(Lib)] static extern void FPDF_RenderPageBitmap(nint bitmap,nint page,int x,int y,int width,int height,int rotate,int flags);
    [DllImport(Lib)] static extern void FPDFBitmap_Destroy(nint bitmap);
    [DllImport(Lib)] static extern void FPDF_ClosePage(nint page);
    [DllImport(Lib)] static extern void FPDF_CloseDocument(nint document);
    static readonly object gate=new();
    static PdfReader()=>FPDF_InitLibrary();
    GCHandle memory;
    nint document;
    public int Count { get; }
    public PdfReader(string path)
    {
        var data=File.ReadAllBytes(path);
        lock(gate)
        {
            memory=GCHandle.Alloc(data,GCHandleType.Pinned);
            try
            {
                document=FPDF_LoadMemDocument(memory.AddrOfPinnedObject(),data.Length,0);
                if(document==0 || (Count=FPDF_GetPageCount(document))<1)throw new IOException("No hay páginas disponibles.");
            }
            catch { Dispose();throw; }
        }
    }

    public byte[] Render(int index,int longest)
    {
        lock(gate)
        {
            ObjectDisposedException.ThrowIf(document==0,this);
            var page=FPDF_LoadPage(document,index);
            if(page==0)throw new IOException("Página no disponible.");
            try
            {
                var w=FPDF_GetPageWidth(page);var h=FPDF_GetPageHeight(page);
                var scale=longest/Math.Max(w,h);
                using var pixels=new SKBitmap(Math.Max(1,(int)(w*scale)),Math.Max(1,(int)(h*scale)),SKColorType.Bgra8888,SKAlphaType.Premul);
                pixels.Erase(SKColors.White);
                var bitmap=FPDFBitmap_CreateEx(pixels.Width,pixels.Height,4,pixels.GetPixels(),pixels.RowBytes);
                if(bitmap==0)throw new IOException("No se pudo preparar la imagen.");
                try { FPDF_RenderPageBitmap(bitmap,page,0,0,pixels.Width,pixels.Height,0,1); }
                finally {FPDFBitmap_Destroy(bitmap);}
                using var png=pixels.Encode(SKEncodedImageFormat.Png,100);
                return png.ToArray();
            }
            finally {FPDF_ClosePage(page);}
        }
    }
    public void Dispose()
    {
        lock(gate)
        {
            if(document!=0)FPDF_CloseDocument(document);
            document=0;
            if(memory.IsAllocated)memory.Free();
        }
    }
}

public sealed partial class Studio
{
    async Task ViewPdf(string path)
    {
        using var reader=new PdfReader(path);
        var window=new Window {Title="Prueba de impresión",Width=1050,Height=800,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=PanelColor};
        var root=new DockPanel {Margin=new Thickness(14)};
        window.Content=root;
        var toolbar=new WrapPanel{Margin=new Thickness(0,0,0,12)};
        DockPanel.SetDock(toolbar,Dock.Top);root.Children.Add(toolbar);
        var sheets=Row();sheets.HorizontalAlignment=HorizontalAlignment.Center;
        var scroll=new ScrollViewer {Content=sheets,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto};
        root.Children.Add(scroll);
        var number=new NumericUpDown {Minimum=1,Maximum=reader.Count,Value=1,Width=96,FormatString="0"};
        var spread=new CheckBox {Content="Doble página",IsChecked=false};
        var zoom=new ComboBox {ItemsSource=new[]{"50 %","75 %","100 %","125 %","150 %","200 %"},SelectedIndex=2};
        var images=new List<Bitmap>();
        void Clear(){sheets.Children.Clear();foreach(var image in images)image.Dispose();images.Clear();}
        void ShowPages()
        {
            Clear();scroll.Offset=default;
            var first=Math.Clamp((int)(number.Value??1)-1,0,reader.Count-1);
            for(int i=first;i<Math.Min(reader.Count,first+(spread.IsChecked==true?2:1));i++)
            {
                using var data=new MemoryStream(reader.Render(i,1800));
                var image=new Bitmap(data); images.Add(image);
                var k=new[]{.5,.75,1,1.25,1.5,2}[Math.Max(0,zoom.SelectedIndex)]*(spread.IsChecked==true?465:700)/Math.Max(image.Size.Width,image.Size.Height);
                sheets.Children.Add(new Image {Source=image,Width=image.Size.Width*k,Height=image.Size.Height*k});
            }
        }
        toolbar.Children.Add(Action("‹",()=>number.Value=Math.Max(1,(number.Value??1)-(spread.IsChecked==true?2:1))));
        toolbar.Children.Add(number); toolbar.Children.Add(Label($" de {reader.Count}  "));
        toolbar.Children.Add(Action("›",()=>number.Value=Math.Min(reader.Count,(number.Value??1)+(spread.IsChecked==true?2:1))));
        toolbar.Children.Add(zoom);toolbar.Children.Add(spread);
        var feedback=Label("",12);
        toolbar.Children.Add(Action("Guardar PDF…",async()=>{
            try
            {
                var file=await window.StorageProvider.SaveFilePickerAsync(new(){SuggestedFileName="Edición.pdf",DefaultExtension="pdf"});
                if(file?.TryGetLocalPath() is string destination)
                {
                    var temp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try {File.Copy(path,temp);File.Move(temp,destination,true);}
                    finally {File.Delete(temp);}
                    feedback.Text="PDF guardado";
                }
            }catch(Exception ex){feedback.Text=ex.Message;}
        }));
        bool writing=false;
        window.Closing+=(_,e)=>e.Cancel=writing;
        toolbar.Children.Add(Action("Todas a PNG…",async()=>{
            try
            {
                var folder=(await window.StorageProvider.OpenFolderPickerAsync(new(){Title="Carpeta para las páginas"})).FirstOrDefault()?.TryGetLocalPath();
                if(folder==null)return;
                var output=Directory.CreateDirectory(Path.Combine(folder,"Páginas "+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"))).FullName;
                writing=true;toolbar.IsEnabled=false;
                for(int i=0;i<reader.Count;i++)
                {
                    feedback.Text=$"  {i+1} / {reader.Count}";
                    await Task.Run(()=>File.WriteAllBytes(Path.Combine(output,$"{i+1:D4}.png"),reader.Render(i,3000)));
                }
                feedback.Text="  Guardado en "+output;
            }catch(Exception ex){feedback.Text=ex.Message;}
            finally{writing=false;toolbar.IsEnabled=true;}
        }));
        toolbar.Children.Add(feedback);
        number.ValueChanged+=(_,_)=>Run(ShowPages);zoom.SelectionChanged+=(_,_)=>Run(ShowPages);spread.IsCheckedChanged+=(_,_)=>Run(ShowPages);
        try {ShowPages(); await window.ShowDialog(this);}
        finally {Clear();}
    }
}
