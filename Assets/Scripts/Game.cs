using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeceVolt
{
    /// Boot, input and the flow between screens.
    public class Game : MonoBehaviour
    {
        public static Game I;
        public bool Paused; public LevelRun Run; public Hud Hud; public Screens Scr; public Canvas Canvas; public int Level; public int Runs;
        float shotT, realT; int shotN; bool busy; public static readonly List<string> Errors = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) Errors.Add(m); };
            Args.Parse(); Save.Load();
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = Application.isMobilePlatform ? 0 : 1; if (Args.Speed > 1.01f) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 120; }
            Application.runInBackground = !Application.isMobilePlatform; Screen.sleepTimeout = SleepTimeout.NeverSleep; Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 85; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 1; QualitySettings.antiAliasing = 4; QualitySettings.shadowProjection = ShadowProjection.CloseFit; QualitySettings.pixelLightCount = 1;
#if UNITY_STANDALONE
            // Unity reopens with the size of the last window, whatever that was: always start as a phone (9:16) that fits the monitor
            if (!Args.SizeGiven && !Application.isEditor) { int hh = Mathf.Clamp(Mathf.RoundToInt(Display.main.systemHeight * 0.86f), 640, 1920) / 16 * 16; Screen.SetResolution(hh * 9 / 16, hh, FullScreenMode.Windowed); }
#endif
            foreach (var c in FindObjectsByType<Camera>()) c.gameObject.SetActive(false);
            VoltFont.Build(); Mats.Init();
            var g = new GameObject("game"); I = g.AddComponent<Game>(); I.Init();
        }

        void Init()
        {
            Snd.Create(); CamRig.Create(); new GameObject("fx").AddComponent<Fx>(); Backdrop.Create();
            var cg = new GameObject("ui"); Canvas = cg.AddComponent<Canvas>(); Canvas.renderMode = RenderMode.ScreenSpaceOverlay; Canvas.vertexColorAlwaysGammaSpace = true; Canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
            var cs = scaler = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.matchWidthOrHeight = (float)Screen.width / Screen.height > 0.5625f ? 1 : 0; cg.AddComponent<GraphicRaycaster>();
            var es = new GameObject("events"); es.AddComponent<EventSystem>().pixelDragThreshold = 12; es.AddComponent<StandaloneInputModule>();
            Scr = new Screens(this, cg.transform);
            CamRig.I.Post.fade = 1; StartCoroutine(Fade(0, 0.5f));
            if (Args.SelfTest) { gameObject.AddComponent<SelfTest>(); return; }
            if (Args.Demo > 0) { StartLevel(Args.Demo - 1); return; }
            Scr.Open(Args.Screen == "" ? "menu" : Args.Screen);
        }

        IEnumerator Fade(float to, float sec)
        {
            var p = CamRig.I.Post; float from = p.fade, t = 0; while (t < 1) { t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / sec; p.fade = Mathf.Lerp(from, to, t); Scr.SetFade(p.fade); yield return null; } p.fade = to; Scr.SetFade(to);
        }

        /// fade out, change everything, fade in
        public void Go(Action a) { if (busy) return; StartCoroutine(GoCo(a)); }
        public bool Busy { get { return busy; } }
        IEnumerator GoCo(Action a) { busy = true; Paused = false; yield return Fade(1, 0.22f); a(); yield return null; yield return null; busy = false; yield return Fade(0, 0.35f); }

        public void ToScreen(string name) { Go(() => { EndRun(); Scr.Open(name); }); }
        public void Fly(int level) { Go(() => StartLevel(level)); }

        public void ToScreenNow() { EndRun(); }
        void EndRun() { if (Run != null) { DestroyImmediate(Run.gameObject); Run = null; } if (Hud != null) { Hud.Close(); Hud = null; } Snd.StopLoops(); Paused = false; Time.timeScale = Args.Speed; }

        public void StartLevel(int level)
        {
            EndRun(); Scr.CloseAll(); Backdrop.I.Off(); Level = level; Runs++;
            var b = Biome.Get(level); Mats.Apply(b, CamRig.I.Sun, CamRig.I.Post);
            Run = LevelRun.Create(level, Save.D.plane, Args.Seed != 0 ? Args.Seed + Runs - 1 : Environment.TickCount % 9973);
            if (Args.Demo > 0) Run.Bot = new Bot(Run);
            Hud = new Hud(this, Canvas.transform, Run); Scr.FadeOnTop(); Run.OnFinished = Finished; Music.Play("m_" + b.key); Snd.Loop("engine", 0.16f);
            if (Args.NoHud) Hud.Root.gameObject.SetActive(false);
        }

        void Finished(LevelRun r)
        {
            bool won = r.State == RunState.Won; int before = Save.D.stars[Level]; r.Record = r.Score > Save.D.best[Level] && Save.D.best[Level] > 0; bool firstFinale = false;
            Save.D.coins += r.Coins + (won ? r.Bonus : 0); if (r.Score > Save.D.best[Level]) Save.D.best[Level] = r.Score;
            if (won) { Save.D.stars[Level] = Mathf.Max(before, r.Stars); if (Level == 4 && !Save.D.finished) { Save.D.finished = true; firstFinale = true; } }
            if (r.Progress > 0.3f || won) Save.D.tutorialDone = true;
            Save.Write(); Snd.StopLoops(); Hud.Hide();
            Debug.Log(string.Format("RESULT level={0} won={1} loss={2} stars={3} coins={4} taken={5}/{6} lives={7} lost={8} kills={9} energy={10:0.00} time={11:0} progress={12:0.00} score={13} plane={14}", Level + 1, won, r.Loss, r.Stars, r.Coins, r.CoinsTaken, r.CoinsPlaced, r.P.Lives, r.LivesLost, r.Kills, r.P.Energy, r.T, r.Progress, r.Score, r.P.Index + 1));
            Scr.Result(r, won, firstFinale);
            if (Args.Demo > 0) StartCoroutine(DemoNext(won));
        }
        IEnumerator DemoNext(bool won) { if (Args.Loops > 0) { yield return new WaitForSecondsRealtime(0.3f); if (Runs >= Args.Loops) Application.Quit(); else StartLevel(Level); yield break; } yield return new WaitForSecondsRealtime(6f / Mathf.Max(1, Args.Speed * 0.5f)); if (Args.Chain && won && Level < 4) Fly(Level + 1); else if (Args.Chain && !won) Fly(Level); else if (Args.QuitAfter <= 0 && Args.ShotEvery > 0) Application.Quit(); }

        public void Pause(bool p)
        {
            if (Run == null || !(Run.Live || Run.State == RunState.Intro) || busy) return;
            if (p == Paused) return; Paused = p; Time.timeScale = p ? 0 : Args.Speed; if (p) Scr.Pause(); else Scr.CloseAll();
        }

        void OnApplicationFocus(bool f) { if (!f && Args.Demo == 0 && !Args.IsTest && Args.ShotEvery <= 0) Pause(true); }
        void OnApplicationPause(bool f) { if (f) { Pause(true); } }

        // ------------------------------------------------------------------ input
        int dragId = -99; Vector2 lastPx; static readonly List<RaycastResult> hits = new List<RaycastResult>();
        static bool OverUI(Vector2 p) { var e = new PointerEventData(EventSystem.current) { position = p }; hits.Clear(); EventSystem.current.RaycastAll(e, hits); return hits.Count > 0; }
        /// the same path a finger or the mouse takes, in pixels (used by the self test)
        public void TestDrag(Vector2 from, Vector2 to) { lastPx = from; Move(to); }
        void Move(Vector2 p)
        {
            var r = Run; Vector2 d = p - lastPx; lastPx = p; float k = Mathf.InverseLerp(r.ZLo, r.ZHi, r.P.LocalZ); float perPx = 2 * Mathf.Lerp(r.WLo, r.WHi, k) / Screen.width; r.P.Drag(new Vector2(d.x, d.y * 1.06f) * perPx);
        }
        void Controls()
        {
            if (Run == null || Paused || Run.Bot != null || Args.SelfTest || !Run.Live) { dragId = -99; return; }
            bool brake = Hud != null && Hud.BrakeDown;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began && dragId == -99 && !OverUI(t.position)) { dragId = t.fingerId; lastPx = t.position; }
                    else if (t.fingerId == dragId) { Move(t.position); if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) dragId = -99; }
                }
            }
            else
            {
                Vector2 m = Input.mousePosition;
                // with one mouse the brake button also steers, otherwise you could not fly while braking
                if (Input.GetMouseButtonDown(0)) { bool ui = OverUI(m); if (!ui || (Hud != null && Hud.OverBrake(m))) { dragId = -1; lastPx = m; } }
                if (dragId == -1) { if (Input.GetMouseButton(0)) Move(m); else dragId = -99; }
                brake |= Input.GetMouseButton(1) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift);
            }
            Vector2 key = new Vector2((Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1 : 0));
            if (key != Vector2.zero) Run.P.Drag(key * Time.deltaTime * 12f);
            Run.BrakeHeld = brake;
        }

        readonly List<float> frames = new List<float>(); CanvasScaler scaler;
        void Update()
        {
            scaler.matchWidthOrHeight = (float)Screen.width / Screen.height > 0.5625f ? 1 : 0;       // the window can be resized
            realT += Time.unscaledDeltaTime; if (Args.QuitAfter > 0 && Run != null && !Paused && Run.T > 1) frames.Add(Time.unscaledDeltaTime); if (Args.QuitAfter > 0 && realT > Args.QuitAfter) { frames.Sort(); Debug.Log("QUIT after " + realT.ToString("0") + " s, errors " + Errors.Count + (frames.Count > 100 ? string.Format(", frame ms: median {0:0.0}, 99% {1:0.0}, worst {2:0.0}, count {3}", frames[frames.Count / 2] * 1000, frames[(int)(frames.Count * 0.99f)] * 1000, frames[frames.Count - 1] * 1000, frames.Count) : "")); Application.Quit(); return; }
            Controls(); if (Hud != null) Hud.Tick(); Scr.Tick();
            if (Run != null && !Paused) { Snd.Loop("engine", Run.Live ? 0.16f : 0.05f, 0.9f + Run.Speed * 0.02f - Run.BrakeAmt * 0.15f + (Run.P.HasEngine ? 0.1f : 0)); if (Args.Demo > 0 && Args.Speed <= 1) { } }
            if (Input.GetKeyDown(KeyCode.Escape)) { if (Run != null && Run.Live) Pause(!Paused); else if (Run == null) Scr.Back(); }
            if (Args.ShotEvery > 0) { shotT += Time.unscaledDeltaTime; if (shotT >= Args.ShotEvery && Time.frameCount > 5) { shotT = 0; Shot(null); } }
        }

        public void Shot(string name)
        {
            string dir = Args.ShotDir == "" ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Goruntuler") : Args.ShotDir; Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Args.ShotTag + "_" + (name ?? (shotN++).ToString("000")) + ".png"), Args.ShotScale);
        }
        public static void Vibrate() {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }

    /// Hold-to-brake button.
    public class HoldBtn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Down; public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Down = true; } public void OnPointerUp(PointerEventData e) { Down = false; } void OnDisable() { Down = false; }
    }

    /// Entrance animation of an interface element.
    public class Pop : MonoBehaviour
    {
        public float delay, dur = 0.4f; public Vector2 from; public bool scale = true; float t; Vector2 home; CanvasGroup g; bool init; public Action onStart; bool started;
        public static Pop On(Component c, float delay, Vector2 from, bool scale = false, float dur = 0.4f) { var p = c.gameObject.AddComponent<Pop>(); p.delay = delay; p.from = from; p.scale = scale; p.dur = dur; p.Start(); p.Apply(0); return p; }
        void Start() { if (init) return; init = true; home = ((RectTransform)transform).anchoredPosition; g = gameObject.GetComponent<CanvasGroup>(); if (!g) g = gameObject.AddComponent<CanvasGroup>(); }
        void Apply(float k) { float e = Ease.OutCubic(k); g.alpha = Mathf.Clamp01(k * 2.2f); ((RectTransform)transform).anchoredPosition = home + from * (1 - e); if (scale) transform.localScale = Vector3.one * Mathf.Max(0.001f, Ease.OutBack(k)); }
        void Update() { delay -= Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (delay > 0) return; if (!started) { started = true; if (onStart != null) onStart(); } t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / dur; Apply(Mathf.Clamp01(t)); if (t >= 1) { if (scale) transform.localScale = Vector3.one; Destroy(this); } }
    }
}
