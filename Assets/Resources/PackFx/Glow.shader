Shader "PackFx/Glow"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Shape ("Shape (0 disc, 1 ring, 2 rays, 3 rect halo)", Float) = 0
        _P1 ("P1", Float) = 0.5
        _P2 ("P2", Float) = 0.1
        _Spin ("Spin (radians)", Float) = 0
        _Dst ("Dst blend (1 additive, 10 alpha: soft shadows)", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha [_Dst]
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Alpha, _Shape, _P1, _P2, _Spin;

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

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float inten = 0.0;

                if (_Shape < 0.5)
                {
                    inten = pow(saturate(1.0 - r), 1.0 + _P1 * 4.0);
                }
                else if (_Shape < 1.5)
                {
                    inten = (1.0 - smoothstep(0.0, max(_P2, 1e-4), abs(r - _P1))) * saturate((1.0 - r) * 10.0);
                }
                else if (_Shape < 2.5)
                {
                    // integer angular frequencies so there is no seam at +-pi
                    float ang = atan2(p.y, p.x + 1e-6);
                    float a1 = ang + _Spin;
                    float a2 = ang - _Spin * 0.5;
                    float l1 = saturate(0.5 + 0.5 * (sin(a1 * 14.0) * 0.6 + sin(a1 * 5.0) * 0.4));
                    float l2 = saturate(0.5 + 0.5 * (sin(a2 * 9.0) * 0.6 + sin(a2 * 4.0) * 0.4));
                    float sharp = 1.0 + max(_P1, 0.0) * 6.0;
                    float rays = max(pow(l1, sharp), 0.6 * pow(l2, sharp));
                    inten = rays * pow(saturate(1.0 - r), 1.5) * smoothstep(0.0, 0.15, r);
                }
                else
                {
                    float2 hs = float2(_P1, _P2);
                    float rad = 0.12 * min(_P1, _P2);
                    float2 q = abs(p) - hs + rad;
                    float d = max(length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - rad, 0.0);
                    inten = exp(-d * 6.0) * (1.0 - smoothstep(max(_P1, _P2), 1.0, max(abs(p.x), abs(p.y))));
                }

                return fixed4(_Color.rgb, saturate(inten) * _Color.a * _Alpha);
            }
            ENDCG
        }
    }
}
