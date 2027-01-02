using Avalonia.Media;
namespace Nimbo.Desktop;

// Original swatches from Adobe Color Explore. Ordered here by their job in Nimbo.
internal sealed record EditionPalette(string Source,string Ink,string Binding,string Wood,string Foil,string Paper,string Detail)
{
    public static EditionPalette For(string name)=>name switch{
        "Obsidiana"=>new("Cristal · Obsidiana","#201F30","#443D58","#624837","#C7B5FF","#F3EEFF","#9482BE"),
        "AMOLED"=>new("Cristal · AMOLED","#000000","#131315","#322B25","#A7E2CF","#EEFFF8","#536661"),
        "Medianoche"=>new("Horizonte · Medianoche","#191832","#343060","#514269","#BFB8FF","#E8E6FF","#827AD9"),
        "Sakura"=>new("Horizonte · Sakura","#392532","#90365B","#90654F","#F7B7CB","#FFF0EF","#DE7598"),
        "Pergamino"=>new("Horizonte · Pergamino","#392C21","#71492C","#9E7145","#EAC28D","#FFF2D8","#9B673D"),
        "Tinta"=>new("Horizonte · Tinta","#101419","#23343D","#46413A","#D7E9ED","#F6FAF9","#799499"),
        "Bosque"=>new("Dining room of a canteen or cafeteria","#593E2E","#555934","#8C5B3E","#BF9B7A","#F2E6D8","#555934"),
        "Vino"=>new("color theme_Sabrina_07","#8C5C32","#A60321","#D9A577","#D97B66","#F2E9D8","#A60321"),
        "Aurora"=>new("Adobe Color · Triad","#0C5C60","#B93B8D","#796A0F","#F9DB2A","#26A6AC","#26A6AC"),
        "Porcelana"=>new("Adobe Color · Accessibility FFEBE8","#1D3ECF","#B72818","#E6AF00","#D7F7E1","#FFEBE8","#E6AF00"),
        "Grafito"=>new("color theme_Screenshot 2026-05-04 at 10","#0D0D0D","#732F3B","#73030D","#8C8C8C","#F2F2F2","#732F3B"),
        _=>new("Home blue warm","#14293A","#00508F","#4F3815","#FFCD82","#ADDBFF","#8F5601")
    };
    public string[] Swatches=>new[]{Ink,Binding,Wood,Foil,Paper,Detail}.Distinct().ToArray();
    public static SolidColorBrush Mix(string a,string b,double share){
        var first=Color.Parse(a);var second=Color.Parse(b);
        byte Blend(byte x,byte y)=>(byte)Math.Round(x*(1-share)+y*share);
        return new(Color.FromRgb(Blend(first.R,second.R),Blend(first.G,second.G),Blend(first.B,second.B)));
    }
}
