using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the live 3D Dusk Beach Campfire MainMenu.unity scene (Step 7.3.1)
/// and configures EditorBuildSettings (MainMenu = 0, SampleScene = 1).
/// </summary>
public static class AshboundPhase7MainMenuSetup
{
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MatDir = "Assets/Art/Materials/MainMenu";

    [MenuItem("Tools/Ashbound/Step 7.3: Build 3D Live Main Menu Scene")]
    public static void BuildMainMenuSceneMenu()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(MatDir);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Dusk Sky & Fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.fogColor = new Color(0.11f, 0.13f, 0.22f);
        RenderSettings.ambientLight = new Color(0.24f, 0.26f, 0.36f);

        // Warm Sunset / Dusk Directional Light
        GameObject sunObj = new GameObject("DuskSun");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.62f, 0.36f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sunObj.transform.rotation = Quaternion.Euler(18f, -145f, 0f);

        Material sandMat = GetOrCreateMat("Menu_Sand", new Color(0.72f, 0.62f, 0.40f));
        Material oceanMat = GetOrCreateMat("Menu_Ocean", new Color(0.06f, 0.16f, 0.28f));
        Material woodMat = GetOrCreateMat("Menu_Wood", new Color(0.38f, 0.22f, 0.12f));
        Material stoneMat = GetOrCreateMat("Menu_Stone", new Color(0.32f, 0.32f, 0.35f));

        // Beach Island & Ocean Backdrop (Decorated dynamically at runtime with real Island 1 prefabs)
        CreateProp("OceanPlane", PrimitiveType.Cube, new Vector3(0f, -0.45f, 0f), new Vector3(260f, 0.5f, 260f), Quaternion.identity, oceanMat);
        CreateProp("BeachCove", PrimitiveType.Cylinder, new Vector3(0f, -0.1f, 0f), new Vector3(26f, 0.5f, 26f), Quaternion.identity, sandMat);

        // Anchor Stones around Center Campfire
        CreateProp("BeachBoulderL", PrimitiveType.Cube, new Vector3(-5.2f, 0.8f, 4.4f), new Vector3(2.8f, 1.8f, 2.4f), Quaternion.Euler(0f, 24f, 0f), stoneMat);
        CreateProp("BeachBoulderR", PrimitiveType.Cube, new Vector3(5.6f, 0.6f, -3.8f), new Vector3(2.2f, 1.4f, 2.0f), Quaternion.Euler(0f, -18f, 0f), stoneMat);

        // Center Beach Campfire + Fire Stones + Driftwood Seat
        GameObject fireFocus = new GameObject("BeachCampfire");
        fireFocus.transform.position = Vector3.zero;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * (360f / 8f) * Mathf.Deg2Rad;
            CreateProp($"FireStone_{i}", PrimitiveType.Cube, new Vector3(Mathf.Cos(ang) * 0.95f, 0.24f, Mathf.Sin(ang) * 0.95f),
                new Vector3(0.45f, 0.35f, 0.45f), Quaternion.Euler(0f, i * 45f, 0f), stoneMat, fireFocus.transform);
        }
        CreateProp("FireLogA", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.24f, 0.9f, 0.24f), Quaternion.Euler(0f, 25f, 75f), woodMat, fireFocus.transform);
        CreateProp("FireLogB", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.24f, 0.9f, 0.24f), Quaternion.Euler(0f, -65f, 75f), woodMat, fireFocus.transform);
        CreateProp("DriftwoodBench", PrimitiveType.Cylinder, new Vector3(2.6f, 0.32f, 1.4f), new Vector3(0.42f, 1.5f, 0.42f), Quaternion.Euler(90f, 55f, 0f), woodMat);

        // Emissive Flame Core + Warm Flickering Point Light
        Material flameMat = GetOrCreateMat("Menu_FlameGlow", new Color(1.0f, 0.45f, 0.10f));
        flameMat.EnableKeyword("_EMISSION");
        flameMat.SetColor("_EmissionColor", new Color(1.0f, 0.50f, 0.12f) * 2.4f);
        CreateProp("FlameCore", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.62f, 1.05f, 0.62f), Quaternion.identity, flameMat, fireFocus.transform);

        GameObject fireLightGo = new GameObject("CampfireLight");
        fireLightGo.transform.SetParent(fireFocus.transform, false);
        fireLightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        Light fireLight = fireLightGo.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1.0f, 0.56f, 0.18f);
        fireLight.range = 18f;
        fireLight.intensity = 3.5f;

        // Orbiting Camera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.11f, 0.18f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(6.5f, 2.8f, 4.2f);
        camGo.transform.LookAt(Vector3.up * 0.5f);

        // Controller
        GameObject ctrlGo = new GameObject("MainMenuController");
        AshboundMainMenuController ctrl = ctrlGo.AddComponent<AshboundMainMenuController>();
        ctrl.orbitFocus = fireFocus.transform;
        ctrl.menuCamera = cam;
        ctrl.campfireFlickerLight = fireLight;

        EditorSceneManager.SaveScene(scene, MenuScenePath);
        UpdateBuildSettings();

        Debug.Log("[AshboundPhase7MainMenuSetup] Built MainMenu.unity & updated EditorBuildSettings (MainMenu=0, SampleScene=1)!");
    }

    private static void UpdateBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        if (File.Exists(MenuScenePath)) scenes.Add(new EditorBuildSettingsScene(MenuScenePath, true));
        if (File.Exists(GameplayScenePath)) scenes.Add(new EditorBuildSettingsScene(GameplayScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Material GetOrCreateMat(string name, Color color)
    {
        string path = $"{MatDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(s) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateProp(string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Quaternion rot,
        Material mat, Transform parent = null)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}
