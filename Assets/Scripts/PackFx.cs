// Tarot pack presentation. Normal packs allow skipping. Cursed packs require a choice.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    // removes the rig when the pack screen stops drawing it (picked, skipped, run ended) and frees what it created
    class PackRigGuard : MonoBehaviour
    {
        public int touched; public readonly List<Object> owned = new();
        void LateUpdate() { if (Time.frameCount - touched > 2) Destroy(gameObject); }
        void OnDestroy() { foreach (var o in owned) if (o) Destroy(o); }
    }

    public partial class CardDungeon
    {
        class PackCard3D
        {
            public Transform tr, front, back; public Renderer halo, shadow, foilF, foilB; public Renderer[] rends; public int[] offs;
            public readonly List<Material> mats = new(); public readonly List<TextMesh> txt = new(); public float shine = -1, shake, land, glow; public bool landed; // land: 1 at touchdown, decays (squash); glow: eased halo strength
        }
        class PackState
        {
            public float t; public bool[] up = new bool[4]; public float[] flip = new float[4], hov = new float[4], lean = new float[4], leanY = new float[4];
            public float[] sx = new float[4], sy = new float[4], sz = new float[4], srot = new float[4], ssc = new float[4]; // where each card rests now (eased toward PkTarget)
            public List<PickOpt> tar; public bool curse; /* tar: tarot pack (TarotArt.cs) */ public float flashT = -1; public Color flashC;
            public int sel = -1, lastI = -1; public float lastT = -9; public bool lastWasUp; public float pickT = -1; public int pick = -1; public bool skip; public float skipT = -1;
            public bool torn;
            // 3D stage
            public Transform rig, packRoot, pTop, pBot; public PackRigGuard guard; public Camera cam; public PackCard3D[] c3;
            public Renderer pWhole, pTopR, pBotR, gSpot, gRays, gSeam, gFlash, gRing, gPick; public TextMesh label;
            public ParticleSystem sparks, confetti, dust; public float ringT = -1, ringMax = 900; public Vector2 ringAt;
        }
        PackState pk;
        const float PK_TEAR = .95f, PK_OUT = .42f, PK_GAP = .2f, PK_PICK = .95f, CWID = 132, CHEI = 184, PK_FOV = 30, PK_PW = 150, PK_PH = 216, PK_CUT = .8f;
        const int PK_LAYER = 30;
        static float EaseOutBack(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        static float EaseOutCubic(float x) { x = Mathf.Clamp01(x); return 1 - Mathf.Pow(1 - x, 3); }
        static Color PC(string s) => Canvas2D.ParseColor(s);

        // ---------- rules (unchanged) ----------
        (string name, string light, string dark) PkDef => (pk.curse ? "저주받은 타로 카드팩" : "타로 카드팩", pk.curse ? "#b36bff" : "#e0414b", "#0d0406");
        // Layout: a plain row until a card is selected; then the selected card comes to the centre front and the others
        // fan out behind it to the left and right (keeping their order).
        (Vector2 p, float z, float rot, float sc) PkTarget(int i)
        {
            int n = pk.tar.Count, s = pk.sel; float o = i - (n - 1) / 2f;
            if (s < 0) return (new Vector2(W / 2 + o * 168, 274 + Mathf.Abs(o) * 8), 0, o * .09f, 1); /* user 2026-12-11: cards sat too high; whole fan 34 px lower */
            if (i == s) return (new Vector2(W / 2, 260), -50, 0, 1.12f);
            int k = i < s ? i : i - 1, left = n / 2; bool L = k < left; int d = L ? left - 1 - k : k - left; float side = L ? -1 : 1; // d: 0 = next to the centre card
            return (new Vector2(W / 2 + side * (215 + d * 112), 278 + d * 6), 150 + d * 50, side * (.1f + d * .05f), 1);
        }
        void PkSlots(float dt)
        {
            float k = 1 - Mathf.Exp(-dt * 9);
            for (int i = 0; i < pk.tar.Count; i++) { var g = PkTarget(i); pk.sx[i] = Mathf.Lerp(pk.sx[i], g.p.x, k); pk.sy[i] = Mathf.Lerp(pk.sy[i], g.p.y, k); pk.sz[i] = Mathf.Lerp(pk.sz[i], g.z, k); pk.srot[i] = Mathf.Lerp(pk.srot[i], g.rot, k); pk.ssc[i] = Mathf.Lerp(pk.ssc[i], g.sc, k); }
        }
        static readonly float PK_D = H / 2 / Mathf.Tan(PK_FOV * .5f * Mathf.Deg2Rad); // camera distance: z=0 maps 1:1 to HUD px
        Vector2 PackSlot(int i) => new(pk.sx[i], pk.sy[i]);
        float PackRot(int i) => pk.srot[i];
        bool PackInteractive => pk != null && pk.t > PK_TEAR + PK_OUT + (pk.tar.Count - 1) * PK_GAP + .1f && pk.pickT < 0 && pk.skipT < 0;
        int PackHit(Vector2 m)
        {
            for (int i = pk.tar.Count - 1; i >= 0; i--)
            {
                var p = PackSlot(i); float pf = PK_D / (PK_D + pk.sz[i]), hs = pf * pk.ssc[i]; p = new Vector2(W / 2 + (p.x - W / 2) * pf, H / 2 + (p.y - H / 2) * pf); // cards pushed back look smaller and nearer the middle
                float a = -PackRot(i), dx = m.x - p.x, dy = m.y - (p.y - pk.hov[i] * 16);
                float lx = dx * Mathf.Cos(a) - dy * Mathf.Sin(a), ly = dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
                if (Mathf.Abs(lx) < CWID / 2 * hs && Mathf.Abs(ly) < CHEI / 2 * hs) return i;
            }
            return -1;
        }
        Rect PkBtnPick => pk != null && pk.curse ? new(W / 2 - 85, 484, 170, 40) : new(W / 2 + 8, 484, 170, 40); /* a cursed pack has one centred button */
        Rect PkBtnSkip => new(W / 2 - 178, 484, 170, 40);

        void PackClick(int i)
        {
            float now = Time.unscaledTime;
            if (pk.up[i] && pk.lastI == i && now - pk.lastT < .4f && pk.lastWasUp) { PackPick(i); return; }
            bool was = pk.up[i];
            if (!pk.up[i]) { pk.up[i] = true; Sfx("flip"); }
            pk.sel = i; pk.lastI = i; pk.lastT = now; pk.lastWasUp = was;
        }
        void PackPick(int i)
        {
            if (pk.pickT >= 0) return; pk.pick = i; pk.pickT = 0; Sfx("chime"); var p = PackSlot(i); pk.flashT = .45f; pk.flashC = PC("#fff3c4"); // short soft flash
            Burst(p.x, p.y, 70, new[] { "#ffd166", "#fff3c4", "#ffffff", "#ffffff" }, 80, 360); Ring(p, 800);
        }
        void PackFinish()
        {
            var st = pk; pk = null; modal = null; if (st.rig) Destroy(st.rig.gameObject);
            if (!st.skip) st.tar[st.pick].take();
        }

        void PackStep(float dt)
        {
            if (pk == null) return;
            pk.t += dt; PkSlots(dt);
            var m = Mouse(); int hit = PackInteractive ? PackHit(m) : -1;
            for (int i = 0; i < pk.tar.Count; i++)
            {
                var p = PackSlot(i); var c3 = pk.c3[i];
                pk.hov[i] = Mathf.MoveTowards(pk.hov[i], i == hit || i == pk.sel ? 1 : 0, dt * 4);
                pk.lean[i] = Mathf.Lerp(pk.lean[i], i == hit ? Mathf.Clamp((m.x - p.x) / CWID * 2, -1, 1) : 0, dt * 10);
                pk.leanY[i] = Mathf.Lerp(pk.leanY[i], i == hit ? Mathf.Clamp((m.y - p.y) / CHEI * 2, -1, 1) : 0, dt * 10);
                c3.shake = Mathf.Max(0, c3.shake - dt * 2); c3.land = Mathf.Max(0, c3.land - dt * 5);
                if (!c3.landed && pk.t - PK_TEAR - i * PK_GAP >= PK_OUT * .8f) { c3.landed = true; c3.land = 1; Sfx("flip"); Burst(p.x, p.y + 80, 10, new[] { "#fff3c4", "#e8c15a" }, 40, 150); } // touchdown: squash and a puff
                if (c3.shine >= 0) { c3.shine += dt / .7f; if (c3.shine > 1.4f) c3.shine = -1; }
                if (pk.up[i] && pk.flip[i] < 1)
                {
                    float was = pk.flip[i]; pk.flip[i] = Mathf.Min(1, pk.flip[i] + dt / .42f);
                    if (was < .5f && pk.flip[i] >= .5f)
                    {   // the face shows: shine sweep, sparks, and a ring for special cards
                        c3.shine = 0;
                        Burst(p.x, p.y, 16, new[] { "#ffd166", "#ffffff", "#ffffff", "#ffffff" }, 60, 200);
                    }
                }
            }
            if (!pk.torn && pk.t >= PK_TEAR)
            {
                pk.torn = true; Sfx("pack"); var pc = PkDef;
                pk.pWhole.enabled = false; pk.pTopR.enabled = pk.pBotR.enabled = true;
                Burst(W / 2, 250, 120, new[] { pc.light, pc.light, "#ffd166", "#ffffff" }, 120, 560, true); Ring(new Vector2(W / 2, 250), 1100);
            }
            if (PackInteractive)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    if (hit >= 0) PackClick(hit);
                    else if (PkBtnPick.Contains(m) && pk.sel >= 0 && pk.up[pk.sel]) PackPick(pk.sel);
                    else if (!pk.curse && PkBtnSkip.Contains(m)) { pk.skip = true; pk.skipT = 0; }
                }
                for (int i = 0; i < pk.tar.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) PackClick(i);
                if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E)) && pk.sel >= 0 && pk.up[pk.sel]) PackPick(pk.sel);
                if (Input.GetKeyDown(KeyCode.Space)) { for (int i = 0; i < pk.tar.Count; i++) if (!pk.up[i]) { pk.up[i] = true; Sfx("flip"); } if (pk.sel < 0) pk.sel = 0; } // flip everything at once
                if (!pk.curse && Input.GetKeyDown(KeyCode.Escape)) { pk.skip = true; pk.skipT = 0; }
            }
            if (pk.flashT >= 0) { pk.flashT += dt / .45f; if (pk.flashT > 1) pk.flashT = -1; }
            if (pk.ringT >= 0) { pk.ringT += dt / .55f; if (pk.ringT > 1) pk.ringT = -1; }
            if (pk.pickT >= 0)
            {
                pk.pickT += dt; if (pk.pickT > PK_PICK) { PackFinish(); return; }
                if (pk.pickT < .6f) for (int k = 0; k < 3; k++) pk.sparks.Emit(new ParticleSystem.EmitParams { position = new Vector3(W / 2 + rnd(-90, 90), -(236 + rnd(40, 120)), -150), velocity = new Vector3(rnd(-30, 30), rnd(120, 320), 0), startLifetime = rnd(.4f, .8f), startSize = rnd(5, 11), startColor = PC(pick(new[] { "#ffd166", "#fff3c4" })) }, 1); // sparks rising around the chosen card
            }
            if (pk.skipT >= 0) { pk.skipT += dt; if (pk.skipT > .35f) { PackFinish(); return; } }
            if (Random.value < dt * 16) pk.dust.Emit(new ParticleSystem.EmitParams { position = new Vector3(rnd(0, W), -(H + 5), rnd(-200, 60)), velocity = new Vector3(rnd(-10, 10), rnd(25, 60), 0), startLifetime = rnd(3, 6), startSize = rnd(3, 8), startColor = PC("#e8c15a") }, 1); // drifting gold dust
            foreach (var ps in new[] { pk.sparks, pk.confetti, pk.dust }) ps.Simulate(dt, false, false, false); // stepped by hand so it follows the game's dt
        }
        void Ring(Vector2 at, float max) { pk.ringT = 0; pk.ringAt = at; pk.ringMax = max; }
        void Burst(float x, float y, int n, string[] cols, float sp0, float sp1, bool cardsToo = false)
        {
            for (int i = 0; i < n; i++)
            {
                float a = rnd(0, 6.28f), v = rnd(sp0, sp1); bool cf = cardsToo && i % 4 == 0;
                var e = new ParticleSystem.EmitParams { position = new Vector3(x, -y, -20), velocity = new Vector3(Mathf.Cos(a) * v, 60 - Mathf.Sin(a) * v, rnd(-.5f, .15f) * v), startLifetime = rnd(.5f, 1.1f) * (cf ? 1.7f : 1), startColor = PC(pick(cols)) };
                if (cf) { e.startSize3D = new Vector3(7, 11, 1); e.rotation = rnd(0, 360); pk.confetti.Emit(e, 1); }
                else { e.startSize = rnd(5, 14); pk.sparks.Emit(e, 1); }
            }
        }

        void PkBack(string dk, string md)
        {
            float w = CWID, h = CHEI;
            cx.fillStyle = "#e8c15a"; rr(-w / 2, -h / 2, w, h, 10); cx.fill();
            cx.fillStyle = dk; rr(-w / 2 + 3, -h / 2 + 3, w - 6, h - 6, 8); cx.fill();
            cx.fillStyle = md; rr(-w / 2 + 10, -h / 2 + 10, w - 20, h - 20, 5); cx.fill();
            cx.fillStyle = "#e8c15a2e"; // diamond lattice
            for (int r = 0; r < 9; r++) for (int q = 0; q < 6; q++) { float x = -w / 2 + 20 + q * 18.4f + (r % 2) * 9.2f, y = -h / 2 + 20 + r * 18; if (x > w / 2 - 16) continue; cx.beginPath(); cx.moveTo(x, y - 6); cx.lineTo(x + 5, y); cx.lineTo(x, y + 6); cx.lineTo(x - 5, y); cx.closePath(); cx.fill(); }
            cx.strokeStyle = "#e8c15a"; cx.lineWidth = 1.5f; rr(-w / 2 + 10, -h / 2 + 10, w - 20, h - 20, 5); cx.stroke();
            cx.fillStyle = dk; cx.beginPath(); cx.arc(0, 0, 31, 0, 7); cx.fill(); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 2; cx.beginPath(); cx.arc(0, 0, 31, 0, 7); cx.stroke();
            for (int k = 0; k < 4; k++) { cx.save(); cx.rotate(k * Mathf.PI / 2); cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.moveTo(0, -25); cx.lineTo(8, -8); cx.lineTo(0, 0); cx.lineTo(-8, -8); cx.closePath(); cx.fill(); cx.restore(); }
            cx.fillStyle = dk; cx.beginPath(); cx.arc(0, 0, 5, 0, 7); cx.fill();
        }

        // ---------- 3D stage: build ----------
        static Mesh pkQuad;
        static Mesh PkQuad()
        {
            if (pkQuad) return pkQuad;
            pkQuad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            return pkQuad;
        }
        Transform PkNode(Transform parent, string name) { var g = new GameObject(name) { layer = PK_LAYER }; g.transform.SetParent(parent, false); return g.transform; }
        T PkOwn<T>(T o) where T : Object { pk.guard.owned.Add(o); return o; }
        Renderer PkQ(Transform parent, string shader, float w, float h, int order)
        {
            var t = PkNode(parent, shader); t.localScale = new Vector3(w, h, 1);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = PkQuad(); var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = PkOwn(new Material(Resources.Load<Shader>("PackFx/" + shader))); r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }
        Renderer PkGlow(Transform parent, float x, float y, float z, float w, float h, int order, int shape, Color c, float p1 = .5f, float p2 = .1f)
        {
            var r = PkQ(parent, "Glow", w, h, order); r.transform.localPosition = new Vector3(x, -y, z);
            var m = r.sharedMaterial; m.SetColor("_Color", c); m.SetFloat("_Shape", shape); m.SetFloat("_P1", p1); m.SetFloat("_P2", p2); m.SetFloat("_Alpha", 0);
            return r;
        }
        TextMesh PkText(Transform parent, string s, float x, float y, float px, Color col, int order, List<TextMesh> list, float rotZ = 0)
        {
            var t = PkNode(parent, "t"); t.localPosition = new Vector3(x, -y, -.5f); t.localRotation = Quaternion.Euler(0, 0, rotZ);
            var tm = t.gameObject.AddComponent<TextMesh>(); tm.font = font; tm.fontSize = Mathf.Clamp(Mathf.RoundToInt(px * 3), 8, 300); tm.characterSize = 10f * px / tm.fontSize; // 3x supersampled glyphs
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold; tm.color = col; tm.text = s;
            var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = order; list?.Add(tm); return tm;
        }
        // one card side: the art texture (when there is one) as the body, then whatever `draw` paints with the 2D canvas API
        // baked into a mesh on top; the canvas texts become TextMesh children
        Transform PkSide(Transform parent, Texture2D art, System.Action draw, PackCard3D c, bool turned)
        {
            var t = PkNode(parent, turned ? "back" : "front"); if (turned) t.localRotation = Quaternion.Euler(0, 180, 0);
            if (art) { var q = PkQ(t, "Glow", CWID, CHEI, 2); Destroy(q.sharedMaterial); var am = PkOwn(new Material(Shader.Find("Sprites/Default"))); am.mainTexture = art; q.sharedMaterial = am; c.mats.Add(am); }
            if (draw == null) return t;
            var keep = cx; var cv = new Canvas2D(); cx = cv; cv.BeginFrame(); draw(); cv.EndFrame(); cx = keep; cv.mesh.RecalculateBounds();
            var o = PkNode(t, "overlay"); o.gameObject.AddComponent<MeshFilter>().sharedMesh = PkOwn(cv.mesh); var r = o.gameObject.AddComponent<MeshRenderer>();
            var m = PkOwn(new Material(Shader.Find("Sprites/Default"))); r.sharedMaterial = m; r.sortingOrder = 3; c.mats.Add(m);
            foreach (var q in cv.texts) PkText(t, q.text, q.pos.x, q.pos.y, q.size, q.color, 4, c.txt, -q.rot * Mathf.Rad2Deg);
            return t;
        }
        // card art (Resources/Cards, skin from CardArt.cs); null for the back
        ParticleSystem PkPS(string name, Material m, int order, float grav, bool stretch, params float[] alphaKeys)
        {
            var g = PkNode(pk.rig, name).gameObject; var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = 900; main.gravityModifier = grav; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startSpeed = 0;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, Enumerable.Range(0, alphaKeys.Length / 2).Select(i => new GradientAlphaKey(alphaKeys[i * 2 + 1], alphaKeys[i * 2])).ToArray());
            col.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.sortingOrder = order;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .03f; r.lengthScale = 1; }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }
        void PkBuild()
        {
            var pc = PkDef; Color cl = PC(pc.light), cd = PC(pc.dark);
            var root = new GameObject("PackRig") { layer = PK_LAYER }.transform; root.position = new Vector3(5000, 5000, 0); // far outside the dungeon camera's range
            pk.rig = root; pk.guard = root.gameObject.AddComponent<PackRigGuard>(); pk.guard.touched = Time.frameCount;
            // the z=0 plane of the rig maps 1:1 to HUD pixels: HUD (x, y) -> local (x, -y, 0); negative z comes toward the viewer
            var ct = PkNode(root, "PackCam"); float d = H / 2 / Mathf.Tan(PK_FOV * .5f * Mathf.Deg2Rad); ct.localPosition = new Vector3(W / 2, -H / 2, -d);
            var cam = pk.cam = ct.gameObject.AddComponent<Camera>(); cam.fieldOfView = PK_FOV; cam.nearClipPlane = 20; cam.farClipPlane = d + 2000;
            cam.clearFlags = CameraClearFlags.Depth; cam.depth = 2; cam.cullingMask = 1 << PK_LAYER; cam.allowHDR = false;

            pk.gSpot = PkGlow(root, W / 2, 255, 60, 1100, 720, 0, 0, cl, .35f);
            pk.gRays = PkGlow(root, W / 2, 255, 50, 1250, 1250, 1, 2, Color.Lerp(cl, Color.white, .35f), 1);
            pk.gPick = PkGlow(root, W / 2, 236, 30, 820, 820, 139, 2, PC("#ffe7a0"), 1.4f);
            pk.gRing = PkGlow(root, 0, 0, 0, 100, 100, 880, 1, Color.Lerp(cl, Color.white, .5f), .8f, .07f);
            pk.gFlash = PkGlow(root, W / 2, 250, -10, 2600, 2600, 950, 0, new Color(1, .97f, .88f), 0);

            // the pack: one whole wrapper until the tear, then a top strip and a body cut along the same jagged line
            var pr = pk.packRoot = PkNode(root, "Pack"); float seed = rnd(0, 50);
            pk.gSeam = PkGlow(pr, 0, -(PK_CUT - .5f) * PK_PH, -2, 300, 90, 510, 0, new Color(1, .95f, .75f), .2f);
            pk.pWhole = PkQ(pr, "Pack", PK_PW, PK_PH, 500);
            pk.pBot = PkNode(pr, "Body"); pk.pBotR = PkQ(pk.pBot, "Pack", PK_PW, PK_PH, 501);
            pk.pTop = PkNode(pr, "Top"); pk.pTop.localPosition = new Vector3(0, PK_PH * .4f, 0); pk.pTopR = PkQ(pk.pTop, "Pack", PK_PW, PK_PH, 502); pk.pTopR.transform.localPosition = new Vector3(0, -PK_PH * .4f, 0);
            foreach (var r in new[] { pk.pWhole, pk.pBotR, pk.pTopR }) { var m = r.sharedMaterial; m.SetColor("_ColorA", pk.curse ? PC("#3a0c14") : cl); m.SetColor("_ColorB", cd); m.SetFloat("_Aspect", PK_PW / PK_PH); m.SetFloat("_Seed", seed); }
            pk.pTopR.sharedMaterial.SetFloat("_CutLo", PK_CUT); pk.pBotR.sharedMaterial.SetFloat("_CutHi", PK_CUT); pk.pTopR.enabled = pk.pBotR.enabled = false;
            pk.label = PkText(pk.pBot, pc.name, 0, 0, 16, Color.white, 503, null);

            pk.c3 = new PackCard3D[pk.tar.Count];
            for (int i = 0; i < pk.tar.Count; i++)
            {
                var c = pk.c3[i] = new PackCard3D();
                c.shadow = PkGlow(root, 0, 0, 8, CWID * 1.5f, CHEI * 1.36f, 90, 3, Color.black, .667f, .735f); c.shadow.sharedMaterial.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                c.tr = PkNode(root, "Card" + i);
                c.halo = PkGlow(c.tr, 0, 0, 1, CWID * 1.5f, CHEI * 1.36f, 1, 3, Color.white, .667f, .735f);
                c.front = PkSide(c.tr, TarotTex(pk.tar[i].tarot, pk.tar[i].rev), null, c, false);
                c.foilF = PkQ(c.front, "Foil", CWID, CHEI, 5);
                var fm = c.foilF.sharedMaterial;
                fm.SetColor("_Tint", Color.white); fm.SetFloat("_Rainbow", 0); fm.SetFloat("_Strength", 0); fm.SetFloat("_Sparkle", 0);
                var bart = TarotTex(null, pk.curse);
                c.back = PkSide(c.tr, bart, bart ? null : (System.Action)(() => PkBack(pk.curse ? "#1a0a0e" : "#7a1424", pk.curse ? "#3a0c14" : "#8f1d30")), c, true);
                c.foilB = PkQ(c.back, "Foil", CWID, CHEI, 5); c.foilB.sharedMaterial.SetColor("_Tint", PC("#ffd98a")); c.foilB.sharedMaterial.SetFloat("_Strength", .12f); c.foilB.sharedMaterial.SetFloat("_Sparkle", .25f);
                { var sq = new Vector3(1, 208f / 128 * CWID / CHEI, 1); c.front.localScale = c.back.localScale = sq; } /* tarot cards are taller than trump cards */ c.rends = c.tr.GetComponentsInChildren<Renderer>(true); c.offs = c.rends.Select(r => r.sortingOrder).ToArray();
                c.tr.gameObject.SetActive(false); c.shadow.gameObject.SetActive(false);
            }

            var spark = PkOwn(new Material(Resources.Load<Shader>("PackFx/Spark")));
            pk.sparks = PkPS("Sparks", spark, 900, 26, true, 0, 1, .5f, 1, 1, 0);
            var sz = pk.sparks.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .15f));
            pk.confetti = PkPS("Confetti", PkOwn(new Material(Shader.Find("Sprites/Default"))), 890, 22, false, 0, 1, .7f, 1, 1, 0);
            var cm = pk.confetti.main; cm.startSize3D = true; var rot = pk.confetti.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-9, 9);
            pk.dust = PkPS("Dust", spark, 80, 0, false, 0, 0, .2f, 1, .7f, 1, 1, 0);
            var nz = pk.dust.noise; nz.enabled = true; nz.strength = 14; nz.frequency = .25f;
            PkSlots(99); PkRig();
        }

        // ---------- 3D stage: per-frame pose ----------
        static void PkA(Renderer r, float a) => r.sharedMaterial.SetFloat("_Alpha", Mathf.Clamp01(a));
        void PkRig()
        {
            var S = pk; S.guard.touched = Time.frameCount; var pc = PkDef;
            var v = View(); S.cam.rect = new Rect(v.x / Screen.width, v.y / Screen.height, v.width / Screen.width, v.height / Screen.height);
            float t = S.t, u = t - PK_TEAR, fade = S.pickT >= 0 ? Mathf.Clamp01(1 - (S.pickT - (PK_PICK - .3f)) / .3f) : S.skipT >= 0 ? 1 - S.skipT / .35f : 1;
            float inA = Mathf.Clamp01(t / .25f) * fade, g = Mathf.Clamp01((t - .45f) / (PK_TEAR - .45f)); // g: the pack charging up before the tear

            PkA(S.gSpot, .3f * inA);
            PkA(S.gRays, (S.torn ? .1f + .12f * Mathf.Clamp01(1 - u / .8f) : .16f * g) * fade); S.gRays.sharedMaterial.SetFloat("_Spin", t * .22f);
            bool rf = S.flashT >= 0; S.gFlash.sharedMaterial.SetColor("_Color", rf ? S.flashC : new Color(1, .97f, .88f));
            PkA(S.gFlash, rf ? .6f * (1 - S.flashT) : S.torn ? .95f * (1 - Mathf.Clamp01(u / .32f)) : .12f * g * g);
            if (S.ringT >= 0) { float k = EaseOutCubic(S.ringT); S.gRing.transform.localPosition = new Vector3(S.ringAt.x, -S.ringAt.y, -5); S.gRing.transform.localScale = Vector3.one * Mathf.Lerp(120, S.ringMax, k); PkA(S.gRing, (1 - S.ringT) * fade); } else PkA(S.gRing, 0);

            // the pack: drops in turning, charges (shake, white-hot, light leaking at the seam), tears
            bool packOn = u < .7f; S.packRoot.gameObject.SetActive(packOn);
            if (packOn && !S.torn)
            {
                float drop = EaseOutBack(t / .45f), sh = g * g;
                S.packRoot.localPosition = new Vector3(W / 2 + Mathf.Sin(t * 75) * 5 * sh, -Mathf.LerpUnclamped(-170, 255, drop), -40 * g);
                S.packRoot.localRotation = Quaternion.Euler(Mathf.Sin(t * 31) * 3 * sh, Mathf.Lerp(-65, 0, EaseOutCubic(t / .55f)) + Mathf.Sin(t * 38) * 6 * sh, Mathf.Sin(t * 46) * 3 * sh);
                S.packRoot.localScale = Vector3.one * (1 + .1f * g + .03f * Mathf.Sin(t * 30) * sh);
                S.pWhole.sharedMaterial.SetFloat("_Flash", .6f * sh); S.pWhole.sharedMaterial.SetFloat("_Sheen", t * .9f); S.pWhole.sharedMaterial.SetFloat("_Alpha", inA);
                PkA(S.gSeam, g); S.gSeam.transform.localScale = new Vector3(200 + 140 * g, 30 + 80 * g, 1);
                var lc = S.label.color; lc.a = inA; S.label.color = lc;
            }
            else if (packOn)
            {
                float k = EaseOutCubic(u / .6f), a = 1 - Mathf.Clamp01((u - .15f) / .5f);
                S.packRoot.localRotation = Quaternion.identity; S.packRoot.localPosition = new Vector3(W / 2, -255, -40);
                S.pTop.localPosition = new Vector3(-90 * k, PK_PH * .4f + 150 * k - 60 * k * k, -80 * k); S.pTop.localRotation = Quaternion.Euler(-140 * k, 35 * k, 70 * k);
                S.pBot.localPosition = new Vector3(25 * k, -260 * k * k, 30 * k); S.pBot.localRotation = Quaternion.Euler(25 * k, -20 * k, -16 * k);
                foreach (var r in new[] { S.pTopR, S.pBotR }) { r.sharedMaterial.SetFloat("_Alpha", a); r.sharedMaterial.SetFloat("_Flash", .6f * (1 - Mathf.Clamp01(u / .2f))); }
                PkA(S.gSeam, 1 - u / .2f); var lc = S.label.color; lc.a = a; S.label.color = lc;
            }

            // the cards
            Vector3 camP = S.cam.transform.position;
            for (int i = 0; i < S.tar.Count; i++)
            {
                var c = S.c3[i]; float ci = u - i * PK_GAP; bool on = S.torn && ci > 0; c.tr.gameObject.SetActive(on); c.shadow.gameObject.SetActive(on); if (!on) continue;
                float kc = Mathf.Clamp01(ci / PK_OUT), k = EaseOutBack(kc), hov = S.hov[i], f = S.flip[i], fs = f * f * (3 - 2 * f), arc = Mathf.Sin(kc * Mathf.PI);
                var p = PackSlot(i);
                float x = Mathf.LerpUnclamped(W / 2, p.x, k) + Mathf.Sin(t * 90) * 5 * c.shake, y = Mathf.LerpUnclamped(250, p.y, k) - arc * 70 + Mathf.Sin(t * 1.7f + i * 2.1f) * 3 * kc - hov * 16;
                float z = S.sz[i] * k - arc * 130 - hov * 45 - Mathf.Sin(f * Mathf.PI) * 70, rot = PackRot(i) * k + 6.2832f * (1 - EaseOutCubic(kc)), sc = Mathf.LerpUnclamped(.35f, 1, k) * S.ssc[i] * (1 + .1f * Mathf.Sin(f * Mathf.PI)) * (1 + .12f * c.land), a = 1;
                // face down = 180; the flip brings it to 0
                float yaw = 180 * (1 - fs) - S.lean[i] * 14 + Mathf.Sin(t * 1.3f + i) * 3 * kc, pitch = -S.leanY[i] * 12 + Mathf.Cos(t * 1.1f + i * 1.7f) * 2 * kc;
                if (S.pickT >= 0)
                {
                    float q = EaseOutCubic(S.pickT / .55f);
                    if (i == S.pick) { x = Mathf.Lerp(x, W / 2, q); y = Mathf.Lerp(y, 226, q); z = Mathf.Lerp(z, -190, q); rot *= 1 - q; yaw += 360 * q; a = fade; sc *= 1 + .22f * Mathf.Sin(Mathf.Clamp01(S.pickT / .3f) * Mathf.PI); } // punch
                    else { a = 1 - q; y += 110 * q; z += 160 * q; rot += (i < S.pick ? -.3f : .3f) * q; pitch += 40 * q; }
                }
                if (S.skipT >= 0) { float q = S.skipT / .35f; a = fade; y += 150 * q * q; pitch += 55 * q; z += 80 * q; }
                c.tr.localPosition = new Vector3(x, -y, z); c.tr.localRotation = Quaternion.Euler(0, 0, -rot * Mathf.Rad2Deg) * Quaternion.Euler(pitch, yaw, 0); c.tr.localScale = Vector3.one * sc;
                bool face = Vector3.Dot(c.tr.forward, c.tr.position - camP) > 0; c.front.gameObject.SetActive(face); c.back.gameObject.SetActive(!face);
                int rank = i == S.pick ? 2 : i == S.sel || hov > .5f ? 1 : 0; for (int r = 0; r < c.rends.Length; r++) c.rends[r].sortingOrder = 100 + rank * 20 + c.offs[r];

                float hs = hov * hov * (3 - 2 * hov), glow = c.glow = Mathf.Lerp(c.glow, Mathf.Max(hs * .5f, i == S.pick ? .85f : 0), .1f);
                c.halo.sharedMaterial.SetColor("_Color", PC("#fff3c4")); PkA(c.halo, glow * a * .75f);
                var tilt = new Vector4(S.lean[i] + Mathf.Sin(t * 1.3f + i) * .3f + yaw / 90f, S.leanY[i] + Mathf.Cos(t * 1.1f + i * 1.7f) * .25f, 0, 0);
                var fm = c.foilF.sharedMaterial; fm.SetVector("_Tilt", tilt); fm.SetFloat("_Sweep", c.shine); fm.SetFloat("_Alpha", a);
                fm = c.foilB.sharedMaterial; fm.SetVector("_Tilt", tilt); fm.SetFloat("_Sweep", kc < 1 ? -1 : (t * .4f + i * .37f) % 2.4f - .5f); fm.SetFloat("_Alpha", a);
                foreach (var m in c.mats) m.color = new Color(1, 1, 1, a);
                foreach (var tm in c.txt) { var col = tm.color; col.a = a; tm.color = col; }
                // soft shadow on the table plane: slides away and softens as the card lifts
                float lift = -z; c.shadow.transform.localPosition = new Vector3(x + 6 + lift * .1f, -(y + 10 + lift * .16f), 8); c.shadow.transform.localRotation = Quaternion.Euler(0, 0, -rot * Mathf.Rad2Deg);
                c.shadow.transform.localScale = new Vector3(CWID * 1.5f * Mathf.Max(.08f, Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad))) * sc, CHEI * 1.36f * sc, 1); PkA(c.shadow, .28f * a * kc / (1 + lift * .006f) * Mathf.Clamp01(1 - S.sz[i] / 60)); // no shadow for cards pushed back: it read as a black box
            }
            // beam of rays behind the chosen card
            if (S.pickT >= 0) { PkA(S.gPick, .6f * Mathf.Clamp01(S.pickT / .3f) * fade); S.gPick.sharedMaterial.SetFloat("_Spin", t * .9f); } else PkA(S.gPick, 0);
        }

        // ---------- HUD part: backdrop, title, held hand, buttons ----------
        void DrawPack()
        {
            if (pk == null) return;
            PkRig();
            if (pk.t > .12f && pk.pickT < PK_PICK - .15f) { cx.texts.Clear(); cw.texts.Clear(); } // game HUD / floor texts are drawn over everything; drop them while the screen is up
            var pc = PkDef; float t = pk.t, fade = pk.pickT >= 0 ? Mathf.Clamp01(1 - (pk.pickT - (PK_PICK - .3f)) / .3f) : pk.skipT >= 0 ? 1 - pk.skipT / .35f : 1;
            float inA = Mathf.Clamp01(t / .25f) * fade;
            cx.globalAlpha = .86f * inA; cx.fillStyle = "#07040a"; cx.fillRect(0, 0, W, H); cx.globalAlpha = 1;
            cx.globalAlpha = inA; cx.textAlign = "center"; cx.textBaseline = "middle";
            /* title and subtitle removed (user 2026-12-11) */
            
            cx.globalAlpha = 1;

            // Selected tarot details
            float rowA = Mathf.Clamp01((t - PK_TEAR - .3f) / .4f) * fade; if (rowA <= 0) return;
            cx.globalAlpha = rowA;
            if (pk.sel >= 0 && pk.up[pk.sel]) TarotPanel(pk.tar[pk.sel]);
            else { cx.fillStyle = "#ffffffaa"; cx.font = "700 17px Noto Sans KR"; cx.fillText("뒤집어 봐야 압니다", W / 2, 427); }
            // buttons
            var m = Mouse(); bool can = pk.sel >= 0 && pk.up[pk.sel] && PackInteractive;
            void Btn(Rect r, string s, bool on, bool main)
            {
                bool hv = on && r.Contains(m);
                cx.font = "700 16px Noto Sans KR";
                ShadowText(hv ? "›  " + s + "  ‹" : s, r.center.x, r.center.y, !on ? "#827984" : hv ? "#fff3bd" : main ? "#ffd166" : "#e5dfe8");
            }
            if (!pk.curse) Btn(PkBtnSkip, "넘기기", PackInteractive, false); Btn(PkBtnPick, "선택", can, true);
            cx.globalAlpha = 1;
        }

    }
}
