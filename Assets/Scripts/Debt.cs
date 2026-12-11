// Debt contract (user 2026-12-10): every run starts owing 200 chips; the contract's last line is a random curse.
// Pay it off at the cashier ("채무 상환") in every stage start room: E pays as many chips as you hold, up to what is owed.
// After the last stage's boss: debt paid -> ending; debt left -> hidden stage (floor 5 again, everything red), then the ending.
// The stamp + curse-reel presentation belongs to the Fable thread: it assigns PlayDebtFx and calls c.done() exactly once.
// HUD (UI thread) reads: debt, DEBT_TOTAL, debtCurseId, DebtCurseName, hidden.
using System;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public class DebtContract
    {
        public int amount;          // chips owed (200)
        public string curseId, curseName, curseDesc; // the curse written on the last line
        public string[] reelNames;  // other curse names for the reel to spin through
        public Action done;         // call exactly once when the presentation ends; the curse is bound then
    }
    public partial class CardDungeon
    {
        public static Action<DebtContract> PlayDebtFx; // assigned by the presentation; null = bind at once
        public const int DEBT_TOTAL = 200;
        public bool hidden; // debt and debtCurseId are declared in HudUI.cs (UI thread)
        

        // ---- contract clause (user 2026-12-10): one run-wide clause instead of a curse card; lifted when the debt is paid ----
        static readonly (string id, string name, string desc)[] CLAUSES = {
            ("interest", "이자 조항", "방 5개를 지날 때마다 남은 빚 +3%"),
            ("collateral", "담보 조항", "최대 영혼 1칸 압류 (빚을 갚으면 돌려받음)"),
            ("collector", "추심원 조항", "층마다 한 번, 추심원 엘리트가 쫓아온다"),
            ("fee", "수수료 조항", "줍는 피의 10%를 수수료로 뗀다"),
            ("watch", "감시 조항", "지도에 특수방(보물·도박)이 표시되지 않는다"),
            ("overdue", "연체 조항", "빚이 남은 채로 층을 내려가면 저주 카드 1장"),
            ("blacklist", "블랙리스트 조항", "아이템 카드팩의 저주 확률 +10%"),
            ("guarantor", "보증인 조항", "보스 체력 +25% · 빚을 갚으면 아이템 카드팩 보상"),
        };
        public string clauseId; int roomsPassed, feeAcc; bool collectorFloor;
        bool Clause(string id) => clauseId == id && debt > 0; // every clause is lifted once the debt is paid
        int DebtHpCut => Clause("collateral") ? 2 : 0;

        // New setting (user 2026-12-11): the debt contract is gone. Debt stays 0, so every clause is off and the HUD hides it.
        void DebtStart()
        {
            debt = 0; hidden = false; dmgTotal = 0; dmgMax = 0; hitsTaken = 0; chipsEarned = 0; lastChips = chips; popSeen = null; pops.Clear(); roomsPassed = 0; feeAcc = 0; collectorFloor = false;
            clauseId = null; debtCurseId = null; debtClauseName = null;
        }
        // every frame in play
        void DebtStep() { if (chips > lastChips) chipsEarned += chips - lastChips; lastChips = chips; int cap = MaxHp - DebtHpCut; if (cap >= 2 && hp > cap) hp = cap; }
        // a room is entered (first visits only count)
        void DebtOnEnter(Room r, bool first)
        {
            if (!first) return;
            if (Clause("interest") && ++roomsPassed % 5 == 0) { int add = Mathf.CeilToInt(debt * .03f); debt += add; Toast("이자 조항: 빚 +" + add); }
            if (Clause("collector") && !collectorFloor && r.type == "fight" && !r.cleared && en.Count > 0)
            {
                collectorFloor = true; var p = FreeSpot(30, 220); var e = mkE("spear", p.x, p.y, true); e.hp *= 1.6f; e.mhp = e.hp; en.Add(e); Banner("추심원이 따라왔다!");
            }
        }
        float SlotCurseBonus => Clause("blacklist") ? .1f : 0;
        int ChipFee(int v) { if (!Clause("fee")) return v; feeAcc += v; int cut = feeAcc / 10; feeAcc %= 10; return v - cut; } // exact 10% over time
        float BossHpMul => (Clause("guarantor") ? 1.25f : 1) * (hidden ? (finalPhase == 1 ? .6f : 3) : floorN == 5 ? 2 : 1); /* final boss: phase 1 fake king is easy, phase 2 fallen angel x3 */ /* user: stage-5 boss x2, hidden stage (6) boss x3 */
        void DebtFloorChange() { collectorFloor = false; if (Clause("overdue")) { var c = RollItem(true); BindCurse(c); Toast("연체 조항: 저주 카드 " + c.name); } }
        void DebtPaid()
        {
            debtClauseName = null; Banner("빚 청산! 계약 조항 해제");
            if (clauseId == "collateral") hp = Mathf.Min(MaxHp, hp + 2);
            if (clauseId == "guarantor") items.Add(new Item { k = "pack", pt = "item", x = px, y = py + 40 });
        }

        Item CashierItem() => new Item { k = "cashier", x = 40 + 6f * TS, y = 40 + 1.7f * TS };
        void PayDebt(Item it)
        {
            if (debt <= 0) { Toast("빚을 모두 갚았다"); return; }
            int p = Mathf.Min(chips, debt); if (p <= 0) { it.block = true; Toast("갚을 피가 없다 · 남은 빚 " + debt); return; }
            chips -= p; debt -= p; Calc(); Sfx(debt == 0 ? "win" : "chime");
            if (debt == 0) DebtPaid(); else Toast("피 " + p + "개 상환 · 남은 빚 " + debt);
        }

        // Stage shown to the player: the hidden stage is stage 6 (floorN stays 5 so floor tables still index fine). HUD/M-map should read this.
        public int FloorShown => hidden ? 6 : floorN;

        // ending stats for the settlement sheet (DebtContractFx.PlayPaid); chipsEarned counts every rise of the chip total
        float dmgTotal, dmgMax; int hitsTaken, chipsEarned, lastChips;

        // RoomClear of a boss room. true = handled, no stairs. Floor 6 (the fallen angel's stage) ends the run.
        bool DebtBossClear() { if (!hidden) return false; if (finalPhase == 1) { FinalPhase2(); return true; } GoEnding(); return true; }
        void GoEnding() { Banner("타락천사를 쓰러뜨렸다!"); TransitionFx.Play(TransitionFx.Kind.Suits, () => EndRun(true)); }
        void GoDeath() => EndRun(false);

        // true = handled; called from NextFloor at floor 5: always on to floor 6, the fallen angel's red throne (the old hidden stage)
        bool DebtGate()
        {
            if (hidden) return false;
            hidden = true; finalPhase = 1; items = new(); NewFloor(); return true;
        }

        static readonly Color HID_RED = new(1f, .22f, .2f);
        void HiddenTint(Room r)
        {
            key.color = hidden ? HID_RED : new Color(1, .886f, .69f);
            if (!hidden || !r.g3) return;
            foreach (var l in r.g3.GetComponentsInChildren<Light>(true)) l.color = Color.Lerp(l.color, HID_RED, .85f);
            RenderSettings.ambientSkyColor = new Color(.5f, .06f, .05f) * .3f; RenderSettings.ambientEquatorColor = new Color(.35f, .04f, .04f) * .25f; RenderSettings.ambientGroundColor = new Color(.2f, .02f, .02f) * .2f; DynamicGI.UpdateEnvironment();
        }
    }
}
