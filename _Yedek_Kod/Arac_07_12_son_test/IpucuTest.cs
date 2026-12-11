using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali) 07.12 Fable E1: alt ortadaki ipucu kutusu uzun metinde iki satira kayar, sagdaki silah paneline
// binmez. Karantina'da HUD'u 4 ekran oraninda (16:9, 21:9, 16:10, 5:4) kameraya cizer; oyundaki butun IpucuGoster / Bildir metinlerini
// (aktif dilde: -dil tr / -dil en) GeriBildirimHUD.IpucuYaz ile yerlestirip olcer: kutunun sag kenari silah panelinin solunda, sol kaynak
// sutunuyla kesisme yok, tek satira sigan kutu 46 px (degismedi). Her oranda fener ipucunun karesi. -ipOut <klasor>
public static class IpucuTest
{
    static string cikti;
    static int kare, hata, tamam, asama, asamaBas, altAsama;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static RenderTexture hedefRt;
    static int rw, rh;
    static readonly (int w, int h, string ad)[] Oranlar = { (1920, 1080, "16x9"), (2560, 1080, "21x9"), (1920, 1200, "16x10"), (1280, 1024, "5x4") };

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (ok) tamam++; else hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-ipOut") ?? "E:/ptz_out/ipucu";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + (st ?? "").Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static int A => kare - asamaBas;
    static GeriBildirimHUD Hud => (GeriBildirimHUD)typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; asamaBas = kare; return; }
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI asama " + asama); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L($"BITTI hata={hata} tamam={tamam}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
    }

    static void Boyut(int w, int h)
    {
        if (hedefRt != null && rw == w && rh == h) return;
        if (hedefRt != null) { cam.targetTexture = null; hedefRt.Release(); }
        hedefRt = new RenderTexture(w, h, 24);
        rw = w; rh = h;
        cam.targetTexture = hedefRt;
    }

    static void Cek(string etiket)
    {
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = hedefRt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L($"kare: {etiket} ({rw}x{rh})");
    }

    static Rect Dikdortgen(RectTransform rt, RectTransform kok)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = new Vector2(float.MinValue, float.MinValue);
        foreach (var w in c) { Vector2 l = kok.InverseTransformPoint(w); mn = Vector2.Min(mn, l); mx = Vector2.Max(mx, l); }
        return Rect.MinMaxRect(mn.x, mn.y, mx.x, mx.y);
    }

    // oyundaki ipucu / bildirim metinleri, koddaki gibi kurulur (Dil.T anahtarlari birebir)
    static List<(string ad, string metin)> Metinler()
    {
        string Tus(Tuslar.Eylem e) => Tuslar.Ad(e);
        string Onek(string tus) => string.IsNullOrEmpty(tus) ? "" : "<color=#FFAF1F><b>" + tus + "</b></color>    ";
        var l = new List<(string, string)>
        {
            ("BombaPisir", Onek(Dil.F("{0} BASILI", Tus(Tuslar.Eylem.Bomba))) + Dil.T("fitil yanıyor: geç bırakırsan bomba düşer düşmez, daha da geç bırakırsan HAVADA patlar (geniş alan)")),
            ("BombaKisa", Onek(Dil.T("SAĞ TIK")) + Dil.T("basılı tutup bırak: kısa, yüksek atış (ayak dibi, köşe arkası)")),
            ("bombaci", Onek(Dil.T("BOMBACI")) + Dil.T("pimi çekti: jeneratöre varmadan indir, bombası düştüğü yerde patlar")),
            ("Kamastirma", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.T("KAMAŞTIRMA · feneri yüzüne tuttuğun zombi sendeler, vuruşu kesilir  ·  pil harcar")),
            ("Fener2", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.T("EL FENERİ  ·  yakındaki zombinin yüzüne tut: gözü kamaşır  ·  gölge kadın ışıkta tam hasar alır")),
            ("Sebeke", Dil.F("JENERATÖR HASAR ALDIKÇA ŞEBEKE KESİLİYOR  ·  jeneratörün yanında <color=#FFAF1F><b>{0}</b></color> ile onar", Tus(Tuslar.Eylem.Etkilesim))),
            ("JeneratorDestek", Dil.F("JENERATÖRÜN DİBİNDE MERMİLERİN %{0} DAHA SERT VURUYOR, AKIM ZOMBİYİ SENDELETİR  ·  uzaklaşınca {1} sn daha sürer", 35, 3)),
            ("Onarim", Onek(Tus(Tuslar.Eylem.Etkilesim)) + Dil.T("basılı tut  ·  bırakırsan onarım yarıda kalır")),
            ("Patlayicilar", Dil.T("YOL BOYUNCA PATLAYICILAR VAR  ·  ZOMBİLER YANINDAN GEÇERKEN VUR  ·  YAN YANA OLANLAR ZİNCİRLEME PATLAR")),
            ("VarilFirsat", Dil.T("PATLAYICININ YANINDA ZOMBİ YIĞILDI  ·  ŞİMDİ VUR")),
            ("Kontroller", Dil.F("WASD hareket  ·  SHIFT koş  ·  1-4 silah  ·  5 balta  ·  {0} şarjör  ·  {1} bomba", Tus(Tuslar.Eylem.Sarjor), Tus(Tuslar.Eylem.Bomba))),
            ("Kontroller2", Dil.F("{0} kutu al  ·  {1} fener  ·  {2} silahı incele  ·  jeneratörün yanında {0} basılı tut: onar (kit harcar)", Tus(Tuslar.Eylem.Etkilesim), Tus(Tuslar.Eylem.Fener), Tus(Tuslar.Eylem.Incele))),
            ("AlarmSustur", Onek(Tus(Tuslar.Eylem.Alarm)) + Dil.F("SAVUNMA KRİTİK  ·  alarm sesini kapatmak için {0}", Tus(Tuslar.Eylem.Alarm))),
            ("KafaAvi", Dil.T("KAFA AVI: kafadan öldüren her atış mermi iade eder, gövdeye sıkma")),
            ("MagnumNisan", Onek(Dil.T("SAĞ TIK")) + Dil.T("NİŞAN AL   ·   TETİĞİ BASILI TUT: YELPAZE ATIŞ   ·   MERMİ DELİP GEÇER")),
            ("CiftNamlu", Onek(Dil.T("SAĞ TIK")) + Dil.T("ÇİFT NAMLU: iki fişek birden, iki kat saçma")),
            ("Incele", Onek(Tus(Tuslar.Eylem.Incele)) + Dil.T("SİLAHI İNCELE")),
            ("Zirh", Dil.T("POLİS ZOMBİ · çevik kuvvet yeleği gövde atışlarını yutuyor  ·  kafaya ya da kol / bacağa vur")),
            ("Golge2", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.T("GÖLGE ZOMBİ · karanlıkta mermi az işler  ·  feneri üstüne tut, ışıkta tam vurursun")),
            ("Golge", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.T("GÖLGE ZOMBİ · karanlıkta görünmez, ışıkta belirir  ·  fenerle ara")),
            // Bildir (sayacsiz) satirlari
            ("b_Ikmal", Onek(Dil.T("İKMAL")) + Dil.T("acil ikmal yolda  ·  mermi kutusu erken geliyor")),
            ("b_Ekran", Onek("F12") + Dil.F("EKRAN GÖRÜNTÜSÜ KAYDEDİLDİ  ·  {0}", Dil.T("oyunun kayıt klasörü > EkranGoruntuleri"))),
            ("b_PilBitti", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.F("fener pili bitti  ·  kapalıyken şarj oluyor  %{0}", 37)),
            ("b_PilBitti2", Onek(Tus(Tuslar.Eylem.Fener)) + Dil.T("FENER PİLİ BİTTİ  ·  kapalıyken şarj olur")),
            ("b_OnarimYarim", Onek(Dil.T("ONARIM")) + Dil.T("YARIDA KALDI") + "  ·  " + Dil.F("<color=#7FD99A>+%{0}</color> kaldı  ·  kit harcandı", 40)),
            ("b_PatlayiciIkmal", Onek("") + Dil.F("İKMAL  ·  {0} PATLAYICI YERİNE KONDU", 3)),
            ("b_Alarm", Onek(Tus(Tuslar.Eylem.Alarm)) + Dil.F("Alarm sesi kapalı  ·  tekrar açmak için {0}", Tus(Tuslar.Eylem.Alarm))),
            ("b_BaltaKirildi", Onek(Dil.T("BALTA")) + Dil.T("KIRILDI  ·  mermi kutuları azar azar onarır")),
            ("b_KosarkenSarjor", Onek(Tus(Tuslar.Eylem.Sarjor)) + Dil.T("koşarken şarjör değişmez  ·  shift'i bırak")),
        };
        return l;
    }

    // 09.12 Fable tus satiri kapisi: en cok 2 satir, iki satirda kisa / uzun >= 0.6, kutu <= 980, ciftler yalniz ayractan bolunur
    static void TusSatiriKapisi(string oran, string ad, TextMeshProUGUI yazi, RectTransform kokIpucu)
    {
        var ti = yazi.textInfo; int n = ti.lineCount;
        bool elle = yazi.text.Contains("\n");
        Kontrol(n <= 2, $"[{oran}] {ad} T1 satir {n} <= 2");
        Kontrol(kokIpucu.sizeDelta.x <= 980.5f, $"[{oran}] {ad} T3 kutu {kokIpucu.sizeDelta.x:F0} <= 980");
        if (n == 2)
        {
            float a = SatirGenisligi(ti, 0), b = SatirGenisligi(ti, 1);
            float o = Mathf.Min(a, b) / Mathf.Max(1f, Mathf.Max(a, b));
            Kontrol(o >= 0.6f, $"[{oran}] {ad} T2 kisa / uzun satir {o:F2} >= 0.6 ({a:F0} / {b:F0} px, {(elle ? "ayractan" : "kendiliginden")})");
        }
        Kontrol(n <= 1 || elle, $"[{oran}] {ad} T4 iki satira ayractan bolundu (tus + eylem cifti butun)");
    }

    static float SatirGenisligi(TMP_TextInfo ti, int s)
    {
        var li = ti.lineInfo[s];
        int a = li.firstVisibleCharacterIndex, b = li.lastVisibleCharacterIndex;
        if (a < 0 || b < a || b >= ti.characterCount) return 0f;
        return ti.characterInfo[b].topRight.x - ti.characterInfo[a].bottomLeft.x;
    }

    static void Olc(string oran)
    {
        var hud = Hud;
        var yazMetodu = typeof(GeriBildirimHUD).GetMethod("IpucuYaz", O);
        var kokIpucu = (RectTransform)typeof(GeriBildirimHUD).GetField("ipucuKok", O).GetValue(hud);
        var yazi = (TextMeshProUGUI)typeof(GeriBildirimHUD).GetField("ipucuYazi", O).GetValue(hud);
        var kok = (RectTransform)gm.EnemyCounter.canvas.rootCanvas.transform;
        var panel = kok.Find("Panel") as RectTransform;
        var sol = kok.Find("Hud") as RectTransform;
        Canvas.ForceUpdateCanvases();
        if (panel == null || sol == null) { Kontrol(false, $"[{oran}] Panel / Hud bulunamadi"); return; }
        Rect p = Dikdortgen(panel, kok);
        var ammo = kok.Find("Ammo") as RectTransform;
        float panelSol = ammo != null && ammo.gameObject.activeInHierarchy ? Mathf.Min(p.xMin, Dikdortgen(ammo, kok).xMin) : p.xMin;
        var solParcalar = sol.GetComponentsInChildren<Graphic>(false).Where(g => g.enabled && g.color.a > 0.05f).Select(g => (g.name, r: Dikdortgen(g.rectTransform, kok))).ToList();
        L($"[{oran}] tuval {kok.rect.width:F0}x{kok.rect.height:F0}; silah paneli sol kenar {panelSol:F0}; sol sutun parca {solParcalar.Count}");
        int sorun = 0, kayan = 0;
        var dengeliAlan = typeof(GeriBildirimHUD).GetField("dengeliYaz", O);
        foreach (var (ad, metin) in Metinler())
        {
            // 09.12: oyundaki gibi tus satiri (Kontroller) dengeli bolunur
            bool dengeli = ad.StartsWith("Kontroller");
            if (dengeliAlan != null) dengeliAlan.SetValue(hud, dengeli);
            yazMetodu.Invoke(hud, new object[] { metin });
            if (dengeliAlan != null) dengeliAlan.SetValue(hud, false);
            Canvas.ForceUpdateCanvases();
            yazi.ForceMeshUpdate();
            if (dengeli) TusSatiriKapisi(oran, ad, yazi, kokIpucu);
            Rect r = Dikdortgen(kokIpucu, kok);
            int satir = yazi.textInfo.lineCount;
            bool sag = r.xMax <= panelSol - 4f;
            var kesisen = solParcalar.Where(s => s.r.Overlaps(r)).Select(s => s.name).ToList();
            bool tek = kokIpucu.sizeDelta.y <= 46.5f;
            bool tekSatirTamam = !tek || satir <= 1;
            bool sigdi = yazi.preferredHeight <= kokIpucu.sizeDelta.y + 1f;
            if (!tek) kayan++;
            string ozet = $"[{oran}] {ad}: kutu {r.xMin:F0}..{r.xMax:F0} x {r.yMin:F0}..{r.yMax:F0} ({kokIpucu.sizeDelta.x:F0}x{kokIpucu.sizeDelta.y:F0}), satir {satir}";
            if (sag && kesisen.Count == 0 && tekSatirTamam && sigdi) { tamam++; L("TAMAM " + ozet); }
            else
            {
                sorun++;
                Kontrol(false, ozet + (sag ? "" : $" | SILAH PANELINE BINIYOR (sag {r.xMax:F0} >= {panelSol - 4f:F0})") + (kesisen.Count > 0 ? " | sol sutunla kesisiyor: " + string.Join(",", kesisen.Take(4)) : "") + (tekSatirTamam ? "" : " | tek satir kutusunda satir > 1") + (sigdi ? "" : $" | yazi kutuya sigmadi ({yazi.preferredHeight:F0})"));
            }
        }
        L($"[{oran}] ozet: metin {Metinler().Count}, iki+ satira kayan {kayan}, sorun {sorun}");
        // G1 K3: en uzun ipucunda bile yukari kacan destek cipi OnarimIstemi'nin altinda kalir (cip ust <= istem alt - 8)
        var istem = Bul("OnarimIstemi");
        if (istem == null) { L($"BILGI [{oran}] OnarimIstemi yok, K3 atlandi"); return; }
        float istemAlt = Dikdortgen(istem, kok).yMin + kok.rect.height * 0.5f;
        float enUzun = 46f;
        var dengeliK3 = typeof(GeriBildirimHUD).GetField("dengeliYaz", O);
        foreach (var (ad, metin) in Metinler())
        {
            if (dengeliK3 != null) dengeliK3.SetValue(hud, ad.StartsWith("Kontroller"));
            yazMetodu.Invoke(hud, new object[] { metin });
            if (dengeliK3 != null) dengeliK3.SetValue(hud, false);
            enUzun = Mathf.Max(enUzun, kokIpucu.sizeDelta.y);
        }
        float cipUst = CipHedefY(enUzun) + 34f;
        Kontrol(cipUst <= istemAlt - 8f, $"[{oran}] G1 K3 cip ust {cipUst:F0} <= onarim istemi alt {istemAlt:F0} - 8 (en uzun ipucu {enUzun:F0} px)");
    }

    // JeneratorDestegi.CipGuncelle'deki hedefin aynisi (ipucu kutusu yuksekligine gore)
    static float CipHedefY(float ipucuBoy) => Mathf.Max(186f, 128f + ipucuBoy + 10f);
    static RectTransform Bul(string ad)
    {
        var ust = GameObject.Find("GeriBildirimDuyuru");
        return ust != null ? ust.transform.Find(ad) as RectTransform : null;
    }
    static RectTransform Cip => Bul("JeneratorDestegi");
    static RectTransform IpucuKok => (RectTransform)typeof(GeriBildirimHUD).GetField("ipucuKok", O).GetValue(Hud);
    static float IpucuAlfa => ((CanvasGroup)typeof(GeriBildirimHUD).GetField("ipucuGrup", O).GetValue(Hud)).alpha;
    static float CipBeklenen => IpucuAlfa > 0.01f ? CipHedefY(IpucuKok.sizeDelta.y) : 186f;
    static bool CipOturdu => Cip == null || Mathf.Abs(Cip.anchoredPosition.y - CipBeklenen) < 0.5f;

    // G1 K1 / K2 canli: ipucu ekrandayken gercek cip, gercek ipucu kutusunun en az 8 px ustunde; tek satirda / ipucu yokken tam 186
    static void CipCanli(string yer)
    {
        var c = Cip;
        if (c == null) { L($"BILGI [{yer}] destek cipi yok (JeneratorDestegi sahnede degil), K1 / K2 atlandi"); return; }
        var kok = (RectTransform)c.parent;
        Canvas.ForceUpdateCanvases();
        float y = c.anchoredPosition.y;
        if (IpucuAlfa > 0.01f)
        {
            float boy = IpucuKok.sizeDelta.y;
            float ipucuUst = Dikdortgen(IpucuKok, kok).yMax, cipAlt = Dikdortgen(c, kok).yMin;
            Kontrol(cipAlt >= ipucuUst + 8f - 0.5f, $"[{yer}] G1 K1 cip alt {cipAlt:F0} >= ipucu ust {ipucuUst:F0} + 8 (ipucu {boy:F0} px, cip y {y:F0})");
            if (boy <= 46.5f) Kontrol(Mathf.Abs(y - 186f) < 0.5f, $"[{yer}] G1 K2 tek satirda cip y {y:F1} = 186");
        }
        else Kontrol(Mathf.Abs(y - 186f) < 0.5f, $"[{yer}] G1 K2 ipucu yokken cip y {y:F1} = 186");
    }

    // 07.12 Fable E2: Yanki anlatim karti gorunurken (grup.alpha > 0.01) YILDIZ HEDEFLERI paneli gizli, kart kapaninca geri gelir
    static YankiAnlatimi ya;
    static int kapanis = -1, karttanOnce = -1;
    static bool kartBakildi, destekAdimi;
    static float HedefAlfa()
    {
        var dh = DalgaHedefleri.Aktif;
        var g = dh != null ? (CanvasGroup)typeof(DalgaHedefleri).GetField("grup", O).GetValue(dh) : null;
        return g != null ? g.alpha : -1f;
    }
    static void E2()
    {
        if (A == 1)
        {
            Boyut(1920, 1080);
            ya = gm.GetComponent<YankiAnlatimi>();
            if (DalgaHedefleri.Aktif == null || ya == null) { L($"BILGI E2 atlandi: hedefler={DalgaHedefleri.Aktif != null} yankiAnlatimi={ya != null}"); asama = 3; asamaBas = kare; return; }
            DalgaHedefleri.Aktif.DalgaKur(0);
            // fener bildirimi (30 sn) kapatilir: K2 ipucu yokken cip 186
            typeof(GeriBildirimHUD).GetField("ipucuSure", O).SetValue(Hud, 0f);
            gercekBas = Time.realtimeSinceStartup;
            return;
        }
        // panel gercek zamanla (unscaled) belirir, batch kareleri gercek zamandan hizli; G2'den beri dalga basi GOREV karti (~8.5 sn) acikken de gizli: kart kapanana kadar bekle (en cok 25 gercek sn)
        if (karttanOnce < 0)
        {
            bool hazir = !GeriBildirimHUD.DuyuruKartiAcik && HedefAlfa() > 0.95f && CipOturdu;
            if (A < 31 || (!hazir && Time.realtimeSinceStartup - gercekBas < 25f)) return;
            Kontrol(HedefAlfa() > 0.95f, $"E2 kart oncesi hedef paneli gorunur: alfa {HedefAlfa():F2}, hedef {DalgaHedefleri.Aktif.Hedefler.Count}, gorev karti acik={GeriBildirimHUD.DuyuruKartiAcik} ({A}. kare, {Time.realtimeSinceStartup - gercekBas:F1} gercek sn)");
            CipCanli("E2 ipucu yok");
            YankiAnlatimi.Sifirla();
            PlayerPrefs.SetInt(YankiAnlatimi.Anahtar, 0);
            ya.DalgaBasladi(0, 0, false, 0f);
            karttanOnce = A;
            return;
        }
        if (!kartBakildi)
        {
            if (A - karttanOnce < 45 || (!(ya.KartGorunur && HedefAlfa() < 0.05f) && A - karttanOnce < 150)) return;
            bool kart = ya.KartGorunur;
            Kontrol(kart && HedefAlfa() < 0.05f, $"E2 kart gorunurken hedef paneli gizli: kart={kart} hedef alfa={HedefAlfa():F2} ({A - karttanOnce}. kare)");
            Cek($"e2_kart_acik_{Dil.Aktif}");
            kartBakildi = true;
            return;
        }
        if (kapanis < 0)
        {
            if (ya.KartGorunur && A < 900) return;
            kapanis = kare;
            return;
        }
        if (kare - kapanis < 30 || (HedefAlfa() <= 0.95f && kare - kapanis < 150)) return;
        Kontrol(!ya.KartGorunur && HedefAlfa() > 0.95f, $"E2 kart kapaninca hedef paneli geri geldi: kart={ya.KartGorunur} hedef alfa={HedefAlfa():F2} (kart {(kapanis - asamaBas - karttanOnce) / 30f:F1} sn acik kaldi)");
        Cek($"e2_kart_kapali_{Dil.Aktif}");
        asama = 3; asamaBas = kare; altAsama = 0;
    }

    // 07.12 Fable G2: GOREV karti (DuyuruKarti) acikken yildiz hedefleri paneli gizli (alfa < 0.05), kart kapaninca <= 0.5 gercek sn'de > 0.95.
    // Gercek gorev basligiyla 16:10 ve 5:4'te (EN'de baslik panele biniyordu) kare alinir.
    static float gercekBas, g2Kapanis;
    static int g2Durum;
    static readonly (int w, int h, string ad)[] G2Oranlar = { (1920, 1200, "16x10"), (1280, 1024, "5x4") };
    static void G2()
    {
        if (altAsama >= G2Oranlar.Length || DalgaHedefleri.Aktif == null) { Bitir(); return; }
        var o = G2Oranlar[altAsama];
        if (A == 1)
        {
            Boyut(o.w, o.h);
            if (DalgaHedefleri.Aktif.Hedefler.Count == 0) DalgaHedefleri.Aktif.DalgaKur(0);
            string baslik = Dil.T(string.IsNullOrEmpty(gm.gorevMetni) ? "JENERATÖRLERİ KORU" : gm.gorevMetni);
            Hud.Duyur(Dil.T("GÖREV"), baslik, Dil.T("Sürü yaklaşıyor - savunma hattını tut"), "", 3f);
            g2Durum = 0; gercekBas = Time.realtimeSinceStartup;
            L($"G2 [{o.ad}] gorev karti: {baslik}");
            return;
        }
        if (A < 2) return;
        float gecen = Time.realtimeSinceStartup - gercekBas;
        if (g2Durum == 0)
        {
            if (!(GeriBildirimHUD.DuyuruKartiAcik && HedefAlfa() < 0.05f) && gecen < 2.5f && A < 300) return;
            Kontrol(GeriBildirimHUD.DuyuruKartiAcik && HedefAlfa() < 0.05f, $"G2 [{o.ad}] K1 gorev karti acikken yildiz paneli gizli: kart={GeriBildirimHUD.DuyuruKartiAcik} alfa={HedefAlfa():F2}");
            Cek($"g2_gorev_karti_{Dil.Aktif}_{o.ad}");
            g2Durum = 1;
            return;
        }
        if (g2Durum == 1)
        {
            if (GeriBildirimHUD.DuyuruKartiAcik && gecen < 15f) return;
            g2Kapanis = Time.realtimeSinceStartup; g2Durum = 2;
            return;
        }
        float sonra = Time.realtimeSinceStartup - g2Kapanis;
        if (HedefAlfa() <= 0.95f && sonra < 2f) return;
        Kontrol(!GeriBildirimHUD.DuyuruKartiAcik && HedefAlfa() > 0.95f && sonra <= 0.5f, $"G2 [{o.ad}] K1 kart kapaninca panel geri geldi: alfa={HedefAlfa():F2}, {sonra:F2} gercek sn (<= 0.5)");
        Cek($"g2_kart_kapali_{Dil.Aktif}_{o.ad}");
        altAsama++; asamaBas = kare;
    }

    static void Adimlar()
    {
        if (GameManager.Instance == null) return;
        switch (asama)
        {
            case 0:
                if (A < 40) return;
                Bagla();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                L($"dil {Dil.Aktif}; ekran {Screen.width}x{Screen.height}; GeriBildirimHUD {(Hud != null)}");
                if (Hud == null) { Kontrol(false, "GeriBildirimHUD yok"); Bitir(); return; }
                asama++; asamaBas = kare; altAsama = 0;
                break;
            case 2:
                E2();
                break;
            case 3:
                G2();
                break;
            case 1:
                if (altAsama >= Oranlar.Length) { asama = 2; asamaBas = kare; return; }
                var o = Oranlar[altAsama];
                if (A == 1) Boyut(o.w, o.h);
                if (A < 10) return;
                if (A == 10)
                {
                    Olc(o.ad);
                    GeriBildirimHUD.Bildir(Tuslar.Ad(Tuslar.Eylem.Fener), Dil.T("EL FENERİ  ·  yakındaki zombinin yüzüne tut: gözü kamaşır  ·  gölge kadın ışıkta tam hasar alır"), 30f);
                    return;
                }
                // ipucu girisi (0.25 sn) ve cip kaymasi gercek zamanla: oturana kadar bekle (en cok 300 kare)
                if (A < 24 || ((!CipOturdu || IpucuKok.anchoredPosition.y < 127.9f) && A < 300)) return;
                if (!destekAdimi)
                {
                    CipCanli($"{o.ad} fener");
                    Cek($"ipucu_fener_{Dil.Aktif}_{o.ad}");
                    // G1 K5: cipin kendi ogretici ipucusu (ilk oyunda cip ile ayni anda cikar) 16:9 ve 5:4'te
                    if (o.ad == "16x9" || o.ad == "5x4")
                    {
                        destekAdimi = true; asamaBas = kare - 10;
                        GeriBildirimHUD.Bildir("", Dil.F("JENERATÖRÜN DİBİNDE MERMİLERİN %{0} DAHA SERT VURUYOR, AKIM ZOMBİYİ SENDELETİR  ·  uzaklaşınca {1} sn daha sürer", 35, 3), 30f);
                        return;
                    }
                }
                else
                {
                    CipCanli($"{o.ad} destek ipucu");
                    Cek($"ipucu_destek_{Dil.Aktif}_{o.ad}");
                    destekAdimi = false;
                }
                altAsama++; asamaBas = kare;
                break;
        }
    }
}
