# Duck Wash 3D — Gereken Sesler

Oyunda şu an hiç ses dosyası yok. Sesler projenin sonunda tek tek eklenecek.
Her yeni ses gerektiren özellik eklendiğinde bu liste güncellenir.

Önerilen format: `.wav` (veya `.ogg`), mono, 44.1 kHz. Kısa efektler için 1 saniyenin altı yeterli.

## Kodda yeri hazır olanlar

| # | Ses | Ne zaman çalar | Tür | Bağlanacağı yer |
|---|-----|----------------|-----|-----------------|
| 1 | Vik-vik (lastik ördek sıkma) | Ördek %90 temizlenip tamamlanınca | Tek seferlik, ~0.3–0.6 sn | `WashStation` → **Squeak Clip** |
| 2 | Fırçalama / köpüklü su | Parmak ördeğin üstünde sürterken, sürekli | **Döngü (loop)**, 1–3 sn, başı ve sonu kesintisiz birleşmeli | `Feedback` objesindeki **Audio Source** → **Audio Clip** |

## İleride gerekecek olanlar (henüz kodda yeri yok)

| # | Ses | Ne zaman çalar |
|---|-----|----------------|
| 3 | Su sıçraması | Ördek küvete düşünce |
| 4 | Altın kazanma | "+altın" yazısı çıkınca |
| 5 | Yükseltme satın alma | Dükkanda bir kart alınınca |
| 6 | Düğme dokunuşu | Arayüz düğmelerine basınca |
| 7 | Boss geliş | Boss ördek gelirken (Aşama 5) |
| 8 | Nadir ördek bulma | Altın/Neon ördek çıkınca (Aşama 5) |
| 9 | Arka plan müziği | Oyun boyunca, sakin, döngü |
