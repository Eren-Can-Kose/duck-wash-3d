# Bathroom Factory redesign: design

Date: 2026-12-06. Decided with the user in conversation. Marked *(my call)* where I filled a gap; the user can overrule.

## Intent and why

Duck Wash 3D becomes a single, larger **white and pink bathroom factory** with three areas:
- hand washing,
- an automatic **collector machine**,
- an automatic **washer machine**.

A **1,000,000 duck goal** keeps players coming back for about **5 weeks** of regular play. The bath_day model is the visual reference, but the game gets its own models built in Blender.

The current UI looks "made by AI", which the user wants gone. That means:
- no rounded cards,
- no soft drop shadows,
- no emoji,
- no "everything looks like a template" feel.

## Goals

1. **One bathroom, three areas** (layout 3, user's pick). Seen from above:
   - both machines sit side by side at the top: collector on the left, washer on the right;
   - the hand-washing area takes the bottom of the screen.
2. **Overhead start.** The game opens on a top-down view of the bathroom.
   - Tapping an area zooms the camera into it with an animation.
   - A back button zooms out again.
3. **Glass and hand washing.** In front of the hand-washing tub is a glass panel, with dirty ducks waiting behind it.
   - Tapping the glass brings one duck forward into the tub, where the player scrubs it as today.
   - Auto-feed comes from **several purchasable products**, not one.
4. **Collector machine** (user picked option B). It brings dirty ducks and feeds two places:
   - the glass storage of the hand-washing area,
   - the washer machine's queue.
5. **Washer machine.** It washes the ducks in its queue by itself and pays coins.
6. **Machine upgrades.** Both machines have properties the player upgrades with coins.
7. **Special toys.** Rare and secret ducks become other bath toys (rubber triceratops style). Each is its own model.
8. **1,000,000 ducks.** Machine-washed ducks count.
   - Reaching the goal shows an ending screen.
   - The player can keep playing afterwards.
9. **New UI in direction A, "bathroom tile"** (user's pick from the mockups):
   - sharp corners and thin dark rule lines;
   - flat colour blocks;
   - a condensed typeface;
   - simple line icons.
10. **Models built by me in Blender** (user picked option A).
    - The user's condition: not "very low poly", not pixelated, not cheap-looking.

## Non-goals

- The five locations (Küvet, Çocuk Havuzu, Kaplıca, Korsan Gemisi, Uzay İstasyonu) are removed, along with the map panel and location multipliers. The user's choice: one big bathroom.
- No new sounds. Empty clip slots only, listed in `Docs/Sesler.md`.
- No multiplayer and no extra scenes. Everything stays in `Game.unity`.

## Anti-goals (failure even if it works)

- Any rounded card, blurred shadow or emoji in the new UI.
- Models that look blocky, faceted, pixelated or cheap.
  - Curved things (tub, toys, machine housings) must read as smooth.
- Losing the player's save: coins, upgrades, tools, collection and the ducks-cleaned count must carry over.
- The 1,000,000 goal reachable in days, or needing months.
- Machines that keep running with nothing to feed them, or ducks appearing from nowhere: the flow must be visible.
- Touches on UI or on the glass scrubbing the duck.

## Constraints

- Unity 6000.6.9f1, URP, portrait 1080×1920, Android first.
- Existing architecture:
  - ScriptableObject data;
  - small MonoBehaviour managers wired in `Game.unity`;
  - events between systems;
  - PlayerPrefs through `GameSave`;
  - UI built idempotently by `HudBuilder` (menu "Duck Wash/Build UI");
  - scene objects wired by `SceneSetup` (menu "Duck Wash/Setup Systems").
- Models come from Blender (Blender MCP) as `.glb` and are imported with glTFast.
  - Every model is behind a prefab, so a better model can replace it later without code changes.
  - No colliders on decorative models (they block the brush ray). Only the glass and the area hotspots get colliders.
- Downloads need the user's approval with name, source and size. This includes the new font.
- Commit after every round. Back up the user's PlayerPrefs before play tests and restore them after.
- No subagents.

## Approaches considered (models)

| Approach | Trade-off |
|---|---|
| **A. I build everything in Blender (chosen)** | One consistent style; no licence questions; easy to change. Less detail than a Sketchfab artist's work. |
| B. Modify and extend bath_day.glb | Faster and detailed, but its Sketchfab licence may forbid changes or require credit, and new and old parts would clash. |
| C. The user supplies models, I place them | Best visuals; depends on the user finding models; style depends on what is found. |

For the code there is one sensible way: extend the single scene. The rejected alternative was one scene per area. It would break the single-scene HUD builder and make the zoom animation a scene load.

## How (decided parts)

### Game loop

```
 [Collector] --dirty ducks--> [Glass storage] --tap glass / auto-feed--> [Hand wash] --> coins
      |
      +-------dirty ducks---> [Washer queue] --------------------------> [Washer] -----> coins
```

**Collector**
- Every `interval` seconds it brings `batch` dirty ducks.
- Routing *(my call)*:
  - the glass is filled first, up to its capacity;
  - the rest goes to the washer queue, up to its capacity;
  - when both are full the collector pauses and shows "DOLU".
- The boss duck (every 10th duck counted by `ducks_cleaned`) and secret toys always go to the glass, so the player washes them by hand *(my call)*.
- Rare toys can go to either place.

**Collector upgrades** *(my call)*:
- interval (speed);
- batch size;
- glass capacity;
- rare toy chance.
  - This replaces today's "Nadir Ördek Şansı" upgrade. The current level carries over.

**Glass**
- If the glass has ducks and the tub is empty, tapping the glass slides one duck into the tub.
- If the glass is empty, nothing happens beyond a short "Cam boş" hint.

**Auto-feed products** *(my call)*. Three tool-style items in the shop, each better than the last:

| Item | Cost | Effect |
|---|---|---|
| Kapı Mandalı | 2,000 | Next duck comes by itself 3 s after a wash |
| Yaylı Kapak | 25,000 | 1 s |
| Sürekli Akış | 250,000 | Instantly |

**Washer**
- Washes `parallel` ducks at a time.
- Each takes `washTime` seconds.
- Each pays `duck value × type multiplier × washer value bonus`.
- Coins go straight to the wallet, with a floating "+N" in the machine area.

**Washer upgrades** *(my call)*:
- speed;
- parallel slots;
- value bonus;
- queue capacity.

**What stays**
- The hand-washing upgrades: Temizlik Gücü, Fırça Alanı, Ördek Değeri.
- Tools, Köpürt!, boss, perfect wash, orders, daily calendar and quests, collection and mastery, passive income, cosmetics, ads and IAP.

**Counting** *(my call)*
- Machine-washed ducks count for the goal, orders, quests and collection counts.
- Perfect wash and Köpürt! apply to hand washing only.

**Starting state** *(my call)*
- A new player owns the collector at level 1 (slow), and the glass starts with 3 ducks, so washing can start at once.
- The washer is locked until bought for 500 coins, which happens early. Its area shows a "KİLİTLİ · 500" plate.
- Existing saves get the washer for free.

**Machine areas** *(my call)*
- The player only watches and upgrades in the machine areas. There is no tapping to collect, so the machine screens stay calm.

**Other rules** *(my call)*
- Boosts (2x Altın, Altın Saat) also apply to the washer's coins and the collector's rare chance.
- Tub and water cosmetics recolour the hand-washing tub.

**Offline**
- The existing "Sen yokken" system computes up to 8 h of collector plus washer output (washer income and ducks counted).
- It also tops up the glass storage.
- This replaces today's robot offline ducks.

**Removed**
- Mini Robot item, Robot Hızı upgrade, duck belt, locations, map panel, `EnvironmentLayout` and `LocationManager`.
- Players who bought the Mini Robot get its 1,500 coins back once *(my call)*.

### Overhead view and zoom

- On launch the camera looks down at the whole bathroom.
  - Each area has a tile-style label plate with its name and live status, e.g. "CAM 6/10", "8 ördek/dk", "DOLU".
  - The title "DUCK WASH 3D" sits in a header strip, replacing the current start screen *(my call)*.
- Tapping an area zooms in.
  - The camera moves along a smooth path into that area's pose, over about 0.8 s, ease in-out.
  - The area's UI appears after the zoom.
- The back button zooms out to the overhead view.
- While zoomed into a machine the player sees:
  - the machine working;
  - its stats;
  - its upgrade list.
- The hand-washing area keeps today's scrubbing.

### Goal: 1,000,000 ducks

- A thin progress bar with "8.214 / 1.000.000" sits in the top strip, always visible.
- Milestone rewards (coins and a toy) at 10k, 100k, 250k, 500k and 750k *(my call)*.
- At 1,000,000 an ending screen shows:
  - total play time;
  - ducks washed by hand vs by machine;
  - the most washed toy;
  - coins earned;
  - a "Devam Et" button.
- The goal is saved as reached, and the bar becomes a plain counter.

**Pacing target**
- About 5 weeks for a regular player: two sessions a day of about 15 minutes, plus offline time.
- That is roughly 28,600 ducks a day on average, so late-game machines must reach tens of ducks per minute.
- The builder tunes the cost and growth curves to hit this. Check it with a simulation script over 35 days of that play pattern, aiming for 4.5–5.5 weeks.

### Special toys

- Rare and secret types keep their rarity tiers, multipliers, mastery and collection.
- Their model becomes a bath toy:

| Current type | New toy |
|---|---|
| Korsan | Triceratops |
| Siber Neon | Octopus |
| Kral Altın | Golden whale |
| Gece | Sleepy seal |
| Gölge | Turtle |
| Gökkuşağı | Seahorse |

  - *(my call)* The boss stays a big muddy duck.
- Toys must be cleanable like the duck:
  - UVs suited to the dirt mask;
  - the `CleanableSurface` setup;
  - a single mesh, or one cleanable mesh plus non-cleanable details.

### Models (Blender)

**Quality bar** (user):
- smooth, not faceted;
- curved parts use subdivision or auto-smooth with bevels;
- no pixelated textures: colours come from materials, or from textures baked at a size that stays sharp on a phone.

**Budget** *(my call)*:
- toys about 8–20k triangles each;
- each machine about 20–40k;
- the whole visible bathroom under about 250k.

**Palette**
- White and pink, with soft aqua for the glass and water.
- Tiles: white and blush pink.

**Pieces**
- The room: tiled floor and walls, larger than bath_day.
- The hand-washing tub and steps.
- The glass panel.
- The collector machine: a chute or claw that drops dirty ducks into a hopper. Ducks visibly travel to the glass and to the washer via a pipe or track.
- The washer machine: a drum or spray chamber with visible ducks inside.
- Six toys.
- Decor: shelves, towels, plants, lamps.

Exported as `.glb` into `Assets/Models/Factory/`, each behind a prefab.

### UI direction A: "bathroom tile"

**Shapes**
- Sharp-cornered rectangles.
- 2 px dark rules (`#3A2230`) that divide areas.
- Flat fills; no shadows; no rounded corners.

**Palette**
| Name | Value |
|---|---|
| ink | `#3A2230` |
| pink | `#E0457B` |
| light pink | `#F07CA2` |
| tile background | `#FBEFF3` |
| white | `#FFFFFF` |
| glass aqua | `#7FC4D8` |

**Type**
- A condensed sans in bold, used for labels and numbers. Upper-case small labels with letter spacing.
- Proposed font: **Barlow Condensed** (SIL OFL, Google Fonts), SemiBold and ExtraBold. This is a download and needs the user's approval.
- Fredoka is retired.

**Icons**
- Simple line icons generated as sprites by an editor script.
- They replace the Noto emoji PNGs, which are removed.

**Layout**
- Top strip of equal cells: coins, current area info, goal.
- A thin striped goal bar under it.
- A bottom bar of equal cells with icon and label: Banyo, Makineler, Dükkan, Koleksiyon.
- The active cell is filled pink.
- Lists are ruled rows with a dark price block on the right.
- Panels are full-width sheets with ruled headers, not floating cards.
- The mockup in `.superpowers/brainstorm/` (`ui-direction.html`, option A) is the reference.

### Save

**New keys**
- `machine.collector.<prop>` and `machine.washer.<prop>` (upgrade levels);
- `glass_count`, `washer_queue`, `autofeed_tier`;
- `goal_reached`;
- `stats.hand`, `stats.machine`, `stats.playtime`;
- `milestone.<n>`;
- `robot_refunded`.

**Kept**
- Every existing key except `location` and the robot items.

**Migration**
- `upgrade.rare_chance` becomes the collector's rare chance level.
- The ducks-cleaned count is kept.

**"Kaydı Sil"** deletes all new keys.

## Order of work (each round is built, tested and committed)

1. **New loop with placeholder shapes:**
   - areas, overhead view and zoom;
   - glass and tap;
   - collector and washer with upgrades;
   - auto-feed items;
   - offline;
   - save migration;
   - removal of locations, robot and belt.
2. **Bathroom and machine models** in Blender.
3. **Toy models**, made cleanable.
4. **1,000,000 goal**, milestones, ending screen, pacing simulation.
5. **New UI** (direction A) across every screen, plus the font and icon swap.
6. Update `Docs/Modeller.md` and `Docs/Sesler.md`, final screenshots, user approval.

## Left to the builder

- Exact numbers for costs, growth, intervals and capacities, within the pacing target.
- Camera poses and zoom curve.
- Exact model shapes within the palette and quality bar.
- Pixel layout of each screen within direction A.
- Wording of hints and labels.
