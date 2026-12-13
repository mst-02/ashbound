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
    private readonly List<GameObject> nightMonsterParts = new List<GameObject>();
    private Vector3 originalLocalScale = Vector3.one;
    private bool scaleCached = false;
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
            ApplyNightMonsterFeatures(true);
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
            ApplyNightMonsterFeatures(false);
        }
    }

    private void ApplyNightMonsterFeatures(bool active)
    {
        if (!scaleCached)
        {
            originalLocalScale = transform.localScale;
            scaleCached = true;
        }
        transform.localScale = active ? originalLocalScale * 1.18f : originalLocalScale;

        if (active && nightMonsterParts.Count == 0)
        {
            Transform vm = transform.Find("VisualModel") ?? transform;
            Transform head = vm.Find("Head") ?? vm.Find("HeadPivot") ?? vm;
            Transform body = vm.Find("Body") ?? vm.Find("Torso") ?? vm;

            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material hornMat = new Material(urp) { color = new Color(0.10f, 0.06f, 0.08f) };
            hornMat.EnableKeyword("_EMISSION");
            if (hornMat.HasProperty("_EmissionColor")) hornMat.SetColor("_EmissionColor", new Color(0.32f, 0.02f, 0.04f));
            runtimeMutatedMaterials.Add(hornMat);

            Material eyeGlowMat = new Material(urp) { color = new Color(1.0f, 0.08f, 0.08f) };
            eyeGlowMat.EnableKeyword("_EMISSION");
            if (eyeGlowMat.HasProperty("_EmissionColor")) eyeGlowMat.SetColor("_EmissionColor", new Color(1.8f, 0.12f, 0.12f));
            runtimeMutatedMaterials.Add(eyeGlowMat);

            // Glowing crimson monster eyes on head
            Bounds hb = new Bounds(Vector3.zero, Vector3.one * 0.25f);
            Renderer hr = head.GetComponent<Renderer>();
            if (hr != null) hb = new Bounds(Vector3.zero, head.InverseTransformVector(hr.bounds.size));

            void SpawnHorn(string name, Transform p, Vector3 localPos, Vector3 rot, Vector3 scale, Material mat)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(p, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(rot);
                go.transform.localScale = scale;
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
                Renderer gr = go.GetComponent<Renderer>();
                if (gr != null) gr.sharedMaterial = mat;
                nightMonsterParts.Add(go);
            }

            float hz = Mathf.Clamp(Mathf.Abs(hb.extents.z), 0.12f, 0.36f);
            float hx = Mathf.Clamp(Mathf.Abs(hb.extents.x), 0.08f, 0.22f);
            float hy = Mathf.Clamp(Mathf.Abs(hb.extents.y), 0.08f, 0.24f);

            SpawnHorn("NightHorn_L", head, new Vector3(-hx * 0.72f, hy * 0.95f, -hz * 0.1f), new Vector3(-22f, 0f, 24f), new Vector3(0.055f, 0.24f, 0.055f), hornMat);
            SpawnHorn("NightHorn_R", head, new Vector3(hx * 0.72f, hy * 0.95f, -hz * 0.1f), new Vector3(-22f, 0f, -24f), new Vector3(0.055f, 0.24f, 0.055f), hornMat);

            if (head.Find("EyeL") == null && vm.Find("EyeL") == null)
            {
                SpawnHorn("NightEyeGlow_L", head, new Vector3(-hx * 0.58f, hy * 0.20f, hz * 0.85f), Vector3.zero, Vector3.one * 0.055f, eyeGlowMat);
                SpawnHorn("NightEyeGlow_R", head, new Vector3(hx * 0.58f, hy * 0.20f, hz * 0.85f), Vector3.zero, Vector3.one * 0.055f, eyeGlowMat);
            }

            // Jagged cursed dorsal spines down the back
            for (int s = 0; s < 3; s++)
            {
                float zOff = 0.22f - s * 0.24f;
                SpawnHorn($"NightSpine_{s}", body, new Vector3(0f, 0.34f, zOff), new Vector3(-28f, 0f, 0f), new Vector3(0.05f, 0.20f - s * 0.02f, 0.09f), hornMat);
            }
        }

        for (int i = 0; i < nightMonsterParts.Count; i++)
        {
            if (nightMonsterParts[i] != null) nightMonsterParts[i].SetActive(active);
        }
    }

    public ItemData GetCurrentMeatDropItem()
    {
        MeatState state = isNightMutated ? MeatState.Corrupted : MeatState.Raw;
        return MeatDataHelper.GetMeatItem(species, state);
    }
}
