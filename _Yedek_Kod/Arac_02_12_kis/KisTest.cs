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
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): Sehir kis / yagmur gorunumu - oyuncu kamerasindan arayuzlu kareler + kusbakisi + olaylar.
// -ktOut <klasor> [-ktGiris] (girisi oynat ve 1 sn'de bir kare cek). Eski (yagmur) / yeni (kis) kodda ayni senaryo; yeni API yansimayla.
public static class KisTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, sira;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, kus;
    static RenderTexture rt;
    static Texture2D tex;
    static bool giris;
    static string etiket = "x";
    static readonly List<(string ad, Vector3 yer, Vector3 bak)> bakislar = new List<(string, Vector3, Vector3)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static bool Var(string ad) => Environment.GetCommandLineArgs().Contains(ad);
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-ktOut") ?? "X:/kis/test";
        giris = Var("-ktGiris");
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        if (!giris) typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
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
            if (giris) { GirisAdim(); return; }
            if (kare < 45 || GirisSahnesi.Oynuyor) return;
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 4000) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    // giris: kendi kamerasindan kare (GirisSahnesi kamerasi)
    static int girisKare;
    static void GirisAdim()
    {
        if (kare < 10) return;
        if (GirisSahnesi.Oynuyor)
        {
            girisKare++;
            if (girisKare % 15 == 0)
            {
                Camera c = Camera.allCameras.Where(k => k.isActiveAndEnabled && k.targetTexture == null).OrderByDescending(k => k.depth).FirstOrDefault();
                if (c != null) { etiket = "giris"; CekKamera(c); }
            }
        }
        else if (girisKare > 0 || kare > 1500) { L("giris bitti, kare " + girisKare); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        var f = gm.GetType().GetField("remainingEnemy", O);
        if (f != null) f.SetValue(gm, 500);
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam = gm.benimCam;
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        Vector3 p0 = fpc.transform.position;
        Vector3 Ileri(float aci) => Quaternion.Euler(0f, aci, 0f) * Vector3.forward;
        for (int i = 0; i < 4; i++) bakislar.Add(($"dogus_{i * 90}", p0, p0 + Vector3.up * 1.2f + Ileri(i * 90f) * 15f));
        var noktalar = SavunmaNoktasi.Hepsi.Where(s => s != null).OrderBy(s => s.transform.position.x).ToList();
        foreach (var s in noktalar)
        {
            Vector3 c = s.GovdeSiniri.center;
            Vector3 yer = c + (p0 - c).normalized * 6f;
            bakislar.Add(("bolge_" + s.harf, yer, c));
        }
        foreach (var ad in new[] { "Benzinlik", "Bus_", "Cars_", "Leaves", "Bus stop", "covered_car", "concrete_road_barrier" })
        {
            var r = Object.FindObjectsOfType<MeshRenderer>().Where(m => m.sharedMaterials.Any(x => x != null && (x.name.Contains(ad) || x.name.Contains("Kar_" + ad))) || m.name.Contains(ad))
                .OrderBy(m => Vector3.Distance(m.bounds.center, p0)).FirstOrDefault();
            if (r == null) { L("bulunamadi " + ad); continue; }
            Vector3 c = r.bounds.center;
            Vector3 yon = (p0 - c); yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Vector3 yer = c + yon * Mathf.Clamp(r.bounds.extents.magnitude * 2.2f, 4f, 14f);
            if (NavMesh.SamplePosition(yer, out NavMeshHit h, 4f, NavMesh.AllAreas)) yer = h.position;
            bakislar.Add(("nesne_" + ad.Trim().Replace(" ", ""), yer, c));
        }
        var hava = Object.FindObjectOfType<YagmurluHava>();
        L($"hava {(hava != null ? hava.name : "-")} kis {Al(hava, "kis")} karli {Al(hava, "KarliCizici")} gizli {Al(hava, "KarGizlenen")} sis {RenderSettings.fogDensity:F4} {RenderSettings.fogColor} gok {(RenderSettings.skybox != null ? RenderSettings.skybox.name : "-")} ortam {RenderSettings.ambientSkyColor}");
        L("bakislar: " + string.Join(", ", bakislar.Select(b => b.ad)));
        adimBas = kare;
    }

    static string Al(object o, string ad)
    {
        if (o == null) return "-";
        var t = o.GetType();
        var f = t.GetField(ad, O); if (f != null) return Convert.ToString(f.GetValue(o));
        var p = t.GetProperty(ad, O); if (p != null) return Convert.ToString(p.GetValue(o));
        return "yok";
    }

    static void Git(Vector3 yer, Vector3 bakilan)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (NavMesh.SamplePosition(yer, out NavMeshHit h, 3f, NavMesh.AllAreas)) yer = h.position;
        if (cc != null) cc.enabled = false;
        fpc.transform.position = yer;
        if (cc != null) cc.enabled = true;
        Vector3 goz = yer + Vector3.up * 1.6f;
        Vector3 dir = (bakilan - goz).normalized;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        var pf = fpc.GetType().GetField("_cinemachineTargetPitch", O);
        if (pf != null) pf.SetValue(fpc, Mathf.Clamp(-Mathf.Asin(dir.y) * Mathf.Rad2Deg, -35f, 35f));
    }

    static void Adimlar()
    {
        int g = kare - adimBas;
        if (adim < bakislar.Count)
        {
            var b = bakislar[adim];
            if (g == 1) { Git(b.yer, b.bak); etiket = b.ad; }
            if (g == 40) { Cek(); Olc(); }
            if (g >= 41) Sonraki();
            return;
        }
        int a = adim - bakislar.Count;
        var hava = Object.FindObjectOfType<YagmurluHava>();
        switch (a)
        {
            case 0:
                // olay: tipi + ark (yeni kod) / simsek (eski kod), dogus noktasindan
                if (g == 1) { Git(bakislar[0].yer, bakislar[0].bak); etiket = "olay"; }
                if (g == 30)
                {
                    var tb = typeof(YagmurluHava).GetMethod("TipiBaslat", O);
                    if (tb != null) { tb.Invoke(hava, new object[] { 1f, 8f }); L("tipi baslatildi"); }
                }
                if (g == 90) { Cek(); Olc(); }
                if (g == 100) { hava.Cak(1f, true); L("cak"); }
                if (g == 101 || g == 104 || g == 107 || g == 112) Cek();
                if (g >= 130) Sonraki();
                break;
            case 1:
                // isabet: onundeki yere mermi (yeni kodda kar tozu)
                if (g == 1) { Git(bakislar[0].yer, bakislar[0].bak); etiket = "isabet"; }
                if (g == 35)
                {
                    var k = cam.transform;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 yon = (k.forward + Vector3.down * 0.13f + k.right * (i - 2.5f) * 0.05f).normalized;
                        if (Physics.Raycast(k.position, yon, out RaycastHit h, 40f, Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore))
                        {
                            SilahEfektleri.IsabetOynat(h, Quaternion.LookRotation(h.normal), null);
                            YuzeySesi.MermiIsabeti(h, false);
                            if (i == 0) L($"isabet {h.point} normal {h.normal} {h.collider.name}");
                        }
                    }
                }
                if (g == 37 || g == 40 || g == 46) Cek();
                if (g >= 50) Sonraki();
                break;
            case 2:
                // kusbakisi (oyun kamerasi degil): meydanin ustu
                if (g == 1)
                {
                    var go = new GameObject("KusKamera");
                    kus = go.AddComponent<Camera>();
                    go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
                    kus.fieldOfView = 55f;
                    kus.farClipPlane = 600f;
                    kus.targetTexture = rt;
                    kus.enabled = false;
                    Vector3 p0 = bakislar[0].yer;
                    kus.transform.position = p0 + new Vector3(-18f, 26f, -14f);
                    kus.transform.LookAt(p0 + new Vector3(0f, 0f, 22f));
                    etiket = "kus";
                }
                if (g == 20) { CekKamera(kus); }
                if (g == 22)
                {
                    Vector3 p0 = bakislar[0].yer;
                    kus.transform.position = p0 + new Vector3(30f, 18f, 40f);
                    kus.transform.LookAt(p0 + new Vector3(0f, 0f, 10f));
                }
                if (g == 30) { CekKamera(kus); }
                if (g >= 32) Sonraki();
                break;
            default:
                Bitir();
                break;
        }
    }

    static void Sonraki() { adim++; adimBas = kare; }

    static void Olc()
    {
        int yakin = 0, uzak = 0;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>())
        {
            if (ps.name == "Kar_Yakin" || ps.name == "Yagmur_Yakin") yakin += ps.particleCount;
            if (ps.name == "Kar_Uzak" || ps.name == "Yagmur_Uzak") uzak += ps.particleCount;
        }
        var hava = Object.FindObjectOfType<YagmurluHava>();
        L($"{etiket}: tane yakin {yakin} uzak {uzak} tipi {Al(hava, "Tipi")} sis {RenderSettings.fogDensity:F4} kamera {cam.transform.position} karMiktari {Shader.GetGlobalFloat("_KarMiktari"):F2}");
    }

    static void Cek() => CekKamera(cam);

    static void CekKamera(Camera c)
    {
        var eski = c.targetTexture;
        var rtc = eski != null ? eski : RenderTexture.GetTemporary(1600, 900, 24);
        c.targetTexture = rtc;
        Canvas.ForceUpdateCanvases();
        c.Render();
        RenderTexture.active = rtc;
        var t = new Texture2D(rtc.width, rtc.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, rtc.width, rtc.height), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{sira++:000}_{etiket}.jpg"), t.EncodeToJPG(90));
        Object.Destroy(t);
        if (eski == null) { c.targetTexture = null; RenderTexture.ReleaseTemporary(rtc); }
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
