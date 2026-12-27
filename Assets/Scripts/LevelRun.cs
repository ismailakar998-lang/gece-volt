using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public enum RunState { Intro, Fly, Boss, Won, Lost }
    public enum LossKind { Hits, Shore, Energy }

    /// One attempt at one level. Owns every entity and all rules.
    public class LevelRun : MonoBehaviour
    {
        public static LevelRun I;
        public Biome B; public River River; public Scenery Scenery; public Rng Rng;
        public RunState State = RunState.Intro;
        public float Scroll, Speed, Dz, T, StateT, SlowMo;
        public float BrakeAmt; public bool BrakeHeld;
        public Player P; public Boss Boss; public Bot Bot;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public ShotPool Shots; public ZonePool Zones; public PickupPool Picks;
        // screen window on the flight plane, relative to Scroll
        public float ZLo, ZHi, WLo, WHi;
        // statistics
        public int Coins, CoinsPlaced, CoinsTaken, Kills, LivesLost, Score, HitsTaken, StripsTouched;
        public LossKind Loss; public int Stars, Bonus; public bool Record;
        public Action<LevelRun> OnFinished;
        public Action<string, string> OnToast;      // text, icon
        public Action<string> OnHint;
        bool finishedSent;

        struct Ev { public float z; public int type; public float x; public int a; }   // authored things along the course
        readonly List<Ev> evs = new List<Ev>(); int evi;
        float waveT, heliZ, dangerT; int waveN;
        int partTry; readonly List<int> partsLeft = new List<int> { 0, 1, 2 };
        float hitstop;

        public float Progress { get { return Mathf.Clamp01(Scroll / River.Len); } }
        public bool Live { get { return State == RunState.Fly || State == RunState.Boss; } }

        public static LevelRun Create(int level, int plane, int seed)
        {
            var g = new GameObject("level" + level);
            var l = g.AddComponent<LevelRun>();
            l.Setup(level, plane, seed);
            return l;
        }

        void Setup(int level, int plane, int seed)
        {
            I = this;
            B = Biome.Get(level); Rng = new Rng(seed * 101 + level * 7 + 3);
            River = new River(B, level * 10 + 4);          // the course itself is always the same, so it can be learned
            Scenery = new Scenery(B, River, level * 10 + 4, transform);
            Shots = new ShotPool(this); Zones = new ZonePool(this); Picks = new PickupPool(this);
            Speed = B.speed;
            CamRig.I.Bind(this);
            P = new Player(this, plane);
            Author();
            waveT = 3.0f; heliZ = 110;
            if (Args.SkipToBoss) { Scroll = River.Len - 30; while (evi < evs.Count && evs[evi].z < Scroll + ZHi) evi++; P.Reset(); for (int i = 0; i < 3; i++) P.GivePart(i, true); partsLeft.Clear(); }
            Scenery.Tick(CamRig.I.CamZ);
            Fx.I.Clear();
        }

        // ------------------------------------------------------------------ course layout
        void Author()
        {
            var rg = new Rng(B.index * 331 + 17);
            // charge strips: first one early so that the player learns it
            float z = B.index == 0 ? 62 : 70; int n = 0;
            while (z < River.Len + 2000)
            {
                evs.Add(new Ev { z = z, type = 1, x = rg.R(-0.75f, 0.75f), a = n++ });
                z += z > River.Len ? 62 : B.stripGap * rg.R(0.85f, 1.15f);
            }
            // coins
            for (z = 34; z < River.Len - 12; z += rg.R(20, 30)) evs.Add(new Ev { z = z, type = 2, x = rg.R(-0.8f, 0.8f), a = rg.I(0, 4) });
            // turrets on alternating banks
            int side = rg.F < 0.5f ? -1 : 1;
            for (z = B.index == 0 ? 120 : 80; z < River.Len - 25; z += B.turretGap * rg.R(0.7f, 1.3f)) { evs.Add(new Ev { z = z, type = 3, a = side }); side = rg.P(0.75f) ? -side : side; }
            // parts
            evs.Add(new Ev { z = River.Len * 0.16f, type = 4, a = 0 });
            evs.Add(new Ev { z = River.Len * 0.38f, type = 4, a = 1 });
            evs.Add(new Ev { z = River.Len * 0.60f, type = 4, a = 2 });
            evs.Add(new Ev { z = River.Len * 0.76f, type = 4, a = 3 });      // second chance for a missed part
            evs.Add(new Ev { z = River.Len * 0.88f, type = 4, a = 3 });
            if (B.index < 2) evs.Add(new Ev { z = River.Len * 0.52f, type = 5 }); else { evs.Add(new Ev { z = River.Len * 0.34f, type = 5 }); evs.Add(new Ev { z = River.Len * 0.67f, type = 5 }); }
            evs.Add(new Ev { z = River.Len * 0.965f, type = 5 });
            if (B.mineGap > 0) for (z = 100; z < River.Len - 40; z += B.mineGap * rg.R(0.7f, 1.3f)) evs.Add(new Ev { z = z, type = 6, x = rg.R(-0.6f, 0.6f), a = rg.I(1, 4) });
            evs.Sort((a, b) => a.z.CompareTo(b.z));
        }

        void SpawnEvents()
        {
            while (evi < evs.Count && evs[evi].z < Scroll + ZHi + 6)
            {
                var e = evs[evi++];
                float c = River.Center(e.z), h = River.Half(e.z);
                switch (e.type)
                {
                    case 1:
                    {
                        float len = Mathf.Lerp(15f, 12f, B.index / 4f), w = 2.5f;
                        Picks.Strip(e.z, len, w, e.x);
                        break;
                    }
                    case 2:
                    {
                        if (State != RunState.Fly) break;
                        int k = 5 + e.a % 3; float x0 = c + e.x * (h - 1.6f);
                        for (int i = 0; i < k; i++)
                        {
                            float zz = e.z + i * 1.5f, x = e.a == 0 ? x0 + Mathf.Sin(i * 0.9f) * 1.6f : e.a == 1 ? x0 + (i - k * 0.5f) * 0.8f : e.a == 2 ? x0 - (i - k * 0.5f) * 0.8f : x0;
                            Picks.Coin(new Vector3(River.FreeX(x, zz, 1.15f), 0, zz), Vector3.zero, true); CoinsPlaced++;
                        }
                        break;
                    }
                    case 3: Add(new Turret(this, e.z, e.a)); break;
                    case 4:
                    {
                        if (partsLeft.Count == 0) break;
                        int part = e.a < 3 && partsLeft.Contains(e.a) ? e.a : partsLeft[0];
                        Picks.Part(part, new Vector3(c, 0, e.z)); break;
                    }
                    case 5: if (P.Lives < 3) Picks.Heart(new Vector3(c + e.x, 0, e.z)); break;
                    case 6:
                        if (State != RunState.Fly) break;
                        for (int i = 0; i < e.a; i++) Add(new Mine(this, new Vector3(River.FreeX(c + e.x * h + (i - 1) * 2.2f, e.z + i * 1.8f, 1.1f), 0, e.z + i * 1.8f)));
                        break;
                }
            }
        }
        public void PartTaken(int p) { partsLeft.Remove(p); }

        public Enemy Add(Enemy e) { Enemies.Add(e); return e; }

        // ------------------------------------------------------------------ enemy waves run on time, not on distance:
        // that is what makes the brake a trade-off
        void Waves(float dt)
        {
            waveT -= dt;
            if (waveT <= 0 && Scroll < River.Len - 30)
            {
                waveT = B.waveGap * Rng.R(0.85f, 1.15f); waveN++;
                int L = B.index; float r = Rng.F; float hp = B.enemyHp;
                if (waveN <= 2 && L == 0) V(3, hp);
                else if (r < 0.30f) V(3 + (L >= 3 ? 1 : 0), hp);      // five in a V closed the whole river
                else if (r < 0.52f) Line(4 + L / 2, hp);
                else if (r < 0.76f) { int n = 1 + (L + 1) / 2; for (int i = 0; i < n; i++) Add(new Drone(this, 1, Rng.R(-4.5f, 4.5f), ZHi + 2 + i * 1.2f, i * 0.55f, hp * 2.2f)); }
                else { int n = 1 + (L >= 2 ? 1 : 0); for (int i = 0; i < n; i++) Add(new Drone(this, 2, n == 1 ? Rng.R(-3f, 3f) : (i == 0 ? -3f : 3f), ZHi + 2, i * 0.5f, hp * 4.5f)); }
            }
            if (Scroll > heliZ && Scroll < River.Len - 40)
            {
                heliZ += B.heliGap * Rng.R(0.85f, 1.15f);
                Add(new Heli(this, Rng.Sign, Rng.R(4.5f, 8.5f)));
            }
        }
        void V(int n, float hp) { float x = Rng.R(-2.5f, 2.5f); for (int i = 0; i < n; i++) { int k = i - n / 2; Add(new Drone(this, 0, x + k * 1.7f, ZHi + 1.5f + Mathf.Abs(k) * 1.5f, 0, hp)); } }
        void Line(int n, float hp) { float x = Rng.R(-3f, 3f), ph = Rng.R(0, 6.28f); for (int i = 0; i < n; i++) { var d = new Drone(this, 0, x, ZHi + 1.5f + i * 1.9f, ph + i * 0.45f, hp); d.amp = 2.6f; Add(d); } }

        // ------------------------------------------------------------------ main loop
        public void Hitstop(float s) { hitstop = Mathf.Max(hitstop, s); }

        void Update()
        {
            if (Game.I.Paused) return;
            if (hitstop > 0) { hitstop -= Time.unscaledDeltaTime; Time.timeScale = 0.05f * Args.Speed; }
            else
            {
                float want = SlowMo > 0 ? 0.35f : 1f; SlowMo -= Time.unscaledDeltaTime;
                Time.timeScale = Mathf.MoveTowards(Mathf.Min(Time.timeScale / Args.Speed, 1f), want, Time.unscaledDeltaTime * 4f) * Args.Speed;
            }
            float left = Mathf.Min(Time.deltaTime, 0.1f);
            // fixed-ish sub steps keep fast test runs honest
            while (left > 0) { float dt = Mathf.Min(left, 1f / 45f); Step(dt); left -= dt; }
        }

        void Step(float dt)
        {
            T += dt; StateT += dt;
            bool brake = BrakeHeld && Live;
            BrakeAmt = Mathf.MoveTowards(BrakeAmt, brake ? 1 : 0, dt * 4.5f);
            float baseSpeed = B.speed * (P.HasEngine ? 1.12f : 1f);
            if (State == RunState.Boss) baseSpeed = B.speed * 0.9f;
            float want = baseSpeed * Mathf.Lerp(1f, 0.40f, BrakeAmt);
            if (State == RunState.Intro) want = baseSpeed * 1.25f;
            if (P.StunT > 0) want *= 0.35f;
            if (State == RunState.Lost) want = 1.5f;
            if (State == RunState.Won) want = baseSpeed * 1.2f;
            Speed = Mathf.Lerp(Speed, want, Ease.K(5, dt));
            Dz = Speed * dt; Scroll += Dz;
            Fx.I.scroll = Speed;

            switch (State)
            {
                case RunState.Intro: if (StateT > 1.6f) Go(RunState.Fly); break;
                case RunState.Fly:
                    SpawnEvents(); Waves(dt);
                    if (Scroll >= River.Len - 6)
                    {
                        Go(RunState.Boss);
                        foreach (var e in Enemies) e.Retreat();
                        Boss = Boss.Make(this); Add(Boss);
                        Snd.Play("alarm"); Music.Boss(true);
                    }
                    break;
                case RunState.Boss: SpawnEvents(); break;
                case RunState.Won: if (StateT > 3.2f) Finish(); break;
                case RunState.Lost: if (StateT > 2.3f) Finish(); break;
            }

            if (Bot != null) Bot.Tick(dt);
            P.Tick(dt);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                if (!e.Dead) e.Tick(dt);
                if (e.Dead) { e.Destroy(); Enemies.RemoveAt(i); }
            }
            Zones.Tick(dt); Shots.Tick(dt); Picks.Tick(dt);
            Scenery.Tick(CamRig.I.CamZ);
        }

        void Go(RunState s) { State = s; StateT = 0; }

        public void BossDown()
        {
            if (State != RunState.Boss) return;
            if (Args.IsTest) Debug.Log("BOSS level " + (B.index + 1) + " down after " + StateT.ToString("0") + " s");
            Go(RunState.Won); P.Safe = true;
            Shots.ClearEnemy(true); Zones.Clear();
            foreach (var e in Enemies) if (!(e is Boss)) e.Kill(true);
            Picks.MagnetAll = true; SlowMo = 1.0f; Music.Boss(false); Music.Stop(1.2f); Snd.Play("win");
        }

        public void Lose(LossKind k)
        {
            if (!Live) return;
            Loss = k; Go(RunState.Lost); Music.Stop(0.8f); Snd.Play("lose"); SlowMo = 0.5f; Zones.Clear();
        }

        void Finish()
        {
            if (finishedSent) return; finishedSent = true;
            bool won = State == RunState.Won;
            if (won)
            {
                Stars = 1; if (LivesLost <= 1) Stars++; if (CoinsPlaced > 0 && CoinsTaken * 4 >= CoinsPlaced * 3) Stars++;
                Bonus = Stars * (15 + B.index * 10);
                Score += Stars * 1000 + P.Lives * 500 + Mathf.RoundToInt(P.Energy * 500);
            }
            if (OnFinished != null) OnFinished(this);
        }

        public void AddScore(int s) { Score += s; }

        void OnDestroy()
        {
            if (Scenery != null) Scenery.Dispose();
            if (P != null) P.Dispose();
            foreach (var e in Enemies) e.Destroy();
            Shots.Dispose(); Zones.Dispose(); Picks.Dispose();
            if (I == this) I = null;
            Time.timeScale = Args.Speed;
        }

        public Vector3 ToWorld(float x, float localZ, float y = 0) { return new Vector3(x, y, Scroll + localZ); }
    }
}
