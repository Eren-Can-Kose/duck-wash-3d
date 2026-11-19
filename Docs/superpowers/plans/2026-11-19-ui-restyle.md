# UI Restyle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give Duck Wash 3D the look of the HTML prototype (palette, Fredoka, 3D buttons, cards), add start screen, how-to modal, sound toggle, home button and "Ördek #N" label, and restyle the shop as a list.

**Architecture:** Keep uGUI. Text moves to TextMeshPro with two Fredoka SDF font assets. All shapes come from a few generated white 9-slice sprites tinted per element. The whole HUD canvas is (re)built by one editor menu command, `Duck Wash/Build UI`, so layout lives in code and can be rebuilt idempotently; runtime behaviour stays in small MonoBehaviours.

**Tech Stack:** Unity 6000.6.9f1, URP 17.6, uGUI 2.6.0 + TextMeshPro, Input System 1.20.1, Unity MCP (execute_code) for building and play-mode checks.

**Spec:** `docs/superpowers/specs/2026-11-19-ui-restyle-design.md`

## Global Constraints

- Portrait reference 1080×1920, CanvasScaler ScaleWithScreenSize, match 0.5.
- Fonts: Fredoka Bold (titles, buttons, numbers) and Fredoka SemiBold (descriptions); must contain `şğıİçöüŞĞÇÖÜ`.
- Icons: Noto Emoji 128 px PNGs from `https://raw.githubusercontent.com/googlefonts/noto-emoji/main/2D/png/128/emoji_u<codepoint>.png`.
- Palette: sky-200 `#BAE6FD`, sky-400 `#38BDF8`, sky-600 `#0284C7`, sky-700 `#0369A1`, amber-300 `#FDE047`, amber-500 `#F59E0B`, amber-700 `#B45309`, amber-950 `#451A03`, slate-800 `#1E293B`, slate-500 `#64748B`, slate-100 `#F1F5F9`, rose-500 `#F43F5E`, cyan-400 `#22D3EE`, emerald-400 `#34D399`.
- Decorative graphics `raycastTarget = false`; full-screen modals/start screen have a raycast-target backdrop.
- No gameplay/economy value changes. Completion target shown as "%85".
- Save keys added: `ducks_cleaned` (int), `sound_on` (int 1/0). Existing keys untouched.
- Testing = Unity MCP play-mode scripts (project has no test framework); back up PlayerPrefs before each play test and restore after.
- Commit after every task, message ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. Pressing on a HUD element then dragging over the duck must not scrub (gesture decided at press start) — check with the new top bar and Dükkan button.
2. While the start screen or a modal is open, touches never scrub or rotate the duck.
3. Long Turkish strings ("Basınçlı Yıkama Tabancası", big coin numbers like "1.234.567 (+1.250)") must not overflow their pills/rows — TMP auto-size or ellipsis.
4. Returning home mid-clean and pressing OYNA keeps the same duck and its progress.
5. Sound off persists across restarts and also mutes sounds added later (AudioListener.volume, not per-source).

---

### Task 1: Fonts, icons and generated sprites

**Files:**
- Create: `Assets/UI/Fonts/Fredoka-Bold.ttf`, `Fredoka-SemiBold.ttf`, `OFL.txt`, `Fredoka-Bold SDF.asset`, `Fredoka-SemiBold SDF.asset`
- Create: `Assets/UI/Icons/*.png` + `LICENSE-NotoEmoji.txt` (Apache 2.0 text)
- Create: `Assets/Editor/UiSpriteGenerator.cs` → `Assets/UI/Sprites/RoundRect.png`, `Pill.png`, `Circle.png`, `GradientV.png`

**Interfaces:**
- Produces: icon sprites named by meaning: `coin`(1fa99) `home`(1f3e0) `sound_on`(1f50a) `sound_off`(1f507) `question`(2753) `cart`(1f6d2) `bubbles`(1fae7) `sponge`(1f9fd) `shower`(1f6bf) `money_bag`(1f4b0) `point_up`(1f446) `splash`(1f4a6) `zap`(26a1) `fire`(1f525) `sparkles`(2728) `play`(25b6) `trophy`(1f3c6) `robot`(1f916) `clover`(1f340) `crown`(1f451) `pirate_flag`(1f3f4_200d_2620) `sunglasses`(1f576) `duck`(1f986) `lock`(1f512).
- Produces: `RoundRect` (64×64, radius 24, 9-slice border 28), `Pill` (64×64, full radius, border 31), `Circle` (64×64), `GradientV` (4×64, white→black alpha ramp used as overlay) — all white, Sprite, FullRect, readable off.

- [ ] Step 1: Download fonts from `https://raw.githubusercontent.com/hafontia-zz/Fredoka-One/gh-pages/fonts/ttf/Fredoka-{Bold,SemiBold}.ttf` and `OFL.txt` from `https://raw.githubusercontent.com/google/fonts/main/ofl/fredoka/OFL.txt` into a scratch folder, check each is a TTF (first bytes `00 01 00 00`), then copy into `Assets/UI/Fonts/`.
- [ ] Step 2: Download the 24 icons above into scratch, verify PNG signature, copy to `Assets/UI/Icons/<name>.png`; import as Sprite (2D/UI), max size 128, compression none-ish (High Quality), mipmaps off.
- [ ] Step 3: Import TMP Essential Resources if `Assets/TextMesh Pro` is missing (`TMP_PackageResourceImporter.ImportResources(true,false,false)`), then create the two SDF font assets (`TMP_FontAsset.CreateFontAsset`, sampling 90, padding 9, atlas 1024, dynamic population) and add character set ASCII + `ÇĞİÖŞÜçğıöşü₺•`.
- [ ] Step 4: Write `UiSpriteGenerator` (menu `Duck Wash/Generate UI Sprites`) producing the four sprites with anti-aliased edges and setting `spriteBorder`.
- [ ] Step 5: Verify via MCP: both font assets `HasCharacters("şğıİçöüŞĞÇÖÜ")` true; 24 icon sprites load; 4 shape sprites have the borders above; console has no errors.
- [ ] Step 6: Commit "Add Fredoka fonts, Noto icons and generated UI sprites".

### Task 2: UI kit runtime pieces

**Files:**
- Create: `Assets/Scripts/UI/UiPalette.cs`, `Assets/Scripts/UI/PressableButton.cs`

**Interfaces:**
- Produces: `static class UiPalette` with `public static readonly Color` fields named after the Global Constraints palette (`Sky200 … Emerald400`, plus `White`).
- Produces: `PressableButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler` with `[SerializeField] RectTransform face; float pressDepth = 10f;` — on press moves `face` down by `pressDepth` (the darker "depth" image behind stays), restores on release/exit; does nothing when the sibling `Button` is not interactable. Disabled look: a `CanvasGroup` alpha 0.55 driven by `Button.interactable` each frame it changes.

- [ ] Step 1: Implement both files.
- [ ] Step 2: Verify via MCP in play mode on a temporary test button: pointer down offsets `face.anchoredPosition.y` by −10, up restores; non-interactable → alpha 0.55 and no offset. Delete the temp object.
- [ ] Step 3: Commit "Add UI palette and pressable 3D button".

### Task 3: Persisted duck counter

**Files:**
- Modify: `Assets/Scripts/Gameplay/WashStation.cs` (`DucksCleaned` property), `Assets/Scripts/Save/GameSave.cs`

**Interfaces:**
- Produces: `WashStation.DucksCleaned { get; }` now loaded from save; `public void LoadDucksCleaned(int count)`; existing `event Action<CleanableSurface,int> DuckCleaned` fires after the increment.
- Produces: `GameSave` saves `ducks_cleaned` on `DuckCleaned`, deletes it in "Kaydı Sil".

- [ ] Step 1: Implement.
- [ ] Step 2: Verify via MCP: set `ducks_cleaned`=7, play, read `DucksCleaned`==7; complete one duck (scrub loop as in earlier tests) → 8 and PlayerPrefs 8; restart play → 8. Restore prefs.
- [ ] Step 3: Commit "Persist cleaned duck count".

### Task 4: HUD restyle (top bar, progress card, hint, popup, Dükkan button)

**Files:**
- Create: `Assets/Editor/HudBuilder.cs` (menu `Duck Wash/Build UI`; builds the HUD from scratch under `HUD`, reusing existing component instances' references where they exist; later tasks add sections to it)
- Create: `Assets/Scripts/UI/ShopBadge.cs`
- Modify: `Assets/Scripts/UI/GameHUD.cs`

**Interfaces:**
- Consumes: Task 1 sprites/fonts, Task 2 `UiPalette`, `PressableButton`, Task 3 `DucksCleaned`.
- Produces: `GameHUD` fields switch to `TMP_Text coinText, progressPercentText, duckStageText, duckTitleText; TMP_Text coinPopupTemplate`; stage text = `$"Ördek #{station.DucksCleaned + 1}"`, title = `"Klasik Sarı Ördek"` (const until Part 2); percent text = `$"%{Mathf.FloorToInt(progress*100)}"`; coin text keeps `"{coins:N0} (+{perDuck:N0})"` with the bracket part in a smaller `<size=70%>` amber-950/70 span; popup text `"+N"` with a coin icon child.
- Produces: `ShopBadge : MonoBehaviour` (`[SerializeField] UpgradeManager upgrades; ItemManager items; Wallet wallet; GameObject dot`) — dot active when any non-maxed upgrade or unowned item is affordable.
- Layout (1080×1920, top safe margin 40): row y −110: home button 130×130 white 3D; duck label pill (flex, white 85%, stage 30 px sky-600, title 40 px slate-800); coin pill amber-400 with white 8 px border, icon 64 + text 52 px amber-950. Progress card y −270, 1000×120 white 85%: label "Temizlik Oranı (Hedef: %85)" 30 px with bubbles icon, percent sky-600 right, bar 960×36 slate-200 pill with sky-400→cyan-400→emerald-400 gradient fill. Hint: dark pill (slate-900 80%, white border) above bottom bar, bounce ±12 px 1 s. Bottom: amber 3D "Dükkan" button 340×170 bottom-left of a 3-column grid (columns 2–3 empty until Parts 4/5), cart icon above label, badge dot top-right rose-500.

- [ ] Step 1: Write `HudBuilder` section for top bar, progress card, hint, popup template, bottom bar; run it via MCP.
- [ ] Step 2: Update `GameHUD` and add `ShopBadge`; wire references in the builder.
- [ ] Step 3: Verify via MCP play: texts show "Ördek #N", "%0", coin "(+N)"; scrubbing raises percent; popup appears on completion; pressing the Dükkan button then dragging onto the duck does not scrub (Review Focus 1); long coin value 1234567 fits (Review Focus 3). Portrait screenshot `Temp/ui_hud.png` reviewed against prototype.
- [ ] Step 4: Commit "Restyle HUD to prototype look".

### Task 5: Dükkan modal as a list

**Files:**
- Modify: `Assets/Editor/HudBuilder.cs` (shop section), `Assets/Scripts/UI/MarketPanel.cs`, `UpgradeButton.cs`, `ItemButton.cs`
- Modify: `Assets/Scripts/Upgrades/UpgradeDefinition.cs`, `Assets/Scripts/Items/ItemDefinition.cs` (+ the 7 data assets)

**Interfaces:**
- Produces: `UpgradeDefinition` adds `string Description`, `Sprite Icon`; values: Temizlik Gücü / "Çamuru çok daha hızlı söker." / shower; Fırça Alanı / "Tek sürtmede daha geniş alanı temizler." / sponge; Ördek Değeri / "Her ördekten daha fazla altın kazanırsın." / money_bag.
- Produces: `ItemDefinition` adds `Sprite Icon`: sponge→sponge, pressure washer→splash, sonic brush→zap, boiler→fire.
- Produces: `UpgradeButton` fields: `TMP_Text titleText, levelText, descriptionText, costText; Image iconImage; Button buyButton` (the row is not the button; the amber "Yükselt" button is). Level pill "Sv.N" (current level, 1-based display = level+1 as today), cost "MAKS" when maxed.
- Produces: `ItemButton` same row shape; action button label/state: not owned "Satın Al" + cost; owned tool not equipped "Kuşan"; equipped "Kullanılıyor"; owned facility "Sahipsin".
- Produces: `MarketPanel` adds `TMP_Text balanceText` = `$"{coins:N0}"` with coin icon; tabs stay.
- Layout: modal bottom-anchored, 1040 wide, max 1500 tall, white with sky-200 8 px border, radius 48; header (cart icon, "Dükkan" 56 px, subtitle "Ekipmanını ve otomasyonu geliştir" 30 px slate-400, rose ✕ 90 px circle); balance row amber-50 / amber-200 border; tabs as two pill toggles (active amber 3D, inactive white 3D); ScrollRect list of 220 px rows (slate-50, slate-100 border, radius 32): icon tile 130 sky-100, texts, amber 3D action button 230×150.

- [ ] Step 1: Add fields + fill the 7 assets via MCP.
- [ ] Step 2: Update the three scripts; build the shop section; run builder.
- [ ] Step 3: Verify via MCP play: open/close; buy an upgrade (cost deducted, level pill +1); buy+equip items (labels cycle as above); "Basınçlı Yıkama Tabancası" fits (Review Focus 3); with shop open, touches don't scrub (Review Focus 2); badge dot on/off with affordability. Screenshots `Temp/ui_shop_upgrades.png`, `Temp/ui_shop_items.png`.
- [ ] Step 4: Commit "Restyle shop as prototype list".

### Task 6: Start screen, how-to modal, sound toggle, bubbles, home

**Files:**
- Create: `Assets/Scripts/UI/StartScreen.cs`, `HowToPanel.cs`, `SoundToggle.cs`, `BubbleLayer.cs`
- Modify: `Assets/Editor/HudBuilder.cs` (start + how-to sections), `Docs/Sesler.md` (button pop entry already #6 — reword to include start/how-to)

**Interfaces:**
- Produces: `StartScreen` (`[SerializeField] RectTransform root; Button playButton, homeButton; float slideDuration = 0.55f;`) — shown on launch; Play slides root up (ease-out cubic `1-(1-t)^3`) and deactivates; Home re-activates and slides down. While shown, its full-screen backdrop is a raycast target, so `CleaningBrush` treats every press as UI (Review Focus 2). `StartScreen` only toggles UI; the duck, its dirt and the turntable are untouched (Review Focus 4).
- Produces: `HowToPanel` (`Open()`, `Close()`; ✕ and "Harika, Başlayalım!" close). Rows: sponge "1. Ovalayarak Temizle" / "Parmağını kirli ördeğin üzerinde gezdir; çamur silinir, köpükler çıkar. Boş alanda sürükleyerek ördeği döndür."; cart "2. Fabrikayı Güçlendir" / "Altınlarla temizlik gücünü, fırça alanını ve ördek değerini artır; Dükkan'dan daha iyi aletler al."; crown "3. Nadir Ördekleri Keşfet" / "Korsan, Siber Neon ve Kral Altın ördekler yakında geliyor!".
- Produces: `SoundToggle` (`[SerializeField] Image icon; TMP_Text label; Sprite onSprite, offSprite;`) — `AudioListener.volume = on ? 1 : 0`, label "Ses Açık"/"Ses Kapalı", saved `sound_on`, applied in `Awake` (Review Focus 5).
- Produces: `BubbleLayer` (`[SerializeField] int count = 18; Image bubbleTemplate;`) — 18 bubbles, size 40–130 px, x random 0–96 %, rise duration 6–13 s, opacity in/out like prototype keyframes; uses unscaled time; non-raycast.
- Layout (start screen): sky-200→white→sky-300 vertical gradient at 80 % alpha over the scene; top bar: white 3D "🔊 Ses Açık" and "❓ Nasıl Oynanır?"; logo card white 85 % / 12 px white border, "DUCK WASH" sky-600 + "3D" amber-500 110 px, subtitle 32 px slate-500 uppercase with bubbles icons; amber 3D "▶ OYNA" 780×190, 72 px; caption "Dokunmatik ASMR Temizlik Simülasyonu" 30 px sky-900/70. Bubbles behind the cards, above the scene.

- [ ] Step 1: Implement the four scripts; add builder sections; run builder.
- [ ] Step 2: Verify via MCP play: launch shows start screen and a press in the middle does not scrub; OYNA hides it after ~0.55 s; scrub to 30 %, Home, OYNA → same duck, progress still ~30 % (Review Focus 4); sound off → `AudioListener.volume == 0`, restart play → still 0 (Review Focus 5); how-to opens and both buttons close it. Screenshots `Temp/ui_start.png`, `Temp/ui_howto.png`.
- [ ] Step 3: Commit "Add start screen, how-to, sound toggle and bubbles".

### Task 7: Final pass

- [ ] Step 1: Run `Duck Wash/Build UI` once more from a clean state and confirm it is idempotent (no duplicate objects, references intact).
- [ ] Step 2: Full play-through via MCP: start → OYNA → clean 2 ducks → buy upgrade + item → home → OYNA; console 0 errors/warnings from our scripts; restore PlayerPrefs.
- [ ] Step 3: Send the user the five portrait screenshots side by side with the prototype; note any intentional differences (3D scene instead of framed card; Köpürt!/Koleksiyon come in Parts 4/5).
- [ ] Step 4: Commit "UI restyle final pass" (if anything changed) and update memory/project notes.
