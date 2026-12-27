using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeceVolt
{
    /// Text drawn with VoltFont. Size is the cap height in canvas pixels.
    [RequireComponent(typeof(CanvasRenderer))]
    public class SdfText : MaskableGraphic
    {
        public static Material Mat;
        string str = "";
        public float size = 28;
        public TextAnchor align = TextAnchor.MiddleCenter;
        public bool wrap;
        public bool fit = true;
        public float tracking = 2.05f;
        public float weight = 0.0f;
        public float outline = 0f;
        public float glow = 0f;
        public float lineGap = 1.75f;
        public Color outlineColor = new Color(0.02f, 0.02f, 0.08f, 0.9f);
        public Color bottom = Color.clear;

        public string text
        {
            get { return str; }
            set { if (str != value) { str = value ?? ""; SetVerticesDirty(); } }
        }
        public override Texture mainTexture { get { return VoltFont.Atlas; } }
        public override Material defaultMaterial { get { return Mat; } }

        struct Line { public int a, b; public float w; }
        static readonly List<Line> lines = new List<Line>();

        float Adv(char c) { var g = VoltFont.Get(c); return g == null ? 2f : g.adv + tracking; }

        public float Measure()
        {
            float w = 0, best = 0;
            foreach (char c in str) { if (c == '\n') { best = Mathf.Max(best, w); w = 0; } else w += Adv(c); }
            return Mathf.Max(best, w) * size / 7f;
        }

        float Layout(float maxUnits)
        {
            lines.Clear();
            int start = 0, lastSpace = -1; float w = 0, wAtSpace = 0, maxW = 0;
            for (int i = 0; i <= str.Length; i++)
            {
                if (i == str.Length || str[i] == '\n')
                {
                    lines.Add(new Line { a = start, b = i, w = w }); maxW = Mathf.Max(maxW, w);
                    start = i + 1; w = 0; lastSpace = -1; continue;
                }
                if (str[i] == ' ') { lastSpace = i; wAtSpace = w; }
                w += Adv(str[i]);
                if (wrap && w - tracking > maxUnits && lastSpace > start)
                {
                    lines.Add(new Line { a = start, b = lastSpace, w = wAtSpace }); maxW = Mathf.Max(maxW, wAtSpace);
                    i = lastSpace; start = lastSpace + 1; w = 0; lastSpace = -1;
                }
            }
            return maxW;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (string.IsNullOrEmpty(str)) return;
            Rect r = GetPixelAdjustedRect();
            float k = size / 7f;
            float maxW = Layout(r.width / k);
            if (fit && !wrap && r.width > 1 && maxW * k > r.width) k = r.width / maxW;
            if (fit && wrap)
            {
                for (int t = 0; t < 8 && lines.Count * lineGap * 7f * k > r.height * 1.02f && r.height > 1; t++) { k *= 0.93f; Layout(r.width / k); }
            }
            float lh = 7f * lineGap * k;
            int ax = (int)align % 3, ay = (int)align / 3;
            float totalH = 7f * k + (lines.Count - 1) * lh;
            float top = ay == 0 ? r.yMax : ay == 1 ? r.center.y + totalH * 0.5f : r.yMin + totalH;
            Color32 cTop = color, cBot = bottom.a > 0 ? new Color(bottom.r, bottom.g, bottom.b, color.a) : color;
            var kv = new Vector4(weight, outline, glow, 0);
            Vector4 oc = outlineColor;
            for (int li = 0; li < lines.Count; li++)
            {
                Line L = lines[li];
                float width = (L.w - tracking) * k;
                float x = ax == 0 ? r.xMin + 0.5f * k : ax == 1 ? r.center.x - width * 0.5f : r.xMax - width - 0.5f * k;
                float y = top - 7f * k - li * lh;
                for (int i = L.a; i < L.b; i++)
                {
                    var g = VoltFont.Get(str[i]);
                    if (g == null) { x += 2f * k; continue; }
                    if (g.ok)
                    {
                        float x0 = x - VoltFont.PAD * k, y0 = y - VoltFont.YB * k;
                        float x1 = x0 + VoltFont.CW * k, y1 = y0 + VoltFont.CH * k;
                        int n = vh.currentVertCount;
                        UIVertex v = UIVertex.simpleVert;
                        v.uv1 = kv; v.uv2 = oc;
                        float t0 = Mathf.Clamp01((y0 - y) / (7f * k)), t1 = 1f;
                        // gradient follows the cap height, not the cell
                        Color lo = Color.LerpUnclamped((Color)cBot, (Color)cTop, -VoltFont.YB / 7f), hi = Color.LerpUnclamped((Color)cBot, (Color)cTop, (VoltFont.CH - VoltFont.YB) / 7f);
                        v.position = new Vector3(x0, y0); v.uv0 = new Vector2(g.uv.xMin, g.uv.yMin); v.color = lo; vh.AddVert(v);
                        v.position = new Vector3(x0, y1); v.uv0 = new Vector2(g.uv.xMin, g.uv.yMax); v.color = hi; vh.AddVert(v);
                        v.position = new Vector3(x1, y1); v.uv0 = new Vector2(g.uv.xMax, g.uv.yMax); v.color = hi; vh.AddVert(v);
                        v.position = new Vector3(x1, y0); v.uv0 = new Vector2(g.uv.xMax, g.uv.yMin); v.color = lo; vh.AddVert(v);
                        vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
                    }
                    x += (g.adv + tracking) * k;
                }
            }
        }
    }

    /// Rounded rectangle with border, glow and gradient, drawn by a distance field shader.
    [RequireComponent(typeof(CanvasRenderer))]
    public class Panel : MaskableGraphic
    {
        public static Material Mat;
        public float radius = 28, border = 0, glow = 0, shine = 0;
        public Color borderColor = Color.white;
        public Color bottom = Color.clear;
        public float alpha = 1f;
        public Texture tex;
        public float slant;               // horizontal shear in px
        public override Texture mainTexture { get { return tex != null ? tex : s_WhiteTexture; } }
        public override Material defaultMaterial { get { return Mat; } }

        public void Refresh() { SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 0.01f || r.height <= 0.01f) return;
            Vector2 h = r.size * 0.5f, c = r.center;
            float e = glow + 2f;
            float rad = Mathf.Min(radius, Mathf.Min(h.x, h.y));
            UIVertex v = UIVertex.simpleVert;
            v.uv1 = new Vector4(h.x, h.y, rad, border);
            v.uv2 = borderColor;
            v.uv3 = new Vector4(glow, shine, tex != null ? 1 : 0, alpha);
            Color lo = bottom.a > 0 ? bottom : color;
            for (int i = 0; i < 4; i++)
            {
                float sx = i == 0 || i == 1 ? -1 : 1, sy = i == 0 || i == 3 ? -1 : 1;
                Vector2 p = new Vector2(sx * (h.x + e), sy * (h.y + e));
                v.position = new Vector3(c.x + p.x + slant * sy, c.y + p.y);
                v.uv0 = p;
                v.color = sy > 0 ? color : lo;
                vh.AddVert(v);
            }
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(0, 2, 3);
        }
    }

    public class Btn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action onClick;
        public bool on = true;
        public bool pulse;
        public string sound = "click";
        float press, vel; bool down;
        public Panel panel; public SdfText label, icon;

        /// icon and label sit together in the middle of the button
        void Start()
        {
            if (label == null || icon == null) return; float W = ((RectTransform)transform).rect.width, s = icon.size * 1.1f, gap = s * 0.35f, lw = Mathf.Min(label.Measure(), W - s - gap - 44), left = (W - (s + gap + lw)) * 0.5f;
            icon.rectTransform.anchoredPosition = new Vector2(left + s * 0.5f, 0); label.rectTransform.offsetMin = new Vector2(left + s + gap, label.rectTransform.offsetMin.y); label.rectTransform.offsetMax = new Vector2(-(W - left - s - gap - lw) + 4, label.rectTransform.offsetMax.y);
        }
        public void OnPointerDown(PointerEventData e) { if (on) down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
        public void OnPointerExit(PointerEventData e) { down = false; }
        public void OnPointerClick(PointerEventData e) { Click(); }
        public void Click()
        {
            if (!on || onClick == null) { Snd.Play("deny", 0.6f); press = 0.6f; return; }
            Snd.Play(sound, 0.8f); press = 1f; onClick();
        }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float target = down ? 1f : 0f;
            vel += (target - press) * 420f * dt; vel *= Mathf.Exp(-22f * dt); press += vel * dt;
            float s = 1f - press * 0.07f;
            if (pulse) s += Mathf.Sin(Time.unscaledTime * 3.6f) * 0.018f;
            transform.localScale = new Vector3(s, s, 1);
        }
    }

    public class Toggle2 : MonoBehaviour
    {
        public Panel track; public RectTransform knob; public bool value;
        float t;
        void Update()
        {
            t = Mathf.Lerp(t, value ? 1 : 0, Ease.K(16, Time.unscaledDeltaTime));
            knob.anchoredPosition = new Vector2(Mathf.Lerp(-34, 34, t), 0);
            track.color = Color.Lerp(new Color(0.16f, 0.18f, 0.30f), UI.Cyan * 0.8f, t); track.Refresh();
        }
    }

    public class SliderBar : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform fill, knob; public float value; public Action<float> onChange; public Action onRelease;
        RectTransform rt;
        void Awake() { rt = (RectTransform)transform; }
        public void Set(float v)
        {
            value = Mathf.Clamp01(v);
            fill.anchorMax = new Vector2(Mathf.Max(0.02f, value), 1); fill.offsetMax = Vector2.zero;
            knob.anchorMin = knob.anchorMax = new Vector2(value, 0.5f); knob.anchoredPosition = Vector2.zero;
        }
        void From(PointerEventData e)
        {
            Vector2 p;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out p)) return;
            Set((p.x - rt.rect.xMin) / rt.rect.width);
            if (onChange != null) onChange(value);
        }
        public void OnPointerDown(PointerEventData e) { From(e); }
        public void OnDrag(PointerEventData e) { From(e); }
    }

    /// Small helpers that build the interface from code. Reference resolution 1080 x 1920.
    public static class UI
    {
        public static readonly Color Cyan = new Color(0.20f, 0.92f, 1f);
        public static readonly Color Gold = new Color(1f, 0.80f, 0.25f);
        public static readonly Color Pink = new Color(1f, 0.26f, 0.52f);
        public static readonly Color Navy = new Color(0.045f, 0.06f, 0.15f, 0.93f);
        public static readonly Color Navy2 = new Color(0.09f, 0.11f, 0.25f, 0.95f);
        public static readonly Color Dim = new Color(0.62f, 0.70f, 0.88f);
        public static readonly Color Green = new Color(0.35f, 1f, 0.62f);

        public static RectTransform Node(Transform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)g.transform;
            r.SetParent(parent, false);
            return r;
        }
        /// anchor point (0..1), offset from it and size
        public static RectTransform At(RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            return r;
        }
        public static RectTransform Fill(RectTransform r, float l = 0, float b = 0, float ri = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-ri, -t);
            return r;
        }
        public static SdfText Text(Transform p, string s, float size, Color c, TextAnchor al = TextAnchor.MiddleCenter)
        {
            var r = Node(p, "t");
            var t = r.gameObject.AddComponent<SdfText>();
            t.text = s; t.size = size; t.color = c; t.align = al; t.raycastTarget = false;
            return t;
        }
        public static Panel Box(Transform p, Color c, float radius = 28)
        {
            var r = Node(p, "box");
            var b = r.gameObject.AddComponent<Panel>();
            b.color = c; b.radius = radius; b.raycastTarget = false;
            return b;
        }
        public static Panel Card(Transform p, float radius = 40)
        {
            var b = Box(p, new Color(0.10f, 0.125f, 0.27f, 0.96f), radius);
            b.bottom = new Color(0.04f, 0.05f, 0.13f, 0.97f);
            b.border = 3; b.borderColor = new Color(0.35f, 0.62f, 1f, 0.55f); b.shine = 0.25f;
            return b;
        }
        public enum Style { Main, Second, Ghost, Gold, Danger }
        public static Btn Button(Transform p, string label, string icon, Style st, Action click, float textSize = 34)
        {
            var b = Box(p, Color.white, 34);
            b.raycastTarget = true;
            Color tc = Color.white;
            b.shine = 0.7f;
            switch (st)
            {
                case Style.Main:
                    b.color = new Color(0.16f, 0.80f, 1f); b.bottom = new Color(0.10f, 0.36f, 0.95f); b.border = 4; b.borderColor = new Color(0.75f, 0.97f, 1f, 0.9f); b.glow = 26; break;
                case Style.Gold:
                    b.color = new Color(1f, 0.82f, 0.28f); b.bottom = new Color(0.98f, 0.47f, 0.12f); b.border = 4; b.borderColor = new Color(1f, 0.95f, 0.7f, 0.9f); b.glow = 18; break;
                case Style.Danger:
                    b.color = new Color(1f, 0.32f, 0.45f); b.bottom = new Color(0.72f, 0.08f, 0.33f); b.border = 4; b.borderColor = new Color(1f, 0.75f, 0.8f, 0.85f); break;
                case Style.Second:
                    b.color = new Color(0.19f, 0.23f, 0.47f); b.bottom = new Color(0.10f, 0.12f, 0.29f); b.border = 3; b.borderColor = new Color(0.45f, 0.70f, 1f, 0.75f); break;
                default:
                    b.color = new Color(0.06f, 0.08f, 0.19f, 0.72f); b.border = 3; b.borderColor = new Color(0.5f, 0.7f, 1f, 0.5f); b.shine = 0; break;
            }
            var btn = b.gameObject.AddComponent<Btn>();
            btn.panel = b; btn.onClick = click;
            bool hasL = !string.IsNullOrEmpty(label), hasI = !string.IsNullOrEmpty(icon);
            if (hasL)
            {
                btn.label = Text(b.transform, label, textSize, tc);
                btn.label.weight = 0.05f; btn.label.outline = 0.10f; btn.label.outlineColor = new Color(0.01f, 0.03f, 0.14f, 0.55f);
                Fill(btn.label.rectTransform, hasI ? textSize * 2.5f : 24, 0, 24, 0);
            }
            if (hasI)
            {
                btn.icon = Text(b.transform, icon, hasL ? textSize * 1.05f : textSize * 1.35f, tc);
                btn.icon.fit = false;
                btn.icon.outline = 0.10f; btn.icon.outlineColor = new Color(0.01f, 0.03f, 0.14f, 0.5f);
                if (hasL) { At(btn.icon.rectTransform, 0, 0.5f, textSize * 1.75f, 0, 60, 60); }
                else Fill(btn.icon.rectTransform);
            }
            return btn;
        }
        public static void Kill(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.SetActive(false); UnityEngine.Object.Destroy(g); }
        }
        public static RectTransform RT(Component c) { return (RectTransform)c.transform; }
    }
}
