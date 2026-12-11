Shader "PackFx/Foil"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Rainbow ("Rainbow", Range(0,1)) = 0
        _Strength ("Strength", Range(0,1)) = 0
        _Sparkle ("Sparkle", Range(0,1)) = 0
        _Sweep ("Sweep", Float) = -1
        _Tilt ("Tilt", Vector) = (0,0,0,0)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Aspect ("Aspect (w/h)", Float) = 0.717
        _Radius ("Corner Radius", Float) = 0.055
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha // a translucent film: additive would only wash out the pale card faces
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Tint;
            float _Rainbow, _Strength, _Sparkle, _Sweep, _Alpha, _Aspect, _Radius;
            float4 _Tilt;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash21 (float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                // rounded-rect mask, in card-height units
                float2 hs = float2(_Aspect, 1.0) * 0.5;
                float2 q = abs((uv - 0.5) * float2(_Aspect, 1.0)) - hs + _Radius;
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _Radius;
                float mask = saturate(-d / max(fwidth(d), 1e-5));

                // diagonal coordinate shifted by tilt
                float diag = uv.x * 1.3 + uv.y * 0.8 + _Tilt.x * 1.5 + _Tilt.y * 1.0;
                float band = smoothstep(0.1, 0.9, 0.5 + 0.5 * sin(diag * 12.566));

                // rainbow hue
                float hue = frac(diag + _Time.y * 0.05);
                float3 rainbow = saturate(abs(frac(hue + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
                float3 foilCol = _Tint.rgb * lerp(float3(1.0, 1.0, 1.0), rainbow, _Rainbow);
                float foil = _Strength * (0.4 + 0.6 * band);

                // glitter
                float2 g = uv * float2(40.0, 56.0);
                float2 id = floor(g);
                float h = hash21(id);
                float h2 = hash21(id + 17.3);
                float pt = 1.0 - smoothstep(0.0, 0.35, length(frac(g) - 0.5));
                float tw = sin(_Time.y * (2.0 + h * 4.0) + h * 6.2832 + dot(_Tilt.xy, float2(9.0, 7.0)) * (1.0 + h2 * 2.0));
                float spark = _Sparkle * pt * pow(saturate(tw), 6.0) * step(0.6, h2);

                // travelling shine band
                float sw = 1.0 - smoothstep(0.0, 0.12, abs(uv.x + uv.y * 0.35 - (_Sweep * 1.6 - 0.3)));

                float3 add = foilCol * foil + float3(1.0, 1.0, 1.0) * (spark + sw);
                float inten = max(add.r, max(add.g, add.b));
                float3 col = add / max(inten, 1e-4);
                return fixed4(col, saturate(inten) * mask * _Alpha);
            }
            ENDCG
        }
    }
}
