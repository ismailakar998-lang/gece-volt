using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public class Island { public float x, z, rx, rz; public int seed; }

    /// The course of the river: two bank curves sampled every half unit, plus islands.
    public class River
    {
        public const float WATER = -1.6f, ARENA_HALF = 8.0f, STEP = 0.5f;
        public readonly float Len;
        public readonly List<Island> Islands = new List<Island>();
        public readonly List<float> Narrow = new List<float>();
        readonly float[] l, r;
        readonly int n;

        public River(Biome b, int seed)
        {
            Len = b.length;
            n = Mathf.CeilToInt((Len + 80) / STEP) + 2;
            l = new float[n]; r = new float[n];
            var rng = new Rng(seed * 31 + b.index * 977 + 5);
            // narrow passages, spread out over the course
            for (int i = 0; i < b.narrows; i++)
                Narrow.Add(Mathf.Lerp(0.2f, 0.9f, (i + rng.R(0.25f, 0.75f)) / b.narrows) * Len);
            float p1 = rng.R(0, 6.28f), p2 = rng.R(0, 6.28f);
            for (int i = 0; i < n; i++)
            {
                float z = i * STEP;
                float env = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(30, 90, z)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Len - 70, Len - 15, z));
                float c = (Mathf.Sin(z * 0.047f + p1) * 0.65f + Mathf.Sin(z * 0.021f + p2) * 0.6f) * b.curve;
                c += (Rng.N1(z * 0.05f, seed + 3) - 0.5f) * b.curve * 1.1f;
                float h = b.half + (Rng.N1(z * 0.035f, seed + 9) - 0.45f) * 1.3f;
                foreach (float nz in Narrow)
                {
                    float d = Mathf.Abs(z - nz);
                    float k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(9, 24, d));
                    h = Mathf.Lerp(h, b.minHalf, k);
                }
                float jl = (Rng.N1(z * 0.21f, seed + 21) - 0.5f) * 1.1f + (Rng.N1(z * 0.63f, seed + 22) - 0.5f) * 0.45f;
                float jr = (Rng.N1(z * 0.21f, seed + 23) - 0.5f) * 1.1f + (Rng.N1(z * 0.63f, seed + 24) - 0.5f) * 0.45f;
                if (b.city > 0) { jl = jr = 0; }
                h = Mathf.Max(h, b.minHalf);
                float L = c * env - h + jl, R = c * env + h + jr;
                // boss arena: wide and straight
                float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Len - 45, Len - 8, z));
                l[i] = Mathf.Lerp(L, -ARENA_HALF, a); r[i] = Mathf.Lerp(R, ARENA_HALF, a);
            }
            if (b.city > 0) { Quay(l, 1); Quay(r, 1); }
            // islands where the river is wide enough to leave a passage on both sides
            float gap = (Len - 200) / Mathf.Max(1, b.islands);
            for (int i = 0; i < b.islands; i++)
            {
                for (int t = 0; t < 30; t++)
                {
                    float z = 130 + gap * i + rng.R(0, gap * 0.8f);
                    if (z > Len - 90) continue;
                    var isl = new Island { z = z, rx = rng.R(1.0f, 1.55f), rz = rng.R(3.4f, 6.5f), seed = rng.I(0, 9999) };
                    bool ok = true;
                    foreach (float nz in Narrow) if (Mathf.Abs(nz - z) < 30) ok = false;
                    foreach (var o in Islands) if (Mathf.Abs(o.z - z) < 34) ok = false;
                    float minSpan = 99, cx = 0; int cnt = 0;
                    for (float q = -isl.rz; q <= isl.rz; q += 1) { minSpan = Mathf.Min(minSpan, Right(z + q) - Left(z + q)); cx += (Right(z + q) + Left(z + q)) * 0.5f; cnt++; }
                    if (!ok || minSpan < isl.rx * 2 + 6.6f) continue;
                    float slack = minSpan * 0.5f - isl.rx - 3.0f;
                    isl.x = cx / cnt + rng.R(-1, 1) * Mathf.Max(0, slack);
                    Islands.Add(isl);
                    break;
                }
            }
        }

        // port quays: straight walls with 45 degree corners
        void Quay(float[] a, float q)
        {
            float cur = Mathf.Round(a[0] / q) * q;
            for (int i = 0; i < n; i++)
            {
                float want = Mathf.Round(a[Mathf.Min(n - 1, i + 6)] / q) * q;
                if (i % 12 == 0) held = want;
                cur = Mathf.MoveTowards(cur, held, STEP * 0.8f);
                a[i] = cur;
            }
        }
        float held;

        float Sample(float[] a, float z)
        {
            float f = Mathf.Clamp(z / STEP, 0, n - 1.001f);
            int i = (int)f;
            return Mathf.Lerp(a[i], a[Mathf.Min(i + 1, n - 1)], f - i);
        }
        public float Left(float z) { return z > Len ? -ARENA_HALF : Sample(l, z); }
        public float Right(float z) { return z > Len ? ARENA_HALF : Sample(r, z); }
        public float Center(float z) { return (Left(z) + Right(z)) * 0.5f; }
        public float Half(float z) { return (Right(z) - Left(z)) * 0.5f; }

        /// Distance to the nearest bank or island, positive over water.
        public float SD(float x, float z)
        {
            float d = Mathf.Min(x - Left(z), Right(z) - x);
            for (int i = 0; i < Islands.Count; i++)
            {
                var s = Islands[i];
                if (Mathf.Abs(z - s.z) > s.rz + 6) continue;
                float ux = (x - s.x) / s.rx, uz = (z - s.z) / s.rz;
                float m = Mathf.Sqrt(ux * ux + uz * uz);
                // first order distance estimate for an ellipse
                float gx = ux / s.rx, gz = uz / s.rz;
                float g = Mathf.Sqrt(gx * gx + gz * gz) / Mathf.Max(m, 1e-4f);
                d = Mathf.Min(d, m < 1e-3f ? -s.rx : (m - 1) / Mathf.Max(g, 1e-3f));
            }
            return d;
        }

        /// A free x position near the wanted one that keeps the given clearance.
        public float FreeX(float x, float z, float clear)
        {
            float lo = Left(z) + clear, hi = Right(z) - clear;
            if (lo > hi) return Center(z);
            x = Mathf.Clamp(x, lo, hi);
            foreach (var s in Islands)
            {
                if (Mathf.Abs(z - s.z) > s.rz + clear) continue;
                float rx = s.rx + clear;
                if (Mathf.Abs(x - s.x) >= rx) continue;
                float a = s.x - rx, b = s.x + rx;
                bool okA = a >= lo, okB = b <= hi;
                if (okA && (!okB || x < s.x)) x = a; else if (okB) x = b;
            }
            return x;
        }
    }
}
