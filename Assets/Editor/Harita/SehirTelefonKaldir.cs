using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Şehir: üç low-poly telefon kulübesi gerçekçi haritaya uymuyor; kaldır, navigasyonu ve occlusion'ı yeniden hesapla
public static class SehirTelefonKaldir
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string PrefabYolu = "Assets/LowpolyStreetPack/Prefabs/StreetProps/Phone/Phone.prefab";
    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Telefon] " + s); }

    [MenuItem("Oyun/Sehir Haritasi/Telefon kulubelerini kaldir")]
    public static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        Kaldir(EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single));
        EditorUtility.DisplayDialog("Telefon kulubeleri", log.ToString(), "Tamam");
    }

    // -tkOut <log dosyasi>
    public static void Batch()
    {
        log.Clear();
        try { Kaldir(EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single)); }
        catch (Exception e) { L("HATA " + e); }
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-tkOut");
        if (i >= 0 && i + 1 < a.Length) File.WriteAllText(a[i + 1], log.ToString());
        EditorApplication.Exit(0);
    }

    static void Kaldir(Scene sahne)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabYolu);
        var kulubeler = sahne.GetRootGameObjects().SelectMany(k => k.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)
            .Where(g => PrefabUtility.IsAnyPrefabInstanceRoot(g) && PrefabUtility.GetCorrespondingObjectFromSource(g) == pf).ToList();
        L($"bulunan kulube {kulubeler.Count}");
        if (kulubeler.Count == 0) return;
        int once = NavMesh.CalculateTriangulation().indices.Length / 3;
        foreach (var g in kulubeler)
        {
            L($"  siliniyor {g.name} {g.transform.position}");
            Object.DestroyImmediate(g);
        }

        // kulübeler navigasyona pişmişti: yerleri zombiler için boşalsın
        Physics.SyncTransforms();
#pragma warning disable 618
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
#pragma warning restore 618
        L($"navmesh ucgen {once} -> {NavMesh.CalculateTriangulation().indices.Length / 3}");
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm != null)
        {
            int tam = 0, toplam = 0;
            foreach (var sp in gm.EnemySpawnPoint)
                foreach (var ap in gm.EnemyAttackPoint)
                {
                    toplam++;
                    if (!NavMesh.SamplePosition(sp.transform.position, out NavMeshHit sh, 10f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.SamplePosition(ap.transform.position, out NavMeshHit ah, 10f, NavMesh.AllAreas)) continue;
                    var yol = new NavMeshPath();
                    if (NavMesh.CalculatePath(sh.position, ah.position, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete) tam++;
                }
            L($"dogma -> savunma yollari: {tam}/{toplam} tam");
        }
        Vector3 yer = new Vector3(-51.09f, 0.33f, -51.71f);
        L($"kulube yeri navmesh'te: {NavMesh.SamplePosition(yer, out NavMeshHit yh, 0.5f, NavMesh.AllAreas)} ({(yh.hit ? Vector3.Distance(yh.position, yer).ToString("F2") : "-")} m)");
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        OklusyonYenile.Yenile(sahne);
        L("sahne kaydedildi, occlusion yenilendi");
    }
}
