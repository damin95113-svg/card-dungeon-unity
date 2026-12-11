// Full-screen transition wipes (TransitionFx.cs). One quad, everything procedural.
// _P: 0 -> .5 covers the screen, .5 -> 1 uncovers it. _Kind: 0 portcullis, 1 iris, 2 lancets, 3 eclipse.
Shader "CardDungeon/TransitionWipe"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Overlay" }
        ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Kind, _P, _Aspect; float4 _Dir, _Center, _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

            static const float3 GOLD = float3(.91, .76, .35), RED = float3(.48, .08, .14), INK = float3(.07, .05, .08);
            float ease(float x) { x = saturate(x); return x * x * (3 - 2 * x); }
            // Distances are expressed in screen heights. Use the room's iron,
            // blood-glass and gilded stone motifs without temporary textures.
            float lineAt(float d, float width)
            {
                float px = 1.0 / _ScreenParams.y;
                return 1.0 - smoothstep(width, width + px, abs(d));
            }

            float3 tracery(float2 q)
            {
                float r = length(q);
                float a = atan2(q.y, q.x + .000001);
                float petal = abs(sin(6 * a));
                float rim = .154 + .137 * petal;
                float ring = min(abs(r - .309), abs(r - .322));
                float ribs = min(abs(r - rim), abs(r - (.064 + .081 * petal)));
                float3 c = INK * (.60 + .42 * saturate(1 - r));
                c += RED * (.16 + .21 * petal) * (1 - smoothstep(.28,.31,r));
                c += RED * .17 * (1 - smoothstep(.0,.016, ribs));
                c += GOLD * (.45 * lineAt(ring,.0014) + .34 * lineAt(ribs,.0012));
                c += GOLD * lineAt(r - .045,.002);
                float2 p = abs(q);
                float star = min(p.x + .20 * p.y, p.y + .26 * p.x);
                c += GOLD * (1 - smoothstep(.013,.016,star));
                return c;
            }

            // Pointed windows, leaded glass and frame mouldings.
            float3 glass(float2 q)
            {
                float2 p = abs(float2(frac(q.x / .166 + .5) - .5, q.y / .166));
                float arch = length(float2(p.x + .45, max(0, p.y - 1.63))) - .87;
                float seam = abs(frac(p.y + p.x) - .5);
                seam = min(seam, abs(frac(p.y - p.x) - .5));
                float light = saturate(-arch * 3.3) * (.36 + .64 * smoothstep(.01,.09,seam));
                float3 c = INK * .74 + RED * light * saturate(.64 - .13 * p.y);
                c += GOLD * (.38 * lineAt(arch * .166,.0017) + .15 * lineAt((arch + .08) * .166,.0009));
                float mask = smoothstep(.321,.327,length(q));
                return mask * c + (1 - mask) * tracery(q);
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_P <= 0 || _P >= 1) return 0;
                float2 q = (i.uv - .5) * float2(_Aspect, 1);
                bool closing = _P < .5;
                float phase = ease(closing ? _P * 2 : _P * 2 - 1);
                float coverage = closing ? phase : 1 - phase;
                float edge;
                if (_Kind < .5)
                {
                    float2 d = _Dir.xy;
                    float extent = dot(abs(d),float2(_Aspect,1));
                    float across = dot(q,float2(-d.y,d.x));
                    float teeth = abs(frac(across / .166 + .5) - .5);
                    float front = (phase - .5) * (extent + .34);
                    edge = (closing ? 1 : -1) * (front - dot(q,d) - .13 * teeth - .095 * abs(across) / max(1,_Aspect));
                }
                else if (_Kind < 1.5)
                {
                    float2 v = q - (_Center.xy - .5) * float2(_Aspect,1);
                    float radius = length(max(_Center.xy,1 - _Center.xy) * float2(_Aspect,1));
                    edge = length(v) - lerp(radius + .10,-.15,coverage)
                         + .029 * abs(sin(6 * atan2(v.y,v.x + .000001)));
                }
                else if (_Kind < 2.5)
                {
                    float col = floor(q.x / .166 + .5);
                    float stagger = .14 * sin(2.4 * col);
                    float arch = abs(frac(q.x / .166 + .5) - .5);
                    edge = (closing ? 1 : -1) * ((phase - .5) * 1.72 - q.y + stagger - .21 * arch);
                }
                else
                {
                    float a = frac(atan2(q.x,q.y + .000001) / 6.2831853);
                    edge = (closing ? 1 : -1) * ((phase * 1.18 - .09) - a) * max(.8, length(q) * 6.2831853);
                }
                if (edge < -.044) return 0;
                float3 c = glass(q);
                float heat = exp2(-abs(edge) * 86);
                float rim = lineAt(edge,.0028) + .54 * lineAt(edge - .015,.0012);
                c += RED * heat * 2.4 + GOLD * rim;
                if (_Kind >= .5 && _Kind < 1.5) c += _Tint.rgb * heat * .25;
                if (_Kind >= 2.5) c *= _Tint.rgb;
                float alpha = smoothstep(-.044,0,edge) * .52 + .48 * smoothstep(-.003,0,edge);
                return float4(c,alpha);
            }
            ENDCG
        }
    }
}

