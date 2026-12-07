using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Step G: Automated Offscreen 3D Icon Studio for Ashbound.
/// Renders crisp 128x128 transparent-background RGBA PNG icons with 3-point studio lighting
/// directly from every unique 3D prefab onto all ItemData, BuildableData, and Creature portraits!
/// NOTE: Must run WITHOUT -nographics so Unity uses the GPU renderer to capture pixels.
/// </summary>
public static class AshboundIconStudio
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string BuildablesDir = "Assets/Resources/Buildables";
    private const string ItemIconsDir = "Assets/Art/Icons/Generated/Items";
    private const string BuildableIconsDir = "Assets/Art/Icons/Generated/Buildables";
    private const string CreatureIconsDir = "Assets/Art/Icons/Generated/Creatures";
    private const int IconSize = 128;

    private static readonly Dictionary<string, string> ItemPrefabOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "campfire_item", "Assets/Prefabs/Generated/Structures/Campfire_Burning_Model.prefab" },
        { "crafting_table", "Assets/Prefabs/Generated/Structures/Worktable_Station_Prefab.prefab" },
        { "furnace_item", "Assets/Prefabs/Generated/Structures/Furnace_Station_Prefab.prefab" },
        { "purification_station_item", "Assets/Prefabs/Generated/Structures/Purification_Station_Prefab.prefab" },
        { "storage_chest", "Assets/Prefabs/Buildables/Storage_Chest_Prefab.prefab" },
        { "wooden_barricade", "Assets/Prefabs/Generated/Structures/WoodenBarricade_Prefab.prefab" },
        { "clean_meat", "Assets/Prefabs/Generated/Food/Drop_raw_poultry_Prefab.prefab" },
        { "cooked_meat", "Assets/Prefabs/Generated/Food/Drop_cooked_game_Prefab.prefab" },
        { "dried_meat", "Assets/Prefabs/Generated/Food/Drop_dried_game_Prefab.prefab" },
        { "corrupted_meat", "Assets/Prefabs/Generated/Food/Drop_corrupted_game_Prefab.prefab" },
    };

    [MenuItem("Tools/Ashbound/Step G: Render 3D Studio Icons for All Items & Buildables")]
    public static void RenderAllStudioIcons()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogError("[AshboundIconStudio] Cannot render 3D icons with -nographics enabled! Run Unity without -nographics.");
            return;
        }

        Directory.CreateDirectory(ItemIconsDir);
        Directory.CreateDirectory(BuildableIconsDir);
        Directory.CreateDirectory(CreatureIconsDir);

        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject camGo = new GameObject("StudioCamera");
        SceneManager.MoveGameObjectToScene(camGo, previewScene);
        Camera cam = camGo.AddComponent<Camera>();
        cam.scene = previewScene;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.orthographic = false;
        cam.fieldOfView = 28f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 120f;
        cam.cullingMask = ~0;

        // 3-Point Warm Studio Lighting Rig
        Light keyLight = CreateStudioLight(previewScene, "KeyLight", Quaternion.Euler(42f, -35f, 0f), new Color(1.00f, 0.96f, 0.88f), 2.1f);
        Light fillLight = CreateStudioLight(previewScene, "FillLight", Quaternion.Euler(20f, 130f, 0f), new Color(0.68f, 0.82f, 1.00f), 1.15f);
        Light rimLight = CreateStudioLight(previewScene, "RimLight", Quaternion.Euler(-25f, 175f, 0f), new Color(1.00f, 0.80f, 0.52f), 1.35f);

        RenderTexture rt = new RenderTexture(IconSize, IconSize, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        rt.Create();
        cam.targetTexture = rt;
        // Warm up URP SRP Batcher & CBuffer tables inside previewScene before capturing first icon (#0 apple)
        cam.Render();

        int renderedItems = 0;
        int renderedBuildables = 0;
        int renderedCreatures = 0;
        var createdPngPaths = new List<string>();

        try
        {
            // 1. All ItemData assets
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemData", new[] { ItemsDir });
            foreach (string guid in itemGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item == null || string.IsNullOrEmpty(item.itemId)) continue;

                GameObject modelPref = ResolveItemVisualPrefab(item);
                if (modelPref == null) continue;

                string pngPath = $"{ItemIconsDir}/icon_{item.itemId}.png";
                if (RenderPrefabToPng(previewScene, cam, rt, modelPref, pngPath, isStructure: ItemPrefabOverrides.ContainsKey(item.itemId)))
                {
                    createdPngPaths.Add(pngPath);
                    renderedItems++;
                }
            }

            // 2. All BuildableData assets
            string[] bdGuids = AssetDatabase.FindAssets("t:BuildableData", new[] { BuildablesDir });
            foreach (string guid in bdGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
                if (bd == null || bd.builtPrefab == null) continue;

                string id = string.IsNullOrEmpty(bd.buildableId) ? Path.GetFileNameWithoutExtension(path) : bd.buildableId;
                string pngPath = $"{BuildableIconsDir}/icon_build_{id}.png";
                if (RenderPrefabToPng(previewScene, cam, rt, bd.builtPrefab, pngPath, isStructure: true))
                {
                    createdPngPaths.Add(pngPath);
                    renderedBuildables++;
                }
            }

            // 3. Creature & Chicken Portraits
            string[] creaturePrefGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Generated/Creatures" });
            foreach (string guid in creaturePrefGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject pref = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pref == null) continue;
                string pngPath = $"{CreatureIconsDir}/icon_{pref.name}.png";
                if (RenderPrefabToPng(previewScene, cam, rt, pref, pngPath, isStructure: true))
                {
                    createdPngPaths.Add(pngPath);
                    renderedCreatures++;
                }
            }

            // Chicken FBX icons
            RenderFbxPortrait(previewScene, cam, rt, "Assets/Art/Models/Environment/chicken1.fbx", $"{CreatureIconsDir}/icon_Chicken_White.png", createdPngPaths);
            RenderFbxPortrait(previewScene, cam, rt, "Assets/Art/Models/Environment/chicken 2.fbx", $"{CreatureIconsDir}/icon_Chicken_Brown.png", createdPngPaths);
        }
        finally
        {
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(keyLight.gameObject);
            UnityEngine.Object.DestroyImmediate(fillLight.gameObject);
            UnityEngine.Object.DestroyImmediate(rimLight.gameObject);
            UnityEngine.Object.DestroyImmediate(camGo);
            EditorSceneManager.ClosePreviewScene(previewScene);
        }

        // Convert all rendered PNGs to crisp UI Sprites
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string pngPath in createdPngPaths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        // Assign Sprite icons back onto ItemData & BuildableData ScriptableObjects
        string[] allItemGuids = AssetDatabase.FindAssets("t:ItemData", new[] { ItemsDir });
        foreach (string guid in allItemGuids)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null || string.IsNullOrEmpty(item.itemId)) continue;
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ItemIconsDir}/icon_{item.itemId}.png");
            if (sp != null)
            {
                item.icon = sp;
                EditorUtility.SetDirty(item);
            }
        }

        string[] allBdGuids = AssetDatabase.FindAssets("t:BuildableData", new[] { BuildablesDir });
        foreach (string guid in allBdGuids)
        {
            string bdPath = AssetDatabase.GUIDToAssetPath(guid);
            BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(bdPath);
            if (bd == null) continue;
            string id = string.IsNullOrEmpty(bd.buildableId) ? Path.GetFileNameWithoutExtension(bdPath) : bd.buildableId;
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{BuildableIconsDir}/icon_build_{id}.png");
            if (sp != null)
            {
                bd.icon = sp;
                EditorUtility.SetDirty(bd);
            }
        }

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        Debug.Log($"[AshboundIconStudio] Rendered 3D studio icons -> Items:{renderedItems}, Buildables:{renderedBuildables}, Creatures:{renderedCreatures}");
    }

    private static void RenderFbxPortrait(Scene scene, Camera cam, RenderTexture rt, string fbxPath, string pngPath, List<string> outList)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx != null && RenderPrefabToPng(scene, cam, rt, fbx, pngPath, isStructure: true))
        {
            outList.Add(pngPath);
        }
    }

    private static GameObject ResolveItemVisualPrefab(ItemData item)
    {
        if (ItemPrefabOverrides.TryGetValue(item.itemId, out string overridePath))
        {
            GameObject ov = AssetDatabase.LoadAssetAtPath<GameObject>(overridePath);
            if (ov != null) return ov;
        }
        if (item.worldDropPrefab != null) return item.worldDropPrefab;

        // Safe name lookups in Generated & Legacy drop folders
        string[] candidatePaths =
        {
            $"Assets/Prefabs/Generated/Items/Drop_{item.itemId}_Prefab.prefab",
            $"Assets/Prefabs/Generated/Food/Drop_{item.itemId}_Prefab.prefab",
            $"Assets/Prefabs/Generated/Gear/Drop_{item.itemId}_Prefab.prefab",
            $"Assets/Resources/DropPrefabs/Drop_{char.ToUpperInvariant(item.itemId[0]) + item.itemId.Substring(1)}_Prefab.prefab",
            "Assets/Prefabs/Environment/Feather_Drop_Prefab.prefab"
        };
        foreach (string p in candidatePaths)
        {
            if (p.Contains("Feather_Drop_Prefab") && !item.itemId.Equals("feather", StringComparison.OrdinalIgnoreCase)) continue;
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (g != null) return g;
        }
        return null;
    }

    private static Light CreateStudioLight(Scene scene, string name, Quaternion rot, Color col, float intensity)
    {
        GameObject lgo = new GameObject(name);
        SceneManager.MoveGameObjectToScene(lgo, scene);
        lgo.transform.rotation = rot;
        Light l = lgo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = col;
        l.intensity = intensity;
        return l;
    }

    private static bool RenderPrefabToPng(Scene previewScene, Camera cam, RenderTexture rt, GameObject prefab, string pngPath, bool isStructure)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
        if (inst == null) return false;

        try
        {
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = isStructure ? Quaternion.Euler(0f, 32f, 0f) : Quaternion.Euler(10f, 38f, -10f);
            inst.SetActive(true);

            // Enable all child renderers (for multi-part objects like FeedingTrough FeedFill preview or closed gates)
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) r.enabled = false;
                else r.gameObject.SetActive(true);
            }
            foreach (Light l in inst.GetComponentsInChildren<Light>(true))
            {
                l.enabled = false;
            }

            Bounds b = CalculateBounds(inst);
            if (b.size.sqrMagnitude < 0.0001f)
            {
                b = new Bounds(Vector3.zero, Vector3.one * 0.5f);
            }

            float radius = b.extents.magnitude;
            float fovRad = cam.fieldOfView * Mathf.Deg2Rad;
            float dist = (radius / Mathf.Sin(fovRad * 0.5f)) * 1.15f;

            Vector3 viewDir = new Vector3(0.55f, 0.44f, 0.72f).normalized;
            cam.transform.position = b.center + viewDir * dist;
            cam.transform.LookAt(b.center, Vector3.up);

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            cam.Render();

            Texture2D tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            // Trim excess blank padding so tiny items fill ~80% of icon square nicely? Keep crisp centering + slight alpha boost!
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            try
            {
                File.WriteAllBytes(pngPath, png);
            }
            catch (IOException)
            {
                AssetDatabase.ReleaseCachedFileHandles();
                System.GC.Collect();
                System.GC.WaitForPendingFinalizers();
                try { File.WriteAllBytes(pngPath, png); } catch { return false; }
            }
            return true;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(inst);
        }
    }

    private static Bounds CalculateBounds(GameObject go)
    {
        Bounds bounds = new Bounds(go.transform.position, Vector3.zero);
        bool init = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (!init)
            {
                bounds = r.bounds;
                init = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }
        return bounds;
    }
}
