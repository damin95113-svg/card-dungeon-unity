// Additive soft particle for the card pack screen: vertex colour times a procedural disc with a hot core (no texture).
Shader "PackFx/Spark"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv * 2 - 1), a = pow(saturate(1 - r), 2);
                return fixed4(i.color.rgb + a * a * .6, a * i.color.a);
            }
            ENDCG
        }
    }
}
