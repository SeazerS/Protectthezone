using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// kopan uzvun kesik yüzü: ıslak koyu et ve kemik ucu malzemeleri (Resources/Efektler/Malzeme)
public static class ParcalanmaKurulum
{
    const string Hedef = "Assets/Resources/Efektler/Malzeme/";

    [MenuItem("Oyun/Silah/Parcalanma malzemelerini kur")]
    public static void Kur()
    {
        Directory.CreateDirectory(Hedef);
        AssetDatabase.Refresh();
        var kanYaraN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Efekt/kan_yara_n.png");
        // yara normal haritası sıkıştırılmış (clamp) atlas: tekrar yok, küre üstünde rastgele kabarıklık verir
        Malzeme("Kan_Et", new Color(0.2f, 0.014f, 0.014f), 0.62f, kanYaraN, Vector2.one);
        Malzeme("Kemik", new Color(0.86f, 0.8f, 0.69f), 0.38f, null, Vector2.one);
        AssetDatabase.SaveAssets();
        Debug.Log("[Parcalanma] malzemeler kuruldu");
    }

    public static void Batch()
    {
        try { Kur(); }
        catch (Exception e) { Debug.LogError(e); }
        EditorApplication.Exit(0);
    }

    static void Malzeme(string ad, Color renk, float puruz, Texture2D normal, Vector2 tekrar)
    {
        string yol = Hedef + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        var s = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(s) { name = ad }; AssetDatabase.CreateAsset(m, yol); }
        m.shader = s;
        m.SetColor("_BaseColor", renk);
        m.SetFloat("_Smoothness", puruz);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 0f);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", tekrar);
            m.SetFloat("_BumpScale", 1.2f);
        }
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
    }
}
