using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Şehir haritasında ev / araba çarpıştırıcıları (Oyun > Sehir Haritasi > Carpistiricilari duzelt)
public static partial class SehirCarpistirici
{
    public const string SehirSahnesi = "Assets/Scenes/SampleScene.unity";
    const string CarpMeshKlasor = "Assets/Scenes/SampleScene/Mesh/Carpistirici";

    public class Hedef
    {
        public GameObject kok;
        public string tur;     // ev / arac
        public string kaynak;  // nereden geldiği
        public string neden;   // neden ev / araba sayıldı
    }

    static readonly Regex AracAdi = new Regex(@"(?<![a-z])(car|bus|taxi|police|truck|vehicle|araba)(?![a-z])");
    static readonly Regex EvAdi = new Regex(@"(?<![a-z])(house|building|shop|supermaket|supermarket|gas_station|home|apartment)(?![a-z])");
    static readonly Regex LodAdi = new Regex(@"^(.*?)[_ ]?lod[_ ]?(\d+)$", RegexOptions.IgnoreCase);

    public static string Yol(Transform t)
    {
        string s = t.name;
        for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    static string MeshYolu(GameObject g)
    {
        var mf = g.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
    }

    public static List<Hedef> Hedefler(Scene sahne, List<string> elenenler = null)
    {
        var liste = new List<Hedef>();
        var alinan = new HashSet<GameObject>();
        var hepsi = sahne.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(false)).Select(t => t.gameObject).ToList();
        bool Altinda(GameObject g) => alinan.Any(a => g.transform.IsChildOf(a.transform));
        void Ekle(GameObject g, string tur, string kaynak, string neden)
        {
            if (Altinda(g) || g.GetComponentsInChildren<MeshRenderer>(false).Length == 0) return;
            alinan.Add(g);
            liste.Add(new Hedef { kok = g, tur = tur, kaynak = kaynak, neden = neden });
        }

        // paket prefab örnekleri
        foreach (var g in hepsi)
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(g)) continue;
            string yol = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g) ?? "";
            string ad = g.name.ToLowerInvariant();
            if (yol.Contains("/Houses_Pack/")) Ekle(g, "ev", "Houses_Pack", "prefab kaynagi " + yol);
            else if (yol.Contains("/Simple Vehicle Pack/")) Ekle(g, "arac", "Simple Vehicle Pack", "prefab kaynagi " + yol);
            else if (yol.Contains("/POLYGON city pack/") && EvAdi.IsMatch(ad)) Ekle(g, "ev", "POLYGON city pack", "prefab kaynagi " + yol);
        }
        // haritayı kuran betiğin binaları: "Binalar" grubunun çocukları
        foreach (var g in hepsi)
        {
            var p = g.transform.parent;
            if (p == null || p.name != "Binalar") continue;
            Ekle(g, "ev", g.name.StartsWith("Blok_") ? "uretilen blok (Kutu)" : "uretilen cephe binasi (BinaKur)", "Binalar grubunun cocugu");
        }
        // Poly Haven örtülü araba (Esya)
        foreach (var g in hepsi)
            if (g.name == "covered_car" && g.GetComponentsInChildren<MeshFilter>().Any(m => m.sharedMesh != null && m.sharedMesh.name.Contains("covered_car")))
                Ekle(g, "arac", "Poly Haven covered_car (Esya)", "ad covered_car + mesh covered_car*");
        // prefab olmayan paket binaları (benzinlik vb.)
        foreach (var g in hepsi)
        {
            string my = MeshYolu(g);
            if (my.Contains("/Houses_Pack/")) Ekle(g, "ev", "Houses_Pack", "mesh " + my);
            else if (my.Contains("/POLYGON city pack/") && EvAdi.IsMatch(g.name.ToLowerInvariant())) Ekle(g, "ev", "POLYGON city pack", "mesh " + my);
            else if (my.Contains("/Simple Vehicle Pack/")) Ekle(g.transform.parent != null ? g.transform.parent.gameObject : g, "arac", "Simple Vehicle Pack", "mesh " + my);
        }
        // adı ev / araba gibi olup sayılmayanlar (rapor için)
        if (elenenler != null)
            foreach (var g in hepsi)
            {
                if (Altinda(g) || g.GetComponentsInChildren<MeshRenderer>(false).Length == 0) continue;
                string ad = g.name.ToLowerInvariant();
                if (!AracAdi.IsMatch(ad) && !EvAdi.IsMatch(ad)) continue;
                if (g.transform.parent != null && (AracAdi.IsMatch(g.transform.parent.name.ToLowerInvariant()) || EvAdi.IsMatch(g.transform.parent.name.ToLowerInvariant()))) continue;
                elenenler.Add(Yol(g.transform) + "  [" + MeshYolu(g) + "]");
            }
        return liste;
    }

    // görünen geometri: açık MeshRenderer'lar, LOD grubunda sadece LOD0
    public static List<MeshRenderer> Gorseller(GameObject kok)
    {
        var lodDisi = new HashSet<Renderer>();
        foreach (var lg in kok.GetComponentsInChildren<LODGroup>(false).Concat(kok.GetComponentsInParent<LODGroup>(false)))
        {
            var lods = lg.GetLODs();
            var ilk = lods.Length > 0 ? new HashSet<Renderer>(lods[0].renderers.Where(r => r != null)) : new HashSet<Renderer>();
            for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r != null && !ilk.Contains(r)) lodDisi.Add(r);
        }
        return kok.GetComponentsInChildren<MeshRenderer>(false)
            .Where(r => r.enabled && !lodDisi.Contains(r) && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
            .Where(r => { var mf = r.GetComponent<MeshFilter>(); return mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0; })
            .ToList();
    }

    // FBX'teki "_lod_0/_lod_1/_lod_2" kardeşleri LOD grubu olmadan aynı anda çiziliyor (yer yer 40 cm taşıyorlar)
    public static bool LodKardesi(Transform t) => LodAdi.IsMatch(t.name);

    public static bool Etkin(Collider c) => c != null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger;

    // --- düzeltme ---

    [MenuItem("Oyun/Sehir Haritasi/Carpistiricilari duzelt")]
    public static void DuzeltMenu()
    {
        if (!EditorUtility.DisplayDialog("Sehir carpistiricilari",
            "SampleScene'deki Houses_Pack evleri, Simple Vehicle Pack araclari ve ortulu arabalar (covered_car) gorunen mesh'lerine gore carpistirici alacak, eski kutular silinecek.\n" +
            "Diger binalar, sinir duvarlari, cephe yuzey kolaylari, NavMesh dokunulmaz. 'Sehir Haritasi > Duzenle' calistirilirsa bunu yeniden calistir.", "Duzelt", "Vazgec")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var sahne = EditorSceneManager.OpenScene(SehirSahnesi, OpenSceneMode.Single);
        var degisen = Duzelt(sahne);
        if (degisen.Count > 0) { EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne); AssetDatabase.SaveAssets(); }
        Debug.Log("[SehirCarpistirici] " + (degisen.Count == 0 ? "degisiklik yok (zaten duzgun)" : string.Join("\n", degisen)));
    }

    // -executeMethod SehirCarpistirici.DuzeltBatch [-scOut <degisenler.txt>]
    public static void DuzeltBatch()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-scOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "degisenler.txt";
        try
        {
            var sahne = EditorSceneManager.OpenScene(SehirSahnesi, OpenSceneMode.Single);
            var degisen = Duzelt(sahne);
            if (degisen.Count > 0) { EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne); AssetDatabase.SaveAssets(); }
            File.WriteAllText(cikti, (degisen.Count == 0 ? "degisiklik yok\n" : string.Join("\n", degisen) + "\n"), System.Text.Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e) { File.WriteAllText(cikti, "HATA " + e); EditorApplication.Exit(2); }
    }

    // ev: görünen her mesh'iyle içbükey MeshCollider; araç: boyuna dilimlenmiş dışbükey parçalar; eski elle konmuş kutular gider
    public static List<string> Duzelt(Scene sahne)
    {
        var log = new List<string>();
        var kullanilan = new HashSet<string>();
        var modelDilim = new Dictionary<string, List<Mesh>>();
        foreach (var h in Hedefler(sahne))
        {
            bool ev = h.kaynak == "Houses_Pack", arac = h.kaynak == "Simple Vehicle Pack" || h.kaynak.StartsWith("Poly Haven covered_car");
            if (!ev && !arac) continue;
            var istenen = new HashSet<Collider>();
            var satir = new List<string>();
            var rs = Gorseller(h.kok);
            if (ev)
            {
                foreach (var r in rs)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var go = r.gameObject;
                    if (Kesik(go.transform))
                    {
                        // okunamaz mesh kesik dönüşümde oyunda pişmez: o parçaya kendi sınır kutusu
                        var bc = go.GetComponents<BoxCollider>().FirstOrDefault(b => !b.isTrigger) ?? Undo.AddComponent<BoxCollider>(go);
                        if (KutuAyarla(bc, mesh.bounds.center, mesh.bounds.size)) satir.Add($"  ~ BoxCollider (kesik donusum, mesh siniri) {Yol(go.transform)} merkez {V(mesh.bounds.center)} boyut {V(mesh.bounds.size)}");
                        istenen.Add(bc);
                        continue;
                    }
                    var mc = go.GetComponents<MeshCollider>().FirstOrDefault(m => m.sharedMesh == mesh);
                    bool yeni = mc == null;
                    if (yeni) mc = Undo.AddComponent<MeshCollider>(go);
                    if (MeshAyarla(mc, mesh, false) || yeni) satir.Add($"  + MeshCollider (ic bukey) {Yol(go.transform)} mesh {mesh.name} ({mesh.triangles.Length / 3} ucgen)");
                    istenen.Add(mc);
                }
            }
            else
            {
                string pyol = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(h.kok);
                string model = string.IsNullOrEmpty(pyol) ? Regex.Replace(h.kok.name, @"[^A-Za-z0-9]+", "_").Trim('_') : Path.GetFileNameWithoutExtension(pyol);
                // tekerlek gibi küçük parçalar kendi dışbükey zarfını alır; dilimlere girerse gövde altını tekerlekler arası doldurur
                float toplam = rs.Sum(r => Hacim(r.bounds));
                var parcalar = rs.Where(r => Hacim(r.bounds) < 0.15f * toplam && !Kesik(r.transform) && r.transform.localToWorldMatrix.determinant > 0f).ToList();
                if (parcalar.Count == rs.Count) parcalar.Clear();
                foreach (var r in parcalar)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var mc = r.GetComponents<MeshCollider>().FirstOrDefault(m => m.sharedMesh == mesh);
                    bool yeni = mc == null;
                    if (yeni) mc = Undo.AddComponent<MeshCollider>(r.gameObject);
                    if (MeshAyarla(mc, mesh, true) || yeni) satir.Add($"  + MeshCollider (convex, kendi mesh'i) {Yol(r.transform)} mesh {mesh.name}");
                    istenen.Add(mc);
                }
                rs = rs.Except(parcalar).ToList();
                var dilimler = Dilimle(h.kok.transform, rs);
                if (dilimler.Count == 0) { satir.Add("  ! dilim cikmadi, dokunulmadi"); log.Add(Yol(h.kok.transform)); log.AddRange(satir); continue; }
                // aynı modelin örnekleri aynı mesh'i paylaşır; devrik / değiştirilmiş örnek kendi kopyasını alır
                string anahtar = model;
                if (modelDilim.TryGetValue(anahtar, out var onceki) && !AyniDilimler(onceki, dilimler))
                    anahtar = Regex.Replace(h.kok.name, @"[^A-Za-z0-9]+", "_").Trim('_') + "_ozel";
                if (!modelDilim.TryGetValue(anahtar, out var meshler))
                {
                    string yol = $"{CarpMeshKlasor}/{anahtar}.asset";
                    meshler = DilimKaydet(yol, anahtar, dilimler, out bool yazildi);
                    if (yazildi) satir.Add($"  * carpisma mesh'i {yol} ({meshler.Count} dilim)");
                    modelDilim[anahtar] = meshler;
                }
                foreach (var m in meshler) kullanilan.Add(AssetDatabase.GetAssetPath(m));
                var benim = h.kok.GetComponents<MeshCollider>().Where(m => m.sharedMesh == null || AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith(CarpMeshKlasor)).ToList();
                int eklenen = 0;
                foreach (var m in meshler)
                {
                    var mc = benim.FirstOrDefault(x => x.sharedMesh == m) ?? benim.FirstOrDefault(x => !meshler.Contains(x.sharedMesh));
                    if (mc != null) benim.Remove(mc);
                    else { mc = Undo.AddComponent<MeshCollider>(h.kok); eklenen++; }
                    if (MeshAyarla(mc, m, true) && eklenen == 0) satir.Add($"  ~ MeshCollider (convex) {Yol(h.kok.transform)} -> {m.name}");
                    istenen.Add(mc);
                }
                if (eklenen > 0) satir.Add($"  + {eklenen} MeshCollider (convex, boyuna {meshler.Count} dilim, {anahtar}.asset) {Yol(h.kok.transform)}");
                foreach (var fazla in benim) { satir.Add($"  - {Tanim(fazla)} (eski dilim)"); Undo.DestroyObjectImmediate(fazla); }
            }
            if (istenen.Count == 0) continue;
            foreach (var c in h.kok.GetComponentsInChildren<Collider>(true))
            {
                if (istenen.Contains(c) || c.isTrigger) continue;
                string once = Tanim(c);
                if (!PrefabUtility.IsPartOfPrefabInstance(c) || PrefabUtility.IsAddedComponentOverride(c))
                {
                    Undo.DestroyObjectImmediate(c);
                    satir.Add($"  - {once} (elle konmus eski carpistirici)");
                }
                else if (c.enabled)
                {
                    Undo.RecordObject(c, "Carpistirici");
                    c.enabled = false;
                    satir.Add($"  x kapatildi (prefabin kendi bileseni) {once}");
                }
            }
            if (satir.Count == 0) continue;
            log.Add($"{Yol(h.kok.transform)}  [{h.tur}, {h.kaynak}] konum {V(h.kok.transform.position)}");
            log.AddRange(satir);
        }
        SinirKapat(sahne, log);
        // artık kullanılmayan dilim mesh'leri
        if (AssetDatabase.IsValidFolder(CarpMeshKlasor))
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { CarpMeshKlasor }))
            {
                string yol = AssetDatabase.GUIDToAssetPath(guid);
                if (kullanilan.Contains(yol)) continue;
                AssetDatabase.DeleteAsset(yol);
                log.Add("  - kullanilmayan carpisma mesh'i silindi " + yol);
            }
        return log;
    }

    const string KoseKapamaAdi = "WALL_GuneyDogu_Kapama";

    // güneydoğu köşesindeki duvar açığını House_1'in taşkın kutusu kapatıyordu, doğu duvarını güneye uzatıyoruz
    static void SinirKapat(Scene sahne, List<string> log)
    {
        var duvarlar = sahne.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BoxCollider>(false))
            .Where(b => b.gameObject.name.StartsWith("WALL") && b.gameObject.name != KoseKapamaAdi && !b.isTrigger && b.GetComponent<Renderer>() != null).ToList();
        var dogu = duvarlar.Where(b => Mathf.Abs(Mathf.DeltaAngle(b.transform.eulerAngles.y, 90f)) < 1f).OrderByDescending(b => b.transform.position.x).FirstOrDefault();
        var guney = duvarlar.Where(b => Mathf.Abs(Mathf.DeltaAngle(b.transform.eulerAngles.y, 0f)) < 1f).OrderBy(b => b.transform.position.z).FirstOrDefault();
        if (dogu == null || guney == null) { log.Add("  ! sinir duvarlari bulunamadi, guneydogu kosesi kapatilmadi"); return; }
        Bounds d = dogu.bounds, g = guney.bounds;
        if (d.min.z <= g.max.z + 0.01f || g.max.x >= d.max.x - 0.01f) return;   // zaten birleşik
        var t = dogu.transform.parent != null ? dogu.transform.parent.Find(KoseKapamaAdi) : null;
        bool yeni = t == null;
        if (yeni)
        {
            var go = new GameObject(KoseKapamaAdi);
            Undo.RegisterCreatedObjectUndo(go, "Carpistirici");
            go.transform.SetParent(dogu.transform.parent, false);
            go.layer = dogu.gameObject.layer;
            GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(dogu.gameObject) & ~StaticEditorFlags.NavigationStatic);
            go.AddComponent<BoxCollider>();
            t = go.transform;
        }
        var bc = t.GetComponent<BoxCollider>();
        Vector3 merkez = new Vector3(d.center.x, d.center.y, (g.min.z + d.min.z) * 0.5f), boyut = new Vector3(d.size.x, d.size.y, d.min.z - g.min.z);
        bool degisti = yeni || (t.position - merkez).sqrMagnitude > 1e-8f || t.rotation != Quaternion.identity || t.lossyScale != Vector3.one || (bc.size - boyut).sqrMagnitude > 1e-8f || bc.center != Vector3.zero;
        if (!degisti) return;
        Undo.RecordObject(t, "Carpistirici"); Undo.RecordObject(bc, "Carpistirici");
        t.position = merkez; t.rotation = Quaternion.identity; t.localScale = Vector3.one;
        bc.center = Vector3.zero; bc.size = boyut; bc.isTrigger = false;
        log.Add($"{Yol(t)}  [sinir]");
        log.Add($"  + gorunmez sinir kutusu (dogu duvari guney duvarina uzatildi) merkez {V(merkez)} boyut {V(boyut)}");
    }

    static float Hacim(Bounds b) => b.size.x * b.size.y * b.size.z;

    static bool MeshAyarla(MeshCollider mc, Mesh mesh, bool convex)
    {
        if (mc.sharedMesh == mesh && mc.convex == convex && !mc.isTrigger && mc.enabled) return false;
        Undo.RecordObject(mc, "Carpistirici");
        mc.sharedMesh = mesh; mc.convex = convex; mc.isTrigger = false; mc.enabled = true;
        return true;
    }

    static bool KutuAyarla(BoxCollider bc, Vector3 merkez, Vector3 boyut)
    {
        if ((bc.center - merkez).sqrMagnitude < 1e-10f && (bc.size - boyut).sqrMagnitude < 1e-10f && bc.enabled && !bc.isTrigger) return false;
        Undo.RecordObject(bc, "Carpistirici");
        bc.center = merkez; bc.size = boyut; bc.enabled = true; bc.isTrigger = false;
        return true;
    }

    // dönmüş çocuk + eşit olmayan ölçekli ebeveyn = kesik matris
    public static bool Kesik(Transform t)
    {
        var m = t.localToWorldMatrix;
        Vector3 a = m.GetColumn(0), b = m.GetColumn(1), c = m.GetColumn(2);
        float Kos(Vector3 x, Vector3 y) => Mathf.Abs(Vector3.Dot(x.normalized, y.normalized));
        return Kos(a, b) > 1e-4f || Kos(a, c) > 1e-4f || Kos(b, c) > 1e-4f;
    }

    // --- araç dilimleri ---

    public class Dilim { public readonly List<Vector3> v = new List<Vector3>(); public readonly List<int> t = new List<int>(); }

    const float DilimAdim = 0.04f, GenislikPayi = 0.05f, TepePayi = 0.08f;   // metre

    // tek gövde zarfı çamurluk genişliğini bütün yana yayıyordu (otobüste 23 cm), boyuna dilimliyoruz
    public static List<Dilim> Dilimle(Transform kok, List<MeshRenderer> rs)
    {
        var tri = new List<Vector3>();
        foreach (var r in rs)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            // dünya matrisinden değil yerel zincirden: aynı prefabın örnekleri birebir aynı sayıları versin
            var m = Matrix4x4.identity;
            for (var t = r.transform; t != null && t != kok; t = t.parent) m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
            var v = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                foreach (int i in mesh.GetTriangles(s)) tri.Add(m.MultiplyPoint3x4(v[i]));
            }
        }
        var sonuc = new List<Dilim>();
        if (tri.Count < 3) return sonuc;
        Vector3 yukari = kok.InverseTransformDirection(Vector3.up);
        int U = Mathf.Abs(yukari.x) >= Mathf.Abs(yukari.y) && Mathf.Abs(yukari.x) >= Mathf.Abs(yukari.z) ? 0 : Mathf.Abs(yukari.y) >= Mathf.Abs(yukari.z) ? 1 : 2;
        var b = new Bounds(tri[0], Vector3.zero);
        foreach (var p in tri) b.Encapsulate(p);
        int A1 = (U + 1) % 3, A2 = (U + 2) % 3;
        int L = b.size[A1] >= b.size[A2] ? A1 : A2, W = L == A1 ? A2 : A1;
        Vector3 olcek = kok.lossyScale;
        float olL = Mathf.Abs(olcek[L]), olW = Mathf.Abs(olcek[W]), olU = Mathf.Abs(olcek[U]);
        int n = Mathf.Max(1, Mathf.CeilToInt(b.size[L] * olL / DilimAdim));
        float adim = b.size[L] / n, l0 = b.min[L];

        var wmin = Enumerable.Repeat(float.PositiveInfinity, n).ToArray();
        var wmax = Enumerable.Repeat(float.NegativeInfinity, n).ToArray();
        var umax = Enumerable.Repeat(float.NegativeInfinity, n).ToArray();
        for (int i = 0; i < tri.Count; i += 3)
        {
            float a = Mathf.Min(tri[i][L], Mathf.Min(tri[i + 1][L], tri[i + 2][L])), z = Mathf.Max(tri[i][L], Mathf.Max(tri[i + 1][L], tri[i + 2][L]));
            int i0 = Mathf.Clamp(Mathf.FloorToInt((a - l0) / adim), 0, n - 1), i1 = Mathf.Clamp(Mathf.FloorToInt((z - l0) / adim), 0, n - 1);
            for (int d = i0; d <= i1; d++)
                foreach (var q in Kirp(tri[i], tri[i + 1], tri[i + 2], L, l0 + d * adim, l0 + (d + 1) * adim))
                {
                    wmin[d] = Mathf.Min(wmin[d], q[W]); wmax[d] = Mathf.Max(wmax[d], q[W]); umax[d] = Mathf.Max(umax[d], q[U]);
                }
        }
        var x = Enumerable.Range(0, n).Select(i => l0 + (i + 0.5f) * adim).ToArray();
        bool Bos(int i) => float.IsNegativeInfinity(wmax[i]);

        List<(int s, int e)> araliklar = null;
        for (float kat = 1f; kat < 20f; kat *= 1.5f)
        {
            float tw = GenislikPayi * kat / olW, tu = TepePayi * kat / olU;
            float Hata(int s, int e) => Mathf.Max(Zarf(x, wmax, s, e, true) / tw, Mathf.Max(Zarf(x, wmin, s, e, false) / tw, Zarf(x, umax, s, e, true) / tu));
            araliklar = new List<(int, int)>();
            for (int s = 0; s < n;)
            {
                if (Bos(s)) { s++; continue; }
                int e = s;
                while (e + 1 < n && !Bos(e + 1) && Hata(s, e + 1) <= 1f) e++;
                araliklar.Add((s, e));
                s = e + 1;
            }
            if (araliklar.Count <= 16) break;
        }

        foreach (var (s, e) in araliklar)
        {
            float la = l0 + s * adim, lb = l0 + (e + 1) * adim;
            var d = new Dilim();
            var indeks = new Dictionary<Vector3Int, int>();
            int Nokta(Vector3 p)
            {
                var k = new Vector3Int(Mathf.RoundToInt(p.x * 1e5f), Mathf.RoundToInt(p.y * 1e5f), Mathf.RoundToInt(p.z * 1e5f));
                if (!indeks.TryGetValue(k, out int j)) { j = d.v.Count; d.v.Add(p); indeks[k] = j; }
                return j;
            }
            for (int i = 0; i < tri.Count; i += 3)
            {
                float a = Mathf.Min(tri[i][L], Mathf.Min(tri[i + 1][L], tri[i + 2][L])), z = Mathf.Max(tri[i][L], Mathf.Max(tri[i + 1][L], tri[i + 2][L]));
                if (z < la || a > lb) continue;
                var poly = Kirp(tri[i], tri[i + 1], tri[i + 2], L, la, lb);
                if (poly.Count < 3) continue;
                int p0 = Nokta(poly[0]);
                for (int k = 1; k + 1 < poly.Count; k++)
                {
                    int p1 = Nokta(poly[k]), p2 = Nokta(poly[k + 1]);
                    if (p0 == p1 || p1 == p2 || p0 == p2) continue;
                    d.t.Add(p0); d.t.Add(p1); d.t.Add(p2);
                }
            }
            if (d.t.Count < 12) continue;
            var db = new Bounds(d.v[0], Vector3.zero);
            foreach (var p in d.v) db.Encapsulate(p);
            if (db.size[L] < 1e-4f || db.size[W] < 1e-4f || db.size[U] < 1e-4f) continue;   // düz parça dışbükey pişmez
            sonuc.Add(d);
        }
        return sonuc;
    }

    // üst (ust=true) ya da alt zarfın [s,e] aralığındaki en büyük sapması
    static float Zarf(float[] x, float[] y, int s, int e, bool ust)
    {
        var h = new List<int>();
        for (int i = s; i <= e; i++)
        {
            while (h.Count >= 2)
            {
                int o = h[h.Count - 2], a = h[h.Count - 1];
                float cr = (x[a] - x[o]) * (y[i] - y[o]) - (y[a] - y[o]) * (x[i] - x[o]);
                if (ust ? cr >= 0f : cr <= 0f) h.RemoveAt(h.Count - 1); else break;
            }
            h.Add(i);
        }
        float enBuyuk = 0f;
        int k = 0;
        for (int i = s; i <= e; i++)
        {
            while (k + 1 < h.Count - 1 && x[h[k + 1]] <= x[i]) k++;
            float zarf = y[h[k]];
            if (h.Count > 1 && k + 1 < h.Count)
            {
                int p = h[k], q = h[k + 1];
                float t = Mathf.Approximately(x[q], x[p]) ? 0f : Mathf.Clamp01((x[i] - x[p]) / (x[q] - x[p]));
                zarf = Mathf.Lerp(y[p], y[q], t);
            }
            enBuyuk = Mathf.Max(enBuyuk, ust ? zarf - y[i] : y[i] - zarf);
        }
        return enBuyuk;
    }

    // üçgeni k ekseninde [a, b] arasına kırpar
    static List<Vector3> Kirp(Vector3 p0, Vector3 p1, Vector3 p2, int k, float a, float b)
    {
        var poly = new List<Vector3> { p0, p1, p2 };
        poly = Kes(poly, k, a, true);
        return poly.Count == 0 ? poly : Kes(poly, k, b, false);
    }

    static List<Vector3> Kes(List<Vector3> poly, int k, float d, bool buyuk)
    {
        var o = new List<Vector3>();
        for (int i = 0; i < poly.Count; i++)
        {
            Vector3 s = poly[i], e = poly[(i + 1) % poly.Count];
            bool si = buyuk ? s[k] >= d : s[k] <= d, ei = buyuk ? e[k] >= d : e[k] <= d;
            if (si) o.Add(s);
            if (si != ei) o.Add(Vector3.Lerp(s, e, (d - s[k]) / (e[k] - s[k])));
        }
        return o;
    }

    static bool AyniDilimler(List<Mesh> meshler, List<Dilim> d)
    {
        if (meshler.Count != d.Count) return false;
        for (int i = 0; i < d.Count; i++) if (!AyniMesh(meshler[i], d[i].v, d[i].t)) return false;
        return true;
    }

    static bool AyniMesh(Mesh m, List<Vector3> v, List<int> t)
    {
        if (m == null || m.vertexCount != v.Count) return false;
        var mv = m.vertices; var mt = m.triangles;
        if (mt.Length != t.Count) return false;
        for (int i = 0; i < v.Count; i++) if ((mv[i] - v[i]).sqrMagnitude > 1e-10f) return false;
        for (int i = 0; i < t.Count; i++) if (mt[i] != t[i]) return false;
        return true;
    }

    // bir modelin dilimleri tek varlıkta; aynıysa dokunmaz, farklıysa içini yeniler (GUID değişmesin)
    static List<Mesh> DilimKaydet(string yol, string ad, List<Dilim> d, out bool yazildi)
    {
        yazildi = false;
        var ana = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        var mevcut = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
        var sonuc = new List<Mesh>();
        for (int k = 0; k < d.Count; k++)
        {
            // ana nesnenin adını Unity dosya adına eşitler: 0. dilim = ana nesne
            string n = k == 0 ? ad : ad + "_" + k;
            Mesh m = k == 0 ? ana : null;
            if (k > 0) mevcut.TryGetValue(n, out m);
            if (m != null && AyniMesh(m, d[k].v, d[k].t)) { sonuc.Add(m); continue; }
            yazildi = true;
            bool yeni = m == null;
            if (yeni) m = new Mesh();
            m.Clear();
            m.name = n;
            m.SetVertices(d[k].v);
            m.SetTriangles(d[k].t, 0);
            m.RecalculateBounds();
            if (!yeni) EditorUtility.SetDirty(m);
            else if (ana == null) { Klasor(Path.GetDirectoryName(yol).Replace('\\', '/')); AssetDatabase.CreateAsset(m, yol); ana = m; }
            else AssetDatabase.AddObjectToAsset(m, ana);
            sonuc.Add(m);
        }
        foreach (var m in mevcut.Values)
            if (!sonuc.Contains(m) && m != ana) { AssetDatabase.RemoveObjectFromAsset(m); Object.DestroyImmediate(m, true); yazildi = true; }
        if (yazildi) { EditorUtility.SetDirty(ana); AssetDatabase.SaveAssets(); }
        return sonuc;
    }

    static void Klasor(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        Klasor(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }

    static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:F3}, {1:F3}, {2:F3})", v.x, v.y, v.z);

    static string Tanim(Collider c)
    {
        string s = c.GetType().Name + " " + Yol(c.transform);
        if (c is BoxCollider b) s += $" merkez {V(b.center)} boyut {V(b.size)} (dunya {V(Vector3.Scale(b.size, c.transform.lossyScale))} m)";
        else if (c is MeshCollider m) s += " mesh " + (m.sharedMesh != null ? m.sharedMesh.name : "yok") + " convex " + m.convex;
        return s;
    }
}
