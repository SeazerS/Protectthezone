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
        hazir = true;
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

    public void Uygula(Poz kameraPozu)
    {
        Hazirla();
        sonPoz = kameraPozu;
        transform.localPosition = kokKonum;
        transform.localRotation = kokDonus;

        // sol gard pozu kamera uzayında hesaplanır, sonra ikisi de silah kökü uzayına
        Poz g = PozAl(SolBosta);
        g.konum += (kameraPozu.konum - Bosta.konum) * SolIzlemePayi;
        // shift ile koşarken iki el de silahlar gibi koşu pozuna (18.11)
        var salinim = SilahSalinim.Etkin;
        if (salinim != null && SilahSalinim.KosuAgirligi > 0.001f)
        {
            salinim.KosuDonusu(ref kameraPozu.konum, ref kameraPozu.donus, ref kameraPozu.dirsek);
            salinim.KosuDonusu(ref g.konum, ref g.donus, ref g.dirsek);
        }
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
        if (w <= 0.001f) { KolCoz(sol, gardHedef, g.dirsek, gardBilek, 1f); return; }
        Vector3 kavrama = p.konum + p.donus * new Vector3(0f, solKavramaY, 0f);
        Quaternion solBilek = p.donus * Quaternion.Inverse(solTutusDonus);
        Vector3 solHedef = kavrama - solBilek * solTutusKonum;
        KolCoz(sol, Vector3.Lerp(gardHedef, solHedef, w), Vector3.Slerp(g.dirsek, new Vector3(-1f, -0.6f, -0.3f), w).normalized, Quaternion.Slerp(gardBilek, solBilek, w), 1f);
    }

    Vector3 solOlcek = Vector3.one;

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
        if (aci > 180f) aci -= 360f;
        float burulma = float.IsNaN(eksen.x) ? 0f : aci * Vector3.Dot(eksen, f1) * 0.5f;

        k.ustKol.rotation = DisDonus(du * k.ustDinlenme);
        k.altKol.rotation = DisDonus(Quaternion.AngleAxis(burulma, f1) * df * k.altDinlenme);
        k.bilek.position = Dis(w + el * k.bilekYerel);
        k.bilek.rotation = DisDonus(el);
        k.sonEl = el;
    }
}
