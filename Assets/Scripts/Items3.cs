// Stage 3 floor items (port of the original drawItem's remaining kinds): soul, wheel label, pachinko/ticket-wheel marker,
// dice table, pedestals and tier pillars, cards (real card art, standing), passive and active items, packs, price tags.
// Item bodies stand up with Canvas2D.stand like enemies; shadows and floor rings stay flat.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly (string n, string c, string d)[] TIER = { ("일반", "#d9d9d9", "#5a5a5a"), ("희귀", "#4da3ff", "#1d4f8a"), ("영웅", "#b36bff", "#4d2280"), ("전설", "#ffc93c", "#8a5a00") };
        static readonly Dictionary<string, string> PACK_TAG = new() { ["S"] = "♠♠♠", ["H"] = "♥♥♥", ["D"] = "♦♦♦", ["C"] = "♣♣♣", ["high"] = "A K Q", ["holo"] = "HOLO", ["rain"] = "★★★", ["set"] = "SET", ["prem"] = "VIP", ["item"] = "★ITEM★" };
        readonly Dictionary<string, Sprite> cardSpUp = new();
        readonly List<(object key, Sprite sp, float x, float y, float w)> standCards = new();

        void DrawItemRest(Item it, float bob)
        {
            float x = it.x, y = it.y;
            switch (it.k)
            {
                case "hell": DrawHellItem(it, x, y, bob); Price(it); return;
                case "rift": DrawRift(it, bob); return; /* Rift.cs */
                case "soul": cx.stand(x, y + 6); cx.fillStyle = "#5aa9ff"; HeartPath(x, y - 9 + bob, 20); cx.flat(); Price(it); return;
                case "pachi": case "twheel":
                    cx.strokeStyle = $"rgba(255,209,102,{.4f + .3f * Mathf.Sin(time * 5):0.###})"; cx.lineWidth = 2; cx.beginPath(); cx.arc(x, y, 12, 0, 7); cx.stroke(); return;
                case "dicet": if (DicePokerTable.Current) DicePokerTable.Current.SetGlow(it.left > 0); Label("주사위 테이블" + (it.left > 0 ? " (" + it.left + "회)" : " (끝)"), x, y + 62, "#fff"); return; /* 3D table: DicePokerTable.cs */
            }
            if (it.k == "cashier") { cx.fillStyle = debt > 0 ? "#ff5a5a" : "#45d07a"; cx.font = "700 14px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; ShadowText(debt > 0 ? "빚 " + debt : "청산", x, y - 3, debt > 0 ? "#ff8585" : "#66ef9c"); Label("채무 상환 창구", x, y + 22, "#ffb3b3"); return; } // Debt.cs
            if (it.k is not ("card" or "pack")) return;
            if (it.k == "card") // packs float on their own glow (PackPickupFx), no pedestal
            {
                cx.stand(x, y + 20); cx.fillStyle = "#4a2a1a"; rr(x - 16, y + 6, 32, 14, 4); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 1.5f; cx.stroke(); cx.flat();
            }
            switch (it.k)
            {
                case "card":
                    if (it.card != null)
                    {
                        var sp = CardSpriteUp(it.card.suit, it.card.rank);
                        if (sp) standCards.Add((it, sp, x, y + 6 - 14 + bob - 18, 26)); // bottom edge of a 26x36 card centred at y-14
                        else { cx.stand(x, y + 20); DrawCardShape(x, y - 14 + bob, 26, 36, it.card.suit, it.card.rank == 14 ? "A" : it.card.rank.ToString(), Mathf.Sin(time * 2) * .08f); cx.flat(); }
                        Label(CardName(it.card) + " · 공격력 " + it.card.value, x, y + 36, "#fff");
                    }
                    break;
                case "pack":
                    {
                        var pt = it.pt ?? "basic";
                        if (pt == "relic") { DrawRelicOrb(it, x, y, bob); break; } /* new setting: white light relic orb (Relics.cs) */
                        DrawPackPickup(pt == "item" ? "basic" : pt, x, y, bob); // PackPickupFx.cs (pack thread); item-pack spots are tarot packs now
                        Label("타로 카드팩", x, y + 36, "#e6d6ff");
                    }
                    break;
            }
            Price(it);
        }
        void Price(Item it) { if (it.price > 0) Label(Cost(it) + "피", it.x, it.y - (it.k != "pack" ? 44 : it.pt == "relic" ? 76 : 92), "#e8c15a"); } /* packs and relic orbs stand taller */
        Sprite CardSpriteUp(string suit, int rank)
        {
            string k = suit + rank;
            if (cardSpUp.TryGetValue(k, out var s)) return s;
            var t = CardTex(suit, rank); s = t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, 0), t.width) : null; // pivot at the bottom edge
            return cardSpUp[k] = s;
        }
        void PlaceStandCards()
        {
            foreach (var (key, sp, x, y, w) in standCards) Bill(key, sp, x, y, w / 40f, false, 1);
            standCards.Clear();
        }
    }
}
