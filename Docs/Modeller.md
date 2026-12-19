# Duck Wash 3D — Modeller ve Görseller

Genel kurallar:
- Format: `.glb` (glTFast ile içe alınır). Oyuncak başına 8–20 bin, makine başına 20–40 bin üçgen; görünen banyonun tamamı 250 bin üçgenin altında.
- Alet modellerinde **collider olmamalı**, çünkü fırçanın ışınını engeller.
- Her model bir prefab arkasındadır; yer tutucu prefab'ı gerçek modelle değiştirdiğinde kod değişmez.

## Yer tutucu olan modeller (gerçek model bekliyor)

| # | Model | Şu anki yer tutucu | Değiştirilecek yer |
|---|---|---|---|
| 1 | Diş fırçası | Mavi sap + beyaz kıl (küpler) | `Assets/Models/Items/Toothbrush.prefab` |
| 2 | Sünger | Basit şekil | `Assets/Models/Items/Sponge.prefab` |
| 3 | Basınçlı yıkama tabancası | Basit şekil | `Assets/Models/Items/PressureWasher.prefab` |
| 4 | Sonic fırça | Basit şekil | `Assets/Models/Items/SonicBrush.prefab` |
| 5 | Sıcak su kazanı | Basit şekil | `Assets/Models/Items/HotWaterBoiler.prefab` |
| 6 | (İsteğe bağlı) Boss ördek için ayrı model | Klasik ördek ×1.6, koyu çamur | `Assets/Data/DuckTypes/4_Boss.asset` |

## Tamamlanan 3D modeller (Blender'da yapıldı)

### Banyo fabrikası

| Model | Dosya | Not |
|---|---|---|
| Banyo (fayans duvarlar, cam boru hattı) | `Assets/Models/Factory/Bathroom.glb` → `Bathroom.prefab` | Cam borudaki akış `PipeFlow` ile çalışır |
| Toplayıcı makine | `Assets/Models/Factory/Collector.glb` → `Collector.prefab` | Hareket `MachineAnimator` ile |
| Yıkama makinesi | `Assets/Models/Factory/Washer.glb` → `Washer.prefab` | Hareket `MachineAnimator` ile |

Yenisini gönderirsen aynı düğüm adlarını koruman yeterli; prefab'lar `Duck Wash/Setup Systems` ile yeniden kurulur.

### Nadir ve gizli banyo oyuncakları

Kir maskesi için gövde düğümünün (`<Oyuncak>Body`) UV'si `uv2`'ye kopyalanır; gövde tek parça mesh ve düzgün UV açılımlı olmalıdır. Sıra ve borudaki minik kopyalar `DuckDisplay` tarafından otomatik olarak düşük poligonlu LOD mesh'e indirgenir.

| Tür | Oyuncak | Dosya |
|---|---|---|
| `1_Pirate` | Korsan Triceratops | `Assets/Models/Toys/Triceratops.glb` |
| `2_Neon` | Siber Neon Ahtapot | `Assets/Models/Toys/Octopus.glb` |
| `3_Gold` | Kral Altın Balina | `Assets/Models/Toys/Whale.glb` |
| `5_Night` | Uykucu Gece Foku | `Assets/Models/Toys/Seal.glb` |
| `6_Shadow` | Gölge Kaplumbağa | `Assets/Models/Toys/Turtle.glb` |
| `7_Rainbow` | Gökkuşağı Denizatı | `Assets/Models/Toys/Seahorse.glb` |

## 2D görseller (ikonlar)

İkonlar `Duck Wash/Generate Line Icons` ile üretilen düz çizgi ikonlardır (24 birimlik ızgara, 2 birim çizgi, beyaz, 128×128). Kendi ikonlarını aynı adla gönderebilirsin (256×256 PNG, şeffaf arka plan, beyaz çizgi — renk oyunda verilir):

| # | İkon | Şu an |
|---|---|---|
| 7 | Her tür için koleksiyon ikonu | Tek ördek çizgi ikonu, renklendirilmiş |
| 8 | Diş fırçası ikonu | `sparkles` çizgi ikonu |
