using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// oyunda kodla açılan gölgelendirici anahtarları build'de ayıklanmasın diye aynı anahtarlı çapa malzemeleri üretir
public static class VaryantCapa
{
    static readonly (string kaynak, string anahtar, string ad)[] Liste =
    {
        ("Assets/granate/textures/Granate.mat", "_EMISSION", "Capa_Bomba"),
        ("Assets/Material/Karantina/street_lamp_01/street_lamp_01_glass.mat", "_EMISSION", "Capa_LambaCam"),
        ("Assets/Resources/Efektler/Malzeme/namlu_duman_Saydam.mat", "_FADING_ON", "Capa_Damla"),
        ("Assets/Resources/Efektler/Malzeme/DustPuffParticle_D.mat", "_FADING_ON", "Capa_Zerre"),
        ("Assets/Font/RussoOne TR SDF.asset", "UNDERLAY_ON", "Capa_Yazi"),
    };

    [MenuItem("Araclar/Varyant capalarini uret")]
    public static void Uret()
    {
        const string klasor = "Assets/Resources/VaryantCapa";
        Directory.CreateDirectory(klasor);
        foreach (var (kaynak, anahtar, ad) in Liste)
        {
            var k = AssetDatabase.LoadAllAssetsAtPath(kaynak).OfType<Material>().FirstOrDefault();
            if (k == null) { Debug.LogError("VaryantCapa: kaynak yok " + kaynak); continue; }
            var m = new Material(k) { name = ad };
            m.EnableKeyword(anahtar);
            if (anahtar == "_EMISSION") m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            // URP parçacık malzemesi kaydedilirken _FADING_ON'u özellikten yeniden türetir (oyundaki kod da bunu açıyor)
            if (anahtar == "_FADING_ON" && m.HasProperty("_CameraFadingEnabled")) m.SetFloat("_CameraFadingEnabled", 1f);
            string yol = klasor + "/" + ad + ".mat";
            AssetDatabase.DeleteAsset(yol);
            AssetDatabase.CreateAsset(m, yol);
        }
        AssetDatabase.SaveAssets();
        foreach (var (_, anahtar, ad) in Liste)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(klasor + "/" + ad + ".mat");
            Debug.Log($"VaryantCapa {ad}: {(m != null && m.IsKeywordEnabled(anahtar) ? "TAMAM" : "ANAHTAR DUSTU")} [{(m != null ? string.Join(" ", m.shaderKeywords) : "yok")}]");
        }
    }
}
