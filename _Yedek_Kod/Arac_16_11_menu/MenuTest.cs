using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 16.11 gece menu turu. Ana menu (rutbe, son oyun, SICIL dugmesi), bolum sec (4 zorluk, kabus kilidi,
// onerilen, olcum cubuklari, ek kurallar), sicil paneli; sonra Karantina'ya KABUS + YALNIZ + KITLIK ile girip sayilari olcer, zaferi
// tetikleyip panelde YENI RUTBE / NISAN satirini okur. -mtOut <klasor>. PlayerPrefs'e YAZAR (rekor, zorluk, nisan) -> geri al.
public static class MenuTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static AnaMenu menu;
    static GameManager gm;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";
    static int zaferKare;
    static bool girisBitti;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);
    static object SF(Type t, string ad) => t.GetField(ad, S).GetValue(null);
    static void M(object o, string ad, params object[] p) => o.GetType().GetMethod(ad, O).Invoke(o, p);
    static string Metin(Transform t, string yol) { var y = t != null ? t.Find(yol) : null; var tm = y != null ? y.GetComponent<TMPro.TextMeshProUGUI>() : null; return tm != null ? tm.text : "(yok)"; }

    public static void Run()
    {
        cikti = Arg("-mtOut") ?? "E:/ptz_out/menu";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        // bilinen bir sicil: Karantina KOLAY 1 / ORTA 2 zafer, ZOR 4. dalga; Sehir KOLAY 1 zafer, ORTA 4. dalga; 1270 zombi
        foreach (var h in new[] { "KarantinaSokagi", "SampleScene" })
            foreach (var z in new[] { "Kolay", "Orta", "Zor", "Kabus" })
                foreach (var ne in new[] { "Zafer", "Sure", "Dalga" }) PlayerPrefs.DeleteKey("Rekor_" + h + "_" + ne + "_" + z);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Kolay", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Kolay", 802); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Dalga_Kolay", 5);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Orta", 2); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Orta", 741); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Dalga_Orta", 5);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Dalga_Zor", 4);
        PlayerPrefs.SetInt("Rekor_SampleScene_Zafer_Kolay", 1); PlayerPrefs.SetInt("Rekor_SampleScene_Sure_Kolay", 955); PlayerPrefs.SetInt("Rekor_SampleScene_Dalga_Kolay", 6);
        PlayerPrefs.SetInt("Rekor_SampleScene_Dalga_Orta", 4);
        PlayerPrefs.SetInt("Toplam_Oldurme", 1270); PlayerPrefs.SetInt("Toplam_Zafer", 4);
        PlayerPrefs.DeleteKey("Toplam_Sure"); PlayerPrefs.DeleteKey("Rekor_Seri");
        foreach (var k in new[] { "Yalniz", "Kitlik", "Cevik", "CamJenerator" }) PlayerPrefs.DeleteKey("Nisan_" + k);
        PlayerPrefs.SetInt("Zorluk", 1); PlayerPrefs.SetInt("ZorlukKurallar", 0);
        PlayerPrefs.SetString("SonHarita", "KarantinaSokagi"); PlayerPrefs.SetInt("SonZorluk", 1); PlayerPrefs.SetInt("SonKurallar", 0);
        PlayerPrefs.SetInt("SehirKartiGoruldu", 1); PlayerPrefs.SetInt("Bolum2Duyuruldu", 1); PlayerPrefs.SetInt("RekorSurumu", 2);
        PlayerPrefs.Save();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", S).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; }
            Adimlar();
            if (kare > 20000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;
    static void Sonraki() { adim++; adimBas = kare; }

    static Camera menuKam;
    static Camera MenuKamerasi()
    {
        if (menuKam != null) return menuKam;
        var go = new GameObject("MenuTestKamera");
        go.transform.position = new Vector3(0f, 0f, -10f);
        menuKam = go.AddComponent<Camera>();
        menuKam.clearFlags = CameraClearFlags.SolidColor;
        menuKam.backgroundColor = Color.black;
        menuKam.cullingMask = -1;
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = menuKam;
            cv.planeDistance = 5f;
        }
        return menuKam;
    }

    static void KatmanlariKameraya()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
    }

    static Transform Harita => menu != null && menu.haritaPanel != null ? menu.haritaPanel.transform : null;

    static string Dilimler()
    {
        var d = F(menu, "dilimler") as UnityEngine.UI.Image[][];
        if (d == null) return "(yok)";
        return string.Join(" ", d.Select(x => x.Count(i => i != null && i.color.a > 0.5f)));
    }

    static void ZorlukSec(Zorluk.Seviye s) => M(menu, "ZorlukSec", s);

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 20) { AcilisGirisi.Atla(); menu = Object.FindObjectOfType<AnaMenu>(); }
                if (G == 40)
                {
                    MenuKamerasi();
                    Transform ana = menu.anaPanel.transform;
                    L($"ana panel: Sicil dugmesi {ana.Find("Sicil") != null} (true), Cikis y {((RectTransform)ana.Find("Cikis")).anchoredPosition.y} (-876)");
                    L($"rutbe: '{Metin(ana, "Rutbe/Ad")}' | '{Metin(ana, "Rutbe/Ilerleme")}' (tecrube {Rutbe.Tecrube}, beklenen 1270+100+500+100=1970 NOBETCI, sonraki 2000)");
                    L($"son oyun cipi: '{Metin(ana, "HizliBasla/Yazi")}' ; toplam satiri '{menu.enIyiYazi.text}'");
                    etiket = "ana_menu"; Cek(MenuKamerasi());
                }
                if (G == 60) menu.Oyna();
                if (G == 80)
                {
                    var kokler = F(menu, "zorlukKokleri") as RectTransform[];
                    var kilit = F(menu, "kabusKilidi") as GameObject;
                    var oner = F(menu, "onerilenCipi") as RectTransform;
                    L($"bolum sec: {kokler?.Length} zorluk dugmesi (4), kabus kilidi {kilit?.activeSelf} (true), onerilen {oner?.parent?.name} (Zorluk_2 = ZOR), secili {Zorluk.Secili}");
                    L($"aciklama: '{Metin(Harita, "ZorlukAciklama")}' | dilimler {Dilimler()} (ORTA: 3 3 3 3 3 3)");
                    L($"Govde {((RectTransform)Harita.Find("Govde")).sizeDelta}, Geri {((RectTransform)Harita.Find("Geri")).anchoredPosition}");
                    etiket = "bolum_orta"; Cek(MenuKamerasi());
                }
                if (G == 90) ZorlukSec(Zorluk.Seviye.Kolay);
                if (G == 100) { L($"KOLAY secildi: {Zorluk.Secili}, dilimler {Dilimler()}, rozet '{Metin(Harita, "Kart_Karantina/Resim/Rekor/Yazi")}'"); etiket = "bolum_kolay"; Cek(MenuKamerasi()); }
                if (G == 110) ZorlukSec(Zorluk.Seviye.Zor);
                if (G == 120) { L($"ZOR secildi: {Zorluk.Secili}, dilimler {Dilimler()}, rozet '{Metin(Harita, "Kart_Karantina/Resim/Rekor/Yazi")}'"); etiket = "bolum_zor"; Cek(MenuKamerasi()); }
                if (G == 130) ZorlukSec(Zorluk.Seviye.Kabus);
                if (G == 135) { L($"kilitli KABUS tiklandi: secili {Zorluk.Secili} (Zor), aciklama '{Metin(Harita, "ZorlukAciklama")}'"); etiket = "bolum_kabus_kilitli"; Cek(MenuKamerasi()); }
                if (G == 150)
                {
                    PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Zor", 1203);
                    menu.ZorlukYenile();
                    ZorlukSec(Zorluk.Seviye.Kabus);
                }
                if (G == 165)
                {
                    var kilit = F(menu, "kabusKilidi") as GameObject;
                    var oner = F(menu, "onerilenCipi") as RectTransform;
                    L($"ZOR zaferi verildi: KabusAcik {Zorluk.KabusAcik}, secili {Zorluk.Secili} (Kabus), kilit {kilit?.activeSelf} (false), onerilen {oner?.parent?.name} (Zorluk_3)");
                    L($"dilimler {Dilimler()} ; aciklama '{Metin(Harita, "ZorlukAciklama")}'");
                    etiket = "bolum_kabus"; Cek(MenuKamerasi());
                }
                if (G == 175) { M(menu, "KuralDegistir", Zorluk.Kural.Yalniz); M(menu, "KuralDegistir", Zorluk.Kural.Kitlik); }
                if (G == 185)
                {
                    var z = Zorluk.Simdiki;
                    L($"YALNIZ + KITLIK: kurallar {Zorluk.SeciliKurallar}, etiket '{Zorluk.Etiket}', yankiKapali {z.yankiKapali}, yanki {z.yanki}, kutuMermi {z.kutuMermi:F3} (0.49), kutuAraligi {z.kutuAraligi:F3} (1.89), kit {z.kitAraligi:F2} (2.1), baslangicMermi {z.baslangicMermi:F2} (0.49), bomba {z.baslangicBomba} (-2), hiz {z.hiz} (1.14), hasar {z.hasar} (1.5), mola {z.dalgaArasi}");
                    var o = Zorluk.Olc(z);
                    L($"olcum: suru {o.suru} guc {o.guc} boss {o.boss} kaynak {o.kaynak} yanki {o.yanki} mola {o.mola} ; dilimler {Dilimler()} ; aciklama '{Metin(Harita, "ZorlukAciklama")}'");
                    etiket = "bolum_kabus_kurallar"; Cek(MenuKamerasi());
                }
                if (G == 195)
                {
                    var cip = Harita.Find("EkKurallar/Kural_Cevik");
                    var ip = cip != null ? cip.GetComponent<MenuIpucu>() : null;
                    if (ip != null) ip.girdi();
                    L($"cip ipucu: '{Metin(Harita, "ZorlukAciklama")}'");
                }
                if (G == 200) { etiket = "bolum_ipucu"; Cek(MenuKamerasi()); var ip = Harita.Find("EkKurallar/Kural_Cevik")?.GetComponent<MenuIpucu>(); if (ip != null) ip.cikti(); }
                if (G == 210) menu.Geri();
                if (G == 220) { L($"ana panele donus: rutbe '{Metin(menu.anaPanel.transform, "Rutbe/Ad")}' tecrube {Rutbe.Tecrube} (1970+500=2470 AVCI)"); etiket = "ana_menu_zor_zaferli"; Cek(MenuKamerasi()); }
                if (G == 230) menu.Sicil();
                if (G == 245)
                {
                    var sp = GameObject.Find("SicilPanel");
                    var ana = F(menu, "sicilAna") as TMPro.TextMeshProUGUI[,];
                    var alt = F(menu, "sicilAlt") as TMPro.TextMeshProUGUI[,];
                    var top = F(menu, "sicilToplam") as TMPro.TextMeshProUGUI[];
                    string hucre = "";
                    if (ana != null) for (int h = 0; h < 2; h++) for (int z = 0; z < 4; z++) hucre += $"[{h},{z}] '{ana[h, z].text}' / '{alt[h, z].text}'  ";
                    L($"sicil paneli acik {sp != null && sp.activeSelf}; hucreler: {hucre}");
                    L($"toplamlar: {string.Join(" | ", top.Select(t => t.text))} ; rutbe '{(F(menu, "sicilRutbe") as TMPro.TextMeshProUGUI)?.text}' '{(F(menu, "sicilRutbeIlerleme") as TMPro.TextMeshProUGUI)?.text}'");
                    etiket = "sicil"; Cek(MenuKamerasi());
                }
                if (G == 255) menu.Geri();
                if (G == 265)
                {
                    menu.HaritaSec("KarantinaSokagi");
                    L($"Karantina secildi (KABUS + YALNIZ + KITLIK): SonHarita {PlayerPrefs.GetString("SonHarita")}, SonZorluk {PlayerPrefs.GetInt("SonZorluk")} (3), SonKurallar {PlayerPrefs.GetInt("SonKurallar")} (3)");
                    Sonraki();
                }
                break;
            case 1:
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != "KarantinaSokagi") { if (G > 9000) { L("Karantina yuklenmedi?"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                // menüden gelince giriş sinematiği oynar (LoadStage sonunda): bitmesini bekle, 1 sn sonra atlamayı dene
                if (!girisBitti)
                {
                    if (G == 30 && GirisSahnesi.Oynuyor && GirisSahnesi.Aktif != null) { M(GirisSahnesi.Aktif, "Sonlandir"); L("giris sinematigi atlandi (Sonlandir)"); }
                    if (GirisSahnesi.Oynuyor || Convert.ToInt32(F(gm, "enemyNumber")) == 0) { if (G % 300 == 0) L($"giris oynuyor {GirisSahnesi.Oynuyor}, bekleniyor"); if (G > 3000) { L("giris bitmedi?"); Bitir(); } return; }
                    girisBitti = true; adimBas = kare;
                    L("giris bitti, dalga yuklendi");
                    return;
                }
                if (G == 45)
                {
                    KatmanlariKameraya();
                    var z = Zorluk.Simdiki;
                    var st = gm.Stages[0];
                    float dogum = Convert.ToSingle(F(gm, "enemyOutTime"));
                    L($"Karantina: zorluk {Zorluk.Secili} kurallar {Zorluk.SeciliKurallar}; dalga 1 dogum araligi {dogum:F2} (dosya {st.spawnInterval} x {gm.dogumAralikCarpani} x {z.dogumAraligi:F3}), mermi kutusu {gm.AmmoBox.spawnInterval:F1} (dosya {st.ammoBoxInterval} x {z.kutuAraligi:F2}), kit {gm.HealthBox.HealtBoxTime} (dosya {st.healBoxInterval} x {z.kitAraligi:F2}), bomba kutusu {gm.GranateBoxSpawner.GranatetBoxTime}");
                    L($"baslangic: bomba {Kaynaklar.Al(Kaynaklar.Bomba)} (2-1-1 -> 0), kit {Kaynaklar.Al(Kaynaklar.Saglik)}; mola max(6, {z.dalgaArasi}) ; rutbeBasi {SF(typeof(GameManager), "rutbeBasi")} (3 = AVCI)");
                    var plan = GirisPlani.Al(gm);
                    var yazilar = plan != null ? plan.yazilar : null;
                    L($"giris damgasi: '{(yazilar != null && yazilar.Length > 1 ? yazilar[1].alt : "(yok)")}'");
                    var seb = ElektrikSebekesi.Aktif;
                    L($"sebeke {seb?.AcikSayisi}/{seb?.Toplam}, egri {z.sebekeEgrisi}");
                }
                if (G == 200)
                {
                    var yp = F(gm, "yanki") as YankiProtokolu;
                    L($"6.6 sn sonra: yanki kayit suruyor {yp?.KayitSuruyor} (false), yanki sayisi {yp?.YankiSayisi} (0), kalan dusman {gm.KalanDusman}");
                    // yarı hasar: şebeke eğrisi (kâbus 1.5): lambaların ~%35'i
                    var seb = ElektrikSebekesi.Aktif;
                    // Hasar bütün çubuğun payı: iki jeneratörde 0.25 -> KendiCan 0.5
                    foreach (var sn in Object.FindObjectsOfType<SavunmaNoktasi>()) sn.HasarEkle(0.25f);
                }
                if (G == 320)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    L($"jeneratorler %50: sebeke {seb?.AcikSayisi}/{seb?.Toplam} (egri 1.5 -> ~%35 = {Mathf.CeilToInt((seb?.Toplam ?? 0) * Mathf.Pow(0.5f, 1.5f))})");
                    etiket = "karantina_yari_hasar"; Cek(gm.benimCam);
                    // zafer: son dalga + WinGame; 200 zombi daha "indirilmis" olsun ki kabus zaferiyle (900) GAZI'ye (3500) cikilsin
                    PlayerPrefs.SetInt("Toplam_Oldurme", 1470);
                    gm.GetType().GetField("currentStageIndex", O).SetValue(gm, gm.Stages.Length - 1);
                    M(gm, "WinGame");
                    zaferKare = kare;
                    L("WinGame cagrildi");
                }
                if (zaferKare > 0 && kare == zaferKare + 30)
                {
                    L($"zafer: Zafer_Kabus {PlayerPrefs.GetInt("Rekor_KarantinaSokagi_Zafer_Kabus")} (1), Nisan_Yalniz {PlayerPrefs.GetInt("Nisan_Yalniz")} (1), Nisan_Kitlik {PlayerPrefs.GetInt("Nisan_Kitlik")} (1), Nisan_Cevik {PlayerPrefs.GetInt("Nisan_Cevik")} (0), Toplam_Sure {PlayerPrefs.GetInt("Toplam_Sure")} (>0), Toplam_Zafer {PlayerPrefs.GetInt("Toplam_Zafer")} (5), tecrube {Rutbe.Tecrube} (2470+900=3370 AVCI, GAZI 3500'de)");
                }
                if (zaferKare > 0 && kare > zaferKare + 30 && kare % 30 == 0)
                {
                    var bp = Object.FindObjectOfType<BitisPaneli>();
                    if (bp != null)
                    {
                        var alt = F(bp, "altBilgi") as TMPro.TextMeshProUGUI;
                        L($"bitis paneli (k+{kare - zaferKare}): alt '{alt?.text}' (YENI RUTBE: GAZI + NISAN: YALNIZ KURT, SON KURSUN beklenir)");
                        etiket = "zafer_paneli_a"; Cek(gm.benimCam);
                        zaferKare = -kare;
                    }
                    // 23.11: zafer sahnesi gercek zamanla (4.85 sn unscaled) surer, batch'te kareler hizli akinca 900 kare yetmiyordu
                    else if (kare > zaferKare + 6000) { L("bitis paneli gelmedi?"); Bitir(); }
                }
                if (zaferKare < 0 && kare == -zaferKare + 90)
                {
                    etiket = "zafer_paneli_b"; Cek(gm.benimCam);
                    L("BITTI hata=" + hata);
                    Bitir();
                }
                break;
        }
    }

    static void Cek(Camera c)
    {
        if (c == null) { L("kamera yok, kare atlandi: " + etiket); return; }
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(92));
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
