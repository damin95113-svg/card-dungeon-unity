// Thrown cards as real 3D cards (user 2026-12-10: "던지는 카드 3D로, 최적화 가볍게 / 사거리 끝에 자연스럽게 사라지게").
// Every flying card is one quad in a single dynamic mesh (one draw call + one shadow draw per light, no GameObject per card).
// The card spins flat like a thrown playing card (yaw = Card.rot), banks and wobbles, hovers a little above the floor on a
// shallow arc and casts a real shadow. A pooled TrailRenderer per card keeps the ribbon tail of CardTrail at card height.
// At the end of its range the card does not pop: Expire() keeps a visual-only ghost that slows, tumbles over onto its back,
// sinks, shrinks and fades in DUR seconds, with a small dust puff where it lands. Game logic is untouched.
// Use (Projectiles.cs): ThrownCard3D.Touch(b) every frame for each flying non-orb card (instead of FlatCard + CardTrail.Touch);
// ThrownCard3D.Expire(b) for cards whose life ran out (life < 0; hits and returns set life = 0 exactly); Clear() on room change.
// Test: CardDungeon.exe -cardshot <prefix> starts a run, throws cards in several directions and saves 15 fps PNGs.
using UnityEngine;
namespace CardDungeon
{
    [DefaultExecutionOrder(1000)] // LateUpdate after the game has touched this frame's cards
    public class ThrownCard3D : MonoBehaviour
    {
        const int MAX = 96, TRAILS = 64; const float DUR = .28f, SPIN = 18; // ghost length (s), yaw speed of Projectiles (rad/s)
        struct Ghost { public Vector3 p, v, dir; public float yaw, wob, h0, t, w, h, a; public bool red, puffed; public int trail; }
        struct Tail { public TrailRenderer r; public object owner; public int frame; public float freeAt; }

        static ThrownCard3D inst;
        Mesh mesh; ParticleSystem puff; string skin; Material mat;
        readonly Vector3[] vs = new Vector3[MAX * 4], ns = new Vector3[MAX * 4]; readonly Color32[] cs = new Color32[MAX * 4];
        readonly Ghost[] ghosts = new Ghost[MAX]; readonly Tail[] tails = new Tail[TRAILS];
        int n, used, nGhost, nTail;

        static ThrownCard3D I()
        {
            if (inst) return inst;
            inst = new GameObject("ThrownCards3D").AddComponent<ThrownCard3D>(); inst.Build(); return inst;
        }
        void Build()
        {
            mesh = new Mesh { name = "thrown cards" }; mesh.MarkDynamic();
            var uv = new Vector2[MAX * 4]; var tri = new int[MAX * 6];
            for (int i = 0; i < MAX; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(0, 1);
                int v = i * 4, t = i * 6; tri[t] = v; tri[t + 1] = v + 2; tri[t + 2] = v + 1; tri[t + 3] = v; tri[t + 4] = v + 3; tri[t + 5] = v + 2;
            }
            mesh.vertices = vs; mesh.normals = ns; mesh.colors32 = cs; mesh.uv = uv; mesh.triangles = tri;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat = new Material(Resources.Load<Shader>("ThrownCard3D/Card"));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = false;

            var pg = new GameObject("puff"); pg.transform.SetParent(transform, false); puff = pg.AddComponent<ParticleSystem>();
            puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = puff.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300; m.startSpeed = 0; m.gravityModifier = 0;
            var em = puff.emission; em.enabled = false; var sh = puff.shape; sh.enabled = false;
            var sz = puff.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 1.5f)));
            var col = puff.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = gr;
            var lv = puff.limitVelocityOverLifetime; lv.enabled = true; lv.drag = 7; lv.multiplyDragByParticleSize = false;
            var pr = pg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = new Material(Resources.Load<Shader>("ThrownCard3D/Puff"));
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
            puff.Play();
        }

        static Vector3 W(float x, float y, float h) => new Vector3(x / 40f, h, -y / 40f); // game px -> floor, h world units up
        static Vector3 Dir(Card b) { var d = new Vector3(b.vx, 0, -b.vy); return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward; }
        // flat spin about up, banked about the flight line, nose bobbing; wob is driven by Card.rot so it freezes with the game
        static Quaternion Pose(Vector3 dir, float yaw, float wob) =>
            Quaternion.AngleAxis(16 + 7 * Mathf.Sin(wob * .5f), dir) * Quaternion.AngleAxis(6 * Mathf.Cos(wob * .63f), Vector3.Cross(Vector3.up, dir)) * Quaternion.AngleAxis(-yaw * Mathf.Rad2Deg, Vector3.up);
        static float Lift(Card b) => .2f + .1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(b.ml > 0 ? 1 - b.life / b.ml : 0)); // shallow arc over the range

        void Quad(Vector3 c, Quaternion q, float w, float h, bool red, float a)
        {
            if (n >= MAX) return;
            Vector3 r = q * new Vector3(w * .5f, 0, 0), f = q * new Vector3(0, 0, h * .5f), nn = q * Vector3.up; int i = n++ * 4;
            vs[i] = c - r - f; vs[i + 1] = c + r - f; vs[i + 2] = c + r + f; vs[i + 3] = c - r + f;
            var col = new Color32(red ? (byte)255 : (byte)0, 0, 0, (byte)(Mathf.Clamp01(a) * 255));
            for (int k = 0; k < 4; k++) { ns[i + k] = nn; cs[i + k] = col; }
        }

        int TailFor(object owner, Vector3 p)
        {
            for (int i = 0; i < nTail; i++) if (tails[i].owner == owner) return i;
            int s = -1;
            for (int i = 0; i < nTail; i++) if (tails[i].owner == null && Time.time >= tails[i].freeAt) { s = i; break; }
            if (s < 0)
            {
                if (nTail >= TRAILS) return -1;
                s = nTail++; var g = new GameObject("tail"); g.transform.SetParent(transform, false); // warm-up only: slots are reused
                var tr = g.AddComponent<TrailRenderer>(); tr.sharedMaterial = TrailMat(); tr.minVertexDistance = .03f; tr.numCapVertices = 3; tr.time = .12f;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
                tr.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.35f, .55f), new Keyframe(1, 0)); // same shape as CardTrail
                tails[s].r = tr;
            }
            ref var t = ref tails[s]; t.owner = owner; t.r.transform.position = p; t.r.Clear(); t.r.emitting = true; return s;
        }
        static Material trailMat;
        static Material TrailMat() => trailMat ? trailMat : trailMat = new Material(Resources.Load<Shader>("PackFx/Trail"));
        void MoveTail(int s, Vector3 p, bool red, float width, float a)
        {
            if (s < 0) return; ref var t = ref tails[s]; t.frame = Time.frameCount; t.r.transform.position = p; t.r.widthMultiplier = width;
            Color c = red ? new Color(1f, .45f, .5f) : new Color(.85f, .92f, 1f); t.r.startColor = new Color(c.r, c.g, c.b, .9f * a); t.r.endColor = new Color(c.r, c.g, c.b, 0);
        }
        void FreeTail(int s) { if (s < 0) return; ref var t = ref tails[s]; t.owner = null; t.r.emitting = false; t.freeAt = Time.time + t.r.time + .05f; }

        void CheckSkin()
        {
            if (skin == CardDungeon.CardSkin) return; skin = CardDungeon.CardSkin;
            mat.SetTexture("_FrontS", Resources.Load<Texture2D>($"Cards/{skin}/S14")); mat.SetTexture("_FrontH", Resources.Load<Texture2D>($"Cards/{skin}/H14")); mat.SetTexture("_Back", Resources.Load<Texture2D>($"Cards/{skin}/back"));
        }

        /// <summary>Draw this flying card this frame (call from the draw loop, every frame it is alive).</summary>
        public static void Touch(Card b)
        {
            var me = I(); me.CheckSkin();
            Vector3 p = W(b.x, b.y, Lift(b)), d = Dir(b);
            me.Quad(p, Pose(d, b.rot, b.rot), 13 * b.sz / 40f, 18.2f * b.sz / 40f, b.red, b.spectral ? .7f : 1);
            me.MoveTail(me.TailFor(b, p), p, b.red, 12 * b.sz / 40f, 1);
        }
        /// <summary>The card ran out of range: keep a ghost that tumbles down and fades. Cards never touched are ignored.</summary>
        public static void Expire(Card b)
        {
            if (!inst || b.orb || b.spark || b.dove || inst.nGhost >= MAX) return;
            int s = -1; for (int i = 0; i < inst.nTail; i++) if (inst.tails[i].owner == b) { s = i; break; }
            var d = Dir(b);
            inst.ghosts[inst.nGhost++] = new Ghost { p = W(b.x, b.y, 0), v = new Vector3(b.vx, 0, -b.vy) / 40f, dir = d, yaw = b.rot, wob = b.rot, h0 = Lift(b), w = 13 * b.sz / 40f, h = 18.2f * b.sz / 40f, a = b.spectral ? .7f : 1, red = b.red, trail = s };
        }
        public static void Clear()
        {
            if (!inst) return;
            for (int i = 0; i < inst.nTail; i++) { ref var t = ref inst.tails[i]; t.owner = null; t.r.emitting = false; t.r.Clear(); t.freeAt = 0; }
            inst.nGhost = 0; inst.puff.Clear();
        }

        void LateUpdate()
        {
            CheckSkin(); float dt = Mathf.Min(Time.deltaTime, 1 / 30f);
            for (int i = 0; i < nGhost; i++)
            {
                ref var g = ref ghosts[i]; g.t += dt; float u = Mathf.Clamp01(g.t / DUR), k = (1 - u) * (1 - u);
                g.p += g.v * k * dt; g.yaw += SPIN * (1 - u) * dt; // slows to a stop
                float tumble = 165 * (1 - (1 - u) * (1 - u) * (1 - u)); // flips forward over onto its back
                var c = g.p + Vector3.up * (.012f + g.h0 * (1 - u * u));
                var q = Quaternion.AngleAxis(tumble, Vector3.Cross(Vector3.up, g.dir)) * Pose(g.dir, g.yaw, g.wob);
                float sc = 1 - .3f * u, a = g.a * (u < .45f ? 1 : 1 - (u - .45f) / .55f);
                Quad(c, q, g.w * sc, g.h * sc, g.red, a);
                MoveTail(g.trail, c, g.red, g.w * 1.1f * (1 - u), 1 - u);
                if (!g.puffed && u >= .7f) { g.puffed = true; Puff(new Vector3(c.x, .04f, c.z), g.dir); }
                if (u >= 1) { FreeTail(g.trail); ghosts[i--] = ghosts[--nGhost]; }
            }
            for (int i = 0; i < nTail; i++) if (tails[i].owner != null && tails[i].frame != Time.frameCount) FreeTail(i); // card gone (hit, room change): tail runs out
            if (n == 0 && used == 0) return;
            for (int i = n * 4; i < used * 4; i++) { vs[i] = Vector3.zero; cs[i] = default; } // collapse last frame's extra quads
            mesh.vertices = vs; mesh.normals = ns; mesh.colors32 = cs; mesh.RecalculateBounds();
            used = n; n = 0;
        }
        void Puff(Vector3 p, Vector3 dir)
        {
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3 + Random.Range(-.3f, .3f), s = Random.Range(.6f, 1.2f);
                ep.position = p; ep.velocity = (new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s + dir * .5f + Vector3.up * .25f);
                ep.startSize = Random.Range(.15f, .22f); ep.startLifetime = Random.Range(.25f, .35f); ep.startColor = new Color(.95f, .92f, .85f, .8f);
                puff.Emit(ep, 1);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-cardshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            new GameObject("CardShot").AddComponent<CardShot>().pre = a[i + 1];
        }
    }

    public partial class CardDungeon
    {
        // -cardshot helpers
        internal void TcTestRun() { NewRun(); msg = null; }
        internal bool TcModal => modal != null;
        internal void TcFire(float a, float range) { aim = a; float r = st.range; st.range = range; Fire(a); st.range = r; }
    }

    // -cardshot: starts a run and throws cards in several directions (some reach full range, some hit walls), 15 fps PNGs
    class CardShot : MonoBehaviour
    {
        public string pre;
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSeconds(1); var g = FindFirstObjectByType<CardDungeon>(); g.TcTestRun();
            for (float w = 0; g.TcModal && w < 14; w += .1f) yield return new WaitForSeconds(.1f);
            yield return new WaitForSeconds(1.2f);
            int n = 0;
            Time.captureFramerate = 30; g.TcFire(0, 220); // one short throw east in close-up time: the end-of-range ghost
            for (int f = 0; f < 30; f++) { ScreenCapture.CaptureScreenshot(pre + "_a" + (n++).ToString("000") + ".png"); yield return null; }
            Time.captureFramerate = 15; n = 0;
            float[] at = { 0, -1.2f, 2.6f, -2.2f, .7f, 1.57f, 3.14f, -.4f };
            for (int f = 0; f < 30; f++)
            {
                if (f % 3 == 0 && f / 3 < at.Length) g.TcFire(at[f / 3], f / 3 % 2 == 0 ? 220 : 600); // short throws fade out mid-room, long ones hit the walls
                ScreenCapture.CaptureScreenshot(pre + "_" + (n++).ToString("000") + ".png"); yield return null;
            }
            Application.Quit();
        }
    }
}
