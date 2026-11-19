using System.Collections.Generic;
using UnityEngine;

// mermi zombinin kapsülüne değil görünen gövdesine gelsin diye
public class DusmanYuzeyi : MonoBehaviour
{
    class Parca
    {
        public SkinnedMeshRenderer renderer;
        public Mesh bake;
        public int[] ucgenler;
        public readonly List<Vector3> noktalar = new List<Vector3>();
        public bool olcekliMi;
        public bool olculdu;
        public int sonKare = -1;
        public Matrix4x4 dunyaYerel;
        public Matrix4x4 yerelDunya;
    }

    Parca[] parcalar;
    Parca sonParca;

    // son bulunan parçanın bu karedeki pişmiş ağı (deriye yapışık yara için)
    public bool SonParca(out SkinnedMeshRenderer r, out List<Vector3> noktalar, out int[] ucgenler, out Matrix4x4 yerelDunya)
    {
        r = null; noktalar = null; ucgenler = null; yerelDunya = Matrix4x4.identity;
        if (sonParca == null || sonParca.renderer == null || sonParca.sonKare != Time.frameCount) return false;
        r = sonParca.renderer;
        noktalar = sonParca.noktalar;
        ucgenler = sonParca.ucgenler;
        yerelDunya = sonParca.yerelDunya;
        return true;
    }

    void Hazirla()
    {
        if (parcalar != null) return;

        SkinnedMeshRenderer[] renderlar = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        List<Parca> liste = new List<Parca>();
        foreach (SkinnedMeshRenderer r in renderlar)
        {
            if (r == null || r.sharedMesh == null) continue;
            liste.Add(new Parca { renderer = r, bake = new Mesh() });
        }
        parcalar = liste.ToArray();
    }

    void OnDestroy()
    {
        if (parcalar == null) return;
        foreach (Parca p in parcalar)
        {
            if (p.bake != null) Destroy(p.bake);
        }
    }

    public static bool Bul(GameObject zombi, Vector3 baslangic, Vector3 yon, float enAz, float enCok,
                           out Vector3 nokta, out Vector3 normal, out Transform kemik)
    {
        nokta = Vector3.zero;
        normal = Vector3.up;
        kemik = null;
        if (zombi == null) return false;

        DusmanYuzeyi yuzey = zombi.GetComponent<DusmanYuzeyi>();
        if (yuzey == null) yuzey = zombi.AddComponent<DusmanYuzeyi>();
        return yuzey.Ara(baslangic, yon, enAz, enCok, out nokta, out normal, out kemik);
    }

    bool Ara(Vector3 baslangic, Vector3 yon, float enAz, float enCok,
             out Vector3 nokta, out Vector3 normal, out Transform kemik)
    {
        nokta = Vector3.zero;
        normal = Vector3.up;
        kemik = null;

        Hazirla();
        float boy = yon.magnitude;
        if (boy < 1e-6f) return false;
        yon /= boy;
        Ray isin = new Ray(baslangic, yon);

        float enIyi = float.MaxValue;
        Parca enIyiParca = null;
        Vector3 enIyiNormalYerel = Vector3.zero;
        int enIyiUcgen = -1;
        float enIyiU = 0f, enIyiV = 0f;

        foreach (Parca p in parcalar)
        {
            SkinnedMeshRenderer r = p.renderer;
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

            Bounds sinir = r.bounds;
            sinir.Expand(0.05f);
            if (!sinir.IntersectRay(isin)) continue;

            Guncelle(p);

            Vector3 ol = p.dunyaYerel.MultiplyPoint3x4(baslangic);
            Vector3 dl = p.dunyaYerel.MultiplyVector(yon);

            List<Vector3> v = p.noktalar;
            int[] tri = p.ucgenler;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 a = v[tri[i]];
                Vector3 b = v[tri[i + 1]];
                Vector3 c = v[tri[i + 2]];
                if (UcgenKesisimi(ol, dl, a, b, c, out float t, out float bu, out float bv) && t >= enAz && t <= enCok && t < enIyi)
                {
                    enIyi = t;
                    enIyiParca = p;
                    enIyiNormalYerel = Vector3.Cross(b - a, c - a);
                    enIyiUcgen = i;
                    enIyiU = bu; enIyiV = bv;
                }
            }
        }

        if (enIyiParca == null) return false;
        sonParca = enIyiParca;

        nokta = baslangic + yon * enIyi;
        normal = enIyiParca.yerelDunya.MultiplyVector(enIyiNormalYerel).normalized;
        if (Vector3.Dot(normal, yon) > 0f) normal = -normal;
        if (normal.sqrMagnitude < 0.5f) normal = -yon;

        // derinin o noktayı taşıyan kemiği; en yakın kemik kambur zombide yüzü omuza veriyordu (kafa vuruşu gövde sayılıyordu)
        kemik = AgirlikKemigi(enIyiParca, enIyiUcgen, enIyiU, enIyiV);
        if (kemik == null) kemik = EnYakinKemik(enIyiParca.renderer, nokta);
        return true;
    }

    static readonly Dictionary<Mesh, BoneWeight[]> agirliklar = new Dictionary<Mesh, BoneWeight[]>();
    static readonly Dictionary<int, float> kemikPayi = new Dictionary<int, float>();

    static Transform AgirlikKemigi(Parca p, int ucgen, float u, float v)
    {
        Mesh m = p.renderer != null ? p.renderer.sharedMesh : null;
        if (m == null || ucgen < 0 || p.ucgenler == null || ucgen + 2 >= p.ucgenler.Length) return null;
        if (!agirliklar.TryGetValue(m, out BoneWeight[] w))
        {
            w = m.isReadable ? m.boneWeights : null;
            if (w != null && w.Length != m.vertexCount) w = null;
            agirliklar[m] = w;
        }
        Transform[] kemikler = p.renderer.bones;
        if (w == null || kemikler == null || kemikler.Length == 0) return null;
        kemikPayi.Clear();
        float[] kose = { 1f - u - v, u, v };
        for (int j = 0; j < 3; j++)
        {
            int k = p.ucgenler[ucgen + j];
            if (k < 0 || k >= w.Length) return null;
            BoneWeight b = w[k];
            Ekle(b.boneIndex0, b.weight0 * kose[j]);
            Ekle(b.boneIndex1, b.weight1 * kose[j]);
            Ekle(b.boneIndex2, b.weight2 * kose[j]);
            Ekle(b.boneIndex3, b.weight3 * kose[j]);
        }
        int en = -1;
        float enPay = 0f;
        foreach (var kv in kemikPayi)
            if (kv.Value > enPay && kv.Key < kemikler.Length && kemikler[kv.Key] != null) { enPay = kv.Value; en = kv.Key; }
        return en >= 0 ? kemikler[en] : null;
    }

    static void Ekle(int kemik, float pay)
    {
        if (pay <= 0f) return;
        kemikPayi.TryGetValue(kemik, out float eski);
        kemikPayi[kemik] = eski + pay;
    }

    // karede bir kez hesapla, pompalıda 6 kere yapmasın
    static void Guncelle(Parca p)
    {
        Transform tr = p.renderer.transform;

        if (p.sonKare != Time.frameCount)
        {
            p.renderer.BakeMesh(p.bake);
            p.bake.GetVertices(p.noktalar);

            if (p.ucgenler == null) p.ucgenler = p.bake.triangles;
            if (!p.olculdu)
            {
                // sınır kutusu karşılaştırması 1.2 ölçekli derilerde yanlış matrisi seçiyordu (gövde %20 büyük, kol vuruşları boşa)
                bool? kesin = OlcekliMi(p.renderer, p.noktalar);
                if (kesin.HasValue) p.olcekliMi = kesin.Value;
                else
                {
                    p.bake.RecalculateBounds();
                    Matrix4x4 olcekli = tr.localToWorldMatrix;
                    Matrix4x4 olceksiz = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
                    Vector3 hedef = p.renderer.bounds.size;
                    float fa = (DunyaSiniri(p.bake.bounds, olcekli).size - hedef).sqrMagnitude;
                    float fb = (DunyaSiniri(p.bake.bounds, olceksiz).size - hedef).sqrMagnitude;
                    p.olcekliMi = fa <= fb;
                }
                p.olculdu = true;
            }
            p.sonKare = Time.frameCount;
        }

        p.yerelDunya = p.olcekliMi ? tr.localToWorldMatrix : Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
        p.dunyaYerel = p.yerelDunya.inverse;
    }

    // tek kemiğe tam bağlı bir köşeyi kemikle elle deriyip pişmiş haliyle karşılaştır: hangi matris doğru, kesin
    sealed class Ornek { public int kose = -1, kemik; public Vector3 bag; }
    static readonly Dictionary<Mesh, Ornek> ornekler = new Dictionary<Mesh, Ornek>();

    public static bool? OlcekliMi(SkinnedMeshRenderer r, List<Vector3> pisik)
    {
        Mesh m = r != null ? r.sharedMesh : null;
        if (m == null || !m.isReadable) return null;
        if (!ornekler.TryGetValue(m, out var o))
        {
            o = new Ornek();
            var w = m.boneWeights;
            var bp = m.bindposes;
            if (w != null && w.Length == m.vertexCount && bp.Length > 0)
            {
                var v = m.vertices;
                for (int i = 0; i < w.Length; i++)
                {
                    if (w[i].weight0 < 0.999f || w[i].boneIndex0 >= bp.Length) continue;
                    o.kose = i;
                    o.kemik = w[i].boneIndex0;
                    o.bag = bp[o.kemik].MultiplyPoint3x4(v[i]);
                    break;
                }
            }
            ornekler[m] = o;
        }
        Transform[] kemikler = r.bones;
        if (o.kose < 0 || o.kose >= pisik.Count || kemikler == null || o.kemik >= kemikler.Length || kemikler[o.kemik] == null) return null;
        Vector3 gercek = kemikler[o.kemik].localToWorldMatrix.MultiplyPoint3x4(o.bag);
        Transform tr = r.transform;
        Vector3 a = tr.localToWorldMatrix.MultiplyPoint3x4(pisik[o.kose]);
        Vector3 b = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one).MultiplyPoint3x4(pisik[o.kose]);
        return (a - gercek).sqrMagnitude <= (b - gercek).sqrMagnitude;
    }

    static Bounds DunyaSiniri(Bounds yerel, Matrix4x4 m)
    {
        Vector3 c = yerel.center;
        Vector3 e = yerel.extents;
        Bounds sonuc = new Bounds(m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z)), Vector3.zero);
        for (int i = 1; i < 8; i++)
        {
            Vector3 k = new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
            sonuc.Encapsulate(m.MultiplyPoint3x4(c + k));
        }
        return sonuc;
    }

    static Transform EnYakinKemik(SkinnedMeshRenderer r, Vector3 nokta)
    {
        Transform[] kemikler = r.bones;
        Transform en = null;
        float enYakin = float.MaxValue;
        if (kemikler != null)
        {
            foreach (Transform k in kemikler)
            {
                if (k == null) continue;
                float d = (k.position - nokta).sqrMagnitude;
                if (d < enYakin)
                {
                    enYakin = d;
                    en = k;
                }
            }
        }
        if (en == null) en = r.rootBone != null ? r.rootBone : r.transform;
        return en;
    }

    static bool UcgenKesisimi(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t, out float u, out float vv)
    {
        t = 0f; u = 0f; vv = 0f;
        Vector3 e1 = b - a;
        Vector3 e2 = c - a;
        Vector3 p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (det > -1e-12f && det < 1e-12f) return false;
        float inv = 1f / det;
        Vector3 s = o - a;
        u = Vector3.Dot(s, p) * inv;
        if (u < 0f || u > 1f) return false;
        Vector3 q = Vector3.Cross(s, e1);
        vv = Vector3.Dot(d, q) * inv;
        if (vv < 0f || u + vv > 1f) return false;
        t = Vector3.Dot(e2, q) * inv;
        return t >= 0f;
    }
}
