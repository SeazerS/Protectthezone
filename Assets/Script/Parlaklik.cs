using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 24.11 Ayarlar > GÖRÜNTÜ > Parlaklık (gece 24.11'de koyulaştı, karanlık ekranda oynayan açabilsin): sahnenin hacimlerine dokunmadan ayrı bir
// küresel hacimde orta ton gaması (LiftGammaGain; sahnelerde kullanılmıyor, üst üste binmez). 0.5 = değişiklik yok. SettingsManager her sahnede uygular
// 08.12 açma tarafı karanlığı 2-3 kat açıyordu, hile gibiydi: artık ekran ayarı, gece görüşü değil. Açarken gama en çok +0.04 ve orta ton en çok 0.10
// (koyu ~x1.17, orta ~x1.35; karanlık köşe karanlık kalır); koyulaştırma tarafı aynı
public static class Parlaklik
{
    public const float Varsayilan = 0.5f;
    // koyulaştırma: gama ofseti en çok -0.35
    const float KoyuAralik = 0.7f;
    // açma ucu (+5): gama ofseti ve orta ton ağırlığı (test aday dener)
    public static float AcikGama = 0.04f, AcikOrta = 0.10f;
    static Volume hacim;
    static LiftGammaGain lgg;
    static ShadowsMidtonesHighlights smh;
    public static float Deger { get; private set; } = Varsayilan;

    public static void Uygula(float v)
    {
        Deger = Mathf.Clamp01(v);
        bool gerek = Mathf.Abs(Deger - Varsayilan) > 0.002f;
        if (!gerek && hacim == null) return;
        Kur();
        float x = Deger - Varsayilan;
        float gama = x >= 0f ? x / 0.5f * AcikGama : x * KoyuAralik;
        float orta = x > 0f ? x / 0.5f * AcikOrta : 0f;
        if (lgg != null) lgg.gamma.Override(new Vector4(1f, 1f, 1f, gama));
        if (smh != null)
        {
            // yalnız orta ton: sahnenin gölge / parlak ton ayarlarına dokunmaz
            smh.midtones.Override(new Vector4(1f, 1f, 1f, orta));
            smh.midtones.overrideState = orta > 0f;
        }
        if (hacim != null) hacim.enabled = gerek;
    }

    static void Kur()
    {
        if (hacim != null) return;
        var go = new GameObject("ParlaklikHacmi");
        // kamera hacim maskesi sahnenin hacimlerini görüyor: aynı katmana koy
        var ornek = Object.FindObjectOfType<Volume>();
        if (ornek != null) go.layer = ornek.gameObject.layer;
        hacim = go.AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.priority = 900f;
        hacim.weight = 1f;
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        p.name = "Parlaklik";
        lgg = p.Add<LiftGammaGain>(true);
        smh = p.Add<ShadowsMidtonesHighlights>(false);
        hacim.sharedProfile = p;
    }

    // test: şu anki gama ofseti ve orta ton ağırlığı
    public static float Ofset => lgg != null && hacim != null && hacim.enabled ? lgg.gamma.value.w : 0f;
    public static float OrtaTon => smh != null && hacim != null && hacim.enabled && smh.midtones.overrideState ? smh.midtones.value.w : 0f;
}
