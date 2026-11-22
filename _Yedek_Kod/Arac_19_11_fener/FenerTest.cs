using System;
using System.Collections.Generic;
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

// GECICI (sadece kopyada, ses kapali): 19.11 el feneri: pil, kamastirma, jeneratore vuran zombinin vurusu, dev bagisikligi, golge kadin hasari,
// Sehir sokaklarinda golgede kalan yol orani. -feOut <klasor>
public static class FenerTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static ElFeneri fener;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);

    public static void Run()
    {
        cikti = Arg("-feOut") ?? "E:/ptz_out/fener/test";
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
        Vector3 d = hedef - (fpc.transform.position + Vector3.up * 1.5f);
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

    static Dusman Dogur(GameObject kalip, Vector3 p, bool dur)
    {
        Cagir(gm, "DusmanOlustur", kalip);
        var d = Dusman.Hepsi.Last();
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

    // vuran zombinin kafasını 6-10 m'den, önünden, arada engel olmadan gören bir yer
    static bool GorenYer(Dusman d, out Vector3 yer)
    {
        yer = Vector3.zero;
        Vector3 kafa = d.KafaUstu - Vector3.up * 0.3f;
        float enIyi = -9f;
        bool bulundu = false;
        foreach (float r in new[] { 7f, 9f, 6f })
            for (int i = 0; i < 24; i++)
            {
                Vector3 yon = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                Vector3 p = d.transform.position + yon * r;
                if (!NavMesh.SamplePosition(p, out NavMeshHit h, 1f, NavMesh.AllAreas)) continue;
                Vector3 goz = h.position + Vector3.up * 1.55f;
                Vector3 f = kafa - goz;
                if (Physics.Raycast(goz, f.normalized, out RaycastHit rh, f.magnitude, Physics.DefaultRaycastLayers & ~(1 << 8), QueryTriggerInteraction.Ignore)
                    && rh.collider.GetComponentInParent<Dusman>() != d) continue;
                Vector3 yz = d.transform.forward; yz.y = 0f;
                float on = Vector3.Dot(yz.normalized, yon);
                if (on > enIyi) { enIyi = on; yer = h.position; bulundu = true; }
            }
        return bulundu && enIyi > 0.2f;
    }

    static GameObject Prefab(string ad) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + ad + ".prefab");

    // her kare: hedefe bak (kafasına), vuruşları say
    static Dusman bakilan;
    static int vurusSayisi;
    static readonly List<float> vurusAnlari = new List<float>();
    static void Izle()
    {
        if (bakilan != null && !bakilan.OlduMu) Bak(bakilan.KafaUstu - Vector3.up * 0.3f);
    }

    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        bakilan = null;
    }

    static Dusman normal, vuran, dev, golge;
    static float hizOnce, pilOnce, kamasmaAni, acmaAni;
    static int sayiOnce;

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
        var kalipNormal = gm.Stages[son].turler.Select(t => t.prefab).First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f && !p.name.StartsWith("Zombiegirl") && !p.name.StartsWith("copzombie"));
        var kalipDev = Prefab("Pumpkinhulk L Shaw");
        var kalipGolge = Prefab("Zombiegirl W Kurniawan");
        L($"kaliplar: normal {kalipNormal.name}, dev {(kalipDev != null ? kalipDev.name : "YOK")}, golge {(kalipGolge != null ? kalipGolge.name : "YOK")}");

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
            Kontrol(!fener.Acik && fener.PilBitti, $"pil bitince sondu: acik {fener.Acik}, gosterge '{fener.GostergeMetni}'");
            fener.TestAc(true);
            Kontrol(!fener.Acik, "pil bitmisken F acmiyor");
            Cek("1_pil_bitti");
        });
        Kosulla(30, () => !fener.PilBitti, () =>
        {
            Kontrol(fener.Pil >= fener.acmaEsigi - 0.01f && fener.Pil < fener.acmaEsigi + 0.03f, $"%{fener.acmaEsigi * 100f:0}'e dolunca acilabiliyor (pil {fener.Pil:F2})");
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
            L($"normal zombi {normal.name} {Vector3.Distance(normal.transform.position, cam.transform.position):F1} m onde, hiz {hizOnce:F2}; fener aciliyor");
            fener.TestAc(true);
            acmaAni = Time.time;
        });
        Kosulla(2, () => normal.Kamasik, () =>
        {
            kamasmaAni = Time.time;
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce + 1, $"zombi {Time.time - acmaAni:F2} sn sonra kamasti, uzaklik {Vector3.Distance(normal.transform.position, cam.transform.position):F1} m");
            float bek = pilOnce - (Time.time - acmaAni) / fener.pilSuresi - fener.kamastirmaPili;
            Kontrol(Mathf.Abs(fener.Pil - bek) < 0.01f, $"kamastirma pili yedi: {pilOnce:F3} -> {fener.Pil:F3} (beklenen {bek:F3})");
        });
        Sonra(3, () =>
        {
            var ajan = normal.GetComponent<NavMeshAgent>();
            Kontrol(ajan.speed < hizOnce * 0.4f, $"kamasinca yavasladi: hiz {hizOnce:F2} -> {ajan.speed:F2}");
            Cek("2_kamasti");
            ajan.isStopped = true; ajan.velocity = Vector3.zero;
        });
        Sonra(90, () =>
        {
            Kontrol(!normal.Kamasik && ElFeneri.KamastirmaSayisi == sayiOnce + 1, $"1.6 sn sonra kamasma bitti, bagisiklikta yeniden kamasmadi (sayi {ElFeneri.KamastirmaSayisi - sayiOnce})");
        });
        Kosulla(10, () => ElFeneri.KamastirmaSayisi > sayiOnce + 1, () =>
        {
            float ara = Time.time - kamasmaAni;
            Kontrol(ara > fener.kamasmaSuresi + fener.kamasmaBagisikligi - 0.2f && ara < fener.kamasmaSuresi + fener.kamasmaBagisikligi + 1f, $"surekli isikta ikinci kamasma {ara:F1} sn sonra (1.6 + 5 + 0.3)");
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
            Kontrol(ElFeneri.KamastirmaSayisi == sayiOnce && !dev.Kamasik, $"dev zombi 1.5 sn isikta kamasmadi");
            fener.TestAc(false);
            Temizle();
        });

        // ---- 4) jeneratöre vuran zombi: ışıksız vuruş sayısı, ışıkta vuruş sayısı
        Sonra(10, () =>
        {
            Isinla(new Vector3(8f, 1f, -68.5f));
            var jen = gm.EnemyAttackPoint[0].transform.position;
            vuran = Dogur(kalipNormal, jen + new Vector3(0f, 0f, 2.2f), false);
            vuran.Vurdu += () => { vurusSayisi++; vurusAnlari.Add(Time.time); };
            bakilan = vuran;
            L($"vuran zombi jenerator A {jen:F1} dibinde, oyuncuya {Vector3.Distance(vuran.transform.position, fpc.transform.position):F1} m");
        });
        Kosulla(10, () => vuran.VuruyorMu, () =>
        {
            vurusSayisi = 0; vurusAnlari.Clear(); SavunmaNoktasi.HasarSifirla();
            bool ok = GorenYer(vuran, out Vector3 yer);
            Kontrol(ok, $"vuran zombiyi onunden goren yer: {yer:F1}");
            Isinla(yer);
            L($"vurmaya basladi ({vuran.transform.position:F1}, yuzu {vuran.transform.forward:F1}); oyuncu {fpc.transform.position:F1}, {Vector3.Distance(vuran.transform.position, fpc.transform.position):F1} m; 15 sn isiksiz say");
        });
        Sonra(450, () =>
        {
            isiksizVurus = vurusSayisi;
            L($"isiksiz 15 sn: {isiksizVurus} vurus");
            vurusSayisi = 0; vurusAnlari.Clear(); sayiOnce = ElFeneri.KamastirmaSayisi;
            fener.TestPil(1f);
            fener.TestAc(true);
        });
        Kosulla(2, () => vuran.Kamasik, () => { kamasmaAni = Time.time; vurusKamasmada = vurusSayisi; Cek("4_vuran_kamasti"); });
        Sonra(45, () =>
        {
            Kontrol(vurusSayisi == vurusKamasmada, $"kamasma suresince (1.5 sn) vurus inmedi ({vurusSayisi - vurusKamasmada})");
        });
        Sonra(450 - 45 - 9, () =>
        {
            int k = ElFeneri.KamastirmaSayisi - sayiOnce;
            L($"isikta 15 sn: {vurusSayisi} vurus, {k} kamasma, pil {fener.Pil:F2}");
            Kontrol(vurusSayisi < isiksizVurus, $"isik jeneratore inen vuruslari azaltti: {isiksizVurus} -> {vurusSayisi}");
            fener.TestAc(false);
            Temizle();
        });

        // ---- 5) gölge kadın: karartmada ışıksız / fenerle hasar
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
            var gz = golge.GetComponent<GolgeZombi>();
            float t = golge.HasarTahmini(100f, null, false);
            L($"golge karanlikta: isik {gz.IsikDegeri:F2}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}, balta carpani {gz.HasarCarpani(true):F2}");
            Kontrol(t < 45f, $"karanlikta mermi az isliyor (100 -> {t:F0})");
            Kontrol(gz.HasarCarpani(true) >= 0.999f, "balta (yakin dovus) tam hasar");
            Cek("5_golge_karanlik");
            fener.TestPil(1f);
            fener.TestAc(true);
        });
        Sonra(75, () =>
        {
            var gz = golge.GetComponent<GolgeZombi>();
            float t = golge.HasarTahmini(100f, null, false);
            L($"golge fenerde: isik {gz.IsikDegeri:F2}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}");
            Kontrol(t > 95f, $"fener ustundeyken tam hasar (100 -> {t:F0})");
            Cek("5_golge_fenerde");
            // gerçek bir isabet: yazı ve can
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
            Cek("5_golge_isabet_golgede");
            // 22 m uzakta, fener açık: huzme üstündeyse tam
            var ajan = golge.GetComponent<NavMeshAgent>();
            ajan.Warp(fpc.transform.position + Vector3.forward * 22f);
            Vector3 y = fpc.transform.position - golge.transform.position; y.y = 0f;
            golge.transform.rotation = Quaternion.LookRotation(y);
            fener.TestAc(true);
        });
        Sonra(45, () =>
        {
            var gz = golge.GetComponent<GolgeZombi>();
            float t = golge.HasarTahmini(100f, null, false);
            L($"golge 22 m'de fenerde: fenerde {gz.Fenerde}, alfa {gz.Alfa:F2}, mermi 100 -> {t:F0}");
            Kontrol(gz.Fenerde && t > 95f && gz.Alfa > 0.9f, "22 m'de huzme ustundeyken tam gorunur, tam hasar");
            Cek("5_golge_22m_fenerde");
            fener.TestAc(false);
            Temizle();
            SavunmaNoktasi.HasarSifirla();
            typeof(GameManager).GetMethod("BarYenile", O).Invoke(gm, null);
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        });

        // ---- 6) Şehir sokaklarında (lambalar yanarken, fener kapalı) gölge kadın ne kadar yolda gölgede kalıyor
        Kosulla(30, () => ElektrikSebekesi.Aktif == null || ElektrikSebekesi.Aktif.AcikSayisi == ElektrikSebekesi.Aktif.Toplam, () =>
        {
            golge = Dogur(kalipGolge, new Vector3(19f, 1f, 38f), true);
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
            L($"yol ornekleri: {noktalar.Count} nokta (6 m arayla, {baslar.Count} dogma noktasindan jeneratorlere)");
            ornek = 0; golgede = 0; carpanToplam = 0f;
        });
        Kosulla(1, () => OrnekleriOlc(), () =>
        {
            L($"lambalar yanarken yolun %{100f * golgede / Mathf.Max(1, noktalar.Count):0}'inde golgede (carpan < 0.95), ortalama mermi carpani {carpanToplam / Mathf.Max(1, noktalar.Count):F2}");
        });
    }

    static int isiksizVurus, vurusKamasmada;
    static readonly List<Vector3> noktalar = new List<Vector3>();
    static int ornek, golgede;
    static float carpanToplam;

    // her karede bir nokta: gölgeyi oraya ışınla, sonraki karede ışığı ölç (GolgeZombi.TestIsik)
    static bool olcBekliyor;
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
}
