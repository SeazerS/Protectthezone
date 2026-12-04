using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 02.12 kış: Şehir'in ortam malzemelerinden "Karantina/Karli Lit" kopyaları (Assets/Material/Kis) + eşleme (Resources/Kis/KisMalzemeleri).
// Sahneye dokunmaz; oyunda YagmurluHava kış modunda değiştirir. Tekrar çalıştırmak güvenli (var olanı günceller)
public static class KisKurulum
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string Klasor = "Assets/Material/Kis";
    const string HaritaYolu = "Assets/Resources/Kis/KisMalzemeleri.asset";
    static readonly string[] Kokler = { "Çevre_Elemanları", "Yollar", "ÖnemliNoktalar", "Sehir_Dolgu" };
    // yerdeki yaprak yaması karın üstünde durmasın
    static readonly string[] Gizlenen = { "Yaprak_Yama" };
    // kendi ışığıyla yanan küçük parçalar (ampul, pencere ışığı, led) karlanmasın
    static readonly string[] Isikli = { "Ampul", "Pencere_Isik", "Led", "Polis_Mavi", "Polis_Kirmizi" };
    // bitki: koyu, solgun (kışın yeşil kalmasın)
    static readonly string[] Bitki = { "weed", "grass", "nettle", "shrub", "leaves", "leaf", "plant", "bush" };

    [MenuItem("Oyun/Sehir Haritasi/Kis malzemelerini kur")]
    static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        Debug.Log(Kur());
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-kisOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "KisRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            File.WriteAllText(Path.Combine(cikti, "kis_kurulum.txt"), Kur(), new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "kis_kurulum.txt"), e.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(2);
        }
    }

    // açık sahnedeki (SampleScene) ortam malzemelerinden karlı kopyalar
    public static string Kur()
    {
        var log = new StringBuilder();
        var karli = Shader.Find("Karantina/Karli Lit");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var basit = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (karli == null) return "HATA: Karantina/Karli Lit shader yok";
        KlasorAc(Klasor);
        KlasorAc("Assets/Resources/Kis");

        var malzemeler = new List<Material>();
        var sayac = new Dictionary<Material, int>();
        foreach (var kok in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (!Kokler.Contains(kok.name)) continue;
            foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (!sayac.ContainsKey(m)) { sayac[m] = 0; malzemeler.Add(m); }
                    sayac[m]++;
                }
        }

        var kaynakL = new List<Material>();
        var karliL = new List<Material>();
        var gizleL = new List<Material>();
        var adlar = new HashSet<string>();
        int atla = 0;
        foreach (var m in malzemeler)
        {
            string ad = m.name;
            if (Gizlenen.Any(g => ad.Contains(g))) { gizleL.Add(m); log.AppendLine($"gizle   {ad} ({sayac[m]})"); continue; }
            if (m.shader != lit && m.shader != basit) { atla++; log.AppendLine($"atla    {ad} [{m.shader.name}]"); continue; }
            // ağaç yaprağı saydam ama karlansın: opak + kesik alfa (taç üstü karlı, koyu)
            bool yaprak = ad.Contains("Leaves");
            if (!yaprak && m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) { atla++; log.AppendLine($"atla    {ad} saydam ({sayac[m]})"); continue; }
            if (Isikli.Any(g => ad.Contains(g))) { atla++; log.AppendLine($"atla    {ad} isikli"); continue; }

            string dosya = Temiz("Kar_" + ad);
            while (!adlar.Add(dosya)) dosya += "_";
            string yol = Klasor + "/" + dosya + ".mat";
            var k = new Material(m) { name = dosya };
            bool basitti = m.shader == basit;
            float puruz = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
            k.shader = karli;
            if (basitti)
            {
                // Simple Lit -> Lit: metal yok, parlaklık kısık
                k.SetFloat("_WorkflowMode", 1f);
                k.SetFloat("_Metallic", 0f);
                k.SetFloat("_Smoothness", Mathf.Min(puruz, 0.35f));
                k.SetTexture("_MetallicGlossMap", null);
            }
            if (yaprak)
            {
                k.SetFloat("_Surface", 0f);
                k.SetFloat("_Blend", 0f);
                k.SetFloat("_AlphaClip", 1f);
                k.SetFloat("_Cutoff", 0.4f);
                k.SetFloat("_ZWrite", 1f);
                k.SetFloat("_SrcBlend", 1f);
                k.SetFloat("_DstBlend", 0f);
            }
            // anahtar kelimeler / yüzey durumu Lit'e göre
            if (basitti || yaprak) BaseShaderGUI.SetMaterialKeywords(k, LitGUI.SetMaterialKeywords);
            string kucuk = ad.ToLowerInvariant();
            bool bitki = Bitki.Any(b => kucuk.Contains(b));
            if (bitki && k.HasProperty("_BaseColor"))
            {
                Color c = k.GetColor("_BaseColor");
                k.SetColor("_BaseColor", new Color(c.r * 0.66f, c.g * 0.6f, c.b * 0.5f, c.a));
            }
            k.enableInstancing = m.enableInstancing;
            if (!yaprak) k.renderQueue = m.renderQueue;

            var var = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (var != null) { EditorUtility.CopySerialized(k, var); var.name = dosya; k = var; }
            else AssetDatabase.CreateAsset(k, yol);
            kaynakL.Add(m);
            karliL.Add(k);
            log.AppendLine($"kar     {ad} -> {dosya} ({sayac[m]}){(basitti ? " basit" : "")}{(bitki ? " bitki" : "")}");
        }

        var harita = AssetDatabase.LoadAssetAtPath<KisMalzemeleri>(HaritaYolu);
        if (harita == null)
        {
            harita = ScriptableObject.CreateInstance<KisMalzemeleri>();
            AssetDatabase.CreateAsset(harita, HaritaYolu);
        }
        harita.kaynak = kaynakL.ToArray();
        harita.karli = karliL.ToArray();
        harita.gizle = gizleL.ToArray();
        harita.kokler = Kokler.ToArray();
        harita.gurultu = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Kis/kar_gurultu.png");
        EditorUtility.SetDirty(harita);
        AssetDatabase.SaveAssets();
        log.Insert(0, $"Kis malzemeleri: {karliL.Count} karli, {gizleL.Count} gizli, {atla} atlandi, gurultu {(harita.gurultu != null ? "var" : "YOK")}\n");
        return log.ToString();
    }

    static string Temiz(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    static void KlasorAc(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/'), ad = Path.GetFileName(yol);
        KlasorAc(ust);
        AssetDatabase.CreateFolder(ust, ad);
    }
}
