// Pixel sprites (player, card bat, chip slime, dice) stand upright on the 3D floor and face the camera.
// The 2D canvas still draws their floor shadows, tells and rings; only the bodies moved to sprites.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly Dictionary<string, string> ESPR = new() { ["bat"] = "card_bat", ["slime"] = "chip_slime", ["dice"] = "dice_5",
            ["archer"] = "../PixelNew/archer", ["spear"] = "../PixelNew/spear", ["ball"] = "../PixelNew/ball", ["stack"] = "../PixelNew/stack", ["turret"] = "../PixelNew/turret", ["vault"] = "../PixelNew/vault",
            ["mage"] = "../PixelNew/mage", ["dart"] = "../PixelNew/dart", ["wisp"] = "../PixelNew/wisp", ["sniper"] = "../PixelNew/sniper", ["rabbit"] = "../PixelNew/rabbit", ["hat"] = "../PixelNew/hat" };
        static readonly string[] BSPR = { "boss_dealer", "boss_jackpot", "boss_dice", "boss_highroller", "boss_house" };
        bool EnemySprite(Ent e, out string n) { n = null; if (e.k == "boss") { if (e.bi < 0 || e.bi >= BSPR.Length) return false; n = "../PixelNew/" + BSPR[e.bi]; return true; } return ESPR.TryGetValue(e.k, out n); }
        readonly Dictionary<string, Sprite[]> sheets = new();
        readonly Dictionary<object, SpriteRenderer> bill = new();
        readonly HashSet<object> billUsed = new();
        float lastPx, lastPy, walkT;

        Sprite[] Sheet(string name, int frames)
        {
            if (sheets.TryGetValue(name, out var s)) return s;
            var t = Resources.Load<Texture2D>(name.StartsWith("../") ? name.Substring(3) : "Pixel/" + name); // "../X" = Resources/X t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            int fw = t.width / frames; s = new Sprite[frames];
            // pivot at the feet; 1 world unit = 40 game px, the player's 16 px frame is 1.2 units tall like the mockup
            for (int i = 0; i < frames; i++) s[i] = Sprite.Create(t, new Rect(i * fw, 0, fw, t.height), new Vector2(.5f, 0), 16 / 1.2f);
            return sheets[name] = s;
        }
        void Bill(object key, Sprite sp, float x, float y, float scale, bool flip, float alpha, float squash = 0, float lift = 0)
        {
            if (!bill.TryGetValue(key, out var r)) { r = new GameObject("billboard").AddComponent<SpriteRenderer>(); r.sortingOrder = 10; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.sharedMaterial = billMat; bill[key] = r; }
            billUsed.Add(key); r.gameObject.SetActive(true);
            r.sprite = sp; r.flipX = flip; r.color = new Color(1, 1, 1, alpha);
            r.transform.position = new Vector3(x / 40f, .02f + lift, -y / 40f); r.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(cam3.transform.forward, Vector3.up)); /* upright, facing the camera */ r.transform.localScale = new Vector3(scale * (1 + squash), scale * (1 - squash), scale); // squash: hit reaction (HitFeel.cs)
        }
        void BuildProps()
        {
            var parent = room.g3.transform;
            void Prop(GameObject g) { UtsToonify.Apply(g); g.transform.SetParent(parent, true); } /* toon back on (user 2026-12-12) */
            /* hell set (user 2026-12-11): a pair of braziers by the top wall of every room */
            foreach (float bx in new[] { L + 70f, R - 110f }) { var br = Props3D.Fit("hell_brazier", bx, T + 4, 40, 40, 1.1f); Prop(br); Props3D.Glow(br.transform, new Vector3(0, 1.95f, 0), 5, 1.6f); }
            /* user 2026-12-11: a soft violet glow rising from under the floating floor */
            for (int gi = 0; gi < 4; gi++) for (float t = .2f; t < .9f; t += .3f)
            {
                float gx = gi < 2 ? L + (R - L) * t : gi == 2 ? L - 30 : R + 30, gy = gi == 0 ? T - 30 : gi == 1 ? B + 30 : T + (B - T) * t;
                var vl = new GameObject("PitGlow").AddComponent<Light>(); vl.type = LightType.Point; vl.color = new Color(.62f, .32f, 1f); vl.range = 4.5f; vl.intensity = 1.3f; vl.shadows = LightShadows.None;
                vl.transform.position = new Vector3(gx / 40f, -1.2f, -gy / 40f); vl.transform.SetParent(parent, true);
            }
            foreach (var spike in spk) Prop(Props3D.Fit("hell_spikes", spike.x, spike.y, spike.w, spike.h));
            foreach (var o in obs)
                switch (o.k)
                {
                    case "slot": for (int i = 0; i < Mathf.RoundToInt(o.w / TS); i++) { BrickBlock.Make(o.x + i * TS, o.y, TS, 1f).transform.SetParent(parent, true); } /* user: plain obstacle rows are hell bricks */
                        break;
                    case "dealer": case "pachi": case "bar": case "vault": case "crate":
                        Prop(Props3D.Fit("hell_" + o.k, o.x, o.y, o.w, o.h)); break;
                    case "tnt": { var g = Props3D.Fit("hell_barrel", o.x, o.y, o.w, o.h); Prop(g); trBarrel[o] = g; break; } /* 3D barrel (user 2026-12-12) */
                    case "rope": Prop(Props3D.Fit(o.w > 5 * TS ? "hell_rope6" : "hell_rope5", o.x, o.y, o.w, o.h)); break;
                    case "statue": { var g = Props3D.Fit("hell_statue", o.x + o.w / 2 - 32, o.y + o.h / 2 - 28, 64, 56, 1.05f) /* 1.6 put the head off screen at the zoomed camera */; Prop(g); var sl = new GameObject("StatueLight").AddComponent<Light>(); sl.type = LightType.Point; sl.color = new Color(1f, .85f, .6f); sl.range = 5; sl.intensity = .9f; sl.shadows = LightShadows.None; sl.transform.position = g.transform.position + new Vector3(0, 4.6f, -1.2f); sl.transform.SetParent(parent, true); break; }
                    case "chips": Prop(Props3D.Fit("hell_pillar", o.x, o.y, o.w, o.h, .9f)); break; /* user: chip stacks become pillars */
                    case "bj": { var g = Object.Instantiate(Resources.Load<GameObject>("Props/BlackjackTable/blackjack_table")); g.transform.position = new Vector3((o.x + o.w / 2) / 40f, 0, -(o.y + o.h / 2) / 40f); g.transform.localScale = Vector3.one * Mathf.Min(o.w / 200f, o.h / 80f); Prop(g); Props3D.Glow(g.transform, new Vector3(0, 2.2f, 0), 4.5f, .6f); break; } /* blackjack table thread */
                    case "roul": { for (float bx = 0; bx < o.w - 1; bx += TS) for (float by = 0; by < o.h - 1; by += TS) BrickBlock.Make(o.x + bx, o.y + by, TS, 1f).transform.SetParent(parent, true); break; }
                }
            foreach (var it in items) if (it.k == "dicet") Prop(DicePokerTable.Spawn(it.x, it.y).gameObject);
        }
        void SyncBillboards(float dt)
        {
            billUsed.Clear(); PlaceFlatCards(); PlaceStandCards();
            if (state == "play" || state == "dead" || state == "end")
            {
                bool moving = Mathf.Abs(px - lastPx) + Mathf.Abs(py - lastPy) > .01f; lastPx = px; lastPy = py; walkT += dt;
                bool blink = inv > 0 && Mathf.FloorToInt(time * 20) % 2 == 1;
                var ps = moving ? Sheet("player_walk", 4) : Sheet("player_idle", 2);
                if (!KKSync(moving, blink, dt) && !blink) Bill("player", ps[Mathf.FloorToInt(walkT * (moving ? 10 : 3)) % ps.Length], px, py + 10, 1, Mathf.Cos(aim) < 0, 1); PopBills(); // CardPop.cs
                foreach (var e in en)
                {
                    if (e.k == "bat") { BatBill(e); continue; } /* BatMonster.cs */
                    if (!EnemySprite(e, out var n)) continue;
                    var s = Sheet(n, 3); var f = FlashWhite(e) ? s[2] : s[Mathf.FloorToInt(time * 6 + e.x * .01f) % 2]; // frame 3 is the hit flash
                    // 24 px frames; scale so the sprite matches the enemy's hit radius (r 13 slime -> about 1.3 units)
                    Bill(e, f, e.x, e.y + e.r * .5f, e.r * .1f / (f.rect.height / (16 / 1.2f)), e.x > px, e.spawn > 0 ? .35f : 1, Squash(e)); // scale by frame height: 24 px enemies, 48 px bosses
                }
            }
            foreach (var kv in bill) if (!billUsed.Contains(kv.Key) && kv.Value.gameObject.activeSelf) kv.Value.gameObject.SetActive(false);
            if (bill.Count > 200) { var dead = new List<object>(); foreach (var kv in bill) if (!billUsed.Contains(kv.Key)) { Destroy(kv.Value.gameObject); dead.Add(kv.Key); } foreach (var k in dead) bill.Remove(k); }
        }
    }

    // Post effects on the 3D camera only: bloom, warm grade, contrast, vignette (Shaders/Post.shader).
    // Lives here because the open editor would not pick up a separate PostFx.cs.
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        public float threshold = 1.15f, bloom = .22f, vignette = .45f, warm = .06f, contrast = 1.08f, saturation = 1.06f;
        Material m;
        readonly RenderTexture[] chain = new RenderTexture[6];

        // Hold only the world image. HUD, input and simulation run every frame.
        RenderTexture heldFrame;
        long heldTick = -1;
        public void InvalidateFrame() => heldTick = -1;

        void OnDisable()
        {
            if (heldFrame) { heldFrame.Release(); Destroy(heldFrame); heldFrame = null; }
            if (m) { Destroy(m); m = null; }
            InvalidateFrame();
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!m) { var sh = Shader.Find("Hidden/CardDungeon/Post"); if (!sh || !sh.isSupported) { Graphics.Blit(src, dst); return; } m = new Material(sh); }
            if (!heldFrame || !heldFrame.IsCreated() || heldFrame.width != src.width || heldFrame.height != src.height)
            {
                if (heldFrame) { heldFrame.Release(); Destroy(heldFrame); }
                heldFrame = new RenderTexture(src.width, src.height, 0, RenderTextureFormat.ARGB32)
                    { name = "World 24 fps", filterMode = FilterMode.Point };
                InvalidateFrame();
            }
            long tick = (long)(Time.unscaledTimeAsDouble * 24.0);
            if (heldTick == tick) { Graphics.Blit(heldFrame, dst); return; }
            heldTick = tick;
            m.SetFloat("_Threshold", threshold); m.SetFloat("_BloomAmt", bloom); m.SetFloat("_Vignette", vignette);
            m.SetFloat("_Warm", warm); m.SetFloat("_Contrast", contrast); m.SetFloat("_Sat", saturation);
            int w = Mathf.Max(1, src.width / 2), h = Mathf.Max(1, src.height / 2), n = 0;
            chain[0] = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(src, chain[0], m, 0);
            for (n = 1; n < chain.Length && w > 16 && h > 16; n++) { w /= 2; h /= 2; chain[n] = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(chain[n - 1], chain[n], m, 1); }
            for (int i = n - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], m, 2); // additive upsample
            m.SetTexture("_Bloom", chain[0]); Graphics.Blit(src, heldFrame, m, 3);
            Graphics.Blit(heldFrame, dst);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
        }
    }
}
