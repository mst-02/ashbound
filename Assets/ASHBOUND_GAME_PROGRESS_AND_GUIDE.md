# ASHBOUND — SURVIVAL
## Comprehensive Game Architecture, Progress Record & Survival Guide

> **Engine:** Unity 6 (URP 3D)  
> **Genre:** First-Person Stylized Supernatural Survival (Single-Player & 4-Player Co-Op)  
> **Art Direction:** Dark Grim Survival • Sacred Holy Embers vs. Void Darkness • Nordic/Gothic Textures  

---

## 1. Executive Summary & Design Vision

In **ASHBOUND**, survivors are stranded on an ancient forsaken island consumed by supernatural mist and mutating darkness. Survival is anchored by the **Sacred Campfire**—a supernatural beacon that repels night beasts, preserves sanity, and allows fallen survivors to recover. The ultimate objective is to survive the escalating 10-day cycle, upgrade crafting stations, defend against the Day 10 climax horde, and escape aboard the rescue ship.

---

## 2. Master Progress Record: All 8 Stages Breakdown

### 🌅 Stage 1: Day/Night Cycle & 10-Day Progression
* **Scripts:** `DayNightCycle.cs`, `UIManager.cs`
* **Mechanics:**
  - 24-minute full orbital cycle with 4 distinct phases:
    1. **Clear Day (06:00 - 18:00):** Gentle sunlight, calm wildlife.
    2. **Sunset / Dusk (18:00 - 20:00):** Orange-crimson sky, danger warning, beast mutation onset.
    3. **Dark Night (20:00 - 04:00):** Pitch black void, ferocious mutated predators, safe only within campfire light.
    4. **Sunrise / Dawn (04:00 - 06:00):** Calming animals, fog clearing.
  - **Circular Clock Dial Widget:** 54x54 circular dial at top-center with a 360-degree rotating gold needle (`clockDialNeedle`) and dynamic phase icon (`☀️`, `🌅`, `🌙`, `🌄`).
  - **10-Day Progression:** `DAY 01 / 10` counter badge at top-center.

### 🎒 Stage 2: Modular Inventory, Items & Equipment Paperdoll
* **Scripts:** `Inventory.cs`, `ItemData.cs`, `UIManager.cs`, `PlayerCombat.cs`, `PlayerStats.cs`, `UIDragHandler.cs`
* **Mechanics:**
  - 16-slot main inventory grid + 6-slot hotbar (`[1]` to `[6]`).
  - **Drag-and-Drop & Hotbar Assignment:**
    - Drag items from inventory grid into Hotbar slots 1–6 (or rearrange between hotbar slots).
    - Drag crafting recipes directly onto inventory/hotbar to craft immediately; provides prompt alerts if resources are missing (`⚠️ Missing resources: [Resource]!`).
  - **First-Person Held Visuals & Weapon In-Hand:**
    - Procedural 3D hand visualizer anchored to camera (`Camera.main/HeldItemRoot`).
    - Visually renders held item based on selected hotbar slot:
      - 🪓 **Stone/Iron Axe:** Wooden handle with shaped axe head and blade.
      - ⛏️ **Pickaxe:** Handle with dual-pointed pick head.
      - 🗡️ **Sword:** Grip, guard, and steel blade.
      - 🛡️ **Shield:** Sturdy wooden/iron buckler held in defensive position.
      - 🍖 **Meat / Consumable:** Food chunk held in hand.
    - Smooth weapon swing animation on LMB; defensive shield raise posture on RMB; biting/eating animation when consuming food.
  - **Equipped / Hotbar Actions:**
    - **LMB (Hold or Click):** Continuous melee attack/harvest at weapon attack speed.
    - **RMB (Food):** Eats food over 1.2s; restores hunger; if hunger is full, restores health.
    - **RMB (Shield):** Raises shield to block incoming attacks, mitigating 75% of incoming damage.
    - **Mouse Scroll / Keys 1–6:** Switch active hotbar slot.
  - **Equipment Paperdoll Frame (3-Column Layout):**
    - **Left Column:** 🪖 Head/Helmet slot and 🛡️ Chest/Body Armor slot.
    - **Center Column:**
      - Title: `🧍 SURVIVOR`
      - Dedicated **Character Preview Frame** with hero mannequin silhouette (`Assets/UI/Sprites/survivor_silhouette.png`) and real-time gear visual overlays (`headGearOverlay`, `chestGearOverlay`, `weaponGearOverlay`, `shieldGearOverlay`).
      - Live Stats Capsule: `🛡️ Defense: +X` and `⚔️ Attack: Y`.
    - **Right Column:** 🗡️ Main-Hand weapon/tool slot and 🛡️ Off-Hand shield/torch slot.
  - **Dynamic Combat & Damage Mitigation:**
    - Equipped armor reduces incoming damage: `finalDamage = rawDamage * (100 / (100 + armorDefense))`.
    - Blocking with shield further mitigates 75% of remaining damage.
    - Equipped weapon adds bonus attack damage to player melee attacks.

### 🔥 Stage 3: Sacred Campfire & Warning Alert System
* **Scripts:** `Campfire.cs`, `IInteractable.cs`, `IUpgradable.cs`
* **Mechanics:**
  - 4 Progressive Levels:
    - **Lv 1:** 100 fuel max (60s burn time, 8m safe light radius).
    - **Lv 2:** 120 fuel max (120s burn time, 12m safe light radius).
    - **Lv 3:** 150 fuel max (240s burn time, 16m safe light radius).
    - **Lv 4 (Max):** 180 fuel max (480s burn time, 20m safe light radius).
  - Feeding fuel with item values: Leaves (+2), Wood (+15), Dry Wood (+20), Coal (+25), Oil Flask (+30), Special Fuel (+40).
  - Threshold alert states:
    - `> 30%`: Golden flame fill.
    - `20% - 30%`: Warning amber fill.
    - `10% - 20%`: Bright orange alert fill.
    - `<= 10%`: Blood-crimson flashing alert with screen vignette pulse.
    - `0%`: Extinguished ash gray.

### 💀 Stage 4: Downed, Revive & Soul Resuscitation
* **Scripts:** `PlayerStats.cs`, `UIManager.cs`
* **Mechanics:**
  - When Health reaches 0, player enters `Downed` crawl state (slowed movement, heavy screen desaturation).
  - **Safe Flame Downed (Near Fire):** 30s countdown rescue window. Allies can revive freely or player can self-recover.
  - **Void Darkness Downed (Far from Fire):** Death imminent unless a **Rare Revive Stone** is consumed.

### ⚒️ Stage 5: Crafting Stations & Survival Guide Book
* **Scripts:** `CraftingManager.cs`, `CraftingRecipe.cs`, `CraftingStation.cs`, `UIManager.cs`, `UIDragHandler.cs`
* **Mechanics:**
  - 5 Crafting Stations:
    1. **HandCrafting (Pocket):** Torches, Wooden Clubs, Basic Tools, Campfire.
    2. **Crafting Table (Worktable):** Stone & Iron Axes, Pickaxes, Swords, Shields, Armor, Wooden Barricades.
    3. **Smelting Furnace:** Smelts Iron Ore + Coal into Iron Ingots.
    4. **Purification Station:** Cleanses Corrupted Meat into Clean Meat; produces Herbal Bandages.
    5. **Fuel Processor:** Converts Wood & Fiber into Refined Fuel / Oil Flasks.
  - **Survival Guide Book & Catalog Mode:**
    - Dedicated `📖 GUIDE` tab in the Crafting modal displaying all recipes in the game.
    - Displays station requirements (`✋Pocket`, `⚒️Table`, `🔥Furnace`, `⚗️Purifier`, `⚡FuelProc`), clear ingredient counts with `✓` / `✗` indicators, and craft buttons.

### 🐺 Stage 6: Wildlife, Mutated Beasts & Holy Barrier
* **Scripts:** `MonsterAI.cs`, `WorldPickup.cs`
* **Mechanics:**
  - Daytime: Passive forest wildlife with natural wander & grazing idle pauses (waits 3.5–7 seconds at patrol points before moving).
  - Night / Dusk: Mutates into aggressive shadow beasts with glowing red eyes and increased attack power.
  - **Campfire Holy Barrier:** Mutated beasts strictly cannot enter the active light radius of the Sacred Campfire.
  - **Loot Drops:** Defeated beasts drop Corrupted Meat (night) or Clean Meat (day).

### 🌊 Stage 7: Tides & Dynamic Cave Entrances
* **Scripts:** `TideSystem.cs`, `CaveEntrance.cs`, `RareStoneSpawner.cs`
* **Mechanics:**
  - Cyclic low, rising, and high ocean tides.
  - Low Tide exposes hidden sea caves containing Rare Revive Stones and rich mineral veins.
  - High Tide floods sea caves (submerging entrances).
  - Buried Cave entrances require a Pickaxe to excavate rubble.

### 🚢 Stage 8: Day 10 Climax & Rescue Ship Escape
* **Scripts:** `Day10EscapeManager.cs`, `RescueShip.cs`, `UIManager.cs`
* **Mechanics:**
  - Reaching Day 10 initiates the final survival climax.
  - Enraged beast hordes assault the Sacred Campfire.
  - Survivors must defend the flame for 2 minutes until the Rescue Ship docks at the beach.
  - Boarding the ship triggers the grand **Victory Summary Screen** displaying days survived, final campfire level, and evacuation victory.

---

## 3. Complete Script Directory

| Script | Location | Key Functionality |
| :--- | :--- | :--- |
| `Campfire.cs` | `Assets/Scripts/` | Fuel consumption, burn timer, 4 levels upgrade, safe light radius, fire alerts. |
| `DayNightCycle.cs` | `Assets/Scripts/` | 24-minute orbital cycle, 4 time phases, 10-day counter, realistic daylight sun arc & ground lighting. |
| `PlayerStats.cs` | `Assets/Scripts/` | Health, hunger (0.15/s balanced), thirst (0.25/s), stamina, sanity, armor mitigation, shield blocking, downed crawl state. |
| `PlayerCombat.cs` | `Assets/Scripts/` | Melee attacks (hold LMB continuous swing), RMB eating & shield blocking, 3D held-item visualizer, hotbar scrolling. |
| `PlayerMovement.cs` | `Assets/Scripts/` | First-person character controller, walking, sprinting, jumping. |
| `MouseLook.cs` | `Assets/Scripts/` | Mouse camera rotation; pauses when UI cursor is active. |
| `PlayerInteraction.cs`| `Assets/Scripts/` | Contextual `[E]` interact and `[F]` upgrade detection via raycasts. |
| `Inventory.cs` | `Assets/Scripts/` | 16-slot bag, 6-slot hotbar, starter stone axe, 4 equipment slots, item adding/removing, armor/attack totals. |
| `UIDragHandler.cs` | `Assets/Scripts/` | Drag-and-drop support for inventory slots, hotbar slots, and dragging recipes into hotbar/bag. |
| `ItemData.cs` | `Assets/Scripts/` | ScriptableObject defining item stats, fuel yield, armor defense, weapon power. |
| `CraftingManager.cs` | `Assets/Scripts/` | Global recipe registry, station recipe filtering, crafting execution. |
| `CraftingStation.cs`| `Assets/Scripts/` | In-world interactive workbench, furnace, purifier, processor station. |
| `MonsterAI.cs` | `Assets/Scripts/` | Wildlife AI, daytime passive with 3.5-7s idle grazing pause, night mutation, smooth hit recoil, hit flash, campfire repellent steering. |
| `TideSystem.cs` | `Assets/Scripts/` | Cyclic ocean water height, low tide cave access, high tide flooding. |
| `CaveEntrance.cs` | `Assets/Scripts/` | Tide-dependent and rubble-blocked cave entrance interactions. |
| `RareStoneSpawner.cs`| `Assets/Scripts/`| Spawns ethereal revive stones inside tidal caves at low tide. |
| `Day10EscapeManager.cs`| `Assets/Scripts/`| Day 10 defense countdown, climax horde spawner, escape trigger. |
| `RescueShip.cs` | `Assets/Scripts/` | Interactive rescue ship at the beach with boarding prompt. |
| `TreeGathering.cs` | `Assets/Scripts/` | 3 tree kinds (Oak, Pine, Birch); requires Axe to harvest wood and sticks. |
| `StoneGathering.cs`| `Assets/Scripts/` | Mineable rock/stone nodes; requires Pickaxe to mine stone, coal, and iron ore. |
| `WaterHazard.cs`   | `Assets/Scripts/` | Shallow water safe wading (waist depth) vs deep water fatal drowning. |
| `WorldPickup.cs`   | `Assets/Scripts/` | Interactive 3D item pickups on the ground (tools, resources). |
| `UIManager.cs`     | `Assets/Scripts/` | Stylized HUD, clock dial, vitals, campfire bar, 3-column paperdoll, guide, pause menu, 4-tab settings, damage flash, death screen. |
| `AshboundHUDBuilder.cs`| `Assets/Editor/` | Procedural builder generating complete stylized HUD, hotbar, paperdoll, pause, 4-tab settings & death modals. |
| `AshboundItemGenerator.cs`| `Assets/Editor/`| Generates all items, recipes, monster loot, campfire costs, starter axe & island auto-setup. |

---

## 4. Player Controls & Keybindings Reference

| Input | Action |
| :--- | :--- |
| **W, A, S, D** | Move Survivor (Walk) |
| **Left Shift** | Sprint (Consumes Stamina) |
| **Space** | Jump / Self-Revive when near Campfire |
| **Left Mouse Button (LMB)** | Attack / Chop / Mine with equipped tool (Hold for continuous attack) |
| **Right Mouse Button (RMB)** | Eat held food (restores Hunger/Health) / Raise shield (Blocks 75% Damage) |
| **Mouse Scroll Wheel** | Cycle active Hotbar slot (1 through 6) |
| **1, 2, 3, 4, 5, 6** | Directly select Hotbar Quick Slot |
| **E** | Contextual Interact (Harvest, open station, pickup item, feed campfire) |
| **F** | Upgrade Campfire / Stations |
| **B** | Open / Close Survivor's Field Journal & Guide Book (Handbook) |
| **I / Tab** | Toggle Inventory, Equipment Paperdoll & Crafting Modal |
| **Escape (ESC)** | Open/Close Pause Menu; Close Settings, Book, or Inventory |
| **Drag & Drop (Mouse)** | Drag items between Inventory (1-16) and Hotbar (1-6) to swap/place; drop outside cancels safely |
| **Right Mouse Click (UI)** | Right-click item in Inventory or Hotbar to immediately consume food or equip gear |

---

## 5. Completed Systems vs. Remaining Roadmap

### ✅ What Has Been Implemented & Verified:
1. **Core Survival Vitals (Streamlined to 3 Vitals matching Visual Target):**
   - ❤️ **Health (HP)**, 🍴 **Hunger**, and ⚡ **Stamina**.
   - *Thirst and Sanity have been completely removed from gameplay per design to eliminate performance drops.*
   - Consuming food reliably heals HP (+10 to +20 HP) along with satisfying hunger.
2. **Island Map Integration (`map3.fbx` + 33 Baked 4K Textures):**
   - Automated tool: `Tools > Ashbound > Setup Island Map & Visuals (map3)`.
   - Cleans old placeholder terrain and instantiates `map3.fbx` with dedicated URP Lit materials.
   - Automatically positions Player & Campfire safely on the island ground surface using surface raycasting (no more spawning buried under terrain!).
3. **Cave Entrances & Scene Transition System (`CaveEntrance.cs`, `SceneTransitionManager.cs`):**
   - 10 interactive cave entrances with atmospheric names across the island.
   - Smooth cinematic fade transitions to dedicated `CaveScene` to save RAM and GPU pressure.
   - Remembers surface entrance position to return the player safely outside the exact cave upon exit.
4. **Deep Water Hazard & Treacherous Ocean (`DeepWaterHazard.cs`):**
   - 1200x1200m surrounding ocean plane with active warning, rapid stamina drain, and lethal drowning damage.
5. **Equipment Paperdoll & Drag-and-Drop Armor Slot Restrictions:**
   - Strict slot restrictions: Head slot only accepts Head Armor; Chest slot only accepts Chest Armor; Shield slot only accepts Shields.
   - Tools, weapons (Axe, Pickaxe, Sword, Torch), wood, food, and building items can NEVER be equipped to armor slots.
   - Right-clicking non-wearable items in inventory transfers them directly down into hotbar quick slots.
   - Bidirectional drag-and-drop between Inventory, Hotbar, and Equipment slots with visual dragging ghost.
6. **In-World Structure Placement (`PlayerCombat.TryPlaceStructure`):**
   - Right-clicking while holding Crafting Table / Worktable or Campfire in hotbar now raycasts and places the actual interactive 3D workstation on the ground in front of the player, consuming 1 from the hotbar.
7. **Modal & Input Isolation:**
   - Strict separation: When Pause Menu, Settings, Inventory, or Guide Book is open, player movement, jumping, camera rotation, and world interaction (`[E]` / `[F]`) are blocked.
   - Closing modals follows strict hierarchical escape flow.
8. **Sacred Campfire & Night Defense:**
   - 4 upgrade tiers, fuel consumption, light radius growth, warning alert colors & HUD timer.
   - Fuel balance: starts with 100 fuel at 0.2 burn rate (over 8 minutes of steady flame).
9. **Player Combat & Gathering:**
   - Procedural 3D hand visualizer showing Axe, Pickaxe, Sword, Shield, Meat in first-person view.
   - Continuous swing on hold LMB; defensive blocking on RMB (75% mitigation); eating on RMB.
10. **Day 10 Horde Defense & Ship Escape:** 2-minute climax event, horde assault on the fire, interactive rescue ship, victory screen.
11. **Comprehensive Pause & Settings Menu:** Complete graphics, audio, gameplay, and controls configuration.

---

### ⏳ Remaining Roadmap (Next Steps for Full Release):
1. **Island 3D Map Import (Pending User Asset):**
   - Import the 3D island model FBX once provided.
   - Configure layers, terrain colliders, low/high tide water planes, and bake the NavMesh for monster navigation.
   - Reference the Blender screenshot to place biomes, beach docks, and caves according to user design.
2. **Audio & Sound Effects (SFX Pass):**
   - Footsteps (grass, sand, water wading).
   - Fire crackling and campfire alert alarm sounds.
   - Monster growls, mutation roar at sunset, attack & hurt sounds.
   - Weapon swinging, tree chopping, stone mining impact audio.
3. **Island Flora & Decor Scattering:**
   - Scatter trees, rocks, bushes, and resource nodes across the imported island terrain.
4. **Game Balance & Polish:**
   - Fine-tune hunger/thirst depletion rates and night horde difficulty scaling per day.

---

## 6. How to Run & Test in Unity

1. Open the project in Unity.
2. In the top menu bar, click:  
   `Tools` > `Ashbound` > `Ashbound Control Center`
3. Click the green button:  
   **`🚀 1-Click Complete Setup`**  
   *(This automatically creates all GDD items, recipes, configures campfire levels, and builds the stylized HUD with Pause, Settings & Death modals).*
4. Press **Play** in Unity:
   - Walk around and notice the **Campfire Gauge**, **Circular Clock Dial**, and **Vitals Bars**.
   - Press **`[ESC]`** to open the **Pause Menu**; click **Settings** to adjust Graphics, Volume, Fullscreen, and Sensitivity.
   - Attack monsters with bare fists or crafted weapons; observe their smooth recoil and hit flash.
   - Lure monsters towards the campfire; observe them smoothly fleeing outward without freezing.
   - If player health reaches 0, observe the **Death Screen** with days survived, cause of death, and respawn at campfire option!Press **`[E]`** near trees to chop wood, feed the campfire with **`[E]`**, or upgrade it with **`[F]`**.
