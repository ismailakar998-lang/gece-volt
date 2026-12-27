using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    /// Every menu page. Pages are rebuilt from scratch when opened, so a language change is complete by construction.
    public class Screens
    {
        readonly Game G; readonly Transform canvas; RectTransform root, popup; readonly Panel fade; public string Now = ""; string settingsFrom = "menu"; public int Sel = -1; int hangarIx; static readonly RenderTexture[] dio = new RenderTexture[5];
        readonly List<Action> ticks = new List<Action>();
        public Screens(Game g, Transform c) { G = g; canvas = c; fade = UI.Box(c, Color.black, 0); UI.Fill(fade.rectTransform, -10, -10, -10, -10); fade.color = new Color(0, 0, 0, 1); }
        public void SetFade(float a) { fade.gameObject.SetActive(a > 0.001f); fade.color = new Color(0, 0, 0.02f, a); fade.raycastTarget = a > 0.5f; }
        public void FadeOnTop() { fade.transform.SetAsLastSibling(); }
        public void CloseAll() { ticks.Clear(); if (root) UnityEngine.Object.Destroy(root.gameObject); root = null; ClosePopup(); Now = ""; }
        void ClosePopup() { if (popup) UnityEngine.Object.Destroy(popup.gameObject); popup = null; }
        RectTransform New(string n) { CloseAll(); Now = n; root = UI.Fill(UI.Node(canvas, n)); FadeOnTop(); return root; }
        public void Tick() { for (int i = 0; i < ticks.Count; i++) ticks[i](); }
        public Transform Root { get { return popup ? popup : root; } }

        public void Open(string n)
        {
            switch (n)
            {
                case "map": Map(); break;
                case "hangar": Hangar(); break;
                case "settings": Settings(); break;
                default: Menu(); break;
            }
        }
        public void Back()
        {
            if (popup) { ClosePopup(); return; }
            if (Now == "map" || Now == "hangar") G.Go(() => Open("menu")); else if (Now == "settings") CloseSettings(); else if (Now == "result") G.ToScreen("map");
        }

        // ------------------------------------------------------------------ shared pieces
        void Shade(Transform p, float top, float bottom) { var a = UI.Box(p, new Color(0.01f, 0.015f, 0.06f, top), 0); a.bottom = new Color(0.01f, 0.015f, 0.06f, bottom); UI.Fill(a.rectTransform, -4, -4, -4, -4); }
        SdfText coinT;
        void Wallet(RectTransform p, bool stars)
        {
            float top = Top();
            var c = UI.Box(p, new Color(0.03f, 0.05f, 0.14f, 0.8f), 34); c.border = 3; c.borderColor = new Color(1, 0.85f, 0.4f, 0.6f); UI.At(c.rectTransform, 1, 1, -146, -70 - top, 236, 72); var i = UI.Text(c.transform, VoltFont.Coin, 34, UI.Gold); i.fit = false; UI.At(i.rectTransform, 0, 0.5f, 42, 0, 50, 50); coinT = UI.Text(c.transform, Save.D.coins.ToString(), 34, Color.white, TextAnchor.MiddleRight); coinT.weight = 0.06f; UI.Fill(coinT.rectTransform, 78, 0, 24, 0);
            if (!stars) return; var s = UI.Box(p, new Color(0.03f, 0.05f, 0.14f, 0.8f), 34); s.border = 3; s.borderColor = new Color(1, 0.85f, 0.4f, 0.6f); UI.At(s.rectTransform, 1, 1, -378, -70 - top, 200, 72); i = UI.Text(s.transform, VoltFont.Star, 34, UI.Gold); i.fit = false; UI.At(i.rectTransform, 0, 0.5f, 42, 0, 50, 50); var t = UI.Text(s.transform, Save.TotalStars + "/15", 32, Color.white, TextAnchor.MiddleRight); t.weight = 0.06f; UI.Fill(t.rectTransform, 74, 0, 22, 0);
        }
        static float Top() { Rect sa = Screen.safeArea; return Screen.height > 0 ? (Screen.height - sa.yMax) / Screen.height * 1920f : 0; }
        Btn BackBtn(RectTransform p) { var b = UI.Button(p, null, VoltFont.Left, UI.Style.Second, Back, 40); b.panel.radius = 32; UI.At(UI.RT(b), 0, 1, 80, -70 - Top(), 104, 92); return b; }
        SdfText Title(RectTransform p, string s, float y) { var t = UI.Text(p, s, 58, Color.white); t.weight = 0.06f; t.tracking = 2.3f; t.outline = 0.14f; t.bottom = new Color(0.6f, 0.9f, 1f); UI.At(t.rectTransform, 0.5f, 1, 0, y - Top(), 900, 90); return t; }

        // ------------------------------------------------------------------ main menu
        void Menu()
        {
            int lv = 0; for (int i = 0; i < 5; i++) if (Save.LevelOpen(i)) lv = i; Backdrop.I.Flight(lv, Save.D.plane); Music.Play("m_menu");
            var r = New("menu"); var g1 = UI.Box(r, new Color(0.01f, 0.015f, 0.07f, 0.72f), 0); g1.bottom = new Color(0.01f, 0.015f, 0.07f, 0.002f); UI.Fill(g1.rectTransform, -4, 1050, -4, -4); var g2 = UI.Box(r, new Color(0.01f, 0.015f, 0.07f, 0f), 0); g2.bottom = new Color(0.01f, 0.015f, 0.07f, 0.85f); UI.Fill(g2.rectTransform, -4, -4, -4, 1100);
            Wallet(r, true);
            var logo = UI.At(UI.Node(r, "logo"), 0.5f, 1, 0, -400 - Top(), 1000, 480);
            var a = UI.Text(logo, Loc.T("title1"), 138, Color.white); a.weight = 0.10f; a.tracking = 2.6f; a.outline = 0.10f; a.glow = 0.35f; a.outlineColor = new Color(0.10f, 0.35f, 0.95f, 0.9f); a.bottom = new Color(0.55f, 0.88f, 1f); UI.At(a.rectTransform, 0.5f, 0.5f, 0, 126, 1000, 200);
            var b = UI.Text(logo, Loc.T("title2"), 176, UI.Gold); b.weight = 0.13f; b.tracking = 2.7f; b.outline = 0.10f; b.glow = 0.4f; b.outlineColor = new Color(0.95f, 0.25f, 0.25f, 0.95f); b.bottom = new Color(1f, 0.50f, 0.12f); UI.At(b.rectTransform, 0.5f, 0.5f, 0, -100, 1000, 240);
            var tg = UI.Text(logo, Loc.T("tagline"), 34, new Color(0.85f, 0.95f, 1f)); tg.outline = 0.14f; UI.At(tg.rectTransform, 0.5f, 0.5f, 0, -252, 960, 50);
            Pop.On(a, 0.05f, new Vector2(-240, 0)); Pop.On(b, 0.15f, new Vector2(240, 0)); Pop.On(tg, 0.4f, new Vector2(0, -30));
            float glint = 0; ticks.Add(() => { glint += Time.unscaledDeltaTime; float f = Mathf.Repeat(glint, 4.2f); bool fl = f < 0.07f || (f > 0.13f && f < 0.18f); if (b) { float want = fl ? 1.1f : 0.4f; if (Mathf.Abs(b.glow - want) > 0.01f) { b.glow = want; b.SetVerticesDirty(); } } });
            var p = UI.Button(r, Loc.T("play"), VoltFont.Play, UI.Style.Main, () => G.Go(() => Open("map")), 62); p.pulse = true; p.panel.radius = 52; UI.At(UI.RT(p), 0.5f, 0, 0, 420, 700, 172); Pop.On(p, 0.3f, new Vector2(0, -120));
            var h = UI.Button(r, Loc.T("hangar"), VoltFont.Plane, UI.Style.Second, () => G.Go(() => Open("hangar")), 34); UI.At(UI.RT(h), 0.5f, 0, -180, 236, 340, 124); Pop.On(h, 0.38f, new Vector2(0, -120)); Affordable(h);
            var s = UI.Button(r, Loc.T("settings"), VoltFont.Gear, UI.Style.Second, () => { settingsFrom = "menu"; Settings(); }, 34); UI.At(UI.RT(s), 0.5f, 0, 180, 236, 340, 124); Pop.On(s, 0.44f, new Vector2(0, -120));
        }
        /// small gold dot when a locked plane can be bought
        static bool CanBuy() { for (int i = 0; i < 6; i++) if (!Save.D.planes[i] && Save.D.coins >= PlaneDef.All[i].price) return true; return false; }
        void Affordable(Btn b) { if (!CanBuy()) return; var d = UI.Box(b.transform, UI.Gold, 20); d.glow = 14; UI.At(d.rectTransform, 1, 1, -14, -14, 38, 38); var x = UI.Text(d.transform, "!", 24, new Color(0.3f, 0.1f, 0)); x.weight = 0.1f; UI.Fill(x.rectTransform); }

        // ------------------------------------------------------------------ level map
        static void Dioramas()
        {
            if (dio[0] != null && dio[0].IsCreated()) return; var cam = CamRig.I.Cam; Vector3 p0 = cam.transform.position; Quaternion q0 = cam.transform.rotation; float f0 = cam.fieldOfView; float fd = CamRig.I.Post.fade; CamRig.I.Post.fade = 0; Backdrop.I.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++)
            {
                var b = Biome.Get(i); var sb = b.Short(120); var rv = new River(sb, 77 + i); var sc = new Scenery(sb, rv, 77 + i, null); sc.Tick(20); Mats.Apply(b, CamRig.I.Sun, CamRig.I.Post); if (dio[i] == null) { dio[i] = new RenderTexture(384, 384, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, useMipMap = true }; }
                cam.targetTexture = dio[i]; cam.fieldOfView = 34; float cx = rv.Center(46); cam.transform.position = new Vector3(cx - 5, 24, 26); cam.transform.rotation = Quaternion.LookRotation(new Vector3(cx, -1, 47) - cam.transform.position); cam.Render(); sc.Dispose(); if (sc.Root) UnityEngine.Object.DestroyImmediate(sc.Root.gameObject);
            }
            cam.targetTexture = null; cam.transform.position = p0; cam.transform.rotation = q0; cam.fieldOfView = f0; CamRig.I.Post.fade = fd; Backdrop.I.gameObject.SetActive(true);
        }
        void Map()
        {
            Dioramas(); int open = 0; for (int i = 0; i < 5; i++) if (Save.LevelOpen(i)) open = i; if (Sel < 0 || !Save.LevelOpen(Sel)) Sel = open; Backdrop.I.Off(); Backdrop.I.Flight(Sel, Save.D.plane); Music.Play("m_menu");
            var r = New("map"); Shade(r, 0.80f, 0.90f); BackBtn(r); Wallet(r, true); Title(r, Loc.T("map"), -176);
            Vector2[] pos = { new Vector2(-250, 520), new Vector2(210, 735), new Vector2(-230, 955), new Vector2(230, 1175), new Vector2(-120, 1405) };
            // the river between the stops
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = pos[i], b = pos[i + 1]; bool lit = Save.LevelOpen(i + 1); int n = 15;
                for (int k = 1; k < n; k++) { float t = k / (float)n; Vector2 c1 = new Vector2(a.x, (a.y + b.y) * 0.5f + 40), c2 = new Vector2(b.x, (a.y + b.y) * 0.5f - 40); Vector2 q = (1 - t) * (1 - t) * (1 - t) * a + 3 * (1 - t) * (1 - t) * t * c1 + 3 * (1 - t) * t * t * c2 + t * t * t * b; var d = UI.Box(r, lit ? UI.Cyan : new Color(0.30f, 0.36f, 0.58f, 0.8f), 9); d.glow = lit ? 10 : 0; float s = lit ? 17 : 13; UI.At(d.rectTransform, 0.5f, 0, q.x, q.y, s, s); int kk = k + i * n; if (lit) ticks.Add(() => { if (d) { float w = Mathf.Repeat(Time.unscaledTime * 9 - kk, 60) < 3 ? 1.7f : 1; d.transform.localScale = Vector3.Lerp(d.transform.localScale, new Vector3(w, w, 1), 0.3f); } }); }
            }
            var rings = new Panel[5]; var info = UI.At(UI.Node(r, "info"), 0.5f, 0, 0, 190, 980, 300);
            for (int i = 0; i < 5; i++)
            {
                int ix = i; bool on = Save.LevelOpen(i); var b = Biome.Get(i); var node = UI.At(UI.Node(r, "node" + i), 0.5f, 0, pos[i].x, pos[i].y, 216, 216);
                var ring = UI.Box(node, on ? Color.white : new Color(0.45f, 0.5f, 0.7f, 1), 108); ring.tex = dio[i]; ring.border = 8; ring.borderColor = on ? b.uiA : new Color(0.3f, 0.35f, 0.55f); ring.raycastTarget = true; UI.Fill(ring.rectTransform); rings[i] = ring; var btn = ring.gameObject.AddComponent<Btn>(); btn.panel = ring; btn.onClick = () => { if (!Save.LevelOpen(ix)) { Snd.Play("deny"); lockMsg = 1.6f; } else { Sel = ix; Backdrop.I.Flight(ix, Save.D.plane); } Info(info, ix); for (int k = 0; k < 5; k++) Mark(rings[k], k == ix, k); };
                if (!on) { var dk = UI.Box(ring.transform, new Color(0.02f, 0.03f, 0.10f, 0.72f), 100); UI.Fill(dk.rectTransform, 8, 8, 8, 8); var lk = UI.Text(ring.transform, VoltFont.Lock, 66, new Color(0.75f, 0.82f, 1f)); lk.fit = false; lk.outline = 0.1f; UI.Fill(lk.rectTransform); }
                var num = UI.Box(node, on ? b.uiB : new Color(0.16f, 0.19f, 0.34f), 30); num.border = 4; num.borderColor = on ? Color.white : new Color(0.45f, 0.5f, 0.75f); UI.At(num.rectTransform, 0, 1, 26, -26, 62, 62); var nt = UI.Text(num.transform, (i + 1).ToString(), 32, Color.white); nt.weight = 0.1f; UI.Fill(nt.rectTransform);
                if (on) for (int s = 0; s < 3; s++) { bool got = s < Save.D.stars[i]; var st = UI.Text(node, VoltFont.Star, 36, got ? UI.Gold : new Color(0.2f, 0.24f, 0.42f)); st.fit = false; st.outline = 0.2f; st.glow = got ? 0.25f : 0; UI.At(st.rectTransform, 0.5f, 0, (s - 1) * 56, s == 1 ? -14 : -4, 60, 60); }
                float sd = pos[i].x < 0 ? 1 : -1; var nm = UI.Text(node, Loc.T("lv" + i), 38, on ? Color.white : UI.Dim, sd > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); nm.weight = 0.06f; nm.outline = 0.16f; UI.At(nm.rectTransform, 0.5f, 0.5f, sd * 330, 14, 400, 50); var bn = UI.Text(node, Loc.T("bs" + i), 24, on ? b.uiA : new Color(0.4f, 0.46f, 0.66f), sd > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); bn.outline = 0.14f; UI.At(bn.rectTransform, 0.5f, 0.5f, sd * 330, -36, 400, 36);
                Pop.On(node, 0.05f + i * 0.06f, new Vector2(0, -40), true); Mark(ring, i == Sel, i);
            }
            Info(info, Sel); Pop.On(info, 0.25f, new Vector2(0, -160));
        }
        float lockMsg;
        static void Mark(Panel p, bool on, int i) { p.glow = on ? 30 : 0; p.border = on ? 12 : 8; p.borderColor = !Save.LevelOpen(i) ? new Color(0.3f, 0.35f, 0.55f) : on ? Color.white : Biome.Get(i).uiA; p.Refresh(); }
        void Info(RectTransform p, int i)
        {
            UI.Kill(p); var c = UI.Card(p, 44); UI.Fill(c.rectTransform); bool on = Save.LevelOpen(i); var b = Biome.Get(i); c.borderColor = new Color(b.uiA.r, b.uiA.g, b.uiA.b, 0.8f); c.raycastTarget = true;
            var a = UI.Text(c.transform, Loc.T("level", i + 1), 26, b.uiA, TextAnchor.MiddleLeft); a.weight = 0.05f; UI.At(a.rectTransform, 0, 1, 290, -48, 480, 36); var n = UI.Text(c.transform, Loc.T("lv" + i), 46, Color.white, TextAnchor.MiddleLeft); n.weight = 0.09f; UI.At(n.rectTransform, 0, 1, 290, -104, 480, 60);
            if (on)
            {
                var t = UI.Text(c.transform, Loc.T("best") + ": " + (Save.D.best[i] > 0 ? Save.D.best[i].ToString() : "-"), 28, UI.Dim, TextAnchor.MiddleLeft); UI.At(t.rectTransform, 0, 1, 290, -166, 480, 36); var pn = UI.Text(c.transform, VoltFont.Plane + " " + Loc.T("pl" + Save.D.plane), 28, UI.Dim, TextAnchor.MiddleLeft); UI.At(pn.rectTransform, 0, 1, 290, -216, 480, 36);
                var f = UI.Button(c.transform, Loc.T("fly"), VoltFont.Play, UI.Style.Main, () => G.Fly(i), 54); f.pulse = true; UI.At(UI.RT(f), 1, 0.5f, -218, 34, 370, 150); var h = UI.Button(c.transform, Loc.T("hangar"), VoltFont.Plane, UI.Style.Second, () => G.Go(() => { hangarFrom = "map"; Open("hangar"); }), 26); h.panel.radius = 26; UI.At(UI.RT(h), 1, 0.5f, -218, -92, 370, 78); Affordable(h);
            }
            else { var t = UI.Text(c.transform, VoltFont.Lock + " " + Loc.T("locked"), 32, new Color(1, 0.65f, 0.6f), TextAnchor.MiddleLeft); UI.At(t.rectTransform, 0, 1, 470, -200, 840, 44); }
        }

        // ------------------------------------------------------------------ hangar
        string hangarFrom = "menu";
        void Hangar()
        {
            string from = hangarFrom; hangarFrom = "menu"; hangarIx = Save.D.plane; Backdrop.I.Hangar(hangarIx); Music.Play("m_menu"); var r = New("hangar"); var g = UI.Box(r, new Color(0.01f, 0.015f, 0.07f, 0f), 0); g.bottom = new Color(0.01f, 0.015f, 0.07f, 0.9f); UI.Fill(g.rectTransform, -4, -4, -4, 1000);
            var bk = BackBtn(r); bk.onClick = () => G.Go(() => Open(from)); Wallet(r, false); Title(r, Loc.T("hangar"), -176);
            var card = UI.At(UI.Node(r, "card"), 0.5f, 0, 0, 455, 980, 800); HangarCard(card);
            var l = UI.Button(r, null, VoltFont.Left, UI.Style.Ghost, () => { hangarIx = (hangarIx + 5) % 6; Backdrop.I.Hangar(hangarIx); HangarCard(card); }, 54); l.panel.radius = 40; UI.At(UI.RT(l), 0, 0.5f, 92, 210, 120, 170); var q = UI.Button(r, null, VoltFont.Right, UI.Style.Ghost, () => { hangarIx = (hangarIx + 1) % 6; Backdrop.I.Hangar(hangarIx); HangarCard(card); }, 54); q.panel.radius = 40; UI.At(UI.RT(q), 1, 0.5f, -92, 210, 120, 170); Pop.On(card, 0.05f, new Vector2(0, -300));
        }
        void HangarCard(RectTransform p)
        {
            UI.Kill(p); int i = hangarIx; var d = PlaneDef.All[i]; bool own = Save.D.planes[i], sel = Save.D.plane == i; var c = UI.Card(p, 48); UI.Fill(c.rectTransform); c.borderColor = new Color(d.a.r, d.a.g, d.a.b, 0.85f); c.raycastTarget = true;
            var n = UI.Text(c.transform, Loc.T("pl" + i), 62, Color.white); n.weight = 0.1f; n.bottom = Color.Lerp(d.a, Color.white, 0.2f); UI.At(n.rectTransform, 0.5f, 1, 0, -72, 860, 80);
            var t = UI.Text(c.transform, Loc.T("pd" + i), 31, new Color(0.82f, 0.88f, 1f)); t.wrap = true; UI.At(t.rectTransform, 0.5f, 1, 0, -178, 860, 110);
            string[] ks = { "st_speed", "st_power", "st_battery" }; float[] vs = { d.BarSpeed, d.BarPower, d.BarBattery };
            for (int k = 0; k < 3; k++)
            {
                var lb = UI.Text(c.transform, Loc.T(ks[k]), 28, UI.Dim, TextAnchor.MiddleLeft); lb.weight = 0.05f; UI.At(lb.rectTransform, 0, 1, 190, -292 - k * 72, 260, 40); var bg = UI.Box(c.transform, new Color(0.02f, 0.03f, 0.10f, 0.9f), 16); UI.At(bg.rectTransform, 0, 1, 620, -292 - k * 72, 580, 34); float v = Mathf.Clamp(vs[k], 0.08f, 1);
                var f = UI.Box(bg.transform, d.a, 12); f.bottom = Color.Lerp(d.a, d.b, 0.7f); f.shine = 0.6f; var fr = f.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0.03f, 1); fr.offsetMin = new Vector2(5, 5); fr.offsetMax = new Vector2(-5, -5); float a = 0; int kk = k; ticks.Add(() => { if (!fr || a >= 1) return; a = Mathf.Min(1, a + Time.unscaledDeltaTime * 2.4f); fr.anchorMax = new Vector2(Mathf.Max(0.03f, v * Ease.OutCubic(a)), 1); });
            }
            for (int k = 0; k < 6; k++) { var dt = UI.Box(c.transform, k == i ? d.a : Save.D.planes[k] ? new Color(0.5f, 0.6f, 0.9f) : new Color(0.22f, 0.26f, 0.45f), 9); UI.At(dt.rectTransform, 0.5f, 1, (k - 2.5f) * 44, -512, k == i ? 34 : 18, 18); }
            Btn b;
            if (own) { b = UI.Button(c.transform, Loc.T(sel ? "selected" : "select"), sel ? VoltFont.Check : VoltFont.Plane, sel ? UI.Style.Second : UI.Style.Main, () => { if (Save.D.plane == i) return; Save.D.plane = i; Save.Write(); Backdrop.I.Spin(700); HangarCard(p); }, 46); b.sound = sel ? "click" : "select"; }
            else
            {
                bool can = Save.D.coins >= d.price; b = UI.Button(c.transform, Loc.T("buy") + "  " + d.price, VoltFont.Coin, can ? UI.Style.Gold : UI.Style.Second, null, 46); b.pulse = can;
                if (can) { b.sound = "unlock"; b.onClick = () => { if (Save.D.planes[i] || Save.D.coins < d.price) return; Save.D.coins -= d.price; Save.D.planes[i] = true; Save.D.plane = i; Save.Write(); coinT.text = Save.D.coins.ToString(); Backdrop.I.Spin(1600); Fx.I.Wave(Vector3.up * 0.2f, 14, 0.8f, d.a); Fx.I.Spark(Vector3.up, d.a, 50, 14); HangarCard(p); }; }
                else { var nd = UI.Text(c.transform, Loc.T("need", d.price - Save.D.coins), 28, new Color(1, 0.7f, 0.55f)); UI.At(nd.rectTransform, 0.5f, 0, 0, 40, 860, 40); }
            }
            UI.At(UI.RT(b), 0.5f, 0, 0, 142, 700, 138);
        }

        // ------------------------------------------------------------------ settings
        void CloseSettings() { Save.Write(); if (settingsFrom == "pause") Pause(); else Open("menu"); }
        void Settings()
        {
            if (settingsFrom == "menu" && Backdrop.I.mode == Backdrop.Mode.None && G.Run == null) { Backdrop.I.Flight(0, Save.D.plane); Music.Play("m_menu"); }
            var r = New("settings"); Shade(r, 0.78f, 0.88f); var bb = BackBtn(r); bb.onClick = CloseSettings; Title(r, Loc.T("settings"), -176); var c = UI.Card(r, 48); c.raycastTarget = true; UI.At(c.rectTransform, 0.5f, 0.5f, 0, -40, 980, 1180); float y = -100; const float gap = 134;
            Slider(c.transform, "music", VoltFont.Note, y, Save.D.music, v => Save.D.music = v); y -= gap; Slider(c.transform, "sfx", VoltFont.Speaker, y, Save.D.sfx, v => { Save.D.sfx = v; Snd.Play("coin", 0.6f, 1, 0.14f); }); y -= gap; Slider(c.transform, "sens", VoltFont.Plane, y, (Save.D.sens - 0.8f) / 1.2f, v => Save.D.sens = 0.8f + v * 1.2f); y -= gap;
            Pair(c.transform, "lang", VoltFont.Globe, y, "TÜRKÇE", "ENGLISH", Save.D.lang == "tr", a => { Save.D.lang = a ? "tr" : "en"; Save.Write(); Settings(); }); y -= gap; Pair(c.transform, "brakeside", VoltFont.Brake, y, Loc.T("left"), Loc.T("right"), Save.D.brakeLeft, a => { Save.D.brakeLeft = a; Save.Write(); Settings(); }); y -= gap;
            Tog(c.transform, "shake", VoltFont.ShakeI, y, Save.D.shake, v => Save.D.shake = v); y -= gap; Tog(c.transform, "vibrate", VoltFont.Buzz, y, Save.D.vibrate, v => Save.D.vibrate = v); y -= gap + 10;
            if (settingsFrom == "menu") { var x = UI.Button(c.transform, Loc.T("reset"), VoltFont.Cross, UI.Style.Danger, ConfirmReset, 32); UI.At(UI.RT(x), 0.5f, 1, 0, y - 10, 620, 104); }
            Pop.On(c, 0, new Vector2(0, -80), false, 0.22f);
        }
        void Label(Transform p, string key, string icon, float y) { float x = 60; if (icon != null) { var i = UI.Text(p, icon, 38, UI.Cyan); i.fit = false; UI.At(i.rectTransform, 0, 1, 74, y, 60, 60); x = 126; } var t = UI.Text(p, Loc.T(key), 34, Color.white, TextAnchor.MiddleLeft); t.weight = 0.04f; UI.At(t.rectTransform, 0, 1, x + 160, y, 320, 50); }
        void Slider(Transform p, string key, string icon, float y, float v, Action<float> set)
        {
            Label(p, key, icon, y); var s = UI.At(UI.Node(p, "slider"), 0, 1, 700, y, 440, 60); var hit = s.gameObject.AddComponent<Panel>(); hit.color = Color.clear; hit.raycastTarget = true; var tr = UI.Box(s, new Color(0.02f, 0.03f, 0.10f, 0.95f), 13); tr.border = 2; tr.borderColor = new Color(0.4f, 0.6f, 1f, 0.5f); UI.At(tr.rectTransform, 0.5f, 0.5f, 0, 0, 440, 26); var f = UI.Box(tr.transform, UI.Cyan, 13); f.bottom = new Color(0.15f, 0.5f, 1f); f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.offsetMin = Vector2.zero;
            var k = UI.Box(tr.transform, Color.white, 27); k.border = 6; k.borderColor = UI.Cyan; UI.At(k.rectTransform, 0, 0.5f, 0, 0, 54, 54); var sb = s.gameObject.AddComponent<SliderBar>(); sb.fill = f.rectTransform; sb.knob = k.rectTransform; sb.Set(v); sb.onChange = set;
        }
        void Pair(Transform p, string key, string icon, float y, string a, string b, bool first, Action<bool> set)
        {
            Label(p, key, icon, y); for (int i = 0; i < 2; i++) { bool me = i == 0; bool on = me == first; var x = UI.Button(p, me ? a : b, null, on ? UI.Style.Main : UI.Style.Ghost, () => { if (!on) set(me); }, 28); x.panel.glow = on ? 12 : 0; x.panel.radius = 26; UI.At(UI.RT(x), 0, 1, 588 + i * 228, y, 214, 84); }
        }
        void Tog(Transform p, string key, string icon, float y, bool v, Action<bool> set)
        {
            Label(p, key, icon, y); var tr = UI.Box(p, Color.gray, 32); tr.raycastTarget = true; tr.border = 3; tr.borderColor = new Color(0.6f, 0.8f, 1f, 0.6f); UI.At(tr.rectTransform, 0, 1, 850, y, 136, 66); var k = UI.Box(tr.transform, Color.white, 25); UI.At(k.rectTransform, 0.5f, 0.5f, 0, 0, 50, 50); var g = tr.gameObject.AddComponent<Toggle2>(); g.track = tr; g.knob = k.rectTransform; g.value = v; var b = tr.gameObject.AddComponent<Btn>(); b.panel = tr; b.onClick = () => { g.value = !g.value; set(g.value); Save.Write(); };
        }
        void ConfirmReset()
        {
            ClosePopup(); popup = UI.Fill(UI.Node(canvas, "confirm")); FadeOnTop(); var s = UI.Box(popup, new Color(0, 0, 0.03f, 0.75f), 0); s.raycastTarget = true; UI.Fill(s.rectTransform, -4, -4, -4, -4); var c = UI.Card(popup, 48); UI.At(c.rectTransform, 0.5f, 0.5f, 0, 0, 900, 560); c.borderColor = new Color(1, 0.4f, 0.5f, 0.8f); var t = UI.Text(c.transform, Loc.T("resetq"), 40, Color.white); t.wrap = true; UI.At(t.rectTransform, 0.5f, 1, 0, -170, 780, 220);
            var y = UI.Button(c.transform, Loc.T("yes"), null, UI.Style.Danger, () => { Save.ResetProgress(); ClosePopup(); Sel = -1; Backdrop.I.Off(); settingsFrom = "menu"; Open("menu"); }, 34); UI.At(UI.RT(y), 0.5f, 0, -205, 110, 380, 120); var n = UI.Button(c.transform, Loc.T("no"), null, UI.Style.Second, ClosePopup, 34); UI.At(UI.RT(n), 0.5f, 0, 205, 110, 380, 120); Pop.On(c, 0, Vector2.zero, true, 0.25f);
        }

        // ------------------------------------------------------------------ pause
        public void Pause()
        {
            var r = New("pause"); var s = UI.Box(r, new Color(0.01f, 0.015f, 0.07f, 0.78f), 0); s.raycastTarget = true; UI.Fill(s.rectTransform, -4, -4, -4, -4); var t = UI.Text(r, Loc.T("pause"), 70, Color.white); t.weight = 0.1f; t.bottom = UI.Cyan; t.outline = 0.12f; UI.At(t.rectTransform, 0.5f, 0.5f, 0, 420, 940, 100); var l = UI.Text(r, Loc.T("level", G.Level + 1) + "  " + Loc.T("lv" + G.Level), 34, UI.Dim); UI.At(l.rectTransform, 0.5f, 0.5f, 0, 334, 900, 50);
            string[] k = { "resume", "restart", "settings", "quitlevel" }; string[] ic = { VoltFont.Play, VoltFont.Restart, VoltFont.Gear, VoltFont.Home }; Action[] a = { () => G.Pause(false), () => G.Fly(G.Level), () => { settingsFrom = "pause"; Settings(); }, () => G.ToScreen("map") };
            for (int i = 0; i < 4; i++) { var b = UI.Button(r, Loc.T(k[i]), ic[i], i == 0 ? UI.Style.Main : UI.Style.Second, a[i], i == 0 ? 48 : 38); UI.At(UI.RT(b), 0.5f, 0.5f, 0, 190 - i * 158, 720, i == 0 ? 148 : 128); Pop.On(b, i * 0.05f, new Vector2(0, -60), false, 0.25f); }
        }

        // ------------------------------------------------------------------ result
        public void Result(LevelRun run, bool won, bool finale)
        {
            var r = New("result"); var b = run.B; if (won && b.index == 4) { finale = true; Shade(r, 0.38f, 0.84f); Fireworks(run); } else Shade(r, 0.72f, 0.88f); string head = won ? (finale ? "finale" : "won") : run.Loss == LossKind.Energy ? "lostenergy" : run.Loss == LossKind.Shore ? "lostshore" : "lost"; var t = UI.Text(r, Loc.T(head), 72, won ? Color.white : new Color(1, 0.75f, 0.75f)); t.weight = 0.07f; t.tracking = 2.4f; t.outline = 0.10f; t.glow = 0.3f; t.bottom = won ? UI.Cyan : UI.Pink; UI.At(t.rectTransform, 0.5f, 1, 0, -240 - Top(), 980, 110); Pop.On(t, 0.05f, Vector2.zero, true);
            var sub = UI.Text(r, finale ? Loc.T("finale2") : won ? Loc.T("lv" + b.index) : run.Boss != null ? Loc.T("atboss") : Loc.T("progress", Mathf.FloorToInt(run.Progress * 100)), 34, UI.Dim); UI.At(sub.rectTransform, 0.5f, 1, 0, -326 - Top(), 960, 50);
            bool[] got = { won, won && run.LivesLost <= 1, won && run.CoinsPlaced > 0 && run.CoinsTaken * 4 >= run.CoinsPlaced * 3 }; // each star shows its own condition
            float y = 1370;
            if (won) for (int i = 0; i < 3; i++)
                {
                    bool g = got[i]; float sy = y + (i == 1 ? 40 : 0); var bg = UI.Text(r, VoltFont.Star, 150, new Color(0.13f, 0.16f, 0.32f, 0.95f)); bg.fit = false; bg.outline = 0.1f; bg.outlineColor = new Color(0.4f, 0.5f, 0.85f, 0.6f); UI.At(bg.rectTransform, 0.5f, 0, (i - 1) * 250, sy, 220, 220);
                    if (g) { var s = UI.Text(r, VoltFont.Star, 150, new Color(1f, 0.88f, 0.4f)); s.fit = false; s.bottom = new Color(1f, 0.52f, 0.12f); s.outline = 0.08f; s.glow = 0.5f; s.outlineColor = new Color(1, 0.95f, 0.7f, 1); UI.At(s.rectTransform, 0.5f, 0, (i - 1) * 250, sy, 220, 220); int k = i; var p = Pop.On(s, 0.5f + i * 0.38f, new Vector2(0, 180), true, 0.42f); p.onStart = () => Snd.Play("star", 0.9f, 1 + k * 0.16f, 0); }
                }
            var c = UI.Card(r, 48); UI.At(c.rectTransform, 0.5f, 0, 0, won ? 860 : 1010, 940, won ? 620 : 560); c.borderColor = new Color(b.uiA.r, b.uiA.g, b.uiA.b, 0.7f); Pop.On(c, 0.2f, new Vector2(0, -200)); float ry = -66;
            if (won) for (int i = 0; i < 3; i++) { var k = UI.Text(c.transform, got[i] ? VoltFont.Check : VoltFont.Cross, 30, got[i] ? UI.Green : new Color(0.6f, 0.4f, 0.55f)); k.fit = false; UI.At(k.rectTransform, 0, 1, 66, ry, 40, 40); var q = UI.Text(c.transform, Loc.T("star" + (i + 1)), 30, got[i] ? Color.white : UI.Dim, TextAnchor.MiddleLeft); UI.At(q.rectTransform, 0, 1, 500, ry, 770, 40); if (i == 2) { var h = UI.Text(c.transform, run.CoinsTaken + "/" + run.CoinsPlaced, 28, UI.Gold, TextAnchor.MiddleRight); UI.At(h.rectTransform, 1, 1, -110, ry, 140, 40); q.rectTransform.sizeDelta = new Vector2(620, 40); q.rectTransform.anchoredPosition = new Vector2(425, ry); } ry -= 58; }
            else { var tip = UI.Text(c.transform, Loc.T("tip" + (run.Loss == LossKind.Energy ? 0 : run.Boss != null ? 1 : run.Loss == LossKind.Shore ? 2 : G.Runs % 4)), 32, new Color(0.8f, 0.95f, 1f)); tip.wrap = true; UI.At(tip.rectTransform, 0.5f, 1, 0, -100, 820, 100); ry = -190; }
            var line = UI.Box(c.transform, new Color(0.4f, 0.6f, 1f, 0.3f), 1); UI.At(line.rectTransform, 0.5f, 1, 0, ry + 14, 840, 3); ry -= 36;
            Row(c.transform, "kills", run.Kills, ry, 0.6f, Color.white, ""); ry -= 58; Row(c.transform, "score", run.Score, ry, 0.7f, Color.white, ""); if (run.Record) { var nb = UI.Text(c.transform, Loc.T("newbest"), 26, UI.Green); nb.weight = 0.08f; UI.At(nb.rectTransform, 0.5f, 1, 40, ry, 300, 40); } ry -= 58; Row(c.transform, "coins", run.Coins, ry, 0.8f, UI.Gold, "+"); ry -= 58; if (won) { Row(c.transform, "bonus", run.Bonus, ry, 0.9f, UI.Gold, "+"); ry -= 58; }
            Row(c.transform, "total", Save.D.coins, ry - 8, 1.1f, UI.Gold, "", 38);
            Btn m; if (won) m = b.index < 4 ? UI.Button(r, Loc.T("next"), VoltFont.Right, UI.Style.Main, () => { Sel = b.index + 1; G.Fly(b.index + 1); }, 42) : UI.Button(r, Loc.T("map"), VoltFont.Star, UI.Style.Main, () => G.ToScreen("map"), 46); else m = UI.Button(r, Loc.T("retry"), VoltFont.Restart, UI.Style.Main, () => G.Fly(b.index), 46);
            m.pulse = true; UI.At(UI.RT(m), 0.5f, 0, 0, 400, 760, 160); Pop.On(m, 0.6f, new Vector2(0, -160));
            string[] ic = { VoltFont.Home, VoltFont.Plane, VoltFont.Restart }; Action[] ac = { () => G.ToScreen("map"), () => G.Go(() => { G.ToScreenNow(); hangarFrom = "map"; Open("hangar"); }), () => G.Fly(b.index) }; int cnt = won ? 3 : 2; for (int i = 0; i < cnt; i++) { var x = UI.Button(r, null, ic[i], UI.Style.Second, ac[i], 46); UI.At(UI.RT(x), 0.5f, 0, (i - (cnt - 1) * 0.5f) * 250, 218, 220, 130); if (i == 1) Affordable(x); Pop.On(x, 0.7f + i * 0.05f, new Vector2(0, -160)); }
        }
        /// the last level ends with fireworks over the harbour
        void Fireworks(LevelRun run)
        {
            Color[] c = { UI.Cyan, UI.Pink, UI.Gold, new Color(0.5f, 1f, 0.6f), new Color(0.7f, 0.5f, 1f) }; float next = 0.3f; int n = 0;
            ticks.Add(() =>
            {
                next -= Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (next > 0 || !run) return; next = UnityEngine.Random.Range(0.28f, 0.7f); n++;
                Color a = c[UnityEngine.Random.Range(0, c.Length)]; Vector3 p = run.ToWorld(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(4f, run.ZHi - 3), 2f);
                Fx.I.Glow1(p, Vector3.zero, 6f, 0.35f, new Color(a.r, a.g, a.b, 0.6f)); for (int ring = 1; ring <= 2; ring++) for (int i = 0; i < 26; i++) { Vector3 d = Quaternion.Euler(0, i * 360f / 26, 0) * Vector3.forward; Fx.I.Glow1(p, d * (ring * 4.2f) + new Vector3(0, 0, run.Speed), 1.5f, 1.1f + ring * 0.25f, a); }
                Fx.I.Spark(p, Color.white, 14, 9); if (n < 14) Snd.Play("boom1", 0.28f, UnityEngine.Random.Range(1.1f, 1.5f), 0.1f);
            });
        }
        void Row(Transform p, string key, int v, float y, float delay, Color c, string pre, float size = 32)
        {
            var a = UI.Text(p, Loc.T(key), size, UI.Dim, TextAnchor.MiddleLeft); UI.At(a.rectTransform, 0, 1, 246, y, 400, 46); var t = UI.Text(p, pre + "0", size, c, TextAnchor.MiddleRight); t.weight = 0.07f; UI.At(t.rectTransform, 1, 1, -210, y, 330, 46); float d = -delay; int shown = 0; ticks.Add(() => { if (!t || shown == v) return; d += Mathf.Min(Time.unscaledDeltaTime, 0.05f); int n = Mathf.RoundToInt(v * Ease.OutCubic(d / 0.7f)); if (d <= 0) n = 0; if (n != shown) { shown = n; t.text = pre + n; Snd.Play("count", 0.25f, 1, 0.05f); } });
        }
    }
}
