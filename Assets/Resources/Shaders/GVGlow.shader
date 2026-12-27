// Additive glow. Mode 0: texture sprite, 1: charge strip chevrons, 2: ring
Shader "GV/Glow"
{
    Properties
    {
        _MainTex ("Tex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Boost ("Boost", Float) = 1
        _Mode ("Mode", Float) = 0
        _Len ("Length", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZT ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off Cull Off ZTest [_ZT]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_particles
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; float _Boost, _Mode, _Len;
            struct A { float4 v : POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = _Color * i.c;
                if (_Mode < 0.5) c *= tex2D(_MainTex, i.uv);
                else if (_Mode < 1.5)
                {
                    float x = abs(i.uv.x - 0.5) * 2;
                    float z = i.uv.y * _Len;
                    float ch = frac((z + x * 1.1) * 0.42 - _Time.y * 1.6);
                    float arrow = smoothstep(0.0, 0.12, ch) * smoothstep(0.55, 0.40, ch);
                    float edge = smoothstep(0.80, 0.90, x) * smoothstep(1.0, 0.95, x);
                    float ends = smoothstep(0, 0.6, z) * smoothstep(0, 0.6, _Len - z);
                    float body = smoothstep(1.0, 0.7, x);
                    c.a *= (arrow * body * 0.75 + edge * 1.2 + body * 0.20) * ends;
                }
                else
                {
                    float r = length(i.uv - 0.5) * 2;
                    c.a *= smoothstep(0.72, 0.9, r) * smoothstep(1.0, 0.92, r);
                }
                c.rgb *= _Boost;
                return c;
            }
            ENDCG
        }
    }
}
