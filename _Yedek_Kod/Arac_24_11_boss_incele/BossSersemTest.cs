using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 24.11 boss evre centiginde sersemleme. Karantina son dalga bossu (sinematik batch'te atlanir), oyuncunun 26 m onune
// alinir; %74'e inince sersemler (evre hemen degismez), sersemken yurumez / jeneratore vurmaz / animasyon yavas, barin altinda SERSEMLEDI sayaci;
// bitince evre 1 + kukreme; %49 -> ikinci sersemlik, sersemken %24'e inince yeni sersemlik yok, bitince evre 3. -bsOut <klasor>
public static class BossSersemTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static Dusman boss;
    static BossZombi bz;
    static BossSersemleme bs;
    static Vector3 konum0;
    static float bar0;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-bsOut") ?? "E:/ptz_out/boss_sersem";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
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
            if (kare == 60) { adimBas = kare; Kur(); return; }
            if (kare < 60) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 450) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static string Yazi(string ad)
    {
        var t = Object.FindObjectsOfType<TextMeshProUGUI>(true).FirstOrDefault(x => x.name == ad && x.transform.parent != null && x.transform.parent.name == "BossBari");
        return t == null ? "-" : (t.gameObject.activeInHierarchy && t.enabled ? t.text : "(gizli)");
    }

    // bossu orana indir (Dusman.EnemyHeal hasar verir)
    static void Indir(float oran)
    {
        float hedef = boss.MaxCan * oran;
        float h = boss.heal - hedef;
        if (h > 0f) boss.EnemyHeal(h);
        L($"boss can %{boss.CanOrani * 100f:F0}");
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        int son = gm.Stages.Length - 1;
        typeof(GameManager).GetField("currentStageIndex", O)?.SetValue(gm, son);
        Cagir(gm, "LoadStage", son, 0f, false);
        gm.StopAllCoroutines();
        Sonra(5, () => Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab));
        Kosulla(5, () => Object.FindObjectOfType<BossZombi>() != null, () =>
        {
            bz = Object.FindObjectOfType<BossZombi>();
            boss = bz.GetComponent<Dusman>();
            var ag = boss.GetComponent<NavMeshAgent>();
            Vector3 p = new Vector3(1.5f, 0f, -27f);
            if (ag != null && NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) ag.Warp(h.position); else boss.transform.position = p;
            boss.transform.rotation = Quaternion.LookRotation(fpc.transform.position - boss.transform.position);
            L("boss: " + boss.name + " can " + boss.MaxCan.ToString("F0"));
        });
        Kosulla(10, () => bz != null && bz.Serbest, () =>
        {
            bs = bz.GetComponent<BossSersemleme>();
            Kontrol(bs != null, "boss'ta BossSersemleme var (sure " + (bs != null ? bs.Sure : 0f) + " sn, ORTA)");
            Bak(boss.GovdeSiniri.center + Vector3.up * 0.6f);
        });
        Sonra(20, () =>
        {
            Cek("00_once");
            bar0 = gm.AttackHeal;
            konum0 = boss.transform.position;
            Indir(0.74f);
        });
        Sonra(3, () =>
        {
            Kontrol(boss.Sersem && bs.Sayi == 1, $"%74: boss sersemledi (Sersem {boss.Sersem}, sayi {bs.Sayi}, kalan {boss.SersemKalan:F1})");
            Kontrol(bz.Evre == 0, $"sersemken evre henuz degismedi ({bz.Evre})");
            var an = boss.GetComponent<Animator>();
            L($"animator hizi {(an != null ? an.speed : -1f):F2}, sayac: '{Yazi("Sersem")}', evre yazisi: '{Yazi("Evre")}'");
            Kontrol(Yazi("Sersem").StartsWith("SERSEMLEDİ"), "boss barinin altinda SERSEMLEDI sayaci: " + Yazi("Sersem"));
            Bak(boss.GovdeSiniri.center + Vector3.up * 0.6f);
        });
        Sonra(4, () => Cek("01_sersem_bas"));
        Sonra(40, () =>
        {
            Cek("02_sersem_orta");
            Kontrol((boss.transform.position - konum0).magnitude < 0.15f, $"sersemken yerinden kipirdamadi ({(boss.transform.position - konum0).magnitude:F2} m)");
            Kontrol(gm.AttackHeal >= bar0 - 0.001f, "sersemken savunmaya vurmadi");
            L("sayac: " + Yazi("Sersem"));
        });
        Kosulla(10, () => !boss.Sersem, () =>
        {
            L($"sersemlik bitti: evre {bz.Evre}, sayac '{Yazi("Sersem")}', evre yazisi '{Yazi("Evre")}'");
            Kontrol(bz.Evre == 1, $"sersemlik bitince evre 1 ({bz.Evre})");
            Kontrol(Yazi("Sersem") == "(gizli)", "sayac kalkti");
            Kontrol(Mathf.Abs(bs.Toplam - 3.5f) < 0.01f, $"ORTA sersemlik suresi 3.5 sn ({bs.Toplam})");
        });
        Sonra(20, () =>
        {
            Cek("03_sersem_sonrasi");
            var kk = boss.GetComponent<BossKukremesi>();
            L($"kukreme sayisi {(kk != null ? kk.Sayi : -1)}, kukruyor {(kk != null && kk.Kukruyor)}");
            Kontrol(kk != null && (kk.Sayi >= 1 || kk.Kukruyor), "sersemlikten kukreyerek toparlandi");
        });
        // ikinci centik; sersemken ucuncu centik de gecilir
        Sonra(60, () => Indir(0.49f));
        Sonra(4, () => Kontrol(boss.Sersem && bs.Sayi == 2, $"%49: ikinci sersemlik (sayi {bs.Sayi})"));
        Sonra(20, () => { Indir(0.24f); });
        Sonra(4, () =>
        {
            Kontrol(bs.Sayi == 2, $"sersemken %24'e indi: yeni sersemlik acilmadi (sayi {bs.Sayi})");
            Cek("04_ikinci_sersem");
        });
        Kosulla(10, () => !boss.Sersem, () => Kontrol(bz.Evre == 3, $"bitince iki evre birden: evre {bz.Evre}"));
        Sonra(20, () => Cek("05_son_guc"));
    }
}
