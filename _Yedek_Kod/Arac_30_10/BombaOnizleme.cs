using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): BombaKollari pozlarini SampleScene'in oyun kamerasindan kare kare cizer.
// Edit modunda GPU deri guncellenmedigi (BakeMesh de olcegi bozdugu) icin kol modeli CPU'da derilenip cizilir.
// -boOut <klasor> [-boZaman "0,0.1,..."] [-boKur] [-boPoz <json>] [-boYan] [-boSilah <i>]
public static class BombaOnizleme
{
    [System.Serializable]
    class PozDosyasi { public BombaKollari.Poz[] pozlar; }

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-boOut");
        Directory.CreateDirectory(cikti);
        if (a.Contains("-boKur")) BombaKurulum.KollariKur();
        float[] zamanlar = (Arg("-boZaman") ?? "0,0.2,0.32,0.5,0.585,0.62,0.78,1").Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var gm = Object.FindObjectOfType<GameManager>();
        Camera cam = gm.benimCam;
        foreach (var w in gm.Weapons) foreach (var r in w.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        string sadeSilah = Arg("-boSilah");   // karsilastirma: bir silahi gorunur birak
        if (sadeSilah != null) foreach (var r in gm.Weapons[int.Parse(sadeSilah)].GetComponentsInChildren<Renderer>(true)) r.enabled = true;

        var prefab = Resources.Load<GameObject>("BombaKollari");
        var go = (GameObject)Object.Instantiate(prefab, cam.transform, false);
        var pompali = gm.Weapons[1].transform;
        go.transform.localPosition = pompali.localPosition;
        go.transform.localRotation = pompali.localRotation;
        go.transform.localScale = pompali.localScale;
        var kollar = go.GetComponent<BombaKollari>();
        string pozYolu = Arg("-boPoz");
        if (pozYolu != null) kollar.pozlar = JsonUtility.FromJson<PozDosyasi>(File.ReadAllText(pozYolu)).pozlar;
        string donus = Arg("-boDonus");   // pim sonrasi bomba donusu denemesi: "x,y,z"
        if (donus != null)
        {
            var d = donus.Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            kollar.pimSonrasiDonus = new Vector3(d[0], d[1], d[2]);
        }
        kollar.Hazirla();
        var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
        var pisir = new GameObject("Pisirilmis");
        var pmf = pisir.AddComponent<MeshFilter>();
        var pmr = pisir.AddComponent<MeshRenderer>();
        pmr.sharedMaterials = smr.sharedMaterials;
        smr.enabled = false;
        if (sadeSilah != null) foreach (var s in gm.Weapons[int.Parse(sadeSilah)].GetComponentsInChildren<SkinnedMeshRenderer>(true)) { smr = s; pmr.sharedMaterials = s.sharedMaterials; s.enabled = false; }
        var mesh = new Mesh();
        // edit modunda ortam isigi (SH) bos: kameraya bagli dolgu isigi
        var dolgu = new GameObject("Dolgu").AddComponent<Light>();
        dolgu.type = LightType.Point;
        dolgu.range = 6f;
        dolgu.intensity = 3f;
        dolgu.transform.SetParent(cam.transform, false);
        dolgu.transform.localPosition = new Vector3(-0.6f, 0.9f, -0.6f);

        // yandan bakis: kollarin tamami (kamera uzayinda sag-on-yukaridan)
        Camera yan = null;
        if (a.Contains("-boYan"))
        {
            yan = new GameObject("YanKamera").AddComponent<Camera>();
            yan.transform.SetParent(cam.transform, false);
            yan.transform.localPosition = new Vector3(1.0f, 0.35f, 0.75f);
            yan.transform.localRotation = Quaternion.LookRotation(new Vector3(0.05f, -0.2f, 0.35f) - yan.transform.localPosition, Vector3.up);
            yan.fieldOfView = 50f;
            yan.nearClipPlane = 0.05f;
            yan.clearFlags = CameraClearFlags.SolidColor;
            yan.backgroundColor = new Color(0.25f, 0.27f, 0.3f);
            yan.enabled = false;
            yan.cullingMask = 1 << 31;   // sahnedeki direkler araya girmesin: sadece kollar
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
            pisir.layer = 31;
        }

        var rt = new RenderTexture(1280, 720, 24);
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var sb = new StringBuilder();
        Transform T(string ad) => go.GetComponentsInChildren<Transform>(true).First(t => t.name == ad);
        string[] izle = { "upperarm_r", "lowerarm_r", "lowerarm_r_end", "hand_r", "upperarm_l", "lowerarm_l", "lowerarm_l_end", "hand_l", "ElBombasi" };
        foreach (float t in zamanlar)
        {
            if (sadeSilah == null) kollar.Uygula(t);
            Deri(smr, mesh);
            pmf.sharedMesh = mesh;
            Cek(cam, rt, tex, Path.Combine(cikti, $"t{Mathf.RoundToInt(t * 1000):0000}.png"));
            if (yan != null) Cek(yan, rt, tex, Path.Combine(cikti, $"y{Mathf.RoundToInt(t * 1000):0000}.png"));
            sb.Append($"t={t:F3}");
            foreach (var ad in izle)
            {
                Vector3 p = cam.transform.InverseTransformPoint(T(ad).position);
                sb.Append($"  {ad}={p.ToString("F3")}[{p.x / p.z:F2},{p.y / p.z:F2}]");
            }
            sb.AppendLine();
        }
        File.WriteAllText(Path.Combine(cikti, "kemikler.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    static void Cek(Camera c, RenderTexture rt, Texture2D tex, string dosya)
    {
        c.targetTexture = rt;
        c.Render();
        c.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(dosya, tex.EncodeToPNG());
    }

    // CPU'da dunya uzayinda deri (BakeMesh edit modunda olcegi yanlis veriyor): v = sum w * (kemik.localToWorld * bindpose) * v0
    public static void Deri(SkinnedMeshRenderer s, Mesh hedef)
    {
        var m = s.sharedMesh;
        var bp = m.bindposes;
        var kemik = s.bones;
        var mat = new Matrix4x4[kemik.Length];
        for (int i = 0; i < kemik.Length; i++) mat[i] = kemik[i] != null ? kemik[i].localToWorldMatrix * bp[i] : s.transform.localToWorldMatrix;
        var v0 = m.vertices;
        var n0 = m.normals;
        var sayi = m.GetBonesPerVertex();
        var agirlik = m.GetAllBoneWeights();
        var v = new Vector3[v0.Length];
        var n = new Vector3[v0.Length];
        int k = 0;
        for (int i = 0; i < v0.Length; i++)
        {
            Vector3 p = Vector3.zero, q = Vector3.zero;
            for (int j = 0; j < sayi[i]; j++, k++)
            {
                var w = agirlik[k];
                p += w.weight * mat[w.boneIndex].MultiplyPoint3x4(v0[i]);
                q += w.weight * mat[w.boneIndex].MultiplyVector(n0[i]);
            }
            v[i] = p;
            n[i] = q.normalized;
        }
        hedef.Clear();
        hedef.vertices = v;
        hedef.normals = n;
        hedef.uv = m.uv;
        hedef.subMeshCount = m.subMeshCount;
        for (int i = 0; i < m.subMeshCount; i++) hedef.SetTriangles(m.GetTriangles(i), i);
        hedef.RecalculateBounds();
    }

    // Kol modelinin hangi kemiklere bagli oldugunu dokumler (kemik basina tepe sayisi / agirlik toplami).
    public static void AgirlikDokumu()
    {
        var p = Resources.Load<GameObject>("BombaKollari");
        var s = p.GetComponentInChildren<SkinnedMeshRenderer>();
        var m = s.sharedMesh;
        var sayi = m.GetBonesPerVertex();
        var agirlik = m.GetAllBoneWeights();
        var toplam = new float[s.bones.Length];
        var baskin = new int[s.bones.Length];
        int k = 0;
        for (int i = 0; i < m.vertexCount; i++)
        {
            int en = -1; float enW = 0f;
            for (int j = 0; j < sayi[i]; j++, k++)
            {
                toplam[agirlik[k].boneIndex] += agirlik[k].weight;
                if (agirlik[k].weight > enW) { enW = agirlik[k].weight; en = agirlik[k].boneIndex; }
            }
            if (en >= 0) baskin[en]++;
        }
        var sb = new StringBuilder();
        for (int i = 0; i < s.bones.Length; i++) sb.AppendLine($"{s.bones[i].name,-18} toplam {toplam[i],8:F1} baskin {baskin[i]}");
        File.WriteAllText(System.Environment.GetCommandLineArgs().SkipWhile(x => x != "-boOut").Skip(1).First() + "/agirlik.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
