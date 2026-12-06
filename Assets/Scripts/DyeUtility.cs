using UnityEngine;

/// <summary>
/// Resolves Dye colors and applies tint overrides to player armor or buildable structures/flags.
/// </summary>
public static class DyeUtility
{
    public static bool IsDyeItem(ItemData item)
    {
        if (item == null) return false;
        string id = (item.itemId ?? item.name ?? "").ToLowerInvariant();
        return id.StartsWith("dye_") || id.Contains("_dye");
    }

    public static Color GetDyeColor(ItemData item)
    {
        if (item == null) return Color.white;
        string id = (item.itemId ?? item.name ?? "").ToLowerInvariant();
        if (id.Contains("red")) return new Color(0.85f, 0.20f, 0.22f);
        if (id.Contains("yellow")) return new Color(0.95f, 0.82f, 0.22f);
        if (id.Contains("gold")) return new Color(0.92f, 0.62f, 0.14f);
        if (id.Contains("blue")) return new Color(0.24f, 0.56f, 0.94f);
        return Color.white;
    }

    public static bool TryUseDye(ItemData dyeItem, Transform aimOrigin, PlayerStats playerStats)
    {
        if (!IsDyeItem(dyeItem)) return false;
        Color tint = GetDyeColor(dyeItem);

        // 1. Check if aiming at a BuildableStructure (Wall, Flag, Chest, etc.)
        if (aimOrigin != null)
        {
            Ray ray = new Ray(aimOrigin.position, aimOrigin.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                BuildableStructure structure = hit.collider.GetComponentInParent<BuildableStructure>();
                if (structure != null)
                {
                    ApplyTintToHierarchy(structure.gameObject, tint);
                    if (UIManager.Instance != null)
                        UIManager.Instance.ShowTemporaryPrompt($"🎨 Dyed {structure.name} with {dyeItem.itemName}!", 1.8f);
                    return true;
                }
            }
        }

        // 2. Otherwise dye player's equipped armor/clothes
        if (Inventory.Instance != null && (Inventory.Instance.equippedChest != null || Inventory.Instance.equippedHead != null))
        {
            if (playerStats != null) playerStats.ApplyArmorDye(tint);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.RefreshEquipmentUI();
                UIManager.Instance.ShowTemporaryPrompt($"🎨 Dyed your equipped gear with {dyeItem.itemName}!", 2.0f);
            }
            return true;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowTemporaryPrompt("🎨 Aim at a built structure/flag or equip Armor first to use Dye!", 2.2f);
        return false;
    }

    public static void ApplyTintToHierarchy(GameObject target, Color tint)
    {
        if (target == null) return;
        foreach (var r in target.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (mats[i].HasProperty("_BaseColor")) mats[i].SetColor("_BaseColor", Color.Lerp(mats[i].GetColor("_BaseColor"), tint, 0.7f));
                else mats[i].color = Color.Lerp(mats[i].color, tint, 0.7f);
            }
            r.materials = mats;
        }
    }
}
