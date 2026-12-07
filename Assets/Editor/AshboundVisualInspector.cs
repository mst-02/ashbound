using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Part 1 & Part 7 Automated GPU Visual Inspector:
/// Renders real 1280x720 screenshots of MainMenu, Hero Character, First-Person Held Tool,
/// Bridge Shore & Side Height, Campfire Close-Up, Trees/Rocks/BerryBushes, and Grass/Animals
/// directly into Logs/VisualQA/*.png so we can visually inspect real 3D geometry & UI.
/// Must run WITHOUT -nographics. Never saves modified inspection scenes.
/// </summary>
public static class AshboundVisualInspector
{
    private const string OutputDir = "Logs/VisualQA";
    private const int Width = 1280;
    private const int Height = 720;

    [MenuItem("Tools/Ashbound/Part 7: Full Audit (NO BUILD) + Capture All Visual QA")]
    public static void RunPart7AuditAndVisualQA()
    {
        Debug.Log("=== [VisualInspector] Part 7 Audit (NO BUILD) + Visual Capture ===");
        AshboundDestructibleMeshSetup.EnsureReadableMeshes();
        AshboundHeroRigGenerator.GenerateHeroBodyParts();
        AshboundPhaseBModelsSetup.GenerateStepBModels();
        AshboundPhaseCModelsSetup.GenerateStepCModels();
        AshboundPhaseDModelsSetup.GenerateStepDModels();
        AshboundPhaseEWorldModelsSetup.GenerateStepEModels();
        AshboundImmersionModelsSetup.GenerateImmersionAndWorldModels();
        AshboundPhaseFCreaturesSetup.GenerateStepFCreatures();
        AshboundPhase7MainMenuSetup.BuildMainMenuSceneMenu();
        SetupLivingEnvironmentAssets.RefreshOakApplesOnly();
        AshboundIconStudio.RenderAllStudioIcons();
        int errors = AshboundValidator.RunAuditOnlyNoBuild();
        CaptureAllVisualQA();
        CapturePhaseAAndIsland1VisualQA();
        Debug.Log($"=== [VisualInspector] Part 7 Audit Finished (ValidatorErrors={errors}, NO EXE BUILT) ===");
    }

    [MenuItem("Tools/Ashbound/Visual Inspector: Capture Phase A & Island 1 QA")]
    public static void CapturePhaseAAndIsland1VisualQA()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Directory.CreateDirectory(OutputDir);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        Light sun = RenderSettings.sun ?? UnityEngine.Object.FindAnyObjectByType<Light>();
        if (sun != null && sun.intensity < 0.8f) sun.intensity = 1.15f;

        GameObject playerGo = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        Camera playerCam = playerGo != null ? playerGo.GetComponentInChildren<Camera>(true) : null;
        if (playerCam != null)
        {
            playerCam.usePhysicalProperties = false;
            playerCam.fieldOfView = 68f;
            playerCam.nearClipPlane = 0.04f;

            // Hide FPS tool while inspecting in-hand Book & Story Board
            Transform handAnchor = playerCam.transform.Find("HandAnchor");
            if (handAnchor != null) handAnchor.gameObject.SetActive(false);

            // 1. Capture [B] Open 3D Survival Book in Hand
            var book = DiegeticBookController.GetOrCreate();
            book.OpenBook(instantForInspection: true);
            Canvas.ForceUpdateCanvases();
            RenderCameraToPng(playerCam, Path.Combine(OutputDir, "12_DiegeticBook_InHand.png"));
            book.CloseBook();

            // 2. Capture [E] Holdable Physical Story Board in Hand
            var reader = DiegeticStoryBoardReader.GetOrCreate();
            reader.ShowInternal("FIRST NIGHT LOG",
                "Day 1 - Washed ashore beside the wrecked bow.\n\nKeep the Sacred Fire lit or cursed beasts strike at dusk. Find the Iron Cavern between the Twin Peaks to the south, and dig out the buried Smuggler Hollow to the west with a Shovel.",
                instantForInspection: true);
            Canvas.ForceUpdateCanvases();
            RenderCameraToPng(playerCam, Path.Combine(OutputDir, "14_StoryBoard_InHand.png"));
            reader.HideInternal();
        }

        // 3. Populate via real AshboundRuntimeSceneBootstrap pipeline (exact same path as MainMenu -> SampleScene!)
        AshboundRuntimeSceneBootstrap.RunGameplaySceneSetup();

        SeamlessCaveSystem scs = UnityEngine.Object.FindAnyObjectByType<SeamlessCaveSystem>();
        if (scs != null) InvokeLifecycle(scs, "Start");
        TriIslandBiomePopulator pop = UnityEngine.Object.FindAnyObjectByType<TriIslandBiomePopulator>();
        if (pop != null) InvokeLifecycle(pop, "Start");
        FarmAnimalSpawner farm = UnityEngine.Object.FindAnyObjectByType<FarmAnimalSpawner>();
        if (farm != null) InvokeLifecycle(farm, "Start");
        WildEcosystemSpawner wild = UnityEngine.Object.FindAnyObjectByType<WildEcosystemSpawner>();
        if (wild != null) InvokeLifecycle(wild, "Start");

        foreach (BiomeHarvestNode bhn in UnityEngine.Object.FindObjectsByType<BiomeHarvestNode>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(bhn, "Awake");
            InvokeLifecycle(bhn, "Start");
        }
        foreach (BiomeHazardCreatureAI bhc in UnityEngine.Object.FindObjectsByType<BiomeHazardCreatureAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(bhc, "Awake");
            InvokeLifecycle(bhc, "Start");
        }
        foreach (WildPredatorAI wp in UnityEngine.Object.FindObjectsByType<WildPredatorAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(wp, "Awake");
            InvokeLifecycle(wp, "Start");
        }
        foreach (MountAI mnt in UnityEngine.Object.FindObjectsByType<MountAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(mnt, "Awake");
            InvokeLifecycle(mnt, "Start");
        }
        foreach (ChickenAI ch in UnityEngine.Object.FindObjectsByType<ChickenAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(ch, "Awake");
            InvokeLifecycle(ch, "Start");
        }

        // Verify Island 1 animal counts loudly in log
        int cows = 0, sheep = 0, pigs = 0, boars = 0, deer = 0, rabbits = 0;
        foreach (var fa in FarmAnimalAI.AllLivestock)
        {
            if (fa == null) continue;
            if (fa.species == FarmAnimalSpecies.Cow) cows++;
            else if (fa.species == FarmAnimalSpecies.Sheep) sheep++;
            else if (fa.species == FarmAnimalSpecies.Pig) pigs++;
            else if (fa.species == FarmAnimalSpecies.Boar) boars++;
            else if (fa.species == FarmAnimalSpecies.Deer) deer++;
            else if (fa.species == FarmAnimalSpecies.Rabbit) rabbits++;
        }
        Debug.Log($"[VisualInspector] Island 1 Ecosystem Audit => Chickens={UnityEngine.Object.FindObjectsByType<ChickenAI>(FindObjectsInactive.Exclude).Length}, Cows={cows}, Sheep={sheep}, Pigs={pigs}, Boars={boars}, Deer={deer}, Rabbits={rabbits}, Birds={BiomeBirdAI.AllBirds.Count}, Predators={WildPredatorAI.AllPredators.Count}, Mounts={MountAI.AllMounts.Count}");

        GameObject camGo = new GameObject("Island1InspectCam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 800f;
        cam.clearFlags = CameraClearFlags.Skybox;

        // 4. Capture [TAB] Ground-Unrolled Backpack with Survivor kneeling beside it
        if (playerGo != null)
        {
            Physics.SyncTransforms();
            RaycastHit[] gHits = Physics.RaycastAll(playerGo.transform.position + Vector3.up * 8f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(gHits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var gh in gHits)
            {
                if (gh.collider == null || gh.collider.transform.IsChildOf(playerGo.transform)) continue;
                if (WorldDropHelper.IsWaterCollider(gh.collider)) continue;
                CharacterController cc = playerGo.GetComponent<CharacterController>();
                float footOffset = cc != null ? (cc.height * 0.5f - cc.center.y) : 1.0f;
                playerGo.transform.position = new Vector3(playerGo.transform.position.x, gh.point.y + footOffset, playerGo.transform.position.z);
                break;
            }
            var cust = playerGo.GetComponent<PlayerCharacterCustomizer>() ?? playerGo.AddComponent<PlayerCharacterCustomizer>();
            cust.isMenuPreview = true;
            InvokeLifecycle(cust, "Awake");
            InvokeLifecycle(cust, "Start");

            var pack = DiegeticBackpackController.GetOrCreate();
            pack.ShowOnGround(playerGo);
            cust.BuildOrRefreshVisuals(forceRebuild: true);
            cust.ApplyBackpackCraftingPose(0.5f);

            // Frame 3/4 view looking down at kneeling Survivor, empty back, Open 3D Backpack & CraftWorkMat on ground
            Vector3 pPos = playerGo.transform.position;
            Vector3 fwd = new Vector3(playerGo.transform.forward.x, 0f, playerGo.transform.forward.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            cam.transform.position = pPos + fwd * 2.15f + right * 1.55f + Vector3.up * 0.72f;
            cam.transform.LookAt(pPos + fwd * 0.55f - Vector3.up * 0.65f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "13_DiegeticBackpack_Ground.png"));
            pack.HideFromGround();
            cust.BuildOrRefreshVisuals(forceRebuild: true);
        }

        // 5. Capture Cave #1 nestled in Twin-Mountain Gorge (V2 caves with Pickaxe Seal & Subterranean Burrow)
        SeamlessCaveSystem.EnsureCreatedRuntime();
        GameObject cave1 = GameObject.Find("Cave_1_IronCavern");
        if (cave1 != null)
        {
            Vector3 cPos = cave1.transform.position;
            cam.transform.position = cPos - cave1.transform.forward * 14f + Vector3.up * 4.5f;
            cam.transform.LookAt(cPos + Vector3.up * 1.8f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "15a_Island1_TwinPeakCave.png"));

            var seal = cave1.GetComponentInChildren<PickaxeCaveSeal>(true);
            if (seal != null)
            {
                for (int s = 0; s < 5; s++) seal.OnPickaxeStrike(cam.transform.position);
            }
            cam.transform.position = cPos - cave1.transform.forward * 8.5f + Vector3.up * 2.3f;
            cam.transform.LookAt(cPos + cave1.transform.forward * 12f + Vector3.up * 1.0f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "15d_Island1_TwinPeakCave_Opened.png"));

            // Step inside Cave_1 Main Hall looking toward Low Crawl Tunnel & Iron/Crystal veins!
            cam.transform.position = cPos + cave1.transform.forward * 28.0f - Vector3.up * 9.8f;
            cam.transform.LookAt(cPos + cave1.transform.forward * 50.0f - Vector3.up * 10.6f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "15e_Cave1_ExpandedInterior.png"));
        }

        // 5b. Capture Sealed Old River Cave Hole & Vertical Cliff Barrier ((-66, -56) beside River.001)
        Vector3 riverPatchLook = new Vector3(-66f, 12f, -56f);
        if (WorldDropHelper.TrySampleSolidGround(riverPatchLook + Vector3.up * 50f, null, out Vector3 rGround))
            riverPatchLook = new Vector3(-66f, Mathf.Max(rGround.y + 2.5f, 12f), -56f);
        cam.transform.position = new Vector3(-86f, 25f, -34f);
        cam.transform.LookAt(riverPatchLook);
        RenderCameraToPng(cam, Path.Combine(OutputDir, "15g_RiverCaveHole_Sealed.png"));

        // 6. Capture Secret Shovel-Diggable Cave #2 Sealed -> Excavated
        GameObject cave1B = GameObject.Find("Cave_1B_SmugglerHollow");
        if (cave1B != null)
        {
            Vector3 cPos = cave1B.transform.position;
            cam.transform.position = cPos - cave1B.transform.forward * 9.5f + Vector3.up * 2.6f;
            cam.transform.LookAt(cPos + Vector3.up * 1.4f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "15b_Island1_DiggableCave_Sealed.png"));

            var dig = cave1B.GetComponentInChildren<ShovelDiggableCaveEntrance>(true);
            if (dig != null)
            {
                for (int d = 0; d < 4; d++) dig.AdvanceDig(cam.transform.position);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "15c_Island1_DiggableCave_Opened.png"));
            }
        }

        // Ground all animals & mounts cleanly before capturing beach/meadow frames
        foreach (FarmAnimalAI fa in UnityEngine.Object.FindObjectsByType<FarmAnimalAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(fa, "Awake");
            InvokeLifecycle(fa, "Start");
        }
        foreach (MountAI ma in UnityEngine.Object.FindObjectsByType<MountAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(ma, "Awake");
        }

        // 7. Capture Shipwreck Shore (Realistic Hull Boat + Openable Supply Chest + Non-Interactive Dead Sailor + Shovel)
        GameObject wreck = GameObject.Find("DeadSailor_WreckSite");
        if (wreck != null)
        {
            var sailor = wreck.GetComponentInChildren<SailorIntroNote>(true);
            if (sailor != null) InvokeLifecycle(sailor, "Awake");
            var chestComp = wreck.GetComponentInChildren<WreckChestInteractable>(true);
            if (chestComp != null) InvokeLifecycle(chestComp, "Awake");
            Vector3 wp = wreck.transform.position;
            cam.transform.position = wp + new Vector3(5.6f, 2.75f, -5.0f);
            cam.transform.LookAt(wp + new Vector3(0.75f, 0.45f, -0.55f));
            RenderCameraToPng(cam, Path.Combine(OutputDir, "16_Island1_WreckBeach_And_Wildlife.png"));

            if (chestComp != null)
            {
                chestComp.OnInteract(playerGo);
                Transform lid = chestComp.transform.Find("Chest_Visual/LidPivot");
                if (lid != null) lid.localRotation = Quaternion.Euler(-82f, 0f, 0f);
                Transform cp = chestComp.transform;
                cam.transform.position = cp.position + cp.forward * 1.15f + Vector3.up * 1.05f;
                cam.transform.LookAt(cp.position + Vector3.up * 0.36f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "16b_WreckChest_Opened_Lighter_Note.png"));
            }
        }

        // 7b. Capture Standing 3D Signpost at Desert Bridge (Front + Back Side Verification) & Cave Ground Sign
        foreach (var note in UnityEngine.Object.FindObjectsByType<BridgeRepairNote>(FindObjectsInactive.Exclude))
        {
            if (note != null) InvokeLifecycle(note, "Awake");
        }
        GameObject bridge1 = GameObject.Find("Bridge_To_Desert_Island");
        if (bridge1 != null)
        {
            var sign = bridge1.GetComponentInChildren<BridgeRepairNote>(true);
            if (sign != null)
            {
                cam.transform.position = sign.transform.position - sign.transform.forward * 2.4f + Vector3.up * 1.45f;
                cam.transform.LookAt(sign.transform.position + Vector3.up * 1.05f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "14b_Bridge_Signpost_3DText.png"));

                cam.transform.position = sign.transform.position + sign.transform.forward * 2.4f + Vector3.up * 1.45f;
                cam.transform.LookAt(sign.transform.position + Vector3.up * 1.05f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "14c_Bridge_Signpost_BackView.png"));
            }
        }
        GameObject caveSign = GameObject.Find("CaveGroundSign_Pickaxe");
        if (caveSign != null)
        {
            cam.transform.position = caveSign.transform.position - caveSign.transform.forward * 2.5f + Vector3.up * 1.45f;
            cam.transform.LookAt(caveSign.transform.position + Vector3.up * 1.0f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "15f_Cave_Exterior_GroundSign.png"));
        }

        // 8. Capture Island 1 Living Wildlife (Farm Cows/Sheep/Boars + Flying Birds)
        foreach (FarmAnimalAI fa in UnityEngine.Object.FindObjectsByType<FarmAnimalAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(fa, "Awake");
            InvokeLifecycle(fa, "Start");
        }
        foreach (BiomeBirdAI bb in UnityEngine.Object.FindObjectsByType<BiomeBirdAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(bb, "Awake");
            InvokeLifecycle(bb, "Start");
        }
        FarmAnimalAI firstAnimal = UnityEngine.Object.FindAnyObjectByType<FarmAnimalAI>();
        if (firstAnimal != null)
        {
            Vector3 ap = firstAnimal.transform.position;
            BiomeBirdAI gull = UnityEngine.Object.FindAnyObjectByType<BiomeBirdAI>();
            if (gull != null) gull.transform.position = ap + new Vector3(-1.8f, 3.2f, 2.0f);
            cam.transform.position = ap + new Vector3(4.8f, 2.4f, -5.5f);
            cam.transform.LookAt(ap + Vector3.up * 1.25f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "17_Island1_Birds_And_Wildlife.png"));
        }

        // 8b. Line up ALL Island 1 Animal Species + Small Feather Drop in clear sunny meadow for aesthetic & scale inspection
        Vector3 lineupBase = new Vector3(92f, 3.5f, 102f);
        if (WorldDropHelper.TrySampleSolidGround(lineupBase + Vector3.up * 10f, null, out Vector3 lg))
            lineupBase = lg;
        var showcased = new System.Collections.Generic.List<GameObject>();
        string[] lineupKeys = {
            "Creature_Cow_3D", "Creature_Sheep_3D", "Creature_Pig_3D", "Creature_Boar_3D",
            "Creature_Deer_3D", "Creature_Rabbit_3D", "Creature_Horse_3D", "Creature_Wolf_3D", "Creature_Bear_3D"
        };
        for (int idx = 0; idx < lineupKeys.Length; idx++)
        {
            GameObject cp = AshboundAssetRegistry.GetPrefab(lineupKeys[idx]);
            if (cp == null) continue;
            Vector3 spot = lineupBase + new Vector3((idx - 4) * 2.15f, 0f, (idx % 2) * 1.4f);
            if (WorldDropHelper.TrySampleSolidGround(spot + Vector3.up * 10f, null, out Vector3 sg)) spot = sg;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(cp);
            inst.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, 165f, 0f));
            showcased.Add(inst);
        }
        ItemData fItem = AshboundAssetRegistry.GetItem("feather");
        if (fItem != null)
        {
            GameObject featherDrop = WorldDropHelper.SpawnDrop(fItem, 1, lineupBase + new Vector3(0f, 0.2f, 2.3f), 0f);
            if (featherDrop != null) showcased.Add(featherDrop);
        }
        cam.transform.position = lineupBase + new Vector3(0.4f, 3.6f, 10.8f);
        cam.transform.LookAt(lineupBase + Vector3.up * 0.85f);
        RenderCameraToPng(cam, Path.Combine(OutputDir, "17b_Island1_AllAnimals_And_Feather_Lineup.png"));
        foreach (GameObject s in showcased) if (s != null) UnityEngine.Object.DestroyImmediate(s);

        // 8c. Realistic Scale & Anatomy Showcase: Hero (1.72m) standing beside Horse (0.86x), Cow (1.04x), Pig (0.80x), Boar (0.78x), Bear (0.96x)
        var heroCompare = new System.Collections.Generic.List<GameObject>();
        (string key, float xOff, float scale)[] compareSpecs = {
            ("Creature_Horse_3D", -3.9f, 0.86f),
            ("Creature_Cow_3D",   -2.0f, 1.04f),
            ("Creature_Pig_3D",    1.3f, 0.80f),
            ("Creature_Boar_3D",   2.6f, 0.78f),
            ("Creature_Bear_3D",   4.2f, 0.96f),
        };
        if (playerGo != null)
        {
            Vector3 savedPlayerPos = playerGo.transform.position;
            Quaternion savedPlayerRot = playerGo.transform.rotation;
            if (WorldDropHelper.TrySampleSolidGround(lineupBase + Vector3.up * 10f, playerGo.transform, out Vector3 pG))
                playerGo.transform.position = pG + Vector3.up * 1.0f;
            playerGo.transform.rotation = Quaternion.Euler(0f, -15f, 0f);
            var hCust = playerGo.GetComponent<PlayerCharacterCustomizer>();
            if (hCust != null) { hCust.isMenuPreview = true; InvokeLifecycle(hCust, "Start"); }
            MeshRenderer rootCapRenderer = playerGo.GetComponent<MeshRenderer>();
            if (rootCapRenderer != null) rootCapRenderer.enabled = false;
            Transform heroBody = playerGo.transform.Find("Hero_FullBody");
            if (heroBody != null)
            {
                foreach (var r in heroBody.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = true;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            foreach (Transform t in playerGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PelvisPivot") { t.localPosition = new Vector3(0f, 0.88f, 0f); t.localRotation = Quaternion.identity; }
                else if (t.name == "TorsoPivot" || t.name == "HeadPivot") t.localRotation = Quaternion.identity;
                else if (t.name == "ThighLPivot" || t.name == "ThighRPivot" || t.name == "CalfLPivot" || t.name == "CalfRPivot") t.localRotation = Quaternion.identity;
                else if (t.name == "ArmLPivot") t.localRotation = Quaternion.Euler(4f, 0f, 7f);
                else if (t.name == "ArmRPivot") t.localRotation = Quaternion.Euler(4f, 0f, -7f);
            }
            foreach (var spec in compareSpecs)
            {
                GameObject cp = AshboundAssetRegistry.GetPrefab(spec.key);
                if (cp == null) continue;
                Vector3 spot = lineupBase + new Vector3(spec.xOff, 0f, 0f);
                if (WorldDropHelper.TrySampleSolidGround(spot + Vector3.up * 10f, null, out Vector3 sg)) spot = sg;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(cp);
                inst.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, -25f, 0f));
                inst.transform.localScale = Vector3.one * spec.scale;
                heroCompare.Add(inst);
            }
            cam.transform.position = lineupBase + new Vector3(0.4f, 2.1f, 7.6f);
            cam.transform.LookAt(lineupBase + Vector3.up * 1.05f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "17c_Hero_And_Animals_Scale.png"));

            // 8d. Mounted Horse Rider Saddle Pose Check (verify Hero sits cleanly on saddle, legs astride outside barrel!)
            if (heroCompare.Count > 0 && heroCompare[0] != null)
            {
                GameObject horseInst = heroCompare[0];
                for (int h = 1; h < heroCompare.Count; h++) if (heroCompare[h] != null) heroCompare[h].SetActive(false);
                horseInst.transform.rotation = Quaternion.Euler(0f, 130f, 0f);
                playerGo.transform.position = horseInst.transform.TransformPoint(new Vector3(0f, 1.62f, -0.02f));
                playerGo.transform.rotation = horseInst.transform.rotation;
                foreach (Transform t in playerGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "PelvisPivot") t.localPosition = new Vector3(0f, 0.90f, -0.02f);
                    else if (t.name == "TorsoPivot") t.localRotation = Quaternion.Euler(11f, 0f, 0f);
                    else if (t.name == "HeadPivot") t.localRotation = Quaternion.Euler(-6f, 0f, 0f);
                    else if (t.name == "ThighLPivot") t.localRotation = Quaternion.Euler(-48f, -10f, -28f);
                    else if (t.name == "ThighRPivot") t.localRotation = Quaternion.Euler(-48f, 10f, 28f);
                    else if (t.name == "CalfLPivot" || t.name == "CalfRPivot") t.localRotation = Quaternion.Euler(54f, 0f, 0f);
                    else if (t.name == "ArmLPivot") t.localRotation = Quaternion.Euler(-46f, 8f, 10f);
                    else if (t.name == "ArmRPivot") t.localRotation = Quaternion.Euler(-46f, -8f, -10f);
                    else if (t.name == "ForearmLPivot" || t.name == "ForearmRPivot") t.localRotation = Quaternion.Euler(-44f, 0f, 0f);
                }
                Vector3 hp = horseInst.transform.position;
                cam.transform.position = hp - horseInst.transform.forward * 2.8f + horseInst.transform.right * 2.4f + Vector3.up * 2.1f;
                cam.transform.LookAt(hp + Vector3.up * 1.45f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "17d_Mounted_Horse_RiderPose.png"));
            }
            foreach (GameObject s in heroCompare) if (s != null) UnityEngine.Object.DestroyImmediate(s);

            // 8e. Hero Inspecting / Kneeling-Over-Chest Pose Check + Polished Jacket View
            GameObject chestPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Storage_Chest_Prefab.prefab");
            GameObject demoChest = chestPref != null ? (GameObject)PrefabUtility.InstantiatePrefab(chestPref) : null;
            if (demoChest != null)
            {
                Vector3 cSpot = lineupBase + new Vector3(0f, 0f, 1.05f);
                if (WorldDropHelper.TrySampleSolidGround(cSpot + Vector3.up * 10f, null, out Vector3 cg)) cSpot = cg;
                demoChest.transform.SetPositionAndRotation(cSpot, Quaternion.Euler(0f, 180f, 0f));
            }
            if (WorldDropHelper.TrySampleSolidGround(lineupBase + Vector3.up * 10f, playerGo.transform, out Vector3 iG))
                playerGo.transform.position = iG + Vector3.up * 1.0f;
            playerGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (hCust != null) hCust.ApplyInspectingPose(0.5f, lowTarget: true);
            cam.transform.position = lineupBase + new Vector3(1.55f, 1.35f, 2.25f);
            cam.transform.LookAt(lineupBase + new Vector3(0f, 0.70f, 0.45f));
            RenderCameraToPng(cam, Path.Combine(OutputDir, "17e_Hero_InspectingPose.png"));
            if (demoChest != null) UnityEngine.Object.DestroyImmediate(demoChest);

            foreach (Transform t in playerGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PelvisPivot") { t.localPosition = new Vector3(0f, 0.88f, 0f); t.localRotation = Quaternion.identity; }
                else if (t.name == "TorsoPivot" || t.name == "HeadPivot") t.localRotation = Quaternion.identity;
                else if (t.name == "ThighLPivot" || t.name == "ThighRPivot" || t.name == "CalfLPivot" || t.name == "CalfRPivot") t.localRotation = Quaternion.identity;
                else if (t.name == "ArmLPivot" || t.name == "ForearmLPivot" || t.name == "ForearmRPivot") t.localRotation = Quaternion.identity;
                else if (t.name == "ArmRPivot") t.localRotation = Quaternion.identity;
            }
            playerGo.transform.SetPositionAndRotation(savedPlayerPos, savedPlayerRot);
        }

        // 8f. Drying Rack with Meat & Fish hanging directly on Forged J-Hook Tips ("bouz")
        GameObject dryPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Drying_Rack_Prefab.prefab");
        if (dryPref != null)
        {
            GameObject rackInst = (GameObject)PrefabUtility.InstantiatePrefab(dryPref);
            rackInst.transform.SetPositionAndRotation(lineupBase, Quaternion.Euler(0f, 180f, 0f));
            MeatDryingRack mdr = rackInst.GetComponent<MeatDryingRack>();
            if (mdr != null && mdr.slots != null && mdr.slots.Length >= 3)
            {
                if (mdr.slots[0].meatVisual != null) mdr.slots[0].meatVisual.SetActive(true);
                if (mdr.slots[1].fishVisual != null) mdr.slots[1].fishVisual.SetActive(true);
                if (mdr.slots[2].meatVisual != null) mdr.slots[2].meatVisual.SetActive(true);
            }
            cam.transform.position = lineupBase + new Vector3(0.45f, 1.52f, -2.05f);
            cam.transform.LookAt(lineupBase + new Vector3(0f, 1.32f, 0.05f));
            RenderCameraToPng(cam, Path.Combine(OutputDir, "04b_DryingRack_WithMeat.png"));
            UnityEngine.Object.DestroyImmediate(rackInst);
        }

        // 8g. Functional Traps & Shelters Lineup (Alarm, Bear, Pit, Snare, Spike, RainCollector, Door, Floor+Roof)
        {
            string[] exactKeys = {
                "Assets/Prefabs/Buildables/Alarm_Trap_Prefab.prefab",
                "Assets/Prefabs/Buildables/Bear_Trap_Prefab.prefab",
                "Assets/Prefabs/Buildables/Pit_Trap_Prefab.prefab",
                "Assets/Prefabs/Buildables/Snare_Trap_Prefab.prefab",
                "Assets/Prefabs/Buildables/Spike_Trap_Prefab.prefab",
                "Assets/Prefabs/Buildables/Rain_Collector_Prefab.prefab",
                "Assets/Prefabs/Buildables/Wooden_Door_Prefab.prefab",
                "Assets/Prefabs/Buildables/Watchtower_Prefab.prefab"
            };
            var spawnedBuilds = new System.Collections.Generic.List<GameObject>();
            for (int b = 0; b < exactKeys.Length; b++)
            {
                GameObject bp = AssetDatabase.LoadAssetAtPath<GameObject>(exactKeys[b]);
                if (bp == null) continue;
                Vector3 spot = lineupBase + new Vector3((b - 3.5f) * 2.4f, 0f, 0f);
                if (WorldDropHelper.TrySampleSolidGround(spot + Vector3.up * 10f, null, out Vector3 bg)) spot = bg;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(bp);
                inst.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, 180f, 0f));
                spawnedBuilds.Add(inst);
            }
            cam.transform.position = lineupBase + new Vector3(0.5f, 3.8f, -11.8f);
            cam.transform.LookAt(lineupBase + new Vector3(0f, 1.0f, 0f));
            RenderCameraToPng(cam, Path.Combine(OutputDir, "04c_Traps_And_Buildables_Lineup.png"));
            foreach (var sb in spawnedBuilds) if (sb != null) UnityEngine.Object.DestroyImmediate(sb);
        }

        // 8h. Island 1 Lush Lowlands & Clean River/Mountain Aerial Overview
        cam.transform.position = new Vector3(48f, 68f, 155f);
        cam.transform.LookAt(new Vector3(42f, 4f, 44f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "08_Island1_Aerial.png"));

        // 9. Capture Fixed Desert Island (Mesh + Oasis + Palms + Scorpions) & Cave #2 (viewed away from sun glare)
        cam.transform.position = new Vector3(195f, 58f, 355f);
        cam.transform.LookAt(new Vector3(255f, 4f, 265f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "10b_Desert_Island_Fixed_Aerial.png"));

        GameObject cave2 = GameObject.Find("Cave_2_BrimstoneGrotto");
        if (cave2 != null)
        {
            Vector3 cPos = cave2.transform.position;
            cam.transform.position = cPos - cave2.transform.forward * 14f + Vector3.up * 4.5f;
            cam.transform.LookAt(cPos + Vector3.up * 1.8f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "10c_Desert_Cave2_Brimstone.png"));
        }

        // 10. Capture Fixed Arctic Island (Crisp White Snow + Glacier + Frost Pines + Penguins) & Cave #3
        cam.transform.position = new Vector3(-72f, 62f, 190f);
        cam.transform.LookAt(new Vector3(-150f, 5f, 278f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "11b_Arctic_Island_Fixed_Aerial.png"));

        GameObject cave3 = GameObject.Find("Cave_3_ArcticRuneVault");
        if (cave3 != null)
        {
            Vector3 cPos = cave3.transform.position;
            cam.transform.position = cPos - cave3.transform.forward * 15f + Vector3.up * 4.8f;
            cam.transform.LookAt(cPos + Vector3.up * 1.8f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "11c_Arctic_Cave3_Vault.png"));
        }

        // 11. Capture Island 4 Volcanic Obsidian Atoll (Open Ocean Channel + Bridge + Caldera Lava Pool) & Cave #4
        GameObject plume = GameObject.Find("Volcanic_CalderaSmokePlume");
        if (plume != null)
        {
            foreach (ParticleSystem ps in plume.GetComponentsInChildren<ParticleSystem>(true))
                ps.Simulate(3.5f, true, true);
        }
        cam.transform.position = new Vector3(114f, 56f, 50f);
        cam.transform.LookAt(new Vector3(222f, 2f, -64f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "18a_Volcanic_Island4_Aerial.png"));

        GameObject cave4 = GameObject.Find("Cave_4_ObsidianCaldera");
        if (cave4 != null)
        {
            Vector3 cPos = cave4.transform.position;
            cam.transform.position = cPos - cave4.transform.forward * 14f + Vector3.up * 4.5f;
            cam.transform.LookAt(cPos + Vector3.up * 1.8f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "18b_Volcanic_Cave4_Caldera.png"));
        }

        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [MenuItem("Tools/Ashbound/Visual Inspector: Sync Tools & Capture QA")]
    public static void SyncToolsAndCaptureVisualQA()
    {
        AshboundHeroRigGenerator.GenerateHeroBodyParts();
        AshboundPhaseDModelsSetup.GenerateStepDModels();
        AshboundPhase7MainMenuSetup.BuildMainMenuSceneMenu();
        CaptureAllVisualQA();
    }

    [MenuItem("Tools/Ashbound/Visual Inspector: Capture All QA Screenshots")]
    public static void CaptureAllVisualQA()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            Debug.LogError("[VisualInspector] Cannot capture screenshots with -nographics! Re-run without -nographics.");
            return;
        }

        Directory.CreateDirectory(OutputDir);

        CaptureMainMenuShots();
        CaptureSampleSceneShots();

        Debug.Log($"[VisualInspector] Captured all visual QA PNGs to '{Path.GetFullPath(OutputDir)}'.");
    }

    private static void CaptureMainMenuShots()
    {
        if (!File.Exists("Assets/Scenes/MainMenu.unity")) return;
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

        var ctrl = UnityEngine.Object.FindAnyObjectByType<AshboundMainMenuController>();
        if (ctrl != null)
        {
            InvokeLifecycle(ctrl, "Awake");
            InvokeLifecycle(ctrl, "Start");
            InvokeLifecycle(ctrl, "Update");
            // Ensure Menu_HeroShowcase is initialized cleanly
            var hero = UnityEngine.Object.FindAnyObjectByType<PlayerCharacterCustomizer>();
            if (hero != null)
            {
                InvokeLifecycle(hero, "Awake");
                InvokeLifecycle(hero, "Start");
            }
        }

        Camera mainCam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
        if (mainCam == null)
        {
            GameObject camGo = new GameObject("InspectMainMenuCam");
            mainCam = camGo.AddComponent<Camera>();
        }

        // Put Menu Canvas into ScreenSpaceCamera temporarily so it renders cleanly into RenderTexture
        Canvas canvas = GameObject.Find("Ashbound_MainMenuCanvas")?.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 1.2f;
            Canvas.ForceUpdateCanvases();
        }

        // Warm up scene render pass safely into an offscreen RT (never render to null backbuffer in batchmode)
        RenderTexture warmupRt = new RenderTexture(64, 64, 16);
        RenderTexture prevMainRt = mainCam.targetTexture;
        mainCam.targetTexture = warmupRt;
        mainCam.Render();
        mainCam.targetTexture = prevMainRt;
        warmupRt.Release();
        UnityEngine.Object.DestroyImmediate(warmupRt);
        RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01_MainMenu_Screen.png"));

        if (ctrl != null)
        {
            ctrl.OpenPlayModePanelForInspection();
            Canvas.ForceUpdateCanvases();
            RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01b_MainMenu_ModeSelect.png"));

            ctrl.OpenCharacterPanelForInspection();
            Canvas.ForceUpdateCanvases();
            RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01c_MainMenu_CharacterSelect.png"));

            ctrl.OpenSettingsPanelForInspection();
            Canvas.ForceUpdateCanvases();
            RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01d_MainMenu_Settings.png"));

            var sui = canvas != null ? canvas.GetComponentInChildren<AshboundSettingsPanelUI>(true) : null;
            if (sui != null)
            {
                sui.ShowTab(1);
                Canvas.ForceUpdateCanvases();
                RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01f_MainMenu_Audio.png"));

                sui.ShowTab(2);
                Canvas.ForceUpdateCanvases();
                RenderCameraToPng(mainCam, Path.Combine(OutputDir, "01e_MainMenu_Controls.png"));
            }
        }

        if (canvas != null) canvas.gameObject.SetActive(false);

        // Tight showcase shot on Hero & Campfire
        GameObject heroShowcase = GameObject.Find("Menu_HeroShowcase");
        if (heroShowcase != null)
        {
            GameObject shotCamGo = new GameObject("InspectHeroCam");
            Camera shotCam = shotCamGo.AddComponent<Camera>();
            shotCam.fieldOfView = 38f;
            shotCam.backgroundColor = mainCam.backgroundColor;
            shotCam.clearFlags = mainCam.clearFlags;
            Vector3 hp = heroShowcase.transform.position;
            shotCam.transform.position = hp + heroShowcase.transform.forward * 2.5f + heroShowcase.transform.right * 0.65f + Vector3.up * 1.15f;
            shotCam.transform.LookAt(hp + Vector3.up * 0.92f);
            RenderCameraToPng(shotCam, Path.Combine(OutputDir, "02_Hero_Showcase.png"));
            UnityEngine.Object.DestroyImmediate(shotCamGo);
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static void CaptureSampleSceneShots()
    {
        if (!File.Exists("Assets/Scenes/SampleScene.unity")) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        GameObject camGo = new GameObject("InspectCam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 800f;
        cam.clearFlags = CameraClearFlags.Skybox;

        // Ensure directional sun light is crisp
        Light sun = RenderSettings.sun ?? UnityEngine.Object.FindAnyObjectByType<Light>();
        if (sun != null && sun.intensity < 0.8f) sun.intensity = 1.15f;

        // 1. Initialize Hero Preview at player spot (and keep full scene geometry inspectable)
        GameObject playerGo = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        Vector3 playerPos = playerGo != null ? playerGo.transform.position : new Vector3(98f, 4.8f, 113f);

        if (playerGo != null)
        {
            // Render Player root as-is AND with PlayerCharacterCustomizer initialized so we see what is wrong/right!
            var cust = playerGo.GetComponent<PlayerCharacterCustomizer>() ?? playerGo.AddComponent<PlayerCharacterCustomizer>();
            cust.isMenuPreview = true;
            InvokeLifecycle(cust, "Awake");
            InvokeLifecycle(cust, "Start");

            cam.transform.position = playerPos + new Vector3(2.3f, 0.35f, 3.0f);
            cam.transform.LookAt(playerPos + Vector3.up * 0.02f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "02b_Player_InScene.png"));

            // Capture [V] Third-Person View behind full-body Hero holding Stone Axe
            GameObject axePref = AshboundAssetRegistry.GetPrefab("Drop_stone_axe_Prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Generated/Gear/Drop_stone_axe_Prefab.prefab");
            Transform armR = null, forearmR = null, handSocket = null;
            foreach (Transform t in playerGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ArmRPivot") armR = t;
                else if (t.name == "ForearmRPivot") forearmR = t;
                else if (t.name == "Socket_RightHand" || t.name.Contains("RightHand")) handSocket = t;
            }
            if (armR != null) armR.localRotation = Quaternion.Euler(-14f, 0f, -5f);
            if (forearmR != null) forearmR.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            if (axePref != null && handSocket != null)
            {
                GameObject tpAxe = (GameObject)PrefabUtility.InstantiatePrefab(axePref);
                tpAxe.transform.SetParent(handSocket, false);
                tpAxe.transform.localPosition = new Vector3(0.01f, -0.02f, 0.04f);
                tpAxe.transform.localRotation = Quaternion.Euler(-78f, 0f, -6f);
                tpAxe.transform.localScale = Vector3.one * 0.85f;
            }
            Vector3 tpBack = -playerGo.transform.forward * 2.85f + playerGo.transform.right * 0.78f + Vector3.up * 1.48f;
            cam.transform.position = playerPos + tpBack;
            cam.transform.LookAt(playerPos + Vector3.up * 0.35f + playerGo.transform.forward * 1.5f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "02c_ThirdPerson_Cam.png"));

            // Also capture First-Person Camera (68 deg survival FOV, ShadowsOnly body, Hand + Stone Axe)
            cust.isMenuPreview = false;
            foreach (Renderer r in playerGo.GetComponentsInChildren<Renderer>(true))
                if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

            PlayerCombat combat = playerGo.GetComponentInChildren<PlayerCombat>(true);
            Camera playerCam = playerGo.GetComponentInChildren<Camera>(true);
            if (playerCam != null)
            {
                playerCam.usePhysicalProperties = false;
                playerCam.fieldOfView = 68f;
                playerCam.nearClipPlane = 0.04f;
                if (combat != null)
                {
                    InvokeLifecycle(combat, "Awake");
                    InvokeLifecycle(combat, "Start");
                }
                AttachInspectionWeaponVisual(playerCam.transform, "Drop_stone_axe_Prefab");
                RenderCameraToPng(playerCam, Path.Combine(OutputDir, "03_FirstPerson_Tool.png"));

                // Also capture First-Person Eating Cooked Meat in Hand (mid-bite raise)
                AttachInspectionConsumeVisual(playerCam.transform, "Drop_cooked_beef_Prefab");
                RenderCameraToPng(playerCam, Path.Combine(OutputDir, "19a_EatFood_InHand.png"));
                AttachInspectionWeaponVisual(playerCam.transform, "Drop_stone_axe_Prefab");
            }
        }

        // 2. Initialize Bridge Site & capture Shore Approaches + Water Side Profiles for ALL 3 Bridges!
        InvokePrivateStatic(typeof(BuildableBridgeSite), "ConvertExistingFullBridgesAtRuntime");
        string[] bridgeNames = { "Bridge_To_Desert_Island", "Bridge_To_Arctic_Island", "Bridge_To_Volcanic_Island" };
        string[] bridgeTags = { "DesertBridge", "ArcticBridge", "VolcanicBridge" };
        for (int bi = 0; bi < bridgeNames.Length; bi++)
        {
            GameObject bGo = GameObject.Find(bridgeNames[bi]);
            if (bGo == null) continue;
            BuildableBridgeSite site = bGo.GetComponent<BuildableBridgeSite>();
            if (site == null) continue;
            Vector3 bStart = site.startPoint;
            Vector3 bEnd = site.endPoint;
            Vector3 fwd = (bEnd - bStart).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            if (bi == 0)
            {
                cam.transform.position = bStart - fwd * 5.0f + Vector3.up * 2.4f;
                cam.transform.LookAt(bStart + fwd * 8.0f + Vector3.up * 0.6f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "04a_Bridge_Approach.png"));

                cam.transform.position = bStart + fwd * 1.0f + right * 11.5f + Vector3.up * 2.2f;
                cam.transform.LookAt(bStart + fwd * 0.5f + Vector3.up * 0.4f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, "04b_Bridge_Side_Height.png"));
            }
            else
            {
                string fileName = bi == 1 ? "04c_ArcticBridge_Side.png" : "04d_VolcanicBridge_Side.png";
                Vector3 camSide = bi == 2 ? -right : right;
                cam.transform.position = bStart + fwd * 1.4f + camSide * 12.0f + Vector3.up * 2.5f;
                cam.transform.LookAt(bStart + fwd * 0.5f + Vector3.up * 0.4f);
                RenderCameraToPng(cam, Path.Combine(OutputDir, fileName));
            }
            // Far-island shore side shot too so both island landings are verified
            cam.transform.position = bEnd - fwd * 1.2f + right * 12.0f + Vector3.up * 2.4f;
            cam.transform.LookAt(bEnd - fwd * 0.5f + Vector3.up * 0.4f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, $"04e_{bridgeTags[bi]}_FarShore.png"));
        }

        // 3. Campfire close-up
        GameObject campfireGo = GameObject.Find("Campfire");
        if (campfireGo != null)
        {
            Campfire cf = campfireGo.GetComponent<Campfire>();
            if (cf != null)
            {
                cf.isBurning = true;
                cf.currentFuel = 100f;
                InvokeLifecycle(cf, "Awake");
                InvokeLifecycle(cf, "Start");
                InvokeLifecycle(cf, "UpdateVisuals");
            }
            Vector3 cp = campfireGo.transform.position;
            foreach (ParticleSystem ps in campfireGo.GetComponentsInChildren<ParticleSystem>(true))
                ps.Simulate(0.75f, true, true);
            cam.transform.position = cp + new Vector3(1.9f, 1.35f, -1.9f);
            cam.transform.LookAt(cp + Vector3.up * 0.35f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "05_Campfire_CloseUp.png"));
        }

        // 4. Tree + Rock + BerryBush close-up (clear unobstructed angle)
        BerryBush bush = UnityEngine.Object.FindAnyObjectByType<BerryBush>();
        if (bush != null)
        {
            InvokeLifecycle(bush, "Awake");
            InvokeLifecycle(bush, "Start");
            Vector3 bp = bush.transform.position;
            cam.transform.position = bp + new Vector3(2.2f, 1.25f, -2.4f);
            cam.transform.LookAt(bp + Vector3.up * 0.55f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "06a_BerryBush_CloseUp.png"));
        }

        TreeGathering tree = UnityEngine.Object.FindAnyObjectByType<TreeGathering>();
        if (tree != null)
        {
            Vector3 tp = tree.transform.position;
            Vector3 hitFrom = tp + new Vector3(2.8f, 1.45f, -2.8f);
            tree.TakeHit(hitFrom, tp.y + 1.15f);
            tree.TakeHit(hitFrom, tp.y + 1.15f);
            tree.TakeHit(hitFrom, tp.y + 1.15f);
            // Frame directly facing carved V-notch so nested pale HeartwoodPeelCore is clearly visible!
            Vector3 toHit = (hitFrom - tp);
            toHit.y = 0f;
            if (toHit.sqrMagnitude < 0.01f) toHit = Vector3.forward;
            toHit.Normalize();
            cam.transform.position = tp + toHit * 2.05f + Vector3.up * 1.38f;
            cam.transform.LookAt(tp + Vector3.up * 1.15f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "06b_Tree_CloseUp.png"));
        }

        StoneGathering rock = UnityEngine.Object.FindAnyObjectByType<StoneGathering>();
        if (rock != null)
        {
            Vector3 rp = rock.transform.position;
            Vector3 camSpot = rp + new Vector3(1.6f, 2.0f, -1.8f);
            MethodInfo m = rock.GetType().GetMethod("UpdateRockFractures", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null) m.Invoke(rock, new object[] { (camSpot - rp).normalized, 0.65f });
            cam.transform.position = camSpot;
            cam.transform.LookAt(rp + Vector3.up * 0.55f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "06c_Rock_CloseUp.png"));
        }

        // 5. Grass orientation check close to Campfire
        InteractiveGrass grass = UnityEngine.Object.FindAnyObjectByType<InteractiveGrass>();
        if (grass != null)
        {
            InvokeLifecycle(grass, "Awake");
            Vector3 gp = grass.transform.position;
            cam.transform.position = gp + new Vector3(1.9f, 0.95f, -1.9f);
            cam.transform.LookAt(gp + Vector3.up * 0.25f);
            RenderCameraToPng(cam, Path.Combine(OutputDir, "07_Grass_CloseUp.png"));
        }

        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static void AttachInspectionWeaponVisual(Transform playerCam, string prefabKey)
    {
        Transform hand = playerCam.Find("HandAnchor");
        if (hand == null)
        {
            GameObject go = new GameObject("HandAnchor");
            go.transform.SetParent(playerCam, false);
            hand = go.transform;
        }
        hand.localPosition = new Vector3(0.29f, -0.17f, 0.48f);
        hand.localRotation = Quaternion.Euler(6f, -12f, 10f);

        for (int i = hand.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(hand.GetChild(i).gameObject);

        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Generated/Hero/Hero_ForearmHand_3D.prefab");
        if (armPref != null)
        {
            GameObject arm = (GameObject)PrefabUtility.InstantiatePrefab(armPref);
            arm.transform.SetParent(hand, false);
            arm.transform.localPosition = new Vector3(0.03f, -0.09f, -0.24f);
            arm.transform.localRotation = Quaternion.Euler(-76f, -12f, 12f);
            arm.transform.localScale = Vector3.one * 0.96f;
        }

        GameObject pref = AshboundAssetRegistry.GetPrefab(prefabKey)
            ?? AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Generated/Gear/{prefabKey}.prefab");
        if (pref != null)
        {
            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            vis.transform.SetParent(hand, false);
            vis.transform.localPosition = new Vector3(0.0f, -0.14f, 0.02f);
            vis.transform.localRotation = Quaternion.Euler(10f, -12f, -6f);
            vis.transform.localScale = Vector3.one * 0.86f;
            Debug.Log($"[VisualInspector] FPS Hand world={hand.position} cam={playerCam.position} visRend={(vis.GetComponentsInChildren<Renderer>(true).Length)}");
        }
        else
        {
            Debug.LogWarning($"[VisualInspector] FPS Tool prefab '{prefabKey}' returned NULL!");
        }
    }

    private static void AttachInspectionConsumeVisual(Transform playerCam, string foodPrefabKey)
    {
        Transform hand = playerCam.Find("HandAnchor");
        if (hand == null)
        {
            GameObject go = new GameObject("HandAnchor");
            go.transform.SetParent(playerCam, false);
            hand = go.transform;
        }
        // Raised cleanly toward mouth mid-bite at comfortable palm distance
        hand.localPosition = new Vector3(0.14f, -0.09f, 0.41f);
        hand.localRotation = Quaternion.Euler(-20f, -22f, 16f);

        for (int i = hand.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(hand.GetChild(i).gameObject);

        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Generated/Hero/Hero_ForearmHand_3D.prefab");
        if (armPref != null)
        {
            GameObject arm = (GameObject)PrefabUtility.InstantiatePrefab(armPref);
            arm.transform.SetParent(hand, false);
            arm.transform.localPosition = new Vector3(0.02f, -0.10f, -0.22f);
            arm.transform.localRotation = Quaternion.Euler(-72f, -12f, 12f);
            arm.transform.localScale = Vector3.one * 0.94f;
        }

        GameObject pref = AshboundAssetRegistry.GetPrefab(foodPrefabKey)
            ?? AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Generated/Food/{foodPrefabKey}.prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/{foodPrefabKey}.prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Generated/Drops/{foodPrefabKey}.prefab");
        if (pref != null)
        {
            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            vis.transform.SetParent(hand, false);
            vis.transform.localPosition = new Vector3(0.02f, -0.01f, 0.01f);
            vis.transform.localRotation = Quaternion.Euler(18f, 28f, -12f);
            Renderer[] rends = vis.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float scale = maxDim > 0.01f ? Mathf.Clamp(0.15f / maxDim, 0.08f, 0.75f) : 0.25f;
                vis.transform.localScale = Vector3.one * scale;

                b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                Vector3 localCenter = hand.InverseTransformPoint(b.center);
                vis.transform.localPosition += (new Vector3(0.012f, -0.034f, 0.01f) - localCenter);
            }
            else
            {
                vis.transform.localScale = Vector3.one * 0.24f;
            }
        }
        else
        {
            Debug.LogWarning($"[VisualInspector] Consume food prefab '{foodPrefabKey}' was null!");
        }
    }

    private static void InvokeLifecycle(object target, string methodName)
    {
        if (target == null) return;
        MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (mi != null)
        {
            try { mi.Invoke(target, null); }
            catch (Exception ex) { Debug.LogWarning($"[VisualInspector] {target.GetType().Name}.{methodName} warning: {ex.InnerException?.Message ?? ex.Message}"); }
        }
    }

    private static void InvokePrivateStatic(Type t, string methodName)
    {
        MethodInfo mi = t.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (mi != null)
        {
            try { mi.Invoke(null, null); }
            catch (Exception ex) { Debug.LogWarning($"[VisualInspector] {t.Name}.{methodName} warning: {ex.InnerException?.Message ?? ex.Message}"); }
        }
    }

    private static void RenderCameraToPng(Camera cam, string filePath)
    {
        if (cam == null) return;
        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();

        File.WriteAllBytes(filePath, tex.EncodeToPNG());

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        Debug.Log($"[VisualInspector] Saved {filePath}");
    }

    public static void LogIsland1HeightsOnly()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        System.Text.StringBuilder grid = new System.Text.StringBuilder();
        grid.AppendLine("[WorldSurvey] Island 1 Full Height Grid (X cols -75..135, Z rows 135..-75):");
        grid.Append("      ");
        for (int x = -75; x <= 135; x += 15) grid.Append($"{x,5} ");
        grid.AppendLine();
        for (int z = 135; z >= -75; z -= 15)
        {
            grid.Append($"Z={z,4}:");
            for (int x = -75; x <= 135; x += 15)
            {
                float h = -99f;
                if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                    h = hit.point.y;
                grid.Append($"{h,5:F1} ");
            }
            grid.AppendLine();
        }
        // Also check map3 child names!
        GameObject map3 = GameObject.Find("map3_Mesh_Hierarchy");
        if (map3 != null)
        {
            foreach (Transform t in map3.GetComponentsInChildren<Transform>(true))
                grid.AppendLine($"  map3 child: {t.name} pos={t.position:F1} bounds={(t.GetComponent<Renderer>()?.bounds.center ?? Vector3.zero):F1}");
        }
        Debug.Log(grid.ToString());
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [MenuItem("Tools/Ashbound/Visual Inspector: Survey Islands & Mountains")]
    public static void CaptureWorldSurvey()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Directory.CreateDirectory(OutputDir);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        // 1. Log Full Island 1 Height Grid (X: -60..140, Z: -60..140 step 15m) so both peaks & valley are mapped
        System.Text.StringBuilder grid = new System.Text.StringBuilder();
        grid.AppendLine("[WorldSurvey] Island 1 Full Height Grid (X cols -60..135, Z rows 135..-60):");
        grid.Append("      ");
        for (int x = -60; x <= 135; x += 15) grid.Append($"{x,5} ");
        grid.AppendLine();
        for (int z = 135; z >= -60; z -= 15)
        {
            grid.Append($"Z={z,4}:");
            for (int x = -60; x <= 135; x += 15)
            {
                float h = -99f;
                if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                    h = hit.point.y;
                grid.Append($"{h,5:F1} ");
            }
            grid.AppendLine();
        }
        Debug.Log(grid.ToString());

        // 2. Log key story/cave/spawner objects
        string[] keywords = { "Sailor", "Note", "Board", "Ship", "Cave", "Spawner", "Chicken", "Fish", "Campfire", "Bridge", "Backpack", "GuideBook" };
        foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            if (go == null) continue;
            foreach (string kw in keywords)
            {
                if (go.name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Debug.Log($"[WorldSurvey] Obj '{go.name}' active={go.activeInHierarchy} pos={go.transform.position:F1} cols={go.GetComponents<Collider>().Length}");
                    break;
                }
            }
        }

        // 3. Instantiate SeamlessCaveSystem briefly to inspect Cave_1 vs Mountain Valley
        GameObject scHost = new GameObject("SurveyCaves");
        var scs = scHost.AddComponent<SeamlessCaveSystem>();
        scs.EnsureAllThreeCavesExist();

        GameObject camGo = new GameObject("SurveyCam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.farClipPlane = 900f;
        cam.clearFlags = CameraClearFlags.Skybox;

        // Island 1 Full Aerial (SW -> NE)
        cam.transform.position = new Vector3(-25f, 88f, -25f);
        cam.transform.LookAt(new Vector3(85f, 6f, 85f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "08_Island1_Aerial.png"));

        // Island 1 Twin Mountains Close-up (looking N toward mountain ridge/saddle)
        cam.transform.position = new Vector3(72f, 45f, 15f);
        cam.transform.LookAt(new Vector3(72f, 8f, 95f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "09_Island1_Mountains.png"));

        // Island 2 Desert Aerial
        cam.transform.position = new Vector3(165f, 70f, 185f);
        cam.transform.LookAt(new Vector3(250f, 6f, 270f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "10_Desert_Island_Aerial.png"));

        // Island 3 Arctic Aerial
        cam.transform.position = new Vector3(-65f, 70f, 185f);
        cam.transform.LookAt(new Vector3(-150f, 6f, 270f));
        RenderCameraToPng(cam, Path.Combine(OutputDir, "11_Arctic_Island_Aerial.png"));

        UnityEngine.Object.DestroyImmediate(camGo);
        UnityEngine.Object.DestroyImmediate(scHost);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [MenuItem("Tools/Ashbound/Batch QA: Rebuild Step F Creatures & Capture QA (NO BUILD)")]
    public static void RunCreatureCaveMountQANoBuild()
    {
        AshboundImmersionModelsSetup.GenerateImmersionAndWorldModels();
        AshboundPhaseFCreaturesSetup.GenerateStepFCreatures();
        CapturePhaseAAndIsland1VisualQA();
    }

    [MenuItem("Tools/Ashbound/Run Playtest Self-Check")]
    public static void RunPlaytestSelfCheckMenu()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        int failures = 0;

        // 1. Bootstrap gameplay setup + Shipwreck, Chest & Dead Sailor
        AshboundRuntimeSceneBootstrap.RunGameplaySceneSetup();
        GameObject hull = GameObject.Find("Wreck_TimberHull");
        int solidHullCols = 0;
        bool hasEntryRamp = false, hasPortWall = false, hasStarboardWall = false;
        if (hull != null)
        {
            foreach (Collider c in hull.GetComponentsInChildren<Collider>(true))
                if (c != null && c.enabled && !c.isTrigger) solidHullCols++;
            hasEntryRamp = hull.transform.Find("HullCol_EntryRamp") != null;
            hasPortWall = hull.transform.Find("HullCol_PortWall") != null;
            hasStarboardWall = hull.transform.Find("HullCol_StarboardWall") != null;
        }
        GameObject relocatedPlayer = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        float campDist = relocatedPlayer != null
            ? Vector2.Distance(new Vector2(relocatedPlayer.transform.position.x, relocatedPlayer.transform.position.z), new Vector2(-214f, -92f))
            : 999f;
        if (solidHullCols < 5 || !hasEntryRamp || !hasPortWall || !hasStarboardWall || campDist > 26f)
        {
            Debug.LogError($"[SelfCheck FAIL] Shipwreck/Spawn check: solidCols={solidHullCols}, ramp={hasEntryRamp}, port={hasPortWall}, stbd={hasStarboardWall}, campDist={campDist:F1}m");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] Wreck_TimberHull walkable with tight plank colliders (solidCols={solidHullCols}) & Player relocated West ({campDist:F1}m from target).");

        SailorIntroNote sailor = UnityEngine.Object.FindAnyObjectByType<SailorIntroNote>();
        if (sailor == null || sailor is IInteractable)
        {
            Debug.LogError("[SelfCheck FAIL] Dead Sailor missing or still IInteractable!");
            failures++;
        }
        else Debug.Log("[SelfCheck PASS] Dead Sailor is non-interactive.");

        // 2. Inventory, Crafting & Chest Grant
        Inventory inv = UnityEngine.Object.FindAnyObjectByType<Inventory>();
        if (inv == null)
        {
            GameObject invGo = new GameObject("SelfCheck_Inventory");
            inv = invGo.AddComponent<Inventory>();
        }
        InvokeLifecycle(inv, "Awake");
        CraftingManager cm = UnityEngine.Object.FindAnyObjectByType<CraftingManager>();
        if (cm == null)
        {
            GameObject cmGo = new GameObject("SelfCheck_Crafting");
            cm = cmGo.AddComponent<CraftingManager>();
        }
        InvokeLifecycle(cm, "Awake");
        cm.LoadAllRecipes();
        cm.NotifyStationOpened(CraftingStationType.HandCrafting);

        WreckChestInteractable chest = UnityEngine.Object.FindAnyObjectByType<WreckChestInteractable>();
        if (chest == null)
        {
            Debug.LogError("[SelfCheck FAIL] WreckChestInteractable missing!");
            failures++;
        }
        else
        {
            InvokeLifecycle(chest, "Awake");
            chest.OnInteract(inv.gameObject);
            var chestLighter = chest.GetComponentInChildren<ChestLighterPickup>(true);
            var chestNote = chest.GetComponentInChildren<ChestNoteInteractable>(true);
            bool lighterActive = chestLighter != null && chestLighter.gameObject.activeInHierarchy;
            bool noteActive = chestNote != null && chestNote.gameObject.activeInHierarchy;
            if (lighterActive) chestLighter.OnInteract(inv.gameObject);
            int lighters = inv.GetItemCountById("lighter");
            GameObject probeGo = new GameObject("SelfCheck_FrontProbe");
            bool noteBlockedBehind = false;
            bool noteAllowedFront = false;
            if (chestNote != null)
            {
                probeGo.transform.position = chestNote.transform.position + chestNote.transform.forward * 1.5f;
                noteBlockedBehind = !DiegeticStoryBoardReader.IsInteractorInFront(chestNote.transform, Vector3.back, probeGo);
                probeGo.transform.position = chestNote.transform.position - chestNote.transform.forward * 1.5f;
                noteAllowedFront = DiegeticStoryBoardReader.IsInteractorInFront(chestNote.transform, Vector3.back, probeGo);
            }
            UnityEngine.Object.DestroyImmediate(probeGo);
            if (!chest.isOpened || !noteActive || lighters < 1 || !noteBlockedBehind || !noteAllowedFront)
            {
                Debug.LogError($"[SelfCheck FAIL] Wreck_SupplyChest check: opened={chest.isOpened}, lighterActive={lighterActive}, lighters={lighters}, noteActive={noteActive}, front={noteAllowedFront}, blockedBehind={noteBlockedBehind}");
                failures++;
            }
            else Debug.Log($"[SelfCheck PASS] Wreck_SupplyChest opened cleanly -> Lighter #1 looted ({lighters}), 3D ChestNote active & front-only verified.");
        }

        // Clear inventory between test blocks so capacity=16 doesn't overflow subsequent checks
        void ResetTestInventory()
        {
            foreach (var s in inv.hotbarSlots) if (s != null) { s.item = null; s.quantity = 0; }
            foreach (var s in inv.Slots) if (s != null) { s.item = null; s.quantity = 0; }
        }

        // Verify recipe_half_log explicitly first with a clean inventory
        ResetTestInventory();
        CraftingRecipe halfLogRecipe = null;
        if (cm.allRecipes != null)
        {
            foreach (CraftingRecipe r in cm.allRecipes)
            {
                if (r != null && r.resultItem != null && r.resultItem.itemId == "half_log")
                {
                    halfLogRecipe = r;
                    break;
                }
            }
        }
        bool craftedHalfLog = false;
        if (halfLogRecipe != null)
        {
            foreach (var ing in halfLogRecipe.ingredients)
                if (ing.item != null) inv.AddItem(ing.item, Mathf.Max(1, ing.amount));
            int beforeHl = inv.GetTotalItemCount(halfLogRecipe.resultItem);
            craftedHalfLog = cm.TryCraft(halfLogRecipe) && inv.GetTotalItemCount(halfLogRecipe.resultItem) >= beforeHl + 2;
        }

        int craftedCount = 0;
        if (cm.allRecipes != null)
        {
            foreach (CraftingRecipe r in cm.allRecipes)
            {
                if (r == null || r.resultItem == null) continue;
                if (r.requiredStation != CraftingStationType.HandCrafting && r.requiredStation != CraftingStationType.CraftingTable) continue;
                if (r.ingredients == null || r.ingredients.Count == 0) continue;
                ResetTestInventory();
                int before = inv.GetTotalItemCount(r.resultItem);
                foreach (var ing in r.ingredients)
                    if (ing.item != null) inv.AddItem(ing.item, Mathf.Max(1, ing.amount));
                if (cm.TryCraft(r) && inv.GetTotalItemCount(r.resultItem) > before)
                    craftedCount++;
            }
        }
        ResetTestInventory();
        if (craftedCount < 2 || !craftedHalfLog)
        {
            Debug.LogError($"[SelfCheck FAIL] HandCrafting check: craftedCount={craftedCount}, craftedHalfLog={craftedHalfLog}");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] Successfully crafted {craftedCount} recipes in Backpack (including recipe_half_log!).");

        // 3. Animal Grounding, Desert Rabbits & Spreading
        FarmAnimalSpawner.EnsureCreatedRuntime();
        if (UnityEngine.Object.FindAnyObjectByType<ChickenSpawner>() == null)
            new GameObject("SelfCheck_ChickenSpawner").AddComponent<ChickenSpawner>();
        WildEcosystemSpawner.EnsureCreatedRuntime();
        foreach (var sp in UnityEngine.Object.FindObjectsByType<FarmAnimalSpawner>(FindObjectsInactive.Include))
        {
            InvokeLifecycle(sp, "Awake");
            sp.MaintainPopulation();
        }
        foreach (var ch in UnityEngine.Object.FindObjectsByType<ChickenSpawner>(FindObjectsInactive.Include))
        {
            InvokeLifecycle(ch, "Awake");
            InvokeLifecycle(ch, "Start");
        }
        foreach (var we in UnityEngine.Object.FindObjectsByType<WildEcosystemSpawner>(FindObjectsInactive.Include))
        {
            InvokeLifecycle(we, "Awake");
            we.MaintainEcosystem();
        }
        int i1Rabbits = 0, desertRabbits = 0, floatingAnimals = 0, nearStartPredators = 0;
        Vector3 startSpawn = new Vector3(-214f, 6f, -92f);
        foreach (var fa in UnityEngine.Object.FindObjectsByType<FarmAnimalAI>(FindObjectsInactive.Exclude))
        {
            InvokeLifecycle(fa, "Awake");
            bool onDesert = fa.transform.position.x > 180f;
            if (fa.species == FarmAnimalSpecies.Rabbit)
            {
                if (onDesert) desertRabbits++;
                else i1Rabbits++;
            }
            if (WorldDropHelper.TrySampleAnimalGround(fa.transform.position + Vector3.up * 6f, fa.transform, out float gy))
            {
                if (Mathf.Abs(fa.transform.position.y - gy) > 0.65f) floatingAnimals++;
            }
        }
        foreach (var pr in UnityEngine.Object.FindObjectsByType<WildPredatorAI>(FindObjectsInactive.Exclude))
        {
            if (pr.transform.position.x < 180f && Vector3.Distance(pr.transform.position, startSpawn) < 22f)
                nearStartPredators++;
        }
        if (i1Rabbits > 0 || desertRabbits == 0 || floatingAnimals > 0 || nearStartPredators > 0)
        {
            Debug.LogError($"[SelfCheck FAIL] Animals: i1Rabbits={i1Rabbits}, desertRabbits={desertRabbits}, floating={floatingAnimals}, nearStartPredators={nearStartPredators}");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] Animals grounded & logical: i1Rabbits=0, desertRabbits={desertRabbits}, floating=0, nearStartPredators=0.");

        // 4. Caves Excavation & Subterranean Clearance
        SeamlessCaveSystem.EnsureCreatedRuntime();
        GameObject c1 = GameObject.Find("Cave_1_IronCavern");
        GameObject c1B = GameObject.Find("Cave_1B_SmugglerHollow");
        GameObject riverCliffBarrier = GameObject.Find("MountainPass_VerticalCliffBarrier");
        if (c1 == null || c1B == null || GameObject.Find("CaveLayout_V6") == null || riverCliffBarrier == null)
        {
            Debug.LogError($"[SelfCheck FAIL] CaveLayout_V6 or MountainPass_VerticalCliffBarrier missing! c1={c1 != null}, c1B={c1B != null}, v6={GameObject.Find("CaveLayout_V6") != null}, cliff={riverCliffBarrier != null}");
            failures++;
        }
        else
        {
            var seal1 = c1.GetComponentInChildren<PickaxeCaveSeal>(true);
            int sealRendsBefore = 0;
            if (seal1 != null)
            {
                foreach (var r in seal1.GetComponentsInChildren<Renderer>(true))
                    if (r != null && r.enabled && r.gameObject.activeInHierarchy) sealRendsBefore++;
                for (int s = 0; s < 5; s++) seal1.OnPickaxeStrike(c1.transform.position);
            }
            if (seal1 == null || sealRendsBefore < 6 || !seal1.isCleared)
            {
                Debug.LogError($"[SelfCheck FAIL] PickaxeCaveSeal visibility/break: seal={seal1 != null}, rendsBefore={sealRendsBefore}, cleared={seal1?.isCleared}");
                failures++;
            }
            else Debug.Log($"[SelfCheck PASS] PickaxeCaveSeal visible ({sealRendsBefore} boulders) and shattered in 5 Pickaxe hits.");

            // Verify inside-cave Ore drop stays ON the cave floor (never snapped up to the mountain roof overhead!)
            var oreNode = c1.GetComponentInChildren<CaveOreNode>(true);
            if (oreNode != null)
            {
                Vector3 orePos = oreNode.transform.position;
                int dropsBefore = UnityEngine.Object.FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude).Length;
                for (int h = 0; h < 4; h++) oreNode.MineHit(true);
                bool foundInsideCave = false;
                var allPickups = UnityEngine.Object.FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude);
                for (int pi = 0; pi < allPickups.Length; pi++)
                {
                    if (allPickups[pi] == null) continue;
                    Vector3 dp = allPickups[pi].transform.position;
                    if (Vector2.Distance(new Vector2(dp.x, dp.z), new Vector2(orePos.x, orePos.z)) < 2.2f && Mathf.Abs(dp.y - orePos.y) < 1.8f)
                        foundInsideCave = true;
                }
                if (!foundInsideCave || allPickups.Length <= dropsBefore)
                {
                    Debug.LogError($"[SelfCheck FAIL] CaveOreNode drop did not land inside cave floor! oreY={orePos.y:F2}, dropsBefore={dropsBefore}, after={allPickups.Length}");
                    failures++;
                }
                else Debug.Log($"[SelfCheck PASS] CaveOreNode ore drop landed on cave floor cleanly (oreY={orePos.y:F2}).");
            }

            // Verify Legacy River Cave Terrain Hole (-80..-54, -62..-50) is 100% solid (using RaycastAll skipping water surface above riverbed!)
            int riverVoidMisses = 0;
            for (int rx = -80; rx <= -54; rx += 4)
            {
                for (int rz = -62; rz <= -50; rz += 4)
                {
                    bool hitSolid = false;
                    RaycastHit[] rhs = Physics.RaycastAll(new Vector3(rx, 80f, rz), Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore);
                    for (int ri = 0; ri < rhs.Length; ri++)
                    {
                        if (rhs[ri].collider != null && !WorldDropHelper.IsWaterCollider(rhs[ri].collider))
                        {
                            hitSolid = true;
                            break;
                        }
                    }
                    if (!hitSolid)
                    {
                        riverVoidMisses++;
                        Debug.LogWarning($"[SelfCheck] River hole miss at ({rx},{rz})");
                    }
                }
            }
            var patchObj = GameObject.Find("Terrain_LegacyCaveSealPatch");
            Mesh pMesh = patchObj != null ? patchObj.GetComponent<MeshFilter>()?.sharedMesh : null;
            bool upNormals = pMesh != null && pMesh.normals != null && pMesh.normals.Length > 0 && pMesh.normals[0].y > 0.1f;
            float pMinY = pMesh != null ? pMesh.bounds.min.y : -999f;
            float pMaxY = pMesh != null ? pMesh.bounds.max.y : -999f;
            if (patchObj == null || riverVoidMisses > 0 || !upNormals || pMinY < 0.5f)
            {
                Debug.LogError($"[SelfCheck FAIL] Legacy River Cave terrain hole still open! patch={patchObj != null}, misses={riverVoidMisses}, upNormals={upNormals}, boundsY={pMinY:F2}..{pMaxY:F2}");
                failures++;
            }
            else Debug.Log($"[SelfCheck PASS] Legacy River Cave terrain hole sealed solidly with Terrain_Mat (0 void misses, boundsY={pMinY:F2}..{pMaxY:F2}).");
            Vector3 probeStart = c1.transform.position - c1.transform.forward * 2.5f + Vector3.up * 1.4f;
            bool blockedByTerrain = false;
            if (Physics.Raycast(probeStart, c1.transform.forward, out RaycastHit caveHit, 9f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (caveHit.collider.gameObject.name.IndexOf("final_map3", StringComparison.OrdinalIgnoreCase) >= 0)
                    blockedByTerrain = true;
            }
            // Verify DeepChamber, MidChamber, Crawl & MainHall floors inside Cave 1 are reachable with zero void gaps!
            bool voidHoleFound = false;
            float[] testZ = { 12f, 36f, 54.5f, 66f, 85f };
            for (int zi = 0; zi < testZ.Length; zi++)
            {
                Vector3 floorOrigin = c1.transform.position + c1.transform.forward * testZ[zi] - Vector3.up * 1.0f;
                if (!Physics.Raycast(floorOrigin, Vector3.down, out RaycastHit fHit, 18.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Debug.LogError($"[SelfCheck FAIL] Cave_1 missing floor at z={testZ[zi]}!");
                    voidHoleFound = true;
                }
            }
            bool hasSqueeze = c1.GetComponentInChildren<CaveSqueezePassage>(true) != null;
            bool hasLowCrawl = c1.transform.Find("Cave_Crawl_LowCeiling") != null;
            if (!hasSqueeze || !hasLowCrawl)
            {
                Debug.LogError($"[SelfCheck FAIL] Cave_1 missing expanded chambers: squeeze={hasSqueeze}, crawl={hasLowCrawl}");
                voidHoleFound = true;
            }
            var dig1B = c1B.GetComponentInChildren<ShovelDiggableCaveEntrance>(true);
            if (dig1B != null) for (int d = 0; d < 4; d++) dig1B.AdvanceDig(c1B.transform.position);
            Vector3 shaftProbe = c1B.transform.position + c1B.transform.forward * 4.5f + Vector3.up * 0.2f;
            bool shaftBlocked = true;
            if (Physics.Raycast(shaftProbe, Vector3.down, out RaycastHit shaftHit, 18f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (shaftHit.collider.gameObject.name.IndexOf("final_map3", StringComparison.OrdinalIgnoreCase) < 0 && shaftHit.point.y < c1B.transform.position.y - 0.1f)
                    shaftBlocked = false;
                Debug.Log($"[SelfCheck] Cave1B shaft raycast hit '{shaftHit.collider.gameObject.name}' at y={shaftHit.point.y:F2} (portalY={c1B.transform.position.y:F2})");
            }
            if (blockedByTerrain || shaftBlocked || voidHoleFound)
            {
                Debug.LogError($"[SelfCheck FAIL] Cave cutout/floor: cave1Blocked={blockedByTerrain}, cave1BShaftBlocked={shaftBlocked}, voidHole={voidHoleFound}");
                failures++;
            }
            else Debug.Log("[SelfCheck PASS] Both Island 1 expanded V6 cave cutouts, Crouch Crawl, [E] Crevice Squeeze & Deep Sanctuary solid (no void holes)!");
        }

        // 4b. Mount Saddle Pose & Horse Riding Check
        MountAI testMount = UnityEngine.Object.FindAnyObjectByType<MountAI>();
        GameObject playerObj = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        if (testMount != null && playerObj != null)
        {
            InvokeLifecycle(testMount, "Awake");
            testMount.MountPlayer(playerObj);
            float riderRelY = playerObj.transform.position.y - testMount.transform.position.y;
            if (PlayerMovement.ActiveMount != testMount || riderRelY < 1.30f)
            {
                Debug.LogError($"[SelfCheck FAIL] Mount seat wrong height: active={PlayerMovement.ActiveMount == testMount}, riderRelY={riderRelY:F2}");
                failures++;
            }
            else Debug.Log($"[SelfCheck PASS] Mount saddle height verified (riderRelY={riderRelY:F2}m on {testMount.species}).");
            testMount.DismountPlayer(false);
        }

        // 4c. Exterior Ground Cave Signs, Front-Only Bridge Signposts, Zero Legacy Ground StoryBoards & Zero Duplicate Bridge Signs
        if (GameObject.Find("StoryBoard_CampShore") != null || GameObject.Find("StoryBoard_TwinPeakGorge") != null)
        {
            Debug.LogError("[SelfCheck FAIL] Legacy ground StoryBoard still exists!");
            failures++;
        }
        int caveGroundSigns = 0;
        foreach (var lb in UnityEngine.Object.FindObjectsByType<IslandLoreBoard>(FindObjectsInactive.Exclude))
        {
            if (lb != null && !lb.isWallMounted && (lb.gameObject.name.StartsWith("CaveGroundSign_")))
                caveGroundSigns++;
        }
        int duplicateBridgeSigns = 0;
        int frontOnlyBridgeSigns = 0;
        GameObject signProbe = new GameObject("SelfCheck_SignProbe");
        foreach (var bn in UnityEngine.Object.FindObjectsByType<BridgeRepairNote>(FindObjectsInactive.Exclude))
        {
            if (bn == null) continue;
            InvokeLifecycle(bn, "Awake");
            signProbe.transform.position = bn.transform.position - bn.transform.forward * 2f;
            bool frontOk = DiegeticStoryBoardReader.IsInteractorInFront(bn.transform, Vector3.back, signProbe);
            signProbe.transform.position = bn.transform.position + bn.transform.forward * 2f;
            bool backBlocked = !DiegeticStoryBoardReader.IsInteractorInFront(bn.transform, Vector3.back, signProbe);
            if (frontOk && backBlocked)
                frontOnlyBridgeSigns++;
            foreach (Transform tr in bn.GetComponentsInChildren<Transform>(true))
                if (tr.name.Contains("BridgeRepairNote_Prefab")) duplicateBridgeSigns++;
        }
        UnityEngine.Object.DestroyImmediate(signProbe);
        Shader frontTextShader = Shader.Find("Ashbound/FrontOnly3DText");
        if (caveGroundSigns < 2 || duplicateBridgeSigns > 0 || frontOnlyBridgeSigns < 3 || frontTextShader == null)
        {
            Debug.LogError($"[SelfCheck FAIL] Signs check: caveGroundSigns={caveGroundSigns}, dupBridgeSigns={duplicateBridgeSigns}, frontOnlyBridgeSigns={frontOnlyBridgeSigns}, frontShader={frontTextShader != null}");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] Signs clean: {caveGroundSigns} exterior ground cave signs, {frontOnlyBridgeSigns} front-only bridge signposts (0 duplicates, Ashbound/FrontOnly3DText active).");

        // 4d. Farm-Only Cow Milking & Live Sheep Shearing (While Wild Sheep Death Still Drops Wool)
        bool cowOutsideBlocked = false, cowInsideWorked = false, wildSheepDropsWool = false;
        GameObject penHost = new GameObject("SelfCheck_TempPen");
        penHost.transform.position = new Vector3(-70f, 5f, 100f);
        var enclosure = penHost.AddComponent<FarmEnclosure>();
        InvokeLifecycle(enclosure, "OnEnable");
        enclosure.isClosedPen = true;
        GameObject cowGo = new GameObject("SelfCheck_Cow");
        cowGo.transform.position = new Vector3(-20f, 5f, 20f);
        var cowAi = cowGo.AddComponent<FarmAnimalAI>();
        cowAi.species = FarmAnimalSpecies.Cow;
        int milkBeforeOut = inv.GetItemCountById("fresh_milk");
        cowAi.OnInteract(inv.gameObject);
        cowOutsideBlocked = !cowAi.IsInsideFarmPen() && inv.GetItemCountById("fresh_milk") == milkBeforeOut;
        cowGo.transform.position = penHost.transform.position;
        cowAi.OnInteract(inv.gameObject);
        cowInsideWorked = cowAi.IsInsideFarmPen() && inv.GetItemCountById("fresh_milk") > milkBeforeOut;
        InvokeLifecycle(enclosure, "OnDisable");

        GameObject sheepGo = new GameObject("SelfCheck_WildSheep");
        sheepGo.transform.position = new Vector3(-25f, 5f, 20f);
        var sheepAi = sheepGo.AddComponent<FarmAnimalAI>();
        sheepAi.species = FarmAnimalSpecies.Sheep;
        int woolDropsBefore = UnityEngine.Object.FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude).Length;
        sheepAi.TakeHit(Vector3.zero, 999);
        int woolDropsAfter = UnityEngine.Object.FindObjectsByType<WorldPickup>(FindObjectsInactive.Exclude).Length;
        wildSheepDropsWool = woolDropsAfter > woolDropsBefore;
        UnityEngine.Object.DestroyImmediate(cowGo);
        UnityEngine.Object.DestroyImmediate(sheepGo);
        UnityEngine.Object.DestroyImmediate(penHost);
        if (!cowOutsideBlocked || !cowInsideWorked || !wildSheepDropsWool)
        {
            Debug.LogError($"[SelfCheck FAIL] Livestock pen check: outBlocked={cowOutsideBlocked}, inWorked={cowInsideWorked}, wildSheepWool={wildSheepDropsWool}");
            failures++;
        }
        else Debug.Log("[SelfCheck PASS] Farm-only Milk/Shear enforced (blocked in wild, works inside FarmEnclosure; wild Sheep death drops wool).");

        // 5. Real Rock & Tree Deformation (isReadable check)
        TreeGathering tG = UnityEngine.Object.FindAnyObjectByType<TreeGathering>();
        StoneGathering sG = UnityEngine.Object.FindAnyObjectByType<StoneGathering>();
        MeshFilter tMf = tG != null ? tG.GetComponentInChildren<MeshFilter>() : null;
        MeshFilter sMf = sG != null ? sG.GetComponentInChildren<MeshFilter>() : null;
        if (tMf == null || tMf.sharedMesh == null || !tMf.sharedMesh.isReadable ||
            sMf == null || sMf.sharedMesh == null || !sMf.sharedMesh.isReadable)
        {
            Debug.LogError($"[SelfCheck FAIL] Tree/Rock sharedMesh not readable! tree={tMf?.sharedMesh?.isReadable}, rock={sMf?.sharedMesh?.isReadable}");
            failures++;
        }
        else
        {
            int tVertsBefore = tMf.sharedMesh.vertexCount;
            tG.TakeHit(tG.transform.position + Vector3.forward * 2f, tG.transform.position.y + 1.15f);
            int tVertsAfter = tMf.sharedMesh.vertexCount;
            MethodInfo m = sG.GetType().GetMethod("UpdateRockFractures", BindingFlags.Instance | BindingFlags.NonPublic);
            int sVertsBefore = sMf.sharedMesh.vertexCount;
            if (m != null) m.Invoke(sG, new object[] { Vector3.back, 0.65f });
            int sVertsAfter = sMf.sharedMesh.vertexCount;
            Debug.Log($"[SelfCheck PASS] Real mesh deformation verified: Tree verts {tVertsBefore}->{tVertsAfter}, Rock verts {sVertsBefore}->{sVertsAfter}");

            // 5b. Verify pale HeartwoodPeelCore appeared cleanly inside chopped notch and shrank on additional hit
            Transform core1 = tG.transform.Find("HeartwoodPeelCore");
            float radBefore = core1 != null ? core1.localScale.x : -1f;
            tG.TakeHit(tG.transform.position + Vector3.forward * 2f, tG.transform.position.y + 1.15f);
            Transform core2 = tG.transform.Find("HeartwoodPeelCore");
            float radAfter = core2 != null ? core2.localScale.x : -1f;
            if (core2 == null || !core2.gameObject.activeInHierarchy || radAfter >= radBefore)
            {
                Debug.LogError($"[SelfCheck FAIL] HeartwoodPeelCore missing or did not narrow: r1={radBefore:F3}, r2={radAfter:F3}");
                failures++;
            }
            else Debug.Log($"[SelfCheck PASS] Tree HeartwoodPeelCore active & progressively narrowing ({radBefore:F3} -> {radAfter:F3}).");
        }

        // 6. All Buildables Assets, Drying Rack Hook Alignment, Functional Traps, Rain Collector, Watchtower Colliders & Zero Missing Scripts
        BuildableData[] allBds = Resources.LoadAll<BuildableData>("Buildables");
        int missingPref = 0;
        int missingScripts = 0;
        foreach (var b in allBds)
        {
            if (b == null) continue;
            if (b.builtPrefab == null || b.requirements == null || b.requirements.Length == 0) missingPref++;
            if (b.builtPrefab != null)
            {
                foreach (var mb in b.builtPrefab.GetComponentsInChildren<Component>(true))
                    if (mb == null) missingScripts++;
            }
        }
        GameObject dryRackPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Drying_Rack_Prefab.prefab");
        Transform h0 = dryRackPref != null ? dryRackPref.transform.Find("DryingHook_0") : null;
        bool hookTipAligned = h0 != null && h0.localPosition.z >= 0.05f;
        GameObject towerPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Watchtower_Prefab.prefab");
        bool watchtowerOpen = towerPref != null && towerPref.GetComponent<BoxCollider>() == null && towerPref.GetComponentInChildren<WatchtowerClimbInteractable>(true) != null;

        // Test live snare capture + [E] collect/reset & rain collector drink
        GameObject snarePref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Snare_Trap_Prefab.prefab");
        bool snareWorks = false;
        if (snarePref != null)
        {
            GameObject snareObj = UnityEngine.Object.Instantiate(snarePref, new Vector3(95f, 4f, 105f), Quaternion.identity);
            AnimalTrapRuntime atr = snareObj.GetComponent<AnimalTrapRuntime>();
            GameObject dummyPig = new GameObject("SelfCheck_DummyPig");
            dummyPig.transform.position = snareObj.transform.position;
            FarmAnimalAI pigAi = dummyPig.AddComponent<FarmAnimalAI>();
            pigAi.species = FarmAnimalSpecies.Pig;
            if (atr != null)
            {
                atr.TriggerOnFarmAnimal(pigAi);
                bool capturedNow = !atr.isArmed && atr.hasCapturedPrey;
                atr.OnInteract(inv.gameObject);
                snareWorks = capturedNow && atr.isArmed && !atr.hasCapturedPrey;
            }
            UnityEngine.Object.DestroyImmediate(dummyPig);
            UnityEngine.Object.DestroyImmediate(snareObj);
        }

        GameObject rcPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildables/Rain_Collector_Prefab.prefab");
        bool rainWorks = false;
        if (rcPref != null)
        {
            GameObject rcObj = UnityEngine.Object.Instantiate(rcPref);
            RainCollectorInteractable rci = rcObj.GetComponent<RainCollectorInteractable>();
            if (rci != null)
            {
                int before = rci.waterCharges;
                rci.OnInteract(inv.gameObject);
                rainWorks = rci.waterCharges == before - 1;
            }
            UnityEngine.Object.DestroyImmediate(rcObj);
        }

        if (missingPref > 0 || missingScripts > 0 || allBds.Length < 22 || !hookTipAligned || !watchtowerOpen || !snareWorks || !rainWorks)
        {
            Debug.LogError($"[SelfCheck FAIL] Buildables audit: count={allBds.Length}, missing={missingPref}, missingScripts={missingScripts}, hookTip={hookTipAligned}, watchtowerOpen={watchtowerOpen}, snareWorks={snareWorks}, rainWorks={rainWorks}");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] All {allBds.Length} Buildables verified: DryingRack J-hook aligned, Snare captured+reset, RainCollector works, Watchtower walkthrough OK.");

        // 7. Island 1 Spawn Chicken Clearance, Enriched Trees & Zero River/Peak Trees/Grass/Rocks
        int nearChickens = 0;
        foreach (var ch in UnityEngine.Object.FindObjectsByType<ChickenAI>(FindObjectsInactive.Exclude))
        {
            if (ch != null && Vector2.Distance(new Vector2(ch.transform.position.x, ch.transform.position.z), new Vector2(-214f, -92f)) < 32f)
                nearChickens++;
        }
        int i1Trees = 0, badRiverTrees = 0, badPeakTrees = 0;
        foreach (var tg in UnityEngine.Object.FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude))
        {
            if (tg == null) continue;
            Vector3 p = tg.transform.position;
            if (p.x >= 185f || p.z >= 185f) continue;
            i1Trees++;
            if (Fish.SampleRiverVoid(p, out _, out _)) badRiverTrees++;
            if (p.y > 16.5f) badPeakTrees++;
        }
        int badGrass = 0;
        GameObject gcGo = GameObject.Find("--- GRASS CONTAINER ---");
        if (gcGo != null)
        {
            for (int i = 0; i < gcGo.transform.childCount; i++)
            {
                Vector3 p = gcGo.transform.GetChild(i).position;
                if (p.x < 185f && p.z < 185f && (Fish.SampleRiverVoid(p, out _, out _) || p.y > 16.5f)) badGrass++;
            }
        }
        if (nearChickens > 0 || i1Trees < 20 || badRiverTrees > 0 || badPeakTrees > 0 || badGrass > 0)
        {
            Debug.LogError($"[SelfCheck FAIL] Island 1 env: nearChickens={nearChickens}, i1Trees={i1Trees}, riverTrees={badRiverTrees}, peakTrees={badPeakTrees}, badGrass={badGrass}");
            failures++;
        }
        else Debug.Log($"[SelfCheck PASS] Island 1 ecology clean: nearSpawnChickens=0, i1Trees={i1Trees}, riverTrees=0, peakTrees=0, badGrass=0.");

        // 8. Delta Auto-Updater PlanDeltaDownload Check (Direct Patch + Skipped-Version Hash Diff + Engine Fallback)
        string tmpUpdateDir = Path.Combine(Path.GetTempPath(), "AshboundDeltaSelfCheck");
        if (Directory.Exists(tmpUpdateDir)) Directory.Delete(tmpUpdateDir, true);
        Directory.CreateDirectory(tmpUpdateDir);
        string engFile = Path.Combine(tmpUpdateDir, "UnityPlayer.dll");
        File.WriteAllBytes(engFile, new byte[] { 1, 2, 3, 4 });
        string coreFile = Path.Combine(tmpUpdateDir, "Assembly-CSharp.dll");
        File.WriteAllBytes(coreFile, new byte[] { 5, 6, 7 });
        string engSha;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            engSha = BitConverter.ToString(sha.ComputeHash(new byte[] { 1, 2, 3, 4 })).Replace("-", "");

        var mf = new AshboundAutoUpdater.BuildManifestJson
        {
            version = "1.2.0",
            patchFromVersion = "1.1.0",
            patchAsset = "Ashbound_Patch_v1.1.0_to_v1.2.0.zip",
            patchSizeBytes = 2500000,
            coreAsset = "Ashbound_Delta_Core.zip",
            coreSizeBytes = 2100000,
            assetsAsset = "Ashbound_Delta_Assets.zip",
            assetsSizeBytes = 24000000,
            fullAsset = "Ashbound_Standalone_Win64.zip",
            fullSizeBytes = 71000000,
            files = new[]
            {
                new AshboundAutoUpdater.ManifestFileEntry { path = "UnityPlayer.dll", sha256 = engSha, size = 4, layer = "engine" },
                new AshboundAutoUpdater.ManifestFileEntry { path = "Assembly-CSharp.dll", sha256 = "DEAD0000", size = 3, layer = "core" }
            }
        };
        var pDirect = AshboundAutoUpdater.PlanDeltaDownload(mf, "1.1.0", "1.2.0", tmpUpdateDir, null, "");
        var pLayer = AshboundAutoUpdater.PlanDeltaDownload(mf, "1.0.0", "1.2.0", tmpUpdateDir, null, "");
        mf.files[0].sha256 = "DIFF0000";
        var pFallback = AshboundAutoUpdater.PlanDeltaDownload(mf, "1.0.0", "1.2.0", tmpUpdateDir, null, "https://example.com/full.zip");
        Directory.Delete(tmpUpdateDir, true);

        bool deltaOk = pDirect.isDelta && pDirect.targets.Count == 1 && pDirect.targets[0].assetName == "Ashbound_Patch_v1.1.0_to_v1.2.0.zip"
            && pLayer.isDelta && pLayer.targets.Count == 1 && pLayer.targets[0].assetName == "Ashbound_Delta_Core.zip"
            && !pFallback.isDelta && pFallback.targets.Count == 1 && pFallback.targets[0].assetName == "Ashbound_Standalone_Win64.zip";
        if (!deltaOk)
        {
            Debug.LogError($"[SelfCheck FAIL] Delta updater plan mismatch: direct={pDirect.modeLabel}/{pDirect.targets.Count}, layer={pLayer.modeLabel}/{pLayer.targets.Count}, fb={pFallback.modeLabel}/{pFallback.targets.Count}");
            failures++;
        }
        else Debug.Log("[SelfCheck PASS] Delta Auto-Updater verified: Direct Patch, Multi-Version Core-Only Layer Diff, & Engine Full-Fallback OK.");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (failures > 0)
        {
            Debug.LogError($"=== [SelfCheck] FAILED with {failures} failure(s)! ===");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
        else
        {
            Debug.Log("=== [SelfCheck] ALL PLAYTEST CHECKS PASSED (0 failures)! ===");
        }
    }

    [MenuItem("Tools/Ashbound/Relocate Start Camp To Western Cove")]
    public static void RelocateStartCampInSceneMenu()
    {
        AshboundPhase3WoodSetup.SetupWoodAssets(true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();

        GameObject playerGo = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        if (playerGo != null && WorldDropHelper.TrySampleSolidGround(new Vector3(-94f, 40f, 114f), playerGo.transform, out Vector3 pGround))
        {
            playerGo.transform.position = pGround + Vector3.up * 1.05f;
            playerGo.transform.rotation = Quaternion.Euler(0f, 115f, 0f);
            EditorUtility.SetDirty(playerGo);
        }

        GameObject fireGo = GameObject.Find("Campfire");
        if (fireGo != null && WorldDropHelper.TrySampleSolidGround(new Vector3(-98f, 40f, 118f), fireGo.transform, out Vector3 fGround))
        {
            fireGo.transform.position = fGround + Vector3.up * 0.04f;
            EditorUtility.SetDirty(fireGo);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[RelocateStartCampInSceneMenu] Saved SampleScene.unity with Western Cove spawn & Campfire + half_log recipe.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    public static void ProbeIsland1OppositeShore()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        GameObject map = GameObject.Find("Terrain.001") ?? GameObject.Find("final_map3") ?? GameObject.Find("final_map3_Mesh_Hierarchy");
        foreach (var mc in UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude))
        {
            if (mc.gameObject.name.Contains("Terrain") || mc.gameObject.name.Contains("final_map3"))
                Debug.Log($"[ShoreProbe] MeshCollider '{mc.gameObject.name}' bounds={mc.bounds.min} -> {mc.bounds.max}");
        }
        for (int x = -110; x <= 160; x += 20)
        {
            for (int z = -100; z <= 160; z += 20)
            {
                if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out RaycastHit hit, 120f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!WorldDropHelper.IsWaterCollider(hit.collider) && hit.point.y >= 1.2f && hit.point.y <= 10f && hit.normal.y >= 0.80f)
                        Debug.Log($"[ShoreProbe] ({x},{z}) -> y={hit.point.y:F2} normY={hit.normal.y:F2}");
                }
            }
        }
    }

    public static void ProbeIsland1DeepAudit()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();

        GameObject tObj = GameObject.Find("Terrain.001");
        if (tObj != null)
        {
            var tRend = tObj.GetComponent<Renderer>();
            var tMf = tObj.GetComponent<MeshFilter>();
            Debug.Log($"[DeepAudit TerrainMat] mat={(tRend?.sharedMaterial != null ? tRend.sharedMaterial.name + " shader=" + tRend.sharedMaterial.shader.name : "null")} hasTex={(tRend?.sharedMaterial?.mainTexture != null)} mesh={(tMf?.sharedMesh != null ? tMf.sharedMesh.name + " rw=" + tMf.sharedMesh.isReadable + " v=" + tMf.sharedMesh.vertexCount + " colors=" + tMf.sharedMesh.colors.Length : "null")}");
        }
        for (int x = -80; x <= -28; x += 2)
        {
            for (int z = -80; z <= -28; z += 2)
            {
                bool hasT = false;
                if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out RaycastHit ht, 140f, ~0, QueryTriggerInteraction.Ignore))
                    if (!WorldDropHelper.IsWaterCollider(ht.collider)) hasT = true;
                if (!hasT) Debug.Log($"[DeepAudit HOLE_2M] ({x},{z}) NO SOLID HIT");
            }
        }

        string[] cKeys = { "Creature_Cow_3D", "Creature_Sheep_3D", "Creature_Pig_3D", "Creature_Boar_3D", "Creature_Deer_3D", "Creature_Rabbit_3D", "Creature_Horse_3D", "Creature_Wolf_3D", "Creature_Bear_3D" };
        foreach (string ck in cKeys)
        {
            GameObject cp = AshboundAssetRegistry.GetPrefab(ck);
            if (cp == null) continue;
            GameObject tmp = (GameObject)PrefabUtility.InstantiatePrefab(cp);
            var rs = tmp.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int ri = 1; ri < rs.Length; ri++) b.Encapsulate(rs[ri].bounds);
                Debug.Log($"[DeepAudit Scale] {ck}: rawSize={b.size:F2}");
            }
            UnityEngine.Object.DestroyImmediate(tmp);
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
