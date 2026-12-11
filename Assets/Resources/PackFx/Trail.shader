// Card tail ribbon (CardTrail.cs): additive, vertex colour, soft edges across the width with a white-hot core line.
Shader "PackFx/Trail"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off Cull Off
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
                float e = saturate(1 - abs(i.uv.y * 2 - 1)); // 0 at the ribbon edges, 1 on the centre line
                float core = pow(e, 6);
                return fixed4(i.color.rgb + core * .7, (e * e * .7 + core * .5) * i.color.a);
            }
            ENDCG
        }
    }
}
