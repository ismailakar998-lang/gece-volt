using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// Every sound and every piece of music of the game is computed here, sample by sample.
public static class SynthBake
{
    const int SR = 44100; const float TAU = 6.2831853f;
    static string Dir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "Resources/Audio")); } }

    public static void Run()
    {
        Directory.CreateDirectory(Dir); var t0 = DateTime.Now; var jobs = new List<Action>(); Sfx(jobs); Tracks(jobs);
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, j => j()); Debug.Log("SYNTH " + jobs.Count + " files in " + (DateTime.Now - t0).TotalSeconds.ToString("0.0") + " s");
        AssetDatabase.Refresh(); if (Application.isBatchMode && Environment.CommandLine.Contains("SynthBake.Run")) EditorApplication.Exit(0);
    }

    // ================================================================= tools
    class Buf { public float[] l, r; public Buf(double sec) { int n = (int)(sec * SR); l = new float[n]; r = new float[n]; } public int N { get { return l.Length; } } }
    class Noise { uint s; public Noise(int seed) { s = (uint)seed * 2654435761u | 1u; } public float N { get { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 2147483648f - 1f; } } }
    static float Hz(float m) { return 440f * Mathf.Pow(2, (m - 69) / 12f); }
    static float Blep(float t, float dt) { if (t < dt) { t /= dt; return t + t - t * t - 1; } if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; } return 0; }
    class Svf { float a, b; public float lp, bp, hp; public float Do(float x, float fc, float q) { float g = Mathf.Tan(Mathf.PI * Mathf.Min(fc, 18000) / SR), k = 1 / q; float a1 = 1 / (1 + g * (g + k)), a2 = g * a1, a3 = g * a2; float v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3; a = 2 * v1 - a; b = 2 * v2 - b; lp = v2; bp = v1; hp = x - k * v1 - v2; return lp; } }
    static void Save(string name, Buf b, float peak, bool stereo)
    {
        float m = 1e-6f; for (int i = 0; i < b.N; i++) m = Mathf.Max(m, Mathf.Max(Mathf.Abs(b.l[i]), Mathf.Abs(b.r[i]))); float g = peak / m; int ch = stereo ? 2 : 1;
        using (var w = new BinaryWriter(File.Create(Path.Combine(Dir, name + ".wav"))))
        {
            int bytes = b.N * ch * 2; w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(SR); w.Write(SR * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(bytes);
            for (int i = 0; i < b.N; i++) { if (stereo) { w.Write(S16(b.l[i] * g)); w.Write(S16(b.r[i] * g)); } else w.Write(S16((b.l[i] + b.r[i]) * 0.5f * g)); }
        }
    }
    static short S16(float v) { return (short)(Mathf.Clamp(v, -1, 1) * 32767); }

    // ================================================================= sound effects
    delegate float Gen(float t, int i);
    static void Fx(List<Action> jobs, string name, float dur, float peak, Func<Gen> make, bool loop = false)
    {
        jobs.Add(() => { var b = new Buf(dur); var g = make(); for (int i = 0; i < b.N; i++) { float t = i / (float)SR; float v = g(t, i); if (!loop) v *= Mathf.Clamp01((dur - t) * 60) * Mathf.Clamp01(t * 1500); b.l[i] = b.r[i] = v; } Save(name, b, peak, false); });
    }
    static float Sat(float x) { return (float)Math.Tanh(x); }
    static float E(float t, float k) { return Mathf.Exp(-t * k); }
    class Osc { double p; public float Sin(float f) { p += f / SR; return Mathf.Sin((float)(p % 1.0) * TAU); } public float Saw(float f) { float dt = f / SR; p = (p + dt) % 1.0; return (float)(2 * p - 1) - Blep((float)p, dt); } public float Sq(float f, float w = 0.5f) { float dt = f / SR; p = (p + dt) % 1.0; float q = (float)((p + 1 - w) % 1.0); return (p < w ? 1 : -1) + Blep((float)p, dt) - Blep(q, dt); } public float Tri(float f) { p = (p + f / SR) % 1.0; return (float)(4 * Math.Abs(p - 0.5) - 1); } }

    static void Sfx(List<Action> J)
    {
        Fx(J, "shot0", 0.14f, 0.6f, () => { var o = new Osc(); var s = new Svf(); return (t, i) => s.Do(o.Sq(1250 * E(t, 14) + 260, 0.35f), 5200 * E(t, 12) + 500, 1.2f) * E(t, 26); });
        Fx(J, "shot1", 0.08f, 0.45f, () => { var o = new Osc(); var n = new Noise(3); return (t, i) => (o.Tri(2600 * E(t, 22) + 700) * 0.8f + n.N * 0.2f * E(t, 90)) * E(t, 48); });
        Fx(J, "shot2", 0.32f, 0.85f, () => { var o = new Osc(); var n = new Noise(4); var s = new Svf(); return (t, i) => Sat(o.Sin(190 * E(t, 13) + 48) * 1.8f * E(t, 11) + s.Do(n.N, 2600 * E(t, 18) + 200, 0.8f) * 1.6f * E(t, 20)); });
        Fx(J, "shot3", 0.24f, 0.55f, () => { var o = new Osc(); var p = new Osc(); return (t, i) => (o.Sin(520 + 520 * E(t, 10)) + 0.5f * p.Sin(1040 + 900 * E(t, 10))) * E(t, 15) * Mathf.Clamp01(t * 120); });
        Fx(J, "shot4", 0.15f, 0.5f, () => { var o = new Osc(); var m = new Osc(); return (t, i) => o.Sin(760 + 420 * m.Sin(58) * E(t, 9) + 900 * t * 3) * E(t, 24); });
        Fx(J, "shot5", 0.2f, 0.6f, () => { var o = new Osc(); var n = new Noise(9); var s = new Svf(); float h = 0; return (t, i) => { if (i % 90 == 0) h = n.N; s.Do(n.N, 3800, 2.5f); return (o.Saw(340 + h * 260) * 0.5f + s.bp * 1.3f) * E(t, 17); }; });
        Fx(J, "eshot", 0.2f, 0.6f, () => { var o = new Osc(); var s = new Svf(); return (t, i) => s.Do(o.Saw(420 * E(t, 9) + 110), 2200 * E(t, 10) + 300, 2.2f) * E(t, 17); });
        Fx(J, "hit", 0.07f, 0.5f, () => { var n = new Noise(11); var s = new Svf(); var o = new Osc(); return (t, i) => { s.Do(n.N, 2400, 1.4f); return s.bp * E(t, 70) + o.Tri(480 * E(t, 20) + 160) * 0.5f * E(t, 55); }; });
        Fx(J, "ting", 0.16f, 0.4f, () => { var a = new Osc(); var b = new Osc(); var c = new Osc(); return (t, i) => (a.Sin(2210) + 0.6f * b.Sin(3377) + 0.4f * c.Sin(5140)) * E(t, 34); });
        foreach (int k in new[] { 1, 2, 3 }) { int q = k; float d = k == 1 ? 0.55f : k == 2 ? 1.0f : 1.9f; Fx(J, "boom" + k, d, k == 1 ? 0.75f : 0.95f, () => { var n = new Noise(20 + q); var s = new Svf(); var o = new Osc(); var n2 = new Noise(50 + q); float cr = 0; float dk = q == 1 ? 8.5f : q == 2 ? 4.6f : 2.4f; return (t, i) => { if (n2.N > 0.9993f) cr = 1; cr *= 0.995f; float body = s.Do(n.N, (q == 1 ? 3200 : 2400) * E(t, dk * 1.1f) + 90, 0.8f) * 2.2f * E(t, dk); float sub = o.Sin((q == 1 ? 130 : 95) * E(t, dk * 1.4f) + 32) * 1.7f * E(t, dk * 0.8f); return Sat(body + sub + n.N * cr * 0.25f * E(t, dk * 0.7f)); }; }); }
        Fx(J, "coin", 0.24f, 0.5f, () => { var a = new Osc(); var b = new Osc(); return (t, i) => { float f = t < 0.055f ? 1318.5f : 1975.5f; return (a.Sq(f, 0.5f) * 0.35f + b.Sin(f * 2) * 0.5f) * (t < 0.055f ? 0.9f : E(t - 0.055f, 17)); }; });
        Fx(J, "count", 0.04f, 0.3f, () => { var a = new Osc(); return (t, i) => a.Sin(1760) * E(t, 90); });
        Fx(J, "click", 0.09f, 0.45f, () => { var a = new Osc(); var n = new Noise(5); return (t, i) => a.Sin(820 * E(t, 12) + 380) * E(t, 48) + n.N * 0.25f * E(t, 220); });
        Fx(J, "deny", 0.22f, 0.45f, () => { var a = new Osc(); return (t, i) => a.Sq(t < 0.09f ? 196 : 147, 0.4f) * 0.7f * (t < 0.09f ? E(t, 10) : E(t - 0.09f, 18)); });
        Arp(J, "select", new[] { 72, 79, 84 }, 0.055f, 0.42f, 0.5f); Arp(J, "unlock", new[] { 62, 66, 69, 74, 78, 81, 86 }, 0.075f, 1.3f, 0.7f); Arp(J, "part", new[] { 67, 71, 74, 79, 83 }, 0.06f, 0.85f, 0.7f); Arp(J, "heart", new[] { 65, 69, 72, 77 }, 0.08f, 0.8f, 0.65f); Arp(J, "star", new[] { 76, 83, 88 }, 0.045f, 0.9f, 0.65f); Arp(J, "charge", new[] { 60, 67, 72, 79 }, 0.04f, 0.4f, 0.45f); Arp(J, "shield", new[] { 57, 64, 69 }, 0.07f, 0.6f, 0.45f);
        Fx(J, "shieldhit", 0.7f, 0.75f, () => { var a = new Osc(); var b = new Osc(); var n = new Noise(8); var s = new Svf(); return (t, i) => a.Sin(330 * E(t, 3) + 90) * E(t, 6) + 0.5f * b.Sin(1244) * E(t, 9) + s.Do(n.N, 5000 * E(t, 9), 1) * E(t, 12); });
        Fx(J, "hurt", 0.75f, 0.95f, () => { var a = new Osc(); var n = new Noise(6); var s = new Svf(); return (t, i) => Sat(a.Saw(300 * E(t, 5) + 48) * 1.3f * E(t, 5) + s.Do(n.N, 5200 * E(t, 7) + 120, 0.9f) * 2.2f * E(t, 8)); });
        Fx(J, "low", 0.2f, 0.5f, () => { var a = new Osc(); return (t, i) => a.Sq(t < 0.08f ? 988 : 740, 0.5f) * 0.6f * Mathf.Clamp01((0.18f - t) * 40); });
        Fx(J, "tick", 0.06f, 0.45f, () => { var a = new Osc(); return (t, i) => a.Sq(1480, 0.3f) * E(t, 62); });
        Fx(J, "lock", 0.3f, 0.5f, () => { var a = new Osc(); return (t, i) => a.Sq(660 + 1500 * t, 0.4f) * (Mathf.Repeat(t, 0.1f) < 0.055f ? 0.7f : 0) ; });
        Fx(J, "laser", 0.62f, 0.85f, () => { var a = new Osc(); var b = new Osc(); var n = new Noise(7); var s = new Svf(); return (t, i) => Sat((a.Saw(95) + b.Saw(142.8f)) * 0.8f * E(t, 3) + s.Do(n.N, 6500 * E(t, 3) + 300, 1.5f) * 1.2f * E(t, 4.5f) + Mathf.Sin(t * TAU * 900 * E(t, 6)) * 0.4f * E(t, 9)); });
        Fx(J, "mortar", 0.42f, 0.7f, () => { var a = new Osc(); var n = new Noise(12); var s = new Svf(); return (t, i) => a.Sin(250 * E(t, 10) + 70) * 1.3f * E(t, 10) + s.Do(n.N, 1700 * E(t, 6) + 200, 1) * E(t, 9); });
        Fx(J, "dive", 0.7f, 0.6f, () => { var n = new Noise(13); var s = new Svf(); var a = new Osc(); return (t, i) => { float e = Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI); s.Do(n.N, 500 + 3400 * (1 - Mathf.Abs(t - 0.3f) / 0.4f), 2.2f); return (s.bp * 1.4f + a.Saw(700 - 720 * t) * 0.18f) * e; }; });
        Fx(J, "drill", 1.2f, 0.75f, () => { var a = new Osc(); var b = new Osc(); var n = new Noise(14); var s = new Svf(); return (t, i) => { float f = 60 + 170 * Mathf.Clamp01(t / 1.0f); return Sat((a.Saw(f) + b.Sq(f * 2.02f, 0.3f) * 0.6f + s.Do(n.N, 3000, 1) * 0.6f) * 1.1f) * Mathf.Clamp01(t * 8) * (0.75f + 0.25f * Mathf.Sin(t * TAU * 26)); }; });
        Fx(J, "roar", 1.3f, 0.9f, () => { var a = new Osc(); var b = new Osc(); var n = new Noise(15); var s = new Svf(); return (t, i) => { float e = Mathf.Clamp01(t * 9) * E(Mathf.Max(0, t - 0.4f), 3.2f); float f = 105 - 45 * t + 9 * Mathf.Sin(t * 70); s.Do(a.Saw(f) + b.Saw(f * 1.503f) + n.N * 0.7f, 520 + 900 * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), 2.4f); return Sat(s.lp * 2) * e; }; });
        Fx(J, "ice", 0.5f, 0.6f, () => { var n = new Noise(16); var a = new Osc(); var b = new Osc(); float h = 2000; var r = new Noise(17); return (t, i) => { if (i % 1500 == 0) h = 2400 + 1700 * r.N; return (a.Sin(h) * 0.5f + b.Sin(h * 1.47f) * 0.35f + n.N * 0.5f * E(t, 14)) * E(t, 9); }; });
        Fx(J, "heli", 1.5f, 0.55f, () => { var n = new Noise(18); var s = new Svf(); return (t, i) => { float p = Mathf.Repeat(t * 13, 1); return s.Do(n.N, 340 + 700 * E(p, 6), 1.2f) * E(p, 5) * 2.4f * Mathf.Sin(t / 1.5f * Mathf.PI); }; });
        Fx(J, "alarm", 1.5f, 0.6f, () => { var a = new Osc(); var s = new Svf(); return (t, i) => s.Do(a.Saw(Mathf.Repeat(t, 0.5f) < 0.25f ? 440 : 330), 1800, 1.5f) * Mathf.Clamp01((1.5f - t) * 5); });
        // loops: whole numbers of periods, so there is no click at the seam
        Fx(J, "hum", 1.0f, 0.5f, () => (t, i) => { float v = 0; for (int k = 1; k < 7; k++) v += Mathf.Sin(TAU * 110 * k * t + k) / k; v += 0.35f * Mathf.Sin(TAU * 880 * t) * (0.6f + 0.4f * Mathf.Sin(TAU * 12 * t)); return v * (0.8f + 0.2f * Mathf.Sin(TAU * 8 * t)); }, true);
        Fx(J, "engine", 2.0f, 0.5f, () => (t, i) => { float v = 0; for (int k = 1; k < 12; k++) v += Mathf.Sin(TAU * 62 * k * t + k * k) / Mathf.Pow(k, 1.15f) * (1 + 0.3f * Mathf.Sin(TAU * (k % 5 + 1) * 0.5f * t)); return v; }, true);
        J.Add(() => Jingle("win", new[] { 62, 66, 69, 74, 0, 74, 76, 78, 81, 81, 81, 81 }, 0.13f, 3.6f, true)); J.Add(() => Jingle("lose", new[] { 69, 0, 65, 0, 62, 0, 57, 57, 57 }, 0.17f, 3.0f, false));
    }
    static void Arp(List<Action> J, string name, int[] n, float step, float dur, float peak) { J.Add(() => { var b = new Buf(dur); for (int k = 0; k < n.Length; k++) Note(b, k * step, 0.09f, n[k], 0.7f, Bell, 0); Echo(b, step * 2, 0.3f, 0.25f, false); FadeEnd(b); Save(name, b, peak, false); }); }
    static void Jingle(string name, int[] n, float step, float dur, bool win) { var b = new Buf(dur); for (int k = 0; k < n.Length; k++) if (n[k] > 0) { Note(b, k * step, step * 1.2f, n[k], 0.6f, Lead, 0.1f); Note(b, k * step, step, n[k] - 12, 0.5f, Pluck, -0.2f); } int root = win ? 50 : 38; float ht = win ? 8 * step : 6 * step; foreach (int c in win ? new[] { 0, 7, 12, 16, 19 } : new[] { 0, 7, 12, 15 }) Note(b, ht, dur - ht - 1.0f, root + 12 + c, 0.35f, Pad, 0); Note(b, ht, 1.2f, root - (win ? 12 : 0), 0.8f, Bass, 0); if (win) { Kick(b, 0, 1); Kick(b, ht, 1); Snare(b, 4 * step, 0.7f); } Reverb(b, 0.3f, false); FadeEnd(b); Save(name, b, 0.85f, true); }
    static void FadeEnd(Buf b) { int f = Math.Min(b.N, SR / 5); for (int i = 0; i < f; i++) { float k = i / (float)f; b.l[b.N - 1 - i] *= k; b.r[b.N - 1 - i] *= k; } }

    // ================================================================= instruments
    class Inst { public int osc; public int voices = 1; public float det, cut = 8000, env, fdec = 8, q = 0.9f, a = 0.004f, d = 6, s = 0.6f, r = 0.12f, vib, width, gain = 1, fm, ratio = 2; }
    static readonly Inst Pad = new Inst { osc = 0, voices = 5, det = 0.16f, cut = 1500, env = 500, fdec = 1.2f, a = 0.25f, d = 0.5f, s = 0.8f, r = 0.7f, width = 0.8f, gain = 0.30f };
    static readonly Inst Dark = new Inst { osc = 0, voices = 5, det = 0.2f, cut = 620, env = 500, fdec = 1, a = 0.12f, d = 0.4f, s = 0.85f, r = 0.5f, width = 0.8f, gain = 0.42f };
    static readonly Inst Bass = new Inst { osc = 0, voices = 2, det = 0.05f, cut = 260, env = 1900, fdec = 13, q = 1.5f, a = 0.003f, d = 5, s = 0.55f, r = 0.05f, gain = 0.85f };
    static readonly Inst Sub = new Inst { osc = 2, cut = 900, a = 0.004f, d = 3, s = 0.7f, r = 0.06f, gain = 1.0f };
    static readonly Inst Pluck = new Inst { osc = 0, voices = 2, det = 0.08f, cut = 500, env = 5200, fdec = 16, q = 1.4f, a = 0.002f, d = 9, s = 0.12f, r = 0.12f, width = 0.4f, gain = 0.55f };
    static readonly Inst Chip = new Inst { osc = 1, cut = 5200, env = 1500, fdec = 9, a = 0.002f, d = 8, s = 0.35f, r = 0.06f, gain = 0.36f };
    static readonly Inst Lead = new Inst { osc = 1, voices = 2, det = 0.07f, cut = 1900, env = 2600, fdec = 4, q = 1.1f, a = 0.012f, d = 2, s = 0.7f, r = 0.14f, vib = 0.18f, width = 0.25f, gain = 0.42f };
    static readonly Inst Reed = new Inst { osc = 0, voices = 2, det = 0.05f, cut = 1300, env = 900, fdec = 3, q = 2.6f, a = 0.03f, d = 1.5f, s = 0.8f, r = 0.12f, vib = 0.32f, width = 0.15f, gain = 0.46f };
    static readonly Inst Bell = new Inst { osc = 4, fm = 2.4f, ratio = 3.5f, cut = 15000, a = 0.002f, d = 5, s = 0.05f, r = 0.5f, gain = 0.45f };
    static readonly Inst Growl = new Inst { osc = 0, voices = 3, det = 0.14f, cut = 420, env = 2400, fdec = 9, q = 2f, a = 0.003f, d = 5, s = 0.6f, r = 0.06f, width = 0.3f, gain = 0.8f };

    static void Note(Buf b, double start, float dur, float midi, float vel, Inst n, float pan)
    {
        int i0 = (int)(start * SR), len = (int)((dur + n.r * 1.6f) * SR); float f0 = Hz(midi); int vs = n.voices; var ph = new double[vs]; var fl = new Svf(); var fr = new Svf(); for (int v = 0; v < vs; v++) ph[v] = (v * 0.377 + midi * 0.13) % 1.0; float env = 0; double mp = 0; bool st = n.width > 0 && vs > 1; float pl = Mathf.Sqrt(0.5f * (1 - pan)) * 1.414f, pr = Mathf.Sqrt(0.5f * (1 + pan)) * 1.414f; float norm = n.gain * vel / Mathf.Sqrt(vs); var inc = new float[vs]; for (int v = 0; v < vs; v++) inc[v] = f0 * Mathf.Pow(2, (vs == 1 ? 0 : (v / (vs - 1f) - 0.5f) * 2 * n.det) / 12f) / SR;
        for (int i = 0; i < len; i++)
        {
            int k = (i0 + i) % b.N; float t = i / (float)SR; float target; if (t < n.a) env = t / n.a; else if (t < dur) { target = n.s; env = target + (1 - target) * Mathf.Exp(-(t - n.a) * n.d); } else env *= Mathf.Exp(-4.6f / (n.r * SR)); float vb = n.vib > 0 ? 1 + n.vib * 0.059f * Mathf.Clamp01((t - 0.12f) * 5) * Mathf.Sin(TAU * 5.6f * t) : 1; float L = 0, R = 0;
            for (int v = 0; v < vs; v++)
            {
                float dt = inc[v] * vb; ph[v] += dt; if (ph[v] >= 1) ph[v] -= 1; float p = (float)ph[v], x;
                switch (n.osc) { case 0: x = 2 * p - 1 - Blep(p, dt); break; case 1: { float q = p + 0.5f; if (q >= 1) q -= 1; x = (p < 0.5f ? 1 : -1) + Blep(p, dt) - Blep(q, dt); x *= 0.7f; break; } case 2: x = Mathf.Sin(p * TAU) + 0.18f * Mathf.Sin(p * TAU * 2) + 0.08f * Mathf.Sin(p * TAU * 3); break; default: mp += dt * n.ratio; if (mp >= 1) mp -= 1; x = Mathf.Sin(p * TAU + n.fm * Mathf.Exp(-t * 9) * Mathf.Sin((float)mp * TAU)); break; }
                if (st) { float w = (v / (vs - 1f) - 0.5f) * n.width; L += x * (0.5f - w) * 1.4f; R += x * (0.5f + w) * 1.4f; } else { L += x; }
            }
            if (!st) R = L; if (n.osc != 4) { float fc = n.cut + n.env * Mathf.Exp(-t * n.fdec) * (0.5f + 0.5f * vel); L = fl.Do(L, fc, n.q); R = st ? fr.Do(R, fc, n.q) : L; } float g = env * norm; b.l[k] += L * g * pl; b.r[k] += R * g * pr;
        }
    }
    static void Add(Buf b, double start, float dur, float gain, float pan, Gen g) { int i0 = (int)(start * SR), n = (int)(dur * SR); for (int i = 0; i < n; i++) { int k = (i0 + i) % b.N; float v = g(i / (float)SR, i) * gain; b.l[k] += v * (1 - pan * 0.6f); b.r[k] += v * (1 + pan * 0.6f); } }
    static void Kick(Buf b, double t, float v) { var o = new Osc(); Add(b, t, 0.34f, 1.05f * v, 0, (s, i) => Sat(o.Sin(165 * E(s, 32) + 46) * 1.7f * E(s, 9.5f) + (s < 0.004f ? 0.5f : 0))); }
    static void Snare(Buf b, double t, float v) { var o = new Osc(); var n = new Noise((int)(t * 1000) + 7); var s = new Svf(); Add(b, t, 0.26f, 0.62f * v, 0.05f, (q, i) => { s.Do(n.N, 1900, 0.7f); return s.hp * 0.75f * E(q, 17) + o.Sin(210 * E(q, 18) + 150) * 0.8f * E(q, 21); }); }
    static void Clap(Buf b, double t, float v) { var n = new Noise((int)(t * 1000) + 9); var s = new Svf(); Add(b, t, 0.24f, 0.8f * v, -0.05f, (q, i) => { s.Do(n.N, 1500, 1.6f); float e = q < 0.03f ? E(Mathf.Repeat(q, 0.01f), 220) : E(q - 0.03f, 20); return s.bp * e; }); }
    static void Hat(Buf b, double t, float v, bool open, float pan = 0.25f) { var n = new Noise((int)(t * 1000) + 3); var s = new Svf(); Add(b, t, open ? 0.24f : 0.06f, 0.30f * v, pan, (q, i) => { s.Do(n.N, 7600, 0.8f); return s.hp * E(q, open ? 15 : 68); }); }
    static void Dum(Buf b, double t, float v) { var o = new Osc(); Add(b, t, 0.4f, 0.95f * v, -0.1f, (s, i) => o.Sin(62 + 74 * E(s, 26)) * E(s, 9)); }
    static void Tek(Buf b, double t, float v, float pan) { var o = new Osc(); var n = new Noise((int)(t * 1000) + 5); var f = new Svf(); Add(b, t, 0.13f, 0.55f * v, pan, (s, i) => { f.Do(n.N, 3300, 1.8f); return o.Sin(720 * E(s, 8) + 200) * 0.6f * E(s, 42) + f.bp * E(s, 52); }); }
    static void Tom(Buf b, double t, float v, float f) { var o = new Osc(); Add(b, t, 0.36f, 0.8f * v, 0, (s, i) => Sat(o.Sin(f * (1 + 0.9f * E(s, 20))) * 1.5f * E(s, 9))); }

    static void Echo(Buf b, float time, float fb, float mix, bool wrap)
    {
        int d = Math.Max(1, (int)(time * SR)), n = b.N; var wl = new float[n]; var wr = new float[n]; int passes = wrap ? 2 : 1; float lpl = 0, lpr = 0;
        for (int p = 0; p < passes; p++) for (int i = 0; i < n; i++) { int j = i - d; if (j < 0) { if (!wrap) { continue; } j += n; } float a = b.r[j] + wr[j] * fb, c = b.l[j] + wl[j] * fb; lpl += (a - lpl) * 0.45f; lpr += (c - lpr) * 0.45f; wl[i] = lpl; wr[i] = lpr; }
        for (int i = 0; i < n; i++) { b.l[i] += wl[i] * mix; b.r[i] += wr[i] * mix; }
    }
    static void Reverb(Buf b, float mix, bool wrap)
    {
        int[] cl = { 1557, 1617, 1491, 1422, 1277, 1356 }, al = { 225, 556, 441 }; int n = b.N; var o = new float[2][]; for (int ch = 0; ch < 2; ch++) { o[ch] = new float[n]; var src = ch == 0 ? b.l : b.r; foreach (int c0 in cl) { int c = c0 + ch * 23; var ln = new float[c]; int q = 0; float lp = 0; for (int p = 0; p < (wrap ? 2 : 1); p++) for (int i = 0; i < n; i++) { float y = ln[q]; lp = y * 0.72f + lp * 0.28f; ln[q] = src[i] * 0.16f + lp * 0.84f; q = (q + 1) % c; if (p == (wrap ? 1 : 0)) o[ch][i] += y; } } foreach (int a0 in al) { int a = a0 + ch * 23; var ln = new float[a]; int q = 0; for (int i = 0; i < n; i++) { float y = ln[q], x = o[ch][i]; ln[q] = x + y * 0.5f; o[ch][i] = y - x * 0.5f; q = (q + 1) % a; } } }
        for (int i = 0; i < n; i++) { b.l[i] += o[0][i] * mix; b.r[i] += o[1][i] * mix; }
    }

    // ================================================================= music
    class Track
    {
        public string name; public float bpm; public int root; public int[] scale; public int[] prog; public string[] a, b; public Inst lead, arp, pad, bass; public int drums; public string bassPat, arpPat; public float swing, echo = 0.3f, rev = 0.25f; public int leadOct = 1, arpOct = 1; public float pump = 0.45f; public bool third;
    }
    static readonly int[] Min = { 0, 2, 3, 5, 7, 8, 10 }, Dor = { 0, 2, 3, 5, 7, 9, 10 }, Hij = { 0, 1, 4, 5, 7, 8, 10 }, Phr = { 0, 1, 3, 5, 7, 8, 10 }, Har = { 0, 2, 3, 5, 7, 8, 11 };
    static int Deg(Track t, int d) { int o = Mathf.FloorToInt(d / 7f); return t.root + o * 12 + t.scale[d - o * 7]; }

    static void Tracks(List<Action> J)
    {
        // melodies: scale degree : length in 16ths, "." is a rest, every string is one bar of 16
        var all = new[]
        {
            new Track { name = "m_menu", bpm = 92, root = 50, scale = Min, prog = new[] { 0, 5, 2, 6, 0, 5, 3, 4 }, lead = Lead, arp = Pluck, pad = Pad, bass = Sub, drums = 0, bassPat = "x.......x.....x.", arpPat = "0.2.4.7.4.2.4.7.", echo = 0.42f, rev = 0.4f, pump = 0.3f,
                a = new[] { "7:6 6:2 4:8", ".:4 4:4 5:4 7:4", "9:6 8:2 7:4 4:4", "6:12 .:4", "7:6 6:2 4:8", ".:4 4:4 5:4 9:4", "10:6 9:2 8:4 7:4", "8:8 6:8" }, b = new[] { "11:4 9:4 7:8", "9:4 8:4 7:4 5:4", "9:6 11:2 9:8", "8:4 6:4 8:8", "11:4 9:4 7:8", "12:4 11:4 9:8", "10:4 9:4 8:4 7:4", "8:12 .:4" } },
            new Track { name = "m_canyon", bpm = 118, root = 50, scale = Dor, prog = new[] { 0, 0, 6, 6, 3, 3, 0, 4 }, lead = Lead, arp = Pluck, pad = Pad, bass = Bass, drums = 1, bassPat = "x.xx..x.x.xx..xo", arpPat = "0.4.7.4.9.7.4.2.", third = true,
                a = new[] { "4:3 5:3 7:6 .:4", "7:3 8:3 7:2 5:4 4:4", "6:3 5:3 3:6 .:4", "3:4 5:4 6:4 8:4", "7:3 8:3 10:6 .:4", "10:3 9:3 7:2 8:4 7:4", "4:3 5:3 7:10", "8:4 6:4 4:8" }, b = new[] { "11:6 9:2 7:8", "9:4 11:4 9:8", "10:6 8:2 6:8", "8:4 10:4 8:8", "10:6 12:2 10:8", "9:4 8:4 7:4 5:4", "7:12 .:4", "8:4 9:4 11:8" } },
            new Track { name = "m_ice", bpm = 112, root = 52, scale = Min, prog = new[] { 0, 2, 5, 6, 0, 2, 3, 6 }, lead = Bell, arp = Bell, pad = Pad, bass = Sub, drums = 2, bassPat = "x.....x...x.....", arpPat = "0.4.2.7.4.9.7.4.", echo = 0.45f, rev = 0.45f, arpOct = 2, leadOct = 2,
                a = new[] { "7:4 9:4 11:8", "9:6 7:2 6:8", "7:4 5:4 9:8", "8:8 6:8", "7:4 9:4 11:8", "13:6 11:2 9:8", "10:4 9:4 7:8", "8:16" }, b = new[] { "4:2 7:2 9:2 7:2 11:8", "4:2 6:2 9:2 6:2 9:8", "5:2 7:2 9:2 7:2 12:8", "6:2 8:2 10:2 8:2 13:8", "14:4 13:4 11:8", "9:4 11:4 9:8", "10:8 7:8", "8:4 10:4 13:8" } },
            new Track { name = "m_desert", bpm = 110, root = 50, scale = Hij, prog = new[] { 0, 0, 1, 0, 3, 3, 1, 0 }, lead = Reed, arp = Pluck, pad = Dark, bass = Bass, drums = 3, bassPat = "x..x..x.x..x..x.", arpPat = "0.0.4.0.0.4.7.4.", echo = 0.28f, rev = 0.3f,
                a = new[] { "4:3 3:1 2:2 3:2 4:8", "4:2 5:2 4:2 3:2 2:2 1:2 0:4", "1:3 2:1 3:2 2:2 1:8", "2:2 1:2 0:12", "7:3 6:1 5:2 4:2 5:8", "5:2 6:2 7:2 8:2 7:2 6:2 5:4", "4:3 5:1 4:2 3:2 2:2 1:2 2:4", "1:4 0:12" }, b = new[] { "7:6 8:2 9:4 8:4", "7:2 8:2 7:2 6:2 5:8", "8:6 7:2 6:4 5:4", "7:12 .:4", "10:4 9:2 8:2 7:8", "7:2 6:2 5:2 4:2 5:8", "4:2 3:2 4:2 5:2 4:2 3:2 2:2 1:2", "0:12 .:4" } },
            new Track { name = "m_volcano", bpm = 128, root = 48, scale = Phr, prog = new[] { 0, 0, 1, 1, 0, 0, 5, 6 }, lead = Lead, arp = Growl, pad = Dark, bass = Growl, drums = 4, bassPat = "x.x.xx.xx.x.xxoo", arpPat = "0...0..0..0.1.0.", arpOct = 0, rev = 0.22f, pump = 0.6f, leadOct = 2,
                a = new[] { "0:6 1:2 0:4 4:4", "3:6 1:2 0:8", "1:6 3:2 1:4 5:4", "4:6 3:2 1:8", "7:6 8:2 7:4 4:4", "5:6 4:2 3:8", "5:4 7:4 8:4 7:4", "6:8 8:8" }, b = new[] { "7:2 7:2 .:2 7:2 8:4 7:4", "4:2 4:2 .:2 4:2 5:4 4:4", "8:2 8:2 .:2 8:2 10:4 8:4", "5:2 5:2 .:2 5:2 7:4 8:4", "7:4 11:4 10:4 8:4", "7:8 4:8", "9:4 8:4 7:4 5:4", "6:4 8:4 10:8" } },
            new Track { name = "m_port", bpm = 124, root = 45, scale = Min, prog = new[] { 0, 5, 2, 6, 0, 5, 3, 4 }, lead = Lead, arp = Chip, pad = Pad, bass = Bass, drums = 5, bassPat = "x.o.x.o.x.o.x.o.", arpPat = "0247420424742047", arpOct = 2, leadOct = 2, echo = 0.36f, pump = 0.65f, third = true,
                a = new[] { "4:4 7:4 9:6 8:2", "7:12 5:4", "4:4 6:4 9:6 11:2", "8:12 6:4", "7:4 9:4 11:6 9:2", "12:8 9:8", "10:4 9:4 8:4 7:4", "8:4 9:4 11:8" }, b = new[] { "14:6 13:2 11:8", "12:6 11:2 9:8", "11:6 9:2 11:8", "13:4 11:4 10:8", "14:6 16:2 14:8", "12:4 14:4 12:8", "10:4 12:4 14:4 12:4", "13:4 11:4 8:8" } },
            new Track { name = "m_boss", bpm = 140, root = 47, scale = Har, prog = new[] { 0, 0, 5, 4, 0, 0, 3, 4 }, lead = Lead, arp = Chip, pad = Dark, bass = Growl, drums = 6, bassPat = "xxoxxoxxxxoxxoxo", arpPat = "0420742074207420", arpOct = 2, leadOct = 2, rev = 0.2f, pump = 0.55f,
                a = new[] { "0:3 2:3 4:4 3:2 2:4", "0:3 2:3 4:4 7:6", "5:3 4:3 2:4 5:6", "6:3 4:3 1:4 4:6", "7:3 6:3 7:4 9:6", "8:3 7:3 4:4 2:6", "3:3 5:3 7:4 10:6", "8:4 6:4 4:8" }, b = new[] { "7:2 6:2 7:2 4:2 7:2 6:2 7:2 9:2", "7:2 6:2 7:2 4:2 2:2 4:2 0:4", "9:2 8:2 9:2 5:2 9:2 8:2 9:2 12:2", "11:2 10:2 8:2 6:2 8:4 4:4", "11:4 9:4 7:8", "9:4 8:4 7:8", "10:4 12:4 10:4 7:4", "8:8 11:8" } },
        };
        foreach (var t in all) { var q = t; J.Add(() => Render(q)); }
    }

    static void Render(Track t)
    {
        const int SEC = 5; int bars = SEC * 8; double beat = 60.0 / t.bpm, s16 = beat / 4, bar = beat * 4; var dr = new Buf(bars * bar); int len = dr.N; var mu = new Buf(bars * bar); var wet = new Buf(bars * bar); if (mu.N != len) throw new Exception("length");
        for (int b = 0; b < bars; b++)
        {
            int sec = b / 8; double t0 = b * bar; int ch = t.prog[b % 8]; bool mel = sec == 1 || sec == 3 || sec == 4, mb = sec == 3, thin = sec == 0 && b < 4, brk = sec == 2; bool full = !thin && !(brk && b % 8 < 4);
            // pad chord
            foreach (int k in new[] { 0, 2, 4 }) Note(wet, t0, (float)bar * 0.96f, Deg(t, ch + k) + (k == 0 ? 0 : 0) + 12 - (Deg(t, ch + k) - t.root > 9 ? 12 : 0), 0.5f, t.pad, (k - 2) * 0.12f);
            for (int i = 0; i < 16; i++)
            {
                double ts = t0 + i * s16 + (i % 2 == 1 ? t.swing * s16 : 0);
                char bc = t.bassPat[i]; if (bc != '.' && !(thin && i % 8 != 0)) { int bn = Deg(t, ch) - 12; while (bn > 50) bn -= 12; while (bn < 33) bn += 12; Note(mu, ts, (float)s16 * (t.bass == Sub ? 2.6f : 0.85f), bn + (bc == 'o' ? 12 : 0), i % 4 == 0 ? 0.85f : 0.68f, t.bass, 0); }
                char ac = t.arpPat[i]; if (ac != '.' && !(mel && t.arp != Growl && i % 4 == 3)) Note(wet, ts, (float)s16 * 0.9f, Deg(t, ch + (ac - '0')) + 12 * t.arpOct, (i % 4 == 0 ? 0.55f : 0.42f) * (mel ? 0.62f : 1f), t.arp, i % 2 == 0 ? -0.35f : 0.35f);
            }
            if (mel || brk)
            {
                string line = (mb || brk ? t.b : t.a)[b % 8]; int pos = 0;
                foreach (string tok in line.Split(' ')) { var p = tok.Split(':'); int l = int.Parse(p[1]); if (p[0] != ".") { int m = Deg(t, int.Parse(p[0])) + 12 * t.leadOct; while (m > 88) m -= 12; Note(wet, t0 + pos * s16, (float)(l * s16) * 0.92f, m, brk ? 0.42f : 0.68f, t.lead, 0.05f); if (t.third && mb) Note(wet, t0 + pos * s16, (float)(l * s16) * 0.9f, Deg(t, int.Parse(p[0]) - 2) + 12 * t.leadOct, 0.34f, t.lead, -0.35f); } pos += l; }
                if (pos != 16) throw new Exception(t.name + " bar " + b + " has " + pos + " steps");
            }
            Drums(t, dr, t0, s16, b, thin, brk && b % 8 < 4, full);
        }
        Echo(wet, (float)(s16 * 3), 0.42f, t.echo, true); Reverb(wet, t.rev, true);
        // sidechain: everything ducks on the beat
        for (int i = 0; i < len; i++) { double ts = i / (double)SR; float p = (float)(ts % beat / beat); float g = 1 - t.pump * Mathf.Exp(-p * 7) * (t.drums == 0 ? 0.5f : 1); dr.l[i] = Sat((mu.l[i] * 0.62f * g + wet.l[i] * 0.72f * g + dr.l[i] * 0.72f) * 0.62f); dr.r[i] = Sat((mu.r[i] * 0.62f * g + wet.r[i] * 0.72f * g + dr.r[i] * 0.72f) * 0.62f); }
        foreach (var x in new[] { dr.l, dr.r }) { float lp = x[len - 1]; for (int i = 0; i < len; i++) { lp += (x[i] - lp) * 0.30f; x[i] += (x[i] - lp) * 0.75f; } }     // a little air on top
        Save(t.name, dr, 0.86f, true);
    }
    static void Drums(Track t, Buf d, double t0, double s, int b, bool thin, bool brk, bool full)
    {
        bool fill = b % 8 == 7; Func<int, double> at = i => t0 + i * s; if (thin) { for (int i = 0; i < 16; i += 4) Hat(d, at(i), 0.6f, false); if (b == 0) Kick(d, t0, 0.8f); if (b == 3) for (int i = 8; i < 16; i += 2) Snare(d, at(i), 0.3f + i * 0.03f); return; }
        switch (t.drums)
        {
            case 0: Kick(d, at(0), 0.75f); Kick(d, at(10), 0.5f); if (!brk) { Clap(d, at(4), 0.5f); Clap(d, at(12), 0.55f); } for (int i = 2; i < 16; i += 4) Hat(d, at(i), 0.5f, i == 14); break;
            case 1: if (!brk) { Kick(d, at(0), 1); Kick(d, at(6), 0.8f); Kick(d, at(8), 0.9f); Snare(d, at(4), 0.9f); Snare(d, at(12), 0.95f); } for (int i = 0; i < 16; i += 2) Hat(d, at(i), i % 4 == 2 ? 0.95f : 0.55f, false); Tom(d, at(14), 0.5f, 120); break;
            case 2: if (!brk) { Kick(d, at(0), 0.9f); Kick(d, at(10), 0.75f); Snare(d, at(8), 0.7f); } for (int i = 0; i < 16; i += 2) Hat(d, at(i), i % 4 == 0 ? 0.4f : 0.75f, i == 14, i % 4 == 0 ? -0.4f : 0.4f); break;
            case 3: Dum(d, at(0), 1); Tek(d, at(4), 0.7f, 0.3f); Dum(d, at(6), 0.7f); Dum(d, at(8), 0.95f); Tek(d, at(12), 0.9f, 0.3f); foreach (int i in new[] { 2, 3, 10, 11, 14, 15 }) Tek(d, at(i), i % 2 == 0 ? 0.42f : 0.3f, -0.4f); if (!brk) { Kick(d, at(0), 0.75f); Kick(d, at(8), 0.7f); for (int i = 2; i < 16; i += 4) Hat(d, at(i), 0.6f, false); } break;
            case 4: if (!brk) { foreach (int i in new[] { 0, 3, 6, 8, 11 }) Kick(d, at(i), i == 0 ? 1 : 0.85f); Snare(d, at(4), 1); Snare(d, at(12), 1); Clap(d, at(12), 0.5f); } else { Tom(d, at(0), 1, 70); Tom(d, at(6), 0.8f, 70); Tom(d, at(12), 0.9f, 88); } for (int i = 0; i < 16; i += 2) Hat(d, at(i), 0.6f, i == 6); break;
            case 5: if (!brk) for (int i = 0; i < 16; i += 4) Kick(d, at(i), 1); Clap(d, at(4), 0.85f); Clap(d, at(12), 0.9f); for (int i = 2; i < 16; i += 4) Hat(d, at(i), 1, true); for (int i = 0; i < 16; i++) Hat(d, at(i), 0.38f, false, -0.3f); break;
            default: if (!brk) { for (int i = 0; i < 16; i += 4) Kick(d, at(i), 1); Kick(d, at(7), 0.7f); Kick(d, at(14), 0.75f); } Snare(d, at(4), 1); Snare(d, at(12), 1); for (int i = 0; i < 16; i += 2) Hat(d, at(i), i % 4 == 2 ? 0.95f : 0.5f, i == 10); break;
        }
        if (fill) for (int i = 12; i < 16; i++) Tom(d, at(i), 0.65f, 170 - (i - 12) * 28);
    }
}

/// Import settings for the generated audio.
public class AudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("Resources/Audio")) return; var a = (AudioImporter)assetImporter; bool music = Path.GetFileName(assetPath).StartsWith("m_"); var s = a.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.55f; a.defaultSampleSettings = s;
    }
}
