using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 03.11 gorselleri. -gOut <klasor> -gMod menu|sehir|karantina [-gSaat 12]
public static class Gorsel03
{
    static string cikti, mod;
    static float saat = -1f;
    static int kare;
    static Camera kam;
    static readonly List<string> log = new List<string>();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.Add(s); File.WriteAllLines(Path.Combine(cikti, mod + "_log.txt"), log); }

    public static void Run()
    {
        cikti = Arg("-gOut") ?? "X:/gorsel03";
        mod = Arg("-gMod") ?? "menu";
        if (float.TryParse(Arg("-gSaat") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)) saat = s;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        string sahne = mod == "menu" ? "Assets/Scenes/AnaMenu.unity" : mod == "sehir" || mod == "modeller" || mod == "giris" || mod == "telefon" ? "Assets/Scenes/SampleScene.unity" : "Assets/Scenes/KarantinaSokagi.unity";
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        var f = typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic);
        if (f != null) f.SetValue(null, mod != "giris");
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}\n{st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }

    static void Kaydet(string ad, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        kam.Render();
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        rt.Release();
        Object.DestroyImmediate(tex);
    }

    static Camera DunyaKamerasi()
    {
        var ana = Camera.main;
        var go = new GameObject("GorselKamerasi");
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 50f;
        c.nearClipPlane = 0.1f;
        c.farClipPlane = 600f;
        c.allowHDR = true;
        var veri = go.AddComponent<UniversalAdditionalCameraData>();
        veri.renderPostProcessing = true;
        veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (ana != null) { c.cullingMask = ana.cullingMask; c.clearFlags = ana.clearFlags; c.backgroundColor = ana.backgroundColor; }
        return c;
    }

    static void Bak(Vector3 goz, Vector3 hedef) => kam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(hedef - goz));

    static readonly float[] MenuAnlari = { 0.15f, 0.45f, 0.75f, 1.05f, 1.4f, 1.8f, 2.4f, 3.2f, 4.5f, 6.5f };
    static int menuSira;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (mod == "menu") MenuTick();
            else DunyaTick();
        }
        catch (Exception e) { L("HATA " + e); Bitir(); }
    }

    static void MenuTick()
    {
        if (kare == 3)
        {
            var go = new GameObject("PanelKamerasi");
            kam = go.AddComponent<Camera>();
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.backgroundColor = Color.black;
            kam.cullingMask = ~0;
            kam.nearClipPlane = 0.05f;
            // tuval boyu sabit kalsın (hedef doku takılıp çıkınca TMP ağı yeniden üretiyor)
            kam.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas))
            { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = kam; cv.planeDistance = 5f; }
            Canvas.ForceUpdateCanvases();
            return;
        }
        if (kam == null) return;
        // harita paneline gidip dön: başlık bozulmasın
        var am = Object.FindObjectOfType<AnaMenu>();
        if (am != null && Time.time >= 3.8f && Time.time < 3.84f) am.Oyna();
        if (am != null && Time.time >= 4.2f && Time.time < 4.24f) am.Geri();
        if (menuSira >= MenuAnlari.Length) { Bitir(); return; }
        if (Time.time >= MenuAnlari[menuSira])
        {
            var rt = kam.targetTexture;
            kam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, $"menu_{menuSira:00}_{Time.time:F2}.jpg"), tex.EncodeToJPG(90));
            Object.DestroyImmediate(tex);
            menuSira++;
        }
    }

    static readonly float[] GirisAnlari = { 0.6f, 1.8f, 3.0f, 4.2f, 16.0f, 18.0f, 18.6f };
    static int girisSira;

    static void GirisTick()
    {
        var gs = Object.FindObjectOfType<GirisSahnesi>();
        if (gs == null) { if (kare > 600) Bitir(); return; }
        if (girisSira >= GirisAnlari.Length || kare > 1500) { Bitir(); return; }
        if (gs.Zaman < GirisAnlari[girisSira]) return;
        var c = Camera.main;
        if (c == null) return;
        var eski = kam;
        kam = c;
        Kaydet($"giris_{girisSira}_{gs.Zaman:F1}", 1600, 900);
        kam = eski;
        girisSira++;
    }

    static void DunyaTick()
    {
        if (mod == "giris") { GirisTick(); return; }
        if (kare < 60) return;
        if (kare == 60)
        {
            var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
            if (gg != null && saat >= 0f) { gg.Saat = saat; gg.gununSuresi = 100000f; }
            foreach (var d in Dusman.Hepsi.ToList()) if (d != null) Object.Destroy(d.gameObject);
            return;
        }
        if (kare < 75) return;
        foreach (var d in Dusman.Hepsi.ToList()) if (d != null) Object.Destroy(d.gameObject);
        kam = DunyaKamerasi();
        string ek = saat >= 0f ? "_s" + saat.ToString("F0") : "";
        if (mod == "telefon")
        {
            foreach (var t in Object.FindObjectsOfType<Transform>().Where(x => x.name.StartsWith("Phone")))
                L($"{t.name}: dunya {t.position} sinir {(t.GetComponentInChildren<Renderer>() != null ? t.GetComponentInChildren<Renderer>().bounds.ToString() : "")}");
            Vector3 m = new Vector3(-51.09f, 0.33f, -51.71f);
            var ilk = Object.FindObjectsOfType<Transform>().FirstOrDefault(x => x.name == "Phone (1)");
            if (ilk != null) m = ilk.position;
            var ag = UnityEngine.AI.NavMesh.CalculateTriangulation();
            L($"merkez {m}; navmesh ucgen {ag.indices.Length / 3}");
            Bak(m + new Vector3(6.5f, 1.4f, 3.5f), m + Vector3.up * 1.0f); Kaydet("telefon_1", 1600, 900);
            Bak(m + new Vector3(9f, 2.2f, -6f), m + Vector3.up * 0.8f); Kaydet("telefon_2", 1600, 900);
        }
        else if (mod == "modeller")
        {
            var ap = SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).First();
            foreach (var r in ap.GetComponentsInChildren<Renderer>()) r.enabled = false;
            Vector3 o = ap.transform.position; o.y = ap.GovdeSiniri.min.y;
            string[] adlar = { "power_box_01", "utility_box_01", "utility_box_02", "exterior_aircon_unit", "portable_generator", "propane_tank", "security_light" };
            float x = -5f;
            foreach (var ad in adlar)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefab/Harita/Karantina/{ad}/{ad}.fbx");
                if (pf == null) { L("yok " + ad); continue; }
                var g = (GameObject)Object.Instantiate(pf);
                g.transform.position = Vector3.zero;
                var rs = g.GetComponentsInChildren<Renderer>();
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                L($"{ad}: boyut {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} parca {rs.Length} " + string.Join(",", g.GetComponentsInChildren<MeshFilter>().Select(m => m.name)));
                g.transform.position = o + new Vector3(x + b.size.x * 0.5f - b.center.x, -b.min.y, 1.2f - b.center.z);
                x += b.size.x + 0.4f;
            }
            Bak(o + new Vector3(0f, 1.8f, 6.5f), o + new Vector3(0f, 0.8f, 1.2f)); Kaydet("modeller_on", 1600, 900);
            Bak(o + new Vector3(4f, 2.2f, 5f), o + new Vector3(0f, 0.6f, 1.2f)); Kaydet("modeller_sag", 1600, 900);
        }
        else if (mod == "sehir")
        {
            int i = 0;
            foreach (var sn in SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x))
            {
                Bounds b = sn.GovdeSiniri;
                L($"{sn.name}: konum {sn.transform.position} sinir merkez {b.center} boyut {b.size}");
                Vector3 m = b.center;
                float zemin = b.min.y;
                foreach (var (ad, aci, uzak, boy) in new[] { ("on", 0f, 7f, 1.7f), ("sag", 40f, 6f, 1.7f), ("sol", -40f, 6f, 1.7f), ("uzak", 15f, 16f, 2.2f), ("yakin", 20f, 3.4f, 1.7f), ("yan", 80f, 5f, 2.0f) })
                {
                    Vector3 yon = Quaternion.Euler(0f, aci, 0f) * Vector3.forward;
                    Bak(new Vector3(m.x, zemin, m.z) + yon * uzak + Vector3.up * boy, m);
                    Kaydet($"sehir_ap{i}_{ad}{ek}", 1600, 900);
                }
                i++;
            }
        }
        else
        {
            foreach (var t in Object.FindObjectsOfType<Transform>().Where(x => x.name.StartsWith("Cit_") || x.name.StartsWith("Sinir_AraDogu")))
            {
                var bc = t.GetComponent<BoxCollider>();
                L($"{t.name}: konum {t.position} katman {t.gameObject.layer} carpistirici {(bc != null ? bc.bounds.ToString() : "yok")} cocuk {t.childCount}");
            }
            Bak(new Vector3(0f, 1.7f, -53.5f), new Vector3(-7f, 1.2f, -38f)); Kaydet("karantina_kontrol_bati" + ek, 1600, 900);
            Bak(new Vector3(0f, 1.7f, -53.5f), new Vector3(7f, 1.2f, -38f)); Kaydet("karantina_kontrol_dogu" + ek, 1600, 900);
            Bak(new Vector3(36f, 1.7f, 41f), new Vector3(46f, 1.2f, 38f)); Kaydet("karantina_aradogu" + ek, 1600, 900);
            Bak(new Vector3(36f, 1.7f, 41f), new Vector3(46f, 1.2f, 46f)); Kaydet("karantina_aradogu2" + ek, 1600, 900);
        }
        Bitir();
    }
}
