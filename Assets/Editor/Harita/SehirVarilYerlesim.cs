using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// 19.11: kullanıcı "SampleScene'de patlayan objeleri orta kısımlara getir": kırmızı variller (Barrel_01*) ve gaz tüpleri (propane_tank*) şehrin
// dört bir yanındaki yığınlardaydı (Etkilesim.Kur bunları adına göre PatlayanVaril yapıyor). Uzaktakiler avlunun önündeki meydana, zombi
// yollarının birleştiği şeride taşınır (jeneratörlerin dibindekiler ve meydanda olanlar yerinde kalır). Yer dolu / ağ dışıysa çevresinde aranır.
// Menü: Oyun > Sehir Haritasi > Patlayan varilleri ortaya tasi; batch: -executeMethod SehirVarilYerlesim.Batch -svOut <klasor> [-svSadeceDokum]
public static class SehirVarilYerlesim
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    // meydan şeridi (orta): ring yolunun içi, avlunun kapısından kuzeye
    const float OrtaX0 = -16f, OrtaX1 = 46f, OrtaZ0 = -48f, OrtaZ1 = -22f;
    // avlu (jeneratör korumaları): dokunma
    const float AvluX0 = -6f, AvluX1 = 22f, AvluZ1 = -52f;

    // hedef yerler: zombi yolları (0,-50) (27,-50) (1,-35) (38,-42) (-4,-36) (48,-26) boyunca, kapı önü ve meydanın ortası
    static readonly Vector2[] VarilYerleri =
    {
        new Vector2(4f, -44f), new Vector2(13f, -43f), new Vector2(-4f, -40f), new Vector2(22f, -40f), new Vector2(8f, -35f), new Vector2(30f, -34f),
        new Vector2(-10f, -32f), new Vector2(16f, -29f), new Vector2(38f, -42f), new Vector2(0f, -26f), new Vector2(26f, -25f), new Vector2(44f, -30f),
        new Vector2(34f, -46f), new Vector2(-13f, -44f),
    };
    static readonly Vector2[] TupYerleri =
    {
        new Vector2(9f, -46f), new Vector2(-1f, -36f), new Vector2(19f, -36f), new Vector2(33f, -40f), new Vector2(5f, -30f), new Vector2(12f, -24f),
        new Vector2(-8f, -45f), new Vector2(40f, -36f), new Vector2(24f, -31f), new Vector2(-14f, -38f), new Vector2(42f, -46f), new Vector2(-6f, -28f),
    };

    [MenuItem("Oyun/Sehir Haritasi/Patlayan varilleri ortaya tasi")]
    public static void Menu()
    {
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        string s = Kur(false);
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        Debug.Log("[SehirVaril]\n" + s);
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-svOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "sehir_varil";
        bool sadeceDokum = Array.IndexOf(a, "-svSadeceDokum") >= 0;
        Directory.CreateDirectory(cikti);
        try
        {
            var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            string s = Kur(sadeceDokum);
            if (!sadeceDokum)
            {
                EditorSceneManager.MarkSceneDirty(sahne);
                EditorSceneManager.SaveScene(sahne);
            }
            File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), s, new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(2);
        }
    }

    class Esya { public GameObject go; public bool tup; public Vector3 eski; }

    static bool Ortada(Vector3 p) => p.x >= OrtaX0 && p.x <= OrtaX1 && p.z >= OrtaZ0 && p.z <= OrtaZ1;
    static bool Avluda(Vector3 p) => p.x >= AvluX0 && p.x <= AvluX1 && p.z <= AvluZ1;

    public static string Kur(bool sadeceDokum)
    {
        var sb = new StringBuilder();
        // Etkilesim.Kur ile aynı seçim: çarpıştırıcısı olan, adı Barrel_01 / propane_tank ile başlayan nesneler
        var esyalar = new List<Esya>();
        foreach (var c in Object.FindObjectsOfType<Collider>())
        {
            var go = c.gameObject;
            if (c.isTrigger) continue;
            bool varil = go.name.StartsWith("Barrel_01"), tup = go.name.StartsWith("propane_tank");
            if (!varil && !tup) continue;
            if (esyalar.Any(e => e.go == go)) continue;
            esyalar.Add(new Esya { go = go, tup = tup, eski = go.transform.position });
        }
        var gm = Object.FindObjectOfType<GameManager>();
        Vector3 merkez = Vector3.zero;
        if (gm != null && gm.EnemyAttackPoint != null && gm.EnemyAttackPoint.Length > 0)
        {
            foreach (var ap in gm.EnemyAttackPoint) merkez += ap.transform.position;
            merkez /= gm.EnemyAttackPoint.Length;
        }
        sb.AppendLine($"ONCE: {esyalar.Count(e => !e.tup)} varil, {esyalar.Count(e => e.tup)} tup; jenerator merkezi {merkez:F1}; orta serit x {OrtaX0}..{OrtaX1} z {OrtaZ0}..{OrtaZ1}");
        foreach (var e in esyalar.OrderBy(e => e.tup).ThenBy(e => Vector3.Distance(e.eski, merkez)))
            sb.AppendLine($"  {(e.tup ? "tup  " : "varil")} {e.go.name,-14} {e.eski.x,7:F1} {e.eski.z,7:F1}  jen {Vector3.Distance(e.eski, merkez),5:F0} m  {(Ortada(e.eski) ? "ORTADA" : Avluda(e.eski) ? "AVLUDA" : "uzak")}  ({YolAdi(e.go.transform)})");
        if (sadeceDokum) return sb.ToString();

        int tasinan = 0, atlanan = 0;
        foreach (bool tup in new[] { false, true })
        {
            var hedefler = tup ? TupYerleri : VarilYerleri;
            var grup = esyalar.Where(e => e.tup == tup).ToList();
            // dolu hedefler: zaten ortada olanların yakını
            var bos = hedefler.Where(h => !grup.Any(e => Ortada(e.eski) && Vector2.Distance(new Vector2(e.eski.x, e.eski.z), h) < 4f)).ToList();
            // uzaktan başlayarak taşı (avludakiler ve ortadakiler kalır)
            var adaylar = grup.Where(e => !Ortada(e.eski) && !Avluda(e.eski)).OrderByDescending(e => Vector3.Distance(e.eski, merkez)).ToList();
            sb.AppendLine($"{(tup ? "TUP" : "VARIL")}: {grup.Count} adet, ortada {grup.Count(e => Ortada(e.eski))}, avluda {grup.Count(e => Avluda(e.eski))}, aday {adaylar.Count}, bos hedef {bos.Count}");
            for (int k = 0; k < adaylar.Count && k < bos.Count; k++)
            {
                var e = adaylar[k];
                if (!Yerlestir(e.go, bos[k], tup ? 0.35f : 0.45f, out Vector3 yeni, out string not)) { atlanan++; sb.AppendLine($"  ATLANDI {e.go.name} hedef {bos[k]}: {not}"); continue; }
                tasinan++;
                sb.AppendLine($"  {e.go.name,-14} {e.eski.x,7:F1} {e.eski.z,7:F1} -> {yeni.x,7:F1} {yeni.y,5:F2} {yeni.z,7:F1}  {not}");
            }
        }
        sb.AppendLine($"SONRA: tasinan {tasinan}, atlanan {atlanan}; ortada {esyalar.Count(e => Ortada(e.go.transform.position) && !e.tup)} varil + {esyalar.Count(e => Ortada(e.go.transform.position) && e.tup)} tup");
        // zombi yolları hâlâ tam mı (variller NavMesh'i değiştirmez, yine de bak)
        if (gm != null)
        {
            Physics.SyncTransforms();
            var yol = new NavMeshPath();
            foreach (var sp in gm.EnemySpawnPoint)
            {
                bool ok = NavMesh.CalculatePath(sp.transform.position, merkez, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete;
                sb.AppendLine($"  yol {sp.name}: {(ok ? "tam" : "EKSIK")}");
            }
        }
        return sb.ToString();
    }

    static string YolAdi(Transform t)
    {
        var p = new List<string>();
        for (var u = t.parent; u != null && p.Count < 3; u = u.parent) p.Add(u.name);
        p.Reverse();
        return string.Join("/", p);
    }

    // hedefin çevresinde (spiral, 6 m'ye kadar) NavMesh üstünde ve boş bir yer; tabanı yere oturur
    static bool Yerlestir(GameObject go, Vector2 hedef, float yaricap, out Vector3 yeni, out string not)
    {
        yeni = go.transform.position; not = "";
        var kendi = go.GetComponentsInChildren<Collider>();
        foreach (var c in kendi) c.enabled = false;
        Physics.SyncTransforms();
        try
        {
            for (int n = 0; n < 40; n++)
            {
                float r = n == 0 ? 0f : 1f + n * 0.13f, a = n * 2.4f;
                var h2 = hedef + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!NavMesh.SamplePosition(new Vector3(h2.x, 1f, h2.y), out NavMeshHit nh, 1.2f, NavMesh.AllAreas)) continue;
                if (Vector2.Distance(new Vector2(nh.position.x, nh.position.z), h2) > 1.0f) continue;
                if (!Physics.Raycast(new Vector3(nh.position.x, nh.position.y + 3f, nh.position.z), Vector3.down, out RaycastHit zh, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (zh.collider.attachedRigidbody != null) continue;
                // çevre boş mu (eşyanın yüksekliği kadar)
                if (Physics.OverlapSphere(zh.point + Vector3.up * (yaricap + 0.45f), yaricap, ~0, QueryTriggerInteraction.Ignore).Length > 0) continue;
                if (Physics.OverlapSphere(zh.point + Vector3.up * (yaricap + 1.1f), yaricap, ~0, QueryTriggerInteraction.Ignore).Length > 0) continue;
                // eşyanın tabanı yere: görünen sınırın altı
                go.transform.position = new Vector3(zh.point.x, zh.point.y, zh.point.z);
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
                    go.transform.position += Vector3.up * (zh.point.y - b.min.y + 0.01f);
                }
                yeni = go.transform.position;
                not = n == 0 ? "hedefte" : $"hedeften {Vector2.Distance(new Vector2(yeni.x, yeni.z), hedef):F1} m kaydi";
                return true;
            }
            not = "bos yer yok";
            return false;
        }
        finally
        {
            foreach (var c in kendi) c.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
