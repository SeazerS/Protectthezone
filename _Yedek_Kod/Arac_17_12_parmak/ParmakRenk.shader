// GECICI (sadece kopyada) 17.12: parmak pozu testinde her parmak kendi renginde, kameraya bakan yuz aydinlik (sekil net okunsun)
Shader "Hidden/ParmakRenk"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Girdi { float4 konum : POSITION; float3 normal : NORMAL; float4 renk : COLOR; };
            struct Ara { float4 konum : SV_POSITION; float4 renk : COLOR; float3 vn : TEXCOORD0; };
            Ara vert(Girdi g)
            {
                Ara o;
                o.konum = TransformObjectToHClip(g.konum.xyz);
                o.renk = g.renk;
                o.vn = TransformWorldToViewDir(TransformObjectToWorldNormal(g.normal));
                return o;
            }
            half4 frag(Ara i) : SV_Target
            {
                float3 n = normalize(i.vn);
                float l = 0.25 + 0.75 * saturate(n.z) + 0.15 * saturate(n.y);
                return half4(i.renk.rgb * l, 1);
            }
            ENDHLSL
        }
    }
}
