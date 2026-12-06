using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SetupAllItemIcons
{
    private const string ICON_DIR = "Assets/Art/Textures/Items";

    static SetupAllItemIcons()
    {
        EditorApplication.delayCall += AutoGenerate;
    }

    private static void AutoGenerate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        GenerateAndAssignAllIcons();
    }

    [MenuItem("Tools/Ashbound/🎨 Generate All Item Icons & Setup")]
    public static void GenerateAndAssignAllIcons()
    {
        if (!Directory.Exists(ICON_DIR))
        {
            Directory.CreateDirectory(ICON_DIR);
        }

        bool anyCreated = false;

        // 1. Pickaxes
        anyCreated |= CreateIcon("stone_pickaxe_icon.png", DrawPickaxe(new Color(0.6f, 0.6f, 0.64f)));
        anyCreated |= CreateIcon("iron_pickaxe_icon.png", DrawPickaxe(new Color(0.85f, 0.88f, 0.95f)));

        // 2. Axes
        anyCreated |= CreateIcon("stone_axe_icon.png", DrawAxe(new Color(0.62f, 0.62f, 0.65f)));
        anyCreated |= CreateIcon("iron_axe_icon.png", DrawAxe(new Color(0.88f, 0.9f, 0.95f)));

        // 3. Shovel & Sword & Torch
        anyCreated |= CreateIcon("shovel_icon.png", DrawShovel());
        anyCreated |= CreateIcon("iron_sword_icon.png", DrawSword());
        anyCreated |= CreateIcon("torch_icon.png", DrawTorch());

        // 4. Meats
        anyCreated |= CreateIcon("clean_meat_icon.png", DrawMeat(new Color(0.88f, 0.42f, 0.35f)));
        anyCreated |= CreateIcon("cooked_meat_icon.png", DrawMeat(new Color(0.65f, 0.3f, 0.12f)));
        anyCreated |= CreateIcon("corrupted_meat_icon.png", DrawMeat(new Color(0.45f, 0.15f, 0.52f)));

        // 5. Wood & Stick & Leaves & Fiber & Rope
        anyCreated |= CreateIcon("wood_icon.png", DrawWoodLog());
        anyCreated |= CreateIcon("stick_icon.png", DrawStick());
        anyCreated |= CreateIcon("leaves_icon.png", DrawLeaves());
        anyCreated |= CreateIcon("fiber_icon.png", DrawFiber());
        anyCreated |= CreateIcon("rope_icon.png", DrawRope());

        // 6. Stone, Rock, Coal, Iron Ore, Iron Ingot
        anyCreated |= CreateIcon("stone_icon.png", DrawStone(new Color(0.62f, 0.62f, 0.65f)));
        anyCreated |= CreateIcon("rock_icon.png", DrawStone(new Color(0.52f, 0.52f, 0.55f)));
        anyCreated |= CreateIcon("rare_stone_icon.png", DrawStone(new Color(0.35f, 0.65f, 0.85f)));
        anyCreated |= CreateIcon("coal_icon.png", DrawCoal());
        anyCreated |= CreateIcon("iron_ore_icon.png", DrawIronOre());
        anyCreated |= CreateIcon("iron_ingot_icon.png", DrawIronIngot());

        // 7. Stations
        anyCreated |= CreateIcon("campfire_icon.png", DrawCampfire());
        anyCreated |= CreateIcon("crafting_table_icon.png", DrawCraftingTable());
        anyCreated |= CreateIcon("furnace_icon.png", DrawFurnace());
        anyCreated |= CreateIcon("storage_chest_icon.png", DrawChest());

        // 8. Shields & Armor
        anyCreated |= CreateIcon("wooden_shield_icon.png", DrawShield(new Color(0.55f, 0.35f, 0.18f)));
        anyCreated |= CreateIcon("iron_shield_icon.png", DrawShield(new Color(0.78f, 0.82f, 0.88f)));
        anyCreated |= CreateIcon("bone_helmet_icon.png", DrawHelmet(new Color(0.92f, 0.9f, 0.82f)));
        anyCreated |= CreateIcon("iron_helmet_icon.png", DrawHelmet(new Color(0.8f, 0.84f, 0.9f)));
        anyCreated |= CreateIcon("leather_chest_icon.png", DrawArmor(new Color(0.55f, 0.35f, 0.2f)));
        anyCreated |= CreateIcon("iron_chest_icon.png", DrawArmor(new Color(0.8f, 0.84f, 0.9f)));

        AssetDatabase.Refresh();

        // Configure TextureImporters
        string[] allIconFiles = Directory.GetFiles(ICON_DIR, "*.png");
        foreach (string file in allIconFiles)
        {
            string assetPath = file.Replace("\\", "/");
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        // Link icons to ScriptableObjects
        LinkItem("stone_pickaxe", "stone_pickaxe_icon.png");
        LinkItem("iron_pickaxe", "iron_pickaxe_icon.png");
        LinkItem("stone_axe", "stone_axe_icon.png");
        LinkItem("iron_axe", "iron_axe_icon.png");
        LinkItem("shovel", "shovel_icon.png");
        LinkItem("iron_sword", "iron_sword_icon.png");
        LinkItem("torch", "torch_icon.png");

        LinkItem("clean_meat", "clean_meat_icon.png");
        LinkItem("cooked_meat", "cooked_meat_icon.png");
        LinkItem("corrupted_meat", "corrupted_meat_icon.png");

        LinkItem("wood", "wood_icon.png");
        LinkItem("stick", "stick_icon.png");
        LinkItem("leaves", "leaves_icon.png");
        LinkItem("fiber", "fiber_icon.png");
        LinkItem("rope", "rope_icon.png");

        LinkItem("stone", "stone_icon.png");
        LinkItem("rock", "rock_icon.png");
        LinkItem("rare_stone", "rare_stone_icon.png");
        LinkItem("coal", "coal_icon.png");
        LinkItem("iron_ore", "iron_ore_icon.png");
        LinkItem("iron_ingot", "iron_ingot_icon.png");

        LinkItem("campfire_item", "campfire_icon.png");
        LinkItem("crafting_table", "crafting_table_icon.png");
        LinkItem("furnace_item", "furnace_icon.png");
        LinkItem("storage_chest", "storage_chest_icon.png");

        LinkItem("wooden_shield", "wooden_shield_icon.png");
        LinkItem("iron_shield", "iron_shield_icon.png");
        LinkItem("bone_helmet", "bone_helmet_icon.png");
        LinkItem("iron_helmet", "iron_helmet_icon.png");
        LinkItem("leather_chest", "leather_chest_icon.png");
        LinkItem("iron_chest", "iron_chest_icon.png");

        AssetDatabase.SaveAssets();
        Debug.Log("[SetupAllItemIcons] Successfully configured all item icons and linked to ItemData!");
    }

    private static void LinkItem(string itemId, string iconName)
    {
        string itemPath = $"Assets/ScriptableObjects/Items/{itemId}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
        if (item == null) return;

        string iconPath = $"{ICON_DIR}/{iconName}";
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (sp != null)
        {
            item.icon = sp;
            EditorUtility.SetDirty(item);
        }
    }

    private static bool CreateIcon(string fileName, Texture2D tex)
    {
        string fullPath = Path.Combine(ICON_DIR, fileName);
        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(fullPath, bytes);
        Object.DestroyImmediate(tex);
        return true;
    }

    // -------------------------------------------------------------
    // PROCEDURAL ICON GENERATORS (128x128 Stylized Sprites)
    // -------------------------------------------------------------
    private static Texture2D NewTex()
    {
        Texture2D t = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
                t.SetPixel(x, y, clear);
        return t;
    }

    private static void DrawCircle(Texture2D t, int cx, int cy, int r, Color c)
    {
        int r2 = r * r;
        for (int y = cy - r; y <= cy + r; y++)
        {
            if (y < 0 || y >= 128) continue;
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || x >= 128) continue;
                int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 <= r2)
                {
                    float alpha = d2 > (r - 1) * (r - 1) ? 0.6f : 1f;
                    Color cur = t.GetPixel(x, y);
                    Color blended = Color.Lerp(cur, c, c.a * alpha);
                    blended.a = Mathf.Max(cur.a, c.a * alpha);
                    t.SetPixel(x, y, blended);
                }
            }
        }
    }

    private static void DrawCapsule(Texture2D t, Vector2 p1, Vector2 p2, float radius, Color c)
    {
        int minX = Mathf.Clamp((int)(Mathf.Min(p1.x, p2.x) - radius), 0, 127);
        int maxX = Mathf.Clamp((int)(Mathf.Max(p1.x, p2.x) + radius), 0, 127);
        int minY = Mathf.Clamp((int)(Mathf.Min(p1.y, p2.y) - radius), 0, 127);
        int maxY = Mathf.Clamp((int)(Mathf.Max(p1.y, p2.y) + radius), 0, 127);

        Vector2 d = p2 - p1;
        float lenSq = d.sqrMagnitude;
        float rSq = radius * radius;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 pt = new Vector2(x, y);
                float param = lenSq > 0.001f ? Vector2.Dot(pt - p1, d) / lenSq : 0f;
                param = Mathf.Clamp01(param);
                Vector2 closest = p1 + param * d;
                float distSq = (pt - closest).sqrMagnitude;
                if (distSq <= rSq)
                {
                    float edge = 1f - Mathf.Sqrt(distSq) / radius;
                    float a = Mathf.Clamp01(edge * 3f);
                    Color cur = t.GetPixel(x, y);
                    Color blend = Color.Lerp(cur, c, a * c.a);
                    blend.a = Mathf.Max(cur.a, a * c.a);
                    t.SetPixel(x, y, blend);
                }
            }
        }
    }

    private static Texture2D DrawPickaxe(Color headColor)
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.48f, 0.3f, 0.16f);
        // Diagonal handle
        DrawCapsule(t, new Vector2(24, 24), new Vector2(98, 98), 5.5f, wood);
        DrawCapsule(t, new Vector2(24, 24), new Vector2(98, 98), 4f, new Color(0.62f, 0.4f, 0.22f));

        // Curved head
        DrawCapsule(t, new Vector2(65, 110), new Vector2(100, 100), 7f, headColor);
        DrawCapsule(t, new Vector2(100, 100), new Vector2(115, 75), 6.5f, headColor);
        DrawCapsule(t, new Vector2(65, 110), new Vector2(50, 112), 4.5f, headColor * 1.15f);
        DrawCapsule(t, new Vector2(115, 75), new Vector2(118, 62), 4f, headColor * 1.15f);

        // Center binding
        DrawCircle(t, 95, 95, 8, new Color(0.3f, 0.3f, 0.32f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawAxe(Color bladeColor)
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.45f, 0.28f, 0.14f);
        // Handle
        DrawCapsule(t, new Vector2(28, 22), new Vector2(94, 94), 5.5f, wood);
        DrawCapsule(t, new Vector2(28, 22), new Vector2(94, 94), 3.8f, new Color(0.6f, 0.38f, 0.2f));

        // Axe head
        DrawCapsule(t, new Vector2(80, 80), new Vector2(110, 105), 8f, bladeColor);
        DrawCapsule(t, new Vector2(110, 105), new Vector2(118, 85), 7f, bladeColor * 1.15f);
        DrawCapsule(t, new Vector2(80, 80), new Vector2(72, 92), 6f, bladeColor * 0.85f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawShovel()
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.5f, 0.32f, 0.18f);
        Color metal = new Color(0.72f, 0.75f, 0.82f);
        DrawCapsule(t, new Vector2(22, 22), new Vector2(85, 85), 4.5f, wood);
        // Handle T-grip
        DrawCapsule(t, new Vector2(16, 28), new Vector2(28, 16), 5f, wood);
        // Blade
        DrawCapsule(t, new Vector2(85, 85), new Vector2(108, 108), 12f, metal);
        DrawCapsule(t, new Vector2(95, 115), new Vector2(115, 95), 10f, metal * 1.1f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawSword()
    {
        Texture2D t = NewTex();
        Color blade = new Color(0.85f, 0.88f, 0.95f);
        Color hilt = new Color(0.82f, 0.65f, 0.2f);
        Color handle = new Color(0.3f, 0.2f, 0.12f);
        // Handle
        DrawCapsule(t, new Vector2(24, 24), new Vector2(40, 40), 5f, handle);
        // Pommel
        DrawCircle(t, 22, 22, 6, hilt);
        // Guard
        DrawCapsule(t, new Vector2(34, 52), new Vector2(52, 34), 6f, hilt);
        // Blade
        DrawCapsule(t, new Vector2(46, 46), new Vector2(106, 106), 6f, blade);
        DrawCapsule(t, new Vector2(100, 100), new Vector2(114, 114), 3.5f, blade * 1.15f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawTorch()
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.42f, 0.25f, 0.12f);
        DrawCapsule(t, new Vector2(30, 24), new Vector2(75, 75), 6f, wood);
        // Flame glow
        DrawCircle(t, 84, 86, 24, new Color(1f, 0.4f, 0f, 0.35f));
        DrawCircle(t, 84, 86, 16, new Color(1f, 0.6f, 0.05f, 0.75f));
        DrawCircle(t, 82, 88, 10, new Color(1f, 0.92f, 0.3f, 0.95f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawMeat(Color meatColor)
    {
        Texture2D t = NewTex();
        Color bone = new Color(0.96f, 0.94f, 0.88f);
        // Bone shaft
        DrawCapsule(t, new Vector2(34, 34), new Vector2(62, 62), 6f, bone);
        // Bone knobby ends
        DrawCircle(t, 28, 38, 7, bone);
        DrawCircle(t, 38, 28, 7, bone);

        // Meat drumstick body
        DrawCircle(t, 78, 78, 26, meatColor);
        DrawCircle(t, 86, 82, 20, meatColor * 1.1f);
        DrawCapsule(t, new Vector2(55, 55), new Vector2(80, 80), 18f, meatColor);
        t.Apply();
        return t;
    }

    private static Texture2D DrawWoodLog()
    {
        Texture2D t = NewTex();
        Color bark = new Color(0.45f, 0.27f, 0.14f);
        Color inner = new Color(0.78f, 0.62f, 0.4f);
        DrawCapsule(t, new Vector2(32, 42), new Vector2(96, 86), 18f, bark);
        DrawCapsule(t, new Vector2(34, 44), new Vector2(94, 84), 15f, new Color(0.52f, 0.32f, 0.17f));
        // End ring
        DrawCircle(t, 32, 42, 16, inner);
        DrawCircle(t, 32, 42, 10, inner * 0.85f);
        DrawCircle(t, 32, 42, 4, inner * 0.7f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawStick()
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.52f, 0.36f, 0.2f);
        DrawCapsule(t, new Vector2(25, 25), new Vector2(102, 102), 4.5f, wood);
        DrawCapsule(t, new Vector2(55, 55), new Vector2(82, 60), 3.5f, wood);
        t.Apply();
        return t;
    }

    private static Texture2D DrawStone(Color stoneColor)
    {
        Texture2D t = NewTex();
        DrawCircle(t, 64, 60, 36, stoneColor);
        DrawCircle(t, 55, 68, 28, stoneColor * 1.12f);
        DrawCircle(t, 75, 52, 24, stoneColor * 0.82f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawCoal()
    {
        Texture2D t = NewTex();
        Color dark = new Color(0.18f, 0.18f, 0.2f);
        Color highlight = new Color(0.35f, 0.35f, 0.38f);
        DrawCircle(t, 64, 60, 34, dark);
        DrawCircle(t, 52, 66, 24, highlight);
        DrawCircle(t, 76, 52, 22, dark * 0.8f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawIronOre()
    {
        Texture2D t = NewTex();
        Color stone = new Color(0.48f, 0.48f, 0.52f);
        Color ironSpeck = new Color(0.88f, 0.78f, 0.65f);
        DrawCircle(t, 64, 60, 34, stone);
        DrawCircle(t, 52, 68, 26, stone * 1.1f);
        // Metallic flecks
        DrawCircle(t, 60, 68, 8, ironSpeck);
        DrawCircle(t, 78, 56, 7, ironSpeck);
        DrawCircle(t, 52, 48, 6, ironSpeck);
        t.Apply();
        return t;
    }

    private static Texture2D DrawIronIngot()
    {
        Texture2D t = NewTex();
        Color metal = new Color(0.8f, 0.83f, 0.9f);
        Color light = new Color(0.95f, 0.97f, 1f);
        Color shadow = new Color(0.6f, 0.63f, 0.7f);

        DrawCapsule(t, new Vector2(30, 50), new Vector2(98, 50), 16f, shadow);
        DrawCapsule(t, new Vector2(32, 65), new Vector2(96, 65), 14f, metal);
        DrawCapsule(t, new Vector2(38, 72), new Vector2(90, 72), 8f, light);
        t.Apply();
        return t;
    }

    private static Texture2D DrawLeaves()
    {
        Texture2D t = NewTex();
        Color green = new Color(0.28f, 0.72f, 0.25f);
        Color lightGreen = new Color(0.45f, 0.88f, 0.35f);
        DrawCircle(t, 50, 50, 20, green);
        DrawCircle(t, 78, 60, 22, green * 0.9f);
        DrawCircle(t, 60, 78, 24, lightGreen);
        t.Apply();
        return t;
    }

    private static Texture2D DrawFiber()
    {
        Texture2D t = NewTex();
        Color gold = new Color(0.82f, 0.7f, 0.32f);
        DrawCapsule(t, new Vector2(32, 32), new Vector2(96, 96), 4f, gold);
        DrawCapsule(t, new Vector2(32, 96), new Vector2(96, 32), 4f, gold * 0.85f);
        DrawCapsule(t, new Vector2(64, 25), new Vector2(64, 103), 4f, gold * 1.1f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawRope()
    {
        Texture2D t = NewTex();
        Color rope = new Color(0.72f, 0.58f, 0.36f);
        DrawCircle(t, 64, 64, 32, rope);
        DrawCircle(t, 64, 64, 22, new Color(0, 0, 0, 0));
        DrawCircle(t, 76, 52, 10, rope * 1.15f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawCampfire()
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.42f, 0.25f, 0.12f);
        // Logs base
        DrawCapsule(t, new Vector2(25, 34), new Vector2(103, 34), 8f, wood);
        DrawCapsule(t, new Vector2(34, 26), new Vector2(94, 42), 7f, wood * 0.85f);
        // Flame
        DrawCircle(t, 64, 70, 28, new Color(1f, 0.35f, 0f, 0.5f));
        DrawCircle(t, 64, 70, 20, new Color(1f, 0.65f, 0.05f, 0.85f));
        DrawCircle(t, 64, 74, 12, new Color(1f, 0.95f, 0.4f, 1f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawCraftingTable()
    {
        Texture2D t = NewTex();
        Color top = new Color(0.68f, 0.48f, 0.28f);
        Color leg = new Color(0.42f, 0.26f, 0.14f);
        // Legs
        DrawCapsule(t, new Vector2(35, 26), new Vector2(35, 65), 6f, leg);
        DrawCapsule(t, new Vector2(93, 26), new Vector2(93, 65), 6f, leg);
        // Tabletop
        DrawCapsule(t, new Vector2(22, 75), new Vector2(106, 75), 14f, top);
        DrawCapsule(t, new Vector2(26, 80), new Vector2(102, 80), 8f, top * 1.15f);
        t.Apply();
        return t;
    }

    private static Texture2D DrawFurnace()
    {
        Texture2D t = NewTex();
        Color stone = new Color(0.55f, 0.55f, 0.58f);
        DrawCircle(t, 64, 60, 36, stone);
        // Fire cavity
        DrawCircle(t, 64, 52, 18, new Color(0.18f, 0.12f, 0.1f));
        DrawCircle(t, 64, 50, 12, new Color(1f, 0.55f, 0.05f));
        DrawCircle(t, 64, 48, 6, new Color(1f, 0.95f, 0.3f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawChest()
    {
        Texture2D t = NewTex();
        Color wood = new Color(0.58f, 0.38f, 0.2f);
        Color gold = new Color(0.9f, 0.75f, 0.25f);
        DrawCapsule(t, new Vector2(32, 45), new Vector2(96, 45), 18f, wood);
        DrawCapsule(t, new Vector2(32, 70), new Vector2(96, 70), 16f, wood * 1.1f);
        // Latch
        DrawCircle(t, 64, 58, 6, gold);
        t.Apply();
        return t;
    }

    private static Texture2D DrawShield(Color baseColor)
    {
        Texture2D t = NewTex();
        DrawCircle(t, 64, 64, 34, baseColor);
        DrawCircle(t, 64, 64, 28, baseColor * 1.15f);
        DrawCircle(t, 64, 64, 12, new Color(0.4f, 0.4f, 0.42f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawHelmet(Color color)
    {
        Texture2D t = NewTex();
        DrawCircle(t, 64, 68, 30, color);
        DrawCapsule(t, new Vector2(40, 52), new Vector2(88, 52), 10f, color * 0.85f);
        // Eye slit
        DrawCapsule(t, new Vector2(48, 64), new Vector2(80, 64), 4f, new Color(0.12f, 0.12f, 0.15f));
        t.Apply();
        return t;
    }

    private static Texture2D DrawArmor(Color color)
    {
        Texture2D t = NewTex();
        DrawCircle(t, 64, 68, 30, color);
        DrawCapsule(t, new Vector2(36, 42), new Vector2(92, 42), 14f, color * 0.9f);
        DrawCapsule(t, new Vector2(30, 78), new Vector2(98, 78), 12f, color * 1.1f);
        t.Apply();
        return t;
    }
}
