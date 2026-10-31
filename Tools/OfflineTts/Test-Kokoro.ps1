$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$runtime = Join-Path $root 'Temp/KokoroInstall/WorkerPublish'
$model = Join-Path $root 'Assets/StreamingAssets/TTS/Kokoro'
$cache = Join-Path $root 'Temp/KokoroSmokeCache'
if (!('KokoroCacheKey' -as [type])) { Add-Type -Path (Join-Path $root 'Assets/Scripts/Audio/KokoroCacheKey.cs') }
$start = [Diagnostics.ProcessStartInfo]::new((Join-Path $runtime 'KokoroWorker.exe'))
$start.WorkingDirectory = $runtime
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.RedirectStandardInput = $true
$start.StandardInputEncoding = [Text.UTF8Encoding]::new($false)
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$start.ArgumentList.Add($model)
$start.ArgumentList.Add($cache)
$start.ArgumentList.Add([string]$PID)
$process = [Diagnostics.Process]::new()
$process.StartInfo = $start
function Read-Reply {
    $read = $process.StandardOutput.ReadLineAsync()
    if (!$read.Wait(90000)) { throw 'Offline worker timed out.' }
    if (!$read.Result) { throw 'Offline worker closed its output.' }
    return $read.Result | ConvertFrom-Json
}
try {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $process.Start() | Out-Null
    $errors = $process.StandardError.ReadToEndAsync()
    $ready = Read-Reply
    if (!$ready.ready) { throw "Kokoro startup failed: $($ready.error)" }
    Write-Host "Ready in $($watch.ElapsedMilliseconds) ms; $($ready.speakers) voices; $($ready.sampleRate) Hz"
    foreach ($id in @('first', 'cached', 'male', 'unicode', 'unicode-raw')) {
        $voice = if ($id -eq 'male') { 16 } else { 3 }
        $request = @{ id=$id; text='Hello Alex. Your score is eighty five percent. Welcome to the engineering training room.'; speakerId=$voice; speed=1.0 }
        if ($id.StartsWith('unicode')) { $request.text = "Don$([char]0x2019)t change the player$([char]0x2019)s voice." }
        $json = $request | ConvertTo-Json -Compress
        if ($id -eq 'unicode-raw') {
            $payload = [Text.Encoding]::UTF8.GetBytes($json + "`n")
            $process.StandardInput.BaseStream.Write($payload, 0, $payload.Length)
            $process.StandardInput.BaseStream.Flush()
        } else { $process.StandardInput.WriteLine($json); $process.StandardInput.Flush() }
        $response = Read-Reply
        if (!$response.ok -or $response.id -ne $id) { throw "Invalid response: $($response.error)" }
        $key = [KokoroCacheKey]::Compute($request.text, [int]$voice, [float]$request.speed)
        if ($response.file -ne (Join-Path $cache ($key + '.wav'))) { throw 'UTF-8 text or cache-key mismatch.' }
        $bytes = [IO.File]::ReadAllBytes($response.file)
        if ([Text.Encoding]::ASCII.GetString($bytes,0,4) -ne 'RIFF' -or $bytes.Length -le 44) { throw 'Invalid WAV response.' }
        if ($id -in @('cached', 'unicode-raw') -and !$response.cached) { throw 'Repeated speech did not hit the persistent cache.' }
        Write-Host "$id : $($response.elapsedMs) ms; cached=$($response.cached); bytes=$($bytes.Length); $($response.file)"
    }
    $process.StandardInput.Close()
    if (!$process.WaitForExit(10000)) { throw 'Worker did not exit after input closed.' }
    if ($process.ExitCode -ne 0) { throw "Worker exited with $($process.ExitCode): $($errors.Result)" }
    Write-Host 'Offline synthesis, distinct voices, WAV output, UTF-8 stream/byte input, cache keys, and shutdown checks passed.'
}
finally {
    if (!$process.HasExited) { $process.Kill() }
    $process.Dispose()
}
