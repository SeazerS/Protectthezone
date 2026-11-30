using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 26.11 EmniyetValfi. Karantina ORTA: kosullar yokken tetiklenmez; savunma %30 + yedek 0 + bomba 0 + sahada kutu
// yokken siradaki mermi kutusu ~12 sn erken (bildirim); ayni dalgada ikinci kez yok; sonraki dalgada yine; bomba varken / savunma %50'de yok;
// canli siniri indirimi kritikte %10; KABUS'ta ikisi de kapali (kopyanin ZOR zaferi anahtari sonda geri).  -vtOut <klasor>
public static class ValfTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    const string ZorAnahtar = "Rekor_KarantinaSokagi_Zafer_Zor";
    static int eskiZor = int.MinValue;
    static float onceKalan;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    public static void Run()
    {
        cikti = Arg("-vtOut") ?? "E:/ptz_out/valf";
        Directory.CreateDirectory(cikti);
        if (PlayerPrefs.HasKey(ZorAnahtar)) eskiZor = PlayerPrefs.GetInt(ZorAnahtar);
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

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 60) { adimBas = kare; Kur(); Plan(); return; }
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
        if (eskiZor == int.MinValue) PlayerPrefs.DeleteKey(ZorAnahtar); else PlayerPrefs.SetInt(ZorAnahtar, eskiZor);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        PlayerPrefs.Save();
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        // dalga akışı durur: zombi gelmesin, savunma test değerinde kalsın
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        // oyun başındaki hızlı ilk doldurma (5 sn'de bir) testi karıştırmasın: kutu aralığı sabit 40 sn
        Mp.StopAllCoroutines();
        ((System.Collections.IList)typeof(MermiPoint).GetField("bekleyenler", O).GetValue(Mp)).Clear();
        Mp.spawnInterval = 40f;
        // oyuncu bir kutu almış gibi: yeniden doğma beklemesi başlar
        Mp.StartCoroutine((System.Collections.IEnumerator)typeof(MermiPoint).GetMethod("RespawnAfterDelay", O).Invoke(Mp, null));
    }

    static EmniyetValfi V => EmniyetValfi.Aktif;
    static MermiPoint Mp => gm.AmmoBox;

    static void Savunma(float o) { gm.HealtBar.fillAmount = o; gm.AttackHeal = o; }
    static void Yedekler(int v)
    {
        foreach (var w in gm.Weapons)
            if (w != null && w.TryGetComponent(out SilahTemel s) && !(s is Balta)) typeof(SilahTemel).GetField("toplamMermi", O).SetValue(s, v);
    }
    static void Dalga(int i) => typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, i);

    // sahadaki kutuları kaldır: her nokta boşalınca yeniden doğma beklemesi başlar
    static void KutulariAl()
    {
        var noktalar = (List<int>)typeof(MermiPoint).GetField("noktalar", O).GetValue(Mp);
        foreach (int n in noktalar.ToArray()) Mp.NoktaSil(n);
        foreach (var k in Object.FindObjectsOfType<MermiKutusu>()) Object.Destroy(k.transform.root.gameObject);
    }

    static void Plan()
    {
        Sonra(5, () =>
        {
            Kontrol(V != null, "EmniyetValfi kuruldu");
            Kontrol(EmniyetValfi.SinirIndirimi(gm, 24) == 0, "savunma tamken canli siniri indirimi 0");
            Savunma(0.2f);
            Kontrol(EmniyetValfi.SinirIndirimi(gm, 24) == 2 && EmniyetValfi.SinirIndirimi(gm, 8) == 1, "kritikte (%20) indirim: 24 -> 2, 8 -> 1");
            Savunma(1f);
        });
        // tetiklenmemeli: savunma tam, mermi normal
        Sonra(5, () => KutulariAl());
        Sonra(75, () => Kontrol(V.AcilIkmalSayisi == 0 && Mp.KalanSure > 30f, $"kosullar yokken acil ikmal yok ({V.AcilIkmalSayisi}), kutu kalan {Mp.KalanSure:F1} sn (normal akar)"));
        // bomba varken yok
        Sonra(2, () => { Savunma(0.3f); Yedekler(0); Kaynaklar.Ayarla(Kaynaklar.Bomba, 1); });
        Sonra(75, () => Kontrol(V.AcilIkmalSayisi == 0, "bomba varken acil ikmal yok"));
        // savunma %50'de yok
        Sonra(2, () => { Savunma(0.5f); Kaynaklar.Ayarla(Kaynaklar.Bomba, 0); });
        Sonra(75, () => Kontrol(V.AcilIkmalSayisi == 0, "savunma %50'de acil ikmal yok"));
        // tetiklenir
        Sonra(2, () => { KutulariAl(); });
        Sonra(5, () => { onceKalan = Mp.KalanSure; Savunma(0.3f); L($"tetik oncesi: kutu kalan {onceKalan:F1} sn, aktif kutu {Mp.AktifKutu}"); });
        Sonra(75, () =>
        {
            float k = Mp.KalanSure;
            Kontrol(V.AcilIkmalSayisi == 1, $"kaynaksiz + savunma %30: acil ikmal verildi ({V.AcilIkmalSayisi})");
            Kontrol(k > 0f && k < onceKalan - 10f, $"siradaki kutu ~12 sn erken: {onceKalan:F1} -> {k:F1} sn (2.5 sn gecti)");
            var hud = Object.FindObjectsOfType<TMPro.TextMeshProUGUI>().FirstOrDefault(t => t.text != null && t.text.Contains("acil ikmal"));
            Kontrol(hud != null, "bildirim gorundu");
            onceKalan = k;
        });
        // aynı dalgada ikinci kez yok
        Sonra(90, () => Kontrol(V.AcilIkmalSayisi == 1, $"ayni dalgada ikinci acil ikmal yok ({V.AcilIkmalSayisi})"));
        // sonraki dalgada yine (kutu hâlâ gelmediyse)
        Sonra(2, () => { KutulariAl(); Dalga(1); });
        Sonra(75, () => Kontrol(V.AcilIkmalSayisi == 2, $"sonraki dalgada yine acil ikmal ({V.AcilIkmalSayisi})"));
        // KÂBUS: kapalı
        Sonra(2, () =>
        {
            PlayerPrefs.SetInt(ZorAnahtar, 1);
            Zorluk.Secili = Zorluk.Seviye.Kabus;
            L("secili zorluk: " + Zorluk.Secili);
            KutulariAl(); Dalga(2); Savunma(0.2f);
        });
        Sonra(75, () =>
        {
            Kontrol(Zorluk.Secili == Zorluk.Seviye.Kabus, "KABUS secildi");
            Kontrol(V.AcilIkmalSayisi == 2, $"KABUS'ta acil ikmal yok ({V.AcilIkmalSayisi})");
            Kontrol(EmniyetValfi.SinirIndirimi(gm, 24) == 0, "KABUS'ta canli siniri indirimi yok");
        });
    }
}
