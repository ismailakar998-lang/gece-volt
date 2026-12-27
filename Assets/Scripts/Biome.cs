using UnityEngine;

namespace GeceVolt
{
    /// Everything that makes one level look and play different from the others.
    public class Biome
    {
        public string key;
        public int index;
        // course
        public float length, speed, half, minHalf, curve;
        public int islands, narrows;
        public float drain;                // seconds from full to empty
        public float stripGap;
        // enemies
        public float waveGap, turretGap, heliGap, mineGap;
        public float bulletSpeed, enemyHp, bossHp;
        public int turretKind;
        // look
        public Color sun, sky, equator, ground, fog, rim;
        public float sunI, fogAmt, fogNear, fogFar;
        public Vector3 sunDir;
        public Color shallow, deep, foam, waterSky, glint;
        public float flow, foamW, lava, city;
        public Color tintLo, tintHi; public float sat, expo, bloom, vig;
        public Color enemy, eye, uiA, uiB;

        /// same look, shorter course: used for the pictures on the map
        public Biome Short(float len) { var b = (Biome)MemberwiseClone(); b.length = len; b.islands = 0; b.narrows = 0; return b; }

        static Color H(string h) { return MeshKit.Hex(h); }

        static Biome[] all;
        public static Biome Get(int i) { if (all == null) Make(); return all[Mathf.Clamp(i, 0, 4)]; }

        static void Make()
        {
            all = new[]
            {
                new Biome {
                    key = "canyon", length = 620, speed = 8.0f, half = 6.4f, minHalf = 4.4f, curve = 1.7f, islands = 1, narrows = 2, drain = 36, stripGap = 82,
                    waveGap = 6.4f, turretGap = 62, heliGap = 175, mineGap = 0, bulletSpeed = 8.5f, enemyHp = 1f, bossHp = 330, turretKind = 0,
                    sun = H("FFC08A"), sunI = 1.45f, sunDir = new Vector3(-0.62f, -0.72f, 0.28f), sky = H("8C7BC9"), equator = H("9A5F6E"), ground = H("4A2A3E"),
                    fog = H("F08A5D"), fogAmt = 0.50f, fogNear = 26, fogFar = 58, rim = H("FF9A5A"),
                    shallow = H("3FC4B4"), deep = H("0D4A63"), foam = H("FFE9D2"), waterSky = H("E79A7A"), glint = H("FFD9A0"), flow = 3.2f, foamW = 0.42f,
                    tintLo = H("E9D8FF"), tintHi = H("FFF6E8"), sat = 1.12f, expo = 1.05f, bloom = 0.55f, vig = 0.55f,
                    enemy = H("C2364C"), eye = H("FF3B4E"), uiA = H("FF9C54"), uiB = H("B5385A") },
                new Biome {
                    key = "ice", length = 760, speed = 8.8f, half = 6.1f, minHalf = 3.9f, curve = 2.1f, islands = 3, narrows = 3, drain = 33, stripGap = 88,
                    waveGap = 6.6f, turretGap = 66, heliGap = 178, mineGap = 130, bulletSpeed = 8.6f, enemyHp = 1.1f, bossHp = 350, turretKind = 0,
                    sun = H("CFE4FF"), sunI = 1.25f, sunDir = new Vector3(0.55f, -0.75f, 0.35f), sky = H("8FB4F5"), equator = H("7C9AD8"), ground = H("3F5C9A"),
                    fog = H("A9D4FF"), fogAmt = 0.55f, fogNear = 25, fogFar = 58, rim = H("9FE8FF"),
                    shallow = H("59C9E8"), deep = H("123C7E"), foam = H("FFFFFF"), waterSky = H("7FE3D0"), glint = H("FFFFFF"), flow = 2.4f, foamW = 0.5f,
                    tintLo = H("CFE0FF"), tintHi = H("FFFFFF"), sat = 1.10f, expo = 0.94f, bloom = 0.5f, vig = 0.45f,
                    enemy = H("B32E50"), eye = H("FF3A66"), uiA = H("8FE6FF"), uiB = H("2F62C9") },
                new Biome {
                    key = "desert", length = 880, speed = 9.6f, half = 6.0f, minHalf = 3.6f, curve = 2.5f, islands = 4, narrows = 4, drain = 30, stripGap = 96,
                    waveGap = 5.7f, turretGap = 50, heliGap = 145, mineGap = 105, bulletSpeed = 9.5f, enemyHp = 1.35f, bossHp = 480, turretKind = 1,
                    sun = H("FFE9CC"), sunI = 1.3f, sunDir = new Vector3(-0.45f, -0.84f, -0.25f), sky = H("7FA4D8"), equator = H("B98F68"), ground = H("8A6A4A"),
                    fog = H("F2B566"), fogAmt = 0.45f, fogNear = 27, fogFar = 60, rim = H("FFE7A8"),
                    shallow = H("2FB7A6"), deep = H("0A5677"), foam = H("FFF3D6"), waterSky = H("7CC4DC"), glint = H("9A8458"), flow = 3.4f, foamW = 0.36f,
                    tintLo = H("FFF0DC"), tintHi = H("FFFDF2"), sat = 1.12f, expo = 0.88f, bloom = 0.42f, vig = 0.5f,
                    enemy = H("8E2C55"), eye = H("FF2E5B"), uiA = H("FFD56B"), uiB = H("D97A2B") },
                new Biome {
                    key = "volcano", length = 1000, speed = 10.4f, half = 5.9f, minHalf = 3.4f, curve = 2.8f, islands = 5, narrows = 5, drain = 28, stripGap = 102,
                    waveGap = 4.8f, turretGap = 42, heliGap = 130, mineGap = 90, bulletSpeed = 10f, enemyHp = 1.5f, bossHp = 500, turretKind = 2,
                    sun = H("FF9A7A"), sunI = 0.95f, sunDir = new Vector3(0.6f, -0.7f, 0.4f), sky = H("5B4A7E"), equator = H("8A3B34"), ground = H("B03A14"),
                    fog = H("6E1F1C"), fogAmt = 0.62f, fogNear = 24, fogFar = 56, rim = H("FF5A2A"),
                    shallow = H("FF6A1E"), deep = H("23100F"), foam = H("FFD66B"), waterSky = H("FF7A2A"), glint = H("FFC070"), flow = 1.6f, foamW = 0.5f, lava = 1,
                    tintLo = H("E8D4FF"), tintHi = H("FFF0E4"), sat = 1.10f, expo = 1.06f, bloom = 0.62f, vig = 0.7f,
                    enemy = H("AFC0F0"), eye = H("FF2BC2"), uiA = H("FF7A33"), uiB = H("7A1626") },
                new Biome {
                    key = "port", length = 1120, speed = 11.2f, half = 5.8f, minHalf = 3.3f, curve = 2.8f, islands = 5, narrows = 6, drain = 27, stripGap = 106,
                    waveGap = 4.6f, turretGap = 40, heliGap = 118, mineGap = 84, bulletSpeed = 10.5f, enemyHp = 1.55f, bossHp = 660, turretKind = 1,
                    sun = H("8FA8FF"), sunI = 0.80f, sunDir = new Vector3(-0.5f, -0.78f, 0.38f), sky = H("4A5590"), equator = H("454A70"), ground = H("3A2E50"),
                    fog = H("2B2A6B"), fogAmt = 0.60f, fogNear = 24, fogFar = 58, rim = H("6A8BFF"),
                    shallow = H("1E4E86"), deep = H("071230"), foam = H("8FB4E8"), waterSky = H("4C5FC0"), glint = H("BFD0FF"), flow = 2.6f, foamW = 0.22f, city = 1.1f,
                    tintLo = H("CFD6FF"), tintHi = H("FFF8F0"), sat = 1.15f, expo = 1.18f, bloom = 0.75f, vig = 0.65f,
                    enemy = H("F0587A"), eye = H("FF3F5E"), uiA = H("5BD8FF"), uiB = H("4B2FB8") },
            };
            for (int i = 0; i < all.Length; i++) all[i].index = i;
        }
    }
}
