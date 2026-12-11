// Floor tile: one RGB mask per pattern, tinted per room. UVs come from world XZ, so meshes without UVs
// (Room3D floors) and big rooms built from several parts stay continuous with no seams.
// Mask: R = A/B mix (1 = felt, 0 = felt*_Dark), G = line, B = suit motif (drawn in the opposite tone).
Shader "CardDungeon/FloorTile"
{
    Properties
    {
        _Mask ("Pattern mask (RGB)", 2D) = "black" {}
        _Felt ("Felt colour (room felt)", Color) = (0.12, 0.42, 0.26, 1)
        _Dark ("Second tone = felt x", Range(0, 1)) = 0.45
        _LineColor ("Line colour (room line)", Color) = (0.91, 0.76, 0.35, 1)
        _LineStrength ("Line strength", Range(0, 1)) = 0.85
        _TileSize ("World units per texture repeat", Float) = 2
        _Glossiness ("Smoothness", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Mask;
        float _PixelMipBias; // global, 0 when unset
        fixed4 _Felt, _LineColor;
        half _Dark, _LineStrength, _TileSize, _Glossiness;
        struct Input { float3 worldPos; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 m = tex2Dbias(_Mask, float4(IN.worldPos.xz / _TileSize, 0, _PixelMipBias)).rgb; // global from PixelateFx: -1 keeps the low-res pixel look crisp (WebGL ignores Texture.mipMapBias)
            fixed3 a = _Felt.rgb, b = _Felt.rgb * _Dark;
            fixed3 c = lerp(lerp(b, a, m.r), lerp(a, b, m.r), m.b);
            o.Albedo = lerp(c, _LineColor.rgb, m.g * _LineStrength);
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
