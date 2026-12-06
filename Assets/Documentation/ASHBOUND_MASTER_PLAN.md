# ASHBOUND — Master GDD, Architecture & Execution Plan

> **Engine:** Unity 6 (URP 3D) | **Mode:** Offline Solo & Online Co-Op (1–4 Players)
> **Token-Saving Protocol:** Work **1 Part (1–2 Tasks)** per turn. Read targeted line ranges only. Update `[x]` immediately after completion and finish every turn with a clean Checkpoint.

---

## 1. Story, Progression & Win Condition
1. **Start (Main Island):** Players awaken after a shipwreck near a **dead sailor corpse** holding **Lighter #1** and a **Survival Note** explaining the Ashen Curse and the wrecked **Escape Ship** located on the **Arctic Island** (or Desert/Arctic endpoint).
2. **Bridges & Exploration:** Damaged bridges at the Main Island shores have only **the first 2 shore segments** intact, with a note beside each: *"Repair the bridge to reach the Desert / Arctic Island."*
3. **3-Island Relic Goal:** Remove the old Day-10 auto-arriving `RescueShip` & `Day10EscapeManager`. Instead, players must explore all 3 islands, gather **3 unique core ship materials (1 per island)**, build the Escape Ship piece-by-piece, and sail away.
4. **World Map (`[M]`):** Toggleable map showing the 3 islands, player/teammate live positions, active Campfire anchor, bridge sites, and Escape Ship build location.

---

## 2. Locked Core Survival Rules
- **3 Lighters Only:** 1 per island (#1 Dead Sailor on Main Island [Easy], #2 Desert exploration [Medium], #3 Inside a **Puzzle-Locked Cave** on Arctic Island [Hard]). Single-use: ignites a Campfire once and disappears.
- **Ember Stage & Fire Death:** Campfire burns down to a **glowing Ember stage** before going out completely. Once out, it cannot be relit without another Lighter.
- **Torch & Fire Rules:**
  - Torches can **only be lit FROM an active Campfire** (never light a Campfire with a Torch!).
  - Lit Torches have a **durability/burn bar** displayed directly under their Hotbar icon.
  - Campfire active radius completely blocks mutated monsters (scales with Campfire level).
  - Handheld Torch deals **high bonus fire damage** to mutated monsters; fast predators can still lunge/hit through a handheld Torch.
  - **If Campfire is OUT:** No cooking, smelting, fire-crafting, or torch lighting. Only **Dried Meat/Fish** and **Raw Fish** can be eaten. Extinguished Campfires can be **picked up on your back** (lit ones cannot) and moved to another island.
- **Night Visibility & Sleep:**
  - Night is **moody semi-darkness / short-range fog** (not 100% pitch black — close silhouettes visible, distant threats hidden).
  - **Sleep (`Bed/Shelter`):** Skips night only if **no mutated/hostile creatures are nearby** (including night-mutated farm animals if built too close!). In Online Co-Op, **all active players** must sleep together.
- **Death Drop Rule:** Dying outside base drops unstored inventory into a **Death Loot Bag** at the death site; players respawn at their active Campfire anchor (or beach wreck if no lit Campfire exists).

---

## 3. Unified 4-Meat & Night Corruption System
| Clean Day Meat | Source Animals | Raw Edible? | Night Corrupted Variant |
| :--- | :--- | :--- | :--- |
| **1. Poultry (`Poultry Meat`)** | Chickens, Forest Birds, Seagulls, Desert Birds, Penguins | No (Cook/Dry/Pot) | `corrupted_poultry` |
| **2. Fish (`Fish Meat`)** | River & Coastal Fish | **Yes** (Small Hunger + HP) | `corrupted_fish` |
| **3. Herd Beef (`Beef Meat`)** | Cows, Camels | No (Cook/Dry/Pot) | `corrupted_beef` |
| **4. Game Meat (`Game Meat`)** | Pigs/Boars, Sheep, Bears | No (Cook/Dry/Pot) | `corrupted_game` |

- **Night Mutation:** When moon rises, ALL animals (even inside farms!) mutate in appearance & behavior and drop their species-specific **Corrupted Meat**, which cannot be eaten or dried until cleansed at the **Purification Station**.

---

## 4. Biome Registry (Strict Isolation)
- **Main Island (Temperate):** Oak/Birch/Pine (`Log` -> Axe-split `Half-Log`, `Stick`, `Leaves`), Apple trees, Berry bushes, Red/Yellow Flowers (Dyes), Chickens, Cows, Sheep (Wool), Pigs, **Horse** (rides Main + Arctic; bucks rider & flees if taken into Desert), Forest Birds, Wolves, Bears, River Fish.
- **Desert Island (Arid):** Palm trees + Coconuts, Cacti (thorns/water), Sandstone, **Sun-Quartz & Tar (Ship Core #2)**, Sulfur/Coal, Gold/Orange Flowers, **Camel** (Desert mount/cargo + Beef), Desert Vultures/Falcons, Lions/Hyenas, Nocturnal Scorpions (venom).
- **Arctic Island (Frozen):** Frost Pine (`Frostwood`), Glacial Ice (`Ice Shards`), **Frost-Iron / Blue Crystal (Ship Core #3)**, Blue Flowers, Penguins, Snow Sheep/Goats, Snow Owls, Polar Bears, Arctic Wolves. *(Cold hazard countered by Warm Fur Armor + Fire/Torch; Escape Ship Wreck Site located here).*

---

## 5. Master Execution Plan (8 Steps → Parts → Tasks)

### Step 1: Foundation, Build Safety & Online Co-Op Core (Merge Early!)
- **Part 1.1: Item Database & Resources Cleanup**
  - [x] `1.1.1` Create central `ItemDatabase` under `Assets/Resources/` (all items, drop prefabs, held models) so Builds never hit `null`.
  - [x] `1.1.2` Remove `#if UNITY_EDITOR` `AssetDatabase` runtime fallbacks from `Fish`, `MeatDryingRack`, `BarrelStorage`, `MonsterAI`, `StoneGathering`, `AppleInteractable`, `Inventory`.
- **Part 1.2: Online Co-Op Core Architecture (NGO + Ping/MS)**
  - [x] `1.2.1` Install `com.unity.netcode.gameobjects` + Unity Transport (and configure Offline Solo / Host / Join Room bridge).
  - [x] `1.2.2` Implement `NetworkGameBridge` + Server-authoritative state pattern (Players, Inventory sync, Campfire fuel, Day/Night clock) + **Ping (`MS`) & Client Prediction/Interpolation** to prevent lag/stutter up to 4 players.
- **Part 1.3: Unified Drops, Water, Input & Old Cleanup**
  - [x] `1.3.1` Create `WorldDropHelper` (`RaycastAll` ignoring entities/water/triggers, anti-stacking scatter, inventory-full protection, `DeathLootBag` on player death).
  - [x] `1.3.2` Merge `WaterHazard` + `DeepWaterHazard` into one unified water/island-shore safety manager.
  - [x] `1.3.3` Unify all `KeyCode` inputs (`E, F, Q, R, B, I, M, ESC`) with strict UI modal locking; remove old `Day10EscapeManager`, auto `RescueShip`, and old 3 caves (`CaveEntrance` / `CaveScene` links).

### Step 2: 3-Lighter Fire Loop, Torches, 4-Meat System & Cooking
- **Part 2.1: Campfire, Embers, Portable Carry & 3 Lighters**
  - [x] `2.1.1` Add `Lighter` item & world pickups (Corpse #1 + Intro Note on Main Island, #2 Desert, #3 Arctic Puzzle Cave).
  - [x] `2.1.2` Add Campfire **Ember stage** before burnout, lock relighting without a Lighter, allow **carrying extinguished Campfire on back**, and enforce dynamic Monster safe-zone circle.
  - [x] `2.1.3` Torch rule: light ONLY from active Campfire, add **Hotbar Durability/Burn Bar** under Torch icon, high fire damage to mutated beasts, fast predator lunge penetration.
- **Part 2.2: 4-Meat Ecosystem & Night Mutation**
  - [x] `2.2.1` Create the 4 clean meat types + 4 night corrupted variants (`ScriptableObjects`, drop prefabs, icons).
  - [x] `2.2.2` Build `NightMutationController` for animals (moon-rise visual/AI shift + species-matched corrupted drops).
  - [x] `2.2.3` Update `PlayerCombat` eating rules (Raw Fish allowed for minor stats; Raw Poultry/Beef/Game & Corrupted blocked until cooked/dried/purified).
- **Part 2.3: Drying Rack, Barrel, Purifier & Cooking Pot**
  - [x] `2.3.1` Upgrade `MeatDryingRack` & `BarrelStorage` for all 4 clean meat types (reject corrupted meat).
  - [x] `2.3.2` Add **Cooking Pot (`الطنجرة`)** workstation + soup/stew/egg multi-ingredient recipes (requires active fire).

### Step 3: Wood Splitting, Interactive Grass, Dyes, Weapons & Craft/Build Cleanup
- **Part 3.1: Tree Drops, Log Splitting & Realistic Grass**
  - [x] `3.1.1` Update `TreeGathering` to drop `Log`, `Stick`, and `Leaves`; add `WorldLogSplitting` (hit `Log` with Axe -> splits into 2 `Half-Log`s).
  - [x] `3.1.2` Update `TreeBiomeManager` rules to support all 3 islands cleanly and respect farms, buildings, and bridges.
  - [x] `3.1.3` Upgrade `InteractiveGrass` with smooth player-trample bend animation + regrowth & distance culling for high FPS.
- **Part 3.2: Flowers, Dyes & Primitive/Ranged Weapons**
  - [x] `3.2.1` Add collectable Biome Flowers -> **Dyes** -> dye Armor/Clothing, Flags, and Structures.
  - [x] `3.2.2` Add **Bow & Arrows** (`قوس وأسهم`), Spears, and primitive weapon balancing.
- **Part 3.3: Lean Craft (`Tab/I`) vs Build (`B`) & World Map (`[M]`)**
  - [x] `3.3.1` Prune useless/clutter items; cleanly separate Craft recipes vs Build (`B`) structures; fix `PlayerCombat.TryPlaceStructure` & allow building on all 3 islands.
  - [x] `3.3.2` Implement `[M]` Interactive World Map UI (3 islands, live player/co-op pins, campfire, bridges, Escape Ship site).

### Step 4: Farms, Breeding, Sleep System, Mounts & Birds
- **Part 4.1: Farm Enclosures & Animal Breeding**
  - [x] `4.1.1` Build `FarmEnclosure` (Fences, Gates, Feeding Trough) with closed-pen detection.
  - [x] `4.1.2` Enforce **No Street Eggs**: Chickens only lay eggs when ≥2 chickens are inside a fed enclosed pen; add Cows (milk/leather/beef), Sheep (shear wool/game meat), Pigs/Boars.
- **Part 4.2: Birds, Predators & Mounts**
  - [x] `4.2.1` Add Biome Birds (Forest Birds, Seagulls, Desert Vultures, Snow Owls) + Day/Night Predators (Wolves, Bears, Lions/Hyenas).
  - [x] `4.2.2` Implement **Horse** (Main + Arctic; bucks off & flees if entering Desert) and **Camel** (Desert mount/cargo).
- **Part 4.3: Sleep System**
  - [x] `4.3.1` Add Bed/Shelter sleep mechanic (Solo instant check, Co-op unanimous vote, blocked with warning if mutated/hostile creatures are within danger radius).

### Step 5: Tri-Island Buildable Bridges & Desert/Arctic Completion
- **Part 5.1: Buildable Bridges**
  - [x] `5.1.1` Rebuild `SetupTriIslandArchipelago` bridges so **only the 2 shore ends** exist initially + dropped repair notes beside them.
  - [x] `5.1.2` Implement `BuildableBridgeSite` (players chop trees, gather `Logs`/`Half-Logs`/`Rope`, and construct segments progressively; curved rope railings + NavMesh link updates).
- **Part 5.2: Desert & Arctic Biomes**
  - [x] `5.2.1` Populate Desert Island (Palms, Coconuts, Cacti, Sandstone/Sun-Quartz, Scorpions, Camels, Lighter #2, Ship Core #2).
  - [x] `5.2.2` Populate Arctic Island (Frost Pines, Glacial Ice, Frost-Iron, Penguins, Polar Bears, Arctic Wolves, Cold Temperature mechanic, Escape Ship Wreck Site).
  - [x] `5.2.3` Enforce strict Biome Survival Rules (prevent cross-biome spawning/survival).

### Step 6: New 3D Caves & Puzzle-Locked Lighter #3
- **Part 6.1: Remove Old Caves**
  - [x] `6.1.1` Remove the 3 old caves and legacy scene-transition cave scripts cleanly.
- **Part 6.2: Design & Build New 3D Caves from Scratch**
  - [x] `6.2.1` Co-design and build seamless 3D cave meshes, colliders, lighting, and NavMesh across islands.
  - [x] `6.2.2` Populate Coal, Iron, Sulfur, Rare Crystals, Cave Monsters, and the **Puzzle-Locked Cave** guarding **Lighter #3**.

### Step 7: Full Animations, Audio & Modern UI/UX + Main Menu
- **Part 7.1: Animation-Ready Rigs & Full Animation Pass**
  - [x] `7.1.1` Standardize `Root -> VisualModel (Rig/Animator)` across Player, Animals, Birds, and Monsters; integrate full locomotion, combat, chopping, eating, carrying, and death animations.
- **Part 7.2: Complete Audio Pass**
  - [x] `7.2.1` Footsteps per surface (grass, sand, snow, wood bridge, water), tool impacts, fire crackle/ember warning, animal/bird calls, biome ambient winds.
- **Part 7.3: Modern Main Menu Scene & Stylized UI/UX Overhaul**
  - [x] `7.3.1` Build **3D Live Main Menu Scene** (orbiting dusk campfire on beach) with Solo / Host Co-Op / Join Room / Settings / Quit.
  - [x] `7.3.2` Polish HUD (Hotbar with Torch burn bar, Lighter count, Clock/Ember gauge, Co-op Ping MS, clean GuideBook & Storytelling prompts).

### Step 8: Escape Ship Finale & Full QA / Build Verification
- **Part 8.1: Buildable Escape Ship & Ending**
  - [x] `8.1.1` Implement `BuildableEscapeShip` requiring the 3 unique island core materials + wood/rope, boarding trigger, and final escape cutscene/summary.
- **Part 8.2: Validation & Multi-Player Build QA**
  - [x] `8.2.1` Create `AshboundValidator` Editor tool (zero missing meshes/materials/icons/recipes).
  - [x] `8.2.2` End-to-end Solo & 4-Player Online Playtest + Windows Build verification.
