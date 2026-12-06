using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared night-mutation controller for all island animals (Chickens, Fish, Cows, Sheep, Pigs, Birds).
/// - Daytime: calm natural appearance, yields clean species-specific raw meat.
/// - Nighttime (moon rise): shifts visuals to cursed dark/crimson glow, flags animal as night-mutated,
///   and causes kills to drop the Corrupted/Poisoned variant of that animal's own meat species.
/// </summary>
public class NightMutationController : MonoBehaviour
{
    public MeatSpecies species = MeatSpecies.Poultry;
    public bool isNightMutated = false;

    [Header("Visual Mutation Tuning")]
    public Color mutatedBodyTint = new Color(0.14f, 0.12f, 0.17f, 1f);
    public Color mutatedEmissionColor = new Color(0.10f, 0.02f, 0.03f, 1f);
    public Color mutatedEyeGlowColor = new Color(0.95f, 0.12f, 0.12f, 1f);

    private readonly List<Renderer> cachedRenderers = new List<Renderer>();
    private readonly List<Material[]> originalSharedMaterials = new List<Material[]>();
    private readonly List<Material> runtimeMutatedMaterials = new List<Material>();
    private bool visualsCached = false;

    void Awake()
    {
        CacheOriginalMaterials();
    }

    void OnEnable()
    {
        DayNightCycle.OnPhaseChanged += HandlePhaseChanged;
        SyncWithCurrentCycle();
    }

    void OnDisable()
    {
        DayNightCycle.OnPhaseChanged -= HandlePhaseChanged;
    }

    void OnDestroy()
    {
        for (int i = 0; i < runtimeMutatedMaterials.Count; i++)
        {
            if (runtimeMutatedMaterials[i] != null) Destroy(runtimeMutatedMaterials[i]);
        }
        runtimeMutatedMaterials.Clear();
    }

    public void SyncWithCurrentCycle()
    {
        if (DayNightCycle.Instance == null)
        {
            SetMutated(false);
            return;
        }
        bool night = !DayNightCycle.Instance.isDaytime;
        SetMutated(night);
    }

    private void HandlePhaseChanged(TimePhase phase)
    {
        bool night = phase == TimePhase.DarkNight || phase == TimePhase.Sunrise;
        SetMutated(night);
    }

    private void CacheOriginalMaterials()
    {
        if (visualsCached) return;
        cachedRenderers.Clear();
        originalSharedMaterials.Clear();

        Renderer[] rends = GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            if (r == null) continue;
            cachedRenderers.Add(r);
            originalSharedMaterials.Add(r.sharedMaterials);
        }
        visualsCached = true;
    }

    public void SetMutated(bool mutated)
    {
        if (isNightMutated == mutated && visualsCached) return;
        isNightMutated = mutated;
        CacheOriginalMaterials();

        if (mutated)
        {
            for (int i = 0; i < cachedRenderers.Count; i++)
            {
                var r = cachedRenderers[i];
                if (r == null) continue;

                bool isEye = r.gameObject.name.IndexOf("Eye", System.StringComparison.OrdinalIgnoreCase) >= 0;
                var orig = originalSharedMaterials[i];
                var darkMats = new Material[orig.Length];
                for (int m = 0; m < orig.Length; m++)
                {
                    Material src = orig[m];
                    Material clone = src != null
                        ? new Material(src)
                        : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

                    if (isEye)
                    {
                        if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", mutatedEyeGlowColor);
                        else clone.color = mutatedEyeGlowColor;
                        clone.EnableKeyword("_EMISSION");
                        if (clone.HasProperty("_EmissionColor")) clone.SetColor("_EmissionColor", mutatedEyeGlowColor * 1.4f);
                    }
                    else
                    {
                        Color srcCol = clone.HasProperty("_BaseColor") ? clone.GetColor("_BaseColor") : clone.color;
                        Color corrupted = Color.Lerp(srcCol, mutatedBodyTint, 0.72f);
                        if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", corrupted);
                        else clone.color = corrupted;

                        clone.DisableKeyword("_EMISSION");
                        if (clone.HasProperty("_EmissionColor")) clone.SetColor("_EmissionColor", Color.black);
                    }

                    runtimeMutatedMaterials.Add(clone);
                    darkMats[m] = clone;
                }
                r.sharedMaterials = darkMats;
            }
        }
        else
        {
            for (int i = 0; i < cachedRenderers.Count; i++)
            {
                if (cachedRenderers[i] != null && i < originalSharedMaterials.Count)
                {
                    cachedRenderers[i].sharedMaterials = originalSharedMaterials[i];
                }
            }
        }
    }

    public ItemData GetCurrentMeatDropItem()
    {
        MeatState state = isNightMutated ? MeatState.Corrupted : MeatState.Raw;
        return MeatDataHelper.GetMeatItem(species, state);
    }
}
