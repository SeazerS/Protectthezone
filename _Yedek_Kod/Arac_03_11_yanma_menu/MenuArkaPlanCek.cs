using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (kopyada, ses kapali): ana menu arka plani icin Karantina gece karesi + ates / lamba noktalari. -mOut <klasor>
public static class MenuArkaPlanCek
{
    static string cikti;
    static int kare, adim, adimKare;
    static readonly List<string> log = new List<string>();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.Add($"[k{kare}] {s}"); File.WriteAllLines(Path.Combine(cikti, "log.txt"), log); }

    struct Aci { public string ad; public Vector3 goz, hedef; public float fov; public int dizilis; }
    static readonly Aci[] Acilar =
    {
        new Aci { ad = "A_jenerator_arkasi", goz = new Vector3(-3.2f, 1.1f, -56f), hedef = new Vector3(1.5f, 1.7f, -20f), fov = 50f, dizilis = 0 },
        new Aci { ad = "C_yukaridan", goz = new Vector3(-6f, 5.5f, -64f), hedef = new Vector3(1f, 1f, -15f), fov = 45f, dizilis = 0 },
        new Aci { ad = "D_us_onu", goz = new Vector3(0.8f, 1.6f, -60f), hedef = new Vector3(0.5f, 2.2f, -10f), fov = 48f, dizilis = 0 },
        new Aci { ad = "B_suru_arkasi", goz = new Vector3(5.5f, 2.4f, -16f), hedef = new Vector3(-0.5f, 0.9f, -46f), fov = 50f, dizilis = 1 },
    };

    static bool girisModu;

    public static void Run()
    {
        cikti = Arg("-mOut") ?? "X:/gorsel06";
        girisModu = Arg("-mMod") == "giris";
        if (girisModu) PozOku();
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-mSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, !girisModu);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}"); };
        EditorApplication.update += girisModu ? (EditorApplication.CallbackFunction)GirisTick : Tick;
        EditorApplication.isPlaying = true;
    }

    // giriş sinematiğinin kareleri, arayüzsüz (gece, ateş, zombiler hazır)
    static float sonrakiAn = 0.3f;
    static RenderTexture grt;
    static void GirisTick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            var gs = Object.FindObjectOfType<GirisSahnesi>();
            if (gs == null || !GirisSahnesi.Oynuyor) { if (kare > 900 || sonrakiAn > 1f) { EditorApplication.update -= GirisTick; Bitir2(); } return; }
            if (gs.Zaman < sonrakiAn) return;
            var c = Camera.main;
            if (c == null) return;
            if (Pozlar.Count > 0) { PozCek(gs, c); return; }
            const int W = 2560, H = 1440;
            if (grt == null) grt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            int maske = c.cullingMask;
            var eski = c.targetTexture;
            c.cullingMask = maske & ~(1 << 5);
            c.targetTexture = grt;
            c.Render();
            c.targetTexture = eski;
            c.cullingMask = maske;
            RenderTexture.active = grt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, $"g_{gs.Zaman:00.0}.jpg"), tex.EncodeToJPG(95));
            Object.DestroyImmediate(tex);
            L($"g {gs.Zaman:F2} kam {c.transform.position} {c.transform.eulerAngles} fov {c.fieldOfView:F1}");
            sonrakiAn += 0.4f;
            if (sonrakiAn > 19.1f) { EditorApplication.update -= GirisTick; Bitir2(); }
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.update -= GirisTick; Bitir2(); }
    }

    // -mPoz "x,y,z>hx,hy,hz@fov;..." -mAnlar "9.2,10,..." -mBoy 1280 : girişin gecesinde kendi açılarım
    static readonly List<(Vector3 goz, Vector3 hedef, float fov)> Pozlar = new List<(Vector3, Vector3, float)>();
    static readonly List<float> Anlar = new List<float>();
    static int anSira;
    static Camera pkam;

    static Vector3 V(string s) { var p = s.Split(','); return new Vector3(float.Parse(p[0], C), float.Parse(p[1], C), float.Parse(p[2], C)); }

    static void PozOku()
    {
        string poz = Arg("-mPoz"), an = Arg("-mAnlar");
        if (poz == null || an == null) return;
        Pozlar.Clear(); Anlar.Clear();
        foreach (var p in poz.Split(';'))
        {
            var a = p.Split('@'); var b = a[0].Split('>');
            Pozlar.Add((V(b[0]), V(b[1]), float.Parse(a[1], C)));
        }
        foreach (var t in an.Split(',')) Anlar.Add(float.Parse(t, C));
        sonrakiAn = Anlar[0];
    }

    static void PozCek(GirisSahnesi gs, Camera ana)
    {
        int W = int.Parse(Arg("-mBoy") ?? "1280"), H = W * 9 / 16;
        if (pkam == null)
        {
            pkam = new GameObject("PozKamerasi").AddComponent<Camera>();
            pkam.CopyFrom(ana);
            var v0 = ana.GetUniversalAdditionalCameraData();
            var v = pkam.GetUniversalAdditionalCameraData();
            v.renderPostProcessing = v0.renderPostProcessing;
            v.volumeLayerMask = v0.volumeLayerMask;
            v.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            v.antialiasingQuality = AntialiasingQuality.High;
            pkam.cullingMask = ana.cullingMask & ~(1 << 5);
            // girişin renk sapması / greni durağan resimde gökkuşağı saçak ve kumlanma yapıyor
            foreach (var vol in Object.FindObjectsOfType<UnityEngine.Rendering.Volume>())
            {
                if (vol.profile == null) continue;
                if (vol.profile.TryGet(out ChromaticAberration ca)) ca.active = false;
                if (vol.profile.TryGet(out FilmGrain fg)) fg.active = false;
                if (vol.profile.TryGet(out LensDistortion ld)) ld.active = false;
                L($"hacim {vol.name} agirlik {vol.weight} kuresel {vol.isGlobal} renkSapma {(ca != null)} gren {(fg != null)}");
            }
            pkam.enabled = false;
            grt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        }
        for (int i = 0; i < Pozlar.Count; i++)
        {
            var p = Pozlar[i];
            pkam.transform.SetPositionAndRotation(p.goz, Quaternion.LookRotation(p.hedef - p.goz));
            pkam.fieldOfView = p.fov;
            pkam.targetTexture = grt;
            pkam.Render();
            RenderTexture.active = grt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string ad = $"p{i}_t{Anlar[anSira].ToString("00.0", C)}";
            File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(95));
            if (W >= 2000) File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (W >= 2000) Noktalar(ad, pkam);
        }
        L($"poz t {gs.Zaman:F2}");
        anSira++;
        if (anSira >= Anlar.Count) { EditorApplication.update -= GirisTick; Bitir2(); return; }
        sonrakiAn = Anlar[anSira];
    }

    // menüde canlandırmak için: görünen ateşler ve sarı lambalar (ekran oranı)
    static void Noktalar(string ad, Camera k)
    {
        var kamEski = kam; kam = k;
        var sb = new StringBuilder("{\"ates\":[");
        int n = 0;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>())
        {
            if (ps.transform.parent != null && ps.transform.parent.GetComponent<ParticleSystem>() != null) continue;
            if (!ps.isPlaying || ps.particleCount == 0) continue;
            var r = ps.GetComponentInChildren<ParticleSystemRenderer>();
            if (r == null || r.sharedMaterial == null || !(r.sharedMaterial.name.Contains("Alev") || r.sharedMaterial.name.Contains("Fire") || r.sharedMaterial.name.Contains("Flame"))) continue;
            if (!Gorunur(r.bounds.center, out Vector3 vp)) continue;
            float boy = Mathf.Clamp(r.bounds.extents.magnitude / Mathf.Max(1f, vp.z) * 1.6f, 0.02f, 0.4f);
            sb.Append(n++ > 0 ? "," : "").Append($"{{\"x\":{vp.x.ToString("F4", C)},\"y\":{vp.y.ToString("F4", C)},\"b\":{boy.ToString("F4", C)},\"ad\":\"{ps.name}\"}}");
        }
        sb.Append("],\"lamba\":[");
        n = 0;
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (!l.enabled || l.type != LightType.Point && l.type != LightType.Spot) continue;
            if (!Gorunur(l.transform.position, out Vector3 vp)) continue;
            Color c = l.color;
            sb.Append(n++ > 0 ? "," : "").Append($"{{\"x\":{vp.x.ToString("F4", C)},\"y\":{vp.y.ToString("F4", C)},\"z\":{vp.z.ToString("F2", C)},\"r\":{c.r.ToString("F2", C)},\"g\":{c.g.ToString("F2", C)},\"bl\":{c.b.ToString("F2", C)},\"i\":{l.intensity.ToString("F2", C)},\"ad\":\"{l.name}\"}}");
        }
        sb.Append("]}");
        File.WriteAllText(Path.Combine(cikti, ad + ".json"), sb.ToString());
        kam = kamEski;
    }

    static void Bitir2()
    {
        L("BITTI");
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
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
    static Camera kam;
    static int aciSira;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (GameManager.Instance == null || kare < 10) return;
            switch (adim)
            {
                case 0:
                    var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
                    if (gg != null) { gg.Saat = 23.4f; gg.gununSuresi = 100000f; }
                    // savunma ölmesin, oyuncu uzakta dursun
                    GameManager.Instance.AttackHeal = 1f;
                    Gec(1);
                    return;
                case 1:
                    GameManager.Instance.HealtBar.fillAmount = 1f;
                    GameManager.Instance.AttackHeal = 1f;
                    if (Dusman.Hepsi.Count(d => d != null && !d.OlduMu) < 9 && K < 1500) return;
                    Diz(Acilar[aciSira].dizilis);
                    Gec(2);
                    return;
                case 2:
                    GameManager.Instance.HealtBar.fillAmount = 1f;
                    // birkaç adım yürüsünler, pozlar doğal olsun
                    if (K < 40) return;
                    Cek(Acilar[aciSira]);
                    aciSira++;
                    if (aciSira >= Acilar.Length) { Bitir(); return; }
                    if (Acilar[aciSira].dizilis != Acilar[aciSira - 1].dizilis) Gec(1);
                    else Gec(3);
                    return;
                case 3:
                    if (K < 2) return;
                    Cek(Acilar[aciSira]);
                    aciSira++;
                    if (aciSira >= Acilar.Length) { Bitir(); return; }
                    Gec(Acilar[aciSira].dizilis != Acilar[aciSira - 1].dizilis ? 1 : 3);
                    return;
            }
        }
        catch (Exception e) { L("HATA " + e); Bitir(); }
    }

    // sürü sokağa: 0 = barikatın kuzeyi (kameraya gelir), 1 = barikatın önü (kamera arkalarında)
    static void Diz(int dizilis)
    {
        var rnd = new System.Random(5 + dizilis);
        var canli = Dusman.Hepsi.Where(d => d != null && !d.OlduMu).ToList();
        int i = 0;
        foreach (var d in canli)
        {
            float z = dizilis == 0 ? -12f - (float)rnd.NextDouble() * 16f : -25f - (float)rnd.NextDouble() * 9f;
            float x = -4.2f + (float)rnd.NextDouble() * 8.4f;
            Vector3 p = new Vector3(x, 0f, z);
            if (NavMesh.SamplePosition(p, out NavMeshHit nh, 3f, NavMesh.AllAreas)) p = nh.position;
            var ajan = d.GetComponent<NavMeshAgent>();
            var cc = d.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            if (ajan != null && ajan.enabled) ajan.Warp(p);
            d.transform.position = p;
            d.transform.rotation = Quaternion.Euler(0f, 180f + (float)(rnd.NextDouble() * 30 - 15), 0f);
            if (cc != null) cc.enabled = true;
            d.zararGormezMi = true;
            i++;
        }
        L($"dizilis {dizilis}: {i} zombi");
    }

    static void Cek(Aci a)
    {
        if (kam == null)
        {
            var ana = Camera.main;
            kam = new GameObject("MenuKamerasi").AddComponent<Camera>();
            kam.nearClipPlane = 0.1f;
            kam.farClipPlane = 600f;
            kam.allowHDR = true;
            var v = kam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            v.renderPostProcessing = true;
            v.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            v.antialiasingQuality = AntialiasingQuality.High;
            if (ana != null) { kam.cullingMask = ana.cullingMask & ~(1 << 5); kam.clearFlags = ana.clearFlags; kam.backgroundColor = ana.backgroundColor; }
            kam.enabled = false;
        }
        kam.fieldOfView = a.fov;
        kam.transform.SetPositionAndRotation(a.goz, Quaternion.LookRotation(a.hedef - a.goz));
        const int W = 2560, H = 1440;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        kam.Render();
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, a.ad + ".png"), tex.EncodeToPNG());
        File.WriteAllBytes(Path.Combine(cikti, a.ad + ".jpg"), tex.EncodeToJPG(88));
        Object.DestroyImmediate(tex);
        rt.Release();

        // görünen ateşler ve uyarı lambaları (normalize ekran konumu)
        var sb = new StringBuilder("{\"ates\":[");
        int n = 0;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>())
        {
            if (ps.transform.parent != null && ps.transform.parent.GetComponent<ParticleSystem>() != null) continue;
            string ad = ps.name;
            if (!(ad.StartsWith("Ates") || ad.Contains("Alev") || ad.Contains("Fire"))) continue;
            if (!Gorunur(ps.transform.position, out Vector3 vp)) continue;
            float boy = Mathf.Clamp(1.2f / Mathf.Max(1f, vp.z), 0.01f, 0.2f);
            sb.Append(n++ > 0 ? "," : "").Append($"{{\"x\":{vp.x.ToString("F4", C)},\"y\":{vp.y.ToString("F4", C)},\"b\":{boy.ToString("F4", C)}}}");
        }
        sb.Append("],\"lamba\":[");
        n = 0;
        foreach (var t in Object.FindObjectsOfType<Transform>().Where(x => x.name.StartsWith("UyariLambasi")))
        {
            if (!Gorunur(t.position + Vector3.up * 0.15f, out Vector3 vp)) continue;
            float boy = Mathf.Clamp(0.8f / Mathf.Max(1f, vp.z), 0.008f, 0.15f);
            sb.Append(n++ > 0 ? "," : "").Append($"{{\"x\":{vp.x.ToString("F4", C)},\"y\":{vp.y.ToString("F4", C)},\"b\":{boy.ToString("F4", C)}}}");
        }
        sb.Append("]}");
        File.WriteAllText(Path.Combine(cikti, a.ad + ".json"), sb.ToString());
        L($"{a.ad}: {sb}");
    }

    static bool Gorunur(Vector3 p, out Vector3 vp)
    {
        vp = kam.WorldToViewportPoint(p);
        if (vp.z <= 0.2f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;
        Vector3 o = kam.transform.position;
        Vector3 d = p - o;
        // önünde duvar varsa sayma
        if (Physics.Raycast(o, d.normalized, out RaycastHit h, d.magnitude - 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && h.collider.GetComponentInParent<Dusman>() == null && !(h.collider is CharacterController)) return false;
        return true;
    }
}
