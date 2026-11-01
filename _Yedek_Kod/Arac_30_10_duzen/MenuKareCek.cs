using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): menudeki harita karti icin oyun ici kareler. -mkOut <klasor> -mkSahne <yol>
public static class MenuKareCek
{
    static string cikti, sahne;
    static int kare;
    static Camera kam;
    static readonly (string ad, Vector3 goz, Vector3 hedef)[] Acilar =
    {
        ("G_yanan_arac", new Vector3(20f, 2.8f, -8f), new Vector3(34f, 1.2f, 12f)),
        ("H_us_onu", new Vector3(8f, 3f, -50f), new Vector3(9f, 1.6f, -8f)),
        ("I_bati_sokak", new Vector3(-30f, 3f, -32f), new Vector3(-28f, 2f, 20f)),
        ("J_dogu_sokak", new Vector3(62f, 3f, -42f), new Vector3(58f, 2f, 12f)),
        ("K_meydandan_guney", new Vector3(30f, 3.5f, 22f), new Vector3(8f, 1f, -24f)),
        ("L_elektrik_kutusu", new Vector3(44f, 2.8f, -52f), new Vector3(54f, 0.8f, -68f)),
    };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    // ana menudeki harita secim panelini cek (overlay canvas batchmode'da cizilmiyor: kameraya bagla)
    public static void Panel()
    {
        cikti = Arg("-mkOut") ?? "X:/menu";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        EditorApplication.update += PanelTick;
        EditorApplication.isPlaying = true;
    }

    static void PanelTick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 20) { Object.FindObjectOfType<AnaMenu>().Oyna(); return; }
            if (kare == 30)
            {
                var go = new GameObject("PanelKamerasi");
                kam = go.AddComponent<Camera>();
                kam.clearFlags = CameraClearFlags.SolidColor;
                kam.backgroundColor = Color.black;
                kam.cullingMask = ~0;
                kam.nearClipPlane = 0.05f;
                kam.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas))
                { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = kam; cv.planeDistance = 5f; }
                Canvas.ForceUpdateCanvases();
                return;
            }
            if (kare < 34) return;
            Canvas.ForceUpdateCanvases();
            var rt = kam.targetTexture;
            kam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            kam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(cikti, "menu_harita_panel.png"), tex.EncodeToPNG());
            EditorApplication.update -= PanelTick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    public static void Run()
    {
        cikti = Arg("-mkOut") ?? "X:/menu";
        sahne = Arg("-mkSahne") ?? "Assets/Scenes/SampleScene.unity";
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
            if (kare < 30 * 40) return;   // 40 sn: zombiler sahaya dagilsin
            var ana = Camera.main;
            var go = new GameObject("MenuKamerasi");
            kam = go.AddComponent<Camera>();
            kam.fieldOfView = 55f;
            kam.nearClipPlane = 0.2f;
            kam.farClipPlane = 600f;
            kam.allowHDR = true;
            var veri = go.AddComponent<UniversalAdditionalCameraData>();
            veri.renderPostProcessing = true;
            veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (ana != null) { kam.cullingMask = ana.cullingMask; kam.clearFlags = ana.clearFlags; kam.backgroundColor = ana.backgroundColor; }
            foreach (var (ad, goz, hedef) in Acilar)
            {
                kam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(hedef - goz));
                var rt = new RenderTexture(2032, 1048, 24, RenderTextureFormat.ARGB32);
                kam.targetTexture = rt;
                kam.Render();
                kam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(2032, 1048, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 2032, 1048), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                kam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
                rt.Release();
            }
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }
}
