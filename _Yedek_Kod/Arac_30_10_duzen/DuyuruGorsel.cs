using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada), Play modunda: her dalga basindaki "DALGA X - ADI" duyurusunun ve boss can barinin ekran goruntusu
// (batchmode'da Overlay Canvas cizilmez: Canvas gecici olarak kamera uzayina alinir). -dgOut <klasor> -dgSahne <yol>
public static class DuyuruGorsel
{
    static string cikti, sahne;
    static int kare, adim;
    static GameManager gm;
    static Camera cam;
    static readonly BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-dgOut") ?? "X:/duyuru";
        sahne = Arg("-dgSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 20) return;
            if (gm == null)
            {
                gm = Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                cam = Camera.main;
                var canvas = Object.FindObjectOfType<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            // adim 0..3: dalga 1 (oyunun ilk duyurusu) + gecisler 1->2 .. 4->5
            if (kare % 6 != 0) return;
            if (adim > 0)
            {
                // onceki yazi ekrana tamamen yerlessin diye 6 kare beklendi; goruntu al
                Cek("dalga_" + adim);
            }
            if (adim >= 5) { EditorApplication.update -= Tick; EditorApplication.isPlaying = false; EditorApplication.Exit(0); return; }
            if (adim == 0) { adim++; return; }   // ilk duyuru zaten gosterildi (gorev metni + dalga 1), asagida Cek("dalga_1")
            gm.HealtBar.fillAmount = adim % 2 == 0 ? 0.35f : 0.8f;
            gm.GetType().GetField("remainingEnemy", Ozel).SetValue(gm, 1);
            gm.EnemyCounterUpdate();
            adim++;
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(3);
        }
    }

    static void Cek(string ad)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1920, 1080, 24);
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
    }
}
