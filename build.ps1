[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $Runtime
)

$ErrorActionPreference = 'Stop'
$assets = (Resolve-Path -LiteralPath $Runtime).Path
$out = Join-Path $PSScriptRoot 'build'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$source = Join-Path $PSScriptRoot 'src\DDClip.cs'
$files = @(
    'DDClip.ico', 'logo.png', 'ffmpeg.exe', 'NAudio.dll', 'lichess-beep.wav',
    'erin-mono.ttf', 'Kurale-Regular.ttf', 'Erin-Mono-Copyright.txt',
    'Kurale-License.txt', 'NAudio-License.txt', 'LICENSE'
)
foreach ($face in 'Cousine','IBMPlexMono','MontserratAlternates','Play','RussoOne','Underdog') {
    $files += "Fonts\$face.ttf"
    $files += "Fonts\$face-License.txt"
}

foreach ($file in $files) {
    $item = Join-Path $assets $file
    if (-not (Test-Path -LiteralPath $item -PathType Leaf)) { throw "Missing runtime file: $item" }
}
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw "Missing compiler: $compiler" }
if ($assets -eq $out) { throw 'Use an unpacked DDClip distribution as the runtime folder.' }
New-Item -ItemType Directory -Force -Path (Join-Path $out 'Fonts') | Out-Null
foreach ($file in $files) {
    Copy-Item -LiteralPath (Join-Path $assets $file) -Destination (Join-Path $out $file) -Force
}

$exe = Join-Path $out 'DDClip.exe'
$options = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64',
    "/out:$exe", "/win32icon:$out\DDClip.ico", "/r:$out\NAudio.dll",
    '/r:Microsoft.VisualBasic.dll', '/r:System.Xaml.dll',
    "/r:$framework\WPF\PresentationFramework.dll",
    "/r:$framework\WPF\PresentationCore.dll",
    "/r:$framework\WPF\WindowsBase.dll"
)
& $compiler @options $source
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed ($LASTEXITCODE)" }
Write-Output $exe
