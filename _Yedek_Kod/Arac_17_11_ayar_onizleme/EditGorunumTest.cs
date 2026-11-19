using System;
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

// GECICI (sadece kopyada, ses kapali): PLAY'E GIRMEDEN (duzenleme modu) sahnenin Game gorunumunde ne gorundugunu verir.
// Sahneyi acar, istenen paneli acar, tuvali gecici kamerayla cizer, kare + yazi tasma olcumu alir. Sahneyi KAYDETMEZ.
// -egOut <klasor> -egSahne <yol> -egPanel ayar|ana|harita|nasil|esc -egBoyutlar "1920x1080,1280x720" -egEtiket <ad>
// -egOnizleme 1 -egPanelAdi "Ana,Harita,Sicil,Ayarlar,Nasil,Yukleme"   (MenuOnizleme: onizleme kopyasi, asil tuvale dokunmadigini da dogrular)
public static class EditGorunumTest
{
    static string cikti, etiket;
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    // asil tuvalin her RectTransform'u: konum, boy, aktiflik, renk, yazi
    static string Imza(Transform kok)
    {
        var s = new StringBuilder();
        // kok tuvalin kendi dikdortgeni kameraya / hedef dokuya gore degisir: atla
        foreach (var rt in kok.GetComponentsInChildren<RectTransform>(true).Skip(1))
        {
            s.Append(rt.name).Append('|').Append(rt.gameObject.activeSelf).Append('|').Append(rt.anchoredPosition.ToString("F2")).Append('|').Append(rt.sizeDelta.ToString("F2"));
            var g = rt.GetComponent<Graphic>(); if (g != null) s.Append('|').Append(g.color.ToString("F3"));
            var t = rt.GetComponent<TMP_Text>(); if (t != null) s.Append('|').Append(t.text);
            s.Append('|').Append(rt.GetComponents<Component>().Length).Append('\n');
        }
        return s.ToString();
    }

    public static void Run()
    {
        try
        {
            cikti = Arg("-egOut") ?? "E:/ptz_out/edit";
            Directory.CreateDirectory(cikti);
            string sahne = Arg("-egSahne") ?? "Assets/Scenes/AnaMenu.unity";
            string panel = Arg("-egPanel") ?? "ayar";
            etiket = Arg("-egEtiket") ?? "e";
            var boyutlar = (Arg("-egBoyutlar") ?? "1920x1080").Split(',').Select(s => { var p = s.Split('x'); return (w: int.Parse(p[0]), h: int.Parse(p[1])); }).ToArray();
            var sc = EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            L("sahne acildi (duzenleme modu): " + sc.name + " play=" + EditorApplication.isPlaying + " kirli=" + sc.isDirty);

            GameObject hedef = null;
            var am = Object.FindObjectOfType<AnaMenu>(true);
            var gm = Object.FindObjectOfType<GameManager>(true);
            if (panel == "ayar") hedef = am != null ? am.ayarlarPanel : gm != null ? gm.SettingsPanel : null;
            if (panel == "ana" && am != null) hedef = am.anaPanel;
            if (panel == "harita" && am != null) hedef = am.haritaPanel;
            if (panel == "nasil" && am != null) hedef = am.nasilPanel;
            if (panel == "esc" && gm != null) hedef = gm.PausePanel;

            var cam = new GameObject("EditTestKamera").AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = -1;
            int n = 0;

            if (Arg("-egOnizleme") == "1")
            {
                var tip = Type.GetType("MenuOnizleme, Assembly-CSharp-Editor");
                if (tip == null) { L("MenuOnizleme tipi yok"); EditorApplication.Exit(2); return; }
                var goster = tip.GetMethod("Goster", BindingFlags.Static | BindingFlags.Public);
                var kaldir = tip.GetMethod("Kaldir", BindingFlags.Static | BindingFlags.Public);
                Transform asilKok = am.anaPanel.GetComponentInParent<Canvas>().rootCanvas.transform;
                string imzaOnce = Imza(asilKok);
                bool kirliOnce = sc.isDirty;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var paneller = (Arg("-egPanelAdi") ?? "Ana").Split(',');
                bool ilk = true;
                // sahne acilinca otomatik kurulum (Oto) calisiyor mu
                var acikOzellik = tip.GetProperty("Acik", BindingFlags.Static | BindingFlags.Public);
                tip.GetMethod("Oto", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                L("Oto sonrasi onizleme acik: " + acikOzellik.GetValue(null));
                // Play'e girerken kaldirilir
                tip.GetMethod("PlayDegisti", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { PlayModeStateChange.ExitingEditMode });
                L("ExitingEditMode sonrasi onizleme acik: " + acikOzellik.GetValue(null) + ", kalinti: " + (GameObject.Find("[ONIZLEME - kaydedilmez] Menu") != null));
                // kodlar yeniden derlenince statik alanlar bosalir ama nesneler kalir: kalintiyi adiyla bulup silmeli
                goster.Invoke(null, new object[] { "Ana" });
                foreach (var ad in new[] { "kok", "menuGo", "menu" }) tip.GetField(ad, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
                L("domain yeniden yukleme benzetimi: kalinti once " + (GameObject.Find("[ONIZLEME - kaydedilmez] Menu") != null));
                kaldir.Invoke(null, null);
                L("  Kaldir sonrasi kalinti: " + (GameObject.Find("[ONIZLEME - kaydedilmez] Menu") != null || GameObject.Find("[ONIZLEME] AnaMenu") != null));
                foreach (var pa in paneller)
                {
                    // "NasilYanki": nasil oynanir panelinin ikinci sayfasi (yanki protokolu)
                    bool yankiSayfasi = pa == "NasilYanki";
                    goster.Invoke(null, new object[] { yankiSayfasi ? "Nasil" : pa });
                    if (ilk) { L($"onizleme ilk kurulum {sw.ElapsedMilliseconds} ms, sahne kirli: {kirliOnce} -> {sc.isDirty}"); ilk = false; }
                    var klon = GameObject.Find("[ONIZLEME - kaydedilmez] Menu");
                    if (klon == null) { L("onizleme kopyasi yok!"); EditorApplication.Exit(2); return; }
                    if (yankiSayfasi)
                    {
                        var ys = klon.GetComponentInChildren<YankiMenuSayfasi>(true);
                        typeof(YankiMenuSayfasi).GetMethod("Goster", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ys, new object[] { true });
                    }
                    // asil tuval ve onizleme tuvali ekranda: kamera icin ikisini de bagla (DontSave nesneleri FindObjectsOfType gormez)
                    foreach (var cv in Resources.FindObjectsOfTypeAll<Canvas>())
                    {
                        if (cv == null || !cv.gameObject.scene.IsValid() || EditorUtility.IsPersistent(cv) || !cv.isRootCanvas) continue;
                        cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 5f;
                    }
                    n = Cek(cam, boyutlar, n, pa, klon);
                }
                // kapat: asil tuval degismemis olmali, kalinti kalmamali
                // (kamera ayari testin kendi isi: asil tuvali eski haline getir)
                kaldir.Invoke(null, null);
                bool kalinti = Resources.FindObjectsOfTypeAll<GameObject>().Any(g => g != null && g.scene.IsValid() && g.name.StartsWith("[ONIZLEME"));
                L("kaldirinca kalinti: " + (kalinti ? "VAR (SORUN)" : "yok") + ", kirli: " + sc.isDirty);
                // asil tuvalin test kamerasina baglanmasi imzayi etkilemez (renderMode imzada yok)
                string imzaSonra = Imza(asilKok);
                L("asil tuval imzasi onizlemeden once/sonra: " + (imzaOnce == imzaSonra ? "AYNI" : "FARKLI (SORUN)"));
                if (imzaOnce != imzaSonra)
                {
                    var a = imzaOnce.Split('\n'); var b = imzaSonra.Split('\n');
                    for (int i = 0; i < Math.Min(a.Length, b.Length) && i < 100000; i++) if (a[i] != b[i]) { L("  ilk fark: " + a[i] + "  =>  " + b[i]); break; }
                    if (a.Length != b.Length) L($"  satir sayisi {a.Length} -> {b.Length}");
                }
            }
            else
            {
                if (am != null) foreach (var p in new[] { am.anaPanel, am.haritaPanel, am.ayarlarPanel, am.nasilPanel, am.yuklemePanel }) if (p != null) p.SetActive(p == hedef);
                if (gm != null && hedef != null) hedef.SetActive(true);
                foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
                {
                    if (!cv.isRootCanvas) continue;
                    cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 5f;
                }
                n = Cek(cam, boyutlar, n, "", hedef != null ? hedef.gameObject : null);
            }
            L("BITTI");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.Exit(3); }
    }

    static int Cek(Camera cam, (int w, int h)[] boyutlar, int n, string panelAdi, GameObject tasmaKok)
    {
        foreach (var (w, h) in boyutlar)
        {
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            foreach (var t in Object.FindObjectsOfType<TextMeshProUGUI>()) t.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
            string ad = $"{etiket}{(panelAdi != "" ? "_" + panelAdi : "")}_{w}x{h}";
            if (tasmaKok != null) Tasma(tasmaKok, ad);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, $"{n++:00}_{ad}.jpg"), tex.EncodeToJPG(90));
            Object.DestroyImmediate(tex); rt.Release();
        }
        return n;
    }

    static string Yol(Transform t, Transform kok)
    {
        string s = t.name;
        while (t.parent != null && t.parent != kok) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // panelin govdesine ve yazinin kendi kutusuna gore tasma (onizleme icin tum tuval: kopyadaki aktif panel)
    static void Tasma(GameObject kok, string ad)
    {
        // onizleme kopyasinda aktif paneli bul: kok tuvalse govdesi aktif olan ilk panel
        Transform panel = kok.transform;
        if (kok.GetComponent<Canvas>() != null)
        {
            var aktif = kok.GetComponent<RectTransform>().Cast<Transform>().Where(c => c.gameObject.activeSelf && c.Find("Govde") != null).ToList();
            if (aktif.Count == 0) { L($"[{ad}] govdeli aktif panel yok (ana panel)"); return; }
            panel = aktif[0];
        }
        var govde = panel.Find("Govde") as RectTransform;
        RectTransform sinir = govde != null ? govde : (RectTransform)panel;
        var sk = new Vector3[4]; sinir.GetWorldCorners(sk);
        Rect sr = Rect.MinMaxRect(sk[0].x, sk[0].y, sk[2].x, sk[2].y);
        int tasan = 0, say = 0;
        foreach (var t in panel.GetComponentsInChildren<TextMeshProUGUI>(false))
        {
            if (string.IsNullOrWhiteSpace(t.text)) continue;
            say++;
            t.ForceMeshUpdate();
            var b = t.textBounds;
            Vector3 d0 = t.transform.TransformPoint(b.min), d1 = t.transform.TransformPoint(b.max);
            var k = new Vector3[4]; t.rectTransform.GetWorldCorners(k);
            bool kutudan = d0.x < k[0].x - 0.5f || d1.x > k[2].x + 0.5f || d0.y < k[0].y - 0.5f || d1.y > k[2].y + 0.5f;
            bool govdeden = d0.x < sr.xMin || d1.x > sr.xMax || d0.y < sr.yMin || d1.y > sr.yMax;
            if (kutudan || govdeden)
            {
                tasan++;
                L($"  TASMA [{ad}] {Yol(t.transform, panel)} '{t.text.Replace("\n", " / ")}' boyut {t.fontSize}{(t.enableAutoSizing ? " auto" : "")} kutu {t.rectTransform.rect.size} yazi {b.size.x:F0}x{b.size.y:F0} {(kutudan ? "KUTUDAN " : "")}{(govdeden ? "GOVDEDEN" : "")}");
            }
        }
        L($"[{ad}] panel {panel.name}: yazi {say}, tasan {tasan}");
    }
}
