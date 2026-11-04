using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 03.11 ogle. -gOut <klasor> -gMod yara|girisS|girisK [-gEk ad]
public static class Gorsel05
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string cikti, mod, ek;
    static int kare, adim, adimKare;
    static readonly List<string> log = new List<string>();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.Add($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllLines(Path.Combine(cikti, mod + ek + "_log.txt"), log); }

    public static void Run()
    {
        cikti = Arg("-gOut") ?? "X:/gorsel05";
        mod = Arg("-gMod") ?? "yara";
        ek = Arg("-gEk") ?? "";
        if (float.TryParse(Arg("-gYaw") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yw)) yaw = yw;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(mod == "girisK" ? "Assets/Scenes/KarantinaSokagi.unity" : "Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, mod == "yara" || mod == "duyuru");
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}\n{st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir()
    {
        L("BITTI");
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }

    static void Gec(int a) { adim = a; adimKare = kare; }
    static int K => kare - adimKare;

    // dünya + (varsa) arayüz aynı dokuya
    static RenderTexture rt;
    static Camera dunya, arayuz;
    static void Cek(string ad, Camera kaynak, bool ui)
    {
        if (rt == null) rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        if (ui && arayuz == null)
        {
            arayuz = new GameObject("UiKamera").AddComponent<Camera>();
            arayuz.clearFlags = CameraClearFlags.Depth;
            arayuz.cullingMask = 1 << 5;
            arayuz.orthographic = false;
            arayuz.nearClipPlane = 0.05f;
            arayuz.depth = 100;
            arayuz.targetTexture = rt;
            arayuz.enabled = false;
        }
        if (ui)
            foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas && x.renderMode == RenderMode.ScreenSpaceOverlay))
            { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = arayuz; cv.planeDistance = 1f; }
        var eski = kaynak.targetTexture;
        kaynak.targetTexture = rt;
        kaynak.Render();
        kaynak.targetTexture = eski;
        if (ui) arayuz.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (mod == "yara") Yara(); else if (mod == "duyuru") Duyuru(); else if (mod == "girisAtla") GirisAtla(); else Giris();
        }
        catch (Exception e) { L("HATA " + e); Bitir(); }
    }

    // ------------------------------------------------------------------ duyuru kartı: tehlike ve ek satırlı dalga
    static void UiHazirla()
    {
        if (anaKam == null && Camera.main != null)
        {
            anaKam = Camera.main;
            if (rt == null) rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            anaKam.targetTexture = rt;
            anaKam.cullingMask |= 1 << 5;
        }
        if (anaKam == null) return;
        foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas && x.renderMode == RenderMode.ScreenSpaceOverlay))
        { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = anaKam; cv.planeDistance = anaKam.nearClipPlane + 0.05f; }
    }

    static void UiCek(string ad)
    {
        anaKam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
    }

    static void Duyuru()
    {
        if (kare < 20 || GameManager.Instance == null) return;
        UiHazirla();
        if (anaKam == null) return;
        // kart gerçek zamanla akıyor: çekim anları da gerçek zamana göre
        var hud = GameManager.Instance.Hud;
        double simdi = EditorApplication.timeSinceStartup;
        if (kare == 150) { hud.Duyur("UYARI", "CELLAT GELDİ!", "Bombayla ve ağır silahla vur", "", 3f, true); duyuruBas = simdi; duyuruSira = 0; }
        if (duyuruBas > 0 && duyuruSira < DuyuruAnlari.Length && simdi - duyuruBas >= DuyuruAnlari[duyuruSira])
        {
            UiCek($"duyuru_{(duyuruIkinci ? "dalga" : "tehlike")}_{DuyuruAnlari[duyuruSira]:F2}");
            duyuruSira++;
            if (duyuruSira == DuyuruAnlari.Length && !duyuruIkinci)
            {
                duyuruIkinci = true;
                hud.Duyur("DALGA 2 / 5", "KARANTİNA İHLALİ", "Daha kalabalıklar ve daha hızlılar",
                    "<color=#7FD99A>SAVUNMA ONARILDI +%15</color>\n<color=#6FE3FF>YANKI PROTOKOLÜ: önceki halin seninle savaşıyor</color>", 4f);
                duyuruBas = EditorApplication.timeSinceStartup;
                duyuruSira = 0;
            }
            else if (duyuruSira == DuyuruAnlari.Length) Bitir();
        }
        if (kare > 3000) Bitir();
    }

    static readonly float[] DuyuruAnlari = { 0.15f, 0.35f, 0.6f, 1.2f, 2.0f };
    static double duyuruBas = -1;
    static int duyuruSira;
    static bool duyuruIkinci;

    // giriş atlanınca ne zaman siliniyor
    static int atlaKare = -1;
    static void GirisAtla()
    {
        var gs = Object.FindObjectOfType<GirisSahnesi>();
        var O2 = BindingFlags.Instance | BindingFlags.NonPublic;
        if (gs != null && atlaKare < 0 && gs.Zaman > 3f)
        {
            typeof(GirisSahnesi).GetField("atlandi", O2).SetValue(gs, true);
            typeof(GirisSahnesi).GetField("atlaZamani", O2).SetValue(gs, gs.Zaman);
            atlaKare = kare;
            L("atlandi");
        }
        if (atlaKare > 0 && (kare - atlaKare) % 10 == 0)
        {
            string d = gs == null ? "YOK" : $"zaman {gs.Zaman:F2} devredildi {typeof(GirisSahnesi).GetField("devredildi", O2).GetValue(gs)} bitti {typeof(GirisSahnesi).GetField("bitti", O2).GetValue(gs)}";
            L($"+{kare - atlaKare} kare: {d}; unscaledDt {Time.unscaledDeltaTime:F4} dt {Time.deltaTime:F4} gercek {Time.realtimeSinceStartup:F2}");
            if (gs == null || kare - atlaKare > 400) Bitir();
        }
        if (kare > 3000) Bitir();
    }

    // ------------------------------------------------------------------ giriş sonu yazıları
    static readonly float[] Anlar = { 18.9f, 19.45f, 19.75f, 20.05f, 20.4f, 20.8f, 21.3f, 21.75f, 22.0f, 22.25f, 22.5f, 22.9f, 23.5f, 24.5f, 26.0f, 28.0f };
    static int sira;
    static float devirKare = -1;
    static Camera anaKam;

    static void Giris()
    {
        var gs = Object.FindObjectOfType<GirisSahnesi>();
        if (gs == null && sira == 0) { if (kare > 600) Bitir(); return; }
        float z = gs != null ? gs.Zaman : 0f;
        if (gs == null || !GirisSahnesi.Oynuyor)
        {
            if (devirKare < 0) devirKare = kare;
            z = 21.8f + (kare - devirKare) / 30f;
        }
        if (sira >= Anlar.Length || kare > 2000) { Bitir(); return; }
        // dünya + arayüz tek kamerada; tuval boyu sabit kalsın diye kalıcı doku
        if (anaKam == null && Camera.main != null)
        {
            anaKam = Camera.main;
            if (rt == null) rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            anaKam.targetTexture = rt;
            anaKam.cullingMask |= 1 << 5;
        }
        if (anaKam == null) return;
        foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas && x.renderMode == RenderMode.ScreenSpaceOverlay))
        { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = anaKam; cv.planeDistance = anaKam.nearClipPlane + 0.05f; }
        if (z < Anlar[sira]) return;
        anaKam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"giris_{sira:00}_{Anlar[sira]:F2}.jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        sira++;
    }

    // ------------------------------------------------------------------ zombi üstünde mermi izi
    static Dusman z0;
    static Camera yakin;
    static SilahTemel silah;
    static MethodInfo tekAtis;
    static int atis;
    static readonly List<double> sureler = new List<double>(), kanSure = new List<double>();
    static float yaw = 180f;

    static Vector3 GovdeNoktasi(float yukseklik, float yan)
    {
        Bounds b = z0.GovdeSiniri;
        return new Vector3(b.center.x, b.min.y + b.size.y * yukseklik, b.center.z) + z0.transform.right * yan;
    }

    static void Atis(float yukseklik, float yan)
    {
        Vector3 hedef = GovdeNoktasi(yukseklik, yan);
        Vector3 goz = z0.transform.position + z0.transform.forward * 5f + Vector3.up * 1.6f;
        Vector3 y = (hedef - goz).normalized;
        GameManager.Instance.benimCam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(y));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        tekAtis.Invoke(silah, new object[] { y });
        sureler.Add(sw.Elapsed.TotalMilliseconds);
        atis++;
    }

    static void YakinCek(string ad, float aci = 0f, float uzak = 1.7f, float boy = 0.62f)
    {
        if (yakin == null)
        {
            yakin = new GameObject("YakinKamera").AddComponent<Camera>();
            yakin.fieldOfView = 40f;
            yakin.nearClipPlane = 0.05f;
            var v = yakin.gameObject.AddComponent<UniversalAdditionalCameraData>();
            v.renderPostProcessing = true;
            v.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (Camera.main != null) { yakin.cullingMask = Camera.main.cullingMask; yakin.clearFlags = Camera.main.clearFlags; }
            yakin.enabled = false;
        }
        Vector3 hedef = GovdeNoktasi(boy, 0f);
        Vector3 yon = Quaternion.Euler(0f, aci, 0f) * z0.transform.forward;
        yakin.transform.SetPositionAndRotation(hedef + yon * uzak + Vector3.up * 0.1f, Quaternion.LookRotation(-yon));
        Cek(ad, yakin, false);
    }

    static void Yara()
    {
        switch (adim)
        {
            case 0:
                if (kare < 20 || GameManager.Instance == null) return;
                var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
                if (gg != null) { gg.Saat = 13f; gg.gununSuresi = 100000f; }
                Gec(1);
                return;
            case 1:
                string tur = Arg("-gZombi") ?? ""; z0 = Dusman.Hepsi.Where(d => d != null && !d.OlduMu && d.bombaHasari <= 0f).OrderBy(d => d.name.StartsWith(tur) && tur.Length > 0 ? 0 : 1).FirstOrDefault(); if (tur.Length > 0 && z0 != null && !z0.name.StartsWith(tur) && K < 600) return;
                if (z0 == null) { if (K > 900) { L("zombi yok"); Bitir(); } return; }
                // açık bir yere: oyuncu başlangıcının önü
                Vector3 p = new Vector3(8f, 0f, -48f);
                if (NavMesh.SamplePosition(p, out NavMeshHit nh, 4f, NavMesh.AllAreas)) p = nh.position;
                var ajan = z0.GetComponent<NavMeshAgent>();
                ajan.Warp(p);
                ajan.isStopped = true;
                ajan.updateRotation = false;
                var cc = z0.GetComponent<CharacterController>();
                cc.enabled = false;
                z0.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                cc.enabled = true;
                z0.heal = 100000f;
                foreach (var d in Dusman.Hepsi.ToList()) if (d != null && d != z0) Object.Destroy(d.gameObject);
                silah = GameManager.Instance.Weapons.Select(w => w.GetComponent<SilahTemel>()).First(x => x != null && x.silahAktif);
                tekAtis = typeof(SilahTemel).GetMethod("TekAtis", O);
                L($"zombi {z0.name} {p}, silah {silah.GetType().Name}");
                Gec(2);
                return;
            case 2:
                // zombi kıpırdamasın
                z0.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (K == 10) YakinCek("yara_00_once");
                if (K == 12) Atis(0.62f, 0.05f);
                if (K == 13) YakinCek("yara_01_hemen");
                if (K == 16) YakinCek("yara_02_0.1sn");
                if (K == 24) YakinCek("yara_03_0.4sn");
                if (K == 42) YakinCek("yara_04_1sn");
                if (K >= 50 && K < 50 + 8 * 4 && (K - 50) % 4 == 0)
                {
                    int i = (K - 50) / 4;
                    float[] yy = { 0.55f, 0.7f, 0.48f, 0.66f, 0.58f, 0.75f, 0.52f, 0.63f };
                    float[] xx = { -0.1f, 0.12f, 0.08f, -0.14f, 0.18f, -0.04f, -0.16f, 0.15f };
                    Atis(yy[i], xx[i]);
                }
                if (K == 90) YakinCek("yara_05_9atis");
                if (K == 92) YakinCek("yara_06_yan", 50f, 1.9f);
                if (K == 150) YakinCek("yara_07_3sn");
                if (K == 152) YakinCek("yara_08_uzak", 10f, 4.5f, 0.5f);
                if (K == 154)
                {
                    // yaraların toplandığı yere yakından
                    var yr = z0.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Yara").ToList();
                    if (yr.Count > 0)
                    {
                        Vector3 m = yr.Aggregate(Vector3.zero, (t, r) => t + r.bounds.center) / yr.Count;
                        yakin.transform.SetPositionAndRotation(m + z0.transform.forward * 0.75f + Vector3.up * 0.15f, Quaternion.LookRotation(-z0.transform.forward - Vector3.up * 0.2f));
                        Cek("yara_09_cokyakin", yakin, false);
                        yakin.transform.SetPositionAndRotation(m + Quaternion.Euler(0f, 35f, 0f) * z0.transform.forward * 0.8f + Vector3.up * 0.25f, Quaternion.LookRotation(m - (m + Quaternion.Euler(0f, 35f, 0f) * z0.transform.forward * 0.8f + Vector3.up * 0.25f)));
                        Cek("yara_10_cokyakin_yan", yakin, false);
                    }
                }
                if (K == 156)
                {
                    // ağır silahla öldürücü atış: çıkış yarası, duvar ve zemin lekesi
                    GameManager.Instance.SilahiAnindaDegistir(3);
                    silah = GameManager.Instance.Weapons.Select(w => w.GetComponent<SilahTemel>()).First(x => x != null && x.silahAktif);
                    z0.heal = 60f;
                    Atis(0.6f, 0.02f);
                    L($"sniper atisi: {silah.GetType().Name}, oldu {z0.OlduMu}");
                }
                if (K == 158) YakinCek("yara_11_sniper_hemen", 0f, 3.2f, 0.55f);
                if (K == 200)
                {
                    var lk = GameObject.Find("KanLekeleri");
                    L($"leke {(lk != null ? lk.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled) : 0)}");
                    Vector3 p0 = z0.transform.position;
                    yakin.transform.SetPositionAndRotation(p0 + new Vector3(2.8f, 2.4f, 2.8f), Quaternion.LookRotation(p0 + new Vector3(0f, 0.2f, -1.2f) - (p0 + new Vector3(2.8f, 2.4f, 2.8f))));
                    Cek("yara_12_leke", yakin, false);
                }
                if (K == 202)
                {
                    L($"atis {atis}, zombi cani {z0.heal:F0}; atis suresi ms: {string.Join(" ", sureler.Select(x => x.ToString("F2")))}; bunun kan kismi: {string.Join(" ", kanSure.Select(x => x.ToString("F2")))}");
                    var smr = z0.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name != "Yara" && r.name != "Akinti").Select(r => $"{r.name} {r.sharedMesh.vertexCount}v {r.sharedMesh.triangles.Length / 3}t");
                    L("zombi aglari: " + string.Join(", ", smr));
                    var yaralar = z0.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Yara" || r.name == "Akinti").ToList();
                    L($"deri yarasi {yaralar.Count(r => r is SkinnedMeshRenderer)}, duz kare {yaralar.Count(r => r is MeshRenderer)}");
                    L($"yara nesnesi {yaralar.Count}, malzeme {(Resources.Load<Material>("Efektler/Malzeme/Kan_Yara") != null)}, fiskirma {(Resources.Load<ParticleSystem>("Efektler/KanFiskirma") != null)}");
                    foreach (var r in yaralar.Take(8))
                        L($"  {r.name} ebeveyn {r.transform.parent.name} dunya olcek {r.transform.lossyScale} sinir {r.bounds.size} merkez-govde {(r.bounds.center - z0.GovdeSiniri.center)} aktif {r.enabled}/{r.gameObject.activeInHierarchy}");
                    Bitir();
                }
                return;
        }
    }
}
