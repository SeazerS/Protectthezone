using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// oyun açılınca (unity logosundan sonra) ilk ekran: WinterAp marka kartı (~5 sn), kullanıcının logosuyla (18.11 2. sürüm "ATEŞLEME"):
// karanlıkta enerjisiz amblem belirir, kenarları elektrikle titrer, 1.3'te gözler ateşlenir (flaş, şok dalgası, kıvılcım), amblem tam renkle dolar,
// arkada ışınlar döner, krom "WinterAp" yazısı yükselir ve üstünden ışık süpürür, "SUNAR"; bitince korku girişi (AcilisGirisi) başlar.
// Katmanlar Resources/Marka (logo_isle.py: amblem, amblem_koyu, amblem_kenar, amblem_parlama, gozler, goz_halo, yazi, isinlar, flare, kivilcim, parlama),
// ses Resources/Marka/marka_ses (marka_ses.py): _Yedek_Kod\Arac_18_11_marka. Bir tuşla atlanır, oturumda bir kez.
public class MarkaGirisi : MonoBehaviour
{
    // çizelge (sn) = marka_ses.py ile AYNI
    const float TSarj = 0.35f, TAtes = 1.3f, TYazi = 1.7f, TSupur = 2.05f, SupurSure = 0.75f, TSunar = 2.95f, TSonum = 4.35f, TSon = 4.95f;
    const float AmblemBoy = 700f, YaziGen = 1000f;
    // gözlerin amblem karesindeki yeri (logo_isle.py yazdırır): x 0.5, y normalize
    const float GozY = 0.474f, GozX = 0.15f;

    static bool gosterildi;
    static MarkaGirisi etkin;
    public static bool Calisiyor => etkin != null && !etkin.gecis;
    public static Canvas Tuval => etkin != null ? etkin.tuval : null;
    public static float Zamani => etkin != null && !etkin.gecis ? etkin.gecenSure : -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { gosterildi = false; etkin = null; }

    // oyun otomasyonu (batch) marka kartını atlar, -markaGoster ile açılır
    static bool Atlanmali()
    {
        if (gosterildi) return true;
        return Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-markaGoster") < 0;
    }

    public static void Baslat(TMP_FontAsset font, Action bitince)
    {
        if (Atlanmali()) { bitince?.Invoke(); return; }
        gosterildi = true;
        var go = new GameObject("MarkaGirisi", typeof(RectTransform));
        go.AddComponent<MarkaGirisi>().Kur(font, bitince);
    }

    public static void Atla() { if (etkin != null) etkin.Gec(true); }

    // ---------------- durum ----------------
    TMP_FontAsset font;
    Action bitince;
    Canvas tuval;
    RectTransform kok, supurMaske;
    Image zemin, vinyet, isinlar, amblemParlama, amblemKoyu, amblemKenar, amblem, gozHalo, gozler, flareSol, flareSag, halka, flas, yazi, supurKopya, perde;
    readonly List<Image> kivilcimlar = new List<Image>();
    readonly List<Vector4> kivilcimVeri = new List<Vector4>();   // yön x, yön y, hız, boy
    readonly List<Image> tozlar = new List<Image>();
    readonly List<Vector4> tozVeri = new List<Vector4>();
    TextMeshProUGUI sunar;
    AudioSource ses, menuMuzik, ruzgar;
    bool basladi, gecis, menuyeGecildi, atlandi, navAcikti, bitti;
    float bas, gecisBas, gecenSure, kenarSonra, kenarSeviye, perdeBas;
    static readonly Vector2 AmblemMerkez = new Vector2(0f, 140f), YaziMerkez = new Vector2(0f, -262f), SunarMerkez = new Vector2(0f, -384f);
    static Sprite radyal;

    void Kur(TMP_FontAsset f, Action b)
    {
        font = f;
        bitince = b;
        etkin = this;

        tuval = gameObject.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 5100;
        var olcek = gameObject.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcek.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        kok = (RectTransform)transform;
        var orta = new Vector2(0.5f, 0.5f);

        zemin = Resim(kok, "Zemin", new Color(0.012f, 0.016f, 0.03f, 1f), null);
        Doldur(zemin.rectTransform);
        zemin.raycastTarget = true;
        vinyet = Resim(kok, "Vinyet", new Color(0.05f, 0.18f, 0.42f, 0f), RadyalSprite());
        Dizilis(vinyet.rectTransform, orta, orta, AmblemMerkez + new Vector2(0f, -40f), new Vector2(2400f, 1700f));
        // arkada yavaş dönen ışınlar
        isinlar = Resim(kok, "Isinlar", new Color(1f, 1f, 1f, 0f), Doku("Marka/isinlar"));
        Dizilis(isinlar.rectTransform, orta, orta, AmblemMerkez, new Vector2(2000f, 2000f));
        // toz: ateşlemeden önce ağır ağır yükselen küçük noktalar
        var kivilcimSprite = Doku("Marka/kivilcim") ?? RadyalSprite();
        for (int i = 0; i < 22; i++)
        {
            var d = Resim(kok, "Toz" + i, new Color(0.55f, 0.8f, 1f, 0f), kivilcimSprite);
            float boy = Random.Range(3f, 7f);
            Dizilis(d.rectTransform, orta, orta, Vector2.zero, new Vector2(boy, boy));
            tozlar.Add(d);
            tozVeri.Add(new Vector4(Random.Range(-900f, 900f), Random.Range(-540f, 540f), Random.Range(14f, 36f), Random.Range(0f, 6.28f)));
        }
        // dış parlama, enerjisiz amblem, elektrik kenar, tam amblem, gözler
        amblemParlama = Resim(kok, "AmblemParlama", new Color(1f, 1f, 1f, 0f), Doku("Marka/amblem_parlama"));
        Dizilis(amblemParlama.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        amblemKoyu = Resim(kok, "AmblemKoyu", new Color(1f, 1f, 1f, 0f), Doku("Marka/amblem_koyu"));
        Dizilis(amblemKoyu.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        amblemKenar = Resim(kok, "AmblemKenar", new Color(1f, 1f, 1f, 0f), Doku("Marka/amblem_kenar"));
        Dizilis(amblemKenar.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        amblem = Resim(kok, "Amblem", new Color(1f, 1f, 1f, 0f), Doku("Marka/amblem"));
        Dizilis(amblem.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        gozHalo = Resim(kok, "GozHalo", new Color(1f, 1f, 1f, 0f), Doku("Marka/goz_halo"));
        Dizilis(gozHalo.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        gozler = Resim(kok, "Gozler", new Color(1f, 1f, 1f, 0f), Doku("Marka/gozler"));
        Dizilis(gozler.rectTransform, orta, orta, AmblemMerkez, new Vector2(AmblemBoy, AmblemBoy));
        // gözlerde anamorfik flare (iki göz hizasında yatay ışık)
        var flareSprite = Doku("Marka/flare");
        Vector2 gozMerkez = AmblemMerkez + new Vector2(0f, (0.5f - GozY) * AmblemBoy);
        flareSol = Resim(kok, "FlareSol", new Color(1f, 1f, 1f, 0f), flareSprite);
        Dizilis(flareSol.rectTransform, orta, orta, gozMerkez + new Vector2(-AmblemBoy * GozX, 0f), new Vector2(900f, 70f));
        flareSag = Resim(kok, "FlareSag", new Color(1f, 1f, 1f, 0f), flareSprite);
        Dizilis(flareSag.rectTransform, orta, orta, gozMerkez + new Vector2(AmblemBoy * GozX, 0f), new Vector2(900f, 70f));
        // şok dalgası halkası + kıvılcımlar
        var parlamaSprite = Doku("Marka/parlama") ?? RadyalSprite();
        halka = Resim(kok, "Halka", new Color(0.5f, 0.85f, 1f, 0f), parlamaSprite);
        Dizilis(halka.rectTransform, orta, orta, gozMerkez, new Vector2(700f, 700f));
        for (int i = 0; i < 40; i++)
        {
            var k = Resim(kok, "Kivilcim" + i, new Color(0.7f, 0.9f, 1f, 0f), kivilcimSprite);
            float boy = Random.Range(4f, 11f);
            Dizilis(k.rectTransform, orta, orta, gozMerkez, new Vector2(boy * 2.2f, boy));
            float a = Random.Range(0f, Mathf.PI * 2f);
            kivilcimlar.Add(k);
            kivilcimVeri.Add(new Vector4(Mathf.Cos(a), Mathf.Sin(a) * 0.6f, Random.Range(500f, 1500f), boy));
        }
        // yazı işareti + ışık süpürmesi (maskeli parlak kopya)
        var yaziSprite = Doku("Marka/yazi");
        float yh = yaziSprite != null ? YaziGen * yaziSprite.rect.height / yaziSprite.rect.width : 175f;
        yazi = Resim(kok, "Yazi", new Color(1f, 1f, 1f, 0f), yaziSprite);
        Dizilis(yazi.rectTransform, orta, orta, YaziMerkez, new Vector2(YaziGen, yh));
        var mg = new GameObject("SupurMaske", typeof(RectTransform));
        mg.transform.SetParent(kok, false);
        supurMaske = (RectTransform)mg.transform;
        Dizilis(supurMaske, orta, orta, YaziMerkez + new Vector2(-900f, 0f), new Vector2(170f, yh + 60f));
        mg.AddComponent<RectMask2D>();
        supurKopya = Resim(supurMaske, "SupurKopya", new Color(1f, 1f, 1f, 0f), yaziSprite);
        Dizilis(supurKopya.rectTransform, orta, orta, new Vector2(900f, 0f), new Vector2(YaziGen, yh));
        sunar = Yazi(kok, "Sunar", "SUNAR", 26f, new Color(0.6f, 0.75f, 0.9f, 0f), 18f);
        Dizilis(sunar.rectTransform, orta, orta, SunarMerkez, new Vector2(600f, 40f));
        flas = Resim(kok, "Flas", new Color(0.85f, 0.95f, 1f, 0f), null); Doldur(flas.rectTransform);
        perde = Resim(kok, "Perde", new Color(0f, 0f, 0f, 1f), null); Doldur(perde.rectTransform);
        foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;

        var kut = SesKutuphanesi.Al();
        ses = gameObject.AddComponent<AudioSource>();
        ses.playOnAwake = false;
        ses.spatialBlend = 0f;
        ses.clip = Resources.Load<AudioClip>("Marka/marka_ses");
        ses.volume = 0.9f;
        if (kut != null) ses.outputAudioMixerGroup = kut.muzikGrubu;
        // menü müziği marka kartı boyunca sussun (korku girişinin sonunda kendisi başlatır); menü rüzgârı da kartın altında çalıyordu
        foreach (var a in FindObjectsOfType<AudioSource>(true))
        {
            if (a == ses || a.clip == null) continue;
            if (menuMuzik == null && a.clip.name == "menu_muzik") { menuMuzik = a; a.Stop(); }
            else if (ruzgar == null && a.clip.name == "ruzgar_gece") { ruzgar = a; a.Stop(); }
        }
        Cursor.visible = false;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) { navAcikti = es.sendNavigationEvents; es.sendNavigationEvents = false; es.SetSelectedGameObject(null); }
        Zaman(0f);
    }

    Sprite Doku(string yol)
    {
        var t = Resources.Load<Texture2D>(yol);
        if (t == null) { Debug.LogWarning("Marka girisi dokusu yok: " + yol); return null; }
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
    }

    static Image Resim(Transform ust, string ad, Color renk, Sprite sprite)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ust, false);
        var im = go.AddComponent<Image>();
        im.sprite = sprite;
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    TextMeshProUGUI Yazi(Transform ust, string ad, string metni, float boyut, Color renk, float aralik)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ust, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metni;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = TextAlignmentOptions.Center;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Doldur(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void Dizilis(RectTransform r, Vector2 capa, Vector2 pivot, Vector2 konum, Vector2 boyut) { r.anchorMin = r.anchorMax = capa; r.pivot = pivot; r.anchoredPosition = konum; r.sizeDelta = boyut; }
    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ara(float t, float a, float b) => Yumusak((t - a) / (b - a));

    // ---------------- zaman ----------------
    void Update()
    {
        if (!basladi)
        {
            basladi = true;
            bas = Time.time;
            if (ses != null && ses.clip != null) ses.Play();
            return;
        }
        gecenSure = Time.time - bas;
        if (gecis) { GecisGuncelle(); return; }
        if (!menuyeGecildi && gecenSure > 0.6f && Input.anyKeyDown) { Gec(true); return; }
        Zaman(gecenSure);
        if (gecenSure >= TSon) Gec(false);
    }

    void Zaman(float t)
    {
        bool ates = t >= TAtes;
        float sarj = Ara(t, TSarj, TAtes - 0.1f);                     // enerji dolumu
        float nefes = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
        Vector2 suzul = new Vector2(0f, 3f * Mathf.Sin(t * 1.2f));
        float vur = ates ? 1f + 0.07f * Mathf.Exp(-(t - TAtes) / 0.12f) * Mathf.Cos((t - TAtes) * 22f) : 1f;   // ateşlemede yumruk
        // şarj titremesi: amblem hafifçe sarsılır
        Vector2 sars = !ates && t > TSarj ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 2.5f * sarj : Vector2.zero;
        Vector2 merkez = AmblemMerkez + suzul + sars;
        foreach (var im in new[] { amblemParlama, amblemKoyu, amblemKenar, amblem, gozHalo, gozler })
        {
            im.rectTransform.anchoredPosition = merkez;
            im.rectTransform.localScale = Vector3.one * (ates ? vur : Mathf.Lerp(1.12f, 1f, sarj));
        }
        // enerjisiz amblem belirir, ateşlemede tam renge geçer
        float koyuA = Ara(t, TSarj, TSarj + 0.6f) * (ates ? 1f - Ara(t, TAtes, TAtes + 0.12f) : 1f);
        amblemKoyu.color = new Color(1f, 1f, 1f, koyuA);
        float tamA = ates ? Ara(t, TAtes, TAtes + 0.12f) : 0f;
        float isik = ates ? 0.94f + 0.06f * nefes : 1f;
        amblem.color = new Color(isik, 0.97f + 0.03f * isik, 1f, tamA);
        // elektrik kenarı: rastgele titrek, dolum arttıkça sıklaşır; ateşlemede patlayıp söner
        if (t >= kenarSonra) { kenarSonra = t + Random.Range(0.03f, 0.1f); kenarSeviye = Random.value < 0.35f + 0.55f * sarj ? Random.Range(0.4f, 1f) : Random.Range(0f, 0.25f); }
        float kenarA = !ates ? kenarSeviye * (0.25f + 0.75f * sarj) * Ara(t, TSarj + 0.15f, TSarj + 0.5f) : 1.2f * Mathf.Exp(-(t - TAtes) / 0.25f);
        amblemKenar.color = new Color(1f, 1f, 1f, Mathf.Clamp01(kenarA));
        // dış parlama: dolumla artar, ateşlemede patlar, sonra nefes
        float pa = !ates ? 0.12f + 0.3f * sarj * (0.6f + 0.4f * kenarSeviye) : 0.9f * Mathf.Exp(-(t - TAtes) / 0.5f) + 0.5f + 0.1f * nefes;
        amblemParlama.color = new Color(1f, 1f, 1f, Mathf.Clamp01(pa));
        // gözler: ateşlemede flaşla açılır, halo nefes alır; flare yatay açılıp kapanır
        float gozA = ates ? Ara(t, TAtes, TAtes + 0.06f) : 0f;
        gozler.color = new Color(1f, 1f, 1f, gozA);
        gozHalo.color = new Color(1f, 1f, 1f, ates ? Mathf.Clamp01(1.3f * Mathf.Exp(-(t - TAtes) / 0.35f) + 0.45f + 0.15f * nefes) : 0f);
        float fl = ates ? Mathf.Exp(-(t - TAtes) / 0.4f) : 0f;
        float flGen = ates ? Mathf.Lerp(0.2f, 1.6f, Ara(t, TAtes, TAtes + 0.45f)) : 0.2f;
        foreach (var fr in new[] { flareSol, flareSag })
        {
            fr.color = new Color(1f, 1f, 1f, 0.95f * fl);
            fr.rectTransform.localScale = new Vector3(flGen, 1f - 0.5f * Ara(t, TAtes, TAtes + 0.45f), 1f);
            fr.rectTransform.anchoredPosition += sars;
        }
        flareSol.rectTransform.anchoredPosition = AmblemMerkez + suzul + new Vector2(-AmblemBoy * GozX, (0.5f - GozY) * AmblemBoy);
        flareSag.rectTransform.anchoredPosition = AmblemMerkez + suzul + new Vector2(AmblemBoy * GozX, (0.5f - GozY) * AmblemBoy);
        // flaş + şok dalgası
        float fu = ates ? Mathf.Exp(-(t - TAtes) / 0.1f) : 0f;
        flas.color = new Color(0.85f, 0.95f, 1f, 0.38f * fu);
        float hu = ates ? Mathf.Clamp01((t - TAtes) / 0.8f) : 0f;
        halka.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 3.4f, Yumusak(hu));
        halka.color = new Color(0.5f, 0.85f, 1f, ates && hu < 1f ? 0.55f * (1f - hu) * (1f - hu) : 0f);
        // ışınlar: ateşlemeden sonra belirir, yavaş döner
        isinlar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 6f);
        isinlar.color = new Color(1f, 1f, 1f, ates ? 0.32f * Ara(t, TAtes, TAtes + 0.6f) * (0.85f + 0.15f * nefes) : 0f);
        vinyet.color = new Color(0.05f, 0.18f, 0.42f, 0.12f + 0.28f * sarj + (ates ? 0.12f : 0f));
        // kıvılcımlar: ateşlemede patlar, sürtünmeyle yavaşlar, söner
        for (int i = 0; i < kivilcimlar.Count; i++)
        {
            var v = kivilcimVeri[i];
            if (!ates) { kivilcimlar[i].color = new Color(0.7f, 0.9f, 1f, 0f); continue; }
            float u = t - TAtes;
            float yol = v.z * (1f - Mathf.Exp(-u / 0.28f)) * 0.28f;
            Vector2 p = AmblemMerkez + new Vector2(0f, (0.5f - GozY) * AmblemBoy) + new Vector2(v.x, v.y) * yol - new Vector2(0f, 90f * u * u);
            kivilcimlar[i].rectTransform.anchoredPosition = p;
            kivilcimlar[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            kivilcimlar[i].color = new Color(0.7f, 0.9f, 1f, Mathf.Clamp01(1.2f - u / 1.1f));
        }
        // toz: ağır ağır yükselir
        float tozA = Ara(t, 0.3f, 1.2f);
        for (int i = 0; i < tozlar.Count; i++)
        {
            var v = tozVeri[i];
            float y = v.y + v.z * t; float tur = Mathf.Repeat(y + 560f, 1120f) - 560f;
            tozlar[i].rectTransform.anchoredPosition = new Vector2(v.x + 14f * Mathf.Sin(t * 0.7f + v.w), tur);
            tozlar[i].color = new Color(0.55f, 0.8f, 1f, tozA * (0.12f + 0.18f * (0.5f + 0.5f * Mathf.Sin(t * 1.9f + v.w))));
        }
        // yazı: yükselerek belirir; ışık süpürmesi
        float yu = Ara(t, TYazi, TYazi + 0.55f);
        yazi.color = new Color(1f, 1f, 1f, yu);
        yazi.rectTransform.anchoredPosition = YaziMerkez + new Vector2(0f, 36f * (1f - yu));
        float su = (t - TSupur) / SupurSure;
        bool supur = su >= 0f && su <= 1f;
        float sx = Mathf.Lerp(-YaziGen * 0.62f, YaziGen * 0.62f, Yumusak(su));
        supurMaske.anchoredPosition = YaziMerkez + new Vector2(sx, 0f);
        supurKopya.rectTransform.anchoredPosition = new Vector2(-sx, 0f);
        supurKopya.color = new Color(1f, 1f, 1f, supur ? 0.85f * Mathf.Sin(su * Mathf.PI) : 0f);
        float sn = Ara(t, TSunar, TSunar + 0.6f);
        sunar.color = new Color(0.6f, 0.75f, 0.9f, 0.75f * sn);
        sunar.characterSpacing = Mathf.Lerp(30f, 18f, sn);
        // perde: başta açılır, sonda kapanır
        float perdeA = 1f - Ara(t, 0.05f, 0.45f);
        if (t >= TSonum) perdeA = Ara(t, TSonum, TSon);
        perde.color = new Color(0f, 0f, 0f, perdeA);
    }

    // ---------------- geçiş ----------------
    void Gec(bool atla)
    {
        if (menuyeGecildi) return;
        menuyeGecildi = true;
        atlandi = atla;
        gecis = true;
        gecisBas = Time.time;
        // son kararmada atlanınca perde o anki koyuluğundan devam etsin (sıfırdan başlayınca logo bir an yeniden parlıyordu)
        perdeBas = perde != null ? perde.color.a : 0f;
        if (!atla) Bitir();
    }

    void GecisGuncelle()
    {
        float s = Time.time - gecisBas;
        float u = Mathf.Clamp01(s / 0.4f);
        perde.color = new Color(0f, 0f, 0f, Mathf.Lerp(perdeBas, 1f, u));
        // kendiliğinden bitişte sesin kuyruğu kısılmaz, yalnız atlanınca
        if (atlandi && ses != null) ses.volume = 0.9f * (1f - Yumusak(s / 0.35f));
        if (u >= 1f) Bitir();
    }

    void Bitir()
    {
        if (tuval == null || !tuval.enabled) return;
        bitti = true;
        Cursor.visible = true;
        NavGeriVer();
        tuval.enabled = false;
        var b = bitince; bitince = null;
        b?.Invoke();
        // korku girişi başlamadıysa rüzgârı geri açacak kimse yok
        if (ruzgar != null && !AcilisGirisi.Calisiyor) ruzgar.Play();
        // sesin kuyruğu bitsin
        if (ses == null || atlandi || !ses.isPlaying) Destroy(gameObject);
        else Destroy(gameObject, Mathf.Max(0.1f, ses.clip.length - ses.time + 0.1f));
    }

    void NavGeriVer()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) es.sendNavigationEvents = navAcikti || es.sendNavigationEvents;
        navAcikti = false;
    }

    void OnDestroy()
    {
        NavGeriVer();
        if (etkin == this) etkin = null;
        // kart bittiyse imleç artık korku girişinin (o gizledi); burada açılınca giriş boyunca fare oku görünüyordu
        if (!bitti) Cursor.visible = true;
    }

    static Sprite RadyalSprite()
    {
        if (radyal != null) return radyal;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 2.2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        radyal = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return radyal;
    }
}
