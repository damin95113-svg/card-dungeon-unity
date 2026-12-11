// Room3D: builds the 3D room (floor, diamond pattern, walls, doors, corner posts) from the
// emerald-four-door-room model, exactly like the web 3D copy:
//  - one model and one pattern for every room, only colours change per room
//  - big rooms (2x1, 1x2, 2x2) are assembled from the same parts
//  - doors only on cell edges that connect; other edges are plain wall (posts and threshold removed)
// Geometry is assembled in the model's own (right-handed) space, then mirrored on Z for Unity.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardDungeon
{
    [Serializable] class RMat { public string name; public float[] color; public float metal, rough; }
    [Serializable] class RPrim { public int mat; public float[] pos, nor; }
    [Serializable] class RNode { public string name; public float[] t, r; public RPrim[] prims; }
    [Serializable] class RData { public RMat[] materials; public RNode[] nodes; }

    public static class Room3D
    {
        const float PX = 40f;
        static RData data;
        static Dictionary<string, RNode> nodes;

        struct Tri { public Vector3 a, b, c, na, nb, nc; }
        class Geo { public int mat; public List<Tri> tris = new(); }

        static void Load()
        {
            if (data != null) return;
            data = JsonUtility.FromJson<RData>(Resources.Load<TextAsset>("room_mesh").text);
            nodes = new Dictionary<string, RNode>();
            foreach (var n in data.nodes) nodes[n.name] = n;
        }
        static List<Geo> GeoOf(RNode n)
        {
            var list = new List<Geo>();
            foreach (var p in n.prims)
            {
                var g = new Geo { mat = p.mat };
                for (int i = 0; i + 8 < p.pos.Length; i += 9)
                {
                    Vector3 V(int k) => new(p.pos[i + k * 3], p.pos[i + k * 3 + 1], p.pos[i + k * 3 + 2]);
                    Vector3 N(int k) => p.nor.Length > 0 ? new(p.nor[i + k * 3], p.nor[i + k * 3 + 1], p.nor[i + k * 3 + 2]) : Vector3.up;
                    g.tris.Add(new Tri { a = V(0), b = V(1), c = V(2), na = N(0), nb = N(1), nc = N(2) });
                }
                list.Add(g);
            }
            return list;
        }
        static List<Geo> Filter(List<Geo> src, Func<Vector3, Vector3, Vector3, bool> pred)
        {
            var o = new List<Geo>();
            foreach (var g in src) { var n = new Geo { mat = g.mat }; foreach (var t in g.tris) if (pred(t.a, t.b, t.c)) n.tris.Add(t); o.Add(n); }
            return o;
        }
        static Quaternion Q(RNode n) => new(n.r[0], n.r[1], n.r[2], n.r[3]);
        static Vector3 Tn(RNode n) => new(n.t[0], n.t[1], n.t[2]);

        // ---- colours (same rule as the web copy: the lobby reproduces the original model) ----
        static float Lum(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        static Color Lin(string hex) => Canvas2D.ParseColor(hex.Length > 7 ? hex.Substring(0, 7) : hex).linear;
        static Color Shade(string hex, Color refC, Color orig) { var c = Lin(hex); float k = Lum(orig) / Mathf.Max(Lum(refC), 1e-4f); return new Color(c.r * k, c.g * k, c.b * k, 1); }
        static Color Orig(string name) { foreach (var m in data.materials) if (m.name == name) return new Color(m.color[0], m.color[1], m.color[2], 1); return Color.gray; }

        static Material[] Materials(string felt, string wall, string line, string tile)
        {
            var refF = Lin("#1f6b43"); var refW = Lin("#3b1f12");
            var mats = new Material[data.materials.Length];
            var std = Shader.Find("Standard");
            for (int i = 0; i < mats.Length; i++)
            {
                var md = data.materials[i];
                Color lin = new(md.color[0], md.color[1], md.color[2], 1);
                switch (md.name)
                {
                    case "Forest carpet":
                        {   // tiled floor: one mask per pattern, coloured with the room's own felt/line (Textures/FloorTiles/README.md)
                            var fm = new Material(Shader.Find("CardDungeon/FloorTile")) { name = md.name };
                            var hs = Resources.Load<Texture2D>("FloorTiles/FloorTile_hellstone_mask"); if (hs) { tile = "hellstone"; line = "#7a0f0a"; } // hell set: square basalt tiles with blood-red seams in every room (user 2026-12-11)
                            fm.SetTexture("_Mask", hs ? hs : Resources.Load<Texture2D>("FloorTiles/FloorTile_" + tile + "_mask"));
                            fm.SetColor("_Felt", Lin(felt).gamma); fm.SetColor("_LineColor", Lin(line).gamma); fm.SetFloat("_TileSize", 2f);
                            if (Lum(Lin(felt)) < .02f) fm.SetFloat("_Dark", .65f); // very dark rooms (penthouse): keep the pattern visible
                            mats[i] = fm; continue;
                        }
                    case "Jacquard thread":
                        {
                            float a = line.Length >= 9 ? Convert.ToInt32(line.Substring(7, 2), 16) / 255f : .06f;
                            var baseC = Shade(felt, refF, Orig(md.name)); var lc = Lin(line) * .25f;
                            lin = Color.Lerp(baseC, lc, Mathf.Min(1, a * 1.6f)); lin.a = 1; break;
                        }
                    case "Dark walnut": lin = Shade(wall, refW, Orig(md.name)); break;
                    case "Smoked oak": lin = Shade(wall, refW, Orig(md.name)); break;
                    case "Green door panel": lin = Shade(felt, refF, Orig(md.name)); break;
                }
                var m = new Material(std) { name = md.name, color = lin.gamma };
                if (md.name == "Hell glow" || md.name == "Blood glass" || md.name == "Fire")
                { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", lin.gamma * (md.name == "Hell glow" ? 1.4f : 1.8f)); } // window/door glass glows
                m.SetFloat("_Metallic", md.metal);
                m.SetFloat("_Glossiness", 1 - md.rough);
                mats[i] = m;
            }
            return mats;
        }

        // ---- assembly ----
        class Acc
        {
            public readonly Dictionary<int, (List<Vector3> v, List<Vector3> n)> byMat = new();
            public void Add(List<Geo> geo, Matrix4x4 m)
            {
                var nm = m.inverse.transpose;
                foreach (var g in geo)
                {
                    if (!byMat.TryGetValue(g.mat, out var l)) byMat[g.mat] = l = (new List<Vector3>(), new List<Vector3>());
                    foreach (var t in g.tris)
                    {
                        l.v.Add(m.MultiplyPoint3x4(t.a)); l.v.Add(m.MultiplyPoint3x4(t.b)); l.v.Add(m.MultiplyPoint3x4(t.c));
                        l.n.Add(nm.MultiplyVector(t.na).normalized); l.n.Add(nm.MultiplyVector(t.nb).normalized); l.n.Add(nm.MultiplyVector(t.nc).normalized);
                    }
                }
            }
        }

        /// <summary>Builds a room. doorsN/S hold cell indices (along x) with a door; doorsE/W along z.</summary>
        public static GameObject Build(int w, int h, float cellW, float cellH, HashSet<int> dn, HashSet<int> ds, HashSet<int> de, HashSet<int> dw, string felt, string wall, string line, string tile, HashSet<string> closed = null)
        {
            Load();
            float CWu = cellW / PX, CHu = cellH / PX, hx = CWu * w / 2, hz = CHu * h / 2;
            var acc = new Acc();
            // floor (one box stretched to the room) + pattern (period 1 unit, so copies tile seamlessly)
            acc.Add(Filter(GeoOf(nodes["Floor"]), (a, b, c) => Mathf.Max(a.y, b.y, c.y) > -5.5f) /* user 2026-12-11: no pit floor (and its fire) at y=-6 */, Matrix4x4.Scale(new Vector3((CWu * w + .64f) / 18.64f, 1, (CHu * h + .64f) / 12.64f)));
            // the woven diamond overlay is replaced by the tile shader on the floor
            // walls
            void Side(string s, bool open, Vector3 at, int i)
            {
                bool shut = closed != null && closed.Contains(s + i);
                var wall = nodes[s + " walls"];
                var wq = Q(wall); var wp = Tn(wall);
                bool south = s == "South"; // camera side: no wall, only the door frame and door (user request)
                if (south && !open) return;
                if (open && nodes.TryGetValue(s + " left open leaf", out _) == false)
                {   // hell set v3: no door leaves; the south side keeps only its door frame + bridge
                    var dn = south && nodes.TryGetValue("South door only", out var so) ? so : wall;
                    acc.Add(GeoOf(dn), Matrix4x4.Translate(at) * Matrix4x4.Rotate(wq));
                }
                else if (open)
                {
                    foreach (var nn in new[] { wall, nodes[s + " left open leaf"], nodes[s + " right open leaf"] })
                        acc.Add(south && nn == wall ? Filter(GeoOf(nn), (a, b, c) => Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(b.x), Mathf.Abs(c.x)) < 1.3f) : GeoOf(nn), Matrix4x4.Translate(at) * Matrix4x4.Translate(-wp) * Matrix4x4.TRS(Tn(nn), nn != wall && shut ? wq : Q(nn), Vector3.one)); // shut: leaves take the wall rotation (0 deg relative to the wall; Props/DoorClosed README is North-only)
                }
                else if (nodes.TryGetValue(s + " wall solid", out var solid)) acc.Add(GeoOf(solid), Matrix4x4.Translate(at) * Matrix4x4.Rotate(wq)); // hell set: a whole wall without the doorway
                else
                {
                    var g = GeoOf(wall);
                    var runs = Filter(g, (a, b, c) => Mathf.Min(Mathf.Abs(a.x), Mathf.Abs(b.x), Mathf.Abs(c.x)) > 1f &&
                                                     !(Mathf.Max(a.x, b.x, c.x) - Mathf.Min(a.x, b.x, c.x) < .01f && Mathf.Abs(a.x) < 1.2f)); // drop door-jamb faces (x=1.12, brass caps 1.13)
                    acc.Add(runs, Matrix4x4.Translate(at) * Matrix4x4.Rotate(wq));
                    var bridge = Filter(g, (a, b, c) => Mathf.Max(a.x, b.x, c.x) < -1f && Mathf.Max(a.x, b.x, c.x) - Mathf.Min(a.x, b.x, c.x) > .01f);
                    float mn = float.MaxValue, mx = float.MinValue;
                    foreach (var gg in bridge) foreach (var t in gg.tris) { mn = Mathf.Min(mn, t.a.x, t.b.x, t.c.x); mx = Mathf.Max(mx, t.a.x, t.b.x, t.c.x); }
                    float len = mx - mn, sx = (2 * Mathf.Abs(mx) + .002f) / len;
                    acc.Add(bridge, Matrix4x4.Translate(at) * Matrix4x4.Rotate(wq) * Matrix4x4.Scale(new Vector3(sx, 1, 1)) * Matrix4x4.Translate(new Vector3(-(mn + mx) / 2, 0, 0)));
                }
            }
            for (int i = 0; i < w; i++)
            {
                float x = (i - (w - 1) / 2f) * CWu;
                Side("North", dn.Contains(i), new Vector3(x, 0, -hz - .15f), i);
                Side("South", ds.Contains(i), new Vector3(x, 0, hz + .15f), i);
            }
            for (int j = 0; j < h; j++)
            {
                float z = (j - (h - 1) / 2f) * CHu;
                Side("East", de.Contains(j), new Vector3(hx + .15f, 0, z), j);
                Side("West", dw.Contains(j), new Vector3(-hx - .15f, 0, z), j);
            }
            // corner posts: split per quadrant and pushed out to the room corners
            var posts = GeoOf(nodes["Corner posts"]);
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) // hell set: north corners close the back wall, south quadrant holds the side walls' front ends
                {
                    var q = Filter(posts, (a, b, c) => Mathf.Sign(a.x + b.x + c.x) == sx && Mathf.Sign(a.z + b.z + c.z) == sz);
                    acc.Add(q, Matrix4x4.Translate(new Vector3(sx * (hx - CWu / 2), 0, sz * (hz - CHu / 2))));
                }

            // ---- to Unity: mirror Z (right-handed -> left-handed), flip winding ----
            var root = new GameObject("Room3D");
            var mats = Materials(felt, wall, line, tile);
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var V = new List<Vector3>(); var N = new List<Vector3>(); var subs = new List<List<int>>(); var used = new List<Material>();
            foreach (var kv in acc.byMat)
            {
                var idx = new List<int>();
                for (int i = 0; i < kv.Value.v.Count; i += 3)
                {
                    int b0 = V.Count;
                    for (int k = 0; k < 3; k++) { var p = kv.Value.v[i + k]; var n = kv.Value.n[i + k]; V.Add(new Vector3(p.x, p.y, -p.z)); N.Add(new Vector3(n.x, n.y, -n.z)); }
                    idx.Add(b0); idx.Add(b0 + 2); idx.Add(b0 + 1);
                }
                subs.Add(idx); used.Add(mats[kv.Key]);
            }
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>(); mr.sharedMaterials = used.ToArray();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = true;
            // warm light pools, one per cell
            for (int i = 0; i < w; i++) for (int j = 0; j < h; j++)
                {
                    var l = new GameObject("CellLight").AddComponent<Light>();
                    l.type = LightType.Point; l.color = new Color(1f, .78f, .5f); l.range = 12; l.intensity = 1.6f; // one soft pool per 1x1 cell
                    l.shadows = LightShadows.Soft; l.shadowStrength = .7f; l.shadowBias = .04f; l.shadowNormalBias = .3f; // shadows fall away from each cell's light
                    l.transform.SetParent(root.transform, false);
                    l.transform.localPosition = new Vector3((i - (w - 1) / 2f) * CWu, 3.4f, -(j - (h - 1) / 2f) * CHu);
                }
            return root;
        }
    }
}
