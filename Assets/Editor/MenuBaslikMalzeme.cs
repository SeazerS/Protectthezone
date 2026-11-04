using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

// menü başlığının malzemeleri: Resources'ta dursun ki parıltı / gölge / kabartma derlemede ayıklanmasın
public static class MenuBaslikMalzeme
{
    const string Klasor = "Assets/Resources/Menu";
    const string FontYolu = "Assets/Font/RussoOne TR SDF.asset";

    [MenuItem("Oyun/Menu ve Savunma/Baslik malzemelerini kur")]
    public static void Kur()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontYolu);
        if (font == null) throw new Exception("Font yok: " + FontYolu);
        if (!AssetDatabase.IsValidFolder(Klasor)) { Directory.CreateDirectory(Klasor); AssetDatabase.Refresh(); }
        var sh = Shader.Find("TextMeshPro/Distance Field");

        var zone = Hazirla("BaslikZone", sh, font);
        zone.SetColor("_FaceColor", Color.white);
        zone.SetFloat("_FaceDilate", 0.06f);
        zone.SetColor("_OutlineColor", new Color(0.09f, 0.035f, 0f, 1f));
        zone.SetFloat("_OutlineWidth", 0.14f);
        zone.SetFloat("_OutlineSoftness", 0f);
        zone.EnableKeyword("BEVEL_ON");
        zone.SetFloat("_Bevel", 0.42f);
        zone.SetFloat("_BevelOffset", 0f);
        zone.SetFloat("_BevelWidth", 0.08f);
        zone.SetFloat("_BevelClamp", 0f);
        zone.SetFloat("_BevelRoundness", 0.35f);
        zone.SetFloat("_LightAngle", 2.1f);
        zone.SetColor("_SpecularColor", new Color(1f, 0.88f, 0.6f, 1f));
        zone.SetFloat("_SpecularPower", 1.4f);
        zone.SetFloat("_Reflectivity", 7f);
        zone.SetFloat("_Diffuse", 0.25f);
        zone.SetFloat("_Ambient", 0.75f);
        zone.EnableKeyword("UNDERLAY_ON");
        zone.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
        zone.SetFloat("_UnderlayOffsetX", 0.35f);
        zone.SetFloat("_UnderlayOffsetY", -0.5f);
        zone.SetFloat("_UnderlayDilate", 0.3f);
        zone.SetFloat("_UnderlaySoftness", 0.55f);
        zone.EnableKeyword("GLOW_ON");
        zone.SetColor("_GlowColor", new Color(1f, 0.42f, 0.03f, 0.8f));
        zone.SetFloat("_GlowOffset", 0.15f);
        zone.SetFloat("_GlowInner", 0.05f);
        zone.SetFloat("_GlowOuter", 0.5f);
        zone.SetFloat("_GlowPower", 0.6f);
        Bitir(zone);

        var ust = Hazirla("BaslikUst", sh, font);
        ust.SetColor("_FaceColor", Color.white);
        ust.SetFloat("_FaceDilate", 0.02f);
        ust.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.7f));
        ust.SetFloat("_OutlineWidth", 0.1f);
        ust.EnableKeyword("UNDERLAY_ON");
        ust.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.8f));
        ust.SetFloat("_UnderlayOffsetX", 0.3f);
        ust.SetFloat("_UnderlayOffsetY", -0.45f);
        ust.SetFloat("_UnderlayDilate", 0.2f);
        ust.SetFloat("_UnderlaySoftness", 0.5f);
        Bitir(ust);
        AssetDatabase.SaveAssets();
        Debug.Log("[Menu] baslik malzemeleri kuruldu: " + Klasor);
    }

    public static void Batch()
    {
        try { Kur(); }
        catch (Exception e) { Debug.LogError(e); }
        EditorApplication.Exit(0);
    }

    static Material Hazirla(string ad, Shader sh, TMP_FontAsset font)
    {
        string yol = Klasor + "/" + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh;
        m.shaderKeywords = new string[0];
        m.CopyPropertiesFromMaterial(font.material);
        m.shader = sh;
        m.shaderKeywords = new string[0];
        m.SetTexture("_MainTex", font.atlasTexture);
        m.SetFloat("_TextureWidth", font.atlasWidth);
        m.SetFloat("_TextureHeight", font.atlasHeight);
        m.SetFloat("_GradientScale", font.atlasPadding + 1);
        m.SetFloat("_WeightNormal", 0f);
        m.SetFloat("_WeightBold", 0.75f);
        return m;
    }

    static void Bitir(Material m)
    {
        ShaderUtilities.GetShaderPropertyIDs();
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
    }
}
