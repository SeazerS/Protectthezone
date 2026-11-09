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

// GECICI (sadece kopyada, ses kapali): arayuz panellerini farkli ekran oranlarinda cizip yazi / dugme cakismasi arar.
// -utOut <klasor> -utSahne <yol>
public static class UiTarama
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIsKaresi;
    static readonly Vector2Int[] Cozunurluk = { new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), new Vector2Int(1280, 1024), new Vector2Int(2560, 1080) };
    static Camera cam;
    static GameManager gm;
    static AnaMenu menu;
    static int bulgu;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-utOut") ?? "X:/ui";
        sahne = Arg("-utSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        // giriş sinematiği oynamasın: HUD görünsün
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // panel hiyerarsisi dokumu (Play'siz)
    public static void Dok()
    {
        cikti = Arg("-utOut") ?? "X:/ui_dok";
        Directory.CreateDirectory(cikti);
        foreach (var s in new[] { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" })
        {
            EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
            var g = Object.FindObjectOfType<GameManager>(true);
            L("### " + s);
            foreach (var p in new[] { g.SettingsPanel, g.PausePanel, g.GameOverPanel, g.WinPanel })
                if (p != null) DokYaz(p.transform, 0);
        }
        EditorApplication.Exit(0);
    }

    static void DokYaz(Transform t, int d)
    {
        var r = t as RectTransform;
        var gr = t.GetComponent<Graphic>();
        L(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " [KAPALI]") +
          (r != null ? $" ap{r.anchoredPosition} sd{r.sizeDelta} an{r.anchorMin}-{r.anchorMax}" : "") +
          (gr != null ? $" {gr.GetType().Name} a{gr.color.a:F2}" + (gr.enabled ? "" : " [pasif]") : ""));
        if (d < 2) foreach (Transform c in t) DokYaz(c, d + 1);
    }

    static void Sonra(int bekle, Action a) { sonIsKaresi += bekle; isler.Add((sonIsKaresi, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            // gerçek zamanlı beklemede sayaç durur (bitiş kartı unscaledTime ile oynuyor)
            if (DateTime.Now < bekleBitis) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 60; return; }
            if (kare == 60) { Kur(); return; }
            if (kare < 60) return;
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i);
                i--;
                a();
                if (DateTime.Now < bekleBitis) break;
            }
            if (isler.Count == 0) Bitir(0);
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    static void Kur()
    {
        sonIsKaresi = kare;
        gm = Object.FindObjectOfType<GameManager>(true);
        menu = Object.FindObjectOfType<AnaMenu>(true);
        cam = gm != null && gm.benimCam != null ? gm.benimCam : Camera.main;
        if (cam == null) cam = Object.FindObjectsOfType<Camera>().FirstOrDefault();
        L($"sahne {sahne}, kamera {(cam != null ? cam.name : "YOK")}");
        foreach (var c in Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas))
        {
            var s = c.GetComponent<CanvasScaler>();
            L($"  kanvas {c.name}: {c.renderMode}, sira {c.sortingOrder}" + (s != null ? $", olcek {s.uiScaleMode} ref {s.referenceResolution} eslesme {s.matchWidthOrHeight}" : ""));
        }
        if (menu != null) MenuPlani();
        else if (gm != null) OyunPlani();
        Sonra(3, () => L($"bitti: {bulgu} bulgu"));
    }

    static void OyunPlani()
    {
        Transform[] Hud() => Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas).Select(c => c.transform).ToArray();
        Sonra(60, () => { });
        Cizimler("1_hud", Hud, true);
        Sonra(2, () => Cagir(gm, "PauseGame"));
        Cizimler("2_duraklatma", () => new[] { gm.PausePanel.transform }, false);
        Sonra(2, () =>
        {
            var b = DugmeBul(gm.PausePanel, "AYAR");
            L("duraklatma > ayarlar dugmesi: " + (b != null ? b.name : "yok"));
            if (b != null) b.onClick.Invoke(); else gm.Settings();
        });
        Cizimler("3_ayarlar", () => new[] { gm.SettingsPanel.transform }, false);
        Sonra(2, () =>
        {
            var b = DugmeBul(gm.SettingsPanel, "KAPAT");
            if (b != null) b.onClick.Invoke(); else gm.CloseSettings();
            gm.ResumePanel();
        });
        Sonra(2, () =>
        {
            // bitiş kartında yankı satırı da görünsün
            YankiProtokolu.KosuYanki = 3; YankiProtokolu.KosuIsabet = 41; YankiProtokolu.KosuOldurme = 12; YankiProtokolu.KosuRezonans = 47f;
            Cagir(gm, "GameOver");
        });
        Sonra(2, () => bekleBitis = DateTime.Now.AddSeconds(2.5));
        Cizimler("4_kaybettin", () => new[] { Object.FindObjectOfType<BitisPaneli>().transform }, false);
        Sonra(2, () =>
        {
            var b = Object.FindObjectOfType<BitisPaneli>().GetComponentsInChildren<Button>().FirstOrDefault(x => x.name.Contains("AYARLAR"));
            b?.onClick.Invoke();
        });
        Cizimler("4b_kaybettin_ayarlar", () => new[] { gm.SettingsPanel.transform }, false);
        Sonra(2, () =>
        {
            gm.CloseSettings();
            Object.Destroy(Object.FindObjectOfType<BitisPaneli>().gameObject);
            typeof(GameManager).GetField("oyunBittiMi", Ozel)?.SetValue(gm, false);
            Cagir(gm, "WinGame");
        });
        Sonra(2, () => bekleBitis = DateTime.Now.AddSeconds(2.5));
        Cizimler("5_kazandin", () => new[] { Object.FindObjectOfType<BitisPaneli>().transform }, false);
    }

    static DateTime bekleBitis = DateTime.MinValue;

    static void MenuPlani()
    {
        // başlık, alt yazı ve yankı satırı otursun
        Sonra(220, () => menu.Geri());
        Cizimler("1_ana", () => new[] { menu.anaPanel.transform }, false);
        Sonra(2, () => menu.Oyna());
        Cizimler("2_harita", () => new[] { menu.haritaPanel.transform }, false);
        Sonra(2, () => menu.Ayarlar());
        Cizimler("3_ayarlar", () => new[] { menu.ayarlarPanel.transform }, false);
        Sonra(2, () => menu.NasilOynanir());
        Cizimler("4_nasil", () => new[] { menu.nasilPanel.transform }, false);
        Sonra(2, () => typeof(YankiMenuSayfasi).GetMethod("Degistir", Ozel)?.Invoke(menu.nasilPanel.GetComponent<YankiMenuSayfasi>(), null));
        Cizimler("4b_yanki_sayfasi", () => new[] { menu.nasilPanel.transform }, false);
        Sonra(2, () => typeof(AnaMenu).GetMethod("Goster", Ozel)?.Invoke(menu, new object[] { menu.yuklemePanel }));
        Cizimler("5_yukleme", () => new[] { menu.yuklemePanel.transform }, false);
    }

    static void Cagir(object o, string ad) => o.GetType().GetMethod(ad, Ozel)?.Invoke(o, null);

    static Button DugmeBul(GameObject panel, string yazi) => panel == null ? null : panel.GetComponentsInChildren<Button>(true)
        .FirstOrDefault(b => b.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.ToUpperInvariant().Contains(yazi)));

    static void Cizimler(string ad, Func<Transform[]> kapsam, bool panelleriAtla)
    {
        foreach (var r in Cozunurluk)
        {
            var rr = r;
            Sonra(1, () => Hazirla(rr));
            Sonra(3, () =>
            {
                cam.nearClipPlane = 0.05f;
                Canvas.ForceUpdateCanvases();
                Denetle(ad, rr, kapsam(), panelleriAtla);
                Ciz(ad + "_" + rr.x + "x" + rr.y);
                Birak();
            });
        }
    }

    static RenderTexture rt;
    static Texture2D tex;
    static RenderTexture eskiHedef;
    static int eskiMaske;
    static float eskiYakin;
    static readonly List<(Canvas c, RenderMode m, Camera w, float p)> eskiKanvas = new List<(Canvas, RenderMode, Camera, float)>();

    static void Hazirla(Vector2Int r)
    {
        rt = new RenderTexture(r.x, r.y, 24);
        tex = new Texture2D(r.x, r.y, TextureFormat.RGB24, false);
        eskiHedef = cam.targetTexture;
        eskiMaske = cam.cullingMask;
        eskiYakin = cam.nearClipPlane;
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        eskiKanvas.Clear();
        foreach (var c in Object.FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            eskiKanvas.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 0.3f;
        }
    }

    static void Birak()
    {
        foreach (var (c, m, w, p) in eskiKanvas)
        {
            if (c == null) continue;
            c.renderMode = m;
            c.worldCamera = w;
            c.planeDistance = p;
        }
        cam.targetTexture = eskiHedef;
        cam.cullingMask = eskiMaske;
        cam.nearClipPlane = eskiYakin;
        Object.Destroy(rt);
        Object.Destroy(tex);
    }

    static void Ciz(string ad)
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static float Gorunurluk(Graphic g)
    {
        float a = g.color.a * g.canvasRenderer.GetAlpha();
        foreach (var grup in g.GetComponentsInParent<CanvasGroup>())
        {
            a *= grup.alpha;
            if (grup.ignoreParentGroups) break;
        }
        return a;
    }

    static Rect Ekran(Vector3[] k)
    {
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, k[0]), b = a;
        for (int i = 1; i < k.Length; i++)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, k[i]);
            a = Vector2.Min(a, p);
            b = Vector2.Max(b, p);
        }
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    static Rect Kutu(RectTransform r)
    {
        var k = new Vector3[4];
        r.GetWorldCorners(k);
        return Ekran(k);
    }

    static Rect YaziKutusu(TMP_Text t)
    {
        Bounds b = t.textBounds;
        var tr = t.transform;
        return Ekran(new[]
        {
            tr.TransformPoint(new Vector3(b.min.x, b.min.y)), tr.TransformPoint(new Vector3(b.max.x, b.min.y)),
            tr.TransformPoint(new Vector3(b.min.x, b.max.y)), tr.TransformPoint(new Vector3(b.max.x, b.max.y)),
        });
    }

    static Rect Kesisim(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

    static string Yol(Transform t)
    {
        var p = new List<string>();
        for (int i = 0; i < 3 && t != null; i++, t = t.parent) p.Insert(0, t.name);
        return string.Join("/", p);
    }

    static string Kisa(string s) { s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "").Replace("\n", " "); return s.Length > 28 ? s.Substring(0, 28) + "…" : s; }

    static void Bul(string s) { bulgu++; L("  ! " + s); }

    static bool Ata(Transform a, Transform b) => a.IsChildOf(b) || b.IsChildOf(a);

    static void Denetle(string ad, Vector2Int r, Transform[] kapsam, bool panelleriAtla)
    {
        L($"{ad} {r.x}x{r.y}");
        var atla = new HashSet<Transform>();
        if (panelleriAtla && gm != null)
            foreach (var p in new[] { gm.PausePanel, gm.SettingsPanel, gm.GameOverPanel, gm.WinPanel }) if (p != null) atla.Add(p.transform);
        bool Atlanir(Transform t) => atla.Any(p => t.IsChildOf(p));

        var yazilar = new List<(TMP_Text t, Rect k)>();
        var kutular = new List<(Selectable s, Rect k)>();
        foreach (var kok in kapsam)
        {
            if (kok == null || !kok.gameObject.activeInHierarchy) continue;
            foreach (var t in kok.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || Gorunurluk(t) < 0.05f || Atlanir(t.transform)) continue;
                t.ForceMeshUpdate();
                if (t.textInfo.characterCount == 0) continue;
                Rect k = YaziKutusu(t);
                if (k.width < 1f || k.height < 1f) continue;
                if (yazilar.Any(y => y.t == t)) continue;
                yazilar.Add((t, k));
                Rect kendi = Kutu(t.rectTransform);
                float tasma = Mathf.Max(kendi.xMin - k.xMin, k.xMax - kendi.xMax);
                if (tasma > 3f) Bul($"TASMA '{Yol(t.transform)}' ({Kisa(t.text)}) kutusundan {tasma:F0} px tasiyor");
                if (k.xMin < -1f || k.yMin < -1f || k.xMax > r.x + 1f || k.yMax > r.y + 1f) Bul($"EKRAN DISI '{Yol(t.transform)}' ({Kisa(t.text)}) {k}");
            }
            foreach (var s in kok.GetComponentsInChildren<Selectable>(false))
            {
                if (!s.isActiveAndEnabled || Atlanir(s.transform) || kutular.Any(x => x.s == s)) continue;
                if (s.targetGraphic != null && Gorunurluk(s.targetGraphic) < 0.05f) continue;
                kutular.Add((s, Kutu((RectTransform)s.transform)));
            }
        }
        foreach (var (t, k) in yazilar)
            foreach (var (s, b) in kutular)
            {
                if (t.transform.IsChildOf(s.transform)) continue;
                Rect x = Kesisim(k, b);
                if (x.width > 2f && x.height > 2f) Bul($"YAZI-DUGME '{Yol(t.transform)}' ({Kisa(t.text)}) ust uste '{Yol(s.transform)}' {x.width:F0}x{x.height:F0} px");
            }
        for (int i = 0; i < yazilar.Count; i++)
            for (int j = i + 1; j < yazilar.Count; j++)
            {
                if (Ata(yazilar[i].t.transform, yazilar[j].t.transform)) continue;
                Rect x = Kesisim(yazilar[i].k, yazilar[j].k);
                if (x.width > 2f && x.height > 2f) Bul($"YAZI-YAZI '{Yol(yazilar[i].t.transform)}' ({Kisa(yazilar[i].t.text)}) ust uste '{Yol(yazilar[j].t.transform)}' ({Kisa(yazilar[j].t.text)}) {x.width:F0}x{x.height:F0} px");
            }
        for (int i = 0; i < kutular.Count; i++)
            for (int j = i + 1; j < kutular.Count; j++)
            {
                if (Ata(kutular[i].s.transform, kutular[j].s.transform)) continue;
                Rect x = Kesisim(kutular[i].k, kutular[j].k);
                if (x.width > 2f && x.height > 2f) Bul($"DUGME-DUGME '{Yol(kutular[i].s.transform)}' ust uste '{Yol(kutular[j].s.transform)}' {x.width:F0}x{x.height:F0} px");
            }
        foreach (var (s, b) in kutular)
            if (b.xMin < -1f || b.yMin < -1f || b.xMax > r.x + 1f || b.yMax > r.y + 1f) Bul($"EKRAN DISI dugme '{Yol(s.transform)}' {b}");
    }

    static void Bitir(int kod)
    {
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(kod);
    }
}
