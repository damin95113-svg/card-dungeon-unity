// Dice poker table prop (octagonal poker table: blue felt, black padded rail with 8 cup holders, black pedestal on a
// round base) with 5 modelled dice scattered on the felt. All meshes are built here in code (no model import), with
// Standard materials so UtsToonify turns them into the game's UTS3 toon + outline look.
// Each die has an additive "outer glow" shell (Resources/DicePokerGlow.shader) that marks it as interactable.
//
// Use (game side):   var t = DicePokerTable.Spawn(it.x, it.y);  UtsToonify.Apply(t.gameObject);
// Use (dice FX):     DicePokerTable.Current.dice[i]       die transforms (children of the table, free to animate)
//                    .SetGlow(bool) / .SetGlow(i, bool)   outer glow on/off (all dice / one die)
//                    .FaceUp(i, value[, yaw])             turn die i so `value` (1..6) points up
//                    .ResetDice()                         back to the scattered rest poses
//                    .FeltY, .DieSize                     world height of the felt surface, die edge length (world)
using UnityEngine;
using System.Collections.Generic;

namespace CardDungeon
{
    public class DicePokerTable : MonoBehaviour
    {
        public static DicePokerTable Current;                // the table in the current room (one per room)
        public Transform[] dice = new Transform[5];
        public Vector3[] restPos = new Vector3[5];           // local rest poses (scattered)
        public Quaternion[] restRot = new Quaternion[5];
        public Color glowColor = new Color(1f, .82f, .4f);   // same gold as the game's interact marker (255,209,102)
        public float FeltY => transform.position.y + FELT * transform.lossyScale.y;
        public float DieSize => DIE * transform.lossyScale.x;

        const float FELT = .66f, DIE = .40f;
        readonly Renderer[] glowR = new Renderer[5];
        readonly bool[] glowOn = { true, true, true, true, true };
        MaterialPropertyBlock mpb;

        // ---------- public API ----------
        /// <summary>The table centred on game px (x, y), standing on the floor.</summary>
        public static DicePokerTable Spawn(float x, float y, float scale = .82f)
        {
            var root = new GameObject("prop dice poker table");
            root.transform.position = new Vector3(x / 40f, 0, -y / 40f);
            root.transform.localScale = Vector3.one * scale;
            var t = root.AddComponent<DicePokerTable>();
            t.Build();
            return t;
        }
        public void SetGlow(bool on) { for (int i = 0; i < 5; i++) SetGlow(i, on); }
        public void SetGlow(int i, bool on) { glowOn[i] = on; if (glowR[i]) glowR[i].enabled = on; }
        public void FaceUp(int i, int value, float yaw = float.NaN)
        {
            if (float.IsNaN(yaw)) yaw = dice[i].localEulerAngles.y;
            dice[i].localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.FromToRotation(FaceDir(value), Vector3.up);
        }
        public void ResetDice() { for (int i = 0; i < 5; i++) dice[i].SetLocalPositionAndRotation(restPos[i], restRot[i]); }
        /// <summary>Local direction of a face: 1 +Y, 6 -Y, 2 +X, 5 -X, 3 +Z, 4 -Z (opposites sum to 7).</summary>
        public static Vector3 FaceDir(int v) => v switch { 1 => Vector3.up, 6 => Vector3.down, 2 => Vector3.right, 5 => Vector3.left, 3 => Vector3.forward, _ => Vector3.back };

        void OnDestroy() { if (Current == this) Current = null; }
        void Update()
        {
            mpb ??= new MaterialPropertyBlock();
            for (int i = 0; i < 5; i++)
            {
                if (!glowR[i] || !glowOn[i]) continue;
                float p = 1.4f + .5f * Mathf.Sin(Time.time * 3.2f + i * 1.3f); // soft breathing, out of phase per die
                mpb.SetColor("_Color", glowColor * p); glowR[i].SetPropertyBlock(mpb);
            }
        }

        // ---------- build ----------
        static Material felt, rail, metal, pedestal, dieMat, glowMat;
        static Mesh tableMesh, dieMesh;
        static Material Std(string n, Color c, float metal = 0, float gloss = .2f)
        {
            var m = new Material(Shader.Find("Standard")) { name = n, color = c }; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", gloss); return m;
        }

        void Build()
        {
            Current = this;
            if (!tableMesh)
            {
                felt = Std("DPFelt", new Color32(0x2a, 0x7c, 0xb0, 255), 0, .05f);
                rail = Std("DPRail", new Color32(0x2c, 0x2b, 0x31, 255), 0, .35f);
                metal = Std("DPCup", new Color32(0xc4, 0xc8, 0xd0, 255), .6f, .7f);
                pedestal = Std("DPBase", new Color32(0x24, 0x23, 0x28, 255), 0, .4f);
                dieMat = Std("DPDie", Color.white, 0, .5f); dieMat.mainTexture = PipAtlas();
                glowMat = new Material(Resources.Load<Shader>("DicePokerGlow")) { name = "DPDieGlow" };
                tableMesh = TableMesh(); dieMesh = DieMesh();
            }
            gameObject.AddComponent<MeshFilter>().sharedMesh = tableMesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { rail, felt, metal, pedestal };

            // scattered on the felt (local units, felt vertex radius 1.55): position, yaw, face up
            var lay = new (float x, float z, float yaw, int v)[] { (-.62f, .30f, 17, 5), (-.10f, .55f, -28, 2), (.48f, .22f, 41, 6), (-.28f, -.38f, 63, 3), (.34f, -.46f, -9, 1) };
            for (int i = 0; i < 5; i++)
            {
                var d = new GameObject("die " + i).transform; d.SetParent(transform, false);
                d.gameObject.AddComponent<MeshFilter>().sharedMesh = dieMesh;
                d.gameObject.AddComponent<MeshRenderer>().sharedMaterial = dieMat;
                var g = new GameObject("glow"); g.transform.SetParent(d, false);
                g.AddComponent<MeshFilter>().sharedMesh = dieMesh;
                var gr = g.AddComponent<MeshRenderer>(); gr.sharedMaterial = glowMat; gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; gr.receiveShadows = false;
                glowR[i] = gr; dice[i] = d;
                d.localPosition = new Vector3(lay[i].x, FELT + DIE / 2, lay[i].z); FaceUp(i, lay[i].v, lay[i].yaw);
                restPos[i] = d.localPosition; restRot[i] = d.localRotation;
            }
        }

        // ---------- meshes ----------
        class MB
        {
            public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<int>[] T;
            public MB(int subs) { T = new List<int>[subs]; for (int i = 0; i < subs; i++) T[i] = new List<int>(); }
            // triangle a,b,c turned so it faces along its vertex normals
            public void Tri(int sub, int a, int b, int c)
            {
                var n = Vector3.Cross(V[b] - V[a], V[c] - V[a]); if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, N[a] + N[b] + N[c]) < 0) (b, c) = (c, b);
                T[sub].Add(a); T[sub].Add(b); T[sub].Add(c);
            }
            public int Add(Vector3 p, Vector3 n, Vector2 uv = default) { V.Add(p); N.Add(n); U.Add(uv); return V.Count - 1; }
            public Mesh Mesh(string name)
            {
                var m = new Mesh { name = name }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = T.Length;
                for (int i = 0; i < T.Length; i++) m.SetTriangles(T[i], i);
                m.RecalculateBounds(); m.RecalculateTangents(); return m; // UTS3 needs tangents (without them some die orientations rendered a black top)
            }
        }

        // Revolves an (r, y) profile around Y. flat: octagon-style facets (normals per segment); repeat a point for a hard edge.
        static void Lathe(MB mb, int sub, Vector2[] prof, int segs, bool flat, float rot0 = 0, Vector3 at = default)
        {
            int E = prof.Length - 1; var en = new Vector2[E];
            for (int e = 0; e < E; e++) { var d = prof[e + 1] - prof[e]; en[e] = d.sqrMagnitude < 1e-10f ? Vector2.zero : new Vector2(d.y, -d.x).normalized; }
            Vector2 PN(int e, bool end) { int o = end ? e + 1 : e - 1; return o >= 0 && o < E && en[o] != Vector2.zero ? (en[e] + en[o]).normalized : en[e]; }
            for (int s = 0; s < segs; s++)
            {
                float a0 = rot0 + s * Mathf.PI * 2 / segs, a1 = a0 + Mathf.PI * 2 / segs, am = (a0 + a1) / 2;
                for (int e = 0; e < E; e++)
                {
                    if (en[e] == Vector2.zero) continue;
                    int q = mb.V.Count;
                    foreach (var (pi, ang) in new[] { (e, a0), (e + 1, a0), (e + 1, a1), (e, a1) })
                    {
                        var p = prof[pi]; var n2 = PN(e, pi != e); float na = flat ? am : ang;
                        mb.Add(at + new Vector3(Mathf.Cos(ang) * p.x, p.y, Mathf.Sin(ang) * p.x), new Vector3(Mathf.Cos(na) * n2.x, n2.y, Mathf.Sin(na) * n2.x).normalized);
                    }
                    mb.Tri(sub, q, q + 1, q + 2); mb.Tri(sub, q, q + 2, q + 3);
                }
            }
        }

        static Mesh TableMesh()
        {
            var mb = new MB(4); float oct = Mathf.PI / 8; // vertex at 22.5 deg: a flat side faces the camera
            // padded rail (bottom plate, rounded outer pad, inner lip down to the felt)
            Lathe(mb, 0, new Vector2[] { new(0, .55f), new(1.9f, .55f), new(1.98f, .60f), new(2.02f, .67f), new(2.0f, .74f), new(1.93f, .79f), new(1.82f, .81f), new(1.70f, .80f), new(1.60f, .76f), new(1.56f, .70f), new(1.55f, FELT) }, 8, true, oct);
            Lathe(mb, 1, new Vector2[] { new(1.55f, FELT), new(0, FELT) }, 8, true, oct); // felt
            for (int k = 0; k < 8; k++) // cup holders sunk into the rail top at each corner
            {
                float a = oct + k * Mathf.PI / 4; var c = new Vector3(Mathf.Cos(a) * 1.79f, 0, Mathf.Sin(a) * 1.79f);
                Lathe(mb, 2, new Vector2[] { new(.125f, .76f), new(.125f, .835f), new(.125f, .835f), new(.095f, .835f), new(.095f, .835f), new(.095f, .815f) }, 14, false, 0, c);
                Lathe(mb, 3, new Vector2[] { new(.095f, .815f), new(0, .815f) }, 14, false, 0, c); // dark cup bottom just above the rail pad

            }
            Lathe(mb, 3, new Vector2[] { new(.40f, .06f), new(.40f, .56f) }, 24, false); // pedestal column
            Lathe(mb, 3, new Vector2[] { new(0, 0), new(.95f, 0), new(.95f, 0), new(.95f, .04f), new(.90f, .085f), new(.90f, .085f), new(0, .085f) }, 32, false); // round base
            return mb.Mesh("DicePokerTable");
        }

        // rounded cube, edge DIE, centred; UVs into a 3x2 pip atlas (cell = face value - 1)
        static Mesh DieMesh()
        {
            var mb = new MB(1); const int G = 10; const float R = .24f; float h = DIE / 2;
            var faces = new (Vector3 n, Vector3 u, Vector3 v, int val)[] { (Vector3.up, Vector3.right, Vector3.forward, 1), (Vector3.down, Vector3.right, Vector3.back, 6), (Vector3.right, Vector3.back, Vector3.up, 2), (Vector3.left, Vector3.forward, Vector3.up, 5), (Vector3.forward, Vector3.right, Vector3.up, 3), (Vector3.back, Vector3.left, Vector3.up, 4) };
            foreach (var (n, u, v, val) in faces)
            {
                int b = mb.V.Count, cx = (val - 1) % 3, cy = (val - 1) / 3;
                for (int j = 0; j <= G; j++) for (int i = 0; i <= G; i++)
                    {
                        float a = i * 2f / G - 1, c = j * 2f / G - 1; var p = n + u * a + v * c;
                        var inner = new Vector3(Mathf.Clamp(p.x, R - 1, 1 - R), Mathf.Clamp(p.y, R - 1, 1 - R), Mathf.Clamp(p.z, R - 1, 1 - R));
                        var dn = (p - inner).normalized;
                        mb.Add((inner + dn * R) * h, dn, new Vector2((cx + (a + 1) / 2) / 3f, (cy + (c + 1) / 2) / 2f));
                    }
                for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
                    {
                        int q = b + j * (G + 1) + i; mb.Tri(0, q, q + 1, q + G + 2); mb.Tri(0, q, q + G + 2, q + G + 1);
                    }
            }
            return mb.Mesh("Die");
        }

        // ivory faces with red pips (same colours as the old 2D dice: #fbf6ea, #c8202c)
        static Texture2D PipAtlas()
        {
            const int S = 128; var t = new Texture2D(S * 3, S * 2, TextureFormat.RGBA32, true) { name = "DicePips", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            Color bg = new Color32(0xfb, 0xf6, 0xea, 255), pip = new Color32(0xc8, 0x20, 0x2c, 255);
            float L = .26f, M = .5f, H = .74f;
            var P = new Vector2[][] { new[] { new Vector2(M, M) }, new[] { new Vector2(L, H), new Vector2(H, L) }, new[] { new Vector2(L, H), new Vector2(M, M), new Vector2(H, L) },
                new[] { new Vector2(L, L), new Vector2(L, H), new Vector2(H, L), new Vector2(H, H) }, new[] { new Vector2(L, L), new Vector2(L, H), new Vector2(M, M), new Vector2(H, L), new Vector2(H, H) },
                new[] { new Vector2(L, L), new Vector2(L, M), new Vector2(L, H), new Vector2(H, L), new Vector2(H, M), new Vector2(H, H) } };
            var px = new Color[t.width * t.height];
            for (int f = 0; f < 6; f++)
            {
                int ox = f % 3 * S, oy = f / 3 * S; float rad = f == 0 ? .15f : .085f;
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                    {
                        var q = new Vector2((x + .5f) / S, (y + .5f) / S); float d = 9;
                        foreach (var c in P[f]) d = Mathf.Min(d, Vector2.Distance(q, c));
                        px[(oy + y) * t.width + ox + x] = Color.Lerp(pip, bg, Mathf.Clamp01((d - rad) * S + .5f));
                    }
            }
            t.SetPixels(px); t.Apply(true); return t;
        }
    }
}
