// See-through circles: an occluder pixel that is IN FRONT of a character and inside that character's circle
// is dithered away, so props/walls turn semi-transparent around anyone standing behind them.
// Fed from C# (SeeThrough.cs): up to 8 characters, world centre + world radius. Unset globals = no effect.
#ifndef CD_SEETHROUGH
#define CD_SEETHROUGH
#include "UnityCG.cginc"

float4 _SeeThrough[8];   // xyz = character centre (world), w = circle radius (world units at the character)
float _SeeThroughCount;  // how many entries are live
float _SeeThroughCut;    // 0..1: share of occluder pixels removed at the circle centre (0 = off)
float _SeeThroughIgnore; // per-renderer (property block): 1 = the character itself, never dithered by its own circle

// wp: fragment world position, pixel: fragment pixel coords (SV_Position.xy or screenPos * _ScreenParams).
inline void SeeThroughClip(float3 wp, float2 pixel)
{
    if (_SeeThroughCount < 0.5 || _SeeThroughCut <= 0 || _SeeThroughIgnore > 0.5) return;
    float3 fv = mul(UNITY_MATRIX_V, float4(wp, 1)).xyz;     // view space: camera looks down -Z
    float fade = 0;
    for (int k = 0; k < 8; k++)
    {
        if (k >= (int)_SeeThroughCount) break;
        float3 cv = mul(UNITY_MATRIX_V, float4(_SeeThrough[k].xyz, 1)).xyz;
        if (fv.z <= cv.z + 0.05) continue;                    // not in front of the character
        float2 p = fv.xy * (cv.z / fv.z);                      // project onto the character's depth plane
        float d = length(p - cv.xy) / _SeeThrough[k].w;
        fade = max(fade, smoothstep(1.0, 0.7, d));             // soft rim
    }
    // 4x4 ordered dither: stays opaque-queue (no sorting issues), shadows untouched
    const float4x4 B = float4x4(0, 8, 2, 10,  12, 4, 14, 6,  3, 11, 1, 9,  15, 7, 13, 5);
    uint2 q = (uint2)pixel % 4;
    float t = (B[q.y][q.x] + 0.5) / 16;
    clip(t - fade * _SeeThroughCut);
}
#endif
