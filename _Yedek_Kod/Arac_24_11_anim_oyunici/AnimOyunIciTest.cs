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
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 24.11 aksam 3 animasyonlarin OYUN ICINDE denenmesi (kullanici: "animasyonlari duzenle, oyun ici testleri yap").
// Karantina ORTA, gercek dalga akar (yaklasan / jeneratore vuran zombi indirilir). Bes silahin her biri GERCEK silah degistirmeyle alinir;
// inceleme: dururken, yururken, kosarken, asagi / yukari bakarken; yarida kesme: silah degistirme, bomba; ardindan sarjor. Her senaryodan
// sonra kol kemiklerinin bekleme pozuna donusu (birikme), NaN, SilahKoku sifirlanmasi; her kare ust kol (omuz ucu) / on kol yakinligi;
// baltada parmak - kenar. Bomba: kosarken, ayak dibine (-60), pisirerek. Kareler senaryo basina. -aoOut <klasor>
public static class AnimOyunIciTest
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
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static readonly string[] Adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
    static Vector3 baslangic;
    static Quaternion baslangicDonus;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-aoOut") ?? "E:/ptz_out/anim_oyunici";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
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
            Koru();
            if (olcAnahtar != null) Olc();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 600) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 30000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        if (girdi != null) { girdi.move = Vector2.zero; girdi.sprint = false; }
        BombaAtici.TestBasili = BombaAtici.TestKisa = false;
        L("---- OZET ----");
        foreach (var kv in kayit) L($"{kv.Key,-22} kare {kv.Value.n,3}  ust kol gorunen {kv.Value.ust,3} (en yakin {kv.Value.ustZ:F3})  on kol / el en yakin {kv.Value.elZ:F3}  kok aci en cok {kv.Value.kokAci:F0}" + (kv.Value.parmak > 0f ? $"  parmak-kenar en cok {kv.Value.parmak * 100f:F1} cm" : ""));
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    // dalga akar; yaklaşan / jeneratöre vuran zombi indirilir (kayıp olmasın), savunma yüksek tutulur
    static void Koru()
    {
        if (kare % 10 != 0 || gm == null) return;
        foreach (var d in Dusman.Hepsi.ToArray())
        {
            if (d == null || d.OlduMu) continue;
            if (d.VuruyorMu || d.SaldiriyorMu || Vector3.Distance(d.transform.position, fpc.transform.position) < 9f) d.EnemyHeal(1e6f);
        }
        if (gm.AttackHeal < 0.6f) foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null) sn.Onar(0.5f);
    }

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

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(84));
        Object.DestroyImmediate(tex);
    }

    static float Pitch { set => typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, value); }

    static void Isinla()
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = baslangic;
        fpc.transform.rotation = baslangicDonus;
        cc.enabled = true;
        Pitch = 0f;
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    // ---- her kare ölçüm
    class Kayit { public int n, ust; public float ustZ = 9f, elZ = 9f, kokAci, parmak; }
    static readonly Dictionary<string, Kayit> kayit = new Dictionary<string, Kayit>();
    static string olcAnahtar;

    static bool Gorunur(Vector3 p, float r, out float z)
    {
        Vector3 c = cam.transform.InverseTransformPoint(p);
        z = c.z;
        if (c.z < 0.02f) return false;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect;
        return Mathf.Abs(c.x) < c.z * tanH + r && Mathf.Abs(c.y) < c.z * tanV + r;
    }

    static void Olc()
    {
        var s = SilahTemel.Eldeki;
        if (s == null) return;
        if (!kayit.TryGetValue(olcAnahtar, out var k)) kayit[olcAnahtar] = k = new Kayit();
        k.n++;
        bool ust = false;
        foreach (var y in new[] { "l", "r" })
        {
            Transform u = Bul(s.transform, "upperarm_" + y), a = Bul(s.transform, "lowerarm_" + y), e = Bul(s.transform, "hand_" + y);
            if (u == null || a == null || e == null) continue;
            if (float.IsNaN(u.position.x) || float.IsNaN(a.position.x) || float.IsNaN(e.position.x)) { Kontrol(false, $"{olcAnahtar}: NaN kemik ({y})"); olcAnahtar = null; return; }
            for (int i = 0; i <= 10; i++)
            {
                if (Gorunur(Vector3.Lerp(u.position, a.position, i / 10f), 0.03f, out float z1)) { ust = true; k.ustZ = Mathf.Min(k.ustZ, z1); }
                if (Gorunur(Vector3.Lerp(a.position, e.position, i / 10f), 0.03f, out float z2)) k.elZ = Mathf.Min(k.elZ, z2);
            }
        }
        if (ust) k.ust++;
        var kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (kok != null) k.kokAci = Mathf.Max(k.kokAci, Quaternion.Angle(kok.localRotation, Quaternion.identity));
        var bk = s.GetComponent<BaltaKollari>();
        if (bk != null && bk.KistirAgirligi > 0.99f) k.parmak = Mathf.Max(k.parmak, Vector3.Distance(bk.SonParmakUcu, bk.SonKenarNoktasi));
    }

    // ---- bekleme pozu tabanı: kol kemiklerinin kamera uzayındaki yeri / dönüşü
    static readonly Dictionary<string, (Vector3 p, Quaternion r)> taban = new Dictionary<string, (Vector3, Quaternion)>();
    static readonly string[] Kemikler = { "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r", "index_01_l", "middle_01_l", "index_03_l" };

    static void TabanAl()
    {
        taban.Clear();
        var s = SilahTemel.Eldeki;
        foreach (var n in Kemikler)
        {
            var t = Bul(s.transform, n);
            if (t != null) taban[n] = (cam.transform.InverseTransformPoint(t.position), Quaternion.Inverse(cam.transform.rotation) * t.rotation);
        }
    }

    static void KaymaKontrol(string ne)
    {
        var s = SilahTemel.Eldeki;
        float enP = 0f, enR = 0f; string enAd = "-";
        foreach (var kv in taban)
        {
            var t = Bul(s.transform, kv.Key);
            if (t == null) continue;
            float dp = Vector3.Distance(cam.transform.InverseTransformPoint(t.position), kv.Value.p);
            float dr = Quaternion.Angle(Quaternion.Inverse(cam.transform.rotation) * t.rotation, kv.Value.r);
            if (dp > enP || dr > enR) enAd = kv.Key;
            enP = Mathf.Max(enP, dp); enR = Mathf.Max(enR, dr);
        }
        var kok = BombaAtici.Instance.SilahKoku;
        bool kokTamam = kok.localPosition.magnitude < 0.002f && Quaternion.Angle(kok.localRotation, Quaternion.identity) < 0.5f;
        // nefes animasyonu kemikleri biraz oynatır: 1.5 cm / 6 derece içinde bekleme pozu sayılır
        Kontrol(enP < 0.015f && enR < 6f && kokTamam, $"{ne}: kollar bekleme pozuna dondu (en cok {enP * 100f:F2} cm / {enR:F1} derece, {enAd}; SilahKoku {(kokTamam ? "sifir" : kok.localPosition + " " + kok.localEulerAngles)})");
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc.GetComponent<StarterAssetsInputs>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        fpc.transform.rotation = Quaternion.identity;
        baslangic = fpc.transform.position; baslangicDonus = fpc.transform.rotation;
        Kaynaklar.Ayarla(Kaynaklar.Bomba, 5);
        gm.GranadeCounter.text = "5";
        L($"girdi {(girdi != null)}, oyuncu {baslangic}, dalga akiyor");

        for (int w = 0; w < 5; w++) SilahSenaryolari(w);
        BombaSenaryolari();
    }

    static void SilahSenaryolari(int w)
    {
        string ad = Adlar[w];
        float sure = 0f;
        // gerçek silah değiştirme (animasyonlu)
        Sonra(10, () => { Isinla(); Cagir(gm, "WeaponsChanged", w); });
        Sonra(7, () => Cek($"{w}_{ad}_00_degisim"));
        Kosulla(5, () => !SilahDegistirme.Suruyor && SilahTemel.Eldeki != null && SilahTemel.Eldeki.silahAktif, () =>
        {
            Kontrol(SilahTemel.Eldeki != null && SilahTemel.Eldeki.SilahAdı != null, $"{ad}: elde ({SilahTemel.Eldeki?.SilahAdı})");
            sure = SilahInceleme.Sure(SilahTemel.Eldeki);
        });
        Sonra(20, () => { TabanAl(); olcAnahtar = ad + "_bosta"; });
        Sonra(20, () => olcAnahtar = null);

        // S1 dururken
        Sonra(2, () => { olcAnahtar = ad + "_dur"; Kontrol(SilahInceleme.Instance.Baslat(), $"{ad}: inceleme (dururken) basladi, sure {sure:F2}"); });
        foreach (float o in new[] { 0.3f, 0.55f, 0.8f })
        {
            float oo = o;
            Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * oo || !SilahInceleme.Suruyor, () => Cek($"{w}_{ad}_01_dur_{(int)(oo * 100)}"));
        }
        Kosulla(1, () => !SilahInceleme.Suruyor, () => olcAnahtar = null);
        Sonra(25, () => KaymaKontrol(ad + " dururken"));

        // S2 yürürken
        Sonra(2, () => { girdi.move = new Vector2(0f, 1f); olcAnahtar = ad + "_yuru"; SilahInceleme.Instance.Baslat(); });
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.5f || !SilahInceleme.Suruyor, () => Cek($"{w}_{ad}_02_yuru"));
        Kosulla(1, () => !SilahInceleme.Suruyor, () => { girdi.move = Vector2.zero; olcAnahtar = null; });
        Sonra(25, () => { KaymaKontrol(ad + " yururken"); Isinla(); });

        // S3 koşu: yürürken başlayan inceleme koşuya geçince kesilir; koşarken başlamaz (24.11 akşam 3)
        Sonra(2, () => { girdi.move = new Vector2(0f, 1f); olcAnahtar = ad + "_kos"; Kontrol(SilahInceleme.Instance.Baslat(), $"{ad}: yururken inceleme basladi"); });
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.4f || !SilahInceleme.Suruyor, () => girdi.sprint = true);
        // balta iptali 0.45 sn (cevirme koreografisi): bitisi 14 degil 20 karede beklenir
        Sonra(w == 4 ? 20 : 14, () =>
        {
            Kontrol(!SilahInceleme.Suruyor, $"{ad}: kosuya gecince inceleme kesildi (kosu agirligi {SilahSalinim.KosuAgirligi:F2})");
            Cek($"{w}_{ad}_03_kos_kesildi");
            // hemen (oyuncu barikata varmadan) yeniden dene: koşu ağırlığı varken başlamaz
            float kw = SilahSalinim.KosuAgirligi;
            Kontrol(kw < 0.3f || !SilahInceleme.Instance.Baslat(), $"{ad}: kosarken inceleme baslamiyor (kosu agirligi {kw:F2})");
        });
        Sonra(20, () => { });
        Sonra(2, () => { girdi.move = Vector2.zero; girdi.sprint = false; olcAnahtar = null; });
        Sonra(30, () => { KaymaKontrol(ad + " kosuya gecince"); Isinla(); });

        // S4 aşağı / yukarı bakarken (bu oyunda artı eğim aşağı)
        Sonra(5, () => { Pitch = 40f; olcAnahtar = ad + "_asagi_yukari"; SilahInceleme.Instance.Baslat(); });
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.5f || !SilahInceleme.Suruyor, () => { Cek($"{w}_{ad}_04_asagi"); Pitch = -35f; });
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.8f || !SilahInceleme.Suruyor, () => Cek($"{w}_{ad}_05_yukari"));
        Kosulla(1, () => !SilahInceleme.Suruyor, () => { Pitch = 0f; olcAnahtar = null; });
        Sonra(25, () => KaymaKontrol(ad + " asagi / yukari"));

        // S5a taban: incelemesiz silah değişimi (ilk 20 kare)
        Sonra(2, () => { olcAnahtar = ad + "_degis_normal"; Cagir(gm, "WeaponsChanged", (w + 1) % 5); });
        Sonra(20, () => olcAnahtar = null);
        Kosulla(5, () => !SilahDegistirme.Suruyor, () => Cagir(gm, "WeaponsChanged", w));
        Kosulla(5, () => !SilahDegistirme.Suruyor, () => { });
        Sonra(20, () => { });
        // S5 yarıda kesme: silah değiştir (kesme anından 20 kare), geri al
        Sonra(2, () => SilahInceleme.Instance.Baslat());
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.45f, () => { Cek($"{w}_{ad}_06_iptal_once"); olcAnahtar = ad + "_iptal_degis"; Cagir(gm, "WeaponsChanged", (w + 1) % 5); });
        Sonra(1, () => Kontrol(w == 4 || !SilahInceleme.Suruyor, $"{ad}: silah degisince inceleme ayni karede birakti (suruyor {SilahInceleme.Suruyor}; balta kendi 0.2 sn donusunu yapar)"));
        Sonra(2, () => Cek($"{w}_{ad}_06_iptal_sonra"));
        Sonra(17, () => olcAnahtar = null);
        Kosulla(5, () => !SilahDegistirme.Suruyor, () => Cagir(gm, "WeaponsChanged", w));
        Kosulla(5, () => !SilahDegistirme.Suruyor && !SilahInceleme.Suruyor, () => { });
        Sonra(25, () => KaymaKontrol(ad + " silah degisimiyle kesilince"));

        // S6a taban: incelemesiz bomba (ilk 20 kare)
        Sonra(2, () => { olcAnahtar = ad + "_bomba_normal"; BombaAtici.TestBasili = false; BombaAtici.Instance.TestBaslat(); });
        Sonra(20, () => olcAnahtar = null);
        Kosulla(5, () => !BombaAtici.Mesgul, () => { });
        Sonra(20, () => { });
        // S6 yarıda kesme: bomba (kesme anından 20 kare)
        Sonra(2, () => SilahInceleme.Instance.Baslat());
        Kosulla(1, () => SilahInceleme.Instance.Zaman >= sure * 0.45f, () => { olcAnahtar = ad + "_iptal_bomba"; BombaAtici.TestBasili = false; BombaAtici.Instance.TestBaslat(); });
        Sonra(1, () => Kontrol(w == 4 || !SilahInceleme.Suruyor, $"{ad}: bomba basinca inceleme birakti (suruyor {SilahInceleme.Suruyor}; balta kendi 0.2 sn donusunu yapar)"));
        Sonra(2, () => Cek($"{w}_{ad}_07_bomba_devir"));
        Sonra(6, () => Cek($"{w}_{ad}_07_bomba"));
        Sonra(11, () => olcAnahtar = null);
        Kosulla(5, () => !BombaAtici.Mesgul && !SilahInceleme.Suruyor, () => { });
        Sonra(30, () => KaymaKontrol(ad + " bombayla kesilince"));

        // S7 şarjör (balta hariç), hemen ardından inceleme
        if (w != 4)
        {
            Sonra(2, () =>
            {
                var s = SilahTemel.Eldeki;
                typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 0);
                Cagir(s, "SarjorDegistirBaslat");
                olcAnahtar = ad + "_sarjor";
            });
            Sonra(12, () => Cek($"{w}_{ad}_08_sarjor"));
            Kosulla(5, () => !SilahTemel.SarjorDegisiyorMu, () => { olcAnahtar = null; Kontrol(SilahInceleme.Instance.Baslat(), $"{ad}: sarjor bitince inceleme baslayabiliyor"); });
            Kosulla(1, () => !SilahInceleme.Suruyor, () => { });
            Sonra(25, () => KaymaKontrol(ad + " sarjor + inceleme"));
        }
    }

    static void BombaSenaryolari()
    {
        int bombaOnce = 0;
        Sonra(10, () => { Isinla(); Cagir(gm, "WeaponsChanged", 0); Kaynaklar.Ayarla(Kaynaklar.Bomba, 5); });
        Kosulla(5, () => !SilahDegistirme.Suruyor, () => { TabanAl(); bombaOnce = Kaynaklar.Al(Kaynaklar.Bomba); });
        // koşarken
        Sonra(2, () => { girdi.move = new Vector2(0f, 1f); girdi.sprint = true; });
        Sonra(20, () => { olcAnahtar = "bomba_kos"; BombaAtici.TestBasili = true; BombaAtici.Instance.TestBaslat(); });
        Kosulla(1, () => BombaAtici.Instance.Kurulu, () => Cek("9_bomba_01_kos_nisan"));
        Sonra(6, () => BombaAtici.TestBasili = false);
        Sonra(5, () => Cek("9_bomba_02_kos_atis"));
        Kosulla(5, () => !BombaAtici.Mesgul, () => { girdi.move = Vector2.zero; girdi.sprint = false; olcAnahtar = null; });
        Sonra(30, () => { KaymaKontrol("bomba kosarken"); Isinla(); });
        // ayak dibine (-60)
        Sonra(5, () => { Pitch = 60f; olcAnahtar = "bomba_asagi"; BombaAtici.TestBasili = true; BombaAtici.Instance.TestBaslat(); });
        Kosulla(1, () => BombaAtici.Instance.Kurulu, () =>
        {
            float d = Vector3.ProjectOnPlane(BombaAtici.Instance.TahminiDusus - fpc.transform.position, Vector3.up).magnitude;
            Kontrol(d < 6f, $"ayak dibi: tahmini dusus {d:F1} m");
            Cek("9_bomba_03_asagi_nisan");
        });
        Sonra(6, () => BombaAtici.TestBasili = false);
        Kosulla(5, () => !BombaAtici.Mesgul, () => { Pitch = 0f; olcAnahtar = null; });
        Sonra(30, () => KaymaKontrol("bomba ayak dibine"));
        // pişirerek (2 sn)
        Sonra(5, () => { olcAnahtar = "bomba_pisir"; BombaAtici.TestBasili = true; BombaAtici.Instance.TestBaslat(); });
        Kosulla(1, () => BombaAtici.Instance.Kurulu, () => { });
        Sonra(45, () => { L($"pisirme: fitil kalan {BombaAtici.Instance.FitilKalan:F2}"); Cek("9_bomba_04_pisir"); BombaAtici.TestBasili = false; });
        Kosulla(5, () => !BombaAtici.Mesgul, () => olcAnahtar = null);
        Sonra(60, () =>
        {
            KaymaKontrol("bomba pisirerek");
            Kontrol(Kaynaklar.Al(Kaynaklar.Bomba) == bombaOnce - 3, $"uc bomba harcandi ({bombaOnce} -> {Kaynaklar.Al(Kaynaklar.Bomba)})");
            Kontrol(Object.FindObjectsOfType<Granate>().All(g => g.Patladi), "atilan bombalarin hepsi patladi");
            Cek("9_bomba_05_son");
        });
    }
}
