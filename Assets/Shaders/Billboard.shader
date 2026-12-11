// Upright sprites and standing canvas shapes. Like Sprites/Default, but depth is tested as if the quad sat _Push world
// units closer to the camera, so a prop next to a character no longer cuts through the leaning billboard.
Shader "CardDungeon/Billboard"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Push ("Depth push toward camera (world units)", Float) = 0.7
        _ShadowCutoff ("Shadow alpha cutoff", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color; float _Push;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(a2v v)
            {
                v2f o;
                float3 vp = UnityObjectToViewPos(v.vertex.xyz);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                float4 pushed = mul(UNITY_MATRIX_P, float4(vp + float3(0, 0, _Push), 1)); // view space looks down -z
                o.pos.z = pushed.z / pushed.w * o.pos.w;
                o.color = v.color * _Color; o.uv = v.uv;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
        // Light-based shadows: alpha-clipped, no depth push. The renderer must have shadowCastingMode = On
        // (SpriteRenderer defaults to Off).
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
            sampler2D _MainTex; fixed4 _Color; float _ShadowCutoff;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; }; // sprites carry no normals
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; fixed a : TEXCOORD2; };
            v2f vert(a2v v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER(o) // no normal offset: sprite meshes have no normals
                o.uv = v.uv; o.a = v.color.a * _Color.a;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a * i.a - _ShadowCutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
