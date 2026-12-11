// Door seals (user 2026-12-11): the hell room v3 has open archways with no door leaves, so a shut doorway
// (fight in progress or a locked door) shows the path darkened with a red X instead (was a fire wall).
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        void DrawDoorSeals()
        {
            foreach (var d in doors)
            {
                if (!(lockRoom || d.to.locked)) continue;
                bool ns = d.d == "n" || d.d == "s"; float ex = d.d == "w" ? L : d.d == "e" ? R : d.c, ey = d.d == "n" ? T : d.d == "s" ? B : d.c;
                // the way out goes dark and gets a red X (user 2026-12-11: no fire wall)
                // the threshold slab of the hell room mesh: 2.5 units wide, 3.3 units out from the floor edge (room_mesh.json)
                const float HW = 50, DEP = 132; cx.globalAlpha = .72f; cx.fillStyle = "#050203";
                if (d.d == "n") cx.fillRect(ex - HW, ey - DEP, HW * 2, DEP); else if (d.d == "s") cx.fillRect(ex - HW, ey, HW * 2, DEP);
                else if (d.d == "w") cx.fillRect(ex - DEP, ey - HW, DEP, HW * 2); else cx.fillRect(ex, ey - HW, DEP, HW * 2);
                // X sits on the dark slab (user 2026-12-11); the north slab is half under the arch, so its X stays near the opening
                float o = d.d == "n" ? 34 : 56, ix = ex + (d.d == "w" ? -o : d.d == "e" ? o : 0), iy = ey + (d.d == "n" ? -o : d.d == "s" ? o : 0), s = 15;
                cx.globalAlpha = .85f + .15f * Mathf.Sin(time * 4); cx.lineWidth = 7; cx.strokeStyle = "#e0202e";
                cx.beginPath(); cx.moveTo(ix - s, iy - s); cx.lineTo(ix + s, iy + s); cx.moveTo(ix + s, iy - s); cx.lineTo(ix - s, iy + s); cx.stroke();
                cx.globalAlpha = 1;
            }
        }
        void Flame(float x, float y, float w, float h)
        {
            cx.beginPath(); cx.moveTo(x - w, y); cx.quadraticCurveTo(x - w, y - h * .55f, x, y - h); cx.quadraticCurveTo(x + w, y - h * .55f, x + w, y); cx.closePath(); cx.fill();
        }
    }
}
