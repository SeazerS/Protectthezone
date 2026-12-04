using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): harita sec panelini birkac anda cek (simsek, alarm, ustune gelme). -kpOut <klasor>
public static class KartPanelCek
{
    static string cikti;
    static int kare;
    static Camera kam;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-kpOut") ?? "X:/yagmur/panel";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) File.AppendAllText(Path.Combine(cikti, "durum.txt"), "[" + t + "] " + m.Split('\n')[0] + "\n"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static HaritaKartiAtmosfer Kart(string ad) => Object.FindObjectsOfType<HaritaKartiAtmosfer>().FirstOrDefault(k => k.name == ad);
    static void Olay(string ad) { var k = Kart(ad); if (k != null) typeof(HaritaKartiAtmosfer).GetField("sonrakiOlay", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(k, 0f); }

    static void Tick()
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
            if (kare == 40) Cek("panel_1");
            if (kare == 44) Olay("Kart_Sehir");
            if (kare == 46) Cek("panel_2_simsek");
            if (kare == 50) Olay("Kart_Karantina");
            if (kare == 51) Cek("panel_3_kesinti");
            if (kare == 60) { var k = Kart("Kart_Sehir"); k.OnPointerEnter(null); }
            if (kare == 62) Cek("panel_4_parazit");
            if (kare == 140) Cek("panel_5_yakin");
            // 03.12 bölüm 3: yakında kartı üstüne gelme + tıklama (oyun açılmamalı, uyarı + damga sarsılır)
            if (kare == 141) { var k = Kart("Kart_Sehir"); if (k != null) k.OnPointerExit(null); var y = Kart("Kart_Kis"); if (y != null) y.OnPointerEnter(null); }
            if (kare == 150)
            {
                var b = GameObject.Find("Kart_Kis")?.GetComponent<UnityEngine.UI.Button>();
                File.AppendAllText(Path.Combine(cikti, "durum.txt"), "Kart_Kis " + (b != null ? "var" : "YOK") + ", HaritaKartiAtmosfer " + (Kart("Kart_Kis") != null) + "\n");
                if (b != null) b.onClick.Invoke();
            }
            if (kare == 153) Cek("panel_6_yakinda_tik");
            if (kare == 165)
            {
                var m = Object.FindObjectOfType<AnaMenu>();
                File.AppendAllText(Path.Combine(cikti, "durum.txt"), "tiktan sonra yukleniyor=" + typeof(AnaMenu).GetField("yukleniyor", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(m) + " sahne " + EditorSceneManager.GetActiveScene().name + "\n");
                Cek("panel_7_sonra");
            }
            if (kare == 166)
            {
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    static void Cek(string ad)
    {
        Canvas.ForceUpdateCanvases();
        var rt = kam.targetTexture;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
