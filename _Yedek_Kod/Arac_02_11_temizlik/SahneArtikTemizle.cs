using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): iki oyun sahnesindeki kapali artik nesneleri sil (sahnede duran zombi kopyalari, eski ses nesneleri...).
// Guvenlik: sahnedeki HICBIR bilesen o nesneye / altindakilere referans vermiyorsa siler, yoksa dokunmaz.
// -saOut <dosya> [-saUygula]
public static class SahneArtikTemizle
{
    static readonly string[] Adaylar =
    {
        "Zombiegirl W Kurniawan", "Warzombie F Pedroso", "Pumpkinhulk L Shaw", "Parasite L Starkie", "Girlscout T Masuyama",
        "copzombie_l_actisdato", "Zombie_Normal", "Zombie_Run", "Zombie_Steps", "Zombie_Death", "Atmospheric",
        "Shop_B_prefab", "Supermaket_prefab", "Building_C1_prefab", "Building_D1_prefab", "Building_Q_prefab", "Shop_A_prefab",
    };

    public static void Run()
    {
        string cikti = "X:/sahne_artik.txt";
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-saOut");
        if (i0 >= 0 && i0 + 1 < a.Length) cikti = a[i0 + 1];
        bool uygula = Array.IndexOf(a, "-saUygula") >= 0;
        var sb = new StringBuilder();
        try
        {
            foreach (string yol in new[] { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" })
            {
                var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
                sb.AppendLine("== " + yol);
                var hepsi = sahne.GetRootGameObjects().SelectMany(k => k.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
                var adaylar = hepsi.Where(g => !g.activeSelf && Adaylar.Contains(g.name) && (g.transform.parent == null || g.transform.parent.gameObject.activeInHierarchy)).ToList();
                // aday agaclarindaki butun nesneler + bilesenler
                var hedefler = new HashSet<UnityEngine.Object>();
                var sahibi = new Dictionary<UnityEngine.Object, GameObject>();
                foreach (var g in adaylar)
                    foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    {
                        hedefler.Add(t.gameObject); sahibi[t.gameObject] = g;
                        foreach (var c in t.GetComponents<Component>()) if (c != null) { hedefler.Add(c); sahibi[c] = g; }
                    }
                // referans tarama: aday disindaki her bilesen
                var engelli = new Dictionary<GameObject, string>();
                foreach (var g in hepsi)
                {
                    if (hedefler.Contains(g)) continue;
                    foreach (var c in g.GetComponents<Component>())
                    {
                        if (c == null || c is Transform) continue;
                        var so = new SerializedObject(c);
                        var it = so.GetIterator();
                        bool ilk = true;
                        while (it.Next(ilk))
                        {
                            ilk = false;
                            if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                            if (hedefler.Contains(it.objectReferenceValue))
                            {
                                var sahip = sahibi[it.objectReferenceValue];
                                if (!engelli.ContainsKey(sahip)) engelli[sahip] = Yol(g.transform) + " [" + c.GetType().Name + "." + it.propertyPath + "]";
                            }
                        }
                    }
                }
                int silinen = 0, nesne = 0;
                foreach (var g in adaylar)
                {
                    int n = g.GetComponentsInChildren<Transform>(true).Length;
                    if (engelli.TryGetValue(g, out var kim)) { sb.AppendLine($"  KALDI  {g.name} [{n}] <- referans: {kim}"); continue; }
                    sb.AppendLine($"  {(uygula ? "SILINDI" : "silinecek")} {g.name} [{n}]");
                    silinen++; nesne += n;
                    if (uygula) UnityEngine.Object.DestroyImmediate(g);
                }
                sb.AppendLine($"  toplam {silinen} dal, {nesne} nesne");
                if (uygula && silinen > 0) { EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne); sb.AppendLine("  sahne kaydedildi"); }
            }
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;
}
