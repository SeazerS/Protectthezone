using UnityEditor;
using UnityEngine;

// GECICI (sadece kopyada): Resources/Giris/GirisVarliklari.asset olusturur
public static class GirisVarlikKur
{
    const string Paket = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/";

    public static void Run()
    {
        const string yol = "Assets/Resources/Giris/GirisVarliklari.asset";
        var v = AssetDatabase.LoadAssetAtPath<GirisVarliklari>(yol);
        if (v == null)
        {
            v = ScriptableObject.CreateInstance<GirisVarliklari>();
            AssetDatabase.CreateAsset(v, yol);
        }
        v.patlama = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/BigExplosion.prefab");
        v.buyukAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Paket + "LargeFlames.prefab");
        v.ortaAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Paket + "MediumFlames.prefab");
        v.kucukAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Paket + "TinyFlames.prefab");
        v.kivilcim = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/JeneratorKivilcimi.prefab");
        EditorUtility.SetDirty(v);
        AssetDatabase.SaveAssets();
        Debug.Log("GirisVarliklari: " + (v.patlama != null) + " " + (v.buyukAlev != null) + " " + (v.ortaAlev != null) + " " + (v.kucukAlev != null) + " " + (v.kivilcim != null));
        EditorApplication.Exit(0);
    }
}
