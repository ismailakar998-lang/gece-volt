using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GeceVolt
{
    public static class Loc
    {
        static readonly Dictionary<string, string[]> D = new Dictionary<string, string[]>
        {
            { "title1", new[] { "GECE", "GECE" } }, { "title2", new[] { "VOLT", "VOLT" } },
            { "tagline", new[] { "Nehri izle, şarjını koru", "Follow the river, keep the charge" } },
            { "play", new[] { "OYNA", "PLAY" } }, { "map", new[] { "BÖLÜMLER", "LEVELS" } }, { "hangar", new[] { "HANGAR", "HANGAR" } },
            { "settings", new[] { "AYARLAR", "SETTINGS" } }, { "back", new[] { "GERİ", "BACK" } }, { "fly", new[] { "UÇ", "FLY" } },
            { "pause", new[] { "DURAKLATILDI", "PAUSED" } }, { "resume", new[] { "DEVAM ET", "RESUME" } }, { "restart", new[] { "BAŞTAN BAŞLA", "RESTART" } },
            { "quitlevel", new[] { "HARİTAYA DÖN", "BACK TO MAP" } }, { "next", new[] { "SONRAKİ BÖLÜM", "NEXT LEVEL" } }, { "retry", new[] { "TEKRAR DENE", "TRY AGAIN" } },
            { "again", new[] { "YENİDEN OYNA", "PLAY AGAIN" } },
            { "won", new[] { "BÖLÜM TAMAM", "LEVEL CLEAR" } }, { "lost", new[] { "DÜŞTÜN", "SHOT DOWN" } }, { "lostenergy", new[] { "ENERJİ BİTTİ", "OUT OF POWER" } },
            { "lostshore", new[] { "KIYIYA ÇARPTIN", "HIT THE BANK" } },
            { "finale", new[] { "ŞEHİR YENİDEN IŞIKLI", "THE CITY SHINES AGAIN" } },
            { "finale2", new[] { "Beş patron da düştü. Gece artık senin.", "All five bosses are down. The night is yours." } },
            { "star1", new[] { "Bölümü bitir", "Finish the level" } }, { "star2", new[] { "En çok 1 can kaybet", "Lose at most 1 life" } }, { "star3", new[] { "Jetonların %75'ini topla", "Collect 75% of the coins" } },
            { "coins", new[] { "Jeton", "Coins" } }, { "kills", new[] { "Düşürülen", "Shot down" } }, { "score", new[] { "Puan", "Score" } }, { "best", new[] { "En iyi", "Best" } }, { "bonus", new[] { "Yıldız ödülü", "Star bonus" } },
            { "newbest", new[] { "YENİ REKOR", "NEW RECORD" } }, { "total", new[] { "Kasada", "Balance" } },
            { "progress", new[] { "Yolun yüzde {0} kadarını uçtun", "You flew {0} percent of the way" } }, { "atboss", new[] { "Patrona kadar geldin", "You reached the boss" } },
            { "tip0", new[] { "İpucu: Şarj şeridinde FREN yap, pil daha çok dolar.", "Tip: hold BRAKE over a charge strip to fill up more." } },
            { "tip1", new[] { "İpucu: Kırmızı alan yanıp sönüyorsa oradan çık.", "Tip: leave the red area before it stops blinking." } },
            { "tip2", new[] { "İpucu: Dar geçitlerde FREN zaman kazandırır.", "Tip: the BRAKE buys time in narrow passages." } },
            { "tip3", new[] { "İpucu: Hangardaki uçaklar çok farklı uçar.", "Tip: the planes in the hangar fly very differently." } },
            { "music", new[] { "Müzik", "Music" } }, { "sfx", new[] { "Ses efektleri", "Sound effects" } }, { "lang", new[] { "Dil", "Language" } }, { "sens", new[] { "Sürükleme hızı", "Drag speed" } },
            { "brakeside", new[] { "FREN düğmesi", "BRAKE button" } }, { "left", new[] { "SOLDA", "LEFT" } }, { "right", new[] { "SAĞDA", "RIGHT" } }, { "shake", new[] { "Ekran sarsıntısı", "Screen shake" } }, { "vibrate", new[] { "Titreşim", "Vibration" } },
            { "reset", new[] { "İLERLEMEYİ SİL", "ERASE PROGRESS" } }, { "resetq", new[] { "Bütün yıldızlar, jetonlar ve uçaklar silinecek. Emin misin?", "All stars, coins and planes will be erased. Are you sure?" } }, { "yes", new[] { "EVET, SİL", "YES, ERASE" } }, { "no", new[] { "VAZGEÇ", "CANCEL" } },
            { "buy", new[] { "SATIN AL", "BUY" } }, { "select", new[] { "SEÇ", "SELECT" } }, { "selected", new[] { "SEÇİLİ", "SELECTED" } }, { "need", new[] { "{0} jeton daha gerek", "{0} more coins needed" } },
            { "st_speed", new[] { "ÇEVİKLİK", "AGILITY" } }, { "st_power", new[] { "ATEŞ", "FIRE" } }, { "st_battery", new[] { "PİL", "BATTERY" } },
            { "brake", new[] { "FREN", "BRAKE" } }, { "boss", new[] { "PATRON", "BOSS" } }, { "level", new[] { "BÖLÜM {0}", "LEVEL {0}" } }, { "locked", new[] { "Önceki bölümü bitir", "Finish the previous level" } },
            { "lowenergy", new[] { "ENERJİ AZALDI", "LOW POWER" } }, { "shield", new[] { "KALKAN", "SHIELD" } },
            { "part_wing", new[] { "KANAT: ÇİFT ATIŞ", "WING: DOUBLE SHOT" } }, { "part_cannon", new[] { "TOP: GÜÇLÜ ATIŞ", "CANNON: POWER SHOT" } }, { "part_engine", new[] { "MOTOR: HIZ", "ENGINE: SPEED" } }, { "life", new[] { "CAN +1", "LIFE +1" } },
            { "t_drag", new[] { "Parmağını sürükle, uçak seni izler", "Drag your finger, the plane follows" } },
            { "t_dragpc", new[] { "Fareyi basılı tutup sürükle, uçak seni izler", "Hold the mouse and drag, the plane follows" } },
            { "t_shore", new[] { "Kıyıya çarpma, ateş otomatik", "Stay off the banks, firing is automatic" } },
            { "t_charge", new[] { "Mavi şerit pili doldurur", "Blue strips charge the battery" } },
            { "t_brake", new[] { "FREN düğmesini basılı tut, şeritte daha çok kal", "Hold BRAKE to stay longer on the strip" } },
            { "t_brakepc", new[] { "FREN: düğme, sağ tık ya da boşluk tuşu", "BRAKE: button, right click or space" } },
            { "t_part", new[] { "Dönen halkadaki parçayı al", "Grab the part inside the ring" } },
            { "t_zone", new[] { "Kırmızı alandan çık, patron oraya ateş edecek", "Leave the red area, the boss will fire there" } },
            { "lv0", new[] { "Kızıl Kanyon", "Red Canyon" } }, { "lv1", new[] { "Buz Boğazı", "Ice Strait" } }, { "lv2", new[] { "Altın Çöl", "Golden Desert" } }, { "lv3", new[] { "Kor Volkan", "Ember Volcano" } }, { "lv4", new[] { "Gece Limanı", "Night Harbor" } },
            { "bs0", new[] { "KAYA KIRAN", "ROCKBREAKER" } }, { "bs1", new[] { "BUZ KIRAN", "ICEBREAKER" } }, { "bs2", new[] { "ALTIN AKREP", "GOLD SCORPION" } }, { "bs3", new[] { "KOR YILANI", "EMBER SERPENT" } }, { "bs4", new[] { "GECE AMİRALİ", "NIGHT ADMIRAL" } },
            { "pl0", new[] { "Kıvılcım", "Spark" } }, { "pl1", new[] { "Yalıçapkını", "Kingfisher" } }, { "pl2", new[] { "Boğa", "Bull" } }, { "pl3", new[] { "Fener", "Lantern" } }, { "pl4", new[] { "Yusufçuk", "Dragonfly" } }, { "pl5", new[] { "Gece Volt", "Night Volt" } },
            { "pd0", new[] { "Dengeli ilk uçağın. Her işi yapar, hiçbirinde zorlamaz.", "Your balanced first plane. Does everything, fights you on nothing." } },
            { "pd1", new[] { "Çok çevik ve ince. İğne gibi hızlı atar ama pili küçüktür.", "Very agile and slim. Fires fast needles, but the battery is small." } },
            { "pd2", new[] { "Ağır ve yavaş. Mermisi deler geçer, kalkanı 14 saniyede bir darbe emer.", "Heavy and slow. Shells pierce, and a shield absorbs a hit every 14 seconds." } },
            { "pd3", new[] { "Dev pil, iki kat hızlı şarj. Geniş ışık dalgası atar.", "Huge battery, charges twice as fast. Fires a wide wave of light." } },
            { "pd4", new[] { "Mermileri hedefi kovalar. Jetonları uzaktan çeker.", "Its shots chase the target. Pulls coins from far away." } },
            { "pd5", new[] { "Efsane. Her atışı düşmandan düşmana sıçrayan yıldırımdır.", "The legend. Every shot is lightning that jumps between enemies." } },
        };

        public static int Lang { get { return Save.D.lang == "tr" ? 0 : 1; } }
        public static string T(string k)
        {
            string[] v;
            if (D.TryGetValue(k, out v)) return v[Lang];
            Debug.LogError("missing text " + k); return k;
        }
        public static string T(string k, object a) { return string.Format(T(k), a); }
        static readonly CultureInfo TR = new CultureInfo("tr-TR");
        public static string Upper(string s) { return Lang == 0 ? s.ToUpper(TR) : s.ToUpperInvariant(); }
        public static IEnumerable<KeyValuePair<string, string[]>> All { get { return D; } }
    }

    /// Flight characteristics of the six planes.
    public class PlaneDef
    {
        public int price;
        public float speed, grip, inertia;      // max speed, follow strength, how fast velocity adapts
        public float battery, charge;           // capacity multiplier, charge multiplier
        public float dmg, interval, shotSpeed;
        public int shot;                        // 0 pulse 1 needle 2 shell 3 wave 4 homing 5 lightning
        public float hit;                       // hit radius
        public float magnet;
        public bool shield;
        public Color a, b;
        public Vector3 gun; public Vector3[] jets; public float jet;

        static Color H(string h) { return MeshKit.Hex(h); }
        public static readonly PlaneDef[] All =
        {
            new PlaneDef { price = 0, speed = 24, grip = 11, inertia = 16, battery = 1f, charge = 1f, dmg = 1f, interval = 0.155f, shotSpeed = 40, shot = 0, hit = 0.40f, magnet = 1.6f, a = H("35E9FF"), b = H("1E9BFF"), gun = new Vector3(0, 0, 1.5f), jets = new[] { new Vector3(0, 0, -1.15f) }, jet = 1f },
            new PlaneDef { price = 150, speed = 36, grip = 18, inertia = 30, battery = 0.72f, charge = 1.05f, dmg = 0.52f, interval = 0.075f, shotSpeed = 52, shot = 1, hit = 0.28f, magnet = 1.5f, a = H("8CFFE6"), b = H("FF8A2B"), gun = new Vector3(0, 0, 1.8f), jets = new[] { new Vector3(-0.13f, 0, -1.05f), new Vector3(0.13f, 0, -1.05f) }, jet = 0.7f },
            new PlaneDef { price = 300, speed = 15, grip = 7, inertia = 6.5f, battery = 1.12f, charge = 0.95f, dmg = 3.6f, interval = 0.42f, shotSpeed = 30, shot = 2, hit = 0.52f, magnet = 1.6f, shield = true, a = H("FFB13B"), b = H("C93A3A"), gun = new Vector3(0, 0, 1.3f), jets = new[] { new Vector3(-0.66f, 0, -1.02f), new Vector3(0.66f, 0, -1.02f) }, jet = 1.1f },
            new PlaneDef { price = 500, speed = 21, grip = 10, inertia = 13, battery = 1.7f, charge = 2f, dmg = 1.35f, interval = 0.25f, shotSpeed = 27, shot = 3, hit = 0.42f, magnet = 1.8f, a = H("FFF07A"), b = H("F7C531"), gun = new Vector3(0, 0, 1.2f), jets = new[] { new Vector3(0, 0, -1.2f) }, jet = 0.9f },
            new PlaneDef { price = 800, speed = 29, grip = 13, inertia = 11, battery = 0.95f, charge = 1.1f, dmg = 0.72f, interval = 0.135f, shotSpeed = 25, shot = 4, hit = 0.34f, magnet = 5.5f, a = H("FF7BF2"), b = H("7C3BFF"), gun = new Vector3(0, 0, 0.9f), jets = new[] { new Vector3(-0.2f, 0, -0.4f), new Vector3(0.2f, 0, -0.4f) }, jet = 0.7f },
            new PlaneDef { price = 1200, speed = 32, grip = 15, inertia = 22, battery = 1.25f, charge = 1.4f, dmg = 1.35f, interval = 0.17f, shotSpeed = 46, shot = 5, hit = 0.36f, magnet = 2.6f, a = H("3DF5FF"), b = H("FFE14A"), gun = new Vector3(0, 0, 1.6f), jets = new[] { new Vector3(-0.15f, 0, -1.15f), new Vector3(0.15f, 0, -1.15f) }, jet = 0.9f },
        };
        // bars in the hangar 0..1
        public float BarSpeed { get { return Mathf.InverseLerp(8, 38, speed); } }
        public float BarPower { get { return Mathf.InverseLerp(3f, 10.5f, dmg / interval * (shot == 5 ? 1.25f : shot == 4 ? 1.15f : 1)); } }
        public float BarBattery { get { return Mathf.InverseLerp(0.4f, 1.8f, battery); } }
    }
}
