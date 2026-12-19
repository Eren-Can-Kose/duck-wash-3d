# Duck Wash 3D — Oyun Sesleri

Tüm 25 ses efekti ve arka plan müziği `Assets/Audio/*.wav` klasöründe oluşturulup sahnedeki tüm yuvalara (`WashStation`, `CleaningFeedback`, `ProgressChimes`, `ItemDefinition`, `SoundBank`) otomatik bağlandı. İstersen herhangi bir `.wav` dosyasını aynı isimle kendi kaydınla değiştirebilirsin.

Önerilen format: `.wav` (veya `.ogg`), mono, 44.1 kHz. Kısa efektler için 1 saniyenin altı yeterli.

## Kodda yeri hazır olan tüm sesler

| # | Ses | Ne zaman çalar | Tür | Bağlanacağı yer |
|---|-----|----------------|-----|-----------------|
| 1 | Vik-vik (lastik ördek sıkma) | Ördek %85 temizlenip tamamlanınca | Tek seferlik, ~0.3–0.6 sn | `WashStation` → **Squeak Clip** |
| 2 | Fırçalama / köpüklü su | Parmak ördeğin üstünde sürterken (varsayılan) | **Döngü (loop)**, 1–3 sn | `Feedback` → `AudioSource` → **Audio Clip** |
| 3 | İlerleme "ding"i | Ördek %25, %50, %75 temizlenince (perde yükselir) | Tek seferlik, ~0.2–0.4 sn | `Feedback` → `ProgressChimes` → **Chime Clip** |
| 4 | Bitiş "ding"i | Ördek tamamlanınca (vik-vik ile birlikte) | Tek seferlik, ~0.5–1 sn | `Feedback` → `ProgressChimes` → **Complete Clip** |
| 5 | Diş fırçası sesi (loop) | Diş Fırçası ile sürterken | Döngü | `Assets/Data/Items/0_Toothbrush` → **Scrub Loop** |
| 6 | Sünger sesi (loop) | Sünger ile sürterken | Döngü | `Assets/Data/Items/1_Sponge` → **Scrub Loop** |
| 7 | Basınçlı su püskürtme (loop) | Basınçlı Yıkama Tabancası ile sürterken | Döngü | `Assets/Data/Items/2_PressureWasher` → **Scrub Loop** |
| 8 | Elektrikli vızıltı (loop) | Sonic Fırça ile sürterken | Döngü | `Assets/Data/Items/3_SonicBrush` → **Scrub Loop** |
| 9 | Boss geliş | Boss ördek küvete inince | Tek seferlik, ~1–2 sn | `WashStation` → **Boss Clip** |
| 10 | Su sıçraması | Ördek küvete düşünce | Tek seferlik | `Feedback` → `SoundBank` → **Splash Clip** |
| 11 | Altın kazanma | Ördek tamamlanıp "+altın" çıkınca | Tek seferlik | `Feedback` → `SoundBank` → **Coin Clip** |
| 12 | Satın alma (kasa sesi) | Yükseltme, eşya veya kozmetik alınınca | Tek seferlik | `Feedback` → `SoundBank` → **Buy Clip** |
| 13 | Düğme dokunuşu ("pop") | Tüm butonlar (`PressableButton`) | Tek seferlik | `Feedback` → `SoundBank` → **Button Pop Clip** |
| 14 | Nadir/gizli oyuncak bulma | Nadir veya gizli oyuncak küvete inince | Tek seferlik | `Feedback` → `SoundBank` → **Rare Found Clip** |
| 15 | Arka plan müziği | Oyun boyunca, sakin | **Döngü (loop)** | `Feedback` → `SoundBank` → **Bgm Clip** |
| 16 | Kazan kaynama / buhar | Sıcak Su Kazanı alınınca | Tek seferlik | `Feedback` → `SoundBank` → **Boiler Steam Clip** |
| 17 | Köpürt! | Köpürt! butonuna basınca | Tek seferlik | `Feedback` → `SoundBank` → **Foam Burst Clip** |
| 18 | Sipariş tamam | Sipariş bitince (kısa fanfar) | Tek seferlik | `Feedback` → `SoundBank` → **Order Complete Clip** |
| 19 | Günlük ödül | Takvim ödülü alınınca | Tek seferlik | `Feedback` → `SoundBank` → **Daily Reward Clip** |
| 20 | Kusursuz yıkama | "KUSURSUZ!" bonusu alınınca | Tek seferlik | `Feedback` → `SoundBank` → **Perfect Wash Clip** |
| 21 | Toplayıcı "kaçunk" | Toplayıcı yeni ördek bırakınca | Tek seferlik | `Feedback` → `SoundBank` → **Collector Kachunk Clip** |
| 22 | Yıkama makinesi uğultusu | Yıkayıcı çalışırken | **Döngü (loop)** | `Feedback` → `SoundBank` → **Washer Hum Loop** |
| 23 | Cam dokunuşu | Cama dokunup ördek çağırınca | Tek seferlik | `Feedback` → `SoundBank` → **Glass Tap Clip** |
| 24 | Kilometre taşı fanfarı | Hedef çubuğunda kilometre taşı geçilince | Tek seferlik | `Feedback` → `SoundBank` → **Milestone Fanfare Clip** |
| 25 | 1.000.000 final müziği | 1.000.000. ördekte bitiş ekranı açılınca | Tek seferlik | `Feedback` → `SoundBank` → **Ending Music Clip** |
