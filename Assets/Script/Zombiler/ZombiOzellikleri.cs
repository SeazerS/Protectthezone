using System.Collections.Generic;
using UnityEngine;

// zombi türlerinin özel yetenekleri (14.11): prefab adına göre Dusman.Start'ta takılır, prefab'a dokunmaz.
// polis: çevik kuvvet yeleği (gövde isabetleri yeleğe gider, kırılınca sersemler); kadın: gölge (karanlıkta görünmez, ışıkta belirir)
public static class ZombiOzellikleri
{
    public static void Uygula(Dusman d)
    {
        if (d == null) return;
        string n = d.name;
        if (n.StartsWith("copzombie") && d.GetComponent<ZirhliZombi>() == null) d.gameObject.AddComponent<ZirhliZombi>();
        else if (n.StartsWith("Zombiegirl") && d.GetComponent<GolgeZombi>() == null) d.gameObject.AddComponent<GolgeZombi>();
    }
}

// silah / balta hasarını süzen bileşen (Dusman.HasarSuz)
public interface IHasarSuzgeci
{
    float Suz(float hasar, Transform kemik, bool kafa, Vector3 nokta, bool yakinDovus);
    // yan etkisiz tahmin (son mermi kamerası: bu atış öldürür mü)
    float Tahmin(float hasar, Transform kemik, bool kafa);
}

// POLİS: çevik kuvvet yeleği. gövdeye gelen mermi / balta hasarının %70'i yeleğe gider (metal tınısı + kıvılcım), yelek bitince
// "ZIRH KIRILDI": sersemler, sonra gövde de normal hasar alır. kafa, kol, bacak hep tam hasar; bomba / ateş / yankı yeleği aşar
public class ZirhliZombi : MonoBehaviour, IHasarSuzgeci
{
    // 14.11 gece: 60 -> 80, emme 0.7 -> 0.75 (oyun zorlaşırken polis de sertleşti)
    public const float VarsayilanZirh = 80f;
    [Tooltip("Yelegin dayanikliligi (hasar puani); zorluk can carpaniyla carpilir.")]
    public float zirh = VarsayilanZirh;
    [Tooltip("Govde isabetinin yelege giden payi (kalani zombiye).")]
    [Range(0f, 1f)] public float emme = 0.75f;

    Dusman d;
    Animator an;
    Transform kafa, solKol, sagKol, solBacak, sagBacak, solOmuz, sagOmuz;
    float kalan, toplam;
    bool kirildi, tanitildi;
    float sonTin = -1f;
    static ParticleSystem kivilcim;

    public float ZirhOrani => toplam > 0f ? Mathf.Clamp01(kalan / toplam) : 0f;
    public float Toplam => toplam;
    public bool Kirik => kirildi;

    void Start()
    {
        d = GetComponent<Dusman>();
        an = GetComponent<Animator>();
        toplam = zirh * Zorluk.Simdiki.can;
        kalan = toplam;
        if (an != null && an.isHuman)
        {
            kafa = an.GetBoneTransform(HumanBodyBones.Head);
            solKol = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); sagKol = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            solBacak = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); sagBacak = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            solOmuz = an.GetBoneTransform(HumanBodyBones.LeftShoulder); sagOmuz = an.GetBoneTransform(HumanBodyBones.RightShoulder);
        }
    }

    static bool Altinda(Transform t, Transform kok) => kok != null && t != null && (t == kok || t.IsChildOf(kok));

    bool Govde(Transform kemik, bool kafaMi)
    {
        if (kafaMi) return false;
        if (kemik == null) return true;
        if (Altinda(kemik, kafa) || Altinda(kemik, solKol) || Altinda(kemik, sagKol) || Altinda(kemik, solBacak) || Altinda(kemik, sagBacak)) return false;
        if (kemik == solOmuz || kemik == sagOmuz) return false;
        return true;
    }

    public float Suz(float hasar, Transform kemik, bool kafa, Vector3 nokta, bool yakinDovus)
    {
        if (kirildi || hasar <= 0f || d == null || d.OlduMu || !Govde(kemik, kafa)) return hasar;
        float yelege = hasar * emme;
        float alinan = Mathf.Min(yelege, kalan);
        kalan -= alinan;
        float gecen = hasar - alinan;
        Tin(nokta, alinan / Mathf.Max(1f, hasar));
        if (!tanitildi)
        {
            tanitildi = true;
            GeriBildirimHUD.DunyaYazisi(d.KafaUstu, "<size=80%>" + Dil.T("ZIRH") + "</size>", new Color(0.6f, 0.75f, 0.95f));
            GeriBildirimHUD.IpucuGoster("Zirh", "", Dil.T("POLİS ZOMBİ · çevik kuvvet yeleği gövde atışlarını yutuyor  ·  kafaya ya da kol / bacağa vur"), 3, 5f);
        }
        if (kalan <= 0.01f) Kir(nokta);
        return gecen;
    }

    public float Tahmin(float hasar, Transform kemik, bool kafa)
    {
        if (kirildi || hasar <= 0f || d == null || d.OlduMu || !Govde(kemik, kafa)) return hasar;
        return hasar - Mathf.Min(hasar * emme, kalan);
    }

    // metal tınısı + küçük kıvılcım (kan yine akıyor, yelek altındaki et)
    void Tin(Vector3 nokta, float pay)
    {
        if (Time.time - sonTin < 0.05f) return;
        sonTin = Time.time;
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.isabetMetal, nokta, 0.55f * Mathf.Clamp01(0.4f + pay), 1.05f, 1.25f, 2f, 35f);
        if (kivilcim == null) foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null && sn.kivilcimEfekti != null) { kivilcim = sn.kivilcimEfekti; break; }
        if (kivilcim != null) EfektHavuzu.Oynat(kivilcim, nokta, Quaternion.LookRotation(Random.onUnitSphere + Vector3.up), 0.35f);
    }

    void Kir(Vector3 nokta)
    {
        kirildi = true;
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            SesCalar.Cal(k.carpmaMetal, nokta, 0.9f, 0.85f, 0.95f, 2f, 40f);
            SesCalar.Cal(k.elektrikCarpmasi, nokta, 0.4f, 1.1f, 1.3f, 2f, 25f);
        }
        if (kivilcim != null) EfektHavuzu.Oynat(kivilcim, nokta, Quaternion.LookRotation(Vector3.up), 1.2f);
        GeriBildirimHUD.DunyaYazisi(d.KafaUstu, "<b>" + Dil.T("ZIRH KIRILDI") + "</b>", new Color(1f, 0.69f, 0.13f));
        // sersemler: kısa yavaşlama + savrulma
        d.Sendele(0.9f, 0.25f);
        if (d.Tepki != null) d.Tepki.Dondur(0.12f, false);
    }
}

// KADIN: gölge. karanlıkta gövdesi neredeyse görünmez (saydam, kararmış); lamba, projektör, ateş ve el feneri ışığı düştükçe
// belirir; vurulunca bir an tam görünür; dibine gelince de seçilir. ışık hattı (A) sönünce sokak ona kalır.
// 19.11: karanlıkta mermi az işler (karanlikHasar), fener ya da lamba ışığı üstüne düşünce tam hasar; balta (yakın dövüş) hep tam
// 08.12 (kullanıcı: "fener işe yaramıyor"): jeneratörün ışıkları (çalışma lambası, dönen uyarı, vuruş çakımı, destek) onu göstermez, tam hasar yalnız lamba dibinde (0.6 -> 0.9) ve fenerde
public class GolgeZombi : MonoBehaviour, IHasarSuzgeci
{
    [Tooltip("Tam karanlikta kalan gorunurluk; Start'ta Zorluk.golge'den alinir (KOLAY 0.3 / ORTA 0.15 / ZOR 0.08 / KABUS 0.05).")]
    public float enAz = 0.18f;
    [Tooltip("Oyuncu bu kadar (m) yakindayken en az bu kadar gorunur.")]
    public float yakinMesafe = 2.5f, yakinGorunurluk = 0.5f;
    [Tooltip("Tam karanlikta mermi hasarinin bu kadari islenir; uzerine isik dustukce tam hasar (19.11).")]
    [Range(0f, 1f)] public float karanlikHasar = 0.4f;
    [Tooltip("Isik bu degere ulasinca (lamba dibi) tam hasar; fenerin huzmesi menzilinin 3/4'une kadar hep tam. 08.12: 0.6 -> 0.9.")]
    public float tamHasarIsigi = 0.9f;

    // son ölçülen ışık (vurulma parlaması ve yakınlık hariç)
    float isikDegeri = 1f;
    bool fenerde;
    public bool Fenerde => fenerde;
    float sonGolgeYazisi = -10f;

    public float HasarCarpani(bool yakinDovus) => yakinDovus ? 1f : Mathf.Lerp(karanlikHasar, 1f, Mathf.Clamp01(isikDegeri / Mathf.Max(0.05f, tamHasarIsigi)));
    public float IsikDegeri => isikDegeri;
    // yanınca kararma / kor rengi (Yanma yazar): rengi tek yerden biz veriyoruz, yoksa blok saydamlığı eziyor
    [System.NonSerialized] public Color yanikRenk = Color.white;

    public float Suz(float hasar, Transform kemik, bool kafa, Vector3 nokta, bool yakinDovus)
    {
        if (d == null || d.OlduMu || hasar <= 0f) return hasar;
        float c = HasarCarpani(yakinDovus);
        if (c < 0.95f)
        {
            if (Time.time - sonGolgeYazisi > 1.2f)
            {
                sonGolgeYazisi = Time.time;
                GeriBildirimHUD.DunyaYazisi(d.KafaUstu, "<size=75%>" + Dil.T("GÖLGEDE") + "</size>", new Color(0.62f, 0.66f, 0.9f));
            }
            // 08.12: yeni anahtar (Golge2 sayacı dolmuştu), jeneratör lambası kuralı da söylensin
            GeriBildirimHUD.IpucuGoster("Golge3", Tuslar.Ad(Tuslar.Eylem.Fener), Dil.T("GÖLGE ZOMBİ · jeneratör ışıkları gölgeyi göstermez  ·  feneri üstüne tut, ışıkta tam vurursun"), 3, 6f);
        }
        return hasar * c;
    }

    public float Tahmin(float hasar, Transform kemik, bool kafa) => hasar * HasarCarpani(false);

    Dusman d;
    readonly List<Material> malzemeler = new List<Material>();
    readonly List<Renderer> gorseller = new List<Renderer>();
    readonly List<Color> taban = new List<Color>();
    float alfa = 1f, hedef = 1f, sonOlcum = -1f, vurulma = -10f, sonTarama = -10f;
    static Light[] isiklar;
    static bool[] jeneratorIsiklari;
    static float isikTarama = -10f;
    static bool ipucu;
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");
    Transform oyuncu;
    GeceGunduzSistemi gun;

    // 25.11: saydam kopyalar zombiyle birlikte silinir (her gölge kadında birikiyordu)
    void OnDestroy()
    {
        foreach (var m in malzemeler) if (m != null) Destroy(m);
    }

    void Start()
    {
        d = GetComponent<Dusman>();
        enAz = Zorluk.Simdiki.golge;
        gun = FindObjectOfType<GeceGunduzSistemi>();
        var fpc = StarterAssets.FirstPersonController.Aktif;
        if (fpc != null) oyuncu = fpc.transform;
        if (d != null) d.CanDegisti += (c, m) => vurulma = Time.time;
        Topla();
        if (!ipucu && gun != null && gun.GeceAgirligi > 0.5f)
        {
            ipucu = true;
            GeriBildirimHUD.IpucuGoster("Golge", Tuslar.Ad(Tuslar.Eylem.Fener), Dil.T("GÖLGE ZOMBİ · karanlıkta görünmez, ışıkta belirir  ·  fenerle ara"), 3, 6f);
        }
    }

    // derinin malzemeleri saydam kopya (yaralar sonradan geliyor, onlar görünür kalsın: gölgenin kanı belli olur)
    void Topla()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || gorseller.Contains(r)) continue;
            // kan akıntısı "Akinti" adıyla geliyor: o da yara gibi görünür kalsın, her yarada malzeme kopyası da birikmesin
            if (r.name.StartsWith("Yara") || r.name.StartsWith("Kan") || r.name.StartsWith("Akinti")) continue;
            var ms = r.materials;
            bool oldu = false;
            foreach (var m in ms)
            {
                if (m == null || !m.HasProperty(RenkId)) continue;
                Saydamlastir(m);
                malzemeler.Add(m);
                taban.Add(m.GetColor(RenkId));
                oldu = true;
            }
            if (oldu) gorseller.Add(r);
        }
    }

    // URP Lit: opak -> saydam (alpha karışımı)
    static void Saydamlastir(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 1);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
    }

    // 08.12: jeneratörün / savunma noktasının her ışığı gölgeyi göstermez: çalışma lambası, dönen uyarı lambası, vuruş çakımı, şok ve silahtaki destek çakımı
    static bool JeneratorIsigi(Light l)
    {
        for (Transform t = l.transform; t != null; t = t.parent)
            if (t.name.StartsWith("CalismaLambasi_") || t.name.StartsWith("UyariLambasi_")) return true;
        if (l.GetComponentInParent<SavunmaNoktasi>() != null) return true;
        var jd = JeneratorDestegi.Instance;
        if (jd != null && l.transform.IsChildOf(jd.transform)) return true;
        return l.GetComponentInParent<SilahGucEfekti>() != null;
    }

    // yakındaki ışık: nokta / spot lambalar (menzil + koni), gündüz güneş; fener de bir spot
    float IsikOlc(Vector3 p)
    {
        float t = gun != null ? 1f - gun.GeceAgirligi : 0f;
        // yeni oturumda Time.time sıfırdan başlar: eski tarama zamanı listeyi bayat bırakmasın
        if (Time.time - isikTarama > 2f || Time.time < isikTarama)
        {
            isikTarama = Time.time;
            isiklar = FindObjectsOfType<Light>();
            jeneratorIsiklari = new bool[isiklar.Length];
            for (int i = 0; i < isiklar.Length; i++) jeneratorIsiklari[i] = isiklar[i] != null && JeneratorIsigi(isiklar[i]);
        }
        if (isiklar == null) return t;
        for (int i = 0; i < isiklar.Length; i++)
        {
            var l = isiklar[i];
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional) continue;
            if (jeneratorIsiklari != null && i < jeneratorIsiklari.Length && jeneratorIsiklari[i]) continue;
            Vector3 fark = p - l.transform.position;
            float uzak = fark.magnitude;
            if (uzak > l.range || uzak < 0.001f) continue;
            float att = 1f - uzak / l.range;
            att *= att;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, fark / uzak);
                float yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            t += l.intensity * att * 0.09f;
            if (t >= 1.2f) break;
        }
        return t;
    }

    // test: ölçülen ışık, malzeme sayısı, zorla görünürlük
    public float TestIsik() => IsikOlc(transform.position + Vector3.up * 1.2f);
    public int MalzemeSayisi => malzemeler.Count;
    float zorlaBitis = -1f;
    public void TestZorla(float a, float sure) { hedef = a; alfa = a; vurulma = -10f; zorlaBitis = Time.time + sure; }

    void Update()
    {
        if (d == null || malzemeler.Count == 0) return;
        if (Time.time - sonTarama > 2f) { sonTarama = Time.time; Topla(); }
        if (Time.time - sonOlcum > 0.12f && Time.time > zorlaBitis)
        {
            sonOlcum = Time.time;
            Vector3 p = transform.position + Vector3.up * 1.2f * Mathf.Abs(transform.lossyScale.y);
            float isik = IsikOlc(p);
            // uzaktaki lambanın parıltısı az eder, üstüne düşen ışık tam eder
            float etki = isik < 0.5f ? isik * isik * 2f : isik;
            // fenerin huzmesi üstündeyse (25 m'ye kadar) tam görünür, tam hasar alır
            fenerde = ElFeneri.Aktif != null && ElFeneri.Aktif.Aydinlatiyor(d, p);
            if (fenerde) etki = Mathf.Max(etki, 1f);
            isikDegeri = etki;
            hedef = Mathf.Clamp(enAz + etki, enAz, 1f);
            if (oyuncu != null && Vector3.Distance(oyuncu.position, transform.position) < yakinMesafe) hedef = Mathf.Max(hedef, yakinGorunurluk);
            if (d.OlduMu) hedef = Mathf.Max(hedef, 0.55f);
        }
        // vurulunca kısa bir an tam görünür (14.11 gece 0.8 -> 0.5 sn)
        float h = Time.time - vurulma < 0.5f ? 1f : hedef;
        alfa = Mathf.MoveTowards(alfa, h, Time.deltaTime * (h > alfa ? 4f : 1.5f));
        for (int i = 0; i < malzemeler.Count; i++)
        {
            var m = malzemeler[i];
            if (m == null) continue;
            Color c = taban[i];
            // gölgede kararır
            float k = Mathf.Lerp(0.3f, 1f, alfa);
            m.SetColor(RenkId, new Color(c.r * k * yanikRenk.r, c.g * k * yanikRenk.g, c.b * k * yanikRenk.b, alfa));
        }
        var golge = alfa > 0.5f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (var r in gorseller) if (r != null && r.shadowCastingMode != golge) r.shadowCastingMode = golge;
    }

    public float Alfa => alfa;
}
