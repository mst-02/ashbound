using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// Constructs the 3 seamless, walk-in 3D Caves across the Ashbound archipelago (Step 6.2):
/// - Cave #1 (Home Island): Coal + Iron + 1 Cave Monster
/// - Cave #2 (Desert Island): Sulfur + Coal + 2 Cave Monsters
/// - Cave #3 (Arctic Island): Iron + Rare Crystals + 2 Cave Monsters + Puzzle-Locked Vault (Lighter #3 & Ship Core #3)
/// Built seamlessly flush on each island with solid cave colliders, stalactites, crystal lighting, and NavMeshSurface.
/// </summary>
public class SeamlessCaveSystem : MonoBehaviour
{
    public static SeamlessCaveSystem Instance { get; private set; }

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null)
        {
            Instance.EnsureAllThreeCavesExist();
            return;
        }
        SeamlessCaveSystem existing = FindAnyObjectByType<SeamlessCaveSystem>();
        if (existing != null)
        {
            Instance = existing;
            existing.EnsureAllThreeCavesExist();
            return;
        }
        GameObject host = new GameObject("SeamlessCaveSystem");
        SeamlessCaveSystem created = host.AddComponent<SeamlessCaveSystem>();
        Instance = created;
        created.EnsureAllThreeCavesExist();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        EnsureAllThreeCavesExist();
    }

    public void EnsureAllThreeCavesExist()
    {
        PlugMountainPassTerrainHoles();

        // Island 1 Cave #1: Deep Twin-Peak Cliffside Iron & Coal Cavern (tucked right into 30m mountain wall!)
        if (NeedsRebuild("Cave_1_IronCavern"))
        {
            BuildCave(
                "Cave_1_IronCavern",
                new Vector2(54f, -34f),
                new Vector2(44f, -10f),
                new Color(0.19f, 0.19f, 0.21f),
                new Color(0.95f, 0.65f, 0.25f),
                CaveOreKind.Iron,
                CaveOreKind.Coal,
                monsterCount: 4,
                hasPuzzleVault: false,
                shovelSealed: false,
                pickaxeSealed: true,
                descendingBurrow: false
            );
        }

        // Island 1 Cave #2: Hidden Low Subterranean Burrow with REAL cutout pit in Island 1 Mesh!
        if (NeedsRebuild("Cave_1B_SmugglerHollow"))
        {
            BuildCave(
                "Cave_1B_SmugglerHollow",
                new Vector2(-22f, 54f),
                new Vector2(12f, 75f),
                new Color(0.17f, 0.20f, 0.19f),
                new Color(0.32f, 0.92f, 0.68f),
                CaveOreKind.Iron,
                CaveOreKind.RareCrystal,
                monsterCount: 4,
                hasPuzzleVault: false,
                shovelSealed: true,
                pickaxeSealed: false,
                descendingBurrow: true
            );
        }

        if (GameObject.Find("Island_Desert_NorthEast") != null && NeedsRebuild("Cave_2_BrimstoneGrotto"))
        {
            BuildCave(
                "Cave_2_BrimstoneGrotto",
                new Vector2(274f, 252f),
                new Vector2(250f, 270f),
                new Color(0.38f, 0.24f, 0.16f),
                new Color(1.0f, 0.50f, 0.14f),
                CaveOreKind.Sulfur,
                CaveOreKind.Coal,
                monsterCount: 2,
                hasPuzzleVault: false,
                shovelSealed: false
            );
        }

        if (GameObject.Find("Island_Arctic_NorthWest") != null && GameObject.Find("Cave_3_ArcticRuneVault") == null)
        {
            BuildCave(
                "Cave_3_ArcticRuneVault",
                new Vector2(-174f, 286f),
                new Vector2(-150f, 270f),
                new Color(0.22f, 0.30f, 0.38f),
                new Color(0.32f, 0.82f, 1.0f),
                CaveOreKind.RareCrystal,
                CaveOreKind.Iron,
                monsterCount: 2,
                hasPuzzleVault: true,
                shovelSealed: false
            );
        }

        if (GameObject.Find("Island_Volcanic_SouthEast") != null && GameObject.Find("Cave_4_ObsidianCaldera") == null)
        {
            BuildCave(
                "Cave_4_ObsidianCaldera",
                new Vector2(336f, -172f),
                new Vector2(315f, -155f),
                new Color(0.14f, 0.12f, 0.13f),
                new Color(1.0f, 0.36f, 0.08f),
                CaveOreKind.RareCrystal,
                CaveOreKind.Sulfur,
                monsterCount: 2,
                hasPuzzleVault: false,
                shovelSealed: false
            );
        }
    }

    private static void PlugMountainPassTerrainHoles()
    {
        if (GameObject.Find("TwinPeak_Pass_HolePlug") != null) return;
        GameObject plugRoot = new GameObject("TwinPeak_Pass_HolePlug");
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material slateMat = new Material(sh) { color = new Color(0.26f, 0.25f, 0.22f) };
        slateMat.SetFloat("_Smoothness", 0.05f);

        int patched = 0;
        for (int gx = -68; gx <= 70; gx += 6)
        {
            for (int gz = -68; gz <= 10; gz += 6)
            {
                Vector3 sample = new Vector3(gx, 95f, gz);
                if (Physics.Raycast(sample, Vector3.down, out RaycastHit h, 140f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!WorldDropHelper.IsWaterCollider(h.collider) && h.point.y >= 2.2f) continue;
                }
                int solidNeighbors = 0;
                Vector2[] dirs = { new(10f, 0f), new(-10f, 0f), new(0f, 10f), new(0f, -10f) };
                float avgY = 0f;
                foreach (var d in dirs)
                {
                    if (Physics.Raycast(new Vector3(gx + d.x, 95f, gz + d.y), Vector3.down, out RaycastHit nh, 140f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!WorldDropHelper.IsWaterCollider(nh.collider) && nh.point.y > 5.0f)
                        {
                            solidNeighbors++;
                            avgY += nh.point.y;
                        }
                    }
                }
                if (solidNeighbors >= 2)
                {
                    float targetY = avgY / solidNeighbors;
                    GameObject slab = CreateSlab(plugRoot.transform, $"MountainPassPlug_{patched++}",
                        new Vector3(gx, targetY - 1.5f, gz), new Vector3(11.5f, 3.2f, 11.5f), Quaternion.identity, slateMat);
                    slab.isStatic = true;
                }
            }
        }
    }

    private static bool NeedsRebuild(string caveName)
    {
        GameObject existing = GameObject.Find(caveName);
        if (existing == null) return true;
        if (existing.transform.Find("CaveLayout_V5") != null) return false;
        existing.name = caveName + "_LegacyRemoved";
        existing.SetActive(false);
        if (Application.isPlaying) Destroy(existing);
        else DestroyImmediate(existing);
        return true;
    }

    private void BuildCave(string caveName, Vector2 portalXZ, Vector2 lookTargetXZ, Color stoneColor, Color crystalColor,
        CaveOreKind primaryOre, CaveOreKind secondaryOre, int monsterCount, bool hasPuzzleVault,
        bool shovelSealed = false, bool pickaxeSealed = false, bool descendingBurrow = false)
    {
        Vector3 groundPos = SampleGroundPoint(portalXZ);
        Vector3 faceTarget = new Vector3(lookTargetXZ.x, groundPos.y, lookTargetXZ.y);
        Vector3 outDir = (faceTarget - groundPos);
        outDir.y = 0f;
        if (outDir.sqrMagnitude < 0.01f) outDir = Vector3.forward;
        outDir.Normalize();

        GameObject root = new GameObject(caveName);
        root.transform.SetParent(transform);
        root.transform.position = groundPos - Vector3.up * 0.55f;
        // Forward points INSIDE the cave (-outDir)
        root.transform.rotation = Quaternion.LookRotation(-outDir, Vector3.up);
        new GameObject("CaveLayout_V5").transform.SetParent(root.transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = new Material(shader) { color = stoneColor };
        stoneMat.SetFloat("_Smoothness", 0.06f);
        Material floorMat = new Material(shader) { color = stoneColor * 0.78f };
        floorMat.SetFloat("_Smoothness", 0.06f);
        Material crystalMat = new Material(shader) { color = crystalColor };
        crystalMat.EnableKeyword("_EMISSION");
        crystalMat.SetColor("_EmissionColor", crystalColor * 1.4f);

        float dropY = descendingBurrow ? -6.2f : -1.2f;
        float mainZ = descendingBurrow ? 27.5f : 26.5f;
        float roofH = descendingBurrow ? 6.4f : 7.8f;

        if (descendingBurrow)
        {
            CreateSlab(root.transform, "Cave_Floor_DescentRamp", new Vector3(0f, -3.55f, 7.6f), new Vector3(6.8f, 2.6f, 19.0f), Quaternion.Euler(20.5f, 0f, 0f), floorMat);
        }
        else
        {
            CreateSlab(root.transform, "Cave_Floor_Ramp", new Vector3(0f, -1.25f, -2.0f), new Vector3(8.5f, 2.6f, 5.5f), Quaternion.Euler(-7f, 0f, 0f), floorMat);
            CreateSlab(root.transform, "Cave_Floor_Tunnel", new Vector3(0f, -1.6f, 8.8f), new Vector3(14.5f, 3.0f, 21.0f), Quaternion.Euler(3.5f, 0f, 0f), floorMat);
        }
        CreateSlab(root.transform, "Cave_MouthApron_L", new Vector3(-7.4f, -0.8f, 1.8f), new Vector3(8.2f, 4.8f, 10.5f), Quaternion.Euler(4f, 14f, 0f), stoneMat);
        CreateSlab(root.transform, "Cave_MouthApron_R", new Vector3(7.4f, -0.8f, 1.8f), new Vector3(8.2f, 4.8f, 10.5f), Quaternion.Euler(4f, -14f, 0f), stoneMat);
        CreateSlab(root.transform, "Cave_MouthApron_Sill", new Vector3(0f, -1.6f, 0.2f), new Vector3(17.5f, 2.4f, 9.5f), Quaternion.identity, floorMat);

        // Grand cavernous Main Hall + Wide Alcove Wings + Deep Chamber + continuous sub-floor safety bedrock!
        CreateSlab(root.transform, "Cave_Floor_MainHall", new Vector3(0f, dropY - 1.1f, mainZ), new Vector3(26.0f, 3.0f, 29.0f), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Floor_LeftWing", new Vector3(-16.5f, dropY - 1.1f, mainZ), new Vector3(15.0f, 3.0f, 16.0f), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Floor_RightWing", new Vector3(16.5f, dropY - 1.1f, mainZ + 2.0f), new Vector3(15.0f, 3.0f, 16.0f), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Floor_DeepChamber", new Vector3(0f, dropY - 1.1f, mainZ + 20.5f), new Vector3(20.0f, 3.0f, 18.0f), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Foundation_Bedrock", new Vector3(0f, dropY - 2.6f, mainZ + 8.5f), new Vector3(50.0f, 2.2f, 52.0f), Quaternion.identity, floorMat);

        // Clear any trees or grass tufts blocking the cave mouth or sticking into the granite brow
        foreach (TreeGathering tree in FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude))
        {
            if (tree == null) continue;
            float distPortal = Vector3.Distance(tree.transform.position, groundPos);
            float distApproach = Vector3.Distance(tree.transform.position, groundPos + outDir * 4.5f);
            if (distPortal < 7.2f || distApproach < 5.5f)
            {
                tree.gameObject.SetActive(false);
            }
        }
        GameObject grassContainer = GameObject.Find("--- GRASS CONTAINER ---");
        if (grassContainer != null)
        {
            foreach (Transform gt in grassContainer.transform)
            {
                if (gt == null) continue;
                Vector2 flatDelta = new Vector2(gt.position.x - groundPos.x, gt.position.z - groundPos.z);
                if (flatDelta.sqrMagnitude < 52f) // ~7.2m radius around cave mouth/walls
                {
                    gt.gameObject.SetActive(false);
                }
            }
        }

        // 2. Sculpted Organic Cave Boulder Archway + Flanking Crag Boulders (low sunken entrance for burrow!)
        GameObject boulderArchPref = AshboundAssetRegistry.GetPrefab("Cave_BoulderArch_3D");
        if (boulderArchPref != null)
        {
            GameObject bArch = Instantiate(boulderArchPref, root.transform);
            bArch.name = "Cave_SculptedBoulderArch";
            bArch.transform.localPosition = descendingBurrow ? new Vector3(0f, -0.75f, -0.2f) : new Vector3(0f, -0.60f, -0.2f);
            bArch.transform.localScale = descendingBurrow ? new Vector3(1.18f, 1.05f, 1.35f) : new Vector3(1.28f, 1.32f, 1.48f);
            foreach (var mr in bArch.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null)
                {
                    if (mr.gameObject.name.Contains("Granite")) mr.sharedMaterial = stoneMat;
                    else if (mr.sharedMaterial != null) mr.sharedMaterial.SetFloat("_Smoothness", 0.08f);
                }
            }
        }
        else
        {
            CreateSlab(root.transform, "Cave_PortalPillarL", new Vector3(-2.6f, 2.2f, 0f), new Vector3(1.8f, 4.6f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_PortalPillarR", new Vector3(2.6f, 2.2f, 0f), new Vector3(1.8f, 4.6f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_PortalLintel", new Vector3(0f, 4.3f, 0f), new Vector3(7.2f, 1.4f, 2.4f), Quaternion.identity, stoneMat);
        }

        // Flanking natural mountain rock mounds (NO exterior portal torches — caves are pitch dark inside!)
        GameObject boulderPref = AshboundAssetRegistry.GetPrefab("Rock_Boulder_Prefab") ?? AshboundAssetRegistry.GetPrefab("Ground_Rock1_Prefab");
        if (boulderPref != null)
        {
            Vector3[] flankPos = { new(-4.5f, -0.35f, 0.6f), new(4.5f, -0.35f, 0.6f), new(-5.4f, 0.6f, 5.5f), new(5.4f, 0.6f, 5.5f), new(0f, 4.6f, 5.6f), new(-3.2f, 3.8f, 3.6f), new(3.2f, 3.8f, 3.6f) };
            Vector3[] flankScale = { new(2.1f, 2.9f, 2.5f), new(2.1f, 2.9f, 2.5f), new(2.9f, 3.3f, 4.1f), new(2.9f, 3.3f, 4.1f), new(4.8f, 2.2f, 4.8f), new(2.5f, 2.2f, 2.6f), new(2.5f, 2.2f, 2.6f) };
            for (int f = 0; f < flankPos.Length; f++)
            {
                GameObject rock = Instantiate(boulderPref, root.transform);
                rock.name = $"Cave_CragMound_{f}";
                rock.transform.localPosition = flankPos[f];
                rock.transform.localRotation = Quaternion.Euler(0f, f * 52f, 0f);
                rock.transform.localScale = flankScale[f];
                foreach (var r in rock.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = stoneMat;
            }
        }

        // 3. Enclosed Deep Subterranean Cavern Corridors & Wings (100% void-proof sealed perimeter walls & high roof!)
        if (descendingBurrow)
        {
            CreateSlab(root.transform, "Cave_Descent_WallL", new Vector3(-3.6f, -0.2f, 7.2f), new Vector3(1.8f, 6.2f, 18.0f), Quaternion.Euler(19f, 0f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_Descent_WallR", new Vector3(3.6f, -0.2f, 7.2f), new Vector3(1.8f, 6.2f, 18.0f), Quaternion.Euler(19f, 0f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_Descent_Roof", new Vector3(0f, 2.35f, 7.5f), new Vector3(8.6f, 1.5f, 18.0f), Quaternion.Euler(19f, 0f, 0f), stoneMat);
            // Seal shoulder walls bridging Descent Tunnel (x=+-3.6) cleanly out to MainHall side walls (x=+-12.5)
            CreateSlab(root.transform, "Cave_MainFrontShoulderL", new Vector3(-8.4f, dropY + 3.6f, mainZ - 14.0f), new Vector3(10.8f, 8.2f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MainFrontShoulderR", new Vector3(8.4f, dropY + 3.6f, mainZ - 14.0f), new Vector3(10.8f, 8.2f, 2.2f), Quaternion.identity, stoneMat);
        }
        else
        {
            CreateSlab(root.transform, "Cave_Wall_TunnelL", new Vector3(-6.8f, 2.8f, 7.5f), new Vector3(2.0f, 7.6f, 17.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_TunnelR", new Vector3(6.8f, 2.8f, 7.5f), new Vector3(2.0f, 7.6f, 17.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_FrontL", new Vector3(-5.0f, 2.6f, 1.0f), new Vector3(3.8f, 6.8f, 2.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_FrontR", new Vector3(5.0f, 2.6f, 1.0f), new Vector3(3.8f, 6.8f, 2.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Roof_Tunnel", new Vector3(0f, 6.5f, 7.5f), new Vector3(16.0f, 1.6f, 17.5f), Quaternion.identity, stoneMat);
            // Seal shoulder walls bridging Tunnel (x=+-6.8) cleanly out to MainHall side walls (x=+-12.8)
            CreateSlab(root.transform, "Cave_MainFrontShoulderL", new Vector3(-10.0f, dropY + 3.6f, mainZ - 14.0f), new Vector3(8.0f, 8.6f, 2.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MainFrontShoulderR", new Vector3(10.0f, dropY + 3.6f, mainZ - 14.0f), new Vector3(8.0f, 8.6f, 2.4f), Quaternion.identity, stoneMat);
        }

        CreateSlab(root.transform, "Cave_Hall_WallL", new Vector3(-12.5f, dropY + 3.6f, mainZ - 11.0f), new Vector3(2.0f, 8.6f, 8.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_WallR", new Vector3(12.5f, dropY + 3.6f, mainZ - 10.0f), new Vector3(2.0f, 8.6f, 9.5f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_BackSideL", new Vector3(-12.5f, dropY + 3.6f, mainZ + 11.0f), new Vector3(2.0f, 8.6f, 7.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_BackSideR", new Vector3(12.5f, dropY + 3.6f, mainZ + 12.0f), new Vector3(2.0f, 8.6f, 6.5f), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_LeftWing_Back", new Vector3(-23.5f, dropY + 3.5f, mainZ), new Vector3(2.0f, 8.2f, 17.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_LeftWing_Front", new Vector3(-18.0f, dropY + 3.5f, mainZ - 7.5f), new Vector3(13.0f, 8.2f, 2.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_LeftWing_Far", new Vector3(-18.0f, dropY + 3.5f, mainZ + 7.5f), new Vector3(13.0f, 8.2f, 2.0f), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_RightWing_Back", new Vector3(23.5f, dropY + 3.5f, mainZ + 2.0f), new Vector3(2.0f, 8.2f, 17.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_RightWing_Front", new Vector3(18.0f, dropY + 3.5f, mainZ - 5.5f), new Vector3(13.0f, 8.2f, 2.0f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_RightWing_Far", new Vector3(18.0f, dropY + 3.5f, mainZ + 9.5f), new Vector3(13.0f, 8.2f, 2.0f), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_Hall_Roof", new Vector3(0f, dropY + roofH, mainZ + 1.0f), new Vector3(50.0f, 1.8f, 34.0f), Quaternion.identity, stoneMat);
        // Framed open transition portal leading cleanly from MainHall into DeepChamber (NO center blocker!)
        CreateSlab(root.transform, "Cave_DeepPortalL", new Vector3(-9.5f, dropY + 3.6f, mainZ + 14.0f), new Vector3(7.5f, 8.6f, 2.2f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_DeepPortalR", new Vector3(9.5f, dropY + 3.6f, mainZ + 14.0f), new Vector3(7.5f, 8.6f, 2.2f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_DeepPortalLintel", new Vector3(0f, dropY + 6.8f, mainZ + 14.0f), new Vector3(12.0f, 2.2f, 2.2f), Quaternion.identity, stoneMat);

        if (boulderPref != null)
        {
            for (int r = 0; r < 3; r++)
            {
                GameObject ridge = Instantiate(boulderPref, root.transform);
                ridge.name = $"Cave_RidgeHill_{r}";
                ridge.transform.localPosition = new Vector3((r - 1) * 3.4f, 4.8f, 9.5f + (r % 2) * 3.0f);
                ridge.transform.localScale = new Vector3(3.8f, 2.1f, 4.6f);
                foreach (var mr in ridge.GetComponentsInChildren<Renderer>(true)) mr.sharedMaterial = stoneMat;
            }
        }

        // Ceiling Stalactites & Crystal Clusters
        GameObject archPref = AshboundAssetRegistry.GetPrefab("Cave_Archway_3D");
        if (archPref != null)
        {
            GameObject arch = Instantiate(archPref, root.transform);
            arch.name = "Cave_Archway_Sculpt";
        }
        GameObject stalPref = AshboundAssetRegistry.GetPrefab("Cave_Stalactite_3D");
        GameObject crysPref = AshboundAssetRegistry.GetPrefab("Cave_CrystalCluster_3D");

        for (int s = 0; s < 7; s++)
        {
            float zOff = 6.5f + s * 4.2f;
            float xOff = (s % 2 == 0 ? -3.4f : 3.4f);
            float ceilingY = s < 2 && descendingBurrow ? 2.5f : (dropY + 5.2f);
            float floorBaseY = s < 2 && descendingBurrow ? -2.0f : dropY + 0.45f;
            if (stalPref != null)
            {
                GameObject st = Instantiate(stalPref, root.transform);
                st.name = $"Cave_Stalactite_{s}";
                st.transform.localPosition = new Vector3(xOff, ceilingY, zOff);
                st.transform.localRotation = Quaternion.Euler(0f, s * 42f, 0f);
            }
            if (crysPref != null && s >= 2)
            {
                GameObject cr = Instantiate(crysPref, root.transform);
                cr.name = $"Cave_CrystalCluster_{s}";
                cr.transform.localPosition = new Vector3(-xOff * 1.4f, floorBaseY, zOff);
                cr.transform.localRotation = Quaternion.Euler(0f, s * 55f, 0f);
                foreach (var mr in cr.GetComponentsInChildren<MeshRenderer>(true)) mr.sharedMaterial = crystalMat;
            }
        }

        // 4. Populate Rich Ore Veins throughout Main Hall & Expanded Wings & Deep Chamber
        SpawnOreVein(root.transform, primaryOre, new Vector3(-17.5f, dropY + 0.4f, mainZ - 3.0f), crystalColor);
        SpawnOreVein(root.transform, primaryOre, new Vector3(-18.2f, dropY + 0.4f, mainZ + 3.5f), crystalColor);
        SpawnOreVein(root.transform, secondaryOre, new Vector3(-10.5f, dropY + 0.4f, mainZ - 1.5f), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, primaryOre, new Vector3(17.5f, dropY + 0.4f, mainZ - 0.5f), crystalColor);
        SpawnOreVein(root.transform, secondaryOre, new Vector3(18.0f, dropY + 0.4f, mainZ + 5.2f), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, secondaryOre, new Vector3(-7.2f, dropY + 0.4f, mainZ + 8.5f), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, primaryOre, new Vector3(7.2f, dropY + 0.4f, mainZ + 9.2f), crystalColor);

        // 5. Populate Aggressive Pitch-Dark Cave Creatures (Cave Stalkers + Swooping Cave Bats!)
        for (int m = 0; m < monsterCount; m++)
        {
            bool spawnBat = (m % 2 == 1);
            GameObject mon = new GameObject($"{caveName}_{(spawnBat ? "Bat" : "Stalker")}_{m}");
            mon.transform.SetParent(root.transform, false);
            float mx = m == 0 ? -3.0f : (m == 1 ? 3.5f : (m == 2 ? -10.5f : 10.5f));
            float mz = m < 2 ? (mainZ - 4.5f + m * 6.5f) : (mainZ + 1.5f);
            mon.transform.localPosition = new Vector3(mx, dropY + 0.45f, mz);
            mon.AddComponent<CapsuleCollider>();
            CaveMonsterAI ai = mon.AddComponent<CaveMonsterAI>();
            ai.isBat = spawnBat;
            ai.monsterTitle = hasPuzzleVault ? "Void Vault Crawler" : (spawnBat ? "Cave Shadow Bat" : "Cavern Stalker");
            ai.maxHealth = spawnBat ? 55f : (hasPuzzleVault ? 125f : 95f);
            ai.attackDamage = spawnBat ? 14f : 22f;
            ai.moveSpeed = spawnBat ? 6.2f : 5.1f;
            ai.currentHealth = ai.maxHealth;
        }

        // 6. Back Wall OR Puzzle-Locked Vault Chamber (Cave #3) — seamlessly sealed into DeepChamber!
        if (hasPuzzleVault)
        {
            BuildPuzzleVaultWing(root.transform, stoneMat, floorMat, crystalMat, dropY, mainZ);
        }
        else
        {
            // Deep back chamber walls & ceiling enclosure (100% sealed perimeter & roof)
            CreateSlab(root.transform, "Cave_DeepWallL", new Vector3(-9.6f, dropY + 3.5f, mainZ + 20.5f), new Vector3(2.0f, 8.2f, 18.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_DeepWallR", new Vector3(9.6f, dropY + 3.5f, mainZ + 20.5f), new Vector3(2.0f, 8.2f, 18.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_DeepRoof", new Vector3(0f, dropY + roofH, mainZ + 20.5f), new Vector3(22.0f, 1.8f, 20.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_Back", new Vector3(0f, dropY + 3.5f, mainZ + 28.8f), new Vector3(22.0f, 8.4f, 2.0f), Quaternion.identity, stoneMat);
            SpawnOreVein(root.transform, primaryOre, new Vector3(-5.5f, dropY + 0.4f, mainZ + 21.5f), crystalColor);
            SpawnOreVein(root.transform, secondaryOre, new Vector3(5.5f, dropY + 0.4f, mainZ + 21.5f), crystalColor);
            if (caveName == "Cave_1_IronCavern")
            {
                GameObject core1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                core1.name = "ShipCore_ship_core_1";
                core1.transform.SetParent(root.transform, false);
                core1.transform.localPosition = new Vector3(0f, dropY + 1.05f, mainZ + 24.5f);
                core1.transform.localScale = Vector3.one * 0.62f;
                core1.GetComponent<Renderer>().material.color = new Color(0.32f, 0.90f, 0.42f);
                SphereCollider cb = core1.GetComponent<SphereCollider>();
                cb.isTrigger = true;
                cb.radius = 2.0f;
                ShipCorePickup sp1 = core1.AddComponent<ShipCorePickup>();
                sp1.itemId = "ship_core_1";
                sp1.coreTitle = "Heartwood Ship Core #1";
            }
            else if (caveName == "Cave_1B_SmugglerHollow")
            {
                GameObject ledger = new GameObject("SmugglerVault_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, mainZ + 8.5f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "SMUGGLER'S HIDDEN LEDGER";
                lb.boardBody = "We cached the pure emerald crystals & forged iron deeper inside this hollow before the landslide trapped us.\n\nIf you dug your way in here, claim the ore veins — and watch out for the Arctic Rune Vault across the NW bridge!";
                lb.EnsureBoardColliderAndVisual();
            }
            else if (caveName == "Cave_2_BrimstoneGrotto")
            {
                GameObject ledger = new GameObject("DesertBrimstone_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, mainZ + 8.5f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "BRIMSTONE MINERS' CHRONICLE";
                lb.boardBody = "The desert sun drove us deep into this sulfur cavern. Brimstone & black coal veins line the sandstone walls.\n\nWe spotted a smoking volcanic atoll to the far South-East — timber piers stretch toward it from the eastern shore.";
                lb.EnsureBoardColliderAndVisual();
            }
            else if (caveName == "Cave_4_ObsidianCaldera")
            {
                GameObject ledger = new GameObject("VolcanicCaldera_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, mainZ + 8.5f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "CAPTAIN'S STORM SECRET";
                lb.boardBody = "This obsidian caldera holds the thermal crystal that shattered our ship's brass compass.\n\nMine the Sulfur and Rare Crystals in these volcanic chambers, then unite all three Ship Cores at the Northern Arctic Cove!";
                lb.EnsureBoardColliderAndVisual();
            }
        }

        if (pickaxeSealed)
        {
            GameObject pSeal = new GameObject("PickaxeBreakable_BoulderSeal");
            pSeal.transform.SetParent(root.transform, false);
            pSeal.transform.localPosition = new Vector3(0f, 0.1f, -0.35f);
            var seal = pSeal.AddComponent<PickaxeCaveSeal>();
            seal.EnsureSetup();

            SpawnExteriorCaveGroundSign(root.transform, "CaveGroundSign_Pickaxe",
                new Vector3(-4.8f, 0f, -8.2f),
                "IRON CAVERN (PICKAXE)",
                "Heavy granite boulders sealed the Twin-Peak Iron Cavern.\n\nCraft or equip a Pickaxe and swing [LMB] at the blocked boulders to shatter a passage inside!");
        }

        if (shovelSealed)
        {
            GameObject sealGo = new GameObject("ShovelDiggable_LandslideSeal");
            sealGo.transform.SetParent(root.transform, false);
            sealGo.transform.localPosition = new Vector3(0f, -0.30f, -0.45f);
            var dig = sealGo.AddComponent<ShovelDiggableCaveEntrance>();
            dig.EnsureSetup();

            SpawnExteriorCaveGroundSign(root.transform, "CaveGroundSign_Shovel",
                new Vector3(-4.8f, 0f, -8.2f),
                "BURIED HOLLOW (SHOVEL)",
                "Wet mud and broken storm timbers buried this underground smuggler hollow.\n\nGrab the Shovel by the shipwreck (or craft one) and dig [LMB / E] to excavate the tunnel!");
        }

        // 6.5 Carve Terrain Holes strictly inside enclosed cave floors so subterranean caves descend below Island 1 surface cleanly
        CarveInteriorTerrainHoles(root.transform, descendingBurrow, mainZ);

        // 7. Bake NavMeshSurface for interior monster pathing
        NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
    }

    private void BuildPuzzleVaultWing(Transform caveRoot, Material stoneMat, Material floorMat, Material crystalMat, float dropY, float mainZ)
    {
        float vz = mainZ + 20.5f;
        // Completely sealed Vault chamber aligned seamlessly behind Cave_DeepPortal (mainZ + 14)
        CreateSlab(caveRoot, "Vault_Floor", new Vector3(0f, dropY - 1.1f, vz), new Vector3(18.0f, 3.0f, 18.0f), Quaternion.identity, floorMat);
        CreateSlab(caveRoot, "Vault_Wall_L", new Vector3(-8.5f, dropY + 3.5f, vz), new Vector3(2.0f, 8.2f, 18.0f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Wall_R", new Vector3(8.5f, dropY + 3.5f, vz), new Vector3(2.0f, 8.2f, 18.0f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Wall_Back", new Vector3(0f, dropY + 3.5f, vz + 8.5f), new Vector3(19.0f, 8.4f, 2.0f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Roof", new Vector3(0f, dropY + 7.8f, vz), new Vector3(19.5f, 1.8f, 19.0f), Quaternion.identity, stoneMat);

        // Arch sides around the Vault Gate at mainZ + 14.0m
        float gateZ = mainZ + 14.0f;
        CreateSlab(caveRoot, "VaultFrameL", new Vector3(-4.4f, dropY + 2.8f, gateZ), new Vector3(4.2f, 6.4f, 1.6f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "VaultFrameR", new Vector3(4.4f, dropY + 2.8f, gateZ), new Vector3(4.2f, 6.4f, 1.6f), Quaternion.identity, stoneMat);

        // Moving Sealed Rune Gate
        GameObject gateObj = CreateSlab(caveRoot, "Cave_RunePuzzleGate", new Vector3(0f, dropY + 2.6f, gateZ),
            new Vector3(4.8f, 5.2f, 1.0f), Quaternion.identity, crystalMat);
        CaveRunePuzzleGate gate = gateObj.AddComponent<CaveRunePuzzleGate>();

        // 3 Rune Pillars scattered inside the outer hall (Flame -> Frost -> Sun)
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Flame, new Vector3(-7.2f, dropY + 0.4f, mainZ - 6.0f), stoneMat);
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Frost, new Vector3(7.2f, dropY + 0.4f, mainZ + 2.0f), stoneMat);
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Sun, new Vector3(-6.8f, dropY + 0.4f, mainZ + 7.0f), stoneMat);

        // Vault Pedestal + Sailor's Lighter #3 + Cryo-Core Ship Core #3 inside locked room
        CreateSlab(caveRoot, "Vault_Altar", new Vector3(0f, dropY + 0.8f, vz + 1.5f), new Vector3(2.4f, 0.8f, 1.6f), Quaternion.identity, stoneMat);
        AddPointLight(caveRoot, "VaultGlow", new Vector3(0f, dropY + 3.8f, vz + 1.5f), new Color(1.0f, 0.85f, 0.35f), 14f, 2.5f);

        // Lighter #3
        GameObject lighter3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lighter3.name = "LighterPickup_3";
        lighter3.transform.SetParent(caveRoot, false);
        lighter3.transform.localPosition = new Vector3(-0.55f, dropY + 1.45f, vz + 1.5f);
        lighter3.transform.localScale = new Vector3(0.28f, 0.42f, 0.22f);
        lighter3.GetComponent<Renderer>().material.color = new Color(1f, 0.72f, 0.18f);
        BoxCollider lb = lighter3.GetComponent<BoxCollider>();
        lb.isTrigger = true;
        lb.size = new Vector3(2.8f, 3.0f, 2.8f);
        LighterWorldPickup lp = lighter3.AddComponent<LighterWorldPickup>();
        lp.lighterIndex = 3;
        lp.discoveryNote = "Unlocked Sailor's Lighter #3 inside the Ancient Arctic Rune Vault!";

        // Ship Core #3
        GameObject core3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core3.name = "ShipCore_ship_core_3";
        core3.transform.SetParent(caveRoot, false);
        core3.transform.localPosition = new Vector3(0.55f, dropY + 1.55f, vz + 1.5f);
        core3.transform.localScale = Vector3.one * 0.62f;
        core3.GetComponent<Renderer>().material.color = new Color(0.28f, 0.88f, 1.0f);
        SphereCollider cb = core3.GetComponent<SphereCollider>();
        cb.isTrigger = true;
        cb.radius = 2.0f;
        ShipCorePickup sp = core3.AddComponent<ShipCorePickup>();
        sp.itemId = "ship_core_3";
        sp.coreTitle = "Cryo-Core Ship Core #3";

        GameObject vaultLog = new GameObject("ArcticVault_StoryBoard");
        vaultLog.transform.SetParent(caveRoot, false);
        vaultLog.transform.localPosition = new Vector3(0f, dropY + 0.4f, vz - 1.5f);
        vaultLog.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var vlb = vaultLog.AddComponent<IslandLoreBoard>();
        vlb.boardTitle = "ANCIENT RUNE VAULT RECORD";
        vlb.boardBody = "Flame, Frost, and Sun align the Cryo-Core seal.\n\nCarry all three Ship Cores to the broken Escape Ship at the Northern Arctic Cove to repair the vessel and escape Ashbound!";
        vlb.EnsureBoardColliderAndVisual();
    }

    private void SpawnRunePillar(Transform parent, CaveRunePuzzleGate gate, CaveRuneKind kind, Vector3 localPos, Material stoneMat)
    {
        GameObject pillarGo = new GameObject($"RunePillar_{kind}");
        pillarGo.transform.SetParent(parent, false);
        pillarGo.transform.localPosition = localPos;

        GameObject pillarPref = AshboundAssetRegistry.GetPrefab("Cave_RunePillar_3D");
        if (pillarPref != null)
        {
            Instantiate(pillarPref, pillarGo.transform);
        }
        else
        {
            CreateSlab(pillarGo.transform, "Column", new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 1.8f, 0.85f), Quaternion.identity, stoneMat);
        }

        GameObject gem = CreateSlab(pillarGo.transform, "RuneCrystal", new Vector3(0f, 2.05f, 0f),
            new Vector3(0.45f, 0.55f, 0.45f), Quaternion.Euler(45f, 45f, 0f), new Material(stoneMat), withCollider: false);

        BoxCollider box = pillarGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.2f, 0f);
        box.size = new Vector3(1.6f, 2.5f, 1.6f);

        Light l = AddPointLight(pillarGo.transform, "RuneLight", new Vector3(0f, 2.2f, 0f), Color.white, 7f, 0.4f);

        CaveRunePillar p = pillarGo.AddComponent<CaveRunePillar>();
        p.runeKind = kind;
        p.linkedGate = gate;
        p.crystalRenderer = gem.GetComponent<Renderer>();
        p.crystalLight = l;
        gate.pillars.Add(p);
    }

    private void SpawnOreVein(Transform parent, CaveOreKind kind, Vector3 localPos, Color tint)
    {
        GameObject vein = new GameObject($"OreVein_{kind}");
        vein.transform.SetParent(parent, false);
        vein.transform.localPosition = localPos;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material baseMat = new Material(shader) { color = new Color(0.28f, 0.28f, 0.30f) };
        Material oreMat = new Material(shader)
        {
            color = kind switch
            {
                CaveOreKind.Coal => new Color(0.10f, 0.10f, 0.12f),
                CaveOreKind.Iron => new Color(0.56f, 0.48f, 0.44f),
                CaveOreKind.Sulfur => new Color(0.95f, 0.82f, 0.18f),
                CaveOreKind.RareCrystal => tint,
                _ => Color.gray
            }
        };

        string oreKey = kind switch
        {
            CaveOreKind.Coal => "Cave_OreCoal_3D",
            CaveOreKind.Iron => "Cave_OreIron_3D",
            CaveOreKind.Sulfur => "Cave_OreSulfur_3D",
            CaveOreKind.RareCrystal => "Cave_OreCrystal_3D",
            _ => null
        };
        GameObject orePref = !string.IsNullOrEmpty(oreKey) ? AshboundAssetRegistry.GetPrefab(oreKey) : null;
        if (orePref != null)
        {
            Instantiate(orePref, vein.transform);
            BoxCollider oreCol = vein.AddComponent<BoxCollider>();
            oreCol.center = new Vector3(0f, 0.55f, 0f);
            oreCol.size = new Vector3(1.4f, 1.1f, 1.3f);
        }
        else
        {
            CreateSlab(vein.transform, "RockBase", new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.1f, 1.3f), Quaternion.identity, baseMat);
            CreateSlab(vein.transform, "MineralChunk", new Vector3(0f, 1.05f, 0f), new Vector3(0.65f, 0.7f, 0.65f), Quaternion.Euler(20f, 30f, 15f), oreMat, withCollider: false);
        }

        CaveOreNode node = vein.AddComponent<CaveOreNode>();
        node.oreKind = kind;
    }

    private static GameObject CreateSlab(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot,
        Material mat, bool withCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        if (!withCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    private static Light AddPointLight(Transform parent, string name, Vector3 localPos, Color color, float range, float intensity)
    {
        GameObject lo = new GameObject(name);
        lo.transform.SetParent(parent, false);
        lo.transform.localPosition = localPos;
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
        return l;
    }

    private static void CarveInteriorTerrainHoles(Transform caveRoot, bool descendingBurrow, float mainZ)
    {
        // 1. Cut REAL physical opening directly out of Island 1's FBX Mesh & MeshCollider (final_map3_Mesh_Hierarchy)!
        GameObject map3Root = GameObject.Find("final_map3_Mesh_Hierarchy");
        if (map3Root != null)
        {
            CarveIslandMeshOpenings(map3Root.transform, caveRoot, descendingBurrow);
        }

        // 2. Also handle Unity Terrain if present on biome islands
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null || terrain.terrainData == null) return;
        TerrainData td = terrain.terrainData;
        if (!td.name.EndsWith("(Clone)"))
        {
            td = Instantiate(td);
            td.name = terrain.terrainData.name + "(Clone)";
            terrain.terrainData = td;
            TerrainCollider tc = terrain.GetComponent<TerrainCollider>();
            if (tc != null) tc.terrainData = td;
        }

        int res = td.holesResolution;
        if (res <= 4) return;
        Vector3 tPos = terrain.transform.position;
        Vector3 tSize = td.size;

        void PunchBox(float minLX, float maxLX, float minLZ, float maxLZ)
        {
            int hx0 = int.MaxValue, hz0 = int.MaxValue, hx1 = int.MinValue, hz1 = int.MinValue;
            Vector3[] corners =
            {
                caveRoot.TransformPoint(minLX, 0f, minLZ),
                caveRoot.TransformPoint(maxLX, 0f, minLZ),
                caveRoot.TransformPoint(minLX, 0f, maxLZ),
                caveRoot.TransformPoint(maxLX, 0f, maxLZ)
            };
            foreach (Vector3 w in corners)
            {
                int hx = Mathf.Clamp(Mathf.RoundToInt(((w.x - tPos.x) / tSize.x) * (res - 1)), 0, res - 1);
                int hz = Mathf.Clamp(Mathf.RoundToInt(((w.z - tPos.z) / tSize.z) * (res - 1)), 0, res - 1);
                hx0 = Mathf.Min(hx0, hx); hx1 = Mathf.Max(hx1, hx);
                hz0 = Mathf.Min(hz0, hz); hz1 = Mathf.Max(hz1, hz);
            }
            int wCount = Mathf.Clamp(hx1 - hx0 + 1, 1, res - hx0);
            int hCount = Mathf.Clamp(hz1 - hz0 + 1, 1, res - hz0);
            bool[,] patch = td.GetHoles(hx0, hz0, wCount, hCount);
            for (int iz = 0; iz < hCount; iz++)
                for (int ix = 0; ix < wCount; ix++)
                    patch[iz, ix] = false;
            td.SetHoles(hx0, hz0, patch);
        }

        if (descendingBurrow)
        {
            PunchBox(-2.4f, 2.4f, -0.6f, 16.0f);
            PunchBox(-7.4f, 7.4f, mainZ - 9.5f, mainZ + 9.5f);
        }
        else
        {
            PunchBox(-4.2f, 4.2f, 2.2f, 16.0f);
            PunchBox(-7.4f, 7.4f, mainZ - 9.0f, mainZ + 9.5f);
        }
        td.SyncTexture(TerrainData.HolesTextureName);
    }

    private static void CarveIslandMeshOpenings(Transform islandRoot, Transform caveRoot, bool descendingBurrow)
    {
        float halfW = descendingBurrow ? 2.20f : 3.40f;
        float minLZ = descendingBurrow ? 0.05f : 0.05f;
        float maxLZ = descendingBurrow ? 16.5f : 44.0f;
        float maxRelY = descendingBurrow ? 3.8f : 12.0f;
        float minRelY = -4.5f;

        bool PointInCut(Vector3 lp) =>
            lp.x >= -halfW && lp.x <= halfW &&
            lp.z >= minLZ && lp.z <= maxLZ &&
            lp.y >= minRelY && lp.y <= maxRelY;

        MeshFilter[] mfs = islandRoot.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < mfs.Length; i++)
        {
            MeshFilter mf = mfs[i];
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;

            Mesh mesh = mf.sharedMesh;
            if (!mesh.name.EndsWith("_CaveCarved"))
            {
                mesh = Instantiate(mesh);
                mesh.name = mf.sharedMesh.name + "_CaveCarved";
                mf.sharedMesh = mesh;
            }

            Vector3[] verts = mesh.vertices;
            Vector3[] caveVerts = new Vector3[verts.Length];
            Transform tr = mf.transform;
            for (int v = 0; v < verts.Length; v++)
            {
                caveVerts[v] = caveRoot.InverseTransformPoint(tr.TransformPoint(verts[v]));
            }

            bool modified = false;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] tris = mesh.GetTriangles(s);
                var kept = new System.Collections.Generic.List<int>(tris.Length);
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    Vector3 pa = caveVerts[a], pb = caveVerts[b], pc = caveVerts[c];

                    // Fast AABB reject in cave local coordinates
                    if (Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x)) < -halfW || Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x)) > halfW ||
                        Mathf.Max(pa.z, Mathf.Max(pb.z, pc.z)) < minLZ || Mathf.Min(pa.z, Mathf.Min(pb.z, pc.z)) > maxLZ ||
                        Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y)) < minRelY || Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y)) > maxRelY)
                    {
                        kept.Add(a); kept.Add(b); kept.Add(c);
                        continue;
                    }

                    // Sample 5x5 barycentric grid so even huge terrain triangles spanning across the mouth get carved cleanly
                    bool touchesCorridor = false;
                    for (int iu = 0; iu <= 4 && !touchesCorridor; iu++)
                    {
                        float u = iu * 0.25f;
                        for (int iv = 0; iv <= 4 - iu; iv++)
                        {
                            float v = iv * 0.25f;
                            float w = 1f - u - v;
                            if (PointInCut(pa * w + pb * u + pc * v))
                            {
                                touchesCorridor = true;
                                break;
                            }
                        }
                    }

                    if (touchesCorridor)
                    {
                        modified = true;
                        continue;
                    }
                    kept.Add(a); kept.Add(b); kept.Add(c);
                }
                if (kept.Count != tris.Length)
                {
                    mesh.SetTriangles(kept, s);
                }
            }

            if (modified)
            {
                mesh.RecalculateBounds();
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (mc != null)
                {
                    mc.sharedMesh = null;
                    mc.sharedMesh = mesh;
                }
            }
        }
        Physics.SyncTransforms();
    }

    private static Vector3 SampleGroundPoint(Vector2 xz)
    {
        if (Physics.Raycast(new Vector3(xz.x, 45f, xz.y), Vector3.down, out RaycastHit hit, 75f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!WorldDropHelper.IsWaterCollider(hit.collider))
            {
                return hit.point;
            }
        }
        return new Vector3(xz.x, 2f, xz.y);
    }

    private static void SpawnExteriorCaveGroundSign(Transform caveRoot, string name, Vector3 localOffset, string title, string body)
    {
        // Standing wooden signpost planted solidly on exterior terrain outside cave stone mouth (ignoring cave apron meshes)
        Vector3 worldProbe = caveRoot.TransformPoint(localOffset);
        Vector3 groundPos = SampleGroundPointIgnoring(new Vector2(worldProbe.x, worldProbe.z), caveRoot);

        GameObject signGo = new GameObject(name);
        signGo.transform.SetParent(caveRoot, false);
        signGo.transform.position = groundPos;
        // Face directly outward along the player's approach path (-Z local is readable front -> point +Z into caveRoot.forward!)
        Vector3 lookInside = caveRoot.forward;
        lookInside.y = 0f;
        if (lookInside.sqrMagnitude > 0.01f)
            signGo.transform.rotation = Quaternion.LookRotation(lookInside.normalized, Vector3.up);

        var lb = signGo.AddComponent<IslandLoreBoard>();
        lb.isWallMounted = false;
        lb.boardTitle = title;
        lb.boardBody = body;
        lb.EnsureBoardColliderAndVisual();
    }

    private static Vector3 SampleGroundPointIgnoring(Vector2 xz, Transform ignoreRoot)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(xz.x, 80f, xz.y), Vector3.down, 160f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            if (ignoreRoot != null && c.transform.IsChildOf(ignoreRoot)) continue;
            if (WorldDropHelper.IsWaterCollider(c)) continue;
            return hits[i].point;
        }
        return SampleGroundPoint(xz);
    }
}
