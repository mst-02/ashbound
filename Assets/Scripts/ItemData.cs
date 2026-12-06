using UnityEngine;

public enum ItemCategory
{
    Resource,
    Fuel,
    Consumable,
    Material,
    Special,
    Tool,
    Weapon,
    Armor,
    Building
}

public enum EquipmentSlotType
{
    None,
    MainHand,
    OffHand,
    Head,
    Chest
}

public enum MeatSpecies
{
    None,
    Poultry,
    Fish,
    Beef,
    Game
}

public enum MeatState
{
    None,
    Raw,
    Cooked,
    Dried,
    Corrupted
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "Ashbound/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Basic Information")]
    public string itemId;
    public string itemName;
    [TextArea(2, 4)]
    public string description;
    public Sprite icon;
    public ItemCategory category = ItemCategory.Resource;
    public int maxStackSize = 99;

    [Header("Fuel Properties")]
    public bool isFuel = false;
    [Tooltip("Amount of fuel this item restores to the Campfire.")]
    public float fuelValue = 0f;

    [Header("Equipment & Combat Properties")]
    public EquipmentSlotType equipmentSlot = EquipmentSlotType.None;
    public float armorDefense = 0f;
    public float toolAttackPower = 0f;

    [Header("Consumable Properties")]
    public bool isConsumable = false;
    public float healthRestored = 0f;
    public float hungerRestored = 0f;
    public float thirstRestored = 0f;
    public float sanityRestored = 0f;

    [Header("Meat Classification (4 Species + Night Corruption)")]
    public MeatSpecies meatSpecies = MeatSpecies.None;
    public MeatState meatState = MeatState.None;

    [Header("Special Attributes")]
    [Tooltip("Whether this is the Rare Revive Stone used for fallen players.")]
    public bool isReviveStone = false;
    public GameObject worldDropPrefab;
}
