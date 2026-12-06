using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Meat Drying Rack (ستاند تجفيف اللحوم والأسماك):
/// - Holds 3 hanging stations along the stretched rope between two tall wooden posts.
/// - Allows hanging raw Clean Meat (chicken) or Clean Fish.
/// - 3D visual models of meat/fish appear hanging from the rope.
/// - Sun-curing drying process: progresses at full speed during the day, significantly slower at night.
/// - When drying is complete, meat turns into cured jerky (darker texture) and can be collected with [E].
/// - Yields Dried Meat (+50 Hunger, +35 Health) or Dried Fish (+45 Hunger, +30 Health).
/// </summary>
public class MeatDryingRack : MonoBehaviour, IInteractable
{
    public enum DryingType
    {
        None,
        Meat,
        Fish
    }

    [System.Serializable]
    public class DryingSlot
    {
        public Transform hookTransform;
        public GameObject meatVisual;
        public GameObject fishVisual;
        public DryingType type = DryingType.None;
        public MeatSpecies species = MeatSpecies.None;
        public float progress = 0f;
        public float duration = 35f;
        public bool isDone = false;
    }

    [Header("Drying Slots (Left, Center, Right)")]
    public DryingSlot[] slots = new DryingSlot[3];

    [Header("Item References")]
    public ItemData cleanMeatItem;
    public ItemData cleanFishItem;
    public ItemData driedMeatItem;
    public ItemData driedFishItem;

    [Header("Visual Materials")]
    public Material freshMeatMat;
    public Material curedMeatMat;
    public Material freshFishMat;
    public Material curedFishMat;

    [Header("Drying Tuning")]
    [Tooltip("Base duration in seconds under direct daylight (35s).")]
    public float baseDryingDuration = 35f;

    private BuildableStructure buildable;
    private bool IsStructureBuilt
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }

    void Awake()
    {
        EnsureItemReferences();
        InitializeSlots();
    }

    void Start()
    {
        UpdateVisuals();
    }

    public void EnsureItemReferences()
    {
        if (cleanMeatItem == null)
            cleanMeatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw) ?? AshboundAssetRegistry.GetItem("clean_meat");
        if (cleanFishItem == null)
            cleanFishItem = MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Raw);
        if (driedMeatItem == null)
            driedMeatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Dried) ?? AshboundAssetRegistry.GetItem("dried_meat");
        if (driedFishItem == null)
            driedFishItem = MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Dried);
    }

    private void InitializeSlots()
    {
        if (slots == null || slots.Length == 0)
        {
            slots = new DryingSlot[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = new DryingSlot { duration = baseDryingDuration };
            }
        }
    }

    void Update()
    {
        if (!IsStructureBuilt) return;
        // Calculate daylight sun-curing multiplier
        float rate = 1.0f;
        if (DayNightCycle.Instance != null)
        {
            if (DayNightCycle.Instance.isDaytime)
            {
                rate = DayNightCycle.Instance.CurrentPhase == TimePhase.ClearDay ? 1.25f : 1.0f;
            }
            else
            {
                rate = 0.20f; // Minimal curing without direct sun
            }
        }

        bool stateChanged = false;
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (s != null && s.hookTransform != null && s.type != DryingType.None)
            {
                float sway = Mathf.Sin(Time.time * 2.1f + i * 1.4f) * 5.5f;
                s.hookTransform.localRotation = Quaternion.Euler(0f, 0f, sway);
            }
            if (s != null && s.type != DryingType.None && !s.isDone)
            {
                s.progress += Time.deltaTime * rate;
                if (s.progress >= s.duration)
                {
                    s.progress = s.duration;
                    s.isDone = true;
                    stateChanged = true;
                    Debug.Log($"[MeatDryingRack] Slot {i + 1} ({s.type}) finished curing!");
                }
            }
        }

        if (stateChanged)
        {
            UpdateVisuals();
        }
    }

    public void UpdateVisuals()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (s == null) continue;

            MeatSpecies sp = ResolveSlotSpecies(s);
            bool isFish = sp == MeatSpecies.Fish;
            bool isLandMeat = s.type != DryingType.None && !isFish;

            if (s.meatVisual != null)
            {
                s.meatVisual.SetActive(isLandMeat);
                if (isLandMeat && curedMeatMat != null && freshMeatMat != null)
                {
                    Renderer[] rends = s.meatVisual.GetComponentsInChildren<Renderer>(true);
                    Material targetMat = s.isDone ? curedMeatMat : freshMeatMat;
                    foreach (var r in rends) r.sharedMaterial = targetMat;
                }
            }

            if (s.fishVisual != null)
            {
                s.fishVisual.SetActive(isFish);
                if (isFish && curedFishMat != null && freshFishMat != null)
                {
                    Renderer[] rends = s.fishVisual.GetComponentsInChildren<Renderer>(true);
                    Material targetMat = s.isDone ? curedFishMat : freshFishMat;
                    foreach (var r in rends) r.sharedMaterial = targetMat;
                }
            }
        }
    }

    private MeatSpecies ResolveSlotSpecies(DryingSlot s)
    {
        if (s == null || s.type == DryingType.None) return MeatSpecies.None;
        if (s.species != MeatSpecies.None) return s.species;
        return s.type == DryingType.Fish ? MeatSpecies.Fish : MeatSpecies.Poultry;
    }

    // =========================================================================
    // IINTERACTABLE IMPLEMENTATION
    // =========================================================================

    public string GetInteractionPrompt()
    {
        if (!IsStructureBuilt) return "";
        // 1. Any slot ready to harvest?
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (s != null && s.type != DryingType.None && s.isDone)
            {
                MeatSpecies sp = ResolveSlotSpecies(s);
                ItemData dried = MeatDataHelper.GetMeatItem(sp, MeatState.Dried);
                string label = dried != null ? dried.itemName : $"Dried {sp}";
                return $"🍖 [E] Collect {label} (Ready!)";
            }
        }

        // 2. Can player hang any of the 4 clean raw meats?
        int emptyIndex = GetFirstEmptySlotIndex();
        if (emptyIndex >= 0 && Inventory.Instance != null)
        {
            ItemData dryable = FindFirstDryableMeatInInventory(out _, out bool hasCorruptedOnly);
            if (dryable != null)
            {
                return $"🥩 [E] Hang {dryable.itemName} to Dry (Sun-Curing)";
            }
            if (hasCorruptedOnly)
            {
                return "☠️ Corrupted Meat must be purified before drying!";
            }
        }

        // 3. Status of drying slots
        int dryingCount = 0;
        string progressStr = "";
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (s != null && s.type != DryingType.None && !s.isDone)
            {
                dryingCount++;
                int pct = Mathf.RoundToInt((s.progress / s.duration) * 100f);
                MeatSpecies sp = ResolveSlotSpecies(s);
                progressStr += $"{sp}: {pct}% ";
            }
        }

        if (dryingCount > 0)
        {
            bool isDay = DayNightCycle.Instance == null || DayNightCycle.Instance.isDaytime;
            string weatherNote = isDay ? "☀️ Sun-Curing" : "🌙 Slow at Night";
            return $"⏳ Drying ({weatherNote}): {progressStr.Trim()}";
        }

        return "🥩 Drying Rack (Hang Clean Poultry, Fish, Beef, or Game Meat)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsStructureBuilt) return;
        EnsureItemReferences();

        // 1. Collect completed dried food first (Inventory-Full Safe!)
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (s != null && s.type != DryingType.None && s.isDone)
            {
                MeatSpecies sp = ResolveSlotSpecies(s);
                ItemData yieldItem = MeatDataHelper.GetMeatItem(sp, MeatState.Dried)
                    ?? (sp == MeatSpecies.Fish ? driedFishItem : driedMeatItem);

                if (yieldItem != null && Inventory.Instance != null)
                {
                    int added = Inventory.Instance.AddItemReturningAdded(yieldItem, 1);
                    if (added <= 0)
                    {
                        if (UIManager.Instance != null)
                            UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear 1 slot to collect dried meat.", 2f);
                        return;
                    }
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt(
                            $"🍖 Collected {yieldItem.itemName}! (+{yieldItem.hungerRestored:F0} Hunger, +{yieldItem.healthRestored:F0} Health)", 2.5f);
                    }
                }

                s.type = DryingType.None;
                s.species = MeatSpecies.None;
                s.progress = 0f;
                s.isDone = false;
                UpdateVisuals();
                return;
            }
        }

        // 2. Hang new clean raw meat if slot available
        int emptyIdx = GetFirstEmptySlotIndex();
        if (emptyIdx < 0)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Drying Rack is full! Wait for curing to finish.", 1.8f);
            return;
        }

        if (Inventory.Instance == null) return;

        ItemData chosen = FindFirstDryableMeatInInventory(out MeatSpecies chosenSpecies, out bool hasCorruptedOnly);
        if (chosen != null && Inventory.Instance.RemoveItem(chosen, 1))
        {
            HangItem(emptyIdx, chosenSpecies);
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt($"🥩 Hung {chosen.itemName} on Drying Rack! Sun-curing...", 2.2f);
            return;
        }

        if (hasCorruptedOnly)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("☠️ Cannot dry Corrupted Meat! Purify it at a Purification Station first.", 2.4f);
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowTemporaryPrompt("❌ Need Clean Raw Meat (Poultry, Fish, Beef, or Game) to dry!", 2.2f);
    }

    private ItemData FindFirstDryableMeatInInventory(out MeatSpecies foundSpecies, out bool hasCorruptedOnly)
    {
        foundSpecies = MeatSpecies.None;
        hasCorruptedOnly = false;
        if (Inventory.Instance == null) return null;

        // Prioritize currently held hotbar item
        ItemData active = Inventory.Instance.GetActiveHotbarItem();
        if (active != null && MeatDataHelper.ResolveMeatInfo(active, out MeatSpecies activeSp, out MeatState activeSt))
        {
            if (activeSt == MeatState.Raw)
            {
                foundSpecies = activeSp;
                return active;
            }
            if (activeSt == MeatState.Corrupted) hasCorruptedOnly = true;
        }

        // Check all 4 clean raw meat species
        MeatSpecies[] order = { MeatSpecies.Poultry, MeatSpecies.Fish, MeatSpecies.Beef, MeatSpecies.Game };
        foreach (var sp in order)
        {
            ItemData rawItem = MeatDataHelper.GetMeatItem(sp, MeatState.Raw);
            if (rawItem != null && Inventory.Instance.HasItem(rawItem, 1))
            {
                foundSpecies = sp;
                return rawItem;
            }
        }

        if (cleanMeatItem != null && Inventory.Instance.HasItem(cleanMeatItem, 1))
        {
            foundSpecies = MeatSpecies.Poultry;
            return cleanMeatItem;
        }
        if (cleanFishItem != null && Inventory.Instance.HasItem(cleanFishItem, 1))
        {
            foundSpecies = MeatSpecies.Fish;
            return cleanFishItem;
        }

        foreach (var sp in order)
        {
            ItemData corr = MeatDataHelper.GetMeatItem(sp, MeatState.Corrupted);
            if (corr != null && Inventory.Instance.HasItem(corr, 1))
            {
                hasCorruptedOnly = true;
                break;
            }
        }
        return null;
    }

    private void HangItem(int slotIndex, MeatSpecies species)
    {
        if (slotIndex < 0 || slotIndex >= slots.Length) return;
        var s = slots[slotIndex];
        s.species = species;
        s.type = species == MeatSpecies.Fish ? DryingType.Fish : DryingType.Meat;
        s.progress = 0f;
        s.duration = baseDryingDuration;
        s.isDone = false;
        UpdateVisuals();
    }

    private int GetFirstEmptySlotIndex()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].type == DryingType.None)
            {
                return i;
            }
        }
        return -1;
    }
}
