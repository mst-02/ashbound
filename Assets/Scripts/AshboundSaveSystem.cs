using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Single-file JSON persistence system for Ashbound survival expeditions.
/// Persists player vitals & transform, day/time, game mode, full inventory/hotbar/armor,
/// placed structures, campfires, bridge bays, buried caves, and sailor intro note state.
/// </summary>
public class AshboundSaveSystem : MonoBehaviour
{
    public static bool PendingLoadSave { get; set; }
    private static AshboundSaveSystem instance;
    private static readonly HashSet<string> collectedPersistentIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public static void ResetSessionPersistentTracking()
    {
        collectedPersistentIds.Clear();
    }

    public static void MarkPersistentPickupCollected(string id)
    {
        if (!string.IsNullOrEmpty(id)) collectedPersistentIds.Add(id);
    }

    public static bool IsPersistentPickupCollected(string id)
    {
        return !string.IsNullOrEmpty(id) && collectedPersistentIds.Contains(id);
    }

    private static string SaveFilePath =>
        Path.Combine(Application.persistentDataPath, "ashbound_save.json");

    [Serializable]
    public class SavedSlotData
    {
        public string itemId;
        public int quantity;
        public float durability = -1f;
    }

    [Serializable]
    public class SavedStructureData
    {
        public string buildableKey;
        public Vector3 position;
        public Quaternion rotation;
        public bool isCompleted;
        public List<string> deliveredKeys = new List<string>();
        public List<int> deliveredValues = new List<int>();
    }

    [Serializable]
    public class SavedCampfireData
    {
        public Vector3 position;
        public float fuel;
        public float maxFuel = 100f;
        public int level = 1;
        public bool isBurning;
    }

    [Serializable]
    public class SavedBridgeData
    {
        public string bridgeLabel;
        public int completedBays;
        public int deliveredHalfLogs;
        public int deliveredRope;
    }

    [Serializable]
    public class SavedDigCaveData
    {
        public Vector3 position;
        public int currentDigs;
        public bool isCleared;
    }

    [Serializable]
    public class SavedFarmPlotData
    {
        public Vector3 position;
        public int stateInt;
        public string seedId;
        public float growthProgress;
        public float moistureSeconds;
    }

    [Serializable]
    public class SavedEscapeShipData
    {
        public bool hasShipSave;
        public bool hasCore1;
        public bool hasCore2;
        public bool hasCore3;
        public bool hasCore4;
        public int deliveredTimber;
        public int deliveredRope;
        public int deliveredNails;
        public bool isCompleted;
    }

    [Serializable]
    public class SavedContainerData
    {
        public Vector3 position;
        public List<SavedSlotData> items = new List<SavedSlotData>();
    }

    [Serializable]
    public class SavedRainCollectorData
    {
        public Vector3 position;
        public int charges;
        public float fillTimer;
    }

    [Serializable]
    public class SavedMountData
    {
        public int species;
        public Vector3 position;
        public float yaw;
        public List<SavedSlotData> cargo = new List<SavedSlotData>();
    }

    [Serializable]
    public class AshboundSaveData
    {
        public int saveVersion = 1;
        public string savedAtIso;
        public int gameModeIndex;

        public Vector3 playerPos;
        public float playerYaw;
        public float health;
        public float hunger;
        public float thirst;
        public float stamina;
        public float warmth;
        public bool hasPackedCampfire;
        public float packedCampfireFuel;
        public int packedCampfireLevel;
        public bool hasArmorTint;
        public Color armorTint = Color.white;

        public int currentDay;
        public float currentTimeInCycle;
        public bool sailorLighterClaimed;
        public bool wreckChestOpened;

        public List<string> collectedPersistentPickups = new List<string>();
        public List<string> discoveredItems = new List<string>();
        public List<SavedDigCaveData> pickaxeCaves = new List<SavedDigCaveData>();

        public int activeHotbarIndex;
        public List<SavedSlotData> hotbarSlots = new List<SavedSlotData>();
        public List<SavedSlotData> backpackSlots = new List<SavedSlotData>();
        public string equippedMainHandId;
        public string equippedOffHandId;
        public string equippedHeadId;
        public string equippedChestId;

        public List<SavedStructureData> structures = new List<SavedStructureData>();
        public List<SavedCampfireData> campfires = new List<SavedCampfireData>();
        public List<SavedBridgeData> bridges = new List<SavedBridgeData>();
        public List<SavedDigCaveData> digCaves = new List<SavedDigCaveData>();
        public List<SavedFarmPlotData> farmPlots = new List<SavedFarmPlotData>();
        public List<SavedContainerData> chests = new List<SavedContainerData>();
        public List<SavedContainerData> barrels = new List<SavedContainerData>();
        public List<SavedRainCollectorData> rainCollectors = new List<SavedRainCollectorData>();
        public List<SavedMountData> mounts = new List<SavedMountData>();
        public SavedEscapeShipData escapeShip = new SavedEscapeShipData();
    }

    public static bool HasSaveFile()
    {
        try
        {
            return File.Exists(SaveFilePath);
        }
        catch
        {
            return false;
        }
    }

    public static string GetSaveSummaryText()
    {
        if (!HasSaveFile()) return string.Empty;
        try
        {
            string json = File.ReadAllText(SaveFilePath);
            AshboundSaveData data = JsonUtility.FromJson<AshboundSaveData>(json);
            if (data == null) return string.Empty;
            string modeLabel = ((AshboundGameMode)Mathf.Clamp(data.gameModeIndex, 0, 2)).ToString();
            return $"Day {Mathf.Max(1, data.currentDay)} • {modeLabel}";
        }
        catch
        {
            return string.Empty;
        }
    }

    public static void BootstrapOnSceneLoaded()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
            return;

        if (instance == null)
        {
            GameObject host = new GameObject("AshboundSaveSystem_Runtime");
            if (Application.isPlaying) DontDestroyOnLoad(host);
            instance = host.AddComponent<AshboundSaveSystem>();
        }

        if (PendingLoadSave)
        {
            PendingLoadSave = false;
            instance.StartCoroutine(instance.ApplySavedGameAfterSpawners());
        }
    }

    private IEnumerator ApplySavedGameAfterSpawners()
    {
        // Wait two frames so all scene spawners (bridges, caves, HUD, player stats) finish Start()
        yield return null;
        yield return null;
        if (LoadGameFromDisk())
        {
            UIManager.Instance?.ShowTemporaryPrompt("💾 Saved Expedition Loaded!", 2.8f);
        }
    }

    public static bool SaveGameToDisk()
    {
        try
        {
            AshboundSaveData data = new AshboundSaveData
            {
                savedAtIso = DateTime.UtcNow.ToString("o"),
                gameModeIndex = (int)AshboundGameModeManager.CurrentMode
            };

            PlayerStats ps = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer : FindAnyObjectByType<PlayerStats>();
            if (ps != null)
            {
                data.playerPos = ps.transform.position;
                data.playerYaw = ps.transform.eulerAngles.y;
                data.health = ps.currentHealth;
                data.hunger = ps.currentHunger;
                data.thirst = ps.currentThirst;
                data.stamina = ps.currentStamina;
                data.hasPackedCampfire = ps.hasPackedCampfireState;
                data.packedCampfireFuel = ps.packedCampfireFuel;
                data.packedCampfireLevel = ps.packedCampfireLevel;
                data.hasArmorTint = ps.hasArmorTint;
                data.armorTint = ps.equippedArmorTint;
            }

            if (BiomeAtmosphereAndSurvival.Instance != null)
                data.warmth = BiomeAtmosphereAndSurvival.Instance.currentWarmth;

            if (DayNightCycle.Instance != null)
            {
                data.currentDay = DayNightCycle.Instance.currentDay;
                data.currentTimeInCycle = DayNightCycle.Instance.CurrentTimeInCycle;
            }

            SailorIntroNote note = FindAnyObjectByType<SailorIntroNote>();
            if (note != null) data.sailorLighterClaimed = note.lighterClaimed;
            WreckChestInteractable wreckChest = FindAnyObjectByType<WreckChestInteractable>();
            if (wreckChest != null) data.wreckChestOpened = wreckChest.IsOpened;
            data.collectedPersistentPickups.AddRange(collectedPersistentIds);
            data.discoveredItems.AddRange(AshboundDiscoveryManager.GetDiscoveredSnapshot());

            Inventory inv = Inventory.Instance;
            if (inv != null)
            {
                data.activeHotbarIndex = inv.activeHotbarIndex;
                for (int i = 0; i < 6; i++)
                {
                    var s = (inv.hotbarSlots != null && i < inv.hotbarSlots.Length) ? inv.hotbarSlots[i] : null;
                    data.hotbarSlots.Add(ToSavedSlot(s));
                }

                var bagSlots = inv.Slots;
                if (bagSlots != null)
                {
                    for (int i = 0; i < bagSlots.Count; i++)
                    {
                        data.backpackSlots.Add(ToSavedSlot(bagSlots[i]));
                    }
                }

                data.equippedMainHandId = inv.equippedMainHand != null ? inv.equippedMainHand.itemId : "";
                data.equippedOffHandId = inv.equippedOffHand != null ? inv.equippedOffHand.itemId : "";
                data.equippedHeadId = inv.equippedHead != null ? inv.equippedHead.itemId : "";
                data.equippedChestId = inv.equippedChest != null ? inv.equippedChest.itemId : "";
            }

            foreach (var bs in BuildableStructure.AllStructures)
            {
                if (bs == null || bs.buildData == null) continue;
                string key = !string.IsNullOrEmpty(bs.buildData.buildableId) ? bs.buildData.buildableId : bs.buildData.buildableName;
                var sd = new SavedStructureData
                {
                    buildableKey = key,
                    position = bs.transform.position,
                    rotation = bs.transform.rotation,
                    isCompleted = bs.isCompleted
                };
                foreach (var kv in bs.GetDeliveredSnapshot())
                {
                    sd.deliveredKeys.Add(kv.Key);
                    sd.deliveredValues.Add(kv.Value);
                }
                data.structures.Add(sd);
            }

            foreach (var cf in Campfire.AllCampfires)
            {
                if (cf == null) continue;
                data.campfires.Add(new SavedCampfireData
                {
                    position = cf.transform.position,
                    fuel = cf.currentFuel,
                    maxFuel = cf.maxFuel,
                    level = cf.currentLevel,
                    isBurning = cf.isBurning
                });
            }

            foreach (var br in BuildableBridgeSite.AllBridges)
            {
                if (br == null) continue;
                data.bridges.Add(new SavedBridgeData
                {
                    bridgeLabel = br.bridgeLabel,
                    completedBays = br.completedBays,
                    deliveredHalfLogs = br.deliveredHalfLogs,
                    deliveredRope = br.deliveredRope
                });
            }

            foreach (var dc in FindObjectsByType<ShovelDiggableCaveEntrance>(FindObjectsSortMode.None))
            {
                if (dc == null) continue;
                data.digCaves.Add(new SavedDigCaveData
                {
                    position = dc.transform.position,
                    currentDigs = dc.currentDigs,
                    isCleared = dc.isCleared
                });
            }

            foreach (var pc in FindObjectsByType<PickaxeCaveSeal>(FindObjectsSortMode.None))
            {
                if (pc == null) continue;
                data.pickaxeCaves.Add(new SavedDigCaveData
                {
                    position = pc.transform.position,
                    currentDigs = pc.currentHits,
                    isCleared = pc.isCleared
                });
            }

            foreach (var fp in FarmPlotInteractable.AllPlots)
            {
                if (fp == null) continue;
                data.farmPlots.Add(new SavedFarmPlotData
                {
                    position = fp.transform.position,
                    stateInt = (int)fp.plotState,
                    seedId = fp.plantedSeedId,
                    growthProgress = fp.growthProgress,
                    moistureSeconds = fp.moistureSeconds
                });
            }

            foreach (var chest in FindObjectsByType<StorageChestInteractable>(FindObjectsSortMode.None))
            {
                if (chest == null) continue;
                var sc = new SavedContainerData { position = chest.transform.position };
                foreach (var s in chest.storedItems)
                {
                    if (s != null && s.item != null && s.quantity > 0) sc.items.Add(ToSavedSlot(s));
                }
                data.chests.Add(sc);
            }

            foreach (var barrel in FindObjectsByType<BarrelStorage>(FindObjectsSortMode.None))
            {
                if (barrel == null) continue;
                var sb = new SavedContainerData { position = barrel.transform.position };
                if (barrel.storedItem != null && barrel.storedCount > 0)
                    sb.items.Add(new SavedSlotData { itemId = barrel.storedItem.itemId, quantity = barrel.storedCount });
                data.barrels.Add(sb);
            }

            foreach (var rc in RainCollectorInteractable.AllCollectors)
            {
                if (rc == null) continue;
                data.rainCollectors.Add(new SavedRainCollectorData
                {
                    position = rc.transform.position,
                    charges = rc.waterCharges,
                    fillTimer = rc.CurrentFillTimer
                });
            }

            foreach (var m in MountAI.AllMounts)
            {
                if (m == null) continue;
                var sm = new SavedMountData
                {
                    species = (int)m.species,
                    position = m.transform.position,
                    yaw = m.transform.eulerAngles.y
                };
                if (m.cargoItems != null)
                {
                    foreach (var s in m.cargoItems)
                    {
                        if (s != null && s.item != null && s.quantity > 0) sm.cargo.Add(ToSavedSlot(s));
                    }
                }
                data.mounts.Add(sm);
            }

            if (BuildableEscapeShip.Instance != null)
            {
                var ship = BuildableEscapeShip.Instance;
                data.escapeShip = new SavedEscapeShipData
                {
                    hasShipSave = true,
                    hasCore1 = ship.hasCore1,
                    hasCore2 = ship.hasCore2,
                    hasCore3 = ship.hasCore3,
                    hasCore4 = ship.hasCore4,
                    deliveredTimber = ship.deliveredTimber,
                    deliveredRope = ship.deliveredRope,
                    deliveredNails = ship.deliveredNails,
                    isCompleted = ship.isCompleted
                };
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
            Debug.Log($"[AshboundSaveSystem] Saved game to {SaveFilePath}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AshboundSaveSystem] Failed to save game: {ex.Message}");
            return false;
        }
    }

    public static bool LoadGameFromDisk()
    {
        if (!HasSaveFile()) return false;
        try
        {
            string json = File.ReadAllText(SaveFilePath);
            AshboundSaveData data = JsonUtility.FromJson<AshboundSaveData>(json);
            if (data == null) return false;

            AshboundV160ContentBootstrap.EnsureInitialized();
            AshboundGameModeManager.CurrentMode = (AshboundGameMode)Mathf.Clamp(data.gameModeIndex, 0, 2);

            PlayerStats ps = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer : FindAnyObjectByType<PlayerStats>();
            if (ps != null)
            {
                CharacterController cc = ps.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                ps.transform.position = data.playerPos;
                ps.transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                if (cc != null) cc.enabled = true;

                ps.currentHealth = Mathf.Clamp(data.health, 5f, ps.maxHealth);
                ps.currentHunger = Mathf.Clamp(data.hunger, 0f, ps.maxHunger);
                ps.currentThirst = Mathf.Clamp(data.thirst <= 0f && data.saveVersion <= 0 ? ps.maxThirst : data.thirst, 0f, ps.maxThirst);
                ps.currentStamina = Mathf.Clamp(data.stamina, 0f, ps.maxStamina);
                ps.hasPackedCampfireState = data.hasPackedCampfire;
                ps.packedCampfireFuel = data.packedCampfireFuel;
                ps.packedCampfireLevel = Mathf.Max(1, data.packedCampfireLevel);
                ps.hasArmorTint = data.hasArmorTint;
                ps.equippedArmorTint = data.armorTint;
                ps.GetComponent<PlayerCharacterCustomizer>()?.BuildOrRefreshVisuals(true);
            }

            if (BiomeAtmosphereAndSurvival.Instance != null)
                BiomeAtmosphereAndSurvival.Instance.currentWarmth = Mathf.Clamp(data.warmth, 0f, 100f);

            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.RestoreSavedTime(data.currentDay, data.currentTimeInCycle);

            SailorIntroNote note = FindAnyObjectByType<SailorIntroNote>();
            if (note != null) note.lighterClaimed = data.sailorLighterClaimed;

            WreckChestInteractable wreckChest = FindAnyObjectByType<WreckChestInteractable>();
            if (wreckChest != null) wreckChest.RestoreSavedState(data.wreckChestOpened || data.sailorLighterClaimed, data.sailorLighterClaimed);

            collectedPersistentIds.Clear();
            if (data.collectedPersistentPickups != null)
            {
                foreach (string pid in data.collectedPersistentPickups)
                {
                    if (!string.IsNullOrEmpty(pid)) collectedPersistentIds.Add(pid);
                }
            }
            if (data.sailorLighterClaimed) collectedPersistentIds.Add("Lighter_1");
            if (data.discoveredItems != null && data.discoveredItems.Count > 0)
            {
                AshboundDiscoveryManager.RestoreFromSave(data.discoveredItems);
            }

            // Remove any already-claimed pre-placed pickups/lighters/cores cleanly from the scene on Continue
            foreach (var wp in FindObjectsByType<WorldPickup>(FindObjectsSortMode.None))
            {
                if (wp != null && IsPersistentPickupCollected(wp.persistentPickupId))
                    Destroy(wp.gameObject);
            }
            foreach (var lp in FindObjectsByType<LighterWorldPickup>(FindObjectsSortMode.None))
            {
                if (lp != null && IsPersistentPickupCollected(lp.PersistentId))
                    Destroy(lp.gameObject);
            }
            foreach (var sc in FindObjectsByType<ShipCorePickup>(FindObjectsSortMode.None))
            {
                if (sc != null && IsPersistentPickupCollected(sc.PersistentId))
                    Destroy(sc.gameObject);
            }

            Inventory inv = Inventory.Instance;
            if (inv != null)
            {
                var bag = new InventorySlot[Inventory.INVENTORY_CAPACITY];
                for (int i = 0; i < bag.Length; i++)
                {
                    if (data.backpackSlots != null && i < data.backpackSlots.Count)
                        bag[i] = FromSavedSlot(data.backpackSlots[i]);
                    else
                        bag[i] = new InventorySlot(null, 0);
                }

                var hotbar = new InventorySlot[6];
                for (int i = 0; i < 6; i++)
                {
                    if (data.hotbarSlots != null && i < data.hotbarSlots.Count)
                        hotbar[i] = FromSavedSlot(data.hotbarSlots[i]);
                    else
                        hotbar[i] = new InventorySlot(null, 0);
                }

                inv.ClearAndRestoreFromSave(
                    bag, hotbar, data.activeHotbarIndex,
                    AshboundAssetRegistry.GetItem(data.equippedMainHandId),
                    AshboundAssetRegistry.GetItem(data.equippedOffHandId),
                    AshboundAssetRegistry.GetItem(data.equippedHeadId),
                    AshboundAssetRegistry.GetItem(data.equippedChestId));
                if (ps != null)
                {
                    ps.RecalculateMaxHealthFromEquipment(adjustCurrentHealth: false);
                    ps.currentHealth = Mathf.Clamp(data.health, 5f, ps.maxHealth);
                }
            }

            // Restore Bridges
            if (data.bridges != null)
            {
                foreach (var savedBr in data.bridges)
                {
                    foreach (var sceneBr in BuildableBridgeSite.AllBridges)
                    {
                        if (sceneBr != null && string.Equals(sceneBr.bridgeLabel, savedBr.bridgeLabel, StringComparison.OrdinalIgnoreCase))
                        {
                            sceneBr.RestoreSavedProgress(savedBr.completedBays, savedBr.deliveredHalfLogs, savedBr.deliveredRope);
                            break;
                        }
                    }
                }
            }

            // Restore Diggable Caves
            if (data.digCaves != null)
            {
                var sceneCaves = FindObjectsByType<ShovelDiggableCaveEntrance>(FindObjectsSortMode.None);
                foreach (var savedCave in data.digCaves)
                {
                    foreach (var dc in sceneCaves)
                    {
                        if (dc != null && Vector3.Distance(dc.transform.position, savedCave.position) < 4f)
                        {
                            dc.RestoreSavedDigs(savedCave.currentDigs, savedCave.isCleared);
                            break;
                        }
                    }
                }
            }

            // Restore Pickaxe-Sealed Caves
            if (data.pickaxeCaves != null)
            {
                var pCaves = FindObjectsByType<PickaxeCaveSeal>(FindObjectsSortMode.None);
                foreach (var savedCave in data.pickaxeCaves)
                {
                    foreach (var pc in pCaves)
                    {
                        if (pc != null && Vector3.Distance(pc.transform.position, savedCave.position) < 4f)
                        {
                            pc.RestoreSavedHits(savedCave.currentDigs, savedCave.isCleared);
                            break;
                        }
                    }
                }
            }

            // Restore Campfires (nearest match for pre-placed campfires)
            if (data.campfires != null)
            {
                foreach (var savedCf in data.campfires)
                {
                    Campfire nearest = null;
                    float bestDist = 4.5f;
                    foreach (var cf in Campfire.AllCampfires)
                    {
                        if (cf == null) continue;
                        float d = Vector3.Distance(cf.transform.position, savedCf.position);
                        if (d < bestDist) { bestDist = d; nearest = cf; }
                    }
                    if (nearest != null)
                    {
                        float mf = savedCf.maxFuel > 0f ? savedCf.maxFuel : nearest.maxFuel;
                        int lvl = Mathf.Max(1, savedCf.level);
                        nearest.ApplyNetworkState(savedCf.fuel, mf, lvl, savedCf.isBurning);
                    }
                }
            }

            // Restore Placed Structures
            if (data.structures != null && data.structures.Count > 0)
            {
                BuildableData[] catalog = Resources.LoadAll<BuildableData>("Buildables");
                foreach (var savedStruct in data.structures)
                {
                    BuildableData match = FindBuildable(catalog, savedStruct.buildableKey);
                    if (match == null) continue;

                    // Avoid duplicating an already-present structure at same position
                    bool exists = false;
                    foreach (var existing in BuildableStructure.AllStructures)
                    {
                        if (existing != null && Vector3.Distance(existing.transform.position, savedStruct.position) < 0.4f)
                        {
                            existing.RestoreSavedProgress(savedStruct.isCompleted, savedStruct.deliveredKeys, savedStruct.deliveredValues);
                            exists = true;
                            break;
                        }
                    }
                    if (exists) continue;

                    GameObject obj = match.builtPrefab != null
                        ? Instantiate(match.builtPrefab, savedStruct.position, savedStruct.rotation)
                        : GameObject.CreatePrimitive(PrimitiveType.Cube);
                    obj.transform.SetPositionAndRotation(savedStruct.position, savedStruct.rotation);
                    obj.name = match.buildableName + (savedStruct.isCompleted ? "_Built" : "_Frame");

                    BuildableStructure bs = obj.GetComponent<BuildableStructure>() ?? obj.AddComponent<BuildableStructure>();
                    bs.Initialize(match);
                    if (!savedStruct.isCompleted)
                        ApplyTranslucentFrameMaterials(obj);
                    bs.RestoreSavedProgress(savedStruct.isCompleted, savedStruct.deliveredKeys, savedStruct.deliveredValues);

                    int interactLayer = LayerMask.NameToLayer("Interactable");
                    if (interactLayer >= 0) obj.layer = interactLayer;
                }
            }

            // Restore Farm Plots crop progress
            if (data.farmPlots != null && data.farmPlots.Count > 0)
            {
                foreach (var savedFp in data.farmPlots)
                {
                    foreach (var fp in FarmPlotInteractable.AllPlots)
                    {
                        if (fp != null && Vector3.Distance(fp.transform.position, savedFp.position) < 0.75f)
                        {
                            fp.RestoreSavedState(savedFp.stateInt, savedFp.seedId, savedFp.growthProgress, savedFp.moistureSeconds);
                            break;
                        }
                    }
                }
            }

            // Restore Storage Chests, Barrels & Rain Collectors (after structures have been restored)
            if (data.chests != null && data.chests.Count > 0)
            {
                var sceneChests = FindObjectsByType<StorageChestInteractable>(FindObjectsSortMode.None);
                foreach (var sc in data.chests)
                {
                    StorageChestInteractable best = null;
                    float bestD = 1.6f;
                    foreach (var ch in sceneChests)
                    {
                        if (ch == null) continue;
                        float d = Vector3.Distance(ch.transform.position, sc.position);
                        if (d < bestD) { bestD = d; best = ch; }
                    }
                    if (best != null)
                    {
                        best.storedItems.Clear();
                        foreach (var s in sc.items)
                        {
                            InventorySlot slot = FromSavedSlot(s);
                            if (slot.item != null && slot.quantity > 0) best.storedItems.Add(slot);
                        }
                    }
                }
            }

            if (data.barrels != null && data.barrels.Count > 0)
            {
                var sceneBarrels = FindObjectsByType<BarrelStorage>(FindObjectsSortMode.None);
                foreach (var sb in data.barrels)
                {
                    BarrelStorage best = null;
                    float bestD = 1.6f;
                    foreach (var b in sceneBarrels)
                    {
                        if (b == null) continue;
                        float d = Vector3.Distance(b.transform.position, sb.position);
                        if (d < bestD) { bestD = d; best = b; }
                    }
                    if (best != null)
                    {
                        if (sb.items != null && sb.items.Count > 0)
                        {
                            InventorySlot s = FromSavedSlot(sb.items[0]);
                            best.storedItem = s.item;
                            best.storedCount = s.quantity;
                        }
                        else
                        {
                            best.storedItem = null;
                            best.storedCount = 0;
                        }
                        best.UpdateVisualStack();
                    }
                }
            }

            if (data.rainCollectors != null && data.rainCollectors.Count > 0)
            {
                foreach (var src in data.rainCollectors)
                {
                    RainCollectorInteractable best = null;
                    float bestD = 1.6f;
                    foreach (var rc in RainCollectorInteractable.AllCollectors)
                    {
                        if (rc == null) continue;
                        float d = Vector3.Distance(rc.transform.position, src.position);
                        if (d < bestD) { bestD = d; best = rc; }
                    }
                    if (best != null) best.RestoreSavedState(src.charges, src.fillTimer);
                }
            }

            // Restore Mount positions & Camel cargo
            if (data.mounts != null && data.mounts.Count > 0)
            {
                int idx = 0;
                foreach (var m in MountAI.AllMounts)
                {
                    if (m == null) continue;
                    SavedMountData match = null;
                    if (idx < data.mounts.Count && data.mounts[idx].species == (int)m.species)
                    {
                        match = data.mounts[idx];
                    }
                    else
                    {
                        foreach (var sm in data.mounts)
                        {
                            if (sm.species == (int)m.species) { match = sm; break; }
                        }
                    }
                    idx++;
                    if (match != null)
                    {
                        m.transform.position = match.position;
                        m.transform.rotation = Quaternion.Euler(0f, match.yaw, 0f);
                        if (m.cargoItems != null)
                        {
                            m.cargoItems.Clear();
                            foreach (var cs in match.cargo)
                            {
                                InventorySlot slot = FromSavedSlot(cs);
                                if (slot.item != null && slot.quantity > 0) m.cargoItems.Add(slot);
                            }
                        }
                    }
                }
            }

            // Restore Escape Ship progress
            if (data.escapeShip != null && data.escapeShip.hasShipSave && BuildableEscapeShip.Instance != null)
            {
                BuildableEscapeShip.Instance.RestoreSavedState(
                    data.escapeShip.hasCore1, data.escapeShip.hasCore2, data.escapeShip.hasCore3, data.escapeShip.hasCore4,
                    data.escapeShip.deliveredTimber, data.escapeShip.deliveredRope, data.escapeShip.deliveredNails,
                    data.escapeShip.isCompleted);
            }

            Debug.Log($"[AshboundSaveSystem] Loaded save from {SaveFilePath}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AshboundSaveSystem] Failed to load save: {ex.Message}");
            return false;
        }
    }

    private static SavedSlotData ToSavedSlot(InventorySlot s)
    {
        if (s == null || s.item == null || s.quantity <= 0)
            return new SavedSlotData { itemId = "", quantity = 0, durability = -1f };
        return new SavedSlotData
        {
            itemId = s.item.itemId,
            quantity = s.quantity,
            durability = s.durability
        };
    }

    private static InventorySlot FromSavedSlot(SavedSlotData d)
    {
        if (d == null || string.IsNullOrEmpty(d.itemId) || d.quantity <= 0)
            return new InventorySlot(null, 0);
        ItemData item = AshboundAssetRegistry.GetItem(d.itemId);
        return item != null ? new InventorySlot(item, d.quantity, d.durability) : new InventorySlot(null, 0);
    }

    private static BuildableData FindBuildable(BuildableData[] catalog, string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (catalog != null)
        {
            foreach (var b in catalog)
            {
                if (b == null) continue;
                if (string.Equals(b.buildableId, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.buildableName, key, StringComparison.OrdinalIgnoreCase))
                    return b;
            }
        }
        return AshboundV160ContentBootstrap.FindExtraBuildable(key);
    }

    private static void ApplyTranslucentFrameMaterials(GameObject structureObj)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = new Color(0.28f, 0.72f, 0.96f, 0.48f);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;

        foreach (var r in structureObj.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }
}
