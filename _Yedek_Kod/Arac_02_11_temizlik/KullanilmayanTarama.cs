using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// GECICI (sadece kopyada): oyunun hic kullanmadigi varliklari bul.
// Kullanilan = build sahneleri + Resources + Settings + TextMesh Pro + Editor/Script kodu + ProjectSettings guid'leri +
//              koddaki "Assets/..." yollari ve guid'ler + Shader.Find adlari; hepsinin bagimliliklari (ozyinelemeli).
// -ktOut <klasor>
public static class KullanilmayanTarama
{
    public static void Run()
    {
        string cikti = "X:/kullanilmayan";
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-ktOut");
        if (i0 >= 0 && i0 + 1 < a.Length) cikti = a[i0 + 1];
        Directory.CreateDirectory(cikti);
        var rapor = new StringBuilder();
        try
        {
            var kullanilan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var kokler = new List<string>();
            var neden = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            void Kok(string p, string n)
            {
                if (string.IsNullOrEmpty(p) || !p.StartsWith("Assets/")) return;
                if (AssetDatabase.IsValidFolder(p)) return;
                if (!File.Exists(p)) return;
                if (kullanilan.Add(p)) neden[p] = n;
                kokler.Add(p);
            }
            void Klasor(string klasor, string n)
            {
                if (!Directory.Exists(klasor)) return;
                foreach (string f in Directory.GetFiles(klasor, "*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    Kok(f.Replace('\\', '/'), n);
                }
            }

            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) Kok(s.path, "build sahnesi");
            Klasor("Assets/Scenes", "Scenes klasoru");
            Klasor("Assets/Settings", "Settings");
            Klasor("Assets/TextMesh Pro", "TextMesh Pro");
            Klasor("Assets/Editor", "Editor kodu");
            Klasor("Assets/Script", "oyun kodu");
            Klasor("Assets/Data", "StageData");
            foreach (string f in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories))
            {
                string p = f.Replace('\\', '/');
                if (p.EndsWith(".meta")) continue;
                if (p.Contains("/Resources/")) Kok(p, "Resources");
                if (p.EndsWith(".cs") || p.EndsWith(".asmdef") || p.EndsWith(".inputactions")) Kok(p, "kod");
            }

            // ProjectSettings icindeki guid'ler (URP asset, always included shaders, preloaded assets, TMP ayarlari)
            var guidRx = new Regex("[0-9a-f]{32}");
            foreach (string f in Directory.GetFiles("ProjectSettings", "*.asset"))
                foreach (Match m in guidRx.Matches(File.ReadAllText(f)))
                    Kok(AssetDatabase.GUIDToAssetPath(m.Value), "ProjectSettings " + Path.GetFileName(f));

            // koddaki yol / guid / Shader.Find
            var yolRx = new Regex("\"(Assets/[^\"]+)\"");
            var shaderRx = new Regex("Shader\\.Find\\(\"([^\"]+)\"\\)");
            var shaderAdlari = new HashSet<string>();
            foreach (string f in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
            {
                string t = File.ReadAllText(f);
                foreach (Match m in yolRx.Matches(t))
                {
                    string p = m.Groups[1].Value;
                    // klasor yollari builder betiklerinin arama koku: -ktKlasorPin 1 verilmezse pinlemez
                    if (AssetDatabase.IsValidFolder(p)) { if (Array.IndexOf(a, "-ktKlasorPin") >= 0) Klasor(p, "kodda klasor yolu: " + Path.GetFileName(f)); }
                    else Kok(p, "kodda yol: " + Path.GetFileName(f));
                }
                foreach (Match m in guidRx.Matches(t)) Kok(AssetDatabase.GUIDToAssetPath(m.Value), "kodda guid: " + Path.GetFileName(f));
                foreach (Match m in shaderRx.Matches(t)) shaderAdlari.Add(m.Groups[1].Value);
            }
            foreach (string g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var sh = AssetDatabase.LoadAssetAtPath<Shader>(p);
                if (sh != null && shaderAdlari.Contains(sh.name)) Kok(p, "Shader.Find");
            }

            // bagimliliklar
            int kokSayisi = kokler.Count;
            foreach (string k in kokler.ToArray())
                foreach (string d in AssetDatabase.GetDependencies(k, true))
                    if (d.StartsWith("Assets/") && kullanilan.Add(d)) neden[d] = "bagimlilik <- " + k;

            // kullanilmayanlar
            var tum = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).Where(p => !p.EndsWith(".meta")).ToList();
            var kullanilmayan = tum.Where(p => !kullanilan.Contains(p)).ToList();
            long Boyut(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
            long toplam = tum.Sum(Boyut), kulBoyut = kullanilan.Sum(Boyut), kmBoyut = kullanilmayan.Sum(Boyut);
            rapor.AppendLine($"toplam {tum.Count} dosya {toplam / 1048576f:F0} MB; kullanilan {kullanilan.Count} ({kulBoyut / 1048576f:F0} MB, kok {kokSayisi}); KULLANILMAYAN {kullanilmayan.Count} ({kmBoyut / 1048576f:F0} MB)");
            rapor.AppendLine();
            rapor.AppendLine("== KULLANILMAYAN, KLASORE GORE (2 seviye)");
            foreach (var g in kullanilmayan.GroupBy(p => { var s = p.Split('/'); return s.Length > 3 ? s[1] + "/" + s[2] : s[1]; }).OrderByDescending(g => g.Sum(Boyut)))
                rapor.AppendLine($"  {g.Sum(Boyut) / 1048576f,8:F1} MB  {g.Count(),5} dosya  {g.Key}");
            rapor.AppendLine();
            rapor.AppendLine("== KULLANILAN, KLASORE GORE (ust klasor)");
            foreach (var g in kullanilan.GroupBy(p => p.Split('/')[1]).OrderByDescending(g => g.Sum(Boyut)))
                rapor.AppendLine($"  {g.Sum(Boyut) / 1048576f,8:F1} MB  {g.Count(),5} dosya  {g.Key}");
            rapor.AppendLine();
            rapor.AppendLine("== KULLANILAN AMA KODDAKI YOL / GUID SAYESINDE (sahnelerden ulasilmiyor)");
            foreach (var kv in neden.Where(kv => kv.Value.StartsWith("kodda")).OrderBy(kv => kv.Key)) rapor.AppendLine($"  {kv.Key}  <- {kv.Value}");

            File.WriteAllLines(Path.Combine(cikti, "kullanilmayan.txt"), kullanilmayan.OrderBy(p => p), new UTF8Encoding(false));
            File.WriteAllLines(Path.Combine(cikti, "kullanilan_neden.txt"), kullanilan.OrderBy(p => p).Select(p => p + "\t" + (neden.TryGetValue(p, out var n) ? n : "")), new UTF8Encoding(false));
        }
        catch (Exception e) { rapor.AppendLine("HATA " + e); }
        File.WriteAllText(Path.Combine(cikti, "ozet.txt"), rapor.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }
}
