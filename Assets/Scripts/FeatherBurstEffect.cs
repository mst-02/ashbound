using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cinematic Avian Feather Burst Effect:
/// Spawns a dramatic burst of fluttering chicken feathers when a chicken is defeated.
/// Feathers shoot outward and upward, flutter gently with simulated air resistance and sway,
/// then fade and shrink out before self-destructing.
/// </summary>
public class FeatherBurstEffect : MonoBehaviour
{
    [Header("Feather Settings")]
    public int featherCount = 18;
    public Mesh featherMesh;
    public Material[] featherMaterials;
    public Vector3 featherScale = new Vector3(1.0f, 1.0f, 1.0f);

    [Header("Physics & Motion")]
    public float burstForceMin = 0.8f;
    public float burstForceMax = 1.9f;
    public float upwardForceMin = 0.6f;
    public float upwardForceMax = 1.4f;
    public float gravity = 2.0f;
    public float drag = 2.8f;
    public float flutterSpeed = 6.5f;
    public float flutterAmount = 0.45f;
    public float lifetime = 1.4f;

    private class FeatherPiece
    {
        public Transform transform;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public Vector3 initialScale;
        public float flutterOffset;
        public float flutterRate;
    }

    private List<FeatherPiece> activeFeathers = new List<FeatherPiece>();
    private float elapsed = 0f;

    void Start()
    {
        LoadDefaultAssetsIfMissing();
        SpawnFeathers();
    }

    private void LoadDefaultAssetsIfMissing()
    {
        if (featherMesh == null)
        {
            featherMesh = AshboundAssetRegistry.GetMesh("Feather_Normalized_Mesh");
            if (featherMesh == null)
            {
                GameObject fbx = AshboundAssetRegistry.GetPrefab("feather");
                if (fbx != null)
                {
                    MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>(true);
                    if (mf != null && mf.sharedMesh != null) featherMesh = mf.sharedMesh;
                }
            }
            if (featherMesh == null)
            {
                featherMesh = GenerateProceduralFeatherMesh();
            }
        }

        if (featherMaterials == null || featherMaterials.Length == 0)
        {
            var list = new List<Material>();
            Material featherMat = AshboundAssetRegistry.GetMaterial("Chicken_Feather");
            if (featherMat != null) list.Add(featherMat);
            if (list.Count == 0)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(shader);
                Texture2D tex = AshboundAssetRegistry.GetTexture("Chicken_Feather_Texture") ?? Resources.Load<Texture2D>("Chicken_Feather_Texture");
                if (tex != null) m.mainTexture = tex;
                m.color = Color.white;
                m.SetFloat("_Cull", 0); // Double sided
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.15f);
                list.Add(m);
            }
            featherMaterials = list.ToArray();
        }
    }

    private void SpawnFeathers()
    {
        for (int i = 0; i < featherCount; i++)
        {
            GameObject fObj = new GameObject($"Feather_{i}");
            fObj.transform.SetParent(transform, false);

            Vector3 randomOffset = Random.insideUnitSphere * 0.25f;
            fObj.transform.localPosition = randomOffset;
            fObj.transform.localRotation = Random.rotation;

            float randomScaleMult = Random.Range(0.85f, 1.35f);
            Vector3 finalScale = featherScale * randomScaleMult;
            fObj.transform.localScale = finalScale;

            MeshFilter mf = fObj.AddComponent<MeshFilter>();
            mf.sharedMesh = featherMesh;

            MeshRenderer mr = fObj.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            if (featherMaterials != null && featherMaterials.Length > 0)
            {
                mr.sharedMaterial = featherMaterials[Random.Range(0, featherMaterials.Length)];
            }

            // Calculate burst impulse
            Vector3 horizDir = Random.insideUnitCircle.normalized;
            Vector3 burstVel = new Vector3(
                horizDir.x * Random.Range(burstForceMin, burstForceMax),
                Random.Range(upwardForceMin, upwardForceMax),
                horizDir.y * Random.Range(burstForceMin, burstForceMax)
            );

            Vector3 spin = new Vector3(
                Random.Range(-280f, 280f),
                Random.Range(-280f, 280f),
                Random.Range(-280f, 280f)
            );

            FeatherPiece piece = new FeatherPiece
            {
                transform = fObj.transform,
                velocity = burstVel,
                angularVelocity = spin,
                initialScale = finalScale,
                flutterOffset = Random.Range(0f, Mathf.PI * 2f),
                flutterRate = Random.Range(flutterSpeed * 0.8f, flutterSpeed * 1.3f)
            };

            activeFeathers.Add(piece);
        }
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float dt = Time.deltaTime;

        float fadeProgress = Mathf.Clamp01((elapsed - (lifetime - 0.5f)) / 0.5f);
        float shrink = 1f - fadeProgress;

        foreach (var piece in activeFeathers)
        {
            if (piece.transform == null) continue;

            // Apply gravity and air drag
            piece.velocity.y -= gravity * dt;
            piece.velocity.x = Mathf.Lerp(piece.velocity.x, 0f, drag * dt);
            piece.velocity.z = Mathf.Lerp(piece.velocity.z, 0f, drag * dt);

            // Sinuous avian flutter oscillation
            float swayX = Mathf.Sin(Time.time * piece.flutterRate + piece.flutterOffset) * flutterAmount;
            float swayZ = Mathf.Cos(Time.time * piece.flutterRate + piece.flutterOffset) * (flutterAmount * 0.7f);

            Vector3 step = (piece.velocity + new Vector3(swayX, 0f, swayZ)) * dt;
            piece.transform.position += step;

            // Tumbling rotation
            piece.transform.Rotate(piece.angularVelocity * dt, Space.Self);
            piece.angularVelocity = Vector3.Lerp(piece.angularVelocity, Vector3.zero, 0.8f * dt);

            // Shrink as lifetime expires
            piece.transform.localScale = piece.initialScale * shrink;
        }

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    public static Mesh GenerateProceduralFeatherMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "Procedural_Feather";

        int segments = 8;
        float length = 0.30f;
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float z = (t - 0.5f) * length;
            // Realistic tapering: narrower at quill base and tip, wide in middle
            float widthFactor = Mathf.Sin(t * Mathf.PI);
            float width = widthFactor * 0.082f;
            float arch = widthFactor * 0.012f;

            // Left
            verts.Add(new Vector3(-width, arch * 0.4f, z));
            uvs.Add(new Vector2(0f, t));

            // Spine
            verts.Add(new Vector3(0f, arch, z));
            uvs.Add(new Vector2(0.5f, t));

            // Right
            verts.Add(new Vector3(width, arch * 0.4f, z));
            uvs.Add(new Vector2(1f, t));
        }

        for (int i = 0; i < segments; i++)
        {
            int baseIdx = i * 3;
            int nextIdx = (i + 1) * 3;

            // Left Quad: front & back
            tris.Add(baseIdx + 0); tris.Add(nextIdx + 0); tris.Add(nextIdx + 1);
            tris.Add(baseIdx + 0); tris.Add(nextIdx + 1); tris.Add(baseIdx + 1);
            tris.Add(nextIdx + 1); tris.Add(nextIdx + 0); tris.Add(baseIdx + 0);
            tris.Add(baseIdx + 1); tris.Add(nextIdx + 1); tris.Add(baseIdx + 0);

            // Right Quad: front & back
            tris.Add(baseIdx + 1); tris.Add(nextIdx + 1); tris.Add(nextIdx + 2);
            tris.Add(baseIdx + 1); tris.Add(nextIdx + 2); tris.Add(baseIdx + 2);
            tris.Add(nextIdx + 2); tris.Add(nextIdx + 1); tris.Add(baseIdx + 1);
            tris.Add(baseIdx + 2); tris.Add(nextIdx + 2); tris.Add(baseIdx + 1);
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
