using UnityEngine;

// Tek bir Directional Light hem gunes hem ay olarak kullanilir. Butun
// degerler (isik, golge, ambient, sis, skybox) her karede TEK bir kaynaktan,
// gunesin ufka gore yuksekliginden hesaplanir - boylece birbirinden kopuk
// saat araliklari yuzunden olusan uyumsuzluklar (gece gunes ufukta duz isik
// vurmasi, sabah aniden aydinlanma, skybox'un kararip geri acilmamasi) olmaz.
public class GeceGunduzSistemi : MonoBehaviour
{
    [Header("Skybox (2 materyal yeter)")]
    public Material gunduzSkybox;
    public Material aksamSkybox;

    [Header("Gunes / Ay (tek Directional Light)")]
    public Light gunes;

    [Header("Zaman")]
    [Tooltip("Bir tam gunun (24 saat) gercek dakika cinsinden suresi.")]
    public float gununSuresi = 15f;
    public float baslangicSaati = 8f;
    [Tooltip("Gunesin ufuktan ciktigi saat.")]
    public float gunDogumu = 6f;
    [Tooltip("Gunesin ufuktan battigi saat.")]
    public float gunBatimi = 19f;

    [Header("Gunes Renkleri")]
    public Color gunduzIsigiRengi = new Color(1f, 0.95f, 0.8f);
    [Tooltip("Gunes ufka yakinken (dogum/batim) isigin rengi.")]
    public Color ufukIsigiRengi = new Color(1f, 0.55f, 0.3f);
    public Color geceIsigiRengi = new Color(0.15f, 0.15f, 0.35f);
    public float gunduzYogunluk = 0.5f;
    [Tooltip("Ay isiginin yogunlugu.")]
    public float geceYogunluk = 0.04f;

    [Header("Gunes Yuksekligi (golge acisi)")]
    [Tooltip("Ogle vakti gunesin ufuktan ne kadar yukselecegi (derece). 90 = tam basucu.")]
    public float azamiYukseklikAcisi = 80f;
    [Tooltip("Gece yarisi ayin ufuktan ne kadar yukselecegi (derece).")]
    public float ayAzamiYukseklik = 55f;
    [Tooltip("Ogle vakti gunesin bulundugu pusula yonu.")]
    public float gunesYatayDonus = 170f;
    [Tooltip("Gunesin dogudan batiya gun boyunca katettigi yatay yay (derece).")]
    public float yatayYay = 160f;

    [Header("Golgeler")]
    public LightShadows golgeTipi = LightShadows.Soft;
    [Range(0f, 1f)] public float gunduzGolgeGucu = 1f;
    [Range(0f, 1f)] public float geceGolgeGucu = 0.35f;
    [Tooltip("Gunes/ay ufka bu aciya (derece) kadar yaklasinca isik ve golge yumusakca sifira iner.")]
    public float ufukSonumAcisi = 10f;

    [Header("Alacakaranlik")]
    [Tooltip("Gunes ufkun bu kadar (derece) altindan ustune cikana kadar ambient/sis/skybox geceden gunduze gecer.")]
    public float alacakaranlikAcisi = 8f;

    [Header("Ambient")]
    public Color gunduzAmbient = new Color(0.45f, 0.47f, 0.55f);
    public Color geceAmbient = new Color(0.03f, 0.03f, 0.07f);

    [Header("Fog")]
    public Color gunduzFog = new Color(0.68f, 0.78f, 0.88f);
    public Color geceFog = new Color(0.02f, 0.02f, 0.05f);
    public float gunduzFogYog = 0.008f;
    public float geceFogYog = 0.022f;

    [Header("UI")]
    public TMPro.TextMeshProUGUI saatText;

    [Header("Skybox Parlaklik")]
    public float gunduzParlaklik = 1f;
    public float aksamParlaklik = 1f;
    [Tooltip("Iki skybox'in yer degistirdigi an (alacakaranligin ortasi) parlaklik bu orana iner - gecis goze batmaz.")]
    [Range(0f, 1f)] public float gecisMinParlaklik = 0.2f;

    [Header("Bulut Hareketi")]
    public float bulutHizi = 0.5f;

    // --- private ---
    private float mevcutSaat;
    private float gunSuresiSaniye;

    private Material gunduzInst;
    private Material aksamInst;
    private float gunduzTabanExposure = 1f, aksamTabanExposure = 1f;
    private Color gunduzTabanTint = Color.gray, aksamTabanTint = Color.gray;

    private float bulutRotasyonu;
    private float sonGIAgirligi = -1f;

    // 0 = tam gunduz, 1 = tam gece (alacakaranlikta arada). GameManager gece
    // zorlugu icin okur.
    public float GeceAgirligi { get; private set; }
    public bool GeceMi => GeceAgirligi > 0.5f;

    void Start()
    {
        mevcutSaat = Mathf.Repeat(baslangicSaati, 24f);
        gunSuresiSaniye = Mathf.Max(1f, gununSuresi * 60f);

        // Asset'in kendisine dokunmamak icin kopyalar uzerinde calisiyoruz.
        if (gunduzSkybox != null) gunduzInst = new Material(gunduzSkybox);
        if (aksamSkybox != null) aksamInst = new Material(aksamSkybox);
        TabanDegerleriOku(gunduzInst, ref gunduzTabanExposure, ref gunduzTabanTint);
        TabanDegerleriOku(aksamInst, ref aksamTabanExposure, ref aksamTabanTint);

        if (gunduzInst != null && gunduzInst.HasProperty("_Rotation"))
            bulutRotasyonu = gunduzInst.GetFloat("_Rotation");

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = true;
        if (gunes != null) RenderSettings.sun = gunes;

        HerSeyiGuncelle();
    }

    void Update()
    {
        mevcutSaat += (24f / gunSuresiSaniye) * Time.deltaTime;
        if (mevcutSaat >= 24f) mevcutSaat -= 24f;

        bulutRotasyonu = Mathf.Repeat(bulutRotasyonu + bulutHizi * Time.deltaTime, 360f);

        HerSeyiGuncelle();
    }

    void HerSeyiGuncelle()
    {
        GokHesapla(mevcutSaat, out float yukseklik, out float yatayOran);

        // 0 = tam gece, 1 = tam gunduz. Ambient, sis ve skybox bunu kullanir.
        float gunduzAgirligi = Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(-alacakaranlikAcisi, alacakaranlikAcisi, yukseklik));
        GeceAgirligi = 1f - gunduzAgirligi;

        IsikGuncelle(yukseklik, yatayOran);
        AmbientFogGuncelle(gunduzAgirligi);
        SkyboxGuncelle(gunduzAgirligi);
        UIGuncelle();
    }

    // yukseklik > 0: gunes ufkun uzerinde (derece). yukseklik < 0: gece,
    // degeri ayin yuksekligi (eksi isaretli). yatayOran 0..1, dogudan batiya.
    void GokHesapla(float saat, out float yukseklik, out float yatayOran)
    {
        float gunUzunlugu = Mathf.Clamp(gunBatimi - gunDogumu, 1f, 23f);
        float gunOrani = (saat - gunDogumu) / gunUzunlugu;

        if (gunOrani >= 0f && gunOrani <= 1f)
        {
            yatayOran = gunOrani;
            yukseklik = Mathf.Sin(gunOrani * Mathf.PI) * azamiYukseklikAcisi;
        }
        else
        {
            float geceUzunlugu = 24f - gunUzunlugu;
            float geceOrani = Mathf.Repeat(saat - gunBatimi, 24f) / geceUzunlugu;
            yatayOran = geceOrani;
            yukseklik = -Mathf.Sin(geceOrani * Mathf.PI) * ayAzamiYukseklik;
        }
    }

    void IsikGuncelle(float yukseklik, float yatayOran)
    {
        if (gunes == null) return;

        bool gunduzMu = yukseklik >= 0f;
        float isikAcisi = Mathf.Abs(yukseklik);

        // Ufka yaklastikca isik ve golge yumusakca sifira iner. Gunesten aya
        // gecis tam ufukta (ikisi de sifirken) oldugu icin isik zipla(ma)z.
        float sonum = Mathf.SmoothStep(0f, 1f, isikAcisi / Mathf.Max(0.01f, ufukSonumAcisi));

        float yatay = gunesYatayDonus + Mathf.Lerp(-yatayYay * 0.5f, yatayYay * 0.5f, yatayOran);
        // Cok yatay acilarda golgeler sonsuz uzayip titresmesin diye en az 2 derece.
        gunes.transform.rotation = Quaternion.Euler(Mathf.Max(2f, isikAcisi), yatay, 0f);

        float yogunluk;
        float golgeGucu;
        if (gunduzMu)
        {
            float ogleOrani = Mathf.SmoothStep(0f, 1f, isikAcisi / 30f);
            gunes.color = Color.Lerp(ufukIsigiRengi, gunduzIsigiRengi, ogleOrani);
            yogunluk = gunduzYogunluk * sonum;
            golgeGucu = gunduzGolgeGucu * sonum;
        }
        else
        {
            gunes.color = geceIsigiRengi;
            yogunluk = geceYogunluk * sonum;
            golgeGucu = geceGolgeGucu * sonum;
        }

        gunes.intensity = yogunluk;
        gunes.shadowStrength = golgeGucu;
        // Isik neredeyse sifirken golge haritasi cizmeye gerek yok.
        gunes.shadows = (yogunluk > 0.002f && golgeGucu > 0.01f) ? golgeTipi : LightShadows.None;
    }

    void AmbientFogGuncelle(float gunduzAgirligi)
    {
        RenderSettings.ambientLight = Color.Lerp(geceAmbient, gunduzAmbient, gunduzAgirligi);
        RenderSettings.fogColor = Color.Lerp(geceFog, gunduzFog, gunduzAgirligi);
        RenderSettings.fogDensity = Mathf.Lerp(geceFogYog, gunduzFogYog, gunduzAgirligi);
    }

    void SkyboxGuncelle(float gunduzAgirligi)
    {
        bool gunduzGok = gunduzAgirligi >= 0.5f;
        Material hedef = gunduzGok ? gunduzInst : aksamInst;
        if (hedef == null) hedef = gunduzGok ? aksamInst : gunduzInst;
        if (hedef == null) return;

        // Alacakaranligin ortasinda (0.5) iki gok de en karanlik halinde,
        // tam o an yer degistiriyorlar.
        float k = gunduzGok
            ? Mathf.InverseLerp(0.5f, 1f, gunduzAgirligi)
            : Mathf.InverseLerp(0.5f, 0f, gunduzAgirligi);
        float carpan = Mathf.Lerp(gecisMinParlaklik, 1f, k)
            * (hedef == gunduzInst ? gunduzParlaklik : aksamParlaklik);
        BrightnessAyarla(hedef, carpan);

        if (hedef.HasProperty("_Rotation"))
            hedef.SetFloat("_Rotation", bulutRotasyonu);

        bool degisti = RenderSettings.skybox != hedef;
        if (degisti) RenderSettings.skybox = hedef;

        // Ortam yansimalarini tazele - her karede degil, gercekten degisince.
        if (degisti || Mathf.Abs(gunduzAgirligi - sonGIAgirligi) > 0.05f)
        {
            sonGIAgirligi = gunduzAgirligi;
            DynamicGI.UpdateEnvironment();
        }
    }

    void TabanDegerleriOku(Material mat, ref float exposure, ref Color tint)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Exposure")) exposure = mat.GetFloat("_Exposure");
        if (mat.HasProperty("_Tint")) tint = mat.GetColor("_Tint");
    }

    // deger, materyalin KENDI orijinal parlakligina gore carpandir (1 = orijinal).
    public void BrightnessAyarla(Material mat, float deger)
    {
        if (mat == null) return;
        bool gunduzMat = mat == gunduzInst;
        float tabanExposure = gunduzMat ? gunduzTabanExposure : aksamTabanExposure;
        Color tabanTint = gunduzMat ? gunduzTabanTint : aksamTabanTint;

        if (mat.HasProperty("_Exposure"))
        {
            mat.SetFloat("_Exposure", tabanExposure * deger);
            return;
        }
        if (mat.HasProperty("_Tint"))
        {
            mat.SetColor("_Tint", new Color(tabanTint.r * deger, tabanTint.g * deger, tabanTint.b * deger, tabanTint.a));
        }
    }

    void UIGuncelle()
    {
        if (saatText == null) return;
        saatText.text = SaatiAl();
    }

    public string SaatiAl()
    {
        int s = Mathf.FloorToInt(mevcutSaat);
        int d = Mathf.FloorToInt((mevcutSaat - s) * 60f);
        return string.Format("{0:00}:{1:00}", s, d);
    }

    public void SabahOldu()
    {
        mevcutSaat = gunDogumu;
        HerSeyiGuncelle();
    }
}
