// Death, kill and chip-income presentation (user 2026-12-10). Self-driven: the DeathFx component calls DxLate once a frame after the game.
//  2. Chip income: every chip gained in play pops up at the player, bounces once on the floor and flies into the HUD chip
//     counter, which flashes. Found by itself from the chips delta. No wiring. Optional HudUI line: DxChipBump / DxChipsShown.
//  3. Player death: freeze frame, slow motion, the hand and the chips burst out of the body, the mannequin plays Death_A, the 3D
//     picture loses its colour under a pulsing vignette and the camera pushes in; then the old end flow goes on.
//     Wiring (CardDungeon.Hurt, last line):  if (hp <= 0) DxDie(() => TransitionFx.Play(...same call as before...));
//     Without that line the sequence still plays, but under the game-over wipe that starts at once.
// Pools are built once (DxInit); a kill or a pickup allocates nothing afterwards. Shader: Resources/DeathFx/Debris.
// Test: CardDungeon.exe -deathshot <prefix> [kill|chip|die] saves PNG frames (15 a second) and quits.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        const int DX_CARDS = 40, DX_CHIPS = 56, DX_FLY = 16, DX_GLOWS = 4;
        const float DX_G = 26, DX_DIE_T = 1.6f, DX_HIT = .12f; // gravity (world units), death sequence length, freeze frame (unscaled s)
        static readonly Vector2 DX_HUD = new(21, 42);          // centre of the HUD chip icon (HudUI.DrawHud: x0 12, ry 42, 15 px grid x 1.2)
        static readonly int DX_ALPHA = Shader.PropertyToID("_Alpha"), DX_COLOR = Shader.PropertyToID("_Color"), DX_SHAPE = Shader.PropertyToID("_Shape"), DX_SPIN = Shader.PropertyToID("_Spin");
        struct DxP { public Transform tf; public Renderer r; public MeshFilter mf; public Vector3 v, ax; public Quaternion q; public float spin, t, life, s; public int hits; public bool on, slow; }
        struct DxF { public Transform tf; public Renderer r; public Vector3 p, v, from; public float t, spin; public int ph, val; public bool on; }
        struct DxGl { public Transform tf; public Renderer r; public Material m; public float t, T, size; public bool on; }
        DxP[] dxCard, dxChip; DxF[] dxFly; DxGl[] dxGlow; int dxCardN, dxChipN, dxFlyN, dxGlowN;
        Material[] dxFaces; Mesh[] dxChipMesh; Shader dxSh; readonly Dictionary<Texture, Material> dxFaceOf = new();
        int dxChipsPrev, dxPending; float dxBump; Transform dxHudGlow; Material dxHudGlowM;
        float dxDieT = -1, dxPx, dxPy; bool dxHold, dxBurst; System.Action dxDone; Quaternion dxRot;
        PostFx dxPost; float dxSat0, dxVig0, dxCon0; AnimationState dxClip;

        /// <summary>0..1 pop of the HUD chip counter when a flying chip lands (for HudUI: scale the icon and the number by 1 + .35 * this).</summary>
        internal float DxChipBump => dxBump * dxBump;
        /// <summary>Chip count for the HUD: chips still in the air are not counted yet.</summary>
        internal int DxChipsShown => Mathf.Max(0, chips - dxPending - (state == "play" && modal == null && hp > 0 ? Mathf.Max(0, chips - dxChipsPrev) : 0)); // the HUD is drawn before DxLate sees this frame's gain

        /// <summary>Player death: plays the sequence, then calls done once (the old game-over transition). Safe to call again while it runs.</summary>
        internal void DxDie(System.Action done)
        {
            if (dxDieT >= 0 || dxHold) return;
            dxDieT = 0; dxDone = done; dxBurst = false; dxPx = px; dxPy = py; Time.timeScale = .03f;
            if (kk) dxRot = kk.transform.rotation;
            dxPost = cam3 ? cam3.GetComponent<PostFx>() : null; if (dxPost) { dxSat0 = dxPost.saturation; dxVig0 = dxPost.vignette; dxCon0 = dxPost.contrast; }
            DxInit(); DxGlowAt(new Vector3(px / 40f, .8f, -py / 40f), 4f, Color.white, .2f, 0);
        }

        // ---------- build (once) ----------
        void DxInit()
        {
            if (dxCard != null) return;
            var root = new GameObject("DeathFx").transform; dxSh = Resources.Load<Shader>("DeathFx/Debris");
            var quad = DxQuad(1, 1.4f); string[] fs = { "S", "H", "D", "C", "H", "S" }; int[] fr = { 14, 13, 12, 11, 10, 7 };
            dxFaces = new Material[fs.Length]; for (int i = 0; i < fs.Length; i++) dxFaces[i] = DxFace(CardTex(fs[i], fr[i]));
            var chipMat = new Material(dxSh);
            dxChipMesh = new[] { DxChipMeshOf(new Color32(0xd2, 0x3b, 0x3b, 255)), DxChipMeshOf(new Color32(0x2d, 0x6f, 0xd1, 255)), DxChipMeshOf(new Color32(0x2f, 0x9e, 0x5b, 255)), DxChipMeshOf(new Color32(0x2a, 0x25, 0x30, 255)), DxChipMeshOf(new Color32(0xe8, 0xc1, 0x5a, 255)) };
            MeshRenderer Make(string n, Mesh m, Material mat, out MeshFilter mf)
            {
                var g = new GameObject(n); g.transform.SetParent(root, false); mf = g.AddComponent<MeshFilter>(); mf.sharedMesh = m;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; return r;
            }
            dxCard = new DxP[DX_CARDS]; for (int i = 0; i < DX_CARDS; i++) { var r = Make("dxCard", quad, dxFaces[i % dxFaces.Length], out var mf); dxCard[i] = new DxP { tf = r.transform, r = r, mf = mf }; }
            dxChip = new DxP[DX_CHIPS]; for (int i = 0; i < DX_CHIPS; i++) { var r = Make("dxChip", dxChipMesh[i % 4], chipMat, out var mf); dxChip[i] = new DxP { tf = r.transform, r = r, mf = mf }; }
            dxFly = new DxF[DX_FLY]; for (int i = 0; i < DX_FLY; i++) { var r = Make("dxFlyChip", dxChipMesh[0], chipMat, out _); dxFly[i] = new DxF { tf = r.transform, r = r }; }
            var sq = DxQuad(1, 1); var gsh = Resources.Load<Shader>("PackFx/Glow");
            dxGlow = new DxGl[DX_GLOWS]; for (int i = 0; i < DX_GLOWS; i++) { var m = new Material(gsh); var r = Make("dxGlow", sq, m, out _); dxGlow[i] = new DxGl { tf = r.transform, r = r, m = m }; }
            // HUD: a soft gold flash over the chip counter, drawn by Cam2D (layer 5) just in front of the HUD canvas
            dxHudGlowM = new Material(gsh); dxHudGlowM.SetColor(DX_COLOR, new Color(1, .82f, .4f)); dxHudGlowM.SetFloat(DX_ALPHA, 0);
            var hr = Make("dxHudGlow", sq, dxHudGlowM, out _); hr.gameObject.layer = 5; hr.enabled = true; dxHudGlow = hr.transform; dxHudGlow.position = new Vector3(DX_HUD.x, -DX_HUD.y, -1);
        }
        Material DxFace(Texture t)
        {
            if (!t) return dxFaces[0];
            if (!dxFaceOf.TryGetValue(t, out var m)) { m = new Material(dxSh) { mainTexture = t }; m.SetFloat("_Back", 1); dxFaceOf[t] = m; }
            return m;
        }
        static Mesh DxQuad(float w, float h)
        {
            var m = new Mesh { name = "dxQuad" };
            m.vertices = new[] { new Vector3(-w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2), new Vector3(w / 2, -h / 2) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; m.colors32 = new Color32[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; return m;
        }
        // casino chip, 1 unit across, axis +Y: coloured centre, rim of alternating white inserts
        static Mesh DxChipMeshOf(Color32 c)
        {
            const int N = 16; const float R = .5f, RI = .34f, HH = .09f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var col = new List<Color32>(); var tri = new List<int>();
            Color32 w = new(0xf3, 0xef, 0xe6, 255), mid = Color32.Lerp(c, Color.white, .18f);
            void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 nn, Color32 cc)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c2); v.Add(d); for (int k = 0; k < 4; k++) { n.Add(nn); col.Add(cc); }
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            for (int i = 0; i < N; i++)
            {
                float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N;
                Vector3 d0 = new(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0, Mathf.Sin(a1)); Color32 seg = i % 4 < 2 ? w : c;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 up = Vector3.up * (HH * s), nn = Vector3.up * s;
                    Quad(up, up + d0 * RI, up + d1 * RI, up, nn, mid); Quad(up + d0 * RI, up + d0 * R, up + d1 * R, up + d1 * RI, nn, seg);
                }
                Quad(d0 * R - Vector3.up * HH, d0 * R + Vector3.up * HH, d1 * R + Vector3.up * HH, d1 * R - Vector3.up * HH, (d0 + d1).normalized, seg);
            }
            var m = new Mesh { name = "dxChip" }; m.SetVertices(v); m.SetNormals(n); m.SetColors(col); m.SetTriangles(tri, 0); return m;
        }

        // ---------- spawn ----------
        void DxSpawn(ref DxP p, Vector3 at, float sp, float up, float life, float scale, bool slow)
        {
            float a = Random.value * 6.2832f, h = Random.Range(.3f, 1f) * sp; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            p.v = dir * h + Vector3.up * (up * Random.Range(.65f, 1.2f)); p.ax = Random.onUnitSphere; p.spin = Random.Range(500f, 1100f);
            p.t = 0; p.life = life * Random.Range(.8f, 1.15f); p.s = scale; p.hits = 0; p.on = true; p.slow = slow;
            p.tf.SetPositionAndRotation(at + dir * .12f, Random.rotation); p.tf.localScale = Vector3.one * scale; p.r.enabled = true;
        }
        void DxDeathBurst()
        {
            var at = new Vector3(px / 40f, .8f, -py / 40f); int k = 0;
            foreach (var c in cards) { if (c.suit == "X") continue; ref var p = ref dxCard[dxCardN++ % DX_CARDS]; p.r.sharedMaterial = DxFace(CardTex(c.suit, c.rank)); DxSpawn(ref p, at, 4.2f, 8.5f, 1e9f, .42f, true); k++; } // the hand itself
            for (; k < 14; k++) { ref var p = ref dxCard[dxCardN++ % DX_CARDS]; p.r.sharedMaterial = dxFaces[Random.Range(0, dxFaces.Length)]; DxSpawn(ref p, at, 5f, 8f, 1e9f, .36f, true); }
            int nh = Mathf.Clamp(10 + chips / 3, 10, 30);
            for (int i = 0; i < nh; i++) { ref var p = ref dxChip[dxChipN++ % DX_CHIPS]; p.mf.sharedMesh = dxChipMesh[Random.Range(0, 4)]; DxSpawn(ref p, at, 5.5f, 7.5f, 1e9f, .3f, true); }
            DxGlowAt(at, 9f, new Color(1, .25f, .3f), .7f, 2); DxGlowAt(at, 5f, new Color(1, .6f, .6f), .35f, 0); Quake(8, .12f);
        }
        void DxGlowAt(Vector3 at, float size, Color c, float T, int shape)
        {
            ref var g = ref dxGlow[dxGlowN++ % DX_GLOWS]; g.t = 0; g.T = T; g.size = size; g.on = true; g.r.enabled = true; g.tf.position = at;
            g.m.SetColor(DX_COLOR, c); g.m.SetFloat(DX_SHAPE, shape); g.m.SetFloat(DX_ALPHA, 0);
        }
        void DxChipFly(int gained)
        {
            DxInit(); int n = Mathf.Min(gained, 8), left = gained;
            for (int i = 0; i < n; i++)
            {
                ref var f = ref dxFly[dxFlyN++ % DX_FLY];
                if (f.on) dxPending -= f.val; // pool wrapped: the old chip counts as landed
                f.val = i == n - 1 ? left : gained / n; left -= f.val; dxPending += f.val;
                float a = Random.value * 6.2832f, h = Random.Range(1.2f, 2.6f);
                f.p = new Vector3(px / 40f, .15f, -py / 40f); f.v = new Vector3(Mathf.Cos(a) * h, Random.Range(4.6f, 6.4f), Mathf.Sin(a) * h);
                f.t = 0; f.ph = 0; f.spin = Random.Range(500f, 900f); f.on = true; f.r.enabled = true; f.tf.rotation = Random.rotation;
            }
        }

        // ---------- per frame (called by the DeathFx component in LateUpdate, after Step / Draw / SyncBillboards) ----------
        internal void DxLate()
        {
            if (!cam3) return;
            float udt = Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, .05f), dt = Mathf.Min(Time.deltaTime, 1 / 30f);
            // chip income
            if (state == "play") { int d = chips - dxChipsPrev; if (d > 0) { if (modal == null && hp > 0) DxChipFly(d); else dxBump = 1; } } else dxPending = 0;
            dxChipsPrev = chips;
            DxDeathStep(udt);
            if (dxCard == null) return;
            DxStepP(dxCard, dt, udt, .025f, Vector3.forward); DxStepP(dxChip, dt, udt, .03f, Vector3.up);
            DxStepFly(udt);
            for (int i = 0; i < DX_GLOWS; i++)
            {
                ref var g = ref dxGlow[i]; if (!g.on) continue; g.t += udt; float k = g.t / g.T;
                if (k >= 1) { g.on = false; g.r.enabled = false; continue; }
                g.tf.rotation = cam3.transform.rotation; g.tf.localScale = Vector3.one * (g.size * (.35f + .65f * (1 - (1 - k) * (1 - k))));
                g.m.SetFloat(DX_ALPHA, (1 - k) * (1 - k)); g.m.SetFloat(DX_SPIN, g.t * 1.5f);
            }
            dxBump = Mathf.Max(0, dxBump - udt * 4.5f);
            dxHudGlowM.SetFloat(DX_ALPHA, dxBump * .9f); dxHudGlow.localScale = Vector3.one * (26 + 34 * (1 - dxBump));
        }
        void DxStepP(DxP[] a, float dt, float udt, float rest, Vector3 flat)
        {
            float x0 = L / 40f, x1 = R / 40f, z0 = -B / 40f, z1 = -T / 40f;
            for (int i = 0; i < a.Length; i++)
            {
                ref var p = ref a[i]; if (!p.on) continue;
                float d = p.slow ? udt * .6f : dt; p.t += d;
                if (p.t >= p.life) { p.on = false; p.r.enabled = false; continue; }
                var pos = p.tf.position;
                if (p.hits < 3)
                {
                    p.v.y -= DX_G * d; pos += p.v * d;
                    if (pos.x < x0 || pos.x > x1) { p.v.x *= -.5f; pos.x = Mathf.Clamp(pos.x, x0, x1); }
                    if (pos.z < z0 || pos.z > z1) { p.v.z *= -.5f; pos.z = Mathf.Clamp(pos.z, z0, z1); }
                    p.tf.rotation = Quaternion.AngleAxis(p.spin * d, p.ax) * p.tf.rotation;
                    if (pos.y < rest && p.v.y < 0)
                    {
                        pos.y = rest; p.hits++;
                        if (p.hits >= 3 || p.v.y > -2.4f) { p.hits = 3; var nw = p.tf.rotation * flat; p.q = Quaternion.FromToRotation(nw, nw.y >= 0 ? Vector3.up : Vector3.down) * p.tf.rotation; } // settle: lie flat on the nearer side
                        else { p.v.y *= -.45f; p.v.x *= .6f; p.v.z *= .6f; p.spin *= .55f; }
                    }
                }
                else { pos.y = rest; p.tf.rotation = Quaternion.Slerp(p.tf.rotation, p.q, 1 - Mathf.Exp(-d * 20)); }
                p.tf.position = pos; p.tf.localScale = Vector3.one * (p.s * Mathf.Clamp01((p.life - p.t) / .25f));
            }
        }
        void DxStepFly(float udt)
        {
            // the HUD chip icon as a point 8 units in front of the 3D camera (both cameras share one viewport rect)
            const float D = 8; var sp = cam2.WorldToScreenPoint(new Vector3(DX_HUD.x, -DX_HUD.y, 0));
            var target = cam3.ScreenToWorldPoint(new Vector3(sp.x, sp.y, D)); float ts = 18f / H * 2 * D * Mathf.Tan(cam3.fieldOfView * .5f * Mathf.Deg2Rad);
            var face = Quaternion.FromToRotation(Vector3.up, -cam3.transform.forward);
            for (int i = 0; i < DX_FLY; i++)
            {
                ref var f = ref dxFly[i]; if (!f.on) continue; f.t += udt; float s = .36f;
                if (f.ph < 2)
                {
                    f.v.y -= 30 * udt; f.p += f.v * udt; f.tf.rotation = Quaternion.AngleAxis(f.spin * udt, Vector3.right) * f.tf.rotation;
                    if (f.p.y < .04f && f.v.y < 0) { f.p.y = .04f; f.ph = 1; f.v = new Vector3(f.v.x * .4f, 3.6f, f.v.z * .4f); } // the one bounce
                    else if (f.ph == 1 && f.v.y <= .4f) { f.ph = 2; f.t = 0; f.from = f.p; }
                }
                else
                {
                    float k = f.t / .3f; if (k >= 1) { f.on = false; f.r.enabled = false; dxPending -= f.val; dxBump = 1; continue; }
                    float e = k * k; f.p = Vector3.Lerp(f.from, target, e); s = Mathf.Lerp(s, ts, e); f.tf.rotation = Quaternion.Slerp(f.tf.rotation, face, e);
                }
                f.tf.position = f.p; f.tf.localScale = Vector3.one * s;
            }
        }
        void DxDeathStep(float udt)
        {
            if (state == "play" && hp <= 0 && dxDieT < 0 && !dxHold) DxDie(null); // not wired into Hurt: play anyway
            if (dxDieT >= 0)
            {
                dxDieT += udt; px = dxPx; py = dxPy; cd = rcd = inv = 1; // pinned to the spot: no walking, throwing or rolling in the slow motion
                if (!dxBurst && dxDieT >= DX_HIT) { dxBurst = true; Time.timeScale = .25f; DxDeathBurst(); }
                if (dxDieT >= DX_DIE_T) { dxDieT = -1; dxHold = true; Time.timeScale = 1; var d = dxDone; dxDone = null; d?.Invoke(); }
            }
            else if (dxHold && !(state == "dead" || (state == "play" && hp <= 0))) { DxReset(); return; } // new run
            else if (!dxHold) return;
            float t = dxDieT >= 0 ? dxDieT : DX_DIE_T, s = Mathf.SmoothStep(0, 1, (t - DX_HIT) / .9f);
            if (dxPost)
            {
                dxPost.saturation = Mathf.Lerp(dxSat0, .12f, s); dxPost.contrast = Mathf.Lerp(dxCon0, 1.22f, s);
                dxPost.vignette = Mathf.Lerp(dxVig0, 1.05f, s) + .35f * Mathf.Sin(t * 11) * Mathf.Exp(-t * 2.2f); // heartbeat pulse that dies out
            }
            // push in on the body: moving along the ray to the player keeps it where it is on screen
            var body = new Vector3(px / 40f, .7f, -py / 40f); cam3.transform.position += (body - cam3.transform.position) * (.3f * Mathf.SmoothStep(0, 1, t / 1.1f));
            if (kk)
            {
                bool show = t >= DX_HIT || Mathf.FloorToInt(t * 50) % 2 == 0; foreach (var r in kkR) r.enabled = show; // hit flicker, then always visible (the i-frame blink would freeze)
                kk.transform.rotation = dxRot; // the corpse does not turn with the mouse
                dxClip ??= kkAnim ? kkAnim["Death_A"] : null;
                if (dxClip != null)
                {
                    dxClip.layer = 2; dxClip.wrapMode = WrapMode.ClampForever; dxClip.speed = 0; dxClip.enabled = true; dxClip.weight = 1;
                    dxClip.time = Mathf.Clamp01((t - DX_HIT) / 1.15f) * dxClip.length; kkAnim.Sample();
                }
                else { float k = Mathf.Clamp01((t - DX_HIT) / .6f); kk.transform.rotation = dxRot * Quaternion.Euler(-88 * (1 - (1 - k) * (1 - k)), 0, 0); } // no clip: fall on the back
            }
            else if (bill.TryGetValue("player", out var pr2))
            { // pixel-sprite player: tip over
                float k = Mathf.Clamp01((t - DX_HIT) / .5f); pr2.gameObject.SetActive(true);
                pr2.transform.rotation = cam3.transform.rotation * Quaternion.Euler(0, 0, 90 * k * k); pr2.color = Color.Lerp(Color.white, new Color(.6f, .6f, .6f), s);
            }
        }
        void DxReset()
        {
            dxHold = false; Time.timeScale = 1;
            if (dxPost) { dxPost.saturation = dxSat0; dxPost.vignette = dxVig0; dxPost.contrast = dxCon0; }
            if (dxClip != null) { dxClip.enabled = false; dxClip.weight = 0; }
            if (dxCard != null) { for (int i = 0; i < DX_CARDS; i++) { dxCard[i].on = false; dxCard[i].r.enabled = false; } for (int i = 0; i < DX_CHIPS; i++) { dxChip[i].on = false; dxChip[i].r.enabled = false; } }
        }

        // ---------- -deathshot helpers ----------
        internal bool DxTestBusy => modal != null;
        internal void DxTestRun() { NewRun(); msg = null; }
        internal void DxTestSpawn()
        {
            god = true; en.Clear(); eb.Clear(); items.Clear(); en.Add(mkE("slime", px + 110, py - 20)); en.Add(mkE("bat", px - 120, py - 10, true)); en.Add(mkE("dice", px + 40, py + 70));
            en.Add(new Ent { k = "boss", bi = 0, name = "test", x = px, y = py - 150, r = 40, hp = 1e6f, mhp = 1e6f, t = 99, pat = new[] { "deal" }, boss = true, face = 3, tx = px, ty = py - 150 });
            foreach (var e in en) e.spawn = 0;
        }
        internal bool DxTestKill() { if (en.Count == 0) return false; KillE(en[0]); return true; }
        internal void DxTestChips(bool lump) { en.Clear(); eb.Clear(); if (lump) { chips += 30; return; } for (int i = 0; i < 6; i++) items.Add(new Item { k = "chip", x = px + rnd(-80, 80), y = py + rnd(-70, 70) }); }
        internal void DxTestDie() { god = false; en.Clear(); eb.Clear(); hz.Clear(); hp = 1; soul = 0; inv = 0; roll = 0; chips = Mathf.Max(chips, 40); Hurt(); }
    }

    /// <summary>Drives CardDungeon.DxLate after the game's own Update, and hosts the -deathshot test.</summary>
    public class DeathFx : MonoBehaviour
    {
        CardDungeon g;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var fx = new GameObject("DeathFxDriver").AddComponent<DeathFx>();
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-deathshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            fx.StartCoroutine(fx.Shot(a[i + 1], i + 2 < a.Length && a[i + 2] is "kill" or "chip" or "die" ? a[i + 2] : "all"));
        }
        void LateUpdate() { if (!g) g = FindFirstObjectByType<CardDungeon>(); if (g) g.DxLate(); }

        int n, f; string pre;
        System.Collections.IEnumerator Run(float sec)
        {
            for (int k = 0; k < sec * 30; k++) { if (f++ % 2 == 0) ScreenCapture.CaptureScreenshot(pre + "_" + (n++).ToString("000") + ".png"); yield return null; }
        }
        System.Collections.IEnumerator Shot(string prefix, string what)
        {
            pre = prefix; yield return new WaitForSeconds(1); g = FindFirstObjectByType<CardDungeon>(); g.DxTestRun();
            for (float w = 0; g.DxTestBusy && w < 14; w += .1f) yield return new WaitForSeconds(.1f); // the debt contract plays at run start
            yield return new WaitForSeconds(1.2f); Time.captureFramerate = 30;
            if (what is "all" or "kill") { g.DxTestSpawn(); yield return Run(.4f); while (g.DxTestKill()) yield return Run(.7f); yield return Run(1.6f); }
            if (what is "all" or "chip") { g.DxTestChips(false); yield return Run(2f); g.DxTestChips(true); yield return Run(1.6f); }
            if (what is "all" or "die") { g.DxTestDie(); yield return Run(4.5f); }
            Application.Quit();
        }
    }
}
