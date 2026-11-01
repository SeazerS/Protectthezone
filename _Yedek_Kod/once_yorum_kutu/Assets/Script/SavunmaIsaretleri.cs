using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ekranda savunma noktalarinin (jenerator / elektrik kutusu) ustunde simge + uzaklik; nokta ekran disinda ya da
// arkadaysa ekran kenarinda yonunu gosteren ok. Rengi savunma cubugunu izler (yesil -> amber -> kirmizi); vurulunca
// buyuyup cakar, savunma kritikken yanip soner; yakindayken soluk ve kucuk (oyuncunun onunu kapatmasin). Oyunun ilk
// saniyelerinde dikkat ceker. GeriBildirimHUD calisma aninda kurar; noktalar SavunmaNoktasi.Hepsi'den okunur.
public class SavunmaIsaretleri : MonoBehaviour
{
    class Isaret
    {
        public SavunmaNoktasi nokta;
        public RectTransform kok, govde, ok;
        public Image rozet, cerceve, ikon, uc, okResim;
        public TextMeshProUGUI yazi;
        public bool adli;        // bu karede adi da yazilacak mi
        public int uzaklik;
    }

    static readonly Color Iyi = new Color(0.24f, 0.86f, 0.52f);
    static readonly Color Orta = new Color(1f, 0.69f, 0.13f);
    static readonly Color Kritik = new Color(1f, 0.35f, 0.30f);
    static readonly Color RozetZemini = new Color(0.04f, 0.06f, 0.08f, 0.8f);
    const float Boy = 58f;        // rozet capi (1920x1080 olcekte piksel)
    const float Kenar = 72f;      // ekran disi isaretin kenardan payi

    readonly List<Isaret> isaretler = new List<Isaret>();
    RectTransform alan;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;
    float baslangic;

    public static SavunmaIsaretleri Kur(RectTransform ust, TMP_FontAsset font)
    {
        var rt = new GameObject("SavunmaIsaretleri", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        var s = rt.gameObject.AddComponent<SavunmaIsaretleri>();
        s.alan = rt;
        s.font = font;
        s.canvas = ust.GetComponentInParent<Canvas>().rootCanvas;
        s.baslangic = Time.time;
        return s;
    }

    // Kare basina cagrilir: lambda (isaretler.Exists(i => ...)) her karede cop uretiyordu.
    bool IsaretiVar(SavunmaNoktasi n)
    {
        for (int k = 0; k < isaretler.Count; k++) if (isaretler[k].nokta == n) return true;
        return false;
    }

    void LateUpdate()
    {
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel == null) return;
        foreach (var n in SavunmaNoktasi.Hepsi)
            if (n != null && n.hudIsareti && !IsaretiVar(n)) isaretler.Add(Olustur(n, gorsel));

        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        bool gizle = kam == null || GameManager.isGamePaused;
        float bar = GameManager.Instance != null ? GameManager.Instance.AttackHeal : 1f;
        Color durum = bar >= 0.5f ? Color.Lerp(Orta, Iyi, Mathf.InverseLerp(0.5f, 1f, bar))
                    : bar >= 0.25f ? Color.Lerp(Kritik, Orta, Mathf.InverseLerp(0.25f, 0.5f, bar)) : Kritik;
        bool kritik = bar < 0.25f;
        float dikkat = Mathf.Clamp01(1f - (Time.time - baslangic - 5f) / 2f);   // ilk 5 sn belirgin, 2 sn'de normale
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(Kenar, Kenar);

        for (int k = isaretler.Count - 1; k >= 0; k--)
        {
            var i = isaretler[k];
            if (i.nokta == null) { Destroy(i.kok.gameObject); isaretler.RemoveAt(k); continue; }
            bool aktif = !gizle && i.nokta.isActiveAndEnabled && i.nokta.hudIsareti;
            if (i.kok.gameObject.activeSelf != aktif) i.kok.gameObject.SetActive(aktif);
            if (!aktif) continue;

            Bounds b = i.nokta.GovdeSiniri;
            Vector3 dunya = new Vector3(b.center.x, b.max.y + 0.75f, b.center.z);
            Vector3 ekran = kam.WorldToScreenPoint(dunya);
            bool arkada = ekran.z < 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 yerel);
            if (arkada) yerel = -yerel;   // kameranin arkasindaki nokta ters izdusur: yon dogru kalsin
            bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || Mathf.Abs(yerel.y) > yari.y;
            if (disarida)
            {
                // ekran ortasindan hedefe dogru, kenar dikdortgenine kirpilir
                Vector2 yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
                float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), yari.y / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
                yerel = yon * t;
                i.ok.anchoredPosition = yon * (Boy * 0.5f + 15f);
                i.ok.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f);
            }
            i.kok.anchoredPosition = yerel;
            if (i.ok.gameObject.activeSelf != disarida) i.ok.gameObject.SetActive(disarida);
            i.uc.enabled = !disarida;

            float uzaklik = Vector3.Distance(kam.transform.position, dunya);
            float vurus = Mathf.Clamp01(1f - (Time.time - i.nokta.SonVurus) / 0.8f);
            float uzak = disarida ? 1f : Mathf.InverseLerp(4f, 16f, uzaklik);
            float alfa = Mathf.Max(Mathf.Lerp(0.4f, 0.92f, uzak), vurus, dikkat * 0.95f);
            if (kritik) alfa *= 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            float olcek = Mathf.Lerp(0.8f, 1f, uzak) * (1f + 0.3f * vurus) * (1f + 0.14f * dikkat * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
            i.govde.localScale = new Vector3(olcek, olcek, 1f);

            Color c = Color.Lerp(durum, Color.white, vurus * 0.55f);
            c.a = alfa;
            i.cerceve.color = c;
            i.ikon.color = c;
            i.uc.color = c;
            i.okResim.color = c;
            i.rozet.color = new Color(RozetZemini.r, RozetZemini.g, RozetZemini.b, RozetZemini.a * alfa);
            i.yazi.color = new Color(0.92f, 0.94f, 0.96f, alfa);
            // uzaktayken ya da ekran disindayken ad da yazilir (neyi savundugumuz); yakinda sadece uzaklik
            i.adli = disarida || uzaklik > 22f || dikkat > 0f;
            i.uzaklik = Mathf.RoundToInt(uzaklik);
        }

        // yan yana duran iki noktanin (iki jenerator 5 m arayla) isaretleri ekranda birbirine yaklasinca adlar
        // ust uste biniyordu: yakin isaretlerde sadece uzaklik yazilir
        // (etiket genisligi metinden olculur: iki adli etiket yan yana sigmiyorsa ikisi de sadece uzaklik yazar)
        for (int a = 0; a < isaretler.Count; a++)
        {
            var i = isaretler[a];
            if (!i.kok.gameObject.activeSelf) continue;
            float genA = i.yazi.GetPreferredValues(i.nokta.ad + "  " + i.uzaklik + " m").x * i.govde.localScale.x;
            bool yakinda = false;
            for (int b = 0; b < isaretler.Count && !yakinda; b++)
            {
                var j = isaretler[b];
                if (a == b || !j.kok.gameObject.activeSelf) continue;
                float genB = j.yazi.GetPreferredValues(j.nokta.ad + "  " + j.uzaklik + " m").x * j.govde.localScale.x;
                Vector2 fark = i.kok.anchoredPosition - j.kok.anchoredPosition;
                yakinda = Mathf.Abs(fark.x) < (genA + genB) * 0.5f + 24f && Mathf.Abs(fark.y) < 70f;
            }
            string metin = (i.adli && !yakinda ? i.nokta.ad + "  " : "") + i.uzaklik + " m";
            if (i.yazi.text != metin) i.yazi.text = metin;
        }
    }

    Isaret Olustur(SavunmaNoktasi n, SavunmaGorselleri g)
    {
        var i = new Isaret { nokta = n };
        i.kok = Obje("Isaret_" + n.name, alan, Vector2.zero);
        i.govde = Obje("Govde", i.kok, Vector2.zero);
        i.rozet = Resim("Rozet", i.govde, g.rozet, Boy, Vector2.zero);
        i.cerceve = Resim("Cerceve", i.govde, g.rozetCerceve, Boy, Vector2.zero);
        i.ikon = Resim("Ikon", i.govde, g.ikon, Boy * 0.64f, new Vector2(0f, 1f));
        i.uc = Resim("Uc", i.govde, g.uc, 16f, new Vector2(0f, -Boy * 0.5f - 6f));
        i.okResim = Resim("Ok", i.govde, g.ok, 26f, Vector2.zero);
        i.ok = i.okResim.rectTransform;
        i.ok.gameObject.SetActive(false);

        var yrt = Obje("Yazi", i.govde, new Vector2(0f, -Boy * 0.5f - 26f));
        yrt.sizeDelta = new Vector2(360f, 30f);
        i.yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) i.yazi.font = font;
        i.yazi.fontSize = 20f;
        i.yazi.characterSpacing = 4f;
        i.yazi.alignment = TextAlignmentOptions.Center;
        i.yazi.outlineWidth = 0.2f;
        i.yazi.outlineColor = new Color32(0, 0, 0, 200);
        i.yazi.raycastTarget = false;
        i.yazi.enableWordWrapping = false;
        return i;
    }

    static RectTransform Obje(string ad, Transform ust, Vector2 konum)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = konum;
        return rt;
    }

    static Image Resim(string ad, Transform ust, Sprite sp, float boy, Vector2 konum)
    {
        var rt = Obje(ad, ust, konum);
        rt.sizeDelta = new Vector2(boy, boy);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp;
        im.preserveAspect = true;
        im.raycastTarget = false;
        return im;
    }
}
