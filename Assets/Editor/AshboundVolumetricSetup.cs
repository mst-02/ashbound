using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editor setup utility for MIT-licensed URP Volumetric Fog (com.cqf.urpvolumetricfog).
/// Attaches VolumetricFogRendererFeature cleanly to PC_Renderer.asset (leaving Mobile_Renderer lightweight for Low tier)
/// and ensures URP Post-Processing & Depth requirements are properly serialized for Standalone Windows64 builds.
/// </summary>
public static class AshboundVolumetricSetup
{
    private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
    private const string PcPipelinePath = "Assets/Settings/PC_RPAsset.asset";

    [MenuItem("Tools/Ashbound/Setup URP Volumetric Fog")]
    public static void SetupMenu()
    {
        EnsureVolumetricFogFeature(silent: false);
    }

    public static void EnsureVolumetricFogFeature(bool silent = false)
    {
        ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
        if (rendererData == null)
        {
            if (!silent) Debug.LogWarning($"[AshboundVolumetricSetup] Could not find renderer asset at {PcRendererPath}");
            return;
        }

        bool dirty = false;
        VolumetricFogRendererFeature existing = null;
        if (rendererData.rendererFeatures != null)
        {
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is VolumetricFogRendererFeature vf)
                {
                    existing = vf;
                    break;
                }
            }
        }

        if (existing == null)
        {
            VolumetricFogRendererFeature feature = ScriptableObject.CreateInstance<VolumetricFogRendererFeature>();
            feature.name = nameof(VolumetricFogRendererFeature);
            feature.SetActive(true);
            feature.Create();

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            SerializedObject so = new SerializedObject(rendererData);
            so.Update();
            SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
            SerializedProperty mapProp = so.FindProperty("m_RendererFeaturesMap");
            if (featuresProp != null && mapProp != null)
            {
                featuresProp.arraySize++;
                featuresProp.GetArrayElementAtIndex(featuresProp.arraySize - 1).objectReferenceValue = feature;
                mapProp.arraySize++;
                mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                rendererData.rendererFeatures.Add(feature);
            }

            dirty = true;
            if (!silent) Debug.Log("[AshboundVolumetricSetup] Added VolumetricFogRendererFeature to PC_Renderer.asset.");
        }
        else
        {
            if (!existing.isActive)
            {
                existing.SetActive(true);
                dirty = true;
            }
            // Refresh serialized Hidden/DownsampleDepth and Hidden/VolumetricFog shader references
            existing.Create();
            EditorUtility.SetDirty(existing);
        }

        if (dirty)
        {
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcPipelinePath);
        if (pcRp != null)
        {
            bool rpChanged = false;
            if (!pcRp.supportsHDR) { pcRp.supportsHDR = true; rpChanged = true; }
            if (!pcRp.supportsCameraDepthTexture) { pcRp.supportsCameraDepthTexture = true; rpChanged = true; }
            if (rpChanged) EditorUtility.SetDirty(pcRp);
        }

        AssetDatabase.SaveAssets();
        if (!silent) Debug.Log("[AshboundVolumetricSetup] URP Volumetric Fog verification complete.");
    }
}
