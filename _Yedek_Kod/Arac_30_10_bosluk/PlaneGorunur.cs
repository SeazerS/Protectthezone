using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Yollar/Plane'i canli macenta (Unlit) yapip haritayi TEPEDEN dik (ortografik) render eder.
// Macenta kalan yer = baska hicbir yuzeyin ortmedigi, oyuncunun gordugu Plane. -pgOut <png> -pgSahne <yol>
// Piksel -> dunya: x = X0 + px * M, z = Z1 - py * M   (X0 = cx - yari, Z1 = cz + yari)
public static class PlaneGorunur
{
    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-pgOut"), sahne = Arg("-pgSahne");
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        var plane = GameObject.Find("Yollar/Plane");
        var mr = plane.GetComponent<MeshRenderer>();
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", new Color(1f, 0f, 1f, 1f));
        mr.sharedMaterial = m;
        const float cx = 16f, cz = -2.5f, yari = 84f;
        int boy = 2048;
        var rt = new RenderTexture(boy, boy, 24, RenderTextureFormat.ARGB32);
        var go = new GameObject("TepeKamera");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = yari; cam.nearClipPlane = 1f; cam.farClipPlane = 300f;
        cam.transform.position = new Vector3(cx, 120f, cz);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(boy, boy, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, boy, boy), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(cikti, tex.EncodeToPNG());
        File.WriteAllText(cikti + ".txt", $"x0={cx - yari} z1={cz + yari} metre/piksel={2f * yari / boy}");
        EditorApplication.Exit(0);
    }
}
