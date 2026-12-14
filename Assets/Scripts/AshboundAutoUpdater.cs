using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

/// <summary>
/// Runtime GitHub Delta & Full Auto-Updater for Ashbound:
/// - Checks GitHub Releases API (with fallback to raw version.json on main) on Main Menu launch.
/// - Downloads build_manifest.json (~25 KB) to perform SHA-256 file-level comparison:
///   1) Direct Patch ZIP (Ashbound_Patch_vX_to_vY.zip) when updating from previous version -> ~1-15 MB.
///   2) Layer Delta ZIPs (Ashbound_Delta_Core.zip / Ashbound_Delta_Assets.zip) when skipping versions
///      and Engine/Mono DLLs already match locally.
///   3) Full ZIP fallback (Ashbound_Standalone_Win64.zip) only when engine files differ or no manifest exists.
/// - Validates ZIP headers in C# and verifies SHA-256 of every staged file in PowerShell before mirroring
///   only changed files into the install directory (preserving player saves).
/// </summary>
public class AshboundAutoUpdater : MonoBehaviour
{
    public const string GitHubOwner = "mst-02";
    public const string GitHubRepo = "ashbound";
    public const string ReleasesApiUrl = "https://api.github.com/repos/mst-02/ashbound/releases/latest";
    public const string RawVersionFallbackUrl = "https://raw.githubusercontent.com/mst-02/ashbound/main/version.json";
    public const string RawManifestFallbackUrl = "https://raw.githubusercontent.com/mst-02/ashbound/main/build_manifest.json";
    public const string ReleasesPageUrl = "https://github.com/mst-02/ashbound/releases/latest";
    public const string ExpectedZipAssetName = "Ashbound_Standalone_Win64.zip";
    public const string ManifestAssetName = "build_manifest.json";
    public const string CoreDeltaAssetName = "Ashbound_Delta_Core.zip";
    public const string AssetsDeltaAssetName = "Ashbound_Delta_Assets.zip";

    public enum UpdateState
    {
        Idle,
        Checking,
        UpToDate,
        UpdateAvailable,
        Downloading,
        Applying,
        Error
    }

    public static AshboundAutoUpdater Instance { get; private set; }

    public UpdateState State { get; private set; } = UpdateState.Idle;
    public string LocalVersion => string.IsNullOrEmpty(Application.version) ? "1.0.0" : Application.version;
    public string RemoteVersion { get; private set; } = "";
    public string DownloadUrl { get; private set; } = "";
    public string ReleaseNotes { get; private set; } = "";
    public string StatusMessage { get; private set; } = "";
    public float DownloadProgress { get; private set; } = 0f;
    public string UpdateModeLabel { get; private set; } = "Full";
    public long PlannedDownloadBytes { get; private set; } = 0L;

    public event Action OnStatusChanged;

    private bool isBusy = false;
    private readonly List<DownloadTarget> plannedDownloads = new List<DownloadTarget>();
    private string cachedManifestJson = null;

    [Serializable]
    public class GitHubReleaseJson
    {
        public string tag_name;
        public string name;
        public string body;
        public string html_url;
        public GitHubAssetJson[] assets;
    }

    [Serializable]
    public class GitHubAssetJson
    {
        public string name;
        public string browser_download_url;
        public long size;
    }

    [Serializable]
    private class FallbackVersionManifest
    {
        public string version;
        public string tag;
        public string assetName;
        public string downloadUrl;
        public string manifestUrl;
        public string notes;
    }

    [Serializable]
    public class ManifestFileEntry
    {
        public string path;
        public string sha256;
        public long size;
        public string layer; // "core", "assets", "engine"
    }

    [Serializable]
    public class BuildManifestJson
    {
        public string version;
        public string tag;
        public string patchFromVersion;
        public string patchAsset;
        public long patchSizeBytes;
        public string coreAsset;
        public long coreSizeBytes;
        public string assetsAsset;
        public long assetsSizeBytes;
        public string fullAsset;
        public long fullSizeBytes;
        public ManifestFileEntry[] files;
    }

    public class DownloadTarget
    {
        public string assetName;
        public string url;
        public long expectedBytes;
    }

    public class DeltaPlanResult
    {
        public bool isDelta;
        public string modeLabel;
        public long totalBytes;
        public List<DownloadTarget> targets = new List<DownloadTarget>();
    }

    public static AshboundAutoUpdater EnsureCreated()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("Ashbound_AutoUpdater");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AshboundAutoUpdater>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void CheckForUpdates()
    {
        if (isBusy || !Application.isPlaying) return;
        StartCoroutine(CheckUpdatesRoutine());
    }

    public void DownloadAndApplyUpdate()
    {
        if (isBusy || !Application.isPlaying) return;
        if (Application.isEditor)
        {
            Application.OpenURL(ReleasesPageUrl);
            SetState(UpdateState.UpdateAvailable, $"Opened GitHub Release v{RemoteVersion} (Editor mode).");
            return;
        }

        if (plannedDownloads.Count == 0 && string.IsNullOrEmpty(DownloadUrl))
        {
            Application.OpenURL(ReleasesPageUrl);
            return;
        }
        StartCoroutine(DownloadAndApplyRoutine());
    }

    private IEnumerator CheckUpdatesRoutine()
    {
        isBusy = true;
        plannedDownloads.Clear();
        cachedManifestJson = null;
        PlannedDownloadBytes = 0L;
        UpdateModeLabel = "Full";
        SetState(UpdateState.Checking, $"Checking updates (v{LocalVersion})...");

        bool resolved = false;
        GitHubAssetJson[] releaseAssets = null;
        string manifestUrl = null;

        // 1. Primary: Official GitHub Releases REST API
        string releaseJson = null;
        using (UnityWebRequest req = UnityWebRequest.Get(ReleasesApiUrl))
        {
            req.SetRequestHeader("User-Agent", "Ashbound-Game-Updater");
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) releaseJson = req.downloadHandler.text;
        }
        if (string.IsNullOrEmpty(releaseJson))
        {
            Task<string> t = FetchStringHttpClientAsync(ReleasesApiUrl);
            while (!t.IsCompleted) yield return null;
            releaseJson = t.Result;
        }
        if (!string.IsNullOrEmpty(releaseJson))
        {
            releaseJson = releaseJson.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
            try
            {
                GitHubReleaseJson rel = JsonUtility.FromJson<GitHubReleaseJson>(releaseJson);
                if (rel != null && !string.IsNullOrEmpty(rel.tag_name))
                {
                    RemoteVersion = NormalizeVersion(rel.tag_name);
                    ReleaseNotes = rel.body ?? "";
                    releaseAssets = rel.assets;
                    DownloadUrl = PickAssetUrl(rel.assets, ExpectedZipAssetName) ?? "";
                    manifestUrl = PickAssetUrl(rel.assets, ManifestAssetName);
                    resolved = true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AshboundAutoUpdater] Release JSON parse failed: {ex.Message}");
            }
        }

        // 2. Fallback: Raw version.json on main branch (no API rate limit)
        if (!resolved)
        {
            string url = $"{RawVersionFallbackUrl}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            string rawJson = null;
            using (UnityWebRequest fb = UnityWebRequest.Get(url))
            {
                fb.SetRequestHeader("User-Agent", "Ashbound-Game-Updater");
                fb.timeout = 10;
                yield return fb.SendWebRequest();
                if (fb.result == UnityWebRequest.Result.Success) rawJson = fb.downloadHandler.text;
            }
            if (string.IsNullOrEmpty(rawJson))
            {
                Task<string> t = FetchStringHttpClientAsync(url);
                while (!t.IsCompleted) yield return null;
                rawJson = t.Result;
            }
            if (!string.IsNullOrEmpty(rawJson))
            {
                rawJson = rawJson.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                try
                {
                    FallbackVersionManifest mf = JsonUtility.FromJson<FallbackVersionManifest>(rawJson);
                    if (mf != null && !string.IsNullOrEmpty(mf.version))
                    {
                        RemoteVersion = NormalizeVersion(mf.version);
                        ReleaseNotes = mf.notes ?? "";
                        DownloadUrl = !string.IsNullOrEmpty(mf.downloadUrl)
                            ? mf.downloadUrl
                            : $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases/download/v{RemoteVersion}/{ExpectedZipAssetName}";
                        manifestUrl = !string.IsNullOrEmpty(mf.manifestUrl)
                            ? mf.manifestUrl
                            : $"{RawManifestFallbackUrl}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                        resolved = true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AshboundAutoUpdater] Fallback manifest parse failed: {ex.Message}");
                }
            }
        }

        if (!resolved || string.IsNullOrEmpty(RemoteVersion))
        {
            isBusy = false;
            SetState(UpdateState.UpToDate, $"v{LocalVersion} (Offline / Up to date)");
            yield break;
        }

        int cmp = CompareSemVer(RemoteVersion, NormalizeVersion(LocalVersion));
        if (cmp <= 0)
        {
            isBusy = false;
            SetState(UpdateState.UpToDate, $"Up to date (v{LocalVersion})");
            yield break;
        }

        // 3. Plan minimal Delta Download using build_manifest.json when available
        BuildManifestJson manifestObj = null;
        if (!string.IsNullOrEmpty(manifestUrl))
        {
            string mJson = null;
            using (UnityWebRequest mReq = UnityWebRequest.Get(manifestUrl))
            {
                mReq.SetRequestHeader("User-Agent", "Ashbound-Game-Updater");
                mReq.timeout = 12;
                yield return mReq.SendWebRequest();
                if (mReq.result == UnityWebRequest.Result.Success) mJson = mReq.downloadHandler.text;
            }
            if (string.IsNullOrEmpty(mJson))
            {
                Task<string> mt = FetchStringHttpClientAsync(manifestUrl);
                while (!mt.IsCompleted) yield return null;
                mJson = mt.Result;
            }
            if (!string.IsNullOrEmpty(mJson))
            {
                mJson = mJson.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                try
                {
                    manifestObj = JsonUtility.FromJson<BuildManifestJson>(mJson);
                    if (manifestObj != null && manifestObj.files != null && manifestObj.files.Length > 0)
                        cachedManifestJson = mJson;
                    else
                        manifestObj = null;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AshboundAutoUpdater] build_manifest.json parse failed: {ex.Message}");
                }
            }
        }

        string gameDir = GetInstallDirectory();
        Task<DeltaPlanResult> planTask = Task.Run(() => PlanDeltaDownload(manifestObj, NormalizeVersion(LocalVersion), RemoteVersion, gameDir, releaseAssets, DownloadUrl));
        while (!planTask.IsCompleted) yield return null;

        DeltaPlanResult plan = planTask.Result;
        if (plan != null && plan.targets.Count > 0)
        {
            plannedDownloads.AddRange(plan.targets);
            PlannedDownloadBytes = plan.totalBytes;
            UpdateModeLabel = plan.modeLabel;
        }
        else if (!string.IsNullOrEmpty(DownloadUrl))
        {
            plannedDownloads.Add(new DownloadTarget { assetName = ExpectedZipAssetName, url = DownloadUrl, expectedBytes = 0 });
            UpdateModeLabel = "Full";
        }

        isBusy = false;
        string sizeHint = PlannedDownloadBytes > 0
            ? $" ({FormatMb(PlannedDownloadBytes)} {UpdateModeLabel})"
            : $" ({UpdateModeLabel})";
        SetState(UpdateState.UpdateAvailable, $"Update v{RemoteVersion} ready!{sizeHint}");
    }

    public static DeltaPlanResult PlanDeltaDownload(
        BuildManifestJson manifest,
        string localVer,
        string remoteVer,
        string gameRootDir,
        GitHubAssetJson[] releaseAssets,
        string fullZipFallbackUrl)
    {
        var result = new DeltaPlanResult { isDelta = false, modeLabel = "Full" };
        string baseDownloadPrefix = $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases/download/v{remoteVer}";

        GitHubAssetJson FindAsset(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (releaseAssets != null)
            {
                for (int i = 0; i < releaseAssets.Length; i++)
                {
                    if (releaseAssets[i] != null && string.Equals(releaseAssets[i].name, name, StringComparison.OrdinalIgnoreCase))
                        return releaseAssets[i];
                }
            }
            return new GitHubAssetJson { name = name, browser_download_url = $"{baseDownloadPrefix}/{name}", size = 0 };
        }

        // Priority 1: Direct exact-version Smart Patch ZIP (e.g. Ashbound_Patch_v1.1.0_to_v1.2.0.zip)
        if (manifest != null && !string.IsNullOrEmpty(manifest.patchAsset))
        {
            string expectedPatchName = $"Ashbound_Patch_v{localVer}_to_v{remoteVer}.zip";
            if (string.Equals(manifest.patchAsset, expectedPatchName, StringComparison.OrdinalIgnoreCase))
            {
                GitHubAssetJson patchAsset = null;
                if (releaseAssets != null)
                {
                    for (int i = 0; i < releaseAssets.Length; i++)
                    {
                        if (releaseAssets[i] != null && string.Equals(releaseAssets[i].name, expectedPatchName, StringComparison.OrdinalIgnoreCase))
                        {
                            patchAsset = releaseAssets[i];
                            break;
                        }
                    }
                }
                else
                {
                    patchAsset = new GitHubAssetJson
                    {
                        name = expectedPatchName,
                        browser_download_url = $"{baseDownloadPrefix}/{expectedPatchName}",
                        size = manifest.patchSizeBytes
                    };
                }

                if (patchAsset != null && !string.IsNullOrEmpty(patchAsset.browser_download_url))
                {
                    long sz = patchAsset.size > 0 ? patchAsset.size : manifest.patchSizeBytes;
                    result.isDelta = true;
                    result.modeLabel = "Smart Patch";
                    result.totalBytes = sz;
                    result.targets.Add(new DownloadTarget { assetName = expectedPatchName, url = patchAsset.browser_download_url, expectedBytes = sz });
                    return result;
                }
            }
        }

        // Priority 2: Multi-version skipped SHA-256 layer diff via build_manifest.json
        if (manifest != null && manifest.files != null && manifest.files.Length > 0 && !string.IsNullOrEmpty(gameRootDir) && Directory.Exists(gameRootDir))
        {
            bool engineChanged = false;
            bool coreChanged = false;
            bool assetsChanged = false;

            for (int i = 0; i < manifest.files.Length; i++)
            {
                ManifestFileEntry entry = manifest.files[i];
                if (entry == null || string.IsNullOrEmpty(entry.path)) continue;

                string localPath = Path.Combine(gameRootDir, entry.path.Replace('/', Path.DirectorySeparatorChar));
                bool matches = FilesMatchSha256(localPath, entry.sha256, entry.size);
                if (matches) continue;

                string layer = (entry.layer ?? "engine").ToLowerInvariant();
                if (layer == "core") coreChanged = true;
                else if (layer == "assets") assetsChanged = true;
                else
                {
                    engineChanged = true;
                    break;
                }
            }

            if (!engineChanged)
            {
                string coreName = string.IsNullOrEmpty(manifest.coreAsset) ? CoreDeltaAssetName : manifest.coreAsset;
                string assetsName = string.IsNullOrEmpty(manifest.assetsAsset) ? AssetsDeltaAssetName : manifest.assetsAsset;

                bool hasCoreAsset = releaseAssets == null
                    ? !string.IsNullOrEmpty(manifest.coreAsset)
                    : Array.Exists(releaseAssets, a => a != null && string.Equals(a.name, coreName, StringComparison.OrdinalIgnoreCase));
                bool hasAssetsAsset = releaseAssets == null
                    ? !string.IsNullOrEmpty(manifest.assetsAsset)
                    : Array.Exists(releaseAssets, a => a != null && string.Equals(a.name, assetsName, StringComparison.OrdinalIgnoreCase));

                if ((!coreChanged || hasCoreAsset) && (!assetsChanged || hasAssetsAsset))
                {
                    if (coreChanged && hasCoreAsset)
                    {
                        var ca = FindAsset(coreName);
                        long cSz = ca.size > 0 ? ca.size : manifest.coreSizeBytes;
                        result.targets.Add(new DownloadTarget { assetName = coreName, url = ca.browser_download_url, expectedBytes = cSz });
                        result.totalBytes += cSz;
                    }
                    if (assetsChanged && hasAssetsAsset)
                    {
                        var aa = FindAsset(assetsName);
                        long aSz = aa.size > 0 ? aa.size : manifest.assetsSizeBytes;
                        result.targets.Add(new DownloadTarget { assetName = assetsName, url = aa.browser_download_url, expectedBytes = aSz });
                        result.totalBytes += aSz;
                    }

                    if (result.targets.Count > 0)
                    {
                        result.isDelta = true;
                        result.modeLabel = "Delta";
                        return result;
                    }
                }
            }
        }

        // Priority 3: Full ZIP fallback
        GitHubAssetJson fullAsset = FindAsset(ExpectedZipAssetName);
        string fullUrl = !string.IsNullOrEmpty(fullZipFallbackUrl) ? fullZipFallbackUrl : fullAsset?.browser_download_url;
        if (!string.IsNullOrEmpty(fullUrl))
        {
            long fSz = fullAsset != null && fullAsset.size > 0 ? fullAsset.size : (manifest != null ? manifest.fullSizeBytes : 0);
            result.isDelta = false;
            result.modeLabel = "Full";
            result.totalBytes = fSz;
            result.targets.Add(new DownloadTarget { assetName = ExpectedZipAssetName, url = fullUrl, expectedBytes = fSz });
        }
        return result;
    }

    private IEnumerator DownloadAndApplyRoutine()
    {
        isBusy = true;
        DownloadProgress = 0f;
        SetState(UpdateState.Downloading, $"Preparing {UpdateModeLabel} update v{RemoteVersion}...");

        string baseUpdateRoot = Path.Combine(Path.GetTempPath(), "AshboundUpdater");
        string verFolder = string.IsNullOrEmpty(RemoteVersion) ? "latest" : $"v{RemoteVersion}";
        string updateDir = Path.Combine(baseUpdateRoot, verFolder);
        try
        {
            Directory.CreateDirectory(baseUpdateRoot);
            // Clean up older version caches while preserving current version cache so retries never re-download
            foreach (string sub in Directory.GetDirectories(baseUpdateRoot))
            {
                if (!string.Equals(Path.GetFileName(sub), verFolder, StringComparison.OrdinalIgnoreCase))
                {
                    try { Directory.Delete(sub, true); } catch { }
                }
            }
            Directory.CreateDirectory(updateDir);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AshboundAutoUpdater] Temp cleanup warning: {ex.Message}");
            Directory.CreateDirectory(updateDir);
        }

        if (plannedDownloads.Count == 0 && !string.IsNullOrEmpty(DownloadUrl))
        {
            plannedDownloads.Add(new DownloadTarget { assetName = ExpectedZipAssetName, url = DownloadUrl, expectedBytes = 0 });
        }

        // Save build_manifest.json into temp so PowerShell verifies SHA-256 hashes before patching live files
        string manifestFilePath = "";
        if (!string.IsNullOrEmpty(cachedManifestJson))
        {
            manifestFilePath = Path.Combine(updateDir, ManifestAssetName);
            File.WriteAllText(manifestFilePath, cachedManifestJson);
        }

        var downloadedZips = new List<string>();
        long totalExpectedAll = 0;
        for (int i = 0; i < plannedDownloads.Count; i++) totalExpectedAll += Mathf.Max(0, (int)Math.Min(int.MaxValue, plannedDownloads[i].expectedBytes));

        long completedBytesSoFar = 0;
        for (int i = 0; i < plannedDownloads.Count; i++)
        {
            DownloadTarget target = plannedDownloads[i];
            string zipPath = Path.Combine(updateDir, $"pkg_{i}_{target.assetName}");
            bool downloadedOk = false;
            string lastErr = "";

            // Reuse already-downloaded valid package if size matches (prevents re-downloading same MBs on retry)
            if (File.Exists(zipPath) && IsValidZipHeader(zipPath))
            {
                long existingLen = new FileInfo(zipPath).Length;
                if (target.expectedBytes <= 0 || existingLen == target.expectedBytes)
                {
                    downloadedOk = true;
                    completedBytesSoFar += existingLen;
                    DownloadProgress = Mathf.Clamp01((float)(i + 1) / plannedDownloads.Count);
                    SetState(UpdateState.Downloading, $"Verified cached {target.assetName} ({existingLen / (1024.0 * 1024.0):F1} MB)...");
                    yield return null;
                }
            }

            if (!downloadedOk)
            using (UnityWebRequest dl = UnityWebRequest.Get(target.url))
            {
                dl.SetRequestHeader("User-Agent", "Ashbound-Game-Updater");
                dl.downloadHandler = new DownloadHandlerFile(zipPath) { removeFileOnAbort = true };
                dl.timeout = 0;

                var op = dl.SendWebRequest();
                while (!op.isDone)
                {
                    float pkgPct = Mathf.Clamp01(dl.downloadProgress);
                    float overall = plannedDownloads.Count == 1
                        ? pkgPct
                        : Mathf.Clamp01((i + pkgPct) / plannedDownloads.Count);
                    DownloadProgress = overall;
                    double mbNow = (completedBytesSoFar + (long)dl.downloadedBytes) / (1024.0 * 1024.0);
                    string totStr = PlannedDownloadBytes > 0 ? $" / {PlannedDownloadBytes / (1024.0 * 1024.0):F1} MB" : "";
                    SetState(UpdateState.Downloading, $"Downloading v{RemoteVersion} ({UpdateModeLabel})... {Mathf.RoundToInt(overall * 100f)}% ({mbNow:F1}{totStr})");
                    yield return null;
                }

                if (dl.result == UnityWebRequest.Result.Success && IsValidZipHeader(zipPath))
                {
                    downloadedOk = true;
                    completedBytesSoFar += new FileInfo(zipPath).Length;
                }
                else
                {
                    lastErr = dl.error;
                }
            }

            if (!downloadedOk)
            {
                float fallbackPct = 0f;
                long fallbackBytes = 0;
                int pkgIdx = i;
                Task<bool> dlTask = DownloadFileHttpClientAsync(target.url, zipPath, (p, bytes) => { fallbackPct = p; fallbackBytes = bytes; });
                while (!dlTask.IsCompleted)
                {
                    float overall = plannedDownloads.Count == 1
                        ? fallbackPct
                        : Mathf.Clamp01((pkgIdx + fallbackPct) / plannedDownloads.Count);
                    DownloadProgress = overall;
                    double mbNow = (completedBytesSoFar + fallbackBytes) / (1024.0 * 1024.0);
                    SetState(UpdateState.Downloading, $"Downloading v{RemoteVersion} ({UpdateModeLabel})... {Mathf.RoundToInt(overall * 100f)}% ({mbNow:F1} MB)");
                    yield return null;
                }
                downloadedOk = dlTask.Result && IsValidZipHeader(zipPath);
                if (downloadedOk) completedBytesSoFar += new FileInfo(zipPath).Length;
            }

            if (!downloadedOk)
            {
                isBusy = false;
                SetState(UpdateState.Error, $"Download failed ({target.assetName}): {lastErr}");
                yield break;
            }
            downloadedZips.Add(zipPath);
        }

        SetState(UpdateState.Applying, $"Verifying & applying {UpdateModeLabel} update...");
        yield return null;

        try
        {
            string gameDir = GetInstallDirectory();
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? Path.Combine(gameDir, "Ashbound.exe");
            int pid = Process.GetCurrentProcess().Id;
            string extractDir = Path.Combine(updateDir, "extracted");
            string zipListFile = Path.Combine(updateDir, "zips.txt");
            string scriptPath = Path.Combine(updateDir, "apply_update.ps1");

            File.WriteAllLines(zipListFile, downloadedZips.ToArray());

            string psScript =
@"param([int]$TargetPid, [string]$ZipListFile, [string]$ManifestFile, [string]$ExtractDir, [string]$GameDir, [string]$ExePath)
$ErrorActionPreference = 'Stop'
$Host.UI.RawUI.WindowTitle = 'Ashbound Update Installer'
$logPath = Join-Path (Split-Path -Parent $ExtractDir) 'update_log.txt'
function Log($msg) {
    $line = ""[$(Get-Date -Format 'HH:mm:ss')] $msg""
    Write-Host $line
    Add-Content -Path $logPath -Value $line -ErrorAction SilentlyContinue
}
try {
    Log 'Closing Ashbound and waiting for file locks to clear...'
    $waited = 0
    while ($waited -lt 2500) {
        $p = Get-Process -Id $TargetPid -ErrorAction SilentlyContinue
        if (-not $p) { break }
        Start-Sleep -Milliseconds 150
        $waited += 150
    }
    $stillRunning = Get-Process -Id $TargetPid -ErrorAction SilentlyContinue
    if ($stillRunning) {
        Log 'Force-closing Ashbound process for clean file update...'
        Stop-Process -Id $TargetPid -Force -ErrorAction SilentlyContinue
        Wait-Process -Id $TargetPid -Timeout 10 -ErrorAction SilentlyContinue
    }
    Start-Sleep -Milliseconds 700
    for ($w = 0; $w -lt 20; $w++) {
        $locked = $false
        if (Test-Path $ExePath) {
            try { $fs = [System.IO.File]::Open($ExePath, 'Open', 'ReadWrite', 'None'); $fs.Close() } catch { $locked = $true }
        }
        if (-not $locked) { break }
        Start-Sleep -Milliseconds 400
    }
    Log 'Extracting update packages...'
    if (Test-Path $ExtractDir) { Remove-Item $ExtractDir -Recurse -Force }
    New-Item -ItemType Directory -Path $ExtractDir | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zips = Get-Content -Path $ZipListFile | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    foreach ($zf in $zips) {
        if (Test-Path $zf) {
            $arc = [System.IO.Compression.ZipFile]::OpenRead($zf)
            try {
                foreach ($entry in $arc.Entries) {
                    if ([string]::IsNullOrEmpty($entry.Name)) { continue }
                    $relEntry = $entry.FullName -replace '/','\'
                    $destFile = Join-Path $ExtractDir $relEntry
                    $destParent = Split-Path -Parent $destFile
                    if ($destParent -and -not (Test-Path $destParent)) {
                        New-Item -ItemType Directory -Path $destParent -Force | Out-Null
                    }
                    [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $destFile, $true)
                }
            }
            finally {
                $arc.Dispose()
            }
        }
    }
    $srcRoot = $ExtractDir
    $nestedExe = Get-ChildItem -Path $ExtractDir -Filter 'Ashbound.exe' -File | Select-Object -First 1
    if (-not $nestedExe) {
        $nestedDir = Get-ChildItem -Path $ExtractDir -Filter 'Ashbound_Data' -Directory -Recurse | Select-Object -First 1
        if ($nestedDir) { $srcRoot = $nestedDir.Parent.FullName }
    }
    if ($ManifestFile -and (Test-Path $ManifestFile)) {
        Log 'Verifying SHA-256 file integrity...'
        $mf = Get-Content -Path $ManifestFile -Raw | ConvertFrom-Json
        $hashLookup = @{}
        foreach ($fe in $mf.files) { $hashLookup[($fe.path -replace '\\','/').ToLowerInvariant()] = $fe.sha256.ToUpperInvariant() }
        $stagedFiles = Get-ChildItem -Path $srcRoot -Recurse -File | Where-Object { $_.Name -ne 'patch_delete_list.json' }
        foreach ($sf in $stagedFiles) {
            $rel = $sf.FullName.Substring($srcRoot.Length).TrimStart('\','/') -replace '\\','/'
            $key = $rel.ToLowerInvariant()
            if ($hashLookup.ContainsKey($key)) {
                $actualHash = (Get-FileHash -Path $sf.FullName -Algorithm SHA256).Hash.ToUpperInvariant()
                if ($actualHash -ne $hashLookup[$key]) {
                    throw ""Integrity verification failed for $rel""
                }
            }
        }
    }
    $delListPath = Join-Path $srcRoot 'patch_delete_list.json'
    if (Test-Path $delListPath) {
        $delObj = Get-Content -Path $delListPath -Raw | ConvertFrom-Json
        foreach ($dp in $delObj.deletedFiles) {
            if (-not [string]::IsNullOrWhiteSpace($dp) -and -not $dp.Contains('..')) {
                $targetDel = Join-Path $GameDir ($dp -replace '/','\')
                if (Test-Path $targetDel) { Remove-Item $targetDel -Force -ErrorAction SilentlyContinue }
            }
        }
        Remove-Item $delListPath -Force -ErrorAction SilentlyContinue
    }
    Log ""Installing files to $GameDir ...""
    robocopy ""$srcRoot"" ""$GameDir"" /E /IS /IT /R:6 /W:1 /NFL /NDL /NJH /NJS | Out-Null
    if ($LASTEXITCODE -ge 8) {
        throw ""File copy failed (robocopy exit code $LASTEXITCODE). Check folder write permissions.""
    }
    foreach ($zf in $zips) { Remove-Item $zf -Force -ErrorAction SilentlyContinue }
    Log 'Update installed! Relaunching Ashbound...'
    Start-Sleep -Milliseconds 500
    if (Test-Path $ExePath) { Start-Process -FilePath $ExePath -WorkingDirectory $GameDir }
}
catch {
    Log ""ERROR: $_""
    Write-Host ''
    Write-Host ""Update failed: $_"" -ForegroundColor Red
    Write-Host ""Log saved at: $logPath""
    Read-Host 'Press Enter to close'
}
";
            File.WriteAllText(scriptPath, psScript);

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Normal -File \"{scriptPath}\" -TargetPid {pid} -ZipListFile \"{zipListFile}\" -ManifestFile \"{manifestFilePath}\" -ExtractDir \"{extractDir}\" -GameDir \"{gameDir}\" -ExePath \"{exePath}\"",
                UseShellExecute = true
            };
            Process.Start(psi);
            Application.Quit();
            StartCoroutine(ForceKillSelfRoutine());
        }
        catch (Exception ex)
        {
            isBusy = false;
            SetState(UpdateState.Error, $"Update failed: {ex.Message}");
        }
    }

    private IEnumerator ForceKillSelfRoutine()
    {
        yield return null;
        Application.Quit();
        yield return new WaitForSecondsRealtime(0.25f);
        try { Process.GetCurrentProcess().Kill(); } catch { }
        Environment.Exit(0);
    }

    private static string GetInstallDirectory()
    {
        if (string.IsNullOrEmpty(Application.dataPath)) return Environment.CurrentDirectory;
        return Directory.GetParent(Application.dataPath)?.FullName ?? Environment.CurrentDirectory;
    }

    private static bool IsValidZipHeader(string filePath)
    {
        try
        {
            if (!File.Exists(filePath)) return false;
            FileInfo fi = new FileInfo(filePath);
            if (fi.Length < 22) return false;
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            int b0 = fs.ReadByte();
            int b1 = fs.ReadByte();
            return b0 == 0x50 && b1 == 0x4B; // 'PK'
        }
        catch { return false; }
    }

    private static bool FilesMatchSha256(string localPath, string expectedSha256, long expectedSize)
    {
        try
        {
            if (string.IsNullOrEmpty(expectedSha256) || !File.Exists(localPath)) return false;
            FileInfo fi = new FileInfo(localPath);
            if (expectedSize > 0 && fi.Length != expectedSize) return false;

            using var sha = SHA256.Create();
            using var fs = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] hash = sha.ComputeHash(fs);
            string hex = BitConverter.ToString(hash).Replace("-", "");
            return string.Equals(hex, expectedSha256, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static string FormatMb(long bytes)
    {
        double mb = bytes / (1024.0 * 1024.0);
        return mb < 1.0 ? $"{Math.Max(1, bytes / 1024L)} KB" : $"{mb:F1} MB";
    }

    private static async Task<string> FetchStringHttpClientAsync(string url)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ashbound-Game-Updater/2.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return await client.GetStringAsync(url);
        }
        catch { return null; }
    }

    private static async Task<bool> DownloadFileHttpClientAsync(string url, string destPath, Action<float, long> onProgress)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ashbound-Game-Updater/2.0");
            using var resp = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            if (!resp.IsSuccessStatusCode) return false;
            long total = resp.Content.Headers.ContentLength ?? -1L;
            using var src = await resp.Content.ReadAsStreamAsync();
            using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true);
            byte[] buf = new byte[65536];
            long readTotal = 0;
            int n;
            while ((n = await src.ReadAsync(buf, 0, buf.Length)) > 0)
            {
                await dst.WriteAsync(buf, 0, n);
                readTotal += n;
                float pct = total > 0 ? Mathf.Clamp01((float)readTotal / total) : 0.5f;
                onProgress?.Invoke(pct, readTotal);
            }
            return true;
        }
        catch { return false; }
    }

    private void SetState(UpdateState state, string message)
    {
        State = state;
        StatusMessage = message;
        OnStatusChanged?.Invoke();
    }

    private static string PickAssetUrl(GitHubAssetJson[] assets, string exactName)
    {
        if (assets == null || string.IsNullOrEmpty(exactName)) return null;
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] != null && string.Equals(assets[i].name, exactName, StringComparison.OrdinalIgnoreCase))
                return assets[i].browser_download_url;
        }
        return null;
    }

    private static string NormalizeVersion(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "0.0.0";
        raw = raw.Trim();
        if (raw.StartsWith("v", StringComparison.OrdinalIgnoreCase)) raw = raw.Substring(1);
        int dash = raw.IndexOf('-');
        if (dash >= 0) raw = raw.Substring(0, dash);
        return raw;
    }

    private static int CompareSemVer(string aStr, string bStr)
    {
        if (Version.TryParse(PadThree(aStr), out Version va) && Version.TryParse(PadThree(bStr), out Version vb))
            return va.CompareTo(vb);
        return string.Compare(aStr, bStr, StringComparison.OrdinalIgnoreCase);
    }

    private static string PadThree(string v)
    {
        string[] parts = v.Split('.');
        if (parts.Length == 1) return $"{parts[0]}.0.0";
        if (parts.Length == 2) return $"{parts[0]}.{parts[1]}.0";
        return v;
    }
}
