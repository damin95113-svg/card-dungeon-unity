// Cel-shaded die for the dice poker screen (DicePokerFx.cs): bold ink outline (scaled hull, exact for a cube
// centred on its origin) and three flat tones from one fixed light. Unlit, so the dungeon's lights do not matter.
Shader "DicePokerFx/Dice"
{
    Properties
    {
        _MainTex ("Faces", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Ink ("Outline", Color) = (0.07,0.024,0.04,1)
        _Outline ("Outline width (part of the die)", Float) = 0.1
    }
    SubShader
    {
        // transparent queue only so sortingOrder places the dice between the table and the UI; they still write depth
        Tags { "Queue"="Transparent" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Cull Front ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Ink; float _Outline;
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(float4(v.xyz * (1 + _Outline), 1)); }
            fixed4 frag() : SV_Target { return fixed4(_Ink.rgb, 1); }
            ENDCG
        }
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float l = dot(normalize(i.n), normalize(float3(-0.35, 0.55, -0.75))); // light: up, left, towards the camera
                fixed3 tone = l > 0.45 ? fixed3(1, 1, 1) : l > -0.2 ? fixed3(0.78, 0.68, 0.74) : fixed3(0.55, 0.44, 0.56);
                return fixed4(tex2D(_MainTex, i.uv).rgb * _Color.rgb * tone, 1);
            }
            ENDCG
        }
    }
}
