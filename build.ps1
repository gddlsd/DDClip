param([Parameter(Mandatory)][string]$Runtime, [switch]$Test)
$ErrorActionPreference = 'Stop'
$Runtime = (Resolve-Path -LiteralPath $Runtime).Path
$out = Join-Path $PSScriptRoot 'build/DDClip'
$target = Join-Path $PSScriptRoot 'build/target'
$assets = 'Fonts','Erin-Mono-Copyright.txt','erin-mono.ttf','ffmpeg.exe','Kurale-License.txt','Kurale-Regular.ttf','LICENSE','lichess-beep.wav','logo.png'
foreach ($asset in $assets) {
    if (!(Test-Path -LiteralPath (Join-Path $Runtime $asset))) { throw "Missing $asset" }
}
Push-Location $PSScriptRoot
try {
    if ($Test) {
        cargo test --release --locked --target-dir $target
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
    cargo build --release --locked --target-dir $target
    if ($LASTEXITCODE) { throw 'Build failed' }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    foreach ($asset in $assets) {
        Copy-Item -LiteralPath (Join-Path $Runtime $asset) -Destination $out -Recurse -Force
    }
    Copy-Item DDClip.ico $out -Force
    Copy-Item "$target/release/ddclip.exe" "$out/DDClip.exe" -Force
    Write-Output "$out/DDClip.exe"
} finally { Pop-Location }
