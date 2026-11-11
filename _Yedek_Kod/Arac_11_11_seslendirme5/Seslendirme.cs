using System.Collections.Generic;
using UnityEngine;

// seslendirme: komuta telsizi (dalga, savunma, boss, yankı) ve seri spikeri. komuta satırları sırayla çalar, üst üste binmez.
// spiker kendi kanalında: yeni seri basamağı çalan duyuruyu hemen keser, hiç düşmez; komuta o sırada kısılır.
// klipler Resources/Seslendirme/<ad>.wav, alt yazı HUD'da
public class Seslendirme : MonoBehaviour
{
    // Dusuk: ek spiker satırı (kafadan, uzak atış), kanal doluysa düşer. Normal / Yuksek: komuta, sırasını bekler. Acil: çalan komutayı keser
    public const int Dusuk = 0, Normal = 1, Yuksek = 2, Acil = 3;
    // ayarlardan kapatılabilsin diye; kalıcı yazmayı ayar ekranı Kaydet'te yapar
    static int acik = -1;
    public static bool Kapali
    {
        get { if (acik < 0) acik = PlayerPrefs.GetInt("Seslendirme", 1); return acik == 0; }
        set
        {
            acik = value ? 0 : 1;
            if (value) Sustur();
        }
    }
    // test: ne zaman ne söylendi
    public static event System.Action<string> Soylendi;

    class Satir { public string ad; public int oncelik; public float zaman; public float ses; }

    static readonly Dictionary<string, string> Altyazilar = new Dictionary<string, string>
    {
        { "baslangic", "Komuta konuşuyor. Sürü yaklaşıyor. Jeneratörler düşerse, bölge düşer. Hattı tut, asker." },
        { "dalga_1", "Birinci dalga. İlk temas. Savunma hattını tut." },
        { "dalga_2", "İkinci dalga. Karantina ihlali. Daha kalabalıklar, daha hızlılar." },
        { "dalga_3", "Üçüncü dalga. Parazit salgını. Koşucular geliyor, önce onları indir." },
        { "dalga_4", "Dördüncü dalga. Kızıl alarm. Dev zombi geliyor, bombanı hazırla." },
        { "dalga_5", "Son dalga. Cellat sahada. Her şeyini ver, asker." },
        { "temiz_1", "Dalga temizlendi. Nefes al, kutuları topla." },
        { "temiz_2", "Bölge temiz. İyi iş. Hazırlan, sıradaki geliyor." },
        { "temiz_3", "Ortalık sakin. Mermini say, savunmayı onar." },
        { "savunma_kritik", "Savunma kritik! Jeneratörü onar, hemen!" },
        { "savunma_onarildi", "Savunma onarıldı. Devam et." },
        { "boss_ofke", "Dikkat! Cellat öfkelendi. Daha sert vuruyor." },
        { "boss_songuc", "Cellat çıldırdı! Son gücünü topluyor. Durdur onu!" },
        { "boss_suru", "Sürü çağırdı. Arkanı kolla!" },
        { "boss_yenildi", "Cellat yere düştü. Başardın, asker." },
        { "yanki_dogus", "Yankı protokolü devrede. Önceki halin sahada, yanında savaşıyor." },
        { "yanki_kayip", "Kayıp yankı geri döndü. Kaybettiğin deneme seninle. Bu sefer daha iyisini kaydet." },
        { "yanki_rezonans", "Rezonans kuruldu. Yankın güçlendi." },
        { "kaybettin", "Savunma düştü. Bölge kaybedildi." },
        { "kazandin", "Bölge temizlendi. Harika iş, asker. Komuta çıkıyor." },
    };

    static Seslendirme ornek;
    AudioSource kaynak;
    // spiker: iki kaynak art arda, eskisi kısa sönüp yenisi girsin (ani kesmede çıt olur)
    readonly AudioSource[] duyuru = new AudioSource[2];
    int duyuruSira;
    float duyuruBitis;
    readonly List<Satir> sira = new List<Satir>();
    readonly Dictionary<string, AudioClip> klipler = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, float> sonCalma = new Dictionary<string, float>();
    Satir calan;
    float calanBitis, sonBitis = -10f;
    const float Aralik = 0.35f, DuyuruKisma = 0.35f, DuyuruSonme = 14f;
    // klip süresi / satır arası bu saatle ölçülür (duraklatmada da akar); test ses kapalıyken kare zamanını veriyor
    public static System.Func<float> Saat = () => Time.unscaledTime;

    static Seslendirme Ornek()
    {
        if (ornek != null) return ornek;
        var go = new GameObject("Seslendirme");
        ornek = go.AddComponent<Seslendirme>();
        return ornek;
    }

    void Awake()
    {
        if (ornek != null && ornek != this) { Destroy(gameObject); return; }
        ornek = this;
        var k = SesKutuphanesi.Al();
        kaynak = KaynakKur(k);
        for (int i = 0; i < duyuru.Length; i++) duyuru[i] = KaynakKur(k);
    }

    AudioSource KaynakKur(SesKutuphanesi k)
    {
        var a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        a.priority = 0;
        if (k != null) a.outputAudioMixerGroup = k.efektGrubu;
        return a;
    }

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
    }

    // ad: Resources/Seslendirme/<ad>; gecikme oyun saatiyle (duraklatmada bekler); bekleme: aynı satır bu kadar sn içinde tekrar etmez
    public static void Soyle(string ad, int oncelik = Normal, float gecikme = 0f, float bekleme = 0f, float ses = 1f)
    {
        if (Kapali || string.IsNullOrEmpty(ad)) return;
        var s = Ornek();
        if (bekleme > 0f && s.sonCalma.TryGetValue(ad, out float t) && Time.time - t < bekleme) return;
        // ek spiker satırı: kanal boşsa şimdi, değilse hiç (kuyrukta bayatlamasın)
        if (oncelik == Dusuk)
        {
            if (!s.DuyuruBos() || s.KomutaCaliyor()) return;
            s.sonCalma[ad] = Time.time;
            s.DuyuruCal(ad, ses);
            return;
        }
        s.sonCalma[ad] = Time.time;
        s.sira.Add(new Satir { ad = ad, oncelik = oncelik, zaman = Time.time + gecikme, ses = ses });
    }

    // seri basamağı: hemen çalar, çalan spiker satırını keser; hiçbir koşulda düşmez
    public static void Duyur(string ad, float ses = 1f)
    {
        if (Kapali || string.IsNullOrEmpty(ad)) return;
        var s = Ornek();
        s.sonCalma[ad] = Time.time;
        s.DuyuruCal(ad, ses);
    }

    // sahne bitiyor: kuyruk ve çalan sussun
    public static void Sustur()
    {
        if (ornek == null) return;
        ornek.sira.Clear();
        if (ornek.kaynak != null) ornek.kaynak.Stop();
        foreach (var a in ornek.duyuru) if (a != null) a.Stop();
        ornek.calan = null;
        ornek.duyuruBitis = -10f;
    }

    public static bool Caliyor => ornek != null && (ornek.calan != null || !ornek.DuyuruBos());

    bool KomutaCaliyor() => calan != null && (kaynak.isPlaying || Saat() < calanBitis);
    bool DuyuruBos() => Saat() >= duyuruBitis && !duyuru[0].isPlaying && !duyuru[1].isPlaying;

    void DuyuruCal(string ad, float ses)
    {
        AudioClip klip = Klip(ad);
        if (klip == null) return;
        // çalan varsa Update'te sönerek susar, yeni klip diğer kaynakta başlar
        duyuruSira = 1 - duyuruSira;
        AudioSource a = duyuru[duyuruSira];
        a.Stop();
        a.clip = klip;
        a.volume = ses;
        a.pitch = 1f;
        a.Play();
        duyuruBitis = Saat() + klip.length + 0.05f;
        Soylendi?.Invoke(ad);
    }

    void Update()
    {
        float simdi = Saat();
        DuyuruGuncelle(simdi);

        // ses kapalıyken (test) isPlaying hep false: klip süresiyle de bekle
        bool caliyor = calan != null && (kaynak.isPlaying || simdi < calanBitis);
        if (calan != null && !caliyor) { calan = null; sonBitis = simdi; }

        Satir aday = null;
        int yer = -1;
        for (int i = 0; i < sira.Count; i++)
        {
            if (sira[i].zaman > Time.time) continue;
            if (aday == null || sira[i].oncelik > aday.oncelik) { aday = sira[i]; yer = i; }
        }
        if (aday == null) return;

        if (caliyor)
        {
            // acil satır çalanı keser
            if (aday.oncelik >= Acil && calan.oncelik < Acil) { kaynak.Stop(); calan = null; }
            else return;
        }
        else if (aday.oncelik < Acil && simdi - sonBitis < Aralik) return;   // acil satır nefes payı beklemez

        sira.RemoveAt(yer);
        Cal(aday);
    }

    // spiker konuşurken komuta kısılır (acil uyarı kısılmaz); eski spiker kaynağı kısa sönüp durur
    void DuyuruGuncelle(float simdi)
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < duyuru.Length; i++)
        {
            AudioSource a = duyuru[i];
            if (i == duyuruSira || !a.isPlaying) continue;
            a.volume = Mathf.MoveTowards(a.volume, 0f, dt * DuyuruSonme);
            if (a.volume <= 0.01f) a.Stop();
        }
        if (calan == null || kaynak == null) return;
        bool kis = !DuyuruBos() && calan.oncelik < Acil;
        float hedef = calan.ses * (kis ? DuyuruKisma : 1f);
        kaynak.volume = Mathf.MoveTowards(kaynak.volume, hedef, dt * 4f);
    }

    void Cal(Satir s)
    {
        AudioClip klip = Klip(s.ad);
        if (klip == null) return;
        kaynak.clip = klip;
        kaynak.volume = s.ses * (!DuyuruBos() && s.oncelik < Acil ? DuyuruKisma : 1f);
        kaynak.pitch = 1f;
        kaynak.Play();
        calan = s;
        calanBitis = Saat() + klip.length + 0.05f;
        Soylendi?.Invoke(s.ad);
        if (Altyazilar.TryGetValue(s.ad, out string yazi) && GameManager.Instance != null && GameManager.Instance.Hud != null)
            GameManager.Instance.Hud.Altyazi(yazi, klip.length + 0.5f);
    }

    AudioClip Klip(string ad)
    {
        if (klipler.TryGetValue(ad, out AudioClip k)) return k;
        k = Resources.Load<AudioClip>("Seslendirme/" + ad);
        if (k == null) Debug.LogWarning("Seslendirme klibi yok: " + ad);
        klipler[ad] = k;
        return k;
    }
}
