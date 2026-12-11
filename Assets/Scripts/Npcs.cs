// New setting NPCs and bosses (user 2026-12-11):
// - Stage 1-5 bosses: a random Solomon demon each, no repeats in a run.
// - Final stage: phase 1 the fake king Belial (looks scary, dies fast), phase 2 the hooded merchant reveals the fallen angel.
// - Hooded merchant in the shop (hints from stage 3), Orobas (horse-headed honest dealer) at the dice table.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly string[] SOLOMON = { "바엘", "파이몬", "아스모데우스", "아스타로트", "아몬", "스톨라스", "바르바토스", "그레모리" };
        List<string> bossNames = SOLOMON.ToList(); int finalPhase;
        string BossName(int f) => hidden ? (finalPhase == 2 ? "타락천사 · 후드 벗은 상인" : "가짜 왕 벨리알") : "간부 " + bossNames[Mathf.Clamp(f - 1, 0, bossNames.Count - 1)];

        void FinalPhase2()
        {
            finalPhase = 2; var r = room; r.cleared = false;
            Banner("상인이 후드를 벗었다");
            Toast("상인: 수고했어, 꼬마 악마. 왕좌는 내가 가져갈게.");
            Quake(10, .6f); flash = .6f; Sfx("boom");
            Spawn(r); lockRoom = en.Count > 0; Sync3D();
        }

        // ---------- shop merchant / dice dealer ----------
        static readonly string[] MERCHANT_EARLY = { "어서 와, 꼬마 악마. 천계 물건 싸게 줄게.", "피만 있으면 뭐든 팔지.", "성물은 반품 안 돼. 알지?" };
        static readonly string[] MERCHANT_HINT = { "윗동네 공기가 가끔 그립네…", "벨리알? 그 녀석, 왕관만 무겁지 별거 없어.", "등이 좀 쑤셔서. 오래된 상처야.", "왕좌가 비면… 누가 앉을까?" };
        static readonly string[] OROBAS = { "오로바스다. 나는 거짓말을 하지 않는다.", "주사위는 정직하다. 나처럼.", "속임수는 없다. 운만 있을 뿐." };
        string npcLine; Room npcRoom;
        void DrawNpcs()
        {
            if (room == null) return;
            if (npcRoom != room) { npcRoom = room; npcLine = room.type == "shop" ? pick(FloorShown >= 3 ? MERCHANT_HINT : MERCHANT_EARLY) : room.type == "dice" ? pick(OROBAS) : null; }
            if (room.type == "shop") Npc(40 + CW * room.w / 2f - 170, 40 + 100, "#3a2a4a", false, "후드 쓴 상인");
            if (room.type == "dice") { var t = items.FirstOrDefault(i => i.k == "dicet"); if (t != null) Npc(t.x + 110, t.y - 40, "#4a2a1c", true, "오로바스"); }
        }
        void Npc(float x, float y, string col, bool horse, string name)
        {
            bool near = dist(px, py, x, y) < 150; float b = Mathf.Sin(time * 2) * 1.5f;
            cx.stand(x, y + 4);
            cx.globalAlpha = .35f; cx.fillStyle = "#000"; cx.beginPath(); cx.ellipse(x, y + 2, 18, 6, 0, 0, 7); cx.fill(); cx.globalAlpha = 1;
            // robe
            cx.fillStyle = col; cx.beginPath(); cx.moveTo(x - 18, y); cx.lineTo(x - 11, y - 34 + b); cx.lineTo(x + 11, y - 34 + b); cx.lineTo(x + 18, y); cx.closePath(); cx.fill();
            if (horse)
            {   // horse head: long muzzle, ears, mane
                cx.fillStyle = "#6b3d22"; cx.beginPath(); cx.ellipse(x, y - 46 + b, 10, 14, 0, 0, 7); cx.fill();
                cx.beginPath(); cx.ellipse(x + 3, y - 36 + b, 7, 8, 0, 0, 7); cx.fill();
                cx.beginPath(); cx.moveTo(x - 8, y - 56 + b); cx.lineTo(x - 5, y - 66 + b); cx.lineTo(x - 2, y - 57 + b); cx.fill();
                cx.beginPath(); cx.moveTo(x + 2, y - 57 + b); cx.lineTo(x + 5, y - 66 + b); cx.lineTo(x + 8, y - 56 + b); cx.fill();
                cx.fillStyle = "#1a0d06"; cx.fillRect(x - 11, y - 58 + b, 4, 20);
                cx.fillStyle = "#ffd166"; cx.beginPath(); cx.arc(x - 4, y - 48 + b, 1.8f, 0, 7); cx.arc(x + 4, y - 48 + b, 1.8f, 0, 7); cx.fill();
            }
            else
            {   // hood with a dark face and two faint gold glints
                cx.fillStyle = col; cx.beginPath(); cx.arc(x, y - 44 + b, 14, 0, 7); cx.fill();
                cx.beginPath(); cx.moveTo(x - 12, y - 50 + b); cx.lineTo(x, y - 66 + b); cx.lineTo(x + 12, y - 50 + b); cx.fill();
                cx.fillStyle = "#0b0610"; cx.beginPath(); cx.ellipse(x, y - 42 + b, 8, 9, 0, 0, 7); cx.fill();
                cx.fillStyle = FloorShown >= 3 ? "#fff6d0" : "#d8b45a"; cx.beginPath(); cx.arc(x - 3, y - 43 + b, 1.4f, 0, 7); cx.arc(x + 3, y - 43 + b, 1.4f, 0, 7); cx.fill();
            }
            cx.flat();
            Label(name, x, y + 16, horse ? "#ffb070" : "#c9a6ff");
            if (near && npcLine != null)
            {
                cx.font = "700 13px Noto Sans KR"; float by = y - 88;
                cx.stand(x, y + 4);
                cx.fillStyle = "#fff"; cx.textAlign = "center"; cx.textBaseline = "middle"; ShadowText(npcLine, x, by, "#fff2d8", 300);
                cx.flat();
            }
        }
    }
}
