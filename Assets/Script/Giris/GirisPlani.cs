using UnityEngine;
using UnityEngine.SceneManagement;

// giriş sahnesinin çekimleri, yazıları ve zombileri; harita başına bir plan
public class GirisPlani
{
    public enum Hareket { Dogrusal, Yumusak, IkiYonlu }
    public enum YaziTuru { Damga, Gorev, Vurgu }

    public class Cekim
    {
        public string ad;
        public float bas, son;
        public Vector3 k0, k1, b0, b1;
        public float fov0 = 40f, fov1 = 40f;
        // >= 0 ise bakış noktası bu zombinin başı (+ ofset)
        public int takip = -1;
        public Vector3 takipOfset;
        public float sarsinti = 0.25f;
        public Hareket hareket = Hareket.IkiYonlu;
        // 0 = alan derinliği kapalı; odak 0 = bakış mesafesi
        public float diyafram;
        public float odak0, odak1;
        public float yatma0, yatma1;
    }

    public class Yazi
    {
        public float bas, son;
        public YaziTuru tur;
        public string ust, alt;
    }

    public class Aktor
    {
        public string tur;
        public int hedef;
        public float kalan;
        public float yan;
        public float hiz = 1.2f;
        public bool ciglikci;
        // çığlıkçı bu kadar metre kala durur
        public float ciglikKalan = 8f;
    }

    public string yer;
    public Vector3 yolBasi;
    public int[] hedefler;
    public Cekim[] cekimler;
    public Yazi[] yazilar;
    public Aktor[] aktorler;
    public float ciglikAni, kosAni, kesAni, devirAni;
    public float kosHizi = 3.4f;
    public float varisYani = 0.6f;
    // kameranın arkasından gelen yumuşak dolgu ışığı: güç ve yön (derece, 0 = kuzey)
    public float dolgu = 0.28f, dolguYonu = 0f;
    // vuruşlarda jeneratörün önünü turuncu aydınlatan titrek ışık (0 = yok)
    public float vurusIsigi = 6f, vurusIsigiBas = 15.6f;

    public static bool Var()
    {
        string ad = SceneManager.GetActiveScene().name;
        return ad == "KarantinaSokagi" || ad == "SampleScene";
    }

    public static GirisPlani Al(GameManager gm)
    {
        switch (SceneManager.GetActiveScene().name)
        {
            case "KarantinaSokagi": return Karantina();
            case "SampleScene": return Sehir();
        }
        return null;
    }

    static Aktor Z(string tur, float kalan, float yan, float hiz = 1.2f, int hedef = 0)
    {
        return new Aktor { tur = tur, kalan = kalan, yan = yan, hiz = hiz, hedef = hedef };
    }

    // iki haritada da aynı kalabalık: 0 çığlıkçı, 1 polis (yan çekimde takip), geri kalanı sırayla
    static Aktor[] Kalabalik(bool ikiHedef)
    {
        int h = ikiHedef ? 1 : 0;
        return new[]
        {
            new Aktor { tur = "Girlscout", yan = -0.3f, hiz = 1.2f, ciglikci = true, hedef = 0 },
            Z("copzombie", 25f, 1.6f), Z("Warzombie", 27.5f, -1.8f, 1.15f, h), Z("Zombiegirl", 29f, 0.8f, 1.3f, h),
            Z("Girlscout", 31f, -2.3f), Z("copzombie", 33f, 2.2f, 1.1f, h), Z("Warzombie", 35f, -0.6f), Z("Zombiegirl", 36.5f, 1.3f, 1.3f, h),
            Z("Pumpkinhulk", 40f, 0.2f, 1.1f), Z("copzombie", 42f, -2f, 1.2f, h), Z("Girlscout", 43.5f, 2.4f), Z("Warzombie", 46f, -1f, 1.2f, h),
            Z("Zombiegirl", 48f, 1.2f, 1.3f), Z("copzombie", 51f, -2.2f, 1.2f, h), Z("Warzombie", 54f, 0.4f),
        };
    }

    static GirisPlani Karantina()
    {
        var p = new GirisPlani
        {
            yer = "KARANTİNA SOKAĞI",
            yolBasi = new Vector3(2f, 0f, 44f),
            hedefler = new[] { 0, 1 },
            ciglikAni = 12.3f,
            kosAni = 13.6f,
            kesAni = 19.2f,
            devirAni = 21.8f,
            varisYani = 0.6f,
            aktorler = Kalabalik(true),
        };

        p.cekimler = new[]
        {
            new Cekim { ad = "isik", bas = 0f, son = 4.4f, k0 = new Vector3(2.95f, 1.15f, -50.9f), k1 = new Vector3(2.4f, 1.8f, -53.2f),
                        b0 = new Vector3(2.5f, 0.95f, -48.8f), b1 = new Vector3(0.6f, 1.9f, -30f), fov0 = 30f, fov1 = 38f,
                        sarsinti = 0.2f, diyafram = 2.8f, odak0 = 2.2f, odak1 = 34f },
            new Cekim { ad = "yan", bas = 4.4f, son = 8.0f, k0 = new Vector3(-6.5f, 1.35f, -27f), k1 = new Vector3(-6.3f, 1.35f, -30.5f),
                        takip = 1, takipOfset = new Vector3(0f, -0.35f, 0f), fov0 = 28f, fov1 = 28f,
                        sarsinti = 0.3f, hareket = Hareket.Yumusak, diyafram = 4f },
            new Cekim { ad = "kalabalik", bas = 8.0f, son = 12.0f, k0 = new Vector3(-0.8f, 1.1f, -52.2f), k1 = new Vector3(0.9f, 1.15f, -51.4f),
                        b0 = new Vector3(1.0f, 1.5f, -22f), b1 = new Vector3(0.6f, 1.5f, -22f), fov0 = 24f, fov1 = 28f, sarsinti = 0.15f },
            new Cekim { ad = "ciglik", bas = 12.0f, son = 15.4f, k0 = new Vector3(-0.9f, 1.15f, -45.3f), k1 = new Vector3(-0.9f, 1.2f, -44.7f),
                        takip = 0, takipOfset = new Vector3(0f, -0.05f, 0f), fov0 = 28f, fov1 = 21f,
                        sarsinti = 0.3f, diyafram = 2.8f },
            new Cekim { ad = "vurus", bas = 15.4f, son = 19.2f, k0 = new Vector3(-1.7f, 1.2f, -51.9f), k1 = new Vector3(-1.2f, 1.1f, -51.0f),
                        b0 = new Vector3(-2.5f, 1.05f, -46.3f), b1 = new Vector3(-2.5f, 1.1f, -47.2f), fov0 = 36f, fov1 = 32f, sarsinti = 0.4f,
                        diyafram = 4f },
        };

        p.yazilar = new[]
        {
            new Yazi { bas = 0.9f, son = 4.0f, tur = YaziTuru.Gorev, ust = "SAVUNMA NOKTASI", alt = "JENERATÖR" },
            new Yazi { bas = 4.8f, son = 7.8f, tur = YaziTuru.Damga, ust = "KARANTİNA SOKAĞI" },
            new Yazi { bas = 8.6f, son = 11.8f, tur = YaziTuru.Vurgu, ust = "ONLAR GELİYOR." },
        };
        return p;
    }

    static GirisPlani Sehir()
    {
        var p = new GirisPlani
        {
            yer = "ŞEHİR MERKEZİ",
            yolBasi = new Vector3(-14f, 0f, 36f),
            hedefler = new[] { 0 },
            ciglikAni = 12.3f,
            kosAni = 13.6f,
            kesAni = 19.2f,
            devirAni = 21.8f,
            varisYani = 2.4f,
            dolgu = 0.4f,
            vurusIsigi = 14f,
            aktorler = Kalabalik(false),
        };

        p.cekimler = new[]
        {
            new Cekim { ad = "kutu", bas = 0f, son = 4.4f, k0 = new Vector3(-46.0f, 0.5f, -66.2f), k1 = new Vector3(-47.3f, 1.0f, -65.3f),
                        b0 = new Vector3(-45.4f, 4.9f, -70.3f), b1 = new Vector3(-45.5f, 4.2f, -70.3f), fov0 = 50f, fov1 = 46f,
                        sarsinti = 0.2f },
            new Cekim { ad = "yan", bas = 4.4f, son = 8.0f, k0 = new Vector3(-26.5f, 1.4f, -54f), k1 = new Vector3(-27f, 1.4f, -57f),
                        takip = 1, takipOfset = new Vector3(0f, -0.35f, 0f), fov0 = 28f, fov1 = 28f,
                        sarsinti = 0.3f, hareket = Hareket.Yumusak, diyafram = 4f },
            new Cekim { ad = "kalabalik", bas = 8.0f, son = 12.0f, k0 = new Vector3(-31.0f, 1.5f, -66.5f), k1 = new Vector3(-30.4f, 1.55f, -65.9f),
                        b0 = new Vector3(-32.5f, 1.6f, -40f), b1 = new Vector3(-32.5f, 1.6f, -40f), fov0 = 26f, fov1 = 30f, sarsinti = 0.15f },
            new Cekim { ad = "ciglik", bas = 12.0f, son = 15.4f, k0 = new Vector3(-44.0f, 1.3f, -66.2f), k1 = new Vector3(-43.6f, 1.3f, -65.6f),
                        takip = 0, takipOfset = new Vector3(0f, -0.05f, 0f), fov0 = 28f, fov1 = 21f,
                        sarsinti = 0.3f, diyafram = 2.8f },
            new Cekim { ad = "vurus", bas = 15.4f, son = 19.2f, k0 = new Vector3(-39.5f, 1.8f, -60.0f), k1 = new Vector3(-38.9f, 1.7f, -60.8f),
                        b0 = new Vector3(-45f, 1.4f, -68.6f), b1 = new Vector3(-45f, 1.4f, -68.6f), fov0 = 40f, fov1 = 36f, sarsinti = 0.4f,
                        diyafram = 4f },
        };

        p.yazilar = new[]
        {
            new Yazi { bas = 0.9f, son = 4.0f, tur = YaziTuru.Gorev, ust = "SAVUNMA NOKTASI", alt = "ELEKTRİK KUTUSU" },
            new Yazi { bas = 4.8f, son = 7.8f, tur = YaziTuru.Damga, ust = "ŞEHİR MERKEZİ" },
            new Yazi { bas = 8.6f, son = 11.8f, tur = YaziTuru.Vurgu, ust = "ONLAR GELİYOR." },
        };
        return p;
    }
}
