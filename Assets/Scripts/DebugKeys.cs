// Debug keys (user approved 2026-12-10). On in every build for now; set DEBUG_KEYS = false to turn them all off.
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        public static bool DEBUG_KEYS = true;
        bool god;
        void DebugKeyStep()
        {
            if (!DEBUG_KEYS || state != "play" || modal != null) return;
            if (Input.GetKeyDown(KeyCode.F1)) { chips += 50; Calc(); Toast("디버그: 피 +50"); }
            if (Input.GetKeyDown(KeyCode.F4)) { god = !god; Toast("디버그: 무적 " + (god ? "켜짐" : "꺼짐")); }
            if (Input.GetKeyDown(KeyCode.F5)) foreach (var e in en.ToArray()) if (!e.dead) KillE(e);
            if (Input.GetKeyDown(KeyCode.F6)) NextFloor();
            if (Input.GetKeyDown(KeyCode.F8)) { map.rev = 2; Toast("디버그: 지도 공개"); }
        }
    }
}
