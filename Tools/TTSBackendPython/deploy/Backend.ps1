[CmdletBinding()]
param(
    [ValidateSet('Deploy', 'Check', 'Restart', 'Status')][string]$Action = 'Check',
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]*$')][string]$Server = 'novatech-backend',
    [string]$SourceVersion = 'Local working copy',
    [string]$LibraryMigration = ''
)
$ErrorActionPreference = 'Stop'
$backendRoot = Split-Path -Parent $PSScriptRoot
$healthUrl = 'https://seriousgame.polandcentral.cloudapp.azure.com/health'
$sshOptions = @('-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes', '-o', 'ConnectTimeout=15', '-o', 'ServerAliveInterval=15', '-o', 'ServerAliveCountMax=3')

function Invoke-Remote([string]$RemoteCommand) {
    & ssh @sshOptions $Server $RemoteCommand
    if ($LASTEXITCODE -ne 0) { throw "Server operation failed (exit $LASTEXITCODE)." }
}

function Test-Backend {
    $response = Invoke-RestMethod -Uri $healthUrl -TimeoutSec 20
    if ($response.ok -ne $true) { throw 'The public health check failed.' }
    Write-Host 'Backend is healthy (HTTPS).' -ForegroundColor Green
}

try {
    switch ($Action) {
        'Check' { Test-Backend }
        'Status' { Invoke-Remote 'systemctl status novatech-tts --no-pager; test ! -f /opt/novatech-tts/deployment.json || cat /opt/novatech-tts/deployment.json' }
        'Restart' {
            Write-Host 'Restarting the Azure backend...'
            Invoke-Remote 'sudo -n systemctl restart novatech-tts'
            Start-Sleep -Seconds 2
            Test-Backend
        }
        'Deploy' {
            Write-Host 'Deploying the local backend source to Azure.'
            Write-Host 'Commit your changes in Unity Version Control before deploying.'
            $releaseToken = [Guid]::NewGuid().ToString('N')
            $buildRoot = Join-Path ([IO.Path]::GetTempPath()) "novatech-deploy-$releaseToken"
            $payloadRoot = Join-Path $buildRoot 'payload'
            New-Item -ItemType Directory -Path $payloadRoot -Force | Out-Null
            $remoteRoot = "/tmp/novatech-deploy-$releaseToken"
            $remoteCreated = $false
            try {
                $files = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'files.json') -Raw | ConvertFrom-Json
                $hashes = [ordered]@{}
                foreach ($relative in $files) {
                    if ($relative -notmatch '^[a-zA-Z0-9_./-]+$' -or $relative.Contains('..') -or $relative.StartsWith('/')) { throw 'Invalid deployment file path.' }
                    $source = Join-Path $backendRoot $relative
                    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Missing source file: $relative" }
                    $target = Join-Path $payloadRoot $relative
                    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
                    Copy-Item -LiteralPath $source -Destination $target
                    $hashes[$relative] = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
                }
                $record = [ordered]@{sourceVersion=$SourceVersion; versionControl='Unity Version Control'; packagedAt=[DateTime]::UtcNow.ToString('o'); sha256=$hashes}
                $record | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $payloadRoot 'release.json') -Encoding UTF8
                # Normalize ZIP entry names for Linux, including under Windows PowerShell 5.1.
                Add-Type -AssemblyName System.IO.Compression
                Add-Type -AssemblyName System.IO.Compression.FileSystem
                $zipPath = Join-Path $buildRoot 'source.zip'
                $archive = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
                try {
                    foreach ($relative in @($files) + @('release.json')) {
                        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $payloadRoot $relative), $relative, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
                    }
                } finally { $archive.Dispose() }
                Invoke-Remote "mkdir -m 700 $remoteRoot"
                $remoteCreated = $true
                & scp @sshOptions $zipPath (Join-Path $PSScriptRoot 'remote_deploy.py') "${Server}:${remoteRoot}/"
                if ($LASTEXITCODE -ne 0) { throw 'Source upload failed.' }
                $migrationArgument = ''
                if ($LibraryMigration) {
                    $migrationPath = (Resolve-Path -LiteralPath $LibraryMigration).Path
                    & scp @sshOptions $migrationPath "${Server}:${remoteRoot}/library-migration.json"
                    if ($LASTEXITCODE -ne 0) { throw 'Prepared question-library migration upload failed.' }
                    $migrationArgument = " --library-migration $remoteRoot/library-migration.json"
                }
                Invoke-Remote "python3 $remoteRoot/remote_deploy.py $remoteRoot/source.zip$migrationArgument"
                Test-Backend
                if ($LibraryMigration) {
                    Write-Host 'Deployment complete. The prepared question-library migration was verified and applied; publication state and generation history were preserved.' -ForegroundColor Green
                } else {
                    Write-Host 'Deployment complete. Credentials and question data were preserved.' -ForegroundColor Green
                }
            } finally {
                if ($remoteCreated) { & ssh @sshOptions $Server "rm -f $remoteRoot/source.zip $remoteRoot/remote_deploy.py $remoteRoot/library-migration.json; rm -rf $remoteRoot/__pycache__; rmdir $remoteRoot" }
                $resolvedBuild = [IO.Path]::GetFullPath($buildRoot)
                $expectedBuild = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) "novatech-deploy-$releaseToken"))
                if ($resolvedBuild -eq $expectedBuild -and (Test-Path -LiteralPath $resolvedBuild)) { Remove-Item -LiteralPath $resolvedBuild -Recurse -Force }
            }
        }
    }
} catch {
    Write-Host ('ERROR: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
