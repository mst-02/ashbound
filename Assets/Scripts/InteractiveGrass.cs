using UnityEngine;

/// <summary>
/// Realistic, FPS-friendly interactive grass:
/// - Smoothly bends & squashes when a player walks through it.
/// - Naturally regrows back upright after regrowDelay once the player moves away.
/// - Staggered distance checks & sleep culling beyond activeCheckRange to keep FPS high.
/// </summary>
public class InteractiveGrass : MonoBehaviour
{
    [Header("Grass Meshes")]
    public Mesh standingMesh;
    public Mesh trampledMesh;

    [Header("State")]
    public bool isTrampled = false;

    [Header("Trample & Regrowth")]
    public float trampleRadius = 1.35f;
    public float regrowDelay = 25f;
    public float minRegrowPlayerDistance = 10f;
    public float activeCheckRange = 26f;

    private MeshFilter meshFilter;
    private static Transform cachedPlayerTransform;
    private float trampledTimer = 0f;
    private float pollTimer = 0f;
    private Vector3 originalScale;
    private Quaternion uprightBaseRot;
    private bool hasOriginalScale = false;
    private bool isZUpMesh = false;
    private float swaySeed = 0f;
    private Coroutine animCoroutine;

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (standingMesh == null && meshFilter != null)
        {
            standingMesh = meshFilter.sharedMesh;
        }

        EnforceUprightAlignment();
        uprightBaseRot = transform.rotation;
        swaySeed = (transform.position.x * 0.37f) + (transform.position.z * 0.53f);
        originalScale = transform.localScale;
        hasOriginalScale = true;
        pollTimer = Random.Range(0f, 0.14f); // Stagger updates across frames
    }

    private void EnforceUprightAlignment()
    {
        Mesh refMesh = standingMesh != null ? standingMesh : (meshFilter != null ? meshFilter.sharedMesh : null);
        if (refMesh != null)
        {
            // Z-up FBX grass (grass.fbx..grass3.fbx) spreads across X/Y (min.y < -0.05) and grows upward along +Z (max.z > 0.15)
            // even though blade clump width along Y can exceed blade height along Z.
            Bounds mb = refMesh.bounds;
            isZUpMesh = (mb.min.y < -0.05f && mb.max.z > 0.15f)
                || (mb.size.z > mb.size.y * 1.25f)
                || (refMesh.name != null && refMesh.name.IndexOf("grass", System.StringComparison.OrdinalIgnoreCase) >= 0 && Mathf.Abs(Vector3.Dot(transform.forward, Vector3.up)) > 0.45f);
        }
        else
        {
            // Fallback check for -90 X-rotated FBX grass
            isZUpMesh = Mathf.Abs(Vector3.Dot(transform.forward, Vector3.up)) > 0.45f;
        }

        // Preserve world Y heading while removing any 30-45 degree slope/tilt lean
        float yaw = transform.eulerAngles.y;
        transform.rotation = isZUpMesh
            ? Quaternion.Euler(-90f, yaw, 0f)
            : Quaternion.Euler(0f, yaw, 0f);
    }

    void Update()
    {
        pollTimer -= Time.deltaTime;
        if (pollTimer > 0f) return;
        pollTimer = 0.12f;

        if (cachedPlayerTransform == null)
        {
            if (PlayerStats.LocalPlayer != null)
            {
                cachedPlayerTransform = PlayerStats.LocalPlayer.transform;
            }
            else
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) cachedPlayerTransform = player.transform;
            }
        }

        if (cachedPlayerTransform == null) return;

        Vector3 diff = cachedPlayerTransform.position - transform.position;
        float distHorizSq = diff.x * diff.x + diff.z * diff.z;

        if (!isTrampled)
        {
            // Sleep optimization when player is far away
            if (distHorizSq > activeCheckRange * activeCheckRange) return;

            // Gentle ambient island breeze sway within 16m of player
            if (distHorizSq < 256f)
            {
                float wind = Mathf.Sin(Time.time * 2.1f + swaySeed) * 3.8f;
                transform.rotation = Quaternion.Euler(wind, 0f, wind * 0.5f) * uprightBaseRot;
            }

            if (Mathf.Abs(diff.y) < 1.6f && distHorizSq <= trampleRadius * trampleRadius)
            {
                Trample();
            }
        }
        else
        {
            trampledTimer += 0.12f;
            if (trampledTimer >= regrowDelay && distHorizSq >= minRegrowPlayerDistance * minRegrowPlayerDistance)
            {
                Regrow();
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isTrampled) return;

        if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
        {
            Vector3 diff = other.transform.position - transform.position;
            if (Mathf.Abs(diff.y) < 1.6f && (diff.x * diff.x + diff.z * diff.z) <= trampleRadius * trampleRadius)
            {
                Trample();
            }
        }
    }

    public void Trample()
    {
        if (isTrampled) return;
        isTrampled = true;
        trampledTimer = 0f;

        if (meshFilter != null && trampledMesh != null)
        {
            meshFilter.sharedMesh = trampledMesh;
        }

        if (gameObject.activeInHierarchy)
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(SquashRoutine(toFlat: true));
        }
    }

    public void Regrow()
    {
        if (!isTrampled) return;
        isTrampled = false;
        trampledTimer = 0f;

        if (meshFilter != null && standingMesh != null)
        {
            meshFilter.sharedMesh = standingMesh;
        }

        if (gameObject.activeInHierarchy)
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(SquashRoutine(toFlat: false));
        }
    }

    private System.Collections.IEnumerator SquashRoutine(bool toFlat)
    {
        Vector3 baseScale = hasOriginalScale ? originalScale : transform.localScale;
        Vector3 squashScale = isZUpMesh
            ? new Vector3(baseScale.x * 1.22f, baseScale.y * 1.22f, baseScale.z * 0.42f)
            : new Vector3(baseScale.x * 1.22f, baseScale.y * 0.42f, baseScale.z * 1.22f);
        Vector3 start = toFlat ? baseScale : squashScale;
        Vector3 end = baseScale;

        float elapsed = 0f;
        float duration = toFlat ? 0.14f : 0.35f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (toFlat)
            {
                float bounce = Mathf.Sin(t * Mathf.PI);
                transform.localScale = Vector3.Lerp(baseScale, squashScale, bounce);
            }
            else
            {
                transform.localScale = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            }
            yield return null;
        }

        transform.localScale = baseScale;
        animCoroutine = null;
    }
}
