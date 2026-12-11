// Esc / P: pause screen (Continue / Restart / Title). Uses the modal pattern, so Step() already stops while modal == "pause".
// Hooks: Update calls PauseStep() before MapStep() and skips FxTick/CardPopStep while paused; Draw calls DrawPauseScreen(); Stage3.ModalGUI skips "pause".
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly string[] PAUSE_OPTS = { "CONTINUE", "RESTART", "TITLE" };
        int pauseSel;
        bool PauseCanOpen => state == "play" && Time.timeScale == 1 && modal == null && tr == null && pk == null && !TransitionFx.Busy && !DebtContractFx.Busy && !DiscardFx.Busy;
        Rect PauseBtn(int i) => new Rect(W / 2 - 110, H / 2 - 20 + i * 52, 220, 40);

        void PauseStep()
        {
            if (TransitionFx.Busy) return;
            bool key = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            if (modal != "pause") { if (key && PauseCanOpen) { modal = "pause"; pauseSel = 0; } return; }
            if (key || state != "play") { modal = null; return; }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) pauseSel = (pauseSel + 2) % 3;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) pauseSel = (pauseSel + 1) % 3;
            var m = Mouse(); int hit = -1;
            for (int i = 0; i < 3; i++) if (PauseBtn(i).Contains(m)) hit = i;
            if (hit >= 0 && (Input.GetAxisRaw("Mouse X") != 0 || Input.GetAxisRaw("Mouse Y") != 0 || Input.GetMouseButtonDown(0))) pauseSel = hit;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || (hit >= 0 && Input.GetMouseButtonDown(0)))
            {
                // Keep the old room paused until the restart wipe reaches its midpoint.
                if (pauseSel == 1) TransitionFx.Play(TransitionFx.Kind.Suits, NewRun);
                else if (pauseSel == 2) { LeaveRun(); state = "menu"; }
                else modal = null;
            }
        }

        // Release run-owned objects. Shared cameras and reusable effect pools survive.
        void LeaveRun()
        {
            Time.timeScale = 1;
            if (map != null) foreach (var r in map.list)
                if (r.g3) { r.g3.SetActive(false); Destroy(r.g3); }
            map = null; room = null; doorKey = null; nearDoor = null; nearItem = null;
            doors.Clear(); obs = new(); spk = new(); items = new();
            foreach (var b in trBooms) if (b.l) Destroy(b.l.gameObject);
            trRooms.Clear(); trMap = null; trCur = null; trBooms.Clear(); trScorch.Clear();
            trPend.Clear(); trShots.Clear(); trBombs.Clear();
            foreach (var r in bill.Values) if (r) { r.gameObject.SetActive(false); Destroy(r.gameObject); }
            bill.Clear(); billUsed.Clear(); flatCards.Clear(); standCards.Clear(); hudCards.Clear();
            foreach (var r in pickArt) if (r) r.enabled = false;
            if (kk) { kk.SetActive(false); kkAnim.Stop(); }
            kkThrow = false; kkAim = null;
            CardTrail.Clear(); ThrownCard3D.Clear();
            en.Clear(); eb.Clear(); hz.Clear(); pb.Clear(); held.Clear();
            texts.Clear(); zaps.Clear(); pops.Clear(); popSeen = null;
            dxDieT = -1; dxDone = null; dxPending = dxChipsPrev = 0; dxBump = 0;
            DxReset();
            if (dxFly != null) for (int i = 0; i < dxFly.Length; i++)
                { dxFly[i].on = false; dxFly[i].r.enabled = false; }
            if (dxGlow != null) for (int i = 0; i < dxGlow.Length; i++)
                { dxGlow[i].on = false; dxGlow[i].r.enabled = false; }
            if (dxHudGlowM) dxHudGlowM.SetFloat(DX_ALPHA, 0);
            CloseModal(); ResetFx(); msg = null; lockRoom = lockMsg = overview = god = false;
            hitstop = fireBuf = 0; hitDir = null; walkT = 0;
            cam3.GetComponent<PostFx>().InvalidateFrame();
            cam3.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void DrawPauseScreen()
        {
            cw.texts.Clear(); cx.texts.Clear(); // world labels and HUD text would print over the dim layer
            cx.fillStyle = "#05040ad9"; cx.fillRect(0, 0, W, H);
            cx.textAlign = "center"; cx.textBaseline = "middle";
            TxtS("PAUSED", W / 2, H / 2 - 90, 40, "#e8c15a", "center");
            for (int i = 0; i < 3; i++)
            {
                var r = PauseBtn(i); bool on = i == pauseSel;
                cx.textAlign = "center"; TxtS(PAUSE_OPTS[i], W / 2, r.y + r.height / 2, on ? 21 : 17, on ? "#ffd875" : "#cec2b6", "center");
            }
            cx.textAlign = "center"; TxtS("ESC  or  P   Continue", W / 2, H - 40, 12, "#ffffff80", "center");
        }
    }
}
