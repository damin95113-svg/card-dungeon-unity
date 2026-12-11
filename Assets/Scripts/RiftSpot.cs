// Spotlight over the heavenly rift (and the angel statue behind it); lives while DrawRift keeps touching it each frame.
using UnityEngine;
namespace CardDungeon
{
    public class RiftSpot : MonoBehaviour
    {
        static RiftSpot inst; Light l; int last = -9;
        public static void Touch(Vector3 rift, float intensity)
        {
            if (!inst)
            {
                var g = new GameObject("RiftSpot"); inst = g.AddComponent<RiftSpot>(); var l = inst.l = g.AddComponent<Light>();
                l.type = LightType.Spot; l.color = new Color(1f, .93f, .75f); l.spotAngle = 38; l.innerSpotAngle = 18; l.range = 22; l.shadows = LightShadows.Soft;
            }
            var t = rift + new Vector3(0, .8f, 1.4f); // aim between the altar and the statue
            inst.transform.position = rift + new Vector3(0, 11, -2.5f); inst.transform.LookAt(t);
            inst.l.intensity = intensity; inst.l.enabled = true; inst.last = Time.frameCount;
        }
        void LateUpdate() { if (Time.frameCount - last > 1) l.enabled = false; }
    }
}
