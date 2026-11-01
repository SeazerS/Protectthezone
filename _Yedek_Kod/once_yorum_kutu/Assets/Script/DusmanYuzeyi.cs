using System.Collections.Generic;
using UnityEngine;

// Mermi zombinin GORUNEN govdesinde hangi noktaya isabet etti, onu bulur.
//
// Zombilerin tek carpistiricisi kapsul seklindeki CharacterController. Physics.Raycast bu
// yuzden kapsulun yuzeyini veriyor; govde kapsulden birkac on cm iceride kaldigi icin kan
// efekti havada, zombinin disinda olusuyordu (ve zombi yururken yerinde kaliyordu).
// Burada ayni isabeti SkinnedMeshRenderer'in ucgenleri uzerinde yapiyoruz ve efektin
// baglanacagi en yakin KEMIGI de donduruyoruz, boylece kan govdeyle birlikte hareket eder.
//
// Bu bilesen, ilk isabette zombiye kendiliginden eklenir (prefab'a elle eklemek gerekmez).
public class DusmanYuzeyi : MonoBehaviour
{
    class Parca
    {
        public SkinnedMeshRenderer renderer;
        public Mesh bake;
        public int[] ucgenler;
        public readonly List<Vector3> noktalar = new List<Vector3>();
        public bool olcekliMi;          // BakeMesh ciktisi transform olcegini iceriyor mu (bir kere olculur)
        public bool olculdu;
        public int sonKare = -1;
        public Matrix4x4 dunyaYerel;    // dunya -> bake uzayi (kare basina bir kere)
        public Matrix4x4 yerelDunya;
    }

    Parca[] parcalar;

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

    // baslangic/yon: merminin kameradan cikis noktasi ve yonu. enAz/enCok: kapsul isabetine gore
    // aranacak mesafe araligi (metre). Basarisizsa false doner; cagiran kapsul isabetine duser.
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
                if (UcgenKesisimi(ol, dl, a, b, c, out float t) && t >= enAz && t <= enCok && t < enIyi)
                {
                    enIyi = t;
                    enIyiParca = p;
                    enIyiNormalYerel = Vector3.Cross(b - a, c - a);
                }
            }
        }

        if (enIyiParca == null) return false;

        nokta = baslangic + yon * enIyi;
        normal = enIyiParca.yerelDunya.MultiplyVector(enIyiNormalYerel).normalized;
        if (Vector3.Dot(normal, yon) > 0f) normal = -normal;   // isik yonune (disari) bak
        if (normal.sqrMagnitude < 0.5f) normal = -yon;

        kemik = EnYakinKemik(enIyiParca.renderer, nokta);
        return true;
    }

    // Zombi kare basina bir kere "pisirilir"; pompali gibi ayni karede coklu isabette tekrar etmez.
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
                // BakeMesh ciktisinin transform olcegini icerip icermedigi surume gore degisebiliyor.
                // Iki olasiligi de dunya sinirlariyla kiyaslayip dogrusunu bir kere seciyoruz.
                p.bake.RecalculateBounds();
                Matrix4x4 olcekli = tr.localToWorldMatrix;
                Matrix4x4 olceksiz = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
                Vector3 hedef = p.renderer.bounds.size;
                float fa = (DunyaSiniri(p.bake.bounds, olcekli).size - hedef).sqrMagnitude;
                float fb = (DunyaSiniri(p.bake.bounds, olceksiz).size - hedef).sqrMagnitude;
                p.olcekliMi = fa <= fb;
                p.olculdu = true;
            }
            p.sonKare = Time.frameCount;
        }

        p.yerelDunya = p.olcekliMi ? tr.localToWorldMatrix : Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
        p.dunyaYerel = p.yerelDunya.inverse;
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

    // Moller-Trumbore. Ucgenin iki yuzunu da sayar (zombi govdesi icten de vurulabilir).
    static bool UcgenKesisimi(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t)
    {
        t = 0f;
        Vector3 e1 = b - a;
        Vector3 e2 = c - a;
        Vector3 p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (det > -1e-12f && det < 1e-12f) return false;
        float inv = 1f / det;
        Vector3 s = o - a;
        float u = Vector3.Dot(s, p) * inv;
        if (u < 0f || u > 1f) return false;
        Vector3 q = Vector3.Cross(s, e1);
        float vv = Vector3.Dot(d, q) * inv;
        if (vv < 0f || u + vv > 1f) return false;
        t = Vector3.Dot(e2, q) * inv;
        return t >= 0f;
    }
}
