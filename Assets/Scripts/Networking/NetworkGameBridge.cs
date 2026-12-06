using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>
/// Central multiplayer & offline-bridge controller for Ashbound (1-4 Players).
/// - Works seamlessly offline (Solo) or online (LAN Host/Client & Unity Multiplayer Services Relay).
/// - Enforces max 4 players per session.
/// - Measures live RTT Ping (ms) and exposes events + optional compact HUD pill.
/// </summary>
public class NetworkGameBridge : MonoBehaviour
{
    public const int MaxPlayers = 4;

    public static NetworkGameBridge Instance { get; private set; }

    public static bool IsOnlineSession =>
        NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

    public static bool IsAuthority =>
        !IsOnlineSession || (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer);

    /// <summary>
    /// Returns true in offline Solo mode, or when this GameObject belongs to the local NetworkObject owner.
    /// </summary>
    public static bool IsLocalOwner(GameObject target)
    {
        if (!IsOnlineSession) return true;
        if (target == null) return false;
        NetworkObject netObj = target.GetComponentInParent<NetworkObject>();
        return netObj == null || netObj.IsOwner;
    }

    [Header("Connection Settings")]
    public string defaultAddress = "127.0.0.1";
    public ushort defaultPort = 7777;
    public bool showPingOverlayInOnline = true;

    [Header("Runtime Telemetry (Read Only)")]
    [SerializeField] private int currentPingMs = 0;
    [SerializeField] private string currentJoinCode = "";
    [SerializeField] private string connectionStatus = "Offline (Solo)";

    public int CurrentPingMs => currentPingMs;
    public string CurrentJoinCode => currentJoinCode;
    public string ConnectionStatus => connectionStatus;

    public static event Action<int> OnPingUpdated;
    public static event Action<string> OnStatusChanged;
    public static event Action<string> OnErrorOccurred;

    private ISession activeSession;
    private float pingSampleTimer = 0f;
    private float smoothedPing = 0f;
    private GUIStyle pingBadgeStyle;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        UpdatePingTelemetry();
    }

    private void UpdatePingTelemetry()
    {
        if (!IsOnlineSession || NetworkManager.Singleton == null)
        {
            if (currentPingMs != 0)
            {
                currentPingMs = 0;
                smoothedPing = 0f;
                OnPingUpdated?.Invoke(0);
            }
            return;
        }

        pingSampleTimer += Time.unscaledDeltaTime;
        if (pingSampleTimer < 0.5f) return;
        pingSampleTimer = 0f;

        if (NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsClient)
        {
            currentPingMs = 0;
            OnPingUpdated?.Invoke(0);
            return;
        }

        if (NetworkManager.Singleton.IsHost)
        {
            // Host has 0ms self-ping; report 0ms cleanly
            currentPingMs = 0;
            OnPingUpdated?.Invoke(0);
            return;
        }

        var transport = NetworkManager.Singleton.NetworkConfig != null
            ? NetworkManager.Singleton.NetworkConfig.NetworkTransport
            : null;
        if (transport == null) return;

        ulong rtt = transport.GetCurrentRtt(NetworkManager.ServerClientId);
        smoothedPing = smoothedPing <= 0.01f ? rtt : Mathf.Lerp(smoothedPing, rtt, 0.35f);
        currentPingMs = Mathf.Clamp(Mathf.RoundToInt(smoothedPing), 0, 9999);
        OnPingUpdated?.Invoke(currentPingMs);
    }

    /// <summary>
    /// Returns the RTT Ping in ms for a specific connected client (Host authority usage).
    /// </summary>
    public int GetClientPingMs(ulong clientId)
    {
        if (!IsOnlineSession || NetworkManager.Singleton == null) return 0;
        if (clientId == NetworkManager.ServerClientId) return 0;
        var transport = NetworkManager.Singleton.NetworkConfig?.NetworkTransport;
        if (transport == null) return 0;
        return (int)transport.GetCurrentRtt(clientId);
    }

    public void StartSoloOffline()
    {
        ShutdownNetworkSyncOnly();
        SetStatus("Offline (Solo)");
    }

    public bool StartLanHost(ushort port = 0)
    {
        if (!EnsureNetworkManager()) return false;
        ushort targetPort = port > 0 ? port : defaultPort;

        ConfigureConnectionApproval();

        var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (utp != null)
        {
            utp.SetConnectionData("0.0.0.0", targetPort);
        }

        bool ok = NetworkManager.Singleton.StartHost();
        if (ok)
        {
            currentJoinCode = $"LAN:{targetPort}";
            SetStatus($"Hosting LAN ({targetPort}) - 1/{MaxPlayers}");
        }
        else
        {
            NotifyError("Failed to start LAN Host.");
        }
        return ok;
    }

    public bool JoinLanClient(string address = null, ushort port = 0)
    {
        if (!EnsureNetworkManager()) return false;
        string ip = string.IsNullOrWhiteSpace(address) ? defaultAddress : address.Trim();
        ushort targetPort = port > 0 ? port : defaultPort;

        var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (utp != null)
        {
            utp.SetConnectionData(ip, targetPort);
        }

        bool ok = NetworkManager.Singleton.StartClient();
        if (ok)
        {
            SetStatus($"Connecting to {ip}:{targetPort}...");
        }
        else
        {
            NotifyError($"Failed to connect to {ip}:{targetPort}.");
        }
        return ok;
    }

    public async Task<string> HostRelaySessionAsync(string sessionName = "Ashbound Survival")
    {
        try
        {
            if (!await EnsureUnityServicesSignedInAsync()) return null;
            EnsureNetworkManager();
            ConfigureConnectionApproval();

            var options = new SessionOptions
            {
                Name = string.IsNullOrWhiteSpace(sessionName) ? "Ashbound Survival" : sessionName,
                MaxPlayers = MaxPlayers
            }.WithRelayNetwork();

            activeSession = await MultiplayerService.Instance.CreateSessionAsync(options);
            currentJoinCode = activeSession.Code ?? "";
            SetStatus($"Online Host | Code: {currentJoinCode}");
            return currentJoinCode;
        }
        catch (Exception ex)
        {
            NotifyError($"Could not host online session: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> JoinRelaySessionByCodeAsync(string joinCode)
    {
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            NotifyError("Please enter a valid room code.");
            return false;
        }

        try
        {
            if (!await EnsureUnityServicesSignedInAsync()) return false;
            EnsureNetworkManager();

            activeSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode.Trim().ToUpperInvariant());
            currentJoinCode = activeSession.Code ?? joinCode.Trim().ToUpperInvariant();
            SetStatus($"Joined Room {currentJoinCode}");
            return true;
        }
        catch (Exception ex)
        {
            NotifyError($"Could not join room '{joinCode}': {ex.Message}");
            return false;
        }
    }

    public async Task LeaveSessionAsync()
    {
        if (activeSession != null)
        {
            try
            {
                await activeSession.LeaveAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NetworkGameBridge] LeaveAsync warning: {ex.Message}");
            }
            activeSession = null;
        }

        ShutdownNetworkSyncOnly();
        currentJoinCode = "";
        SetStatus("Offline (Solo)");
    }

    private void ShutdownNetworkSyncOnly()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }
    }

    private async Task<bool> EnsureUnityServicesSignedInAsync()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            return true;
        }
        catch (Exception ex)
        {
            NotifyError($"Unity Services not configured or offline: {ex.Message}");
            return false;
        }
    }

    private bool EnsureNetworkManager()
    {
        if (NetworkManager.Singleton != null) return true;

        GameObject nmGo = new GameObject("NetworkManager");
        var nm = nmGo.AddComponent<NetworkManager>();
        nmGo.AddComponent<UnityTransport>();
        nm.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = nmGo.GetComponent<UnityTransport>()
        };
        return true;
    }

    private void ConfigureConnectionApproval()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.ConnectionApprovalCallback = HandleConnectionApproval;
    }

    private void HandleConnectionApproval(
        NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        int currentCount = NetworkManager.Singleton != null
            ? NetworkManager.Singleton.ConnectedClientsIds.Count
            : 0;

        if (currentCount >= MaxPlayers)
        {
            response.Approved = false;
            response.Reason = $"Room full (max {MaxPlayers} players).";
            return;
        }

        response.Approved = true;
        response.CreatePlayerObject = true;
        response.Pending = false;
    }

    private void SetStatus(string status)
    {
        connectionStatus = status;
        Debug.Log($"[NetworkGameBridge] {status}");
        OnStatusChanged?.Invoke(status);
    }

    private void NotifyError(string error)
    {
        Debug.LogWarning($"[NetworkGameBridge] {error}");
        OnErrorOccurred?.Invoke(error);
    }

    void OnGUI()
    {
        if (!showPingOverlayInOnline || !IsOnlineSession) return;

        if (pingBadgeStyle == null)
        {
            pingBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        Color prev = GUI.color;
        GUI.color = currentPingMs < 80 ? new Color(0.55f, 1f, 0.65f, 0.9f)
            : currentPingMs < 160 ? new Color(1f, 0.85f, 0.4f, 0.9f)
            : new Color(1f, 0.45f, 0.45f, 0.9f);

        int playerCount = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 1;
        string label = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost
            ? $"HOST | {playerCount}/{MaxPlayers} | 0 ms"
            : $"PING: {currentPingMs} ms";

        GUI.Box(new Rect(Screen.width - 175f, 12f, 163f, 26f), label, pingBadgeStyle);
        GUI.color = prev;
    }
}
