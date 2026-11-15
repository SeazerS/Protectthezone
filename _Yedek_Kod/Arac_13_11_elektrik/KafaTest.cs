using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): kafaya giden mermi zombiyi isirlar mi? Her zombi turu yururken ve savururken: kameradan kafa kemigine
// (ve cevresine) isinlar; gorunen deri kafayi kesiyorsa fizik isini da ayni zombiye degmeli. Parcalanma.kafaKutusu kapali / acik
// -ktOut <klasor>
public static class KafaTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, tur;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static readonly List<Dusman> benim = new List<Dusman>();
    static List<GameObject> kaliplar;
    class Sayac { public int toplam, kacan, baskaKemik; }
    static readonly Dictionary<string, Sayac> yuruyus = new Dictionary<string, Sayac>(), saldiri = new Dictionary<string, Sayac>();
    static bool kutulu;
    static int saldiriSira;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-ktOut") ?? "X:/elektrik/kafa";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 45) return;
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        kaliplar = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).Where(p => p != null).Distinct().ToList();
        L("zombi turleri: " + string.Join(", ", kaliplar.Select(k => k.name)));
        adimBas = kare;
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Dogur()
    {
        benim.Clear();
        Parcalanma.kafaKutusu = kutulu;
        for (int i = 0; i < kaliplar.Count; i++)
        {
            gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kaliplar[i] });
            var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
            benim.Add(d);
            // kuzey yolda yan yana, guneye (jeneratore) yuruyecekler
            Vector3 p = new Vector3(-10f + i * 6f, 0.3f, -24f);
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
            var ag = d.GetComponent<NavMeshAgent>();
            d.transform.position = p;
            if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p);
            d.DusmanBelirtec(gm.EnemyAttackPoint[0]);
            d.dusmanPower = 0f;
        }
    }

    // bir zombinin kafasina onden ve yandan isinlar
    static void Olc(Dusman d, Dictionary<string, Sayac> tablo)
    {
        if (d == null || d.OlduMu) return;
        var an = d.GetComponent<Animator>();
        if (an == null || !an.isHuman) return;
        Transform kafa = an.GetBoneTransform(HumanBodyBones.Head);
        if (kafa == null) return;
        string ad = d.name.Replace("(Clone)", "");
        if (!tablo.TryGetValue(ad, out var s)) tablo[ad] = s = new Sayac();
        // kafanin ortasi: kafa kemigi ile tepesi arasi
        Transform tepe = null;
        foreach (Transform c in kafa) if (c.name.ToLower().Contains("top") || c.name.ToLower().Contains("end")) { tepe = c; break; }
        Vector3 merkez = tepe != null ? Vector3.Lerp(kafa.position, tepe.position, 0.5f) : kafa.position + Vector3.up * 0.08f * Mathf.Abs(d.transform.lossyScale.y);
        Vector3 ileri = d.transform.forward;
        foreach (float aci in new[] { 0f, 55f, -55f })
        {
            Vector3 yon = Quaternion.Euler(0f, aci, 0f) * -ileri;
            Vector3 goz = merkez + yon * 5f + Vector3.up * 0.25f;
            Vector3 sag = Vector3.Cross(Vector3.up, (merkez - goz).normalized).normalized;
            foreach (var (dx, dy) in new[] { (0f, 0f), (0.05f, 0f), (-0.05f, 0f), (0f, 0.05f), (0f, -0.05f), (0.04f, 0.04f), (-0.04f, 0.04f), (0.04f, -0.04f), (-0.04f, -0.04f) })
            {
                Vector3 hedef = merkez + sag * dx + Vector3.up * dy;
                Vector3 dir = (hedef - goz).normalized;
                // gorunen deri: kafa mi
                bool deriKafa = DusmanYuzeyi.Bul(d.gameObject, goz, dir, 0f, 9f, out Vector3 nokta, out _, out Transform kemik)
                                && kemik != null && d.Tepki != null && d.Tepki.KafaMi(kemik, nokta) == true;
                if (!deriKafa) continue;
                s.toplam++;
                bool vurdu = Physics.Raycast(goz, dir, out RaycastHit h, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Dusman vurulan = vurdu ? h.collider.GetComponentInParent<Dusman>() : null;
                if (vurulan != d) s.kacan++;
            }
        }
    }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 1) { kutulu = tur == 1; Dogur(); L($"tur {tur} ({(kutulu ? "kafa + gogus kutusu ACIK" : "eski: kutu YOK")}): {benim.Count} zombi dogdu"); }
                if (G >= 30 && G <= 120 && G % 4 == 0) foreach (var d in benim) Olc(d, yuruyus);
                if (G == 121)
                {
                    // savurus: olduklari yerde dursunlar, saldiri klipleri oynasin
                    foreach (var d in benim)
                    {
                        if (d == null) continue;
                        d.Durdur(true);
                        var an = d.GetComponent<Animator>();
                        if (an != null) an.CrossFadeInFixedTime("Saldiri", 0.12f, 0, 0f);
                    }
                    saldiriSira = 0;
                }
                if (G > 121 && G <= 230)
                {
                    if (G % 4 == 0) foreach (var d in benim) Olc(d, saldiri);
                    if (G == 170 || G == 200)
                        foreach (var d in benim)
                        {
                            var an = d != null ? d.GetComponent<Animator>() : null;
                            if (an != null) an.CrossFadeInFixedTime(G == 170 ? "Saldiri2" : "Saldiri", 0.12f, 0, 0f);
                        }
                }
                if (G == 231)
                {
                    Ozet();
                    foreach (var d in benim) if (d != null) Object.Destroy(d.gameObject);
                    benim.Clear();
                    yuruyus.Clear(); saldiri.Clear();
                    tur++;
                    if (tur >= 2) { Bitir(); return; }
                    adimBas = kare;
                }
                break;
        }
    }

    static void Ozet()
    {
        L($"=== tur {tur} ({(kutulu ? "KUTULU" : "ESKI")}) ===");
        int tY = 0, kY = 0, tS = 0, kS = 0;
        foreach (var ad in yuruyus.Keys.Union(saldiri.Keys))
        {
            yuruyus.TryGetValue(ad, out var y); saldiri.TryGetValue(ad, out var s);
            L($"  {ad,-28} yuruyus: kafaya giden {y?.toplam ?? 0,4} isin, iskalayan {y?.kacan ?? 0,4} | savurus: {s?.toplam ?? 0,4} isin, iskalayan {s?.kacan ?? 0,4}");
            tY += y?.toplam ?? 0; kY += y?.kacan ?? 0; tS += s?.toplam ?? 0; kS += s?.kacan ?? 0;
        }
        L($"  TOPLAM yuruyus {kY}/{tY} iskaladi (%{(tY > 0 ? 100f * kY / tY : 0f):F1}), savurus {kS}/{tS} (%{(tS > 0 ? 100f * kS / tS : 0f):F1})");
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
