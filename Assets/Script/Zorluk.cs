using System.Collections.Generic;
using UnityEngine;

// kolay / orta / zor / kâbus: dalga dosyaları (Stage_1..5) ORTA, diğerleri onun üstüne çarpan; seçim menüde, PlayerPrefs "Zorluk".
// 16.11 gece: KÂBUS (ZOR temizlenince açılır) + EK KURALLAR (PlayerPrefs "ZorlukKurallar", seviyenin üstüne biner, zaferde nişan)
public static class Zorluk
{
    public enum Seviye { Kolay = 0, Orta = 1, Zor = 2, Kabus = 3 }

    // ek kurallar bit bit; hepsi oyunu zorlaştırır, her biri zaferde kendi nişanını verir (Rekorlar)
    [System.Flags]
    public enum Kural { Yok = 0, Yalniz = 1, Kitlik = 2, Cevik = 4, CamJenerator = 8 }

    public sealed class KuralBilgisi { public Kural kural; public string ad, aciklama, nisan; }

    public static readonly KuralBilgisi[] Kurallar =
    {
        new KuralBilgisi { kural = Kural.Yalniz, ad = "YALNIZ", nisan = "YALNIZ KURT",
                           aciklama = "Yankı Protokolü kapalı: kayıt yok, hologram yok. Sahada bir tek sen varsın." },
        new KuralBilgisi { kural = Kural.Kitlik, ad = "KITLIK", nisan = "SON KURŞUN",
                           aciklama = "Kutular %40 seyrek ve %30 az dolu, başlangıç mermisi %30 az, bir bomba eksik." },
        new KuralBilgisi { kural = Kural.Cevik, ad = "ÇEVİK SÜRÜ", nisan = "KOŞUCU AVCISI",
                           aciklama = "Zombiler %15 hızlı, %15 sık doğar, aynı anda daha kalabalık." },
        new KuralBilgisi { kural = Kural.CamJenerator, ad = "CAM JENERATÖR", nisan = "CAM USTASI",
                           aciklama = "Jeneratöre vuruşlar %50 sert, onarım kiti %30 az doldurur." },
    };

    public sealed class Ayar
    {
        public string ad, aciklama;
        // kâbus gibi özel şartı olan seviyenin kısa notu (menüde açıklamanın altında)
        public string ozelKural = "";
        // menüde seviyenin rengi (düğme çerçevesi, tehdit çubukları, panel aksanı)
        public Color renk = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
        // zombi: sayı (parazit / dev ayrı), doğum aralığı, aynı anda en fazla, can, hız, savunmaya hasar
        public float adet = 1f, gucluAdet = 1f, dogumAraligi = 1f, azamiCanli = 1f, can = 1f, hiz = 1f, hasar = 1f;
        // kutular: mermi miktarı / aralığı, kit aralığı, bomba aralığı
        public float kutuMermi = 1f, kutuAraligi = 1f, kitAraligi = 1f, bombaAraligi = 1f;
        // başlangıç: mermi çarpanı, bomba farkı (ORTA 2)
        public float baslangicMermi = 1f;
        public int baslangicBomba;
        // boss canı, bombanın bossa / deve hasarı; boss %75 / %50 / %25'te kaç zombi çağırıyor, 4. sayı: yaralandıktan sonra
        // bossCagriAraligi saniyede bir kaç tane daha (son evrede bir fazla)
        public float bossCan = 1f, bossBomba = 1f, devBomba = 1f;
        public int[] bossCagri = { 2, 3, 4, 2 };
        public float bossCagriAraligi = 35f;
        // yankı gücü (oyuncunun isabetli atışının payı); YALNIZ kuralı: protokol hiç çalışmaz
        public float yanki = 0.33f;
        public bool yankiKapali;
        // balta hasar çarpanı (mermisiz silah: kolayda daha keskin, zorda daha kör), yıpranmış baltanın kırılma şansı çarpanı
        public float balta = 1f, baltaKirilma = 1f;
        // kadın zombinin tam karanlıkta kalan görünürlüğü (polis yeleği ayrıca can çarpanıyla ölçeklenir)
        public float golge = 0.15f;
        // jeneratörün dibinde ateş edince mermi hasarı çarpanı (JeneratorDestegi), yanından ayrılınca kaç sn sürer (21.11: 5 -> 8, yanına
        // gidip bir kanadı süpürüp dönecek kadar; dolum süresi JeneratorDestegi.dolumSuresi)
        public float jeneratorDestek = 1.15f, jeneratorDestekSuresi = 8f;
        // dalga arası mola (sn): mermi toplama, onarım; jeneratör onarımı (E, yanında, bir onarım kiti harcar): kit başına en çok eklenen
        // oran, süresi (sn), aynı jeneratörde tekrar için bekleme (sn; 0 = yok, kit zaten sınırlıyor)
        public float dalgaArasi = 24f, onarimMiktari = 0.30f, onarimSuresi = 3.2f, onarimBeklemesi = 0f;
        // şebeke: jeneratör gücünün bu üssü kadar lamba yanar (1 = doğrusal; kâbusta 1.4: yarı hasarda lambaların %38'i)
        public float sebekeEgrisi = 1f;
        // KAFA AVI (kâbus): kafadan öldüren atış bu kadar keleş mermisi iade eder (silaha göre şarjör oranıyla); 0 = yok
        public int kafaAvi;

        public Ayar Kopya()
        {
            var k = (Ayar)MemberwiseClone();
            k.bossCagri = (int[])bossCagri.Clone();
            return k;
        }
    }

    // 04.11 akşam: kullanıcı ZOR'u "çok rahat" geçti -> hepsi sertleşti (eski ZOR ≈ yeni KOLAY-ORTA arası); sayılar _Yedek_Kod\Arac_04_11_zorluk\sim
    // 13.11: bot denemesi (Arac_13_11_bolge_kutu\DengeBot): güçlü bot KOLAY'ı bile bitiremiyordu (jeneratöre vuran zombi barı saniyede
    // ~%2 eritiyor, 5. dalgada mermi bitiyordu) -> KOLAY gerçekten kolay; ORTA'da savunma hasarı biraz indi (bombacı asker eklendi); ZOR aynı
    // 16.11 gece: KÂBUS = ZOR'un bir kademe üstü, molası yok gibi, onarım yarım, yankı silik; ZOR'u bitirene açılır
    static readonly Ayar[] Tablo =
    {
        new Ayar
        {
            ad = "KOLAY", aciklama = "Daha az ve daha zayıf zombi, bol mermi ve kit, güçlü yankı. Hikâyeyi görmek için.",
            renk = new Color32(0x7F, 0xD9, 0x9A, 0xFF),
            adet = 0.75f, gucluAdet = 0.6f, dogumAraligi = 1.3f, azamiCanli = 0.8f, can = 0.8f, hiz = 0.95f, hasar = 0.55f,
            kutuMermi = 1.45f, kutuAraligi = 0.75f, kitAraligi = 0.75f, bombaAraligi = 0.75f,
            baslangicMermi = 1.35f, baslangicBomba = 2, bossCan = 0.6f, bossBomba = 1.6f, devBomba = 1.3f, bossCagri = new[] { 1, 1, 2, 1 }, bossCagriAraligi = 45f,
            yanki = 0.45f, balta = 1.25f, baltaKirilma = 0.6f, golge = 0.3f, jeneratorDestek = 1.2f, jeneratorDestekSuresi = 10f,
            dalgaArasi = 30f, onarimMiktari = 0.40f, onarimSuresi = 2.6f, onarimBeklemesi = 0f,
        },
        new Ayar
        {
            ad = "ORTA", aciklama = "Asıl deneyim: kalabalık dalgalar, kıt kaynak, sürüsünü çağıran öfkeli boss.",
            renk = new Color32(0xFF, 0xAF, 0x1F, 0xFF),
            hasar = 0.85f,
        },
        new Ayar
        {
            ad = "ZOR", aciklama = "Daha kalabalık ve hızlı sürü, kıt mermi, zayıf yankı, boss durmadan sürü çağırır. Hata affetmez.",
            renk = new Color32(0xFF, 0x6A, 0x3D, 0xFF),
            adet = 1.25f, gucluAdet = 1.35f, dogumAraligi = 0.8f, azamiCanli = 1.3f, can = 1.15f, hiz = 1.08f, hasar = 1.25f,
            kutuMermi = 0.8f, kutuAraligi = 1.2f, kitAraligi = 1.3f, bombaAraligi = 1.3f,
            baslangicMermi = 0.8f, bossCan = 1.35f, bossBomba = 0.8f, bossCagri = new[] { 4, 5, 6, 3 }, bossCagriAraligi = 20f,
            yanki = 0.25f, balta = 0.85f, baltaKirilma = 1.5f, golge = 0.08f, jeneratorDestek = 1.1f, jeneratorDestekSuresi = 6f,
            dalgaArasi = 16f, onarimMiktari = 0.22f, onarimSuresi = 3.8f, onarimBeklemesi = 0f,
        },
        // 16.11 gece 2: bütçe (Arac_16_11_menu\butce_zorluk.py): ikmal / can oranı ZOR'un ~%83'ü (ilk taslak %66 idi, kazanılamazdı),
        // savunma baskısı ZOR x1.35; KAFA AVI kafadan vuran oyuncuya mermiyi geri verir -> kazanılabilir ama ZOR'dan az olasılıkla
        new Ayar
        {
            ad = "KÂBUS", aciklama = "Sürü daha kalabalık ve dayanıklı, kutular seyrek, yankı silik, boss hiç susmaz. Kafaya nişan alan hayatta kalır.",
            ozelKural = "KAFA AVI: kafadan öldüren atış mermi iade eder (keleş +3). Mola 12 sn, onarım kiti %18, lambalar erken söner.",
            renk = new Color32(0xE0, 0x29, 0x4A, 0xFF),
            adet = 1.4f, gucluAdet = 1.5f, dogumAraligi = 0.75f, azamiCanli = 1.4f, can = 1.25f, hiz = 1.12f, hasar = 1.4f,
            kutuMermi = 0.75f, kutuAraligi = 1.3f, kitAraligi = 1.4f, bombaAraligi = 1.4f,
            baslangicMermi = 0.75f, baslangicBomba = 0, bossCan = 1.5f, bossBomba = 0.8f, devBomba = 0.9f, bossCagri = new[] { 4, 6, 7, 3 }, bossCagriAraligi = 18f,
            yanki = 0.2f, balta = 0.8f, baltaKirilma = 1.75f, golge = 0.05f, jeneratorDestek = 1.1f, jeneratorDestekSuresi = 5f,
            dalgaArasi = 12f, onarimMiktari = 0.18f, onarimSuresi = 4f, onarimBeklemesi = 0f, sebekeEgrisi = 1.4f, kafaAvi = 3,
        },
    };

    const string Anahtar = "Zorluk", KuralAnahtari = "ZorlukKurallar";

    // kâbus açık değilse kayıtta kâbus yazsa bile ZOR
    public static Seviye Secili
    {
        get
        {
            var s = (Seviye)Mathf.Clamp(PlayerPrefs.GetInt(Anahtar, (int)Seviye.Orta), 0, Tablo.Length - 1);
            return s == Seviye.Kabus && !KabusAcik ? Seviye.Zor : s;
        }
        set { PlayerPrefs.SetInt(Anahtar, (int)value); PlayerPrefs.Save(); }
    }

    public static Kural SeciliKurallar
    {
        get => (Kural)PlayerPrefs.GetInt(KuralAnahtari, 0);
        set { PlayerPrefs.SetInt(KuralAnahtari, (int)value); PlayerPrefs.Save(); }
    }

    public static bool KuralAcik(Kural k) => (SeciliKurallar & k) != 0;
    public static void KuralDegistir(Kural k) => SeciliKurallar ^= k;

    // kâbus: herhangi bir haritada ZOR temizlenince
    public static bool KabusAcik => Rekorlar.Zafer("KarantinaSokagi", Seviye.Zor) + Rekorlar.Zafer("SampleScene", Seviye.Zor) > 0;
    public static bool Kilitli(Seviye s) => s == Seviye.Kabus && !KabusAcik;

    // menüde önerilen: hiç zafer yoksa KOLAY, yoksa temizlenen en yüksek seviyenin bir üstü
    public static Seviye Onerilen
    {
        get
        {
            int enYuksek = -1;
            for (int i = 0; i < Tablo.Length; i++)
                if (Rekorlar.Zafer("KarantinaSokagi", (Seviye)i) + Rekorlar.Zafer("SampleScene", (Seviye)i) > 0) enYuksek = i;
            if (enYuksek < 0) return Seviye.Kolay;
            return (Seviye)Mathf.Min(enYuksek + 1, KabusAcik ? (int)Seviye.Kabus : (int)Seviye.Zor);
        }
    }

    // seçili seviye + ek kurallar birleşik (aynı seçim için bir kez hesaplanır)
    static Ayar birlesik;
    static Seviye birlesikSeviye;
    static Kural birlesikKural = (Kural)(-1);

    public static Ayar Simdiki
    {
        get
        {
            Seviye s = Secili;
            Kural k = SeciliKurallar;
            if (birlesik == null || birlesikSeviye != s || birlesikKural != k)
            {
                birlesik = Birlestir(Tablo[(int)s], k);
                birlesikSeviye = s;
                birlesikKural = k;
            }
            return birlesik;
        }
    }

    public static Ayar Al(Seviye s) => Tablo[Mathf.Clamp((int)s, 0, Tablo.Length - 1)];
    public static Ayar Al(Seviye s, Kural k) => Birlestir(Al(s), k);
    public static int Sayi => Tablo.Length;

    // bitiş paneli / giriş damgası: "KÂBUS +YALNIZ +KITLIK"
    public static string Etiket
    {
        get
        {
            string e = Simdiki.ad;
            Kural k = SeciliKurallar;
            foreach (var kb in Kurallar) if ((k & kb.kural) != 0) e += " +" + kb.ad;
            return e;
        }
    }

    static Ayar Birlestir(Ayar taban, Kural k)
    {
        if (k == Kural.Yok) return taban;
        Ayar a = taban.Kopya();
        if ((k & Kural.Yalniz) != 0) { a.yankiKapali = true; a.yanki = 0f; }
        if ((k & Kural.Kitlik) != 0)
        {
            a.kutuMermi *= 0.7f; a.kutuAraligi *= 1.4f; a.kitAraligi *= 1.4f; a.bombaAraligi *= 1.4f;
            a.baslangicMermi *= 0.7f; a.baslangicBomba -= 1;
        }
        if ((k & Kural.Cevik) != 0) { a.hiz *= 1.15f; a.dogumAraligi *= 0.85f; a.azamiCanli *= 1.15f; }
        if ((k & Kural.CamJenerator) != 0) { a.hasar *= 1.5f; a.onarimMiktari *= 0.7f; }
        return a;
    }

    // dalgadaki tür sayısı; tür hiç yok olmasın
    public static int Adet(int n, bool guclu)
    {
        if (n <= 0) return 0;
        Ayar a = Simdiki;
        return Mathf.Max(1, Mathf.RoundToInt(n * (guclu ? a.gucluAdet : a.adet)));
    }

    // menüdeki ölçüm çubukları (0-5 dilim): ilk üçü tehdit (çok = zor), son üçü destek (çok = kolay); hepsi ORTA'ya göre
    public struct Olcum { public int suru, guc, boss, kaynak, yanki, mola; }

    public static Olcum Olc(Ayar a)
    {
        Ayar o = Tablo[(int)Seviye.Orta];
        float Geo(params float[] x) { float t = 0f; foreach (float v in x) t += Mathf.Log(Mathf.Max(0.0001f, v)); return Mathf.Exp(t / x.Length); }
        int Dilim(float oran) => oran <= 0.0001f ? 0 : Mathf.Clamp(Mathf.RoundToInt(3f + 3f * Mathf.Log(oran, 2f)), 1, 5);
        int Cagri(Ayar x) { int t = 0; foreach (int c in x.bossCagri) t += c; return Mathf.Max(1, t); }
        return new Olcum
        {
            suru = Dilim(Geo(a.adet, a.gucluAdet, 1f / a.dogumAraligi, a.azamiCanli)),
            guc = Dilim(Geo(a.can, a.hiz, a.hasar / o.hasar)),
            boss = Dilim(Geo(a.bossCan, (float)Cagri(a) / Cagri(o), o.bossCagriAraligi / a.bossCagriAraligi, 1f / a.bossBomba)),
            kaynak = Dilim(Geo(a.kutuMermi, 1f / a.kutuAraligi, 1f / a.kitAraligi, a.baslangicMermi, (3f + a.baslangicBomba) / 3f)),
            yanki = a.yankiKapali ? 0 : Dilim(a.yanki / o.yanki),
            mola = Dilim(Geo(a.dalgaArasi / o.dalgaArasi, a.onarimMiktari / o.onarimMiktari, (a.jeneratorDestek - 1f) / (o.jeneratorDestek - 1f))),
        };
    }
}
