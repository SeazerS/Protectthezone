using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Blender'da uretilen silah modellerini (BlenderKaynak/silah_uret.py ciktisi) silah prefablarindaki dugumlere takar.
// Eller / animasyonlar aynen kalir: her parca, kok uzayindan dugum-yerel uzaya spec.json'daki dugum matrisiyle cevrilir.
public static class SilahModelKurulum
{
    const string Hedef = "Assets/Model/Silahlar/";
    const string PrefabKlasoru = "Assets/Prefab/Weapons/";
    static readonly string[] Silahlar = { "FPS-AK47", "Magnum", "Sniper", "Pompalı" };
    static readonly StringBuilder rapor = new StringBuilder();

    [MenuItem("Oyun/Silah/Modelleri kur (Blender ciktisi)")]
    public static void Kur()
    {
        string kaynak = EditorUtility.OpenFolderPanel("Blender ciktisi (silah_uret.py klasoru)", "", "");
        if (string.IsNullOrEmpty(kaynak)) return;
        string spec = EditorUtility.OpenFilePanel("spec.json (dugum matrisleri)", kaynak, "json");
        if (string.IsNullOrEmpty(spec)) return;
        KurKlasor(kaynak, spec);
    }

    public static void KurBatch()
    {
        try
        {
            KurKlasor(Arg("-smKaynak"), Arg("-smSpec"));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("SilahModelKurulum: " + e);
            File.WriteAllText("X:/silah/kurulum_hata.txt", e + "\n" + rapor);
            EditorApplication.Exit(2);
        }
    }

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { rapor.AppendLine(s); Debug.Log("[SilahModel] " + s); }

    public static void KurKlasor(string kaynak, string specYolu)
    {
        rapor.Clear();
        var spec = (Dictionary<string, object>)MiniJson.Oku(File.ReadAllText(specYolu, Encoding.UTF8));
        Directory.CreateDirectory(Hedef);
        foreach (string silah in Silahlar)
        {
            string klasor = Path.Combine(kaynak, silah);
            if (!File.Exists(Path.Combine(klasor, "parcalar.json"))) { L(silah + ": parcalar.json yok, atlandi"); continue; }
            var bilgi = (Dictionary<string, object>)MiniJson.Oku(File.ReadAllText(Path.Combine(klasor, "parcalar.json"), Encoding.UTF8));
            var dugumler = (Dictionary<string, object>)((Dictionary<string, object>)spec[silah])["dugumler"];
            SilahKur(silah, klasor, bilgi, dugumler);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Path.Combine(kaynak, "kurulum_rapor.txt"), rapor.ToString(), Encoding.UTF8);
        L("bitti");
    }

    // 17.11: sadece mesh (UV dahil) ve dokulari yeniler; prefab / malzeme / dugumler dokunulmaz (eski mesh varliklarinin ICINE yazar, referanslar korunur).
    // Desenleri sadelestirmek icin Blender'da yeniden pisirilen doku + ayni cikti klasorundeki OBJ'ler birlikte gelir (UV yerlesimi her pisirmede degisebilir).
    // batch: -executeMethod SilahModelKurulum.YenileBatch -smKaynak <silah_uret ciktisi> -smSpec <spec.json>
    public static void YenileBatch()
    {
        string kaynak = Arg("-smKaynak");
        try
        {
            Yenile(kaynak, Arg("-smSpec"));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(kaynak, "yenile_hata.txt"), e + "\n" + rapor);
            EditorApplication.Exit(2);
        }
    }

    public static void Yenile(string kaynak, string specYolu)
    {
        rapor.Clear();
        var spec = (Dictionary<string, object>)MiniJson.Oku(File.ReadAllText(specYolu, Encoding.UTF8));
        foreach (string silah in Silahlar)
        {
            string klasor = Path.Combine(kaynak, silah);
            if (!File.Exists(Path.Combine(klasor, "parcalar.json"))) { L(silah + ": parcalar.json yok, atlandi"); continue; }
            var bilgi = (Dictionary<string, object>)MiniJson.Oku(File.ReadAllText(Path.Combine(klasor, "parcalar.json"), Encoding.UTF8));
            var dugumler = (Dictionary<string, object>)((Dictionary<string, object>)spec[silah])["dugumler"];
            string hedef = Hedef + silah + "/";
            // dokular (importer ayarlari .meta'da kalir)
            foreach (string tur in new[] { "Renk", "Normal", "MetalPuruz" })
            {
                string kaynakDoku = Path.Combine(klasor, silah + "_" + tur + ".png");
                if (!File.Exists(kaynakDoku)) { L($"{silah}: doku yok {kaynakDoku}"); continue; }
                string yol = hedef + silah + "_" + tur + ".png";
                File.Copy(kaynakDoku, yol, true);
                AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            }
            var matrisler = new Dictionary<string, Matrix4x4>();
            foreach (var kv in dugumler) matrisler[kv.Key.Split('/').Last()] = Matris((List<object>)((Dictionary<string, object>)kv.Value)["kokeGore"]);
            var parcalar = (Dictionary<string, object>)bilgi["parcalar"];
            var yeniDugumler = (Dictionary<string, object>)bilgi["yeniDugumler"];
            var kovanAtama = bilgi.ContainsKey("kovanAtama") ? bilgi["kovanAtama"] as Dictionary<string, object> : null;
            string kovanMesh = kovanAtama != null ? (string)kovanAtama["mesh"] : null;
            foreach (var kv in parcalar)
            {
                string ad = kv.Key;
                var p = (Dictionary<string, object>)kv.Value;
                bool yerel = p.ContainsKey("yerel") && (bool)p["yerel"];
                string objYolu = Path.Combine(klasor, (string)p["obj"]);
                Mesh m;
                if (ad == kovanMesh) m = ObjOku(objYolu, Matrix4x4.identity, true);
                else
                {
                    Matrix4x4 kokeGore;
                    if (yeniDugumler.ContainsKey(ad))
                    {
                        // yeni dugum: ust dugumun matrisi + pivot (SilahKur ile ayni hesap)
                        var yd = (Dictionary<string, object>)yeniDugumler[ad];
                        Matrix4x4 ustKok = matrisler[((string)yd["ust"]).Split('/').Last()];
                        Vector3 yerelKonum = ustKok.inverse.MultiplyPoint3x4(Vek((List<object>)yd["pivot"]));
                        kokeGore = ustKok * Matrix4x4.Translate(yerelKonum);
                    }
                    else if (matrisler.ContainsKey(ad)) kokeGore = matrisler[ad];
                    else { L($"{silah}: {ad} icin dugum matrisi yok, atlandi"); continue; }
                    m = ObjOku(objYolu, yerel ? Matrix4x4.identity : kokeGore.inverse, yerel);
                }
                m.name = silah + "_" + ad;
                string meshYolu = hedef + Temiz(ad) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshYolu) == null) { L($"{silah}: {meshYolu} yok, atlandi (once Modelleri kur)"); Object.DestroyImmediate(m); continue; }
                m = MeshKaydet(m, meshYolu);
                L($"{silah}: {ad} -> {meshYolu}  v{m.vertexCount} t{m.triangles.Length / 3}");
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Path.Combine(kaynak, "yenile_rapor.txt"), rapor.ToString(), Encoding.UTF8);
        L("bitti");
    }

    static void SilahKur(string silah, string klasor, Dictionary<string, object> bilgi, Dictionary<string, object> dugumler)
    {
        string hedef = Hedef + silah + "/";
        Directory.CreateDirectory(hedef);
        Material malzeme = MalzemeKur(silah, klasor, hedef);

        string prefabYolu = PrefabKlasoru + silah + ".prefab";
        var kok = PrefabUtility.LoadPrefabContents(prefabYolu);
        try
        {
            // dugum adi -> (yol, kok matrisi)
            var yollar = new Dictionary<string, string>();
            var matrisler = new Dictionary<string, Matrix4x4>();
            foreach (var kv in dugumler)
            {
                string ad = kv.Key.Split('/').Last();
                yollar[ad] = kv.Key;
                matrisler[ad] = Matris((List<object>)((Dictionary<string, object>)kv.Value)["kokeGore"]);
            }
            var parcalar = (Dictionary<string, object>)bilgi["parcalar"];
            var yeniDugumler = (Dictionary<string, object>)bilgi["yeniDugumler"];
            var bos = ((List<object>)bilgi["bos"]).Select(o => (string)o).ToList();
            var kovanAtama = bilgi.ContainsKey("kovanAtama") ? bilgi["kovanAtama"] as Dictionary<string, object> : null;
            string kovanMesh = kovanAtama != null ? (string)kovanAtama["mesh"] : null;
            var kullanilan = new HashSet<string>();

            foreach (var kv in parcalar)
            {
                string ad = kv.Key;
                var p = (Dictionary<string, object>)kv.Value;
                bool yerel = p.ContainsKey("yerel") && (bool)p["yerel"];
                string objYolu = Path.Combine(klasor, (string)p["obj"]);
                if (ad == kovanMesh)
                {
                    // tek kovan agi: en yakin dugumlere cocuk olarak takilir
                    Mesh km = ObjOku(objYolu, Matrix4x4.identity, true);
                    km.name = silah + "_" + ad;
                    km = MeshKaydet(km, hedef + Temiz(ad) + ".asset");
                    KovanlariTak(kok, kovanAtama, km, malzeme, matrisler, yollar, kullanilan);
                    continue;
                }
                Transform dugum;
                Matrix4x4 kokeGore;
                if (yeniDugumler.ContainsKey(ad))
                {
                    // yeni dugum: ust yol + kok uzayinda pivot (kodla dondurulecek parcalar icin)
                    var yd = (Dictionary<string, object>)yeniDugumler[ad];
                    string ustYol = (string)yd["ust"];
                    Vector3 pivot = Vek((List<object>)yd["pivot"]);
                    Transform ust = Bul(kok.transform, ustYol);
                    if (ust == null) { L($"{silah}: yeni dugum {ad} icin ust yok: {ustYol}"); continue; }
                    dugum = ust.Find(ad);
                    if (dugum == null) { dugum = new GameObject(ad).transform; dugum.SetParent(ust, false); }
                    Matrix4x4 ustKok = matrisler[ustYol.Split('/').Last()];
                    dugum.localPosition = ustKok.inverse.MultiplyPoint3x4(pivot);
                    dugum.localRotation = Quaternion.identity; dugum.localScale = Vector3.one;
                    kokeGore = ustKok * Matrix4x4.Translate(dugum.localPosition);
                    matrisler[ad] = kokeGore;
                }
                else
                {
                    if (!yollar.ContainsKey(ad)) { L($"{silah}: {ad} icin dugum yolu yok (spec)"); continue; }
                    dugum = Bul(kok.transform, yollar[ad]);
                    if (dugum == null) { L($"{silah}: dugum bulunamadi {yollar[ad]}"); continue; }
                    kokeGore = matrisler[ad];
                }
                Mesh m = ObjOku(objYolu, yerel ? Matrix4x4.identity : kokeGore.inverse, yerel);
                m.name = silah + "_" + ad;
                m = MeshKaydet(m, hedef + Temiz(ad) + ".asset");
                RendererKur(dugum.gameObject, m, malzeme);
                kullanilan.Add(ad);
                // dogrulama: kok uzayinda sinirlar
                Bounds b = m.bounds;
                Vector3 kmin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), kmax = -kmin;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = kokeGore.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    kmin = Vector3.Min(kmin, c); kmax = Vector3.Max(kmax, c);
                }
                L($"{silah}: {ad} -> {yollar.GetValueOrDefault(ad, "yeni")}  v{m.vertexCount} t{m.triangles.Length / 3}  kok sinir min{V(kmin)} max{V(kmax)}" + (yerel ? " (yerel)" : ""));
            }
            // eski agi kalan, karsiligi olmayan dugumler: kapat
            foreach (var kv in yollar)
            {
                string ad = kv.Key;
                if (kullanilan.Contains(ad)) continue;
                Transform t = Bul(kok.transform, kv.Value);
                if (t == null) continue;
                if (EskiAgiKaldir(t)) L($"{silah}: {ad} eski agi kaldirildi" + (bos.Contains(ad) ? " (bos listesi)" : ""));
            }
            // namlu / kovan noktalari
            var noktalar = (Dictionary<string, object>)bilgi["noktalar"];
            NoktayiTasi(kok, silah, noktalar, "Namlu", matrisler, yollar, kv => kv.Key.EndsWith("MuzzleEfekt"));
            NoktayiTasi(kok, silah, noktalar, "Kovan", matrisler, yollar, kv => kv.Key.EndsWith("KovanPoint"));
            PrefabUtility.SaveAsPrefabAsset(kok, prefabYolu);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(kok);
        }
    }

    static void NoktayiTasi(GameObject kok, string silah, Dictionary<string, object> noktalar, string noktaAdi, Dictionary<string, Matrix4x4> matrisler, Dictionary<string, string> yollar, Func<KeyValuePair<string, string>, bool> sec)
    {
        if (!noktalar.ContainsKey(noktaAdi)) return;
        var hedefYol = yollar.FirstOrDefault(sec);
        if (hedefYol.Key == null) return;
        Transform t = Bul(kok.transform, hedefYol.Value);
        if (t == null || t.parent == null) return;
        string ustAd = hedefYol.Value.Contains("/") ? hedefYol.Value.Substring(0, hedefYol.Value.LastIndexOf('/')).Split('/').Last() : null;
        if (ustAd == null || !matrisler.ContainsKey(ustAd)) { L($"{silah}: {noktaAdi} icin ust matris yok ({hedefYol.Value})"); return; }
        Vector3 kokNokta = Vek((List<object>)noktalar[noktaAdi]);
        Vector3 eski = matrisler[hedefYol.Key].MultiplyPoint3x4(Vector3.zero);
        t.localPosition = matrisler[ustAd].inverse.MultiplyPoint3x4(kokNokta);
        L($"{silah}: {hedefYol.Key} kok {V(eski)} -> {V(kokNokta)}");
    }

    // magnum kovanlari: 6 yuvaya en yakin 6 dugum; her birine kovan agi tasiyan cocuk (yuva noktasinda, +z yonunde)
    static void KovanlariTak(GameObject kok, Dictionary<string, object> atama, Mesh m, Material mal, Dictionary<string, Matrix4x4> matrisler, Dictionary<string, string> yollar, HashSet<string> kullanilan)
    {
        var adlar = ((List<object>)atama["dugumler"]).Select(o => (string)o).Where(a => matrisler.ContainsKey(a)).ToList();
        var yuvalar = ((List<object>)atama["yuvalar"]).Select(o => Vek((List<object>)o)).ToList();
        var serbest = new List<string>(adlar);
        foreach (Vector3 yuva in yuvalar)
        {
            string enYakin = null; float enKisa = float.MaxValue;
            foreach (string a in serbest)
            {
                Vector3 p = matrisler[a].MultiplyPoint3x4(Vector3.zero);
                float d = Vector2.Distance(new Vector2(p.x, p.y), new Vector2(yuva.x, yuva.y));
                if (d < enKisa) { enKisa = d; enYakin = a; }
            }
            if (enYakin == null) break;
            serbest.Remove(enYakin);
            Transform dugum = Bul(kok.transform, yollar[enYakin]);
            if (dugum == null) continue;
            EskiAgiKaldir(dugum);
            Transform c = dugum.Find("Kovan");
            if (c == null) { c = new GameObject("Kovan").transform; c.SetParent(dugum, false); }
            Matrix4x4 S = Matrix4x4.TRS(yuva, Quaternion.FromToRotation(Vector3.up, Vector3.forward), Vector3.one);
            Matrix4x4 yerel = matrisler[enYakin].inverse * S;
            c.localPosition = yerel.GetColumn(3);
            c.localRotation = yerel.rotation;
            c.localScale = yerel.lossyScale;
            RendererKur(c.gameObject, m, mal);
            kullanilan.Add(enYakin);
            L($"kovan {enYakin} -> yuva {V(yuva)} (sapma {enKisa * 1000f:F1} mm) yerel konum {V(c.localPosition)} olcek {V(c.localScale)}");
        }
        foreach (string a in serbest)
        {
            Transform dugum = Bul(kok.transform, yollar[a]);
            if (dugum == null) continue;
            EskiAgiKaldir(dugum);
            L($"kovan {a} kullanilmadi (agi kaldirildi)");
        }
    }

    // renderer'ı kapatmak yetmiyor: SilahTemel.SetGorunurluk silaha geçince hepsini açıyor; bileşenleri kaldır (düğüm, animasyon yolları için kalır)
    static bool EskiAgiKaldir(Transform t)
    {
        var r = t.GetComponent<MeshRenderer>();
        if (r != null) Object.DestroyImmediate(r);
        var f = t.GetComponent<MeshFilter>();
        if (f != null) Object.DestroyImmediate(f);
        return r != null || f != null;
    }

    static void RendererKur(GameObject go, Mesh m, Material mal)
    {
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null) mf = go.AddComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) mr = go.AddComponent<MeshRenderer>();
        mf.sharedMesh = m;
        mr.sharedMaterials = new[] { mal };
        mr.enabled = true;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;
    }

    static Material MalzemeKur(string silah, string klasor, string hedef)
    {
        foreach (string tur in new[] { "Renk", "Normal", "MetalPuruz" })
        {
            string kaynak = Path.Combine(klasor, silah + "_" + tur + ".png");
            if (!File.Exists(kaynak)) { L($"{silah}: doku yok {kaynak}"); continue; }
            string yol = hedef + silah + "_" + tur + ".png";
            File.Copy(kaynak, yol, true);
            AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(yol) is TextureImporter ti)
            {
                ti.maxTextureSize = 4096;   // keles / sniper 4096 pisirildi (altin isleme ve tirtik ince)
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.anisoLevel = 4;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                if (tur == "Normal") { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
                else if (tur == "MetalPuruz") { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; }
                else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; }
                ti.SaveAndReimport();
            }
        }
        string myol = hedef + silah + "_Malzeme.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(myol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, myol); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        var renk = AssetDatabase.LoadAssetAtPath<Texture2D>(hedef + silah + "_Renk.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(hedef + silah + "_Normal.png");
        var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(hedef + silah + "_MetalPuruz.png");
        m.SetTexture("_BaseMap", renk);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_MetallicGlossMap", metal);
        m.SetFloat("_Metallic", 1f);
        m.SetFloat("_Smoothness", 0.75f);   // doku alfasini carpar: oyunda gunes altinda ust yuzeyler fazla parliyordu
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_Surface", 0f);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetFloat("_SpecularHighlights", 1f);
        m.SetFloat("_EnvironmentReflections", 1f);
        m.SetFloat("_ReceiveShadows", 1f);
        if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        if (metal != null) m.EnableKeyword("_METALLICSPECGLOSSMAP"); else m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.renderQueue = -1;
        EditorUtility.SetDirty(m);
        return m;
    }

    // varsa eski varlığın içine yazar (prefab referansları bozulmasın), yoksa yenisini yaratır
    static Mesh MeshKaydet(Mesh m, string yol)
    {
        var eski = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        if (eski == null)
        {
            AssetDatabase.CreateAsset(m, yol);
            return m;
        }
        string ad = m.name;
        eski.Clear();
        EditorUtility.CopySerialized(m, eski);
        eski.name = ad;
        EditorUtility.SetDirty(eski);
        Object.DestroyImmediate(m);
        return eski;
    }

    // OBJ (Blender x,y,z) -> Unity kok (x, z, y) -> dugum-yerel (M). Yerel parcalarda dogrudan (x,y,z).
    static Mesh ObjOku(string yol, Matrix4x4 M, bool yerel)
    {
        var v = new List<Vector3>(); var vt = new List<Vector2>(); var vn = new List<Vector3>();
        var uclular = new List<int[]>();
        foreach (string s in File.ReadLines(yol))
        {
            if (s.Length < 2) continue;
            string[] p = s.Split(' ');
            switch (p[0])
            {
                case "v": v.Add(new Vector3(F(p[1]), F(p[2]), F(p[3]))); break;
                case "vt": vt.Add(new Vector2(F(p[1]), F(p[2]))); break;
                case "vn": vn.Add(new Vector3(F(p[1]), F(p[2]), F(p[3]))); break;
                case "f":
                    var idx = new int[9];
                    for (int i = 0; i < 3; i++)
                    {
                        string[] q = p[1 + i].Split('/');
                        idx[i * 3] = int.Parse(q[0]) - 1; idx[i * 3 + 1] = int.Parse(q[1]) - 1; idx[i * 3 + 2] = int.Parse(q[2]) - 1;
                    }
                    uclular.Add(idx);
                    break;
            }
        }
        Matrix4x4 N = M.inverse.transpose; // normaller icin
        bool yansima = yerel ? false : true; // (x,z,y) takasi yansima: sarim ters
        var sozluk = new Dictionary<(int, int, int), int>();
        var kv = new List<Vector3>(); var kuv = new List<Vector2>(); var kn = new List<Vector3>();
        var tris = new List<int>();
        foreach (var u in uclular)
        {
            int[] k = new int[3];
            for (int i = 0; i < 3; i++)
            {
                var anahtar = (u[i * 3], u[i * 3 + 1], u[i * 3 + 2]);
                if (!sozluk.TryGetValue(anahtar, out int id))
                {
                    Vector3 pb = v[anahtar.Item1]; Vector3 nb = vn[anahtar.Item3];
                    Vector3 pu = yerel ? pb : new Vector3(pb.x, pb.z, pb.y);
                    Vector3 nu = yerel ? nb : new Vector3(nb.x, nb.z, nb.y);
                    id = kv.Count;
                    kv.Add(M.MultiplyPoint3x4(pu));
                    kn.Add(N.MultiplyVector(nu).normalized);
                    kuv.Add(vt[anahtar.Item2]);
                    sozluk[anahtar] = id;
                }
                k[i] = id;
            }
            if (yansima) { tris.Add(k[0]); tris.Add(k[2]); tris.Add(k[1]); }
            else { tris.Add(k[0]); tris.Add(k[1]); tris.Add(k[2]); }
        }
        var m = new Mesh();
        m.indexFormat = kv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        m.SetVertices(kv); m.SetNormals(kn); m.SetUVs(0, kuv);
        m.SetTriangles(tris, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        // sarim kontrolu: geometrik normal ile verilen normal uyusmali
        int ters = 0, toplam = Mathf.Min(uclular.Count, 400);
        for (int i = 0; i < toplam; i++)
        {
            Vector3 a = kv[tris[i * 3]], b = kv[tris[i * 3 + 1]], c = kv[tris[i * 3 + 2]];
            Vector3 g = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(g, kn[tris[i * 3]] + kn[tris[i * 3 + 1]] + kn[tris[i * 3 + 2]]) < 0f) ters++;
        }
        if (ters > toplam / 2)
        {
            L($"  {Path.GetFileName(yol)}: sarim ters ({ters}/{toplam}), cevrildi");
            for (int i = 0; i < tris.Count; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
            m.SetTriangles(tris, 0);
            m.RecalculateTangents();
        }
        return m;
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"({v.x:F4}, {v.y:F4}, {v.z:F4})";
    static string Temiz(string ad) => ad.Replace(" ", "_").Replace("(", "_").Replace(")", "_").Replace(".", "_");
    static Vector3 Vek(List<object> l) => new Vector3(Convert.ToSingle(l[0]), Convert.ToSingle(l[1]), Convert.ToSingle(l[2]));

    static Matrix4x4 Matris(List<object> satirlar)
    {
        var m = Matrix4x4.identity;
        for (int r = 0; r < 4; r++)
        {
            var s = (List<object>)satirlar[r];
            for (int c = 0; c < 4; c++) m[r, c] = Convert.ToSingle(s[c]);
        }
        return m;
    }

    static Transform Bul(Transform kok, string yol)
    {
        Transform t = kok;
        foreach (string ad in yol.Split('/'))
        {
            Transform c = null;
            foreach (Transform x in t) if (x.name.Trim() == ad.Trim()) { c = x; break; }
            if (c == null) return null;
            t = c;
        }
        return t;
    }
}

// kucuk JSON okuyucu (sozluk / liste / sayi / metin / bool / null)
public static class MiniJson
{
    public static object Oku(string s) { int i = 0; return Deger(s, ref i); }

    static void Bosluk(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Deger(string s, ref int i)
    {
        Bosluk(s, ref i);
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>();
            i++;
            Bosluk(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Bosluk(s, ref i);
                string k = Metin(s, ref i);
                Bosluk(s, ref i);
                i++; // :
                d[k] = Deger(s, ref i);
                Bosluk(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; // }
                return d;
            }
        }
        if (c == '[')
        {
            var l = new List<object>();
            i++;
            Bosluk(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Deger(s, ref i));
                Bosluk(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; // ]
                return l;
            }
        }
        if (c == '"') return Metin(s, ref i);
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int bas = i;
        while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
        return double.Parse(s.Substring(bas, i - bas), CultureInfo.InvariantCulture);
    }

    static string Metin(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++; // "
        while (s[i] != '"')
        {
            if (s[i] == '\\')
            {
                i++;
                switch (s[i])
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break;
                    default: sb.Append(s[i]); break;
                }
            }
            else sb.Append(s[i]);
            i++;
        }
        i++;
        return sb.ToString();
    }
}
