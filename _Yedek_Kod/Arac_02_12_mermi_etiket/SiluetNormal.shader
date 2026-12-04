// GECICI (sadece kopyada): SiluetCek icin gorus uzayi normali (_Mod 0) ya da dogrusal derinlik (_Mod 1)
Shader "Hidden/SiluetNormal"
{
    Properties
    {
        _Mod ("Mod", Float) = 0
        _Yakin ("Yakin", Float) = 0
        _Uzak ("Uzak", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Mod, _Yakin, _Uzak;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float z : TEXCOORD1; };
            V vert(A a)
            {
                V o;
                float3 w = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(w);
                o.n = TransformWorldToViewDir(TransformObjectToWorldNormal(a.n));
                o.z = -TransformWorldToView(w).z;
                return o;
            }
            half4 frag(V i, bool on : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n);
                if (!on) n = -n;
                if (_Mod > 0.5) { float d = saturate((i.z - _Yakin) / max(1e-4, _Uzak - _Yakin)); return half4(d, d, d, 1); }
                return half4(n * 0.5 + 0.5, 1);
            }
            ENDHLSL
        }
    }
}
