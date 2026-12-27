using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

namespace GeceVolt
{
    /// A typeface and icon set drawn by hand in code: every glyph is a list of strokes, arcs and polygons.
    /// They are turned into one signed distance atlas at start up.
    public static class VoltFont
    {
        public class Glyph { public float adv; public Rect uv; public bool ok; }
        class Seg { public Vector2 a, b; }
        class Shape { public List<Seg> segs = new List<Seg>(); public List<Vector2[]> polys = new List<Vector2[]>(); public List<Vector3> dots = new List<Vector3>(); public float w; public int cell; }

        // cell in font units: x from -PAD, y from -YB. Cap height is 7 units.
        public const float CW = 11f, CH = 14.5f, PAD = 1.9f, YB = 4.0f, HALF = 0.46f, SPREAD = 1.7f;
        const int PPU = 8;
        const int COLS = 16;

        static readonly Dictionary<char, Glyph> map = new Dictionary<char, Glyph>();
        public static Texture2D Atlas;

        // commands: L polyline, A cx cy rx ry from to, D x y dot, P polygon, O cx cy r filled circle, '=' copy another glyph
        static readonly string[] Def =
        {
            "A|5.2|L 0 0 2.6 7 5.2 0;L .95 2.3 4.25 2.3",
            "B|4.8|L 2.8 3.7 0 3.7;L 2.8 0 0 0 0 7 2.6 7;A 2.6 5.35 1.65 1.65 -90 90;A 2.9 1.85 1.85 1.85 -90 90",
            "C|4.9|A 2.8 3.5 2.8 3.5 48 312",
            "D|5|L 2 0 0 0 0 7 2 7;A 2 3.5 3 3.5 -90 90",
            "E|4.1|L 4.1 7 0 7 0 0 4.1 0;L 0 3.6 3.5 3.6",
            "F|4|L 4 7 0 7 0 0;L 0 3.6 3.4 3.6",
            "G|5.3|A 2.8 3.5 2.8 3.5 48 312;L 4.75 .95 4.95 3.3 3 3.3",
            "H|4.8|L 0 0 0 7;L 4.8 0 4.8 7;L 0 3.6 4.8 3.6",
            "I|0|L 0 0 0 7",
            "J|3.6|L 3.6 7 3.6 1.9;A 1.8 1.9 1.8 1.9 190 360",
            "K|4.6|L 0 0 0 7;L 4.4 7 0 2.7;L 1.6 4.2 4.6 0",
            "L|3.8|L 0 7 0 0 3.8 0",
            "M|6|L 0 0 0 7 3 2.6 6 7 6 0",
            "N|4.9|L 0 0 0 7 4.9 0 4.9 7",
            "O|5.6|A 2.8 3.5 2.8 3.5 0 360",
            "P|4.6|L 0 0 0 7 2.7 7;A 2.7 5.1 1.9 1.9 -90 90;L 2.7 3.2 0 3.2",
            "Q|5.8|A 2.8 3.5 2.8 3.5 0 360;L 3.6 1.7 5.7 -.4",
            "R|4.8|L 0 0 0 7 2.7 7;A 2.7 5.1 1.9 1.9 -90 90;L 2.7 3.2 0 3.2;L 2.5 3.2 4.7 0",
            "S|4.6|A 2.35 5.25 2.05 1.75 25 270;A 2.35 1.75 2.2 1.75 -155 90",
            "T|4.8|L 0 7 4.8 7;L 2.4 7 2.4 0",
            "U|4.9|L 0 7 0 2.45;A 2.45 2.45 2.45 2.45 180 360;L 4.9 2.45 4.9 7",
            "V|5|L 0 7 2.5 0 5 7",
            "W|7|L 0 7 1.7 0 3.5 5.6 5.3 0 7 7",
            "X|4.8|L 0 7 4.8 0;L 0 0 4.8 7",
            "Y|4.8|L 0 7 2.4 3.4 4.8 7;L 2.4 3.4 2.4 0",
            "Z|4.6|L 0 7 4.6 7 0 0 4.6 0",
            "a|4.2|A 2.1 2.4 2.1 2.4 0 360;L 4.2 4.8 4.2 0",
            "b|4.2|A 2.1 2.4 2.1 2.4 0 360;L 0 7.2 0 0",
            "c|3.7|A 2.1 2.4 2.1 2.4 48 312",
            "d|4.2|A 2.1 2.4 2.1 2.4 0 360;L 4.2 7.2 4.2 0",
            "e|4.2|A 2.1 2.4 2.1 2.4 0 318;L 0 2.4 4.2 2.4",
            "f|2.6|A 2.5 5.7 1.5 1.5 75 180;L 1 5.7 1 0;L 0 4.6 2.6 4.6",
            "g|4.2|A 2.1 2.4 2.1 2.4 0 360;L 4.2 4.8 4.2 -.4;A 2.1 -.4 2.1 1.8 205 360",
            "h|4|L 0 0 0 7.2;A 2 2.9 2 1.9 0 180;L 4 2.9 4 0",
            "\u0131|0|L 0 0 0 4.8",
            "i|0|L 0 0 0 4.8;D 0 6.7",
            "j|1.2|L 1.2 4.8 1.2 -.6;A 0 -.6 1.2 1.6 250 360;D 1.2 6.7",
            "k|3.8|L 0 0 0 7.2;L 3.6 4.8 0 1.9;L 1.3 2.9 3.8 0",
            "l|.9|L 0 7.2 0 1;A 1 1 1 1 180 265",
            "m|6.4|L 0 0 0 4.8;A 1.6 3 1.6 1.8 0 180;L 3.2 3 3.2 0;A 4.8 3 1.6 1.8 0 180;L 6.4 3 6.4 0",
            "n|4|L 0 0 0 4.8;A 2 2.9 2 1.9 0 180;L 4 2.9 4 0",
            "o|4.4|A 2.2 2.4 2.2 2.4 0 360",
            "p|4.2|A 2.1 2.4 2.1 2.4 0 360;L 0 4.8 0 -2.3",
            "q|4.2|A 2.1 2.4 2.1 2.4 0 360;L 4.2 4.8 4.2 -2.3",
            "r|2.6|L 0 0 0 4.8;A 2 2.8 2 2 65 180",
            "s|3.5|A 1.8 3.6 1.6 1.2 25 270;A 1.75 1.2 1.7 1.2 -155 90",
            "t|2.7|L 1 6.6 1 1.3;A 2.3 1.3 1.3 1.3 180 285;L 0 4.7 2.6 4.7",
            "u|4|L 0 4.8 0 1.95;A 2 1.95 2 1.95 180 360;L 4 4.8 4 0",
            "v|4|L 0 4.8 2 0 4 4.8",
            "w|6|L 0 4.8 1.5 0 3 4 4.5 0 6 4.8",
            "x|3.8|L 0 4.8 3.8 0;L 0 0 3.8 4.8",
            "y|4|L 0 4.8 2.1 .2;L 4 4.8 1.7 -1.2;A .7 -1 1.05 1.2 250 350",
            "z|3.6|L 0 4.8 3.6 4.8 0 0 3.6 0",
            "0|4.8|A 2.4 3.5 2.4 3.5 0 360",
            "1|2.2|L 0 5.4 2 7 2 0",
            "2|4.4|A 2.15 4.95 2.05 2.05 -20 165;L 4.05 4.2 0 0 4.4 0",
            "3|4.4|A 2 5.3 1.9 1.7 -90 150;A 2.1 1.8 2.2 1.8 -150 90;L 2 3.6 1.6 3.6",
            "4|4.9|L 3.6 0 3.6 7 0 2 4.9 2",
            "5|4.4|L 4 7 .6 7 .3 4;A 2.1 2.25 2.25 2.25 -145 128",
            "6|4.5|A 2.25 2.2 2.25 2.2 0 360;L .1 2.8 2.9 7",
            "7|4.4|L 0 7 4.4 7 1.4 0",
            "8|4.5|A 2.25 5.3 1.8 1.7 0 360;A 2.25 1.8 2.25 1.8 0 360",
            "9|4.5|A 2.25 4.8 2.25 2.2 0 360;L 4.4 4.2 1.6 0",
            ".|0|D 0 .1", ",|.4|L .3 .2 0 -1", ":|0|D 0 .6;D 0 4", "!|0|L 0 7 0 2.4;D 0 .1",
            "?|3.8|A 1.9 5.1 1.9 1.9 -60 165;L 2.85 3.45 1.9 2.3;D 1.9 .1",
            "-|2.4|L 0 3 2.4 3", "+|3.6|L 0 3.2 3.6 3.2;L 1.8 1.4 1.8 5", "/|3|L 0 -.5 3 7.4",
            "%|5.6|A 1.2 5.6 1.2 1.4 0 360;A 4.4 1.4 1.2 1.4 0 360;L .6 0 5 7", "'|0|L 0 7.2 0 5.4", "\"|1.4|L 0 7.2 0 5.4;L 1.4 7.2 1.4 5.4",
            "(|1.4|A 2.6 3 2.6 4.8 125 235", ")|1.4|A -1.2 3 2.6 4.8 -55 55", "=|3.4|L 0 4.2 3.4 4.2;L 0 2.2 3.4 2.2",
            "\u00d7|3|L 0 4.6 3 1.6;L 0 1.6 3 4.6", "\u2026|3.6|D 0 .1;D 1.8 .1;D 3.6 .1", ">|2.4|L 0 6 2.4 3.4 0 .8", "<|2.4|L 2.4 6 0 3.4 2.4 .8",
            // Turkish
            "\u00c7|4.9|=C;L 2.9 0 2.9 -.9;A 2.4 -1.4 .75 .6 -120 60", "\u00e7|3.7|=c;L 2.2 0 2.2 -.9;A 1.7 -1.4 .75 .6 -120 60",
            "\u015e|4.6|=S;L 2.35 0 2.35 -.9;A 1.85 -1.4 .75 .6 -120 60", "\u015f|3.5|=s;L 1.75 0 1.75 -.9;A 1.25 -1.4 .75 .6 -120 60",
            "\u011e|5.3|=G;A 2.8 9.6 1.4 1 195 345", "\u011f|4.2|=g;A 2.1 7.4 1.4 1 195 345",
            "\u0130|0|=I;D 0 8.8", "\u00d6|5.6|=O;D 1.7 8.7;D 3.9 8.7", "\u00f6|4.4|=o;D 1.1 6.6;D 3.3 6.6",
            "\u00dc|4.9|=U;D 1.4 8.7;D 3.5 8.7", "\u00fc|4|=u;D .95 6.6;D 3.05 6.6",
            // icons (private use), drawn on a 7 unit square
            "\ue001|7|P 3.5 .1 .2 3.6 0 5.2 .9 6.5 2.2 6.7 3.5 5.6 4.8 6.7 6.1 6.5 7 5.2 6.8 3.6",       // heart
            "\ue002|4.6|P 3.1 7.3 .1 3 1.9 3 1.2 -.4 4.5 4.2 2.6 4.2",                                     // bolt
            "\ue003|7|A 3.5 3.5 3.1 3.1 0 360;P 3.5 1.7 1.7 3.5 3.5 5.3 5.3 3.5",                         // coin
            "\ue004|7|P 3.5 7.2 2.45 4.75 -.15 4.55 1.85 2.85 1.2 .25 3.5 1.65 5.8 .25 5.15 2.85 7.15 4.55 4.55 4.75", // star
            "\ue005|5|P .2 .2 .2 6.8 1.6 6.8 1.6 .2;P 3.4 .2 3.4 6.8 4.8 6.8 4.8 .2",                      // pause
            "\ue006|6|P .4 0 .4 7 6.2 3.5",                                                                 // play
            "\ue007|6|P .2 0 .2 4 5.8 4 5.8 0;A 3 4 1.8 2.4 0 180",                                         // lock
            "\ue008|7|G",                                                                                    // gear
            "\ue009|7|P 0 3.4 3.5 6.9 7 3.4 5.8 3.4 5.8 0 4.3 0 4.3 2.2 2.7 2.2 2.7 0 1.2 0 1.2 3.4",      // home
            "\ue00a|7|A 3.5 3.4 2.8 2.8 -20 255;P 1.2 .2 4.4 .9 2.4 3",                                     // restart
            "\ue00b|4|L 3.6 6.4 .4 3.5 3.6 .6", "\ue00c|4|L .4 6.4 3.6 3.5 .4 .6",                          // chevrons
            "\ue00d|7|P 0 2.2 0 4.8 1.6 4.8 3.8 6.8 3.8 .2 1.6 2.2;A 3.6 3.5 1.7 1.9 -50 50;A 3.6 3.5 3.2 3.5 -50 50", // speaker
            "\ue00e|5|O 1.2 1 1.25;O 4.6 1.8 1.25;L 2 1 2 6 5.4 6.8 5.4 1.8",                               // note
            "\ue00f|7|P 3.5 7.2 3 5.2 2.9 4.2 0 2.2 0 1.4 2.9 2.2 3 .9 2.1 .2 2.1 -.3 3.5 0 4.9 -.3 4.9 .2 4 .9 4.1 2.2 7 1.4 7 2.2 4.1 4.2 4 5.2", // plane
            "\ue010|7|P .3 6.8 .3 5.2 3.5 3.4 6.7 5.2 6.7 6.8 3.5 5;P .3 3.4 .3 1.8 3.5 0 6.7 1.8 6.7 3.4 3.5 1.6", // brake (double down)
            "\ue011|7|L .4 3.2 2.7 .8 6.8 6",                                                                 // check
            "\ue012|7|L .8 6.2 6.2 .8;L .8 .8 6.2 6.2",                                                       // cross
            "\ue013|7|P 0 1.6 3 5.6 7 5.6 7 4 4.6 4 2 .8;P 0 3.4 2.2 6.6 3 6.6 1 3",                          // wing
            "\ue014|7|P 2.6 0 2.6 4.6 3 4.6 3 7.2 4 7.2 4 4.6 4.4 4.6 4.4 0;P 1.2 0 1.2 2.6 5.8 2.6 5.8 0",    // cannon
            "\ue015|7|P 2 7 1.4 4.4 1.4 2.8 5.6 2.8 5.6 4.4 5 7;P 2.1 2.2 3.5 -.6 4.9 2.2",                    // engine
            "\ue016|7|A 3.5 3.5 3.3 3.3 0 360;L 3.5 5.4 3.5 3 ;D 3.5 1.5",                                    // info/alert
            "\ue017|7|P 3.5 7 .4 5.8 .4 3 1.4 1.3 3.5 0 5.6 1.3 6.6 3 6.6 5.8",                               // shield
            "\ue018|7|P 3.5 7 0 .4 7 .4",                                                                       // triangle
            "\ue019|7|A 3.5 3.5 3.3 3.3 0 360;A 3.5 3.5 1.3 3.3 0 360;L .2 3.5 6.8 3.5",                       // globe
            "\ue01a|7|A 3.5 4.4 2.6 2.4 0 360;P 1.6 3 1.6 .3 5.4 .3 5.4 3",                                    // skull-ish
            "\ue01b|7|L 0 3.5 1.2 3.5 2.2 6.4 3.5 .6 4.8 6.4 5.8 3.5 7 3.5",                                   // shake
            "\ue01c|7|L 2.2 .3 2.2 6.7 4.8 6.7 4.8 .3 2.2 .3;L .4 2.2 .4 4.8;L 6.6 2.2 6.6 4.8",               // phone buzz
        };

        public const string Heart = "\ue001", Bolt = "\ue002", Coin = "\ue003", Star = "\ue004", Pause = "\ue005", Play = "\ue006",
            Lock = "\ue007", Gear = "\ue008", Home = "\ue009", Restart = "\ue00a", Left = "\ue00b", Right = "\ue00c", Speaker = "\ue00d",
            Note = "\ue00e", Plane = "\ue00f", Brake = "\ue010", Check = "\ue011", Cross = "\ue012", WingI = "\ue013", CannonI = "\ue014",
            EngineI = "\ue015", Info = "\ue016", Shield = "\ue017", Globe = "\ue019", ShakeI = "\ue01b", Buzz = "\ue01c";

        public static bool IsIcon(char c) { return c >= '\ue000' && c < '\uf000'; }

        public static Glyph Get(char c)
        {
            Glyph g;
            return map.TryGetValue(c, out g) ? g : null;
        }

        public static void Build()
        {
            if (Atlas != null) return;
            var shapes = new Dictionary<char, Shape>();
            int idx = 0;
            foreach (string d in Def)
            {
                char ch = d[0];
                int p = d.IndexOf('|', 2);
                var s = new Shape { w = Num(d.Substring(2, p - 2)), cell = idx++ };
                foreach (string part in d.Substring(p + 1).Split(';')) Parse(part.Trim(), s, shapes);
                shapes[ch] = s;
            }
            int cw = Mathf.RoundToInt(CW * PPU), chh = Mathf.RoundToInt(CH * PPU);
            int rows = (idx + COLS - 1) / COLS;
            int W = cw * COLS, H = chh * rows;
            var px = new byte[W * H];
            var list = new List<Shape>(shapes.Values);
            Parallel.For(0, list.Count, k =>
            {
                Shape s = list[k];
                int ox = (s.cell % COLS) * cw, oy = (s.cell / COLS) * chh;
                for (int y = 0; y < chh; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        var q = new Vector2((x + 0.5f) / PPU - PAD, (y + 0.5f) / PPU - YB);
                        float dist = Dist(s, q);           // negative inside
                        float v = 0.5f - dist / (2 * SPREAD);
                        px[(oy + y) * W + ox + x] = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255), 0, 255);
                    }
            });
            Atlas = new Texture2D(W, H, TextureFormat.R8, false, true) { name = "VoltFont", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Atlas.LoadRawTextureData(px);
            Atlas.Apply(false, true);
            foreach (var kv in shapes)
            {
                int cx = kv.Value.cell % COLS, cy = kv.Value.cell / COLS;
                map[kv.Key] = new Glyph { adv = kv.Value.w, ok = true, uv = new Rect(cx * cw / (float)W, cy * chh / (float)H, cw / (float)W, chh / (float)H) };
            }
            map[' '] = new Glyph { adv = 1.35f };
            map['\u00a0'] = map[' '];
        }

        static float Num(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        static void Parse(string part, Shape s, Dictionary<char, Shape> done)
        {
            if (part.Length == 0) return;
            if (part[0] == '=')
            {
                if (part.Length > 1)
                {
                    Shape o = done[part[1]];
                    s.segs.AddRange(o.segs); s.polys.AddRange(o.polys); s.dots.AddRange(o.dots);
                }
                return;
            }
            if (part[0] == 'G')
            {
                // gear: polygon with teeth, hole is faked by the atlas through a negative dot
                var pts = new List<Vector2>();
                for (int i = 0; i < 32; i++)
                {
                    float a = (i + 0.5f) / 32f * Mathf.PI * 2;
                    float r = (i % 4) < 2 ? 3.7f : 2.75f;
                    pts.Add(new Vector2(3.5f + Mathf.Cos(a) * r, 3.5f + Mathf.Sin(a) * r));
                }
                s.polys.Add(pts.ToArray());
                s.dots.Add(new Vector3(3.5f, 3.5f, -1.25f));
                return;
            }
            string[] t = part.Substring(1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var n = new float[t.Length];
            for (int i = 0; i < t.Length; i++) n[i] = Num(t[i]);
            switch (part[0])
            {
                case 'L':
                    for (int i = 0; i + 3 < n.Length; i += 2)
                        s.segs.Add(new Seg { a = new Vector2(n[i], n[i + 1]), b = new Vector2(n[i + 2], n[i + 3]) });
                    break;
                case 'A':
                    int st = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(n[5] - n[4]) / 11f));
                    for (int i = 0; i < st; i++)
                    {
                        float a0 = Mathf.Lerp(n[4], n[5], i / (float)st) * Mathf.Deg2Rad, a1 = Mathf.Lerp(n[4], n[5], (i + 1f) / st) * Mathf.Deg2Rad;
                        s.segs.Add(new Seg
                        {
                            a = new Vector2(n[0] + Mathf.Cos(a0) * n[2], n[1] + Mathf.Sin(a0) * n[3]),
                            b = new Vector2(n[0] + Mathf.Cos(a1) * n[2], n[1] + Mathf.Sin(a1) * n[3])
                        });
                    }
                    break;
                case 'D': s.dots.Add(new Vector3(n[0], n[1], 0.64f)); break;
                case 'O': s.dots.Add(new Vector3(n[0], n[1], n[2])); break;
                case 'P':
                    var pg = new Vector2[n.Length / 2];
                    for (int i = 0; i < pg.Length; i++) pg[i] = new Vector2(n[i * 2], n[i * 2 + 1]);
                    s.polys.Add(pg);
                    break;
            }
        }

        static float Dist(Shape s, Vector2 q)
        {
            float d = 99f, hole = 99f;
            for (int i = 0; i < s.segs.Count; i++) d = Mathf.Min(d, SegD(q, s.segs[i].a, s.segs[i].b) - HALF);
            foreach (var p in s.polys) d = Mathf.Min(d, PolyD(q, p) - 0.12f);
            foreach (var c in s.dots)
            {
                float r = Mathf.Sqrt((q.x - c.x) * (q.x - c.x) + (q.y - c.y) * (q.y - c.y));
                if (c.z > 0) d = Mathf.Min(d, r - c.z); else hole = Mathf.Min(hole, r + c.z);
            }
            return hole < 90f ? Mathf.Max(d, -hole) : d;
        }

        static float SegD(Vector2 p, Vector2 a, Vector2 b)
        {
            float bx = b.x - a.x, by = b.y - a.y, px = p.x - a.x, py = p.y - a.y;
            float h = Mathf.Clamp01((px * bx + py * by) / Mathf.Max(bx * bx + by * by, 1e-6f));
            float dx = px - bx * h, dy = py - by * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float PolyD(Vector2 p, Vector2[] v)
        {
            float d = 99f; bool ins = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                d = Mathf.Min(d, SegD(p, v[i], v[j]));
                if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) ins = !ins;
            }
            return ins ? -d : d;
        }
    }
}
