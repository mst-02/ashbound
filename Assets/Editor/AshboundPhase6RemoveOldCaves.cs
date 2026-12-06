using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Step 6.1 Cleanup Tool:
/// Removes the 3 legacy cave hierarchies ('cave', 'cave 1', 'cave 2'), legacy scene transition
/// objects, and obsolete cave blockers from SampleScene.unity cleanly.
/// </summary>
public static class AshboundPhase6RemoveOldCaves
{
    [MenuItem("Tools/Ashbound/Step 6.1: Remove 3 Old Caves From SampleScene")]
    public static void RemoveOldCavesMenu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

        var toDelete = new List<GameObject>();
        GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);

        foreach (GameObject go in allObjects)
        {
            if (go == null) continue;
            string n = go.name.Trim().ToLowerInvariant();
            if (n == "cave" || n == "cave 1" || n == "cave 2" || n == "cave1" || n == "cave2" ||
                n.Contains("scenetransitionmanager") || n.Contains("caveentranceblocker"))
            {
                toDelete.Add(go);
            }
        }

        int removedCount = 0;
        foreach (GameObject go in toDelete)
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                removedCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[AshboundPhase6RemoveOldCaves] Removed {removedCount} legacy cave / transition objects from SampleScene.unity!");
    }
}
