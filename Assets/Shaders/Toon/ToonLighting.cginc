// Shared toon lighting (Built-in RP surface shaders). Property names match Standard (_Color, _MainTex,
// _Glossiness, _Metallic) so a material can switch shader and keep its values and MaterialPropertyBlock tints.
#ifndef CD_TOON_LIGHTING
#define CD_TOON_LIGHTING

half _Steps, _StepSoft, _SpecSize, _SpecStrength, _RimStrength, _RimSize;
fixed4 _ShadowColor;

// Banded diffuse: light * shadow -> _Steps flat bands, _StepSoft widens each band edge.
inline half ToonBand(half lit)
{
    half x = saturate(lit) * _Steps;
    return (floor(x) + smoothstep(1 - _StepSoft, 1, frac(x))) / _Steps;
}

// Legacy lighting signature: the surface shader adds ambient (SH) itself and calls this per light.
inline fixed4 LightingToon(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
{
    half ndl = dot(s.Normal, lightDir);
    half band = ToonBand(ndl * atten);
    half3 diff = s.Albedo * lerp(_ShadowColor.rgb, 1, band);
    half3 h = normalize(lightDir + viewDir);
    half spec = smoothstep(1 - _SpecSize * 0.06, 1 - _SpecSize * 0.06 + 0.005, dot(s.Normal, h)) * s.Gloss * _SpecStrength * step(0.01, band);
    fixed4 c;
    c.rgb = (diff + spec) * _LightColor0.rgb;
    c.a = s.Alpha;
    return c;
}

// Rim on the outer silhouette (added as emission so it shows in shadow too, scaled by albedo).
inline half3 ToonRim(half3 albedo, half3 normal, half3 viewDir)
{
    half r = 1 - saturate(dot(normalize(viewDir), normal));
    return albedo * smoothstep(1 - _RimSize, 1 - _RimSize + 0.05, r) * _RimStrength;
}

#endif
