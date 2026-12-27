// Rounded box. uv0 = local position in px, uv1 = half size, radius, border px ; uv2 = border colour ; uv3 = glow px, shine, mode, value
Shader "GV/UIPanel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tex", 2D) = "white" {}
        _StencilComp ("", Float) = 8 _Stencil ("", Float) = 0 _StencilOp ("", Float) = 0
        _StencilWriteMask ("", Float) = 255 _StencilReadMask ("", Float) = 255 _ColorMask ("", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            sampler2D _MainTex; float4 _ClipRect;
            struct A { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float4 bc : TEXCOORD2; float4 g : TEXCOORD3; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float4 bc : TEXCOORD2; float4 g : TEXCOORD3; float4 w : TEXCOORD4; };
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; o.k = i.k; o.bc = i.bc; o.g = i.g; o.w = i.v; return o; }
            float box(float2 p, float2 b, float r) { float2 q = abs(p) - b + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
            half4 frag(V i) : SV_Target
            {
                float d = box(i.uv, i.k.xy, i.k.z);
                float aa = max(fwidth(i.uv.x), 0.0001) * 0.75;
                float inside = smoothstep(aa, -aa, d);
                float border = i.k.w > 0 ? smoothstep(-i.k.w - aa, -i.k.w + aa, d) : 0;
                float4 c = i.c, bc = i.bc;
                float2 uvn = i.uv / (i.k.xy * 2) + 0.5;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                bc.rgb = GammaToLinearSpace(bc.rgb);
                #endif
                if (i.g.z > 0.5) c *= tex2D(_MainTex, uvn);
                // soft highlight on the upper edge
                c.rgb += i.g.y * smoothstep(0.35, 1, uvn.y) * smoothstep(0, -10, d) * 0.25;
                float ba = border * bc.a;
                float3 rgb = lerp(c.rgb, bc.rgb, ba);
                float a = lerp(c.a, 1, ba) * inside;
                float3 pm = rgb * a;
                if (i.g.x > 0)
                {
                    float g = exp(-max(d, 0) / (i.g.x * 0.33)) * saturate(1 - d / i.g.x) * (1 - inside) * 0.55 * bc.a;
                    pm += bc.rgb * g; a += g * 0.35;
                }
                half4 r = half4(pm, saturate(a)) * i.g.w;
                #ifdef UNITY_UI_CLIP_RECT
                r *= UnityGet2DClipping(i.w.xy, _ClipRect);
                #endif
                return r;
            }
            ENDCG
        }
    }
}
