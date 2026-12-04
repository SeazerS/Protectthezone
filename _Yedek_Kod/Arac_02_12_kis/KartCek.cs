using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): harita secme karti icin oyun ici kareler. -kcPlan <ad> -kcOut <klasor>
public static class KartCek
{
    class Plan
    {
        public string sahne;
        public Vector3 goz, hedef;
        public float fov = 50f;
        public bool gece;
        public Vector2 yem;
        public (float x, float z, int tur)[] zombiler;
        public int[] anlar;
        public int simsek = -1;
    }

    static readonly Dictionary<string, Plan> Planlar = new Dictionary<string, Plan>
    {
        ["sehir1"] = new Plan
        {
            sahne = "SampleScene", goz = new Vector3(6f, 1.45f, -48f), hedef = new Vector3(9f, 2.2f, -10f), fov = 48f,
            yem = new Vector2(6f, -51f),
            zombiler = new[] { (3f, -31f, 0), (8.5f, -27f, 1), (13f, -34f, 2), (16f, -40f, 3), (4.5f, -40.5f, 1), (10f, -19f, 0), (0f, -23f, 2) },
            anlar = new[] { 30, 60, 95 }, simsek = 62,
        },
        ["sehir3"] = new Plan
        {
            sahne = "SampleScene", goz = new Vector3(8f, 1.75f, -44.5f), hedef = new Vector3(8.5f, 2.4f, -8f), fov = 50f,
            yem = new Vector2(8f, -47f),
            zombiler = new[] { (2.5f, -36f, 0), (12f, -33f, 1), (15f, -38.5f, 2), (4.5f, -41.5f, 3), (9.5f, -22f, 0), (0.5f, -27f, 4), (17f, -29f, 1) },
            anlar = new[] { 20, 35, 50, 70 }, simsek = 52,
        },
        ["karantina3"] = new Plan
        {
            sahne = "KarantinaSokagi", goz = new Vector3(0.5f, 1.7f, -44.5f), hedef = new Vector3(-0.5f, 2.4f, -5f), fov = 50f, gece = true,
            yem = new Vector2(0.5f, -47f),
            zombiler = new[] { (-2.5f, -31f, 0), (2.2f, -28f, 3), (4.2f, -37f, 2), (-1.2f, -38.5f, 4), (3.5f, -21f, 0), (-4f, -18f, 1), (0.5f, -14f, 3) },
            anlar = new[] { 20, 35, 50, 70 },
        },
        ["sehir2"] = new Plan
        {
            sahne = "SampleScene", goz = new Vector3(24f, 1.6f, -14f), hedef = new Vector3(12f, 2f, 14f), fov = 50f,
            yem = new Vector2(25f, -16f),
            zombiler = new[] { (18f, 4f, 0), (13f, 8f, 1), (21f, 10f, 2), (15f, -2f, 3), (25f, 2f, 1), (10f, 15f, 2) },
            anlar = new[] { 40, 80 }, simsek = 82,
        },
        ["karantina1"] = new Plan
        {
            sahne = "KarantinaSokagi", goz = new Vector3(0.5f, 1.35f, -43f), hedef = new Vector3(-0.5f, 2.4f, -5f), fov = 48f, gece = true,
            yem = new Vector2(0.5f, -46f),
            zombiler = new[] { (-2.5f, -30f, 0), (2f, -27f, 1), (4.5f, -34f, 2), (-0.5f, -37.5f, 3), (3.5f, -21f, 0), (-4f, -18f, 2), (0.5f, -14f, 1) },
            anlar = new[] { 30, 60, 95 },
        },
        ["karantina2"] = new Plan
        {
            sahne = "KarantinaSokagi", goz = new Vector3(1.5f, 1.7f, -12f), hedef = new Vector3(0f, 1.4f, -48f), fov = 46f, gece = true,
            yem = new Vector2(0f, -47f),
            zombiler = new[] { (-1.5f, -22f, 0), (2.5f, -25f, 1), (0f, -29f, 2), (-3f, -31f, 3), (3.5f, -33f, 0), (0.5f, -18f, 1) },
            anlar = new[] { 30, 60, 95 },
        },
    };

    static string cikti, planAd;
    static Plan plan;
    static int kare, spawnKare = -1;
    static Camera kam;
    static GameManager gm;
    static GameObject yem;
    static readonly StringBuilder log = new StringBuilder();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) => log.AppendLine($"[{kare}] {s}");

    public static void Run()
    {
        cikti = Arg("-kcOut") ?? "X:/yagmur/kart";
        planAd = Arg("-kcPlan") ?? "sehir1";
        plan = Planlar[planAd];
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        EditorSceneManager.OpenScene("Assets/Scenes/" + plan.sahne + ".unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static List<GameObject> Kaliplar() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f)
        .Distinct().OrderBy(p => p.name).ToList();

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 3)
            {
                gm = GameManager.Instance;
                if (plan.gece && gm.gunSistemi != null) { gm.gunSistemi.Saat = 0.6f; gm.gunSistemi.enabled = false; }
                return;
            }
            if (kare == 60)
            {
                // oyuncunun silahı / eli kadraja girmesin
                var oyunKam = gm.benimCam != null ? gm.benimCam : Camera.main;
                foreach (var r in oyunKam.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);

                var go = new GameObject("KartKamerasi");
                kam = go.AddComponent<Camera>();
                kam.fieldOfView = plan.fov;
                kam.nearClipPlane = 0.1f;
                kam.farClipPlane = 600f;
                kam.allowHDR = true;
                var veri = go.AddComponent<UniversalAdditionalCameraData>();
                veri.renderPostProcessing = true;
                veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                kam.cullingMask = oyunKam.cullingMask;
                kam.clearFlags = oyunKam.clearFlags;
                kam.transform.SetPositionAndRotation(plan.goz, Quaternion.LookRotation(plan.hedef - plan.goz));
                gm.benimCam = kam;

                yem = new GameObject("KartYem");
                Vector3 yp = new Vector3(plan.yem.x, plan.goz.y, plan.yem.y);
                if (NavMesh.SamplePosition(yp, out NavMeshHit yh, 4f, NavMesh.AllAreas)) yp = yh.position;
                yem.transform.position = yp;
                var kaliplar = Kaliplar();
                L("kaliplar: " + string.Join(",", kaliplar.Select(k => k.name)));
                foreach (var (x, z, tur) in plan.zombiler)
                {
                    Vector3 p = new Vector3(x, plan.goz.y, z);
                    if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
                    Vector3 bak = yp - p; bak.y = 0f;
                    var d = Object.Instantiate(kaliplar[tur % kaliplar.Count], p, Quaternion.LookRotation(bak)).GetComponent<Dusman>();
                    d.DusmanBelirtec(yem);
                }
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                spawnKare = kare;
                L("zombiler kondu: " + plan.zombiler.Length);
                return;
            }
            if (spawnKare < 0) return;
            int k = kare - spawnKare;
            if (plan.simsek > 0 && k == plan.simsek - 1) YagmurluHava.Aktif?.Cak(1f, false);
            if (plan.anlar.Contains(k) || k == plan.simsek)
            {
                // yağmur yeni kameranın çevresinde birikmiş olsun diye ilk anlar 30+ kare sonra
                Cek(k == plan.simsek ? $"{planAd}_simsek" : $"{planAd}_{k:000}");
                L($"cekildi {k}: zombi {Dusman.Hepsi.Count}");
            }
            if (k > Math.Max(plan.anlar.Max(), plan.simsek)) Bitir(0);
        }
        catch (Exception e) { log.AppendLine(e.ToString()); Bitir(3); }
    }

    static void Cek(string ad)
    {
        const int w = 2032, h = 1048;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
    }

    static void Bitir(int kod)
    {
        L("bitti " + kod);
        File.WriteAllText(Path.Combine(cikti, planAd + "_log.txt"), log.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(kod);
    }
}
