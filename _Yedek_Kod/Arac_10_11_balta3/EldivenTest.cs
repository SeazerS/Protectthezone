using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// kopyada: her silahla bir kare (eldiven / kol boyasi gorunumu). -executeMethod EldivenTest.Run -etOut <klasor> [-etSahne <sahne>]
public static class EldivenTest
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string cikti;
    static int kare, adimBas, sira;
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static int bekleme;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-etOut") ?? "X:/eldiven_test";
        string sahne = Arg("-etSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).SetValue(null, true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 40) return;
            if (kare == 40)
            {
                gm = UnityEngine.Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                cam = gm.benimCam;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                var kanvas = gm.EnemyCounter.canvas.rootCanvas;
                kanvas.renderMode = RenderMode.ScreenSpaceCamera; kanvas.worldCamera = cam; kanvas.planeDistance = 0.5f;
                cam.cullingMask |= 1 << 5;
                Cagir(gm, "LoadStage", 0, 2f, false);
                gm.StopAllCoroutines();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) UnityEngine.Object.Destroy(d.gameObject);
                sira = 0; bekleme = 30; adimBas = kare;
                Cagir(gm, "WeaponsChanged", sira);
                return;
            }
            if (kare - adimBas < bekleme || SilahDegistirme.Suruyor) return;
            Cek($"silah_{sira}_{gm.Weapons[sira].name}");
            sira++;
            if (sira >= gm.Weapons.Length) { EditorApplication.update -= Tick; EditorApplication.Exit(0); return; }
            Cagir(gm, "WeaponsChanged", sira);
            adimBas = kare; bekleme = 45;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    static void Cek(string ad)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }
}
