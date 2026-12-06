using System.Collections.Generic;
using UnityEngine;

public enum CaveRuneKind
{
    Flame = 0,
    Frost = 1,
    Sun = 2
}

/// <summary>
/// Puzzle pillar inside Cave #3 (Arctic Rune Vault).
/// Players activate the 3 Rune Pillars in sequence: Flame -> Frost -> Sun to unlock Lighter #3 & Ship Core #3.
/// </summary>
public class CaveRunePillar : MonoBehaviour, IInteractable
{
    public CaveRuneKind runeKind = CaveRuneKind.Flame;
    public CaveRunePuzzleGate linkedGate;
    public Renderer crystalRenderer;
    public Light crystalLight;
    public bool isActivated = false;

    public Color ActiveColor => runeKind switch
    {
        CaveRuneKind.Flame => new Color(1.0f, 0.46f, 0.10f),
        CaveRuneKind.Frost => new Color(0.22f, 0.85f, 1.0f),
        CaveRuneKind.Sun => new Color(1.0f, 0.86f, 0.22f),
        _ => Color.white
    };

    private void Start()
    {
        RefreshVisual();
    }

    public void ResetState()
    {
        isActivated = false;
        RefreshVisual();
    }

    public void ActivateSuccess()
    {
        isActivated = true;
        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (crystalRenderer != null)
        {
            crystalRenderer.material.color = isActivated ? ActiveColor : new Color(0.28f, 0.30f, 0.36f);
        }
        if (crystalLight != null)
        {
            crystalLight.color = ActiveColor;
            crystalLight.intensity = isActivated ? 3.2f : 0.4f;
        }
    }

    public string GetInteractionPrompt()
    {
        if (isActivated) return $"✨ {runeKind} Rune Awakened";
        return $"🪨 [E] Kindle {runeKind} Rune Pillar";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isActivated || linkedGate == null) return;
        linkedGate.TryActivatePillar(this);
    }
}

/// <summary>
/// Ancient Rune Vault Door guarding Sailor's Lighter #3 and Cryo Ship Core #3 in Cave #3.
/// Unlocks smoothly once the 3 cavern Rune Pillars are activated in the clue sequence.
/// </summary>
public class CaveRunePuzzleGate : MonoBehaviour, IInteractable
{
    public readonly List<CaveRunePillar> pillars = new List<CaveRunePillar>();
    public bool isUnlocked = false;
    public Vector3 closedLocalPos;
    public Vector3 openLocalPos;

    private int nextRequiredIndex = 0; // 0 = Flame, 1 = Frost, 2 = Sun
    private Collider doorCollider;

    private void Awake()
    {
        closedLocalPos = transform.localPosition;
        openLocalPos = closedLocalPos + Vector3.up * 4.2f;
        doorCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (!isUnlocked) return;
        if (Vector3.Distance(transform.localPosition, openLocalPos) > 0.02f)
        {
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, openLocalPos, 3.2f * Time.deltaTime);
        }
    }

    public void TryActivatePillar(CaveRunePillar pillar)
    {
        if (isUnlocked || pillar == null) return;

        if ((int)pillar.runeKind == nextRequiredIndex)
        {
            pillar.ActivateSuccess();
            nextRequiredIndex++;

            if (nextRequiredIndex >= 3)
            {
                isUnlocked = true;
                if (doorCollider != null) doorCollider.enabled = false;
                UIManager.Instance?.ShowTemporaryPrompt("✨ The Ancient Vault Seal shatters! Claim Lighter #3 & Ship Core #3 inside!", 4.5f);
            }
            else
            {
                UIManager.Instance?.ShowTemporaryPrompt($"✨ {pillar.runeKind} Rune lit! ({nextRequiredIndex}/3)", 2.2f);
            }
        }
        else
        {
            // Reset sequence cleanly
            nextRequiredIndex = 0;
            for (int i = 0; i < pillars.Count; i++)
            {
                if (pillars[i] != null) pillars[i].ResetState();
            }
            UIManager.Instance?.ShowTemporaryPrompt("⚠️ Wrong Rune sequence! Inscription reads: Flame -> Frost -> Sun.", 3.2f);
        }
    }

    public string GetInteractionPrompt()
    {
        if (isUnlocked) return "";
        return $"🗝️ [E] Read Ancient Vault Seal ({nextRequiredIndex}/3 Runes Active)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isUnlocked) return;
        UIManager.Instance?.ShowTemporaryPrompt(
            "🗝️ Vault Seal: 'First kindle the Flame (Orange), temper it in Frost (Cyan), then awaken the Sun (Gold)!' (Find all 3 pillars inside this cavern.)",
            5.0f);
    }
}
