namespace Nimbo.Publishing;

public static class PortableTex
{
    public static string? Find()
    {
        var architecture = OperatingSystem.IsWindows() ? "windows" : "x86_64-linux";
        var executable = OperatingSystem.IsWindows() ? "xelatex.exe" : "xelatex";
        var bundled = Path.Combine(AppContext.BaseDirectory, "texlive", "bin", architecture, executable);
        return File.Exists(bundled) ? bundled : null;
    }
}
