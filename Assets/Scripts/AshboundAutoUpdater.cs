using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

/// <summary>
/// Runtime GitHub Auto-Updater for Ashbound:
/// - Checks GitHub Releases API (with fallback to raw version.json on main) on Main Menu launch.
/// - Compares semantic version against Application.version cleanly.
/// - Streams Ashbound_Standalone_Win64.zip with live progress, writes a self-applying PowerShell updater,
///   exits Ashbound.exe, mirrors updated files preserving player saves, and relaunches cleanly.
/// </summary>
public class AshboundAutoUpdater : MonoBehaviour
{
    public const string GitHubOwner = "mst-02";
    public const string GitHubRepo = "ashbound";
    public const string ReleasesApiUrl = "https://api.github.com/repos/mst-02/ashbound/releases/latest";
    public const string RawVersionFallbackUrl = "https://raw.githubusercontent.com/mst-02/ashbound/main/version.json";
    public const string ReleasesPageUrl = "https://github.com/mst-02/ashbound/releases/latest";
    public const string ExpectedZipAssetName = "Ashbound_Standalone_Win64.zip";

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

    public event Action OnStatusChanged;

    private bool isBusy = false;

    [Serializable]
    private class GitHubReleaseJson
    {
        public string tag_name;
        public string name;
        public string body;
        public string html_url;
        public GitHubAssetJson[] assets;
    }

    [Serializable]
    private class GitHubAssetJson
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
        public string notes;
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
            Application.OpenURL(string.IsNullOrEmpty(DownloadUrl) ? ReleasesPageUrl : ReleasesPageUrl);
            SetState(UpdateState.UpdateAvailable, $"Opened GitHub Release v{RemoteVersion} (Editor mode).");
            return;
        }

        if (string.IsNullOrEmpty(DownloadUrl))
        {
            Application.OpenURL(ReleasesPageUrl);
            return;
        }
        StartCoroutine(DownloadAndApplyRoutine());
    }

    private IEnumerator CheckUpdatesRoutine()
    {
        isBusy = true;
        SetState(UpdateState.Checking, $"Checking updates (v{LocalVersion})...");

        bool resolved = false;

        // 1. Primary: Official GitHub Releases REST API (UnityWebRequest, then .NET HttpClient fallback)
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
            try
            {
                GitHubReleaseJson rel = JsonUtility.FromJson<GitHubReleaseJson>(releaseJson);
                if (rel != null && !string.IsNullOrEmpty(rel.tag_name))
                {
                    RemoteVersion = NormalizeVersion(rel.tag_name);
                    ReleaseNotes = rel.body ?? "";
                    DownloadUrl = PickAssetUrl(rel.assets) ?? "";
                    resolved = true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AshboundAutoUpdater] Release JSON parse failed: {ex.Message}");
            }
        }

        // 2. Fallback: Raw version.json on main branch (no API rate limit!)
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
                        resolved = true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AshboundAutoUpdater] Fallback manifest parse failed: {ex.Message}");
                }
            }
        }

        isBusy = false;

        if (!resolved || string.IsNullOrEmpty(RemoteVersion))
        {
            SetState(UpdateState.UpToDate, $"v{LocalVersion} (Offline / Up to date)");
            yield break;
        }

        int cmp = CompareSemVer(RemoteVersion, NormalizeVersion(LocalVersion));
        if (cmp > 0)
        {
            SetState(UpdateState.UpdateAvailable, $"Update v{RemoteVersion} available!");
        }
        else
        {
            SetState(UpdateState.UpToDate, $"Up to date (v{LocalVersion})");
        }
    }

    private IEnumerator DownloadAndApplyRoutine()
    {
        isBusy = true;
        DownloadProgress = 0f;
        SetState(UpdateState.Downloading, $"Downloading v{RemoteVersion} (0%)...");

        string updateDir = Path.Combine(Path.GetTempPath(), "AshboundUpdater");
        try
        {
            if (Directory.Exists(updateDir)) Directory.Delete(updateDir, true);
            Directory.CreateDirectory(updateDir);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AshboundAutoUpdater] Temp cleanup warning: {ex.Message}");
            Directory.CreateDirectory(updateDir);
        }

        string zipPath = Path.Combine(updateDir, "update.zip");
        bool downloadedOk = false;
        string lastErr = "";
        using (UnityWebRequest dl = UnityWebRequest.Get(DownloadUrl))
        {
            dl.SetRequestHeader("User-Agent", "Ashbound-Game-Updater");
            dl.downloadHandler = new DownloadHandlerFile(zipPath) { removeFileOnAbort = true };
            dl.timeout = 0;

            var op = dl.SendWebRequest();
            while (!op.isDone)
            {
                DownloadProgress = Mathf.Clamp01(dl.downloadProgress);
                int pct = Mathf.RoundToInt(DownloadProgress * 100f);
                long mb = (long)(dl.downloadedBytes / (1024UL * 1024UL));
                SetState(UpdateState.Downloading, $"Downloading v{RemoteVersion}... {pct}% ({mb} MB)");
                yield return null;
            }

            if (dl.result == UnityWebRequest.Result.Success && File.Exists(zipPath))
            {
                downloadedOk = true;
            }
            else
            {
                lastErr = dl.error;
            }
        }

        if (!downloadedOk)
        {
            // Fallback to .NET HttpClient (uses Windows OS trust store cleanly)
            float fallbackPct = 0f;
            long fallbackMb = 0;
            Task<bool> dlTask = DownloadFileHttpClientAsync(DownloadUrl, zipPath, (p, mb) => { fallbackPct = p; fallbackMb = mb; });
            while (!dlTask.IsCompleted)
            {
                DownloadProgress = fallbackPct;
                SetState(UpdateState.Downloading, $"Downloading v{RemoteVersion}... {Mathf.RoundToInt(fallbackPct * 100f)}% ({fallbackMb} MB)");
                yield return null;
            }
            downloadedOk = dlTask.Result && File.Exists(zipPath);
        }

        if (!downloadedOk)
        {
            isBusy = false;
            SetState(UpdateState.Error, $"Download failed: {lastErr}");
            yield break;
        }

        FileInfo fi = new FileInfo(zipPath);
        if (fi.Length < 1024 * 1024)
        {
            isBusy = false;
            SetState(UpdateState.Error, "Downloaded update archive is invalid.");
            yield break;
        }

        SetState(UpdateState.Applying, "Applying update & restarting...");
        yield return null;

        try
        {
            string gameDir = Directory.GetParent(Application.dataPath)?.FullName ?? Environment.CurrentDirectory;
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? Path.Combine(gameDir, "Ashbound.exe");
            int pid = Process.GetCurrentProcess().Id;
            string extractDir = Path.Combine(updateDir, "extracted");
            string scriptPath = Path.Combine(updateDir, "apply_update.ps1");

            string psScript =
$@"param([int]$TargetPid, [string]$ZipFile, [string]$ExtractDir, [string]$GameDir, [string]$ExePath)
$ErrorActionPreference = 'Stop'
Wait-Process -Id $TargetPid -Timeout 30 -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 600
if (Test-Path $ExtractDir) {{ Remove-Item $ExtractDir -Recurse -Force }}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory($ZipFile, $ExtractDir)
$srcRoot = $ExtractDir
$nestedExe = Get-ChildItem -Path $ExtractDir -Filter 'Ashbound.exe' -Recurse -File | Select-Object -First 1
if ($nestedExe) {{ $srcRoot = $nestedExe.Directory.FullName }}
robocopy ""$srcRoot"" ""$GameDir"" /E /IS /IT /R:5 /W:1 /NFL /NDL /NJH /NJS | Out-Null
Remove-Item $ZipFile -Force -ErrorAction SilentlyContinue
if (Test-Path $ExePath) {{ Start-Process -FilePath $ExePath -WorkingDirectory $GameDir }}
";
            File.WriteAllText(scriptPath, psScript);

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\" -TargetPid {pid} -ZipFile \"{zipPath}\" -ExtractDir \"{extractDir}\" -GameDir \"{gameDir}\" -ExePath \"{exePath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);
            Application.Quit();
        }
        catch (Exception ex)
        {
            isBusy = false;
            SetState(UpdateState.Error, $"Update failed: {ex.Message}");
        }
    }

    private static async Task<string> FetchStringHttpClientAsync(string url)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ashbound-Game-Updater/1.0");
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
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ashbound-Game-Updater/1.0");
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
                onProgress?.Invoke(pct, readTotal / (1024L * 1024L));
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

    private static string PickAssetUrl(GitHubAssetJson[] assets)
    {
        if (assets == null) return null;
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] != null && string.Equals(assets[i].name, ExpectedZipAssetName, StringComparison.OrdinalIgnoreCase))
                return assets[i].browser_download_url;
        }
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] != null && assets[i].name != null && assets[i].name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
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
