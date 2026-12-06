using UnityEngine;

public enum AshboundGameMode
{
    Story = 0,
    Survival = 1,
    Hardcore = 2
}

/// <summary>
/// Central Game Mode manager for Ashbound:
/// - Story: Full guided shipwreck journal, quests, and island hints.
/// - Survival: Pure sandbox island survival with ZERO quests or tutorial hints.
/// - Hardcore: Brutal hunger/cold/damage multipliers, faster fire burn, zero hints.
/// </summary>
public static class AshboundGameModeManager
{
    private const string PrefGameMode = "Ashbound_GameMode";
    private static AshboundGameMode cachedMode = AshboundGameMode.Story;
    private static bool initialized = false;

    public static AshboundGameMode CurrentMode
    {
        get
        {
            if (!initialized)
            {
                cachedMode = (AshboundGameMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefGameMode, 0), 0, 2);
                initialized = true;
            }
            return cachedMode;
        }
        set
        {
            cachedMode = value;
            initialized = true;
            PlayerPrefs.SetInt(PrefGameMode, (int)value);
            PlayerPrefs.Save();
        }
    }

    public static bool AreHintsEnabled => CurrentMode == AshboundGameMode.Story;
    public static bool IsHardcore => CurrentMode == AshboundGameMode.Hardcore;

    public static string ModeDisplayName => CurrentMode switch
    {
        AshboundGameMode.Story => "STORY",
        AshboundGameMode.Survival => "SURVIVAL (NO HINTS)",
        AshboundGameMode.Hardcore => "HARDCORE",
        _ => "STORY"
    };

    public static float HungerDrainMultiplier => CurrentMode switch
    {
        AshboundGameMode.Story => 0.90f,
        AshboundGameMode.Survival => 1.00f,
        AshboundGameMode.Hardcore => 1.55f,
        _ => 1.0f
    };

    public static float DamageTakenMultiplier => CurrentMode switch
    {
        AshboundGameMode.Story => 0.90f,
        AshboundGameMode.Survival => 1.00f,
        AshboundGameMode.Hardcore => 1.45f,
        _ => 1.0f
    };

    public static float CampfireBurnMultiplier => CurrentMode switch
    {
        AshboundGameMode.Story => 0.95f,
        AshboundGameMode.Survival => 1.00f,
        AshboundGameMode.Hardcore => 1.35f,
        _ => 1.0f
    };
}
