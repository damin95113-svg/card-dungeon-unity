// Heavenly rift room (user 2026-12-11, replaces the roulette room): a light pillar from a crack in the sky shines on an altar.
// Hold E inside the light to try to raise the equipped relic one stage (1 -> 4). One try per rift, then it closes.
// Success: next stage + pick 1 of 3 random boosts. Fail: stage kept, sometimes heaven smites you for half a soul. Relics never break.
// Stage looks: 2-3 slightly bigger shots, 3 also one extra shot, 4 is the complete form (very rare).
using System;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        // index = current stage - 1 (1->2, 2->3, 3->4); proposed values, tune here
        static readonly int[] RIFT_COST = { 20, 40, 80 };
        static readonly float[] RIFT_SUCCESS = { .70f, .40f, .10f }, RIFT_SMITE = { .05f, .10f, .15f };
        const float RIFT_HOLD = 1.5f;
        static readonly (string id, string n, Action<Stats> f)[] RELIC_MODS =
        {
            ("dmg", "공격력 +25%", s => s.dmgMul *= 1.25f),
            ("rate", "공격속도 +15%", s => s.rate *= 1.15f),
            ("pierce", "관통 +1", s => s.pierce += 1),
            ("size", "빛 크기 +15%", s => s.size *= 1.15f),
            ("range", "사거리 +20%", s => s.range *= 1.2f),
            ("crit", "치명타 +10%", s => s.crit += .1f),
            ("home", "유도 +1", s => s.homing += 1),
        };
        void ApplyRelicUp(Stats s)
        {
            int u = relic.up;
            if (u >= 2) s.size *= 1.12f;
            if (u >= 3) { s.size *= 1.12f; s.extra += 1; }
            if (u >= 4) { s.size *= 1.15f; s.dmgMul *= 1.5f; s.pierce += 1; } // complete form
            foreach (var m in relic.mods) RELIC_MODS.First(q => q.id == m).f(s);
        }

        float riftFill; bool riftPaid;
        Item RiftItem => items.FirstOrDefault(i => i.k == "rift" && !i.used);
        void RiftStep(float dt)
        {
            var it = RiftItem; if (it == null || modal != null || en.Count > 0) { riftFill = 0; riftPaid = false; return; }
            if (dist(px, py, it.x, it.y) > 55 || !Input.GetKey(KeyCode.E)) { if (!riftPaid) riftFill = 0; return; }
            if (!riftPaid)
            {
                if (!Input.GetKeyDown(KeyCode.E)) return;
                if (relic.up >= 4) { Toast("이미 완전체 성물이다"); return; }
                int cost = RIFT_COST[relic.up - 1];
                if (chips < cost) { Toast("피가 부족하다 · " + cost + " 필요"); return; }
                chips -= cost; riftPaid = true; Calc(); Sfx("spin");
            }
            riftFill += dt / RIFT_HOLD;
            if (rand < dt * 25) fx.Add(new Fx { x = it.x + rnd(-24, 24), y = it.y + rnd(-10, 10), vy = -90, t = .6f, c = "#fff6d0" });
            if (riftFill < 1) return;
            riftFill = 0; riftPaid = false; it.used = true; RiftResolve(it);
        }
        void RiftResolve(Item it)
        {
            int s = relic.up - 1;
            if (rand < RIFT_SUCCESS[s])
            {
                relic.up++; flash = .5f; Sfx("win"); Calc();
                Banner(RELICS[relic.id].n + " +" + (relic.up - 1) + (relic.up == 4 ? " · 완전체!" : ""));
                var opts = RELIC_MODS.OrderBy(_ => rand).Take(3).Select(m => new PickOpt { title = m.n, sub = "성물 강화 " + relic.up + "단계", desc = RELICS[relic.id].n + "에 깃든다", col = "#fff6d0", take = () => { relic.mods.Add(m.id); Calc(); } }).ToList();
                OpenPick("빛이 성물에 스며든다 · 하나 고르기", opts); pickForced = true;
            }
            else if (rand < RIFT_SMITE[s]) { Banner("천벌!"); Quake(8, .3f); inv = 0; Hurt(); }
            else { Sfx("lose"); Banner("빛이 흩어졌다 · 단계 유지"); }
            Toast("하늘의 틈이 닫혔다");
        }
        void DrawRift(Item it, float bob)
        {
            float x = it.x, y = it.y; bool open = !it.used;
            cx.stand(x, y + 10);
            // altar
            cx.fillStyle = "#2a2433"; cx.fillRect(x - 26, y - 22, 52, 26); cx.fillStyle = "#4a4258"; cx.fillRect(x - 30, y - 28, 60, 8);
            if (open)
            {   // user 2026-12-11: a real spotlight from above instead of the drawn light pillar
                float p = .85f + .15f * Mathf.Sin(time * 3), k = riftFill;
                RiftSpot.Touch(new Vector3(x / 40f, 0, -y / 40f), 2.6f * p + 3f * k);
                if (k > 0) { cx.strokeStyle = "#ffd166"; cx.lineWidth = 4; cx.beginPath(); cx.arc(x, y - 50, 22, -Mathf.PI / 2, -Mathf.PI / 2 + k * Mathf.PI * 2); cx.stroke(); }
            }
            cx.flat();
            string t = !open ? "닫힌 하늘의 틈" : relic.up >= 4 ? "천계 균열 · 완전체" : "천계 균열 · E 꾹 (피 " + RIFT_COST[relic.up - 1] + ", 성공 " + Mathf.RoundToInt(RIFT_SUCCESS[relic.up - 1] * 100) + "%)";
            Label(t, x, y + 26, open ? "#fff6d0" : "#8a8496");
        }
    }
}
