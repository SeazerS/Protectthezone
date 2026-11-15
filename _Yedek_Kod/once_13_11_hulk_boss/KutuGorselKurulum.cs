using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// mermi / kit / bomba kutularının görünüşü: eski büyü halkaları ve dev bomba yerine kodla modellenmiş ikmal kutuları
// (cephane kutuları, ilk yardım çantası, el bombası sandığı) + renkli işaret dumanı, yerde halka, işaret ışığı (Oyun > Kutular > Kutu gorsellerini kur)
public static class KutuGorselKurulum
{
    const string Klasor = "Assets/Material/Kutu";
    const string MeshKlasor = "Assets/Material/Kutu/Mesh";
    static readonly (string yol, KutuGorseli.Tur tur)[] Kutular =
    {
        ("Assets/Prefab/Other/Mermiler 1.prefab", KutuGorseli.Tur.Mermi),
        ("Assets/Prefab/Other/medbox1.prefab", KutuGorseli.Tur.Saglik),
        ("Assets/Prefab/Other/SpawnGranate.prefab", KutuGorseli.Tur.Bomba),
    };
    // ekrandaki kutu rozetleriyle aynı (KutuIsaretleri)
    static readonly Color[] Renkler = { new Color(0.45f, 0.80f, 1f), new Color(0.40f, 0.92f, 0.50f), new Color(1f, 0.62f, 0.25f) };
    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); }

    [MenuItem("Oyun/Kutular/Kutu gorsellerini kur")]
    public static void Menu() { Debug.Log("[KutuGorsel] " + Kur()); }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-kutuGorselOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "kutu_gorsel.txt";
        try { File.WriteAllText(cikti, Kur(), new UTF8Encoding(false)); EditorApplication.Exit(0); }
        catch (Exception e) { File.WriteAllText(cikti, e + "\n\n" + log, new UTF8Encoding(false)); EditorApplication.Exit(2); }
    }

    // ---------------------------------------------------------------- malzemeler
    enum M { Metal, Bant, Pirinc, Koyu, Plastik, Beyaz, Ahsap, Sunger, Bomba, Sargi }
    static Material[] mal;
    static Material[] kapaklar;
    static Mesh bombaMesh, pimMesh;

    public static string Kur()
    {
        log.Clear();
        KlasorAc(Klasor);
        KlasorAc(MeshKlasor);
        var kir = Doku("Kutu_Kir", KirDokusu());
        var ahsap = Doku("Kutu_Ahsap", AhsapDokusu());
        mal = new Material[10];
        mal[(int)M.Metal] = Malzeme("Kutu_MetalYesil", new Color(0.30f, 0.33f, 0.22f), kir, 0.55f, 0.42f);
        mal[(int)M.Bant] = Malzeme("Kutu_SariBant", new Color(0.82f, 0.64f, 0.13f), kir, 0.25f, 0.35f);
        mal[(int)M.Pirinc] = Malzeme("Kutu_Pirinc", new Color(0.86f, 0.63f, 0.26f), null, 1f, 0.72f);
        mal[(int)M.Koyu] = Malzeme("Kutu_KoyuMetal", new Color(0.11f, 0.11f, 0.11f), kir, 0.8f, 0.5f);
        mal[(int)M.Plastik] = Malzeme("Kutu_KirmiziPlastik", new Color(0.66f, 0.08f, 0.06f), kir, 0f, 0.62f);
        mal[(int)M.Beyaz] = Malzeme("Kutu_Beyaz", new Color(0.93f, 0.93f, 0.9f), null, 0f, 0.45f, new Color(0.16f, 0.16f, 0.15f));
        mal[(int)M.Ahsap] = Malzeme("Kutu_Ahsap", Color.white, ahsap, 0f, 0.18f);
        mal[(int)M.Sunger] = Malzeme("Kutu_Sunger", new Color(0.09f, 0.09f, 0.08f), kir, 0f, 0.05f);
        mal[(int)M.Sargi] = Malzeme("Kutu_Sargi", new Color(0.78f, 0.76f, 0.7f), kir, 0f, 0.15f);
        kapaklar = new Material[3];
        string[] kapakAd = { "Kutu_Kapak_Mavi", "Kutu_Kapak_Yesil", "Kutu_Kapak_Turuncu" };
        for (int i = 0; i < 3; i++) kapaklar[i] = Malzeme(kapakAd[i], Renkler[i], null, 0.2f, 0.5f, Renkler[i] * 0.55f);

        var kollar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/BombaKollari.prefab");
        var eb = kollar != null ? kollar.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "ElBombasi") : null;
        var pm = kollar != null ? kollar.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "Pim") : null;
        bombaMesh = eb != null ? eb.sharedMesh : null;
        pimMesh = pm != null ? pm.sharedMesh : null;
        mal[(int)M.Bomba] = eb != null ? eb.GetComponent<MeshRenderer>().sharedMaterial : mal[(int)M.Metal];
        L($"bomba modeli: {(bombaMesh != null ? bombaMesh.name : "YOK")}");

        foreach (var (yol, tur) in Kutular) KutuKur(yol, tur);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static void KlasorAc(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/'), ad = Path.GetFileName(yol);
        KlasorAc(ust);
        AssetDatabase.CreateFolder(ust, ad);
    }

    static Material Malzeme(string ad, Color renk, Texture2D doku, float metal, float parlak, Color? isima = null)
    {
        string yol = Klasor + "/" + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", renk);
        m.SetTexture("_BaseMap", doku);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", parlak);
        if (isima.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", isima.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else m.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Doku(string ad, Texture2D t)
    {
        string yol = Klasor + "/" + ad + ".png";
        File.WriteAllBytes(yol, t.EncodeToPNG());
        AssetDatabase.ImportAsset(yol);
        var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = true;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.maxTextureSize = 256;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    // kir / çizik: metal ve plastiğe çarpan olarak
    static Texture2D KirDokusu()
    {
        const int N = 256;
        var r = new System.Random(1311);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float f = 0f, a = 0.5f, s = 4f;
                for (int o = 0; o < 4; o++) { f += a * Mathf.PerlinNoise(x / (float)N * s + 13.1f * o, y / (float)N * s + 7.7f * o); a *= 0.5f; s *= 2.2f; }
                float v = 0.78f + 0.22f * f;
                px[y * N + x] = new Color(v, v, v);
            }
        // ince açık çizikler + koyu lekeler
        for (int k = 0; k < 60; k++)
        {
            float x0 = r.Next(N), y0 = r.Next(N), aci = (float)r.NextDouble() * Mathf.PI, boy = 8 + r.Next(40);
            for (int i = 0; i < boy; i++)
            {
                int x = (int)(x0 + Mathf.Cos(aci) * i + N) % N, y = (int)(y0 + Mathf.Sin(aci) * i + N) % N;
                px[y * N + x] = Color.Lerp(px[y * N + x], Color.white, 0.45f);
            }
        }
        for (int k = 0; k < 25; k++)
        {
            int cx = r.Next(N), cy = r.Next(N), rad = 3 + r.Next(9);
            for (int dy = -rad; dy <= rad; dy++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / rad;
                    if (d > 1f) continue;
                    int i = ((cy + dy + N) % N) * N + (cx + dx + N) % N;
                    px[i] *= Mathf.Lerp(0.72f, 1f, d);
                }
        }
        var t = new Texture2D(N, N, TextureFormat.RGB24, true);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // dört tahta, damar, aralarında koyu derz
    static Texture2D AhsapDokusu()
    {
        const int N = 256;
        var r = new System.Random(7101);
        var ton = Enumerable.Range(0, 4).Select(_ => 0.8f + 0.2f * (float)r.NextDouble()).ToArray();
        var px = new Color[N * N];
        Color taban = new Color(0.58f, 0.42f, 0.26f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int tahta = y * 4 / N;
                float yerel = (y % (N / 4)) / (float)(N / 4);
                float damar = 0.08f * Mathf.Sin(x * 0.11f + Mathf.PerlinNoise(x * 0.02f, y * 0.09f + tahta * 3f) * 9f + tahta * 2f);
                float lif = 0.06f * (Mathf.PerlinNoise(x * 0.4f, y * 0.03f + tahta) - 0.5f);
                float v = ton[tahta] * (0.92f + damar + lif);
                if (yerel < 0.03f || yerel > 0.97f) v *= 0.45f;
                px[y * N + x] = taban * v;
            }
        var t = new Texture2D(N, N, TextureFormat.RGB24, true);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // ---------------------------------------------------------------- model
    sealed class Model
    {
        readonly Dictionary<int, List<CombineInstance>> parca = new Dictionary<int, List<CombineInstance>>();
        static Mesh kup, silindir;
        public List<Material> malzemeler = new List<Material>();

        void Ekle(Material m, Mesh mesh, Matrix4x4 mat)
        {
            int i = malzemeler.IndexOf(m);
            if (i < 0) { malzemeler.Add(m); i = malzemeler.Count - 1; parca[i] = new List<CombineInstance>(); }
            parca[i].Add(new CombineInstance { mesh = mesh, transform = mat });
        }

        // pahlı kutu: üç iç içe kutu kenarları yuvarlak gösterir
        public void Kutu(Material m, Vector3 merkez, Vector3 boy, Quaternion don, float pah = 0f)
        {
            if (kup == null) kup = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (pah <= 0f) { Ekle(m, kup, Matrix4x4.TRS(merkez, don, boy)); return; }
            float p2 = pah * 2f;
            Ekle(m, kup, Matrix4x4.TRS(merkez, don, new Vector3(boy.x, boy.y - p2, boy.z - p2)));
            Ekle(m, kup, Matrix4x4.TRS(merkez, don, new Vector3(boy.x - p2, boy.y, boy.z - p2)));
            Ekle(m, kup, Matrix4x4.TRS(merkez, don, new Vector3(boy.x - p2, boy.y - p2, boy.z)));
        }

        public void Silindir(Material m, Vector3 merkez, float r, float boy, Quaternion don)
        {
            if (silindir == null) silindir = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            Ekle(m, silindir, Matrix4x4.TRS(merkez, don, new Vector3(r * 2f, boy * 0.5f, r * 2f)));
        }

        public void Mesh(Material m, Mesh mesh, Matrix4x4 mat) => Ekle(m, mesh, mat);

        public Mesh Bitir(string ad)
        {
            var alt = new List<CombineInstance>();
            for (int i = 0; i < malzemeler.Count; i++)
            {
                var tek = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                tek.CombineMeshes(parca[i].ToArray(), true, true);
                alt.Add(new CombineInstance { mesh = tek, transform = Matrix4x4.identity });
            }
            var son = new Mesh { name = ad, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            son.CombineMeshes(alt.ToArray(), false, false);
            son.RecalculateBounds();
            son.RecalculateTangents();
            return son;
        }
    }

    static Material Mm(M m) => mal[(int)m];

    // M2A1 benzeri cephane kutusu: gövde, kapak, sarı bant, sap, mandal
    static void CephaneKutusu(Model md, Vector3 alt, float yaw)
    {
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float y, float z) => alt + q * new Vector3(x, y, z);
        md.Kutu(Mm(M.Metal), P(0f, 0.085f, 0f), new Vector3(0.28f, 0.17f, 0.15f), q, 0.006f);
        md.Kutu(Mm(M.Metal), P(0f, 0.185f, 0f), new Vector3(0.29f, 0.03f, 0.16f), q, 0.006f);
        md.Kutu(Mm(M.Bant), P(0f, 0.11f, 0f), new Vector3(0.282f, 0.022f, 0.152f), q);
        md.Kutu(Mm(M.Koyu), P(-0.05f, 0.212f, 0f), new Vector3(0.012f, 0.025f, 0.012f), q);
        md.Kutu(Mm(M.Koyu), P(0.05f, 0.212f, 0f), new Vector3(0.012f, 0.025f, 0.012f), q);
        md.Kutu(Mm(M.Koyu), P(0f, 0.226f, 0f), new Vector3(0.12f, 0.012f, 0.016f), q);
        md.Kutu(Mm(M.Koyu), P(0.148f, 0.15f, 0f), new Vector3(0.02f, 0.07f, 0.06f), q, 0.003f);
    }

    // işaret fişeği: koyu gövde + renkli kapak; döndürür kapağın tepesi
    static Vector3 Fisek(Model md, Vector3 alt, Material kapak)
    {
        md.Silindir(Mm(M.Koyu), alt + Vector3.up * 0.045f, 0.018f, 0.09f, Quaternion.identity);
        md.Silindir(kapak, alt + Vector3.up * 0.097f, 0.02f, 0.014f, Quaternion.identity);
        return alt + Vector3.up * 0.105f;
    }

    static Vector3 MermiModeli(Model md)
    {
        CephaneKutusu(md, new Vector3(0f, 0f, -0.085f), 0f);
        CephaneKutusu(md, new Vector3(0.01f, 0f, 0.088f), 4f);
        CephaneKutusu(md, new Vector3(0.0f, 0.2f, 0f), 86f);
        // yerde birkaç kovan
        var r = new System.Random(5);
        for (int i = 0; i < 4; i++)
        {
            var p = new Vector3(0.2f + 0.035f * i, 0.0055f, -0.12f + 0.05f * (float)r.NextDouble());
            md.Silindir(Mm(M.Pirinc), p, 0.0055f, 0.056f, Quaternion.Euler(0f, (float)r.NextDouble() * 180f, 90f));
        }
        return Fisek(md, new Vector3(0.07f, 0.40f, 0f), kapaklar[0]);
    }

    static Vector3 SaglikModeli(Model md)
    {
        var q = Quaternion.identity;
        md.Kutu(Mm(M.Plastik), new Vector3(0f, 0.056f, 0f), new Vector3(0.40f, 0.108f, 0.28f), q, 0.012f);
        md.Kutu(Mm(M.Koyu), new Vector3(0f, 0.082f, 0f), new Vector3(0.394f, 0.006f, 0.284f), q);
        md.Kutu(Mm(M.Beyaz), new Vector3(0f, 0.112f, 0f), new Vector3(0.15f, 0.005f, 0.045f), q);
        md.Kutu(Mm(M.Beyaz), new Vector3(0f, 0.112f, 0f), new Vector3(0.045f, 0.005f, 0.15f), q);
        // sap ve mandallar
        md.Kutu(Mm(M.Koyu), new Vector3(0f, 0.07f, 0.158f), new Vector3(0.12f, 0.016f, 0.016f), q);
        md.Kutu(Mm(M.Koyu), new Vector3(-0.055f, 0.07f, 0.148f), new Vector3(0.016f, 0.016f, 0.02f), q);
        md.Kutu(Mm(M.Koyu), new Vector3(0.055f, 0.07f, 0.148f), new Vector3(0.016f, 0.016f, 0.02f), q);
        md.Kutu(Mm(M.Koyu), new Vector3(-0.12f, 0.08f, -0.143f), new Vector3(0.03f, 0.03f, 0.01f), q);
        md.Kutu(Mm(M.Koyu), new Vector3(0.12f, 0.08f, -0.143f), new Vector3(0.03f, 0.03f, 0.01f), q);
        // yanında sargı bezi
        md.Silindir(Mm(M.Sargi), new Vector3(0.24f, 0.022f, -0.07f), 0.022f, 0.065f, Quaternion.Euler(0f, 25f, 90f));
        return Fisek(md, new Vector3(-0.26f, 0f, 0.1f), kapaklar[1]);
    }

    static Vector3 BombaModeli(Model md)
    {
        var q = Quaternion.identity;
        // açık, sığ ahşap sandık: bombalar dışarıdan görünsün
        md.Kutu(Mm(M.Ahsap), new Vector3(0f, 0.01f, 0f), new Vector3(0.44f, 0.02f, 0.28f), q);
        md.Kutu(Mm(M.Ahsap), new Vector3(0f, 0.085f, 0.13f), new Vector3(0.44f, 0.13f, 0.02f), q);
        md.Kutu(Mm(M.Ahsap), new Vector3(0f, 0.085f, -0.13f), new Vector3(0.44f, 0.13f, 0.02f), q);
        md.Kutu(Mm(M.Ahsap), new Vector3(0.21f, 0.085f, 0f), new Vector3(0.02f, 0.13f, 0.24f), q);
        md.Kutu(Mm(M.Ahsap), new Vector3(-0.21f, 0.085f, 0f), new Vector3(0.02f, 0.13f, 0.24f), q);
        foreach (var x in new[] { -0.215f, 0.215f })
            foreach (var z in new[] { -0.135f, 0.135f })
                md.Kutu(Mm(M.Koyu), new Vector3(x, 0.077f, z), new Vector3(0.03f, 0.155f, 0.03f), q);
        md.Kutu(Mm(M.Bant), new Vector3(0f, 0.11f, -0.1405f), new Vector3(0.28f, 0.028f, 0.002f), q);
        // kapak arkaya dayalı
        md.Kutu(Mm(M.Ahsap), new Vector3(0f, 0.13f, 0.19f), new Vector3(0.46f, 0.02f, 0.3f), Quaternion.Euler(-72f, 0f, 0f));
        // süngerde bombalar
        md.Kutu(Mm(M.Sunger), new Vector3(0f, 0.055f, 0f), new Vector3(0.40f, 0.07f, 0.24f), q);
        if (bombaMesh != null)
        {
            Bounds bb = bombaMesh.bounds;
            float s = 0.105f / Mathf.Max(1e-5f, bb.size.z);
            var r = new System.Random(3);
            int k = 0;
            foreach (var x in new[] { -0.1f, 0.1f })
                foreach (var z in new[] { -0.055f, 0.055f })
                {
                    // bir yuva boş: biri alınmış gibi
                    if (k++ == 3) continue;
                    var don = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                    Vector3 alt = new Vector3(x, 0.085f, z);
                    var mat = Matrix4x4.TRS(alt, don, Vector3.one * s) * Matrix4x4.Translate(new Vector3(-bb.center.x, -bb.center.y, -bb.min.z));
                    md.Mesh(Mm(M.Bomba), bombaMesh, mat);
                    if (pimMesh != null) md.Mesh(Mm(M.Bomba), pimMesh, mat);
                }
        }
        return Fisek(md, new Vector3(0.29f, 0f, -0.1f), kapaklar[2]);
    }

    // ---------------------------------------------------------------- prefab
    static void KutuKur(string yol, KutuGorseli.Tur tur)
    {
        var kok = PrefabUtility.LoadPrefabContents(yol);
        try
        {
            // kutuyu alan nesne (toplanınca kapanan): mermide MermiKutusu, diğerlerinde kök
            Transform sahip = tur == KutuGorseli.Tur.Mermi ? kok.GetComponentInChildren<MermiKutusu>(true).transform : kok.transform;
            var eski = sahip.Find("KutuGorsel");
            if (eski != null) Object.DestroyImmediate(eski.gameObject);

            // eski görünüş: model, büyü halkası, büyük ışık
            foreach (var r in sahip.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            foreach (Transform c in sahip.GetComponentsInChildren<Transform>(true))
            {
                if (c.name.StartsWith("magic_ring")) c.gameObject.SetActive(false);
                if (c.GetComponent<Light>() != null) c.gameObject.SetActive(false);
            }

            var g = new GameObject("KutuGorsel").transform;
            g.SetParent(sahip, false);
            Vector3 ls = sahip.lossyScale;
            g.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            g.localPosition = Vector3.zero;
            // kökün kendi dönüşü sahnede değişiyor (bomba prefabı yan yatıktı): KutuGorseli çalışırken dikleştiriyor
            g.localRotation = Quaternion.identity;

            var md = new Model();
            Vector3 kapak = tur == KutuGorseli.Tur.Mermi ? MermiModeli(md) : tur == KutuGorseli.Tur.Saglik ? SaglikModeli(md) : BombaModeli(md);
            string meshYol = $"{MeshKlasor}/Kutu_{tur}.asset";
            var mesh = md.Bitir("Kutu_" + tur);
            var var = AssetDatabase.LoadAssetAtPath<Mesh>(meshYol);
            if (var != null) { EditorUtility.CopySerialized(mesh, var); mesh = var; } else AssetDatabase.CreateAsset(mesh, meshYol);

            var model = new GameObject("Model").transform;
            model.SetParent(g, false);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = model.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = md.malzemeler.ToArray();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            Color renk = Renkler[(int)tur];
            Duman(model, kapak, renk);
            Halka(g, renk);
            Zerre(g, renk);
            var toz = Toz(g);
            var isik = new GameObject("IsaretIsigi").AddComponent<Light>();
            isik.transform.SetParent(g, false);
            isik.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            isik.type = LightType.Point;
            isik.color = renk;
            isik.range = 3.2f;
            isik.intensity = 0f;
            isik.shadows = LightShadows.None;

            var kg = g.gameObject.AddComponent<KutuGorseli>();
            kg.tur = tur;
            kg.renk = renk;
            kg.model = model;
            kg.isik = isik;
            kg.toz = toz;
            kg.isikGucu = tur == KutuGorseli.Tur.Saglik ? 1.2f : 1.4f;

            // alma tetikleyicisi yeni modeli kaplasın
            Bounds b = mesh.bounds;
            L($"{tur}: {Path.GetFileName(yol)} sahip {sahip.name} olcek {ls.ToString("F2")}, model {b.size.ToString("F2")}, {md.malzemeler.Count} malzeme, {mesh.vertexCount} kose");
            PrefabUtility.SaveAsPrefabAsset(kok, yol);
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); }
    }

    // ---------------------------------------------------------------- efektler
    static Material Efekt(string ad) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Efektler/Malzeme/" + ad + ".mat");

    static ParticleSystem Ps(Transform ust, string ad, Vector3 yer, Material m, ParticleSystemRenderMode mod)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ust, false);
        go.transform.localPosition = yer;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = mod;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        var ana = ps.main;
        ana.cullingMode = ParticleSystemCullingMode.Pause;
        return ps;
    }

    static Gradient Solma(float acilis, float tepe, float kapanis)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(tepe, acilis), new GradientAlphaKey(tepe * 0.6f, kapanis), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    // fişekten yükselen renkli işaret dumanı
    static void Duman(Transform model, Vector3 kapak, Color renk)
    {
        var ps = Ps(model, "IsaretDumani", kapak, Efekt("namlu_duman_Saydam"), ParticleSystemRenderMode.Billboard);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 5f;
        ana.prewarm = false;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.6f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        // gecede seçilsin: duman ışıksız, rengi doğrudan parlaklığı
        Color d = Color.Lerp(renk, new Color(0.75f, 0.77f, 0.8f), 0.25f);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(d.r, d.g, d.b, 0.55f), new Color(d.r * 0.85f, d.g * 0.85f, d.b * 0.85f, 0.42f));
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 70;
        var em = ps.emission;
        em.rateOverTime = 9f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = 0.015f;
        var bo = ps.sizeOverLifetime;
        bo.enabled = true;
        bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.4f, 2.6f), new Keyframe(1f, 4.8f)));
        var rk = ps.colorOverLifetime;
        rk.enabled = true;
        rk.color = Solma(0.08f, 1f, 0.55f);
        var dn = ps.rotationOverLifetime;
        dn.enabled = true;
        dn.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        var gr = ps.noise;
        gr.enabled = true;
        gr.strength = 0.22f;
        gr.frequency = 0.45f;
        gr.scrollSpeed = 0.25f;
        var hz = ps.velocityOverLifetime;
        hz.enabled = true;
        hz.space = ParticleSystemSimulationSpace.World;
        hz.x = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        hz.y = new ParticleSystem.MinMaxCurve(0f, 0.05f);
        hz.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
    }

    // yerde yayılan halka: radar gibi
    static void Halka(Transform g, Color renk)
    {
        var ps = Ps(g, "YerHalkasi", new Vector3(0f, 0.03f, 0f), Efekt("namlu_halka_Ek"), ParticleSystemRenderMode.HorizontalBillboard);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 2f;
        ana.startLifetime = 1.7f;
        ana.startSpeed = 0f;
        ana.startSize = 1f;
        ana.startColor = new Color(renk.r, renk.g, renk.b, 0.75f);
        ana.simulationSpace = ParticleSystemSimulationSpace.Local;
        ana.maxParticles = 4;
        var em = ps.emission;
        em.rateOverTime = 0.55f;
        var sh = ps.shape;
        sh.enabled = false;
        var bo = ps.sizeOverLifetime;
        bo.enabled = true;
        bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f, 0f, 3.5f), new Keyframe(1f, 2.1f, 0.4f, 0f)));
        var rk = ps.colorOverLifetime;
        rk.enabled = true;
        rk.color = Solma(0.12f, 1f, 0.5f);
    }

    // süzülen küçük zerreler
    static void Zerre(Transform g, Color renk)
    {
        var ps = Ps(g, "Zerreler", new Vector3(0f, 0.05f, 0f), Efekt("NamluYildiz_Ek"), ParticleSystemRenderMode.Billboard);
        var ana = ps.main;
        ana.loop = true;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        ana.startColor = Color.Lerp(renk, Color.white, 0.35f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 20;
        var em = ps.emission;
        em.rateOverTime = 3.5f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.3f;
        var rk = ps.colorOverLifetime;
        rk.enabled = true;
        rk.color = Solma(0.2f, 1f, 0.6f);
        var gr = ps.noise;
        gr.enabled = true;
        gr.strength = 0.12f;
        gr.frequency = 0.8f;
    }

    // inişte kalkan toz (KutuGorseli oynatır)
    static ParticleSystem Toz(Transform g)
    {
        var ps = Ps(g, "InisTozu", new Vector3(0f, 0.04f, 0f), Efekt("DustPuffParticle_D"), ParticleSystemRenderMode.Billboard);
        var ana = ps.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.duration = 1f;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        ana.startColor = new Color(0.42f, 0.4f, 0.37f, 0.5f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.gravityModifier = -0.05f;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.25f;
        sh.radiusThickness = 0f;
        var bo = ps.sizeOverLifetime;
        bo.enabled = true;
        bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1.8f)));
        var rk = ps.colorOverLifetime;
        rk.enabled = true;
        rk.color = Solma(0.05f, 1f, 0.4f);
        return ps;
    }
}
