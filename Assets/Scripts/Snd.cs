using System.Collections.Generic;
using UnityEngine;

namespace GeceVolt
{
    public class Snd : MonoBehaviour
    {
        static Snd I; readonly List<AudioSource> pool = new List<AudioSource>(); int next;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        class L { public AudioSource s; public float want, pitch = 1; }
        readonly Dictionary<string, L> loops = new Dictionary<string, L>();
        public static readonly HashSet<string> Missing = new HashSet<string>();

        public static void Create()
        {
            var g = new GameObject("sound"); DontDestroyOnLoad(g); I = g.AddComponent<Snd>();
            for (int i = 0; i < 20; i++) { var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; I.pool.Add(s); }
            g.AddComponent<Music>().Init(); AudioListener.volume = Args.Mute ? 0 : 1;
        }
        public static AudioClip Clip(string n)
        {
            AudioClip c; if (clips.TryGetValue(n, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + n); if (c == null && Missing.Add(n)) Debug.LogWarning("sound missing: " + n);
            clips[n] = c; return c;
        }
        /// gap: do not repeat the same sound within this many seconds
        public static void Play(string n, float vol = 1f, float pitch = 1f, float gap = 0.02f)
        {
            if (I == null || Save.D.sfx <= 0.001f) return;
            float t = Time.unscaledTime, p; if (last.TryGetValue(n, out p) && t - p < gap) return; last[n] = t;
            var c = Clip(n); if (c == null) return;
            AudioSource s = null; for (int i = 0; i < I.pool.Count; i++) { var q = I.pool[(I.next + i) % I.pool.Count]; if (!q.isPlaying) { s = q; I.next = (I.next + i + 1) % I.pool.Count; break; } }
            if (s == null) { s = I.pool[I.next]; I.next = (I.next + 1) % I.pool.Count; }
            s.clip = c; s.volume = vol * Save.D.sfx; s.pitch = pitch; s.Play();
        }
        public static void Loop(string n, float vol, float pitch = 1f)
        {
            if (I == null) return; L l;
            if (!I.loops.TryGetValue(n, out l)) { if (vol <= 0) return; var c = Clip(n); if (c == null) return; l = new L { s = I.gameObject.AddComponent<AudioSource>() }; l.s.clip = c; l.s.loop = true; l.s.volume = 0; l.s.playOnAwake = false; I.loops[n] = l; }
            l.want = vol; l.pitch = pitch;
        }
        public static void StopLoops() { if (I != null) foreach (var l in I.loops.Values) l.want = 0; }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; bool paused = Game.I != null && Game.I.Paused;
            foreach (var l in loops.Values)
            {
                float v = paused ? 0 : l.want * Save.D.sfx; l.s.volume = Mathf.MoveTowards(l.s.volume, v, dt * 3f); l.s.pitch = Mathf.Lerp(l.s.pitch, l.pitch, Ease.K(8, dt));
                if (l.s.volume > 0.001f) { if (!l.s.isPlaying) l.s.Play(); } else if (l.s.isPlaying) l.s.Stop();
            }
        }
    }

    public class Music : MonoBehaviour
    {
        static Music I; AudioSource a, b; float fadeA = 1, fadeB; string cur = ""; string level = ""; float rate = 1.2f, duck = 1;
        public static string Current { get { return I == null ? "" : I.cur; } }
        public void Init() { I = this; a = gameObject.AddComponent<AudioSource>(); b = gameObject.AddComponent<AudioSource>(); foreach (var s in new[] { a, b }) { s.loop = true; s.playOnAwake = false; s.volume = 0; s.priority = 0; } }
        public static void Play(string track)
        {
            if (I == null || I.cur == track) return; I.cur = track; if (track != "m_boss") I.level = track;
            var t = I.a; I.a = I.b; I.b = t; I.fadeB = I.fadeA; I.fadeA = 0; I.rate = 1.1f;
            I.a.clip = track == "" ? null : Snd.Clip(track); I.a.volume = 0; if (I.a.clip != null) I.a.Play();
        }
        public static void Boss(bool on) { if (on) Play("m_boss"); }
        public static void Stop(float sec) { if (I == null) return; Play(""); I.rate = 1f / Mathf.Max(0.05f, sec); }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; fadeA = Mathf.MoveTowards(fadeA, 1, dt * rate); fadeB = Mathf.MoveTowards(fadeB, 0, dt * rate);
            duck = Mathf.MoveTowards(duck, Game.I != null && Game.I.Paused ? 0.35f : 1f, dt * 3); float m = Save.D.music * 0.62f * duck;
            a.volume = fadeA * m; b.volume = fadeB * m; if (fadeB <= 0 && b.isPlaying) b.Stop();
        }
    }
}
