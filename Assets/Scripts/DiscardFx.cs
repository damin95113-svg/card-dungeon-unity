// Card discard presentation (visuals only; nothing here changes the hand).
// The discarded card flicks up out of its HUD hand slot, spins, and arcs down onto the floor card the game drops for it
// (user: discarded cards stay on the floor). A card with no floor item (reroll: it goes back to the deck) flicks up and fades.
// Hooks (call BEFORE the hand list changes, with the card that is leaving):
//   DiscardFx.PlaySlot(cards[i], i);        // hand slot i of the HUD row
//   DiscardFx.Play(card, hudPos);           // any HUD position, in the game's logical px (996x560, y down)
//   DiscardFx.RefuseSlot(i) / Refuse(pos);  // red padlock shake for a card that cannot leave
// "Which card do I throw away" screen (replaces the grey IMGUI swap modal): DiscardPick.Begin(newCard, onChosen, onCancel[, fromHud]).
//   The new card settles at the top, the hand fans up from the HUD row, a click calls onChosen(slot) (Esc / right click: onCancel).
//   The caller keeps its own modal flag set while DiscardPick.Open, and does the swap inside onChosen; the toss that
//   TakeCard starts with PlaySlot then leaves from the clicked card on this screen instead of the HUD slot.
// Own stage like DebtContractFx (layer 27, camera depth 5); reuses the PackFx Glow/Spark shaders.
// Test: CardDungeon.exe -discardshot <prefix> saves a 30 fps PNG sequence and quits.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        internal List<Holding> DiscardHand => cards;
        internal void DiscardHideTexts() { cx.texts.Clear(); cw.texts.Clear(); } // OnGUI texts would draw over the stage
        internal Texture2D DiscardTex(Holding h) => BlindHand ? CardBack() : CardTex(h.suit, h.rank);
        // where the floor item dropped for this card sits on screen, in HUD logical px
        internal bool DiscardTarget(Holding h, out Vector2 hud)
        {
            var it = items.LastOrDefault(i => i.k == "card" && i.card == h); hud = default; if (it == null) return false;
            var vp = cam3.WorldToViewportPoint(new Vector3(it.x / 40f, .01f, -it.y / 40f)); hud = new Vector2(vp.x * W, (1 - vp.y) * H); return true;
        }
    }

    [DefaultExecutionOrder(1000)]
    public class DiscardFx : MonoBehaviour
    {
        const int LAYER = 27;
        const float FOV = 30, WV = 560f * 16 / 9, CW = 54, CH = 76, LIFE = .55f, T_REF = .6f;
        static DiscardFx cur;
        public static bool Busy => cur && (cur.cards.Count > 0 || cur.refs.Count > 0);

        class Card { public Transform tr; public Material m; public Renderer halo; public Holding h; public Vector2 p, q; public float t, s, vx, ph, acc, k0 = 1; public bool aimed, land; public Color col; }
        class Ref { public Transform tr; public Material m; public Renderer halo; public Vector2 p; public float t; }
        readonly List<Card> cards = new(); readonly List<Ref> refs = new();
        CardDungeon game; Camera cam; ParticleSystem sparks, embers; Mesh lockMesh; float idle; int serial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-discardshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            new GameObject("DiscardShot").AddComponent<DiscardShot>().pre = a[i + 1];
        }

        // shortcut: mirrors the hand row layout of HudUI.DrawHudHand (5 slots, 54 wide, gap 10, bottom arc); update here if that row moves
        public static Vector2 SlotPos(int i) => new(WV / 2 + (i - 2) * 64, 560 - 58 + (i - 2) * (i - 2) * 1.5f);
        public static void PlaySlot(Holding card, int slot) => Play(card, SlotPos(slot));
        public static void RefuseSlot(int slot) => Refuse(SlotPos(slot));
        public static void Play(Holding card, Vector2 hudPos)
        {
            if (card != null) Spawn(card, hudPos);
        }
        public static void Play(Holding card, Vector2 hudPos, Vector2 landHud) // explicit landing spot instead of the dropped floor card
        {
            if (card == null) return; var c = Spawn(card, hudPos); c.aimed = c.land = true; c.q = new Vector2(landHud.x - WV / 2, 280 - landHud.y);
        }
        public static void Refuse(Vector2 hudPos) => Rig().AddRefuse(hudPos);
        static Card Spawn(Holding card, Vector2 hudPos)
        {
            if (nextFrom is not Vector2 f) return Rig().Add(card, hudPos);
            nextFrom = null; var c = Rig().Add(card, f); c.k0 = PK_S; return c; // picked on the discard screen: leaves from there
        }

        // ---------- discard pick screen ----------
        const float PK_S = 1.6f, PK_NS = 1.9f, PK_Y = -100, PK_NY = 112, PK_DX = 104, T_CLOSE = .22f;
        static Vector2? nextFrom;
        class Pick
        {
            public Holding nc; public List<Holding> hand; public System.Action<int> chosen; public System.Action cancel; public float t, tc = -1; public int hov = -1, sel = -1;
            public Vector2 from; public Material dim; public Renderer nr, nh; public Renderer[] hr, hh; public float[] lift; public List<TextMesh> txt = new(); public List<GameObject> gos = new();
        }
        Pick pk;
        internal static bool PickOpen => cur && cur.pk != null && cur.pk.tc < 0;
        internal static void PickBegin(Holding nc, List<Holding> hand, System.Action<int> chosen, System.Action cancel, Vector2? fromHud) => Rig().OpenPick(nc, hand, chosen, cancel, fromHud);
        internal static void PickChoose(int i) { if (PickOpen) cur.Choose(i); }
        static Vector2 ToRig(Vector2 hud) => new(hud.x - WV / 2, 280 - hud.y);
        static Vector2 RowPos(int i, int n) => new((i - (n - 1) / 2f) * PK_DX, PK_Y);
        Renderer FaceQuad(Holding h, int order, Pick k)
        {
            var tex = game ? game.DiscardTex(h) : null; var m = new Material(Shader.Find("Sprites/Default")); m.mainTexture = tex ? tex : Texture2D.whiteTexture; m.color = tex ? Color.white : PC("#4a1a66");
            var r = Rend(transform, "pick", Quad(), m, order); k.gos.Add(r.gameObject); return r;
        }
        Renderer PickGlow(Pick k, int order, Color c) { var r = Glow(0, 0, 10, 10, order, 3, c, .4f, .4f); k.gos.Add(r.gameObject); return r; }
        static Font audex, kr;
        TextMesh Txt(Pick k, float x, float y, float px, Color c, string s)
        {
            var t = Node(transform, "text"); t.localPosition = new Vector3(x, y, -3); var tm = t.gameObject.AddComponent<TextMesh>();
            tm.fontSize = Mathf.RoundToInt(px * 3); tm.characterSize = 10f * px / tm.fontSize; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            if (!kr) kr = Resources.Load<Font>("Fonts/NotoSansKR-Regular"); if (!kr) kr = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 16);
            if (!audex) audex = Resources.Load<Font>("Fonts/Audex-Regular"); if (!audex) audex = kr;
            var f = s.All(ch => ch < 128) ? audex : kr; tm.font = f; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = f.material; r.sortingOrder = 80; tm.text = s;
            k.txt.Add(tm); k.gos.Add(t.gameObject); return tm;
        }
        void OpenPick(Holding nc, List<Holding> hand, System.Action<int> chosen, System.Action cancel, Vector2? fromHud)
        {
            if (pk != null) ClosePick(true);
            int n = hand.Count; var k = pk = new Pick { nc = nc, hand = hand.ToList(), chosen = chosen, cancel = cancel, from = fromHud is Vector2 f ? ToRig(f) : new Vector2(0, 0), hr = new Renderer[n], hh = new Renderer[n], lift = new float[n] };
            k.dim = new Material(Shader.Find("Sprites/Default")); k.dim.color = Color.clear;
            var d = Rend(transform, "dim", Quad(), k.dim, 0); d.transform.localScale = new Vector3(4000, 4000, 1); k.gos.Add(d.gameObject);
            k.nh = PickGlow(k, 40, PC("#ffd166")); k.nr = FaceQuad(nc, 50, k);
            for (int i = 0; i < n; i++) { k.hh[i] = PickGlow(k, 41, PC("#ff5a4a")); k.hr[i] = FaceQuad(k.hand[i], 51 + i, k); }
            Color gold = PC("#e8c15a"), soft = PC("#d8d2c4");
            Txt(k, 0, 246, 22, gold, "버릴 카드를 고르세요");
            Txt(k, 0, PK_NY - 90, 12, gold, "새 카드 · 공격력 " + nc.value);
            for (int i = 0; i < n; i++) Txt(k, RowPos(i, n).x, PK_Y - 78, 11, soft, k.hand[i].suit == "X" ? "저주" : "공격력 " + k.hand[i].value);
            Txt(k, 0, -236, 11, soft, "클릭: 바닥에 버리기   ·   ESC: 취소");
            PosePick();
        }
        void Choose(int i)
        {
            var k = pk; if (k == null || k.tc >= 0 || i < 0 || i >= k.hand.Count) return;
            k.sel = i; k.tc = 0; k.hr[i].enabled = false; var q = RowPos(i, k.hand.Count) + Vector2.up * k.lift[i];
            nextFrom = new Vector2(q.x + WV / 2, 280 - q.y); k.chosen?.Invoke(i); nextFrom = null; // the game swaps the hand here; its PlaySlot toss starts from this card
        }
        void StepPick(float dt)
        {
            var k = pk; k.t += dt;
            if (k.tc >= 0) { k.tc += dt; if (k.tc >= T_CLOSE) { ClosePick(false); return; } }
            else
            {
                float sw = Screen.width, sh = Screen.height, vk = Mathf.Min(sw / WV, sh / 560f); var mp = new Vector2((Input.mousePosition.x - sw / 2) / vk, (Input.mousePosition.y - sh / 2) / vk);
                int n = k.hand.Count; k.hov = -1;
                for (int i = 0; i < n; i++) { var q = RowPos(i, n); if (Mathf.Abs(mp.x - q.x) < CW * PK_S / 2 + 4 && Mathf.Abs(mp.y - q.y - 8) < CH * PK_S / 2 + 12) k.hov = i; }
                for (int i = 0; i < n; i++) k.lift[i] = Mathf.MoveTowards(k.lift[i], i == k.hov ? 16 : 0, dt * 160);
                if (k.t > .35f) // the click that picked the pack card must not also pick here
                {
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { k.tc = 0; k.cancel?.Invoke(); }
                    else if (Input.GetMouseButtonDown(0) && k.hov >= 0) Choose(k.hov);
                }
            }
            if (pk != null) { PosePick(); if (game) game.DiscardHideTexts(); }
        }
        void PosePick()
        {
            var k = pk; int n = k.hand.Count; float a = Mathf.Clamp01(k.t / .2f) * (k.tc >= 0 ? 1 - k.tc / T_CLOSE : 1), e = OutCubic(k.t / .32f);
            k.dim.color = new Color(.03f, .02f, .05f, .8f * a);
            var np = Vector2.Lerp(k.from, new Vector2(0, PK_NY + Mathf.Sin(k.t * 2.2f) * 3), e); float ns = Mathf.Lerp(1, PK_NS, e);
            Put(k.nr, np, ns, 0, a); Halo(k.nh, np, ns, (.45f + .12f * Mathf.Sin(k.t * 4)) * a);
            for (int i = 0; i < n; i++)
            {
                float ei = OutBack((k.t - .04f * i) / .34f), h = k.lift[i] / 16; var q = Vector2.LerpUnclamped(ToRig(SlotPos(i)), RowPos(i, n) + Vector2.up * k.lift[i], ei);
                Put(k.hr[i], q, Mathf.LerpUnclamped(1, PK_S, ei) * (1 + .06f * h), (i - (n - 1) / 2f) * -2.5f * (1 - h), a); Halo(k.hh[i], q, PK_S, .75f * h * a);
            }
            foreach (var t in k.txt) { var c = t.color; c.a = a * Mathf.Clamp01((k.t - .15f) / .2f); t.color = c; }
        }
        static void Put(Renderer r, Vector2 p, float s, float rot, float a)
        {
            r.transform.localPosition = new Vector3(p.x, p.y, -2); r.transform.localScale = new Vector3(CW * s, CH * s, 1); r.transform.localRotation = Quaternion.Euler(0, 0, rot);
            var c = r.sharedMaterial.color; c.a = a; r.sharedMaterial.color = c;
        }
        static void Halo(Renderer r, Vector2 p, float s, float a) { r.transform.localPosition = new Vector3(p.x, p.y, -1); r.transform.localScale = new Vector3(CW * s * 2.5f, CH * s * 2.5f, 1); A(r, a); }
        void ClosePick(bool cancel)
        {
            var k = pk; pk = null; if (k == null) return;
            foreach (var g in k.gos) { var r = g.GetComponent<Renderer>(); if (r && !g.GetComponent<TextMesh>()) Destroy(r.sharedMaterial); Destroy(g); } // font materials are shared assets
            if (cancel && k.tc < 0) k.cancel?.Invoke();
        }

        static DiscardFx Rig()
        {
            if (!cur) { cur = new GameObject("DiscardRig") { layer = LAYER }.AddComponent<DiscardFx>(); cur.Build(); }
            cur.idle = 0; return cur;
        }

        // ---------- helpers (same shapes as DebtContractFx) ----------
        static Color PC(string s) => Canvas2D.ParseColor(s);
        static float OutBack(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        static float OutCubic(float x) { x = Mathf.Clamp01(x); return 1 - Mathf.Pow(1 - x, 3); }
        static float rnd(float a, float b) => Random.Range(a, b);
        static Mesh quad;
        static Mesh Quad() => quad ? quad : quad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        Transform Node(Transform parent, string name) { var g = new GameObject(name) { layer = LAYER }; g.transform.SetParent(parent, false); return g.transform; }
        Renderer Rend(Transform parent, string name, Mesh m, Material mat, int order)
        {
            var t = Node(parent, name); t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        Renderer Glow(float x, float y, float w, float h, int order, int shape, Color c, float p1 = .5f, float p2 = .1f)
        {
            var m = new Material(Resources.Load<Shader>("PackFx/Glow")); m.SetColor("_Color", c); m.SetFloat("_Shape", shape); m.SetFloat("_P1", p1); m.SetFloat("_P2", p2); m.SetFloat("_Alpha", 0);
            var r = Rend(transform, "glow", Quad(), m, order); r.transform.localPosition = new Vector3(x, y, -1); r.transform.localScale = new Vector3(w, h, 1); return r;
        }
        static void A(Renderer r, float a) => r.sharedMaterial.SetFloat("_Alpha", Mathf.Clamp01(a));
        static void Kill(Renderer r) { Destroy(r.sharedMaterial); Destroy(r.gameObject); }
        ParticleSystem PS(string name, bool stretch, float grav)
        {
            var g = Node(transform, name).gameObject; var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = 800; main.gravityModifier = grav; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startSpeed = 0;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var co = ps.colorOverLifetime; co.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) });
            co.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = new Material(Resources.Load<Shader>("PackFx/Spark")); r.sortingOrder = 300;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .03f; r.lengthScale = 1; }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return ps;
        }
        static void Emit(ParticleSystem ps, float x, float y, float vx, float vy, float life, float size, Color c) =>
            ps.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, y, -20), velocity = new Vector3(vx, vy, 0), startLifetime = life, startSize = size, startColor = c }, 1);

        // ---------- build ----------
        void Build()
        {
            game = FindObjectsByType<CardDungeon>(FindObjectsSortMode.None).FirstOrDefault();
            transform.position = new Vector3(5000, -5000, 0); // far outside the dungeon; 560 units of height fill the 16:9 view, origin at its centre
            float d = 280 / Mathf.Tan(FOV * .5f * Mathf.Deg2Rad);
            var ct = Node(transform, "DiscardCam"); ct.localPosition = new Vector3(0, 0, -d);
            cam = ct.gameObject.AddComponent<Camera>(); cam.fieldOfView = FOV; cam.nearClipPlane = 20; cam.farClipPlane = d + 2000; cam.clearFlags = CameraClearFlags.Depth; cam.depth = 5; cam.cullingMask = 1 << LAYER; cam.allowHDR = false;
            sparks = PS("Sparks", true, 30); embers = PS("Embers", false, -6);
            Fit();
        }
        void Fit()
        {
            float sw = Screen.width, sh = Screen.height, vk = Mathf.Min(sw / WV, sh / 560f), vw = WV * vk, vh = 560 * vk; // same letterbox as the game's View()
            cam.rect = new Rect((sw - vw) / 2 / sw, (sh - vh) / 2 / sh, vw / sw, vh / sh);
        }

        Card Add(Holding card, Vector2 hud)
        {
            var p = new Vector2(hud.x - WV / 2, 280 - hud.y);
            var tex = game ? game.DiscardTex(card) : null;
            var m = new Material(Shader.Find("Sprites/Default")); m.mainTexture = tex ? tex : Texture2D.whiteTexture;
            var c = new Card { m = m, h = card, p = p, q = p, ph = rnd(0, 6.28f), col = tex ? Color.white : PC("#4a1a66"), s = Mathf.Abs(p.x) > 10 ? Mathf.Sign(p.x) : Random.value < .5f ? 1 : -1 }; // a curse has no card art: violet slab
            c.vx = c.s * rnd(50, 130);
            c.halo = Glow(p.x, p.y, CW * 2.6f, CH * 2.6f, 95, 3, PC("#ffe2b0"), .4f, .4f);
            c.tr = Rend(transform, "card", Quad(), m, 100 + serial++ % 100).transform;
            for (int i = 0; i < 12; i++) Emit(sparks, p.x + rnd(-24, 24), p.y - CH / 2 + rnd(0, 14), rnd(-220, 220), rnd(120, 420), rnd(.2f, .45f), rnd(4, 9), PC("#ffe9c0")); // the flick
            cards.Add(c); Pose(c); return c;
        }

        void AddRefuse(Vector2 hud)
        {
            if (!lockMesh) { var cv = new Canvas2D(); cv.BeginFrame(); LockArt(cv); cv.EndFrame(); cv.mesh.RecalculateBounds(); lockMesh = cv.mesh; }
            var p = new Vector2(hud.x - WV / 2, 280 - hud.y);
            var r = new Ref { p = p, m = new Material(Shader.Find("Sprites/Default")) };
            r.halo = Glow(p.x, p.y, CW * 2.8f, CH * 2.8f, 95, 3, PC("#ff2a3c"), .38f, .38f);
            r.tr = Rend(transform, "lock", lockMesh, r.m, 250).transform;
            for (int i = 0; i < 10; i++) { float a = rnd(0, 6.28f), v = rnd(80, 260); Emit(sparks, p.x, p.y, Mathf.Cos(a) * v, Mathf.Sin(a) * v + 60, rnd(.2f, .4f), rnd(4, 8), PC("#ff4050")); }
            refs.Add(r); Pose(r);
        }
        static void LockArt(Canvas2D c) // padlock, canvas y points down
        {
            c.strokeStyle = "#1a0508"; c.lineWidth = 9; c.beginPath(); c.arc(0, -5, 9, 3.1416f, 6.2832f); c.stroke();
            c.strokeStyle = "#ffd9dd"; c.lineWidth = 4.5f; c.beginPath(); c.arc(0, -5, 9, 3.1416f, 6.2832f); c.stroke();
            c.fillStyle = "#1a0508"; c.beginPath(); c.roundRect(-16, -7, 32, 27, 5); c.fill();
            c.fillStyle = "#e0293b"; c.beginPath(); c.roundRect(-13.5f, -4.5f, 27, 22, 4); c.fill();
            c.fillStyle = "#1a0508"; c.beginPath(); c.arc(0, 4, 3.4f, 0, 6.2832f); c.fill(); c.fillRect(-1.4f, 4, 2.8f, 8);
        }

        // ---------- per frame ----------
        void LateUpdate()
        {
            float dt = Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, .05f);
            Fit();
            if (pk != null) { StepPick(dt); idle = 0; }
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                var c = cards[i];
                if (!c.aimed) { c.aimed = true; if (game && game.DiscardTarget(c.h, out var hud)) { c.land = true; c.q = new Vector2(hud.x - WV / 2, 280 - hud.y); } } // the game has dropped the floor card by now
                c.t += dt;
                if (c.t >= LIFE)
                {
                    if (c.land) for (int j = 0; j < 14; j++) { float a = rnd(0, 6.28f), v = rnd(60, 240); Emit(sparks, c.q.x, c.q.y, Mathf.Cos(a) * v, Mathf.Sin(a) * v * .5f + 50, rnd(.2f, .45f), rnd(3, 8), PC("#ffe9c0")); } // slap onto the floor
                    Kill(c.halo); Destroy(c.m); Destroy(c.tr.gameObject); cards.RemoveAt(i); continue;
                }
                Pose(c);
                for (c.acc += dt * 60; c.acc >= 1; c.acc--) { var w = c.tr.localPosition; Emit(embers, w.x + rnd(-14, 14), w.y + rnd(-18, 18), rnd(-20, 20), rnd(-10, 40), rnd(.2f, .45f), rnd(3, 7), PC("#ffe08a")); } // glitter trail
            }
            for (int i = refs.Count - 1; i >= 0; i--)
            {
                var r = refs[i]; r.t += dt;
                if (r.t >= T_REF) { Kill(r.halo); Destroy(r.m); Destroy(r.tr.gameObject); refs.RemoveAt(i); continue; }
                Pose(r);
            }
            sparks.Simulate(dt, false, false, false); embers.Simulate(dt, false, false, false); // stepped by hand: gameplay time may be paused
            if (cards.Count == 0 && refs.Count == 0 && (idle += dt) > 1.5f) Destroy(gameObject); // particles have died out by now
        }

        void Pose(Card c)
        {
            float t = c.t, u = Mathf.Clamp01(t / LIFE), pop = 1 + .3f * OutBack(t / .14f), sc, al = 1; Vector2 pos;
            if (c.land) { float e = u * u * (3 - 2 * u); pos = Vector2.Lerp(c.p, c.q, e) + Vector2.up * 150 * Mathf.Sin(Mathf.PI * u); sc = Mathf.Lerp(pop * c.k0, .5f, e * e); } // arcs to the dropped floor card
            else { pos = c.p + new Vector2(c.vx * t, 560 * t - 470 * t * t); sc = pop * c.k0; al = 1 - u * u; } // back to the deck: flicks up and fades
            c.tr.localPosition = new Vector3(pos.x, pos.y, -2); c.tr.localScale = new Vector3(CW * sc, CH * sc, 1);
            c.tr.localRotation = Quaternion.Euler(c.land ? 55 * u * u : Mathf.Sin(t * 7 + c.ph) * 18, Mathf.Sin(t * 10 + c.ph) * 30 * (1 - u), -c.s * OutCubic(u) * 360); // lands lying flat in the quarter view
            var col = c.col; col.a = al; c.m.color = col;
            A(c.halo, .9f * (1 - t / .25f));
        }
        void Pose(Ref r)
        {
            float t = r.t, sh = Mathf.Sin(t * 60) * 9 * Mathf.Exp(-t * 6), a = Mathf.Clamp01((T_REF - t) / .2f);
            r.tr.localPosition = new Vector3(r.p.x + sh, r.p.y, -2); r.tr.localScale = Vector3.one * 1.25f * OutBack(t / .14f); r.tr.localRotation = Quaternion.Euler(0, 0, -sh * 1.5f);
            r.m.color = new Color(1, 1, 1, a);
            r.halo.transform.localPosition = new Vector3(r.p.x + sh, r.p.y, -1); A(r.halo, (.55f + .45f * Mathf.Abs(Mathf.Sin(t * 30))) * a);
        }

        void OnDestroy()
        {
            if (cur == this) cur = null;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial && !r.GetComponent<TextMesh>()) Destroy(r.sharedMaterial); // every material on this rig was created here, except the shared font materials
            if (lockMesh) Destroy(lockMesh);
        }
    }

    // the "which card do I throw away" screen; see the header of this file
    public static class DiscardPick
    {
        public static bool Open => DiscardFx.PickOpen;
        public static void Begin(Holding newCard, System.Action<int> onChosen, System.Action onCancel, Vector2? fromHud = null)
        {
            var g = Object.FindObjectsByType<CardDungeon>(FindObjectsSortMode.None).FirstOrDefault(); if (!g || newCard == null) { onCancel?.Invoke(); return; }
            DiscardFx.PickBegin(newCard, g.DiscardHand, onChosen, onCancel, fromHud);
        }
    }

    // -discardshot: discards five cards from the hand slots, then a refused curse, over whatever is on screen, and saves the frames
    class DiscardShot : MonoBehaviour
    {
        public string pre;
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSeconds(1); Time.captureFramerate = 30;
            var hs = new[] { new Holding("H", 13), new Holding("S", 14), new Holding("D", 7), new Holding("C", 10), new Holding("X", 0) };
            for (int n = 0; n < 135; n++)
            {
                if (n == 2) DiscardFx.PlaySlot(hs[2], 2);
                if (n == 36) for (int i = 0; i < 5; i++) DiscardFx.Play(hs[i], DiscardFx.SlotPos(i), new Vector2(430 + i * 35, 300 + i % 2 * 30));
                if (n == 75) DiscardFx.PickBegin(new Holding("H", 12), hs.ToList(), i => DiscardFx.Play(hs[i], DiscardFx.SlotPos(i), new Vector2(520, 330)), () => { }, new Vector2(700, 200));
                if (n == 110) DiscardFx.PickChoose(3);
                if (n == 50) DiscardFx.Refuse(DiscardFx.SlotPos(1) + Vector2.down * 200);
                ScreenCapture.CaptureScreenshot(pre + "_" + n.ToString("000") + ".png"); yield return null;
            }
            Debug.Log("discardshot done"); yield return null; Application.Quit();
        }
    }
}
