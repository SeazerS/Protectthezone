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

// GECICI (kopyada, ses kapali): (1) shift kosusu: hiz, kosu pozu agirligi, bes silahin kosu pozu kareleri; (2) SampleScene boss: yeni cikis noktasindan
// dogar mi, video sonrasi ortadaki yoldan jeneratore varir mi, bastaki isaret (BossIsareti) videoda gizli / sonra gorunur / arkadayken kenarda mi.
// -byOut <klasor>
public static class BossYolKosuTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static Camera cam;
    static Dusman boss;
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
        cikti = Arg("-byOut") ?? "E:/ptz_out/boss_yol";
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
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 6000) return;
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
        Vector3 d = hedef - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Vector3 baslangic;
    static float olcumBas;

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc.GetComponent<StarterAssetsInputs>();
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
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        L($"oyuncu {fpc.transform.position:F1}, MoveSpeed {fpc.MoveSpeed} SprintSpeed {fpc.SprintSpeed}, boss noktasi {(gm.bossDogmaNoktasi != null ? gm.bossDogmaNoktasi.position.ToString("F1") : "YOK")}");
        // -byPoz "ax,ay,az,kx,ky,kz;...": sadece koşu pozu denemeleri (her set için dört ateşli silah)
        string poz = Arg("-byPoz");
        if (!string.IsNullOrEmpty(poz))
        {
            Bak(new Vector3(8f, 1.5f, -40f));
            var setler = poz.Split(';');
            for (int v = 0; v < setler.Length; v++)
            {
                var f = setler[v].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                int vi = v;
                for (int i = 0; i < 4; i++)
                {
                    int si = i;
                    Sonra(6, () => { gm.SilahiAnindaDegistir(si); var ss = SilahSalinim.Etkin; ss.kosuAci = new Vector3(f[0], f[1], f[2]); ss.kosuKayma = new Vector3(f[3], f[4], f[5]); SilahSalinim.TestKosu = 1f; });
                    Sonra(6, () => Cek($"dene_{vi}_{si}"));
                }
            }
            return;
        }
        Kontrol(gm.bossDogmaNoktasi != null, "SampleScene'de boss cikis noktasi var");

        // ---- 1) koşu: önce yürü, sonra shift
        Sonra(10, () => { Bak(fpc.transform.position + Vector3.forward * 20f + Vector3.up * 1.5f); girdi.move = new Vector2(0f, 1f); girdi.sprint = false; });
        Sonra(20, () => { baslangic = fpc.transform.position; olcumBas = Time.time; });
        Sonra(15, () =>
        {
            float hiz = Yatay(fpc.transform.position - baslangic) / (Time.time - olcumBas);
            L($"yurume hizi {hiz:F2} m/sn, kosuyor {fpc.Kosuyor}, kosu agirligi {SilahSalinim.KosuAgirligi:F2}");
            Kontrol(hiz > 4.8f && hiz < 6.2f && !fpc.Kosuyor, "shiftsiz yurume ~5.5 m/sn, kosu pozu yok");
            girdi.sprint = true;
        });
        Sonra(12, () => { baslangic = fpc.transform.position; olcumBas = Time.time; Cek("kosu_hareketli"); });
        Sonra(12, () =>
        {
            float hiz = Yatay(fpc.transform.position - baslangic) / (Time.time - olcumBas);
            L($"kosu hizi {hiz:F2} m/sn, kosuyor {fpc.Kosuyor}, kosu agirligi {SilahSalinim.KosuAgirligi:F2}, fov {cam.fieldOfView:F1}");
            Kontrol(hiz > 9.6f && fpc.Kosuyor && SilahSalinim.KosuAgirligi > 0.9f, "shift ile kosu ~10.5 m/sn ve kosu pozu");
            // geri giderken koşu yok
            girdi.move = new Vector2(0f, -1f);
        });
        Sonra(12, () => { baslangic = fpc.transform.position; olcumBas = Time.time; });
        Sonra(10, () =>
        {
            float hiz = Yatay(fpc.transform.position - baslangic) / (Time.time - olcumBas);
            Kontrol(hiz < 6.2f && !fpc.Kosuyor, $"geri giderken shift kosturmaz ({hiz:F2} m/sn)");
            girdi.move = Vector2.zero; girdi.sprint = false;
            // başlangıca dön
            var cc = fpc.GetComponent<CharacterController>(); cc.enabled = false; fpc.transform.position = new Vector3(8f, fpc.transform.position.y, -68.5f); cc.enabled = true;
            Bak(new Vector3(8f, 1.5f, -40f));
        });
        // beş silahın koşu pozu (zorla), yanında normal
        for (int i = 0; i < 5; i++)
        {
            int si = i;
            Sonra(8, () => { gm.SilahiAnindaDegistir(si); SilahSalinim.TestKosu = 0f; });
            Sonra(6, () => Cek($"poz_{si}_normal"));
            Sonra(1, () => SilahSalinim.TestKosu = 1f);
            Sonra(6, () => Cek($"poz_{si}_kosu"));
        }
        Sonra(1, () => { SilahSalinim.TestKosu = -1f; gm.SilahiAnindaDegistir(0); });

        // ---- 2) boss
        Sonra(10, () =>
        {
            Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab);
            boss = Dusman.Hepsi.First(d => d.GetComponent<BossZombi>() != null);
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            float fark = Yatay(boss.transform.position - gm.bossDogmaNoktasi.position);
            L($"boss dogdu {boss.transform.position:F1}, noktaya {fark:F2} m, jeneratore yol {Yol(boss.transform.position):F0} m");
            Kontrol(fark < 1.5f, "boss yeni cikis noktasindan dogdu (kuzeyin ortasi)");
        });
        Kosulla(5, () => BossGirisi.Oynuyor, () => videoBas = Time.unscaledTime);
        Sonra(3, () =>
        {
            var isaret = Object.FindObjectOfType<BossIsareti>();
            Kontrol(BossGirisi.Oynuyor && isaret != null && !isaret.Gorunur, "videoda boss isareti gizli");
        });
        Kosulla(5, () => !BossGirisi.Oynuyor, () => L("video bitti; boss " + boss.transform.position.ToString("F1")));
        Sonra(20, () =>
        {
            var isaret = Object.FindObjectOfType<BossIsareti>();
            Bak(boss.KafaUstu);
            Kontrol(isaret != null && isaret.Gorunur, "videodan sonra boss isareti gorunur: '" + (isaret != null ? isaret.Yazi : "-") + "'");
        });
        Sonra(3, () => Cek("isaret_bakarken"));
        Sonra(1, () =>
        {
            var isaret = Object.FindObjectOfType<BossIsareti>();
            Kontrol(!isaret.Kenarda, $"bakarken isaret bossun ustunde (kenarda degil), ekran {isaret.EkranYeri:F0}");
            // arkaya dön: işaret kenarda okla
            Bak(fpc.transform.position + (fpc.transform.position - boss.transform.position).normalized * 10f + Vector3.up * 1.5f);
        });
        Sonra(3, () =>
        {
            var isaret = Object.FindObjectOfType<BossIsareti>();
            Kontrol(isaret.Gorunur && isaret.Kenarda, $"arkadayken isaret kenarda okla, ekran {isaret.EkranYeri:F0}");
            Cek("isaret_arkadayken");
            Bak(new Vector3(8f, 1.5f, -30f));
            Time.timeScale = 4f;
            yolBas = Time.time; sonKayit = -10f;
        });
        Kosulla(5, () =>
        {
            if (boss == null) return true;
            if (Time.time - sonKayit >= 10f)
            {
                sonKayit = Time.time;
                yolNoktalari.Add(boss.transform.position);
                L($"  boss {boss.transform.position:F1}, jeneratore yol {Yol(boss.transform.position):F0} m, saldiriyor {boss.SaldiriyorMu}");
            }
            return boss.SaldiriyorMu || Time.time - yolBas > 260f;
        }, () =>
        {
            Time.timeScale = 1f;
            Kontrol(boss != null && boss.SaldiriyorMu, $"boss {Time.time - yolBas:F0} sn'de jeneratore vardi ve vuruyor");
            float enBati = yolNoktalari.Count > 0 ? yolNoktalari.Min(p => p.x) : 0f, enDogu = yolNoktalari.Count > 0 ? yolNoktalari.Max(p => p.x) : 0f;
            L($"boss yolu x {enBati:F0} .. {enDogu:F0} (jeneratorler x 2.5 / 13.5)");
            Bak(boss.KafaUstu);
        });
        Sonra(3, () => Cek("boss_jeneratorde"));
    }

    static float videoBas, yolBas, sonKayit;
    static readonly List<Vector3> yolNoktalari = new List<Vector3>();
    static float Yatay(Vector3 v) { v.y = 0f; return v.magnitude; }

    static float Yol(Vector3 p)
    {
        Vector3 h = (gm.EnemyAttackPoint[0].transform.position + gm.EnemyAttackPoint[1].transform.position) * 0.5f;
        var y = new NavMeshPath();
        if (!NavMesh.CalculatePath(p, h, NavMesh.AllAreas, y)) return -1f;
        float u = 0f; for (int i = 1; i < y.corners.Length; i++) u += Vector3.Distance(y.corners[i - 1], y.corners[i]);
        return u;
    }

    static void Izle() { }
}
