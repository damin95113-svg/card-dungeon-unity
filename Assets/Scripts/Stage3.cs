// Stage 3: theme rooms, statue side room, clear effects, run end, and the pack / swap / dice screens.
// Ported from the original index.html (thObs, thClear, thUpd, wheelRes, addRoulette, fxClear, endGame, openPack, openWheel, openDice).
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        // shortcut: silent; the original synthesises WebAudio tones (SFXDEF). Port to AudioClips when sound is wanted.
        void Sfx(string name) { }

        static readonly Dictionary<string, (string n, string d, string c)> TH = new()
        {
            ["pachinko"] = ("영혼 파칭코", "클리어 후 빛나는 기계에 피 1개로 구슬 쏘기 (최대 5회)", "#ff3fa0"),
            ["wheel"] = ("천사상의 방", "석상 앞 천계 균열에서 성물을 강화할 수 있다", "#ffd166"), /* user 2026-12-11: roulette room -> statue room (statue model pending) */
            ["bingo"] = ("해골 빙고", "벽에 튕기는 빙고공은 3대에 터지고, 터진 칸에 O가 남는다. 한 줄을 완성하자", "#4dd8ff"),
        };
        static readonly int[][] BLINES = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 3, 6 }, new[] { 1, 4, 7 }, new[] { 2, 5, 8 }, new[] { 0, 4, 8 }, new[] { 2, 4, 6 } };

        // ---------- theme rooms ----------
        bool ThemeObstacles(Room r, float ox, float oy, int i, int j)
        {
            void O(string k, float c, float q, float w, float h) => r.obs.Add(new Obs { k = k, x = ox + c * TS, y = oy + q * TS, w = w * TS, h = h * TS });
            if (r.theme == "pachinko") { foreach (int c in new[] { 1, 3, 5, 11, 13, 15 }) { O("pachi", c, 2, 2, 3); r.obs[^1].top = c == 5 || c == 11 ? 2 : 1; O("pachi", c, 7, 2, 3); } return true; }
            if (i != 0 || j != 0) return false;
            if (r.theme == "wheel") { O("statue", 8, 3.75f, 2, 1.5f); /* angel statue behind the rift */ O("chips", 3, 2, 1, 1); O("chips", 14, 2, 1, 1); O("chips", 14, 9, 1, 1); O("chips", 3, 9, 1, 1); return true; }
            if (r.theme == "bingo") { r.bingo = new bool[9]; return true; }
            return false;
        }
        float BCW(Room r) => CW * r.w / 3f;
        float BCH(Room r) => CH * r.h / 3f;
        int BingoLines(Room r) { r.bingoLines = BLINES.Where(l => l.All(k => r.bingo[k])).ToList(); return r.bingoLines.Count; }
        void MarkBingo(Ent e)
        {
            var r = room; if (r == null || r.bingo == null || r.bingoDone) return;
            int c = Mathf.FloorToInt((e.x - 40) / BCW(r)), q = Mathf.FloorToInt((e.y - 40) / BCH(r)), k = q * 3 + c;
            if (c >= 0 && c < 3 && q >= 0 && q < 3 && !r.bingo[k]) { r.bingo[k] = true; Sfx("coin"); fx.Add(new Fx { ring = true, x = 40 + (c + .5f) * BCW(r), y = 40 + (q + .5f) * BCH(r), t = .4f, rc = "#ffd166", rr = 90 }); }
        }
        void ThemeClear()
        {
            var r = room;
            if (r.theme == "pachinko") { var ms = obs.Where(o => o.k == "pachi" && o.top == 2).ToList(); if (ms.Count > 0) { var o = pick(ms); o.glow = true; items.Add(new Item { k = "pachi", x = o.x + o.w / 2, y = o.y + o.h + 26, left = 5, ob = o }); } }
            if (r.theme == "wheel") items.Add(new Item { k = "rift", x = CXM, y = CYM + 60 }); /* in front of the statue spot */
            if (r.theme == "bingo" && r.bingo != null)
            {
                int n = BingoLines(r); r.bingoDone = true;
                if (n > 0) { r.bingoSw = 0; for (int i = 0; i < CHIP_PILE_MAX; i++) items.Add(new Item { k = "chip", x = CXM + rnd(-60, 60), y = CYM + rnd(-10, 20) }); if (n >= 2) items.Add(new Item { k = "key", x = CXM + 80, y = CYM }); Sfx("win"); Banner("빙고 " + n + "줄! 피 +" + 5 * n + (n >= 2 ? " · 열쇠" : "")); }
                else Toast("빙고 실패: 완성된 줄이 없다");
            }
        }
        void ThemeStep(float dt)
        {
            var r = room; if (r == null || r.theme == null) return;
            foreach (var o in obs) { if (o.jack > 0) o.jack -= dt; if (o.ring > 0) o.ring -= dt; }
            if (r.bingoSw >= 0) r.bingoSw += dt;
            foreach (var it in items.ToArray()) if (it.k == "pachi" && it.anim >= 0)
                {
                    it.anim += dt; if (it.anim < 1.6f) continue;
                    int v = it.reward; it.anim = -1; it.left--;
                    it.ob.jack = v > 0 ? (v >= 5 ? 2.4f : 1.2f) : 0;
                    if (v > 0) { Sfx("win"); for (int i = 0; i < Mathf.Min(v, CHIP_PILE_MAX); i++) items.Add(new Item { k = "chip", x = it.x + rnd(-20, 20), y = it.y + rnd(8, 22) }); } else Sfx("lose");
                    FloatText(v > 0 ? "+" + v + "피" : "꽝", it.x, it.ob.y - 8, 1, -25);
                    if (it.left <= 0) { it.ob.glow = false; items.Remove(it); }
                }
        }
        static bool rouletteAny;
        bool AddRoulette() /* boss reward side room: now the angel statue room with a rift (user 2026-12-11) */
        {
            var b = room;
            foreach (var (x, y, _, _) in shuffle(CellsOf(b).ToList())) foreach (var d in shuffle(DIRS.Keys.ToList()))
                {
                    int nx = x + DIRS[d].Item1, ny = y + DIRS[d].Item2;
                    if (nx < 0 || ny < 0 || nx > 8 || ny > 8 || map.g.ContainsKey(K(nx, ny))) continue;
                    if (!rouletteAny && DIRS.Values.Any(v => map.g.TryGetValue(K(nx + v.Item1, ny + v.Item2), out var q) && q != b)) continue;
                    var r = new Room { x = nx, y = ny, w = 1, h = 1, type = "roulette", cleared = true, d = b.d + 1, par = b, init = true };
                    r.items.Add(new Item { k = "rift", x = 40 + CW / 2, y = 30 + CH / 2 }); r.obs.Add(new Obs { k = "statue", x = CW / 2, y = CH / 2 - 120, w = 80, h = 60 });
                    map.g[K(nx, ny)] = r; map.list.Add(r); doors = DoorsOf(room); return true;
                }
            if (!rouletteAny) { rouletteAny = true; bool ok = AddRoulette(); rouletteAny = false; return ok; }
            return false;
        }

        // ---------- clear / reset effects ----------
        void ResetFx() { fx.Clear(); tr = null; flash = 0; shake = 0; hurtV = 0; }
        void ClearFx(int first)
        {
            void Burst(float x, float y, int n, string c, float v) { for (int i = 0; i < n; i++) { float a = rnd(0, 6.28f), s = rnd(60, v); fx.Add(new Fx { x = x, y = y, vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s, t = rnd(.5f, 1f), c = c, sz = 3 }); } }
            foreach (var o in doors) { var q = DoorPos(o); fx.Add(new Fx { ring = true, x = q.x, y = q.y, t = .5f, rc = "#ffd166", rr = 30 }); Burst(q.x, q.y, 6, "#fff3c4", 120); }
            var news = items.Skip(first).ToList();
            if (news.Count == 0) { Burst(CXM, CYM, 16, "#ffffff66", 120); return; }
            // shortcut: coin/card particles are plain dots (the original draws spinning coins and cards); upgrade with the FXA particle kinds.
            foreach (var it in news)
                switch (it.k)
                {
                    case "chip": Burst(it.x, it.y, 3, "#eeeeee", 200); break;
                    case "item": case "act": Burst(it.x, it.y, 22, "#ffd166", 160); break;
                    case "pack": Burst(it.x, it.y, 16, "#c8202c", 200); break;
                    case "key": Burst(it.x, it.y, 12, "#fff3c4", 100); break;
                    case "heart": case "soul": Burst(it.x, it.y, 12, "#ff7a84", 120); break;
                    case "stairs": fx.Add(new Fx { ring = true, x = it.x, y = it.y, t = 1, rc = "#b4dcff", rr = 60 }); break;
                    default: Burst(it.x, it.y, 6, "#ffffff66", 100); break;
                }
        }
        string endTitle, endDesc;
        void EndRun(bool win)
        {
            state = win ? "end" : "dead"; modal = null;
            endTitle = win ? "지옥 쿠데타 성공!" : "영혼이 꺼졌다";
            endDesc = (win ? "타락천사를 쓰러뜨렸다. " : "") + FloorShown + "층 도달 · 처치 " + kills + " · 시간 " + Mathf.FloorToInt(time / 60) + "분 " + Mathf.FloorToInt(time % 60) + "초 · 성물 " + RELICS[relic.id].n;
        }

        // ---------- screens (the original uses HTML overlays; here IMGUI windows in the same order of steps) ----------
        Item tableIt; float spinT = -1; int spinIdx; string spinMsg = "";
        void OpenTable(Item it) { tableIt = it; spinMsg = it.k == "dicet" ? (it.left > 0 ? "판돈을 고르세요" : "오늘은 여기까지") : ""; dice = new DiceState(); modal = it.k == "wheel" ? "wheel" : "dice"; if (modal == "dice") DicePokerFx.Open(this);  }
        void ReturnDeck(Holding c) { if (c != null && c.suit != "B" && c.suit != "X") deck.Add(new Holding(c.suit, c.rank)); }
        void CloseModal() { modal = null; selected = null; tableIt = null; }
        float PackAtk(List<Holding> cs) => Attack(cs, HandOf(cs));

        void ModCards(int n) { foreach (var c in cards) if (c.suit != "X") c.value = Mathf.Max(1, c.value + n); Calc(); }
        Holding DrawDeck() { if (deck.Count == 0) return null; int i = UnityEngine.Random.Range(0, deck.Count); var c = deck[i]; deck.RemoveAt(i); return c; }
        // DiscardFx.cs DiscardPick screen replaces the old IMGUI "swap" list; cancel drops a pack card on the floor
        void BeginDiscardPick(Item it, Vector2? from = null) { selected = it; modal = "discard"; DiscardPick.Begin(it.card, i => { if (Pay(it)) TakeCard(it, i); CloseModal(); }, () => { if (it.fromPack) { items.Remove(it); DropCard(it.card); } CloseModal(); }, from); }
        void RerollCards() { for (int i = 0; i < cards.Count; i++) { var nc = DrawDeck(); if (nc == null) continue; DiscardFx.PlaySlot(cards[i], i); ReturnDeck(cards[i]); cards[i] = nc; } Calc(); }

        class DiceState { public string ph = "bet"; public int[] d = { 1, 2, 3, 4, 5 }; public bool[] h = new bool[5]; public int bet, win, dn, bas; }
        DiceState dice = new();
        static readonly (string n, float m)[] DR = { ("노 페어", 0), ("원 페어", 0), ("투 페어", 0), ("트리플", 1), ("스트레이트", 2), ("풀하우스", 1.5f), ("포카드", 3), ("파이브", 10) };
        static int DRank(int[] d)
        {
            var n = d.GroupBy(v => v).Select(g => g.Count()).OrderByDescending(v => v).ToArray(); var s = d.OrderBy(v => v).ToArray();
            if (n[0] == 5) return 7; if (n[0] == 4) return 6; if (n[0] == 3 && n[1] == 2) return 5; if (n.Length == 5 && s[4] - s[0] == 4) return 4; if (n[0] == 3) return 3; if (n[0] == 2 && n[1] == 2) return 2; return n[0] == 2 ? 1 : 0;
        }
        void DiceSettle()
        {
            var D = dice; D.h = new bool[5]; int r = DRank(D.d); float m = DR[r].m; float x = tableIt.x, y = tableIt.y + 90; D.win = Mathf.RoundToInt(D.bet * m);
            string t = DR[r].n + (m > 0 ? " ×" + m : " · 꽝"); var ex = new List<string>();
            if (D.bet >= 6 && r >= 5) { items.Add(new Item { k = "pack", x = x - 50, y = y }); ex.Add("타로 카드팩"); }
            if (D.bet >= 12 && r >= 6) { items.Add(new Item { k = "pack", pt = "item", x = x + 50, y = y }); ex.Add("타로 카드팩"); }
            if (ex.Count > 0) t += " + " + string.Join("·", ex) + " (방에 놓였다)";
            Sfx(m > 1 || ex.Count > 0 ? "win" : m > 0 ? "coin" : "lose"); spinMsg = t; D.ph = D.win > 0 ? "won" : "bet";
        }

        GUIStyle mBox, mBtn, mTxt;
        void ModalGUI()
        {
            if ((modal == null || modal == "pack" || modal == "debt" || modal == "discard" || modal == "dicefx" || modal == "wheelfx" || modal == "pick" || modal == "map" || modal == "pause") && state != "end") return; // slotspin: the spin presentation draws itself // the pack screen is drawn on the HUD canvas (PackFx.cs)
            var v = View(); float k = v.width / W;
            if (mBox == null) { mBox = new GUIStyle(GUIStyle.none); mBtn = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                mBtn.normal.textColor = new Color(1,.94f,.83f); mBtn.hover.textColor = new Color(1,.72f,.23f); mBtn.active.textColor = Color.white; mTxt = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperCenter }; }
            mBtn.font = mTxt.font = font; mBtn.fontSize = Mathf.RoundToInt(15 * k); mTxt.fontSize = Mathf.RoundToInt(15 * k);
            var big = new GUIStyle(mTxt) { fontSize = Mathf.RoundToInt(28 * k), fontStyle = FontStyle.Bold }; if (TitleFace) { big.font = TitleFace; big.fontStyle = FontStyle.Normal; } big.normal.textColor = new Color(.91f, .76f, .35f);
            GUI.color = new Color(1, 1, 1, .75f); GUI.DrawTexture(v, Texture2D.blackTexture); GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(v.x + v.width * .1f, v.y + v.height * .08f, v.width * .8f, v.height * .84f), mBox);
            bool B(string s, bool ok = true) { GUI.enabled = ok; bool r = GUILayout.Button(s, mBtn, GUILayout.Height(34 * k)); GUI.enabled = true; return r; }
            void Tx(string s, GUIStyle g = null) => GUILayout.Label(s, g ?? mTxt);
            if (state == "end") { Tx(endTitle, big); Tx(endDesc); if (B("다시 하기") && !TransitionFx.Busy) TransitionFx.Play(TransitionFx.Kind.Suits, NewRun); }
            else if (modal == "reroll1")
            {
                Tx("한 장 리롤", big); Tx("바꿀 카드를 고르세요. 덱의 무작위 카드로 바뀝니다.");
                for (int i = 0; i < cards.Count; i++) if (B(CardName(cards[i]) + " (" + cards[i].value + ") 바꾸기")) { RerollOne(i); modal = null; break; }
                if (B("취소")) modal = null;
            }
            else if (modal == "swap")
            {
                var it = selected; Tx("카드 교체", big);
                Tx("새 카드 " + CardName(it.card) + " (공격력 " + it.card.value + ")" + (it.price > 0 ? " · 가격 " + Cost(it) + "피" : "") + ". 버릴 카드를 고르세요.");
                for (int i = 0; i < cards.Count; i++) if (B(CardName(cards[i]) + " (" + cards[i].value + ") 버리기")) /* user: curse cards can be discarded too */ { if (Pay(it)) TakeCard(it, i); CloseModal(); break; }
                if (B("취소")) { if (it.fromPack) { items.Remove(it); DropCard(it.card); } CloseModal(); }
            }
            else if (modal == "dice")
            {
                var D = dice; var it = tableIt; Tx("다이스 포커", big);
                GUILayout.BeginHorizontal();
                if (D.ph == "dbl" || D.ph == "dres") GUILayout.Label("기준 " + D.bas, mBtn, GUILayout.Height(60 * k));
                for (int i = 0; i < D.d.Length; i++) { if (GUILayout.Button(D.h[i] ? "✓ " + D.d[i] : D.d[i].ToString(), mBtn, GUILayout.Height(60 * k)) && D.ph == "hold") D.h[i] = !D.h[i]; }
                GUILayout.EndHorizontal(); Tx(spinMsg);
                if (D.ph == "bet")
                {
                    foreach (int b in new[] { 3, 6, 12 }) if (B(b + "피 걸기", chips >= b && it.left > 0)) { chips -= b; it.left--; Sfx("dice"); dice = D = new DiceState { ph = "hold", bet = b, d = Enumerable.Range(0, 5).Select(_ => ri(1, 6)).ToArray() }; spinMsg = DR[DRank(D.d)].n + " · 남길 주사위를 클릭하고 한 번 더 굴릴 수 있다"; }
                    if (B("나가기 (" + it.left + "판 남음)")) CloseModal();
                }
                else if (D.ph == "hold")
                {
                    int n = D.h.Count(x => x);
                    if (B(n > 0 ? "나머지 다시 굴리기 (고정 " + n + "개)" : "전부 다시 굴리기")) { Sfx("dice"); for (int i = 0; i < 5; i++) if (!D.h[i]) D.d[i] = ri(1, 6); DiceSettle(); }
                    else if (B("이대로 정산")) DiceSettle();
                }
                else if (D.ph == "won")
                {
                    if (B("피 " + D.win + "개 받기")) { chips += D.win; Sfx("coin"); spinMsg = "피 " + D.win + "개를 받았다"; D.ph = "bet"; }
                    else if (B("더블 업 (하이/로우)", D.dn < 3)) { D.ph = "dbl"; D.bas = ri(1, 6); D.dn++; D.d = new int[0]; spinMsg = "왼쪽 주사위(" + D.bas + ")보다 다음 주사위가 높을까 낮을까? 같으면 무승부 · 상금 " + D.win + "피"; }
                }
                else if (D.ph == "dbl")
                {
                    int g = B("더 높다") ? 1 : B("더 낮다") ? -1 : 0;
                    if (g != 0)
                    {
                        Sfx("dice"); int v2 = ri(1, 6), c = Math.Sign(v2 - D.bas); D.d = new[] { v2 }; D.h = new bool[1];
                        if (c == 0) { spinMsg = v2 + ": 무승부, 상금 " + D.win + "피 유지"; D.ph = "won"; }
                        else if (c == g) { D.win *= 2; Sfx("win"); spinMsg = v2 + ": 성공! 상금 " + D.win + "피" + (D.dn >= 3 ? " (더블 업 최대)" : ""); D.ph = "won"; }
                        else { Sfx("lose"); spinMsg = v2 + ": 실패, 상금을 잃었다"; D.win = 0; D.ph = "bet"; }
                    }
                }
            }
            GUILayout.EndArea();
        }
        void ModalStep(float dt)
        {
            if (modal == "pack") PackStep(dt);
            if (modal == "pick") PickStep(dt);
        }
    }
}
