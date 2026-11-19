# Duck Types Implementation Plan

> Executed inline (user: no subagents). Spec: `Docs/superpowers/specs/2026-11-19-duck-types-design.md`

**Goal:** Rare duck types with tint, accessory, reward multiplier, a Rare Duck Chance upgrade, HUD name + banner, saved unlocks.

## Global Constraints
- Rare ducks are exactly as dirty as classic ones.
- Accessories: no colliders. Save keys added: `upgrade.rare_chance`, `duck_unlocked.<id>`.
- Testing = Unity MCP play-mode scripts; back up/restore PlayerPrefs. Commit after each task.

## Review Focus
1. Tint must survive the per-duck MaterialPropertyBlock writes (mask, glow) — set via Get/Set, never a fresh block.
2. Reward shown "(+N)" and paid must match for rare ducks.
3. Accessory must not block scrubbing (raycast hits duck only).
4. Existing saves: new upgrade starts at level 0; nothing else changes.
5. Banner must not block touches.

### Task 1: Data + shader + spawn
- Create `Assets/Scripts/Gameplay/DuckType.cs`, 4 assets in `Assets/Data/DuckTypes/`, placeholder accessory prefabs, `_Recolor` in `CleanableDirt.shader`.
- Modify `WashStation`: `DuckType classicType; DuckType[] rareTypes; int RareLevel; DuckType CurrentType; int CurrentReward; event Action<DuckType> DuckArrived`; `DuckType Roll()`.
- Verify: force each type, screenshot; roll distribution over 10 000 rolls at L=0 and L=9 within ±1 % of spec; scrub works on accessory-wearing duck.
- Commit "Add rare duck types".

### Task 2: Upgrade, HUD, save
- 4th upgrade asset `RareChance` (clover icon), UpgradeManager pushes level; shop row built by HudBuilder (already iterates Definitions).
- GameHUD: title from `CurrentType`, "(+N)" from `CurrentReward`, rare banner (non-raycast) on `DuckArrived`; CleaningFeedback sparkle on rare arrival.
- GameSave: `duck_unlocked.<id>` on clean, delete in "Kaydı Sil".
- Verify: buy upgrade → chance rises; rare duck pays shown reward; unlock saved; banner shows.
- Commit "Add rare duck chance upgrade, HUD name and banner".
