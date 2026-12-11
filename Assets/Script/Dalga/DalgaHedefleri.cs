using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 24.11 akşam (kullanıcı: "seviye tasarımları daha güzel ... arzu ve isteği uyandırsın, hırsa soksun"): her dalganın iki YILDIZ HEDEFİ.
// Dalga kartında duyurulur, sağ üstte dalga panelinin altında ilerlemesi akar, tamamlanınca anında ödül (bomba / kit / keleş mermisi) +
// yıldız. Yıldızlar haritaya kalıcı yazılır (Rekorlar.Yildiz: zorluktan bağımsız, "★ 7/10"), dalga arasında KARNE (süre, dalga rekoru,
// yıldız, kafa, seri), bitiş panelinde toplam, menü kartında sayaç. Hedefler dalganın temasına göre elle seçildi (tablo). GameManager kurar
public class DalgaHedefleri : MonoBehaviour
{
    public enum Tur { Kafa, Seri, BombaCoklu, HavaPatlamasi, Patlayici, Sizdirma, Savunma, Golge, Polis, Parazit, Dev, Boss, Balta, Bombaci }
    public enum Odul { Mermi, Bomba, Kit }

    public class Hedef
    {
        public Tur tur; public int hedef; public string ad; public Odul odul;
        public int ilerleme; public bool tamam, bozuldu;
        // dalga sonunda değerlendirilir: bozulmadıysa tamam
        public bool Sonda => tur == Tur.Sizdirma || tur == Tur.Savunma || tur == Tur.Parazit || tur == Tur.Dev;
        // sağda sayaç yazılır mı
        public bool SayacVar => tur != Tur.Sizdirma && tur != Tur.Savunma && tur != Tur.Boss;
    }

    static Hedef H(Tur t, int n, string ad, Odul o) => new Hedef { tur = t, hedef = n, ad = ad, odul = o };

    // ekranda görünen ad: tablo Türkçe kalır, savunma eşiği değişebildiği için sayıyla kurulur
    static string Ad(Hedef h) => h.tur == Tur.Savunma ? Dil.F("SAVUNMA %{0} ÜSTÜNDE", h.hedef) : Dil.T(h.ad);

    // harita -> dalga -> iki hedef. Sayılar ORTA bileşimine göre; KOLAY'da da ulaşılabilir (gölge 9, polis 8, asker 7, parazit 2, dev 1)
    static readonly Dictionary<string, Hedef[][]> Tablo = new Dictionary<string, Hedef[][]>
    {
        ["KarantinaSokagi"] = new[]
        {
            new[] { H(Tur.Kafa, 8, "8 KAFA VURUŞU", Odul.Mermi), H(Tur.Sizdirma, 0, "SIZDIRMA YOK", Odul.Bomba) },
            new[] { H(Tur.Seri, 5, "SERİ ×5", Odul.Mermi), H(Tur.BombaCoklu, 3, "BOMBAYLA TEK SEFERDE 3", Odul.Bomba) },
            new[] { H(Tur.Parazit, 0, "PARAZİTLER JENERATÖRE VARMASIN", Odul.Kit), H(Tur.Savunma, 70, "SAVUNMA %70 ÜSTÜNDE", Odul.Bomba) },
            new[] { H(Tur.Dev, 25, "DEVLERİ 25 SN İÇİNDE İNDİR", Odul.Bomba), H(Tur.Patlayici, 4, "PATLAYICIYLA 4 ZOMBİ", Odul.Mermi) },
            new[] { H(Tur.Boss, 180, "CELLAT'I 3 DAKİKADA İNDİR", Odul.Bomba), H(Tur.Savunma, 50, "SAVUNMA %50 ÜSTÜNDE", Odul.Kit) },
        },
        ["SampleScene"] = new[]
        {
            new[] { H(Tur.Kafa, 10, "10 KAFA VURUŞU", Odul.Mermi), H(Tur.Sizdirma, 0, "SIZDIRMA YOK", Odul.Bomba) },
            new[] { H(Tur.Polis, 6, "6 POLİSİ ZIRHI KIRMADAN İNDİR", Odul.Mermi), H(Tur.Seri, 6, "SERİ ×6", Odul.Bomba) },
            new[] { H(Tur.Golge, 8, "8 GÖLGEYİ FENER IŞIĞINDA İNDİR", Odul.Kit), H(Tur.Savunma, 60, "SAVUNMA %60 ÜSTÜNDE", Odul.Bomba) },
            new[] { H(Tur.Bombaci, 4, "4 BOMBACIYI PİM ÇEKMEDEN İNDİR", Odul.Bomba), H(Tur.BombaCoklu, 4, "BOMBAYLA TEK SEFERDE 4", Odul.Mermi) },
            new[] { H(Tur.Dev, 25, "DEVLERİ 25 SN İÇİNDE İNDİR", Odul.Bomba), H(Tur.HavaPatlamasi, 2, "2 HAVA PATLAMASI", Odul.Kit) },
            new[] { H(Tur.Boss, 210, "CELLAT'I 3:30'DA İNDİR", Odul.Bomba), H(Tur.Savunma, 40, "SAVUNMA %40 ÜSTÜNDE", Odul.Kit) },
        },
    };

    public const int MermiOdulu = 40;
    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Metin = new Color(0.918f, 0.941f, 0.961f), Soluk = new Color(0.557f, 0.608f, 0.663f);
    static readonly Color Iyi = new Color(0.60f, 0.78f, 0.58f), Kritik = new Color(1f, 0.35f, 0.30f);
    const float Boy = 78f;

    public static DalgaHedefleri Aktif { get; private set; }

    GameManager gm;
    YankiAnlatimi yankiAnlatimi;
    string harita;
    int dalga = -1;
    readonly List<Hedef> hedefler = new List<Hedef>();
    public IReadOnlyList<Hedef> Hedefler => hedefler;
    public int Dalga => dalga;

    // zombi takibi: ilk görülme (Dusman.Saat), sızanlar
    readonly HashSet<Dusman> gorulen = new HashSet<Dusman>();
    readonly Dictionary<Dusman, float> dogum = new Dictionary<Dusman, float>();
    float dalgaBas = -1f;
    bool dalgaAcik;
    // karne
    int kafaSayisi, enSeri, sizanSayisi;
    public string SonKarne { get; private set; } = "";
    public int SonYildiz { get; private set; }
    int kosudaYeniYildiz;

    // HUD
    RectTransform kok, ust;
    CanvasGroup grup;
    TMP_FontAsset font;
    readonly Image[] yildizlar = new Image[2];
    readonly TextMeshProUGUI[] adlar = new TextMeshProUGUI[2], sayaclar = new TextMeshProUGUI[2];
    readonly RectTransform[] satirlar = new RectTransform[2];
    readonly float[] pop = new float[2];
    float alfa;

    public static DalgaHedefleri Kur(GameManager gm)
    {
        if (gm == null) return null;
        var h = gm.GetComponent<DalgaHedefleri>();
        if (h == null) h = gm.gameObject.AddComponent<DalgaHedefleri>();
        h.gm = gm;
        h.harita = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        try { h.HudKur(); } catch (System.Exception e) { Debug.LogWarning("DalgaHedefleri HUD kurulamadi: " + e.Message); }
        return h;
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; }

    void OnEnable()
    {
        SilahTemel.Vuruldu += Vurus;
        Patlama.Oldurdu += PatlamaOldu;
        GeriBildirimHUD.SeriDegisti += Seri;
        GameManager.DalgaBasladi += DalgaBasladi;
    }

    void OnDisable()
    {
        SilahTemel.Vuruldu -= Vurus;
        Patlama.Oldurdu -= PatlamaOldu;
        GeriBildirimHUD.SeriDegisti -= Seri;
        GameManager.DalgaBasladi -= DalgaBasladi;
    }

    // ---------------------------------------------------------------- dalga akışı
    // GameManager.LoadStage: bu dalganın hedefleri (mola boyunca da görünür)
    public void DalgaKur(int index)
    {
        dalga = index;
        hedefler.Clear();
        if (Tablo.TryGetValue(harita, out var tablo) && index >= 0 && index < tablo.Length)
            foreach (var k in tablo[index]) hedefler.Add(H(k.tur, k.hedef, k.ad, k.odul));
        // savunma eşiği: bar zaten altındaysa (dalga geçişinde onarılmamış) hedef 10 puan aşağı, en az %20
        foreach (var h in hedefler)
        {
            if (h.tur != Tur.Savunma || gm == null) continue;
            int simdiki = Mathf.FloorToInt(gm.AttackHeal * 100f);
            if (simdiki < h.hedef + 5) { h.hedef = Mathf.Max(20, simdiki - 10); h.ad = "SAVUNMA %" + h.hedef + " ÜSTÜNDE"; }
        }
        gorulen.Clear(); dogum.Clear(); sizanlar.Clear();
        kafaSayisi = enSeri = sizanSayisi = 0;
        dalgaAcik = false;
        dalgaBas = -1f;
        for (int i = 0; i < pop.Length; i++) { pop[i] = 0f; if (yildizlar[i] != null) yildizlar[i].rectTransform.localScale = Vector3.one; }
        HudYenile();
    }

    void DalgaBasladi(int index)
    {
        if (index != dalga) return;
        dalgaAcik = true;
        dalgaBas = Dusman.Saat;
    }

    // dalga kartındaki HEDEF satırının değeri (etiketi GameManager koyar): amber yıldız madde işareti
    public string KartSatiri()
    {
        if (hedefler.Count == 0) return "";
        string y = YildizGlif(true);
        var p = new List<string>();
        foreach (var h in hedefler) p.Add((y.Length > 0 ? "<color=#FFAF1F>" + y + "</color> " : "") + Ad(h));
        return string.Join(y.Length > 0 ? "      " : "   ·   ", p);
    }

    // dalga temizlendi (GameManager.EnemyCounterUpdate): sondakiler değerlendirilir, yıldızlar yazılır, karne döner
    public string DalgaBitti(int index)
    {
        if (index != dalga || gm == null) return "";
        foreach (var h in hedefler)
        {
            if (h.tamam || h.bozuldu || !h.Sonda) continue;
            bool ok = h.tur == Tur.Sizdirma ? sizanSayisi <= h.hedef
                    : h.tur == Tur.Savunma ? gm.AttackHeal * 100f >= h.hedef - 0.01f
                    : h.tur == Tur.Parazit || h.tur == Tur.Dev ? h.ilerleme >= 1
                    : false;
            if (ok) Tamamla(h); else Bozuk(h, false);
        }
        int maske = 0, yildiz = 0;
        for (int i = 0; i < hedefler.Count; i++) if (hedefler[i].tamam) { maske |= 1 << i; yildiz++; }
        int yeni = Rekorlar.YildizKaydet(harita, index, maske);
        kosudaYeniYildiz += yeni;
        SonYildiz = yildiz;
        // dalga süresi rekoru (zorluğa göre)
        int sn = dalgaBas >= 0f ? Mathf.FloorToInt(Dusman.Saat - dalgaBas) : 0;
        int eski = Rekorlar.DalgaSuresi(harita, index);
        bool rekor = sn > 0 && Rekorlar.DalgaSuresiKaydet(harita, index, sn);
        var s = new System.Text.StringBuilder();
        s.Append(Dil.F("DALGA {0} TEMİZLENDİ", index + 1));
        if (sn > 0)
        {
            s.Append("  ·  ").Append(Rekorlar.SureYazisi(sn));
            if (rekor && eski > 0) s.Append("  <color=#FFAF1F>").Append(Dil.T("YENİ DALGA REKORU")).Append("</color> <color=#8E9BA9>(").Append(Rekorlar.SureYazisi(eski)).Append(")</color>");
            else if (rekor) s.Append("  <color=#FFAF1F>").Append(Dil.T("İLK KAYIT")).Append("</color>");
            else if (eski > 0) s.Append("  <color=#8E9BA9>(").Append(Dil.F("rekor {0}", Rekorlar.SureYazisi(eski))).Append(")</color>");
        }
        s.Append("  ·  ").Append(YildizYazisi(yildiz, hedefler.Count));
        if (yeni > 0) s.Append(" <color=#FFAF1F>").Append(Dil.F("+{0} YENİ", yeni)).Append("</color>");
        if (kafaSayisi > 0) s.Append("  ·  ").Append(Dil.F("KAFA {0}", kafaSayisi));
        if (enSeri >= 2) s.Append("  ·  ").Append(Dil.F("SERİ ×{0}", enSeri));
        SonKarne = s.ToString();
        dalgaAcik = false;
        HudYenile();
        return SonKarne;
    }

    // bitiş paneli: haritanın yıldız toplamı
    public string BitisSatiri()
    {
        int t = Rekorlar.YildizToplam(harita), a = Rekorlar.YildizAzami(harita);
        if (a <= 0) return null;
        return Dil.F("YILDIZ {0} / {1}", t, a) + (kosudaYeniYildiz > 0 ? " (+" + kosudaYeniYildiz + ")" : "");
    }

    string YildizYazisi(int n, int m)
    {
        string dolu = YildizGlif(true), bos = YildizGlif(false);
        if (dolu.Length == 0) return Dil.F("YILDIZ {0}/{1}", n, m);
        var s = new System.Text.StringBuilder("<color=#FFAF1F>");
        for (int i = 0; i < n; i++) s.Append(dolu);
        s.Append("</color><color=#5A6470>");
        for (int i = n; i < m; i++) s.Append(bos);
        s.Append("</color>");
        return s.ToString();
    }

    // yazı tipinde ★ / ☆ varsa glif, yoksa boş (metin "YILDIZ n/m" olur)
    string YildizGlif(bool dolu)
    {
        var f = font != null ? font : (gm != null && gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset);
        char c = dolu ? '★' : '☆';
        return f != null && f.HasCharacter(c, true) ? c.ToString() : "";
    }

    // ---------------------------------------------------------------- ilerleme
    void Update()
    {
        if (gm == null) return;
        if (hedefler.Count > 0 && !gm.OyunBitti)
        {
            ZombileriTara();
            foreach (var h in hedefler)
                if (h.tur == Tur.Savunma && !h.tamam && !h.bozuldu && gm.AttackHeal * 100f < h.hedef - 0.01f) Bozuk(h, true);
        }
        HudGuncelle();
    }

    void ZombileriTara()
    {
        var liste = Dusman.Hepsi;
        for (int i = 0; i < liste.Count; i++)
        {
            var d = liste[i];
            // ölüler (dalga başında yerde kalan cesetler) yeniden abone edilmez
            if (d == null || d.OlduMu || !gorulen.Add(d)) continue;
            dogum[d] = Dusman.Saat;
            var dd = d;
            d.Vurdu += () => Sizdi(dd);
            d.Oldu += () => Oldu(dd);
        }
    }

    // jeneratöre vurdu (her yumrukta çağrılır; zombi başına bir kez sayılır)
    readonly HashSet<Dusman> sizanlar = new HashSet<Dusman>();
    void Sizdi(Dusman d)
    {
        if (d == null || !dalgaAcik || !sizanlar.Add(d)) return;
        sizanSayisi++;
        foreach (var h in hedefler)
        {
            if (h.tamam || h.bozuldu) continue;
            if (h.tur == Tur.Sizdirma && sizanSayisi > h.hedef) Bozuk(h, true);
            else if (h.tur == Tur.Parazit && Parazit(d)) Bozuk(h, true);
        }
    }

    static bool Parazit(Dusman d) => d != null && d.name.StartsWith("Parasite");
    static bool Dev(Dusman d) => d != null && d.bombaHasari > 0f && d.GetComponent<BossZombi>() == null;

    void Oldu(Dusman d)
    {
        if (d == null || !dalgaAcik) return;
        float yas = dogum.TryGetValue(d, out float t0) ? Dusman.Saat - t0 : 0f;
        foreach (var h in hedefler)
        {
            if (h.tamam || h.bozuldu) continue;
            switch (h.tur)
            {
                case Tur.Parazit:
                    if (Parazit(d) && !sizanlar.Contains(d)) h.ilerleme++;
                    break;
                case Tur.Dev:
                    if (!Dev(d)) break;
                    if (yas <= h.hedef) h.ilerleme++; else Bozuk(h, true);
                    break;
                case Tur.Boss:
                    if (d.GetComponent<BossZombi>() == null) break;
                    if (yas <= h.hedef) Tamamla(h); else Bozuk(h, true);
                    break;
                case Tur.Polis:
                    { var z = d.GetComponent<ZirhliZombi>(); if (z != null && !z.Kirik) Ilerle(h, 1); }
                    break;
                case Tur.Golge:
                    { var g = d.GetComponent<GolgeZombi>(); if (g != null && g.Fenerde) Ilerle(h, 1); }
                    break;
                case Tur.Bombaci:
                    { var b = d.GetComponent<BombaciAsker>(); if (b != null && !b.PimCekildi) Ilerle(h, 1); }
                    break;
            }
        }
        HudYenile();
    }

    // silah / balta isabeti (kafa, öldü)
    void Vurus(SilahTemel s, Dusman d, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        if (!dalgaAcik || !oldu || bagisik) return;
        if (kafa) kafaSayisi++;
        foreach (var h in hedefler)
        {
            if (h.tamam || h.bozuldu) continue;
            if (h.tur == Tur.Kafa && kafa) Ilerle(h, 1);
            else if (h.tur == Tur.Balta && s is Balta) Ilerle(h, 1);
        }
    }

    void PatlamaOldu(Vector3 merkez, int olen, string ad, bool havada)
    {
        if (!dalgaAcik || olen <= 0) return;
        bool bomba = ad == "BOMBA" || ad == "HAVA PATLAMASI";
        foreach (var h in hedefler)
        {
            if (h.tamam || h.bozuldu) continue;
            if (h.tur == Tur.BombaCoklu && bomba && olen >= h.hedef) { h.ilerleme = h.hedef; Tamamla(h); }
            else if (h.tur == Tur.HavaPatlamasi && havada) Ilerle(h, 1);
            else if (h.tur == Tur.Patlayici && (ad == "VARİL" || ad == "TÜP")) Ilerle(h, olen);
        }
    }

    void Seri(int n)
    {
        if (!dalgaAcik) return;
        if (n > enSeri) enSeri = n;
        foreach (var h in hedefler)
            if (h.tur == Tur.Seri && !h.tamam && !h.bozuldu && n > h.ilerleme) { h.ilerleme = n; if (n >= h.hedef) Tamamla(h); else HudYenile(); }
    }

    void Ilerle(Hedef h, int n)
    {
        h.ilerleme += n;
        if (h.hedef > 0 && h.ilerleme >= h.hedef && !h.Sonda) { h.ilerleme = h.hedef; Tamamla(h); }
        else HudYenile();
    }

    void Tamamla(Hedef h)
    {
        if (h.tamam) return;
        h.tamam = true;
        int i = hedefler.IndexOf(h);
        if (i >= 0 && i < pop.Length) pop[i] = 1f;
        string odul = Odullendir(h.odul, out AudioClip ses);
        GeriBildirimHUD.Bildir((YildizGlif(true).Length > 0 ? YildizGlif(true) + " " : "") + Dil.T("HEDEF TAMAM"), Ad(h) + "   ·   <color=#7FD99A>" + odul + "</color>", 3.2f);
        if (ses != null) SesCalar.Cal2B(ses, 0.6f);
        HudYenile();
    }

    void Bozuk(Hedef h, bool duyur)
    {
        if (h.tamam || h.bozuldu) return;
        h.bozuldu = true;
        if (duyur) GeriBildirimHUD.Bildir(Dil.T("HEDEF KAÇTI"), Ad(h), 2.2f);
        HudYenile();
    }

    // ödül: dolu olan kaynak yerine öbürü
    string Odullendir(Odul o, out AudioClip ses)
    {
        var k = SesKutuphanesi.Al();
        ses = null;
        if (gm == null) return "";
        bool bombaDolu = Kaynaklar.Al(Kaynaklar.Bomba) >= gm.azamiBomba, kitDolu = Kaynaklar.Al(Kaynaklar.Saglik) >= gm.azamiSaglikKiti;
        if (o == Odul.Bomba && bombaDolu) o = kitDolu ? Odul.Mermi : Odul.Kit;
        else if (o == Odul.Kit && kitDolu) o = bombaDolu ? Odul.Mermi : Odul.Bomba;
        switch (o)
        {
            case Odul.Bomba:
                if (gm.GranadeCounter != null) gm.GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, 1).ToString(); else Kaynaklar.Ekle(Kaynaklar.Bomba, 1);
                ses = k != null ? k.kutuBombaAl : null;
                return Dil.T("+1 BOMBA");
            case Odul.Kit:
                if (gm.HealthCounter != null) gm.HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, 1).ToString(); else Kaynaklar.Ekle(Kaynaklar.Saglik, 1);
                ses = k != null ? k.kutuKitAl : null;
                return Dil.T("+1 ONARIM KİTİ");
            default:
                gm.MermiEkle("Keles", MermiOdulu);
                ses = k != null ? k.kutuMermiAl : null;
                return Dil.F("+{0} KELEŞ MERMİSİ", MermiOdulu);
        }
    }

    // ---------------------------------------------------------------- HUD (sağ üst, dalga panelinin altında)
    void HudKur()
    {
        ust = gm.EnemyCounter != null ? gm.EnemyCounter.transform.parent as RectTransform : null;
        if (ust == null) return;
        font = gm.EnemyCounter.font;
        kok = new GameObject("DalgaHedefleri", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.gameObject.layer = ust.gameObject.layer;
        kok.SetParent(ust.parent, false);
        kok.SetSiblingIndex(ust.GetSiblingIndex() + 1);
        bool sabit = ust.anchorMin == ust.anchorMax;
        if (sabit)
        {
            kok.anchorMin = kok.anchorMax = ust.anchorMin;
            kok.pivot = new Vector2(ust.pivot.x, 1f);
            kok.sizeDelta = new Vector2(ust.sizeDelta.x, Boy);
            // dalga panelinin hemen altında yankı kaydı etiketi ("YANKI PROTOKOLÜ · KAYIT") duruyor: onun da altına
            kok.anchoredPosition = new Vector2(ust.anchoredPosition.x, ust.anchoredPosition.y - ust.sizeDelta.y * ust.pivot.y - 54f);
        }
        else
        {
            kok.anchorMin = kok.anchorMax = new Vector2(1f, 1f);
            kok.pivot = new Vector2(1f, 1f);
            kok.sizeDelta = new Vector2(370f, Boy);
            kok.anchoredPosition = new Vector2(-20f, -150f);
        }
        var zemin = kok.gameObject.AddComponent<Image>();
        var ustIm = ust.GetComponent<Image>();
        if (ustIm != null && ustIm.sprite != null) { zemin.sprite = ustIm.sprite; zemin.type = ustIm.type; zemin.pixelsPerUnitMultiplier = ustIm.pixelsPerUnitMultiplier; }
        zemin.color = new Color(0.04f, 0.06f, 0.08f, 0.82f);
        zemin.raycastTarget = false;
        grup = kok.gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;

        var baslik = Yazi("Baslik", kok, 12f, new Vector2(14f, -5f), new Vector2(200f, 16f), TextAlignmentOptions.Left);
        baslik.text = Dil.T("YILDIZ HEDEFLERİ");
        baslik.color = Amber;
        baslik.characterSpacing = 5f;
        Sprite yildiz = YildizSprite();
        for (int i = 0; i < 2; i++)
        {
            var satir = new GameObject("Satir" + i, typeof(RectTransform)).GetComponent<RectTransform>();
            satir.gameObject.layer = kok.gameObject.layer;
            satir.SetParent(kok, false);
            satir.anchorMin = new Vector2(0f, 1f); satir.anchorMax = new Vector2(1f, 1f);
            satir.pivot = new Vector2(0f, 1f);
            satir.anchoredPosition = new Vector2(0f, -24f - i * 25f);
            satir.sizeDelta = new Vector2(0f, 24f);
            satirlar[i] = satir;
            var y = new GameObject("Yildiz", typeof(RectTransform)).GetComponent<RectTransform>();
            y.gameObject.layer = kok.gameObject.layer;
            y.SetParent(satir, false);
            y.anchorMin = y.anchorMax = new Vector2(0f, 0.5f);
            y.pivot = new Vector2(0.5f, 0.5f);
            y.anchoredPosition = new Vector2(22f, 0f);
            y.sizeDelta = new Vector2(16f, 16f);
            yildizlar[i] = y.gameObject.AddComponent<Image>();
            yildizlar[i].sprite = yildiz;
            yildizlar[i].raycastTarget = false;
            adlar[i] = Yazi("Ad", satir, 15f, new Vector2(38f, 0f), new Vector2(250f, 22f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            YaziSigdir.Sigdir(adlar[i], 0.72f);
            sayaclar[i] =Yazi("Sayac", satir, 15f, new Vector2(-12f, 0f), new Vector2(80f, 22f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            sayaclar[i].fontStyle = FontStyles.Bold;
        }
        HudYenile();
    }

    TextMeshProUGUI Yazi(string ad, RectTransform ustRt, float boy, Vector2 konum, Vector2 alan, TextAlignmentOptions hiza, Vector2? anchor = null, Vector2? pivot = null)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ustRt.gameObject.layer;
        rt.SetParent(ustRt, false);
        rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(0f, 1f);
        rt.pivot = pivot ?? new Vector2(0f, 1f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var y = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.fontSize = boy;
        y.alignment = hiza;
        y.enableWordWrapping = false;
        y.overflowMode = TextOverflowModes.Ellipsis;
        y.raycastTarget = false;
        y.color = Metin;
        y.outlineWidth = 0.15f;
        y.outlineColor = new Color32(0, 0, 0, 180);
        return y;
    }

    void HudYenile()
    {
        if (kok == null) return;
        for (int i = 0; i < 2; i++)
        {
            bool var = i < hedefler.Count;
            satirlar[i].gameObject.SetActive(var);
            if (!var) continue;
            var h = hedefler[i];
            Color renk = h.tamam ? Iyi : h.bozuldu ? Soluk : Metin;
            adlar[i].text = h.bozuldu ? "<s>" + Ad(h) + "</s>" : Ad(h);
            adlar[i].color = renk;
            string sayac = h.tamam ? Dil.T("TAMAM") : h.bozuldu ? Dil.T("KAÇTI") : h.SayacVar ? (h.tur == Tur.Parazit || h.tur == Tur.Dev ? h.ilerleme.ToString() : h.ilerleme + "/" + h.hedef) : "";
            sayaclar[i].text = sayac;
            // uzun hedef adı "…" ile kesiliyordu: sayaca kadar olan yeri kullanır, yine sığmazsa küçülür
            float sayacGen = string.IsNullOrEmpty(sayac) ? 0f : sayaclar[i].GetPreferredValues(sayac).x + 8f;
            adlar[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(120f, kok.rect.width - 38f - 12f - sayacGen), adlar[i].rectTransform.sizeDelta.y);
            sayaclar[i].color = h.tamam ? Amber : h.bozuldu ? Soluk : Metin;
            yildizlar[i].color = h.tamam ? Amber : h.bozuldu ? new Color(Soluk.r, Soluk.g, Soluk.b, 0.35f) : new Color(1f, 1f, 1f, 0.3f);
        }
    }

    void HudGuncelle()
    {
        if (kok == null || grup == null) return;
        if (yankiAnlatimi == null) yankiAnlatimi = gm.GetComponent<YankiAnlatimi>();
        bool goster = hedefler.Count > 0 && !GameManager.isGamePaused && !GirisSahnesi.Oynuyor && !BossGirisi.Oynuyor && !ZaferSahnesi.Aktif && !gm.OyunBitti
                      && (ust == null || ust.gameObject.activeInHierarchy) && (yankiAnlatimi == null || !yankiAnlatimi.KartGorunur)
                      && !GeriBildirimHUD.DuyuruKartiAcik;
        alfa = Mathf.MoveTowards(alfa, goster ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        grup.alpha = alfa;
        for (int i = 0; i < 2 && i < hedefler.Count; i++)
        {
            if (pop[i] <= 0f) continue;
            // yıldız 1'den birden 1.6'ya sıçrayıp sonunda 1'e geri çakılıyordu: 0.6 sn'de 1 → 1.75 → 1 yumuşak şişer
            pop[i] = Mathf.MoveTowards(pop[i], 0f, Time.unscaledDeltaTime / 0.6f);
            float s = 1f + 0.75f * Mathf.Sin(pop[i] * Mathf.PI);
            yildizlar[i].rectTransform.localScale = new Vector3(s, s, 1f);
            if (pop[i] <= 0f) yildizlar[i].rectTransform.localScale = Vector3.one;
        }
    }

    static Sprite yildizSprite;
    // beş köşeli yıldız (32 px, kenarları yumuşak)
    static Sprite YildizSprite()
    {
        if (yildizSprite != null) return yildizSprite;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var kose = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0 ? 0.48f : 0.2f) * n;
            kose[i] = new Vector2(n / 2f + Mathf.Cos(a) * r, n / 2f + Mathf.Sin(a) * r);
        }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 4 alt örnek
                int ic = 0;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        if (Icinde(kose, new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f))) ic++;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ic / 4f));
            }
        tex.Apply();
        yildizSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        yildizSprite.name = "Yildiz";
        return yildizSprite;
    }

    static bool Icinde(Vector2[] p, Vector2 q)
    {
        bool ic = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if ((p[i].y > q.y) != (p[j].y > q.y) && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) ic = !ic;
        return ic;
    }

    // ---------------------------------------------------------------- test
    public void TestSizdirma(Dusman d) { if (d != null) { gorulen.Add(d); Sizdi(d); } }
    public void TestDalgaAc() { dalgaAcik = true; if (dalgaBas < 0f) dalgaBas = Dusman.Saat; }
}
