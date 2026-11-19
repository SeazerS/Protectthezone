using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Silah modelini iki durum arasında geçirir: "Varsayilan" (projeyle gelen orijinal model) ve "Ozel" (04.11'de kodla modellenen tasarım).
// Referans durumlar proje kökündeki _Yedek_SilahModelleri\<Profil>\<Silah>.prefab dosyalarında durur. Geçiş sadece MODEL özelliklerini eşitler:
// düğümlerin mesh / malzeme / gölge ayarı, MeshFilter + MeshRenderer'ın varlığı, tasarımın eklediği düğümler (Surgu, HorozSol / HorozSag,
// Kovan) ve namlu / kovan noktalarının yeri. Eldiven, hasar, tepme, ses, mekanik değerleri ve prefab'ın geri kalanı olduğu gibi kalır.
// Özel tasarımın mesh / doku / malzeme dosyaları Assets\Model\Silahlar'da durur (varsayılandayken hiçbir şeye bağlı değiller, oyuna girmezler).
public static class SilahModelGecisi
{
    const string PrefabKlasoru = "Assets/Prefab/Weapons/";
    const string GeciciKlasor = "Assets/Prefab/_ModelGecisiGecici/";
    static readonly string[] Silahlar = { "FPS-AK47", "Magnum", "Sniper", "Pompalı" };
    static readonly StringBuilder rapor = new StringBuilder();

    static void L(string s) { rapor.AppendLine(s); Debug.Log("[SilahModelGecisi] " + s); }
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    static string ProfilKlasoru(string profil) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "_Yedek_SilahModelleri", profil));

    [MenuItem("Oyun/Silah/Model: orijinale (varsayilan) gec")]
    public static void VarsayilanaGec() { Calistir("Varsayilan"); }

    [MenuItem("Oyun/Silah/Model: ozel tasarima gec")]
    public static void OzeleGec() { Calistir("Ozel"); }

    [MenuItem("Oyun/Silah/Model: hangisi acik? (denetle)")]
    public static void Denetle()
    {
        rapor.Clear();
        foreach (string profil in new[] { "Varsayilan", "Ozel" })
        {
            int fark = 0;
            foreach (string silah in Silahlar) fark += Uygula(silah, profil, false);
            L($"profil {profil}: model farki {fark}" + (fark == 0 ? "  <-- ACIK" : ""));
        }
        EditorUtility.DisplayDialog("Silah modeli", rapor.ToString(), "Tamam");
    }

    // batch: -sgProfil Varsayilan|Ozel [-sgSadeceDenetle 1] -sgOut <klasor>
    public static void GecBatch()
    {
        string cikti = Arg("-sgOut") ?? "E:/ptz_out/modelgecisi";
        Directory.CreateDirectory(cikti);
        try
        {
            string profil = Arg("-sgProfil") ?? "Varsayilan";
            rapor.Clear();
            if (Arg("-sgSadeceDenetle") == "1")
                foreach (string p in new[] { "Varsayilan", "Ozel" })
                {
                    int f = 0;
                    foreach (string s in Silahlar) f += Uygula(s, p, false);
                    L($"profil {p}: model farki {f}");
                }
            else Calistir(profil);
            File.WriteAllText(Path.Combine(cikti, "model_gecisi.txt"), rapor.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + rapor, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static void Calistir(string profil)
    {
        rapor.Clear();
        foreach (string silah in Silahlar) Uygula(silah, profil, true);
        // geçişten sonra profille birebir aynı mı
        int kalan = 0;
        foreach (string silah in Silahlar) kalan += Uygula(silah, profil, false);
        L($"{profil}: gecis sonrasi model farki {kalan} (0 olmali)");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // referans profildeki model durumunu silah prefab'ına uygular (uygula=false: sadece farkları sayar). Dönüş: kalan / bulunan fark sayısı
    static int Uygula(string silah, string profil, bool uygula)
    {
        string kaynak = Path.Combine(ProfilKlasoru(profil), silah + ".prefab");
        if (!File.Exists(kaynak)) { L($"{silah}: profil dosyasi yok: {kaynak}"); return 0; }
        Directory.CreateDirectory(GeciciKlasor);
        string gecici = GeciciKlasor + silah + "_" + profil + ".prefab";
        File.Copy(kaynak, gecici, true);
        AssetDatabase.ImportAsset(gecici, ImportAssetOptions.ForceSynchronousImport);
        string hedefYol = PrefabKlasoru + silah + ".prefab";
        GameObject hedef = PrefabUtility.LoadPrefabContents(hedefYol);
        GameObject referans = PrefabUtility.LoadPrefabContents(gecici);
        int fark = 0;
        try
        {
            fark = Esitle(silah, hedef, referans, uygula);
            if (uygula && fark > 0) PrefabUtility.SaveAsPrefabAsset(hedef, hedefYol);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hedef);
            PrefabUtility.UnloadPrefabContents(referans);
            AssetDatabase.DeleteAsset(gecici);
            if (!Directory.EnumerateFileSystemEntries(GeciciKlasor.TrimEnd('/')).Any(f => !f.EndsWith(".meta"))) AssetDatabase.DeleteAsset(GeciciKlasor.TrimEnd('/'));
        }
        L($"{silah} [{profil}]: {(uygula ? "uygulandi" : "denetlendi")}, fark {fark}");
        return fark;
    }

    static string Yol(Transform t, Transform kok)
    {
        var l = new List<string>();
        for (var x = t; x != null && x != kok; x = x.parent) l.Add(x.name);
        l.Reverse();
        return string.Join("/", l);
    }

    static Dictionary<string, Transform> Harita(GameObject kok)
    {
        var d = new Dictionary<string, Transform>();
        foreach (var t in kok.GetComponentsInChildren<Transform>(true))
        {
            string y = Yol(t, kok.transform);
            int n = 1; string k = y;
            while (d.ContainsKey(k)) k = y + "#" + (++n);
            d[k] = t;
        }
        return d;
    }

    static bool SadeceModelParcasi(Transform t)
    {
        // tasarimin ekledigi / kaldirdigi dugumler yalniz Transform + MeshFilter + MeshRenderer tasir
        foreach (var c in t.GetComponents<Component>()) if (c != null && !(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer)) return false;
        return t.childCount == 0;
    }

    static bool NoktaMi(string ad) { ad = ad.Trim(); return ad.EndsWith("MuzzleEfekt") || ad.EndsWith("KovanPoint"); }

    static int Esitle(string silah, GameObject hedef, GameObject referans, bool uygula)
    {
        int fark = 0;
        var hh = Harita(hedef); var hr = Harita(referans);
        // 1) hedefte olup referansta olmayan model dugumleri (derinden yuzeye): sil
        foreach (var k in hh.Keys.Where(k => !hr.ContainsKey(k)).OrderByDescending(k => k.Count(c => c == '/')).ToList())
        {
            var t = hh[k];
            if (!SadeceModelParcasi(t)) { L($"  {silah}: {k} referansta yok ama model parcasi degil, dokunulmadi"); continue; }
            fark++;
            if (uygula) { L($"  {silah}: dugum silindi {k}"); Object.DestroyImmediate(t.gameObject); }
        }
        if (uygula) hh = Harita(hedef);
        // 2) referansta olup hedefte olmayan dugumler: olustur (ust yol hedefte olmali, yuzeye dogru)
        foreach (var k in hr.Keys.Where(k => !hh.ContainsKey(k)).OrderBy(k => k.Count(c => c == '/')).ToList())
        {
            var r = hr[k];
            if (!SadeceModelParcasi(r)) { L($"  {silah}: {k} hedefte yok ama model parcasi degil, olusturulmadi"); continue; }
            string ustYol = k.Contains("/") ? k.Substring(0, k.LastIndexOf('/')) : "";
            Transform ust = ustYol == "" ? hedef.transform : (hh.TryGetValue(ustYol, out var u) ? u : null);
            if (ust == null) { L($"  {silah}: {k} icin ust dugum yok"); continue; }
            fark++;
            if (!uygula) continue;
            var go = new GameObject(r.name) { layer = r.gameObject.layer };
            go.transform.SetParent(ust, false);
            go.transform.localPosition = r.localPosition; go.transform.localRotation = r.localRotation; go.transform.localScale = r.localScale;
            hh[k] = go.transform;
            L($"  {silah}: dugum olusturuldu {k}");
        }
        if (uygula) hh = Harita(hedef);
        // 3) ortak dugumlerde mesh / malzeme / renderer; 4) namlu ve kovan noktalari
        foreach (var k in hr.Keys)
        {
            if (!hh.TryGetValue(k, out var a)) continue;
            var b = hr[k];
            if (a.GetComponent<SkinnedMeshRenderer>() != null || b.GetComponent<SkinnedMeshRenderer>() != null) continue;   // eller / kollar (eldiven) olduğu gibi
            fark += MeshEsitle(silah, k, hedef, a, b, uygula);
            if (NoktaMi(a.name))
            {
                bool f = (a.localPosition - b.localPosition).sqrMagnitude > 1e-10f || Quaternion.Angle(a.localRotation, b.localRotation) > 0.01f || (a.localScale - b.localScale).sqrMagnitude > 1e-10f;
                if (f)
                {
                    fark++;
                    if (uygula) { a.localPosition = b.localPosition; a.localRotation = b.localRotation; a.localScale = b.localScale; L($"  {silah}: nokta yeri {k}"); }
                }
            }
        }
        return fark;
    }

    static int MeshEsitle(string silah, string yol, GameObject kok, Transform a, Transform b, bool uygula)
    {
        var mfB = b.GetComponent<MeshFilter>(); var mrB = b.GetComponent<MeshRenderer>();
        var mfA = a.GetComponent<MeshFilter>(); var mrA = a.GetComponent<MeshRenderer>();
        int fark = 0;
        if (mfB == null && mrB == null)
        {
            if (mrA != null) { fark++; if (uygula) Object.DestroyImmediate(mrA); }
            if (mfA != null) { fark++; if (uygula) Object.DestroyImmediate(mfA); }
            return fark;
        }
        if (mfB != null && mfA == null) { fark++; if (uygula) mfA = BilesenGeri<MeshFilter>(kok, a); }
        if (mrB != null && mrA == null) { fark++; if (uygula) mrA = BilesenGeri<MeshRenderer>(kok, a); }
        if (mfB != null && (mfA == null || mfA.sharedMesh != mfB.sharedMesh)) { fark++; if (uygula && mfA != null) mfA.sharedMesh = mfB.sharedMesh; }
        if (mrB != null)
        {
            bool f = mrA == null || mrA.enabled != mrB.enabled || mrA.shadowCastingMode != mrB.shadowCastingMode || mrA.receiveShadows != mrB.receiveShadows
                     || !mrA.sharedMaterials.SequenceEqual(mrB.sharedMaterials);
            if (f)
            {
                fark++;
                if (uygula && mrA != null)
                {
                    mrA.sharedMaterials = mrB.sharedMaterials; mrA.enabled = mrB.enabled;
                    mrA.shadowCastingMode = mrB.shadowCastingMode; mrA.receiveShadows = mrB.receiveShadows;
                }
            }
        }
        if (uygula && fark > 0) L($"  {silah}: mesh / malzeme {yol}");
        return fark;
    }

    // prefab icindeki bir dugumden tasarimin kaldirdigi bilesen: once geri al (kaldirma kaydini sil), yoksa yenisini ekle
    static T BilesenGeri<T>(GameObject kok, Transform dugum) where T : Component
    {
        foreach (var t in kok.GetComponentsInChildren<Transform>(true))
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
            foreach (var rc in PrefabUtility.GetRemovedComponents(t.gameObject))
            {
                if (rc.containingInstanceGameObject == dugum.gameObject && rc.assetComponent is T)
                {
                    rc.Revert(InteractionMode.AutomatedAction);
                    var geri = dugum.GetComponent<T>();
                    if (geri != null) return geri;
                }
            }
        }
        return dugum.gameObject.AddComponent<T>();
    }
}
