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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 23.11 aksam oyun ici grafik tasarimi taramasi. Butun HUD durumlarinin karesi (1920x1080):
// HUD, dalga duyurusu (normal / tehlike), seri vurgusu, ipucu / bildirim, hasar + kritik, boss bari, mola, yanki, dusuk mermi, fener,
// kosu / yorgun, jenerator destegi, silah seridi, kenardaki isaretler, duraklatma / ayarlar, oyun sonu / zafer, Sehir. -gtOut <klasor>
public static class GorselTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static GeriBildirimHUD hud;
    static RenderTexture rt;
    static int rw, rh;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static Vector3 eskiYer;
    static GameManager oncekiGm;
    static int bpKare = -1;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    public static void Run()
    {
        cikti = Arg("-gtOut") ?? "E:/ptz_out/gorsel_23_11";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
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

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 12000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc != null ? fpc.GetComponent<StarterAssetsInputs>() : null;
        hud = Al<GeriBildirimHUD>(gm, "hud");
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
        Boyut(1920, 1080);
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
    }

    static void Boyut(int w, int h)
    {
        if (rt != null && rw == w && rh == h) { cam.targetTexture = rt; return; }
        if (rt != null) { cam.targetTexture = null; rt.Release(); }
        rt = new RenderTexture(w, h, 24);
        rw = w; rh = h;
        cam.targetTexture = rt;
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static void Bak(float yaw)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static Rect Dunya(RectTransform r) { var k = new Vector3[4]; r.GetWorldCorners(k); return Rect.MinMaxRect(k[0].x, k[0].y, k[2].x, k[2].y); }

    // mermi paneli: toplam mermi yazısı panelin dışına taşıyor mu
    static void MermiTasmasi()
    {
        var panel = Object.FindObjectsOfType<RectTransform>().FirstOrDefault(r => r.name == "Panel" && r.GetComponentInParent<Canvas>() != null && r.Find("Toplam_Mermi") != null);
        if (panel == null) { L("mermi paneli bulunamadi"); return; }
        var toplam = panel.Find("Toplam_Mermi").GetComponent<TMPro.TextMeshProUGUI>();
        toplam.ForceMeshUpdate();
        var b = toplam.textBounds;
        Vector3 a = toplam.transform.TransformPoint(b.min), c = toplam.transform.TransformPoint(b.max);
        Rect yazi = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
        Rect p = Dunya(panel);
        Kontrol(yazi.xMax <= p.xMax + 0.001f, $"toplam mermi yazisi panelin icinde: yazi sag {yazi.xMax:F3} panel sag {p.xMax:F3} (metin '{toplam.text}', boy {toplam.fontSize}, alan {toplam.rectTransform.sizeDelta.x})");
    }

    static void Kur()
    {
        Bagla();
        L($"Karantina ekran {rw}x{rh}; hud {(hud != null ? "var" : "YOK")}");
        var eldeki = SilahTemel.Eldeki;
        Bak(0f);

        Sonra(12, () => { Cek("01_hud"); MermiTasmasi(); });
        Sonra(2, () => { Boyut(1280, 1024); });
        Sonra(10, () => { Cek("01b_hud_5x4"); Boyut(1920, 1080); });
        // dalga duyurusu
        Sonra(10, () => hud.Duyur("DALGA 2 / 5", "SOKAK TEMİZLİĞİ", "Sürü sokağın iki ucundan geliyor", "<color=#FFAF1F>İKMAL</color>  mermi kutusu meydanda  ·  <color=#FFAF1F>E</color> jeneratörü onar", 6f));
        Sonra(24, () => Cek("02_duyuru_08sn"));
        Sonra(36, () => Cek("02b_duyuru_2sn"));
        Sonra(80, () => hud.Duyur("DALGA 5 / 5", "SON SAVUNMA", "CELLAT geliyor  ·  lambalar sönecek", "", 6f, true));
        Sonra(30, () => Cek("03_duyuru_tehlike"));
        Sonra(100, () =>
        {
            // seri vurgusu + sağ alttaki seri sayacı
            Yaz(hud, "seri", 5);
            Yaz(hud, "seriBitis", Time.unscaledTime + 3.5f);
            Yaz(hud, "seriVurus", Time.unscaledTime);
            Cagir(hud, "VurguGoster", "KATLİAM", 5, 2);
        });
        Sonra(8, () => Cek("04_seri_vurgu"));
        Sonra(40, () => GeriBildirimHUD.IpucuGoster("GorselTest", "E", "basılı tut  ·  jeneratörü onar  ·  bırakırsan onarım yarıda kalır", 99, 6f));
        Sonra(10, () => Cek("05_ipucu"));
        Sonra(10, () => GeriBildirimHUD.Bildir("ALINAMADI", "mermi kutusu dolu  ·  önce mermi harca", 3f));
        Sonra(8, () => Cek("05b_bildir"));
        // hasar + kritik savunma
        Sonra(60, () =>
        {
            gm.HealtBar.fillAmount = 0.22f;
            gm.AttackHeal = 0.22f;
            gm.AttackHealtBar(0.001f);
            hud.HasarAl();
        });
        Sonra(3, () => Cek("06_hasar_kritik"));
        Sonra(20, () => Cek("06b_kritik_nabiz"));
        Sonra(2, () =>
        {
            gm.HealtBar.fillAmount = 1f;
            gm.AttackHeal = 1f;
            Cagir(gm, "AlarmGuncelle");
        });
        // boss barı
        Sonra(20, () => { hud.BossBariGoster("CELLAT"); hud.BossCanGuncelle(0.62f); hud.BossEvre(2); });
        Sonra(10, () => Cek("07_boss_bari"));
        Sonra(2, () => hud.BossBariGizle());
        // mola
        Sonra(10, () => DalgaMolasi.Baslat(25f, 3, "SOKAK TEMİZLİĞİ", false));
        Sonra(20, () => Cek("08_mola"));
        Sonra(2, () => { DalgaMolasi.Bitti(); });
        Sonra(10, () => DalgaMolasi.Baslat(16f, 5, "SON SAVUNMA", true));
        Sonra(20, () => Cek("08b_mola_boss"));
        Sonra(2, () => DalgaMolasi.Bitti());
        // yankı
        Sonra(20, () => { hud.YankiVurgu("REZONANS", "yankı seninle vuruyor  ·  8 sn"); hud.YankiFlas(1f); });
        Sonra(6, () => Cek("09_yanki"));
        // düşük mermi
        Sonra(70, () => { var s = SilahTemel.Eldeki; Yaz(s, "kalanMermi", 3); });
        Sonra(6, () => Cek("10_dusuk_mermi"));
        Sonra(2, () => { var s = SilahTemel.Eldeki; Yaz(s, "kalanMermi", 30); });
        // fener
        Sonra(10, () => { var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) { f.TestPil(1f); f.TestAc(true); } });
        Sonra(12, () => Cek("11_fener"));
        Sonra(2, () => { var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) f.TestAc(false); });
        // koşu / yorgun
        Sonra(10, () => { eskiYer = fpc.transform.position; girdi.move = new Vector2(0f, 1f); girdi.sprint = true; });
        Sonra(60, () => Cek("12_kosu"));
        Sonra(170, () => Cek("12b_yorgun"));
        Sonra(2, () => { girdi.move = Vector2.zero; girdi.sprint = false; Isinla(eskiYer); Bak(0f); });
        // jeneratör desteği: A jeneratörünün dibine
        Sonra(20, () =>
        {
            var n = SavunmaNoktasi.Hepsi.FirstOrDefault(x => x != null);
            if (n != null)
            {
                Vector3 c = n.GovdeSiniri.center;
                Vector3 yon = (fpc.transform.position - c); yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
                Isinla(new Vector3(c.x, fpc.transform.position.y, c.z) + yon * 1.6f);
                fpc.transform.rotation = Quaternion.LookRotation(-yon, Vector3.up);
                typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 10f);
            }
        });
        Sonra(70, () => { Cek("13_destek"); L("destek etkin: " + JeneratorDestegi.Etkin); });
        Sonra(2, () => { Isinla(eskiYer); Bak(0f); });
        // silah şeridi
        Sonra(40, () => { Cagir(gm, "WeaponsChanged", 1); SilahSeridi.Goster(); });
        Sonra(16, () => { SilahSeridi.Goster(); Cek("14_silah_seridi"); });
        Sonra(60, () => Cagir(gm, "WeaponsChanged", 0));
        // kenardaki işaretler
        Sonra(40, () => Bak(180f));
        Sonra(12, () => Cek("15_isaret_kenar"));
        Sonra(2, () => Bak(0f));
        // duraklatma / ayarlar
        Sonra(10, () => Cagir(gm, "PauseGame"));
        Sonra(15, () => { Cek("16_duraklatma"); gm.Settings(); });
        Sonra(15, () => { Cek("17_ayarlar"); gm.CloseSettings(); gm.ResumePanel(); });
        // oyun sonu
        Sonra(20, () => Cagir(gm, "GameOver"));
        Sonra(100, () =>
        {
            Cek("18_oyun_sonu");
            oncekiGm = gm;
            gm.RestartGame();
        });
        Sonra(5, BeklePlan);
    }

    // TEKRAR OYNA sonrası yeni GameManager gelince zafer, sonra Şehir
    static void BeklePlan()
    {
        if (GameManager.Instance == null || GameManager.Instance == oncekiGm)
        {
            if (kare > 6000) { L("TEKRAR OYNA yuklenmedi"); hata++; return; }
            Sonra(5, BeklePlan);
            return;
        }
        Sonra(30, () =>
        {
            Bagla();
            gm.GetType().GetField("currentStageIndex", O).SetValue(gm, gm.Stages.Length - 1);
            Cagir(gm, "WinGame");
            bpKare = -1;
        });
        Sonra(5, ZaferBekle);
    }

    static void ZaferBekle()
    {
        var bp = Object.FindObjectOfType<BitisPaneli>();
        if (bp != null && bpKare < 0) bpKare = kare;
        if (bp != null && kare - bpKare >= 110)
        {
            Cek("19_zafer");
            Sonra(5, () =>
            {
                oncekiGm = GameManager.Instance;
                GameManager.YeniOyunHazirla();
                typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
                SceneManager.LoadScene("SampleScene");
            });
            Sonra(5, SehirBekle);
            return;
        }
        if (kare - adimBas > 1500) { L("zafer karti gelmedi"); hata++; return; }
        Sonra(5, ZaferBekle);
    }

    static void SehirBekle()
    {
        if (GameManager.Instance == null || GameManager.Instance == oncekiGm)
        {
            if (kare > 10000) { L("Sehir yuklenmedi"); hata++; return; }
            Sonra(5, SehirBekle);
            return;
        }
        Sonra(30, () => { Bagla(); Bak(0f); });
        Sonra(12, () => { Cek("20_sehir_hud"); MermiTasmasi(); });
        Sonra(2, () => hud.Duyur("DALGA 1 / 6", "KARŞILAMA", "Şehir sessiz değil  ·  üç yönden geliyorlar", "", 6f));
        Sonra(27, () => Cek("21_sehir_duyuru"));
        Sonra(5, () => L("tamamlandi"));
    }
}
