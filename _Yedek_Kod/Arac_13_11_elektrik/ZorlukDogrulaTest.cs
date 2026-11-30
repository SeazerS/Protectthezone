using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): zorluk tablosunun oyuna gercekten islendigini olcer (dalga, kutular, mola, baslangic,
// zombi can / hiz / hasar, polis yelegi, golge, dev bombasi, boss). -zdOut <klasor> -zdSeviye 0/1/2
public static class ZorlukDogrulaTest
{
    static string cikti;
    static int kare, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static readonly List<Dusman> benim = new List<Dusman>();
    static Dusman polis, kadin, dev, boss;
    static GameObject devKalip, bossKalip;
    static float polisCan, polisHiz, polisGuc, devBomba, bossCan, bossBomba;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);
    static float Fl(object o, string ad) => Convert.ToSingle(F(o, ad));

    public static void Run()
    {
        cikti = Arg("-zdOut") ?? "X:/elektrik/zorluk_dogrula";
        int seviye = int.Parse(Arg("-zdSeviye") ?? "1");
        Directory.CreateDirectory(cikti);
        // 23.11: KABUS kilitliyse Secili ZOR doner; test icin kilidi ac
        if (seviye >= 3) PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1);
        Zorluk.Secili = (Zorluk.Seviye)seviye;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
            if (kare > 3000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        var z = Zorluk.Simdiki;
        var st = gm.Stages[0];
        L($"ZORLUK {z.ad} (Secili {Zorluk.Secili}, PlayerPrefs {PlayerPrefs.GetInt("Zorluk", -1)})");
        float dogum = Fl(gm, "enemyOutTime"); int sayi = Convert.ToInt32(F(gm, "enemyNumber")); float sahneMola = Fl(gm, "asamaArasiBekleme");
        string turler = string.Join(", ", st.turler.Where(t => t != null && t.prefab != null).Select(t => $"{t.prefab.name}:{t.adet}->{Zorluk.Adet(t.adet, t.guclu)}{(t.guclu ? "(g)" : "")}"));
        L($"dalga 1 '{st.asamaAdi}': zombi {sayi} (dosya {st.totalEnemyCount}; turler {turler}); dogum araligi {dogum:F2} sn (dosya {st.spawnInterval} x {z.dogumAraligi}); ayni anda en fazla {Mathf.RoundToInt(st.azamiCanli * z.azamiCanli)} (dosya {st.azamiCanli} x {z.azamiCanli})");
        L($"kutular: mermi {gm.AmmoBox.spawnInterval:F1} sn (dosya {st.ammoBoxInterval} x {z.kutuAraligi}), kit {gm.HealthBox.HealtBoxTime} sn (dosya {st.healBoxInterval} x {z.kitAraligi}), bomba {gm.GranateBoxSpawner.GranatetBoxTime} sn (dosya {st.granateBoxInterval} x {z.bombaAraligi}); mermi kutusu miktar x{z.kutuMermi}");
        L($"mola {Mathf.Max(sahneMola, z.dalgaArasi):F0} sn (sahne {sahneMola}, tablo {z.dalgaArasi}); onarim kit basina +%{z.onarimMiktari * 100f:0} / {z.onarimSuresi} sn / bekleme {z.onarimBeklemesi}; yanki %{YankiProtokolu.HasarCarpani * 100f:0}; balta x{z.balta}; golge en az {z.golge}; boss cagri {string.Join("/", z.bossCagri)}");
        var mermiler = new List<string>();
        foreach (var w in gm.Weapons)
        {
            if (w == null) continue;
            var s = w.GetComponent<SilahTemel>();
            if (s == null || string.IsNullOrEmpty(s.SilahAdı)) continue;
            mermiler.Add(s.SilahAdı + " " + Kaynaklar.Al(Kaynaklar.MermiAnahtari(s.SilahAdı)));
        }
        L($"baslangic: mermi {string.Join(", ", mermiler)} (x{z.baslangicMermi}); bomba {Kaynaklar.Al(Kaynaklar.Bomba)} (+{z.baslangicBomba}); onarim kiti {Kaynaklar.Al(Kaynaklar.Saglik)}");
        float gece = gm.gunSistemi != null ? gm.gunSistemi.ZombiGecesi : 0f;
        L($"gece agirligi {gece:F2}, gece can x{Fl(gm, "geceCanCarpani")}, gece hiz x{Fl(gm, "geceHizCarpani")}, savunma hasar carpani {Fl(gm, "savunmaHasarCarpani")}; dalga 1 can x{st.canCarpani} hiz x{st.hizCarpani} hasar x{st.hasarCarpani}");
        adimBas = kare;
    }

    static GameObject Kalip(Func<GameObject, bool> sec) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).FirstOrDefault(p => p != null && sec(p));

    static Dusman Koy(GameObject kalip)
    {
        gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
        var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
        benim.Add(d);
        d.Durdur(true);
        return d;
    }

    static Transform Kemik(Dusman d, HumanBodyBones b) => d.GetComponent<Animator>().GetBoneTransform(b);

    static void Adimlar()
    {
        var z = Zorluk.Simdiki;
        if (G == 1)
        {
            var pk = Kalip(p => p.name.StartsWith("copzombie"));
            var kk = Kalip(p => p.name.StartsWith("Zombiegirl"));
            devKalip = Kalip(p => p.GetComponent<Dusman>().bombaHasari > 0f);
            var pd = pk.GetComponent<Dusman>();
            polisCan = pd.heal; polisGuc = pd.dusmanPower;
            // taban hız Start'ta NavMeshAgent'tan alınıyor (0 ise 3.5)
            polisHiz = pk.GetComponent<UnityEngine.AI.NavMeshAgent>().speed; if (polisHiz <= 0.01f) polisHiz = 3.5f;
            devBomba = devKalip != null ? devKalip.GetComponent<Dusman>().bombaHasari : 0f;
            polis = Koy(pk); kadin = Koy(kk); if (devKalip != null) dev = Koy(devKalip);
        }
        if (G > 1 && G < 30) { polis.Durdur(true); kadin.Durdur(true); if (dev != null) dev.Durdur(true); }
        if (G == 6)
        {
            var st = gm.Stages[0];
            float gece = gm.gunSistemi != null ? gm.gunSistemi.ZombiGecesi : 0f;
            float canBek = st.canCarpani * z.can * Mathf.Lerp(1f, Fl(gm, "geceCanCarpani"), gece);
            float hizBek = st.hizCarpani * Mathf.Lerp(1f, Fl(gm, "geceHizCarpani"), gece) * z.hiz;
            float hasarBek = st.hasarCarpani * z.hasar * Fl(gm, "savunmaHasarCarpani");
            L($"polis: can {polis.heal:F1} = prefab {polisCan} x {polis.heal / polisCan:F3} (beklenen x{canBek:F3}); hiz x{Fl(polis, "baseSpeed") / polisHiz:F3} (beklenen x{hizBek:F3}); savunma hasari x{polis.dusmanPower / polisGuc:F3} (beklenen x{hasarBek:F3})");
            var zr = polis.GetComponent<ZirhliZombi>();
            int vurus = 0; float gecen = 0f;
            float toplam = zr.Toplam;
            while (!zr.Kirik && vurus < 40) { gecen += polis.HasarSuz(20f, Kemik(polis, HumanBodyBones.Chest), false, polis.transform.position + Vector3.up * 1.2f, false); vurus++; }
            L($"polis yelegi: {toplam:F0} puan (beklenen {ZirhliZombi.VarsayilanZirh * z.can:F0}), oran basta {toplam > 0f && zr.ZirhOrani <= 1f}; 20'lik govde vurusuyla {vurus} vurusta kirildi (beklenen {Mathf.CeilToInt(ZirhliZombi.VarsayilanZirh * z.can / 14f)}), bu arada zombiye gecen {gecen:F0}");
            var gz = kadin.GetComponent<GolgeZombi>();
            L($"golge: en az gorunurluk {gz.enAz} (beklenen {z.golge})");
            if (dev != null) L($"dev ({devKalip.name}): bomba hasari {dev.bombaHasari:F0} = prefab {devBomba} x {dev.bombaHasari / devBomba:F2} (beklenen x{z.devBomba})");
        }
        if (G == 12)
        {
            // 5. dalga: boss
            gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { gm.Stages.Length - 1, 0f, false });
            var st5 = gm.Stages[gm.Stages.Length - 1];
            bossKalip = st5.bossPrefab;
            if (bossKalip != null)
            {
                var bd = bossKalip.GetComponent<Dusman>();
                bossCan = bd.heal; bossBomba = bd.bombaHasari;
                boss = Koy(bossKalip);
            }
            else L("boss prefabi yok?");
            string turler = string.Join(", ", st5.turler.Where(t => t != null && t.prefab != null).Select(t => $"{t.prefab.name}:{t.adet}->{Zorluk.Adet(t.adet, t.guclu)}{(t.guclu ? "(g)" : "")}"));
            L($"dalga 5 '{st5.asamaAdi}': zombi {Convert.ToInt32(F(gm, "enemyNumber"))} (dosya {st5.totalEnemyCount}; {turler}); kutular mermi {gm.AmmoBox.spawnInterval:F1} / kit {gm.HealthBox.HealtBoxTime} / bomba {gm.GranateBoxSpawner.GranatetBoxTime} sn");
        }
        if (G > 12 && G < 30 && boss != null) boss.Durdur(true);
        if (G == 18 && boss != null)
        {
            var st5 = gm.Stages[gm.Stages.Length - 1];
            L($"boss: can {boss.heal:F0} = prefab {bossCan} x {boss.heal / bossCan:F3} (beklenen dosya {st5.bossCanCarpani} x {z.bossCan} = {st5.bossCanCarpani * z.bossCan:F3}); bomba hasari x{(bossBomba > 0f ? boss.bombaHasari / bossBomba : 0f):F2} (beklenen x{z.bossBomba}); savunma hasari x{boss.dusmanPower / bossKalip.GetComponent<Dusman>().dusmanPower:F3} (beklenen {st5.bossHasarCarpani} x {z.hasar} x {Fl(gm, "savunmaHasarCarpani")} = {st5.bossHasarCarpani * z.hasar * Fl(gm, "savunmaHasarCarpani"):F3})");
        }
        if (G == 24) { L("BITTI hata=" + hata); Bitir(); }
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
