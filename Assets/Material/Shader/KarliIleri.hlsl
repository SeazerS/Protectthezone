// 02.12 kis: Lit ileri gecisi + kar ortusu. Yukari bakan yuzey (yol, cati, araba, bariyer) karla kaplanir; kenar tirtikli,
// buyuk lekelerde ince ortu. Ayarlar global (YagmurluHava kis modunda yazar), _KarMiktari 0 iken malzeme Lit'in aynisi.
#ifndef KARLI_ILERI_INCLUDED
#define KARLI_ILERI_INCLUDED

float _KarMiktari;
float4 _KarRengi;
// x: esik (normal.y), y: yumusaklik, z: buyuk leke olcegi (1/m), w: ince doku olcegi (1/m)
float4 _KarAyar;
// x: dik yuzey kiragisi, y: kar puruzsuzlugu, z: kenar yumusakligi
float4 _KarAyar2;
TEXTURE2D(_KarGurultu);
SAMPLER(sampler_KarGurultu);

half KarOrtusu(float3 posWS, half3 nGeo, out half ince)
{
    float2 xz = posWS.xz;
    half4 b = SAMPLE_TEXTURE2D(_KarGurultu, sampler_KarGurultu, xz * _KarAyar.z);
    half4 k = SAMPLE_TEXTURE2D(_KarGurultu, sampler_KarGurultu, xz * _KarAyar.w + float2(0.37, 0.61));
    ince = k.g;
    half yukari = saturate((nGeo.y - _KarAyar.x) / max(1e-3, _KarAyar.y));
    // buyuk lekeler: kimi yerde ince ortu (asfalt hafif secilir), ince doku kenari tirtiklar
    half kalinlik = lerp(0.55, 1.2, b.r) + (k.g - 0.5) * 0.45;
    half c = yukari * kalinlik;
    c = smoothstep(0.32 - _KarAyar2.z, 0.32 + _KarAyar2.z, c);
    return saturate(c) * _KarMiktari;
}

void KarUygula(float3 posWS, half3 nGeo, inout SurfaceData s, inout InputData d)
{
    if (_KarMiktari <= 0.001) return;
    half ince;
    half c = KarOrtusu(posWS, nGeo, ince);
    // dik yuzeylere ince kiragi
    half kiragi = saturate(nGeo.y * 0.5 + 0.6) * _KarAyar2.x * _KarMiktari;
    half3 kar = _KarRengi.rgb * (0.9 + 0.18 * ince);
    half t = max(c, kiragi);
    s.albedo = lerp(s.albedo, kar, t);
    s.metallic = lerp(s.metallic, 0, c);
    s.specular = lerp(s.specular, half3(0.03, 0.03, 0.03), c);
    s.smoothness = lerp(s.smoothness, _KarAyar2.y, c);
    s.occlusion = lerp(s.occlusion, 1.0, c * 0.6);
    s.emission *= (1 - c);
    // kar dokunun puruzunu orter: normal haritasi yerine yuzeyin kendi normali
    d.normalWS = normalize(lerp(d.normalWS, nGeo, c * 0.85));
}

void KarliPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, input.uv, _BaseMap);

#ifdef _DBUFFER
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

#if !defined(_SURFACE_TYPE_TRANSPARENT)
    KarUygula(input.positionWS, NormalizeNormalPerPixel(input.normalWS), surfaceData, inputData);
#endif

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    uint renderingLayers = GetMeshRenderingLayer();
    outRenderingLayers = float4(EncodeMeshRenderingLayer(renderingLayers), 0, 0, 0);
#endif
}

#endif
