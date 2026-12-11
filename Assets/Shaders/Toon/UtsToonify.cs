using System.Collections.Generic;
using UnityEngine;

namespace CardDungeon
{
    // Standard -> Unity Toon Shader (UTS3, "Toon/Toon", Built-in RP). One call per spawned model:
    //   UtsToonify.Apply(go);            // props: outline on
    //   UtsToonify.Apply(roomGo, false); // walls: no outline (floor keeps CardDungeon/FloorTile)
    // Shade colours are derived from each material's own colour, so per-room colours carry over.
    // A _Color property block (WheelStandTint) is copied to _BaseColor/_1st/_2nd_ShadeColor at apply time.
    public static class UtsToonify
    {
        // look: 2 shade bands with a slightly cool/purple shadow, soft-ish edges, small hard highlight, faint rim
        public static Color Shade1 = new(.62f, .55f, .72f), Shade2 = new(.36f, .30f, .45f);
        public static float OutlineWorld = .02f; /* user 2026-12-12: not black, not bold */ //   // outline width in world units (bold test 2026-12-10; was .026, before that .018). UTS uses object space; scale is compensated
        public static bool OutlineAll = false; //       // bold test: walls get outlines too even when Apply(root, false). Revert = false
        public static float OutlineDark = .42f; //     // outline = base colour x this (coloured lines read cleaner than black)

        static readonly Dictionary<(Material, bool), Material> clones = new();
        static Shader uts;

        public static void Apply(GameObject root, bool outline = true)
        {
            outline |= OutlineAll;
            if (!uts) uts = Shader.Find("Toon/Toon");
            if (!uts) { Debug.LogWarning("UtsToonify: Toon/Toon not found (com.unity.toonshader installed? in Always Included Shaders?)"); return; }
            var mpb = new MaterialPropertyBlock();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SpriteRenderer) continue;
                var mats = r.sharedMaterials; bool any = false;
                float scale = r.transform.lossyScale.x;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!m || m.shader.name != "Standard") continue;
                    if (!clones.TryGetValue((m, outline), out var c)) clones[(m, outline)] = c = Make(m, outline);
                    mats[i] = c; any = true;
                }
                if (!any) continue;
                r.sharedMaterials = mats;
                if (outline)   // smoothed normals in UV3 so boxy meshes (slot machine, walls, doors) get a closed outline
                    if (r.TryGetComponent<MeshFilter>(out var mf)) ToonOutlineNormals.Bake(mf.sharedMesh); // not skinned meshes: UV3 is not skinned
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i].shader != uts) continue;
                    r.GetPropertyBlock(mpb, i);
                    bool tinted = mpb.HasColor("_Color");
                    if (tinted) SetColors(mpb, mpb.GetColor("_Color"));
                    if (outline) mpb.SetFloat("_Outline_Width", OutlineWorld / (.001f * Mathf.Max(scale, 1e-4f)));
                    if (tinted || outline) r.SetPropertyBlock(mpb, i);
                }
            }
        }

        static Material Make(Material src, bool outline)
        {
            // Clone a material ASSET (Resources/UtsToonTemplate*) instead of new Material(shader): the build only keeps
            // shader_feature variants (UTS_RP_BUILTIN etc.) that some material asset uses; otherwise players render magenta.
            var tpl = Resources.Load<Material>(outline ? "UtsToonTemplate" : "UtsToonTemplate_NoOutline");
            var m = tpl ? new Material(tpl) { name = src.name } : new Material(uts) { name = src.name };
            foreach (var k in new[] { "UTS_RP_BUILTIN", "_IS_CLIPPING_OFF", "_EMISSIVE_SIMPLE", "_OUTLINE_NML", "_IS_OUTLINE_CLIPPING_NO" }) m.EnableKeyword(k);
            float gloss = src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : .5f;
            var tex = src.mainTexture;
            if (tex) { m.SetTexture("_MainTex", tex); m.SetTexture("_1st_ShadeMap", tex); m.SetTexture("_2nd_ShadeMap", tex); }
            SetColors(m, src.color);
            m.SetFloat("_BaseColor_Step", .55f); m.SetFloat("_BaseShade_Feather", .06f);
            m.SetFloat("_ShadeColor_Step", .2f); m.SetFloat("_1st2nd_Shades_Feather", .08f);
            m.SetFloat("_Set_SystemShadowsToBase", 1); m.SetFloat("_Tweak_SystemShadowsLevel", 0);
            m.SetColor("_HighColor", Color.white * Mathf.Lerp(.15f, .6f, gloss)); m.SetFloat("_HighColor_Power", .04f + .06f * gloss);
            m.SetFloat("_RimLight", 1); m.SetColor("_RimLightColor", new Color(1f, .92f, .8f)); m.SetFloat("_RimLight_Power", .55f); m.SetFloat("_RimLight_FeatherOff", 0);
            m.SetFloat("_Outline_Width", outline ? 18 : 0);
            m.SetFloat("_Is_BlendBaseColor", 0);
            if (!outline) m.EnableKeyword("_DISABLE_OUTLINE");
            return m;
        }

        static void SetColors(Material m, Color c)
        {
            m.SetColor("_BaseColor", c); m.SetColor("_1st_ShadeColor", c * Shade1); m.SetColor("_2nd_ShadeColor", c * Shade2);
            m.SetColor("_Outline_Color", c * OutlineDark);
        }
        static void SetColors(MaterialPropertyBlock b, Color c)
        {
            b.SetColor("_BaseColor", c); b.SetColor("_1st_ShadeColor", c * Shade1); b.SetColor("_2nd_ShadeColor", c * Shade2);
            b.SetColor("_Outline_Color", c * OutlineDark);
        }
    }
}
