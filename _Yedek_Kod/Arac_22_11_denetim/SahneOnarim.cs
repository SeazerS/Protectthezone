using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, duzenleme modu): 22.11 denetiminde bulunan kayip modelli nesnelerin onarimi (Sehir).
// Sahnede mesh'i / malzemesi kayip (varlik projede yok) LOD parcalari vardi: uzaklasinca LODGroup o parcaya geciyor, nesne KAYBOLUYORDU
// (agaclar, bir bina); yangin musluklari ve rogar kapagi hic gorunmuyordu; binanin MeshCollider'i bostu (icinden gecilir).
//   - LODGroup: mesh'i kayip seviyeler atilir, saglam seviyeler kalir (son saglam seviye eski en uzak esige kadar gorunur)
//   - hic saglam seviyesi kalmayan nesne (gorunmez) kapatilir
//   - bos MeshCollider: saglam LOD mesh'i varsa o atanir
// -soOut <klasor> [-soSahne Assets/Scenes/SampleScene.unity] [-soKuru 1 = sadece rapor, kaydetme]
public static class SahneOnarim
{
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Arg(string ad, string varsayilan)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, ad);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : varsayilan;
    }

    static string Yol(Transform t)
    {
        var s = t.name; int n = 0;
        for (var u = t.parent; u != null && n < 5; u = u.parent, n++) s = u.name + "/" + s;
        return s;
    }

    static bool Saglam(Renderer r)
    {
        if (r == null) return false;
        if (r is SkinnedMeshRenderer smr) return smr.sharedMesh != null;
        var mf = r.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null;
    }

    public static void Run()
    {
        string cikti = Arg("-soOut", "E:/ptz_out/sahne_onarim");
        string sahneYolu = Arg("-soSahne", "Assets/Scenes/SampleScene.unity");
        bool kuru = Arg("-soKuru", "0") == "1";
        Directory.CreateDirectory(cikti);
        int hata = 0;
        try
        {
            var sahne = EditorSceneManager.OpenScene(sahneYolu, OpenSceneMode.Single);
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>(true);
            Vector3 oyuncu = fpc != null ? fpc.transform.position : Vector3.zero;
            L($"=== SAHNE ONARIM {sahneYolu} (kuru={kuru}) oyuncu {oyuncu:F1}");
            int degisen = 0, kapatilan = 0, carpistirici = 0;
            var islenen = new HashSet<GameObject>();

            foreach (var lg in Object.FindObjectsOfType<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                if (lods.Length == 0) continue;
                var saglam = new List<LOD>();
                var kayipParcalar = new List<Renderer>();
                float enKucukEsik = lods[lods.Length - 1].screenRelativeTransitionHeight;
                bool kayipVar = false;
                foreach (var l in lods)
                {
                    var iyi = l.renderers.Where(Saglam).ToArray();
                    var kotu = l.renderers.Where(r => r != null && !Saglam(r)).ToArray();
                    if (kotu.Length > 0 || l.renderers.Length == 0 || l.renderers.All(r => r == null)) kayipVar = true;
                    kayipParcalar.AddRange(kotu);
                    if (iyi.Length > 0) saglam.Add(new LOD(l.screenRelativeTransitionHeight, iyi));
                }
                if (!kayipVar) continue;
                float uzak = Vector3.Distance(lg.transform.position, oyuncu);
                bool carp = lg.GetComponentsInChildren<Collider>(true).Any(c => c.enabled && !c.isTrigger);
                if (saglam.Count == 0)
                {
                    L($"KAPAT   {Yol(lg.transform)} konum {lg.transform.position:F1} (oyuncuya {uzak:F0} m) hic saglam seviye yok, carpistirici {carp}");
                    if (!kuru) { Undo.RegisterFullObjectHierarchyUndo(lg.gameObject, "onarim"); lg.gameObject.SetActive(false); EditorUtility.SetDirty(lg.gameObject); }
                    kapatilan++;
                }
                else
                {
                    // son saglam seviye eski en uzak esige kadar gorunsun
                    var son = saglam[saglam.Count - 1];
                    saglam[saglam.Count - 1] = new LOD(Mathf.Min(son.screenRelativeTransitionHeight, enKucukEsik), son.renderers);
                    L($"LOD     {Yol(lg.transform)} konum {lg.transform.position:F1} (oyuncuya {uzak:F0} m) seviye {lods.Length} -> {saglam.Count}, kayip parca {kayipParcalar.Count}: {string.Join(", ", kayipParcalar.Select(r => r.name))}");
                    if (!kuru)
                    {
                        lg.SetLODs(saglam.ToArray());
                        lg.RecalculateBounds();
                        foreach (var r in kayipParcalar) { r.gameObject.SetActive(false); EditorUtility.SetDirty(r.gameObject); }
                        EditorUtility.SetDirty(lg);
                    }
                    degisen++;
                }
                islenen.Add(lg.gameObject);
            }

            // LODGroup'suz, mesh'i kayip gorunur parcalar
            foreach (var mf in Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf.sharedMesh != null) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
                if (mf.GetComponentInParent<LODGroup>(true) != null && islenen.Contains(mf.GetComponentInParent<LODGroup>(true).gameObject)) continue;
                // kodla mesh alan nesneler (calisma aninda doldurulan) olabilir: sadece kopuk referansli olanlar
                var so = new SerializedObject(mf);
                var p = so.FindProperty("m_Mesh");
                if (p == null || p.objectReferenceInstanceIDValue == 0) continue;
                L($"PARCA   {Yol(mf.transform)} konum {mf.transform.position:F1} mesh'i kayip, LODGroup yok -> renderer kapatildi");
                if (!kuru) { r.enabled = false; EditorUtility.SetDirty(r); }
                degisen++;
            }

            foreach (var mc in Object.FindObjectsOfType<MeshCollider>(true))
            {
                if (mc.sharedMesh != null) continue;
                var so = new SerializedObject(mc);
                var p = so.FindProperty("m_Mesh");
                if (p == null || p.objectReferenceInstanceIDValue == 0) continue;
                var aday = mc.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).OrderByDescending(f => f.sharedMesh.vertexCount).FirstOrDefault();
                float uzak = Vector3.Distance(mc.transform.position, oyuncu);
                bool ayniNesne = aday != null && aday.transform.localToWorldMatrix == mc.transform.localToWorldMatrix;
                L($"CARPIS  {Yol(mc.transform)} konum {mc.transform.position:F1} (oyuncuya {uzak:F0} m) MeshCollider bos, etkin {mc.enabled}, aday mesh {(aday != null ? aday.sharedMesh.name + " (" + aday.sharedMesh.vertexCount + " kose, " + Yol(aday.transform) + ", ayni donusum " + ayniNesne + ")" : "yok")}");
                if (!kuru && aday != null && ayniNesne)
                {
                    mc.sharedMesh = aday.sharedMesh;
                    EditorUtility.SetDirty(mc);
                    carpistirici++;
                }
                else if (!kuru && aday != null)
                {
                    // LOD parcasi baska donusumdeyse carpistiriciyi o parcaya tasi
                    var yeni = aday.gameObject.GetComponent<MeshCollider>();
                    if (yeni == null) yeni = aday.gameObject.AddComponent<MeshCollider>();
                    yeni.sharedMesh = aday.sharedMesh;
                    yeni.convex = false;
                    mc.enabled = false;
                    EditorUtility.SetDirty(mc); EditorUtility.SetDirty(aday.gameObject);
                    carpistirici++;
                    L("        -> carpistirici saglam LOD parcasina eklendi");
                }
            }

            L($"OZET lod duzeltilen {degisen}, kapatilan {kapatilan}, carpistirici {carpistirici}");
            // dogrulama: arac isiklari (script GUID onarimi) ve kopuk script
            int kopuk = 0;
            foreach (var t in Object.FindObjectsOfType<Transform>(true)) kopuk += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            var arac = Object.FindObjectsOfType<AracIsigi>(true);
            L($"DOGRULAMA kopuk script {kopuk}, AracIsigi {arac.Length} ({string.Join(", ", arac.Select(a => a.name + ":" + a.tur))})");
            if (kopuk > 0) hata++;
            if (!kuru)
            {
                EditorSceneManager.MarkSceneDirty(sahne);
                bool ok = EditorSceneManager.SaveScene(sahne);
                L("KAYIT " + ok);
                if (!ok) hata++;
            }
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; }
        L($"BITTI hata={hata}");
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(hata == 0 ? 0 : 1);
    }
}
