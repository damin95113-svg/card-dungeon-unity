// Run-start debt contract presentation (visuals only; the rules live in Debt.cs, which calls CardDungeon.PlayDebtFx).
// A contract sheet rises over the dimmed game, a red stamp slams onto it, the blank cells of its last line spin like
// slot reels and stop left to right on the curse's name, the curse text writes itself under them, then the sheet flies
// up into the debt panel of the HUD (CardDungeon.DebtHudRect, faded in through debtHudAlpha) and k.done() is called once.
// Own stage like SlotSpinFx (layer 28, camera depth 4); reuses the PackFx Glow/Spark shaders. Hold Space / mouse to hurry.
// Test: CardDungeon.exe -debtshot <prefix> [curse name] saves a 30 fps PNG sequence and quits.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon { internal void DebtFxHideTexts() { cx.texts.Clear(); cw.texts.Clear(); } } // OnGUI texts would draw over the stage

    [DefaultExecutionOrder(1000)] // LateUpdate after the game has queued its texts
    public class DebtContractFx : MonoBehaviour
    {
        const int LAYER = 28;
        const float FOV = 30, PW = 380, PH = 500, T_IN = .45f, TR = 1.8f, CY = -165, GH = 9; // TS: stamp impact, TR: reels start
        Vector2 SP = new(92, -50); float TS = 1.05f; // stamp centre on the sheet, stamp impact time
        // paid mode (PlayPaid): the same sheet as a clearance receipt: stat rows pop in, a green stamp lands, it waits for a key
        (string label, string value)[] rows; bool paid; TextMesh[] rl, rv; TextMesh hint, zero; bool bust; /* paid mode with debt left (hidden-stage ending): red "파산" stamp */ string INK => paid && !bust ? "#1f8f4e" : "#c8102e";
        static DebtContractFx cur;
        public static bool Busy => cur;

        DebtContract k; CardDungeon game; bool fin, stamped, resolved; float t, TA, TF, TE, cw; int n; string desc, pool;
        readonly List<Object> owned = new();
        Transform panel, stamp; Material sprite, dim, ink; Renderer gSpot, gFlash, gRing, gCurse, gLand; Camera cam;
        TextMesh stampTxt, kwang, descTxt; TextMesh[] ga, gb; string[] final; int[] last; ParticleSystem sparks, motes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            CardDungeon.PlayDebtFx = Play;
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-debtshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            var s = new GameObject("DebtShot").AddComponent<DebtShot>(); s.pre = a[i + 1]; s.curse = i + 2 < a.Length && !a[i + 2].StartsWith("-") ? a[i + 2] : "깨진 거울";
        }

        public static void Play(DebtContract k)
        {
            if (cur) cur.Finish();
            cur = new GameObject("DebtContractRig") { layer = LAYER }.AddComponent<DebtContractFx>(); cur.k = k; cur.Build();
        }
        /// <summary>Ending: the debt clearance receipt. rows = stat lines (label, value; whole-number values count up), up to 8. done() is called once after the player confirms.</summary>
        public static void PlayPaid((string label, string value)[] rows, System.Action done)
        {
            if (cur) cur.Finish();
            cur = new GameObject("DebtContractRig") { layer = LAYER }.AddComponent<DebtContractFx>(); cur.k = new DebtContract { done = done };
            cur.paid = true; cur.rows = rows ?? new (string, string)[0]; cur.SP = new Vector2(88, -162); cur.TS = .55f + cur.rows.Length * .2f + .5f; cur.Build();
        }
        /// <summary>Paid mode: same as the player's confirm key.</summary>
        public static void Confirm() { if (cur && cur.paid && cur.t >= cur.TA && cur.TF > 1e8f) { cur.TF = cur.t; cur.TE = cur.t + .45f; } }
        float RowY(int i) => 132 - i * 30;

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
            var t = Node(parent, name); t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        Renderer Glow(Transform parent, float x, float y, float w, float h, int order, int shape, Color c, float p1 = .5f, float p2 = .1f)
        {
            var m = Own(new Material(Resources.Load<Shader>("PackFx/Glow"))); m.SetColor("_Color", c); m.SetFloat("_Shape", shape); m.SetFloat("_P1", p1); m.SetFloat("_P2", p2); m.SetFloat("_Alpha", 0);
            var r = Rend(parent, "glow", Quad(), m, order); r.transform.localPosition = new Vector3(x, y, -1); r.transform.localScale = new Vector3(w, h, 1); return r;
        }
        static void A(Renderer r, float a) => r.sharedMaterial.SetFloat("_Alpha", Mathf.Clamp01(a));
        Mesh Bake(System.Action<Canvas2D> draw) { var c = new Canvas2D(); c.BeginFrame(); draw(c); c.EndFrame(); c.mesh.RecalculateBounds(); return Own(c.mesh); }
        static Font audex, kr;
        TextMesh Txt(Transform parent, float x, float y, float px, Color c, int order, string s = "", bool bold = false)
        {
            var t = Node(parent, "text"); t.localPosition = new Vector3(x, y, -.5f); var tm = t.gameObject.AddComponent<TextMesh>();
            tm.fontSize = Mathf.RoundToInt(px * 3); tm.characterSize = 10f * px / tm.fontSize; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            if (bold) tm.fontStyle = FontStyle.Bold;
            t.GetComponent<MeshRenderer>().sortingOrder = order; Say(tm, s); return tm;
        }
        static void Say(TextMesh tm, string s)
        {
            if (!kr) kr = Resources.Load<Font>("Fonts/NotoSansKR-Regular"); if (!kr) kr = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 16);
            if (!audex) audex = Resources.Load<Font>("Fonts/Audex-Regular"); if (!audex) audex = kr;
            var f = s.All(ch => ch < 128) ? audex : kr; tm.font = f; tm.GetComponent<MeshRenderer>().sharedMaterial = f.material; tm.text = s;
        }
        static void Fade(TextMesh tm, float a) { var c = tm.color; c.a = Mathf.Clamp01(a); tm.color = c; }
        ParticleSystem PS(string name, bool stretch, float grav)
        {
            var g = Node(transform, name).gameObject; var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = 500; main.gravityModifier = grav; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startSpeed = 0;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var co = ps.colorOverLifetime; co.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) });
            co.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Own(new Material(Resources.Load<Shader>("PackFx/Spark"))); r.sortingOrder = 890;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .03f; r.lengthScale = 1; }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return ps;
        }
        static void Emit(ParticleSystem ps, float x, float y, float vx, float vy, float life, float size, Color c) =>
            ps.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, y, -20), velocity = new Vector3(vx, vy, 0), startLifetime = life, startSize = size, startColor = c }, 1);
        static string Wrap(string s, int w)
        {
            var sb = new System.Text.StringBuilder(); int col = 0;
            foreach (var word in s.Split(' ')) { if (col > 0 && col + word.Length > w) { sb.Append('\n'); col = 0; } else if (col > 0) { sb.Append(' '); col++; } sb.Append(word); col += word.Length; }
            return sb.ToString();
        }
        float CellX(int i) => (i - (n - 1) / 2f) * cw;
        string G(int i, int idx) => pool[(int)((uint)(i * 7919 + idx * 104729) % (uint)pool.Length)].ToString(); // stateless "random" reel strip

        // ---------- art (vector, baked once; canvas y points down) ----------
        static void RR(Canvas2D c, float x, float y, float w, float h, float r, string fill) { c.fillStyle = fill; c.beginPath(); c.roundRect(x, y, w, h, r); c.fill(); }
        void Paper(Canvas2D c)
        {
            RR(c, -PW / 2 + 7, -PH / 2 + 9, PW, PH, 6, "#00000066"); RR(c, -PW / 2, -PH / 2, PW, PH, 6, "#efe3c4"); RR(c, -PW / 2, -PH / 2, PW, 8, 4, "#fff6dc");
            c.strokeStyle = "#8a6a3a"; c.lineWidth = 2; c.beginPath(); c.roundRect(-176, -236, 352, 472, 3); c.stroke();
            c.lineWidth = .8f; c.beginPath(); c.roundRect(-171, -231, 342, 462, 2); c.stroke();
            if (paid)
            {
                c.fillStyle = "#8a6a3a"; c.fillRect(-150, -163, 300, 1.2f); c.fillRect(-150, 112, 300, 1.2f);
                for (int i = 0; i < rows.Length; i++) { c.fillStyle = "#8a6a3a66"; for (float x = -60; x < 70; x += 7) c.fillRect(x, -RowY(i) + 5, 2.5f, 1.2f); } // dotted leaders
                return;
            }
            c.fillStyle = "#8a6a3a"; c.fillRect(-150, -163, 300, 1.2f); c.fillRect(-150, -72, 300, .8f); c.fillRect(-150, 104, 300, 1.2f);
            c.fillStyle = "#3a2a20"; c.fillRect(-150, 62, 110, 1); c.fillRect(40, 62, 110, 1); // signature lines
        }
        void StampArt(Canvas2D c)
        {
            c.strokeStyle = INK; c.lineWidth = 6; c.beginPath(); c.arc(0, 0, 58, 0, 6.2832f); c.stroke();
            c.lineWidth = 1.6f; c.beginPath(); c.arc(0, 0, 49, 0, 6.2832f); c.stroke();
            c.fillStyle = INK; c.fillRect(-40, -19, 80, 2); c.fillRect(-40, 17, 80, 2);
            for (int s = -1; s <= 1; s += 2) { c.beginPath(); c.moveTo(0, s * 36 - 6); c.lineTo(6, s * 36); c.lineTo(0, s * 36 + 6); c.lineTo(-6, s * 36); c.closePath(); c.fill(); }
        }

        // ---------- build ----------
        void Build()
        {
            game = FindObjectsByType<CardDungeon>(FindObjectsSortMode.None).FirstOrDefault(); bust = paid && game && game.debt > 0; bool gold = paid && !bust;
            string name = k.curseName ?? ""; n = paid ? 0 : Mathf.Max(12, name.Length); cw = Mathf.Min(26, 318f / n); // the 12 blank cells; a longer name gets narrower cells
            int off = (n - name.Length) / 2; final = Enumerable.Range(0, n).Select(i => i >= off && i < off + name.Length ? name[i - off].ToString().Trim() : "").ToArray();
            pool = new string(string.Concat(k.reelNames ?? new string[0]).Where(ch => !char.IsWhiteSpace(ch)).Distinct().ToArray()); if (pool.Length < 4 || paid) pool = "저주빚칩패눈독운피손";
            desc = Wrap(k.curseDesc ?? "", 26);
            TA = TR + .9f + (n - 1) * .11f; TF = TA + 1.7f; TE = TF + .6f;
            if (paid) { TA = TS + .8f; TF = TE = 1e9f; } // waits for Confirm

            transform.position = new Vector3(-5000, -5000, 0); // far outside the dungeon; 560 units of height fill the 16:9 view, origin at its centre
            float d = 280 / Mathf.Tan(FOV * .5f * Mathf.Deg2Rad);
            var ct = Node(transform, "DebtCam"); ct.localPosition = new Vector3(0, 0, -d);
            cam = ct.gameObject.AddComponent<Camera>(); cam.fieldOfView = FOV; cam.nearClipPlane = 20; cam.farClipPlane = d + 2000; cam.clearFlags = CameraClearFlags.Depth; cam.depth = 4; cam.cullingMask = 1 << LAYER; cam.allowHDR = false;

            sprite = Own(new Material(Shader.Find("Sprites/Default"))); dim = Own(new Material(sprite)); dim.color = Color.clear; ink = Own(new Material(sprite));
            Rend(transform, "dim", Quad(), dim, 0).transform.localScale = new Vector3(4000, 4000, 1);
            Color acc = PC(gold ? "#ffd166" : "#ff3040");
            gSpot = Glow(transform, 0, 0, 1100, 900, 2, 0, gold ? PC("#ffc860") : PC("#ff5040"), .35f);
            panel = Node(transform, "Sheet");
            Rend(panel, "paper", Bake(Paper), sprite, 10);
            Color dark = PC("#3a2a20"), red = PC("#a3122c");
            if (paid)
            {
                Txt(panel, 0, 205, 30, dark, 20, "채무 상환서", true); Txt(panel, 0, 177, 9, PC("#8a6a3a"), 20, "DEBT CLEARANCE RECEIPT");
                rl = new TextMesh[rows.Length]; rv = new TextMesh[rows.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    rl[i] = Txt(panel, -148, RowY(i), 12, dark, 20, rows[i].label ?? ""); rl[i].anchor = TextAnchor.MiddleLeft;
                    rv[i] = Txt(panel, 148, RowY(i), 14, PC("#7a4a10"), 20, "", true); rv[i].anchor = TextAnchor.MiddleRight;
                }
                Txt(panel, -80, -132, 11, PC("#8a6a3a"), 20, "남은 빚"); zero = Txt(panel, -80, -170, 40, PC(INK), 20, bust ? game.debt.ToString("N0") : "0", true); Txt(panel, -80, -202, 9, PC("#8a6a3a"), 20, "CHIPS");
                hint = Txt(transform, 0, -266, 11, PC("#ffffffcc"), 50, "PRESS ENTER");
            }
            else {
            Txt(panel, 0, 205, 30, dark, 20, "채무 계약서", true); Txt(panel, 0, 177, 9, PC("#8a6a3a"), 20, "CASINO DEBT CONTRACT");
            Txt(panel, 0, 138, 11, dark, 20, "갑(카지노)은 을(플레이어)에게 칩을 빌려준다."); Txt(panel, 0, 116, 11, dark, 20, "을은 마지막 스테이지까지 전액을 갚는다."); Txt(panel, 0, 94, 11, dark, 20, "갚지 못하면 을의 모든 것은 갑의 것이 된다.");
            Txt(panel, 0, 52, 11, PC("#8a6a3a"), 20, "채무액"); Txt(panel, 0, 18, 36, red, 20, k.amount + " CHIPS");
            Txt(panel, -95, -48, 12, dark, 20, "갑   카지노");
            Txt(panel, 0, -128, 11, red, 20, "특약 · 저주", true);
            }
            gCurse = Glow(panel, 0, CY, 420, 90, 15, 0, PC("#ff2040"), .2f);
            ga = new TextMesh[n]; gb = new TextMesh[n]; last = Enumerable.Repeat(-1, n).ToArray(); float gpx = Mathf.Min(19, cw * .78f);
            for (int i = 0; i < n; i++) { ga[i] = Txt(panel, CellX(i), CY, gpx, dark, 22, "", true); gb[i] = Txt(panel, CellX(i), CY, gpx, dark, 22, "", true); }
            descTxt = Txt(panel, 0, -190, 10, red, 20); descTxt.anchor = TextAnchor.UpperCenter;
            stamp = Rend(panel, "stamp", Bake(StampArt), ink, 30).transform; stamp.localPosition = new Vector3(SP.x, SP.y, -1); stamp.localRotation = Quaternion.Euler(0, 0, 14);
            stampTxt = Txt(stamp, 0, 0, paid ? 28 : 21, PC(INK), 31, paid ? (bust ? "파 산" : "청 산") : "채무 확정", true);
            kwang = Txt(transform, 205, paid ? -70 : 40, 64, acc, 60, "쾅!", true); kwang.transform.localRotation = Quaternion.Euler(0, 0, -12);
            gRing = Glow(transform, SP.x, SP.y, 100, 100, 880, 1, acc, .8f, .07f);
            gLand = Glow(transform, 0, 0, 460, 130, 900, 0, PC("#ff5060"), .3f);
            gFlash = Glow(transform, 0, 0, 2600, 2600, 950, 0, gold ? PC("#ffe9a0") : PC("#ff2030"), 0);
            sparks = PS("Sparks", true, 26); motes = PS("Motes", false, -3);
            if (game && !paid) game.debtHudAlpha = 0;
            Pose();
        }

        // ---------- per frame ----------
        void LateUpdate()
        {
            if (k == null) return;
            float dt = Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (!paid && t > T_IN && t < TF && (Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0))) dt *= 3; // hold to hurry
            t += dt;
            if (!stamped && t >= TS)
            {
                stamped = true;
                for (int i = 0; i < 46; i++) { float a = rnd(0, 6.28f), v = rnd(120, 560); Emit(sparks, SP.x + Mathf.Cos(a) * 50, SP.y + Mathf.Sin(a) * 50, Mathf.Cos(a) * v, Mathf.Sin(a) * v + 60, rnd(.35f, .8f), rnd(5, 13), PC(Random.value < .5f ? (paid && !bust ? "#ffd166" : "#ff3040") : "#efe3c4")); }
            }
            if (paid && stamped && t < TF) { if (Random.value < dt * 30) Emit(motes, rnd(-480, 480), 300, rnd(-20, 20), rnd(-160, -70), rnd(2.5f, 4), rnd(6, 13), PC(bust ? (Random.value < .5f ? "#e0193f" : "#7a2bd6") : Random.value < .6f ? "#ffd166" : Random.value < .5f ? "#fff6dc" : "#45d07a")); if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) Confirm(); } // gold confetti; any confirm key closes
            if (!paid && resolved && t < TA + 1.1f) for (int i = 0; i < 2; i++) Emit(motes, rnd(-170, 170), CY + rnd(-20, 10), rnd(-10, 10), rnd(25, 80), rnd(.8f, 1.5f), rnd(7, 17), PC(Random.value < .5f ? "#7a2bd6" : "#e0193f")); // curse embers
            sparks.Simulate(dt, false, false, false); motes.Simulate(dt, false, false, false); // stepped by hand: gameplay time may be paused
            Pose();
            if (game && t < TF) game.DebtFxHideTexts();
            if (t >= TE) Finish();
        }

        void Pose()
        {
            float sw = Screen.width, sh = Screen.height, vk = Mathf.Min(sw / (560f * 16 / 9), sh / 560f), vw = 560f * 16 / 9 * vk, vh = 560 * vk; // same letterbox as the game's View()
            cam.rect = new Rect((sw - vw) / 2 / sw, (sh - vh) / 2 / sh, vw / sw, vh / sh);
            float u = t - TS, f = Mathf.Clamp01((t - TF) / (TE - TF)), e = f * f * (3 - 2 * f), hit = u > 0 ? Mathf.Exp(-u * 9) : 0;

            // sheet: rises, shakes and squashes under the stamp, then shrinks into the HUD debt panel
            var R = CardDungeon.DebtHudRect; var dst = new Vector2(R.center.x - 560f * 16 / 9 / 2, 280 - R.center.y);
            var pos = new Vector2(0, Mathf.LerpUnclamped(-640, 0, OutBack(t / T_IN))) + new Vector2(Mathf.Sin(t * 90), Mathf.Cos(t * 73)) * 10 * hit;
            if (paid) pos += Vector2.down * 720 * e * e; else
            pos = Vector2.Lerp(pos, dst, e) + Vector2.right * Mathf.Sin(e * Mathf.PI) * -70;
            float sc = 1 - (u > 0 ? .05f * Mathf.Exp(-u * 10) * Mathf.Cos(u * 30) : 0);
            if (!paid) sc = Mathf.Lerp(sc, R.height / PH, e) * (f > .85f ? 1 - (f - .85f) / .15f : 1);
            panel.localPosition = pos; panel.localScale = Vector3.one * Mathf.Max(sc, .0001f); panel.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(Mathf.Lerp(-9, -2, OutCubic(t / T_IN)), 0, e));
            float fade = Mathf.Clamp01(t / .3f) * (1 - e);
            dim.color = new Color(.05f, .01f, .02f, .8f * fade); A(gSpot, (.2f + .25f * hit + (resolved ? .12f : 0)) * fade);

            // stamp: falls from the viewer onto the sheet
            float v = (t - (TS - .16f)) / .16f; stamp.gameObject.SetActive(v > 0);
            if (v > 0) { float a = Mathf.Clamp01(v * 1.5f) * .92f; stamp.localScale = Vector3.one * Mathf.Lerp(3.4f, 1, Mathf.Clamp01(v * v)); ink.color = new Color(1, 1, 1, a); Fade(stampTxt, a); }
            kwang.gameObject.SetActive(u > 0 && u < .7f);
            if (u > 0) { kwang.transform.localScale = Vector3.one * OutBack(u / .12f) * (1 + u * .35f); Fade(kwang, 1 - (u - .35f) / .3f); }
            A(gFlash, u > 0 ? .7f * (1 - u / .3f) : 0);
            if (u > 0 && u < .45f) { gRing.transform.localScale = Vector3.one * Mathf.Lerp(120, 1000, OutCubic(u / .45f)); A(gRing, 1 - u / .45f); } else A(gRing, 0);

            // curse cells: every cell is a tiny reel; they stop left to right
            Color spin = PC("#3a2a20"), hot = PC("#ff3040"), set = PC("#8a0f24"); float lastStop = -9;
            for (int i = 0; i < n; i++)
            {
                float ts = TR + .9f + i * .11f, x = CellX(i); var a = ga[i]; var b = gb[i];
                a.gameObject.SetActive(t >= TR); b.gameObject.SetActive(t >= TR && t < ts); if (t < TR) continue;
                if (t >= ts)
                {
                    if (last[i] != -2)
                    {
                        last[i] = -2; Say(a, final[i]);
                        if (final[i] != "") for (int j = 0; j < 5; j++) Emit(sparks, pos.x + x + rnd(-8, 8), pos.y + CY, rnd(-90, 90), rnd(40, 200), rnd(.25f, .5f), rnd(3, 8), hot);
                    }
                    float q = (t - ts) / .25f; a.transform.localPosition = new Vector3(x, CY + (q < 1 ? -7 * Mathf.Sin(Mathf.PI * q) * (1 - q) : 0), -.5f);
                    a.color = Color.Lerp(hot, set, Mathf.Clamp01((t - ts) / .5f)); if (final[i] != "") lastStop = ts;
                }
                else
                {
                    float p = (t - TR) * 13 + i * .37f; int idx = Mathf.FloorToInt(p); float fr = p - idx;
                    if (last[i] != idx) { last[i] = idx; Say(a, G(i, idx)); Say(b, G(i, idx + 1)); }
                    a.transform.localPosition = new Vector3(x, CY - fr * GH, -.5f); a.color = spin; Fade(a, (1 - fr) * (1 - fr));
                    b.transform.localPosition = new Vector3(x, CY + (1 - fr) * GH, -.5f); b.color = spin; Fade(b, fr * fr);
                }
            }
            resolved = t >= TA;
            if (paid) PosePaid(u);
            A(gCurse, paid ? 0 : (resolved ? .38f + .16f * Mathf.Sin(t * 9) : t >= TR ? .1f + .3f * Mathf.Exp(-(t - lastStop) * 8) : 0) * (1 - e));
            int shown = Mathf.Clamp(Mathf.FloorToInt((t - TA - .15f) * 45), 0, desc.Length); if (descTxt.text.Length != shown) Say(descTxt, desc.Substring(0, shown)); // the curse writes itself

            // landing: the HUD's own panel fades in under the shrinking sheet
            if (game && !paid) game.debtHudAlpha = Mathf.Clamp01((f - .6f) / .4f);
            gLand.transform.localPosition = new Vector3(dst.x, dst.y, -1); A(gLand, t >= TF && !paid ? .8f * (1 - Mathf.Abs(f - .88f) / .12f) : 0);
        }

        void PosePaid(float u)
        {
            for (int i = 0; i < rows.Length; i++)
            {   // rows pop in one after another; whole numbers count up
                float q = (t - (.55f + i * .2f)) / .18f; bool on = q > 0; rl[i].gameObject.SetActive(on); rv[i].gameObject.SetActive(on); if (!on) continue;
                rv[i].transform.localScale = Vector3.one * OutBack(q); string v = rows[i].value ?? "";
                string show = int.TryParse(v, out int num) ? Mathf.RoundToInt(num * OutCubic(q * .18f / .5f)).ToString("N0") : v; if (rv[i].text != show) Say(rv[i], show);
            }
            zero.transform.localScale = Vector3.one * (1 + (u > 0 ? .25f * Mathf.Exp(-u * 6) : 0));
            hint.gameObject.SetActive(resolved && t < TF && Mathf.Sin(t * 5) > -.4f);
        }

        void Finish()
        {
            if (fin) return; fin = true;
            if (cur == this) cur = null;
            if (game) game.debtHudAlpha = 1;
            Destroy(gameObject); k?.done?.Invoke();
        }
        void OnDestroy() { foreach (var o in owned) if (o) Destroy(o); Finish(); }
    }

    // -debtshot: plays the contract over whatever is on screen and saves the frames
    class DebtShot : MonoBehaviour
    {
        public string pre, curse; int nn;
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSeconds(1); Time.captureFramerate = 30; bool over = false;
            if (curse is "paid" or "bust")
            {
                if (curse == "bust") foreach (var g in FindObjectsByType<CardDungeon>(FindObjectsSortMode.None)) g.debt = 73;
                DebtContractFx.PlayPaid(new[] { ("클리어 타임", "18:42"), ("총 딜량", "184320"), ("최고 한 방", "2460"), ("처치한 적", "312"), ("최고 족보", "풀 하우스"), ("번 칩", "537"), ("받은 피해", "9") }, () => over = true);
                for (; !over && nn < 260; nn++) { if (nn == 150) DebtContractFx.Confirm(); ScreenCapture.CaptureScreenshot(pre + "_" + nn.ToString("000") + ".png"); yield return null; }
                Debug.Log("debtshot paid done=" + over); yield return null; Application.Quit(); yield break;
            }
            CardDungeon.PlayDebtFx(new DebtContract { amount = 200, curseId = "test", curseName = curse, curseDesc = "피격 시 칩을 5개 잃는다. 빚을 다 갚기 전에는 풀리지 않는다.", reelNames = new[] { "깨진 거울", "검은 고양이", "빚쟁이의 눈", "녹슨 칩", "독 묻은 패" }, done = () => over = true });
            for (int n = 0; !over && n < 330; n++) { ScreenCapture.CaptureScreenshot(pre + "_" + n.ToString("000") + ".png"); yield return null; }
            Debug.Log("debtshot done=" + over); yield return null; Application.Quit();
        }
    }
}
