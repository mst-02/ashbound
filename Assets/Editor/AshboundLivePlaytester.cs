using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Full First-Time-Player Live PlayMode Playtester & Audio Auditor (NO BUILD):
/// Runs real Unity PlayMode from MainMenu -> Story Mode -> SampleScene -> Shipwreck ->
/// Gathering/Crafting -> Swimming/River Barrier -> Horse Ride -> Cave Exploration ->
/// Repairing Bridge_To_Desert_Island -> Walking across Bridge onto Desert Island,
/// logging UX, gameplay friction, physics/camera bugs, console errors/warnings,
/// HUD clarity, and deep PCM audio quality + runtime playback diagnostics.
/// </summary>
public static class AshboundLivePlaytester
{
    private const string SessionKey = "Ashbound_RunLivePlaytest";
    private const string OutDir = "Logs/Playtest_Journey";

    [MenuItem("Tools/Ashbound/Refresh Audio Models Icons And Audit")]
    public static void RefreshAssetsAudioAndAuditMenu()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        AshboundAudioRemasterTool.RemasterAudioBankMenu();
        AshboundPhaseCModelsSetup.GenerateStepCModels();
        BuildNewEnvironmentFeatures.ExecuteAll(false);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AshboundIconStudio.RenderAllStudioIcons();
        AuditAudioBankInEditor();
        AuditAllItemsAndIcons();
        AuditAllItemsAndIcons();
        Debug.Log("[AshboundLivePlaytester] Refreshed Audio Bank, Step C Models, Environment Rocks, Studio Icons & Audits.");
    }

    [MenuItem("Tools/Ashbound/Audit All Item Icons And Meshes")]
    public static void AuditAllItemsAndIcons()
    {
        Directory.CreateDirectory(OutDir);
        var sb = new StringBuilder();
        sb.AppendLine("=== ITEMDATA + ICON + MESH + SUBMESH COLOR AUDIT ===");

        string[] guids = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/ScriptableObjects/Items" });
        var iconTextures = new List<(string label, Texture2D tex)>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null) continue;

            string iconInfo = item.icon != null ? $"{item.icon.texture.name}({item.icon.texture.width}x{item.icon.texture.height})" : "NULL_ICON";
            if (item.icon != null && item.icon.texture != null)
                iconTextures.Add((item.itemId, item.icon.texture));

            string meshReport = "NO_PREFAB";
            if (item.worldDropPrefab != null)
            {
                var mfs = item.worldDropPrefab.GetComponentsInChildren<MeshFilter>(true);
                var mrs = item.worldDropPrefab.GetComponentsInChildren<MeshRenderer>(true);
                var parts = new List<string>();
                for (int r = 0; r < mrs.Length; r++)
                {
                    Mesh m = r < mfs.Length && mfs[r] != null ? mfs[r].sharedMesh : null;
                    Material[] mats = mrs[r].sharedMaterials;
                    int subs = m != null ? m.subMeshCount : 0;
                    var matCols = new List<string>();
                    for (int s = 0; s < mats.Length; s++)
                    {
                        Material mt = mats[s];
                        string mc = mt == null ? "NULL" : (mt.HasProperty("_BaseColor") ? ColorUtility.ToHtmlStringRGB(mt.GetColor("_BaseColor")) : (mt.HasProperty("_Color") ? ColorUtility.ToHtmlStringRGB(mt.color) : "?"));
                        int tris = (m != null && s < subs) ? (int)(m.GetIndexCount(s) / 3) : -1;
                        string sB = (m != null && s < subs) ? m.GetSubMesh(s).bounds.size.ToString("F2") : "?";
                        matCols.Add($"[{s}:{(mt != null ? mt.name : "null")}=#{mc} ({tris}t {sB})]");
                    }
                    parts.Add($"sub={subs} {string.Join(" ", matCols)}");
                }
                if (item.itemId == "apple")
                {
                    Debug.Log($"[APPLE AUDIT] icon={(item.icon != null ? AssetDatabase.GetAssetPath(item.icon.texture) : "null")} drop={AssetDatabase.GetAssetPath(item.worldDropPrefab)} mrs={mrs.Length} details={string.Join(" | ", parts)}");
                }
                meshReport = string.Join(" | ", parts);
            }
            sb.AppendLine($"{item.itemId,-22} name='{item.itemName}' icon={iconInfo} | {meshReport}");
        }

        File.WriteAllText(Path.Combine(OutDir, "item_mesh_audit.txt"), sb.ToString());

        // Render contact sheet of all icons cleanly with dark cell tiles so contrast/colors pop
        int cols = 10;
        int cell = 96;
        int rows = Mathf.CeilToInt((float)iconTextures.Count / cols);
        int W = cols * cell;
        int H = Mathf.Max(1, rows) * cell;
        RenderTexture rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, new Color(0.14f, 0.16f, 0.20f, 1f));
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, W, H, 0);
        for (int i = 0; i < iconTextures.Count; i++)
        {
            int c = i % cols;
            int r = i / cols;
            Rect dst = new Rect(c * cell + 8, r * cell + 8, cell - 16, cell - 16);
            if (iconTextures[i].tex != null)
                Graphics.DrawTexture(dst, iconTextures[i].tex);
        }
        GL.PopMatrix();
        Texture2D sheet = new Texture2D(W, H, TextureFormat.RGBA32, false);
        sheet.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        sheet.Apply();
        RenderTexture.active = prev;
        rt.Release();
        File.WriteAllBytes(Path.Combine(OutDir, "All_Item_Icons_Sheet.png"), sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
        Debug.Log($"[AuditAllItemsAndIcons] Audited {guids.Length} items and saved All_Item_Icons_Sheet.png ({iconTextures.Count} icons).");
    }

    [MenuItem("Tools/Ashbound/Run Live PlayMode Journey Playtest")]
    public static void RunLivePlaytestMenu()
    {
        Directory.CreateDirectory(OutDir);
        AuditAudioBankInEditor();
        AuditAllItemsAndIcons();

        SessionState.SetBool(SessionKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void HookPlayModeEnter()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, false);
                GameObject host = new GameObject("Ashbound_LivePlaytestHost");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<LivePlaytestRunner>();
            }
        };
    }

    private static void AuditAudioBankInEditor()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== AUDIO ASSET BANK AUDIT ===");

        // 1. Check duplicate filenames with different extensions (.wav vs .ogg) in Resources/Audio
        string audioDir = "Assets/Resources/Audio";
        var byStem = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(audioDir))
        {
            foreach (string file in Directory.GetFiles(audioDir))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string stem = Path.GetFileNameWithoutExtension(file);
                if (!byStem.ContainsKey(stem)) byStem[stem] = new List<string>();
                byStem[stem].Add(Path.GetFileName(file));
            }
        }
        foreach (var kv in byStem)
        {
            if (kv.Value.Count > 1)
                sb.AppendLine($"[AUDIO DUPLICATE STEM] '{kv.Key}' has multiple files: {string.Join(", ", kv.Value)} (Resources.Load ambiguity!)");
        }

        // 2. Load every AudioClip via Resources.LoadAll and inspect waveform metrics
        AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio");
        Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
        var hashSignatures = new Dictionary<string, string>();
        foreach (AudioClip c in clips)
        {
            if (c == null) continue;
            int totalFloats = c.samples * c.channels;
            float peak = 0f;
            float rms = 0f;
            float seamJump = 0f;
            float zcr = 0f;
            string sig = "";
            if (totalFloats > 0 && c.loadType == AudioClipLoadType.DecompressOnLoad || totalFloats < 2_000_000)
            {
                float[] data = new float[totalFloats];
                if (c.GetData(data, 0))
                {
                    double sumSq = 0;
                    int zeroCross = 0;
                    int step = Math.Max(1, c.channels);
                    float prev = data[0];
                    for (int i = 0; i < data.Length; i++)
                    {
                        float v = data[i];
                        float av = Mathf.Abs(v);
                        if (av > peak) peak = av;
                        sumSq += (double)v * v;
                        if (i % step == 0 && i > 0)
                        {
                            if ((prev >= 0f && v < 0f) || (prev < 0f && v >= 0f)) zeroCross++;
                            prev = v;
                        }
                    }
                    rms = (float)Math.Sqrt(sumSq / data.Length);
                    zcr = (float)zeroCross / Mathf.Max(1f, c.length);
                    if (data.Length > step)
                        seamJump = Mathf.Abs(data[0] - data[data.Length - step]);
                    int s1 = Math.Min(data.Length - 1, 100);
                    int s2 = Math.Min(data.Length - 1, data.Length / 2);
                    sig = $"{data[0]:F4}|{data[s1]:F4}|{data[s2]:F4}|{rms:F4}";
                }
            }
            string dupWarning = "";
            if (!string.IsNullOrEmpty(sig))
            {
                if (hashSignatures.TryGetValue(sig, out string prevName))
                    dupWarning = $" [IDENTICAL WAVEFORM TO {prevName}!]";
                else
                    hashSignatures[sig] = c.name;
            }
            string flags = "";
            if (peak < 0.02f) flags += " [NEAR-SILENT]";
            if (peak > 0.99f) flags += " [CLIPPING]";
            if (seamJump > 0.15f) flags += $" [LOOP-CLICK seam={seamJump:F2}]";
            if (zcr > 3500f) flags += $" [HARSH-HISS zcr={zcr:F0}Hz]";
            sb.AppendLine($"{c.name,-22} dur={c.length,5:F2}s ch={c.channels} freq={c.frequency,5}Hz peak={peak:F2} rms={rms:F3} zcr={zcr,6:F0}/s seam={seamJump:F2}{flags}{dupWarning}");
        }

        File.WriteAllText(Path.Combine(OutDir, "audio_bank_audit.txt"), sb.ToString());
        Debug.Log("[Playtest] Wrote audio_bank_audit.txt (" + clips.Length + " clips).");
    }

    public class LivePlaytestRunner : MonoBehaviour
    {
        private readonly StringBuilder log = new StringBuilder();
        private readonly List<string> warnings = new List<string>();
        private readonly List<string> errors = new List<string>();
        private float startTimeRealtime;
        private bool finished;

        private void Awake()
        {
            startTimeRealtime = Time.realtimeSinceStartup;
            Application.logMessageReceived += OnLog;
            log.AppendLine("=== ASHBOUND LIVE FIRST-TIME PLAYER JOURNEY LOG ===");
            log.AppendLine($"Started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            StartCoroutine(RunJourney());
        }

        private void Update()
        {
            if (!finished && Time.realtimeSinceStartup - startTimeRealtime > 150f)
            {
                Note("[TIMEOUT] Playtest exceeded 150s safety watchdog.");
                FinishAndExit(2);
            }
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                if (warnings.Count < 80) warnings.Add(condition);
            }
            else if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                if (errors.Count < 80) errors.Add($"[{type}] {condition}");
            }
        }

        private IEnumerator RunJourney()
        {
            // ---------------- PHASE 1: MAIN MENU ----------------
            yield return new WaitForSecondsRealtime(1.2f);
            Scene mm = SceneManager.GetActiveScene();
            Note($"[Phase 1: MainMenu] Scene='{mm.name}', TimeScale={Time.timeScale}");
            InspectActiveAudio("MainMenu Idle");
            CaptureViewportPng(Camera.main, "PT_01_MainMenu.png");

            // Check Menu UI clarity & click Story button like a new user
            Button playBtn = (GameObject.Find("PlayNavBtn") ?? GameObject.Find("PlaySoloBtn"))?.GetComponent<Button>();
            Button storyBtn = GameObject.Find("StoryModeNavBtn")?.GetComponent<Button>();
            if (playBtn != null && (storyBtn == null || !storyBtn.gameObject.activeInHierarchy))
            {
                playBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.4f);
                CaptureViewportPng(Camera.main, "PT_01b_MainMenu_ModeSelect.png");
                storyBtn = GameObject.Find("StoryModeNavBtn")?.GetComponent<Button>();
            }
            if (storyBtn == null)
            {
                Note("[ISSUE-MENU] Could not find StoryModeNavBtn! Loading SampleScene manually.");
                SceneManager.LoadScene("SampleScene");
            }
            else
            {
                Note("[MainMenu] Clicking 'Story — Guided Narrative'...");
                storyBtn.onClick.Invoke();
            }

            // Wait for SampleScene to load cleanly
            float waitLoad = 0f;
            while (SceneManager.GetActiveScene().name != "SampleScene" && waitLoad < 12f)
            {
                waitLoad += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.5f);

            // ---------------- PHASE 2: SPAWN & ONBOARDING ----------------
            PlayerStats stats = PlayerStats.LocalPlayer ?? FindAnyObjectByType<PlayerStats>();
            PlayerMovement pm = stats != null ? stats.GetComponent<PlayerMovement>() : FindAnyObjectByType<PlayerMovement>();
            PlayerCombat combat = stats != null ? (stats.GetComponent<PlayerCombat>() ?? stats.GetComponentInChildren<PlayerCombat>(true) ?? FindAnyObjectByType<PlayerCombat>()) : FindAnyObjectByType<PlayerCombat>();
            Inventory inv = Inventory.Instance ?? FindAnyObjectByType<Inventory>();
            CraftingManager cm = FindAnyObjectByType<CraftingManager>();
            UIManager ui = UIManager.Instance ?? FindAnyObjectByType<UIManager>();
            Camera cam = pm != null ? pm.playerCamera : Camera.main;

            if (stats == null || pm == null || inv == null)
            {
                Note("[CRITICAL] Missing PlayerStats/PlayerMovement/Inventory in SampleScene!");
                FinishAndExit(1);
                yield break;
            }

            Note($"[Phase 2: Spawn] Player pos={stats.transform.position:F2}, yaw={stats.transform.eulerAngles.y:F1}");
            Note($"[Phase 2: Initial Vitals] HP={stats.currentHealth}/{stats.maxHealth}, Hunger={stats.currentHunger}/{stats.maxHunger}, Thirst={stats.currentThirst}/{stats.maxThirst}, Stamina={stats.currentStamina:F1}");
            if (ui != null)
            {
                Note($"[Phase 2: Initial Quest HUD] Title='{ui.questTitleText?.text}', Desc='{ui.questDescText?.text}'");
            }
            InspectActiveAudio("SampleScene Spawn Idle");
            CaptureViewportPng(cam, "PT_02_Spawn_FirstPerson.png");

            // Test [V] Third Person Camera right at spawn
            pm.isThirdPersonCamera = true;
            SendPrivateCameraMode(pm, 1);
            yield return new WaitForSecondsRealtime(0.45f);
            CaptureViewportPng(cam, "PT_03_Spawn_ThirdPerson.png");
            SendPrivateCameraMode(pm, 0);
            yield return new WaitForSecondsRealtime(0.25f);

            // Walk around Wreck_TimberHull perimeter to verify zero invisible blockers
            GameObject hull = GameObject.Find("Wreck_TimberHull");
            if (hull != null)
            {
                Vector3 hullCenter = hull.transform.position;
                yield return StartCoroutine(WalkToward(pm, hullCenter + new Vector3(1.8f, 0f, -1.5f), 2.5f));
                Note($"[Phase 2: Hull Walk] Reached side of Wreck_TimberHull cleanly -> playerPos={pm.transform.position:F2}");
            }

            // Open Wreck_SupplyChest & loot Lighter + read Note
            WreckChestInteractable chest = FindAnyObjectByType<WreckChestInteractable>();
            if (chest != null)
            {
                yield return StartCoroutine(WalkToward(pm, chest.transform.position + chest.transform.forward * 1.4f, 3.0f));
                LookAtTarget(pm.transform, cam.transform, chest.transform.position + Vector3.up * 0.35f);
                Note($"[Phase 2: Chest Closed Prompt] '{chest.GetInteractionPrompt()}'");
                chest.OnInteract(pm.gameObject);
                yield return new WaitForSecondsRealtime(0.6f);
                CaptureViewportPng(cam, "PT_04_Chest_Opened.png");

                Note($"[Phase 2: Chest Open Second [E] Prompt] '{chest.GetInteractionPrompt()}'");
                // Regular player hits [E] again expecting to grab item or read note
                var lighter = chest.GetComponentInChildren<ChestLighterPickup>(false);
                if (lighter != null)
                {
                    Note($"[Phase 2: Lighter Prompt] '{lighter.GetInteractionPrompt()}'");
                    lighter.OnInteract(pm.gameObject);
                }
                Note($"[Phase 2: Lighters after loot] count={inv.GetItemCountById("lighter")}");
            }

            // Check pickup of Shovel near wreck
            WorldPickup shovelPickup = null;
            foreach (var wp in FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude))
            {
                if (wp != null && wp.itemData != null && wp.itemData.itemId == "shovel") { shovelPickup = wp; break; }
            }
            if (shovelPickup != null)
            {
                Note($"[Phase 2: Found Shovel pickup] pos={shovelPickup.transform.position:F2}, distFromPlayer={Vector3.Distance(pm.transform.position, shovelPickup.transform.position):F1}m");
                shovelPickup.OnInteract(pm.gameObject);
            }

            // ---------------- PHASE 3: BOOK [B], MAP [M], BACKPACK [I] ----------------
            var book = DiegeticBookController.GetOrCreate();
            book.OpenBook(instantForInspection: true);
            yield return new WaitForSecondsRealtime(0.4f);
            CaptureViewportPng(cam, "PT_05_Book_HUD.png");
            book.CloseBook();
            yield return new WaitForSecondsRealtime(0.2f);

            var map = WorldMapUI.EnsureExists();
            map.OpenMap();
            yield return new WaitForSecondsRealtime(0.3f);
            CaptureViewportPng(cam, "PT_06_Map_HUD.png");
            map.CloseMap();
            yield return new WaitForSecondsRealtime(0.2f);

            ui.OpenInventoryUI(CraftingStationType.HandCrafting);
            yield return new WaitForSecondsRealtime(0.3f);
            CaptureViewportPng(cam, "PT_07_Backpack_HUD.png");
            ui.CloseInventoryUI();
            yield return new WaitForSecondsRealtime(0.2f);

            // ---------------- PHASE 4: WOODCHOPPING, GATHERING & BRIDGE ECONOMICS ----------------
            // Find closest Island 1 Tree
            TreeGathering nearestTree = FindNearest<TreeGathering>(pm.transform.position);
            if (nearestTree != null)
            {
                float dTree = Vector3.Distance(pm.transform.position, nearestTree.transform.position);
                Note($"[Phase 4: Walking to nearest tree] '{nearestTree.name}' dist={dTree:F1}m");
                yield return StartCoroutine(WalkToward(pm, nearestTree.transform.position - (nearestTree.transform.position - pm.transform.position).normalized * 2.1f, 6.0f));
                LookAtTarget(pm.transform, cam.transform, nearestTree.transform.position + Vector3.up * 1.1f);
                for (int hit = 0; hit < 3 && nearestTree != null && nearestTree.gameObject.activeInHierarchy; hit++)
                {
                    nearestTree.TakeHit(pm.transform.position, pm.transform.position.y + 1.0f);
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.WoodChop);
                    yield return new WaitForSecondsRealtime(0.35f);
                }
                yield return new WaitForSecondsRealtime(1.6f);
                // Pick up nearby dropped items
                int pickedWood = 0;
                foreach (var wp in FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude))
                {
                    if (wp != null && Vector3.Distance(pm.transform.position, wp.transform.position) < 7.5f)
                    {
                        string id = wp.itemData != null ? wp.itemData.itemId : wp.name;
                        wp.OnInteract(pm.gameObject);
                        pickedWood++;
                        Note($"[Phase 4: Picked up tree drop] '{id}'");
                    }
                }
                Note($"[Phase 4: After 1 tree] woodCount={inv.GetItemCountById("wood")}, pickupsCollected={pickedWood}");
                InspectActiveAudio("After Chopping Wood");
            }

            // Verify Handheld Item Models (Apple = RED, Cooked Poultry & Cooked Fish != Wood!) + Campfire Cooking
            if (combat != null)
            {
                string[] checkHeldIds = { "apple", "cooked_poultry", "cooked_fish", "cooked_meat", "half_log" };
                for (int hi = 0; hi < checkHeldIds.Length; hi++)
                {
                    ItemData it = AshboundAssetRegistry.GetItem(checkHeldIds[hi]);
                    if (it == null) continue;
                    inv.hotbarSlots[5] = new InventorySlot(it, 1);
                    inv.SelectHotbarSlot(5);
                    combat.RefreshHandheldVisual();
                    yield return null;
                    Transform handAnchor = cam != null ? cam.transform.Find("HandAnchor") : null;
                    string heldInfo = "NONE";
                    if (handAnchor != null)
                    {
                        var mats = new List<string>();
                        foreach (MeshRenderer mr in handAnchor.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            if (mr.gameObject.name.Contains("Forearm")) continue;
                            foreach (var m in mr.sharedMaterials)
                            {
                                if (m == null) continue;
                                Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.magenta);
                                mats.Add($"{m.name}=#{ColorUtility.ToHtmlStringRGB(col)}");
                            }
                        }
                        heldInfo = mats.Count > 0 ? string.Join(", ", mats) : "NO_RENDERER";
                    }
                    Note($"[Phase 4: Held Visual Check] '{it.itemId}' -> {heldInfo}");
                }
            }

            // Test Live Campfire Cooking (raw_poultry -> cooked_poultry, raw_fish -> cooked_fish)
            ItemData rawP = AshboundAssetRegistry.GetItem("raw_poultry");
            ItemData rawF = AshboundAssetRegistry.GetItem("raw_fish");
            if (rawP != null && rawF != null)
            {
                inv.AddItem(rawP, 1);
                inv.AddItem(rawF, 1);
                GameObject tempFireGo = new GameObject("Playtest_TempCampfire");
                tempFireGo.transform.position = pm.transform.position + pm.transform.forward * 2.2f;
                Campfire testFire = tempFireGo.AddComponent<Campfire>();
                testFire.isBurning = true;
                testFire.currentFuel = 80f;
                int beforeCP = inv.GetItemCountById("cooked_poultry");
                int beforeCF = inv.GetItemCountById("cooked_fish");
                testFire.TryUpgrade();
                testFire.TryUpgrade();
                int afterCP = inv.GetItemCountById("cooked_poultry");
                int afterCF = inv.GetItemCountById("cooked_fish");
                Note($"[Phase 4: Campfire Cooking] cooked_poultry {beforeCP}->{afterCP}, cooked_fish {beforeCF}->{afterCF}, prompt='{testFire.GetUpgradePrompt()}'");
                Destroy(tempFireGo);
            }

            // Test crafting Half-Log & Rope in Inventory like a regular player
            int woodBeforeCraft = inv.GetItemCountById("wood");
            int halfLogBefore = inv.GetItemCountById("half_log");
            int ropeBefore = inv.GetItemCountById("rope");
            Note($"[Phase 4: Craft check before] wood={woodBeforeCraft}, half_log={halfLogBefore}, rope={ropeBefore}");

            // Find all bridge sites & audit cost!
            BuildableBridgeSite desertBridge = null;
            foreach (var br in FindObjectsByType<BuildableBridgeSite>(FindObjectsInactive.Exclude))
            {
                if (br == null) continue;
                int reqHalfLogs = br.totalBays * br.halfLogsPerBay;
                int reqRope = br.totalBays * br.ropePerBay;
                Note($"[Phase 4: Bridge Cost Audit] '{br.name}' ({br.bridgeLabel}): totalSegments={br.totalSegments}, totalBays={br.totalBays}, perBay={br.halfLogsPerBay} HalfLog + {br.ropePerBay} Rope => TOTAL: {reqHalfLogs} Half-Logs + {reqRope} Rope!");
                if (br.name.Contains("Desert")) desertBridge = br;
            }

            // Check Rope recipe ingredients!
            if (cm != null && cm.allRecipes != null)
            {
                foreach (var r in cm.allRecipes)
                {
                    if (r != null && r.resultItem != null && (r.resultItem.itemId == "rope" || r.resultItem.itemId == "half_log"))
                    {
                        var ings = new List<string>();
                        foreach (var i in r.ingredients) ings.Add($"{i.amount}x {(i.item != null ? i.item.itemName + "(" + i.item.itemId + ")" : "null")}");
                        Note($"[Phase 4: Recipe] '{r.resultItem.itemName}' -> gives {r.resultAmount}, station={r.requiredStation}, needs: [{string.Join(", ", ings)}]");
                    }
                }
            }

            // How many fiber pickups / grass bushes exist on Island 1?
            int grassFiberCount = 0;
            foreach (var wp in FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude))
                if (wp != null && wp.transform.position.x < 180f && wp.itemData != null && (wp.itemData.itemId.Contains("fiber") || wp.itemData.itemId.Contains("stick") || wp.itemData.itemId.Contains("rope")))
                    grassFiberCount++;
            int berryBushCount = 0;
            foreach (var bb in FindObjectsByType<BerryBush>(FindObjectsInactive.Exclude))
                if (bb != null && bb.transform.position.x < 180f) berryBushCount++;
            Note($"[Phase 4: Island 1 Forage Count] fiber/stick ground pickups={grassFiberCount}, berryBushes={berryBushCount}, island1Trees={FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude).Length}");

            // ---------------- PHASE 5: RIVER SWIMMING, CLIFF BARRIER & HORSE RIDING ----------------
            // Test walking up to sealed River Cliff Barrier (-66, -56)
            GameObject cliffBarrier = GameObject.Find("MountainPass_VerticalCliffBarrier");
            if (cliffBarrier != null)
            {
                pm.Teleport(new Vector3(-66f, 15f, -44f));
                yield return new WaitForSecondsRealtime(0.3f);
                yield return StartCoroutine(WalkToward(pm, new Vector3(-66f, 15f, -62f), 2.5f));
                CaptureViewportPng(cam, "PT_08_RiverCliffBarrier.png");
                bool passedThrough = pm.transform.position.z < -57.5f;
                Note($"[Phase 5: River Cliff Barrier] Attempted walk through (-66,-44)->(-66,-62): stopped at z={pm.transform.position.z:F2}, passedThrough={passedThrough}");
            }

            // Test Swimming in River / Coastal Water
            Vector3 swimStart = new Vector3(-185f, 12f, -100f);
            if (WorldDropHelper.TrySampleSolidGround(swimStart + Vector3.up * 30f, null, out Vector3 swimGround))
                swimStart = swimGround + Vector3.up * 0.6f;
            pm.Teleport(swimStart);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return StartCoroutine(WalkToward(pm, new Vector3(-250f, 0f, -110f), 4.0f));
            WaterHazard wh = WaterHazard.Instance ?? FindAnyObjectByType<WaterHazard>();
            yield return new WaitForSecondsRealtime(0.3f);
            Note($"[Phase 5: Swimming Test] pos={pm.transform.position:F2}, IsInShallow={wh?.IsInShallowWater}, IsInDeep={wh?.IsInDeepWater}, IsSwimming={wh?.IsSwimming}");
            SendPrivateCameraMode(pm, 1);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureViewportPng(cam, "PT_09_Swimming_ThirdPerson.png");
            SendPrivateCameraMode(pm, 0);
            InspectActiveAudio("During Swimming");

            // Test Horse Riding & Obstacles
            MountAI horse = null;
            foreach (var m in MountAI.AllMounts)
                if (m != null && m.species == MountSpecies.Horse) { horse = m; break; }
            if (horse != null)
            {
                pm.Teleport(horse.transform.position - horse.transform.right * 1.5f + Vector3.up * 0.5f);
                yield return new WaitForSecondsRealtime(0.25f);
                horse.MountPlayer(pm.gameObject);
                SendPrivateCameraMode(pm, 1);
                yield return new WaitForSecondsRealtime(0.4f);
                // Rotate camera while mounted to check whether playerBody spins!
                float riderYawBefore = pm.transform.eulerAngles.y;
                MouseLook ml = cam.GetComponent<MouseLook>();
                if (ml != null)
                {
                    // Simulate horizontal look check
                    var yawField = typeof(MouseLook).GetField("mountFreeYaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (yawField != null) yawField.SetValue(ml, 75f);
                }
                yield return new WaitForSecondsRealtime(0.25f);
                float riderYawAfter = pm.transform.eulerAngles.y;
                Note($"[Phase 5: Horse Mount Check] ActiveMount={PlayerMovement.ActiveMount == horse}, riderYawBefore={riderYawBefore:F1}, riderYawAfter={riderYawAfter:F1} (expected equal!). Horse capsuleCollider radius={(horse.GetComponent<CapsuleCollider>()?.radius ?? -1):F2}");
                CaptureViewportPng(cam, "PT_10_Horse_Mounted.png");
                horse.DismountPlayer(false);
                SendPrivateCameraMode(pm, 0);
            }

            // ---------------- PHASE 6: CAVE 1 EXPLORATION (PICKAXE, CROUCH CRAWL, SQUEEZE) ----------------
            GameObject c1 = GameObject.Find("Cave_1_IronCavern");
            if (c1 != null)
            {
                var seal = c1.GetComponentInChildren<PickaxeCaveSeal>(true);
                if (seal != null)
                {
                    pm.Teleport(c1.transform.position - c1.transform.forward * 4.5f + Vector3.up * 1.2f);
                    yield return new WaitForSecondsRealtime(0.3f);
                    for (int s = 0; s < 5; s++) seal.OnPickaxeStrike(pm.transform.position);
                    Note($"[Phase 6: Cave_1 Seal Broken] isCleared={seal.isCleared}");
                }
                // Walk inside Cave_1 Main Hall
                pm.Teleport(c1.transform.position + c1.transform.forward * 28f - Vector3.up * 10.8f);
                LookAtTarget(pm.transform, cam.transform, c1.transform.position + c1.transform.forward * 55f - Vector3.up * 10.8f);
                yield return new WaitForSecondsRealtime(0.4f);
                InspectActiveAudio("Inside Cave_1");
                CaptureViewportPng(cam, "PT_11_Cave1_MainHall.png");

                // Test Low Crawl clearance upright vs crouched
                bool prevToggle = AshboundInput.CrouchIsToggle;
                AshboundInput.SetCrouchToggle(true);
                var toggleStateField = typeof(AshboundInput).GetField("crouchToggleState", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (toggleStateField != null) toggleStateField.SetValue(null, true);
                yield return new WaitForSecondsRealtime(0.45f);
                yield return StartCoroutine(WalkToward(pm, c1.transform.position + c1.transform.forward * 64f - Vector3.up * 10.8f, 5.5f));
                float crawlPassedZ = c1.transform.InverseTransformPoint(pm.transform.position).z;
                if (toggleStateField != null) toggleStateField.SetValue(null, false);
                AshboundInput.SetCrouchToggle(prevToggle);
                Note($"[Phase 6: Cave Crawl Tunnel] Player reached localZ={crawlPassedZ:F1} (expected >58 if crouch crawl passed!)");

                // Test [E] Squeeze Passage
                var sq = c1.GetComponentInChildren<CaveSqueezePassage>(true);
                if (sq != null)
                {
                    CaptureViewportPng(cam, "PT_12_Cave1_CreviceSqueeze.png");
                    sq.OnInteract(pm.gameObject);
                    yield return new WaitForSecondsRealtime(0.3f);
                    float afterSqZ = c1.transform.InverseTransformPoint(pm.transform.position).z;
                    Note($"[Phase 6: Crevice Squeeze] After [E], player localZ={afterSqZ:F1} (Sanctuary!).");
                }
            }

            // ---------------- PHASE 7: REPAIR BRIDGE TO DESERT ISLAND & CROSS OVER ----------------
            if (desertBridge != null)
            {
                Vector3 approachPt = desertBridge.startPoint - desertBridge.transform.forward * 3.5f + Vector3.up * 1.5f;
                // Wait: startPoint -> endPoint direction: inspect BridgeRepairNote
                BridgeRepairNote note = desertBridge.GetComponentInChildren<BridgeRepairNote>(true);
                if (note != null)
                {
                    pm.Teleport(note.transform.position - note.transform.forward * 2.2f + Vector3.up * 1.0f);
                    LookAtTarget(pm.transform, cam.transform, note.transform.position + Vector3.up * 1.2f);
                    yield return new WaitForSecondsRealtime(0.35f);
                    CaptureViewportPng(cam, "PT_13_DesertBridge_StartNote.png");
                }

                // Step up to the frontier trigger and check what a player experiences trying to repair it!
                Transform trig = desertBridge.transform.Find("Bridge_Frontier_Trigger");
                Vector3 frontierWalk = trig != null ? trig.position : desertBridge.startPoint;
                pm.Teleport(frontierWalk - (desertBridge.endPoint - desertBridge.startPoint).normalized * 2.5f + Vector3.up * 1.2f);
                yield return new WaitForSecondsRealtime(0.3f);

                // Give harvested equivalent materials step-by-step (recording exact cost needed from player!)
                int needHL = desertBridge.totalBays * desertBridge.halfLogsPerBay;
                int needR = desertBridge.totalBays * desertBridge.ropePerBay;
                ItemData hlItem = AshboundAssetRegistry.GetItem("half_log");
                ItemData rItem = AshboundAssetRegistry.GetItem("rope");
                if (hlItem != null) inv.AddItem(hlItem, needHL + 4);
                if (rItem != null) inv.AddItem(rItem, needR + 4);

                int interacts = 0;
                while (!desertBridge.isCompleted && interacts < 40)
                {
                    interacts++;
                    if (trig != null)
                    {
                        pm.Teleport(trig.position - (desertBridge.endPoint - desertBridge.startPoint).normalized * 2.2f + Vector3.up * 1.2f);
                        yield return null;
                    }
                    LookAtTarget(pm.transform, cam.transform, (trig != null ? trig.position : desertBridge.endPoint) + Vector3.up * 0.6f);
                    desertBridge.OnInteract(pm.gameObject);
                    yield return new WaitForSecondsRealtime(0.08f);
                }
                Note($"[Phase 7: Desert Bridge Built] isCompleted={desertBridge.isCompleted}, bays={desertBridge.completedBays}/{desertBridge.totalBays}, interactsNeeded={interacts}");
                CaptureViewportPng(cam, "PT_14_DesertBridge_Completed.png");

                // NOW physically walk across the ENTIRE built bridge from Island 1 shore to Desert Island!
                Vector3 bridgeStartWalk = desertBridge.startPoint + Vector3.up * 1.35f;
                Vector3 desertTargetWalk = desertBridge.endPoint + (desertBridge.endPoint - desertBridge.startPoint).normalized * 8.0f + Vector3.up * 1.8f;
                pm.Teleport(bridgeStartWalk);
                yield return new WaitForSecondsRealtime(0.25f);
                yield return StartCoroutine(WalkToward(pm, desertTargetWalk, 28.0f));
                yield return new WaitForSecondsRealtime(0.4f);

                IslandBiome arrivalBiome = BiomeAtmosphereAndSurvival.DetermineBiome(pm.transform.position);
                Note($"[Phase 7: Crossed Bridge To Island 2] PlayerPos={pm.transform.position:F2}, DistToDesertEnd={Vector3.Distance(pm.transform.position, desertTargetWalk):F1}m, Biome={arrivalBiome}, WaterFallen={wh != null && (wh.IsInDeepWater || wh.IsSwimming)}");
                InspectActiveAudio("Arrived on Desert Island");
                CaptureViewportPng(cam, "PT_15_DesertIsland_Arrived.png");
            }

            // Final vitals & runtime logs check
            Note($"[Final Summary] HP={stats.currentHealth:F1}, Hunger={stats.currentHunger:F1}, Thirst={stats.currentThirst:F1}, RuntimeWarnings={warnings.Count}, RuntimeErrors={errors.Count}");
            FinishAndExit(0);
        }

        private IEnumerator WalkToward(PlayerMovement pm, Vector3 targetWorld, float maxSeconds)
        {
            CharacterController cc = pm.GetComponent<CharacterController>();
            float elapsed = 0f;
            Vector3 lastPos = pm.transform.position;
            float stuckTimer = 0f;
            while (elapsed < maxSeconds)
            {
                Vector3 flat = targetWorld - pm.transform.position;
                flat.y = 0f;
                if (flat.magnitude < 0.85f) yield break;

                Vector3 moveDir = flat.normalized;
                pm.transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
                Vector3 step = moveDir * pm.jogSpeed;
                step.y = -6.0f;
                if (cc != null && cc.enabled) cc.Move(step * Time.deltaTime);

                if (Vector3.Distance(pm.transform.position, lastPos) < 0.01f)
                {
                    stuckTimer += Time.deltaTime;
                    if (stuckTimer > 1.2f) yield break;
                }
                else stuckTimer = 0f;
                lastPos = pm.transform.position;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private static void LookAtTarget(Transform playerTr, Transform camTr, Vector3 worldPt)
        {
            Vector3 flat = worldPt - playerTr.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) playerTr.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            if (camTr != null) camTr.LookAt(worldPt);
        }

        private static T FindNearest<T>(Vector3 from) where T : Component
        {
            T best = null;
            float bestD = float.MaxValue;
            foreach (T c in FindObjectsByType<T>(FindObjectsInactive.Exclude))
            {
                if (c == null) continue;
                float d = Vector3.Distance(from, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        private static void SendPrivateCameraMode(PlayerMovement pm, int mode)
        {
            var f = typeof(PlayerMovement).GetField("cameraViewMode", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (f != null) f.SetValue(pm, mode);
            pm.isThirdPersonCamera = mode != 0;
        }

        private void InspectActiveAudio(string stage)
        {
            var srcs = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude);
            var active = new List<string>();
            foreach (var s in srcs)
            {
                if (s != null && s.isPlaying && s.volume > 0.001f)
                    active.Add($"{s.gameObject.name}:'{(s.clip != null ? s.clip.name : "OneShot")}'@vol={s.volume:F2}");
            }
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            Note($"[Audio @ {stage}] ListenerPresent={listener != null}, AudioListener.vol={AudioListener.volume:F2}, PlayingSources=[{(active.Count > 0 ? string.Join(", ", active) : "NONE")}]");
        }

        private void CaptureViewportPng(Camera cam, string fileName)
        {
            if (cam == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var changed = new List<(Canvas c, RenderMode rm, Camera wc, float pd)>();
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (c != null && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    changed.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = Mathf.Max(cam.nearClipPlane + 0.12f, 0.28f);
                }
            }
            Canvas.ForceUpdateCanvases();

            RenderTexture rt = new RenderTexture(1280, 720, 24);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            Destroy(rt);

            foreach (var x in changed)
            {
                if (x.c == null) continue;
                x.c.renderMode = x.rm;
                x.c.worldCamera = x.wc;
                x.c.planeDistance = x.pd;
            }
            Canvas.ForceUpdateCanvases();

            File.WriteAllBytes(Path.Combine(OutDir, fileName), tex.EncodeToPNG());
            Destroy(tex);
        }

        private void Note(string msg)
        {
            log.AppendLine($"[{Time.realtimeSinceStartup - startTimeRealtime,5:F1}s] {msg}");
            Debug.Log("[LivePlaytest] " + msg);
        }

        private void FinishAndExit(int code)
        {
            if (finished) return;
            finished = true;
            log.AppendLine();
            log.AppendLine($"=== RUNTIME WARNINGS ({warnings.Count}) ===");
            foreach (string w in warnings) log.AppendLine("  WARN: " + w);
            log.AppendLine();
            log.AppendLine($"=== RUNTIME ERRORS ({errors.Count}) ===");
            foreach (string e in errors) log.AppendLine("  ERR:  " + e);

            File.WriteAllText(Path.Combine(OutDir, "playtest_report.txt"), log.ToString());
            Debug.Log($"[LivePlaytest] Finished in {(Time.realtimeSinceStartup - startTimeRealtime):F1}s. Report saved to {OutDir}/playtest_report.txt");

            EditorApplication.isPlaying = false;
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
