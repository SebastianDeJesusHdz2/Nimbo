namespace Nimbo.Core;

public static class CoverLayout
{
    public static readonly string[] BackStyles = [..EditorialTemplate.NovelCoverStyles, "Solo imagen"];

    // Los nombres largos pertenecen a las primeras bibliotecas de Nimbo.
    public static string Resolve(string? style, bool back) => style switch
    {
        "Centrada" or "Cartela central difuminada" => "Centrada",
        "Cabecera" or "Franja superior de autor" => "Cabecera",
        "Marco áureo" or "Marco áureo con velo" => "Marco áureo",
        "Banda completa" or "Banda diagonal moderna" or "Banda completa translúcida" => "Banda completa",
        "Tejuelo clásico" or "Tejuelo clásico translúcido" => "Tejuelo clásico",
        "Al pie" => "Al pie",
        "Solo imagen" when back => "Solo imagen",
        _ => back ? "Cabecera" : "Al pie"
    };

    public static string For(Work work, bool back) => Resolve(back ? work.BackCoverStyle : work.CoverStyle,back);
    public static double Anchor(string mode) => mode switch { "Cabecera" => 0, "Centrada" => .5, _ => 1 };
}
