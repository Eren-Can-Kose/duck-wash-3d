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

## 2D görseller (ikonlar)

Şimdilik Noto emoji ikonları kullanılıyor. Tercihen 256×256 PNG, şeffaf arka plan:

| # | İkon | Şu an |
|---|---|---|
| 19 | Her ördek türü için koleksiyon ikonu (8 adet) | Tek bir ördek emojisi, renklendirilmiş |
| 20 | Diş fırçası ikonu | ✨ (parıltı) |
| 21 | Mekân ikonları (5 adet) | Duş, su damlası, ateş, korsan bayrağı, şimşek |
