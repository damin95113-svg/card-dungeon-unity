// Blood altar (user 2026-12-11): replaces the slot room's machine. Pay 20 blood, hold E on the summoning circle in the
// room centre; blood fills it, and when it is full something random appears (demon / blood / hell item / tarot pack / curse).
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        const int ALTAR_COST = 20; const float ALTAR_FILL = 2f; // seconds of holding E
        float altarFill; bool altarPaid;
        bool AltarRoom => room != null && room.type == "shop" && en.Count == 0;
        Vector2 AltarPos => new(40 + CW * room.w / 2f, 40 + CH * room.h / 2f);
        bool NearAltar => AltarRoom && Vector2.Distance(AltarPos, new Vector2(px, py)) < 70;
        void AltarStep(float dt)
        {
            if (!NearAltar || modal != null) return;
            if (!Input.GetKey(KeyCode.E)) { if (!altarPaid) altarFill = 0; return; }
            if (!altarPaid)
            {
                if (!Input.GetKeyDown(KeyCode.E)) return;
                if (chips < ALTAR_COST) { Toast("피가 부족하다 · " + ALTAR_COST + " 필요"); return; }
                chips -= ALTAR_COST; altarPaid = true; Calc(); Sfx("spin");
            }
            altarFill += dt / ALTAR_FILL;
            if (rand < dt * 20) fx.Add(new Fx { x = AltarPos.x + rnd(-60, 60), y = AltarPos.y + rnd(-40, 40), vy = -40, t = .5f, c = "#c3122f" });
            if (altarFill < 1) return;
            altarFill = 0; altarPaid = false; AltarSummon();
        }
        void AltarSummon()
        {
            var p = AltarPos; Quake(8, .3f); flash = .4f;
            for (int i = 0; i < 24; i++) fx.Add(new Fx { x = p.x, y = p.y, vx = rnd(-200, 200), vy = rnd(-200, 200), t = .6f, c = i % 2 == 0 ? "#ff3048" : "#fff" });
            float x = rand; // user 2026-12-11: the "miss" is a demon to fight; hell items join the pool
            if (x < .30f) { Sfx("boom"); Banner("악마가 소환됐다!"); var e = mkE(pick(new[] { "spear", "slime", "ball" }), p.x, p.y, true); e.hp *= 1.5f; e.mhp = e.hp; en.Add(e); }
            else if (x < .55f) { float y = rand; int v = y < .6f ? 15 : y < .9f ? 30 : 60; chips += v; Calc(); Sfx("win"); Banner("피가 쏟아졌다! +" + v); }
            else if (x < .80f) { Sfx("chime"); items.Add(HellItem(p.x, p.y + 90)); Banner("지옥 아이템이 떨어졌다"); }
            else if (x < .92f) { Sfx("chime"); items.Add(new Item { k = "pack", pt = "basic", x = p.x, y = p.y + 90 }); Banner("타로 카드팩이 떠올랐다"); }
            else { Sfx("lose"); Banner("저주가 기어나왔다"); OpenTarotPick(true); }
        }
        // floor circle, drawn under everything
        void DrawAltar()
        {
            if (!AltarRoom) return;
            var p = AltarPos; float r = 62, k = altarFill;
            cx.globalAlpha = .9f; cx.strokeStyle = "#5a0d18"; cx.lineWidth = 4; cx.beginPath(); cx.arc(p.x, p.y, r, 0, 7); cx.stroke();
            cx.beginPath(); cx.arc(p.x, p.y, r * .62f, 0, 7); cx.stroke();
            cx.beginPath(); for (int i = 0; i < 6; i++) { float a = time * .3f + i * Mathf.PI * 4 / 5; float q = r * .95f; if (i == 0) cx.moveTo(p.x + Mathf.Cos(a) * q, p.y + Mathf.Sin(a) * q); else cx.lineTo(p.x + Mathf.Cos(a) * q, p.y + Mathf.Sin(a) * q); } cx.stroke();
            if (k > 0)
            {
                cx.globalAlpha = .35f + .3f * k; cx.fillStyle = "#c3122f"; cx.beginPath(); cx.arc(p.x, p.y, r * k, 0, 7); cx.fill();
                cx.globalAlpha = 1; cx.strokeStyle = "#ff3048"; cx.lineWidth = 5; cx.beginPath(); cx.arc(p.x, p.y, r, -Mathf.PI / 2, -Mathf.PI / 2 + k * Mathf.PI * 2); cx.stroke();
            }
            cx.globalAlpha = 1;
            if (NearAltar) Label(altarPaid ? "E 꾹 누르기" : "피의 제단 · E 꾹 (피 " + ALTAR_COST + ")", p.x, p.y + r + 18, "#ff8a96");
        }
    }
}
