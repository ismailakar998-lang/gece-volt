using System;
using System.IO;
using UnityEngine;

namespace GeceVolt
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public int[] stars = new int[5];
        public int[] best = new int[5];
        public bool[] planes = { true, false, false, false, false, false };
        public int plane;
        public float music = 0.7f;
        public float sfx = 0.9f;
        public string lang = "";
        public bool brakeLeft;
        public bool shake = true;
        public bool vibrate = true;
        public float sens = 1.15f;
        public bool tutorialDone;
        public bool finished;
    }

    public static class Save
    {
        public static SaveData D = new SaveData();
        static string file;

        public static string FilePath { get { return file; } }

        public static void Load()
        {
            string dir = Args.SaveDir;
            if (string.IsNullOrEmpty(dir))
            {
                dir = Application.persistentDataPath;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // portable on Windows: progress sits next to the exe
                try
                {
                    string p = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Kayitlar");
                    Directory.CreateDirectory(p);
                    dir = p;
                }
                catch (Exception) { }
#endif
            }
            Directory.CreateDirectory(dir);
            file = Path.Combine(dir, Args.IsTest ? "deneme.json" : "ilerleme.json");
            D = Read(file) ?? Read(file + ".yedek") ?? new SaveData();
            Fix(D);
            if (Args.UnlockAll)
            {
                D.coins = Mathf.Max(D.coins, 5000);
                for (int i = 0; i < 6; i++) D.planes[i] = true;
                for (int i = 0; i < 5; i++) D.stars[i] = Mathf.Max(D.stars[i], 1);
                D.tutorialDone = true;
            }
            if (string.IsNullOrEmpty(D.lang))
                D.lang = Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";
            if (Args.Lang == "tr" || Args.Lang == "en") D.lang = Args.Lang;
            if (Args.Plane >= 0) { D.planes[Args.Plane] = true; D.plane = Args.Plane; }
        }

        static SaveData Read(string f)
        {
            try
            {
                if (!File.Exists(f)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(f));
            }
            catch (Exception e) { Debug.LogWarning("save unreadable: " + e.Message); return null; }
        }

        static void Fix(SaveData d)
        {
            if (d.stars == null || d.stars.Length != 5) d.stars = new int[5];
            if (d.best == null || d.best.Length != 5) d.best = new int[5];
            if (d.planes == null || d.planes.Length != 6) d.planes = new bool[6];
            d.planes[0] = true;
            for (int i = 0; i < 5; i++) d.stars[i] = Mathf.Clamp(d.stars[i], 0, 3);
            if (d.plane < 0 || d.plane > 5 || !d.planes[d.plane]) d.plane = 0;
            d.coins = Mathf.Max(0, d.coins);
            d.music = Mathf.Clamp01(d.music);
            d.sfx = Mathf.Clamp01(d.sfx);
            d.sens = Mathf.Clamp(d.sens, 0.8f, 2f);
        }

        /// Writes to a temp file first so a crash in the middle never destroys progress.
        public static void Write()
        {
            try
            {
                string tmp = file + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(D, true));
                if (File.Exists(file)) File.Copy(file, file + ".yedek", true);
                File.Copy(tmp, file, true);
                File.Delete(tmp);
            }
            catch (Exception e) { Debug.LogWarning("save failed: " + e.Message); }
        }

        public static void ResetProgress()
        {
            var o = D;
            D = new SaveData
            {
                music = o.music, sfx = o.sfx, lang = o.lang, brakeLeft = o.brakeLeft,
                shake = o.shake, vibrate = o.vibrate, sens = o.sens
            };
            Write();
        }

        public static bool LevelOpen(int i) { return i == 0 || D.stars[i - 1] > 0; }
        public static int TotalStars { get { int s = 0; foreach (int v in D.stars) s += v; return s; } }
    }
}
