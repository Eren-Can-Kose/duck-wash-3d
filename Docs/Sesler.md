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

## İleride gerekecek olanlar (henüz kodda yeri yok)

| # | Ses | Ne zaman çalar |
|---|-----|----------------|
| 3 | Su sıçraması | Ördek küvete düşünce |
| 4 | Altın kazanma | "+altın" yazısı çıkınca |
| 5 | Satın alma (kasa sesi) | Markette yükseltme veya eşya alınınca |
| 6 | Düğme dokunuşu ("pop") | Tüm butonlar: OYNA, ana menü, ses, Nasıl Oynanır, Dükkan açma/kapama, sekmeler, kuşanma |
| 7 | Boss geliş | Boss ördek gelirken (Aşama 5) |
| 8 | Nadir ördek bulma | Altın/Neon ördek çıkınca (Aşama 5) |
| 9 | Arka plan müziği | Oyun boyunca, sakin, döngü |
| 12 | Kazan kaynama / buhar | Sıcak Su Kazanı alınınca (tek seferlik) ve hafif ortam sesi |
