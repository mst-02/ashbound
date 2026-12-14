param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [string]$Notes = "Ashbound update",
    [switch]$SkipBuild,
    [switch]$SeedPrevFromInstalled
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
$BuildsRoot = Join-Path $ProjectRoot "Builds"
$ZipPath = Join-Path $BuildsRoot "Ashbound_Standalone_Win64.zip"
$CoreZipPath = Join-Path $BuildsRoot "Ashbound_Delta_Core.zip"
$AssetsZipPath = Join-Path $BuildsRoot "Ashbound_Delta_Assets.zip"
$ManifestRootPath = Join-Path $ProjectRoot "build_manifest.json"
$PrevManifestPath = Join-Path $BuildsRoot "last_build_manifest.json"

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-FileLayer([string]$relPath) {
    $norm = ($relPath -replace '\\', '/').ToLowerInvariant()
    if ($norm -eq "ashbound_data/resources.assets" -or
        $norm -eq "ashbound_data/resources.assets.ress" -or
        $norm -eq "ashbound_data/resources.resource") {
        return "assets"
    }
    if ($norm -eq "ashbound.exe" -or
        $norm -eq "ashbound_data/managed/assembly-csharp.dll" -or
        $norm -eq "ashbound_data/app.info" -or
        $norm -eq "ashbound_data/boot.config" -or
        $norm -eq "ashbound_data/runtimeinitializeonloads.json" -or
        $norm -eq "ashbound_data/scriptingassemblies.json" -or
        $norm -like "ashbound_data/level*" -or
        $norm -like "ashbound_data/sharedassets*" -or
        $norm -like "ashbound_data/globalgamemanagers*" -or
        $norm -like "ashbound_data/streamingassets/*") {
        return "core"
    }
    return "engine"
}

function Get-RuntimeFileEntries([string]$rootDir) {
    $list = New-Object System.Collections.Generic.List[object]
    $all = Get-ChildItem -Path $rootDir -Recurse -File | Where-Object {
        $_.FullName -notlike "*DoNotShip*" -and
        $_.FullName -notlike "*BackUpThisFolder*" -and
        $_.Extension -ne ".pdb"
    } | Sort-Object FullName

    foreach ($f in $all) {
        $rel = $f.FullName.Substring($rootDir.Length).TrimStart('\', '/') -replace '\\', '/'
        $hash = (Get-FileHash -Path $f.FullName -Algorithm SHA256).Hash.ToUpperInvariant()
        $layer = Get-FileLayer $rel
        $list.Add([ordered]@{
            path   = $rel
            sha256 = $hash
            size   = [long]$f.Length
            layer  = $layer
        })
    }
    return $list
}

function New-FilteredZip([string]$baseDir, $entries, [string]$outZip, [string]$extraJsonPath = $null, [string]$extraJsonName = $null) {
    if (Test-Path $outZip) { Remove-Item $outZip -Force }
    $fs = [System.IO.File]::Open($outZip, [System.IO.FileMode]::Create)
    $arc = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create, $false)
    try {
        foreach ($e in $entries) {
            $rel = if ($e -is [string]) { $e } else { $e.path }
            $full = Join-Path $baseDir ($rel -replace '/', '\')
            if (Test-Path $full) {
                $entryName = $rel -replace '\\', '/'
                [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc, $full, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
            }
        }
        if ($extraJsonPath -and (Test-Path $extraJsonPath) -and $extraJsonName) {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc, $extraJsonPath, $extraJsonName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $arc.Dispose()
        $fs.Dispose()
    }
}

Write-Host "=== Publishing Ashbound $Tag (Delta + Full) to github.com/$Owner/$Repo ===" -ForegroundColor Cyan

# Optional: Seed previous manifest from local D:\Ashbound_Standalone_Win64 if requested and no last_build_manifest.json exists
if ($SeedPrevFromInstalled -and -not (Test-Path $PrevManifestPath) -and (Test-Path "D:\Ashbound_Standalone_Win64\Ashbound.exe")) {
    Write-Host "Seeding previous manifest hashes from D:\Ashbound_Standalone_Win64..." -ForegroundColor Yellow
    $oldEntries = Get-RuntimeFileEntries "D:\Ashbound_Standalone_Win64"
    $oldManifest = [ordered]@{
        version = "1.0.0"
        tag     = "v1.0.0"
        files   = $oldEntries
    } | ConvertTo-Json -Depth 5
    Set-Content -Path $PrevManifestPath -Value $oldManifest -Encoding UTF8
}

# 1. Update bundleVersion in ProjectSettings/ProjectSettings.asset
$psAssetPath = Join-Path $ProjectRoot "ProjectSettings\ProjectSettings.asset"
$psText = Get-Content $psAssetPath -Raw
$psText = [regex]::Replace($psText, '(?m)^(\s*bundleVersion:\s*).*$', "`${1}$CleanVersion")
Set-Content -Path $psAssetPath -Value $psText -NoNewline

# 2. Build Windows Standalone x64 unless -SkipBuild is specified
if (-not $SkipBuild) {
    Write-Host "Building AshboundWin64 v$CleanVersion via Unity..." -ForegroundColor Yellow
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

$noticesFile = Join-Path $PSScriptRoot "THIRD_PARTY_NOTICES.txt"
if (Test-Path $noticesFile) {
    Copy-Item -Path $noticesFile -Destination (Join-Path $BuildDir "THIRD_PARTY_NOTICES.txt") -Force
}

# 3. Hash all runtime files and generate Delta Layers + Patch ZIP + Full ZIP
Write-Host "Hashing build files & packaging Delta Layers..." -ForegroundColor Yellow
$currEntries = Get-RuntimeFileEntries $BuildDir

$coreEntries = @($currEntries | Where-Object { $_.layer -eq "core" })
$assetsEntries = @($currEntries | Where-Object { $_.layer -eq "assets" })

New-FilteredZip $BuildDir $coreEntries $CoreZipPath
New-FilteredZip $BuildDir $assetsEntries $AssetsZipPath
New-FilteredZip $BuildDir $currEntries $ZipPath

$coreSize = (Get-Item $CoreZipPath).Length
$assetsSize = (Get-Item $AssetsZipPath).Length
$fullSize = (Get-Item $ZipPath).Length

# Compare with previous manifest (local last_build_manifest.json or GitHub latest build_manifest.json)
$prevManifestObj = $null
if (Test-Path $PrevManifestPath) {
    $prevManifestObj = Get-Content $PrevManifestPath -Raw | ConvertFrom-Json
}
else {
    try {
        $prevManifestObj = Invoke-RestMethod -Uri "https://github.com/$Owner/$Repo/releases/latest/download/build_manifest.json" -Method Get -TimeoutSec 10
    } catch { $prevManifestObj = $null }
}

$patchAssetName = ""
$patchZipPath = ""
$patchSize = 0L
$patchFromVer = ""

if ($prevManifestObj -and $prevManifestObj.files -and $prevManifestObj.version -and ($prevManifestObj.version -ne $CleanVersion)) {
    $prevFrom = $prevManifestObj.version.TrimStart('v', 'V')
    $prevLookup = @{}
    foreach ($pf in $prevManifestObj.files) {
        $prevLookup[$pf.path.ToLowerInvariant()] = $pf.sha256.ToUpperInvariant()
    }
    $currLookup = @{}
    $changedEntries = New-Object System.Collections.Generic.List[object]
    foreach ($cf in $currEntries) {
        $k = $cf.path.ToLowerInvariant()
        $currLookup[$k] = $true
        if (-not $prevLookup.ContainsKey($k) -or $prevLookup[$k] -ne $cf.sha256.ToUpperInvariant()) {
            $changedEntries.Add($cf)
        }
    }
    $deletedPaths = @()
    foreach ($pf in $prevManifestObj.files) {
        if (-not $currLookup.ContainsKey($pf.path.ToLowerInvariant())) {
            $deletedPaths += $pf.path
        }
    }

    if ($changedEntries.Count -gt 0 -or $deletedPaths.Count -gt 0) {
        $patchFromVer = $prevFrom
        $patchAssetName = "Ashbound_Patch_v${prevFrom}_to_v${CleanVersion}.zip"
        $patchZipPath = Join-Path $BuildsRoot $patchAssetName
        $delTemp = Join-Path $BuildsRoot "patch_delete_list.json"
        if ($deletedPaths.Count -gt 0) {
            @{ deletedFiles = $deletedPaths } | ConvertTo-Json -Depth 3 | Set-Content -Path $delTemp -Encoding UTF8
        }
        New-FilteredZip $BuildDir $changedEntries $patchZipPath $(if ($deletedPaths.Count -gt 0) { $delTemp } else { $null }) "patch_delete_list.json"
        if (Test-Path $delTemp) { Remove-Item $delTemp -Force -ErrorAction SilentlyContinue }
        $patchSize = (Get-Item $patchZipPath).Length
        Write-Host ("Generated Smart Patch {0} ({1} changed/new files, {2} deleted -> {3:N2} MB)" -f $patchAssetName, $changedEntries.Count, $deletedPaths.Count, ($patchSize / 1MB)) -ForegroundColor Green
    }
}

$buildManifestObj = [ordered]@{
    version          = $CleanVersion
    tag              = $Tag
    patchFromVersion = $patchFromVer
    patchAsset       = $patchAssetName
    patchSizeBytes   = [long]$patchSize
    coreAsset        = "Ashbound_Delta_Core.zip"
    coreSizeBytes    = [long]$coreSize
    assetsAsset      = "Ashbound_Delta_Assets.zip"
    assetsSizeBytes  = [long]$assetsSize
    fullAsset        = "Ashbound_Standalone_Win64.zip"
    fullSizeBytes    = [long]$fullSize
    files            = $currEntries
}
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$buildManifestJson = $buildManifestObj | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText($ManifestRootPath, $buildManifestJson, $utf8NoBom)
[System.IO.File]::WriteAllText($PrevManifestPath, $buildManifestJson, $utf8NoBom)

Write-Host ("Package Sizes -> Core: {0:N2} MB | Assets: {1:N2} MB | Full: {2:N2} MB" -f ($coreSize/1MB), ($assetsSize/1MB), ($fullSize/1MB)) -ForegroundColor Cyan

# 4. Update version.json fallback manifest on main branch
$manifest = [ordered]@{
    version     = $CleanVersion
    tag         = $Tag
    assetName   = "Ashbound_Standalone_Win64.zip"
    downloadUrl = "https://github.com/$Owner/$Repo/releases/download/$Tag/Ashbound_Standalone_Win64.zip"
    manifestUrl = "https://github.com/$Owner/$Repo/releases/download/$Tag/build_manifest.json"
    notes       = $Notes
} | ConvertTo-Json -Depth 4
[System.IO.File]::WriteAllText((Join-Path $ProjectRoot "version.json"), $manifest, $utf8NoBom)

# 5. Commit & push changes + tag to GitHub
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

# 6. Create/reuse GitHub Release and upload Delta + Manifest + Full ZIP assets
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

$assetsToUpload = @(
    @{ Path = $ManifestRootPath; Name = "build_manifest.json"; Type = "application/json" },
    @{ Path = $CoreZipPath;      Name = "Ashbound_Delta_Core.zip"; Type = "application/zip" },
    @{ Path = $AssetsZipPath;    Name = "Ashbound_Delta_Assets.zip"; Type = "application/zip" },
    @{ Path = $ZipPath;          Name = "Ashbound_Standalone_Win64.zip"; Type = "application/zip" }
)
if ($patchZipPath -and (Test-Path $patchZipPath)) {
    $assetsToUpload += @{ Path = $patchZipPath; Name = $patchAssetName; Type = "application/zip" }
}

foreach ($item in $assetsToUpload) {
    foreach ($a in $release.assets) {
        if ($a.name -eq $item.Name) {
            Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases/assets/$($a.id)" -Headers $headers -Method Delete | Out-Null
        }
    }
    $uploadUrl = ($release.upload_url -replace '\{\?name,label\}$', '') + "?name=$($item.Name)"
    $mb = [math]::Round((Get-Item $item.Path).Length / 1MB, 2)
    Write-Host "Uploading $($item.Name) ($mb MB) to GitHub Release $Tag..." -ForegroundColor Yellow
    Invoke-RestMethod -Uri $uploadUrl -Headers $headers -Method Post -InFile $item.Path -ContentType $item.Type | Out-Null
}

Write-Host "PUBLISHED SUCCESSFULLY: $($release.html_url)" -ForegroundColor Green
