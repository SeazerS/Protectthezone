using UnityEngine;
using UnityEngine.UI;

// 23.11 (kullanıcı: "oyun içindeki hissiyatları güzelleştir, soyut değil hissedilir"): nişangâh canlı. Ortadaki artı aynen kalır (Sniper nokta /
// artı değişimini yönetir), çevresine dört kısa çizgi eklenir: silahın GERÇEK sapmasına göre açılır (yürürken / koşarken / havada genişler,
// durunca toplanır; keleşte seri atışta büyür), her atışta dışa tepip geri gelir, isabette kısa kasılır, öldürünce bir an kızarır. Balta ve
// dürbün / magnum nişanında çizgiler yok. GameManager.Start kurar
public class NisangahHissi : MonoBehaviour
{
    const float TabanBosluk = 6f, CizgiBoyu = 7f, CizgiKalinlik = 2f;
    static readonly Color Renk = new Color(1f, 1f, 1f, 0.85f);
    static readonly Color OlumRengi = new Color(1f, 0.35f, 0.30f, 0.95f);

    RectTransform kok;
    Canvas canvas;
    readonly RectTransform[] cizgi = new RectTransform[4];
    readonly Image[] resim = new Image[4];
    float bosluk, tepme, kasilma, olum, alfa;

    public static NisangahHissi Kur()
    {
        var sniper = FindObjectOfType<Sniper>(true);
        GameObject hedef = sniper != null && sniper.Crosshair != null ? sniper.Crosshair : GameObject.Find("Crosshair");
        if (hedef == null || hedef.GetComponent<NisangahHissi>() != null) return hedef != null ? hedef.GetComponent<NisangahHissi>() : null;
        return hedef.AddComponent<NisangahHissi>();
    }

    void Awake()
    {
        kok = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Cizgi" + i, typeof(RectTransform));
            go.layer = gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(kok, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 90f * i);
            rt.sizeDelta = new Vector2(CizgiKalinlik, CizgiBoyu);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = Color.clear;
            var kenar = go.AddComponent<Outline>();
            kenar.effectColor = new Color(0f, 0f, 0f, 0.6f);
            kenar.effectDistance = new Vector2(1f, -1f);
            cizgi[i] = rt;
            resim[i] = img;
        }
        bosluk = TabanBosluk;
    }

    void OnEnable()
    {
        SilahTemel.AtesEdildi += Ates;
        SilahTemel.DusmanaIsabet += Isabet;
    }

    void OnDisable()
    {
        SilahTemel.AtesEdildi -= Ates;
        SilahTemel.DusmanaIsabet -= Isabet;
    }

    void Ates(SilahTemel s)
    {
        // pompalı ve magnum sert teper, keleş ufak
        float g = s is Pompalı ? 14f : s is Magnum ? 10f : s is Sniper ? 8f : 4f;
        tepme = Mathf.Max(tepme, g);
    }

    void Isabet(bool kafa, bool oldu)
    {
        kasilma = 1f;
        if (oldu) olum = 1f;
    }

    // derece -> ekran pikseli (tuval ölçeğinde)
    float PikselBasinaDerece()
    {
        var cam = GameManager.Instance != null && GameManager.Instance.benimCam != null ? GameManager.Instance.benimCam : Camera.main;
        float fov = cam != null ? cam.fieldOfView : 60f;
        float yukseklik = canvas != null ? (canvas.transform as RectTransform).rect.height : 1080f;
        return (yukseklik * 0.5f) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Mathf.Deg2Rad;
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        var silah = SilahTemel.Eldeki;
        bool goster = silah != null && !(silah is Balta) && !GameManager.isGamePaused && !GirisSahnesi.Oynuyor && !BossGirisi.Oynuyor
                      && !ZaferSahnesi.Aktif && !SonVurusKamerasi.Suruyor && !Dusman.DunyaDonuk;
        alfa = Mathf.MoveTowards(alfa, goster ? 1f : 0f, dt * 8f);
        tepme = Mathf.MoveTowards(tepme, 0f, dt * 60f);
        kasilma = Mathf.MoveTowards(kasilma, 0f, dt * 9f);
        olum = Mathf.MoveTowards(olum, 0f, dt * 4f);
        // hedef açıklık: silahın anlık sapması (yarıçap) + atış tepmesi; açılırken çabuk, toplanırken yavaş
        float sapma = goster ? silah.GorunenSapma : 0f;
        float hedef = TabanBosluk + sapma * PikselBasinaDerece() + tepme - 2.5f * kasilma;
        bosluk = hedef > bosluk ? Mathf.MoveTowards(bosluk, hedef, dt * 240f) : Mathf.Lerp(bosluk, hedef, 1f - Mathf.Exp(-dt * 7f));
        Color c = Color.Lerp(Renk, OlumRengi, olum);
        c.a *= alfa;
        float boy = CizgiBoyu * (1f + 0.35f * olum);
        for (int i = 0; i < 4; i++)
        {
            float a = 90f * i * Mathf.Deg2Rad;
            // pivot altta: çizgi merkezden dışa doğru uzanır
            cizgi[i].anchoredPosition = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * bosluk;
            cizgi[i].sizeDelta = new Vector2(CizgiKalinlik, boy);
            resim[i].color = c;
        }
    }
}
