using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 07.12: tuvaller 1920x1080'e göre dizili; "genişlik / yükseklik yarı yarıya" ölçekte 21:9'da dikey, 4:3 / 5:4'te yatay sıkışıp yazılar üst üste biniyordu.
// Expand: tuval her oranda en az 1920x1080, 16:9'da hiçbir şey değişmez. Sahnelerdeki tuvaller burada, kodla kurulanlar kendi yerinde Expand.
public static class TuvalOlcegi
{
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
        foreach (var kok in s.GetRootGameObjects())
            foreach (var o in kok.GetComponentsInChildren<CanvasScaler>(true)) Ayarla(o);
    }

    public static void Ayarla(CanvasScaler o)
    {
        if (o == null || o.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || o.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) return;
        o.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        // yeni ölçek bir sonraki Update'i beklemesin
        if (o.isActiveAndEnabled) { o.enabled = false; o.enabled = true; }
    }
}
