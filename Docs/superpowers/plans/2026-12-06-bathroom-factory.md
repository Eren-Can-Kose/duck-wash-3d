# Bathroom Factory Implementation Plan

> Executed inline (superpowers:executing-plans). The user forbids subagents and pre-approved every question for this
> project, downloads included. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Turn Duck Wash 3D into one white and pink bathroom factory:
- hand washing behind a glass, plus collector and washer machines with upgrades;
- an overhead view with zoom;
- bath-toy rare types;
- a 1,000,000 duck goal;
- a new "bathroom tile" UI.

**Architecture:**
- Same single scene and patterns: ScriptableObject data, small MonoBehaviour managers, events, `GameSave` keys, UI from `HudBuilder` ("Duck Wash/Build UI"), wiring from `SceneSetup` ("Duck Wash/Setup Systems"; save the scene after both).
- New `DuckWash.Factory` namespace for the glass, machines, areas and simulation.
- All machine and pacing math lives in one pure static class, so it can be checked from `execute_code` and reused by offline earnings and the pacing simulator.

**Tech Stack:** Unity 6000.6.9f1, URP, uGUI + TextMeshPro, Input System, glTFast, Unity MCP (`execute_code` is C# 6 via reflection), Blender MCP (`bpy`).

**Spec:** `Docs/superpowers/specs/2026-12-06-bathroom-factory-design.md`

## Global Constraints

- **Look:**
  - White and pink.
  - UI direction A: sharp corners, 2 px ink rules `#3A2230`, flat fills, no shadows, no rounded corners, no emoji.
  - Palette: ink `#3A2230`, pink `#E0457B`, light pink `#F07CA2`, tile bg `#FBEFF3`, white `#FFFFFF`, glass aqua `#7FC4D8`.
- **Models:**
  - Smooth, not faceted, not pixelated.
  - Budgets: toys 8–20k triangles, each machine 20–40k, visible bathroom under 250k.
  - Exported as `.glb` to `Assets/Models/Factory/`, each behind a prefab.
  - No colliders on decor.
- **Goal:** 1,000,000 ducks, machine ducks counted. Milestones 10k / 100k / 250k / 500k / 750k. Pacing check: 4.5–5.5 weeks for 2×15 min sessions a day plus offline.
- **Fixed values from the spec:**

| What | Value |
|---|---|
| Auto-feed items | Kapı Mandalı 2,000 → 3 s; Yaylı Kapak 25,000 → 1 s; Sürekli Akış 250,000 → 0 s |
| Washer unlock | 500 coins (free for existing saves) |
| Starting glass | 3 ducks |
| Mini Robot refund | 1,500 coins, once |
| Offline cap | 8 h |

- **Process:**
  - No generated sounds: new slots go in `Docs/Sesler.md`.
  - Back up and restore the user's PlayerPrefs around play tests.
  - Commit after each round, message ending `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`, via `git commit -F`.
  - All UI text is Turkish.

## Review Focus

1. **Old save loads:**
   - coins, upgrades, tools, collection and `ducks_cleaned` are kept;
   - `upgrade.rare_chance` level shows on the collector;
   - the robot owner gets +1500 exactly once (reload does not pay again);
   - the washer is unlocked.
2. **Empty and full states:**
   - tapping an empty glass does nothing but show the hint;
   - with glass and queue full, the collector pauses ("DOLU") and resumes when space frees.
3. **Zoom while busy:**
   - leaving the hand area mid-wash keeps the duck and its progress;
   - touches in Overview or machine areas never scrub;
   - tapping during a zoom is ignored.
4. **Offline:**
   - a clock moved backwards gives 0;
   - over 8 h clamps;
   - offline never overfills the glass or queue capacity.
5. **Goal:**
   - crossing several milestones at once (offline) pays each once;
   - reaching 1,000,000 shows the ending once, "Devam Et" keeps playing, and a reload does not show it again.

Each line's check is listed in the round that owns it (marked RF1–RF5).

---

## Round 1: New loop (placeholder shapes)

**Files**
- Create in `Assets/Scripts/Factory/`:
  - `FactoryMath.cs`
  - `GlassStorage.cs`
  - `CollectorMachine.cs`
  - `WasherMachine.cs`
  - `MachineUpgrades.cs`
  - `AutoFeed.cs`
  - `AreaView.cs`
  - `AreaHotspots.cs`
  - `GlassTap.cs`
- Create `Assets/Editor/SceneSetup.Factory.cs`.
- Create data:
  - `Assets/Data/Machines/*.asset` (UpgradeDefinition reused);
  - `Assets/Data/Items/6_Latch.asset`, `7_SpringLid.asset`, `8_Flow.asset`.
- Modify:
  - `WashStation.cs`
  - `ItemDefinition.cs`
  - `UpgradeManager.cs`
  - `OfflineEarnings.cs`
  - `GameSave.cs`
  - `CollectionManager.cs`, `OrderManager.cs`, `QuestManager.cs`, `AdService.cs` (switch to `Washed`)
  - `CleaningBrush.cs` (disabled outside the hand area)
  - `StartScreen.cs` (removed; overview replaces it)
- Delete:
  - `Locations/*`, `MiniRobot.cs`, `DuckBelt.cs`, `UI/MapPanel.cs`, `UI/MapRow.cs`, and their builder and setup sections;
  - `Data/Locations`, `5_MiniRobot.asset`, `RobotSpeed.asset`.

**Interfaces (produced)**
- `enum Area { Overview, Hand, Collector, Washer }`.
- `static class FactoryMath`:
  - `float CollectorInterval(int speedLevel)`
  - `int CollectorBatch(int batchLevel)`
  - `int GlassCapacity(int level)`
  - `float WasherTime(int speedLevel)`
  - `int WasherSlots(int level)`
  - `int WasherQueueCapacity(int level)`
  - `float WasherValue(int level)`
  - `FactoryResult Simulate(FactoryState s, double seconds)`
- `struct FactoryState`: levels, glass and queue counts, capacities, `int coinsPerDuck`.
- `struct FactoryResult`: `int washed`, `long coins`, `int glassAdded`, `int queueAdded`.
- `GlassStorage`:
  - `int Count`, `int Capacity`, `bool IsFull`
  - `bool TryAdd(DuckType t)`
  - `void AddFront(DuckType t)`
  - `bool TryTake(out DuckType t)`
  - `event Action Changed`
- `CollectorMachine`:
  - `bool Paused`, `float DucksPerMinute`, `long Produced` (persisted `collector.produced`)
  - `DuckType Next()`: the boss when `(Produced+1) % 10 == 0`; otherwise `station.Roll()`
  - routing: boss and secrets go to the glass only; others go to the glass first, then the washer queue
  - `event Action Changed`
- `WasherMachine`:
  - `bool Unlocked`, `int QueueCount`
  - `bool TryEnqueue(DuckType t)`
  - `float DucksPerMinute`
  - pays `station.RewardFor(t) * FactoryMath.WasherValue(lvl)` and calls `station.RecordWash(t, reward, true)`
- `WashStation` changes:
  - remove `Upcoming`, `QueueChanged`, `LocationMultiplier`, `FeaturedType`;
  - add `void RecordWash(DuckType type, int reward, bool byMachine)` (increments `DucksCleaned`, raises `event Action<DuckType,int,bool> Washed`) and `bool WaitingForDuck`;
  - `RunDuck` waits until `GlassTap` or `AutoFeed` calls `bool RequestDuck()`, which takes one duck from the glass;
  - `QueueNext(type)` becomes `glass.AddFront(type)`;
  - `DuckCleaned` stays for hand-only feedback.
- `ItemDefinition`: add `float feedDelay = -1` (≥0 means an auto-feed item).
- `AutoFeed`: the best owned delay; after a hand wash, waits the delay and then calls `RequestDuck()`.
- `MachineUpgrades`:
  - `UpgradeDefinition[] collector`, `UpgradeDefinition[] washer`
  - `int GetLevel(UpgradeDefinition)`, `bool TryBuy(UpgradeDefinition)`
  - saved as `machine.<id>`
  - the rare chance definition moves here from `UpgradeManager`
- `AreaView`:
  - `Area Current`, `bool IsMoving`
  - `void ZoomTo(Area a)`: 0.8 s, smoothstep on position and slerp on rotation
  - `Transform[] poses`, `event Action<Area> Changed`
  - `CleaningBrush.enabled = Current == Area.Hand && !IsMoving`

**Starting values** (to be tuned in Round 4):

| Property | Formula | Range |
|---|---|---|
| Collector interval | 6 s × 0.9^lvl | max 30 levels |
| Batch | 1 + lvl/3 | |
| Glass capacity | 6 + 2·lvl | |
| Washer time | 8 s × 0.9^lvl | |
| Slots | 1 + lvl | max 7 |
| Queue | 10 + 5·lvl | |
| Washer value | 1 + 0.15·lvl | |

Upgrade costs: base 50–300, growth 1.35–1.6.

- [ ] **1.1** `FactoryMath` plus the data assets. Verify via `execute_code`:
  - `Simulate` at level 0 for 60 s: collector 10 ducks, glass capped at 6, rest queued.
  - Washer locked → washed 0.
  - **RF4:** `Simulate(…, -100)` returns all zeros; 8 h vs 20 h with the same input after clamping in `OfflineEarnings` are equal; glass and queue never exceed capacity.
- [ ] **1.2** `GlassStorage`, `CollectorMachine`, `WasherMachine`, `MachineUpgrades`, `AutoFeed`, plus the `WashStation` changes and the listener switch to `Washed`. Remove locations, robot and belt.
  - Placeholder scene from primitives in `SceneSetup.Factory`, room in pink and white:
    - hand area at the bottom: tub, steps, glass quad with collider on layer "Glass";
    - collector box top-left, washer box top-right.
  - Area poses, hotspot colliders, and a back button in the HUD.
  - Other spec rules:
    - `CosmeticManager` tub and water targets point to the hand-wash tub;
    - `BoostManager` coins and golden hour also feed `WasherMachine` (reward × `station.BoostMultiplier`) and the collector's rare level (`station.BonusRareLevels` is already used by `Roll()`).
- [ ] **1.3** Save: new keys, migration, refund, "Kaydı Sil". **Offline:** `OfflineEarnings` uses `FactoryMath.Simulate` and the panel shows coins and machine ducks.
- [ ] **1.4** Play-mode verification via MCP:
  - Launch is in Overview with the brush disabled.
  - Tap the hand area → zoom.
  - Tap the glass → a duck drops in. Scrub it → coins, and `DucksCleaned` +1.
  - Buy the washer → coins rise without input.
  - Buy Kapı Mandalı → the next duck arrives about 3 s after a wash.
  - **RF2:**
    - empty glass tap → no duck, hint shown;
    - fill everything → `Paused` true; take one → false.
  - **RF3:**
    - scrub to about 30 %, zoom to the collector and back → same duck, about 30 %;
    - press in Overview over the tub → no scrub;
    - tap during a zoom → ignored.
  - **RF1:**
    - load the user-like save: coins 157, ducks 8, `upgrade.rare_chance`, `item.mini_robot`=1;
    - expect coins 1657 once; reload → still 1657 plus earnings; washer unlocked; rare level shown.
  - Restore PlayerPrefs and keep the console clean. Commit "Factory loop: glass, collector, washer, overview zoom".

## Round 2: Bathroom and machine models (Blender)

**Files**
- Create `Assets/Models/Factory/Bathroom.glb`, `Collector.glb`, `Washer.glb`, plus prefabs.
- Modify `SceneSetup.Factory.cs`: swap the placeholders for the prefabs and keep the hotspot colliders and poses.

**Steps**
- [ ] **2.1** Bathroom in Blender at the spec's layout 3:
  - tiled floor and walls in white and blush pink;
  - hand-wash tub with steps, smooth;
  - glass panel frame; shelves, towels, plants, lamps;
  - larger than bath_day.
  - Materials are flat colours. Bevel and subdivision on curved parts; check with a render.
- [ ] **2.2** Collector: a hopper with a chute or claw; a visible pipe or track toward the glass and the washer.
  - Washer: a drum or spray chamber with a window.
  - Animated parts are separate objects (rotor, claw), animated from code.
- [ ] **2.3** Export the `.glb` files, import, prefab, place.
  - Add a `MachineAnimator` (rotates or bobs named parts while working).
  - Ducks travelling along the pipe are a simple path tween of small duck instances: the collector's routes go glass ← pipe and washer ← pipe.
- [ ] **2.4** Verify:
  - triangle counts within budget (`execute_code` sums `mesh.triangles`);
  - 540×960 screenshots of Overview, hand, collector and washer;
  - nothing blocks the brush ray in the hand area: raycast from the camera to the duck centre hits the duck.
  - Commit "Factory bathroom and machine models".

## Round 3: Toy models

**Files**
- Create `Assets/Models/Toys/{Triceratops,Octopus,Whale,Seal,Turtle,Seahorse}.glb` and prefabs, each with `CleanableSurface`, `MeshRenderer` using the cleanable dirt material, and `DuckTurntable`.
- Modify `DuckType.cs` to add `CleanableSurface model` (null means the duck prefab). `WashStation.RunDuck` instantiates `type.Model ?? duckPrefab`.

**Steps**
- [ ] **3.1** Model each toy in Blender:
  - smooth, 8–20k triangles;
  - one cleanable mesh with non-overlapping UVs (Smart UV, margin 0.02) so the dirt mask paints correctly;
  - glossy rubber colours per the old type (Korsan → blue triceratops, Neon → pink-purple octopus, and so on).
- [ ] **3.2** Assign the models to the six type assets. Accessories are cleared for toys.
- [ ] **3.3** Verify: force each type into the glass and scrub it to 100 % in play mode (the mask reaches completion); screenshot each. Commit "Bath toy rare types".

## Round 4: 1,000,000 goal and pacing

**Files**
- Create:
  - `Assets/Scripts/Progression/GoalTracker.cs`
  - `Assets/Scripts/UI/GoalBar.cs`
  - `Assets/Scripts/UI/EndingPanel.cs`
  - `Assets/Editor/PacingSimulator.cs` (menu "Duck Wash/Simulate Pacing")

**Interfaces**
- `GoalTracker`:
  - `const long Target = 1_000_000`
  - `static readonly long[] Milestones = {10_000, 100_000, 250_000, 500_000, 750_000}`
  - `long Total` (= `station.DucksCleaned`), `bool Reached`
  - `event Action<long> MilestoneReached`, `event Action GoalReached`
  - stats `stats.hand`, `stats.machine`, `stats.playtime`
  - `milestone.<n>` and `goal_reached` keys
- Milestone rewards: 10× the current hand reward ×(index+1) plus a queued rare toy.

**Steps**
- [ ] **4.1** `GoalTracker`, the ending panel (stats plus "Devam Et"), and the goal bar in the top strip.
- [ ] **4.2** `PacingSimulator`:
  - day = two 15-minute sessions (9:00 and 21:00); hand wash 1 duck per 12 s; offline between sessions capped at 8 h;
  - greedy purchases: the cheapest upgrade or item with the best ducks-per-coin gain;
  - logs the day it reaches 1,000,000.
  - Tune the Round 1 curves until the result is day 31–38 (4.5–5.5 weeks).
- [ ] **4.3** Verify:
  - the simulator prints a day in 31–38;
  - **RF5:**
    - set `ducks_cleaned` 9,990 and add 500,000 through `RecordWash` in a loop or via offline → milestones 10k, 100k, 250k and 500k each pay once;
    - set 999,999 and wash one → the ending shows once; "Devam Et" closes it; reload → not shown; the bar shows a plain counter.
  - Commit "1,000,000 duck goal, milestones, ending, pacing".

## Round 5: UI direction A

**Files**
- Download `BarlowCondensed-SemiBold.ttf` and `BarlowCondensed-ExtraBold.ttf` (OFL) plus `OFL.txt` from `github.com/google/fonts` (`ofl/barlowcondensed`) into scratch. Check the TTF signature, then copy to `Assets/UI/Fonts/`. Create TMP SDF assets with the Turkish glyphs `ÇĞİÖŞÜçğıöşü`.
- Create `Assets/Editor/LineIconGenerator.cs` (menu "Duck Wash/Generate Line Icons"). It draws 2 px-stroke icons as 128 px white-on-transparent PNGs: home, machine, cart, grid, coin, glass, collector, washer, back, lock, play, sound on/off, question, star, trophy.
- Modify:
  - `UiPalette.cs` (new palette)
  - `PressableButton.cs` (press = colour invert, no depth offset)
  - every `HudBuilder*.cs` section, including the new overview strip, area plates, machine panels, goal bar and ending
- Delete the Noto icons, Fredoka fonts and the `RoundRect`/`Pill`/`Circle` sprite use. Keep `UiSpriteGenerator` only for the 1 px white sprite and the stripe.

**Steps**
- [ ] **5.1** Fonts, icons, palette and the button.
- [ ] **5.2** Rebuild every screen in direction A per the mockup `ui-direction.html` option A:
  - Top strip: equal ruled cells (coins / area info / goal) with a striped goal bar.
  - Bottom bar: Banyo, Makineler, Dükkan, Koleksiyon. The active cell is filled pink.
  - Lists: ruled rows with a dark price block.
  - Panels: full-width sheets with ruled headers.
  - Area plates in Overview: "CAM 6/10", "8 ördek/dk", "DOLU", "KİLİTLİ · 500".
- [ ] **5.3** Verify:
  - a `grep` over `Assets/Editor/HudBuilder*.cs` finds no `RoundRect`, `Pill`, `Circle` sprite or `Shadow` component, and no emoji icon names;
  - 540×960 screenshots of every screen;
  - the longest Turkish strings fit;
  - the console is clean.
  - Commit "UI direction A: bathroom tile".

## Round 6: Finish

- [ ] Update:
  - `Docs/Modeller.md`: what was built and what could be replaced later;
  - `Docs/Sesler.md`: collector, washer, glass tap, milestone and ending slots;
  - memory notes.
- [ ] Full play-through: launch → Overview → hand area → wash 2 → buy the washer → collector upgrade → back → washer view.
- [ ] Restore the save, take final screenshots, commit, and send the screenshots to the user.
