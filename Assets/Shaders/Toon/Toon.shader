// Toon version of Standard for room/prop models. Same property names as Standard, so
// `mat.shader = Shader.Find("CardDungeon/Toon")` keeps colour, texture, smoothness and _Color property blocks.
Shader "CardDungeon/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness (highlight)", Range(0, 1)) = 0.5
        _Metallic ("Metallic (unused, kept for Standard compatibility)", Range(0, 1)) = 0
        _Steps ("Light bands", Range(1, 5)) = 2
        _StepSoft ("Band edge softness", Range(0.001, 0.5)) = 0.06
        _ShadowColor ("Shadow tint (x albedo)", Color) = (0.45, 0.38, 0.5, 1)
        _SpecSize ("Highlight size", Range(0, 1)) = 0.35
        _SpecStrength ("Highlight strength", Range(0, 1)) = 0.6
        _RimSize ("Rim size", Range(0, 1)) = 0.25
        _RimStrength ("Rim strength", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Toon fullforwardshadows
        #pragma target 3.0
        #include "ToonLighting.cginc"
        #include "../SeeThrough.cginc"
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; float4 screenPos; };

        void surf (Input IN, inout SurfaceOutput o)
        {
            SeeThroughClip(IN.worldPos, IN.screenPos.xy / max(IN.screenPos.w, 1e-5) * _ScreenParams.xy);
            fixed3 c = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Albedo = c;
            o.Gloss = _Glossiness;
            o.Emission = ToonRim(c, o.Normal, IN.viewDir);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
