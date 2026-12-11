// Dust puff particles where a spent card lands (ThrownCard3D.cs): soft alpha-blended disc times vertex colour, no texture.
Shader "ThrownCard3D/Puff"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target { float a = saturate(1 - length(i.uv * 2 - 1)); return fixed4(i.color.rgb, a * a * i.color.a); }
            ENDCG
        }
    }
}
