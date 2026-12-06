# Ashbound — Master Animation, Gameplay Fixes & World Polish Plan

> **Execution Rules:**
> 1. **Wait for Approval Before Coding/Building:** Do NOT run `BuildPipeline.BuildPlayer` (`.exe` build) until **Parts 1–7** are implemented, verified cleanly in batchmode, and approved by the user for **Part 8**.
> 2. **Architecture:** Keep all runtime animations frame-rate independent (`Time.deltaTime`), zero per-frame allocations (`GetComponent`/`Find`), and cleanly multiplayer/headless-safe.

---

## Root-Cause Audit Summary (From Playtest Feedback)
1. **Unfinished White Building Frame Bypass Bug:**
   - `BuildingPlacement.PlaceStructure()` attaches `BuildableStructure` (`isCompleted = false`) to prefabs that already carry `CookingPot`, `MeatDryingRack`, `BarrelStorage`, `SleepBed`, `FarmGate`, or `FarmEnclosure`.
   - `PlayerInteraction` calls `GetComponentInParent<IInteractable>()`, which returns the first component (`CookingPot` / `MeatDryingRack`) instead of the unfinished `BuildableStructure`, AND `CookingPot` / `MeatDryingRack` / `FarmEnclosure` lack `!isCompleted` guards.
   - `SetStructureFrameAppearance()` currently clones tinted original materials instead of showing a crisp **translucent White blueprint silhouette**.
2. **Tilted Grass (`30°–45°`) Bug:**
   - Blender-exported `grass.fbx` / `grass2.fbx` / `grass3.fbx` have **local `+Z` pointing up**, requiring `-90°` X-axis compensation.
   - `TreeBiomeManager.SpawnGrass()` applies `Quaternion.FromToRotation(Vector3.up, hit.normal)` (tilting along slopes up to `35°`) without upright Z-up alignment, causing blades to lean awkwardly at `30°–45°`.
3. **Tree Density:**
   - `TreeBiomeManager.targetTreeCount` is `85` (`minTreeDistance = 14f`), Desert spawns `12` Palms, and Arctic spawns `14` Frost Pines — slightly too sparse.

---

## Detailed Part-by-Part Roadmap

### Part 1: Critical Bug Fixes & Island Environment Tuning *(Logic Foundation)*
- [x] **1.1 Strict Building Blueprint Lock (`isCompleted == false`):**
  - Update `BuildingPlacement.SetStructureFrameAppearance()` so placed unfinished blueprints render as crisp **translucent White** frames (`Color(0.95f, 0.97f, 1.0f, 0.48f)`), contrasting clearly with the **Green (valid)** / **Red (invalid)** placement hologram.
  - Update `PlayerInteraction.cs` to inspect `GetComponentsInParent<IInteractable>()` and ALWAYS select an uncompleted `BuildableStructure` (`!bs.isCompleted`) before any station/utility component.
  - Add explicit `if (buildable != null && !buildable.isCompleted)` guards to `CookingPot`, `MeatDryingRack`, `FarmEnclosure`, `CraftingStation`, and all Traps so NO unfinished white frame can cook, dry meat, breed/feed, craft, sleep, open, store, or trigger until `[E]` completes 100% of its material requirements.
- [x] **1.2 Upright Vertical Grass Fix (`TreeBiomeManager.cs` & `InteractiveGrass.cs`):**
  - Fix `TreeBiomeManager.SpawnGrass()` to orient grass vertically upright (`Quaternion.Euler(-90f, yaw, 0f)` for Z-up FBX meshes, `Quaternion.Euler(0f, yaw, 0f)` for Y-up meshes) with zero slope-tilting.
  - Add self-healing upright check in `InteractiveGrass.Awake()` so all existing grass patches in `SampleScene.unity` also stand straight, and fix `SquashRoutine()` axis compression cleanly along the mesh's vertical axis.
- [x] **1.3 Slight Tree Density Increase:**
  - Bump Home Island `TreeBiomeManager.targetTreeCount` (`85 -> 112`, `minTreeDistance: 14f -> 11.5f`), Desert Palms (`12 -> 16`, Cacti `10 -> 13`), and Arctic Frost Pines (`14 -> 18`) cleanly without crowding buildings/rivers.

---

### Part 2: Player & Co-Op Teammate Animations
- [x] **2.1 First-Person Tool & Weapon Combat/Harvest Animations (`PlayerCombat.cs`):**
  - **Axe Chop (`stone_axe` / `iron_axe`):** 3-stage diagonal overhead windup -> explosive impact snap + subtle camera kick + wrist recoil.
  - **Pickaxe Mine (`stone_pickaxe` / `iron_pickaxe`):** overhead arc pick-strike + rock-rebound bounce.
  - **Sword Slash (`iron_sword`):** crisp diagonal cross-slash + quick guard return.
  - **Spear Thrust (`wooden_spear`):** chamber pull-back -> fast forward thrust lunge.
  - **Shovel Dig (`shovel`):** forward plunge + upward scoop tilt.
  - **Bow Draw & Release (`wooden_bow`):** bow flex + pulled arrow notch on draw, snappy release kick.
  - **Shield Guard (`wooden_shield` / `iron_shield`):** raise-to-chest defensive brace tilt.
  - **Torch & Consumables:** torch idle flicker-sway + lunge brandish; food bite-bob & bandage wrap motion.
  - **Movement & Carry:** smooth sprint tilt, jump lift, landing cushion, and heavy two-hand carry sway for logs/workstations/campfire bundle.
- [x] **2.2 Third-Person `CHARACTER.fbx` Co-Op Hero Animation (`PlayerCharacterCustomizer` & `ProceduralAnimationRig`):**
  - Live breathing chest/idle bob, walk/sprint stride tilt, synced `NetAnimState` chop/attack swing on teammates' right hand, carried Campfire back-pack hunch, and downed/death collapse pose.

---

### Part 3: Resource Gathering, Tree Felling & World Pickup Animations
- [x] **3.1 Tree Chop Hit Shake, Wood Chips & Felling Topple (`TreeGathering.cs` & `BiomeHarvestNode.cs`):**
  - **Per-Hit Impact:** Tree trunk/canopy violently recoils away from the axe hit direction and springs back cleanly (`Damped Spring Wobble`) while bursting wood splinters + falling leaf particles (`Procedural Burst VFX`).
  - **Final Hit (`ChopDown`) Topple:** Instead of instantly vanishing, felled trees (`Oak`, `Pine`, `Birch`, `Palm`, `FrostPine`, `Cactus`) smoothly topple over (`~1.05s` accelerating gravity arc), slam the ground with dust burst, and then scatter Logs/Sticks/Leaves!
- [x] **3.2 Log Splitting, Mining Veins & Foliage Reactions:**
  - `WorldLogSplitting`: Axe strike jolts log & pops twin `Half-Log` pieces outward with spin.
  - `StoneGathering`, `SunQuartzRock`, `GlacialIce`, `FrostIronVein`, `CaveOreNode`: Pickaxe hit micro-vibration + metallic/crystal spark burst + shatter shrink-pop on depletion.
  - `BerryBush`, `FlowerPickup`, `AppleInteractable`: harvest rustle shake, apple gravity drop-bounce, and smooth floating bob + pickup pull-in arc on drops (`DropBobAnimation`).

---

### Part 4: All 18 Creatures, Chickens, Fish & Cave Monsters (`AshboundRigAndAnimator.cs`)
- [x] **4.1 Quadruped Articulation (`Cow`, `Sheep`, `Pig`, `Boar`, `Horse`, `Camel`, `Wolf`, `Bear`, `PolarBear`, `DesertLion`, `Hyena`):**
  - Speed-matched diagonal leg gait (`LegFL+LegBR` opposite `LegFR+LegBL`), head grazing nod, hurt flinch flash, predator/boar lunge-bite strike, Horse/Camel gallop bound, Sheep visible `WoolCoat` shear puff + regrowth lerp, and crisp death topple.
- [x] **4.2 Specialized Biome & Cave Rigs:**
  - **Desert Scorpion:** 8-leg scuttle cycle + curling overhead stinger whip strike.
  - **Arctic Penguin:** comedic side-to-side waddle & flipper flutter.
  - **4 Flying Birds (`Songbird`, `Seagull`, `Vulture`, `SnowOwl`):** sinusoidal `WingL`/`WingR` flap + banked glide turn + spiraling fall on defeat.
  - **Chickens (`ChickenAI`) & River Fish (`Fish`):** neck-pecking idle, frantic wing-flap flee, S-curve tail-swim wiggle.
  - **Cave Stalker & Night Monsters:** rhythmic claw-scissor idle, pulsing crimson emissive eyes, heavy pounce lunge, and crumble collapse.

---

### Part 5: Workstations, Building Construction, Traps & Escape Ship
- [x] **5.1 Construction & Workstations:**
  - `BuildableStructure`: pulsing scale thump on each `[E]` material delivery + celebratory build-complete bounce.
  - `Campfire`: dynamic flame flicker scale, rising ember sparks, smoking extinguished ash transition.
  - `CookingPot`: bobbing/bubbling broth surface + steam wisps while simmering; `MeatDryingRack`: gentle breeze sway on hung meats.
  - `Furnace`, `FuelProcessor`, `PurificationStation`: kiln pulse, boiler thrum, purified water droplet shimmer.
- [x] **5.2 Interactive Structures, Traps & Ship:**
  - Smooth hinged swings on `WoodenGate` / `WoodenDoor` / `StorageChest` lid; fluttering cloth wave on `FlagPost`.
  - Trap animations: `BearTrap` rapid jaw snap shut, `SpikeTrap` spring thrust, `AlarmTrap` swinging bell!
  - `BuildableEscapeShip`: billowing wind sails, spinning glowing Ship Core crystals, lantern sway, and enhanced sailing wake cutscene!

---

### Part 6: Living Weather, Grass Sway & Day/Night Atmosphere
- [x] Subtle distance-culled wind-sway oscillation on standing `InteractiveGrass` patches + crisp vertical squash & spring-regrowth (`InteractiveGrass.cs`).
- [x] Warm torch flame flicker across player held torch & placed `Torch_Post` braziers.

---

### Part 7: UI Micro-Animations & Visual Juice
- [x] Smooth pop-in/fade-out transitions on `[Tab]` Inventory, `[B]` Build Menu, `[M]` Map, and `[ESC]` Pause Menu (`AshboundUITheme` / `AshboundHUDPolish`).
- [x] Hotbar selection slot punch & item pickup pulse, damage red vignette flash polish, and Main Menu 3D Hero gentle breathing + turn-table drag rotation!

---

### Part 8: Final QA & Windows Build *(Executed ONLY after Parts 1–7 are verified & user approves)*
- [x] Run `AshboundValidator.RunFullValidationAndBuildQA` (`0` errors across scenes/items/recipes/buildables/rigs/animations) and generate final `Builds/AshboundWin64/Ashbound.exe`.
