using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 15.12 kopyada: her silahla bir kare + iki elin 8 acidan yakin cekimi. -executeMethod EldivenTest2.Run -etOut <klasor> [-etSahne <sahne>] [-etKur 1]
// -etKur 1: once EldivenKurulum.Kur (dokulari kopyada uretir; sonra gercek kopyaya tasinir). Arac_11_11_balta_can\EldivenTest'in surumu
public static class EldivenTest2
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
        // 15.12: -etSolYumruk 1: baltanin sol yumrugu yeniden oturtulur (SolYumrukKurulum), rapor sol_yumruk.txt
        if (Arg("-etSolYumruk") == "1")
        {
            SolYumrukKurulum.Kur();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(cikti, "sol_yumruk.txt"), SolYumrukKurulum.SonRapor);
        }
        if (Arg("-etKur") == "1")
        {
            EldivenKurulum.Kur();
            AssetDatabase.Refresh();
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Model/Eldiven/Eldiven_Kol_Malzeme.mat");
            File.WriteAllText(Path.Combine(cikti, "kurulum.txt"), m != null ? m.shader.name + " | " + string.Join(" ", m.shaderKeywords) + " | spec " + m.GetFloat("_SpecularHighlights") : "malzeme yok");
        }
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
            if (sira >= gm.Weapons.Length) { Yakin(); EditorApplication.update -= Tick; EditorApplication.Exit(0); return; }
            Cagir(gm, "WeaponsChanged", sira);
            adimBas = kare; bekleme = 45;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    // 11.11: eldivene yakından, sağ ve sol el etrafında 8 açı (eldekinin kolları), kameraya bağlı ışıkla
    static void Yakin()
    {
        var silah = gm.Weapons[gm.Weapons.Length - 1];
        var smr = silah.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.sharedMaterials.Any(m => m != null && m.name.Contains("Eldiven")));
        if (smr == null) { File.WriteAllText(Path.Combine(cikti, "yakin_yok.txt"), "eldivenli kol yok"); return; }
        var kam = new GameObject("YakinKamera").AddComponent<Camera>();
        kam.enabled = false; kam.fieldOfView = 35f; kam.nearClipPlane = 0.02f; kam.cullingMask = cam.cullingMask & ~(1 << 5);
        kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.16f, 0.17f, 0.19f);
        var isik = new GameObject("YakinIsik").AddComponent<Light>();
        // 15.12: 2.2 / 0.9 eldiveni beyaza patlatiyordu (eski koyu eldiven bile acik gri); oyun duzeyine yakin
        isik.type = LightType.Point; isik.range = 1.5f; isik.intensity = 0.45f;
        var gun = new GameObject("YakinGunes").AddComponent<Light>();
        gun.type = LightType.Directional; gun.intensity = 0.55f;
        foreach (string elAd in new[] { "hand_r", "hand_l" })
        {
            var el = smr.bones.FirstOrDefault(b => b != null && b.name == elAd);
            var orta = smr.bones.FirstOrDefault(b => b != null && b.name == "middle_02_" + elAd.Substring(5));
            if (el == null) continue;
            Vector3 merkez = orta != null ? Vector3.Lerp(el.position, orta.position, 0.5f) : el.position;
            for (int i = 0; i < 8; i++)
            {
                Vector3 yon = Quaternion.Euler(i % 2 == 0 ? 25f : -30f, i * 45f, 0f) * Vector3.forward;
                kam.transform.position = merkez - yon * 0.32f;
                kam.transform.LookAt(merkez);
                isik.transform.position = kam.transform.position + kam.transform.up * 0.15f + kam.transform.right * 0.1f;
                gun.transform.rotation = Quaternion.LookRotation(yon + Vector3.down * 0.4f);
                var eski = kam.targetTexture;
                kam.targetTexture = rt;
                kam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                kam.targetTexture = eski;
                File.WriteAllBytes(Path.Combine(cikti, $"yakin_{elAd}_{i}.png"), tex.EncodeToPNG());
            }
        }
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
