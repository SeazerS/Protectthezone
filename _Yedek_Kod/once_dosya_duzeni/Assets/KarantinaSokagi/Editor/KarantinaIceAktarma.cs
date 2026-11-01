using System.IO;
using UnityEditor;
using UnityEngine;

// Assets/KarantinaSokagi altindaki dokularin ve modellerin ice aktarma ayarlari.
// Sadece ilk ice aktarmada (importSettingsMissing) uygulanir - sonradan elle degistirilen ayarlar ezilmez.
class KarantinaIceAktarma : AssetPostprocessor
{
    const string Kok = "Assets/KarantinaSokagi/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Kok) || !assetImporter.importSettingsMissing) return;
        var ti = (TextureImporter)assetImporter;
        string ad = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();

        if (assetPath.EndsWith(".hdr"))
        {
            // Gokyuzu: Skybox/Cubemap (GeceGunduzSistemi _Exposure/_Tint/_Rotation kullaniyor)
            ti.textureShape = TextureImporterShape.TextureCube;
            ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled = true;
            var ayar = new TextureImporterSettings();
            ti.ReadTextureSettings(ayar);
            ayar.cubemapConvolution = TextureImporterCubemapConvolution.Specular; // yansima kaynagi olarak da kullaniliyor
            ti.SetTextureSettings(ayar);
            return;
        }

        bool normal = ad.Contains("_nor_gl");
        bool maske = ad.EndsWith("_ms") || ad.Contains("_ms_");
        bool zemin = assetPath.StartsWith(Kok + "Zemin/");
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = !normal && !maske;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = ad.EndsWith("_rgba");
        ti.mipmapEnabled = true;
        ti.anisoLevel = zemin ? 8 : 4;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.wrapMode = TextureWrapMode.Repeat;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Kok) || !assetImporter.importSettingsMissing) return;
        var mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = true;
        mi.importBlendShapes = false;
        mi.importVisibility = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.generateSecondaryUV = false;
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.isReadable = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }
}
