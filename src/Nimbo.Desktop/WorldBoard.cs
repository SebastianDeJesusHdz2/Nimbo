using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Nimbo.Core;

namespace Nimbo.Desktop;

internal sealed class WorldBoard : Control
{
    readonly Universe world;
    readonly string media;
    readonly Action save, selectionChanged;
    readonly Action<WorldCard> edit;
    readonly Func<WorldCard,string> caption;
    readonly bool family;
    public readonly List<WorldCard> Selected=[];
    public string Filter="";
    public string Relation="";
    bool moving, dragging, changed;
    Point last;
    static readonly IBrush BackgroundInk=Brush.Parse("#121F2B"), GridInk=Brush.Parse("#314552"),
        Mint=Brush.Parse("#8EDBC4"), Sand=Brush.Parse("#F4C985"), Paper=Brush.Parse("#223748");
    static readonly Pen Edge=new(GridInk,1), Line=new(Mint,1.4), Highlight=new(Sand,2);
    const int W=208,H=106;

    public WorldBoard(Universe world,string media,Action save,Action selectionChanged,Action<WorldCard> edit,
        Func<WorldCard,string> caption,bool family)
    {
        this.world=world; this.media=media; this.save=save; this.selectionChanged=selectionChanged;
        this.edit=edit; this.caption=caption; this.family=family;
        ClipToBounds=true;
    }

    Point Position(WorldCard c)=>new(c.X*world.Zoom+world.X,c.Y*world.Zoom+world.Y);
    public Point Center=>new((Bounds.Width/2-world.X)/world.Zoom-W/2,(Bounds.Height/2-world.Y)/world.Zoom-H/2);
    bool Matches(WorldCard card)=>Filter=="" || (caption(card)+" "+card.Kind+" "+card.Group+" "+card.Text)
        .Contains(Filter,StringComparison.CurrentCultureIgnoreCase);
    public void Fit()
    {
        var visible=world.Cards.Where(Matches).ToList();
        if(visible.Count==0)return;
        double left=visible.Min(c=>c.X),right=visible.Max(c=>c.X)+W;
        double top=visible.Min(c=>c.Y),bottom=visible.Max(c=>c.Y)+H;
        world.Zoom=Math.Clamp(Math.Min((Bounds.Width-40)/(right-left),(Bounds.Height-40)/(bottom-top)),.1,1.5);
        world.X=(Bounds.Width-(left+right)*world.Zoom)/2;
        world.Y=(Bounds.Height-(top+bottom)*world.Zoom)/2;
        InvalidateVisual();save();
    }
    public void Reset()
    {
        world.Zoom=1; world.X=world.Y=0;
        InvalidateVisual(); save();
    }
    public void FocusCard(WorldCard c)
    {
        world.X=Bounds.Width/2-(c.X+W/2)*world.Zoom;
        world.Y=Bounds.Height/2-(c.Y+H/2)*world.Zoom;
        Selected.Clear(); Selected.Add(c); selectionChanged(); InvalidateVisual(); save();
    }
    public void Zoom(double factor,Point p)
    {
        var z=Math.Clamp(world.Zoom*factor,.1,2.5);
        world.X=p.X+(world.X-p.X)*z/world.Zoom;
        world.Y=p.Y+(world.Y-p.Y)*z/world.Zoom;
        world.Zoom=z; InvalidateVisual(); save();
    }
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        Zoom(Math.Pow(1.13,e.Delta.Y),e.GetPosition(this)); e.Handled=true;
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if(!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)return;
        last=e.GetPosition(this);
        var hit=world.Cards.LastOrDefault(c=>Matches(c) && new Rect(Position(c),new Size(W*world.Zoom,H*world.Zoom)).Contains(last));
        if(hit!=null && e.ClickCount==2){edit(hit);return;}
        if(hit==null)Selected.Clear();
        else if(e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if(!Selected.Remove(hit))Selected.Add(hit);
        }
        else if(!Selected.Contains(hit)){Selected.Clear();Selected.Add(hit);}
        if(hit!=null && hit.Group!="" && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            Selected.Clear();Selected.AddRange(world.Cards.Where(c=>c.Group==hit.Group));
        }
        moving=hit!=null;
        dragging=true; e.Pointer.Capture(this); selectionChanged(); InvalidateVisual();
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if(!dragging)return;
        var pos=e.GetPosition(this); var d=pos-last; last=pos;
        if(moving)
        {
            if(family)return;
            foreach(var c in Selected){c.X+=d.X/world.Zoom;c.Y+=d.Y/world.Zoom;}
        }
        else { world.X+=d.X; world.Y+=d.Y; }
        changed=true; InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if(dragging)e.Pointer.Capture(null);
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        dragging=false;
        if(changed){changed=false;save();}
    }

    static void Text(DrawingContext dc,string text,Point pos,double size,IBrush color,double width,double height)
    {
        if(string.IsNullOrEmpty(text))return;
        var line=new FormattedText(text.Length>180?text[..180]:text,CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,Typeface.Default,size,color)
            {MaxTextWidth=width,MaxTextHeight=height,Trimming=TextTrimming.CharacterEllipsis};
        dc.DrawText(line,pos);
    }
    public override void Render(DrawingContext dc)
    {
        var bounds=new Rect(Bounds.Size);
        dc.DrawRectangle(BackgroundInk,null,bounds);
        double z=world.Zoom, pitch=48*z;
        for(double x=world.X%pitch;x<Bounds.Width;x+=pitch)
            for(double y=world.Y%pitch;y<Bounds.Height;y+=pitch)
                dc.DrawEllipse(GridInk,null,new Point(x,y),1,1);
        var cards=world.Cards.Where(Matches).ToDictionary(c=>c.Id);
        foreach(var link in world.Edges)
        {
            if(Relation!="" && link.Kind!=Relation)continue;
            if(!cards.TryGetValue(link.From,out var from)||!cards.TryGetValue(link.To,out var to))continue;
            var a=Position(from)+new Vector(W*z/2,H*z/2);
            var b=Position(to)+new Vector(W*z/2,H*z/2);
            var delta=new Vector(b.X-a.X,b.Y-a.Y);
            if(delta.Length<1)continue;
            var dir=delta/delta.Length;
            var inset=Math.Min(W*z/2/Math.Abs(dir.X),H*z/2/Math.Abs(dir.Y));
            var end=b-dir*inset;
            dc.DrawLine(Line,a,b);
            if(link.Kind!="Pareja")
            {
                var side=new Vector(-dir.Y,dir.X)*5;
                dc.DrawLine(Line,end,end-dir*10+side);dc.DrawLine(Line,end,end-dir*10-side);
            }
            var mid=a+delta*.5;
            if(!bounds.Contains(mid))continue;
            dc.DrawRectangle(BackgroundInk,null,new Rect(mid.X-42,mid.Y-10,84,20),4,4);
            Text(dc,link.Kind,new Point(mid.X-37,mid.Y-7),11,Mint,76,16);
        }
        foreach(var card in cards.Values)
        {
            var p=Position(card);var box=new Rect(p,new Size(W*z,H*z));
            if(!bounds.Intersects(box))continue;
            var fill=card.Tone switch
            {
                "Oliva"=>Brush.Parse("#37442B"),"Vino"=>Brush.Parse("#502B3F"),"Violeta"=>Brush.Parse("#403453"),
                "Cobre"=>Brush.Parse("#573B2D"),"Grafito"=>Brush.Parse("#32343B"),_=>Paper
            };
            dc.DrawRectangle(fill,Selected.Contains(card)?Highlight:Edge,box,7,7);
            using var clip=dc.PushClip(box);
            using var transform=dc.PushTransform(Matrix.CreateScale(z,z)*Matrix.CreateTranslation(p.X,p.Y));
            Text(dc,card.Kind+(card.Group==""?"":"   /   "+card.Group),new Point(12,9),11,Mint,185,17);
            var width=184;
            if(card.Image!="" && Studio.GetCachedBitmap(Path.Combine(media,Path.GetFileName(card.Image)),240) is {} img)
            {
                var side=Math.Min(img.Size.Width,img.Size.Height);
                dc.DrawImage(img,new Rect((img.Size.Width-side)/2,(img.Size.Height-side)/2,side,side),new Rect(137,32,60,60));
                width=118;
            }
            Text(dc,caption(card),new Point(12,29),16,Brushes.White,width,43);
            Text(dc,card.Start!=""?card.Start:card.Text,new Point(12,76),12,Sand,width,20);
        }
    }
}
