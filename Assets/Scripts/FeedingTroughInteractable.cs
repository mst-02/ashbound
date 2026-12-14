using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Functional Feeding Trough:
/// - Fill with Hay or Berries ([E]) up to 6 charges.
/// - Nearby farm livestock & chickens gather around to eat, heal HP/vigor,
///   and after 2 feedings breed a juvenile animal (capped safely at 14 animals).
/// </summary>
public class FeedingTroughInteractable : MonoBehaviour, IInteractable
{
    public static readonly List<FeedingTroughInteractable> AllTroughs = new List<FeedingTroughInteractable>();

    public int feedCharges = 0;
    public int maxCharges = 6;
    private int totalMealsConsumed = 0;
    private float nextMealTick = 0f;
    private Transform feedFillVisual;
    private BuildableStructure buildable;

    private void OnEnable()
    {
        if (!AllTroughs.Contains(this)) AllTroughs.Add(this);
    }

    private void OnDisable()
    {
        AllTroughs.Remove(this);
    }

    private void Awake()
    {
        buildable = GetComponentInParent<BuildableStructure>();
        EnsureVisual();
        UpdateFillVisual();
    }

    private void EnsureVisual()
    {
        Transform existing = transform.Find("Trough_HayFill");
        if (existing != null)
        {
            feedFillVisual = existing;
            return;
        }
        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fill.name = "Trough_HayFill";
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        fill.transform.localScale = new Vector3(1.15f, 0.22f, 0.48f);
        Collider c = fill.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = fill.GetComponent<Renderer>();
        if (r != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            r.sharedMaterial = new Material(sh) { color = new Color(0.78f, 0.65f, 0.24f) };
        }
        feedFillVisual = fill.transform;
    }

    private void UpdateFillVisual()
    {
        if (feedFillVisual == null) return;
        feedFillVisual.gameObject.SetActive(feedCharges > 0);
        if (feedCharges > 0)
        {
            float t = Mathf.Clamp01(feedCharges / (float)maxCharges);
            feedFillVisual.localScale = new Vector3(1.15f, Mathf.Lerp(0.08f, 0.28f, t), 0.48f);
            feedFillVisual.localPosition = new Vector3(0f, Mathf.Lerp(0.28f, 0.42f, t), 0f);
        }
    }

    public static FeedingTroughInteractable FindNearestFilledTrough(Vector3 pos, float maxDist = 20f)
    {
        FeedingTroughInteractable best = null;
        float bestDistSq = maxDist * maxDist;
        for (int i = 0; i < AllTroughs.Count; i++)
        {
            var t = AllTroughs[i];
            if (t == null || t.feedCharges <= 0) continue;
            if (t.buildable != null && !t.buildable.isCompleted) continue;
            float dSq = (t.transform.position - pos).sqrMagnitude;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = t;
            }
        }
        return best;
    }

    private void Update()
    {
        if (buildable != null && !buildable.isCompleted) return;
        if (feedCharges <= 0 || Time.time < nextMealTick) return;
        nextMealTick = Time.time + 9.0f;

        // Heal & periodically breed nearby livestock gathered around the trough
        FarmAnimalAI eater = null;
        int nearbySameSpecies = 0;
        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            var a = FarmAnimalAI.AllLivestock[i];
            if (a == null || a.isDead) continue;
            if (Vector3.Distance(a.transform.position, transform.position) <= 5.5f)
            {
                if (eater == null) eater = a;
                if (a.species == eater.species) nearbySameSpecies++;
            }
        }

        if (eater != null)
        {
            feedCharges = Mathf.Max(0, feedCharges - 1);
            eater.currentHits = Mathf.Max(0, eater.currentHits - 1);
            totalMealsConsumed++;
            UpdateFillVisual();

            // Breed a young animal when 2 meals are eaten & population cap permits
            if (totalMealsConsumed >= 2 && nearbySameSpecies >= 2 && FarmAnimalAI.AllLivestock.Count < 14)
            {
                totalMealsConsumed = 0;
                GameObject baby = new GameObject($"Baby_{eater.species}");
                baby.transform.position = transform.position + transform.right * 1.4f + Vector3.up * 0.1f;
                var ai = baby.AddComponent<FarmAnimalAI>();
                ai.species = eater.species;
                ai.isJuvenile = true;
                baby.transform.localScale *= 0.62f;
                UIManager.Instance?.ShowTemporaryPrompt($"🐣 A baby {eater.species} was born near your Feeding Trough!", 3.2f);
            }
        }
    }

    public string GetInteractionPrompt()
    {
        if (buildable != null && !buildable.isCompleted) return "";
        return feedCharges >= maxCharges
            ? $"🌾 Feeding Trough Full ({feedCharges}/{maxCharges})"
            : $"🌾 [E] Add Hay / Berries to Trough ({feedCharges}/{maxCharges})";
    }

    public void OnInteract(GameObject interactor)
    {
        if (buildable != null && !buildable.isCompleted) return;
        if (feedCharges >= maxCharges)
        {
            UIManager.Instance?.ShowTemporaryPrompt("Feeding Trough is already full!", 1.6f);
            return;
        }

        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        string[] feedIds = { "hay", "wheat", "berry", "apple", "leaves" };
        for (int i = 0; i < feedIds.Length; i++)
        {
            ItemData item = AshboundAssetRegistry.GetItem(feedIds[i]);
            if (item == null || inv.GetTotalItemCount(item) <= 0) continue;
            int taken = inv.RemoveFromTotalInventory(item, 1);
            if (taken > 0)
            {
                feedCharges = Mathf.Min(maxCharges, feedCharges + 2);
                UpdateFillVisual();
                UIManager.Instance?.ShowTemporaryPrompt($"🌾 Added {item.itemName}! Livestock will gather to eat, heal & breed ({feedCharges}/{maxCharges}).", 2.4f);
                return;
            }
        }

        UIManager.Instance?.ShowTemporaryPrompt("Need Hay, Wheat, Berries, Apples, or Leaves to fill the Feeding Trough!", 2.4f);
    }
}
