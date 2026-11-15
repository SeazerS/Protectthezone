using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): sehir yagmurlu aksam onizleme. -yoOut <klasor> [-yoGiris 1] [-yoBekle sn] [-yoAcilar ad,ad]
public static class YagmurOnizle
{
    static string cikti;
    static bool girisli;
    static int kare, bekleSn = 25;
    static Camera kam, oyunKam;
    static GameManager gm;
    static readonly StringBuilder log = new StringBuilder();
    static string[] secili;

    public static readonly (string ad, Vector3 goz, Vector3 hedef, bool simsek)[] Acilar =
    {
        ("A_baslangic", new Vector3(8f, 1.75f, -60f), new Vector3(8f, 1.2f, -25f), false),
        ("B_us_onu", new Vector3(8f, 3f, -50f), new Vector3(9f, 1.6f, -8f), false),
        ("C_bati_sokak", new Vector3(-30f, 3f, -32f), new Vector3(-28f, 2f, 20f), false),
        ("D_dogu_sokak", new Vector3(62f, 3f, -42f), new Vector3(58f, 2f, 12f), false),
        ("E_meydan", new Vector3(30f, 3.5f, 22f), new Vector3(8f, 1f, -24f), false),
        ("F_yanan_arac", new Vector3(20f, 2.8f, -8f), new Vector3(34f, 1.2f, 12f), false),
        ("G_simsek", new Vector3(8f, 1.75f, -60f), new Vector3(8f, 3f, -25f), true),
        ("H_gok", new Vector3(8f, 1.75f, -60f), new Vector3(-10f, 22f, -20f), false),
        ("I_yer", new Vector3(8f, 1.75f, -60f), new Vector3(9f, 0f, -55f), false),
    };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.AppendLine($"[{kare}] {s}"); }

    public static void Run()
    {
        cikti = Arg("-yoOut") ?? "X:/yagmur/onizle";
        girisli = Arg("-yoGiris") == "1";
        if (int.TryParse(Arg("-yoBekle"), out int b)) bekleSn = b;
        secili = Arg("-yoAcilar")?.Split(',');
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, !girisli);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static int asama, aci, sayac;
    static bool girisGoruldu;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                if (int.TryParse(Arg("-yoKalite"), out int q)) { QualitySettings.SetQualityLevel(q, true); L("kalite " + QualitySettings.names[q]); }
                return;
            }
            if (kare == 3)
            {
                gm = GameManager.Instance;
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Durum("baslangic");
            }
            if (girisli && asama == 0)
            {
                if (GirisSahnesi.Oynuyor)
                {
                    if (!girisGoruldu) { girisGoruldu = true; L("giris basladi"); }
                    float z = GirisSahnesi.Aktif != null ? GirisSahnesi.Aktif.Zaman : 0f;
                    if (kare % 150 == 0) { Cek(Camera.main, $"giris_{kare / 30:00}sn", 1600, 900); Durum("giris"); }
                    return;
                }
                if (!girisGoruldu && kare < 120) return;
                asama = 1; sayac = 0; L("giris bitti");
                return;
            }
            if (girisli && asama == 1)
            {
                sayac++;
                if (sayac == 2 || sayac == 20 || sayac == 60)
                {
                    oyunKam = gm.benimCam != null ? gm.benimCam : Camera.main;
                    Cek(oyunKam, $"giris_sonrasi_{sayac:00}", 1600, 900);
                    Durum("giris sonrasi " + sayac);
                }
                if (sayac > 60) Bitir(0);
                return;
            }

            if (asama == 0)
            {
                if (kare < 30 * bekleSn) return;
                oyunKam = gm.benimCam != null ? gm.benimCam : Camera.main;
                Cek(oyunKam, "Z_oyuncu", 1600, 900);
                Durum("oyuncu kamerasi");
                var go = new GameObject("OnizleKamerasi");
                kam = go.AddComponent<Camera>();
                kam.fieldOfView = 60f;
                kam.nearClipPlane = 0.1f;
                kam.farClipPlane = 600f;
                kam.allowHDR = true;
                var veri = go.AddComponent<UniversalAdditionalCameraData>();
                veri.renderPostProcessing = true;
                veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                kam.cullingMask = oyunKam.cullingMask;
                kam.clearFlags = oyunKam.clearFlags;
                kam.enabled = false;
                // yağmur bu kamerayı izlesin
                gm.benimCam = kam;
                asama = 2; aci = -1; sayac = 999;
                return;
            }

            if (asama == 2)
            {
                sayac++;
                if (aci >= 0 && aci < Acilar.Length)
                {
                    var a = Acilar[aci];
                    if (a.simsek && sayac == 10) YagmurluHava.Aktif?.Cak(1f, true);
                    int cekAn = a.simsek ? 11 : 14;
                    if (sayac == cekAn)
                    {
                        Cek(kam, a.ad, 1600, 900);
                        Durum(a.ad);
                        if (a.simsek) { asama = 3; sayac = 0; return; }
                    }
                    if (sayac < cekAn + 1) return;
                }
                aci++;
                while (aci < Acilar.Length && secili != null && !secili.Contains(Acilar[aci].ad)) aci++;
                if (aci >= Acilar.Length) { Bitir(0); return; }
                var b = Acilar[aci];
                kam.transform.SetPositionAndRotation(b.goz, Quaternion.LookRotation(b.hedef - b.goz));
                sayac = 0;
                return;
            }

            if (asama == 3)
            {
                // şimşeğin sönüşü
                sayac++;
                if (sayac == 4 || sayac == 9) { Cek(kam, "G_simsek_" + sayac, 1600, 900); Durum("simsek +" + sayac); }
                if (sayac > 9) { asama = 2; sayac = 999; }
            }
        }
        catch (Exception e) { log.AppendLine(e.ToString()); Bitir(3); }
    }

    static void Durum(string ne)
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        var yh = YagmurluHava.Aktif;
        var ps = Object.FindObjectsOfType<ParticleSystem>().Where(p => p.name.StartsWith("Yagmur")).Select(p => p.name + "=" + p.particleCount + (p.isPlaying ? "" : "(durdu)") + "@" + p.transform.position.ToString("F0"));
        var gunes = gg != null ? gg.gunes : null;
        int lamba = Object.FindObjectsOfType<Light>().Count(l => l.type == LightType.Point && l.enabled && l.intensity > 0.01f);
        int zombi = Object.FindObjectsOfType<Dusman>().Length;
        L($"{ne}: saat {(gg != null ? gg.SaatiAl() : "-")} gece {(gg != null ? gg.GeceAgirligi : -1):0.00} zombiGece {(gg != null ? gg.ZombiGecesi : -1):0.00} | gok {RenderSettings.skybox?.name} sis {RenderSettings.fogColor} {RenderSettings.fogDensity:0.000} | ortam {RenderSettings.ambientSkyColor} | gunes {(gunes != null ? gunes.color + " x" + gunes.intensity.ToString("0.00") + " " + gunes.shadows : "-")} | {string.Join(" ", ps)} | yanan nokta isik {lamba} | zombi {zombi} | ts {Time.timeScale}");
    }

    static void Cek(Camera c, string ad, int w, int h)
    {
        if (c == null) { L("kamera yok: " + ad); return; }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
    }

    static void Bitir(int kod)
    {
        L("bitti " + kod);
        File.WriteAllText(Path.Combine(cikti, "onizle_log.txt"), log.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(kod);
    }
}
