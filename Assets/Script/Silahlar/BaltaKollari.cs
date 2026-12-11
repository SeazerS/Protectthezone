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

    // sol yumruk sapı tutmuyorken: ekranın sol altında, hafif önde, avuç kameraya dönük (referans görüntüdeki gibi); sağ el
    // savrulurken bu kadar payla onu izler
    public static readonly Anahtar SolBosta = new Anahtar(0f, new Vector3(-0.158f, -0.125f, 0.42f), new Vector3(0.6f, 0.5f, 0.6f), new Vector3(-0.35f, -0.25f, 0.9f), new Vector3(-1f, -1f, 0f));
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
    public static float KameraDonus = -55f;
    public static Vector3 IlkKonum = new Vector3(0.14f, -0.16f, 0.46f);
    public static Vector3 IlkSap = new Vector3(-0.25f, 0.947f, 0.20f);
    // sol dirsek kıstırırken (kamera uzayı): aşağı + dışa
    public static Vector3 KistirDirsek = new Vector3(-1f, -1f, 0f);
    // ağız boyunca kayma aralığı (0 üst uç, 1 alt uç)
    public static float KistirUst = 0.08f, KistirAlt = 0.92f;
    static Anahtar[] inceleme;
    static string incelemeImza = "";
    public static Anahtar[] Inceleme
    {
        get
        {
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
        }
        KenarHazirla();
        KistirHazirla();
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
    public Transform BasUcu => basZ != null ? basZ[4] : null;
    public Transform IsaretUcu => isaretZ != null ? isaretZ[4] : null;

    // yastık: uç kemiğinden deriye; derinlik: kenardan içeri; avuç açısı: kıstırma çizgisi etrafında kendiliğinden (elin ekseni omuzdan
    // kıstırma noktasına giden kol yönünde, bilek düz kalsın) + bu kadar ek; dönüş: iptalde / bitişte sol elin garda en kısa dönüşü (sn)
    public static float KistirYastik = 0.007f, KistirDerinlik = 0.004f, KistirAvucAci = 0f, KistirDonusSuresi = 0.6f;
    // iki parmağın tuttuğu nokta avuçtan yumruk pozundaki uç ortasına olan uzaklığın bu katı (0.85 = eski: parmaklar kıvrık, yumruk gibi;
    // büyük değer: parmaklar uzar, sıkıştırma avuçtan uzakta, el bıçaktan uzak durur); 1.3 = iki parmak gerçekten uzanıp kıstırır
    public static float KistirErisim = 1.3f;
    float sonWk, sonZaman = -1f, sonPhi = float.NaN;
    Poz sonKp;

    Transform[] Zincir5(Transform el, string ad)
    {
        var l = new Transform[5];
        l[0] = el;
        string[] adlar = { ad + "_01_l", ad + "_02_l", ad + "_03_l", ad + "_03_l_end" };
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
    public static float KistirAgirlik(float t) => t < KistirGel ? 0f : t < KistirBas ? Yumusak((t - KistirGel) / (KistirBas - KistirGel))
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

    // iz üstünde t anının pozu: konum Hermite (dur'da hız sıfır), dönüş anahtarlar arası yumuşak geçiş
    public static Poz Ornekle(Anahtar[] iz, float t)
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

    public void Oynat(Anahtar[] iz, float t, Vector3 titreme)
    {
        Poz p = iz != null ? Ornekle(iz, t) : PozAl(Bosta);
        if (iz != null && t < karisimSuresi)
        {
            float u = t / karisimSuresi;
            p = Poz.Karistir(baslangic, p, u * u * (3f - 2f * u));
        }
        p.konum += titreme;
        Uygula(p);
    }

    // incelemeZamani: inceleme izindeki an (yoksa -1; sol elin parmak süzmesi için), incelemeAgirlik: iptalde sönüş
    public void Uygula(Poz kameraPozu, float incelemeZamani = -1f, float incelemeAgirlik = 1f)
    {
        Hazirla();
        sonPoz = kameraPozu;
        transform.localPosition = kokKonum;
        transform.localRotation = kokDonus;

        // sol gard pozu kamera uzayında hesaplanır, sonra ikisi de silah kökü uzayına
        Poz g = PozAl(SolBosta);
        g.konum += (kameraPozu.konum - Bosta.konum) * SolIzlemePayi;
        // silah değiştirme / bomba / onarım silah kökünü indirir: poz kamera uzayında kurulduğu için balta ekranda asılı kalıyordu, kökün hareketi poza da uygulanır
        Transform koku = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (koku != null && koku == transform.parent)
        {
            KokleTasi(koku, ref kameraPozu);
            KokleTasi(koku, ref g);
        }
        // shift ile koşarken iki el de silahlar gibi koşu pozuna (18.11)
        var salinim = SilahSalinim.Etkin;
        if (salinim != null && SilahSalinim.KosuAgirligi > 0.001f)
        {
            salinim.KosuDonusu(ref kameraPozu.konum, ref kameraPozu.donus, ref kameraPozu.dirsek);
            salinim.KosuDonusu(ref g.konum, ref g.donus, ref g.dirsek);
        }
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
        g = KameradanIce(g);

        // sağ: bilek baltayı kavrama noktasından tutacak yerde
        Quaternion sagBilek = p.donus * Quaternion.Inverse(sagTutusDonus);
        Vector3 sagHedef = p.konum - sagBilek * sagTutusKonum;
        KolCoz(sag, sagHedef, p.dirsek, sagBilek, 1f);

        // sol: sapı tutmuyorken yumruk sol altta gardda (sağ eli biraz izler), iki elde sapın üst tarafında
        float w = p.sol * p.sol * (3f - 2f * p.sol);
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
        if (w <= 0.001f) { KolCoz(sol, gardHedef, g.dirsek, gardBilek, 1f); return; }
        Vector3 kavrama = p.konum + p.donus * new Vector3(0f, solKavramaY, 0f);
        Quaternion solBilek = p.donus * Quaternion.Inverse(solTutusDonus);
        Vector3 solHedef = kavrama - solBilek * solTutusKonum;
        KolCoz(sol, Vector3.Lerp(gardHedef, solHedef, w), Vector3.Slerp(g.dirsek, new Vector3(-1f, -0.6f, -0.3f), w).normalized, Quaternion.Slerp(gardBilek, solBilek, w), 1f);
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
        Vector3 omuz = k.InverseTransformPoint(sol.ustKol.position);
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
        k.sonBurulma = burulma;

        k.ustKol.rotation = DisDonus(du * k.ustDinlenme);
        k.altKol.rotation = DisDonus(Quaternion.AngleAxis(burulma, f1) * df * k.altDinlenme);
        k.bilek.position = Dis(w + el * k.bilekYerel);
        k.bilek.rotation = DisDonus(el);
        k.sonEl = el;
    }
}
