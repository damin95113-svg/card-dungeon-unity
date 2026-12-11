// M: full floor map. Click a cleared room to teleport there (same Tr transition as a door). M / Esc closes.
// Hooks: Update calls MapStep(), Draw calls DrawMapScreen() when modal == "map", Stage3.ModalGUI skips "map".
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        const float MAP_S = 34;
        Room mapHover;
        bool MapCanOpen => state == "play" && modal == null && tr == null && !lockRoom && pk == null && !DebtContractFx.Busy && !DiscardFx.Busy;
        static bool MapTarget(Room r, Room cur) => r.visited && r.cleared && r != cur;

        void MapStep()
        {
            if (modal == "map")
            {
                if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape) || state != "play") { modal = null; return; }
                mapHover = MapHit(Mouse());
                if (mapHover != null && Input.GetMouseButtonDown(0))
                {
                    modal = null; // same transition as walking through a door; no direction = land in the room centre
                    tr = new Tr { d = null, o = new Door { to = mapHover, tx = int.MinValue, ty = int.MinValue } };
                    mapHover = null;
                }
            }
            else if (Input.GetKeyDown(KeyCode.M) && MapCanOpen) modal = "map";
        }

        // map origin so the revealed rooms sit centred on screen
        (float ox, float oy) MapOrigin()
        {
            var rs = map.list.Where(r => Revealed(r) > 0).ToList(); if (rs.Count == 0) rs.Add(room);
            float x0 = rs.Min(r => r.x), x1 = rs.Max(r => r.x + r.w), y0 = rs.Min(r => r.y), y1 = rs.Max(r => r.y + r.h);
            return (W / 2 - (x0 + x1) / 2 * MAP_S, H / 2 + 14 - (y0 + y1) / 2 * MAP_S);
        }
        Room MapHit(Vector2 m)
        {
            var (ox, oy) = MapOrigin();
            return map.list.FirstOrDefault(r => MapTarget(r, room) && new Rect(ox + r.x * MAP_S, oy + r.y * MAP_S, r.w * MAP_S, r.h * MAP_S).Contains(m));
        }

        void DrawMapScreen()
        {
            cw.texts.Clear(); cx.texts.Clear(); // IMGUI texts always draw on top: drop floor labels, toast and HUD text under the map
            cx.fillStyle = "#05040af2"; cx.fillRect(0, 0, W, H);
            Txt("STAGE " + FloorShown, W / 2, 34, 18, "#e8c15a", "center");
            cx.font = "400 11px Noto Sans KR"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillStyle = "#ffffff80";
            cx.fillText("클리어한 방을 눌러 순간이동", W / 2, 56);
            var (ox, oy) = MapOrigin();
            DrawMap(MAP_S, ox, oy, 0, 72, W, H - 36);
            DrawMapPickups(MAP_S, ox, oy, 0, 72, W, H - 36);
            foreach (var r in map.list.Where(r => MapTarget(r, room)))
            {
                bool h = r == mapHover; float x = ox + r.x * MAP_S + 2, y = oy + r.y * MAP_S + 2, w = r.w * MAP_S - 4, hh = r.h * MAP_S - 4;
                cx.strokeStyle = h ? "#ffd166" : "#e8c15a55"; cx.lineWidth = h ? 2.5f : 1; cx.strokeRect(x, y, w, hh);
                if (h) { cx.fillStyle = "#ffd16633"; cx.fillRect(x, y, w, hh); }
            }
            // current room marker
            float px0 = ox + (room.x + room.w / 2f) * MAP_S, py0 = oy + (room.y + room.h / 2f) * MAP_S;
            cx.fillStyle = "#e0414b"; cx.beginPath(); cx.arc(px0, py0, 5, 0, 7); cx.fill();
            Txt("M  or  ESC   Close", W / 2, H - 20, 10, "#ffffff66", "center");
        }
    }
}
