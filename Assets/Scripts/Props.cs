using System;
using UnityEngine;

namespace GeceVolt
{
    /// Decoration on the banks. Everything is baked into the chunk mesh, so it costs no extra draw calls.
    public class Props
    {
        readonly Biome b; readonly River r; readonly Scenery sc; readonly int seed;
        MeshKit k; Rng q;
        static Color H(string h) { return MeshKit.Hex(h); }

        public Props(Biome b, River r, Scenery sc, int seed) { this.b = b; this.r = r; this.sc = sc; this.seed = seed; }

        public void Fill(MeshKit kit, float z0, float len, float arenaStart)
        {
            k = kit;
            float key = arenaStart > 0 ? arenaStart + Mathf.Repeat(z0 - arenaStart, len * 4) : z0;
            q = new Rng((int)key * 13 + seed * 7 + b.index);
            for (int s = -1; s <= 1; s += 2)
            {
                if (b.index == 4) { Port(s, z0, len); continue; }
                int n = b.index == 1 ? 26 : 20;
                for (int i = 0; i < n; i++)
                {
                    float lz = (i + q.F) / n * len, z = z0 + lz;
                    float off = 0.7f + Mathf.Pow(q.F, 1.25f) * 9.5f;
                    float x = (s < 0 ? r.Left(z) : r.Right(z)) + s * off;
                    float y = sc.Ground(s, off, arenaStart > 0 ? arenaStart + Mathf.Repeat(z - arenaStart, len * 4) : z);
                    var p = new Vector3(x, y - 0.05f, lz);
                    switch (b.index)
                    {
                        case 0: CanyonProp(p, off, s); break;
                        case 1: IceProp(p, off, s); break;
                        case 2: DesertProp(p, off, s); break;
                        case 3: VolcanoProp(p, off, s); break;
                    }
                }
            }
        }

        public void OnIsland(MeshKit kit, Island s, float z0, float y)
        {
            k = kit; q = new Rng(s.seed + 3);
            for (int i = 0; i < 4; i++)
            {
                float a = q.R(0, 6.28f), m = q.R(0.1f, 0.55f);
                var p = new Vector3(s.x + Mathf.Cos(a) * s.rx * m * 0.8f, y - 0.35f, s.z - z0 + (i - 1.5f) / 2f * s.rz * 0.6f);
                switch (b.index)
                {
                    case 0: if (i % 2 == 0) Rock(p, 0.45f, H("A5483A")); else Cactus(p, 0.7f); break;
                    case 1: if (i % 2 == 0) Pine(p + Vector3.up * 0.1f, 0.8f); else Crystal(p, 0.7f); break;
                    case 2: Palm(p + Vector3.up * 0.1f, 0.8f); break;
                    case 3: if (i % 2 == 0) Basalt(p, 0.7f); else Vent(p + Vector3.up * 0.3f, 0.6f); break;
                    default: if (i == 1) Beacon(p + Vector3.up * 0.33f); else Lamp(p + Vector3.up * 0.33f, i < 2 ? 1 : -1); break;
                }
            }
        }

        // ------------------------------------------------------------ canyon
        void CanyonProp(Vector3 p, float off, int s)
        {
            float t = q.F;
            if (off > 6.5f && t < 0.16f) { Arch(p, q.R(0.9f, 1.4f)); return; }
            if (t < 0.36f) Rock(p, q.R(0.25f, 0.7f), Color.Lerp(H("9A3E38"), H("D2744A"), q.F));
            else if (t < 0.62f) Cactus(p, q.R(0.55f, 1.0f));
            else if (t < 0.80f) Bush(p, q.R(0.25f, 0.45f), Color.Lerp(H("6F7F3A"), H("A88A3C"), q.F));
            else if (t < 0.90f) Spire(p, q.R(0.8f, 1.6f));
            else if (off > 2.5f) Shack(p, q.R(0.7f, 1f)); else Tuft(p);
        }
        void Rock(Vector3 p, float s, Color c)
        {
            k.Col(c, 0, 0.05f); k.Rock(p + Vector3.up * s * 0.3f, new Vector3(s * q.R(0.8f, 1.3f), s * q.R(0.6f, 1f), s * q.R(0.8f, 1.3f)), q.I(0, 99999), 6, 3);
        }
        void Cactus(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s);
            k.Col(Color.Lerp(H("3F8F54"), H("5DA85A"), q.F), 0, 0.1f);
            k.Cyl(Vector3.zero, new Vector3(0, 1.5f, 0), 0.2f, 0.17f, 7); k.Sphere(new Vector3(0, 1.5f, 0), new Vector3(0.17f, 0.17f, 0.17f), 7, 3, 0, 90);
            for (int i = -1; i <= 1; i += 2)
            {
                float y = 0.6f + (i > 0 ? 0.25f : 0);
                k.Cyl(new Vector3(0, y, 0), new Vector3(0.42f * i, y, 0), 0.11f, 0.11f, 6); k.Cyl(new Vector3(0.42f * i, y - 0.08f, 0), new Vector3(0.42f * i, y + 0.55f, 0), 0.12f, 0.09f, 6);
            }
            k.Col(H("FF7FA8"), 0.3f); k.Sphere(new Vector3(0, 1.68f, 0), Vector3.one * 0.09f, 6, 3);
            k.Pop();
        }
        void Bush(Vector3 p, float s, Color c) { for (int i = 0; i < 3; i++) { k.Col(c * (0.85f + i * 0.12f), 0, 0.05f); k.Rock(p + new Vector3(q.R(-s, s), s * 0.4f, q.R(-s, s)), Vector3.one * s * q.R(0.6f, 1f), q.I(0, 9999), 5, 3); } }
        void Tuft(Vector3 p) { k.Col(H("C9A44C")); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; k.Cyl(p, p + new Vector3(Mathf.Cos(a) * 0.2f, 0.45f, Mathf.Sin(a) * 0.2f), 0.05f, 0.0f, 4, false); } }
        void Spire(Vector3 p, float s)
        {
            float y = 0, w = 0.7f; Color[] c = { H("8E3340"), H("D9703D"), H("A83C36"), H("E89455") };
            for (int i = 0; i < 4; i++) { float h = q.R(0.4f, 0.75f) * s; k.Col(c[i], 0, 0.05f); k.Cyl(p + Vector3.up * y, p + Vector3.up * (y + h), w * s, w * s * q.R(0.75f, 0.95f), 7); y += h; w *= q.R(0.68f, 0.92f); }
        }
        void Arch(Vector3 p, float s)
        {
            k.Push(p, q.R(-30, 30), s); Color c = H("C25A3C");
            for (int i = 0; i < 9; i++)
            {
                float a = i / 8f * Mathf.PI; k.Col(Color.Lerp(c, H("E89455"), (i % 3) * 0.3f), 0, 0.05f);
                k.Rock(new Vector3(Mathf.Cos(a) * 1.7f, Mathf.Sin(a) * 1.9f, 0), new Vector3(0.55f, 0.55f, 0.5f), q.I(0, 9999), 6, 3, 0.2f);
            }
            k.Pop();
        }
        void Shack(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s);
            k.Col(H("6B4636")); k.Box(new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.9f, 0.9f));
            k.Col(H("3E4C66"), 0, 0.3f); k.Push(new Vector3(0, 0.92f, 0), Quaternion.Euler(8, 0, 0), Vector3.one); k.Box(Vector3.zero, new Vector3(1.4f, 0.08f, 1.15f)); k.Pop();
            k.Col(H("FFC861"), 2f); k.Box(new Vector3(0.25f, 0.45f, -0.46f), new Vector3(0.28f, 0.25f, 0.04f)); k.Box(new Vector3(-0.61f, 0.45f, 0), new Vector3(0.04f, 0.25f, 0.3f));
            k.Pop();
        }

        // ------------------------------------------------------------ ice
        void IceProp(Vector3 p, float off, int s)
        {
            float t = q.F;
            if (t < 0.55f) Pine(p, q.R(0.7f, 1.35f));
            else if (t < 0.72f) Crystal(p, q.R(0.5f, 1.2f));
            else if (t < 0.86f) { k.Col(H("E9F4FF"), 0, 0.2f); k.Rock(p, new Vector3(q.R(0.5f, 1f), 0.35f, q.R(0.5f, 1f)), q.I(0, 9999), 7, 3, 0.15f); }
            else if (t < 0.92f && off > 3) Igloo(p, q.R(0.7f, 1f));
            else if (off > 4) Dome(p, q.R(0.8f, 1.1f));
            else Rock(p, 0.35f, H("6F88AE"));
        }
        void Pine(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s);
            k.Col(H("5B4038")); k.Cyl(Vector3.zero, new Vector3(0, 0.4f, 0), 0.1f, 0.09f, 5);
            Color g = Color.Lerp(H("1F5C66"), H("2F7F74"), q.F);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.3f + i * 0.48f, w = 0.62f - i * 0.16f;
                k.Col(g, 0, 0.05f); k.Cyl(new Vector3(0, y, 0), new Vector3(0, y + 0.75f, 0), w, 0.0f, 7);
                k.Col(H("F3FAFF"), 0, 0.2f); k.Cyl(new Vector3(0, y + 0.24f, 0), new Vector3(0, y + 0.80f, 0), w * 0.70f, 0.0f, 7, false);
            }
            k.Pop();
        }
        void Crystal(Vector3 p, float s)
        {
            for (int i = 0; i < 4; i++)
            {
                k.Col(i % 2 == 0 ? H("7FE6FF") : H("B5F2FF"), 0.45f, 0.95f);
                Vector3 d = new Vector3(q.R(-0.5f, 0.5f), 1, q.R(-0.5f, 0.5f)).normalized; float h = s * q.R(0.6f, 1.5f);
                Vector3 a = p + new Vector3(q.R(-0.3f, 0.3f), -0.1f, q.R(-0.3f, 0.3f)) * s;
                k.Cyl(a, a + d * h * 0.75f, 0.15f * s, 0.19f * s, 5, false); k.Cyl(a + d * h * 0.75f, a + d * h, 0.19f * s, 0f, 5, false);
            }
        }
        void Igloo(Vector3 p, float s)
        {
            k.Push(p, q.R(120, 240), s); k.Col(H("DDEEFF"), 0, 0.3f); k.Sphere(Vector3.zero, new Vector3(0.85f, 0.75f, 0.85f), 10, 4, 0, 90);
            k.Cyl(new Vector3(0, 0.05f, 0.6f), new Vector3(0, 0.05f, 1.15f), 0.38f, 0.38f, 8); k.Col(H("FFB45C"), 1.8f); k.Cyl(new Vector3(0, 0.05f, 1.14f), new Vector3(0, 0.05f, 1.17f), 0.26f, 0.26f, 8); k.Pop();
        }
        void Dome(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s); k.Col(H("5D6F96"), 0, 0.3f); k.Cyl(new Vector3(0, -0.3f, 0), new Vector3(0, 0.6f, 0), 0.8f, 0.75f, 10);
            k.Col(H("F2F7FF"), 0, 0.5f); k.Sphere(new Vector3(0, 0.9f, 0), Vector3.one * 0.8f, 12, 6, -30, 90);
            k.Col(H("FF4A66"), 2.5f); k.Sphere(new Vector3(0, 1.75f, 0), Vector3.one * 0.1f, 6, 4); k.Col(H("7FE6FF"), 1.4f); k.Cyl(new Vector3(0, 0.5f, 0), new Vector3(0, 0.58f, 0), 0.81f, 0.81f, 10, false); k.Pop();
        }

        // ------------------------------------------------------------ desert
        void DesertProp(Vector3 p, float off, int s)
        {
            float t = q.F;
            if (off < 2.6f) { if (t < 0.62f) Palm(p, q.R(0.75f, 1.15f)); else if (t < 0.85f) Bush(p, 0.3f, H("7FA24A")); else Tuft(p); return; }
            if (off > 7f && t < 0.14f) { Pyramid(p, q.R(1.6f, 2.6f)); return; }
            if (t < 0.22f) Rock(p, q.R(0.3f, 0.6f), H("C98F52"));
            else if (t < 0.34f) Obelisk(p, q.R(0.8f, 1.2f));
            else if (t < 0.52f) Ruin(p, q.R(0.7f, 1.1f));
            else if (t < 0.66f) Cactus(p, q.R(0.5f, 0.8f));
            else if (t < 0.76f) Tent(p, q.R(0.7f, 1f));
            else Tuft(p);
        }
        void Palm(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s); Vector3 a = Vector3.zero; float lean = q.R(0.1f, 0.4f);
            for (int i = 0; i < 4; i++) { Vector3 c = a + new Vector3(lean * 0.35f * (i * 0.5f + 0.3f), 0.45f, 0); k.Col(i % 2 == 0 ? H("9A6B3E") : H("87592F")); k.Cyl(a, c, 0.12f - i * 0.012f, 0.1f - i * 0.012f, 6, false); a = c; }
            for (int i = 0; i < 7; i++)
            {
                k.Push(a, Quaternion.Euler(0, i * 51.4f + 10, 0), Vector3.one); k.Col(i % 2 == 0 ? H("3FA45A") : H("5FBF5C"), 0, 0.15f);
                Vector3 m = new Vector3(0, 0.16f, 0.55f), e = new Vector3(0, -0.22f, 1.1f);
                k.Tri(Vector3.zero, new Vector3(-0.17f, 0.05f, 0.5f), m); k.Tri(Vector3.zero, m, new Vector3(0.17f, 0.05f, 0.5f)); k.Tri(new Vector3(-0.17f, 0.05f, 0.5f), e, m); k.Tri(m, e, new Vector3(0.17f, 0.05f, 0.5f)); k.Pop();
            }
            k.Col(H("B5652B")); k.Sphere(a + new Vector3(0.1f, -0.08f, 0), Vector3.one * 0.09f, 5, 3); k.Pop();
        }
        void Pyramid(Vector3 p, float s)
        {
            k.Push(p, 45 + q.R(-8, 8), s);
            for (int i = 0; i < 5; i++) { k.Col(i % 2 == 0 ? H("E8BE78") : H("D9A860"), 0, 0.05f); k.Taper(new Vector3(0, 0.15f + i * 0.3f, 0), new Vector3(2f - i * 0.4f, 0.3f, 2f - i * 0.4f), 0.9f, 0.9f); }
            k.Col(H("45F0FF"), 1.8f); k.Taper(new Vector3(0, 1.62f, 0), new Vector3(0.22f, 0.25f, 0.22f), 0.05f, 0.05f); k.Pop();
        }
        void Obelisk(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 90), s); k.Col(H("CFA36A")); k.Box(new Vector3(0, 0.1f, 0), new Vector3(0.7f, 0.25f, 0.7f)); k.Col(H("E3BC80")); k.Taper(new Vector3(0, 1.1f, 0), new Vector3(0.42f, 1.9f, 0.42f), 0.6f, 0.6f);
            k.Col(H("FFD04A"), 1.1f, 0.8f); k.Taper(new Vector3(0, 2.16f, 0), new Vector3(0.26f, 0.24f, 0.26f), 0.05f, 0.05f); k.Pop();
        }
        void Ruin(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 180), s);
            for (int i = 0; i < 3; i++) { float h = q.R(0.5f, 1.5f), x = (i - 1) * 0.75f; k.Col(H("E6C795")); k.Cyl(new Vector3(x, 0, 0), new Vector3(x, h, 0), 0.18f, 0.16f, 8); k.Col(H("D3AE74")); k.Box(new Vector3(x, h, 0), new Vector3(0.46f, 0.12f, 0.46f)); k.Box(new Vector3(x, 0.05f, 0), new Vector3(0.5f, 0.15f, 0.5f)); }
            k.Pop();
        }
        void Tent(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s); Color c = q.F < 0.5f ? H("D8434E") : H("3A7FC2");
            for (int i = 0; i < 8; i++) { float a0 = i * Mathf.PI / 4, a1 = (i + 1) * Mathf.PI / 4; k.Col(i % 2 == 0 ? c : H("FFF1D8")); k.Tri(new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.85f, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.85f, new Vector3(0, 1.05f, 0)); }
            k.Pop();
        }

        // ------------------------------------------------------------ volcano
        void VolcanoProp(Vector3 p, float off, int s)
        {
            float t = q.F;
            if (off > 6 && t < 0.13f) { Cone(p, q.R(1.3f, 2.1f)); return; }
            if (t < 0.40f) Basalt(p, q.R(0.7f, 1.3f));
            else if (t < 0.60f) Vent(p, q.R(0.5f, 0.9f));
            else if (t < 0.80f) Rock(p, q.R(0.3f, 0.7f), H("3B2F38"));
            else DeadTree(p, q.R(0.7f, 1.1f));
        }
        void Basalt(Vector3 p, float s)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 c = p + new Vector3((i % 3 - 1) * 0.36f + (i / 3) * 0.18f, 0, (i / 3) * 0.33f) * s; float h = s * q.R(0.4f, 1.9f);
                k.Col(Color.Lerp(H("37303C"), H("544651"), q.F), 0, 0.3f); k.Cyl(c - Vector3.up * 0.5f, c + Vector3.up * h, 0.2f * s, 0.2f * s, 6);
            }
        }
        void Vent(Vector3 p, float s)
        {
            k.Col(H("2B232B")); k.Cyl(p - Vector3.up * 0.2f, p + Vector3.up * 0.4f * s, 0.75f * s, 0.42f * s, 9, false);
            k.Col(H("FF7A22"), 2.0f); k.Cyl(p + Vector3.up * 0.28f * s, p + Vector3.up * 0.32f * s, 0.45f * s, 0.43f * s, 9);
        }
        void Cone(Vector3 p, float s)
        {
            k.Col(H("3A2B33")); k.Cyl(p - Vector3.up * 0.3f, p + Vector3.up * 1.0f * s, 1.5f * s, 0.8f * s, 10, false); k.Col(H("2A2028")); k.Cyl(p + Vector3.up * 1.0f * s, p + Vector3.up * 1.6f * s, 0.8f * s, 0.45f * s, 10, false);
            k.Col(H("FF8A2E"), 2.4f); k.Cyl(p + Vector3.up * 1.5f * s, p + Vector3.up * 1.53f * s, 0.47f * s, 0.45f * s, 10);
            for (int i = 0; i < 4; i++)
            {
                float a = q.R(0, 6.28f); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), t = new Vector3(-d.z, 0, d.x) * 0.09f * s;
                k.Col(H("FF5A18"), 1.7f); Vector3 u = p + d * 0.47f * s + Vector3.up * 1.6f * s, m = p + d * 0.83f * s + Vector3.up * 1.02f * s, w = p + d * 1.4f * s + Vector3.up * 0.0f * s, o = d * 0.04f + Vector3.up * 0.03f;
                k.Quad(m + o + t, u + o + t, u + o - t, m + o - t); k.Quad(w + o + t * 1.6f, m + o + t, m + o - t, w + o - t * 1.6f);
                k.Quad(m + o - t, u + o - t, u + o + t, m + o + t); k.Quad(w + o - t * 1.6f, m + o - t, m + o + t, w + o + t * 1.6f);
            }
        }
        void DeadTree(Vector3 p, float s)
        {
            k.Push(p, q.R(0, 360), s); k.Col(H("1E181E")); k.Cyl(Vector3.zero, new Vector3(0.1f, 0.9f, 0), 0.11f, 0.07f, 5);
            for (int i = 0; i < 4; i++) { float a = i * 90 + q.R(0, 60); Vector3 d = Quaternion.Euler(0, a, 0) * new Vector3(0.5f, 0.55f, 0); k.Cyl(new Vector3(0.08f, 0.5f + i * 0.12f, 0), new Vector3(0.08f, 0.5f + i * 0.12f, 0) + d, 0.05f, 0.015f, 4); }
            k.Col(H("FF7A2A"), 1.5f); k.Sphere(new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.05f, 0.12f), 6, 3); k.Pop();
        }

        // ------------------------------------------------------------ night port: ordered rows instead of random scatter
        void Port(int s, float z0, float len)
        {
            for (float lz = 2.5f; lz < len; lz += 5f)
            {
                float z = z0 + lz, e = s < 0 ? r.Left(z) : r.Right(z);
                Lamp(new Vector3(e + s * 0.45f, 0.24f, lz), s);
                if (q.P(0.5f)) { k.Col(H("FFD23F"), 0.5f); k.Cyl(new Vector3(e + s * 0.3f, 0.2f, lz + 1.6f), new Vector3(e + s * 0.3f, 0.5f, lz + 1.6f), 0.1f, 0.14f, 6); }
            }
            float at = q.R(0.5f, 2f);
            while (at < len - 5)
            {
                float t = q.F, z = z0 + at + 2.5f, e = 0;
                for (float w = -2; w <= 2; w += 1) { float x = s < 0 ? r.Left(z + w) : r.Right(z + w); e = w == -2 ? x : s < 0 ? Mathf.Min(e, x) : Mathf.Max(e, x); }
                float lz = at + 2.5f;
                if (t < 0.42f) { Containers(new Vector3(e + s * 3.1f, 0.24f, lz), s); at += 5f; }
                else if (t < 0.70f) { Warehouse(new Vector3(e + s * 3.6f, 0.24f, lz + 0.8f), s); at += 6.4f; }
                else if (t < 0.86f) { Crane(new Vector3(e + s * 1.9f, 0.24f, lz), s); at += 5f; }
                else { Tank(new Vector3(e + s * 3.0f, 0.24f, lz), s); at += 4.6f; }
            }
            // skyline further out
            for (int i = 0; i < 9; i++)
            {
                float lz = (i + q.F) / 9f * len, z = z0 + lz; float x = (s < 0 ? r.Left(z) : r.Right(z)) + s * q.R(8.5f, 13f);
                Tower(new Vector3(x, 0.3f, lz), q.R(1.6f, 2.6f), q.R(2.2f, 5.5f));
            }
        }
        void Lamp(Vector3 p, int s)
        {
            k.Col(H("5A678F"), 0, 0.4f); k.Cyl(p, p + Vector3.up * 1.15f, 0.045f, 0.035f, 5); k.Cyl(p + Vector3.up * 1.15f, p + new Vector3(-s * 0.35f, 1.25f, 0), 0.035f, 0.03f, 5);
            k.Col(H("FFE2A0"), 3.2f); k.Sphere(p + new Vector3(-s * 0.38f, 1.2f, 0), new Vector3(0.12f, 0.07f, 0.12f), 7, 4);
            // light pool: stepped rings that sink into the paving colour (one bright disc looked like a yellow stone)
            for (int i = 0; i < 4; i++) { float w = 0.14f + i * 0.2f; k.Col(Color.Lerp(H("59638A"), H("FFB648"), w), 0.05f + i * 0.13f); float y = 0.012f + i * 0.004f, rr = 0.62f - i * 0.14f; k.Cyl(p + new Vector3(s * 0.12f, y - 0.01f, 0), p + new Vector3(s * 0.12f, y, 0), rr, rr, 14); }
        }
        void Beacon(Vector3 p)
        {
            for (int i = 0; i < 4; i++) { k.Col(i % 2 == 0 ? H("E8EDF8") : H("E0364F"), 0.12f, 0.4f); k.Cyl(p + Vector3.up * i * 0.5f, p + Vector3.up * (i * 0.5f + 0.5f), 0.42f - i * 0.05f, 0.37f - i * 0.05f, 10); }
            k.Col(H("FFF2B8"), 3.2f); k.Cyl(p + Vector3.up * 2f, p + Vector3.up * 2.35f, 0.2f, 0.2f, 8); k.Col(H("2A3358")); k.Cyl(p + Vector3.up * 2.35f, p + Vector3.up * 2.6f, 0.28f, 0f, 8);
        }
        void Containers(Vector3 p, int s)
        {
            Color[] c = { H("D8463F"), H("2F8FD0"), H("E8A12F"), H("3AA876"), H("8455C9"), H("C9D2E4") };
            for (int i = 0; i < 3; i++)
            {
                int hgt = q.I(1, 4);
                for (int y = 0; y < hgt; y++)
                {
                    Vector3 o = p + new Vector3((i - 1) * 1.15f, 0.42f + y * 0.82f, q.R(-0.12f, 0.12f)); Color cc = c[q.I(0, c.Length)];
                    k.Col(cc, 0.10f, 0.3f); k.Box(o, new Vector3(1.0f, 0.8f, 3.1f)); k.Col(cc * 0.7f, 0.05f);
                    for (int j = 0; j < 5; j++) k.Box(o + new Vector3(0, 0.02f, -1.2f + j * 0.6f), new Vector3(1.03f, 0.8f, 0.1f));
                }
            }
        }
        void Warehouse(Vector3 p, int s)
        {
            k.Col(H("3D4775"), 0, 0.2f); k.Box(p + new Vector3(0, 0.75f, 0), new Vector3(3.4f, 1.5f, 4.6f));
            Color rf = q.F < 0.5f ? H("4B568C") : H("5A4A86");
            for (int i = 0; i < 3; i++) { float z = -1.55f + i * 1.55f; k.Col(rf, 0, 0.35f); k.Quad(p + new Vector3(-1.75f, 1.5f, z - 0.78f), p + new Vector3(-1.75f, 2.1f, z), p + new Vector3(1.75f, 2.1f, z), p + new Vector3(1.75f, 1.5f, z - 0.78f)); k.Quad(p + new Vector3(1.75f, 1.5f, z + 0.78f), p + new Vector3(1.75f, 2.1f, z), p + new Vector3(-1.75f, 2.1f, z), p + new Vector3(-1.75f, 1.5f, z + 0.78f)); }
            Color n = q.F < 0.4f ? H("FF3F9A") : q.F < 0.5f ? H("36E6FF") : H("FFB43A");
            k.Col(n, 2.4f); k.Box(p + new Vector3(-s * 1.74f, 1.2f, 0), new Vector3(0.06f, 0.12f, 3.6f)); k.Box(p + new Vector3(0, 1.42f, -2.33f), new Vector3(2.8f, 0.09f, 0.05f));
            k.Col(H("FFD98A"), 1.6f); for (int i = 0; i < 4; i++) if (q.P(0.75f)) k.Box(p + new Vector3(-s * 1.72f, 0.6f, -1.6f + i * 1.05f), new Vector3(0.05f, 0.35f, 0.5f));
        }
        void Crane(Vector3 p, int s)
        {
            Color y = q.F < 0.5f ? H("F0A02C") : H("E2503F"); k.Col(y, 0.12f, 0.3f);
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) k.Box(p + new Vector3(j * 0.75f, 1.5f, i * 0.85f), new Vector3(0.17f, 3f, 0.17f));
            k.Box(p + new Vector3(0, 3f, 0), new Vector3(1.8f, 0.25f, 1.95f)); k.Box(p + new Vector3(s * 0.6f, 3.3f, 0), new Vector3(4.6f, 0.22f, 0.4f)); k.Col(H("39426B")); k.Box(p + new Vector3(s * 1.6f, 3.6f, 0), new Vector3(1f, 0.6f, 0.9f));
            k.Col(H("FF4055"), 3f); k.Sphere(p + new Vector3(-s * 1.7f, 3.5f, 0), Vector3.one * 0.12f, 6, 4); k.Sphere(p + new Vector3(s * 2.8f, 3.5f, 0), Vector3.one * 0.12f, 6, 4);
            k.Col(H("CFE4FF"), 1.4f); k.Box(p + new Vector3(0, 2.7f, -0.99f), new Vector3(0.6f, 0.3f, 0.05f));
        }
        void Tank(Vector3 p, int s)
        {
            k.Col(H("6B78A8"), 0, 0.5f); k.Cyl(p, p + Vector3.up * 1.4f, 1.5f, 1.5f, 14); k.Col(H("8593C4"), 0, 0.5f); k.Cyl(p + Vector3.up * 1.4f, p + Vector3.up * 1.7f, 1.5f, 0.5f, 14);
            k.Col(H("36E6FF"), 2f); k.Cyl(p + Vector3.up * 1.05f, p + Vector3.up * 1.13f, 1.53f, 1.53f, 14, false);
        }
        void Tower(Vector3 p, float w, float h)
        {
            k.Col(Color.Lerp(H("222A55"), H("2F3366"), q.F), 0, 0.3f); k.Box(p + Vector3.up * h * 0.5f, new Vector3(w, h, w));
            Color c = q.F < 0.6f ? H("FFD58A") : H("8FE4FF");
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                if (q.P(0.5f)) { k.Col(c, 1.3f); k.Box(p + new Vector3((i - 1) * w * 0.28f, h + 0.01f, (j - 1) * w * 0.28f), new Vector3(w * 0.14f, 0.03f, w * 0.14f)); }
            for (float y = 0.6f; y < h; y += 0.7f) for (int i = -1; i <= 1; i++) if (q.P(0.55f)) { k.Col(c, 1.5f); k.Box(p + new Vector3(i * w * 0.28f, y, -w * 0.5f), new Vector3(w * 0.16f, 0.28f, 0.04f)); }
            if (q.P(0.35f)) { k.Col(H("FF4055"), 3f); k.Sphere(p + Vector3.up * (h + 0.25f), Vector3.one * 0.11f, 6, 4); }
        }
    }
}
