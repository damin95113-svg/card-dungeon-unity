// Soft additive radial glow on a quad (no texture): colour x (1 - r)^_Falloff x _Intensity. Used behind roulette wheels.
Shader "CardDungeon/HaloAdditive"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.48, 0.78, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.35
        _Falloff ("Falloff", Range(0.5, 6)) = 2.2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color; half _Intensity, _Falloff;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                half k = pow(saturate(1 - length(i.uv)), _Falloff) * _Intensity;
                fixed4 c = fixed4(_Color.rgb * k, 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
}
