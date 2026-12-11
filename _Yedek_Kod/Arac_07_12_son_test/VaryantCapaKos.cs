using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// GECICI (kuyrukta, kopyada): VaryantCapa.Uret'i calistirir, uretilen .mat + .meta dosyalarini -vcOut klasorune tasir (gercek projeye elle
// alinir), her capanin anahtarlarini sonuc.txt'ye yazar.
public static class VaryantCapaKos
{
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-vcOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "E:/ptz_out/varyantcapa";
        var sb = new StringBuilder();
        int hata = 0;
        try
        {
            VaryantCapa.Uret();
            string k = "Assets/Resources/VaryantCapa";
            Directory.CreateDirectory(Path.Combine(cikti, "VaryantCapa"));
            foreach (var f in Directory.GetFiles(k)) File.Copy(f, Path.Combine(cikti, "VaryantCapa", Path.GetFileName(f)), true);
            File.Copy(k + ".meta", Path.Combine(cikti, "VaryantCapa.meta"), true);
            foreach (var yol in Directory.GetFiles(k, "*.mat"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(yol.Replace("\\", "/"));
                string ad = Path.GetFileNameWithoutExtension(yol);
                string bek = ad == "Capa_Yazi" ? "UNDERLAY_ON" : (ad == "Capa_Damla" || ad == "Capa_Zerre") ? "_FADING_ON" : "_EMISSION";
                bool ok = m != null && m.shader != null && m.IsKeywordEnabled(bek);
                sb.Append($"[{bek}] ");
                if (!ok) hata++;
                sb.AppendLine($"{(ok ? "TAMAM" : "HATA ")} {Path.GetFileName(yol)} shader={(m != null && m.shader != null ? m.shader.name : "yok")} anahtar=[{(m != null ? string.Join(" ", m.shaderKeywords) : "")}]");
            }
        }
        catch (Exception e) { hata++; sb.AppendLine("ISTISNA " + e); }
        sb.AppendLine($"BITTI hata={hata}");
        Directory.CreateDirectory(cikti);
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
