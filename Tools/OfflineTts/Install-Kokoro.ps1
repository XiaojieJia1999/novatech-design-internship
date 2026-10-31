param([switch]$DownloadOnly)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$download = Join-Path $root 'Temp/KokoroInstall'
$modelDestination = Join-Path $root 'Assets/StreamingAssets/TTS/Kokoro'
$workerDestination = Join-Path $download 'WorkerPublish'
$bundleDestination = Join-Path $root 'Assets/StreamingAssets/TTS/Windows'
$bindings = Join-Path $PSScriptRoot 'Worker/Upstream'
$version = 'v1.13.8'
New-Item -ItemType Directory -Force -Path $download, $modelDestination, $workerDestination, $bundleDestination, $bindings | Out-Null

function Fetch-ReleaseAsset($tag, $name) {
    $release = Invoke-RestMethod "https://api.github.com/repos/k2-fsa/sherpa-onnx/releases/tags/$tag"
    $asset = $release.assets | Where-Object name -EQ $name | Select-Object -First 1
    if (!$asset) { throw "Release asset not found: $name" }
    $path = Join-Path $download $name
    if (!(Test-Path -LiteralPath $path) -or (Get-Item -LiteralPath $path).Length -ne $asset.size) {
        Invoke-WebRequest $asset.browser_download_url -OutFile $path
    }
    if ($asset.digest -and $asset.digest.StartsWith('sha256:')) {
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $asset.digest.Substring(7)) {
            throw "SHA256 verification failed: $name"
        }
    }
    Write-Host "$name SHA256 $((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)"
    return $path
}

$modelArchive = Fetch-ReleaseAsset 'tts-models' 'kokoro-int8-multi-lang-v1_0.tar.bz2'
$modelSource = Join-Path $download 'kokoro-int8-multi-lang-v1_0'
if (!(Test-Path -LiteralPath (Join-Path $modelSource 'model.int8.onnx'))) {
    & tar -xf $modelArchive -C $download
    if ($LASTEXITCODE -ne 0) { throw 'Model extraction failed.' }
}
foreach ($name in @('model.int8.onnx', 'voices.bin', 'tokens.txt', 'lexicon-us-en.txt', 'lexicon-gb-en.txt', 'LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $modelSource $name) -Destination $modelDestination -Force
}
Copy-Item -LiteralPath (Join-Path $modelSource 'espeak-ng-data') -Destination $modelDestination -Recurse -Force

$libraryArchive = Fetch-ReleaseAsset $version "sherpa-onnx-$version-win-x64-shared-MT-Release-lib.tar.bz2"
$librarySource = Join-Path $download 'native'
New-Item -ItemType Directory -Force -Path $librarySource | Out-Null
& tar -xf $libraryArchive -C $librarySource
if ($LASTEXITCODE -ne 0) { throw 'Runtime extraction failed.' }
Get-ChildItem -LiteralPath $librarySource -Recurse -Filter '*.dll' | Copy-Item -Destination $workerDestination -Force

$tree = Invoke-RestMethod "https://api.github.com/repos/k2-fsa/sherpa-onnx/git/trees/${version}?recursive=1"
foreach ($entry in $tree.tree | Where-Object { $_.path -match '^scripts/dotnet/(OfflineTts[^/]*|Dll)\.cs$' }) {
    Invoke-WebRequest "https://raw.githubusercontent.com/k2-fsa/sherpa-onnx/$version/$($entry.path)" -OutFile (Join-Path $bindings ([IO.Path]::GetFileName($entry.path)))
}
Invoke-WebRequest "https://raw.githubusercontent.com/k2-fsa/sherpa-onnx/$version/LICENSE" -OutFile (Join-Path $bindings 'LICENSE')
Invoke-WebRequest 'https://raw.githubusercontent.com/espeak-ng/espeak-ng/master/COPYING' -OutFile (Join-Path $workerDestination 'GPL-3.0.txt')
Invoke-WebRequest "https://raw.githubusercontent.com/k2-fsa/sherpa-onnx/$version/LICENSE" -OutFile (Join-Path $workerDestination 'sherpa-onnx-LICENSE.txt')

if (!$DownloadOnly) {
    & (Join-Path $PSScriptRoot 'Publish-Kokoro.ps1')
}
Write-Host "Kokoro model installed: $modelDestination"
Write-Host "Windows runtime installed: $workerDestination"
