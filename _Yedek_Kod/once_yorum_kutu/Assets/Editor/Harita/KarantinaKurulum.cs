using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;

// Karantina Sokagi varlik kurulumu: Poly Haven dokularindan URP Lit malzemeleri olusturur ve FBX'lere baglar.
// Kaynak: Editor/kurulum.json (indirme/hazirlama betiginin ciktisi).
public static class KarantinaKurulum
{
    // Karantina Sokagi varliklari kullanicinin klasor duzenine dagitildi (30.10.2026); eski Assets/KarantinaSokagi/<altklasor> karsiliklari:
    public const string KurulumJson = "Assets/Editor/Harita/kurulum.json";                 // eski Editor/kurulum.json
    public const string ModelKlasor = "Assets/Prefab/Harita/Karantina";                    // eski Modeller (FBX + Uretilen mesh)
    public const string MatKlasor = "Assets/Material/Karantina";                           // eski Materyaller
    public const string DokuKlasor = "Assets/Material/Texture/Karantina";                  // eski Dokular
    public const string ZeminKlasor = DokuKlasor + "/Zemin";                               // eski Zemin
    public const string GokyuzuKlasor = DokuKlasor + "/Gokyuzu";                           // eski Gokyuzu
    public const string SesKlasor = "Assets/Audio/Karantina";                              // eski Ses
    public const string SahneKlasor = "Assets/Scenes/KarantinaSokagi";                     // sahnenin atmosfer / NavMesh varliklari
    public const string SahneYolu = "Assets/Scenes/KarantinaSokagi.unity";                 // eski KarantinaSokagi.unity

    [Serializable] public class MalzemeK { public string ad, @base, normal, mask, alpha, set; public float cutoff = 0.5f, metal, rough = 1f, alfaOran; public bool cift; public float[] baseFactor; }
    [Serializable] public class ModelK { public string ad, fbx, dokuKlasoru; public MalzemeK[] malzemeler; public int ucgen; }
    [Serializable] public class ZeminK { public string ad, @base, normal, mask, klasor; }
    [Serializable] public class HdriK { public string ad, yol; }
    [Serializable] public class KurulumK { public ModelK[] modeller; public ZeminK[] zemin; public HdriK[] hdri; }

    public static KurulumK Oku() => JsonUtility.FromJson<KurulumK>(File.ReadAllText(KurulumJson, Encoding.UTF8));

    static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

    [MenuItem("Oyun/Karantina Sokagi/1 - Malzemeleri kur")]
    public static void VarliklariKur()
    {
        AssetDatabase.Refresh();
        var k = Oku();
        Klasor(MatKlasor);
        foreach (var m in k.modeller)
        {
            Klasor(MatKlasor + "/" + m.ad);
            var olusan = new Dictionary<string, Material>();
            foreach (var mk in m.malzemeler)
            {
                if (olusan.ContainsKey(mk.ad)) continue;
                Color renk = mk.baseFactor != null && mk.baseFactor.Length >= 4
                    ? new Color(mk.baseFactor[0], mk.baseFactor[1], mk.baseFactor[2], mk.baseFactor[3]) : Color.white;
                // glTF'te yari saydam isaretli bitki / izgara gibi yuzeyler kesik alfayla daha dogru: siralama hatasi olmaz,
                // golge duser, saydam kisimlarda yansima parlamasi olmaz. Gercek camlar yari saydam kalir.
                string alfa = mk.alpha == "BLEND" && !mk.ad.ToLowerInvariant().Contains("glass") ? "MASK" : mk.alpha;
                olusan[mk.ad] = Malzeme(MatKlasor + "/" + m.ad + "/" + mk.ad + ".mat",
                    Yol(m.dokuKlasoru, mk.@base), Yol(m.dokuKlasoru, mk.normal), Yol(m.dokuKlasoru, mk.mask),
                    alfa, mk.cutoff, mk.cift, renk, mk.metal, mk.rough);
            }
            ModeleBagla(m, olusan);
        }
        Klasor(MatKlasor + "/Zemin");
        foreach (var z in k.zemin)
            Malzeme(MatKlasor + "/Zemin/" + z.ad + ".mat", Yol(z.klasor, z.@base), Yol(z.klasor, z.normal), Yol(z.klasor, z.mask),
                "OPAQUE", 0.5f, false, Color.white, 0f, 1f);
        AssetDatabase.SaveAssets();
    }

    static string Yol(string klasor, string dosya) => string.IsNullOrEmpty(dosya) ? null : klasor + "/" + dosya;

    public static void Klasor(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        Klasor(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }

    public static Material Malzeme(string yol, string baseYol, string normalYol, string maskYol, string alpha, float cutoff,
        bool cift, Color renk, float metal, float rough)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (mat == null) { mat = new Material(Lit); AssetDatabase.CreateAsset(mat, yol); }
        mat.shader = Lit;
        var tBase = baseYol != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseYol) : null;
        var tNor = normalYol != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalYol) : null;
        var tMask = maskYol != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(maskYol) : null;
        if (baseYol != null && tBase == null) Debug.LogWarning("[Karantina] doku yok: " + baseYol);
        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetTexture("_BaseMap", tBase);
        mat.SetColor("_BaseColor", renk);
        mat.SetTexture("_BumpMap", tNor);
        mat.SetFloat("_BumpScale", 1f);
        mat.SetTexture("_MetallicGlossMap", tMask);
        mat.SetTexture("_OcclusionMap", tMask);
        mat.SetFloat("_OcclusionStrength", 1f);
        mat.SetFloat("_Metallic", tMask != null ? 1f : metal);
        mat.SetFloat("_Smoothness", tMask != null ? 1f : 1f - rough);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);
        bool seffaf = alpha == "BLEND", kesik = alpha == "MASK";
        mat.SetFloat("_Surface", seffaf ? 1f : 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_BlendModePreserveSpecular", 1f);
        mat.SetFloat("_AlphaClip", kesik ? 1f : 0f);
        mat.SetFloat("_Cutoff", cutoff);
        mat.SetFloat("_Cull", cift ? 0f : 2f);
        mat.SetFloat("_ReceiveShadows", 1f);
        mat.enableInstancing = true;
        BaseShaderGUI.SetMaterialKeywords(mat, LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // FBX'in kendi malzeme adlari glTF adlariyla ayni olmali (ayni .blend'den); degilse en yakin adi dener.
    static void ModeleBagla(ModelK m, Dictionary<string, Material> olusan)
    {
        var mi = AssetImporter.GetAtPath(m.fbx) as ModelImporter;
        if (mi == null) { Debug.LogError("[Karantina] model yok: " + m.fbx); return; }
        // Bagli (remap) malzemeler FBX'in alt varliklari arasinda gorunmez; tekrar calistirmada adlari kaybetmemek icin
        // mevcut baglantilarin adlari + gomulu malzemelerin adlari birlikte alinir.
        var eskiler = mi.GetExternalObjectMap().Keys.Where(x => x.type == typeof(Material)).ToList();
        var fbxMats = AssetDatabase.LoadAllAssetsAtPath(m.fbx).OfType<Material>().Select(x => x.name)
            .Concat(eskiler.Select(x => x.name)).Distinct().ToList();
        foreach (var eski in eskiler) mi.RemoveRemap(eski);
        foreach (string ad in fbxMats)
        {
            Material hedef = null;
            if (!olusan.TryGetValue(ad, out hedef))
            {
                string sade = Sadelestir(ad);
                hedef = olusan.Where(kv => Sadelestir(kv.Key) == sade).Select(kv => kv.Value).FirstOrDefault()
                     ?? olusan.OrderByDescending(kv => OrtakOnek(Sadelestir(kv.Key), sade)).Select(kv => kv.Value).FirstOrDefault();
                Debug.LogWarning("[Karantina] " + m.ad + ": FBX malzemesi '" + ad + "' -> '" + (hedef != null ? hedef.name : "YOK") + "' (yakin ad)");
            }
            if (hedef != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), ad), hedef);
        }
        mi.SaveAndReimport();
    }

    static string Sadelestir(string s)
    {
        s = s.ToLowerInvariant();
        int nokta = s.LastIndexOf('.');
        if (nokta > 0 && s.Substring(nokta + 1).All(char.IsDigit)) s = s.Substring(0, nokta);
        return s;
    }

    static int OrtakOnek(string a, string b)
    {
        int i = 0;
        while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
        return i;
    }

    // ---- batchmode: kur + rapor --------------------------------------------------------
    public static void KurVeRaporBatch()
    {
        string cikti = Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            VarliklariKur();
            Rapor(Path.Combine(cikti, "modeller.txt"));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(2);
        }
    }

    public static string Arg(string ad)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == ad) return a[i + 1];
        return null;
    }

    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string V(Vector3 v) => string.Format(C, "({0:F3},{1:F3},{2:F3})", v.x, v.y, v.z);

    // Her modelin hiyerarsisi, eksenleri ve sinirlari: sahne kurulumunu gercek olculerle yapmak icin.
    public static void Rapor(string dosya)
    {
        var k = Oku();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sb = new StringBuilder();
        foreach (var m in k.modeller)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(m.fbx);
            if (pf == null) { sb.AppendLine("## " + m.ad + " YUKLENEMEDI"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds();
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var mi = (ModelImporter)AssetImporter.GetAtPath(m.fbx);
            sb.AppendLine(string.Format(C, "## {0} kok rot={1} olcek={2} dunyaSinir min={3} max={4} boyut={5} dosyaOlcegi={6}",
                m.ad, V(go.transform.localEulerAngles), V(go.transform.localScale), V(b.min), V(b.max), V(b.size), mi.fileScale));
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var mf = t.GetComponent<MeshFilter>();
                var r = t.GetComponent<Renderer>();
                string yol = AnimationUtility.CalculateTransformPath(t, go.transform);
                if (mf != null && mf.sharedMesh != null)
                {
                    var mb = mf.sharedMesh.bounds;
                    sb.AppendLine(string.Format(C, "  {0} | p={1} r={2} s={3} | meshMin={4} meshMax={5} | dunyaMin={6} dunyaMax={7} | ucgen={8} | mats={9}",
                        yol, V(t.localPosition), V(t.localEulerAngles), V(t.localScale), V(mb.min), V(mb.max), V(r.bounds.min), V(r.bounds.max),
                        Enumerable.Range(0, mf.sharedMesh.subMeshCount).Sum(i => (long)mf.sharedMesh.GetIndexCount(i)) / 3, string.Join(",", r.sharedMaterials.Select(x => x != null ? x.name : "null"))));
                }
                else
                    sb.AppendLine(string.Format(C, "  {0} | p={1} r={2} s={3} | (mesh yok)", yol, V(t.localPosition), V(t.localEulerAngles), V(t.localScale)));
            }
            UnityEngine.Object.DestroyImmediate(go);
        }
        File.WriteAllText(dosya, sb.ToString(), Encoding.UTF8);
    }
}
