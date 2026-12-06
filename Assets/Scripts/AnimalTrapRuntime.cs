using System.Collections.Generic;
using UnityEngine;

public enum TrapKind
{
    BearTrap,
    SnareTrap,
    SpikeTrap,
    PitTrap,
    AlarmTrap
}

/// <summary>
/// Real functional trap behaviour for all 5 Ashbound traps:
/// - BearTrap: snaps steel jaws shut, pins & damages large prey/predators/monsters.
/// - SnareTrap: baited sapling snare lures wandering prey & hoists small/medium animals off the ground.
/// - SpikeTrap: impales & knocks back charging wolves, bears, boars, and night monsters.
/// - PitTrap: breaks fragile twig cover & drops passing creatures down into recessed pit.
/// - AlarmTrap: rings brass bell & alerts HUD when hostiles trip the wire.
/// Press [E] when sprung to collect trapped loot/meat and re-arm the trap cleanly!
/// </summary>
public class AnimalTrapRuntime : MonoBehaviour, IInteractable
{
    public TrapKind trapKind = TrapKind.BearTrap;
    public float triggerRadius = 1.15f;
    public float damageAmount = 55f;
    public float lureRadius = 13f;

    public bool isArmed = true;
    public bool hasCapturedPrey = false;
    public string caughtCreatureName = "";

    private Transform jawLeftPivot;
    private Transform jawRightPivot;
    private Transform saplingPivot;
    private Transform bellPivot;
    private GameObject pitCamoCanopy;
    private GameObject capturedVisualProxy;

    private BuildableStructure buildable;
    private float trapCooldown = 0f;
    private float animTimer = 0f;
    private ItemData pendingMeatReward;
    private int pendingMeatCount = 0;

    private bool IsStructureBuilt
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }

    private void Awake()
    {
        buildable = GetComponentInParent<BuildableStructure>();
        CacheChildParts();
    }

    private void CacheChildParts()
    {
        jawLeftPivot = transform.Find("JawLPivot") ?? transform.Find("VisualModel/JawLPivot");
        jawRightPivot = transform.Find("JawRPivot") ?? transform.Find("VisualModel/JawRPivot");
        saplingPivot = transform.Find("SaplingPivot") ?? transform.Find("VisualModel/SaplingPivot");
        bellPivot = transform.Find("BellPivot") ?? transform.Find("VisualModel/BellPivot");
        Transform camo = transform.Find("PitCamoCanopy") ?? transform.Find("VisualModel/PitCamoCanopy");
        pitCamoCanopy = camo != null ? camo.gameObject : null;
    }

    private void Update()
    {
        if (!IsStructureBuilt) return;
        if (trapCooldown > 0f) trapCooldown -= Time.deltaTime;

        if (trapKind == TrapKind.AlarmTrap && animTimer > 0f)
        {
            animTimer -= Time.deltaTime;
            if (bellPivot != null)
            {
                bellPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 34f) * 28f);
            }
        }

        if (!isArmed) return;

        // Gentle bait attraction for Snare, Pit & Bear traps so nearby wandering prey move onto trap
        if (trapKind == TrapKind.SnareTrap || trapKind == TrapKind.PitTrap || trapKind == TrapKind.BearTrap)
        {
            AttractNearbyPrey();
        }

        CheckTriggers();
    }

    private void AttractNearbyPrey()
    {
        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            FarmAnimalAI fa = FarmAnimalAI.AllLivestock[i];
            if (fa == null || fa.isDead) continue;
            if (fa.species == FarmAnimalSpecies.Cow) continue; // Cows ignore small snares
            float d = Vector3.Distance(transform.position, fa.transform.position);
            if (d > triggerRadius * 0.9f && d <= lureRadius)
            {
                Vector3 toTrap = transform.position - fa.transform.position;
                toTrap.y = 0f;
                if (toTrap.sqrMagnitude > 0.05f)
                {
                    fa.transform.position += toTrap.normalized * (0.65f * Time.deltaTime);
                }
            }
        }
    }

    private void CheckTriggers()
    {
        // Check FarmAnimals (Prey: Chickens, Rabbits, Pigs, Boars, Deer, Sheep)
        if (trapKind == TrapKind.SnareTrap || trapKind == TrapKind.BearTrap || trapKind == TrapKind.PitTrap)
        {
            for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
            {
                FarmAnimalAI fa = FarmAnimalAI.AllLivestock[i];
                if (fa == null || fa.isDead) continue;
                if (Vector3.Distance(transform.position, fa.transform.position) <= triggerRadius)
                {
                    TriggerOnFarmAnimal(fa);
                    return;
                }
            }

            ChickenAI[] chickens = FindObjectsByType<ChickenAI>(FindObjectsSortMode.None);
            for (int i = 0; i < chickens.Length; i++)
            {
                ChickenAI ch = chickens[i];
                if (ch == null || ch.isDead) continue;
                if (Vector3.Distance(transform.position, ch.transform.position) <= triggerRadius)
                {
                    TriggerOnChicken(ch);
                    return;
                }
            }
        }

        // Check Predators (Wolves, Bears, Lions, Hyenas)
        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            WildPredatorAI pr = WildPredatorAI.AllPredators[i];
            if (pr == null || pr.isDead) continue;
            if (Vector3.Distance(transform.position, pr.transform.position) <= triggerRadius + 0.25f)
            {
                TriggerOnPredator(pr);
                return;
            }
        }

        // Check Night/Cave Monsters
        MonsterAI[] monsters = FindObjectsByType<MonsterAI>(FindObjectsSortMode.None);
        for (int i = 0; i < monsters.Length; i++)
        {
            MonsterAI m = monsters[i];
            if (m == null) continue;
            if (Vector3.Distance(transform.position, m.transform.position) <= triggerRadius + 0.35f)
            {
                TriggerOnMonster(m);
                return;
            }
        }
    }

    public void TriggerOnFarmAnimal(FarmAnimalAI fa)
    {
        if (!isArmed || fa == null) return;
        SnapTrapVisuals();
        caughtCreatureName = fa.species.ToString();

        if (trapKind == TrapKind.SnareTrap || trapKind == TrapKind.PitTrap)
        {
            // Capture prey cleanly inside trap & award meat harvest
            pendingMeatReward = MeatDataHelper.GetMeatItem(fa.species == FarmAnimalSpecies.Cow ? MeatSpecies.Beef : MeatSpecies.Game, MeatState.Raw);
            pendingMeatCount = fa.species == FarmAnimalSpecies.Rabbit ? 1 : 2;
            hasCapturedPrey = true;
            SpawnCaughtPreyVisual(fa.transform.gameObject);
            fa.gameObject.SetActive(false);
            Destroy(fa.gameObject, 0.05f);
            UIManager.Instance?.ShowTemporaryPrompt($"🪤 {trapKind} caught a {caughtCreatureName}! Press [E] to collect.", 2.6f);
        }
        else
        {
            fa.TakeHit(transform.position, 4);
            UIManager.Instance?.ShowTemporaryPrompt($"🪤 Bear Trap snapped on {caughtCreatureName}!", 2.2f);
        }
    }

    public void TriggerOnChicken(ChickenAI ch)
    {
        if (!isArmed || ch == null) return;
        SnapTrapVisuals();
        caughtCreatureName = "Chicken";
        pendingMeatReward = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw);
        pendingMeatCount = 1;
        hasCapturedPrey = true;
        SpawnCaughtPreyVisual(ch.gameObject);
        ch.gameObject.SetActive(false);
        Destroy(ch.gameObject, 0.05f);
        UIManager.Instance?.ShowTemporaryPrompt($"🪤 {trapKind} caught a Chicken! Press [E] to collect.", 2.5f);
    }

    public void TriggerOnPredator(WildPredatorAI pr)
    {
        if (!isArmed || pr == null) return;
        caughtCreatureName = pr.species.ToString();

        if (trapKind == TrapKind.AlarmTrap)
        {
            animTimer = 4.0f;
            trapCooldown = 6.0f;
            isArmed = false;
            Invoke(nameof(ReArm), 6.0f);
            UIManager.Instance?.ShowTemporaryPrompt($"🔔 ALARM TRIPPED! A {caughtCreatureName} triggered your perimeter wire!", 3.2f);
            return;
        }

        SnapTrapVisuals();
        Vector3 away = (pr.transform.position - transform.position).normalized;
        pr.TakeDamage(damageAmount, away * 0.6f);
        if (trapKind == TrapKind.PitTrap)
        {
            pr.transform.position = transform.position + new Vector3(0f, -0.85f, 0f);
        }
        if (trapKind == TrapKind.SpikeTrap)
        {
            // Spikes re-arm after 1.5s automatically
            isArmed = false;
            Invoke(nameof(ReArm), 1.5f);
        }
        UIManager.Instance?.ShowTemporaryPrompt($"🪤 {trapKind} struck {caughtCreatureName} (-{damageAmount:0} HP)!", 2.2f);
    }

    private void TriggerOnMonster(MonsterAI m)
    {
        if (!isArmed || m == null) return;
        if (trapKind == TrapKind.AlarmTrap)
        {
            animTimer = 4.0f;
            isArmed = false;
            Invoke(nameof(ReArm), 6.0f);
            UIManager.Instance?.ShowTemporaryPrompt("🔔 ALARM TRIPPED! Night Monster spotted at your camp perimeter!", 3.2f);
            return;
        }

        SnapTrapVisuals();
        m.SendMessage("TakeDamage", damageAmount, SendMessageOptions.DontRequireReceiver);
        if (trapKind == TrapKind.SpikeTrap)
        {
            isArmed = false;
            Invoke(nameof(ReArm), 1.5f);
        }
        UIManager.Instance?.ShowTemporaryPrompt($"🪤 {trapKind} hit Night Monster!", 2.0f);
    }

    private void SnapTrapVisuals()
    {
        isArmed = false;
        CacheChildParts();

        if (trapKind == TrapKind.BearTrap)
        {
            if (jawLeftPivot != null) jawLeftPivot.localRotation = Quaternion.Euler(0f, 0f, -68f);
            if (jawRightPivot != null) jawRightPivot.localRotation = Quaternion.Euler(0f, 0f, 68f);
        }
        else if (trapKind == TrapKind.SnareTrap)
        {
            if (saplingPivot != null) saplingPivot.localRotation = Quaternion.Euler(0f, 0f, 24f);
        }
        else if (trapKind == TrapKind.PitTrap)
        {
            if (pitCamoCanopy != null) pitCamoCanopy.SetActive(false);
        }

        AshboundAudioManager.PlayBackpackSound(false);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.2f, Vector3.up,
            new Color(0.55f, 0.45f, 0.30f), new Color(0.75f, 0.72f, 0.68f), 8, 2.8f, 0.06f);
    }

    private void SpawnCaughtPreyVisual(GameObject sourceGo)
    {
        if (capturedVisualProxy != null) Destroy(capturedVisualProxy);
        Transform vm = sourceGo.transform.Find("VisualModel");
        if (vm != null)
        {
            capturedVisualProxy = Instantiate(vm.gameObject, transform);
            capturedVisualProxy.name = "CapturedPreyVisual";
            capturedVisualProxy.transform.localScale = Vector3.Scale(sourceGo.transform.localScale, vm.localScale) * 0.85f;
            if (trapKind == TrapKind.SnareTrap)
            {
                capturedVisualProxy.transform.localPosition = new Vector3(0.28f, 1.05f, 0f);
                capturedVisualProxy.transform.localRotation = Quaternion.Euler(145f, 20f, 15f);
            }
            else if (trapKind == TrapKind.PitTrap)
            {
                capturedVisualProxy.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            }
            else
            {
                capturedVisualProxy.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            }
            foreach (var c in capturedVisualProxy.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }
    }

    public void ReArm()
    {
        isArmed = true;
        hasCapturedPrey = false;
        caughtCreatureName = "";
        pendingMeatReward = null;
        pendingMeatCount = 0;
        if (capturedVisualProxy != null) { Destroy(capturedVisualProxy); capturedVisualProxy = null; }

        CacheChildParts();
        if (jawLeftPivot != null) jawLeftPivot.localRotation = Quaternion.identity;
        if (jawRightPivot != null) jawRightPivot.localRotation = Quaternion.identity;
        if (saplingPivot != null) saplingPivot.localRotation = Quaternion.identity;
        if (bellPivot != null) bellPivot.localRotation = Quaternion.identity;
        if (pitCamoCanopy != null) pitCamoCanopy.SetActive(true);
    }

    public string GetInteractionPrompt()
    {
        if (isArmed) return $"🪤 {trapKind} (Armed)";
        if (hasCapturedPrey) return $"🍖 [E] Collect {caughtCreatureName} & Reset {trapKind}";
        return $"🔧 [E] Reset {trapKind}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isArmed)
        {
            UIManager.Instance?.ShowTemporaryPrompt($"🪤 {trapKind} is armed and waiting for animals!", 1.6f);
            return;
        }

        if (hasCapturedPrey && pendingMeatReward != null && Inventory.Instance != null)
        {
            int added = Inventory.Instance.AddItemReturningAdded(pendingMeatReward, Mathf.Max(1, pendingMeatCount));
            if (added > 0)
            {
                UIManager.Instance?.ShowTemporaryPrompt($"🍖 Collected {added}x {pendingMeatReward.itemName} and reset {trapKind}!", 2.2f);
            }
            else
            {
                WorldDropHelper.SpawnDrop(pendingMeatReward, Mathf.Max(1, pendingMeatCount), transform.position + Vector3.up * 0.4f, 0.5f);
                UIManager.Instance?.ShowTemporaryPrompt($"🍖 Inventory full — dropped meat beside {trapKind}!", 2.2f);
            }
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt($"🔧 Reset {trapKind}!", 1.4f);
        }

        ReArm();
    }
}
