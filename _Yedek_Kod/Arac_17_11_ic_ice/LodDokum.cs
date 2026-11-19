using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// sahnedeki LODGroup'lar ve adında "lod" geçen nesneler (LODGroup'suz, hepsi birden çizilenler): -executeMethod LodDokum.Batch -ldOut <klasor>
public static class LodDokum
{
    public static void Batch()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-ldOut") ?? "LodDokum";
        string sahne = Arg("-ldSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            var sb = new StringBuilder();
            var gruplar = Object.FindObjectsOfType<LODGroup>();
            sb.AppendLine("LODGroup sayisi: " + gruplar.Length);
            foreach (var g in gruplar.OrderBy(g => IcIceTarama.Yol(g.transform)))
            {
                var lods = g.GetLODs();
                sb.AppendLine("  " + IcIceTarama.Yol(g.transform) + "  lod " + lods.Length + "  [" + string.Join(" | ", lods.Select(l => l.screenRelativeTransitionHeight.ToString("F3") + ":" + string.Join(",", l.renderers.Where(r => r != null).Select(r => r.name)))) + "]");
            }
            sb.AppendLine("\nadinda 'lod' gecen nesneler (LODGroup'u olmayan ust):");
            foreach (var t in Object.FindObjectsOfType<Transform>().OrderBy(t => IcIceTarama.Yol(t)))
            {
                if (t.name.IndexOf("lod", StringComparison.OrdinalIgnoreCase) < 0 || t.name.StartsWith("grass_") || t.name.StartsWith("weed_") || t.name.StartsWith("nettle_")) continue;
                var mr = t.GetComponent<MeshRenderer>();
                bool grup = t.GetComponentInParent<LODGroup>() != null;
                sb.AppendLine("  " + IcIceTarama.Yol(t) + "  aktif " + t.gameObject.activeInHierarchy + "  renderer " + (mr != null ? (mr.enabled ? "acik" : "kapali") : "yok") + "  LODGroup " + grup);
            }
            File.WriteAllText(Path.Combine(cikti, "lod.txt"), sb.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }
}
