using UnityEngine;

public enum BuildableCategory
{
    Traps,
    Buildings,
    Weapons,
    Decorations,
    Utilities
}

/// <summary>
/// Defines a buildable item shown in the Guide Book.
/// Contains display info, required resources, and the prefab to place.
/// </summary>
[CreateAssetMenu(fileName = "NewBuildable", menuName = "Ashbound/Buildable Data")]
public class BuildableData : ScriptableObject
{
    [Header("Display Info")]
    public string buildableName;
    public string buildableId;
    [TextArea(3, 6)]
    public string description;
    public Sprite icon;
    public BuildableCategory category = BuildableCategory.Buildings;

    [Header("Resource Requirements")]
    public ResourceRequirement[] requirements;

    [Header("Prefab")]
    [Tooltip("The final built structure prefab.")]
    public GameObject builtPrefab;

    [Tooltip("Optional ghost/blueprint preview prefab. If null, built prefab is used with transparent material.")]
    public GameObject ghostPrefab;

    [Header("Placement Settings")]
    public Vector3 placementOffset = Vector3.zero;
    public bool snapToGround = true;
    public float placementRange = 8f;

    [Tooltip("If true, aligns structure rotation to match the terrain slope normal (ideal for traps, floors, ground pads). If false, remains upright (ideal for walls, towers).")]
    public bool alignToSlope = false;

    [Tooltip("Extra clearance distance above ground to prevent any clipping on uneven terrain.")]
    public float groundClearance = 0.05f;
}

[System.Serializable]
public class ResourceRequirement
{
    public ItemData item;
    public int amount;
}
