using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// jeneratör onarımının kolları: pompalının kolları (eldivenli yumruk) + sağ elde kodla modellenen açık ağızlı İngiliz anahtarı
// (Oyun > Tamir > Kollari kur). Animasyon yok, pozlar JeneratorOnarim.Pozlar'da (BombaKollari IK'siyle oynar)
public static class TamirKurulum
{
    const string Kaynak = "Assets/Prefab/Weapons/Pompalı.prefab";
    const string Hedef = "Assets/Resources/TamirKollari.prefab";
    const string Klasor = "Assets/Model/Tamir/";
    const string MeshYolu = Klasor + "TamirAnahtari.asset", MalYolu = Klasor + "TamirAnahtari.mat";
    const string PozSahnesi = "Assets/Scenes/SampleScene.unity";
    static readonly string[] Parmaklar = { "index", "middle", "ring", "pinky" };

    [MenuItem("Oyun/Tamir/Kollari kur")]
    public static void Kur()
    {
        Directory.CreateDirectory(Klasor);
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(Kaynak);
        if (kaynak == null) { Debug.LogError("TamirKurulum: " + Kaynak + " yok"); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "TamirKollari";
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

        // iki el de yumruk (pompalıda işaret parmağı tetikte, sol el açıktı)
        for (int i = 1; i <= 3; i++)
        {
            Transform isaret = Bul($"index_0{i}_r"), orta = Bul($"middle_0{i}_r");
            if (isaret != null && orta != null) isaret.localRotation = orta.localRotation;
        }
        foreach (string p in Parmaklar.Concat(new[] { "thumb" }))
            for (int i = 1; i <= 3; i++)
            {
                Transform r = Bul($"{p}_0{i}_r"), l = Bul($"{p}_0{i}_l");
                if (r != null && l != null) l.localRotation = r.localRotation;
            }
        // sol avuç panele dayanacak: parmaklar yarı açık
        foreach (string p in Parmaklar)
            for (int i = 1; i <= 3; i++)
            {
                Transform l = Bul($"{p}_0{i}_l");
                if (l != null) l.localRotation = Quaternion.Slerp(Quaternion.identity, l.localRotation, 0.35f);
            }
        var eldiven = EldivenKurulum.Malzeme(false);
        if (eldiven != null) EldivenKurulum.KollaraUygula(go, eldiven);

        // anahtar: sap boğum hattı boyunca (işaret -> serçe), kafa işaret parmağı tarafında; geniş yüzü parmak yönüne
        Transform el = Bul("hand_r");
        var parmaklar = el.GetComponentsInChildren<Transform>(true).Where(t => t != el && !t.name.Contains("thumb") && !t.name.EndsWith("_end")).ToArray();
        Vector3 merkez = parmaklar.Aggregate(Vector3.zero, (s, t) => s + t.position) / parmaklar.Length;
        Vector3 eksen = (Bul("index_01_r").position - Bul("pinky_01_r").position).normalized;
        Vector3 parmakYonu = Vector3.ProjectOnPlane(merkez - el.position, eksen).normalized;
        Mesh ag = AnahtarMeshi();
        Material mal = AnahtarMalzemesi();
        var anahtar = new GameObject("TamirAnahtari") { layer = katman };
        anahtar.transform.SetParent(el, false);
        anahtar.transform.rotation = Quaternion.LookRotation(parmakYonu, eksen);
        Vector3 ls = el.lossyScale;
        anahtar.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
        // kavrama: sapın ortası boğumların biraz avuç tarafında
        anahtar.transform.position = merkez - parmakYonu * 0.012f;
        anahtar.AddComponent<MeshFilter>().sharedMesh = ag;
        var mr = anahtar.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mal;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var kollar = go.AddComponent<BombaKollari>();
        kollar.sag = new BombaKollari.Kol { ustKol = Bul("upperarm_r"), altKol = Bul("lowerarm_r"), altKolUc = Bul("lowerarm_r_end"), bilek = Bul("lowerarm_r.001") };
        kollar.sol = new BombaKollari.Kol { ustKol = Bul("upperarm_l"), altKol = Bul("lowerarm_l"), altKolUc = Bul("lowerarm_l_end"), bilek = Bul("lowerarm_l.001") };
        kollar.eldekiBomba = anahtar.transform;
        kollar.pim = null;
        kollar.pimAni = 999f;
        kollar.pozlar = new BombaKollari.Poz[0];

        go.transform.localPosition = kaynak.transform.localPosition;
        Directory.CreateDirectory("Assets/Resources");
        string elAdi = el.name;
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        Debug.Log($"TamirKurulum: {Hedef} kuruldu (anahtar {ag.vertexCount} kose, el {elAdi}, eldiven {(eldiven != null)})");
    }

    public static void KurBatch()
    {
        Kur();
        EditorApplication.Exit(0);
    }

    // ------------------------------------------------------------------ anahtar modeli (metre): sap y ekseninde, açık ağız +y ucunda, kapalı halka -y ucunda
    static Mesh AnahtarMeshi()
    {
        var y = new Yapici();
        // sap: kafaya doğru hafif daralır, iki yanı pahlı
        y.Kutu(new Vector3(0f, -0.005f, 0f), new Vector3(0.0105f, 0.17f, 0.024f), 0.0025f);
        y.Kutu(new Vector3(0f, 0.058f, 0f), new Vector3(0.0105f, 0.05f, 0.03f), 0.002f);
        // açık ağız: taban + iki çene, ağız 22 mm, çeneler hafif açılı
        y.Kutu(new Vector3(0f, 0.092f, 0f), new Vector3(0.0105f, 0.022f, 0.054f), 0.003f);
        foreach (float s in new[] { -1f, 1f })
        {
            var eski = y.m;
            y.m = Matrix4x4.TRS(new Vector3(0f, 0.117f, s * 0.019f), Quaternion.Euler(s * -8f, 0f, 0f), Vector3.one);
            y.Kutu(Vector3.zero, new Vector3(0.0105f, 0.03f, 0.016f), 0.003f);
            y.m = eski;
        }
        // kapalı halka: sekizgen levha, ortası delik gibi koyu çukur
        y.Sekizgen(new Vector3(0f, -0.104f, 0f), 0.021f, 0.0105f);
        y.Sekizgen(new Vector3(0f, -0.104f, 0f), 0.011f, 0.0115f, true);
        Mesh m = y.Mesh("TamirAnahtari");
        var eskiM = AssetDatabase.LoadAssetAtPath<Mesh>(MeshYolu);
        if (eskiM == null) { AssetDatabase.CreateAsset(m, MeshYolu); return m; }
        EditorUtility.CopySerialized(m, eskiM);
        eskiM.name = "TamirAnahtari";
        EditorUtility.SetDirty(eskiM);
        Object.DestroyImmediate(m);
        return eskiM;
    }

    static Material AnahtarMalzemesi()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(MalYolu);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, MalYolu); }
        m.shader = sh;
        // yıpranmış çelik: koyu gri, metal, orta parlak
        m.SetColor("_BaseColor", new Color(0.42f, 0.43f, 0.44f));
        m.SetFloat("_Metallic", 0.85f);
        m.SetFloat("_Smoothness", 0.52f);
        EditorUtility.SetDirty(m);
        return m;
    }

    class Yapici
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        public Matrix4x4 m = Matrix4x4.identity;

        void Yuz(Vector3[] p, Vector3 normal)
        {
            Vector3 wn = m.MultiplyVector(normal).normalized;
            int b = v.Count;
            foreach (var q in p) { v.Add(m.MultiplyPoint3x4(q)); n.Add(wn); uv.Add(new Vector2(q.y * 8f, q.z * 8f)); }
            for (int i = 1; i < p.Length - 1; i++)
            {
                Vector3 cr = Vector3.Cross(v[b + i] - v[b], v[b + i + 1] - v[b]);
                if (Vector3.Dot(cr, wn) < 0f) { t.Add(b); t.Add(b + i + 1); t.Add(b + i); }
                else { t.Add(b); t.Add(b + i); t.Add(b + i + 1); }
            }
        }

        public void Kutu(Vector3 c, Vector3 boyut, float pah)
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
                    Yuz(pts, nn);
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
                            Yuz(pts, nn.normalized);
                        }
                }
            foreach (int sx in S) foreach (int sy in S) foreach (int sz in S)
                Yuz(new[] { P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2) }, new Vector3(sx, sy, sz).normalized);
        }

        // x ekseninde kalınlığı olan sekizgen levha (y-z düzleminde); ic: içe bakan çukur (normaller ters, koyu görünsün)
        public void Sekizgen(Vector3 c, float r, float kalinlik, bool ic = false)
        {
            float h = kalinlik * 0.5f;
            var on = new Vector3[8]; var arka = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                on[i] = c + new Vector3(h, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                arka[i] = c + new Vector3(-h, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            if (!ic)
            {
                Yuz(on, Vector3.right);
                Yuz(arka.Reverse().ToArray(), Vector3.left);
            }
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                Vector3 nn = ((on[i] + on[j]) * 0.5f - c); nn.x = 0f;
                Yuz(new[] { on[i], on[j], arka[j], arka[i] }, ic ? -nn.normalized : nn.normalized);
            }
        }

        public Mesh Mesh(string ad)
        {
            var mesh = new Mesh { name = ad };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0, true);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // pompalının sahnedeki (oyundaki) duruşu: parmaklar bind pozunda kalmasın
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
        Transform silah = gm != null ? gm.Weapons[1].transform : null;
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
        else Debug.LogWarning("TamirKurulum: sahnede Pompali bulunamadi, parmaklar bind pozunda kalacak");
        if (acilan.HasValue) EditorSceneManager.CloseScene(acilan.Value, true);
        Debug.Log($"TamirKurulum: oyundaki pozdan {adet} kemik kopyalandi");
    }
}
