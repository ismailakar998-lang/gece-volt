// River surface. uv.x = distance to the nearest bank, uv.y = unused
Shader "GV/Water"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.2,0.7,0.7,1)
        _Deep ("Deep", Color) = (0.02,0.1,0.2,1)
        _Foam ("Foam", Color) = (1,1,1,1)
        _Sky ("Sky reflection", Color) = (0.4,0.5,0.8,1)
        _Glint ("Glint", Color) = (1,0.9,0.7,1)
        _Flow ("Flow speed", Float) = 3
        _Scale ("Wave scale", Float) = 0.35
        _FoamW ("Foam width", Float) = 0.7
        _Lava ("Lava", Float) = 0
        _City ("City reflections", Float) = 0
        _NoiseTex ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Water finalcolor:fin vertex:vert nolightmap nodynlightmap nodirlightmap noforwardadd nometa
        #pragma target 3.0
        #include "GVCommon.cginc"
        fixed4 _Shallow, _Deep, _Foam, _Sky, _Glint; half _Flow, _Scale, _FoamW, _Lava, _City;
        sampler2D _NoiseTex;
        struct Input { float2 sd; float3 worldPos; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.sd = v.texcoord.xy; }
        half4 LightingWater(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half nl = saturate(dot(s.Normal, lightDir));
            half3 h = normalize(lightDir + viewDir);
            half sp = pow(saturate(dot(s.Normal, h)), 160) * s.Gloss;
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (nl * 0.75 + 0.25) * lerp(0.45, 1, atten) + _Glint.rgb * sp * atten * 3;
            c.a = 1;
            return c;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz * _Scale;
            float t = _Time.y * _Flow * _Scale;
            float2 warp = (tex2D(_NoiseTex, p * 0.11 + float2(0.02, 0.05) * t).rg - 0.5);
            float4 n1 = tex2D(_NoiseTex, p * 0.16 + float2(0, 0.16) * t + warp * 0.10);
            float4 n2 = tex2D(_NoiseTex, p * 0.37 + float2(0.05, 0.27) * t - warp * 0.12);
            float2 slope = (n1.ba - 0.5) * 1.1 + (n2.ba - 0.5) * 0.9;
            float hgt = n1.r * 0.6 + n2.r * 0.4;
            float d = IN.sd.x;
            if (_Lava > 0.5)
            {
                float2 q = IN.worldPos.xz * 0.055 + float2(0, 0.055) * _Time.y * _Flow;
                float a = tex2D(_NoiseTex, q + warp * 0.25).r, b = tex2D(_NoiseTex, q * 2.3 - warp * 0.2).r;
                float crust = abs(a - 0.5) * 2.0 * 0.75 + abs(b - 0.5) * 0.9;
                float hot = saturate(1 - crust * 1.9);
                hot = pow(hot, 1.6);
                hot = max(hot, smoothstep(_FoamW * 1.6, 0, d + (hgt - 0.5) * 0.8) * 0.9);
                o.Albedo = lerp(_Deep.rgb, _Shallow.rgb * 0.5, hot * 0.5);
                o.Emission = lerp(_Shallow.rgb * 0.12, _Shallow.rgb * 1.5, hot) + _Foam.rgb * pow(hot, 5) * 1.6;
                o.Emission *= 0.50;
                o.Normal = float3(0, 0, 1);
                o.Gloss = 0;
                return;
            }
            o.Normal = normalize(float3(slope.x, slope.y, 1.6));
            float depth = saturate(d / 4.5);
            float3 c = lerp(_Shallow.rgb, _Deep.rgb, sqrt(depth));
            c *= 0.82 + 0.4 * hgt;
            float fw = _FoamW * (0.55 + 0.45 * sin(_Time.y * 1.3 + IN.worldPos.z * 0.35)) + (n2.r - 0.45) * 1.1;
            float foam = smoothstep(fw + 0.12, fw - 0.12, d);
            float line2 = smoothstep(0.13, 0.02, abs(d - 1.15 - (n1.r - 0.5) * 1.4 - 0.25 * sin(_Time.y * 0.9 + IN.worldPos.z * 0.2))) * 0.42 * smoothstep(0.42, 0.62, n2.g * 0.6 + n1.a * 0.4);
            foam = saturate(foam + line2);
            float fres = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 2.2);
            float streak = smoothstep(0.62, 0.86, n1.g * 0.55 + n2.g * 0.5);
            o.Albedo = lerp(c, _Foam.rgb, foam);
            o.Emission = _Sky.rgb * (fres * 0.55 + streak * 0.018) * (1 - foam) + _GVLightning.rgb * 0.4;
            if (_City > 0)
            {
                // long vertical smears of neon light near the quays
                float cell = floor(IN.worldPos.z / 4.7 + (IN.sd.y > 0 ? 0.37 : 0));
                float side = step(0, IN.sd.y);
                float hh = hash21(float2(cell, side * 7 + 3));
                float hh2 = hash21(float2(cell + 41, side * 13 + 1));
                float3 neon = hh2 < 0.33 ? float3(1, 0.25, 0.6) : (hh2 < 0.66 ? float3(0.15, 0.8, 1) : float3(1, 0.65, 0.2));
                float zf = abs(frac(IN.worldPos.z / 4.7 + (IN.sd.y > 0 ? 0.37 : 0) + slope.y * 0.16) - 0.5) * 4.7;
                float reach = pow(saturate(1 - d / 3.6), 1.7) * smoothstep(0.0, 0.5, d + 0.3);     // gone before the middle, the two sides must not meet
                float rip = smoothstep(-0.15, 0.75, sin(IN.worldPos.z * 8.5 + slope.x * 9.0 + n1.r * 7.0 + _Time.y * 2.2));  // broken into ripples, not a cloud
                float m = step(0.35, hh) * reach * exp(-zf * zf * (1.3 + d * 0.9)) * rip * (0.45 + 0.9 * smoothstep(0.35, 0.65, n2.r));
                o.Emission += neon * m * _City * 1.5;
                // moonlight path
                o.Emission += _Glint.rgb * smoothstep(0.50, 0.95, n2.g * 0.6 + n1.r * 0.45) * smoothstep(1.0, 4.5, d) * 0.05;
            }
            o.Gloss = 1;
        }
        void fin(Input IN, SurfaceOutput o, inout fixed4 color) { color.rgb = GVApplyFog(color.rgb, IN.worldPos); }
        ENDCG
    }
    FallBack "Diffuse"
}
