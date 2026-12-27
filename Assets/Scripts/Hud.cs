using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public class Hud
    {
        readonly Game G; readonly LevelRun L; public readonly RectTransform Root; readonly SdfText[] hearts = new SdfText[3]; readonly RectTransform energyFill, energyBox, bossBox, bossFill, bossLag, progDot, toast, hint, banner; readonly Panel energyP, bossP; readonly SdfText coins, pct, toastT, toastI, hintT, bossName, bannerA, bannerB, bolt; readonly Panel[] slots = new Panel[3]; readonly SdfText[] slotI = new SdfText[3];
        readonly HoldBtn brake; readonly Panel brakeP; readonly SdfText brakeT; float toastTm, hintTm, bannerTm, shownCoins, lag = 1, lowT; int lives = 3; readonly float[] heartPop = new float[3]; float coinPop; readonly CanvasGroup rootG, toastG, hintG, bannerG; bool hidden; RectTransform low;
        readonly HashSet<string> said = new HashSet<string>(); bool tut;

        public Hud(Game g, Transform canvas, LevelRun l)
        {
            G = g; L = l; Root = UI.Fill(UI.Node(canvas, "hud")); rootG = Root.gameObject.AddComponent<CanvasGroup>();
            float top = 0; Rect sa = Screen.safeArea; if (Screen.height > 0) top = (Screen.height - sa.yMax) / Screen.height * 1920f;
            // ---- top left: lives and coins
            var bar = UI.At(UI.Node(Root, "top"), 0.5f, 1, 0, -78 - top, 1080, 156);
            for (int i = 0; i < 3; i++) { hearts[i] = UI.Text(bar, VoltFont.Heart, 40, UI.Pink); hearts[i].fit = false; hearts[i].outline = 0.16f; UI.At(hearts[i].rectTransform, 0, 0.5f, 62 + i * 62, 22, 60, 60); }
            var ci = UI.Text(bar, VoltFont.Coin, 32, UI.Gold); ci.fit = false; ci.outline = 0.14f; UI.At(ci.rectTransform, 0, 0.5f, 58, -42, 50, 50);
            coins = UI.Text(bar, "0", 32, Color.white, TextAnchor.MiddleLeft); coins.outline = 0.16f; coins.weight = 0.06f; UI.At(coins.rectTransform, 0, 0.5f, 170, -42, 160, 50);
            // ---- energy
            energyBox = UI.At(UI.Node(bar, "energy"), 0.5f, 0.5f, 26, 20, 470, 62);
            var eb = UI.Box(energyBox, new Color(0.02f, 0.03f, 0.10f, 0.82f), 31); eb.border = 4; eb.borderColor = new Color(0.55f, 0.85f, 1f, 0.75f); UI.Fill(eb.rectTransform);
            var eh = UI.Fill(UI.Node(energyBox, "h"), 9, 9, 9, 9); energyFill = UI.Node(eh, "f"); energyP = energyFill.gameObject.AddComponent<Panel>(); energyP.raycastTarget = false; energyP.radius = 22; energyP.shine = 0.8f; energyFill.anchorMin = Vector2.zero; energyFill.anchorMax = Vector2.one; energyFill.offsetMin = energyFill.offsetMax = Vector2.zero;
            bolt = UI.Text(energyBox, VoltFont.Bolt, 40, UI.Cyan); bolt.fit = false; bolt.outline = 0.2f; bolt.glow = 0.4f; UI.At(bolt.rectTransform, 0, 0.5f, -6, 0, 70, 70); pct = UI.Text(energyBox, "", 26, Color.white); pct.outline = 0.2f; pct.weight = 0.05f; UI.Fill(pct.rectTransform);
            // ---- progress
            var pr = UI.At(UI.Node(bar, "prog"), 0.5f, 0.5f, 26, -44, 430, 12); var pb = UI.Box(pr, new Color(0.02f, 0.03f, 0.10f, 0.7f), 6); UI.Fill(pb.rectTransform); var dot = UI.Text(pr, VoltFont.Plane, 26, Color.white); dot.fit = false; dot.outline = 0.2f; progDot = UI.At(dot.rectTransform, 0, 0.5f, 0, 0, 40, 40);
            var fl = UI.Text(pr, VoltFont.Star, 24, UI.Gold); fl.fit = false; fl.outline = 0.2f; UI.At(fl.rectTransform, 1, 0.5f, 14, 0, 40, 40);
            var pause = UI.Button(bar, null, VoltFont.Pause, UI.Style.Ghost, () => G.Pause(true), 36); pause.panel.radius = 30; UI.At(UI.RT(pause), 1, 0.5f, -72, 8, 100, 100);
            // ---- parts
            bool bl = Save.D.brakeLeft; string[] ic = { VoltFont.WingI, VoltFont.CannonI, VoltFont.EngineI };
            for (int i = 0; i < 3; i++) { slots[i] = UI.Box(Root, new Color(0.03f, 0.04f, 0.12f, 0.55f), 20); slots[i].border = 3; slots[i].borderColor = new Color(0.5f, 0.6f, 0.9f, 0.35f); UI.At(slots[i].rectTransform, bl ? 1 : 0, 0, bl ? -62 : 62, 70 + i * 86, 76, 76); slotI[i] = UI.Text(slots[i].transform, ic[i], 30, new Color(0.6f, 0.7f, 0.95f, 0.45f)); slotI[i].fit = false; UI.Fill(slotI[i].rectTransform); }
            // ---- brake
            brakeP = UI.Box(Root, new Color(0.95f, 0.30f, 0.30f, 0.85f), 105); brakeP.bottom = new Color(0.62f, 0.08f, 0.24f, 0.9f); brakeP.border = 6; brakeP.borderColor = new Color(1, 0.8f, 0.75f, 0.9f); brakeP.shine = 0.5f; brakeP.raycastTarget = true; UI.At(brakeP.rectTransform, bl ? 0 : 1, 0, bl ? 142 : -142, 152, 210, 210);
            brake = brakeP.gameObject.AddComponent<HoldBtn>(); brakeT = UI.Text(brakeP.transform, Loc.T("brake"), 38, Color.white); brakeT.weight = 0.08f; brakeT.outline = 0.12f; UI.Fill(brakeT.rectTransform, 14, 0, 14, 0);
            // ---- boss
            bossBox = UI.At(UI.Node(Root, "boss"), 0.5f, 1, 0, -218 - top, 860, 96); bossName = UI.Text(bossBox, Loc.T(L.B.index == 0 ? "bs0" : "bs" + L.B.index), 32, Color.white); bossName.outline = 0.18f; bossName.weight = 0.07f; UI.At(bossName.rectTransform, 0.5f, 1, 0, -22, 860, 44);
            var bb = UI.Box(bossBox, new Color(0.08f, 0.01f, 0.05f, 0.85f), 16); bb.border = 4; bb.borderColor = new Color(1, 0.55f, 0.6f, 0.8f); UI.At(bb.rectTransform, 0.5f, 0, 0, 20, 860, 36); var bh = UI.Fill(UI.Node(bb.transform, "h"), 7, 7, 7, 7);
            var lg = UI.Box(bh, new Color(1, 0.95f, 0.8f, 0.8f), 9); bossLag = lg.rectTransform; bossP = UI.Box(bh, new Color(1f, 0.35f, 0.42f), 9); bossP.bottom = new Color(0.85f, 0.08f, 0.35f); bossFill = bossP.rectTransform; foreach (var r in new[] { bossLag, bossFill }) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            for (int i = 1; i < 3; i++) { var tick = UI.Box(bh, new Color(0, 0, 0, 0.6f), 0); UI.At(tick.rectTransform, i / 3f, 0.5f, 0, 0, 5, 24); } bossBox.gameObject.SetActive(false);
            // ---- toast, hint, banner
            toast = UI.At(UI.Node(Root, "toast"), 0.5f, 0.76f, 0, 0, 900, 130); toastG = toast.gameObject.AddComponent<CanvasGroup>(); toastG.alpha = 0; toastI = UI.Text(toast, "", 58, UI.Cyan); toastI.fit = false; toastI.outline = 0.16f; toastI.glow = 0.4f; UI.At(toastI.rectTransform, 0.5f, 1, 0, -20, 100, 100); toastT = UI.Text(toast, "", 44, Color.white); toastT.weight = 0.05f; toastT.tracking = 1.2f; toastT.outline = 0.12f; UI.At(toastT.rectTransform, 0.5f, 0, 0, 20, 900, 60);
            hint = UI.At(UI.Node(Root, "hint"), 0.5f, 0, 0, 340, 900, 108); hintG = hint.gameObject.AddComponent<CanvasGroup>(); hintG.alpha = 0; var hb = UI.Box(hint, new Color(0.03f, 0.05f, 0.15f, 0.86f), 34); hb.border = 3; hb.borderColor = new Color(0.4f, 0.9f, 1f, 0.7f); UI.Fill(hb.rectTransform); hintT = UI.Text(hint, "", 32, Color.white); hintT.wrap = true; UI.Fill(hintT.rectTransform, 34, 10, 34, 10);
            banner = UI.At(UI.Node(Root, "banner"), 0.5f, 0.66f, 0, 0, 1080, 220); bannerG = banner.gameObject.AddComponent<CanvasGroup>(); bannerG.alpha = 0; bannerA = UI.Text(banner, "", 40, UI.Cyan); bannerA.outline = 0.18f; bannerA.weight = 0.04f; UI.At(bannerA.rectTransform, 0.5f, 1, 0, -40, 1000, 60); bannerB = UI.Text(banner, "", 82, Color.white); bannerB.outline = 0.14f; bannerB.weight = 0.03f; bannerB.glow = 0.3f; UI.At(bannerB.rectTransform, 0.5f, 0, 0, 70, 1000, 110);
            low = UI.Fill(UI.Node(Root, "low")); 
            L.OnToast = Toast; Banner(Loc.T("level", L.B.index + 1), Loc.Upper(Loc.T("lv" + L.B.index)), UI.Cyan); tut = L.B.index == 0 && !Save.D.tutorialDone;
        }

        public bool BrakeDown { get { return brake.Down; } }
        public bool OverBrake(Vector2 px) { return RectTransformUtility.RectangleContainsScreenPoint(brakeP.rectTransform, px, null); }
        public void Toast(string t, string icon) { toastT.text = t; toastI.text = icon; toastI.color = icon == VoltFont.Heart ? UI.Pink : UI.Cyan; toastTm = 1.9f; }
        public void Hint(string key, float s = 4.2f) { if (!said.Add(key)) return; hintT.text = Loc.T(key); hintTm = s; }
        void Banner(string a, string b, Color c) { bannerA.text = a; bannerB.text = b; bannerA.color = c; bannerTm = 2.6f; }
        public void Hide() { hidden = true; }
        public void Close() { if (Root) Object.Destroy(Root.gameObject); }

        void Tutorial()
        {
            bool pc = !Application.isMobilePlatform; if (L.State == RunState.Fly)
            {
                if (tut)
                {
                    if (hintTm <= 0) { if (L.StateT > 0.4f) Hint(pc ? "t_dragpc" : "t_drag"); if (said.Contains(pc ? "t_dragpc" : "t_drag") && hintTm <= 0) Hint("t_shore", 3.4f); }
                    foreach (var k in L.Picks.All) { if (k.kind == 1 && k.pos.z - L.Scroll < L.ZHi - 6) { if (!said.Contains("t_charge")) { hintTm = 0; Hint("t_charge", 3.5f); } else if (hintTm <= 0) Hint(pc ? "t_brakepc" : "t_brake", 5); } if (k.kind == 2 && k.pos.z - L.Scroll < L.ZHi - 5) Hint("t_part", 3.5f); }
                }
            }
            if (L.State == RunState.Boss && L.B.index == 0 && L.Zones.All.Count > 0 && Save.D.stars[0] == 0) Hint("t_zone", 3.5f);
        }

        public void Tick()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime; var P = L.P; rootG.alpha = Mathf.MoveTowards(rootG.alpha, hidden ? 0 : 1, dt * 4); if (hidden) { rootG.blocksRaycasts = false; return; }
            Tutorial();
            for (int i = 0; i < 3; i++) { bool on = i < P.Lives; if ((i < lives) != on) heartPop[i] = 1; heartPop[i] = Mathf.MoveTowards(heartPop[i], 0, dt * 2.5f); float s = 1 + heartPop[i] * 0.7f + (on && P.Lives == 1 ? 0.10f * Mathf.Sin(t * 9) : 0); hearts[i].transform.localScale = new Vector3(s, s, 1); hearts[i].color = Color.Lerp(on ? UI.Pink : new Color(0.25f, 0.28f, 0.42f, 0.75f), Color.white, heartPop[i]); } lives = P.Lives;
            if (Mathf.RoundToInt(shownCoins) != L.Coins) { shownCoins = L.Coins; coinPop = 1; coins.text = L.Coins.ToString(); } coinPop = Mathf.MoveTowards(coinPop, 0, dt * 5); coins.transform.localScale = Vector3.one * (1 + coinPop * 0.22f);
            float e = P.Energy; energyFill.anchorMax = new Vector2(Mathf.Max(0.07f, e), 1); bool lowE = e < 0.25f; Color c = P.Charging ? Color.Lerp(UI.Cyan, Color.white, 0.35f + 0.35f * Mathf.Sin(t * 20)) : lowE ? Color.Lerp(new Color(1, 0.2f, 0.3f), new Color(1, 0.7f, 0.4f), 0.5f + 0.5f * Mathf.Sin(t * 12)) : e < 0.5f ? Color.Lerp(new Color(1f, 0.62f, 0.2f), UI.Cyan, (e - 0.25f) * 4) : UI.Cyan; energyP.color = c; energyP.bottom = c * 0.72f + new Color(0, 0, 0, 0.28f); energyP.Refresh(); bolt.color = c; bolt.transform.localScale = Vector3.one * (P.Charging ? 1.25f + 0.1f * Mathf.Sin(t * 22) : lowE ? 1.1f + 0.12f * Mathf.Sin(t * 12) : 1);
            string ps = "%" + Mathf.CeilToInt(e * 100); if (Loc.Lang == 1) ps = Mathf.CeilToInt(e * 100) + "%"; if (pct.text != ps) pct.text = ps; energyBox.localScale = Vector3.one * (lowE ? 1.0f + 0.025f * Mathf.Sin(t * 12) : 1);
            if (lowE && !said.Contains("low") && L.Live) { said.Add("low"); Toast(Loc.T("lowenergy"), VoltFont.Bolt); toastI.color = new Color(1, 0.4f, 0.4f); } if (e > 0.6f) said.Remove("low");
            progDot.anchorMin = progDot.anchorMax = new Vector2(L.Progress * 0.92f, 0.5f);
            bool[] has = { P.HasWing, P.HasCannon, P.HasEngine }; for (int i = 0; i < 3; i++) { slotI[i].color = has[i] ? Color.white : new Color(0.6f, 0.7f, 0.95f, 0.35f); slots[i].color = has[i] ? new Color(0.10f, 0.55f, 0.80f, 0.85f) : new Color(0.03f, 0.04f, 0.12f, 0.45f); slots[i].borderColor = has[i] ? new Color(0.7f, 1f, 1f, 0.95f) : new Color(0.5f, 0.6f, 0.9f, 0.3f); slots[i].Refresh(); }
            float b = L.BrakeAmt; brakeP.transform.localScale = Vector3.one * (1 - 0.09f * b); brakeP.glow = 34 * b; brakeP.Refresh();
            bool boss = L.Boss != null && L.State == RunState.Boss; if (boss != bossBox.gameObject.activeSelf) { bossBox.gameObject.SetActive(boss); if (boss) Banner(Loc.T("boss"), Loc.T("bs" + L.B.index), UI.Pink); }
            if (boss) { float h = L.Boss.HpFrac; lag = Mathf.MoveTowards(lag, h, dt * 0.35f); bossFill.anchorMax = new Vector2(Mathf.Max(0.012f, h), 1); bossLag.anchorMax = new Vector2(Mathf.Max(0.012f, lag), 1); }
            toastTm -= dt; Show(toastG, toast, toastTm, 1.9f); hintTm -= dt; hintG.alpha = Mathf.MoveTowards(hintG.alpha, hintTm > 0 ? 1 : 0, dt * 5); bannerTm -= dt; Show(bannerG, banner, bannerTm, 2.6f);
        }
        static void Show(CanvasGroup g, RectTransform r, float left, float total) { float a = Mathf.Clamp01((total - left) * 6), z = Mathf.Clamp01(left * 3.5f); g.alpha = a * z; float s = Mathf.Lerp(0.7f, 1f, Ease.OutBack(a)) * Mathf.Lerp(1.08f, 1f, z); r.localScale = new Vector3(s, s, 1); }
    }
}
