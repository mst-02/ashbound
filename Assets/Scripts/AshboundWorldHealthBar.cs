using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Clean, lightweight floating World-Space Health Bars for all Wildlife, Livestock, Predators & Monsters.
/// Displays crisp HP bars overhead when creatures are damaged or targeted close by (< 15m), fading cleanly out of combat.
/// </summary>
public class AshboundWorldHealthBarManager : MonoBehaviour
{
    public static AshboundWorldHealthBarManager Instance { get; private set; }

    private struct TrackedTarget
    {
        public Transform tr;
        public string label;
        public float hp;
        public float maxHp;
        public float heightOffset;
        public bool hostile;
        public bool recentlyDamaged;
    }

    private class BarSlot
    {
        public GameObject root;
        public RectTransform rect;
        public Image fillImg;
        public Text nameText;
    }

    private const int MaxVisibleBars = 14;
    private readonly List<TrackedTarget> activeTargets = new List<TrackedTarget>();
    private readonly List<BarSlot> pool = new List<BarSlot>();
    private Canvas barCanvas;
    private Font uiFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null) return;
        var existing = FindAnyObjectByType<AshboundWorldHealthBarManager>();
        if (existing != null) { Instance = existing; return; }
        GameObject go = new GameObject("AshboundWorldHealthBars");
        go.AddComponent<AshboundWorldHealthBarManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildPool();
    }

    private void BuildPool()
    {
        GameObject canvasObj = new GameObject("CreatureHealthBar_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        barCanvas = canvasObj.GetComponent<Canvas>();
        barCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        barCanvas.sortingOrder = 4;

        CanvasScaler cs = canvasObj.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 12);

        for (int i = 0; i < MaxVisibleBars; i++)
        {
            GameObject bg = new GameObject($"Bar_{i}", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = bg.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(88f, 10f);
            Image bgImg = bg.GetComponent<Image>();
            bgImg.color = new Color(0.06f, 0.07f, 0.09f, 0.85f);
            bgImg.raycastTarget = false;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bg.transform, false);
            RectTransform frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = new Vector2(1.5f, 1.5f);
            frt.offsetMax = new Vector2(-1.5f, -1.5f);
            Image fImg = fillGo.GetComponent<Image>();
            fImg.color = new Color(0.86f, 0.24f, 0.20f, 0.96f);
            fImg.raycastTarget = false;

            GameObject lblGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(bg.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchoredPosition = new Vector2(0f, 12f);
            lrt.sizeDelta = new Vector2(150f, 18f);
            Text txt = lblGo.GetComponent<Text>();
            txt.font = uiFont;
            txt.fontSize = 11;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.95f, 0.95f, 0.92f, 0.96f);
            txt.raycastTarget = false;
            Shadow sh = lblGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);

            bg.SetActive(false);
            pool.Add(new BarSlot { root = bg, rect = rt, fillImg = fImg, nameText = txt });
        }
    }

    private void LateUpdate()
    {
        if (pool.Count == 0) return;
        Camera cam = Camera.main;
        if (cam == null || PlayerMovement.IsGameplayInputBlocked)
        {
            HideAll();
            return;
        }

        Vector3 camPos = cam.transform.position;
        Vector3 camFwd = cam.transform.forward;
        activeTargets.Clear();

        void TryAdd(Transform tr, string label, float hp, float maxHp, float yOff, bool hostile)
        {
            if (tr == null || maxHp <= 0f || hp <= 0f) return;
            Vector3 aimPoint = tr.position + Vector3.up * (yOff * 0.5f);
            float d = Vector3.Distance(camPos, aimPoint);
            if (d > 24f) return;
            bool damaged = hp < maxHp - 0.1f;
            bool closelyAimed = d <= 12f && Vector3.Dot((aimPoint - camPos).normalized, camFwd) > 0.85f;
            if (!damaged && !closelyAimed) return;
            activeTargets.Add(new TrackedTarget
            {
                tr = tr,
                label = label,
                hp = hp,
                maxHp = maxHp,
                heightOffset = yOff,
                hostile = hostile,
                recentlyDamaged = damaged
            });
        }

        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            var p = WildPredatorAI.AllPredators[i];
            if (p != null && !p.isDead) TryAdd(p.transform, p.species.ToString(), p.currentHealth, p.maxHealth, 1.85f, true);
        }
        for (int i = 0; i < BiomeHazardCreatureAI.AllBiomeCreatures.Count; i++)
        {
            var bc = BiomeHazardCreatureAI.AllBiomeCreatures[i];
            if (bc != null && !bc.isDead) TryAdd(bc.transform, bc.kind.ToString(), bc.currentHealth, bc.maxHealth, 1.85f, true);
        }
        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            var a = FarmAnimalAI.AllLivestock[i];
            if (a != null && !a.isDead) TryAdd(a.transform, a.species.ToString(), a.maxHits - a.currentHits, a.maxHits, 1.75f, false);
        }
        for (int i = 0; i < ChickenAI.AllChickens.Count; i++)
        {
            var c = ChickenAI.AllChickens[i];
            if (c != null && !c.isDead) TryAdd(c.transform, c.chickenName, c.maxHits - c.currentHits, c.maxHits, 1.15f, false);
        }
        for (int i = 0; i < BiomeBirdAI.AllBirds.Count; i++)
        {
            var b = BiomeBirdAI.AllBirds[i];
            if (b != null && !b.isDead) TryAdd(b.transform, b.species.ToString(), b.maxHits - b.currentHits, b.maxHits, 0.9f, false);
        }
        for (int i = 0; i < MissingBiomeCreatureAI.AllMissingWildlife.Count; i++)
        {
            var m = MissingBiomeCreatureAI.AllMissingWildlife[i];
            if (m != null && !m.isDead) TryAdd(m.transform, m.kind.ToString(), m.currentHealth, m.maxHealth, 1.35f, m.kind == MissingWildlifeKind.MagmaLizard);
        }
        for (int i = 0; i < CaveMonsterAI.AllCaveMonsters.Count; i++)
        {
            var cm = CaveMonsterAI.AllCaveMonsters[i];
            if (cm != null && !cm.isDead) TryAdd(cm.transform, cm.monsterTitle, cm.currentHealth, cm.maxHealth, 1.95f, true);
        }
        for (int i = 0; i < MonsterAI.AllMonsters.Count; i++)
        {
            var m = MonsterAI.AllMonsters[i];
            if (m != null && m.currentHealth > 0f) TryAdd(m.transform, m.gameObject.name.Replace("(Clone)", ""), m.currentHealth, m.maxHealth, 1.95f, true);
        }

        int used = 0;
        for (int i = 0; i < activeTargets.Count && used < pool.Count; i++)
        {
            TrackedTarget t = activeTargets[i];
            Vector3 worldHead = t.tr.position + Vector3.up * t.heightOffset;
            Vector3 sp = cam.WorldToScreenPoint(worldHead);
            if (sp.z <= 0.1f) continue;

            BarSlot slot = pool[used++];
            if (!slot.root.activeSelf) slot.root.SetActive(true);
            slot.rect.position = new Vector3(sp.x, sp.y, 0f);
            float ratio = Mathf.Clamp01(t.hp / Mathf.Max(0.01f, t.maxHp));
            slot.fillImg.rectTransform.anchorMax = new Vector2(ratio, 1f);
            slot.fillImg.color = t.hostile
                ? new Color(0.90f, 0.22f, 0.18f, 0.96f)
                : new Color(0.32f, 0.80f, 0.42f, 0.96f);
            slot.nameText.text = $"{t.label} ({Mathf.CeilToInt(t.hp)}/{Mathf.CeilToInt(t.maxHp)})";
        }

        for (int i = used; i < pool.Count; i++)
        {
            if (pool[i].root.activeSelf) pool[i].root.SetActive(false);
        }
    }

    private void HideAll()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i].root.activeSelf) pool[i].root.SetActive(false);
        }
    }
}
