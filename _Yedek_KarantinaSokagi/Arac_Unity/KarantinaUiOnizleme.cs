using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Gelistirme araci (sadece kopyada): bir sahnenin Canvas panellerini (Pause, Settings, GameOver... ya da ana menu
// panelleri) tek tek acip kameraya bagli Canvas ile 1920x1080 render alir; panel cocuklarinin yerlesimini dokumler.
// -kuSahne <yol> -kuOut <klasor> -kuPaneller A,B,C -kuDurumlar A,B,HUD   (HUD = hicbir panel acik degil)
public static class KarantinaUiOnizleme
{
    public static void Run()
    {
        string sahne = KarantinaKurulum.Arg("-kuSahne") ?? "Assets/Scenes/SampleScene.unity";
        string cikti = KarantinaKurulum.Arg("-kuOut") ?? "UiOnizleme";
        var paneller = (KarantinaKurulum.Arg("-kuPaneller") ?? "Pause,Settings,GameOver,Win").Split(',');
        var durumlar = (KarantinaKurulum.Arg("-kuDurumlar") ?? "HUD,Pause,Settings,GameOver,Win").Split(',');
        Directory.CreateDirectory(cikti);
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        var sb = new StringBuilder();

        var canvas = Object.FindObjectsOfType<Canvas>(true).Select(c => c.rootCanvas).Distinct().OrderByDescending(c => c.GetComponentsInChildren<RectTransform>(true).Length).First();
        Camera kam = Camera.main;
        if (kam == null)
        {
            kam = new GameObject("UiKamera").AddComponent<Camera>();
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.backgroundColor = Color.black;
        }
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = kam;
        canvas.planeDistance = 0.3f;
        kam.nearClipPlane = 0.05f;
        kam.cullingMask |= 1 << 5 | 1 << canvas.gameObject.layer;   // menu kamerasi hicbir sey cizmiyor (Overlay); yakalarken UI acik

        foreach (var d in durumlar)
        {
            foreach (var p in paneller)
            {
                var t = Bul(canvas.transform, p);
                if (t != null) t.gameObject.SetActive(p == d);
            }
            var acik = Bul(canvas.transform, d);
            if (acik != null)
            {
                sb.AppendLine("== " + d);
                Dok(acik as RectTransform, 0, sb);
            }
            Canvas.ForceUpdateCanvases();
            foreach (var tm in canvas.GetComponentsInChildren<TMP_Text>(true)) if (tm.isActiveAndEnabled) tm.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
            KarantinaOnizleme.Cek(kam, 1920, 1080, Path.Combine(cikti, d + ".png"));
        }
        File.WriteAllText(Path.Combine(cikti, "yerlesim.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static Transform Bul(Transform kok, string ad)
    {
        var dogrudan = kok.Find(ad);
        if (dogrudan != null) return dogrudan;
        return kok.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
    }

    static void Dok(RectTransform rt, int derin, StringBuilder sb)
    {
        if (rt == null || derin > 2) return;
        var yazi = rt.GetComponent<TMP_Text>();
        var dugme = rt.GetComponent<Button>();
        sb.AppendLine($"{new string(' ', derin * 2)}{rt.name}{(rt.gameObject.activeSelf ? "" : " [pasif]")}  konum {rt.anchoredPosition}  boyut {rt.sizeDelta}  capa {rt.anchorMin}-{rt.anchorMax} pivot {rt.pivot}" +
                      (yazi != null ? $"  yazi \"{yazi.text}\" {yazi.fontSize}pt" : "") + (dugme != null ? "  [dugme]" : ""));
        foreach (Transform c in rt) Dok(c as RectTransform, derin + 1, sb);
    }
}
