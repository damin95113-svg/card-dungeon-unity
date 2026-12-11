// Card pickup pop (user 2026-12-10): a newly acquired card pops above the player's head with a little bounce, floats up and fades (~0.8 s).
// Detects new entries in the hand (cards) and in the item cards (icards) by reference, so every source (packs, swaps, slot, GiveItem) is covered.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        class Pop { public Holding h; public ItemCard ic; public float t; }
        readonly List<Pop> pops = new();
        HashSet<object> popSeen; // null = take a fresh snapshot without popping (run start)
        const float POP_T = .8f;

        void CardPopStep(float dt)
        {
            if (popSeen == null) { popSeen = new HashSet<object>(cards); foreach (var i in icards) popSeen.Add(i); return; }
            foreach (var c in cards) if (popSeen.Add(c) && c.suit != "X") pops.Add(new Pop { h = c });
            foreach (var i in icards) if (popSeen.Add(i)) pops.Add(new Pop { ic = i });
            popSeen.RemoveWhere(o => !(o is Holding h ? cards.Contains(h) : o is ItemCard ic && icards.Contains(ic)));
            foreach (var p in pops) p.t += dt;
            pops.RemoveAll(p => p.t >= POP_T);
            if (pops.Count > 4) pops.RemoveRange(0, pops.Count - 4);
        }
        void PopBills()
        {
            for (int n = 0; n < pops.Count; n++)
            {
                var p = pops[n]; if (p.h == null) continue; var sp = CardSprite(p.h.suit, p.h.rank); if (!sp) continue;
                float k = p.t / POP_T, s = k < .18f ? Mathf.Lerp(.2f, 1.15f, k / .18f) : k < .3f ? Mathf.Lerp(1.15f, 1, (k - .18f) / .12f) : 1;
                float a = k < .6f ? 1 : 1 - (k - .6f) / .4f, ox = (n - (pops.Count - 1) / 2f) * 14;
                Bill(p, sp, px + ox, py, .42f * s, false, a, 0, 1.9f + k * .6f);
            }
        }
        void DrawCardPops()
        {
            for (int n = 0; n < pops.Count; n++)
            {
                var p = pops[n]; float k = p.t / POP_T, s = k < .18f ? Mathf.Lerp(.2f, 1.15f, k / .18f) : k < .3f ? Mathf.Lerp(1.15f, 1, (k - .18f) / .12f) : 1; // pop, overshoot, settle
                float a = k < .6f ? 1 : 1 - (k - .6f) / .4f, lift = 1.9f + k * .6f, ox = (n - (pops.Count - 1) / 2f) * 14;
                if (p.h != null) continue; // playing cards are billboards, placed in PopBills (SyncBillboards)
                // item / curse card: small coloured card with its icon, drawn standing like the fly curse
                cx.stand(px + ox, py); cx.globalAlpha = a; float w = 16 * s, h = 22 * s, y = py - 58 - k * 22;
                cx.fillStyle = p.ic.rar == 0 ? "#3a0a14" : p.ic.rar == 3 ? "#5a4512" : p.ic.rar == 2 ? "#3a1a5a" : "#1c2a3a"; cx.fillRect(px + ox - w / 2, y - h / 2, w, h);
                cx.fillStyle = p.ic.rar == 0 ? "#ff5a64" : "#ffe08a"; cx.font = "700 " + Mathf.RoundToInt(11 * s) + "px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText(p.ic.rar == 0 ? "☠" : "★", px + ox, y);
                cx.globalAlpha = 1; cx.flat();
            }
        }
    }
}
