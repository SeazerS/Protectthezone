// Karantina Sokagi gunduz gokyuzu: tepe -> ufuk gradyani, sahnedeki gunes isiginin yonunu izleyen gunes diski ve
// halesi (GokyuzuGunesi bileseni _KarantinaGunesYonu'nu verir), seyrek ve dagnik bulutlar (prosedurel, ruzgarla kayar),
// ufukta sis rengine karisan duman pusu. Gunes alcaldikca gunes tarafindaki ufuk isinir (gun dogumu / batimi).
// GeceGunduzSistemi _Exposure ile parlakligi ayarlar.
Shader "Karantina/Gokyuzu Gunduz"
{
    Properties
    {
        _UstRenk ("Tepe rengi", Color) = (0.30, 0.43, 0.60, 1)
        _UfukRenk ("Ufuk rengi", Color) = (0.80, 0.76, 0.68, 1)
        _AltRenk ("Ufuk alti", Color) = (0.46, 0.45, 0.43, 1)
        _AlcakGunesRenk ("Alcak gunes ufku", Color) = (0.98, 0.56, 0.28, 1)
        _GunesRengi ("Gunes", Color) = (1, 0.92, 0.78, 1)
        _GunesBoyutu ("Gunes diski", Range(0.0002, 0.01)) = 0.0011
        _GunesHalesi ("Gunes halesi", Range(0, 4)) = 1.1
        _BulutRengi ("Bulut", Color) = (0.97, 0.95, 0.92, 1)
        _BulutGolge ("Bulut alti", Color) = (0.55, 0.56, 0.60, 1)
        _BulutKapsama ("Bulut kapsama", Range(0, 1)) = 0.36
        _BulutYumusaklik ("Bulut yumusakligi", Range(0.02, 0.5)) = 0.17
        _BulutOlcek ("Bulut olcegi", Float) = 1.5
        _BulutHizi ("Bulut hizi", Float) = 0.006
        _Pus ("Ufuk pusu", Range(0, 1)) = 0.7
        _SisUyumu ("Ufuk sis rengine", Range(0, 1)) = 0.55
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

            fixed4 _UstRenk, _UfukRenk, _AltRenk, _AlcakGunesRenk, _GunesRengi, _BulutRengi, _BulutGolge;
            float _GunesBoyutu, _GunesHalesi, _BulutKapsama, _BulutYumusaklik, _BulutOlcek, _BulutHizi, _Pus, _SisUyumu, _Exposure;
            float4 _KarantinaGunesYonu;   // gunese dogru birim yon (dunya)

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
                    p = p * 2.03 + float2(17.1, 9.2);
                    a *= 0.5;
                }
                return s;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.yon);
                float3 g = _KarantinaGunesYonu.xyz;
                g = dot(g, g) > 0.0001 ? normalize(g) : float3(0, 1, 0);
                float yuk = d.y;
                float cg = dot(d, g);

                // ufuk: gunes alcakken gunes tarafinda isinir; sis rengine yaklasir (uzak binalar gokle kaynassin)
                float2 yatayD = normalize(d.xz + 1e-5), yatayG = normalize(g.xz + 1e-5);
                float gunesTarafi = saturate(dot(yatayD, yatayG) * 0.5 + 0.5);
                float alcak = saturate(1 - g.y * 3.2);
                float3 ufuk = lerp(_UfukRenk.rgb, _AlcakGunesRenk.rgb, alcak * gunesTarafi * gunesTarafi);
                ufuk = lerp(ufuk, unity_FogColor.rgb, _SisUyumu);
                float3 gok = lerp(ufuk, _UstRenk.rgb, pow(saturate(yuk), 0.5));
                if (yuk < 0) gok = lerp(ufuk, _AltRenk.rgb, saturate(-yuk * 5));

                // gunes: disk + iki katmanli hale
                float disk = smoothstep(1 - _GunesBoyutu, 1 - _GunesBoyutu * 0.5, cg);
                float hale = pow(saturate(cg), 256) * 1.2 + pow(saturate(cg), 24) * 0.35 + pow(saturate(cg), 4) * 0.12;
                float3 gunes = _GunesRengi.rgb * (disk * 14 + hale * _GunesHalesi);

                // bulutlar: ust yarikureyi bir duzleme izdusur (ufka dogru sikisir), alan bukmeli fbm
                float bulutA = 0;
                float3 bulut = 0;
                if (yuk > 0)
                {
                    float2 uv = d.xz / (yuk + 0.12) * _BulutOlcek + float2(1, 0.35) * _Time.y * _BulutHizi;
                    float n = fbm(uv + fbm(uv * 0.5 + 3.1) * 0.7);
                    float esik = 1 - _BulutKapsama;
                    float k = smoothstep(esik - _BulutYumusaklik, esik + _BulutYumusaklik, n);
                    float yogun = smoothstep(esik, 1.05, n);
                    float kenar = pow(saturate(cg * 0.5 + 0.5), 5);
                    bulut = lerp(_BulutRengi.rgb, _BulutGolge.rgb, yogun * 0.85) + _GunesRengi.rgb * kenar * 0.4;
                    bulut = lerp(bulut, ufuk, saturate(1 - yuk * 5) * 0.75);
                    bulutA = k * saturate(yuk * 7);
                }

                float3 renk = gok + gunes * (1 - bulutA * 0.92);
                renk = lerp(renk, bulut, bulutA);
                // ufuk bandi pusu
                renk = lerp(renk, ufuk, exp(-abs(yuk) * 9) * _Pus);
                return fixed4(renk * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
