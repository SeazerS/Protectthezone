using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// baltayı tutan kollar: animatör yok, darbeler anahtar pozlardan, iki kemikli IK (bomba kollarıyla aynı dil)
public class BaltaKollari : MonoBehaviour
{
    [System.Serializable]
    public class Kol
    {
        public Transform ustKol, altKol, altKolUc, bilek;

        [System.NonSerialized] public Vector3 u0, f0, n0, bilekOfset, bilekYerel;
        [System.NonSerialized] public Quaternion ustDinlenme, altDinlenme, bilekDinlenme;
        [System.NonSerialized] public float a, b;
        [System.NonSerialized] public Vector3 sonNormal;
        [System.NonSerialized] public Quaternion sonEl = Quaternion.identity;
        [System.NonSerialized] public float sonBurulma;
        [System.NonSerialized] public float burulmaHiz;
        [System.NonSerialized] public Vector3 sonOnkol;
    }

    public Kol sag = new Kol(), sol = new Kol();
    [Tooltip("Sag ele bagli balta modeli.")]
    public Transform balta;
    [Tooltip("Baltanin sag bilege gore yeri ve donusu (kurulumda olculur, metre).")]
    public Vector3 sagTutusKonum;
    public Quaternion sagTutusDonus = Quaternion.identity;
    [Tooltip("Sol yumrugun kavrama cercevesi sol bilege gore (y sap boyunca, z agiz yonu).")]
    public Vector3 solTutusKonum;
    public Quaternion solTutusDonus = Quaternion.identity;
    [Tooltip("Iki elle tutarken sol el sapta bu yukseklikte (balta uzayi, metre).")]
    public float solKavramaY = 0.092f;
    [Tooltip("Sol el bosta kamera uzayinda burada (gorus disi).")]
    public Vector3 solDinlenme = new Vector3(-0.1f, -0.47f, 0.3f);

    // sol yumruk gardda: sol alt levhalarla silah şeridinin arasında, elin sırtı yukarı-kameraya, boğumlar ileri-içe; bilek az görünsün diye biraz geride
    // sağ el savrulurken bu kadar payla onu izler
    public static Anahtar SolBosta = new Anahtar(0f, new Vector3(-0.128f, -0.098f, 0.520f), new Vector3(0.968f, -0.186f, -0.166f), new Vector3(0.237f, 0.477f, 0.846f), new Vector3(-0.6f, -1f, 0f));
    public const float SolIzlemePayi = 0.25f;

    // balta pozu: kavrama noktası, sap ve ağız yönleri SilahKoku uzayında
    public struct Anahtar
    {
        public float t;
        public Vector3 konum, sap, agiz, dirsek;
        public float sol;
        public bool dur;
        public Anahtar(float t, Vector3 konum, Vector3 sap, Vector3 agiz, Vector3 dirsek, float sol = 0f, bool dur = false)
        {
            this.t = t; this.konum = konum; this.sap = sap; this.agiz = agiz; this.dirsek = dirsek; this.sol = sol; this.dur = dur;
        }
    }

    public struct Poz
    {
        public Vector3 konum, dirsek;
        public Quaternion donus;
        public float sol;

        public static Poz Karistir(Poz a, Poz b, float u)
        {
            return new Poz
            {
                konum = Vector3.Lerp(a.konum, b.konum, u),
                donus = Quaternion.Slerp(a.donus, b.donus, u),
                dirsek = Vector3.Slerp(a.dirsek, b.dirsek, u),
                sol = Mathf.Lerp(a.sol, b.sol, u),
            };
        }
    }

    // bekleme (S2 ekran görüntüsüne oturtuldu): yumruk sağ altta görünür, kafa sağ üstte, ağız sola-yukarı, diken sağa; el kafanın
    // hemen altından tutuyor (kavrama bilezik dibinin 13 cm altında)
    public static readonly Anahtar Bosta = new Anahtar(0f, new Vector3(0.208f, -0.134f, 0.487f), new Vector3(-0.317f, 0.945f, -0.084f), new Vector3(-0.265f, -0.003f, 0.964f), new Vector3(1f, -1f, -0.3f));

    // sağdan sola çapraz: sağ üstte kalkar, ortadan geçip sol alttan çıkar, alttan geri gelir
    public static readonly Anahtar[] Sagdan =
    {
        // kafanın ekrandaki yolu ilk tasarımla aynı; kafa ele yaklaşınca kavrama noktaları sap boyunca 26 cm kaydırıldı (anahtar_kaydir.py)
        Bosta,
        new Anahtar(0.075f, new Vector3(0.300f, 0.020f, 0.450f), new Vector3(-0.05f, 0.75f, 0.66f), new Vector3(-0.95f, 0.15f, 0.1f), new Vector3(1f, 0.2f, -0.4f), dur: true),
        new Anahtar(0.12f, new Vector3(0.148f, 0.036f, 0.609f), new Vector3(-0.45f, 0.35f, 0.82f), new Vector3(-0.8f, -0.55f, -0.2f), new Vector3(1f, -0.3f, -0.3f)),
        new Anahtar(0.155f, new Vector3(-0.064f, -0.021f, 0.522f), new Vector3(-0.85f, 0.05f, 0.55f), new Vector3(-0.3f, -0.95f, -0.1f), new Vector3(0.8f, -0.8f, -0.1f)),
        new Anahtar(0.2f, new Vector3(-0.275f, -0.192f, 0.262f), new Vector3(-0.85f, -0.3f, -0.4f), new Vector3(0f, -0.9f, 0.4f), new Vector3(0.5f, -1f, 0.2f)),
        new Anahtar(0.31f, new Vector3(0.139f, -0.290f, 0.477f), new Vector3(0f, 0.8f, 0.6f), new Vector3(-0.95f, 0f, 0.25f), new Vector3(0.8f, -1f, 0f)),
        new Anahtar(0.43f, new Vector3(0.189f, -0.218f, 0.509f), new Vector3(0f, 0.82f, 0.57f), new Vector3(-0.95f, 0f, 0.3f), new Vector3(1f, -1f, -0.2f)),
        new Anahtar(0.60f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
    };

    // soldan sağa ters savurma: sol üstte kalkar (ağız sağa), sağdan çıkar, bilek dönüp alttan geri gelir
    public static readonly Anahtar[] Soldan =
    {
        new Anahtar(0f, new Vector3(0.139f, -0.290f, 0.477f), new Vector3(0f, 0.8f, 0.6f), new Vector3(-0.95f, 0f, 0.25f), new Vector3(0.8f, -1f, 0f)),
        new Anahtar(0.075f, new Vector3(-0.200f, -0.030f, 0.460f), new Vector3(-0.5f, 0.75f, 0.45f), new Vector3(0.9f, 0.3f, 0.3f), new Vector3(0.6f, -1f, -0.2f), dur: true),
        new Anahtar(0.12f, new Vector3(-0.085f, 0.025f, 0.551f), new Vector3(0.15f, 0.4f, 0.9f), new Vector3(0.95f, -0.3f, -0.05f), new Vector3(0.8f, -0.8f, -0.2f)),
        new Anahtar(0.16f, new Vector3(0.244f, -0.081f, 0.528f), new Vector3(0.75f, 0.15f, 0.65f), new Vector3(0.55f, -0.8f, -0.45f), new Vector3(1f, -0.6f, -0.3f)),
        new Anahtar(0.21f, new Vector3(0.429f, -0.220f, 0.174f), new Vector3(0.6f, -0.2f, -0.7f), new Vector3(-0.3f, -0.85f, -0.2f), new Vector3(1f, -0.5f, -0.5f)),
        // dönüşte kafa ekranın ortasından değil sağdan dolansın
        new Anahtar(0.27f, new Vector3(0.496f, -0.257f, 0.312f), new Vector3(0.85f, 0.35f, 0.1f), new Vector3(-0.3f, 0.35f, -0.9f), new Vector3(1f, -0.8f, -0.4f)),
        new Anahtar(0.34f, new Vector3(0.254f, -0.243f, 0.468f), new Vector3(0.25f, 0.85f, 0.4f), new Vector3(-0.95f, 0.1f, 0.35f), new Vector3(1f, -1f, -0.3f)),
        new Anahtar(0.44f, new Vector3(0.228f, -0.193f, 0.513f), new Vector3(0.02f, 0.85f, 0.53f), new Vector3(-0.95f, -0.05f, 0.3f), new Vector3(1f, -1f, -0.3f)),
        new Anahtar(0.58f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
    };

    // üstten ağır: kol kalkar (balta başın üstünde, görüş dışında), bir an bekler, sağ üstten sol alta çapraz iner
    // (tam bakış ekseninde inince kafa arkadan çizgi gibi görünüyordu), aşağıda ağırlığıyla durur.
    // 18.11: vuruşta bilek kanca gibi kırılıyordu (ön kolla el arası 112 derece) -> balta ekranda aynı yoldan geçiyor ama dirsek dışarıda,
    // ön kol bileğe düz giriyor (en çok 46, görünen karelerde 34 derece; bekleme pozu 24). Arac_18_11_balta_bilek
    public static readonly Anahtar[] Ustten =
    {
        Bosta,
        new Anahtar(0.12f, new Vector3(0.280f, 0.004f, 0.440f), new Vector3(-0.415f, 0.860f, 0.296f), new Vector3(-0.337f, -0.448f, 0.828f), new Vector3(0.707f, -0.481f, -0.518f)),
        // kafa başın üstünde kameraya değmesin diye biraz önde ve yukarıda
        new Anahtar(0.28f, new Vector3(0.293f, 0.493f, 0.319f), new Vector3(-0.024f, 0.484f, -0.875f), new Vector3(0.179f, 0.863f, 0.473f), new Vector3(0.781f, -0.554f, -0.289f), dur: true),
        new Anahtar(0.345f, new Vector3(0.295f, 0.473f, 0.267f), new Vector3(-0.029f, 0.251f, -0.967f), new Vector3(-0.362f, 0.899f, 0.245f), new Vector3(0.986f, 0.144f, -0.084f), dur: true),
        new Anahtar(0.4f, new Vector3(0.213f, 0.137f, 0.602f), new Vector3(-0.341f, 0.799f, 0.495f), new Vector3(-0.392f, -0.600f, 0.698f), new Vector3(0.852f, -0.296f, -0.432f)),
        new Anahtar(0.435f, new Vector3(0.108f, 0.021f, 0.671f), new Vector3(-0.593f, 0.352f, 0.724f), new Vector3(-0.506f, -0.863f, 0.006f), new Vector3(0.996f, 0.009f, -0.086f)),
        new Anahtar(0.47f, new Vector3(0.028f, -0.069f, 0.654f), new Vector3(-0.734f, 0.112f, 0.670f), new Vector3(-0.213f, -0.975f, -0.071f), new Vector3(0.757f, -0.024f, -0.653f)),
        new Anahtar(0.53f, new Vector3(-0.031f, -0.114f, 0.631f), new Vector3(-0.808f, -0.203f, 0.552f), new Vector3(-0.004f, -0.937f, -0.350f), new Vector3(0.738f, 0.495f, -0.460f)),
        // darbe sonunda kafa ekranın sol altında görünür kalsın (kısa sapla eski yer ekran dışına düşüyordu)
        new Anahtar(0.64f, new Vector3(0.036f, -0.113f, 0.536f), new Vector3(-0.799f, -0.249f, 0.548f), new Vector3(-0.057f, -0.875f, -0.481f), new Vector3(0.901f, 0.432f, -0.046f), dur: true),
        new Anahtar(0.8f, new Vector3(0.173f, -0.231f, 0.473f), new Vector3(0.052f, 0.619f, 0.784f), new Vector3(-0.914f, -0.287f, 0.287f), new Vector3(0.703f, -0.700f, -0.129f)),
        new Anahtar(1.0f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
    };

    // 23.11 akşam inceleme (G): balta göz hizasına kalkar, sol el de sapı tutar, sap ekseninde çevrilip ağzı bir sola bir sağa gösterilir,
    // bosta pozuna iner. Anahtarlar kamera uzayında (Bosta gibi)
    // görüş 40 derece: 0.5 m derinlikte ±0.17 m görünür; kafa kavramanın 13+ cm üstünde -> kavrama alçakta (y -0.16), sap hafif sola yatık.
    // ilk poz iki elle, ağzın yüzü kameraya (ağız sola); ikinci poz tek elle sap ekseninde çevrilmiş (ağız sağa), öbür yüz
    // 24.11 (kullanıcı: "balta animasyonunda bilek tamamen kırılmış gibi"): ölçüm (Arac_24_11_boss_incele\BaltaIncelemeBilek): ilk pozda iki elle
    // tutarken SOL bilek 138 derece, ikinci yüzde sap ekseninde 180 derece çevrilince SAĞ bilek 86 derece kırılıyordu. Şimdi tek elle: ilk yüz
    // aynı (sağ bilek 9-10 derece), sol el aşağıda gardda; ikinci yüz bilek açısı eniyileyicisiyle (32 derece; balta 47 derece daha az döner,
    // dirsek dışarı açılır, bıçağın öbür yüzü yine kameraya)
    // 24.11 akşam: sol elin işaret + orta parmağı ağzın kenarında süzülüyordu, sonra ikinci yüz gösteriliyordu.
    // 10.12 (kullanıcı: "iki parmağıyla keskin ucu yukarıdan aşağıya, iki parmak arasında sürtsün; animasyonu güzel bitir"): ikinci yüz yok.
    // Balta kameraya yan dönüp durur (poz aşağıda); sol elin baş parmağı yakın yüzde, işaret parmağı arka yüzde ağzı kıstırır, üst uçtan
    // alt uca kayar, bırakır, baş parmak işarete bir kez sürtülür, el garda döner; balta bekleme pozuna hız sıfırdan yumuşakça iner
    // 10.12 akşam (kullanıcı: "kayma doğru ama yanlış açıyla; daha gerçekçi, daha güzel pozisyonda"): poz parametreleri (kamera uzayı):
    // IlkKonum = sağ elin kavrayışı, IlkSap = sap yönü (baştan), KameraDonus = ağzın sap ekseninde kameraya dönüşü
    // 11.12 (kullanıcı: "elin kendisi, kol ve bilek çok kötü"): el kadrajdan taşmasın, önkol uzun ve doğal gelsin, bilek bükülmesin
    public static float KameraDonus = -70f;
    public static Vector3 IlkKonum = new Vector3(0.20f, -0.21f, 0.46f);
    public static Vector3 IlkSap = new Vector3(-0.30f, 0.933f, 0.20f);
    // sol dirsek kıstırırken (kamera uzayı): aşağı + dışa
    public static Vector3 KistirDirsek = new Vector3(-0.6f, -0.8f, 0f);
    // ağız boyunca kayma aralığı (0 üst uç, 1 alt uç)
    public static float KistirUst = 0.08f, KistirAlt = 0.92f;
    static Anahtar[] inceleme;
    static string incelemeImza = "";
    public static Anahtar[] Inceleme
    {
        get
        {
            if (Koreografi == 2) return Cevirme;
            string imza = KameraDonus.ToString("F2") + "|" + IlkKonum.ToString("F3") + "|" + IlkSap.ToString("F3");
            if (inceleme == null || incelemeImza != imza)
            {
                incelemeImza = imza;
                Vector3 sap = IlkSap.normalized;
                Vector3 agiz = Quaternion.AngleAxis(KameraDonus, sap) * Vector3.ProjectOnPlane(new Vector3(-0.93f, -0.30f, 0.20f), sap).normalized;
                inceleme = new[]
                {
                    Bosta,
                    new Anahtar(0.5f, IlkKonum, IlkSap, agiz, new Vector3(1f, -1f, -0.3f)),
                    new Anahtar(2.0f, IlkKonum + new Vector3(0f, 0.005f, 0f), IlkSap, agiz, new Vector3(1f, -1f, -0.3f), 0f, true),
                    new Anahtar(2.6f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
                };
            }
            return inceleme;
        }
    }
    public const float IncelemeSuresi = 2.6f;
    // kıstırma zamanları (sn): el gelir, üst uçta kıstırır, alt uçta bırakır, sürtüp gardda
    public const float KistirGel = 0.35f, KistirBas = 0.85f, KistirSon = 1.45f, KistirBirak = 1.65f, KistirBit = 1.95f;

    // 11.12 gece (kullanıcı: "kendi bildiğin değişik ama güzel bir balta animasyonu yap, şaşırt beni"): ÇEVİRME koreografisi (Koreografi 2;
    // 1 = eski kıstırma, yalnız testler kurar). 12.12 (kullanıcı: "baştaki sol elli kısım bozuk, yerine daha güzel bir şey; havaya atma güzel"):
    // sol el hiç karışmaz, gardda kalır. Balta kalkıp yüzünü kameraya döner, avuç gevşer, balta sap ekseninde avuçta bir tur döner (ağız önce
    // uzağa gider), el dönerken sertçe yakalar (tık + titreme), dönüş biraz taşıp yerine oturur; sonra fırlatma pozuna yatar, havaya atılıp
    // takla atar, yakalanır, Bosta'ya iner. Anahtarlar kamera uzayında; ağız yönü sapa dik düzeltilir
    // 12.12 his: konum anahtarları + akan dönüş + ölçülü katmanlar; uçuş ve 2.6 sn aynen
    public static int Koreografi = 2;
    // sunum pozu (kamera uzayı): kavrama, sap, ağız (ağız sola: bıçağın yüzü kameraya)
    // (y -0.10 / dik sapta dönen başın üst ucu kadrajdan taşıyordu, y -0.14'te el ekranın altında kalıp balta kendi kendine dönüyor gibiydi:
    // sap 27 derece sola yatık, geride; el ve baş birlikte kadrajda. Yatık eksende sağa dönen bıçak yükselir: z 0.50 / y -0.08'de üst uç taşıyordu)
    public static Vector3 SunumKonum = new Vector3(0.17f, -0.095f, 0.53f), SunumSap = new Vector3(-0.45f, 0.87f, 0.15f), SunumAgiz = new Vector3(-0.90f, 0f, 0.35f);
    // 12.12 his: avuçta dönüş 0.59'da fiskeyle başlar, sürtünmeyle söner, 0.94-1.10'da parmaklar kapanırken durur (tam 360); SapCevirSon
    // test anahtarı ve kavrama tıkının anı; SapSavurSesi fiskenin savruluş sesi
    public const float SapCevirBas = 0.59f, SapKapaBas = 0.94f, SapCevirSon = 0.98f, SapKapaSon = 1.10f, SapSavurSesi = 0.56f;
    // fırlatma: 1.16-1.57 tek akışla fırlatma pozuna yatar, 1.57'de atılır (0.35 sn, 15 cm, tam bir takla), 1.92'de avuca düşer
    public const float YatisBas = 1.16f, CevirBas = 1.57f, CevirSon = 1.92f;
    // parmaklar 1.37-1.57 açılır, 1.78'den yakalamaya yarı kapanır, 2.08'de yumruk
    public const float ElAcBas = 1.37f, ElAcSure = 0.20f, YakalaHazir = 1.78f, ElKapaSon = 2.08f;
    public const float YakalaKarisim = 0f;   // karışım kalktı; eski test kopyaları derlensin
    public static float FirlatKutle = 0.17f, FirlatAgizBurgu = -120f, SolKavramaBurgu = 0f;
    // atış / yakalama pozu: takla tepesinde kafa kadrajdan taşmasın diye 2 cm alçak
    public static Vector3 FirlatKonum = new Vector3(0.19f, -0.081f, 0.46f);
    // kalkışta el ağırlıkla bu kadar çöker (m); sunumda avuç bu kadar yuvarlanır, kurmada geri, fiskede ileri (derece)
    public static float KaldirCokme = 0.010f, SunumKayma = -3f, SapKurmaAci = -10f, SapFiskeAci = 8f;
    // avuçta dönüş: sürtünme (sn), parmak freni üssü, sap / el atalet payı, yörünge (m), yalpa (derece)
    public static float SapSurtunme = 1.0f, SapKavramaUs = 1.0f, SapYakalamaPayi = 0.45f, SapYorunge = 0.002f, SapYalpa = 0.8f;
    // dönüşü yakalayınca avuç bu kadar açık sıkar (0 yumruk); yakalamaya bu kadar açık gelir
    public static float SapSikma = 0.10f, YakalaAcik = 0.60f;
    // bırakış: kurma (m, derece), bırakışta el en hızlı (m/sn, derece/sn)
    // (0.40 m/sn / 240 derece/sn'de bırakış karesinde sağ üst kol 13.9 derece sıçrıyordu)
    public static float KurmaDerin = 0.022f, KurmaAci = 10f, FiskeHiz = 0.30f, FiskeBilekHiz = 180f;
    // uçuşta el: en alt (m), sağa (m), bilek ileri (derece)
    public static float UcusCekilme = 0.030f, UcusSaga = 0.025f, UcusBilek = 13f;
    // yakalama: momentum 0.64 m/sn -> 0.50, dönme ~520 -> 270 derece/sn; dönüşte baş 3 derece aşar
    public static float YakalaHiz = 0.50f, YakalaBurguHiz = 270f, DonusTasma = 0.022f;
    // bilek katmanlarının dönme noktası: 0 kavrama (ölçülen), 1 bilek eklemi
    public static float BilekPivotPay = 0f;
    const float SapTepkiSon = 1.30f, TabloAdim = 0.001f;

    static Anahtar[] cevirme;
    static (float, Vector3, Vector3, Vector3, Vector3, float, float, float, float) sonImza;
    static Quaternion qBosta, qSunum, qFirlat;
    static float kalkisAci, yatisAci, donusAci, sapTepeHizi = 1f;
    static Vector3 kalkisEks = Vector3.up, yatisEks = Vector3.up, donusEks = Vector3.up, sonBilekPivot;
    static float[] sapTablo, sapHizTablo, yuvTablo;
    public static Anahtar[] Cevirme { get { CevirmeKur(); return cevirme; } }
    public static float SapTepeHizi { get { CevirmeKur(); return sapTepeHizi; } }

    static Anahtar C(float t, Vector3 konum, Vector3 sap, Vector3 agiz, Vector3 dirsek, float sol = 0f, bool dur = false)
    { Vector3 s = sap.normalized; return new Anahtar(t, konum, s, Vector3.ProjectOnPlane(agiz, s).normalized, dirsek, sol, dur); }

    static void CevirmeKur()
    {
        var imza = (FirlatAgizBurgu, SunumKonum, SunumSap, SunumAgiz, FirlatKonum, KaldirCokme, SapSurtunme, SapKavramaUs, SapYakalamaPayi);
        if (cevirme != null && imza.Equals(sonImza)) return;
        sonImza = imza;
        Vector3 gK = SunumKonum, gS = SunumSap.normalized, gD = new Vector3(1f, -0.9f, -0.3f);
        Vector3 gA = Vector3.ProjectOnPlane(SunumAgiz, gS).normalized;
        Vector3 cK = FirlatKonum, cS = new Vector3(-0.95f, 0.05f, 0.30f).normalized;
        Vector3 cA = Vector3.ProjectOnPlane(Quaternion.AngleAxis(FirlatAgizBurgu, cS) * new Vector3(0.1f, -0.6f, -0.8f), cS).normalized;
        qBosta = Quaternion.LookRotation(Bosta.agiz.normalized, Bosta.sap.normalized);
        qSunum = Quaternion.LookRotation(gA, gS);
        qFirlat = Quaternion.LookRotation(cA, cS);
        EksenAci(qBosta, qSunum, out kalkisAci, out kalkisEks);
        EksenAci(qSunum, qFirlat, out yatisAci, out yatisEks);
        EksenAci(qFirlat, qBosta, out donusAci, out donusEks);
        // 180'e yakın dönüşte kısa yol bir ayarla ters dönebilir (eski "3 karede 150 derece")
        if (Mathf.Max(kalkisAci, Mathf.Max(yatisAci, donusAci)) > 178f)
            Debug.LogWarning($"BaltaKollari: cevirme donusu 180'e yakin (kalkis {kalkisAci:F1}, yatis {yatisAci:F1}, donus {donusAci:F1})");
        cevirme = new[]
        {
            Bosta,
            C(0.10f, Bosta.konum + new Vector3(0f, -KaldirCokme, 0.003f), Bosta.sap, Bosta.agiz, Bosta.dirsek, 0f, true),
            C(0.36f, gK, gS, gA, gD, 0f, true),
            C(SapCevirSon, gK, gS, gA, gD, 0f, true),
            C(YatisBas, gK, gS, gA, gD, 0f, true),
            C(CevirBas, cK, cS, cA, gD, 0f, true),
            C(CevirSon, cK, cS, cA, gD, 0f, true),
            C(ElKapaSon, cK, cS, cA, gD, 0f, true),
            C(2.52f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek, 0f, true),
            C(IncelemeSuresi, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
        };
        SapTablolariKur();
    }
    static void EksenAci(Quaternion a, Quaternion b, out float aci, out Vector3 eks)
    { (b * Quaternion.Inverse(a)).ToAngleAxis(out aci, out eks); if (aci > 180f) { aci = 360f - aci; eks = -eks; } }

    // avuçta dönüş fiskeyle hızlanır, sürtünmeyle söner, parmaklar kapanınca durur; toplam tam 360
    static void SapTablolariKur()
    {
        int n = Mathf.CeilToInt((SapKapaSon - SapCevirBas) / TabloAdim) + 1;
        var serbest = new float[n]; var w = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = SapCevirBas + i * TabloAdim;
            serbest[i] = Yumusak((t - SapCevirBas) / 0.06f) * Mathf.Exp(-(t - SapCevirBas) / SapSurtunme);
            w[i] = serbest[i] * Mathf.Pow(1f - Trapez(t, SapKapaBas, SapKapaSon), SapKavramaUs);
        }
        sapTablo = new float[n]; sapHizTablo = new float[n];
        float top = 0f;
        for (int i = 1; i < n; i++) { top += (w[i] + w[i - 1]) * 0.5f * TabloAdim; sapTablo[i] = top; }
        float olcek = 360f / Mathf.Max(1e-6f, top);
        sapTepeHizi = 0f;
        for (int i = 0; i < n; i++) { sapTablo[i] *= olcek; sapHizTablo[i] = w[i] * olcek; sapTepeHizi = Mathf.Max(sapTepeHizi, sapHizTablo[i]); }
        // durdurulan dönüş eli sap ekseninde sürükler (4 Hz, sönüm 0.5)
        int i0 = Mathf.RoundToInt((SapKapaBas - SapCevirBas) / TabloAdim), m = Mathf.CeilToInt((SapTepkiSon - SapKapaBas) / TabloAdim) + 1;
        yuvTablo = new float[m];
        float x = 0f, v = 0f, wn = 2f * Mathf.PI * 4f, z = 0.5f;
        for (int k = 0; k < m; k++)
        {
            int i = i0 + k;
            float surus = i > 0 && i < n ? SapYakalamaPayi * olcek * ((serbest[i] - w[i]) - (serbest[i - 1] - w[i - 1])) / TabloAdim : 0f;
            v += (surus - 2f * z * wn * v - wn * wn * x) * TabloAdim; x += v * TabloAdim; yuvTablo[k] = x;
        }
    }
    static float Tablo(float[] d, float t0, float t)
    { float f = (t - t0) / TabloAdim; int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, d.Length - 2); return Mathf.Lerp(d[i], d[i + 1], Mathf.Clamp01(f - i)); }
    // avuçta sap çevirme açısı (derece, 0-360) ve hızı (derece / sn)
    public static float SapCevirmeAcisi(float t) { CevirmeKur(); return t <= SapCevirBas ? 0f : t >= SapKapaSon ? 360f : Tablo(sapTablo, SapCevirBas, t); }
    public static float SapDonusHizi(float t) { CevirmeKur(); return t <= SapCevirBas || t >= SapKapaSon ? 0f : Tablo(sapHizTablo, SapCevirBas, t); }
    // avucun sap ekseninde yuvarlanması: sunumda kayar, kurmada geri, fiskede ileri; yakalanan dönüşün tepkisi 1.30'da tam 0
    public static float SapYuvarlanma(float t)
    {
        CevirmeKur();
        float r = 0f;
        if (t >= 0.30f && t < 0.44f) r = Herm(t, 0.30f, 0.44f, 0f, SunumKayma, 0f, -20f);
        else if (t >= 0.44f && t < 0.54f) r = Herm(t, 0.44f, 0.54f, SunumKayma, SapKurmaAci, -20f, 0f);
        else if (t >= 0.54f && t < 0.64f) r = Herm(t, 0.54f, 0.64f, SapKurmaAci, SapFiskeAci);
        else if (t >= 0.64f && t < 0.90f) r = Herm(t, 0.64f, 0.90f, SapFiskeAci, 0f);
        if (t >= SapKapaBas && t < SapTepkiSon) r += Tablo(yuvTablo, SapKapaBas, t) * (1f - Yumusak((t - 1.20f) / 0.10f));
        return r;
    }
    // iptalde avuçtaki dönüş ileri tamamlanır (eskiden geri dönüyordu)
    public static float IptalSapAcisi(float iptalBas, float gecen, float sure)
    {
        float a0 = SapCevirmeAcisi(iptalBas);
        if (a0 <= 0.01f || a0 >= 359.99f) return a0;
        float kalan = 360f - a0, m0 = Mathf.Min(SapDonusHizi(iptalBas) * sure, 3f * kalan);
        float u = Mathf.Clamp01(gecen / Mathf.Max(0.01f, sure)), u2 = u * u, u3 = u2 * u;
        return a0 + (u3 - 2f * u2 + u) * m0 + (-2f * u3 + 3f * u2) * kalan;
    }
    static float SunumYukseklik(float t)
    {
        if (t < SapCevirBas) return 0.003f * Yumusak((t - 0.34f) / 0.20f);
        if (t < SapCevirBas + 0.20f) return Herm(t, SapCevirBas, SapCevirBas + 0.20f, 0.003f, -0.005f);
        if (t < SapKapaBas) return -0.005f;
        if (t < SapKapaSon) return Herm(t, SapKapaBas, SapKapaSon, -0.005f, -0.007f);
        return t < 1.26f ? Herm(t, SapKapaSon, 1.26f, -0.007f, 0f) : 0f;
    }
    // dönüş anahtarlarda durmaz: kalkış, yatış ve iniş birer akan dönüş
    static Quaternion CevirmeDonusu(float t)
    {
        if (t < 0.11f) return qBosta;
        if (t < 0.37f) return Quaternion.AngleAxis(kalkisAci * Yumusak5((t - 0.11f) / 0.26f), kalkisEks) * qBosta;
        if (t < YatisBas) return qSunum;
        if (t < CevirBas) return Quaternion.AngleAxis(yatisAci * Yumusak((t - YatisBas) / (CevirBas - YatisBas)), yatisEks) * qSunum;
        if (t < 2.12f) return qFirlat;
        return Quaternion.AngleAxis(donusAci * (Yumusak((t - 2.12f) / 0.42f) + DonusTasma * Kabarma((t - 2.44f) / 0.16f)), donusEks) * qFirlat;
    }
    // kurma: el iner ve bilek takla yönünün tersine kırılır, bırakışta en hızlı (1.57'de tam 0)
    static void FirlatmaKurma(float t, out float dy, out float aci)
    {
        dy = aci = 0f;
        if (t <= 1.36f || t >= CevirBas) return;
        if (t < 1.45f) { dy = Herm(t, 1.36f, 1.45f, 0f, -KurmaDerin); aci = Herm(t, 1.36f, 1.45f, 0f, -KurmaAci); }
        else { dy = Herm(t, 1.45f, CevirBas, -KurmaDerin, 0f, 0f, FiskeHiz); aci = Herm(t, 1.45f, CevirBas, -KurmaAci, 0f, 0f, FiskeBilekHiz); }
    }
    // uçuşta el: takip, kafanın süpürdüğü yerden çekilme, yakalamaya durarak gelme
    static void ElUcus(float t, out float dy, out float dx, out float aci)
    {
        dy = dx = aci = 0f;
        float tau = t - CevirBas, T = CevirSon - CevirBas;
        if (tau <= 0f || tau >= T) return;
        dy = tau < 0.05f ? Herm(tau, 0f, 0.05f, 0f, -0.004f, FiskeHiz, -FiskeHiz)
           : tau < 0.17f ? Herm(tau, 0.05f, 0.17f, -0.004f, -UcusCekilme, -FiskeHiz, 0f)
           : Herm(tau, 0.17f, T, -UcusCekilme, 0f);
        dx = tau < 0.17f ? Herm(tau, 0f, 0.17f, 0f, UcusSaga, 0.15f, 0f) : Herm(tau, 0.17f, T, UcusSaga, 0f);
        aci = tau < 0.07f ? Herm(tau, 0f, 0.07f, 0f, UcusBilek, FiskeBilekHiz, 0f)
            : tau < 0.22f ? Herm(tau, 0.07f, 0.22f, UcusBilek, 0.2f * UcusBilek, 0f, -2.5f * UcusBilek)
            : Herm(tau, 0.22f, T, 0.2f * UcusBilek, 0f, -2.5f * UcusBilek, 0f);
    }
    // yakalama: düşen baltanın momentumu el çökmesine, dönmesi bileğe geçer
    static void YakalamaTepki(float t, out float dy, out float aci)
    {
        dy = aci = 0f;
        float tau = t - CevirSon;
        if (tau <= 0f || t >= 2.45f) return;
        float s = 1f - Yumusak((t - 2.30f) / 0.15f);
        dy = -Sonumlu(tau, YakalaHiz, 2.5f, 0.55f) * s;
        aci = Sonumlu(tau, YakalaBurguHiz, 3.5f, 0.5f) * s;
    }
    public static float YakalamaTepkiAci(float t) { YakalamaTepki(t, out _, out float a); return a; }
    static float Sonumlu(float tau, float v0, float fn, float z)
    { float wn = 2f * Mathf.PI * fn, wd = wn * Mathf.Sqrt(1f - z * z); return v0 / wd * Mathf.Exp(-z * wn * tau) * Mathf.Sin(wd * tau); }

    // çevirme pozu (kamera uzayı): konum anahtarları + akan dönüş + avuç yuvarlanması + kurma / uçuş / yakalama katmanları (kavrama pivotlu)
    public static Poz CevirmePozu(float t, Vector3 yukariKam, Vector3 pivotBalta)
    {
        CevirmeKur();
        Poz p = OrnekleIc(cevirme, t);
        p.donus = CevirmeDonusu(t);
        p.konum.y += SunumYukseklik(t);
        Vector3 sapY = p.donus * Vector3.up;
        p.donus = Quaternion.AngleAxis(SapYuvarlanma(t), sapY) * p.donus;
        float sw = SapCevirmeAcisi(t);
        if (sw > 0.01f && sw < 359.99f)
        {
            // dönen ağır baş eli birkaç mm kendine çeker
            float wr = SapDonusHizi(t) / sapTepeHizi;
            Vector3 agiz = Vector3.ProjectOnPlane(Quaternion.AngleAxis(sw, sapY) * (p.donus * Vector3.forward), sapY).normalized;
            p.konum += agiz * (SapYorunge * wr * wr);
        }
        Vector3 eF = Vector3.Cross(yukariKam, qFirlat * Vector3.up);
        eF = eF.sqrMagnitude > 1e-6f ? eF.normalized : Vector3.right;
        FirlatmaKurma(t, out float ky, out float ka);
        ElUcus(t, out float uy, out float ux, out float ua);
        YakalamaTepki(t, out float ty, out float ta);
        p.konum += yukariKam * (ky + uy + ty) + Vector3.right * ux;
        float aci = ka + ua + ta;
        if (aci != 0f) p = PivottaDondur(p, Quaternion.AngleAxis(aci, eF), pivotBalta);
        return p;
    }
    static Poz PivottaDondur(Poz p, Quaternion R, Vector3 pivotBalta)
    { Vector3 c = p.konum + p.donus * pivotBalta; p.konum = c + R * (p.konum - c); p.donus = R * p.donus; return p; }

    // uçuş: tam bir takla sabit hızla (atılan cisim), yükseklik parabol (g = 9.81, tepe CevirSon - CevirBas sürenin ortasında)
    public static float CevirmeAcisi(float t) => t <= CevirBas ? 0f : t >= CevirSon ? 360f : 360f * (t - CevirBas) / (CevirSon - CevirBas);
    public static float FirlatYukseklik(float t)
    { if (t <= CevirBas || t >= CevirSon) return 0f; float T = CevirSon - CevirBas, tau = t - CevirBas; return 0.5f * 9.81f * T * tau - 0.5f * 9.81f * tau * tau; }

    // sağ elin açılma ağırlığı (orta parmak; 0 yumruk, 1 açık avuç), hız profili trapez
    public static float ElAcilma(float t)
    {
        if (t < 0.50f) return 0f;
        if (t < 0.71f) return Trapez(t, 0.50f, 0.71f);
        if (t < SapKapaBas) return 1f;
        if (t < SapKapaSon) return 1f - 0.70f * Trapez(t, SapKapaBas, SapKapaSon);
        if (t < 1.26f) return 0.30f - (0.30f - SapSikma) * Trapez(t, SapKapaSon, 1.26f);
        if (t < ElAcBas) return SapSikma;
        if (t < CevirBas) return SapSikma + (1f - SapSikma) * Trapez(t, ElAcBas, CevirBas);
        if (t < YakalaHazir) return 1f;
        if (t < CevirSon) return 1f - (1f - YakalaAcik) * Trapez(t, YakalaHazir, CevirSon);
        if (t < ElKapaSon) return YakalaAcik * (1f - Trapez(t, CevirSon, ElKapaSon));
        return 0f;
    }
    // parmak kademesi (sn, + önde): açarken işaret, kapanırken serçe önde, baş parmak en son kapanır
    static readonly float[] AcOnde = { 0.008f, 0.012f, 0f, -0.006f, -0.012f }, KapaOnde = { -0.012f, -0.008f, 0f, 0.006f, 0.012f };
    static readonly Vector3[] ElParca = { new Vector3(0.50f, 0.71f, 1f), new Vector3(SapKapaBas, SapKapaSon, -1f), new Vector3(SapKapaSon, 1.26f, -1f),
        new Vector3(ElAcBas, CevirBas, 1f), new Vector3(YakalaHazir, CevirSon, -1f), new Vector3(CevirSon, ElKapaSon, -1f) };
    static float ElYonu(float t)
    {
        float en = float.MaxValue, yon = 1f;
        foreach (var s in ElParca) { float d = t < s.x ? s.x - t : t > s.y ? t - s.y : 0f; if (d < en) { en = d; yon = s.z; } }
        return yon;
    }
    // parmak sırası: 0 baş, 1 işaret, 2 orta, 3 yüzük, 4 serçe
    public static float ElAcilma(float t, int parmak) => ElAcilma(t + (ElYonu(t) > 0f ? AcOnde : KapaOnde)[parmak]);

    static float Herm(float t, float t0, float t1, float p0, float p1, float m0 = 0f, float m1 = 0f)
    {
        float h = t1 - t0, u = Mathf.Clamp01((t - t0) / h), u2 = u * u, u3 = u2 * u;
        return (2f * u3 - 3f * u2 + 1f) * p0 + (u3 - 2f * u2 + u) * m0 * h + (-2f * u3 + 3f * u2) * p1 + (u3 - u2) * m1 * h;
    }
    public static float Trapez(float t, float t0, float t1, float r = 0.03f)
    {
        float T = t1 - t0, x = t - t0;
        if (x <= 0f) return 0f;
        if (x >= T) return 1f;
        float v = 1f / (T - r);
        if (x < r) return 0.5f * v / r * x * x;
        if (x > T - r) { float y = T - x; return 1f - 0.5f * v / r * y * y; }
        return 0.5f * v * r + v * (x - r);
    }
    static float Yumusak5(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (6f * x - 15f) + 10f); }
    static float Kabarma(float x) { x = Mathf.Clamp01(x); float s = Mathf.Sin(Mathf.PI * x); return s * s; }
    public float SonSapCevirme { get; private set; }
    public float SonCevirme { get; private set; }
    public float SonFirlatma { get; private set; }
    // test: avuçtaki toplam sap dönüşü (çevirme + yuvarlanma) ve yakalama burgusu (derece); bilek ekleminin balta uzayındaki yeri
    public float SonSapToplam { get; private set; }
    public float SonTepkiBurgu { get; private set; }
    Vector3 bilekPivot; public Vector3 BilekPivotBalta => bilekPivot;
    Vector3 baltaYerelKonum; Quaternion baltaYerelDonus = Quaternion.identity;

    // sağ elin parmakları: yumruk (animasyon) -> açık avuç (her boğum 12 derece kıvrık, baş parmak dışa 25); uçuşta açık, yakalarken kapanır
    Transform[] sagKemik; Quaternion[] sagYumruk, sagAcik;
    bool sagElHazir;
    // el "C" gibi açılır (parmaklar 45-50 kıvrık, baş parmak 45): el kavrayış duruşunda kalır, sap oyuğa düşer, parmaklar kapanır.
    // (avuç-yukarı açık el denendi: yumruğa dönüş 67-100 derece, önkol karede 20-38 derece burkuluyordu)
    public static Vector3 SagAcikParmak = new Vector3(45f, 50f, 35f);
    public static float SagAcikBas = 45f;
    // bilek gevşetme: elin ekseni (bilekten orta parmak köküne) önkolla bu açıdan fazla kırılıyorsa fazlası önkola doğru çevrilir
    // (sağda balta elle döner, solda kavrama noktası sabit kalır); 90 = kapalı. Kalkış ortasında bilekler 45-53'tü
    public static float BilekEsik = 30f;
    // bilek uzayında el ekseni (bilekten orta parmak köküne)
    Vector3 elEksenR, elEksenL;
    bool elEksenHazir;
    void SagElHazirla()
    {
        sagElHazir = false; elEksenHazir = false;
        if (sag.bilek == null) return;
        var zincirler = new[] { "thumb", "index", "middle", "ring", "pinky" }.Select(a => Zincir5(sag.bilek, a, "_r")).ToArray();
        if (zincirler.Any(z => z == null)) return;
        sagKemik = zincirler.SelectMany(z => new[] { z[1], z[2], z[3] }).ToArray();
        sagYumruk = sagKemik.Select(k => k.localRotation).ToArray();
        elEksenR = (Quaternion.Inverse(IcDonus(sag.bilek.rotation)) * IcYon(zincirler[2][1].position - sag.bilek.position)).normalized;
        var ortaL = sol.bilek != null ? Zincir5(sol.bilek, "middle", "_l") : null;
        if (ortaL != null) { elEksenL = (Quaternion.Inverse(IcDonus(sol.bilek.rotation)) * IcYon(ortaL[1].position - sol.bilek.position)).normalized; elEksenHazir = true; }
        for (int f = 0; f < 5; f++)
            for (int j = 1; j <= 3; j++)
            {
                var z = zincirler[f];
                Vector3 eks = z[j].right, once = z[j].position - z[j - 1].position, sonra = z[j + 1].position - z[j].position;
                float simdi = Vector3.SignedAngle(Vector3.ProjectOnPlane(once, eks), Vector3.ProjectOnPlane(sonra, eks), eks);
                float hedef = f == 0 ? (j == 1 ? SagAcikBas : SagAcikParmak[j - 1]) : SagAcikParmak[j - 1];
                // kıvrımın işareti yumruk pozundan okunur (parmaklar avuca doğru bükülü)
                z[j].rotation = Quaternion.AngleAxis(Mathf.Sign(simdi) * hedef - simdi, eks) * z[j].rotation;
            }
        sagAcik = sagKemik.Select(k => k.localRotation).ToArray();
        for (int i = 0; i < sagKemik.Length; i++) sagKemik[i].localRotation = sagYumruk[i];
        sagElHazir = true;
    }
    void SagElAc(float w)
    {
        if (!sagElHazir) return;
        for (int i = 0; i < sagKemik.Length; i++) sagKemik[i].localRotation = Quaternion.Slerp(sagYumruk[i], sagAcik[i], w);
    }
    // 12.12 his: incelemede parmaklar kademeli açılıp kapanır (her parmak kendi anında)
    // parmak açıklığı en çok bu hızla değişir (1/sn); kök devralınca 3 kat hızlı saatte boğum karede 16 derece sıçrıyordu
    public static float ParmakAzamiHiz = 5.7f;
    readonly float[] sonParmak = new float[5];
    bool parmakTaze = true;
    void SagElAcIncele(float t, float w)
    {
        if (!sagElHazir) return;
        float adim = ParmakAzamiHiz * Mathf.Max(Time.deltaTime, 1e-4f);
        for (int f = 0; f < 5; f++)
        {
            float wf = ElAcilma(t, f) * w;
            wf = parmakTaze ? wf : Mathf.MoveTowards(sonParmak[f], wf, adim);
            sonParmak[f] = wf;
            for (int j = 0; j < 3; j++) { int i = f * 3 + j; sagKemik[i].localRotation = Quaternion.Slerp(sagYumruk[i], sagAcik[i], wf); }
        }
        parmakTaze = false;
    }
    // kamera uzayında kol pozu (kameranın yukarısıyla); araçlar statik Ornekle ile görür
    public Poz IncelemePozu(float t)
    {
        if (Koreografi != 2) return Ornekle(Inceleme, t);
        Transform k = Kamera();
        return CevirmePozu(t, k != null ? k.InverseTransformDirection(Vector3.up) : Vector3.up, bilekPivot * BilekPivotPay);
    }
    // uçuş tabanı: bırakış anının pozu, Uygula'nın kamera -> kök zinciriyle; her karede yeniden (geçmişe bağlı değil)
    Poz TabanPozu()
    {
        Poz k = IncelemePozu(CevirBas);
        Transform koku = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (koku != null && koku == transform.parent) KokleTasi(koku, ref k);
        var s = SilahSalinim.Etkin;
        if (s != null && SilahSalinim.KosuAgirligi > 0.001f) s.KosuDonusu(ref k.konum, ref k.donus, ref k.dirsek);
        return KameradanIce(k);
    }

    // duvara çarpıp geri seken balta: o anki pozdan sağa-yukarı geri itilir, sonra toparlanır
    public static readonly Anahtar[] Sekme =
    {
        new Anahtar(0f, new Vector3(0.204f, -0.087f, 0.450f), new Vector3(0.25f, 0.9f, 0.1f), new Vector3(-0.9f, 0.2f, 0.3f), new Vector3(1f, -0.4f, -0.4f)),
        new Anahtar(0.06f, new Vector3(0.204f, -0.087f, 0.450f), new Vector3(0.25f, 0.9f, 0.1f), new Vector3(-0.9f, 0.2f, 0.3f), new Vector3(1f, -0.4f, -0.4f), dur: true),
        new Anahtar(0.42f, Bosta.konum, Bosta.sap, Bosta.agiz, Bosta.dirsek),
    };

    Vector3 kokKonum;
    Quaternion kokDonus;
    bool hazir;
    Poz baslangic;
    float karisimSuresi;
    // anahtarlar KAMERA uzayında (dikey görüş 40, 16:9'a göre tasarlandı): silah kökü sahneye göre kameradan kaymış olabiliyor
    Transform kamera;

    Transform Kamera()
    {
        if (kamera == null && GameManager.Instance != null && GameManager.Instance.benimCam != null) kamera = GameManager.Instance.benimCam.transform;
        return kamera;
    }

    Poz KameradanIce(Poz p)
    {
        Transform k = Kamera();
        if (k == null) return p;
        Vector3 d = k.TransformDirection(p.dirsek);
        return new Poz
        {
            konum = Ic(k.TransformPoint(p.konum)),
            donus = IcDonus(k.rotation * p.donus),
            dirsek = (transform.parent != null ? transform.parent.InverseTransformDirection(d) : d).normalized,
            sol = p.sol,
        };
    }

    public void Hazirla()
    {
        if (hazir) return;
        kokKonum = transform.localPosition;
        kokDonus = transform.localRotation;
        KolHazirla(sag);
        KolHazirla(sol);
        solOlcek = sol.ustKol.localScale;
        // baltanın bilekteki yeri oyundaki ölçekle: kurulumdaki ölçü pompalının sahnedeki ölçeğiyle tutmuyordu
        if (balta != null)
        {
            // kollar pompalının sahnedeki ölçeğini alıyor (1.12): balta gerçek boyunda kalsın
            Vector3 ls = balta.lossyScale;
            if (ls.x > 1e-4f) balta.localScale = Vector3.Scale(balta.localScale, new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z));
            Quaternion b = IcDonus(sag.bilek.rotation);
            sagTutusKonum = Quaternion.Inverse(b) * (Ic(balta.position) - Ic(sag.bilek.position));
            sagTutusDonus = Quaternion.Inverse(b) * IcDonus(balta.rotation);
            baltaYerelKonum = balta.localPosition; baltaYerelDonus = balta.localRotation;
            // bilek ekleminin balta (kavrama) uzayındaki yeri: bilekten dönen katmanlar için
            bilekPivot = -(Quaternion.Inverse(sagTutusDonus) * (sagTutusKonum + sag.bilekYerel)); sonBilekPivot = bilekPivot;
        }
        KenarHazirla();
        KistirHazirla();
        SagElHazirla();
        hazir = true;
    }

    // ---------------------------------------------------------------- kıstırma (10.12)
    // sol elin baş parmağı + işaret parmağı ağzı iki yüzünden kıstırır: iki ucun karşılıklı duruşu (bıçak kalınlığı + iki yastık aralıkla)
    // bir kez CCD ile kurulur, boğumların yerel dönüşleri saklanır; uçlar ve avuç ortası bilek uzayında
    Transform[] basZ, isaretZ, ortaZ, yuzukZ, serceZ, kistirKemik;
    Quaternion[] kistirYumruk, kistirHedef;
    Vector3 basUcB, isaretUcB, avucB;
    float kalinlik = 0.004f;
    bool kistirHazir;
    // ağız kenarı balta uzayında (y sap boyunca, z ağıza doğru; üstten alta), ağdan ölçülür
    Vector2[] kenar;
    // test
    public Vector3 SonParmakUcu { get; private set; }
    public Vector3 SonKenarNoktasi { get; private set; }
    public float KistirAgirligi { get; private set; }
    public float KenarKonumu { get; private set; }
    public float BicakKalinligi => kalinlik;
    // test: sol önkolun anlık burulma payı (derece)
    public float SolBurulma => sol.sonBurulma;
    public float SagBurulma => sag.sonBurulma;
    public float SolAgirlik => sonSol;
    public Transform BasUcu => basZ != null ? basZ[4] : null;
    public Transform IsaretUcu => isaretZ != null ? isaretZ[4] : null;

    // yastık: uç kemiğinden deriye; derinlik: kenardan içeri; avuç açısı: kıstırma çizgisi etrafında kendiliğinden (elin ekseni omuzdan
    // kıstırma noktasına giden kol yönünde, bilek düz kalsın) + bu kadar ek; dönüş: iptalde / bitişte sol elin garda en kısa dönüşü (sn)
    public static float KistirYastik = 0.007f, KistirDerinlik = 0.004f, KistirAvucAci = -10f, KistirDonusSuresi = 0.6f;
    // iki parmağın tuttuğu nokta avuçtan yumruk pozundaki uç ortasına olan uzaklığın bu katı (0.85 = eski: parmaklar kıvrık, yumruk gibi;
    // büyük değer: parmaklar uzar, sıkıştırma avuçtan uzakta, el bıçaktan uzak durur); 1.3 = iki parmak gerçekten uzanıp kıstırır
    public static float KistirErisim = 1.3f;
    public static float KistirEksenDirsek = 1f;
    float sonWk, sonZaman = -1f, sonPhi = float.NaN, sonSol;
    bool solBirakiyor, oncekiUcus; Poz solBirakPoz;
    // uçuştayken saldırı başlarsa havadaki balta bu sürede ele kapılır (ışınlanmasın); parmaklar da birlikte kapanır
    Vector3 kapKonum; Quaternion kapDonus = Quaternion.identity; float kapBas = -1f, kapAcik; public static float KapmaSuresi = 0.15f;
    Poz sonKp;

    Transform[] Zincir5(Transform el, string ad, string yan = "_l")
    {
        var l = new Transform[5];
        l[0] = el;
        string[] adlar = { ad + "_01" + yan, ad + "_02" + yan, ad + "_03" + yan, ad + "_03" + yan + "_end" };
        foreach (var t in el.GetComponentsInChildren<Transform>(true))
            for (int i = 0; i < 4; i++) if (t.name == adlar[i]) l[i + 1] = t;
        foreach (var t in l) if (t == null) return null;
        return l;
    }

    // orta / yüzük / serçe kıstırırken kademeli gevşek kıvrık (orta 55-65, yüzük 65-75, serçe 70-80 derece; yarı açıkken pençe gibi dikiliyordu)
    public static Vector3[] KistirParmak = { new Vector3(55f, 65f, 60f), new Vector3(65f, 75f, 70f), new Vector3(70f, 80f, 75f) };
    // test: parmak duruşu değişince kıstırma yeniden kurulur
    public void KistirKur() => KistirHazirla();

    void KistirHazirla()
    {
        kistirHazir = false;
        if (sol.bilek == null) return;
        basZ = Zincir5(sol.bilek, "thumb"); isaretZ = Zincir5(sol.bilek, "index"); ortaZ = Zincir5(sol.bilek, "middle");
        yuzukZ = Zincir5(sol.bilek, "ring"); serceZ = Zincir5(sol.bilek, "pinky");
        if (basZ == null || isaretZ == null || ortaZ == null || yuzukZ == null || serceZ == null) return;
        kistirKemik = new[] { basZ, isaretZ, ortaZ, yuzukZ, serceZ }.SelectMany(z => new[] { z[1], z[2], z[3] }).ToArray();
        kistirYumruk = kistirKemik.Select(k => k.localRotation).ToArray();
        var ucler = new[] { ortaZ, yuzukZ, serceZ };
        for (int f = 0; f < 3; f++)
            for (int j = 1; j <= 3; j++)
            {
                var z = ucler[f];
                Vector3 eks = z[j].right, once = z[j].position - z[j - 1].position, sonra = z[j + 1].position - z[j].position;
                float simdi = Vector3.SignedAngle(Vector3.ProjectOnPlane(once, eks), Vector3.ProjectOnPlane(sonra, eks), eks);
                z[j].rotation = Quaternion.AngleAxis(KistirParmak[f][j - 1] - simdi, eks) * z[j].rotation;
            }
        Vector3 avuc = sol.bilek.position;
        foreach (var z in new[] { isaretZ, ortaZ, yuzukZ, serceZ }) avuc += z[1].position;
        avuc /= 5f;
        Vector3 t0 = basZ[4].position, i0 = isaretZ[4].position, m0 = (t0 + i0) * 0.5f, u = (i0 - t0).normalized;
        float aralik = kalinlik + 2f * KistirYastik;
        Vector3 m = avuc + (m0 - avuc) * KistirErisim;
        Vector3 tH = m - u * (aralik * 0.5f), iH = m + u * (aralik * 0.5f);
        for (int n = 0; n < 40; n++) { SilahInceleme.ParmakCcd(isaretZ, iH, false); SilahInceleme.ParmakCcd(basZ, tH, true); }
        kistirHedef = kistirKemik.Select(k => k.localRotation).ToArray();
        Quaternion bInv = Quaternion.Inverse(IcDonus(sol.bilek.rotation));
        Vector3 b0 = Ic(sol.bilek.position);
        basUcB = bInv * (Ic(basZ[4].position) - b0);
        isaretUcB = bInv * (Ic(isaretZ[4].position) - b0);
        avucB = bInv * (Ic(avuc) - b0);
        for (int i = 0; i < kistirKemik.Length; i++) kistirKemik[i].localRotation = kistirYumruk[i];
        kistirHazir = true;
    }

    // ağız: her 1 cm'lik sap diliminde en öndeki nokta; ağız çizgisi = öndeki en uca 3 cm'den yakın dilimler (üstten alta). Kalınlık:
    // kenarın 3-9 mm gerisindeki köşelerin yan genişliği (ortanca)
    void KenarHazirla()
    {
        kenar = null;
        if (balta == null) return;
        var on = new SortedDictionary<int, float>();
        var noktalar = new List<Vector3>();
        foreach (var mf in balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 p = balta.InverseTransformPoint(m.MultiplyPoint3x4(v));
                p = Vector3.Scale(p, balta.lossyScale);
                noktalar.Add(p);
                int dilim = Mathf.FloorToInt(p.y * 100f);
                if (!on.TryGetValue(dilim, out float z) || p.z > z) on[dilim] = p.z;
            }
        }
        if (on.Count == 0) return;
        float enUc = float.MinValue;
        foreach (var kv in on) enUc = Mathf.Max(enUc, kv.Value);
        var l = new List<Vector2>();
        foreach (var kv in on) if (kv.Value > enUc - 0.03f) l.Add(new Vector2((kv.Key + 0.5f) / 100f, kv.Value));
        l.Reverse();
        if (l.Count >= 3) kenar = l.ToArray();
        var kal = new List<float>();
        foreach (var kv in on)
        {
            if (kv.Value <= enUc - 0.03f) continue;
            float xMin = float.MaxValue, xMax = float.MinValue;
            foreach (var p in noktalar)
                if (Mathf.FloorToInt(p.y * 100f) == kv.Key && p.z < kv.Value - 0.003f && p.z > kv.Value - 0.009f) { xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x); }
            if (xMax > xMin) kal.Add(xMax - xMin);
        }
        if (kal.Count > 0) { kal.Sort(); kalinlik = Mathf.Clamp(kal[kal.Count / 2], 0.002f, 0.012f); }
    }

    // s: 0 üst uç, 1 alt uç (balta uzayı)
    Vector3 KenarNoktasi(float s)
    {
        if (kenar == null) return new Vector3(0f, Mathf.Lerp(0.245f, 0.135f, s), 0.075f);
        float f = Mathf.Clamp01(s) * (kenar.Length - 1);
        int i = Mathf.Min(kenar.Length - 2, Mathf.FloorToInt(f));
        Vector2 k = Vector2.Lerp(kenar[i], kenar[i + 1], f - i);
        return new Vector3(0f, k.x, k.y);
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // inceleme anında kıstırmanın ağırlığı (el gelişi / gidişi) ve kenardaki yer (üst %8'den alt %92'ye)
    public static float KistirAgirlik(float t) => Koreografi == 2 ? 0f : t < KistirGel ? 0f : t < KistirBas ? Yumusak((t - KistirGel) / (KistirBas - KistirGel))
        : t < KistirBirak ? 1f : t < KistirBit ? 1f - Yumusak((t - KistirBirak) / (KistirBit - KistirBirak)) : 0f;
    public static float KenarIlerleme(float t) => KistirUst + (KistirAlt - KistirUst) * Yumusak((t - KistirBas) / (KistirSon - KistirBas));

    // parmaklar yumruktan kıstırma duruşuna; bırakıştan sonra baş parmağın orta boğumu işaret parmağı üstünde bir kez gidip gelir (sürtme)
    void ParmaklariKur(float w, float zaman)
    {
        if (!kistirHazir) return;
        float wf = w;
        for (int i = 0; i < kistirKemik.Length; i++) kistirKemik[i].localRotation = Quaternion.Slerp(kistirYumruk[i], kistirHedef[i], wf);
        float o = (zaman - (KistirSon + 0.04f)) / 0.2f;
        if (wf > 0.01f && o > 0f && o < 1f) basZ[2].localRotation = Quaternion.AngleAxis(8f * Mathf.Sin(o * Mathf.PI * 2f), Vector3.right) * basZ[2].localRotation;
    }

    void KolHazirla(Kol k)
    {
        Vector3 s = Ic(k.ustKol.position), e = Ic(k.altKol.position), w = Ic(k.altKolUc.position);
        k.a = (e - s).magnitude;
        k.b = (w - e).magnitude;
        k.u0 = (e - s).normalized;
        k.f0 = (w - e).normalized;
        k.n0 = Vector3.Cross(k.u0, k.f0).normalized;
        k.sonNormal = k.n0;
        k.ustDinlenme = IcDonus(k.ustKol.rotation);
        k.altDinlenme = IcDonus(k.altKol.rotation);
        k.bilekDinlenme = IcDonus(k.bilek.rotation);
        k.bilekOfset = Ic(k.bilek.position) - w;
        // bilek kemiğinin kökü el bileği ekleminden ~5 cm ayrık: el eklemin etrafında dönsün diye bilek uzayında tut
        k.bilekYerel = Quaternion.Inverse(k.bilekDinlenme) * k.bilekOfset;
    }

    Vector3 IcYon(Vector3 d) => transform.parent != null ? transform.parent.InverseTransformDirection(d) : d;
    Vector3 Ic(Vector3 dunya) => transform.parent != null ? transform.parent.InverseTransformPoint(dunya) : dunya;
    Quaternion IcDonus(Quaternion dunya) => transform.parent != null ? Quaternion.Inverse(transform.parent.rotation) * dunya : dunya;
    Vector3 Dis(Vector3 ic) => transform.parent != null ? transform.parent.TransformPoint(ic) : ic;
    Quaternion DisDonus(Quaternion ic) => transform.parent != null ? transform.parent.rotation * ic : ic;

    public static Poz PozAl(Anahtar a)
    {
        return new Poz { konum = a.konum, donus = Quaternion.LookRotation(a.agiz.normalized, a.sap.normalized), dirsek = a.dirsek.normalized, sol = a.sol };
    }

    // 12.12 his: çevirme izi istenirse birleşik poz döner (dışarıdan Ornekle(Inceleme) çağıran araçlar da akan dönüşü görür)
    public static Poz Ornekle(Anahtar[] iz, float t) => iz != null && cevirme != null && ReferenceEquals(iz, cevirme) ? CevirmePozu(t, Vector3.up, sonBilekPivot * BilekPivotPay) : OrnekleIc(iz, t);

    // iz üstünde t anının pozu: konum Hermite (dur'da hız sıfır), dönüş anahtarlar arası yumuşak geçiş
    static Poz OrnekleIc(Anahtar[] iz, float t)
    {
        int n = iz.Length;
        if (t <= iz[0].t) return PozAl(iz[0]);
        if (t >= iz[n - 1].t) return PozAl(iz[n - 1]);
        int i = 0;
        while (i < n - 2 && t > iz[i + 1].t) i++;
        Anahtar a = iz[i], b = iz[i + 1];
        float h = b.t - a.t, u = (t - a.t) / h;
        float h00 = 2 * u * u * u - 3 * u * u + 1, h10 = u * u * u - 2 * u * u + u, h01 = -2 * u * u * u + 3 * u * u, h11 = u * u * u - u * u;
        Vector3 ma = Egim(iz, i) * h, mb = Egim(iz, i + 1) * h;
        Poz pa = PozAl(a), pb = PozAl(b);
        float s = u * u * (3f - 2f * u);
        return new Poz
        {
            konum = h00 * a.konum + h10 * ma + h01 * b.konum + h11 * mb,
            donus = Quaternion.Slerp(pa.donus, pb.donus, s),
            dirsek = Vector3.Slerp(pa.dirsek, pb.dirsek, s),
            sol = Mathf.Lerp(a.sol, b.sol, s),
        };
    }

    static Vector3 Egim(Anahtar[] iz, int i)
    {
        if (iz[i].dur || i == 0 || i == iz.Length - 1) return Vector3.zero;
        return (iz[i + 1].konum - iz[i - 1].konum) / (iz[i + 1].t - iz[i - 1].t);
    }

    Poz sonPoz = PozAl(Bosta);
    public Poz SonPoz => sonPoz;

    // yeni darbe o anki pozdan başlasın: ilk süre boyunca iz pozuna karışır
    public void Karistir(float sure)
    {
        baslangic = sonPoz;
        karisimSuresi = Mathf.Max(0.0001f, sure);
    }

    // 14.12: üç savuruşun yolu da sol gard yumruğunun üstünden geçiyordu; savuruşta izleme söner (sağ eli %25 izleyince sol kol karede 20-35 derece savruluyordu).
    // 17.12 (kullanıcı: "vururken sol elin işlevini arttır, gerçekte vuran birinin o eli o pozisyonda olmaz"): yumruk eskiden düz aşağı inip
    // yarım saniye kayboluyordu. Şimdi sol kol vuruşa katılır: kurulmada öne / yukarı gelir (karşı ağırlık, hedefi gösterir), darbede göğsün
    // yanına çekilir (gövdeyi döndüren çekiş, sap yolundan da çıkar), toparlanırken garda döner; ters savuruşta sola-geriye açılır.
    // Anahtarlar kamera uzayında, savuruşla aynı t; sol = -1 olan anahtar gardın kendisi (SolBosta)
    public const float SolKacisInis = 0.2f, SolKacisDonus = 0.25f, SolKacisHizi = 3.3f;
    float solKacisHedef, solKacisW;
    Vector3 solIz, solIzHiz;
    public float SolKacisAgirligi => solKacisW;

    static Anahtar SolGard(float t) => new Anahtar(t, Vector3.zero, Vector3.right, Vector3.forward, Vector3.down, -1f);
    // çekişi omuz ve dirsek paylaşır: dirsek açılır, omuz kolu aşağı-geri indirir, yumruk sol kalçanın yanına gider. Göğse çekince alttan dönen
    // baltanın yolundaydı (parmak 1 cm içinden geçiyordu), aşağı-geri hedefe çekince kol düzlemi 70 derece dönüp üst kol karede 15-19 derece
    // burkuluyordu, yalnız dirsekle açınca dirsek karede 7 derece dönüyordu (60 fps). Pozlar gardın kolunun döndürülmüş hâli (kamera uzayı,
    // ölçülen gard kolundan): önce dirsek ekseni etrafında, sonra omuzda aşağı-sola eğen eksen etrafında; dirsek yönü onunla döner
    static readonly Vector3 GardDirsek = new Vector3(-0.6f, -1f, 0f), GardKonum = new Vector3(-0.128f, -0.098f, 0.520f);
    static readonly Vector3 GardSap = new Vector3(0.968f, -0.186f, -0.166f), GardAgiz = new Vector3(0.237f, 0.477f, 0.846f);
    static Anahtar SolDuz(float t, float dirsekAci, float omuzAci, bool dur = false)
    {
        // eksi dirsek açısı dirseği açar, artı omuz açısı kolu aşağı-geri indirir
        Vector3 omuz = new Vector3(-0.058f, -0.058f, 0.196f), dirsek = new Vector3(-0.211f, -0.297f, 0.224f);
        Quaternion q = Quaternion.AngleAxis(dirsekAci, new Vector3(-0.822f, 0.493f, -0.285f));
        Quaternion o = Quaternion.AngleAxis(omuzAci, new Vector3(0.796f, -0.597f, 0.098f));
        Vector3 k = dirsek + q * (GardKonum - dirsek);
        return new Anahtar(t, omuz + o * (k - omuz), o * (q * GardSap), o * (q * GardAgiz), o * GardDirsek, 0f, dur);
    }

    // sağdan: kurulmada kol hedefe uzanır (yumruk öne-ortaya), darbeyle sol kalçaya çekilir, sağ el alttan dönerken o da garda kalkar
    public static Anahtar[] SolSagdan =
    {
        SolGard(0f),
        new Anahtar(0.055f, new Vector3(-0.100f, -0.080f, 0.560f), GardSap, GardAgiz, GardDirsek),
        SolDuz(0.14f, -13f, 11f),
        SolDuz(0.22f, -27f, 23f, true),
        SolDuz(0.31f, -28f, 24f),
        SolDuz(0.43f, -10f, 8f),
        SolGard(0.60f),
    };
    // soldan (yalnız zincirde, sağdanın çekişinden): sağ kol sola sarılırken yumruk aşağıda kalır, darbede kol biraz daha geri açılır
    public static Anahtar[] SolSoldan =
    {
        SolDuz(0f, -28f, 24f),
        SolDuz(0.075f, -30f, 26f, true),
        SolDuz(0.20f, -34f, 30f),
        SolDuz(0.30f, -24f, 20f),
        SolDuz(0.44f, -10f, 8f),
        SolGard(0.58f),
    };
    // üstten: balta kalkarken sol kol öne kalkar ve bekler (karşı ağırlık), balta inerken sol alta savrulur, takip boyunca orada, sonra garda
    static readonly Vector3 KalkSap = new Vector3(0.885f, -0.382f, -0.265f), KalkAgiz = new Vector3(0.464f, 0.688f, 0.557f);
    public static Anahtar[] SolUstten =
    {
        SolGard(0f),
        new Anahtar(0.12f, new Vector3(-0.124f, -0.062f, 0.528f), new Vector3(0.934f, -0.277f, -0.225f), new Vector3(0.350f, 0.595f, 0.723f), GardDirsek),
        new Anahtar(0.28f, new Vector3(-0.126f, -0.032f, 0.515f), KalkSap, KalkAgiz, GardDirsek),
        new Anahtar(0.345f, new Vector3(-0.122f, -0.027f, 0.530f), KalkSap, KalkAgiz, GardDirsek, dur: true),
        SolDuz(0.45f, -13f, 11f),
        SolDuz(0.56f, -27f, 23f, true),
        SolDuz(0.66f, -28f, 24f, true),
        SolDuz(0.82f, -10f, 8f),
        SolGard(1.0f),
    };
    // zincirde / sekmede / bitişte sol kol bıraktığı pozdan bu sürede yeni hedefe geçer (0.12'de soldan -> sağdan zincirinde yumruk
    // garda kalkıp yine iniyor, üst kol karede 19 derece dönüyordu)
    public static float SolVurusGecis = 0.2f;
    Anahtar[] solVurusIz, solOncekiIz;
    float solVurusT, solOncekiT = -1f, solGecisU = 1f;
    Poz solSon, solGecisBas;
    bool solSonVar;

    static bool SolKacar(Anahtar[] iz) => iz == Sagdan || iz == Soldan || iz == Ustten;
    static Anahtar[] SolIzi(Anahtar[] iz) => iz == Sagdan ? SolSagdan : iz == Soldan ? SolSoldan : iz == Ustten ? SolUstten : null;

    static Poz SolIzPozu(Anahtar[] iz, float t)
    {
        for (int i = 0; i < iz.Length; i++)
            if (iz[i].sol < 0f) iz[i] = new Anahtar(iz[i].t, SolBosta.konum, SolBosta.sap, SolBosta.agiz, SolBosta.dirsek, -1f, iz[i].dur);
        return OrnekleIc(iz, t);
    }

    public static Vector3 SolYerAc = new Vector3(0f, -0.02f, -0.10f);

    // koşu kolu (kamera uzayı): öndeyken yumruk sol altta tam görünür, arkadayken üstü ekranın kenarında kalır. Bir döngü iki adım (HareketHissi.Faz)
    public static Anahtar SolKosuOn = new Anahtar(0f, new Vector3(-0.12f, -0.095f, 0.43f), new Vector3(0.176f, 0.835f, -0.522f), new Vector3(0.150f, 0.501f, 0.852f), new Vector3(-0.5f, -1f, -0.3f));
    public static Anahtar SolKosuArka = new Anahtar(0f, new Vector3(-0.15f, -0.15f, 0.34f), new Vector3(-0.031f, 0.995f, -0.096f), new Vector3(0.099f, 0.099f, 0.990f), new Vector3(-0.4f, -1f, -0.6f));
    public static float SolKosuFaz = 0f, SolKosuGecis = 3f;
    float solKosW;
    public float SolKosuAgirligi => solKosW;

    static Poz SolKosuPozu()
    {
        float faz = HareketHissi.Etkin != null ? HareketHissi.Etkin.Faz : Time.time * Mathf.PI * 2f * 1.95f;
        float s = 0.5f + 0.5f * Mathf.Sin(faz + SolKosuFaz);
        return Poz.Karistir(PozAl(SolKosuArka), PozAl(SolKosuOn), s);
    }
    const float YerAcBas = 1.25f, YerAcTam = 1.50f, YerAcBit = 2.05f, YerAcSon = 2.35f, YerAcIptal = 0.45f;
    float solYerW;
    public float SolYerAcAgirligi => solYerW;

    public void Oynat(Anahtar[] iz, float t, Vector3 titreme)
    {
        if (iz != null && SolKacar(iz))
        {
            float son = iz[iz.Length - 1].t;
            // zincirde (sağdan -> soldan) yumruk aşağıda kalır, yeni savuruşun başında yukarı sekmez
            float giris = Mathf.Max(Mathf.SmoothStep(0f, 1f, t / SolKacisInis), t < SolKacisInis ? solKacisW : 0f);
            solKacisHedef = giris * (1f - Mathf.SmoothStep(0f, 1f, (t - (son - SolKacisDonus)) / SolKacisDonus));
        }
        solVurusIz = SolIzi(iz);
        solVurusT = t;
        Poz p = iz != null ? Ornekle(iz, t) : PozAl(Bosta);
        if (iz != null && t < karisimSuresi)
        {
            float u = t / karisimSuresi;
            p = Poz.Karistir(baslangic, p, u * u * (3f - 2f * u));
        }
        p.konum += titreme;
        // savuruş yokken (boşta) önkol burulması doğal dala çözülür
        bostaOynat = iz == null;
        Uygula(p);
        bostaOynat = false;
    }

    // incelemeZamani: inceleme izindeki an (yoksa -1; sol elin parmak süzmesi için), incelemeAgirlik: iptalde sönüş,
    // iptalGecen: iptalden beri geçen süre (avuçtaki dönüş ileri tamamlanır; iptal yoksa -1)
    public void Uygula(Poz kameraPozu, float incelemeZamani = -1f, float incelemeAgirlik = 1f, float iptalGecen = -1f)
    {
        UygulaIc(kameraPozu, incelemeZamani, incelemeAgirlik, iptalGecen);
        GardIsigi();
    }

    void UygulaIc(Poz kameraPozu, float incelemeZamani, float incelemeAgirlik, float iptalGecen)
    {
        Hazirla();
        sonPoz = kameraPozu;
        transform.localPosition = kokKonum;
        transform.localRotation = kokDonus;

        // sol gard pozu kamera uzayında hesaplanır, sonra ikisi de silah kökü uzayına
        Poz g = PozAl(SolBosta);
        // savuruş ağırlığı (ölçüm için); hedef yalnız Oynat'ta kurulur (inceleme / boşta kendiliğinden söner)
        solKacisW = Mathf.MoveTowards(solKacisW, solKacisHedef, Time.deltaTime * SolKacisHizi);
        solKacisHedef = 0f;
        // izleme 0.05 sn yumuşar: bomba savuruşu kesince sağ el tek karede boşta pozuna atlıyor, sol kol onunla sıçramasın
        Vector3 izHedef = (kameraPozu.konum - Bosta.konum) * SolIzlemePayi;
        if (incelemeZamani >= 0f || Time.deltaTime <= 0f) { solIz = izHedef; solIzHiz = Vector3.zero; }
        else solIz = Vector3.SmoothDamp(solIz, izHedef, ref solIzHiz, 0.05f, Mathf.Infinity, Time.deltaTime);
        g.konum += solIz;
        // fırlatıp yakalarken yumruk göğse çekilir, takla atan sapın dairesinin önünde kalır (sapın ucu eli sıyırıyordu); iptalde balta avuca düşene kadar böyle kalır
        float yerHedef = Koreografi == 2 && incelemeZamani >= 0f ? Yumusak((incelemeZamani - YerAcBas) / (YerAcTam - YerAcBas)) * (1f - Yumusak((incelemeZamani - YerAcBit) / (YerAcSon - YerAcBit))) : 0f;
        if (iptalGecen >= 0f && iptalGecen < YerAcIptal) yerHedef = Mathf.Max(yerHedef, solYerW);
        solYerW = yerHedef >= solYerW || Time.deltaTime <= 0f ? yerHedef : Mathf.MoveTowards(solYerW, yerHedef, Time.deltaTime / 0.4f);
        g.konum += SolYerAc * Yumusak(solYerW);
        // koşarken sol kol adımla öne-yukarı gelip arkaya iner (baltanın koşu dönüşüne bağlanınca ekrandan çıkıp kayboluyordu)
        float kosHedef = SilahSalinim.KosuAgirligi;
        solKosW = Time.deltaTime <= 0f ? kosHedef : Mathf.MoveTowards(solKosW, kosHedef, Time.deltaTime * SolKosuGecis);
        float kosW = Yumusak(solKosW);
        if (kosW > 0.001f) g = Poz.Karistir(g, SolKosuPozu(), kosW);
        // vuruşta sol kol kendi izinde; iz değişince (zincir, sekme, bitiş) bıraktığı pozdan geçer
        Anahtar[] vIz = solVurusIz;
        solVurusIz = null;
        if (vIz != solOncekiIz || (vIz != null && solVurusT < solOncekiT - 1e-4f))
        {
            if (solSonVar) { solGecisBas = solSon; solGecisU = 0f; }
        }
        solOncekiIz = vIz;
        solOncekiT = vIz != null ? solVurusT : -1f;
        if (vIz != null) g = SolIzPozu(vIz, solVurusT);
        if (solGecisU < 1f)
        {
            solGecisU = Mathf.Min(1f, solGecisU + Time.deltaTime / Mathf.Max(0.01f, SolVurusGecis));
            g = Poz.Karistir(solGecisBas, g, Yumusak(solGecisU));
        }
        solSon = g;
        solSonVar = true;
        // silah değiştirme / bomba / onarım silah kökünü indirir: poz kamera uzayında kurulduğu için balta ekranda asılı kalıyordu, kökün hareketi poza da uygulanır
        Transform koku = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (koku != null && koku == transform.parent)
        {
            KokleTasi(koku, ref kameraPozu);
            KokleTasi(koku, ref g);
        }
        // shift ile koşarken balta silahlar gibi koşu pozuna; sol el kendi koşusunda
        var salinim = SilahSalinim.Etkin;
        if (salinim != null && SilahSalinim.KosuAgirligi > 0.001f)
            salinim.KosuDonusu(ref kameraPozu.konum, ref kameraPozu.donus, ref kameraPozu.dirsek);
        // 10.12: kıstırırken balta yerinde durur (sağ el tutar), sol el ağız boyunca kayar
        float wk = incelemeZamani >= 0f ? KistirAgirlik(incelemeZamani) * Mathf.Clamp01(incelemeAgirlik) : 0f;
        // iptalde (0.2 sn) ya da inceleme bitince sol el bir karede garda sıçramasın: ağırlık en çok KistirDonusSuresi'nde söner, kıstırma
        // o anki yerinden bırakılır
        float kz = incelemeZamani;
        bool birakiyor = false;
        if (wk < sonWk)
        {
            float enAz = sonWk - Time.deltaTime / KistirDonusSuresi;
            if (wk < enAz) { wk = enAz; kz = sonZaman; birakiyor = true; }
        }
        if (wk > 0.001f && incelemeZamani >= 0f && kz == incelemeZamani) sonZaman = incelemeZamani;
        if (wk <= 0.001f) { wk = 0f; sonPhi = float.NaN; }
        sonWk = wk;
        Poz kp = kameraPozu;
        Poz p = KameradanIce(kameraPozu);
        gardKamera = g.konum;
        g = KameradanIce(g);

        // sağ: bilek baltayı kavrama noktasından tutacak yerde
        Quaternion sagBilek = p.donus * Quaternion.Inverse(sagTutusDonus);
        Vector3 sagHedef = p.konum - sagBilek * sagTutusKonum;
        float elAc = Koreografi == 2 && incelemeZamani >= 0f ? ElAcilma(incelemeZamani) * Mathf.Clamp01(incelemeAgirlik) : 0f;
        bool incelemede = incelemeZamani >= 0f || incelemeAgirlik < 0.999f;
        burulmaCoz = (Koreografi == 2 && incelemede) || bostaOynat;
        float sagBurulma0 = sag.sonBurulma, sagHiz0 = sag.burulmaHiz; Vector3 sagNormal0 = sag.sonNormal;
        KolCoz(sag, sagHedef, p.dirsek, sagBilek, 1f);
        // incelemede bilek gevşetme: el (ve çocuğu balta) bilek etrafında önkola doğru döner; kavrama noktası kaydığı için sol el / uçuş düzeltilmiş pozu kullanır
        // yalnız çevirme koreografisinde (kıstırma kamera pozuna göre kurulur, el oynarsa parmaklar ağzı 18 cm ıskalıyordu)
        bool gevset = Koreografi == 2 && incelemede && elEksenHazir && BilekEsik < 90f;
        if (gevset)
        {
            Quaternion el2 = BilekGevset(sagBilek, elEksenR, sag.sonOnkol, BilekEsik);
            if (el2 != sagBilek)
            {
                // bilek EKLEMİ yerinde kalır (kol çözümü aynı), el kemiği onun etrafında döner; el kemiği hedefi buna göre kurulur
                Vector3 eklem = sagHedef - sagBilek * sag.bilekYerel;
                sag.sonBurulma = sagBurulma0; sag.burulmaHiz = sagHiz0; sag.sonNormal = sagNormal0;
                sagBilek = el2;
                sagHedef = eklem + sagBilek * sag.bilekYerel;
                KolCoz(sag, sagHedef, p.dirsek, sagBilek, 1f);
                p.donus = sagBilek * sagTutusDonus;
                p.konum = sagHedef + sagBilek * sagTutusKonum;
            }
        }
        // 12.12 his: balta bilekte çocuk; el açıkken el pozunda, avuçta döner; uçuş her karede bırakış anının analitik pozundan (karışım yok),
        // CevirSon'da tam avuçta. İptalde avuçtaki dönüş ileri tamamlanır
        if (balta != null) { balta.localPosition = baltaYerelKonum; balta.localRotation = baltaYerelDonus; }
        SonCevirme = 0f; SonFirlatma = 0f; SonSapCevirme = 0f; SonSapToplam = 0f; SonTepkiBurgu = 0f;
        bool cevir = Koreografi == 2 && incelemeZamani >= 0f;
        float w2 = Mathf.Clamp01(incelemeAgirlik);
        if (cevir) SagElAcIncele(incelemeZamani, w2); else { SagElAc(elAc); parmakTaze = true; }
        if (balta != null && elAc > 0.001f) { balta.position = Dis(p.konum); balta.rotation = DisDonus(p.donus); }
        bool ucus = false;
        if (balta != null && cevir)
        {
            float z = incelemeZamani;
            float sw = iptalGecen >= 0f ? IptalSapAcisi(z, iptalGecen, SilahInceleme.BaltaIptalSuresi) : SapCevirmeAcisi(z);
            if (sw > 0.01f && sw < 359.99f)
            {
                Vector3 sapY = p.donus * Vector3.up;
                Quaternion qs = Quaternion.AngleAxis(sw, sapY) * p.donus;
                float wr = iptalGecen >= 0f ? 0f : SapDonusHizi(z) / SapTepeHizi;
                balta.position = Dis(p.konum);
                balta.rotation = DisDonus(Quaternion.AngleAxis(SapYalpa * wr, qs * Vector3.right) * qs);   // yalpa yalnız baltada
                SonSapCevirme = sw;
            }
            SonSapToplam = SonSapCevirme + SapYuvarlanma(z) * w2;
            SonTepkiBurgu = YakalamaTepkiAci(z) * w2;
            if (z > CevirBas && z < CevirSon)
            {
                float th = CevirmeAcisi(z), h = FirlatYukseklik(z);
                Poz pb = TabanPozu();
                // sap ucu önce yukarı gider (elin içinden geçmesin)
                Vector3 sapY = pb.donus * Vector3.up, yukari = IcYon(Vector3.up);
                Vector3 eksen = Vector3.Cross(yukari, sapY);
                if (eksen.sqrMagnitude < 1e-6f) eksen = pb.donus * Vector3.right;
                eksen.Normalize();
                Vector3 kutle0 = pb.konum + sapY * FirlatKutle;
                Quaternion R = Quaternion.AngleAxis(th, eksen);
                balta.position = Dis(kutle0 + yukari * h + R * (pb.konum - kutle0));
                balta.rotation = DisDonus(R * pb.donus);
                SonCevirme = th; SonFirlatma = h; ucus = true;
                kapAcik = ElAcilma(z) * w2;
            }
        }
        // uçuştayken saldırı: havadaki balta 0.06 sn'de ele kapılır (ışınlanmasın), açık parmaklar onunla kapanır
        if (ucus) { kapKonum = Ic(balta.position); kapDonus = IcDonus(balta.rotation); kapBas = -1f; }
        else if (oncekiUcus && !cevir && balta != null) kapBas = Time.time - Time.deltaTime;
        oncekiUcus = ucus;
        if (kapBas >= 0f && balta != null)
        {
            float u = (Time.time - kapBas) / KapmaSuresi;
            if (u >= 1f || cevir) kapBas = -1f;
            else
            {
                float s = Yumusak(u);
                balta.position = Dis(Vector3.Lerp(kapKonum, Ic(balta.position), s));
                balta.rotation = DisDonus(Quaternion.Slerp(kapDonus, IcDonus(balta.rotation), s));
                SagElAc(kapAcik * (1f - s));
            }
        }

        // sol: sapı tutmuyorken yumruk sol altta gardda (sağ eli biraz izler), iki elde sapın üst tarafında
        // 11.12: incelemede / iptalde sol el sapı bir karede bırakmasın (kol 0.2 sn'de garda sıçrıyordu): ağırlık en çok 0.5 sn'de söner
        // bırakırken sol elin sap hedefi bıraktığı andaki balta pozunda donar (balta avuca yatarken / iptalde Bosta'ya dönerken el onu izleyip
        // bileği katlıyor, kolu karede 30-110 derece savuruyordu); ağırlık en çok 0.3 sn'de söner (gard 28 cm uzakta: üst kol karede ~9 derece)
        float ws = Mathf.Clamp01(p.sol);
        if (incelemede && ws < sonSol - 1e-4f)
        {
            ws = Mathf.Max(ws, sonSol - Time.deltaTime / 0.3f);
            if (!solBirakiyor) { solBirakiyor = true; solBirakPoz = p; }
        }
        else if (ws >= sonSol - 1e-4f) solBirakiyor = false;
        if (!incelemede) solBirakiyor = false;
        sonSol = ws;
        Poz pSol = solBirakiyor ? solBirakPoz : p;
        // ağırlık anahtarlarda zaten yumuşak (Ornekle); üstüne ikinci yumuşatma tepe hızı 1.5 kat artırıp üst kolu karede 15-17 derece sıçratıyordu
        float w = ws;
        sol.ustKol.localScale = solOlcek;
        Vector3 gardKonum = g.konum;
        Quaternion gardBilek = g.donus * Quaternion.Inverse(solTutusDonus);
        Vector3 gardHedef = gardKonum - gardBilek * solTutusKonum;
        KistirAgirligi = wk;
        ParmaklariKur(wk, kz);
        // bırakırken el baltayı izlemez (iptalde balta 0.2 sn'de yerine dönüyor, el onunla dönünce bilek 90 dereceye kırılıyordu): bıraktığı
        // yerden garda
        if (!birakiyor) sonKp = kp;
        if (wk > 0.001f && kistirHazir && Kamera() != null && kz >= 0f) { KistirUygula(birakiyor ? sonKp : kp, kz, wk, gardHedef, gardBilek, g.dirsek); return; }
        if (w <= 0.001f) { solKarEksen = Vector3.zero; solKarAci = 0f; KolCoz(sol, gardHedef, g.dirsek, gardBilek, 1f); return; }
        float kavramaY = solKavramaY;
        Vector3 kavrama = pSol.konum + pSol.donus * new Vector3(0f, kavramaY, 0f);
        Quaternion solBilek = pSol.donus * Quaternion.AngleAxis(SolKavramaBurgu, Vector3.up) * Quaternion.Inverse(solTutusDonus);
        Vector3 solHedef = kavrama - solBilek * solTutusKonum;
        Vector3 solDirsek = Vector3.Slerp(g.dirsek, new Vector3(-1f, -0.6f, -0.3f), w).normalized;
        Quaternion solEl = SurekliKarisim(gardBilek, solBilek, w, ref solKarEksen, ref solKarAci);
        float solBurulma0 = sol.sonBurulma, solHiz0 = sol.burulmaHiz; Vector3 solNormal0 = sol.sonNormal;
        KolCoz(sol, Vector3.Lerp(gardHedef, solHedef, w), solDirsek, solEl, 1f);
        // bilek gevşetme (sol): el kavrama noktası etrafında önkola doğru döner, bilek hedefi yeniden kurulur
        if (gevset)
        {
            Quaternion el2 = BilekGevset(solEl, elEksenL, sol.sonOnkol, BilekEsik);
            if (el2 != solEl)
            {
                sol.sonBurulma = solBurulma0; sol.burulmaHiz = solHiz0; sol.sonNormal = solNormal0;
                Vector3 kavramaSimdi = Vector3.Lerp(gardHedef + solEl * solTutusKonum, kavrama, w);
                KolCoz(sol, kavramaSimdi - el2 * solTutusKonum, solDirsek, el2, 1f);
            }
        }
    }

    static Quaternion BilekGevset(Quaternion el, Vector3 elEksenYerel, Vector3 onkol, float esik)
    {
        if (onkol.sqrMagnitude < 1e-6f) return el;
        Vector3 e = el * elEksenYerel;
        float aci = Vector3.Angle(e, onkol);
        if (aci <= esik) return el;
        Vector3 eks = Vector3.Cross(e, onkol);
        if (eks.sqrMagnitude < 1e-8f) return el;
        // yumuşak diz: eşiğin 10 derece üstüne kadar düzeltme kademeli (sert eşik devreye girince sol üst kol karede 13 derece sıçrıyordu)
        float fazla = aci - esik;
        return Quaternion.AngleAxis(fazla * Mathf.Clamp01(fazla / 10f), eks.normalized) * el;
    }

    Vector3 solKarEksen; float solKarAci;
    // önkol burulmasının doğal dala yumuşama süresi (sn) ve en büyük hızı (derece / sn); o karede açık mı (Uygula'da kurulur)
    public static float BurulmaYumusama = 0.10f, BurulmaAzamiHiz = 240f;
    bool burulmaCoz, bostaOynat;
    // a'dan b'ye w kadar dönüş; eksen bir önceki kareyle aynı yarı küreden seçilir (b*a^-1 ~180 dereceyken Slerp'in kısa yolu kare kare
    // yön değiştirip eli 180 derece sıçratıyordu). Önceki açı 90'ı aşmışsa süreklilik korunur, küçükken eksen gürültüsü sayılmaz
    static Quaternion SurekliKarisim(Quaternion a, Quaternion b, float w, ref Vector3 eksen, ref float aci)
    {
        (b * Quaternion.Inverse(a)).ToAngleAxis(out float ac, out Vector3 e);
        if (float.IsNaN(e.x) || e.sqrMagnitude < 1e-6f) { eksen = Vector3.zero; aci = 0f; return a; }
        e.Normalize();
        if (aci > 90f && Vector3.Dot(e, eksen) < 0f) { e = -e; ac = 360f - ac; }
        eksen = e; aci = ac;
        return Quaternion.AngleAxis(ac * w, e) * a;
    }

    // sol el gardan, ağzın dışından (kenar ağız yönünde) açık kıstırmayla gelir; kenar iki parmağın arasına girer, üst uçtan alt uca kayar;
    // bırakışta el kenardan 1.5 cm dışarı açılır, baş parmak işarete sürtülür, garda döner. Kıstırma çizgisi bıçağın yüz normali
    // (baş parmak kameraya bakan yüzde), avuç ağzın dışında
    void KistirUygula(Poz kp, float zaman, float w, Vector3 gardHedef, Quaternion gardBilek, Vector3 gardDirsek)
    {
        Transform k = Kamera();
        float s = KenarIlerleme(zaman);
        KenarKonumu = s;
        Vector3 E = kp.konum + kp.donus * KenarNoktasi(s);
        Vector3 agiz = kp.donus * Vector3.forward, yan = kp.donus * Vector3.right;
        Vector3 yuz = Vector3.Dot(yan, -E) >= 0f ? yan : -yan;
        float birak = Yumusak((zaman - KistirSon) / 0.1f);
        Vector3 M = E + agiz * (-KistirDerinlik + 0.03f * (1f - w) + 0.015f * birak);
        Vector3 u = -yuz;
        Vector3 v0 = Vector3.ProjectOnPlane(agiz, u).normalized;
        Vector3 uh = (isaretUcB - basUcB).normalized, mh = (isaretUcB + basUcB) * 0.5f;
        Vector3 vh = Vector3.ProjectOnPlane(avucB - mh, uh).normalized;
        Quaternion q0 = Quaternion.LookRotation(u, v0) * Quaternion.Inverse(Quaternion.LookRotation(uh, vh));
        // elin ekseni (bilekten avuca) kıstırma çizgisi etrafında omuzdan kıstırma noktasına giden yöne çevrilir: bilek düz kalır
        // 11.12 (kullanıcı: "elin kendisi, kol ve bilek çok kötü"): elin ekseni omuza değil dirseğe (önkolun kendi başladığı yere) bakar; omuza bakınca dirsek
        // yana açıkken önkol ile el arasında boşuna bir kırılma kalıyordu. KistirEksenDirsek 0 = omuz, 1 = dirsek
        Vector3 omuz = k.InverseTransformPoint(Vector3.Lerp(sol.ustKol.position, sol.altKol.position, KistirEksenDirsek));
        Vector3 eksenEl = q0 * avucB.normalized;
        float phi = Vector3.SignedAngle(Vector3.ProjectOnPlane(eksenEl, u), Vector3.ProjectOnPlane(M - omuz, u), u) + KistirAvucAci;
        if (!float.IsNaN(sonPhi)) phi = sonPhi + Mathf.DeltaAngle(sonPhi, phi) * (1f - Mathf.Exp(-Time.deltaTime / 0.08f));
        sonPhi = phi;
        Quaternion elKam = Quaternion.AngleAxis(phi, u) * q0;
        Quaternion elIc = IcDonus(k.rotation * elKam);
        Vector3 bilekHedef = Ic(k.TransformPoint(M)) - elIc * mh;
        Vector3 dirsek = Vector3.Slerp(gardDirsek, IcYon(k.TransformDirection(KistirDirsek.normalized)), w).normalized;
        KolCoz(sol, Vector3.Lerp(gardHedef, bilekHedef, w), dirsek, Quaternion.Slerp(gardBilek, elIc, w), 1f);
        SonParmakUcu = (basZ[4].position + isaretZ[4].position) * 0.5f;
        SonKenarNoktasi = k.TransformPoint(E);
    }

    Vector3 solOlcek = Vector3.one;

    // koyu eldiven gece kara kütle gibi duruyordu: gard yumruğuna sağ üst-arkadan kısa, gölgesiz, soluk bir spot (incelemedeki dolgu gibi)
    public static float GardDolgu = 0.06f, GardDolguGunduz = 0.6f;
    const float GardDolguMenzil = 0.5f, GardDolguAci = 40f, GardDolguIc = 18f, GardOrtamEsigi = 2f;
    static readonly Vector3 GardDolguOfset = new Vector3(0.05f, 0.10f, -0.17f), GardBasMerkez = new Vector3(0f, 0.19f, 0f);
    static readonly Color GardDolguRengi = new Color(1f, 0.88f, 0.74f);
    Light gardIsik;
    GeceGunduzSistemi gardGun;
    Light[] gardIsiklar;
    Vector3 gardKamera;
    float gardGunArama = -9f, gardTarama = -9f, gardOrtam = -1f, gardCelik = 1f;
    public Light GardIsik => gardIsik;
    public float GardDolguSiddeti => gardIsik != null && gardIsik.enabled ? gardIsik.intensity : 0f;

    void GardIsigi()
    {
        Transform k = Kamera();
        if (!Application.isPlaying || k == null) return;
        if (gardGun == null && Time.unscaledTime - gardGunArama > 1f) { gardGunArama = Time.unscaledTime; gardGun = FindObjectOfType<GeceGunduzSistemi>(); }
        float gece = gardGun != null ? gardGun.GeceAgirligi : 1f;
        if (YagmurluHava.Aktif != null) gece = 1f;
        // yumruk sapı tutarken / kıstırırken ve vuruşta göğse çekilip ekrandan inerken söner
        float birak = Mathf.Max(KistirAgirligi, sonSol);
        float inis = Mathf.SmoothStep(0f, 1f, (SolBosta.konum.y - gardKamera.y - 0.05f) / 0.12f);
        float s = GardDolgu * Mathf.Lerp(GardDolguGunduz, 1f, gece) * (1f - birak) * (1f - 0.7f * inis);
        if (SonVurusKamerasi.Suruyor) s = 0f;
        if (s > 0.0005f)
        {
            if (gardIsik == null)
            {
                gardIsik = new GameObject("BaltaGardDolgu").AddComponent<Light>();
                gardIsik.type = LightType.Spot; gardIsik.spotAngle = GardDolguAci; gardIsik.innerSpotAngle = GardDolguIc; gardIsik.range = GardDolguMenzil;
                gardIsik.shadows = LightShadows.None; gardIsik.color = GardDolguRengi; gardIsik.renderMode = LightRenderMode.ForcePixel;
            }
            if (gardIsik.transform.parent != k) gardIsik.transform.SetParent(k, false);
            gardIsik.transform.localPosition = gardKamera + GardDolguOfset;
            gardIsik.transform.localRotation = Quaternion.LookRotation(gardKamera - Vector3.up * 0.01f - gardIsik.transform.localPosition, Vector3.up);
            // lamba altında zaten aydınlık: 0.3 sn yumuşak
            float e = GardOrtam(gardIsik.transform.position);
            gardOrtam = gardOrtam < 0f ? e : Mathf.Lerp(gardOrtam, e, 1f - Mathf.Exp(-Time.deltaTime / 0.3f));
            s *= Mathf.Clamp01(1f - gardOrtam / GardOrtamEsigi);
            // çelik baş koniye girerse parlamasın
            float hedefK = 1f;
            if (balta != null)
            {
                Vector3 bas = balta.TransformPoint(GardBasMerkez) - gardIsik.transform.position;
                if (bas.magnitude < GardDolguMenzil + 0.15f) hedefK = Mathf.SmoothStep(0f, 1f, (Vector3.Angle(gardIsik.transform.forward, bas) - GardDolguAci * 0.5f) / 9f);
            }
            gardCelik = hedefK < gardCelik ? hedefK : Mathf.MoveTowards(gardCelik, hedefK, 6f * Time.deltaTime);
            s *= gardCelik;
        }
        if (gardIsik == null) return;
        gardIsik.intensity = s;
        bool acik = s > 0.0005f;
        if (gardIsik.enabled != acik) gardIsik.enabled = acik;
    }

    // ellerin yanında sahne ışıklarının (lamba, fener) kabaca toplamı
    float GardOrtam(Vector3 p)
    {
        if (gardIsiklar == null || Time.unscaledTime - gardTarama > 1f || Time.unscaledTime < gardTarama) { gardTarama = Time.unscaledTime; gardIsiklar = FindObjectsOfType<Light>(); }
        var inc = SilahInceleme.Instance;
        float e = 0f;
        foreach (var l in gardIsiklar)
        {
            if (l == null || l == gardIsik || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0f || l.type == LightType.Directional) continue;
            if (inc != null && (l == inc.DolguIsigi || l == inc.ParlitiIsigi)) continue;
            Vector3 f = p - l.transform.position;
            float d2 = f.sqrMagnitude, r2 = l.range * l.range;
            if (d2 >= r2) continue;
            float pen = 1f - (d2 / r2) * (d2 / r2);
            float a = l.intensity / Mathf.Max(d2, 0.01f) * pen * pen;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, f), yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                a *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            e += a * (0.2126f * l.color.r + 0.7152f * l.color.g + 0.0722f * l.color.b);
        }
        return e;
    }

    void OnDisable() { if (gardIsik != null) gardIsik.enabled = false; }
    void OnDestroy() { if (gardIsik != null) Destroy(gardIsik.gameObject); }

    // kökün (SilahKoku) yerel kayması / dönüşü kadar taşır; kök yerindeyken poz değişmez
    static void KokleTasi(Transform koku, ref Poz p)
    {
        Vector3 lp = koku.localPosition;
        Quaternion lr = koku.localRotation;
        p.konum = lp + lr * p.konum;
        p.donus = lr * p.donus;
        p.dirsek = lr * p.dirsek;
    }

    // iki kemikli IK: omuz sabit, bilek kemiği hedefe; elin dönüşü (agirlik kadar) verilen dönüş, gerisi önkolu izler.
    // önkol, elin kendi ekseni etrafındaki burulmasının yarısını alır (bilek derisi bükülmesin)
    void KolCoz(Kol k, Vector3 bilekHedef, Vector3 dirsekYonu, Quaternion elDonusu, float agirlik)
    {
        // önkolun ucu (bilek eklemi) bilek kemiğinin kökünden el dönüşüyle ayrık
        Quaternion elTahmin = agirlik >= 0.999f ? elDonusu : Quaternion.Slerp(k.sonEl, elDonusu, agirlik);
        Vector3 hedef = bilekHedef - elTahmin * k.bilekYerel;
        Vector3 s = Ic(k.ustKol.position);
        Vector3 d = hedef - s;
        float uzunluk = Mathf.Clamp(d.magnitude, Mathf.Abs(k.a - k.b) + 0.01f, (k.a + k.b) * 0.995f);
        Vector3 yon = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.forward;
        Vector3 w = s + yon * uzunluk;
        float cosA = (k.a * k.a + uzunluk * uzunluk - k.b * k.b) / (2f * k.a * uzunluk);
        float boy = k.a * cosA, yukseklik = Mathf.Sqrt(Mathf.Max(0f, k.a * k.a - boy * boy));
        Vector3 kutup = Vector3.ProjectOnPlane(dirsekYonu, yon);
        if (kutup.sqrMagnitude < 1e-6f) kutup = Vector3.ProjectOnPlane(Vector3.down, yon);
        Vector3 e = s + yon * boy + kutup.normalized * yukseklik;

        Vector3 u1 = (e - s).normalized, f1 = (w - e).normalized;
        k.sonOnkol = f1;
        Vector3 n1 = Vector3.Cross(u1, f1);
        n1 = n1.sqrMagnitude > 1e-8f ? n1.normalized : k.sonNormal;
        k.sonNormal = n1;

        Quaternion du = Quaternion.LookRotation(u1, n1) * Quaternion.Inverse(Quaternion.LookRotation(k.u0, k.n0));
        Quaternion df = Quaternion.LookRotation(f1, n1) * Quaternion.Inverse(Quaternion.LookRotation(k.f0, k.n0));
        Quaternion izleyen = df * k.bilekDinlenme;
        Quaternion el = agirlik >= 0.999f ? elDonusu : Quaternion.Slerp(izleyen, elDonusu, agirlik);

        // elin önkola göre fazlası: önkol ekseni etrafındaki payın yarısı önkola
        Quaternion fark = el * Quaternion.Inverse(izleyen);
        fark.ToAngleAxis(out float aci, out Vector3 eksen);
        // 10.12: aynı dönüşün iki dalı (aci / aci - 360): önceki kareye yakın olan seçilir, yoksa elin gereken yuvarlanması 180 dereceyi
        // geçerken önkol bir karede 170 derece sıçrıyordu
        float dik = float.IsNaN(eksen.x) ? 0f : Vector3.Dot(eksen, f1);
        float b1 = (aci > 180f ? aci - 360f : aci) * dik * 0.5f, b2 = (aci > 180f ? aci : aci - 360f) * dik * 0.5f;
        float burulma = Mathf.Abs(b1 - k.sonBurulma) <= Mathf.Abs(b2 - k.sonBurulma) ? b1 : b2;
        // 12.12: çevirme incelemesinde ve boştayken önkol doğal dala (b1) döner: sunum + yatış + dönüşte el yarım turu
        // geçiyor, süreklilik kuralı önkolu öbür dalda bırakıyordu (inceleme sonunda bekleme duruşuna göre 116 derece burkuk)
        // 12.12 his: önkol doğal dala yumuşak (sabit hızla sürüp incelemeden sonra 0.9 sn devam ediyordu)
        if (burulmaCoz && !float.IsNaN(k.sonBurulma)) burulma = Mathf.SmoothDamp(k.sonBurulma, b1, ref k.burulmaHiz, BurulmaYumusama, BurulmaAzamiHiz, Mathf.Max(Time.deltaTime, 1e-4f));
        else k.burulmaHiz = 0f;
        k.sonBurulma = burulma;

        k.ustKol.rotation = DisDonus(du * k.ustDinlenme);
        k.altKol.rotation = DisDonus(Quaternion.AngleAxis(burulma, f1) * df * k.altDinlenme);
        k.bilek.position = Dis(w + el * k.bilekYerel);
        k.bilek.rotation = DisDonus(el);
        k.sonEl = el;
    }
}
