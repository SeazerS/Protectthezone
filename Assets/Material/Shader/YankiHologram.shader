// yankı hologramı: kenar parlaması, tarama çizgileri, titreme, dilim kayması, aşağıdan yukarı belirme
Shader "Protect/Yanki Hologram"
{
    Properties
    {
        [HDR] _Renk ("Renk", Color) = (0.55, 1.4, 2.4, 1)
        _Alfa ("Alfa", Range(0, 1)) = 0.6
        _KenarGucu ("Kenar", Range(0.5, 8)) = 2.2
        _TaramaSikligi ("Tarama sikligi", Float) = 42
        _TaramaHizi ("Tarama hizi", Float) = 1.5
        _Titreme ("Titreme", Range(0, 1)) = 0.12
        _Bozulma ("Bozulma (dilim kaymasi)", Range(0, 1)) = 0.15
        _TabanY ("Taban Y", Float) = 0
        _Belirme ("Belirme", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Renk;
            float _Alfa, _KenarGucu, _TaramaSikligi, _TaramaHizi, _Titreme, _Bozulma, _TabanY, _Belirme;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dunya : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            float Hash(float n) { return frac(sin(n) * 43758.5453); }

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 dunya = mul(unity_ObjectToWorld, v.vertex).xyz;
                // bozuk sinyal: bazı yatay dilimler anlık yana kayıyor
                float dilim = floor(dunya.y * 9.0);
                float an = floor(_Time.y * 14.0);
                float kay = step(1.0 - _Bozulma * 0.3, Hash(dilim * 7.13 + an));
                dunya.xz += kay * (Hash(dilim * 1.7 + an * 3.1) - 0.5) * 0.14 * _Bozulma;
                o.dunya = dunya;
                o.pos = mul(UNITY_MATRIX_VP, float4(dunya, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float yuk = i.dunya.y - _TabanY;
                clip(_Belirme - yuk);
                float3 bakis = normalize(_WorldSpaceCameraPos - i.dunya);
                float kenar = pow(1 - saturate(abs(dot(normalize(i.normal), bakis))), _KenarGucu);
                float tarama = 0.6 + 0.4 * sin(i.dunya.y * _TaramaSikligi - _Time.y * _TaramaHizi * 6.2832);
                // yukarı kayan parlak bant
                float bant = smoothstep(0.9, 1.0, frac(i.dunya.y * 0.6 - _Time.y * 0.45));
                float titreme = 1 - _Titreme * Hash(floor(_Time.y * 20));
                // belirirken üst kenarda parlak çizgi
                float cizgi = saturate(1 - (_Belirme - yuk) * 8);
                float a = saturate((0.22 + kenar) * tarama * titreme * _Alfa + bant * _Alfa * 0.45 + cizgi);
                return fixed4(_Renk.rgb * (1 + cizgi * 2), a);
            }
            ENDCG
        }
    }
}
