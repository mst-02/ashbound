using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ground-Unrolled Physical 3D Expedition Backpack for [TAB] / [I] Inventory:
/// - Kneels the Survivor down cleanly & tilts camera slightly onto the ground.
/// - Spreads Backpack_OpenGround_3D right in front of the player on terrain/deck.
/// - Displays 3D item miniatures from the player's actual Inventory slots atop the open tarp
///   while coordinating with UIManager's tactile slot/crafting tray.
/// </summary>
public class DiegeticBackpackController : MonoBehaviour
{
    public static DiegeticBackpackController Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isOpen;

    private bool isOpen = false;
    private GameObject groundPackObj;
    private Transform craftWorkMatRoot;
    private readonly List<GameObject> spawnedTarpItems = new List<GameObject>();
    private Vector3 targetDropWorldPos;
    private Vector3 startDropWorldPos;
    private float dropAnimElapsed = 1f;
    private const float DropAnimDuration = 0.28f;

    public static DiegeticBackpackController GetOrCreate()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<DiegeticBackpackController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("DiegeticBackpackController");
        Instance = go.AddComponent<DiegeticBackpackController>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying) Destroy(this);
            else DestroyImmediate(this);
            return;
        }
        Instance = this;
        Inventory.OnInventoryUpdated += HandleInventoryChanged;
    }

    private void OnDestroy()
    {
        Inventory.OnInventoryUpdated -= HandleInventoryChanged;
        if (Instance == this) Instance = null;
    }

    private void HandleInventoryChanged()
    {
        if (isOpen) PopulateItemsOnTarp();
    }

    public static void OpenBackpack(GameObject playerObj = null)
    {
        GetOrCreate().ShowOnGround(playerObj);
    }

    public static void CloseBackpack()
    {
        if (Instance != null) Instance.HideFromGround();
    }

    public void ShowOnGround(GameObject playerObj = null)
    {
        if (DiegeticStoryBoardReader.IsOpen) DiegeticStoryBoardReader.CloseBoard();
        if (DiegeticBookController.IsOpen) DiegeticBookController.Instance?.CloseBook();

        if (playerObj == null) playerObj = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        if (playerObj == null) return;

        Transform pt = playerObj.transform;
        Vector3 forwardFlat = new Vector3(pt.forward.x, 0f, pt.forward.z).normalized;
        if (forwardFlat.sqrMagnitude < 0.01f) forwardFlat = Vector3.forward;

        Vector3 targetSpot = pt.position + forwardFlat * 1.15f;
        if (Physics.Raycast(new Vector3(targetSpot.x, pt.position.y + 3f, targetSpot.z), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
        {
            targetSpot.y = hit.point.y + 0.01f;
        }
        else
        {
            targetSpot.y = pt.position.y - 0.98f;
        }

        EnsureGroundPackMesh();
        groundPackObj.SetActive(true);
        targetDropWorldPos = targetSpot;
        startDropWorldPos = pt.position + Vector3.up * 1.15f - forwardFlat * 0.22f;
        groundPackObj.transform.rotation = Quaternion.LookRotation(forwardFlat, Vector3.up);
        if (Application.isPlaying)
        {
            dropAnimElapsed = 0f;
            groundPackObj.transform.position = startDropWorldPos;
            groundPackObj.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
        }
        else
        {
            dropAnimElapsed = DropAnimDuration;
            groundPackObj.transform.position = targetSpot;
            groundPackObj.transform.localScale = Vector3.one * 1.32f;
        }

        isOpen = true;
        PopulateItemsOnTarp();
        if (Application.isPlaying) AshboundAudioManager.PlayBackpackSound(true);

        PlayerMovement pm = playerObj.GetComponent<PlayerMovement>();
        if (pm != null)
        {
            pm.SetDiegeticKneel(true, 34f);
        }
    }

    private void Update()
    {
        if (!isOpen || groundPackObj == null || !groundPackObj.activeSelf) return;
        if (dropAnimElapsed < DropAnimDuration)
        {
            dropAnimElapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dropAnimElapsed / DropAnimDuration));
            float arc = Mathf.Sin(t * Mathf.PI) * 0.14f;
            groundPackObj.transform.position = Vector3.Lerp(startDropWorldPos, targetDropWorldPos, t) + Vector3.up * arc;
            groundPackObj.transform.localScale = Vector3.Lerp(new Vector3(0.45f, 0.35f, 0.45f), Vector3.one * 1.32f, t);
        }
    }

    public void HideFromGround()
    {
        if (isOpen && Application.isPlaying) AshboundAudioManager.PlayBackpackSound(false);
        isOpen = false;
        ClearTarpItems();
        if (groundPackObj != null) groundPackObj.SetActive(false);

        GameObject playerObj = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        PlayerMovement pm = playerObj != null ? playerObj.GetComponent<PlayerMovement>() : null;
        if (pm != null)
        {
            pm.SetDiegeticKneel(false);
        }
    }

    private void EnsureGroundPackMesh()
    {
        if (groundPackObj != null) return;

        GameObject pref = AshboundAssetRegistry.GetPrefab("Backpack_OpenGround_3D");
        if (pref != null)
        {
            groundPackObj = Instantiate(pref);
            groundPackObj.name = "Backpack_Opened_OnGround";
            groundPackObj.transform.localScale = Vector3.one * 1.32f;
        }
        else
        {
            groundPackObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            groundPackObj.name = "Backpack_Opened_OnGround";
            groundPackObj.transform.localScale = new Vector3(1.25f, 0.04f, 0.95f);
            groundPackObj.GetComponent<Renderer>().material.color = new Color(0.24f, 0.28f, 0.20f);
        }

        foreach (Collider c in groundPackObj.GetComponentsInChildren<Collider>(true))
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }

        // Subtle warm overhead lantern light so ground pack contents stay clear without neon blowout
        GameObject lGo = new GameObject("BackpackLight");
        lGo.transform.SetParent(groundPackObj.transform, false);
        lGo.transform.localPosition = new Vector3(0f, 0.72f, -0.12f);
        Light l = lGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.85f, 0.62f);
        l.intensity = 0.65f;
        l.range = 2.4f;

        // Visible Green-Hell-style Leather Craft Work-Mat beside the backpack flap
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material leatherMat = new Material(s) { color = new Color(0.42f, 0.27f, 0.16f) };
        Material trimMat = new Material(s) { color = new Color(0.24f, 0.16f, 0.10f) };
        Material woodToolMat = new Material(s) { color = new Color(0.54f, 0.39f, 0.22f) };
        Material twineMat = new Material(s) { color = new Color(0.76f, 0.68f, 0.50f) };

        GameObject matRoot = new GameObject("CraftWorkMat");
        matRoot.transform.SetParent(groundPackObj.transform, false);
        matRoot.transform.localPosition = new Vector3(0.46f, 0.014f, 0.02f);
        matRoot.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        craftWorkMatRoot = matRoot.transform;

        CreatePackPrim(craftWorkMatRoot, "MatBase", PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.016f, 0.36f), leatherMat);
        CreatePackPrim(craftWorkMatRoot, "MatRollEdge", PrimitiveType.Cylinder, new Vector3(0.16f, 0.012f, 0f), new Vector3(0.032f, 0.18f, 0.032f), trimMat)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreatePackPrim(craftWorkMatRoot, "CraftCordCoil", PrimitiveType.Cylinder, new Vector3(-0.08f, 0.018f, -0.09f), new Vector3(0.08f, 0.012f, 0.08f), twineMat);
        CreatePackPrim(craftWorkMatRoot, "CraftWhittlingStick", PrimitiveType.Cylinder, new Vector3(0.04f, 0.020f, 0.06f), new Vector3(0.024f, 0.09f, 0.024f), woodToolMat)
            .transform.localRotation = Quaternion.Euler(90f, 34f, 0f);
    }

    private static GameObject CreatePackPrim(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        Collider c = g.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
        Renderer r = g.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return g;
    }

    private void PopulateItemsOnTarp()
    {
        ClearTarpItems();
        if (groundPackObj == null) return;

        // Place up to 10 distinct carried item stacks visually across the open backpack mat
        var seen = new HashSet<string>();
        var itemsToShow = new List<ItemData>();

        if (Inventory.Instance != null)
        {
            if (Inventory.Instance.Slots != null)
            {
                foreach (var slot in Inventory.Instance.Slots)
                {
                    if (slot != null && slot.item != null && slot.quantity > 0 && seen.Add(slot.item.itemId))
                        itemsToShow.Add(slot.item);
                }
            }
            if (Inventory.Instance.hotbarSlots != null)
            {
                foreach (var slot in Inventory.Instance.hotbarSlots)
                {
                    if (slot != null && slot.item != null && slot.quantity > 0 && seen.Add(slot.item.itemId))
                        itemsToShow.Add(slot.item);
                }
            }
        }
        else if (!Application.isPlaying)
        {
            // Preview starter gear items when inspected in EditMode QA
            string[] previewIds = { "stone_axe", "lighter", "wood", "stone", "wild_berries", "cooked_poultry", "rope", "torch" };
            foreach (string id in previewIds)
            {
                ItemData it = AshboundAssetRegistry.GetItem(id);
                if (it != null) itemsToShow.Add(it);
            }
        }

        int maxShown = Mathf.Min(itemsToShow.Count, 10);
        for (int i = 0; i < maxShown; i++)
        {
            ItemData item = itemsToShow[i];
            if (item.worldDropPrefab == null) continue;

            int col = i % 5;
            int row = i / 5;
            Vector3 localPos = new Vector3(-0.24f + col * 0.11f, 0.045f, -0.11f + row * 0.17f);

            GameObject prop = Instantiate(item.worldDropPrefab, groundPackObj.transform);
            prop.name = $"PackProp_{item.itemId}";
            prop.transform.localPosition = localPos;
            prop.transform.localRotation = Quaternion.Euler(0f, i * 28f, 0f);
            prop.transform.localScale = Vector3.one * 0.28f;

            foreach (Collider c in prop.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            var bob = prop.GetComponent<DropBobAnimation>();
            if (bob != null)
            {
                if (Application.isPlaying) Destroy(bob);
                else DestroyImmediate(bob);
            }
            var wp = prop.GetComponent<WorldPickup>();
            if (wp != null)
            {
                if (Application.isPlaying) Destroy(wp);
                else DestroyImmediate(wp);
            }
            spawnedTarpItems.Add(prop);
        }
    }

    private void ClearTarpItems()
    {
        for (int i = 0; i < spawnedTarpItems.Count; i++)
        {
            if (spawnedTarpItems[i] == null) continue;
            if (Application.isPlaying) Destroy(spawnedTarpItems[i]);
            else DestroyImmediate(spawnedTarpItems[i]);
        }
        spawnedTarpItems.Clear();
    }
}
