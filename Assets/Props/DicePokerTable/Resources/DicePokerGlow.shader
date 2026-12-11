// Outer glow for interactable dice: an additive shell pushed out along the normals (back faces only), brightest at the
// die's silhouette and fading to nothing at the shell edge. Colour/brightness come from _Color (DicePokerTable pulses it).
Shader "CardDungeon/DicePokerGlow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.82, 0.4, 1)
        _Width ("Width (world)", Float) = 0.18
        _Power ("Falloff", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Cull Front ZWrite Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Width, _Power;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            v2f vert (appdata_base i)
            {
                v2f o; float3 n = UnityObjectToWorldNormal(i.normal);
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz + n * _Width;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1)); o.n = n; o.v = _WorldSpaceCameraPos - wp; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float f = pow(saturate(abs(dot(normalize(i.n), normalize(i.v)))), _Power);
                return float4(_Color.rgb * f, 1);
            }
            ENDCG
        }
    }
}
