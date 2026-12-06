using UnityEngine;

/// <summary>
/// Central helper for resolving the 4 unified meat species (Poultry, Fish, Beef, Game)
/// across all states (Raw, Cooked, Dried, Corrupted) with full legacy compatibility.
/// </summary>
public static class MeatDataHelper
{
    public static ItemData GetMeatItem(MeatSpecies species, MeatState state)
    {
        if (species == MeatSpecies.None || state == MeatState.None) return null;

        string key = GetItemKey(species, state);
        ItemData item = AshboundAssetRegistry.GetItem(key);
        if (item != null) return item;

        // Legacy fallbacks
        if (species == MeatSpecies.Poultry && state == MeatState.Raw) return AshboundAssetRegistry.GetItem("clean_meat");
        if (species == MeatSpecies.Game && state == MeatState.Cooked) return AshboundAssetRegistry.GetItem("cooked_meat");
        if (species == MeatSpecies.Game && state == MeatState.Dried) return AshboundAssetRegistry.GetItem("dried_meat");
        if (state == MeatState.Corrupted) return AshboundAssetRegistry.GetItem("corrupted_meat");
        return null;
    }

    public static string GetItemKey(MeatSpecies species, MeatState state)
    {
        string prefix = state switch
        {
            MeatState.Raw => "raw",
            MeatState.Cooked => "cooked",
            MeatState.Dried => "dried",
            MeatState.Corrupted => "corrupted",
            _ => "raw"
        };

        string suffix = species switch
        {
            MeatSpecies.Poultry => "poultry",
            MeatSpecies.Fish => "fish",
            MeatSpecies.Beef => "beef",
            MeatSpecies.Game => "game",
            _ => "meat"
        };

        return $"{prefix}_{suffix}";
    }

    public static bool ResolveMeatInfo(ItemData item, out MeatSpecies species, out MeatState state)
    {
        species = MeatSpecies.None;
        state = MeatState.None;
        if (item == null) return false;

        if (item.meatSpecies != MeatSpecies.None && item.meatState != MeatState.None)
        {
            species = item.meatSpecies;
            state = item.meatState;
            return true;
        }

        string id = (item.itemId ?? item.name ?? "").ToLowerInvariant();
        string nm = (item.itemName ?? "").ToLowerInvariant();

        if (id.Contains("fish") || nm.Contains("fish")) species = MeatSpecies.Fish;
        else if (id.Contains("poultry") || id.Contains("chicken") || id.Contains("bird") || nm.Contains("chicken") || nm.Contains("poultry")) species = MeatSpecies.Poultry;
        else if (id.Contains("beef") || id.Contains("cow") || id.Contains("camel") || nm.Contains("beef")) species = MeatSpecies.Beef;
        else if (id.Contains("game") || id.Contains("pork") || id.Contains("mutton") || id.Contains("clean_meat") || id.Contains("cooked_meat") || id.Contains("dried_meat") || id.Contains("corrupted_meat")) species = MeatSpecies.Game;
        else return false;

        if (id.Contains("corrupted") || nm.Contains("corrupted") || nm.Contains("poison")) state = MeatState.Corrupted;
        else if (id.Contains("dried") || nm.Contains("dried") || nm.Contains("jerky")) state = MeatState.Dried;
        else if (id.Contains("cooked") || nm.Contains("cooked") || nm.Contains("roast")) state = MeatState.Cooked;
        else state = MeatState.Raw;

        return true;
    }

    public static bool CanEatItem(ItemData item, out string blockReason)
    {
        blockReason = null;
        if (item == null) return false;

        if (ResolveMeatInfo(item, out MeatSpecies species, out MeatState state))
        {
            if (state == MeatState.Corrupted)
            {
                blockReason = "☠️ Corrupted Meat! Purify it at a Purification Station first.";
                return false;
            }
            if (state == MeatState.Raw && species != MeatSpecies.Fish)
            {
                blockReason = "🔥 Cannot eat raw meat! Cook over fire or dry on a Drying Rack first.";
                return false;
            }
        }

        return true;
    }
}
