using UnityEngine;

namespace GeceVolt
{
    /// Plays the level by itself with the same controls as a person: it only moves the drag target and holds the brake.
    public class Bot
    {
        readonly LevelRun L; float think; Vector2 goal; public float Greed = 1f;
        public Bot(LevelRun l) { L = l; goal = new Vector2(0, l.ZLo + 9); }

        public void Tick(float dt)
        {
            if (!L.Live) { L.BrakeHeld = false; return; }
            var P = L.P;
            if (Args.Suicide) { P.Target = new Vector2(P.Pos.x + (L.River.Center(P.Pos.z) > P.Pos.x ? -9 : 9), L.ZLo + 9); L.BrakeHeld = false; return; }
            think -= dt; if (think <= 0) { think = 0.05f; Think(); }
            P.Target = Vector2.MoveTowards(P.Target, goal, P.D.speed * 1.1f * dt);
        }

        void Think()
        {
            var P = L.P; float best = 1e9f; Vector2 bp = goal; float cx = L.River.Center(P.Pos.z), h = L.River.Half(P.Pos.z) + 1.5f; Vector2 me = new Vector2(P.Pos.x, P.LocalZ);
            float home = L.ZLo + 9f;
            for (int zi = -1; zi < 6; zi++) for (int xi = -1; xi < 17; xi++)
                {
                    if ((zi < 0) != (xi < 0)) continue;
                    Vector2 c = zi < 0 ? me : new Vector2(cx - h + 2 * h * xi / 16f, L.ZLo + 4.5f + zi * 3.0f);
                    float k = Cost(c, me, home); if (k < best) { best = k; bp = c; }
                }
            goal = bp;
            // the brake: longer on strips, more time in narrow places
            float ahead = 99; for (float q = 2; q < 14; q += 2) ahead = Mathf.Min(ahead, L.River.Half(P.Pos.z + q));
            bool b = P.Charging && P.Energy < 0.93f;
            if (!b && P.Energy < 0.55f) foreach (var k in L.Picks.All) if (k.kind == 1 && k.pos.z + k.len > P.Pos.z && k.pos.z < P.Pos.z + 3 && P.Energy < 0.8f) b = true;
            if (ahead < 3.9f && P.Energy > 0.45f) b = true;
            L.BrakeHeld = b;
        }

        float Cost(Vector2 c, Vector2 me, float home)
        {
            var P = L.P; float cost = 0; float sp = P.D.speed * 0.75f, dist = (c - me).magnitude, tt = dist / sp;
            cost += dist * 0.10f + Mathf.Abs(c.y - home) * 0.10f;
            // banks and islands, now and a little ahead
            for (float t = 0; t <= 1.3f; t += 0.13f)
            {
                Vector2 q = t < tt ? Vector2.Lerp(me, c, t / Mathf.Max(tt, 0.01f)) : c; float sd = L.River.SD(q.x, L.Scroll + q.y + L.Speed * t);
                if (sd < 1.35f) cost += (1.35f - sd) * (1.35f - sd) * (t < 0.7f ? 34f : 14f) + (sd < 0.7f ? 40f * (1.5f - t) : 0);
            }
            foreach (var s in L.Shots.All)
            {
                if (!s.enemy || s.dead) continue; Vector2 sp0 = new Vector2(s.pos.x, s.pos.z - L.Scroll), v = new Vector2(s.vel.x, s.vel.z); if ((sp0 - me).sqrMagnitude > 16 * 16) continue;
                float rr = s.r + P.D.hit + 0.55f, m = 99, mt = 0;
                for (float t = 0; t < 1.1f; t += 0.08f) { Vector2 q = t < tt ? Vector2.Lerp(me, c, t / Mathf.Max(tt, 0.01f)) : c; float d = (sp0 + v * t - q).magnitude; if (d < m) { m = d; mt = t; } }
                if (m < rr) cost += 60f * (1.4f - mt) * (1.2f - m / rr); 
            }
            foreach (var z in L.Zones.All)
            {
                float left = z.warn - z.t;
                if (tt > 0.05f) { if (left > 0) { if (left < tt) { Vector2 q = Vector2.Lerp(me, c, left / tt); if (z.Contains(L.ToWorld(q.x, q.y), L.Scroll, 0.5f)) cost += 45f; } } else for (int i = 1; i < 6; i++) { Vector2 q = Vector2.Lerp(me, c, i / 6f); if (z.Contains(L.ToWorld(q.x, q.y), L.Scroll, 0.5f)) { cost += 90f; break; } } }
                if (!z.Contains(L.ToWorld(c.x, c.y), L.Scroll, 0.75f)) { if (z.sweep != 0) { float keep = z.ang; for (int i = 1; i <= 5; i++) { z.ang = keep + z.sweep * i / 5f; if (z.Contains(L.ToWorld(c.x, c.y), L.Scroll, 0.6f)) { cost += 30; break; } } z.ang = keep; } continue; }
                cost += left > 0 ? 60f + 60f * (1 - Mathf.Clamp01(left / z.warn)) : 160f;
            }
            float align = 0;
            foreach (var e in L.Enemies)
            {
                if (e.Dead) continue; float ez = e.LZ, ex = e.Pos.x; float ddx = Mathf.Abs(ex - c.x), ddz = ez - c.y; float rr = e.R + P.D.hit + 0.9f;
                if (!(e is Turret)) { if (!(e is Boss)) { if (ddx < rr && ddz > -2.5f && ddz < (e is Drone ? 13 : 7)) cost += 26f * (1 - ddx / rr) * (ddz < 4.5f ? 2.4f : 0.9f); } else if (e.Touch(L.ToWorld(c.x, c.y), 1.4f)) cost += 120; }
                if (ddz > 2 && ez < L.ZHi) align = Mathf.Max(align, (1 - Mathf.Clamp01((ddx - 0.5f) / 5f)) * (e is Boss ? 5f : e is Heli ? 2.2f : 1.6f));
            }
            cost -= align;
            foreach (var k in L.Picks.All)
            {
                float kz = k.pos.z - L.Scroll;
                if (k.kind == 1)
                {
                    float need = (1 - P.Energy) * 16f + (P.Energy < 0.4f ? 14f : 0); if (kz + k.len < c.y - 0.5f || kz > c.y + 15) continue; float dx = Mathf.Max(0, Mathf.Abs(k.pos.x - c.x) - k.w * 0.4f); float near = kz < c.y + 1 ? 1f : 1f - (kz - c.y) / 18f; cost -= need * Mathf.Clamp01(1 - dx / 4f) * near;
                }
                else
                {
                    if (kz < c.y - 1.5f || kz > c.y + 12) continue; float w = k.kind == 0 ? 2.2f * Greed : 13f; float dx = Mathf.Abs(k.pos.x - c.x); cost -= w * Mathf.Clamp01(1 - dx / (k.kind == 0 ? 2.5f : 6f)) * (1 - Mathf.Clamp01((kz - c.y) / 14f) * 0.6f);
                }
            }
            return cost;
        }
    }
}
