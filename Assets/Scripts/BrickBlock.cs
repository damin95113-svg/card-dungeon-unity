// Brick blocks (user 2026-12-11): slot-machine obstacle rows become square hell-brick blocks; one block per tile.
using UnityEngine;
namespace CardDungeon
{
    public static class BrickBlock
    {
        static Material mat;
        static Material Mat()
        {
            if (mat) return mat;
            const int N = 64; var t = new Texture2D(N, N) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var mortar = new Color32(0x1a, 0x08, 0x08, 255); var rng = new System.Random(7);
            for (int y = 0; y < N; y++)
            {
                int row = y / 16, off = row % 2 == 0 ? 0 : 16;
                for (int x = 0; x < N; x++)
                {
                    bool m = y % 16 < 2 || (x + off) % 32 < 2;
                    int v = (((x + off) / 32) * 13 + row * 7) % 5; // per-brick shade
                    t.SetPixel(x, y, m ? mortar : new Color32((byte)(0x6a + v * 8 + rng.Next(6)), (byte)(0x1a + v * 2), (byte)(0x14 + v * 2), 255));
                }
            }
            t.Apply();
            mat = new Material(Shader.Find("Standard")) { mainTexture = t, name = "Hell brick" }; mat.SetFloat("_Glossiness", .1f);
            return mat;
        }
        /// <summary>A brick cube filling the game-px tile (x, y, s, s), height hgt in world units.</summary>
        public static GameObject Make(float x, float y, float s, float hgt)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "prop brick"; Object.Destroy(g.GetComponent<Collider>());
            g.GetComponent<MeshRenderer>().sharedMaterial = Mat();
            g.transform.localScale = new Vector3(s / 40f * .96f, hgt, s / 40f * .96f);
            g.transform.position = new Vector3((x + s / 2) / 40f, hgt / 2, -(y + s / 2) / 40f);
            return g;
        }
    }
}
