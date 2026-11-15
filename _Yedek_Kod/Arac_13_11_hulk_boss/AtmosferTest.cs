using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): karantinada ogle vakti boss -> gece cokmesi, sinematik bekleme, sis/hacim/lamba;
// kutu isik sutunu (gunduz / gece) ve sniper nokta nisangahi. -atOut <klasor>
public static class AtmosferTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static float adimZaman;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Dusman boss;
    static float sinematikBas = -1f, sinematikSon = -1f, geceBitti = -1f, bossAn;
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} gt{Time.time:F1} rt{Time.realtimeSinceStartup:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "X:/atmosfer";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-atSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        BossGirisi.BatchtaOyna = true;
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
            if (kare < 45 || GirisSahnesi.Oynuyor) return;
            if (gm == null) Kur();
            // dalganin zombileri karismasin
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && d != boss) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        if (YagmurluHava.Aktif == null) gm.gunSistemi.Saat = 12.5f;
        L($"kuruldu: saat {gm.gunSistemi.SaatiAl()} gece {gm.gunSistemi.GeceAgirligi:F2} saatDursun {gm.gunSistemi.saatDursun} zombiGecesi {gm.gunSistemi.zombiGecesi}");
        adimBas = kare; adimZaman = Time.realtimeSinceStartup;
    }

    static void Sonraki() { adim++; adimBas = kare; adimZaman = Time.realtimeSinceStartup; }
    static int G => kare - adimBas;
    static float Gz => Time.realtimeSinceStartup - adimZaman;

    static void Isinla(Vector3 p)
    {
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 dir = (nokta - cam.transform.position).normalized;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, Mathf.Clamp(-Mathf.Asin(dir.y) * Mathf.Rad2Deg, -30f, 30f));
    }

    static GameObject kutu;

    static bool KutuyaGit()
    {
        var kutular = MermiKutusu.Hepsi.Where(k => k != null && k.isActiveAndEnabled).Select(k => k.gameObject).ToList();
        if (gm.HealthBox != null && gm.HealthBox.AktifKutu != null) kutular.Add(gm.HealthBox.AktifKutu);
        if (kutular.Count == 0)
        {
            // dogmasini beklemeden: mermi kutusu prefabini oyuncunun 16 m onune koy
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/Mermiler 1.prefab");
            Vector3 o = fpc.transform.position;
            for (int a = 0; a < 16 && kutu == null; a++)
            {
                Vector3 p = o + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * 16f;
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas) && !Physics.Linecast(o + Vector3.up * 1.6f, h.position + Vector3.up * 0.6f, ~((1 << 8) | (1 << 2) | (1 << 9)), QueryTriggerInteraction.Ignore))
                    kutu = Object.Instantiate(pf, h.position, Quaternion.identity);
            }
            L(kutu != null ? $"kutu konuldu {kutu.transform.position:F1}, oyuncu {o:F1}" : "kutu konamadi");
            return kutu != null;
        }
        kutu = kutular[0];
        Vector3 k = kutu.transform.position;
        // kutudan 16 m uzaga, yuruyus aginda
        for (int a = 0; a < 16; a++)
        {
            Vector3 p = k + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * 16f;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas) && !Physics.Linecast(h.position + Vector3.up * 1.6f, k + Vector3.up * 0.6f, ~((1 << 8) | (1 << 2) | (1 << 9)), QueryTriggerInteraction.Ignore))
            {
                Isinla(h.position);
                L($"kutu {kutu.name} {k:F1}, oyuncu {h.position:F1}");
                return true;
            }
        }
        Isinla(k + Vector3.forward * 12f);
        L($"kutu {kutu.name}: acik gorus bulunamadi, 12 m");
        return true;
    }

    static void Adimlar()
    {
        var gs = gm.gunSistemi;
        switch (adim)
        {
            case 0: if (G > 20) { KutuyaGit(); etiket = "kutu_gunduz"; Sonraki(); } break;
            case 1: if (kutu != null) Bak(kutu.transform.position + Vector3.up * 2.2f); if (G == 12) Cek(); if (G > 14) { KutuIsaret(); Sonraki(); } break;
            case 2: { int si = Array.FindIndex(gm.Weapons, w => w != null && w.GetComponentInChildren<Sniper>(true) != null); Cagir(gm, "WeaponsChanged", si); L("sniper secildi (" + si + ")"); Sonraki(); } break;
            case 3:
                if (G == 40) { L("nisangah (sniper): " + Nisangah()); etiket = "nisan_sniper"; Bak(cam.transform.position + fpc.transform.forward * 10f + Vector3.up * 1f); }
                if (G == 50) Cek();
                if (G > 52) { Cagir(gm, "WeaponsChanged", 0); Sonraki(); }
                break;
            case 4:
                if (G == 40) { L("nisangah (ak): " + Nisangah()); etiket = "nisan_ak"; }
                if (G == 45) Cek();
                if (G > 46) { BossDogur(); Sonraki(); }
                break;
            case 5:
                // gece coker: her ~0.4 sn olc, sinematigin baslamasini bekle
                if (G % 12 == 0) L("gecis: " + Durum());
                if (G % 30 == 0) { etiket = "boss_gecis"; Cek(); }
                if (geceBitti < 0f && !BossAtmosferi.GeceIniyor) { geceBitti = Time.realtimeSinceStartup; L($"GECE TAMAM {geceBitti - bossAn:F2} sn (gercek): " + Durum()); }
                if (BossGirisi.Oynuyor && sinematikBas < 0f) { sinematikBas = Time.realtimeSinceStartup; L($"SINEMATIK BASLADI {sinematikBas - bossAn:F2} sn, gece bitisinden {sinematikBas - (geceBitti < 0f ? 999f : geceBitti):F2} sn sonra; " + Durum()); Sonraki(); }
                if (Gz > 25f) { L("sinematik baslamadi: " + Durum()); Sonraki(); adim = 7; }
                break;
            case 6:
                if (G % 60 == 0) L("sinematik: " + Durum());
                if (!BossGirisi.Oynuyor && BossGirisi.Aktif == null) { sinematikSon = Time.realtimeSinceStartup; L($"SINEMATIK BITTI {sinematikSon - sinematikBas:F1} sn"); Sonraki(); }
                if (Gz > 60f) { L("sinematik bitmedi"); Sonraki(); }
                break;
            case 7:
                if (G == 20 && boss != null) { Bak(boss.transform.position + Vector3.up * 2f); etiket = "boss_gece"; }
                if (G == 30) Cek();
                if (G % 20 == 0 && G <= 120) L("dovus: " + Durum() + " lambalar " + Lambalar());
                if (G > 120) { KutuyaGit(); etiket = "kutu_gece"; Sonraki(); }
                break;
            case 8: if (kutu != null) Bak(kutu.transform.position + Vector3.up * 2.2f); if (G == 12) Cek(); if (G > 14) { KutuIsaret(); Sonraki(); } break;
            case 9:
                if (boss != null) { boss.Death(true); L("boss olduruldu: " + Durum()); }
                Sonraki();
                break;
            case 10:
                if (G % 30 == 0) L("sonrasi: " + Durum());
                if (BossAtmosferi.Aktif == null && G > 10) { L($"atmosfer kapandi {Gz:F1} sn: saatDursun {gs.saatDursun} zombiGecesi {gs.zombiGecesi} lambalar {Lambalar()}"); Sonraki(); }
                if (Gz > 15f) { L("atmosfer kapanmadi: " + Durum()); Sonraki(); }
                break;
            case 11: if (G > 30) { L("son saat " + gs.SaatiAl() + " (saat yeniden akiyor mu: " + !gs.saatDursun + ")"); Bitir(); } break;
        }
    }

    static void BossDogur()
    {
        var alan = gm.GetType().GetField("currentStage", O);
        var st = alan.GetValue(gm) as StageData;
        if (st == null || st.bossPrefab == null)
        {
            var bs = gm.Stages.FirstOrDefault(s => s != null && s.bossPrefab != null);
            L($"simdiki asama {(st != null ? st.name : "yok")} boss'suz; boss'lu asama {(bs != null ? bs.name : "YOK")}");
            if (bs == null) { Bitir(); return; }
            alan.SetValue(gm, bs);
            st = bs;
        }
        var pf = st.bossPrefab;
        int once = Dusman.Hepsi.Count;
        gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { pf });
        boss = Dusman.Hepsi.LastOrDefault();
        bossAn = Time.realtimeSinceStartup;
        // oyuncu boss'a ~22 m bakar
        Vector3 bp = boss.transform.position;
        Vector3 yon = (fpc.transform.position - bp); yon.y = 0f;
        Isinla(bp + (yon.sqrMagnitude > 1f ? yon.normalized : Vector3.forward) * 22f);
        Bak(bp + Vector3.up * 2.5f);
        etiket = "boss_gecis";
        L($"BOSS DOGDU {boss.name} {bp:F1}, " + Durum());
    }

    static string Durum()
    {
        var gs = gm.gunSistemi;
        var a = BossAtmosferi.Aktif;
        float w = a != null ? (float)typeof(BossAtmosferi).GetField("agirlik", O).GetValue(a) : -1f;
        var ses = a != null ? a.GetComponent<AudioSource>() : null;
        var hacim = a != null ? a.GetComponentInChildren<UnityEngine.Rendering.Volume>() : null;
        return $"saat {gs.SaatiAl()} gece {gs.GeceAgirligi:F2} dursun {gs.saatDursun} zg {gs.zombiGecesi:F2} | agirlik {w:F2} hacim {(hacim != null ? hacim.weight : -1f):F2} ses {(ses != null ? ses.volume : -1f):F2}/{(ses != null && ses.clip != null ? ses.clip.name : "-")} | sis {RenderSettings.fogColor} {RenderSettings.fogDensity:F4} ortam {RenderSettings.ambientSkyColor} | gunes {(gs.gunes != null ? gs.gunes.intensity : -1f):F3} {(gs.gunes != null ? gs.gunes.color : Color.clear)} | iniyor {BossAtmosferi.GeceIniyor} sinematik {BossGirisi.Oynuyor}";
    }

    static string Lambalar()
    {
        var l = Object.FindObjectsOfType<SokakLambasi>().Where(s => !s.hepYanik).Take(8).Select(s => s.disCarpan.ToString("F2"));
        return string.Join(",", l);
    }

    static string Nisangah()
    {
        var sn = Object.FindObjectsOfType<Sniper>(true).FirstOrDefault();
        if (sn == null || sn.Crosshair == null) return "sniper/crosshair yok";
        var im = sn.Crosshair.GetComponent<Image>();
        string s = $"aktif {sn.Crosshair.activeInHierarchy} sprite {(im != null && im.sprite != null ? im.sprite.name + " " + im.sprite.rect.size : "-")} silahAktif {sn.silahAktif}";
        if (im != null && im.sprite != null && im.sprite.texture != null && im.sprite.texture.isReadable)
            File.WriteAllBytes(Path.Combine(cikti, "nisangah_" + etiket + ".png"), im.sprite.texture.EncodeToPNG());
        return s;
    }

    static void KutuIsaret()
    {
        var yazilar = Object.FindObjectsOfType<TMPro.TextMeshProUGUI>(true).Where(t => t.name == "Yazi" && t.transform.parent != null && t.transform.parent.name == "Govde").Select(t => t.text + (t.gameObject.activeInHierarchy ? "" : "(gizli)"));
        var sutun = kutu != null ? kutu.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "IsikSutunu") : null;
        L($"kutu isaretleri [{string.Join(" | ", yazilar)}]; sutun {(sutun != null ? sutun.particleCount + " parcacik, aktif " + sutun.gameObject.activeInHierarchy : "YOK")}");
    }

    static void Cagir(object o, string ad, params object[] a) => o.GetType().GetMethod(ad, O).Invoke(o, a);

    static void Cek()
    {
        var hedef = cam.targetTexture;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        cam.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(88));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
