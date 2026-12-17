using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// savunma noktalarının ekran işaretleri, ekran dışındaysa kenarda ok.
// iki bölge varsa rozette harf (A / B); vurulan bölgenin adı üstte şeritte çıkar, ona vuran zombilerin başında kızıl işaret
public class SavunmaIsaretleri : MonoBehaviour
{
    class Isaret
    {
        public SavunmaNoktasi nokta;
        public RectTransform kok, govde, ok;
        public Image rozet, cerceve, ikon, uc, okResim;
        public TextMeshProUGUI yazi, harf;
        public bool adli;
        public int uzaklik;
        public float genislik;
        public string adliMetin;
        public float adliGenislik;
        // son kurulan yazı (0 kısa, 1 adlı) ve girdileri: saldıran, uzaklık, can, dil
        public readonly string[] metin = new string[2];
        public readonly int[] mN = new int[2], mUz = new int[2], mCan = new int[2];
        public readonly Dil.Kod[] mDil = new Dil.Kod[2];
        public float sonSaldiri = -100f;
        // 0: ekranda, 1 sol, 2 sağ, 3 üst, 4 alt kenar
        public int kenar;
    }

    // 07.12: iki bölge aynı kenara sıkışınca tam üst üste biniyordu: yan kenarda dikey, üst / alt kenarda yatay aralanır
    const float YanAralik = 120f, UstAralik = 150f;
    readonly Dictionary<(Isaret, Isaret), bool> ciftSira = new Dictionary<(Isaret, Isaret), bool>();

    void KenardaArala(Vector2 yari, float ustSinir, float altSinir)
    {
        for (int a = 0; a < isaretler.Count; a++)
            for (int b = a + 1; b < isaretler.Count; b++)
            {
                var i = isaretler[a]; var j = isaretler[b];
                var anahtar = (i, j);
                if (!i.kok.gameObject.activeSelf || !j.kok.gameObject.activeSelf || i.kenar == 0 || i.kenar != j.kenar) { ciftSira.Remove(anahtar); continue; }
                bool yan = i.kenar <= 2;
                float hedef = yan ? YanAralik : UstAralik;
                Vector2 p = i.kok.anchoredPosition, q = j.kok.anchoredPosition;
                // artı: i önde (yan kenarda üstte, üst / alt kenarda solda)
                float gercek = yan ? p.y - q.y : q.x - p.x;
                if (!ciftSira.TryGetValue(anahtar, out bool iOnde))
                {
                    if (Mathf.Abs(gercek) >= hedef) continue;
                    // üst üste dururken farkın işareti gürültülü: sıra bir kez seçilir, A önde
                    iOnde = Mathf.Abs(gercek) >= 30f ? gercek > 0f : HarfSirasi(i, j) <= 0;
                    ciftSira[anahtar] = iOnde;
                }
                else if (Mathf.Abs(gercek) > hedef + 20f) { ciftSira.Remove(anahtar); continue; }
                float ayrim = (gercek > 0f) == iOnde ? Mathf.Max(hedef, Mathf.Abs(gercek)) : hedef;
                float y = iOnde ? ayrim * 0.5f : -ayrim * 0.5f;
                if (yan)
                {
                    float orta = Mathf.Clamp((p.y + q.y) * 0.5f, -altSinir + YanAralik * 0.5f, ustSinir - YanAralik * 0.5f);
                    i.kok.anchoredPosition = new Vector2(p.x, orta + y);
                    j.kok.anchoredPosition = new Vector2(q.x, orta - y);
                }
                else
                {
                    float orta = Mathf.Clamp((p.x + q.x) * 0.5f, -yari.x + UstAralik * 0.5f, yari.x - UstAralik * 0.5f);
                    i.kok.anchoredPosition = new Vector2(orta - y, p.y);
                    j.kok.anchoredPosition = new Vector2(orta + y, q.y);
                }
            }
    }

    static int HarfSirasi(Isaret i, Isaret j)
    {
        string a = i.harf != null ? i.harf.text : "", b = j.harf != null ? j.harf.text : "";
        return string.CompareOrdinal(a, b);
    }

    // 23.11: neon yeşil yerine soluk adaçayı (HudGorunum ile aynı)
    static readonly Color Iyi = new Color(0.60f, 0.78f, 0.58f);
    static readonly Color Orta = new Color(1f, 0.69f, 0.13f);
    static readonly Color Kritik = new Color(1f, 0.35f, 0.30f);
    static readonly Color Saldiri = new Color(1f, 0.16f, 0.12f);
    static readonly Color RozetZemini = new Color(0.04f, 0.06f, 0.08f, 0.8f);
    const float Boy = 58f;
    const float Kenar = 72f;
    // 17.11: kenara sıkışan işaret köşedeki HUD panellerinin (sol altta kaynaklar + ikmal satırı, altta silah şeridi, üstte savunma / dalga) üstüne binmesin
    // alt: işaretin yazısı 55 birim aşağı sarkıyor, ikmal satırı ekranın altından ~300'de bitiyor
    const float AltBosluk = 395f, UstBosluk = 210f;
    const float YaziY = -Boy * 0.5f - 26f;
    // bu kadar sessiz kaldıktan sonraki ilk vuruş yeni saldırı sayılır (ses + şerit çarpar)
    const float YeniSaldiriAraligi = 8f;

    readonly List<Isaret> isaretler = new List<Isaret>();
    RectTransform alan;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;
    float baslangic;
    bool basladi, harflendi;

    // üstteki saldırı şeridi
    const float SeritY = -112f, SeritKartAlti = -340f;
    DuyuruKarti kart;
    RectTransform serit;
    CanvasGroup seritGrup;
    Image seritZemin, seritIkon;
    TextMeshProUGUI seritYazi;
    float seritAlfa, seritPop;
    // saldıran zombilerin başındaki işaretler
    readonly List<Image> zombiIsaretleri = new List<Image>();
    static AudioClip uyariSesi;
    static bool uyariArandi;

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

    bool IsaretiVar(SavunmaNoktasi n)
    {
        for (int k = 0; k < isaretler.Count; k++) if (isaretler[k].nokta == n) return true;
        return false;
    }

    void LateUpdate()
    {
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel == null) return;
        if (!harflendi && SavunmaNoktasi.Hepsi.Count > 0) { harflendi = true; SavunmaNoktasi.Harflendir(); }
        foreach (var n in SavunmaNoktasi.Hepsi)
            if (n != null && n.hudIsareti && !IsaretiVar(n)) isaretler.Add(Olustur(n, gorsel));
        if (serit == null) SeritKur(gorsel);

        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        bool gizle = kam == null || GameManager.isGamePaused;
        // ilk saniyelerin "dikkat" vurgusu giriş sahnesi bitince başlasın (giriş sırasında tükeniyordu)
        if (!basladi && !GameManager.isGamePaused) { basladi = true; baslangic = Time.time; }
        float dikkat = basladi ? Mathf.Clamp01(1f - (Time.time - baslangic - 5f) / 2f) : 0f;
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(Kenar, Kenar);
        float ustSinir = Mathf.Max(60f, alan.rect.height * 0.5f - UstBosluk), altSinir = Mathf.Max(60f, alan.rect.height * 0.5f - AltBosluk);

        SaldiranlariSay();
        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);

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
            if (arkada) yerel = -yerel;
            bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || yerel.y > ustSinir || yerel.y < -altSinir;
            if (disarida)
            {
                Vector2 yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
                float sinirY = yon.y >= 0f ? ustSinir : altSinir;
                float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), sinirY / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
                yerel = yon * t;
                i.ok.anchoredPosition = yon * (Boy * 0.5f + 15f);
                i.ok.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f);
            }
            i.kok.anchoredPosition = yerel;
            i.kenar = !disarida ? 0 : Mathf.Abs(yerel.x) >= yari.x - 1f ? (yerel.x < 0f ? 1 : 2) : yerel.y > 0f ? 3 : 4;
            if (i.ok.gameObject.activeSelf != disarida) i.ok.gameObject.SetActive(disarida);
            i.uc.enabled = !disarida;

            // renk bu noktanın kendi sağlığına göre (hasar hangi jeneratördeyse o kızarır)
            float bar = i.nokta.KendiCan;
            Color durum = bar >= 0.5f ? Color.Lerp(Orta, Iyi, Mathf.InverseLerp(0.5f, 1f, bar))
                        : bar >= 0.25f ? Color.Lerp(Kritik, Orta, Mathf.InverseLerp(0.25f, 0.5f, bar)) : Kritik;
            bool kritik = bar < 0.25f;

            bool saldiri = SaldiriAltinda(i.nokta);
            if (saldiri)
            {
                if (Time.time - i.sonSaldiri > YeniSaldiriAraligi) YeniSaldiri();
                i.sonSaldiri = Time.time;
            }

            float uzaklik = Vector3.Distance(kam.transform.position, dunya);
            float vurus = Mathf.Clamp01(1f - (Time.time - i.nokta.SonVurus) / 0.8f);
            float uzak = disarida ? 1f : Mathf.InverseLerp(4f, 16f, uzaklik);
            float alfa = Mathf.Max(Mathf.Lerp(0.4f, 0.92f, uzak), vurus, dikkat * 0.95f, saldiri ? 0.95f : 0f);
            if (kritik && !saldiri) alfa *= 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            float olcek = Mathf.Lerp(0.8f, 1f, uzak) * (1f + 0.3f * vurus) * (1f + 0.14f * dikkat * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)))
                          * (saldiri ? 1.08f + 0.1f * nabiz : 1f);
            i.govde.localScale = new Vector3(olcek, olcek, 1f);

            // saldırıdaki bölge kızıl nabız atar
            Color c = saldiri ? Color.Lerp(Saldiri, Color.white, 0.12f + 0.25f * nabiz) : Color.Lerp(durum, Color.white, vurus * 0.55f);
            c.a = alfa;
            i.cerceve.color = c;
            i.ikon.color = c;
            i.uc.color = c;
            i.okResim.color = c;
            if (i.harf != null) i.harf.color = c;
            Color z = saldiri ? new Color(0.32f, 0.02f, 0.02f, 0.85f) : RozetZemini;
            i.rozet.color = new Color(z.r, z.g, z.b, z.a * alfa);
            i.yazi.color = saldiri ? new Color(1f, 0.55f, 0.5f, alfa) : new Color(0.92f, 0.94f, 0.96f, alfa);
            i.adli = disarida || uzaklik > 22f || dikkat > 0f || saldiri;
            i.uzaklik = Mathf.RoundToInt(uzaklik);
        }
        KenardaArala(yari, ustSinir, altSinir);

        for (int a = 0; a < isaretler.Count; a++)
        {
            var i = isaretler[a];
            if (!i.kok.gameObject.activeSelf) continue;
            // 25.11: yazı genişliği metin değişince ölçülür (her karede n x n tam yerleşim hesabı yapılıyordu)
            float genA = AdliGenislik(i) * i.govde.localScale.x;
            bool yakinda = false;
            for (int b = 0; b < isaretler.Count && !yakinda; b++)
            {
                var j = isaretler[b];
                if (a == b || !j.kok.gameObject.activeSelf) continue;
                float genB = AdliGenislik(j) * j.govde.localScale.x;
                Vector2 fark = i.kok.anchoredPosition - j.kok.anchoredPosition;
                yakinda = Mathf.Abs(fark.x) < (genA + genB) * 0.5f + 24f && Mathf.Abs(fark.y) < 70f;
            }
            string metin = Metin(i, i.adli && !yakinda);
            if (i.yazi.text != metin)
            {
                i.yazi.text = metin;
                i.genislik = i.yazi.GetPreferredValues(metin).x;
            }
            // kenara sıkışan işaretin yazısı ekrandan taşmasın, içeri kaysın
            float olcek = Mathf.Max(0.01f, i.govde.localScale.x);
            float yarim = i.genislik * olcek * 0.5f, sinir = alan.rect.width * 0.5f - 10f, x = i.kok.anchoredPosition.x;
            float kayma = Mathf.Clamp(x, -sinir + yarim, sinir - yarim) - x;
            i.yazi.rectTransform.anchoredPosition = new Vector2(kayma / olcek, YaziY);
        }

        SeritGuncelle(gizle);
        ZombiIsaretleri(gizle, gorsel, nabiz);
    }

    static float AdliGenislik(Isaret i)
    {
        string m = Metin(i, true);
        if (m != i.adliMetin) { i.adliMetin = m; i.adliGenislik = i.yazi.GetPreferredValues(m).x; }
        return i.adliGenislik;
    }

    static string Metin(Isaret i, bool adli)
    {
        // saldırı varken uzaklık yerine kaç zombi vurduğu; hasarlı noktada kendi canı (onarılacak olan belli olsun; HUD satırıyla aynı sayı)
        int n = i.nokta.SaldiranSayisi;
        int can = Mathf.CeilToInt(i.nokta.KendiCan * 100f);
        // 17.12: yazı karede altı kez yeniden kuruluyordu (kare başı ~1 KB çöp); girdiler aynıysa öncekini ver
        int k = adli ? 1 : 0, uz = n > 0 ? -1 : i.uzaklik, cn = adli && can < 100 ? can : 100;
        Dil.Kod dil = Dil.Aktif;
        if (i.metin[k] != null && i.mN[k] == n && i.mUz[k] == uz && i.mCan[k] == cn && i.mDil[k] == dil) return i.metin[k];
        string sag = n > 0 ? Zombi(n) : i.uzaklik + " m";
        if (can < 100 && adli) sag += "  ·  " + Dil.F("CAN %{0}", can);
        // hangi hat: A ışık, B ikmal
        string m = (adli ? Dil.T(i.nokta.ad) + " · " + i.nokta.GorevKisa + "  " : "") + sag;
        i.metin[k] = m; i.mN[k] = n; i.mUz[k] = uz; i.mCan[k] = cn; i.mDil[k] = dil;
        return m;
    }

    // "3 ZOMBİ": İngilizcede tekil ayrı anahtar
    static string Zombi(int n) => n == 1 ? Dil.T("1 ZOMBİ") : Dil.F("{0} ZOMBİ", n);

    static bool SaldiriAltinda(SavunmaNoktasi n) => n.SaldiranSayisi > 0 || Time.time - n.SonVurus < 1.5f;

    readonly List<Dusman> saldiranlar = new List<Dusman>();

    void SaldiranlariSay()
    {
        foreach (var n in SavunmaNoktasi.Hepsi) if (n != null) n.SaldiranSayisi = 0;
        saldiranlar.Clear();
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu || d.Savunma == null || !(d.VuruyorMu || d.SaldiriyorMu)) continue;
            d.Savunma.SaldiranSayisi++;
            saldiranlar.Add(d);
        }
    }

    void YeniSaldiri()
    {
        seritPop = 1f;
        if (!uyariArandi) { uyariArandi = true; uyariSesi = Resources.Load<AudioClip>("Arayuz/bolge_uyari"); }
        if (uyariSesi != null && !GameManager.isGamePaused) SesCalar.Cal2B(uyariSesi, 0.5f, true);
    }

    // ---------------------------------------------------------------- üst şerit
    void SeritKur(SavunmaGorselleri g)
    {
        serit = Obje("SaldiriSeridi", alan, Vector2.zero);
        serit.anchorMin = serit.anchorMax = new Vector2(0.5f, 1f);
        serit.pivot = new Vector2(0.5f, 1f);
        serit.anchoredPosition = new Vector2(0f, SeritY);
        serit.sizeDelta = new Vector2(600f, 42f);
        seritGrup = serit.gameObject.AddComponent<CanvasGroup>();
        seritGrup.alpha = 0f;
        seritGrup.blocksRaycasts = false;
        seritGrup.interactable = false;
        seritZemin = serit.gameObject.AddComponent<Image>();
        seritZemin.color = new Color(0.28f, 0.02f, 0.02f, 0.78f);
        seritZemin.raycastTarget = false;
        foreach (float y in new[] { 0f, -42f })
        {
            var cizgi = Obje("Cizgi", serit, Vector2.zero);
            cizgi.anchorMin = new Vector2(0f, 1f);
            cizgi.anchorMax = new Vector2(1f, 1f);
            cizgi.pivot = new Vector2(0.5f, 0.5f);
            cizgi.anchoredPosition = new Vector2(0f, y);
            cizgi.sizeDelta = new Vector2(0f, 2f);
            var im = cizgi.gameObject.AddComponent<Image>();
            im.color = new Color(1f, 0.22f, 0.16f, 0.9f);
            im.raycastTarget = false;
        }
        seritIkon = Resim("Ikon", serit, g.ikon, 30f, Vector2.zero);
        var ir = seritIkon.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(26f, 0f);
        var yrt = Obje("Yazi", serit, Vector2.zero);
        yrt.anchorMin = Vector2.zero;
        yrt.anchorMax = Vector2.one;
        yrt.offsetMin = new Vector2(48f, 0f);
        yrt.offsetMax = new Vector2(-16f, 0f);
        seritYazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) seritYazi.font = font;
        seritYazi.fontSize = 22f;
        seritYazi.characterSpacing = 3f;
        seritYazi.alignment = TextAlignmentOptions.Center;
        seritYazi.enableWordWrapping = false;
        seritYazi.raycastTarget = false;
        seritYazi.color = new Color(1f, 0.9f, 0.88f);
        seritYazi.outlineWidth = 0.18f;
        seritYazi.outlineColor = new Color32(0, 0, 0, 200);
    }

    readonly List<SavunmaNoktasi> seritHedefleri = new List<SavunmaNoktasi>();
    readonly List<SavunmaNoktasi> seritOnceki = new List<SavunmaNoktasi>();
    string seritMetin, seritYonu;
    int seritToplam;
    Dil.Kod seritDil;

    void SeritGuncelle(bool gizle)
    {
        if (serit == null) return;
        var hedefler = seritHedefleri;
        hedefler.Clear();
        int toplam = 0;
        foreach (var i in isaretler)
        {
            if (i.nokta == null || !SaldiriAltinda(i.nokta)) continue;
            hedefler.Add(i.nokta);
            toplam += i.nokta.SaldiranSayisi;
        }
        // tek bölgeli haritada şerit yok, işaret yeter
        bool goster = !gizle && hedefler.Count > 0 && SavunmaNoktasi.Hepsi.Count >= 2;
        float dt = Time.unscaledDeltaTime;
        float oncekiAlfa = seritAlfa;
        seritAlfa = Mathf.MoveTowards(seritAlfa, goster ? 1f : 0f, dt * (goster ? 5f : 1.6f));
        seritPop = Mathf.MoveTowards(seritPop, 0f, dt * 3f);
        seritGrup.alpha = seritAlfa;
        if (seritAlfa <= 0f) return;
        if (goster)
        {
            if (hedefler.Count > 1) hedefler.Sort((x, y) => string.CompareOrdinal(x.harf, y.harf));
            string yon = hedefler.Count == 1 && kam != null ? Yon(hedefler[0]) : null;
            // 17.12: şerit yazısı her karede yeniden kuruluyordu; hedefler, sayı, yön ve dil aynıysa kurulmaz
            bool ayni = seritMetin != null && toplam == seritToplam && (object)yon == seritYonu && Dil.Aktif == seritDil && hedefler.Count == seritOnceki.Count;
            for (int h = 0; ayni && h < hedefler.Count; h++) ayni = hedefler[h] == seritOnceki[h];
            if (!ayni)
            {
                string ad;
                if (hedefler.Count == 1) ad = "<b>" + Dil.T(hedefler[0].ad) + "</b>";
                else
                {
                    var harfler = new List<string>();
                    foreach (var h in hedefler) harfler.Add(string.IsNullOrEmpty(h.harf) ? Dil.T(h.ad) : h.harf);
                    ad = Dil.F("<b>{0}</b> BÖLGESİ", string.Join(" " + Dil.T("VE") + " ", harfler));
                }
                seritMetin = Dil.F("{0} SALDIRI ALTINDA", ad);
                if (toplam > 0) seritMetin += "  ·  " + Zombi(toplam);
                if (yon != null) seritMetin += "  ·  " + yon;
                seritToplam = toplam; seritYonu = yon; seritDil = Dil.Aktif;
                seritOnceki.Clear(); seritOnceki.AddRange(hedefler);
            }
            string metin = seritMetin;
            if (seritYazi.text != metin)
            {
                seritYazi.text = metin;
                serit.sizeDelta = new Vector2(seritYazi.GetPreferredValues(metin).x + 90f, 42f);
            }
        }
        // dalga başındaki görev kartı açıkken onun altına kayar (üstüne biniyordu)
        if (kart == null) kart = FindObjectOfType<DuyuruKarti>();
        float y = kart != null && kart.Acik && !kart.Gizli ? Mathf.Min(SeritKartAlti, kart.Alt - 4f) : SeritY;
        // dalga molası panelinin de altına (molada kalan zombi saldırınca iki başlık üst üste biniyordu)
        float molaAlt = DalgaMolasi.AltKenar;
        if (molaAlt < 0f) y = Mathf.Min(y, molaAlt - 8f);
        // yeni beliren şerit kaymadan yerinde çıkar; mola panelinin altına kaçarken hızlı iner (yolda bir an panelin yazısına biniyordu)
        bool kacis = molaAlt < 0f && serit.anchoredPosition.y > y + 0.5f;
        if (oncekiAlfa <= 0.01f) serit.anchoredPosition = new Vector2(0f, y);
        else serit.anchoredPosition = new Vector2(0f, Mathf.MoveTowards(serit.anchoredPosition.y, y, dt * (kacis ? 7200f : 900f)));
        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
        seritZemin.color = new Color(0.28f + 0.12f * nabiz, 0.02f, 0.02f, 0.78f);
        seritIkon.color = Color.Lerp(Saldiri, Color.white, 0.3f * nabiz);
        float s = 1f + 0.18f * seritPop * seritPop;
        serit.localScale = new Vector3(s, s, 1f);
    }

    // bölge oyuncuya göre nerede
    string Yon(SavunmaNoktasi n)
    {
        Vector3 fark = n.GovdeSiniri.center - kam.transform.position;
        fark.y = 0f;
        if (fark.magnitude < 12f) return Dil.T("YANINDA");
        Vector3 ileri = kam.transform.forward;
        ileri.y = 0f;
        float aci = Vector3.SignedAngle(ileri, fark, Vector3.up);
        if (Mathf.Abs(aci) < 45f) return Dil.T("ÖNÜNDE");
        if (Mathf.Abs(aci) > 135f) return Dil.T("ARKANDA");
        return Dil.T(aci > 0f ? "SAĞINDA" : "SOLUNDA");
    }

    // ---------------------------------------------------------------- vuran zombilerin başında kızıl işaret
    void ZombiIsaretleri(bool gizle, SavunmaGorselleri g, float nabiz)
    {
        int k = 0;
        if (!gizle && kam != null)
        {
            foreach (var d in saldiranlar)
            {
                if (d == null || k >= 16) continue;
                Vector3 dunya = d.KafaUstu + Vector3.up * 0.3f;
                Vector3 ekran = kam.WorldToScreenPoint(dunya);
                if (ekran.z <= 0.5f) continue;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran,
                    canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 yerel)) continue;
                if (Mathf.Abs(yerel.x) > alan.rect.width * 0.5f || Mathf.Abs(yerel.y) > alan.rect.height * 0.5f) continue;
                if (k >= zombiIsaretleri.Count)
                {
                    var im = Resim("ZombiIsareti", alan, g.uc, 20f, Vector2.zero);
                    zombiIsaretleri.Add(im);
                }
                var z = zombiIsaretleri[k++];
                if (!z.gameObject.activeSelf) z.gameObject.SetActive(true);
                // uzaktaki küçük, yakındaki büyük; hafif zıplar
                float boy = Mathf.Lerp(26f, 14f, Mathf.InverseLerp(8f, 60f, ekran.z));
                z.rectTransform.sizeDelta = new Vector2(boy, boy);
                z.rectTransform.anchoredPosition = yerel + new Vector2(0f, 4f * nabiz);
                z.color = new Color(1f, 0.18f, 0.12f, 0.6f + 0.35f * nabiz);
            }
        }
        for (int i = k; i < zombiIsaretleri.Count; i++)
            if (zombiIsaretleri[i].gameObject.activeSelf) zombiIsaretleri[i].gameObject.SetActive(false);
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

        // bölgeli haritada rozette simge yerine harf
        if (!string.IsNullOrEmpty(n.harf))
        {
            i.ikon.enabled = false;
            var hrt = Obje("Harf", i.govde, new Vector2(0f, 1f));
            hrt.sizeDelta = new Vector2(Boy, Boy);
            i.harf = hrt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) i.harf.font = font;
            i.harf.text = n.harf;
            i.harf.fontSize = 34f;
            i.harf.fontStyle = FontStyles.Bold;
            i.harf.alignment = TextAlignmentOptions.Center;
            i.harf.raycastTarget = false;
            i.harf.enableWordWrapping = false;
            i.harf.outlineWidth = 0.15f;
            i.harf.outlineColor = new Color32(0, 0, 0, 180);
        }

        var yrt = Obje("Yazi", i.govde, new Vector2(0f, YaziY));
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
