using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// mermi / kit / bomba noktalarını haritaya eşit dağıt (Oyun > Harita > Kutu noktalarini dagit)
public static class KutuNoktalari
{
    class Harita { public string sahne; public int mermi, saglik, bomba; public float mermiEnAz, mermiEnFazla; public Vector2 orta, ortaYari, kitOrta, kitYari; }
    static readonly Harita[] Haritalar =
    {
        // Şehir: jeneratörler güneydeki avluda (13.11 akşam), kutular onların çevresinde - kaldırım, oval yolun güneyi, otoparkın alt yarısı.
        // eskiden harita ortasına / her yere dağılıyordu, kit 145 m uzağa düşebiliyordu
        new Harita { sahne = "Assets/Scenes/SampleScene.unity",     mermi = 12, saglik = 7, bomba = 6, mermiEnAz = 12f, orta = new Vector2(8f, -40f), ortaYari = new Vector2(44f, 26f),
                     kitOrta = new Vector2(8f, -36f), kitYari = new Vector2(52f, 32f) },
        // Karantina dar, mermiye çok kolay ulaşılıyordu: en az 20 m uzakta
        new Harita { sahne = "Assets/Scenes/KarantinaSokagi.unity", mermi = 10, saglik = 6, bomba = 5, mermiEnAz = 20f },
    };
    static readonly string[] TurAdlari = { "mermi", "saglik", "bomba" };

    const float KenardanEnAz = 1.0f;
    const float ZombiKapisiUzakligi = 25f;
    const float SavunmaUzakligi = 4f;
    const float BaslangicUzakligi = 3f;
    const float AdayAraligi = 2f;
    const float DigerTurAgirligi = 1.4f;
    const int Tohum = 30102026;

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[KutuNoktalari] " + s); }

    [MenuItem("Oyun/Harita/Kutu noktalarini dagit (iki harita)")]
    public static void DagitMenu()
    {
        if (!EditorUtility.DisplayDialog("Kutu noktalari",
            "SampleScene ve KarantinaSokagi'nda mermi / saglik kiti / bomba dogma noktalari yeniden olusturulacak ve sahneler kaydedilecek.\n" +
            "Acik sahnedeki kaydedilmemis degisiklikler kaybolur.", "Dagit", "Vazgec")) return;
        Calistir(true);
        EditorUtility.DisplayDialog("Kutu noktalari", "Tamam. Ayrintilar Console'da.", "Tamam");
    }

    [MenuItem("Oyun/Harita/Kutu noktalarini raporla")]
    public static void RaporMenu() { Calistir(false); }

    public static void DagitBatch()
    {
        var a = Environment.GetCommandLineArgs();
        string cikti = Arg(a, "-kutuOut") ?? "kutu_noktalari.txt";
        bool uygula = Arg(a, "-kutuMod") != "rapor";
        try
        {
            Calistir(uygula);
            File.WriteAllText(cikti, log.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(cikti, e + "\n\n" + log, new UTF8Encoding(false));
            EditorApplication.Exit(2);
        }
    }

    static string Arg(string[] a, string ad) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Calistir(bool uygula)
    {
        log.Clear();
        foreach (var h in Haritalar)
        {
            if (!File.Exists(h.sahne)) { L("sahne yok, atlandi: " + h.sahne); continue; }
            var sahne = EditorSceneManager.OpenScene(h.sahne, OpenSceneMode.Single);
            Isle(sahne, h, uygula, true);
        }
        AssetDatabase.SaveAssets();
    }

    public static void SahneyiDagit(Scene sahne)
    {
        var h = Haritalar.FirstOrDefault(x => x.sahne == sahne.path);
        if (h == null) { Debug.LogWarning("[KutuNoktalari] bu sahne icin ayar yok: " + sahne.path); return; }
        Isle(sahne, h, true, false);
    }

    static void Isle(Scene sahne, Harita h, bool uygula, bool kaydet)
    {
        L("==== " + h.sahne);
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm == null || gm.HealthBox == null || gm.AmmoBox == null || gm.GranateBoxSpawner == null) { L("GameManager / kutu yoneticileri eksik"); return; }

        var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
        Vector3 baslangic = fpc != null ? fpc.transform.position : Vector3.zero;
        var yollar = new[] { gm.AmmoBox.gameObject, gm.HealthBox.gameObject, gm.GranateBoxSpawner.gameObject };
        var eski = new List<Vector3>[]
        {
            gm.AmmoBox.Point.Where(g => g != null).Select(g => g.transform.position).ToList(),
            gm.HealthBox.HealBoxPoint.Where(g => g != null).Select(g => g.transform.position).ToList(),
            gm.GranateBoxSpawner.GranateBoxPoint.Where(g => g != null).Select(g => g.transform.position).ToList(),
        };

        var adaylar = AdaylariUret(gm, baslangic);
        L($"yuruyulebilir aday nokta: {adaylar.Count} (aralik {AdayAraligi} m)");
        if (adaylar.Count < 40) throw new Exception("Cok az aday nokta: NavMesh yok mu? " + h.sahne);

        L("--- ESKI noktalar");
        Rapor(eski, adaylar);
        if (!uygula) return;

        int[] adet = { h.mermi, h.saglik, h.bomba };
        Func<int, Vector3, bool> uygun = (t, p) =>
        {
            if (t == 1)
            {
                if (h.kitYari.x <= 0f) return true;
                float kx = (p.x - h.kitOrta.x) / h.kitYari.x, kz = (p.z - h.kitOrta.y) / h.kitYari.y;
                // kit de üssün içine düşmesin
                return kx * kx + kz * kz <= 1f && (h.mermiEnAz <= 0f || Yatay(p, baslangic) >= h.mermiEnAz);
            }
            if (h.ortaYari.x > 0f)
            {
                float ex = (p.x - h.orta.x) / h.ortaYari.x, ez = (p.z - h.orta.y) / h.ortaYari.y;
                if (ex * ex + ez * ez > 1f) return false;
            }
            // bomba da üssün dibine düşmesin (Şehir); Karantina'da sadece mermi
            if (t == 2 && h.kitYari.x <= 0f) return true;
            float d = Yatay(p, baslangic);
            return (h.mermiEnAz <= 0f || d >= h.mermiEnAz) && (h.mermiEnFazla <= 0f || d <= h.mermiEnFazla);
        };
        var secilen = Sec(adaylar, adet, uygun);
        var yeni = secilen.Select(l => l.Select(i => adaylar[i]).ToList()).ToArray();
        L("--- YENI noktalar");
        Rapor(yeni, adaylar);
        L($"mermi noktalarinin baslangica uzakligi: eski ort. {eski[0].Average(p => Yatay(p, baslangic)):F0} m (en yakin {eski[0].Min(p => Yatay(p, baslangic)):F0}, en uzak {eski[0].Max(p => Yatay(p, baslangic)):F0}) -> " +
          $"yeni ort. {yeni[0].Average(p => Yatay(p, baslangic)):F0} m (en yakin {yeni[0].Min(p => Yatay(p, baslangic)):F0}, en uzak {yeni[0].Max(p => Yatay(p, baslangic)):F0})");
        if (h.ortaYari.x > 0f)
        {
            Vector3 o = new Vector3(h.orta.x, 0f, h.orta.y);
            foreach (int t in new[] { 0, 2 })
                L($"{TurAdlari[t]} haritanin ortasina uzaklik: eski ort. {eski[t].Average(p => Yatay(p, o)):F0} m (en uzak {eski[t].Max(p => Yatay(p, o)):F0}) -> " +
                  $"yeni ort. {yeni[t].Average(p => Yatay(p, o)):F0} m (en uzak {yeni[t].Max(p => Yatay(p, o)):F0})");
        }

        for (int t = 0; t < 3; t++)
        {
            float dy = EskiYukseklik(eski[t]);
            var konumlar = yeni[t].Select(p => new Vector3(p.x, p.y + dy, p.z)).ToList();
            Yaz(yollar[t], konumlar, t, gm);
            L($"{TurAdlari[t]}: {konumlar.Count} nokta yazildi (yukseklik payi {dy:F2})");
        }
        EditorSceneManager.MarkSceneDirty(sahne);
        if (kaydet) EditorSceneManager.SaveScene(sahne);
        var son = new[]
        {
            gm.AmmoBox.Point.Select(g => g.transform.position).ToList(),
            gm.HealthBox.HealBoxPoint.Select(g => g.transform.position).ToList(),
            gm.GranateBoxSpawner.GranateBoxPoint.Select(g => g.transform.position).ToList(),
        };
        L("--- SAHNEDEN OKUNAN (yazdiktan sonra)");
        Rapor(son, adaylar);
    }

    // yürünebilir yerlerden aday: duvar dibi, eşya içi, zombi kapısı yakını olmasın
    static List<Vector3> AdaylariUret(GameManager gm, Vector3 baslangic)
    {
        var tri = NavMesh.CalculateTriangulation();
        int uc = tri.indices.Length / 3;
        var kum = new double[uc];
        double toplam = 0;
        for (int i = 0; i < uc; i++)
        {
            Vector3 a = tri.vertices[tri.indices[i * 3]], b = tri.vertices[tri.indices[i * 3 + 1]], c = tri.vertices[tri.indices[i * 3 + 2]];
            toplam += 0.5 * Vector3.Cross(b - a, c - a).magnitude;
            kum[i] = toplam;
        }
        L($"NavMesh: {uc} ucgen, alan ~{toplam:F0} m2");

        var rnd = new System.Random(Tohum);
        int ornek = (int)Mathf.Clamp((float)(toplam / 0.6), 6000, 150000);
        var izgara = new Dictionary<(int, int, int), Vector3>();
        var spawnlar = gm.EnemySpawnPoint.Where(g => g != null).Select(g => g.transform.position).ToArray();
        var savunmalar = gm.EnemyAttackPoint.Where(g => g != null).Select(g => g.transform.position).ToArray();

        for (int n = 0; n < ornek; n++)
        {
            double r = rnd.NextDouble() * toplam;
            int lo = 0, hi = uc - 1;
            while (lo < hi) { int mid = (lo + hi) / 2; if (kum[mid] < r) lo = mid + 1; else hi = mid; }
            Vector3 a = tri.vertices[tri.indices[lo * 3]], b = tri.vertices[tri.indices[lo * 3 + 1]], c = tri.vertices[tri.indices[lo * 3 + 2]];
            float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble();
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            Vector3 p = a + u * (b - a) + v * (c - a);

            if (Yatay(p, baslangic) < BaslangicUzakligi) continue;
            if (spawnlar.Any(s => Yatay(p, s) < ZombiKapisiUzakligi)) continue;
            if (savunmalar.Any(s => Yatay(p, s) < SavunmaUzakligi)) continue;
            var anahtar = (Mathf.FloorToInt(p.x / AdayAraligi), Mathf.FloorToInt(p.z / AdayAraligi), Mathf.RoundToInt(p.y / 2f));
            if (izgara.ContainsKey(anahtar)) continue;
            izgara[anahtar] = p;
        }

        var sonuc = new List<Vector3>();
        NavMesh.SamplePosition(baslangic, out NavMeshHit kok, 6f, NavMesh.AllAreas);
        var yol = new NavMeshPath();
        int kenar = 0, katı = 0, tavan = 0, ulasilmaz = 0;
        foreach (var p in izgara.Values)
        {
            if (NavMesh.FindClosestEdge(p, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < KenardanEnAz) { kenar++; continue; }
            if (Physics.CheckBox(p + Vector3.up * 0.55f, new Vector3(0.45f, 0.4f, 0.45f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) { katı++; continue; }
            if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 3f, ~0, QueryTriggerInteraction.Ignore)) { tavan++; continue; }
            if (!NavMesh.CalculatePath(kok.position, p, NavMesh.AllAreas, yol) || yol.status != NavMeshPathStatus.PathComplete) { ulasilmaz++; continue; }
            sonuc.Add(p);
        }
        L($"elenen: kenar {kenar}, nesne icinde {katı}, tavan altinda {tavan}, yuruyerek ulasilamayan {ulasilmaz}");
        return sonuc;
    }

    static float Yatay(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }

    // her yeni nokta diğerlerinden en uzak yere, sonra birkaç tur düzelt
    static List<int>[] Sec(List<Vector3> aday, int[] adet, Func<int, Vector3, bool> uygun)
    {
        var rnd = new System.Random(Tohum + 1);
        var sec = new[] { new List<int>(), new List<int>(), new List<int>() };

        Vector3 orta = Vector3.zero;
        foreach (var p in aday) orta += p;
        orta /= aday.Count;
        int ilk = -1;
        for (int i = 0; i < aday.Count; i++)
            if (uygun(0, aday[i]) && (ilk < 0 || Yatay(aday[i], orta) < Yatay(aday[ilk], orta))) ilk = i;

        for (int t = 0; t < 3; t++)
        {
            for (int k = 0; k < adet[t]; k++)
            {
                int enIyi = -1; float enIyiPuan = -1f;
                if (t == 0 && k == 0) enIyi = ilk;
                else
                {
                    for (int i = 0; i < aday.Count; i++)
                    {
                        if (!uygun(t, aday[i])) continue;
                        float pn = Puan(aday, i, t, sec, -1, -1);
                        if (pn > enIyiPuan) { enIyiPuan = pn; enIyi = i; }
                    }
                }
                sec[t].Add(enIyi);
            }
        }

        for (int tur = 0; tur < 12; tur++)
        {
            int degisen = 0;
            var sira = new List<(int t, int k)>();
            for (int t = 0; t < 3; t++) for (int k = 0; k < sec[t].Count; k++) sira.Add((t, k));
            sira = sira.OrderBy(_ => rnd.Next()).ToList();
            foreach (var (t, k) in sira)
            {
                int enIyi = sec[t][k]; float enIyiPuan = Puan(aday, enIyi, t, sec, t, k);
                for (int i = 0; i < aday.Count; i++)
                {
                    if (!uygun(t, aday[i])) continue;
                    float pn = Puan(aday, i, t, sec, t, k);
                    if (pn > enIyiPuan + 0.01f) { enIyiPuan = pn; enIyi = i; }
                }
                if (enIyi != sec[t][k]) { sec[t][k] = enIyi; degisen++; }
            }
            if (degisen == 0) break;
        }
        return sec;
    }

    static float Puan(List<Vector3> aday, int i, int t, List<int>[] sec, int cikarT, int cikarK)
    {
        Vector3 p = aday[i];
        float ayni = float.PositiveInfinity, diger = float.PositiveInfinity;
        for (int tt = 0; tt < 3; tt++)
        {
            for (int k = 0; k < sec[tt].Count; k++)
            {
                if (tt == cikarT && k == cikarK) continue;
                float d = Vector3.Distance(p, aday[sec[tt][k]]);
                if (tt == t) ayni = Mathf.Min(ayni, d); else diger = Mathf.Min(diger, d);
            }
        }
        if (float.IsInfinity(ayni) && float.IsInfinity(diger)) return 1f;
        if (float.IsInfinity(diger)) return ayni;
        if (float.IsInfinity(ayni)) return diger * DigerTurAgirligi;
        return Mathf.Min(ayni, diger * DigerTurAgirligi);
    }

    static float EskiYukseklik(List<Vector3> eski)
    {
        var farklar = new List<float>();
        foreach (var p in eski)
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) farklar.Add(p.y - h.position.y);
        if (farklar.Count == 0) return 0.1f;
        farklar.Sort();
        return Mathf.Clamp(farklar[farklar.Count / 2], -0.1f, 0.6f);
    }

    static void Yaz(GameObject kapsayici, List<Vector3> konumlar, int tur, GameManager gm)
    {
        var mevcut = new List<Transform>();
        foreach (Transform c in kapsayici.transform) if (c.name.StartsWith("Point") || c.name.StartsWith("Nokta")) mevcut.Add(c);
        var liste = new List<GameObject>();
        for (int i = 0; i < konumlar.Count; i++)
        {
            GameObject g;
            if (i < mevcut.Count) g = mevcut[i].gameObject;
            else { g = new GameObject(); g.transform.SetParent(kapsayici.transform, false); }
            g.name = "Nokta_" + (i + 1).ToString("00");
            g.transform.position = konumlar[i];
            g.SetActive(true);
            liste.Add(g);
        }
        for (int i = mevcut.Count - 1; i >= konumlar.Count; i--) Object.DestroyImmediate(mevcut[i].gameObject);

        Component sahip = tur == 0 ? (Component)gm.AmmoBox : tur == 1 ? gm.HealthBox : gm.GranateBoxSpawner;
        var so = new SerializedObject(sahip);
        var dizi = so.FindProperty(tur == 0 ? "Point" : tur == 1 ? "HealBoxPoint" : "GranateBoxPoint");
        dizi.arraySize = liste.Count;
        for (int i = 0; i < liste.Count; i++) dizi.GetArrayElementAtIndex(i).objectReferenceValue = liste[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Rapor(List<Vector3>[] turler, List<Vector3> aday)
    {
        var hepsi = turler.SelectMany(l => l).ToList();
        L("  " + Ozet("HEPSI", hepsi, aday));
        for (int t = 0; t < 3; t++) L("  " + Ozet(TurAdlari[t], turler[t], aday));
    }

    static string Ozet(string ad, List<Vector3> nok, List<Vector3> aday)
    {
        if (nok.Count == 0) return ad + ": nokta yok";
        float minCift = float.PositiveInfinity, nnTop = 0f;
        for (int i = 0; i < nok.Count; i++)
        {
            float en = float.PositiveInfinity;
            for (int j = 0; j < nok.Count; j++) if (i != j) en = Mathf.Min(en, Vector3.Distance(nok[i], nok[j]));
            if (nok.Count > 1) { minCift = Mathf.Min(minCift, en); nnTop += en; }
        }
        var bosluk = new List<float>(aday.Count);
        foreach (var p in aday)
        {
            float en = float.PositiveInfinity;
            foreach (var q in nok) en = Mathf.Min(en, Vector3.Distance(p, q));
            bosluk.Add(en);
        }
        bosluk.Sort();
        return $"{ad}: {nok.Count} nokta; en yakin cift {(nok.Count > 1 ? minCift.ToString("F1") : "-")} m, komsu ort. {(nok.Count > 1 ? (nnTop / nok.Count).ToString("F1") : "-")} m; " +
               $"harita boslugu: ort. {bosluk.Average():F1} m, %90 {bosluk[(int)(bosluk.Count * 0.9f)]:F1} m, en buyuk {bosluk[bosluk.Count - 1]:F1} m";
    }
}
