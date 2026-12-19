using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>
    /// Full TR / EN localization manager for Duck Wash 3D.
    /// Defaults to system language on first launch (Turkish on TR devices, English globally),
    /// persists selection in PlayerPrefs ("lang"), and translates both exact UI labels and dynamic formatted strings.
    /// </summary>
    public static class Loc
    {
        const string PrefKey = "lang";

        static string current;
        public static event Action Changed;

        public static string Current
        {
            get
            {
                if (string.IsNullOrEmpty(current))
                {
                    if (PlayerPrefs.HasKey(PrefKey))
                        current = PlayerPrefs.GetString(PrefKey, "tr");
                    else
                        current = Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";
                }
                return current;
            }
        }

        public static bool IsEnglish => Current == "en";

        public static void SetLanguage(string code)
        {
            string normalized = code == "en" ? "en" : "tr";
            if (Current == normalized && PlayerPrefs.HasKey(PrefKey)) return;
            current = normalized;
            PlayerPrefs.SetString(PrefKey, current);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void Toggle() => SetLanguage(IsEnglish ? "tr" : "en");

        /// <summary>Exact TR -> EN phrase table covering HUD, modals, ducks, items, upgrades, cosmetics, IAP & legal copy.</summary>
        static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Top bar, Nav & Overview
            ["ALTIN"] = "COINS",
            ["HEDEF"] = "GOAL",
            ["BANYO FABRİKASI"] = "BATH FACTORY",
            ["BANYO FABRİKASI • DOKUN VE TEMİZLE"] = "BATH FACTORY • TAP & CLEAN",
            ["BANYO"] = "BATH",
            ["Banyo"] = "Bath",
            ["DÜKKAN"] = "SHOP",
            ["Dükkan"] = "Shop",
            ["KOLEKSİYON"] = "COLLECTION",
            ["Koleksiyon"] = "Collection",
            ["GÖREVLER"] = "QUESTS",
            ["Görevler"] = "Quests",
            ["EL YIKAMA"] = "HAND WASH",
            ["TOPLAYICI"] = "COLLECTOR",
            ["Toplayıcı"] = "Collector",
            ["YIKAYICI"] = "WASHER",
            ["Yıkayıcı"] = "Washer",
            ["TEMİZLİK · HEDEF %85"] = "CLEANING · TARGET 85%",
            ["Ördeği ovala · Boş alandan döndür"] = "Scrub the duck · Drag outside to rotate",
            ["Cama dokun!"] = "Tap the glass!",
            ["Cam boş"] = "Glass empty",
            ["CAM BOŞ"] = "GLASS EMPTY",
            ["Toplayıcı yeni ördek getiriyor"] = "Collector is bringing more ducks",
            ["Kilitli"] = "Locked",
            ["DOLU"] = "FULL",
            ["Kilitli • Açınca ördekleri kendisi getirir"] = "Locked • Automatically brings ducks once unlocked",

            // Boosts & Hand wash controls
            ["Köpürt!"] = "Foam!",
            ["REKLAM"] = "AD",
            ["Altın Saat"] = "Golden Hour",
            ["2x Altın"] = "2x Coins",
            ["Tabla Açık"] = "Spin On",
            ["Tabla Kapalı"] = "Spin Off",
            ["KUSURSUZ!"] = "PERFECT!",
            ["SİPARİŞ TAMAM!"] = "ORDER DONE!",
            ["ÖNCE"] = "BEFORE",
            ["SONRA"] = "AFTER",
            ["TEMİZLENDİ!"] = "CLEANED!",
            ["YENİ OYUNCAK!"] = "NEW TOY!",
            ["BOSS ÖRDEK!"] = "BOSS DUCK!",
            ["GİZLİ OYUNCAK!"] = "SECRET TOY!",

            // Market tabs & buttons
            ["Yükseltmeler"] = "Upgrades",
            ["YÜKSELTMELER"] = "UPGRADES",
            ["Güçlendirme"] = "UPGRADES",
            ["GÜÇLENDİRME"] = "UPGRADES",
            ["Ekipmanını ve otomasyonu geliştir"] = "Upgrade your tools & automation",
            ["Mevcut Altın Bakiyesi"] = "CURRENT COIN BALANCE",
            ["MEVCUT ALTIN BAKİYESİ"] = "CURRENT COIN BALANCE",
            ["Eşyalar"] = "ITEMS",
            ["EŞYALAR"] = "ITEMS",
            ["Görünüm"] = "LOOKS",
            ["GÖRÜNÜM"] = "LOOKS",
            ["Paketler"] = "PACKS",
            ["PAKETLER"] = "PACKS",
            ["Yükselt"] = "Upgrade",
            ["YÜKSELT"] = "UPGRADE",
            ["Satın Al"] = "Buy",
            ["SATIN AL"] = "BUY",
            ["Kuşan"] = "Equip",
            ["KUŞAN"] = "EQUIP",
            ["Kullanılıyor"] = "Equipped",
            ["KULLANILIYOR"] = "EQUIPPED",
            ["Sahipsin"] = "Owned",
            ["SAHİPSİN"] = "OWNED",
            ["MAKS"] = "MAX",
            ["Maks"] = "Max",
            ["Aç"] = "Unlock",
            ["AÇ"] = "UNLOCK",
            ["Önce toplayıcıyı aç."] = "Unlock Collector first.",
            ["Önce yıkayıcıyı aç."] = "Unlock Washer first.",

            // How to play modal
            ["Nasıl Oynanır?"] = "How to Play?",
            ["Üç adımda banyo fabrikası"] = "Your bath factory in 3 steps",
            ["1. Küvete Dokun ve Temizle"] = "1. Tap the Tub & Clean",
            ["Banyodaki küvete dokun, cam hazneden gelen kirli ördekleri ovarak %85 temizle ve altın kazan!"] = "Tap the bathtub, scrub dirty ducks from the glass chamber to 85% clean, and earn coins!",
            ["2. Makineleri Aç ve Hızlan"] = "2. Unlock & Upgrade Machines",
            ["Toplayıcı ve Yıkayıcı makinelerini açıp yükselt; 1.000.000 kirli ördek yığınını adım adım erit!"] = "Unlock and upgrade the Collector & Washer to shrink the 1,000,000 Dirty Duck Mountain!",
            ["3. Oyuncakları Keşfet"] = "3. Discover Rare Toys",
            ["Nadir, boss ve gizli banyo oyuncaklarını bul; koleksiyonunda ustalaş ve vitrinden sürekli pasif gelir kazan!"] = "Find rare, boss and secret bath toys, master your collection, and earn passive showcase income!",
            ["Harika, Başlayalım!"] = "Awesome, Let's Play!",

            // Collection & Daily / Quests & Welcome Back & Ending
            ["Oyuncak Koleksiyonu"] = "Toy Collection",
            ["Keşfet, ustalaş, pasif gelir kazan"] = "Discover, master, earn passive income",
            ["Oyuncakları keşfet, ustalaş, vitrinden kazan"] = "Discover toys, master & earn from showcase",
            ["Vitrin Geliri"] = "Showcase Income",
            ["Henüz bulunmadı."] = "Not discovered yet.",
            ["Yaygın"] = "Common",
            ["Nadir"] = "Rare",
            ["Epik"] = "Epic",
            ["Efsanevi"] = "Legendary",
            ["Her gün gel, ödülleri topla"] = "Come back daily for rewards",
            ["Günlük Giriş Ödülü"] = "Daily Login Reward",
            ["GÜNLÜK GİRİŞ ÖDÜLÜ"] = "DAILY LOGIN REWARD",
            ["Yarın yeni ödül seni bekliyor"] = "Come back tomorrow for a new reward",
            ["Ödülü Al"] = "Claim Reward",
            ["ÖDÜLÜ AL"] = "CLAIM REWARD",
            ["2x Al (Reklam)"] = "2x Claim (Ad)",
            ["2X AL (REKLAM)"] = "2X CLAIM (AD)",
            ["Al"] = "Claim",
            ["AL"] = "CLAIM",
            ["Alındı"] = "Claimed",
            ["ALINDI"] = "CLAIMED",
            ["Tekrar Hoş Geldin!"] = "Welcome Back!",
            ["Sen yokken fabrikan çalıştı"] = "Your factory kept working",
            ["Topla"] = "Collect",
            ["TOPLA"] = "COLLECT",
            ["2x Topla (Reklam)"] = "2x Collect (Ad)",
            ["2X TOPLA (REKLAM)"] = "2X COLLECT (AD)",
            ["1.000.000 Ördek!"] = "1,000,000 Ducks!",
            ["Banyo fabrikası hedefine ulaştı"] = "Your bath factory reached its goal!",
            ["Devam Et"] = "Continue",
            ["DEVAM ET"] = "CONTINUE",

            // Settings & Privacy / GDPR Consent
            ["Ayarlar"] = "Settings",
            ["AYARLAR"] = "SETTINGS",
            ["Ses, gizlilik ve kayıt seçenekleri"] = "Audio, language, privacy & save",
            ["SESLER: AÇIK"] = "SOUND: ON",
            ["SESLER: KAPALI"] = "SOUND: OFF",
            ["TİTREŞİM: AÇIK"] = "HAPTICS: ON",
            ["TİTREŞİM: KAPALI"] = "HAPTICS: OFF",
            ["DİL: TÜRKÇE"] = "LANGUAGE: ENGLISH",
            ["REKLAM TERCİHİ: KİŞİSEL"] = "AD PREFERENCE: PERSONALIZED",
            ["REKLAM TERCİHİ: TEMEL"] = "AD PREFERENCE: BASIC",
            ["REKLAM TERCİHİ: BEKLİYOR"] = "AD PREFERENCE: PENDING",
            ["GİZLİLİK POLİTİKASI"] = "PRIVACY POLICY",
            ["SATIN ALIMLARI GERİ YÜKLE"] = "RESTORE PURCHASES",
            ["İLERLEMEYİ SIFIRLA"] = "RESET PROGRESS",
            ["EMİN MİSİN? TEKRAR DOKUN"] = "ARE YOU SURE? TAP AGAIN",
            ["Tüm oyun ilerlemen sıfırlanacak (satın alımlar korunur)."] = "All gameplay progress will reset (purchases are kept).",
            ["Gizlilik ve Reklamlar"] = "Privacy & Ads",
            ["GİZLİLİK VE REKLAMLAR"] = "PRIVACY & ADS",
            ["Tercihini istediğin zaman Ayarlar'dan değiştirebilirsin"] = "You can change your preference anytime in Settings",
            ["Duck Wash 3D ücretsizdir ve reklamlarla desteklenir. Sana daha uygun reklamlar göstermek için kişisel reklam izni verebilir veya yalnızca temel reklamları seçebilirsin."] =
                "Duck Wash 3D is free and supported by ads. Allow personalized ads for more relevant offers, or choose basic non-personalized ads only.",
            ["Kabul Et ve Devam Et"] = "Accept & Continue",
            ["KABUL ET VE DEVAM ET"] = "ACCEPT & CONTINUE",
            ["Yalnızca Temel Reklamlar"] = "Basic Ads Only",
            ["YALNIZCA TEMEL REKLAMLAR"] = "BASIC ADS ONLY",

            // Store / IAP / Ads
            ["Reklamsız"] = "No Ads",
            ["Ara reklamlar tamamen kapanır. Ödüllü reklamlar isteğe bağlı kalır."] = "Removes all interstitial ads forever. Rewarded ads stay optional.",
            ["Başlangıç Paketi"] = "Starter Pack",
            ["2.000 altın + Sonic Fırça hemen açılır."] = "Instantly unlocks 2,000 coins + Sonic Brush.",
            ["Altın Kesesi"] = "Coin Pouch",
            ["Altın Sandığı"] = "Coin Chest",
            ["Satın Alımları Geri Yükle"] = "Restore Purchases",
            ["Geri Yükle"] = "Restore",
            ["GERİ YÜKLE"] = "RESTORE",
            ["Reklamsız ve Başlangıç Paketi'ni başka bir cihazda aldıysan geri yükle."] = "Restore No Ads and Starter Pack if purchased on another device.",
            ["Satın alındı!"] = "Purchased!",
            ["Satın alındı! (test)"] = "Purchased! (test)",
            ["Satın alma iptal edildi"] = "Purchase cancelled",
            ["Satın alma başarısız oldu"] = "Purchase failed",
            ["Satın alma onay bekliyor"] = "Purchase pending approval",
            ["Mağazaya bağlanılamadı"] = "Could not connect to store",
            ["Satın alımlar geri yüklendi"] = "Purchases restored",
            ["Geri yükleme başarısız oldu"] = "Restore failed",
            ["Reklam şu an hazır değil.\nBiraz sonra tekrar dene."] = "Ad is not ready right now.\nPlease try again shortly.",

            // Ducks
            ["Klasik Sarı Ördek"] = "Classic Yellow Duck",
            ["Korsan Triceratops"] = "Pirate Triceratops",
            ["Siber Neon Ahtapot"] = "Cyber Neon Octopus",
            ["Kral Altın Balina"] = "King Golden Whale",
            ["Dev Çamur Ördek"] = "Giant Mud Duck",
            ["Uykucu Gece Foku"] = "Sleepy Night Seal",
            ["Gölge Kaplumbağa"] = "Shadow Turtle",
            ["Gökkuşağı Denizatlı"] = "Rainbow Seahorse",
            ["Gökkuşağı Denizatı"] = "Rainbow Seahorse",

            // Tools & Items
            ["Diş Fırçası"] = "Toothbrush",
            ["Başlangıç için çevik fırça! Güç ×0,85 · Alan ×0,8"] = "Nimble starter brush! Power ×0.85 · Area ×0.8",
            ["Sünger"] = "Bath Sponge",
            ["Standart temel sünger. Güç ×1 · Alan ×1"] = "Plump everyday bath sponge. Power ×1 · Area ×1",
            ["Basınçlı Yıkama Tabancası"] = "Pressure Washer",
            ["Kirleri daha geniş açıyla söker. Alan x1,5 · Güç x1,25"] = "Blasts grime with a wide jet. Area ×1.5 · Power ×1.25",
            ["Sonic Fırça"] = "Sonic Brush",
            ["İnatçı çamurları saniyeler içinde kaldırır. Güç x2,5 · Alan x1,2"] = "Dissolves stubborn mud in seconds. Power ×2.5 · Area ×1.2",
            ["Sıcak Su Kazanı"] = "Hot Water Boiler",
            ["Suyu ısıtır, kirler %30 daha hızlı çözülür."] = "Heats the bathwater so grime dissolves 30% faster.",
            ["Kapı Mandalı"] = "Door Latch",
            ["Yıkamadan 2 sn sonra sıradaki ördek kendiliğinden gelir."] = "Next duck enters automatically 2s after each wash.",
            ["Yaylı Kapak"] = "Spring Lid",
            ["Sıradaki ördek 1 sn sonra gelir."] = "Next duck enters automatically after 1s.",
            ["Sürekli Akış"] = "Continuous Flow",
            ["Sıradaki ördek hemen gelir."] = "Next duck enters immediately!",
            ["Döner Tabla"] = "Auto Turntable",
            ["Ördek kendi kendine döner; basılı tutarken kirli yerleri süngerin altına getirir ve 2 kat hızlı temizler."] = "Auto-rotates dirty spots under your brush while held and cleans 2× faster.",

            // Upgrades & Machines
            ["Temizlik Gücü"] = "Cleaning Power",
            ["Fırça Alanı"] = "Brush Radius",
            ["Ördek Değeri"] = "Duck Value",
            ["Toplu Getirme"] = "Batch Delivery",
            ["Nadir Oyuncak Şansı"] = "Rare Toy Chance",
            ["Toplama Hızı"] = "Collector Speed",
            ["Cam Kapasitesi"] = "Glass Capacity",
            ["Sıra Kapasitesi"] = "Queue Capacity",
            ["Paralel Yuva"] = "Parallel Slots",
            ["Yıkama Hızı"] = "Wash Speed",
            ["Yıkama Değeri"] = "Wash Value",

            // Cosmetics
            ["Klasik Köpük"] = "Classic Foam",
            ["Altın Köpük"] = "Golden Foam",
            ["Nane Köpük"] = "Mint Foam",
            ["Pembe Köpük"] = "Pink Foam",
            ["Orijinal Alet"] = "Classic Tool",
            ["Altın Kaplama"] = "Gold Plated",
            ["Neon Yeşil"] = "Neon Green",
            ["Gece Moru"] = "Midnight Purple",
            ["Bebek Mavisi"] = "Baby Blue",
            ["Pembe Şeker"] = "Cotton Candy",
            ["Klasik Beyaz"] = "Classic White",
            ["Altın Küvet"] = "Golden Tub",
            ["Klasik Su"] = "Crystal Water",
            ["Lav"] = "Lava Bath",
            ["Lavanta"] = "Lavender Spa",
            ["Tropik Turkuaz"] = "Tropical Aqua",
            ["Küvet rengi"] = "Tub color",
            ["Su rengi"] = "Water tint",
            ["Köpük rengi"] = "Foam color",
            ["Alet rengi"] = "Tool finish",
        };

        /// <summary>Translates a Turkish UI string into clean English (exact match first, then smart dynamic patterns).</summary>
        public static string ToEnglish(string tr)
        {
            if (string.IsNullOrEmpty(tr)) return tr;
            if (Exact.TryGetValue(tr, out string hit)) return hit;

            string s = tr;

            // Prefix / composite exact phrases inside dynamic text
            s = s.Replace("Çamuru çok daha hızlı söker.", "Strips mud much faster.");
            s = s.Replace("Tek sürtmede daha geniş alanı temizler.", "Cleans a wider area per stroke.");
            s = s.Replace("Her ördekten daha fazla altın kazanırsın.", "Earn more coins per duck.");
            s = s.Replace("Bir seferde gelen ördek.", "Ducks brought per batch.");
            s = s.Replace("Toplayıcının nadir oyuncak getirme şansı.", "Chance for Collector to bring rare toys.");
            s = s.Replace("Ördek getirme aralığı.", "Time between duck deliveries.");
            s = s.Replace("Camın arkasında bekleyen ördek.", "Ducks waiting behind glass.");
            s = s.Replace("Yıkayıcı önünde bekleyen ördek.", "Ducks waiting for Washer.");
            s = s.Replace("Aynı anda yıkanan ördek.", "Ducks washed in parallel.");
            s = s.Replace("Bir ördeğin yıkanma süresi.", "Time to wash one duck.");
            s = s.Replace("Makinede yıkanan ördeğin altını.", "Coins per machine-washed duck.");
            s = s.Replace("Şu an:", "Now:");

            // Dynamic HUD & factory patterns
            s = Regex.Replace(s, @"^(\d+)\. Gün$", "Day $1");
            s = Regex.Replace(s, @"^(\d+)\. gün ödülün hazır!$", "Day $1 reward is ready!");
            s = Regex.Replace(s, @"^Sv\.(\d+)$", "Lv.$1");
            s = Regex.Replace(s, @"^KİLİTLİ · (.+)$", "LOCKED · $1");
            s = Regex.Replace(s, @"^CAM (\d+)/(\d+)$", "GLASS $1/$2");
            s = Regex.Replace(s, @"^Cam (\d+)/(\d+)$", "Glass $1/$2");
            s = Regex.Replace(s, @"^Ördek #([\d\.,]+) • Cam (\d+)/(\d+)$", "Duck #$1 • Glass $2/$3");
            s = Regex.Replace(s, @"^KUSURSUZ ([\d\.,]+)sn(.*)$", m => $"PERFECT {m.Groups[1].Value.Replace(',', '.')}s{m.Groups[2].Value.Replace("SERİ", "STREAK")}");
            s = Regex.Replace(s, @"^Keşfedilen: (\d+)/(\d+)$", "Discovered: $1/$2");
            s = Regex.Replace(s, @"^Usta (\d+)/(\d+)$", "Master $1/$2");
            s = Regex.Replace(s, @"^Sipariş: (.+)$", "Order: $1");
            s = Regex.Replace(s, @"(\d+) ördek yıka", "Wash $1 ducks");
            s = Regex.Replace(s, @"(\d+) nadir ördek yıka", "Wash $1 rare ducks");
            s = Regex.Replace(s, @"(\d+) kusursuz yıkama yap", "Get $1 perfect washes");
            s = Regex.Replace(s, @"(\d+) kez Köpürt! kullan", "Use Foam! $1 times");
            s = Regex.Replace(s, @"(\d+) boss ördek temizle", "Clean $1 boss ducks");
            s = s.Replace("Boss ördeği temizle", "Clean a boss duck");
            s = s.Replace("Bir boss ördeği temizle", "Clean a boss duck");
            s = s.Replace("Haftalık:", "Weekly:");
            s = s.Replace("Ödül", "Reward");
            s = s.Replace(" ödül", " reward");
            s = s.Replace("ördek/dk", "ducks/min");
            s = s.Replace("/dk", "/min");
            s = s.Replace("Yıkanıyor", "Washing");
            s = s.Replace("Sıra", "Queue");
            s = s.Replace("Toplam", "Total");
            s = s.Replace("İlk yükseltmede otomatik", "Auto on 1st upgrade");
            s = s.Replace("Otomatik", "Auto");
            s = s.Replace("Kilitli • Sırada", "Locked • Queued");
            s = s.Replace("ördek bekliyor", "ducks waiting");
            s = s.Replace("Yıkayıcıyı Aç", "Unlock Washer");
            s = s.Replace("Toplayıcıyı Aç", "Unlock Collector");
            s = s.Replace("ördek temizle", "clean ducks");
            s = s.Replace("yıkama", "washes");
            s = s.Replace("Vitrin:", "Showcase:");
            s = s.Replace("Gizli:", "Secret:");
            s = s.Replace("altın (fabrika gelirine göre ölçeklenir).", "coins (scales with factory income).");
            s = s.Replace("altın", "coins");
            s = s.Replace("Altın Balina", "Golden Whale");
            s = s.Replace("Önce ", "Buy ");
            s = s.Replace(" satın al.", " first.");
            s = s.Replace("Oyun süresi:", "Play time:");
            s = s.Replace("Elle yıkanan:", "Hand washed:");
            s = s.Replace("Makinede yıkanan:", "Machine washed:");
            s = s.Replace("En çok yıkanan:", "Most washed:");
            s = s.Replace("Kazanılan altın:", "Coins earned:");
            s = s.Replace("boyunca makinelerin", "your machines washed");
            s = s.Replace("ördek yıkadı ve vitrinin kazandırdı!", "ducks & your showcase earned coins!");
            s = s.Replace("boyunca fabrikan senin için çalıştı!", "your factory worked for you!");
            s = s.Replace(" sa ", "h ");
            s = s.Replace(" dk", "m");
            s = s.Replace("ÖRDEK!", "DUCKS!");
            s = s.Replace("ve camda bir oyuncak seni bekliyor!", "& a toy awaits behind the glass!");
            s = s.Replace("ördek", "ducks");
            s = s.Replace("Ödüllü reklam (test)", "Rewarded Ad (test)");
            s = s.Replace("Ara reklam (test)", "Interstitial Ad (test)");
            s = s.Replace("3 dakika 2x altın", "3 min 2x Coins");
            s = s.Replace("3 dakika Altın Saat", "3 min Golden Hour");
            s = s.Replace("Günlük ödülü ikiye katla", "Double daily reward");
            s = s.Replace("Çevrimdışı kazancı ikiye katla", "Double offline earnings");
            s = s.Replace("• Cam ", "• Glass ");
            s = s.Replace("Klasik Sarı Ördek", "Classic Yellow Duck");
            s = s.Replace("Korsan Triceratops", "Pirate Triceratops");
            s = s.Replace("Siber Neon Ahtapot", "Cyber Neon Octopus");
            s = s.Replace("Kral Altın Balina", "King Golden Whale");
            s = s.Replace("Dev Çamur Ördek", "Giant Mud Duck");
            s = s.Replace("Uykucu Gece Foku", "Sleepy Night Seal");
            s = s.Replace("Gölge Kaplumbağa", "Shadow Turtle");
            s = s.Replace("Gökkuşağı Denizatı", "Rainbow Seahorse");
            s = s.Replace("Diş Fırçası", "Toothbrush");
            s = s.Replace("Sünger", "Bath Sponge");
            s = s.Replace("Basınçlı Yıkama Tabancası", "Pressure Washer");
            s = s.Replace("Sonic Fırça", "Sonic Brush");
            s = s.Replace("Sıcak Su Kazanı", "Hot Water Boiler");

            // Check exact once more after sub-replacements or percentage format (%85 -> 85%)
            s = Regex.Replace(s, @"^%(\d+)$", "$1%");
            return s;
        }
    }
}
