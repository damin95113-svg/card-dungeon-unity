// Card faces from Resources/Cards (card art thread): the HUD hand row and thrown / held cards use the real art.
// Skin is not decided yet: "normal" by default (CardSkin). Editions are not separate art; the HUD draws an edition-coloured rim.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        public static string CardSkin = "normal"; // red | black | normal | negative
        readonly Dictionary<string, Texture2D> cardTex = new();
        readonly Dictionary<string, Sprite> cardSp = new();
        Texture2D CardTex(string suit, int rank)
        {
            string p = suit == "B" ? "Cards/bluff" : suit == "J" ? $"Cards/{CardSkin}/joker" : $"Cards/{CardSkin}/{suit}{rank}";
            if (!cardTex.TryGetValue(p, out var t)) { t = Resources.Load<Texture2D>(p); if (t) t.filterMode = FilterMode.Bilinear; cardTex[p] = t; }
            return t;
        }
        Sprite CardSprite(string suit, int rank)
        {
            string k = suit + rank;
            if (cardSp.TryGetValue(k, out var s)) return s;
            var t = CardTex(suit, rank); s = t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), t.width) : null; // 1 unit wide
            return cardSp[k] = s;
        }

        // ---- thrown / held cards: flat sprites on the floor (queued during Draw, placed in SyncBillboards) ----
        readonly List<(object key, Sprite sp, float x, float y, float w, float rot, float a)> flatCards = new();
        void FlatCard(object key, string suit, int rank, float x, float y, float w, float h, float rot, float a)
        {
            var sp = CardSprite(suit, rank); if (!sp) { DrawCardShape(x, y, w, h, suit, rank == 14 ? "A" : rank.ToString(), rot); return; }
            flatCards.Add((key, sp, x, y, w, rot, a));
        }
        void PlaceFlatCards()
        {
            foreach (var (key, sp, x, y, w, rot, a) in flatCards)
            {
                if (!bill.TryGetValue(key, out var r)) { r = new GameObject("card").AddComponent<SpriteRenderer>(); r.sortingOrder = 9; r.sharedMaterial = billMat; bill[key] = r; }
                billUsed.Add(key); r.gameObject.SetActive(true); r.sprite = sp; r.flipX = false; r.color = new Color(1, 1, 1, a);
                // canvas rotation rot turns the card's up axis; on the floor that is a yaw about +Y
                r.transform.position = new Vector3(x / 40f, .05f, -y / 40f); r.transform.rotation = Quaternion.Euler(90, rot * Mathf.Rad2Deg, 0); r.transform.localScale = Vector3.one * (w / 40f);
            }
            flatCards.Clear();
        }

    }
}
