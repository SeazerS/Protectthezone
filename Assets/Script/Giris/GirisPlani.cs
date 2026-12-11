using UnityEngine;
using UnityEngine.SceneManagement;

// giriş sahnesinin çekimleri, yazıları, zombileri, ışıkları ve olayları; her haritanın kendi planı var
public class GirisPlani
{
    public enum Hareket { Dogrusal, Yumusak, IkiYonlu }
    public enum YaziTuru { Damga, Gorev, Vurgu }
    public enum IsikTuru { Ates, Fisek, Projektor, Flasor, Titrek }
    public enum OlayTuru { Patlama, ElektrikPatlamasi, Simsek, LambaPatlat, Karartma, Kivilcim }

    public class Cekim
    {
        public string ad;
        public float bas, son;
        public Vector3 k0, k1, b0, b1;
        public float fov0 = 40f, fov1 = 40f;
        // >= 0 ise bakış noktası bu zombinin başı (+ ofset)
        public int takip = -1;
        public Vector3 takipOfset;
        // >= 0 ise kamera bu zombiyle birlikte gider: k0 / k1 zombiye göre (x sağ, z ileri)
        public int konumTakip = -1;
        public float sarsinti = 0.25f;
        public Hareket hareket = Hareket.IkiYonlu;
        // 0 = alan derinliği kapalı; odak 0 = bakış mesafesi
        public float diyafram;
        public float odak0, odak1;
        public float yatma0, yatma1;
        // sağ üstteki canlı kamera bandında görünen ad ("KAM 02  ·  KONTROL NOKTASI")
        public string kam;
    }

    public class Yazi
    {
        public float bas, son;
        public YaziTuru tur;
        public string ust, alt;
        // görev kartında adın altındaki küçük satır
        public string aciklama;
    }

    public class Aktor
    {
        public string tur;
        // başlangıç (dünya x, z); yol buradan hedefin önündeki yuvaya
        public Vector2 bas;
        public int hedef;
        public float hiz = 1f;
        public bool ciglikci;
    }

    public class Isik
    {
        public IsikTuru tur;
        public Vector3 konum, isikOfset;
        // projektör tarama uçları
        public Vector3 hedef0, hedef1;
        public float periyot = 6f;
        public Color renk = Color.white;
        public float guc = 5f, menzil = 10f, aci = 20f;
        public float bas, son = 999f;
        // 0 alev yok, 1 orta, 2 büyük (fişeğin kendi küçük alevi var)
        public int alev;
        public float alevOlcek = 1f;
        public bool duman;
        public float dumanOlcek = 1f;
        public Color dumanRengi = new Color(0.4f, 0.38f, 0.36f);
    }

    public class Olay
    {
        public float an;
        public OlayTuru tur;
        public Vector3 konum;
        // patlama ölçeği / şimşek şiddeti
        public float guc = 1f;
        // patlama: bu yarıçaptaki zombiler ölür; karartma: etki alanı (0 = hepsi), içtekiler yanık kalır
        public float yaricap, icYaricap;
        // karartma dalgasının süresi
        public float sure;
        public bool alevBirak;
        public float sarsinti;
        // oynatıldı mı (çalışırken)
        public bool yapildi;
    }

    public string yer, muzik;
    public float saat;
    public int[] hedefler;
    public Cekim[] cekimler;
    public Yazi[] yazilar;
    public Aktor[] aktorler;
    public Isik[] isiklar = new Isik[0];
    public Olay[] olaylar = new Olay[0];
    public float ciglikAni = -1f, kesAni, devirAni;
    // ay ışığı dolgusu: güç, yön (derece, 0 = kuzeye bakar), renk
    public float dolgu = 0.12f, dolguYonu;
    public Color dolguRengi = new Color(0.6f, 0.7f, 1f);
    // renk: pozlama, kontrast, doygunluk, sıcaklık, vinyet, film tanesi
    public float pozlama, kontrast = 12f, doygunluk = -14f, sicaklik, vinyet = 0.32f, tane = 0.3f;
    public float simsekGucu = 1.5f;
    public bool yagmur;
    // kesmede ekranın patladığı renk (alfa 0 = doğrudan siyah)
    public Color kesmeFlasi = new Color(1f, 0.93f, 0.8f, 1f);
    // 17.11: bitiş kartındaki alt yazı (haritaya göre), renk filtresi (kâbus kızıla çalar), teçhizat şeridinin zamanı (0 = yok)
    public string baslikAlti = Dil.T("KARANTİNA BÖLGESİNİ SAVUN");
    public Color renkFiltresi = Color.white;
    public float techizatBas, techizatSon;

    public static bool Var()
    {
        string ad = SceneManager.GetActiveScene().name;
        return ad == "KarantinaSokagi" || ad == "SampleScene";
    }

    public static GirisPlani Al(GameManager gm)
    {
        GirisPlani p = null;
        switch (SceneManager.GetActiveScene().name)
        {
            case "KarantinaSokagi": p = Karantina(); break;
            case "SampleScene": p = Sehir(gm); break;
        }
        if (p != null) ModaUygula(p, SceneManager.GetActiveScene().name == "KarantinaSokagi");
        return p;
    }

    // 17.11: seçilen zorluğa ve ek kurallara göre: kâbus kızıla çalan bozuk renk, zor biraz sert; vurgu yazıları kuralı hatırlatır
    static void ModaUygula(GirisPlani p, bool karantina)
    {
        Zorluk.Seviye s = Zorluk.Secili;
        if (s == Zorluk.Seviye.Kabus)
        {
            p.doygunluk -= 12f; p.kontrast += 8f; p.vinyet += 0.12f; p.tane += 0.06f; p.sicaklik += 7f; p.pozlama += 0.3f;
            p.renkFiltresi = new Color(1f, 0.84f, 0.84f);
            if (p.kesmeFlasi.a > 0f) p.kesmeFlasi = new Color(1f, 0.3f, 0.22f, 1f);
        }
        else if (s == Zorluk.Seviye.Zor)
        {
            p.kontrast += 3f; p.vinyet += 0.04f; p.doygunluk -= 3f;
        }
        // yazılar: karantinada kâbus ilk satırı değiştirir, ikinci satır en belirgin kuralı söyler (şehirdeki satırlar ışıkların zamanına bağlı, dokunulmaz)
        if (!karantina) return;
        GirisPlani.Yazi ilk = null, ikinci = null;
        foreach (Yazi y in p.yazilar)
        {
            if (y.tur != YaziTuru.Vurgu) continue;
            if (ilk == null) ilk = y; else ikinci = y;
        }
        if (ilk != null && s == Zorluk.Seviye.Kabus) ilk.ust = Dil.T("BU BİR KÂBUS.");
        if (ikinci == null) return;
        if (Zorluk.Simdiki.kafaAvi > 0) ikinci.ust = Dil.T("KAFAYA NİŞAN AL.");
        else if (Zorluk.KuralAcik(Zorluk.Kural.Yalniz)) ikinci.ust = Dil.T("BU SEFER YALNIZSIN.");
        else if (Zorluk.KuralAcik(Zorluk.Kural.Kitlik)) ikinci.ust = Dil.T("HER MERMİ SAYILIR.");
        else if (Zorluk.KuralAcik(Zorluk.Kural.CamJenerator)) ikinci.ust = Dil.T("JENERATÖRLER KIRILGAN.");
        else if (Zorluk.KuralAcik(Zorluk.Kural.Cevik)) ikinci.ust = Dil.T("ÇOK HIZLILAR.");
    }

    // damgadaki zorluk etiketi etkin dilde (Zorluk.Etiket gibi: "KÂBUS +YALNIZ")
    static string ZorlukEtiketi()
    {
        string e = Dil.T(Zorluk.Simdiki.ad);
        foreach (var kb in Zorluk.Kurallar) if (Zorluk.KuralAcik(kb.kural)) e += " +" + Dil.T(kb.ad);
        return e;
    }

    static Aktor Z(string tur, float x, float z, int hedef = 0, float hiz = 1f)
    {
        return new Aktor { tur = tur, bas = new Vector2(x, z), hedef = hedef, hiz = hiz };
    }

    // ------------------------------------------------------------------ KARANTİNA: ateş hattı
    // işaret fişeği, yanan araba, tarayan projektör, kalabalığın ortasında patlama, çığlık + koşucular
    static GirisPlani Karantina()
    {
        var p = new GirisPlani
        {
            yer = "KARANTİNA SOKAĞI",
            muzik = "Giris/giris_muzik",
            saat = 23.78f,
            hedefler = new[] { 0, 1 },
            ciglikAni = 12.3f,
            kesAni = 19.2f,
            devirAni = 21.8f,
            dolgu = 0.1f,
            dolguYonu = 180f,
            dolguRengi = new Color(0.55f, 0.66f, 1f),
            pozlama = 0.6f,
            kontrast = 16f,
            doygunluk = -6f,
            sicaklik = 8f,
            vinyet = 0.36f,
            tane = 0.32f,
            baslikAlti = Dil.T("KARANTİNA BÖLGESİNİ SAVUN"),
            techizatBas = 12.7f,
            techizatSon = 15.5f,
        };

        p.aktorler = new[]
        {
            new Aktor { tur = "Girlscout", bas = new Vector2(-0.8f, -30f), hedef = 0, ciglikci = true },
            Z("copzombie", 1.5f, -22f, 1),
            Z("Warzombie", -3f, -38.5f, 0), Z("copzombie", 3.2f, -38f, 1), Z("Zombiegirl", 0.8f, -34.5f, 1),
            // patlamada ölecekler
            Z("Warzombie", 2.4f, -19.5f, 1), Z("copzombie", 4.4f, -18f, 1), Z("Girlscout", 0.2f, -21f, 0),
            Z("Pumpkinhulk", -1.5f, 2f, 0),
            Z("copzombie", -3.5f, -14f, 0), Z("Zombiegirl", 3.8f, -11.5f, 1), Z("Girlscout", -2f, -6f, 0),
            Z("Warzombie", 0.5f, -2f, 1), Z("copzombie", -4f, 4f, 0), Z("Warzombie", 3f, 8f, 1),
            // kaldırımdan koşanlar
            Z("Parasite", 6.8f, 30f, 1), Z("Parasite", -6.8f, 27f, 0),
        };

        p.isiklar = new[]
        {
            // barikatın önünde yanan kırmızı işaret fişeği
            new Isik { tur = IsikTuru.Fisek, konum = new Vector3(0.8f, 0.05f, -38.6f), isikOfset = Vector3.up * 0.35f, renk = new Color(1f, 0.1f, 0.05f), guc = 4.5f, menzil = 8f, alevOlcek = 0.55f, duman = true, dumanOlcek = 0.55f, dumanRengi = new Color(0.85f, 0.45f, 0.42f) },
            // sokağın ortasında yanan araba: kalabalık arkadan turuncu aydınlanıyor
            new Isik { tur = IsikTuru.Ates, konum = new Vector3(3.3f, 0.9f, -8f), isikOfset = Vector3.up * 1.3f, renk = new Color(1f, 0.48f, 0.16f), guc = 9f, menzil = 16f, alev = 2, duman = true, dumanOlcek = 1.6f },
            // kontrol noktasından sokağı tarayan projektör
            new Isik { tur = IsikTuru.Projektor, konum = new Vector3(8.2f, 7.5f, -44f), hedef0 = new Vector3(-5f, 0f, -16f), hedef1 = new Vector3(4f, 0f, -30f), periyot = 7f, renk = new Color(0.82f, 0.88f, 1f), guc = 1400f, menzil = 60f, aci = 16f },
        };

        p.olaylar = new[]
        {
            new Olay { an = 9.6f, tur = OlayTuru.Patlama, konum = new Vector3(2.3f, 0.1f, -25.4f), guc = 1.2f, yaricap = 3.4f, alevBirak = true, sarsinti = 1f },
            new Olay { an = 17.2f, tur = OlayTuru.Patlama, konum = new Vector3(3.3f, 0.8f, -8f), guc = 1.6f, yaricap = 4f, sarsinti = 0.5f },
        };

        p.cekimler = new[]
        {
            new Cekim { ad = "fisek", kam = Dil.T("KAM 01  ·  JENERATÖR HATTI"), bas = 0f, son = 4.4f, k0 = new Vector3(2.95f, 1.15f, -50.9f), k1 = new Vector3(2.4f, 1.8f, -53.2f),
                        b0 = new Vector3(2.5f, 0.95f, -48.8f), b1 = new Vector3(0.6f, 1.9f, -30f), fov0 = 30f, fov1 = 38f,
                        sarsinti = 0.2f, diyafram = 2.8f, odak0 = 2.2f, odak1 = 30f },
            new Cekim { ad = "projektor", kam = Dil.T("KAM 02  ·  KONTROL NOKTASI"), bas = 4.4f, son = 8.0f, k0 = new Vector3(7.0f, 1.3f, -24f), k1 = new Vector3(7.0f, 1.3f, -27.5f),
                        takip = 1, takipOfset = new Vector3(0f, -0.35f, 0f), fov0 = 28f, fov1 = 28f,
                        sarsinti = 0.3f, hareket = Hareket.Yumusak, diyafram = 4f },
            new Cekim { ad = "patlama", kam = Dil.T("KAM 03  ·  ORTA SOKAK"), bas = 8.0f, son = 12.0f, k0 = new Vector3(-0.8f, 1.1f, -52.2f), k1 = new Vector3(0.9f, 1.15f, -51.4f),
                        b0 = new Vector3(1.6f, 1.4f, -24f), b1 = new Vector3(1.2f, 1.5f, -24f), fov0 = 24f, fov1 = 28f, sarsinti = 0.15f },
            new Cekim { ad = "ciglik", kam = Dil.T("KAM 04  ·  KUZEY BARİKATI"), bas = 12.0f, son = 15.4f, k0 = new Vector3(-3.6f, 1.15f, -42.6f), k1 = new Vector3(-3.5f, 1.2f, -42.0f),
                        takip = 0, takipOfset = new Vector3(0f, -0.05f, 0f), fov0 = 30f, fov1 = 22f,
                        sarsinti = 0.3f, diyafram = 2.8f },
            // son: jeneratörlerin arkasından yükselip geri çekilen vinç; sürü tam boy, arkada yanan sokak ve araba patlaması
            new Cekim { ad = "vinc", kam = Dil.T("KAM 05  ·  VİNÇ KAMERASI"), bas = 15.4f, son = 19.2f, k0 = new Vector3(3.4f, 3.0f, -54.8f), k1 = new Vector3(4.4f, 4.1f, -56.6f),
                        b0 = new Vector3(0.2f, 1.1f, -44.5f), b1 = new Vector3(0f, 0.9f, -45.5f), fov0 = 38f, fov1 = 42f, sarsinti = 0.2f,
                        hareket = Hareket.Yumusak },
        };

        p.yazilar = new[]
        {
            new Yazi { bas = 0.9f, son = 4.2f, tur = YaziTuru.Gorev, ust = Dil.T("SAVUNMA NOKTASI"), alt = Dil.T("JENERATÖRLER"), aciklama = Dil.T("KARANTİNANIN SON ENERJİSİ") },
            new Yazi { bas = 4.8f, son = 7.9f, tur = YaziTuru.Damga, ust = Dil.T("KARANTİNA SOKAĞI"), alt = Dil.F("BÖLÜM 1  ·  KUZEY KONTROL NOKTASI  ·  {0}", ZorlukEtiketi()) },
            new Yazi { bas = 10.1f, son = 12.3f, tur = YaziTuru.Vurgu, ust = Dil.T("ONLAR DURMUYOR.") },
            // son çekimde, araba patlarken
            new Yazi { bas = 16.2f, son = 19.0f, tur = YaziTuru.Vurgu, ust = Dil.T("GERİ ÇEKİLMEK YOK.") },
        };
        return p;
    }

    // ------------------------------------------------------------------ ŞEHİR: karartma
    // plan batı trafosu eski çukurdayken (-45.81, 1.10, -70.16) yazıldı; trafo taşınınca her şey onunla birlikte kayar
    static readonly Vector3 SehirEskiTrafo = new Vector3(-45.81f, 1.10f, -70.16f);

    static void Kaydir(GirisPlani p, Vector3 d)
    {
        if (d.sqrMagnitude < 0.01f) return;
        foreach (Aktor a in p.aktorler) a.bas += new Vector2(d.x, d.z);
        foreach (Isik i in p.isiklar) { i.konum += d; i.hedef0 += d; i.hedef1 += d; }
        foreach (Olay o in p.olaylar) if (o.tur != OlayTuru.Simsek) o.konum += d;
        foreach (Cekim c in p.cekimler)
        {
            // aktörü izleyen çekimin konumu ona göre, kaydırma yok
            if (c.konumTakip < 0) { c.k0 += d; c.k1 += d; }
            if (c.takip < 0) { c.b0 += d; c.b1 += d; }
        }
    }

    // fırtına: şimşekler kalabalığı gösterir, lambalar patlayıp söner, dev zombi, trafo çöker
    static GirisPlani Sehir(GameManager gm)
    {
        var p = new GirisPlani
        {
            yer = "ŞEHİR MERKEZİ",
            // 02.12 kış: yağmur yerine rüzgâr, gök gürültüsü yerine uzak trafo patlaması
            muzik = YagmurluHava.KisAktif ? "Giris/giris_muzik_sehir_kis" : "Giris/giris_muzik_sehir",
            saat = 2.22f,
            hedefler = new[] { 0 },
            kesAni = 19.2f,
            devirAni = 21.8f,
            dolgu = 0.3f,
            dolguYonu = 215f,
            dolguRengi = new Color(0.6f, 0.72f, 1f),
            pozlama = 0.85f,
            kontrast = 20f,
            doygunluk = -16f,
            sicaklik = -10f,
            vinyet = 0.42f,
            tane = 0.28f,
            baslikAlti = Dil.T("ŞEHİR MERKEZİNİ SAVUN"),
            techizatBas = 12.2f,
            techizatSon = 15.4f,
            simsekGucu = 1.6f,
            yagmur = true,
            kesmeFlasi = new Color(0f, 0f, 0f, 0f),
        };

        p.aktorler = new[]
        {
            Z("Pumpkinhulk", -36f, -44f),
            Z("copzombie", -41f, -58f), Z("Warzombie", -48.5f, -58.5f), Z("Zombiegirl", -39f, -54f),
            Z("Girlscout", -50.5f, -55f), Z("copzombie", -31f, -54f), Z("Warzombie", -29f, -50.5f), Z("Girlscout", -33.5f, -49.5f),
            Z("Zombiegirl", -44f, -50f), Z("copzombie", -47f, -46f), Z("Warzombie", -41f, -44.5f), Z("Girlscout", -30.5f, -44f),
            Z("copzombie", -36.5f, -38f), Z("Zombiegirl", -27f, -38.5f), Z("Warzombie", -43.5f, -38f), Z("copzombie", -32f, -32f),
        };

        p.isiklar = new[]
        {
            // kutunun üstünde arızalı floresan: bütün sahne boyunca tekler, kutu patlayınca söner
            new Isik { tur = IsikTuru.Titrek, konum = new Vector3(-45.8f, 3.2f, -68.6f), renk = new Color(0.72f, 0.86f, 1f), guc = 30f, menzil = 11f, son = 18.4f },
        };

        p.olaylar = new[]
        {
            new Olay { an = 1.7f, tur = OlayTuru.Kivilcim, konum = new Vector3(-44.6f, 2.2f, -69.6f), sarsinti = 0.15f },
            new Olay { an = 2.2f, tur = OlayTuru.Simsek, guc = 0.45f },
            new Olay { an = 3.4f, tur = OlayTuru.Kivilcim, konum = new Vector3(-46.9f, 1.4f, -69.6f), guc = 1.3f, sarsinti = 0.2f },
            new Olay { an = 4.8f, tur = OlayTuru.Karartma, konum = new Vector3(-45.8f, 0f, -70f), yaricap = 70f, icYaricap = 20f, sure = 1.4f },
            new Olay { an = 5.7f, tur = OlayTuru.Simsek, guc = 1f, sarsinti = 0.25f },
            new Olay { an = 7.1f, tur = OlayTuru.Simsek, guc = 0.7f },
            new Olay { an = 10.4f, tur = OlayTuru.LambaPatlat, konum = new Vector3(-34f, 3.5f, -59.5f) },
            new Olay { an = 12.5f, tur = OlayTuru.Simsek, guc = 1.1f, sarsinti = 0.35f },
            new Olay { an = 13.9f, tur = OlayTuru.Simsek, guc = 0.6f },
            new Olay { an = 16.8f, tur = OlayTuru.Simsek, guc = 0.4f },
            new Olay { an = 18.4f, tur = OlayTuru.ElektrikPatlamasi, konum = new Vector3(-45.8f, 1.8f, -69.4f), guc = 0.8f, sarsinti = 1f },
        };

        p.cekimler = new[]
        {
            new Cekim { ad = "kutu", kam = Dil.T("KAM 01  ·  BATI TRAFOSU"), bas = 0f, son = 4.4f, k0 = new Vector3(-46.0f, 0.5f, -66.2f), k1 = new Vector3(-47.3f, 1.0f, -65.3f),
                        b0 = new Vector3(-45.4f, 2.6f, -70.3f), b1 = new Vector3(-45.5f, 2.2f, -70.3f), fov0 = 50f, fov1 = 46f,
                        sarsinti = 0.2f },
            new Cekim { ad = "meydan", kam = Dil.T("KAM 02  ·  MERKEZ MEYDANI"), bas = 4.4f, son = 8.0f, k0 = new Vector3(-47.5f, 3.4f, -67.8f), k1 = new Vector3(-47.0f, 3.3f, -66.8f),
                        b0 = new Vector3(-37f, 0.8f, -48f), b1 = new Vector3(-37.5f, 0.8f, -48f), fov0 = 44f, fov1 = 40f, sarsinti = 0.18f },
            new Cekim { ad = "lamba", kam = Dil.T("KAM 03  ·  CADDE"), bas = 8.0f, son = 12.0f, k0 = new Vector3(-41f, 1.2f, -67f), k1 = new Vector3(-40.6f, 1.25f, -66.4f),
                        b0 = new Vector3(-34f, 1.8f, -57f), b1 = new Vector3(-34f, 1.8f, -57f), fov0 = 30f, fov1 = 27f, sarsinti = 0.15f },
            new Cekim { ad = "dev", kam = Dil.T("KAM 04  ·  TAKİP KAMERASI"), bas = 12.0f, son = 15.4f, konumTakip = 0, k0 = new Vector3(0.4f, 0.45f, 4.2f), k1 = new Vector3(0.6f, 0.4f, 3.4f),
                        takip = 0, takipOfset = new Vector3(0f, -0.3f, 0f), fov0 = 34f, fov1 = 30f, sarsinti = 0.3f, diyafram = 3.2f },
            // son: meydandan kutuya göz hizasında yavaş yaklaşma; kutuya yüklenen sürü tam boy, patlamada siluet
            new Cekim { ad = "kutuya", kam = Dil.T("KAM 05  ·  TRAFO HATTI"), bas = 15.4f, son = 19.2f, k0 = new Vector3(-43.6f, 2.1f, -57.8f), k1 = new Vector3(-44.0f, 2.0f, -59.4f),
                        b0 = new Vector3(-45.6f, 2.0f, -69.0f), b1 = new Vector3(-45.6f, 1.9f, -69.1f), fov0 = 44f, fov1 = 41f, sarsinti = 0.25f },
        };

        p.yazilar = new[]
        {
            new Yazi { bas = 0.9f, son = 4.2f, tur = YaziTuru.Gorev, ust = Dil.T("SAVUNMA NOKTASI"), alt = Dil.T("TRAFOLAR"), aciklama = Dil.T("ŞEHRİN SON ENERJİ HATTI") },
            new Yazi { bas = 4.8f, son = 7.9f, tur = YaziTuru.Damga, ust = Dil.T("ŞEHİR MERKEZİ"), alt = Dil.F("BÖLÜM 2  ·  FIRTINA UYARISI  ·  {0}", ZorlukEtiketi()) },
            new Yazi { bas = 8.6f, son = 11.8f, tur = YaziTuru.Vurgu, ust = Dil.T("IŞIKLAR SÖNÜYOR.") },
            // trafo patlamadan hemen önce söner, ardından karanlık
            new Yazi { bas = 15.8f, son = 18.3f, tur = YaziTuru.Vurgu, ust = Dil.T("ŞEHRİN SON IŞIĞI.") },
        };
        if (gm != null && gm.EnemyAttackPoint != null && gm.EnemyAttackPoint.Length > 0 && gm.EnemyAttackPoint[0] != null)
            Kaydir(p, gm.EnemyAttackPoint[0].transform.position - SehirEskiTrafo);
        return p;
    }
}
