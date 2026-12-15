using UnityEngine;

/// <summary>
/// Interactive shipwreck supply chest washed ashore beside the broken boat hull.
/// Press [E] on the closed chest to swing open the lid; once open, separately aim & press [E]
/// on Lighter #1 inside to collect it, or on the written 3D Parchment Note to zoom-read it.
/// </summary>
public class WreckChestInteractable : MonoBehaviour, IInteractable
{
    public bool isOpened = false;
    [TextArea(4, 10)]
    public string noteMessage =
        "SURVIVOR LOG — DAY 1\n\n" +
        "1. Find 3 Lighters to ignite\n   Sacred Fires & escape!\n" +
        "2. Iron Cavern (South Peaks):\n   Shatter stone with Pickaxe.\n" +
        "3. Buried Hollow (West):\n   Dig mudslide with Shovel.\n" +
        "4. Rebuild 3 Island Bridges\n   using Half-Logs & Rope!";

    private Transform lidPivot;
    private Transform insideNoteTransform;
    private BoxCollider chestBoxCol;
    private BoxCollider lighterPickCol;
    private BoxCollider noteReadCol;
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
            if (p != null && Vector3.Distance(p.position, transform.position) > 4.5f)
            {
                SetOpenState(false);
            }
        }

        if (lidPivot == null) return;
        if (!Mathf.Approximately(currentLidAngle, targetLidAngle))
        {
            currentLidAngle = Mathf.MoveTowards(currentLidAngle, targetLidAngle, Time.deltaTime * 260f);
            lidPivot.localRotation = Quaternion.Euler(currentLidAngle, 0f, 0f);
        }
    }

    public bool IsOpened => isOpened;

    public void RestoreSavedState(bool opened, bool lighterClaimed)
    {
        EnsureVisualAndCollider();
        SetOpenState(opened);
        currentLidAngle = targetLidAngle;
        if (lidPivot != null) lidPivot.localRotation = Quaternion.Euler(currentLidAngle, 0f, 0f);

        SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
        if (sailor != null && lighterClaimed) sailor.lighterClaimed = true;

        Transform insideLighter = transform.Find("Chest_Visual/InsideLighterProp");
        if (insideLighter != null && lighterClaimed) insideLighter.gameObject.SetActive(false);
        SyncColliderAccess();
    }

    private void SetOpenState(bool open)
    {
        isOpened = open;
        targetLidAngle = open ? -82f : 0f;
        SyncColliderAccess();
    }

    private void SyncColliderAccess()
    {
        if (chestBoxCol == null) chestBoxCol = GetComponent<BoxCollider>();
        if (chestBoxCol != null)
        {
            // When closed, whole chest opens on [E]; once open, shrink chestBoxCol below tray so Lighter & Note take full priority and [E] never closes the lid!
            chestBoxCol.center = isOpened ? new Vector3(0f, 0.08f, 0f) : new Vector3(0f, 0.34f, 0f);
            chestBoxCol.size = isOpened ? new Vector3(0.70f, 0.16f, 0.45f) : new Vector3(0.92f, 0.68f, 0.68f);
        }
        if (lighterPickCol != null)
        {
            lighterPickCol.isTrigger = false;
            lighterPickCol.enabled = isOpened && lighterPickCol.gameObject.activeSelf;
        }
        if (noteReadCol != null)
        {
            noteReadCol.isTrigger = false;
            noteReadCol.enabled = isOpened;
        }
    }

    public void EnsureVisualAndCollider()
    {
        chestBoxCol = GetComponent<BoxCollider>();
        if (chestBoxCol == null) chestBoxCol = gameObject.AddComponent<BoxCollider>();
        chestBoxCol.isTrigger = false;

        if (transform.Find("Chest_Visual") != null)
        {
            lidPivot = transform.Find("Chest_Visual/LidPivot");
            insideNoteTransform = transform.Find("Chest_Visual/InsideNotePaper");
            Transform il = transform.Find("Chest_Visual/InsideLighterProp");
            if (il != null) lighterPickCol = il.GetComponent<BoxCollider>();
            if (insideNoteTransform != null)
            {
                noteReadCol = insideNoteTransform.GetComponent<BoxCollider>();
                insideNoteTransform.localPosition = new Vector3(-0.14f, 0.56f, 0.02f);
                insideNoteTransform.localScale = new Vector3(0.44f, 0.28f, 0.015f);
                insideNoteTransform.localRotation = Quaternion.Euler(32f, 180f, 0f);
                TextMesh existingTm = insideNoteTransform.GetComponentInChildren<TextMesh>(true);
                if (existingTm != null)
                {
                    existingTm.transform.localPosition = new Vector3(0f, 0.02f, -0.75f);
                    existingTm.transform.localRotation = Quaternion.identity;
                    existingTm.transform.localScale = new Vector3(0.042f / 0.44f, 0.042f / 0.28f, 1f);
                    existingTm.text = noteMessage;
                    existingTm.fontSize = 48;
                    existingTm.lineSpacing = 0.90f;
                    existingTm.anchor = TextAnchor.MiddleCenter;
                    existingTm.alignment = TextAlignment.Center;
                    existingTm.characterSize = IslandLoreBoard.ComputeFittedCharacterSize(noteMessage, 0.35f, 0.20f);
                    DiegeticStoryBoardReader.ApplyFrontOnlyTextMaterial(existingTm, existingTm.color);
                }
            }

            var sailorSync = FindAnyObjectByType<SailorIntroNote>();
            if (sailorSync != null && sailorSync.lighterClaimed && il != null)
            {
                il.gameObject.SetActive(false);
            }
            SyncColliderAccess();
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

        AddBox(vis.transform, "ChestBase", new Vector3(0f, 0.21f, 0f), new Vector3(0.84f, 0.42f, 0.56f), woodMat);
        AddBox(vis.transform, "ChestInterior", new Vector3(0f, 0.38f, 0f), new Vector3(0.76f, 0.10f, 0.48f), insideMat);
        AddBox(vis.transform, "IronBandL", new Vector3(-0.30f, 0.21f, 0f), new Vector3(0.06f, 0.44f, 0.58f), ironMat);
        AddBox(vis.transform, "IronBandR", new Vector3(0.30f, 0.21f, 0f), new Vector3(0.06f, 0.44f, 0.58f), ironMat);
        AddBox(vis.transform, "BrassLock", new Vector3(0f, 0.36f, 0.295f), new Vector3(0.12f, 0.14f, 0.04f), goldMat);

        GameObject pivot = new GameObject("LidPivot");
        pivot.transform.SetParent(vis.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 0.42f, -0.27f);
        lidPivot = pivot.transform;

        AddBox(lidPivot, "ChestLid", new Vector3(0f, 0.09f, 0.27f), new Vector3(0.86f, 0.18f, 0.58f), woodMat);
        AddBox(lidPivot, "LidBandL", new Vector3(-0.30f, 0.095f, 0.27f), new Vector3(0.065f, 0.20f, 0.60f), ironMat);
        AddBox(lidPivot, "LidBandR", new Vector3(0.30f, 0.095f, 0.27f), new Vector3(0.065f, 0.20f, 0.60f), ironMat);

        // 1. Readable 3D Parchment Note resting cleanly above the wooden chest tray tilted toward front (+Z)
        Material paperMat = new Material(urp) { color = new Color(0.92f, 0.86f, 0.70f) };
        paperMat.SetFloat("_Smoothness", 0.03f);
        GameObject noteObj = AddBox(vis.transform, "InsideNotePaper", new Vector3(-0.14f, 0.56f, 0.02f), new Vector3(0.44f, 0.28f, 0.015f), paperMat);
        noteObj.transform.localRotation = Quaternion.Euler(32f, 180f, 0f);
        insideNoteTransform = noteObj.transform;

        GameObject txtGo = new GameObject("ChestNote_3DText");
        txtGo.transform.SetParent(noteObj.transform, false);
        txtGo.transform.localPosition = new Vector3(0f, 0.02f, -0.75f);
        txtGo.transform.localRotation = Quaternion.identity;
        txtGo.transform.localScale = new Vector3(0.042f / 0.44f, 0.042f / 0.28f, 1f);
        TextMesh tm = txtGo.AddComponent<TextMesh>();
        tm.text = noteMessage;
        tm.fontSize = 48;
        tm.lineSpacing = 0.90f;
        tm.characterSize = IslandLoreBoard.ComputeFittedCharacterSize(noteMessage, 0.35f, 0.20f);
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(0.11f, 0.06f, 0.03f);
        DiegeticStoryBoardReader.ApplyFrontOnlyTextMaterial(tm, tm.color);

        noteReadCol = noteObj.AddComponent<BoxCollider>();
        noteReadCol.isTrigger = false;
        noteReadCol.center = new Vector3(0f, 0f, -0.35f);
        noteReadCol.size = new Vector3(1.25f, 1.25f, 1.6f);
        var noteInt = noteObj.AddComponent<ChestNoteInteractable>();
        noteInt.parentChest = this;

        // 2. Separately targetable Lighter #1 resting inside right tray
        GameObject lighterObj = AddBox(vis.transform, "InsideLighterProp", new Vector3(0.21f, 0.48f, 0.04f), new Vector3(0.11f, 0.08f, 0.08f), goldMat);
        GameObject flintWheel = AddBox(lighterObj.transform, "LighterCap", new Vector3(0f, 0.65f, 0f), new Vector3(0.8f, 0.45f, 0.8f), ironMat);
        flintWheel.transform.localScale = new Vector3(0.82f, 0.45f, 0.82f);

        lighterPickCol = lighterObj.AddComponent<BoxCollider>();
        lighterPickCol.isTrigger = false;
        lighterPickCol.center = new Vector3(0f, 0.4f, 0f);
        lighterPickCol.size = new Vector3(2.4f, 3.0f, 2.4f);
        var lighterInt = lighterObj.AddComponent<ChestLighterPickup>();
        lighterInt.parentChest = this;

        var existingSailor = FindAnyObjectByType<SailorIntroNote>();
        if (existingSailor != null && existingSailor.lighterClaimed)
        {
            lighterObj.SetActive(false);
        }

        SyncColliderAccess();
    }

    private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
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
        return b;
    }

    public string GetInteractionPrompt()
    {
        string key = AshboundInput.GetKeyLabel(GameAction.Interact);
        if (!isOpened) return $"[{key}] Open Supply Chest";
        SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
        if (sailor == null || !sailor.lighterClaimed) return $"[{key}] Take Lighter #1";
        return $"[{key}] Read Survivor Note";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!isOpened)
        {
            SetOpenState(true);
            reopenGraceTimer = 0.65f;
            AshboundAudioManager.PlayWoodCreakSound();
            UIManager.Instance?.ShowTemporaryPrompt("Chest opened - aim at Lighter [E] or Note [E] inside!", 2.2f);
        }
        else
        {
            // Never slam lid shut on [E] while open! Auto-closes cleanly on walk away.
            SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
            if (sailor == null || !sailor.lighterClaimed)
                TryTakeLighter(interactor);
            else
                ZoomReadNote();
        }
    }

    public void TryTakeLighter(GameObject interactor)
    {
        SailorIntroNote sailor = FindAnyObjectByType<SailorIntroNote>();
        if (sailor != null && sailor.lighterClaimed) return;

        ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
        Inventory inv = interactor != null ? interactor.GetComponent<Inventory>() : null;
        if (inv == null) inv = Inventory.Instance;
        if (lighterItem == null || inv == null) return;

        int added = inv.AddItemReturningAdded(lighterItem, 1);
        if (added > 0)
        {
            if (sailor != null) sailor.lighterClaimed = true;
            Transform insideLighter = transform.Find("Chest_Visual/InsideLighterProp");
            if (insideLighter != null) insideLighter.gameObject.SetActive(false);

            if (UIManager.Instance != null)
            {
                if (AshboundGameModeManager.AreHintsEnabled)
                {
                    UIManager.Instance.SetQuest("Ignite the Campfire", "Craft & place a Campfire, then Right-Click with the Lighter to ignite it!");
                }
                UIManager.Instance.ShowTemporaryPrompt("Took Lighter #1!", 2.2f);
            }
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt("Inventory Full! Clear 1 slot to take Lighter #1.", 2f);
        }
    }

    public void ZoomReadNote()
    {
        if (insideNoteTransform == null) insideNoteTransform = transform.Find("Chest_Visual/InsideNotePaper");
        Transform zoomFocus = insideNoteTransform != null ? insideNoteTransform : transform;
        DiegeticStoryBoardReader.OpenInWorldZoom(
            zoomFocus,
            "SURVIVOR LOG",
            noteMessage,
            0.46f,
            new Vector3(0f, 0.02f, -1f).normalized);
    }
}
