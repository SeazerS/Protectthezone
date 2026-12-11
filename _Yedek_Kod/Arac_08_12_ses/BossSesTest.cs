using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable D - boss girisinde ses kapisi (SesKapisi) her donus yolunda acilir mi.
// Senaryolar: normal (Devret), atla1 / atla5 (1 ve 5 sn'de atlama), anormal (zaman olcegi bozulur), sonlandir, ondestroy, sahne (yeniden yukleme).
// Her biri: 4 zombi + boss (BatchtaOyna). Giristen 0.5 sn sonra kazanclar (zombi 0, kes 0, ortam 0.32) ve zombi kaynaklari ZOMBI sinifinda,
// bossunkiler KORU; donusten 1.5 sn sonra kapi acik (kazanc 1, takip 0) ve zombi dongu duzeyleri giris oncesiyle ayni (+-0.001).
// Kopyada ses kapali: calan ses degil, kapinin mantigi olculur (calan duzey player testinde, OtoTest07). -bsOut <klasor> [-bsSahne ...] [-bsSenaryo a,b]
public static class BossSesTest
{
    static string cikti, sahne;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static T Al<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);
    static void Yaz(object o, string ad, object v) => o.GetType().GetField(ad, O).SetValue(o, v);

    public static void Run()
    {
        cikti = Arg("-bsOut") ?? "E:/ptz_out/boss_ses_08_12/editor";
        sahne = Arg("-bsSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = true;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
            if (akis == null) akis = Akis();
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static IEnumerator Akis()
    {
        string[] senaryolar = (Arg("-bsSenaryo") ?? "normal,atla1,atla5,anormal,sonlandir,ondestroy,sahne").Split(',');
        gm = GameManager.Instance;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        // dogma dongusu durur; test zombileri jeneratorden uzakta ve yerinde (Karantina ilk kosuda jenerator yikildi, oyun bitti, giris hic baslamadi)
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        L($"sahne {sahne}, dalga {son + 1}, boss {gm.Stages[son].bossPrefab?.name}, senaryolar {string.Join(" ", senaryolar)}");
        yield return 20;
        foreach (string s in senaryolar)
        {
            var e = Senaryo(s.Trim());
            while (e.MoveNext()) yield return e.Current;
        }
    }

    static List<AudioSource> ZombiKaynaklari() => Dusman.Hepsi.Where(d => d != null && !d.OlduMu && d.GetComponent<BossZombi>() == null)
        .SelectMany(d => d.GetComponentsInChildren<AudioSource>(true)).ToList();

    static IEnumerator Senaryo(string ad)
    {
        L($"---- senaryo {ad}");
        if (gm == null) gm = GameManager.Instance;
        Time.timeScale = 1f;
        GameManager.isGamePaused = false;
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        yield return 20;
        int son = gm.Stages.Length - 1;
        var kalip = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null).Distinct().ToArray();
        Vector3 merkez = gm.bossDogmaNoktasi != null ? gm.bossDogmaNoktasi.position : gm.EnemySpawnPoint[0].transform.position;
        for (int i = 0; i < 4 && kalip.Length > 0; i++)
        {
            Cagir(gm, "DusmanOlustur", kalip[i % kalip.Length]);
            var d = Dusman.Hepsi.Last();
            var ajan = d.GetComponent<NavMeshAgent>();
            Vector3 p = merkez + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * (6f + i * 2f);
            if (ajan != null && NavMesh.SamplePosition(p, out NavMeshHit h, 6f, NavMesh.AllAreas)) { ajan.Warp(h.position); ajan.isStopped = true; }
        }
        yield return 20;
        var once = new Dictionary<int, float>();
        foreach (var s in ZombiKaynaklari()) once[s.GetInstanceID()] = s.volume;
        Kontrol(!SesKapisi.Kapali && SesKapisi.TakipSayisi == 0, $"{ad}: giris oncesi kapi acik (takip {SesKapisi.TakipSayisi})");
        var bp = gm.Stages[son].bossPrefab;
        Cagir(gm, "DusmanOlustur", bp);
        var boss = Dusman.Hepsi.LastOrDefault(d => d != null && d.GetComponent<BossZombi>() != null);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        int g = 0;
        while (!BossGirisi.Oynuyor && g++ < 1500)
        {
            // tani: giris neden baslamiyor
            if (g % 150 == 1)
            {
                var a = BossGirisi.Aktif;
                L($"   bekleniyor {g}. kare: giris {(a != null ? "var" : "yok")}{(a != null ? $" (bekleme {Al<float>(a, "bekleme"):F1} sn)" : "")}, gece iniyor {BossAtmosferi.GeceIniyor}, " +
                  $"boss {(boss != null ? boss.transform.position.ToString("F1") : "yok")}, duraklatma {GameManager.isGamePaused}, zaman {Time.timeScale:F2}, giris sahnesi {GirisSahnesi.Oynuyor}");
            }
            yield return 1;
        }
        if (!BossGirisi.Oynuyor) { Kontrol(false, $"{ad}: boss girisi 1500 karede baslamadi"); yield break; }
        var bg = BossGirisi.Aktif;
        // Fable D (bilgi): giris boyunca ortam sinifinin toplam etkin duzeyi sifira iniyor mu (Karantina'da gunduz gelen bossta gece ruzgari kenette 0)
        Func<float> ortamTop = () => Object.FindObjectsOfType<AudioSource>().Where(s => SesKapisi.Sinifla(s) == SesKapisi.Sinif.Ortam).Sum(s => SesKapisi.EtkinDuzey(s));
        float ortamOnce = ortamTop();
        // 0.5 sn (sinematik kendi saatiyle: 30 fps'te 15 kare)
        yield return 15;
        Kontrol(SesKapisi.Kapali && SesKapisi.ZombiKazanc < 0.001f && SesKapisi.KesKazanc < 0.001f && Mathf.Abs(SesKapisi.OrtamKazanc - SesKapisi.OrtamDuzeyi) < 0.01f,
            $"{ad}: giristen 0.5 sn sonra kazanclar (zombi {SesKapisi.ZombiKazanc:F3}, kes {SesKapisi.KesKazanc:F3}, ortam {SesKapisi.OrtamKazanc:F3})");
        var zk = ZombiKaynaklari();
        int yanlis = zk.Count(s => SesKapisi.Sinifla(s) != SesKapisi.Sinif.Zombi);
        Kontrol(zk.Count > 0 && yanlis == 0, $"{ad}: {zk.Count} zombi kaynagi ZOMBI sinifinda (yanlis {yanlis})");
        var bk = boss != null ? boss.GetComponentsInChildren<AudioSource>(true).ToList() : new List<AudioSource>();
        if (bg != null) bk.AddRange(bg.GetComponentsInChildren<AudioSource>(true));
        int bYanlis = bk.Count(s => SesKapisi.Sinifla(s) != SesKapisi.Sinif.Koru);
        Kontrol(bk.Count > 0 && bYanlis == 0, $"{ad}: {bk.Count} boss kaynagi KORU sinifinda (yanlis {bYanlis})");

        // donus yolu
        Func<float> zaman = () => bg != null ? Al<float>(bg, "zaman") : -1f;
        bool sahneYuklendi = false;
        g = 0;
        switch (ad)
        {
            case "atla1":
            case "atla5":
            {
                float hedef = ad == "atla1" ? 1f : 5f;
                while (bg != null && zaman() < hedef && g++ < 600) yield return 1;
                Yaz(bg, "atlandi", true);
                Yaz(bg, "atlaZamani", zaman());
                L($"{ad}: {zaman():F2} sn'de atlandi");
                break;
            }
            case "anormal":
                while (bg != null && zaman() < 2f && g++ < 600) yield return 1;
                Time.timeScale = 1f;
                L($"{ad}: {zaman():F2} sn'de zaman olcegi bozuldu");
                break;
            case "sonlandir":
                while (bg != null && zaman() < 2f && g++ < 600) yield return 1;
                Cagir(bg, "Sonlandir");
                L($"{ad}: {zaman():F2} sn'de Sonlandir");
                break;
            case "ondestroy":
                while (bg != null && zaman() < 2f && g++ < 600) yield return 1;
                L($"{ad}: {zaman():F2} sn'de BossGirisi yok edildi");
                Object.Destroy(bg.gameObject);
                break;
            case "sahne":
                while (bg != null && zaman() < 2f && g++ < 600) yield return 1;
                L($"{ad}: {zaman():F2} sn'de sahne yeniden yukleniyor");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                sahneYuklendi = true;
                break;
        }
        g = 0;
        float ortamEnAz = float.MaxValue;
        while (BossGirisi.Oynuyor && g++ < 900) { if (g % 10 == 0) ortamEnAz = Mathf.Min(ortamEnAz, ortamTop()); yield return 1; }
        if (ad == "normal") L($"BILGI {ad}: ortam toplam etkin duzey giris basinda {ortamOnce:F3}, giris boyunca en az {(ortamEnAz < float.MaxValue ? ortamEnAz : -1f):F3}{(ortamEnAz < 0.001f ? " (SIFIRA INDI)" : "")}");
        Kontrol(!BossGirisi.Oynuyor, $"{ad}: giris bitti / birakildi");
        // donusten 1.5 sn sonra (zaman olcegi 1: 45 kare)
        yield return 45;
        Kontrol(!SesKapisi.Kapali && SesKapisi.TakipSayisi == 0 && SesKapisi.ZombiKazanc >= 1f && SesKapisi.KesKazanc >= 1f && SesKapisi.OrtamKazanc >= 1f,
            $"{ad}: donusten 1.5 sn sonra kapi acik (takip {SesKapisi.TakipSayisi}, kazanc zombi {SesKapisi.ZombiKazanc:F3} kes {SesKapisi.KesKazanc:F3} ortam {SesKapisi.OrtamKazanc:F3})");
        if (sahneYuklendi)
        {
            gm = GameManager.Instance;
            Kontrol(gm != null && Mathf.Approximately(Time.timeScale, 1f), $"{ad}: sahne yeniden yuklendi (GameManager {(gm != null ? "var" : "yok")}, zaman {Time.timeScale:F2})");
            yield break;
        }
        int esit = 0, fark = 0; string ornek = "";
        foreach (var s in ZombiKaynaklari())
        {
            if (!once.TryGetValue(s.GetInstanceID(), out float o)) continue;
            if (Mathf.Abs(s.volume - o) <= 0.001f) esit++; else { fark++; if (ornek == "") ornek = $"{s.name} {s.volume:F3} / once {o:F3}"; }
        }
        Kontrol(esit > 0 && fark == 0, $"{ad}: zombi kaynak duzeyleri giris oncesiyle ayni (esit {esit}, farkli {fark}{(ornek != "" ? ": " + ornek : "")})");
        // anormal cikis: zamani baska sistem aldi; BossGirisi duraklatma bayragini o sisteme birakir (zamanBizde=false), D kapisinin disinda
        if (ad == "anormal") L($"BILGI {ad}: zaman {Time.timeScale:F2}, duraklatma {GameManager.isGamePaused} (zamani alan sistemin isi)");
        else Kontrol(Mathf.Approximately(Time.timeScale, 1f) && !GameManager.isGamePaused, $"{ad}: zaman 1, oyun akiyor ({Time.timeScale:F2}, duraklatma {GameManager.isGamePaused})");
        GameManager.isGamePaused = false;
        // sonraki senaryoya: boss ve giris kalintisi temizlenir
        if (boss != null) Object.Destroy(boss.gameObject);
        g = 0;
        while (BossGirisi.Aktif != null && g++ < 300) yield return 1;
        if (BossGirisi.Aktif != null) Object.Destroy(BossGirisi.Aktif.gameObject);
        yield return 10;
    }
}
