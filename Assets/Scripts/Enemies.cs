using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public abstract class Enemy
    {
        protected readonly LevelRun L; public Vector3 Pos; public float R = 0.7f, Hp = 1, MaxHp = 1; public bool Dead, Armor; public int CoinDrop = 1, Worth = 100;
        protected Transform T; protected readonly List<MeshRenderer> rends = new List<MeshRenderer>(); protected float age, flash; protected bool retreat;
        protected float boomSize = 0.8f; protected virtual float FlashAmt { get { return Armor ? 0.2f : 0.55f; } }
        public float LZ { get { return Pos.z - L.Scroll; } }
        public virtual bool CanHit { get { return LZ < L.ZHi - 0.5f && LZ > L.ZLo - 1; } }

        protected Enemy(LevelRun l, string name) { L = l; T = new GameObject(name).transform; T.SetParent(l.transform, false); }
        protected Transform Part(string n, Mesh m, Transform p = null) { var t = Player.Mk(n, m, Mats.Lit, p ? p : T); rends.Add(t.GetComponent<MeshRenderer>()); return t; }
        protected void Life(float hp) { Hp = MaxHp = hp; }

        public virtual void Tick(float dt)
        {
            age += dt; flash = Mathf.MoveTowards(flash, 0, dt * 11);
            T.position = Pos;
            for (int i = 0; i < rends.Count; i++) { Mats.PB.Clear(); Mats.PB.SetFloat("_Flash", flash * FlashAmt); rends[i].SetPropertyBlock(Mats.PB); }
            // ramming
            if (L.Live && CanHit && Touch(L.P.Pos, L.P.D.hit) && L.P.Inv <= 0) { L.P.Hit(LossKind.Hits, T.name); Rammed(); }
        }
        protected virtual void Rammed() { Damage(6, Pos); }
        public virtual bool Touch(Vector3 p, float r) { float dx = p.x - Pos.x, dz = p.z - Pos.z; return dx * dx + dz * dz < (R + r) * (R + r); }
        public virtual Vector3 AimPoint(Vector3 from) { return Pos; }
        public virtual void Damage(float d, Vector3 at)
        {
            if (Dead) return; Hp -= d; flash = 1;
            if (Hp <= 0) Kill(false); else Snd.Play(Armor ? "ting" : "hit", 0.32f, Random.Range(0.9f, 1.12f), 0.05f);
        }
        public virtual void Kill(bool quiet)
        {
            if (Dead) return; Dead = true; L.Kills++; L.AddScore(Worth);
            Fx.I.Explode(Pos, boomSize, L.B.eye, L.B.enemy); if (!quiet) { Snd.Play(boomSize > 1.1f ? "boom2" : "boom1", 0.75f, Random.Range(0.9f, 1.15f), 0.04f); CamRig.I.Shake(0.12f * boomSize); }
            for (int i = 0; i < CoinDrop; i++) L.Picks.Coin(Pos, new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-1f, 4f)) + new Vector3(0, 0, L.Speed * 0.6f), false);
        }
        public virtual void Retreat() { retreat = true; }
        public void Destroy() { if (T) Object.Destroy(T.gameObject); T = null; Gone(); }
        protected virtual void Gone() { }

        protected Vector3 AimAt(Vector3 from, float speed, float lead = 0.35f)
        {
            Vector3 p = L.P.Pos + new Vector3(L.P.Vel.x, 0, L.P.Vel.y) * lead * Vector3.Distance(from, L.P.Pos) / speed * 0.5f; Vector3 d = p - from; d.y = 0;
            if (d.z > -0.2f && !(this is Boss)) d.z = -0.2f - Mathf.Abs(d.z); return d.normalized * speed;
        }
        static readonly List<LineRenderer> pool = new List<LineRenderer>();
        protected LineRenderer Laser()
        {
            var g = new GameObject("sight"); g.transform.SetParent(T, false); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = Mats.Line; l.positionCount = 2; l.startWidth = l.endWidth = 0.22f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.textureMode = LineTextureMode.Stretch; l.enabled = false; return l;
        }
        protected static void Sight(LineRenderer l, Vector3 a, Vector3 dir, float len, float k)
        {
            l.enabled = k > 0; if (k <= 0) return; a.y = 0.1f; l.SetPosition(0, a); l.SetPosition(1, a + dir.normalized * len); Color c = new Color(1f, 0.12f, 0.3f, 0.25f + 0.6f * k); l.startColor = c; c.a *= 0.35f; l.endColor = c; l.widthMultiplier = 0.5f + 0.9f * k;
        }
    }

    /// kind 0 weaver (formation), 1 hunter (locks on, then dives), 2 gunner (hovers and shoots)
    public class Drone : Enemy
    {
        readonly int kind; float baseX, ph, delay; public float amp = 1.2f; int st; float stT; int volley; float vz; LineRenderer sight; float roll; float homeX;
        public Drone(LevelRun l, int kind, float x, float lz, float phase, float hp) : base(l, "drone" + kind)
        {
            this.kind = kind; baseX = x; ph = phase; Life(kind == 0 ? hp * 1.4f : hp); R = kind == 0 ? 0.72f : kind == 1 ? 0.62f : 0.85f; CoinDrop = kind == 0 ? (l.Rng.P(0.45f) ? 1 : 0) : kind == 1 ? 1 : 2; Worth = kind == 0 ? 100 : kind == 1 ? 180 : 260;
            Part("m", MeshCache.Get("drone" + kind + l.B.key, () => Models.Drone(l.B.enemy, l.B.eye, kind))); T.localScale = Vector3.one * (kind == 0 ? 1.0f : 1.1f);
            Pos = l.ToWorld(l.River.FreeX(x, l.Scroll + lz, 0.9f), lz); homeX = x; if (kind == 1) delay = phase; if (kind != 0) sight = Laser(); boomSize = kind == 2 ? 0.95f : 0.7f;
        }
        public override void Tick(float dt)
        {
            float lz = LZ + L.Dz, px = Pos.x; stT += dt;       // + Dz: drones fly over the map, so its speed (and the brake) must not touch them
            if (kind == 0)
            {
                lz -= dt * (10.5f + L.B.index * 0.6f); float want = L.River.FreeX(baseX + Mathf.Sin(age * 1.9f + ph) * amp, L.Scroll + lz, 0.85f);
                Pos.x = Mathf.Lerp(Pos.x, want, Ease.K(5, dt));
            }
            else if (kind == 1)
            {
                if (st == 0) { float goal = L.ZHi - 6.5f; lz = Mathf.Lerp(lz, goal, Ease.K(2.6f, dt)); Pos.x = Mathf.Lerp(Pos.x, L.River.FreeX(L.P.Pos.x, L.Scroll + lz, 0.8f), Ease.K(2.4f, dt)); if (stT > 1.0f + delay) { st = 1; stT = 0; Snd.Play("lock", 0.5f); } }
                else if (st == 1) { lz += dt * 1.2f; Sight(sight, Pos, Vector3.back, 26, stT / 0.6f); T.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(stT * 60) * 6); if (stT > 0.6f) { st = 2; sight.enabled = false; Snd.Play("dive", 0.5f); } }
                else { vz = Mathf.MoveTowards(vz, 26 + L.B.index, dt * 70); lz -= vz * dt; if (Random.value < dt * 30) Fx.I.Glow1(Pos + Vector3.forward * 0.8f, new Vector3(0, 0, L.Speed), 0.6f, 0.25f, L.B.eye); }
            }
            else
            {
                float goal = L.ZHi - 9f - ph * 3; if (st < 3 && !retreat) { lz = Mathf.Lerp(lz, goal, Ease.K(1.9f, dt)); Pos.x = Mathf.Lerp(Pos.x, L.River.FreeX(homeX + Mathf.Sin(age * 0.9f + ph) * 2.2f, L.Scroll + lz, 1f), Ease.K(3, dt)); }
                else { lz += dt * 9; }
                float cyc = 1.9f - L.B.index * 0.12f;
                if (st < 3 && age > 1.1f)
                {
                    float k = Mathf.InverseLerp(cyc - 0.6f, cyc, stT); Vector3 d = AimAt(Pos, 1); Sight(sight, Pos, d, 6, k > 0 ? k : 0);
                    if (stT >= cyc) { stT = 0; st++; int n = L.B.index >= 2 ? 1 : 0; for (int i = -n; i <= n; i++) L.Shots.Enemy(Pos + new Vector3(0, 0, -0.6f), Quaternion.Euler(0, i * 16, 0) * d * L.B.bulletSpeed); Snd.Play("eshot", 0.45f, 1, 0.05f); sight.enabled = false; }
                }
                T.GetChild(0).localRotation = Quaternion.Euler(0, age * 60, 0);
            }
            if (retreat) lz += dt * 14;
            Pos.z = L.Scroll + lz; roll = Mathf.Lerp(roll, Mathf.Clamp((Pos.x - px) / Mathf.Max(dt, 1e-4f) * -6, -40, 40), Ease.K(8, dt));
            if (kind != 2 && st != 1) T.localRotation = Quaternion.Euler(0, 0, roll);
            base.Tick(dt);
            if (lz < L.ZLo - 2.5f || (lz > L.ZHi + 12 && age > 3)) Dead = true;
        }
    }

    /// Crosses from the side, stops, aims with a visible laser, fires bursts. Armoured.
    public class Heli : Enemy
    {
        readonly float dir, goalZ; float x, vx; Transform rotor, hull; int st, shots; float stT, fireT; LineRenderer sight; Vector3 aim; GameObject bar; Transform fill; float yaw; float dropT;
        public Heli(LevelRun l, float dir, float z) : base(l, "heli")
        {
            this.dir = dir; goalZ = z; Life(13 * l.B.enemyHp); R = 1.15f; Armor = true; CoinDrop = 5; Worth = 600; boomSize = 1.35f;
            hull = Part("hull", MeshCache.Get("heli" + l.B.key, () => Models.Heli(Color.Lerp(l.B.enemy, new Color(0.1f, 0.1f, 0.2f), 0.2f), l.B.eye))); rotor = Part("rotor", MeshCache.Get("rotor" + l.B.key, () => Models.Rotor(1.9f, 4, l.B.eye)), hull); rotor.localPosition = new Vector3(0, 0.62f, 0);
            x = -dir * 14; Pos = l.ToWorld(x, z); yaw = dir * 90; sight = Laser(); T.localScale = Vector3.one * 1.15f;
            var b = new GameObject("bar"); b.transform.SetParent(T, false); bar = b; var bg = Player.Mk("bg", Mats.Quad, Mats.Blob, b.transform); bg.localScale = new Vector3(2.4f, 1, 0.5f); bg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Mats.PB.Clear(); Mats.PB.SetColor("_Color", new Color(0, 0, 0, 0.7f)); bg.GetComponent<MeshRenderer>().SetPropertyBlock(Mats.PB);
            fill = Player.Mk("f", MeshCache.Get("barfill", () => { var k = new MeshKit(); k.Col(new Color(1f, 0.35f, 0.4f), 1.6f); k.Box(new Vector3(0.5f, 0, 0), new Vector3(1, 0.05f, 0.16f)); return k.Build(); }), Mats.Lit, b.transform); fill.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.transform.localPosition = new Vector3(0, 1.2f, 1.7f);
            Snd.Play("heli", 0.6f);
        }
        public override void Tick(float dt)
        {
            stT += dt; float want = 0;
            if (retreat && st < 2) { st = 2; sight.enabled = false; }
            if (st == 0) { want = dir * 8.5f; if (dir * x > -2.5f) { st = 1; stT = 0; } }
            else if (st == 1)
            {
                want = Mathf.Sin(stT * 1.1f) * 1.8f + dir * 0.4f; float cyc = 1.75f; float k = stT % cyc / cyc; int n = (int)(stT / cyc);
                if (k < 0.55f) { aim = Vector3.Lerp(aim, AimAt(Pos, 1, 0.5f), Ease.K(9, dt)); Sight(sight, Pos, aim, 24, k / 0.55f); fireT = 0; }
                else { sight.enabled = false; fireT -= dt; if (fireT <= 0 && k < 0.92f) { fireT = 0.13f; L.Shots.Enemy(Pos + aim * 1.4f, aim.normalized * (L.B.bulletSpeed + 3.5f), 0.95f, 1); Snd.Play("eshot", 0.4f, 1.15f, 0.05f); } }
                if (n >= 3 + L.B.index / 3) { st = 2; sight.enabled = false; }
                if (L.B.index >= 3) { dropT -= dt; if (dropT <= 0) { dropT = 2.6f; L.Zones.Circle(Mathf.Clamp(L.P.Pos.x, -7, 7), L.P.LocalZ, 1.5f, 1.25f).owner = this; } }
            }
            else want = dir * 11;
            vx = Mathf.Lerp(vx, want, Ease.K(2.6f, dt)); x += vx * dt; Pos = L.ToWorld(x, goalZ + Mathf.Sin(age * 0.8f) * 0.7f, 0);
            float face = st == 1 ? Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg : dir * 90; yaw = Mathf.LerpAngle(yaw, face, Ease.K(5, dt));
            hull.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(Mathf.Abs(vx) * 1.4f, 0, -vx * 0.8f); rotor.localRotation = Quaternion.Euler(0, age * 1300, 0);
            bar.SetActive(Hp < MaxHp); fill.localPosition = new Vector3(-1, 0.05f, 0); fill.localScale = new Vector3(2 * Mathf.Max(0.001f, Hp / MaxHp), 1, 1);
            if (Random.value < dt * 5) Fx.I.Splash(new Vector3(Pos.x + Random.Range(-1f, 1f), 0, Pos.z + Random.Range(-1f, 1f)), new Color(L.B.foam.r, L.B.foam.g, L.B.foam.b, 0.25f), 0.5f);
            if (Hp < MaxHp * 0.45f && Random.value < dt * 14) Fx.I.Smoke1(Pos, new Vector3(0, 2, 2), 1.1f, 0.8f, new Color(0.2f, 0.2f, 0.25f, 0.6f));
            base.Tick(dt);
            if (Mathf.Abs(x) > 16 && st == 2) Dead = true;
        }
        public override bool CanHit { get { return Mathf.Abs(x) < 10.5f; } }
    }

    /// Bolted to the bank, so it moves with the map and comes closer slower while braking.
    public class Turret : Enemy
    {
        readonly int side; Transform head; float yaw = 180, fireT, recoil; int kind; LineRenderer sight; float chargeK;
        public Turret(LevelRun l, float z, int side) : base(l, "turret")
        {
            this.side = side; kind = l.B.turretKind; if (kind == 1 && l.Rng.P(0.35f)) kind = 0; if (kind == 2 && l.Rng.P(0.4f)) kind = 0; if (l.B.index == 4 && l.Rng.P(0.25f)) kind = 2;
            float e = side < 0 ? l.River.Left(z) : l.River.Right(z); for (float q = -1; q <= 1; q += 0.5f) { float w = side < 0 ? l.River.Left(z + q) : l.River.Right(z + q); e = side < 0 ? Mathf.Min(e, w) : Mathf.Max(e, w); }
            float y = Mathf.Max(0.55f, l.Scenery.Ground(side, 1.4f, z) + 0.25f); Pos = new Vector3(e + side * 1.15f, y, z); Life(5.5f * l.B.enemyHp); R = 1.0f; Armor = true; CoinDrop = 3; Worth = 300; boomSize = 1.05f;
            Part("base", MeshCache.Get("tb" + l.B.key, () => Models.TurretBase(Color.Lerp(l.B.enemy, new Color(0.08f, 0.08f, 0.16f), 0.72f)))); head = Part("head", MeshCache.Get("th" + l.B.key + kind, () => Models.TurretHead(Color.Lerp(l.B.enemy, new Color(0.12f, 0.12f, 0.2f), 0.25f), l.B.eye, kind))); head.localPosition = new Vector3(0, 0.52f, 0); fireT = l.Rng.R(0.5f, 1.2f); sight = Laser();
        }
        public override void Tick(float dt)
        {
            float lz = LZ; Vector3 d = L.P.Pos - Pos; d.y = 0; bool sees = L.Live && L.State == RunState.Fly && lz < L.ZHi - 3 && Pos.z > L.P.Pos.z + 1.5f && !retreat;
            float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, want, 110 * dt); recoil = Mathf.MoveTowards(recoil, 0, dt * 3);
            Quaternion q = Quaternion.Euler(0, yaw, 0); head.localRotation = q; head.localPosition = new Vector3(0, 0.52f, 0) - q * Vector3.forward * recoil * 0.3f;
            if (sees)
            {
                fireT -= dt; float k = Mathf.InverseLerp(0.5f, 0f, fireT); if (kind != 2) Sight(sight, Pos + q * Vector3.forward * 1.4f, q * Vector3.forward, 5, k); else sight.enabled = false;
                if (fireT <= 0)
                {
                    fireT = (kind == 2 ? 2.5f : 2.0f) - L.B.index * 0.1f; recoil = 1; sight.enabled = false; Vector3 m = Pos + q * Vector3.forward * 1.5f; Fx.I.Glow1(m + Vector3.up * 0.5f, Vector3.zero, 1.8f, 0.12f, new Color(1, 0.4f, 0.5f, 1));
                    if (kind == 2) { float tx = Mathf.Clamp(L.P.Pos.x + L.P.Vel.x * 0.25f, -8, 8); L.Zones.Circle(tx, L.P.LocalZ + 1, 1.7f, 1.35f); Snd.Play("mortar", 0.6f); for (int i = 0; i < 6; i++) Fx.I.Smoke1(m + Vector3.up * i * 0.4f, Vector3.up * (2 + i), 0.7f, 0.6f, new Color(0.6f, 0.55f, 0.6f, 0.6f)); }
                    else { int n = kind == 1 ? 1 : 0; for (int i = -n; i <= n; i++) L.Shots.Enemy(m, Quaternion.Euler(0, i * 17, 0) * q * Vector3.forward * L.B.bulletSpeed); Snd.Play("eshot", 0.5f, 0.85f, 0.05f); }
                }
            }
            else sight.enabled = false;
            base.Tick(dt);
            if (lz < L.ZLo - 3) Dead = true;
        }
        protected override void Rammed() { }
    }

    public class Mine : Enemy
    {
        public Mine(LevelRun l, Vector3 p) : base(l, "mine") { Pos = p; Life(2.4f * l.B.enemyHp); R = 0.62f; Worth = 80; CoinDrop = 1; boomSize = 0.95f; Part("m", MeshCache.Get("mine" + l.B.key, () => Models.Mine(Color.Lerp(l.B.enemy, Color.black, 0.35f), l.B.eye))); T.localScale = Vector3.one * 1.1f; }
        public override void Tick(float dt)
        {
            base.Tick(dt); T.position = Pos + new Vector3(0, -0.35f + Mathf.Sin(age * 2.2f + Pos.z) * 0.14f, 0); T.localRotation = Quaternion.Euler(Mathf.Sin(age * 1.7f) * 9, age * 25, Mathf.Cos(age * 1.4f) * 9);
            if (LZ < L.ZLo - 2) Dead = true;
        }
        protected override void Rammed() { Kill(false); }
    }
}
