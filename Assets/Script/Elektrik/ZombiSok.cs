using System.Collections.Generic;
using UnityEngine;

// 24.11 jeneratör desteği (kullanıcı: "jeneratörde silahlarımız güçlendiğinde daha efektif ve bu oyuna uygun bir sistem"): şebekeye bağlı
// silahın mermisi zombiye akım taşır. Vurulan zombi bir an sendeler (JeneratorDestegi.Sok), gövdesi kor gibi kırpışarak parlar, vuruş
// noktasından gövdeye iki kısa çatallı ark atlar, kıvılcım dökülür. Renk soğuk beyaz - sodyum (neon mavi değil). Yanma gibi renk bloğu
// yazar, bitince bulduğu rengi geri koyar (yanık tonu bozulmasın)
public class ZombiSok : MonoBehaviour
{
    const float Sure = 0.32f;
    // 2.3 yüzü bembeyaz patlatıyordu, deri kalsın
    static readonly Color Parlama = new Color(1.75f, 1.55f, 1.2f);
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), RenkId = Shader.PropertyToID("_Color");
    static Material arkMat;
    // test: bu oturumda kaç şok
    public static int Sayi;

    Dusman d;
    Animator an;
    Renderer[] rs;
    Color[][] taban;
    MaterialPropertyBlock mpb;
    LineRenderer[] arklar;
    readonly List<Transform> hedefler = new List<Transform>();
    float bas = -10f, siddet = 1f;
    Vector3 nokta;
    bool golge;

    public static void Vur(Dusman d, Vector3 nokta, float siddet)
    {
        if (d == null) return;
        if (!d.TryGetComponent(out ZombiSok s)) s = d.gameObject.AddComponent<ZombiSok>();
        s.Baslat(nokta, siddet);
    }

    public bool Suruyor => Time.time - bas < Sure;

    void Awake()
    {
        d = GetComponent<Dusman>();
        an = GetComponent<Animator>();
        golge = GetComponent<GolgeZombi>() != null;
        mpb = new MaterialPropertyBlock();
    }

    void Baslat(Vector3 nokta, float siddet)
    {
        this.nokta = nokta;
        this.siddet = siddet;
        if (rs == null) RendererlariAl();
        if (arklar == null) ArklariKur();
        // yeni şok başlarken renk tabanını oku (sürenler üst üste binerse ilkininki kalır)
        if (!Suruyor) TabanOku();
        bas = Time.time;
        enabled = true;
        Sayi++;
        HedefleriBul();
        foreach (var a in arklar) a.enabled = true;
        ArklariCiz(1f);
    }

    void Update()
    {
        float t = (Time.time - bas) / Sure;
        if (t >= 1f) { Temizle(); return; }
        // 20-25 Hz kırpışma, sönerek
        float k = (1f - t) * (Mathf.PerlinNoise(Time.time * 41f, 0.5f) > 0.42f ? 1f : 0.3f) * siddet;
        Boya(k);
        if (Time.frameCount % 2 == 0) ArklariCiz(k);
    }

    void Temizle()
    {
        enabled = false;
        Boya(0f);
        if (arklar != null) foreach (var a in arklar) if (a != null) a.enabled = false;
    }

    // vuruş noktasından gövdedeki bir kemiğe (göğüs / baş / kalça / üst kol) çatallı çizgi
    void HedefleriBul()
    {
        hedefler.Clear();
        if (an != null && an.isHuman)
            foreach (var b in new[] { HumanBodyBones.Chest, HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.Spine })
            {
                var k = an.GetBoneTransform(b);
                if (k != null) hedefler.Add(k);
            }
    }

    void ArklariCiz(float k)
    {
        Bounds b = d != null ? d.GovdeSiniri : new Bounds(transform.position + Vector3.up, Vector3.one);
        for (int i = 0; i < arklar.Length; i++)
        {
            var a = arklar[i];
            if (a == null) continue;
            // her ark gövdede başka bir noktaya
            Vector3 hedef = hedefler.Count > 0 ? hedefler[Random.Range(0, hedefler.Count)].position
                                              : b.center + Vector3.Scale(Random.insideUnitSphere, b.extents * 0.8f);
            Vector3 d0 = hedef - nokta;
            if (d0.sqrMagnitude < 0.0004f) { a.enabled = false; continue; }
            a.enabled = k > 0.05f;
            Vector3 n1 = Vector3.Cross(d0.normalized, Vector3.up);
            if (n1.sqrMagnitude < 1e-4f) n1 = Vector3.Cross(d0.normalized, Vector3.right);
            n1.Normalize();
            Vector3 n2 = Vector3.Cross(d0.normalized, n1);
            int n = a.positionCount;
            for (int j = 0; j < n; j++)
            {
                float u = j / (float)(n - 1);
                // uçlar sabit, orta noktalar sapar
                float s = Mathf.Sin(u * Mathf.PI) * 0.055f * siddet;
                a.SetPosition(j, Vector3.Lerp(nokta, hedef, u) + n1 * Random.Range(-s, s) + n2 * Random.Range(-s, s));
            }
            a.widthMultiplier = Mathf.Lerp(0.004f, 0.014f, k) * (i == 0 ? 1f : 0.6f);
        }
    }

    void ArklariKur()
    {
        if (arkMat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            arkMat = new Material(sh != null ? sh : Shader.Find("Sprites/Default")) { name = "SokArki" };
            if (arkMat.HasProperty(BaseColor)) arkMat.SetColor(BaseColor, new Color(2.6f, 2.3f, 1.6f, 1f));
            if (arkMat.HasProperty(RenkId)) arkMat.SetColor(RenkId, new Color(2.6f, 2.3f, 1.6f, 1f));
        }
        arklar = new LineRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("SokArki" + i);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = arkMat;
            lr.useWorldSpace = true;
            lr.positionCount = 7;
            lr.numCapVertices = 1;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.textureMode = LineTextureMode.Stretch;
            lr.enabled = false;
            arklar[i] = lr;
        }
    }

    void Boya(float k)
    {
        // gölge kadın rengini (saydamlığını) kendisi yazıyor
        if (golge || rs == null) return;
        Color carp = Color.Lerp(Color.white, Parlama, k);
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i];
            if (r == null) continue;
            for (int m = 0; m < taban[i].Length; m++)
            {
                r.GetPropertyBlock(mpb, m);
                Color c = taban[i][m] * carp;
                c.a = taban[i][m].a;
                mpb.SetColor(BaseColor, c);
                mpb.SetColor(RenkId, c);
                r.SetPropertyBlock(mpb, m);
            }
        }
    }

    // o anki renk (yanma bloğu yazmışsa o, yoksa malzemenin rengi): bitince buna dönülür
    void TabanOku()
    {
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i];
            if (r == null) continue;
            var mats = r.sharedMaterials;
            for (int m = 0; m < taban[i].Length && m < mats.Length; m++)
            {
                r.GetPropertyBlock(mpb, m);
                Color c = mpb.GetColor(BaseColor);
                if (c == default)
                    c = mats[m] == null ? Color.white : mats[m].HasProperty(BaseColor) ? mats[m].GetColor(BaseColor) : mats[m].HasProperty(RenkId) ? mats[m].GetColor(RenkId) : Color.white;
                taban[i][m] = c;
            }
        }
    }

    void RendererlariAl()
    {
        var liste = new List<Renderer>();
        var renkler = new List<Color[]>();
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            // mermi yarası / kan kopyaları ve kendi arklarımız dışarıda
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
            var mats = r.sharedMaterials;
            if (mats.Length == 0 || mats[0] == null || mats[0].name.StartsWith("Kan")) continue;
            liste.Add(r);
            renkler.Add(new Color[mats.Length]);
        }
        rs = liste.ToArray();
        taban = renkler.ToArray();
    }
}
