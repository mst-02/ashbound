using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative shared world state synced to all connected clients (1-4 players):
/// - Day & time-of-day cycle
/// - Sacred Campfire fuel, level, and burning status
/// - Co-op sleep votes & connected player count
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkWorldState : NetworkBehaviour
{
    public static NetworkWorldState Instance { get; private set; }

    public NetworkVariable<int> SyncedDay = new NetworkVariable<int>(1);
    public NetworkVariable<float> SyncedCycleTime = new NetworkVariable<float>(0f);
    public NetworkVariable<int> SyncedPhase = new NetworkVariable<int>(0);

    public NetworkVariable<float> SyncedCampfireFuel = new NetworkVariable<float>(70f);
    public NetworkVariable<float> SyncedCampfireMaxFuel = new NetworkVariable<float>(100f);
    public NetworkVariable<int> SyncedCampfireLevel = new NetworkVariable<int>(1);
    public NetworkVariable<bool> SyncedCampfireBurning = new NetworkVariable<bool>(true);

    public NetworkVariable<int> SyncedSleepingPlayers = new NetworkVariable<int>(0);

    private readonly HashSet<ulong> sleepingClientIds = new HashSet<ulong>();
    private float syncTimer = 0f;

    public override void OnNetworkSpawn()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (!IsServer)
        {
            ApplySnapshotToLocalSystems();
        }
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager != null)
        {
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (NetworkManager != null && IsServer)
        {
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        }
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        if (!IsServer) return;
        if (sleepingClientIds.Remove(clientId))
        {
            SyncedSleepingPlayers.Value = sleepingClientIds.Count;
            EvaluateUnanimousSleep();
        }
    }

    void Update()
    {
        if (!IsSpawned) return;

        if (IsServer)
        {
            syncTimer += Time.deltaTime;
            if (syncTimer >= 0.2f)
            {
                syncTimer = 0f;
                PushAuthoritySnapshot();
            }
        }
        else
        {
            ApplySnapshotToLocalSystems();
        }
    }

    private void PushAuthoritySnapshot()
    {
        if (DayNightCycle.Instance != null)
        {
            SyncedDay.Value = DayNightCycle.Instance.currentDay;
            SyncedCycleTime.Value = DayNightCycle.Instance.CurrentTimeInCycle;
            SyncedPhase.Value = (int)DayNightCycle.Instance.CurrentPhase;
        }

        if (Campfire.Instance != null)
        {
            SyncedCampfireFuel.Value = Campfire.Instance.currentFuel;
            SyncedCampfireMaxFuel.Value = Campfire.Instance.maxFuel;
            SyncedCampfireLevel.Value = Campfire.Instance.currentLevel;
            SyncedCampfireBurning.Value = Campfire.Instance.isBurning;
        }
    }

    private void ApplySnapshotToLocalSystems()
    {
        if (DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.ApplyNetworkState(
                SyncedDay.Value,
                SyncedCycleTime.Value,
                (TimePhase)SyncedPhase.Value
            );
        }

        if (Campfire.Instance != null)
        {
            Campfire.Instance.ApplyNetworkState(
                SyncedCampfireFuel.Value,
                SyncedCampfireMaxFuel.Value,
                SyncedCampfireLevel.Value,
                SyncedCampfireBurning.Value
            );
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestAddFuelServerRpc(float amount)
    {
        if (!IsServer || Campfire.Instance == null) return;
        Campfire.Instance.AddFuel(Mathf.Clamp(amount, 0f, 100f));
        PushAuthoritySnapshot();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestCampfireUpgradeServerRpc()
    {
        if (!IsServer || Campfire.Instance == null) return;
        Campfire.Instance.ApplyAuthorityUpgrade();
        PushAuthoritySnapshot();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void ToggleSleepVoteServerRpc(ulong clientId, bool wantsSleep)
    {
        if (!IsServer) return;

        if (wantsSleep) sleepingClientIds.Add(clientId);
        else sleepingClientIds.Remove(clientId);

        SyncedSleepingPlayers.Value = sleepingClientIds.Count;
        EvaluateUnanimousSleep();
    }

    private void EvaluateUnanimousSleep()
    {
        if (!IsServer || NetworkManager == null) return;
        int totalConnected = Mathf.Max(1, NetworkManager.ConnectedClientsList.Count);
        if (sleepingClientIds.Count >= totalConnected)
        {
            sleepingClientIds.Clear();
            SyncedSleepingPlayers.Value = 0;

            if (DayNightCycle.Instance != null && DayNightCycle.Instance.CanSleepNow)
            {
                DayNightCycle.Instance.AdvanceToMorning();
                PushAuthoritySnapshot();
                NotifyMorningSleptClientRpc();
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    private void NotifyMorningSleptClientRpc()
    {
        DayNightCycle.NotifyMorningSlept();
    }
}
