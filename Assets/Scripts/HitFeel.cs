// Brief white impact motes and fire input buffering.
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        const float FL_T = .12f, FL_WHITE = .085f; // flash timer length; white frame only while fl > FL_WHITE (about 2 frames)
        float hitstop, fireBuf; float? hitDir; // hitDir: heading of the card that is hitting right now (null = no card)
        // one place for hitstop so effects never fight: the longest request wins, it never stacks
        void HitStop(float s) => hitstop = Mathf.Max(hitstop, s);
        float GameDt(float dt) { if (hitstop <= 0) return dt; hitstop -= Time.unscaledDeltaTime; return dt * .05f; }

        bool FlashWhite(Ent e) => e.fl > FL_WHITE;
        float Squash(Ent e) { float k = Mathf.Clamp01(e.fl / FL_T); return .22f * k * k; } // wide-and-short, easing back

        // called from HitE on a direct hit
        void HitFeelFx(Ent e, float damage, bool kill)
        {
            if (fx.Count > 280) return;
            float dir = hitDir ?? Mathf.Atan2(e.y - py, e.x - px);
            int count = kill ? 8 : damage >= st.dmg * 1.9f ? 6 : 4;
            for (int i = 0; i < count; i++)
            {
                float a = dir + i * (Mathf.PI * 2 / count) + rnd(-.22f, .22f);
                float v = rnd(85, 175);
                fx.Add(new Fx { x = e.x, y = e.y, vx = Mathf.Cos(a) * v + 35 * Mathf.Cos(dir),
                    vy = Mathf.Sin(a) * v + 35 * Mathf.Sin(dir), t = rnd(.12f,.21f),
                    sz = rnd(1.3f,2.2f), c = "#ffffff", impact = true });
            }
        }

        // remember a click (or arrow tap) during the cooldown for 0.1 s and throw as soon as it is ready
        bool FireBuffered(bool aiming, float dt)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)) fireBuf = .1f;
            else fireBuf -= dt;
            return aiming || fireBuf > 0;
        }
    }
}
