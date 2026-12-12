namespace Nimbo.Core;

public sealed record MagazineLayout(string Name, int Columns, bool Headline, bool LeadImage)
{
    public static readonly MagazineLayout[] All =
    [
        new("Editorial", 1, false, false),
        new("Reportaje", 2, true, false),
        new("Fotoensayo", 1, true, true),
        new("Noticias breves", 3, false, false),
        new("Apertura ilustrada", 2, true, true),
        new("Entrevista", 2, false, true)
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

    public void Apply(Chapter section)
    {
        section.TextColumns = Columns;
        section.DisplayHeadline = Headline;
        section.FullWidthLeadImage = LeadImage;
        section.StartOnNewPage = true;
    }
}
