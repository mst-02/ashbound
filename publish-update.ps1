param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [string]$Notes = "Ashbound update",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectRoot

$CleanVersion = $Version.TrimStart('v', 'V')
$Tag = "v$CleanVersion"
$Owner = "mst-02"
$Repo = "ashbound"
$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.4.11f1\Editor\Unity.exe"
$BuildDir = Join-Path $ProjectRoot "Builds\AshboundWin64"
$ZipPath = Join-Path $ProjectRoot "Builds\Ashbound_Standalone_Win64.zip"

Write-Host "=== Publishing Ashbound $Tag to github.com/$Owner/$Repo ===" -ForegroundColor Cyan

# 1. Update bundleVersion in ProjectSettings/ProjectSettings.asset
$psAssetPath = Join-Path $ProjectRoot "ProjectSettings\ProjectSettings.asset"
$psText = Get-Content $psAssetPath -Raw
$psText = [regex]::Replace($psText, '(?m)^(\s*bundleVersion:\s*).*$', "`${1}$CleanVersion")
Set-Content -Path $psAssetPath -Value $psText -NoNewline

# 2. Update version.json fallback manifest on main branch
$manifest = [ordered]@{
    version     = $CleanVersion
    tag         = $Tag
    assetName   = "Ashbound_Standalone_Win64.zip"
    downloadUrl = "https://github.com/$Owner/$Repo/releases/download/$Tag/Ashbound_Standalone_Win64.zip"
    notes       = $Notes
} | ConvertTo-Json -Depth 4
Set-Content -Path (Join-Path $ProjectRoot "version.json") -Value $manifest -Encoding UTF8

# 3. Build Windows Standalone x64 unless -SkipBuild is specified
if (-not $SkipBuild) {
    Write-Host "Building AshboundWin64 via Unity..." -ForegroundColor Yellow
    if (-not (Test-Path (Join-Path $ProjectRoot "Logs"))) {
        New-Item -ItemType Directory -Path (Join-Path $ProjectRoot "Logs") | Out-Null
    }
    $logFile = Join-Path $ProjectRoot "Logs\unity_publish_build.log"
    $proc = Start-Process -FilePath $UnityExe -ArgumentList '-batchmode','-quit','-nographics','-projectPath',"`"$ProjectRoot`"",'-executeMethod','AshboundValidator.RunFullValidationAndBuildQA','-logFile',"`"$logFile`"" -PassThru
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0) {
        throw "Unity Windows build failed with ExitCode=$($proc.ExitCode). Check $logFile"
    }
}

$exeFile = Join-Path $BuildDir "Ashbound.exe"
if (-not (Test-Path $exeFile)) {
    throw "Build executable missing at $exeFile"
}

# 4. Package clean Ashbound_Standalone_Win64.zip
if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($BuildDir, $ZipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)
$zipMB = [math]::Round((Get-Item $ZipPath).Length / 1MB, 2)
Write-Host "Packaged $ZipPath ($zipMB MB)" -ForegroundColor Green

# 5. Commit & push changes + tag to GitHub (use OpenSSL backend cleanly on Windows)
git config http.sslBackend openssl
git add -A
$pending = git status --porcelain
if ($pending) {
    git commit -m "Release $Tag - $Notes"
}
git push origin main

$existingTag = git tag -l $Tag
if (-not $existingTag) {
    git tag -a $Tag -m "Ashbound $Tag"
}
git push origin $Tag

# 6. Create GitHub Release and upload ZIP asset via stored Windows Git credentials
$credInput = "protocol=https`nhost=github.com`n`n"
$credOut = $credInput | git credential fill
$passLine = ($credOut -split "`n") | Where-Object { $_ -like "password=*" } | Select-Object -First 1
if (-not $passLine) {
    throw "No GitHub token found in git credential manager for github.com."
}
$token = $passLine.Substring(9).Trim()
$headers = @{
    Authorization = "Bearer $token"
    Accept        = "application/vnd.github+json"
    "User-Agent"  = "AshboundPublisher"
}

# Reuse or create release for tag
$release = $null
try {
    $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases/tags/$Tag" -Headers $headers -Method Get
} catch {
    $body = @{
        tag_name   = $Tag
        name       = "Ashbound $Tag"
        body       = $Notes
        draft      = $false
        prerelease = $false
    } | ConvertTo-Json -Depth 4
    $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases" -Headers $headers -Method Post -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) -ContentType "application/json; charset=utf-8"
}

# Remove previous asset with same name if re-uploading
foreach ($a in $release.assets) {
    if ($a.name -eq "Ashbound_Standalone_Win64.zip") {
        Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases/assets/$($a.id)" -Headers $headers -Method Delete | Out-Null
    }
}

$uploadUrl = ($release.upload_url -replace '\{\?name,label\}$', '') + "?name=Ashbound_Standalone_Win64.zip"
Write-Host "Uploading Ashbound_Standalone_Win64.zip ($zipMB MB) to GitHub Release $Tag..." -ForegroundColor Yellow
$assetRes = Invoke-RestMethod -Uri $uploadUrl -Headers $headers -Method Post -InFile $ZipPath -ContentType "application/zip"
Write-Host "PUBLISHED SUCCESSFULLY: $($release.html_url)" -ForegroundColor Green
Write-Host "Download URL: $($assetRes.browser_download_url)" -ForegroundColor Cyan
