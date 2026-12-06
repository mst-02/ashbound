# 🗺️ Ashbound: Tri-Island Archipelago Expansion Blueprint & Roadmap

This document serves as the master architectural blueprint and roadmap for the **Tri-Island Archipelago Expansion** in **Ashbound**. It organizes the project into a comprehensive **Big Plan** and four progressive **Phases**, excluding all cave systems as instructed.

---

## 🧭 The Big Vision: Tri-Island World Architecture

The game world expands from a single island into an interconnected archipelago of three diverse, biome-rich realms:

```
              ┌───────────────────────────┐         ┌───────────────────────────┐
              │   ❄️ ARCTIC FROST ISLAND   │         │  🐪 DESERT DUNES ISLAND   │
              │  (Top-Left / North-West)  │         │ (Top-Right / North-East)  │
              │  • Glacial snow & ice     │         │ • Golden sand dunes       │
              │  • Frosted pine forests   │         │ • Palm trees & coconuts   │
              │  • Penguins & arctic life │         │ • Camels & desert life    │
              │  • Frozen river & shards  │         │ • Cacti & sandstone       │
              └─────────────┬─────────────┘         └─────────────┬─────────────┘
                            │                                     │
                    [Frost Trestle Bridge]                [Desert Rope Bridge]
                            │                                     │
                            └───────────────┬─────────────────────┘
                                            │
                             ┌──────────────┴──────────────┐
                             │    🌿 MAIN TEMPERATE ISLAND │
                             │        (Center / South)     │
                             │ • Oak apple trees & berries │
                             │ • River fish & chickens     │
                             │ • Meat drying rack & base   │
                             │ • Rescue ship launch site   │
                             └─────────────────────────────┘
```

---

## 📋 Comprehensive Expansion Phases

### 🗺️ Phase 1: Geographic Landmasses & Inter-Island Bridge Network (Active Execution)
- **Desert Island Terrain (Top-Right):** Expansive arid landmass (`Radius ~85m`, centered at `(240, 0, 260)`) with rolling sand dunes, central oasis basin, and sloping beaches.
- **Arctic Island Terrain (Top-Left):** Expansive frosty landmass (`Radius ~85m`, centered at `(-140, 0, 260)`) with snow-dusted ridges, glacial shelves, and frozen river channel.
- **Inter-Island Bridge Pathways:**
  - **Desert Causeway Bridge:** Robust timber suspension bridge with seabed support pilings, rope railings, and lanterns, connecting the main island to the desert.
  - **Frost Trestle Bridge:** Reinforced frost-timber and stone trestle bridge connecting the main island to the snowy tundra.
- **Solid Ocean Transit:** Bridges and island shores provide guaranteed safe passage above deep water without triggering ocean drowning hazards.

---

### 🌴 Phase 2: Desert Biome - Flora, Fauna & Resources
- **Desert Flora:**
  - Slanted Coastal Palm Trees with harvestable, physics-falling Coconuts (`[E]` for hydration and nutrition).
  - Prickly Saguaro Cacti (destructible with tools for cactus water and defensive spikes).
  - Weathered desert driftwood and dry desert brush.
- **Desert Fauna:**
  - Camels (🐪): Gentle, distinct stylized creatures roaming the dunes; can be fed and used for cargo transport.
  - Desert Scorpions: Nocturnal creatures hiding near sandstone boulders yielding venom glands for craftable poison arrows.
- **Desert Resources:**
  - Sandstone mining spires, Sun-Quartz crystals, and glass smelting sand.

---

### ❄️ Phase 3: Arctic Biome - Flora, Fauna & Glacial River
- **Arctic Flora & Ice:**
  - Frosted Evergreen Pines (heavy snow-capped canopies, unique pine cones and resilient frostwood).
  - Glacial River & Ice Sheets: Slick ice surfaces allowing high-speed sliding; breakable ice blocks yielding cooling Ice Shards.
- **Arctic Fauna:**
  - Penguins (🐧): Animated waddling coastal birds that slide on their bellies; yield warm feathers and blubber.
  - Snow Hares & Arctic Wolves: Fast-moving tundra animals yielding insulating warm pelts.
- **Arctic Resources:**
  - Frost Pine wood, Glacial Ice, and Thermal Insulating Gear (protects against night-time freezing).

---

### ⚙️ Phase 4: World Balancing, Spawners & Audio Ambience
- Distinct biome ambient audio loops (warm desert winds, howling arctic blizzards, temperate forest birds).
- Dedicated biome resource spawners and exclusion rules.
- Map orientation markers and exploration waypoints.

---

## 📊 Status Tracker

| Category | Component | Status | Target |
| :--- | :--- | :--- | :--- |
| **Archipelago** | 🏜️ Desert Island Landmass (Top-Right) | 🟡 Building Now | Phase 1 |
| **Archipelago** | ❄️ Arctic Island Landmass (Top-Left) | 🟡 Building Now | Phase 1 |
| **Pathway** | 🌉 Desert Suspension Rope Bridge | 🟡 Building Now | Phase 1 |
| **Pathway** | 🌉 Arctic Trestle Glacial Bridge | 🟡 Building Now | Phase 1 |
| **Desert Life** | 🌴 Palm Trees, Coconuts & Cacti | ⚪ Next Up | Phase 2 |
| **Desert Life** | 🐪 Camels & Desert Wildlife | ⚪ Next Up | Phase 2 |
| **Arctic Life** | ❄️ Frosted Pines & Glacial River | ⚪ Planned | Phase 3 |
| **Arctic Life** | 🐧 Penguins & Arctic Wildlife | ⚪ Planned | Phase 3 |
| **Polish** | 🎶 Biome Weather, Winds & Audio VFX | ⚪ Planned | Phase 4 |
