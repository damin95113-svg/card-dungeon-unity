// Card Dungeon — Unity port of the web prototype (stage 1).
// Ported from the prototype's index.html: same constants, floor generation, room sizes, doors,
// movement, roll and card throwing. The map (floor, walls, doors) is 3D; everything else is drawn
// in 2D on top with Canvas2D, which mimics the HTML canvas API so drawing code ports line for line.
// Stage 2 adds enemies and bosses; stage 3 adds hands, items and the special-room screens.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CardDungeon
{
    public class Obs { public string k; public float x, y, w, h; public bool nb, glow, spin, done; public int top; public float angle, speed, jack, ring; }
    public class Door { public string d; public float c; public Room to; public int tx, ty; }
    public class Room
    {
        public int x, y, w = 1, h = 1, d = -1; public string type = "fight", theme;
        public bool visited, cleared, locked, init, m;
        public bool[] bingo; public bool bingoDone; public List<int[]> bingoLines; public float bingoSw = -1; public Room par; public List<Obs> obs = new(); public List<Obs> spk = new(); public List<Item> items = new();
        public GameObject g3;
    }
    public class FloorMap { public Dictionary<(int, int), Room> g = new(); public List<Room> list = new(); public Room start; public int rev; }
    public class Card { public float x, y, vx, vy, d, life, ml, rot, sz = 1; public bool red, back, bm, spark, dove, mini, spectral, orb, orbit; /* orbit: circling orb (st.orbit), not a fired light shot */ public float h, tr, tt, hcd; public int oi; public int b, p; public HashSet<Ent> hit = new(); }
    public class Fx { public float x, y, vx, vy, t, sz = 2; public string c; public bool impact; public bool ring; public string rc; public float rr, t0; }
    public class Stats { public float rate = 2.24f /* user: base fire rate -30% (was 3.2) */, spd = 195, range = 360, shot = 430, rollCd = .8f, ifr = 1, size = 1, dmg = 5; public int spread, extra, bounce, pierce, split, boom, spectral, dove, rear, orbit, trail, reveal; public float crit, homing, knock, burn, stunP, chain, dodge, dmgMul = 1, heartP = .01f, shop = 1, chipM = 1; }

    public partial class CardDungeon : MonoBehaviour
    {
        // ---------- constants (same as the prototype) ----------
        const float W = 560f * 16 / 9, H = 560, // PC 16:9 screen; the original canvas was 800x560
            HX = (W - 800) / 2, TS = 40, DG = 34, CW = 880, CH = 600; /* user 2026-12-11: bigger rooms, 22x15 tiles (was 720x480) */
        const float TPX = (CW - 720) / 2, TPY = (CH - 480) / 2; /* obstacle templates were laid out for 18x12: centre them */
        float L = 40, T = 40, R = 760, B = 520, CXM = 400, CYM = 280;
        class FloorDef { public string n, felt, wall, line, pat; public string[] st; }
        /* hell palette (user 2026-12-11): crimson walls, dark red wood floors */ static readonly FloorDef[] FLOORS = {
            new() { n = "로비", felt = "#3a1410", wall = "#6e1414", line = "#ffffff10", pat = "dia", st = new[] { "slots", "slots", "chips", "crate", "bar", "empty" } },
            new() { n = "블랙잭 라운지", felt = "#2e1012", wall = "#5a1018", line = "#ffffff12", pat = "suit", st = new[] { "bj", "bj", "bar", "rope", "crate", "empty", "spikes" } },
            new() { n = "금고", felt = "#341612", wall = "#661a12", line = "#e8c15a22", pat = "plate", st = new[] { "vault", "vault", "chips", "crate", "empty", "spikes" } },
            new() { n = "하이롤러 룸", felt = "#3a0e10", wall = "#7a1212", line = "#e8c15a1c", pat = "dia", st = new[] { "roul", "roul", "rope", "chips", "empty", "spikes" } },
            new() { n = "펜트하우스", felt = "#220a0c", wall = "#4a0a0e", line = "#e8c15a30", pat = "gold", st = new[] { "bar", "roul", "bj", "vault", "rope", "slots" } },
        };
        static readonly Dictionary<string, (string felt, string wall, string line)> RSK = new() // hell tints per room type
        {
            ["treasure"] = ("#4a2a0c", "#8a2010", "#ffe08a38"), ["chest"] = ("#3a2a10", "#7a1a10", "#ffd16640"), ["shop"] = ("#2a1430", "#4a1a3a", "#c9a6ff22"), ["gamble"] = ("#3a3036", "#7a3a3e", "#fff6d038"),
            ["dice"] = ("#3a1a0e", "#7a1a12", "#ffb07022"), ["elite"] = ("#2e0c26", "#5a1440", "#b57cff38"), ["boss"] = ("#2a0606", "#8a0e0e", "#ff6b7428"),
            ["roulette"] = ("#3a0a20", "#6a1030", "#ff7ac838"), ["pachinko"] = ("#2a0a24", "#5a1040", "#ff3fa045"), ["wheel"] = ("#3a2408", "#7a2010", "#ffd16638"),
            ["bingo"] = ("#1e1418", "#4a1a20", "#ff8a9626"),
        };
        static readonly Dictionary<string, object> TPL = new()
        {
            ["empty"] = new object[0][],
            ["slots"] = new[] { new object[] { "slot", 2, 2, 5, 1 }, new object[] { "slot", 11, 2, 5, 1 }, new object[] { "slot", 2, 9, 5, 1 }, new object[] { "slot", 11, 9, 5, 1 } },
            ["bj"] = new[] { new object[] { "bj", 2, 2, 5, 2 }, new object[] { "bj", 11, 8, 5, 2 }, new object[] { "dealer", 12, 2, 3, 2 }, new object[] { "dealer", 3, 8, 3, 2 } },
            ["roul"] = new[] { new object[] { "roul", 2, 2, 4, 3 }, new object[] { "roul", 12, 7, 4, 3 }, new object[] { "rope", 11, 3, 5, 1 }, new object[] { "rope", 2, 8, 5, 1 } },
            ["chips"] = new[] { new object[] { "chips", 4, 3, 1, 1 }, new object[] { "chips", 13, 3, 1, 1 }, new object[] { "chips", 4, 8, 1, 1 }, new object[] { "chips", 13, 8, 1, 1 }, new object[] { "chips", 6, 2, 1, 1 }, new object[] { "chips", 11, 9, 1, 1 } },
            ["bar"] = new[] { new object[] { "bar", 2, 1, 6, 1 }, new object[] { "bar", 10, 10, 6, 1 }, new object[] { "chips", 14, 2, 1, 1 }, new object[] { "chips", 3, 9, 1, 1 } },
            ["rope"] = new[] { new object[] { "rope", 2, 4, 6, 1 }, new object[] { "rope", 10, 4, 6, 1 }, new object[] { "rope", 2, 7, 6, 1 }, new object[] { "rope", 10, 7, 6, 1 }, new object[] { "chips", 1, 4, 1, 1 }, new object[] { "chips", 16, 7, 1, 1 } },
            ["vault"] = new[] { new object[] { "vault", 1, 1, 3, 3 }, new object[] { "vault", 14, 1, 3, 3 }, new object[] { "vault", 1, 8, 3, 3 }, new object[] { "vault", 14, 8, 3, 3 } },
            ["crate"] = "rand",
            ["spikes"] = "spk",
        };
        static readonly Dictionary<string, (int, int)> DIRS = new() { ["n"] = (0, -1), ["s"] = (0, 1), ["e"] = (1, 0), ["w"] = (-1, 0) };
        static readonly string[] DIRK = { "n", "s", "e", "w" };
        static readonly (string, float)[] OPT = { ("treasure", .7f), ("shop", .7f), ("gamble", .45f), ("dice", .45f) };
        static readonly string[] LOCKT = { "treasure", "shop", "gamble", "dice" };

        // ---------- helpers like the prototype ----------
        static float rnd(float a, float b) => a + UnityEngine.Random.value * (b - a);
        static int ri(int a, int b) => UnityEngine.Random.Range(a, b + 1);
        static T pick<T>(IList<T> a) => a[Mathf.Min(a.Count - 1, Mathf.FloorToInt(UnityEngine.Random.value * a.Count))];
        static List<T> shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Mathf.Min(i, Mathf.FloorToInt(UnityEngine.Random.value * (i + 1))); (a[i], a[j]) = (a[j], a[i]); } return a; }
        static float rand => UnityEngine.Random.value;

        // ---------- state ----------
        FloorMap map; Room room; List<Door> doors = new(); List<Obs> obs = new(), spk = new();
        readonly List<Card> pb = new(); readonly List<Fx> fx = new();
        int floorN = 1; float time; bool lockRoom; bool firstFightPack; /* user change: first fight room of a run drops a basic pack */ string state = "menu";
        (string s, float t, bool big)? msg;
        float camx, camy;
        // player
        float px = 400, py = 280, pr = 12, aim; int hp = 6, soul, chips, keys = 1;
        float roll, rcd, inv, cd; Vector2 rdir = new(1, 0); Stats st = new();
        Door nearDoor; bool lockMsg;
        // transition
        class Tr { public string d; public Door o; public float t, T1 = .17f, T2 = .22f; public bool sw; }
        Tr tr;

        // ---------- Unity plumbing ----------
        Material billMat; Transform wLayer; Canvas2D cx, cw, hud; Camera cam3, cam2; Light key; MeshRenderer mr2; GUIStyle gs; Font font;
        // quarter view, same as the mockup: camera up and to the south of the look point
        static readonly Vector3 CAM_OFF = new(0, 13.2f, -19.2f); /* user 2026-12-11: pitch lowered ~20 deg (54.6 -> 34.5), same distance */ const float LOOK_DZ = .6f; bool overview;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindFirstObjectByType<CardDungeon>() == null) new GameObject("CardDungeon").AddComponent<CardDungeon>(); }

        void Start()
        {
            Application.targetFrameRate = 60;
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            cam3 = new GameObject("Cam3D").AddComponent<Camera>();
            cam3.clearFlags = CameraClearFlags.SolidColor; cam3.backgroundColor = Color.black;
            { var bg = new GameObject("CamBars").AddComponent<Camera>(); bg.depth = -100; bg.cullingMask = 0; bg.clearFlags = CameraClearFlags.SolidColor; bg.backgroundColor = Color.black; } // full-screen clear: the letterbox bars outside cam3.rect kept the WebGL loading screen
            cam3.fieldOfView = 32; cam3.nearClipPlane = .1f; cam3.farClipPlane = 200;
            cam3.cullingMask = ~(1 << 5); cam3.allowHDR = true; cam3.gameObject.AddComponent<PostFx>();
            cam2 = new GameObject("Cam2D").AddComponent<Camera>();
            cam2.orthographic = true; cam2.orthographicSize = H / 2; cam2.clearFlags = CameraClearFlags.Depth; cam2.depth = 1; cam2.cullingMask = 1 << 5;
            cam2.transform.position = new Vector3(W / 2, -H / 2, -10); cam2.nearClipPlane = .1f; cam2.farClipPlane = 50;
            key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.color = new Color(1, .886f, .69f); key.intensity = .8f; // lower fill so the per-cell pools and prop glows read as light contrast
            key.shadows = LightShadows.Soft; key.shadowStrength = .55f; key.shadowBias = .03f; // real shadows from the scene lights (user request), no painted blobs
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(1, .945f, .84f) * .42f; RenderSettings.ambientEquatorColor = new Color(.5f, .5f, .45f) * .34f; RenderSettings.ambientGroundColor = new Color(.1f, .165f, .11f) * .5f;
            DynamicGI.UpdateEnvironment(); QualitySettings.pixelLightCount = 16; QualitySettings.shadowDistance = 75; QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.VeryHigh; QualitySettings.shadowCascades = 4; QualitySettings.shadowProjection = ShadowProjection.StableFit; /* bigger room + zoomed camera put the far floor past 40 units: the shadow fade line crawled over it as the camera followed (user 2026-12-11) */
            cx = new Canvas2D();
            var go = new GameObject("Canvas2D") { layer = 5 };
            go.AddComponent<MeshFilter>().sharedMesh = cx.mesh;
            mr2 = go.AddComponent<MeshRenderer>(); mr2.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            hud = cx;
            // world layer: characters, cards, obstacles, effects are drawn in game px and laid on the floor (x, y) -> (x/40, 0.01, -y/40)
            cw = new Canvas2D();
            var wgo = new GameObject("WorldLayer");
            wgo.AddComponent<MeshFilter>().sharedMesh = cw.mesh;
            var wmr = wgo.AddComponent<MeshRenderer>(); billMat = new Material(Shader.Find("CardDungeon/Billboard")); wmr.sharedMaterials = new[] { new Material(Shader.Find("Sprites/Default")), billMat }; wLayer = wgo.transform;
            wmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; wmr.receiveShadows = false; // standing canvas bodies cast through the Billboard shadow pass; flat floor drawings (Sprites/Default) have none
            wgo.transform.SetPositionAndRotation(new Vector3(0, .01f, 0), Quaternion.Euler(90, 0, 0)); wgo.transform.localScale = Vector3.one / 40f;
            font = Resources.Load<Font>("Fonts/NotoSansKR-Regular"); // bundled: WebGL has no OS fonts, so Malgun Gothic broke Korean there
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Segoe UI Symbol", "Arial" }, 16);
            Canvas2D.Measure = (t, px2, b) => { var g = Style(px2, b, t); return g.CalcSize(new GUIContent(t)).x; };
            var args = Environment.GetCommandLineArgs(); int ai = Array.IndexOf(args, "-autoshot");
            if (ai >= 0 && ai + 1 < args.Length) StartCoroutine(AutoShot(args[ai + 1]));
            int ki = Array.IndexOf(args, "-kkshot"); if (ki >= 0 && ki + 1 < args.Length) StartCoroutine(KKShot(args[ki + 1]));
        }
        // test helper: -autoshot <prefix> saves screenshots of the start room and of a big room, then quits
        System.Collections.IEnumerator AutoShot(string pre)
        {
            yield return new WaitForSeconds(.5f); ScreenCapture.CaptureScreenshot(pre + "_menu.png"); yield return null; NewRun(); msg = null; yield return new WaitForSeconds(1.2f); ScreenCapture.CaptureScreenshot(pre + "_debt.png"); for (float w = 0; modal == "debt" && w < 12; w += .1f) yield return new WaitForSeconds(.1f); if (modal == "debt") modal = null;
            yield return new WaitForSeconds(1f); ScreenCapture.CaptureScreenshot(pre + "_start.png"); yield return null; { float oy = py; py = 40 + 70; yield return new WaitForSeconds(.6f); ScreenCapture.CaptureScreenshot(pre + "_top.png"); yield return null; py = oy; yield return new WaitForSeconds(.3f); } /* floor flicker check at the top of the room */ overview = true; yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_start_all.png"); yield return null; overview = false;
            { /* hell set: closed north door check */ var keep = room; foreach (var q in map.list.ToList()) { Enter(q, null, int.MinValue, int.MinValue); if (doors.Any(d => d.d == "n")) break; } en.Clear(); var dm = mkE("slime", R - 60, B - 60); dm.hp = dm.mhp = 1e6f; en.Add(dm); lockRoom = true; Sync3D(); yield return new WaitForSeconds(.6f); ScreenCapture.CaptureScreenshot(pre + "_closed.png"); yield return null; for (int i = 0; i < 5; i++) items.Add(new Item { k = "chip", x = px - 220 + i * 24, y = py + 120 + (i % 2) * 14 }); yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_blood.png"); yield return null; items.RemoveAll(it => it.k == "chip"); { var h1 = HellItem(px + 90, py - 10); h1.pt = "horn"; items.Add(h1); items.Add(new Item { k = "pack", pt = "relic", rel = new Relic { id = "halo" }, x = px - 110, y = py - 10 }); yield return new WaitForSeconds(.5f); ScreenCapture.CaptureScreenshot(pre + "_itemtag.png"); yield return null; TakeHell(h1); yield return new WaitForSeconds(.35f); ScreenCapture.CaptureScreenshot(pre + "_pickup.png"); yield return null; items.RemoveAll(it => it.pt == "relic"); } { bool g0 = god; god = true; var keepE = en.ToList(); en.Clear(); for (int i = 0; i < 4; i++) { var b = mkE("bat", px - 150 + i * 100, py - 90 + (i % 2) * 60); b.spawn = 0; en.Add(b); } yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_bats.png"); yield return null; en.Clear(); en.AddRange(keepE); god = g0; } { /* chest + 3D barrel check (2026-12-12) */ en.Clear(); lockRoom = false; TrAddTnt(px + 170, py - 40); Sync3D(); var cs = VaultChest(); cs.x = px; cs.y = py - 100; items.Add(cs); yield return new WaitForSeconds(.5f); ScreenCapture.CaptureScreenshot(pre + "_chest.png"); yield return null; ChestOpen(cs); yield return new WaitForSeconds(.22f); ScreenCapture.CaptureScreenshot(pre + "_chestopen.png"); yield return null; yield return new WaitForSeconds(.7f); ScreenCapture.CaptureScreenshot(pre + "_chestspill.png"); yield return null; items.RemoveAll(it => it.k is "chest" or "pack" or "hell" or "chip"); } en.Clear(); lockRoom = false; Enter(keep, null, int.MinValue, int.MinValue); yield return new WaitForSeconds(.3f); }
            foreach (var want in new[] { "2x2", "2x1", "1x2" })
            {
                var big = map.list.FirstOrDefault(r => r.w + "x" + r.h == want); if (big == null) continue;
                Enter(big, null); yield return new WaitForSeconds(.7f);
                var mr = room.g3.GetComponent<MeshRenderer>(); Debug.Log("DBG " + want + " bounds=" + mr.bounds + " pos=" + room.g3.transform.position + " cam=" + cam3.transform.position + " LTRB=" + L + "," + T + "," + R + "," + B + " fov=" + cam3.fieldOfView + " aspect=" + cam3.aspect); ScreenCapture.CaptureScreenshot(pre + "_" + want + ".png");
                yield return null; overview = true; yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_" + want + "_all.png"); yield return null; overview = false;
            }
            // props check: rooms with slot machines, roulette tables, chip stacks, a wheel stand
            foreach (var (tag, f) in new (string, Func<Room, bool>)[] { ("slot", r => r.obs.Any(o => o.k == "slot")), ("roul", r => r.obs.Any(o => o.k == "roul")), ("chips", r => r.obs.Any(o => o.k == "chips")), ("bigwheel", r => r.theme == "wheel"), ("gamble", r => r.type == "gamble") })
            {
                var pr = map.list.FirstOrDefault(f); if (pr == null) { for (int t = 0; t < 12 && pr == null; t++) { foreach (var q in map.list) if (q.g3) Destroy(q.g3); map = GenFloor(tag == "roul" ? 4 : floorN); pr = map.list.FirstOrDefault(f); } } if (pr == null) continue;
                Enter(pr, null); en.Clear(); yield return new WaitForSeconds(.7f); overview = true; yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_p_" + tag + ".png"); yield return null; overview = false;
            }
            // items + HUD hand check: real card art in the hand row and on a pedestal, an item pillar and a pack
            yield return new WaitForSeconds(1f); pk = null; modal = null;
            cards.Clear(); curses.Clear(); cards.Add(new Holding("S", 14)); cards.Add(new Holding("H", 13, "holo")); cards.Add(new Holding("D", 7));
            items.Add(new Item { k = "card", card = new Holding("C", 12), x = px - 110, y = py - 40 });
            items.Add(new Item { k = "pack", pt = "item", x = px, y = py - 90 });
            items.Add(new Item { k = "pack", x = px + 110, y = py - 40, price = 5 });
            yield return new WaitForSeconds(.6f); ScreenCapture.CaptureScreenshot(pre + "_items.png");
            // enemy lineup: every pixel sprite once (bodies replaced, tells stay on the floor)
            items.Clear(); en.Clear(); int qi = 0;
            foreach (var k in new[] { "bat", "slime", "dice", "archer", "spear", "ball", "stack", "turret", "vault", "mage", "dart", "wisp", "sniper", "rabbit", "hat" })
            { en.Add(new Ent { k = k, x = px - 330 + (qi % 8) * 95, y = py - 150 + (qi / 8) * 90, r = 13, hp = 1, mhp = 1, t = 99 }); qi++; }
            for (int b = 0; b < 5; b++) en.Add(new Ent { k = "boss", boss = true, bi = b, x = px - 320 + b * 160, y = py + 150, r = 30, hp = 1, mhp = 1, t = 99, tele = 0 });
            yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_enemies.png");
            // card pickup pop (CardPop.cs)
            en.Clear(); modal = null; if (cards.Count >= 5) cards.RemoveAt(cards.Count - 1); cards.Add(new Holding("H", 12, "holo")); icards.Add(IC("finger") ?? ITEMS[1]); Calc();
            yield return new WaitForSeconds(.22f); ScreenCapture.CaptureScreenshot(pre + "_pop.png"); yield return new WaitForSeconds(.8f);
            // hit feel: one tanky slime to the right, throw cards at it (trail, stick, sparks, flash)
            en.Clear(); en.Add(new Ent { k = "slime", x = px + 200, y = py, r = 13, hp = 1e6f, mhp = 1e6f, t = 99 });
            for (int f = 0; f < 6; f++) { Fire(0); yield return new WaitForSeconds(.07f); }
            ScreenCapture.CaptureScreenshot(pre + "_hitfeel.png"); yield return new WaitForSeconds(.2f); en.Clear(); pb.Clear();
            // boss patterns (BossPatterns.cs): one boss, each new pattern forced, captured mid-attack; god mode so the run survives
            god = true;
            foreach (var bp in new[] { "deal", "ringGap", "lanes", "pincer", "chipStorm" })
            {
                en.Clear(); eb.Clear(); hz.Clear(); held.Clear(); px = CXM; py = B - 60;
                var be = new Ent { k = "boss", bi = 4, name = "test", x = CXM, y = T + 110, r = 40, hp = 1e6f, mhp = 1e6f, t = 99, pat = new[] { bp }, boss = true, face = 3, tx = CXM, ty = T + 110 };
                en.Add(be); be.cur = bp; be.pt = 0; be.pc = 0; be.tele = be.tm = .6f; be.ta = Mathf.PI / 2;
                yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_boss_" + bp + "_tele.png");
                yield return new WaitForSeconds(.9f); ScreenCapture.CaptureScreenshot(pre + "_boss_" + bp + ".png");
                yield return new WaitForSeconds(.1f);
            }
            en.Clear(); eb.Clear(); hz.Clear(); held.Clear(); god = false;
            // item cards: a curse bound into the hand, an epic item, then the item pack screen
            en.Clear(); items.Clear(); chips = 60;
            { var sh = map.list.FirstOrDefault(q => q.type == "shop"); if (sh != null) { var keep = room; Enter(sh, null, int.MinValue, int.MinValue); yield return new WaitForSeconds(.8f); ScreenCapture.CaptureScreenshot(pre + "_slotroom.png"); yield return null; Enter(keep, null, int.MinValue, int.MinValue); yield return new WaitForSeconds(.3f); } }
            GiveItem(IC("rust")); GiveItem(IC("shotgun")); Debug.Log("autoshot items: " + string.Join(",", icards.Select(i => i.id)) + " hand=" + string.Join(",", cards.Select(CardName)) + " chips=" + chips);
            yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_curse.png"); yield return null;
            /* new setting: relic pick, tarot pick, each relic firing, blood altar */
            pk = null; OpenRelicPick(); yield return new WaitForSeconds(.6f); ScreenCapture.CaptureScreenshot(pre + "_relicpick.png"); pickOpts[0].take(); pickOpts = null; modal = null;
            OpenTarotPick(); yield return new WaitForSeconds(2.2f); ScreenCapture.CaptureScreenshot(pre + "_tarotfan.png"); yield return null; for (int q = 0; q < 3; q++) { PackClick(q); yield return new WaitForSeconds(.5f); } yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_tarotpick.png"); yield return null; PackPick(1); yield return new WaitForSeconds(1.6f);
            OpenTarotPick(true); yield return new WaitForSeconds(2.2f); for (int q = 0; q < 3; q++) { PackClick(q); yield return new WaitForSeconds(.5f); } yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_tarotcurse.png"); yield return null; PackPick(0); yield return new WaitForSeconds(1.6f); if (pk != null) { if (pk.rig) Destroy(pk.rig.gameObject); pk = null; modal = null; } Debug.Log("autoshot relic=" + relic.id + " lv=" + relic.lv + " tarots=" + string.Join(",", tarots) + " dmg=" + st.dmg);
            foreach (var rid in new[] { "light", "halo", "censer", "sword", "feather" }) { relic = new Relic { id = rid }; Calc(); en.Clear(); var tg = mkE("slime", px + 160, py, false); tg.hp = tg.mhp = 9999; en.Add(tg); for (int f = 0; f < 3; f++) { Fire(0); Debug.Log("autoshot fire " + rid + " pb=" + pb.Count + " first=" + (pb.Count > 0 ? pb[0].x + "," + pb[0].y + " life=" + pb[0].life + " d=" + pb[0].d : "-") + " tg=" + (int)tg.hp); yield return new WaitForSeconds(.12f); ScreenCapture.CaptureScreenshot(pre + "_relic_" + rid + f + ".png"); } ScreenCapture.CaptureScreenshot(pre + "_relic_" + rid + ".png"); yield return new WaitForSeconds(.3f); }
            en.Clear(); relic = new Relic(); Calc();
            { var gr = map.list.FirstOrDefault(q => q.type == "gamble") ?? map.list.First(q => q.type == "treasure" || q.type == "shop"); { var keep = room; Enter(gr, null, int.MinValue, int.MinValue); en.Clear(); yield return new WaitForSeconds(.5f); var ri = RiftItem; if (ri == null) { ri = new Item { k = "rift", x = CXM, y = CYM - 20 }; items.Add(ri); } { px = ri.x; py = ri.y + 40; riftPaid = true; riftFill = .5f; yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_rift.png"); int u0 = relic.up; for (int k = 0; k < 6 && relic.up < 4; k++) { ri.used = false; RiftResolve(ri); if (modal == "pick") { pickOpts[0].take(); pickOpts = null; modal = null; } } Debug.Log("autoshot rift up " + u0 + "->" + relic.up + " mods=" + string.Join(",", relic.mods) + " size=" + st.size + " extra=" + st.extra + " hp=" + hp); yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(pre + "_rift2.png"); } relic = new Relic(); Calc(); Enter(keep, null, int.MinValue, int.MinValue); yield return new WaitForSeconds(.3f); } }
            { var sh = map.list.FirstOrDefault(q => q.type == "shop"); if (sh != null) { var keep = room; Enter(sh, null, int.MinValue, int.MinValue); en.Clear(); yield return new WaitForSeconds(.5f); var ap = AltarPos; px = ap.x; py = ap.y + 50; chips = 25; items.Add(HellItem(ap.x, ap.y + 150)); altarPaid = true; altarFill = .6f; yield return new WaitForSeconds(.3f); ScreenCapture.CaptureScreenshot(pre + "_altar.png"); AltarSummon(); Debug.Log("autoshot altar chips=" + chips + " modal=" + modal); yield return new WaitForSeconds(.6f); ScreenCapture.CaptureScreenshot(pre + "_altar2.png"); modal = null; pk = null; pickOpts = null; Enter(keep, null, int.MinValue, int.MinValue); yield return new WaitForSeconds(.3f); } }
            // debt: settled once at the last stage; 30 chips < 200 debt -> chips 0, debt 170, hidden stage
            modal = null; pk = null; chips = 30; Debug.Log("autoshot debt: debt=" + debt + " chips=" + chips + " curse=" + debtCurseId);
            floorN = 5; NextFloor(); yield return new WaitForSeconds(1.2f); Debug.Log("autoshot hidden=" + hidden + " shown=" + FloorShown + " state=" + state + " debt=" + debt + " chips=" + chips); ScreenCapture.CaptureScreenshot(pre + "_hidden.png"); yield return new WaitForSeconds(.5f); { var bo = map.list.FirstOrDefault(q => q.type == "boss"); if (bo != null) { Enter(bo, null, int.MinValue, int.MinValue); en.Clear(); } } Debug.Log("autoshot ending handled=" + DebtBossClear() + " state=" + state + " phase=" + finalPhase + " boss=" + string.Join(",", en.Where(q => q.boss).Select(q => q.name + ":" + (int)q.hp)) + " names=" + string.Join(",", bossNames)); yield return new WaitForSeconds(4f); ScreenCapture.CaptureScreenshot(pre + "_ending.png");
            yield return new WaitForSeconds(.5f); Application.Quit();
        }
        static Font titleFace;
        static Font TitleFace => titleFace ??= Resources.Load<Font>("Fonts/BlackHanSans-Regular");
        GUIStyle Style(float px2, bool bold, string t = null)
        {
            gs ??= new GUIStyle { font = font, richText = false, wordWrap = false, clipping = TextClipping.Overflow };
            gs.font = FontFor(t);
            if (gs.font == font && (bold || px2 >= 24) && t != null && TitleFace && t.All(ch => ch == ' ' || TitleFace.HasCharacter(ch))) gs.font = TitleFace; bool lat = gs.font != font; // Audex has no bold face
            gs.fontSize = Mathf.Max(1, Mathf.RoundToInt(px2)); gs.fontStyle = bold && !lat ? FontStyle.Bold : FontStyle.Normal; return gs;
        }
        Rect View()
        {
            float sw = Screen.width, sh = Screen.height, k = Mathf.Min(sw / W, sh / H);
            float w = W * k, h = H * k; return new Rect((sw - w) / 2, (sh - h) / 2, w, h);
        }

        // props in front of the player or a mob dither away in a circle around its body (Shaders/SeeThrough)
        void LateUpdate()
        {
            SeeThrough.Begin();
            if (state == "menu") { SeeThrough.End(); return; }
            SeeThrough.Add(new Vector3(px / 40f, .5f, -py / 40f), .8f); // user: bigger circle
            foreach (var e in en) { float h = e.r / 40f * 2.4f; SeeThrough.Add(new Vector3(e.x / 40f, h * .5f, -e.y / 40f), h * 1.2f); }
            SeeThrough.End();
        }
        void Update()
        {
            var v = View(); var nr = new Rect(v.x / Screen.width, v.y / Screen.height, v.width / Screen.width, v.height / Screen.height);
            cam3.rect = nr; cam2.rect = nr;
            if (state == "menu") { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { if (!TransitionFx.Busy) TransitionFx.Play(TransitionFx.Kind.Suits, NewRun); } }
            else
            {
                float dt = Mathf.Min(Time.deltaTime, 1 / 30f);
                PauseStep(); // PauseScreen.cs (before MapStep so the Esc that closes the map does not also pause)
                if (state == "menu") { Draw(); return; }
                if (modal != "pause") { FxTick(dt); CardPopStep(dt); }
                MapStep(); ModalStep(dt); if (modal == null && (tr == null || tr.t >= tr.T1 + tr.T2 * .35f)) Step(GameDt(dt)); // GameDt: hitstop (HitFeel.cs)
            }
            Draw(); if (state != "menu") SyncBillboards(Mathf.Min(Time.deltaTime, 1 / 30f));
        }

        // ---------- floor generation (genFloor) ----------
        static (int, int) K(int x, int y) => (x, y);
        static int NbCount(Dictionary<(int, int), Room> g, int x, int y) { int n = 0; foreach (var d in DIRK) if (g.ContainsKey(K(x + DIRS[d].Item1, y + DIRS[d].Item2))) n++; return n; }
        FloorMap GenFloor(int f)
        {
            for (int tries = 0; tries < 800; tries++)
            {
                var want = new List<string> { "boss", "elite", "chest" }; /* chest room: one per floor (user 2026-12-12) */ foreach (var o in OPT) if (rand < o.Item2) want.Add(o.Item1);
                int N = 1 + want.Count + 10 + f + ri(0, 2) + 3;
                var g = new Dictionary<(int, int), Room>(); var start = new Room { x = 4, y = 4 }; g[K(4, 4)] = start;
                var list = new List<Room> { start }; var q = new Queue<Room>(); q.Enqueue(start);
                while (q.Count > 0 && list.Count < N)
                {
                    var c = q.Dequeue();
                    foreach (var d in shuffle(DIRK.ToList()))
                    {
                        if (list.Count >= N) break;
                        int nx = c.x + DIRS[d].Item1, ny = c.y + DIRS[d].Item2;
                        if (nx < 0 || ny < 0 || nx > 8 || ny > 8 || g.ContainsKey(K(nx, ny)) || rand < .5f || NbCount(g, nx, ny) > 1) continue;
                        var r = new Room { x = nx, y = ny }; g[K(nx, ny)] = r; list.Add(r); q.Enqueue(r);
                    }
                }
                if (list.Count < N) continue;
                start.d = 0; var bq = new Queue<Room>(); bq.Enqueue(start);
                while (bq.Count > 0) { var c = bq.Dequeue(); foreach (var d in DIRK) if (g.TryGetValue(K(c.x + DIRS[d].Item1, c.y + DIRS[d].Item2), out var n) && n.d < 0) { n.d = c.d + 1; bq.Enqueue(n); } }
                var ends = list.Where(r => r != start && NbCount(g, r.x, r.y) == 1).OrderByDescending(r => r.d).ToList();
                if (ends.Count < (tries < 600 ? want.Count : 2)) continue;
                foreach (var r in list) { r.type = "fight"; r.visited = false; r.cleared = false; }
                for (int i = 0; i < want.Count; i++) if (i < ends.Count) ends[i].type = want[i];
                start.type = "start";
                if (!list.Any(r => r.type == "chest")) { var cr = list.Where(r => r.type == "fight" && r.d >= 2).OrderByDescending(r => r.d).FirstOrDefault(); if (cr != null) cr.type = "chest"; } /* too few dead ends: any far fight room */
                foreach (var r in list) { r.w = r.h = 1; if (new[] { "start", "treasure", "shop", "gamble", "dice", "chest" }.Contains(r.type)) r.cleared = true; if (LOCKT.Contains(r.type)) r.locked = true; }
                // merge normal rooms
                foreach (var c in shuffle(list.ToList()))
                {
                    if (c.type != "fight" || c.m || rand < .35f) continue;
                    var sh = pick(new[] { (2, 2), (2, 1), (1, 2), (2, 1), (1, 2) });
                    if (list.Count(qq => qq.type == "fight") - (sh.Item1 * sh.Item2 - 1) < 10) continue;
                    foreach (var (ax, ay) in shuffle(new List<(int, int)> { (0, 0), (1, 0), (0, 1), (1, 1) }))
                    {
                        int x0 = c.x - ax * (sh.Item1 - 1), y0 = c.y - ay * (sh.Item2 - 1); bool ok = true; var cs = new List<Room>();
                        for (int j = 0; j < sh.Item2 && ok; j++) for (int i = 0; i < sh.Item1; i++) { if (!g.TryGetValue(K(x0 + i, y0 + j), out var qq) || qq.type != "fight" || qq.m || qq.w != 1) { ok = false; break; } cs.Add(qq); }
                        if (!ok) continue;
                        var nr = new Room { x = x0, y = y0, w = sh.Item1, h = sh.Item2, type = "fight", d = cs.Min(qq => qq.d) };
                        foreach (var qq in cs) { qq.m = true; g[K(qq.x, qq.y)] = nr; list.Remove(qq); }
                        list.Add(nr); nr.m = true; break;
                    }
                }
                // grow into empty cells (boss, some normal rooms); new cells must not touch other rooms
                bool Grow(Room rm, int w, int h)
                {
                    int ox = rm.x, oy = rm.y;
                    foreach (var (ax, ay) in shuffle(new List<(int, int)> { (0, 0), (1, 0), (0, 1), (1, 1) }))
                    {
                        int x0 = ox - ax * (w - 1), y0 = oy - ay * (h - 1); bool ok = true;
                        for (int j = 0; j < h && ok; j++) for (int i = 0; i < w; i++)
                            {
                                int x = x0 + i, y = y0 + j; if (x < 0 || y < 0 || x > 8 || y > 8) { ok = false; break; }
                                if (g.TryGetValue(K(x, y), out var at) && at == rm) continue; if (g.ContainsKey(K(x, y))) { ok = false; break; }
                                foreach (var d in DIRK) { int nx = x + DIRS[d].Item1, ny = y + DIRS[d].Item2; bool inB = nx >= x0 && nx < x0 + w && ny >= y0 && ny < y0 + h; if (!inB && g.TryGetValue(K(nx, ny), out var qq) && qq != rm) { ok = false; break; } }
                                if (!ok) break;
                            }
                        if (!ok) continue;
                        rm.x = x0; rm.y = y0; rm.w = w; rm.h = h; for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) g[K(x0 + i, y0 + j)] = rm; return true;
                    }
                    return false;
                }
                var bo = list.First(r => r.type == "boss");
                if (rand < (f >= 3 ? .75f : .4f)) Grow(bo, 2, 2);
                int gn = 0;
                foreach (var rm in shuffle(list.Where(r => r.type == "fight" && r.w == 1 && r.h == 1).ToList()))
                {
                    if (gn >= 2) break;
                    if (rand < .4f) { var sh = pick(new[] { (2, 2), (2, 2), (2, 1), (1, 2) }); if (Grow(rm, sh.Item1, sh.Item2)) gn++; }
                }
                if (list.Count(qq => qq.type == "fight") < 10) continue;
                { var th = shuffle(new List<string> { "pachinko", "wheel", "bingo" }); var fr = shuffle(list.Where(r => r.type == "fight").ToList()); for (int i = 0, n = 0; i < fr.Count && n < 2; i++) { var t = th[n]; if (t == "wheel" && fr[i].w * fr[i].h > 1) { if (th.Count > 2) { th.RemoveAt(n); t = th[n]; } else continue; } fr[i].theme = t; n++; } } // user: no 2x1 big-wheel room
                var fm = new FloorMap { g = g, list = list, start = start };
                foreach (var r in list) GenObs(r, f);
                foreach (var r in list) if (IsSp(r))
                    {
                        foreach (var (x, y, _, _) in CellsOf(r)) { foreach (var d in DIRK) if (g.TryGetValue(K(x + DIRS[d].Item1, y + DIRS[d].Item2), out var n) && n != r) { r.par = n; break; } if (r.par != null) break; }
                    }
                return fm;
            }
            throw new Exception("map gen failed");
        }
        static bool IsSp(Room r) => r.type != "fight" && r.type != "start";
        static IEnumerable<(int x, int y, int i, int j)> CellsOf(Room r) { for (int j = 0; j < r.h; j++) for (int i = 0; i < r.w; i++) yield return (r.x + i, r.y + j, i, j); }
        List<Door> DoorsOf(Room r)
        {
            var o = new List<Door>();
            foreach (var (x, y, i, j) in CellsOf(r)) foreach (var d in DIRK)
                {
                    if (!map.g.TryGetValue(K(x + DIRS[d].Item1, y + DIRS[d].Item2), out var n) || n == r) continue;
                    if ((IsSp(r) || IsSp(n)) && n != r.par && n.par != r) continue;
                    float c = d == "n" || d == "s" ? 40 + (i + .5f) * CW : 40 + (j + .5f) * CH;
                    o.Add(new Door { d = d, c = c, to = n, tx = x + DIRS[d].Item1, ty = y + DIRS[d].Item2 });
                }
            return o;
        }
        void GenObs(Room r, int f)
        {
            r.obs = new(); r.spk = new();
            if (r.type == "start") return; /* user 2026-12-11: no sacrifice slot in start rooms */ if (r.type == "shop") return; /* blood altar circle instead of a machine (BloodAltar.cs) */ // every stage start and every slot room (ex-shop) has one slot machine
            if (r.type != "fight" && r.type != "elite" && !(r.type == "boss" && r.w > 1)) return;
            var fl = FLOORS[f - 1];
            foreach (var (x, y, i, j) in CellsOf(r))
            {
                float ox = 40 + i * CW + TPX, oy = 40 + j * CH + TPY; var k = r.type == "boss" ? "chips" : pick(fl.st); var tp = TPL[k];
                if (ThemeObstacles(r, ox, oy, i, j)) continue;
                if (tp is string s && s == "spk")
                {
                    for (int c = 4; c <= 13; c++) if (c != 8 && c != 9) { r.spk.Add(new Obs { x = ox + c * TS, y = oy + 2 * TS, w = TS, h = TS }); r.spk.Add(new Obs { x = ox + c * TS, y = oy + 9 * TS, w = TS, h = TS }); }
                    for (int qq = 3; qq <= 8; qq++) if (qq != 5 && qq != 6) { r.spk.Add(new Obs { x = ox + 4 * TS, y = oy + qq * TS, w = TS, h = TS }); r.spk.Add(new Obs { x = ox + 13 * TS, y = oy + qq * TS, w = TS, h = TS }); }
                    continue;
                }
                if (tp is string s2 && s2 == "rand")
                {
                    foreach (var (qx, qy) in new[] { (1, 1), (10, 1), (1, 7), (10, 7) })
                        for (int n = ri(1, 2); n > 0; n--) { int c = qx + ri(0, 6), qq = qy + ri(0, 3); if (r.obs.Any(o => o.x == ox + c * TS && o.y == oy + qq * TS)) continue; r.obs.Add(new Obs { k = "crate", x = ox + c * TS, y = oy + qq * TS, w = TS, h = TS }); }
                    continue;
                }
                foreach (var e in (object[][])tp)
                {
                    string kk = (string)e[0]; int c = (int)e[1], qq = (int)e[2], w = (int)e[3], h = (int)e[4];
                    r.obs.Add(new Obs { k = kk, x = ox + c * TS, y = oy + qq * TS, w = w * TS, h = h * TS, nb = kk == "rope" });
                }
            }
        }
        void SetBounds(Room r) { L = 40; T = 40; R = 40 + CW * r.w; B = 40 + CH * r.h; CXM = (L + R) / 2; CYM = (T + B) / 2; }

        // ---------- run / floor / room ----------
        void NewRun()
        {
            if (map != null) LeaveRun();
            if (kk) kk.SetActive(true);
            Time.timeScale = 1;
            px = 40 + CW / 2; py = 40 + CH / 2; hp = 6; soul = 0; chips = 0; keys = 1; roll = 0; rcd = 0; inv = 0; cd = 0; aim = 0; st = new Stats();
            floorN = 1; hidden = false; time = 0; kills = 0; firstFightPack = false; ResetInventory(); ResetRelics(); NewFloor(); /* hidden reset before the first room is built, or it comes out red */ state = "play"; DebtStart(); // Debt.cs
        }
        void NewFloor()
        {
            if (map != null) foreach (var r in map.list) if (r.g3) Destroy(r.g3);
            map = GenFloor(floorN); Calc(); Enter(map.start, null);
            Banner(hidden ? "6층 · 타락천사의 옥좌" : floorN + "층 · " + FLOORS[floorN - 1].n);
        }
        void Enter(Room r, string dir, int tx = int.MinValue, int ty = int.MinValue)
        {
            cam3.GetComponent<PostFx>().InvalidateFrame();
            CardTrail.Clear(); ThrownCard3D.Clear(); held.Clear();
            bool firstVisit = !r.visited; room = r; r.visited = true; altarFill = 0; altarPaid = false; riftFill = 0; riftPaid = false; SetBounds(r);
            pb.Clear(); fx.Clear(); obs = r.obs ?? new(); spk = r.spk ?? new(); doors = DoorsOf(r);
            int i = tx == int.MinValue ? 0 : tx - r.x, j = ty == int.MinValue ? 0 : ty - r.y; float cx0 = 40 + (i + .5f) * CW, cy0 = 40 + (j + .5f) * CH;
            if (dir == "n") { px = tx == int.MinValue ? CXM : cx0; py = B - 28; }
            else if (dir == "s") { px = tx == int.MinValue ? CXM : cx0; py = T + 28; }
            else if (dir == "e") { px = L + 28; py = ty == int.MinValue ? CYM : cy0; }
            else if (dir == "w") { px = R - 28; py = ty == int.MinValue ? CYM : cy0; }
            else { px = CXM; py = CYM + 60; }
            roll = 0;
            if (!r.init) InitRoom(r); nearItem = null; nearDoor = null; zaps.Clear(); items = r.items; en.Clear(); eb.Clear(); hz.Clear(); texts.Clear();
            // user change (not in the original): the wheel theme room is a special room, no monsters; its free spin is ready at once
            if (!r.cleared && r.theme == "wheel") { r.cleared = true; ThemeClear(); }
            if (!r.cleared) Spawn(r);
            TrEnter(r); /* Traps.cs */
            lockRoom = !r.cleared && en.Count > 0;
            if (!r.cleared && en.Count == 0) r.cleared = true;
            DebtOnEnter(r, firstVisit); lockRoom = !r.cleared && en.Count > 0; // Debt.cs clauses (collector may add an elite)
            if (r.type == "boss" && lockRoom) Banner(en.First(e => e.boss).name);
            Sync3D();
        }
        void Go(string d)
        {
            float c = d == "n" || d == "s" ? px : py;
            var o = doors.Where(q => q.d == d).OrderBy(q => Mathf.Abs(q.c - c)).FirstOrDefault();
            if (o != null && tr == null) tr = new Tr { d = d, o = o };
        }
        int Revealed(Room r)
        {
            if (r.visited || map.rev >= 2) return 2;
            if (DoorsOf(r).Any(o => o.to.visited)) return 1;
            if (map.rev >= 1 && r.type != "fight" && !(Clause("watch") && IsSp(r) && r.type != "boss")) return 1; return 0; // 감시 조항: special rooms stay hidden until next to a visited room
        }

        // ---------- 3D room ----------
        // original floor pattern names -> the four tile masks (harlequin, argyle, checker, inset)
        static readonly Dictionary<string, string> TILE = new() { ["dia"] = "harlequin", ["suit"] = "argyle", ["plate"] = "checker", ["gold"] = "inset", ["star"] = "inset", ["check"] = "checker", ["chev"] = "argyle", ["dot1"] = "harlequin", ["corner"] = "inset", ["plain"] = "harlequin", ["dmd"] = "harlequin", ["dots"] = "argyle", ["cross"] = "checker" };
        static readonly Dictionary<string, string> RPAT = new() { ["treasure"] = "star", ["chest"] = "star", ["shop"] = "check", ["gamble"] = "chev", ["dice"] = "dot1", ["elite"] = "corner", ["boss"] = "plain", ["roulette"] = "dmd", ["pachinko"] = "dots", ["wheel"] = "cross", ["bingo"] = "check" };
        string Tile(Room r) => TILE[r.theme != null && RPAT.TryGetValue(r.theme, out var p) ? p : RPAT.TryGetValue(r.type, out var q) ? q : FLOORS[floorN - 1].pat];
        (string felt, string wall, string line) Skin(Room r)
        {
            var f = FLOORS[floorN - 1]; var s = (f.felt, f.wall, f.line);
            if (hidden) return ("#3a0608", "#8a0a0a", "#ff3a3a40"); // Debt.cs hidden stage
            if (r.theme != null && RSK.TryGetValue(r.theme, out var t)) s = t; else if (RSK.TryGetValue(r.type, out var t2)) s = t2;
            return s;
        }
        string doorKey;
        void Sync3D()
        {
            var k = string.Join(",", doors.Select(d => d.d + d.c + (lockRoom || d.to.locked ? "x" : ""))); // closed doors are part of the key
            foreach (var r in map.list) if (r.g3) r.g3.SetActive(r == room);
            if (room.g3 && doorKey == k) return;
            if (room.g3) Destroy(room.g3);
            var shut = new HashSet<string>(); var dn = new HashSet<int>(); var ds = new HashSet<int>(); var de = new HashSet<int>(); var dw = new HashSet<int>();
            foreach (var d in doors)
            {
                int idx = Mathf.FloorToInt((d.c - 40) / (d.d == "n" || d.d == "s" ? CW : CH));
                (d.d == "n" ? dn : d.d == "s" ? ds : d.d == "e" ? de : dw).Add(idx);
                if (lockRoom || d.to.locked) shut.Add((d.d == "n" ? "North" : d.d == "s" ? "South" : d.d == "e" ? "East" : "West") + idx);
            }
            var s = Skin(room);
            room.g3 = Room3D.Build(room.w, room.h, CW, CH, dn, ds, de, dw, s.felt, s.wall, s.line, Tile(room), shut);
            room.g3.transform.position = new Vector3((L + R) / 2 / 40f, 0, -(T + B) / 2 / 40f);
            /* walls stay Standard: UTS left the corner between walls black (user 2026-12-12) */ // UTS3 toon on walls (template materials keep the Built-in variant); floor tile untouched // toon shading (Shaders/Toon); props get outlines in BuildProps
            BuildProps();
            // roulette rooms stay dark (user): room lights and fill drop, only the wheel's own glow and halo light the room
            bool dark = room.theme == "wheel" || room.type == "roulette";
            foreach (var l in room.g3.GetComponentsInChildren<Light>(true)) if (dark && !(l.name is "PropGlow" or "WheelBackLight" or "RoulGlow" or "WheelHalo")) l.intensity *= .5f; // user: big-wheel room was too dark (.22 -> .5)
            // indoor (user request): weak fill, rooms lit mostly by the cell pools and prop glows. Trilight ignores ambientIntensity, so scale the colours.
            float amb = dark ? .28f : .38f; key.intensity = dark ? .32f : .45f;
            RenderSettings.ambientSkyColor = new Color(1, .945f, .84f) * .42f * amb; RenderSettings.ambientEquatorColor = new Color(.5f, .5f, .45f) * .34f * amb; RenderSettings.ambientGroundColor = new Color(.1f, .165f, .11f) * .5f * amb; DynamicGI.UpdateEnvironment();
            HiddenTint(room); // Debt.cs: hidden stage is all red
            doorKey = k;
            Debug.Log("DBG sync " + room.type + " " + room.w + "x" + room.h + " felt=" + s.felt + " doors=" + k + " children=" + map.list.Count(q => q.g3 && q.g3.activeSelf));
            var c = room.g3.transform.position;
            key.transform.position = c + new Vector3(-6, 14, -7); key.transform.rotation = Quaternion.LookRotation(c - key.transform.position); Stage2Light(); if (hidden) key.color = HID_RED; // Stage2Lighting.cs resets the key off floor 2; keep the hidden stage red
        }

        // ---------- collision ----------
        static bool CircRect(float x, float y, float r, Obs o) { float nx = Mathf.Max(o.x, Mathf.Min(x, o.x + o.w)), ny = Mathf.Max(o.y, Mathf.Min(y, o.y + o.h)); return (x - nx) * (x - nx) + (y - ny) * (y - ny) < r * r; }
        bool HitObs(float x, float y, float r) { foreach (var o in obs) if (!o.nb && CircRect(x, y, r, o)) return true; return false; }
        bool HitObsM(float x, float y, float r) { foreach (var o in obs) if (CircRect(x, y, r, o)) return true; return false; }
        bool Blocked(float x, float y, float r, bool isP)
        {
            if (HitObsM(x, y, r)) return true;
            bool Op(string d, float c) => isP && !lockRoom && doors.Any(o => o.d == d && !o.to.locked && Mathf.Abs(c - o.c) <= DG - r);
            if (y - r < T && !Op("n", x)) return true;
            if (y + r > B && !Op("s", x)) return true;
            if (x - r < L && !Op("w", y)) return true;
            if (x + r > R && !Op("e", y)) return true;
            return false;
        }
        void MoveP(float vx, float vy, float dt)
        {
            float nx = px + vx * dt; if (!Blocked(nx, py, pr, true)) px = nx;
            float ny = py + vy * dt; if (!Blocked(px, ny, pr, true)) py = ny;
        }
        void Hurt()
        {
            if (inv > 0 || roll > 0 || state != "play" || god) return; // god: F4 debug key
            if (rand < st.dodge) { inv = .6f; FloatText("회피", px, py - 20, .5f); return; }
            hitsTaken++; /* ending stats (Debt.cs) */
            if (soul > 0) soul--; else hp--; GlassCheck();
            inv = st.ifr; hurtV = .7f;
            for (int i = 0; i < 10; i++) { float a = rnd(0, 6.28f), v = rnd(80, 200); fx.Add(new Fx { x = px, y = py, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v, t = .35f, c = i % 2 == 1 ? "#ff5a64" : "#fff" }); }
            fx.Add(new Fx { ring = true, x = px, y = py, t = .25f, rc = "#ff5a64", rr = 34 });
            if (hp <= 0) DxDie(GoDeath); /* DeathFx.cs slow-mo, then the 파산 sheet (Debt.cs); user: no roulette wipe on death */
        }
        // ---------- update ----------
        void FxTick(float dt)
        {
            if (tr != null)
            {
                tr.t += dt;
                if (!tr.sw && tr.t >= tr.T1) { tr.sw = true; tr.t = tr.T1; Enter(tr.o.to, tr.d, tr.o.tx, tr.o.ty); }
                if (tr.t >= tr.T1 + tr.T2) tr = null;
            }
        }
        void Step(float dt)
        {
            time += dt;
            if (TransitionFx.Busy && hp <= 0) return; /* freeze while the game-over wipe covers the screen */
            if (msg != null) { var m = msg.Value; m.t -= dt; msg = m.t <= 0 ? null : m; }
            if (state != "play") { if ((state == "dead" || state == "end") && Input.GetKeyDown(KeyCode.Return) && !TransitionFx.Busy) TransitionFx.Play(TransitionFx.Kind.Suits, NewRun); return; }
            float ix = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), iy = (Input.GetKey(KeyCode.S) ? 1 : 0) - (Input.GetKey(KeyCode.W) ? 1 : 0);
            ix *= MoveSign; iy *= MoveSign; // curse: 거꾸로 걷기 (ItemCards.cs)
            float il = Mathf.Sqrt(ix * ix + iy * iy); if (il > 0) { ix /= il; iy /= il; }
            storm -= dt; if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q)) UseActive(); /* user: skill on right click (Q kept) */ if (Input.GetKeyDown(KeyCode.R)) RerollHand(); DebugKeyStep(); DebtStep();
            rcd -= dt; inv -= dt; cd -= dt;
            if (Input.GetKey(KeyCode.Space) && roll <= 0 && rcd <= 0 && il > 0) { roll = .32f; rdir = new Vector2(ix, iy); rcd = st.rollCd + .32f; ItemOnRoll(); }
            if (roll > 0) { roll -= dt; MoveP(rdir.x * 430, rdir.y * 430, dt); } else MoveP(ix * st.spd, iy * st.spd, dt);
            if (py < T - 14) { Go("n"); return; }
            if (py > B + 14) { Go("s"); return; }
            if (px < L - 14) { Go("w"); return; }
            if (px > R + 14) { Go("e"); return; }
            float ax = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0), ay = (Input.GetKey(KeyCode.DownArrow) ? 1 : 0) - (Input.GetKey(KeyCode.UpArrow) ? 1 : 0);
            bool aiming;
            if (ax != 0 || ay != 0) { aim = Mathf.Atan2(ay, ax); aiming = true; }
            else { var m = MouseWorld(); aim = kkAim ?? Mathf.Atan2(m.y - py, m.x - px); aiming = Input.GetMouseButton(0); }
            if (FireBuffered(aiming, dt) && cd <= 0 && roll <= 0) { Fire(aim); fireBuf = 0; kkThrow = true; cd = RelicCd / (st.rate * (storm > 0 ? 3 : 1)); }
            if (roll <= 0) foreach (var s in spk) if (CircRect(px, py, pr - 4, s)) { Hurt(); break; }
            TrStep(dt); RelicStep(dt); AltarStep(dt); RiftStep(dt); ProjectileStep(dt);
            CombatStep(dt);
            // locked doors
            nearDoor = null;
            if (!lockRoom)
            {
                float dd = 70;
                foreach (var o in doors) { if (!o.to.locked) continue; var q = DoorPos(o); float d = Mathf.Sqrt((q.x - px) * (q.x - px) + (q.y - py) * (q.y - py)); if (d < dd) { dd = d; nearDoor = o; } }
                if (nearDoor != null && nearItem == null && (Input.GetKeyDown(KeyCode.E) || (dd < 30 && keys > 0))) UnlockDoor(nearDoor);
                else if (nearDoor != null && dd < 30 && !lockMsg) { lockMsg = true; Toast("열쇠가 필요하다"); }
                else if (nearDoor == null || dd > 50) lockMsg = false;
            }
            foreach (var f in fx) { f.t -= dt; f.x += f.vx * dt; f.y += f.vy * dt; }
            fx.RemoveAll(f => f.t <= 0);
        }
        Vector2 DoorPos(Door o) => o.d == "n" ? new(o.c, T + 18) : o.d == "s" ? new(o.c, B - 18) : o.d == "w" ? new(L + 18, o.c) : new(R - 18, o.c);
        void UnlockDoor(Door o)
        {
            if (lockRoom || !o.to.locked) return;
            if (keys > 0) { keys--; o.to.locked = false; Sync3D(); Toast("열쇠를 사용했다 (남은 열쇠 " + keys + ")"); var q = DoorPos(o); for (int i = 0; i < 10; i++) fx.Add(new Fx { x = q.x, y = q.y, vx = rnd(-120, 120), vy = rnd(-120, 120), t = .4f, c = "#ffd166" }); }
            else Toast("열쇠가 필요하다");
        }
        void Toast(string s) => msg = (s, 2.6f, false);
        // text with a 1.5px drop shadow (Canvas2D has no strokeText)
        void ShadowText(string s, float x, float y, string col, float maxW = 0) { var a = cx.globalAlpha; cx.fillStyle = "#000000"; cx.globalAlpha = a * .85f; cx.fillText(s, x + 1.5f, y + 1.5f, maxW); cx.globalAlpha = a; cx.fillStyle = col; cx.fillText(s, x, y, maxW); }
        // floor tag for a pickup: name in its colour, what it does underneath (user 2026-12-11: read it before taking it)
        void ItemTag(string name, string desc, float x, float y, string col)
        {
            cx.textAlign = "center"; cx.textBaseline = "middle"; cx.font = "700 12px Noto Sans KR"; 
            cx.stand(x, y + 30);
            ShadowText(name, x, y, col, 210);
            cx.font = "700 11px Noto Sans KR"; ShadowText(desc, x, y + 16, "#fff3db", 240); cx.flat();
        }
        // small text rising from the player on pickup instead of a centre popup
        void PickupFloat(string s, string col) => texts.Add(new Txt { num = true, s = s, x = px, y = py - 46, vy = -26, t = 1.3f, c = col });
        void Banner(string s) => msg = (s, 2.6f, true);
        // mouse -> game px on the floor (ray against y = 0)
        Vector2 MouseWorld()
        {
            var ray = cam3.ScreenPointToRay(Input.mousePosition);
            if (Mathf.Abs(ray.direction.y) < 1e-5f) return new Vector2(px, py);
            float t = -ray.origin.y / ray.direction.y; var h = ray.origin + ray.direction * t;
            return new Vector2(h.x * 40, -h.z * 40);
        }
        Vector2 Mouse()
        {
            var v = View(); var m = Input.mousePosition;
            return new Vector2((m.x - v.x) * W / v.width, (v.height - (m.y - v.y)) * H / v.height);
        }

        // ---------- drawing ----------
        void rr(float x, float y, float w, float h, float r) { cx.beginPath(); cx.roundRect(x, y, w, h, r); }
        void Draw()
        {
            cx.BeginFrame();
            if (state == "menu" || map == null) { cw.BeginFrame(); cw.EndFrame(); DrawMenu(); cx.EndFrame(); return; }
            float ww = R + 40, wh = B + 40;
            camx = ww <= W ? (ww - W) / 2 : Mathf.Max(0, Mathf.Min(ww - W, px - W / 2));
            camy = wh <= H ? (wh - H) / 2 : Mathf.Max(0, Mathf.Min(wh - H, py - H / 2));
            var look = new Vector3((camx + W / 2) / 40f, 0, -((camy + H / 2) / 40f + LOOK_DZ));
            float zk = Mathf.Max(1.5f, 2.15f / cam3.aspect); /* 880x600 rooms */ /* user: screen looked empty at 1920x1080, zoom in (wall tops may crop) */ /* hell room v3: walls sit 3.2 back across the pit and ~6.2 tall (was 1.2 / 1.7) */ // a little room around the walls for the HUD corners
            if (overview) { look = new Vector3((L + R) / 80f, 0, -((T + B) / 80f + LOOK_DZ)); zk *= Mathf.Max(room.w * .95f, room.h * 1.02f); }
            if (shake > 0 && shT > 0) { float k = shA * shake / shT / 40f; look += new Vector3(rnd(-k, k), 0, rnd(-k, k)); }
            cam3.transform.position = look + CAM_OFF * zk; cam3.transform.LookAt(look);
            { float cr = ItemCamRoll(Time.deltaTime); if (cr != 0) cam3.transform.Rotate(0, 0, cr, Space.Self); } // 멀미 curse
            hudCards.Clear(); cw.BeginFrame(); cw.upL = wLayer.InverseTransformDirection(Vector3.up); /* user: 2D stands upright (was tilted with the camera) */ cx = cw; cx.save();
            DrawRoom();
            float breath = 1 + .06f * Mathf.Sin(time * 2.6f);
            if (hp > 0) cw.GroundGlow(px, py, 38 * breath, new Color(1f, .76f, .43f, .36f));
            foreach (var e in en)
                if (!e.dead && !e.hid && e.k is not ("vault" or "bball"))
                    cw.GroundGlow(e.x, e.y, Mathf.Clamp(e.r * 2, 22, 66) * breath,
                        new Color(1f, .23f, .15f, e.spawn > 0 ? .09f : e.boss ? .34f : .26f));
            DrawAltar(); DrawDoorSeals(); DrawHz(false); TrDraw();
            foreach (var it in items) DrawItem(it); DrawNpcs(); /* Npcs.cs */
            foreach (var e in en) DrawE(e);
            DrawHz(true);
            DrawP(); DrawFly(); DrawCardPops(); // CardPop.cs // 똥파리 curse (ItemCards.cs)
            DrawProjectiles(); DrawRelicFx();
            foreach (var f in fx)
            {
                if (f.ring) { if (f.t0 == 0) f.t0 = f.t; cx.globalAlpha = Mathf.Min(1, f.t / f.t0 * 1.5f); cx.strokeStyle = f.rc; cx.lineWidth = 3; cx.beginPath(); cx.arc(f.x, f.y, f.rr * (1 - f.t / f.t0) + 4, 0, 7); cx.stroke(); cx.globalAlpha = 1; }
                else if (f.impact) {
                    float alpha = Mathf.Clamp01(f.t * 9), z = f.sz * alpha;
                    cx.stand(f.x,f.y); cx.globalAlpha = alpha; cx.fillStyle = f.c;
                    cx.fillRect(f.x - z, f.y - 14 - z, z * 2, z * 2); cx.flat(); cx.globalAlpha = 1;
                }
                else { float z = f.sz; cx.globalAlpha = Mathf.Min(1, f.t * 3); cx.fillStyle = f.c; cx.fillRect(f.x - z, f.y - z, z * 2, z * 2); cx.globalAlpha = 1; }
            }
            DrawEBullets();
            DrawTexts();
            if (nearItem != null && state == "play") Label("[E] " + Verb(nearItem), nearItem.x, nearItem.y - 38, "#ffd166");
            if (nearDoor != null && state == "play")
            {
                var q = DoorPos(nearDoor); float ins = nearDoor.d == "n" ? 22 : nearDoor.d == "s" ? -22 : 0;
                Label(keys > 0 ? "[E] 열쇠 사용 (" + keys + ")" : "잠김 · 열쇠가 필요하다", q.x + (nearDoor.d == "w" ? 40 : nearDoor.d == "e" ? -40 : 0), q.y + ins, "#ffd166");
            }
            cx.restore(); cw.EndFrame(); cx = hud;
            DrawOffscreen();
            if (hurtV > 0) { cx.fillStyle = $"rgba(200,20,40,{.35f * Mathf.Min(1, hurtV / .45f):0.###})"; cx.fillRect(0, 0, W, 14); cx.fillRect(0, H - 14, W, 14); cx.fillRect(0, 0, 14, H); cx.fillRect(W - 14, 0, 14, H); }
            if (flash > 0) { cx.fillStyle = $"rgba(255,255,255,{flash:0.###})"; cx.fillRect(0, 0, W, H); }
            DrawBossBar();
            DrawHud(); DrawHudHand();
            if (msg != null && modal is not "pick")
            {
                var m = msg.Value; bool big = m.big; cx.globalAlpha = Mathf.Min(1, m.t * 2);
                cx.font = big ? "400 34px Black Han Sans" : "700 14px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle";
                float y = big ? 150 - 8 * Mathf.Max(0, m.t - 2.3f) / .3f : 440;
                ShadowText(m.s, W / 2, y, big ? "#ffd166" : "#f4ecd8", W - 60); cx.globalAlpha = 1;
            }
            if (modal == "pack") DrawPack();
            if (modal == "pick") DrawPick(); // Relics.cs relic / tarot picker
            if (modal == "map") DrawMapScreen(); // MapScreen.cs
            if (modal == "pause") DrawPauseScreen(); // PauseScreen.cs
            if (state == "dead") { cx.fillStyle = "rgba(10,0,4,.6)"; cx.fillRect(0, 0, W, H); cx.font = "400 50px Black Han Sans"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillStyle = "#e0414b"; cx.fillText("파산", W / 2, H / 2 - 20); cx.font = "700 16px Noto Sans KR"; cx.fillStyle = "#fff"; cx.fillText("Enter: 다시 하기", W / 2, H / 2 + 30); }
            cx.EndFrame();
        }
        void DrawRoom()
        {
            var r = room;
            var DC = new Dictionary<string, string> { ["boss"] = "#e0414b", ["treasure"] = "#e8c15a", ["chest"] = "#ffb060", ["shop"] = "#45d07a", ["elite"] = "#b57cff", ["roulette"] = "#ff7ac8", ["gamble"] = "#ffb347", ["dice"] = "#7fd1ff" };
            foreach (var o in doors)
            {
                var d = o.d; var n = o.to; bool v = d == "n" || d == "s";
                float x = v ? o.c - DG : (d == "w" ? 0 : R), y = v ? (d == "n" ? 0 : B) : o.c - DG, w = v ? DG * 2 : L, h = v ? T : DG * 2;
                // 3D door is in the wall; a strip of the next room's colour on the threshold replaces the 2D frame
                cx.fillStyle = DC.TryGetValue(n.type, out var col) ? col : "#e8c15a"; if (v) cx.fillRect(x + 8, d == "n" ? T - 5 : B + 1, w - 16, 4); else cx.fillRect(d == "w" ? L - 5 : R + 1, y + 8, 4, h - 16);
                // bars on closed / locked doors removed (user request); a closed-door 3D model replaces them later
                if (n.locked) DrawLock(x + w / 2, y + h / 2, 1.1f);
            }
            foreach (var o in obs) if (o.k == "pachi" && o.glow) {
                cx.strokeStyle = "#ffcc69"; cx.lineWidth = 2 + Mathf.Sin(time * 5);
                cx.beginPath(); cx.ellipse(o.x + o.w / 2, o.y + o.h, o.w * .48f, 8, 0, 0, 7); cx.stroke();
            }
            if (r.type == "start" && floorN == 1) { cx.fillStyle = "#ffffff59"; cx.font = "400 13px Audex"; cx.textAlign = "center"; cx.fillText(HINT, CXM, B - 70); } // low in the room: the top row holds the slot machine and cashier labels
        }
        void DrawLock(float x, float y, float s) { cx.save(); cx.translate(x, y); cx.scale(s, s); cx.strokeStyle = "#e8c15a"; cx.lineWidth = 3; cx.beginPath(); cx.arc(0, -5, 6, Mathf.PI, 0); cx.stroke(); cx.fillStyle = "#e8c15a"; cx.beginPath(); cx.roundRect(-9, -5, 18, 14, 3); cx.fill(); cx.fillStyle = "#2a140c"; cx.beginPath(); cx.arc(0, 1, 2.5f, 0, 7); cx.fill(); cx.fillRect(-1, 1, 2, 5); cx.restore(); }
        void DrawKey(float x, float y, float s) { cx.save(); cx.translate(x, y); cx.scale(s, s); cx.strokeStyle = "#ffd166"; cx.fillStyle = "#ffd166"; cx.lineWidth = 2.5f; cx.beginPath(); cx.arc(-5, 0, 4.5f, 0, 7); cx.stroke(); cx.fillRect(-1, -1.3f, 12, 2.6f); cx.fillRect(7, 0, 2.5f, 5); cx.fillRect(3, 0, 2.5f, 4); cx.restore(); }
        void DrawP()
        {
            bool blink = inv > 0 && Mathf.FloorToInt(time * 20) % 2 == 1; if (blink) return;
            // body is the pixel sprite billboard (Billboards.cs)
            if (roll <= 0) FlatCard("held", "S", 14, px + Mathf.Cos(aim) * 15, py + Mathf.Sin(aim) * 15 + 2, 8, 11, aim + Mathf.PI / 2, 1);
        }
        void DrawCardShape(float x, float y, float w, float h, string suit, string rank, float rot)
        {
            cx.save(); cx.translate(x, y); if (rot != 0) cx.rotate(rot);
            cx.fillStyle = "#000a"; rr(-w / 2 + 2, -h / 2 + 3, w, h, 4); cx.fill();
            cx.fillStyle = "#fbf6ea"; rr(-w / 2, -h / 2, w, h, 4); cx.fill();
            cx.strokeStyle = "#e8c15a"; cx.lineWidth = 1.5f; rr(-w / 2, -h / 2, w, h, 4); cx.stroke();
            if (h >= 20)
            {
                cx.fillStyle = suit == "H" || suit == "D" ? "#c8202c" : "#16161a"; cx.textAlign = "center"; cx.textBaseline = "middle";
                cx.font = "700 " + Mathf.Round(h * .3f) + "px sans-serif"; cx.fillText(rank, 0, -h * .17f);
                cx.font = Mathf.Round(h * .34f) + "px sans-serif"; cx.fillText(suit == "H" ? "♥" : suit == "D" ? "♦" : suit == "C" ? "♣" : "♠", 0, h * .2f);
            }
            else { cx.fillStyle = suit == "H" ? "#c8202c" : "#16161a"; cx.beginPath(); cx.arc(0, 0, Mathf.Min(w, h) * .18f, 0, 7); cx.fill(); }
            cx.restore();
        }
        void Label(string s, float x, float y, string c)
        {
            cx.font = "700 12px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; ShadowText(s, x, y, c);
        }
        void HeartPath(float x, float y, float s)
        {
            cx.beginPath(); cx.moveTo(x, y + s * .35f); cx.bezierCurveTo(x, y, x - s * .5f, y - s * .1f, x - s * .5f, y + s * .25f); cx.bezierCurveTo(x - s * .5f, y + s * .55f, x, y + s * .75f, x, y + s * .95f);
            cx.bezierCurveTo(x, y + s * .75f, x + s * .5f, y + s * .55f, x + s * .5f, y + s * .25f); cx.bezierCurveTo(x + s * .5f, y - s * .1f, x, y, x, y + s * .35f); cx.fill();
        }
        void HeartHud(float x, float y, float s, int f, string col, bool soulH)
        {
            if (!soulH) { cx.fillStyle = "#3d262a"; HeartPath(x, y, s); }
            if (f == 2) { cx.fillStyle = col; HeartPath(x, y, s); }
            else if (f == 1) { cx.fillStyle = col; HalfHeart(x, y, s); }
        }
        void HalfHeart(float x, float y, float s) // left half (the prototype clips; here the left half outline is built directly)
        {
            cx.beginPath(); cx.moveTo(x, y + s * .35f); cx.bezierCurveTo(x, y, x - s * .5f, y - s * .1f, x - s * .5f, y + s * .25f); cx.bezierCurveTo(x - s * .5f, y + s * .55f, x, y + s * .75f, x, y + s * .95f); cx.closePath(); cx.fill();
        }
        void DrawMap(float S, float ox, float oy, float cl, float ct, float cr, float cb)
        {
            var IC = new Dictionary<string, (string, string)> { ["boss"] = ("♛", "#e0414b"), ["treasure"] = ("★", "#e8c15a"), ["chest"] = ("▣", "#ffb060"), ["shop"] = ("$", "#45d07a"), ["elite"] = ("♞", "#b57cff"), ["roulette"] = ("✦", "#ff7ac8"), ["gamble"] = ("◉", "#ffb347"), ["dice"] = ("⚄", "#7fd1ff") };
            foreach (var r in map.list)
            {
                int v = Revealed(r); if (v == 0) continue;
                float x = ox + r.x * S, y = oy + r.y * S, rw = r.w * S, rh = r.h * S;
                // clip to the minimap box (the prototype uses canvas clip)
                float x0 = Mathf.Max(x + 2, cl), y0 = Mathf.Max(y + 2, ct), x1 = Mathf.Min(x + rw - 2, cr), y1 = Mathf.Min(y + rh - 2, cb);
                if (x1 <= x0 || y1 <= y0) continue;
                cx.fillStyle = r == room ? "#fbf6ea" : r.visited ? "#8a7a66" : "#3a3029"; cx.fillRect(x0, y0, x1 - x0, y1 - y0);
                if (r != room && !r.visited) { cx.strokeStyle = "#8a7a66"; cx.lineWidth = 1; cx.strokeRect(x0 + .5f, y0 + .5f, x1 - x0 - 1, y1 - y0 - 1); }
                if (IC.TryGetValue(r.type, out var ic)) { cx.fillStyle = ic.Item2; cx.font = "700 " + Mathf.Round(S * .6f) + "px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText(ic.Item1, x + rw / 2, y + rh / 2 + 1); }
                if (r.locked) DrawLock(x + rw - S * .22f, y + S * .28f, S / 40);
            }
        }
        // ---------- text pass ----------
        void OnGUI()
        {
            GUI.depth = tr == null ? 0 : -9999;
            if (cx != null && Event.current.type == EventType.Repaint) { if (state == "menu") MenuCards(); else HudCardFaces(); TextPass(); }
            if (cx != null && state != "menu") ModalGUI();
            if (tr != null && Event.current.type == EventType.Repaint)
            {
                // Door travel and map teleport both swap rooms at full opacity.
                float cover = tr.sw ? 1f - (tr.t - tr.T1) / tr.T2 : tr.t / tr.T1;
                var previous = GUI.color;
                GUI.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, cover));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }
        }
        void TextPass()
        {
            var v = View(); float k0 = v.width / W;
            // world texts first (projected from the floor), then HUD texts
            foreach (var (t, world) in cw.texts.Where(_ => modal != "pick") /* world labels stay under the pick screen */.Select(q => (q, true)).Concat(hud.texts.Select(q => (q, false))))
            {
                float k = k0; Vector2 sp = t.pos;
                if (world)
                {
                    var wp = new Vector3(t.pos.x / 40, .01f, -t.pos.y / 40) + cam3.transform.up * (t.h / 40);
                    var a = cam3.WorldToScreenPoint(wp); var b = cam3.WorldToScreenPoint(wp + new Vector3(1 / 40f, 0, 0));
                    if (a.z <= 0) continue;
                    k = Mathf.Abs(b.x - a.x); sp = new Vector2((a.x - v.x) / k0, (Screen.height - a.y - v.y) / k0);
                }
                var g = Style(t.size * k, t.bold, t.text); g.normal.textColor = t.color;
                var size = g.CalcSize(new GUIContent(t.text));
                if (t.maxW > 0 && size.x > t.maxW * k) { g.fontSize = Mathf.Max(1, Mathf.FloorToInt(g.fontSize * t.maxW * k / size.x)); size = g.CalcSize(new GUIContent(t.text)); }
                float x = v.x + sp.x * k0, y = v.y + sp.y * k0;
                float ax = t.align == "center" ? -size.x / 2 : t.align == "right" || t.align == "end" ? -size.x : 0;
                float ay = t.baseline == "middle" ? -size.y / 2 : t.baseline == "top" ? 0 : -size.y * .8f;
                var m = GUI.matrix;
                if (Mathf.Abs(t.rot) > 1e-3f) GUIUtility.RotateAroundPivot(t.rot * Mathf.Rad2Deg, new Vector2(x, y));
                GUI.Label(new Rect(x + ax, y + ay, size.x + 2, size.y), t.text, g);
                GUI.matrix = m;
            }
        }
    }
}
