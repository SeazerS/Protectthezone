using UnityEngine;

// Duvar / zemin / esya isabetlerinde kalici kursun izi: yuzeye yapisik, rastgele donuk kucuk bir karo (beton / metal / ahsap
// dokusu, her birinde 4 varyant). Eskiden iz, isabet efektinin icindeki parcacik "Decal"iydi: 3-5 sn'de siliniyordu ve
// donusu yuzeye gore ayarli olmadigi icin cogu zaman gorunmuyordu. Simdi ~45 sn kalir, son 6 sn'de solar; en fazla Azami iz,
// dolunca en eskisi yeniden kullanilir. Hareketli (Rigidbody) esyada iz esyayla birlikte gider.
// Malzemeler Resources/Efektler/Malzeme/KursunIzi_*.mat (Oyun > Silah > Kursun izlerini kur).
public static class KursunIzi
{
    const int Azami = 140;
    const float Omur = 45f, Sonum = 6f;

    sealed class Iz
    {
        public Transform t;
        public MeshRenderer r;
        public float olum;
        public bool aktif;
    }

    static readonly Iz[] havuz = new Iz[Azami];
    static int sonraki;
    static Mesh mesh;
    static readonly Material[] malzemeler = new Material[3];   // beton, metal, ahsap
    static bool yuklendi, malzemeVar;
    static Transform kok;
    static MaterialPropertyBlock mpb;
    static readonly int AnaHarita = Shader.PropertyToID("_BaseMap_ST");
    static readonly int Renk = Shader.PropertyToID("_BaseColor");

    // boyut: karonun kenar uzunlugu (m); delik ~%12'si
    public static void Birak(RaycastHit hit, YuzeySesi.Tur tur, float boyut)
    {
        if (!Hazirla()) return;
        int m = tur == YuzeySesi.Tur.Metal ? 1 : (tur == YuzeySesi.Tur.Ahsap || tur == YuzeySesi.Tur.Karton || tur == YuzeySesi.Tur.Plastik) ? 2 : 0;
        if (malzemeler[m] == null) return;

        Iz iz = havuz[sonraki];
        sonraki = (sonraki + 1) % Azami;
        if (iz == null || iz.t == null)   // yok ya da yapistigi esya yok edilmisse yenisi
        {
            var go = new GameObject("KursunIzi");
            go.transform.SetParent(kok, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            iz = new Iz { t = go.transform, r = r };
            havuz[(sonraki + Azami - 1) % Azami] = iz;
        }

        Vector3 n = hit.normal;
        iz.t.SetParent(kok, true);
        // yuzeyin 1-2 cm onu (uzakta derinlik cakismasi olmasin diye mesafeyle biraz artar)
        iz.t.position = hit.point + n * (0.012f + hit.distance * 0.0004f);
        Vector3 ust = Mathf.Abs(n.y) > 0.95f ? Vector3.forward : Vector3.up;
        iz.t.rotation = Quaternion.AngleAxis(Random.Range(0f, 360f), n) * Quaternion.LookRotation(-n, ust);
        float s = boyut * Random.Range(0.85f, 1.15f);
        iz.t.localScale = new Vector3(s, s, 1f);

        // hareketli esyaya yapis (olcek duzgunse)
        Rigidbody rb = hit.rigidbody;
        if (rb != null && !rb.isKinematic)
        {
            Vector3 ls = hit.collider.transform.lossyScale;
            if (Mathf.Abs(ls.x - ls.y) < 0.05f && Mathf.Abs(ls.y - ls.z) < 0.05f) iz.t.SetParent(hit.collider.transform, true);
        }

        iz.r.sharedMaterial = malzemeler[m];
        mpb.SetVector(AnaHarita, new Vector4(0.5f, 0.5f, Random.value < 0.5f ? 0f : 0.5f, Random.value < 0.5f ? 0f : 0.5f));
        mpb.SetColor(Renk, Color.white);
        iz.r.SetPropertyBlock(mpb);
        iz.r.enabled = true;
        iz.olum = Time.time + Omur;
        iz.aktif = true;
    }

    static bool Hazirla()
    {
        if (kok == null)
        {
            if (yuklendi && !malzemeVar) return false;
            var go = new GameObject("KursunIzleri");
            kok = go.transform;
            go.AddComponent<Surucu>();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            if (mesh == null) mesh = KareMesh();
            for (int i = 0; i < Azami; i++) havuz[i] = null;
            sonraki = 0;
            if (!yuklendi)
            {
                malzemeler[0] = Resources.Load<Material>("Efektler/Malzeme/KursunIzi_Beton");
                malzemeler[1] = Resources.Load<Material>("Efektler/Malzeme/KursunIzi_Metal");
                malzemeler[2] = Resources.Load<Material>("Efektler/Malzeme/KursunIzi_Ahsap");
                yuklendi = true;
                malzemeVar = malzemeler[0] != null || malzemeler[1] != null || malzemeler[2] != null;
            }
            if (!malzemeVar) { Object.Destroy(go); kok = null; return false; }
        }
        return true;
    }

    // Unity'nin hazir Quad'i ile ayni: -z'ye bakar, 1x1, UV 0-1
    static Mesh KareMesh()
    {
        var m = new Mesh { name = "KursunIziKare" };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateBounds();
        return m;
    }

    // Son 6 sn'de solar, suresi dolunca kapanir.
    sealed class Surucu : MonoBehaviour
    {
        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < Azami; i++)
            {
                Iz iz = havuz[i];
                if (iz == null || !iz.aktif) continue;
                float kalan = iz.olum - t;
                if (iz.t == null) { iz.aktif = false; continue; }
                if (kalan <= 0f)
                {
                    iz.aktif = false;
                    iz.r.enabled = false;
                    iz.t.SetParent(kok, true);
                }
                else if (kalan < Sonum)
                {
                    iz.r.GetPropertyBlock(mpb);
                    mpb.SetColor(Renk, new Color(1f, 1f, 1f, kalan / Sonum));
                    iz.r.SetPropertyBlock(mpb);
                }
            }
        }
    }
}
