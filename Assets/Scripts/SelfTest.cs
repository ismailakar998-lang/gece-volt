using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GeceVolt
{
    /// -selftest: taps through the whole interface with real raycasts and checks the rules. Prints SELF lines to the log.
    public class SelfTest : MonoBehaviour
    {
        int ok, bad; Game G { get { return Game.I; } }
        void Check(string n, bool c, string extra = "") { if (c) ok++; else bad++; Debug.Log("SELF " + (c ? "ok   " : "FAIL ") + n + (extra == "" ? "" : "  [" + extra + "]")); }
        static IEnumerator W(float s) { yield return new WaitForSecondsRealtime(s); }

        List<Btn> Btns() { return FindObjectsByType<Btn>().Where(b => b.isActiveAndEnabled).ToList(); }
        Btn Find(string label) { return Btns().FirstOrDefault(b => b.label != null && b.label.text == label); }
        Btn Icon(string icon) { return Btns().FirstOrDefault(b => b.label == null && b.icon != null && b.icon.text == icon); }

        /// a real tap: raycast at the middle of the button, press and release whatever is on top there
        bool Tap(Component c)
        {
            if (c == null) return false; var rt = (RectTransform)c.transform; Vector2 p = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center)); if (p.x < 0 || p.y < 0 || p.x > Screen.width || p.y > Screen.height) return false; var e = new PointerEventData(EventSystem.current) { position = p, button = PointerEventData.InputButton.Left }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(e, hits); if (hits.Count == 0) return false; var top = hits[0].gameObject; e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0]; if (top != c.gameObject && !top.transform.IsChildOf(c.transform)) { Debug.Log("SELF covered by " + top.name + " under " + top.transform.parent.name); return false; }
            ExecuteEvents.ExecuteHierarchy(top, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.ExecuteHierarchy(top, e, ExecuteEvents.pointerUpHandler); ExecuteEvents.ExecuteHierarchy(top, e, ExecuteEvents.pointerClickHandler); return true;
        }
        IEnumerator TapWait(string name, Component c, float w = 0.9f) { bool t = Tap(c); Check("tap " + name, t, c == null ? "not found" : ""); yield return W(w); }

        void Texts(string screen)
        {
            int o = 1 - Loc.Lang; var other = new HashSet<string>(); var mine = new HashSet<string>(); foreach (var k in Loc.All) { if (k.Value[0] != k.Value[1]) other.Add(k.Value[o]); mine.Add(k.Value[Loc.Lang]); } other.ExceptWith(mine); var wrong = new List<string>(); var small = new List<string>();
            foreach (var t in FindObjectsByType<SdfText>()) { if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue; if (other.Contains(t.text)) wrong.Add(t.text); var r = t.rectTransform.rect; if (t.fit && !t.wrap && t.Measure() > r.width * 1.45f) small.Add(t.text); }
            Check(screen + " texts in " + Save.D.lang, wrong.Count == 0, string.Join(" | ", wrong)); Check(screen + " texts fit " + Save.D.lang, small.Count == 0, string.Join(" | ", small));
        }

        IEnumerator Start()
        {
            yield return W(0.5f); string mark = Path.Combine(Path.GetDirectoryName(Save.FilePath), "deneme-izi.txt");
            if (File.Exists(mark))
            {
                // second start: did everything from the first process survive?
                string want = File.ReadAllText(mark); string got = JsonUtility.ToJson(Save.D); Check("save survived restart", want == got, want == got ? "" : want + " <> " + got); File.Delete(mark); Done(); yield break;
            }
            // ---------------- letters
            var miss = new HashSet<char>(); var hat = new List<string>(); foreach (var k in Loc.All) for (int l = 0; l < 2; l++) foreach (char c in k.Value[l] + k.Value[l].ToUpper(new System.Globalization.CultureInfo("tr-TR"))) { if (c == ' ' || c == '{' || c == '}') continue;      // braces only mark where a number goes
                    var g = VoltFont.Get(c); if (g == null || !g.ok) miss.Add(c); if ("âîûÂÎÛ".IndexOf(c) >= 0) hat.Add(k.Key); }
            Check("every letter has a glyph", miss.Count == 0, string.Join("", miss)); Check("no hatted letters", hat.Count == 0, string.Join(",", hat));
            // ---------------- a fresh save
            Save.D = new SaveData { lang = "tr" }; Save.Write(); Check("only level 1 open", Save.LevelOpen(0) && !Save.LevelOpen(1)); 
            foreach (string lang in new[] { "tr", "en" })
            {
                Save.D.lang = lang; foreach (string s in new[] { "menu", "map", "hangar", "settings" }) { G.Scr.Open(s); yield return W(0.7f); Texts(s); }
            }
            // ---------------- language button in settings
            G.Scr.Open("settings"); yield return W(0.5f); yield return TapWait("TÜRKÇE", Find("TÜRKÇE"), 0.5f); Check("language is tr", Save.D.lang == "tr"); Texts("settings"); yield return TapWait("ENGLISH", Find("ENGLISH"), 0.5f); Check("language is en", Save.D.lang == "en"); Texts("settings"); yield return TapWait("TÜRKÇE", Find("TÜRKÇE"), 0.5f);
            bool bl = Save.D.brakeLeft; yield return TapWait("brake side", Find(Loc.T(bl ? "right" : "left")), 0.4f); Check("brake side changed", Save.D.brakeLeft != bl); yield return TapWait("brake side back", Find(Loc.T(bl ? "left" : "right")), 0.4f); Check("brake side restored", Save.D.brakeLeft == bl);
            bool sh = Save.D.shake; var tg = FindObjectsByType<Toggle2>().OrderByDescending(t => t.transform.position.y).ToList(); Check("two toggles", tg.Count == 2); yield return TapWait("shake toggle", tg[0], 0.3f); Check("shake toggled", Save.D.shake != sh); yield return TapWait("shake toggle", tg[0], 0.3f);
            var sl = FindObjectsByType<SliderBar>(); Check("three sliders", sl.Length == 3); float before = Save.D.music; foreach (var s in sl) Tap(s); yield return W(0.2f); Check("slider moved music", Mathf.Abs(Save.D.music - 0.5f) < 0.03f, Save.D.music.ToString()); Save.D.music = before; Save.D.sfx = 0.9f; Save.D.sens = 1.15f;
            yield return TapWait("settings back", Icon(VoltFont.Left)); Check("settings closed to menu", G.Scr.Now == "menu", G.Scr.Now);
            // ---------------- menu, map, hangar
            yield return TapWait("play", Find(Loc.T("play")), 1.6f); Check("map open", G.Scr.Now == "map", G.Scr.Now); Btn locked = Btns().FirstOrDefault(b => b.panel.tex != null && b.transform.parent.name == "node1"); yield return TapWait("locked level", locked, 0.4f); Check("locked level can not be flown", Find(Loc.T("fly")) == null); Btn first = Btns().FirstOrDefault(b => b.panel.tex != null && b.transform.parent.name == "node0"); yield return TapWait("level 1", first, 0.5f); Check("fly button there", Find(Loc.T("fly")) != null);
            yield return TapWait("hangar from map", Find(Loc.T("hangar")), 1.2f); Check("hangar open", G.Scr.Now == "hangar", G.Scr.Now); Save.D.coins = 160; G.Scr.Open("hangar"); yield return W(0.5f);
            yield return TapWait("next plane", Icon(VoltFont.Right), 0.5f); yield return TapWait("buy", Btns().FirstOrDefault(b => b.icon != null && b.icon.text == VoltFont.Coin), 0.5f); Check("bought plane 2", Save.D.planes[1] && Save.D.plane == 1 && Save.D.coins == 10, "coins " + Save.D.coins);
            yield return TapWait("next plane", Icon(VoltFont.Right), 0.5f); Tap(Btns().FirstOrDefault(b => b.icon != null && b.icon.text == VoltFont.Coin)); yield return W(0.3f); Check("too expensive plane stays locked", !Save.D.planes[2] && Save.D.coins == 10); yield return TapWait("previous plane", Icon(VoltFont.Left) == null ? null : Btns().Where(b => b.label == null && b.icon != null && b.icon.text == VoltFont.Left).OrderBy(b => b.transform.position.y).First(), 0.4f); Tap(Btns().Where(b => b.label == null && b.icon != null && b.icon.text == VoltFont.Left).OrderBy(b => b.transform.position.y).First()); yield return W(0.4f); yield return TapWait("select plane 1", Find(Loc.T("select")), 0.5f); Check("plane 1 selected", Save.D.plane == 0);
            // ---------------- flight rules
            G.StartLevel(0); yield return W(2.4f); var r = G.Run; Check("level runs", r != null && r.State == RunState.Fly, r == null ? "" : r.State.ToString()); Texts("hud"); float x0 = r.P.Pos.x; r.P.Drag(new Vector2(2.5f, 0)); yield return W(0.5f); Check("plane follows the drag", r.P.Pos.x > x0 + 1.5f, x0 + " -> " + r.P.Pos.x);
            { r.P.Inv = 5; r.P.Drag(new Vector2(r.River.Center(r.P.Pos.z) - r.P.Pos.x, 0)); yield return W(0.5f); r.P.Inv = 5; var cam = CamRig.I.Cam; float sx = cam.WorldToScreenPoint(r.P.Pos).x; Vector2 f0 = new Vector2(300, 300), f1 = f0; float want = Screen.width * 0.12f; for (int i = 0; i < 10; i++) { var nx = f1 + new Vector2(want / 10, 0); G.TestDrag(f1, nx); f1 = nx; yield return null; } yield return W(0.6f); float got = cam.WorldToScreenPoint(r.P.Pos).x - sx; Check("finger pixels move the plane by about the same pixels", got > want * 0.7f && got < want * Save.D.sens * 1.35f, want.ToString("0") + " px -> " + got.ToString("0") + " px"); }
            // brake: the map slows down, an enemy does not. Two identical drones are timed with and without it.
            float[] map = new float[2], foe = new float[2]; for (int q = 0; q < 2; q++) { r.P.Inv = 5; var d = new Drone(r, 0, 5.5f, r.ZHi - 2, 0, 9999); r.Add(d); if (q == 1) r.BrakeHeld = true; var hold = StartCoroutine(Hold(r, q == 1)); yield return W(0.6f); float s0 = r.Scroll, z0 = d.LZ, t0 = r.T; yield return W(0.8f); map[q] = (r.Scroll - s0) / (r.T - t0); foe[q] = (z0 - d.LZ) / (r.T - t0); StopCoroutine(hold); d.Dead = true; r.BrakeHeld = false; yield return W(0.4f); }
            Check("brake slows the map", map[1] < map[0] * 0.55f, map[0].ToString("0.0") + " -> " + map[1].ToString("0.0")); Check("brake does not slow enemies", Mathf.Abs(foe[1] - foe[0]) < foe[0] * 0.08f, foe[0].ToString("0.00") + " -> " + foe[1].ToString("0.00"));
            float[] sv = new float[2]; for (int q = 0; q < 2; q++) { r.P.Inv = 5; var es = r.Shots.Enemy(r.ToWorld(6, r.ZHi - 2), new Vector3(0, 0, -6)); var hold = StartCoroutine(Hold(r, q == 1)); yield return W(0.5f); float z0 = es.pos.z - r.Scroll, t0 = r.T; yield return W(0.5f); sv[q] = (z0 - (es.pos.z - r.Scroll)) / (r.T - t0); StopCoroutine(hold); r.BrakeHeld = false; yield return W(0.4f); } Check("brake does not slow shots", Mathf.Abs(sv[0] - sv[1]) < 0.3f, sv[0].ToString("0.00") + " -> " + sv[1].ToString("0.00"));
            // energy falls, strips fill it
            float e0 = r.P.Energy; yield return W(0.5f); Check("energy drains", r.P.Energy < e0 || r.P.Charging); r.P.Energy = 0.4f; r.Picks.Strip(r.P.Pos.z - 4, 16, 4, 0); foreach (var k in r.Picks.All) if (k.kind == 1) k.pos.x = r.P.Pos.x; yield return W(0.5f); Check("strip charges", r.P.Energy > 0.45f, r.P.Energy.ToString("0.00"));
            // parts
            for (int i = 0; i < 3; i++) { r.Picks.Part(i, r.P.Pos); yield return W(0.25f); } Check("three parts work", r.P.HasWing && r.P.HasCannon && r.P.HasEngine); int c0 = r.Coins; r.Picks.Coin(r.P.Pos, Vector3.zero, false); yield return W(0.5f); Check("coin collected", r.Coins > c0);
            // pause
            yield return TapWait("pause button", Icon(VoltFont.Pause), 0.4f); float sc = r.Scroll; Texts("pause"); yield return W(0.4f); Check("pause freezes", G.Paused && r.Scroll == sc && G.Scr.Now == "pause"); yield return TapWait("settings in pause", Find(Loc.T("settings")), 0.4f); Check("settings over pause", G.Scr.Now == "settings"); yield return TapWait("back to pause", Icon(VoltFont.Left), 0.4f); Check("pause again", G.Scr.Now == "pause" && G.Paused); yield return TapWait("resume", Find(Loc.T("resume")), 0.4f); Check("resumed", !G.Paused && r.Scroll > sc);
            // losing in three ways
            r.P.Inv = 0; int l0 = r.P.Lives; r.P.Pos.x = r.River.Right(r.P.Pos.z) + 0.2f; r.P.Target.x = 30; yield return W(0.3f); Check("bank costs a life", r.P.Lives == l0 - 1, l0 + " -> " + r.P.Lives); float until = Time.realtimeSinceStartup + 12; while (r.Live && Time.realtimeSinceStartup < until) { r.P.Target.x = 30; yield return null; } Check("three crashes end the run", r.State == RunState.Lost && r.Loss == LossKind.Shore, r.State + " " + r.Loss); yield return W(3.2f); Check("result page", G.Scr.Now == "result", G.Scr.Now); Texts("result"); yield return TapWait("retry", Find(Loc.T("retry")), 3f);
            r = G.Run; Check("restarted", r != null && r.Live && r.P.Lives == 3); r.P.Inv = 99; r.P.Energy = 0.004f; yield return W(0.6f); Check("empty battery ends the run", r.State == RunState.Lost && r.Loss == LossKind.Energy, r.State + " " + r.Loss); yield return W(3.6f); yield return TapWait("home from result", Icon(VoltFont.Home), 1.6f); Check("map after losing", G.Scr.Now == "map" && G.Run == null, G.Scr.Now);
            G.StartLevel(0); yield return W(2.2f); r = G.Run; r.P.Inv = 0; r.Shots.Enemy(r.P.Pos, Vector3.zero); yield return W(0.2f); Check("bullet costs a life", r.P.Lives == 2);
            // win: jump to the boss and beat it with a hammer
            r.P.Safe = true; r.Scroll = r.River.Len - 8; r.P.Pos.z = r.Scroll + r.ZLo + 8; yield return W(4.5f); Check("boss arrived", r.Boss != null && r.State == RunState.Boss); if (r.Boss != null) { r.Boss.Damage(99999, r.Boss.Pos); yield return W(6.5f); } Check("win page", G.Scr.Now == "result" && Save.D.stars[0] > 0, G.Scr.Now + " stars " + Save.D.stars[0]); Texts("win"); Check("level 2 opened", Save.LevelOpen(1)); yield return TapWait("next level", Find(Loc.T("next")), 3f); Check("level 2 runs", G.Run != null && G.Level == 1);
            G.Pause(true); yield return W(0.4f); yield return TapWait("quit to map", Find(Loc.T("quitlevel")), 1.6f); Check("back on map", G.Scr.Now == "map");
            // reset, then values for the restart check
            G.Scr.Open("menu"); yield return W(0.8f); yield return TapWait("settings", Find(Loc.T("settings")), 0.5f); yield return TapWait("erase", Find(Loc.T("reset")), 0.5f); Texts("confirm"); yield return TapWait("cancel", Find(Loc.T("no")), 0.4f); Check("cancel keeps progress", Save.D.stars[0] > 0); yield return TapWait("erase", Find(Loc.T("reset")), 0.5f); yield return TapWait("yes", Find(Loc.T("yes")), 0.8f); Check("progress erased", Save.TotalStars == 0 && Save.D.coins == 0 && Save.D.lang == "tr");
            Save.D.coins = 321; Save.D.stars = new[] { 3, 2, 1, 0, 0 }; Save.D.planes[3] = true; Save.D.plane = 3; Save.D.music = 0.35f; Save.D.brakeLeft = true; Save.Write(); File.WriteAllText(mark, JsonUtility.ToJson(Save.D));
            Check("no missing sounds", Snd.Missing.Count == 0, string.Join(",", Snd.Missing)); Done();
        }
        IEnumerator Hold(LevelRun r, bool on) { while (true) { r.BrakeHeld = on; yield return null; } }
        void Done() { Check("no errors in the log", Game.Errors.Count == 0, string.Join(" | ", Game.Errors.Take(3))); Debug.Log("SELF DONE ok " + ok + " failed " + bad); Application.Quit(); }
    }
}
