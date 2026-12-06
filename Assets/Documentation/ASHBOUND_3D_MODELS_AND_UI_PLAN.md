# ASHBOUND — Complete Unique 3D Models, Icons, Logic Fixes & Modern UI Plan

> **Strict Rules Locked by User:**
> 1. **100% Unique 3D Geometry Per Item & State:** NO two distinct items or meat states share the same 3D model mesh (e.g., `Raw Beef`, `Cooked Beef`, `Dried Beef`, and `Corrupted Beef` must each have their own distinct sculpted 3D shape + material — never a tint-only clone).
> 2. **No Build Yet:** Do NOT build `.exe` until all steps below (`Step A` → `Step H`) are complete and verified.
> 3. **Modal & Pause TimeScale Rules:**
>    - `[B]` Build Menu: NEVER freezes time (`Time.timeScale = 1f`).
>    - `[ESC]` Pause Menu: Freezes time (`Time.timeScale = 0f`) **ONLY in Offline Solo** (`!NetworkGameBridge.IsOnlineSession`), NEVER in Online Co-Op.

---

## 1. Existing `.fbx` Models Already in Project (`Assets/Art/Models/` & `SimpleFire/`)
*(Only ~21 real gameplay models exist currently; everything else uses cubes/spheres/placeholders)*
- **Environment:** `TREE.fbx`, `TREE_1.fbx`, `TREE_2.fbx`, `grass.fbx` (`1..3`), `ground rock.fbx`, `ground rock1.fbx`, `ROCK.fbx`, `STONE.fbx`, `Stick.fbx`, `wood.fbx`, `Wood.FBX`
- **Tools/Containers:** `axe.fbx`, `pickaxe.fbx`, `Torch.FBX`, `Candle.FBX`, `barrel.fbx`
- **Wildlife/Drops:** `chicken1.fbx`, `chicken 2.fbx`, `fish.fbx`, `chicken meat.fbx`, `brown egg.fbx`, `white egg.fbx`, `feather.fbx`
- **Ship/Legacy Maps:** `the ship.fbx`, `final_map*`, `map3/4`, `cave*.fbx`

---

## 2. Full Master Execution Checklist (Every Single Entity Gets Its Own Unique 3D Model)

### Step A: Critical Logic, TimeScale & Item Cleanup
- [x] `A.1` Fix `UIManager.cs`: keep `Time.timeScale = 1f` when `[B]` Build Menu opens; set `Time.timeScale = 0f` on `[ESC]` Pause Menu **strictly in Solo Offline** (`!NetworkGameBridge.IsOnlineSession`).
- [x] `A.2` Clean item registry & Crafting/Drops: hide legacy `clean_meat` / `cooked_meat` / `dried_meat` / `corrupted_meat` & obsolete duplicate axes (`iron_axe` / `gold_axe`) so every visible item maps 1-to-1 to a unique logical 3D asset.

### Step B: Unique 3D Models — Resources, Minerals, Flowers & Kits (`~33` Unique Models)
*(Exported as standalone sculpted `.obj`/Mesh + URP PBR Material assets under `Assets/Art/Models/Generated/` — or `.fbx` via Blender if connected)*
- [x] `B.1` **Natural & Craft Materials (`8`):**
  1. `Half-Log` (semi-cylindrical split log showing rough bark arch + flat pale inner timber & rings)
  2. `Leaves` (overlapping veined woodland leaf sprig bundle)
  3. `Fiber` (woven twisted flax tuft)
  4. `Rope` (tightly coiled multi-turn torus coil with loose tail end)
  5. `Leather` (rolled strapped hide cylinder with curled flap)
  6. `Wool` (organic puffy multi-lobe fleece tuft / yarn ball)
  7. `Herbal Bandage` (wrapped linen roll tied with green herb leaf seal)
  8. `Feather` *(verify & polish `feather.fbx` clean barbule material + ground drop)*
- [x] `B.2` **Ores, Crystals, Stone & Fuels (`11`):**
  1. `Coal` (angular glossy black multifaceted anthracite lump)
  2. `Iron Ore` (rough ore boulder studded with rust-silver metallic nuggets)
  3. `Iron Ingot` (beveled trapezoidal stamped metal bar)
  4. `Rare Stone` (smooth slate-blue carved stone relic)
  5. `Sulfur` (clustered sharp bright-yellow hexagonal orthorhombic crystals)
  6. `Sun-Quartz` (tall faceted amber desert spire prism cluster)
  7. `Glacial Ice` (translucent sharp chamfered frost crystal shard)
  8. `Frost-Iron` (jagged dark tundra ore embedded with cyan-steel blades)
  9. `Rare Crystal` (floating double-terminated glowing violet prism)
  10. `Oil Flask` (round-bellied amber glass bottle with cork stopper & strap)
  11. `Special Fuel` (brass-ribbed pressurized alchemy fuel canister)
- [x] `B.3` **Biome Flowers & Dye Jars (`8`):**
  - **4 Distinct Botanical Flowers:** `Crimson Poppy` (cupped 4-petal red bloom on curved stem), `Sun Daisy` (golden center + fanned white/yellow petals), `Desert Marigold` (layered ruffled gold desert blossom), `Frost Lotus` (6-pointed crystal-blue layered lotus).
  - **4 Distinct Dye Bottles:** Corked apothecary glass jars with distinct sculpted wax seals & glowing pigment levels (`Red Dye`, `Yellow Dye`, `Gold Dye`, `Blue Dye`).
- [x] `B.4` **Portable Placeable Item Kits (`6` — Dropped & Held):**
  - Distinct tabletop/drop mini-models for `Campfire Kit` *(also shown strapped on back when packed!)*, `Worktable Kit`, `Furnace Kit`, `Purification Station Kit`, `Storage Chest Kit`, `Wooden Barricade Kit`.

### Step C: Unique 3D Models — 16 Distinct Meats + Produce, Milk & Meals (`26` Unique Models)
*(Zero shared geometry between species OR states!)*
- [x] `C.1` **Poultry (`4` Completely Separate Geometries):**
  1. `Raw Poultry`: Plump pale-pink skinned drumstick leg (`chicken meat.fbx` normalized).
  2. `Cooked Poultry`: Plump roasted golden-brown leg with crispy skin glaze & bone cap.
  3. `Dried Poultry`: Thin wavy dehydrated dark-amber jerky strips stacked on twine.
  4. `Corrupted Poultry`: Twisted sunken bone + jagged violet blistered cursed flesh.
- [x] `C.2` **Fish (`4` Completely Separate Geometries):**
  1. `Raw Fish`: Sleek silver-blue whole fish (`fish.fbx`).
  2. `Cooked Fish`: Scored golden-charred fish steak/fillet with lemon-herb sear marks.
  3. `Dried Fish`: Flattened butterflied salted dried fish splayed on wooden skewer.
  4. `Corrupted Fish`: Hunchbacked dark-purple abyssal mutated fish with glowing eyes.
- [x] `C.3` **Beef (`4` Completely Separate Geometries):**
  1. `Raw Beef`: Thick marbled crimson T-bone cut with white bone & fat rim.
  2. `Cooked Beef`: Plump dark-seared ribeye steak with crisp crosshatch grill marks.
  3. `Dried Beef`: Braided/sliced tough dark crimson-brown biltong/jerky strips.
  4. `Corrupted Beef`: Swollen obsidian-violet cursed meat slab with glowing fissure cracks.
- [x] `C.4` **Game Meat (`4` Completely Separate Geometries):**
  1. `Raw Game`: Thick triangular wild boar/venison haunch slab.
  2. `Cooked Game`: Herb-crusted dark bronze roasted haunch joint.
  3. `Dried Game`: Smoked twisted tough game jerky strips.
  4. `Corrupted Game`: Blackened thorny tainted cut with crimson veins.
- [x] `C.5` **Produce, Dairy, Eggs & Cookware Bowls (`10` Distinct Models):**
  - `Apple` (lobed apple + stem + leaf), `Wild Berries` (leafy twig with 5 plump berries), `Coconut` (fibrous brown orb with 3-eye dimples + machete seam), `Cactus Fruit` (pear-shaped crimson-pink prickly bud), `Fresh Milk` (curved white ceramic dairy jug with cork & handle), `Brown Egg` & `White Egg` (clean dedicated egg prefabs), `Poultry Soup` (wooden bowl + broth + floating leg chunk), `Fish Chowder` (bowl + creamy soup + fish tail/herbs), `Beef Stew` (wide bowl + cubed beef + apple chunks), `Game Stew` (deep bowl + dark gravy + root chunks), `Berry Omelet` (rimmed plate + folded golden omelet topped with berries).

### Step D: Unique 3D Models — Lighters, Tools, Weapons, Armor & Ship Cores (`21` Models — Drop & Held)
- [x] `D.1` **Survival & Combat Gear:**
  - `Lighter`: Hinged brushed-brass flip-top storm lighter with knurled flint wheel & tiny spark guard.
  - `Unlit Torch` vs `Lit Torch`: Distinct wrappings + glowing ember/flame tip when lit (`Torch.FBX` upgraded).
  - `Wooden Bow`: Sculpted reflex recurve wooden bow with taut bowstring.
  - `Wooden Arrow`: Tapered shaft, 3-vane feather fletching & chipped flint tip.
  - `Poison Arrow`: Dark shaft, vivid emerald-dipped barbed tip & green tail feathers.
  - `Wooden Spear`: Long carved hardwood shaft with leather wrap & lashed obsidian/stone blade.
  - `Iron Sword`: Fuller-grooved steel blade, angled crossguard, leather grip & pommel.
  - `Shovel`: D-handled ash shaft with curved tempered steel digging spade.
  - `Wooden Shield` (strapped iron-rimmed round buckler with center boss) & `Iron Shield` (ridged steel kite shield).
  - `Stone Axe` / `Stone Pickaxe` / `Iron Pickaxe` (distinct lashed-stone vs forged-iron heads!).
- [x] `D.2` **Armor & 3 Island Ship Cores:**
  - `Bone Helmet` (horned skull-plate helm), `Iron Helmet` (slotted knight visored helm), `Leather Chest` (buckled strapped hide cuirass), `Iron Chest` (layered steel breastplate & pauldrons), `Arctic Fur Cloak` (hooded wool-trimmed heavy winter mantle).
  - `Ship Core #1` (brass & oak nautical compass-gear core), `Ship Core #2` (golden sun-quartz solar dynamo coil), `Ship Core #3` (cyan-steel cryo-crystal turbine core).

### Step E: High-Detail 3D Environment, Workstations, Farms, Caves & Ship Prefabs
- [x] `E.1` **Base & Crafting Workstations:**
  - `Campfire` *(3 clear physical states: Extinguished charcoal -> Glowing Embers -> Full Fire Logs + Stone Ring + Backpack Bundle Mesh)*, `Worktable` (joinery workbench with plank vise, mallet & ruler), `Furnace` (domed brick/stone kiln with chimney & arched fire mouth), `Purification Station` (timber frame holding crystal filter funnel & stone basin), `Fuel Processor` (riveted copper boiler drum with pressure pipes), `Cooking Pot` (tripod poles + hanging iron cauldron with simmering soup liquid), `Drying Rack` *(A-frame that visibly hangs stripped meats while drying!)*, `Storage Chest` (curved-lid banded chest + iron clasp), `Wooden Bed` (carved posts + plump mattress + folded quilt & bolster).
- [x] `E.2` **Farms, Defenses, Bridges, Caves, Props & Ship:**
  - `Wooden Wall`, `Wooden Fence`, `Wooden Gate` (hinged braced gate with iron latch), `Wooden Door`, `Wooden Barricade` (angled timber stakes!), `Feeding Trough` (chamfered wooden trough + grain/hay bed), `Flag Post`, `Watchtower`, `Rain Collector`, `Weapon Rack`, `Bow Stand`, `Alarm/Bear/Pit/Snare/Spike Traps`.
  - **World Storytelling Props:** `DeathLootBag` (sculpted leather expedition satchel with bone charm), `Dead Sailor Corpse` (tattered weathered sailor silhouette + note), `BridgeRepairNote` (wooden post sign + parchment scroll), sculpted `Palm Tree`, `Saguaro Cactus`, `Frost Pine`, `Sun-Quartz/Glacial Ice/Frost-Iron/Cave Veins`, rugged angular Cave Archways & carved glowing Rune Pillars, and a true **Multi-Part Sloop `Escape Ship`** (ribbed timber hull, keel, bowsprit, twin masts, billowing stitched sails, cabin lanterns, 3 glowing core slots).

### Step F: Sculpted Anatomical Multi-Part Creature Rigs (`Root -> VisualModel`)
- [x] `F.1` **Farm & Rideable Livestock:** `Cow` (muzzle, floppy ears, curved horns, spotted hide, udder, swishing tail), `Sheep` (soft multi-lobe fleece coat + dark muzzle/ears — shears visibly down!), `Pig` (snout disc, floppy ears, curly tail), `Boar` (bristled ridgeback crest, long curved tusks), `Horse` (arched neck, sculpted muzzle, flowing mane & tail, saddle, hooves), `Camel` (curved neck, hump, desert bridle, twin strapped saddlebags).
- [x] `F.2` **Predators, Birds & Cave Horrors:** `Wolf` (pointed ears, snout, bushy tail), `Bear` & `Polar Bear` (broad shoulders, rounded ears, clawed paws), `Desert Lion` (layered mane, tufted tail), `Hyena` (sloped back, spotted coat), `Scorpion` (segmented curving stinger tail, pincer claws, 8 legs), `Penguin` (tuxedo flipper torso + orange beak), `Forest Songbird / Seagull / Vulture / Snow Owl`, `Cave Stalker` + **Night-Mutated** glowing-vein overlays, plus crisp `chicken1.fbx` / `chicken 2.fbx` materials.

### Step G: Automated Offscreen 3D Icon Studio (`AshboundIconStudio.cs`)
- [x] `G.1` Render crisp `128x128` transparent studio PNG icons from every unique 3D model above (3-point studio lighting + angle framing) and assign them directly to all `ItemData.icon` and `BuildableData.icon` assets — guaranteeing 100% visual match (chickens, 16 meats, weapons, flowers, ores, buildings, everything!).

### Step H: Complete Modern Professional UI Overhaul
- [x] `H.1` Replace legacy/prototype panels across **HUD**, **Inventory & Crafting (`Tab/I`)**, **Build Menu (`B`, non-pausing)**, **Pause & Settings (`ESC`, Solo-only pause)**, **World Map (`M`)**, and **3D Main Menu** with one unified modern dark-slate glassmorphic UI system.
- [x] `H.2` Co-op player visual sync polish (teammates visibly display equipped Helmet/Armor, held Weapons/Tools, and carried Extinguished Campfire pack!).

### Step I: Final QA & Windows Build *(Executed ONLY after Steps A–H are 100% done & approved)*
- [x] `I.1` Run `AshboundValidator` (0 errors, 0 missing meshes/materials/icons/recipes) and build final `Builds/AshboundWin64/Ashbound.exe`.

---

## 3. Recommended Additions & Format Note
1. **3D File Format Choice:**
   - Every generated custom model can be saved cleanly as **standalone `.obj` + `.mtl` 3D Model files** (which Unity imports natively with `ModelImporter` sub-meshes, UV maps, normals & materials — zero shared meshes!) **OR** if you open Blender + connect the Blender add-on (`uvx mcp-for-blender install-addon`), Blender can directly author/export `.fbx` files into `Assets/Art/Models/`.
2. **High-Impact Logic Suggestions Added Above:**
   - Visible **Back-Carried Extinguished Campfire**, **Drying Rack hanging meat strips**, **Sizzling Cooking Pot broth**, **Dedicated Death Bag Satchel & Dead Sailor props**, and **Co-op visible armor/held items**.
