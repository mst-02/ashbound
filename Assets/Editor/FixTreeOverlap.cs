using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FixTreeOverlap
{
    static FixTreeOverlap()
    {
        EditorApplication.delayCall += AutoClean;
    }

    private static void AutoClean()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        CleanOverlappingTrees();
    }

    [MenuItem("Tools/Ashbound/🌲 Prune & Balance Trees (Reduce Count & Set Building Radius)")]
    public static void CleanOverlappingTrees()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.Contains("SampleScene"))
        {
            try
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch { }
        }
        if (!scene.isLoaded) return;

        // Locate TreeBiomeManager
        TreeBiomeManager tbm = Object.FindAnyObjectByType<TreeBiomeManager>();
        if (tbm != null)
        {
            tbm.EnsureContainers();
            tbm.EnsurePrefabsAndTerrain();

            if (tbm.treesContainer == null || tbm.treesContainer.childCount == 0)
            {
                Debug.Log("[FixTreeOverlap] Trees container empty! Generating fresh balanced trees across island...");
                tbm.SpawnBiomes();
            }
            else
            {
                tbm.PruneOverlappingTrees(tbm.minTreeDistance);
            }

            EditorUtility.SetDirty(tbm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[FixTreeOverlap] Cleaned trees via TreeBiomeManager! Active trees: {tbm.GetActiveTreeCount()}");
            return;
        }

        // Fallback standalone pruning if TreeBiomeManager is not yet initialized
        GameObject treesParent = GameObject.Find("--- TREES CONTAINER ---") ?? GameObject.Find("Trees");
        if (treesParent == null)
        {
            Debug.LogWarning("[FixTreeOverlap] Could not find '--- TREES CONTAINER ---' or 'Trees' in scene!");
            return;
        }

        Transform t = treesParent.transform;
        List<Transform> allTrees = new List<Transform>();
        for (int i = 0; i < t.childCount; i++)
        {
            allTrees.Add(t.GetChild(i));
        }

        TreeGathering[] allTreeComponents = Object.FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude);
        foreach (var tc in allTreeComponents)
        {
            if (tc != null && !allTrees.Contains(tc.transform))
            {
                tc.transform.SetParent(t, true);
                allTrees.Add(tc.transform);
            }
        }

        Debug.Log($"[FixTreeOverlap] Total trees before balancing: {allTrees.Count}");

        float minAllowedDistance = 14.0f;
        float waterThreshold = 2.5f;
        float buildingExclusionRadius = 15.0f;
        int targetCount = 85;

        List<Transform> treesToRemove = new List<Transform>();
        HashSet<Transform> removedSet = new HashSet<Transform>();

        // 1. Water / River / Hazard / Building clearance
        BuildableStructure[] structures = Object.FindObjectsByType<BuildableStructure>(FindObjectsInactive.Exclude);
        Campfire campfire = Object.FindAnyObjectByType<Campfire>();

        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform tree = allTrees[i];
            if (tree == null) continue;
            Vector3 pos = tree.position;

            // Ocean / Underwater check
            if (pos.y < waterThreshold)
            {
                treesToRemove.Add(tree);
                removedSet.Add(tree);
                continue;
            }

            // River check via downward raycast
            Ray riverRay = new Ray(new Vector3(pos.x, 250f, pos.z), Vector3.down);
            RaycastHit[] hits = Physics.RaycastAll(riverRay, 400f, ~0, QueryTriggerInteraction.Collide);
            bool inRiver = false;
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                string n = h.collider.gameObject.name.ToLower();
                if ((n.Contains("river") || n.Contains("stream")) && !n.Contains("ocean"))
                {
                    inRiver = true;
                    break;
                }
            }
            if (inRiver || Fish.SampleRiverVoid(pos, out _, out _))
            {
                treesToRemove.Add(tree);
                removedSet.Add(tree);
                continue;
            }

            // Building exclusion check
            bool nearBuilding = false;
            foreach (var s in structures)
            {
                if (s == null) continue;
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(s.transform.position.x, s.transform.position.z)) < buildingExclusionRadius)
                {
                    nearBuilding = true;
                    break;
                }
            }
            if (nearBuilding)
            {
                treesToRemove.Add(tree);
                removedSet.Add(tree);
                continue;
            }

            // Campfire clearance check
            if (campfire != null && Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(campfire.transform.position.x, campfire.transform.position.z)) < 16.0f)
            {
                treesToRemove.Add(tree);
                removedSet.Add(tree);
                continue;
            }
        }

        // 2. Tree-to-tree spacing
        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform treeA = allTrees[i];
            if (treeA == null || removedSet.Contains(treeA)) continue;
            Vector3 posA = treeA.position;

            for (int j = i + 1; j < allTrees.Count; j++)
            {
                Transform treeB = allTrees[j];
                if (treeB == null || removedSet.Contains(treeB)) continue;

                Vector3 posB = treeB.position;
                float horizontalDist = Vector2.Distance(new Vector2(posA.x, posA.z), new Vector2(posB.x, posB.z));

                if (horizontalDist < minAllowedDistance)
                {
                    treesToRemove.Add(treeB);
                    removedSet.Add(treeB);
                }
            }
        }

        // 3. Tree-to-rock clearance
        StoneGathering[] allRocks = Object.FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude);
        float minTreeToRockDist = 5.0f;
        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform tree = allTrees[i];
            if (tree == null || removedSet.Contains(tree)) continue;
            Vector2 treePos = new Vector2(tree.position.x, tree.position.z);

            foreach (var r in allRocks)
            {
                if (r == null) continue;
                Vector2 rockPos = new Vector2(r.transform.position.x, r.transform.position.z);
                if (Vector2.Distance(treePos, rockPos) < minTreeToRockDist)
                {
                    treesToRemove.Add(tree);
                    removedSet.Add(tree);
                    break;
                }
            }
        }

        // 4. Cap to targetCount (thin out excess)
        List<Transform> survivors = new List<Transform>();
        for (int i = 0; i < allTrees.Count; i++)
        {
            if (allTrees[i] != null && !removedSet.Contains(allTrees[i]))
            {
                survivors.Add(allTrees[i]);
            }
        }

        if (survivors.Count > targetCount)
        {
            int toThin = survivors.Count - targetCount;
            float step = (float)survivors.Count / toThin;
            for (int k = 0; k < toThin; k++)
            {
                int index = Mathf.Clamp((int)(k * step), 0, survivors.Count - 1);
                treesToRemove.Add(survivors[index]);
                removedSet.Add(survivors[index]);
            }
        }

        Debug.Log($"[FixTreeOverlap] Removing {treesToRemove.Count} trees to enforce spacing >= {minAllowedDistance}m, water/river clearance, building clearance, and target count of {targetCount}...");

        foreach (var tree in treesToRemove)
        {
            if (tree != null)
                Undo.DestroyObjectImmediate(tree.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[FixTreeOverlap] Balancing complete! Clean trees remaining: {t.childCount}. Scene saved.");
    }
}
