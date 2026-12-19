# Duck Wash 3D — Store Submission Metadata (Google Play & App Store)

## 1. App Identity & Signing (Configured in ProjectSettings)
- **App Name:** Duck Wash 3D
- **Company:** DuckWash Studio
- **Bundle ID / Package Name:** `com.duckwashstudio.duckwash3d`
- **Version:** `1.0.0` (Android Version Code: `1`, iOS Build: `1`)
- **Orientation:** Portrait (locked)
- **Android Build:** IL2CPP + ARM64 + Min SDK 26 + Google Play App Bundle (`.aab`)
- **Android Keystore:** `Keystore/DuckWashRelease.keystore`
  - **Alias:** `duckwash`
  - **Store/Key Password:** `<stored securely offline — never committed to git>`

## 2. In-App Purchases (Create these 4 SKUs verbatim in Play Console & App Store Connect)
| Product ID | Type | Recommended Price | Reward |
|---|---|---|---|
| `com.duckwashstudio.duckwash3d.no_ads` | Non-Consumable | $2.99 / ₺79,99 | Removes all interstitial ads |
| `com.duckwashstudio.duckwash3d.starter_pack` | Non-Consumable | $3.99 / ₺99,99 | 2,000 Coins + Sonic Brush |
| `com.duckwashstudio.duckwash3d.coins_small` | Consumable | $1.99 / ₺49,99 | Scaled Coin Pouch (min 5,000 coins) |
| `com.duckwashstudio.duckwash3d.coins_big` | Consumable | $5.99 / ₺149,99 | Scaled Coin Chest (min 25,000 coins) |

## 3. English Store Listing (Global)
- **Title:** Duck Wash 3D: ASMR Bath Factory
- **Short Description (<= 80 chars):** Scrub muddy rubber ducks, unlock wash machines & clear 1,000,000 dirty ducks!
- **Full Description:**
  Relax, lather up, and transform a colossal mountain of 1,000,000 muddy rubber ducks back into sparkling bath toys!

  **SATISFYING ASMR CLEANING**
  Swipe to scrub thick wet mud off ducks floating in crystal-clear refracting bathwater. Watch foam suds, iridescent soap bubbles, mud splatters, and diamond sparkles burst to life with every swipe!

  **UPGRADE TOOLS & BUILD YOUR BATH FACTORY**
  Start with a nimble Toothbrush and unlock Bath Sponges, Pressure Washers, Sonic Brushes, Hot Water Boilers, and Auto Turntables. Unlock the Collector and Washer machines to automate your luxury spa factory and earn coins even while you're offline!

  **DISCOVER RARE, BOSS & SECRET TOYS**
  Uncover Classic Ducks, Pirate Triceratops, Cyber Neon Octopuses, King Golden Whales, and hidden secret bath toys to fill your showcase and earn passive income.

  **FEATURES**
  - Photorealistic refracting bathwater & modern sunlit spa atmosphere
  - 6-layer foam, bubble, water spray & sparkle VFX + soothing bath audio
  - 1,000,000 Dirty Duck Mountain that visibly shrinks as you clean
  - Daily login rewards, quests, orders & full Turkish / English support

## 4. Türkçe Mağaza Metni
- **Başlık:** Duck Wash 3D: Ördek Yıkama Fabrikası
- **Kısa Açıklama (<= 80 karakter):** Çamurlu ördekleri köpürterek temizle, makineleri aç, 1 milyon ördeği yıka!
- **Uzun Açıklama:**
  Rahatlatıcı köpük sesleri ve gerçekçi banyo suyu eşliğinde 1.000.000 kirli ördekten oluşan dev yığını tertemiz hale getir!

  - Gerçekçi ışık kırılmalı banyo suyu, elmas parıltılı temizlik efektleri ve huzurlu sesler
  - Diş Fırçası'ndan Basınçlı Yıkama Tabancası ve Sonic Fırça'ya kadar güçlü temizlik aletleri
  - Toplayıcı ve Yıkayıcı makineleri açarak çevrimdışıyken bile altın kazan
  - Nadir, Boss ve gizli banyo oyuncaklarını toplayıp koleksiyon vitrinini doldur
  - Günlük ödüller, görevler ve Türkçe / İngilizce dil desteği

## 5. Remaining Console-Only Inputs (2 items requiring your own accounts)
1. **LevelPlay Ad Keys:** Paste your real Android & iOS `appKey`, `rewardedAdUnitId`, and `interstitialAdUnitId` into `AdService` in `Game.unity`.
2. **Host Privacy Policy:** Upload `Docs/privacy-policy.html` to GitHub Pages / your site and paste its live HTTPS URL into `HUD → ConsentService → Privacy Policy Url`.
