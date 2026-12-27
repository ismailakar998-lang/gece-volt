// Alpha blended unlit, used by smoke, shadows and danger zones
Shader "GV/Alpha"
{
    Properties
    {
        _MainTex ("Tex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Mode ("0 tex, 1 rect zone, 2 circle zone", Float) = 0
        _Fill ("Fill", Range(0,1)) = 0
        _Size ("Size", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color; float _Mode, _Fill; float4 _Size;
            struct A { float4 v : POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = _Color * i.c;
                if (_Mode < 0.5) return c * tex2D(_MainTex, i.uv);
                float2 q = (i.uv - 0.5) * 2;
                float blink = 0.75 + 0.25 * sin(_Time.y * (10 + 22 * _Fill));
                if (_Mode < 1.5)
                {
                    float2 m = (1 - abs(q)) * _Size.xy * 0.5;      // distance to edges in units
                    float e = min(m.x, m.y);
                    float edge = smoothstep(0.16, 0.08, e);
                    float fill = step(abs(q.x), _Fill);
                    float hatch = step(0.5, frac((i.uv.x * _Size.x + i.uv.y * _Size.y) * 0.55 - _Time.y * 0.8));
                    c.a *= saturate(edge * 0.95 + (0.26 + 0.14 * hatch + fill * 0.34) * blink);
                    c.rgb = lerp(c.rgb, 1, edge * 0.55);
                }
                else
                {
                    float r = length(q);
                    if (r > 1) discard;
                    float w = 0.12 / (_Size.x * 0.5);
                    float edge = smoothstep(1 - w * 1.8, 1 - w, r);
                    float fill = step(r, _Fill);
                    float cross1 = step(min(abs(q.x), abs(q.y)), w * 0.35) * step(r, 0.45);
                    c.a *= saturate(edge * 0.95 + cross1 * 0.7 + (0.30 + fill * 0.38) * blink);
                    c.rgb = lerp(c.rgb, 1, saturate(edge + cross1) * 0.55);
                }
                return c;
            }
            ENDCG
        }
    }
}
