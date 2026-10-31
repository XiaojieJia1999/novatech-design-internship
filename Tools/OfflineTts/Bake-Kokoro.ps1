param([int]$MaxLines = 0, [string]$ProjectPath = '', [string]$StopFile = '', [string]$ManifestPath = '', [switch]$SelectedOnly)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if (!$ManifestPath) { $ManifestPath = Join-Path $PSScriptRoot 'PrebakeManifest.json' }
if (!(Test-Path -LiteralPath $manifestPath)) { throw "Bake manifest was not found: $manifestPath. Use Tools > Audio > Export All Fixed Dialogue Candidates for the full catalog, or Export Selected Bundle Manifest for the selected list." }
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($SelectedOnly -and ($MaxLines -gt 0 -or $ProjectPath)) { throw 'SelectedOnly requires the complete selected manifest, without a line or project filter.' }
if (@($manifest.entries).Count -eq 0) { throw 'The bake manifest is empty.' }
foreach ($entry in $manifest.entries) {
    if ($entry.key -notmatch '^[0-9a-f]{64}$') { throw 'Invalid manifest cache key.' }
}
$entries = @($manifest.entries | Where-Object { !$ProjectPath -or $_.project -eq $ProjectPath })
if ($MaxLines -gt 0) { $entries = @($entries | Select-Object -First $MaxLines) }
$destination = Join-Path $root 'Assets/StreamingAssets/TTS/Prebaked'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
$model = Join-Path $root 'Assets/StreamingAssets/TTS/Kokoro'
$exe = Join-Path $root 'Temp/KokoroInstall/WorkerPublish/KokoroWorker.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Run Publish-Kokoro.ps1 before baking.' }
$start = [Diagnostics.ProcessStartInfo]::new($exe)
$start.Arguments = '"' + $model + '" "' + $destination + '" ' + $PID + ' --bake'
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$start.StandardInputEncoding = [Text.UTF8Encoding]::new($false)
$start.StandardOutputEncoding = [Text.Encoding]::UTF8
$process = [Diagnostics.Process]::new()
$process.StartInfo = $start

function Read-WorkerResponse {
    $read = $process.StandardOutput.ReadLineAsync()
    if (!$read.Wait(120000)) { throw 'Offline bake timed out.' }
    if (!$read.Result) { throw 'Offline bake worker exited unexpectedly.' }
    return $read.Result | ConvertFrom-Json
}

$completed = 0
$started = $false
$watch = [Diagnostics.Stopwatch]::StartNew()
# Share the first-byte lock with the Unity bake menus before changing the bundle.
$lockDirectory = Join-Path $root 'Library/KokoroFullBake'
[IO.Directory]::CreateDirectory($lockDirectory) | Out-Null
$bundleLock = [IO.File]::Open((Join-Path $lockDirectory 'bake.lock'), [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::ReadWrite)
try { $bundleLock.Lock(0, 1) } catch { $bundleLock.Dispose(); throw "Could not lock the audio bundle. Check for another running bake: $_" }
try {
    $started = $process.Start()
    if (!$started) { throw 'Could not start the offline bake worker.' }
    $stderr = $process.StandardError.ReadToEndAsync()
    $ready = Read-WorkerResponse
    if (!$ready.ready) { throw $ready.error }
    foreach ($entry in $entries) {
        if ($StopFile -and (Test-Path -LiteralPath $StopFile)) { Write-Host 'Bake stopped; completed audio is retained.'; break }
        $request = @{ id=$entry.key; text=$entry.text; speakerId=$entry.speakerId; speed=$entry.speed } | ConvertTo-Json -Compress
        $process.StandardInput.WriteLine($request)
        $process.StandardInput.Flush()
        $result = Read-WorkerResponse
        if (!$result.ok -or $result.id -ne $entry.key) { throw "Bake failed: $($entry.lineId) $($result.error)" }
        $expected = Join-Path $destination ($entry.key + '.wav')
        if ($result.file -ne $expected) { throw "Worker cache key mismatch for $($entry.lineId): expected $expected, received $($result.file). Check UTF-8 input and the runtime version." }
        $completed++
        if ($completed % 10 -eq 0 -or $completed -eq $entries.Count) {
            Write-Host "Baked $completed/$($entries.Count), elapsed $([int]$watch.Elapsed.TotalSeconds)s, last generation $($result.elapsedMs)ms."
        }
    }
    if ($SelectedOnly -and $completed -eq $entries.Count) {
        $bundleRoot = [IO.Path]::GetFullPath($destination).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        $workspaceRoot = $root.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        $archive = [IO.Path]::GetFullPath((Join-Path $root ('Temp/KokoroInstall/PrebakeArchive/' + [guid]::NewGuid().ToString('N'))))
        $archiveRoot = $archive.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        if (!$bundleRoot.StartsWith($workspaceRoot, [StringComparison]::OrdinalIgnoreCase) -or
            !$archiveRoot.StartsWith($workspaceRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Archive paths must stay inside the Unity project.' }
        $selected = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($entry in $entries) { [void]$selected.Add($entry.key) }
        $extra = @(Get-ChildItem -LiteralPath $destination -File -Filter '*.wav' |
            Where-Object { $_.BaseName -match '^[0-9a-f]{64}$' -and !$selected.Contains($_.BaseName) })
        if ($extra.Count -gt 0) {
            New-Item -ItemType Directory -Path $archive | Out-Null
            foreach ($file in $extra) {
                foreach ($source in @($file.FullName, ($file.FullName + '.meta'))) {
                    if (!(Test-Path -LiteralPath $source)) { continue }
                    $resolvedSource = [IO.Path]::GetFullPath($source)
                    $target = [IO.Path]::GetFullPath((Join-Path $archive ([IO.Path]::GetFileName($source))))
                    if (!$resolvedSource.StartsWith($bundleRoot, [StringComparison]::OrdinalIgnoreCase) -or
                        !$target.StartsWith($archiveRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected archive file path.' }
                    Move-Item -LiteralPath $resolvedSource -Destination $target
                }
            }
            Write-Host "Archived $($extra.Count) unselected recordings outside StreamingAssets: $archive"
        }
    }
} finally {
    try {
        if ($started -and !$process.HasExited) {
            $process.StandardInput.Close()
            if (!$process.WaitForExit(5000)) { $process.Kill(); $process.WaitForExit() }
        }
        $process.Dispose()
        $catalogPath = Join-Path $PSScriptRoot 'PrebakeManifest.json'
        $catalog = if (Test-Path -LiteralPath $catalogPath) { Get-Content -LiteralPath $catalogPath -Raw | ConvertFrom-Json } else { $manifest }
        $allEntries = @(@($catalog.entries) + @($manifest.entries) | Group-Object key | ForEach-Object { $_.Group[0] })
        $available = @($allEntries | Where-Object { Test-Path -LiteralPath (Join-Path $destination ($_.key + '.wav')) })
        @{ modelVersion=$manifest.modelVersion; totalCandidates=$allEntries.Count; entries=$available } |
            ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $destination 'manifest.json') -Encoding utf8
        Write-Host "Bundled coverage: $($available.Count)/$($allEntries.Count) voice/text pairs."
    } finally {
        $bundleLock.Dispose()
    }
}
