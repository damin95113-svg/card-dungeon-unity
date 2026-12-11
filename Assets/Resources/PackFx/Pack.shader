Shader "PackFx/Pack"
{
    Properties
    {
        _ColorA ("Main Colour (light)", Color) = (0.85,0.22,0.28,1)
        _ColorB ("Accent Colour (dark)", Color) = (0.25,0.05,0.10,1)
        _Gold ("Gold", Color) = (0.91,0.76,0.35,1)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Flash ("Flash", Range(0,1)) = 0
        _CutLo ("Cut Low", Float) = -1
        _CutHi ("Cut High", Float) = 2
        _Aspect ("Aspect (w/h)", Float) = 0.69
        _Sheen ("Sheen Phase", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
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

            fixed4 _ColorA, _ColorB, _Gold;
            float _Alpha, _Flash, _CutLo, _CutHi, _Aspect, _Sheen, _Seed;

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

            float hash11 (float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            // 1 inside a line of half-width w around dist == 0
            float lineMask (float dist, float w, float aa)
            {
                return 1.0 - smoothstep(w, w + aa, abs(dist));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float aaX = max(fwidth(uv.x), 1e-5);
                float aaY = max(fwidth(uv.y), 1e-5);
                float dx = min(uv.x, 1.0 - uv.x);
                float dy = min(uv.y, 1.0 - uv.y);

                // silhouette: straight sides, serrated top/bottom (16 teeth)
                float tooth = abs(frac(uv.x * 16.0) - 0.5) * 2.0 * 0.012;
                float sil = saturate((dy - tooth) / aaY) * saturate(dx / aaX);

                // metallic body gradient + foil wrinkles
                float g = uv.y + (uv.x - 0.5) * 0.15;
                float metal = 0.5 + 0.5 * sin(g * 5.0 + 0.6);
                float3 col = lerp(_ColorA.rgb * 0.55, _ColorA.rgb, metal);
                float wr = sin(uv.y * 23.0 + sin(uv.x * 4.0 + _Seed) * 1.5) * 0.5
                         + sin(uv.y * 41.0 + uv.x * 3.0 + _Seed * 2.0) * 0.5;
                col *= 1.0 + 0.07 * wr;

                // embossed diamond lattice
                float2 l = float2(uv.x * _Aspect, uv.y) * 14.0;
                float ld = min(abs(frac(l.x + l.y) - 0.5), abs(frac(l.x - l.y) - 0.5));
                col = lerp(col, _ColorB.rgb, (1.0 - smoothstep(0.02, 0.07, ld)) * 0.18);

                // label band with gold edge lines
                float band = smoothstep(0.40 - aaY, 0.40 + aaY, uv.y) * (1.0 - smoothstep(0.60 - aaY, 0.60 + aaY, uv.y));
                col = lerp(col, _ColorB.rgb, band);
                float gold = max(lineMask(uv.y - 0.40, 0.004, aaY), lineMask(uv.y - 0.60, 0.004, aaY));

                // diamond emblem outline (height units)
                float2 e = float2((uv.x - 0.5) * _Aspect, uv.y - 0.76);
                float ed = abs(e.x) + abs(e.y) - 0.13;
                gold = max(gold, lineMask(ed, 0.004, max(fwidth(ed), 1e-5)));

                // inner border near left/right edges
                gold = max(gold, lineMask(dx - 0.045, 0.003, aaX));
                col = lerp(col, _Gold.rgb, gold);

                // pillow shading
                col *= lerp(0.72, 1.0, smoothstep(0.0, 0.22, dx));

                // crimped strips (top/bottom 9%)
                float strip = 1.0 - smoothstep(0.09 - aaY, 0.09 + aaY, dy);
                float ridge = 0.5 + 0.5 * sin(uv.x * 301.6);
                col = lerp(col, _ColorA.rgb * (0.58 + 0.2 * ridge), strip);

                // moving sheen
                float sh = 1.0 - smoothstep(0.0, 0.15, abs(uv.x + uv.y * 0.5 - (frac(_Sheen) * 2.2 - 0.6)));
                col += sh * 0.35;

                // torn cut
                float t1 = abs(frac(uv.x * 7.0 + _Seed * 1.37) - 0.5) * 2.0;
                float t2 = abs(frac(uv.x * 19.0 + _Seed * 3.1) - 0.5) * 2.0;
                float hs = hash11(floor(uv.x * 31.0) + _Seed * 17.0);
                float jag = (t1 * 0.5 + t2 * 0.3 + hs * 0.2 - 0.5) * 0.036;
                float y = uv.y + jag;
                float cut = smoothstep(_CutLo, _CutLo + aaY, y) * (1.0 - smoothstep(_CutHi - aaY, _CutHi, y));
                float loOn = step(0.0, _CutLo) * step(_CutLo, 1.0);
                float hiOn = step(0.0, _CutHi) * step(_CutHi, 1.0);
                float paper = max(loOn * lineMask(y - _CutLo, 0.012 - aaY, aaY), hiOn * lineMask(y - _CutHi, 0.012 - aaY, aaY));
                col = lerp(col, float3(0.96, 0.93, 0.86), paper);

                col = lerp(col, float3(1.0, 0.96, 0.8), _Flash);
                return fixed4(saturate(col), sil * cut * _Alpha);
            }
            ENDCG
        }
    }
}
