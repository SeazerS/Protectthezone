using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): oyundaki silah modellerini yandan, dik izdusumle ceker (maske / normal / derinlik / isikli PNG).
// Siluetler mermi kutusu etiketi icin siluet_isle.py ile islenir. -scOut <klasor> [-scEn 2048]
public static class SiluetCek
{
    static readonly (string ad, string yol)[] Silahlar =
    {
        ("keles", "Assets/Prefab/Weapons/FPS-AK47.prefab"),
        ("pompali", "Assets/Prefab/Weapons/Pompalı.prefab"),
        ("magnum", "Assets/Prefab/Weapons/Magnum.prefab"),
        ("sniper", "Assets/Prefab/Weapons/Sniper.prefab"),
    };
    static readonly StringBuilder sb = new StringBuilder();

    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-scOut");
        string cikti = i >= 0 ? a[i + 1] : "X:/siluet";
        int j = Array.IndexOf(a, "-scEn");
        int en = j >= 0 ? int.Parse(a[j + 1]) : 2048;
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var (ad, yol) in Silahlar) Cek(ad, yol, cikti, en);
            File.WriteAllText(Path.Combine(cikti, "bilgi.txt"), sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "bilgi.txt"), sb + "\n\nISTISNA " + e);
            EditorApplication.Exit(3);
        }
    }

    static void Cek(string ad, string yol, string cikti, int en)
    {
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (kalip == null) { sb.AppendLine($"== {ad}: prefab yok {yol}"); return; }
        var kok = (GameObject)Object.Instantiate(kalip);
        kok.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        // silah prefablari kapali duruyor (kusaninca aciliyor)
        kok.SetActive(true);
        sb.AppendLine($"== {ad} ({yol})");

        // secilenler: ozel silah aglari (Assets/Model/Silahlar), acik, kovan / mermi disinda
        var secilen = new List<MeshRenderer>();
        foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : mf != null ? mf.sharedMesh : null;
            string mp = m != null ? AssetDatabase.GetAssetPath(m) : "";
            bool acik = r.gameObject.activeInHierarchy;
            bool al = r is MeshRenderer && acik && m != null && mp.StartsWith("Assets/Model/Silahlar/") && !m.name.Contains("Kovan") && !m.name.EndsWith("_Mermi");
            sb.AppendLine($"  {(al ? "+" : "-")} {Yol(r.transform, kok.transform)} [{r.GetType().Name}] mesh {(m != null ? m.name : "-")} ({mp}) acik {acik} enabled {r.enabled}");
            if (al) { secilen.Add((MeshRenderer)r); r.enabled = true; }
            else r.enabled = false;
        }
        foreach (var ps in kok.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
        foreach (var l in kok.GetComponentsInChildren<Light>(true)) l.enabled = false;
        if (secilen.Count == 0) { sb.AppendLine("  SECILEN YOK"); Object.DestroyImmediate(kok); return; }

        // eksenler: kose noktalarinin temel bilesenleri (uzun eksen = namlu, en ince = yan)
        var noktalar = new List<Vector3>();
        foreach (var r in secilen)
        {
            var m = r.GetComponent<MeshFilter>().sharedMesh;
            var v = m.vertices;
            int adim = Mathf.Max(1, v.Length / 4000);
            for (int k = 0; k < v.Length; k += adim) noktalar.Add(r.transform.TransformPoint(v[k]));
        }
        Vector3 ort = Vector3.zero;
        foreach (var p in noktalar) ort += p;
        ort /= noktalar.Count;
        var C = new float[3, 3];
        foreach (var p in noktalar)
        {
            Vector3 d = p - ort;
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) C[x, y] += d[x] * d[y];
        }
        Vector3 e1 = Ozvektor(C, false), e3 = Ozvektor(C, true);
        var silah = kok.GetComponentInChildren<SilahTemel>(true);
        Vector3 namlu = silah != null && silah.AtesParticle != null ? silah.AtesParticle.transform.position : ort + kok.transform.forward;
        Vector3 ileri = Vector3.Dot(namlu - ort, e1) >= 0f ? e1 : -e1;
        Vector3 yukari = Vector3.Cross(e3, ileri).normalized;
        if (Vector3.Dot(yukari, kok.transform.up) < 0f) yukari = -yukari;
        Vector3 bakis = Vector3.Cross(ileri, yukari).normalized;
        sb.AppendLine($"  {secilen.Count} parca, {noktalar.Count} nokta; ileri {ileri.ToString("F3")} yukari {yukari.ToString("F3")} bakis {bakis.ToString("F3")} namlu {namlu.ToString("F3")}");

        // kameranin uzayinda kutu
        var don = Quaternion.LookRotation(bakis, yukari);
        var ters = Quaternion.Inverse(don);
        Vector3 min = Vector3.one * 1e9f, max = -Vector3.one * 1e9f;
        foreach (var p in noktalar) { Vector3 q = ters * (p - ort); min = Vector3.Min(min, q); max = Vector3.Max(max, q); }
        // tum koseler (seyreltilmis degil) sinir icin
        foreach (var r in secilen)
        {
            var b = r.bounds;
            for (int c = 0; c < 8; c++)
            {
                Vector3 kose = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                Vector3 q = ters * (kose - ort);
                min.z = Mathf.Min(min.z, q.z); max.z = Mathf.Max(max.z, q.z);
            }
        }
        float boyX = max.x - min.x, boyY = max.y - min.y;
        float pay = 1.06f;
        int boy = Mathf.Max(64, Mathf.RoundToInt(en * boyY / boyX));
        Vector3 orta = ort + don * new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, 0f);
        float uzak = (max.z - min.z) + 2f;
        sb.AppendLine($"  olcu {boyX:F3} x {boyY:F3} x {max.z - min.z:F3} m -> {en}x{boy}");

        var go = new GameObject("SiluetKamera");
        var kam = go.AddComponent<Camera>();
        var ek = go.AddComponent<UniversalAdditionalCameraData>();
        ek.renderPostProcessing = false;
        ek.antialiasing = AntialiasingMode.None;
        kam.orthographic = true;
        kam.orthographicSize = boyY * 0.5f * pay;
        kam.aspect = (float)en / boy;
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        kam.nearClipPlane = 0.01f;
        kam.farClipPlane = uzak + 2f;
        kam.transform.SetPositionAndRotation(orta + don * new Vector3(0f, 0f, min.z - 1f), don);
        kam.enabled = false;
        // en / boy pay ile ayni oranda
        kam.orthographicSize = Mathf.Max(boyY * 0.5f * pay, boyX * 0.5f * pay / kam.aspect);

        var eski = secilen.ToDictionary(r => r, r => r.sharedMaterials);
        var beyaz = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        beyaz.SetColor("_BaseColor", Color.white);
        var nsh = Shader.Find("Hidden/SiluetNormal");
        if (nsh == null) sb.AppendLine("  Hidden/SiluetNormal YOK");
        var nm = nsh != null ? new Material(nsh) : null;
        var dm = nsh != null ? new Material(nsh) : null;
        if (dm != null) { dm.SetFloat("_Mod", 1f); dm.SetFloat("_Yakin", 1f + 0f); dm.SetFloat("_Uzak", 1f + (max.z - min.z)); }

        void Hepsi(Material m) { foreach (var r in secilen) r.sharedMaterials = Enumerable.Repeat(m, eski[r].Length).ToArray(); }
        Hepsi(beyaz); Kaydet(kam, en, boy, false, Path.Combine(cikti, ad + "_maske.png"));
        if (nm != null) { Hepsi(nm); Kaydet(kam, en, boy, true, Path.Combine(cikti, ad + "_normal.png")); }
        if (dm != null) { Hepsi(dm); Kaydet(kam, en, boy, true, Path.Combine(cikti, ad + "_derinlik.png")); }
        // isiksiz renk (albedo): ahsap / metal ayrimi isik parlamasindan etkilenmesin
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        foreach (var r in secilen)
        {
            r.sharedMaterials = eski[r].Select(m =>
            {
                var u = new Material(unlit);
                if (m != null)
                {
                    Texture t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    u.SetTexture("_BaseMap", t);
                    u.SetColor("_BaseColor", c);
                    if (m.HasProperty("_BaseMap")) { u.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); u.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); }
                }
                return u;
            }).ToArray();
        }
        Kaydet(kam, en, boy, false, Path.Combine(cikti, ad + "_albedo.png"));
        foreach (var r in secilen) r.sharedMaterials = eski[r];
        var isik = new GameObject("Isik").AddComponent<Light>();
        isik.type = LightType.Directional;
        isik.intensity = 1.4f;
        isik.transform.rotation = Quaternion.LookRotation(bakis + yukari * -0.8f + ileri * 0.3f, yukari);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.38f);
        Kaydet(kam, en, boy, false, Path.Combine(cikti, ad + "_isikli.png"));
        Object.DestroyImmediate(isik.gameObject);
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(kok);
    }

    static Vector3 Ozvektor(float[,] C, bool enKucuk)
    {
        float iz = C[0, 0] + C[1, 1] + C[2, 2];
        var M = new float[3, 3];
        for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) M[x, y] = enKucuk ? (x == y ? iz : 0f) - C[x, y] : C[x, y];
        Vector3 v = new Vector3(0.577f, 0.581f, 0.574f);
        for (int k = 0; k < 200; k++)
        {
            Vector3 w = new Vector3(M[0, 0] * v.x + M[0, 1] * v.y + M[0, 2] * v.z, M[1, 0] * v.x + M[1, 1] * v.y + M[1, 2] * v.z, M[2, 0] * v.x + M[2, 1] * v.y + M[2, 2] * v.z);
            v = w.normalized;
        }
        return v;
    }

    static void Kaydet(Camera kam, int en, int boy, bool dogrusal, string yol)
    {
        var rt = new RenderTexture(en, boy, 24, RenderTextureFormat.ARGB32, dogrusal ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        kam.targetTexture = rt;
        kam.Render();
        var t = new Texture2D(en, boy, TextureFormat.RGBA32, false, dogrusal);
        RenderTexture.active = rt;
        t.ReadPixels(new Rect(0, 0, en, boy), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(yol, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    static string Yol(Transform t, Transform kok)
    {
        string s = t.name;
        while (t.parent != null && t != kok) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
