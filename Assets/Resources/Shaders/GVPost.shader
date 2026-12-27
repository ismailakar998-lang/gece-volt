Shader "Hidden/GV/Post"
{
    Properties { _MainTex ("", 2D) = "" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex; float4 _MainTex_TexelSize; float4 _P; float4 _TintLo, _TintHi, _Hit; float _Vig, _Expo, _Sat, _Radial, _FadeAmt;
    float4 _FadeCol;
    struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
    V vert(appdata_img i) { V o; o.p = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
    half3 box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-d, d).xxyy;
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    half4 pre(V i) : SV_Target
    {
        half3 c = min(box(i.uv, 1), 12);
        half b = max(c.r, max(c.g, c.b));
        half k = _P.y;
        half s = clamp(b - _P.x + k, 0, 2 * k); s = s * s / (4 * k + 1e-4);
        c *= max(s, b - _P.x) / max(b, 1e-4);
        return half4(c, 1);
    }
    half4 down(V i) : SV_Target { return half4(box(i.uv, 1), 1); }
    half4 up(V i) : SV_Target { return half4(box(i.uv, 0.5) * _P.z, 1); }
    half3 aces(half3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
    half4 comp(V i) : SV_Target
    {
        float2 q = i.uv - 0.5;
        half3 c;
        if (_Radial > 0.001)
        {
            float2 d = q * _Radial * dot(q, q);
            c.r = tex2D(_MainTex, i.uv - d).r; c.g = tex2D(_MainTex, i.uv).g; c.b = tex2D(_MainTex, i.uv + d).b;
        }
        else c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_BloomTex, i.uv).rgb * _P.w;
        c = aces(c * _Expo);
        half l = dot(c, half3(0.3, 0.59, 0.11));
        c = lerp(l.xxx, c, _Sat);
        c *= lerp(_TintLo.rgb, _TintHi.rgb, smoothstep(0, 0.7, l));
        float v = dot(q * float2(1.0, 0.85), q * float2(1.0, 0.85));
        c *= 1 - smoothstep(0.10, 0.62, v) * _Vig;
        c = lerp(c, _Hit.rgb, saturate(_Hit.a * (0.04 + smoothstep(0.12, 0.62, v) * 0.85)));
        c = lerp(c, _FadeCol.rgb, _FadeAmt);
        return half4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment pre
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment down
            ENDCG }
        Pass { Blend One One CGPROGRAM
            #pragma vertex vert
            #pragma fragment up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment comp
            ENDCG }
    }
}
