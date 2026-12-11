// Screen transitions (visuals only): a full-screen wipe drawn in OnGUI, so it also covers the HUD text and the FX stages.
// Shader: Resources/TransitionFx/Wipe (riffle of card backs, chip iris, diamond dissolve, roulette sweep).
//   TransitionFx.Play(kind, midpoint, dir, label, tint)  self-timed; midpoint() runs once while the screen is fully covered.
//   TransitionFx.Show(kind, dir, p)                      draws this frame only, p 0 -> .5 covers, .5 -> 1 uncovers (for code with its own timer).
// Test: CardDungeon.exe -transshot <prefix> saves a 30 fps PNG sequence of every kind and quits.
using System;
using System.Linq;
using UnityEngine;
namespace CardDungeon
{
    public class TransitionFx : MonoBehaviour
    {
        public enum Kind { Cards, Chip, Suits, Roulette }
        // seconds: cover, hold, uncover
        static readonly float[][] TIME = { new[] { .2f, 0, .24f }, new[] { .45f, .4f, .45f }, new[] { .4f, .1f, .4f }, new[] { .55f, .2f, .5f } };
        static readonly Color CHIP = new Color(.75f, .13f, .17f);
        static TransitionFx inst; static Material mat; static Font audex, kr;

        int frame = -1; Kind kind; float p; Vector2 dir = Vector2.right; Color tint; string label; float labelA;
        bool playing, fired; float t; Action mid;

        public static bool Busy => inst && inst.playing;
        /// <summary>True while a Play() transition hides the whole screen.</summary>
        public static bool Covered => Busy && inst.fired && inst.t <= TIME[(int)inst.kind][0] + TIME[(int)inst.kind][1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-transshot"); if (i < 0 || i + 1 >= a.Length) return;
            Application.runInBackground = true; // an unfocused test window would otherwise pause forever
            new GameObject("TransShot").AddComponent<TransShot>().pre = a[i + 1];
        }

        static TransitionFx Inst()
        {
            if (!inst) { var g = new GameObject("TransitionFx"); DontDestroyOnLoad(g); inst = g.AddComponent<TransitionFx>(); }
            if (!mat) mat = new Material(Resources.Load<Shader>("TransitionFx/Wipe"));
            return inst;
        }
        static Vector2 Dir(string d) => d == "w" ? Vector2.left : d == "n" ? Vector2.up : d == "s" ? Vector2.down : Vector2.right;

        /// <summary>Draws one frame of a wipe. dir: "n" "s" "e" "w" (the way the sweep travels) or null.</summary>
        public static void Show(Kind k, string d, float p01, Color? tint = null)
        {
            var f = Inst(); f.kind = k; f.dir = Dir(d); f.p = Mathf.Clamp01(p01); f.tint = tint ?? (k == Kind.Chip ? CHIP : Color.white); f.frame = Time.frameCount;
            if (!f.playing) f.labelA = 0;
        }

        /// <summary>Covers the screen, calls mid once, uncovers. label is shown while covered (floor name etc.).</summary>
        public static void Play(Kind k, Action mid = null, string d = null, string label = null, Color? tint = null)
        {
            var f = Inst(); f.Fire(); // a transition cut short still runs its midpoint
            f.playing = true; f.fired = false; f.t = 0; f.mid = mid; f.label = label; f.labelA = 0; Show(k, d, 0, tint);
        }

        void Fire() { if (playing && !fired) { fired = true; try { mid?.Invoke(); } catch (Exception e) { Debug.LogException(e); } } }

        void Update()
        {
            if (!playing) return;
            var T = TIME[(int)kind]; t += Mathf.Min(Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime, .05f);
            if (t >= T[0]) Fire();
            float u = t - T[0] - T[1];
            p = t < T[0] ? t / T[0] * .5f : u < 0 ? .5f : .5f + u / T[2] * .5f;
            labelA = Mathf.Clamp01(Mathf.Min((t - T[0] * .7f) / .15f, -u / .12f + 1));
            if (u >= T[2]) { playing = false; mid = null; return; }
            frame = Time.frameCount;
        }

        void OnGUI()
        {
            GUI.depth = -9999; // drawn after every other OnGUI (must be set on every event, not only Repaint)
            if (Event.current.type != EventType.Repaint || frame != Time.frameCount) return;
            mat.SetFloat("_Kind", (int)kind); mat.SetFloat("_P", p); mat.SetFloat("_Aspect", (float)Screen.width / Screen.height);
            mat.SetVector("_Dir", new Vector4(dir.x, dir.y));
            mat.SetVector("_Center", new Vector4(.5f, .5f)); mat.SetColor("_Tint", tint);
            Graphics.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, mat);
            if (labelA <= 0 || string.IsNullOrEmpty(label)) return;
            if (!kr) kr = Resources.Load<Font>("Fonts/BlackHanSans-Regular"); if (!kr) kr = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 16);
            if (!audex) audex = Resources.Load<Font>("Fonts/Audex-Regular"); if (!audex) audex = kr;
            var st = new GUIStyle { font = label.All(ch => ch < 128) ? audex : kr, fontSize = Mathf.RoundToInt(Screen.height * .09f), alignment = TextAnchor.MiddleCenter };
            var r = new Rect(0, (1 - labelA) * Screen.height * .02f, Screen.width, Screen.height);
            st.normal.textColor = new Color(0, 0, 0, labelA * .7f); GUI.Label(new Rect(r.x + 3, r.y + 4, r.width, r.height), label, st);
            st.normal.textColor = new Color(.95f, .8f, .4f, labelA); GUI.Label(r, label, st);
        }
    }

    // test hooks: let -transshot switch real game state at the midpoints
    public partial class CardDungeon { internal void TransTestRun() => NewRun(); internal void TransTestFloor() => NextFloor(); internal void TransTestDead() => EndRun(false); }

    // -transshot: plays every transition over the real game and saves the frames
    class TransShot : MonoBehaviour
    {
        public string pre;
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSeconds(1); Time.captureFramerate = 30; int n = 0; var g = FindFirstObjectByType<CardDungeon>();
            System.Collections.IEnumerator Run() { do { ScreenCapture.CaptureScreenshot(pre + "_" + (n++).ToString("000") + ".png"); yield return null; } while (TransitionFx.Busy); }
            TransitionFx.Play(TransitionFx.Kind.Suits, g.TransTestRun); yield return Run();
            for (int k = 0; k < 300; k++) yield return null; // the debt contract plays at run start: wait it out
            TransitionFx.Play(TransitionFx.Kind.Cards, null, "e"); yield return Run();
            TransitionFx.Play(TransitionFx.Kind.Cards, null, "n"); yield return Run();
            TransitionFx.Play(TransitionFx.Kind.Chip, g.TransTestFloor, null, "FLOOR 2"); yield return Run();
            yield return null; Application.Quit();
        }
    }
}
