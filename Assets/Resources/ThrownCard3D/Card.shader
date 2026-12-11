// Thrown cards (ThrownCard3D.cs): one dynamic mesh holds every flying card. Two-sided: face art on the front, card back
// behind (VFACE). Vertex colour: r = 1 hearts face / 0 spades face, a = alpha. Unlit like the sprites, plus a small
// glint when the wobbling card catches the light (goes over 1, so the bloom picks it up). Casts alpha-clipped shadows.
Shader "ThrownCard3D/Card"
{
    Properties
    {
        _FrontS ("Spades face", 2D) = "white" {}
        _FrontH ("Hearts face", 2D) = "white" {}
        _Back ("Back", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+60" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _FrontS, _FrontH, _Back;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; };
            v2f vert(appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.color = v.color;
                o.n = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o;
            }
            fixed4 frag(v2f i, float face : VFACE) : SV_Target
            {
                fixed4 c = face > 0 ? lerp(tex2D(_FrontS, i.uv), tex2D(_FrontH, i.uv), i.color.r) : tex2D(_Back, float2(1 - i.uv.x, i.uv.y));
                c.a *= i.color.a; clip(c.a - .02);
                float3 n = normalize(i.n) * (face > 0 ? 1 : -1), V = normalize(_WorldSpaceCameraPos - i.wp);
                float g = pow(saturate(dot(reflect(-V, n), normalize(float3(-.35, .8, -.5)))), 24); // glint toward a fixed key direction
                c.rgb = c.rgb * (.92 + .12 * n.y) + g * .55;
                return c;
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _Back;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; fixed a : TEXCOORD2; };
            v2f vert(appdata_full v) { v2f o; TRANSFER_SHADOW_CASTER(o) o.uv = v.texcoord.xy; o.a = v.color.a; return o; }
            float4 frag(v2f i) : SV_Target { clip(tex2D(_Back, i.uv).a * i.a - .5); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
