// Card Dungeon — stage 2: enemies, enemy bullets, boss patterns, hazards, basic pickups.
// Ported from the prototype (ET, BOSS, TELE, mkE, spawn, hitE, killE, PAT, updHz, drawHz, bossUpd, updE, drawE, drawBoss).
// Items beyond chips / hearts / keys / stairs (item pedestals, card packs, shops) come in stage 3.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CardDungeon
{
    public class Ent
    {
        public string k, mode = "a", name, cur, sub, ds;
        public float x, y, r, sp, hp, mhp, t, spawn, stun, vx, vy, bt, et = 2, dx, dy, kx, ky, ic, hd, cs, orb, la, fl, da, blen, stk;
        public float burn, bd; public int face, burst, hits, n, gen, bi, pc, sym = -1, spc, di, wh, bn;
        public bool elite, cursed, hid, hitW, dead, boss, twin;
        public Ent par;
        // boss
        public string[] pat; public float pt, sa, tx, ty, tele, tm, ta, grog, gn, gx, ft, dtm, bvx, bvy, tt; public bool dir;
    }
    public class EBul { public float x, y, vx, vy, r, hom, life = float.NaN; public string c; public bool chip, dead; public List<float> tail; }
    public class Hz { public string k; public float x, y, w, h, t, tm, life, cx, cy, r, a, va; public int o; public List<(float x, float y, float r)> safe; public Ent e; public bool dead; }
    public class Item { public string k; public float x, y; public int v = 1, price, left, reward; public float anim = -1; public bool block, used, fromPack; public object group; public string wheel, pt; public Relic rel; public Equipment a; public Holding card; public Obs ob; }
    public class Txt { public float x, y, t, vy; public string s, c; public bool num; }

    public partial class CardDungeon
    {
        class EDef { public float hp, r, sp; public int c; }
        static readonly Dictionary<string, EDef> ET = new()
        {
            ["slime"] = new() { hp = 8, r = 13, sp = 75, c = 1 }, ["ball"] = new() { hp = 7, r = 10, sp = 170, c = 1 }, ["dice"] = new() { hp = 14, r = 15, sp = 90, c = 2 },
            ["archer"] = new() { hp = 10, r = 13, sp = 80, c = 2 }, ["spear"] = new() { hp = 12, r = 13, sp = 60, c = 2 }, ["turret"] = new() { hp = 16, r = 16, sp = 0, c = 2 },
            ["stack"] = new() { hp = 14, r = 16, sp = 55, c = 2 }, ["vault"] = new() { hp = 1, r = 17, sp = 42, c = 3 }, ["mage"] = new() { hp = 12, r = 13, sp = 0, c = 3 }, ["hat"] = new() { hp = 18, r = 15, sp = 28, c = 3 }, ["rabbit"] = new() { hp = 4, r = 8, sp = 150, c = 0 },
            ["bat"] = new() { hp = 5, r = 11, sp = 120, c = 1 }, ["dart"] = new() { hp = 6, r = 8, sp = 380, c = 2 },
            ["wisp"] = new() { hp = 11, r = 12, sp = 70, c = 2 }, ["bball"] = new() { hp = 1, r = 16, sp = 115, c = 1 }, ["sniper"] = new() { hp = 10, r = 13, sp = 85, c = 3 },
        };
        class BDef { public string n; public float hp, r; public string[] pat, p2; public bool twin; }
        static readonly BDef[] BOSS = {
            new() { n = "탐욕의 간부 맘몬", hp = 255, r = 34, pat = new[] { "fan", "deal", "ringGap", "drops", "spikeRows" }, p2 = new[] { "fan2", "cross", "laser", "finale", "deal" } },
            new() { n = "성반의 간부 벨리알", hp = 300, r = 36, pat = new[] { "slot", "lanes", "rain", "drops" }, p2 = new[] { "wall", "safeZone", "laser", "lanes" } },
            new() { n = "쌍둥이 간부 레비·아단", hp = 170, r = 26, pat = new[] { "dash", "dring", "bounceDash", "pincer" }, p2 = new[] { "multiDash", "pincer", "spikeCheck" }, twin = true },
            new() { n = "성창의 간부 바알", hp = 410, r = 34, pat = new[] { "multiDash", "trailDash", "chipStorm", "spiral", "drops" }, p2 = new[] { "wall", "cross", "summon", "safeZone", "chipStorm" } },
            new() { n = "왕관의 간부 아스모", hp = 580, r = 40, pat = new[] { "deal", "ringGap", "chipStorm", "slot", "lanes", "spikeRows", "drops", "laser", "summon" }, p2 = new[] { "wall", "cross", "safeZone", "finale", "multiDash", "spikeRing", "pincer" } },
        };
        static readonly Dictionary<string, float> TELE = new() { ["spikeRows"] = .4f, ["spikeCheck"] = .4f, ["spikeRing"] = .3f, ["drops"] = .35f, ["safeZone"] = .4f, ["laser"] = .3f, ["summon"] = .6f, ["finale"] = .9f, ["multiDash"] = .3f, ["bounceDash"] = .3f, ["trailDash"] = .3f };
        static readonly float[] HARD = { 1, 1, 1.4f, 1.8f, 2.2f }, BUD = { 1, 1, 1.35f, 1.5f, 1.7f }, ELM = { 0, 0, .25f, .35f, .45f }, AGG = { 1, 1, 1.15f, 1.25f, 1.35f }, BHP = { 1, 1, 1.3f, 1.5f, 1.7f };
        int fi() => Mathf.Min(4, floorN - 1);
        // user balance change (2026-12-10): base attack 5 -> 80 so one card adds less; monsters scaled up to match.
        // HP_UP 6 keeps early hits-to-kill close to before (old ~13 dmg vs new ~88 with the first card).
        const float ATK_BASE = 80, HP_UP = 6;
        static readonly float[] BOSS_MUL = { 1, 5, 10, 15, 20 }; // boss HP vs floor 1: x5 floor 2, x10 floor 3, then +5 per floor

        List<Ent> en = new(); List<EBul> eb = new(); List<Hz> hz = new(); List<Item> items = new();
        int kills; float shake, shA, shT, flash, hurtV;
        Item nearItem;

        static float dist(float ax, float ay, float bx, float by) => Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        float aimE(Ent e) => Mathf.Atan2(py - e.y, px - e.x);
        static float wrap(float d) { while (d > Mathf.PI) d -= 2 * Mathf.PI; while (d < -Mathf.PI) d += 2 * Mathf.PI; return d; }

        Ent mkE(string k, float x, float y, bool elite = false)
        {
            var b = ET[k]; float sc = 2.5f * HP_UP * (1 + .5f * (floorN - 1)) * HARD[fi()];
            var e = new Ent { k = k, x = x, y = y, r = b.r, sp = b.sp, hp = b.hp * sc, t = rnd(.5f, 1.5f), spawn = .6f, face = ri(1, 6) };
            if (k == "ball") { float a = (ri(0, 3) * 90 + 45) * Mathf.Deg2Rad; // user: DVD-logo style, always 45° diagonals (wall bounces flip one axis, so it stays diagonal)
 e.vx = Mathf.Cos(a) * b.sp; e.vy = Mathf.Sin(a) * b.sp; }
            if (k == "bball") { e.hits = 3; e.dx = rand < .5f ? 1 : -1; e.dy = rand < .5f ? 1 : -1; e.n = ri(1, 75); }
            if (k == "vault") { e.hits = 3; e.t = rnd(1.5f, 2.5f); }
            if (k == "mage") e.t = rnd(.8f, 1.6f);
            if (k == "hat") e.t = rnd(1.5f, 2.5f);
            if (k == "bat") { e.t = rnd(1, 1.8f); e.orb = rnd(0, 6.28f); }
            if (k == "dart") { float a = rnd(0, 6.28f); e.vx = Mathf.Cos(a) * b.sp; e.vy = Mathf.Sin(a) * b.sp; e.t = rnd(1.2f, 2); }
            if (k == "wisp") { e.t = rnd(1.2f, 2.2f); e.orb = rnd(0, 6.28f); }
            if (k == "sniper") { e.t = rnd(1.5f, 2.5f); }
            if (elite) { e.elite = true; e.r *= 1.85f; e.hp *= 4; e.sp *= .85f; }
            if (!elite && rand < .01f) e.cursed = true;
            e.mhp = e.hp; return e;
        }
        Vector2? NearFree(float x0, float y0, float rad)
        {
            x0 = Mathf.Max(L + rad, Mathf.Min(R - rad, x0)); y0 = Mathf.Max(T + rad, Mathf.Min(B - rad, y0));
            for (int d = 0; d <= 600; d += 10) for (int a = 0; a < 16; a++)
                {
                    float x = x0 + Mathf.Cos(a * .3927f) * d, y = y0 + Mathf.Sin(a * .3927f) * d;
                    if (x > L + rad + 4 && x < R - rad - 4 && y > T + rad + 4 && y < B - rad - 4 && !HitObsM(x, y, rad + 3)) return new Vector2(x, y);
                    if (d == 0) break;
                }
            return null;
        }
        Vector2 FreeSpot(float rad, float minD)
        {
            for (int i = 0; i < 80; i++) { var p = new Vector2(rnd(L + 30, R - 30), rnd(T + 30, B - 30)); if (!HitObsM(p.x, p.y, rad + 4) && !spk.Any(s => CircRect(p.x, p.y, rad, s)) && dist(p.x, p.y, px, py) > minD) return p; }
            return NearFree(rnd(L + 60, R - 60), rnd(T + 60, B - 60), rad + 4) ?? new Vector2(CXM, CYM);
        }
        void Spawn(Room r)
        {
            int f = floorN;
            string[] pool = f == 1 ? new[] { "slime", "dice", "archer", "ball", "stack", "bat" } : f == 2 ? new[] { "slime", "dice", "archer", "ball", "spear", "turret", "stack", "vault", "mage", "bat", "dart", "wisp", "sniper" } : new[] { "slime", "dice", "archer", "ball", "spear", "turret", "archer", "turret", "spear", "stack", "vault", "mage", "hat", "bat", "dart", "wisp", "sniper", "sniper", "wisp" };
            if (r.type == "boss")
            {
                var b = BOSS[f - 1]; float sc = 2.5f * HP_UP * BOSS_MUL[Mathf.Clamp(f - 1, 0, BOSS_MUL.Length - 1)]; int n = b.twin ? 2 : 1;
                for (int i = 0; i < n; i++) { var e = new Ent { k = "boss", bi = f - 1, name = BossName(f), x = n == 2 ? CXM + (i == 1 ? 120 : -120) : CXM, y = T + 110, r = b.r, hp = b.hp * sc * BossHpMul, t = 1.5f, spawn = .8f, pat = b.pat, boss = true, face = ri(1, 6), tx = CXM, ty = CYM }; e.mhp = e.hp; en.Add(e); }
                return;
            }
            if (r.theme == "bingo") { for (int i = 0; i < 5; i++) { var p = FreeSpot(18, 160); en.Add(mkE("bball", p.x, p.y)); } return; }
            int area = r.w * r.h; int bud = Mathf.RoundToInt((f * 2 + 3) * (area >= 4 ? 2.8f : area >= 2 ? 1.8f : 1) * BUD[fi()]);
            var elites = new[] { "dice", "archer", "turret", "spear", "slime" };
            if (r.type == "fight") { int ne = (rand < ELM[fi()] ? 1 : 0) + (area >= 2 && rand < ELM[fi()] ? 1 : 0); while (ne-- > 0) { var p = FreeSpot(30, 220); en.Add(mkE(pick(elites), p.x, p.y, true)); bud -= 4; } }
            if (r.type == "elite") { var p = FreeSpot(30, 220); en.Add(mkE(pick(elites), p.x, p.y, true)); bud = Mathf.CeilToInt(bud / 2f); }
            while (bud > 0) { var k = pick(pool); var p = FreeSpot(ET[k].r, 200); en.Add(mkE(k, p.x, p.y)); bud -= ET[k].c; }
        }

        // ---------- combat ----------
        void Quake(float a, float t) { if (shake <= 0 || a >= shA * (shake / (shT == 0 ? 1 : shT))) { shA = a; shT = t; shake = t; } }
        void Shoot(Ent e, float a, float sp, string col = null, float r = 0)
        {
            float s = sp * .72f * (1 + .04f * (floorN - 1));
            eb.Add(new EBul { x = e.x + Mathf.Cos(a) * (e.r * .8f), y = e.y + Mathf.Sin(a) * (e.r * .8f), vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s, r = (r == 0 ? 6 : r) * (e.cursed ? 1.1f : 1), c = col ?? "#ff4d6d" });
        }
        void Ring(Ent e, int n, float sp, float off, string col = null) { for (int i = 0; i < n; i++) Shoot(e, off + i * Mathf.PI * 2 / n, sp, col); }
        void Fan(Ent e, float a, int n, float spr, float sp, string col = null) { for (int i = 0; i < n; i++) Shoot(e, a + (n > 1 ? (i / (n - 1f) - .5f) * spr : 0), sp, col); }
        void HitE(Ent e, float d, bool direct)
        {
            if (e.dead || e.hid) return;
            if (e.k == "bball") { if (!direct || e.ic > 0) return; e.ic = .06f; e.hits--; e.fl = .12f; float a = Mathf.Atan2(e.y - py, e.x - px); e.kx += Mathf.Cos(a) * 300; e.ky += Mathf.Sin(a) * 300; e.dx = Mathf.Cos(a) < 0 ? -1 : 1; e.dy = Mathf.Sin(a) < 0 ? -1 : 1; if (e.hits <= 0) KillE(e); return; }
            if (e.k == "vault") { if (!direct || e.ic > 0) return; e.ic = .25f; e.hits--; e.fl = .12f; texts.Add(new Txt { s = e.hits > 0 ? "-1" : "파괴", x = e.x, y = e.y - e.r - 8, t = .45f, c = "#ffd166" }); if (e.hits <= 0) KillE(e); return; }
            if (e.boss && e.grog > 0) d *= 1.5f;
            e.hp -= d; e.fl = .12f; dmgTotal += d; if (d > dmgMax) dmgMax = d; /* ending stats (Debt.cs) */
            if (direct) { if (e.hp > 0) HitFeelFx(e, d, false); if (fx.Count < 300) texts.Add(new Txt { num = true, s = Mathf.RoundToInt(d).ToString(), x = e.x + rnd(-8, 8), y = e.y - e.r - 4, vy = -40, t = .5f, c = d >= st.dmg * 1.9f ? "#ffd166" : "#fff" }); }
            else if (d > 0 && e.hp > 0 && e.burn <= 0) HitFeelFx(e, d, false);
            if (e.hp <= 0) KillE(e);
        }
        // reward drops step off props, prop-items (wheels, tables, machines) and each other: nearest free spot on rings around the drop
        void SpreadDrops(int first)
        {
            bool Taken(float x, float y, int self)
            {
                if (x < L + 30 || x > R - 30 || y < T + 40 || y > B - 30 || HitObsM(x, y, 30)) return true;
                for (int i = 0; i < items.Count; i++) { if (i == self) continue; var o = items[i]; float rr2 = o.k is "dicet" or "pachi" or "twheel" ? 75 : i < self ? 46 : 0; if (rr2 > 0 && dist(x, y, o.x, o.y) < rr2) return true; }
                return false;
            }
            for (int i = first; i < items.Count; i++)
            {
                var it = items[i]; if (!Taken(it.x, it.y, i)) continue;
                for (float d = 50; d <= 260; d += 30) { bool done = false; for (int k = 0; k < 12 && !done; k++) { float a = k * Mathf.PI / 6, x = it.x + Mathf.Cos(a) * d, y = it.y + Mathf.Sin(a) * d; if (!Taken(x, y, i)) { it.x = x; it.y = y; done = true; } } if (done) break; }
            }
        }
        void KillE(Ent e)
        {
            e.dead = true; en.Remove(e); kills++;
            HitFeelFx(e, 0, true);
            if (e.boss) { if (!en.Any(x => x.boss)) { flash = .55f; foreach (var b in eb) if (fx.Count < 400) fx.Add(new Fx { x = b.x, y = b.y, t = .25f, c = "#ffd166", sz = 2.5f }); eb.Clear(); hz.Clear(); held.Clear(); } return; } // user: the last boss down clears every bullet and hazard
            MarkBingo(e);
            if (e.k == "bball") return;
            if (e.k == "stack" && e.gen < 2) { for (int i = 0; i < 2; i++) { float a = rnd(0, 6.28f); var c = mkE("stack", e.x + Mathf.Cos(a) * 12, e.y + Mathf.Sin(a) * 12); c.gen = e.gen + 1; c.r = e.r * .72f; c.hp = c.mhp = e.mhp * .45f; c.sp = e.sp * 1.3f; c.spawn = .15f; c.cursed = e.cursed; en.Add(c); } }
            float cr = rand; int n = (cr < .01f * st.chipM ? 3 : cr < .03f * st.chipM ? 1 : 0) + (e.elite ? (rand < .5f ? 1 : 0) + ri(0, 1) : 0); /* user: chip drops cut to 1/5 (was .05/.15 and elite 4-7) */
            n = Mathf.Min(n, CHIP_PILE_MAX); for (int i = 0; i < n; i++) items.Add(new Item { k = "chip", x = e.x + rnd(-14, 14), y = e.y + rnd(-14, 14) });
            if (rand < (e.cursed ? .25f : .005f)) items.Add(new Item { k = "key", x = e.x + 8, y = e.y + 8 });
            if (rand < st.heartP) items.Add(new Item { k = "heart", v = rand < .25f ? 2 : 1, x = e.x, y = e.y });
        }
        void RoomClear()
        {
            var r = room; int first = items.Count; r.cleared = true; lockRoom = false; Sync3D(); Sfx("unlock"); charge = Mathf.Min(active.charge, charge + 1);
            if (r.type == "fight")
            {
                float x = rand;
                if (x < .08f) items.Add(new Item{k="pack",pt="item",x=CXM,y=CYM});
                else if (x < .44f) { for (int i = 0; i < 1; i++) items.Add(new Item { k = "chip", x = CXM + rnd(-50, 50), y = CYM + rnd(-40, 40) }); }
                else if (x >= .44f && x < .50f) items.Add(new Item { k = "heart", x = CXM, y = CYM });
                else if (x < .62f) items.Add(HellItem(CXM, CYM)); /* 12%: hell stat item (Relics.cs) */
                if (rand < (r.w * r.h >= 2 ? .1f : .04f)) items.Add(new Item { k = "key", x = CXM + 46, y = CYM + 40 });
                if (!firstFightPack)
                { // user change: the pack takes the centre, this clear's other drops step aside so nothing overlaps
                    firstFightPack = true;
                    for (int i = first; i < items.Count; i++) if (Mathf.Abs(items[i].x - CXM) < 70 && Mathf.Abs(items[i].y - CYM) < 60) items[i].x += items[i].x < CXM ? -110 : 110;
                    items.Add(new Item { k = "pack", pt = "basic", x = CXM, y = CYM });
                }
            }
            ThemeClear();
            if (r.type == "elite") { items.Add(NewItem("pack", CXM-60,CYM)); items.Add(new Item{k="pack",pt="item",x=CXM+60,y=CYM}); if (rand < .35f) items.Add(new Item { k = "key", x = CXM + 90, y = CYM + 90 }); }
            if (r.type == "boss" && DebtBossClear()) { r.items = items; return; } /* Debt.cs: last stage ends the run here, no stairs */
            if (r.type == "boss") { items.Add(new Item{k="pack",pt="relic",x=CXM-130,y=CYM}); /* relics drop from bosses only */ items.Add(NewItem("pack",CXM-40,CYM)); items.Add(new Item { k = "stairs", x = CXM + 80, y = CYM }); if (rand < .5f) items.Add(new Item { k = "key", x = CXM - 40, y = CYM + 80 }); if (floorN < 5 && rand < .5f && AddRoulette()) Banner("천사상의 방이 열렸다!"); else Toast("보스 처치! 계단으로 내려가자"); }
            ChestFromClear(r, first); /* Chest.cs: this clear's drops go into one chest (user 2026-12-12) */
            SpreadDrops(first); ClearFx(first); r.items = items;
        }

        // ---------- boss patterns ----------
        void AddSpikeRect(float x, float y, float w, float h) { if (w > 4 && h > 4) hz.Add(new Hz { k = "spike", x = x, y = y, w = w, h = h, t = .8f, tm = .8f, life = .6f }); }
        void AddSpikeC(float x, float y, float r) => hz.Add(new Hz { k = "spike", cx = Mathf.Max(L + r, Mathf.Min(R - r, x)), cy = Mathf.Max(T + r, Mathf.Min(B - r, y)), r = r, t = .8f, tm = .8f, life = .6f });
        static float SegD(float px, float py, float x1, float y1, float x2, float y2) { float dx = x2 - x1, dy = y2 - y1, l = dx * dx + dy * dy; if (l == 0) l = 1; float u = Mathf.Clamp01(((px - x1) * dx + (py - y1) * dy) / l); return dist(px, py, x1 + u * dx, y1 + u * dy); }
        void MvE(Ent e, float vx, float vy, float dt)
        {
            float nx = e.x + vx * dt; if (!Blocked(nx, e.y, e.r, false)) e.x = nx; else e.hitW = true;
            float ny = e.y + vy * dt; if (!Blocked(e.x, ny, e.r, false)) e.y = ny; else e.hitW = true;
        }
        bool Pat(string p, Ent e, bool ph, float dt)
        {
            switch (p)
            {
                case "fan": if (e.pc < 3 && e.pt >= e.pc * .45f) { Fan(e, e.pc == 0 ? e.ta : aimE(e), ph ? 9 : 7, 1f, 190, "#ffffff"); e.pc++; } return e.pc >= 3 && e.pt > 1.3f;
                case "fan2": if (e.pc < 4 && e.pt >= e.pc * .32f) { Fan(e, (e.pc == 0 ? e.ta : aimE(e)) + (e.pc % 2 == 1 ? .15f : -.15f), 5, .7f, 210); e.pc++; } return e.pc >= 4 && e.pt > 1.5f;
                case "ring": if (e.pc < 3 && e.pt >= e.pc * .6f) { Ring(e, ph ? 22 : 18, 150, e.pc * .2f); e.pc++; } return e.pc >= 3 && e.pt > 1.9f;
                case "spiral": if (e.pt >= e.pc * .11f && e.pt < 2.6f) { e.sa += .3f; Shoot(e, e.sa, 170); Shoot(e, e.sa + Mathf.PI, 170); if (ph) Shoot(e, e.sa + Mathf.PI / 2, 170); e.pc++; } return e.pt > 3;
                case "rain": if (e.pt >= e.pc * (ph ? .1f : .14f) && e.pt < 2.2f) { eb.Add(new EBul { x = rnd(L + 10, R - 10), y = T + 4, vx = 0, vy = rnd(110, 150), r = 7, c = "#45d07a", chip = true }); e.pc++; } return e.pt > 2.6f;
                case "cross": if (e.pt >= e.pc * .16f && e.pt < 2.4f) { int n = ph ? 6 : 4; for (int i = 0; i < n; i++) Shoot(e, e.sa + i * Mathf.PI * 2 / n, 150, "#b57cff"); e.sa += .12f; e.pc++; } return e.pt > 2.8f;
                case "wall": { int w = ph ? 3 : 2; if (e.pc < w && e.pt >= e.pc * 1.2f) { float g = rnd(L + 80, R - 80); for (float x = L + 15; x < R; x += 34) if (Mathf.Abs(x - g) > 58) eb.Add(new EBul { x = x, y = T + 4, vx = 0, vy = 115, r = 7, c = "#45d07a", chip = true }); e.pc++; } return e.pc >= w && e.pt > w * 1.2f + .4f; }
                case "dring": if (e.pc == 0) { e.face = ri(1, 6); e.pc = 1; } if (e.pc == 1 && e.pt > .5f) { Ring(e, e.face * 2 + 4, 150, rnd(0, 6)); e.pc = 2; } return e.pt > 1.1f;
                case "dash":
                    if (e.pc == 0) { e.da = aimE(e); e.pc = 1; }
                    if (e.pc == 1 && e.pt > .55f) { e.pc = 2; e.hitW = false; }
                    if (e.pc == 2) { MvE(e, Mathf.Cos(e.da) * 480, Mathf.Sin(e.da) * 480, 1 / 60f); if (e.hitW || e.pt > 1.3f) { Ring(e, 10, 140, rnd(0, 6)); e.pc = 3; } }
                    return e.pc == 3 && e.pt > 1.3f;
                case "spikeRows":
                    {
                        int n = 8; float bh = (B - T) / n, gap = ph ? .24f : .32f;
                        if (e.pc == 0) { e.dir = rand < .5f; e.gx = rnd(L + 120, R - 120); e.pc = 1; }
                        while (e.pc - 1 < n && e.pt >= (e.pc - 1) * gap) { int k = e.pc - 1, idx = e.dir ? k : n - 1 - k; float y = T + idx * bh; e.gx = Mathf.Max(L + 90, Mathf.Min(R - 90, e.gx + rnd(-70, 70))); AddSpikeRect(L, y, e.gx - 65 - L, bh); AddSpikeRect(e.gx + 65, y, R - e.gx - 65, bh); e.pc++; }
                        return e.pc > n && e.pt > n * gap + 1.5f;
                    }
                case "spikeCheck":
                    {
                        float S = 80;
                        if (e.pc < 2 && e.pt >= e.pc * 1.5f) { int i = 0; for (float x = L; x < R; x += S, i++) { int j = 0; for (float y = T; y < B; y += S, j++) if ((i + j) % 2 == e.pc % 2) AddSpikeRect(x, y, Mathf.Min(S, R - x), Mathf.Min(S, B - y)); } e.pc++; }
                        return e.pc >= 2 && e.pt > 3.1f;
                    }
                case "spikeRing":
                    {
                        int w = ph ? 4 : 3;
                        if (e.pc < w && e.pt >= e.pc * .75f) { AddSpikeC(px, py, 42); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + e.pc * .5f; AddSpikeC(px + Mathf.Cos(a) * 100, py + Mathf.Sin(a) * 100, 34); } e.pc++; }
                        return e.pc >= w && e.pt > w * .75f + 1.4f;
                    }
                case "drops":
                    {
                        int n = ph ? 12 : 8;
                        if (e.pc < n && e.pt >= e.pc * .25f) { bool aim = e.pc % 3 == 0; float x = aim ? px + rnd(-30, 30) : rnd(L + 40, R - 40), y = aim ? py + rnd(-30, 30) : rnd(T + 40, B - 40); hz.Add(new Hz { k = "drop", x = Mathf.Max(L + 20, Mathf.Min(R - 20, x)), y = Mathf.Max(T + 20, Mathf.Min(B - 20, y)), r = 40, t = 1, tm = 1, o = ri(0, 2) }); e.pc++; }
                        return e.pc >= n && e.pt > n * .25f + 1.3f;
                    }
                case "safeZone":
                    if (e.pc == 0)
                    {
                        var sf = new List<(float, float, float)>(); float a = rnd(0, 6.28f), d = rnd(90, 180);
                        sf.Add((Mathf.Max(L + 60, Mathf.Min(R - 60, px + Mathf.Cos(a) * d)), Mathf.Max(T + 60, Mathf.Min(B - 60, py + Mathf.Sin(a) * d)), 62));
                        for (int i = 0; i < 2; i++) sf.Add((rnd(L + 70, R - 70), rnd(T + 70, B - 70), 62));
                        hz.Add(new Hz { k = "zone", safe = sf, t = 1.5f, tm = 1.5f, life = .5f }); e.pc = 1;
                    }
                    return e.pt > 2.4f;
                case "laser":
                    if (e.pc == 0) { e.pc = 1; int n = ph ? 2 : 1; float a0 = aimE(e) + (rand < .5f ? .5f : -.5f), sp = (rand < .5f ? 1 : -1) * .85f; for (int i = 0; i < n; i++) hz.Add(new Hz { k = "laser", e = e, a = a0 + i * Mathf.PI, va = sp, t = .9f, tm = .9f, life = 2.2f, w = 18 }); }
                    return e.pt > 3.3f;
                case "summon":
                    if (e.pc == 0) { e.pc = 1; if (en.Count < 8) { int n = ph ? 4 : 3; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var m = mkE(pick(new[] { "slime", "ball", "stack" }), Mathf.Max(L + 30, Mathf.Min(R - 30, e.x + Mathf.Cos(a) * (e.r + 40))), Mathf.Max(T + 30, Mathf.Min(B - 30, e.y + Mathf.Sin(a) * (e.r + 40)))); m.spawn = .9f; en.Add(m); } } }
                    return e.pt > 1.2f;
                case "finale":
                    if (e.pt < 4)
                    {
                        e.ft -= dt; if (e.ft <= 0) { e.ft = .1f; e.sa += .27f; for (int i = 0; i < 4; i++) Shoot(e, e.sa + i * Mathf.PI / 2, 150, "#ff7ac8"); }
                        if (e.pc < 4 && e.pt >= e.pc * 1) { Ring(e, 14, 120, e.pc * .22f, "#ffffff"); e.pc++; }
                    }
                    if (e.pt >= 4.6f) { e.gn = 3; Quake(8, .5f); return true; }
                    return false;
                case "multiDash":
                    if (e.pc == 0) { e.di = 0; e.ds = "a"; e.dtm = .5f; e.da = aimE(e); e.pc = 1; e.wh = 0; }
                    if (e.pc == 1)
                    {
                        e.dtm -= dt;
                        if (e.ds == "a") { if (e.dtm > .15f) e.da = aimE(e); if (e.dtm <= 0) { e.ds = "d"; e.dtm = .75f; e.hitW = false; } }
                        else { MvE(e, Mathf.Cos(e.da) * 520, Mathf.Sin(e.da) * 520, dt); if (e.hitW || e.dtm <= 0) { if (e.hitW) { e.wh++; Quake(6, .25f); Ring(e, 8, 130, rnd(0, 6)); } e.di++; if (e.di >= 3) { e.pc = 2; e.pt = 0; if (e.wh > 0) e.gn = 3; } else { e.ds = "a"; e.dtm = .38f; } } }
                    }
                    return e.pc == 2 && e.pt > .3f;
                case "bounceDash":
                    if (e.pc == 0) { e.da = aimE(e); e.pc = 1; e.bn = 0; e.dtm = .6f; }
                    if (e.pc == 1) { e.dtm -= dt; if (e.dtm > .15f) e.da = aimE(e); if (e.dtm <= 0) { e.pc = 2; e.bvx = Mathf.Cos(e.da) * 430; e.bvy = Mathf.Sin(e.da) * 430; e.dtm = 3; } }
                    if (e.pc == 2)
                    {
                        e.dtm -= dt; float nx = e.x + e.bvx * dt; if (Blocked(nx, e.y, e.r, false)) { e.bvx *= -1; e.bn++; Ring(e, 6, 120, rnd(0, 6)); Quake(5, .2f); } else e.x = nx;
                        float ny = e.y + e.bvy * dt; if (Blocked(e.x, ny, e.r, false)) { e.bvy *= -1; e.bn++; Ring(e, 6, 120, rnd(0, 6)); Quake(5, .2f); } else e.y = ny;
                        if (e.bn >= (ph ? 6 : 4) || e.dtm <= 0) { e.pc = 3; e.pt = 0; e.gn = 3; }
                    }
                    return e.pc == 3 && e.pt > .2f;
                case "trailDash":
                    {
                        int w = ph ? 3 : 2;
                        if (e.pc == 0) { e.di = 0; e.ds = "a"; e.dtm = .55f; e.pc = 1; }
                        if (e.pc == 1)
                        {
                            e.dtm -= dt;
                            if (e.ds == "a") { if (e.dtm > .15f) e.da = aimE(e); if (e.dtm <= 0) { e.ds = "d"; e.dtm = .8f; e.hitW = false; e.tt = 0; } }
                            else
                            {
                                MvE(e, Mathf.Cos(e.da) * 480, Mathf.Sin(e.da) * 480, dt); e.tt -= dt; if (e.tt <= 0) { e.tt = .045f; eb.Add(new EBul { x = e.x, y = e.y, vx = rnd(-12, 12), vy = rnd(-12, 12), r = 6, c = "#ff9f1c", life = 1.6f }); }
                                if (e.hitW || e.dtm <= 0) { e.di++; if (e.di >= w) { e.pc = 2; e.pt = 0; } else { e.ds = "a"; e.dtm = .45f; } }
                            }
                        }
                        return e.pc == 2 && e.pt > .6f;
                    }
                case "slot":
                    if (e.pc == 0) { e.pc = 1; e.sym = -1; }
                    if (e.pc == 1 && e.pt > 1) { e.sym = ri(0, 2); e.pc = 2; e.pt = 0; e.sub = new[] { new[] { "fan", "drops" }, new[] { "ring", "spikeCheck" }, new[] { "spiral", "spiral" } }[e.sym][ri(0, 1)]; e.spc = 0; }
                    if (e.pc == 2) { int sv = e.pc; e.pc = e.spc; bool d = Pat(e.sub, e, ph, 1 / 60f); e.spc = e.pc; e.pc = sv; if (d) e.pc = 3; }
                    return e.pc == 3;
            }
            return Pat2(p, e, ph, dt); // BossPatterns.cs
        }
        void UpdHz(float dt)
        {
            foreach (var h in hz)
            {
                if (h.k == "laser" && (h.e.dead || !en.Contains(h.e))) { h.dead = true; continue; }
                if (h.t > 0)
                {
                    h.t -= dt; if (h.k == "laser") h.a += h.va * dt * .15f;
                    if (h.t <= 0 && h.k == "zone") Quake(7, .4f);
                    if (h.t <= 0 && h.k == "drop")
                    {
                        Quake(h.o == 2 ? 9 : 6, .3f); for (int i = 0; i < 12; i++) fx.Add(new Fx { x = h.x, y = h.y, vx = rnd(-160, 160), vy = rnd(-160, 160), t = .45f, c = "#c9b48a" }); fx.Add(new Fx { ring = true, x = h.x, y = h.y, t = .35f });
                        if (dist(px, py, h.x, h.y) < h.r + pr - 2) Hurt(); if (h.o == 2) Ring(new Ent { x = h.x, y = h.y, r = 8 }, 6, 110, rnd(0, 6), "#e8c15a"); h.dead = true;
                    }
                    continue;
                }
                h.life -= dt; if (h.life <= 0) { h.dead = true; continue; }
                if (h.k == "spike") { bool on = h.r > 0 ? dist(px, py, h.cx, h.cy) < h.r + pr - 4 : CircRect(px, py, pr - 4, new Obs { x = h.x, y = h.y, w = h.w, h = h.h }); if (on) Hurt(); }
                else if (h.k == "zone") { if (!h.safe.Any(c => dist(px, py, c.x, c.y) < c.r - pr * .5f)) Hurt(); }
                else if (h.k == "laser") { h.a += h.va * dt; float Lg = dist(L, T, R, B); if (SegD(px, py, h.e.x, h.e.y, h.e.x + Mathf.Cos(h.a) * Lg, h.e.y + Mathf.Sin(h.a) * Lg) < h.w / 2 + pr - 3) Hurt(); }
            }
            hz.RemoveAll(h => h.dead);
        }
        void BossUpd(Ent e, float dt)
        {
            bool ph = e.hp < e.mhp / 2;
            if (e.grog > 0) { e.grog -= dt; return; }
            if (e.cur == null)
            {
                e.t -= dt * (ph ? 1.5f : 1);
                if (dist(e.x, e.y, e.tx, e.ty) < 10) { e.tx = rnd(L + 80, R - 80); e.ty = rnd(T + 70, B - 140); }
                float a = Mathf.Atan2(e.ty - e.y, e.tx - e.x); MvE(e, Mathf.Cos(a) * 60, Mathf.Sin(a) * 60, dt);
                if (e.t <= 0) { var b = BOSS[e.bi]; e.cur = pick(ph && b.p2 != null ? e.pat.Concat(b.p2).ToArray() : e.pat); e.pt = 0; e.pc = 0; e.tele = e.tm = TELE.TryGetValue(e.cur, out var tv) ? tv : (ph ? .6f : .85f); e.ta = aimE(e); }
                return;
            }
            if (e.tele > 0) { e.tele -= dt; e.ta = aimE(e); return; }
            e.pt += dt;
            if (Pat(e.cur, e, ph, dt)) { e.cur = null; e.sym = -1; BossAfter(e, ph); if (e.gn > 0) { e.grog = e.gn; e.gn = 0; texts.Add(new Txt { s = "그로기!", x = e.x, y = e.y - e.r - 14, t = 1, c = "#ffd166" }); } }
        }
        void UpdE(Ent e, float dt)
        {
            if (e.fl > 0) e.fl -= dt;
            if (e.ic > 0) e.ic -= dt;
            if (e.spawn > 0) { e.spawn -= dt; return; }
            if (e.stun > 0) { e.stun -= dt; return; }
            if (e.k == "boss") { BossUpd(e, dt); return; }
            e.t -= dt; float a = aimE(e), d = dist(e.x, e.y, px, py);
            switch (e.k)
            {
                case "slime": case "stack": MvE(e, Mathf.Cos(a) * e.sp, Mathf.Sin(a) * e.sp, dt); break;
                case "wisp":
                    {
                        e.orb += dt * .8f; float tx = px + Mathf.Cos(e.orb) * 230, ty = py + Mathf.Sin(e.orb) * 170, ta = Mathf.Atan2(ty - e.y, tx - e.x);
                        if (e.mode == "a") { MvE(e, Mathf.Cos(ta) * e.sp, Mathf.Sin(ta) * e.sp, dt); if (e.t <= 0 && d < 520) { e.mode = "b"; e.t = .6f; } }
                        else if (e.mode == "b") { if (e.t <= 0) { int n = e.elite || rand < .45f ? 2 : 1; for (int i = 0; i < n; i++) { float aa = a + (n > 1 ? (i == 1 ? .5f : -.5f) : 0) + Mathf.PI * (rand < .5f ? .15f : -.15f); int s0 = eb.Count; Shoot(e, aa, 165, "#b57cff", 7); if (eb.Count > s0) { var bb = eb[s0]; bb.hom = 1.6f; bb.life = 3.5f; bb.tail = new(); } } e.mode = "a"; e.t = rnd(2.4f, 3.2f); } }
                        break;
                    }
                case "sniper":
                    {
                        int want = d < 330 ? -1 : d > 470 ? 1 : 0; float pa = want == 0 ? a + Mathf.PI / 2 : a;
                        if (e.mode == "a") { float m = want == 0 ? .5f : want; MvE(e, Mathf.Cos(pa) * e.sp * m, Mathf.Sin(pa) * e.sp * m, dt); if (e.t <= 0 && d < 700) { e.mode = "b"; e.t = 1.2f; e.la = a; } }
                        if (e.mode == "b" || e.mode == "c") e.blen = BeamLen(e, 10);
                        if (e.mode == "b") { float df = wrap(a - e.la); e.la += Mathf.Max(-2.2f * dt, Mathf.Min(2.2f * dt, df)); if (e.t <= 0) { e.mode = "c"; e.t = .35f; } }
                        else if (e.mode == "c") { if (e.t <= 0) { e.mode = "d"; e.t = .16f; float c0 = Mathf.Cos(e.la), s0 = Mathf.Sin(e.la); float len = BeamLen(e, 8); e.blen = len; float rx = px - e.x, ry = py - e.y, proj = rx * c0 + ry * s0, perp = Mathf.Abs(rx * s0 - ry * c0); if (proj > 0 && proj < len && perp < pr + 5) Hurt(); } }
                        else if (e.mode == "d") { if (e.t <= 0) { e.mode = "a"; e.t = rnd(2.6f, 3.4f); } }
                        break;
                    }
                case "bat":
                    if (e.mode == "a") { e.orb += dt * 1.1f; float tx = px + Mathf.Cos(e.orb) * 170, ty = py + Mathf.Sin(e.orb) * 120, ta = Mathf.Atan2(ty - e.y, tx - e.x); MvE(e, Mathf.Cos(ta) * e.sp, Mathf.Sin(ta) * e.sp, dt); if (e.t <= 0 && d < 460) { e.mode = "b"; e.t = .45f; e.da = a; } }
                    else if (e.mode == "b") { e.da = a; if (e.t <= 0) { e.mode = "c"; e.t = Mathf.Min(1.2f, (d + 130) / 420); e.hitW = false; } }
                    else { MvE(e, Mathf.Cos(e.da) * 420, Mathf.Sin(e.da) * 420, dt); if (e.t <= 0 || e.hitW) { e.mode = "a"; e.t = rnd(1.2f, 1.9f); e.orb = Mathf.Atan2(e.y - py, e.x - px); } }
                    break;
                case "dart":
                    if (e.mode == "a") { float ox = e.x, oy = e.y; e.x += e.vx * dt; if (Blocked(e.x, e.y, e.r, false)) { e.x = ox; e.vx *= -1; } e.y += e.vy * dt; if (Blocked(e.x, e.y, e.r, false)) { e.y = oy; e.vy *= -1; } if (e.t <= 0) { e.mode = "b"; e.t = .35f; } }
                    else { float sp = ET["dart"].sp; e.da = a; if (e.t <= 0) { e.vx = Mathf.Cos(a) * sp; e.vy = Mathf.Sin(a) * sp; e.mode = "a"; e.t = rnd(1.6f, 2.4f); } }
                    break;
                case "rabbit":
                    if (e.mode == "a") { if (e.t <= 0) { e.mode = "b"; e.t = .28f; e.da = a + rnd(-.5f, .5f); } }
                    else { MvE(e, Mathf.Cos(e.da) * e.sp * 1.6f, Mathf.Sin(e.da) * e.sp * 1.6f, dt); if (e.t <= 0) { e.mode = "a"; e.t = rnd(.35f, .6f); } }
                    break;
                case "bball":
                    {
                        float v = e.sp * .7071f, nx = e.x + (e.dx * v + e.kx) * dt, ny = e.y + (e.dy * v + e.ky) * dt;
                        if (nx - e.r < L) { nx = L + e.r; e.dx = 1; e.kx = Mathf.Abs(e.kx) * .6f; } else if (nx + e.r > R) { nx = R - e.r; e.dx = -1; e.kx = -Mathf.Abs(e.kx) * .6f; }
                        if (ny - e.r < T) { ny = T + e.r; e.dy = 1; e.ky = Mathf.Abs(e.ky) * .6f; } else if (ny + e.r > B) { ny = B - e.r; e.dy = -1; e.ky = -Mathf.Abs(e.ky) * .6f; }
                        e.x = nx; e.y = ny; float f = Mathf.Exp(-3 * dt); e.kx *= f; e.ky *= f; break;
                    }
                case "vault":
                    if (e.mode == "a") { MvE(e, Mathf.Cos(a) * e.sp, Mathf.Sin(a) * e.sp, dt); if (e.t <= 0) { e.mode = "b"; e.t = .7f; } }
                    else if (e.t <= 0) { Ring(e, 8, 140, rnd(0, 6), "#9fb3c8"); e.mode = "a"; e.t = 3.2f; }
                    break;
                case "mage":
                    if (e.mode == "a") { if (e.t <= 0) { e.mode = "v"; e.t = .35f; } }
                    else if (e.mode == "v")
                    {
                        e.hid = e.t < .25f;
                        if (e.t <= 0)
                        {
                            for (int i = 0; i < 30; i++) { float an = rnd(0, 6.28f), rr2 = rnd(160, 260), qx = px + Mathf.Cos(an) * rr2, qy = py + Mathf.Sin(an) * rr2; if (qx > L + 30 && qx < R - 30 && qy > T + 30 && qy < B - 30 && !HitObsM(qx, qy, e.r + 4)) { e.x = qx; e.y = qy; break; } }
                            e.hid = false; e.mode = "w"; e.t = .65f; e.ta = aimE(e);
                        }
                    }
                    else if (e.mode == "w") { if (e.t <= 0) { Fan(e, e.ta, e.elite ? 5 : 3, .5f, 170, "#b57cff"); e.mode = "a"; e.t = rnd(1.4f, 2); } }
                    break;
                case "hat":
                    MvE(e, Mathf.Cos(a + 1.3f) * e.sp, Mathf.Sin(a + 1.3f) * e.sp, dt);
                    if (e.mode == "a") { if (e.t <= 0) { e.mode = "b"; e.t = .6f; } }
                    else if (e.t <= 0) { int n = en.Count(o => o.k == "rabbit" && o.par == e); if (n < 3) { var r2 = mkE("rabbit", e.x, e.y - 6); r2.par = e; r2.spawn = .1f; r2.t = .2f; en.Add(r2); } e.mode = "a"; e.t = 4; }
                    break;
                case "ball": { float ox = e.x, oy = e.y; e.x += e.vx * dt; if (Blocked(e.x, e.y, e.r, false)) { e.x = ox; e.vx *= -1; } e.y += e.vy * dt; if (Blocked(e.x, e.y, e.r, false)) { e.y = oy; e.vy *= -1; } break; }
                case "dice":
                    if (e.mode == "a") { MvE(e, e.vx, e.vy, dt); if (e.t <= 0) { e.mode = "b"; e.t = .75f; e.face = ri(1, 6); } }
                    else if (e.t <= 0) { Ring(e, e.face + 2, 150, rnd(0, 6), "#ffd166"); e.mode = "a"; e.t = rnd(1.4f, 2.2f); float b = rnd(0, 6.28f); e.vx = Mathf.Cos(b) * e.sp; e.vy = Mathf.Sin(b) * e.sp; }
                    break;
                case "spear":
                    if (e.mode == "a") { MvE(e, Mathf.Cos(a) * e.sp, Mathf.Sin(a) * e.sp, dt); if (e.t <= 0 && d < 420) { e.mode = "b"; e.t = .6f; e.da = a; } }
                    else if (e.mode == "b") { if (e.t <= 0) { e.mode = "c"; e.t = .45f; e.hitW = false; } }
                    else if (e.mode == "c") { MvE(e, Mathf.Cos(e.da) * 440, Mathf.Sin(e.da) * 440, dt); if (e.t <= 0 || e.hitW) { e.mode = "a"; e.t = rnd(1, 1.6f); } }
                    break;
                case "archer":
                    {
                        int s = d < 200 ? -1 : d > 310 ? 1 : 0; float pa = a + (s == 0 ? Mathf.PI / 2 : 0), m = s == 0 ? .6f : s;
                        MvE(e, Mathf.Cos(pa) * e.sp * m, Mathf.Sin(pa) * e.sp * m, dt);
                        if (e.t <= 0) { Shoot(e, a, 210); if (e.elite) Fan(e, a, 3, .5f, 210); e.t = 2.1f; }
                        break;
                    }
                case "turret":
                    if (e.t <= 0) { e.burst = 3; e.t = 2.8f; }
                    e.bt -= dt; if (e.burst > 0 && e.bt <= 0) { Shoot(e, a, 230, "#ff9f1c"); e.burst--; e.bt = .15f; }
                    break;
            }
            if (e.elite) { e.et -= dt; if (e.et <= 0) { Ring(e, 10, 120, rnd(0, 6), "#e8c15a"); e.et = 3.5f; } }
        }
        float BeamLen(Ent e, float stepL)
        {
            float c0 = Mathf.Cos(e.la), s0 = Mathf.Sin(e.la), ln = 0;
            for (; ln < 1400; ln += stepL) { float qx = e.x + c0 * ln, qy = e.y + s0 * ln; if (qx < L || qx > R || qy < T || qy > B || HitObs(qx, qy, 2)) break; }
            return ln;
        }

        // ---------- per-frame combat update (called from Step) ----------
        void CombatStep(float dt)
        {
            if (flash > 0) flash -= dt; if (shake > 0) shake -= dt; if (hurtV > 0) hurtV -= dt;

            foreach (var e in en.ToList()) { UpdE(e, e.boss ? dt : dt * AGG[fi()] * (e.cursed ? 1.1f : 1)); if (!e.dead && e.spawn <= 0 && dist(e.x, e.y, px, py) < e.r + pr - 3) Hurt(); }
            HeldStep(dt);
            foreach (var b in eb)
            {
                if (b.hom > 0) { float sp = Mathf.Sqrt(b.vx * b.vx + b.vy * b.vy), cu = Mathf.Atan2(b.vy, b.vx), df = wrap(Mathf.Atan2(py - b.y, px - b.x) - cu), na = cu + Mathf.Max(-b.hom * dt, Mathf.Min(b.hom * dt, df)); b.vx = Mathf.Cos(na) * sp; b.vy = Mathf.Sin(na) * sp; b.tail.Add(b.x); b.tail.Add(b.y); if (b.tail.Count > 12) b.tail.RemoveRange(0, 2); }
                b.x += b.vx * dt; b.y += b.vy * dt;
                if (!float.IsNaN(b.life) && (b.life -= dt) <= 0) { b.dead = true; continue; }
                if (b.x < L || b.x > R || b.y < T || b.y > B || (!b.chip && HitObs(b.x, b.y, 2))) b.dead = true;
                else if (dist(b.x, b.y, px, py) < b.r + pr - 3) { if (roll <= 0 && inv <= 0) { b.dead = true; Hurt(); } }
            }
            eb.RemoveAll(b => b.dead);
            UpdHz(dt);
            foreach (var e in en)
            {
                if (e.dead || e.hid) continue; bool o = e.x < L || e.x > R || e.y < T || e.y > B;
                if (!o && !HitObsM(e.x, e.y, Mathf.Min(e.r * .6f, 14))) { e.stk = 0; continue; }
                e.stk += dt; if (e.stk < .4f) continue;
                var q = NearFree(e.x, e.y, e.r); if (q != null) { e.x = q.Value.x; e.y = q.Value.y; e.vx = -e.vx; e.vy = -e.vy; } e.stk = 0;
            }
            if (lockRoom && en.Count == 0) RoomClear();
            ThemeStep(dt);
            // pickups
            ChestTick(dt); /* Chest.cs */
            nearItem = null; float nd = 1e9f;
            foreach (var it in items.ToList())
            {
                float d = dist(it.x, it.y, px, py);
                if (it.k == "chip" && d < 90 && d > 1) { it.x += (px - it.x) / d * 260 * dt; it.y += (py - it.y) / d * 260 * dt; }
                bool auto = it.k == "chip" || (it.price == 0 && (it.k == "heart" || it.k == "soul" || it.k == "key"));
                if (auto) { if (d < 22) { if (!it.block) Touch(it); } else if (d > 34) it.block = false; }
                else if (ChestDone(it)) continue;
                else if (d < (it.k == "chest" ? 60 : it.k == "stairs" ? 50 : it.k is "dicet" or "pachi" or "twheel" ? 62 : 44) && d < nd) { nd = d; nearItem = it; }
            }
            if (nearItem != null && Input.GetKeyDown(KeyCode.E)) Touch(nearItem);
            foreach (var t in texts) { t.t -= dt; t.y += t.vy * dt; }
            texts.RemoveAll(t => t.t <= 0);
        }
        readonly List<Txt> texts = new();
        void NextFloor()
        {
            if (floorN >= 5) { if (DebtGate()) return; EndRun(true); return; } // Debt.cs: unpaid debt -> hidden stage first
            DebtFloorChange(); floorN++; items = new(); NewFloor();
        }

        // ---------- drawing ----------
        void Pips(float x, float y, float s, int n, string col)
        {
            int[][] P2 = n switch { 1 => new[] { new[] { 0, 0 } }, 2 => new[] { new[] { -1, -1 }, new[] { 1, 1 } }, 3 => new[] { new[] { -1, -1 }, new[] { 0, 0 }, new[] { 1, 1 } }, 4 => new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { 1, 1 } }, 5 => new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { 0, 0 }, new[] { -1, 1 }, new[] { 1, 1 } }, _ => new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { -1, 0 }, new[] { 1, 0 }, new[] { -1, 1 }, new[] { 1, 1 } } };
            cx.fillStyle = col; foreach (var p in P2) { cx.beginPath(); cx.arc(x + p[0] * s * .3f, y + p[1] * s * .3f, s * .1f, 0, 7); cx.fill(); }
        }
        void DrawItem(Item it)
        {
            float bob = Mathf.Sin(time * 3 + it.x) * 3;
            if (it.k == "chip") { cx.stand(it.x, it.y + 6); Pix(PX_BLOOD, it.x - 7, it.y - 14 + bob * .5f, 1.6f, PAL_BLOOD); cx.flat(); return; } /* user: floor blood = the HUD blood drop */
            if (it.k == "key") { cx.stand(it.x, it.y + 8); DrawKey(it.x, it.y - 4 + bob, 1.6f); cx.flat(); return; }
            if (it.k == "heart") { cx.stand(it.x, it.y + 6); cx.fillStyle = "#e0414b"; HeartPath(it.x, it.y - 9 + bob, it.v == 1 ? 14 : 20); cx.flat(); return; }
            DrawItemRest(it, bob);
            if (it.k == "stairs") { cx.fillStyle = "#000"; rr(it.x - 26, it.y - 26, 52, 52, 6); cx.fill(); for (int i = 0; i < 4; i++) { cx.fillStyle = "#3b1f12"; cx.fillRect(it.x - 22 + i * 4, it.y - 20 + i * 11, 44 - i * 8, 8); } cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.strokeRect(it.x - 26, it.y - 26, 52, 52); Label("다음 층", it.x, it.y + 42, "#e8c15a"); }
        }
        void DrawHz(bool top)
        {
            float pu = .5f + .5f * Mathf.Sin(time * 18);
            foreach (var h in hz)
            {
                if (!top)
                {
                    if (h.k == "spike")
                    {
                        if (h.t > 0)
                        {
                            float k = 1 - h.t / h.tm; cx.fillStyle = $"rgba(255,60,80,{.12f + .25f * k + .12f * pu:0.###})"; cx.strokeStyle = $"rgba(255,90,100,{.4f + .4f * k:0.###})"; cx.lineWidth = 2;
                            if (h.r > 0) { cx.beginPath(); cx.arc(h.cx, h.cy, h.r, 0, 7); cx.fill(); cx.stroke(); } else { cx.fillRect(h.x, h.y, h.w, h.h); cx.strokeRect(h.x + 1, h.y + 1, h.w - 2, h.h - 2); }
                        }
                        else
                        {
                            cx.fillStyle = "#00000066"; if (h.r > 0) { cx.beginPath(); cx.arc(h.cx, h.cy, h.r, 0, 7); cx.fill(); } else cx.fillRect(h.x, h.y, h.w, h.h);
                            cx.fillStyle = "#d9d9e0"; float S = 20, x0 = h.r > 0 ? h.cx - h.r : h.x, y0 = h.r > 0 ? h.cy - h.r : h.y, w = h.r > 0 ? h.r * 2 : h.w, hh = h.r > 0 ? h.r * 2 : h.h;
                            for (float x = x0 + 2; x < x0 + w - S / 2; x += S) for (float y = y0 + 2; y < y0 + hh - S / 2; y += S) { if (h.r > 0 && dist(x + S / 2, y + S / 2, h.cx, h.cy) > h.r) continue; cx.beginPath(); cx.moveTo(x + 2, y + S - 2); cx.lineTo(x + S / 2, y + 2); cx.lineTo(x + S - 2, y + S - 2); cx.fill(); }
                        }
                    }
                    else if (h.k == "drop")
                    {
                        float k = 1 - h.t / h.tm; cx.fillStyle = $"rgba(0,0,0,{.2f + .4f * k:0.###})"; cx.beginPath(); cx.ellipse(h.x, h.y, h.r * (.35f + .65f * k), h.r * (.35f + .65f * k) * .55f, 0, 0, 7); cx.fill();
                        cx.strokeStyle = $"rgba(255,77,109,{.3f + .5f * pu:0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.ellipse(h.x, h.y, h.r, h.r * .55f, 0, 0, 7); cx.stroke();
                    }
                    else if (h.k == "zone")
                    {
                        // the prototype fills the room minus the safe circles (evenodd); here: room tint, then safe circles cleared to a green tint
                        cx.fillStyle = h.t > 0 ? $"rgba(255,40,70,{.1f + .2f * (1 - h.t / h.tm) + .08f * pu:0.###})" : "rgba(255,200,80,.55)"; cx.fillRect(L, T, R - L, B - T);
                        foreach (var c in h.safe) { cx.fillStyle = "rgba(20,60,40,.55)"; cx.beginPath(); cx.arc(c.x, c.y, c.r, 0, 7); cx.fill(); cx.strokeStyle = "#7dffb0"; cx.lineWidth = 3; cx.beginPath(); cx.arc(c.x, c.y, c.r, 0, 7); cx.stroke(); }
                    }
                }
                else
                {
                    if (h.k == "drop" && h.t < .45f)
                    {
                        float fy = h.y - (h.t / .45f) * 260; cx.save(); cx.translate(h.x, fy); cx.stand(h.x, h.y);
                        if (h.o == 0) { cx.strokeStyle = "#e8c15a"; cx.lineWidth = 3; cx.beginPath(); cx.moveTo(0, -60); cx.lineTo(0, -14); cx.stroke(); cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.moveTo(-26, -6); cx.lineTo(26, -6); cx.lineTo(16, -18); cx.lineTo(-16, -18); cx.fill(); for (int i = -2; i <= 2; i++) { cx.fillStyle = "#fff6c8"; cx.beginPath(); cx.arc(i * 11, 0, 4, 0, 7); cx.fill(); } }
                        else if (h.o == 1) { string[] cc = { "#d23b3b", "#eee", "#2f7fd8", "#45d07a", "#eee" }; for (int i = 0; i < 5; i++) { cx.fillStyle = cc[i]; cx.beginPath(); cx.ellipse(0, -i * 6, 18, 7, 0, 0, 7); cx.fill(); cx.strokeStyle = "#0005"; cx.lineWidth = 1; cx.stroke(); } }
                        else { cx.fillStyle = "#4b5563"; rr(-22, -34, 44, 40, 5); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.stroke(); cx.beginPath(); cx.arc(0, -14, 8, 0, 7); cx.stroke(); }
                        cx.flat(); cx.restore();
                    }
                    else if (h.k == "laser")
                    {
                        float Lg = dist(L, T, R, B) * 1.2f, x2 = h.e.x + Mathf.Cos(h.a) * Lg, y2 = h.e.y + Mathf.Sin(h.a) * Lg;
                        if (h.t > 0) { cx.strokeStyle = $"rgba(255,80,110,{.35f + .4f * pu:0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(h.e.x, h.e.y); cx.lineTo(x2, y2); cx.stroke(); }
                        else { cx.strokeStyle = "rgba(255,60,90,.55)"; cx.lineWidth = h.w + 10; cx.beginPath(); cx.moveTo(h.e.x, h.e.y); cx.lineTo(x2, y2); cx.stroke(); cx.strokeStyle = "#fff"; cx.lineWidth = h.w * .45f; cx.beginPath(); cx.moveTo(h.e.x, h.e.y); cx.lineTo(x2, y2); cx.stroke(); }
                    }
                }
            }
        }
        void St(Ent e) => cx.stand(e.x, e.y + e.r * .85f);
        void DrawE(Ent e)
        {
            if (!(e.fl > 0)) { DrawE0(e, false); return; }
            float k = e.fl / .12f, j = 2.6f * k; cx.save(); cx.translate(rnd(-j, j), rnd(-j * .6f, j * .6f)); DrawE0(e, false);
            cx.globalAlpha = .75f * Mathf.Min(1, k); cx.fillStyle = "#fff"; cx.beginPath(); cx.arc(e.x, e.y, e.r * 1.02f, 0, 7); cx.fill(); cx.globalAlpha = 1; cx.restore();
        }
        void DrawE0(Ent e, bool inner)
        {
            if (e.elite && !inner) { DrawE0(e, true); cx.strokeStyle = "#ff2a3a"; cx.lineWidth = 2.5f; cx.globalAlpha = .7f + .3f * Mathf.Sin(time * 6); cx.beginPath(); cx.arc(e.x, e.y, e.r + 3, 0, 7); cx.stroke(); cx.globalAlpha = 1; return; }
            float a = e.spawn > 0 ? .35f : 1; cx.globalAlpha = a;
            bool wh = FlashWhite(e);
            if (e.cursed) { cx.fillStyle = "rgba(90,16,112,.38)"; cx.beginPath(); cx.arc(e.x, e.y, e.r + 10 + Mathf.Sin(time * 4) * 2, 0, 7); cx.fill(); cx.strokeStyle = "#b84dff"; cx.lineWidth = 2; cx.beginPath(); cx.arc(e.x, e.y, e.r + 9, -time * 2, -time * 2 + 7); cx.stroke(); }
            cx.hideStand = EnemySprite(e, out _); // body drawn by the pixel sprite
            St(e); // body stands up from its feet (Canvas2D.stand); tell lines below drop back to the floor with flat()
            switch (e.k)
            {
                case "bat":
                    {
                        float fl = Mathf.Sin(time * (e.mode == "c" ? 30 : 14)) * 6; bool tell = e.mode == "b";
                        cx.flat(); BatShadow(e); if (tell) { cx.strokeStyle = "#ff4d6d88"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(e.da) * 220, e.y + Mathf.Sin(e.da) * 220); cx.stroke(); } St(e);
                        break; // body: bat_fly sprite (BatMonster.cs)
                    }
                case "dart":
                    {
                        float an = e.mode == "b" ? e.da : Mathf.Atan2(e.vy, e.vx);
                        cx.flat(); if (e.mode == "b") { cx.strokeStyle = "#ffd16699"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(an) * 180, e.y + Mathf.Sin(an) * 180); cx.stroke(); } St(e);
                        cx.save(); cx.translate(e.x, e.y); cx.rotate(an); cx.strokeStyle = "#ffffff40"; cx.lineWidth = 3; if (e.mode == "a") { cx.beginPath(); cx.moveTo(-10, 0); cx.lineTo(-30, 0); cx.stroke(); }
                        cx.fillStyle = wh ? "#fff" : "#c8202c"; cx.beginPath(); cx.moveTo(14, 0); cx.lineTo(-6, -4); cx.lineTo(-6, 4); cx.closePath(); cx.fill();
                        cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.moveTo(-6, 0); cx.lineTo(-13, -7); cx.lineTo(-10, 0); cx.lineTo(-13, 7); cx.closePath(); cx.fill(); cx.restore(); break;
                    }
                case "wisp":
                    {
                        bool tell = e.mode == "b"; float bob = Mathf.Sin(time * 5 + e.x) * 3, y = e.y + bob;
                        if (tell) { cx.fillStyle = $"rgba(181,124,255,{.25f + .25f * Mathf.Sin(time * 30):0.###})"; cx.beginPath(); cx.arc(e.x, y, e.r + 10 * (1 - e.t / .6f), 0, 7); cx.fill(); }
                        cx.fillStyle = wh ? "#fff" : "#e9d8ff"; cx.beginPath(); cx.ellipse(e.x - 9, y - 2, 8, 4, -.5f + Mathf.Sin(time * 20) * .4f, 0, 7); cx.fill(); cx.beginPath(); cx.ellipse(e.x + 9, y - 2, 8, 4, .5f - Mathf.Sin(time * 20) * .4f, 0, 7); cx.fill();
                        cx.fillStyle = wh ? "#fff" : "#6b3fa0"; cx.beginPath(); cx.arc(e.x, y, e.r * .75f, 0, 7); cx.fill();
                        cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2.5f; cx.beginPath(); cx.moveTo(e.x + 4, y + 4); cx.lineTo(e.x + 12, y + 14); cx.stroke(); cx.fillStyle = "#fff"; cx.beginPath(); cx.arc(e.x + 3, y + 3, 2.5f, 0, 7); cx.fill();
                        cx.fillStyle = "#fff"; cx.beginPath(); cx.arc(e.x - 3, y - 2, 1.8f, 0, 7); cx.fill(); cx.beginPath(); cx.arc(e.x + 3, y - 2, 1.8f, 0, 7); cx.fill(); break;
                    }
                case "sniper":
                    {
                        cx.flat(); if (e.mode == "b" || e.mode == "c") { bool lk = e.mode == "c"; float L2 = e.blen > 0 ? e.blen : 900; cx.strokeStyle = lk ? (Mathf.FloorToInt(time * 24) % 2 == 1 ? "#ffffff" : "#ff3b4e") : "rgba(255,59,78,.45)"; cx.lineWidth = lk ? 2.5f : 1; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(e.la) * L2, e.y + Mathf.Sin(e.la) * L2); cx.stroke(); } St(e);
                        cx.flat(); if (e.mode == "d") { cx.strokeStyle = "rgba(255,80,90,.9)"; cx.lineWidth = 10 * (e.t / .16f) + 2; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(e.la) * e.blen, e.y + Mathf.Sin(e.la) * e.blen); cx.stroke(); cx.strokeStyle = "#fff"; cx.lineWidth = 2; cx.stroke(); } St(e);
                        float s = e.r / 13; cx.save(); cx.translate(e.x, e.y); cx.fillStyle = wh ? "#fff" : "#1c1c22"; rr(-10 * s, -12 * s, 20 * s, 26 * s, 4); cx.fill(); cx.fillStyle = "#fbf6ea"; rr(-4 * s, -12 * s, 8 * s, 10 * s, 2); cx.fill(); cx.fillStyle = "#c8202c"; cx.beginPath(); cx.moveTo(0, -2 * s); cx.lineTo(-3 * s, 2 * s); cx.lineTo(3 * s, 2 * s); cx.fill();
                        cx.fillStyle = "#16161a"; cx.fillRect(-11 * s, -17 * s, 22 * s, 4 * s); cx.fillRect(-7 * s, -23 * s, 14 * s, 7 * s);
                        float an = e.mode == "a" ? aimE(e) : e.la; cx.strokeStyle = "#9aa0aa"; cx.lineWidth = 3.5f * s; cx.beginPath(); cx.moveTo(Mathf.Cos(an) * 6 * s, Mathf.Sin(an) * 6 * s); cx.lineTo(Mathf.Cos(an) * 30 * s, Mathf.Sin(an) * 30 * s); cx.stroke();
                        cx.fillStyle = "#ff3b4e"; cx.beginPath(); cx.arc(Mathf.Cos(an) * 30 * s, Mathf.Sin(an) * 30 * s, 2.2f * s, 0, 7); cx.fill(); cx.restore(); break;
                    }
                case "bball":
                    {
                        string c = new[] { "#2d6fd1", "#d0303c", "#fbf6ea", "#45d07a", "#e8c15a" }[Mathf.Min(4, (e.n - 1) / 15)]; cx.fillStyle = wh ? "#fff" : "#fbf6ea"; cx.beginPath(); cx.arc(e.x, e.y, e.r, 0, 7); cx.fill(); cx.fillStyle = c; cx.beginPath(); cx.arc(e.x, e.y, e.r * .62f, 0, 7); cx.fill(); cx.fillStyle = "#fff"; cx.beginPath(); cx.arc(e.x, e.y, e.r * .4f, 0, 7); cx.fill();
                        cx.fillStyle = "#16161a"; cx.font = "900 11px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText(e.hits, e.x, e.y + 1); break;
                    }
                case "slime": case "ball":
                    {
                        if (e.k == "slime") break; // body: chip_slime sprite
                        string c = e.k == "ball" ? "#fafafa" : "#2f7fd8"; cx.fillStyle = wh ? "#fff" : c; cx.beginPath(); cx.arc(e.x, e.y, e.r, 0, 7); cx.fill(); cx.strokeStyle = e.k == "ball" ? "#c8202c" : "#fff"; cx.lineWidth = 3;
                        for (int i = 0; i < 8; i++) { float a0 = time * 3 + i * Mathf.PI / 4; cx.beginPath(); cx.arc(e.x, e.y, e.r * .72f, a0, a0 + .45f); cx.stroke(); } // dashed ring
                        if (e.k == "slime") { cx.fillStyle = "#111"; cx.beginPath(); cx.arc(e.x - 4, e.y - 2, 2.2f, 0, 7); cx.fill(); cx.beginPath(); cx.arc(e.x + 4, e.y - 2, 2.2f, 0, 7); cx.fill(); }
                        break;
                    }
                case "dice":
                    {
                        if (e.mode == "b") { cx.fillStyle = "#ffd16655"; cx.beginPath(); cx.arc(e.x, e.y, e.r + 6, 0, 7); cx.fill(); }
                        break; // body: dice_5 sprite
                    }
                case "spear": case "archer":
                    {
                        bool red = e.k == "archer"; cx.save(); cx.translate(e.x, e.y);
                        cx.flat(); if (e.k == "spear" && e.mode == "b") { cx.strokeStyle = "#ff4d6d88"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(0, 0); cx.lineTo(Mathf.Cos(e.da) * 200, Mathf.Sin(e.da) * 200); cx.stroke(); } St(e);
                        float s = e.r / 13; cx.fillStyle = wh ? "#fff" : "#fbf6ea"; rr(-10 * s, -14 * s, 20 * s, 28 * s, 3); cx.fill(); cx.strokeStyle = red ? "#c8202c" : "#16161a"; cx.lineWidth = 2; cx.stroke();
                        cx.fillStyle = red ? "#c8202c" : "#16161a"; cx.font = Mathf.Round(16 * s) + "px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText(red ? "♦" : "♠", 0, 1);
                        float an = e.k == "spear" && e.mode != "a" ? e.da : aimE(e); cx.strokeStyle = "#d9d9e0"; cx.lineWidth = 2.5f; cx.beginPath(); cx.moveTo(Mathf.Cos(an) * 8 * s, Mathf.Sin(an) * 8 * s); cx.lineTo(Mathf.Cos(an) * 24 * s, Mathf.Sin(an) * 24 * s); cx.stroke();
                        cx.restore(); break;
                    }
                case "turret":
                    {
                        float s = e.r / 16; cx.fillStyle = wh ? "#fff" : "#8a1c24"; rr(e.x - 16 * s, e.y - 16 * s, 32 * s, 32 * s, 5); cx.fill(); cx.fillStyle = "#111"; rr(e.x - 12 * s, e.y - 8 * s, 24 * s, 12 * s, 2); cx.fill();
                        cx.fillStyle = "#ffd166"; cx.font = "700 " + Mathf.Round(9 * s) + "px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText("777", e.x, e.y - 2 * s); cx.fillStyle = "#e8c15a"; cx.fillRect(e.x + 16 * s, e.y - 12 * s, 4 * s, 14 * s); break;
                    }
                case "boss": DrawBoss(e, wh); break;
                case "stack":
                    {
                        int n = 3 - e.gen; string[] cols = { "#d23b3b", "#2f7fd8", "#45d07a", "#eeeeee" }; float h = e.r * .32f;
                        for (int i = 0; i < n + 1; i++) { float yy = e.y + e.r * .45f - i * h; cx.fillStyle = wh ? "#fff" : cols[i % 4]; cx.beginPath(); cx.ellipse(e.x, yy, e.r, e.r * .5f, 0, 0, 7); cx.fill(); cx.strokeStyle = "#fff8"; cx.lineWidth = 1.5f; cx.stroke(); }
                        cx.fillStyle = "#111"; cx.beginPath(); cx.arc(e.x - 4, e.y - n * h + e.r * .4f, 2, 0, 7); cx.fill(); cx.beginPath(); cx.arc(e.x + 4, e.y - n * h + e.r * .4f, 2, 0, 7); cx.fill(); break;
                    }
                case "vault":
                    {
                        float s = e.r, sh = e.mode == "b" ? 2 : 0; cx.save(); cx.translate(e.x + rnd(-sh, sh), e.y + rnd(-sh, sh));
                        if (sh > 0) { cx.fillStyle = "#9fb3c855"; rr(-s - 6, -s - 6, s * 2 + 12, s * 2 + 12, 8); cx.fill(); }
                        cx.fillStyle = wh ? "#fff" : "#59636e"; rr(-s, -s, s * 2, s * 2, 4); cx.fill(); cx.strokeStyle = "#c9d3dd"; cx.lineWidth = 2; cx.stroke(); cx.fillStyle = "#2b3138"; cx.beginPath(); cx.arc(0, 0, s * .5f, 0, 7); cx.fill();
                        cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.beginPath(); cx.moveTo(0, 0); cx.lineTo(Mathf.Cos(time * 2) * s * .45f, Mathf.Sin(time * 2) * s * .45f); cx.stroke(); cx.restore();
                        for (int i = 0; i < 3; i++) { cx.fillStyle = i < e.hits ? "#e8c15a" : "#333"; cx.beginPath(); cx.arc(e.x + (i - 1) * 9, e.y - e.r - 9, 3.2f, 0, 7); cx.fill(); }
                        if (e.mode == "b") { float k = 1 - e.t / .7f; cx.strokeStyle = $"rgba(159,179,200,{.7f - k * .5f:0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.arc(e.x, e.y, e.r + 8 + k * 50, 0, 7); cx.stroke(); }
                        break;
                    }
                case "mage":
                    {
                        float al = e.mode == "v" ? Mathf.Max(.08f, e.t / .35f) : 1; cx.globalAlpha *= al;
                        cx.fillStyle = wh ? "#fff" : "#2b1640"; cx.beginPath(); cx.moveTo(e.x - 12, e.y + 12); cx.lineTo(e.x, e.y - 4); cx.lineTo(e.x + 12, e.y + 12); cx.fill(); cx.fillStyle = "#f1d6b8"; cx.beginPath(); cx.arc(e.x, e.y - 6, 6, 0, 7); cx.fill();
                        cx.fillStyle = "#111"; cx.fillRect(e.x - 8, e.y - 13, 16, 3); cx.fillRect(e.x - 5, e.y - 22, 10, 10); cx.fillStyle = "#b57cff"; cx.fillRect(e.x - 5, e.y - 15, 10, 2);
                        cx.strokeStyle = "#fff"; cx.lineWidth = 2; float wa = e.mode == "w" ? e.ta : time; cx.beginPath(); cx.moveTo(e.x + 8, e.y); cx.lineTo(e.x + 8 + Mathf.Cos(wa) * 12, e.y + Mathf.Sin(wa) * 12); cx.stroke(); cx.globalAlpha = a;
                        cx.flat(); if (e.mode == "w") { float k = 1 - e.t / .65f; cx.strokeStyle = $"rgba(181,124,255,{.2f + k * .5f:0.###})"; cx.lineWidth = 1.5f; int n = e.elite ? 5 : 3; for (int i = 0; i < n; i++) { float an = e.ta + (i / (n - 1f) - .5f) * .5f; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(an) * 200, e.y + Mathf.Sin(an) * 200); cx.stroke(); } cx.fillStyle = $"rgba(181,124,255,{k * .5f:0.###})"; cx.beginPath(); cx.arc(e.x, e.y, e.r + k * 6, 0, 7); cx.fill(); } St(e);
                        break;
                    }
                case "hat":
                    {
                        float sh = e.mode == "b" ? 2.5f : 0, x = e.x + rnd(-sh, sh), y = e.y + rnd(-sh, sh), s = e.r / 15; cx.fillStyle = wh ? "#fff" : "#16161a"; cx.beginPath(); cx.ellipse(x, y + 10 * s, 17 * s, 5 * s, 0, 0, 7); cx.fill(); rr(x - 11 * s, y - 14 * s, 22 * s, 24 * s, 3); cx.fill();
                        cx.fillStyle = "#c8202c"; cx.fillRect(x - 11 * s, y + 2 * s, 22 * s, 4 * s); if (sh > 0) { cx.fillStyle = "#fff"; cx.beginPath(); cx.ellipse(x - 3 * s, y - 18 * s, 2.5f * s, 6 * s, 0, 0, 7); cx.fill(); cx.beginPath(); cx.ellipse(x + 3 * s, y - 18 * s, 2.5f * s, 6 * s, 0, 0, 7); cx.fill(); }
                        break;
                    }
                case "rabbit":
                    cx.fillStyle = wh ? "#ffd" : "#f7f3ea"; cx.beginPath(); cx.arc(e.x, e.y, e.r, 0, 7); cx.fill(); cx.beginPath(); cx.ellipse(e.x - 3, e.y - e.r - 4, 2.5f, 6, -.2f, 0, 7); cx.fill(); cx.beginPath(); cx.ellipse(e.x + 3, e.y - e.r - 4, 2.5f, 6, .2f, 0, 7); cx.fill();
                    cx.fillStyle = "#e0414b"; cx.beginPath(); cx.arc(e.x - 2.5f, e.y - 1, 1.4f, 0, 7); cx.fill(); cx.beginPath(); cx.arc(e.x + 2.5f, e.y - 1, 1.4f, 0, 7); cx.fill(); break;
            }
            cx.globalAlpha = 1; cx.flat(); cx.hideStand = false;
            if (e.spawn <= 0 && e.stun <= 0 && !e.boss)
            {
                if (e.k == "archer" && e.t < .55f) { float an = aimE(e), k = 1 - e.t / .55f; cx.strokeStyle = $"rgba(255,77,109,{.25f + k * .5f:0.###})"; cx.lineWidth = 1.5f; cx.beginPath(); cx.moveTo(e.x, e.y); cx.lineTo(e.x + Mathf.Cos(an) * 260, e.y + Mathf.Sin(an) * 260); cx.stroke(); cx.fillStyle = $"rgba(255,77,109,{k * .6f:0.###})"; cx.beginPath(); cx.arc(e.x, e.y, e.r * .5f + k * 6, 0, 7); cx.fill(); }
                if (e.k == "turret" && e.burst <= 0 && e.t < .6f && Mathf.FloorToInt(time * 12) % 2 == 1) { cx.strokeStyle = "#ffd166"; cx.lineWidth = 3; cx.strokeRect(e.x - e.r - 3, e.y - e.r - 3, e.r * 2 + 6, e.r * 2 + 6); }
                if (e.elite && e.et < .6f) { float k = 1 - e.et / .6f; cx.strokeStyle = $"rgba(255,42,58,{k:0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.arc(e.x, e.y, e.r + 10 + k * 30, 0, 7); cx.stroke(); }
            }
            St(e); if (e.cursed) { float sx = e.x, sy = e.y - e.r - 16; cx.fillStyle = "#e9d5ff"; cx.beginPath(); cx.arc(sx, sy, 6, 0, 7); cx.fill(); cx.fillRect(sx - 3.5f, sy + 3, 7, 4); cx.fillStyle = "#2a0838"; cx.beginPath(); cx.arc(sx - 2.2f, sy - .5f, 1.6f, 0, 7); cx.fill(); cx.beginPath(); cx.arc(sx + 2.2f, sy - .5f, 1.6f, 0, 7); cx.fill(); }
            if (e.stun > 0) { cx.fillStyle = "#ffd166"; cx.font = "14px sans-serif"; cx.textAlign = "center"; cx.fillText("★", e.x + Mathf.Cos(time * 8) * 10, e.y - e.r - 6); }
            if (!e.boss && e.hp < e.mhp) { cx.fillStyle = "#000a"; cx.fillRect(e.x - 14, e.y - e.r - 10, 28, 4); cx.fillStyle = "#e0414b"; cx.fillRect(e.x - 14, e.y - e.r - 10, 28 * e.hp / e.mhp, 4); } cx.flat();
        }
        void DrawBoss(Ent e, bool wh)
        {
            DrawBossTele2(e); float x = e.x, y = e.y, r = e.r; cx.save(); cx.translate(x, y); cx.flat();
            if (e.tele > 0)
            {
                float k = 1 - e.tele / e.tm, pu = .5f + .5f * Mathf.Sin(time * 20); var cur = e.cur;
                cx.strokeStyle = $"rgba(255,77,109,{.4f + .4f * pu:0.###})"; cx.lineWidth = 4; cx.beginPath(); cx.arc(0, 0, r + 8 + pu * 4, 0, 7); cx.stroke();
                if (cur == "fan" || cur == "fan2") { int n = 5; float sp = cur == "fan" ? .9f : .7f; cx.lineWidth = 2; for (int i = 0; i < n; i++) { float a = e.ta + (i / (n - 1f) - .5f) * sp; cx.strokeStyle = $"rgba(255,255,255,{.15f + k * .45f:0.###})"; cx.beginPath(); cx.moveTo(Mathf.Cos(a) * r, Mathf.Sin(a) * r); cx.lineTo(Mathf.Cos(a) * (r + 220), Mathf.Sin(a) * (r + 220)); cx.stroke(); } }
                else if (cur == "dash") { cx.strokeStyle = $"rgba(255,77,109,{.2f + k * .4f:0.###})"; cx.lineWidth = r; cx.beginPath(); cx.moveTo(0, 0); cx.lineTo(Mathf.Cos(e.ta) * 300, Mathf.Sin(e.ta) * 300); cx.stroke(); }
                else if (cur == "rain" || cur == "wall") { cx.fillStyle = $"rgba(69,208,122,{.3f + .5f * pu:0.###})"; for (float xx = L + 20; xx < R; xx += 40) cx.fillRect(xx - x - 8, T - y + 2, 16, 5); }
                else { cx.strokeStyle = $"rgba(181,124,255,{.6f - k * .4f:0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.arc(0, 0, r + 10 + k * 90, 0, 7); cx.stroke(); }
            }
            if ((e.cur == "multiDash" || e.cur == "trailDash") && e.pc == 1 && e.ds == "a" || e.cur == "bounceDash" && e.pc == 1) { cx.strokeStyle = $"rgba(255,77,109,{.35f + .3f * Mathf.Sin(time * 25):0.###})"; cx.lineWidth = r * .9f; cx.beginPath(); cx.moveTo(0, 0); cx.lineTo(Mathf.Cos(e.da) * 360, Mathf.Sin(e.da) * 360); cx.stroke(); }
            if (e.cur == "dash" && e.pc == 1) { cx.strokeStyle = "#ff4d6d99"; cx.lineWidth = r; cx.beginPath(); cx.moveTo(0, 0); cx.lineTo(Mathf.Cos(e.da) * 300, Mathf.Sin(e.da) * 300); cx.stroke(); }
            St(e);
            switch (e.bi)
            {
                case 0:
                    cx.fillStyle = wh ? "#fff" : "#16161a"; cx.beginPath(); cx.arc(0, 0, r, 0, 7); cx.fill(); cx.fillStyle = "#fbf6ea"; cx.beginPath(); cx.arc(0, -4, r * .55f, 0, 7); cx.fill();
                    cx.fillStyle = "#111"; cx.fillRect(-r * .7f, -r * 1.05f, r * 1.4f, r * .25f); cx.fillRect(-r * .45f, -r * 1.5f, r * .9f, r * .5f); cx.fillStyle = "#c8202c"; cx.fillRect(-r * .45f, -r * 1.12f, r * .9f, r * .08f);
                    cx.fillStyle = "#111"; cx.beginPath(); cx.arc(-7, -6, 3, 0, 7); cx.fill(); cx.beginPath(); cx.arc(7, -6, 3, 0, 7); cx.fill();
                    for (int i = -2; i <= 2; i++) DrawCardShape(i * 12, r * .55f, 14, 20, i % 2 != 0 ? "H" : "S", "A", i * .25f);
                    break;
                case 1:
                    {
                        cx.fillStyle = wh ? "#fff" : "#8a1c24"; rr(-r, -r, r * 2, r * 2, 10); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 3; cx.stroke(); cx.fillStyle = "#111"; rr(-r * .8f, -r * .45f, r * 1.6f, r * .7f, 4); cx.fill();
                        string[] S = { "♣", "♥", "7" }; cx.font = "700 18px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle";
                        for (int i = 0; i < 3; i++) { string sym = e.cur == "slot" && e.pc == 1 ? S[(Mathf.FloorToInt(time * 14) + i) % 3] : e.sym >= 0 ? S[e.sym] : "7"; cx.fillStyle = sym == "7" ? "#ffd166" : "#ff4d6d"; cx.fillText(sym, (i - 1) * r * .5f, -r * .1f); }
                        cx.fillStyle = "#e8c15a"; cx.fillRect(r, -r * .6f, 8, r * .8f); cx.beginPath(); cx.arc(r + 4, -r * .7f, 7, 0, 7); cx.fill(); break;
                    }
                case 2: { float s = r * 2; cx.rotate(e.cur == "dash" && e.pc == 2 ? time * 12 : 0); cx.fillStyle = wh ? "#ffd" : "#f4f1e8"; rr(-s / 2, -s / 2, s, s, 10); cx.fill(); cx.strokeStyle = "#c8202c"; cx.lineWidth = 3; cx.stroke(); Pips(0, 0, s, e.face, "#16161a"); break; }
                case 3:
                    cx.fillStyle = wh ? "#fff" : "#e8c15a"; cx.beginPath(); cx.arc(0, 0, r, 0, 7); cx.fill(); cx.strokeStyle = "#8a1c24"; cx.lineWidth = 6;
                    for (int i = 0; i < 10; i++) { float a0 = time * 2 + i * Mathf.PI / 5; cx.beginPath(); cx.arc(0, 0, r * .78f, a0, a0 + .3f); cx.stroke(); }
                    cx.fillStyle = "#16161a"; cx.font = "700 20px Black Han Sans"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText("$1K", 0, 1); break;
                default:
                    cx.fillStyle = wh ? "#fff" : "#2b0f16"; cx.beginPath(); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + time * .5f; cx.lineTo(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 3; cx.closePath(); cx.stroke();
                    cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.arc(0, 0, r * .45f, 0, 7); cx.fill(); cx.fillStyle = "#c8202c"; cx.beginPath(); cx.arc(0, 0, r * .2f, 0, 7); cx.fill(); break;
            }
            if (e.grog > 0)
            {
                cx.globalAlpha = .85f; cx.strokeStyle = "#ffd166"; cx.lineWidth = 3; cx.beginPath(); cx.arc(0, 0, r + 10, 0, 7); cx.stroke();
                cx.fillStyle = "#ffd166"; cx.font = "700 18px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; for (int i = 0; i < 3; i++) { float a = time * 4 + i * 2.09f; cx.fillText("★", Mathf.Cos(a) * r * .8f, -r - 12 + Mathf.Sin(a) * 6); }
                Label("그로기 " + e.grog.ToString("0.0") + "s", 0, r + 18, "#ffd166"); cx.globalAlpha = 1;
            }
            cx.restore();
        }
        void DrawEBullets()
        {
            foreach (var b in eb)
            {
                if (b.tail != null) { for (int i = 0; i < b.tail.Count; i += 2) { cx.globalAlpha = .08f + .05f * i; cx.fillStyle = b.c; cx.beginPath(); cx.arc(b.tail[i], b.tail[i + 1], b.r * (.4f + i / 30f), 0, 7); cx.fill(); } cx.globalAlpha = 1; cx.fillStyle = "#b57cff55"; cx.beginPath(); cx.arc(b.x, b.y, b.r * 1.7f, 0, 7); cx.fill(); }
                cx.fillStyle = b.c; cx.beginPath(); cx.arc(b.x, b.y, b.r, 0, 7); cx.fill(); cx.fillStyle = "#fff"; cx.beginPath(); cx.arc(b.x, b.y, b.r * .45f, 0, 7); cx.fill();
            }
        }
        void DrawTexts()
        {
            foreach (var t in texts)
            {
                if (!t.num) { Label(t.s, t.x, t.y, t.c); continue; }
                cx.globalAlpha = Mathf.Min(1, t.t * 3); cx.font = "700 11px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillStyle = t.c; cx.fillText(t.s, t.x, t.y); cx.globalAlpha = 1;
            }
        }
        // DrawBossBar moved to HudUI.cs (UI thread)
        void DrawOffscreen()
        {
            if (state != "play") return;
            foreach (var e in en)
            {
                if (e.hid || e.hp <= 0) continue;
                var s = cam3.WorldToScreenPoint(new Vector3(e.x / 40, 0, -e.y / 40)); var v = View();
                float ex = (s.x - v.x) * W / v.width, ey = (Screen.height - s.y - v.y) * H / v.height, m = e.r;
                if (s.z > 0 && ex > -m && ex < W + m && ey > -m && ey < H + m) continue;
                float pad = 22, cxp = Mathf.Max(pad, Mathf.Min(W - pad, ex)), cyp = Mathf.Max(pad + 30, Mathf.Min(H - pad - 60, ey)), pu = .75f + .25f * Mathf.Sin(time * 8);
                cx.save(); cx.translate(cxp, cyp); cx.globalAlpha = .9f; cx.fillStyle = e.boss ? "#e0414b" : "#ffd166"; cx.beginPath(); cx.arc(0, 0, 11 * pu, 0, 7); cx.fill();
                float an = Mathf.Atan2(ey - cyp, ex - cxp); cx.beginPath(); cx.moveTo(Mathf.Cos(an) * 17, Mathf.Sin(an) * 17); cx.lineTo(Mathf.Cos(an + .5f) * 9, Mathf.Sin(an + .5f) * 9); cx.lineTo(Mathf.Cos(an - .5f) * 9, Mathf.Sin(an - .5f) * 9); cx.fill();
                cx.fillStyle = "#1a0a0e"; cx.font = "900 15px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText("!", 0, 1); cx.restore();
            }
        }
    }
}
