// Card packs floating on the floor as pickups: a small foil wrapper that matches the pack screen (crimped ends, gold band
// with the pack's emblem), with a soft floor glow, a sheen sweeping across, and a few slow sparkles, tinted per pack type.
// Use: in the "pack" case of DrawItemRest, replace the old pack drawing (stand ... flat) with  DrawPackPickup(pt, x, y, bob);
// Draws on the current canvas (cx), same as the code it replaces. pt: "item", "curse", anything else = tarot pack
// (new setting: card packs are tarot packs, a midnight wrapper with a gold sun-and-moon emblem).
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        void DrawPackPickup(string pt, float x, float y, float bob)
        {
            bool item = pt == "item", curse = pt == "curse", tarot = !item && !curse;
            string lt = curse ? "#e0414b" : item ? "#c9a2ff" : "#8f7bff";
            string dk = curse ? "#2a0810" : item ? "#34205c" : "#15103a";
            string rim = curse ? "#8a8693" : "#ffc93c", tag = curse ? "☠" : "★ITEM★";
            float t = time + x * .01f, pulse = .5f + .5f * Mathf.Sin(t * 2.2f), by = bob * 1.4f;

            // soft glow pooled on the floor under the pack
            cx.flat(); cx.fillStyle = lt;
            for (int k = 0; k < 3; k++) { cx.globalAlpha = (.16f + .1f * pulse) * (1 - by / 12f); cx.beginPath(); cx.ellipse(x, y + 20, 30 - k * 8, 13 - k * 3.5f, 0, 0, 7); cx.fill(); }
            cx.globalAlpha = 1;

            cx.stand(x, y + 20); cx.save(); cx.translate(x, y - 20 + by); cx.rotate(Mathf.Sin(t * 1.6f) * .07f);
            // halo behind the wrapper
            cx.fillStyle = lt; for (int k = 0; k < 3; k++) { cx.globalAlpha = .16f + .12f * pulse; rr(-22 - k * 4, -29 - k * 4, 44 + k * 8, 58 + k * 8, 10 + k * 4); cx.fill(); }
            cx.globalAlpha = 1;
            // wrapper: bold outline, crimped (zigzag) top and bottom, body, lighter left half
            void Body(float w, float h)
            {
                cx.beginPath(); cx.moveTo(-w, -h + 4);
                for (int k = 0; k <= 8; k++) cx.lineTo(-w + 2 * w * k / 8, -h + (k % 2 == 0 ? 4 : 0));
                for (int k = 8; k >= 0; k--) cx.lineTo(-w + 2 * w * k / 8, h - (k % 2 == 0 ? 4 : 0));
                cx.closePath();
            }
            cx.fillStyle = "#120a10"; Body(20.5f, 28.5f); cx.fill();
            cx.fillStyle = dk; Body(18, 26); cx.fill();
            cx.fillStyle = lt; cx.globalAlpha = .3f; cx.fillRect(-18, -20, 36, 40); cx.globalAlpha = 1;
            cx.fillStyle = "#00000030"; cx.fillRect(2, -20, 16, 40); // shaded right side
            cx.strokeStyle = rim; cx.lineWidth = 1.5f; cx.strokeRect(-18, -20, 36, 40); cx.beginPath(); cx.moveTo(-18, -20); cx.lineTo(18, -20); cx.moveTo(-18, 20); cx.lineTo(18, 20); cx.stroke();
            if (tarot)
            {   // tarot back: inner arch frame, a sun with rays, a crescent above and two small stars
                cx.strokeStyle = rim; cx.lineWidth = 1; cx.beginPath(); cx.moveTo(-13, 16); cx.lineTo(-13, -6); cx.arc(0, -6, 13, Mathf.PI, 0); cx.lineTo(13, 16); cx.closePath(); cx.stroke();
                cx.fillStyle = rim; cx.beginPath(); cx.arc(0, 4, 5, 0, 7); cx.fill();
                cx.lineWidth = 1.5f; cx.beginPath(); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4 + t * .4f; cx.moveTo(Mathf.Cos(a) * 7, 4 + Mathf.Sin(a) * 7); cx.lineTo(Mathf.Cos(a) * 10.5f, 4 + Mathf.Sin(a) * 10.5f); } cx.stroke(); // rays turn slowly
                cx.beginPath(); cx.arc(0, -12, 4, 0, 7); cx.fill(); cx.fillStyle = dk; cx.beginPath(); cx.arc(2, -13, 3.4f, 0, 7); cx.fill(); // crescent
                cx.fillStyle = "#fff6c9"; cx.fillRect(-9, -13, 1.6f, 1.6f); cx.fillRect(8, -4, 1.6f, 1.6f);
            }
            else
            {
            // band with the emblem
            cx.fillStyle = "#120a10"; cx.fillRect(-18, -9, 36, 18); cx.fillStyle = rim; cx.fillRect(-18, -9, 36, 1.5f); cx.fillRect(-18, 7.5f, 36, 1.5f);
            cx.fillStyle = curse ? "#ff8a93" : item ? "#ffe08a" : "#fff"; cx.font = "700 9px sans-serif"; cx.textAlign = "center"; cx.textBaseline = "middle"; cx.fillText(tag, 0, 0);
            }
            // sheen sweeping across every few seconds
            float sw = t * .55f % 1 * 3 - 1; if (sw > -1 && sw < 1) { cx.fillStyle = "#ffffff"; cx.globalAlpha = .35f * (1 - Mathf.Abs(sw)); cx.beginPath(); cx.moveTo(sw * 18 - 5, -20); cx.lineTo(sw * 18 + 3, -20); cx.lineTo(sw * 18 - 3, 20); cx.lineTo(sw * 18 - 11, 20); cx.closePath(); cx.fill(); cx.globalAlpha = 1; }
            // slow sparkles drifting up around the pack (embers for the curse pack)
            for (int k = 0; k < 4; k++)
            {
                float ph = (t * .35f + k * .27f) % 1, sx = Mathf.Sin(k * 2.4f + t * .7f) * 26, sy = 26 - ph * 62, s = (curse ? 3f : 5f) * Mathf.Sin(ph * Mathf.PI);
                cx.globalAlpha = Mathf.Sin(ph * Mathf.PI) * .9f; cx.fillStyle = curse ? "#ff5a6a" : k % 2 == 0 ? "#fff6c9" : lt;
                cx.beginPath(); cx.moveTo(sx, sy - s); cx.lineTo(sx + s * .28f, sy - s * .28f); cx.lineTo(sx + s, sy); cx.lineTo(sx + s * .28f, sy + s * .28f); cx.lineTo(sx, sy + s); cx.lineTo(sx - s * .28f, sy + s * .28f); cx.lineTo(sx - s, sy); cx.lineTo(sx - s * .28f, sy - s * .28f); cx.closePath(); cx.fill();
            }
            cx.globalAlpha = 1; cx.restore(); cx.flat();
        }
    }
}
