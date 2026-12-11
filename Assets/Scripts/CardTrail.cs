// Ribbon tails for thrown cards: one continuous strip built from the card's past positions (Unity TrailRenderer), so it
// stays smooth at any speed. It tapers and fades toward the end and its length is fixed in time (about 0.12 s).
// Use: call CardTrail.Touch(key, x, y, colour) every frame for each flying card, with the card's game-px position and
// any stable key (the projectile object). A tail whose card stops being touched finishes fading and removes itself.
// Call CardTrail.Clear() when the room changes.
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public class CardTrail : MonoBehaviour
    {
        class Tail { public TrailRenderer tr; public int frame; }
        static CardTrail inst; static Material mat;
        readonly Dictionary<object, Tail> live = new(); readonly List<object> done = new();

        /// <param name="width">ribbon width at the card, in game px</param>
        /// <param name="seconds">how long the tail is, in time</param>
        public static void Touch(object key, float x, float y, Color c, float width = 14, float seconds = .12f)
        {
            if (!inst) inst = new GameObject("CardTrails").AddComponent<CardTrail>();
            var p = new Vector3(x / 40f, .06f, -y / 40f); // same mapping as the world layer: game px -> floor
            if (!inst.live.TryGetValue(key, out var t))
            {
                if (!mat) mat = new Material(Resources.Load<Shader>("PackFx/Trail"));
                var g = new GameObject("tail"); g.transform.SetParent(inst.transform, false); g.transform.position = p; // placed before the trail exists, so no streak from the origin
                var tr = g.AddComponent<TrailRenderer>(); tr.sharedMaterial = mat; tr.minVertexDistance = .03f; tr.numCapVertices = 3;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
                tr.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.35f, .55f), new Keyframe(1, 0)); // thin quickly, end in a point
                inst.live[key] = t = new Tail { tr = tr };
            }
            t.frame = Time.frameCount; t.tr.transform.position = p; t.tr.time = seconds; t.tr.widthMultiplier = width / 40f;
            t.tr.startColor = new Color(c.r, c.g, c.b, .9f); t.tr.endColor = new Color(c.r, c.g, c.b, 0);
        }
        public static void Clear()
        {
            if (!inst) return;
            foreach (var t in inst.live.Values) if (t.tr) Destroy(t.tr.gameObject);
            inst.live.Clear();
        }
        void LateUpdate()
        {
            foreach (var kv in live) if (Time.frameCount - kv.Value.frame > 1) { var tr = kv.Value.tr; if (tr) { tr.emitting = false; Destroy(tr.gameObject, tr.time + .05f); } done.Add(kv.Key); } // card gone: let the tail run out
            foreach (var k in done) live.Remove(k);
            done.Clear();
        }
    }
}
