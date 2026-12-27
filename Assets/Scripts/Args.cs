using System;
using System.Globalization;
using UnityEngine;

namespace GeceVolt
{
    /// Command line switches. Everything here exists for testing and for recording footage.
    public static class Args
    {
        public static int Demo;              // 1..5: autoplay this level
        public static bool Chain;            // keep going to the next level after a win
        public static int Loops;             // -runs N: play the demo level N times with different seeds, then quit
        public static bool UnlockAll;        // everything open, separate save file
        public static float ShotEvery;       // seconds between screenshots (unscaled)
        public static string ShotDir = "";
        public static string ShotTag = "gv";
        public static int ShotScale = 1;
        public static float Speed = 1f;      // time scale for tests
        public static float QuitAfter;       // real seconds
        public static int Seed;
        public static string Lang = "";
        public static string Screen = "";    // open a given screen at start
        public static bool SizeGiven;        // Unity's own -screen-width was used
        public static string SaveDir = "";
        public static bool SelfTest;
        public static bool GodMode;
        public static bool Suicide;          // autoplay flies into the bank: used to test losing
        public static bool SkipToBoss;
        public static int Plane = -1;
        public static bool Mute;
        public static bool NoHud;

        public static bool IsTest { get { return Demo > 0 || UnlockAll || SelfTest || GodMode || SkipToBoss || Plane >= 0; } }

        public static void Parse()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                string n = i + 1 < a.Length ? a[i + 1] : "";
                switch (a[i].ToLowerInvariant())
                {
                    case "-demo": Demo = Mathf.Clamp(I(n, 1), 1, 5); break;
                    case "-chain": Chain = true; break;
                    case "-runs": Loops = (int)F(n, 1); break;
                    case "-unlockall": UnlockAll = true; break;
                    case "-shots": ShotEvery = F(n, 5); break;
                    case "-shotdir": ShotDir = n; break;
                    case "-shottag": ShotTag = n; break;
                    case "-shotscale": ShotScale = Mathf.Clamp(I(n, 1), 1, 4); break;
                    case "-speed": Speed = Mathf.Clamp(F(n, 1), 0.1f, 8f); break;
                    case "-quitafter": QuitAfter = F(n, 0); break;
                    case "-seed": Seed = I(n, 0); break;
                    case "-lang": Lang = n.ToLowerInvariant(); break;
                    case "-screen": Screen = n.ToLowerInvariant(); break;
                    case "-savedir": SaveDir = n; break;
                    case "-selftest": SelfTest = true; break;
                    case "-god": GodMode = true; break;
                    case "-suicide": Suicide = true; break;
                    case "-boss": SkipToBoss = true; break;
                    case "-plane": Plane = Mathf.Clamp(I(n, 1), 1, 6) - 1; break;
                    case "-mute": Mute = true; break;
                    case "-screen-width": SizeGiven = true; break;
                    case "-nohud": NoHud = true; break;
                }
            }
        }

        static int I(string s, int d) { int v; return int.TryParse(s, out v) ? v : d; }
        static float F(string s, float d)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d;
        }
    }
}
