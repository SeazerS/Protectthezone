using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Şehir haritasının saldırı noktası (AttackPoint.prefab): dev yeşil dolap yerine trafo + iki dağıtım dolabı, hepsi kodla
public static class TrafoKurulum
{
    const string PrefabYolu = "Assets/Prefab/Other/AttackPoint.prefab";
    const string MeshKlasor = "Assets/Prefab/Harita/Trafo";
    const string MatKlasor = "Assets/Material/Trafo";
    const string DokuKlasor = "Assets/Material/Texture/Trafo";
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string BetonMalzeme = "Assets/Material/Karantina/Zemin/concrete_floor_worn_001.mat";

    // malzeme sırası (alt mesh numarası)
    const int BOYA = 0, KOYU = 1, DOLAP = 2, PORSELEN = 3, PIRINC = 4, KABLO = 5, ETIKET = 6, BETON = 7, LED_Y = 8, LED_K = 9, CAM = 10;

    // ön yüz eski dolabınkiyle aynı yerde (zombiler aynı yere gelsin)
    const float On = 0.49f, Arka = -1.0f;
    static readonly float[] HvX = { -0.45f, 0f, 0.45f }, LvX = { -0.54f, -0.18f, 0.18f, 0.54f };
    const float HvZ = -0.40f, LvZ = 0.06f, KapakUst = 1.72f;
    const float OgUst = 2.07f, AgUst = 1.95f;

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Trafo] " + s); }

    [MenuItem("Oyun/Harita/Sehir trafosunu kur")]
    public static void Menu()
    {
        log.Clear();
        Kur();
        EditorUtility.DisplayDialog("Trafo", log.ToString(), "Tamam");
    }

    // -trafoOut <log dosyasi>
    public static void Batch()
    {
        log.Clear();
        try { Kur(); }
        catch (Exception e) { L("HATA " + e); }
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-trafoOut");
        if (i >= 0 && i + 1 < a.Length) File.WriteAllText(a[i + 1], log.ToString());
        EditorApplication.Exit(0);
    }

    static void Kur()
    {
        foreach (var k in new[] { MeshKlasor, MatKlasor, DokuKlasor })
            if (!AssetDatabase.IsValidFolder(k)) Directory.CreateDirectory(k);
        AssetDatabase.Refresh();

        float g = ZeminOlc();
        var mats = Malzemeler();

        var parcalar = new List<(string ad, Mesh mesh, int[] mat, YuzeySesi.Tur ses)>();
        var y = new Yapici(); TrafoGovde(y, g); parcalar.Add(("Trafo_Govde", MeshKaydet(y, "Trafo_Govde", out var m1), m1, YuzeySesi.Tur.Metal));
        y = new Yapici(); Izolatorler(y, g); parcalar.Add(("Trafo_Izolator", MeshKaydet(y, "Trafo_Izolator", out var m2), m2, YuzeySesi.Tur.Metal));
        y = new Yapici(); Kablolar(y, g); parcalar.Add(("Trafo_Kablo", MeshKaydet(y, "Trafo_Kablo", out var m3), m3, YuzeySesi.Tur.Plastik));
        y = new Yapici(); Dolap(y, g, 1.32f, 2.48f, OgUst, true); parcalar.Add(("Dolap_OG", MeshKaydet(y, "Trafo_DolapOG", out var m4), m4, YuzeySesi.Tur.Metal));
        y = new Yapici(); Dolap(y, g, -2.48f, -1.32f, AgUst, false); parcalar.Add(("Dolap_AG", MeshKaydet(y, "Trafo_DolapAG", out var m5), m5, YuzeySesi.Tur.Metal));
        y = new Yapici { uvOlcek = 1f / 2.5f }; y.Kutu(BETON, new Vector3(0f, g + 0.02f, -0.255f), new Vector3(7.2f, 0.20f, 3.65f), 0.025f);
        parcalar.Add(("Beton", MeshKaydet(y, "Trafo_Beton", out var m6), m6, YuzeySesi.Tur.Beton));

        var kok = PrefabUtility.LoadPrefabContents(PrefabYolu);
        try
        {
            foreach (var ad in new[] { "g ElectricalBox", "Trafo" })
            {
                var eski = kok.transform.Find(ad);
                if (eski != null) Object.DestroyImmediate(eski.gameObject);
            }
            var trafo = new GameObject("Trafo").transform;
            trafo.SetParent(kok.transform, false);
            Renderer govde = null;
            int ucgen = 0;
            foreach (var (ad, mesh, mat, ses) in parcalar)
            {
                var go = new GameObject(ad);
                go.transform.SetParent(trafo, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mat.Select(i => mats[i]).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                go.AddComponent<YuzeySesi>().tur = ses;
                if (ad == "Trafo_Govde") govde = r;
                ucgen += mesh.triangles.Length / 3;
            }
            L($"parca {parcalar.Count}, ucgen {ucgen}");

            // katı çarpıştırıcılar (oyuncu içinden geçmesin, mermi değsin)
            Kutu(trafo, "Carpisma_Trafo", new Vector3(0f, g + 0.92f, -0.255f), new Vector3(2.24f, 1.60f, 1.49f), false, YuzeySesi.Tur.Metal);
            Kutu(trafo, "Carpisma_OG", new Vector3(1.90f, g + (0.12f + OgUst) * 0.5f, -0.015f), new Vector3(1.22f, OgUst - 0.12f, 0.69f), false, YuzeySesi.Tur.Metal);
            Kutu(trafo, "Carpisma_AG", new Vector3(-1.90f, g + (0.12f + AgUst) * 0.5f, -0.015f), new Vector3(1.22f, AgUst - 0.12f, 0.69f), false, YuzeySesi.Tur.Metal);
            Kutu(trafo, "Carpisma_Beton", new Vector3(0f, g + 0.02f, -0.255f), new Vector3(7.2f, 0.20f, 3.65f), false, YuzeySesi.Tur.Beton);
            // zombilerin yüzey bulduğu, lamba / şerit / işaretin baktığı sınır: tetikleyici, mermi geçer
            var sinir = Kutu(trafo, "GovdeSiniri", new Vector3(0f, g + 0.92f, (On + Arka) * 0.5f), new Vector3(5.0f, 1.60f, On - Arka), true, null);

            var lamba = new GameObject("LambaNoktasi").transform;
            lamba.SetParent(trafo, false);
            lamba.localPosition = new Vector3(1.90f, g + OgUst, -0.015f);

            var sn = kok.GetComponent<SavunmaNoktasi>();
            sn.govde = govde;
            sn.govdeCarpistirici = sinir;
            sn.lambaNoktasi = lamba;
            sn.zeminPayi = 0.9f;

            // zombiyi fark eden kök tetikleyici: önde biraz daha erken
            var bc = kok.GetComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.51f, -0.20f);
            bc.size = new Vector3(5.9f, 5.37f, 2.0f);

            PrefabUtility.SaveAsPrefabAsset(kok, PrefabYolu);
            L("prefab kaydedildi: " + PrefabYolu);
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); }
        AssetDatabase.SaveAssets();
    }

    static BoxCollider Kutu(Transform ebeveyn, string ad, Vector3 merkez, Vector3 boyut, bool tetik, YuzeySesi.Tur? ses)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = merkez;
        bc.size = boyut;
        bc.isTrigger = tetik;
        if (ses.HasValue) go.AddComponent<YuzeySesi>().tur = ses.Value;
        return bc;
    }

    // iki örnekte de zemin aynı yükseklikte mi; prefab kökünden zemine fark
    static float ZeminOlc()
    {
        Scene sahne = SceneManager.GetSceneByPath(SahneYolu);
        bool actim = false;
        if (!sahne.isLoaded) { sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Additive); actim = true; }
        var farklar = new List<float>();
        Physics.SyncTransforms();
        try
        {
            foreach (var sn in Object.FindObjectsOfType<SavunmaNoktasi>(true))
            {
                if (sn.gameObject.scene != sahne) continue;
                var hepsi = new List<float>();
                for (float dx = -3.4f; dx <= 3.41f; dx += 0.85f)
                    for (float dz = -1.9f; dz <= 1.41f; dz += 0.55f)
                    {
                        Vector3 p = sn.transform.TransformPoint(new Vector3(dx, 3f, dz));
                        foreach (var h in Physics.RaycastAll(p, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                        {
                            if (h.collider.transform.IsChildOf(sn.transform)) continue;
                            hepsi.Add(h.point.y - sn.transform.position.y);
                            break;
                        }
                    }
                hepsi.Sort();
                if (hepsi.Count == 0) continue;
                float orta = hepsi[hepsi.Count / 2];
                L($"{sn.name}: zemin farki orta {orta:F3} en az {hepsi[0]:F3} en cok {hepsi[hepsi.Count - 1]:F3} ({hepsi.Count} nokta)");
                farklar.Add(orta);
            }
        }
        finally { if (actim) EditorSceneManager.CloseScene(sahne, true); }
        if (farklar.Count == 0) { L("UYARI: zemin olculemedi, -0.81 kullanildi"); return -0.81f; }
        return farklar.Average();
    }

    // ------------------------------------------------------------------ malzemeler
    static Material[] Malzemeler()
    {
        var d = Doku("trafo_boya_d.png", false, true, TextureWrapMode.Repeat);
        var n = Doku("trafo_boya_n.png", true, false, TextureWrapMode.Repeat);
        var ms = Doku("trafo_boya_ms.png", false, false, TextureWrapMode.Repeat);
        var et = Doku("trafo_etiket.png", false, true, TextureWrapMode.Clamp);
        var beton = AssetDatabase.LoadAssetAtPath<Material>(BetonMalzeme);
        var m = new Material[11];
        m[BOYA] = Malzeme("Trafo_Boya", new Color(0.60f, 0.66f, 0.61f), 1f, 0f, d, n, ms);
        m[KOYU] = Malzeme("Trafo_Koyu", new Color(0.24f, 0.25f, 0.26f), 1f, 0f, d, n, ms);
        m[DOLAP] = Malzeme("Trafo_Dolap", new Color(0.80f, 0.80f, 0.76f), 1f, 0f, d, n, ms);
        m[PORSELEN] = Malzeme("Trafo_Porselen", new Color(0.33f, 0.14f, 0.06f), 0.86f, 0f);
        m[PIRINC] = Malzeme("Trafo_Pirinc", new Color(0.78f, 0.58f, 0.30f), 0.55f, 1f);
        m[KABLO] = Malzeme("Trafo_Kablo", new Color(0.035f, 0.035f, 0.035f), 0.32f, 0f);
        m[ETIKET] = Malzeme("Trafo_Etiket", Color.white, 0.32f, 0f, et);
        m[BETON] = beton != null
            ? Malzeme("Trafo_Beton", Color.white, 1f, 1f, (Texture2D)beton.GetTexture("_BaseMap"), (Texture2D)beton.GetTexture("_BumpMap"), (Texture2D)beton.GetTexture("_MetallicGlossMap"))
            : Malzeme("Trafo_Beton", new Color(0.55f, 0.55f, 0.53f), 0.2f, 0f);
        m[LED_Y] = Malzeme("Trafo_LedYesil", new Color(0.1f, 0.5f, 0.15f), 0.8f, 0f, isima: new Color(0.15f, 1f, 0.25f) * 2.2f);
        m[LED_K] = Malzeme("Trafo_LedKirmizi", new Color(0.5f, 0.06f, 0.04f), 0.8f, 0f, isima: new Color(1f, 0.12f, 0.06f) * 2.2f);
        m[CAM] = Malzeme("Trafo_Cam", new Color(0.05f, 0.065f, 0.07f), 0.95f, 0f);
        return m;
    }

    static Texture2D Doku(string ad, bool normal, bool srgb, TextureWrapMode sarma)
    {
        string yol = DokuKlasor + "/" + ad;
        var ti = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (ti == null) throw new Exception("Doku yok: " + yol);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (!normal) ti.sRGBTexture = srgb;
        ti.alphaSource = ad.EndsWith("_ms.png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.maxTextureSize = 1024;
        ti.mipmapEnabled = true;
        ti.anisoLevel = 4;
        ti.wrapMode = sarma;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Malzeme(string ad, Color renk, float puruz, float metal, Texture2D d = null, Texture2D nrm = null, Texture2D ms = null, Color? isima = null)
    {
        string yol = MatKlasor + "/" + ad + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh;
        m.SetColor("_BaseColor", renk);
        m.SetTexture("_BaseMap", d);
        m.SetTexture("_BumpMap", nrm);
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_MetallicGlossMap", ms);
        m.SetFloat("_Smoothness", puruz);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetColor("_EmissionColor", isima ?? Color.black);
        m.globalIlluminationFlags = isima.HasValue ? MaterialGlobalIlluminationFlags.None : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        if (isima.HasValue) m.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh MeshKaydet(Yapici y, string ad, out int[] mat)
    {
        var yeni = y.Mesh(ad, out mat);
        string yol = MeshKlasor + "/" + ad + ".asset";
        var eski = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        if (eski == null) { AssetDatabase.CreateAsset(yeni, yol); return yeni; }
        // GUID kalsın
        EditorUtility.CopySerialized(yeni, eski);
        eski.name = ad;
        EditorUtility.SetDirty(eski);
        Object.DestroyImmediate(yeni);
        return eski;
    }

    // ------------------------------------------------------------------ trafo gövdesi
    static void TrafoGovde(Yapici y, float g)
    {
        float zc = -0.255f;
        foreach (float z in new[] { 0.25f, -0.76f })
            y.Kutu(KOYU, new Vector3(0f, g + 0.18f, z), new Vector3(2.5f, 0.12f, 0.12f), 0.01f);
        y.Kutu(KOYU, new Vector3(0f, g + 0.28f, zc), new Vector3(2.2f, 0.08f, 1.49f), 0.01f);
        y.Kutu(BOYA, new Vector3(0f, g + 0.97f, zc), new Vector3(1.6f, 1.34f, 0.89f), 0.02f);

        // oluklu soğutma kanatları: trafonun asıl silueti
        const float kalin = 0.016f, derin = 0.28f, y0 = 0.34f, y1 = 1.60f;
        float fy = g + (y0 + y1) * 0.5f, fh = y1 - y0;
        for (int i = 0; i < 25; i++)
        {
            float x = -0.72f + i * 0.06f;
            y.Kutu(BOYA, new Vector3(x, fy, 0.19f + derin * 0.5f), new Vector3(kalin, fh, derin), 0.006f);
            y.Kutu(BOYA, new Vector3(x, fy, -0.70f - derin * 0.5f), new Vector3(kalin, fh, derin), 0.006f);
        }
        for (int i = 0; i < 12; i++)
        {
            float z = -0.64f + i * (0.74f / 11f);
            foreach (float sx in new[] { -1f, 1f })
                y.Kutu(BOYA, new Vector3(sx * (0.80f + derin * 0.5f), fy, z), new Vector3(derin, fh, kalin), 0.006f);
        }
        // kanatların üstünü ve altını tutan lamalar
        foreach (float yy in new[] { g + 0.40f, g + 1.54f })
        {
            y.Kutu(BOYA, new Vector3(0f, yy, On - 0.012f), new Vector3(1.48f, 0.035f, 0.024f), 0.004f);
            y.Kutu(BOYA, new Vector3(0f, yy, Arka + 0.012f), new Vector3(1.48f, 0.035f, 0.024f), 0.004f);
        }

        // flanş + kapak + cıvatalar
        y.Kutu(BOYA, new Vector3(0f, g + 1.65f, zc), new Vector3(2.24f, 0.06f, 1.49f), 0.008f);
        y.Kutu(BOYA, new Vector3(0f, g + 1.70f, zc), new Vector3(1.72f, 0.04f, 0.97f), 0.01f);
        var civata = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.014f, 0f), new Vector2(0.014f, 0.011f), new Vector2(0.009f, 0.016f), new Vector2(0f, 0.017f) };
        var noktalar = new List<Vector3>();
        for (int i = 0; i <= 12; i++) { float x = -0.92f + i * (1.84f / 12f); noktalar.Add(new Vector3(x, 0, 0.29f)); noktalar.Add(new Vector3(x, 0, -0.80f)); }
        for (int i = 1; i < 7; i++) { float z = -0.80f + i * (1.09f / 7f); noktalar.Add(new Vector3(-0.92f, 0, z)); noktalar.Add(new Vector3(0.92f, 0, z)); }
        foreach (var p in noktalar) y.Torna(KOYU, new Vector3(p.x, g + 1.68f, p.z), civata, 6);
        // kaldırma kulakları
        foreach (float sx in new[] { -1f, 1f })
            foreach (float z in new[] { 0.40f, -0.91f })
                y.Kutu(BOYA, new Vector3(sx * 1.04f, g + 1.74f, z), new Vector3(0.016f, 0.12f, 0.10f), 0.004f);
        // yağ termometresi
        y.Torna(KOYU, new Vector3(-0.72f, g + KapakUst, 0.17f), new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.05f, 0.035f), new Vector2(0.044f, 0.04f), new Vector2(0f, 0.04f) }, 16);
        // ön yüzde asılı tehlike levhası
        y.Kutu(KOYU, new Vector3(0f, g + 1.47f, On + 0.006f), new Vector3(0.30f, 0.30f, 0.008f), 0.003f);
        y.Dortgen(ETIKET, new Vector3(0f, g + 1.47f, On + 0.0105f), new Vector2(0.28f, 0.28f), Vector3.forward, Vector3.up, new Rect(0f, 0f, 0.5f, 1f));
    }

    // ------------------------------------------------------------------ izolatörler (porselen etekli)
    static List<Vector2> IzolatorProfil(float cekirdek, float etek, float boy, int etekSayisi, float bas)
    {
        var p = new List<Vector2> { new Vector2(cekirdek + 0.006f, bas) };
        float aralik = (boy - 0.04f) / etekSayisi;
        for (int k = 0; k < etekSayisi; k++)
        {
            float y0 = bas + 0.03f + k * aralik;
            p.Add(new Vector2(cekirdek, y0));
            p.Add(new Vector2(etek, y0 - 0.004f));
            p.Add(new Vector2(etek, y0 + 0.006f));
            p.Add(new Vector2(cekirdek, y0 + Mathf.Min(0.03f, aralik * 0.6f)));
        }
        p.Add(new Vector2(cekirdek, bas + boy));
        p.Add(new Vector2(cekirdek * 0.8f, bas + boy + 0.004f));
        return p;
    }

    static void Izolatorler(Yapici y, float g)
    {
        float taban = g + KapakUst;
        foreach (float x in HvX)
        {
            var o = new Vector3(x, taban, HvZ);
            y.Torna(KOYU, o, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.075f, 0.03f), new Vector2(0.052f, 0.036f) }, 20);
            y.Torna(PORSELEN, o, IzolatorProfil(0.042f, 0.082f, 0.44f, 5, 0.034f), 20);
            y.Torna(PIRINC, o, new List<Vector2> { new Vector2(0.03f, 0.47f), new Vector2(0.046f, 0.476f), new Vector2(0.046f, 0.51f), new Vector2(0.03f, 0.516f),
                new Vector2(0.014f, 0.52f), new Vector2(0.014f, 0.60f), new Vector2(0f, 0.605f) }, 16);
        }
        foreach (float x in LvX)
        {
            var o = new Vector3(x, taban, LvZ);
            y.Torna(KOYU, o, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.06f, 0.025f), new Vector2(0.044f, 0.03f) }, 16);
            y.Torna(PORSELEN, o, IzolatorProfil(0.034f, 0.064f, 0.18f, 2, 0.028f), 16);
            y.Torna(PIRINC, o, new List<Vector2> { new Vector2(0.024f, 0.205f), new Vector2(0.024f, 0.30f), new Vector2(0f, 0.305f) }, 12);
            y.Kutu(PIRINC, o + new Vector3(-0.02f, 0.275f, 0f), new Vector3(0.05f, 0.04f, 0.012f), 0.003f);
        }
    }

    // ------------------------------------------------------------------ kablolar
    static void Kablolar(Yapici y, float g)
    {
        float taban = g + KapakUst;
        float[] ogZ = { -0.18f, -0.05f, 0.08f };
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = new Vector3(HvX[i], taban + 0.60f, HvZ);
            Vector3 b = new Vector3(1.32f - 0.05f, g + 1.50f, ogZ[i]);
            y.Boru(KABLO, Yapici.Bezier(a, a + Vector3.up * (0.34f - 0.07f * i), b + Vector3.left * 0.42f + Vector3.up * 0.16f, b, 30), 0.018f, 10);
        }
        float[] agZ = { 0.19f, 0.06f, -0.07f, -0.20f };
        for (int j = 0; j < 4; j++)
        {
            Vector3 a = new Vector3(LvX[j] - 0.045f, taban + 0.275f, LvZ);
            Vector3 b = new Vector3(-1.32f + 0.05f, g + 1.36f, agZ[j]);
            y.Boru(KABLO, Yapici.Bezier(a, a + Vector3.up * (0.10f + 0.06f * j) + Vector3.left * 0.04f, b + Vector3.right * 0.36f + Vector3.up * (0.04f * j), b, 30), 0.022f, 10);
        }
    }

    // ------------------------------------------------------------------ dağıtım dolabı (og: orta gerilim, sağda; ag: alçak gerilim, solda)
    static void Dolap(Yapici y, float g, float x0, float x1, float ust, bool og)
    {
        const float zon = 0.28f, zark = -0.32f;
        float zc = (zon + zark) * 0.5f, d = zon - zark, xc = (x0 + x1) * 0.5f, w = x1 - x0;
        float kapiAlt = 0.26f, kapiUst = ust - 0.11f;

        y.Kutu(KOYU, new Vector3(xc, g + 0.16f, zc), new Vector3(w - 0.04f, 0.08f, d - 0.04f), 0.005f);
        y.Kutu(DOLAP, new Vector3(xc, g + (0.20f + ust - 0.05f) * 0.5f, zc), new Vector3(w, ust - 0.25f, d), 0.012f);
        y.Kutu(DOLAP, new Vector3(xc, g + ust - 0.025f, zc + 0.005f), new Vector3(w + 0.06f, 0.05f, d + 0.09f), 0.012f);

        // kapılar, aradaki boşluk, kollar, menteşeler
        float kx0L = x0 + 0.04f, kx1L = xc - 0.01f, kx0R = xc + 0.01f, kx1R = x1 - 0.04f;
        float ky = g + (kapiAlt + kapiUst) * 0.5f, kh = kapiUst - kapiAlt;
        y.Kutu(DOLAP, new Vector3((kx0L + kx1L) * 0.5f, ky, zon + 0.0075f), new Vector3(kx1L - kx0L, kh, 0.015f), 0.004f);
        y.Kutu(DOLAP, new Vector3((kx0R + kx1R) * 0.5f, ky, zon + 0.0075f), new Vector3(kx1R - kx0R, kh, 0.015f), 0.004f);
        y.Kutu(KOYU, new Vector3(xc, ky, zon + 0.004f), new Vector3(0.02f, kh, 0.008f));
        foreach (float hx in new[] { xc - 0.05f, xc + 0.05f })
        {
            y.Kutu(KOYU, new Vector3(hx, g + 1.08f, zon + 0.018f), new Vector3(0.05f, 0.24f, 0.006f), 0.002f);
            y.Kutu(KOYU, new Vector3(hx, g + 1.08f, zon + 0.036f), new Vector3(0.028f, 0.17f, 0.03f), 0.006f);
        }
        var mentese = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.012f, 0f), new Vector2(0.012f, 0.08f), new Vector2(0f, 0.08f) };
        foreach (float mx in new[] { x0 + 0.035f, x1 - 0.035f })
            foreach (float my in new[] { 0.42f, (kapiAlt + kapiUst) * 0.5f - 0.04f, kapiUst - 0.16f })
                y.Torna(KOYU, new Vector3(mx, g + my, zon + 0.016f), mentese, 8);

        // panjurlar
        Panjur(y, kx0L, kx1L, g + 0.36f, g + 0.66f, zon + 0.015f);
        Panjur(y, kx0R, kx1R, g + 0.36f, g + 0.66f, zon + 0.015f);
        if (og)
        {
            Panjur(y, kx0L, kx1L, g + kapiUst - 0.42f, g + kapiUst - 0.16f, zon + 0.015f);
            Panjur(y, kx0R, kx1R, g + kapiUst - 0.42f, g + kapiUst - 0.16f, zon + 0.015f);
        }

        float yuz = zon + 0.015f;
        if (og)
        {
            Levha(y, new Vector3((kx0R + kx1R) * 0.5f, g + 1.30f, yuz), 0.30f);
            // durum lambaları
            float lx = (kx0L + kx1L) * 0.5f;
            y.Kutu(KOYU, new Vector3(lx, g + 1.40f, yuz + 0.004f), new Vector3(0.26f, 0.09f, 0.008f), 0.003f);
            var led = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.014f, 0f), new Vector2(0.014f, 0.01f), new Vector2(0.009f, 0.016f), new Vector2(0f, 0.018f) };
            int[] renk = { LED_Y, LED_Y, LED_K };
            for (int i = 0; i < 3; i++)
            {
                var eski = y.Itele(new Vector3(lx - 0.08f + i * 0.08f, g + 1.40f, yuz + 0.008f), Quaternion.Euler(90f, 0f, 0f));
                y.Torna(renk[i], Vector3.zero, led, 12);
                y.m = eski;
            }
            // kablo rakorları (trafoya bakan yan)
            foreach (float z in new[] { -0.18f, -0.05f, 0.08f }) Rakor(y, new Vector3(x0, g + 1.50f, z), Vector3.left, 0.035f);
        }
        else
        {
            // isim plakası, sayaç camı, levha
            y.Kutu(KOYU, new Vector3((kx0L + kx1L) * 0.5f, g + 1.42f, yuz + 0.002f), new Vector3(0.36f, 0.19f, 0.004f), 0.002f);
            y.Dortgen(ETIKET, new Vector3((kx0L + kx1L) * 0.5f, g + 1.42f, yuz + 0.0045f), new Vector2(0.34f, 0.17f), Vector3.forward, Vector3.up, new Rect(0.5f, 0.5f, 0.5f, 0.5f));
            float rx = (kx0R + kx1R) * 0.5f;
            y.Kutu(DOLAP, new Vector3(rx, g + 1.48f, yuz + 0.004f), new Vector3(0.32f, 0.22f, 0.008f), 0.004f);
            y.Kutu(CAM, new Vector3(rx, g + 1.48f, yuz + 0.009f), new Vector3(0.27f, 0.17f, 0.004f), 0.002f);
            Levha(y, new Vector3(rx, g + 1.05f, yuz), 0.26f);
            foreach (float z in new[] { 0.19f, 0.06f, -0.07f, -0.20f }) Rakor(y, new Vector3(x1, g + 1.36f, z), Vector3.right, 0.04f);
        }
    }

    static void Levha(Yapici y, Vector3 c, float boy)
    {
        y.Kutu(KOYU, c + Vector3.forward * 0.002f, new Vector3(boy + 0.02f, boy + 0.02f, 0.004f), 0.002f);
        y.Dortgen(ETIKET, c + Vector3.forward * 0.0045f, new Vector2(boy, boy), Vector3.forward, Vector3.up, new Rect(0f, 0f, 0.5f, 1f));
    }

    static void Panjur(Yapici y, float x0, float x1, float y0, float y1, float z)
    {
        float xc = (x0 + x1) * 0.5f, w = x1 - x0 - 0.14f;
        y.Kutu(KOYU, new Vector3(xc, (y0 + y1) * 0.5f, z + 0.002f), new Vector3(w, y1 - y0, 0.004f));
        int n = Mathf.Max(3, Mathf.RoundToInt((y1 - y0) / 0.045f));
        for (int i = 0; i < n; i++)
        {
            float yy = y0 + (i + 0.5f) * (y1 - y0) / n;
            var eski = y.Itele(new Vector3(xc, yy, z + 0.016f), Quaternion.Euler(42f, 0f, 0f));
            y.Kutu(DOLAP, Vector3.zero, new Vector3(w - 0.01f, 0.006f, 0.04f), 0.002f);
            y.m = eski;
        }
    }

    static void Rakor(Yapici y, Vector3 p, Vector3 yon, float r)
    {
        var eski = y.Itele(p, Quaternion.FromToRotation(Vector3.up, yon));
        y.Torna(KOYU, Vector3.zero, new List<Vector2> { new Vector2(0f, 0f), new Vector2(r + 0.01f, 0f), new Vector2(r + 0.01f, 0.018f), new Vector2(r, 0.024f), new Vector2(r, 0.05f), new Vector2(r * 0.6f, 0.054f) }, 12);
        y.m = eski;
    }

    // ------------------------------------------------------------------ mesh yapıcı
    class Yapici
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly SortedDictionary<int, List<int>> alt = new SortedDictionary<int, List<int>>();
        public Matrix4x4 m = Matrix4x4.identity;
        public float uvOlcek = 1f / 1.4f;

        List<int> T(int s)
        {
            if (!alt.TryGetValue(s, out var l)) alt[s] = l = new List<int>();
            return l;
        }

        public Matrix4x4 Itele(Vector3 p, Quaternion r)
        {
            var eski = m;
            m = m * Matrix4x4.TRS(p, r, Vector3.one);
            return eski;
        }

        int Ekle(Vector3 p, Vector3 nrm, Vector2 u)
        {
            v.Add(m.MultiplyPoint3x4(p));
            n.Add(m.MultiplyVector(nrm).normalized);
            uv.Add(u);
            return v.Count - 1;
        }

        void Ucgen(List<int> t, int a, int b, int c)
        {
            Vector3 cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(cr, n[a] + n[b] + n[c]) < 0f) { t.Add(a); t.Add(c); t.Add(b); }
            else { t.Add(a); t.Add(b); t.Add(c); }
        }

        // düz çokgen; uv dünya metresinden (doku yüzeyler arasında kesintisiz)
        public void Yuz(int s, Vector3[] p, Vector3 normal)
        {
            Vector3 wn = m.MultiplyVector(normal).normalized;
            Vector3 wu = Mathf.Abs(wn.y) > 0.9f ? Vector3.right : Vector3.Cross(Vector3.up, wn).normalized;
            Vector3 wv = Vector3.Cross(wn, wu);
            int b = v.Count;
            foreach (var q in p)
            {
                Vector3 w = m.MultiplyPoint3x4(q);
                v.Add(w); n.Add(wn);
                uv.Add(new Vector2(Vector3.Dot(w, wu), Vector3.Dot(w, wv)) * uvOlcek);
            }
            var t = T(s);
            for (int i = 1; i < p.Length - 1; i++) Ucgen(t, b, b + i, b + i + 1);
        }

        // uv'si verilen dikdörtgen (etiketler)
        public void Dortgen(int s, Vector3 c, Vector2 boyut, Vector3 normal, Vector3 yukari, Rect alan)
        {
            Vector3 sag = Vector3.Cross(normal, yukari).normalized * (boyut.x * 0.5f);
            Vector3 ust = yukari.normalized * (boyut.y * 0.5f);
            int a = Ekle(c - sag - ust, normal, new Vector2(alan.xMin, alan.yMin));
            int b = Ekle(c + sag - ust, normal, new Vector2(alan.xMax, alan.yMin));
            int d = Ekle(c + sag + ust, normal, new Vector2(alan.xMax, alan.yMax));
            int e = Ekle(c - sag + ust, normal, new Vector2(alan.xMin, alan.yMax));
            var t = T(s);
            Ucgen(t, a, b, d); Ucgen(t, a, d, e);
        }

        public void Kutu(int s, Vector3 c, Vector3 boyut, float pah = 0f)
        {
            Vector3 h = boyut * 0.5f;
            pah = Mathf.Min(pah, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            Vector3 P(int sx, int sy, int sz, int eksen) => c + new Vector3(
                sx * (h.x - (eksen == 0 ? 0f : pah)), sy * (h.y - (eksen == 1 ? 0f : pah)), sz * (h.z - (eksen == 2 ? 0f : pah)));
            int[] S = { -1, 1 };
            int[,] sira = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
            for (int a = 0; a < 3; a++)
                foreach (int sa in S)
                {
                    int u = (a + 1) % 3, w = (a + 2) % 3;
                    var pts = new Vector3[4];
                    for (int k = 0; k < 4; k++)
                    {
                        var sg = new int[3];
                        sg[a] = sa; sg[u] = sira[k, 0]; sg[w] = sira[k, 1];
                        pts[k] = P(sg[0], sg[1], sg[2], a);
                    }
                    var nn = Vector3.zero; nn[a] = sa;
                    Yuz(s, pts, nn);
                }
            if (pah <= 0f) return;
            for (int a = 0; a < 3; a++)
                for (int c2 = a + 1; c2 < 3; c2++)
                {
                    int dd = 3 - a - c2;
                    foreach (int sa in S)
                        foreach (int sc in S)
                        {
                            var s0 = new int[3]; s0[a] = sa; s0[c2] = sc; s0[dd] = -1;
                            var s1 = new int[3]; s1[a] = sa; s1[c2] = sc; s1[dd] = 1;
                            var pts = new[] { P(s0[0], s0[1], s0[2], a), P(s1[0], s1[1], s1[2], a), P(s1[0], s1[1], s1[2], c2), P(s0[0], s0[1], s0[2], c2) };
                            var nn = Vector3.zero; nn[a] = sa; nn[c2] = sc;
                            Yuz(s, pts, nn.normalized);
                        }
                }
            foreach (int sx in S) foreach (int sy in S) foreach (int sz in S)
                Yuz(s, new[] { P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2) }, new Vector3(sx, sy, sz).normalized);
        }

        // profil (yarıçap, yükseklik) yerel Y etrafında döner; 45 dereceden keskin kırılmada normal ayrılır
        public void Torna(int s, Vector3 merkez, IList<Vector2> profil, int dilim)
        {
            int pn = profil.Count;
            var segN = new Vector2[pn - 1];
            for (int i = 0; i < pn - 1; i++)
            {
                Vector2 d = profil[i + 1] - profil[i];
                segN[i] = d.sqrMagnitude < 1e-12f ? Vector2.right : new Vector2(d.y, -d.x).normalized;
            }
            float uzun = 0f;
            var t = T(s);
            for (int i = 0; i < pn - 1; i++)
            {
                Vector2 a = profil[i], b = profil[i + 1];
                Vector2 na = segN[i], nb = segN[i];
                if (i > 0 && Vector2.Angle(segN[i - 1], segN[i]) < 45f) na = (segN[i - 1] + segN[i]).normalized;
                if (i < pn - 2 && Vector2.Angle(segN[i], segN[i + 1]) < 45f) nb = (segN[i] + segN[i + 1]).normalized;
                float boy = (b - a).magnitude;
                int bas = v.Count;
                for (int k = 0; k <= dilim; k++)
                {
                    float aci = (float)k / dilim * Mathf.PI * 2f;
                    var yon = new Vector3(Mathf.Cos(aci), 0f, Mathf.Sin(aci));
                    Ekle(merkez + yon * a.x + Vector3.up * a.y, yon * na.x + Vector3.up * na.y, new Vector2((float)k / dilim, uzun * 4f));
                    Ekle(merkez + yon * b.x + Vector3.up * b.y, yon * nb.x + Vector3.up * nb.y, new Vector2((float)k / dilim, (uzun + boy) * 4f));
                }
                uzun += boy;
                for (int k = 0; k < dilim; k++)
                {
                    int i0 = bas + k * 2;
                    if (a.x > 1e-5f) Ucgen(t, i0, i0 + 1, i0 + 2);
                    if (b.x > 1e-5f) Ucgen(t, i0 + 2, i0 + 1, i0 + 3);
                }
            }
        }

        public void Boru(int s, IList<Vector3> yol, float r, int dilim)
        {
            Vector3 t0 = (yol[1] - yol[0]).normalized;
            Vector3 nrm = Vector3.Cross(t0, Mathf.Abs(t0.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            float uzun = 0f;
            int bas = v.Count;
            for (int i = 0; i < yol.Count; i++)
            {
                Vector3 t = i == 0 ? yol[1] - yol[0] : i == yol.Count - 1 ? yol[i] - yol[i - 1] : yol[i + 1] - yol[i - 1];
                t.Normalize();
                nrm = (nrm - t * Vector3.Dot(nrm, t)).normalized;
                Vector3 bn = Vector3.Cross(t, nrm);
                if (i > 0) uzun += (yol[i] - yol[i - 1]).magnitude;
                for (int k = 0; k <= dilim; k++)
                {
                    float a = (float)k / dilim * Mathf.PI * 2f;
                    Vector3 d = nrm * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    Ekle(yol[i] + d * r, d, new Vector2((float)k / dilim, uzun * 3f));
                }
            }
            var tl = T(s);
            for (int i = 0; i < yol.Count - 1; i++)
                for (int k = 0; k < dilim; k++)
                {
                    int a = bas + i * (dilim + 1) + k, b = a + 1, c = a + dilim + 1, d = c + 1;
                    Ucgen(tl, a, c, b);
                    Ucgen(tl, b, c, d);
                }
        }

        public static List<Vector3> Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int adim)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= adim; i++)
            {
                float t = (float)i / adim, u = 1f - t;
                l.Add(u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d);
            }
            return l;
        }

        public Mesh Mesh(string ad, out int[] malzemeler)
        {
            var mesh = new Mesh { name = ad };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = alt.Count;
            malzemeler = new int[alt.Count];
            int i = 0;
            foreach (var kv in alt)
            {
                mesh.SetTriangles(kv.Value, i, true);
                malzemeler[i++] = kv.Key;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
