using System.Collections.Generic;
using UnityEngine;

// zombide mermi yarası (derinin kendi üçgenlerinden, aynı kemiklerle deforme olur), aşağı süzülen kan,
// kan fışkırması, duvar / zemin lekesi
public static class KanEfekti
{
    const int LekeSiniri = 70;
    const float LekeOmru = 50f, LekeSonum = 8f;

    static bool yuklendi, var_;
    static Material yaraMat, akintiMat, lekeMat;
    static ParticleSystem fiskirma;
    static Mesh kare, akintiKare;
    static MaterialPropertyBlock mpb;
    static readonly int AnaHarita = Shader.PropertyToID("_BaseMap_ST");
    static readonly int Renk = Shader.PropertyToID("_BaseColor");

    static bool Hazirla()
    {
        if (!yuklendi)
        {
            yuklendi = true;
            yaraMat = Resources.Load<Material>("Efektler/Malzeme/Kan_Yara");
            akintiMat = Resources.Load<Material>("Efektler/Malzeme/Kan_Akinti");
            lekeMat = Resources.Load<Material>("Efektler/Malzeme/Kan_Leke");
            fiskirma = Resources.Load<ParticleSystem>("Efektler/KanFiskirma");
            var_ = yaraMat != null && fiskirma != null;
            mpb = new MaterialPropertyBlock();
            kare = Kare(-0.5f, 0.5f);
            akintiKare = Kare(-1f, 0f);
        }
        return var_;
    }

    // vuruş anı: yara + fışkırma; yoksa false (eski efekt oynasın). kemik null: gövde bulunamadı, yara yok
    // oyun başında: ilk isabette malzeme / ağ yükleme takılması olmasın
    public static void Isit() => Hazirla();

    public static bool Isabet(Dusman d, Vector3 nokta, Vector3 normal, Transform kemik, Vector3 mermiYonu, float guc, bool sacma)
    {
        if (!Hazirla() || d == null) return false;
        mermiYonu.Normalize();
        // fışkırma yüzeyden dışarı ve biraz atıcıya doğru
        Vector3 cikis = (normal * 0.75f - mermiYonu * 0.35f).normalized;
        EfektHavuzu.Oynat(fiskirma, nokta, Quaternion.LookRotation(cikis), 1.4f);
        if (kemik != null)
        {
            float boy = Mathf.Lerp(0.13f, 0.19f, Mathf.InverseLerp(20f, 160f, guc)) * (sacma ? 0.65f : 1f);
            Yara(d, nokta, normal, kemik, boy, guc >= 60f && !sacma, Random.value < (sacma ? 0.35f : 0.8f));
        }
        // arada bir yere birkaç damla
        if (Random.value < (sacma ? 0.12f : 0.3f)) Leke(nokta, Vector3.down + mermiYonu * 0.3f, Random.Range(0.14f, 0.26f), 2.2f);
        return true;
    }

    // ağır silah gövdeden çıkınca: arkadan fışkırma, sırtta çıkış yarası, arkadaki duvara leke
    public static bool Cikis(Dusman d, Vector3 nokta, Vector3 mermiYonu, float yaricap)
    {
        if (!Hazirla() || d == null) return false;
        mermiYonu.Normalize();
        Vector3 arka = nokta + mermiYonu * (yaricap * 1.6f);
        EfektHavuzu.Oynat(fiskirma, arka, Quaternion.LookRotation(mermiYonu), 1.4f);
        if (DusmanYuzeyi.Bul(d.gameObject, arka + mermiYonu * 1.5f, -mermiYonu, 0f, 3f, out Vector3 sn, out Vector3 snor, out Transform sk))
            Yara(d, sn, snor, sk, 0.21f, true, true);
        Leke(arka, mermiYonu + Vector3.down * 0.15f, Random.Range(0.45f, 0.8f), 3f);
        return true;
    }

    public static void Fiskir(Vector3 nokta, Vector3 yon)
    {
        if (!Hazirla()) return;
        EfektHavuzu.Oynat(fiskirma, nokta, Quaternion.LookRotation(yon.normalized), 1.4f);
    }

    // noktanın altındaki zemine kan (damla, kopan uzuv)
    public static void ZeminLekesi(Vector3 nokta, float boy)
    {
        if (!Hazirla()) return;
        Leke(nokta + Vector3.up * 0.2f, Vector3.down, boy, 3f);
    }

    // çarpılan yüzeye doğrudan leke
    public static void YuzeyLekesi(Vector3 nokta, Vector3 normal, float boy)
    {
        if (!Hazirla() || lekeMat == null) return;
        LekeKoy(nokta, normal, boy);
    }

    // öldürünce ayağının dibine kan
    public static void Olum(Dusman d, Vector3 nokta, Vector3 mermiYonu)
    {
        if (!Hazirla() || d == null) return;
        Vector3 p = new Vector3(nokta.x, d.transform.position.y + 0.4f, nokta.z) + mermiYonu.normalized * 0.4f;
        Leke(p, Vector3.down, Random.Range(0.6f, 0.95f), 2f);
    }

    static int butceKaresi = -1, butce;

    static void Yara(Dusman d, Vector3 nokta, Vector3 normal, Transform kemik, float boy, bool buyuk, bool akinti)
    {
        // pompalı tek karede 6 yara açmasın: karede en fazla 3
        if (Time.frameCount != butceKaresi) { butceKaresi = Time.frameCount; butce = 0; }
        if (butce >= 3) return;
        butce++;
        var tasiyici = d.GetComponent<YaraTasiyici>();
        if (tasiyici == null) tasiyici = d.gameObject.AddComponent<YaraTasiyici>();

        Vector3 asagi = Vector3.ProjectOnPlane(Vector3.down, normal);
        if (asagi.sqrMagnitude < 0.01f) asagi = Vector3.ProjectOnPlane(-d.transform.up, normal);
        asagi.Normalize();
        float s = boy * Random.Range(0.85f, 1.15f);
        int v = buyuk ? 6 + Random.Range(0, 2) : Random.Range(0, 6);
        var st = new Vector4(0.25f, 0.5f, (v % 4) * 0.25f, 0.5f - (v / 4) * 0.5f);

        // önce deriye yapışık ağ, olmazsa kemiğe bağlı düz kare
        Renderer y = DeriYarasi(d, nokta, normal, asagi, s * 0.5f, s * 0.5f, s * 0.5f, yaraMat, st, "Yara");
        bool deri = y != null;
        if (!deri) y = Kare(kemik, nokta + normal * 0.006f, normal, asagi, new Vector3(s, s, 1f), kare, yaraMat, st, "Yara");

        Renderer a = null;
        float uzun = 0f;
        int kolon = Random.Range(0, 8);
        if (akinti && akintiMat != null)
        {
            uzun = s * 2.2f * Random.Range(0.55f, 1f);
            var st0 = AkintiST(kolon, 0.15f);
            a = deri ? DeriYarasi(d, nokta - asagi * (s * 0.04f), normal, asagi, s * 0.22f, s * 0.06f, uzun, akintiMat, st0, "Akinti") : null;
            if (a == null) a = Kare(kemik, nokta + normal * 0.007f - asagi * (s * 0.04f), normal, asagi, new Vector3(s * 0.45f, uzun, 1f), akintiKare, akintiMat, st0, "Akinti");
        }
        tasiyici.Ekle(y, a, kolon);
    }

    // akıntı uzarken doku kayıyor: görünen kısım tepeden aşağı f kadar
    public static Vector4 AkintiST(int kolon, float f)
    {
        f = Mathf.Clamp(f, 0.05f, 1f);
        return new Vector4(0.125f, 1f / f, kolon * 0.125f, 1f - 1f / f);
    }

    public static void ST(Renderer r, Vector4 st)
    {
        if (r == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetVector(AnaHarita, st);
        r.SetPropertyBlock(mpb);
    }

    // ---------------------------------------------------------------- deriye yapışık yara ağı
    sealed class AgVerisi { public Vector3[] v, n; public BoneWeight[] w; public Matrix4x4[] bind; }
    static readonly Dictionary<Mesh, AgVerisi> veriler = new Dictionary<Mesh, AgVerisi>();

    static AgVerisi Veri(Mesh m)
    {
        if (m == null) return null;
        if (veriler.TryGetValue(m, out var v)) return v;
        v = null;
        if (m.isReadable)
        {
            var w = m.boneWeights;
            if (w != null && w.Length == m.vertexCount && m.bindposes.Length > 0)
                v = new AgVerisi { v = m.vertices, n = m.normals, w = w, bind = m.bindposes };
        }
        veriler[m] = v;
        return v;
    }

    static readonly Dictionary<int, int> harita = new Dictionary<int, int>();
    static readonly List<Vector3> yPos = new List<Vector3>(), yNor = new List<Vector3>();
    static readonly List<Vector2> yUv = new List<Vector2>();
    static readonly List<BoneWeight> yAg = new List<BoneWeight>();
    static readonly List<int> yTri = new List<int>();

    // vurulan yerin etrafındaki üçgenleri kopyala; aynı kemik ağırlıklarıyla çizilir, deri nasıl oynarsa öyle oynar
    static SkinnedMeshRenderer DeriYarasi(Dusman d, Vector3 nokta, Vector3 normal, Vector3 asagi, float yarim, float ust, float alt,
                                          Material mat, Vector4 st, string ad)
    {
        var yz = d.GetComponent<DusmanYuzeyi>();
        if (yz == null || mat == null || !yz.SonParca(out var r, out var bake, out var tri, out var M)) return null;
        var veri = Veri(r.sharedMesh);
        if (veri == null || bake.Count != veri.v.Length) return null;

        Matrix4x4 ters = M.inverse;
        Vector3 h = ters.MultiplyPoint3x4(nokta);
        Vector3 n = ters.MultiplyVector(normal).normalized;
        Vector3 up = ters.MultiplyVector(-asagi);
        up = (up - n * Vector3.Dot(up, n)).normalized;
        Vector3 sag = Vector3.Cross(n, up);
        float s = M.MultiplyVector(Vector3.right).magnitude;
        if (s < 1e-6f) s = 1f;
        float g = yarim / s, u0 = ust / s, a0 = alt / s;
        float derin = Mathf.Max(g, 0.5f * (u0 + a0)) * 0.6f + 0.03f / s;

        harita.Clear(); yPos.Clear(); yNor.Clear(); yUv.Clear(); yAg.Clear(); yTri.Clear();
        float olcek = 0f;
        int olcu = 0;
        // çoğu üçgen tek köşenin uzaklığıyla elensin (15 bin üçgen her isabette)
        float R = Mathf.Max(g * 1.6f, Mathf.Max(u0, a0) + g) + 0.06f / s;
        float R2 = R * R;
        float hx = h.x, hy = h.y, hz = h.z;
        for (int i = 0; i + 2 < tri.Length; i += 3)
        {
            int ia = tri[i];
            Vector3 a = bake[ia];
            float dx = a.x - hx, dy = a.y - hy, dz = a.z - hz;
            if (dx * dx + dy * dy + dz * dz > R2) continue;
            int ib = tri[i + 1], ic = tri[i + 2];
            Vector3 b = bake[ib], c = bake[ic];
            Vector3 m = (a + b + c) * (1f / 3f) - h;
            float mz = Vector3.Dot(m, n);
            if (mz > derin || mz < -derin) continue;
            float mx = Vector3.Dot(m, sag), my = Vector3.Dot(m, up);
            if (mx < -g * 1.5f || mx > g * 1.5f || my < -a0 - g * 0.5f || my > u0 + g * 0.5f) continue;
            Vector3 fn = Vector3.Cross(b - a, c - a);
            float fl = fn.magnitude;
            if (fl < 1e-12f || Vector3.Dot(fn, n) < 0.25f * fl) continue;
            Vector2 ua = UV(a, h, sag, up, g, u0, a0), ub = UV(b, h, sag, up, g, u0, a0), uc = UV(c, h, sag, up, g, u0, a0);
            if ((ua.x < 0f && ub.x < 0f && uc.x < 0f) || (ua.x > 1f && ub.x > 1f && uc.x > 1f) ||
                (ua.y < 0f && ub.y < 0f && uc.y < 0f) || (ua.y > 1f && ub.y > 1f && uc.y > 1f)) continue;
            // bağlama pozu ile bu kare arasındaki ölçek (kenar boyu deride korunur)
            if (olcu < 8)
            {
                float bb = (veri.v[ib] - veri.v[ia]).magnitude;
                if (bb > 1e-9f) { olcek += (b - a).magnitude / bb; olcu++; }
            }
            yTri.Add(Ekle(ia, ua, veri)); yTri.Add(Ekle(ib, ub, veri)); yTri.Add(Ekle(ic, uc, veri));
        }
        if (yTri.Count == 0) return null;
        // deriden bir buçuk milim dışarı
        float k = olcu > 0 ? olcek / olcu : 1f;
        float eps = 0.0015f / (s * Mathf.Max(1e-6f, k));
        for (int i = 0; i < yPos.Count; i++) yPos[i] += yNor[i] * eps;

        var ag = new Mesh { name = ad };
        ag.SetVertices(yPos);
        ag.SetNormals(yNor);
        ag.SetUVs(0, yUv);
        ag.boneWeights = yAg.ToArray();
        ag.bindposes = veri.bind;
        ag.SetTriangles(yTri, 0);
        ag.RecalculateTangents();
        ag.RecalculateBounds();

        var go = new GameObject(ad);
        var t = go.transform;
        t.SetParent(r.transform.parent, false);
        t.localPosition = r.transform.localPosition;
        t.localRotation = r.transform.localRotation;
        t.localScale = r.transform.localScale;
        var smr = go.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = ag;
        smr.bones = r.bones;
        smr.rootBone = r.rootBone;
        smr.quality = r.quality;
        smr.localBounds = r.localBounds;
        smr.sharedMaterial = mat;
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ST(smr, st);
        return smr;
    }

    static Vector2 UV(Vector3 p, Vector3 h, Vector3 sag, Vector3 up, float g, float u0, float a0)
    {
        Vector3 q = p - h;
        return new Vector2(Vector3.Dot(q, sag) / (2f * g) + 0.5f, (Vector3.Dot(q, up) + a0) / (u0 + a0));
    }

    static int Ekle(int kaynak, Vector2 uv, AgVerisi veri)
    {
        if (harita.TryGetValue(kaynak, out int i)) return i;
        i = yPos.Count;
        harita[kaynak] = i;
        yPos.Add(veri.v[kaynak]);
        yNor.Add(veri.n != null && veri.n.Length > kaynak ? veri.n[kaynak] : Vector3.up);
        yUv.Add(new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y)));
        yAg.Add(veri.w[kaynak]);
        return i;
    }

    // yedek: kemiğe bağlı düz kare
    static Renderer Kare(Transform kemik, Vector3 konum, Vector3 normal, Vector3 asagi, Vector3 dunyaOlcek, Mesh m, Material mat, Vector4 st, string ad)
    {
        var go = new GameObject(ad);
        var t = go.transform;
        t.SetPositionAndRotation(konum, Quaternion.LookRotation(-normal, -asagi));
        t.SetParent(kemik, true);
        Vector3 ls = kemik.lossyScale;
        t.localScale = new Vector3(dunyaOlcek.x / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), dunyaOlcek.y / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), dunyaOlcek.z / Mathf.Max(1e-5f, Mathf.Abs(ls.z)));
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ST(r, st);
        return r;
    }

    // ---------------------------------------------------------------- duvar / zemin lekesi
    sealed class LekeKaydi { public Transform t; public MeshRenderer r; public float olum; public bool aktif; }
    static readonly LekeKaydi[] lekeler = new LekeKaydi[LekeSiniri];
    static int siradaki;
    static Transform lekeKok;

    static void Leke(Vector3 bas, Vector3 yon, float boy, float menzil)
    {
        if (lekeMat == null) return;
        var isabetler = Physics.RaycastAll(bas, yon.normalized, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(isabetler, (x, y) => x.distance.CompareTo(y.distance));
        foreach (var h in isabetler)
        {
            // zombiye, oyuncuya, itilen eşyaya değil
            if (h.collider is CharacterController || h.collider.attachedRigidbody != null || h.collider.GetComponentInParent<Dusman>() != null) continue;
            LekeKoy(h.point, h.normal, boy * Mathf.Lerp(1f, 0.6f, h.distance / menzil));
            return;
        }
    }

    static void LekeKoy(Vector3 p, Vector3 n, float boy)
    {
        if (lekeKok == null)
        {
            var go = new GameObject("KanLekeleri");
            lekeKok = go.transform;
            go.AddComponent<LekeSurucu>();
            for (int i = 0; i < LekeSiniri; i++) lekeler[i] = null;
        }
        var l = lekeler[siradaki];
        if (l == null || l.t == null)
        {
            var go = new GameObject("KanLekesi");
            go.transform.SetParent(lekeKok, false);
            go.AddComponent<MeshFilter>().sharedMesh = kare;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = lekeMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l = new LekeKaydi { t = go.transform, r = r };
            lekeler[siradaki] = l;
        }
        siradaki = (siradaki + 1) % LekeSiniri;
        Vector3 ust = Mathf.Abs(n.y) > 0.95f ? Vector3.forward : Vector3.up;
        l.t.SetPositionAndRotation(p + n * 0.01f, Quaternion.AngleAxis(Random.Range(0f, 360f), n) * Quaternion.LookRotation(-n, ust));
        l.t.localScale = new Vector3(boy, boy, 1f);
        int v = Random.Range(0, 4);
        mpb.Clear();
        mpb.SetVector(AnaHarita, new Vector4(0.5f, 0.5f, (v % 2) * 0.5f, (v / 2) * 0.5f));
        mpb.SetColor(Renk, Color.white);
        l.r.SetPropertyBlock(mpb);
        l.r.enabled = true;
        l.olum = Time.time + LekeOmru;
        l.aktif = true;
    }

    sealed class LekeSurucu : MonoBehaviour
    {
        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < LekeSiniri; i++)
            {
                var l = lekeler[i];
                if (l == null || !l.aktif || l.t == null) continue;
                float kalan = l.olum - t;
                if (kalan <= 0f) { l.aktif = false; l.r.enabled = false; }
                else if (kalan < LekeSonum)
                {
                    l.r.GetPropertyBlock(mpb);
                    mpb.SetColor(Renk, new Color(1f, 1f, 1f, kalan / LekeSonum));
                    l.r.SetPropertyBlock(mpb);
                }
            }
        }
    }

    static Mesh Kare(float y0, float y1)
    {
        var m = new Mesh { name = "KanKare" };
        m.vertices = new[] { new Vector3(-0.5f, y0, 0f), new Vector3(0.5f, y0, 0f), new Vector3(-0.5f, y1, 0f), new Vector3(0.5f, y1, 0f) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        m.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateBounds();
        return m;
    }
}

// zombinin üstündeki yaralar: en fazla 12, eski olan silinir; kan akıntısı yavaşça uzar
public class YaraTasiyici : MonoBehaviour
{
    struct Kayit { public Renderer yara, akinti; public int kolon; public float bas; }
    readonly List<Kayit> yaralar = new List<Kayit>();

    public void Ekle(Renderer yara, Renderer akinti, int kolon)
    {
        if (yaralar.Count >= 12)
        {
            Sil(yaralar[0]);
            yaralar.RemoveAt(0);
        }
        yaralar.Add(new Kayit { yara = yara, akinti = akinti, kolon = kolon, bas = Time.time });
    }

    static void Sil(Kayit k)
    {
        foreach (var r in new[] { k.yara, k.akinti })
        {
            if (r == null) continue;
            if (r is SkinnedMeshRenderer s && s.sharedMesh != null) Destroy(s.sharedMesh);
            Destroy(r.gameObject);
        }
    }

    void OnDestroy()
    {
        // zombi silinince kopya ağlar bellekte kalmasın
        foreach (var k in yaralar)
            foreach (var r in new[] { k.yara, k.akinti })
                if (r is SkinnedMeshRenderer s && s != null && s.sharedMesh != null) Destroy(s.sharedMesh);
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < yaralar.Count; i++)
        {
            var k = yaralar[i];
            if (k.akinti == null) continue;
            float g = t - k.bas;
            if (g > 4.5f) continue;
            // önce hızlı, sonra ağır ağır süzülür
            float u = 1f - Mathf.Exp(-g * 1.1f);
            KanEfekti.ST(k.akinti, KanEfekti.AkintiST(k.kolon, Mathf.Lerp(0.15f, 1f, u)));
        }
    }
}
