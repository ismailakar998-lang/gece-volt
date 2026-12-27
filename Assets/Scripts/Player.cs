using UnityEngine;

namespace GeceVolt
{
    public class Player
    {
        readonly LevelRun L; public readonly PlaneDef D; public readonly int Index;
        public readonly Transform T; readonly Transform body; readonly MeshRenderer[] rends; readonly GameObject[] parts = new GameObject[3];
        public Vector3 Pos; public Vector2 Vel, Target;      // Target: x, z relative to scroll
        public float LocalZ { get { return Pos.z - L.Scroll; } }
        public int Lives = 3; public float Energy = 1f; public float Inv, StunT; public bool Safe;
        public bool HasWing, HasCannon, HasEngine; public bool Charging; public float ShieldT;    // ShieldT<=0: ready
        readonly float[] partPop = new float[3];
        float fireT, bank, pitch, trailT, warnT, deadT, flash, chargeFx; bool falling; Transform shieldFx; MeshRenderer shieldR;
        readonly Transform[] jets; int fireN;

        public Player(LevelRun l, int plane)
        {
            L = l; Index = plane; D = PlaneDef.All[plane];
            T = new GameObject("player").transform; T.SetParent(l.transform, false);
            body = Mk("body", MeshCache.Plane(plane), Mats.Lit, T);
            parts[0] = Mk("wing", MeshCache.PartWing, Mats.Lit, body).gameObject; parts[1] = Mk("cannon", MeshCache.PartCannon, Mats.Lit, body).gameObject; parts[2] = Mk("engine", MeshCache.PartEngine, Mats.Lit, body).gameObject;
            rends = body.GetComponentsInChildren<MeshRenderer>();
            foreach (var p in parts) p.SetActive(false);
            jets = new Transform[D.jets.Length];
            for (int i = 0; i < jets.Length; i++)
            {
                var j = Mk("jet", Mats.Quad, Mats.Glow, body); j.localPosition = D.jets[i] + new Vector3(0, 0, -0.5f); jets[i] = j;
                var r = j.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Mats.PB.Clear(); Mats.PB.SetColor("_Color", Color.Lerp(D.a, Color.white, 0.25f)); r.SetPropertyBlock(Mats.PB);
            }
            if (D.shield)
            {
                shieldFx = Mk("shield", Mats.Quad, Mats.RingM, T); shieldFx.localScale = Vector3.one * 4.2f; shieldFx.localPosition = Vector3.up * 0.4f; shieldR = shieldFx.GetComponent<MeshRenderer>(); shieldR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            T.localScale = Vector3.one * 1.12f;
            Reset();
        }
        public void Reset() { Target = new Vector2(0, L.ZLo - 6); Pos = new Vector3(L.River.Center(L.Scroll), 0, L.Scroll + L.ZLo - 5); T.position = Pos; }

        public static Transform Mk(string n, Mesh m, Material mat, Transform p)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g.transform;
        }

        public void Drag(Vector2 d) { Target += d * Save.D.sens; }

        public void Tick(float dt)
        {
            if (falling) { Fall(dt); return; }
            // ---- movement
            if (L.State == RunState.Intro) Target = new Vector2(L.River.Center(L.Scroll + 2), Mathf.Lerp(L.ZLo - 5, L.ZLo + 8.5f, Ease.InOut(L.StateT / 1.5f)));
            else if (L.State == RunState.Won) { Target = new Vector2(Mathf.Lerp(Target.x, 0, Ease.K(2, dt)), Target.y + dt * dt * 0 + Mathf.Max(0, L.StateT - 1.2f) * 26f * dt); }
            float lz = LocalZ;
            if (L.Live)
            {
                float k = Mathf.InverseLerp(L.ZLo, L.ZHi, Target.y);
                float hw = Mathf.Lerp(L.WLo, L.WHi, k) - 0.7f, cx = CamRig.I.transform.position.x;
                Target.x = Mathf.Clamp(Target.x, cx - hw, cx + hw); Target.y = Mathf.Clamp(Target.y, L.ZLo + 2.4f, L.ZHi - 5.5f);
            }
            float max = D.speed * (HasEngine ? 1.35f : 1f), grip = D.grip * (HasEngine ? 1.25f : 1f);
            Vector2 want = new Vector2(Target.x - Pos.x, Target.y - lz) * grip;
            if (want.magnitude > max) want = want.normalized * max;
            Vel = Vector2.Lerp(Vel, want, Ease.K(D.inertia * (HasEngine ? 1.25f : 1f), dt));
            Pos.x += Vel.x * dt; Pos.z += L.Dz + Vel.y * dt; Pos.y = 0;
            bank = Mathf.Lerp(bank, Mathf.Clamp(-Vel.x * 2.7f, -52, 52), Ease.K(12, dt)); pitch = Mathf.Lerp(pitch, Mathf.Clamp(Vel.y * 1.1f, -16, 16), Ease.K(9, dt));
            Inv -= dt; StunT -= dt; flash = Mathf.MoveTowards(flash, 0, dt * 6);
            // ---- bank collision
            if (L.Live)
            {
                float sd = L.River.SD(Pos.x, Pos.z);
                if (sd < 0.62f)
                {
                    float fx = L.River.FreeX(Pos.x, Pos.z, 0.66f);
                    if (sd < 0.45f && Inv <= 0 && !Safe && !Args.GodMode)
                    {
                        Fx.I.Spark(Pos, new Color(1, 0.8f, 0.4f), 16, 11);
                        if (Hit(LossKind.Shore)) { float cx = L.River.FreeX(L.River.Center(Pos.z), Pos.z, 1.6f); Target.x = cx; Vel.x = Mathf.Sign(cx - Pos.x) * 11; StunT = 0.55f; }
                    }
                    else if (sd < 0.45f) { Pos.x = Mathf.Lerp(Pos.x, fx, Ease.K(18, dt)); Target.x = Mathf.Lerp(Target.x, fx, Ease.K(18, dt)); }
                    else if (Random.value < dt * 14) Fx.I.Splash(Pos + new Vector3(Mathf.Sign(Pos.x - L.River.Center(Pos.z)) * 0.6f, 0, 0), new Color(L.B.foam.r, L.B.foam.g, L.B.foam.b, 0.4f), 0.35f);
                }
            }
            T.position = Pos; T.rotation = Quaternion.identity; body.localRotation = Quaternion.Euler(-pitch, 0, bank);
            // ---- energy
            if (L.Live && !Safe)
            {
                if (!Charging) Energy -= dt / (L.B.drain * D.battery) * (L.State == RunState.Boss ? 0.75f : 1f);
                if (Args.GodMode) Energy = Mathf.Max(Energy, 0.3f);
                if (Energy < 0.25f) { warnT -= dt; if (warnT <= 0) { warnT = Mathf.Lerp(0.35f, 0.9f, Energy / 0.25f); Snd.Play("low", 0.8f); } }
                if (Energy <= 0) { Energy = 0; falling = true; deadT = 0; L.Lose(LossKind.Energy); return; }
            }
            if (Charging)
            {
                chargeFx -= dt;
                if (chargeFx <= 0) { chargeFx = 0.07f; Vector3 s = Pos + new Vector3(Random.Range(-1.1f, 1.1f), River.WATER + 0.2f, Random.Range(-1f, 1f)); Fx.I.Bolt(s, Pos + Vector3.up * 0.2f, new Color(0.35f, 0.95f, 1f, 0.9f), 0.12f, 0.22f, 0.35f); Fx.I.Glow1(Pos, Vector3.forward * L.Speed, 2.2f, 0.18f, new Color(0.3f, 0.9f, 1f, 0.35f)); }
            }
            // ---- shield of the Bull
            if (D.shield)
            {
                if (ShieldT > 0) { ShieldT -= dt; if (ShieldT <= 0) { Snd.Play("shield", 0.6f); Fx.I.Wave(Pos, 4, 0.4f, D.a); } }
                shieldFx.gameObject.SetActive(ShieldT <= 0); Mats.PB.Clear(); Mats.PB.SetColor("_Color", new Color(1f, 0.7f, 0.25f, 0.40f + 0.15f * Mathf.Sin(Time.time * 4))); shieldR.SetPropertyBlock(Mats.PB);
            }
            // ---- guns
            if (L.Live && !(L.Boss != null && L.Boss.Arriving)) { fireT -= dt; if (fireT <= 0) { fireT += D.interval; if (fireT < 0) fireT = 0; Fire(); } }
            // ---- looks
            float bl = Inv > 0 && L.Live ? (Mathf.Repeat(Inv * 9f, 1f) < 0.5f ? 0.75f : 0f) : flash;
            for (int i = 0; i < rends.Length; i++) { Mats.PB.Clear(); Mats.PB.SetFloat("_Flash", bl); rends[i].SetPropertyBlock(Mats.PB); }
            float thrust = 1f + Mathf.Clamp(Vel.y, -10, 14) * 0.035f - L.BrakeAmt * 0.45f + (HasEngine ? 0.35f : 0) + (L.State == RunState.Won ? 0.8f : 0);
            for (int i = 0; i < jets.Length; i++) { float fl = Random.Range(0.85f, 1.15f) * thrust; jets[i].localScale = new Vector3(0.55f * D.jet, 1, 1.9f * D.jet * fl); jets[i].localPosition = D.jets[i] + new Vector3(0, 0, -0.55f * D.jet * fl); }
            for (int i = 0; i < 3; i++) if (parts[i].activeSelf) { partPop[i] = Mathf.Min(1, partPop[i] + dt * 2.6f); parts[i].transform.localScale = Vector3.one * Ease.OutBack(partPop[i]); }
            trailT -= dt;
            if (trailT <= 0) { trailT = 0.03f; foreach (var j in D.jets) Fx.I.Glow1(T.TransformPoint(j * 1.1f), new Vector3(0, -0.5f, L.Speed - 7 * thrust), 0.5f * D.jet, 0.28f, new Color(D.a.r, D.a.g, D.a.b, 0.55f)); }
        }

        void Fire()
        {
            fireN++;
            float dmg = D.dmg * (HasCannon ? 1.6f : 1f); Vector3 g = Pos + D.gun + new Vector3(0, 0.05f, 0); float big = HasCannon ? 1.4f : 1f;
            var S = L.Shots;
            if (HasWing)
            {
                float o = D.shot == 3 ? 0.75f : 0.55f; dmg *= 0.72f;   // two shots, each a little weaker
                S.Player(D, g + new Vector3(-o, 0, -0.4f), new Vector3(-0.6f, 0, D.shotSpeed), dmg, big, HasCannon); S.Player(D, g + new Vector3(o, 0, -0.4f), new Vector3(0.6f, 0, D.shotSpeed), dmg, big, HasCannon);
            }
            else
            {
                float a = D.shot == 1 ? ((fireN & 1) == 0 ? 0.24f : -0.24f) : 0;
                S.Player(D, g + new Vector3(a, 0, 0), new Vector3(0, 0, D.shotSpeed), dmg, big, HasCannon);
            }
            Fx.I.Glow1(g, new Vector3(0, 0, L.Speed), 0.9f * big, 0.06f, new Color(D.a.r, D.a.g, D.a.b, 0.8f));
            if (D.shot == 2) CamRig.I.Kick(new Vector3(0, 0, -0.10f));
            Snd.Play("shot" + D.shot, HasCannon ? 0.62f : 0.5f, 1f - (HasCannon ? 0.12f : 0) + Random.Range(-0.03f, 0.03f));
        }

        /// true when the plane is still alive afterwards
        public bool Hit(LossKind k, string by = "bank")
        {
            if (Inv > 0 || Safe || !L.Live || Args.GodMode) return true;
            if (D.shield && ShieldT <= 0 && k != LossKind.Shore)
            {
                ShieldT = 14f; Inv = 0.8f; Snd.Play("shieldhit"); Fx.I.Wave(Pos, 7, 0.45f, D.a); Fx.I.Spark(Pos, D.a, 18, 12); CamRig.I.Shake(0.25f); return true;
            }
            if (Args.IsTest) Debug.Log("HIT level " + (L.B.index + 1) + " " + L.State + " by " + by + " at " + L.Progress.ToString("0.00") + " t " + L.StateT.ToString("0.0") + " p " + Pos.x.ToString("0.0") + "," + LocalZ.ToString("0.0") + (L.Boss != null ? " boss " + L.Boss.Pos.x.ToString("0.0") + "," + L.Boss.LZ.ToString("0.0") + " zones " + L.Zones.All.Count : "") + " window " + L.ZLo.ToString("0") + ".." + L.ZHi.ToString("0"));
            Lives--; L.LivesLost++; L.HitsTaken++; Inv = 2.2f; flash = 1;
            CamRig.I.Shake(0.75f); CamRig.I.Post.hit = 0.85f; CamRig.I.Post.aberration = 1f; L.Hitstop(0.09f); Snd.Play("hurt");
            Fx.I.Explode(Pos, 0.7f, new Color(1, 0.5f, 0.3f), D.b);
            if (Save.D.vibrate) Game.Vibrate();
            L.Shots.ClearEnemyNear(Pos, 7);
            if (Lives <= 0)
            {
                Fx.I.Explode(Pos, 1.7f, D.a, D.b); Snd.Play("boom3"); body.gameObject.SetActive(false); if (shieldFx) shieldFx.gameObject.SetActive(false); falling = true; deadT = 9; L.Lose(k); return false;
            }
            return true;
        }

        void Fall(float dt)
        {
            if (deadT >= 9) return;
            deadT += dt; float t = deadT / 1.1f; Pos.z += L.Dz + 4 * dt; Pos.y = -t * t * 1.7f;
            T.position = Pos; body.localRotation = Quaternion.Euler(18 * t, 0, 40 * t + bank);
            foreach (var j in jets) j.localScale = new Vector3(0.3f, 1, Random.value < 0.3f ? 0.8f : 0.05f);
            if (Random.value < dt * 20) Fx.I.Smoke1(Pos, Vector3.up, 1.2f, 0.8f, new Color(0.3f, 0.3f, 0.35f, 0.6f));
            if (t >= 1) { deadT = 9; Fx.I.Splash(Pos, new Color(L.B.foam.r, L.B.foam.g, L.B.foam.b, 0.8f), 2.2f); Fx.I.Explode(Pos, 1.1f, D.a, D.b); Snd.Play("boom2"); body.gameObject.SetActive(false); CamRig.I.Shake(0.5f); }
        }

        public void GivePart(int i, bool quiet = false)
        {
            if (i == 0) HasWing = true; else if (i == 1) HasCannon = true; else HasEngine = true;
            parts[i].SetActive(true); partPop[i] = 0; L.PartTaken(i);
            if (quiet) return;
            Snd.Play("part"); Fx.I.Wave(Pos, 8, 0.6f, UI.Cyan); Fx.I.Spark(Pos, UI.Cyan, 26, 12); flash = 1; CamRig.I.Post.aberration = 0.5f; L.AddScore(250);
            if (L.OnToast != null) L.OnToast(Loc.T(i == 0 ? "part_wing" : i == 1 ? "part_cannon" : "part_engine"), i == 0 ? VoltFont.WingI : i == 1 ? VoltFont.CannonI : VoltFont.EngineI);
        }
        public void Dispose() { if (T) Object.Destroy(T.gameObject); }
    }

    /// Meshes are built once and reused.
    public static class MeshCache
    {
        static readonly Mesh[] planes = new Mesh[6]; static Mesh pw, pc, pe, pwp, pep, coin, heart, ring, mine;
        public static Mesh Plane(int i) { return planes[i] ? planes[i] : planes[i] = Models.Plane(i); }
        public static Mesh PartWing { get { return pw ? pw : pw = Models.PartWing(false); } }
        public static Mesh PartWingPick { get { return pwp ? pwp : pwp = Models.PartWing(true); } }
        public static Mesh PartCannon { get { return pc ? pc : pc = Models.PartCannon(); } }
        public static Mesh PartEngine { get { return pe ? pe : pe = Models.PartEngine(false); } }
        public static Mesh PartEnginePick { get { return pep ? pep : pep = Models.PartEngine(true); } }
        public static Mesh Coin { get { return coin ? coin : coin = Models.CoinMesh(); } }
        public static Mesh Heart { get { return heart ? heart : heart = Models.HeartMesh(); } }
        public static Mesh PodRing { get { return ring ? ring : ring = Models.PodRing(); } }
        static readonly System.Collections.Generic.Dictionary<string, Mesh> any = new System.Collections.Generic.Dictionary<string, Mesh>();
        public static Mesh Get(string key, System.Func<Mesh> make) { Mesh m; if (!any.TryGetValue(key, out m) || !m) any[key] = m = make(); return m; }
    }
}
