# Duck Wash 3D — Duck Types (Part 2 of the Phase 5 bundle)

Date: 2026-11-19 · Status: approved by the user in conversation ("güncellemeye başla")

## Intent
Rare ducks make each new duck a small lottery and give the player something to chase (and, in Part 4, to collect).
Classic Yellow stays the common duck; Pirate, Cyber Neon and King Gold are rare, look different and pay more.

## Goals
| Type | Look (clean surface) | Accessory (placeholder primitives) | Reward |
|---|---|---|---|
| Klasik Sarı Ördek | today's texture | none | ×1 |
| Korsan Ördek | blue | black pirate hat | ×2.5 |
| Siber Neon Ördek | pink-purple, extra shine | cyan visor | ×5 |
| Kral Altın Ördek | gold, very shiny | gold crown | ×12 |

- New 4th upgrade "Nadir Ördek Şansı" (shop, Güçlendirmeler tab): base cost 75, cost growth ×1.8, max level 10.
  Chances at level L (shown as Sv.L+1): Pirate 8 % + 2 %·L, Neon 3 % + 1 %·L, Gold 1 % + 0.5 %·L (≈47 % rare at max).
- Reward = round(Ördek Değeri coins × type multiplier). The HUD "(+N)" shows the current duck's real reward.
- HUD duck label shows the type name. A rare arrival shows a short banner "✨ NADİR ÖRDEK! ✨ / <name> ×<mult>" and plays the sparkle.
- Cleaned types are saved (`duck_unlocked.<id>` = 1) for Part 4's collection.

## Non-goals / anti-goals
- **Dirt level is not increased** for rare ducks (user). Harder ducks belong to Part 3 (boss).
- Accessories are not tied to Ördek Değeri. No new sounds now (Sesler.md #8 already lists the rare-duck sound).
- Must not break: cleaning (accessories have no colliders), save, shop, existing upgrade levels.

## Approach (one sensible way)
`DuckType` ScriptableObjects + type roll in `WashStation` at spawn, applied per instance (MaterialPropertyBlock tint
+ accessory child). Rejected: one prefab per type (same settings duplicated four times, four places to swap models).
Shader gets `_Recolor` (0..1): clean albedo = lerp(texture × tint, luminance(texture) × tint, _Recolor) so a yellow
texture can become blue/pink without turning green.

## Decided how
- `DuckType` (id, title, rewardMultiplier, cleanColor, recolor, cleanSpecular, cleanGloss, baseChance, chancePerLevel, accessory prefab).
- `WashStation`: classic + rare types, `RareLevel`, `CurrentType`, `CurrentReward`, `event DuckArrived(DuckType)`; pays `CurrentReward`.
- `UpgradeManager` gets the 4th definition and pushes its level to `WashStation.RareLevel`.
- Placeholder accessories: prefabs in `Assets/Models/Accessories`, no colliders, children of the duck so they turn with it.

## Left to the builder
Accessory shapes/placement, exact tints, banner layout/animation (prototype style), shop row icon (clover).
