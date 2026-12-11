using System;
using UnityEngine;

// 24.11 (kullanıcı: "boss her canı azaldığındaki o 4 çizgi noktasına geldiğinde bir kaç saniyelik duraksama olsun, sersemlemiş gibi, ekranda o
// süre çıksın, sonra ona göre ilerlesin süreç"): can %75 / %50 / %25 çentiğine inince boss birkaç saniye sersemler. Yürümez, vuruşu işlemez
// (Dusman.Sersemlet), sendeleyip (Darbe) ağır ağır yalpalar: baş öne düşüp yuvarlanır, gövde yana yatıp toparlanır. Boss barının altında
// "SERSEMLEDİ · 2.4 sn" geri sayımı ve kısalan çizgi. Bitince evrenin işi başlar (BossZombi.EvreUygula: sürü, öfke, kükreme).
// Süre zorluğa göre; sersemken bir eşik daha geçilirse yeni sersemlik yok, iki evre birlikte uygulanır. BossZombi.Start ekler
public class BossSersemleme : MonoBehaviour
{
    [Tooltip("Sersemlik suresi (sn): KOLAY, ORTA, ZOR, KABUS.")]
    public float[] sureler = { 4.5f, 3.5f, 3f, 2.5f };
    [Tooltip("Sersemken animasyon hizi (yerinde agir sendeleme).")]
    public float animHizi = 0.3f;
    [Tooltip("Yalpalama: basin one dusmesi, bas / govde salinimi (derece).")]
    public float basDusmesi = 16f, basSalinimi = 10f, govdeYatmasi = 6f;

    Dusman d;
    GeriBildirimHUD hud;
    Transform omurga, gogus, boyun, kafa;
    readonly Quaternion[] taban = new Quaternion[4];
    bool yazildi;
    float bas = -10f, toplam;
    Action bitince;

    public bool Suruyor => d != null && d.Sersem;
    public float Kalan => d != null ? d.SersemKalan : 0f;
    public float Toplam => toplam;
    // test
    public int Sayi { get; private set; }
    public static BossSersemleme Etkin { get; private set; }

    public float Sure => sureler != null && sureler.Length > 0 ? sureler[Mathf.Clamp((int)Zorluk.Secili, 0, sureler.Length - 1)] : 3f;

    void Awake()
    {
        d = GetComponent<Dusman>();
        Etkin = this;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Spine") omurga = t;
            else if (t.name == "Chest") gogus = t;
            else if (t.name == "Neck") boyun = t;
            else if (t.name == "Head") kafa = t;
        }
    }

    void OnDestroy()
    {
        if (Etkin == this) Etkin = null;
        if (hud != null) hud.BossSersem(0f, 1f);
    }

    public void Baslat(Action bitti)
    {
        if (d == null || d.OlduMu) { bitti?.Invoke(); return; }
        toplam = Sure;
        bas = Dusman.Saat;
        bitince = bitti;
        Sayi++;
        d.Sersemlet(toplam, animHizi);
        if (hud == null && GameManager.Instance != null) hud = GameManager.Instance.Hud;
        GeriBildirimHUD.DunyaYazisi(d.KafaUstu, Dil.T("<size=85%>SERSEMLEDİ</size>"), new Color(1f, 0.72f, 0.3f));
    }

    void Update()
    {
        // animatör ekran dışında kemikleri yazmıyor: eklenen yalpalama birikmesin, karenin başında geri al
        if (yazildi)
        {
            yazildi = false;
            if (omurga != null) omurga.localRotation = taban[0];
            if (gogus != null) gogus.localRotation = taban[1];
            if (boyun != null) boyun.localRotation = taban[2];
            if (kafa != null) kafa.localRotation = taban[3];
        }
        if (bitince == null) return;
        if (hud == null && GameManager.Instance != null) hud = GameManager.Instance.Hud;
        if (d == null || d.OlduMu) { bitince = null; if (hud != null) hud.BossSersem(0f, 1f); return; }
        if (hud != null) hud.BossSersem(Kalan, toplam);
        if (!d.Sersem)
        {
            var b = bitince;
            bitince = null;
            if (hud != null) hud.BossSersem(0f, 1f);
            b();
        }
    }

    // sersem yalpalaması: 0.35 sn'de girer, son 0.45 sn'de söner (bitişte kükremeyle çakışmasın)
    void LateUpdate()
    {
        if (d == null || d.OlduMu || !d.Sersem) return;
        float t = Dusman.Saat - bas, kalan = Kalan;
        float zarf = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01(kalan / 0.45f);
        zarf = zarf * zarf * (3f - 2f * zarf);
        if (zarf < 0.001f) return;
        if (omurga != null) taban[0] = omurga.localRotation;
        if (gogus != null) taban[1] = gogus.localRotation;
        if (boyun != null) taban[2] = boyun.localRotation;
        if (kafa != null) taban[3] = kafa.localRotation;
        yazildi = true;
        Vector3 sag = transform.right, ileri = transform.forward, yukari = transform.up;
        // ağır, düzensiz salınım (iki frekans): sarhoş gibi
        float s1 = Mathf.Sin(t * 2.1f), s2 = Mathf.Sin(t * 1.3f + 1.1f), s3 = Mathf.Sin(t * 3.4f + 0.4f);
        if (omurga != null) omurga.rotation = Quaternion.AngleAxis(govdeYatmasi * 0.4f * s2 * zarf, ileri) * Quaternion.AngleAxis(3f * zarf, sag) * omurga.rotation;
        if (gogus != null) gogus.rotation = Quaternion.AngleAxis(govdeYatmasi * s2 * zarf, ileri) * gogus.rotation;
        if (boyun != null) boyun.rotation = Quaternion.AngleAxis(basDusmesi * 0.5f * zarf, sag) * boyun.rotation;
        if (kafa != null) kafa.rotation = Quaternion.AngleAxis(basSalinimi * s1 * zarf, yukari) * Quaternion.AngleAxis((basDusmesi * 0.5f + 4f * s3) * zarf, sag)
                                         * Quaternion.AngleAxis(basSalinimi * 0.6f * s2 * zarf, ileri) * kafa.rotation;
    }
}
