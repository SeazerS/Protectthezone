using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 24.11 Ayarlar > GÖRÜNTÜ > Parlaklık (gece 24.11'de koyulaştı, karanlık ekranda oynayan açabilsin): sahnenin hacimlerine dokunmadan ayrı bir
// küresel hacimde orta ton gaması (LiftGammaGain; sahnelerde kullanılmıyor, üst üste binmez). 0.5 = değişiklik yok. SettingsManager her sahnede uygular
public static class Parlaklik
{
    public const float Varsayilan = 0.5f;
    // gama ofseti uçlarda ±0.35 (0 = kapkara değil, orta tonlar iner / çıkar)
    const float Aralik = 0.7f;
    static Volume hacim;
    static LiftGammaGain lgg;
    public static float Deger { get; private set; } = Varsayilan;

    public static void Uygula(float v)
    {
        Deger = Mathf.Clamp01(v);
        bool gerek = Mathf.Abs(Deger - Varsayilan) > 0.002f;
        if (!gerek && hacim == null) return;
        Kur();
        if (lgg != null) lgg.gamma.Override(new Vector4(1f, 1f, 1f, (Deger - Varsayilan) * Aralik));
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
        hacim.sharedProfile = p;
    }

    // test: şu anki gama ofseti
    public static float Ofset => lgg != null && hacim != null && hacim.enabled ? lgg.gamma.value.w : 0f;
}
