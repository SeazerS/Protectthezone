using System.Collections.Generic;
using UnityEngine;

// zombi yanıyor: gövdesinde alev, deri kararıyor, her çeyrek saniye hasar (varil patlaması / yerdeki ateş)
public class Yanma : MonoBehaviour
{
    const float Aralik = 0.25f;
    // aynı anda bu kadar yanan zombi tam alevli, gerisi sade (parçacık / ışık şişmesin)
    const int TamGorsel = 8, IsikliGorsel = 6, SesliGorsel = 4;
    static int gorselli, isikli, sesli;

    Dusman d;
    Animator an;
    float bitis, dps, sonraki, kararma, nabiz;
    bool gorsel, isikVar, sesVar;

    // a-b kemikleri arasında t noktası + yerel (a'nın uzayında, derinin dışına) kayma
    struct Alev { public Transform a, b; public float t; public Vector3 yerel; public Transform ates; }
    readonly List<Alev> alevler = new List<Alev>();
    Light isik;
    AudioSource cit;

    Renderer[] rs;
    Color[][] asil;
    MaterialPropertyBlock mpb;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), RenkId = Shader.PropertyToID("_Color");

    public bool Yaniyor => Time.time < bitis;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() => gorselli = isikli = sesli = 0;

    public static float Dps(Dusman d) => d.bombaHasari > 0f ? d.bombaHasari * 0.035f : 18f;

    // ölüye de yakılabilir: hasar vermez, sadece alev görünür
    public static void Tutustur(Dusman d, float sure, float saniyeHasari)
    {
        if (d == null) return;
        if (!d.TryGetComponent(out Yanma y)) y = d.gameObject.AddComponent<Yanma>();
        y.Uzat(d.OlduMu ? Mathf.Min(sure, 2.5f) : sure, saniyeHasari);
    }

    void Awake()
    {
        d = GetComponent<Dusman>();
        an = GetComponent<Animator>();
        d.Oldu += Olunce;
    }

    void OnDestroy()
    {
        if (d != null) d.Oldu -= Olunce;
        Sondur(true);
    }

    void Uzat(float sure, float saniyeHasari)
    {
        bool yeni = !Yaniyor;
        bitis = Mathf.Max(bitis, Time.time + sure);
        dps = yeni ? saniyeHasari : Mathf.Max(dps, saniyeHasari);
        enabled = true;
        if (yeni)
        {
            sonraki = Time.time + Aralik;
            AlevleriKur();
        }
    }

    // ceset uzun yanmasın
    void Olunce() => bitis = Mathf.Min(bitis, Time.time + 2.5f);

    void Update()
    {
        if (!Yaniyor)
        {
            Sondur(false);
            nabiz = Mathf.MoveTowards(nabiz, 0f, Time.deltaTime * 4f);
            Boya();
            if (nabiz <= 0f) enabled = false;
            return;
        }
        kararma = Mathf.Min(1f, kararma + Time.deltaTime / 3.5f);
        nabiz = Mathf.MoveTowards(nabiz, 0f, Time.deltaTime * 3f);
        if (Time.time >= sonraki)
        {
            sonraki += Aralik;
            if (!d.OlduMu)
            {
                d.EnemyHeal(dps * Aralik);
                nabiz = 1f;
            }
        }
        Boya();
    }

    void LateUpdate()
    {
        if (!gorsel) return;
        foreach (var a in alevler)
        {
            if (a.ates == null || a.a == null) continue;
            a.ates.position = (a.b != null ? Vector3.LerpUnclamped(a.a.position, a.b.position, a.t) : a.a.position) + a.a.TransformVector(a.yerel);
        }
        if (isik != null && alevler.Count > 0 && alevler[0].ates != null)
        {
            isik.transform.position = alevler[0].ates.position + Vector3.up * 0.3f;
            isik.intensity = (d.OlduMu ? 1.6f : 2.4f) * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 11f, GetInstanceID() * 0.01f));
        }
    }

    void AlevleriKur()
    {
        var ayar = EtkilesimAyarlari.Al();
        if (ayar == null || ayar.alev == null || gorsel) return;
        gorsel = true;
        gorselli++;
        Bounds g = d.GovdeSiniri;
        float r = Mathf.Clamp(g.extents.x, 0.2f, 1.2f);
        bool tam = gorselli <= TamGorsel;
        Vector3 on = transform.forward, yan = transform.right;

        Transform K(HumanBodyBones b) => an != null && an.isHuman ? an.GetBoneTransform(b) : null;
        Transform kalca = K(HumanBodyBones.Hips), omurga = K(HumanBodyBones.Spine), gogus = K(HumanBodyBones.Chest), kafa = K(HumanBodyBones.Head);
        if (gogus == null) gogus = omurga;
        // kapsül görünen boydan uzun olabiliyor: boyu kafadan al
        float boy = Mathf.Max(0.6f, kafa != null ? (kafa.position.y - transform.position.y) / 1.6f : g.size.y / 1.8f);
        if (kalca == null || gogus == null)
        {
            // insansı değilse gövdenin önünde tek alev
            Ekle(transform, null, 0f, 0.6f * boy, true, ayar, Vector3.up * (g.center.y - transform.position.y) + on * r * 0.6f);
        }
        else
        {
            // kemik gövdenin ortasında, alev orada doğarsa vücut kapatıyor: derinin dışına kaydır
            Transform bel = omurga != null ? omurga : kalca;
            Ekle(bel, gogus, 0.7f, 0.62f * boy, true, ayar, on * r * 0.85f);
            if (tam)
            {
                bool sol = Random.value < 0.5f;
                Ekle(bel, gogus, 1.1f, 0.5f * boy, false, ayar, -on * r * 0.8f);
                Ekle(K(sol ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), K(sol ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), 0.55f, 0.44f * boy, false, ayar, on * 0.07f * boy);
                Ekle(K(sol ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg), K(sol ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg), 0.4f, 0.44f * boy, false, ayar, on * 0.1f * boy + (sol ? yan : -yan) * 0.04f);
            }
        }

        if (isikli < IsikliGorsel)
        {
            isikli++;
            isikVar = true;
            isik = new GameObject("YanmaIsigi").AddComponent<Light>();
            isik.type = LightType.Point;
            isik.range = 4.5f;
            isik.color = new Color(1f, 0.5f, 0.18f);
            isik.shadows = LightShadows.None;
            isik.intensity = 0f;
        }
        if (sesli < SesliGorsel && ayar.atesSesi != null && alevler.Count > 0)
        {
            sesli++;
            sesVar = true;
            cit = SesCalar.DonguKaynagi(alevler[0].ates.gameObject, ayar.atesSesi, 0.3f, true);
            if (cit != null)
            {
                cit.minDistance = 1.5f;
                cit.maxDistance = 22f;
                cit.time = Random.Range(0f, ayar.atesSesi.length * 0.8f);
                cit.Play();
            }
        }
    }

    void Ekle(Transform a, Transform b, float t, float olcek, bool ana, EtkilesimAyarlari ayar, Vector3 disa)
    {
        if (a == null) return;
        Vector3 yer = (b != null ? Vector3.LerpUnclamped(a.position, b.position, t) : a.position) + disa;
        var go = Instantiate(ayar.alev, yer, ayar.alev.transform.rotation);
        go.name = "ZombiAlevi";
        go.transform.localScale = ayar.alev.transform.localScale * olcek;
        // kol / bacaktaki küçük alevde duman ve kıvılcım fazla (alev yerel uzayda kalsın, dünyada küçük parçalara dağılıyordu)
        if (!ana)
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
                if (ps.name == "Duman" || ps.name == "Kivilcim") ps.gameObject.SetActive(false);
        alevler.Add(new Alev { a = a, b = b, t = t, yerel = a.InverseTransformVector(disa), ates = go.transform });
    }

    void Sondur(bool hemen)
    {
        if (!gorsel) return;
        gorsel = false;
        gorselli = Mathf.Max(0, gorselli - 1);
        if (isikVar) { isikli = Mathf.Max(0, isikli - 1); isikVar = false; }
        if (sesVar) { sesli = Mathf.Max(0, sesli - 1); sesVar = false; }
        foreach (var a in alevler)
        {
            if (a.ates == null) continue;
            foreach (var ps in a.ates.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (cit != null && cit.gameObject == a.ates.gameObject) cit.Stop();
            Destroy(a.ates.gameObject, hemen ? 1.2f : 2f);
        }
        alevler.Clear();
        if (isik != null) Destroy(isik.gameObject);
        isik = null;
        cit = null;
    }

    // yanık: deri kararır (kalıcı), her hasarda turuncu parlar
    void Boya()
    {
        Color kara = Color.Lerp(Color.white, new Color(0.3f, 0.26f, 0.24f), kararma * 0.72f);
        Color kor = Color.Lerp(Color.white, new Color(1.7f, 0.95f, 0.55f), nabiz * (Yaniyor ? 0.6f : 0f));
        // gölge kadın rengini (saydamlığını) malzemeden kendi yazıyor: blok onu ezip görünürlüğü yanma anında donduruyordu, yanığı o uygular
        if (TryGetComponent(out GolgeZombi golge)) { golge.yanikRenk = kara * kor; return; }
        if (rs == null) RendererlariAl();
        if (rs.Length == 0) return;
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i];
            if (r == null) continue;
            for (int m = 0; m < asil[i].Length; m++)
            {
                r.GetPropertyBlock(mpb, m);
                Color c = asil[i][m] * kara * kor;
                c.a = asil[i][m].a;
                mpb.SetColor(BaseColor, c);
                mpb.SetColor(RenkId, c);
                r.SetPropertyBlock(mpb, m);
            }
        }
    }

    void RendererlariAl()
    {
        mpb = new MaterialPropertyBlock();
        var liste = new List<Renderer>();
        var renkler = new List<Color[]>();
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            // mermi yarası / kan kopyalarına dokunma
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
            var mats = r.sharedMaterials;
            if (mats.Length == 0 || mats[0] == null || mats[0].name.StartsWith("Kan")) continue;
            var c = new Color[mats.Length];
            for (int m = 0; m < mats.Length; m++)
                c[m] = mats[m] == null ? Color.white : mats[m].HasProperty(BaseColor) ? mats[m].GetColor(BaseColor) : mats[m].HasProperty(RenkId) ? mats[m].GetColor(RenkId) : Color.white;
            liste.Add(r);
            renkler.Add(c);
        }
        rs = liste.ToArray();
        asil = renkler.ToArray();
    }
}
