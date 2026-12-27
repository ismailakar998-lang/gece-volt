using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    /// Particles, shockwaves, lightning arcs and beams. Everything pooled.
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        ParticleSystem spark, fire, smoke, debris, glow, snow;
        class Ring { public Transform t; public MeshRenderer r; public float age, life, size; public Color c; }
        readonly List<Ring> rings = new List<Ring>(); readonly Stack<Ring> freeRings = new Stack<Ring>();
        class Arc { public LineRenderer l; public float age, life; public Vector3 a, b; public Color c; public float jag, w; public Transform fa, fb; }
        readonly List<Arc> arcs = new List<Arc>(); readonly Stack<Arc> freeArcs = new Stack<Arc>();
        public float scroll;      // drift of the world relative to the screen, so smoke stays with the map
        Material debrisMat;

        void Awake()
        {
            I = this;
            spark = Make("spark", Mats.Glow, 700); var r = spark.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1.2f;
            Fade(spark, 1, 0);
            fire = Make("fire", Mats.Glow, 600); Fade(fire, 1, 0); SizeOver(fire, 0.55f, 1f, 0.15f);
            glow = Make("glow", Mats.Glow, 500); Fade(glow, 1, 0); SizeOver(glow, 1f, 0.8f, 0.0f);
            smoke = Make("smoke", Mats.Smoke, 300); Fade(smoke, 0.75f, 0); SizeOver(smoke, 0.5f, 0.85f, 1.25f);
            debris = Make("debris", Mats.Lit, 300); r = debris.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Models.Shard(); r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var mm = debris.main; mm.gravityModifier = 1.6f; mm.startRotation3D = true; SizeOver(debris, 1, 1, 0.3f);
            var rot = debris.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = new ParticleSystem.MinMaxCurve(-9, 9); rot.y = new ParticleSystem.MinMaxCurve(-9, 9); rot.z = new ParticleSystem.MinMaxCurve(-9, 9);
            Physics.gravity = new Vector3(0, -9.8f, 0);
        }

        ParticleSystem Make(string n, Material m, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false);
            var p = g.AddComponent<ParticleSystem>(); p.Stop();
            var mn = p.main; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.maxParticles = max; mn.playOnAwake = false; mn.loop = true;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortMode = ParticleSystemSortMode.None;
            r.maxParticleSize = 3f;
            p.Play();
            return p;
        }
        static void Fade(ParticleSystem p, float a, float b)
        {
            var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(a, 0), new GradientAlphaKey(a * 0.85f, 0.35f), new GradientAlphaKey(b, 1) }); c.color = g;
        }
        static void SizeOver(ParticleSystem p, float a, float m, float b)
        {
            var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, a), new Keyframe(0.3f, m), new Keyframe(1, b)));
        }

        static void E(ParticleSystem p, Vector3 pos, Vector3 vel, float size, float life, Color c)
        {
            var e = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c };
            if (p == I.debris) { e.rotation3D = Random.insideUnitSphere * 180; }
            else e.rotation = Random.Range(0f, 360f);
            p.Emit(e, 1);
        }
        static Vector3 Flat() { float a = Random.value * 6.283f; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }

        public void Spark(Vector3 p, Color c, int n, float speed, float size = 0.35f)
        {
            for (int i = 0; i < n; i++) { Vector3 d = Flat() * Random.Range(0.35f, 1f) + Vector3.up * Random.Range(0f, 0.5f); E(spark, p, d * speed, size * Random.Range(0.6f, 1.2f), Random.Range(0.18f, 0.5f), c); }
        }
        public void Glow1(Vector3 p, Vector3 v, float size, float life, Color c) { E(glow, p, v, size, life, c); }
        public void Smoke1(Vector3 p, Vector3 v, float size, float life, Color c) { E(smoke, p, v, size, life, c); }
        public void Fire1(Vector3 p, Vector3 v, float size, float life, Color c) { E(fire, p, v, size, life, c); }

        public void Explode(Vector3 p, float s, Color c, Color body)
        {
            Vector3 drift = new Vector3(0, 0, -scroll * 0.0f);
            E(glow, p + Vector3.up * 0.5f, Vector3.zero, 5.5f * s, 0.18f, new Color(1, 0.95f, 0.85f, 0.95f));
            E(glow, p, Vector3.zero, 7f * s, 0.42f, new Color(c.r, c.g, c.b, 0.55f));
            int n = Mathf.RoundToInt(9 * Mathf.Sqrt(s) + 3);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Flat() * Random.Range(0.4f, 2.8f) * s + Vector3.up * Random.Range(0.4f, 2f);
                E(fire, p + d * 0.12f, d + drift, Random.Range(1.1f, 2.1f) * s, Random.Range(0.25f, 0.55f), Color.Lerp(new Color(1f, 0.55f, 0.15f, 0.8f), new Color(c.r, c.g, c.b, 0.8f), Random.value * 0.7f));
                if (i % 2 == 0) E(smoke, p + d * 0.15f, d * 0.55f + Vector3.up, Random.Range(1.2f, 2.3f) * s, Random.Range(0.6f, 1.2f), new Color(0.18f, 0.16f, 0.22f, 0.6f));
            }
            Spark(p, Color.Lerp(c, Color.white, 0.45f), Mathf.RoundToInt(14 * s + 6), 10f + 5f * s, 0.5f);
            for (int i = 0; i < 5 + 6 * s; i++) E(debris, p, Flat() * Random.Range(2f, 6.5f) * Mathf.Sqrt(s) + Vector3.up * Random.Range(2f, 7f), Random.Range(0.18f, 0.42f) * Mathf.Sqrt(s), Random.Range(0.6f, 1.1f), i % 3 == 0 ? new Color(0.12f, 0.13f, 0.2f) : body);
            Wave(p, 6.5f * s, 0.42f, c);
        }

        public void Splash(Vector3 p, Color c, float s = 1)
        {
            p.y = River.WATER + 0.1f;
            for (int i = 0; i < 8 * s; i++) E(smoke, p, Flat() * Random.Range(0.8f, 2.4f) * s + Vector3.up * Random.Range(1f, 3.5f), Random.Range(0.4f, 0.9f) * s, Random.Range(0.35f, 0.7f), c);
            Wave(p, 3.4f * s, 0.5f, new Color(c.r, c.g, c.b, 0.5f));
        }

        public void Wave(Vector3 p, float size, float life, Color c)
        {
            Ring r;
            if (freeRings.Count > 0) r = freeRings.Pop();
            else
            {
                var g = new GameObject("ring"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = Mats.Quad;
                r = new Ring { t = g.transform, r = g.AddComponent<MeshRenderer>() }; r.r.sharedMaterial = Mats.RingM; r.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            r.t.position = p; r.age = 0; r.life = life; r.size = size; r.c = c; r.t.gameObject.SetActive(true); r.t.localScale = Vector3.one * 0.1f; rings.Add(r);
        }

        public void Bolt(Vector3 a, Vector3 b, Color c, float life = 0.12f, float width = 0.3f, float jag = 0.4f)
        {
            Arc r;
            if (freeArcs.Count > 0) r = freeArcs.Pop();
            else
            {
                var g = new GameObject("arc"); g.transform.SetParent(transform, false); r = new Arc { l = g.AddComponent<LineRenderer>() };
                r.l.sharedMaterial = Mats.Line; r.l.textureMode = LineTextureMode.Stretch; r.l.alignment = LineAlignment.View; r.l.numCapVertices = 0; r.l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.l.positionCount = 9;
            }
            r.a = a; r.b = b; r.c = c; r.age = 0; r.life = life; r.w = width; r.jag = jag; r.l.gameObject.SetActive(true); Zig(r); arcs.Add(r);
        }
        static void Zig(Arc r)
        {
            Vector3 d = r.b - r.a; Vector3 s = Vector3.Cross(d.normalized, Vector3.up);
            for (int i = 0; i < 9; i++) { float t = i / 8f; float k = Mathf.Sin(t * Mathf.PI) * r.jag; r.l.SetPosition(i, r.a + d * t + s * Random.Range(-k, k) + Vector3.up * Random.Range(-k, k) * 0.4f); }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i]; r.age += dt; float t = r.age / r.life;
                if (t >= 1) { r.t.gameObject.SetActive(false); freeRings.Push(r); rings.RemoveAt(i); continue; }
                r.t.localScale = Vector3.one * r.size * Ease.OutCubic(t); Color c = r.c; c.a *= (1 - t) * (1 - t);
                Mats.PB.Clear(); Mats.PB.SetColor("_Color", c); r.r.SetPropertyBlock(Mats.PB);
            }
            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                var r = arcs[i]; r.age += dt; float t = r.age / r.life;
                if (t >= 1) { r.l.gameObject.SetActive(false); freeArcs.Push(r); arcs.RemoveAt(i); continue; }
                Zig(r); r.l.widthMultiplier = r.w * (1 - t * 0.6f); Color c = r.c; c.a *= 1 - t; r.l.startColor = r.l.endColor = c;
            }
        }

        public void Clear()
        {
            foreach (var p in new[] { spark, fire, smoke, debris, glow }) p.Clear();
            foreach (var r in rings) { r.t.gameObject.SetActive(false); freeRings.Push(r); } rings.Clear();
            foreach (var r in arcs) { r.l.gameObject.SetActive(false); freeArcs.Push(r); } arcs.Clear();
        }
    }
}
