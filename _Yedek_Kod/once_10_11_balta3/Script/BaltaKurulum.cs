using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// kara balta prefabı: Blender çıktısı (BlenderKaynak/balta_uret.py) + pompalının kolları (Oyun > Balta > Kur)
public static class BaltaKurulum
{
    const string KolKaynagi = "Assets/Prefab/Weapons/Pompalı.prefab";
    const string Hedef = "Assets/Resources/Balta.prefab";
    const string ModelKlasoru = "Assets/Model/Balta/";
    const string PozSahnesi = "Assets/Scenes/SampleScene.unity";
    static readonly string[] Parcalar = { "Kafa", "Sap", "Sargi", "Demir" };
    static readonly string[] Parmaklar = { "index", "middle", "ring", "pinky" };

    // kavrama noktası yumruğun parmak eklemlerinin ortasından avuca doğru bu kadar (yumruk çerçevesi: y sap, z boğum yönü)
    public static Vector3 SagKaydirma = new Vector3(0f, 0.004f, -0.012f);
    public static Vector3 SolKaydirma = new Vector3(0f, 0f, -0.012f);

    [MenuItem("Oyun/Balta/Kur")]
    public static void Kur() => KurKlasor(Path.Combine(Directory.GetCurrentDirectory(), "BlenderKaynak", "balta_cikti"));

    public static void KurBatch()
    {
        string kaynak = Arg("-baltaKaynak") ?? Path.Combine(Directory.GetCurrentDirectory(), "BlenderKaynak", "balta_cikti");
        KurKlasor(kaynak);
        EditorApplication.Exit(0);
    }

    static string Arg(string ad) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void KurKlasor(string kaynak)
    {
        Directory.CreateDirectory(ModelKlasoru);
        Mesh ag = AgKur(kaynak);
        Material mal = MalzemeKur(kaynak);
        if (ag == null || mal == null) { Debug.LogError("BaltaKurulum: model ya da doku yok: " + kaynak); return; }

        var kol = AssetDatabase.LoadAssetAtPath<GameObject>(KolKaynagi);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kol);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Balta";
        go.SetActive(true);
        OyundakiPozuKopyala(go);
        foreach (Transform c in go.transform.Cast<Transform>().ToArray())
            if (c.name != "Game_engine" && c.GetComponent<SkinnedMeshRenderer>() == null) Object.DestroyImmediate(c.gameObject);
        foreach (var mb in go.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);
        Object.DestroyImmediate(go.GetComponent<Animator>());
        int katman = go.layer;
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            katman = smr.gameObject.layer;
        }

        Transform Bul(string ad) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
        IsaretParmagiKapat(Bul);

        // sağ yumruk: sap işaret-serçe hattından geçer, ağız boğumların baktığı yöne
        Cerceve(Bul, "r", SagKaydirma, out Vector3 sagMerkez, out Quaternion sagDonus);
        BasParmagiSar(Bul, sagMerkez, sagDonus * Vector3.up);
        var balta = new GameObject("KaraBalta");
        balta.layer = katman;
        Transform el = Bul("hand_r");
        balta.transform.SetParent(el, false);
        balta.transform.SetPositionAndRotation(sagMerkez, sagDonus);
        Vector3 ls = el.lossyScale;
        balta.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
        balta.AddComponent<MeshFilter>().sharedMesh = ag;
        var mr = balta.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mal;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;

        var kollar = go.AddComponent<BaltaKollari>();
        kollar.sag = new BaltaKollari.Kol { ustKol = Bul("upperarm_r"), altKol = Bul("lowerarm_r"), altKolUc = Bul("lowerarm_r_end"), bilek = Bul("lowerarm_r.001") };
        kollar.sol = new BaltaKollari.Kol { ustKol = Bul("upperarm_l"), altKol = Bul("lowerarm_l"), altKolUc = Bul("lowerarm_l_end"), bilek = Bul("lowerarm_l.001") };
        kollar.balta = balta.transform;
        Transform sb = kollar.sag.bilek;
        kollar.sagTutusKonum = Quaternion.Inverse(sb.rotation) * (sagMerkez - sb.position);
        kollar.sagTutusDonus = Quaternion.Inverse(sb.rotation) * sagDonus;
        Cerceve(Bul, "l", SolKaydirma, out Vector3 solMerkez, out Quaternion solDonus);
        Transform lb = kollar.sol.bilek;
        kollar.solTutusKonum = Quaternion.Inverse(lb.rotation) * (solMerkez - lb.position);
        kollar.solTutusDonus = Quaternion.Inverse(lb.rotation) * solDonus;

        var silah = go.AddComponent<Balta>();
        silah.SilahAdı = "Balta";
        silah.silahAktif = false;
        silah.menzil = 3;
        silah.power = 40f;
        silah.kafaBolgesi = 0.35f;

        go.transform.localPosition = kol.transform.localPosition;
        Vector3 ofsetSag = Bilgi(kollar.sag);
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();

        Debug.Log($"BaltaKurulum: {Hedef} kuruldu. sag tutus {kollar.sagTutusKonum:F4} / {kollar.sagTutusDonus.eulerAngles:F1}, " +
                  $"sol tutus {kollar.solTutusKonum:F4} / {kollar.solTutusDonus.eulerAngles:F1}, bilek kemigi bilek ekleminden {ofsetSag.magnitude:F4} m");
        SesleriBagla();
    }

    static Vector3 Bilgi(BaltaKollari.Kol k) => k.bilek != null && k.altKolUc != null ? k.bilek.position - k.altKolUc.position : Vector3.zero;

    // pompalıda işaret parmağı tetikteydi: orta parmağın kıvrımını alsın
    static void IsaretParmagiKapat(System.Func<string, Transform> bul)
    {
        for (int i = 1; i <= 3; i++)
        {
            Transform isaret = bul($"index_0{i}_r"), orta = bul($"middle_0{i}_r");
            if (isaret != null && orta != null) isaret.localRotation = orta.localRotation;
        }
    }

    // pompalıda baş parmak dışarı açıktı (ağır vuruşta kameraya yakın görünüyor): ucu işaret-orta parmağın orta boğumlarının
    // üstüne gelsin, parmak sapın ve parmakların içinden geçmesin. üç eklemin dönüşü küçük bir aramayla bulunur
    static void BasParmagiSar(System.Func<string, Transform> bul, Vector3 merkez, Vector3 sap)
    {
        Transform[] z = { bul("thumb_01_r"), bul("thumb_02_r"), bul("thumb_03_r"), bul("thumb_03_r_end") };
        Transform i2 = bul("index_02_r"), m2 = bul("middle_02_r");
        if (z.Any(t => t == null) || i2 == null || m2 == null) return;
        Quaternion[] ilk = { z[0].rotation, z[1].rotation, z[2].rotation };
        Vector3 orta = (i2.position + m2.position) * 0.5f - merkez;
        Vector3 ob = Vector3.Project(orta, sap), od = orta - ob;
        Vector3 hedef = merkez + ob + od.normalized * (od.magnitude + 0.014f);

        float Yaricap(Vector3 p) { Vector3 d = p - merkez; return (d - Vector3.Project(d, sap)).magnitude; }
        void Uygula(float[] q)
        {
            for (int j = 0; j < 3; j++)
            {
                var v = new Vector3(q[3 * j], q[3 * j + 1], q[3 * j + 2]);
                z[j].rotation = (v.sqrMagnitude > 1e-12f ? Quaternion.AngleAxis(v.magnitude * Mathf.Rad2Deg, v.normalized) : Quaternion.identity) * ilk[j];
            }
        }
        float Maliyet(float[] q)
        {
            Uygula(q);
            float c = (z[3].position - hedef).sqrMagnitude / (0.004f * 0.004f);
            (Vector3 p, float r)[] noktalar =
            {
                ((z[0].position + z[1].position) * 0.5f, 0.022f), (z[1].position, 0.026f), ((z[1].position + z[2].position) * 0.5f, 0.029f),
                (z[2].position, 0.031f), ((z[2].position + z[3].position) * 0.5f, 0.032f),
            };
            foreach (var (p, r) in noktalar) { float a = Mathf.Max(0f, r - Yaricap(p)) / 0.002f; c += a * a; }
            for (int i = 0; i < q.Length; i++) c += 0.5f * q[i] * q[i];
            return c;
        }

        var en = new float[9];
        float enM = Maliyet(en), adim = 0.25f;
        while (adim > 0.002f)
        {
            bool iyi = false;
            for (int i = 0; i < 9; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    var q = (float[])en.Clone();
                    q[i] += s * adim;
                    float m = Maliyet(q);
                    if (m < enM) { enM = m; en = q; iyi = true; }
                }
            if (!iyi) adim *= 0.6f;
        }
        Uygula(en);
        Debug.Log($"BaltaKurulum: bas parmak ucu hedefe {(z[3].position - hedef).magnitude * 1000f:F1} mm, eklem yaricaplari {Yaricap(z[1].position):F3} {Yaricap(z[2].position):F3} {Yaricap(z[3].position):F3}");
    }

    static void Cerceve(System.Func<string, Transform> bul, string taraf, Vector3 kaydirma, out Vector3 merkez, out Quaternion donus)
    {
        var eklemler = new List<Vector3>();
        foreach (string p in Parmaklar)
            for (int i = 1; i <= 3; i++)
            {
                Transform t = bul($"{p}_0{i}_{taraf}");
                if (t != null) eklemler.Add(t.position);
            }
        Vector3 orta = eklemler.Count > 0 ? eklemler.Aggregate(Vector3.zero, (s, v) => s + v) / eklemler.Count : bul("hand_" + taraf).position;
        Vector3 sap = (bul($"index_01_{taraf}").position - bul($"pinky_01_{taraf}").position).normalized;
        Vector3 bogum = Vector3.ProjectOnPlane(bul($"middle_01_{taraf}").position - bul("hand_" + taraf).position, sap).normalized;
        donus = Quaternion.LookRotation(bogum, sap);
        merkez = orta + donus * kaydirma;
    }

    // ---------------------------------------------------------------- model
    static Mesh AgKur(string kaynak)
    {
        var birlesim = new List<CombineInstance>();
        foreach (string p in Parcalar)
        {
            string yol = Path.Combine(kaynak, p + ".obj");
            if (!File.Exists(yol)) { Debug.LogWarning("BaltaKurulum: yok " + yol); continue; }
            birlesim.Add(new CombineInstance { mesh = ObjOku(yol), transform = Matrix4x4.identity });
        }
        if (birlesim.Count == 0) return null;
        var ag = new Mesh { name = "KaraBalta" };
        ag.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        ag.CombineMeshes(birlesim.ToArray(), true, true);
        ag.RecalculateBounds();
        ag.RecalculateTangents();
        foreach (var c in birlesim) Object.DestroyImmediate(c.mesh);
        string yolAg = ModelKlasoru + "KaraBalta.asset";
        var eski = AssetDatabase.LoadAssetAtPath<Mesh>(yolAg);
        if (eski == null) { AssetDatabase.CreateAsset(ag, yolAg); return ag; }
        eski.Clear();
        EditorUtility.CopySerialized(ag, eski);
        eski.name = "KaraBalta";
        EditorUtility.SetDirty(eski);
        Object.DestroyImmediate(ag);
        return eski;
    }

    // OBJ Blender (x, y, z) -> Unity (x, z, y); takas yansıma olduğu için sarım ters
    static Mesh ObjOku(string yol)
    {
        var v = new List<Vector3>(); var vt = new List<Vector2>(); var vn = new List<Vector3>();
        var kv = new List<Vector3>(); var kuv = new List<Vector2>(); var kn = new List<Vector3>(); var tris = new List<int>();
        var sozluk = new Dictionary<(int, int, int), int>();
        foreach (string s in File.ReadLines(yol))
        {
            if (s.Length < 2) continue;
            string[] p = s.Split(' ');
            switch (p[0])
            {
                case "v": v.Add(new Vector3(F(p[1]), F(p[3]), F(p[2]))); break;
                case "vt": vt.Add(new Vector2(F(p[1]), F(p[2]))); break;
                case "vn": vn.Add(new Vector3(F(p[1]), F(p[3]), F(p[2]))); break;
                case "f":
                    int[] k = new int[3];
                    for (int i = 0; i < 3; i++)
                    {
                        string[] q = p[1 + i].Split('/');
                        var anahtar = (int.Parse(q[0]) - 1, int.Parse(q[1]) - 1, int.Parse(q[2]) - 1);
                        if (!sozluk.TryGetValue(anahtar, out int id))
                        {
                            id = kv.Count;
                            kv.Add(v[anahtar.Item1]);
                            kuv.Add(vt[anahtar.Item2]);
                            kn.Add(vn[anahtar.Item3].normalized);
                            sozluk[anahtar] = id;
                        }
                        k[i] = id;
                    }
                    tris.Add(k[0]); tris.Add(k[2]); tris.Add(k[1]);
                    break;
            }
        }
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(kv); m.SetNormals(kn); m.SetUVs(0, kuv);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    static Material MalzemeKur(string kaynak)
    {
        foreach (string tur in new[] { "Renk", "Normal", "MetalPuruz" })
        {
            string k = Path.Combine(kaynak, "Balta_" + tur + ".png");
            if (!File.Exists(k)) { Debug.LogWarning("BaltaKurulum: doku yok " + k); return null; }
            string yol = ModelKlasoru + "Balta_" + tur + ".png";
            File.Copy(k, yol, true);
            AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(yol) is TextureImporter ti)
            {
                ti.maxTextureSize = 2048;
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
        string myol = ModelKlasoru + "Balta_Malzeme.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(myol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, myol); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelKlasoru + "Balta_Renk.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelKlasoru + "Balta_Normal.png"));
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelKlasoru + "Balta_MetalPuruz.png"));
        m.SetFloat("_Metallic", 1f);
        // gündüz gökyüzü gümüş dövmede ve ağızda mavi ayna gibi duruyordu
        m.SetFloat("_Smoothness", 0.72f);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_WorkflowMode", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Oyun/Balta/Sesleri bagla")]
    public static void SesleriBagla()
    {
        var k = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        if (k == null) { Debug.LogWarning("BaltaKurulum: Resources/SesKutuphanesi yok"); return; }
        AudioClip Ses(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Uretilen/" + ad + ".wav");
        AudioClip[] Liste(string ad, int n) => Enumerable.Range(1, n).Select(i => Ses(ad + "_" + i)).Where(c => c != null).ToArray();
        k.baltaSavur = Liste("balta_savur", 3);
        k.baltaAgirSavur = Ses("balta_agir_savur");
        k.baltaEt = Liste("balta_et", 3);
        k.baltaKemik = Ses("balta_kemik");
        k.baltaDuvar = Liste("balta_duvar", 2);
        k.baltaCek = Ses("balta_cek");
        EditorUtility.SetDirty(k);
        AssetDatabase.SaveAssets();
        Debug.Log($"BaltaKurulum: sesler savur {k.baltaSavur.Length}, agir {k.baltaAgirSavur != null}, et {k.baltaEt.Length}, kemik {k.baltaKemik != null}, duvar {k.baltaDuvar.Length}, cek {k.baltaCek != null}");
    }

    // pompalının oyundaki kavrama pozu (prefab kemikleri bind pozunda, parmaklar açık)
    static void OyundakiPozuKopyala(GameObject go)
    {
        Scene? acilan = null;
        var gm = Object.FindObjectsOfType<GameManager>(true).FirstOrDefault(g => g.Weapons != null && g.Weapons.Length > 1);
        if (gm == null)
        {
            var s = EditorSceneManager.OpenScene(PozSahnesi, OpenSceneMode.Additive);
            acilan = s;
            gm = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameManager>(true)).FirstOrDefault();
        }
        Transform silah = gm != null ? gm.Weapons.Select(w => w != null ? w.transform : null).FirstOrDefault(w => w != null && w.GetComponent<Pompalı>() != null) : null;
        int adet = 0;
        if (silah != null)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var k = silah.Find(AnimationUtility.CalculateTransformPath(t, go.transform));
                if (k == null) continue;
                t.localPosition = k.localPosition;
                t.localRotation = k.localRotation;
                t.localScale = k.localScale;
                adet++;
            }
        }
        else Debug.LogWarning("BaltaKurulum: sahnede Pompali bulunamadi, parmaklar bind pozunda kalacak");
        if (acilan.HasValue) EditorSceneManager.CloseScene(acilan.Value, true);
        Debug.Log($"BaltaKurulum: oyundaki pozdan {adet} kemik kopyalandi");
    }
}
