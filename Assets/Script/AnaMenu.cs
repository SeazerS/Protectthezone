using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ana menü: oyna -> bölüm seç (zorluk + ek kurallar) -> yükleme ekranı; sicil (rekorlar, rütbe, nişanlar); hepsi çalışma anında kurulur
public class AnaMenu : MonoBehaviour
{
    [Header("Paneller")]
    public GameObject anaPanel;
    public GameObject haritaPanel;
    public GameObject ayarlarPanel;
    public GameObject nasilPanel;
    public GameObject yuklemePanel;

    [Header("Yukleme ekrani")]
    public Image yuklemeDolgu;
    public TextMeshProUGUI yuklemeYazi;

    [Header("Arka plan")]
    public RectTransform arkaPlan;
    [Tooltip("Bir yakinlasip uzaklasma turunun suresi (sn).")]
    public float yakinlasmaSuresi = 50f;
    [Tooltip("En yakin anda olcek artisi (0.06 = %6).")]
    public float yakinlasma = 0.07f;

    [Header("Bilgi")]
    [Tooltip("Sol alttaki toplam istatistik satiri (indirilen zombi, zafer). Harita rekorlari kartlarin resminde rozet.")]
    public TextMeshProUGUI enIyiYazi;

    [Header("Ses")]
    public AudioClip uzerineSesi;
    public AudioClip onaySesi;

    static AnaMenu etkin;
    bool yukleniyor;
    // sicil paneli sahnede yok, bölüm seç panelinden kopyalanıyor
    GameObject sicilPanel;

    void Start()
    {
        etkin = this;
        Time.timeScale = 1f;
        GameManager.isGamePaused = false;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SesleriMikseraBagla();
        ArayuzuKur(false);
        // dil ayarlardan kaydedilip menü yeniden kurulduysa oyuncu ayarlarda kaldığı yerden devam etsin
        if (SettingsManager.DilYenilemesi) { SettingsManager.DilYenilemesi = false; Ayarlar(); }
    }

    // 05.12: dil ayarlarda değişince sayılı / birleşik yazılar yeniden kurulur (birebir yazıları DilTarayici çevirir)
    void OnEnable() => Dil.Degisti += DilDegisti;
    void OnDisable() => Dil.Degisti -= DilDegisti;

    void DilDegisti()
    {
        if (enIyiYazi != null) enIyiYazi.text = ToplamSatiri();
        RutbeGoster();
        HizliBaslaGoster();
        ZorlukGoster();
        HaritaRozetleri();
        if (surumYazi != null) surumYazi.text = SurumMetni();
    }

    // sahnedeki müzik ve rüzgâr kaynağının çıkış grubu boş kalmış: ses ayarları menüde de işlesin diye burada bağlanıyor
    void SesleriMikseraBagla()
    {
        var k = SesKutuphanesi.Al();
        if (k == null) return;
        foreach (var a in GetComponentsInChildren<AudioSource>(true))
        {
            if (a.outputAudioMixerGroup != null) continue;
            var grup = a.clip != null && a.clip.name == "menu_muzik" ? k.muzikGrubu : k.efektGrubu;
            if (grup != null) a.outputAudioMixerGroup = grup;
        }
    }

    // bütün menü arayüzünü kurar. onizleme: Play dışında (düzenleyicideki Game görünümü) çağrılır; açılış girişi atlanır, başlık hemen kurulur
    public void ArayuzuKur(bool onizleme)
    {
        // sicil, bölüm seç paneli henüz elden geçmeden kopyalanır
        SicilPaneliKur();
        // M satırı yankı sayfasından önce eklenmeli: sonradan eklenince ikinci sayfada gizlenmiyor, yankı yazılarının üstüne biniyordu
        if (nasilPanel != null) AlarmTusSatiri();
        // nasıl oynanır'a yankı protokolü sayfası
        YankiMenuSayfasi.Kur(nasilPanel);
        // açılış: önce WinterAp marka kartı (MarkaGirisi), sonra korku girişi (AcilisGirisi), sonra başlık: PROTECT THE / dev ZONE çarparak iner
        if (onizleme) MenuBasligi.Kur(anaPanel);
        else
        {
            var yaziTipi = enIyiYazi != null ? enIyiYazi.font : null;
            MarkaGirisi.Baslat(yaziTipi, () => AcilisGirisi.Baslat(yaziTipi, GirisBitti));
        }
        // arka plan: ateş, lambalar, kıvılcım, kül, duman
        MenuArkaPlan.Kur(arkaPlan);
        Goster(anaPanel);
        if (enIyiYazi != null) enIyiYazi.text = ToplamSatiri();
        AnaPanelEkleri();
        ZorlukSecici();
        HaritaRozetleri();
        HaritaKartlari();
        KontrolMetinleri();
        SurumYazisi();
        // 17.11: düğmeler pahlı çelik levha (MenuDugmesi); en sonda, bütün paneller yerleştikten sonra
        DugmeleriGiydir();
    }

    // açılış girişi bitti (ya da hiç oynamadı): başlık iner; düğmeler de şimdi süzülsün, yoksa girişleri siyah perdenin arkasında oynayıp bitiyor
    void GirisBitti()
    {
        MenuBasligi.Kur(anaPanel);
        if (anaPanel == null) return;
        // MenuDugmesi girişini OnEnable'da başlatıyor: kapatıp açmak yetiyor
        foreach (var m in anaPanel.GetComponentsInChildren<MenuDugmesi>()) { m.enabled = false; m.enabled = true; }
    }

    // ana panel düğmeleri (OYNA amber, diğerleri koyu), SON OYUN çipi ve panellerin Geri düğmeleri; sahne değişmedi
    void DugmeleriGiydir()
    {
        if (anaPanel == null) return;
        Transform p = anaPanel.transform;
        var liste = new[]
        {
            ("Oyna", MenuDugmesi.Tur.Birincil, MenuDugmesi.Simge.Oyna), ("Ayarlar", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Ayarlar),
            ("NasilOynanir", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Nasil), ("Sicil", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Sicil),
            ("Cikis", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Cikis),
        };
        for (int i = 0; i < liste.Length; i++)
        {
            Transform t = p.Find(liste[i].Item1);
            if (t != null && t.TryGetComponent(out Button b)) MenuDugmesi.Kur(b, liste[i].Item2, liste[i].Item3, i, Font);
        }
        if (hizliKok != null && hizliKok.TryGetComponent(out Button hb)) MenuDugmesi.Kur(hb, MenuDugmesi.Tur.Cip, MenuDugmesi.Simge.Yok, 1, Font);
        foreach (var panel in new[] { haritaPanel, nasilPanel, sicilPanel })
        {
            Transform g = panel != null ? panel.transform.Find("Geri") : null;
            if (g != null && g.TryGetComponent(out Button gb)) MenuDugmesi.Kur(gb, MenuDugmesi.Tur.Kucuk, MenuDugmesi.Simge.Geri, 0, Font);
        }
    }

    // kontroller sayfasında sağ tık: nişan / dürbün + pompalının çift namlusu + ağır balta; dalga sayısı bölüme göre
    void KontrolMetinleri()
    {
        if (nasilPanel == null) return;
        foreach (var t in nasilPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            // satır adına göre: eski metne ("Nişan al (Sniper)") bakan eşleşme sahne metni değişince hiç tutmuyordu
            if (t.name == "Aciklama_SAĞ TIK") t.text = Dil.T("Nişan al / çift namlu / ağır balta");
            // 24.11 tuşlar ayardan (Tuslar): "E (basılı)" satırı silah incelemeye verildi, onarım E satırına katıldı
            else if (t.name == "Aciklama_E") t.text = Dil.T("Kutu al  ·  onar (basılı tut)");
            else if (t.name == "Aciklama_E (basılı)") t.text = Dil.T("Silahı incele");
            // tuş ayarlardan değişince metin de değişsin (25.11: aynı menü oturumunda eski tuş yazıyordu); 05.12: kalıp, dil değişince de
            else if (t.name == "Gorev_2") TusRozeti.BaglaKalip(t, Tuslar.Eylem.Etkilesim, "Savunma sıfırlanırsa kaybedersin. Hasarlı jeneratörde {0} basılı tut: 1 kit harcar, az az onarır.");
            else if (t.name == "Tus" && t.transform.parent != null)
            {
                string cip = t.transform.parent.name;
                if (cip == "Tus_E") TusRozeti.Bagla(t, Tuslar.Eylem.Etkilesim);
                else if (cip == "Tus_E (basılı)") TusRozeti.Bagla(t, Tuslar.Eylem.Incele);
                else if (cip == "Tus_T") TusRozeti.Bagla(t, Tuslar.Eylem.Bomba);
                else if (cip == "Tus_F") TusRozeti.Bagla(t, Tuslar.Eylem.Fener);
                else if (cip == "Tus_R") TusRozeti.Bagla(t, Tuslar.Eylem.Sarjor);
            }
            // mola bilgisi zaten ENTER satırında ve sonraki maddede: satır panelden taşmasın (05.12: sahne yazısı İngilizceye çevrilmiş olabilir, Türkçesine bakılır)
            else if (Turkcesi(t.text).StartsWith("5 dalgayı temizle.")) t.text = Dil.T("Dalgaları temizle (Bölüm 1: 5, Bölüm 2: 6). Son dalgada boss gelir. Şehir, Karantina temizlenince açılır.");
            // sığmayan satır kutusuna küçülsün, taşmasın (tuş açıklamaları + görev maddeleri)
            if ((t.name.StartsWith("Gorev_") || t.name.StartsWith("Aciklama_")) && !t.enableAutoSizing)
            {
                t.enableWordWrapping = false;
                t.fontSizeMax = t.fontSize;
                t.fontSizeMin = t.fontSize * 0.72f;
                t.enableAutoSizing = true;
            }
            // uzun atanmış tuş adı (ORTA TIK, PAGEDOWN...) çipten taşmasın, küçülsün
            if (t.name == "Tus" && !t.enableAutoSizing) YaziSigdir.Sigdir(t, 0.6f);
        }
    }

    // ekrandaki birebir yazının Türkçesi (tabloda yoksa kendisi): sahne yazısına bakan eşleşmeler iki dilde de tutsun
    static string Turkcesi(string s) => Dil.Cevir(s, Dil.Kod.TR, out string tr) ? tr : s;

    // 17.11: kritik savunma alarmını susturan M tuşu, sağ sütunda ESC'nin üstüne (ESC bir sıra iner); iki kez çalışsa tekrar eklemez
    void AlarmTusSatiri()
    {
        Transform p = nasilPanel.transform;
        var chip = p.Find("Tus_ESC") as RectTransform;
        var aciklama = p.Find("Aciklama_ESC") as RectTransform;
        if (p.Find("Tus_M") != null || chip == null || aciklama == null) return;
        var yeniChip = Instantiate(chip, p);
        yeniChip.name = "Tus_M";
        yeniChip.anchoredPosition = chip.anchoredPosition;
        var yeniAciklama = Instantiate(aciklama, p);
        yeniAciklama.name = "Aciklama_M";
        yeniAciklama.anchoredPosition = aciklama.anchoredPosition;
        chip.anchoredPosition -= new Vector2(0f, 50f);
        aciklama.anchoredPosition -= new Vector2(0f, 50f);
        var tus = yeniChip.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tus != null) TusRozeti.Bagla(tus, Tuslar.Eylem.Alarm);
        var yazi = yeniAciklama.GetComponent<TextMeshProUGUI>();
        if (yazi != null) yazi.text = Dil.T("Kritik savunma alarmını kapat / aç");
    }

    TextMeshProUGUI surumYazi;
    static string SurumMetni() => Dil.F("v{0}   ·   F12 ekran görüntüsü", Application.version);

    // sağ altta sürüm ve ekran görüntüsü tuşu
    void SurumYazisi()
    {
        Canvas c = anaPanel != null ? anaPanel.GetComponentInParent<Canvas>() : null;
        if (c == null) return;
        TMP_FontAsset font = enIyiYazi != null ? enIyiYazi.font : null;
        var y = MenuYazisi(c.rootCanvas.transform, "Surum", SurumMetni(), font, 15f,
                           new Color32(0x8E, 0x9B, 0xA9, 0xC0), Vector2.zero, new Vector2(520f, 24f), TextAlignmentOptions.BottomRight);
        surumYazi = y;
        var rt = y.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-26f, 16f);
        y.characterSpacing = 3f;
    }

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color MetinRengi = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color SolukRenk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Mavi = new Color32(0x6F, 0xE3, 0xFF, 0xFF);
    static readonly Color Kirmizi = new Color32(0xFF, 0x5A, 0x4A, 0xFF);
    static readonly Color KoyuYazi = new Color(0.1f, 0.07f, 0.02f);
    TMP_FontAsset Font => enIyiYazi != null ? enIyiYazi.font : null;

    // ------------------------------------------------------------------ ana panel: sicil düğmesi, rütbe, son oyun
    RectTransform rutbeKok;
    Image rutbeDolgu;
    RutbeRozeti rutbeRozet;
    TextMeshProUGUI rutbeAd, rutbeIlerleme;
    RectTransform hizliKok;
    TextMeshProUGUI hizliYazi;

    void AnaPanelEkleri()
    {
        if (anaPanel == null) return;
        Transform p = anaPanel.transform;
        var nasil = p.Find("NasilOynanir") as RectTransform;
        var cikis = p.Find("Cikis") as RectTransform;
        var oyna = p.Find("Oyna") as RectTransform;
        if (nasil != null && cikis != null && p.Find("Sicil") == null)
        {
            // SİCİL, NASIL OYNANIR'ın altına; ÇIKIŞ bir sıra aşağı
            float adim = cikis.anchoredPosition.y - nasil.anchoredPosition.y;
            var sicil = Instantiate(nasil, p);
            sicil.name = "Sicil";
            sicil.SetSiblingIndex(cikis.GetSiblingIndex());
            sicil.anchoredPosition = cikis.anchoredPosition;
            cikis.anchoredPosition += new Vector2(0f, adim);
            var yazi = sicil.GetComponentInChildren<TextMeshProUGUI>(true);
            if (yazi != null) yazi.text = Dil.T("SİCİL");
            var b = sicil.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(Sicil);
        }
        RutbeKur(p);
        if (oyna != null) HizliBaslaKur(p, oyna);
    }

    // sol altta, istatistik satırının üstünde: rütbe rozeti (kalkan + şevron + yıldız), rütbe adı, tecrübe çubuğu
    void RutbeKur(Transform p)
    {
        rutbeKok = new GameObject("Rutbe", typeof(RectTransform)).GetComponent<RectTransform>();
        rutbeKok.SetParent(p, false);
        rutbeKok.anchorMin = rutbeKok.anchorMax = rutbeKok.pivot = Vector2.zero;
        rutbeKok.anchoredPosition = new Vector2(172f, 104f);
        rutbeKok.sizeDelta = new Vector2(640f, 60f);
        // kökün sol altından ölçülür
        rutbeRozet = RutbeRozeti.Kur(rutbeKok, 0, 62f, new Vector2(27f, 30f), Vector2.zero);
        rutbeAd = MenuYazisi(rutbeKok, "Ad", "", Font, 22f, MetinRengi, new Vector2(66f, 40f), new Vector2(560f, 30f), TextAlignmentOptions.MidlineLeft);
        rutbeAd.rectTransform.anchorMin = rutbeAd.rectTransform.anchorMax = Vector2.zero;
        rutbeAd.rectTransform.pivot = new Vector2(0f, 0.5f);
        rutbeAd.characterSpacing = 4f;
        var zemin = Resim(rutbeKok, "CubukZemin", null, new Color(1f, 1f, 1f, 0.12f), Vector2.zero, new Vector2(66f, 16f), new Vector2(260f, 4f));
        zemin.rectTransform.pivot = new Vector2(0f, 0.5f);
        rutbeDolgu = Resim(zemin.rectTransform, "Dolgu", null, Amber, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 4f));
        rutbeDolgu.rectTransform.pivot = new Vector2(0f, 0.5f);
        rutbeIlerleme = MenuYazisi(rutbeKok, "Ilerleme", "", Font, 13f, SolukRenk, new Vector2(340f, 16f), new Vector2(330f, 20f), TextAlignmentOptions.MidlineLeft);
        rutbeIlerleme.rectTransform.anchorMin = rutbeIlerleme.rectTransform.anchorMax = Vector2.zero;
        rutbeIlerleme.rectTransform.pivot = new Vector2(0f, 0.5f);
        rutbeIlerleme.characterSpacing = 2f;
        RutbeGoster();
    }

    void RutbeGoster()
    {
        if (rutbeKok == null) return;
        int t = Rutbe.Tecrube, b = Rutbe.Basamak(t), sonraki = Rutbe.SonrakiEsik(b);
        rutbeRozet.Ayarla(b);
        string renk = ColorUtility.ToHtmlStringRGB(RutbeRozeti.KademeRengi(b));
        // Rutbe.Ad seçili dilde döner
        rutbeAd.text = Dil.F("<size=65%><color=#8E9BA9>RÜTBE</color></size>   <b><color=#{0}>{1}</color></b>", renk, Rutbe.Ad(b));
        rutbeDolgu.color = RutbeRozeti.KademeRengi(b);
        rutbeDolgu.rectTransform.sizeDelta = new Vector2(260f * Rutbe.Ilerleme(t), 4f);
        rutbeIlerleme.text = sonraki < 0 ? Dil.F("{0} TECRÜBE  ·  EN ÜST RÜTBE", Rekorlar.Sayi(t))
                                         : Dil.F("{0} / {1}  ·  SONRAKİ: {2}", Rekorlar.Sayi(t), Rekorlar.Sayi(sonraki), Rutbe.Ad(b + 1));
    }

    // OYNA'nın sağında: son oynanan bölüm + zorluk, tek tıkla aynı ayarlarla başlar
    void HizliBaslaKur(Transform p, RectTransform oyna)
    {
        string sahne = PlayerPrefs.GetString(Rekorlar.SonHaritaAnahtari, "");
        if (string.IsNullOrEmpty(sahne) || (sahne == "SampleScene" && !SehirAcik)) return;
        hizliKok = new GameObject("HizliBasla", typeof(RectTransform)).GetComponent<RectTransform>();
        hizliKok.SetParent(p, false);
        hizliKok.anchorMin = hizliKok.anchorMax = new Vector2(0f, 1f);
        hizliKok.pivot = new Vector2(0f, 0.5f);
        hizliKok.anchoredPosition = oyna.anchoredPosition + new Vector2(oyna.sizeDelta.x + 18f, 0f);
        hizliKok.sizeDelta = new Vector2(360f, 44f);
        Sprite kutu = oyna.TryGetComponent(out Image oi) ? oi.sprite : null;
        var zemin = hizliKok.gameObject.AddComponent<Image>();
        if (kutu != null) { zemin.sprite = kutu; zemin.type = Image.Type.Sliced; }
        zemin.color = new Color(0.1f, 0.13f, 0.17f, 0.92f);
        var cerceve = Resim(hizliKok, "Cerceve", oyna.Find("Cerceve")?.GetComponent<Image>()?.sprite, new Color(1f, 1f, 1f, 0.14f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        cerceve.type = Image.Type.Sliced;
        Ger(cerceve.rectTransform);
        Resim(hizliKok, "Ucgen", Ucgen(), Amber, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(12f, 14f));
        hizliYazi = MenuYazisi(hizliKok, "Yazi", "", Font, 15f, MetinRengi, new Vector2(16f, 0f), new Vector2(320f, 40f), TextAlignmentOptions.MidlineLeft);
        hizliYazi.rectTransform.anchorMin = hizliYazi.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        hizliYazi.rectTransform.pivot = new Vector2(0f, 0.5f);
        hizliYazi.characterSpacing = 3f;
        hizliYazi.enableAutoSizing = true; hizliYazi.fontSizeMin = 11f; hizliYazi.fontSizeMax = 15f;
        var b = hizliKok.gameObject.AddComponent<Button>();
        b.targetGraphic = zemin;
        var renkler = b.colors; renkler.highlightedColor = new Color(1.2f, 1.2f, 1.2f); b.colors = renkler;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        b.onClick.AddListener(HizliBasla);
        var ses = hizliKok.gameObject.AddComponent<MenuDugmeSesi>();
        ses.cerceve = cerceve; ses.normal = cerceve.color; ses.vurgulu = Amber;
        HizliBaslaGoster();
    }

    void HizliBaslaGoster()
    {
        if (hizliYazi == null) return;
        string sahne = PlayerPrefs.GetString(Rekorlar.SonHaritaAnahtari, "");
        var seviye = (Zorluk.Seviye)Mathf.Clamp(PlayerPrefs.GetInt("SonZorluk", (int)Zorluk.Secili), 0, Zorluk.Sayi - 1);
        var kurallar = (Zorluk.Kural)PlayerPrefs.GetInt("SonKurallar", 0);
        string ek = "";
        foreach (var kb in Zorluk.Kurallar) if ((kurallar & kb.kural) != 0) ek += " +" + Dil.T(kb.ad);
        string renk = ColorUtility.ToHtmlStringRGB(Zorluk.Al(seviye).renk);
        // etiket + harita + zorluk yan yana (cümle değil): parçalar ayrı çevrilir
        string son = Dil.T("SON OYUN"), harita = HaritaAdi(sahne), zad = Dil.T(Zorluk.Al(seviye).ad);
        hizliYazi.text = "<color=#8E9BA9>" + son + "</color>   " + harita + "   <color=#" + renk + ">" + zad + ek + "</color>";
        // çip yazıya göre genişler (KÂBUS + dört ek kural uzun): harf başına ~12 px (15 pt + aralık), yazı çipin dışına çıkmasın
        int harf = (son + "   " + harita + "   " + zad + ek).Length;
        float en = Mathf.Clamp(52f + harf * 12.3f, 360f, 760f);
        hizliKok.sizeDelta = new Vector2(en, hizliKok.sizeDelta.y);
        hizliYazi.rectTransform.sizeDelta = new Vector2(en - 52f, 40f);
    }

    // son oyunun ayarlarıyla (zorluk + ek kurallar) hemen başla
    public void HizliBasla()
    {
        string sahne = PlayerPrefs.GetString(Rekorlar.SonHaritaAnahtari, "");
        if (string.IsNullOrEmpty(sahne) || yukleniyor) return;
        Zorluk.Secili = (Zorluk.Seviye)Mathf.Clamp(PlayerPrefs.GetInt("SonZorluk", (int)Zorluk.Secili), 0, Zorluk.Sayi - 1);
        Zorluk.SeciliKurallar = (Zorluk.Kural)PlayerPrefs.GetInt("SonKurallar", 0);
        HaritaSec(sahne);
    }

    static string HaritaAdi(string sahne)
    {
        switch (sahne)
        {
            case "KarantinaSokagi": return Dil.T("KARANTİNA SOKAĞI");
            case "SampleScene": return Dil.T("ŞEHİR MERKEZİ");
            default: return sahne.ToUpperInvariant();
        }
    }

    // ------------------------------------------------------------------ bölüm seç: zorluk + ölçüm çubukları + ek kurallar
    MenuDugmeSesi[] zorlukDugmeleri;
    TextMeshProUGUI[] zorlukYazilari;
    RectTransform[] zorlukKokleri;
    GameObject kabusKilidi;
    RectTransform onerilenCipi;
    TextMeshProUGUI zorlukAciklama;
    Image haritaAksan, kabusTonu;
    float kabusSarsinti = -1f, uyariBitis = -1f;
    string uyariMetni, ipucuMetni;
    // ölçüm çubukları: 6 ölçüm × 5 dilim
    readonly Image[][] dilimler = new Image[6][];
    readonly TextMeshProUGUI[] olcumAdlari = new TextMeshProUGUI[6];
    static readonly string[] OlcumAdlari = { "SÜRÜ", "ZOMBİ GÜCÜ", "BOSS", "KAYNAK", "YANKI", "MOLA / ONARIM" };
    // ek kural çipleri
    MenuDugmeSesi[] kuralCipleri;
    Image[] kuralIsiklari;
    TextMeshProUGUI[] kuralYazilari;

    // harita seç: kartların altında KOLAY / ORTA / ZOR / KÂBUS, ölçüm çubukları, açıklama, ek kurallar; panel 150 px uzuyor (sahne değişmiyor)
    void ZorlukSecici()
    {
        if (haritaPanel == null) return;
        Transform p = haritaPanel.transform;
        var geri = p.Find("Geri") as RectTransform;
        if (geri == null || p.Find("Zorluk") != null) return;
        const float kayma = 75f;
        foreach (Transform c in p)
        {
            var rt = c as RectTransform;
            if (rt == null) continue;
            if (c.name == "Govde") rt.sizeDelta += new Vector2(0f, kayma * 2f);
            else if (c == geri) { rt.anchoredPosition = new Vector2(450f, -336f); rt.sizeDelta = new Vector2(280f, 54f); }
            else rt.anchoredPosition += new Vector2(0f, kayma);
        }
        Transform aksan = p.Find("Govde/AksanCizgi");
        if (aksan is RectTransform art) { art.anchoredPosition += new Vector2(0f, kayma); haritaAksan = art.GetComponent<Image>(); }

        // kâbusta panelin üstüne kızıl nefes
        kabusTonu = Resim((RectTransform)p, "KabusTonu", null, new Color(0.85f, 0.05f, 0.12f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Ger(kabusTonu.rectTransform);
        kabusTonu.transform.SetSiblingIndex(geri.GetSiblingIndex());

        var kok = new GameObject("Zorluk", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(geri.GetSiblingIndex());
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.anchoredPosition = new Vector2(0f, -190f);
        kok.sizeDelta = new Vector2(1100f, 46f);

        TMP_FontAsset font = geri.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        var etiket = MenuYazisi(kok, "Etiket", Dil.T("ZORLUK"), font, 18f, SolukRenk, new Vector2(-392f, 0f), new Vector2(160f, 30f), TextAlignmentOptions.MidlineRight);
        etiket.rectTransform.pivot = new Vector2(1f, 0.5f);
        etiket.characterSpacing = 8f;

        int n = Zorluk.Sayi;
        zorlukDugmeleri = new MenuDugmeSesi[n];
        zorlukYazilari = new TextMeshProUGUI[n];
        zorlukKokleri = new RectTransform[n];
        for (int i = 0; i < n; i++)
        {
            var d = Instantiate(geri, kok);
            d.name = "Zorluk_" + i;
            d.anchoredPosition = new Vector2(-285f + i * 190f, 0f);
            d.sizeDelta = new Vector2(176f, 46f);
            var b = d.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            var seviye = (Zorluk.Seviye)i;
            b.onClick.AddListener(() => ZorlukSec(seviye));
            zorlukKokleri[i] = d;
            zorlukDugmeleri[i] = d.GetComponent<MenuDugmeSesi>();
            // kilitli seviyeye tıklanınca onay sesi çalmasın (hata sesini ZorlukSec çalıyor)
            if (zorlukDugmeleri[i] != null) zorlukDugmeleri[i].kilitli = () => Zorluk.Kilitli(seviye);
            zorlukYazilari[i] = d.GetComponentInChildren<TextMeshProUGUI>(true);
            if (zorlukYazilari[i] != null)
            {
                zorlukYazilari[i].text = Dil.T(Zorluk.Al(seviye).ad);
                zorlukYazilari[i].fontSize = 22f;
                // kilitliyken EN "NIGHTMARE" kilit payıyla sığmıyordu: gerekirse küçülsün
                zorlukYazilari[i].enableAutoSizing = true; zorlukYazilari[i].fontSizeMax = 22f; zorlukYazilari[i].fontSizeMin = 14f;
            }
            if (seviye == Zorluk.Seviye.Kabus) kabusKilidi = KucukKilit(d, geri);
        }
        // önerilen seviyenin üstünde küçük çip (yeri ZorlukGoster'de)
        onerilenCipi = Cip(kok, "Onerilen", Dil.T("ÖNERİLEN"), geri.GetComponent<Image>()?.sprite, font, Amber, KoyuYazi, new Vector2(0.5f, 0.5f), Vector2.zero);
        onerilenCipi.sizeDelta = new Vector2(96f, 18f);
        var oy = onerilenCipi.GetComponentInChildren<TextMeshProUGUI>();
        oy.fontSize = 11f; oy.characterSpacing = 3f; oy.rectTransform.sizeDelta = onerilenCipi.sizeDelta;

        OlcumCubuklari(p, font, geri.GetSiblingIndex());

        zorlukAciklama = MenuYazisi(p, "ZorlukAciklama", "", font, 16f, SolukRenk, new Vector2(0f, -287f), new Vector2(1120f, 60f), TextAlignmentOptions.Center);
        zorlukAciklama.enableWordWrapping = true;
        // KÂBUS açıklaması + kuralı + ek kural satırı üç satırla kutunun sınırında: sığmazsa küçülür
        zorlukAciklama.enableAutoSizing = true; zorlukAciklama.fontSizeMax = 16f; zorlukAciklama.fontSizeMin = 12f;
        zorlukAciklama.transform.SetSiblingIndex(geri.GetSiblingIndex());

        EkKurallar(p, font, geri);
        ZorlukGoster();
    }

    // kilitli KÂBUS düğmesinde yazının solunda minik asma kilit (kelepçe + gövde)
    GameObject KucukKilit(RectTransform dugme, RectTransform geri)
    {
        Sprite dolu = geri.GetComponent<Image>()?.sprite;
        Sprite cerceve = geri.Find("Cerceve")?.GetComponent<Image>()?.sprite;
        var kilit = new GameObject("Kilit", typeof(RectTransform)).GetComponent<RectTransform>();
        kilit.SetParent(dugme, false);
        kilit.anchorMin = kilit.anchorMax = new Vector2(0f, 0.5f);
        kilit.anchoredPosition = new Vector2(26f, 0f);
        kilit.sizeDelta = new Vector2(20f, 24f);
        var kelepce = Resim(kilit, "Kelepce", cerceve, SolukRenk, new Vector2(0.5f, 0.5f), new Vector2(0f, 7f), new Vector2(12f, 13f));
        if (cerceve != null) { kelepce.type = Image.Type.Sliced; kelepce.pixelsPerUnitMultiplier = 2.2f; }
        var govde = Resim(kilit, "Govde", dolu, SolukRenk, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(17f, 13f));
        if (dolu != null) { govde.type = Image.Type.Sliced; govde.pixelsPerUnitMultiplier = 4f; }
        return kilit.gameObject;
    }

    // altı ölçüm: tehdit (sürü, güç, boss) seviyenin renginde, destek (kaynak, yankı, mola) mavi; 5 dilim
    void OlcumCubuklari(Transform p, TMP_FontAsset font, int sira)
    {
        var kok = new GameObject("Olcumler", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(sira);
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.anchoredPosition = new Vector2(0f, -238f);
        kok.sizeDelta = new Vector2(1140f, 30f);
        for (int i = 0; i < 6; i++)
        {
            var o = new GameObject("Olcum_" + i, typeof(RectTransform)).GetComponent<RectTransform>();
            o.SetParent(kok, false);
            o.anchorMin = o.anchorMax = new Vector2(0.5f, 0.5f);
            o.pivot = new Vector2(0f, 0.5f);
            o.anchoredPosition = new Vector2(-555f + i * 190f, 0f);
            o.sizeDelta = new Vector2(170f, 30f);
            var ad = MenuYazisi(o, "Ad", Dil.T(OlcumAdlari[i]), font, 11f, SolukRenk, new Vector2(0f, 9f), new Vector2(170f, 14f), TextAlignmentOptions.MidlineLeft);
            ad.rectTransform.anchorMin = ad.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ad.rectTransform.pivot = new Vector2(0f, 0.5f);
            ad.characterSpacing = 3f;
            olcumAdlari[i] = ad;
            dilimler[i] = new Image[5];
            for (int k = 0; k < 5; k++)
            {
                var d = Resim(o, "Dilim_" + k, null, SolukRenk, new Vector2(0f, 0.5f), new Vector2(k * 30f, -7f), new Vector2(26f, 6f));
                d.rectTransform.pivot = new Vector2(0f, 0.5f);
                dilimler[i][k] = d;
            }
        }
    }

    // ek kurallar satırı: dört çip (açık: ışık + renkli çerçeve); üzerine gelince açıklama satırında ne yaptığı
    void EkKurallar(Transform p, TMP_FontAsset font, RectTransform geri)
    {
        var kok = new GameObject("EkKurallar", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(geri.GetSiblingIndex());
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.anchoredPosition = new Vector2(0f, -336f);
        kok.sizeDelta = new Vector2(1100f, 34f);
        var etiket = MenuYazisi(kok, "Etiket", Dil.T("EK KURALLAR"), font, 15f, SolukRenk, new Vector2(-448f, 0f), new Vector2(170f, 30f), TextAlignmentOptions.MidlineRight);
        etiket.rectTransform.pivot = new Vector2(1f, 0.5f);
        etiket.characterSpacing = 5f;
        int n = Zorluk.Kurallar.Length;
        kuralCipleri = new MenuDugmeSesi[n];
        kuralIsiklari = new Image[n];
        kuralYazilari = new TextMeshProUGUI[n];
        for (int i = 0; i < n; i++)
        {
            var kb = Zorluk.Kurallar[i];
            var d = Instantiate(geri, kok);
            d.name = "Kural_" + kb.kural;
            d.anchoredPosition = new Vector2(-355f + i * 172f, 0f);
            d.sizeDelta = new Vector2(162f, 34f);
            var b = d.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            var kural = kb.kural;
            b.onClick.AddListener(() => KuralDegistir(kural));
            kuralCipleri[i] = d.GetComponent<MenuDugmeSesi>();
            var y = d.GetComponentInChildren<TextMeshProUGUI>(true);
            y.text = Dil.T(kb.ad);
            y.enableAutoSizing = false;
            y.enableWordWrapping = false;
            y.fontSize = 14f;
            y.characterSpacing = 3f;
            // "GLASS GENERATOR" elmasa ve sağ kenara değiyordu: iki yanda pay, sığmazsa küçülür
            y.margin = new Vector4(24f, 0f, 8f, 0f);
            YaziSigdir.Sigdir(y, 0.6f);
            kuralYazilari[i] = y;
            kuralIsiklari[i] = Resim(d, "Isik", Beyaz(), SolukRenk, new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(7f, 7f));
            kuralIsiklari[i].transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            string aciklama = kb.aciklama;
            var ip = d.gameObject.AddComponent<MenuIpucu>();
            ip.girdi = () => { ipucuMetni = "<color=#EAF0F5>" + Dil.T(kb.ad) + "</color>  ·  " + Dil.T(aciklama); AciklamaGoster(); };
            ip.cikti = () => { ipucuMetni = null; AciklamaGoster(); };
        }
    }

    void KuralDegistir(Zorluk.Kural k)
    {
        Zorluk.KuralDegistir(k);
        uyariBitis = -1f;
        ZorlukGoster();
    }

    void ZorlukSec(Zorluk.Seviye s)
    {
        if (Zorluk.Kilitli(s))
        {
            // kilitli: hata sesi, düğme sarsılır, şart açıklama satırında (KilitUyari değil: o Şehir kartının kilidini de sallıyordu)
            HataSesi();
            kabusSarsinti = Time.unscaledTime;
            uyariMetni = Dil.T("<color=#FF5A4A>KÂBUS KİLİTLİ</color>  ·  herhangi bir bölümde ZOR'u temizle");
            uyariBitis = Time.unscaledTime + 3f;
            AciklamaGoster();
            return;
        }
        Zorluk.Secili = s;
        uyariBitis = -1f;
        ZorlukGoster();
        HaritaRozetleri();
    }

    // test / menüye dönüş: kilit durumu değişmiş olabilir
    // sicil sıfırlanınca KÂBUS kilidi değişebilir: Zorluk önbelleği de yenilensin
    public void ZorlukYenile() { Zorluk.Yenile(); ZorlukGoster(); HaritaRozetleri(); }

    void ZorlukGoster()
    {
        if (zorlukDugmeleri == null) return;
        int secili = (int)Zorluk.Secili;
        Zorluk.Ayar simdiki = Zorluk.Simdiki;
        Color renk = simdiki.renk;
        for (int i = 0; i < zorlukDugmeleri.Length; i++)
        {
            var seviye = (Zorluk.Seviye)i;
            bool kilitli = Zorluk.Kilitli(seviye);
            if (zorlukDugmeleri[i] != null)
            {
                zorlukDugmeleri[i].vurgulu = kilitli ? new Color(1f, 1f, 1f, 0.3f) : Zorluk.Al(seviye).renk;
                zorlukDugmeleri[i].Secili = i == secili;
            }
            if (zorlukYazilari[i] != null)
            {
                zorlukYazilari[i].color = i == secili ? Zorluk.Al(seviye).renk : kilitli ? new Color(0.56f, 0.61f, 0.66f, 0.5f) : MetinRengi;
                // kilit 16-36 arasında: yazı 42'den başlasın, kilidin üstüne binmesin; sağda 14 pay çerçeveye yapışmasın
                zorlukYazilari[i].margin = kilitli ? new Vector4(42f, 0f, 14f, 0f) : Vector4.zero;
            }
        }
        if (kabusKilidi != null) kabusKilidi.SetActive(Zorluk.Kilitli(Zorluk.Seviye.Kabus));
        if (onerilenCipi != null)
        {
            int o = (int)Zorluk.Onerilen;
            onerilenCipi.SetParent(zorlukKokleri[o], false);
            onerilenCipi.anchorMin = onerilenCipi.anchorMax = new Vector2(0.5f, 1f);
            onerilenCipi.anchoredPosition = new Vector2(52f, 2f);
            onerilenCipi.SetAsLastSibling();
            onerilenCipi.GetComponent<Image>().color = Zorluk.Al((Zorluk.Seviye)o).renk;
        }
        if (haritaAksan != null) haritaAksan.color = renk;

        // ölçümler
        Zorluk.Olcum m = Zorluk.Olc(simdiki);
        int[] degerler = { m.suru, m.guc, m.boss, m.kaynak, m.yanki, m.mola };
        for (int i = 0; i < 6; i++)
        {
            Color c = i < 3 ? renk : Mavi;
            for (int k = 0; k < 5; k++)
            {
                bool dolu = k < degerler[i];
                dilimler[i][k].color = dolu ? c : new Color(c.r, c.g, c.b, 0.14f);
            }
            olcumAdlari[i].text = i == 4 && simdiki.yankiKapali ? Dil.T("YANKI  <color=#FF5A4A>KAPALI</color>") : Dil.T(OlcumAdlari[i]);
        }

        // ek kural çipleri
        if (kuralCipleri != null)
            for (int i = 0; i < kuralCipleri.Length; i++)
            {
                bool acik = Zorluk.KuralAcik(Zorluk.Kurallar[i].kural);
                kuralCipleri[i].vurgulu = acik ? renk : Amber;
                kuralCipleri[i].Secili = acik;
                kuralIsiklari[i].color = acik ? renk : new Color(1f, 1f, 1f, 0.18f);
                kuralYazilari[i].color = acik ? MetinRengi : SolukRenk;
            }
        AciklamaGoster();
    }

    // açıklama satırı: çip ipucu > kilit uyarısı > seviyenin açıklaması (+ özel kural, + açık ek kurallar)
    void AciklamaGoster()
    {
        if (zorlukAciklama == null) return;
        if (ipucuMetni != null) { zorlukAciklama.text = ipucuMetni; return; }
        if (uyariBitis > Time.unscaledTime && uyariMetni != null) { zorlukAciklama.text = uyariMetni; return; }
        Zorluk.Ayar a = Zorluk.Simdiki;
        string renk = ColorUtility.ToHtmlStringRGB(a.renk);
        string m = Dil.T(a.aciklama);
        if (!string.IsNullOrEmpty(a.ozelKural)) m += "  <color=#" + renk + ">" + Dil.T(a.ozelKural) + "</color>";
        int sayi = 0;
        foreach (var kb in Zorluk.Kurallar) if (Zorluk.KuralAcik(kb.kural)) sayi++;
        if (sayi > 0) m += Dil.F("\n<color=#EAF0F5>{0} ek kural açık</color>  ·  zaferde nişan kazandırır, rekorlar yine sayılır", sayi);
        zorlukAciklama.text = m;
    }

    static TextMeshProUGUI MenuYazisi(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk, Vector2 konum, Vector2 alan, TextAlignmentOptions hiza)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    static Image Resim(Transform ust, string ad, Sprite s, Color renk, Vector2 capa, Vector2 konum, Vector2 boyut)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    const string Soluk = "<color=#8E9BA9>", Parlak = "<color=#EAF0F5><b>", Kapat = "</b></color>";

    // bütün oyunların toplamı; hiç oynanmadıysa boş
    static string ToplamSatiri()
    {
        int oldurme = Rekorlar.ToplamOldurme, zafer = Rekorlar.ToplamZafer;
        if (oldurme <= 0 && zafer <= 0) return "";
        // anahtar = Soluk / Parlak / Kapat açılmış hali
        return Dil.F("<color=#8E9BA9>İNDİRİLEN ZOMBİ</color>  <color=#EAF0F5><b>{0}</b></color>        <color=#8E9BA9>ZAFER</color>  <color=#EAF0F5><b>{1}</b></color>",
                     Rekorlar.Sayi(oldurme), zafer)
             + (Rekorlar.NisanSayisi > 0 ? Dil.F("        <color=#8E9BA9>NİŞAN</color>  <color=#EAF0F5><b>{0}</b></color>", Rekorlar.NisanSayisi) : "");
    }

    // kart adı -> sahne (kartlar menü kurulumunda: Oyun > Menu ve Savunma > Hepsini kur)
    static readonly (string kart, string sahne)[] Kartlar = { ("Kart_Karantina", "KarantinaSokagi"), ("Kart_Sehir", "SampleScene") };

    // harita kartlarının resmine o haritanın seçili zorluktaki rekoru: temizlendiyse en iyi süre, değilse en ileri dalga; üstünde madalya şeridi
    void HaritaRozetleri()
    {
        if (haritaPanel == null) return;
        foreach (var (kartAdi, sahne) in Kartlar)
        {
            Transform kart = haritaPanel.transform.Find(kartAdi);
            RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
            string metin = RozetMetni(sahne);
            if (resim == null) continue;
            MadalyaSeridi(resim, kart, sahne);
            BolumCipiYeri(resim, metin != null);
            Transform eski = resim.Find("Rekor");
            if (eski != null)
            {
                // zorluk değişince
                eski.gameObject.SetActive(metin != null);
                var eskiYazi = eski.GetComponentInChildren<TextMeshProUGUI>(true);
                if (metin != null && eskiYazi != null) { eskiYazi.text = metin; RozetSigdir(eskiYazi, resim); }
                continue;
            }
            if (metin == null) continue;

            var rozet = new GameObject("Rekor", typeof(RectTransform)).GetComponent<RectTransform>();
            rozet.SetParent(resim, false);
            rozet.anchorMin = rozet.anchorMax = rozet.pivot = Vector2.zero;
            rozet.anchoredPosition = new Vector2(14f, 14f);
            var zemin = rozet.gameObject.AddComponent<Image>();
            if (kart.TryGetComponent(out Image kartZemini) && kartZemini.sprite != null)
            {
                zemin.sprite = kartZemini.sprite;
                zemin.type = Image.Type.Sliced;
                // kartın köşe yuvarlağı rozete büyük: yarısı
                zemin.pixelsPerUnitMultiplier = 2f;
            }
            zemin.color = new Color(0.02f, 0.03f, 0.04f, 0.85f);
            zemin.raycastTarget = false;
            var dizi = rozet.gameObject.AddComponent<HorizontalLayoutGroup>();
            dizi.padding = new RectOffset(16, 16, 7, 7);
            dizi.childControlWidth = dizi.childControlHeight = true;
            dizi.childForceExpandWidth = dizi.childForceExpandHeight = false;
            var sigdir = rozet.gameObject.AddComponent<ContentSizeFitter>();
            sigdir.horizontalFit = sigdir.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var yazi = new GameObject("Yazi", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            yazi.transform.SetParent(rozet, false);
            Transform isim = kart.Find("Isim");
            if (isim != null && isim.TryGetComponent(out TextMeshProUGUI isimYazi)) yazi.font = isimYazi.font;
            yazi.fontSize = 18f;
            yazi.characterSpacing = 4f;
            yazi.color = Color.white;
            yazi.enableWordWrapping = false;
            yazi.raycastTarget = false;
            yazi.text = metin;
            RozetSigdir(yazi, resim);
        }
    }

    // rekor rozeti resmin genişliğini aşmasın (uzun süre, İngilizce): sığmazsa küçülür
    static void RozetSigdir(TextMeshProUGUI yazi, RectTransform resim)
    {
        yazi.fontSize = 18f;
        float sinir = resim.rect.width - 28f - 32f, w = yazi.GetPreferredValues(yazi.text).x;
        if (sinir > 50f && w > sinir) yazi.fontSize = Mathf.Max(12f, 18f * sinir / w);
    }

    // rekor rozeti varken BÖLÜM çipi sağ altta onun üstüne biniyordu ("YILDIZ 8 / 10"): rozet satırının üstüne, madalyalarla aynı hizaya çıkar
    static void BolumCipiYeri(RectTransform resim, bool rozetVar)
    {
        var cip = resim != null ? resim.Find("Bolum") as RectTransform : null;
        if (cip != null) cip.anchoredPosition = new Vector2(-12f, rozetVar ? 56f : 12f);
    }

    // resmin sol altında, rekor rozetinin üstünde: dört madalya yuvası (temizlenen zorluklar dolu, seçili olan büyük)
    void MadalyaSeridi(RectTransform resim, Transform kart, string sahne)
    {
        Transform serit = resim.Find("Madalyalar");
        if (serit == null)
        {
            var s = new GameObject("Madalyalar", typeof(RectTransform)).GetComponent<RectTransform>();
            s.SetParent(resim, false);
            s.anchorMin = s.anchorMax = s.pivot = Vector2.zero;
            s.anchoredPosition = new Vector2(20f, 60f);
            s.sizeDelta = new Vector2(100f, 18f);
            for (int i = 0; i < Zorluk.Sayi; i++)
            {
                var halka = Resim(s, "Yuva_" + i, Daire(32, 3f), Color.white, Vector2.zero, new Vector2(i * 24f, 0f), new Vector2(16f, 16f));
                halka.rectTransform.pivot = Vector2.zero;
                Resim(halka.rectTransform, "Ic", Daire(32, 0f), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f));
            }
            serit = s;
        }
        int secili = (int)Zorluk.Secili;
        for (int i = 0; i < Zorluk.Sayi; i++)
        {
            Transform yuva = serit.Find("Yuva_" + i);
            if (yuva == null) continue;
            bool var = Rekorlar.Zafer(sahne, (Zorluk.Seviye)i) > 0;
            Color c = Rekorlar.Madalya((Zorluk.Seviye)i);
            yuva.GetComponent<Image>().color = var ? c : new Color(1f, 1f, 1f, 0.22f);
            var ic = yuva.Find("Ic").GetComponent<Image>();
            ic.color = var ? Color.Lerp(c, Color.white, 0.35f) : new Color(1f, 1f, 1f, 0f);
            yuva.localScale = Vector3.one * (i == secili ? 1.25f : 1f);
        }
    }

    // bölüm 2 (Şehir) Karantina temizlenince açılır (14.11 sabah)
    static bool SehirAcik => Rekorlar.Temizlendi("KarantinaSokagi");
    RectTransform kilit;
    float kilitSarsinti = -1f;
    bool kartlarKuruldu;

    // kartlar canlı güvenlik kamerası gibi oynar, açıklamalar gerilimli; BÖLÜM çipleri, Şehir kilidi / YENİ rozeti
    void HaritaKartlari()
    {
        if (haritaPanel == null) return;
        Transform karantina = haritaPanel.transform.Find("Kart_Karantina"), sehir = haritaPanel.transform.Find("Kart_Sehir");
        bool acik = SehirAcik;
        KartAciklamasi(karantina, Dil.T("Sürü kuzeyden barikata dayandı.\nKontrol noktasındaki iki jeneratörü koru."));
        KartAciklamasi(sehir, acik ? Dil.T("Yağmur hiç dinmedi, ışıklar birer birer sönüyor.\nİki trafoyu koru. Altı dalga, üçüncüsünde şebeke çöker.")
                                   : Dil.T("Kilitli. Karantina Sokağı'nı temizleyince açılır."));
        if (!kartlarKuruldu)
        {
            kartlarKuruldu = true;
            // başlık: harita değil bölüm seçiliyor; şehir zaten açıksa "yeni bölüm" duyurusu yapılmaz
            Transform baslik = haritaPanel.transform.Find("Baslik");
            if (baslik != null && baslik.TryGetComponent(out TextMeshProUGUI baslikYazi)) baslikYazi.text = Dil.T("BÖLÜM SEÇ");
            if (acik) PlayerPrefs.SetInt("Bolum2Duyuruldu", 1);
            // 03.12: bölüm 3 (karlı harita) yakında: Şehir kartının temiz kopyası, atmosferden önce
            Transform kis = YakindaKartiKur(karantina, sehir);
            HaritaKartiAtmosfer.Kur(karantina, HaritaKartiAtmosfer.Tur.Karantina, Dil.T("KAM 02 · KONTROL NOKTASI"), 0.6f);
            HaritaKartiAtmosfer.Kur(sehir, HaritaKartiAtmosfer.Tur.Sehir, Dil.T("KAM 07 · ŞEHİR MERKEZİ"), 20.4f);
            BolumCipi(karantina, Dil.T("BÖLÜM 1"));
            BolumCipi(sehir, Dil.T("BÖLÜM 2"));
            if (kis != null)
            {
                HaritaKartiAtmosfer.Kur(kis, HaritaKartiAtmosfer.Tur.Kis, Dil.T("KAM 09 · KUZEY HATTI"), 23.7f);
                BolumCipi(kis, Dil.T("BÖLÜM 3"));
                YakindaDamgasi(kis);
            }
            // kilitli karta tıklanınca onay sesi çalmasın (hata sesini KilitUyari çalıyor)
            if (sehir != null && sehir.TryGetComponent(out MenuDugmeSesi sehirSesi)) sehirSesi.kilitli = () => !SehirAcik;
        }
        if (kilit != null) { UiYardim.Yok(kilit.gameObject); kilit = null; }
        Transform eskiYeni = sehir != null ? sehir.Find("Yeni") : null;
        if (eskiYeni != null) UiYardim.Yok(eskiYeni.gameObject);
        if (!acik) KilitKur(sehir);
        else if (PlayerPrefs.GetInt("SehirKartiGoruldu", 0) == 0) YeniRozeti(sehir);
    }

    // ------------------------------------------------------------------ 03.12 bölüm 3: karlı harita yakında
    // panel genişler (1240 -> 1500), üç kart %84 boyda yan yana; üçüncüsü Şehir kart nesnesinin kopyası (resmi ayrı: hiçbir haritaya
    // benzemeyen karlı tanıtım karesi, Resources/Kis/harita_kis), YAKINDA damgası,
    // tıklanınca oyun açılmaz, hata sesi + damga sarsılır + alt satırda "güncellemeyle gelecek". Sahne değişmedi
    const float UcKartOlcek = 0.84f, UcKartAra = 488f, UcPanelEn = 1500f;
    RectTransform yakindaDamga;
    float yakindaSarsinti = -1f;

    Transform YakindaKartiKur(Transform karantina, Transform sehir)
    {
        if (sehir == null || karantina == null) return null;
        Transform p = haritaPanel.transform;
        if (p.Find("Kart_Kis") != null) return p.Find("Kart_Kis");
        var kart = Instantiate(sehir.gameObject, p).transform;
        kart.name = "Kart_Kis";
        kart.SetSiblingIndex(sehir.GetSiblingIndex() + 1);
        var resim = kart.Find("Resim") as RectTransform;
        // Şehir'in rekor rozeti / madalyaları kopyaya geçmesin
        if (resim != null)
            foreach (var ad in new[] { "Rekor", "Madalyalar" })
            {
                Transform c = resim.Find(ad);
                if (c != null) UiYardim.Yok(c.gameObject);
            }
        Sprite kare = Resources.Load<Sprite>("Kis/harita_kis");
        if (resim != null && kare != null && resim.TryGetComponent(out Image ri)) ri.sprite = kare;
        // 03.12: ad Şehir'e benzemesin (yeni, ayrı bir harita olacak)
        if (kart.Find("Isim") is Transform isim && isim.TryGetComponent(out TextMeshProUGUI iy)) iy.text = Dil.T("KUZEY HATTI");
        KartAciklamasi(kart, Dil.T("Kar hiç dinmedi, şebeke buz tuttu.\nYakında, bir sonraki güncellemeyle."));
        // oyuna girmez: yakında uyarısı
        if (kart.TryGetComponent(out Button b))
        {
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(YakindaUyari);
        }
        if (kart.TryGetComponent(out MenuDugmeSesi ses)) ses.kilitli = () => true;

        // üç kart yan yana: panel genişler, kartlar küçülür (dikey merkezleri aynı)
        var govde = p.Find("Govde") as RectTransform;
        if (govde != null)
        {
            float ek = UcPanelEn - govde.sizeDelta.x;
            govde.sizeDelta = new Vector2(UcPanelEn, govde.sizeDelta.y);
            if (govde.Find("AksanCizgi") is RectTransform aksan) aksan.sizeDelta += new Vector2(ek, 0f);
            if (p.Find("Ayirac") is RectTransform ayirac) ayirac.sizeDelta += new Vector2(ek, 0f);
            if (p.Find("Geri") is RectTransform geri) geri.anchoredPosition += new Vector2(ek * 0.5f, 0f);
        }
        Transform[] kartlar = { karantina, sehir, kart };
        for (int i = 0; i < kartlar.Length; i++)
        {
            var rt = (RectTransform)kartlar[i];
            rt.localScale = Vector3.one * UcKartOlcek;
            rt.anchoredPosition = new Vector2((i - 1) * UcKartAra, rt.anchoredPosition.y);
        }
        return kart;
    }

    // resmin üstünde eğik şablon damga: YAKINDA + güncellemeyle geliyor; arkada hafif karartma
    void YakindaDamgasi(Transform kart)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;
        Sprite cerceve = kart.Find("Cerceve")?.GetComponent<Image>()?.sprite;
        Sprite dolu = kart.TryGetComponent(out Image ki) ? ki.sprite : null;

        var ortu = Resim(resim, "YakindaOrtu", null, new Color(0f, 0f, 0f, 0.38f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Ger(ortu.rectTransform);
        ortu.transform.SetAsLastSibling();

        yakindaDamga = new GameObject("YakindaDamga", typeof(RectTransform)).GetComponent<RectTransform>();
        yakindaDamga.SetParent(resim, false);
        yakindaDamga.anchorMin = yakindaDamga.anchorMax = new Vector2(0.5f, 0.5f);
        yakindaDamga.sizeDelta = new Vector2(330f, 108f);
        yakindaDamga.anchoredPosition = new Vector2(0f, 4f);
        yakindaDamga.localEulerAngles = new Vector3(0f, 0f, 6f);
        yakindaDamga.SetAsLastSibling();
        var zemin = yakindaDamga.gameObject.AddComponent<Image>();
        if (dolu != null) { zemin.sprite = dolu; zemin.type = Image.Type.Sliced; zemin.pixelsPerUnitMultiplier = 2f; }
        zemin.color = new Color(0.04f, 0.05f, 0.06f, 0.82f);
        zemin.raycastTarget = false;
        var kenar = Resim(yakindaDamga, "Kenar", cerceve, Amber, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Ger(kenar.rectTransform);
        if (cerceve != null) { kenar.type = Image.Type.Sliced; kenar.pixelsPerUnitMultiplier = 1.2f; }
        var baslik = MenuYazisi(yakindaDamga, "Baslik", Dil.T("YAKINDA"), font, 46f, Amber, new Vector2(0f, 14f), new Vector2(320f, 56f), TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        baslik.characterSpacing = 16f;
        // İngilizcesi (COMING SOON) daha uzun: damgaya sığana dek küçülsün
        baslik.enableAutoSizing = true; baslik.fontSizeMin = 24f; baslik.fontSizeMax = 46f;
        var alt = MenuYazisi(yakindaDamga, "Alt", Dil.T("GÜNCELLEMEYLE GELİYOR"), font, 15f, new Color32(0xEA, 0xF0, 0xF5, 0xD8), new Vector2(0f, -30f), new Vector2(320f, 22f), TextAlignmentOptions.Center);
        alt.characterSpacing = 6f;
        alt.enableAutoSizing = true; alt.fontSizeMin = 10f; alt.fontSizeMax = 15f;
    }

    // yakında kartına tıklanınca: hata sesi, damga sarsılır, zorluk açıklamasının yerinde kısa not
    void YakindaUyari()
    {
        HataSesi();
        yakindaSarsinti = Time.unscaledTime;
        uyariMetni = Dil.T("<color=#FFAF1F>BÖLÜM 3 · KUZEY HATTI YAKINDA</color>  ·  bir sonraki güncellemeyle eklenecek");
        uyariBitis = Time.unscaledTime + 3f;
        AciklamaGoster();
    }

    // resmin sol üstünde küçük kehribar çip
    static void BolumCipi(Transform kart, string metin)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite s = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;
        // sağ altta (sol üstte kamera etiketi, sol altta rekor rozeti var)
        var cip = Cip(resim, "Bolum", metin, s, font, Amber, new Color(0.1f, 0.07f, 0.02f), new Vector2(1f, 0f), new Vector2(-12f, 12f));
        cip.SetAsLastSibling();
        var rozet = resim.Find("Rekor");
        BolumCipiYeri(resim, rozet != null && rozet.gameObject.activeSelf);
    }

    static void YeniRozeti(Transform kart)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite s = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;
        // kamera saatinin altında
        var cip = Cip(resim, "Yeni", Dil.T("YENİ"), s, font, new Color32(0x7F, 0xD9, 0x9A, 0xFF), new Color(0.03f, 0.1f, 0.05f), new Vector2(1f, 1f), new Vector2(-12f, -44f));
        cip.SetParent(kart, true);
        cip.SetAsLastSibling();
    }

    static RectTransform Cip(RectTransform ust, string ad, string metin, Sprite s, TMP_FontAsset font, Color zemin, Color yaziRengi, Vector2 kose, Vector2 ofset)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = kose;
        rt.anchoredPosition = ofset;
        rt.sizeDelta = new Vector2(16f + metin.Length * 11f, 28f);
        var im = rt.gameObject.AddComponent<Image>();
        if (s != null) { im.sprite = s; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.5f; }
        im.color = zemin;
        im.raycastTarget = false;
        var y = MenuYazisi(rt, "Yazi", metin, font, 14f, yaziRengi, Vector2.zero, rt.sizeDelta, TextAlignmentOptions.Center);
        y.fontStyle = FontStyles.Bold;
        y.characterSpacing = 5f;
        return rt;
    }

    // kilit: resmin üstünde karartma, asma kilit (gövde + kelepçe), KİLİTLİ ve açılma şartı
    void KilitKur(Transform kart)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite dolu = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        Sprite cerceve = kart.Find("Cerceve")?.GetComponent<Image>()?.sprite;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;

        kilit = new GameObject("Kilit", typeof(RectTransform)).GetComponent<RectTransform>();
        kilit.SetParent(resim, false);
        kilit.anchorMin = Vector2.zero; kilit.anchorMax = Vector2.one; kilit.offsetMin = kilit.offsetMax = Vector2.zero;
        kilit.SetAsLastSibling();
        var veil = kilit.gameObject.AddComponent<Image>();
        veil.color = new Color(0f, 0f, 0f, 0.74f);
        veil.raycastTarget = false;

        // kelepçe (çerçeve sprite'ı) ve gövde (dolu sprite)
        var kelepce = new GameObject("Kelepce", typeof(RectTransform)).GetComponent<RectTransform>();
        kelepce.SetParent(kilit, false);
        kelepce.anchorMin = kelepce.anchorMax = new Vector2(0.5f, 0.5f);
        kelepce.anchoredPosition = new Vector2(0f, 52f);
        kelepce.sizeDelta = new Vector2(34f, 38f);
        var ki2 = kelepce.gameObject.AddComponent<Image>();
        if (cerceve != null) { ki2.sprite = cerceve; ki2.type = Image.Type.Sliced; ki2.pixelsPerUnitMultiplier = 1.2f; }
        ki2.color = Amber; ki2.raycastTarget = false;
        var govde = new GameObject("Govde", typeof(RectTransform)).GetComponent<RectTransform>();
        govde.SetParent(kilit, false);
        govde.anchorMin = govde.anchorMax = new Vector2(0.5f, 0.5f);
        govde.anchoredPosition = new Vector2(0f, 24f);
        govde.sizeDelta = new Vector2(50f, 40f);
        var gi = govde.gameObject.AddComponent<Image>();
        if (dolu != null) { gi.sprite = dolu; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 2.5f; }
        gi.color = Amber; gi.raycastTarget = false;
        var delik = new GameObject("Delik", typeof(RectTransform)).GetComponent<RectTransform>();
        delik.SetParent(govde, false);
        delik.anchorMin = delik.anchorMax = new Vector2(0.5f, 0.5f);
        delik.anchoredPosition = new Vector2(0f, -2f);
        delik.sizeDelta = new Vector2(8f, 14f);
        var di = delik.gameObject.AddComponent<Image>();
        di.color = new Color(0.1f, 0.07f, 0.02f); di.raycastTarget = false;

        var baslik = MenuYazisi(kilit, "Baslik", Dil.T("KİLİTLİ"), font, 28f, Color.white, new Vector2(0f, -22f), new Vector2(400f, 36f), TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        baslik.characterSpacing = 12f;
        var sart = MenuYazisi(kilit, "Sart", Dil.T("Karantina Sokağı'nı temizle"), font, 16f, new Color32(0xEA, 0xF0, 0xF5, 0xC8), new Vector2(0f, -54f), new Vector2(460f, 24f), TextAlignmentOptions.Center);
        sart.characterSpacing = 3f;
    }

    // kilitli karta tıklanınca: hata sesi, kilit sarsılır
    void KilitUyari()
    {
        HataSesi();
        kilitSarsinti = Time.unscaledTime;
    }

    // menü sahnesinde AudioManager yok, hata sesi hiç çalmıyordu: kütüphanedeki "alınamadı" sesi
    static void HataSesi()
    {
        // 23.11: tek kaynak kütüphanedeki boş tetik tıkı (AudioManager da onu çalıyor)
        var k = SesKutuphanesi.Al();
        if (k != null && k.hataSesi != null) { SesCalar.Arayuz(k.hataSesi, 0.6f); return; }
        if (AudioManager.Ana != null) { AudioManager.Ana.ErrorSound(); return; }
        if (k != null) SesCalar.Arayuz(k.kutuDolu, 0.6f);
    }

    static void KartAciklamasi(Transform kart, string metin)
    {
        Transform t = kart != null ? kart.Find("Aciklama") : null;
        if (t == null || !t.TryGetComponent(out TextMeshProUGUI yazi)) return;
        yazi.text = metin;
        // İngilizcesi dört satıra kayıp kartın alt kenarına dayanıyordu: alanına sığmazsa biraz küçülür
        if (!yazi.enableAutoSizing) { yazi.fontSizeMax = yazi.fontSize; yazi.fontSizeMin = yazi.fontSize * 0.78f; yazi.enableAutoSizing = true; }
    }

    static string RozetMetni(string sahne)
    {
        // 24.11 akşam: dalga yıldızları (hedefler) her haritada "★ 7/10"; hiç oynanmadıysa rozet yok
        int yt = Rekorlar.YildizToplam(sahne), ya = Rekorlar.YildizAzami(sahne);
        // anahtarlar Soluk / Parlak / Kapat açılmış hali; {0} yıldızın açılış etiketi (hepsi toplandıysa kehribar)
        string yildiz = ya > 0 ? Dil.F("     <color=#8E9BA9>YILDIZ</color>  {0}{1} / {2}</b></color>", yt >= ya ? "<color=#FFAF1F><b>" : Parlak, yt, ya) : "";
        if (Rekorlar.Zafer(sahne) > 0)
        {
            int sn = Rekorlar.Sure(sahne);
            string renk = ColorUtility.ToHtmlStringRGB(Zorluk.Simdiki.renk);
            return Dil.F("<color=#{0}><b>TEMİZLENDİ</b></color>", renk)
                 + (sn > 0 ? Dil.F("     <color=#8E9BA9>EN İYİ SÜRE</color>  <color=#EAF0F5><b>{0}</b></color>", Rekorlar.SureYazisi(sn)) : "") + yildiz;
        }
        int dalga = Rekorlar.Dalga(sahne);
        return dalga > 0 ? Dil.F("<color=#8E9BA9>REKOR</color>  <color=#EAF0F5><b>{0}. DALGA</b></color>", dalga) + yildiz : (yt > 0 ? yildiz.TrimStart() : null);
    }

    // ------------------------------------------------------------------ sicil: harita × zorluk rekorları, toplamlar, rütbe, nişanlar
    TextMeshProUGUI[,] sicilAna, sicilAlt;
    Image[,] sicilMadalya, sicilMadalyaIc;
    TextMeshProUGUI[] sicilToplam = new TextMeshProUGUI[4];
    TextMeshProUGUI sicilRutbe, sicilRutbeIlerleme;
    Image sicilRutbeDolgu;
    RutbeRozeti sicilRozet;
    // basamak merdiveni: her rütbenin rozeti + adı + eşiği; aralarında ilerleme çizgisi (25.11 akşam)
    RutbeRozeti[] basamakRozetleri;
    TextMeshProUGUI[] basamakAdlari, basamakEsikleri;
    Image[] basamakCizgileri;
    Image basamakIsareti;
    Image[] nisanElmaslari;
    TextMeshProUGUI[] nisanAdlari, nisanAltlari;
    Image[] nisanZeminleri;

    void SicilPaneliKur()
    {
        if (haritaPanel == null || haritaPanel.transform.Find("Geri") == null) return;
        var kopya = Instantiate(haritaPanel, haritaPanel.transform.parent);
        kopya.name = "SicilPanel";
        kopya.transform.SetSiblingIndex(haritaPanel.transform.GetSiblingIndex() + 1);
        sicilPanel = kopya;
        Transform p = kopya.transform;
        foreach (var (kartAdi, _) in Kartlar) { Transform k = p.Find(kartAdi); if (k != null) UiYardim.Yok(k.gameObject); }
        var govde = p.Find("Govde") as RectTransform;
        var baslik = p.Find("Baslik") as RectTransform;
        var ayirac = p.Find("Ayirac") as RectTransform;
        var geri = p.Find("Geri") as RectTransform;
        if (govde == null || baslik == null || geri == null) return;
        const float boy = 700f;
        float fark = (boy - govde.sizeDelta.y) * 0.5f;
        govde.sizeDelta = new Vector2(govde.sizeDelta.x, boy);
        baslik.anchoredPosition += new Vector2(0f, fark);
        // ayırıcı çizgi başlıkların (HARİTA REKORLARI / TOPLAM) üstünden geçiyordu: biraz yukarı
        if (ayirac != null) ayirac.anchoredPosition += new Vector2(0f, fark + 17f);
        Transform aksan = govde.Find("AksanCizgi");
        if (aksan is RectTransform art) art.anchoredPosition += new Vector2(0f, fark);
        if (baslik.TryGetComponent(out TextMeshProUGUI baslikYazi)) baslikYazi.text = Dil.T("SİCİL");
        geri.anchoredPosition = new Vector2(0f, -288f);
        var gb = geri.GetComponent<Button>();
        gb.onClick = new Button.ButtonClickedEvent();
        gb.onClick.AddListener(Geri);
        TMP_FontAsset font = geri.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        int sira = geri.GetSiblingIndex();

        var kok = new GameObject("Icerik", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(sira);
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.sizeDelta = Vector2.zero;

        // sol: harita × zorluk tablosu
        Baslik(kok, "HARİTA REKORLARI", font, new Vector2(-560f, 236f));
        int seviyeSayisi = Zorluk.Sayi;
        sicilAna = new TextMeshProUGUI[Kartlar.Length, seviyeSayisi];
        sicilAlt = new TextMeshProUGUI[Kartlar.Length, seviyeSayisi];
        sicilMadalya = new Image[Kartlar.Length, seviyeSayisi];
        sicilMadalyaIc = new Image[Kartlar.Length, seviyeSayisi];
        float sutun0 = -330f, sutunAdim = 108f;
        for (int z = 0; z < seviyeSayisi; z++)
        {
            var b = MenuYazisi(kok, "Sutun_" + z, Dil.T(Zorluk.Al((Zorluk.Seviye)z).ad), font, 14f, Zorluk.Al((Zorluk.Seviye)z).renk, new Vector2(sutun0 + z * sutunAdim + 12f, 196f), new Vector2(100f, 20f), TextAlignmentOptions.MidlineLeft);
            b.characterSpacing = 4f;
            b.fontStyle = FontStyles.Bold;
        }
        for (int h = 0; h < Kartlar.Length; h++)
        {
            float y = 140f - h * 92f;
            var ad = MenuYazisi(kok, "Harita_" + h, HaritaAdi(Kartlar[h].sahne), font, 17f, MetinRengi, new Vector2(-560f, y), new Vector2(200f, 44f), TextAlignmentOptions.MidlineLeft);
            ad.rectTransform.pivot = new Vector2(0f, 0.5f);
            ad.characterSpacing = 3f;
            ad.enableWordWrapping = true;
            Resim(kok, "Cizgi_" + h, null, new Color(1f, 1f, 1f, 0.08f), new Vector2(0.5f, 0.5f), new Vector2(-250f, y - 44f), new Vector2(620f, 1f));
            for (int z = 0; z < seviyeSayisi; z++)
            {
                float x = sutun0 + z * sutunAdim;
                var halka = Resim(kok, "Madalya_" + h + "_" + z, Daire(48, 4f), Color.white, new Vector2(0.5f, 0.5f), new Vector2(x, y + 2f), new Vector2(26f, 26f));
                sicilMadalya[h, z] = halka;
                sicilMadalyaIc[h, z] = Resim(halka.rectTransform, "Ic", Daire(48, 0f), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
                // kutu yandaki halkaya girmesin (sütun aralığı 108): "4. DALGA" gibi uzun değerler kutuya sığana dek küçülür
                var ana = MenuYazisi(kok, "Deger_" + h + "_" + z, "", font, 17f, MetinRengi, new Vector2(x + 20f, y + 11f), new Vector2(68f, 22f), TextAlignmentOptions.MidlineLeft);
                ana.rectTransform.pivot = new Vector2(0f, 0.5f);
                ana.fontStyle = FontStyles.Bold;
                ana.enableAutoSizing = true; ana.fontSizeMin = 11f; ana.fontSizeMax = 17f;
                sicilAna[h, z] = ana;
                var alt = MenuYazisi(kok, "Alt_" + h + "_" + z, "", font, 10f, SolukRenk, new Vector2(x + 20f, y - 9f), new Vector2(68f, 16f), TextAlignmentOptions.MidlineLeft);
                alt.rectTransform.pivot = new Vector2(0f, 0.5f);
                alt.characterSpacing = 1f;
                alt.enableAutoSizing = true; alt.fontSizeMin = 8f; alt.fontSizeMax = 10f;
                sicilAlt[h, z] = alt;
            }
        }

        // sol alt: nişanlar
        Baslik(kok, "NİŞANLAR", font, new Vector2(-560f, -60f));
        var not = MenuYazisi(kok, "NisanNot", Dil.T("ek kural açıkken kazanılan zafer"), font, 12f, SolukRenk, new Vector2(-400f, -60f), new Vector2(400f, 18f), TextAlignmentOptions.MidlineLeft);
        not.rectTransform.pivot = new Vector2(0f, 0.5f);
        int ns = Zorluk.Kurallar.Length;
        nisanElmaslari = new Image[ns]; nisanAdlari = new TextMeshProUGUI[ns]; nisanAltlari = new TextMeshProUGUI[ns]; nisanZeminleri = new Image[ns];
        Sprite kutu = geri.GetComponent<Image>()?.sprite;
        for (int i = 0; i < ns; i++)
        {
            float x = -560f + i * 158f;
            var zemin = Resim(kok, "Nisan_" + i, kutu, new Color(1f, 1f, 1f, 0.05f), new Vector2(0.5f, 0.5f), new Vector2(x, -118f), new Vector2(148f, 66f));
            zemin.rectTransform.pivot = new Vector2(0f, 0.5f);
            if (kutu != null) { zemin.type = Image.Type.Sliced; zemin.pixelsPerUnitMultiplier = 1.5f; }
            nisanZeminleri[i] = zemin;
            var elmas = Resim(zemin.rectTransform, "Elmas", Beyaz(), Amber, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(16f, 16f));
            elmas.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            nisanElmaslari[i] = elmas;
            var ad = MenuYazisi(zemin.rectTransform, "Ad", Dil.T(Zorluk.Kurallar[i].nisan), font, 12f, MetinRengi, new Vector2(38f, 10f), new Vector2(100f, 18f), TextAlignmentOptions.MidlineLeft);
            ad.rectTransform.anchorMin = ad.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ad.rectTransform.pivot = new Vector2(0f, 0.5f);
            ad.fontStyle = FontStyles.Bold;
            ad.enableAutoSizing = true; ad.fontSizeMin = 9f; ad.fontSizeMax = 12f;
            nisanAdlari[i] = ad;
            // "CAM JENERATÖR ile zafer" / "GLASS GENERATOR win" kartın kenarına dayanıyordu: sağda pay, sığmazsa iki satır
            var alt = MenuYazisi(zemin.rectTransform, "Alt", Dil.F("{0} ile zafer", Dil.T(Zorluk.Kurallar[i].ad)), font, 10f, SolukRenk, new Vector2(38f, -14f), new Vector2(100f, 26f), TextAlignmentOptions.MidlineLeft);
            alt.rectTransform.anchorMin = alt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            alt.rectTransform.pivot = new Vector2(0f, 0.5f);
            alt.enableWordWrapping = true; alt.lineSpacing = -12f;
            alt.enableAutoSizing = true; alt.fontSizeMin = 8f; alt.fontSizeMax = 10f;
            nisanAltlari[i] = alt;
        }

        // sağ: toplamlar
        Baslik(kok, "TOPLAM", font, new Vector2(150f, 236f));
        string[] etiketler = { "İNDİRİLEN ZOMBİ", "ZAFER", "TOPLAM SÜRE", "EN UZUN SERİ" };
        for (int i = 0; i < etiketler.Length; i++)
        {
            float y = 196f - i * 34f;
            var e = MenuYazisi(kok, "ToplamAd_" + i, Dil.T(etiketler[i]), font, 15f, SolukRenk, new Vector2(150f, y), new Vector2(250f, 24f), TextAlignmentOptions.MidlineLeft);
            e.rectTransform.pivot = new Vector2(0f, 0.5f);
            e.characterSpacing = 3f;
            var v = MenuYazisi(kok, "Toplam_" + i, "", font, 19f, MetinRengi, new Vector2(560f, y), new Vector2(220f, 26f), TextAlignmentOptions.MidlineRight);
            v.rectTransform.pivot = new Vector2(1f, 0.5f);
            v.fontStyle = FontStyles.Bold;
            sicilToplam[i] = v;
            Resim(kok, "ToplamCizgi_" + i, null, new Color(1f, 1f, 1f, 0.07f), new Vector2(0.5f, 0.5f), new Vector2(355f, y - 17f), new Vector2(410f, 1f));
        }

        // sağ alt: rütbe (büyük rozet, ad, tecrübe çubuğu, basamak merdiveni)
        Baslik(kok, "RÜTBE", font, new Vector2(150f, 30f));
        // 25.11 akşam: rozet büyüdü, ad / tecrübe / çubuk rozetin sağında tek blok
        sicilRozet = RutbeRozeti.Kur(kok, 0, 80f, new Vector2(186f, -35f));
        sicilRutbe = MenuYazisi(kok, "RutbeAd", "", font, 26f, MetinRengi, new Vector2(236f, -20f), new Vector2(324f, 34f), TextAlignmentOptions.MidlineLeft);
        sicilRutbe.rectTransform.pivot = new Vector2(0f, 0.5f);
        sicilRutbe.fontStyle = FontStyles.Bold;
        sicilRutbe.characterSpacing = 4f;
        sicilRutbe.enableAutoSizing = true; sicilRutbe.fontSizeMin = 18f; sicilRutbe.fontSizeMax = 26f;
        sicilRutbeIlerleme = MenuYazisi(kok, "RutbeIlerleme", "", font, 12f, SolukRenk, new Vector2(236f, -47f), new Vector2(324f, 18f), TextAlignmentOptions.MidlineLeft);
        sicilRutbeIlerleme.rectTransform.pivot = new Vector2(0f, 0.5f);
        sicilRutbeIlerleme.characterSpacing = 2f;
        sicilRutbeIlerleme.enableAutoSizing = true; sicilRutbeIlerleme.fontSizeMin = 9f; sicilRutbeIlerleme.fontSizeMax = 12f;
        var rz = Resim(kok, "RutbeZemin", null, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0.5f), new Vector2(236f, -64f), new Vector2(324f, 4f));
        rz.rectTransform.pivot = new Vector2(0f, 0.5f);
        sicilRutbeDolgu = Resim(rz.rectTransform, "Dolgu", null, Amber, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 4f));
        sicilRutbeDolgu.rectTransform.pivot = new Vector2(0f, 0.5f);
        // merdiven: iki sıra dört basamak; aynı sıradaki rozetleri çizgi bağlar (geçilen kısım kademe renginde),
        // kazanılmamışlar koyu silüet + eşik, şimdiki basamağın altında ŞİMDİ
        int bs = Rutbe.Basamaklar.Length;
        basamakRozetleri = new RutbeRozeti[bs];
        basamakAdlari = new TextMeshProUGUI[bs];
        basamakEsikleri = new TextMeshProUGUI[bs];
        basamakCizgileri = new Image[bs];
        for (int i = 0; i < bs; i++)
        {
            float x = 201f + (i % 4) * 102f, y = -114f - (i / 4) * 66f;
            if (i % 4 != 0)
                basamakCizgileri[i] = Resim(kok, "BasamakCizgi_" + i, null, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0.5f), new Vector2(x - 51f, y), new Vector2(56f, 2f));
            basamakRozetleri[i] = RutbeRozeti.Kur(kok, i, 38f, new Vector2(x, y));
            // şimdiki basamak kalın yazılınca EN "EXECUTIONER HUNTER" 100'lük kutuya 8'de de sığmıyordu: kutu komşu adlara değmeden 114
            var ad = MenuYazisi(kok, "BasamakAd_" + i, Rutbe.Ad(i), font, 11f, SolukRenk, new Vector2(x, y - 28f), new Vector2(114f, 15f), TextAlignmentOptions.Center);
            ad.characterSpacing = 1f;
            ad.enableAutoSizing = true; ad.fontSizeMin = 8f; ad.fontSizeMax = 11f;
            basamakAdlari[i] = ad;
            var esik = MenuYazisi(kok, "BasamakEsik_" + i, "", font, 9f, SolukRenk, new Vector2(x, y - 40f), new Vector2(100f, 12f), TextAlignmentOptions.Center);
            esik.characterSpacing = 2f;
            basamakEsikleri[i] = esik;
        }
        var hesap = MenuYazisi(kok, "RutbeHesap", Dil.T("TECRÜBE   zombi başına 1  ·  zafer KOLAY 100 · ORTA 250 · ZOR 500 · KÂBUS 900"), font, 11f,
                               new Color(0.56f, 0.61f, 0.66f, 0.8f), new Vector2(150f, -244f), new Vector2(410f, 16f), TextAlignmentOptions.MidlineLeft);
        hesap.rectTransform.pivot = new Vector2(0f, 0.5f);
        hesap.enableAutoSizing = true; hesap.fontSizeMin = 8f; hesap.fontSizeMax = 11f;

        kopya.SetActive(false);
    }

    // metin Türkçe gelir (nesne adı Türkçe kalsın), ekrana seçili dilde yazılır
    static void Baslik(Transform ust, string metin, TMP_FontAsset font, Vector2 konum)
    {
        var b = MenuYazisi(ust, "Baslik_" + metin, Dil.T(metin), font, 18f, Amber, konum, new Vector2(400f, 26f), TextAlignmentOptions.MidlineLeft);
        b.rectTransform.pivot = new Vector2(0f, 0.5f);
        b.characterSpacing = 8f;
        var cizgi = Resim(ust, "BaslikCizgi_" + metin, null, new Color(Amber.r, Amber.g, Amber.b, 0.5f), new Vector2(0.5f, 0.5f), konum + new Vector2(0f, -17f), new Vector2(40f, 2f));
        cizgi.rectTransform.pivot = new Vector2(0f, 0.5f);
    }

    // panel her açıldığında yeniden doldurulur
    void SicilDoldur()
    {
        if (sicilAna == null) return;
        for (int h = 0; h < Kartlar.Length; h++)
        {
            string sahne = Kartlar[h].sahne;
            for (int z = 0; z < Zorluk.Sayi; z++)
            {
                var seviye = (Zorluk.Seviye)z;
                int zafer = Rekorlar.Zafer(sahne, seviye), sure = Rekorlar.Sure(sahne, seviye), dalga = Rekorlar.Dalga(sahne, seviye);
                Color c = Rekorlar.Madalya(seviye);
                bool var = zafer > 0;
                sicilMadalya[h, z].color = var ? c : new Color(1f, 1f, 1f, 0.18f);
                sicilMadalyaIc[h, z].color = var ? Color.Lerp(c, Color.white, 0.35f) : new Color(1f, 1f, 1f, 0f);
                if (var)
                {
                    sicilAna[h, z].text = sure > 0 ? Rekorlar.SureYazisi(sure) : Dil.T("TEMİZ");
                    sicilAna[h, z].color = MetinRengi;
                    sicilAlt[h, z].text = Dil.F("{0} ZAFER", zafer);
                }
                else if (dalga > 0)
                {
                    sicilAna[h, z].text = Dil.F("{0}. DALGA", dalga);
                    sicilAna[h, z].color = SolukRenk;
                    sicilAlt[h, z].text = Dil.T("en ileri dalga");
                }
                else
                {
                    sicilAna[h, z].text = "—";
                    sicilAna[h, z].color = new Color(0.56f, 0.61f, 0.66f, 0.5f);
                    sicilAlt[h, z].text = Zorluk.Kilitli(seviye) ? Dil.T("kilitli") : Dil.T("oynanmadı");
                }
            }
        }
        sicilToplam[0].text = Rekorlar.Sayi(Rekorlar.ToplamOldurme);
        sicilToplam[1].text = Rekorlar.ToplamZafer.ToString();
        sicilToplam[2].text = Rekorlar.ToplamSure > 0 ? Rekorlar.UzunSure(Rekorlar.ToplamSure) : "—";
        sicilToplam[3].text = Rekorlar.EnUzunSeri >= 2 ? "×" + Rekorlar.EnUzunSeri : "—";

        int t = Rutbe.Tecrube, b = Rutbe.Basamak(t), sonraki = Rutbe.SonrakiEsik(b);
        sicilRozet.Ayarla(b);
        Color kademe = RutbeRozeti.KademeRengi(b);
        sicilRutbe.text = Rutbe.Ad(b);
        sicilRutbe.color = kademe;
        sicilRutbeDolgu.color = kademe;
        sicilRutbeDolgu.rectTransform.sizeDelta = new Vector2(324f * Rutbe.Ilerleme(t), 4f);
        sicilRutbeIlerleme.text = sonraki < 0 ? Dil.F("{0} TECRÜBE  ·  EN ÜST RÜTBE", Rekorlar.Sayi(t))
                                              : Dil.F("{0} / {1} TECRÜBE  ·  SONRAKİ: {2}", Rekorlar.Sayi(t), Rekorlar.Sayi(sonraki), Rutbe.Ad(b + 1));
        for (int i = 0; i < basamakRozetleri.Length; i++)
        {
            bool gecti = i <= b;
            basamakRozetleri[i].Kilitle(!gecti);
            basamakAdlari[i].color = i == b ? kademe : gecti ? MetinRengi : SolukRenk;
            basamakAdlari[i].fontStyle = i == b ? FontStyles.Bold : FontStyles.Normal;
            basamakEsikleri[i].text = i == b ? Dil.T("ŞİMDİ") : gecti ? "" : Rekorlar.Sayi(Rutbe.Basamaklar[i].esik);
            basamakEsikleri[i].color = i == b ? Amber : new Color(0.56f, 0.61f, 0.66f, 0.6f);
            if (basamakCizgileri[i] != null)
            {
                Color c = RutbeRozeti.KademeRengi(i);
                basamakCizgileri[i].color = gecti ? new Color(c.r, c.g, c.b, 0.75f) : new Color(1f, 1f, 1f, 0.12f);
            }
        }

        for (int i = 0; i < nisanElmaslari.Length; i++)
        {
            bool var = Rekorlar.Nisan(Zorluk.Kurallar[i].kural);
            nisanElmaslari[i].color = var ? Amber : new Color(1f, 1f, 1f, 0.15f);
            nisanAdlari[i].color = var ? MetinRengi : new Color(0.56f, 0.61f, 0.66f, 0.55f);
            nisanAltlari[i].color = var ? SolukRenk : new Color(0.56f, 0.61f, 0.66f, 0.4f);
            nisanZeminleri[i].color = var ? new Color(Amber.r, Amber.g, Amber.b, 0.1f) : new Color(1f, 1f, 1f, 0.04f);
        }
    }

    public void Sicil()
    {
        if (sicilPanel == null) return;
        SicilDoldur();
        Goster(sicilPanel);
    }

    void Update()
    {
        if (arkaPlan != null)
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(1f, yakinlasmaSuresi) * 2f * Mathf.PI);
            arkaPlan.localScale = Vector3.one * (1f + yakinlasma * t);
            arkaPlan.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 0.05f) * 18f, 0f);
        }
        if (kilitSarsinti >= 0f && kilit != null)
        {
            float s = Time.unscaledTime - kilitSarsinti;
            if (s < 0.45f) kilit.anchoredPosition = new Vector2(Mathf.Sin(s * 55f) * 9f * (1f - s / 0.45f), 0f);
            else { kilit.anchoredPosition = Vector2.zero; kilitSarsinti = -1f; }
        }
        // yakında damgası tıklanınca sarsılır
        if (yakindaSarsinti >= 0f && yakindaDamga != null)
        {
            float s = Time.unscaledTime - yakindaSarsinti;
            if (s < 0.45f) yakindaDamga.anchoredPosition = new Vector2(Mathf.Sin(s * 55f) * 9f * (1f - s / 0.45f), 4f);
            else { yakindaDamga.anchoredPosition = new Vector2(0f, 4f); yakindaSarsinti = -1f; }
        }
        // kilitli KÂBUS düğmesi sarsılır, uyarı süresi dolunca açıklama geri gelir
        if (kabusSarsinti >= 0f && zorlukKokleri != null)
        {
            var d = zorlukKokleri[(int)Zorluk.Seviye.Kabus];
            float s = Time.unscaledTime - kabusSarsinti;
            float taban = -285f + (int)Zorluk.Seviye.Kabus * 190f;
            if (s < 0.4f) d.anchoredPosition = new Vector2(taban + Mathf.Sin(s * 60f) * 7f * (1f - s / 0.4f), 0f);
            else { d.anchoredPosition = new Vector2(taban, 0f); kabusSarsinti = -1f; }
        }
        if (uyariBitis > 0f && Time.unscaledTime > uyariBitis) { uyariBitis = -1f; AciklamaGoster(); }
        if (kabusTonu != null)
        {
            bool kabus = Zorluk.Secili == Zorluk.Seviye.Kabus && haritaPanel != null && haritaPanel.activeSelf;
            float hedef = kabus ? 0.05f + 0.03f * Mathf.Sin(Time.unscaledTime * 1.7f) : 0f;
            Color c = kabusTonu.color;
            c.a = Mathf.MoveTowards(c.a, hedef, Time.unscaledDeltaTime * 0.3f);
            kabusTonu.color = c;
        }
        if (Input.GetKeyDown(KeyCode.Escape) && !TusAtama.Mesgul && !yukleniyor && anaPanel != null && !anaPanel.activeSelf)
        {
            if (ayarlarPanel != null && ayarlarPanel.activeSelf)
            {
                var ayar = GetComponent<SettingsManager>();
                if (ayar != null) ayar.RevertToSaved();
            }
            Geri();
        }
    }

    public void Oyna() => Goster(haritaPanel);
    public void Ayarlar() => Goster(ayarlarPanel);
    public void NasilOynanir() => Goster(nasilPanel);
    public void Geri() => Goster(anaPanel);

    // düzenleyicideki önizleme: "Ana", "Harita", "Sicil", "Ayarlar", "Nasil", "Yukleme"
    public void OnizlemePaneli(string ad)
    {
        switch (ad)
        {
            case "Harita": Oyna(); break;
            case "Sicil": Sicil(); break;
            case "Ayarlar": Ayarlar(); break;
            case "Nasil": NasilOynanir(); break;
            case "Yukleme": Goster(yuklemePanel); break;
            default: Geri(); break;
        }
    }

    // haritaya girerken oturumu sıfırla, 1. dalgadan başlasın; son oyun hızlı başlat için akılda
    public void HaritaSec(string sahne)
    {
        if (yukleniyor) return;
        // bölüm 2 kilitli
        if (sahne == "SampleScene" && !SehirAcik) { KilitUyari(); return; }
        if (sahne == "SampleScene") PlayerPrefs.SetInt("SehirKartiGoruldu", 1);
        if (!Application.CanStreamedLevelBeLoaded(sahne))
        {
            Debug.LogWarning("Sahne '" + sahne + "' Build Settings'te yok (Oyun > Menu ve Savunma > Hepsini kur).");
            return;
        }
        PlayerPrefs.SetString(Rekorlar.SonHaritaAnahtari, sahne);
        PlayerPrefs.SetInt("SonZorluk", (int)Zorluk.Secili);
        PlayerPrefs.SetInt("SonKurallar", (int)Zorluk.SeciliKurallar);
        PlayerPrefs.Save();
        StartCoroutine(Yukle(sahne));
    }

    public void Cikis()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator Yukle(string sahne)
    {
        yukleniyor = true;
        Goster(yuklemePanel);
        IpucuSec();
        GameManager.YeniOyunHazirla();
        if (yuklemeDolgu != null) yuklemeDolgu.fillAmount = 0f;
        yield return null;
        AsyncOperation op = SceneManager.LoadSceneAsync(sahne);
        while (!op.isDone)
        {
            float oran = Mathf.Clamp01(op.progress / 0.9f);
            if (yuklemeDolgu != null) yuklemeDolgu.fillAmount = oran;
            if (yuklemeYazi != null) yuklemeYazi.text = Dil.F("YÜKLENİYOR  %{0}", Mathf.RoundToInt(oran * 100f));
            yield return null;
        }
    }

    // 16.11: Y kalktı (E ile jeneratörde onarım), yeni mekanikler eklendi; gece: ek kurallar, rütbe, kâbus
    static readonly string[] Ipuclari =
    {
        "İpucu: Hasarlı jeneratörün yanında {E} tuşuna basılı tut; her onarım bir kit harcar, kitleri kritik anlara sakla.",
        "İpucu: Her dalga kaydedilir, sonraki dalgada yankın seninle savaşır. Yanında savaşırsan REZONANS ile güçlenir.",
        "İpucu: Karantina'da yol boyunca varil ve tüpler var; zombiler yanından geçerken vur. Yan yana olanlar zincirleme patlar, dalga arasında yenileri konur.",
        "İpucu: Varil, kutu ve bidonları yürüyerek itebilirsin; vurduğun eşya da sarsılıp devrilir.",
        "İpucu: Pompalıda sağ tık iki namluyu birden ateşler. Yakından kol bacak koparır.",
        "İpucu: Zombinin koluna art arda vurursan kol kopar ve savunmaya daha zayıf vurur.",
        "İpucu: Polis zombinin yeleği gövde atışlarını yutar; kafaya ya da kol / bacağa vur.",
        "İpucu: Gölge kadın karanlıkta görünmez ve mermiyi az alır. Jeneratör ışıkları gölgeyi göstermez; feneri ({F}) üstüne tut, ışıkta tam vurursun.",
        "İpucu: Feneri yakındaki zombinin yüzüne tut: gözü kamaşır, sendeler, jeneratöre inen vuruşu kesilir. Pil kapalıyken dolar.",
        "İpucu: Asker pimi çekince uzaktan vur; bombayı jeneratörün dibine bırakmasın.",
        "İpucu: Balta yıprandıkça kırılabilir; kırılsa da mermi kutuları onu azar azar onarır. ZOR ve KÂBUS'ta her vuruşta daha az yıpranır.",
        "İpucu: CELLAT yaralandıkça sürüsünü çağırır; önce sürüyü temizle, bombaları ona sakla.",
        "İpucu: A jeneratörü ışık hattı, B ikmal hattı. A düşerse sokak kararır, B düşerse kutular geç gelir.",
        "İpucu: Dalga arası molada mermi topla, jeneratör onar; ENTER ile molayı atlayabilirsin.",
        "İpucu: Şehir Merkezi'nde KARARTMA dalgasında şebeke çöker; fenersiz çıkma.",
        "İpucu: Jeneratörün dibinde ateş edersen mermilerin daha sert vurur, akım zombiyi bir an sendeletir; yerini koru.",
        "İpucu: {I} ile eldeki silahı incelersin; her silahın kendi gösterisi var, magnumu parmağında çevirir. Ateş edince hemen toparlar.",
        "İpucu: Jeneratöre vuran zombi görüş alanındaysa yankın kaydı durdurup ona döner; boss gelince ona odaklanır.",
        "İpucu: EK KURALLAR ile zafer kazanırsan nişan alırsın; KÂBUS zorluğu, ZOR'u temizleyene açılır.",
        "İpucu: Rütben indirdiğin zombi ve zaferlerle yükselir; zor zorluktaki zafer daha çok tecrübe verir.",
    };

    // ipucundaki tuşlar ayardaki atamadan (24.11); 05.12: önce seçili dile çevrilir ({E} {F} {I} çeviride de durur)
    static string IpucuMetni(string s) => Dil.T(s).Replace("{E}", Tuslar.Ad(Tuslar.Eylem.Etkilesim)).Replace("{F}", Tuslar.Ad(Tuslar.Eylem.Fener)).Replace("{I}", Tuslar.Ad(Tuslar.Eylem.Incele));

    // yükleme ekranındaki ipucu her seferinde değişsin
    void IpucuSec()
    {
        Transform t = yuklemePanel != null ? yuklemePanel.transform.Find("Ipucu") : null;
        if (t != null && t.TryGetComponent(out TextMeshProUGUI yazi)) yazi.text = IpucuMetni(Ipuclari[Random.Range(0, Ipuclari.Length)]);
    }

    void Goster(GameObject panel)
    {
        foreach (var p in new[] { anaPanel, haritaPanel, ayarlarPanel, nasilPanel, yuklemePanel, sicilPanel })
            if (p != null) p.SetActive(p == panel);
        // ana panele dönünce sayılar tazelensin (sicil / oyun sonrası)
        if (panel == anaPanel)
        {
            if (enIyiYazi != null) enIyiYazi.text = ToplamSatiri();
            RutbeGoster();
            HizliBaslaGoster();
        }
    }

    public static void Ses(bool onay)
    {
        // oyun sahnelerinde (bitiş kartı, duraklatma) ana menü yok: aynı sesler kütüphaneden
        AudioClip klip = etkin != null ? (onay ? etkin.onaySesi : etkin.uzerineSesi) : null;
        if (klip == null)
        {
            var k = SesKutuphanesi.Al();
            if (k != null) klip = onay ? k.uiOnay : k.uiUzerine;
        }
        // duraklatma menüsünde (AudioListener.pause) de duyulsun
        SesCalar.Arayuz(klip, onay ? 0.55f : 0.3f);
    }

    // ------------------------------------------------------------------ küçük dokular (bir kez)
    static Sprite beyaz, ucgen;
    static readonly Dictionary<int, Sprite> daireler = new Dictionary<int, Sprite>();

    static Sprite Beyaz()
    {
        if (beyaz != null) return beyaz;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        beyaz = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        return beyaz;
    }

    // keskin kenarlı daire; kenar > 0: o kalınlıkta halka
    static Sprite Daire(int n, float kenar)
    {
        int anahtar = n * 100 + Mathf.RoundToInt(kenar * 10f);
        if (daireler.TryGetValue(anahtar, out Sprite s)) return s;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        float r = n * 0.5f - 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (kenar > 0f) a *= Mathf.Clamp01(d - (r - kenar) + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        daireler[anahtar] = s;
        return s;
    }

    // sağa bakan üçgen (hızlı başla oku)
    static Sprite Ucgen()
    {
        if (ucgen != null) return ucgen;
        const int n = 24;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = Mathf.Abs((y + 0.5f) / n - 0.5f) * 2f;
                float a = Mathf.Clamp01(((1f - v) - u) * n * 0.7f + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        ucgen = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return ucgen;
    }
}

// menü çipinin üzerine gelince / çıkınca haber veren küçük parça (ek kural açıklaması)
public class MenuIpucu : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public System.Action girdi, cikti;
    public void OnPointerEnter(PointerEventData e) => girdi?.Invoke();
    public void OnPointerExit(PointerEventData e) => cikti?.Invoke();
    void OnDisable() => cikti?.Invoke();
}
