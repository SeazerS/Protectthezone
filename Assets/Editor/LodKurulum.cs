using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// iki harita icin LOD kurulumu (Oyun > Optimizasyon > LOD kur); tekrar calistirmak zararsiz (LODGroup'lu nesneyi atlar)
//  - agir statik mesh (>= AgirUcgen): LOD1 %45, LOD2 %18 sadelestirilmis mesh (Prefab/Harita/LOD) + LODGroup
//  - bitki: sadece uzakta gizlenir (sadelestirme kartlari bozar)
//  - kucuk esya (<= 1 m): sadece cok uzakta gizlenir
//  - hicbir script'in yonetmedigi sus isigi: UzakIsik (uzakta soner)
//  Bir script'in referans verdigi renderer'lara (lamba ampulu, isaret...) dokunmaz. Sonra occlusion yeniden hesaplanir.
public static class LodKurulum
{
    const int AgirUcgen = 2500;
    const float Lod1Kalite = 0.45f, Lod2Kalite = 0.18f;
    const string LodKlasor = "Assets/Prefab/Harita/LOD";
    static readonly string[] Sahneler = { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" };
    static readonly string[] BitkiAdlari = { "grass", "weed", "nettle", "shrub", "plant", "bush", "hedge", "flower", "tree_" };

    static readonly Dictionary<Mesh, (Mesh l1, Mesh l2)> uretilen = new Dictionary<Mesh, (Mesh, Mesh)>();
    static readonly StringBuilder sb = new StringBuilder();

    [MenuItem("Oyun/Optimizasyon/LOD kur (iki harita)")]
    public static void Menu()
    {
        if (!EditorUtility.DisplayDialog("LOD kurulumu", "Iki harita sahnesine LOD gruplari eklenecek, sahneler kaydedilecek ve occlusion yeniden hesaplanacak (birkac dakika).", "Kur", "Vazgec")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        sb.Clear();
        uretilen.Clear();
        Hepsi(false);
        Debug.Log("[LOD]\n" + sb);
    }

    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-lkOut");
        string cikti = i0 >= 0 && i0 + 1 < a.Length ? a[i0 + 1] : "lod_kurulum.txt";
        try { Hepsi(Array.IndexOf(a, "-lkProva") >= 0); }
        catch (Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }

    static void Hepsi(bool prova)
    {
        if (!AssetDatabase.IsValidFolder(LodKlasor)) AssetDatabase.CreateFolder("Assets/Prefab/Harita", "LOD");
        foreach (string yol in Sahneler) Sahne(yol, prova);
    }

    static int Ucgen(Mesh m)
    {
        int n = 0;
        for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3;
        return n;
    }

    static bool Bitki(string ad)
    {
        string k = ad.ToLowerInvariant();
        return BitkiAdlari.Any(b => k.Contains(b));
    }

    static void Sahne(string yol, bool prova)
    {
        var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
        sb.AppendLine("== " + yol);
        var hepsi = sahne.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();

        // baska bir bilesenin referans verdigi renderer / nesneler (lamba ampulu, isaret, kutu...)
        var referansli = new HashSet<UnityEngine.Object>();
        foreach (var g in hepsi)
            foreach (var c in g.GetComponents<Component>())
            {
                if (c == null || c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is LODGroup) continue;
                var so = new SerializedObject(c);
                var it = so.GetIterator();
                bool ilk = true;
                while (it.Next(ilk))
                {
                    ilk = false;
                    // her bilesen kendi nesnesine m_GameObject ile bagli: o referans sayilmaz
                    if (it.propertyPath == "m_GameObject" || it.propertyPath == "m_Script") continue;
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null) referansli.Add(it.objectReferenceValue);
                }
            }

        int agir = 0, bitki = 0, kucuk = 0, atlanan = 0, sadelesmeyen = 0;
        long ucgenOnce = 0, ucgenLod1 = 0;
        var adaylar = hepsi.Where(g => g.activeInHierarchy).SelectMany(g => g.GetComponents<MeshRenderer>()).Where(r => r.enabled).ToList();
        foreach (var r in adaylar)
        {
            var go = r.gameObject;
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if ((GameObjectUtility.GetStaticEditorFlags(go) & StaticEditorFlags.BatchingStatic) == 0) continue;
            if (go.GetComponentInParent<LODGroup>(true) != null) continue;
            if (go.GetComponentInParent<Canvas>(true) != null) continue;
            if (referansli.Contains(r) || referansli.Contains(go) || referansli.Contains(mf)) { atlanan++; continue; }

            Mesh m = mf.sharedMesh;
            int u = Ucgen(m);
            Vector3 boyut = r.bounds.size;
            float enBuyuk = Mathf.Max(boyut.x, boyut.y, boyut.z);

            if (Bitki(m.name) || Bitki(go.name))
            {
                // bitki: uzakta gizle (Ultra lodBias 2 ile 1 m bitki ~90 m'de)
                if (!prova) LodGrubu(go, new[] { new LOD(0.02f, new Renderer[] { r }) });
                bitki++;
                continue;
            }
            if (u >= AgirUcgen)
            {
                if (!uretilen.TryGetValue(m, out var lod)) { lod = prova ? (null, null) : Uret(m); uretilen[m] = lod; }
                if (prova) { agir++; ucgenOnce += u; continue; }
                if (lod.l1 == null)
                {
                    // sadelesmedi (hep dikis / sert kenar): en azindan cok uzakta gizle
                    LodGrubu(go, new[] { new LOD(0.006f, new Renderer[] { r }) });
                    sadelesmeyen++;
                    continue;
                }
                var c1 = Cocuk(r, lod.l1, "LOD1");
                var c2 = lod.l2 != null ? Cocuk(r, lod.l2, "LOD2") : null;
                var lodlar = new List<LOD> { new LOD(0.20f, new Renderer[] { r }) };
                if (c2 != null) { lodlar.Add(new LOD(0.07f, new Renderer[] { c1 })); lodlar.Add(new LOD(0.006f, new Renderer[] { c2 })); }
                else lodlar.Add(new LOD(0.006f, new Renderer[] { c1 }));
                LodGrubu(go, lodlar.ToArray());
                agir++; ucgenOnce += u; ucgenLod1 += Ucgen(lod.l1);
                continue;
            }
            if (enBuyuk <= 1.0f)
            {
                // kucuk esya: cok uzakta gizle (Ultra'da 0.5 m esya ~70 m, High'da ~35 m)
                if (!prova) LodGrubu(go, new[] { new LOD(0.012f, new Renderer[] { r }) });
                kucuk++;
            }
        }

        // sus isiklari: hicbir script'in yonetmedigi noktasal/spot isik -> UzakIsik (uzakta soner)
        int susIsik = 0;
        foreach (var l in hepsi.SelectMany(g => g.GetComponents<Light>()))
        {
            if (l.type == LightType.Directional || referansli.Contains(l) || referansli.Contains(l.gameObject)) continue;
            // URP her isiga UniversalAdditionalLightData ekliyor: o script sayilmaz
            if (l.GetComponents<MonoBehaviour>().Any(mb => mb != null && !(mb is UnityEngine.Rendering.Universal.UniversalAdditionalLightData))) continue;
            if (l.GetComponentInParent<SokakLambasi>(true) != null || l.GetComponentInParent<SavunmaNoktasi>(true) != null) continue;
            if (!prova) l.gameObject.AddComponent<UzakIsik>();
            susIsik++;
            sb.AppendLine($"    sus isigi: {(l.transform.parent != null ? l.transform.parent.name + "/" : "")}{l.name} menzil {l.range:F0}");
        }

        sb.AppendLine($"  agir (LOD1/LOD2) {agir} renderer, ucgen {ucgenOnce / 1000} K -> LOD1 {ucgenLod1 / 1000} K; sadelesmeyen (sadece uzakta gizli) {sadelesmeyen}");
        sb.AppendLine($"  bitki (uzakta gizlenir) {bitki}, kucuk esya (uzakta gizlenir) {kucuk}, referansli atlanan {atlanan}, sus isigi (UzakIsik) {susIsik}");
        if (prova) return;

        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool ok = StaticOcclusionCulling.Compute();
        sb.AppendLine($"  occlusion yeniden: {ok} ({sw.Elapsed.TotalSeconds:F0} sn)");
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();
    }

    static (Mesh, Mesh) Uret(Mesh kaynak)
    {
        string kaynakYol = AssetDatabase.GetAssetPath(kaynak);
        string kok = Path.GetFileNameWithoutExtension(kaynakYol) + "_" + kaynak.name;
        foreach (char c in Path.GetInvalidFileNameChars()) kok = kok.Replace(c, '_');
        kok = kok.Replace(' ', '_');
        int u0 = Ucgen(kaynak);
        Mesh Tek(float kalite, string ek, int onceki)
        {
            // LOD1 yakinda goruluyor: kosegenin %0.5'i; LOD2 cok uzakta: %1.5
            Mesh m = MeshSadelestir.Sadelestir(kaynak, kalite, ek == "LOD1" ? 0.005f : 0.015f);
            if (m == null) return null;
            int u = Ucgen(m);
            // anlamli kuculmediyse kullanma
            if (u > onceki * 0.8f) { sb.AppendLine($"    {kok}: {ek} kuculmedi ({u0} -> {u})"); return null; }
            // sekil bozulduysa (kutu daraldi / yuzler ters dondu) kullanma
            MeshSadelestir.Denetle(kaynak, m, out float kutu, out float ters);
            if (kutu < 0.98f || ters > 0.01f) { sb.AppendLine($"    {kok}: {ek} REDDEDILDI (kutu %{kutu * 100f:F1}, ters yuz %{ters * 100f:F1})"); return null; }
            m.name = kok + "_" + ek;
            MeshUtility.Optimize(m);
            string yol = LodKlasor + "/" + kok + "_" + ek + ".asset";
            AssetDatabase.DeleteAsset(yol);
            AssetDatabase.CreateAsset(m, yol);
            sb.AppendLine($"    {kok}: {u0} -> {ek} {u} ucgen (kutu %{kutu * 100f:F1}, ters yuz %{ters * 100f:F2})");
            return m;
        }
        Mesh l1 = Tek(Lod1Kalite, "LOD1", u0);
        // FBX'te elle yapılmış LOD varsa (Poly Haven: ad_LOD0 / ad_LOD1...) en uzak seviye o olsun
        Mesh hazir = HazirLod(kaynak, l1 != null ? Ucgen(l1) : u0);
        if (hazir != null)
        {
            sb.AppendLine($"    {kok}: LOD2 = FBX'teki {hazir.name} ({Ucgen(hazir)} ucgen)");
            return l1 != null ? (l1, hazir) : (hazir, null);
        }
        Mesh l2 = l1 != null ? Tek(Lod2Kalite, "LOD2", Ucgen(l1)) : null;
        return (l1, l2);
    }

    // ayni FBX'te "<ad>_LOD0" icin "<ad>_LOD1.." mesh'i: ust sinirin %60'indan az ucgenli ilk seviye
    static Mesh HazirLod(Mesh kaynak, int ustSinir)
    {
        if (!kaynak.name.EndsWith("_LOD0")) return null;
        string kok = kaynak.name.Substring(0, kaynak.name.Length - 5);
        var hepsi = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(kaynak)).OfType<Mesh>().ToList();
        for (int i = 1; i <= 6; i++)
        {
            var m = hepsi.FirstOrDefault(x => x.name == kok + "_LOD" + i);
            if (m != null && m.subMeshCount == kaynak.subMeshCount && Ucgen(m) <= ustSinir * 0.6f) return m;
        }
        return null;
    }

    static Renderer Cocuk(MeshRenderer r, Mesh mesh, string ad)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(r.transform, false);
        g.layer = r.gameObject.layer;
        GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(r.gameObject));
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var cr = g.AddComponent<MeshRenderer>();
        cr.sharedMaterials = r.sharedMaterials;
        cr.shadowCastingMode = r.shadowCastingMode;
        cr.receiveShadows = r.receiveShadows;
        cr.lightProbeUsage = r.lightProbeUsage;
        cr.reflectionProbeUsage = r.reflectionProbeUsage;
        cr.motionVectorGenerationMode = r.motionVectorGenerationMode;
        cr.allowOcclusionWhenDynamic = r.allowOcclusionWhenDynamic;
        cr.renderingLayerMask = r.renderingLayerMask;
        return cr;
    }

    static void LodGrubu(GameObject go, LOD[] lodlar)
    {
        var lg = go.AddComponent<LODGroup>();
        lg.fadeMode = LODFadeMode.None;
        lg.SetLODs(lodlar);
        lg.RecalculateBounds();
    }
}
