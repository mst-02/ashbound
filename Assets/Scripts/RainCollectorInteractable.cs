using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rain Collector: passively gathers fresh drinking water (faster at night/dew),
/// displays rising water level, and quenches player thirst on [E].
/// </summary>
public class RainCollectorInteractable : MonoBehaviour, IInteractable
{
    public static readonly List<RainCollectorInteractable> AllCollectors = new List<RainCollectorInteractable>();

    public int waterCharges = 1;
    public int maxCharges = 5;
    public float fillIntervalSeconds = 22f;

    private float fillTimer = 0f;
    private Transform waterDisc;

    private void OnEnable()
    {
        if (!AllCollectors.Contains(this)) AllCollectors.Add(this);
    }

    private void OnDisable()
    {
        AllCollectors.Remove(this);
    }

    public float CurrentFillTimer => fillTimer;

    public void RestoreSavedState(int savedCharges, float savedFillTimer)
    {
        waterCharges = Mathf.Clamp(savedCharges, 0, maxCharges);
        fillTimer = Mathf.Max(0f, savedFillTimer);
        UpdateWaterVisual();
    }

    private void Awake()
    {
        waterDisc = transform.Find("RainWaterLevel") ?? transform.Find("VisualModel/RainWaterLevel");
        UpdateWaterVisual();
    }

    private void Update()
    {
        if (waterCharges >= maxCharges) return;
        float speedMult = 1f;
        if (WeatherManager.IsRaining)
            speedMult = 3.5f;
        else if (DayNightCycle.Instance != null && !DayNightCycle.Instance.isDaytime)
            speedMult = 1.4f;
        fillTimer += Time.deltaTime * speedMult;
        if (fillTimer >= fillIntervalSeconds)
        {
            fillTimer = 0f;
            waterCharges = Mathf.Min(maxCharges, waterCharges + 1);
            UpdateWaterVisual();
        }
    }

    private void UpdateWaterVisual()
    {
        if (waterDisc == null) waterDisc = transform.Find("RainWaterLevel") ?? transform.Find("VisualModel/RainWaterLevel");
        if (waterDisc == null) return;
        waterDisc.gameObject.SetActive(waterCharges > 0);
        if (waterCharges > 0)
        {
            float t = (float)waterCharges / maxCharges;
            waterDisc.localPosition = new Vector3(0f, Mathf.Lerp(0.30f, 0.78f, t), 0f);
        }
    }

    public string GetInteractionPrompt()
    {
        return waterCharges > 0
            ? $"💧 [E] Drink Fresh Water ({waterCharges}/{maxCharges})"
            : $"💧 Rain Collector (Filling {(int)((fillTimer / fillIntervalSeconds) * 100f)}%)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (waterCharges <= 0)
        {
            UIManager.Instance?.ShowTemporaryPrompt("💧 Collector is empty — wait for fresh dew/rain to accumulate.", 2.0f);
            return;
        }
        PlayerStats ps = interactor != null ? interactor.GetComponentInParent<PlayerStats>() : PlayerStats.LocalPlayer;
        if (ps != null)
        {
            ps.RestoreThirst(38f);
            ps.Heal(6f);
        }
        waterCharges--;
        UpdateWaterVisual();
        UIManager.Instance?.ShowTemporaryPrompt($"💧 Drank fresh water (+38 Thirst)! ({waterCharges}/{maxCharges} left)", 2.0f);
    }
}
