# Duck Wash 3D — Mağaza (Publish) Kontrol Listesi

Bu belgede oyunun teknik/içerik hazırlığı tamamlandıktan sonra yalnızca **senin geliştirici hesaplarınla** tamamlaman gereken son adımlar yer alır.

## Zaten Hazır Olanlar (Tamamlandı)
- 25 adet özel üretilmiş ses efekti + arka plan müziği (`Assets/Audio/*.wav`) ve tüm `SoundBank` / `WashStation` / `ProgressChimes` / alet döngüsü bağlantıları.
- Çentik / Dynamic Island / alt gezinme çubuğu için `SafeAreaFitter` koruması.
- Mobilde 60 FPS kilidi (`MobileRuntimeConfig`) ve ekran uykusunu engelleme.
- Sıfır kayıtlı oyuncular için 3 adımlı 3D oklu ilk 60 saniye yönlendirmesi (`OnboardingGuide`).
- İlk açılış GDPR / Reklam Tercihi rıza akışı (`ConsentService` -> `LevelPlay.SetConsent`) + Ayarlar paneli (`SettingsPanel`: Ses, Titreşim, Reklam Tercihi, Gizlilik Politikası, Satın Alımları Geri Yükle, İlerlemeyi Sıfırla).
- `1024×1024` 3D Uygulama İkonu (`Assets/UI/AppIcon.png`), dikey ekran (Portrait) kilidi, `v1.0.0`, IL2CPP + ARM64 + MinSDK 26.

## Senin Hesaplarınla Yapman Gereken Son 5 Adım

1. **LevelPlay (Reklam) Anahtarlarını Gir:**
   - Unity LevelPlay (ironSource) panelinde Android ve iOS uygulamalarını oluştur.
   - `Game.unity` içinde `AdService` bileşenindeki `Android` ve `iOS` alanlarına **App Key**, **Rewarded Ad Unit ID** ve **Interstitial Ad Unit ID** değerlerini yapıştır.

2. **Gizlilik Politikası URL'sini Güncelle:**
   - Kendi gizlilik politikanı yayınla (ör. web siten veya GitHub Pages).
   - `Game.unity` içinde `HUD` üzerindeki `ConsentService` bileşeninin **Privacy Policy Url** alanını gerçek linkinle değiştir (varsayılan: `https://duckwash3d.example.com/privacy`).

3. **Paket Adı & IAP Ürünlerini Eşle:**
   - `Project Settings → Player → Identification → Package Name / Bundle Identifier` (`com.duckwash.game`) alanını kendi benzersiz alan adınla doğrula.
   - Google Play Console ve App Store Connect'te aşağıdaki 4 ürünü birebir aynı ID'lerle oluştur (prefix `StoreService` üzerinde düzenlenebilir):
     - `com.duckwash.no_ads` (Non-Consumable)
     - `com.duckwash.starter_pack` (Non-Consumable)
     - `com.duckwash.coins_small` (Consumable)
     - `com.duckwash.coins_big` (Consumable)

4. **Android Keystore (İmzalama) & iOS Provisioning:**
   - `Project Settings → Player → Publishing Settings` altından yeni bir **Keystore** oluştur ve şifresini güvenli yerde yedekle.
   - Android build alırken **Build App Bundle (Google Play / `.aab`)** seçeneğini işaretle.

5. **Son Release Temizliği & Gerçek Cihaz Testi:**
   - Yayın build'i almadan önce `Packages/manifest.json` içindeki geliştirme paketlerini (`com.coplaydev.unity-mcp`, `com.unity.pipeline`) kaldır.
   - Gerçek bir Android/iOS telefonda `.aab`/`.ipa` yükleyip ilk 5 dakikayı, sesleri, test reklamlarını, satın alma akışını ve FPS'i son kez kontrol et.
