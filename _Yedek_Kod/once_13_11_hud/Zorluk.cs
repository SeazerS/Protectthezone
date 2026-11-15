using UnityEngine;

// kolay / orta / zor: dalga dosyaları (Stage_1..5) ORTA, diğerleri onun üstüne çarpan; seçim menüde, PlayerPrefs "Zorluk"
public static class Zorluk
{
    public enum Seviye { Kolay = 0, Orta = 1, Zor = 2 }

    public sealed class Ayar
    {
        public string ad, aciklama;
        // zombi: sayı (parazit / dev ayrı), doğum aralığı, aynı anda en fazla, can, hız, savunmaya hasar
        public float adet = 1f, gucluAdet = 1f, dogumAraligi = 1f, azamiCanli = 1f, can = 1f, hiz = 1f, hasar = 1f;
        // kutular: mermi miktarı / aralığı, kit aralığı / onarımı, bomba aralığı
        public float kutuMermi = 1f, kutuAraligi = 1f, kitAraligi = 1f, kitOnarimi = 1f, bombaAraligi = 1f;
        // başlangıç: mermi çarpanı, bomba farkı (ORTA 2)
        public float baslangicMermi = 1f;
        public int baslangicBomba;
        // boss canı, bombanın bossa / deve hasarı, boss %50 ve %25'te kaç zombi çağırıyor, son evrede 15 sn'de bir kaç tane daha
        public float bossCan = 1f, bossBomba = 1f, devBomba = 1f;
        public int[] bossCagri = { 3, 4, 0 };
        // yankı gücü (oyuncunun isabetli atışının payı), dalga geçişi onarımı
        public float yanki = 0.33f, onarim = 1f;
        // balta hasar çarpanı (mermisiz silah: kolayda daha keskin, zorda daha kör)
        public float balta = 1f;
        // dalga arası mola (sn): mermi toplama, onarım; jeneratör onarımı (E, yanında): çubuğa eklenen oran, süresi (sn), aynı jeneratörde tekrar için bekleme (sn)
        public float dalgaArasi = 24f, onarimMiktari = 0.30f, onarimSuresi = 3.2f, onarimBeklemesi = 30f;
    }

    // 04.11 akşam: kullanıcı ZOR'u "çok rahat" geçti -> hepsi sertleşti (eski ZOR ≈ yeni KOLAY-ORTA arası); sayılar _Yedek_Kod\Arac_04_11_zorluk\sim
    // 13.11: bot denemesi (Arac_13_11_bolge_kutu\DengeBot): güçlü bot KOLAY'ı bile bitiremiyordu (jeneratöre vuran zombi barı saniyede
    // ~%2 eritiyor, 5. dalgada mermi bitiyordu) -> KOLAY gerçekten kolay; ORTA'da savunma hasarı biraz indi (bombacı asker eklendi); ZOR aynı
    static readonly Ayar[] Tablo =
    {
        new Ayar
        {
            ad = "KOLAY", aciklama = "Daha az ve daha zayıf zombi, bol mermi ve kit, güçlü yankı. Hikâyeyi görmek için.",
            adet = 0.75f, gucluAdet = 0.6f, dogumAraligi = 1.3f, azamiCanli = 0.8f, can = 0.8f, hiz = 0.95f, hasar = 0.55f,
            kutuMermi = 1.45f, kutuAraligi = 0.75f, kitAraligi = 0.75f, kitOnarimi = 1.4f, bombaAraligi = 0.75f,
            baslangicMermi = 1.35f, baslangicBomba = 2, bossCan = 0.6f, bossBomba = 1.6f, devBomba = 1.3f, bossCagri = new[] { 1, 1, 0 },
            yanki = 0.45f, onarim = 1.5f, balta = 1.25f,
            dalgaArasi = 30f, onarimMiktari = 0.40f, onarimSuresi = 2.6f, onarimBeklemesi = 20f,
        },
        new Ayar
        {
            ad = "ORTA", aciklama = "Asıl deneyim: kalabalık dalgalar, kıt kaynak, sürüsünü çağıran öfkeli boss.",
            hasar = 0.85f,
        },
        new Ayar
        {
            ad = "ZOR", aciklama = "Daha kalabalık ve hızlı sürü, kıt mermi, zayıf yankı, boss durmadan sürü çağırır. Hata affetmez.",
            adet = 1.25f, gucluAdet = 1.35f, dogumAraligi = 0.8f, azamiCanli = 1.3f, can = 1.15f, hiz = 1.08f, hasar = 1.25f,
            kutuMermi = 0.8f, kutuAraligi = 1.2f, kitAraligi = 1.3f, kitOnarimi = 0.8f, bombaAraligi = 1.3f,
            baslangicMermi = 0.8f, bossCan = 1.35f, bossBomba = 0.8f, bossCagri = new[] { 5, 6, 2 },
            yanki = 0.25f, onarim = 0.6f, balta = 0.85f,
            dalgaArasi = 16f, onarimMiktari = 0.22f, onarimSuresi = 3.8f, onarimBeklemesi = 45f,
        },
    };

    const string Anahtar = "Zorluk";

    public static Seviye Secili
    {
        get => (Seviye)Mathf.Clamp(PlayerPrefs.GetInt(Anahtar, (int)Seviye.Orta), 0, Tablo.Length - 1);
        set { PlayerPrefs.SetInt(Anahtar, (int)value); PlayerPrefs.Save(); }
    }

    public static Ayar Simdiki => Tablo[(int)Secili];
    public static Ayar Al(Seviye s) => Tablo[Mathf.Clamp((int)s, 0, Tablo.Length - 1)];
    public static int Sayi => Tablo.Length;

    // dalgadaki tür sayısı; tür hiç yok olmasın
    public static int Adet(int n, bool guclu)
    {
        if (n <= 0) return 0;
        Ayar a = Simdiki;
        return Mathf.Max(1, Mathf.RoundToInt(n * (guclu ? a.gucluAdet : a.adet)));
    }
}
