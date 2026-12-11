// Title screen + in-game HUD (UI thread). Pixel icons are drawn as runs of fillRect on the HUD canvas.
// Latin-only text (numbers, English labels) renders in Audex (Resources/Fonts, SIL OFL 1.1); Korean uses bundled Noto Sans KR (Resources/Fonts).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static Font audex;
        static bool Latin(string t) { foreach (var ch in t) if (ch > 127) return false; return true; }
        // Style() routes here: Audex for ASCII-only strings
        Font FontFor(string t) { audex ??= Resources.Load<Font>("Fonts/Audex-Regular"); return t != null && audex && Latin(t) ? audex : font; }

        static readonly string[] HandEn = { "HIGH CARD", "ONE PAIR", "TWO PAIR", "THREE OF A KIND", "STRAIGHT", "FLUSH", "FULL HOUSE", "FOUR OF A KIND", "STRAIGHT FLUSH", "ROYAL FLUSH", "FIVE OF A KIND" };
        const string HINT = "WASD  Move       Click or Arrows  Throw       Space  Roll       E  Interact       Right Click  Skill";

        // ---------- pixel icons ----------
        static readonly string[] PX_HEART = {
            "..OOO.OOO..",
            ".OWWROORRO.",
            "OWWRRRRRRRO",
            "OWRRRRRRRRO",
            "ORRRRRRRRDO",
            ".ORRRRRRDO.",
            "..ORRRRDO..",
            "...ORRDO...",
            "....ORO....",
            ".....O.....",
        };
        // new setting (2026-12-11): HP = souls, money = blood
        static readonly string[] PX_SOUL = {
            "....OO.....",
            "...OWWO....",
            "..OWWWO.O..",
            "..OWWWWOWO.",
            ".OWWWWWWWO.",
            "OWWKWWWKWWO",
            "OWWKWWWKWWO",
            "OWWWWWWWWDO",
            ".OWWWWWWDO.",
            "..OODDDOO..",
            "....OOO....",
        };
        static readonly string[] PX_BLOOD = {
            "....O....",
            "...ORO...",
            "...ORO...",
            "..ORRRO..",
            ".ORWRRRO.",
            ".ORWRRRO.",
            "ORWRRRRRO",
            "ORRRRRRDO",
            "ORRRRRRDO",
            ".ORRRRDO.",
            "..OOOOO..",
        };
        static readonly Dictionary<char, string> PAL_SOULF = new() { ['O'] = "#1b1440", ['W'] = "#c9ecff", ['K'] = "#1b1440", ['D'] = "#74a9ff" };
        static readonly Dictionary<char, string> PAL_SOULE = new() { ['O'] = "#1b1440", ['W'] = "#2e2a48", ['K'] = "#1b1440", ['D'] = "#25213c" };
        static readonly Dictionary<char, string> PAL_SOULG = new() { ['O'] = "#2a1d05", ['W'] = "#fff2b0", ['K'] = "#2a1d05", ['D'] = "#e8c15a" }; // bonus souls (was soul hearts)
        static readonly Dictionary<char, string> PAL_BLOOD = new() { ['O'] = "#2a0508", ['R'] = "#d21f3c", ['W'] = "#ff9aa8", ['D'] = "#8e0f22" };
        static readonly string[] PX_KEY = {
            ".OOO.........",
            "OWYYO........",
            "OY.YOOOOOOOOO",
            "OY.YYYYYYYYYO",
            "OYDYOOOOYDOYO",
            ".OOO....OO.OO",
        };
        static string[] pxChip;
        static string[] ChipGrid() // round casino chip: white edge inserts, dark inner ring, red centre
        {
            const int n = 15; var g = new string[n];
            for (int j = 0; j < n; j++)
            {
                var row = new char[n];
                for (int i = 0; i < n; i++)
                {
                    float dx = i - 7, dy = j - 7, d = Mathf.Sqrt(dx * dx + dy * dy);
                    int sec = Mathf.FloorToInt((Mathf.Atan2(dy, dx) + Mathf.PI) / (Mathf.PI * 2) * 8 + .5f) % 8;
                    row[i] = d > 7.4f ? '.' : d > 6.5f ? 'O' : d > 4.6f ? (sec % 2 == 0 ? 'W' : dy > 2 ? 'S' : 'R') : d > 3.7f ? 'D' : (dx < 0 && dy < 0 && d > 1.8f ? 'H' : 'R');
                }
                g[j] = new string(row);
            }
            return g;
        }
        static readonly Dictionary<char, string> PAL_RED = new() { ['O'] = "#1a0b0f", ['W'] = "#ffd0d4", ['R'] = "#e8414f", ['D'] = "#a3202e" };
        static readonly Dictionary<char, string> PAL_EMPTY = new() { ['O'] = "#1a0b0f", ['W'] = "#4a3036", ['R'] = "#33222a", ['D'] = "#2a1b20" };
        static readonly Dictionary<char, string> PAL_SOUL = new() { ['O'] = "#0b1222", ['W'] = "#d8ecff", ['R'] = "#5aa9ff", ['D'] = "#2f6ad0" };
        static readonly Dictionary<char, string> PAL_KEY = new() { ['O'] = "#2a1a08", ['Y'] = "#ffd166", ['W'] = "#fff4c2", ['D'] = "#c08a1e" };
        static readonly Dictionary<char, string> PAL_CHIP = new() { ['O'] = "#1a0b0f", ['W'] = "#f3efe6", ['R'] = "#d23b3b", ['S'] = "#a82a33", ['D'] = "#7a1621", ['H'] = "#ff8a8a" };

        // cols >= split use pal2 (half hearts)
        void Pix(string[] g, float x, float y, float s, Dictionary<char, string> pal, int split = 99, Dictionary<char, string> pal2 = null)
        {
            string Col(int i, char ch) => (i >= split ? pal2 : pal).TryGetValue(ch, out var c) ? c : null;
            for (int j = 0; j < g.Length; j++)
            {
                var row = g[j]; int i = 0;
                while (i < row.Length)
                {
                    var col = Col(i, row[i]); if (col == null) { i++; continue; }
                    int i0 = i; while (i < row.Length && Col(i, row[i]) == col) i++;
                    cx.fillStyle = col; cx.fillRect(x + i0 * s, y + j * s, (i - i0) * s, s);
                }
            }
        }
        void PixHeart(float x, float y, float s, int fill, bool soulH)
        {
            var full = soulH ? PAL_SOULG : PAL_SOULF;
            if (fill >= 2) Pix(PX_SOUL, x, y, s, full);
            else if (fill == 1) Pix(PX_SOUL, x, y, s, full, 6, PAL_SOULE);
            else Pix(PX_SOUL, x, y, s, PAL_SOULE);
        }

        // ---------- shared bits ----------
        void Txt(string s, float x, float y, float size, string col, string align = "left")
        {
            cx.font = "400 " + size + "px Audex"; cx.textAlign = align; cx.textBaseline = "middle"; cx.fillStyle = col; cx.fillText(s, x, y);
        }

        // ---------- HUD: top-left stats, top-right minimap ----------
        // user: top UI was too big and boxed in; now small, no panels, text with a drop shadow
        void TxtS(string s, float x, float y, float size, string col, string align = "left") { Txt(s, x + 1, y + 1, size, "#000000b0", align); Txt(s, x, y, size, col, align); }
        void DrawHud()
        {
            int ns = Mathf.CeilToInt(soul / 2f); const float hs = 1.6f, hstep = 20, x0 = 12, y0 = 10;
            for (int i = 0; i < 3; i++) { int v = hp - i * 2; PixHeart(x0 + i * hstep, y0, hs, v >= 2 ? 2 : v == 1 ? 1 : 0, false); }
            for (int i = 0; i < ns; i++) { int v = soul - i * 2; PixHeart(x0 + (3 + i) * hstep, y0, hs, v >= 2 ? 2 : 1, true); }
            float ry = y0 + 32;
            pxChip ??= ChipGrid();
            { float dxb = DxChipBump * .35f; Pix(PX_BLOOD, x0 + 2 - 7 * dxb, ry - 9 - 9 * dxb, 1.6f * (1 + dxb), PAL_BLOOD); TxtS(DxChipsShown.ToString(), x0 + 23 + 5 * dxb, ry, 14 * (1 + dxb), "#fbf6ea"); } // chip bump on pickup (DeathFx.cs; DX_HUD copies this icon position)
            Pix(PX_KEY, x0 + 66, ry - 4.8f, 1.6f, PAL_KEY); TxtS(keys.ToString(), x0 + 90, ry, 14, "#fbf6ea");

            // active item (Q): icon, key tag and charge pips under the stats
            if (active != null)
            {
                float cx0 = x0 + 14, cy0 = ry + 30; bool ready = charge >= active.charge;
                cx.fillStyle = ready ? "#ffd1662a" : "#0000004d"; cx.beginPath(); cx.arc(cx0, cy0, 15, 0, 7); cx.fill();
                cx.globalAlpha = ready ? 1 : .55f; Icon(active.icon, cx0, cy0, 22); cx.globalAlpha = 1;
                TxtS("RMB", cx0 + 20, cy0 - 7, 9, ready ? "#ffd166" : "#ffffff88");
                int n = Mathf.Max(1, active.charge); const float pw = 7, gap = 2;
                for (int i = 0; i < n; i++) { cx.fillStyle = i < charge ? "#ffd166" : "#ffffff30"; cx.fillRect(cx0 + 20 + i * (pw + gap), cy0 + 3, pw, 3); }
            }

            DrawDebtHud();
            // minimap
            const float ms = 10, mw = 120, mh = 84; float mx0 = W - mw - 10, my0 = 8; var rc = room;
            TxtS("STAGE " + FloorShown, mx0 + mw, my0 + 5, 9, "#e8c15acc", "right");
            float ct = my0 + 13, cb = my0 + mh;
            float mox = mx0 + mw / 2 - (rc.x + rc.w / 2f) * ms, moy = (ct + cb) / 2 - (rc.y + rc.h / 2f) * ms;
            cx.globalAlpha = .9f; DrawMap(ms, mox, moy, mx0, ct, mx0 + mw, cb); cx.globalAlpha = 1;
            DrawMapPickups(ms, mox, moy, mx0, ct, mx0 + mw, cb);
        }

        // ---------- HUD: debt contract (top centre) ----------
        // Gameplay (3D 맵 thread) sets debt / debtCurseId; the contract stamp animation (Fable thread) flies into DebtHudRect and fades the panel in with debtHudAlpha.
        public int debt; public string debtCurseId, debtClauseName; public float debtHudAlpha = 1; // debtClauseName (run-wide contract clause) wins over the curse card when set
        public static readonly Rect DebtHudRect = new(W / 2 - 150, 8, 300, 24); // logical HUD px (996x560 canvas, y down), one line, no box
        void DrawDebtHud()
        {
            // user: no debt amount up top; show the active curse's name and effect (not "OO 조항")
            if (debtHudAlpha <= 0) return;
            string name = null, desc = null;
            if (debtClauseName != null) { var c = CLAUSES.FirstOrDefault(q => q.id == clauseId); name = debtClauseName.Replace(" 조항", ""); desc = c.desc; }
            else if (debtCurseId != null) { var ic = ITEMS.FirstOrDefault(i => i.id == debtCurseId); name = ic != null ? ic.name : debtCurseId; desc = ic?.desc; }
            if (name == null) return;
            var R = DebtHudRect; float y = R.y + R.height / 2;
            cx.globalAlpha = debtHudAlpha;
            cx.font = "700 12px Noto Sans KR"; float nw = cx.measureText(name).width;
            cx.font = "400 11px Noto Sans KR"; float dw = desc != null ? Mathf.Min(560, cx.measureText(desc).width) : 0;
            float total = 16 + nw + (dw > 0 ? 12 + dw : 0), x = W / 2 - total / 2;
            Pix(PX_SKULL, x, y - 6.5f, 1.4f, PAL_SKULL);
            cx.textAlign = "left"; cx.textBaseline = "middle";
            cx.font = "700 12px Noto Sans KR"; cx.fillStyle = "#000000b0"; cx.fillText(name, x + 17, y + 1); cx.fillStyle = "#ff7a84"; cx.fillText(name, x + 16, y);
            if (dw > 0)
            {
                float sx = x + 16 + nw + 6; cx.fillStyle = "#ffffff40"; cx.fillRect(sx, y - 6, 1, 12);
                cx.font = "400 11px Noto Sans KR"; cx.fillStyle = "#000000b0"; cx.fillText(desc, sx + 7, y + 1, dw); cx.fillStyle = "#f1dcffdd"; cx.fillText(desc, sx + 6, y, dw);
            }
            cx.globalAlpha = 1;
        }

        // ---------- HUD: hand row (bottom centre) ----------
        readonly List<(Rect r, Holding c)> hudCards = new();
        // bottom row (new setting): equipped relic (weapon), tarot buffs, curse slots. The poker hand row is gone.
        void DrawHudHand()
        {
            hudCards.Clear();
            if (modal != null || pk != null) return; // picker / pack screens own the bottom of the screen
            float yb = H - 34;
            // relic: glowing orb in its colour, name, style and level
            var rd = RELICS.TryGetValue(relic.id, out var r0) ? r0 : RELICS["light"];
            float bx = W / 2 - 250;
            for (int i = 3; i >= 1; i--) { cx.fillStyle = rd.col + (i == 3 ? "18" : i == 2 ? "30" : "55"); cx.beginPath(); cx.arc(bx, yb, 9 + i * 5, 0, 7); cx.fill(); }
            cx.fillStyle = rd.col; cx.beginPath(); cx.arc(bx, yb, 9, 0, 7); cx.fill(); cx.fillStyle = "#ffffff"; cx.beginPath(); cx.arc(bx - 2, yb - 2, 4, 0, 7); cx.fill();
            cx.textAlign = "left"; cx.textBaseline = "middle";
            string rn = rd.n + (relic.up > 1 ? " +" + (relic.up - 1) : "");
            cx.font = "700 13px Noto Sans KR"; cx.fillStyle = "#000000b0"; cx.fillText(rn, bx + 27, yb - 7); cx.fillStyle = relic.up >= 4 ? "#ffd75a" : "#fff6dd"; cx.fillText(rn, bx + 26, yb - 8);
            // rift stage (Rift.cs): 4 diamonds after the name, lit up to relic.up
            float px0 = bx + 34 + cx.measureText(rn).width;
            for (int i = 0; i < 4; i++)
            {
                float dx = px0 + i * 10, dy = yb - 8; cx.beginPath(); cx.moveTo(dx, dy - 4); cx.lineTo(dx + 3.5f, dy); cx.lineTo(dx, dy + 4); cx.lineTo(dx - 3.5f, dy); cx.closePath();
                if (i < relic.up) { cx.fillStyle = "#ffd75a"; cx.fill(); } else { cx.strokeStyle = "#ffd75a55"; cx.lineWidth = 1; cx.stroke(); }
            }
            // rift mods: small gold chips above the relic
            float mx = bx - 14;
            foreach (var g in relic.mods.GroupBy(m => m))
            {
                var md = RELIC_MODS.FirstOrDefault(q => q.id == g.Key); string ml = (md.n ?? g.Key) + (g.Count() > 1 ? " ×" + g.Count() : "");
                cx.font = "700 9px Noto Sans KR"; float w = cx.measureText(ml).width + 10;
                cx.textAlign = "left"; ShadowText(ml, mx + 5, yb - 32, "#fff0b8"); mx += w + 4;
            }
            cx.font = "400 10px Noto Sans KR"; cx.fillStyle = "#000000b0"; cx.fillText(rd.s + " · Lv " + relic.lv, bx + 27, yb + 10); cx.fillStyle = rd.col == "#ffffff" ? "#d8d8e8" : rd.col; cx.fillText(rd.s + " · Lv " + relic.lv, bx + 26, yb + 9);
            // tarots: one chip per kind, x count
            float tx = W / 2 - 70, ty = yb - 11; const float tmax = W / 2 + 170;
            TxtS("TAROT", tx, ty - 13, 9, tarots.Count > 0 ? "#b57cff" : "#b57cff66");
            foreach (var g in tarots.GroupBy(t => t))
            {
                var t = TAROT.FirstOrDefault(q => q.id == g.Key); string lab = (t.n ?? g.Key) + (g.Count() > 1 ? " ×" + g.Count() : "");
                cx.font = "700 10px Noto Sans KR"; float w = cx.measureText(lab).width + 14;
                if (tx + w > tmax) { tx = W / 2 - 70; ty += 22; if (ty > yb + 14) break; }
                cx.textAlign = "left"; ShadowText(lab, tx + 7, ty + 9.5f, "#e9d6ff"); tx += w + 5;
            }
            if (tarots.Count == 0) { cx.font = "400 10px Noto Sans KR"; cx.textAlign = "left"; cx.fillStyle = "#ffffff40"; cx.fillText("타로팩을 열어 강해지자", W / 2 - 70, yb); }
            // curse row (CurseSlots.cs): curses bound by reversed tarots, 3 small slots, FIFO
            const float qw = 30, qh = 42, qg = 5; float qx0 = W / 2 + 205 + qw / 2, qy = yb;
            TxtS("REVERSED", qx0 - qw / 2, qy - qh / 2 - 8, 9, curses.Count > 0 ? "#e0414b" : "#e0414b66");
            for (int i = 0; i < CURSE_MAX; i++)
            {
                float x = qx0 + i * (qw + qg);
                if (i < curses.Count) CurseFace(x, qy, qw, qh, curses[i].edition);
            }
        }
        // OnGUI (Repaint): card faces over the canvas row; value badges as a second canvas-free pass are drawn by TextPass on top
        void HudCardFaces()
        {
            if (hudCards.Count == 0 || modal != null || pk != null) return; // modal screens (pack, wheel...) draw over the HUD
            var v = View(); float k = v.width / W;
            foreach (var (r, c) in hudCards)
            {
                bool blind = BlindHand; var t = blind ? CardBack() : CardTex(c.suit, c.rank); if (!t) continue;
                GUI.DrawTexture(new Rect(v.x + r.x * k, v.y + r.y * k, r.width * k, r.height * k), t, ScaleMode.StretchToFill, true);
                if (blind) continue; // face down: no value either
                // value badge: drawn here so it sits above the card art
                var b = new Rect(v.x + (r.xMax - 9) * k, v.y + (r.yMax - 9) * k, 22 * k, 16 * k);
                var g = Style(11 * k, false, "0"); g.normal.textColor = new Color(1, .82f, .4f); g.alignment = TextAnchor.MiddleCenter;
                GUI.Label(b, c.value.ToString(), g); g.alignment = TextAnchor.UpperLeft;
            }
        }

        Texture2D CardBack()
        {
            string p = $"Cards/{CardSkin}/back";
            if (!cardTex.TryGetValue(p, out var t)) { t = Resources.Load<Texture2D>(p); if (t) t.filterMode = FilterMode.Bilinear; cardTex[p] = t; }
            return t;
        }
        static readonly string[] PX_SKULL = {
            "..OOOOO..",
            ".OWWWWWO.",
            "OWWWWWWWO",
            "OWKKWKKWO",
            "OWKKWKKWO",
            "OWWWKWWWO",
            ".OWWWWWO.",
            "..OWOWO..",
            "...OOO...",
        };
        static readonly Dictionary<char, string> PAL_SKULL = new() { ['O'] = "#1a0612", ['W'] = "#f1dcff", ['K'] = "#3a0b2e" };
        void CurseFace(float x, float y, float w, float h, string id)
        {
            float k = h / 76, s = 3 * k; Pix(PX_SKULL, x - 4.5f * s, y - h / 2 + 12 * k, s, PAL_SKULL);
            var ic = ITEMS.FirstOrDefault(i => i.id == id);
            if (k > .9f) Txt("CURSE", x, y + 14, 9, "#e0414b", "center");
            cx.font = "700 " + Mathf.Round(9 * Mathf.Max(k, .9f)) + "px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillStyle = "#f1dcff"; cx.fillText(ic != null ? ic.name : id, x, y + 27 * k, w - 6);
        }

        // Gungeon-style: visited rooms with a heart or item still lying there get a marker on the map (shop stock and chips skipped)
        static readonly string[] PX_FLAG = { // start room marker
            "OOOOOO.",
            "OGGGGGO",
            "OGWGGGO",
            "OGGGGO.",
            "OOOOO..",
            "O......",
            "O......",
            "O......",
        };
        static readonly Dictionary<char, string> PAL_FLAG = new() { ['O'] = "#0b2214", ['G'] = "#45d07a", ['W'] = "#c9ffd9" };
        void DrawMapPickups(float S, float ox, float oy, float cl, float ct, float cr, float cb)
        {
            var st = map.start; // start room: green pixel flag in its centre
            if (st != null && Revealed(st) > 0)
            {
                float p = S / 14f, fx0 = ox + (st.x + st.w / 2f) * S - 3.5f * p * 1.1f, fy0 = oy + (st.y + st.h / 2f) * S - 4 * p * 1.1f;
                if (fx0 > cl && fx0 < cr && fy0 > ct && fy0 < cb) Pix(PX_FLAG, fx0, fy0, p * 1.1f, PAL_FLAG);
            }
            foreach (var r in map.list)
            {
                if (!r.visited || r.items == null) continue;
                bool heart = r.items.Any(it => !it.used && it.price == 0 && it.k is "heart" or "soul");
                bool loot = r.items.Any(it => !it.used && it.price == 0 && it.k is "item" or "act" or "card" or "pack" or "key");
                if (!heart && !loot) continue;
                float p = S / 14f, x = ox + (r.x + r.w) * S - 3, y = oy + (r.y + r.h) * S - 3 - 9 * p; // bottom-right corner (the lock icon sits top-right)
                if (x < cl || x > cr || y < ct || y > cb) continue;
                if (heart) { Pix(PX_SOUL, x - 11 * .8f * p, y, .8f * p, PAL_SOULF); x -= 11 * p; }
                if (loot) { cx.fillStyle = "#000000aa"; cx.beginPath(); cx.arc(x - 4 * p, y + 4.5f * p, 4.6f * p, 0, 7); cx.fill(); cx.fillStyle = "#ffd166"; cx.beginPath(); cx.arc(x - 4 * p, y + 4.5f * p, 3.4f * p, 0, 7); cx.fill(); }
            }
        }

        // ---------- boss bar (moved from Enemies.cs: user said boss HP was hard to see) ----------
        float bossTrail = -1;
        void DrawBossBar()
        {
            var bs = en.Where(e => e.boss).ToList(); if (bs.Count == 0) { bossTrail = -1; return; }
            float m = bs.Sum(e => e.mhp), f = Mathf.Clamp01(bs.Sum(e => e.hp) / m);
            bossTrail = bossTrail < f ? f : Mathf.MoveTowards(bossTrail, f, Time.deltaTime * .35f); // white chunk that drains after a hit
            const float bw = 480, bh = 14; float x = W / 2 - bw / 2, y = 52;
            cx.font = "700 14px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle";
            cx.fillStyle = "#000000c0"; cx.fillText(bs[0].name, W / 2 + 1, y - 11); cx.fillStyle = "#ffd9dc"; cx.fillText(bs[0].name, W / 2, y - 12);
            cx.fillStyle = "#000000b0"; rr(x - 3, y - 3, bw + 6, bh + 6, 5); cx.fill();
            cx.fillStyle = "#3a0d14"; cx.fillRect(x, y, bw, bh);
            cx.fillStyle = "#fff2e0"; cx.fillRect(x, y, bw * bossTrail, bh);
            cx.fillStyle = "#e0414b"; cx.fillRect(x, y, bw * f, bh);
            cx.fillStyle = "#ff8a8a"; cx.fillRect(x, y, bw * f, 3); // top highlight
            for (int i = 1; i < 10; i++) { cx.fillStyle = "#00000055"; cx.fillRect(x + bw * i / 10f, y, 1, bh); }
            cx.strokeStyle = "#e8c15a"; cx.lineWidth = 1.5f; cx.strokeRect(x - .5f, y - .5f, bw + 1, bh + 1);
        }

        // ---------- title screen ----------
        void DrawMenu()
        {
            float t = Time.time;
            // The room camera supplies the ember sky. The eclipse sits behind the tarot fan.
            float x = W * .5f, y = 175;
            for (int i = 8; i > 0; --i) {
                cx.fillStyle = "#e7502910"; cx.beginPath(); cx.arc(x, y, 94 + i * 9, 0, 7); cx.fill();
            }
            cx.fillStyle = "#180910"; cx.beginPath(); cx.arc(x,y,99,0,7); cx.fill();
            for (int r = 0; r < 2; r++) {
                cx.lineWidth = r == 0 ? 2 : 1; cx.strokeStyle = r == 0 ? "#ffd782" : "#b26d3e";
                cx.beginPath(); cx.arc(x,y,100 + r * 8,0,Mathf.PI * 2); cx.stroke();
            }
            cx.lineWidth = 1; cx.strokeStyle = "#e6b76d99"; cx.beginPath();
            for (int i = 0; i < 64; i++) {
                float a = i * Mathf.PI / 32 + t * .024f, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                float len = i % 8 == 0 ? 141 : i % 4 == 0 ? 126 : 114;
                cx.moveTo(x + 109 * dx, y + 109 * dy); cx.lineTo(x + len * dx, y + len * dy);
            }
            cx.stroke();
            TxtS("CARD DUNGEON", x, 326, 62, "#ffdf96", "center");
            cx.font = "700 16px Black Han Sans"; cx.textAlign = "center";
            ShadowText("성물을 고르고, 저주를 감수하고, 지옥의 왕좌에 도전하라.", x, 374, "#edd4bd");
            cx.globalAlpha = .83f + .17f * Mathf.Sin(t * 2.6f);
            TxtS("PRESS  ENTER", x, 444, 18, "#ffd166", "center"); cx.globalAlpha = 1;
            Txt(HINT, W / 2, 532, 11, "#ffffff70", "center");
        }
        static readonly string[] MenuArcana = { "hermit", "star", "death", "judgement", "world" };
        void MenuCards()
        {
            var v = View(); float k = v.width / W, t = Time.time;
            var piv = new Vector2(v.x + W / 2 * k, v.y + 262 * k); float cw = 83 * k, ch = cw * 208 / 128;
            
            for (int i = 0; i < 5; i++)
            {
                var tex = TarotTex(MenuArcana[i], false); if (!tex) continue;
                float ang = (i - 2) * 13 + Mathf.Sin(t * .8f + i) * 1.2f;
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, piv);
                var c = GUI.color; GUI.color = new Color(1, 1, 1, .9f);
                GUI.DrawTexture(new Rect(piv.x - cw / 2, piv.y - ch - 50 * k, cw, ch), tex, ScaleMode.StretchToFill, true);
                GUI.color = c; GUI.matrix = m;
            }
        }
    }
}
