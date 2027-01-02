using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Nimbo.Core;
using Nimbo.Storage;
using Nimbo.Publishing;
using Velopack;
using Velopack.Sources;

namespace Nimbo.Desktop;

public sealed partial class Studio : Window
{
    readonly Shelf shelf;
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly ContentControl page = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1.2) };
    readonly Button updateButton = new() { Content = "Actualizar", IsVisible = false };
    readonly UpdateManager updater = new(new GithubSource("https://github.com/SebastianDeJesusHdz2/Nimbo", null, true));
    UpdateInfo? update;
    readonly Nimbo.Application.ManuscriptSession session;
    Work? current => session.Current;
    Chapter? chapter;


    static IBrush Accent = Brush.Parse("#A4DACC");
    static IBrush PanelColor = Brush.Parse("#202A32");

    readonly bool isAutomatedVerification;
    public Studio(string? testLibrary=null)
    {
        isAutomatedVerification = testLibrary != null;
        shelf=new Shelf(testLibrary??UserLibrary.OpenDirectory(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)));
        session = new(shelf);
        using(var icon=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Nimbo.Desktop/Art/nimbo.png")))Icon=new WindowIcon(icon);
        Title = "Nimbo · Cristal"; Width = 1280; Height = 850;WindowState=WindowState.Maximized; MinWidth = 760; MinHeight = 540;
        Background = Brush.Parse("#141C23");
        var frame = new DockPanel();
        DockPanel.SetDock(header,Dock.Top);
        frame.Children.Add(header);
        DockPanel.SetDock(masthead,Dock.Left);
        frame.Children.Add(masthead);
        page.Margin=new Thickness(22,15,22,0);
        var footer = Row(); footer.Margin=new Thickness(22,5);status.FontSize=12;footer.Children.Add(status); footer.Children.Add(updateButton);
        footer.Children.Add(QuietAction("Ctrl + K   Comandos",async()=>await Guard(()=>ShowCommands())));
        AddHandler(InputElement.KeyDownEvent, async (_,e)=>{
            if(e.Key==Key.B && e.KeyModifiers==(KeyModifiers.Control|KeyModifiers.Shift)){e.Handled=true;await Guard(()=>LoadBackground(shuffle:true));return;}
            if(e.Key!=Key.K || e.KeyModifiers!=KeyModifiers.Control) return;
            e.Handled=true;
            await Guard(()=>ShowCommands());
        },Avalonia.Interactivity.RoutingStrategies.Tunnel);
        var footerPanel=new Border{Child=footer,Background=glass};
        DockPanel.SetDock(footerPanel, Dock.Bottom); frame.Children.Add(footerPanel);
        frame.Children.Add(page);
        var layers=new Grid{ClipToBounds=true};
        layers.Children.Add(wallpaper);
        layers.Children.Add(shade);
        layers.Children.Add(frame);
        Content=layers;
        Closed+=(_,_)=>ReleaseBackground();
        timer.Tick += (_, _) => { timer.Stop(); TrySave(); };
        Closing += (_, e) => { if (!TrySave()) e.Cancel = true; };
        KeyDown += (_, e) => {
            if(e.Key==Key.Escape&&sectionName=="Manuscrito"&&current is {FocusWriting:true} focused){
                focused.FocusWriting=false;Changed();Editor();e.Handled=true;return;
            }
            if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control)) { TrySave(); e.Handled = true; } };
        Opened += async (_, _) =>
        {
            if(!isAutomatedVerification && !Environment.GetCommandLineArgs().Contains("--verify-ui") && ReadPref("copias","Diarias")=="Diarias")
                await Guard(()=>Task.Run(shelf.DailyBackup));
            if (!updater.IsInstalled) return;
            try { update = await updater.CheckForUpdatesAsync(); updateButton.IsVisible = update != null; } catch (HttpRequestException) { } catch (Exception ex) { status.Text = "Actualización: " + ex.Message; }
        };
        updateButton.Click += async (_, _) => await Guard(async () =>
        {
            if (update == null) return;
            updateButton.IsEnabled = false;
            try { await updater.DownloadUpdatesAsync(update); if (TrySave()) updater.ApplyUpdatesAndRestart(update.TargetFullRelease); }
            finally { updateButton.IsEnabled = true; }
        });
        ApplyTheme(); Library();
        Opened+=async (_,_)=>await Guard(()=>LoadBackground(initial:true));
    }
    static StackPanel Column(double spacing = 12) => new() { Spacing = spacing };
    static StackPanel Row() => new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 6) };
    static TextBlock Label(string text, double size = 14) => new() { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
    static Button Action(string text, Action action)
    {
        var b = new Button { Content = text, CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 7) };
        b.Click += (_, _) => action();
        return b;
    }
    internal void ReportUnexpectedError(Exception ex)
    {
        TrySave();
        status.Text = "Se evitó un error inesperado: " + ex.Message;
        try { File.AppendAllText(Path.Combine(shelf.Root, "diagnostico.log"), $"[{DateTime.Now:O}] {ex}\n"); } catch (IOException) { }
    }
    static Border Card(Control child) => new() { Background = PanelColor, BorderBrush=Edge,BorderThickness=new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(18), Child = child };
    async Task Guard(Func<Task> action) { try { await action(); } catch (Exception ex) { status.Text = ex.Message; } }
    void Run(Action action)
    {
        if (isAutomatedVerification) { action(); return; }
        try { action(); }
        catch (Exception ex)
        {
            status.Text = ex.Message;
            if (ex is not (IOException or InvalidDataException))
            {
                try { File.AppendAllText(Path.Combine(shelf.Root, "diagnostico.log"), $"[{DateTime.Now:O}] {ex}\n"); } catch (IOException) { }
            }
        }
    }
    void Changed() { session.MarkChanged(); status.Text = "Cambios pendientes"; timer.Stop(); timer.Start(); }
    bool TrySave()
    {
        if (!session.HasChanges) return true;
        try { session.Save(); status.Text = "Guardado"; return true; }
        catch (Exception ex) { status.Text = ex.Message; return false; }
    }
    void Open(Work work, long rev) { session.Open(work, rev); var last=work.LastChapterId;try{if(File.Exists(SectionPath(work)))last=File.ReadAllText(SectionPath(work));}catch(IOException){} chapter=work.Chapters.FirstOrDefault(c=>c.Id==last)??WorldModel.Ordered(work).FirstOrDefault(); status.Text = "Guardado"; Editor(); }
    TextBox Field(StackPanel host, string caption, string value, Action<string> assign, bool multi = false)
    {
        host.Children.Add(Label(caption));
        var box = new TextBox { Text = value, AcceptsReturn = multi, TextWrapping = TextWrapping.Wrap, MinHeight = multi ? 130 : 32 };
        box.TextChanged += (_, _) => { if ((box.Text ?? "") == value) return; value = box.Text ?? ""; assign(value); Changed(); };
        host.Children.Add(box); return box;
    }
    static readonly string[] ImageLayouts = ["Centrada", "Lámina ilustrada", "Página completa", "Ajustar a la izquierda", "Ajustar a la derecha", Illustrations.Gallery];
    string Config(string name) => Path.Combine(shelf.Root, name + ".txt");
    string? Engine()
    {
        var preference = Config("xelatex");
        var configured = File.Exists(preference) ? File.ReadAllText(preference).Trim() : null;
        return File.Exists(configured) ? configured : PortableTex.Find() ?? Environment.GetEnvironmentVariable("NIMBO_XELATEX");
    }
    void Preferences()=>PreferencesAt(0);
    void PreferencesAt(int index)
    {
        Navigate("Preferencias");var body = Column(); body.Children.Add(Display("Preferencias", 36));
        var sections=new TabControl();var design=Column();var identity=Column();var publishing=Column();
        var theme = new ComboBox { ItemsSource = new[] { "Oscuro", "Claro" }, SelectedIndex = ActualThemeVariant == Avalonia.Styling.ThemeVariant.Light ? 1 : 0 };
        theme.SelectionChanged += (_, _) => Run(() => { File.WriteAllText(Config("tema"), theme.SelectedIndex == 1 ? "Claro" : "Oscuro"); ApplyTheme();Preferences(); }); design.Children.Add(Label("Apariencia")); design.Children.Add(theme);
        design.Children.Add(Label("Nimbo 1.1.0   ·   Cristal",13));
        WritingPreferences(design);body.MaxWidth=900;body.Margin=new Thickness(24);
        identity.Children.Add(Label("Nombre para las obras nuevas")); var author = new TextBox { Text = File.Exists(Config("autor")) ? File.ReadAllText(Config("autor")) : "", Watermark = "Nombre o seudónimo" }; identity.Children.Add(author); identity.Children.Add(Action("Guardar nombre", () => Run(() => File.WriteAllText(Config("autor"), author.Text ?? ""))));
        var walls=Column();
        BackgroundSettings(walls);
        Choice(publishing,"Copias de recuperación al iniciar",["Diarias","Desactivadas"],ReadPref("copias","Diarias"),v=>Run(()=>File.WriteAllText(Config("copias"),v)));
        publishing.Children.Add(Label("Motor de publicación")); var selectedEngine = Engine();
        var portableEngine = PortableTex.Find();
        publishing.Children.Add(Label(selectedEngine != null && selectedEngine == portableEngine ? "XeLaTeX integrado · funciona sin conexión" : selectedEngine ?? "XeLaTeX del sistema"));
        if(portableEngine != null && selectedEngine != portableEngine)
            publishing.Children.Add(Action("Usar LaTeX integrado", () => Run(() => { File.Delete(Config("xelatex")); Preferences(); })));
        publishing.Children.Add(Action("Seleccionar XeLaTeX…", async () => await Guard(async () =>
        {
            var path = (await StorageProvider.OpenFilePickerAsync(new() { Title = "Seleccionar xelatex o xelatex.exe" })).FirstOrDefault()?.TryGetLocalPath();
            if (path != null) { if (!Path.GetFileNameWithoutExtension(path).Equals("xelatex", StringComparison.OrdinalIgnoreCase)) throw new IOException("Selecciona el ejecutable xelatex."); File.WriteAllText(Config("xelatex"), path); Preferences(); }
        }))); sections.ItemsSource=new[]{new TabItem{Header="Apariencia y escritura",Content=Card(design)},new TabItem{Header="Fondos",Content=Card(walls)},new TabItem{Header="Autor",Content=Card(identity)},new TabItem{Header="Publicación",Content=Card(publishing)}};sections.SelectedIndex=index;body.Children.Add(sections);page.Content = new ScrollViewer{Content=SheetOf(body,940)};
    }
    EditionPalette palette=EditionPalette.For("Océano");
    void ApplyTheme()
    {
        var light = File.Exists(Config("tema")) && File.ReadAllText(Config("tema")) == "Claro";
        var tone=ReadPref("paleta","Obsidiana");
        RequestedThemeVariant = light ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
        palette=EditionPalette.For(tone);
        Background=light?EditionPalette.Mix("#FFFFFF",palette.Paper,.27):EditionPalette.Mix(palette.Ink,"#080B10",.62);
        PanelColor=light?EditionPalette.Mix("#FFFFFF",palette.Binding,.12):EditionPalette.Mix(palette.Binding,"#10151C",.77);
        Sheet=light?EditionPalette.Mix("#FFFFFF",palette.Foil,.09):EditionPalette.Mix(palette.Ink,"#29292C",.64);
        Edge=EditionPalette.Mix(palette.Detail,light?"#FFFFFF":"#45464A",.62);
        Accent=light?EditionPalette.Mix(palette.Binding,"#151515",.4):EditionPalette.Mix(palette.Foil,palette.Paper,.25);
        if(Color.TryParse(ReadPref("acento",""),out var personal))Accent=new SolidColorBrush(personal);
        UpdateGlass();
        var tint=(Accent as ISolidColorBrush)!.Color;
        Resources["SystemAccentColor"]=tint;
        foreach(var key in new[]{"SystemAccentColorLight1","SystemAccentColorLight2","SystemAccentColorLight3","SystemAccentColorDark1","SystemAccentColorDark2","SystemAccentColorDark3"})Resources[key]=tint;
    }
    async Task Export(bool pdf, bool glossary = false,string? nodeId=null,IReadOnlySet<string>? selection=null) => await Guard(async () =>
    {
        if (!TrySave()) return;
        var snapshot = session.Snapshot();
        var title=nodeId==null?(selection!=null?"Selección - ":glossary?"Glosario - ":"")+snapshot.Title:snapshot.Glossary.Single(n=>n.Id==nodeId).Name;
        var ext = pdf ? "pdf" : "zip"; var file = await StorageProvider.SaveFilePickerAsync(new() { Title = pdf ? "Exportar PDF" : "Proyecto LaTeX", DefaultExtension = ext, SuggestedFileName = string.Join("_",title.Split(Path.GetInvalidFileNameChars())) + "." + ext });
        if (file?.TryGetLocalPath() is not string path) return;
        status.Text = "Componiendo…"; await Task.Run(() => Publisher.Export(snapshot, shelf.Media, path, pdf, glossary, Engine(),nodeId,selection)); status.Text = "Exportado · " + Path.GetFileName(path);
    });
}













