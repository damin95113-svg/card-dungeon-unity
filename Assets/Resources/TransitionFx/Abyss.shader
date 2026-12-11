// One skybox pass. The screen-space silhouette stays behind the room during camera shake.
Shader "CardDungeon/Abyss"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(vertex);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float hash21(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031,.1030,.0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            // One cell per belfry. Its two narrow windows share the arch silhouette.
            float3 skyline(float3 sky, float2 uv, float side, float count, float offset, float depth)
            {
                float u = uv.x * count + offset;
                float h = hash21(float2(floor(u),offset));
                float x = abs(frac(u) - .5);
                float baseY = .025 + side * (.18 + .41 * h) - depth * .16;
                float y = (uv.y - baseY) * count * .56;
                float tower = max(.22 - x, min(.31 - x,.07 - abs(y)));
                float roof = (.28 - x) * (3.4 + h) - max(y,0);
                float peak = min(.018 - x,1.42 - y);
                float buttress = min(.08 - abs(x - .32),.34 - y - 5 * abs(x - .32));
                float body = max(max(min(tower,-y),roof),max(peak,buttress));
                float arch = .84 - .85 * sqrt(saturate(1 - 4 * (.5 - x) * (.5 - x)));
                body = max(body, -y - .78 - arch);
                float aa = max(.001,count / _ScreenParams.x);
                float mask = smoothstep(-aa, aa, body);
                float3 stone = lerp(float3(.108,.035,.066),float3(.036,.015,.038),depth);
                float slit = abs(x - .09);
                float window = min(.029 - slit, min(y + .62,-.16 - y - slit * 2.4));
                stone += float3(.49,.112,.035) * smoothstep(-aa,aa,window) * smoothstep(.4,.87,h);
                return lerp(sky,stone,mask);
            }

            float sparks(float2 uv, float t, float scale)
            {
                float2 p = uv * float2(1.78,1) * scale;
                p.y -= t;
                float2 cell = floor(p);
                float seed = hash21(cell);
                float2 f = frac(p) - .5;
                f.x += .22 * sin(t * 1.3 + seed * 38) + .28 * (seed - .5);
                f.y += (hash21(cell + 9.3) - .5) * .63;
                f.x += f.y * .31;
                f.y *= .54;
                float d = dot(f,f);
                return (1 - smoothstep(.00008,.0017,d) + .13 * exp2(-d * 77)) *
                       smoothstep(.56,.93,seed) * (.63 + .37 * sin(t * 2 + seed * 35));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float t = _Time.y;
                float side = smoothstep(.19,.52,abs(uv.x - .5));
                float haze = uv.y - .41 - .075 * sin(uv.x * 15 + t * .13)
                                          - .034 * sin(uv.x * 36 - t * .19);
                float3 c = float3(.046,.018,.053) + float3(.25,.034,.046) *
                           exp2(-haze * haze * 7) * (.32 + side);
                c = skyline(c,uv,side,23,.36,.13);
                c += float3(.115,.019,.015) * side * exp2(-19 * (uv.y - .23) * (uv.y - .23));
                c = skyline(c,uv,side,11,.68,.91);
                c += float3(.16,.027,.01) * side * exp2(-uv.y * 5.4);
                c += float3(.94,.375,.094) * side * (sparks(uv,t * .31,10) + .6 * sparks(uv,t * .23,19));
                c *= .74 + .26 * smoothstep(0,.12,min(uv.y,1 - uv.y));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = GammaToLinearSpace(c);
                #endif
                return half4(c,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
