using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// 18.11: kullanıcı "SampleScene'de boss ortadan ve uzaktan gelsin": kuzeydeki T caddesinin üst ucu (haritanın ortası, jeneratörlere ~143 m;
// diğer doğma noktaları 76-117 m). Boss oradan ortadaki caddeden iner, kuzey-batı kapısından iç meydanın ortasına geçer (GameManager.bossDogmaNoktasi)
public static class SehirBossNoktasi
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string Ad = "Boss_CikisNoktasi";
    static readonly Vector3 Nokta = new Vector3(19f, 1f, 68f);

    [MenuItem("Oyun/Sehir Haritasi/Boss cikis noktasi (kuzeyin ortasi)")]
    public static void Menu()
    {
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        string s = Kur();
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        Debug.Log("[SehirBoss] " + s);
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-bnOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "sehir_boss.txt";
        try
        {
            var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            string s = Kur();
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

    public static string Kur()
    {
        var sb = new StringBuilder();
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm == null) return "GameManager yok";
        Transform ebeveyn = gm.EnemySpawnPoint != null && gm.EnemySpawnPoint.Length > 0 && gm.EnemySpawnPoint[0] != null ? gm.EnemySpawnPoint[0].transform.parent : null;
        GameObject g = gm.bossDogmaNoktasi != null ? gm.bossDogmaNoktasi.gameObject : null;
        if (g == null && ebeveyn != null) { var t = ebeveyn.Find(Ad); if (t != null) g = t.gameObject; }
        if (g == null)
        {
            g = new GameObject(Ad);
            if (ebeveyn != null) g.transform.SetParent(ebeveyn, false);
        }
        // diğer doğma noktaları gibi ağın biraz üstünde
        float yPayi = 0f;
        if (gm.EnemySpawnPoint.Length > 0 && NavMesh.SamplePosition(gm.EnemySpawnPoint[0].transform.position, out NavMeshHit eh, 3f, NavMesh.AllAreas))
            yPayi = Mathf.Clamp(gm.EnemySpawnPoint[0].transform.position.y - eh.position.y, 0f, 0.6f);
        Vector3 p = Nokta;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position + Vector3.up * yPayi;
        else sb.AppendLine("UYARI: NavMesh yok");
        g.transform.position = p;
        g.SetActive(true);
        var so = new SerializedObject(gm);
        so.FindProperty("bossDogmaNoktasi").objectReferenceValue = g.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        // jeneratörlere yol
        Vector3 hedef = Vector3.zero;
        foreach (var a in gm.EnemyAttackPoint) hedef += a.transform.position;
        hedef /= Mathf.Max(1, gm.EnemyAttackPoint.Length);
        var yol = new NavMeshPath();
        if (NavMesh.CalculatePath(p, hedef, NavMesh.AllAreas, yol))
        {
            float uz = 0f; for (int c = 1; c < yol.corners.Length; c++) uz += Vector3.Distance(yol.corners[c - 1], yol.corners[c]);
            sb.AppendLine($"{Ad}: {p} yol {yol.status} {uz:F0} m, kose {yol.corners.Length}");
        }
        else sb.AppendLine($"{Ad}: {p} YOL YOK");
        return sb.ToString();
    }
}
