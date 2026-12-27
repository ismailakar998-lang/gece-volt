#ifndef GV_COMMON
#define GV_COMMON
fixed4 _GVFog;          // rgb colour, a max amount
float4 _GVFogRange;     // x start, y end (distance ahead of the camera on z), z low altitude, w low altitude amount
fixed4 _GVRim;
float4 _GVLightning;    // rgb colour * strength : full scene flash

inline float3 S2L(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

inline float3 GVApplyFog(float3 col, float3 wpos)
{
    float d = wpos.z - _WorldSpaceCameraPos.z;
    float f = smoothstep(_GVFogRange.x, _GVFogRange.y, d) * _GVFog.a;
    return lerp(col, _GVFog.rgb, f);
}
inline float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
inline float vnoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x), lerp(hash21(i + float2(0,1)), hash21(i + float2(1,1)), f.x), f.y);
}
#endif
