// KayKit test: the player as a rigged 3D mannequin (KayKit Character Animations, CC0) instead of the pixel billboard.
// Legacy Animation: idle / run / roll on the base layer, the card throw as an upper-body layer so it plays while running.
using System.Collections;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        public static float KKScale = .7f;   // model is ~2.2 units tall; the pixel player was 1.2
        GameObject kk; Animation kkAnim; Renderer[] kkR; bool kkThrow, kkTried; float? kkAim; // kkAim: test-only override of the mouse aim
        string kkRoll = "Running_B";

        bool KKSync(bool moving, bool blink, float dt)
        {
            if (!kk && !KKBuild()) return false;
            foreach (var r in kkR) r.enabled = !blink;
            kk.transform.position = new Vector3(px / 40f, 0, -py / 40f);
            // face the aim (twin-stick); game y runs down = world -z
            var want = Quaternion.LookRotation(new Vector3(Mathf.Cos(aim), 0, -Mathf.Sin(aim)));
            kk.transform.rotation = Quaternion.Slerp(kk.transform.rotation, want, 1 - Mathf.Exp(-dt * 25));
            string baseClip = roll > 0 ? kkRoll : moving ? "Running_A" : "Idle_A";
            kkAnim[baseClip].speed = baseClip == "Running_A" ? st.spd / 195f * 1.1f : 1;
            kkAnim.CrossFade(baseClip, roll > 0 ? .05f : .15f);
            if (kkThrow) { kkThrow = false; var t = kkAnim["Throw"]; t.time = .25f; t.speed = 3f; kkAnim.Stop("Throw"); kkAnim.Blend("Throw", 1, .03f); }
            var th = kkAnim["Throw"]; if (th.enabled && th.time > th.length * .8f) kkAnim.Blend("Throw", 0, .12f);
            return true;
        }

        bool KKBuild()
        {
            if (kkTried) return false; kkTried = true;
            var src = Resources.Load<GameObject>("KayKit/Mannequin_Medium"); if (!src) { Debug.LogWarning("KK: mannequin missing"); return false; }
            // clips carry root curves, so position/turn a parent instead of the animated root
            var model = Instantiate(src); kk = new GameObject("KayKitPlayer"); model.transform.SetParent(kk.transform, false); kk.transform.localScale = Vector3.one * KKScale;
            kkAnim = model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
            foreach (var f in new[] { "General", "MovementBasic", "MovementAdvanced", "CombatRanged" })
                foreach (var c in Resources.LoadAll<AnimationClip>("KayKit/Rig_Medium_" + f)) { if (c.name.StartsWith("__")) continue; c.legacy = true; kkAnim.AddClip(c, c.name); }
            Debug.Log("KK clips: " + string.Join(", ", kkAnim.Cast<AnimationState>().Select(s => s.name)));
            var roll = kkAnim.Cast<AnimationState>().FirstOrDefault(s => s.name.Contains("Dodge_Forward") || s.name.Contains("Roll"));
            if (roll) kkRoll = roll.name;
            foreach (var n in new[] { "Idle_A", "Running_A", kkRoll }) kkAnim[n].wrapMode = WrapMode.Loop;
            // throw only drives the spine up (arms, head), legs keep running
            var spine = kk.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLower().Contains("spine"));
            var th = kkAnim["Throw"]; th.layer = 1; th.wrapMode = WrapMode.ClampForever; if (spine) th.AddMixingTransform(spine);
            Debug.Log("KK spine=" + (spine ? spine.name : "none") + " roll=" + kkRoll);
            kkAnim.Play("Idle_A");
            UtsToonify.Apply(kk); /* toon back on (user 2026-12-12) */
            kkR = kk.GetComponentsInChildren<Renderer>();
            var mpb = new MaterialPropertyBlock();
            foreach (var r in kkR)
            {
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
                for (int i = 0; i < r.sharedMaterials.Length; i++) { r.GetPropertyBlock(mpb, i); mpb.SetFloat("_SeeThroughIgnore", 1); r.SetPropertyBlock(mpb, i); }
            }
            return true;
        }

        // test helper: -kkshot <prefix> saves idle / run / throw / behind-a-prop shots and a frame strip for a GIF, then quits
        IEnumerator KKShot(string pre)
        {
            Application.runInBackground = true;
            yield return new WaitForSeconds(.5f); NewRun(); msg = null; en.Clear();
            yield return new WaitForSeconds(1f); ScreenCapture.CaptureScreenshot(pre + "_idle.png"); yield return null;
            float cx0 = px, cy0 = py;
            // run a circle while throwing; one PNG per 3 frames
            for (int f = 0; f < 120; f++)
            {
                float a = f / 120f * Mathf.PI * 2; px = cx0 + Mathf.Cos(a) * 90; py = cy0 + Mathf.Sin(a) * 60; en.Clear();
                kkAim = aim = a + Mathf.PI / 2; if (f % 9 == 0) { Fire(aim); kkThrow = true; }
                if (f % 3 == 0) ScreenCapture.CaptureScreenshot(pre + $"_gif{f / 3:000}.png");
                if (f == 40) ScreenCapture.CaptureScreenshot(pre + "_run.png");
                yield return null;
            }
            px = cx0; py = cy0; kkAim = aim = 0; yield return new WaitForSeconds(.3f);
            Fire(aim); kkThrow = true; yield return new WaitForSeconds(.08f); ScreenCapture.CaptureScreenshot(pre + "_throw.png"); yield return null;
            for (int d = 0; d < 4; d++) { kkAim = aim = d * Mathf.PI / 2; yield return new WaitForSeconds(.35f); ScreenCapture.CaptureScreenshot(pre + $"_dir{d}.png"); yield return null; }
            // behind a prop: find a slot/chip room, stand on the far side of the prop from the camera
            for (int t = 0; t < 12; t++)
            {
                var pr = map.list.FirstOrDefault(r => r.obs.Any(o => o.k == "slot" || o.k == "roul")); if (pr == null) { foreach (var q in map.list) if (q.g3) Destroy(q.g3); map = GenFloor(floorN); continue; }
                Enter(pr, null); en.Clear(); yield return new WaitForSeconds(.7f);
                var o = obs.First(o2 => o2.k == "slot" || o2.k == "roul");
                px = o.x + o.w / 2; py = o.y - 22; kkAim = aim = Mathf.PI / 2; // game y up = away from camera
                for (int i = 0; i < 4; i++) { en.Clear(); yield return null; }
                ScreenCapture.CaptureScreenshot(pre + "_behind.png"); yield return null;
                SeeThrough.Cut = 0; yield return null; yield return null; ScreenCapture.CaptureScreenshot(pre + "_behind_off.png"); yield return null; SeeThrough.Cut = .65f;
                break;
            }
            yield return new WaitForSeconds(.3f); Application.Quit();
        }
    }
}
