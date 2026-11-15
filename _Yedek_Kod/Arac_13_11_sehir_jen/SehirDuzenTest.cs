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

// GECICI (sadece kopyada, ses kapali): Sehir yeni jenerator duzeni + yagmur + giris sinematigi
// -sdOut <klasor> [-sdGiris] (giris oynar, kareleri alinir)
public static class SehirDuzenTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static bool giris;
    static float[] girisAnlari = { 0.8f, 2.6f, 5.2f, 6.6f, 9.6f, 10.8f, 13.6f, 16.2f, 17.6f, 18.7f };
    static int girisSira;
    static readonly List<Dusman> benim = new List<Dusman>();
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-sdOut") ?? "X:/jen/test";
        giris = Environment.GetCommandLineArgs().Contains("-sdGiris");
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        if (!giris) typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        else GirisSahnesi.Sifirla();
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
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
            if (kare < 20) return;
            if (giris && GirisSahnesi.Oynuyor) { GirisKareleri(); return; }
            if (kare < 45) return;
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void GirisKareleri()
    {
        var gs = GirisSahnesi.Aktif;
        if (gs == null) return;
        float z = (float)typeof(GirisSahnesi).GetField("zaman", O).GetValue(gs);
        if (girisSira >= girisAnlari.Length || z < girisAnlari[girisSira]) return;
        var c = Camera.main;
        if (c == null) return;
        etiket = "giris_" + girisAnlari[girisSira].ToString("F1");
        Cek(c);
        L($"giris {z:F2} sn kamera {c.transform.position:F1} bakis {c.transform.forward:F2}");
        girisSira++;
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        L($"oyuncu {fpc.transform.position:F1}; jeneratorler {string.Join(" ", gm.EnemyAttackPoint.Select(a => a.name + a.transform.position.ToString("F1")))}");
        adimBas = kare;
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Bak(float yaw, float pitch)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Koy(Vector3 p, string tur, int hedef)
    {
        var kalip = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(x => x != null && x.name.StartsWith(tur));
        gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
        var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
        benim.Add(d);
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
        d.transform.position = p;
        var ag = d.GetComponent<NavMeshAgent>();
        if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p);
        d.DusmanBelirtec(gm.EnemyAttackPoint[hedef]);
        d.dusmanPower = 0.001f;
    }

    static string Yagmur()
    {
        var yak = GameObject.Find("Yagmur_Yakin");
        var uz = GameObject.Find("Yagmur_Uzak");
        var ps1 = yak != null ? yak.GetComponent<ParticleSystem>() : null;
        var ps2 = uz != null ? uz.GetComponent<ParticleSystem>() : null;
        return $"yagmur yakin {(ps1 != null ? ps1.particleCount.ToString() : "YOK")} uzak {(ps2 != null ? ps2.particleCount.ToString() : "YOK")} carpisma {(ps1 != null && ps1.collision.enabled)}";
    }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0: if (G > 30) { L("ilk: " + Yagmur()); Bak(0f, 0f); etiket = "kuzey"; Sonraki(); } break;
            case 1: if (G == 10) Cek(cam); if (G == 12) { Bak(-60f, 0f); etiket = "kuzeybati"; } if (G == 22) Cek(cam); if (G == 24) { Bak(60f, 0f); etiket = "kuzeydogu"; } if (G == 34) Cek(cam);
                    if (G == 36) { Bak(10f, 45f); etiket = "asagi"; } if (G == 46) Cek(cam); if (G == 48) { Bak(0f, -35f); etiket = "yukari"; } if (G == 58) Cek(cam); if (G > 60) Sonraki(); break;
            case 2:
                // uc yonden: bati serit, kuzey yol, dogu serit
                Koy(new Vector3(-24f, 0.3f, -60.5f), "copzombie", 0); Koy(new Vector3(-26f, 0.3f, -58.5f), "Zombiegirl", 0);
                Koy(new Vector3(6f, 0.3f, -38f), "copzombie", 0); Koy(new Vector3(11f, 0.3f, -38f), "Warzombie", 1);
                Koy(new Vector3(38f, 0.3f, -61f), "Zombiegirl", 1); Koy(new Vector3(40f, 0.3f, -59f), "copzombie", 1);
                Koy(new Vector3(8f, 0.3f, -33f), "Pumpkinhulk", 1);
                Bak(0f, 2f); etiket = "geliyorlar";
                L("7 zombi kondu (bati 2 -> A, kuzey 2 -> A/B, dogu 2 -> B, hulk kuzey -> B)");
                Sonraki();
                break;
            case 3:
                if (G == 150) Cek(cam);
                if (G % 60 == 0) L("zombiler: " + Durum());
                if (G == 540) { etiket = "saldiri"; Bak(0f, 4f); }
                if (G == 550) Cek(cam);
                if (G == 552) { Bak(-50f, 4f); etiket = "saldiri_bati"; }
                if (G == 562) Cek(cam);
                if (G == 564) { Bak(50f, 4f); etiket = "saldiri_dogu"; }
                if (G == 574) Cek(cam);
                if (G > 580) { L("son: " + Durum() + " | " + Yagmur()); Bitir(); }
                break;
        }
    }

    static string Durum()
    {
        var s = new StringBuilder();
        foreach (var d in benim)
        {
            if (d == null) { s.Append("[yok] "); continue; }
            Vector3 p = d.transform.position;
            bool ic = p.x > 3.6f && p.x < 12.4f && p.z < -59.2f;
            bool arkaA = p.x > -3.3f && p.x < 4.2f && p.z < -62.1f;
            bool arkaB = p.x > 11.8f && p.x < 19.3f && p.z < -62.1f;
            string sav = d.Savunma != null ? d.Savunma.harf : "-";
            s.Append($"[{d.name.Substring(0, Math.Min(5, d.name.Length))} ({p.x:F1},{p.z:F1}) {sav} vurur {d.VuruyorMu}{(ic ? " ICERIDE" : "")}{(arkaA || arkaB ? " ARKADA" : "")}] ");
        }
        foreach (var sn in SavunmaNoktasi.Hepsi) s.Append($" {sn.harf}:{sn.SaldiranSayisi}");
        return s.ToString();
    }

    static void Cek(Camera c)
    {
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(90));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
