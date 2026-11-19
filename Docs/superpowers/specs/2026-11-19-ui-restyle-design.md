# Duck Wash 3D — UI Restyle (Part 1 of the Phase 5 bundle)

Date: 2026-11-19
Status: draft, awaiting approval (builder check done)

## Context and why

The user supplied an HTML prototype (`C:\Users\erenc\Downloads\duck_wash_3d_prototipi.html`) and wants the game to look
like it: bright "bubbly bathroom" style — sky blue / amber / white palette, rounded Fredoka font, chunky "3D" buttons that
press down, white-bordered cards, rising soap bubbles. The current UI is a functional placeholder (grey/white uGUI
boxes, LegacyRuntime font).

The user chose to bring in *everything* from the prototype together with Phase 5. That bundle is split into five parts,
built, tested and committed in this order:

1. **UI restyle + new screens** (this document)
2. Duck types: Pirate / Cyber Neon / King Gold ducks with accessories and reward multipliers, "Rare Duck Chance" upgrade
3. Boss duck every 10 ducks
4. Collection showcase + passive income
5. "Köpürt!" foam blast ability + Mini Foam Robot

Parts 2–5 get their own design documents.

## Goals

- Restyle all existing UI to the prototype's look (palette, font, buttons, cards, panels).
- **Full-screen 3D** (user's decision): the bathtub/duck scene fills the screen; HUD panels and the bottom bar float on
  top. The prototype's framed play-area card is *not* reproduced.
- New screens/elements:
  - **Start screen**: logo card "DUCK WASH 3D" with subtitle "🫧 Köpürt • Temizle • Fabrikayı Büyüt 🫧", big amber
    "▶ OYNA" button, small caption, top bar with sound toggle and "❓ Nasıl Oynanır?". Behind it the real 3D scene
    with the current duck; rising bubbles over it. Slide-up exit animation on play.
  - **How-to-play modal**: three rows (Ovalayarak Temizle / Fabrikayı Güçlendir / Nadir Ördekleri Keşfet) and a
    "Harika, Başlayalım!" button. Text adapted to our game.
  - **Sound toggle**: mutes/unmutes all audio (AudioListener volume), choice saved. The game ships silent for now;
    the toggle is ready for when sounds are added.
  - **Home button (🏠)** in the HUD returns to the start screen; the duck being cleaned is kept as is.
  - **Duck label** in the HUD: "Ördek #N" (total ducks seen, persisted) over the duck type name
    ("Klasik Sarı Ördek" until Part 2 adds types).
- HUD layout (top to bottom): row of [🏠] [duck label pill] [amber coin pill "🪙 1.250 (+12)"]; under it a white card
  "🫧 Temizlik Oranı (Hedef: %85)" with live "%42" and a gradient progress bar (sky → cyan → emerald).
- Bottom bar: amber "🛒 Dükkan" button (the current Market button, renamed). "Köpürt!" and "Koleksiyon" buttons are
  added by Parts 5 and 4 — no dead buttons now. A red badge dot on Dükkan when something is affordable.
- **Dükkan (shop) modal**, restyled: header with 🛒 icon, title "Dükkan", subtitle, red round ✕; balance row
  "Mevcut Altın Bakiyesi: 1.250 🪙"; the two existing tabs (Güçlendirmeler / Eşyalar) kept; content becomes a
  scrollable list of rows: icon tile on the left, name + level pill + description in the middle, amber
  "Yükselt / 🪙 45" button on the right (items: "Satın Al", "Kuşan", "Kullanılıyor", "Sahipsin" states).
- Scrub hint restyled as the prototype's dark pill with a gentle bounce; still hides after the first duck.
- "+N 🪙" coin popup restyled (amber, outlined), same pop/rise/fade motion.
- Buttons press down (translate + shadow shrink) and disabled buttons look faded/greyed, as in the prototype.

## Non-goals

- No gameplay or economy changes in this part (costs, multipliers, completion threshold stay as they are).
- No new sounds (sound list in `Docs/Sesler.md` gets the button "pop" entry only if missing).
- No 2D drawn duck — the start screen shows the 3D duck.
- No UI Toolkit migration.

## Anti-goals (would be a failure even if it works)

- Text that is blurry or unreadable on a phone, or Turkish characters (ş ğ ı İ ç ö ü) missing from the font.
- UI that blocks scrubbing the duck in the middle of the screen, or brush strokes that start through UI.
- Breaking existing behaviour: upgrades, items, saving, coin popup, progress, turntable rotation.
- Losing the player's save.

## Constraints

- Unity 6000.6.9f1, URP, portrait 1080×1920 reference (CanvasScaler match 0.5), Android target.
- Emoji do not render in Unity text → icons must be images.
- Assets must be licensed for commercial use.
- `CleaningBrush.IsOverUI` uses `EventSystem.RaycastAll`; every full-screen panel that should block brushing must
  have a raycast-target graphic, and purely decorative graphics must have `raycastTarget = false`.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **A. Keep uGUI, switch text to TextMeshPro, generated 9-slice sprites (chosen)** | Crisp SDF text with outlines/shadows like the prototype; existing scripts and tests keep working; needs a small set of generated sprites. |
| B. Rebuild in UI Toolkit (USS ≈ CSS) | Closest to the prototype's CSS, but rewrites all UI code and the brush's UI check; shadows/gradients still need images. |
| C. Keep uGUI + legacy Text | No infrastructure change, but large bold text is blurry and outlines look crude; loses the prototype's feel. |

The user asked to go with the recommendation: **A**.

## How (decided parts)

- **Text**: TextMeshPro (bundled with `com.unity.ugui` 2.6.0). Font: **Fredoka** (Google Fonts, SIL OFL 1.1),
  *static* **SemiBold** and **Bold** files *(my call: TMP only reads a variable font's default Regular instance, and
  the prototype's look depends on heavy weights)* → two TMP font assets including Turkish glyphs (Bold for titles,
  buttons and numbers; SemiBold for descriptions). Nunito not needed. Scripts switch their `Text` fields to `TMP_Text`.
- **Icons**: **Google Noto Emoji** PNGs (Apache 2.0) for 🪙 🏠 🔊 🔇 ❓ 🛒 🫧 🧽 🚿 💰 👆 💦 ⚡ 🔥 ✨, imported as
  sprites. (Part 2–5 icons — 🏆 🤖 🍀 👑 🏴‍☠️ 🕶️ — fetched now too so later parts don't need another download.)
  License files kept next to the assets.
- **Shapes**: a small editor script generates rounded-rectangle / pill / circle sprites (white, 9-slice borders) and
  gradient overlays; colours come from `Image.color` + a vertical gradient sprite. Button "3D" depth = a darker
  copy of the shape offset downward behind the face.
- **Palette** (from the prototype's Tailwind classes): sky-200 `#BAE6FD`, sky-400 `#38BDF8`, sky-600 `#0284C7`,
  amber-300 `#FDE047`→amber-500 `#F59E0B` (buttons), amber-700 `#B45309` (button depth), slate-800 `#1E293B` (text),
  slate-500 `#64748B` (secondary text), rose-500 `#F43F5E` (close / badge), emerald-400 `#34D399`.
- **Scripts** (new, in `Assets/Scripts/UI/`): `PressableButton` (press-down animation), `StartScreen`
  (show/hide + slide animation, OYNA/home wiring, blocks gameplay input while shown), `HowToPanel`,
  `SoundToggle` (AudioListener.volume + PlayerPrefs `sound_on`), `BubbleLayer` (rising bubble images),
  `ShopBadge`. Existing `GameHUD`, `UpgradeButton`, `ItemButton`, `MarketPanel` are updated, not replaced.
- **Duck counter** *(my call)*: `WashStation` gains a persisted count of **cleaned** ducks (PlayerPrefs
  `ducks_cleaned`), incremented when a duck completes — not on spawn, so killing/relaunching the app never advances
  it. The HUD shows "Ördek #(cleaned + 1)". Part 3's "boss every 10 ducks" will key off this same counter. Existing
  saves start at #1 (the count was never stored before).
- Scene objects are built by editor code through the Unity MCP, as before.

## Left to the builder

- Exact pixel sizes/spacing, within the prototype's proportions scaled to 1080×1920.
- Animation curves and durations (prototype values as a starting point: slide-up 0.55 s, coin popup 0.95 s).
- How-to text wording (adapted to our mechanics: sponge/tools/upgrades; rare ducks "yakında" until Part 2).
- Whether the shop list needs a ScrollRect now (5 upgrade/item rows fit; add it anyway for later parts).

## Downloads this needs (user approval required)

- Fredoka static fonts `Fredoka-SemiBold.ttf` and `Fredoka-Bold.ttf` (~47 KB each) from the designer's upstream
  repo `github.com/hafontia-zz/Fredoka-One` (branch `gh-pages`, `fonts/ttf/`; google/fonts only ships the
  variable file) plus `OFL.txt` from `github.com/google/fonts` `ofl/fredoka` (OFL). *Approved 2026-11-19.*
- Noto Emoji PNGs (~20 files, 128 px, ~10 KB each) from `github.com/googlefonts/noto-emoji` (Apache 2.0).

## Verification

- Play-mode test via MCP: start screen → OYNA → scrub a duck to completion → coins/popup → open Dükkan, buy an
  upgrade and an item → home → back; sound toggle persists; ducks-seen counter persists.
- Portrait 540×960 screenshots of start screen, HUD, Dükkan (both tabs) and how-to modal compared with the prototype.
- Console free of errors; Turkish characters render.
- User's save backed up before tests and restored after.
- Commit at the end.
