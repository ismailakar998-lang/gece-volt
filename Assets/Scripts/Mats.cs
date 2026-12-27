using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public static class Mats
    {
        public static Material Lit, Glow, Flat, Smoke, Strip, RingM, ZoneRect, ZoneCircle, Beam, Blob, Line;
        public static Texture2D Soft, Noise, BeamTex, SmokeTex, StarTex;
        static readonly Dictionary<int, Material> waters = new Dictionary<int, Material>();
        public static Mesh Quad;
        public static MaterialPropertyBlock PB;

        static Material New(string shader)
        {
            var s = Shader.Find(shader);
            if (s == null) { Debug.LogError("shader missing: " + shader); s = Shader.Find("Hidden/InternalErrorShader"); }
            return new Material(s) { name = shader };
        }

        public static void Init()
        {
            PB = new MaterialPropertyBlock();
            Quad = Models.QuadXZ();
            Soft = Radial(128, d => { float a = Mathf.Clamp01(1 - d); return a * a * (0.6f + 0.4f * a); });
            StarTex = Radial(64, d => Mathf.Pow(Mathf.Clamp01(1 - d), 0.5f) > 0.45f ? 1 : Mathf.Clamp01(1 - d));
            BeamTex = MakeBeam();
            Noise = MakeNoise(256);
            SmokeTex = MakeSmoke(128);
            Lit = New("GV/Lit"); Lit.enableInstancing = true;
            Glow = New("GV/Glow"); Glow.mainTexture = Soft;
            Beam = New("GV/Glow"); Beam.mainTexture = BeamTex; Beam.SetFloat("_Boost", 2.2f);
            Line = New("GV/Glow"); Line.mainTexture = BeamTex; Line.SetFloat("_Boost", 2.6f);
            Strip = New("GV/Glow"); Strip.SetFloat("_Mode", 1); Strip.SetFloat("_Boost", 1.7f);
            RingM = New("GV/Glow"); RingM.SetFloat("_Mode", 2); RingM.SetFloat("_Boost", 1.6f);
            Smoke = New("GV/Alpha"); Smoke.mainTexture = SmokeTex;
            Blob = New("GV/Alpha"); Blob.mainTexture = Soft;
            Flat = New("GV/Alpha"); Flat.SetFloat("_Mode", 0); Flat.mainTexture = Texture2D.whiteTexture;
            ZoneRect = New("GV/Alpha"); ZoneRect.SetFloat("_Mode", 1);
            ZoneCircle = New("GV/Alpha"); ZoneCircle.SetFloat("_Mode", 2);
            SdfText.Mat = New("GV/UIFont"); Panel.Mat = New("GV/UIPanel");
        }

        public static Material Water(Biome b)
        {
            Material m;
            if (waters.TryGetValue(b.index, out m)) return m;
            m = New("GV/Water");
            m.SetColor("_Shallow", b.shallow); m.SetColor("_Deep", b.deep); m.SetColor("_Foam", b.foam); m.SetColor("_Sky", b.waterSky); m.SetColor("_Glint", b.glint);
            m.SetFloat("_Flow", b.flow); m.SetFloat("_FoamW", b.foamW); m.SetFloat("_Lava", b.lava); m.SetFloat("_City", b.city);
            m.SetTexture("_NoiseTex", Noise);
            waters[b.index] = m;
            return m;
        }

        /// Sun, ambient light, fog and colour grading of a biome.
        public static void Apply(Biome b, Light sun, PostFX post)
        {
            sun.color = b.sun; sun.intensity = b.sunI; sun.transform.rotation = Quaternion.LookRotation(b.sunDir);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = b.sky; RenderSettings.ambientEquatorColor = b.equator; RenderSettings.ambientGroundColor = b.ground;
            Color f = b.fog; f.a = b.fogAmt;
            Shader.SetGlobalColor("_GVFog", f.linear);
            Shader.SetGlobalVector("_GVFogRange", new Vector4(b.fogNear, b.fogFar, 0, 0));
            Shader.SetGlobalColor("_GVRim", b.rim.linear);
            Shader.SetGlobalVector("_GVLightning", Vector4.zero);
            post.SetLook(b);
        }

        static Texture2D Radial(int n, System.Func<float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp };
            var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float d = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1).magnitude;
                    p[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(d)) * 255));
                }
            t.SetPixels32(p); t.Apply(true, true); return t;
        }

        static Texture2D MakeBeam()
        {
            // across = u. White hot core, coloured falloff
            var t = new Texture2D(64, 4, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Abs((x + 0.5f) / 32f - 1); float a = Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f), core = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.16f, 0.42f, d));
                for (int y = 0; y < 4; y++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a * 0.55f + core * 0.6f)));
            }
            t.Apply(false, true); return t;
        }

        static float PNoise(float x, float y, int period, int s)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
            System.Func<int, int, float> h = (a, b) => Rng.Hash(((a % period + period) % period) + ((b % period + period) % period) * 311 + s * 7919);
            return Mathf.Lerp(Mathf.Lerp(h(i, j), h(i + 1, j), f), Mathf.Lerp(h(i, j + 1), h(i + 1, j + 1), f), g);
        }
        static float Fbm(float u, float v, int s)
        {
            float a = 0, w = 0.5f, t = 0; int p = 6;
            for (int o = 0; o < 4; o++) { a += PNoise(u * p, v * p, p, s + o) * w; t += w; w *= 0.55f; p *= 2; }
            return a / t;
        }
        static Texture2D MakeNoise(int n)
        {
            var h = new float[n * n]; var h2 = new float[n * n];
            System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++) { h[y * n + x] = Fbm(x / (float)n, y / (float)n, 1); h2[y * n + x] = Fbm(x / (float)n, y / (float)n, 21); }
            });
            var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float c = h[y * n + x], dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n], dy = h[((y + 1) % n) * n + x] - h[((y + n - 1) % n) * n + x];
                    System.Func<float, byte> q = v => (byte)Mathf.Clamp(v * 255, 0, 255);
                    float s1 = Mathf.Clamp01((c - 0.5f) * 1.9f + 0.5f), s2 = Mathf.Clamp01((h2[y * n + x] - 0.5f) * 1.9f + 0.5f);
                    p[y * n + x] = new Color32(q(s1), q(s2), q(0.5f + dx * 5f), q(0.5f + dy * 5f));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(p); t.Apply(true, true); return t;
        }
        static Texture2D MakeSmoke(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n, d = new Vector2(u * 2 - 1, v * 2 - 1).magnitude;
                    float f = Fbm(u * 0.5f, v * 0.5f, 7); float a = Mathf.Clamp01((1 - d) * 1.9f - (1 - f) * 0.9f);
                    byte c = (byte)Mathf.Clamp(170 + f * 85, 0, 255);
                    p[y * n + x] = new Color32(c, c, c, (byte)(a * 235));
                }
            t.SetPixels32(p); t.Apply(true, true); return t;
        }
    }
}
