# Duck Wash 3D — Gönderilmesi Gereken Modeller ve Görseller

Şu an oyundaki bu modellerin hepsi Unity'nin basit şekillerinden (küp, küre, silindir) yapılmış **geçici** modellerdir.
Gerçek modeli gönderdiğinde yalnızca prefab'ı veya ilgili alandaki modeli değiştireceğim; kod değişmeyecek.

Genel kurallar:
- Format: `.glb` veya `.fbx`. Low-poly ve mobil dostu olmalı; aksesuarlar ~1–5 bin üçgeni geçmemeli.
- Modellerde **collider olmamalı**, çünkü fırçanın ışınını engeller.
- Aksesuarlar, ördek modelinin (`Assets/Models/RubberDuck`) ölçeğine göre ördeğin başına oturacak şekilde olmalı.

## Ördek aksesuarları

| # | Model | Ördek | Şu anki yer tutucu | Değiştirilecek yer |
|---|---|---|---|---|
| 1 | Korsan şapkası | Korsan Ördek | Siyah silindir + kuru kafa | `Assets/Models/Accessories/PirateHat.prefab` |
| 2 | Neon gözlük/vizör | Siber Neon Ördek | Camgöbeği küp | `Assets/Models/Accessories/NeonVisor.prefab` |
| 3 | Kral tacı | Kral Altın Ördek | Altın silindir + küreler | `Assets/Models/Accessories/KingCrown.prefab` |
| 4 | Uyku takkesi (yıldızlı) | Gece Ördeği (gizli) | Lacivert kapsül + sarı küre | `Assets/Models/Accessories/NightCap.prefab` |
| 5 | Ninja bandanası | Gölge Ördek (gizli) | Mor halka + iki küp | `Assets/Models/Accessories/ShadowBand.prefab` |
| 6 | Gökkuşağı yayı / hale | Gökkuşağı Ördek (gizli) | Renkli küre dizisi | `Assets/Models/Accessories/RainbowArc.prefab` |
| 7 | (İsteğe bağlı) Boss ördek için ayrı model veya çamur katmanları | Dev Çamur Ördek | Normal ördek ×1.6, koyu kir | `Assets/Data/DuckTypes/4_Boss.asset` |

## Aletler ve yardımcılar

| # | Model | Şu anki yer tutucu | Değiştirilecek yer |
|---|---|---|---|
| 8 | Diş fırçası | Mavi sap + beyaz kıl (küpler) | `Assets/Models/Items/Toothbrush.prefab` |
| 9 | Sünger | Basit şekil | `Assets/Models/Items/Sponge.prefab` |
| 10 | Basınçlı yıkama tabancası | Basit şekil | `Assets/Models/Items/PressureWasher.prefab` |
| 11 | Sonic fırça | Basit şekil | `Assets/Models/Items/SonicBrush.prefab` |
| 12 | Sıcak su kazanı | Basit şekil | `Assets/Models/Items/HotWaterBoiler.prefab` |
| 13 | Mini Robot (uçan, küçük, sevimli) | Beyaz küre + vizör + anten | Sahnedeki `MiniRobot/Model` |
| 14 | Ördek bandı (konveyör) | Koyu gri plaka + raylar | Sahnedeki `DuckBelt/Belt` |

## Mekânlar (küvetin etrafındaki dekor)

Her biri, küvetin çevresine konan dekor setidir. Küvet ve kamera aynı kalır; arka plan rengi mekâna göre değişir.

**Küvet (başlangıç mekânı) — tamam:** Gönderdiğin `bath_day.glb` banyosu kullanılıyor
(`Assets/Models/Environments/BathDay.prefab`). Kendi küveti olan bir dekor, prefab'ın kökündeki `EnvironmentLayout`
bileşeniyle varsayılan küveti gizleyebilir, kamerayı ve sıradaki ördeklerin yerini değiştirebilir.
Küvetteki kurbağa ile alt raftaki oyuncak ördek ve iki şişe gizlendi; raf, sıradaki ördeklerin yeri oldu.
Küvet ve su rengi kozmetikleri bu mekânda görünmez (banyonun kendi ahşap küveti ve suyu var).

| # | Mekân | Şu anki yer tutucu | Değiştirilecek yer |
|---|---|---|---|
| 15 | Çocuk Havuzu | Plaj topları, şişme simit, şemsiye | `Assets/Models/Environments/KiddiePool.prefab` |
| 16 | Kaplıca | Gri taşlar, fener | `Assets/Models/Environments/HotSpring.prefab` |
| 17 | Korsan Gemisi | Ahşap güverte, direk, yelken, bayrak | `Assets/Models/Environments/PirateShip.prefab` |
| 18 | Uzay İstasyonu | Gezegenler, yıldızlar | `Assets/Models/Environments/SpaceStation.prefab` |

## Banyo fabrikası (tamam — Blender'da yapıldı)

| Model | Dosya | Not |
|---|---|---|
| Banyo (fayans duvarlar, cam boru hattı) | `Assets/Models/Factory/Bathroom.glb` → `Bathroom.prefab` | Cam borudaki akış `PipeFlow` ile çalışır |
| Toplayıcı makine | `Assets/Models/Factory/Collector.glb` → `Collector.prefab` | Hareket `MachineAnimator` ile |
| Yıkama makinesi | `Assets/Models/Factory/Washer.glb` → `Washer.prefab` | Hareket `MachineAnimator` ile |

Yenisini gönderirsen aynı düğüm adlarını koruman yeterli; prefab'lar `Duck Wash/Setup Systems` ile yeniden kurulur.

## Nadir banyo oyuncakları (tamam — Blender'da yapıldı)

Nadir türler artık ördek + aksesuar değil, kendi oyuncak modelleri. Kir maskesi için gövde düğümünün (`<Oyuncak>Body`) UV'si
uv2'ye kopyalanır; bu yüzden yeni model gönderirsen gövde tek parça mesh olmalı ve düzgün UV açılımı olmalı.
`Duck Wash/Setup Systems` prefab'ları yeniden yazar (elle yapılan prefab düzenlemeleri silinir).

| Tür | Oyuncak | Dosya |
|---|---|---|
| 1_Pirate | Korsan Triceratops | `Assets/Models/Toys/Triceratops.glb` |
| 2_Neon | Siber Neon Ahtapot | `Assets/Models/Toys/Octopus.glb` |
| 3_Gold | Kral Altın Balina | `Assets/Models/Toys/Whale.glb` |
| 5_Night | Uykucu Gece Foku | `Assets/Models/Toys/Seal.glb` |
| 6_Shadow | Gölge Kaplumbağa | `Assets/Models/Toys/Turtle.glb` |
| 7_Rainbow | Gökkuşağı Denizatı | `Assets/Models/Toys/Seahorse.glb` |

Yukarıdaki aksesuar tablosundaki (1–6) parçalar bu türlerde artık görünmüyor.

## 2D görseller (ikonlar)

İkonlar artık `Duck Wash/Generate Line Icons` ile üretilen düz çizgi ikonlar (24 birimlik ızgara, 2 birim çizgi, beyaz,
128×128). Dosya adları eski emoji adlarını koruyor (ör. `point_up`, `sparkles`) ki sahnedeki bağlantılar kopmasın.
İstersen kendi ikonlarını aynı adla gönder (256×256 PNG, şeffaf arka plan, beyaz çizgi — renk oyunda verilir):

| # | İkon | Şu an |
|---|---|---|
| 19 | Her tür için koleksiyon ikonu | Tek ördek çizgi ikonu, renklendirilmiş |
| 20 | Diş fırçası ikonu | `sparkles` çizgi ikonu |
| 21 | Mekân ikonları (5 adet) | Duş, damla, ateş, bayrak, şimşek çizgi ikonları |
