using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): Sehir sahnesindeki cizicilerin shader / malzeme envanteri. -enOut <klasor>
public static class SahneEnvanter
{
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-enOut");
        string cikti = i >= 0 ? a[i + 1] : "X:/envanter";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var shaderSay = new Dictionary<string, int>();
            var malz = new Dictionary<string, (string shader, int n, string kok, string tur)>();
            var tsv = new StringBuilder("kok\tyol\ttur\tstatik\tmalzeme\tshader\tsinir\n");
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                string tur = r.GetType().Name;
                string kok = r.transform.root.name;
                foreach (var m in r.sharedMaterials)
                {
                    string sh = m != null && m.shader != null ? m.shader.name : "-";
                    string mn = m != null ? m.name : "-";
                    shaderSay[sh] = shaderSay.TryGetValue(sh, out int s) ? s + 1 : 1;
                    string anahtar = mn + "|" + tur;
                    if (malz.TryGetValue(anahtar, out var v)) malz[anahtar] = (v.shader, v.n + 1, v.kok, v.tur);
                    else malz[anahtar] = (sh, 1, kok, tur);
                }
                tsv.AppendLine($"{kok}\t{Yol(r.transform)}\t{tur}\t{r.gameObject.isStatic}\t{string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "-"))}\t{string.Join(",", r.sharedMaterials.Select(m => m != null ? m.shader.name : "-"))}\t{r.bounds.size.ToString("F1")}");
            }
            sb.AppendLine("== SHADER");
            foreach (var kv in shaderSay.OrderByDescending(k => k.Value)) sb.AppendLine($"{kv.Value,6} {kv.Key}");
            sb.AppendLine("== MALZEME (en cok)");
            foreach (var kv in malz.OrderByDescending(k => k.Value.n).Take(150)) sb.AppendLine($"{kv.Value.n,6} {kv.Key}  [{kv.Value.shader}]  ornek kok {kv.Value.kok}");
            sb.AppendLine("== KOKLER");
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                sb.AppendLine($"{go.name} aktif {go.activeSelf} cizici {go.GetComponentsInChildren<Renderer>(true).Length}");
            sb.AppendLine("== TERRAIN " + UnityEngine.Object.FindObjectsOfType<Terrain>(true).Length);
            var hava = UnityEngine.Object.FindObjectOfType<YagmurluHava>(true);
            if (hava != null)
            {
                sb.AppendLine($"== YAGMUR gok {(hava.gokyuzu != null ? hava.gokyuzu.name : "-")} ses {(hava.yagmurSesi != null ? hava.yagmurSesi.name : "-")} kokler {string.Join(",", hava.islakKokler.Select(t => t != null ? t.name : "-"))} kuru {string.Join(",", hava.kuruMalzemeler.Select(m => m != null ? m.name : "-"))}");
            }
            var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>(true);
            sb.AppendLine("== SIS " + RenderSettings.fog + " " + RenderSettings.fogMode + " " + RenderSettings.fogDensity + " ortam " + RenderSettings.ambientMode);
            File.WriteAllText(Path.Combine(cikti, "envanter.txt"), sb.ToString());
            File.WriteAllText(Path.Combine(cikti, "cizici.tsv"), tsv.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "envanter.txt"), sb + "\nISTISNA " + e);
            EditorApplication.Exit(3);
        }
    }

    static string Yol(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
