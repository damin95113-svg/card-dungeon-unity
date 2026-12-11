// CardDungeon/Toon + inverted-hull outline. Use for props (slot, chips, roulette table, wheel stand).
// Outline pushes along smoothed normals in UV3 when present (ToonOutlineNormals.Bake), else the mesh normal;
// meshes with split (flat) normals and no UV3 get small gaps at hard corners.
Shader "CardDungeon/ToonOutline"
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
        _OutlineColor ("Outline colour", Color) = (0.06, 0.03, 0.02, 1)
        _OutlineWidth ("Outline width (world units)", Range(0, 0.1)) = 0.035
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "../SeeThrough.cginc"
            fixed4 _OutlineColor;
            half _OutlineWidth;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float3 smooth : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) float3 wp : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 n = dot(v.smooth, v.smooth) > 0.01 ? v.smooth : v.normal;
                float3 pv = UnityObjectToViewPos(v.vertex.xyz);
                float3 nv = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, n));
                pv += nv * _OutlineWidth;               // view space = world units, independent of object scale
                o.pos = mul(UNITY_MATRIX_P, float4(pv, 1));
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                SeeThroughClip(i.wp, i.pos.xy);
                fixed4 c = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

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
