using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeceVolt
{
    /// Builds flat shaded low-poly meshes from code. Colour goes to vertex colour (sRGB),
    /// uv.x = emission strength, uv.y = gloss.
    public class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>(4096);
        public readonly List<Vector3> N = new List<Vector3>(4096);
        public readonly List<Color32> C = new List<Color32>(4096);
        public readonly List<Vector2> U = new List<Vector2>(4096);
        public readonly List<int> T = new List<int>(6144);

        public Matrix4x4 M = Matrix4x4.identity;
        Color32 col = new Color32(255, 255, 255, 255);
        Vector2 uv;
        bool flip;
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

        public MeshKit Col(Color c, float emission = 0f, float gloss = 0.25f)
        {
            col = c; uv = new Vector2(emission, gloss); return this;
        }

        public void Push(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            stack.Push(M); M = M * Matrix4x4.TRS(pos, rot, scale); flip = M.determinant < 0;
        }
        public void Push(Vector3 pos) { Push(pos, Quaternion.identity, Vector3.one); }
        public void Push(Vector3 pos, float yaw, float scale) { Push(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale); }
        public void Pop() { M = stack.Pop(); flip = M.determinant < 0; }

        /// Runs the action twice, the second time mirrored on X.
        public void Mirror(Action a)
        {
            a();
            Push(Vector3.zero, Quaternion.identity, new Vector3(-1, 1, 1));
            a();
            Pop();
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c);
            if (flip) { var t = b; b = c; c = t; }
            Vector3 n = Vector3.Cross(b - a, c - a);
            float l = n.magnitude;
            if (l < 1e-8f) return;
            n /= l;
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            N.Add(n); N.Add(n); N.Add(n);
            C.Add(col); C.Add(col); C.Add(col);
            U.Add(uv); U.Add(uv); U.Add(uv);
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }
        /// a b c d clockwise seen from the front
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        public void Box(Vector3 c, Vector3 s) { Taper(c, s, 1f, 1f); }

        /// Box whose top face is scaled by tx,tz
        public void Taper(Vector3 c, Vector3 s, float tx, float tz)
        {
            Vector3 h = s * 0.5f;
            Vector3 a = c + new Vector3(-h.x, -h.y, -h.z), b = c + new Vector3(h.x, -h.y, -h.z);
            Vector3 d = c + new Vector3(-h.x, -h.y, h.z), e = c + new Vector3(h.x, -h.y, h.z);
            Vector3 a2 = c + new Vector3(-h.x * tx, h.y, -h.z * tz), b2 = c + new Vector3(h.x * tx, h.y, -h.z * tz);
            Vector3 d2 = c + new Vector3(-h.x * tx, h.y, h.z * tz), e2 = c + new Vector3(h.x * tx, h.y, h.z * tz);
            Quad(a2, d2, e2, b2);         // top
            Quad(a, b, e, d);             // bottom
            Quad(a, a2, b2, b);           // front (-z)
            Quad(e, e2, d2, d);           // back
            Quad(d, d2, a2, a);           // left
            Quad(b, b2, e2, e);           // right
        }

        public void Cyl(Vector3 p0, Vector3 p1, float r0, float r1, int sides = 8, bool caps = true)
        {
            Vector3 ax = (p1 - p0).normalized;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 w = Vector3.Cross(ax, u);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1);
                Quad(p0 + d1 * r0, p1 + d1 * r1, p1 + d0 * r1, p0 + d0 * r0);
                if (caps)
                {
                    if (r1 > 0.001f) Tri(p1, p1 + d0 * r1, p1 + d1 * r1);
                    if (r0 > 0.001f) Tri(p0, p0 + d1 * r0, p0 + d0 * r0);
                }
            }
        }

        /// Fuselage: sections along z. Each section x=halfWidth y=halfHeight z=position, w=vertical offset
        public void Loft(Vector4[] s, int sides = 8, float square = 0f, float phase = 0.5f)
        {
            Vector3[] prev = null;
            for (int k = 0; k < s.Length; k++)
            {
                var ring = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + phase) * Mathf.PI * 2 / sides;
                    float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                    float m = Mathf.Lerp(1f, 1f / Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy)), square);
                    ring[i] = new Vector3(cx * m * s[k].x, cy * m * s[k].y + s[k].w, s[k].z);
                }
                if (prev != null)
                    for (int i = 0; i < sides; i++)
                    {
                        int j = (i + 1) % sides;
                        if (s[k].z > s[k - 1].z) Quad(prev[j], ring[j], ring[i], prev[i]);
                        else Quad(prev[i], ring[i], ring[j], prev[j]);
                    }
                if (k == 0 || k == s.Length - 1)
                {
                    Vector3 c = new Vector3(0, s[k].w, s[k].z);
                    bool front = (k == 0) == (s[s.Length - 1].z > s[0].z); // facing -z
                    for (int i = 0; i < sides; i++)
                    {
                        int j = (i + 1) % sides;
                        if (front) Tri(c, ring[j], ring[i]); else Tri(c, ring[i], ring[j]);
                    }
                }
                prev = ring;
            }
        }

        /// Wing panel between root (x0) and tip (x1). z values are leading/trailing edges.
        public void Wing(float x0, float lead0, float trail0, float y0, float x1, float lead1, float trail1, float y1, float th0, float th1)
        {
            Vector3 a = new Vector3(x0, y0, lead0), b = new Vector3(x0, y0, trail0);
            Vector3 c = new Vector3(x1, y1, trail1), d = new Vector3(x1, y1, lead1);
            float m0 = Mathf.Lerp(lead0, trail0, 0.35f), m1 = Mathf.Lerp(lead1, trail1, 0.35f);
            Vector3 mt0 = new Vector3(x0, y0 + th0 * 0.5f, m0), mt1 = new Vector3(x1, y1 + th1 * 0.5f, m1);
            Vector3 mb0 = new Vector3(x0, y0 - th0 * 0.5f, m0), mb1 = new Vector3(x1, y1 - th1 * 0.5f, m1);
            Quad(mt0, a, d, mt1);
            Quad(b, mt0, mt1, c);
            Quad(mb1, d, a, mb0);
            Quad(c, mb1, mb0, b);
            Tri(mt1, d, mb1); Tri(mt1, mb1, c);
        }

        /// Vertical polygon prism. Points are x,z in clockwise order seen from above.
        public void Prism(Vector2[] p, float y0, float y1, float topScale = 1f)
        {
            Vector2 c = Vector2.zero;
            foreach (var q in p) c += q;
            c /= p.Length;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Length];
                Vector2 at = c + (a - c) * topScale, bt = c + (b - c) * topScale;
                Vector3 a0 = new Vector3(a.x, y0, a.y), b0 = new Vector3(b.x, y0, b.y);
                Vector3 a1 = new Vector3(at.x, y1, at.y), b1 = new Vector3(bt.x, y1, bt.y);
                Quad(b0, b1, a1, a0);
                Tri(new Vector3(c.x, y1, c.y), a1, b1);
            }
        }

        public void Sphere(Vector3 c, Vector3 r, int seg = 10, int rings = 6, float y0 = -90, float y1 = 90)
        {
            for (int j = 0; j < rings; j++)
            {
                float t0 = Mathf.Lerp(y0, y1, j / (float)rings) * Mathf.Deg2Rad, t1 = Mathf.Lerp(y0, y1, (j + 1f) / rings) * Mathf.Deg2Rad;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                    Quad(P(c, r, a1, t0), P(c, r, a1, t1), P(c, r, a0, t1), P(c, r, a0, t0));
                }
            }
        }
        static Vector3 P(Vector3 c, Vector3 r, float a, float t)
        {
            // clockwise in unity's left handed space
            return c + new Vector3(Mathf.Sin(a) * Mathf.Cos(t) * r.x, Mathf.Sin(t) * r.y, Mathf.Cos(a) * Mathf.Cos(t) * r.z);
        }

        public void Ring(Vector3 c, float r, float tube, int seg = 20, int sides = 6, float arc0 = 0, float arc1 = 360)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.Lerp(arc0, arc1, i / (float)seg) * Mathf.Deg2Rad, a1 = Mathf.Lerp(arc0, arc1, (i + 1f) / seg) * Mathf.Deg2Rad;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                for (int k = 0; k < sides; k++)
                {
                    float b0 = k * Mathf.PI * 2 / sides, b1 = (k + 1) * Mathf.PI * 2 / sides;
                    Vector3 q00 = c + d0 * (r + Mathf.Cos(b0) * tube) + Vector3.up * Mathf.Sin(b0) * tube;
                    Vector3 q01 = c + d0 * (r + Mathf.Cos(b1) * tube) + Vector3.up * Mathf.Sin(b1) * tube;
                    Vector3 q10 = c + d1 * (r + Mathf.Cos(b0) * tube) + Vector3.up * Mathf.Sin(b0) * tube;
                    Vector3 q11 = c + d1 * (r + Mathf.Cos(b1) * tube) + Vector3.up * Mathf.Sin(b1) * tube;
                    Quad(q00, q01, q11, q10);
                }
            }
        }

        /// Irregular boulder
        public void Rock(Vector3 c, Vector3 r, int seed, int seg = 7, int rings = 4, float rough = 0.28f)
        {
            Func<int, int, Vector3> p = (i, j) =>
            {
                float t = Mathf.Lerp(-90, 90, j / (float)rings) * Mathf.Deg2Rad;
                float a = (i % seg) * Mathf.PI * 2 / seg + j * 0.35f;
                int h = (j == 0 || j == rings) ? j * 31 : (i % seg) * 17 + j * 131;
                float k = 1f + (Rng.Hash(h + seed * 977) - 0.5f) * 2f * rough;
                return c + new Vector3(Mathf.Sin(a) * Mathf.Cos(t) * r.x, Mathf.Sin(t) * r.y, Mathf.Cos(a) * Mathf.Cos(t) * r.z) * k;
            };
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    Vector3 a = p(i + 1, j), b = p(i + 1, j + 1), d = p(i, j + 1), e = p(i, j);
                    Tri(a, b, d); Tri(a, d, e);
                }
        }

        public Mesh Build(string name = "kit")
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U);
            m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Color Hex(string h)
        {
            Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c;
        }
    }

    public class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)(seed * 747796405 + 12345) | 1u; Next(); Next(); }
        uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F { get { return (Next() & 0xFFFFFF) / 16777216f; } }
        public float R(float a, float b) { return a + (b - a) * F; }
        public int I(int a, int bExclusive) { return a + (int)(F * (bExclusive - a)); }
        public bool P(float p) { return F < p; }
        public float Sign { get { return F < 0.5f ? -1f : 1f; } }

        public static float Hash(int n)
        {
            unchecked
            {
                uint x = (uint)n * 374761393u + 668265263u;
                x = (x ^ (x >> 13)) * 1274126177u;
                x ^= x >> 16;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }
        /// smooth 1D noise 0..1
        public static float N1(float x, int seed)
        {
            int i = Mathf.FloorToInt(x); float f = x - i; f = f * f * (3 - 2 * f);
            return Mathf.Lerp(Hash(i + seed * 7919), Hash(i + 1 + seed * 7919), f);
        }
        public static float N2(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
            int s = seed * 7919;
            return Mathf.Lerp(
                Mathf.Lerp(Hash(i + j * 5701 + s), Hash(i + 1 + j * 5701 + s), f),
                Mathf.Lerp(Hash(i + (j + 1) * 5701 + s), Hash(i + 1 + (j + 1) * 5701 + s), f), g);
        }
    }

    public static class Ease
    {
        public static float OutBack(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.70158f * t * t * t + 1.70158f * t * t; }
        public static float OutCubic(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// frame rate independent smoothing factor
        public static float K(float rate, float dt) { return 1f - Mathf.Exp(-rate * dt); }
    }
}
