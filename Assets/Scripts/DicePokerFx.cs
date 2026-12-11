// Dice poker screen (replaces the grey IMGUI "dice" window of Stage3.ModalGUI; the rules stay in Stage3.cs: DR, DRank, DiceSettle).
// Own stage like SlotSpinFx (layer 26, camera depth 6): a mahogany-and-gold tray with green felt, tilted away from the
// camera, five real cel-shaded dice with a bold ink outline (Resources/DicePokerFx/Dice.shader) that are thrown in,
// tumble, bounce and settle on their value; held dice lift with a pink outline; the hand name stamps in on a ribbon;
// double-up is a base die against a thrown die. Buttons work by mouse and by key. Reuses the PackFx Glow/Spark shaders.
// Wiring (Stage3.cs, two places): OpenTable ends with  if (modal == "dice") DicePokerFx.Open(this);  and the skip list
// at the top of ModalGUI gets  || modal == "dicefx".  Until then the old window is used and this file does nothing.
// Test: CardDungeon.exe -diceshot <prefix> [lose] plays a scripted round, saves PNG frames (15 a second) and quits.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    // The game side of the screen. The button handlers are the ones from Stage3.ModalGUI's "dice" branch, moved here
    // line for line (they were inline in IMGUI code), so a rule change there must be repeated here.
    public partial class CardDungeon
    {
        internal struct DiceView { public string ph, msg; public int[] d; public bool[] h; public int bet, win, dn, bas, left, chips, rank; }
        internal readonly Queue<int> dfForce = new(); // test only: the next rolls
        int DfRoll() => dfForce.Count > 0 ? dfForce.Dequeue() : ri(1, 6);
        internal static (string n, float m)[] DfRanks => DR;
        internal bool DfOn => modal == "dicefx" && tableIt != null;
        internal void DfBegin() => modal = "dicefx";
        internal void DfEnd() { if (modal == "dicefx") CloseModal(); }
        internal void DfHideTexts() { cx.texts.Clear(); cw.texts.Clear(); } // OnGUI texts would draw over the stage
        internal DiceView DfView()
        {
            var D = dice; return new DiceView { ph = D.ph, msg = spinMsg, d = (int[])D.d.Clone(), h = (bool[])D.h.Clone(), bet = D.bet, win = D.win, dn = D.dn, bas = D.bas, left = tableIt.left, chips = chips, rank = D.d.Length == 5 ? DRank(D.d) : -1 };
        }
        internal void DfAct(string a, int n)
        {
            var D = dice; var it = tableIt; if (it == null) return;
            switch (a)
            {
                case "bet":
                    if (D.ph != "bet" || chips < n || it.left <= 0) return;
                    chips -= n; it.left--; Sfx("dice"); dice = D = new DiceState { ph = "hold", bet = n, d = Enumerable.Range(0, 5).Select(_ => DfRoll()).ToArray() };
                    spinMsg = DR[DRank(D.d)].n + " · 남길 주사위를 고르고 한 번 더 굴릴 수 있다"; break;
                case "hold": if (D.ph == "hold" && n >= 0 && n < D.h.Length) D.h[n] = !D.h[n]; break;
                case "reroll": if (D.ph != "hold") return; Sfx("dice"); for (int i = 0; i < 5; i++) if (!D.h[i]) D.d[i] = DfRoll(); DiceSettle(); break;
                case "stand": if (D.ph == "hold") DiceSettle(); break;
                case "collect": if (D.ph != "won") return; chips += D.win; Sfx("coin"); spinMsg = "칩 " + D.win + "개를 받았다"; D.ph = "bet"; break;
                case "double":
                    if (D.ph != "won" || D.dn >= 3) return;
                    D.ph = "dbl"; D.bas = DfRoll(); D.dn++; D.d = new int[0]; spinMsg = "왼쪽 주사위(" + D.bas + ")보다 다음 주사위가 높을까 낮을까? 같으면 무승부 · 상금 " + D.win + "칩"; break;
                case "guess":
                    if (D.ph != "dbl") return;
                    {
                        Sfx("dice"); int v2 = DfRoll(), c = v2 > D.bas ? 1 : v2 < D.bas ? -1 : 0; D.d = new[] { v2 }; D.h = new bool[1];
                        if (c == 0) { spinMsg = v2 + ": 무승부, 상금 " + D.win + "칩 유지"; D.ph = "won"; }
                        else if (c == n) { D.win *= 2; Sfx("win"); spinMsg = v2 + ": 성공! 상금 " + D.win + "칩" + (D.dn >= 3 ? " (더블 업 최대)" : ""); D.ph = "won"; }
                        else { Sfx("lose"); spinMsg = v2 + ": 실패, 상금을 잃었다"; D.win = 0; D.ph = "bet"; }
                    }
                    break;
                case "exit": if (D.ph == "bet") CloseModal(); break; // like the old window: no leaving in the middle of a round
            }
        }
        // -diceshot helpers
        internal bool DfTestDebt => modal == "debt";
        internal void DfTestRun() { NewRun(); msg = null; }
        internal void DfTestOpen(int[] rolls)
        {
            modal = null; chips = 40; foreach (int r in rolls) dfForce.Enqueue(r);
            var it = new Item { k = "dicet", x = CXM, y = CYM - 20, left = 3 }; items.Add(it); OpenTable(it); if (modal == "dice") DicePokerFx.Open(this);
        }
    }

    [DefaultExecutionOrder(1000)] // LateUpdate after the game has queued its texts
    public class DicePokerFx : MonoBehaviour
    {
        const int LAYER = 26;
        const float FOV = 30, TILT = 32, S = 60, GAP = 100, TW = 620, TH = 300, TY = 52, ZF = 220, T_IN = .4f, WL = 560f * 16 / 9, BY = -192;
        const string INK = "#12060a";
        static readonly Vector3[] FN = { Vector3.back, Vector3.right, Vector3.up, Vector3.down, Vector3.left, Vector3.forward }; // face normal of 1..6 (opposite faces add up to 7)
        static DicePokerFx cur;
        public static bool Busy => cur;

        class Die { public Transform tf; public Material mat; public Renderer shadow, halo; public TextMesh tag; public float t0 = -9, dur = .78f, spin, lift, show; public Vector2 from; public Vector3 axis = Vector3.right; public Quaternion rest = Quaternion.identity, old = Quaternion.identity; public bool on, held, hit1, hit2, fly; }
        class Btn { public Transform tf; public TextMesh tm; public string act; public int n; public bool ok; public float x; public KeyCode k1, k2; }

        CardDungeon game; CardDungeon.DiceView v; float t, busy, tClose = -1, kick, flash, tMood = -9, tBanner = -9, tPend; int mood, hl = -1, winShown; bool bannerOn; System.Action pending;
        readonly List<Object> owned = new(); readonly Die[] dice = new Die[5]; readonly Btn[] btns = new Btn[4];
        Transform table, front, banner; Material sprite, dim; Renderer gRays, gSpot, gFlash, gRing; Camera cam; ParticleSystem sparks;
        TextMesh bannerTxt, msgTxt, hintTxt, chipsTxt, betTxt, winTxt, leftTxt; TextMesh[] payN, payM; int[] payR;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-diceshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            var s = new GameObject("DiceShot").AddComponent<DiceShot>(); s.pre = a[i + 1]; s.lose = i + 2 < a.Length && a[i + 2] == "lose";
        }

        /// <summary>Takes over the dice table screen that OpenTable has just set up (modal becomes "dicefx").</summary>
        public static void Open(CardDungeon g)
        {
            if (cur) Destroy(cur.gameObject);
            g.DfBegin(); cur = new GameObject("DicePokerRig") { layer = LAYER }.AddComponent<DicePokerFx>(); cur.game = g; cur.Build();
        }

        // ---------- helpers (same shapes as SlotSpinFx) ----------
        static Color PC(string s) => Canvas2D.ParseColor(s);
        static float OutBack(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        static float OutCubic(float x) { x = Mathf.Clamp01(x); return 1 - Mathf.Pow(1 - x, 3); }
        static float rnd(float a, float b) => Random.Range(a, b);
        static Mesh quad;
        static Mesh Quad() => quad ? quad : quad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        T Own<T>(T o) where T : Object { owned.Add(o); return o; }
        Transform Node(Transform parent, string name) { var g = new GameObject(name) { layer = LAYER }; g.transform.SetParent(parent, false); return g.transform; }
        Renderer Rend(Transform parent, string name, Mesh m, Material mat, int order)
        {
            var n = Node(parent, name); n.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = n.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        Renderer Glow(Transform parent, float x, float y, float w, float h, int order, int shape, Color c, float p1 = .5f, float p2 = .1f, bool shadow = false)
        {
            var m = Own(new Material(Resources.Load<Shader>("PackFx/Glow"))); m.SetColor("_Color", c); m.SetFloat("_Shape", shape); m.SetFloat("_P1", p1); m.SetFloat("_P2", p2); m.SetFloat("_Alpha", 0); if (shadow) m.SetFloat("_Dst", 10);
            var r = Rend(parent, "glow", Quad(), m, order); r.transform.localPosition = new Vector3(x, y, -1); r.transform.localScale = new Vector3(w, h, 1); return r;
        }
        static void A(Renderer r, float a) => r.sharedMaterial.SetFloat("_Alpha", Mathf.Clamp01(a));
        Mesh Bake(System.Action<Canvas2D> draw) { var c = new Canvas2D(); c.BeginFrame(); draw(c); c.EndFrame(); c.mesh.RecalculateBounds(); return Own(c.mesh); }
        static Font audex, kr;
        TextMesh Txt(Transform parent, float x, float y, float px, Color c, int order, TextAnchor an = TextAnchor.MiddleCenter)
        {
            var n = Node(parent, "text"); n.localPosition = new Vector3(x, y, -.5f); var tm = n.gameObject.AddComponent<TextMesh>();
            tm.fontSize = Mathf.RoundToInt(px * 3); tm.characterSize = 10f * px / tm.fontSize; tm.anchor = an; tm.alignment = TextAlignment.Center; tm.color = c;
            n.GetComponent<MeshRenderer>().sortingOrder = order; Say(tm, ""); return tm;
        }
        static void Say(TextMesh tm, string s)
        {
            if (!kr) kr = Resources.Load<Font>("Fonts/NotoSansKR-Regular"); if (!kr) kr = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 16);
            if (!audex) audex = Resources.Load<Font>("Fonts/Audex-Regular"); if (!audex) audex = kr;
            var f = s.All(ch => ch < 128) ? audex : kr; tm.font = f; tm.GetComponent<MeshRenderer>().sharedMaterial = f.material; tm.text = s;
        }
        static void Set(TextMesh tm, string s) { if (tm.text != s) Say(tm, s); }
        static void RR(Canvas2D c, float x, float y, float w, float h, float r, string fill) { c.fillStyle = fill; c.beginPath(); c.roundRect(x, y, w, h, r); c.fill(); }
        void Emit(float x, float y, float vx, float vy, float life, float size, Color c) =>
            sparks.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, y, 0), velocity = new Vector3(vx, vy, 0), startLifetime = life, startSize = size, startColor = c }, 1);
        void Burst(float x, float y, int n, float sp0, float sp1, params Color[] cols)
        {
            for (int i = 0; i < n; i++) { float a = rnd(0, 6.28f), sp = rnd(sp0, sp1); Emit(x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 60, rnd(.5f, 1.1f), rnd(5, 14), cols[Random.Range(0, cols.Length)]); }
        }
        // screen pixels -> logical px, origin at the centre of the 16:9 view, y up (the z=0 plane of the stage)
        static Vector2 ToL(Vector3 sp) { float vk = Mathf.Min(Screen.width / WL, Screen.height / 560f); return new Vector2((sp.x - Screen.width / 2f) / vk, (sp.y - Screen.height / 2f) / vk); }

        // ---------- art ----------
        static void TableArt(Canvas2D c)
        {   // canvas y points down = the near edge of the tray
            float w = TW, h = TH;
            RR(c, -w / 2 - 7, -h / 2 - 7, w + 14, h + 14, 50, INK);
            RR(c, -w / 2, -h / 2, w, h, 44, "#4a150e"); RR(c, -w / 2 + 5, -h / 2 + 4, w - 10, h - 17, 40, "#7a2a18"); // mahogany rail: lit top, dark front lip
            c.strokeStyle = "#e8c15a"; c.lineWidth = 3; c.beginPath(); c.roundRect(-w / 2 + 13, -h / 2 + 12, w - 26, h - 32, 32); c.stroke();
            RR(c, -w / 2 + 24, -h / 2 + 24, w - 48, h - 52, 24, INK);
            RR(c, -w / 2 + 29, -h / 2 + 29, w - 58, h - 62, 20, "#14573a"); RR(c, -w / 2 + 29, -h / 2 + 42, w - 58, h - 75, 20, "#1f7a4d"); // felt, with the far rail's shadow as a flat band
            c.strokeStyle = "#e8c15a66"; c.lineWidth = 2; c.beginPath(); c.roundRect(-w / 2 + 46, -h / 2 + 56, w - 92, h - 104, 12); c.stroke();
            c.strokeStyle = "#17603c"; c.lineWidth = 3;
            for (int i = -2; i <= 2; i++) { c.beginPath(); c.roundRect(i * GAP - 39, -39, 78, 78, 12); c.stroke(); }
            c.fillStyle = "#17603c";
            for (int i = -2; i < 2; i++) { float x = (i + .5f) * GAP; c.beginPath(); c.moveTo(x, -7); c.lineTo(x + 5, 0); c.lineTo(x, 7); c.lineTo(x - 5, 0); c.closePath(); c.fill(); }
        }
        Texture2D Atlas()
        {   // six faces side by side; 1 and 4 are red like casino dice in East Asia
            const int C = 96; const float a = .27f, b = .5f, d = .73f;
            var pips = new[] { new[] { new Vector2(b, b) }, new[] { new Vector2(a, a), new Vector2(d, d) }, new[] { new Vector2(a, a), new Vector2(b, b), new Vector2(d, d) }, new[] { new Vector2(a, a), new Vector2(a, d), new Vector2(d, a), new Vector2(d, d) },
                new[] { new Vector2(a, a), new Vector2(a, d), new Vector2(d, a), new Vector2(d, d), new Vector2(b, b) }, new[] { new Vector2(a, a), new Vector2(a, b), new Vector2(a, d), new Vector2(d, a), new Vector2(d, b), new Vector2(d, d) } };
            var tex = Own(new Texture2D(C * 6, C, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear });
            var px = new Color[C * 6 * C]; Color ivory = PC("#fbf3e2"), edge = PC("#e3d2ae"), ink = PC("#1a1016"), red = PC("#d8203a");
            for (int f = 0; f < 6; f++)
            {
                bool r = f == 0 || f == 3; float rad = f == 0 ? .17f : .095f;
                for (int y = 0; y < C; y++) for (int x = 0; x < C; x++)
                    {
                        var p = new Vector2((x + .5f) / C, (y + .5f) / C); float bd = Mathf.Min(Mathf.Min(p.x, 1 - p.x), Mathf.Min(p.y, 1 - p.y)), dm = pips[f].Min(q => Vector2.Distance(p, q));
                        px[y * C * 6 + f * C + x] = Color.Lerp(r ? red : ink, bd < .07f ? edge : ivory, Mathf.Clamp01((dm - rad) * C / 1.5f + .5f));
                    }
            }
            tex.SetPixels(px); tex.Apply(true); return tex;
        }
        Mesh Cube()
        {
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = FN[f], a = Mathf.Abs(n.x) > .5f ? Vector3.up : Vector3.right, b = Vector3.Cross(n, a); int k = vs.Count; float u0 = f / 6f, u1 = (f + 1) / 6f;
                vs.Add((n - a - b) * .5f); vs.Add((n + a - b) * .5f); vs.Add((n + a + b) * .5f); vs.Add((n - a + b) * .5f); for (int i = 0; i < 4; i++) ns.Add(n);
                uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u1, 0)); uv.Add(new Vector2(u1, 1)); uv.Add(new Vector2(u0, 1)); tr.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var m = Own(new Mesh()); m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uv); m.SetTriangles(tr, 0); return m;
        }

        // ---------- build ----------
        void Build()
        {
            transform.position = new Vector3(0, -9000, 0); // far outside the dungeon; 560 units of height fill the 16:9 view, origin at its centre
            float d = 280 / Mathf.Tan(FOV * .5f * Mathf.Deg2Rad);
            var ct = Node(transform, "DiceCam"); ct.localPosition = new Vector3(0, 0, -d);
            cam = ct.gameObject.AddComponent<Camera>(); cam.fieldOfView = FOV; cam.nearClipPlane = 20; cam.farClipPlane = d + 2000; cam.clearFlags = CameraClearFlags.Depth; cam.depth = 6; cam.cullingMask = 1 << LAYER; cam.allowHDR = false;

            sprite = Own(new Material(Shader.Find("Sprites/Default"))); dim = Own(new Material(sprite)); dim.color = Color.clear;
            Rend(transform, "dim", Quad(), dim, 0).transform.localScale = new Vector3(4000, 4000, 1);
            gRays = Glow(transform, 0, TY, 1500, 1500, 1, 2, PC("#ffd166"), 1);
            gSpot = Glow(transform, 0, TY, 1250, 820, 2, 0, PC("#ffc890"), .35f);

            // the tray, tilted away from the camera; the dice stand on its local z=0 plane (up is local -z)
            table = Node(transform, "Table"); table.localRotation = Quaternion.Euler(TILT, 0, 0);
            Rend(table, "tray", Bake(TableArt), sprite, 10);
            var cube = Cube(); var atlas = Atlas(); var sh = Resources.Load<Shader>("DicePokerFx/Dice");
            for (int i = 0; i < 5; i++)
            {
                var q = dice[i] = new Die(); float x = (i - 2) * GAP;
                q.shadow = Glow(table, x, 0, S * 1.7f, S * 1.7f, 15, 0, Color.black, .12f, .1f, true);
                q.halo = Glow(table, x, 0, S * 2.5f, S * 2.5f, 16, 0, PC("#ff4f9a"), .3f);
                q.tag = Txt(table, x, -S / 2 - 24, 10, Color.white, 17);
                q.mat = Own(new Material(sh)); q.mat.mainTexture = atlas;
                q.tf = Rend(table, "die", cube, q.mat, 20).transform;
            }

            // foreground text and controls sits closer to the camera than the dice so they never cut into it; scaled to stay 1:1 with HUD px
            front = Node(transform, "Front"); front.localScale = Vector3.one * ((d - ZF) / d);
            Say(Txt(front, 0, 254, 24, PC("#ffd166"), 40), "DICE POKER");
            for (int s = -1; s <= 1; s += 2) Rend(front, "suit", Bake(c => { c.fillStyle = "#ff4f9a"; c.beginPath(); c.moveTo(0, -9); c.lineTo(7, 0); c.lineTo(0, 9); c.lineTo(-7, 0); c.closePath(); c.fill(); }), sprite, 40).transform.localPosition = new Vector3(s * 128, 254, 0);

            const float LX = -418, RX = 418, PYc = 62;
            Say(Txt(front, LX, PYc + 92, 10, PC("#ffd166"), 40), "TABLE"); Say(Txt(front, RX, PYc + 92, 10, PC("#ffd166"), 40), "PAYOUT");
            TextMesh Row(string label, float y) { Say(Txt(front, LX, y + 13, 9, PC("#e8c15a"), 40), label); return Txt(front, LX, y - 9, 20, Color.white, 40); }
            chipsTxt = Row("CHIPS", PYc + 50); betTxt = Row("BET", PYc); winTxt = Row("WIN", PYc - 50); leftTxt = Txt(front, LX, PYc - 92, 10, PC("#ffffffcc"), 40);
            var R = CardDungeon.DfRanks; payR = Enumerable.Range(0, R.Length).Where(i => R[i].m > 0).OrderByDescending(i => R[i].m).ToArray(); payN = new TextMesh[payR.Length]; payM = new TextMesh[payR.Length];
            for (int k = 0; k < payR.Length; k++)
            {
                float y = PYc + 58 - k * 26; payN[k] = Txt(front, RX - 64, y, 12, Color.white, 40, TextAnchor.MiddleLeft); payM[k] = Txt(front, RX + 64, y, 12, Color.white, 40, TextAnchor.MiddleRight);
                Say(payN[k], R[payR[k]].n); Say(payM[k], "×" + R[payR[k]].m);
            }
            Say(Txt(front, RX, PYc - 78, 8, PC("#ffffffaa"), 40), "6칩 이상 풀하우스부터 카드팩"); Say(Txt(front, RX, PYc - 92, 8, PC("#ffffffaa"), 40), "12칩 포카드부터 아이템팩");

            banner = Node(front, "Banner"); banner.localPosition = new Vector3(0, 197, 0); banner.localScale = Vector3.zero;
            bannerTxt = Txt(banner, 0, 2, 24, Color.white, 62);
            msgTxt = Txt(front, 0, -138, 13, Color.white, 40); hintTxt = Txt(front, 0, -252, 10, PC("#ffffff99"), 40);
            for (int i = 0; i < 4; i++)
            {
                var b = btns[i] = new Btn(); b.tf = Node(front, "Btn");
                b.tm = Txt(b.tf, 0, 1, 14, Color.white, 52); b.tf.gameObject.SetActive(false);
            }
            gRing = Glow(front, 0, TY, 100, 100, 880, 1, PC("#ffd166"), .8f, .07f);
            gFlash = Glow(front, 0, 0, 2600, 2600, 950, 0, Color.white, 0);

            var g = Node(front, "Sparks").gameObject; sparks = g.AddComponent<ParticleSystem>();
            var main = sparks.main; main.playOnAwake = false; main.loop = false; main.maxParticles = 900; main.gravityModifier = 26; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startSpeed = 0;
            var em = sparks.emission; em.enabled = false; var shp = sparks.shape; shp.enabled = false;
            var co = sparks.colorOverLifetime; co.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) }); co.color = gr;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Own(new Material(Resources.Load<Shader>("PackFx/Spark"))); pr.sortingOrder = 890; pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = .03f; pr.lengthScale = 1;
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            v = game.DfView(); // a fresh table shows 1 2 3 4 5 at rest
            for (int i = 0; i < 5; i++) { var q = dice[i]; q.on = i < v.d.Length; if (q.on) q.rest = q.old = Rest(v.d[i]); }
            Ui(); Pose(0);
        }

        // ---------- dice ----------
        static Quaternion Rest(int val) => Quaternion.AngleAxis(rnd(-9, 9), Vector3.forward) * Quaternion.FromToRotation(FN[Mathf.Clamp(val, 1, 6) - 1], Vector3.back);
        static float Bounce(float u)
        {
            if (u < .55f) { float s = u / .55f; return 150 * 4 * s * (1 - s); }
            if (u < .82f) { float s = (u - .55f) / .27f; return 38 * 4 * s * (1 - s); }
            { float s = (u - .82f) / .18f; return 9 * 4 * s * (1 - s); }
        }
        // below: thrown in from under the screen; otherwise it hops and tumbles where it stands
        void Throw(int i, int val, float delay, bool below)
        {
            var q = dice[i]; q.old = q.tf.localRotation; q.rest = Rest(val); q.t0 = t + delay; q.on = true; q.fly = below; q.hit1 = q.hit2 = false; q.held = false; if (below) q.show = 1;
            q.from = below ? new Vector2((i - 2) * GAP * .35f + rnd(-50, 50), -400) : new Vector2((i - 2) * GAP, 0);
            q.axis = new Vector3(rnd(-1, 1), rnd(-1, 1), rnd(-.3f, .3f)).normalized; q.spin = rnd(560, 900) * (Random.value < .5f ? -1 : 1);
        }
        void Land(Die q, int n)
        {
            kick = Mathf.Max(kick, n / 6f); var p = ToL(cam.WorldToScreenPoint(q.tf.position));
            for (int i = 0; i < n; i++) Emit(p.x + rnd(-20, 20), p.y - 18, rnd(-150, 150), rnd(30, 170), rnd(.25f, .5f), rnd(4, 8), PC("#d9ffe6"));
        }
        void After(float delay, float hold, System.Action fn) { pending = fn; tPend = t + delay; busy = tPend + hold; }

        // ---------- flow ----------
        internal void Act(string a, int n)
        {
            var p = v; game.DfAct(a, n); if (!game.DfOn) { tClose = t; return; }
            v = game.DfView();
            switch (a)
            {
                case "bet":
                    if (v.ph != "hold") break;
                    Hide(); winShown = 0; for (int i = 0; i < 5; i++) Throw(i, v.d[i], i * .07f, true);
                    After(.28f + .82f, .25f, () => Reveal(false)); break;
                case "hold": dice[n].held = v.h[n]; break;
                case "reroll":
                    {
                        Hide(); int k = 0; for (int i = 0; i < 5; i++) { dice[i].held = false; if (!p.h[i]) Throw(i, v.d[i], k++ * .07f, false); }
                        After(k > 0 ? (k - 1) * .07f + .86f : .12f, .7f, () => Reveal(true));
                    }
                    break;
                case "stand": if (p.ph != "hold") break; Hide(); foreach (var q in dice) q.held = false; After(.15f, .7f, () => Reveal(true)); break;
                case "collect":
                    if (p.ph != "won" || v.ph != "bet") break;
                    Hide(); winShown = 0; busy = t + .35f;
                    for (int i = 0; i < 26; i++) Emit(rnd(-120, 120), TY + rnd(-20, 30), rnd(-560, -260), rnd(60, 260), rnd(.5f, .8f), rnd(8, 14), PC(Random.value < .3f ? "#fff3c4" : "#ffd166")); // chips fly to the table panel
                    break;
                case "double":
                    if (v.ph != "dbl") break;
                    Hide(); for (int i = 0; i < 5; i++) dice[i].on = i == 1; Throw(1, v.bas, 0, false);
                    After(.86f, .1f, () => Banner("하이 / 로우 ?", "#ff4f9a", Color.white)); break;
                case "guess":
                    if (v.d.Length != 1) break;
                    {
                        Hide(); Throw(3, v.d[0], 0, true); int res = v.ph == "bet" ? -1 : v.win > p.win ? 1 : 0;
                        After(.86f, .6f, () =>
                        {
                            winShown = v.win; tMood = t; mood = res; kick = 1;
                            if (res > 0) { gRing.sharedMaterial.SetColor("_Color", PC("#ffd166")); Banner("성공!  ×2", "#ffd166", PC("#2a0b12")); flash = .35f; Burst(0, TY, 70, 120, 520, PC("#ffd166"), Color.white, PC("#ff4f9a")); }
                            else if (res == 0) Banner("무승부", "#0f4a2e", Color.white);
                            else { Banner("실패", "#c2183a", Color.white); flash = .15f; }
                        });
                    }
                    break;
            }
            Ui();
        }
        void Hide() { bannerOn = false; hl = -1; mood = 0; }
        void Banner(string s, string fill, Color txt) { bannerOn = true; tBanner = t; Say(bannerTxt, s); bannerTxt.color = fill == "#ffd166" ? PC("#ffe285") : fill == "#c2183a" ? PC("#ff7e8f") : txt; }
        // the hand name: after the first roll a quiet label, after the settle the verdict
        void Reveal(bool final)
        {
            var R = CardDungeon.DfRanks; int r = Mathf.Clamp(v.rank, 0, R.Length - 1); float m = R[r].m; hl = r;
            if (!final) { Banner(R[r].n, "#0f4a2e", m > 0 ? PC("#ffd166") : Color.white); return; }
            bool win = m > 0, big = win && r >= 5; winShown = v.win; tMood = t; mood = big ? 2 : win ? 1 : -1; kick = 1;
            if (big) Banner(R[r].n + "  ×" + m, "#ff4f9a", Color.white); else if (win) Banner(R[r].n + "  ×" + m, "#ffd166", PC("#2a0b12")); else Banner(R[r].n + " · 꽝", "#3c3840", PC("#cfcad6"));
            gRing.sharedMaterial.SetColor("_Color", PC(big ? "#ff4f9a" : "#ffd166"));
            if (win) { flash = big ? .45f : .3f; Burst(0, TY, big ? 130 : 60, 120, big ? 620 : 460, PC("#ffd166"), Color.white, PC(big ? "#ff4f9a" : "#fff3c4")); }
        }

        // ---------- per frame ----------
        void Update()
        {
            float dt = Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, .05f); t += dt;
            if (tClose < 0 && (!game || !game.DfOn)) tClose = t; // the game left the screen by itself (new run, death)
            if (tClose >= 0) { if (t >= tClose + .25f) { Destroy(gameObject); return; } }
            else
            {
                if (pending != null && t >= tPend) { var f = pending; pending = null; f(); }
                if (t >= busy && t > T_IN) Inputs();
            }
            sparks.Simulate(dt, false, false, false); // stepped by hand: gameplay time is paused
            Ui(); Pose(dt);
        }
        void LateUpdate() { if (game && tClose < 0) game.DfHideTexts(); }

        void Inputs()
        {
            var m = ToL(Input.mousePosition); bool click = Input.GetMouseButtonDown(0);
            foreach (var b in btns)
                if (b.tf.gameObject.activeSelf && b.ok && ((click && Mathf.Abs(m.x - b.x) < 96 && Mathf.Abs(m.y - BY) < 24) || Input.GetKeyDown(b.k1) || (b.k2 != KeyCode.None && Input.GetKeyDown(b.k2)))) { Act(b.act, b.n); return; }
            if (v.ph == "hold")
                for (int i = 0; i < 5; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i) || (click && (ToL(cam.WorldToScreenPoint(dice[i].tf.position)) - m).magnitude < 44)) { Act("hold", i); return; }
        }

        // texts and buttons follow the game state; nothing new is shown while dice are in the air
        void Ui()
        {
            bool free = t >= busy && t > T_IN && tClose < 0 && pending == null; int n = 0;
            Set(msgTxt, free ? v.msg ?? "" : ""); Set(chipsTxt, v.chips.ToString()); Set(betTxt, v.bet > 0 ? v.bet.ToString() : "-"); Set(winTxt, winShown > 0 ? winShown.ToString() : "-"); Set(leftTxt, "남은 판 " + v.left);
            winTxt.color = winShown > 0 ? PC("#ffd166") : Color.white;
            for (int k = 0; k < payR.Length; k++) { bool on = payR[k] == hl; payN[k].color = payM[k].color = on ? PC("#ff7ab6") : PC("#f4ecd8"); payN[k].transform.localScale = payM[k].transform.localScale = Vector3.one * (on ? 1.12f : 1); }
            void B(string label, string act, int arg, bool ok, string fill, KeyCode k1, KeyCode k2 = KeyCode.None)
            {
                var b = btns[n++]; b.act = act; b.n = arg; b.ok = ok; b.k1 = k1; b.k2 = k2; Set(b.tm, label); b.tm.color = !ok ? PC("#948b9c") : fill == "#b0123a" ? PC("#ffda86") : fill == "#ff4f9a" ? PC("#ff95c3") : Color.white;
            }
            string hint = "";
            if (free) switch (v.ph)
                {
                    case "bet":
                        foreach (int b in new[] { 3, 6, 12 }) B(b + "칩 걸기", "bet", b, v.chips >= b && v.left > 0, "#b0123a", b == 3 ? KeyCode.Alpha1 : b == 6 ? KeyCode.Alpha2 : KeyCode.Alpha3);
                        B("나가기", "exit", 0, true, "#2a1a1e", KeyCode.Escape); hint = "1 · 2 · 3  판돈      Esc  나가기"; break;
                    case "hold":
                        { int h = v.h.Count(x => x); B(h > 0 ? "다시 굴리기 (고정 " + h + ")" : "전부 다시 굴리기", "reroll", 0, true, "#b0123a", KeyCode.Space, KeyCode.E); B("이대로 정산", "stand", 0, true, "#2a1a1e", KeyCode.Return); }
                        hint = "주사위 클릭 또는 1~5  고정      Space  굴리기      Enter  정산"; break;
                    case "won":
                        B("칩 " + v.win + "개 받기", "collect", 0, true, "#b0123a", KeyCode.Space, KeyCode.E); B(v.dn < 3 ? "더블 업" : "더블 업 (최대)", "double", 0, v.dn < 3, "#ff4f9a", KeyCode.D);
                        hint = "Space  받기      D  더블 업 (하이 / 로우)"; break;
                    case "dbl": B("더 높다", "guess", 1, true, "#b0123a", KeyCode.W, KeyCode.UpArrow); B("더 낮다", "guess", -1, true, "#2a1a1e", KeyCode.S, KeyCode.DownArrow); hint = "W  높다      S  낮다"; break;
                }
            Set(hintTxt, hint); var mp = ToL(Input.mousePosition);
            for (int i = 0; i < 4; i++)
            {
                var b = btns[i]; bool on = i < n; if (b.tf.gameObject.activeSelf != on) b.tf.gameObject.SetActive(on); if (!on) continue;
                b.x = (i - (n - 1) / 2f) * 214; b.tf.localPosition = new Vector3(b.x, BY, 0);
                bool hover = b.ok && Mathf.Abs(mp.x - b.x) < 96 && Mathf.Abs(mp.y - BY) < 24;
                b.tf.localScale = Vector3.one * (hover ? 1.1f : 1);
                if (hover) b.tm.color = PC("#fff6be");
            }
        }

        void Pose(float dt)
        {
            float sw = Screen.width, sh = Screen.height, vk = Mathf.Min(sw / WL, sh / 560f), vw = WL * vk, vh = 560 * vk; // same letterbox as the game's View()
            cam.rect = new Rect((sw - vw) / 2 / sw, (sh - vh) / 2 / sh, vw / sw, vh / sh);
            float o = tClose < 0 ? 0 : Mathf.Clamp01((t - tClose) / .25f), inK = OutBack(t / T_IN), fade = Mathf.Clamp01(t / .25f) * (1 - o), u = t - tMood;
            bool free = t >= busy && tClose < 0 && pending == null;
            kick = Mathf.Max(0, kick - dt * 6); flash = Mathf.Max(0, flash - dt * 1.6f);

            // tray: drops in, kicks when dice land, punches on a win, shudders on a loss, drops away
            table.localPosition = new Vector3(mood < 0 ? Mathf.Sin(t * 70) * 7 * Mathf.Exp(-u * 5) : 0, TY + Mathf.LerpUnclamped(560, 0, inK) - 5 * kick * kick - 700 * o * o, 0);
            table.localScale = Vector3.one * (1 + (mood > 0 ? .04f * Mathf.Exp(-u * 5) * Mathf.Cos(u * 22) : 0));
            front.localPosition = new Vector3(0, -30 * (1 - OutCubic(t / T_IN)) - 700 * o * o, -ZF);
            dim.color = new Color(.02f, .03f, .03f, .8f * fade);

            for (int i = 0; i < 5; i++)
            {
                var q = dice[i]; float w = (t - q.t0) / q.dur, h = 0; var p = new Vector2((i - 2) * GAP, 0); var rot = q.rest;
                q.show = Mathf.MoveTowards(q.show, q.on ? 1 : 0, dt * 7); q.lift = Mathf.Lerp(q.lift, q.held ? 1 : 0, 1 - Mathf.Exp(-dt * 18));
                if (w < 0) { rot = q.old; if (q.fly) p = q.from; }
                else if (w < 1)
                {
                    float e = OutCubic(w); p = Vector2.Lerp(q.from, p, e); h = Bounce(w); rot = Quaternion.AngleAxis(q.spin * (1 - e), q.axis) * q.rest;
                    if (!q.hit1 && w >= .55f) { q.hit1 = true; Land(q, 6); }
                    if (!q.hit2 && w >= .82f) { q.hit2 = true; Land(q, 2); }
                }
                bool rest = w >= 1; float up = h + q.lift * 16, sc = S * q.show * (1 + .06f * q.lift) * (mood > 0 && rest && u < 1.4f ? 1 + .05f * Mathf.Sin(t * 13) : 1);
                q.tf.localPosition = new Vector3(p.x, p.y, -(S / 2 + up)); q.tf.localRotation = rot; q.tf.localScale = Vector3.one * Mathf.Max(sc, .001f);
                float g = mood < 0 && rest ? Mathf.Lerp(1, .6f, Mathf.Clamp01(u / .25f)) : 1;
                q.mat.SetColor("_Color", Color.Lerp(new Color(g, g, g), new Color(1, .95f, .82f), q.lift));
                q.mat.SetColor("_Ink", Color.Lerp(PC(INK), PC("#ff2f86"), q.lift)); q.mat.SetFloat("_Outline", .1f + .07f * q.lift);
                q.shadow.transform.localPosition = new Vector3(p.x + 5 + up * .3f, p.y - 5 - up * .3f, -1); q.shadow.transform.localScale = Vector3.one * S * 1.7f * (1 + up / 220);
                A(q.shadow, .6f * q.show * fade / (1 + up / 90)); q.halo.transform.localPosition = new Vector3(p.x, p.y, -1);
                A(q.halo, (q.lift * (.55f + .15f * Mathf.Sin(t * 6)) + (mood > 0 && rest && q.on ? .4f * Mathf.Exp(-u * 2) : 0)) * fade);
                string tag = free && v.ph == "hold" && q.on ? (q.held ? "HOLD" : (i + 1).ToString()) : ""; Set(q.tag, tag); q.tag.color = q.held ? PC("#ff7ab6") : PC("#0d3d26");
            }

            A(gSpot, .3f * fade); gRays.sharedMaterial.SetFloat("_Spin", t * .5f); gRays.sharedMaterial.SetColor("_Color", PC(mood > 1 ? "#ff7ab6" : "#ffd166"));
            A(gRays, mood > 0 ? (mood > 1 ? .55f : .25f) * Mathf.Clamp01(u / .2f) * fade : 0);
            A(gFlash, flash * fade);
            if (mood > 0 && u < .6f) { gRing.transform.localScale = Vector3.one * Mathf.Lerp(150, 1500, OutCubic(u / .6f)); A(gRing, 1 - u / .6f); } else A(gRing, 0);
            float bk = bannerOn ? OutBack((t - tBanner) / .28f) : 0; if (bannerOn && mood > 0) bk *= 1 + .03f * Mathf.Sin(t * 10);
            banner.localScale = Vector3.one * Mathf.Lerp(banner.localScale.x, bk, bannerOn ? 1 : 1 - Mathf.Exp(-dt * 25));
        }

        void OnDestroy()
        {
            foreach (var o2 in owned) if (o2) Destroy(o2);
            if (cur == this) { cur = null; if (game) game.DfEnd(); }
        }
    }

    // -diceshot: starts a run, opens a table and plays a scripted round with fixed rolls
    class DiceShot : MonoBehaviour
    {
        public string pre; public bool lose; int n, f;
        System.Collections.IEnumerator Run(float sec)
        {
            for (int k = 0; k < sec * 30; k++) { if (f++ % 2 == 0) ScreenCapture.CaptureScreenshot(pre + "_" + (n++).ToString("000") + ".png"); yield return null; }
        }
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSeconds(1); var g = FindFirstObjectByType<CardDungeon>(); g.DfTestRun();
            for (float w = 0; g.DfTestDebt && w < 14; w += .1f) yield return new WaitForSeconds(.1f);
            yield return new WaitForSeconds(1.2f);
            g.DfTestOpen(lose ? new[] { 1, 3, 4, 6, 6 } : new[] { 5, 2, 5, 3, 5, 5, 5, 3, 6 }); // first roll, reroll of the two free dice, double-up base, double-up roll
            var fx = FindFirstObjectByType<DicePokerFx>(); Time.captureFramerate = 30;
            yield return Run(1.2f); fx.Act("bet", lose ? 3 : 6); yield return Run(2f);
            if (lose) { fx.Act("stand", 0); yield return Run(2.2f); }
            else
            {
                foreach (int i in new[] { 0, 2, 4 }) { fx.Act("hold", i); yield return Run(.3f); }
                yield return Run(.6f); fx.Act("reroll", 0); yield return Run(3f);
                fx.Act("double", 0); yield return Run(1.8f); fx.Act("guess", 1); yield return Run(2.6f); fx.Act("collect", 0); yield return Run(1f);
            }
            fx.Act("exit", 0); yield return Run(.6f); Application.Quit();
        }
    }
}
