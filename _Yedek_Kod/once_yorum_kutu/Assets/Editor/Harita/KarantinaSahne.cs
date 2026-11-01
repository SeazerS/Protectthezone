using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// "Karantina Sokagi" test sahnesini kurar: SampleScene'in KOPYASINI alir (oyuncu, UI, GameManager, silahlar aynen kalir),
// eski low-poly cevreyi siler, yerine Poly Haven varliklariyla gercekci bir sehir caddesi kurar, dogma/saldiri/kutu
// noktalarini yeni duzene tasir, NavMesh'i yeniden pisirir. SampleScene.unity'ye HIC dokunmaz.
public static partial class KarantinaSahne
{
    public const string SahneYolu = KarantinaKurulum.SahneYolu;
    const string KaynakSahne = "Assets/Scenes/SampleScene.unity";
    const string UretilenMat = KarantinaKurulum.MatKlasor + "/Uretilen";
    const string UretilenDoku = KarantinaKurulum.DokuKlasor + "/Uretilen";

    static System.Random rnd;
    static Transform cevre, grpZemin, grpBina, grpEsya, grpIsik, grpBitki, grpYama, grpSinir, grpDinamik;
    static StringBuilder log = new StringBuilder();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    [MenuItem("Oyun/Karantina Sokagi/2 - Sahneyi yeniden kur")]
    public static void SahneyiKurMenu()
    {
        if (!EditorUtility.DisplayDialog("Karantina Sokagi",
            "KarantinaSokagi.unity SampleScene'den bastan uretilecek (o sahnede elle yaptigin degisiklikler kaybolur).\n" +
            "SampleScene.unity'ye dokunulmaz.", "Kur", "Vazgec")) return;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Kur();
        EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
    }

    public static void SahneyiKurBatch()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            Kur();
            File.WriteAllText(Path.Combine(cikti, "kurulum_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    public static void SahneyiKurIcerden(string cikti)
    {
        try { Kur(); }
        finally { File.WriteAllText(Path.Combine(cikti, "kurulum_log.txt"), log.ToString(), Encoding.UTF8); }
    }

    static void L(string s) { log.AppendLine(s); }
    public static string[] SonLog() => log.ToString().Split('\n');

    static void Kur()
    {
        log.Clear();
        rnd = new System.Random(20261028);
        kitler.Clear();
        SahneKopyala();
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        EskiCevreyiSil();
        Kokler();
        Malzemeler();
        AtmosferMalzemeleri();
        Zemin();
        Binalar();
        Esyalar();
        Bitkiler();
        Yamalar();
        Isiklar();
        Atmosfer();
        OyunNoktalari();
        AtmosferVeKamera();
        SesleriKur();
        NavMeshPisir();
        Istatistik();
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();
    }

    // ---- sahne kopyasi -----------------------------------------------------------------------------
    static void SahneKopyala()
    {
        string metin = File.ReadAllText(KaynakSahne, Encoding.UTF8);
        // Eski sahnenin NavMesh / occlusion / isik verisine baglanmasin (yeni cevre icin gecersizler).
        metin = Regex.Replace(metin, @"m_NavMeshData: \{fileID: -?\d+, guid: [0-9a-f]+, type: \d+\}", "m_NavMeshData: {fileID: 0}");
        metin = Regex.Replace(metin, @"m_OcclusionCullingData: \{fileID: -?\d+, guid: [0-9a-f]+, type: \d+\}", "m_OcclusionCullingData: {fileID: 0}");
        metin = Regex.Replace(metin, @"m_LightingDataAsset: \{fileID: -?\d+, guid: [0-9a-f]+, type: \d+\}", "m_LightingDataAsset: {fileID: 0}");
        File.WriteAllText(SahneYolu, metin, new UTF8Encoding(false));
        AssetDatabase.ImportAsset(SahneYolu, ImportAssetOptions.ForceUpdate);
    }

    static GameObject KokNesne(string ad) => SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == ad);

    static void EskiCevreyiSil()
    {
        foreach (var ad in new[] { "Çevre_Elemanları", "Yollar", "Obstacle" })
        {
            var g = KokNesne(ad);
            if (g != null) Object.DestroyImmediate(g); else L("UYARI: silinecek kok bulunamadi: " + ad);
        }
    }

    static void Kokler()
    {
        cevre = new GameObject("KarantinaSokagi_Cevre").transform;
        grpZemin = Alt("Zemin"); grpBina = Alt("Binalar"); grpEsya = Alt("Esyalar"); grpIsik = Alt("Isiklar");
        grpBitki = Alt("Bitkiler"); grpYama = Alt("Yamalar"); grpSinir = Alt("GorunmezSinirlar");
        // Devrilebilen (vurulunca/bombayla hareket eden) esyalar NavMesh pisirmesine girmez; NavMeshObstacle ile oyulur.
        grpDinamik = new GameObject("KarantinaSokagi_Devrilenler").transform;
    }

    static Transform Alt(string ad, Transform ust = null)
    {
        var t = new GameObject(ad).transform;
        t.SetParent(ust != null ? ust : cevre, false);
        return t;
    }

    // ---- malzemeler -----------------------------------------------------------------------------------
    static Material mAsfalt, mKaldirim, mBeton, mToprak, mMoloz, mIc, mBoyaBeyaz, mBoyaSari, mMolozYama, mYaprakYama, mLeke, mAmpul,
        mSivaSoluk, mSivaKirli, mSivaHardal, mTuglaIsli, mTel, mGunduzGok, mGeceGok, mCam;

    static Material MatYukle(string yol)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) throw new Exception("Malzeme yok: " + yol);
        return m;
    }

    static string D(string dosya) => UretilenDoku + "/" + dosya;

    static void Malzemeler()
    {
        KarantinaKurulum.Klasor(UretilenMat);
        string z = KarantinaKurulum.MatKlasor + "/Zemin/";
        mAsfalt = MatYukle(z + "asphalt_02.mat");
        mKaldirim = MatYukle(z + "concrete_pavement.mat");
        mBeton = MatYukle(z + "concrete_floor_worn_001.mat");
        mToprak = MatYukle(z + "brown_mud_leaves_01.mat");
        mMoloz = MatYukle(z + "concrete_debris.mat");

        mIc = KarantinaKurulum.Malzeme(UretilenMat + "/Ic_Karanlik.mat", null, null, null, "OPAQUE", 0.5f, false,
            new Color(0.02f, 0.02f, 0.024f), 0f, 0.95f);
        // Pencere cami: koyu, kirli ama parlak (gokyuzunu yansitir) - arkadaki karanlik hafifce sezilir
        mCam = KarantinaKurulum.Malzeme(UretilenMat + "/Cam_Kirli.mat", null, null, null, "BLEND", 0.5f, true,
            new Color(0.09f, 0.10f, 0.11f, 0.84f), 0f, 0.14f);
        mBoyaBeyaz = KarantinaKurulum.Malzeme(UretilenMat + "/Yol_Boyasi_Beyaz.mat", D("yol_boyasi_beyaz_rgba.png"), null, null, "MASK", 0.5f, false, Color.white, 0f, 0.7f);
        mBoyaSari = KarantinaKurulum.Malzeme(UretilenMat + "/Yol_Boyasi_Sari.mat", D("yol_boyasi_sari_rgba.png"), null, null, "MASK", 0.5f, false, Color.white, 0f, 0.7f);
        mMolozYama = KarantinaKurulum.Malzeme(UretilenMat + "/Moloz_Yama.mat", D("moloz_yama_rgba.png"), D("moloz_yama_nor_gl.jpg"), D("moloz_yama_ms.png"), "MASK", 0.5f, false, Color.white, 0f, 1f);
        mYaprakYama = KarantinaKurulum.Malzeme(UretilenMat + "/Yaprak_Yama.mat", D("yaprak_yama_rgba.png"), D("yaprak_yama_nor_gl.jpg"), D("yaprak_yama_ms.png"), "MASK", 0.5f, false, Color.white, 0f, 1f);
        mLeke = KarantinaKurulum.Malzeme(UretilenMat + "/Leke.mat", D("leke_rgba.png"), null, null, "BLEND", 0.5f, false, Color.white, 0f, 0.35f);
        // Leke yari saydam: "speküleri koru" kapali olmali, yoksa saydam kisimlarda da gokyuzu yansimasi
        // tam guc eklenir ve leke beyaz bir dikdortgen gibi gorunur (cam icin istenen davranis, yama icin degil).
        mLeke.SetFloat("_BlendModePreserveSpecular", 0f);
        BaseShaderGUI.SetMaterialKeywords(mLeke, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        foreach (var m in new[] { mBoyaBeyaz, mBoyaSari, mMolozYama, mYaprakYama, mLeke })
        {
            m.SetFloat("_ReceiveShadows", 1f);
            m.renderQueue = m == mLeke ? 3001 : 2451;   // zeminin hemen ustunde, sabit sira
            EditorUtility.SetDirty(m);
        }

        mAmpul = KarantinaKurulum.Malzeme(UretilenMat + "/Ampul_Gece.mat", null, null, null, "OPAQUE", 0.5f, false,
            new Color(0.95f, 0.9f, 0.78f), 0f, 0.3f);
        mAmpul.SetColor("_EmissionColor", new Color(0.004f, 0.003f, 0.002f));   // siyah olursa URP _EMISSION'i kapatir
        mAmpul.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        BaseShaderGUI.SetMaterialKeywords(mAmpul, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        mAmpul.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mAmpul);

        // Siva / tugla varyantlari: orijinalin normal + maskesi, yeni renk dokusu.
        string apt = KarantinaKurulum.MatKlasor + "/modular_urban_apartments_facade/modular_urban_apartments_facade_plaster.mat";
        string fab = KarantinaKurulum.MatKlasor + "/modular_factory_facade/modular_factory_facade_brick.mat";
        mSivaSoluk = Varyant(apt, UretilenMat + "/Siva_Soluk.mat", D("siva_soluk_diff_2k.jpg"));
        mSivaKirli = Varyant(apt, UretilenMat + "/Siva_Kirli.mat", D("siva_kirli_diff_2k.jpg"));
        mSivaHardal = Varyant(apt, UretilenMat + "/Siva_Hardal.mat", D("siva_hardal_diff_2k.jpg"));
        mTuglaIsli = Varyant(fab, UretilenMat + "/Tugla_Isli.mat", D("tugla_isli_diff_2k.jpg"));

        // Tel orgu: yari saydam yerine kesik alfa (siralama sorunu olmaz, golge dusurur).
        var tel = MatYukle(KarantinaKurulum.MatKlasor + "/modular_chainlink_fence/modular_chainlink_fence_wire.mat");
        tel.SetFloat("_Surface", 0f); tel.SetFloat("_AlphaClip", 1f); tel.SetFloat("_Cutoff", 0.5f);
        BaseShaderGUI.SetMaterialKeywords(tel, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(tel);
        mTel = tel;

        // Gunduz: kapali (overcast) HDRI yerine prosedurel gok - seyrek bulut, pus, gunes isigin yonunu izler
        // (sabit gunesli bir HDRI'de gokteki gunes ile golgeler gun icinde ayrisirdi). Gece HDRI'si aynen.
        mGunduzGok = GunduzGokMalzemesi(UretilenMat + "/Gokyuzu_Gunduz.mat");
        mGunduzKup = GunduzYansimaKupu(UretilenMat + "/Gokyuzu_Gunduz_Yansima.cubemap", mGunduzGok);
        mGeceGok = GokMalzemesi(UretilenMat + "/Gokyuzu_Gece.mat", "kloppenheim_07_puresky", 0.45f);
    }

    static Material GunduzGokMalzemesi(string yol)
    {
        var sh = Shader.Find("Karantina/Gokyuzu Gunduz");
        if (sh == null) throw new Exception("Gokyuzu shader'i yok: Karantina/Gokyuzu Gunduz");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh;
        m.SetColor("_UstRenk", new Color(0.30f, 0.43f, 0.60f));
        m.SetColor("_UfukRenk", new Color(0.80f, 0.76f, 0.68f));
        m.SetColor("_AltRenk", new Color(0.46f, 0.45f, 0.43f));
        m.SetColor("_AlcakGunesRenk", new Color(0.98f, 0.56f, 0.28f));
        m.SetColor("_GunesRengi", new Color(1f, 0.92f, 0.78f));
        m.SetFloat("_BulutKapsama", 0.36f);
        m.SetFloat("_Exposure", 1f);
        m.SetFloat("_Rotation", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Yansima kaynagi (metal, cam, islak yuzey): gunduz gokunun CPU'da hesaplanan kabaca bir kupu - tepe/ufuk gradyani,
    // pus, ogleden sonra gunesinin halesi. Bulutlar yansimada ayirt edilmedigi icin yok. Yuz yonleri Unity kup duzeni.
    static Cubemap GunduzYansimaKupu(string yol, Material gok)
    {
        const int n = 128;
        Color ust = gok.GetColor("_UstRenk").linear, ufuk = gok.GetColor("_UfukRenk").linear, alt = gok.GetColor("_AltRenk").linear;
        Color gunesRenk = gok.GetColor("_GunesRengi").linear;
        Vector3 gunes = -(Quaternion.Euler(40f, 160f, 0f) * Vector3.forward);
        var kup = new Cubemap(n, TextureFormat.RGBAHalf, true);
        var piksel = new Color[n * n];
        for (int f = 0; f < 6; f++)
        {
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    Vector3 d;
                    switch ((CubemapFace)f)
                    {
                        case CubemapFace.PositiveX: d = new Vector3(1f, -v, -u); break;
                        case CubemapFace.NegativeX: d = new Vector3(-1f, -v, u); break;
                        case CubemapFace.PositiveY: d = new Vector3(u, 1f, v); break;
                        case CubemapFace.NegativeY: d = new Vector3(u, -1f, -v); break;
                        case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1f); break;
                        default: d = new Vector3(-u, -v, -1f); break;
                    }
                    d.Normalize();
                    Color c = d.y >= 0f ? Color.Lerp(ufuk, ust, Mathf.Pow(d.y, 0.5f)) : Color.Lerp(ufuk, alt, Mathf.Clamp01(-d.y * 5f));
                    float cg = Mathf.Max(0f, Vector3.Dot(d, gunes));
                    c += gunesRenk * (Mathf.Pow(cg, 24f) * 0.6f + Mathf.Pow(cg, 4f) * 0.12f);
                    c = Color.Lerp(c, ufuk, Mathf.Exp(-Mathf.Abs(d.y) * 9f) * 0.7f);
                    c.a = 1f;
                    piksel[y * n + x] = c;
                }
            kup.SetPixels(piksel, (CubemapFace)f);
        }
        kup.Apply(true);
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(kup, yol);
        return kup;
    }

    static Material Varyant(string kaynakYol, string hedefYol, string baseDoku)
    {
        var k = MatYukle(kaynakYol);
        var m = AssetDatabase.LoadAssetAtPath<Material>(hedefYol);
        if (m == null) { m = new Material(k); AssetDatabase.CreateAsset(m, hedefYol); }
        else m.CopyPropertiesFromMaterial(k);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseDoku));
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Cubemap mGunduzKup, mGeceKup;

    static Material GokMalzemesi(string yol, string hdri, float pozlama)
    {
        string dYol = KarantinaKurulum.GokyuzuKlasor + "/" + hdri + "_4k.hdr";
        // yansima kaynagi olarak da kullanilacak: puruzlu yuzeyler icin speküler konvolusyonlu mip'ler
        var ti = AssetImporter.GetAtPath(dYol) as TextureImporter;
        if (ti != null)
        {
            var ayar = new TextureImporterSettings();
            ti.ReadTextureSettings(ayar);
            if (ayar.cubemapConvolution != TextureImporterCubemapConvolution.Specular)
            {
                ayar.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                ti.SetTextureSettings(ayar);
                ti.SaveAndReimport();
            }
        }
        var tex = AssetDatabase.LoadAllAssetsAtPath(dYol).OfType<Cubemap>().FirstOrDefault();
        if (tex == null) throw new Exception("Gokyuzu kup dokusu yok: " + hdri);
        mGeceKup = tex;
        var sh = Shader.Find("Skybox/Cubemap");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh;
        m.SetTexture("_Tex", tex);
        m.SetFloat("_Exposure", pozlama);
        m.SetFloat("_Rotation", 0f);
        m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---- geometri yardimcilari ---------------------------------------------------------------------------
    // Eksen hizali kutu (dunya min/max). UV dunya koordinatindan: yan yana kutularda doku kesintisiz devam eder.
    // onMalzeme verilirse onNormal yonundeki yan yuz o malzemeyi alir (bina kutlesinin pencere arkasi gibi).
    static GameObject Kutu(string ad, Vector3 min, Vector3 max, Material ust, Material yan, float dokuMetre, Transform ebeveyn,
        bool carpisma = true, Material onMalzeme = null, Vector3 onNormal = default, bool altYuz = false, bool golge = true)
    {
        Vector3 c = (min + max) * 0.5f, h = (max - min) * 0.5f;
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.position = c;
        var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>();
        var listeler = new List<int>[] { new List<int>(), new List<int>(), new List<int>() };
        float k = 1f / Mathf.Max(0.01f, dokuMetre);

        void Yuz(Vector3 n, int liste)
        {
            Vector3 a1, a2;
            if (Mathf.Abs(n.y) > 0.5f) { a1 = Vector3.right; a2 = Vector3.forward; }
            else if (Mathf.Abs(n.x) > 0.5f) { a1 = Vector3.forward; a2 = Vector3.up; }
            else { a1 = Vector3.right; a2 = Vector3.up; }
            float e1 = Vector3.Dot(h, a1), e2 = Vector3.Dot(h, a2), en = Mathf.Abs(Vector3.Dot(h, n));
            int b = v.Count;
            Vector3[] p = {
                n * en - a1 * e1 - a2 * e2, n * en + a1 * e1 - a2 * e2,
                n * en + a1 * e1 + a2 * e2, n * en - a1 * e1 + a2 * e2 };
            foreach (var q in p)
            {
                v.Add(q); nr.Add(n);
                Vector3 w = c + q;
                Vector2 t;
                if (n.y > 0.5f) t = new Vector2(w.x, w.z);
                else if (n.y < -0.5f) t = new Vector2(w.x, -w.z);
                else if (n.x > 0.5f) t = new Vector2(w.z, w.y);
                else if (n.x < -0.5f) t = new Vector2(-w.z, w.y);
                else if (n.z > 0.5f) t = new Vector2(-w.x, w.y);
                else t = new Vector2(w.x, w.y);
                uv.Add(t * k);
            }
            // Unity'de on yuz: cross(p1-p0, p2-p0) disari bakar
            bool dogru = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) > 0f;
            var L2 = listeler[liste];
            if (dogru) L2.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            else L2.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }

        Yuz(Vector3.up, 0);
        if (altYuz) Yuz(Vector3.down, 1);
        foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            Yuz(n, onMalzeme != null && Vector3.Dot(n, onNormal) > 0.9f ? 2 : 1);

        var mesh = new Mesh { name = ad };
        mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetUVs(0, uv);
        var mats = new List<Material>();
        int sub = 0;
        var kullanilan = new List<int>();
        for (int i = 0; i < 3; i++) if (listeler[i].Count > 0) kullanilan.Add(i);
        mesh.subMeshCount = kullanilan.Count;
        foreach (int i in kullanilan)
        {
            mesh.SetTriangles(listeler[i], sub++);
            mats.Add(i == 0 ? ust : i == 1 ? yan : onMalzeme);
        }
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats.ToArray();
        mr.shadowCastingMode = golge ? ShadowCastingMode.On : ShadowCastingMode.Off;
        if (carpisma) { var bc = go.AddComponent<BoxCollider>(); bc.size = h * 2f; }
        Statik(go);
        return go;
    }

    static Mesh duzlem;
    // Yukari bakan 1x1 karo (XZ duzleminde) - yama/boya icin.
    static Mesh Duzlem()
    {
        if (duzlem != null) return duzlem;
        duzlem = new Mesh { name = "Karantina_Duzlem" };
        duzlem.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) });
        duzlem.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        duzlem.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        duzlem.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        duzlem.RecalculateTangents();
        duzlem.RecalculateBounds();
        string yol = KarantinaKurulum.MatKlasor + "/Uretilen/Karantina_Duzlem.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(duzlem, yol);
        return duzlem;
    }

    static GameObject Karo(string ad, Vector3 merkez, Vector2 boyut, float yaw, Material m, Transform ebeveyn, Vector2? uvOlcek = null)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.position = merkez;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = new Vector3(boyut.x, 1f, boyut.y);
        go.AddComponent<MeshFilter>().sharedMesh = Duzlem();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        Statik(go);
        return go;
    }

    static void Statik(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    // Kendisi yurunebilir zemin olmasin (catilar, araba ustleri NavMesh adasi olusturmasin) ama engel olsun.
    static void Yurunmez(GameObject go)
    {
        var m = go.GetComponent<NavMeshModifier>();
        if (m == null) m = go.AddComponent<NavMeshModifier>();
        m.overrideArea = true;
        m.area = 1; // Not Walkable
    }

    static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
    static int Ri(int a, int bHaric) => rnd.Next(a, bHaric);
    static T Sec<T>(params T[] x) => x[rnd.Next(x.Length)];
    static bool Sans(float p) => rnd.NextDouble() < p;

    // ---- oyun noktalari ------------------------------------------------------------------------------------
    // Dogma noktalari binalarin acik kapi/garajlarinin arkasindaki karanlik odalardan gelir (KarantinaCephe.acikOdalar).
    // Kapidan sigmayan dev zombi (Balkabagi dev, ~3.7 m) icin avlunun kosesinde acik alanda bir nokta.
    static readonly Vector3 DevDogmaNoktasi = new Vector3(57.5f, 0.2f, 52f);
    // Kontrol noktasindaki iki bariyer gecidinin tam arkasi (bkz. KontrolNoktasi)
    public static readonly Vector3 SaldiriSol = new Vector3(-2.5f, 0f, -48f), SaldiriSag = new Vector3(2.5f, 0f, -48f);
    static readonly Vector3 OyuncuBaslangic = new Vector3(0f, 0f, -53.5f);

    static float ZeminY(Vector3 p)
    {
        // kaldirimlar 0.15 m yuksekte
        bool anaKaldirim = Mathf.Abs(p.x) > 5.3f && Mathf.Abs(p.x) < 9f && (p.z < 38f || p.z > 46f);
        bool araKaldirim = Mathf.Abs(p.x) > 9f && ((p.z > 36f && p.z < 38f) || (p.z > 46f && p.z < 48f));
        return anaKaldirim || araKaldirim ? 0.15f : 0f;
    }

    static void OyunNoktalari()
    {
        var gm = Object.FindObjectOfType<GameManager>();
        var onemli = KokNesne("ÖnemliNoktalar");
        if (gm == null || onemli == null) throw new Exception("GameManager / OnemliNoktalar bulunamadi");

        foreach (var c in onemli.transform.Cast<Transform>().ToList())
            if (c.name.StartsWith("AttackPoint")) Object.DestroyImmediate(c.gameObject);

        // Dogma noktalari: eskileri yeniden kullan, eksikleri ekle. Kapi arkasindaki noktalara kapi yuksekligi siniri
        // (DogmaNoktasi.azamiBoy): dev zombi lentonun icinden gecmesin, avlu kosesinden cikar.
        var dogmaListesi = acikOdalar.Select(o => (p: o.dogma, boy: o.boy - 0.03f, ad: o.bina.Split('_')[0])).ToList();
        dogmaListesi.Add((DevDogmaNoktasi, 0f, "AvluKosesi"));
        var dogma = new List<GameObject>();
        var eskiler = onemli.transform.Cast<Transform>().Where(t => t.name.StartsWith("Dusman_")).Select(t => t.gameObject).ToList();
        for (int i = 0; i < dogmaListesi.Count; i++)
        {
            GameObject g = i < eskiler.Count ? eskiler[i] : new GameObject();
            g.name = "Dusman_CikisNoktasi_" + (i + 1) + "_" + dogmaListesi[i].ad;
            g.transform.SetParent(onemli.transform, true);
            g.transform.position = dogmaListesi[i].p;
            g.transform.localScale = Vector3.one;
            var dn = g.GetComponent<DogmaNoktasi>();
            if (dn == null) dn = g.AddComponent<DogmaNoktasi>();
            dn.azamiBoy = dogmaListesi[i].boy;
            dogma.Add(g);
            L(string.Format(C, "Dogma {0}: {1} (azami boy {2})", g.name, g.transform.position.ToString("F1"), dn.azamiBoy > 0 ? dn.azamiBoy.ToString("F2", C) + " m" : "sinirsiz"));
        }
        for (int i = dogmaListesi.Count; i < eskiler.Count; i++) Object.DestroyImmediate(eskiler[i]);
        gm.EnemySpawnPoint = dogma.ToArray();

        // Saldiri noktalari: kontrol noktasinin iki jeneratoru. Tetikleyici kutu jeneratorun KUZEYINDE (zombilerin geldigi yon).
        // SavunmaNoktasi: zombi tetikleyiciye girince jeneratorun govdesine kadar yurur, vurur (kivilcim, darbe/elektrik sesi);
        // jenerator surekli ugulder, savunma azalinca tekler.
        var kivilcim = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/JeneratorKivilcimi.prefab");
        var saldiri = new List<GameObject>();
        foreach (var (ad, p) in new[] { ("SaldiriNoktasi_Sol", SaldiriSol), ("SaldiriNoktasi_Sag", SaldiriSag) })
        {
            var g = new GameObject(ad) { tag = "Hedef" };
            g.transform.SetParent(onemli.transform, true);
            g.transform.position = p;
            g.transform.rotation = Quaternion.identity;
            var bc = g.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 1.6f, 1.3f);
            bc.size = new Vector3(3.6f, 4.0f, 2.2f);
            var sn = g.AddComponent<SavunmaNoktasi>();
            sn.ad = "JENERATÖR";
            sn.kivilcimEfekti = kivilcim != null ? kivilcim.GetComponent<ParticleSystem>() : null;
            var jen = jeneratorler.Where(j => j != null).OrderBy(j => (j.transform.position - p).sqrMagnitude).FirstOrDefault();
            if (jen != null)
            {
                sn.govdeCarpistirici = jen.GetComponent<BoxCollider>();
                sn.ugultu = DonguSesi(jen, OrtakSes("jenerator_ugultu"), 0.55f, 1.5f, 26f, p.x < 0 ? 0.97f : 1.03f);
            }
            else L("UYARI: " + ad + " icin jenerator bulunamadi");
            saldiri.Add(g);
        }
        gm.EnemyAttackPoint = saldiri.ToArray();
        // neyi savundugumuz: ilk duyuru ve savunma cubugu etiketi
        gm.gorevMetni = "JENERATÖRLERİ KORU";
        gm.savunmaEtiketi = "JENERATÖRLER";
        EditorUtility.SetDirty(gm);

        // Kutu noktalari: nokta yuksekligi, kutunun dogdugu donusle TABANI zemine degecek sekilde prefabdan hesaplanir.
        // Noktalar savunma hattina 18-80 m: bu sahnenin gercekci hizlarinda (5.5 / 9 m/s) kutuya gidip donmek mantikli surede.
        var mp = KokNesne("MermiYerleri") != null ? KokNesne("MermiYerleri").GetComponent<MermiPoint>() : null;
        if (mp != null)
        {
            mp.maxBoxCount = 4;
            EditorUtility.SetDirty(mp);
        }
        var hb = KokNesne("HealBoxPoint") != null ? KokNesne("HealBoxPoint").GetComponent<Health>() : null;
        var gp = KokNesne("GranatePoint") != null ? KokNesne("GranatePoint").GetComponent<GranatePoint>() : null;
        NoktalariTasi("MermiYerleri", TabanOfseti(mp != null ? mp.OlusanObje : null, 1.0f), new[] {
            new Vector3(-6.8f, 0, -36f), new Vector3(6.8f, 0, -31f), new Vector3(1.5f, 0, -22f), new Vector3(6.8f, 0, -16f), new Vector3(-6.8f, 0, -9f),
            new Vector3(2.5f, 0, -2f), new Vector3(-6.5f, 0, 10f), new Vector3(6.8f, 0, 14f), new Vector3(-2.5f, 0, 24f) });
        NoktalariTasi("HealBoxPoint", TabanOfseti(hb != null ? hb.HealBox : null, 1.3f), new[] {
            new Vector3(6.6f, 0, -36f), new Vector3(-6.6f, 0, -14f), new Vector3(6.6f, 0, 4f), new Vector3(-2.5f, 0, 30f), new Vector3(-16f, 0, 42.5f) });
        NoktalariTasi("GranatePoint", TabanOfseti(gp != null ? gp.GranateBox : null, 0.84f), new[] {
            new Vector3(-6.6f, 0, -28f), new Vector3(6.6f, 0, -6f), new Vector3(-6.6f, 0, 16f), new Vector3(6.6f, 0, 33f) });
        // Eski surumdeki sahneye ozel ziplamayan mermi kutusu varyanti artik gereksiz (ortak klipten ziplama kaldirildi).
        if (AssetDatabase.LoadAssetAtPath<GameObject>(KarantinaKurulum.ModelKlasor + "/Mermiler_Sabit.prefab") != null)
        {
            AssetDatabase.DeleteAsset(KarantinaKurulum.ModelKlasor + "/Mermiler_Sabit.prefab");
            L("Eski Mermiler_Sabit varyanti silindi");
        }

        OyuncuyuTasi();
        OyuncuAyarlari();
    }

    // Bu sahne 156 m'lik gercek olcekli bir cadde: SampleScene'in 20 / 50 m/s hizi burada caddeyi 3 saniyede gecirtiyordu.
    static void OyuncuAyarlari()
    {
        var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>(true);
        if (fpc == null) { L("UYARI: FirstPersonController yok"); return; }
        var so = new SerializedObject(fpc);
        so.FindProperty("MoveSpeed").floatValue = 5.5f;
        so.FindProperty("SprintSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (fpc.GetComponent<OyuncuAdimSesi>() == null) fpc.gameObject.AddComponent<OyuncuAdimSesi>();
        if (fpc.GetComponent<ElFeneri>() == null) fpc.gameObject.AddComponent<ElFeneri>();
        L("Oyuncu: yurume 5.5 m/s, kosu 9 m/s, ayak sesi + el feneri (F)");
    }

    // ---- ses yardimcilari ------------------------------------------------------------------------------------
    static AudioClip OrtakSes(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Uretilen/" + ad + ".wav");
    static AudioClip SahneSesi(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>(KarantinaKurulum.SesKlasor + "/" + ad + ".wav");
    static AudioClip[] SahneSesleri(string onEk) => AssetDatabase.FindAssets("t:AudioClip", new[] { KarantinaKurulum.SesKlasor })
        .Select(AssetDatabase.GUIDToAssetPath).Where(y => Path.GetFileNameWithoutExtension(y).StartsWith(onEk)).OrderBy(y => y)
        .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

    // 3B dongu sesi (ates, ugultu, damla...): SFX mixer grubuna bagli.
    static AudioSource DonguSesi(GameObject sahip, AudioClip klip, float ses, float min, float max, float perde = 1f)
    {
        if (klip == null) { L("UYARI: ses klibi yok (" + sahip.name + ")"); return null; }
        var k = sahip.AddComponent<AudioSource>();
        k.clip = klip;
        k.loop = true;
        k.playOnAwake = true;
        k.volume = ses;
        k.pitch = perde;
        k.spatialBlend = 1f;
        k.rolloffMode = AudioRolloffMode.Logarithmic;
        k.minDistance = min;
        k.maxDistance = max;
        k.dopplerLevel = 0f;
        k.outputAudioMixerGroup = OyunBakimKurulumu.MixerGrubu("SFX");
        return k;
    }

    static void NoktalariTasi(string kokAd, float yukseklik, Vector3[] noktalar)
    {
        var k = KokNesne(kokAd);
        if (k == null) { L("UYARI: " + kokAd + " yok"); return; }
        var cocuklar = k.transform.Cast<Transform>().ToList();
        for (int i = 0; i < cocuklar.Count; i++)
        {
            var p = noktalar[i % noktalar.Length];
            if (i >= noktalar.Length) p += new Vector3(1.2f, 0, 1.2f);
            p.y = ZeminY(p) + yukseklik;
            cocuklar[i].position = p;
            cocuklar[i].rotation = Quaternion.identity;   // MermiPoint kutuyu noktanin donusuyle dogurur
            // Kutu bir esyanin (araba, bariyer...) icine dogmasin: zemin disinda carpistirici varsa uyar.
            Physics.SyncTransforms();
            var engeller = Physics.OverlapSphere(new Vector3(p.x, ZeminY(p) + 0.6f, p.z), 0.55f, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.CompareTag("Yol")).Select(c => c.name).Distinct().ToArray();
            if (engeller.Length > 0) L("UYARI: " + kokAd + " noktasi " + p.ToString("F1") + " engelin icinde: " + string.Join(", ", engeller));
        }
        L(string.Format(C, "{0}: {1} nokta tasindi (pivot zeminden {2:F3} m yukarida)", kokAd, cocuklar.Count, yukseklik));
    }

    // Kutu duz (kimlik) donusle dogunca pivotunun tabaninin ne kadar ustunde oldugu: nokta = zemin + bu deger.
    // Spawner'lar kutuyu prefabin kendi donusuyle DEGIL, kimlik / nokta donusuyle olusturuyor - olcum de oyle.
    static float TabanOfseti(GameObject prefab, float yedek)
    {
        if (prefab == null) { L("UYARI: kutu prefabi yok, sabit yukseklik " + yedek); return yedek; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.transform.position = Vector3.zero;
        g.transform.rotation = Quaternion.identity;
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        float ofset = yedek;
        if (rs.Length > 0)
        {
            float altY = rs.Min(r => r.bounds.min.y);
            ofset = -altY + 0.005f;
        }
        Object.DestroyImmediate(g);
        L(string.Format(C, "Kutu {0}: taban ofseti {1:F3}", prefab.name, ofset));
        return ofset;
    }

    static void OyuncuyuTasi()
    {
        var cc = Object.FindObjectsOfType<CharacterController>().FirstOrDefault(c => c.GetComponent<Dusman>() == null && c.GetComponentInParent<Dusman>() == null);
        if (cc == null) { L("UYARI: oyuncu CharacterController bulunamadi"); return; }
        var kok = cc.transform.root;
        Vector3 s = cc.transform.lossyScale;
        float alt = cc.transform.position.y + cc.center.y * s.y - cc.height * 0.5f * s.y;
        Vector3 hedef = new Vector3(OyuncuBaslangic.x, ZeminY(OyuncuBaslangic) + 0.08f, OyuncuBaslangic.z);
        Vector3 fark = new Vector3(hedef.x - cc.transform.position.x, hedef.y - alt, hedef.z - cc.transform.position.z);
        kok.position += fark;
        cc.transform.rotation = Quaternion.identity; // kuzeye (caddeye) baksin
        L("Oyuncu: kok " + kok.name + " -> " + kok.position.ToString("F2") + ", kapsul " + cc.transform.position.ToString("F2"));
    }

    // ---- atmosfer, kamera, son isler ------------------------------------------------------------------------
    static void AtmosferVeKamera()
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null)
        {
            gg.gunduzSkybox = mGunduzGok;
            gg.aksamSkybox = mGeceGok;
            // Gunduz: kapali gok yerine puslu, gunesli ogleden sonra - gunes guclu ve sicak (belirgin golge), ortam
            // biraz dusuk (kontrast), sis gri-mavi degil sicak duman pusu (sehirde yanginlar).
            gg.gunduzYogunluk = 1.35f;
            // Gece: caddenin uzak kismi kapkara kaliyordu. Ay isigi ve ortam biraz guclu, sis daha seyrek ve acik mavi -
            // uzaktaki zombiler sise karsi siluet olarak secilir (karanlik atmosfer korunur).
            gg.geceYogunluk = 0.22f;
            gg.gunduzIsigiRengi = new Color(1f, 0.92f, 0.80f);
            gg.ufukIsigiRengi = new Color(1f, 0.58f, 0.32f);
            gg.geceIsigiRengi = new Color(0.42f, 0.5f, 0.78f);
            gg.gunduzAmbient = new Color(0.60f, 0.63f, 0.70f);
            gg.geceAmbient = new Color(0.30f, 0.34f, 0.47f);
            gg.gunduzFog = new Color(0.66f, 0.64f, 0.60f);
            gg.geceFog = new Color(0.055f, 0.07f, 0.10f);
            gg.gunduzFogYog = 0.0085f;
            gg.geceFogYog = 0.015f;
            gg.gunduzParlaklik = 1f;
            gg.aksamParlaklik = 1f;
            var ou = gg.GetComponent<OrtamIsigiUyumu>();
            if (ou == null) ou = gg.gameObject.AddComponent<OrtamIsigiUyumu>();
            ou.gunduzYansima = mGunduzKup;
            ou.geceYansima = mGeceKup;
            EditorUtility.SetDirty(ou);
            var gs = gg.GetComponent<GokyuzuGunesi>();
            if (gs == null) gs = gg.gameObject.AddComponent<GokyuzuGunesi>();
            gs.gunes = gg.gunes;
            EditorUtility.SetDirty(gs);
            EditorUtility.SetDirty(gg);
        }
        else L("UYARI: GeceGunduzSistemi yok");

        // Editorde (Play'e basmadan) da gunduz gibi gorunsun
        RenderSettings.skybox = mGunduzGok;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.66f, 0.64f, 0.60f);
        RenderSettings.fogDensity = 0.0085f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        var amb = new Color(0.60f, 0.63f, 0.70f);
        RenderSettings.ambientSkyColor = amb * 1.15f; RenderSettings.ambientEquatorColor = amb * 0.85f; RenderSettings.ambientGroundColor = amb * 0.5f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = mGunduzKup;
        RenderSettings.reflectionIntensity = 1f;
        var gunes = gg != null ? gg.gunes : Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (gunes != null)
        {
            RenderSettings.sun = gunes;
            gunes.transform.rotation = Quaternion.Euler(52f, 160f, 0f);
            gunes.intensity = 1.35f;
            gunes.color = new Color(1f, 0.92f, 0.80f);
            gunes.shadows = LightShadows.Soft;
        }
        KulParcaciklari();

        // Post-processing: ton esleme, renk, bloom, vinyet, film greni
        string pYol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_Atmosfer.asset";
        AssetDatabase.DeleteAsset(pYol);
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profil, pYol);
        var tm = profil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = profil.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.3f); ca.contrast.Override(12f); ca.saturation.Override(-12f); ca.colorFilter.Override(new Color(1f, 0.98f, 0.95f));
        var wb = profil.Add<WhiteBalance>(true); wb.temperature.Override(2f); wb.tint.Override(1f);
        var bl = profil.Add<Bloom>(true); bl.threshold.Override(1.1f); bl.intensity.Override(0.35f); bl.scatter.Override(0.6f);
        var vg = profil.Add<Vignette>(true); vg.intensity.Override(0.26f); vg.smoothness.Override(0.45f);
        var fg = profil.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.15f); fg.response.Override(0.8f);
        foreach (var bilesen in profil.components) AssetDatabase.AddObjectToAsset(bilesen, profil);
        EditorUtility.SetDirty(profil);
        var vgo = new GameObject("KarantinaSokagi_Atmosfer");
        var vol = vgo.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 1f; vol.sharedProfile = profil;

        // Gece katmani: agirligi gece agirligini izler (GeceAtmosferi)
        string gYol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_GeceAtmosfer.asset";
        AssetDatabase.DeleteAsset(gYol);
        var gece = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(gece, gYol);
        var gca = gece.Add<ColorAdjustments>(true);
        gca.postExposure.Override(1.15f); gca.contrast.Override(6f); gca.saturation.Override(-36f); gca.colorFilter.Override(new Color(0.84f, 0.91f, 1f));
        var gwb = gece.Add<WhiteBalance>(true); gwb.temperature.Override(-16f); gwb.tint.Override(4f);
        var gbl = gece.Add<Bloom>(true); gbl.threshold.Override(0.85f); gbl.intensity.Override(0.65f); gbl.scatter.Override(0.68f);
        var gvg = gece.Add<Vignette>(true); gvg.intensity.Override(0.34f); gvg.smoothness.Override(0.5f);
        foreach (var bilesen in gece.components) AssetDatabase.AddObjectToAsset(bilesen, gece);
        EditorUtility.SetDirty(gece);
        var ggo = new GameObject("KarantinaSokagi_GeceAtmosfer");
        var gvol = ggo.AddComponent<Volume>();
        gvol.isGlobal = true; gvol.priority = 2f; gvol.weight = 0f; gvol.sharedProfile = gece;
        ggo.AddComponent<GeceAtmosferi>();

        // Oyuncu kamerasinda post-processing ac (eski sahnede kapali).
        foreach (var cam in Object.FindObjectsOfType<Camera>())
        {
            if (!cam.CompareTag("MainCamera")) continue;
            var ek = cam.GetUniversalAdditionalCameraData();
            ek.renderPostProcessing = true;
            EditorUtility.SetDirty(ek);
            L("Kamera: " + cam.name + " fov=" + cam.fieldOfView + " far=" + cam.farClipPlane + " post=acik");
        }
    }

    static void NavMeshPisir()
    {
        var yuzey = cevre.gameObject.AddComponent<NavMeshSurface>();
        yuzey.agentTypeID = 0;
        yuzey.collectObjects = CollectObjects.Children;
        yuzey.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        yuzey.layerMask = ~0;
        yuzey.BuildNavMesh();
        string yol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_NavMesh.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(yuzey.navMeshData, yol);
        EditorUtility.SetDirty(yuzey);
        var tri = NavMesh.CalculateTriangulation();
        L("NavMesh: " + tri.vertices.Length + " kose, " + tri.indices.Length / 3 + " ucgen");
    }

    static void Istatistik()
    {
        foreach (var g in new[] { grpZemin, grpBina, grpEsya, grpIsik, grpBitki, grpYama, grpDinamik })
        {
            long tri = 0; int rend = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                rend++;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) tri += mf.sharedMesh.GetIndexCount(i) / 3;
            }
            L(string.Format(C, "Grup {0}: {1} cizici, {2:N0} ucgen", g.name, rend, tri));
        }
        L("Isik sayisi: " + Object.FindObjectsOfType<Light>().Length);
    }
}
