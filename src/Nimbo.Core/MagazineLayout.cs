namespace Nimbo.Core;

public sealed record MagazineLayout(string Name, int Columns, bool Headline, bool LeadImage, bool Serif = false, bool Rule = false, int Gap = 18, int Height = 36)
{
    public static readonly MagazineLayout[] All =
    [
        new("Editorial", 1, false, false),
        new("Reportaje", 2, true, false),
        new("Fotoensayo", 1, true, true),
        new("Noticias breves", 3, false, false),
        new("Apertura ilustrada", 2, true, true),
        new("Entrevista", 2, false, true),
        new("Panorámica", 2, true, true, true, false, 24, 53),
        new("Gaceta", 4, true, false, true, true, 12),
        new("Crónica", 1, true, false, true),
        new("Escaparate", 3, true, true, false, true, 16, 28),
        new("Cartel", 1, true, true, false, false, 18, 60),
        new("Reseña", 2, false, false, false, true, 26)
    ];

    public static MagazineLayout ForSection(string title) => title switch
    {
        "Reportaje" or "Opinión" or "Análisis" or "Notas de campo" => All[1],
        "Fotoensayo" or "Galería" => All[2],
        "Noticias" or "Agenda" or "En breve" or "Cartelera" => All[3],
        "Apertura" or "En portada" or "Dossier" => All[4],
        "Entrevista" or "Conversación" => All[5],
        _ => All[0]
    };

    public static void CopyStyle(Chapter source, Chapter target)
    {
        target.TextColumns=source.ColumnCount;
        target.DisplayHeadline=source.DisplayHeadline;
        target.FullWidthLeadImage=source.FullWidthLeadImage;
        target.StartOnNewPage=source.StartOnNewPage;
        target.ColumnGap=source.Gap;
        target.SerifHeadline=source.SerifHeadline;
        target.ColumnRule=source.ColumnRule;
        target.LeadHeight=source.PhotoPercent;
    }

    public void Apply(Chapter section)
    {
        section.TextColumns = Columns;
        section.DisplayHeadline = Headline;
        section.FullWidthLeadImage = LeadImage;
        section.StartOnNewPage = true;
        section.ColumnGap = Gap;
        section.SerifHeadline = Serif;
        section.ColumnRule = Rule;
        section.LeadHeight = Height;
    }
}
