# Duck Wash 3D — Gereken Sesler

Oyunda şu an hiç ses dosyası yok. Sesler projenin sonunda tek tek eklenecek.
Her yeni ses gerektiren özellik eklendiğinde bu liste güncellenir.

Önerilen format: `.wav` (veya `.ogg`), mono, 44.1 kHz. Kısa efektler için 1 saniyenin altı yeterli.

## Kodda yeri hazır olanlar

| # | Ses | Ne zaman çalar | Tür | Bağlanacağı yer |
|---|-----|----------------|-----|-----------------|
| 1 | Vik-vik (lastik ördek sıkma) | Ördek %85 temizlenip tamamlanınca | Tek seferlik, ~0.3–0.6 sn | `WashStation` → **Squeak Clip** |
| 2 | Fırçalama / köpüklü su | Parmak ördeğin üstünde sürterken, sürekli (aletin kendi sesi yoksa) | **Döngü (loop)**, 1–3 sn, başı ve sonu kesintisiz birleşmeli | `Feedback` objesindeki **Audio Source** → **Audio Clip** |
| 3 | İlerleme "ding"i | Ördek %25, %50, %75 temizlenince (perde her adımda biraz yükselir) | Tek seferlik, ~0.2–0.4 sn, ince zil | `Feedback` → `ProgressChimes` → **Chime Clip** |
| 4 | Bitiş "ding"i | Ördek tamamlanınca (vik-vik ile birlikte) | Tek seferlik, ~0.5–1 sn, parlak zil/arp | `Feedback` → `ProgressChimes` → **Complete Clip** |
| 5 | Sünger sesi (loop) | Sünger ile sürterken | Döngü | `Assets/Data/Items/1_Sponge` → **Scrub Loop** |
| 6 | Basınçlı su püskürtme (loop) | Basınçlı Yıkama Tabancası ile sürterken | Döngü | `Assets/Data/Items/2_PressureWasher` → **Scrub Loop** |
| 7 | Elektrikli vızıltı (loop) | Sonic Fırça ile sürterken | Döngü | `Assets/Data/Items/3_SonicBrush` → **Scrub Loop** |
| 8 | Boss geliş | Boss ördek küvete inince | Tek seferlik, ~1–2 sn, davul/gong | `WashStation` → **Boss Clip** |
| 9 | Diş fırçası sesi (loop) | Diş Fırçası ile sürterken | Döngü | `Assets/Data/Items/0_Toothbrush` → **Scrub Loop** |

## İleride gerekecek olanlar (henüz kodda yeri yok)

| # | Ses | Ne zaman çalar |
|---|-----|----------------|
| 10 | Su sıçraması | Ördek küvete düşünce |
| 11 | Altın kazanma | "+altın" yazısı çıkınca |
| 12 | Satın alma (kasa sesi) | Markette yükseltme veya eşya alınınca |
| 13 | Düğme dokunuşu ("pop") | Tüm butonlar: OYNA, ana menü, ses, Nasıl Oynanır, Dükkan açma/kapama, sekmeler, kuşanma |
| 14 | Nadir ördek bulma | Altın/Neon ördek çıkınca |
| 15 | Arka plan müziği | Oyun boyunca, sakin, döngü |
| 16 | Kazan kaynama / buhar | Sıcak Su Kazanı alınınca (tek seferlik) ve hafif ortam sesi |
| 17 | Köpürt! | Köpürt! butonuna basınca (köpük patlaması) |
| 18 | Sipariş tamam | Sipariş bitince (kısa fanfar) |
| 19 | Günlük ödül | Takvim ödülü alınınca |
| 20 | Robot vızıltısı (loop) | Mini Robot çalışırken, çok hafif |
| 21 | Kusursuz yıkama | "KUSURSUZ!" yazısı çıkınca |
| 22 | Toplayıcı çalışması | Toplayıcı bir parti ördeği alınca (kısa mekanik "kachunk") |
| 23 | Yıkama makinesi (loop) | Yıkama makinesi ördek yıkarken, hafif çamaşır makinesi uğultusu |
| 24 | Cam dokunuşu | Banyo camına dokunup ördek çağırınca (ince "tık") |
| 25 | Kilometre taşı | Hedef çubuğunda bir kilometre taşı geçilince (kısa fanfar) |
| 26 | Final | 1.000.000. ördekte bitiş paneli açılınca (uzun, kutlama müziği) |
