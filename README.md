# Duck Wash 3D — ASMR Bath Factory

<p align="center">
  <img src="Marketing/FeatureGraphic_1024x500.png" alt="Duck Wash 3D Banner" width="100%" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Engine-Unity%206%20URP-000000?logo=unity&logoColor=white" alt="Unity 6 URP" />
  <img src="https://img.shields.io/badge/Language-C%23-239120?logo=csharp&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Platform-Android%20%7C%20iOS-3DDC84?logo=android&logoColor=white" alt="Android / iOS" />
  <img src="https://img.shields.io/badge/Localization-EN%20%7C%20TR-FF6B9D" alt="EN / TR" />
</p>

**Duck Wash 3D** is a tactile 3D ASMR cleaning & idle factory mobile game built with **Unity 6 (URP)**. Scrub thick wet mud off floating rubber ducks in photorealistic refracting bathwater, upgrade cleaning tools, automate your spa factory with Collector & Washer machines, and shrink a colossal mountain of **1,000,000 dirty ducks** down to zero.

---

## Screenshots

| Bath Factory | Scrubbing & 6-Layer VFX | Sparkling Clean | Toy Collection |
| :---: | :---: | :---: | :---: |
| <img src="Marketing/Screenshots/EN/01_Bathroom_Factory.png" width="200" /> | <img src="Marketing/Screenshots/EN/02_Scrubbing_VFX.png" width="200" /> | <img src="Marketing/Screenshots/EN/03_Sparkling_Clean.png" width="200" /> | <img src="Marketing/Screenshots/EN/04_Collection.png" width="200" /> |

---

## Technical Highlights

### Custom Shaders & Rendering (URP)
- **Real-Time UV Mud Cleaning (`CleanableSurface.cs`, `CleaningBrush.cs`)**: GPU/texture-backed dirt mask painted in real time from screen-space raycasts with configurable brush radius, cleaning power, and live completion percentage tracking.
- **Photorealistic Bathwater Shader (`Assets/Shaders/Water.shader`)**: Custom URP transparent shader featuring depth-based Beer–Lambert absorption, screen-space refraction with a neighborhood depth guard (eliminating foreground silhouettes bleeding into water), dual-layer animated caustics, Fresnel reflections, and shoreline foam.
- **GPU-Instanced 1,000,000 Duck Mountain (`DuckMountain.cs`, `Assets/Shaders/MuddyDuckInstanced.shader`)**: Renders 580+ instanced muddy rubber ducks in a single batched draw path that dynamically scales down as the player progresses toward 1,000,000 cleaned ducks.
- **Procedural PBR & VFX Pipeline (`RealisticPbrGenerator.cs`, `SceneSetup.Vfx.cs`)**: Editor-generated tileable PBR Albedo/Normal maps (marble, travertine, subway tiles, brass) and a 6-layer cleaning & celebration VFX system (foam puffs, iridescent soap bubbles, water droplets, mud splatters, star gleams, and shock rings).

### Gameplay, Audio & Progression
- **Idle Factory Automation**: Unlockable Collector & Washer machines with animated conveyors, glass hopper storage, upgrades, offline earnings calculation, daily login rewards, quests, and customer orders.
- **Tool & Upgrade System**: ScriptableObject-driven tools (`Toothbrush`, `Bath Sponge`, `Pressure Washer`, `Sonic Brush`, `Hot Water Boiler`, `Auto Turntable`) and collectible rare/boss/secret bath toys.
- **25 Synthesized Audio Assets**: Looping spa BGM and procedural scrubbing, bubble pop, splash, machine, and progress chime SFX wired through `SoundBank.cs`.

### Production Mobile Architecture
- **Monetization**: Unity LevelPlay (ironSource) rewarded & rate-limited interstitial ads (`AdService.cs`) + Unity IAP with 4 SKUs (`StoreService.cs`).
- **Privacy & Compliance**: First-launch GDPR / CCPA / ATT consent modal (`ConsentService.cs`) forwarding consent flags before SDK initialization, plus full in-game Settings panel (`SettingsPanel.cs`).
- **Mobile Polish**: Live English / Turkish localization (`Loc.cs`, `CanvasLocalizer.cs`), notch/cutout `SafeAreaFitter`, 60 FPS lock (`MobileRuntimeConfig.cs`), and automated portrait/marketing media generators (`AppIconGenerator.cs`, `StoreMediaGenerator.cs`).

---

## Project Structure

```text
Assets/
├── Audio/              # 25 SFX & looping BGM clips
├── Data/               # ScriptableObjects (DuckTypes, Items, Upgrades)
├── Editor/             # Procedural scene, PBR, VFX, HUD, icon & store media builders
├── Materials/          # Water, PBR, VFX, and instanced duck materials
├── Models/             # Toys, tools, accessories, and spa environment meshes
├── Scenes/             # Game.unity (main playable scene)
├── Scripts/
│   ├── Ads/            # LevelPlay AdService, Unity IAP StoreService, ConsentService
│   ├── Cleaning/       # CleanableSurface, CleaningBrush, DuckBobbing
│   ├── Collection/     # Toy discovery & showcase management
│   ├── Factory/        # DuckMountain, CollectorMachine, AutoFeed, AreaView
│   ├── Feedback/       # 6-layer CleaningFeedback VFX, Haptics, SoundBank
│   ├── Gameplay/       # WashStation core loop, MobileRuntimeConfig
│   ├── Progression/    # Quests, orders, daily rewards, offline earnings
│   ├── Save/           # Persistent save system
│   └── UI/             # Loc, CanvasLocalizer, SafeAreaFitter, HUD & modals
└── Shaders/            # Water.shader, MuddyDuckInstanced.shader
Docs/                   # Privacy policy HTML, store metadata, GDD
Marketing/              # 1024x500 feature graphic, EN/TR screenshots, trailer MP4
```

---

## Getting Started

1. Open the project in **Unity `6000.6.9f1`** (Unity 6 with Android Build Support / IL2CPP).
2. Open `Assets/Scenes/Game.unity`.
3. Press **Play** to test in the Editor (switch Game View to `1080×1920` Portrait for the intended mobile layout).
4. To build for Android release, supply your own Android Keystore under `Project Settings → Player → Publishing Settings` (release signing keys are excluded from version control).

---

## License & Contact

Built by **Eren Can Köse** — [GitHub](https://github.com/Eren-Can-Kose) · [Privacy Policy](https://jazzy-khapse-736464.netlify.app/)
