using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified Modern Dark Slate Glass + Warm Ember Gold UI Styling System for Ashbound (Step H).
/// Procedurally creates clean 9-slice rounded-corner card/pill sprites and styles panels, slots,
/// buttons, sliders, and typography across MainMenu, HUD, Inventory, Build Book, Pause, and Map.
/// </summary>
public static class AshboundUITheme
{
    // Obsidian Survival Palette inspired by Green Hell & Sons of the Forest
    public static readonly Color PanelBackdrop = new Color(0.02f, 0.03f, 0.03f, 0.78f);
    public static readonly Color PanelGlass    = new Color(0.05f, 0.06f, 0.07f, 0.88f);
    public static readonly Color CardGlass     = new Color(0.08f, 0.09f, 0.11f, 0.92f);
    public static readonly Color SlotGlass     = new Color(0.10f, 0.11f, 0.13f, 0.90f);
    public static readonly Color SlotSelected  = new Color(0.18f, 0.15f, 0.10f, 0.96f);

    public static readonly Color EmberGold     = new Color(0.86f, 0.64f, 0.30f, 1.00f);
    public static readonly Color EmberFlame    = new Color(0.76f, 0.38f, 0.16f, 1.00f);
    public static readonly Color FrostCyan     = new Color(0.46f, 0.74f, 0.80f, 1.00f);
    public static readonly Color EmeraldOk     = new Color(0.28f, 0.56f, 0.38f, 1.00f);
    public static readonly Color CrimsonDanger = new Color(0.68f, 0.20f, 0.18f, 1.00f);

    public static readonly Color TextPrimary   = new Color(0.92f, 0.92f, 0.90f, 1.00f);
    public static readonly Color TextMuted     = new Color(0.62f, 0.65f, 0.62f, 1.00f);
    public static readonly Color BorderSubtle  = new Color(0.32f, 0.36f, 0.34f, 0.50f);
    public static readonly Color BorderGold    = new Color(0.68f, 0.56f, 0.34f, 0.65f);

    private static Sprite cachedCardSprite;
    private static Sprite cachedPillSprite;

    public static Sprite GetRoundedCardSprite()
    {
        if (cachedCardSprite == null)
        {
            cachedCardSprite = CreateRoundedSprite(64, 12);
        }
        return cachedCardSprite;
    }

    public static Sprite GetPillSprite()
    {
        if (cachedPillSprite == null)
        {
            cachedPillSprite = CreateRoundedSprite(64, 22);
        }
        return cachedPillSprite;
    }

    public static void StyleTacticalMenuButton(Button btn, Color accentBarColor, Color? bgFill = null)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            img.color = bgFill ?? new Color(0.08f, 0.09f, 0.10f, 0.85f);
        }

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.38f, 1.38f, 1.35f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;

        Outline ol = btn.GetComponent<Outline>();
        if (ol == null) ol = btn.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.28f, 0.31f, 0.30f, 0.45f);
        ol.effectDistance = new Vector2(1f, -1f);

        if (btn.transform.Find("AccentBar") == null)
        {
            GameObject bar = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(btn.transform, false);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(4f, 0f);
            Image bi = bar.GetComponent<Image>();
            bi.color = accentBarColor;
            bi.raycastTarget = false;
        }

        foreach (Text t in btn.GetComponentsInChildren<Text>(true))
        {
            StyleModernText(t, TextPrimary, true);
        }
        if (btn.GetComponent<AshboundUIHoverRelay>() == null) btn.gameObject.AddComponent<AshboundUIHoverRelay>();
    }

    public static void StyleGlassPanel(GameObject go, Color? bgColor = null, Color? borderColor = null, float borderPx = 1.5f)
    {
        if (go == null) return;
        Image img = go.GetComponent<Image>();
        if (img == null) img = go.AddComponent<Image>();
        img.sprite = GetRoundedCardSprite();
        img.type = Image.Type.Sliced;
        img.color = bgColor ?? PanelGlass;

        Outline border = go.GetComponent<Outline>();
        if (border == null) border = go.AddComponent<Outline>();
        border.effectColor = borderColor ?? BorderSubtle;
        border.effectDistance = new Vector2(borderPx, -borderPx);
    }

    public static void StyleGlassSlot(GameObject go, bool selected = false)
    {
        if (go == null) return;
        Image img = go.GetComponent<Image>();
        if (img == null) return;
        img.sprite = GetRoundedCardSprite();
        img.type = Image.Type.Sliced;
        img.color = selected ? SlotSelected : SlotGlass;

        Outline border = go.GetComponent<Outline>();
        if (border == null) border = go.AddComponent<Outline>();
        border.effectColor = selected ? EmberGold : new Color(0.38f, 0.46f, 0.58f, 0.45f);
        border.effectDistance = new Vector2(1.2f, -1.2f);
    }

    public static void StyleModernButton(Button btn, Color fill, Color? borderCol = null, bool pill = false)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = pill ? GetPillSprite() : GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            img.color = fill;
        }

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
        btn.colors = cb;

        Outline ol = btn.GetComponent<Outline>();
        if (ol == null) ol = btn.gameObject.AddComponent<Outline>();
        ol.effectColor = borderCol ?? new Color(1f, 1f, 1f, 0.18f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        foreach (Text t in btn.GetComponentsInChildren<Text>(true))
        {
            StyleModernText(t, TextPrimary, true);
        }
        if (btn.GetComponent<AshboundUIHoverRelay>() == null) btn.gameObject.AddComponent<AshboundUIHoverRelay>();
    }

    public static void StyleModernText(Text t, Color? col = null, bool addShadow = true)
    {
        if (t == null) return;
        if (col.HasValue) t.color = col.Value;
        if (addShadow)
        {
            Shadow sh = t.GetComponent<Shadow>();
            if (sh == null) sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(1f, -1f);
        }
    }

    public static void StyleSlider(Slider slider, Color fillColor)
    {
        if (slider == null) return;
        Image bg = slider.GetComponent<Image>();
        if (bg != null)
        {
            bg.sprite = GetPillSprite();
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.11f, 0.14f, 0.20f, 0.94f);
        }
        if (slider.fillRect != null)
        {
            Image fi = slider.fillRect.GetComponent<Image>();
            if (fi != null)
            {
                fi.sprite = GetPillSprite();
                fi.type = Image.Type.Sliced;
                fi.color = fillColor;
            }
        }
    }

    private static Sprite CreateRoundedSprite(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float r = radius;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (size - 1) * 0.5f) - (size * 0.5f - r));
                float dy = Mathf.Max(0f, Mathf.Abs(y - (size - 1) * 0.5f) - (size * 0.5f - r));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = Mathf.Clamp01((r - dist) * 1.15f);
                // Crisp subtle top & edge bevel sheen for sculpted non-boxy survival card/pill feel
                float topGlow = (y > size - 6 && alpha > 0.5f) ? 1.10f : ((y < 5 && alpha > 0.5f) ? 0.92f : 1.0f);
                pixels[y * size + x] = new Color(topGlow, topGlow, topGlow, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        Vector4 border = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    public static void PlayPanelOpenPop(MonoBehaviour host, Transform target)
    {
        if (host == null || target == null || !host.gameObject.activeInHierarchy) return;
        host.StartCoroutine(PanelPopCoroutine(target));
    }

    private static System.Collections.IEnumerator PanelPopCoroutine(Transform target)
    {
        float duration = 0.18f;
        float elapsed = 0f;
        target.localScale = Vector3.one * 0.90f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Slight 1.02 overshoot curve for silky UI feedback
            float s = t < 0.72f
                ? Mathf.Lerp(0.90f, 1.02f, Mathf.SmoothStep(0f, 1f, t / 0.72f))
                : Mathf.Lerp(1.02f, 1.00f, (t - 0.72f) / 0.28f);
            target.localScale = Vector3.one * s;
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }
}

public class AshboundUIHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private static float lastHoverTime = -999f;
    private Vector3 baseScale = Vector3.one;
    private bool baseCaptured = false;
    private Outline cachedOutline;
    private Color baseOutlineColor = new Color(0.28f, 0.31f, 0.30f, 0.45f);

    private void Awake()
    {
        CaptureBase();
    }

    private void CaptureBase()
    {
        if (baseCaptured) return;
        baseScale = transform.localScale;
        cachedOutline = GetComponent<Outline>();
        if (cachedOutline != null) baseOutlineColor = cachedOutline.effectColor;
        baseCaptured = true;
    }

    private void ApplyFocusVisual(bool focused)
    {
        CaptureBase();
        transform.localScale = focused ? baseScale * 1.035f : baseScale;
        if (cachedOutline != null)
        {
            cachedOutline.effectColor = focused ? AshboundUITheme.EmberGold : baseOutlineColor;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ApplyFocusVisual(true);
        if (Time.unscaledTime - lastHoverTime < 0.055f) return;
        lastHoverTime = Time.unscaledTime;
        AshboundAudioManager.PlayUIHover();
    }

    public void OnPointerExit(PointerEventData eventData) => ApplyFocusVisual(false);

    public void OnSelect(BaseEventData eventData)
    {
        ApplyFocusVisual(true);
        if (Time.unscaledTime - lastHoverTime < 0.055f) return;
        lastHoverTime = Time.unscaledTime;
        AshboundAudioManager.PlayUIHover();
    }

    public void OnDeselect(BaseEventData eventData) => ApplyFocusVisual(false);
}
