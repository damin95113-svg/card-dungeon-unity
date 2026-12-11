// Traps, self-destruct mobs and explosive barrels (traps thread). Everything lives here; the game files only call
// TrEnter (Enter, after Spawn), TrStep (Step, before ProjectileStep) and TrDraw (Draw, after DrawHz(false)).
//  - "shoe":  dealer card shoe in a wall slot. 0.8 s aim lines, then a 3-card fan straight out of the wall.
//  - "bomb" enemy (조커 폭탄): walks at the player, blinks faster as its fuse burns; near the player (or after 8 s) it stops,
//    shows its blast circle for 0.75 s, then explodes. Touching it or killing it blows it at once.
//  - "tnt" obstacle (칩 폭약통): blows when a player card or another blast touches it; blasts chain with a short delay.
// Blasts hurt the player (one Hurt), every enemy in range (bombs and barrels chain), then leave a scorch mark.
// Traps only run while the room is locked in a fight. Test: CardDungeon.exe -trapshot <prefix> (15 fps PNGs, then quits).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CardDungeon
{
    public partial class CardDungeon
    {
        class TrTrap { public string k; public float x, y, t, per; public int dir; } // dir: shoe facing (0 south, 1 east, 2 west)
        class TrShot { public float x, y, vx, vy, rot; public bool dead; }
        class TrBoom { public float x, y, r, t; public Light l; }
        class TrPend { public float x, y, r, t; public Obs o; }

        const float TR_PLATE_R = 34, TR_WARN = .8f, TR_UP = .6f, TR_PLATE_PER = 3.4f; // plate: radius, red pulse, spikes up, full cycle
        const float TR_SHOE_PER = 3.6f, TR_SHOE_WARN = .8f, TR_SHOE_SP = 230, TR_SHOE_SPREAD = .22f; // shoe: cycle, aim lines, card speed, fan half-angle
        const float TR_BOMB_FUSE = .75f, TR_BOMB_LIFE = 8, TR_BOMB_ARM = 62, TR_BOMB_R = 72; // bomb: blast delay, max walk time, arm distance, blast radius
        const float TR_TNT_R = 82, TR_TNT_S = 34, TR_CHAIN = .14f; // barrel: blast radius, box size, chain delay
        const float TR_DMG = 12; // blast damage to enemies in base-HP units (x the same floor scaling as mkE), slime has 8, dice 14

        readonly Dictionary<Room, List<TrTrap>> trRooms = new(); FloorMap trMap; List<TrTrap> trCur;
        readonly List<TrShot> trShots = new(); readonly List<TrBoom> trBooms = new(); readonly List<TrPend> trPend = new(); readonly Dictionary<Obs, GameObject> trBarrel = new(); // tnt obstacle -> its 3D barrel
        readonly List<Ent> trBombs = new(); readonly List<Vector3> trScorch = new();
        bool trTest;

        float TrDmg() => TR_DMG * 2.5f * HP_UP * (1 + .5f * (floorN - 1)) * HARD[fi()];

        // ---------- placement (hook: Enter, right after Spawn) ----------
        void TrEnter(Room r)
        {
            if (!ET.ContainsKey("bomb")) ET["bomb"] = new EDef { hp = 3, r = 15, sp = 105, c = 2 };
            foreach (var b in trBooms) if (b.l) Destroy(b.l.gameObject);
            trShots.Clear(); trBooms.Clear(); trPend.Clear(); trBombs.Clear(); trScorch.Clear();
            foreach (var o in obs) if (o.k == "tnt") o.done = false;
            if (trMap != map) { trMap = map; trRooms.Clear(); }
            if (trRooms.TryGetValue(r, out trCur) && !trTest) return;
            trRooms[r] = trCur = new List<TrTrap>();
            if (trTest) { TrTestLayout(); return; }
            if (r.cleared || r.type != "fight" || r.theme != null || floorN < 1) return;
            int area = r.w * r.h;
            if (rand < Mathf.Min(.75f, .35f + .1f * (floorN - 1)))
            {
                if (rand < .6f) for (int n = floorN >= 2 && rand < .5f ? 2 : 1; n > 0; n--) TrAddShoe();
            }
            if (rand < .45f)
                TrTntLayout(r); // user: barrels on the floor grid in a regular, mirrored pattern

            if (rand < (floorN == 1 ? .3f : .45f))
                for (int n = 1 + (floorN >= 3 && rand < .5f ? 1 : 0) + (area >= 2 ? 1 : 0); n > 0; n--) { var p = FreeSpot(15, 220); TrAddBomb(p.x, p.y); }
        }
        // free floor spot away from walls, obstacles, spikes, doors, the player, enemies and other traps
        bool TrFree(float x, float y, float rad)
        {
            if (x < L + 70 || x > R - 70 || y < T + 70 || y > B - 70 || HitObsM(x, y, rad + 8) || spk.Any(s => CircRect(x, y, rad + 4, s))) return false;
            if (doors.Any(o => { var q = DoorPos(o); return dist(q.x, q.y, x, y) < 130; }) || dist(px, py, x, y) < 140) return false;
            if (en.Any(e => dist(e.x, e.y, x, y) < e.r + rad + 16)) return false;
            return trCur.All(t => t.k != "plate" || dist(t.x, t.y, x, y) > TR_PLATE_R + rad + 20);
        }
        Vector2? TrSpot(float rad) { for (int i = 0; i < 60; i++) { float x = rnd(L + 70, R - 70), y = rnd(T + 70, B - 70); if (TrFree(x, y, rad)) return new Vector2(x, y); } return null; }
        void TrAddShoe()
        {
            for (int i = 0; i < 30; i++)
            {
                int dir = ri(0, 2); bool ns = dir == 0; float c = ns ? rnd(L + 60, R - 60) : rnd(T + 70, B - 70);
                if (doors.Any(o => (ns ? o.d == "n" : o.d == (dir == 1 ? "w" : "e")) && Mathf.Abs(o.c - c) < 90)) continue;
                float x = ns ? c : dir == 1 ? L : R, y = ns ? T : c;
                if (trCur.Any(t => t.k == "shoe" && dist(t.x, t.y, x, y) < 160) || HitObsM(x + (dir == 1 ? 30 : dir == 2 ? -30 : 0), y + (ns ? 30 : 0), 20)) continue;
                trCur.Add(new TrTrap { k = "shoe", x = x, y = y, dir = dir, per = TR_SHOE_PER, t = rnd(0, 1.6f) }); return;
            }
        }
        // Barrels sit on 40px tile centres, mirrored across both room axes. Patterns are tried in random order; the first
        // whose every tile is free is used whole (a half-placed pattern would break the symmetry), otherwise none.
        static readonly Vector2Int[][] TR_TNT_PAT = {
            new[] { new Vector2Int(3, 3) },                              // four corners
            new[] { new Vector2Int(4, 5) },                              // two short columns at the sides (rows 5-6 of 12)
            new[] { new Vector2Int(8, 3) },                              // a pair by the north wall and one by the south
            new[] { new Vector2Int(3, 3), new Vector2Int(4, 4) },        // diagonal pairs in the corners
            new[] { new Vector2Int(6, 5), new Vector2Int(7, 4) },        // a ring of 8 around the centre
        };
        void TrTntLayout(Room r)
        {
            int W = (int)(CW / TS) * r.w, H = (int)(CH / TS) * r.h; // CW/TS x CH/TS tiles
            foreach (var pat in TR_TNT_PAT.OrderBy(_ => rand))
            {
                var pts = new HashSet<Vector2Int>();
                foreach (var b in pat) { pts.Add(b); pts.Add(new(W - 1 - b.x, b.y)); pts.Add(new(b.x, H - 1 - b.y)); pts.Add(new(W - 1 - b.x, H - 1 - b.y)); }
                var ps = pts.Select(t => new Vector2(L + (t.x + .5f) * TS, T + (t.y + .5f) * TS)).ToList();
                if (ps.All(p => TrFree(p.x, p.y, TR_TNT_S * .75f))) { foreach (var p in ps) TrAddTnt(p.x, p.y); return; }
            }
        }
        void TrAddTnt(float x, float y) => obs.Add(new Obs { k = "tnt", x = x - TR_TNT_S / 2, y = y - TR_TNT_S / 2, w = TR_TNT_S, h = TR_TNT_S });
        void TrAddBomb(float x, float y) { var e = mkE("bomb", x, y); e.ft = TR_BOMB_LIFE; en.Add(e); trBombs.Add(e); }

        // ---------- update (hook: Step, before ProjectileStep) ----------
        void TrStep(float dt)
        {
            if (trCur == null) return;
            bool live = lockRoom;
            foreach (var t in trCur)
            {
                if (!live) { t.t = 0; continue; }
                t.t += dt;
                if (t.t >= t.per)
                {
                    t.t -= t.per; float a0 = t.dir == 0 ? Mathf.PI / 2 : t.dir == 1 ? 0 : Mathf.PI;
                    for (int i = -1; i <= 1; i++) { float a = a0 + i * TR_SHOE_SPREAD; trShots.Add(new TrShot { x = TrShoeMouth(t).x, y = TrShoeMouth(t).y, vx = Mathf.Cos(a) * TR_SHOE_SP, vy = Mathf.Sin(a) * TR_SHOE_SP, rot = a }); }
                    for (int i = 0; i < 6; i++) fx.Add(new Fx { x = TrShoeMouth(t).x, y = TrShoeMouth(t).y, vx = rnd(-80, 80), vy = rnd(-80, 80), t = .2f, c = "#ffd166" });
                }
            }
            foreach (var s in trShots)
            {
                s.x += s.vx * dt; s.y += s.vy * dt; s.rot += dt * 14;
                if (s.x < L || s.x > R || s.y < T || s.y > B || HitObs(s.x, s.y, 3)) { s.dead = true; fx.Add(new Fx { x = s.x, y = s.y, t = .15f, c = "#fbf6ea" }); }
                else if (dist(s.x, s.y, px, py) < 7 + pr - 3 && roll <= 0 && inv <= 0) { s.dead = true; Hurt(); }
            }
            trShots.RemoveAll(s => s.dead);
            // player cards that would enter a barrel this frame set it off (the card is spent)
            foreach (var b in pb)
            {
                if (b.life <= 0 || b.spark || b.orbit) continue;
                float nx = b.x + b.vx * dt, ny = b.y + b.vy * dt;
                foreach (var o in obs) if (o.k == "tnt" && !o.done && (CircRect(nx, ny, 5, o) || CircRect(b.x, b.y, 5, o))) { b.life = 0; TrBlow(o, 0); break; }
            }
            // bombs
            foreach (var e in trBombs.ToArray())
            {
                if (e.dead) { trBombs.Remove(e); TrExplode(e.x, e.y, TR_BOMB_R); continue; } // shot down or caught in a blast: blows at once
                if (e.spawn > 0 || e.stun > 0) continue;
                float d = dist(e.x, e.y, px, py);
                if (d < e.r + pr + 2) { TrPop(e); continue; } // contact
                if (e.mode == "a")
                {
                    e.ft -= dt; float a = aimE(e) + Mathf.Sin(time * 5 + e.x * .1f) * .25f; MvE(e, Mathf.Cos(a) * e.sp, Mathf.Sin(a) * e.sp, dt);
                    if (d < TR_BOMB_ARM || e.ft <= 0) { e.mode = "p"; e.t = TR_BOMB_FUSE; } // UpdE counts e.t down
                }
                else if (e.t <= 0) TrPop(e);
            }
            foreach (var p in trPend.ToArray()) if ((p.t -= dt) <= 0) { trPend.Remove(p); obs.Remove(p.o); if (trBarrel.Remove(p.o, out var bg) && bg) Destroy(bg); TrExplode(p.x, p.y, p.r); }
            foreach (var b in trBooms) { b.t += dt; if (b.l) { b.l.intensity = 7 * Mathf.Clamp01(1 - b.t / .35f); if (b.t > .35f) Destroy(b.l.gameObject); } }
            trBooms.RemoveAll(b => b.t > .6f);
        }
        Vector2 TrShoeMouth(TrTrap t) => t.dir == 0 ? new(t.x, t.y + 14) : t.dir == 1 ? new(t.x + 14, t.y) : new(t.x - 14, t.y);
        void TrPop(Ent e) { trBombs.Remove(e); e.dead = true; en.Remove(e); TrExplode(e.x, e.y, TR_BOMB_R); }
        void TrBlow(Obs o, float delay) { o.done = true; trPend.Add(new TrPend { x = o.x + o.w / 2, y = o.y + o.h / 2, r = TR_TNT_R, t = delay, o = o }); }
        void TrExplode(float x, float y, float rad)
        {
            foreach (var e in en.ToArray()) if (!e.dead && !e.hid && dist(e.x, e.y, x, y) < rad + e.r) HitE(e, TrDmg(), false);
            if (dist(px, py, x, y) < rad + pr - 6) Hurt();
            foreach (var o in obs) if (o.k == "tnt" && !o.done && CircRect(x, y, rad, o)) TrBlow(o, TR_CHAIN);
            // look: light flash, fireball, ring, debris, scorch, small shake
            var l = new GameObject("TrBlast").AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .62f, .28f); l.range = rad / 40f * 3.2f; l.intensity = 7; l.shadows = LightShadows.None;
            l.transform.position = new Vector3(x / 40f, 1.1f, -y / 40f);
            trBooms.Add(new TrBoom { x = x, y = y, r = rad, l = l });
            fx.Add(new Fx { ring = true, x = x, y = y, t = .32f, rc = "#ffd166", rr = rad });
            string[] dc = { "#ffd166", "#ff7a1a", "#c8202c", "#2b2b2b", "#fbf6ea" };
            for (int i = 0; i < 22; i++) { float a = rnd(0, 6.28f), v = rnd(120, 340); fx.Add(new Fx { x = x, y = y, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v, t = rnd(.3f, .55f), c = dc[i % dc.Length], sz = rnd(2, 4) }); }
            trScorch.Add(new Vector3(x, y, rad * .55f)); if (trScorch.Count > 14) trScorch.RemoveAt(0);
            Quake(8, .3f); flash = Mathf.Max(flash, .07f); Sfx("boom");
        }

        // ---------- drawing (hook: Draw, after DrawHz(false); world layer) ----------
        void TrDraw()
        {
            if (trCur == null) return;
            float pu = .5f + .5f * Mathf.Sin(time * 18);
            foreach (var s in trScorch) { cx.fillStyle = "#0000004d"; cx.beginPath(); cx.arc(s.x, s.y, s.z, 0, 7); cx.fill(); cx.fillStyle = "#00000033"; cx.beginPath(); cx.arc(s.x, s.y, s.z * 1.35f, 0, 7); cx.fill(); }
            foreach (var t in trCur) TrDrawShoe(t, pu); /* roulette plate removed (user 2026-12-11) */
            foreach (var o in obs) if (o.k == "tnt") TrDrawTnt(o);
            foreach (var e in trBombs) if (!e.dead) TrDrawBomb(e, pu);
            foreach (var s in trShots)
            {
                cx.fillStyle = "#ff4d6d44"; cx.beginPath(); cx.arc(s.x, s.y, 11, 0, 7); cx.fill();
                cx.save(); cx.translate(s.x, s.y); cx.rotate(s.rot); cx.fillStyle = "#7a1424"; rr(-5, -7, 10, 14, 2); cx.fill(); cx.strokeStyle = "#ffd166"; cx.lineWidth = 1.5f; cx.stroke(); cx.restore();
            }
            foreach (var b in trBooms)
            {
                float k = b.t / .6f;
                if (b.t < .22f) { cx.fillStyle = $"rgba(255,236,170,{.75f * (1 - b.t / .22f):0.###})"; cx.beginPath(); cx.arc(b.x, b.y, b.r * (.55f + 2 * b.t), 0, 7); cx.fill(); } // floor flash
                cx.stand(b.x, b.y); float up = 26 * k, rad = b.r * .45f * (1 - k * .6f);
                cx.globalAlpha = Mathf.Clamp01(1.4f - k * 1.4f);
                cx.fillStyle = "#c8202c"; cx.beginPath(); cx.arc(b.x, b.y - rad - up, rad, 0, 7); cx.fill();
                cx.fillStyle = "#ff7a1a"; cx.beginPath(); cx.arc(b.x, b.y - rad - up - rad * .1f, rad * .72f, 0, 7); cx.fill();
                cx.fillStyle = "#ffe08a"; cx.beginPath(); cx.arc(b.x, b.y - rad - up - rad * .2f, rad * .42f, 0, 7); cx.fill();
                cx.globalAlpha = 1; cx.flat();
            }
        }
        void TrDrawShoe(TrTrap t, float pu)
        {
            float ph = t.t - (t.per - TR_SHOE_WARN); bool warn = lockRoom && ph >= 0;
            if (warn)
            { // aim lines across the floor, the fan the shoe is about to deal
                var m = TrShoeMouth(t); float a0 = t.dir == 0 ? Mathf.PI / 2 : t.dir == 1 ? 0 : Mathf.PI, k = ph / TR_SHOE_WARN;
                cx.strokeStyle = $"rgba(255,77,109,{.25f + .45f * k + .2f * pu:0.###})"; cx.lineWidth = 2;
                for (int i = -1; i <= 1; i++) { float a = a0 + i * TR_SHOE_SPREAD; cx.beginPath(); cx.moveTo(m.x, m.y); cx.lineTo(m.x + Mathf.Cos(a) * 420, m.y + Mathf.Sin(a) * 420); cx.stroke(); }
            }
            float x = t.x, y = t.y, by = t.dir == 0 ? y + 14 : y + 12; // box stands on the floor line just inside the wall
            cx.stand(x, by);
            cx.fillStyle = "#2a140c"; rr(x - 20, by - 30, 40, 30, 5); cx.fill();
            cx.fillStyle = "#6b2a1a"; rr(x - 17, by - 27, 34, 24, 4); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.stroke();
            cx.fillStyle = warn && Mathf.FloorToInt(time * 16) % 2 == 0 ? "#ff3b4e" : "#111"; rr(x - 12, by - 14, 24, 6, 2); cx.fill(); // card slot, flashes before a deal
            cx.fillStyle = "#7a1424"; rr(x - 8, by - 22, 16, 8, 2); cx.fill(); cx.strokeStyle = "#ffd166"; cx.lineWidth = 1; cx.stroke(); // card back peeking out
            cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.arc(x - 13, by - 24, 2, 0, 7); cx.fill(); cx.beginPath(); cx.arc(x + 13, by - 24, 2, 0, 7); cx.fill();
            cx.flat();
        }
        void TrDrawTnt(Obs o)
        {
            float x = o.x + o.w / 2, y = o.y + o.h / 2, w = o.w; bool hot = o.done && Mathf.FloorToInt(time * 30) % 2 == 0;
            if (trBarrel.TryGetValue(o, out var g3) && g3)
            {   // the 3D barrel stands in for the drawing; it flashes white once lit
                foreach (var r in g3.GetComponentsInChildren<Renderer>()) { var mb = new MaterialPropertyBlock(); if (hot) mb.SetColor("_EmissionColor", Color.white * 2); r.SetPropertyBlock(hot ? mb : null); }
                return;
            }
            cx.fillStyle = "#1a0f0a"; rr(o.x - 4, o.y - 4, o.w + 10, o.h + 12, 8); cx.fill(); // covers the default obstacle box
            cx.strokeStyle = "#ff3b4e88"; cx.lineWidth = 2; cx.beginPath(); cx.arc(x, y, w * .62f, 0, 7); cx.stroke();
            float fy = o.y + o.h - 2, bh = 30; cx.stand(x, fy);
            cx.fillStyle = hot ? "#fff" : "#8a1c24"; rr(x - 14, fy - bh, 28, bh, 6); cx.fill();
            cx.fillStyle = hot ? "#fff" : "#c8202c"; rr(x - 11, fy - bh, 22, bh, 5); cx.fill();
            cx.fillStyle = "#e8c15a"; cx.fillRect(x - 14, fy - bh + 5, 28, 3); cx.fillRect(x - 14, fy - 8, 28, 3);
            for (int i = 0; i < 4; i++) { cx.fillStyle = "#fbf6ea"; cx.fillRect(x - 12 + i * 7, fy - bh * .5f - 3, 3, 6); } // chip-edge stripes
            cx.strokeStyle = "#2b2b2b"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(x + 3, fy - bh); cx.quadraticCurveTo(x + 6, fy - bh - 8, x + 10, fy - bh - 6); cx.stroke();
            cx.fillStyle = Mathf.FloorToInt(time * 10 + x) % 2 == 0 ? "#ffd166" : "#ff7a1a"; cx.beginPath(); cx.arc(x + 10, fy - bh - 6, 2.5f, 0, 7); cx.fill();
            cx.flat();
        }
        void TrDrawBomb(Ent e, float pu)
        {
            bool primed = e.mode == "p"; float k = primed ? 1 - Mathf.Clamp01(e.t / TR_BOMB_FUSE) : 0;
            if (primed)
            { // the blast circle, filling up until it goes
                cx.fillStyle = $"rgba(255,50,60,{.1f + .15f * k + .08f * pu:0.###})"; cx.beginPath(); cx.arc(e.x, e.y, TR_BOMB_R, 0, 7); cx.fill();
                cx.fillStyle = $"rgba(255,90,60,{.25f:0.###})"; cx.beginPath(); cx.arc(e.x, e.y, TR_BOMB_R * k, 0, 7); cx.fill();
                cx.strokeStyle = $"rgba(255,80,90,{.6f + .4f * pu:0.###})"; cx.lineWidth = 2.5f; cx.beginPath(); cx.arc(e.x, e.y, TR_BOMB_R, 0, 7); cx.stroke();
            }
            float rate = primed ? 16 : 2 + 8 * (1 - Mathf.Clamp01(e.ft / TR_BOMB_LIFE)); bool blink = Mathf.FloorToInt(time * rate) % 2 == 0 || FlashWhite(e);
            float r = e.r, sw = primed ? 1 + .12f * Mathf.Sin(time * 40) : 1, bx = e.x, byy = e.y - 2; cx.globalAlpha = e.spawn > 0 ? .35f : 1;
            St(e);
            cx.fillStyle = blink && primed ? "#fff" : "#2a1438"; cx.beginPath(); cx.arc(bx, byy, r * sw, 0, 7); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 1.5f; cx.stroke();
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + time * .8f; cx.fillStyle = i % 2 == 0 ? "#c8202c" : "#fbf6ea"; cx.beginPath(); cx.arc(bx + Mathf.Cos(a) * r * .86f * sw, byy + Mathf.Sin(a) * r * .86f * sw, 2.2f, 0, 7); cx.fill(); } // chip edge
            cx.fillStyle = blink ? "#ff3b4e" : "#fbf6ea"; cx.beginPath(); cx.arc(bx - 4, byy - 3, 2.4f, 0, 7); cx.fill(); cx.beginPath(); cx.arc(bx + 4, byy - 3, 2.4f, 0, 7); cx.fill(); // eyes
            cx.strokeStyle = "#ff3b4e"; cx.lineWidth = 2; cx.beginPath(); cx.arc(bx, byy + 1, 5, .3f, Mathf.PI - .3f); cx.stroke(); // grin
            cx.fillStyle = "#7a1424"; cx.beginPath(); cx.moveTo(bx - 7, byy - r + 1); cx.lineTo(bx - 12, byy - r - 9); cx.lineTo(bx - 1, byy - r - 2); cx.fill(); // jester cap points
            cx.fillStyle = "#2f7fd8"; cx.beginPath(); cx.moveTo(bx + 7, byy - r + 1); cx.lineTo(bx + 12, byy - r - 9); cx.lineTo(bx + 1, byy - r - 2); cx.fill();
            cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(bx, byy - r); cx.lineTo(bx + 2, byy - r - 8); cx.stroke(); // fuse
            float sp = 2.5f + (blink ? 1.5f : 0); cx.fillStyle = blink ? "#ffd166" : "#ff7a1a"; cx.beginPath(); cx.arc(bx + 2, byy - r - 9, sp, 0, 7); cx.fill();
            cx.globalAlpha = 1; cx.flat();
        }

        // ---------- -trapshot test ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TrHook()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-trapshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause
            new GameObject("TrShot").AddComponent<TrShotRunner>().pre = a[i + 1];
        }
        class TrShotRunner : MonoBehaviour
        {
            public string pre;
            System.Collections.IEnumerator Start() { yield return new WaitForSeconds(1); yield return FindFirstObjectByType<CardDungeon>().TrTestRun(pre); }
        }
        void TrTestLayout()
        {
            en.Clear(); px = CXM; py = CYM + 60;
            trCur.Add(new TrTrap { k = "shoe", x = CXM + 120, y = T, dir = 0, per = TR_SHOE_PER, t = 2.0f });
            trCur.Add(new TrTrap { k = "shoe", x = L, y = CYM + 110, dir = 1, per = TR_SHOE_PER, t = .6f });
            foreach (var (x, y) in new[] { (CXM + 170, CYM - 10), (CXM + 220, CYM + 20), (CXM + 270, CYM - 15), (CXM + 230, CYM + 80) }) TrAddTnt(x, y);
            en.Add(mkE("slime", CXM + 250, CYM + 130)); en[0].spawn = 0; en[0].sp = 0;
            TrAddBomb(CXM - 300, CYM - 170); TrAddBomb(CXM - 280, CYM + 170); TrAddBomb(CXM + 200, CYM - 170);
            foreach (var e in trBombs) e.spawn = .1f;
        }
        System.Collections.IEnumerator TrTestRun(string pre)
        {
            NewRun(); msg = null;
            for (float w = 0; modal == "debt" && w < 14; w += .1f) yield return new WaitForSeconds(.1f);
            if (modal == "debt") modal = null;
            yield return new WaitForSeconds(.5f);
            var r = map.list.FirstOrDefault(q => q.type == "fight" && q.theme == null && q.w == 1 && q.h == 1) ?? map.list.First(q => q.type == "fight");
            r.cleared = false; god = true; trTest = true; Enter(r, null); trTest = false; msg = null;
            Time.captureFramerate = 30; int n = 0;
            for (int f = 0; f < 30 * 6; f++)
            {
                if (f == 24) Fire(Mathf.Atan2(CYM - 10 - py, CXM + 170 - px)); // throw a card at the first barrel
                if (f % 2 == 0) ScreenCapture.CaptureScreenshot(pre + "_" + (n++).ToString("000") + ".png");
                yield return null;
            }
            Application.Quit();
        }
    }
}
