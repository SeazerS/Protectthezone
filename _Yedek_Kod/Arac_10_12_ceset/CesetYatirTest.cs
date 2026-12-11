using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): 10.12 cesetleri yeniden yatir (CesetYatir), ayni oturumda CesetOlcum kapilariyla olc, sahneyi KOPYADA kaydet
// (gercek projeye ayrica tasinir). -cyOut <klasor>
public static class CesetYatirTest
{
    static float EnAlt(Renderer[] rs)
    {
        float y = float.MaxValue;
        foreach (var r in rs)
        {
            if (r == null) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var m = r.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) y = Mathf.Min(y, m.MultiplyPoint3x4(v).y);
        }
        return y;
    }

    public static void Run()
    {
        var x = Environment.GetCommandLineArgs();
        int a = Array.IndexOf(x, "-cyOut");
        string cikti = a >= 0 && a + 1 < x.Length ? x[a + 1] : "E:/ptz_out/p10_12b/ceset_yatir";
        Directory.CreateDirectory(cikti);
        string sonuc = Path.Combine(cikti, "sonuc.txt");
        int hata = 0;
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
            CesetYatir.Calistir();
            File.WriteAllLines(Path.Combine(cikti, "yatir.txt"), CesetYatir.Gunluk);
            hata = CesetOlcum.SahneyiOlc(Path.Combine(cikti, "sonra"));
            if (!Environment.GetCommandLineArgs().Contains("-cyKaydetme"))
            {
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
                // yeni ceset örgüleri LODGroup'suz: LodKurulum yalnız onlara LOD1 / LOD2 kurar (öbürlerinde grup var, atlanır), occlusion yeniden
                var sahne = typeof(LodKurulum).GetMethod("Sahne", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                sahne.Invoke(null, new object[] { "Assets/Scenes/KarantinaSokagi.unity", false });
                var lsb = typeof(LodKurulum).GetField("sb", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null);
                File.WriteAllText(Path.Combine(cikti, "lod.txt"), lsb != null ? lsb.ToString() : "-");
                // LOD denetimi (Fable): eski pozun LOD parçası kalmasın (gruba bağlı olmayan çizici yok), LOD1 en alt noktası LOD0'a göre +-1 cm
                var sat = new System.Collections.Generic.List<string>();
                foreach (var c in CesetOlcum.Cesetler())
                {
                    var rs = c.GetComponentsInChildren<MeshRenderer>(true);
                    var lgs = c.GetComponentsInChildren<LODGroup>(true);
                    var bagli = new System.Collections.Generic.HashSet<Renderer>(lgs.SelectMany(g => g.GetLODs()).SelectMany(l => l.renderers).Where(r => r != null));
                    int sahipsiz = rs.Count(r => !bagli.Contains(r) && r.transform.parent != c);
                    float enFark = 0f;
                    foreach (var g in lgs)
                    {
                        var lods = g.GetLODs();
                        if (lods.Length < 2) continue;
                        float y0 = EnAlt(lods[0].renderers), y1 = EnAlt(lods[1].renderers);
                        if (Mathf.Abs(y1 - y0) > Mathf.Abs(enFark)) enFark = y1 - y0;
                    }
                    bool ok = sahipsiz == 0 && Mathf.Abs(enFark) <= 0.01f;
                    if (!ok) hata++;
                    sat.Add($"{(ok ? "TAMAM" : "HATA ")} {c.name}: cizici {rs.Length} (LODGroup {lgs.Length}, gruba bagli olmayan LOD parcasi {sahipsiz}), LOD1 en alt - LOD0 en alt en cok {enFark * 100f:F2} cm (kapi +-1)");
                }
                File.WriteAllLines(Path.Combine(cikti, "lod_denetim.txt"), sat);
            }
        }
        catch (Exception e) { hata++; File.AppendAllText(Path.Combine(cikti, "istisna.txt"), e.ToString()); }
        var satirlar = CesetYatir.Gunluk.ToList();
        string lodD = Path.Combine(cikti, "lod_denetim.txt");
        if (File.Exists(lodD)) satirlar.AddRange(File.ReadAllLines(lodD));
        string olcum = Path.Combine(cikti, "sonra", "sonuc.txt");
        if (File.Exists(olcum)) satirlar.AddRange(File.ReadAllLines(olcum));
        satirlar.Add($"BITTI hata={hata}");
        File.WriteAllLines(sonuc, satirlar);
        EditorApplication.Exit(0);
    }
}
