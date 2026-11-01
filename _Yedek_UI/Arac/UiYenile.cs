// SampleScene'deki Canvas'i YERINDE yeni tasarima gecirir ("taktik minimal"): nesne adlari, hiyerarsi, Button/Slider/Toggle
// referanslari ve kodun kullandigi tum yazilar/cubuklar korunur; sadece gorunum + yerlesim degisir.
// Eski hal: _Yedek_UI\Eski\ ; menu: Oyun > UI > Eski tasarima don / Yeni tasarima gec (UiSurumGecisi.cs).
using System;
using System.Globalization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class UiYenile
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string SpriteDir = "Assets/Images/UI_Yeni/";
    static readonly CultureInfo TR = new CultureInfo("tr-TR");

    // ----------------------------------------------------------------- palet
    static readonly Color PanelRenk = new Color(0.043f, 0.067f, 0.090f, 1f);
    static readonly Color Chip = new Color(0.039f, 0.059f, 0.078f, 0.80f);
    static readonly Color Cizgi = new Color(1f, 1f, 1f, 0.16f);
    static readonly Color Metin = new Color(0.918f, 0.941f, 0.961f);
    static readonly Color Metin2 = new Color(0.557f, 0.608f, 0.663f);
    static readonly Color Vurgu = new Color(1f, 0.69f, 0.125f);
    static readonly Color Tehlike = new Color(1f, 0.35f, 0.30f);
    static readonly Color Basari = new Color(0.24f, 0.86f, 0.52f);
    static readonly Color Koyu = new Color(0.055f, 0.075f, 0.095f);

    static Canvas canvas;
    static TMP_FontAsset russo, liberation;
    static Sprite sPanel, sPanelStroke, sChip, sChipStroke, sPill, sCircle, sFlat, sCross;
    static Sprite iMedkit, iGrenade, iAmmo, iShield, iGear, iCheck, iSkull, iStar;

    [MenuItem("Oyun/UI/Yeni tasarimi (yeniden) uret - editor betigi")]
    public static void Uygula()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Isle();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("UiYenile: yeni UI uygulandi ve sahne kaydedildi.");
    }

    // Acik sahneye uygular, KAYDETMEZ (render onizlemesi icin).
    public static void Onizleme()
    {
        Isle();
    }

    static void Isle()
    {
        canvas = UnityEngine.Object.FindObjectOfType<Canvas>(true).rootCanvas;
        VarliklariYukle();
        Olcekleyici();
        Hud();
        Menuler();
    }

    // ------------------------------------------------------------- varliklar
    static Sprite S(string ad)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + ad + ".png");
        if (s == null) throw new Exception("sprite yok: " + ad);
        return s;
    }

    static void VarliklariYukle()
    {
        sPanel = S("ui_panel"); sPanelStroke = S("ui_panel_stroke"); sChip = S("ui_chip"); sChipStroke = S("ui_chip_stroke");
        sPill = S("ui_pill"); sCircle = S("ui_circle"); sFlat = S("ui_flat"); sCross = S("ui_crosshair");
        iMedkit = S("icon_medkit"); iGrenade = S("icon_grenade"); iAmmo = S("icon_ammo"); iShield = S("icon_shield");
        iGear = S("icon_gear"); iCheck = S("icon_check"); iSkull = S("icon_skull"); iStar = S("icon_star");
        russo = RussoFont();
        liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (liberation == null) liberation = TMP_Settings.defaultFontAsset;
    }

    // Russo One: mevcut "RussoOne-Regular SDF" statik ve Turkce harf icermiyor; Turkce'yi de kapsayan dinamik bir asset uretilir.
    static TMP_FontAsset RussoFont()
    {
        const string yol = "Assets/Font/RussoOne TR SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(yol);
        if (fa != null) return fa;
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/RussoOne-Regular.ttf");
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "RussoOne TR SDF";
        AssetDatabase.CreateAsset(fa, yol);
        fa.material.name = "RussoOne TR SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        if (fa.atlasTextures != null && fa.atlasTextures.Length > 0)
        {
            fa.atlasTextures[0].name = "RussoOne TR SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        }
        string ascii = "";
        for (int c = 32; c < 127; c++) ascii += (char)c;
        fa.TryAddCharacters(ascii + "ÇçĞğİıÖöŞşÜüÂâÎîÛû·•—–…°%/×+-", out string eksik);
        if (!string.IsNullOrEmpty(eksik)) Debug.LogWarning("RussoOne TR: eklenemeyen karakterler: " + eksik);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // ---------------------------------------------------------------- yardimcilar
    static Transform Must(string yol)
    {
        var t = canvas.transform.Find(yol);
        if (t == null) throw new Exception("UI nesnesi yok: " + yol);
        return t;
    }

    static Transform Cocuk(Transform ust, string ad)
    {
        var t = ust.Find(ad);
        if (t == null)
        {
            var go = new GameObject(ad, typeof(RectTransform));
            go.layer = ust.gameObject.layer;
            t = go.transform;
            t.SetParent(ust, false);
        }
        return t;
    }

    static void Yerlestir(Transform t, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 boyut)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.sizeDelta = boyut; rt.anchoredPosition = pos;
    }

    static readonly Vector2 Orta = new Vector2(0.5f, 0.5f);
    static void Merkez(Transform t, Vector2 pos, Vector2 boyut) { Yerlestir(t, Orta, Orta, Orta, pos, boyut); }

    static void Germe(Transform t, float sol, float alt, float sag, float ust)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = Orta;
        rt.offsetMin = new Vector2(sol, alt); rt.offsetMax = new Vector2(-sag, -ust);
    }

    static Image ResimAl(Transform t)
    {
        var im = t.GetComponent<Image>();
        if (im == null) im = t.gameObject.AddComponent<Image>();
        return im;
    }

    static void ResimStil(Image im, Sprite sp, Color c, Image.Type tip = Image.Type.Sliced, bool raycast = false)
    {
        im.sprite = sp; im.color = c; im.type = tip; im.raycastTarget = raycast;
        im.preserveAspect = false;
        im.material = null;
    }

    static TextMeshProUGUI YaziAl(Transform t)
    {
        var tm = t.GetComponent<TextMeshProUGUI>();
        if (tm == null) tm = t.gameObject.AddComponent<TextMeshProUGUI>();
        return tm;
    }

    static void YaziStil(TMP_Text t, TMP_FontAsset f, float boyut, Color c, TextAlignmentOptions al, float aralik = 0f, FontStyles st = FontStyles.Normal)
    {
        t.font = f; t.fontSize = boyut; t.color = c; t.alignment = al; t.characterSpacing = aralik; t.fontStyle = st;
        t.enableAutoSizing = false; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true; t.raycastTarget = false; t.lineSpacing = 0f;
    }

    static TextMeshProUGUI YeniYazi(Transform ust, string ad, string metin, TMP_FontAsset f, float boyut, Color c, TextAlignmentOptions al,
                                    float aralik, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var t = Cocuk(ust, ad);
        Yerlestir(t, aMin, aMax, pivot, pos, size);
        var tm = YaziAl(t);
        YaziStil(tm, f, boyut, c, al, aralik);
        tm.text = metin;
        return tm;
    }

    // Govde + ince cerceve (cerceve cocugu govdenin ustunde, diger cocuklarin arkasinda).
    static void Cerceve(Transform ust, Sprite stroke, Color c)
    {
        var t = Cocuk(ust, "Cerceve");
        Germe(t, 0, 0, 0, 0);
        ResimStil(ResimAl(t), stroke, c);
        t.SetAsFirstSibling();
    }

    static Image Cizgi_(Transform ust, string ad, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color c)
    {
        var t = Cocuk(ust, ad);
        Yerlestir(t, aMin, aMax, pivot, pos, size);
        var im = ResimAl(t);
        ResimStil(im, null, c, Image.Type.Simple);
        return im;
    }

    // -------------------------------------------------------------- olceklendirme
    static void Olcekleyici()
    {
        var cs = canvas.GetComponent<CanvasScaler>();
        if (cs == null) cs = canvas.gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
    }

    // ------------------------------------------------------------------------ HUD
    static void Hud()
    {
        // Nisangah
        var ch = Must("Crosshair");
        Merkez(ch, Vector2.zero, new Vector2(60f, 60f));
        ResimStil(ResimAl(ch), sCross, Color.white, Image.Type.Simple);

        // --- Sol ust: savunma noktasi cubugu
        var bar = Must("AttackBar");
        Yerlestir(bar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40f, -36f), new Vector2(500f, 72f));
        ResimStil(ResimAl(bar), sChip, Chip);
        Cerceve(bar, sChipStroke, Cizgi);
        var ikon = bar.Find("Image");
        Yerlestir(ikon, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14f, -12f), new Vector2(46f, 46f));
        ResimStil(ResimAl(ikon), iShield, Metin, Image.Type.Simple);
        ikon.GetComponent<Image>().preserveAspect = true;

        var etiket = YeniYazi(bar, "Etiket", "SAVUNMA NOKTASI", liberation, 17f, Metin2, TextAlignmentOptions.TopLeft, 3f,
                              new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(76f, -10f), new Vector2(300f, 22f));
        etiket.fontStyle = FontStyles.Bold;
        var yuzde = YeniYazi(bar, "Yuzde", "100%", russo, 20f, Metin, TextAlignmentOptions.TopRight, 0f,
                             new Vector2(0, 1), new Vector2(0, 1), new Vector2(1, 1), new Vector2(484f, -8f), new Vector2(110f, 26f));

        var zemin = bar.Find("BackGround");
        Yerlestir(zemin, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(76f, -38f), new Vector2(408f, 20f));
        ResimStil(ResimAl(zemin), sFlat, new Color(0.02f, 0.03f, 0.04f, 0.9f), Image.Type.Simple);
        Cerceve(zemin, sChipStroke, new Color(1f, 1f, 1f, 0.28f));

        var on = bar.Find("Front");
        Yerlestir(on, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(79f, -41f), new Vector2(402f, 14f));
        var onResim = ResimAl(on);
        float dolu = onResim.fillAmount;
        ResimStil(onResim, sFlat, Basari, Image.Type.Filled);
        onResim.fillMethod = Image.FillMethod.Horizontal; onResim.fillOrigin = 0; onResim.fillAmount = dolu;
        var renk = on.GetComponent<SavunmaBariRenk>();
        if (renk == null) renk = on.gameObject.AddComponent<SavunmaBariRenk>();
        renk.yuzde = yuzde;
        // Sira: cerceve -> zemin -> dolgu -> ikon/yazilar
        bar.Find("Cerceve").SetSiblingIndex(0);
        zemin.SetSiblingIndex(1);
        on.SetSiblingIndex(2);

        // --- Sag ust: dalga + kalan dusman
        var sp = Must("EnemyCountSp");
        Yerlestir(sp, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40f, -36f), new Vector2(330f, 88f));
        ResimStil(ResimAl(sp), sChip, Chip);
        Cerceve(sp, sChipStroke, Cizgi);
        YeniYazi(sp, "EtiketDalga", "DALGA", liberation, 16f, Metin2, TextAlignmentOptions.Center, 3f, Orta, Orta, Orta, new Vector2(-82f, 26f), new Vector2(150f, 22f)).fontStyle = FontStyles.Bold;
        YeniYazi(sp, "EtiketDusman", "KALAN DÜŞMAN", liberation, 16f, Metin2, TextAlignmentOptions.Center, 3f, Orta, Orta, Orta, new Vector2(82f, 26f), new Vector2(160f, 22f)).fontStyle = FontStyles.Bold;
        var stage = sp.Find("Stage");
        Merkez(stage, new Vector2(-82f, -10f), new Vector2(150f, 48f));
        YaziStil(stage.GetComponent<TMP_Text>(), russo, 38f, Metin, TextAlignmentOptions.Center);
        var sayac = sp.Find("EnemyCounter");
        Merkez(sayac, new Vector2(82f, -10f), new Vector2(150f, 48f));
        YaziStil(sayac.GetComponent<TMP_Text>(), russo, 38f, Vurgu, TextAlignmentOptions.Center);
        Cizgi_(sp, "Ayirac", Orta, Orta, Orta, Vector2.zero, new Vector2(2f, 54f), new Color(1f, 1f, 1f, 0.14f));

        // --- Sol alt: saglik + bomba
        var hud = Must("Hud");
        Yerlestir(hud, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40f, 40f), new Vector2(210f, 128f));
        var hudResim = ResimAl(hud);
        ResimStil(hudResim, null, new Color(0f, 0f, 0f, 0f), Image.Type.Simple);
        KaynakSatiri(hud.Find("Health_Panel"), new Vector2(0f, 72f), iMedkit, new Color(1f, 0.42f, 0.37f), hud.Find("Health_Panel/Health_Counter"), "Y");
        KaynakSatiri(hud.Find("Bomb_Panel"), new Vector2(0f, 0f), iGrenade, new Color(0.66f, 0.82f, 0.48f), hud.Find("Bomb_Panel/Bomb_Counter"), "T");

        // --- Sag alt: mermi
        var panel = Must("Panel");
        Yerlestir(panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40f, 40f), new Vector2(330f, 92f));
        ResimStil(ResimAl(panel), sChip, Chip);
        Cerceve(panel, sChipStroke, Cizgi);
        // "24 / 120": sabit eksen "/" ; kalan eksenin soluna (sag hizali), toplam sagina (sol hizali) yapisir.
        var slash = panel.Find("Slash");
        Yerlestir(slash, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Orta, new Vector2(-122f, -9f), new Vector2(24f, 50f));
        YaziStil(slash.GetComponent<TMP_Text>(), russo, 32f, new Color(0.557f, 0.608f, 0.663f, 0.55f), TextAlignmentOptions.Midline);
        var kalan = panel.Find("Kalan_Mermi");
        Yerlestir(kalan, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-136f, 0f), new Vector2(150f, 80f));
        YaziStil(kalan.GetComponent<TMP_Text>(), russo, 60f, Metin, TextAlignmentOptions.MidlineRight);
        var toplam = panel.Find("Toplam_Mermi");
        Yerlestir(toplam, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(-106f, -9f), new Vector2(90f, 50f));
        YaziStil(toplam.GetComponent<TMP_Text>(), russo, 32f, Metin2, TextAlignmentOptions.MidlineLeft);
        var ammo = Must("Ammo");
        Yerlestir(ammo, new Vector2(1, 0), new Vector2(1, 0), Orta, new Vector2(-336f, 86f), new Vector2(26f, 52f));
        var ammoResim = ResimAl(ammo);
        ResimStil(ammoResim, iAmmo, Vurgu, Image.Type.Simple);
        ammoResim.preserveAspect = true;
    }

    static void KaynakSatiri(Transform satir, Vector2 pos, Sprite ikon, Color ikonRenk, Transform sayac, string tus)
    {
        Yerlestir(satir, Vector2.zero, Vector2.zero, Vector2.zero, pos, new Vector2(210f, 56f));
        ResimStil(ResimAl(satir), sChip, Chip);
        Cerceve(satir, sChipStroke, Cizgi);
        var ik = satir.Find("Image");
        Yerlestir(ik, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Orta, new Vector2(30f, 0f), new Vector2(30f, 30f));
        var r = ResimAl(ik);
        ResimStil(r, ikon, ikonRenk, Image.Type.Simple);
        r.preserveAspect = true;
        Yerlestir(sayac, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(60f, 0f), new Vector2(90f, 48f));
        YaziStil(sayac.GetComponent<TMP_Text>(), russo, 30f, Metin, TextAlignmentOptions.MidlineLeft);
        // Tus ipucu
        var kutu = Cocuk(satir, "Tus");
        Yerlestir(kutu, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12f, 0f), new Vector2(30f, 30f));
        ResimStil(ResimAl(kutu), sChipStroke, new Color(1f, 1f, 1f, 0.35f));
        var harf = YeniYazi(kutu, "Harf", tus, liberation, 18f, Metin2, TextAlignmentOptions.Center, 0f, Vector2.zero, Vector2.one, Orta, Vector2.zero, Vector2.zero);
        harf.fontStyle = FontStyles.Bold;
        Germe(harf.transform, 0, 0, 0, 0);
    }

    // ---------------------------------------------------------------------- menuler
    static void Menuler()
    {
        // Duraklat
        Panel("Pause", 560f, 390f, Vurgu);
        BaslikYaz("Pause/Stopped", "DURAKLATILDI", Metin, 190f - 82f, 50f);
        Ayirac("Pause", 190f - 134f, 560f);
        Dugme("Pause/Continue", "DEVAM ET", true, new Vector2(0f, -4f), new Vector2(400f, 62f));
        Dugme("Pause/Cıkıs", "ÇIKIŞ", false, new Vector2(0f, -82f), new Vector2(400f, 62f));
        AyarDugmesi("Pause/Settings", new Vector2(560f / 2 - 44f, 190f - 44f));

        // Kaybettin
        Panel("GameOver", 600f, 500f, Tehlike);
        Ikon("GameOver", iSkull, Tehlike, 250f - 62f);
        BaslikYaz("GameOver/Lose", "KAYBETTİN", Tehlike, 250f - 138f, 54f);
        Ayirac("GameOver", 250f - 182f, 600f);
        Istatistik("GameOver/EnemyDeathCounter", 250f - 222f);
        Istatistik("GameOver/Time", 250f - 262f);
        Dugme("GameOver/Tekrar", "TEKRAR OYNA", true, new Vector2(0f, -82f), new Vector2(400f, 62f));
        Dugme("GameOver/Cıkıs", "ÇIKIŞ", false, new Vector2(0f, -160f), new Vector2(400f, 62f));
        AyarDugmesi("GameOver/Settings", new Vector2(600f / 2 - 44f, 250f - 44f));

        // Kazandin
        Panel("Win", 600f, 500f, Basari);
        Ikon("Win", iStar, Basari, 250f - 62f);
        BaslikYaz("Win/Win", "KAZANDIN", Basari, 250f - 138f, 54f);
        Ayirac("Win", 250f - 182f, 600f);
        Istatistik("Win/EnemyDeathCounter", 250f - 222f);
        Istatistik("Win/Time", 250f - 262f);
        Dugme("Win/Tekrar", "TEKRAR OYNA", true, new Vector2(0f, -82f), new Vector2(400f, 62f));
        Dugme("Win/Cıkıs", "ÇIKIŞ", false, new Vector2(0f, -160f), new Vector2(400f, 62f));
        AyarDugmesi("Win/Settings", new Vector2(600f / 2 - 44f, 250f - 44f));

        // Ayarlar
        const float sw = 760f, sh = 640f, top = sh / 2f;
        Panel("Settings", sw, sh, Vurgu);
        var baslik = YeniYazi(Must("Settings"), "Baslik", "AYARLAR", russo, 44f, Metin, TextAlignmentOptions.Center, 8f, Orta, Orta, Orta, new Vector2(0f, top - 62f), new Vector2(500f, 64f));
        baslik.transform.SetAsLastSibling();
        Ayirac("Settings", top - 112f, sw);
        float y = top - 168f;
        foreach (string satir in new[] { "General_Audio", "Music", "EffecktAudio", "MouseSensitive" })
        {
            KaydiriciSatiri("Settings/" + satir, y);
            y -= 66f;
        }
        TiklamaSatiri("Settings/FullScreen", y);
        float by = -(top - 60f);
        Dugme("Settings/Default", "VARSAYILANA DÖN", false, new Vector2(-250f, by), new Vector2(236f, 54f), 20f);
        Dugme("Settings/Save", "KAYDET", true, new Vector2(0f, by), new Vector2(236f, 54f), 20f);
        Dugme("Settings/Close", "KAPAT", false, new Vector2(250f, by), new Vector2(236f, 54f), 20f);
    }

    // Panel kokunu seffaf yapar; arkasina tum ekrani karartan katman + govde + ince cerceve + ust vurgu cizgisi ekler.
    static void Panel(string yol, float w, float h, Color vurgu)
    {
        var kok = Must(yol);
        Merkez(kok, Vector2.zero, new Vector2(w, h));
        ResimStil(ResimAl(kok), null, new Color(0f, 0f, 0f, 0f), Image.Type.Simple);

        var kar = Cocuk(kok, "Karartma");
        Germe(kar, -2600f, -2600f, -2600f, -2600f);
        ResimStil(ResimAl(kar), null, new Color(0f, 0f, 0f, 0.55f), Image.Type.Simple, true);

        var govde = Cocuk(kok, "Govde");
        Germe(govde, 0, 0, 0, 0);
        ResimStil(ResimAl(govde), sPanel, PanelRenk, Image.Type.Sliced, true);
        Cerceve(govde, sPanelStroke, new Color(1f, 1f, 1f, 0.20f));
        var aksan = Cocuk(govde, "AksanCizgi");
        Yerlestir(aksan, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(-30f, 4f));
        ResimStil(ResimAl(aksan), null, vurgu, Image.Type.Simple);
        kar.SetSiblingIndex(0);
        govde.SetSiblingIndex(1);
    }

    static void BaslikYaz(string yol, string metin, Color renk, float y, float boyut)
    {
        var t = Must(yol);
        Merkez(t, new Vector2(0f, y), new Vector2(520f, 70f));
        var tm = t.GetComponent<TextMeshProUGUI>();
        YaziStil(tm, russo, boyut, renk, TextAlignmentOptions.Center, 7f);
        tm.text = metin;
    }

    static void Ayirac(string panelYol, float y, float panelGenislik)
    {
        Cizgi_(Must(panelYol), "Ayirac", Orta, Orta, Orta, new Vector2(0f, y), new Vector2(panelGenislik - 80f, 1f), new Color(1f, 1f, 1f, 0.12f));
    }

    static void Ikon(string panelYol, Sprite sp, Color renk, float y)
    {
        var t = Cocuk(Must(panelYol), "Ikon");
        Merkez(t, new Vector2(0f, y), new Vector2(54f, 54f));
        var r = ResimAl(t);
        ResimStil(r, sp, renk, Image.Type.Simple);
        r.preserveAspect = true;
    }

    // Oyun sonu istatistik satiri: metni GameManager (rich text ile) yaziyor; burada sadece biçim/yerlesim.
    static void Istatistik(string yol, float y)
    {
        var t = Must(yol);
        Merkez(t, new Vector2(0f, y), new Vector2(440f, 36f));
        var tm = t.GetComponent<TextMeshProUGUI>();
        YaziStil(tm, liberation, 24f, Metin, TextAlignmentOptions.MidlineLeft, 2f, FontStyles.Bold);
        // Iki satir ayni sutunda hizalansin diye deger <pos=330> ile sabit konuma konur (GameManager de ayni bicimi yazar).
        tm.text = yol.EndsWith("Time") ? "<color=#8E9BA9>SÜRE</color><pos=330><color=#EAF0F5><b>00:00</b></color>"
                                         : "<color=#8E9BA9>ÖLDÜRÜLEN DÜŞMAN</color><pos=330><color=#EAF0F5><b>0</b></color>";
    }

    static void Dugme(string yol, string etiket, bool birincil, Vector2 pos, Vector2 boyut, float yaziBoyutu = 24f)
    {
        var t = Must(yol);
        Merkez(t, pos, boyut);
        var resim = ResimAl(t);
        // Taban renk = "ustune gelince" rengi; normal durum ColorBlock carpani ile koyulasir.
        ResimStil(resim, sChip, birincil ? new Color(1f, 0.69f, 0.125f, 1f) : new Color(0.22f, 0.27f, 0.33f, 1f), Image.Type.Sliced, true);
        var b = t.GetComponent<Button>();
        b.transition = Selectable.Transition.ColorTint;
        b.targetGraphic = resim;
        b.spriteState = default(SpriteState);
        var cb = b.colors;
        cb.normalColor = birincil ? new Color(0.88f, 0.88f, 0.88f, 1f) : new Color(0.42f, 0.42f, 0.42f, 1f);
        cb.highlightedColor = Color.white;
        cb.selectedColor = cb.normalColor;
        cb.pressedColor = birincil ? new Color(0.66f, 0.66f, 0.66f, 1f) : new Color(0.62f, 0.62f, 0.62f, 1f);
        cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.5f);
        cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
        b.colors = cb;
        Cerceve(t, sChipStroke, birincil ? new Color(1f, 1f, 1f, 0f) : new Color(1f, 1f, 1f, 0.22f));

        var yazi = t.Find("Text (TMP)");
        Germe(yazi, 0, 0, 0, 0);
        var tm = yazi.GetComponent<TextMeshProUGUI>();
        YaziStil(tm, russo, yaziBoyutu, birincil ? Koyu : Metin, TextAlignmentOptions.Center, 3f);
        tm.text = etiket;
    }

    static void AyarDugmesi(string yol, Vector2 pos)
    {
        var t = Must(yol);
        Merkez(t, pos, new Vector2(40f, 40f));
        var resim = ResimAl(t);
        ResimStil(resim, sChip, new Color(0.22f, 0.27f, 0.33f, 1f), Image.Type.Sliced, true);
        var b = t.GetComponent<Button>();
        b.transition = Selectable.Transition.ColorTint;
        b.targetGraphic = resim;
        b.spriteState = default(SpriteState);
        var cb = b.colors;
        cb.normalColor = new Color(0.42f, 0.42f, 0.42f, 1f); cb.highlightedColor = Color.white; cb.selectedColor = cb.normalColor;
        cb.pressedColor = new Color(0.62f, 0.62f, 0.62f, 1f); cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
        b.colors = cb;
        Cerceve(t, sChipStroke, new Color(1f, 1f, 1f, 0.22f));
        var ik = Cocuk(t, "Ikon");
        Merkez(ik, Vector2.zero, new Vector2(22f, 22f));
        var r = ResimAl(ik);
        ResimStil(r, iGear, Metin2, Image.Type.Simple);
        r.preserveAspect = true;
    }

    // ---- Ayarlar satirlari
    static void KaydiriciSatiri(string yol, float y)
    {
        var satir = Must(yol);
        Merkez(satir, new Vector2(0f, y), new Vector2(680f, 56f));
        var etiket = satir.Find("Text (TMP)");
        Yerlestir(etiket, Orta, Orta, new Vector2(0, 0.5f), new Vector2(-330f, 0f), new Vector2(260f, 40f));
        YaziStil(etiket.GetComponent<TMP_Text>(), liberation, 24f, Metin, TextAlignmentOptions.MidlineLeft, 1f, FontStyles.Bold);

        var kaydirici = satir.Find("Slider");
        Merkez(kaydirici, new Vector2(150f, 0f), new Vector2(340f, 30f));
        var zemin = kaydirici.Find("Background");
        Yerlestir(zemin, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Orta, Vector2.zero, new Vector2(0f, 8f));
        ResimStil(ResimAl(zemin), sPill, new Color(1f, 1f, 1f, 0.14f), Image.Type.Sliced, true);   // raycast: yoksa slider tiklanmaz (30.10)
        // Dolgu alani izle tam genislikte (iç boşluk yok): sol uçta gri iz kalmaz; tutamac (28 px) uç kısmı örter.
        var alan = kaydirici.Find("Fill Area");
        Yerlestir(alan, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Orta, new Vector2(0f, 0f), new Vector2(0f, 8f));
        var dolgu = alan.Find("Fill");
        Yerlestir(dolgu, new Vector2(0, 0), new Vector2(1, 1), Orta, Vector2.zero, new Vector2(0f, 0f));
        ResimStil(ResimAl(dolgu), sPill, Vurgu);
        var tutAlan = kaydirici.Find("Handle Slide Area");
        Yerlestir(tutAlan, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Orta, Vector2.zero, new Vector2(-28f, 28f));
        var tutamac = tutAlan.Find("Handle");
        Yerlestir(tutamac, new Vector2(1, 0), new Vector2(1, 1), Orta, Vector2.zero, new Vector2(28f, 0f));
        ResimStil(ResimAl(tutamac), sCircle, Metin, Image.Type.Simple, true);
        var s = kaydirici.GetComponent<Slider>();
        s.targetGraphic = tutamac.GetComponent<Image>();
        var cb = s.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.93f, 0.75f); cb.pressedColor = new Color(1f, 0.85f, 0.5f); cb.selectedColor = Color.white;
        s.colors = cb;
    }

    static void TiklamaSatiri(string yol, float y)
    {
        var satir = Must(yol);
        Merkez(satir, new Vector2(0f, y), new Vector2(680f, 56f));
        var etiket = satir.Find("Text (TMP)");
        Yerlestir(etiket, Orta, Orta, new Vector2(0, 0.5f), new Vector2(-330f, 0f), new Vector2(260f, 40f));
        YaziStil(etiket.GetComponent<TMP_Text>(), liberation, 24f, Metin, TextAlignmentOptions.MidlineLeft, 1f, FontStyles.Bold);

        var toggle = satir.Find("Toggle");
        Merkez(toggle, new Vector2(300f, 0f), new Vector2(40f, 40f));
        var kutu = toggle.Find("Background");
        Merkez(kutu, Vector2.zero, new Vector2(36f, 36f));
        ResimStil(ResimAl(kutu), sChip, new Color(0.10f, 0.13f, 0.17f, 1f), Image.Type.Sliced, true);
        Cerceve(kutu, sChipStroke, new Color(1f, 1f, 1f, 0.35f));
        var tik = kutu.Find("Checkmark");
        Merkez(tik, Vector2.zero, new Vector2(24f, 24f));
        var r = ResimAl(tik);
        ResimStil(r, iCheck, Vurgu, Image.Type.Simple);
        r.preserveAspect = true;
        toggle.GetComponent<Toggle>().targetGraphic = kutu.GetComponent<Image>();
    }
}
