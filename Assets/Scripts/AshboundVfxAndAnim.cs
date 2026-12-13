using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Shared procedural animation & impact VFX helper for Ashbound (Parts 2–7):
/// - Guarantees stack-safe hit spring recoils & scale pulses (never drifts original Transform pose).
/// - Spawns lightweight gravity-arc impact chunks (wood splinters, leaves, stone chips, crystals, wool, sparks).
/// - Drives smooth 2-stage tree felling topple animations and hinged door/gate swings.
/// </summary>
public static class AshboundVfxAndAnim
{
    private static Material sharedChunkMat;

    private class SpringPoseAnchor : MonoBehaviour
    {
        public Vector3 basePos;
        public Quaternion baseRot;
        public Vector3 baseScale;
        public Coroutine activeRotRoutine;
        public Coroutine activeScaleRoutine;
        public bool initialized;

        public void CaptureIfNeeded()
        {
            if (initialized) return;
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            initialized = true;
        }
    }

    public static void AttachChipFall(GameObject chip, Vector3 vel, Vector3 spin, float life = 0.75f)
    {
        if (chip == null) return;
        FlyingChunkBehaviour fc = chip.GetComponent<FlyingChunkBehaviour>() ?? chip.AddComponent<FlyingChunkBehaviour>();
        fc.velocity = vel;
        fc.angularVel = spin;
        fc.lifetime = life;
        fc.startScale = chip.transform.localScale;
    }

    public class FlyingChunkBehaviour : MonoBehaviour
    {
        public Vector3 velocity;
        public Vector3 angularVel;
        public float lifetime = 0.48f;
        public Vector3 startScale;
        private float elapsed;

        private void Update()
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            velocity.y -= 14.5f * dt;
            transform.position += velocity * dt;
            transform.Rotate(angularVel * dt, Space.Self);

            float t = elapsed / lifetime;
            if (t > 0.55f)
            {
                float s = Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);
                transform.localScale = startScale * s;
            }
        }
    }

    public static void PlayHitSpringRecoil(MonoBehaviour host, Transform target, Vector3 hitDirection, float maxTiltDeg = 7f, float duration = 0.32f)
    {
        if (host == null || target == null || !host.gameObject.activeInHierarchy) return;

        SpringPoseAnchor anchor = target.GetComponent<SpringPoseAnchor>();
        if (anchor == null) anchor = target.gameObject.AddComponent<SpringPoseAnchor>();
        anchor.CaptureIfNeeded();

        if (anchor.activeRotRoutine != null) host.StopCoroutine(anchor.activeRotRoutine);
        anchor.activeRotRoutine = host.StartCoroutine(SpringRecoilRoutine(anchor, hitDirection, maxTiltDeg, duration));
    }

    private static IEnumerator SpringRecoilRoutine(SpringPoseAnchor anchor, Vector3 hitDirection, float maxTiltDeg, float duration)
    {
        Vector3 flatDir = hitDirection;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude < 0.001f) flatDir = Vector3.forward;
        flatDir.Normalize();

        Vector3 localAxis = anchor.transform.parent != null
            ? anchor.transform.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, flatDir))
            : Vector3.Cross(Vector3.up, flatDir);
        if (localAxis.sqrMagnitude < 0.001f) localAxis = Vector3.right;
        localAxis.Normalize();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float n = Mathf.Clamp01(elapsed / duration);
            float envelope = (1f - n) * (1f - n);
            float osc = Mathf.Sin(n * Mathf.PI * 3.5f);
            float angle = osc * maxTiltDeg * envelope;

            anchor.transform.localRotation = anchor.baseRot * Quaternion.AngleAxis(angle, localAxis);
            anchor.transform.localPosition = anchor.basePos + flatDir * (Mathf.Sin(n * Mathf.PI) * 0.04f * (1f - n));
            yield return null;
        }

        anchor.transform.localRotation = anchor.baseRot;
        anchor.transform.localPosition = anchor.basePos;
        anchor.activeRotRoutine = null;
    }

    public static void PlayPulseBounce(MonoBehaviour host, Transform target, float peakMultiplier = 1.12f, float duration = 0.22f)
    {
        if (host == null || target == null || !host.gameObject.activeInHierarchy) return;

        SpringPoseAnchor anchor = target.GetComponent<SpringPoseAnchor>();
        if (anchor == null) anchor = target.gameObject.AddComponent<SpringPoseAnchor>();
        anchor.CaptureIfNeeded();

        if (anchor.activeScaleRoutine != null) host.StopCoroutine(anchor.activeScaleRoutine);
        anchor.activeScaleRoutine = host.StartCoroutine(PulseScaleRoutine(anchor, peakMultiplier, duration));
    }

    private static IEnumerator PulseScaleRoutine(SpringPoseAnchor anchor, float peakMultiplier, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float n = Mathf.Clamp01(elapsed / duration);
            float wave = Mathf.Sin(n * Mathf.PI);
            float scaleMul = Mathf.Lerp(1f, peakMultiplier, wave);
            anchor.transform.localScale = anchor.baseScale * scaleMul;
            yield return null;
        }
        anchor.transform.localScale = anchor.baseScale;
        anchor.activeScaleRoutine = null;
    }

    public static void PlayTreeFellAndDestroy(MonoBehaviour host, GameObject treeGo, Vector3 fallDir, Action onDropLoot)
    {
        if (host == null || treeGo == null || !host.gameObject.activeInHierarchy)
        {
            onDropLoot?.Invoke();
            if (treeGo != null) UnityEngine.Object.Destroy(treeGo);
            return;
        }
        host.StartCoroutine(TreeFellRoutine(treeGo, fallDir, onDropLoot));
    }

    private static IEnumerator TreeFellRoutine(GameObject treeGo, Vector3 fallDir, Action onDropLoot)
    {
        // Disable colliders so player can walk cleanly while trunk topples
        foreach (Collider col in treeGo.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        Vector3 dir = fallDir;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dir.Normalize();

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, dir).normalized;
        Quaternion startRot = treeGo.transform.rotation;
        Vector3 startPos = treeGo.transform.position;

        float duration = 0.95f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Accelerating gravity fall + crisp final ground thud bounce
            float eased = t < 0.85f
                ? Mathf.Pow(t / 0.85f, 2.2f) * 86f
                : 86f - Mathf.Sin(((t - 0.85f) / 0.15f) * Mathf.PI) * 5.5f;

            treeGo.transform.rotation = Quaternion.AngleAxis(eased, tiltAxis) * startRot;
            treeGo.transform.position = startPos + dir * (t * 0.35f) - Vector3.up * (t * 0.12f);
            yield return null;
        }

        // Impact burst on tree ground crash
        SpawnImpactBurst(
            startPos + dir * 2.4f + Vector3.up * 0.4f,
            Vector3.up,
            new Color(0.45f, 0.30f, 0.16f),
            new Color(0.24f, 0.56f, 0.22f),
            14, 3.8f, 0.11f);
        AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);

        onDropLoot?.Invoke();
        UnityEngine.Object.Destroy(treeGo);
    }

    public static void SpawnImpactBurst(Vector3 origin, Vector3 normal, Color colorA, Color colorB,
        int count = 8, float speed = 3.2f, float size = 0.075f)
    {
        if (count <= 0) return;

        if (sharedChunkMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            sharedChunkMat = new Material(s) { name = "Ashbound_RuntimeChunkBaseMat" };
        }

        Vector3 baseDir = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;
        for (int i = 0; i < count; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "ImpactChip";
            Collider col = p.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);

            p.transform.position = origin + UnityEngine.Random.insideUnitSphere * 0.18f;
            p.transform.rotation = UnityEngine.Random.rotation;
            Vector3 sz = new Vector3(
                size * UnityEngine.Random.Range(0.55f, 1.25f),
                size * UnityEngine.Random.Range(0.35f, 0.85f),
                size * UnityEngine.Random.Range(0.65f, 1.35f));
            p.transform.localScale = sz;

            Renderer r = p.GetComponent<Renderer>();
            if (r != null)
            {
                MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                Color chosen = (i % 2 == 0) ? colorA : colorB;
                mpb.SetColor("_BaseColor", chosen);
                mpb.SetColor("_Color", chosen);
                r.sharedMaterial = sharedChunkMat;
                r.SetPropertyBlock(mpb);
            }

            FlyingChunkBehaviour fc = p.AddComponent<FlyingChunkBehaviour>();
            Vector3 rndSpread = (baseDir + UnityEngine.Random.insideUnitSphere * 0.75f).normalized;
            rndSpread.y = Mathf.Max(0.25f, rndSpread.y);
            fc.velocity = rndSpread * speed * UnityEngine.Random.Range(0.65f, 1.35f);
            fc.angularVel = UnityEngine.Random.insideUnitSphere * 420f;
            fc.lifetime = UnityEngine.Random.Range(0.32f, 0.56f);
            fc.startScale = sz;
        }
    }
}
