using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// oyun açılınca (unity logosundan sonra) ana menüden önce 19.5 sn korku girişi, 7. sürüm "ŞEBEKE" (18.11): oyunun gerçek 3B sahnesinde çekilmiş
// sinematik, jeneratöre bağlı lambalar uzaktan yakına ölür, karanlıkta sürü, ışıklar yanınca sokak dolu (StreamingAssets/Acilis/acilis.mp4;
// çekim: _Yedek_Kod\Arac_17_11_acilis4\SebekeSinematik.cs + ses_uret7.py). Bir tuşla atlanır, oturumda bir kez; video açılamazsa menüye geçer.
// Ses videonun içinde, müzik mixer grubundan çalar.
public class AcilisGirisi : MonoBehaviour
{
    const string VideoYolu = "Acilis/acilis.mp4";
    const float HazirlikBekleme = 4f;   // bu sürede hazır olmazsa (bozuk dosya / kodek yok) menüye

    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    static bool gosterildi;
    static AcilisGirisi etkin;
    public static bool Calisiyor => etkin != null && !etkin.gecis;
    public static Canvas Tuval => etkin != null ? etkin.tuval : null;
    // videodaki an (sn); oynamıyorsa -1
    public static float Zamani => etkin != null && etkin.oynuyor && !etkin.gecis ? (float)etkin.video.time : -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { gosterildi = false; etkin = null; }

    // oyun otomasyonu (batch) girişi atlar, -acilisGoster ile açılır
    static bool Atlanmali()
    {
        if (gosterildi) return true;
        return Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-acilisGoster") < 0;
    }

    // girişi başlatır; bitince (ya da hiç oynamayacaksa hemen) bitince çağrılır
    public static void Baslat(TMP_FontAsset font, Action bitince)
    {
        if (Atlanmali()) { bitince?.Invoke(); return; }
        gosterildi = true;
        var go = new GameObject("AcilisGirisi", typeof(RectTransform));
        go.AddComponent<AcilisGirisi>().Kur(font, bitince);
    }

    public static void Atla() { if (etkin != null) etkin.Gec(true); }

    // ---------------- durum ----------------
    TMP_FontAsset font;
    Action bitince;
    Canvas tuval;
    RectTransform kok;
    Image zemin;
    RawImage goruntu;
    TextMeshProUGUI atlaYazi;
    VideoPlayer video;
    AudioSource ses, menuMuzik;
    RenderTexture rt;
    float menuSesi, bas, gecisBas, kareBekleme;
    bool gecis, menuyeGecildi, atlandi, navAcikti, oynuyor, hataVar;
    string hataMetni;

    void Kur(TMP_FontAsset f, Action b)
    {
        font = f;
        bitince = b;
        etkin = this;
        bas = Time.time;

        tuval = gameObject.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 5000;
        var olcek = gameObject.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcek.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        kok = (RectTransform)transform;

        var zg = new GameObject("Zemin", typeof(RectTransform));
        zg.transform.SetParent(kok, false);
        zemin = zg.AddComponent<Image>();
        zemin.color = Color.black;
        zemin.raycastTarget = true;   // altındaki menü düğmeleri tıklanmasın
        Doldur((RectTransform)zg.transform);

        // video 16:9 sığdırılır (geniş / dar ekranda siyah bant)
        var vg = new GameObject("Video", typeof(RectTransform));
        vg.transform.SetParent(kok, false);
        goruntu = vg.AddComponent<RawImage>();
        goruntu.color = Color.white;
        goruntu.raycastTarget = false;
        var vr = (RectTransform)vg.transform;
        vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 0.5f);
        var sigdir = vg.AddComponent<AspectRatioFitter>();
        sigdir.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        sigdir.aspectRatio = 16f / 9f;
        rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        rt.Create();
        goruntu.texture = rt;
        goruntu.enabled = false;   // ilk kare gelene kadar siyah

        atlaYazi = Yazi(kok, "Atla", "ATLAMAK İÇİN BİR TUŞA BASIN", 20f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.BottomRight, 5f);
        var ar = atlaYazi.rectTransform;
        ar.anchorMin = ar.anchorMax = ar.pivot = new Vector2(1f, 0f);
        ar.anchoredPosition = new Vector2(-60f, 44f);
        ar.sizeDelta = new Vector2(600f, 30f);
        foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;

        // ses: videonun sesi müzik grubundan (ayarlardaki müzik sesi geçerli)
        var k = SesKutuphanesi.Al();
        ses = gameObject.AddComponent<AudioSource>();
        ses.playOnAwake = false;
        ses.spatialBlend = 0f;
        ses.volume = 0.9f;
        if (k != null) ses.outputAudioMixerGroup = k.muzikGrubu;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.skipOnDrop = true;
        video.source = VideoSource.Url;
        video.url = Path.Combine(Application.streamingAssetsPath, VideoYolu);
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = rt;
        video.aspectRatio = VideoAspectRatio.FitInside;
        video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        video.EnableAudioTrack(0, true);
        video.SetTargetAudioSource(0, ses);
        video.prepareCompleted += vp => { if (!gecis) { vp.Play(); oynuyor = true; goruntu.enabled = true; } };
        video.loopPointReached += vp => Gec(false);
        video.errorReceived += (vp, m) => { hataVar = true; hataMetni = m; };
        video.Prepare();

        // menü müziği giriş bitince baştan başlasın
        foreach (var a in FindObjectsOfType<AudioSource>(true))
        {
            if (a == ses || a.clip == null || a.clip.name != "menu_muzik") continue;
            menuMuzik = a;
            menuSesi = a.volume;
            a.Stop();
            break;
        }
        Cursor.visible = false;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) { navAcikti = es.sendNavigationEvents; es.sendNavigationEvents = false; es.SetSelectedGameObject(null); }
    }

    TextMeshProUGUI Yazi(Transform ust, string ad, string metni, float boyut, Color renk, TextAlignmentOptions hiza, float aralik)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ust, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metni;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Doldur(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void Update()
    {
        if (gecis) { GecisGuncelle(); return; }
        float gecen = Time.time - bas;
        // video açılamadı / hazırlanamadı: menüye (log'a not)
        if (hataVar || (!oynuyor && gecen > HazirlikBekleme))
        {
            Debug.LogWarning("Acilis girisi videosu oynatilamadi (" + (hataVar ? hataMetni : "hazirlik zaman asimi") + "): " + video.url);
            Gec(false);
            return;
        }
        if (!menuyeGecildi && gecen > 0.6f && Input.anyKeyDown) { Gec(true); return; }
        atlaYazi.color = new Color(Soluk.r, Soluk.g, Soluk.b, 0.38f * Yumusak((gecen - 2.2f) / 0.8f));
        // video bitti ama olay gelmediyse (son kare takılması)
        if (oynuyor && video.length > 0 && video.time >= video.length - 0.05f && !video.isPlaying) { kareBekleme += Time.deltaTime; if (kareBekleme > 0.3f) Gec(false); }
    }

    // ---------------- geçiş ----------------
    void Gec(bool atla)
    {
        if (menuyeGecildi) return;
        menuyeGecildi = true;
        atlandi = atla;
        gecis = true;
        gecisBas = Time.time;
        Cursor.visible = true;
        bitince?.Invoke();
        bitince = null;
        if (menuMuzik != null)
        {
            menuMuzik.volume = 0f;
            menuMuzik.Play();
        }
        if (atla && video != null) video.Stop();
    }

    void GecisGuncelle()
    {
        float s = Time.time - gecisBas;
        float sure = atlandi ? 0.5f : 1.2f;
        float u = Mathf.Clamp01(s / sure);
        zemin.color = new Color(0f, 0f, 0f, 1f - Yumusak(u));
        goruntu.color = new Color(1f, 1f, 1f, 1f - Yumusak(u * 1.3f));
        atlaYazi.color = new Color(Soluk.r, Soluk.g, Soluk.b, 0f);
        if (atlandi && ses != null) ses.volume = 0.9f * (1f - Yumusak(s / 0.3f));
        if (menuMuzik != null) menuMuzik.volume = menuSesi * Yumusak(s / (atlandi ? 1.5f : 3.0f));
        if (s > 0.3f) NavGeriVer();
        if (u >= 1f)
        {
            tuval.enabled = false;
            if (video != null && video.isPlaying) video.Stop();
            bool muzikTamam = menuMuzik == null || s >= (atlandi ? 1.5f : 3.0f);
            if (muzikTamam) Destroy(gameObject);
        }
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
        if (rt != null) { rt.Release(); Destroy(rt); }
        Cursor.visible = true;
    }
}
