using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): ana menu arka plani / harita kartlari icin Play modunda, verilen saatte,
// verilen bakislardan goruntu alir. Bakis: "ad;x,y,z;hx,hy,hz;genislik;yukseklik;fov" ya da konum yerine
// "oyuncu:geri,yukari" (oyuncu kamerasindan geri ve yukari). Bakislar | ile ayrilir.
// -kgSahne <yol> -kgSaat 18.3 -kgOut <klasor> -kgBakislar "..."
public static class KarantinaMenuGorsel
{
    static string cikti;
    static int kare;
    static Camera cam;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-kgOut") ?? "MenuGorsel";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaKurulum.Arg("-kgSahne") ?? KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static Vector3 V(string s)
    {
        var p = s.Split(',').Select(x => float.Parse(x, C)).ToArray();
        return new Vector3(p[0], p[1], p[2]);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
                float saat = float.Parse(KarantinaKurulum.Arg("-kgSaat") ?? "18.3", C);
                if (gg != null) typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, saat);
                cam = new GameObject("MenuGorselKamera").AddComponent<Camera>();
                cam.enabled = false;
                cam.nearClipPlane = 0.08f; cam.farClipPlane = 600f;
                var ek = cam.GetUniversalAdditionalCameraData();
                ek.renderPostProcessing = true;
                ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                // HUD / silah / oyuncu kapsulu gorunmesin (dis kameradan bakiliyor)
                foreach (var gm in Object.FindObjectsOfType<GameManager>())
                    foreach (var w in gm.Weapons) foreach (var r in w.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var cc in Object.FindObjectsOfType<CharacterController>())
                    foreach (var r in cc.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                return;
            }
            if (kare == 75)
            {
                var oyuncu = Camera.main;
                foreach (var b in (KarantinaKurulum.Arg("-kgBakislar") ?? "").Split('|').Where(x => x.Length > 0))
                {
                    var p = b.Split(';');
                    Vector3 konum, hedef;
                    if (p[1].StartsWith("oyuncu:"))
                    {
                        var o = p[1].Substring(7).Split(',').Select(x => float.Parse(x, C)).ToArray();
                        Vector3 ileri = oyuncu.transform.forward; ileri.y = 0f; ileri.Normalize();
                        konum = oyuncu.transform.position - ileri * o[0] + Vector3.up * o[1];
                        hedef = oyuncu.transform.position + ileri * 20f + Vector3.up * (o[1] * 0.25f);
                    }
                    else { konum = V(p[1]); hedef = V(p[2]); }
                    cam.transform.position = konum;
                    cam.transform.rotation = Quaternion.LookRotation(hedef - konum);
                    cam.fieldOfView = float.Parse(p[5], C);
                    KarantinaOnizleme.Cek(cam, int.Parse(p[3]), int.Parse(p[4]), Path.Combine(cikti, p[0] + ".png"));
                }
            }
            if (kare == 77)
            {
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(3);
        }
    }
}
