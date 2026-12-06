using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attached to a Feeding Trough structure to detect closed player-built Fence/Gate/Wall pens
/// and manage animal feed rations for Chickens (egg laying) and Livestock (breeding/shearing).
/// </summary>
public class FarmEnclosure : MonoBehaviour, IInteractable
{
    public static readonly List<FarmEnclosure> AllPens = new List<FarmEnclosure>();

    private const int RadialSectors = 16;
    private const float MaxPenRadius = 15f;

    [Header("Enclosure State (Read Only)")]
    public bool isClosedPen = false;
    public int perimeterSegmentCount = 0;
    public float estimatedRadius = 0f;

    [Header("Feeding Trough")]
    public int currentFeed = 0;
    public int maxFeed = 12;

    private readonly float[] sectorDistances = new float[RadialSectors];
    private BuildableStructure buildable;
    private Transform feedFillVisual;
    private float nextReevaluateTime = 0f;

    public bool IsStructureCompleted
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }
    public bool IsFed => isClosedPen && IsStructureCompleted && currentFeed > 0;

    private void OnEnable()
    {
        if (!AllPens.Contains(this)) AllPens.Add(this);
        buildable = GetComponent<BuildableStructure>();
        if (feedFillVisual == null)
        {
            Transform found = transform.Find("FeedFill");
            if (found != null) feedFillVisual = found;
        }
        UpdateFeedVisual();
        EvaluatePenClosure();
    }

    private void OnDisable()
    {
        AllPens.Remove(this);
    }

    private void Update()
    {
        if (!IsStructureCompleted) return;
        if (Time.time >= nextReevaluateTime)
        {
            nextReevaluateTime = Time.time + 2.5f;
            EvaluatePenClosure();
        }
    }

    public static void NotifyStructureChanged()
    {
        for (int i = AllPens.Count - 1; i >= 0; i--)
        {
            if (AllPens[i] != null) AllPens[i].EvaluatePenClosure();
        }
    }

    public static FarmEnclosure FindFedEnclosedPenContaining(Vector3 worldPos)
    {
        for (int i = 0; i < AllPens.Count; i++)
        {
            FarmEnclosure pen = AllPens[i];
            if (pen != null && pen.IsFed && pen.ContainsPoint(worldPos))
            {
                return pen;
            }
        }
        return null;
    }

    public static FarmEnclosure FindEnclosedPenContaining(Vector3 worldPos)
    {
        for (int i = 0; i < AllPens.Count; i++)
        {
            FarmEnclosure pen = AllPens[i];
            if (pen != null && pen.isClosedPen && pen.IsStructureCompleted && pen.ContainsPoint(worldPos))
            {
                return pen;
            }
        }
        return null;
    }

    public void EvaluatePenClosure()
    {
        if (!IsStructureCompleted)
        {
            isClosedPen = false;
            perimeterSegmentCount = 0;
            estimatedRadius = 0f;
            return;
        }

        Vector3 origin = transform.position + Vector3.up * 0.6f;
        int closedSectors = 0;
        float radiusSum = 0f;
        HashSet<int> distinctFenceIds = new HashSet<int>();

        for (int s = 0; s < RadialSectors; s++)
        {
            float angleRad = (s / (float)RadialSectors) * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.45f, dir, MaxPenRadius, ~0, QueryTriggerInteraction.Collide);
            float closestDist = float.MaxValue;
            GameObject closestWallObj = null;

            for (int h = 0; h < hits.Length; h++)
            {
                Collider col = hits[h].collider;
                if (col == null || col.transform.root == transform.root) continue;

                if (IsClosedPerimeterCollider(col, out GameObject ownerObj))
                {
                    float d = hits[h].distance > 0.01f ? hits[h].distance : Vector3.Distance(origin, col.ClosestPoint(origin));
                    if (d < closestDist)
                    {
                        closestDist = d;
                        closestWallObj = ownerObj;
                    }
                }
            }

            if (closestWallObj != null && closestDist <= MaxPenRadius)
            {
                sectorDistances[s] = Mathf.Max(1.8f, closestDist);
                closedSectors++;
                radiusSum += sectorDistances[s];
                distinctFenceIds.Add(closestWallObj.GetInstanceID());
            }
            else
            {
                sectorDistances[s] = 0f;
            }
        }

        perimeterSegmentCount = distinctFenceIds.Count;
        isClosedPen = (closedSectors == RadialSectors) && (distinctFenceIds.Count >= 4);
        estimatedRadius = closedSectors > 0 ? Mathf.Clamp(radiusSum / closedSectors, 2f, MaxPenRadius) : 0f;
    }

    private static bool IsClosedPerimeterCollider(Collider col, out GameObject ownerObj)
    {
        ownerObj = null;

        FarmGate gate = col.GetComponentInParent<FarmGate>();
        if (gate != null)
        {
            if (gate.isOpen) return false;
            BuildableStructure gateBs = gate.GetComponent<BuildableStructure>();
            if (gateBs != null && !gateBs.isCompleted) return false;
            ownerObj = gate.gameObject;
            return true;
        }

        BuildableStructure bs = col.GetComponentInParent<BuildableStructure>();
        if (bs == null || !bs.isCompleted) return false;

        string idOrName = "";
        if (bs.buildData != null)
        {
            idOrName += (bs.buildData.buildableId ?? "") + " " + (bs.buildData.buildableName ?? "");
        }
        idOrName += " " + bs.gameObject.name;
        string lower = idOrName.ToLowerInvariant();

        if (lower.Contains("fence") || lower.Contains("wall") || lower.Contains("door") || lower.Contains("gate"))
        {
            ownerObj = bs.gameObject;
            return true;
        }
        return false;
    }

    public bool ContainsPoint(Vector3 worldPos)
    {
        if (!isClosedPen || !IsStructureCompleted) return false;

        Vector2 delta = new Vector2(worldPos.x - transform.position.x, worldPos.z - transform.position.z);
        float dist = delta.magnitude;
        if (dist > MaxPenRadius) return false;
        if (dist <= 1.5f) return true;

        float angle = Mathf.Atan2(delta.y, delta.x);
        if (angle < 0f) angle += Mathf.PI * 2f;

        float sectorFloat = (angle / (Mathf.PI * 2f)) * RadialSectors;
        int idx0 = Mathf.FloorToInt(sectorFloat) % RadialSectors;
        int idx1 = (idx0 + 1) % RadialSectors;
        float t = sectorFloat - Mathf.Floor(sectorFloat);

        float boundaryDist = Mathf.Lerp(sectorDistances[idx0], sectorDistances[idx1], t);
        return dist <= boundaryDist + 0.35f;
    }

    public bool ConsumeFeed(int amount = 1)
    {
        if (currentFeed < amount) return false;
        currentFeed -= amount;
        UpdateFeedVisual();
        return true;
    }

    public string GetInteractionPrompt()
    {
        if (!IsStructureCompleted) return "";

        string penStatus = isClosedPen
            ? $"Closed Pen ({perimeterSegmentCount} walls)"
            : "Open Pen — enclose with Fences & closed Gate";
        return $"🥣 [E] Add Feed ({currentFeed}/{maxFeed}) | {penStatus}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsStructureCompleted) return;
        EvaluatePenClosure();

        if (currentFeed >= maxFeed)
        {
            UIManager.Instance?.ShowTemporaryPrompt($"🥣 Feeding Trough is full ({currentFeed}/{maxFeed})!", 1.8f);
            return;
        }

        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        // Accept plant feed from Hotbar first, then Inventory
        (string itemId, int feedValue)[] validFeeds = new[]
        {
            ("apple", 3),
            ("wild_berries", 2),
            ("leaves", 1)
        };

        for (int i = 0; i < validFeeds.Length; i++)
        {
            ItemData item = AshboundAssetRegistry.GetItem(validFeeds[i].itemId);
            if (item == null) continue;
            if (inv.GetTotalItemCount(item) > 0 && inv.RemoveFromTotalInventory(item, 1) > 0)
            {
                currentFeed = Mathf.Min(maxFeed, currentFeed + validFeeds[i].feedValue);
                UpdateFeedVisual();
                UIManager.Instance?.ShowTemporaryPrompt(
                    $"🥣 Added {item.itemName} (+{validFeeds[i].feedValue} Feed -> {currentFeed}/{maxFeed})" +
                    (isClosedPen ? " | Pen Ready!" : " | Finish Fences to close pen!"),
                    2.4f);
                return;
            }
        }

        UIManager.Instance?.ShowTemporaryPrompt("🌿 Need Wild Berries, Apples, or Leaves to fill the Trough!", 2.2f);
    }

    private void UpdateFeedVisual()
    {
        if (feedFillVisual == null) return;
        float ratio = maxFeed > 0 ? Mathf.Clamp01((float)currentFeed / maxFeed) : 0f;
        feedFillVisual.gameObject.SetActive(currentFeed > 0);
        if (currentFeed > 0)
        {
            Vector3 s = feedFillVisual.localScale;
            s.y = Mathf.Lerp(0.04f, 0.22f, ratio);
            feedFillVisual.localScale = s;
        }
    }
}
