using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Şehir zombi doğma noktaları: eskiden sadece en kuzeydeki yolun iki ucu vardı (jeneratöre 150 m, hep aynı yön).
// Artık çevredeki açıklıklardan: kuzey yol, bina arası, kuzeydoğu meydanı, batı ve doğu şerit (Oyun > Sehir Haritasi > Zombi dogma noktalari)
// 16.11: harita küçüldü (KarantinaSahne.SehirKucult: kuzey z 24, doğu x 66 tel çitle kapalı); noktalar çitin hemen dışındaki
// zombi kapılarında, oyuncu o kapılardan geçemez (görünmez duvar), zombi geçer
public static class SehirDogmaNoktalari
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string AdOnu = "Dusman_ÇıkacagıNokta";

    // (x, z, not) - kapı yerleri SehirSahne.SehirKucult ile aynı (KuzeyKapilari / DoguKapilari)
    static readonly (float x, float z, string not)[] Noktalar =
    {
        (-12f, 30.5f, "kuzey kapi bati (cit z 24, kapi x -12)"),
        (50f, 30.5f, "kuzey kapi dogu (cit z 24, kapi x 50; x 36'da devrik otobus)"),
        (-50.4f, -6.6f, "bati serit (cit yok)"),
        (74f, 6f, "dogu kapi kuzey (cit x 66, kapi z 6)"),
        (74f, -27f, "dogu kapi orta (cit x 66, kapi z -27)"),
        (74f, -48f, "dogu kapi guney (cit x 66, kapi z -48, guney cevre yolu)"),
    };

    [MenuItem("Oyun/Sehir Haritasi/Zombi dogma noktalari + kutular")]
    public static void Menu()
    {
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        string s = Kur();
        KutuNoktalari.SahneyiDagit(sahne);
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        Debug.Log("[SehirDogma] " + s);
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dogmaOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "sehir_dogma.txt";
        try
        {
            var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            string s = Kur();
            KutuNoktalari.SahneyiDagit(sahne);
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            File.WriteAllText(cikti, s, new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(cikti, e.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(2);
        }
    }

    // açık sahnede (SampleScene) noktaları kurar; SehirSahne de çağırıyor
    public static string Kur()
    {
        var sb = new StringBuilder();
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm == null) return "GameManager yok";
        var eski = gm.EnemySpawnPoint.Where(g => g != null).ToList();
        Transform ebeveyn = eski.Count > 0 ? eski[0].transform.parent : null;
        float yPayi = 0f;
        if (eski.Count > 0 && NavMesh.SamplePosition(eski[0].transform.position, out NavMeshHit eh, 3f, NavMesh.AllAreas))
            yPayi = Mathf.Clamp(eski[0].transform.position.y - eh.position.y, 0f, 0.6f);

        var yeni = new GameObject[Noktalar.Length];
        for (int i = 0; i < Noktalar.Length; i++)
        {
            var (x, z, not) = Noktalar[i];
            string ad = AdOnu + (i + 1);
            GameObject g = i < eski.Count ? eski[i] : null;
            if (g == null && ebeveyn != null) { var t = ebeveyn.Find(ad); if (t != null) g = t.gameObject; }
            if (g == null)
            {
                g = new GameObject(ad);
                if (ebeveyn != null) g.transform.SetParent(ebeveyn, false);
            }
            g.name = ad;
            Vector3 p = new Vector3(x, 1f, z);
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position + Vector3.up * yPayi;
            else sb.AppendLine("UYARI: NavMesh yok " + ad);
            g.transform.position = p;
            g.SetActive(true);
            yeni[i] = g;
            sb.AppendLine($"{ad}: {p} {not}");
        }
        // fazlası kalmasın
        foreach (var g in eski) if (!yeni.Contains(g)) { sb.AppendLine("silindi: " + g.name); Object.DestroyImmediate(g); }

        var so = new SerializedObject(gm);
        var dizi = so.FindProperty("EnemySpawnPoint");
        dizi.arraySize = yeni.Length;
        for (int i = 0; i < yeni.Length; i++) dizi.GetArrayElementAtIndex(i).objectReferenceValue = yeni[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine($"GameManager.EnemySpawnPoint = {yeni.Length} nokta");
        return sb.ToString();
    }
}
