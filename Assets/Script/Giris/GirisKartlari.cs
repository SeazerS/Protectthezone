using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// giriş sinematiğinin ek katmanları (17.11), hepsi seçilen moda göre: canlı kamera bandı + zaman kodu, köşe işaretleri, operatör kartı (rütbe),
// tehdit analizi (zorluk + ek kurallar), teçhizat şeridi, başlık altında mod çipleri. GirisSahnesi.ArayuzGuncelle sürer, tuvalle birlikte yok olur
public class GirisKartlari
{
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Mavi = new Color32(0x6F, 0xE3, 0xFF, 0xFF);
    static readonly Color Zemin = new Color(0.04f, 0.06f, 0.09f, 0.82f);
    static readonly Color Kirmizi = new Color(1f, 0.27f, 0.22f);

    readonly GirisPlani plan;
    readonly TMP_FontAsset font;
    readonly GameManager gm;
    readonly Color aksan;
    readonly RectTransform alan, baslikKarti;
    float ekran, sonT = -1f;

    // canlı kamera bandı + zaman kodu + köşe işaretleri
    CanvasGroup kamGrup, zamanGrup, koseGrup;
    Image kamNokta;
    TextMeshProUGUI kamYazi, zamanYazi;
    int sonCekim = -1;
    float kesmeAni = -10f;

    // operatör kartı
    CanvasGroup opGrup;
    RectTransform opKok;
    TextMeshProUGUI opEtiket, opAd;
    float opBas, opSon;

    // tehdit analizi
    CanvasGroup thGrup;
    RectTransform thKok;
    TextMeshProUGUI thBaslik, thZorluk;
    Image[][] segler;
    int[] seglerDeger;
    CanvasGroup[] thSatirlar;
    // ek kurallar + kâbus notu: ölçümler dolduktan sonra gelir
    CanvasGroup thAltGrup;
    float thBas, thSon;

    // teçhizat şeridi
    CanvasGroup tzGrup;
    CanvasGroup[] tzYuvalar;
    float tzBas, tzSon;

    // başlık altı mod çipleri
    CanvasGroup cipGrup;
    RectTransform cipKok;

    public GirisKartlari(Transform tuval, TMP_FontAsset font, GirisPlani plan, float seritKesri, RectTransform baslikKarti, GameManager gm)
    {
        this.font = font;
        this.plan = plan;
        this.gm = gm;
        this.baslikKarti = baslikKarti;
        aksan = Zorluk.Simdiki.renk;
        // sinema şeritlerinin arasındaki görüntü alanı
        alan = Yeni("GirisKatmani", tuval);
        alan.anchorMin = new Vector2(0f, seritKesri);
        alan.anchorMax = new Vector2(1f, 1f - seritKesri);
        alan.offsetMin = alan.offsetMax = Vector2.zero;

        foreach (GirisPlani.Yazi y in plan.yazilar)
        {
            if (y.tur == GirisPlani.YaziTuru.Gorev) { opBas = y.bas + 0.6f; opSon = y.son; }
            else if (y.tur == GirisPlani.YaziTuru.Damga) { thBas = y.bas + 0.15f; thSon = y.son; }
        }
        tzBas = plan.techizatBas;
        tzSon = plan.techizatSon;

        KamKur();
        KoseKur();
        OperatorKur();
        TehditKur();
        TechizatKur();
        CipKur();

        // İngilizce rütbe / zorluk / kural adları kutusundan taşıyordu: her yazı kendi kutusuna sığana kadar küçülür (çiplerde kenar payı)
        var hepsi = new List<TextMeshProUGUI>(alan.GetComponentsInChildren<TextMeshProUGUI>(true));
        if (cipKok != null) hepsi.AddRange(cipKok.GetComponentsInChildren<TextMeshProUGUI>(true));
        foreach (var y in hepsi) YaziSigdir.Sigdir(y, 0.5f, y.transform.parent.name.StartsWith("Cip_") ? 9f : 0f);
    }

    // ---------------------------------------------------------------- canlı kamera bandı
    void KamKur()
    {
        kamGrup = Grup(Yeni("KamBandi", alan));
        var k = (RectTransform)kamGrup.transform;
        Yer(k, new Vector2(0.055f, 1f), new Vector2(0f, 1f), new Vector2(0f, -32f), new Vector2(1000f, 34f));
        kamNokta = Img("Nokta", k, Daire(), Kirmizi);
        Yer(kamNokta.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(15f, 15f));
        kamYazi = Txt("Yazi", k, "", 20f, Metin, TextAlignmentOptions.MidlineLeft, 5f);
        Yer(kamYazi.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(960f, 32f));

        zamanGrup = Grup(Yeni("ZamanKodu", alan));
        var z = (RectTransform)zamanGrup.transform;
        Yer(z, new Vector2(0.945f, 1f), new Vector2(1f, 1f), new Vector2(0f, -32f), new Vector2(420f, 34f));
        zamanYazi = Txt("Yazi", z, "", 22f, Metin, TextAlignmentOptions.MidlineRight, 4f);
        Yer(zamanYazi.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(420f, 32f));
    }

    // görüntü alanının dört köşesinde vizör işareti
    void KoseKur()
    {
        koseGrup = Grup(Yeni("Koseler", alan));
        var kok = (RectTransform)koseGrup.transform;
        kok.anchorMin = Vector2.zero; kok.anchorMax = Vector2.one; kok.offsetMin = kok.offsetMax = Vector2.zero;
        Color c = new Color(1f, 1f, 1f, 0.42f);
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2, sy = i < 2 ? 1f : 0f;
            var konum = new Vector2(sx == 0f ? 46f : -46f, sy == 0f ? 30f : -30f);
            var pivot = new Vector2(sx, sy);
            var yatay = Img("Yatay", kok, null, c);
            Yer(yatay.rectTransform, new Vector2(sx, sy), pivot, konum, new Vector2(38f, 2f));
            var dikey = Img("Dikey", kok, null, c);
            Yer(dikey.rectTransform, new Vector2(sx, sy), pivot, konum, new Vector2(2f, 38f));
        }
    }

    // ---------------------------------------------------------------- operatör kartı (rütbe)
    void OperatorKur()
    {
        int t = Rutbe.Tecrube, b = Rutbe.Basamak(t), son = Rutbe.SonrakiEsik(b);
        Color rc = RutbeRozeti.KademeRengi(b);
        opGrup = Grup(Yeni("OperatorKarti", alan));
        opKok = (RectTransform)opGrup.transform;
        Yer(opKok, new Vector2(0.945f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(420f, 112f));
        Plaka(opKok, rc);
        RutbeRozeti.Kur(opKok, b, 68f, new Vector2(54f, 0f), new Vector2(0f, 0.5f));
        opEtiket = Txt("Etiket", opKok, Dil.T("OPERATÖR"), 14f, Soluk, TextAlignmentOptions.MidlineLeft, 6f);
        Yer(opEtiket.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 36f), new Vector2(300f, 20f));
        opAd = Txt("Ad", opKok, Dil.T(Rutbe.Ad(b)), 30f, rc, TextAlignmentOptions.MidlineLeft, 4f);
        opAd.fontStyle = FontStyles.Bold;
        Yer(opAd.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 10f), new Vector2(300f, 36f));
        // çubuk kısaldı: "11.999 / 12.000" kartın sağ kenarından taşıyordu
        var zemin = Img("CubukZemin", opKok, null, new Color(1f, 1f, 1f, 0.14f));
        Yer(zemin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, -17f), new Vector2(180f, 4f));
        var dolgu = Img("Dolgu", opKok, null, rc);
        Yer(dolgu.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, -17f), new Vector2(180f * Rutbe.Ilerleme(t), 4f));
        string ilerleme = son < 0 ? Dil.T("EN ÜST RÜTBE") : Rekorlar.Sayi(t) + " / " + Rekorlar.Sayi(son);
        var iy = Txt("Ilerleme", opKok, ilerleme, 13f, Soluk, TextAlignmentOptions.MidlineLeft, 2f);
        Yer(iy.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(294f, -17f), new Vector2(112f, 18f));
        var st = Txt("Sicil", opKok, Dil.F("{0} ZOMBİ   ·   {1} ZAFER", Rekorlar.Sayi(Rekorlar.ToplamOldurme), Rekorlar.ToplamZafer), 13f, Soluk, TextAlignmentOptions.MidlineLeft, 3f);
        Yer(st.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, -38f), new Vector2(300f, 18f));
    }

    // ---------------------------------------------------------------- tehdit analizi (zorluk + ek kurallar)
    static readonly string[] OlcumAdlari = { "SÜRÜ", "ZOMBİ GÜCÜ", "BOSS", "KAYNAK", "YANKI", "MOLA / ONARIM" };

    void TehditKur()
    {
        var z = Zorluk.Simdiki;
        var o = Zorluk.Olc(z);
        seglerDeger = new[] { o.suru, o.guc, o.boss, o.kaynak, o.yanki, o.mola };
        var kurallar = new List<string>();
        foreach (var kb in Zorluk.Kurallar) if (Zorluk.KuralAcik(kb.kural)) kurallar.Add(Dil.T(kb.ad));
        const float en = 440f, icGenislik = en - 48f;

        // çipler satırlara bölünür
        var cipGen = new List<float>();
        foreach (string k in kurallar) cipGen.Add(YaziGenisligi(k, 15f, 4f) + 34f);
        var satirNo = new List<int>();
        var xs = new List<float>();
        float x = 0f;
        int satir = 0;
        for (int i = 0; i < cipGen.Count; i++)
        {
            if (x > 0f && x + cipGen[i] > icGenislik) { satir++; x = 0f; }
            satirNo.Add(satir);
            xs.Add(x);
            x += cipGen[i] + 10f;
        }
        int cipSatiri = kurallar.Count > 0 ? satir + 1 : 0;
        float kuralBoy = kurallar.Count > 0 ? 32f + cipSatiri * 36f : 0f;
        float notBoy = z.kafaAvi > 0 ? 34f : 0f;
        float boy = 66f + 6f * 30f + 20f + kuralBoy + notBoy;

        thGrup = Grup(Yeni("TehditKarti", alan));
        thKok = (RectTransform)thGrup.transform;
        Yer(thKok, new Vector2(0.945f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(en, boy));
        Plaka(thKok, aksan);
        var thAlt = Yeni("Alt", thKok);
        Doldur(thAlt);
        thAltGrup = Grup(thAlt);

        thBaslik = Txt("Baslik", thKok, Dil.T("TEHDİT ANALİZİ"), 14f, Soluk, TextAlignmentOptions.MidlineLeft, 6f);
        Yer(thBaslik.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, -24f), new Vector2(240f, 22f));
        string zad = Dil.T(Zorluk.Al(Zorluk.Secili).ad);
        thZorluk = Txt("Zorluk", thKok, zad, 28f, aksan, TextAlignmentOptions.MidlineRight, 5f);
        thZorluk.fontStyle = FontStyles.Bold;
        Yer(thZorluk.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-24f, -24f), new Vector2(220f, 34f));
        var cizgi = Img("Cizgi", thKok, null, new Color(1f, 1f, 1f, 0.16f));
        Yer(cizgi.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, -46f), new Vector2(en - 52f, 1.5f));

        segler = new Image[6][];
        thSatirlar = new CanvasGroup[6];
        for (int i = 0; i < 6; i++)
        {
            float y = -70f - i * 30f;
            var sat = Yeni("Satir" + i, thKok);
            Yer(sat, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, y), new Vector2(en, 26f));
            thSatirlar[i] = Grup(sat);
            var ad = Txt("Ad", sat, Dil.T(OlcumAdlari[i]), 14f, Soluk, TextAlignmentOptions.MidlineLeft, 3f);
            Yer(ad.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(170f, 22f));
            Color rc = i < 3 ? aksan : Mavi;
            segler[i] = new Image[5];
            for (int s = 0; s < 5; s++)
            {
                segler[i][s] = Img("Dilim" + s, sat, null, new Color(1f, 1f, 1f, 0.12f));
                Yer(segler[i][s].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(214f + s * 42f, 0f), new Vector2(36f, 9f));
            }
        }

        float ky = -(66f + 6f * 30f + 14f);
        if (kurallar.Count > 0)
        {
            var et = Txt("KuralEtiketi", thAlt, Dil.T("EK KURALLAR"), 13f, Soluk, TextAlignmentOptions.MidlineLeft, 6f);
            Yer(et.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, ky - 8f), new Vector2(240f, 20f));
            for (int i = 0; i < kurallar.Count; i++)
            {
                var cip = Cip(thAlt, kurallar[i], cipGen[i], aksan);
                Yer(cip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f + xs[i], ky - 24f - satirNo[i] * 36f), new Vector2(cipGen[i], 30f));
            }
            ky -= kuralBoy;
        }
        if (z.kafaAvi > 0)
        {
            var kn = Txt("KafaAvi", thAlt, Dil.T("KAFA AVI   <size=88%><color=#8E9BA9>kafadan öldürme mermi iade eder</color></size>"), 15f, aksan, TextAlignmentOptions.MidlineLeft, 3f);
            Yer(kn.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, ky - 12f), new Vector2(en - 52f, 22f));
        }
    }

    // ---------------------------------------------------------------- teçhizat şeridi (silah şeridinin sinema hali)
    void TechizatKur()
    {
        if (gm == null || gm.Weapons == null || gm.Weapons.Length == 0 || plan.techizatSon <= plan.techizatBas) return;
        int n = gm.Weapons.Length;
        const float yuvaEn = 150f, ara = 10f, yuvaBoy = 56f;
        float genislik = n * yuvaEn + (n - 1) * ara;
        tzGrup = Grup(Yeni("Techizat", alan));
        var kok = (RectTransform)tzGrup.transform;
        Yer(kok, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(genislik, yuvaBoy));
        string ek = Dil.F("TEÇHİZAT   <color=#8E9BA9>·</color>   <color=#8E9BA9>BOMBA</color> {0}   <color=#8E9BA9>·   ONARIM KİTİ</color> {1}",
                          Kaynaklar.Al(Kaynaklar.Bomba), Kaynaklar.Al(Kaynaklar.Saglik));
        var et = Txt("Etiket", kok, ek, 15f, Metin, TextAlignmentOptions.Center, 5f);
        Yer(et.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(genislik + 200f, 22f));
        tzYuvalar = new CanvasGroup[n];
        for (int i = 0; i < n; i++)
        {
            var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            var yuva = Yeni("Yuva" + i, kok);
            Yer(yuva, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(i * (yuvaEn + ara), 0f), new Vector2(yuvaEn, yuvaBoy));
            tzYuvalar[i] = Grup(yuva);
            var levha = Img("Levha", yuva, MenuDugmesi.Pahli(10, 0f, 0f), Zemin, true);
            Doldur(levha.rectTransform);
            var kenar = Img("Kenar", yuva, MenuDugmesi.Pahli(10, 1.5f, 0f), new Color(Soluk.r, Soluk.g, Soluk.b, 0.4f), true);
            Doldur(kenar.rectTransform);
            var siluet = Img("Siluet", yuva, SilahSeridi.SiluetAl(s), new Color(Metin.r, Metin.g, Metin.b, 0.88f));
            Yer(siluet.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 7f), new Vector2(68f, 28f));
            var ad = Txt("Ad", yuva, Dil.T(SilahAdi(s)), 12f, Soluk, TextAlignmentOptions.MidlineLeft, 3f);
            Yer(ad.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -17f), new Vector2(100f, 16f));
            string sayi;
            if (s == null) sayi = "";
            else if (s is Balta b) sayi = Dil.F("%{0}", b.CanYuzdesi);
            else sayi = s.SarjordakiMermi + "<size=70%><color=#8E9BA9> / " + s.YedekMermi + "</color></size>";
            var m = Txt("Mermi", yuva, sayi, 17f, Metin, TextAlignmentOptions.MidlineRight, 0f);
            m.fontStyle = FontStyles.Bold;
            Yer(m.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 7f), new Vector2(76f, 26f));
        }
    }

    static string SilahAdi(SilahTemel s)
    {
        if (s is Balta) return "BALTA";
        if (s is Pompalı) return "POMPALI";
        if (s is Magnum) return "MAGNUM";
        if (s is Sniper) return "SNIPER";
        if (s is Ak47) return "KELEŞ";
        return s != null ? (s.SilahAdı ?? "").ToUpperInvariant() : "";
    }

    // ---------------------------------------------------------------- başlık altı: seçilen zorluk ve ek kurallar
    void CipKur()
    {
        if (baslikKarti == null) return;
        cipGrup = Grup(Yeni("ModCipleri", baslikKarti));
        cipKok = (RectTransform)cipGrup.transform;
        var adlar = new List<string> { Dil.T(Zorluk.Al(Zorluk.Secili).ad) };
        foreach (var kb in Zorluk.Kurallar) if (Zorluk.KuralAcik(kb.kural)) adlar.Add(Dil.T(kb.ad));
        var gen = new List<float>();
        float toplam = 0f;
        for (int i = 0; i < adlar.Count; i++)
        {
            float w = YaziGenisligi(adlar[i], 21f, 5f) + 44f;
            gen.Add(w);
            toplam += w + (i > 0 ? 12f : 0f);
        }
        Yer(cipKok, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -262f), new Vector2(toplam, 44f));
        float x = -toplam * 0.5f;
        for (int i = 0; i < adlar.Count; i++)
        {
            var cip = Cip(cipKok, adlar[i], gen[i], i == 0 ? aksan : Metin, 21f, i == 0);
            Yer(cip, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(gen[i], 44f));
            x += gen[i] + 12f;
        }
    }

    // ---------------------------------------------------------------- akış
    static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Cik(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

    // t: sahne zamanı; goster: oyun içi katmanlar açık mı; baslikta: siyah başlık kartı; tb: karttaki süre; cikis: devirdeki sönme
    public void Guncelle(float t, bool goster, bool baslikta, float tb, float cikis)
    {
        float dt = sonT < 0f ? 0f : Mathf.Clamp(t - sonT, 0f, 0.1f);
        sonT = t;
        ekran = Mathf.MoveTowards(ekran, goster ? 1f : 0f, dt / (goster ? 0.3f : 0.2f));

        // canlı kamera: çekim değişince etiket yenilenir ve bir an çakar
        int ci = plan.cekimler.Length - 1;
        for (int i = 0; i < plan.cekimler.Length; i++) if (t < plan.cekimler[i].son) { ci = i; break; }
        if (ci != sonCekim)
        {
            sonCekim = ci;
            kesmeAni = t;
            kamYazi.text = Dil.F("<color=#FF4538>CANLI</color>      {0}", plan.cekimler[ci].kam ?? "");
        }
        float gir = Yum((t - 0.9f) / 0.5f) * ekran;
        kamGrup.alpha = gir * (0.72f + 0.28f * Yum((t - kesmeAni) / 0.35f));
        zamanGrup.alpha = gir;
        koseGrup.alpha = Yum((t - 0.7f) / 0.8f) * ekran * 0.95f;
        float yan = Mathf.Repeat(t, 1.1f) < 0.65f ? 1f : 0.2f;
        var nc = kamNokta.color; nc.a = yan; kamNokta.color = nc;
        double sn = (plan.saat * 3600.0 + t) % 86400.0;
        int h = (int)(sn / 3600.0), m = (int)(sn / 60.0) % 60, s = (int)sn % 60, f = (int)((sn - System.Math.Floor(sn)) * 30.0);
        zamanYazi.text = h.ToString("00") + ":" + m.ToString("00") + ":" + s.ToString("00") + "<color=#8E9BA9>:" + f.ToString("00") + "</color>";

        // operatör kartı: sağdan kayarak gelir, daktilo ad
        float oin = Yum((t - opBas) / 0.45f), oout = Yum((opSon - t) / 0.45f), oa = Mathf.Min(oin, oout);
        opGrup.alpha = oa * ekran;
        opKok.anchoredPosition = new Vector2((1f - oa) * 56f, -86f);
        opAd.maxVisibleCharacters = Mathf.CeilToInt(Mathf.Clamp01((t - opBas - 0.15f) / 0.45f) * 64f);

        // tehdit analizi: başlık, sonra ölçümler sırayla dolar
        float tin = Yum((t - thBas) / 0.45f), tout = Yum((thSon - t) / 0.45f), ta = Mathf.Min(tin, tout);
        thGrup.alpha = ta * ekran;
        thKok.anchoredPosition = new Vector2((1f - ta) * 56f, -86f);
        thBaslik.maxVisibleCharacters = Mathf.CeilToInt(Mathf.Clamp01((t - thBas - 0.1f) / 0.5f) * 32f);
        float nabiz = Zorluk.Secili == Zorluk.Seviye.Kabus ? 0.78f + 0.22f * Mathf.Sin(t * 6f) : 1f;
        var zc = aksan; zc.a = nabiz; thZorluk.color = zc;
        for (int i = 0; i < 6; i++)
        {
            float row = Yum((t - thBas - 0.45f - i * 0.1f) / 0.3f);
            thSatirlar[i].alpha = row;
            Color rc = i < 3 ? aksan : Mavi;
            for (int d = 0; d < 5; d++)
            {
                float dolu = Yum((t - thBas - 0.55f - i * 0.1f - d * 0.07f) / 0.18f);
                Color c = d < seglerDeger[i] ? Color.Lerp(new Color(1f, 1f, 1f, 0.12f), rc, dolu) : new Color(1f, 1f, 1f, 0.12f);
                segler[i][d].color = c;
            }
        }

        thAltGrup.alpha = Yum((t - thBas - 1.25f) / 0.35f);

        // teçhizat: yuvalar sırayla
        if (tzGrup != null)
        {
            float zin = Yum((t - tzBas) / 0.3f), zout = Yum((tzSon - t) / 0.4f);
            tzGrup.alpha = Mathf.Min(zin, zout) * ekran;
            for (int i = 0; i < tzYuvalar.Length; i++) tzYuvalar[i].alpha = Yum((t - tzBas - i * 0.1f) / 0.28f);
        }

        // başlık kartı: mod çipleri
        if (cipGrup != null) cipGrup.alpha = baslikta ? Yum((tb - 1.5f) / 0.5f) * cikis : 0f;
    }

    // ---------------------------------------------------------------- yapı taşları
    // büyük harfli kalın yazının yaklaşık genişliği (TMP pasif / henüz çizilmemiş hiyerarşide ölçmüyor)
    static float YaziGenisligi(string s, float boy, float aralik) => s.Length * (boy * 0.66f + aralik);

    static RectTransform Yeni(string ad, Transform ust)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static void Yer(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 konum, Vector2 boy)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boy;
    }

    static void Doldur(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static CanvasGroup Grup(RectTransform rt)
    {
        var g = rt.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;
        g.interactable = false;
        return g;
    }

    static Image Img(string ad, Transform ust, Sprite s, Color c, bool dilimli = false)
    {
        var im = Yeni(ad, ust).gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (dilimli) im.type = Image.Type.Sliced;
        return im;
    }

    TextMeshProUGUI Txt(string ad, Transform ust, string metin, float boy, Color c, TextAlignmentOptions hiza, float aralik)
    {
        var t = Yeni(ad, ust).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boy;
        t.color = c;
        t.alignment = hiza;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // koyu pahlı levha + ince kenar + solda renkli sekme
    static void Plaka(RectTransform ust, Color vurgu)
    {
        var levha = Img("Levha", ust, MenuDugmesi.Pahli(12, 0f, 0f), Zemin, true);
        Doldur(levha.rectTransform);
        var kenar = Img("Kenar", ust, MenuDugmesi.Pahli(12, 1.5f, 0f), new Color(vurgu.r, vurgu.g, vurgu.b, 0.55f), true);
        Doldur(kenar.rectTransform);
        var sekme = Img("Sekme", ust, null, vurgu);
        sekme.rectTransform.anchorMin = new Vector2(0f, 0f);
        sekme.rectTransform.anchorMax = new Vector2(0f, 1f);
        sekme.rectTransform.pivot = new Vector2(0f, 0.5f);
        sekme.rectTransform.offsetMin = new Vector2(0f, 16f);
        sekme.rectTransform.offsetMax = new Vector2(5f, -16f);
    }

    // küçük pahlı çip (ek kural / zorluk)
    RectTransform Cip(Transform ust, string ad, float genislik, Color renk, float boy = 15f, bool dolu = false)
    {
        var kok = Yeni("Cip_" + ad, ust);
        var levha = Img("Levha", kok, MenuDugmesi.Pahli(8, 0f, 0f), dolu ? new Color(renk.r, renk.g, renk.b, 0.2f) : Zemin, true);
        Doldur(levha.rectTransform);
        var kenar = Img("Kenar", kok, MenuDugmesi.Pahli(8, 1.5f, 0f), new Color(renk.r, renk.g, renk.b, dolu ? 0.95f : 0.6f), true);
        Doldur(kenar.rectTransform);
        var y = Txt("Yazi", kok, ad, boy, dolu ? Color.Lerp(renk, Color.white, 0.4f) : Metin, TextAlignmentOptions.Center, boy > 17f ? 5f : 4f);
        y.fontStyle = FontStyles.Bold;
        Doldur(y.rectTransform);
        return kok;
    }

    static Sprite daire;
    static Sprite Daire()
    {
        if (daire != null) return daire;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        float r = n * 0.5f - 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(r - d + 0.5f)));
            }
        tex.SetPixels32(px);
        tex.Apply();
        daire = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return daire;
    }
}
