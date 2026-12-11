// Item cards (user redesign 2026-12-10): items no longer drop on pedestals. They come only as item cards,
// from item card packs (pack pt "item") and from the slot machine. Rarity: 0 curse, 1 normal, 2 epic, 3 legendary.
// Curse cards (suit "X") sit in the separate curse slots (CurseSlots.cs, 3 max, oldest pushed out) and work while held.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public class ItemCard
    {
        public readonly string id, name, desc, icon; public readonly int rar; public readonly bool once;
        public ItemCard(string id, string name, string desc, string icon, int rar, bool once = false) { this.id = id; this.name = name; this.desc = desc; this.icon = icon; this.rar = rar; this.once = once; }
    }
    public partial class CardDungeon
    {
        public static readonly string[] RAR_N = { "저주", "노말", "에픽", "전설" };
        public static readonly string[] RAR_C = { "#e0414b", "#d9d9d9", "#b36bff", "#ffc93c" };
        static readonly ItemCard[] ITEMS =
        {
            // normal
            new("homing", "유도탄", "카드가 가까운 적을 따라간다", "target", 1),
            new("finger", "손끝의 감각", "공격력 +5", "dart", 1),
            new("dup", "복제 마술", "손패의 무작위 카드 1장을 복제한다", "mirror", 1, true),
            new("trade", "피의 거래", "하트 1칸을 칩 20개로 바꾼다", "contract", 1, true),
            new("pick1", "한 장 리롤", "손패 카드 1장을 골라 덱의 다른 카드로 바꾼다", "cups", 1, true),
            new("bounce", "고무공 마술", "카드가 벽에 2회 튕긴다", "ball", 1),
            new("smoke", "연막탄", "피격 시 10% 확률로 회피", "smoke", 1),
            new("hypno", "최면 추", "적중 시 12% 확률로 1초 기절 (보스 제외)", "hypno", 1),
            new("eye", "천리안", "층 지도 전체 공개", "eye", 1),
            // normal: plain stat cards (user request 2026-12-10)
            new("quick", "빠른 손", "연사 +12%", "dart", 1),
            new("shoes", "댄스 슈즈", "이동 속도 +10%", "box", 1),
            new("scope", "딜러의 시야", "사거리 +20%", "eye", 1),
            new("wrist", "스냅 손목", "카드 속도 +15%", "boomerang", 1),
            new("sharp", "날 선 모서리", "공격력 +8%", "sword", 1),
            new("lucky", "행운의 동전", "치명타 확률 +8%", "chips", 1),
            new("tumble", "공중제비", "구르기 쿨타임 -15%", "storm", 1),
            new("gloves", "실크 장갑", "피격 후 무적 시간 +20%", "lock", 1),
            new("wide", "넓은 카드", "카드 크기 +20%", "weight", 1),
            new("push", "밀어내기", "적중 시 넉백 +10", "ball", 1),
            new("spark", "정전기", "적중 시 10% 확률로 연쇄 (피해 60%)", "lightning", 1),
            new("ember", "불씨", "적중 시 화상 (초당 공격력 10%)", "flame", 1),
            new("coin2", "동전 주머니", "칩 획득 +20%", "vip", 1),
            new("redsuit", "빨간 정장", "하트 드랍 확률 +50%", "contract", 1),
            new("dodge", "눈치", "피격 시 5% 확률로 회피", "smoke", 1),
            // epic
            new("shotgun", "샷건 카드", "카드 5장이 부채꼴로 퍼진다. 사거리 -45%, 장당 공격력 -55%", "wand3", 2),
            new("bank", "뱅크롤", "칩 10개마다 공격력 +1", "chips", 2),
            new("reroll3", "셔플 마스터", "손패 전체 리롤 3회 획득 (R키)", "storm", 2, true),
            new("heavy", "납 아령", "카드가 커지고 공격력 +60%, 연사 -30%", "weight", 2),
            new("pierce", "마술사의 검", "카드가 적 2명을 관통", "sword", 2),
            new("boomer", "부메랑", "카드가 사거리 끝에서 되돌아오며 관통, 연사 -15%", "boomerang", 2),
            new("bolt", "번개 손가락", "적중 시 30% 확률로 근처 적에게 연쇄 (피해 60%)", "lightning", 2),
            new("fire", "불꽃 마술", "적중 시 3초 화상 (초당 공격력 30%)", "flame", 2),
            new("juggle", "저글링 공", "주위를 도는 카드 2장 (닿으면 공격력 50%)", "orbit", 2),
            // legendary
            new("rich", "백만장자", "칩이 999개가 된다. 대신 카드를 던질 때마다 칩 1개가 닳고, 칩이 없으면 던질 수 없다", "vip", 3),
            new("glass", "유리대포", "공격력 2배, 최대 체력이 하트 1칸이 된다", "crystal", 3),
            new("saw", "톱 마술", "적중하면 작은 카드 3장으로 분열 (장당 40%), 공격력 +15%", "saw", 3),
            new("doves", "모자 속 비둘기", "4번 던질 때마다 유도 비둘기 (공격력 150%), 연사 +10%", "hat", 3),
            new("ghost", "유령 손수건", "카드가 장애물을 통과, 사거리 +20%", "ghost", 3), // user: promoted to legendary
            // curse (bound to the hand)
            new("back", "거꾸로 걷기", "이동 방향이 반대가 된다", "box", 0),
            new("blind", "블라인드", "손패가 가려져 보이지 않는다", "lock", 0),
            new("shackle", "납 족쇄", "이동 속도 -25%", "weight", 0),
            new("rust", "녹슨 카드", "공격력 -20%", "sword", 0),
            new("leak", "구멍 난 주머니", "칩 획득 -50%", "chips", 0),
            new("dizzy", "멀미", "구르면 화면이 잠깐 빙글 돈다", "storm", 0),
            new("thirteen", "미신", "13번째로 던진 카드는 항상 빗나간다", "target", 0),
            new("fly", "똥파리", "똥파리가 머리 위를 계속 맴돈다. 효과는 없고 그냥 창피하다", "lock", 0),
        };
        readonly List<ItemCard> icards = new(); // persistent item cards held this run (curses included)
        int rerolls;
        static ItemCard IC(string id) => ITEMS.First(i => i.id == id);
        bool Has(string id) => icards.Any(i => i.id == id) || curses.Any(c => c.edition == id);
        public bool BlindHand => Has("blind"); // HUD: draw hand cards face down
        int MaxHp => Has("glass") ? 2 : 6;

        void ApplyItems(Stats t)
        {
            foreach (var id in icards.Select(i => i.id).Concat(curses.Select(c => c.edition)))
                switch (id)
                {
                    case "homing": t.homing += 1; break;
                    case "bounce": t.bounce += 2; break;
                    case "ghost": t.spectral = 1; t.range *= 1.2f; break;
                    case "smoke": t.dodge = Mathf.Min(.3f, t.dodge + .1f); break;
                    case "hypno": t.stunP += .12f; break;
                    case "eye": t.reveal = 2; break;
                    case "quick": t.rate *= 1.12f; break;
                    case "shoes": t.spd *= 1.1f; break;
                    case "scope": t.range *= 1.2f; break;
                    case "wrist": t.shot *= 1.15f; break;
                    case "sharp": t.dmgMul *= 1.08f; break;
                    case "lucky": t.crit += .08f; break;
                    case "tumble": t.rollCd *= .85f; break;
                    case "gloves": t.ifr *= 1.2f; break;
                    case "wide": t.size *= 1.2f; break;
                    case "push": t.knock += 10; break;
                    case "spark": t.chain += .1f; break;
                    case "ember": t.burn += .1f; break;
                    case "coin2": t.chipM *= 1.2f; break;
                    case "redsuit": t.heartP *= 1.5f; break;
                    case "dodge": t.dodge = Mathf.Min(.3f, t.dodge + .05f); break;
                    case "shotgun": t.spread += 4; t.range *= .55f; t.dmgMul *= .45f; t.rate *= .8f; break;
                    case "heavy": t.size *= 1.8f; t.dmgMul *= 1.6f; t.knock += 22; t.rate *= .7f; t.shot *= .75f; break;
                    case "pierce": t.pierce += 2; break;
                    case "boomer": t.boom = 1; t.rate *= .85f; break;
                    case "bolt": t.chain += .3f; break;
                    case "fire": t.burn += .3f; break;
                    case "juggle": t.orbit += 2; break;
                    case "glass": t.dmgMul *= 2; break;
                    case "saw": t.split += 1; t.dmgMul *= 1.15f; break;
                    case "doves": t.dove += 1; t.rate *= 1.1f; break;
                    case "shackle": t.spd *= .75f; break;
                    case "rust": t.dmgMul *= .8f; break;
                    case "leak": t.chipM *= .5f; break;
                }
        }
        float ItemFlat() => (Has("finger") ? 5 : 0) + (Has("bank") ? chips / 10 : 0);

        // rarity roll for non-curse item cards; better odds on later floors
        ItemCard RollItem(bool curse = false)
        {
            if (curse) { var cs = ITEMS.Where(i => i.rar == 0 && !Has(i.id)).ToList(); return pick(cs.Count > 0 ? cs : ITEMS.Where(i => i.rar == 0).ToList()); }
            int f = Mathf.Max(0, floorN - 1); float[] w = { 0, 90 - 2.5f * f, 8 + 1.75f * f, 2 + .75f * f }; // user: normal ~90%
            float x = rand * w.Sum(); int r = 1; for (int i = 1; i < 4; i++) if ((x -= w[i]) <= 0) { r = i; break; }
            var c2 = ITEMS.Where(i => i.rar == r && (i.once || !Has(i.id))).ToList();
            if (c2.Count == 0) c2 = ITEMS.Where(i => i.rar > 0 && (i.once || !Has(i.id))).ToList();
            return c2.Count > 0 ? pick(c2) : IC("dup");
        }

        void GiveItem(ItemCard ic)
        {
            Sfx(ic.rar == 0 ? "lose" : "chime");
            if (ic.rar == 0) { BindCurse(ic); return; }
            switch (ic.id)
            {
                case "dup":
                    {
                        var hs = cards.Where(c => c.suit != "X").ToList(); if (hs.Count == 0) { Toast("복제할 카드가 없다"); break; }
                        var s = pick(hs); var cp = new Holding(s.suit, s.rank, s.edition) { value = s.value };
                        if (cards.Count < 5) cards.Add(cp); else DropCard(cp); Toast("복제: " + CardName(cp)); break;
                    }
                case "trade": hp = Mathf.Max(1, hp - 2); chips += 20; Toast("하트 1칸을 바쳐 피 20을 얻었다"); break;
                case "pick1": if (cards.Count > 0) { modal = "reroll1"; } else Toast("바꿀 카드가 없다"); break;
                case "reroll3": rerolls += 3; Toast("R키로 손패 다시 뽑기 · " + rerolls + "회"); break;
                case "rich": chips = 999; break;
                case "glass": hp = Mathf.Min(hp, 2); break;
            }
            if (!ic.once) icards.Add(ic);
            if (ic.id != "dup" && ic.id != "trade" && ic.id != "reroll3") PickupFloat(ic.name, RAR_C[ic.rar]); /* the pack screen already showed what it does */
            Calc();
        }
        // a curse goes into the curse slots (CurseSlots.AddCurse), not the poker hand
        void BindCurse(ItemCard ic)
        {
            var curse = new Holding("X", 0, ic.id) { value = 0 };
            AddCurse(curse);
            PickupFloat("저주 · " + ic.name, "#ff5a72"); Calc();
        }
        // R key: reroll every hand card; a rerolled curse is gone (ReturnDeck skips "X")
        void RerollHand()
        {
            if (rerolls <= 0 || cards.Count == 0) return;
            rerolls--; for (int i = 0; i < cards.Count; i++) RerollOne(i, false); Calc(); Toast("손패를 다시 뽑았다 · 남은 " + rerolls + "회");
        }
        // reroll1 modal: swap one chosen hand card for a random deck card
        void RerollOne(int i, bool calc = true)
        {
            if (i < 0 || i >= cards.Count) return;
            var nc = DrawDeck(); if (nc == null) return;
            DiscardFx.PlaySlot(cards[i], i); ReturnDeck(cards[i]); cards[i] = nc; if (calc) { Calc(); Toast("교체: " + CardName(nc)); }
        }
        // call before every basic throw: false = can't throw (백만장자 with 0 chips)
        bool ItemThrow()
        {
            throwN++; missShot = Has("thirteen") && throwN % 13 == 0; // 미신: this throw's cards do 0 damage
            if (!Has("rich")) return true;
            if (chips <= 0) { Toast("던질 피가 없다"); return false; }
            chips--; if (Has("bank")) Calc(); return true;
        }
        // 똥파리 (gag curse): call while drawing the world layer (cx == cw), after the player
        void DrawFly()
        {
            if (!Has("fly")) return;
            for (int k = 0; k < 2; k++) // two flies, opposite sides of the circle
            {
                float a = time * (5 + k) + k * 3.1f, fx = px + Mathf.Cos(a) * 16 + Mathf.Sin(time * 13 + k) * 2, fy = py - 34 + Mathf.Sin(a * 2) * 4;
                cx.stand(fx, py); bool up = Mathf.Sin(time * 60 + k) > 0;
                cx.fillStyle = "#cfe8ffb0"; cx.beginPath(); cx.ellipse(fx - 3, fy - (up ? 4 : 2), 3, up ? 2.5f : 1.2f, 0, 0, 7); cx.fill(); cx.beginPath(); cx.ellipse(fx + 3, fy - (up ? 4 : 2), 3, up ? 2.5f : 1.2f, 0, 0, 7); cx.fill();
                cx.fillStyle = "#2a3a22"; cx.beginPath(); cx.ellipse(fx, fy, 3.5f, 2.6f, 0, 0, 7); cx.fill();
                cx.flat();
            }
        }
        int throwN; bool missShot; float dizzy;
        void ItemOnRoll() { if (Has("dizzy")) dizzy = .5f; } // call when a roll starts
        float ItemCamRoll(float dt) { if (dizzy <= 0) return 0; dizzy = Mathf.Max(0, dizzy - dt); return (1 - dizzy / .5f) * 360; } // 멀미: camera roll in degrees, one full turn
        float MoveSign => Has("back") ? -1 : 1; // multiply the WASD input
        string ItemLine(ItemCard c) => "[" + RAR_N[c.rar] + "] " + c.name + "\n" + c.desc;
    }
}
