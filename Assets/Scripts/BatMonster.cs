// Bat minion (user approved 2026-12-11, package _bat_monster/): 8-frame wing loop, 38x44 px frames, about 90 ms a frame.
// It flies: the body floats about a character height over a soft floor shadow and bobs with the wing beat.
// No hit frames yet, so a hit shows an all-white copy of the frame.
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        Sprite[] batN, batW;
        const float BAT_SC = .44f, BAT_LIFT = .62f; // 1 dot = 2 px at 1080p (about 88 px tall); body centre about 1.3 units over the floor
        void BatBill(Ent e)
        {
            if (batN == null)
            {
                batN = Sheet("bat_fly", 8); var t = batN[0].texture; var cs = t.GetPixels(); for (int i = 0; i < cs.Length; i++) cs[i] = new Color(1, 1, 1, cs[i].a);
                var w = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; w.SetPixels(cs); w.Apply();
                batW = new Sprite[8]; for (int i = 0; i < 8; i++) batW[i] = Sprite.Create(w, batN[i].rect, new Vector2(.5f, 0), batN[i].pixelsPerUnit);
            }
            float ft = time / .09f + (e.GetHashCode() & 7); int fi = Mathf.FloorToInt(ft) % 8; float bob = Mathf.Sin(ft / 8f * 6.283f) * .08f;
            Bill(e, (FlashWhite(e) ? batW : batN)[fi], e.x, e.y, BAT_SC, e.x > px, e.spawn > 0 ? .35f : 1, 0, BAT_LIFT + bob);
            bill[e].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // it gets the soft painted shadow instead
        }
        void BatShadow(Ent e)
        {
            cx.fillStyle = "#000000"; cx.globalAlpha = .2f; cx.beginPath(); cx.ellipse(e.x, e.y, 22, 13, 0, 0, 7); cx.fill();
            cx.globalAlpha = .3f; cx.beginPath(); cx.ellipse(e.x, e.y, 15, 8, 0, 0, 7); cx.fill(); cx.globalAlpha = 1;
        }
    }
}
