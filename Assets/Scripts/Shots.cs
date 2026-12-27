using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public class Shot
    {
        public Transform t; public MeshFilter mf; public Vector3 pos, vel; public float dmg, r, life; public bool enemy, dead; public int kind; public int pierce; public Enemy last; public Color c; public float spin, size;
    }

    public class ShotPool
    {
        readonly LevelRun L; public readonly List<Shot> All = new List<Shot>(); readonly Stack<Shot> free = new Stack<Shot>(); readonly Transform root;
        public ShotPool(LevelRun l) { L = l; root = new GameObject("shots").transform; root.SetParent(l.transform, false); }

        Shot New(Mesh m)
        {
            Shot s;
            if (free.Count > 0) { s = free.Pop(); s.t.gameObject.SetActive(true); }
            else { s = new Shot(); s.t = GeceVolt.Player.Mk("s", m, Mats.Lit, root); s.mf = s.t.GetComponent<MeshFilter>(); var r = s.t.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            s.mf.sharedMesh = m; s.dead = false; s.last = null; s.pierce = 0; s.life = 3.5f; s.spin = 0; s.size = 1; All.Add(s); return s;
        }

        static Mesh PMesh(PlaneDef d)
        {
            switch (d.shot)
            {
                case 1: return MeshCache.Get("p1", () => Models.Bolt(Color.white, d.a, 1.6f, 0.10f));
                case 2: return MeshCache.Get("p2", () => Models.Bolt(new Color(1, 0.95f, 0.7f), d.a, 1.2f, 0.26f));
                case 3: return MeshCache.Get("p3", () => { var k = new MeshKit(); k.Col(d.a, 2.2f); k.Ring(new Vector3(0, 0, -0.7f), 1.0f, 0.09f, 14, 4, 40, 140); k.Col(Color.white, 2.5f); k.Ring(new Vector3(0, 0.05f, -0.7f), 1.0f, 0.045f, 14, 4, 50, 130); return k.Build(); });
                case 4: return MeshCache.Get("p4", () => Models.Bolt(Color.white, d.a, 1.0f, 0.17f));
                case 5: return MeshCache.Get("p5", () => Models.Bolt(new Color(1, 1, 0.8f), d.a, 1.9f, 0.15f));
                default: return MeshCache.Get("p0", () => Models.Bolt(Color.white, d.a, 1.5f, 0.17f));
            }
        }

        public void Player(PlaneDef d, Vector3 p, Vector3 v, float dmg, float big, bool cannon)
        {
            var s = New(PMesh(d)); s.enemy = false; s.pos = p; s.vel = v; s.dmg = dmg; s.kind = d.shot; s.c = d.a; s.size = big;
            s.r = d.shot == 3 ? 0.85f : d.shot == 2 ? 0.4f : 0.22f; s.pierce = d.shot == 2 ? 2 : d.shot == 3 ? 1 : 0; s.life = d.shot == 4 ? 2.2f : 1.6f;
            s.t.localScale = Vector3.one * big; s.t.rotation = Quaternion.LookRotation(v); s.t.position = p;
        }

        static readonly Color ECore = new Color(1f, 0.96f, 0.9f), EEdge = new Color(1f, 0.10f, 0.38f);
        public Shot Enemy(Vector3 p, Vector3 v, float size = 1f, int kind = 0)
        {
            var s = New(kind == 0 ? MeshCache.Get("eorb", () => Models.Orb(ECore, EEdge, 0.36f)) : MeshCache.Get("ebolt", () => Models.Bolt(ECore, EEdge, 1.5f, 0.2f)));
            p.y = 0.1f; s.enemy = true; s.pos = p; s.vel = v; s.r = 0.24f * size; s.kind = kind; s.c = EEdge; s.size = size; s.life = 7f; s.t.localScale = Vector3.one * size; s.t.position = p; if (v.sqrMagnitude > 0.01f) s.t.rotation = Quaternion.LookRotation(v);
            return s;
        }

        void Kill(Shot s) { s.dead = true; }

        public void Tick(float dt)
        {
            var pl = L.P; float top = L.Scroll + L.ZHi + 2.5f, bot = L.Scroll + L.ZLo - 2;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var s = All[i];
                if (!s.dead)
                {
                    s.life -= dt; if (s.life <= 0) s.dead = true;
                    if (!s.enemy) Aim(s, dt);
                    s.pos += s.vel * dt; s.pos.z += L.Dz;
                    if (s.pos.z > top || s.pos.z < bot || Mathf.Abs(s.pos.x) > 17) s.dead = true;
                    if (s.enemy)
                    {
                        float pr = pl.D.hit + s.r; Vector3 d = s.pos - pl.Pos; d.y = 0;
                        if (!s.dead && L.Live && d.sqrMagnitude < pr * pr) { s.dead = true; Fx.I.Spark(s.pos, s.c, 8, 8); pl.Hit(LossKind.Hits, "shot"); }
                    }
                    else if (!s.dead)
                    {
                        // fly over low banks so that shore turrets can be hit
                        float sd = L.River.SD(s.pos.x, s.pos.z); s.pos.y = Mathf.Lerp(s.pos.y, sd > 0.5f ? 0.05f : Mathf.Clamp(0.3f - sd * 0.55f, 0.3f, 1.8f), Ease.K(14, dt));
                        for (int k = 0; k < L.Enemies.Count; k++)
                        {
                            var e = L.Enemies[k];
                            if (e.Dead || e == s.last || !e.CanHit || !e.Touch(s.pos, s.r)) continue;
                            Impact(s, e); if (s.dead) break;
                        }
                    }
                    s.t.position = s.pos;
                    if (s.kind == 4 && !s.enemy) s.t.rotation = Quaternion.LookRotation(s.vel);
                    if (s.enemy && s.kind == 0) s.t.localScale = Vector3.one * s.size * (1f + 0.12f * Mathf.Sin(Time.time * 22 + i));
                }
                if (s.dead) { s.t.gameObject.SetActive(false); free.Push(s); All.RemoveAt(i); }
            }
        }

        void Aim(Shot s, float dt)
        {
            bool homing = s.kind == 4; float best = homing ? 15f : 1.9f; Enemy tgt = null;
            foreach (var e in L.Enemies)
            {
                if (e.Dead || !e.CanHit || e == s.last) continue;
                Vector3 a = e.AimPoint(s.pos); float dz = a.z - s.pos.z, dx = Mathf.Abs(a.x - s.pos.x);
                if (a.z > L.Scroll + L.ZHi) continue;
                if (homing) { float d = Mathf.Sqrt(dx * dx + dz * dz) + (dz < 0 ? 8 : 0); if (d < best) { best = d; tgt = e; } }
                else if (dz > 0.3f && dz < 13f && dx < best) { best = dx; tgt = e; }
            }
            if (tgt == null) return;
            Vector3 to = tgt.AimPoint(s.pos) - s.pos; to.y = 0;
            if (homing) { float sp = s.vel.magnitude; s.vel = Vector3.RotateTowards(s.vel, to.normalized * sp, 5.5f * dt, 0); s.vel.y = 0; }
            else { float t = Mathf.Max(0.05f, to.z / s.vel.z); s.vel.x = Mathf.MoveTowards(s.vel.x, Mathf.Clamp(to.x / t, -9, 9), 42 * dt); }
        }

        void Impact(Shot s, Enemy e)
        {
            e.Damage(s.dmg, s.pos); s.last = e;
            Color c = s.c; Fx.I.Spark(s.pos, c, e.Armor ? 4 : 3, 7, 0.28f); Fx.I.Glow1(s.pos, new Vector3(0, 0, L.Speed), 1.1f * s.size, 0.09f, new Color(c.r, c.g, c.b, 0.8f));
            if (s.kind == 5) Chain(s, e);
            if (s.pierce-- <= 0) s.dead = true; else s.dmg *= 0.75f;
        }

        void Chain(Shot s, Enemy from)
        {
            Vector3 p = s.pos; Enemy prev = from; float dmg = s.dmg * 0.55f;
            for (int j = 0; j < 2; j++)
            {
                Enemy b = null; float bd = 6.5f;
                foreach (var e in L.Enemies) { if (e == prev || e == from || e.Dead || !e.CanHit) continue; float d = Vector3.Distance(e.AimPoint(p), p); if (d < bd) { bd = d; b = e; } }
                if (b == null) return;
                Vector3 q = b.AimPoint(p); Fx.I.Bolt(p + Vector3.up * 0.4f, q + Vector3.up * 0.4f, new Color(0.45f, 0.95f, 1f, 1f), 0.16f, 0.42f, 0.5f); b.Damage(dmg, q); Fx.I.Spark(q, s.c, 5, 7); prev = b; p = q;
            }
        }

        public void ClearEnemy(bool toCoins)
        {
            int n = 0;
            foreach (var s in All) if (s.enemy && !s.dead) { s.dead = true; Fx.I.Spark(s.pos, s.c, 3, 4); if (toCoins && n++ < 25) L.Picks.Coin(s.pos, Random.insideUnitSphere * 3, false); }
        }
        public void ClearEnemyNear(Vector3 p, float r) { foreach (var s in All) if (s.enemy && (s.pos - p).sqrMagnitude < r * r) { s.dead = true; Fx.I.Spark(s.pos, s.c, 3, 4); } }
        public void Dispose() { if (root) Object.Destroy(root.gameObject); }
    }

    // ================================================================================ danger zones
    /// A place that will be hit. It blinks and fills up first; damage only comes after the warning, and only inside the drawn area.
    public class Zone
    {
        public bool circle; public float x, z; public float w, h, ang;             // local to the screen (z relative to scroll)
        public float warn, active, t; public float sweep; public bool fired, dead; public System.Action onFire; public Enemy owner; public Vector3 ownerOff; public bool follow, track;      // track: only marks where a body will pass, the body itself does the damage
        public Transform tr, beam; public MeshRenderer mr, br; public float nextTick; public bool silent; public Color c = new Color(1f, 0.05f, 0.12f, 1f);
        public bool Contains(Vector3 p, float scroll, float pad)
        {
            float dx = p.x - x, dz = p.z - scroll - z;
            if (circle) return dx * dx + dz * dz < (w * 0.5f + pad) * (w * 0.5f + pad);
            float a = ang * Mathf.Deg2Rad; // rotate into the zone frame
            float u = dx * Mathf.Cos(a) - dz * Mathf.Sin(a), v = dx * Mathf.Sin(a) + dz * Mathf.Cos(a);
            return Mathf.Abs(u) < w * 0.5f + pad && Mathf.Abs(v) < h * 0.5f + pad;
        }
    }

    public class ZonePool
    {
        readonly LevelRun L; public readonly List<Zone> All = new List<Zone>(); readonly Transform root;
        public ZonePool(LevelRun l) { L = l; root = new GameObject("zones").transform; root.SetParent(l.transform, false); }

        Zone New(bool circle, float x, float z, float w, float h, float ang, float warn, float active)
        {
            var o = new Zone { circle = circle, x = x, z = z, w = w, h = h, ang = ang, warn = warn, active = active };
            o.tr = GeceVolt.Player.Mk("zone", Mats.Quad, circle ? Mats.ZoneCircle : Mats.ZoneRect, root); o.mr = o.tr.GetComponent<MeshRenderer>(); o.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.mr.receiveShadows = false; All.Add(o); Place(o); return o;
        }
        /// strike with a column of light
        public Zone Rect(float x, float z, float w, float h, float ang, float warn, float active) { return New(false, x, z, w, h, ang, warn, active); }
        public Zone Circle(float x, float z, float r, float warn) { return New(true, x, z, r * 2, r * 2, 0, warn, 0.12f); }

        void Place(Zone o)
        {
            if (o.follow && o.owner != null && !o.owner.Dead)
            {
                Vector3 p = o.owner.Pos + o.ownerOff; float a = o.ang * Mathf.Deg2Rad; o.x = p.x - Mathf.Sin(a) * o.h * 0.5f; o.z = p.z - L.Scroll - Mathf.Cos(a) * o.h * 0.5f;
            }
            float y = o.beam ? 0.35f : -0.35f;
            o.tr.position = L.ToWorld(o.x, o.z, y); o.tr.rotation = Quaternion.Euler(0, o.ang, 0); o.tr.localScale = new Vector3(o.w, 1, o.h);
            if (o.beam) { o.beam.position = L.ToWorld(o.x, o.z, 0.5f); o.beam.rotation = o.tr.rotation; }
        }

        public void Tick(float dt)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count) continue; var o = All[i]; o.t += dt;
                if (o.owner != null && o.owner.Dead) o.dead = true;
                if (!o.dead && !o.fired)
                {
                    float f = Mathf.Clamp01(o.t / o.warn); Mats.PB.Clear(); Mats.PB.SetColor("_Color", o.c); Mats.PB.SetFloat("_Fill", f); Mats.PB.SetVector("_Size", new Vector4(o.w, o.h, 0, 0)); o.mr.SetPropertyBlock(Mats.PB);
                    if (!o.silent) { o.nextTick -= dt; if (o.nextTick <= 0) { o.nextTick = Mathf.Lerp(0.32f, 0.10f, f); Snd.Play("tick", 0.45f, 1f + f * 0.5f, 0.05f); } }
                    if (o.t >= o.warn) Fire(o);
                }
                else if (!o.dead)
                {
                    float a = (o.t - o.warn) / o.active;
                    if (a >= 1) o.dead = true;
                    else if (o.track) { Mats.PB.Clear(); Mats.PB.SetColor("_Color", o.c); Mats.PB.SetFloat("_Fill", 1); Mats.PB.SetVector("_Size", new Vector4(o.w, o.h, 0, 0)); o.mr.SetPropertyBlock(Mats.PB); }
                    else
                    {
                        if (o.sweep != 0) o.ang += o.sweep / o.active * dt;
                        if (o.beam)
                        {
                            float w = Mathf.Sin(Mathf.Clamp01(a * 5f) * Mathf.PI * 0.5f) * Mathf.Clamp01((1 - a) * 6f); o.beam.localScale = new Vector3(o.w * 1.2f * w * Random.Range(0.92f, 1.08f), 1, o.h);
                            if (Random.value < dt * 40) { Vector3 q = L.ToWorld(o.x, o.z) + o.tr.rotation * new Vector3(0, 0, Random.Range(-0.5f, 0.5f) * o.h); Fx.I.Spark(q, new Color(1, 0.4f, 0.6f), 2, 8); }
                        }
                        if (L.Live && o.Contains(L.P.Pos, L.Scroll, L.P.D.hit * 0.35f)) { L.P.Hit(LossKind.Hits, o.circle ? "mortar" : "beam"); if (!L.Live) return; }     // losing clears this list
                    }
                }
                if (o.dead) { Object.Destroy(o.tr.gameObject); if (o.beam) Object.Destroy(o.beam.gameObject); All.RemoveAt(i); continue; }
                Place(o);
            }
        }

        void Fire(Zone o)
        {
            o.fired = true; if (o.track) return; o.mr.enabled = false; if (o.onFire != null) o.onFire();
            if (o.circle) { Vector3 p = L.ToWorld(o.x, o.z); Fx.I.Explode(p, o.w * 0.28f, new Color(1f, 0.3f, 0.45f), new Color(0.5f, 0.2f, 0.25f)); Snd.Play("boom1", 0.7f, Random.Range(0.85f, 1.1f), 0.04f); CamRig.I.Shake(0.16f); }
            else
            {
                o.beam = GeceVolt.Player.Mk("beam", Mats.Quad, Mats.Beam, root); o.br = o.beam.GetComponent<MeshRenderer>(); o.br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Mats.PB.Clear(); Mats.PB.SetColor("_Color", new Color(1f, 0.22f, 0.42f, 1f)); o.br.SetPropertyBlock(Mats.PB); o.beam.localScale = new Vector3(0, 1, o.h);
                Snd.Play("laser", 0.75f, 1f, 0.06f); CamRig.I.Shake(0.22f);
            }
        }
        public void Clear() { foreach (var o in All) { Object.Destroy(o.tr.gameObject); if (o.beam) Object.Destroy(o.beam.gameObject); } All.Clear(); }
        public void Dispose() { if (root) Object.Destroy(root.gameObject); }
    }

    // ================================================================================ pickups
    public class Pickup { public Transform t; public Vector3 pos, vel; public int kind; public int part; public bool placed, dead; public float age, len, w; public Transform ring; public bool touched; public MeshRenderer mr; }

    public class PickupPool
    {
        readonly LevelRun L; public readonly List<Pickup> All = new List<Pickup>(); readonly Transform root; public bool MagnetAll; int combo; float comboT;
        public PickupPool(LevelRun l) { L = l; root = new GameObject("picks").transform; root.SetParent(l.transform, false); }

        public void Coin(Vector3 p, Vector3 v, bool placed) { var k = new Pickup { kind = 0, pos = p, vel = v, placed = placed, t = Player.Mk("coin", MeshCache.Coin, Mats.Lit, root) }; k.t.position = p; k.t.localScale = Vector3.one * 1.05f; All.Add(k); }
        public void Strip(float z, float len, float w, float x)
        {
            float hw = L.River.Half(z) - w * 0.5f - 0.5f, cx = L.River.Center(z) + x * hw;
            // keep the whole strip over water
            for (int it = 0; it < 6; it++) for (float q = 0; q <= len; q += 1.5f) cx = L.River.FreeX(cx, z + q, w * 0.5f + 0.6f);
            var k = new Pickup { kind = 1, pos = new Vector3(cx, River.WATER + 0.12f, z), len = len, w = w, t = Player.Mk("strip", Mats.Quad, Mats.Strip, root) };
            k.mr = k.t.GetComponent<MeshRenderer>(); k.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; k.t.position = k.pos + new Vector3(0, 0, len * 0.5f); k.t.localScale = new Vector3(w, 1, len);
            Mats.PB.Clear(); Mats.PB.SetColor("_Color", new Color(0.15f, 0.92f, 1f, 1f)); Mats.PB.SetFloat("_Len", len); k.mr.SetPropertyBlock(Mats.PB);
            // dark bed under the light, so that it also reads on bright water
            var bed = GeceVolt.Player.Mk("bed", Mats.Quad, Mats.Flat, root); bed.position = k.t.position - Vector3.up * 0.05f; bed.localScale = new Vector3(w * 0.94f, 1, len * 0.985f); bed.SetParent(k.t, true); var bm = bed.GetComponent<MeshRenderer>(); bm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Mats.PB.Clear(); Mats.PB.SetColor("_Color", new Color(0.01f, 0.10f, 0.22f, 0.72f)); bm.SetPropertyBlock(Mats.PB);
            // pylons at both ends make it readable from far away
            var pk = MeshCache.Get("pylon", () => { var m = new MeshKit(); m.Col(MeshKit.Hex("2B3A66"), 0, 0.5f); m.Cyl(new Vector3(0, -0.2f, 0), new Vector3(0, 0.35f, 0), 0.2f, 0.14f, 8); m.Col(MeshKit.Hex("5CF2FF"), 2.6f); m.Sphere(new Vector3(0, 0.45f, 0), Vector3.one * 0.15f, 8, 5); return m.Build(); });
            for (int a = 0; a < 2; a++) for (int s = -1; s <= 1; s += 2) { var y = Player.Mk("pylon", pk, Mats.Lit, k.t); y.SetParent(root, true); y.position = k.pos + new Vector3(s * (w * 0.5f + 0.1f), 0, a * len); y.localScale = Vector3.one; y.SetParent(k.t, true); }
            All.Add(k);
        }
        public void Part(int part, Vector3 p)
        {
            var k = new Pickup { kind = 2, part = part, pos = p, t = new GameObject("part").transform }; k.t.SetParent(root, false);
            var m = Player.Mk("m", part == 0 ? MeshCache.PartWingPick : part == 1 ? MeshCache.PartCannon : MeshCache.PartEnginePick, Mats.Lit, k.t); m.localScale = Vector3.one * (part == 1 ? 0.85f : 1f); m.localPosition = part == 1 ? new Vector3(0, 0.15f, -0.55f) : Vector3.zero;
            k.ring = Player.Mk("r", MeshCache.PodRing, Mats.Lit, k.t); All.Add(k);
        }
        public void Heart(Vector3 p) { var k = new Pickup { kind = 3, pos = p, t = Player.Mk("heart", MeshCache.Heart, Mats.Lit, root) }; k.t.localScale = Vector3.one * 1.3f; All.Add(k); }

        public void Tick(float dt)
        {
            var P = L.P; bool charging = false; comboT -= dt; if (comboT <= 0) combo = 0;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var k = All[i]; k.age += dt; Vector3 d = P.Pos - k.pos; d.y = 0; float dist = d.magnitude;
                switch (k.kind)
                {
                    case 0:
                        float mag = MagnetAll ? 60 : P.D.magnet; bool alive = L.State != RunState.Lost;
                        if (dist < mag + 0.6f && alive && k.age > 0.25f) { k.vel = Vector3.Lerp(k.vel, d.normalized * (14 + 18 * (1 - Mathf.Clamp01(dist / (mag + 1)))) + new Vector3(0, 0, L.Speed), Ease.K(10, dt)); }
                        else k.vel = Vector3.Lerp(k.vel, Vector3.zero, Ease.K(3, dt));
                        k.pos += k.vel * dt; k.t.position = k.pos + Vector3.up * (0.1f + 0.12f * Mathf.Sin(k.age * 4 + k.pos.z)); k.t.rotation = Quaternion.Euler(60, k.age * 170 + k.pos.z * 20, 0);
                        if (dist < 0.95f && alive)
                        {
                            k.dead = true; L.Coins++; if (k.placed) L.CoinsTaken++; L.AddScore(20); combo = Mathf.Min(combo + 1, 12); comboT = 0.7f;
                            Snd.Play("coin", 0.5f, 1f + combo * 0.045f, 0.03f); Fx.I.Spark(k.pos, UI.Gold, 5, 5); Fx.I.Glow1(k.pos, new Vector3(0, 0, L.Speed), 1.5f, 0.15f, new Color(1, 0.8f, 0.3f, 0.7f));
                        }
                        break;
                    case 1:
                        float dz = P.Pos.z - k.pos.z;
                        bool on = L.Live && Mathf.Abs(P.Pos.x - k.pos.x) < k.w * 0.5f + 0.45f && dz > -0.6f && dz < k.len + 0.4f;
                        if (on)
                        {
                            charging = true; if (!k.touched) { k.touched = true; L.StripsTouched++; Snd.Play("charge", 0.7f); }
                            P.Energy = Mathf.Min(1f, P.Energy + dt * 0.36f * P.D.charge / P.D.battery);
                        }
                        Mats.PB.Clear(); Mats.PB.SetColor("_Color", on ? new Color(0.25f, 1f, 0.62f, 1f) : new Color(0.12f, 0.88f, 1f, 1f)); Mats.PB.SetFloat("_Len", k.len); k.mr.SetPropertyBlock(Mats.PB);
                        if (Random.value < dt * 9) Fx.I.Glow1(k.pos + new Vector3(Random.Range(-0.5f, 0.5f) * k.w, 0.1f, Random.value * k.len), new Vector3(0, 2.2f, 0), 0.4f, 0.8f, new Color(0.3f, 0.95f, 1f, 0.8f));
                        break;
                    default:
                        // parts and hearts drift slowly towards the player so that they stay reachable
                        k.pos.z += L.Dz * 0.35f; k.pos.x = Mathf.Lerp(k.pos.x, L.River.FreeX(k.pos.x, k.pos.z, 1.5f), Ease.K(5, dt));
                        k.t.position = k.pos + Vector3.up * (0.2f + 0.15f * Mathf.Sin(k.age * 3));
                        if (k.kind == 2) { k.t.GetChild(0).localRotation = Quaternion.Euler(0, k.age * 80, 14); k.ring.localRotation = Quaternion.Euler(Mathf.Sin(k.age * 2) * 18, -k.age * 120, 0); if (Random.value < dt * 12) Fx.I.Glow1(k.pos + Random.insideUnitSphere, Vector3.up, 0.5f, 0.5f, new Color(0.7f, 0.95f, 1f, 0.7f)); }
                        else k.t.rotation = Quaternion.Euler(-24, Mathf.Sin(k.age * 2.4f) * 30, 0);
                        if (dist < 1.65f && L.Live)
                        {
                            k.dead = true;
                            if (k.kind == 2) P.GivePart(k.part);
                            else if (P.Lives < 3) { P.Lives++; Snd.Play("heart"); Fx.I.Wave(P.Pos, 6, 0.5f, UI.Pink); if (L.OnToast != null) L.OnToast(Loc.T("life"), VoltFont.Heart); }
                        }
                        break;
                }
                float end = k.kind == 1 ? k.pos.z + k.len : k.pos.z;
                if (k.dead || end < L.Scroll + L.ZLo - 3) { Object.Destroy(k.t.gameObject); All.RemoveAt(i); }
            }
            if (P.Charging != charging) { P.Charging = charging; Snd.Loop("hum", charging ? 0.5f : 0f); }
        }
        public void Dispose() { if (root) Object.Destroy(root.gameObject); Snd.Loop("hum", 0); }
    }
}
