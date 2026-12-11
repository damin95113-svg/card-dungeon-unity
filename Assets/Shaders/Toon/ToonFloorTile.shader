// Toon-lit version of CardDungeon/FloorTile: same properties and world-XZ mapping (Textures/FloorTiles/README.md).
Shader "CardDungeon/ToonFloorTile"
{
    Properties
    {
        _Mask ("Pattern mask (RGB)", 2D) = "black" {}
        _Felt ("Felt colour (room felt)", Color) = (0.12, 0.42, 0.26, 1)
        _Dark ("Second tone = felt x", Range(0, 1)) = 0.45
        _LineColor ("Line colour (room line)", Color) = (0.91, 0.76, 0.35, 1)
        _LineStrength ("Line strength", Range(0, 1)) = 0.85
        _TileSize ("World units per texture repeat", Float) = 2
        _Glossiness ("Smoothness (highlight)", Range(0, 1)) = 0.15
        _Steps ("Light bands", Range(1, 5)) = 2
        _StepSoft ("Band edge softness", Range(0.001, 0.5)) = 0.06
        _ShadowColor ("Shadow tint (x albedo)", Color) = (0.45, 0.38, 0.5, 1)
        _SpecSize ("Highlight size", Range(0, 1)) = 0
        _SpecStrength ("Highlight strength", Range(0, 1)) = 0
        _RimSize ("Rim size", Range(0, 1)) = 0
        _RimStrength ("Rim strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Toon fullforwardshadows
        #pragma target 3.0
        #include "ToonLighting.cginc"
        sampler2D _Mask;
        float _PixelMipBias; // global, 0 when unset
        fixed4 _Felt, _LineColor;
        half _Dark, _LineStrength, _TileSize, _Glossiness;
        struct Input { float3 worldPos; };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 m = tex2Dbias(_Mask, float4(IN.worldPos.xz / _TileSize, 0, _PixelMipBias)).rgb; // global from PixelateFx: -1 keeps the low-res pixel look crisp (WebGL ignores Texture.mipMapBias)
            fixed3 a = _Felt.rgb, b = _Felt.rgb * _Dark;
            fixed3 c = lerp(lerp(b, a, m.r), lerp(a, b, m.r), m.b);
            o.Albedo = lerp(c, _LineColor.rgb, m.g * _LineStrength);
            o.Gloss = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
