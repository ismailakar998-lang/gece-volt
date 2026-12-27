using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    /// Shared boss logic: entrance, movement, telegraphed attack helpers, phases and death.
    public abstract class Boss : Enemy
    {
        protected float x, z, tx, tz, moveK = 2.2f; protected Vector2 vel; protected Transform Body;
        public string NameKey; public bool Arriving = true, Dying; float dieT, arriveT; int lastPhase;
        IEnumerator run; float wait; protected float home;
        protected readonly List<Vector3> hitC = new List<Vector3>();   // x, z offset, radius
        protected Rng rng; readonly List<LineRenderer> aims = new List<LineRenderer>();
        protected bool hidden;    // can not be hit right now
        protected int Phase { get { float f = Hp / MaxHp; return f > 0.66f ? 0 : f > 0.33f ? 1 : 2; } }
        public float HpFrac { get { return Mathf.Clamp01(Hp / MaxHp); } }

        protected Boss(LevelRun l) : base(l, "boss")
        {
            Life(l.B.bossHp); rng = l.Rng; Armor = true; Worth = 5000 + l.B.index * 1500; CoinDrop = 0; boomSize = 2.6f; NameKey = "bs" + l.B.index; home = l.ZHi - 9.2f; x = tx = 0; z = l.ZHi + 9; tz = home;
            Body = new GameObject("body").transform; Body.SetParent(T, false); Body.localRotation = Quaternion.Euler(0, 180, 0); Pos = l.ToWorld(x, z);
        }
        public static Boss Make(LevelRun l)
        {
            switch (l.B.index) { case 0: return new RockBreaker(l); case 1: return new IceBreaker(l); case 2: return new Scorpion(l); case 3: return new Serpent(l); default: return new Admiral(l); }
        }
        public override bool CanHit { get { return !Arriving && !Dying && !hidden; } }
        public override void Retreat() { }
        protected override void Rammed() { }
        protected override float FlashAmt { get { return 0.035f; } }

        public override bool Touch(Vector3 p, float r)
        {
            for (int i = 0; i < hitC.Count; i++) { float dx = p.x - Pos.x - hitC[i].x, dz = p.z - Pos.z - hitC[i].y, q = hitC[i].z + r; if (dx * dx + dz * dz < q * q) return true; }
            return false;
        }
        public override Vector3 AimPoint(Vector3 from)
        {
            Vector3 best = Pos; float b = 99; foreach (var c in hitC) { float d = Mathf.Abs(from.x - Pos.x - c.x); if (d < b) { b = d; best = Pos + new Vector3(c.x, 0, c.y); } } return best;
        }
        protected abstract IEnumerator Script();
        protected virtual void Animate(float dt) { }

        public override void Tick(float dt)
        {
            if (Dying) { Die(dt); return; }
            if (Arriving) { arriveT += dt; if (arriveT > 2.6f) { Arriving = false; run = Script(); wait = 0.5f; } }
            else if (L.State == RunState.Boss)
            {
                wait -= dt; int guard = 0; while (wait <= 0 && guard++ < 20) { if (!run.MoveNext()) run = Script(); wait += run.Current is float ? (float)run.Current : 0f; }
                if (Phase != lastPhase) { lastPhase = Phase; Snd.Play("alarm", 0.7f); Fx.I.Explode(Pos, 1.6f, L.B.eye, L.B.enemy); CamRig.I.Shake(0.5f); L.Shots.ClearEnemy(true); OnPhase(lastPhase); }
            }
            Move(dt); Animate(dt); base.Tick(dt);
            if (Phase == 2 && Random.value < dt * 9) Fx.I.Smoke1(Pos + new Vector3(Random.Range(-1.5f, 1.5f), 0.6f, Random.Range(-1f, 1f)), new Vector3(0, 2, L.Speed + 2), 1.5f, 0.9f, new Color(0.18f, 0.17f, 0.2f, 0.6f));
        }
        protected virtual void OnPhase(int p) { }
        protected virtual void Move(float dt)
        {
            Vector2 want = new Vector2(tx - x, tz - z) * moveK; vel = Vector2.Lerp(vel, want, Ease.K(5, dt)); x += vel.x * dt; z += vel.y * dt; Pos = L.ToWorld(x, z, Pos.y);
        }
        public override void Damage(float d, Vector3 at) { if (Dying || Arriving) return; base.Damage(d, at); }
        public override void Kill(bool quiet)
        {
            if (Dying) return; Dying = true; Hp = 0; ClearAims(); L.Kills++; L.AddScore(Worth); L.Hitstop(0.12f); Snd.Play("boom2"); L.BossDown();
        }
        void Die(float dt)
        {
            float o = dieT; dieT += dt; z += dt * -0.8f; x += Mathf.Sin(dieT * 40) * dt * 3; Pos = L.ToWorld(x, z, -dieT * 0.3f); T.position = Pos; T.localRotation = Quaternion.Euler(0, 0, dieT * 7);
            if ((int)(o * 8) != (int)(dieT * 8)) { var c = hitC[Random.Range(0, hitC.Count)]; Fx.I.Explode(Pos + new Vector3(c.x + Random.Range(-1f, 1f), 0.5f, c.y + Random.Range(-1f, 1f)), Random.Range(0.8f, 1.4f), L.B.eye, L.B.enemy); Snd.Play("boom1", 0.8f, Random.Range(0.8f, 1.1f), 0.03f); CamRig.I.Shake(0.25f); }
            Animate(dt * 0.4f);
            if (dieT > 1.7f)
            {
                Dead = true; Fx.I.Explode(Pos, 3.6f, Color.Lerp(L.B.eye, Color.white, 0.4f), L.B.enemy); Fx.I.Wave(Pos, 34, 0.9f, UI.Cyan); Snd.Play("boom3"); CamRig.I.Shake(1f); CamRig.I.Post.aberration = 1;
                for (int i = 0; i < 26 + L.B.index * 6; i++) L.Picks.Coin(Pos + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)), new Vector3(Random.Range(-10f, 10f), 0, Random.Range(-9f, 6f) + L.Speed), false);
            }
        }

        // ---------------------------------------------------------------- attack vocabulary. Each one shows itself first.
        protected float Px { get { return L.P.Pos.x; } }
        protected float Pz { get { return L.P.LocalZ; } }
        protected float Warn(float s) { return s * (1f - Phase * 0.10f) * (1f - L.B.index * 0.03f); }

        protected Zone Lane(float cx, float w, float warn, float act, float ang = 0, bool attach = false)
        {
            float top = attach ? z : L.ZHi + 2, h = attach ? 34 : top - L.ZLo + 6; var o = L.Zones.Rect(cx, top - h * 0.5f, w, h, ang, warn, act); o.owner = this; return o;
        }
        protected Zone FromBoss(Vector3 off, float w, float ang, float warn, float act, float sweep = 0)
        {
            var o = L.Zones.Rect(0, 0, w, 36, ang, warn, act); o.owner = this; o.ownerOff = off; o.follow = true; o.sweep = sweep; return o;
        }
        protected void AimLines(int n, float spread, Vector3 off, float baseAng, float k)
        {
            while (aims.Count < n) aims.Add(Laser());
            for (int i = 0; i < aims.Count; i++) { if (i >= n || k <= 0) { aims[i].enabled = false; continue; } float a = baseAng + (n == 1 ? 0 : (i - (n - 1) * 0.5f) * spread); Sight(aims[i], Pos + off, Quaternion.Euler(0, a, 0) * Vector3.back, 30, k); }
        }
        protected void ClearAims() { foreach (var a in aims) if (a) a.enabled = false; }
        protected float AngleToPlayer(Vector3 off) { Vector3 d = L.P.Pos - Pos - off; return Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; }

        /// lines show the exact directions, then a burst follows them
        protected IEnumerator Fan(int n, float spread, Vector3 off, int rows, float speed, float warn)
        {
            float a = Mathf.Clamp(AngleToPlayer(off), -55, 55); float t = 0; warn = Warn(warn); Snd.Play("lock", 0.5f);
            while (t < warn) { AimLines(n, spread, off, a, 0.25f + 0.75f * t / warn); t += 0.03f; yield return 0.03f; }
            ClearAims();
            for (int r = 0; r < rows; r++)
            {
                for (int i = 0; i < n; i++) { float q = a + (n == 1 ? 0 : (i - (n - 1) * 0.5f) * spread); L.Shots.Enemy(Pos + off, Quaternion.Euler(0, q, 0) * Vector3.back * speed, 1.1f); }
                Snd.Play("eshot", 0.6f, 0.9f); yield return 0.16f;
            }
        }
        protected void Mortar(float cx, float cz, float r, float warn, Vector3 off)
        {
            cx = Mathf.Clamp(cx, -L.WLo + 0.6f, L.WLo - 0.6f); cz = Mathf.Clamp(cz, L.ZLo + 2, L.ZHi - 8); L.Zones.Circle(cx, cz, r, Warn(warn)).owner = this;
            Fx.I.Glow1(Pos + off, Vector3.up * 2, 2.2f, 0.15f, new Color(1, 0.5f, 0.4f, 1)); for (int i = 0; i < 4; i++) Fx.I.Fire1(Pos + off, new Vector3((cx - x) * 0.5f, 9 + i * 3, L.Speed - 3), 0.8f, 0.35f, new Color(1f, 0.5f, 0.3f, 0.8f));
        }
        protected IEnumerator MortarVolley(int n, float r, Vector3 off)
        {
            Snd.Play("mortar", 0.7f);
            for (int i = 0; i < n; i++) { if (i % 2 == 0) Mortar(Px + rng.R(-0.6f, 0.6f), Pz + rng.R(-0.5f, 1f), r, 1.25f, off); else Mortar(rng.R(-6.5f, 6.5f), rng.R(L.ZLo + 3, L.ZHi - 12), r, 1.25f, off); yield return 0.22f; }
        }
        protected void Minions(int n) { for (int i = 0; i < n; i++) L.Add(new Drone(L, 0, (i - (n - 1) * 0.5f) * 2.4f, L.ZHi + 2 + i, i, L.B.enemyHp)); }
        protected IEnumerator WaitFor(float s) { yield return s; }
        protected static Color H(string h) { return MeshKit.Hex(h); }
        protected static readonly Color Dk = MeshKit.Hex("191C2E"), St = MeshKit.Hex("56617F");
    }

    // ================================================================================================ 1: Rockbreaker
    public class RockBreaker : Boss
    {
        readonly Transform drill, r1, r2; float spin = 200, dashK; bool dash;
        public RockBreaker(LevelRun l) : base(l)
        {
            Part("hull", MeshCache.Get("b0", Hull), Body); drill = Part("drill", MeshCache.Get("b0d", Drill), Body); drill.localPosition = new Vector3(0, -0.1f, 2.2f);
            r1 = Part("r1", MeshCache.Get("b0r", () => Models.Rotor(1.9f, 5, H("FFC23A"))), Body); r2 = Part("r2", MeshCache.Get("b0r", null), Body); r1.localPosition = new Vector3(3.1f, 0.65f, -0.3f); r2.localPosition = new Vector3(-3.1f, 0.65f, -0.3f);
            hitC.Add(new Vector3(0, 0, 1.7f)); hitC.Add(new Vector3(0, -2.4f, 0.8f)); hitC.Add(new Vector3(2.9f, 0, 1.3f)); hitC.Add(new Vector3(-2.9f, 0, 1.3f)); T.localScale = Vector3.one * 1.05f;
        }
        static Mesh Hull()
        {
            var k = new MeshKit(); Color a = H("C8562F"), b = H("8C3A2C"), y = H("FFC23A"), e = H("FF3B4E");
            k.Col(a, 0, 0.4f); k.Loft(new[] { new Vector4(0.5f, 0.45f, 2.1f, -0.1f), new Vector4(1.0f, 0.75f, 1.4f, 0), new Vector4(1.35f, 0.9f, 0.2f, 0), new Vector4(1.2f, 0.8f, -1.2f, 0), new Vector4(0.6f, 0.45f, -2.2f, 0.1f) }, 8, 0.5f);
            k.Col(St, 0, 0.4f); k.Cyl(new Vector3(0, -0.1f, 2.0f), new Vector3(0, -0.1f, 2.35f), 0.95f, 0.85f, 12);
            k.Col(H("12203A"), 0.2f, 0.9f); k.Sphere(new Vector3(0, 0.75f, 0.5f), new Vector3(0.6f, 0.4f, 0.85f), 10, 5, 0, 90);
            for (int i = 0; i < 4; i++) { k.Col(i % 2 == 0 ? y : Dk, i % 2 == 0 ? 0.2f : 0); k.Box(new Vector3(0, 0.86f - i * 0.02f, -0.75f - i * 0.3f), new Vector3(1.7f - i * 0.1f, 0.06f, 0.3f)); }
            k.Mirror(() =>
            {
                k.Col(b, 0, 0.4f); k.Wing(1.0f, 0.9f, -0.9f, 0, 3.0f, 0.5f, -0.9f, 0.1f, 0.5f, 0.35f);
                k.Col(St, 0, 0.4f); k.Ring(new Vector3(3.1f, 0.35f, -0.3f), 1.95f, 0.16f, 22, 6); k.Col(a, 0, 0.4f); k.Cyl(new Vector3(3.1f, -0.35f, -0.3f), new Vector3(3.1f, 0.6f, -0.3f), 0.5f, 0.35f, 10);
                k.Col(Dk, 0, 0.6f); k.Cyl(new Vector3(1.75f, -0.2f, 0.4f), new Vector3(1.75f, -0.2f, 1.9f), 0.26f, 0.22f, 8); k.Col(e, 2f); k.Cyl(new Vector3(1.75f, -0.2f, 1.88f), new Vector3(1.75f, -0.2f, 1.94f), 0.18f, 0.16f, 8);
                k.Col(e, 2.2f); k.Box(new Vector3(0.55f, 0.35f, 1.62f), new Vector3(0.36f, 0.14f, 0.2f)); k.Col(y, 0.4f); k.Box(new Vector3(1.25f, 0.45f, 0), new Vector3(0.12f, 0.12f, 1.6f));
                k.Col(e, 1.6f); k.Sphere(new Vector3(5.0f, 0.35f, -0.3f), Vector3.one * 0.16f, 6, 4);
            });
            return k.Build("b0");
        }
        static Mesh Drill()
        {
            var k = new MeshKit(); float r = 0.85f, z = 0.1f;
            for (int i = 0; i < 6; i++) { float r2 = r * 0.76f, z2 = z + 0.36f; k.Col(i % 2 == 0 ? H("D5DCEB") : H("7C879F"), 0, 0.8f); k.Cyl(new Vector3(0, 0, z), new Vector3(0, 0, z2), r, r2 * 0.92f, 8); for (int j = 0; j < 3; j++) { float a = (j * 120 + i * 25) * Mathf.Deg2Rad; k.Col(H("FFC23A"), 0.5f, 0.6f); k.Box(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z + 0.12f), Vector3.one * 0.22f * r + new Vector3(0, 0, 0.1f)); } r = r2; z = z2; }
            k.Col(H("FF6A3A"), 1.8f); k.Cyl(new Vector3(0, 0, z), new Vector3(0, 0, z + 0.4f), r * 0.9f, 0, 8); return k.Build("b0d");
        }
        protected override void Animate(float dt)
        {
            r1.Rotate(0, 900 * dt, 0, Space.Self); r2.Rotate(0, -900 * dt, 0, Space.Self); drill.Rotate(0, 0, spin * dt, Space.Self); dashK = Mathf.MoveTowards(dashK, dash ? 1 : 0, dt * 4);
            // rolls on its side for the charge, so that the body really is as narrow as the red lane
            T.localRotation = Quaternion.Euler(vel.y * 0.4f, 0, -vel.x * 2.2f + Ease.InOut(dashK) * 82); float off = dashK > 0.4f ? 99 : 0; hitC[2] = new Vector3(2.9f + off, 0, 1.3f); hitC[3] = new Vector3(-2.9f - off, 0, 1.3f);
        }
        protected override IEnumerator Script()
        {
            // lanes across the river
            int n = 2 + (Phase > 0 ? 1 : 0);
            for (int k = 0; k < 2; k++) { float free = Px; for (int i = 0; i < n; i++) { float lx = i == 0 ? free : -6.2f + ((i * 4.4f + k * 2.1f + free + 20) % 12.4f); Lane(lx, 1.9f, Warn(1.25f), 0.5f); } Snd.Play("lock", 0.6f); yield return Warn(1.25f) + 0.55f; }
            tx = rng.R(-3f, 3f); yield return 0.5f;
            var f = Fan(3 + Phase, 15, new Vector3(0, 0, -2.6f), 2, L.B.bulletSpeed, 0.75f); while (f.MoveNext()) yield return f.Current;
            yield return 0.6f;
            // drill charge
            tx = Mathf.Clamp(Px, -5, 5); yield return 0.55f; spin = 1800; float lane = x; var o = Lane(lane, 4.2f, Warn(1.15f) + 0.6f, 0.05f); o.onFire = () => { o.dead = true; }; Snd.Play("drill", 0.8f); yield return Warn(1.15f) - 0.4f; dash = true; yield return 0.4f;
            float keep = moveK; moveK = 4.8f; tx = lane; tz = L.ZLo + 3.5f; Snd.Play("dive", 0.8f); yield return 0.75f; CamRig.I.Shake(0.4f); moveK = 2.6f; tz = home; yield return 1.0f; dash = false; yield return 0.3f; moveK = keep; spin = 200;
            if (Phase > 0) { Minions(3); yield return 0.8f; }
            tx = rng.R(-3f, 3f); yield return 0.5f;
        }
    }

    // ================================================================================================ 2: Icebreaker
    public class IceBreaker : Boss
    {
        readonly Transform g1, g2; float smokeT;
        public IceBreaker(LevelRun l) : base(l)
        {
            Part("hull", MeshCache.Get("b1", Hull), Body); g1 = Part("g1", MeshCache.Get("b1g", Gun), Body); g2 = Part("g2", MeshCache.Get("b1g", null), Body); g1.localPosition = new Vector3(0, 1.0f, 1.5f); g2.localPosition = new Vector3(0, 1.0f, -2.6f);
            Body.localPosition = new Vector3(0, -0.9f, 0); hitC.Add(new Vector3(0, -2.4f, 1.1f)); hitC.Add(new Vector3(0, -0.4f, 1.6f)); hitC.Add(new Vector3(0, 2.0f, 1.6f)); T.localScale = Vector3.one * 1.15f; home = l.ZHi - 10f; tz = home;
        }
        static Mesh Hull()
        {
            var k = new MeshKit(); Color a = H("D8303F"), w = H("EEF4FF"), d = H("2B3557"), e = H("FF3A66"), ice = H("8FE6FF");
            var hull = new[] { new Vector2(0, 4.6f), new Vector2(0.9f, 3.5f), new Vector2(1.7f, 1.6f), new Vector2(1.8f, -2.6f), new Vector2(1.3f, -3.6f), new Vector2(-1.3f, -3.6f), new Vector2(-1.8f, -2.6f), new Vector2(-1.7f, 1.6f), new Vector2(-0.9f, 3.5f) };
            k.Col(d, 0, 0.4f); k.Prism(hull, -1.2f, 0.0f, 1.0f); k.Col(a, 0, 0.5f); k.Prism(hull, 0.0f, 0.62f, 1.06f); k.Col(w, 0, 0.3f); var deck = new Vector2[hull.Length]; for (int i = 0; i < hull.Length; i++) deck[i] = hull[i] * 0.93f; k.Prism(deck, 0.62f, 0.72f);
            k.Col(ice, 1.1f, 0.9f); k.Tri(new Vector3(0, 0.95f, 5.3f), new Vector3(1.05f, 0.7f, 3.4f), new Vector3(0, 1.05f, 3.6f)); k.Tri(new Vector3(0, 0.95f, 5.3f), new Vector3(0, 1.05f, 3.6f), new Vector3(-1.05f, 0.7f, 3.4f)); k.Tri(new Vector3(0, 0.95f, 5.3f), new Vector3(0, -1f, 4.4f), new Vector3(1.05f, 0.7f, 3.4f)); k.Tri(new Vector3(0, 0.95f, 5.3f), new Vector3(-1.05f, 0.7f, 3.4f), new Vector3(0, -1f, 4.4f));
            k.Col(w, 0, 0.4f); k.Taper(new Vector3(0, 1.25f, -0.6f), new Vector3(2.3f, 1.1f, 1.9f), 0.9f, 0.9f); k.Taper(new Vector3(0, 2.1f, -0.5f), new Vector3(1.7f, 0.7f, 1.2f), 0.95f, 0.85f); k.Col(H("16233F"), 0.3f, 0.95f); k.Box(new Vector3(0, 2.12f, 0.08f), new Vector3(1.6f, 0.3f, 0.12f)); k.Col(e, 2f); k.Box(new Vector3(0, 1.45f, 0.36f), new Vector3(1.4f, 0.12f, 0.06f));
            k.Col(d, 0, 0.4f); k.Cyl(new Vector3(0, 1.7f, -1.3f), new Vector3(0, 3.0f, -1.45f), 0.42f, 0.38f, 10); k.Col(a, 0.1f); k.Cyl(new Vector3(0, 2.45f, -1.39f), new Vector3(0, 2.75f, -1.42f), 0.43f, 0.42f, 10);
            k.Mirror(() => { k.Col(H("FFB43A"), 0.2f); k.Box(new Vector3(1.55f, 0.95f, -1.6f), new Vector3(0.35f, 0.35f, 1.2f)); k.Col(d); for (int i = 0; i < 3; i++) k.Cyl(new Vector3(1.5f, 0.35f, -1.8f + i * 1.1f), new Vector3(2.15f, 0.35f, -1.8f + i * 1.1f), 0.16f, 0.13f, 8); k.Col(e, 2.4f); k.Sphere(new Vector3(0.7f, 2.6f, -0.3f), Vector3.one * 0.12f, 6, 4); });
            k.Col(St); k.Cyl(new Vector3(0, 2.4f, -0.6f), new Vector3(0, 3.9f, -0.6f), 0.06f, 0.04f, 5); k.Col(e, 3f); k.Sphere(new Vector3(0, 3.95f, -0.6f), Vector3.one * 0.13f, 6, 4);
            return k.Build("b1");
        }
        static Mesh Gun() { var k = new MeshKit(); k.Col(H("44527E"), 0, 0.5f); k.Cyl(new Vector3(0, -0.3f, 0), new Vector3(0, 0.15f, 0), 0.72f, 0.62f, 12); k.Taper(new Vector3(0, 0.35f, 0), new Vector3(1.0f, 0.45f, 1.0f), 0.7f, 0.7f); k.Mirror(() => { k.Col(Dk, 0, 0.6f); k.Cyl(new Vector3(0.22f, 0.35f, 0.3f), new Vector3(0.22f, 0.55f, 1.5f), 0.13f, 0.11f, 8); k.Col(H("FF3A66"), 2f); k.Cyl(new Vector3(0.22f, 0.54f, 1.46f), new Vector3(0.22f, 0.56f, 1.52f), 0.11f, 0.1f, 8); }); return k.Build("b1g"); }
        protected override void Animate(float dt)
        {
            float a = Mathf.Atan2(Px - x, -(Pz - z)) * -Mathf.Rad2Deg; Quaternion q = Quaternion.Euler(0, a, 0); g1.localRotation = Quaternion.Slerp(g1.localRotation, q, Ease.K(4, dt)); g2.localRotation = Quaternion.Slerp(g2.localRotation, q, Ease.K(3, dt));
            T.localRotation = Quaternion.Euler(Mathf.Sin(age * 1.6f) * 1.5f, -vel.x * 2.5f, Mathf.Sin(age * 1.1f) * 2.2f); smokeT -= dt; if (smokeT < 0) { smokeT = 0.09f; Fx.I.Smoke1(Pos + new Vector3(0, 2.6f, 1.6f), new Vector3(0.5f, 1.5f, L.Speed + 2), 1.2f, 1.1f, new Color(0.25f, 0.27f, 0.35f, 0.5f)); Fx.I.Splash(Pos + new Vector3(Random.Range(-0.6f, 0.6f), 0, -5f), new Color(1, 1, 1, 0.6f), 0.5f); }
        }
        protected override IEnumerator Script()
        {
            var m = MortarVolley(4 + Phase, 1.65f, new Vector3(0, 1.4f, -1.7f)); while (m.MoveNext()) yield return m.Current; tx = rng.R(-3.5f, 3.5f); yield return 1.0f;
            // ice walls: rows with one gap, the gap is shown by what is NOT red
            for (int k = 0; k < 2 + Phase; k++)
            {
                float gap = Mathf.Clamp(Px + rng.Sign * rng.R(2.2f, 4.2f), -5.2f, 5.2f), g = 1.75f, wall = 11, rowZ = Pz, w = Warn(1.55f);
                for (int s = -1; s <= 1; s += 2) { float a = gap + s * g, b = s * wall, wd = Mathf.Abs(b - a); var o = L.Zones.Rect((a + b) * 0.5f, rowZ, wd, 3.0f, 0, w, 0.45f); o.owner = this; o.onFire = () => IceBurst(o); }
                Snd.Play("lock", 0.6f); yield return w * 0.9f;
            }
            yield return 0.7f; tx = Mathf.Clamp(Px, -4, 4); var f = Fan(5 + Phase, 13, new Vector3(0, 0, -4.4f), 1 + Phase, L.B.bulletSpeed * 0.95f, 0.8f); while (f.MoveNext()) yield return f.Current; yield return 0.9f;
            for (int i = 0; i < 3; i++) { Lane(Px, 2.0f, Warn(1.1f), 0.35f); Snd.Play("lock", 0.5f); yield return 1.05f; } yield return 0.9f;
        }
        void IceBurst(Zone o) { for (int i = 0; i < o.w * 1.6f; i++) { Vector3 p = L.ToWorld(o.x + Random.Range(-0.5f, 0.5f) * o.w, o.z + Random.Range(-0.5f, 0.5f) * o.h); Fx.I.Spark(p, new Color(0.6f, 0.95f, 1f), 3, 7); Fx.I.Smoke1(p, Vector3.up * 3, 1.3f, 0.5f, new Color(0.85f, 0.97f, 1f, 0.7f)); } Snd.Play("ice", 0.7f, 1, 0.05f); }
    }

    // ================================================================================================ 3: Gold Scorpion
    public class Scorpion : Boss
    {
        readonly Transform clawL, clawR; readonly Transform[] legs = new Transform[6]; readonly Transform[] tail = new Transform[6]; float clawAnim, tailWhip; int clawSide;
        public Scorpion(LevelRun l) : base(l)
        {
            Part("body", MeshCache.Get("b2", BodyMesh), Body);
            clawL = Part("cl", MeshCache.Get("b2c", Claw), Body); clawR = Part("cr", MeshCache.Get("b2c", null), Body); clawR.localScale = new Vector3(-1, 1, 1);
            for (int i = 0; i < 6; i++) { legs[i] = Part("leg", MeshCache.Get("b2l", Leg), Body); int s = i % 2 == 0 ? 1 : -1; legs[i].localPosition = new Vector3(s * 1.1f, 0, 0.9f - (i / 2) * 1.0f); legs[i].localScale = new Vector3(s, 1, 1); }
            for (int i = 0; i < 6; i++) { int j = i; tail[i] = Part("tail", MeshCache.Get("b2t" + (i == 5 ? "s" : ""), () => Tail(j == 5)), Body); }
            hitC.Add(new Vector3(0, 0, 1.6f)); hitC.Add(new Vector3(0, -1.7f, 1.1f)); hitC.Add(new Vector3(2.4f, -2.2f, 0.9f)); hitC.Add(new Vector3(-2.4f, -2.2f, 0.9f)); T.localScale = Vector3.one * 1.12f;
        }
        static readonly Color G = MeshKit.Hex("E9A92B"), G2 = MeshKit.Hex("B26B1C"), Ey = MeshKit.Hex("FF2E5B");
        static Mesh BodyMesh()
        {
            var k = new MeshKit(); k.Col(G, 0, 0.8f); k.Loft(new[] { new Vector4(0.45f, 0.3f, 2.2f, 0.05f), new Vector4(1.15f, 0.6f, 1.5f, 0.1f), new Vector4(1.35f, 0.75f, 0.4f, 0.15f), new Vector4(1.15f, 0.65f, -0.8f, 0.15f), new Vector4(0.7f, 0.45f, -1.8f, 0.15f), new Vector4(0.4f, 0.3f, -2.4f, 0.2f) }, 10);
            for (int i = 0; i < 4; i++) { k.Col(G2, 0, 0.7f); k.Loft(new[] { new Vector4(1.36f - i * 0.13f, 0.77f - i * 0.06f, 0.55f - i * 0.7f, 0.18f), new Vector4(1.38f - i * 0.13f, 0.80f - i * 0.06f, 0.38f - i * 0.7f, 0.18f), new Vector4(1.3f - i * 0.13f, 0.72f - i * 0.06f, 0.25f - i * 0.7f, 0.18f) }, 10); }
            k.Mirror(() => { k.Col(Ey, 2.4f); k.Sphere(new Vector3(0.42f, 0.42f, 1.85f), new Vector3(0.2f, 0.14f, 0.2f), 8, 5); k.Sphere(new Vector3(0.75f, 0.4f, 1.5f), new Vector3(0.12f, 0.1f, 0.12f), 8, 5); k.Col(Dk); k.Cyl(new Vector3(0.2f, 0, 2.1f), new Vector3(0.12f, -0.05f, 2.6f), 0.14f, 0.02f, 6); });
            k.Col(H("45F0FF"), 1.6f); k.Box(new Vector3(0, 0.93f, 0.3f), new Vector3(0.22f, 0.08f, 1.3f)); return k.Build("b2");
        }
        static Mesh Claw()
        {
            var k = new MeshKit(); k.Col(G2, 0, 0.7f); k.Cyl(new Vector3(0.9f, 0.1f, 1.2f), new Vector3(2.2f, 0.25f, 1.6f), 0.3f, 0.26f, 8); k.Cyl(new Vector3(2.2f, 0.25f, 1.6f), new Vector3(2.4f, 0.15f, 2.4f), 0.28f, 0.34f, 8); k.Col(G, 0, 0.8f); k.Sphere(new Vector3(2.2f, 0.25f, 1.6f), Vector3.one * 0.4f, 8, 5);
            k.Push(new Vector3(2.4f, 0, 0)); k.Loft(new[] { new Vector4(0.5f, 0.4f, 3.2f, 0.15f), new Vector4(0.62f, 0.45f, 2.7f, 0.15f), new Vector4(0.3f, 0.3f, 2.2f, 0.15f) }, 8); k.Pop();
            k.Col(G, 0, 0.8f); k.Prism(new[] { new Vector2(2.85f, 3.1f), new Vector2(2.6f, 3.1f), new Vector2(2.62f, 3.9f), new Vector2(2.35f, 4.7f), new Vector2(2.95f, 4.0f) }, 0, 0.35f, 0.9f); k.Prism(new[] { new Vector2(2.3f, 3.1f), new Vector2(1.95f, 3.1f), new Vector2(1.8f, 3.9f), new Vector2(2.2f, 4.6f), new Vector2(2.12f, 3.9f) }, 0, 0.35f, 0.9f);
            k.Col(Ey, 1.8f); k.Box(new Vector3(2.4f, 0.55f, 2.8f), new Vector3(0.5f, 0.06f, 0.14f)); return k.Build("b2c");
        }
        static Mesh Leg() { var k = new MeshKit(); k.Col(G2, 0, 0.6f); k.Cyl(Vector3.zero, new Vector3(1.3f, 0.75f, 0), 0.2f, 0.15f, 6); k.Col(G, 0, 0.7f); k.Sphere(new Vector3(1.3f, 0.75f, 0), Vector3.one * 0.21f, 6, 4); k.Cyl(new Vector3(1.3f, 0.75f, 0), new Vector3(2.3f, -1.6f, 0.1f), 0.15f, 0.04f, 6); return k.Build("b2l"); }
        static Mesh Tail(bool sting) { var k = new MeshKit(); if (!sting) { k.Col(G, 0, 0.8f); k.Sphere(Vector3.zero, new Vector3(0.45f, 0.38f, 0.5f), 9, 6); k.Col(G2, 0, 0.6f); k.Ring(Vector3.zero, 0.42f, 0.09f, 12, 5); } else { k.Col(Dk, 0, 0.7f); k.Sphere(Vector3.zero, Vector3.one * 0.55f, 9, 6); k.Col(Ey, 2.6f); k.Cyl(new Vector3(0, 0, 0.35f), new Vector3(0, -0.25f, 1.25f), 0.26f, 0.0f, 8); k.Sphere(new Vector3(0, 0.3f, 0), Vector3.one * 0.35f, 8, 5); } return k.Build("b2t"); }
        protected override void Animate(float dt)
        {
            for (int i = 0; i < 6; i++) { float p = age * 7 + (i % 2 == 0 ? 0 : Mathf.PI) + (i / 2) * 1.2f; int s = i % 2 == 0 ? 1 : -1; legs[i].localRotation = Quaternion.Euler(0, s * (Mathf.Sin(p) * 14 + (i / 2 - 1) * 22), Mathf.Max(0, Mathf.Cos(p)) * 12 * s); }
            clawAnim = Mathf.MoveTowards(clawAnim, 0, dt * 1.6f); float c = Mathf.Sin(clawAnim * Mathf.PI);
            clawL.localRotation = Quaternion.Euler(0, Mathf.Sin(age * 1.5f) * 5 + (clawSide > 0 ? c * -16 : 0), 0); clawR.localRotation = Quaternion.Euler(0, -Mathf.Sin(age * 1.5f + 1) * 5 + (clawSide < 0 ? c * 16 : 0), 0); clawL.localPosition = new Vector3(0, 0, clawSide > 0 ? c * 2.4f : 0); clawR.localPosition = new Vector3(0, 0, clawSide < 0 ? c * 2.4f : 0);
            tailWhip = Mathf.MoveTowards(tailWhip, 0, dt);
            for (int i = 0; i < 6; i++) { float t = i / 5f, a = Mathf.Lerp(-0.35f, 2.35f, t); tail[i].localPosition = new Vector3(Mathf.Sin(age * 1.7f + t * 2.2f) * 0.55f * t, 0.3f + Mathf.Sin(a) * 1.9f + 0.4f * t, -2.0f - Mathf.Cos(a) * 1.35f + 0.6f * t); if (i == 5) tail[i].localRotation = Quaternion.Euler(25, 0, 0); }
        }
        protected override IEnumerator Script()
        {
            // claw strikes: one half of the river, then the other
            for (int k = 0; k < 2 + (Phase > 1 ? 1 : 0); k++) { int s = Px >= x ? 1 : -1; float w = Warn(1.2f); var o = L.Zones.Rect(s * 4.7f + x * 0.3f, 0, 8.2f, 40, 0, w, 0.32f); o.owner = this; Snd.Play("lock", 0.6f); clawSide = -s; yield return w - 0.12f; clawAnim = 1; Snd.Play("dive", 0.7f); yield return 0.75f; }
            yield return 0.5f; tx = rng.R(-3f, 3f);
            var f = Fan(5, 12, new Vector3(0, 0, -2.4f), 2 + Phase, L.B.bulletSpeed, 0.75f); while (f.MoveNext()) yield return f.Current; yield return 0.8f;
            // tail beam, stops just past the middle so the far side stays safe: the first line shows the start, ghost lines show how far it will turn
            tx = 0; yield return 0.7f; int dir = rng.F < 0.5f ? 1 : -1; float from = -34 * dir, sw = 38 * dir, warn = Warn(1.5f); var z0 = FromBoss(new Vector3(0, 0, -1.4f), 1.5f, from, warn, 1.9f, sw); float t = 0; Snd.Play("lock", 0.7f);
            while (t < warn) { AimLines(6, sw / 6f, new Vector3(0, 0, -1.4f), from + sw * 0.5f, 0.15f + 0.35f * t / warn); t += 0.05f; yield return 0.05f; } ClearAims(); yield return 2.1f;
            if (Phase > 0) { var m = MortarVolley(5, 1.6f, new Vector3(0, 2.4f, 0)); while (m.MoveNext()) yield return m.Current; yield return 0.8f; }
        }
    }

    // ================================================================================================ 4: Ember Serpent
    public class Serpent : Boss
    {
        const int N = 13; readonly Transform[] seg = new Transform[N]; readonly List<Vector2> trail = new List<Vector2>(); Vector2 head, dirV = Vector2.down; float swim; bool coil; Vector2 coilP; readonly Queue<Vector2> way = new Queue<Vector2>(); float speed = 8;
        public Serpent(LevelRun l) : base(l)
        {
            for (int i = 0; i < N; i++) { int j = i; string key = i == 0 ? "b3h" : i == N - 1 ? "b3t" : "b3b"; seg[i] = Part("seg", MeshCache.Get(key, () => j == 0 ? Head() : BodySeg(j == N - 1)), T); hitC.Add(new Vector3(0, 0, i == 0 ? 1.15f : 0.85f)); }
            head = new Vector2(0, l.ZHi + 6); for (int i = 0; i < 200; i++) trail.Add(head + new Vector2(0, i * 0.2f)); T.localScale = Vector3.one;
        }
        static readonly Color R1 = MeshKit.Hex("3A2230"), R2 = MeshKit.Hex("5A2E38"), Hot = MeshKit.Hex("FF7A22"), Ey = MeshKit.Hex("FF2BC2");
        static Mesh Head()
        {
            var k = new MeshKit(); k.Col(R1, 0, 0.6f); k.Loft(new[] { new Vector4(0.42f, 0.24f, 2.0f, -0.1f), new Vector4(0.8f, 0.45f, 1.3f, 0), new Vector4(1.15f, 0.68f, 0.3f, 0.05f), new Vector4(0.95f, 0.6f, -0.7f, 0), new Vector4(0.6f, 0.45f, -1.1f, 0) }, 8, 0.2f);
            k.Mirror(() => { k.Col(Ey, 2.8f); k.Sphere(new Vector3(0.6f, 0.4f, 0.95f), new Vector3(0.2f, 0.17f, 0.28f), 8, 5); k.Col(H("F3DCC0"), 0.05f, 0.6f); k.Cyl(new Vector3(0.7f, 0.45f, -0.1f), new Vector3(1.25f, 0.95f, -1.2f), 0.22f, 0.02f, 7); k.Cyl(new Vector3(0.3f, -0.15f, 1.9f), new Vector3(0.36f, -0.35f, 2.35f), 0.1f, 0.0f, 5); k.Col(Hot, 1.6f); k.Wing(0.9f, 0.3f, -0.5f, 0.05f, 1.6f, -0.3f, -0.8f, 0.2f, 0.1f, 0.03f); });
            k.Col(Hot, 1.9f); k.Box(new Vector3(0, 0.66f, 0.2f), new Vector3(0.22f, 0.12f, 1.2f)); k.Box(new Vector3(0, -0.02f, 1.98f), new Vector3(0.6f, 0.1f, 0.12f)); return k.Build("b3h");
        }
        static Mesh BodySeg(bool tail)
        {
            var k = new MeshKit(); float s = tail ? 0.6f : 1f; k.Col(R2, 0, 0.6f); k.Loft(new[] { new Vector4(0.5f * s, 0.4f * s, 0.75f), new Vector4(0.86f * s, 0.62f * s, 0.25f), new Vector4(0.8f * s, 0.58f * s, -0.35f), new Vector4(0.5f * s, 0.4f * s, tail ? -1.4f : -0.75f) }, 8, 0.15f);
            k.Col(Hot, 1.7f); k.Ring(new Vector3(0, 0, 0), 0.01f, 0.01f, 3, 3); k.Loft(new[] { new Vector4(0.52f * s, 0.42f * s, 0.78f), new Vector4(0.56f * s, 0.46f * s, 0.70f), new Vector4(0.5f * s, 0.4f * s, 0.62f) }, 8); k.Col(R1, 0, 0.5f); k.Cyl(new Vector3(0, 0.5f * s, 0.2f), new Vector3(0, 1.15f * s, -0.35f), 0.2f * s, 0.0f, 5);
            k.Mirror(() => { k.Cyl(new Vector3(0.7f * s, 0.1f, 0.1f), new Vector3(1.3f * s, 0.3f, -0.4f), 0.16f * s, 0.0f, 5); }); return k.Build("b3b");
        }
        protected override void Move(float dt)
        {
            Vector2 goal;
            if (coil) goal = coilP + new Vector2(Mathf.Cos(age * 6), Mathf.Sin(age * 6)) * 0.45f;       // waits exactly at the start of the drawn path
            else if (way.Count > 0) { goal = way.Peek(); if ((goal - head).magnitude < 0.9f) { way.Dequeue(); if (way.Count > 0) goal = way.Peek(); } }
            else { swim += dt * (0.75f + Phase * 0.15f); goal = new Vector2(Mathf.Sin(swim) * 5.0f, home + Mathf.Sin(swim * 2) * 1.8f); }
            Vector2 d = goal - head; float sp = way.Count > 0 ? speed : Mathf.Min(8.5f, 2 + d.magnitude * 3); float turn = way.Count > 0 ? (speed > 20 ? 45f : 9f) : 4f;     // in the dive it must stay on the drawn line, no wide corners
            dirV = Vector2.Lerp(dirV, d.normalized, Ease.K(turn, dt)); if (dirV.sqrMagnitude < 0.01f) dirV = d.normalized; dirV.Normalize(); head += dirV * sp * dt;
            x = head.x; z = head.y; Pos = L.ToWorld(x, z);
            if ((trail[0] - head).magnitude > 0.12f) { trail.Insert(0, head); if (trail.Count > 260) trail.RemoveAt(trail.Count - 1); }
        }
        Vector2 At(float dist)
        {
            float a = 0; Vector2 p = head; for (int i = 0; i < trail.Count; i++) { float q = (trail[i] - p).magnitude; if (a + q >= dist) return Vector2.Lerp(p, trail[i], (dist - a) / Mathf.Max(q, 1e-4f)); a += q; p = trail[i]; } return p;
        }
        protected override void Animate(float dt)
        {
            for (int i = 0; i < N; i++)
            {
                Vector2 p = At(i * 1.32f), q = At(Mathf.Max(0, i * 1.32f - 0.6f)); if (i == 0) q = head + dirV; Vector2 f = q - p; if (f.sqrMagnitude < 1e-4f) f = dirV; float s = i == 0 ? 1.15f : Mathf.Lerp(1.1f, 0.62f, i / (float)N);
                seg[i].position = L.ToWorld(p.x, p.y, Mathf.Sin(age * 3 - i * 0.6f) * 0.25f - (Dying ? 0.4f : 0)); seg[i].rotation = Quaternion.LookRotation(new Vector3(f.x, 0, f.y)); seg[i].localScale = Vector3.one * s; hitC[i] = new Vector3(p.x - x, p.y - z, (i == 0 ? 1.1f : 0.8f) * s);
                if (Random.value < dt * 1.6f) Fx.I.Fire1(seg[i].position, new Vector3(0, 2, L.Speed), 0.9f, 0.5f, new Color(1f, 0.45f, 0.15f, 0.55f));
            }
        }
        /// marks a leg of the dive: counts down to the moment the head starts, then stays red until the tail is through
        void Path(Vector2 a, Vector2 b, float w, float warn, float live) { Vector2 d = b - a; float ang = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; var o = L.Zones.Rect((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, w, d.magnitude + 3.4f, ang, warn, live); o.owner = this; o.track = true; }
        protected override IEnumerator Script()
        {
            var m = MortarVolley(4 + Phase * 2, 1.6f, new Vector3(0, 1, 0)); while (m.MoveNext()) yield return m.Current; yield return 1.0f;
            // dive through the screen along a shown path
            int c = 1 + (Phase > 0 ? 1 : 0);
            for (int k = 0; k < c; k++)
            {
                float side = rng.Sign; Vector2 a = new Vector2(side * 5.5f, L.ZHi - 5), b = new Vector2(Mathf.Clamp(Px, -5, 5), Pz), e = new Vector2(-side * 6.0f, L.ZLo + 1); way.Clear(); speed = 13; way.Enqueue(a); float g = 0; while (way.Count > 0 && g < 2.2f) { g += 0.05f; yield return 0.05f; } a = head; b = new Vector2(Mathf.Clamp(Px, -5, 5), Pz);
                float w = Warn(1.15f); float body = N * 1.32f, l1 = (b - a).magnitude, l2 = (e - b).magnitude; Path(a, b, 3.1f, w, (l1 + body) / 27f); Path(b, e, 3.1f, w, (l1 + l2 + body) / 27f); Snd.Play("lock", 0.7f); Vector2 hold = head; coilP = hold; coil = true; yield return w; coil = false; way.Clear(); speed = 27; Snd.Play("roar", 0.8f); way.Enqueue(b); way.Enqueue(e); way.Enqueue(new Vector2(-side * 11.5f, L.ZLo + 8)); way.Enqueue(new Vector2(-side * 10.5f, L.ZHi - 4)); g = 0; while (way.Count > 1 && g < 3.5f) { g += 0.05f; yield return 0.05f; } speed = 15; g = 0; while (way.Count > 0 && g < 2) { g += 0.05f; yield return 0.05f; }
            }
            yield return 0.8f; for (int i = 0; i < 2 + Phase; i++) { var f = Fan(3 + Phase, 16, new Vector3(0, 0, -1.2f), 1, L.B.bulletSpeed, 0.6f); while (f.MoveNext()) yield return f.Current; yield return 0.45f; }
            // lava jets
            for (int i = 0; i < 3 + Phase; i++) { var o = Lane(i == 0 ? Px : -6 + ((i * 3.7f + Px + 20) % 12f), 1.8f, Warn(1.25f), 0.55f); yield return 0.28f; } yield return 1.7f;
        }
    }

    // ================================================================================================ 5: Night Admiral
    public class Admiral : Boss
    {
        readonly Transform[] tur = new Transform[4]; readonly Transform core; static readonly Vector3[] TP = { new Vector3(2.5f, 0.55f, 0.9f), new Vector3(-2.5f, 0.55f, 0.9f), new Vector3(4.3f, 0.35f, -0.6f), new Vector3(-4.3f, 0.35f, -0.6f) }; readonly Transform[] fans = new Transform[2];
        public Admiral(LevelRun l) : base(l)
        {
            Part("hull", MeshCache.Get("b4", Hull), Body); core = Part("core", MeshCache.Get("b4c", Core), Body); core.localPosition = new Vector3(0, 0.55f, 1.0f);
            for (int i = 0; i < 4; i++) { tur[i] = Part("t", MeshCache.Get("b4t", () => Models.TurretHead(H("7E8CC4"), H("FF3F5E"), 0)), Body); tur[i].localPosition = TP[i]; }
            for (int i = 0; i < 2; i++) { fans[i] = Part("f", MeshCache.Get("b4f", () => Models.Rotor(1.25f, 6, H("36E6FF"))), Body); fans[i].localPosition = new Vector3(i == 0 ? 3.4f : -3.4f, 0.1f, -2.2f); }
            hitC.Add(new Vector3(0, -1.4f, 1.5f)); hitC.Add(new Vector3(0, 0.9f, 1.8f)); hitC.Add(new Vector3(2.8f, -0.3f, 1.4f)); hitC.Add(new Vector3(-2.8f, -0.3f, 1.4f)); hitC.Add(new Vector3(4.7f, 0.8f, 1.0f)); hitC.Add(new Vector3(-4.7f, 0.8f, 1.0f)); T.localScale = Vector3.one * 1.12f; home = l.ZHi - 9f; tz = home;
        }
        static Mesh Hull()
        {
            var k = new MeshKit(); Color a = H("2A3260"), b = H("414D8C"), w = H("C9D3F5"), e = H("FF3F5E"), g = H("36E6FF"), y = H("FFC24A");
            k.Col(a, 0, 0.6f); k.Loft(new[] { new Vector4(0.15f, 0.15f, 4.0f, -0.1f), new Vector4(0.8f, 0.5f, 2.9f), new Vector4(1.5f, 0.75f, 1.2f), new Vector4(1.7f, 0.85f, -0.6f), new Vector4(1.3f, 0.7f, -2.4f), new Vector4(0.7f, 0.45f, -3.2f, 0.1f) }, 8, 0.35f);
            k.Col(b, 0, 0.5f); k.Taper(new Vector3(0, 1.1f, -1.2f), new Vector3(1.6f, 0.9f, 1.9f), 0.8f, 0.75f); k.Taper(new Vector3(0, 1.85f, -1.25f), new Vector3(1.0f, 0.65f, 1.0f), 0.85f, 0.8f); k.Col(y, 2f); k.Box(new Vector3(0, 1.88f, -0.76f), new Vector3(0.8f, 0.16f, 0.08f)); k.Box(new Vector3(0, 1.15f, -0.27f), new Vector3(1.1f, 0.12f, 0.08f));
            k.Col(St); k.Cyl(new Vector3(0, 2.1f, -1.4f), new Vector3(0, 3.1f, -1.4f), 0.07f, 0.04f, 5); k.Col(e, 3f); k.Sphere(new Vector3(0, 3.15f, -1.4f), Vector3.one * 0.14f, 6, 4);
            k.Mirror(() =>
            {
                k.Col(b, 0, 0.5f); k.Wing(1.2f, 1.9f, -1.6f, 0, 3.4f, 0.9f, -1.3f, 0.05f, 0.7f, 0.45f); k.Col(a, 0, 0.6f); k.Wing(3.4f, 0.9f, -1.3f, 0.05f, 5.6f, -0.9f, -1.8f, 0.0f, 0.45f, 0.15f);
                k.Col(g, 2f); k.Wing(1.3f, 1.98f, 1.84f, 0.04f, 3.4f, 0.98f, 0.86f, 0.09f, 0.1f, 0.1f); k.Wing(3.4f, 0.98f, 0.86f, 0.09f, 5.6f, -0.84f, -0.96f, 0.02f, 0.1f, 0.06f);
                k.Col(e, 2.4f); k.Sphere(new Vector3(5.6f, 0, -1.35f), Vector3.one * 0.17f, 6, 4); k.Col(St, 0, 0.5f); k.Ring(new Vector3(3.4f, 0.1f, -2.2f), 1.32f, 0.14f, 18, 6); k.Col(w, 0, 0.4f); k.Box(new Vector3(1.5f, 0.62f, 0.2f), new Vector3(0.14f, 0.08f, 2.4f));
                k.Col(Dk); k.Cyl(new Vector3(0.6f, 0.15f, -2.9f), new Vector3(0.6f, 0.15f, -3.5f), 0.35f, 0.3f, 10); k.Col(H("9FE8FF"), 2.4f); k.Cyl(new Vector3(0.6f, 0.15f, -3.45f), new Vector3(0.6f, 0.15f, -3.55f), 0.24f, 0.22f, 10);
            });
            return k.Build("b4");
        }
        static Mesh Core() { var k = new MeshKit(); k.Col(H("454F86"), 0, 0.5f); k.Cyl(Vector3.zero, new Vector3(0, 0.3f, 0), 0.95f, 0.85f, 14); k.Col(H("FF3F5E"), 2.4f); k.Sphere(new Vector3(0, 0.3f, 0), new Vector3(0.62f, 0.45f, 0.62f), 12, 5, 0, 90); k.Col(H("FFE3C0"), 2.4f); k.Sphere(new Vector3(0, 0.55f, 0), new Vector3(0.26f, 0.28f, 0.26f), 8, 5, 0, 90); return k.Build("b4c"); }
        protected override void Animate(float dt)
        {
            for (int i = 0; i < 4; i++) { Vector3 w = tur[i].position; Vector3 d = L.P.Pos - w; d.y = 0; tur[i].rotation = Quaternion.Slerp(tur[i].rotation, Quaternion.LookRotation(d.sqrMagnitude < 0.1f ? Vector3.back : d), Ease.K(4, dt)); }
            fans[0].Rotate(0, 1000 * dt, 0, Space.Self); fans[1].Rotate(0, -1000 * dt, 0, Space.Self); core.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(age * 6)); T.localRotation = Quaternion.Euler(Mathf.Sin(age * 0.9f) * 2, 0, -vel.x * 2f + Mathf.Sin(age * 0.7f) * 2.5f);
        }
        Vector3 Off(int i) { return new Vector3(-TP[i].x, 0, -TP[i].z) * 1.12f; }
        protected override void OnPhase(int p) { Fx.I.Explode(Pos + new Vector3(p == 1 ? 4 : -4, 0.4f, 0), 1.6f, L.B.eye, L.B.enemy); Minions(4); }
        protected override IEnumerator Script()
        {
            // turret volley: pairs of aimed fans
            for (int k = 0; k < 2; k++) { var f = Fan(3 + Phase, 14, Off(k == 0 ? 0 : 1), 2, L.B.bulletSpeed, 0.65f); while (f.MoveNext()) yield return f.Current; yield return 0.3f; }
            yield return 0.6f;
            // lane grid with safe gaps that shift by half a step
            for (int k = 0; k < 2 + (Phase > 1 ? 1 : 0); k++) { float w = Warn(1.3f), st = 4.1f, o0 = k % 2 == 0 ? 0 : st * 0.5f; for (float q = -8.2f + o0; q <= 8.3f; q += st) Lane(q, 1.95f, w, 0.45f); Snd.Play("lock", 0.7f); yield return w + 0.5f; }
            tx = rng.R(-2.5f, 2.5f); yield return 0.4f; var m = MortarVolley(5 + Phase * 2, 1.65f, new Vector3(0, 1, 0)); while (m.MoveNext()) yield return m.Current; yield return 1.0f;
            // scissors: two beams close in from both sides and stop before the middle
            tx = 0; yield return 0.7f; float wn = Warn(1.5f); FromBoss(Off(2), 1.3f, 26, wn, 1.7f, -27); FromBoss(Off(3), 1.3f, -26, wn, 1.7f, 27); float t = 0; Snd.Play("lock", 0.7f);
            while (t < wn) { float kk = 0.15f + 0.3f * t / wn; AimLines(1, 0, Off(2), -1, kk); t += 0.05f; yield return 0.05f; } ClearAims(); yield return 1.0f;
            if (Phase > 0) { Mortar(Px, Pz, 1.6f, 1.2f, Vector3.zero); } yield return 1.1f;
            // core ring: a circle of shots with one marked hole
            int nn = 22; float hole = AngleToPlayer(Vector3.zero) + rng.R(-25, 25), wr = Warn(0.9f); t = 0; while (t < wr) { AimLines(2, 30, Vector3.zero, hole, 0.3f + 0.7f * t / wr); t += 0.04f; yield return 0.04f; } ClearAims();
            for (int r = 0; r < 1 + Phase; r++) { for (int i = 0; i < nn; i++) { float a = i * 360f / nn; if (Mathf.Abs(Mathf.DeltaAngle(a, hole)) < 17) continue; L.Shots.Enemy(Pos, Quaternion.Euler(0, a, 0) * Vector3.back * L.B.bulletSpeed * 0.8f, 1.1f); } Snd.Play("eshot", 0.8f, 0.7f); yield return 0.5f; }
            yield return 1.0f;
        }
    }
}
