using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali) 07.12 gece: yazi tasmasi matrisi (TasmaYaz.cs'teki TasmaOlcer ile). Etkin dilde (-dil tr / en),
// dort ekran oraninda (16:9, 21:9, 16:10, 5:4):
//  A acilis (-acilisGoster): kayit ekrani + sondaki oyun adi; ad iki dilde "PROTECT THE" / "ZONE." ve ekrana sigiyor mu
//  B ana menu: ana / ayarlar / nasil oynanir (2 sayfa) / harita (4 zorluk, butun kurallar, her ipucu, kilit uyarilari) / sicil;
//    8 rutbe x (ana menu rutbe satiri + sicil) 16:9 ve 5:4'te
//  C giris sinematigi (Karantina + Sehir): plandaki her yazi, operator karti 8 rutbe, tehdit karti 4 zorluk x (kuralsiz / butun kurallar),
//    baslik karti + mod cipleri, boss ad karti
//  D oyun sonu paneli (Karantina): zafer / kayip x 8 rutbe terfisi + en uzun ek duyuru; duraklatma + oyun ici ayarlar
// Sonda kopyanin rekor / zorluk anahtarlari geri yazilir.  -tsOut <klasor>
public static class TasmaTest
{
    static string cikti;
    static int kare, hata, tamam, bekle, jpg;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Camera kam;
    static RenderTexture rt;
    static int rw, rh;
    static readonly (int w, int h, string ad)[] Oranlar = { (1920, 1080, "16x9"), (2560, 1080, "21x9"), (1920, 1200, "16x10"), (1280, 1024, "5x4") };
    static readonly Dictionary<string, int> eskiPrefs = new Dictionary<string, int>();
    static readonly List<string> anahtarlar = new List<string>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (ok) tamam++; else hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static object Cagir(object o, string ad, params object[] a)
    {
        var m = o.GetType().GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
        if (m == null) { L("BULGU metot yok: " + ad); return null; }
        return m.Invoke(o, a);
    }

    public static void Run()
    {
        cikti = Arg("-tsOut") ?? "E:/ptz_out/tasma_test";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PrefsSakla();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        // oyun girisi kendiliginden oynamasin: kartlar C'de elle kurulur
        typeof(GirisSahnesi).GetField("oynandi", SO)?.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + (st ?? "").Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; akis = Akis(); return; }
            if (kare > 60000) { L("ZAMAN ASIMI"); Bitir(); return; }
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Mathf.Max(0, n - 1);
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); Bitir(); }
    }

    static bool bitti;
    static void Bitir()
    {
        if (bitti) return;
        bitti = true;
        try { PrefsGeri(); } catch (Exception e) { L("ISTISNA prefs geri " + e.Message); }
        TasmaOlcer.Yaz(Path.Combine(cikti, "tasma.txt"));
        var tur = TasmaOlcer.Bulgular.Values.GroupBy(b => b.tur).Select(g => g.Key + " " + g.Count());
        L("TASMA OZETI: " + string.Join(", ", tur) + $"  (tarama {TasmaOlcer.TaramaSayisi}, gorunur farkli yazi {TasmaOlcer.Gorulen.Count})");
        foreach (var b in TasmaOlcer.Bulgular.Values.OrderBy(b => b.tur).ThenByDescending(b => b.miktar))
            L($"  BULGU {b.tur} {b.miktar:F1} [{b.etiket} {b.tuval}] {b.yol} '{b.metin}'");
        L($"BITTI hata={hata} tamam={tamam} tasma={TasmaOlcer.Bulgular.Count}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    // ---------------------------------------------------------------- kopyanin anahtarlari
    static void PrefsSakla()
    {
        anahtarlar.AddRange(new[] { "Toplam_Oldurme", "Toplam_Zafer", "Zorluk", "ZorlukKurallar" });
        foreach (var h in Rekorlar.Haritalar)
            for (int z = 0; z < 4; z++) anahtarlar.Add("Rekor_" + h + "_Zafer_" + (Zorluk.Seviye)z);
        foreach (var k in anahtarlar) eskiPrefs[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : int.MinValue;
    }

    static void PrefsGeri()
    {
        foreach (var kv in eskiPrefs) { if (kv.Value == int.MinValue) PlayerPrefs.DeleteKey(kv.Key); else PlayerPrefs.SetInt(kv.Key, kv.Value); }
        PlayerPrefs.Save();
        Zorluk.Yenile();
        L("kopya anahtarlari geri yazildi (" + eskiPrefs.Count + ")");
    }

    static void ZaferleriSifirla()
    {
        foreach (var h in Rekorlar.Haritalar)
            for (int z = 0; z < 4; z++) PlayerPrefs.SetInt("Rekor_" + h + "_Zafer_" + (Zorluk.Seviye)z, 0);
    }

    // rutbe b, ilerleme sayilari en uzun hali ("11.999 / 12.000"); en ustte 99.999
    static void Rutbe_(int b)
    {
        ZaferleriSifirla();
        int son = Rutbe.SonrakiEsik(b);
        PlayerPrefs.SetInt("Toplam_Oldurme", son < 0 ? 99999 : son - 1);
        PlayerPrefs.SetInt("Toplam_Zafer", 99);
        PlayerPrefs.Save();
        if (Rutbe.Simdiki != b) L($"BULGU rutbe ayarlanamadi: istenen {b}, olan {Rutbe.Simdiki}");
    }

    // kabus acik (ZOR zaferi), rutbe CELLAT AVCISI (Ingilizcede en uzun ad)
    static void KabusAc()
    {
        Rutbe_(6);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + Zorluk.Seviye.Zor, 1);
        PlayerPrefs.SetInt("Toplam_Oldurme", 7999 - 500);
        PlayerPrefs.Save();
        Zorluk.Yenile();
    }

    static void Mod(int seviye, int kural)
    {
        Zorluk.Secili = (Zorluk.Seviye)seviye;
        Zorluk.SeciliKurallar = (Zorluk.Kural)kural;
        Zorluk.Yenile();
    }

    // ---------------------------------------------------------------- kamera / oran / olcum
    static void Kamera()
    {
        if (kam != null) return;
        var go = new GameObject("TasmaKamera");
        Object.DontDestroyOnLoad(go);
        kam = go.AddComponent<Camera>();
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(0.08f, 0.09f, 0.1f);
        // dunyadan uzakta: karede yalniz arayuz (katmanlari karisik tuvaller de cizilsin diye maske acik)
        go.transform.position = new Vector3(0f, -5000f, 0f);
        kam.cullingMask = ~0;
        kam.nearClipPlane = 0.1f;
        kam.farClipPlane = 50f;
        kam.depth = 100;
        Boyut(1920, 1080);
    }

    static void Bagla()
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas || cv.renderMode == RenderMode.WorldSpace) continue;
            if (cv.renderMode == RenderMode.ScreenSpaceCamera && cv.worldCamera == kam) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = kam;
            cv.planeDistance = 1f;
        }
        Olcekle();
    }

    static void Olcekle()
    {
        var m = typeof(CanvasScaler).GetMethod("Handle", O);
        foreach (var s in Object.FindObjectsOfType<CanvasScaler>(true)) if (s.isActiveAndEnabled) m?.Invoke(s, null);
        Canvas.ForceUpdateCanvases();
    }

    static void Boyut(int w, int h)
    {
        if (rt != null && rw == w && rh == h) return;
        if (rt != null) { kam.targetTexture = null; rt.Release(); }
        rt = new RenderTexture(w, h, 24);
        rw = w; rh = h;
        kam.targetTexture = rt;
        GirisArayuzu.testOrani = w / (float)h;
        Olcekle();
    }

    static int sonBulgu;
    static void Olc(string etiket)
    {
        Bagla();
        TasmaOlcer.Etiket = etiket;
        TasmaOlcer.Tara();
        int n = TasmaOlcer.Bulgular.Count;
        if (n > sonBulgu) L($"olcum {etiket}: yeni bulgu {n - sonBulgu}");
        sonBulgu = n;
    }

    static void Cek(string etiket)
    {
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        kam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{jpg++:000}_{etiket}.jpg"), tex.EncodeToJPG(85));
        Object.DestroyImmediate(tex);
    }

    // ---------------------------------------------------------------- akis
    static IEnumerator Akis()
    {
        yield return 5;
        Kamera();
        L($"dil {(Dil.Ingilizce ? "EN" : "TR")}, tablo {Dil.TabloBoyu}");

        // ---- A: acilis
        if (AcilisGirisi.Calisiyor)
        {
            Bagla();
            while (AcilisGirisi.Calisiyor && AcilisGirisi.Zamani < 10.7f) yield return 1;
            Time.timeScale = 0f;
            foreach (var o in Oranlar) { Boyut(o.w, o.h); yield return 3; Olc("acilis_kayit_" + o.ad); Cek("A_kayit_" + o.ad); }
            Time.timeScale = 1f;
            while (AcilisGirisi.Calisiyor && AcilisGirisi.Zamani < 14.8f) yield return 1;
            Time.timeScale = 0f;
            foreach (var o in Oranlar) { Boyut(o.w, o.h); yield return 3; Olc("acilis_ad_" + o.ad); AdKontrol(o.ad); Cek("A_ad_" + o.ad); }
            Time.timeScale = 1f;
            AcilisGirisi.Atla();
        }
        else L("BULGU acilis oynamadi (-acilisGoster verilmedi mi?)");
        for (int i = 0; i < 900 && (AcilisGirisi.Calisiyor || Object.FindObjectOfType<AnaMenu>() == null); i++) yield return 1;
        yield return 30;

        // ---- B: ana menu
        var menu = Object.FindObjectOfType<AnaMenu>();
        if (menu == null) { Kontrol(false, "ana menu bulunamadi"); yield break; }
        Mod(1, 0);
        menu.ZorlukYenile();
        foreach (var o in Oranlar)
        {
            Boyut(o.w, o.h); yield return 3;
            menu.Geri(); yield return 3; Olc("menu_ana_" + o.ad); Cek("B_ana_" + o.ad);
            menu.Ayarlar(); yield return 3; Olc("menu_ayar_" + o.ad); Cek("B_ayar_" + o.ad);
            menu.Geri(); menu.NasilOynanir(); yield return 3; Olc("menu_nasil_" + o.ad); Cek("B_nasil_" + o.ad);
            SonrakiSayfa(menu.nasilPanel); yield return 3; Olc("menu_nasil2_" + o.ad); Cek("B_nasil2_" + o.ad);
            menu.Geri(); menu.Oyna(); yield return 3; Olc("menu_harita_" + o.ad); Cek("B_harita_" + o.ad);
            for (int s = 0; s < 4; s++) { Cagir(menu, "ZorlukSec", (Zorluk.Seviye)s); yield return 2; Olc($"menu_harita_z{s}_" + o.ad); }
            Zorluk.SeciliKurallar = (Zorluk.Kural)15; menu.ZorlukYenile(); yield return 2; Olc("menu_harita_kurallar_" + o.ad); Cek("B_harita_kurallar_" + o.ad);
            foreach (var ip in menu.haritaPanel.GetComponentsInChildren<MenuIpucu>(false))
            {
                ip.girdi?.Invoke(); yield return 2; Olc("menu_ipucu_" + ip.name + "_" + o.ad);
                ip.cikti?.Invoke();
            }
            Cagir(menu, "KilitUyari"); yield return 2; Olc("menu_kilit_" + o.ad);
            Mod(1, 0); menu.ZorlukYenile();
            menu.Geri(); menu.Sicil(); yield return 3; Olc("menu_sicil_" + o.ad); Cek("B_sicil_" + o.ad);
            menu.Geri(); yield return 2;
        }
        foreach (var o in new[] { Oranlar[0], Oranlar[3] })
        {
            Boyut(o.w, o.h); yield return 3;
            for (int b = 0; b < Rutbe.Basamaklar.Length; b++)
            {
                Rutbe_(b);
                Cagir(menu, "RutbeGoster");
                menu.Geri(); yield return 2; Olc($"menu_rutbe_r{b}_" + o.ad);
                menu.Sicil(); yield return 2; Olc($"menu_sicil_r{b}_" + o.ad);
                if (b == 6 || b == 7) Cek($"B_sicil_r{b}_" + o.ad);
                menu.Geri();
            }
        }

        // ---- C / D: giris sinematigi ve oyun ici
        foreach (string sahne in new[] { "KarantinaSokagi", "SampleScene" })
        {
            Time.timeScale = 1f;
            GameManager.YeniOyunHazirla();
            // YeniOyunHazirla giris sinematigini yeniden acar: kendi kartlarimiz olculecek, sahnedeki oynamasin
            typeof(GirisSahnesi).GetField("oynandi", SO)?.SetValue(null, true);
            SceneManager.LoadScene(sahne);
            for (int i = 0; i < 3000 && (GameManager.Instance == null || SceneManager.GetActiveScene().name != sahne); i++) yield return 1;
            yield return 40;
            var gm = GameManager.Instance;
            if (gm == null) { Kontrol(false, sahne + " yuklenmedi"); continue; }
            gm.StopAllCoroutines();
            Time.timeScale = 0f;
            bool karantina = sahne == "KarantinaSokagi";
            TMP_FontAsset font = gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
            foreach (var o in Oranlar)
            {
                Boyut(o.w, o.h); yield return 2;
                bool cek = o.ad == "16x9" || o.ad == "5x4";
                // plandaki her yazi + boss ad karti (rutbe 6, ORTA, kuralsiz)
                KabusAc(); Mod(1, 0);
                var e = GirisYazilari(gm, font, sahne + "_" + o.ad, cek);
                while (e.MoveNext()) yield return e.Current;
                // operator karti: 8 rutbe (Sehir'de yalniz en uzun ad)
                for (int b = karantina ? 0 : 6; b < (karantina ? Rutbe.Basamaklar.Length : 7); b++)
                {
                    Rutbe_(b); Mod(1, 0);
                    e = Kartlar(gm, font, $"{sahne}_r{b}_{o.ad}", cek && b == 6, true, false);
                    while (e.MoveNext()) yield return e.Current;
                }
                // tehdit karti + mod cipleri: 4 zorluk x (kuralsiz / butun kurallar)
                KabusAc();
                for (int s = 0; s < 4; s++)
                    foreach (int k in new[] { 0, 15 })
                    {
                        if (!karantina && !(s == 3 && k == 15)) continue;
                        Mod(s, k);
                        e = Kartlar(gm, font, $"{sahne}_z{s}_k{k}_{o.ad}", cek && s == 3 && k == 15, false, true);
                        while (e.MoveNext()) yield return e.Current;
                    }
                Mod(1, 0);
            }
            if (!karantina) continue;

            // ---- D: oyun sonu paneli + duraklatma / ayarlar
            foreach (var o in Oranlar)
            {
                Boyut(o.w, o.h); yield return 2;
                bool hepsi = o.ad == "5x4";
                for (int b = hepsi ? 1 : 6; b < (hepsi ? Rutbe.Basamaklar.Length : 7); b++)
                    foreach (bool kazandi in new[] { true, false })
                    {
                        var e = Bitis(gm, kazandi, b, $"bitis_{(kazandi ? "zafer" : "kayip")}_r{b}_{o.ad}", b == 6 && (o.ad == "16x9" || o.ad == "5x4"));
                        while (e.MoveNext()) yield return e.Current;
                    }
                Cagir(gm, "PauseGame"); yield return 3; Olc("duraklat_" + o.ad); if (o.ad == "5x4") Cek("D_duraklat_" + o.ad);
                gm.Settings(); yield return 3; Olc("oyun_ayar_" + o.ad); if (o.ad == "5x4") Cek("D_ayar_" + o.ad);
                gm.CloseSettings(); gm.ResumePanel(); Time.timeScale = 0f; yield return 2;
                Olc("hud_" + o.ad);
            }
        }
        Time.timeScale = 1f;
    }

    // acilisin sonundaki oyun adi: iki dilde ayni, ekrana sigiyor
    static void AdKontrol(string oran)
    {
        var etkin = typeof(AcilisGirisi).GetField("etkin", SO)?.GetValue(null);
        if (etkin == null) { Kontrol(false, "acilis yok"); return; }
        var k1 = Al<TextMeshProUGUI>(etkin, "kelime1");
        var k2 = Al<TextMeshProUGUI>(etkin, "kelime2");
        Kontrol(k1.text == "PROTECT THE" && k2.text == "ZONE.", $"oyunun adi cevrilmedi ({oran}): '{k1.text} {k2.text}'");
        var kok = (RectTransform)Al<Canvas>(etkin, "tuval").transform;
        float x0 = float.MaxValue, x1 = float.MinValue;
        foreach (var k in new[] { k1, k2 })
        {
            if (!TasmaOlcer.HarfAlani(k, out Rect r)) continue;
            Vector3 a = kok.InverseTransformPoint(k.transform.TransformPoint(new Vector3(r.xMin, r.yMin)));
            Vector3 b = kok.InverseTransformPoint(k.transform.TransformPoint(new Vector3(r.xMax, r.yMax)));
            x0 = Mathf.Min(x0, a.x); x1 = Mathf.Max(x1, b.x);
        }
        float yarim = kok.rect.width * 0.5f, pay = Mathf.Min(x0 + yarim, yarim - x1);
        Kontrol(pay >= 40f, $"oyun adi ekrana sigiyor ({oran}): tuval {kok.rect.width:F0}, ad {x1 - x0:F0} (yazi {k1.fontSize:F0} pt), kenar payi {pay:F0}");
    }

    // nasil oynanir'in ikinci sayfasi
    static void SonrakiSayfa(GameObject panel)
    {
        if (panel == null) return;
        foreach (var b in panel.GetComponentsInChildren<Button>(false))
        {
            string n = b.name.ToLowerInvariant();
            if (n.Contains("sonraki") || n.Contains("sayfa") || n.Contains("ileri")) { b.onClick.Invoke(); return; }
        }
        L("BULGU nasil oynanir sayfa dugmesi yok");
    }

    static GirisPlani.Yazi[] Gorunen(GirisPlani plan, float zaman)
    {
        GirisPlani.Yazi gorev = null, damga = null, vurgu = null;
        foreach (var y in plan.yazilar)
        {
            if (zaman < y.bas || zaman > y.son) continue;
            if (y.tur == GirisPlani.YaziTuru.Damga) damga = y;
            else if (y.tur == GirisPlani.YaziTuru.Vurgu) vurgu = y;
            else gorev = y;
        }
        return new[] { gorev, damga, vurgu };
    }

    // GirisSahnesi.ArayuzGuncelle'nin yazi kismi
    static void ArayuzSur(GirisArayuzu ar, GirisPlani plan, float zaman)
    {
        ar.Serit(1f);
        ar.Karart(0f, 0f, plan.kesmeFlasi);
        var g = Gorunen(plan, zaman);
        ar.Gorev(g[0]?.ust, g[0]?.alt, g[0]?.aciklama, g[0] != null ? zaman - g[0].bas : -1f, g[0] != null ? g[0].son - g[0].bas : 1f);
        ar.Damga(g[1]?.ust, g[1]?.alt, "04:12", g[1] != null ? zaman - g[1].bas : -1f, g[1] != null ? g[1].son - g[1].bas : 1f);
        ar.Vurgu(g[2]?.ust, g[2] != null ? zaman - g[2].bas : -1f, g[2] != null ? g[2].son - g[2].bas : 1f);
        ar.Baslik("", "", 0f, 0f, 0f, 1f);
        ar.Atla(0.8f);
    }

    static IEnumerator GirisYazilari(GameManager gm, TMP_FontAsset font, string etiket, bool cek)
    {
        var plan = GirisPlani.Al(gm);
        var ar = new GirisArayuzu(font, plan.baslikAlti);
        var kk = new GirisKartlari(ar.tuval.transform, font, plan, ar.SeritKesri, ar.KartKok, gm);
        Bagla();
        // her yazinin %60'i: o ana kadar 0.1 sn adimlarla surulur (harf animasyonlari ilerlesin)
        float t = 0f;
        for (int i = 0; i < plan.yazilar.Length; i++)
        {
            var y = plan.yazilar[i];
            float hedef = y.bas + (y.son - y.bas) * 0.6f;
            if (hedef < t) { t = y.bas; }
            for (; t <= hedef; t += 0.1f) { ArayuzSur(ar, plan, t); kk.Guncelle(t, true, false, 0f, 1f); }
            yield return 1;
            Olc($"giris_yazi{i}_{etiket}");
            if (cek) Cek($"C_yazi{i}_{etiket}");
        }
        // baslik karti
        for (float tb = 0f; tb <= 2.8f; tb += 0.1f)
        {
            ar.Gorev(null, null, null, -1f, 1f); ar.Damga(null, null, "", -1f, 1f); ar.Vurgu(null, -1f, 1f);
            float a = Mathf.Clamp01((tb - 0.15f) / 0.4f), alt = Mathf.Clamp01((tb - 1.0f) / 0.5f), cizgi = Mathf.SmoothStep(0f, 1f, (tb - 0.45f) / 0.8f);
            ar.Baslik("PROTECT THE ZONE", plan.baslikAlti, a, alt, cizgi, Mathf.Lerp(1.07f, 1f, Mathf.SmoothStep(0f, 1f, tb / 2.6f)));
            kk.Guncelle(plan.kesAni + tb, false, true, tb, 1f);
        }
        yield return 1;
        Olc("giris_baslik_" + etiket);
        if (cek) Cek("C_baslik_" + etiket);
        ar.Baslik("", "", 0f, 0f, 0f, 1f);
        // boss ad karti
        for (float bt = 0f; bt <= 1.6f; bt += 0.1f)
            ar.DevAd(Dil.T("BÜYÜK TEHDİT"), Dil.T("CELLAT"), Dil.T("KARANTİNANIN İNFAZCISI"), bt, 3.2f);
        yield return 1;
        Olc("boss_ad_" + etiket);
        if (cek) Cek("C_boss_" + etiket);
        ar.Yok();
        yield return 1;
    }

    // operator / tehdit karti + baslik altindaki mod cipleri
    static IEnumerator Kartlar(GameManager gm, TMP_FontAsset font, string etiket, bool cek, bool op, bool tehdit)
    {
        var plan = GirisPlani.Al(gm);
        var ar = new GirisArayuzu(font, plan.baslikAlti);
        var kk = new GirisKartlari(ar.tuval.transform, font, plan, ar.SeritKesri, ar.KartKok, gm);
        Bagla();
        ar.Serit(1f);
        ar.Karart(0f, 0f, plan.kesmeFlasi);
        float opBas = Al<float>(kk, "opBas"), opSon = Al<float>(kk, "opSon"), thBas = Al<float>(kk, "thBas"), thSon = Al<float>(kk, "thSon");
        if (op)
        {
            float t = (opBas + opSon) * 0.5f;
            for (float s = t - 1.2f; s <= t; s += 0.1f) kk.Guncelle(s, true, false, 0f, 1f);
            yield return 1;
            Olc("op_" + etiket);
            if (cek) Cek("C_op_" + etiket);
        }
        if (tehdit)
        {
            float t = Mathf.Min(thBas + 1.9f, thSon - 0.5f);
            for (float s = t - 1.2f; s <= t; s += 0.1f) kk.Guncelle(s, true, false, 0f, 1f);
            yield return 1;
            Olc("tehdit_" + etiket);
            if (cek) Cek("C_tehdit_" + etiket);
            for (float tb = 0f; tb <= 2.6f; tb += 0.1f)
            {
                ar.Baslik("PROTECT THE ZONE", plan.baslikAlti, 1f, 1f, 1f, 1f);
                kk.Guncelle(plan.kesAni + tb, false, true, tb, 1f);
            }
            yield return 1;
            Olc("cip_" + etiket);
            if (cek) Cek("C_cip_" + etiket);
        }
        ar.Yok();
        yield return 1;
    }

    // oyun sonu paneli: rutbe b'ye terfi + en uzun ek duyuru (kabus acildi, nisanlar, yildiz), yanki / kafa avi satiri
    static IEnumerator Bitis(GameManager gm, bool kazandi, int b, string etiket, bool cek)
    {
        Rutbe_(b);
        YankiProtokolu.KosuYanki = 14; YankiProtokolu.KosuIsabet = 238; YankiProtokolu.KosuOldurme = 61; YankiProtokolu.KosuRezonans = 754f;
        KafaAvi.KosuIade = 37;
        string rutbe = Dil.F("YENİ RÜTBE: {0}", Rutbe.Ad(b));
        string ek;
        if (kazandi)
        {
            ek = Dil.T("YENİ ZORLUK AÇILDI: KÂBUS") + "   ·   " + rutbe + "   ·   "
                 + Dil.F("NİŞAN: {0}", string.Join(", ", Zorluk.Kurallar.Select(k => Dil.T(k.nisan))));
            var h = DalgaHedefleri.Aktif;
            string yildiz = h != null ? h.BitisSatiri() : null;
            if (yildiz != null) ek += "   ·   " + yildiz;
        }
        else ek = rutbe;
        Mod(3, 15);
        if (!BitisPaneli.Goster(gm, kazandi, kazandi ? 5 : 3, 5, 1234, 3725, 48, Dil.T(kazandi ? "EN İYİ SÜRE" : "EN İYİ DALGA"),
                                kazandi ? "1:02:05" : Dil.F("{0}. DALGA", 5), true, kazandi ? 82 : -1, ek))
        { Kontrol(false, "oyun sonu paneli kurulamadi"); yield break; }
        Bagla();
        // panel gercek zamanla dolar (sayilar, baslik harfleri)
        float bas = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - bas < 3.2f) yield return 1;
        Olc(etiket);
        if (cek) Cek("D_" + etiket);
        var p = GameObject.Find("BitisPaneli");
        if (p != null) Object.Destroy(p);
        Mod(1, 0);
        yield return 2;
    }
}
