// Harder boss patterns (user 2026-12-10): denser, but every attack is telegraphed and always leaves a dodgeable gap.
// Each boss gets patterns that fit its theme (dealer deals cards, jackpot drops reel lanes, high roller throws chip storms).
// Phase 2 (hp < 50%) shortens the rest between attacks and sometimes chains a quick aimed burst; below 25% the rest is shorter still.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        // dealt cards hang in the air, then fly at where the player is when they are released
        readonly List<(EBul b, float t, float sp)> held = new();
        const int LANES = 5;

        void HeldStep(float dt)
        {
            for (int i = held.Count - 1; i >= 0; i--)
            {
                var (b, t, sp) = held[i]; t -= dt;
                if (b.dead || !eb.Contains(b)) { held.RemoveAt(i); continue; }
                if (t > 0) { held[i] = (b, t, sp); continue; }
                float a = Mathf.Atan2(py - b.y, px - b.x); b.vx = Mathf.Cos(a) * sp; b.vy = Mathf.Sin(a) * sp; held.RemoveAt(i);
            }
        }

        // rest after an attack; phase 2 may chain a short aimed burst (not after a groggy-ending attack)
        void BossAfter(Ent e, bool ph)
        {
            bool p3 = e.hp < e.mhp / 4;
            e.t = (ph ? .75f : 1.1f) * (p3 ? .7f : 1);
            if (ph && e.gn <= 0 && rand < (p3 ? .6f : .4f)) { e.cur = "burst3"; e.pt = 0; e.pc = 0; e.tele = e.tm = .35f; e.ta = aimE(e); }
        }

        bool Pat2(string p, Ent e, bool ph, float dt)
        {
            switch (p)
            {
                case "burst3": // 3 quick 3-way shots at the player
                    if (e.pc < 3 && e.pt >= e.pc * .16f) { Fan(e, aimE(e), 3, .32f, 230, "#ffd166"); e.pc++; }
                    return e.pc >= 3 && e.pt > .6f;
                case "deal": // dealer: cards fan out and hang, then snipe one by one (lines show where each will fly)
                    if (e.pc == 0)
                    {
                        int n = ph ? 7 : 5;
                        for (int i = 0; i < n; i++)
                        {
                            float a = -Mathf.PI / 2 + (i / (n - 1f) - .5f) * 2.6f, d = e.r + 46;
                            var b = new EBul { x = e.x + Mathf.Cos(a) * d, y = e.y + Mathf.Sin(a) * d, r = 7, c = "#ffffff" }; eb.Add(b);
                            held.Add((b, .55f + i * (ph ? .12f : .16f), ph ? 300 : 270));
                        }
                        e.pc = 1;
                    }
                    return e.pt > (ph ? 1.7f : 1.8f);
                case "ringGap": // rings with one gap; each ring's gap shifts a little so the player has to step
                    if (e.pc < 3 && e.pt >= e.pc * .55f)
                    {
                        int n = ph ? 34 : 28; float gap = .62f; if (e.pc == 0) e.sa = aimE(e); else e.sa += (rand < .5f ? -1 : 1) * .38f;
                        for (int i = 0; i < n; i++) { float a = e.sa + i * Mathf.PI * 2 / n; if (Mathf.Abs(wrap(a - e.sa)) < gap / 2) continue; Shoot(e, a, 150, "#b57cff"); }
                        e.pc++;
                    }
                    return e.pc >= 3 && e.pt > 2;
                case "lanes": // jackpot reels: chip rows fall in all lanes but one; the safe lane moves by at most one lane per row
                    {
                        int w = ph ? 6 : 4; float lw = (R - L) / LANES;
                        if (e.pc == 0) e.gx = ri(0, LANES - 1);
                        if (e.pc < w && e.pt >= e.pc * .5f)
                        {
                            if (e.pc > 0) e.gx = Mathf.Clamp(e.gx + ri(-1, 1), 0, LANES - 1);
                            for (int l = 0; l < LANES; l++) if (l != (int)e.gx) for (float x = L + l * lw + 14; x < L + (l + 1) * lw - 8; x += 30) eb.Add(new EBul { x = x, y = T + 4, vy = 165, r = 7, c = "#e8c15a", chip = true });
                            e.pc++;
                        }
                        return e.pc >= w && e.pt > w * .5f + 1.4f;
                    }
                case "pincer": // twin dice: two interleaved aimed fans, the second fills the first one's gaps half a beat later
                    if (e.pc < 4 && e.pt >= e.pc * .3f) { Fan(e, aimE(e) + (e.pc % 2 == 1 ? .075f : 0), ph ? 9 : 7, 1.2f, 175, "#ffffff"); e.pc++; }
                    return e.pc >= 4 && e.pt > 1.6f;
                case "chipStorm": // high roller: 5 (6) spiral arms that reverse direction halfway
                    if (e.pt < 2.6f)
                    {
                        e.ft -= dt;
                        if (e.ft <= 0) { e.ft = .09f; e.sa += (e.pt < 1.3f ? 1 : -1) * .19f; int n = ph ? 6 : 5; for (int i = 0; i < n; i++) Shoot(e, e.sa + i * Mathf.PI * 2 / n, 165, "#ff9f1c"); }
                    }
                    return e.pt > 3;
            }
            return true;
        }

        // telegraphs for the new patterns, drawn in world space before the boss body
        void DrawBossTele2(Ent e)
        {
            if (e.cur == "lanes")
            {
                float lw = (R - L) / LANES, pu = .5f + .5f * Mathf.Sin(time * 18);
                int safe = e.tele > 0 ? -1 : (int)e.gx; // during the windup only the lane edges blink; once rows fall, the current safe lane glows
                for (int l = 0; l < LANES; l++)
                {
                    cx.fillStyle = l == safe ? $"rgba(69,208,122,{.10f + .08f * pu:0.###})" : $"rgba(232,193,90,{.05f + .05f * pu:0.###})";
                    cx.fillRect(L + l * lw + 2, T + 2, lw - 4, B - T - 4);
                }
            }
            if (e.cur == "deal")
                foreach (var (b, t, _) in held) if (eb.Contains(b))
                    {
                        float k = Mathf.Clamp01(1 - t / .55f); cx.strokeStyle = $"rgba(255,255,255,{.15f + .5f * k:0.###})"; cx.lineWidth = 1 + k * 2;
                        cx.beginPath(); cx.moveTo(b.x, b.y); cx.lineTo(px, py); cx.stroke();
                    }
            if (e.cur == "ringGap" && e.tele > 0)
            {
                float a = e.ta, g = .31f; cx.strokeStyle = "rgba(69,208,122,.7)"; cx.lineWidth = 3;
                cx.beginPath(); cx.moveTo(e.x + Mathf.Cos(a - g) * (e.r + 10), e.y + Mathf.Sin(a - g) * (e.r + 10)); cx.lineTo(e.x + Mathf.Cos(a - g) * 260, e.y + Mathf.Sin(a - g) * 260); cx.stroke();
                cx.beginPath(); cx.moveTo(e.x + Mathf.Cos(a + g) * (e.r + 10), e.y + Mathf.Sin(a + g) * (e.r + 10)); cx.lineTo(e.x + Mathf.Cos(a + g) * 260, e.y + Mathf.Sin(a + g) * 260); cx.stroke();
            }
        }
    }
}
