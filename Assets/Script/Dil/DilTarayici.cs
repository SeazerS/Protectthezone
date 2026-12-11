using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// sahnelere kayıtlı Türkçe yazılar (ayar paneli, duraklatma menüsü, nasıl oynanır ...) sahne açılınca seçili dile çevrilir;
// dil oyun içinde değişince açık sahnelerdeki bütün birebir yazılar yeni dile döner
public static class DilTarayici
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Kur()
    {
        SceneManager.sceneLoaded -= SahneAcildi;
        SceneManager.sceneLoaded += SahneAcildi;
        Dil.Degisti -= HepsiniCevir;
        Dil.Degisti += HepsiniCevir;
    }

    // editörde Play'e basınca açık olan ilk sahne için sceneLoaded gelmiyor: Awake'ten sonra, Start'tan önce bir kez daha bak
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void IlkSahne()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) SahneAcildi(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
    }

    // Türkçe kayıtlı sahne: yalnız İngilizcede iş var (Start'tan önce çalışır, kod sonra kendi yazısını basar)
    static void SahneAcildi(Scene s, LoadSceneMode m)
    {
        if (!Dil.Ingilizce || !s.IsValid() || !s.isLoaded) return;
        foreach (var kok in s.GetRootGameObjects()) Cevir(kok, Dil.Kod.EN);
    }

    static void HepsiniCevir()
    {
        var hedef = Dil.Aktif;
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>()) if (SahnedeMi(t)) Yaz(t, hedef);
        foreach (var t in Resources.FindObjectsOfTypeAll<Text>()) if (SahnedeMi(t) && Dil.Cevir(t.text, hedef, out string y)) t.text = y;
        foreach (var t in Resources.FindObjectsOfTypeAll<TextMesh>()) if (SahnedeMi(t) && Dil.Cevir(t.text, hedef, out string y)) t.text = y;
    }

    // kökün altındaki (kapalılar dahil) bütün yazılar
    public static void Cevir(GameObject kok, Dil.Kod hedef)
    {
        if (kok == null) return;
        foreach (var t in kok.GetComponentsInChildren<TMP_Text>(true)) Yaz(t, hedef);
        foreach (var t in kok.GetComponentsInChildren<Text>(true)) if (Dil.Cevir(t.text, hedef, out string y)) t.text = y;
        foreach (var t in kok.GetComponentsInChildren<TextMesh>(true)) if (Dil.Cevir(t.text, hedef, out string y)) t.text = y;
    }

    static void Yaz(TMP_Text t, Dil.Kod hedef)
    {
        if (t != null && Dil.Cevir(t.text, hedef, out string y)) t.text = y;
    }

    // prefab / varlık değil, açık bir sahnedeki nesne (DontDestroyOnLoad dahil)
    static bool SahnedeMi(Component c) => c != null && c.gameObject.scene.IsValid();
}
