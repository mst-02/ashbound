using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Per-player network synchronization for Ashbound (1-4 players):
/// - Isolates local camera, audio listener, and input scripts strictly to the owning client.
/// - Smoothly interpolates remote players' transforms without jitter under high Ping.
/// - Syncs vitals (Health, LifeState) and held item ID for teammate visibility.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkPlayerSync : NetworkBehaviour
{
    [Header("Smooth Interpolation")]
    public float positionLerpRate = 16f;
    public float rotationLerpRate = 18f;
    public float sendInterval = 0.05f; // 20 Hz updates

    public NetworkVariable<Vector3> NetPosition = new NetworkVariable<Vector3>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> NetYaw = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> NetHealth = new NetworkVariable<float>(
        100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetLifeState = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<FixedString64Bytes> NetHeldItemId = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetAppearanceCode = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private float sendTimer = 0f;
    private PlayerStats playerStats;
    private PlayerCharacterCustomizer characterCustomizer;
    private PlayerMovement playerMovement;
    private PlayerCombat playerCombat;
    private PlayerInteraction playerInteraction;
    private MouseLook mouseLook;
    private Camera playerCamera;
    private AudioListener audioListener;
    private CharacterController characterController;

    void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        playerStats = GetComponent<PlayerStats>();
        characterCustomizer = GetComponent<PlayerCharacterCustomizer>();
        if (characterCustomizer == null) characterCustomizer = gameObject.AddComponent<PlayerCharacterCustomizer>();
        playerMovement = GetComponent<PlayerMovement>();
        playerCombat = GetComponent<PlayerCombat>();
        playerInteraction = GetComponent<PlayerInteraction>();
        mouseLook = GetComponentInChildren<MouseLook>(true);
        playerCamera = GetComponentInChildren<Camera>(true);
        audioListener = GetComponentInChildren<AudioListener>(true);
        characterController = GetComponent<CharacterController>();
    }

    public override void OnNetworkSpawn()
    {
        CacheComponents();

        if (IsOwner)
        {
            if (playerStats != null) playerStats.RegisterAsLocalPlayer();
            SetLocalControlActive(true);
            NetPosition.Value = transform.position;
            NetYaw.Value = transform.eulerAngles.y;
        }
        else
        {
            SetLocalControlActive(false);
            transform.position = NetPosition.Value;
            transform.rotation = Quaternion.Euler(0f, NetYaw.Value, 0f);
        }
    }

    private void SetLocalControlActive(bool isLocal)
    {
        if (playerCamera != null) playerCamera.enabled = isLocal;
        if (audioListener != null) audioListener.enabled = isLocal;
        if (mouseLook != null) mouseLook.enabled = isLocal;
        if (playerMovement != null) playerMovement.enabled = isLocal;
        if (playerCombat != null) playerCombat.enabled = isLocal;
        if (playerInteraction != null) playerInteraction.enabled = isLocal;

        if (!isLocal && characterController != null)
        {
            // Remote player movement is driven by smooth snapshot interpolation
            characterController.enabled = false;
        }
    }

    void Update()
    {
        if (!IsSpawned) return;

        if (IsOwner)
        {
            sendTimer += Time.deltaTime;
            if (sendTimer >= sendInterval)
            {
                sendTimer = 0f;
                NetPosition.Value = transform.position;
                NetYaw.Value = transform.eulerAngles.y;

                if (playerStats != null)
                {
                    NetHealth.Value = playerStats.currentHealth;
                    NetLifeState.Value = (int)playerStats.lifeState;
                }

                if (Inventory.Instance != null)
                {
                    var held = Inventory.Instance.GetActiveHotbarItem();
                    NetHeldItemId.Value = held != null && !string.IsNullOrEmpty(held.itemId)
                        ? new FixedString64Bytes(held.itemId)
                        : default;
                }
                if (characterCustomizer != null)
                {
                    NetAppearanceCode.Value = characterCustomizer.PackNetworkAppearance();
                }
            }
        }
        else
        {
            // Smooth remote interpolation
            float dist = Vector3.Distance(transform.position, NetPosition.Value);
            if (dist > 12f)
            {
                transform.position = NetPosition.Value;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, NetPosition.Value, Time.deltaTime * positionLerpRate);
            }

            Quaternion targetRot = Quaternion.Euler(0f, NetYaw.Value, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationLerpRate);

            if (playerStats != null)
            {
                playerStats.currentHealth = NetHealth.Value;
                playerStats.lifeState = (PlayerLifeState)NetLifeState.Value;
            }
            if (characterCustomizer != null)
            {
                characterCustomizer.ApplyNetworkAppearance(NetAppearanceCode.Value, NetHeldItemId.Value.ToString());
            }
        }
    }
}
