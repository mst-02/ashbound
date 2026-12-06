using UnityEngine;

/// <summary>
/// Interactive shipwreck supply chest washed ashore beside the broken boat hull.
/// Opens its hinged wooden lid on [E], grants Sailor's Lighter #1, and opens the Survival Note.
/// </summary>
public class WreckChestInteractable : MonoBehaviour, IInteractable
{
    public bool isOpened = false;
    [TextArea(3, 6)]
    public string noteMessage = "Day 1 — Washed ashore beside the wrecked bow.\n\nTake this Lighter, chop 2 logs, and build a Campfire (Right-Click Lighter to ignite) — when night falls, cursed beasts hunt in the dark.\n\nScouts reported an Iron Cavern between the Twin Peaks to the south (bring a Pickaxe), and a buried Smuggler Hollow to the west under a mudslide (bring a Shovel).";

    private Transform lidPivot;
    private Transform insideNoteTransform;
    private float targetLidAngle = 0f;
    private float currentLidAngle = 0f;
    private float reopenGraceTimer = 0f;

    private void Awake()
    {
        EnsureVisualAndCollider();
    }

    private void Update()
    {
        if (reopenGraceTimer > 0f) reopenGraceTimer -= Time.deltaTime;

        if (isOpened && !DiegeticStoryBoardReader.IsOpen && reopenGraceTimer <= 0f)
        {
            Transform p = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform : null;
            if (p != null && Vector3.Distance(p.position, transform.position) > 4.2f)
            {
                isOpened = false;
                targetLidAngle = 0f;
            }
        }

        if (lidPivot == null) return;
        if (!Mathf.Approximately(currentLidAngle, targetLidAngle))
        {
            currentLidAngle = Mathf.MoveTowards(currentLidAngle, targetLidAngle, Time.deltaTime * 260f);
            lidPivot.localRotation = Quaternion.Euler(currentLidAngle, 0f, 0f);
        }
    }

    public void EnsureVisualAndCollider()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) col = gameObject.AddComponent<BoxCollider>();
        col.isTrigger = false;
        col.center = new Vector3(0f, 0.34f, 0f);
        col.size = new Vector3(0.92f, 0.68f, 0.68f);

        if (transform.Find("Chest_Visual") != null)
        {
            lidPivot = transform.Find("Chest_Visual/LidPivot");
            insideNoteTransform = transform.Find("Chest_Visual/InsideNotePaper");
            var sailorSync = FindAnyObjectByType<SailorIntroNote>();
            if (sailorSync != null && sailorSync.lighterClaimed)
            {
                Transform il = transform.Find("Chest_Visual/InsideLighterProp");
                if (il != null) il.gameObject.SetActive(false);
            }
            return;
        }

        GameObject vis = new GameObject("Chest_Visual");
        vis.transform.SetParent(transform, false);

        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = new Material(urp) { color = new Color(0.42f, 0.27f, 0.14f) };
        woodMat.SetFloat("_Smoothness", 0.14f);
        Material ironMat = new Material(urp) { color = new Color(0.20f, 0.21f, 0.24f) };
        ironMat.SetFloat("_Metallic", 0.65f);
        ironMat.SetFloat("_Smoothness", 0.45f);
        Material goldMat = new Material(urp) { color = new Color(0.86f, 0.68f, 0.22f) };
        goldMat.SetFloat("_Metallic", 0.7f);
        goldMat.SetFloat("_Smoothness", 0.5f);
        Material insideMat = new Material(urp) { color = new Color(0.14f, 0.09f, 0.05f) };

        // Chest base & iron straps
        AddBox(vis.transform, "ChestBase", new Vector3(0f, 0.21f, 0f), new Vector3(0.84f, 0.42f, 0.56f), woodMat);
        AddBox(vis.transform, "ChestInterior", new Vector3(0f, 0.38f, 0f), new Vector3(0.76f, 0.10f, 0.48f), insideMat);
        AddBox(vis.transform, "IronBandL", new Vector3(-0.30f, 0.21f, 0f), new Vector3(0.06f, 0.44f, 0.58f), ironMat);
        AddBox(vis.transform, "IronBandR", new Vector3(0.30f, 0.21f, 0f), new Vector3(0.06f, 0.44f, 0.58f), ironMat);
        AddBox(vis.transform, "BrassLock", new Vector3(0f, 0.36f, 0.295f), new Vector3(0.12f, 0.14f, 0.04f), goldMat);

        // Hinged back lid pivot
        GameObject pivot = new GameObject("LidPivot");
        pivot.transform.SetParent(vis.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 0.42f, -0.27f);
        lidPivot = pivot.transform;

        AddBox(lidPivot, "ChestLid", new Vector3(0f, 0.09f, 0.27f), new Vector3(0.86f, 0.18f, 0.58f), woodMat);
        AddBox(lidPivot, "LidBandL", new Vector3(-0.30f, 0.095f, 0.27f), new Vector3(0.065f, 0.20f, 0.60f), ironMat);
        AddBox(lidPivot, "LidBandR", new Vector3(0.30f, 0.095f, 0.27f), new Vector3(0.065f, 0.20f, 0.60f), ironMat);

        // Visual note & lighter resting visibly inside chest tray when opened
        Material paperMat = new Material(urp) { color = new Color(0.90f, 0.84f, 0.68f) };
        paperMat.SetFloat("_Smoothness", 0.03f);
        AddBox(vis.transform, "InsideNotePaper", new Vector3(-0.08f, 0.44f, 0.03f), new Vector3(0.30f, 0.015f, 0.34f), paperMat);
        insideNoteTransform = vis.transform.Find("InsideNotePaper");
        if (insideNoteTransform != null) insideNoteTransform.localRotation = Quaternion.Euler(-16f, -8f, 0f);
        AddBox(vis.transform, "InsideLighterProp", new Vector3(0.20f, 0.45f, 0.04f), new Vector3(0.11f, 0.06f, 0.08f), goldMat);
    }

    private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos;
        b.transform.localScale = scale;
        Collider c = b.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
        b.GetComponent<Renderer>().sharedMaterial = mat;
    }

    public string GetInteractionPrompt()
    {
        string key = AshboundInput.GetKeyLabel(GameAction.Interact);
        SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
        bool claimed = sailor != null && sailor.lighterClaimed;
        if (!isOpened)
            return claimed ? $"[{key}] Open Chest & Read Note" : $"[{key}] Open Chest (Take Lighter & Read Note)";
        return $"[{key}] Read Note Inside Chest";
    }

    public void OnInteract(GameObject interactor)
    {
        SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
        bool claimed = sailor != null && sailor.lighterClaimed;

        isOpened = true;
        targetLidAngle = -78f;
        reopenGraceTimer = 0.65f;
        AshboundAudioManager.PlayBackpackSound(true);

        Transform insideLighter = transform.Find("Chest_Visual/InsideLighterProp");
        if (insideNoteTransform == null) insideNoteTransform = transform.Find("Chest_Visual/InsideNotePaper");
        Transform zoomFocus = insideNoteTransform != null ? insideNoteTransform : transform;

        if (!claimed)
        {
            ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
            Inventory inv = interactor != null ? (interactor.GetComponent<Inventory>() ?? Inventory.Instance) : Inventory.Instance;

            if (lighterItem != null && inv != null)
            {
                int added = inv.AddItemReturningAdded(lighterItem, 1);
                if (added > 0)
                {
                    if (sailor != null) sailor.lighterClaimed = true;
                    if (insideLighter != null) insideLighter.gameObject.SetActive(false);

                    if (UIManager.Instance != null)
                    {
                        if (AshboundGameModeManager.AreHintsEnabled)
                        {
                            UIManager.Instance.SetQuest("Ignite the Campfire", "Craft & place a Campfire, then Right-Click with the Lighter to ignite it!");
                            UIManager.Instance.ShowTemporaryPrompt("Found Lighter #1! Reading Note inside chest...", 2.5f);
                        }
                        else
                        {
                            UIManager.Instance.ShowTemporaryPrompt("Found Lighter #1.", 2.2f);
                        }
                    }
                    DiegeticStoryBoardReader.OpenInWorldZoom(zoomFocus, "SAILOR'S SURVIVAL LOG", noteMessage, 0.72f, new Vector3(0f, 0.86f, 0.52f).normalized);
                    return;
                }
                else
                {
                    UIManager.Instance?.ShowTemporaryPrompt("Inventory Full! Clear 1 slot to take Lighter #1.", 2f);
                    return;
                }
            }
        }

        if (insideLighter != null) insideLighter.gameObject.SetActive(false);
        DiegeticStoryBoardReader.OpenInWorldZoom(zoomFocus, "SAILOR'S SURVIVAL LOG", noteMessage, 0.72f, new Vector3(0f, 0.86f, 0.52f).normalized);
    }
}
