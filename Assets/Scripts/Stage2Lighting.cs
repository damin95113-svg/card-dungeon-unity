// Stage 2 (floor 2) side-light mockup: low raking key light from a side wall, window cookie on the felt, additive light sheets (god rays).
// Wiring: one call `Stage2Light();` as the last line of CardDungeon.Sync3D(). Toggle: CardDungeon.S2Light (0 = old look, 1..3 = variants).
// Test: CardDungeon.exe -s2shot <prefix>  -> <prefix>_lit1/litbig/plain/start.png on floor 2, then quits.
// Only plain fight rooms picked by S2Lit (S2Chance %) get it; every other floor-2 room keeps the normal look.
using System.Linq;
using UnityEngine;

namespace CardDungeon
{
    public partial class CardDungeon
    {
        public static int S2Light = 2; // user pick (2026-12-10): B moonlight wall cracks
        public static int S2Chance = 40; // % of plain fight rooms on floor 2 that get the side light (user: only some normal rooms)
        bool S2Lit(Room r) => r.type == "fight" && r.theme == null && new System.Random(r.x * 1000 + r.y * 31 + r.d * 7919).Next(100) < S2Chance; // fixed per room, so revisits look the same
        static readonly Color KEY_COL0 = new Color(1, .886f, .69f);
        const float S2_H0 = 4.5f; // virtual clerestory height (units): the side wall is low, so the openings sit above it and the shafts get long enough to cross the felt
        struct S2V { public Color key, sky, eq, gnd, shaft; public float keyI, elev, cell; public bool east; public int win; public float ww, wy0, wy1; public int cols, rows; }
        // win: openings per cell row; ww: opening width (units); wy0..wy1: opening bottom/top as a fraction of S2_H0; cols/rows: panes in the cookie
        static readonly S2V[] S2VARS =
        {
            default,
            new S2V { key = new Color(1, .62f, .32f), keyI = 1.5f, elev = 22, cell = .45f, sky = new Color(.45f, .55f, .9f) * .3f, eq = new Color(.35f, .36f, .48f) * .2f, gnd = new Color(.1f, .08f, .07f), shaft = new Color(1, .55f, .25f) * .45f, win = 2, ww = 2.6f, wy0 = .35f, wy1 = .9f, cols = 2, rows = 3 }, // 노을 창문
            new S2V { key = new Color(.55f, .72f, 1), keyI = 1.4f, elev = 30, cell = .85f, sky = new Color(.5f, .45f, .4f) * .22f, eq = new Color(.3f, .27f, .25f) * .16f, gnd = new Color(.06f, .05f, .05f), shaft = new Color(.4f, .58f, 1) * .5f, east = true, win = 3, ww = .5f, wy0 = .05f, wy1 = .95f, cols = 1, rows = 1 }, // 달빛 벽 틈
            new S2V { key = new Color(1, .86f, .62f), keyI = 1.45f, elev = 36, cell = .2f, sky = new Color(.35f, .4f, .55f) * .18f, eq = new Color(.25f, .24f, .26f) * .12f, gnd = new Color(.04f, .04f, .04f), shaft = new Color(1, .78f, .5f) * .6f, win = 1, ww = 4.5f, wy0 = .4f, wy1 = .95f, cols = 3, rows = 2 }, // 한 줄기 스포트
        };
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> s2Cookies = new();
        static Material s2Mat;

        void Stage2Light()
        {
            key.cookie = null; key.color = KEY_COL0; key.shadowStrength = .55f;
            if (floorN != 2 || S2Light <= 0 || S2Light >= S2VARS.Length || hidden || !room.g3 || !S2Lit(room)) return;
            var v = S2VARS[S2Light];
            var c = room.g3.transform.position; float wu = room.w * CW / 40f, du = room.h * CH / 40f;
            var mr = room.g3.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // walls don't block the side light: it "comes through the windows"; props, sprites and enemies still cast long shadows

            // key: low raking light from the side wall (no cookie: a cookied directional leaves the UTS3 base pass unlit, walls and toon props went black)
            float e = v.elev * Mathf.Deg2Rad, sx = v.east ? -1 : 1; int n = room.h * v.win; float size = du / n;
            var d = new Vector3(sx * Mathf.Cos(e), -Mathf.Sin(e), 0);
            float x0 = c.x - sx * (wu / 2 - .15f), y0 = S2_H0 * v.wy0, y1 = S2_H0 * v.wy1;
            key.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            key.color = v.key; key.intensity = v.keyI * .45f; key.shadowStrength = .85f;
            // one cookied spot per opening, set back along the beam so its square cone frames the opening: the window-pane patch on the felt, with soft shadows
            float side = Mathf.Max(v.ww, (y1 - y0) * Mathf.Cos(e)) / .9f, back = 8;
            float fw = v.ww / side, fh = (y1 - y0) * Mathf.Cos(e) / side;
            var ck = S2Light + "_" + fw.ToString("F2") + "_" + fh.ToString("F2");
            if (!s2Cookies.TryGetValue(ck, out var tex)) s2Cookies[ck] = tex = S2Cookie(v, fw, fh);
            for (int i = 0; i < n; i++)
            {
                var sp = new GameObject("S2Spot").AddComponent<Light>(); sp.transform.SetParent(room.g3.transform, true);
                sp.type = LightType.Spot; sp.cookie = tex; sp.color = v.key; sp.shadows = LightShadows.Soft; sp.shadowStrength = .9f; sp.shadowBias = .03f;
                sp.spotAngle = 2 * Mathf.Atan(side / 2 / back) * Mathf.Rad2Deg * 1.42f; // cookie fills the square inscribing the cone
                var o = new Vector3(x0, (y0 + y1) / 2, c.z + du / 2 - (i + .5f) * size);
                sp.transform.SetPositionAndRotation(o - d * back, Quaternion.LookRotation(d, Vector3.up));
                sp.range = (back + (y0 + y1) / 2 / Mathf.Sin(e)) * 4; sp.intensity = v.keyI * 4.5f; // Built-in spot falloff is steep: long range keeps the far patch bright
            }
            RenderSettings.ambientSkyColor = v.sky; RenderSettings.ambientEquatorColor = v.eq; RenderSettings.ambientGroundColor = v.gnd; DynamicGI.UpdateEnvironment();
            foreach (var l in room.g3.GetComponentsInChildren<Light>(true)) if (l.name == "CellLight") l.intensity *= v.cell;

            // light sheets from the openings down to the floor
            if (!s2Mat) s2Mat = new Material(Shader.Find("CardDungeon/S2Shaft"));
            var m = new Material(s2Mat) { color = v.shaft };
            for (int i = 0; i < n; i++)
            {
                float z = c.z + du / 2 - (i + .5f) * size;
                foreach (float y in new[] { y1, y0 }) // top and bottom edge of the opening, each swept to the floor
                {
                    var f = d * (y / Mathf.Sin(e));
                    S2Quad("S2Shaft", m, new Vector3(x0, y, z - v.ww / 2), new Vector3(x0, y, z + v.ww / 2), new Vector3(x0, y, z + v.ww / 2) + f, new Vector3(x0, y, z - v.ww / 2) + f);
                }
            }
        }
        // quad a-b (window edge, uv.y 0) to c-d (floor end, uv.y 1); child of the room so it dies with it
        void S2Quad(string name, Material m, Vector3 a, Vector3 b, Vector3 c2, Vector3 d)
        {
            var go = new GameObject(name); go.transform.SetParent(room.g3.transform, true);
            var mesh = new Mesh(); mesh.SetVertices(new[] { a, b, c2, d }.Select(p => go.transform.InverseTransformPoint(p)).ToArray());
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        // one window per tile: soft panes split by mullions, black outside (spot cookie)
        static Texture2D S2Cookie(S2V v, float fwid, float fhgt)
        {
            const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N - .5f, w = (y + .5f) / N - .5f; // centred
                    float inX = Mathf.Clamp01((fwid / 2 - Mathf.Abs(u)) * 40), inY = Mathf.Clamp01((fhgt / 2 - Mathf.Abs(w)) * 40);
                    float pu = (u / fwid + .5f) * v.cols, pw = (w / fhgt + .5f) * v.rows; // pane coords
                    float mu = v.cols > 1 ? Mathf.Clamp01(Mathf.Abs(pu - Mathf.Round(pu)) * 14) : 1, mw = v.rows > 1 ? Mathf.Clamp01(Mathf.Abs(pw - Mathf.Round(pw)) * 14) : 1;
                    float a = Mathf.Lerp(0, 1, inX * inY * Mathf.Lerp(.25f, 1, Mathf.Min(mu, mw)));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(true); return t;
        }

        // ---------- test: -s2shot <prefix> ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void S2ShotBoot()
        {
            var args = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(args, "-s2shot"); if (i < 0 || i + 1 >= args.Length) return;
            new GameObject("S2ShotBoot").AddComponent<S2Boot>().pre = args[i + 1];
        }
        class S2Boot : MonoBehaviour
        {
            public string pre;
            System.Collections.IEnumerator Start() { CardDungeon g = null; while (!(g = FindFirstObjectByType<CardDungeon>())) yield return null; g.StartCoroutine(g.S2Shot(pre)); }
        }
        System.Collections.IEnumerator S2Shot(string pre)
        {
            yield return new WaitForSeconds(.5f); NewRun(); msg = null; yield return new WaitForSeconds(.5f);
            for (float w = 0; modal == "debt" && w < 12; w += .1f) yield return new WaitForSeconds(.1f); modal = null;
            god = true; floorN = 2; NewFloor(); msg = null; yield return new WaitForSeconds(1.5f);
            Debug.Log("s2shot lit rooms: " + map.list.Count(S2Lit) + " of " + map.list.Count(r => r.type == "fight" && r.theme == null) + " plain fight rooms");
            var picks = new (string, Room)[] { ("lit1", map.list.FirstOrDefault(r => S2Lit(r) && r.w * r.h == 1)), ("litbig", map.list.FirstOrDefault(r => S2Lit(r) && r.w * r.h > 1)), ("plain", map.list.FirstOrDefault(r => r.type == "fight" && !S2Lit(r))), ("start", map.start) };
            foreach (var (tag, r) in picks)
            {
                if (r == null) continue;
                Enter(r, null); yield return new WaitForSeconds(.8f); msg = null; yield return null;
                ScreenCapture.CaptureScreenshot(pre + "_" + tag + ".png"); yield return null;
            }
            yield return new WaitForSeconds(.5f); Application.Quit();
        }
    }
}
