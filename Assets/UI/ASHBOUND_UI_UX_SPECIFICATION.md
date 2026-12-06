# ASHBOUND — SURVIVAL
## UI / UX Master Specification & Asset Handover Brief

> **Project Target:** Survival Horror (Single-Player & 4-Player Co-op)  
> **Engine:** Unity 6 URP  
> **Art Direction:** Dark Grim Survival • Supernatural Holy Flame vs. Eldritch Void • Gothic / Norse Rustic Textures • Clean Minimalist Diegetic HUD  

---

## 1. Visual Identity & Art Direction

| Element | Description |
| :--- | :--- |
| **Atmosphere** | Chilling, desolate, supernatural survival. The player is trapped on an ancient cursed island where the supernatural flame is the only barrier against death. |
| **Palette Contrasts** | High contrast between **Golden Holy Embers** (safety, heat, life) and **Deep Obsidian/Charcoal & Cold Fog** (darkness, insanity, beasts). |
| **Texture Aesthetics** | Dark slate, aged timber, charred wood, forged iron borders, runic etchings, and frosted glass/slate transparency. |
| **Typography** | Primary Header: Serif / Runed Gothic (e.g., *Cinzel*, *Marcellus*, or *Crimson Pro*).<br>Secondary HUD / Numbers: Modern High-Legibility Sans-Serif (e.g., *Inter*, *Outfit*, or *Rajdhani*). |

### Master Color Palette Tokens
- **Holy Fire Core:** `#FFB238` / `#FF7700` (Safety, Campfire, Life)
- **Deep Void / Darkness:** `#0B0D11` / `#161922` (Backgrounds, Panels)
- **Sanity / Mist Blue:** `#4AA3BA` / `#23495D` (Sanity bar, Calm night)
- **Danger Alert / Blood Crimson:** `#E63946` / `#8B0000` (10% Fire warning, Downed, Beast attack)
- **Warning Amber:** `#F4A261` / `#D97706` (20% Fire warning, Rising tide, Dusk)
- **Rare Revive Gemstone:** `#00F5D4` / `#00BBF9` (Resonant ethereal cyan)
- **Ancient Text Gold:** `#D4AF37` / `#E5C07B` (Titles, Level numbers, Victory badges)

---

## 2. Global Screen Layout (HUD Architecture)

```
+-------------------------------------------------------------------------------+
| [TOP-LEFT]                                                    [TOP-RIGHT]     |
| Day & Clock Dial                                              Tide & Island   |
| (Day 01 | 08:30 AM | Clear Day)                              (Low Tide Gauge) |
|                                                                               |
|                                                                               |
| [CENTER-TOP]                                                                  |
| Event Banners & Warnings (Tide Rising / Day 10 Defense)                       |
|                                                                               |
|                                                                               |
|                               [CROSSHAIR]                                     |
|                      Contextual Interaction Prompt                            |
|                  "[E] Add Fuel (+15) | [F] Upgrade Lv 2"                      |
|                                                                               |
|                                                                               |
| [BOTTOM-LEFT]                         [BOTTOM-CENTER]          [BOTTOM-RIGHT] |
| Player Survival Vitals                Sacred Campfire Gauge    Equipped Tool  |
| - HP [==========]                     Level 01 [============]  & Quick Wood   |
| - Hunger [======]                     Remaining: 08:20         Count Display  |
| - Thirst [======]                                                             |
| - Stamina [=====]                                                             |
| - Sanity [======]                                                             |
+-------------------------------------------------------------------------------+
```

---

## 3. Stage-by-Stage UI / UX Breakdown

### Stage 1: Day/Night Cycle & 10-Day Progression Clock
*Code Source: `DayNightCycle.cs` • Events: `OnPhaseChanged`, `OnDayChanged`, `OnTimeUpdated`*

#### 1. Clock & Phase Dial Widget (Top-Left)
- **Components:**
  - Outer orbital ring tracking the 24-minute cycle.
  - Sun & Moon indicator rotating 360 degrees.
  - Digital time text: `HH:MM` (starts 06:00 AM).
  - Current Phase Tag:
    - **Clear Day:** Warm golden icon & soft sunlight tint.
    - **Sunset:** Orange-red twilight horizon icon with alert tag: `(Danger Rising)`.
    - **Dark Night:** Crescent moon obscured by fog, deep blue icon: `(Monsters Active)`.
    - **Sunrise:** Dawn rays icon: `(Animals Calming)`.
- **Day Counter:**
  - Carved parchment badge: `DAY 01 / 10`. On day advancement, an animated metallic shimmer sweeps across the badge.

---

### Stage 2: Modular Inventory & Item Data UI
*Code Source: `Inventory.cs`, `ItemData.cs` • Events: `OnInventoryUpdated`, `OnItemAdded`*

#### 1. Inventory Grid & Slots
- **Slot Design:** Dark textured tile (`64x64px` or `80x80px`) with forged iron border and subtle inner shadow.
- **Item Data Badges:**
  - **Stack Count:** Bottom-right numeric counter in crisp white font with drop shadow (`99x`).
  - **Fuel Indicator:** Items marked `isFuel = true` have a small flame badge with fuel value:
    - Leaves (`+2`), Fiber (`+3`), Stick (`+5`), Wood (`+15`), Dry Wood (`+20`), Coal (`+25`), Oil Flask (`+30`), Special Fuel (`+40`).
  - **Category Tint / Border:**
    - Material: Steel Grey
    - Fuel: Ember Orange
    - Consumable: Forest Green
    - Special / Revive Stone: Glowing Cyan
- **Item Tooltip Card:**
  - Header: Item Name & Icon.
  - Category tag pill (`RESOURCE`, `FUEL`, `MATERIAL`, `SPECIAL`).
  - Stat bonuses: Fuel yield, Health/Hunger restore.
  - Atmospheric lore description.

---

### Stage 3: Sacred Campfire HUD & Warning Alerts
*Code Source: `Campfire.cs` • Events: `OnCampfireFuelUpdated`, `OnFireAlertChanged`, `OnCampfireUpgraded`*

#### 1. Sacred Fire Gauge (Bottom-Center)
- **Bar Architecture:**
  - Carved stone or molten metal frame.
  - Current Level badge on the left: `Lv 1`, `Lv 2`, `Lv 3`, `Lv 4`.
  - Dynamic Capacity markings: `100` (Lv 1), `120` (Lv 2), `150` (Lv 3), `180` (Lv 4).
  - Real-time countdown timer below the bar: `Survival Time: 08:20` (dynamically calculated).
- **Threshold Alert States & UX Feedback:**
  - **Normal (> 30%):** Smooth golden-orange flame fill with gentle ember particles rising from the bar.
  - **Warning 30% (30% - 21%):** Bar fill darkens to deep amber; subtle audio cue.
  - **Warning 20% (20% - 11%):** Bar fill turns bright warning orange; bar frame pulses smoothly (`sin` wave); screen edges receive a subtle dark-fog vignette.
  - **Critical 10% (<= 10%):** Bar fill flashes blood-crimson; audible heartbeat sound; screen edges pulse with high-threat red vignette.
  - **Extinguished (0%):** Bar turns cold ash grey; skull icon appears; Mission Failure trigger.
- **Upgrade Prompt Card (World-Space / HUD):**
  - Displays when looking at Campfire:
    `[F] Upgrade to Lv 2 • Cost: [Wood x5] [Stone x5]` (missing items highlighted in red, acquired items in green checkmark).

---

### Stage 4: Downed, Revive & Death System
*Code Source: `PlayerStats.cs` • Events: `OnLifeStateChanged`, `OnDownedTimerUpdated`, `OnPlayerRevived`*

#### 1. Downed Player Screen Overlay
- **Visual State:** Heavy desaturation of world colors, blurred peripheral vision, dark vignette with blood spatter.
- **Movement UX:** Camera lowers to crawl height, movement locked to crawl speed.

#### 2. Downed State Panels
- **Scenario A: Fallen Near Campfire (Within Safe Light Radius)**
  - Prominent circular countdown ring in center-screen: `30.0s`.
  - Header: `FALLEN NEAR SACRED FLAME — RESCUE WINDOW ACTIVE`.
  - Subtitle: `Allies can revive you without cost`.
  - Solo prompt: `Hold [SPACE] to self-recover near fire`.
- **Scenario B: Fallen in Darkness / Far From Fire**
  - Crimson Warning Card: `FALLEN IN THE DARK VOID`.
  - Subtitle: `A Rare Revive Stone is required to resurrect your soul!`.
  - Co-op Ally interaction: `[E] Hold to Revive (Consumes Rare Revive Stone)`.
  - Solo prompt: `[SPACE] Consume Rare Stone from Bag / Respawn at Campfire`.

---

### Stage 5: Crafting Stations & Progression UI
*Code Source: `CraftingManager.cs`, `CraftingRecipe.cs`, `CraftingStation.cs`*

#### 1. Station Interface Modal
- **Station Header:** Station Icon & Name (`Crafting Table`, `Smelting Furnace`, `Purification Station`, `Fuel Processor`).
- **Left Column — Recipe Catalog:**
  - Categorized list with item icons and craftable status (enabled if player has ingredients, dimmed if missing).
- **Center / Right Column — Recipe Details & Forge:**
  - Selected Recipe Name and Lore.
  - **Ingredients Grid:** 1 to 4 slots showing required items, count held vs. count required (`3 / 5 Wood`).
  - **Output Card:** Result item icon, amount crafted (`x1 Stone Axe`).
  - **Craft Button:**
    - Displays `CRAFT` with progress fill bar for recipes with `craftDuration > 0`.
  - Special Purification Visual (Purification Station):
    - Corrupted Meat (purple miasma) -> Arrow -> Clean Meat (steaming fresh steak).

---

### Stage 6: Wildlife, Mutated Beasts & Safe-Zone HUD
*Code Source: `MonsterAI.cs` • Events: `DayNightCycle.OnPhaseChanged`*

#### 1. Threat & Detection Indicators
- **Dusk Transition Alert:** Screen edges flash a dark purple/crimson warning when Sunset begins, signaling beast mutation.
- **Campfire Holy Barrier:**
  - Subtly glowing golden barrier line on the ground indicating the edge of `campfire.lightRadius` where beasts are repelled.
- **Loot Drop Toast:**
  - Small pop-up banner on bottom-right: `+1 Corrupted Meat collected` / `+1 Clean Meat collected`.

---

### Stage 7: Tides & Dynamic Cave Entrances UI
*Code Source: `TideSystem.cs`, `CaveEntrance.cs`, `RareStoneSpawner.cs`*

#### 1. Tide Status Gauge (Top-Right)
- **Tide Dial:**
  - Shows water icon and status: `LOW TIDE (Safe)` / `RISING TIDE (Warning)` / `HIGH TIDE (Flooded)`.
- **Rising Tide Warning Banner:**
  - Alert banner across top-center: `[WARNING] The Tide is rising! Coastal passages are flooding!`.

#### 2. Cave Entrance Dynamic Prompts
- **Tidal Cave (High Tide):** Red locked icon: `[BLOCKED] Submerged by High Tide — Return at Low Tide`.
- **Buried Cave (Rubble):**
  - Rock icon with durability pips: `[E] Excavate with Pickaxe [ ■ ■ □ ] (2/3 Hits)`.
  - If no pickaxe: `[LOCKED] Requires Pickaxe to excavate`.
- **Deep Cave:** Glowing amber skull warning: `[E] Enter Deep Cave [EXTREME DANGER]`.

#### 3. Rare Revive Stone Pickup Visual
- World indicator: Ethereal pulsating cyan beam/beacon shining upward.
- Interaction tooltip: `[E] Collect Rare Revive Stone`.

---

### Stage 8: Day 10 Final Defense & Escape Climax UI
*Code Source: `Day10EscapeManager.cs`, `RescueShip.cs` • Events: `OnDay10ClimaxStarted`, `OnRescueShipArrived`, `OnEscapeSuccessful`*

#### 1. Day 10 Climax Banner & Defense Gauge
- **Opening Alert:** Dramatic gold-and-blood banner: `DAY 10 REACHED — DEFEND THE SACRED FLAME!`.
- **Ship Arrival Countdown Widget:**
  - Prominent military/survival countdown box at top-center:
    `RESCUE SHIP DOCKS IN: 01:58`
  - Subtitle: `Enraged hordes are assaulting the Campfire! Keep the flame alive!`.

#### 2. Ship Docked Arrival Compass / Marker
- **Objective Banner:** Flashing green/gold beacon: `THE RESCUE SHIP HAS DOCKED AT THE BEACH! RUN TO ESCAPE!`.
- **Waypoint Marker:** High-visibility beacon on player screen pointing towards the Beach landing zone (`Distance: 120m`).
- **Boarding Prompt:** `[E] Board Rescue Ship & Escape Ashbound!`.

#### 3. Grand Victory Summary Screen (`VictoryPanel`)
- **Header:** `VICTORY — ISLAND OF ASHBOUND ESCAPED`.
- **Summary Box:**
  - Days Survived: `10 / 10`.
  - Final Campfire Level: `Level 4 (Max)`.
  - Mutations Overcome: `Day & Night Mastered`.
  - Status: `All Survivors Evacuated`.
- **Buttons:** `Main Menu` / `Play Again` (Rustic wooden buttons with gold borders).

---

## 4. UI Asset Delivery Checklist for the Design Agent

| Asset Name | Target Resolution | Format | Description / States |
| :--- | :--- | :--- | :--- |
| **HUD Frame & Slots** | 128x128 / 9-Slice | PNG (Alpha) | Dark forged slate slot tile, Normal, Hover, Selected |
| **Campfire Gauge Bar** | 512x64 / 9-Slice | PNG (Alpha) | Molten stone frame + Flame Gradient Fill (Golden, Amber, Crimson, Grey) |
| **Day / Night Clock Dial** | 256x256 | PNG (Alpha) | Circular orbital ring, Sun needle, Moon needle, Phase icons |
| **Vitals Sliders** | 256x32 / 9-Slice | PNG (Alpha) | Health (Red), Hunger (Amber), Thirst (Cyan), Stamina (Yellow), Sanity (Purple) |
| **Item Icons Set (12x)** | 128x128 | PNG (Alpha) | Wood, Stick, Leaves, Fiber, Dry Wood, Coal, Oil Flask, Special Fuel, Stone, Iron Ore, Iron Ingot, Rare Stone |
| **Tools & Weapons (4x)** | 128x128 | PNG (Alpha) | Stone Axe, Stone Pickaxe, Iron Sword, Rope |
| **Meat & Food (2x)** | 128x128 | PNG (Alpha) | Corrupted Meat (Purple haze), Clean Meat (Cooked) |
| **Tide Status Icons (4x)** | 64x64 | PNG (Alpha) | Low Tide, Rising Tide, High Tide, Falling Tide |
| **Downed Overlay FX** | 1920x1080 | PNG (Alpha) | Blood spatter vignette, desaturation mask, center circular rescue timer ring |
| **Victory Banner & Panel**| 1024x768 | PNG (Alpha) | Ancient stone modal window with Norse/Gothic gold filigree |
