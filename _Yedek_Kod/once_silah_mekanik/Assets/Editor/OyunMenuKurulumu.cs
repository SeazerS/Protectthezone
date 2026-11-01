using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Ana menu + savunma noktalarinin belirginlestirilmesi (her adim tekrar calistirilabilir):
//  1) Gorseller: jenerator simgesi, isaret oku / rozeti, yere serilen tehlike seridi, doner lamba malzemeleri ->
//     Assets/Resources/SavunmaGorselleri.asset (SavunmaNoktasi ve SavunmaIsaretleri calisma aninda okur).
//  2) SampleScene: ESC ve oyun sonu panellerine ANA MENU dugmesi, ayarlara Grafik Kalitesi satiri, savunma cubugunun
//     yanina jenerator simgesi, gorev metni / cubuk etiketi. AttackPoint prefabina ad (ELEKTRIK KUTUSU).
//     (KarantinaSokagi sahnesi bu Canvas'i SampleScene'den kopyalar; kendi metinlerini kendi kurar.)
//  3) Assets/Scenes/AnaMenu.unity: OYNA (harita secimi + yukleme), AYARLAR, NASIL OYNANIR, CIKIS.
//  4) Build Settings: AnaMenu (0), KarantinaSokagi, SampleScene.
public static class OyunMenuKurulumu
{
    const string SampleScene = "Assets/Scenes/SampleScene.unity";
    const string KarantinaSahnesi = "Assets/KarantinaSokagi/KarantinaSokagi.unity";
    const string MenuSahnesi = "Assets/Scenes/AnaMenu.unity";
    const string UiKlasor = "Assets/Images/UI_Yeni";
    const string MenuKlasor = "Assets/Images/Menu";
    const string SavunmaKlasor = "Assets/Images/Savunma";
    const string FontYolu = "Assets/Font/RussoOne TR SDF.asset";
    const string MenuMuzikYolu = "Assets/Audio/Uretilen/menu_muzik.wav";

    // UI paleti (oyundaki Canvas ile ayni)
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Koyu = new Color32(0x0A, 0x11, 0x16, 0xFF);
    static readonly Color Gri = new Color32(0x38, 0x44, 0x54, 0xFF);
    static readonly Color Zemin = new Color32(0x19, 0x21, 0x2B, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Menu] " + s); }

    [MenuItem("Oyun/Menu ve Savunma/Hepsini kur")]
    public static void HepsiniKurMenu()
    {
        if (!EditorUtility.DisplayDialog("Menu ve savunma kurulumu",
            "SampleScene (ESC / oyun sonu / ayarlar panelleri, savunma cubugu simgesi), AttackPoint prefabi guncellenecek; " +
            "Assets/Scenes/AnaMenu.unity olusturulacak, Build Settings ayarlanacak.\nYedek: proje kokunde _Yedek_Kod/once_menu_savunma",
            "Kur", "Vazgec")) return;
        HepsiniKur();
    }

    public static void HepsiniKurBatch()
    {
        string cikti = Arg("-menuOut") ?? "MenuRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            HepsiniKur();
            File.WriteAllText(Path.Combine(cikti, "menu_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    // Sadece menu sahnesini yeniden kurar (arka plan / harita resimleri degisince).
    public static void SadeceMenuBatch()
    {
        string cikti = Arg("-menuOut") ?? "MenuRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            log.Clear();
            Gorseller();
            MenuSahnesiKur();
            File.WriteAllText(Path.Combine(cikti, "menu_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static string Arg(string ad)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, ad);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    public static void HepsiniKur()
    {
        log.Clear();
        var gorsel = Gorseller();
        AttackPointAdi();
        SampleSceneDuzenle(gorsel);
        MenuSahnesiKur();
        BuildAyarlari();
        AssetDatabase.SaveAssets();
        L("TAMAM");
    }

    // ================================================================ 1) gorseller
    static SavunmaGorselleri Gorseller()
    {
        foreach (var ad in new[] { "icon_jenerator", "isaret_ok", "ui_circle_stroke", "isaret_uc" }) SpriteAyari(UiKlasor + "/" + ad + ".png", false);
        foreach (var ad in new[] { "menu_sol_karartma", "menu_vinyet", "menu_arkaplan", "harita_karantina", "harita_sehir" }) SpriteAyari(MenuKlasor + "/" + ad + ".png", true);
        string zeminDoku = SavunmaKlasor + "/savunma_zemin_rgba.png";
        var ti = AssetImporter.GetAtPath(zeminDoku) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
            ti.SaveAndReimport();
        }
        foreach (var ad in new[] { "ui_uzerine", "ui_onay" })
        {
            var ai = AssetImporter.GetAtPath("Assets/Audio/Uretilen/" + ad + ".wav") as AudioImporter;
            if (ai == null) continue;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.PCM;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }

        var zemin = Malzeme(SavunmaKlasor + "/Savunma_Zemin.mat", "Universal Render Pipeline/Lit", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(zeminDoku));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            // "speküleri koru" acikken URP onceden carpilmis alfaya geciyor: seridin seffaf kenari beyaz cizilirdi
            m.SetFloat("_BlendModePreserveSpecular", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.18f);
            m.SetFloat("_Metallic", 0f);
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        });
        var govde = Malzeme(SavunmaKlasor + "/Savunma_Lamba_Govde.mat", "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_BaseColor", new Color(0.11f, 0.11f, 0.12f));
            m.SetFloat("_Metallic", 0.6f);
            m.SetFloat("_Smoothness", 0.42f);
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
        });
        var cam = Malzeme(SavunmaKlasor + "/Savunma_Lamba_Cam.mat", "Universal Render Pipeline/Unlit", m =>
        {
            m.SetColor("_BaseColor", new Color(1f, 0.52f, 0.08f));
        });

        string yol = "Assets/Resources/SavunmaGorselleri.asset";
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        var g = AssetDatabase.LoadAssetAtPath<SavunmaGorselleri>(yol);
        if (g == null) { g = ScriptableObject.CreateInstance<SavunmaGorselleri>(); AssetDatabase.CreateAsset(g, yol); }
        g.ikon = Sprite(UiKlasor + "/icon_jenerator.png");
        g.rozet = Sprite(UiKlasor + "/ui_circle.png");
        g.rozetCerceve = Sprite(UiKlasor + "/ui_circle_stroke.png");
        g.ok = Sprite(UiKlasor + "/isaret_ok.png");
        g.uc = Sprite(UiKlasor + "/isaret_uc.png");
        g.zeminMalzemesi = zemin;
        g.lambaGovdeMalzemesi = govde;
        g.lambaCamMalzemesi = cam;
        EditorUtility.SetDirty(g);
        AssetDatabase.SaveAssets();
        L("Savunma gorselleri: " + yol + (g.ikon == null ? " (UYARI: simge yok)" : ""));
        return g;
    }

    static void SpriteAyari(string yol, bool buyuk)
    {
        var ti = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = buyuk ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = buyuk ? 2048 : 512;
        ti.SaveAndReimport();
    }

    static Sprite Sprite(string yol) => AssetDatabase.LoadAssetAtPath<Sprite>(yol);

    static Material Malzeme(string yol, string shader, Action<Material> ayarla)
    {
        var sh = Shader.Find(shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh;
        ayarla(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================================================================ 2) SampleScene + AttackPoint
    static void AttackPointAdi()
    {
        const string yol = "Assets/Prefab/Other/AttackPoint.prefab";
        var kok = PrefabUtility.LoadPrefabContents(yol);
        var sn = kok.GetComponentInChildren<SavunmaNoktasi>(true);
        if (sn != null)
        {
            sn.ad = "ELEKTRİK KUTUSU";
            PrefabUtility.SaveAsPrefabAsset(kok, yol);
            L("AttackPoint.prefab: ad = ELEKTRIK KUTUSU");
        }
        PrefabUtility.UnloadPrefabContents(kok);
    }

    static void SampleSceneDuzenle(SavunmaGorselleri gorsel)
    {
        var sahne = EditorSceneManager.OpenScene(SampleScene, OpenSceneMode.Single);
        OyunUiDuzenle(gorsel, "ELEKTRİK KUTULARINI KORU", "ELEKTRİK KUTULARI");
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
    }

    // Oyun sahnesinin Canvas'i: ANA MENU dugmeleri, Grafik Kalitesi satiri, savunma cubugu simgesi, gorev metinleri.
    public static void OyunUiDuzenle(SavunmaGorselleri gorsel, string gorev, string etiket)
    {
        var gm = Object.FindObjectOfType<GameManager>(true);
        if (gm == null) throw new Exception("GameManager yok");
        var ayar = gm.GetComponent<SettingsManager>();
        var canvas = gm.HealtBar != null ? gm.HealtBar.canvas.rootCanvas : Object.FindObjectOfType<Canvas>(true).rootCanvas;

        // savunma cubugunun yanindaki simge: genel kalkan yerine savunulan sey (jenerator / elektrik: simsekli govde)
        var bar = gm.HealtBar != null ? gm.HealtBar.transform.parent : null;
        var ikon = bar != null ? bar.Find("Image") : null;
        if (ikon != null && ikon.TryGetComponent(out Image ikonResim) && gorsel.ikon != null)
        {
            ikonResim.sprite = gorsel.ikon;
            ikonResim.preserveAspect = true;
            var renk = gm.HealtBar.GetComponent<SavunmaBariRenk>();
            if (renk != null) { renk.ikon = ikonResim; EditorUtility.SetDirty(renk); }
            EditorUtility.SetDirty(ikonResim);
            L("Savunma cubugu simgesi -> icon_jenerator");
        }

        AnaMenuDugmesi(gm.PausePanel != null ? gm.PausePanel.transform : canvas.transform.Find("Pause"), "ResumePanel", gm);
        AnaMenuDugmesi(gm.GameOverPanel != null ? gm.GameOverPanel.transform : canvas.transform.Find("GameOver"), "RestartGame", gm);
        AnaMenuDugmesi(gm.WinPanel != null ? gm.WinPanel.transform : canvas.transform.Find("Win"), "RestartGame", gm);
        if (ayar != null) KaliteSatiri(gm.SettingsPanel != null ? gm.SettingsPanel.transform : canvas.transform.Find("Settings"), ayar);

        gm.gorevMetni = gorev;
        gm.savunmaEtiketi = etiket;
        EditorUtility.SetDirty(gm);
        L("Gorev metni: " + gorev + " / cubuk etiketi: " + etiket);
    }

    // Panelde verilen GameManager metoduna bagli dugme (adlar Turkce karakterli: "Cıkıs" - metotla bulmak saglam).
    static RectTransform MetotDugmesi(Transform panel, string metot)
    {
        foreach (Transform c in panel)
        {
            if (!c.TryGetComponent(out Button b)) continue;
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == metot) return (RectTransform)c;
        }
        return null;
    }

    // CIKIS dugmesinin kopyasi CIKIS'in yerine, CIKIS bir adim asagi; panel asagi dogru bir dugme boyu uzar (ust kenar sabit).
    static void AnaMenuDugmesi(Transform panel, string oncekiMetot, GameManager gm)
    {
        if (panel == null) return;
        if (panel.Find("AnaMenu") != null) { L(panel.name + ": ANA MENU zaten var"); return; }
        var cikis = MetotDugmesi(panel, "ExitGame");
        var onceki = MetotDugmesi(panel, oncekiMetot);
        if (cikis == null || onceki == null) { L("UYARI: " + panel.name + " icin dugme bulunamadi"); return; }
        float adim = cikis.anchoredPosition.y - onceki.anchoredPosition.y;   // negatif (asagi)

        // gorunen kutu: kok sabit boyutluysa kok, kok gerilmis ve govde sabit boyutluysa govde
        var kok = (RectTransform)panel;
        bool kokSabit = kok.anchorMin == kok.anchorMax;
        float pay = -adim;
        if (kokSabit)
        {
            kok.sizeDelta += new Vector2(0f, pay);
            kok.anchoredPosition += new Vector2(0f, -pay * 0.5f);
            foreach (RectTransform c in kok)
                if (c.anchorMin == c.anchorMax) c.anchoredPosition += new Vector2(0f, pay * 0.5f);
        }
        else
        {
            var govde = panel.Find("Govde") as RectTransform;
            if (govde != null && govde.anchorMin == govde.anchorMax)
            {
                govde.sizeDelta += new Vector2(0f, pay);
                govde.anchoredPosition += new Vector2(0f, -pay * 0.5f);
            }
        }

        var yeni = Object.Instantiate(cikis.gameObject, panel).GetComponent<RectTransform>();
        yeni.name = "AnaMenu";
        yeni.SetSiblingIndex(cikis.GetSiblingIndex());
        yeni.anchoredPosition = cikis.anchoredPosition;
        cikis.anchoredPosition += new Vector2(0f, adim);
        var yazi = yeni.GetComponentInChildren<TMP_Text>(true);
        if (yazi != null) yazi.text = "ANA MENÜ";
        var b = yeni.GetComponent<Button>();
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, gm.AnaMenuyeDon);
        EditorUtility.SetDirty(panel.gameObject);
        L(panel.name + ": ANA MENU dugmesi eklendi (panel " + pay + " px uzadi)");
    }

    // Tam Ekran satirinin altina "Grafik Kalitesi   <  YUKSEK  >" satiri (SettingsManager.KaliteOnceki / KaliteSonraki).
    static void KaliteSatiri(Transform panel, SettingsManager ayar)
    {
        if (panel == null) return;
        if (panel.Find("GrafikKalitesi") != null) { L(panel.name + ": Grafik Kalitesi satiri zaten var"); return; }
        var tam = panel.Find("FullScreen") as RectTransform;
        var ust = panel.Find("MouseSensitive") as RectTransform;
        if (tam == null) { L("UYARI: FullScreen satiri yok"); return; }
        float adim = ust != null ? tam.anchoredPosition.y - ust.anchoredPosition.y : -66f;
        var satir = Object.Instantiate(tam.gameObject, panel).GetComponent<RectTransform>();
        satir.name = "GrafikKalitesi";
        satir.SetSiblingIndex(tam.GetSiblingIndex() + 1);
        satir.anchoredPosition = tam.anchoredPosition + new Vector2(0f, adim);
        var etiket = satir.Find("Text (TMP)")?.GetComponent<TMP_Text>();
        if (etiket != null) etiket.text = "Grafik Kalitesi";
        var toggle = satir.Find("Toggle");
        float sagX = toggle != null ? ((RectTransform)toggle).anchoredPosition.x : 300f;
        if (toggle != null) Object.DestroyImmediate(toggle.gameObject);
        var font = etiket != null ? etiket.font : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontYolu);

        var sol = OkDugmesi(satir, "Onceki", "<", new Vector2(sagX - 170f, 0f), font);
        var sag = OkDugmesi(satir, "Sonraki", ">", new Vector2(sagX, 0f), font);
        var deger = YaziOlustur(satir, "Deger", "ULTRA", font, 22f, Metin, new Vector2(sagX - 85f, 0f), new Vector2(130f, 40f), TextAlignmentOptions.Center);
        ayar.kaliteYazi = deger;
        UnityEventTools.AddPersistentListener(sol.onClick, ayar.KaliteOnceki);
        UnityEventTools.AddPersistentListener(sag.onClick, ayar.KaliteSonraki);
        EditorUtility.SetDirty(ayar);
        L(panel.name + ": Grafik Kalitesi satiri eklendi");
    }

    static Button OkDugmesi(Transform ust, string ad, string ok, Vector2 konum, TMP_FontAsset font)
    {
        var rt = Rt(ad, ust, konum, new Vector2(40f, 40f));
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = Sprite(UiKlasor + "/ui_chip.png");
        im.type = Image.Type.Sliced;
        im.color = Zemin;
        var b = rt.gameObject.AddComponent<Button>();
        var renkler = b.colors;
        renkler.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
        renkler.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = renkler;
        var cer = Rt("Cerceve", rt, Vector2.zero, Vector2.zero);
        Gerg(cer);
        var ci = cer.gameObject.AddComponent<Image>();
        ci.sprite = Sprite(UiKlasor + "/ui_chip_stroke.png");
        ci.type = Image.Type.Sliced;
        ci.color = new Color(1f, 1f, 1f, 0.18f);
        ci.raycastTarget = false;
        var y = YaziOlustur(rt, "Text (TMP)", ok, font, 24f, Amber, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        Gerg(y.rectTransform);
        return b;
    }

    // ================================================================ 3) ana menu sahnesi
    static void MenuSahnesiKur()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontYolu);
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mix/MainMixer.mixer");
        var muzikGrubu = mixer != null ? mixer.FindMatchingGroups("Music").FirstOrDefault() : null;
        var efektGrubu = mixer != null ? mixer.FindMatchingGroups("SFX").FirstOrDefault() : null;

        // oyundaki ayarlar paneli (Grafik Kalitesi satiri dahil) SampleScene'den alinir. Menu muzigi kendi parcasi
        // (64 sn dongu, _Yedek_Kod\Arac_30_10\menu_muzik.py); yoksa eskisi gibi oyundaki "Atmospheric" klibi.
        var oyun = EditorSceneManager.OpenScene(SampleScene, OpenSceneMode.Single);
        var oyunAyar = Object.FindObjectOfType<GameManager>(true)?.SettingsPanel;
        AudioClip muzik = MenuMuzigi();
        if (muzik == null) muzik = Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.name == "Atmospheric")?.clip;
        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(sahne);

        var kamGo = new GameObject("MenuKamera") { tag = "MainCamera" };
        var kam = kamGo.AddComponent<Camera>();
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(0.02f, 0.03f, 0.04f);
        kam.cullingMask = 0;
        kamGo.AddComponent<AudioListener>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        var cgo = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var olcek = cgo.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        var kok = (RectTransform)cgo.transform;

        // arka plan: sahneden alinmis aksam goruntusu, yavasca yakinlasir; solda dugmeler icin karartma, kenarda vinyet
        var ap = Rt("ArkaPlan", kok, Vector2.zero, Vector2.zero);
        Gerg(ap, -60f);
        var apResim = ap.gameObject.AddComponent<Image>();
        apResim.sprite = Sprite(MenuKlasor + "/menu_arkaplan.png");
        apResim.color = apResim.sprite != null ? Color.white : new Color(0.06f, 0.08f, 0.1f);
        apResim.raycastTarget = false;
        var kar = Rt("SolKarartma", kok, Vector2.zero, Vector2.zero);
        Gerg(kar);
        var karResim = kar.gameObject.AddComponent<Image>();
        karResim.sprite = Sprite(MenuKlasor + "/menu_sol_karartma.png");
        karResim.color = new Color(0.01f, 0.015f, 0.02f, 0.92f);
        karResim.raycastTarget = false;
        var vin = Rt("Vinyet", kok, Vector2.zero, Vector2.zero);
        Gerg(vin);
        var vinResim = vin.gameObject.AddComponent<Image>();
        vinResim.sprite = Sprite(MenuKlasor + "/menu_vinyet.png");
        vinResim.color = new Color(0f, 0f, 0f, 0.75f);
        vinResim.raycastTarget = false;

        var menuGo = new GameObject("AnaMenu");
        var menu = menuGo.AddComponent<AnaMenu>();
        menu.arkaPlan = ap;
        menu.uzerineSesi = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Uretilen/ui_uzerine.wav");
        menu.onaySesi = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Uretilen/ui_onay.wav");
        if (muzik != null) Kaynak(menuGo, "Muzik", muzik, 0.5f, muzikGrubu);
        var ruzgar = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/KarantinaSokagi/Ses/ruzgar_gece.wav");
        if (ruzgar != null) Kaynak(menuGo, "Ruzgar", ruzgar, 0.35f, efektGrubu);

        // ---- ana panel (sol sutun)
        var ana = Rt("AnaPanel", kok, Vector2.zero, Vector2.zero);
        Gerg(ana);
        var baslik = YaziOlustur(ana, "Baslik", "PROTECT THE ZONE", font, 100f, Metin, new Vector2(170f, -250f), new Vector2(1300f, 130f), TextAlignmentOptions.Left);
        SolUst(baslik.rectTransform);
        baslik.characterSpacing = 6f;
        baslik.outlineWidth = 0.12f;
        baslik.outlineColor = new Color32(0, 0, 0, 160);
        var cizgi = Rt("AksanCizgi", ana, new Vector2(174f, -392f), new Vector2(140f, 5f));
        SolUst(cizgi);
        cizgi.gameObject.AddComponent<Image>().color = Amber;
        var alt = YaziOlustur(ana, "AltBaslik", "KARANTİNA BÖLGESİNİ SAVUN", font, 28f, Amber, new Vector2(172f, -424f), new Vector2(900f, 40f), TextAlignmentOptions.Left);
        SolUst(alt.rectTransform);
        alt.characterSpacing = 14f;
        float y = -540f;
        Dugme(ana, "Oyna", "OYNA", font, true, new Vector2(170f, y), new Vector2(440f, 76f), menu.Oyna);
        Dugme(ana, "Ayarlar", "AYARLAR", font, false, new Vector2(170f, y - 96f), new Vector2(440f, 64f), menu.Ayarlar);
        Dugme(ana, "NasilOynanir", "NASIL OYNANIR", font, false, new Vector2(170f, y - 176f), new Vector2(440f, 64f), menu.NasilOynanir);
        Dugme(ana, "Cikis", "ÇIKIŞ", font, false, new Vector2(170f, y - 256f), new Vector2(440f, 64f), menu.Cikis);
        menu.enIyiYazi = YaziOlustur(ana, "EnIyi", "", font, 22f, Soluk, new Vector2(172f, 70f), new Vector2(600f, 34f), TextAlignmentOptions.Left);
        var eiRt = menu.enIyiYazi.rectTransform;
        eiRt.anchorMin = eiRt.anchorMax = new Vector2(0f, 0f); eiRt.pivot = new Vector2(0f, 0f);
        var kaynakca = YaziOlustur(ana, "Kaynakca", "Modeller ve dokular: Poly Haven (CC0)", font, 16f, new Color(Soluk.r, Soluk.g, Soluk.b, 0.6f), new Vector2(-40f, 34f), new Vector2(700f, 26f), TextAlignmentOptions.Right);
        var kyRt = kaynakca.rectTransform;
        kyRt.anchorMin = kyRt.anchorMax = new Vector2(1f, 0f); kyRt.pivot = new Vector2(1f, 0f);
        menu.anaPanel = ana.gameObject;

        // ---- harita secimi
        var harita = OrtaPanel(kok, "HaritaPanel", "HARİTA SEÇ", font, new Vector2(1240f, 700f));
        HaritaKarti(harita, "Karantina", "KARANTİNA SOKAĞI", "Terk edilmiş cadde, kuzeyden gelen sürü.\nKontrol noktasındaki iki jeneratörü koru.",
            MenuKlasor + "/harita_karantina.png", new Vector2(-300f, -10f), font, menu, "KarantinaSokagi");
        HaritaKarti(harita, "Sehir", "ŞEHİR MERKEZİ", "İlk şehir haritası.\nİki elektrik kutusunu koru.",
            MenuKlasor + "/harita_sehir.png", new Vector2(300f, -10f), font, menu, "SampleScene");
        Dugme(harita, "Geri", "GERİ", font, false, new Vector2(0f, -300f), new Vector2(300f, 58f), menu.Geri, true);
        menu.haritaPanel = harita.gameObject;

        // ---- ayarlar: oyundaki panelin kopyasi, dugmeleri bu sahnenin SettingsManager'ina baglanir
        var ayar = menuGo.AddComponent<SettingsManager>();
        ayar.audioMixer = mixer;
        if (oyunAyar != null)
        {
            var kopya = Object.Instantiate(oyunAyar, kok);
            kopya.name = "AyarlarPanel";
            kopya.SetActive(false);
            ayar.masterSlider = kopya.transform.Find("General_Audio/Slider")?.GetComponent<Slider>();
            ayar.musicSlider = kopya.transform.Find("Music/Slider")?.GetComponent<Slider>();
            ayar.sfxSlider = kopya.transform.Find("EffecktAudio/Slider")?.GetComponent<Slider>();
            ayar.sensitivitySlider = kopya.transform.Find("MouseSensitive/Slider")?.GetComponent<Slider>();
            ayar.fullscreenToggle = kopya.transform.Find("FullScreen/Toggle")?.GetComponent<Toggle>();
            ayar.kaliteYazi = kopya.transform.Find("GrafikKalitesi/Deger")?.GetComponent<TextMeshProUGUI>();
            Baglan(kopya.transform.Find("Save"), ayar.SaveSettings);
            Baglan(kopya.transform.Find("Default"), ayar.ResetToDefaults);
            Baglan(kopya.transform.Find("Close"), ayar.RevertToSaved, menu.Geri);
            Baglan(kopya.transform.Find("GrafikKalitesi/Onceki"), ayar.KaliteOnceki);
            Baglan(kopya.transform.Find("GrafikKalitesi/Sonraki"), ayar.KaliteSonraki);
            menu.ayarlarPanel = kopya;
        }
        else L("UYARI: SampleScene'de ayarlar paneli bulunamadi");

        // ---- nasil oynanir
        var nasil = OrtaPanel(kok, "NasilPanel", "NASIL OYNANIR", font, new Vector2(1180f, 780f));
        var solTus = new[] { ("W A S D", "Hareket"), ("SHIFT", "Koş"), ("SPACE", "Zıpla"), ("SOL TIK", "Ateş et"), ("SAĞ TIK", "Nişan al (Sniper)"), ("R", "Şarjör değiştir"), ("1 - 4", "Silah seç (fare tekerleği de)") };
        var sagTus = new[] { ("E", "Kutu al (üstüne yürümek de olur)"), ("Y", "Can kitiyle savunmayı onar"), ("T", "Bomba (basılı tut: nişan)"), ("F", "El feneri"), ("ESC", "Duraklat") };
        for (int i = 0; i < solTus.Length; i++) TusSatiri(nasil, solTus[i].Item1, solTus[i].Item2, new Vector2(-520f, 222f - i * 50f), font);
        for (int i = 0; i < sagTus.Length; i++) TusSatiri(nasil, sagTus[i].Item1, sagTus[i].Item2, new Vector2(10f, 222f - i * 50f), font);

        // gorev: tuslardan ince cizgiyle ayrilmis baslik + madde madde kisa cumleler (eskiden tek satirda ortali paragraftı)
        var gorevAyirac = Rt("GorevAyirac", nasil, new Vector2(0f, -118f), new Vector2(1060f, 1f));
        gorevAyirac.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        var gorevBaslik = YaziOlustur(nasil, "GorevBaslik", "GÖREV", font, 22f, Amber, new Vector2(-530f, -152f), new Vector2(400f, 34f), TextAlignmentOptions.Left);
        gorevBaslik.rectTransform.pivot = new Vector2(0f, 0.5f);
        gorevBaslik.characterSpacing = 10f;
        var maddeler = new[]
        {
            "Zombiler savunma noktalarına (jeneratör, elektrik kutusu) saldırır.",
            "Savunma çubuğu sıfırlanırsa kaybedersin. Can kitiyle (Y) onarabilirsin.",
            "5 dalgayı temizle. Son dalgada boss gelir.",
            "Dalga aralarında mermi, can kiti ve bomba kutularını topla.",
        };
        for (int i = 0; i < maddeler.Length; i++)
        {
            float my = -190f - i * 32f;
            var imi = Rt("GorevImi_" + (i + 1), nasil, new Vector2(-523f, my), new Vector2(8f, 8f));
            imi.localRotation = Quaternion.Euler(0f, 0f, 45f);
            imi.gameObject.AddComponent<Image>().color = Amber;
            var madde = YaziOlustur(nasil, "Gorev_" + (i + 1), maddeler[i], font, 20f, Metin, new Vector2(-504f, my), new Vector2(1030f, 32f), TextAlignmentOptions.Left);
            madde.rectTransform.pivot = new Vector2(0f, 0.5f);
        }
        Dugme(nasil, "Geri", "GERİ", font, false, new Vector2(0f, -346f), new Vector2(300f, 58f), menu.Geri, true);
        menu.nasilPanel = nasil.gameObject;

        // ---- yukleme ekrani
        var yuk = Rt("YuklemePanel", kok, Vector2.zero, Vector2.zero);
        Gerg(yuk);
        var yukZemin = yuk.gameObject.AddComponent<Image>();
        yukZemin.color = new Color(0.01f, 0.015f, 0.02f, 0.9f);
        menu.yuklemeYazi = YaziOlustur(yuk, "Yazi", "YÜKLENİYOR", font, 34f, Metin, new Vector2(0f, 30f), new Vector2(800f, 50f), TextAlignmentOptions.Center);
        menu.yuklemeYazi.characterSpacing = 12f;
        var cubuk = Rt("Cubuk", yuk, new Vector2(0f, -20f), new Vector2(640f, 6f));
        cubuk.gameObject.AddComponent<Image>().color = Zemin;
        var dolgu = Rt("Dolgu", cubuk, Vector2.zero, Vector2.zero);
        Gerg(dolgu);
        var dolguResim = dolgu.gameObject.AddComponent<Image>();
        dolguResim.sprite = Sprite(UiKlasor + "/ui_flat.png");
        dolguResim.type = Image.Type.Filled;
        dolguResim.fillMethod = Image.FillMethod.Horizontal;
        dolguResim.fillAmount = 0f;
        dolguResim.color = Amber;
        menu.yuklemeDolgu = dolguResim;
        YaziOlustur(yuk, "Ipucu", "İpucu: Y tuşu can kitiyle savunmayı onarır. Can kitlerini kritik anlar için sakla.", font, 20f, Soluk,
            new Vector2(0f, -80f), new Vector2(1100f, 34f), TextAlignmentOptions.Center);
        menu.yuklemePanel = yuk.gameObject;
        yuk.gameObject.SetActive(false);
        harita.gameObject.SetActive(false);
        nasil.gameObject.SetActive(false);

        EditorUtility.SetDirty(menu);
        EditorSceneManager.SaveScene(sahne, MenuSahnesi);
        EditorSceneManager.CloseScene(oyun, true);
        L("Ana menu sahnesi: " + MenuSahnesi + (apResim.sprite == null ? " (arka plan resmi henuz yok)" : ""));
    }

    static void BuildAyarlari()
    {
        var liste = new[] { MenuSahnesi, KarantinaSahnesi, SampleScene }
            .Where(y => File.Exists(y)).Select(y => new EditorBuildSettingsScene(y, true)).ToArray();
        EditorBuildSettings.scenes = liste;
        L("Build Settings: " + string.Join(", ", liste.Select(s => Path.GetFileNameWithoutExtension(s.path))));
    }

    // ---------------------------------------------------------------- UI yardimcilari
    static RectTransform Rt(string ad, Transform ust, Vector2 konum, Vector2 boyut)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        return rt;
    }

    static void Gerg(RectTransform rt, float pay = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pay, pay);
        rt.offsetMax = new Vector2(-pay, -pay);
    }

    static void SolUst(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
    }

    static TextMeshProUGUI YaziOlustur(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk, Vector2 konum, Vector2 alan, TextAlignmentOptions hiza)
    {
        var rt = Rt(ad, ust, konum, alan);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        return t;
    }

    // Oyundaki dugme kalibi: kesik koseli dolgu (ui_chip) + ince cerceve + yazi. Birincil: amber, koyu yazi.
    static Button Dugme(Transform ust, string ad, string metin, TMP_FontAsset font, bool birincil, Vector2 konum, Vector2 boyut, UnityEngine.Events.UnityAction tik, bool ortali = false)
    {
        var rt = Rt(ad, ust, konum, boyut);
        if (!ortali)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
        }
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = Sprite(UiKlasor + "/ui_chip.png");
        im.type = Image.Type.Sliced;
        im.color = birincil ? Amber : new Color(Zemin.r, Zemin.g, Zemin.b, 0.92f);
        var b = rt.gameObject.AddComponent<Button>();
        var renkler = b.colors;
        renkler.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        renkler.pressedColor = new Color(0.82f, 0.82f, 0.82f);
        renkler.selectedColor = Color.white;
        b.colors = renkler;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        var cer = Rt("Cerceve", rt, Vector2.zero, Vector2.zero);
        Gerg(cer);
        var ci = cer.gameObject.AddComponent<Image>();
        ci.sprite = Sprite(UiKlasor + "/ui_chip_stroke.png");
        ci.type = Image.Type.Sliced;
        ci.raycastTarget = false;
        var y = YaziOlustur(rt, "Text (TMP)", metin, font, birincil ? 30f : 24f, birincil ? Koyu : Metin, Vector2.zero, Vector2.zero,
            ortali ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
        Gerg(y.rectTransform);
        if (!ortali) y.margin = new Vector4(30f, 0f, 0f, 0f);
        y.characterSpacing = 6f;
        var ses = rt.gameObject.AddComponent<MenuDugmeSesi>();
        ses.cerceve = ci;
        ses.normal = birincil ? new Color(1f, 1f, 1f, 0.35f) : new Color(1f, 1f, 1f, 0.14f);
        ses.vurgulu = birincil ? Color.white : Amber;
        ci.color = ses.normal;
        if (tik != null) UnityEventTools.AddPersistentListener(b.onClick, tik);
        return b;
    }

    static RectTransform OrtaPanel(Transform kok, string ad, string baslik, TMP_FontAsset font, Vector2 boyut)
    {
        var p = Rt(ad, kok, Vector2.zero, Vector2.zero);
        Gerg(p);
        var kar = p.gameObject.AddComponent<Image>();
        kar.color = new Color(0f, 0f, 0f, 0.55f);
        var govde = Rt("Govde", p, Vector2.zero, boyut);
        var gi = govde.gameObject.AddComponent<Image>();
        gi.sprite = Sprite(UiKlasor + "/ui_panel.png");
        gi.type = Image.Type.Sliced;
        gi.color = new Color(Koyu.r, Koyu.g, Koyu.b, 0.96f);
        var cer = Rt("Cerceve", govde, Vector2.zero, Vector2.zero);
        Gerg(cer);
        var ci = cer.gameObject.AddComponent<Image>();
        ci.sprite = Sprite(UiKlasor + "/ui_panel_stroke.png");
        ci.type = Image.Type.Sliced;
        ci.color = new Color(1f, 1f, 1f, 0.12f);
        ci.raycastTarget = false;
        var aksan = Rt("AksanCizgi", govde, new Vector2(0f, boyut.y * 0.5f - 2f), new Vector2(boyut.x - 60f, 3f));
        aksan.gameObject.AddComponent<Image>().color = Amber;
        var b = YaziOlustur(p, "Baslik", baslik, font, 44f, Metin, new Vector2(0f, boyut.y * 0.5f - 64f), new Vector2(boyut.x, 64f), TextAlignmentOptions.Center);
        b.characterSpacing = 10f;
        var ayirac = Rt("Ayirac", p, new Vector2(0f, boyut.y * 0.5f - 112f), new Vector2(boyut.x - 120f, 1f));
        ayirac.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        return p;
    }

    static void HaritaKarti(RectTransform panel, string ad, string isim, string aciklama, string resimYolu, Vector2 konum, TMP_FontAsset font, AnaMenu menu, string sahneAdi)
    {
        var kart = Rt("Kart_" + ad, panel, konum, new Vector2(540f, 420f));
        var ki = kart.gameObject.AddComponent<Image>();
        ki.sprite = Sprite(UiKlasor + "/ui_panel.png");
        ki.type = Image.Type.Sliced;
        ki.color = Zemin;
        var b = kart.gameObject.AddComponent<Button>();
        var renkler = b.colors; renkler.highlightedColor = new Color(1.2f, 1.2f, 1.2f); b.colors = renkler;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        UnityEventTools.AddStringPersistentListener(b.onClick, menu.HaritaSec, sahneAdi);
        var resim = Rt("Resim", kart, new Vector2(0f, 64f), new Vector2(508f, 262f));
        var ri = resim.gameObject.AddComponent<Image>();
        ri.sprite = Sprite(resimYolu);
        ri.color = ri.sprite != null ? Color.white : new Color(0.1f, 0.12f, 0.14f);
        ri.preserveAspect = false;
        ri.raycastTarget = false;
        var isimYazi = YaziOlustur(kart, "Isim", isim, font, 30f, Metin, new Vector2(0f, -100f), new Vector2(508f, 40f), TextAlignmentOptions.Center);
        isimYazi.characterSpacing = 8f;
        var acik = YaziOlustur(kart, "Aciklama", aciklama, font, 19f, Soluk, new Vector2(0f, -160f), new Vector2(480f, 70f), TextAlignmentOptions.Center);
        acik.enableWordWrapping = true;
        var cer = Rt("Cerceve", kart, Vector2.zero, Vector2.zero);
        Gerg(cer);
        var ci = cer.gameObject.AddComponent<Image>();
        ci.sprite = Sprite(UiKlasor + "/ui_panel_stroke.png");
        ci.type = Image.Type.Sliced;
        ci.raycastTarget = false;
        var ses = kart.gameObject.AddComponent<MenuDugmeSesi>();
        ses.cerceve = ci;
        ses.normal = new Color(1f, 1f, 1f, 0.12f);
        ses.vurgulu = Amber;
        ci.color = ses.normal;
    }

    static void TusSatiri(RectTransform panel, string tus, string aciklama, Vector2 konum, TMP_FontAsset font)
    {
        var chip = Rt("Tus_" + tus, panel, konum, new Vector2(150f, 40f));
        chip.pivot = new Vector2(0f, 0.5f);
        var im = chip.gameObject.AddComponent<Image>();
        im.sprite = Sprite(UiKlasor + "/ui_chip_stroke.png");
        im.type = Image.Type.Sliced;
        im.color = new Color(Amber.r, Amber.g, Amber.b, 0.85f);
        var ty = YaziOlustur(chip, "Tus", tus, font, 19f, Amber, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        Gerg(ty.rectTransform);
        ty.characterSpacing = 4f;
        var a = YaziOlustur(panel, "Aciklama_" + tus, aciklama, font, 22f, Metin, konum + new Vector2(170f, 0f), new Vector2(340f, 40f), TextAlignmentOptions.Left);
        a.rectTransform.pivot = new Vector2(0f, 0.5f);
    }

    static void Baglan(Transform dugme, params UnityEngine.Events.UnityAction[] eylemler)
    {
        if (dugme == null || !dugme.TryGetComponent(out Button b)) return;
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
        foreach (var e in eylemler) UnityEventTools.AddPersistentListener(b.onClick, e);
    }

    // 64 sn'lik muzik: bellekte sikistirilmis (Vorbis) tutulur, acilista PCM'e acilip 11 MB yer kaplamasin.
    static AudioClip MenuMuzigi()
    {
        var ai = AssetImporter.GetAtPath(MenuMuzikYolu) as AudioImporter;
        if (ai == null) return null;
        var s = ai.defaultSampleSettings;
        if (s.loadType != AudioClipLoadType.CompressedInMemory || s.compressionFormat != AudioCompressionFormat.Vorbis || !ai.loadInBackground)
        {
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = true;
            ai.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMuzikYolu);
    }

    static void Kaynak(GameObject sahip, string ad, AudioClip klip, float ses, AudioMixerGroup grup)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(sahip.transform, false);
        var k = g.AddComponent<AudioSource>();
        k.clip = klip;
        k.loop = true;
        k.playOnAwake = true;
        k.volume = ses;
        k.spatialBlend = 0f;
        k.outputAudioMixerGroup = grup;
    }
}
