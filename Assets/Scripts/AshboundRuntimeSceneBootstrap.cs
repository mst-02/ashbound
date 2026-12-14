using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Master runtime scene bootstrapper for Ashbound.
/// Fixes Unity's one-shot [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] pitfall when booting
/// into MainMenu and later loading SampleScene via SceneManager.LoadScene:
/// hooks SceneManager.sceneLoaded from BeforeSceneLoad so EVERY transition into SampleScene
/// deterministically initializes caves, animals, birds, mounts, Island 1 shipwreck/storyboards,
/// desert/arctic/volcanic biomes, diegetic book/backpack/reader, HUD, world map, and save restore.
/// </summary>
public static class AshboundRuntimeSceneBootstrap
{
    private static bool registered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadHook()
    {
        if (registered) return;
        registered = true;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            AshboundAudioManager.EnsureSceneAudio();
            return;
        }

        RunGameplaySceneSetup();
    }

    /// <summary>
    /// Idempotent initialization pipeline for SampleScene (safe for cold start, MainMenu -> SampleScene,
    /// Save Continue, Pause -> MainMenu -> New Game, and EditMode/PlayMode validation).
    /// </summary>
    public static void RunGameplaySceneSetup()
    {
        AshboundV160ContentBootstrap.EnsureInitialized();
        SolidWallEnforcer.EnforceAllWallsInScene();
        AshboundAudioManager.EnsureSceneAudio();

        SeamlessCaveSystem.EnsureCreatedRuntime();
        Island1Completer.EnsureIsland1Built();
        TriIslandBiomePopulator.EnsureCreatedRuntime();
        BuildableBridgeSite.ConvertExistingFullBridgesAtRuntime();

        FarmAnimalSpawner.EnsureCreatedRuntime();
        WildEcosystemSpawner.EnsureCreatedRuntime();

        DiegeticBookController.GetOrCreate();
        DiegeticBackpackController.GetOrCreate();
        DiegeticStoryBoardReader.GetOrCreate();

        BiomeAtmosphereAndSurvival.EnsureCreatedRuntime();
        WorldMapUI.EnsureExists();
        AshboundHUDPolish.EnsureCreatedRuntime();
        AshboundPerformanceOptimizer.EnsureCreatedRuntime();
        AshboundSaveSystem.BootstrapOnSceneLoaded();
    }
}
