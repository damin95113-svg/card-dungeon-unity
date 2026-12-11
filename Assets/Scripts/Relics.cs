// New setting (user 2026-12-11): heavenly relics are weapons, one equipped at a time; tarot packs are stat augments.
// - Relic: the fire style. "light" (white light orbs) is the starting relic. Relics drop as a white light orb
//   (item packs / boss kills / the broker); touching one offers 3 relics, pick 1 to swap in.
// - Tarot pack: every non-item pack; touching one offers 3 tarot cards, pick 1 permanent stat buff.
// The picker is a light canvas screen (modal "pick"): click a card or press 1-3, Esc to pass.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public class Relic { public string id = "light"; public int lv = 1, up = 1; public List<string> mods = new(); } // up: rift stage 1-4 (Rift.cs)

    public partial class CardDungeon
    {
        // name, style, description, cooldown multiplier, damage multiplier, colour
        static readonly Dictionary<string, (string n, string s, string d, float cd, float dm, string col)> RELICS = new()
        {
            ["light"] = ("흰 빛 구슬", "탄막", "동그란 흰 빛을 탄막으로 쏜다", 1f, 1f, "#ffffff"),
            ["feather"] = ("세라핌의 깃털", "탄막", "빛 깃털 다섯 개를 부채꼴로 흩뿌린다", 1.35f, .5f, "#fff2b0"),
            ["halo"] = ("천사의 고리", "레이저", "조준한 방향을 꿰뚫는 레이저", 1.25f, .85f, "#9be7ff"),
            ["lance"] = ("롱기누스의 창", "원거리", "느리지만 무겁게 꿰뚫는 창", 1.7f, 2.6f, "#ffd166"),
            ["censer"] = ("성스러운 향로", "장판", "조준한 곳에 타오르는 빛 장판", 1.8f, .32f, "#ffb347"),
            ["bell"] = ("심판의 종", "장판", "내 주변에 빛의 파동을 울린다", 1.5f, 1.5f, "#e8f6ff"),
            ["sword"] = ("대천사의 검", "근접", "앞을 크게 벤다. 적 탄도 지운다", 1.3f, 2.2f, "#ffffff"),
        };
        // tarot (user 2026-12-11): attack-shape augments only. Plain number buffs are hell items below.
        static readonly (string id, string n, string d, Action<Stats> f)[] TAROT =
        {
            ("star", "별", "빛 탄환 +1", s => s.extra += 1),
            ("judgement", "심판", "등 뒤로도 발사", s => s.rear = 1),
            ("lovers", "연인", "벽 튕김 +1", s => s.bounce += 1),
            ("death", "죽음", "관통 +1", s => s.pierce += 1),
            ("hermit", "은둔자", "유도 탄", s => s.homing += 1),
            ("world", "세계", "명중 시 세 갈래 분열", s => s.split = 1),
            ("hierophant", "교황", "30% 연쇄 번개", s => s.chain += .3f),
            ("magician", "마법사", "탄 크기 +20%", s => s.size *= 1.2f),
            ("emperor", "황제", "부채꼴 탄 +1", s => s.spread += 1),
        };
        // hell items (user 2026-12-11): plain stat items; dropped by fights and the blood altar, applied on touch
        static readonly (string id, string n, string d, string col, Action<Stats> f)[] HELL =
        {
            ("chalice", "피의 성배", "체력 절반 이하일 때 발사 피해 +45%", "#ff5874", s => { }),
            ("die13", "망자의 주사위", "13번째 공격마다 피해 4배", "#f6ce76", s => { }),
            ("twins", "쌍둥이 묘비", "타로 두 장마다 연사 +15% (최대 45%)", "#9ecfff", s => { }),
            ("hoof", "지옥마의 편자", "이동속도 +12%", "#ff9a3c", s => s.spd *= 1.12f),
            ("horn", "부러진 뿔", "공격력 +20%", "#ff4a4a", s => s.dmgMul *= 1.2f),
            ("ember", "꺼지지 않는 불씨", "공격속도 +15%", "#ffb347", s => s.rate *= 1.15f),
            ("eye", "박쥐의 눈", "사거리 +20%", "#c9a6ff", s => s.range *= 1.2f),
            ("wing", "그을린 날개", "탄속 +20%", "#ffd166", s => s.shot *= 1.2f),
            ("fang", "독사의 송곳니", "치명타 +10%", "#7be07b", s => s.crit += .1f),
            ("tail", "임프의 꼬리", "구르기 쿨 -20%", "#ff6bb5", s => s.rollCd *= .8f),
        };
        int omenShots;
        readonly List<string> hellItems = new();
        Item HellItem(float x, float y) => new Item { k = "hell", pt = pick(HELL.Where(h => (!hellItems.Contains(h.id) && !items.Any(i => i.k == "hell" && i.pt == h.id)) || h.id is not ("chalice" or "die13" or "twins")).ToArray()).id, x = x, y = y };
        void TakeHell(Item it)
        {
            if (hellItems.Contains(it.pt) && it.pt is ("chalice" or "die13" or "twins")) {
                it.pt = HellItem(it.x, it.y).pt;
                return;
            }
            var h = HELL.First(q => q.id == it.pt); hellItems.Add(h.id); items.Remove(it); Calc(); Sfx("chime"); PickupFloat(h.d, h.col); /* user 2026-12-11: effect is shown before pickup, no centre popup */
        }
        void DrawHellItem(Item it, float x, float y, float bob)
        {
            var h = HELL.First(q => q.id == it.pt);
            cx.stand(x, y + 8);
            cx.globalAlpha = .3f; cx.fillStyle = h.col; cx.beginPath(); cx.arc(x, y - 12 + bob, 20, 0, 7); cx.fill();
            cx.globalAlpha = 1;
            Icon(h.id, x, y - 15 + bob, 34);
            cx.flat();
            ItemTag(h.n, h.d, x, y + 30, h.col);
        }
        Relic relic = new();
        readonly List<string> tarots = new();

        void ApplyTarot(Stats s) { foreach (var id in tarots) TAROT.First(t => t.id == id).f(s); foreach (var id in hellItems) HELL.First(t => t.id == id).f(s); if (hellItems.Contains("twins")) s.rate *= 1 + .15f * Mathf.Min(3, tarots.Count / 2); ApplyRelicUp(s); }
        void ResetRelics() { finalPhase = 0; bossNames = SOLOMON.OrderBy(_ => rand).ToList(); relic = new Relic(); tarots.Clear(); hellItems.Clear(); omenShots = 0; beams.Clear(); zones.Clear(); slashes.Clear(); }
        float RelicLvMul => 1 + .3f * (relic.lv - 1); // relics found deeper hit harder
        float RelicCd => RELICS[relic.id].cd;
        int RelicLv => Mathf.Clamp(floorN + (hidden ? 1 : 0), 1, 6);

        // ---------- fire styles ----------
        class Beam { public Vector2 a, b; public float t = .14f; public string col; }
        class Zone { public float x, y, r, t, tick, d; public bool pulse; }
        class Slash { public float x, y, a, r, t = .16f; }
        readonly List<Beam> beams = new(); readonly List<Zone> zones = new(); readonly List<Slash> slashes = new();

        // true = this relic fired in its own way; false = default light-orb volley (Projectiles.Fire)
        bool RelicFire(float a)
        {
            var R = RELICS[relic.id]; float d = st.dmg * R.dm; int k = 1 + st.extra;
            float Fan(int i, int n, float s) => a + (i - (n - 1) / 2f) * s;
            switch (relic.id)
            {
                case "feather":
                    { int n = 4 + k + st.spread; for (int i = 0; i < n; i++) PCard(px, py, Fan(i, n, .16f), st.shot * .95f, d); Sfx("throw"); return true; }
                case "lance":
                    for (int i = 0; i < k; i++) { var b = PCard(px, py, Fan(i, k, .12f), st.shot * .75f, d); b.p = 99; b.sz = st.size * 1.7f; b.life = b.ml = st.range * 1.2f / (st.shot * .75f); }
                    Sfx("throw"); return true;
                case "halo":
                    for (int i = 0; i < k; i++) Laser(Fan(i, k, .14f), st.range * 1.15f, d, R.col);
                    Sfx("zap"); return true;
                case "censer":
                    { float reach = Mathf.Min(190, st.range * .55f); for (int i = 0; i < k; i++) { float an = Fan(i, k, .5f); zones.Add(new Zone { x = px + Mathf.Cos(an) * reach, y = py + Mathf.Sin(an) * reach, r = 52 * st.size, t = 2.4f, d = d }); } if (zones.Count > 6) zones.RemoveRange(0, zones.Count - 6); Sfx("throw"); return true; }
                case "bell":
                    { float r = 95 * st.size * (1 + .15f * st.extra); zones.Add(new Zone { x = px, y = py, r = r, t = .35f, d = d, pulse = true }); foreach (var e in en.ToArray()) if (!e.dead && e.spawn <= 0 && dist(e.x, e.y, px, py) < r + e.r) { hitDir = Mathf.Atan2(e.y - py, e.x - px); HitE(e, d, true); hitDir = null; } Sfx("chime"); return true; }
                case "sword":
                    {
                        float r = 80 * st.size;
                        slashes.Add(new Slash { x = px, y = py, a = a, r = r });
                        foreach (var e in en.ToArray()) if (!e.dead && e.spawn <= 0 && dist(e.x, e.y, px, py) < r + e.r && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(e.y - py, e.x - px) * Mathf.Rad2Deg)) < 70) { hitDir = a; HitE(e, d, true); hitDir = null; }
                        foreach (var b in eb) if (dist(b.x, b.y, px, py) < r && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(b.y - py, b.x - px) * Mathf.Rad2Deg)) < 70) b.dead = true; // parry
                        Sfx("throw"); return true;
                    }
            }
            return false;
        }
        void Laser(float a, float len, float d, string col)
        {
            Vector2 s = new(px, py), dir = new(Mathf.Cos(a), Mathf.Sin(a)), e2 = s + dir * len;
            // stop at the room edge
            float tx = dir.x > 0 ? (R - px) / dir.x : dir.x < 0 ? (L - px) / dir.x : 1e9f, ty = dir.y > 0 ? (B - py) / dir.y : dir.y < 0 ? (T - py) / dir.y : 1e9f;
            float lim = Mathf.Min(len, tx, ty); e2 = s + dir * lim;
            foreach (var e in en.ToArray())
            {
                if (e.dead || e.spawn > 0) continue;
                var p = new Vector2(e.x, e.y); float t = Mathf.Clamp(Vector2.Dot(p - s, dir), 0, lim);
                if (Vector2.Distance(s + dir * t, p) < e.r + 9 * st.size) { hitDir = a; HitE(e, rand < st.crit ? d * 2 : d, true); hitDir = null; }
            }
            beams.Add(new Beam { a = s, b = e2, col = col });
        }
        void RelicStep(float dt)
        {
            foreach (var b in beams) b.t -= dt; beams.RemoveAll(b => b.t <= 0);
            foreach (var s in slashes) s.t -= dt; slashes.RemoveAll(s => s.t <= 0);
            foreach (var z in zones)
            {
                z.t -= dt; if (z.pulse) continue; z.tick -= dt; if (z.tick > 0) continue; z.tick = .25f;
                foreach (var e in en.ToArray()) if (!e.dead && e.spawn <= 0 && dist(e.x, e.y, z.x, z.y) < z.r + e.r) HitE(e, z.d, false);
            }
            zones.RemoveAll(z => z.t <= 0);
        }
        void DrawRelicFx()
        {
            foreach (var z in zones)
            {
                float k = z.pulse ? z.t / .35f : Mathf.Min(1, z.t * 2);
                cx.globalAlpha = (z.pulse ? .5f : .22f) * k; cx.fillStyle = z.pulse ? "#e8f6ff" : "#ffb347"; cx.beginPath(); cx.arc(z.x, z.y, z.pulse ? z.r * (1.15f - k * .15f) : z.r, 0, 7); cx.fill();
                cx.globalAlpha = .7f * k; cx.strokeStyle = "#fff6d0"; cx.lineWidth = 2; cx.stroke();
            }
            foreach (var b in beams)
            {
                float k = b.t / .14f;
                cx.globalAlpha = .35f * k; cx.strokeStyle = b.col; cx.lineWidth = 16 * st.size; cx.beginPath(); cx.moveTo(b.a.x, b.a.y); cx.lineTo(b.b.x, b.b.y); cx.stroke();
                cx.globalAlpha = k; cx.strokeStyle = "#ffffff"; cx.lineWidth = 5 * st.size; cx.stroke();
            }
            foreach (var s in slashes)
            {
                float k = s.t / .16f; cx.globalAlpha = .8f * k; cx.strokeStyle = "#ffffff"; cx.lineWidth = 10 * k + 2;
                cx.beginPath(); cx.arc(s.x, s.y, s.r * (1.05f - k * .2f), s.a - 1.2f, s.a + 1.2f); cx.stroke();
            }
            cx.globalAlpha = 1;
        }
        // white light orb look for every player bullet (stands up off the floor)
        void DrawLightOrb(Card b)
        {
            string col = RELICS[relic.id].col; float r = 5.5f * b.sz, y = b.y - 14;
            cx.stand(b.x, b.y + 6);
            cx.globalAlpha = .28f; cx.fillStyle = col; cx.beginPath(); cx.arc(b.x, y, r * 2.4f, 0, 7); cx.fill();
            cx.globalAlpha = .55f; cx.beginPath(); cx.arc(b.x, y, r * 1.5f, 0, 7); cx.fill();
            cx.globalAlpha = 1; cx.fillStyle = "#ffffff"; cx.beginPath(); cx.arc(b.x, y, r, 0, 7); cx.fill();
            cx.flat();
        }

        // ---------- drops ----------
        void OpenRelicPick()
        {
            var ids = RELICS.Keys.Where(i => i != relic.id).OrderBy(_ => rand).Take(3).ToList(); int lv = RelicLv;
            OpenPick("성물을 하나 고른다", ids.Select(i => { var R = RELICS[i]; return new PickOpt { title = R.n, sub = R.s, desc = R.d, col = R.col, take = () => SwapRelic(new Relic { id = i, lv = lv }, px, py) }; }).ToList());
        }
        // user 2026-12-11: the swapped-out relic stays on the floor and can be picked up again (not the bare default light)
        void SwapRelic(Relic nr, float x, float y)
        {
            var old = relic; relic = nr; Calc(); PickupFloat(RELICS[nr.id].n + (nr.up > 1 ? " +" + (nr.up - 1) : ""), RELICS[nr.id].col);
            if (old.id != "light" || old.lv > 1 || old.up > 1) items.Add(new Item { k = "pack", pt = "relic", rel = old, x = Mathf.Clamp(x + 70, L + 30, R - 30), y = y });
        }
        // tarot pack (user 2026-12-11): no grades; curses merged in. A normal pack has a 20% chance that one card is reversed
        // (tarot effect + a curse bound). cursed = the altar/slot curse result: all three reversed and no passing.
        void OpenTarotPick(bool cursed = false)
        {
            var cs = TAROT.OrderBy(_ => rand).Take(3).ToList(); int rev = cursed ? 3 : rand < .2f ? 1 : 0;
            var opts = cs.Select((t, i) =>
            {
                if (i >= rev) return new PickOpt { title = t.n, sub = "타로", desc = t.d, col = "#c9a6ff", tarot = t.id, take = () => { tarots.Add(t.id); Calc(); PickupFloat(t.d, "#ffd166"); } };
                var c = RollItem(true);
                return new PickOpt { title = t.n + " 역방향", sub = "저주 " + c.name, desc = t.d + ", 대신 저주 " + c.name, col = "#ff4a6a", tarot = t.id, rev = true, cname = c.name, cdesc = c.desc, take = () => { tarots.Add(t.id); BindCurse(c); Calc(); } };
            }).OrderBy(_ => rand).ToList();
            TarotPackStart(opts, cursed); /* the card pack screen (PackFx.cs) with tarot art; OpenPick stays for relics */
        }
        void DrawRelicOrb(Item it, float x, float y, float bob)
        {
            cx.stand(x, y + 20);
            float yy = y - 18 + bob, p = 1 + .08f * Mathf.Sin(time * 4);
            cx.globalAlpha = .22f; cx.fillStyle = "#fff8e0"; cx.beginPath(); cx.arc(x, yy, 30 * p, 0, 7); cx.fill();
            cx.globalAlpha = .45f; cx.beginPath(); cx.arc(x, yy, 19 * p, 0, 7); cx.fill();
            cx.globalAlpha = 1; cx.fillStyle = "#ffffff"; cx.beginPath(); cx.arc(x, yy, 11, 0, 7); cx.fill();
            cx.flat();
            if (it.rel != null) ItemTag(RELICS[it.rel.id].n + (it.rel.up > 1 ? " +" + (it.rel.up - 1) : ""), RELICS[it.rel.id].d, x, y + 38, RELICS[it.rel.id].col); else ItemTag(it.price > 0 ? "천계 브로커의 성물" : "천계 성물", "닿으면 성물 3개 중 하나를 고른다", x, y + 38, "#fff6d0");
        }

        // ---------- picker screen ----------
        class PickOpt { public string title, sub, desc, col, tarot, cname, cdesc; public bool rev; public Action take; } /* tarot: card art id (TarotArt.cs) */
        List<PickOpt> pickOpts; string pickTitle; float pickT; bool pickForced;
        void OpenPick(string title, List<PickOpt> o) { pickOpts = o; pickTitle = title; pickT = 0; modal = "pick"; pickForced = false; Sfx("chime"); }
        Rect PickRect(int i) { int n = pickOpts.Count; float w = 210, h = 280, g = 28, x0 = W / 2 - (n * w + (n - 1) * g) / 2; return new Rect(x0 + i * (w + g), H / 2 - h / 2 + 16, w, h); }
        void PickStep(float dt)
        {
            if (pickOpts == null) { modal = null; return; }
            pickT += dt; if (pickT < .25f) return; // ignore the key press that opened it
            int sel = -1;
            for (int i = 0; i < pickOpts.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) sel = i;
            if (Input.GetMouseButtonDown(0)) { var m = Mouse(); for (int i = 0; i < pickOpts.Count; i++) if (PickRect(i).Contains(m)) sel = i; }
            if (Input.GetKeyDown(KeyCode.Escape) && !pickForced) { pickOpts = null; modal = null; return; }
            if (sel < 0) return;
            var o = pickOpts[sel]; pickOpts = null; modal = null; Sfx("win"); o.take();
        }
        void DrawPick()
        {
            if (pickOpts == null) return;
            float k = Mathf.Min(1, pickT * 5); var m = Mouse();
            cx.globalAlpha = .72f * k; cx.fillStyle = "#08040c"; cx.fillRect(0, 0, W, H); cx.globalAlpha = k;
            cx.font = "400 30px Black Han Sans"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillStyle = "#fff6d0"; cx.fillText(pickTitle, W / 2, 74);
            for (int i = 0; i < pickOpts.Count; i++)
            {
                var o = pickOpts[i]; var r = PickRect(i); bool hov = r.Contains(m); float lift = hov ? -8 : 0, y = r.y + lift + (1 - k) * 30;
                if (hov) { cx.fillStyle = o.col; cx.fillRect(r.x + r.width / 2 - 20, y + 200, 40, 2); }
                if (o.tarot == null) { cx.globalAlpha = k * .25f; cx.fillStyle = o.col; cx.beginPath(); cx.arc(r.x + r.width / 2, y + 86, 46, 0, 7); cx.fill(); cx.globalAlpha = k;
                cx.fillStyle = "#ffffff"; cx.beginPath(); cx.arc(r.x + r.width / 2, y + 86, 16, 0, 7); cx.fill(); } else PickArt(i, o, r.x + r.width / 2, y + 80, 128, k); /* TarotArt.cs */
                cx.font = "400 24px Black Han Sans"; ShadowText(o.title, r.x + r.width / 2, y + 168, o.col); /* user 2026-12-11: two clean lines, no symbols */
                cx.font = "700 14px Noto Sans KR"; float ly = y + 202; foreach (var line in Wrap(o.desc, r.width - 28)) { ShadowText(line, r.x + r.width / 2, ly, "#f4ecd8"); ly += 20; }
            }
            /* key hint row removed (user 2026-12-11) */
            cx.globalAlpha = 1;
        }
        List<string> Wrap(string s, float w)
        {
            var o = new List<string>(); string cur = "";
            foreach (var word in s.Split(' ')) { var t = cur.Length == 0 ? word : cur + " " + word; if (cx.measureText(t).width > w && cur.Length > 0) { o.Add(cur); cur = word; } else cur = t; }
            if (cur.Length > 0) o.Add(cur); return o;
        }
    }
}
