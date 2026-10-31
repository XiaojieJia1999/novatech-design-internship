$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$publish = Join-Path $root 'Temp/KokoroInstall/WorkerPublish'
$destination = Join-Path $root 'Assets/StreamingAssets/TTS/Windows'
if (!(Test-Path -LiteralPath (Join-Path $publish 'sherpa-onnx-c-api.dll'))) {
    throw 'Install the native runtime with Install-Kokoro.ps1 first.'
}
& dotnet publish (Join-Path $PSScriptRoot 'Worker/KokoroWorker.csproj') -c Release -r win-x64 --self-contained true -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Offline worker publish failed.' }
Compress-Archive -Path (Join-Path $publish '*') -DestinationPath (Join-Path $destination 'KokoroRuntime.zip') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY.md') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $publish 'GPL-3.0.txt') -Destination $destination -Force

# Preserve project-relative paths so the shared cache key also builds from the source archive.
$sourceStream = [IO.File]::Open((Join-Path $destination 'KokoroWorkerSource.zip'), [IO.FileMode]::Create)
$sourceArchive = [IO.Compression.ZipArchive]::new($sourceStream, [IO.Compression.ZipArchiveMode]::Create)
try {
    $files = @(Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.ps1')
    $files += Get-Item -LiteralPath (Join-Path $PSScriptRoot 'Worker/Program.cs'), (Join-Path $PSScriptRoot 'Worker/KokoroWorker.csproj'), (Join-Path $root 'Assets/Scripts/Audio/KokoroCacheKey.cs')
    $files += Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Worker/Upstream') -File
    foreach ($file in $files) {
        $relative = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($sourceArchive, $file.FullName, $relative) | Out-Null
    }
} finally { $sourceArchive.Dispose() }
Write-Host 'Published bundled Windows runtime and rebuildable worker source.'
