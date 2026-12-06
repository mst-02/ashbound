using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Clean, reusable 3D Mesh Sculptor exporting standard Wavefront .obj + .mtl files into Unity.
/// Every generated model has its own unique vertices, outward normals, UVs, and named materials.
/// Zero meshes are shared across distinct items or states.
/// </summary>
public class ObjMeshWriter
{
    private readonly List<Vector3> verts = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly Dictionary<string, List<(int v0, int v1, int v2, int u0, int u1, int u2)>> submeshes =
        new Dictionary<string, List<(int, int, int, int, int, int)>>();
    private readonly Dictionary<string, Color> materialColors = new Dictionary<string, Color>();
    private readonly Dictionary<string, Color> materialEmissions = new Dictionary<string, Color>();

    private string activeMat = "Default";

    public void SetMaterial(string name, Color color, Color? emission = null)
    {
        activeMat = name;
        materialColors[name] = color;
        if (emission.HasValue) materialEmissions[name] = emission.Value;
        if (!submeshes.ContainsKey(name)) submeshes[name] = new List<(int, int, int, int, int, int)>();
    }

    private int AddVert(Vector3 v)
    {
        verts.Add(v);
        return verts.Count; // 1-based OBJ index
    }

    private int AddUV(Vector2 uv)
    {
        uvs.Add(uv);
        return uvs.Count; // 1-based OBJ index
    }

    private void AddTri(int v0, int v1, int v2, int u0, int u1, int u2)
    {
        if (!submeshes.TryGetValue(activeMat, out var list))
        {
            list = new List<(int, int, int, int, int, int)>();
            submeshes[activeMat] = list;
        }
        list.Add((v0, v1, v2, u0, u1, u2));
    }

    public void AddTransformedBox(Vector3 center, Vector3 size, Vector3 eulerDeg)
    {
        Quaternion q = Quaternion.Euler(eulerDeg);
        Vector3 h = size * 0.5f;
        Vector3[] c =
        {
            new(-h.x, -h.y, -h.z), new( h.x, -h.y, -h.z), new( h.x,  h.y, -h.z), new(-h.x,  h.y, -h.z),
            new(-h.x, -h.y,  h.z), new( h.x, -h.y,  h.z), new( h.x,  h.y,  h.z), new(-h.x,  h.y,  h.z)
        };
        int[] vi = new int[8];
        for (int i = 0; i < 8; i++) vi[i] = AddVert(center + q * c[i]);
        int u00 = AddUV(new Vector2(0, 0)), u10 = AddUV(new Vector2(1, 0)), u11 = AddUV(new Vector2(1, 1)), u01 = AddUV(new Vector2(0, 1));

        void Quad(int a, int b, int d, int e)
        {
            AddTri(vi[a], vi[d], vi[b], u00, u11, u10);
            AddTri(vi[a], vi[e], vi[d], u00, u01, u11);
        }
        Quad(0, 1, 2, 3); // back
        Quad(5, 4, 7, 6); // front
        Quad(4, 0, 3, 7); // left
        Quad(1, 5, 6, 2); // right
        Quad(3, 2, 6, 7); // top
        Quad(4, 5, 1, 0); // bottom
    }

    public void AddCylinder(Vector3 center, float radiusBottom, float radiusTop, float height, int sides, Vector3 eulerDeg,
        float noiseJitter = 0f, int seed = 0)
    {
        // Automatically upgrade curved cylinders (8+ sides) to smooth silhouette resolution while keeping intentional 4-6 sided crystals crisp
        if (sides >= 7) sides = Mathf.Max(sides, 16);
        Quaternion q = Quaternion.Euler(eulerDeg);
        float hy = height * 0.5f;
        System.Random rng = noiseJitter > 0f ? new System.Random(seed) : null;

        int[] bot = new int[sides];
        int[] top = new int[sides];
        int[] uBot = new int[sides];
        int[] uTop = new int[sides];

        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            float jB = rng != null ? 1f + ((float)rng.NextDouble() * 2f - 1f) * noiseJitter : 1f;
            float jT = rng != null ? 1f + ((float)rng.NextDouble() * 2f - 1f) * noiseJitter : 1f;
            Vector3 pB = new Vector3(Mathf.Cos(a) * radiusBottom * jB, -hy, Mathf.Sin(a) * radiusBottom * jB);
            Vector3 pT = new Vector3(Mathf.Cos(a) * radiusTop * jT, hy, Mathf.Sin(a) * radiusTop * jT);
            bot[i] = AddVert(center + q * pB);
            top[i] = AddVert(center + q * pT);
            float u = i / (float)sides;
            uBot[i] = AddUV(new Vector2(u, 0f));
            uTop[i] = AddUV(new Vector2(u, 1f));
        }

        int botCenter = AddVert(center + q * new Vector3(0f, -hy, 0f));
        int topCenter = AddVert(center + q * new Vector3(0f, hy, 0f));
        int uMid = AddUV(new Vector2(0.5f, 0.5f));

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            AddTri(bot[i], top[i], top[next], uBot[i], uTop[i], uTop[next]);
            AddTri(bot[i], top[next], bot[next], uBot[i], uTop[next], uBot[next]);
            AddTri(topCenter, top[next], top[i], uMid, uTop[next], uTop[i]);
            AddTri(botCenter, bot[i], bot[next], uMid, uBot[i], uBot[next]);
        }
    }

    public void AddHalfCylinder(Vector3 center, float radius, float length, int arcSegments, Vector3 eulerDeg)
    {
        arcSegments = Mathf.Max(arcSegments, 14);
        Quaternion q = Quaternion.Euler(eulerDeg);
        float hz = length * 0.5f;
        int n = arcSegments + 1;
        int[] front = new int[n];
        int[] back = new int[n];
        int u0 = AddUV(new Vector2(0, 0)), u1 = AddUV(new Vector2(1, 1));

        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)arcSegments) * Mathf.PI; // 0 to pi (upper arch)
            float x = Mathf.Cos(a) * radius;
            float y = Mathf.Sin(a) * radius;
            front[i] = AddVert(center + q * new Vector3(x, y, hz));
            back[i] = AddVert(center + q * new Vector3(x, y, -hz));
        }

        int fMid = AddVert(center + q * new Vector3(0f, 0f, hz));
        int bMid = AddVert(center + q * new Vector3(0f, 0f, -hz));

        for (int i = 0; i < arcSegments; i++)
        {
            // Curved outer bark surface
            AddTri(front[i], back[i], back[i + 1], u0, u0, u1);
            AddTri(front[i], back[i + 1], front[i + 1], u0, u1, u1);
            // Front & back D-caps
            AddTri(fMid, front[i], front[i + 1], u0, u1, u1);
            AddTri(bMid, back[i + 1], back[i], u0, u1, u1);
        }

        // Flat split bottom face (wood interior)
        AddTri(front[0], front[n - 1], back[n - 1], u0, u1, u1);
        AddTri(front[0], back[n - 1], back[0], u0, u1, u0);
    }

    public void AddLathe(Vector3 center, Vector2[] profileXY, int sides, Vector3 eulerDeg)
    {
        if (sides >= 7) sides = Mathf.Max(sides, 20);
        Quaternion q = Quaternion.Euler(eulerDeg);
        int rows = profileXY.Length;
        int[,] grid = new int[rows, sides];
        int[,] uGrid = new int[rows, sides];

        for (int r = 0; r < rows; r++)
        {
            float rad = Mathf.Max(0.001f, profileXY[r].x);
            float y = profileXY[r].y;
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                grid[r, s] = AddVert(center + q * p);
                uGrid[r, s] = AddUV(new Vector2(s / (float)sides, r / (float)(rows - 1)));
            }
        }

        for (int r = 0; r < rows - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int ns = (s + 1) % sides;
                AddTri(grid[r, s], grid[r + 1, s], grid[r + 1, ns], uGrid[r, s], uGrid[r + 1, s], uGrid[r + 1, ns]);
                AddTri(grid[r, s], grid[r + 1, ns], grid[r, ns], uGrid[r, s], uGrid[r + 1, ns], uGrid[r, ns]);
            }
        }
    }

    public void AddCrystalSpire(Vector3 center, float radius, float height, int sides, Vector3 eulerDeg)
    {
        Quaternion q = Quaternion.Euler(eulerDeg);
        int[] baseRing = new int[sides];
        int[] midRing = new int[sides];
        int u0 = AddUV(new Vector2(0, 0)), u1 = AddUV(new Vector2(1, 1));

        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            baseRing[i] = AddVert(center + q * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            midRing[i] = AddVert(center + q * new Vector3(Mathf.Cos(a) * radius * 0.78f, height * 0.68f, Mathf.Sin(a) * radius * 0.78f));
        }

        int botPt = AddVert(center + q * Vector3.zero);
        int tipPt = AddVert(center + q * new Vector3(0f, height, 0f));

        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddTri(baseRing[i], midRing[i], midRing[n], u0, u1, u1);
            AddTri(baseRing[i], midRing[n], baseRing[n], u0, u1, u0);
            AddTri(midRing[i], tipPt, midRing[n], u0, u1, u1);
            AddTri(botPt, baseRing[i], baseRing[n], u0, u1, u1);
        }
    }

    public void AddOrganicLump(Vector3 center, Vector3 radii, int seed, float roughness = 0.25f, Vector3 eulerDeg = default)
    {
        Quaternion q = Quaternion.Euler(eulerDeg);
        // High tessellation for smooth organic silhouettes; faceted mineral tessellation for craggy rocks
        int lat = roughness <= 0.14f ? 14 : 10;
        int lon = roughness <= 0.14f ? 22 : 14;
        int[,] grid = new int[lat + 1, lon];
        int u0 = AddUV(new Vector2(0.5f, 0.5f));
        System.Random rng = new System.Random(seed);

        float[,] noise = new float[lat + 1, lon];
        for (int r = 0; r <= lat; r++)
        {
            for (int c = 0; c < lon; c++)
            {
                // Periodic cosine noise when smooth so there is zero seam pinching
                if (roughness <= 0.14f)
                {
                    float a = (c / (float)lon) * Mathf.PI * 2f;
                    float b = (r / (float)lat) * Mathf.PI;
                    noise[r, c] = 1f + (Mathf.Sin(a * 2f + seed) * Mathf.Sin(b) + Mathf.Cos(b * 3f + seed * 0.7f)) * (roughness * 0.45f);
                }
                else
                {
                    noise[r, c] = 1f + ((float)rng.NextDouble() * 2f - 1f) * roughness;
                }
            }
        }

        for (int r = 0; r <= lat; r++)
        {
            float phi = (r / (float)lat) * Mathf.PI;
            float poleNoise = noise[r, 0];
            for (int c = 0; c < lon; c++)
            {
                float theta = (c / (float)lon) * Mathf.PI * 2f;
                float n = (r == 0 || r == lat) ? poleNoise : noise[r, c];
                Vector3 p = new Vector3(
                    Mathf.Sin(phi) * Mathf.Cos(theta) * radii.x * n,
                    Mathf.Cos(phi) * radii.y * n,
                    Mathf.Sin(phi) * Mathf.Sin(theta) * radii.z * n);
                grid[r, c] = AddVert(center + q * p);
            }
        }

        for (int r = 0; r < lat; r++)
        {
            for (int c = 0; c < lon; c++)
            {
                int nc = (c + 1) % lon;
                AddTri(grid[r, c], grid[r, nc], grid[r + 1, nc], u0, u0, u0);
                AddTri(grid[r, c], grid[r + 1, nc], grid[r + 1, c], u0, u0, u0);
            }
        }
    }

    public void AddSmoothCapsule(Vector3 pA, Vector3 pB, float rA, float rB, int sides = 16, int domeRings = 3)
    {
        Vector3 axis = pB - pA;
        float len = axis.magnitude;
        if (len < 1e-4f)
        {
            AddOrganicLump((pA + pB) * 0.5f, Vector3.one * Mathf.Max(rA, rB), 77, 0f);
            return;
        }
        Vector3 dir = axis / len;
        Quaternion q = Quaternion.FromToRotation(Vector3.up, dir);
        Vector3 localA = Vector3.zero;
        Vector3 localB = new Vector3(0f, len, 0f);

        int totalRows = domeRings * 2 + 2;
        int[,] grid = new int[totalRows, sides];
        int u0 = AddUV(new Vector2(0.5f, 0.5f));

        int row = 0;
        for (int i = 0; i <= domeRings; i++)
        {
            float a = -Mathf.PI * 0.5f + (i / (float)domeRings) * (Mathf.PI * 0.5f);
            float rad = Mathf.Max(0.0005f, Mathf.Cos(a) * rA);
            float y = Mathf.Sin(a) * rA;
            for (int s = 0; s < sides; s++)
            {
                float t = (s / (float)sides) * Mathf.PI * 2f;
                Vector3 p = pA + q * (localA + new Vector3(Mathf.Cos(t) * rad, y, Mathf.Sin(t) * rad));
                grid[row, s] = AddVert(p);
            }
            row++;
        }
        for (int i = 0; i <= domeRings; i++)
        {
            float a = (i / (float)domeRings) * (Mathf.PI * 0.5f);
            float rad = Mathf.Max(0.0005f, Mathf.Cos(a) * rB);
            float y = Mathf.Sin(a) * rB;
            for (int s = 0; s < sides; s++)
            {
                float t = (s / (float)sides) * Mathf.PI * 2f;
                Vector3 p = pA + q * (localB + new Vector3(Mathf.Cos(t) * rad, y, Mathf.Sin(t) * rad));
                grid[row, s] = AddVert(p);
            }
            row++;
        }
        for (int r = 0; r < totalRows - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int ns = (s + 1) % sides;
                AddTri(grid[r, s], grid[r + 1, s], grid[r + 1, ns], u0, u0, u0);
                AddTri(grid[r, s], grid[r + 1, ns], grid[r, ns], u0, u0, u0);
            }
        }
    }

    public void AddTorus(Vector3 center, float majorR, float minorR, int majSeg, int minSeg, Vector3 eulerDeg)
    {
        majSeg = Mathf.Max(majSeg, 18);
        minSeg = Mathf.Max(minSeg, 10);
        Quaternion q = Quaternion.Euler(eulerDeg);
        int[,] grid = new int[majSeg, minSeg];
        int u0 = AddUV(new Vector2(0, 0)), u1 = AddUV(new Vector2(1, 1));

        for (int i = 0; i < majSeg; i++)
        {
            float u = (i / (float)majSeg) * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
            Vector3 ringCenter = dir * majorR;
            for (int j = 0; j < minSeg; j++)
            {
                float v = (j / (float)minSeg) * Mathf.PI * 2f;
                Vector3 offset = dir * (Mathf.Cos(v) * minorR) + Vector3.up * (Mathf.Sin(v) * minorR);
                grid[i, j] = AddVert(center + q * (ringCenter + offset));
            }
        }

        for (int i = 0; i < majSeg; i++)
        {
            int ni = (i + 1) % majSeg;
            for (int j = 0; j < minSeg; j++)
            {
                int nj = (j + 1) % minSeg;
                AddTri(grid[i, j], grid[ni, j], grid[ni, nj], u0, u1, u1);
                AddTri(grid[i, j], grid[ni, nj], grid[i, nj], u0, u1, u0);
            }
        }
    }

    public GameObject ExportVisualChild(string objAssetPath, string customMatDir = "Assets/Art/Materials/Generated")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(objAssetPath));
        Directory.CreateDirectory(customMatDir);

        string mtlFileName = Path.GetFileNameWithoutExtension(objAssetPath) + ".mtl";
        string mtlPath = Path.Combine(Path.GetDirectoryName(objAssetPath), mtlFileName).Replace('\\', '/');

        var mtlSb = new StringBuilder();
        foreach (var kvp in materialColors)
        {
            Color col = kvp.Value;
            mtlSb.AppendLine($"newmtl {kvp.Key}");
            mtlSb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Kd {0:F4} {1:F4} {2:F4}", col.r, col.g, col.b));
            if (materialEmissions.TryGetValue(kvp.Key, out Color em))
            {
                mtlSb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Ke {0:F4} {1:F4} {2:F4}", em.r, em.g, em.b));
            }
            mtlSb.AppendLine("illum 2");
            mtlSb.AppendLine();
        }
        File.WriteAllText(mtlPath, mtlSb.ToString());

        var objSb = new StringBuilder();
        objSb.AppendLine($"mtllib {mtlFileName}");
        foreach (Vector3 v in verts)
            objSb.AppendLine(string.Format(CultureInfo.InvariantCulture, "v {0:F5} {1:F5} {2:F5}", v.x, v.y, v.z));
        foreach (Vector2 uv in uvs)
            objSb.AppendLine(string.Format(CultureInfo.InvariantCulture, "vt {0:F4} {1:F4}", uv.x, uv.y));

        var normalsList = new List<Vector3>();
        var faceNormalMap = new Dictionary<string, List<(int v0, int v1, int v2, int u0, int u1, int u2, int nIdx)>>();
        foreach (var kvp in submeshes)
        {
            if (kvp.Value.Count == 0) continue;
            var flist = new List<(int, int, int, int, int, int, int)>(kvp.Value.Count);
            foreach (var f in kvp.Value)
            {
                Vector3 a = verts[f.v0 - 1], b = verts[f.v1 - 1], c = verts[f.v2 - 1];
                Vector3 n = Vector3.Cross(b - a, c - a);
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                normalsList.Add(n);
                flist.Add((f.v0, f.v1, f.v2, f.u0, f.u1, f.u2, normalsList.Count));
            }
            faceNormalMap[kvp.Key] = flist;
        }
        foreach (Vector3 n in normalsList)
            objSb.AppendLine(string.Format(CultureInfo.InvariantCulture, "vn {0:F4} {1:F4} {2:F4}", n.x, n.y, n.z));
        foreach (var kvp in faceNormalMap)
        {
            objSb.AppendLine($"usemtl {kvp.Key}");
            foreach (var f in kvp.Value)
                objSb.AppendLine($"f {f.v0}/{f.u0}/{f.nIdx} {f.v1}/{f.u1}/{f.nIdx} {f.v2}/{f.u2}/{f.nIdx}");
        }
        File.WriteAllText(objAssetPath, objSb.ToString());

        AssetDatabase.ImportAsset(mtlPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(objAssetPath, ImportAssetOptions.ForceUpdate);

        ModelImporter importer = AssetImporter.GetAtPath(objAssetPath) as ModelImporter;
        if (importer != null)
        {
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 68f;
            importer.SaveAndReimport();
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(objAssetPath);
        if (modelAsset == null)
        {
            Debug.LogError($"[ObjMeshWriter] Failed to import OBJ: {objAssetPath}");
            return null;
        }

        string baseName = Path.GetFileNameWithoutExtension(objAssetPath);
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        visual.name = "VisualModel";
        foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(c);

        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        foreach (MeshRenderer mr in visual.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] oldMats = mr.sharedMaterials;
            Material[] newMats = new Material[oldMats.Length];
            for (int i = 0; i < oldMats.Length; i++)
            {
                string rawName = oldMats[i] != null ? oldMats[i].name.Replace($"{baseName}_", "") : "Default";
                Color c = Color.white;
                string matchedKey = null;
                foreach (var kvp in materialColors)
                {
                    if (rawName.EndsWith(kvp.Key, StringComparison.OrdinalIgnoreCase) || rawName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        c = kvp.Value;
                        matchedKey = kvp.Key;
                        break;
                    }
                }
                string safeMatName = $"{baseName}_{matchedKey ?? $"M{i}"}";
                string matPath = $"{customMatDir}/{safeMatName}.mat";
                Material persistentMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (persistentMat == null)
                {
                    persistentMat = new Material(urp) { name = safeMatName };
                    AssetDatabase.CreateAsset(persistentMat, matPath);
                }
                persistentMat.SetColor("_BaseColor", c);
                if (persistentMat.HasProperty("_Color")) persistentMat.SetColor("_Color", c);
                if (matchedKey != null && materialEmissions.TryGetValue(matchedKey, out Color em))
                {
                    persistentMat.EnableKeyword("_EMISSION");
                    persistentMat.SetColor("_EmissionColor", em);
                }
                EditorUtility.SetDirty(persistentMat);
                newMats[i] = persistentMat;
            }
            mr.sharedMaterials = newMats;
        }
        return visual;
    }

    public GameObject ExportAndCreateDropPrefab(string objAssetPath, string prefabAssetPath, float colliderRadius = 0.65f, float scaleMultiplier = 1f)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(prefabAssetPath));
        GameObject visual = ExportVisualChild(objAssetPath, "Assets/Art/Materials/Generated");
        if (visual == null) return null;

        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabAssetPath));
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * scaleMultiplier;

        if (colliderRadius > 0f)
        {
            SphereCollider sc = root.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = colliderRadius;
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabAssetPath);
        UnityEngine.Object.DestroyImmediate(root);
        return savedPrefab;
    }
}
