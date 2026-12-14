using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Full Ashbound QA & Build Validator (Step 8.2):
/// - Ensures every ItemData and BuildableData has a valid Sprite icon (auto-synthesizing crisp colored icons where missing).
/// - Validates AshboundAssetRegistry, all CraftingRecipes, all BuildableData prefabs/meshes/materials.
/// - Scans MainMenu.unity & SampleScene.unity for Missing Scripts and removes stale missing components if any.
/// - Audits runtime scripts for unguarded UnityEditor references.
/// - Runs a full Windows 64-bit Standalone Build (Builds/AshboundWin64/Ashbound.exe) and verifies Succeeded with 0 errors.
/// </summary>
public static class AshboundValidator
{
    private const string GeneratedIconsDir = "Assets/Art/Icons/Generated";

    private static readonly string[] RequiredCoreItems = new[]
    {
        "wood", "half_log", "stick", "stone", "rope", "lighter", "torch",
        "wooden_bow", "wooden_arrow", "poison_arrow", "wooden_spear", "feather",
        "fresh_milk", "leather", "wool", "coconut", "cactus_fruit", "sun_quartz",
        "glacial_ice", "frost_iron", "fur_cloak", "coal", "sulfur", "rare_crystal",
        "ship_core_1", "ship_core_2", "ship_core_3",
        "raw_poultry", "cooked_poultry", "dried_poultry", "corrupted_poultry",
        "raw_fish", "cooked_fish", "dried_fish", "corrupted_fish",
        "raw_beef", "cooked_beef", "dried_beef", "corrupted_beef",
        "raw_game", "cooked_game", "dried_game", "corrupted_game"
    };

    [MenuItem("Tools/Ashbound/Validate Project Only (No Build)")]
    public static int RunAuditOnlyNoBuild()
    {
        Debug.Log("=== [AshboundValidator] Starting Project Audit (NO BUILD) ===");

        AshboundPhase2CookPotSetup.SetupCookingPotMenu(silent: true);
        AshboundPhase3WoodSetup.SetupWoodAssets(true);
        AshboundVolumetricSetup.EnsureVolumetricFogFeature(silent: true);
        int missingFixedScripts = AuditAndCleanScenes();
        int generatedIcons = EnsureAllItemAndBuildableIcons();

        AshboundRegistryBuilder.SyncRegistry(silent: true);

        int errorCount = 0;
        errorCount += ValidateRegistryItems();
        errorCount += ValidateRecipes();
        errorCount += ValidateBuildables();
        errorCount += ValidateRuntimeScriptsHaveNoEditorLeaks();

        if (errorCount > 0)
        {
            Debug.LogError($"[AshboundValidator] Audit FAILED with {errorCount} error(s).");
        }
        else
        {
            Debug.Log($"[AshboundValidator] Asset/Scene/Script Audit PASSED with 0 errors! (Generated missing icons: {generatedIcons}, Cleaned missing scripts: {missingFixedScripts})");
        }
        return errorCount;
    }

    [MenuItem("Tools/Ashbound/Step 8.2: Validate Project & Build Windows QA")]
    public static void RunFullValidationAndBuildQA()
    {
        Debug.Log("=== [AshboundValidator] Starting Full Project Validation & Windows Build QA ===");

        AshboundDestructibleMeshSetup.EnsureReadableMeshes();
        AshboundPhase2CookPotSetup.SetupCookingPotMenu(silent: true);
        AshboundPhase3WoodSetup.SetupWoodAssets(true);
        AshboundVolumetricSetup.EnsureVolumetricFogFeature(silent: true);
        int missingFixedScripts = AuditAndCleanScenes();
        int generatedIcons = EnsureAllItemAndBuildableIcons();

        AshboundRegistryBuilder.SyncRegistry(silent: true);

        int errorCount = 0;
        errorCount += ValidateRegistryItems();
        errorCount += ValidateRecipes();
        errorCount += ValidateBuildables();
        errorCount += ValidateRuntimeScriptsHaveNoEditorLeaks();

        if (errorCount > 0)
        {
            Debug.LogError($"[AshboundValidator] Validation FAILED with {errorCount} error(s). Aborting Windows Build.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        Debug.Log($"[AshboundValidator] Asset/Scene/Script QA PASSED! (Generated missing icons: {generatedIcons}, Cleaned missing scripts: {missingFixedScripts})");

        RunWindowsStandaloneBuild();
    }

    [MenuItem("Tools/Ashbound/Regenerate All Smooth 3D Models + Icons + Build QA")]
    public static void RegenerateAllAndBuildQA()
    {
        Debug.Log("=== [AshboundValidator] Regenerating Smooth Steps B-F 3D Assets, Icons & Building QA ===");
        AshboundPhaseBModelsSetup.GenerateStepBModels();
        AshboundPhaseCModelsSetup.GenerateStepCModels();
        AshboundPhaseDModelsSetup.GenerateStepDModels();
        AshboundPhaseEWorldModelsSetup.GenerateStepEModels();
        AshboundPhaseFCreaturesSetup.GenerateStepFCreatures();
        AshboundIconStudio.RenderAllStudioIcons();
        RunFullValidationAndBuildQA();
    }

    [MenuItem("Tools/Ashbound/Inspect CHARACTER.fbx Hierarchy")]
    public static void InspectCharacterFbx()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/CHARACTER.fbx");
        if (prefab == null)
        {
            Debug.LogError("[CharInspect] CHARACTER.fbx not found!");
            return;
        }

        Debug.Log("=== [CharInspect] CHARACTER.fbx Hierarchy ===");
        foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
        {
            MeshFilter mf = t.GetComponent<MeshFilter>();
            SkinnedMeshRenderer smr = t.GetComponent<SkinnedMeshRenderer>();
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            string mats = "";
            if (smr != null && smr.sharedMaterials != null)
            {
                foreach (var m in smr.sharedMaterials) mats += (m != null ? m.name : "null") + ", ";
            }
            else if (mr != null && mr.sharedMaterials != null)
            {
                foreach (var m in mr.sharedMaterials) mats += (m != null ? m.name : "null") + ", ";
            }
            Debug.Log($"[CharInspect] Node='{t.name}' Parent='{(t.parent != null ? t.parent.name : "ROOT")}' MF={(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-")} SMR={(smr != null && smr.sharedMesh != null ? smr.sharedMesh.name : "-")} Mats=[{mats}] LocalRot={t.localRotation.eulerAngles} LocalScale={t.localScale}");
        }

        SkinnedMeshRenderer mainSmr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (mainSmr != null && mainSmr.sharedMesh != null)
        {
            Mesh m = mainSmr.sharedMesh;
            Debug.Log($"[CharInspect] MainMesh verts={m.vertexCount} subMeshes={m.subMeshCount} boundsCenter={m.bounds.center} boundsSize={m.bounds.size} boneCount={mainSmr.bones?.Length ?? 0}");
            for (int sm = 0; sm < m.subMeshCount; sm++)
            {
                Debug.Log($"[CharInspect] SubMesh[{sm}] tris={m.GetIndexCount(sm) / 3}");
            }
            GameObject inst = Object.Instantiate(prefab);
            inst.transform.position = Vector3.zero;
            Mesh baked = new Mesh();
            SkinnedMeshRenderer instSmr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
            instSmr.BakeMesh(baked);
            Vector3[] verts = baked.vertices;
            Vector3 mn = new Vector3(999, 999, 999), mx = new Vector3(-999, -999, -999);
            float headZSum = 0f; int headCount = 0;
            float headMinY = 999f, headMaxY = -999f, headMinZ = 999f, headMaxZ = -999f, headMaxX = -999f;
            float torsoMinX = 999f, torsoMaxX = -999f, torsoMinZ = 999f, torsoMaxZ = -999f;
            float waistMinX = 999f, waistMaxX = -999f, waistMinZ = 999f, waistMaxZ = -999f;
            foreach (var v in verts)
            {
                Vector3 wp = instSmr.transform.TransformPoint(v);
                mn = Vector3.Min(mn, wp);
                mx = Vector3.Max(mx, wp);
                if (wp.y > 1.50f && Mathf.Abs(wp.x) < 0.16f)
                {
                    headZSum += wp.z; headCount++;
                    if (wp.y < headMinY) headMinY = wp.y;
                    if (wp.y > headMaxY) headMaxY = wp.y;
                    if (wp.z < headMinZ) headMinZ = wp.z;
                    if (wp.z > headMaxZ) headMaxZ = wp.z;
                    if (Mathf.Abs(wp.x) > headMaxX) headMaxX = Mathf.Abs(wp.x);
                }
                else if (wp.y > 1.05f && wp.y < 1.38f && Mathf.Abs(wp.x) < 0.24f)
                {
                    torsoMinX = Mathf.Min(torsoMinX, wp.x); torsoMaxX = Mathf.Max(torsoMaxX, wp.x);
                    torsoMinZ = Mathf.Min(torsoMinZ, wp.z); torsoMaxZ = Mathf.Max(torsoMaxZ, wp.z);
                }
                else if (wp.y >= 0.85f && wp.y <= 1.05f && Mathf.Abs(wp.x) < 0.24f)
                {
                    waistMinX = Mathf.Min(waistMinX, wp.x); waistMaxX = Mathf.Max(waistMaxX, wp.x);
                    waistMinZ = Mathf.Min(waistMinZ, wp.z); waistMaxZ = Mathf.Max(waistMaxZ, wp.z);
                }
            }
            Debug.Log($"[CharInspect] WorldVerts Min={mn} Max={mx} Size={mx - mn}");
            Debug.Log($"[CharInspect] HeadStrict Y=[{headMinY:F3}..{headMaxY:F3}] Z=[{headMinZ:F3}..{headMaxZ:F3}] halfW={headMaxX:F3} meanZ={(headCount > 0 ? headZSum / headCount : 0f):F3} | Chest X=[{torsoMinX:F3}..{torsoMaxX:F3}] Z=[{torsoMinZ:F3}..{torsoMaxZ:F3}] | Waist X=[{waistMinX:F3}..{waistMaxX:F3}] Z=[{waistMinZ:F3}..{waistMaxZ:F3}]");
            Object.DestroyImmediate(baked);
            Object.DestroyImmediate(inst);
        }
    }

    [MenuItem("Tools/Ashbound/Inspect Scene & Mesh Diagnostics")]
    public static void InspectSceneAndMeshDiagnostics()
    {
        InspectCharacterFbx();

        string[] grassPaths = {
            "Assets/Art/Models/Environment/grass.fbx",
            "Assets/Art/Models/Environment/grass1.fbx",
            "Assets/Art/Models/Environment/grass2.fbx",
            "Assets/Art/Models/Environment/grass3.fbx"
        };
        foreach (string gp in grassPaths)
        {
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(gp);
            if (g == null) continue;
            foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null)
                    Debug.Log($"[GrassInspect] {gp} node={mf.name} rot={mf.transform.localRotation.eulerAngles} boundsMin={mf.sharedMesh.bounds.min} boundsMax={mf.sharedMesh.bounds.max} size={mf.sharedMesh.bounds.size}");
            }
        }

        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        foreach (string objName in new[] { "Campfire", "player", "Island_Desert_NorthEast", "Island_Arctic_NorthWest", "Bridge_To_Desert_Island", "Bridge_To_Arctic_Island", "Map4", "Terrain", "Grass_Patch_0", "Grass_Patch_1" })
        {
            GameObject go = GameObject.Find(objName);
            if (go != null)
            {
                Collider col = go.GetComponentInChildren<Collider>(true);
                Debug.Log($"[SceneInspect] {objName} pos={go.transform.position} rot={go.transform.rotation.eulerAngles} scale={go.transform.localScale} colBounds={(col != null ? col.bounds.ToString() : "none")}");
            }
        }

        TreeBiomeManager tbm = Object.FindAnyObjectByType<TreeBiomeManager>();
        if (tbm != null)
        {
            Debug.Log($"[SceneInspect] TBM terrainCol={(tbm.terrainCollider != null ? tbm.terrainCollider.name + " bounds=" + tbm.terrainCollider.bounds : "null")} targetTrees={tbm.targetTreeCount} activeTrees={tbm.GetActiveTreeCount()}");
        }
    }

    [MenuItem("Tools/Ashbound/Validate Assets Only (No Build)")]
    public static void ValidateAssetsOnlyMenu()
    {
        int missingFixedScripts = AuditAndCleanScenes();
        int generatedIcons = EnsureAllItemAndBuildableIcons();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        int errs = 0;
        errs += ValidateRegistryItems();
        errs += ValidateRecipes();
        errs += ValidateBuildables();
        errs += ValidateRuntimeScriptsHaveNoEditorLeaks();
        Debug.Log($"[AshboundValidator] ValidateAssetsOnly finished: errors={errs}, iconsGenerated={generatedIcons}, missingScriptsCleaned={missingFixedScripts}");
    }

    private static int ValidateRegistryItems()
    {
        int errors = 0;
        AshboundAssetRegistry reg = Resources.Load<AshboundAssetRegistry>(AshboundAssetRegistry.ResourcePath);
        if (reg == null)
        {
            Debug.LogError("[AshboundValidator] AshboundAssetRegistry.asset missing from Assets/Resources/!");
            return 1;
        }

        int present = 0;
        foreach (string id in RequiredCoreItems)
        {
            ItemData found = AshboundAssetRegistry.GetItem(id);
            if (found == null)
            {
                Debug.LogError($"[AshboundValidator] Missing required ItemData in registry: '{id}'");
                errors++;
            }
            else
            {
                present++;
                if (found.icon == null)
                {
                    Debug.LogError($"[AshboundValidator] ItemData '{id}' still has null icon!");
                    errors++;
                }
            }
        }
        Debug.Log($"[AshboundValidator] Registry Item Check: {present}/{RequiredCoreItems.Length} required items valid.");
        return errors;
    }

    private static int ValidateRecipes()
    {
        int errors = 0;
        int checkedCount = 0;
        string[] guids = AssetDatabase.FindAssets("t:CraftingRecipe", new[] { "Assets/ScriptableObjects/Recipes" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            CraftingRecipe r = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
            if (r == null) continue;
            checkedCount++;
            if (r.resultItem == null)
            {
                Debug.LogError($"[AshboundValidator] CraftingRecipe '{path}' has null resultItem!");
                errors++;
            }
            if (r.ingredients == null || r.ingredients.Count == 0)
            {
                Debug.LogError($"[AshboundValidator] CraftingRecipe '{path}' has no ingredients!");
                errors++;
            }
            else
            {
                for (int i = 0; i < r.ingredients.Count; i++)
                {
                    if (r.ingredients[i].item == null)
                    {
                        Debug.LogError($"[AshboundValidator] CraftingRecipe '{path}' has null ingredient at index {i}!");
                        errors++;
                    }
                }
            }
        }
        Debug.Log($"[AshboundValidator] Recipe Check: {checkedCount} recipes audited, {errors} error(s).");
        return errors;
    }

    private static int ValidateBuildables()
    {
        int errors = 0;
        BuildableData[] buildables = Resources.LoadAll<BuildableData>("Buildables");
        foreach (BuildableData bd in buildables)
        {
            if (bd == null) continue;
            if (bd.builtPrefab == null)
            {
                Debug.LogError($"[AshboundValidator] BuildableData '{bd.buildableId}' has null builtPrefab!");
                errors++;
                continue;
            }
            if (bd.icon == null)
            {
                Debug.LogError($"[AshboundValidator] BuildableData '{bd.buildableId}' has null icon!");
                errors++;
            }

            foreach (MeshFilter mf in bd.builtPrefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null)
                {
                    Debug.LogError($"[AshboundValidator] Buildable '{bd.buildableId}' prefab child '{mf.name}' has null sharedMesh!");
                    errors++;
                }
            }
            foreach (Renderer r in bd.builtPrefab.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterials == null || r.sharedMaterials.Length == 0 || r.sharedMaterials[0] == null)
                {
                    Debug.LogError($"[AshboundValidator] Buildable '{bd.buildableId}' prefab child '{r.name}' has missing material!");
                    errors++;
                }
            }
        }
        Debug.Log($"[AshboundValidator] Buildable Check: {buildables.Length} buildables audited, {errors} error(s).");
        return errors;
    }

    private static int AuditAndCleanScenes()
    {
        int totalRemoved = 0;
        string[] scenePaths = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/SampleScene.unity" };

        foreach (string scenePath in scenePaths)
        {
            if (!File.Exists(scenePath)) continue;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int removedInScene = 0;

            GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            foreach (GameObject go in allObjs)
            {
                if (go == null) continue;
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (count > 0)
                {
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                    removedInScene += count;
                }
            }

            if (removedInScene > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                totalRemoved += removedInScene;
            }
            Debug.Log($"[AshboundValidator] Scene '{scenePath}' audited (cleaned {removedInScene} missing scripts).");
        }
        return totalRemoved;
    }

    private static int ValidateRuntimeScriptsHaveNoEditorLeaks()
    {
        int errors = 0;
        string[] files = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
        foreach (string f in files)
        {
            string[] lines = File.ReadAllLines(f);
            int editorDepth = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t.StartsWith("#if") && t.Contains("UNITY_EDITOR")) editorDepth++;
                else if (t.StartsWith("#endif") && editorDepth > 0) editorDepth--;
                else if (editorDepth == 0 && (t.StartsWith("using UnityEditor") || t.Contains("AssetDatabase.")))
                {
                    Debug.LogError($"[AshboundValidator] Unguarded UnityEditor usage in '{f}:{i + 1}': {t}");
                    errors++;
                }
            }
        }
        Debug.Log($"[AshboundValidator] Runtime Script Check: {files.Length} runtime scripts audited, {errors} leak(s).");
        return errors;
    }

    private static int EnsureAllItemAndBuildableIcons()
    {
        Directory.CreateDirectory(GeneratedIconsDir);
        int created = 0;

        string[] itemGuids = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/ScriptableObjects/Items" });
        foreach (string guid in itemGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null || item.icon != null) continue;

            Color tint = PickIconColor(item.itemId);
            item.icon = CreateOrLoadGeneratedIcon($"icon_{item.itemId}", tint);
            EditorUtility.SetDirty(item);
            created++;
        }

        BuildableData[] buildables = Resources.LoadAll<BuildableData>("Buildables");
        foreach (BuildableData bd in buildables)
        {
            if (bd == null || bd.icon != null) continue;
            Color tint = PickIconColor(bd.buildableId);
            bd.icon = CreateOrLoadGeneratedIcon($"icon_build_{bd.buildableId}", tint);
            EditorUtility.SetDirty(bd);
            created++;
        }

        if (created > 0) AssetDatabase.SaveAssets();
        return created;
    }

    private static Sprite CreateOrLoadGeneratedIcon(string fileName, Color tint)
    {
        string texPath = $"{GeneratedIconsDir}/{fileName}.png";
        if (!File.Exists(texPath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color border = Color.Lerp(tint, Color.black, 0.45f);
            Color highlight = Color.Lerp(tint, Color.white, 0.35f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 4 || x >= size - 4 || y < 4 || y >= size - 4;
                    bool isCorner = (x < 6 && y < 6) || (x >= size - 6 && y < 6) || (x < 6 && y >= size - 6) || (x >= size - 6 && y >= size - 6);
                    if (isCorner) tex.SetPixel(x, y, Color.clear);
                    else if (isBorder) tex.SetPixel(x, y, border);
                    else tex.SetPixel(x, y, Color.Lerp(tint, highlight, (float)y / size));
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
    }

    private static Color PickIconColor(string id)
    {
        string k = (id ?? "").ToLowerInvariant();
        if (k.Contains("fire") || k.Contains("lighter") || k.Contains("torch")) return new Color(0.95f, 0.48f, 0.14f);
        if (k.Contains("corrupted")) return new Color(0.55f, 0.16f, 0.28f);
        if (k.Contains("raw") || k.Contains("cooked") || k.Contains("dried") || k.Contains("soup") || k.Contains("stew")) return new Color(0.84f, 0.36f, 0.28f);
        if (k.Contains("ice") || k.Contains("frost") || k.Contains("blue") || k.Contains("ship_core_3")) return new Color(0.32f, 0.78f, 0.96f);
        if (k.Contains("quartz") || k.Contains("sulfur") || k.Contains("gold") || k.Contains("ship_core_2")) return new Color(0.95f, 0.76f, 0.20f);
        if (k.Contains("wood") || k.Contains("log") || k.Contains("bow") || k.Contains("spear") || k.Contains("gate")) return new Color(0.58f, 0.40f, 0.22f);
        if (k.Contains("wool") || k.Contains("milk") || k.Contains("egg")) return new Color(0.94f, 0.92f, 0.86f);
        if (k.Contains("fur") || k.Contains("leather")) return new Color(0.48f, 0.32f, 0.22f);
        return new Color(0.42f, 0.68f, 0.44f);
    }

    private static void RunWindowsStandaloneBuild()
    {
        var scenesList = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.enabled && !string.IsNullOrEmpty(s.path)) scenesList.Add(s.path);
        }
        if (scenesList.Count == 0)
        {
            if (File.Exists("Assets/Scenes/MainMenu.unity")) scenesList.Add("Assets/Scenes/MainMenu.unity");
            if (File.Exists("Assets/Scenes/SampleScene.unity")) scenesList.Add("Assets/Scenes/SampleScene.unity");
        }

        string buildDir = "Builds/AshboundWin64";
        Directory.CreateDirectory(buildDir);
        string exePath = $"{buildDir}/Ashbound.exe";

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenesList.ToArray(),
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        Debug.Log($"[AshboundValidator] Windows64 Build Result: {summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Size={summary.totalSize / (1024 * 1024)} MB, Path={summary.outputPath}");

        if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
        {
            Debug.LogError($"[AshboundValidator] Windows Standalone Build FAILED ({summary.result})!");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
