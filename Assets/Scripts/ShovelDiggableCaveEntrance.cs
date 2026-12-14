using UnityEngine;

/// <summary>
/// Interactive landslide soil/timber blockage sealing secret caves (e.g. Cave_1B_SmugglerHollow).
/// Players equip a Shovel and either swing [LMB] or press [E] 4 times to excavate the buried tunnel.
/// Works cleanly in PlayMode and supports EditMode visual inspection snapshots.
/// </summary>
public class ShovelDiggableCaveEntrance : MonoBehaviour, IInteractable
{
    public int digsRequired = 4;
    public int currentDigs = 0;
    public bool isCleared = false;

    private GameObject moundVisual;
    private BoxCollider barrierCollider;

    private void Awake()
    {
        EnsureSetup();
    }

    public void EnsureSetup()
    {
        barrierCollider = GetComponent<BoxCollider>();
        if (barrierCollider == null) barrierCollider = gameObject.AddComponent<BoxCollider>();
        barrierCollider.isTrigger = false;
        barrierCollider.center = new Vector3(0f, 1.8f, 0f);
        barrierCollider.size = new Vector3(5.8f, 4.2f, 2.8f);

        if (moundVisual == null)
        {
            Transform existing = transform.Find("DiggableSoilMound_Visual");
            if (existing != null) moundVisual = existing.gameObject;
        }

        if (moundVisual == null)
        {
            GameObject root = new GameObject("DiggableSoilMound_Visual");
            root.transform.SetParent(transform, false);
            moundVisual = root;

            GameObject pref = AshboundAssetRegistry.GetPrefab("Dig_SoilMound_3D");
            if (pref != null)
            {
                GameObject m1 = Instantiate(pref, root.transform);
                m1.name = "SoilLayer_Main";
                m1.transform.localPosition = Vector3.zero;
                m1.transform.localScale = new Vector3(1.28f, 1.45f, 1.15f);
                StripColliders(m1);

                GameObject m2 = Instantiate(pref, root.transform);
                m2.name = "SoilLayer_Upper";
                m2.transform.localPosition = new Vector3(0f, 0.95f, 0.25f);
                m2.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
                m2.transform.localScale = new Vector3(1.12f, 1.15f, 1.0f);
                StripColliders(m2);
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(root.transform, false);
                fallback.transform.localPosition = new Vector3(0f, 1.3f, 0f);
                fallback.transform.localScale = new Vector3(4.4f, 2.8f, 2.2f);
                StripColliders(fallback);
                fallback.GetComponent<Renderer>().material.color = new Color(0.28f, 0.19f, 0.12f);
            }
        }
    }

    private static void StripColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }

    public string GetInteractionPrompt()
    {
        if (isCleared) return "";
        bool hasShovel = CheckPlayerHasShovel(null);
        return hasShovel ? $"[LMB / E] Dig Buried Cave Entrance ({currentDigs}/{digsRequired})" : "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isCleared) return;
        if (!CheckPlayerHasShovel(interactor))
        {
            UIManager.Instance?.ShowTemporaryPrompt("You need a Shovel equipped or in your pack to dig out this landslide!", 2.5f);
            return;
        }
        AdvanceDig(interactor != null ? interactor.transform.position : transform.position);
    }

    public void OnShovelStrike(Vector3 attackerPos)
    {
        if (isCleared) return;
        AdvanceDig(attackerPos);
    }

    public void AdvanceDig(Vector3 diggerPos)
    {
        if (isCleared) return;
        EnsureSetup();
        ItemData active = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        bool hasIronShovel = active != null && active.itemId != null && active.itemId.ToLowerInvariant().Contains("iron_shovel");
        currentDigs = Mathf.Min(digsRequired, currentDigs + (hasIronShovel ? 2 : 1));

        Vector3 splashPos = transform.position + Vector3.up * 1.1f;
        Vector3 outDir = (diggerPos - transform.position);
        outDir.y = 0.55f;
        if (Application.isPlaying)
        {
            AshboundVfxAndAnim.SpawnImpactBurst(
                splashPos, outDir.normalized,
                new Color(0.28f, 0.19f, 0.12f), new Color(0.42f, 0.34f, 0.24f),
                14, 3.6f, 0.09f);
        }

        float remainRatio = Mathf.Clamp01(1f - (currentDigs / (float)digsRequired));
        if (moundVisual != null)
        {
            if (currentDigs >= digsRequired)
            {
                moundVisual.SetActive(false);
            }
            else
            {
                moundVisual.transform.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, remainRatio), Mathf.Lerp(0.22f, 1f, remainRatio), 1f);
                moundVisual.transform.localPosition = new Vector3(0f, -0.45f * (1f - remainRatio), 0f);
            }
        }

        if (currentDigs >= digsRequired)
        {
            isCleared = true;
            if (barrierCollider != null) barrierCollider.enabled = false;
            UIManager.Instance?.ShowTemporaryPrompt("Secret Smuggler Cave Excavated! Walk inside to explore.", 3.5f);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt($"Digging through collapsed earth... ({currentDigs}/{digsRequired})", 1.6f);
        }
    }

    private static bool CheckPlayerHasShovel(GameObject interactor)
    {
        PlayerCombat pc = interactor != null ? interactor.GetComponentInChildren<PlayerCombat>(true) : FindAnyObjectByType<PlayerCombat>();
        if (pc != null && pc.HasShovelEquipped()) return true;
        if (Inventory.Instance != null)
        {
            ItemData sh = AshboundAssetRegistry.GetItem("shovel");
            if (sh != null && Inventory.Instance.GetItemCount(sh) > 0) return true;
        }
        return false;
    }

    public void RestoreSavedDigs(int digs, bool cleared)
    {
        EnsureSetup();
        currentDigs = Mathf.Clamp(digs, 0, digsRequired);
        isCleared = cleared || currentDigs >= digsRequired;
        if (isCleared)
        {
            if (moundVisual != null) moundVisual.SetActive(false);
            if (barrierCollider != null) barrierCollider.enabled = false;
        }
        else if (moundVisual != null && currentDigs > 0)
        {
            float remainRatio = Mathf.Clamp01(1f - (currentDigs / (float)digsRequired));
            moundVisual.transform.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, remainRatio), Mathf.Lerp(0.22f, 1f, remainRatio), 1f);
            moundVisual.transform.localPosition = new Vector3(0f, -0.45f * (1f - remainRatio), 0f);
        }
    }
}
