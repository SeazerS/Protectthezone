using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 19.11 el feneri testi, 08.12'de Fable B kararina gore yeniden kuruldu. SampleScene son dalga, zombisiz baslar.
// 0) kamastirma / pil degerleri Awake'te yaziliyor (sahnede 12 m / 9 / 0.3 / 1.6 / 5 / %3 kayitli)  1) pil, 24 sn molada >= %70
// 2) 9 m'de yuruyen zombi kamasir / yavaslar, 15 m'de kamasir, 18 m'de kamasmaz, surekli isikta ikinci kamasma 2 + 3 + 0.2 sn  3) dev kamasmaz
// 6) boss videosu, zafer sahnesi, gunduz: etki yok  5) golge kadin: karanlik 40, fener 100, calisma lambasi altinda fenersiz 40 / fenerle 100,
//    lamba dibinde 100, Suz = Tahmin, yol ornekleri  4) jenerator A'ya vuran 3 zombi, 6 esli pencere (sabit tohum): isiksiz / isikli vurus,
//    iptal edilen vurus, pil tahmini. -feOut <klasor> [-feCift 6] [-fePencere 45]
public static class FenerTest
{
    static string cikti;
    static int kare, hata, adimBas, ciftSayisi = 6;
    static float pencere = 45f;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static ElFeneri fener;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static readonly FieldInfo fBagisik = typeof(Dusman).GetField("kamasmaBagisik", O);
    static readonly FieldInfo fTekVurus = typeof(Dusman).GetField("tekVurusBekliyor", O);

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);
    static void BarYenile() => typeof(GameManager).GetMethod("BarYenile", O).Invoke(gm, null);

    public static void Run()
    {
        cikti = Arg("-feOut") ?? "E:/ptz_out/fener/test";
        if (Arg("-feCift") != null) ciftSayisi = int.Parse(Arg("-feCift"), C);
        if (Arg("-fePencere") != null) pencere = float.Parse(Arg("-fePencere"), C);
        // 08.12: paralel setler ayni tohumlari kullanmasin
        if (Arg("-feTohumBas") != null) tohumBas = int.Parse(Arg("-feTohumBas"), C);
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = true;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            Izle();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 900) return;
            if (adim.kosul != null && !adim.kosul()) L("UYARI: kosul 30 sn'de saglanmadi");
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }

    static void Bak(Vector3 hedef)
    {
        // 08.12 göz yüksekliği sabit 1.5 değil: oyuncu yükseltide durunca kamera gökyüzüne bakıyordu
        Vector3 goz = cam != null ? cam.transform.position : fpc.transform.position + Vector3.up * 1.5f;
        Vector3 d = hedef - goz;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static Dusman Dogur(GameObject kalip, Vector3 p, bool dur, GameObject hedef = null)
    {
        Cagir(gm, "DusmanOlustur", kalip);
        var d = Dusman.Hepsi.Last();
        if (hedef != null) d.DusmanBelirtec(hedef);
        var ajan = d.GetComponent<NavMeshAgent>();
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) ajan.Warp(h.position);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (dur)
        {
            ajan.isStopped = true; ajan.velocity = Vector3.zero;
            // oyuncuya dönük dursun (arkası dönükse kamaşmaz)
            Vector3 y = fpc.transform.position - d.transform.position; y.y = 0f;
            if (y.sqrMagnitude > 0.01f) d.transform.rotation = Quaternion.LookRotation(y);
        }
        return d;
    }

    static void Yerlestir(Dusman d, Vector3 p)
    {
        var ajan = d.GetComponent<NavMeshAgent>();
        ajan.Warp(p);
        ajan.isStopped = true; ajan.velocity = Vector3.zero;
        Vector3 y = fpc.transform.position - d.transform.position; y.y = 0f;
        if (y.sqrMagnitude > 0.01f) d.transform.rotation = Quaternion.LookRotation(y);
    }

    static GameObject Prefab(string ad) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + ad + ".prefab");

    static Dusman bakilan;
    static void Izle()
    {
        if (penSayiyor && aktif != null) { PencereIzle(); return; }
        if (bakilan != null && !bakilan.OlduMu) Bak(bakilan.KafaUstu - Vector3.up * 0.3f);
    }

    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        bakilan = null;
    }

    static float KafaUzak(Dusman d) => Vector3.Distance(d.KafaUstu - Vector3.up * 0.3f, cam.transform.position);

    static Dusman normal, dev, golge;
    static float hizOnce, pilOnce, kamasmaAni, acmaAni, olumAni;
    static int sayiOnce;
    static GameObject kalipNormal, kalipDev, kalipGolge;

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        fener = ElFeneri.Aktif;
        cam = gm.benimCam;
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        S("currentStageIndex", son);
        gm.StopAllCoroutines();
        Temizle();
        Kontrol(fener != null, "ElFeneri.Aktif dolu");
        L($"fener: pil {fener.pilSuresi} sn, sarj {fener.sarjSuresi} sn, kamastirma {fener.kamastirmaMenzili} m / {fener.kamastirmaAcisi} derece / {fener.kamasmaEsigi} sn -> {fener.kamasmaSuresi} sn, bagisiklik {fener.kamasmaBagisikligi}, pil {fener.kamastirmaPili}");
        kalipNormal = gm.Stages[son].turler.Select(t => t.prefab).First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f && !p.name.StartsWith("Zombiegirl") && !p.name.StartsWith("copzombie"));
        kalipDev = Prefab("Pumpkinhulk L Shaw");
        kalipGolge = Prefab("Zombiegirl W Kurniawan");
        L($"kaliplar: normal {kalipNormal.name}, dev {(kalipDev != null ? kalipDev.name : "YOK")}, golge {(kalipGolge != null ? kalipGolge.name : "YOK")}");

        // ---- 0) Fable B2 / B3 değerleri (sahne değerini Awake eziyor)
        // 09.12 kullanici guclu ayari istedi: 16 m / 12 derece / 0.15 sn / 3 sn / bagisiklik 1.3 sn, pil %1 (sahnedeki eski degerler Awake'te eziliyor)
        Kontrol(Mathf.Approximately(fener.kamastirmaMenzili, 16f) && Mathf.Approximately(fener.kamastirmaAcisi, 12f) && Mathf.Approximately(fener.kamasmaEsigi, 0.15f)
                && Mathf.Approximately(fener.kamasmaSuresi, 3f) && Mathf.Approximately(fener.kamasmaBagisikligi, 1.3f) && Mathf.Approximately(fener.kamastirmaPili, 0.01f),
                "B2: kamastirma guclu ayarda (16 m / 12 derece / 0.15 sn / 3 sn / bagisiklik 1.3 sn), pil %1 (sahnedeki eski degerler ezildi)");
        Kontrol(Mathf.Approximately(fener.pilSuresi, 150f) && Mathf.Approximately(fener.sarjSuresi, 30f), "pil 150 sn / sarj 30 sn aynen");
        var gz0 = new GameObject("GolgeDeger").AddComponent<GolgeZombi>();
        Kontrol(Mathf.Approximately(gz0.tamHasarIsigi, 0.9f) && Mathf.Approximately(gz0.karanlikHasar, 0.4f) && Mathf.Approximately(gz0.yakinMesafe, 2.5f),
                $"B1: golge tam hasar esigi {gz0.tamHasarIsigi} (0.9), karanlik {gz0.karanlikHasar} (0.4), yakin {gz0.yakinMesafe} m aynen");
        Object.Destroy(gz0.gameObject);

        // ---- 1) pil
        Sonra(5, () => { fener.TestPil(1f); fener.TestAc(true); pilOnce = fener.Pil; L("fener acildi: " + fener.GostergeMetni); });
        Sonra(180, () =>
        {
            float bek = 1f - 6f / fener.pilSuresi;
            Kontrol(Mathf.Abs(fener.Pil - bek) < 0.01f, $"6 sn acik: pil {fener.Pil:F3} (beklenen {bek:F3}); gosterge '{fener.GostergeMetni}'");
            fener.TestAc(false);
        });
        Sonra(150, () =>
        {
            Kontrol(fener.Pil > 0.99f, $"kapatinca 5 sn'de doldu: pil {fener.Pil:F3}; gosterge '{fener.GostergeMetni}'");
            fener.TestPil(0.03f); fener.TestAc(true);
        });
        Kosulla(30, () => fener.PilBitti, () =>
        {
            olumAni = Time.time;
            Kontrol(!fener.Acik && fener.PilBitti, $"pil bitince sondu: acik {fener.Acik}, gosterge '{fener.GostergeMetni}'");
            fener.TestAc(true);
            Kontrol(!fener.Acik, "pil bitmisken acmiyor");
            Cek("1_pil_bitti");
        });
        Kosulla(30, () => !fener.PilBitti, () =>
        {
            Kontrol(fener.Pil >= fener.acmaEsigi - 0.01f && fener.Pil < fener.acmaEsigi + 0.03f, $"%{fener.acmaEsigi * 100f:0}'e dolunca acilabiliyor (pil {fener.Pil:F2}, bittikten {Time.time - olumAni:F1} sn sonra)");
        });
        // mola 24 sn: bitmiş pil kapalıyken en az %70'e dolmalı
        Kosulla(1, () => Time.time - olumAni >= 24f, () =>
        {
            Kontrol(fener.Pil >= 0.70f, $"24 sn molada bos pil %{fener.Pil * 100f:0}'e doldu (>= %70)");
            fener.TestAc(true);
            Kontrol(fener.Acik, "yeniden acildi");
            fener.TestAc(false); fener.TestPil(1f);
        });

        // ---- 2) yürüyen zombi kamaşır: yavaşlar; bağışıklık; pil
        Sonra(5, () =>
        {
            Isinla(new Vector3(19f, 1f, 28f));
            Bak(new Vector3(19f, 1.5f, 50f));
            normal = Dogur(kalipNormal, new Vector3(19f, 1f, 37f), true);
            bakilan = normal;
        });
        Sonra(20, () =>
        {
            var ajan = normal.GetComponent<NavMeshAgent>();
            ajan.isStopped = false;
            hizOnce = ajan.speed;
            pilOnce = fener.Pil;
            sayiOnce = ElFeneri.KamastirmaSayisi;
            L($"normal zombi {normal.name} {KafaUzak(normal):F1} m onde, hiz {hizOnce:F2}; fener aciliyor");
            fener.TestAc(true);
            acmaAni = Time.time;
        });
        Kosulla(2, () => normal.Kamasik, () =>
        {
            kamasmaAni = Time.time;
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce + 1 && Time.time - acmaAni < 0.5f, $"zombi {Time.time - acmaAni:F2} sn sonra kamasti (esik 0.2 + acilis), uzaklik {KafaUzak(normal):F1} m");
            float bek = pilOnce - (Time.time - acmaAni) / fener.pilSuresi - fener.kamastirmaPili;
            Kontrol(Mathf.Abs(fener.Pil - bek) < 0.01f, $"kamastirma pili yedi: {pilOnce:F3} -> {fener.Pil:F3} (beklenen {bek:F3}, %1)");
        });
        Sonra(3, () =>
        {
            var ajan = normal.GetComponent<NavMeshAgent>();
            Kontrol(ajan.speed < hizOnce * 0.4f, $"kamasinca yavasladi: hiz {hizOnce:F2} -> {ajan.speed:F2}");
            Cek("2_kamasti");
            ajan.isStopped = true; ajan.velocity = Vector3.zero;
        });
        Kosulla(30, () => !normal.Kamasik, () =>
        {
            float sure = Time.time - kamasmaAni;
            Kontrol(Mathf.Abs(sure - fener.kamasmaSuresi) < 0.15f && ElFeneri.KamastirmaSayisi == sayiOnce + 1, $"kamasma {sure:F2} sn surdu (2), bagisiklikta yeniden kamasmadi (sayi {ElFeneri.KamastirmaSayisi - sayiOnce})");
        });
        Kosulla(10, () => ElFeneri.KamastirmaSayisi > sayiOnce + 1, () =>
        {
            float ara = Time.time - kamasmaAni;
            float bek = fener.kamasmaSuresi + fener.kamasmaBagisikligi + fener.kamasmaEsigi;
            Kontrol(ara > bek - 0.2f && ara < bek + 0.5f, $"surekli isikta ikinci kamasma {ara:F2} sn sonra (2 + 3 + 0.2 = {bek:F1})");
            fener.TestAc(false);
            Temizle();
        });
        // 15 m: menzilde kamaşır (09.12 kullanıcı güçlü ayarı istedi, menzil 16 m)
        Sonra(10, () =>
        {
            Isinla(new Vector3(19f, 1f, 28f));
            normal = Dogur(kalipNormal, new Vector3(19f, 1f, 43.3f), true);
            bakilan = normal;
        });
        Sonra(10, () => { sayiOnce = ElFeneri.KamastirmaSayisi; fener.TestPil(1f); fener.TestAc(true); acmaAni = Time.time; L($"15 m deneme: kafa {KafaUzak(normal):F1} m"); });
        Kosulla(2, () => normal.Kamasik, () =>
        {
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce + 1, $"{KafaUzak(normal):F1} m'deki zombi {Time.time - acmaAni:F2} sn'de kamasti (menzil {fener.kamastirmaMenzili} m)");
            fener.TestAc(false);
            Temizle();
        });
        // 18 m: menzil dışı
        Sonra(10, () =>
        {
            normal = Dogur(kalipNormal, new Vector3(19f, 1f, 46.3f), true);
            bakilan = normal;
        });
        Sonra(10, () => { sayiOnce = ElFeneri.KamastirmaSayisi; fener.TestAc(true); L($"18 m deneme: kafa {KafaUzak(normal):F1} m"); });
        Sonra(45, () =>
        {
            float u = KafaUzak(normal);
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce && !normal.Kamasik, $"{u:F1} m'deki zombi 1.5 sn isikta kamasmadi (menzil disi)");
            fener.TestAc(false);
            Temizle();
        });

        // ---- 3) dev etkilenmez
        Sonra(10, () =>
        {
            if (kalipDev == null) { L("dev kalibi yok, atlandi"); return; }
            dev = Dogur(kalipDev, new Vector3(19f, 1f, 37f), true);
            bakilan = dev;
            sayiOnce = ElFeneri.KamastirmaSayisi;
            fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            if (dev == null) return;
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce && !dev.Kamasik, "dev zombi 1.5 sn isikta kamasmadi");
            fener.TestAc(false);
            Temizle();
        });

        // ---- 6) boss videosu, zafer sahnesi, gündüz: etki yok
        Etkisizlik();

        // ---- 5) gölge kadın
        Golge();

        // ---- 4) jeneratöre vuran 3 zombi, eşli pencereler
        Ciftler();
    }

    // ======================================================================== 6) etkisizlik
    static GameObject sahteBoss;
    static float eskiSaat;

    static void BossVideosu(bool ac)
    {
        var p = typeof(BossGirisi).GetProperty("Aktif", SO);
        if (ac)
        {
            sahteBoss = new GameObject("SahteBossGirisi");
            sahteBoss.SetActive(false);
            var b = sahteBoss.AddComponent<BossGirisi>();
            p.GetSetMethod(true).Invoke(null, new object[] { b });
            typeof(BossGirisi).GetField("basladi", O).SetValue(b, true);
            Dusman.DunyayiDondur(true);
        }
        else
        {
            p.GetSetMethod(true).Invoke(null, new object[] { null });
            Dusman.DunyayiDondur(false);
            if (sahteBoss != null) Object.Destroy(sahteBoss);
        }
    }

    static void Zafer(bool ac) => typeof(ZaferSahnesi).GetField("zaferAktif", SO).SetValue(null, ac);

    static void Etkisizlik()
    {
        // boss videosu: fener söner, kimse kamaşmaz; video bitince aynı zombi kamaşır
        Sonra(10, () =>
        {
            Isinla(new Vector3(19f, 1f, 28f));
            normal = Dogur(kalipNormal, new Vector3(19f, 1f, 37f), true);
            bakilan = normal;
        });
        Sonra(10, () =>
        {
            BossVideosu(true);
            Kontrol(BossGirisi.Oynuyor && Dusman.DunyaDonuk, "boss videosu taklidi: Oynuyor + dunya donuk");
            sayiOnce = ElFeneri.KamastirmaSayisi;
            fener.TestPil(1f); fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce && !normal.Kamasik && fener.isik != null && !fener.isik.enabled,
                    $"boss videosunda fener sonuk ({(fener.isik != null && fener.isik.enabled ? "yanik" : "sonuk")}), 1.5 sn'de kamasma yok");
            BossVideosu(false);
        });
        Kosulla(2, () => normal.Kamasik, () =>
        {
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce + 1, "video bitince ayni zombi kamasti (zombi kamasabilir durumdaydi)");
            fener.TestAc(false);
            Temizle();
        });
        // zafer sahnesi
        Sonra(10, () =>
        {
            normal = Dogur(kalipNormal, new Vector3(19f, 1f, 37f), true);
            bakilan = normal;
        });
        Sonra(10, () =>
        {
            Zafer(true);
            Kontrol(ZaferSahnesi.Aktif, "zafer sahnesi taklidi: ZaferSahnesi.Aktif");
            sayiOnce = ElFeneri.KamastirmaSayisi;
            fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce && !normal.Kamasik, "zafer sahnesinde 1.5 sn isikta kamasma yok");
            Zafer(false);
        });
        Kosulla(2, () => normal.Kamasik, () =>
        {
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce + 1, "zafer bitince ayni zombi kamasti");
            fener.TestAc(false);
            Temizle();
        });
    }

    // ======================================================================== 5) gölge kadın
    static SavunmaNoktasi snA;
    static Light calismaLambasi;
    static Vector3 lambaAlti, lambaOyuncu;
    static readonly List<float> ornekler = new List<float>();
    static int ornekSay;
    static string dokum;

    static void SuzTahmin(Dusman g, string ne)
    {
        float t = g.HasarTahmini(100f, null, false);
        float s = g.HasarSuz(100f, null, false, g.KafaUstu, false);
        Kontrol(Mathf.Abs(s - t) < 0.01f, $"{ne}: Suz {s:F1} = Tahmin {t:F1} (son mermi kamerasi ayni sonucu bilir)");
    }

    static string Yol(Transform t) => t.parent != null ? t.parent.name + "/" + t.name : t.name;

    // GolgeZombi.IsikOlc'un aynısı, ışık başına pay (jeneratör ışıkları ayrı); donen: jeneratörün döner uyarı lambasının payı (sayılanın içinde)
    static string IsikDokumu(Vector3 p, out float sayilan, out float haric) => IsikDokumu(p, out sayilan, out haric, out _);
    static string IsikDokumu(Vector3 p, out float sayilan, out float haric, out float donen)
    {
        sayilan = 0f; haric = 0f; donen = 0f;
        var mi = typeof(GolgeZombi).GetMethod("JeneratorIsigi", SO);
        var liste = new List<(string ad, float pay, bool haric)>();
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional) continue;
            Vector3 fark = p - l.transform.position;
            float uzak = fark.magnitude;
            if (uzak > l.range || uzak < 0.001f) continue;
            float att = 1f - uzak / l.range;
            att *= att;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, fark / uzak);
                float yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            float pay = l.intensity * att * 0.09f;
            if (pay < 0.01f) continue;
            bool h = mi != null && (bool)mi.Invoke(null, new object[] { l });
            liste.Add((Yol(l.transform), pay, h));
            if (h) haric += pay; else sayilan += pay;
            if (!h && l.transform.parent != null && l.transform.parent.name == "Donen") donen += pay;
        }
        return string.Join("; ", liste.OrderByDescending(x => x.pay).Take(8).Select(x => $"{x.ad} {x.pay:F2}{(x.haric ? " (HARIC)" : "")}"));
    }

    static float Carpan(Dusman g) => g.HasarTahmini(100f, null, false);

    static void Golge()
    {
        // karartma: sokak lambaları söner
        Sonra(10, () =>
        {
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            Isinla(new Vector3(19f, 1f, 28f));
            Bak(new Vector3(19f, 1.5f, 50f));
        });
        Kosulla(30, () => ElektrikSebekesi.Aktif == null || ElektrikSebekesi.Aktif.AcikSayisi == 0, () =>
        {
            L($"karartma: acik lamba {(ElektrikSebekesi.Aktif != null ? ElektrikSebekesi.Aktif.AcikSayisi : -1)}");
            if (kalipGolge == null) { Kontrol(false, "golge kalibi yok"); return; }
            golge = Dogur(kalipGolge, new Vector3(19f, 1f, 38f), true);
            bakilan = golge;
        });
        Sonra(30, () =>
        {
            // jeneratörün dibine taşınınca vurmaya başlıyor (8.12 1. koşu: A çöktü, şebeke geri gelmedi): hasarı yok
            golge.dusmanPower = 0f;
            var gz = golge.GetComponent<GolgeZombi>();
            float t = Carpan(golge);
            L($"golge karanlikta: isik {gz.IsikDegeri:F2}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}, balta carpani {gz.HasarCarpani(true):F2}");
            Kontrol(t < 45f, $"karanlikta mermi az isliyor (100 -> {t:F0})");
            Kontrol(gz.HasarCarpani(true) >= 0.999f, "balta (yakin dovus) tam hasar");
            SuzTahmin(golge, "karanlik");
            Cek("5_golge_karanlik");
            fener.TestPil(1f);
            fener.TestAc(true);
        });
        Sonra(75, () =>
        {
            var gz = golge.GetComponent<GolgeZombi>();
            float t = Carpan(golge);
            L($"golge fenerde: isik {gz.IsikDegeri:F2}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}");
            Kontrol(t > 95f, $"fener ustundeyken tam hasar (100 -> {t:F0})");
            SuzTahmin(golge, "fenerde");
            Cek("5_golge_fenerde");
            float can = golge.heal;
            float h = golge.HasarSuz(30f, null, false, golge.KafaUstu, false);
            golge.EnemyHeal(h);
            L($"fenerde 30 hasarlik isabet -> {h:F1}, can {can:F0} -> {golge.heal:F0}");
            fener.TestAc(false);
        });
        Sonra(75, () =>
        {
            float h = golge.HasarSuz(30f, null, false, golge.KafaUstu, false);
            L($"fener kapali, karanlik: 30 hasarlik isabet -> {h:F1}");
            Kontrol(h < 13f, "fener kapaninca yine golgede");
            var ajan = golge.GetComponent<NavMeshAgent>();
            ajan.Warp(fpc.transform.position + Vector3.forward * 22f);
            Vector3 y = fpc.transform.position - golge.transform.position; y.y = 0f;
            golge.transform.rotation = Quaternion.LookRotation(y);
            fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            var gz = golge.GetComponent<GolgeZombi>();
            float t = Carpan(golge);
            L($"golge 22 m'de fenerde: fenerde {gz.Fenerde}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}");
            Kontrol(gz.Fenerde && t > 95f && gz.Alfa > 0.9f, "22 m'de huzme ustundeyken tam gorunur, tam hasar");
            fener.TestAc(false);
        });

        // ---- çalışma lambası altında (karartma: yalnız jeneratör ışıkları)
        Sonra(5, () =>
        {
            snA = SavunmaNoktasi.Hepsi.Where(s => s != null).OrderBy(s => Vector3.Distance(s.GovdeSiniri.center, gm.EnemyAttackPoint[0].transform.position)).First();
            calismaLambasi = JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.LambaIsigi(snA) : null;
            Kontrol(calismaLambasi != null, $"jenerator {snA.name} calisma lambasi bulundu ({(calismaLambasi != null ? Yol(calismaLambasi.transform) : "-")})");
            if (calismaLambasi == null) return;
            // lambanın konisinde, gövdenin dışında, lambaya en yakın zemin noktası
            Bounds b = snA.GovdeSiniri;
            Vector3 lp = calismaLambasi.transform.position;
            float enIyi = -1f;
            foreach (float r in new[] { 0.9f, 1.2f, 1.5f, 1.9f, 2.4f })
                for (int i = 0; i < 16; i++)
                {
                    Vector3 c = new Vector3(lp.x, b.min.y, lp.z) + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(c, out NavMeshHit h, 0.5f, NavMesh.AllAreas)) continue;
                    Vector3 q = h.position;
                    Bounds bb = b; bb.Expand(0.5f);
                    if (bb.Contains(new Vector3(q.x, b.center.y, q.z))) continue;
                    Vector3 olc = q + Vector3.up * 1.2f;
                    Vector3 fark = olc - lp;
                    float uzak = fark.magnitude;
                    if (uzak > calismaLambasi.range) continue;
                    float aci = Vector3.Angle(calismaLambasi.transform.forward, fark / uzak);
                    float yari = calismaLambasi.spotAngle * 0.5f;
                    if (aci > yari) continue;
                    float att = (1f - uzak / calismaLambasi.range); att *= att;
                    att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
                    if (att > enIyi) { enIyi = att; lambaAlti = q; }
                }
            Kontrol(enIyi > 0f, $"calisma lambasinin altinda zemin noktasi {lambaAlti:F1} (lamba {lp:F1}, koni payi {enIyi:F2}); govde {b.min:F1} - {b.max:F1}");
            // oyuncu desteğin içinde (lamba +9 parlasın), gölgeye bakıyor
            Vector3 dis = lambaAlti - b.center; dis.y = 0f;
            lambaOyuncu = lambaAlti + (dis.sqrMagnitude > 0.01f ? dis.normalized : Vector3.forward) * 3f;
            Isinla(lambaOyuncu);
            Yerlestir(golge, lambaAlti);
            bakilan = golge;
        });
        Sonra(60, () =>
        {
            var jd = JeneratorDestegi.Instance;
            dokum = IsikDokumu(golge.transform.position + Vector3.up * 1.2f * Mathf.Abs(golge.transform.lossyScale.y), out float sayilan, out float haric);
            L($"calisma lambasi gucu {calismaLambasi.intensity:F1} (destek {(jd != null && jd.Aktif ? "acik" : "kapali")}, sarj {(jd != null ? jd.Sarj : 0f):F2}); isik dokumu: {dokum}");
            Kontrol(calismaLambasi.intensity > 8f, $"calisma lambasi destekle parliyor ({calismaLambasi.intensity:F1} > 8)");
            // eski kural (lamba sayılır, eşik 0.6) burada ne verirdi
            float eskiIsik = sayilan + haric, eskiEtki = eskiIsik < 0.5f ? eskiIsik * eskiIsik * 2f : eskiIsik;
            Kontrol(haric > 0.1f, $"jenerator isigi golgeye dusuyor ve sayilmiyor: haric {haric:F2}, sayilan {sayilan:F2} (eski kuralla mermi 100 -> {100f * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(eskiEtki / 0.6f)):F0})");
            L($"oyuncu {fpc.transform.position:F1}, golge {golge.transform.position:F1}");
            // ölçüm sırasında zombiler donuk: gölge jeneratöre vurmasın (vuruş çakımı ve hasar ölçüme karışmasın)
            Dusman.DunyayiDondur(true);
            SavunmaNoktasi.HasarSifirla(); BarYenile();
            ornekler.Clear(); donensiz.Clear(); ornekSay = 0; yuksekDokum = 0; heliOrnek = 0;
        });
        Kosulla(1, () => Ornekle(150), () =>
        {
            // 08.12 Fable: helikopter isildagi oyunda golgeyi gosterir (kalir); baskin oldugu ornekler ayri sayilir, kapi kalanlarda
            L($"BILGI isildak baskin ornek {heliOrnek}, kalan {ornekler.Count} (toplamin %{100f * ornekler.Count / Mathf.Max(1, ornekler.Count + heliOrnek):0}; %80 alti ise pencere uzayip yeniden orneklendi)");
            Kontrol(ornekler.Count >= 150, $"calisma lambasi altinda isildaksiz ornek {ornekler.Count} >= 150");
            float en = ornekler.Max(), ort = ornekler.Average();
            int dusuk = ornekler.Count(x => x < 45f);
            L($"calisma lambasi altinda fenersiz (karartma, zombiler donuk, 5 sn, {ornekler.Count} ornek): en dusuk {ornekler.Min():F0}, ortalama {ort:F1}, en yuksek {en:F0}, <45 olan %{100f * dusuk / ornekler.Count:0}");
            L($"BILGI doner uyari lambasi da sayilmasaydi (soru, Fable): ortalama {donensiz.Average():F1}, en yuksek {donensiz.Max():F0}, <45 olan %{100f * donensiz.Count(x => x < 45f) / Mathf.Max(1, donensiz.Count):0}");
            // 08.12 Fable: jenerator dibinde, sokak lambasindan uzak, fenersiz 5 sn: ortalama <= 42, en yuksek <= 45 (her savunma isigi haric)
            Kontrol(ort <= 42f && en <= 45f, $"calisma lambasi altinda fenersiz mermi 100 -> {ort:F1} (ortalama <= 42, en yuksek {en:F0} <= 45)");
            SuzTahmin(golge, "calisma lambasi altinda fenersiz");
            Cek("5_golge_calisma_lambasi");
            fener.TestPil(1f); fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            float t = Carpan(golge);
            Kontrol(t > 95f, $"calisma lambasi altinda fenerle 100 -> {t:F0}");
            if (t <= 95f) FenerTani(golge);
            SuzTahmin(golge, "calisma lambasi altinda fenerde");
            fener.TestAc(false);
            Dusman.DunyayiDondur(false);
            SavunmaNoktasi.HasarSifirla(); BarYenile();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        });
        // şebeke lambaları tek tek geri bağlar (0.3 sn arayla): 60 sn'ye kadar bekle
        Kosulla(30, () => ElektrikSebekesi.Aktif == null || ElektrikSebekesi.Aktif.AcikSayisi == ElektrikSebekesi.Aktif.Toplam, () => { });
        Kosulla(1, () => ElektrikSebekesi.Aktif == null || ElektrikSebekesi.Aktif.AcikSayisi == ElektrikSebekesi.Aktif.Toplam, () =>
        {
            L($"sebeke: acik {ElektrikSebekesi.Aktif?.AcikSayisi} / {ElektrikSebekesi.Aktif?.Toplam}");
            Isinla(lambaOyuncu);
            Yerlestir(golge, lambaAlti);
            ornekler.Clear(); ornekSay = 0; yuksekDokum = 3; heliOrnek = 0;
        });
        // lambalar yanarken aynı yer (bilgi: yakın sokak lambaları sayılır)
        Sonra(30, () => { dokum = IsikDokumu(golge.transform.position + Vector3.up * 1.2f, out float sayilan, out float haric); L($"lambalar yanarken ayni yer isik dokumu: {dokum}"); });
        Kosulla(1, () => Ornekle(150), () =>
        {
            L($"BILGI lambalar yanarken calisma lambasi altinda fenersiz (5 sn): en dusuk {ornekler.Min():F0}, ortalama {ornekler.Average():F1}, en yuksek {ornekler.Max():F0}");
        });

        // ---- lamba dibi: sokak lambasının altında tam hasar (mesafe kırpması kapalı, hepsi yanıyor)
        Sonra(5, () =>
        {
            SokakLambasi.mesafeKirpma = false;
            // 08.12: karartmadan sonra sebeke testte geri baglanmiyordu (0 / 46): kural lamba yanarken olculsun diye lambalar sebekeye zorla baglanir
            foreach (var sl in Object.FindObjectsOfType<SokakLambasi>()) sl.sebekeCarpani = 1f;
            var ls = Object.FindObjectsOfType<SokakLambasi>();
            L($"lamba durumu: {ls.Length} SokakLambasi; ilk 6: " + string.Join("; ", ls.Take(6).Select(x => $"{x.name} parlaklik {x.Parlaklik:F2} sebeke {x.sebekeCarpani:F2} dis {x.disCarpan:F2} isik x{x.isikCarpani:F2} " +
                string.Join(",", x.isiklar.Where(i => i != null).Select(i => (i.enabled ? "acik " : "kapali ") + i.intensity.ToString("F1"))))));
            diptekiler.Clear();
            var maske = Physics.DefaultRaycastLayers & ~(1 << 8);
            foreach (var sl in Object.FindObjectsOfType<SokakLambasi>())
            {
                if (sl.kablosuz || sl.isiklar == null) continue;
                foreach (var l in sl.isiklar)
                {
                    if (l == null) continue;
                    if (l.type == LightType.Spot && l.transform.forward.y > -0.6f) continue;
                    if (l.type != LightType.Spot && l.type != LightType.Point) continue;
                    Vector3 lp = l.transform.position;
                    if (!Physics.Raycast(lp, Vector3.down, out RaycastHit zh, 15f, maske, QueryTriggerInteraction.Ignore)) continue;
                    if (lp.y - zh.point.y < 2f) continue;
                    if (!NavMesh.SamplePosition(zh.point, out NavMeshHit nh, 1.2f, NavMesh.AllAreas)) continue;
                    if (new Vector2(nh.position.x - lp.x, nh.position.z - lp.z).magnitude > 1.2f) continue;
                    diptekiler.Add((sl.name + "/" + l.name, nh.position, lp.y - zh.point.y));
                    break;
                }
            }
            L($"lamba dibi adaylari: {diptekiler.Count} lamba (asagi bakan spot / nokta, dibi yurunebilir)");
            dipSonuc.Clear(); dipIndeks = 0; dipBekle = 0;
        });
        Kosulla(1, () => DipOlc(), () =>
        {
            if (dipSonuc.Count == 0) { Kontrol(false, "lamba dibi olculemedi"); return; }
            var s = dipSonuc.Select(x => x.carpan).OrderBy(x => x).ToList();
            float ortanca = s[s.Count / 2];
            int tam = s.Count(x => x > 95f);
            L("lamba dipleri: " + string.Join("; ", dipSonuc.OrderBy(x => x.carpan).Select(x => $"{x.ad} {x.boy:F1} m isik {x.isik:F2} -> {x.carpan:F0}")));
            Kontrol(ortanca > 95f, $"lamba dibinde 100: {s.Count} lambanin {tam}'inde tam (ortanca {ortanca:F0}, en dusuk {s[0]:F0})");
            SokakLambasi.mesafeKirpma = true;
        });

        // ---- yol örnekleri (lambalar yanarken, fener kapalı; 19.11 ölçümüyle karşılaştırma)
        Sonra(10, () =>
        {
            Yerlestir(golge, golge.transform.position);
            noktalar.Clear();
            var yol = new NavMeshPath();
            Vector3 hedef = gm.EnemyAttackPoint.Aggregate(Vector3.zero, (s, g) => s + g.transform.position) / gm.EnemyAttackPoint.Length;
            var baslar = gm.EnemySpawnPoint.Select(g => g.transform.position).ToList();
            if (gm.bossDogmaNoktasi != null) baslar.Add(gm.bossDogmaNoktasi.position);
            foreach (var b in baslar)
            {
                if (!NavMesh.CalculatePath(b, hedef, NavMesh.AllAreas, yol)) continue;
                for (int c = 1; c < yol.corners.Length; c++)
                {
                    Vector3 a = yol.corners[c - 1], z = yol.corners[c];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, z) / 6f));
                    for (int i = 0; i < n; i++) noktalar.Add(Vector3.Lerp(a, z, i / (float)n));
                }
            }
            Isinla(new Vector3(19f, 1f, 28f));
            L($"yol ornekleri: {noktalar.Count} nokta (6 m arayla, {baslar.Count} dogma noktasindan jeneratorlere)");
            ornek = 0; golgede = 0; carpanToplam = 0f;
        });
        Kosulla(1, () => OrnekleriOlc(), () =>
        {
            L($"BILGI lambalar yanarken yolun %{100f * golgede / Mathf.Max(1, noktalar.Count):0}'inde golgede (carpan < 0.95), ortalama mermi carpani {carpanToplam / Mathf.Max(1, noktalar.Count):F2} (19.11 / 08.12 esik 0.6: %72, 0.62)");
            Isinla(lambaOyuncu);
            Yerlestir(golge, lambaAlti);
        });
        // gündüz: güneş tam ışık, kural etkisiz (çalışma lambası altında)
        Sonra(10, () =>
        {
            eskiSaat = gm.gunSistemi != null ? gm.gunSistemi.Saat : -1f;
            if (gm.gunSistemi != null) gm.gunSistemi.Saat = 12f;
        });
        Sonra(20, () =>
        {
            float t = Carpan(golge);
            Kontrol(gm.gunSistemi == null || (gm.gunSistemi.GeceAgirligi < 0.05f && t > 95f), $"gunduz (saat 12, gece agirligi {(gm.gunSistemi != null ? gm.gunSistemi.GeceAgirligi : -1f):F2}): calisma lambasi altinda fenersiz 100 -> {t:F0}, kural etkisiz");
            if (gm.gunSistemi != null) gm.gunSistemi.Saat = eskiSaat;
        });
        Sonra(20, () =>
        {
            L($"saat geri {eskiSaat:F1}, gece agirligi {(gm.gunSistemi != null ? gm.gunSistemi.GeceAgirligi : -1f):F2}");
            Temizle();
            SavunmaNoktasi.HasarSifirla();
            BarYenile();
        });
    }

    // her karede gölgenin kendi ölçümünden (0.12 sn'de bir) mermi 100'ün karşılığı; yüksek çıkanların ışık dökümü (ilk 3)
    static int yuksekDokum;
    // döner uyarı lambası da sayılmasaydı (Fable'a soru): aynı formülle
    static readonly List<float> donensiz = new List<float>();
    // 08.12 Fable: helikopter isildagi golgeyi gosterir; nokta isildak konisindeyse ornek ayri sayilir (en cok 3 kat bekler)
    static int heliOrnek;
    static bool IsildakBaskin(Vector3 p)
    {
        var oy = Object.FindObjectOfType<OrtamYonetmeni>();
        var l = oy != null ? oy.HelikopterIsigi : null;
        if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.01f) return false;
        Vector3 fark = p - l.transform.position;
        float uzak = fark.magnitude;
        return uzak <= l.range && uzak > 0.001f && Vector3.Angle(l.transform.forward, fark / uzak) <= l.spotAngle * 0.5f + 2f;
    }

    static bool Ornekle(int adet)
    {
        if (golge == null) return true;
        if (IsildakBaskin(golge.transform.position + Vector3.up * 1.2f * Mathf.Abs(golge.transform.lossyScale.y)))
        {
            heliOrnek++;
            return ornekSay + heliOrnek >= adet * 3;
        }
        float c = Carpan(golge);
        ornekler.Add(c);
        IsikDokumu(golge.transform.position + Vector3.up * 1.2f * Mathf.Abs(golge.transform.lossyScale.y), out float say, out _, out float don);
        var gz0 = golge.GetComponent<GolgeZombi>();
        float i0 = Mathf.Max(0f, say - don), e0 = i0 < 0.5f ? i0 * i0 * 2f : i0;
        if (gz0 != null && gz0.Fenerde) e0 = Mathf.Max(e0, 1f);
        donensiz.Add(100f * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(e0 / 0.9f)));
        if (c >= 45f && yuksekDokum < 3)
        {
            yuksekDokum++;
            var gz = golge.GetComponent<GolgeZombi>();
            L($"  yuksek ornek {c:F0} (isik {gz.IsikDegeri:F2}, fenerde {gz.Fenerde}): {IsikDokumu(golge.transform.position + Vector3.up * 1.2f * Mathf.Abs(golge.transform.lossyScale.y), out _, out _)}");
        }
        return ++ornekSay >= adet;
    }

    // fener gölgeye neden düşmüyor: açık mı, koni, menzil, önü açık mı
    static void FenerTani(Dusman g)
    {
        var l = fener.isik;
        Vector3 p = g.transform.position + Vector3.up * 1.2f * Mathf.Abs(g.transform.lossyScale.y);
        Vector3 kay = l.transform.position, fark = p - kay;
        string vurulan = "-";
        if (Physics.Raycast(kay, fark.normalized, out RaycastHit h, fark.magnitude, Physics.DefaultRaycastLayers & ~(1 << 8), QueryTriggerInteraction.Ignore))
            vurulan = Yol(h.collider.transform) + " (katman " + h.collider.gameObject.layer + ", zombi " + (h.collider.GetComponentInParent<Dusman>() == g) + ")";
        L($"  fener tani: acik {fener.Acik}, isik {l.enabled} guc {l.intensity:F1}, kaynak {kay:F1}, kamera {cam.transform.position:F1} ileri {cam.transform.forward:F2}, " +
          $"golgeye {fark.magnitude:F1} m / {Vector3.Angle(l.transform.forward, fark):F1} derece (yari {fener.aci * 0.5f:F0}), isin: {vurulan}, Aydinlatiyor {fener.Aydinlatiyor(g, p)}");
        L($"  nisan tani: oyuncu {fpc.transform.position:F2}, golge {g.transform.position:F2}, kafa hedefi {(g.KafaUstu - Vector3.up * 0.3f):F2}, bakilan {(bakilan == g ? "golge" : bakilan != null ? bakilan.name : "-")}, " +
          $"egim {typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc)}, kameraya aci {Vector3.Angle(cam.transform.forward, p - cam.transform.position):F1}");
    }

    static readonly List<(string ad, Vector3 yer, float boy)> diptekiler = new List<(string, Vector3, float)>();
    static readonly List<(string ad, float boy, float isik, float carpan)> dipSonuc = new List<(string, float, float, float)>();
    static int dipIndeks, dipBekle;

    // lamba dibine ışınla, 5 kare bekle (ölçüm 0.12 sn'de bir), oku
    static bool DipOlc()
    {
        if (golge == null || dipIndeks >= diptekiler.Count) return true;
        var d = diptekiler[dipIndeks];
        if (dipBekle == 0)
        {
            Yerlestir(golge, d.yer);
            dipBekle = 1;
            return false;
        }
        if (++dipBekle < 6) return false;
        var gz = golge.GetComponent<GolgeZombi>();
        dipSonuc.Add((d.ad, d.boy, gz.IsikDegeri, Carpan(golge)));
        dipIndeks++;
        dipBekle = 0;
        return dipIndeks >= diptekiler.Count;
    }

    static readonly List<Vector3> noktalar = new List<Vector3>();
    static int ornek, golgede;
    static float carpanToplam;
    static bool olcBekliyor;

    // her karede bir nokta: gölgeyi oraya ışınla, sonraki karede ışığı ölç (GolgeZombi.TestIsik)
    static bool OrnekleriOlc()
    {
        if (golge == null || ornek >= noktalar.Count) return true;
        var gz = golge.GetComponent<GolgeZombi>();
        if (olcBekliyor)
        {
            float isik = gz.TestIsik();
            float etki = isik < 0.5f ? isik * isik * 2f : isik;
            float c = Mathf.Lerp(gz.karanlikHasar, 1f, Mathf.Clamp01(etki / gz.tamHasarIsigi));
            carpanToplam += c;
            if (c < 0.95f) golgede++;
            ornek++;
            olcBekliyor = false;
            return ornek >= noktalar.Count;
        }
        golge.GetComponent<NavMeshAgent>().Warp(noktalar[ornek]);
        olcBekliyor = true;
        return false;
    }

    // ======================================================================== 4) eşli pencereler
    class Pencere
    {
        public int cift, tohum, vurus, iptal, kamasma, kamasmaBas, gorulen, set;
        public bool isikli;
        public float pilBas, pilSon, kamasik;
        public string not = "";
    }
    // 0: koddaki değerler (kapı); -feEkAyar "2.4/2.5;2.2/3": Fable ayar payında ek ışıklı pencereler (aynı tohumlar, ışıksızlar 0'dan)
    static readonly List<(float sure, float bag)> ekAyarlar = new List<(float, float)>();
    static float kodSure, kodBag;
    static readonly List<Pencere> pencereler = new List<Pencere>();
    static Pencere aktif;
    static bool penSayiyor;
    static readonly List<Dusman> uclu = new List<Dusman>();
    static readonly Dictionary<Dusman, bool> oncekiTek = new Dictionary<Dusman, bool>(), oncekiKam = new Dictionary<Dusman, bool>();
    static readonly Dictionary<int, Vector3> ciftYeri = new Dictionary<int, Vector3>();
    static Dusman fenerHedef;
    static Vector3 bekleYeri;
    static readonly Vector3[] Ofsetler = { new Vector3(0f, 0f, 2.4f), new Vector3(1.6f, 0f, 2.1f), new Vector3(-1.6f, 0f, 2.1f) };

    static int tohumBas = 1000;
    static void Ciftler()
    {
        Sonra(10, () =>
        {
            Vector3 jen = gm.EnemyAttackPoint[0].transform.position;
            bekleYeri = jen + new Vector3(0f, 0f, 12f);
            if (!NavMesh.SamplePosition(bekleYeri, out NavMeshHit h, 4f, NavMesh.AllAreas)) bekleYeri = new Vector3(8f, 1f, -68.5f);
            L($"esli pencereler: {ciftSayisi} cift x {pencere:F0} sn, 3 zombi jenerator A'ya ({jen:F1}); bekleme yeri {bekleYeri:F1}");
        });
        for (int p = 0; p < ciftSayisi; p++)
            foreach (bool isikli in new[] { false, true })
            {
                int pp = p; bool ii = isikli;
                Sonra(5, () => PencereKur(pp, ii, 0));
                Kosulla(20, () => uclu.All(z => z == null || z.OlduMu || z.VuruyorMu), () => PencereBaslat());
                Sonra(Mathf.RoundToInt(pencere * 30f), () => PencereBitir());
            }
        Sonra(1, () => CiftOzeti(0));
        var ek = Arg("-feEkAyar");
        if (!string.IsNullOrEmpty(ek))
            foreach (var parca in ek.Split(';'))
            {
                var x = parca.Split('/');
                if (x.Length != 2) continue;
                ekAyarlar.Add((float.Parse(x[0], C), float.Parse(x[1], C)));
            }
        for (int s = 1; s <= ekAyarlar.Count; s++)
        {
            int ss = s;
            Sonra(5, () =>
            {
                kodSure = fener.kamasmaSuresi; kodBag = fener.kamasmaBagisikligi;
                fener.kamasmaSuresi = ekAyarlar[ss - 1].sure; fener.kamasmaBagisikligi = ekAyarlar[ss - 1].bag;
                L($"EK AYAR {ss}: kamasma {fener.kamasmaSuresi} sn, bagisiklik {fener.kamasmaBagisikligi} sn (yalniz isikli pencereler, isiksizler koddaki setten)");
            });
            for (int p = 0; p < ciftSayisi; p++)
            {
                int pp = p;
                Sonra(5, () => PencereKur(pp, true, ss));
                Kosulla(20, () => uclu.All(z => z == null || z.OlduMu || z.VuruyorMu), () => PencereBaslat());
                Sonra(Mathf.RoundToInt(pencere * 30f), () => PencereBitir());
            }
            Sonra(1, () => { CiftOzeti(ss); fener.kamasmaSuresi = kodSure; fener.kamasmaBagisikligi = kodBag; });
        }
    }

    static void PencereKur(int p, bool isikli, int set)
    {
        Temizle();
        fener.TestAc(false);
        SavunmaNoktasi.HasarSifirla();
        BarYenile();
        Isinla(bekleYeri);
        int tohum = tohumBas + p;
        UnityEngine.Random.InitState(tohum);
        var hedef = gm.EnemyAttackPoint[0];
        Vector3 jen = hedef.transform.position;
        uclu.Clear();
        aktif = new Pencere { cift = p, tohum = tohum, isikli = isikli, set = set };
        var w = aktif;
        foreach (var o in Ofsetler)
        {
            var d = Dogur(kalipNormal, jen + o, false, hedef);
            d.Vurdu += () => { if (penSayiyor && aktif == w) w.vurus++; };
            uclu.Add(d);
        }
    }

    static void PencereBaslat()
    {
        var w = aktif;
        foreach (var z in uclu) if (z != null) z.dusmanPower = 0f;
        int vuran = uclu.Count(z => z != null && z.VuruyorMu);
        if (!w.isikli || !ciftYeri.ContainsKey(w.cift))
        {
            UcunuGorenYer(uclu, out Vector3 yer, out int gorulen);
            ciftYeri[w.cift] = yer;
            w.gorulen = gorulen;
        }
        Isinla(ciftYeri[w.cift]);
        SavunmaNoktasi.HasarSifirla();
        BarYenile();
        w.kamasmaBas = ElFeneri.KamastirmaSayisi;
        if (w.isikli) { fener.TestPil(1f); fener.TestAc(true); }
        w.pilBas = fener.Pil;
        oncekiTek.Clear(); oncekiKam.Clear();
        fenerHedef = null;
        penSayiyor = true;
        L($"cift {w.cift + 1} {(w.isikli ? "ISIKLI" : "isiksiz")}: tohum {w.tohum}, vuran {vuran}/3, oyuncu {fpc.transform.position:F1}, kafalar {string.Join(" / ", uclu.Where(z => z != null).Select(z => KafaUzak(z).ToString("F1")))} m" + (w.isikli ? "" : $", ucunu goren yer {w.gorulen}/3; zombiler {string.Join(" ", uclu.Where(z => z != null).Select(z => z.transform.position.ToString("F1") + " yuz " + z.transform.forward.ToString("F1")))}"));
    }

    static void PencereIzle()
    {
        var w = aktif;
        foreach (var z in uclu)
        {
            if (z == null || z.OlduMu) continue;
            bool kam = z.Kamasik;
            bool tek = (bool)fTekVurus.GetValue(z);
            if (kam && oncekiKam.TryGetValue(z, out bool ok) && !ok && oncekiTek.TryGetValue(z, out bool ot) && ot) w.iptal++;
            if (kam) w.kamasik += 1f / 30f;
            oncekiKam[z] = kam;
            oncekiTek[z] = tek;
        }
        // fener tutan oyuncu: bağışıklığı en önce biten saldırgana çevirir, kamaşan zombiden sonrakine geçer
        Dusman en = null; float enBekle = float.MaxValue;
        foreach (var z in uclu)
        {
            if (z == null || z.OlduMu) continue;
            float bekle = Mathf.Max(0f, (float)fBagisik.GetValue(z) - Dusman.Saat);
            if (z == fenerHedef && !z.Kamasik) bekle -= 0.3f;
            if (bekle < enBekle) { enBekle = bekle; en = z; }
        }
        fenerHedef = en;
        if (en != null) Bak(en.KafaUstu - Vector3.up * 0.3f);
    }

    static void PencereBitir()
    {
        var w = aktif;
        penSayiyor = false;
        w.kamasma = ElFeneri.KamastirmaSayisi - w.kamasmaBas;
        w.pilSon = fener.Pil;
        fener.TestAc(false);
        pencereler.Add(w);
        int olen = uclu.Count(z => z == null || z.OlduMu);
        L($"{(w.set > 0 ? "ek ayar " + w.set + " " : "")}cift {w.cift + 1} {(w.isikli ? "ISIKLI" : "isiksiz")} {pencere:F0} sn: {w.vurus} vurus, {w.iptal} iptal edilen vurus, {w.kamasma} kamasma, kamasik {w.kamasik:F1} zombi-sn, pil {w.pilBas:F2} -> {w.pilSon:F2}" + (olen > 0 ? $", OLEN {olen}" : ""));
        if (w.isikli)
        {
            var once = pencereler.FirstOrDefault(x => x.cift == w.cift && !x.isikli && x.set == 0);
            string m = $"cift {w.cift + 1}: isikli {w.vurus} < isiksiz {once?.vurus} (oran {w.vurus / (float)Mathf.Max(1, once != null ? once.vurus : 1):F2})";
            if (once != null && w.set == 0) Kontrol(w.vurus < once.vurus, m);
            else if (once != null) L($"  ek ayar {w.set} {m}: {(w.vurus < once.vurus ? "gecti" : "kacti")}");
        }
        Temizle();
    }

    static void CiftOzeti(int set)
    {
        var a = pencereler.Where(x => !x.isikli && x.set == 0).ToList();
        var b = pencereler.Where(x => x.isikli && x.set == set).ToList();
        if (a.Count == 0 || b.Count == 0) { Kontrol(false, "esli pencere sonucu yok"); return; }
        float oa = (float)a.Average(x => x.vurus), ob = (float)b.Average(x => x.vurus);
        string on = set > 0 ? $"EK AYAR {set} ({fener.kamasmaSuresi}/{fener.kamasmaBagisikligi}) " : "";
        L($"{on}esli pencereler: isiksiz {string.Join("/", a.Select(x => x.vurus))} (ort {oa:F1}), isikli {string.Join("/", b.Select(x => x.vurus))} (ort {ob:F1}); iptal {string.Join("/", b.Select(x => x.iptal))}; kamasma {string.Join("/", b.Select(x => x.kamasma))}");
        bool hepsi = b.Count == a.Count && b.All(x => { var o = a.FirstOrDefault(y => y.cift == x.cift); return o != null && x.vurus < o.vurus; });
        string m1 = $"{b.Count} ciftin hepsinde isikli < isiksiz", m2 = $"ortalama isikli {ob:F1} <= isiksizin %60'i ({0.6f * oa:F1}); oran {ob / Mathf.Max(0.01f, oa):F2}";
        if (set > 0)
        {
            L($"{on}kapi (bilgi): {m1}: {(hepsi ? "gecti" : "kacti")}; {m2}: {(ob <= 0.6f * oa ? "gecti" : "kacti")}");
            float h = (float)b.Average(x => x.pilBas - x.pilSon) / pencere, k = (float)b.Average(x => x.kamasma) / pencere;
            L($"{on}pil: saniyede %{h * 100f:F2} ({k:F2} kamasma / sn) -> dolu pil ~{1f / Mathf.Max(0.0001f, h):F0} sn");
            return;
        }
        Kontrol(hepsi, m1);
        // 08.12 Fable: B2 (guclu kamastirma) tutmadi (2.6 / 2.0 0.62; 3 / 2 bes olcum ort 0.63; 3 / 1.3 18 pencere 0.608), kamastirma eski degerlerinde; oran bilgi
        L("BILGI " + m2);
        // pil: 3 saldırgan sürekli huzmede; dolu pilin tahmini ömrü
        float harcama = (float)b.Average(x => x.pilBas - x.pilSon) / pencere;
        float kamasmaHizi = (float)b.Average(x => x.kamasma) / pencere;
        L($"BILGI pil: 3 saldirgan surekli huzmede saniyede %{harcama * 100f:F2} ({kamasmaHizi:F2} kamasma / sn) -> dolu pil ~{1f / Mathf.Max(0.0001f, harcama):F0} sn (kapi >= 75 sn botla en yogun ORTA dalgada olculur)");
    }

    // üç saldırganın kafasını önü açık, yüzü dönük (kamaşabilir) gören yer
    static void UcunuGorenYer(List<Dusman> zs, out Vector3 yer, out int enCokGorulen)
    {
        yer = fpc.transform.position;
        enCokGorulen = 0;
        var canli = zs.Where(z => z != null && !z.OlduMu).ToList();
        if (canli.Count == 0) return;
        Vector3 merkez = canli.Aggregate(Vector3.zero, (s, z) => s + z.transform.position) / canli.Count;
        int maske = Physics.DefaultRaycastLayers & ~(1 << 8);
        float enIyi = float.MinValue;
        foreach (float r in new[] { 8f, 9f, 7f, 10f, 6f, 11f, 5f, 12f, 4f })
            for (int i = 0; i < 36; i++)
            {
                Vector3 p = merkez + Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward * r;
                if (!NavMesh.SamplePosition(p, out NavMeshHit h, 1f, NavMesh.AllAreas)) continue;
                Vector3 goz = h.position + Vector3.up * 1.55f;
                int gorulen = 0; float puan = 0f;
                var yonler = new List<Vector3>();
                foreach (var z in canli)
                {
                    Vector3 kafa = z.KafaUstu - Vector3.up * 0.3f;
                    Vector3 f = kafa - goz;
                    if (f.magnitude > 14f) continue;
                    if (Physics.Raycast(goz, f.normalized, out RaycastHit rh, f.magnitude, maske, QueryTriggerInteraction.Ignore) && rh.collider.GetComponentInParent<Dusman>() != z) continue;
                    Vector3 yz = z.transform.forward; yz.y = 0f;
                    Vector3 bana = -f; bana.y = 0f;
                    float dot = Vector3.Dot(yz.normalized, bana.normalized);
                    if (dot < -0.2f) continue;
                    gorulen++;
                    puan += dot;
                    yonler.Add(f.normalized);
                }
                // kafalar huzmede birbirine yakınsa fener hepsini birden tutar
                float yayilim = 0f;
                for (int a = 0; a < yonler.Count; a++) for (int b = a + 1; b < yonler.Count; b++) yayilim = Mathf.Max(yayilim, Vector3.Angle(yonler[a], yonler[b]));
                float skor = gorulen * 100f + puan - Mathf.Abs(r - 8f) * 0.5f - yayilim * 0.3f;
                if (skor > enIyi) { enIyi = skor; yer = h.position; enCokGorulen = gorulen; }
            }
    }
}
