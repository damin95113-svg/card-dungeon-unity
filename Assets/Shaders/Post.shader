// Small post stack for the 3D camera (Built-in RP, OnRenderImage): soft bloom, warm grade, vignette. Driven by PostFx.cs.
Shader "Hidden/CardDungeon/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize;
    float _Threshold, _BloomAmt, _Vignette, _Warm, _Contrast, _Sat;
    half3 Box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * .25;
    }
    half4 Prefilter(v2f_img i) : SV_Target
    {
        half3 c = Box(i.uv, 1); half b = max(c.r, max(c.g, c.b));
        half k = saturate((b - _Threshold) / max(.25, _Threshold)); // soft knee: only the bright parts glow
        return half4(c * k * k, 1);
    }
    half4 Down(v2f_img i) : SV_Target { return half4(Box(i.uv, 1), 1); }
    half4 Up(v2f_img i) : SV_Target { return half4(Box(i.uv, .5), 1); }
    half4 Final(v2f_img i) : SV_Target
    {
        // Compress hot windows and fire before grading. Keep empty pixels black.
        float3 src = max(0, tex2D(_MainTex, i.uv).rgb);
        float peak = max(src.r, max(src.g, src.b));
        float3 baseColor = src / max(peak, .001);
        float3 glow = tex2D(_Bloom, i.uv).rgb;
        float hot = smoothstep(.8, 1.5, peak);
        float level = min(peak,.32) + .34 * (1 - exp(-1.9 * max(0,peak-.32)));
        level *= 1 - .32 * hot;
        float2 uv = i.uv - .5;
        float shade = 1 - min(.95, _Vignette * (.42 / .45)) * smoothstep(.14,.66,length(uv));
        float band = level * shade * 24;
        // User 2026-12-12: no hard light steps, keep the pixel feel. Chunky 4x4 ordered dither between the 24 levels:
        // gradients read smooth from a distance, up close they are pixel-art dots instead of contour lines.
        uint2 q = (uint2)(i.uv * _ScreenParams.xy / max(1, round(_ScreenParams.y / 540))) % 4;
        static const float B4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        float bayer = (B4[q.y * 4 + q.x] + .5) / 16;
        float v = floor(band + bayer) / 24;
        float3 hue = lerp(baseColor, dot(baseColor,float3(.299,.587,.114)).xxx,.32);
        float3 ink = hue * float3(.91 + _Warm,.74,.76) * v;
        ink += min(glow,.8) * (_BloomAmt / .22) * float3(.023,.011,.009) * saturate(peak*16);
        float gray = dot(ink, float3(.299,.587,.114));
        ink = lerp(gray.xxx, ink, _Sat / 1.06);
        return half4(saturate(ink * (_Contrast / 1.08)), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment Prefilter
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment Down
               ENDCG }
        Pass { Blend One One
               CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment Up
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment Final
               ENDCG }
    }
}

