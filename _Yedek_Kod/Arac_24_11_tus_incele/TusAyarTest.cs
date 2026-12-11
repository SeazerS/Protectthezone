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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 24.11 tuslar (fener G / incele F, Ayarlar > TUSLAR), parlaklik, nasil oynanir. Karantina: HUD rozetleri, duraklatma >
// ayarlar paneli (TUSLAR + Parlaklik, ekrana sigiyor mu), atama / takas / sifirla, tus bekleme gorunumu, parlaklik 0 / orta / tam kare olcumu;
// sonra AnaMenu: ayarlar ve nasil oynanir paneli.  -taOut <klasor>
public static class TusAyarTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static float sonParlaklik;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    public static void Run()
    {
        cikti = Arg("-taOut") ?? "E:/ptz_out/tus_24_11";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        // temiz baslangic: kopyanin kayitli tuslari / parlakligi
        foreach (Tuslar.Eylem e in Enum.GetValues(typeof(Tuslar.Eylem))) PlayerPrefs.DeleteKey("Tus_" + e);
        PlayerPrefs.DeleteKey("Parlaklik");
        Tuslar.YenidenOku();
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
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static void Kanvaslar(Camera c)
    {
        cam = c;
        if (rt == null) rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
    }

    static void Cek(string ad)
    {
        Kanvaslar(cam);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        var px = tex.GetPixels32();
        double top = 0; for (int i = 0; i < px.Length; i += 5) top += (px[i].r + px[i].g + px[i].b) / 765.0;
        sonParlaklik = (float)(top / (px.Length / 5.0));
        Object.DestroyImmediate(tex);
        L($"kare {ad}: ort parlaklik {sonParlaklik:F3}");
    }

    static string Yazi(Transform t) => t != null && t.TryGetComponent(out TextMeshProUGUI y) ? y.text : "-";
    static Transform Bul(string ad) => Object.FindObjectsOfType<Transform>(true).FirstOrDefault(x => x.name == ad);

    static RectTransform AyarPaneli() => Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.Find("General_Audio") != null && r.Find("Bolum_SES") != null && r.gameObject.activeInHierarchy);

    // panel ekrandan tasiyor mu (tuval dunya koselerine gore)
    static void SigiyorMu(RectTransform p, string ne)
    {
        if (p == null) { Kontrol(false, ne + ": ayar paneli bulunamadi"); return; }
        var kok = p.GetComponentInParent<Canvas>().rootCanvas.GetComponent<RectTransform>();
        var a = new Vector3[4]; var b = new Vector3[4];
        p.GetWorldCorners(a); kok.GetWorldCorners(b);
        Vector3 pa = kok.InverseTransformPoint(a[0]), pb = kok.InverseTransformPoint(a[2]), ka = kok.InverseTransformPoint(b[0]), kb = kok.InverseTransformPoint(b[2]);
        bool ok = pa.x >= ka.x - 1 && pa.y >= ka.y - 1 && pb.x <= kb.x + 1 && pb.y <= kb.y + 1;
        Kontrol(ok, $"{ne}: ayar paneli ekrana sigiyor (panel {pa.y:F0}..{pb.y:F0}, tuval {ka.y:F0}..{kb.y:F0}, boy {p.rect.height:F0})");
    }

    static void PanelDenetle(string ne)
    {
        var p = AyarPaneli();
        SigiyorMu(p, ne);
        if (p == null) return;
        Kontrol(p.Find("Bolum_TUŞLAR") != null, $"{ne}: TUSLAR bolumu var");
        int h = 0; for (int i = 0; i < 6; i++) if (p.Find("TusHucre_" + i) != null) h++;
        Kontrol(h == 6, $"{ne}: 6 tus hucresi ({h})");
        var par = p.Find("Parlaklik");
        Kontrol(par != null && par.GetComponentInChildren<Slider>(true) != null, $"{ne}: Parlaklik satiri ve kaydiricisi var (deger yazisi '{Yazi(par != null ? par.Find("Deger") : null)}')");
        var etiketler = new List<string>();
        for (int i = 0; i < 6; i++) { var c = p.Find("TusHucre_" + i); if (c != null) etiketler.Add(Yazi(c.Find("Ad")) + "=" + Yazi(c.Find("Tus/Harf"))); }
        L($"   {ne} tuslar: " + string.Join(", ", etiketler));
        // ust uste binme: her iki hucre / satir dikdortgeni kesismesin
        var kutular = new List<(string ad, Rect r)>();
        foreach (Transform c in p)
        {
            if (!(c is RectTransform r) || !c.gameObject.activeSelf) continue;
            if (!(c.name.StartsWith("TusHucre_") || c.name == "General_Audio" || c.name == "Music" || c.name == "EffecktAudio" || c.name == "MouseSensitive" || c.name == "DurbunHassasiyeti" || c.name == "FullScreen" || c.name == "GrafikKalitesi" || c.name == "Parlaklik" || c.name.StartsWith("Bolum_"))) continue;
            var k = new Vector3[4]; r.GetWorldCorners(k);
            Vector3 a0 = p.InverseTransformPoint(k[0]), a2 = p.InverseTransformPoint(k[2]);
            // satirlarin dikey yaridan biraz azi: komsu satirlar kenarda degebilir
            float yy = (a2.y - a0.y) * 0.3f;
            kutular.Add((c.name, Rect.MinMaxRect(a0.x, a0.y + yy, a2.x, a2.y - yy)));
        }
        int carpisma = 0;
        for (int i = 0; i < kutular.Count; i++) for (int j = i + 1; j < kutular.Count; j++) if (kutular[i].r.Overlaps(kutular[j].r)) { carpisma++; L($"   ust uste: {kutular[i].ad} / {kutular[j].ad}"); }
        Kontrol(carpisma == 0, $"{ne}: satirlar ust uste binmiyor ({kutular.Count} kutu)");
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Kanvaslar(gm.benimCam);
        Kontrol(Tuslar.Fener == KeyCode.G && Tuslar.Incele == KeyCode.F && Tuslar.Bomba == KeyCode.T && Tuslar.Etkilesim == KeyCode.E && Tuslar.Sarjor == KeyCode.R && Tuslar.Alarm == KeyCode.M,
            $"varsayilan tuslar: fener {Tuslar.Fener}, incele {Tuslar.Incele}, bomba {Tuslar.Bomba}, etkilesim {Tuslar.Etkilesim}, sarjor {Tuslar.Sarjor}, alarm {Tuslar.Alarm}");
        Sonra(20, () =>
        {
            Cek("01_hud");
            Kontrol(Yazi(Bul("Fener_Panel")?.Find("Tus/Harf") ?? Bul("Fener_Panel")?.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(x => x.GetComponent<TusRozeti>() != null)?.transform) == "G", "HUD fener rozeti G");
            var kit = Bul("Health_Panel"); var bom = Bul("Bomb_Panel");
            Kontrol(Yazi(kit?.Find("Tus/Harf")) == "E" && Yazi(bom?.Find("Tus/Harf")) == "T", $"HUD kit / bomba rozetleri E / T ({Yazi(kit?.Find("Tus/Harf"))} / {Yazi(bom?.Find("Tus/Harf"))})");
        });
        // duraklatma > ayarlar
        Sonra(5, () => gm.GetType().GetMethod("PauseGame", O).Invoke(gm, null));
        Sonra(10, () => gm.Settings());
        Sonra(10, () => { Cek("02_ayarlar_oyun"); PanelDenetle("oyun ici"); });
        // atama: fener V, sonra fener F (incele ile yer degistirir), sonra sifirla
        Sonra(3, () =>
        {
            bool ok = Tuslar.Ata(Tuslar.Eylem.Fener, KeyCode.V);
            Kontrol(ok && Tuslar.Fener == KeyCode.V, "fener V'ye atandi");
        });
        Sonra(3, () =>
        {
            Cek("03_ayarlar_fener_v");
            var p = AyarPaneli();
            Kontrol(Yazi(p?.Find("TusHucre_0/Tus/Harf")) == "V", "ayardaki fener dugmesi V gosteriyor");
            var f = Bul("Fener_Panel");
            var roz = f != null ? f.GetComponentsInChildren<TusRozeti>(true).FirstOrDefault() : null;
            Kontrol(roz != null && Yazi(roz.transform) == "V", "HUD fener rozeti V'ye guncellendi");
            Kontrol(!Tuslar.Ata(Tuslar.Eylem.Fener, KeyCode.W) && !Tuslar.Ata(Tuslar.Eylem.Fener, KeyCode.Alpha2) && !Tuslar.Ata(Tuslar.Eylem.Fener, KeyCode.Escape) && Tuslar.Fener == KeyCode.V, "hareket / silah secimi / ESC atanamiyor");
            Tuslar.Ata(Tuslar.Eylem.Fener, KeyCode.F);
            Kontrol(Tuslar.Fener == KeyCode.F && Tuslar.Incele == KeyCode.V, $"fener F alinca incele eskisine (V) gecti (takas): fener {Tuslar.Fener}, incele {Tuslar.Incele}");
            Kontrol(PlayerPrefs.GetInt("Tus_Fener", 0) == (int)KeyCode.F && PlayerPrefs.GetInt("Tus_Incele", 0) == (int)KeyCode.V, "atama kaydedildi");
            Tuslar.Sifirla();
            Kontrol(Tuslar.Fener == KeyCode.G && Tuslar.Incele == KeyCode.F && !PlayerPrefs.HasKey("Tus_Fener"), "sifirla: fener G, incele F");
        });
        // tus bekleme gorunumu
        Sonra(3, () =>
        {
            var p = AyarPaneli();
            var at = p != null ? p.Find("TusHucre_1/Tus")?.GetComponent<TusAtama>() : null;
            if (at == null) { Kontrol(false, "TusAtama bulunamadi"); return; }
            at.Bekle();
        });
        Sonra(4, () =>
        {
            var p = AyarPaneli();
            Cek("04_ayarlar_tus_bekliyor");
            Kontrol(Yazi(p?.Find("TusHucre_1/Tus/Harf")) == "TUŞA BAS" && TusAtama.Mesgul, "dugmeye basinca TUSA BAS bekliyor (ESC menuyu kapatmaz)");
            var at = p.Find("TusHucre_1/Tus").GetComponent<TusAtama>();
            typeof(TusAtama).GetMethod("Birak", O).Invoke(at, null);
        });
        Sonra(4, () =>
        {
            var p = AyarPaneli();
            Kontrol(Yazi(p?.Find("TusHucre_1/Tus/Harf")) == "F", "vazgecince tekrar F");
            // parlaklik kaydiricisi: degeri ayarlayinca uygulanir
            var s = p.Find("Parlaklik").GetComponentInChildren<Slider>(true);
            s.value = 0.8f;
            // 08.12 Fable E: acma tarafi yeniden tasarlandi (gama en cok +0.04 + orta ton en cok 0.10); 0.8'de gama 0.024, orta ton 0.060 (+-0.003). Gevsetme degil, yeni tanim
            Kontrol(Mathf.Abs(Parlaklik.Deger - 0.8f) < 0.001f && Mathf.Abs(Parlaklik.Ofset - 0.024f) <= 0.003f && Mathf.Abs(Parlaklik.OrtaTon - 0.060f) <= 0.003f,
                $"parlaklik kaydiricisi uyguluyor (deger {Parlaklik.Deger:F2}, gama ofseti {Parlaklik.Ofset:F3}, orta ton {Parlaklik.OrtaTon:F3}, yazi '{Yazi(p.Find("Parlaklik/Deger"))}')");
            s.value = 0.5f;
            Cek("05_ayarlar_son");
            gm.CloseSettings(); gm.ResumePanel();
        });
        // parlaklik olcumu: ayni kare, uc deger
        Sonra(10, () => { Parlaklik.Uygula(0f); });
        Sonra(3, () => Cek("06_parlaklik_0"));
        Sonra(1, () => { L("   p0 " + sonParlaklik.ToString("F3")); p0 = sonParlaklik; Parlaklik.Uygula(0.5f); });
        Sonra(3, () => { Cek("07_parlaklik_orta"); p5 = sonParlaklik; Parlaklik.Uygula(1f); });
        Sonra(3, () =>
        {
            Cek("08_parlaklik_tam"); p10 = sonParlaklik;
            Kontrol(p0 < p5 - 0.01f && p10 > p5 + 0.01f, $"parlaklik etkili: 0 -> {p0:F3}, orta -> {p5:F3}, tam -> {p10:F3}");
            Parlaklik.Uygula(0.5f);
        });
        // ana menu
        Sonra(5, () => SceneManager.LoadScene("AnaMenu"));
        Sonra(60, () =>
        {
            var c = Camera.main != null ? Camera.main : Object.FindObjectsOfType<Camera>().FirstOrDefault();
            Kanvaslar(c);
            var m = Object.FindObjectOfType<AnaMenu>();
            Kontrol(m != null, "ana menu yuklendi");
            m.Ayarlar();
        });
        Sonra(15, () => { Cek("09_menu_ayarlar"); PanelDenetle("ana menu"); });
        Sonra(3, () => Object.FindObjectOfType<AnaMenu>().NasilOynanir());
        Sonra(10, () =>
        {
            Cek("10_menu_nasil");
            var n = Bul("NasilPanel");
            string Cip(string ad) => Yazi(n?.Find(ad + "/Tus"));
            L($"   nasil: E='{Cip("Tus_E")}' incele='{Cip("Tus_E (basılı)")}' T='{Cip("Tus_T")}' fener='{Cip("Tus_F")}' R='{Cip("Tus_R")}' M='{Cip("Tus_M")}' | {Yazi(n?.Find("Aciklama_E (basılı)"))} | {Yazi(n?.Find("Aciklama_F"))}");
            Kontrol(Cip("Tus_F") == "G" && Cip("Tus_E (basılı)") == "F" && Yazi(n?.Find("Aciklama_E (basılı)")) == "Silahı incele", "nasil oynanir: fener G, silahi incele F");
        });
    }

    static float p0, p5, p10;
}
