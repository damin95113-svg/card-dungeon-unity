// Small opaque debris for DeathFx.cs: tumbling playing cards and casino chips.
// Vertex colour x texture with a fixed half-light so pieces read while they spin. Cards (_Back 1) show a red lattice back on the reverse side.
Shader "DeathFx/Debris"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Back ("Card back on the reverse side (0 off, 1 on)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Back;
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color; o.uv = v.texcoord.xy; o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv); clip(c.a - .5); c *= i.col;
                float3 n = normalize(i.n);
                if (_Back > .5 && facing < 0)
                {
                    n = -n;
                    float2 q = abs(i.uv - .5);
                    float lat = abs(step(.5, frac((i.uv.x + i.uv.y * 1.4) * 6)) - step(.5, frac((i.uv.x - i.uv.y * 1.4) * 6)));
                    c.rgb = (q.x > .42 || q.y > .445) ? fixed3(.96, .94, .9) : lerp(fixed3(.55, .08, .14), fixed3(.8, .17, .23), lat);
                }
                float l = .6 + .4 * saturate(dot(n, normalize(float3(.3, 1, -.45))));
                return fixed4(c.rgb * l, 1);
            }
            ENDCG
        }
    }
}
