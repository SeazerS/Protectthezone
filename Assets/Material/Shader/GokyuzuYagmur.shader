// yağmurlu akşam: kapalı, akan bulutlar, ufukta sönen akşam kızıllığı, şimşekte bulutlar aydınlanır
Shader "Karantina/Gokyuzu Yagmur"
{
    Properties
    {
        _UstRenk ("Tepe rengi", Color) = (0.045, 0.052, 0.066, 1)
        _UfukRenk ("Ufuk rengi", Color) = (0.11, 0.125, 0.15, 1)
        _BulutAcik ("Bulut acik", Color) = (0.15, 0.165, 0.19, 1)
        _BulutKoyu ("Bulut koyu", Color) = (0.03, 0.034, 0.042, 1)
        _AksamRengi ("Aksam kizilligi", Color) = (0.42, 0.13, 0.06, 1)
        _AksamGucu ("Kizillik gucu", Range(0, 3)) = 1
        _BulutOlcek ("Bulut olcegi", Float) = 1.1
        _BulutHizi ("Bulut hizi", Float) = 0.012
        _SisUyumu ("Ufuk sis rengine", Range(0, 1)) = 0.75
        _SimsekRengi ("Simsek", Color) = (0.62, 0.7, 0.95, 1)
        _Simsek ("Simsek (kod)", Float) = 0
        _SimsekYonu ("Simsek yonu (kod)", Vector) = (0, 0.6, 0.8, 0)
        _Exposure ("Parlaklik", Range(0, 4)) = 1
        _Rotation ("Donus (GeceGunduzSistemi)", Range(0, 360)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _UstRenk, _UfukRenk, _BulutAcik, _BulutKoyu, _AksamRengi, _SimsekRengi;
            float _AksamGucu, _BulutOlcek, _BulutHizi, _SisUyumu, _Simsek, _Exposure, _Rotation;
            float4 _SimsekYonu, _KarantinaGunesYonu;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 yon : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.yon = v.vertex.xyz;
                return o;
            }

            float karma(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float gurultu(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = karma(i), b = karma(i + float2(1, 0)), c = karma(i + float2(0, 1)), d = karma(i + float2(1, 1));
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    s += a * gurultu(p);
                    p = p * 2.07 + float2(17.1, 9.2);
                    a *= 0.5;
                }
                return s;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.yon);
                float yuk = d.y;
                float3 ufuk = lerp(_UfukRenk.rgb, unity_FogColor.rgb, _SisUyumu);

                // akşamın kalanı: ışığın geldiği yönde ufka yapışık sönük kızıllık
                float3 g = _KarantinaGunesYonu.xyz;
                float2 gy = dot(g.xz, g.xz) > 1e-4 ? normalize(g.xz) : float2(0, 1);
                float taraf = saturate(dot(normalize(d.xz + 1e-5), gy) * 0.5 + 0.5);
                float kizil = pow(taraf, 6) * exp(-max(yuk, 0) * 7) * _AksamGucu;

                float3 renk = lerp(ufuk, _UstRenk.rgb, pow(saturate(yuk), 0.45));
                if (yuk < 0) renk = ufuk;

                float bulutAg = 0;
                if (yuk > -0.02)
                {
                    float y = max(yuk, 0) + 0.09;
                    float2 uv = d.xz / y * _BulutOlcek;
                    float t = _Time.y * _BulutHizi;
                    float n = fbm(uv + float2(t, t * 0.4) + fbm(uv * 0.6 - t * 0.5) * 0.9);
                    float n2 = fbm(uv * 2.3 + float2(t * 1.7, -t));
                    bulutAg = saturate(n * 1.25 - 0.18);
                    float3 bulut = lerp(_BulutAcik.rgb, _BulutKoyu.rgb, smoothstep(0.25, 0.85, bulutAg));
                    bulut *= 0.85 + 0.3 * n2;
                    // ufka doğru bulut sise karışır
                    float kat = saturate(yuk * 4);
                    renk = lerp(renk, bulut, kat * 0.92);
                }

                // kızıllık bulut aralarından daha çok sızar
                renk += _AksamRengi.rgb * kizil * (1.15 - bulutAg * 0.7);

                // şimşek: çakan yöndeki bulutlar içten yanar
                if (_Simsek > 0.001)
                {
                    float3 sy = normalize(_SimsekYonu.xyz + 1e-5);
                    float yakin = pow(saturate(dot(d, sy) * 0.5 + 0.5), 10);
                    float ic = (1.1 - bulutAg) * 0.6 + 0.4;
                    renk += _SimsekRengi.rgb * _Simsek * (0.12 + yakin * 1.6) * ic * saturate(yuk * 3 + 0.3);
                }

                return fixed4(renk * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
