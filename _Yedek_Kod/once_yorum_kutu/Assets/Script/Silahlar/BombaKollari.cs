using UnityEngine;

// Bomba atarken gorunen kollar: silahlardaki kol modelinin (male01Mesh, FPS-AK47.fbx) silahsiz kopyasi + sag elde bomba.
// Animator yok: kemikler her karede anahtar pozlardan iki kemikli IK ile kurulur. Her anahtar pozda, kamera uzayinda
// (metre; x sag, y yukari, z ileri) her kol icin onkol ucu (bilek) hedefi, dirsegin baktigi yon ve bilek acilari var.
// Kol kemik zinciri bu modelde ikiye ayri: klavikula > ust kol > alt kol (ucu bilek) ve bilekten baslayan el zinciri
// (lowerarm_x.001 > hand_x > parmaklar). IK ust zinciri cozer, el zinciri dinlenmedeki gibi onkolun ucuna oturtulur.
// Prefab'i Oyun > Bomba > Kollari kur uretir (Assets/Resources/BombaKollari.prefab); BombaAtici calisma aninda kurar.
//
// Sira (sn): 0-0.18 kollar asagidan gelir, sag el bombayi one getirir; 0.18-0.30 sol el pimi ceker; 0.30-0.50 sag kol
// sag kenardan omuz ustune kurulur, sol kol hedefi gosterir (T basili tutuldukca burada beklenir); 0.50-0.64 savurma
// (bomba 0.585'te elden cikar); 0.64-1.0 takip ve cikis. Ekranda gorunen alan (FOV 40): |x/z| < 0.65, |y/z| < 0.36.
public class BombaKollari : MonoBehaviour
{
    [System.Serializable]
    public class Kol
    {
        public Transform ustKol, altKol, altKolUc, bilek;

        [System.NonSerialized] public Vector3 u0, f0, n0, bilekOfset;
        [System.NonSerialized] public Quaternion ustDinlenme, altDinlenme, bilekDinlenme;
        [System.NonSerialized] public float a, b;
        [System.NonSerialized] public Vector3 sonNormal;
    }

    // Tek anahtar poz. Bilek acilari: x = onkol ekseni etrafinda donus (avuc cevirme), y = bilegi bukme, z = yana sapma.
    [System.Serializable]
    public struct Poz
    {
        public float t;
        public bool dur;            // bu anahtarda el durur (hiz 0); yoksa icinden akarak gecer
        public Vector3 sag, sagDirsek, sagBilek;
        public Vector3 sol, solDirsek, solBilek;
        public Vector3 govde;       // omuzlarin (tum kollarin) kaymasi: govdenin geri kurulup one atilmasi
        public Vector3 govdeAci;
    }

    public Kol sag = new Kol(), sol = new Kol();
    [Tooltip("Sag eldeki bomba modeli (birakinca gizlenir, yerine firlatilan bomba dogar).")]
    public Transform eldekiBomba;
    [Tooltip("Bombanin izleyecegi yolu gosteren cizginin malzemesi (BombaKurulum atar).")]
    public Material yorungeMalzemesi;

    [Header("Pim")]
    [Tooltip("Pim halkasi + pim (bomba modelinden ayrilmis parca). Cekilince sol ele gecer.")]
    public Transform pim;
    [Tooltip("Pimi ceken parmak (sol isaret parmagi kemigi); halka bununla basparmagin arasina oturur.")]
    public Transform pimEli;
    public Transform pimBasparmak;
    [Tooltip("Pimsiz bomba modeli: atilan bomba bununla doger.")]
    public Mesh pimsizMesh;
    [Tooltip("Pim cekildikten sonra bombanin avuc icinde donusu (bomba modelinin uzayinda, derece): tapa (pimin " +
             "oldugu ust kisim) one-yukari yatar, kasik avucta kalir. 180 derece eksen donusu kasigi disari cikariyordu.")]
    public Vector3 pimSonrasiDonus = new Vector3(-50f, 0f, 0f);
    [Tooltip("Bu donusun suresi (sn).")]
    public float donusSuresi = 0.14f;

    Quaternion bombaDinlenme;
    Vector3 pimKonum;
    Quaternion pimDonus;
    Vector3 pimOlcek;

    [Header("Zamanlama (sn)")]
    [Tooltip("Pim cekme sesinin ani.")]
    public float pimAni = 0.24f;
    [Tooltip("Kollarin kurulup beklendigi an: T basili tutuldukca burada kalinir (nisan).")]
    public float kurmaAni = 0.50f;
    [Tooltip("Bombanin elden ciktigi an.")]
    public float birakmaAni = 0.585f;
    public float bitis = 1.0f;
    [Tooltip("Govde donuslerinin merkezi (kamera uzayi, metre): iki omuzun arasi.")]
    public Vector3 govdeMerkezi = new Vector3(0.14f, -0.25f, 0.15f);

    public Poz[] pozlar =
    {
        new Poz { t = 0f, sag = new Vector3(0.22f, -0.42f, 0.36f), sagDirsek = new Vector3(1f, -1f, -0.2f), sol = new Vector3(-0.05f, -0.4f, 0.34f), solDirsek = new Vector3(-1f, -1f, 0f) },
        new Poz { t = 0.18f, dur = true, sag = new Vector3(0.16f, -0.135f, 0.42f), sagDirsek = new Vector3(1f, -1f, -0.2f), sol = new Vector3(-0.04f, -0.12f, 0.45f), solDirsek = new Vector3(-1f, -1f, 0f) },
        new Poz { t = 0.3f, sag = new Vector3(0.17f, -0.13f, 0.42f), sagDirsek = new Vector3(1f, -1f, -0.3f), sol = new Vector3(-0.16f, -0.16f, 0.42f), solDirsek = new Vector3(-1f, -1f, 0f), solBilek = new Vector3(-60f, 0f, 0f) },
        new Poz { t = 0.4f, sag = new Vector3(0.27f, -0.11f, 0.37f), sagDirsek = new Vector3(1f, -0.8f, -0.4f), sol = new Vector3(-0.11f, -0.14f, 0.52f), solDirsek = new Vector3(-1f, -1f, 0f), solBilek = new Vector3(-70f, 0f, 0f), govde = new Vector3(0.005f, 0f, -0.01f), govdeAci = new Vector3(0f, 3f, -1f) },
        new Poz { t = 0.5f, dur = true, sag = new Vector3(0.3f, -0.01f, 0.31f), sagDirsek = new Vector3(1f, -0.6f, -0.5f), sol = new Vector3(-0.08f, -0.12f, 0.58f), solDirsek = new Vector3(-1f, -1f, 0f), solBilek = new Vector3(-70f, 0f, 0f), govde = new Vector3(0.01f, 0f, -0.02f), govdeAci = new Vector3(0f, 5f, -2f) },
        new Poz { t = 0.585f, sag = new Vector3(0.16f, -0.01f, 0.52f), sagDirsek = new Vector3(0.8f, -1f, -0.2f), sol = new Vector3(-0.12f, -0.2f, 0.5f), solDirsek = new Vector3(-1f, -1f, 0f), govde = new Vector3(0f, 0f, 0.01f) },
        new Poz { t = 0.64f, sag = new Vector3(0.04f, -0.1f, 0.6f), sagDirsek = new Vector3(0.5f, -1f, 0f), sol = new Vector3(-0.16f, -0.3f, 0.42f), solDirsek = new Vector3(-1f, -1f, 0f), govde = new Vector3(-0.01f, -0.01f, 0.02f), govdeAci = new Vector3(2f, -5f, 2f) },
        new Poz { t = 0.8f, sag = new Vector3(-0.02f, -0.33f, 0.48f), sagDirsek = new Vector3(0.3f, -1f, 0f), sol = new Vector3(-0.12f, -0.45f, 0.36f), solDirsek = new Vector3(-1f, -1f, 0f), govde = new Vector3(0f, -0.01f, 0.01f), govdeAci = new Vector3(1f, -3f, 1f) },
        new Poz { t = 1f, sag = new Vector3(0.12f, -0.48f, 0.38f), sagDirsek = new Vector3(1f, -1f, 0f), sol = new Vector3(-0.06f, -0.46f, 0.34f), solDirsek = new Vector3(-1f, -1f, 0f) },
    };

    Vector3 kokKonum;
    Quaternion kokDonus;
    bool hazir;

    // Dinlenme pozunu kaydeder. Kollar kameraya yerlestirildikten SONRA cagrilmali (BombaAtici / onizleme).
    public void Hazirla()
    {
        if (hazir) return;
        kokKonum = transform.localPosition;
        kokDonus = transform.localRotation;
        KolHazirla(sag);
        KolHazirla(sol);
        if (eldekiBomba != null) bombaDinlenme = eldekiBomba.localRotation;
        if (pim != null)
        {
            pimKonum = pim.localPosition;
            pimDonus = pim.localRotation;
            pimOlcek = pim.localScale;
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
    }

    // Kamera (ebeveyn) uzayi
    Vector3 Ic(Vector3 dunya) => transform.parent != null ? transform.parent.InverseTransformPoint(dunya) : dunya;
    Quaternion IcDonus(Quaternion dunya) => transform.parent != null ? Quaternion.Inverse(transform.parent.rotation) * dunya : dunya;
    Vector3 Dis(Vector3 ic) => transform.parent != null ? transform.parent.TransformPoint(ic) : ic;
    Quaternion DisDonus(Quaternion ic) => transform.parent != null ? transform.parent.rotation * ic : ic;

    // Zaman cizelgesinde t anindaki pozu uygular.
    public void Uygula(float t)
    {
        Hazirla();
        Poz p = Ornekle(t);
        // Kok 1.6 m asagida: govde donusu kokun degil omuzlarin arasindaki noktanin etrafinda.
        Quaternion q = Quaternion.Euler(p.govdeAci);
        transform.localPosition = govdeMerkezi + q * (kokKonum - govdeMerkezi) + p.govde;
        transform.localRotation = q * kokDonus;
        KolCoz(sag, p.sag, p.sagDirsek, p.sagBilek);
        KolCoz(sol, p.sol, p.solDirsek, p.solBilek);
        PimVeTutus(t);
    }

    // Pim cekilinceye kadar bombada; cekildigi an sol ele gecer ve onunla uzaklasir. Ayni anda sag el bombayi
    // avucunda cevirir (kasik avuca, pimin oldugu taraf disari): pim hala yerindeymis gibi gorunmez.
    void PimVeTutus(float t)
    {
        if (eldekiBomba == null) return;
        float d = Mathf.Clamp01((t - pimAni) / Mathf.Max(0.01f, donusSuresi));
        d = d * d * (3f - 2f * d);
        eldekiBomba.localRotation = bombaDinlenme * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(pimSonrasiDonus), d);

        if (pim == null) return;
        bool cekildi = t >= pimAni && pimEli != null;
        if (cekildi && pim.parent != pimEli) PimiEleAl();
        else if (!cekildi && pim.parent != eldekiBomba) PimiTak();
    }

    // Halka, cekildigi an isaret parmagi ile basparmagin arasina oturur ve parmakla gider (bilege baglayinca
    // elin 15 cm yaninda havada kaliyordu).
    void PimiEleAl()
    {
        var mf = pim.GetComponent<MeshFilter>();
        Vector3 halka = mf != null && mf.sharedMesh != null ? pim.TransformPoint(mf.sharedMesh.bounds.center) : pim.position;
        Vector3 tutus = pimBasparmak != null ? (pimEli.position + pimBasparmak.position) * 0.5f : pimEli.position;
        pim.SetParent(pimEli, true);
        pim.position += tutus - halka;
    }

    void PimiTak()
    {
        pim.SetParent(eldekiBomba, false);
        pim.localPosition = pimKonum;
        pim.localRotation = pimDonus;
        pim.localScale = pimOlcek;
    }

    // Bombanin elden ciktigi andaki konumu ve donusu (kamera uzayi): yorunge cizgisi buradan baslar, bomba burada dogar.
    public void BirakmaNoktasi(out Vector3 konum, out Quaternion donus)
    {
        Uygula(birakmaAni);
        konum = Ic(eldekiBomba.position);
        donus = IcDonus(eldekiBomba.rotation);
    }

    // Anahtarlar arasi Hermite egrisi: "dur" anahtarlarinda hiz sifir, digerlerinde komsu anahtarlardan egim.
    Poz Ornekle(float t)
    {
        int n = pozlar.Length;
        if (t <= pozlar[0].t) return pozlar[0];
        if (t >= pozlar[n - 1].t) return pozlar[n - 1];
        int i = 0;
        while (i < n - 2 && t > pozlar[i + 1].t) i++;
        Poz a = pozlar[i], b = pozlar[i + 1];
        float h = b.t - a.t, u = (t - a.t) / h;
        float h00 = 2 * u * u * u - 3 * u * u + 1, h10 = u * u * u - 2 * u * u + u, h01 = -2 * u * u * u + 3 * u * u, h11 = u * u * u - u * u;

        Vector3 H(System.Func<Poz, Vector3> al)
        {
            Vector3 ma = Egim(i, al) * h, mb = Egim(i + 1, al) * h;
            return h00 * al(a) + h10 * ma + h01 * al(b) + h11 * mb;
        }

        float s = u * u * (3f - 2f * u);
        return new Poz
        {
            t = t,
            sag = H(q => q.sag), sol = H(q => q.sol), govde = H(q => q.govde), govdeAci = H(q => q.govdeAci),
            sagDirsek = Vector3.Lerp(a.sagDirsek, b.sagDirsek, s), solDirsek = Vector3.Lerp(a.solDirsek, b.solDirsek, s),
            sagBilek = H(q => q.sagBilek), solBilek = H(q => q.solBilek),
        };
    }

    Vector3 Egim(int i, System.Func<Poz, Vector3> al)
    {
        if (pozlar[i].dur || i == 0 || i == pozlar.Length - 1) return Vector3.zero;
        return (al(pozlar[i + 1]) - al(pozlar[i - 1])) / (pozlar[i + 1].t - pozlar[i - 1].t);
    }

    // Iki kemikli IK (kamera uzayinda): omuz sabit, onkol ucu hedefe, dirsek verilen yone. Kemik donusleri dinlenmedeki
    // cerceveden (kemik yonu + dirsek mentese ekseni) yeni cerceveye gecisle bulunur: kol kendi ekseninde burulmaz.
    void KolCoz(Kol k, Vector3 hedef, Vector3 dirsekYonu, Vector3 bilekAci)
    {
        Vector3 s = Ic(k.ustKol.position);
        Vector3 d = hedef - s;
        float uzunluk = Mathf.Clamp(d.magnitude, Mathf.Abs(k.a - k.b) + 0.01f, (k.a + k.b) * 0.995f);
        Vector3 yon = d.normalized;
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
        k.ustKol.rotation = DisDonus(du * k.ustDinlenme);
        k.altKol.rotation = DisDonus(df * k.altDinlenme);

        Vector3 yan = Vector3.Cross(f1, n1);
        Quaternion bukum = Quaternion.AngleAxis(bilekAci.x, f1) * Quaternion.AngleAxis(bilekAci.y, n1) * Quaternion.AngleAxis(bilekAci.z, yan);
        k.bilek.position = Dis(w + df * k.bilekOfset);
        k.bilek.rotation = DisDonus(bukum * df * k.bilekDinlenme);
    }

    public void BombaElde(bool elde)
    {
        if (eldekiBomba != null) eldekiBomba.gameObject.SetActive(elde);
        // yeni atis: pim yeniden bombada (onceki atista sol elde kalmisti)
        if (elde && hazir && pim != null && pim.parent != eldekiBomba) PimiTak();
    }
}
