# Builds the self-contained app, the portable zip and (when Inno Setup 6 is installed) the setup exe.
# Works in Windows PowerShell 5.1 and PowerShell 7. Exit codes: 0 ok, 1 failure, 2 Inno Setup not found.
param(
    [string]$Version,
    [switch]$SkipInstaller
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$csproj = Join-Path $root 'src\AutoAudioSwitch.App\AutoAudioSwitch.App.csproj'
if (-not $Version) {
    $match = Select-String -Path $csproj -Pattern '<Version>([^<]+)</Version>' | Select-Object -First 1
    if (-not $match) {
        Write-Host 'ERROR: could not read <Version> from the app project.'
        exit 1
    }
    $Version = $match.Matches[0].Groups[1].Value.Trim()
}
$Version = $Version.TrimStart('v')
Write-Host "Version: $Version"

$artifacts = Join-Path $root 'artifacts'
$appDir = Join-Path $artifacts 'app'
$installerDir = Join-Path $artifacts 'installer'
$zipPath = Join-Path $artifacts "AutoAudioSwitch-$Version-win-x64.zip"

try {
    if (Test-Path $appDir) { Remove-Item -Recurse -Force $appDir }
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
    New-Item -ItemType Directory -Force -Path $appDir | Out-Null

    Write-Host 'Publishing (self-contained, single file)...'
    & dotnet publish $csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:Version=$Version -o $appDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

    $exe = Join-Path $appDir 'AutoAudioSwitch.exe'
    if (-not (Test-Path $exe)) { throw 'AutoAudioSwitch.exe was not produced.' }

    Write-Host 'Creating the portable zip...'
    Compress-Archive -Path (Join-Path $appDir '*') -DestinationPath $zipPath -Force
    if (-not (Test-Path $zipPath)) { throw 'The zip was not produced.' }

    $outputs = @($zipPath)

    if (-not $SkipInstaller) {
        $iscc = $null
        $cmd = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
        if ($cmd) { $iscc = $cmd.Source }
        if (-not $iscc) {
            $candidates = @()
            if (${env:ProgramFiles(x86)}) { $candidates += (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe') }
            if ($env:ProgramFiles) { $candidates += (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe') }
            if ($env:LOCALAPPDATA) { $candidates += (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe') }
            foreach ($candidate in $candidates) {
                if (Test-Path $candidate) { $iscc = $candidate; break }
            }
        }
        if (-not $iscc) {
            Write-Host 'ERROR: Inno Setup 6 (ISCC.exe) was not found. Install it from https://jrsoftware.org/isdl.php or run with -SkipInstaller.'
            exit 2
        }

        Write-Host "Compiling the installer with $iscc ..."
        if (Test-Path $installerDir) { Remove-Item -Recurse -Force $installerDir }
        & $iscc "/DAppVersion=$Version" "/DSourceDir=$appDir" (Join-Path $root 'installer\AutoAudioSwitch.iss')
        if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }

        $setup = Join-Path $installerDir "AutoAudioSwitch-Setup-$Version.exe"
        if (-not (Test-Path $setup)) { throw 'The setup exe was not produced.' }
        $outputs += $setup
    }

    Write-Host ''
    Write-Host 'Produced files:'
    foreach ($file in $outputs) {
        $info = Get-Item $file
        $hash = (Get-FileHash -Algorithm SHA256 -Path $file).Hash
        Write-Host ("  {0}  {1} bytes  SHA256 {2}" -f $info.FullName, $info.Length, $hash)
    }
    exit 0
}
catch {
    Write-Host ("ERROR: " + $_.Exception.Message)
    exit 1
}
