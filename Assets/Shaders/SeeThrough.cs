using UnityEngine;

namespace CardDungeon
{
    // Feeds SeeThrough.cginc. Once per frame (e.g. LateUpdate):
    //   SeeThrough.Begin(); SeeThrough.Add(playerCentre, radius); foreach mob SeeThrough.Add(...); SeeThrough.End();
    // centre = middle of the character's body in world space, radius ~ 0.6-0.8 x its height (world units).
    public static class SeeThrough
    {
        public const int Max = 8;                // must match the array size in SeeThrough.cginc
        public static float Cut = .65f;          // share of occluder pixels removed (0 = effect off)

        static readonly Vector4[] buf = new Vector4[Max];
        static int n;
        static readonly int idArr = Shader.PropertyToID("_SeeThrough"), idCount = Shader.PropertyToID("_SeeThroughCount"), idCut = Shader.PropertyToID("_SeeThroughCut");

        public static void Begin() => n = 0;
        // shortcut: beyond 8 characters the rest are ignored; nearest-first sorting if rooms ever get crowded
        public static void Add(Vector3 centre, float radius) { if (n < Max && radius > 0) buf[n++] = new Vector4(centre.x, centre.y, centre.z, radius); }
        public static void End()
        {
            Shader.SetGlobalVectorArray(idArr, buf);   // always the full array: the first call fixes the size
            Shader.SetGlobalFloat(idCount, n);
            Shader.SetGlobalFloat(idCut, Cut);
        }
    }
}
