using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor tool that constructs the Rescue Ship Prefab and sets it up in the scene:
/// - Scales the ship FBX model to 0.05f (~21m length, 7m beam, 20m mast) for realistic human player proportions.
/// - Applies rich stylized materials to hull and sails.
/// - Sets up solid walkable deck colliders, safety railings, and boarding ramp.
/// - Attaches ShipSailAnimation for wind billowing on FLG 1 and FLG 2.
/// - Configures moving platform controller and Day 10 sea voyage approach.
/// </summary>
public static class SetupRescueShip
{
    private const string PREFAB_DIR = "Assets/Prefabs/Environment";
    private const string MAT_DIR = "Assets/Art/Materials/Environment";
    private const string FBX_PATH = "Assets/Art/Models/Environment/the ship.fbx";

    [MenuItem("Tools/Ashbound/🚢 Setup Rescue Ship & Sails")]
    public static void ExecuteSetup()
    {
        Debug.Log("[SetupRescueShip] Building Rescue Ship Prefab & Scene Setup...");

        if (!Directory.Exists(PREFAB_DIR)) Directory.CreateDirectory(PREFAB_DIR);
        if (!Directory.Exists(MAT_DIR)) Directory.CreateDirectory(MAT_DIR);

        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
        if (fbx == null)
        {
            Debug.LogError($"[SetupRescueShip] FBX not found at {FBX_PATH}");
            EditorUtility.DisplayDialog("Error", $"Could not find {FBX_PATH}!", "OK");
            return;
        }

        // Materials
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = CreateOrLoadMaterial($"{MAT_DIR}/Ship_Wood_Mat.mat", litShader, new Color(0.38f, 0.24f, 0.14f), 0.25f);
        Material sailMat = CreateOrLoadMaterial($"{MAT_DIR}/Ship_Sail_Mat.mat", litShader, new Color(0.92f, 0.89f, 0.82f), 0.10f);

        // Root GameObject
        GameObject root = new GameObject("Rescue_Ship");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;

        // Visual Child instantiated from FBX
        GameObject visualModel = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
        visualModel.name = "Ship_Visual";
        visualModel.transform.localPosition = Vector3.zero;
        visualModel.transform.localRotation = Quaternion.identity;
        visualModel.transform.localScale = Vector3.one * 0.05f; // Perfectly proportioned human-scale 21m ship

        // Apply materials to visual renderers
        Renderer[] allRenderers = visualModel.GetComponentsInChildren<Renderer>(true);
        Transform sail1Transform = null;
        Transform sail2Transform = null;

        foreach (var rend in allRenderers)
        {
            string n = rend.gameObject.name.ToUpper();
            if (n.Contains("FLG 1") || n.Contains("FLG1") || n.Contains("SAIL 1") || n.Contains("SAIL1"))
            {
                sail1Transform = rend.transform;
                rend.sharedMaterial = sailMat;
            }
            else if (n.Contains("FLG 2") || n.Contains("FLG2") || n.Contains("SAIL 2") || n.Contains("SAIL2"))
            {
                sail2Transform = rend.transform;
                rend.sharedMaterial = sailMat;
            }
            else
            {
                rend.sharedMaterial = woodMat;
            }
        }

        // Sail Animation
        ShipSailAnimation sailAnim = root.AddComponent<ShipSailAnimation>();
        sailAnim.sail1 = sail1Transform;
        sailAnim.sail2 = sail2Transform;
        sailAnim.FindSailsIfNull();

        // Walkable Colliders Container
        GameObject collidersObj = new GameObject("Colliders_And_Platform");
        collidersObj.transform.SetParent(root.transform, false);

        // Main Deck Walkable Collider
        BoxCollider deckCol = collidersObj.AddComponent<BoxCollider>();
        deckCol.center = new Vector3(0f, 0.65f, 0.5f);
        deckCol.size = new Vector3(5.6f, 0.35f, 14.5f);

        // Poop Deck (Raised Stern) Walkable Collider
        BoxCollider poopDeckCol = collidersObj.AddComponent<BoxCollider>();
        poopDeckCol.center = new Vector3(0f, 1.45f, -5.5f);
        poopDeckCol.size = new Vector3(5.2f, 0.35f, 5.0f);

        // Port & Starboard Safety Railings
        BoxCollider leftRail = collidersObj.AddComponent<BoxCollider>();
        leftRail.center = new Vector3(-2.85f, 1.4f, 0f);
        leftRail.size = new Vector3(0.4f, 1.6f, 16.5f);

        BoxCollider rightRail = collidersObj.AddComponent<BoxCollider>();
        rightRail.center = new Vector3(2.85f, 1.4f, 0f);
        rightRail.size = new Vector3(0.4f, 1.6f, 16.5f);

        // Bow Railing
        BoxCollider bowRail = collidersObj.AddComponent<BoxCollider>();
        bowRail.center = new Vector3(0f, 1.6f, 8.5f);
        bowRail.size = new Vector3(4.0f, 1.8f, 1.0f);

        // Stern Railing
        BoxCollider sternRail = collidersObj.AddComponent<BoxCollider>();
        sternRail.center = new Vector3(0f, 2.2f, -8.2f);
        sternRail.size = new Vector3(4.5f, 1.6f, 0.8f);

        // Boarding Ladder / Stern Ramp (allows walking directly up from water / sand onto deck)
        GameObject rampObj = new GameObject("Boarding_Ramp");
        rampObj.transform.SetParent(collidersObj.transform, false);
        rampObj.transform.localPosition = new Vector3(0f, 0.15f, -9.8f);
        rampObj.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
        BoxCollider rampCol = rampObj.AddComponent<BoxCollider>();
        rampCol.size = new Vector3(2.4f, 0.25f, 4.2f);

        // Platform Trigger for smooth CharacterController motion inheritance
        GameObject triggerObj = new GameObject("Deck_Platform_Trigger");
        triggerObj.transform.SetParent(collidersObj.transform, false);
        BoxCollider triggerCol = triggerObj.AddComponent<BoxCollider>();
        triggerCol.isTrigger = true;
        triggerCol.center = new Vector3(0f, 2.2f, 0f);
        triggerCol.size = new Vector3(7.0f, 4.0f, 20f);

        ShipPlatformController platformCtrl = triggerObj.AddComponent<ShipPlatformController>();
        platformCtrl.shipRoot = root.transform;

        // Escape & Interaction Trigger at the Helm / Ship's Center
        SphereCollider escapeTrigger = root.AddComponent<SphereCollider>();
        escapeTrigger.radius = 4.2f;
        escapeTrigger.center = new Vector3(0f, 1.5f, -2.5f);
        escapeTrigger.isTrigger = true;

        // RescueShip logic component
        RescueShip shipScript = root.AddComponent<RescueShip>();
        shipScript.shipName = "The Rescue Barkas";
        shipScript.startOceanPosition = new Vector3(560f, 0.35f, 560f);
        shipScript.arrivalBeachPosition = new Vector3(185f, 0.35f, 185f);
        shipScript.arrivalRotationEuler = new Vector3(0f, 225f, 0f);

        // Set Layer to Interactable
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            root.layer = interactLayer;
        }

        // Save Prefab
        string prefabPath = $"{PREFAB_DIR}/Rescue_Ship_Prefab.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"[SetupRescueShip] Created Rescue Ship Prefab at {prefabPath}");

        // Place in Scene
        PlaceShipInActiveScene(savedPrefab);

        EditorUtility.DisplayDialog("Rescue Ship Complete!",
            "The Rescue Ship has been built and placed in the scene!\n\n" +
            "• Scale: ~21m length, 7m beam (human-proportioned)\n" +
            "• Sails: Billowing wind animation active on FLG 1 & FLG 2\n" +
            "• Voyage: Visible on the horizon from Day 1, sailing closer each day to dock at the beach on Day 10!\n" +
            "• Deck: Solid walkable colliders, boarding ramp, and moving platform physics attached.",
            "Awesome!");
    }

    private static void PlaceShipInActiveScene(GameObject shipPrefab)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded) return;

        // Remove any old ship instance if present
        RescueShip existing = UnityEngine.Object.FindAnyObjectByType<RescueShip>();
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject shipObj = (GameObject)PrefabUtility.InstantiatePrefab(shipPrefab);
        shipObj.name = "--- RESCUE SHIP ---";
        Undo.RegisterCreatedObjectUndo(shipObj, "Spawn Rescue Ship");

        RescueShip ship = shipObj.GetComponent<RescueShip>();
        if (ship != null)
        {
            // Initial position based on current game day
            shipObj.transform.position = ship.startOceanPosition;
        }

        // Link with Day10EscapeManager if present in scene
        Day10EscapeManager escapeMgr = UnityEngine.Object.FindAnyObjectByType<Day10EscapeManager>();
        if (escapeMgr != null)
        {
            Undo.RecordObject(escapeMgr, "Link Rescue Ship to Escape Manager");
            escapeMgr.rescueShipObject = shipObj;
            EditorUtility.SetDirty(escapeMgr);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupRescueShip] Successfully placed Rescue Ship in active scene and saved!");
    }

    private static Material CreateOrLoadMaterial(string path, Shader shader, Color baseColor, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }
}

