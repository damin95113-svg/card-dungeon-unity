// 3D props that replace 2D-drawn obstacles: slot machines, chip stacks, roulette tables (from the mockup's .glb files,
// converted to Resources/Props/*.json).
// Collision and game logic are unchanged: props only sit on the obstacle rectangles.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public static class Props3D
    {
        static readonly Dictionary<string, (Mesh mesh, Material[] mats)> cache = new();

        // mesh in model units, Z mirrored for Unity (same conversion as Room3D)
        /// <summary>One node of a multi-node prop (e.g. the chest lid) plus that node's translation (Z mirrored). null if the file is missing.</summary>
        public static (Mesh mesh, Material[] mats, Vector3 t)? LoadNode(string name, string node)
        {
            var ta = Resources.Load<TextAsset>("Props/" + name); if (!ta) return null;
            var d = JsonUtility.FromJson<RData>(ta.text); var n = System.Array.Find(d.nodes, q => q.name == node); if (n == null) return null;
            var (m, mats) = Load(name, node); return (m, mats, n.t != null && n.t.Length == 3 ? new Vector3(n.t[0], n.t[1], -n.t[2]) : Vector3.zero);
        }
        static (Mesh mesh, Material[] mats) Load(string name, string only = null)
        {
            if (cache.TryGetValue(name + "#" + only, out var c)) return c;
            var d = JsonUtility.FromJson<RData>(Resources.Load<TextAsset>("Props/" + name).text);
            var std = Shader.Find("Standard");
            var V = new List<Vector3>(); var N = new List<Vector3>(); var subs = new Dictionary<int, List<int>>();
            foreach (var n in d.nodes) if (only == null || n.name == only) foreach (var p in n.prims)
                {
                    if (!subs.TryGetValue(p.mat, out var idx)) subs[p.mat] = idx = new List<int>();
                    for (int i = 0; i + 8 < p.pos.Length; i += 9)
                    {
                        int b0 = V.Count;
                        for (int k = 0; k < 3; k++)
                        {
                            int q = i + k * 3; V.Add(new Vector3(p.pos[q], p.pos[q + 1], -p.pos[q + 2]));
                            N.Add(p.nor.Length > q + 2 ? new Vector3(p.nor[q], p.nor[q + 1], -p.nor[q + 2]) : Vector3.up);
                        }
                        idx.Add(b0); idx.Add(b0 + 2); idx.Add(b0 + 1);
                    }
                }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.subMeshCount = subs.Count;
            var mats = new List<Material>(); int s = 0;
            foreach (var kv in subs)
            {
                mesh.SetTriangles(kv.Value, s++);
                var md = d.materials[kv.Key];
                var m = new Material(std) { name = md.name, color = new Color(md.color[0], md.color[1], md.color[2], 1).gamma };
                m.SetFloat("_Metallic", md.metal); m.SetFloat("_Glossiness", 1 - md.rough); if (md.name is "Hell glow" or "Blood glass" or "Fire" or "Holy gold") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m.color * (md.name == "Holy gold" ? 1.6f : 1.4f)); } /* glowing set materials, as Room3D */ mats.Add(m);
            }
            mesh.RecalculateBounds();
            return cache[name + "#" + only] = (mesh, mats.ToArray());
        }

        /// <summary>A prop centred on the game-px rectangle (x, y, w, h), scaled to fill it (times k), standing on the floor.</summary>
        public static GameObject Fit(string name, float x, float y, float w, float h, float k = 1)
        {
            var (mesh, mats) = Load(name); var b = mesh.bounds;
            var go = new GameObject("prop " + name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
            float s = Mathf.Min(w / 40f / b.size.x, h / 40f / b.size.z) * k;
            go.transform.localScale = Vector3.one * s;
            go.transform.position = new Vector3((x + w / 2) / 40f - b.center.x * s, -b.min.y * s, -(y + h / 2) / 40f - b.center.z * s);
            return go;
        }

        /// <summary>Soft warm point light (no shadows) as a child, in the parent's local space.</summary>
        public static void Glow(Transform parent, Vector3 local, float range, float intensity)
        {
            var l = new GameObject("PropGlow").AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .8f, .55f); l.shadows = LightShadows.None;
            l.transform.SetParent(parent, false); l.transform.localPosition = local; l.range = range; l.intensity = intensity;
        }
        /// <summary>The wheel stand at game px (x, y); returns the root and its wheel (pivot at the wheel centre).</summary>
    }
}
