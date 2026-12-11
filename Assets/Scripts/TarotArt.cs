// Tarot card art (user 2026-12-11): pixel major-arcana atlas from the tarot thread, shown on tarot pick cards.
// Atlas spec: 8 columns of 128x208 cells, arcana 0-21 in order, cell 22 = card back.
// Cursed variants: Resources/Tarot/tarot_atlas_cursed_1x.bytes (same layout, purple) is used for reversed picks;
// without it a reversed card is drawn upside down. Atlases are .bytes so the pixels stay exact.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly Dictionary<string, int> ARCANA = new() { ["magician"] = 1, ["emperor"] = 4, ["hierophant"] = 5, ["lovers"] = 6, ["hermit"] = 9, ["death"] = 13, ["star"] = 17, ["judgement"] = 20, ["world"] = 21 };
        static Texture2D tarotAtlas, tarotCursed; static bool tarotLoaded;
        static Texture2D LoadAtlas(string name)
        {
            var b = Resources.Load<TextAsset>("Tarot/" + name); if (!b) return null; // stored as .bytes so the pixels stay exact
            var t = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.LoadImage(b.bytes); return t;
        }
        /// <summary>Two lines under the selected tarot card: name, then effect (and the curse for a reversed card). User 2026-12-11: clean, no quotes or symbols.</summary>
        void TarotPanel(PickOpt o)
        {
            var t = TAROT.First(q => q.id == o.tarot); string acc = o.rev ? "#c08bff" : "#ffd166"; float y0 = 392; /* lowered with the card fan */
            cx.textAlign = "center"; cx.textBaseline = "middle";
            cx.font = "400 24px Black Han Sans"; ShadowText(t.n + (o.rev ? " 역방향" : ""), W / 2, y0 + 23, acc);
            cx.font = "700 15px Noto Sans KR";
            if (!o.rev) { ShadowText(t.d, W / 2, y0 + 51, "#ffffff"); return; }
            string a = t.d + "   ", b = "저주 " + o.cname; float wa = cx.measureText(a).width, wb = cx.measureText(b).width, sx = W / 2 - (wa + wb) / 2;
            cx.textAlign = "left"; ShadowText(a, sx, y0 + 51, "#ffffff"); ShadowText(b, sx + wa, y0 + 51, "#ff5a72"); cx.textAlign = "center";
        }
        static readonly Dictionary<(int, bool), Sprite> tarotSp = new();
        /// <summary>Sprite of arcana card `id` (TAROT id, or null for the back); reversed = cursed variant (upside down if that atlas is missing).</summary>
        internal static Sprite TarotSprite(string id, bool reversed)
        {
            if (!tarotLoaded) { tarotLoaded = true; tarotAtlas = LoadAtlas("tarot_atlas_1x"); tarotCursed = LoadAtlas("tarot_atlas_cursed_1x"); }
            var tex = reversed && tarotCursed ? tarotCursed : tarotAtlas; if (!tex) return null;
            int i = id != null && ARCANA.TryGetValue(id, out var a) ? a : 22; bool cur = tex == tarotCursed;
            if (!tarotSp.TryGetValue((i, cur), out var sp)) tarotSp[(i, cur)] = sp = Sprite.Create(tex, new Rect(i % 8 * 128, tex.height - (i / 8 + 1) * 208, 128, 208), new Vector2(.5f, .5f), 1);
            return sp;
        }
        static readonly Dictionary<(int, bool), Texture2D> tarotTex = new();
        /// <summary>One card cut out of the atlas as its own texture (the pack screen maps a whole texture onto a card quad).</summary>
        internal static Texture2D TarotTex(string id, bool cursed)
        {
            var sp = TarotSprite(id, cursed); if (!sp) return null; var key = ((int)sp.rect.x * 10000 + (int)sp.rect.y, sp.texture == tarotCursed);
            if (tarotTex.TryGetValue(key, out var t)) return t;
            var r = sp.rect; t = new Texture2D(128, 208, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(sp.texture.GetPixels((int)r.x, (int)r.y, 128, 208)); t.Apply(); return tarotTex[key] = t;
        }
        /// <summary>Tarot pick through the card pack screen (user 2026-12-11): three tarot cards fan out face down, flip, take one.</summary>
        void TarotPackStart(List<PickOpt> opts, bool cursed)
        {
            if (pk != null && pk.rig) Destroy(pk.rig.gameObject);
            pk = new PackState { tar = opts, curse = cursed };
            modal = "pack"; PkBuild();
        }
        // card art sits on the HUD camera (layer 5) just in front of the canvas, so it draws under nothing but the pick texts
        readonly List<SpriteRenderer> pickArt = new();
        void PickArt(int i, PickOpt o, float cxp, float cyp, float h, float a)
        {
            while (pickArt.Count <= i) { var g = new GameObject("PickArt"); g.layer = 5; var r = g.AddComponent<SpriteRenderer>(); r.sortingOrder = 100; pickArt.Add(r); g.AddComponent<PickArtLife>(); }
            var sr = pickArt[i]; sr.sprite = TarotSprite(o.tarot, o.rev); sr.color = new Color(1, 1, 1, a); sr.enabled = sr.sprite;
            sr.transform.position = new Vector3(cxp, -cyp, -1); sr.transform.localScale = Vector3.one * (h / 208f);
            sr.transform.rotation = Quaternion.Euler(0, 0, o.rev && !tarotCursed ? 180 : 0); sr.GetComponent<PickArtLife>().last = Time.frameCount;
        }
    }
    public class PickArtLife : MonoBehaviour { public int last; void LateUpdate() { if (Time.frameCount - last > 1) GetComponent<SpriteRenderer>().enabled = false; } }
}
