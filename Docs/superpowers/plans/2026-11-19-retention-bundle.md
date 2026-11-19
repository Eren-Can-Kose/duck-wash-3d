# Retention Bundle Implementation Plan

> **For agentic workers:** executed inline (superpowers:executing-plans) — the user forbids subagents.
> Steps use checkbox (`- [ ]`) syntax.

**Goal:** Build the 9 rounds of the retention bundle in Duck Wash 3D.

**Architecture:** ScriptableObject data + MonoBehaviour managers in `Game.unity`, events between them,
PlayerPrefs in `GameSave`, UI built by `HudBuilder` (menu Duck Wash/Build UI, rerun + save scene after
each UI change). New `BoostManager` holds temporary multipliers.

**Tech Stack:** Unity 6000.6.9f1, URP, uGUI + TextMeshPro, Input System. C# 9 in Assets, C# 6 in MCP `execute_code`.

**Spec:** `Docs/superpowers/specs/2026-11-19-retention-bundle-design.md`

## Global Constraints

- No generated sounds: every new sound is an optional `AudioClip` slot; list it in `Docs/Sesler.md`.
- No ad/IAP SDK download; services are fakes behind `AdService` / `StoreService`.
- Rare ducks keep normal dirt; only the boss is harder.
- All UI text Turkish, Fredoka fonts; touches on panels must not scrub (existing `IsOverUI` check).
- Back up PlayerPrefs before play tests and restore them after.
- Commit after each round, message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- Old saves (no new keys) must load with defaults; Sünger already owned stays owned after its price change.
- Clock moved backwards / huge gap: offline time clamps to 0..8 h; daily calendar never pays twice a day.
- Boss index uses the persisted `ducks_cleaned`, so quitting mid-boss brings the boss back.
- Panels opened during a duck must not let touches scrub through, and the start screen still hides HUD.
- "Kaydı Sil" removes every new key.

Each round's verification below includes the matching check.

---

### Round 1: Feel
**Files:** Create `Assets/Scripts/Feedback/ProgressChimes.cs`, `Assets/Scripts/UI/BeforeAfterCard.cs`;
modify `ItemDefinition.cs` (`AudioClip ScrubLoop`, `float HapticInterval`), `CleaningFeedback.cs`
(swap loop clip + interval from `items.EquippedTool`), `HudBuilder.cs` (BeforeAfter card, bar pulse).
- [ ] `ProgressChimes`: thresholds {0.25,0.5,0.75}; `Haptics.Light`, `sparkle.Emit(12)`, optional `chimeClip`, `GameHUD.PulseProgress()`.
- [ ] `BeforeAfterCard`: `Capture(RenderTexture)` via `cam.targetTexture=rt; cam.Render()` on `DuckArrived` and `DuckCleaned`; show 1.6 s.
- [ ] Verify in play mode: chimes fire 3 times per duck, card shows two different images, console clean. Commit.

### Round 2: Boss + perfect wash
**Files:** modify `DuckType.cs` (`scale`, `scrubResistance`, `parTime`, `dirtColor`, `isBoss`), `WashStation.cs`
(`IsBossNext`, `DucksUntilBoss`, perfect timing, `event Action<int> PerfectWash`), `CleaningBrush.cs`
(strength × surface resistance via `CleanableSurface.Resistance`), `GameHUD.cs` (boss banner, "Boss'a N ördek", "Kusursuz!" popup);
create `Assets/Data/DuckTypes/4_Boss.asset`.
- [ ] Verify: ducks_cleaned=9 → boss spawns at 1.6 scale, reward ×10; fast clean pays +50 %. Commit.

### Round 3: Collection
**Files:** modify `DuckType.cs` (`Rarity`, `incomePerMinute`, `secret`, `hint`, `icon`); create
`Assets/Scripts/Collection/CollectionManager.cs` (counts, mastery `{5,15,40,100}`, unlocks, income tick 10 s,
`IncomePerMinute`, secret conditions, `event Changed`), `Assets/Scripts/UI/CollectionPanel.cs`;
`WashStation.QueueNext(DuckType)`; secret assets `5_Night`, `6_Shadow`, `7_Rainbow`; GameSave keys.
- [ ] Verify: wash count → stars, income ticks into wallet, Gölge queued after 3 perfect washes. Commit.

### Round 4: Abilities, robot, offline
**Files:** create `Gameplay/BoostManager.cs`, `Gameplay/FoamAbility.cs`, `Gameplay/MiniRobot.cs`,
`Save/OfflineEarnings.cs`, `UI/BoostBar.cs`, `UI/WelcomeBackPanel.cs`, `Ads/AdService.cs` (fake, used from here on);
`Data/Items/5_MiniRobot.asset`, `Data/Upgrades/RobotSpeed.asset`; `UpgradeManager.Apply` multiplies boosts.
- [ ] Verify: meter fills while scrubbing, Köpürt! doubles radius 6 s; robot finishes a duck alone; `last_seen` 1 h ago → panel with income. Commit.

### Round 5: Toothbrush, belt, orders
**Files:** `Data/Items/0_Toothbrush.asset` (cost 0), Sponge cost 60; `WashStation` upcoming queue (3);
create `Gameplay/DuckBelt.cs` (dirty display ducks), `Gameplay/OrderManager.cs`, `UI/OrderCard.cs`; start-screen story line.
- [ ] Verify: belt shows the next 3 (boss visible), order completes and pays, sponge still owned for old saves. Commit.

### Round 6: Daily
**Files:** create `Progression/DailyRewards.cs`, `Progression/QuestManager.cs` (+ `QuestDefinition` pool in code), `UI/DailyPanel.cs`.
- [ ] Verify: claim day 1, same day not claimable, gap of 2 days resets to day 1; quests progress and claim. Commit.

### Round 7–9: Locations, cosmetics, ads/IAP
**Files:** `Locations/LocationDefinition.cs`, `Locations/LocationManager.cs`, 5 location assets + placeholder env prefabs,
`UI/MapPanel.cs`; `Cosmetics/CosmeticDefinition.cs`, `Cosmetics/CosmeticManager.cs`, assets, Market "Görünüm" tab;
`Ads/StoreService.cs`, interstitial rule, Market "Paketler" tab.
- [ ] Verify each: travel changes multiplier/environment, cosmetics recolor tub/water/foam/tool, fake ads pay rewards, no-ads stops interstitials. Commit after each.

### Finish
- [ ] Update `Docs/Sesler.md`, `Docs/Modeller.md` (models the user must send), memory; final screenshots; ask the user for approval.
