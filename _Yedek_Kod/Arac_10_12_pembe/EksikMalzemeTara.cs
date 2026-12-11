using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada): 10.12 sahnedeki "eksik malzeme" (yaml'da projede olmayan guid) yuvalari editorde ne goruyor: Sehir'de FireHydrant / Tree / Manhole /
// Building_LevelModularShell_Mid LOD ciziciler. Her yuvanin malzemesi, alt ag sayisi, aktiflik, LOD gruplari. -emOut <klasor> [-emSahne <yol>]
public static class EksikMalzemeTara
{
    public static void Run()
    {
        var x = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(x, "-emOut"); string cikti = i >= 0 ? x[i + 1] : "E:/ptz_out/eksik_malzeme";
        int j = Array.IndexOf(x, "-emSahne"); string sahne = j >= 0 ? x[j + 1] : "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            string[] adlar = { "FireHydrant", "Tree", "Manhole", "Building_LevelModularShell_Mid" };
            int sorunlu = 0, toplam = 0;
            foreach (var r in Object.FindObjectsOfType<Renderer>(true))
            {
                string yol = Yol(r.transform);
                if (!adlar.Any(a => yol.Contains(a))) continue;
                toplam++;
                var mf = r.GetComponent<MeshFilter>(); var smr = r as SkinnedMeshRenderer;
                int alt = smr != null && smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : -1;
                var ms = r.sharedMaterials;
                string mal = string.Join(" | ", ms.Select(m => ReferenceEquals(m, null) ? "NULL" : m == null ? "YOK_EDILMIS" : m.name + " (" + m.shader.name + ")"));
                bool bos = ms.Where((m, k) => k < alt && (ReferenceEquals(m, null) || m == null)).Any();
                if (bos) sorunlu++;
                var lg = r.GetComponentInParent<LODGroup>();
                sb.AppendLine($"{(bos ? "PEMBE?" : "     ")} {yol} aktif {r.gameObject.activeInHierarchy} etkin {r.enabled} altAg {alt} yuva {ms.Length} [{mal}] LODGroup {(lg != null ? "var" : "yok")}");
            }
            sb.AppendLine($"TOPLAM {toplam} cizici, alt ag araliginda bos malzeme olan {sorunlu}");
        }
        catch (Exception e) { sb.AppendLine("ISTISNA " + e); }
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    static string Yol(Transform t)
    {
        var l = new System.Collections.Generic.List<string>();
        for (int i = 0; t != null && i < 6; i++, t = t.parent) l.Add(t.name);
        l.Reverse();
        return string.Join("/", l);
    }
}
