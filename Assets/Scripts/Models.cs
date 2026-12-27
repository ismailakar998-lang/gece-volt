using UnityEngine;

namespace GeceVolt
{
    /// Every ship, enemy and prop in the game, modelled in code. Nose points to +z.
    public static class Models
    {
        static Color H(string h) { return MeshKit.Hex(h); }
        static Vector4 S(float hw, float hh, float z, float y = 0) { return new Vector4(hw, hh, z, y); }
        static readonly Color Dark = MeshKit.Hex("1A1E33"), Steel = MeshKit.Hex("5B6787"), Light = MeshKit.Hex("DCE6F5");

        static void Canopy(MeshKit k, float hw, float z0, float z1, float y, float h, Color glass)
        {
            k.Col(glass, 0.35f, 0.95f);
            float m = Mathf.Lerp(z0, z1, 0.4f);
            k.Loft(new[] { S(hw * 0.25f, 0.02f, z0, y), S(hw * 0.95f, h * 0.8f, Mathf.Lerp(z0, m, 0.55f), y), S(hw, h, m, y), S(hw * 0.7f, h * 0.6f, Mathf.Lerp(m, z1, 0.6f), y), S(0.02f, 0.02f, z1, y) }, 8);
        }
        static void Nozzle(MeshKit k, float x, float y, float z, float r, Color glow)
        {
            k.Col(Dark, 0, 0.5f); k.Cyl(new Vector3(x, y, z + 0.35f), new Vector3(x, y, z), r * 1.05f, r, 10);
            k.Col(glow, 2.2f); k.Cyl(new Vector3(x, y, z + 0.02f), new Vector3(x, y, z - 0.03f), r * 0.72f, r * 0.6f, 10);
        }

        // ---------------------------------------------------------------- player planes
        public static Mesh Plane(int i)
        {
            var k = new MeshKit();
            switch (i)
            {
                case 0: Spark(k); break;
                case 1: Kingfisher(k); break;
                case 2: Bull(k); break;
                case 3: Lantern(k); break;
                case 4: Dragonfly(k); break;
                default: NightVolt(k); break;
            }
            return k.Build("plane" + i);
        }

        static void Spark(MeshKit k)
        {
            Color a = H("F2F6FF"), b = H("1E9BFF"), d = H("27345E"), g = H("35E9FF");
            k.Col(a, 0, 0.6f);
            k.Loft(new[] { S(0.03f, 0.03f, 1.5f, -0.02f), S(0.13f, 0.11f, 1.1f), S(0.22f, 0.19f, 0.6f), S(0.27f, 0.23f, 0f), S(0.25f, 0.21f, -0.6f), S(0.17f, 0.16f, -1.05f) }, 10);
            k.Col(b, 0, 0.6f);
            k.Loft(new[] { S(0.02f, 0.02f, 1.56f, -0.02f), S(0.14f, 0.12f, 1.08f), S(0.145f, 0.125f, 1.0f) }, 10);
            Canopy(k, 0.15f, -0.25f, 0.75f, 0.17f, 0.15f, H("123B66"));
            k.Mirror(() =>
            {
                k.Col(a, 0, 0.5f); k.Wing(0.18f, 0.45f, -0.55f, 0, 0.75f, 0.12f, -0.5f, 0.02f, 0.12f, 0.08f);
                k.Col(b, 0, 0.6f); k.Wing(0.75f, 0.12f, -0.5f, 0.02f, 1.28f, -0.25f, -0.55f, 0.06f, 0.08f, 0.04f);
                k.Col(g, 1.8f); k.Wing(1.26f, -0.22f, -0.58f, 0.06f, 1.33f, -0.26f, -0.58f, 0.07f, 0.09f, 0.06f);
                k.Col(d, 0, 0.5f); k.Cyl(new Vector3(0.62f, -0.06f, -0.2f), new Vector3(0.62f, -0.06f, 0.52f), 0.055f, 0.045f, 8);
                k.Col(b, 0, 0.6f); k.Wing(0.1f, -0.7f, -1.1f, 0.05f, 0.52f, -0.98f, -1.2f, 0.1f, 0.07f, 0.03f);
                k.Col(a, 0, 0.5f);
                k.Push(new Vector3(0.13f, 0.1f, 0), Quaternion.Euler(0, 0, 68), Vector3.one); k.Wing(0, -0.62f, -1.08f, 0, 0.42f, -0.95f, -1.16f, 0, 0.06f, 0.03f); k.Pop();
                k.Col(d); k.Box(new Vector3(0.25f, 0.02f, 0.28f), new Vector3(0.1f, 0.16f, 0.34f));
            });
            k.Col(g, 1.6f); k.Box(new Vector3(0, 0.235f, -0.45f), new Vector3(0.05f, 0.02f, 0.5f));
            Nozzle(k, 0, 0, -1.12f, 0.16f, g);
        }

        static void Kingfisher(MeshKit k)
        {
            Color a = H("12C7B0"), b = H("FF8A2B"), d = H("173F56"), g = H("8CFFE6");
            k.Col(a, 0, 0.7f);
            k.Loft(new[] { S(0.02f, 0.02f, 1.75f, -0.03f), S(0.07f, 0.06f, 1.3f, -0.02f), S(0.15f, 0.14f, 0.7f), S(0.2f, 0.19f, 0.05f), S(0.16f, 0.15f, -0.6f), S(0.1f, 0.1f, -0.95f) }, 8);
            k.Col(b, 0, 0.6f); k.Loft(new[] { S(0.015f, 0.015f, 1.95f, -0.04f), S(0.075f, 0.06f, 1.28f, -0.03f), S(0.078f, 0.063f, 1.2f, -0.03f) }, 8);
            Canopy(k, 0.11f, -0.1f, 0.72f, 0.13f, 0.13f, H("0C2B45"));
            k.Mirror(() =>
            {
                // forward swept wings
                k.Col(a, 0, 0.6f); k.Wing(0.12f, 0.05f, -0.62f, 0.02f, 0.62f, 0.28f, -0.2f, 0.05f, 0.09f, 0.06f);
                k.Col(b, 0, 0.6f); k.Wing(0.62f, 0.28f, -0.2f, 0.05f, 1.08f, 0.62f, 0.3f, 0.1f, 0.06f, 0.03f);
                k.Col(g, 1.8f); k.Wing(1.06f, 0.66f, 0.26f, 0.1f, 1.12f, 0.70f, 0.3f, 0.1f, 0.06f, 0.05f);
                k.Col(d, 0, 0.5f); k.Wing(0.08f, 0.95f, 0.7f, 0.0f, 0.42f, 0.78f, 0.64f, 0.02f, 0.05f, 0.02f);
                k.Push(new Vector3(0.08f, 0.06f, 0), Quaternion.Euler(0, 0, 40), Vector3.one); k.Col(b, 0, 0.6f); k.Wing(0, -0.5f, -0.98f, 0, 0.5f, -1.0f, -1.2f, 0, 0.05f, 0.02f); k.Pop();
                k.Col(d, 0, 0.5f); k.Cyl(new Vector3(0.34f, -0.05f, -0.1f), new Vector3(0.34f, -0.05f, 0.6f), 0.04f, 0.03f, 6);
                Nozzle(k, 0.13f, -0.02f, -1.0f, 0.09f, g);
            });
        }

        static void Bull(MeshKit k)
        {
            Color a = H("C93A3A"), b = H("3A3F55"), d = H("20243A"), g = H("FFB13B"), w = H("F1E3C8");
            k.Col(a, 0, 0.45f);
            k.Loft(new[] { S(0.16f, 0.12f, 1.15f), S(0.33f, 0.26f, 0.85f), S(0.42f, 0.32f, 0.2f), S(0.42f, 0.32f, -0.5f), S(0.3f, 0.24f, -1.0f) }, 8, 0.45f);
            k.Col(b, 0, 0.4f); k.Loft(new[] { S(0.12f, 0.09f, 1.28f), S(0.2f, 0.16f, 1.1f), S(0.21f, 0.17f, 1.0f) }, 8, 0.3f);
            Canopy(k, 0.18f, 0.0f, 0.7f, 0.27f, 0.17f, H("4A1D12"));
            k.Mirror(() =>
            {
                k.Col(a, 0, 0.45f); k.Wing(0.35f, 0.5f, -0.65f, 0, 1.0f, 0.3f, -0.6f, 0, 0.2f, 0.15f);
                k.Col(b, 0, 0.4f); k.Wing(1.0f, 0.3f, -0.6f, 0, 1.36f, 0.1f, -0.52f, 0, 0.15f, 0.08f);
                k.Col(w, 0, 0.4f); k.Wing(0.8f, 0.38f, -0.62f, 0.012f, 0.88f, 0.36f, -0.61f, 0.012f, 0.19f, 0.18f);
                k.Col(b, 0, 0.5f); k.Cyl(new Vector3(0.66f, -0.05f, -0.75f), new Vector3(0.66f, -0.05f, 0.62f), 0.2f, 0.17f, 10);
                k.Col(d); k.Cyl(new Vector3(0.66f, -0.05f, 0.6f), new Vector3(0.66f, -0.05f, 0.66f), 0.13f, 0.11f, 10);
                Nozzle(k, 0.66f, -0.05f, -0.98f, 0.18f, g);
                k.Col(w, 0, 0.6f); k.Cyl(new Vector3(0.2f, 0.02f, 1.0f), new Vector3(0.3f, 0.06f, 1.5f), 0.07f, 0.015f, 6);  // horns
                k.Push(new Vector3(0.2f, 0.18f, 0), Quaternion.Euler(0, 0, 80), Vector3.one); k.Col(a, 0, 0.4f); k.Wing(0, -0.5f, -1.05f, 0, 0.45f, -0.8f, -1.15f, 0, 0.1f, 0.06f); k.Pop();
            });
            k.Col(g, 1.5f); k.Box(new Vector3(0, 0.34f, -0.4f), new Vector3(0.12f, 0.03f, 0.4f));
        }

        static void Lantern(MeshKit k)
        {
            Color a = H("F7C531"), b = H("FFF4CF"), d = H("4A3C22"), g = H("FFF07A");
            k.Col(b, 0, 0.5f);
            k.Loft(new[] { S(0.05f, 0.05f, 1.25f), S(0.2f, 0.18f, 1.0f), S(0.3f, 0.27f, 0.5f), S(0.34f, 0.3f, -0.1f), S(0.26f, 0.24f, -0.7f), S(0.14f, 0.14f, -1.1f) }, 12);
            Canopy(k, 0.17f, 0.3f, 0.95f, 0.18f, 0.15f, H("5B3F12"));
            // glowing battery drum on the back
            k.Col(d, 0, 0.5f); k.Cyl(new Vector3(0, 0.24f, 0.18f), new Vector3(0, 0.24f, 0.24f), 0.24f, 0.24f, 14); k.Cyl(new Vector3(0, 0.24f, -0.62f), new Vector3(0, 0.24f, -0.56f), 0.24f, 0.24f, 14);
            k.Col(g, 1.9f); k.Cyl(new Vector3(0, 0.24f, -0.56f), new Vector3(0, 0.24f, 0.18f), 0.19f, 0.19f, 14);
            k.Col(d, 0, 0.5f); k.Cyl(new Vector3(0, 0.24f, -0.22f), new Vector3(0, 0.24f, -0.16f), 0.225f, 0.225f, 14);
            k.Mirror(() =>
            {
                k.Col(a, 0, 0.5f); k.Wing(0.24f, 0.3f, -0.3f, 0.02f, 1.42f, 0.18f, -0.2f, 0.12f, 0.12f, 0.05f);
                k.Col(d, 0, 0.8f); k.Wing(0.45f, 0.2f, -0.2f, 0.075f, 1.25f, 0.1f, -0.14f, 0.13f, 0.03f, 0.02f);     // solar cells
                k.Col(g, 1.6f); k.Sphere(new Vector3(1.44f, 0.12f, 0), new Vector3(0.07f, 0.07f, 0.14f), 8, 4);
                k.Col(a, 0, 0.5f); k.Wing(0.08f, -0.8f, -1.12f, 0.04f, 0.6f, -0.9f, -1.14f, 0.1f, 0.06f, 0.03f);
                k.Push(new Vector3(0.6f, 0.1f, 0), Quaternion.Euler(0, 0, 90), Vector3.one); k.Col(b, 0, 0.5f); k.Wing(-0.1f, -0.85f, -1.15f, 0, 0.28f, -0.95f, -1.2f, 0, 0.04f, 0.02f); k.Pop();
                k.Col(d); k.Cyl(new Vector3(0.5f, -0.05f, 0.1f), new Vector3(0.5f, -0.05f, 0.5f), 0.05f, 0.04f, 8);
            });
            Nozzle(k, 0, 0, -1.18f, 0.13f, H("FFD34A"));
        }

        static void Dragonfly(MeshKit k)
        {
            Color a = H("7C3BFF"), b = H("E15BFF"), d = H("231B4D"), g = H("FF7BF2");
            k.Col(a, 0, 0.7f);
            k.Loft(new[] { S(0.1f, 0.09f, 1.1f), S(0.21f, 0.18f, 0.85f), S(0.24f, 0.2f, 0.45f), S(0.18f, 0.16f, 0.1f), S(0.1f, 0.1f, -0.3f), S(0.09f, 0.09f, -0.85f), S(0.05f, 0.05f, -1.45f) }, 8);
            for (int i = 0; i < 4; i++) { k.Col(g, 1.2f); k.Cyl(new Vector3(0, 0, -0.45f - i * 0.25f), new Vector3(0, 0, -0.50f - i * 0.25f), 0.115f - i * 0.012f, 0.115f - i * 0.012f, 8); }
            k.Mirror(() =>
            {
                k.Col(H("20E0FF"), 0.9f, 0.9f); k.Sphere(new Vector3(0.13f, 0.07f, 1.0f), new Vector3(0.12f, 0.12f, 0.16f), 8, 6);
                k.Push(new Vector3(0.12f, 0.08f, 0.5f), Quaternion.Euler(0, -14, 6), Vector3.one);
                k.Col(b, 0.45f, 0.9f); k.Wing(0, 0.1f, -0.12f, 0, 1.25f, 0.12f, -0.2f, 0, 0.05f, 0.03f);
                k.Col(g, 1.5f); k.Wing(0.05f, 0.12f, 0.07f, 0.01f, 1.25f, 0.15f, 0.11f, 0.01f, 0.05f, 0.04f); k.Pop();
                k.Push(new Vector3(0.12f, 0.04f, 0.15f), Quaternion.Euler(0, 22, -3), Vector3.one);
                k.Col(b, 0.35f, 0.9f); k.Wing(0, 0.1f, -0.14f, 0, 1.05f, 0.08f, -0.22f, 0, 0.05f, 0.03f);
                k.Col(g, 1.5f); k.Wing(0.05f, 0.12f, 0.07f, 0.01f, 1.05f, 0.11f, 0.07f, 0.01f, 0.05f, 0.04f); k.Pop();
                k.Col(d, 0, 0.6f); k.Cyl(new Vector3(0.24f, -0.06f, 0.1f), new Vector3(0.24f, -0.06f, 0.7f), 0.06f, 0.04f, 8);
                Nozzle(k, 0.2f, -0.02f, -0.35f, 0.08f, g);
            });
        }

        static void NightVolt(MeshKit k)
        {
            Color a = H("141B38"), b = H("26335F"), g = H("3DF5FF"), y = H("FFE14A");
            k.Col(a, 0, 0.85f);
            k.Loft(new[] { S(0.02f, 0.02f, 1.7f, -0.02f), S(0.16f, 0.09f, 1.1f), S(0.3f, 0.15f, 0.45f), S(0.36f, 0.18f, -0.2f), S(0.3f, 0.15f, -0.85f), S(0.2f, 0.1f, -1.05f) }, 6, 0f, 0f);
            Canopy(k, 0.14f, 0.05f, 0.95f, 0.1f, 0.14f, H("1FD8FF"));
            k.Mirror(() =>
            {
                k.Col(a, 0, 0.8f); k.Wing(0.25f, 0.65f, -0.7f, 0, 0.95f, -0.25f, -0.72f, 0, 0.14f, 0.07f);
                k.Col(b, 0, 0.8f); k.Wing(0.95f, -0.25f, -0.72f, 0, 1.4f, -0.85f, -1.0f, -0.04f, 0.07f, 0.03f);
                k.Col(g, 2.2f);
                k.Wing(0.27f, 0.70f, 0.62f, 0.01f, 1.4f, -0.80f, -0.87f, -0.04f, 0.09f, 0.05f);
                k.Col(y, 1.9f);   // lightning mark
                k.Tri(new Vector3(0.5f, 0.09f, 0.1f), new Vector3(0.72f, 0.085f, -0.22f), new Vector3(0.55f, 0.09f, -0.2f));
                k.Tri(new Vector3(0.62f, 0.09f, -0.18f), new Vector3(0.80f, 0.085f, -0.2f), new Vector3(0.6f, 0.085f, -0.56f));
                k.Push(new Vector3(0.3f, 0.08f, 0), Quaternion.Euler(0, 0, 55), Vector3.one); k.Col(b, 0, 0.8f); k.Wing(0, -0.4f, -0.95f, 0, 0.5f, -0.95f, -1.2f, 0, 0.06f, 0.03f); k.Col(g, 2f); k.Wing(0.48f, -0.93f, -1.22f, 0, 0.53f, -0.97f, -1.22f, 0, 0.05f, 0.04f); k.Pop();
                k.Col(H("0B1024"), 0, 0.7f); k.Cyl(new Vector3(0.46f, -0.04f, 0.1f), new Vector3(0.46f, -0.04f, 0.72f), 0.05f, 0.035f, 6);
                Nozzle(k, 0.15f, 0, -1.12f, 0.1f, g);
            });
            k.Col(g, 1.8f); k.Box(new Vector3(0, 0.17f, -0.45f), new Vector3(0.06f, 0.05f, 0.7f));
        }

        // parts that bolt on to any plane
        public static Mesh PartWing(bool pickup)
        {
            var k = new MeshKit(); Color a = H("35D6FF"), d = H("2B3658");
            k.Mirror(() =>
            {
                float o = pickup ? 0.0f : 0.55f;
                k.Col(a, 0.25f, 0.6f); k.Wing(o + 0.12f, 0.35f, -0.25f, -0.06f, o + 0.75f, 0.0f, -0.35f, -0.02f, 0.14f, 0.08f);
                k.Col(d, 0, 0.6f); k.Cyl(new Vector3(o + 0.62f, -0.06f, -0.3f), new Vector3(o + 0.62f, -0.06f, 0.6f), 0.08f, 0.055f, 8);
                k.Col(a, 2f); k.Cyl(new Vector3(o + 0.62f, -0.06f, 0.55f), new Vector3(o + 0.62f, -0.06f, 0.62f), 0.065f, 0.05f, 8);
            });
            return k.Build();
        }
        public static Mesh PartCannon()
        {
            var k = new MeshKit(); Color a = H("FFB02E"), d = H("33384F");
            k.Col(d, 0, 0.6f); k.Cyl(new Vector3(0, -0.2f, -0.2f), new Vector3(0, -0.2f, 1.25f), 0.12f, 0.1f, 10);
            k.Col(a, 0.4f, 0.6f); k.Cyl(new Vector3(0, -0.2f, 1.2f), new Vector3(0, -0.2f, 1.5f), 0.16f, 0.16f, 10); k.Box(new Vector3(0, -0.2f, 0.1f), new Vector3(0.34f, 0.24f, 0.5f));
            k.Col(a, 2.4f); k.Cyl(new Vector3(0, -0.2f, 1.49f), new Vector3(0, -0.2f, 1.52f), 0.1f, 0.08f, 10);
            return k.Build();
        }
        public static Mesh PartEngine(bool pickup)
        {
            var k = new MeshKit(); Color a = H("FF5BA8"), d = H("3B3357");
            float o = pickup ? 0.22f : 0.36f, z = pickup ? 0f : -0.75f;
            k.Mirror(() =>
            {
                k.Col(a, 0.3f, 0.6f); k.Cyl(new Vector3(o, 0.02f, z - 0.45f), new Vector3(o, 0.02f, z + 0.45f), 0.17f, 0.13f, 10);
                k.Col(d, 0, 0.5f); k.Cyl(new Vector3(o, 0.02f, z + 0.43f), new Vector3(o, 0.02f, z + 0.62f), 0.13f, 0.03f, 10);
                k.Col(H("FFC2E6"), 2.4f); k.Cyl(new Vector3(o, 0.02f, z - 0.42f), new Vector3(o, 0.02f, z - 0.5f), 0.13f, 0.10f, 10);
            });
            return k.Build();
        }

        // ---------------------------------------------------------------- enemies
        // tint per biome so that the same enemy reads differently
        public static Mesh Drone(Color c, Color eye, int kind)
        {
            var k = new MeshKit();
            if (kind == 0)
            {
                k.Col(c, 0, 0.5f); k.Loft(new[] { S(0.05f, 0.04f, -0.8f), S(0.3f, 0.16f, -0.35f), S(0.36f, 0.2f, 0.1f), S(0.2f, 0.12f, 0.5f) }, 8);
                k.Mirror(() =>
                {
                    k.Col(c, 0, 0.5f); k.Wing(0.25f, -0.2f, 0.35f, 0, 0.95f, 0.3f, 0.62f, 0.05f, 0.12f, 0.05f);
                    k.Col(Dark); k.Wing(0.8f, 0.22f, 0.6f, 0.05f, 1.0f, -0.35f, 0.62f, 0.02f, 0.07f, 0.03f);
                    k.Col(eye, 2f); k.Cyl(new Vector3(0.3f, 0, 0.45f), new Vector3(0.3f, 0, 0.55f), 0.09f, 0.06f, 8);
                });
                k.Col(eye, 2.2f); k.Sphere(new Vector3(0, 0.1f, -0.38f), new Vector3(0.13f, 0.13f, 0.17f), 8, 5);
            }
            else if (kind == 1) // hunter: dart shape
            {
                k.Col(c, 0, 0.6f); k.Loft(new[] { S(0.02f, 0.02f, -1.1f), S(0.18f, 0.14f, -0.3f), S(0.26f, 0.2f, 0.4f), S(0.14f, 0.1f, 0.7f) }, 6);
                k.Mirror(() =>
                {
                    k.Col(Dark, 0, 0.5f); k.Wing(0.15f, 0.0f, 0.6f, 0, 0.8f, 0.55f, 0.85f, 0.18f, 0.1f, 0.03f);
                    k.Col(eye, 2.2f); k.Wing(0.12f, -0.55f, -0.35f, 0.08f, 0.3f, 0.3f, 0.45f, 0.12f, 0.05f, 0.03f);
                });
                k.Push(Vector3.zero, Quaternion.Euler(0, 0, 90), Vector3.one); k.Col(Dark); k.Wing(0.12f, 0.1f, 0.6f, 0, 0.55f, 0.6f, 0.85f, 0, 0.08f, 0.03f); k.Pop();
                k.Col(eye, 2.4f); k.Cyl(new Vector3(0, 0, 0.68f), new Vector3(0, 0, 0.76f), 0.13f, 0.1f, 8);
            }
            else // quad gunner
            {
                k.Col(c, 0, 0.5f); k.Sphere(Vector3.zero, new Vector3(0.38f, 0.22f, 0.38f), 10, 6);
                k.Col(eye, 2.2f); k.Sphere(new Vector3(0, 0.02f, -0.3f), new Vector3(0.14f, 0.14f, 0.14f), 8, 5);
                k.Col(Dark); k.Cyl(new Vector3(0, -0.12f, -0.1f), new Vector3(0, -0.12f, -0.62f), 0.07f, 0.06f, 8);
                for (int i = 0; i < 4; i++)
                {
                    float a = (45 + i * 90) * Mathf.Deg2Rad; Vector3 p = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * 0.78f;
                    k.Col(Steel, 0, 0.4f); k.Cyl(new Vector3(0, 0.03f, 0), p, 0.07f, 0.05f, 6);
                    k.Col(c, 0, 0.5f); k.Ring(p, 0.3f, 0.045f, 14, 5);
                    k.Col(eye, 1.2f); k.Cyl(p, p + Vector3.up * 0.08f, 0.08f, 0.05f, 8);
                }
            }
            return k.Build("drone");
        }

        public static Mesh Rotor(float r, int blades, Color c)
        {
            var k = new MeshKit();
            k.Col(Dark); k.Cyl(Vector3.zero, Vector3.up * 0.16f, 0.13f, 0.09f, 8);
            for (int i = 0; i < blades; i++)
            {
                k.Push(new Vector3(0, 0.12f, 0), Quaternion.Euler(0, i * 360f / blades, 0), Vector3.one);
                k.Col(Dark, 0, 0.4f); k.Box(new Vector3(0, 0, r * 0.5f), new Vector3(0.13f, 0.03f, r));
                k.Col(c, 0.8f); k.Box(new Vector3(0, 0.005f, r * 0.94f), new Vector3(0.135f, 0.035f, r * 0.12f));
                k.Pop();
            }
            return k.Build("rotor");
        }

        /// Armoured helicopter, nose to +z
        public static Mesh Heli(Color c, Color eye)
        {
            var k = new MeshKit();
            k.Col(c, 0, 0.45f);
            k.Loft(new[] { S(0.12f, 0.12f, 1.35f, -0.1f), S(0.38f, 0.36f, 0.95f, -0.04f), S(0.52f, 0.5f, 0.3f), S(0.5f, 0.48f, -0.4f, 0.04f), S(0.22f, 0.22f, -1.0f, 0.12f), S(0.12f, 0.12f, -2.1f, 0.2f) }, 8, 0.35f);
            k.Col(H("0E1730"), 0.0f, 0.95f); k.Loft(new[] { S(0.08f, 0.05f, 1.3f, 0.06f), S(0.33f, 0.26f, 0.9f, 0.16f), S(0.38f, 0.28f, 0.45f, 0.26f), S(0.2f, 0.1f, 0.2f, 0.4f) }, 8, 0.2f);
            k.Col(eye, 1.8f); k.Box(new Vector3(0, -0.18f, 1.24f), new Vector3(0.3f, 0.07f, 0.1f));
            k.Mirror(() =>
            {
                k.Col(Steel, 0, 0.4f); k.Box(new Vector3(0.56f, 0.0f, 0.1f), new Vector3(0.1f, 0.6f, 0.95f));     // side armour
                k.Col(H("F6C445"), 0.1f); k.Box(new Vector3(0.62f, 0.12f, 0.1f), new Vector3(0.03f, 0.1f, 0.7f));
                k.Col(c, 0, 0.4f); k.Wing(0.5f, 0.25f, -0.35f, -0.15f, 1.15f, 0.1f, -0.3f, -0.2f, 0.12f, 0.08f);
                k.Col(Dark, 0, 0.5f); k.Cyl(new Vector3(0.95f, -0.3f, -0.4f), new Vector3(0.95f, -0.3f, 0.5f), 0.15f, 0.15f, 8);
                k.Col(eye, 1.6f); k.Cyl(new Vector3(0.95f, -0.3f, 0.5f), new Vector3(0.95f, -0.3f, 0.53f), 0.1f, 0.1f, 8);
                k.Col(c); k.Wing(0.05f, -1.85f, -2.2f, 0.22f, 0.5f, -2.0f, -2.25f, 0.24f, 0.07f, 0.03f);
            });
            k.Col(c); k.Push(new Vector3(0, 0.2f, 0), Quaternion.Euler(0, 0, 90), Vector3.one); k.Wing(0, -1.75f, -2.2f, 0, 0.55f, -2.1f, -2.4f, 0, 0.09f, 0.05f); k.Pop();
            k.Col(Steel); k.Cyl(new Vector3(0, 0.4f, 0), new Vector3(0, 0.68f, 0), 0.2f, 0.12f, 8);
            return k.Build("heli");
        }

        public static Mesh TurretBase(Color c)
        {
            var k = new MeshKit();
            k.Col(H("3A4058"), 0, 0.3f); k.Cyl(new Vector3(0, -0.6f, 0), new Vector3(0, 0.12f, 0), 1.15f, 0.95f, 8);
            k.Col(c, 0, 0.4f); k.Cyl(new Vector3(0, 0.12f, 0), new Vector3(0, 0.36f, 0), 0.78f, 0.66f, 12);
            for (int i = 0; i < 4; i++) { float a = (45 + 90 * i) * Mathf.Deg2Rad; k.Col(H("F6C445"), 0.3f); k.Box(new Vector3(Mathf.Cos(a) * 0.86f, 0.14f, Mathf.Sin(a) * 0.86f), new Vector3(0.2f, 0.08f, 0.2f)); }
            return k.Build("tbase");
        }
        public static Mesh TurretHead(Color c, Color eye, int kind)
        {
            var k = new MeshKit();
            k.Col(c, 0, 0.5f); k.Loft(new[] { S(0.3f, 0.2f, 0.55f), S(0.52f, 0.3f, 0.15f), S(0.5f, 0.3f, -0.35f), S(0.3f, 0.18f, -0.65f) }, 8, 0.4f);
            if (kind == 0) { k.Mirror(() => { k.Col(Dark, 0, 0.6f); k.Cyl(new Vector3(0.18f, 0.02f, 0.4f), new Vector3(0.18f, 0.02f, 1.4f), 0.1f, 0.08f, 8); k.Col(eye, 1.8f); k.Cyl(new Vector3(0.18f, 0.02f, 1.36f), new Vector3(0.18f, 0.02f, 1.42f), 0.105f, 0.09f, 8); }); }
            else if (kind == 1) { for (int i = -1; i <= 1; i++) { k.Push(Vector3.zero, Quaternion.Euler(0, i * 20, 0), Vector3.one); k.Col(Dark, 0, 0.6f); k.Cyl(new Vector3(0, 0.02f, 0.4f), new Vector3(0, 0.02f, 1.25f), 0.09f, 0.07f, 8); k.Col(eye, 1.8f); k.Cyl(new Vector3(0, 0.02f, 1.21f), new Vector3(0, 0.02f, 1.27f), 0.095f, 0.08f, 8); k.Pop(); } }
            else { k.Col(Dark, 0, 0.6f); k.Cyl(new Vector3(0, 0.1f, 0.1f), new Vector3(0, 0.55f, 0.85f), 0.27f, 0.24f, 10); k.Col(eye, 1.8f); k.Cyl(new Vector3(0, 0.54f, 0.83f), new Vector3(0, 0.57f, 0.88f), 0.2f, 0.18f, 10); }
            k.Col(eye, 2.2f); k.Sphere(new Vector3(0, 0.28f, 0.1f), new Vector3(0.15f, 0.09f, 0.15f), 8, 4);
            return k.Build("thead");
        }

        public static Mesh Mine(Color c, Color eye)
        {
            var k = new MeshKit();
            k.Col(c, 0, 0.6f); k.Sphere(Vector3.zero, Vector3.one * 0.5f, 10, 6);
            k.Col(eye, 1.8f); k.Cyl(new Vector3(0, -0.05f, 0), new Vector3(0, 0.05f, 0), 0.53f, 0.53f, 14, false);
            for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Cos(a) * 0.8f, 0.5f, Mathf.Sin(a) * 0.8f).normalized; k.Col(Dark); k.Cyl(d * 0.42f, d * 0.74f, 0.08f, 0.05f, 6); k.Col(eye, 2f); k.Cyl(d * 0.72f, d * 0.8f, 0.06f, 0.05f, 6); }
            k.Col(eye, 2.2f); k.Sphere(new Vector3(0, 0.46f, 0), new Vector3(0.14f, 0.1f, 0.14f), 8, 4);
            return k.Build("mine");
        }

        // ---------------------------------------------------------------- pickups
        public static Mesh CoinMesh()
        {
            var k = new MeshKit(); Color g = H("FFC933"), d = H("E08A12");
            k.Col(d, 0.5f, 0.9f); k.Cyl(new Vector3(0, 0, -0.07f), new Vector3(0, 0, 0.07f), 0.42f, 0.42f, 16);
            k.Col(g, 0.75f, 0.9f); k.Cyl(new Vector3(0, 0, -0.09f), new Vector3(0, 0, 0.09f), 0.33f, 0.33f, 16);
            k.Mirror(() => { });
            for (int s = -1; s <= 1; s += 2)
            {
                k.Push(new Vector3(0, 0, 0.1f * s), Quaternion.Euler(0, s > 0 ? 180 : 0, 0), Vector3.one); k.Col(H("FFF3B0"), 1.3f);
                k.Tri(new Vector3(0.08f, 0.24f, 0), new Vector3(0.02f, -0.03f, 0), new Vector3(-0.14f, 0.0f, 0));
                k.Tri(new Vector3(-0.08f, -0.24f, 0), new Vector3(-0.02f, 0.03f, 0), new Vector3(0.14f, 0.0f, 0)); k.Pop();
            }
            return k.Build("coin");
        }
        public static Mesh HeartMesh()
        {
            var k = new MeshKit(); k.Col(H("FF3D6E"), 0.9f, 0.8f);
            var p = new[] { new Vector2(0, -.55f), new Vector2(-.5f, -.02f), new Vector2(-.55f, .25f), new Vector2(-.38f, .48f), new Vector2(-.15f, .48f), new Vector2(0, .3f), new Vector2(.15f, .48f), new Vector2(.38f, .48f), new Vector2(.55f, .25f), new Vector2(.5f, -.02f) };
            k.Prism(p, -0.12f, 0.12f, 0.92f); return k.Build("heart");
        }
        public static Mesh PodRing()
        {
            var k = new MeshKit(); k.Col(H("FFFFFF"), 1.1f, 0.5f); k.Ring(Vector3.zero, 1.05f, 0.05f, 32, 5);
            for (int i = 0; i < 3; i++) { k.Push(Vector3.zero, i * 120f, 1f); k.Box(new Vector3(0, 0, 1.05f), new Vector3(0.34f, 0.16f, 0.16f)); k.Pop(); }
            return k.Build("podring");
        }

        // bullets
        public static Mesh Bolt(Color core, Color edge, float len, float w)
        {
            var k = new MeshKit();
            k.Col(edge, 2.0f); k.Loft(new[] { S(0.01f, 0.01f, len * 0.5f), S(w, w, len * 0.2f), S(w * 0.7f, w * 0.7f, -len * 0.2f), S(0.01f, 0.01f, -len * 0.5f) }, 6);
            k.Col(core, 3.2f); k.Loft(new[] { S(0.01f, 0.01f, len * 0.42f, w * 0.7f), S(w * 0.5f, w * 0.5f, len * 0.16f, w * 0.7f), S(0.01f, 0.01f, -len * 0.3f, w * 0.7f) }, 6);
            return k.Build("bolt");
        }
        public static Mesh Orb(Color core, Color edge, float r)
        {
            var k = new MeshKit();
            k.Col(edge, 1.7f); k.Sphere(Vector3.zero, Vector3.one * r, 10, 6);
            k.Col(core, 3.4f); k.Sphere(new Vector3(0, r * 0.62f, 0), Vector3.one * r * 0.62f, 10, 6);
            return k.Build("orb");
        }
        public static Mesh QuadXZ()
        {
            var m = new Mesh { name = "quad" };
            m.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.colors32 = new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
        public static Mesh Shard()
        {
            var k = new MeshKit(); k.Col(Color.white, 0, 0.5f); k.Rock(Vector3.zero, new Vector3(0.5f, 0.3f, 0.6f), 5, 5, 3, 0.3f); return k.Build("shard");
        }
    }
}
