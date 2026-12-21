using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 07.12: tuvaller 1920x1080'e göre dizili; "genişlik / yükseklik yarı yarıya" ölçekte 21:9'da dikey, 4:3 / 5:4'te yatay sıkışıp yazılar üst üste biniyordu.
// Expand: tuval her oranda en az 1920x1080, 16:9'da hiçbir şey değişmez. Sahnelerdeki tuvaller burada, kodla kurulanlar kendi yerinde Expand.
public static class TuvalOlcegi
{
    // 21.12: oyun içi arayüz fazla büyüktü; oyun sahnesinin tuvali bu oranda küçük çizilir (ana menü ve sinematik tuvaller aynı kalır)
    public const float OyunIciOlcek = 0.85f;
    static readonly Vector2 Referans = new Vector2(1920f, 1080f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Kur()
    {
        SceneManager.sceneLoaded -= SahneAcildi;
        SceneManager.sceneLoaded += SahneAcildi;
    }

    // editörde Play'e basınca açık olan ilk sahne için sceneLoaded gelmiyor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void IlkSahne()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) SahneAcildi(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
    }

    static void SahneAcildi(Scene s, LoadSceneMode m)
    {
        if (!s.IsValid() || !s.isLoaded) return;
        bool oyunIci = s.name != "AnaMenu";
        foreach (var kok in s.GetRootGameObjects())
            foreach (var o in kok.GetComponentsInChildren<CanvasScaler>(true))
            {
                bool degisti = Ayarla(o);
                if (oyunIci) degisti |= Kucult(o);
                // yeni ölçek bir sonraki Update'i beklemesin
                if (degisti && o.isActiveAndEnabled) { o.enabled = false; o.enabled = true; }
            }
    }

    public static bool Ayarla(CanvasScaler o)
    {
        if (o == null || o.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || o.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) return false;
        o.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return true;
    }

    // yalnız 1920x1080 dizili tuval büyür; içindekiler aynı birimde kaldığı için ekranda OyunIciOlcek kadar görünür
    static bool Kucult(CanvasScaler o)
    {
        if (o == null || o.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return false;
        if ((o.referenceResolution - Referans).sqrMagnitude > 1f) return false;
        o.referenceResolution = Referans / OyunIciOlcek;
        return true;
    }

    // tuvalin küçülmesini geri alan çarpan: tam ekran kalması gereken öğeler (dürbün) için
    public static float Telafi(Transform t)
    {
        var o = t != null ? t.GetComponentInParent<CanvasScaler>(true) : null;
        if (o == null || o.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return 1f;
        return Mathf.Max(1f, o.referenceResolution.y / Referans.y);
    }
}
