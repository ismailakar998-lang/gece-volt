using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    /// Builds banks, water and props of a level in chunks. All of it is generated before the level starts.
    public class Scenery
    {
        public const float CHUNK = 40f, ROW = 1.25f;
        readonly Biome b; readonly River r; readonly int seed;
        public readonly Transform Root;
        readonly List<Transform> arena = new List<Transform>();
        readonly List<GameObject> chunks = new List<GameObject>();
        float arenaStart;
        readonly Material lit, water;
        static readonly float[] Off = { 0f, 0.14f, 0.9f, 1.55f, 2.5f, 3.4f, 4.7f, 6.2f, 8.2f, 11f, 15f, 21f };

        static Color H(string h) { return MeshKit.Hex(h); }

        public Scenery(Biome biome, River river, int seed, Transform parent)
        {
            b = biome; r = river; this.seed = seed;
            Root = new GameObject("scenery").transform; Root.SetParent(parent, false);
            lit = Mats.Lit; water = Mats.Water(b);
            // arena part repeats every 4 chunks, so it is rounded to whole chunks
            arenaStart = Mathf.Ceil(r.Len / CHUNK) * CHUNK;
            for (float z = -CHUNK; z < arenaStart + CHUNK * 4 - 0.1f; z += CHUNK)
            {
                var g = BuildChunk(z);
                if (z >= arenaStart - 0.1f) arena.Add(g.transform); else chunks.Add(g);
            }
        }

        public void Tick(float camZ)
        {
            foreach (var g in chunks)
            {
                float z = g.transform.localPosition.z;
                bool on = z + CHUNK > camZ - 6 && z < camZ + 72;
                if (g.activeSelf != on) g.SetActive(on);
            }
            foreach (var t in arena)
            {
                Vector3 p = t.localPosition;
                while (p.z + CHUNK < camZ - 6) p.z += CHUNK * 4;
                t.localPosition = p;
                bool on = p.z < camZ + 72;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            }
        }

        // ------------------------------------------------------------ terrain
        /// Height of the bank for column j at row z on side s
        float Hgt(int j, float z, int s)
        {
            if (j == 0) return -2.6f;
            float n = Rng.N1(z * 0.16f + j * 3.1f, seed + 50 + s * 7 + j);
            float n2 = Rng.N1(z * 0.45f, seed + 80 + s * 5 + j);
            float big = Rng.N1(z * 0.045f + j * 0.35f, seed + 90 + s);
            switch (b.index)
            {
                case 0:
                {
                    float[] h = { 0, 0.45f, 0.7f, 1.7f, 1.9f, 3.0f, 3.2f, 4.5f, 4.8f, 6.0f, 6.4f, 8f };
                    return h[j] * (0.72f + 0.56f * big) + (n2 - 0.5f) * 0.35f;
                }
                case 1:
                {
                    float[] h = { 0, 0.35f, 0.5f, 0.7f, 0.9f, 1.3f, 1.7f, 2.4f, 3.2f, 4.2f, 5.5f, 7f };
                    return h[j] * (0.6f + 0.8f * big) + (n - 0.5f) * (0.15f + j * 0.09f);
                }
                case 2:
                {
                    float[] h = { 0, 0.15f, 0.25f, 0.35f, 0.6f, 0.9f, 1.0f, 1.3f, 2.1f, 2.4f, 3f, 4f };
                    return h[j] * (0.6f + 0.9f * n) + (n2 - 0.5f) * 0.12f;
                }
                case 3:
                {
                    float[] h = { 0, 0.6f, 1.0f, 0.85f, 1.9f, 1.5f, 3.0f, 2.6f, 4.2f, 5f, 6f, 8f };
                    return h[j] * (0.5f + 0.9f * n) + (n2 - 0.5f) * 0.8f;
                }
                default: return j == 1 ? 0.22f : j < 9 ? 0.24f : 0.5f;
            }
        }

        float OffAt(int j, float z, int s)
        {
            if (j < 2 || b.index == 4) return Off[j];
            float w = b.index == 0 ? 0.55f : 0.35f;
            return Off[j] * (1 - w * 0.5f + w * Rng.N1(z * 0.13f + (j / 2) * 4.7f, seed + 60 + s * 3 + (j / 2)));
        }

        public float Ground(int s, float off, float z)
        {
            for (int j = 1; j < Off.Length - 1; j++)
            {
                float a = OffAt(j, z, s), c = OffAt(j + 1, z, s);
                if (off < c || j == Off.Length - 2)
                    return Mathf.Lerp(Hgt(j, z, s), Hgt(j + 1, z, s), Mathf.InverseLerp(a, c, off));
            }
            return 0;
        }

        Color FaceColor(Vector3 c, Vector3 n, float off, int h)
        {
            float v = (Rng.Hash(h) - 0.5f) * 0.09f;
            Color col;
            switch (b.index)
            {
                case 0:
                {
                    // horizontal strata
                    float t = Mathf.Repeat(c.y * 0.62f + Rng.N1(c.z * 0.05f, seed) * 0.8f, 1f);
                    Color[] st = { H("B4472F"), H("D9703D"), H("8E3340"), H("E89455"), H("A83C36") };
                    float q = t * st.Length; int i = Mathf.FloorToInt(q) % st.Length;
                    col = st[i];
                    if (n.y > 0.8f) col = Color.Lerp(col, off < 1.2f ? H("E8A565") : H("C96A45"), 0.88f);
                    if (c.y < -0.6f) col = H("6E2F3A");
                    break;
                }
                case 1:
                    col = n.y > 0.72f ? Color.Lerp(H("F4FAFF"), H("CFE2F8"), Rng.N2(c.x * 0.3f, c.z * 0.3f, 4)) : H("7FB2E5");
                    if (n.y < 0.45f) col = c.y < -0.4f ? H("3E86C9") : H("8FD2F2");
                    break;
                case 2:
                {
                    float d = Rng.N2(c.x * 0.22f, c.z * 0.22f, 8);
                    col = Color.Lerp(H("E2B484"), H("C8925F"), d);
                    if (off > 7f) col = Color.Lerp(col, H("B27A55"), 0.55f);
                    if (off < 1.4f) col = Color.Lerp(H("7F9C58"), H("58804A"), d);     // green strip next to the water
                    if (off > 1.4f && off < 2.4f) col = Color.Lerp(col, H("CCA878"), 0.5f);
                    if (n.y < 0.45f) col = H("8A5E42");
                    break;
                }
                case 3:
                {
                    float d = Rng.N2(c.x * 0.35f, c.z * 0.35f, 12);
                    col = Color.Lerp(H("2C2530"), H("463A44"), d);
                    if (n.y < 0.5f) col = H("3A2A30");
                    if (n.y > 0.85f) col = Color.Lerp(col, H("5E4C50"), 0.6f);
                    break;
                }
                default:
                    col = n.y > 0.5f ? (off < 1.0f ? H("59638A") : H("2E3558")) : H("3B4468");
                    break;
            }
            return new Color(Mathf.Clamp01(col.r * (1 + v)), Mathf.Clamp01(col.g * (1 + v)), Mathf.Clamp01(col.b * (1 + v)));
        }

        void Face(MeshKit k, Vector3 a, Vector3 c, Vector3 d, float off, int h)
        {
            Vector3 n = Vector3.Cross(c - a, d - a).normalized;
            Vector3 m = (a + c + d) / 3f;
            float em = 0;
            Color col = FaceColor(m, n, off, h);
            // hot seams low on the volcanic banks
            if (b.index == 3 && n.y < 0.55f && m.y < 0.15f) { col = H("FF5A1A"); em = 0.85f; }
            k.Col(col, em, b.index == 1 ? 0.45f : b.index == 4 ? 0.3f : 0.05f);
            k.Tri(a, c, d);
        }

        GameObject BuildChunk(float z0)
        {
            var g = new GameObject("chunk" + z0);
            g.transform.SetParent(Root, false); g.transform.localPosition = new Vector3(0, 0, z0);
            var k = new MeshKit();
            int rows = Mathf.RoundToInt(CHUNK / ROW), cols = Off.Length;
            bool inArena = z0 >= arenaStart - 0.1f;
            for (int s = -1; s <= 1; s += 2)
            {
                var prev = new Vector3[cols]; var cur = new Vector3[cols];
                for (int i = 0; i <= rows; i++)
                {
                    float lz = i * ROW, z = z0 + lz;
                    float nz = inArena ? arenaStart + Mathf.Repeat(z - arenaStart, CHUNK * 4) : z;  // periodic noise
                    float x = s < 0 ? r.Left(z) : r.Right(z);
                    for (int j = 0; j < cols; j++)
                        cur[j] = new Vector3(x + s * OffAt(j, nz, s), Hgt(j, nz, s), lz);
                    if (i > 0)
                        for (int j = 0; j < cols - 1; j++)
                        {
                            Vector3 a = prev[j], c = cur[j], d = cur[j + 1], e = prev[j + 1];
                            float off = (Off[j] + Off[j + 1]) * 0.5f; int h = i * 131 + j * 17 + (int)z0 + s;
                            bool alt = ((i + j) & 1) == 0;
                            if (s > 0) { if (alt) { Face(k, a, c, d, off, h); Face(k, a, d, e, off, h + 1); } else { Face(k, a, c, e, off, h); Face(k, c, d, e, off, h + 1); } }
                            else { if (alt) { Face(k, d, c, a, off, h); Face(k, e, d, a, off, h + 1); } else { Face(k, e, c, a, off, h); Face(k, e, d, c, off, h + 1); } }
                        }
                    var t = prev; prev = cur; cur = t;
                }
            }
            foreach (var isl in r.Islands) if (isl.z >= z0 && isl.z < z0 + CHUNK) IslandMesh(k, isl, z0);
            new Props(b, r, this, seed).Fill(k, z0, CHUNK, inArena ? arenaStart : -1);
            Add(g, "land", k.Build("land"), lit, true);
            Add(g, "water", WaterMesh(z0), water, false);
            return g;
        }

        static void Add(GameObject g, string name, Mesh m, Material mat, bool cast)
        {
            var c = new GameObject(name); c.transform.SetParent(g.transform, false);
            c.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = cast ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void IslandMesh(MeshKit k, Island s, float z0)
        {
            int seg = b.index == 4 ? 8 : 24;
            float[] rr = { 1f, 0.97f, 0.72f, 0.4f, 0f };
            float peak = b.index == 0 ? 2.6f : b.index == 1 ? 1.1f : b.index == 2 ? 0.6f : b.index == 3 ? 2.0f : 0.25f;
            float[] hh = { -2.6f, b.index == 4 ? 0.22f : 0.35f, 0.35f + peak * 0.45f, 0.35f + peak * 0.9f, 0.35f + peak };
            if (b.index == 4) hh = new[] { -2.6f, 0.22f, 0.24f, 0.24f, 0.24f };
            var ring = new Vector3[rr.Length][];
            for (int j = 0; j < rr.Length; j++)
            {
                ring[j] = new Vector3[seg];
                for (int i = 0; i < seg; i++)
                {
                    float a = (i + (seg == 8 ? 0.5f : 0)) * Mathf.PI * 2 / seg; if (seg > 8) a += 0.36f * Mathf.Sin(2 * a);      // more points at the ends, otherwise the island is a pointed canoe
                    float q = 1 + (j == 0 || seg == 8 ? 0 : (Rng.Hash(s.seed + i * 13 + (j > 1 ? j * 7 : 0)) - 0.5f) * 0.12f);
                    if (j == 1) q = Mathf.Min(q, 1.02f);
                    ring[j][i] = new Vector3(s.x + Mathf.Cos(a) * s.rx * rr[j] * q, hh[j] + (j > 1 && j < 4 && seg > 8 ? (Rng.Hash(s.seed + i * 31 + j) - 0.5f) * peak * 0.35f : 0), s.z - z0 + Mathf.Sin(a) * s.rz * rr[j] * q);
                }
            }
            for (int j = 0; j < rr.Length - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int n = (i + 1) % seg;
                    Vector3 a = ring[j][n], c = ring[j + 1][n], d = ring[j + 1][i], e = ring[j][i];
                    // clockwise seen from outside
                    float of = 1f + j * (b.index == 2 ? 0.36f : 1f); Face(k, a, e, d, of, s.seed + i + j * 40); Face(k, a, d, c, of, s.seed + i + j * 40 + 9);
                }
            new Props(b, r, this, seed).OnIsland(k, s, z0, hh[4]);
        }

        Mesh WaterMesh(float z0)
        {
            const int cx = 26, cz = 36;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>(); var tg = new List<Vector4>();
            for (int i = 0; i <= cz; i++)
            {
                float lz = i * CHUNK / cz, z = z0 + lz;
                float a = r.Left(z) - 0.6f, c = r.Right(z) + 0.6f;
                for (int j = 0; j <= cx; j++)
                {
                    float x = Mathf.Lerp(a, c, j / (float)cx);
                    v.Add(new Vector3(x, River.WATER, lz)); uv.Add(new Vector2(r.SD(x, z), j / (float)cx * 2 - 1)); n.Add(Vector3.up); tg.Add(new Vector4(1, 0, 0, -1));
                }
            }
            for (int i = 0; i < cz; i++)
                for (int j = 0; j < cx; j++)
                {
                    int a = i * (cx + 1) + j, d = a + cx + 1;
                    t.Add(a); t.Add(d); t.Add(d + 1); t.Add(a); t.Add(d + 1); t.Add(a + 1);
                }
            var m = new Mesh { name = "water" };
            m.SetVertices(v); m.SetNormals(n); m.SetTangents(tg); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        public void Dispose()
        {
            foreach (var f in Root.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(f.sharedMesh);
            Object.Destroy(Root.gameObject);
        }
    }
}
