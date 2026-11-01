using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): SampleScene ile KarantinaSokagi'ndaki nesneleri kaynak paketine / turune gore sayar
// (gorunen renderer, ucgen, benzersiz mesh / malzeme / doku, isik, parcacik, ses kaynagi, oyun noktalari).
public static class KarantinaSahneKarsilastir
{
    class Grup
    {
        public int renderer, ucgen;
        public readonly HashSet<Mesh> mesh = new HashSet<Mesh>();
        public readonly HashSet<GameObject> kok = new HashSet<GameObject>();
    }

    public static void Run()
    {
        string cikti = KarantinaKurulum.Arg("-kkOut") ?? "Karsilastir";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            foreach (var yol in new[] { "Assets/Scenes/SampleScene.unity", KarantinaSahne.SahneYolu })
                Rapor(EditorSceneManager.OpenScene(yol, OpenSceneMode.Single), sb);
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(Path.Combine(cikti, "karsilastir.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static string Kategori(Mesh m)
    {
        if (m == null) return "(mesh yok)";
        string yol = AssetDatabase.GetAssetPath(m);
        if (string.IsNullOrEmpty(yol)) return "sahnede uretilmis mesh";
        if (yol.StartsWith("Library/") || yol.StartsWith("Resources/")) return "Unity hazir sekil (" + m.name + ")";
        var p = yol.Split('/');
        if (yol.StartsWith("Assets/POLYGON city pack/Meshes,textures/") && p.Length > 3) return "POLYGON / " + p[3];
        if (yol.StartsWith("Assets/POLYGON city pack/")) return "POLYGON / " + (p.Length > 2 ? p[2] : "?");
        if (yol.StartsWith("Assets/KarantinaSokagi/Modeller/Uretilen/"))
        {
            string ad = Path.GetFileNameWithoutExtension(yol);
            int i = ad.IndexOf('_');
            return "Uretilen / " + (i > 0 ? ad.Substring(0, i) : ad);
        }
        if (yol.StartsWith("Assets/KarantinaSokagi/Modeller/") && p.Length > 3) return "PolyHaven / " + p[3];
        if (yol.StartsWith("Assets/KarantinaSokagi/")) return "Karantina / " + Path.GetFileNameWithoutExtension(yol);
        return p.Length > 2 ? p[1] + " / " + p[2] : yol;
    }

    static int Ucgen(Mesh m)
    {
        if (m == null) return 0;
        long n = 0;
        for (int i = 0; i < m.subMeshCount; i++)
            if (m.GetTopology(i) == MeshTopology.Triangles) n += m.GetIndexCount(i) / 3;
        return (int)n;
    }

    static void Rapor(Scene sahne, StringBuilder sb)
    {
        var hepsi = sahne.GetRootGameObjects().SelectMany(k => k.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
        sb.AppendLine("################ " + sahne.path);
        sb.AppendLine($"GameObject: {hepsi.Count} (aktif {hepsi.Count(g => g.activeInHierarchy)})");

        var gruplar = new Dictionary<string, Grup>();
        var malzemeler = new HashSet<Material>();
        int pasifRenderer = 0, toplamUcgen = 0;
        foreach (var r in hepsi.SelectMany(g => g.GetComponents<Renderer>()))
        {
            Mesh m = null;
            if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); m = mf != null ? mf.sharedMesh : null; }
            else if (r is SkinnedMeshRenderer smr) m = smr.sharedMesh;
            else continue;
            if (!r.enabled || !r.gameObject.activeInHierarchy) { pasifRenderer++; continue; }
            string k = Kategori(m);
            if (!gruplar.TryGetValue(k, out var g)) gruplar[k] = g = new Grup();
            int u = Ucgen(m);
            g.renderer++; g.ucgen += u; toplamUcgen += u;
            if (m != null) g.mesh.Add(m);
            var kok = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);
            g.kok.Add(kok != null ? kok : r.gameObject);
            foreach (var mat in r.sharedMaterials) if (mat != null) malzemeler.Add(mat);
        }
        sb.AppendLine($"Gorunen renderer: {gruplar.Values.Sum(g => g.renderer)} (kapali/pasif {pasifRenderer}), toplam ucgen {toplamUcgen:N0}, benzersiz mesh {gruplar.Values.SelectMany(g => g.mesh).Distinct().Count()}");
        sb.AppendLine("Kaynak / tur                                   renderer  yerlestirilen  benzersiz-mesh      ucgen   ucgen/mesh(ort)");
        foreach (var kv in gruplar.OrderByDescending(kv => kv.Value.ucgen))
        {
            var g = kv.Value;
            double ort = g.mesh.Count > 0 ? g.mesh.Average(m => (double)Ucgen(m)) : 0;
            sb.AppendLine($"  {kv.Key,-44} {g.renderer,7} {g.kok.Count,13} {g.mesh.Count,14} {g.ucgen,11:N0} {ort,12:N0}");
        }

        // malzeme ve dokular
        var dokular = new HashSet<Texture>();
        int dokulu = 0, normalli = 0, maskeli = 0;
        var golgelendirici = new Dictionary<string, int>();
        foreach (var mat in malzemeler)
        {
            string sh = mat.shader != null ? mat.shader.name : "-";
            golgelendirici[sh] = golgelendirici.TryGetValue(sh, out var c) ? c + 1 : 1;
            bool taban = false;
            foreach (var ad in mat.GetTexturePropertyNames())
            {
                var t = mat.GetTexture(ad);
                if (t == null) continue;
                dokular.Add(t);
                if (ad == "_BaseMap" || ad == "_MainTex") taban = true;
            }
            if (taban) dokulu++;
            if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null) normalli++;
            if ((mat.HasProperty("_MetallicGlossMap") && mat.GetTexture("_MetallicGlossMap") != null) ||
                (mat.HasProperty("_MaskMap") && mat.GetTexture("_MaskMap") != null)) maskeli++;
        }
        sb.AppendLine($"Malzeme: {malzemeler.Count} (dokulu {dokulu}, duz renk {malzemeler.Count - dokulu}, normal haritali {normalli}, maske/metal haritali {maskeli})");
        sb.AppendLine("  golgelendiriciler: " + string.Join(", ", golgelendirici.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " x" + kv.Value)));
        var boy = dokular.Select(t => Mathf.Max(t.width, t.height)).ToList();
        sb.AppendLine($"Doku: {dokular.Count}; en buyuk kenar dagilimi: <=256: {boy.Count(b => b <= 256)}, 512: {boy.Count(b => b > 256 && b <= 512)}, 1K: {boy.Count(b => b > 512 && b <= 1024)}, 2K: {boy.Count(b => b > 1024 && b <= 2048)}, 4K+: {boy.Count(b => b > 2048)}; toplam {dokular.Sum(t => (long)t.width * t.height) / 1e6:F1} megapiksel");

        // isik, efekt, ses, carpistirici
        var isiklar = hepsi.Where(g => g.activeInHierarchy).SelectMany(g => g.GetComponents<Light>()).Where(l => l.enabled).ToList();
        sb.AppendLine("Isik: " + string.Join(", ", isiklar.GroupBy(l => l.type).Select(gr => $"{gr.Key} {gr.Count()} (golgeli {gr.Count(l => l.shadows != LightShadows.None)})")));
        sb.AppendLine($"Parcacik sistemi (aktif): {hepsi.Count(g => g.activeInHierarchy && g.GetComponent<ParticleSystem>() != null)}, ses kaynagi: {hepsi.Sum(g => g.GetComponents<AudioSource>().Length)}, " +
                      $"carpistirici: {hepsi.Sum(g => g.GetComponents<Collider>().Length)}, Rigidbody: {hepsi.Count(g => g.GetComponent<Rigidbody>() != null)}, LODGroup: {hepsi.Count(g => g.GetComponent<LODGroup>() != null)}");

        // oyun nesneleri
        var adlar = new[] { "EnemySpawnPoint", "EnemyAttackPoint", "MermiYerleri", "HealBoxPoint", "GranatePoint" };
        foreach (var ad in adlar)
            foreach (var g in hepsi.Where(g => g.name == ad && g.transform.childCount > 0))
                sb.AppendLine($"  {ad}: {g.transform.childCount} nokta");
        var dusman = hepsi.Where(g => g.GetComponent("Dusman") != null).ToList();
        sb.AppendLine($"Sahnede duran zombi (Dusman): {dusman.Count} (aktif {dusman.Count(g => g.activeInHierarchy)})");
        var ozel = new[] { "DevrilenObje", "SokakLambasi", "AtesIsigi", "OrtamSesleri", "SavunmaNoktasi", "DogmaNoktasi", "YuzeySesi", "GeceGunduzSistemi", "ElFeneri", "OyuncuAdimSesi" };
        sb.AppendLine("Ozel bilesenler: " + string.Join(", ", ozel.Select(o => o + " " + hepsi.Count(g => g.GetComponent(o) != null))));

        // hiyerarsi ozeti (kok nesneler ve alt sayilari)
        sb.AppendLine("Kok nesneler (alt nesne sayisiyla):");
        foreach (var k in sahne.GetRootGameObjects())
        {
            int alt = k.GetComponentsInChildren<Transform>(true).Length - 1;
            sb.AppendLine($"  {k.name} ({alt}){(k.activeSelf ? "" : " [pasif]")}");
            if (alt > 150)
                foreach (Transform c in k.transform)
                    sb.AppendLine($"     - {c.name} ({c.GetComponentsInChildren<Transform>(true).Length - 1}){(c.gameObject.activeSelf ? "" : " [pasif]")}");
        }
        sb.AppendLine();
    }
}
