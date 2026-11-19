# Retention bundle (research items + Phase 5 parts 3–5) — design

Date: 2026-11-19. The user picked items 1–8, 11–16, 18 and 19 from the competitor research
(Moon Sweepers, Potato Please, PowerWash Simulator, idle tycoons, Placid Plastic Duck) and asked for
all of them to be built in one go, with a single approval at the end. Placeholder models first;
the list of models and sounds the user must supply comes at the end.

## Intent

Keep players coming back: a stronger "satisfying" moment per duck, longer-term goals (bosses, orders,
collection, locations), reasons to return (offline income, daily calendar and quests), and a
monetization path (rewarded ads, no-ads, packs) that never blocks a cozy player.

Anti-goals: no generated sounds (empty clip slots + `Docs/Sesler.md`), no real ad/IAP SDK download
without the user's approval, no extra dirt on rare ducks (only the boss is harder), no subagents.

## Approach (my call)

Extend the existing architecture: ScriptableObject data + small MonoBehaviour managers wired in
`Game.unity`, events between systems, PlayerPrefs via `GameSave`-style keys, UI built idempotently by
`HudBuilder`. Alternatives rejected: a central event bus / service locator (bigger refactor, no
gain at this size); separate scenes per location (heavy, breaks the single-scene HUD builder).

A new `BoostManager` (Gameplay) owns temporary multipliers (Köpürt!, 2x coins, Altın Saat) so
`UpgradeManager.Apply` and `WashStation.CurrentReward` read one place.

## Rounds

1. **Feel** — `ProgressChimes`: at 25/50/75 % a light haptic, small sparkle puff, HUD bar pulse and an
   optional chime clip; at 100 % a bigger burst + optional "ding". Tools get their own scrub loop clip
   and haptic interval (`ItemDefinition.scrubLoop`, `hapticInterval`). **Before/after card**: the main
   camera is rendered into a small RenderTexture when the duck lands and again when it is finished;
   a HUD card shows "Önce / Sonra" for ~1.6 s.
2. **Boss + perfect wash** — every 10th duck (`(DucksCleaned+1) % 10 == 0`) is the boss type
   (`4_Boss`, "Dev Çamur Ördek"): scale 1.6, darker dirt, `scrubResistance` 0.4 (brush amount ×0.4),
   reward ×10, "BOSS!" banner, stage label shows "Boss'a N ördek". **Perfect wash**: cleaned within the
   type's `parTime` (10 s, boss 30 s) → +50 % coins, "Kusursuz!" popup, `PerfectWash` event.
3. **Collection** — `DuckType.rarity` (Yaygın/Nadir/Epik/Efsanevi), per-type wash counts
   (`duck_count.<id>`), **mastery** stars at 5/15/40/100 washes. Collection panel (bottom bar button):
   grid of cards, undiscovered = dark silhouette "???", secret ones show a hint. **Passive income**:
   each discovered type pays `incomePerMinute × (1 + mastery)`; ticks into the wallet every 10 s and
   accrues offline. **Secret ducks**: Gece Ördeği (cleaned 00:00–05:59), Gölge Ördek (3 perfect washes
   in a row), Gökkuşağı Ördek (all base types + boss discovered). When a condition is met the secret
   duck is queued as the next duck; once discovered it can roll at 0.5 %.
4. **Abilities, robot, offline** — **Köpürt!** meter fills while scrubbing (~20 s), button lights,
   tap = 6 s of ×2 radius and ×2.5 strength. **Boosts** (rewarded ad): 2x Altın (3 min), Altın Saat
   (+5 rare levels, 3 min). **Mini Robot**: market facility (1500); hovers at the duck and scrubs a
   random spot every 0.25 s; "Robot Hızı" upgrade. **Offline**: `last_seen` saved; on return, up to
   8 h of showcase income + robot ducks (rate from robot speed) shown in a "Sen yokken" panel with
   Topla / 2x Topla (ad).
5. **Start, belt, orders** — new free starting tool **Diş Fırçası** (weak); Sünger now costs 60
   (saves that own it keep it). Story line on the start screen. **Belt**: the next 3 ducks are
   pre-rolled into a queue and shown dirty on a belt beside the tub (boss included). **Orders**:
   one active order ("12 ördek yıka", "2 nadir ördek yıka", "Boss'u yen", "3 kusursuz yıkama"),
   card under the progress card, reward = multiple of current reward, then a new order.
6. **Daily** — 7-day login calendar (streak resets after a missed day; day 7 = gold duck queued + coins,
   optional 2x by ad). 3 daily quests from a pool and 2 weekly quests, claim buttons. Panel "Görevler"
   with two tabs; opens automatically when the calendar is claimable.
7. **Locations** — `LocationDefinition` (id, title, ducks needed, coin multiplier, featured rare type
   with ×2 chance, environment prefab, camera background, water colour). Küvet (0), Çocuk Havuzu (50,
   ×1.5), Kaplıca (150, ×2.5), Korsan Gemisi (400, ×4, Korsan ×2), Uzay İstasyonu (1000, ×7, Neon ×2).
   Map panel lists them with lock state and Git button. Placeholder environments from primitives.
8. **Cosmetics** — `CosmeticDefinition` (category Küvet / Su / Köpük / Alet, colour, cost). Market gets
   a "Görünüm" tab; one equipped per category.
9. **Ads / IAP (stub)** — `AdService.ShowRewarded(callback)` and `ShowInterstitial()` show a fake
   full-screen test ad; interstitial at most every 10 ducks and 4 min, never for no-ads owners.
   `StoreService` (fake purchases): Reklamsız, Başlangıç Paketi (coins + Sonic Fırça), Altın Kesesi.
   Market gets a "Paketler" tab. Real SDK (Unity LevelPlay/Ads + Unity IAP) needs the user's approval.

## Save keys (new)

`duck_count.<id>`, `secret_streak`, `foam_meter`, `last_seen`, `order.*`, `daily.day`, `daily.last`,
`quest.*`, `location`, `cosmetic.<id>`, `cosmetic_eq.<category>`, `no_ads`, `iap.<id>`.
"Kaydı Sil" deletes them all.

## Left to the builder

Exact UI layout (follows the prototype style), tuning numbers (adjust after play test), placeholder
model shapes.
