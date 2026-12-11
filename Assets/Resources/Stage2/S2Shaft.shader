// Stage2Lighting.cs: additive light sheet (god ray) from a side window down to the floor. uv.x across, uv.y from window (0) to floor (1).
Shader "CardDungeon/S2Shaft"
{
    Properties
    {
        _Color ("Color", Color) = (1,.75,.45,1)
        _Soft ("Edge softness", Float) = .35
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Soft;
            struct appdata { float4 v : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; return o; }
            fixed4 frag (v2f i) : SV_Target // saturate: pow of a tiny negative gives NaN, which the HDR bloom smears into black blocks
            {
                float e = smoothstep(0, _Soft, i.uv.x) * smoothstep(0, _Soft, 1 - i.uv.x);
                float f = pow(saturate(1 - i.uv.y), 1.3) * smoothstep(0, .06, i.uv.y) + .25 * smoothstep(.75, 1, i.uv.y) * (1 - i.uv.y) * 4; // bright near the window, small pool where it lands
                float s = .7 + .3 * sin(i.uv.x * 37 + i.uv.y * 4 + _Time.y * .6) * sin(i.uv.x * 13 - _Time.y * .35); // drifting dust streaks
                return _Color * (e * f * s);
            }
            ENDCG
        }
    }
}
