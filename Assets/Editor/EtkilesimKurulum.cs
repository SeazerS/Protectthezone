using System;
using UnityEditor;
using UnityEngine;

// Resources/EtkilesimAyarlari: patlayan varil efektleri ve sesleri
public static class EtkilesimKurulum
{
    const string Yol = "Assets/Resources/EtkilesimAyarlari.asset";

    [MenuItem("Oyun/Etkilesim/Ayarlari kur")]
    public static void Kur()
    {
        var a = AssetDatabase.LoadAssetAtPath<EtkilesimAyarlari>(Yol);
        if (a == null)
        {
            a = ScriptableObject.CreateInstance<EtkilesimAyarlari>();
            AssetDatabase.CreateAsset(a, Yol);
        }
        a.alev = Yukle<GameObject>("Assets/Prefab/Ates/Ates_Kucuk.prefab");
        a.zeminAtesi = Yukle<GameObject>("Assets/Prefab/Ates/Ates_Zemin.prefab");
        a.alevAlma = Yukle<AudioClip>("Assets/Audio/Uretilen/varil_alev_alma.wav");
        a.tislama = Yukle<AudioClip>("Assets/Audio/Uretilen/varil_tislama.wav");
        a.atesSesi = Yukle<AudioClip>("Assets/Audio/Karantina/ates_citirti.wav");
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        Debug.Log("[Etkilesim] ayarlar kuruldu: " + Yol);
    }

    public static void Batch()
    {
        try { Kur(); }
        catch (Exception e) { Debug.LogError(e); }
        EditorApplication.Exit(0);
    }

    static T Yukle<T>(string yol) where T : UnityEngine.Object
    {
        var x = AssetDatabase.LoadAssetAtPath<T>(yol);
        if (x == null) Debug.LogError("[Etkilesim] bulunamadi: " + yol);
        return x;
    }
}
