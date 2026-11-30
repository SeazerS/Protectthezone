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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 25.11 aksam rutbe rozetleri. 1) Ana menude rozet tabakasi (8 basamak x 3 boy + kilitli), dokular 128x148 mipmapli,
// ortasi dolu / koseleri bos. 2) CAYLAK / AVCI / GAZI / CELLAT AVCISI / EFSANE tecrubesiyle ana menu rutbe blogu + SICIL merdiveni
// (kazanilmayanlar kilitli silüet, simdiki SIMDI, cizgiler, yazilar binmiyor). 3) Karantina'da bitis paneli terfi (rozet damga, TERFI yazisi).
// Kopyanin rekor / oldurme anahtarlari test sonunda geri yazilir.  -rtOut <klasor>
public static class RutbeTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Camera cam;
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static readonly Dictionary<string, int> eskiAnahtar = new Dictionary<string, int>();
    static readonly string[] Haritalar = { "KarantinaSokagi", "SampleScene" };
    static readonly string[] Seviyeler = { "Kolay", "Orta", "Zor", "Kabus" };
    static float panelBas;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.unscaledTime:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-rtOut") ?? "E:/ptz_out/rutbe";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        // kopyanın anahtarları: sonda geri
        foreach (var h in Haritalar) foreach (var z in Seviyeler) Sakla("Rekor_" + h + "_Zafer_" + z);
        Sakla("Toplam_Oldurme");
        foreach (var h in Haritalar) foreach (var z in Seviyeler) PlayerPrefs.DeleteKey("Rekor_" + h + "_Zafer_" + z);
        Tecrube(2400);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sakla(string k) { eskiAnahtar[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : int.MinValue; }
    static void GeriYaz()
    {
        foreach (var kv in eskiAnahtar) { if (kv.Value == int.MinValue) PlayerPrefs.DeleteKey(kv.Key); else PlayerPrefs.SetInt(kv.Key, kv.Value); }
        PlayerPrefs.Save();
    }
    static void Tecrube(int t) { PlayerPrefs.SetInt("Toplam_Oldurme", t); PlayerPrefs.Save(); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 50) { adimBas = kare; Kur(); Plan(); return; }
            if (kare < 50) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 900) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        GeriYaz();
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    // kamera hedef dokusu kalıcı (geçici takılırsa tuval yeniden kurulur)
    static void Kur(Camera c = null)
    {
        cam = c != null ? c : Camera.main;
        if (cam == null) { cam = new GameObject("RutbeTestKamera").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
        if (rt == null) rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(92));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static AnaMenu Menu => Object.FindObjectOfType<AnaMenu>();
    static T Alan<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);
    static void Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    static Rect Dunya(RectTransform r)
    {
        var c = new Vector3[4]; r.GetWorldCorners(c);
        return Rect.MinMaxRect(c.Min(v => v.x), c.Min(v => v.y), c.Max(v => v.x), c.Max(v => v.y));
    }
    static Rect YaziSiniri(TMP_Text t)
    {
        t.ForceMeshUpdate();
        var b = t.textBounds;
        var tr = t.rectTransform;
        Vector3 a = tr.TransformPoint(b.min), z = tr.TransformPoint(b.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, z.x), Mathf.Min(a.y, z.y), Mathf.Max(a.x, z.x), Mathf.Max(a.y, z.y));
    }

    static void Plan()
    {
        // ---- 1) rozet tabakası: 8 basamak, üç boy + kilitli
        Sonra(5, () =>
        {
            // menünün kendi tuvalinde en üstte (ayrı tuval çizilmedi)
            var kokTuval = Menu.anaPanel.GetComponentInParent<Canvas>().rootCanvas;
            var kv = new GameObject("RozetTabakasi", typeof(RectTransform)) { layer = kokTuval.gameObject.layer };
            kv.transform.SetParent(kokTuval.transform, false);
            kv.transform.SetAsLastSibling();
            var kr = (RectTransform)kv.transform; kr.anchorMin = Vector2.zero; kr.anchorMax = Vector2.one; kr.offsetMin = kr.offsetMax = Vector2.zero;
            var zemin = new GameObject("Zemin", typeof(RectTransform)) { layer = kv.layer }.AddComponent<Image>();
            zemin.transform.SetParent(kv.transform, false);
            var zr = zemin.rectTransform; zr.anchorMin = Vector2.zero; zr.anchorMax = Vector2.one; zr.offsetMin = zr.offsetMax = Vector2.zero;
            zemin.color = new Color(0.08f, 0.09f, 0.105f, 1f);
            for (int b = 0; b < 8; b++)
            {
                float x = -840f + b * 240f;
                var r1 = RutbeRozeti.Kur(kv.transform, b, 148f, new Vector2(x, 280f));
                RutbeRozeti.Kur(kv.transform, b, 62f, new Vector2(x, 100f));
                RutbeRozeti.Kur(kv.transform, b, 38f, new Vector2(x, -10f));
                RutbeRozeti.Kur(kv.transform, b, 28f, new Vector2(x, -80f));
                var kil = RutbeRozeti.Kur(kv.transform, b, 62f, new Vector2(x, -190f));
                kil.Kilitle(true);
                var ks = kil.GetComponent<Image>().sprite;
                Kontrol(ks != null && ks.name.EndsWith("_Kilitli"), $"basamak {b} kilitli: gri doku {(ks != null ? ks.name : "-")}");
                var sp = r1.GetComponent<Image>().sprite;
                var tx = sp != null ? sp.texture : null;
                bool ok = tx != null && tx.width == 128 && tx.height == 148 && tx.mipmapCount > 1;
                Kontrol(ok, $"basamak {b} ({Rutbe.Ad(b)}): doku {(tx != null ? tx.width + "x" + tx.height + " mip " + tx.mipmapCount : "yok")}");
            }
            Kontrol(RutbeRozeti.En > 0.86f && RutbeRozeti.En < 0.87f, "rozet orani 128/148");
        });
        Sonra(4, () => { Cek("01_rozet_tabakasi"); Object.Destroy(GameObject.Find("RozetTabakasi")); });

        // ---- 2) ana menü + sicil, beş rütbede
        foreach (var (tecrube, beklenen) in new[] { (50, 0), (2400, 3), (3600, 4), (8100, 6), (12500, 7) })
        {
            Sonra(6, () =>
            {
                Tecrube(tecrube);
                var m = Menu;
                Cagir(m, "Goster", m.anaPanel);
                Cagir(m, "RutbeGoster");
            });
            Sonra(10, () =>
            {
                var m = Menu;
                var roz = Alan<RutbeRozeti>(m, "rutbeRozet");
                var ad = Alan<TextMeshProUGUI>(m, "rutbeAd");
                Kontrol(Rutbe.Simdiki == beklenen && roz.basamak == beklenen, $"tecrube {tecrube}: rutbe {Rutbe.Ad(Rutbe.Simdiki)} (beklenen {Rutbe.Ad(beklenen)}), ana menu rozeti {roz.basamak}");
                Kontrol(!Dunya((RectTransform)roz.transform).Overlaps(YaziSiniri(ad)), "ana menu: rozet rutbe adina binmiyor");
                Cek($"02_ana_menu_{beklenen}_{Rutbe.Ad(beklenen).Replace(' ', '_')}");
                m.Sicil();
            });
            Sonra(14, () =>
            {
                var m = Menu;
                var rozetler = Alan<RutbeRozeti[]>(m, "basamakRozetleri");
                var adlar = Alan<TextMeshProUGUI[]>(m, "basamakAdlari");
                var esikler = Alan<TextMeshProUGUI[]>(m, "basamakEsikleri");
                var buyuk = Alan<RutbeRozeti>(m, "sicilRozet");
                Kontrol(buyuk.basamak == beklenen, $"sicil buyuk rozet {buyuk.basamak}");
                int kilitli = 0, yanlis = 0;
                for (int i = 0; i < rozetler.Length; i++)
                {
                    bool k = rozetler[i].GetComponent<Image>().color.a < 0.9f;
                    if (k) kilitli++;
                    if (k != (i > beklenen)) yanlis++;
                }
                Kontrol(yanlis == 0, $"sicil merdiveni: kilitli {kilitli} (beklenen {7 - beklenen})");
                Kontrol(esikler[beklenen].text == "ŞİMDİ", $"simdiki basamakta SIMDI: '{esikler[beklenen].text}'");
                Kontrol(beklenen == 7 || esikler[7].text == Rekorlar.Sayi(Rutbe.Basamaklar[7].esik), $"kilitli basamakta esik: '{esikler[7].text}'");
                // satırlar: her rozet kendi adına / eşiğine ve alttaki sıranın rozetine binmiyor
                int binme = 0;
                for (int i = 0; i < rozetler.Length; i++)
                {
                    Rect r = Dunya((RectTransform)rozetler[i].transform);
                    for (int j = 0; j < rozetler.Length; j++)
                    {
                        if (YaziSiniri(adlar[j]).Overlaps(r)) binme++;
                        if (esikler[j].text.Length > 0 && YaziSiniri(esikler[j]).Overlaps(r)) binme++;
                        if (j != i && YaziSiniri(adlar[j]).Overlaps(YaziSiniri(adlar[i]))) binme++;
                    }
                }
                Kontrol(binme == 0, "sicil merdiveni: rozet / ad / esik binmesi " + binme);
                var hesap = GameObject.Find("RutbeHesap")?.GetComponent<TextMeshProUGUI>();
                Kontrol(hesap != null && hesap.textInfo.lineCount <= 1, "tecrube hesap satiri tek satir");
                Cek($"03_sicil_{beklenen}_{Rutbe.Ad(beklenen).Replace(' ', '_')}");
            });
        }

        // ---- 3) bitiş paneli terfisi (Karantina; GAZİ)
        Sonra(4, () => { Tecrube(3600); SceneManager.LoadScene("KarantinaSokagi"); });
        Kosulla(60, () => GameManager.Instance != null && GameManager.Instance.EnemyCounter != null, () => { });
        Sonra(30, () =>
        {
            var gm = GameManager.Instance;
            Kur(gm.benimCam);
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
            gm.enabled = false;
            BitisPaneli.Goster(gm, true, 5, 5, 312, 655, 14, "EN İYİ SÜRE", "10:55", false, 82, "YENİ RÜTBE: " + Rutbe.Ad(Rutbe.Simdiki));
            panelBas = Time.unscaledTime;
        });
        // damga sırasında (0.85 sn gecikme, 0.2 sn iniş) ve oturunca
        Kosulla(1, () => Time.unscaledTime - panelBas > 0.95f, () => Cek("04a_terfi_damga"));
        Kosulla(1, () => Time.unscaledTime - panelBas > 2.4f, () =>
        {
            var panel = GameObject.Find("BitisPaneli");
            var roz = panel != null ? panel.GetComponentInChildren<RutbeRozeti>() : null;
            var yazi = panel != null ? panel.transform.Find("Terfi")?.GetComponent<TextMeshProUGUI>() : null;
            var etiket = panel != null ? panel.transform.Find("Etiket")?.GetComponent<TextMeshProUGUI>() : null;
            Kontrol(roz != null && roz.basamak == 4 && Mathf.Abs(roz.transform.localScale.x - 1f) < 0.01f, $"terfi rozeti GAZI, oturdu (olcek {(roz != null ? roz.transform.localScale.x : -1f):F2})");
            Kontrol(yazi != null && yazi.text.Contains("GAZİ") && yazi.color.a > 0.95f, "TERFI yazisi gorunur: " + (yazi != null ? yazi.text : "-"));
            if (roz != null && yazi != null && etiket != null)
            {
                Rect r = Dunya((RectTransform)roz.transform), y = YaziSiniri(yazi), e = YaziSiniri(etiket);
                Kontrol(!r.Overlaps(y) && !y.Overlaps(e), "terfi: rozet / yazi / ZAFER etiketi binmiyor");
                Kontrol(r.yMax <= Dunya((RectTransform)panel.transform).yMax, "terfi rozeti ekranin icinde");
            }
            Cek("04b_terfi");
        });
    }
}
