// Signed distance text and icons. uv0 atlas, uv1: x weight, y outline width, z glow, w softness
Shader "GV/UIFont"
{
    Properties
    {
        [PerRendererData] _MainTex ("Atlas", 2D) = "white" {}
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
            struct A { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float4 oc : TEXCOORD2; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float4 oc : TEXCOORD2; float4 w : TEXCOORD3; };
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; o.k = i.k; o.oc = i.oc; o.w = i.v; return o; }
            half4 frag(V i) : SV_Target
            {
                float s = tex2D(_MainTex, i.uv).r;            // 0.5 = centre line weight edge, grows inside
                float aa = max(fwidth(s) * 0.75, 0.002);
                float e = 0.5 - i.k.x;
                float face = smoothstep(e - aa, e + aa, s);
                float ol = i.k.y > 0.0001 ? smoothstep(e - i.k.y - aa, e - i.k.y + aa, s) : face;
                float gl = i.k.z > 0 ? pow(saturate((s - 0.05) / (e - 0.05)), 2.2) * i.k.z : 0;
                half4 fc = i.c;
                #ifndef UNITY_COLORSPACE_GAMMA
                fc.rgb = GammaToLinearSpace(fc.rgb);
                i.oc.rgb = GammaToLinearSpace(i.oc.rgb);
                #endif
                float a = fc.a;
                float oa = max(ol * i.oc.a, gl * (1 - ol));
                half3 orgb = lerp(fc.rgb, i.oc.rgb, ol);
                float alpha = face + oa * (1 - face);
                half3 rgb = fc.rgb * face + orgb * oa * (1 - face);
                half4 r = half4(rgb, alpha) * a;
                #ifdef UNITY_UI_CLIP_RECT
                r *= UnityGet2DClipping(i.w.xy, _ClipRect);
                #endif
                return r;
            }
            ENDCG
        }
    }
}
