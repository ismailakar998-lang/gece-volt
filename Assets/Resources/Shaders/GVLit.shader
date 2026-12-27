Shader "GV/Lit"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash", Range(0,1)) = 0
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _EmisBoost ("Emission boost", Float) = 1
        _RimAmt ("Rim", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf GV addshadow finalcolor:fin vertex:vert nolightmap nodynlightmap nodirlightmap noforwardadd nometa
        #pragma target 3.0
        #include "GVCommon.cginc"
        fixed4 _Tint, _FlashColor; half _EmisBoost, _RimAmt;
        UNITY_INSTANCING_BUFFER_START(P)
            UNITY_DEFINE_INSTANCED_PROP(half, _Flash)
        UNITY_INSTANCING_BUFFER_END(P)
        struct Input { float4 color : COLOR; float2 em; float3 worldPos; float3 viewDir; float3 wn; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.em = v.texcoord.xy;
            o.wn = UnityObjectToWorldNormal(v.normal);
        }
        half4 LightingGV(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half nl = dot(s.Normal, lightDir);
            half wrap = saturate(nl * 0.75 + 0.25);
            half3 h = normalize(lightDir + viewDir);
            half sp = pow(saturate(dot(s.Normal, h)), 8 + s.Specular * 90) * s.Gloss;
            half4 c;
            c.rgb = (s.Albedo * wrap + sp * 0.9) * _LightColor0.rgb * atten;
            c.a = 1;
            return c;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 c = S2L(IN.color.rgb) * _Tint.rgb;
            o.Albedo = c * saturate(1.2 - IN.em.x);
            o.Gloss = IN.em.y;
            o.Specular = IN.em.y;
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3);
            o.Emission = c * IN.em.x * _EmisBoost + _GVRim.rgb * rim * _RimAmt * (0.3 + c) + _GVLightning.rgb * c;
        }
        void fin(Input IN, SurfaceOutput o, inout fixed4 color)
        {
            half fl = UNITY_ACCESS_INSTANCED_PROP(P, _Flash);
            color.rgb = lerp(color.rgb, _FlashColor.rgb * 1.6, fl);
            color.rgb = GVApplyFog(color.rgb, IN.worldPos);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
