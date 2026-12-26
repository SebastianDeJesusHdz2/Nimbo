param(
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$Staging
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repository = 'https://mirror.math.princeton.edu/pub/CTAN/systems/texlive/tlnet'
$destinationPath = [IO.Path]::GetFullPath($Destination)
$stagingPath = (New-Item -ItemType Directory -Force $Staging).FullName
$platform = if ($IsWindows) { 'windows' } else { 'x86_64-linux' }
$extension = if ($IsWindows) { '.exe' } else { '' }
$archiveName = if ($IsWindows) { 'install-tl.zip' } else { 'install-tl-unx.tar.gz' }
$archive = Join-Path $stagingPath $archiveName
curl --fail --silent --show-error --location --retry 4 "$repository/$archiveName" --output $archive
$checksum = ((Invoke-RestMethod "$repository/$archiveName.sha512") -split '\s+')[0]
if ((Get-FileHash -Algorithm SHA512 $archive).Hash -ne $checksum) {
    throw 'Falló la verificación SHA-512 de TeX Live.'
}
tar -xf $archive -C $stagingPath
$installer = Get-ChildItem $stagingPath -Filter install-tl -Recurse -File | Select-Object -First 1
if (!$installer) { throw 'Falta install-tl.' }

$profile = Join-Path $stagingPath 'nimbo.profile'
$texPath = $destinationPath.Replace('\','/')
@"
selected_scheme scheme-basic
TEXDIR $texPath
TEXMFCONFIG $texPath/texmf-config
TEXMFHOME $texPath/texmf-home
TEXMFLOCAL $texPath/texmf-local
TEXMFSYSCONFIG $texPath/texmf-config
TEXMFSYSVAR $texPath/texmf-var
TEXMFVAR $texPath/texmf-var
binary_$platform 1
instopt_portable 1
instopt_adjustpath 0
instopt_adjustrepo 0
instopt_letter 0
tlpdbopt_autobackup 0
tlpdbopt_install_docfiles 0
tlpdbopt_install_srcfiles 0
tlpdbopt_w32_multi_user 0
"@ | Set-Content -LiteralPath $profile -Encoding ascii
if ($IsWindows) {
    & (Join-Path $installer.DirectoryName 'install-tl-windows.bat') -no-gui -portable -profile $profile -repository $repository
    $manager = Join-Path $destinationPath "bin/$platform/tlmgr.bat"
} else {
    perl $installer.FullName -no-gui -portable -profile $profile -repository $repository
    $manager = Join-Path $destinationPath "bin/$platform/tlmgr"
}
$packages = @(
    'xetex', 'fontspec', 'luahbtex', 'luaotfload', 'lualatex-math',
    'collection-latexrecommended',
    'babel-spanish', 'babel-english', 'hyphen-spanish', 'csquotes', 'biblatex', 'biber', 'natbib',
    'beamer', 'beamertheme-metropolis', 'pgf', 'pgfplots', 'tcolorbox', 'standalone',
    'geometry', 'enumitem', 'titlesec', 'fancyhdr', 'tempora', 'newtx', 'tex-gyre', 'lm',
    'caption', 'wrapfig', 'float', 'subfig', 'pdfpages', 'adjustbox', 'lettrine',
    'booktabs', 'multirow', 'tabularray', 'xltabular', 'colortbl',
    'microtype', 'siunitx', 'mathtools', 'unicode-math', 'hyperref',
    'listings', 'algorithm2e', 'algorithmicx', 'circuitikz', 'mhchem', 'chemfig', 'physics',
    'stmaryrd', 'cancel', 'nicematrix', 'makeindex', 'imakeidx', 'glossaries',
    'forest', 'cleveref', 'endnotes', 'marginnote', 'paracol', 'sidenotes', 'pdflscape'
)
& $manager -repository $repository install @packages
# Al ejecutar directamente la AppImage su sistema de archivos es de solo lectura.
# LuaTeX necesita una caché escribible antes de cargar las fuentes de la primera obra.
if ($IsLinux) {
    $config = Join-Path $destinationPath 'texmf.cnf'
    $lines = Get-Content -LiteralPath $config
    if (!($lines -match '^TEXMFVAR\s*=')) { throw 'Falta TEXMFVAR en el perfil de TeX Live.' }
    $lines | ForEach-Object {
        if ($_ -match '^TEXMFVAR\s*=') { 'TEXMFVAR = $HOME/.cache/NimboStudio/texlive' }
        else { $_ }
    } | Set-Content -LiteralPath $config -Encoding utf8NoBOM
}
$bin = Join-Path $destinationPath "bin/$platform"
foreach ($engine in 'xelatex', 'pdflatex', 'lualatex') {
    & (Join-Path $bin "$engine$extension") --version | Select-Object -First 1
}
$version = & $manager --version
@(
    'TeX Live, distribución portable incluida en Nimbo.'
    "Repositorio de los paquetes: $repository"
    'Código fuente y distribución oficial: https://tug.org/texlive/acquire.html'
    'El inventario exacto y las licencias de los paquetes están en tlpkg/texlive.tlpdb.'
    $version
) | Set-Content (Join-Path $destinationPath 'FUENTES-TEX.txt') -Encoding utf8
