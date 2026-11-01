using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Gelistirme araci (sadece kopyada): Sehir haritasi (SampleScene) icin Play modunda ekran goruntuleri: tepeden (ortografik),
// oyuncu baslangicindan 4 yon, savunma noktalarindan, rastgele goz hizasi bakislar; gunduz / gece.
// -soOut <klasor> [-soSahne <yol>] [-soGunduz 12.5] [-soGece 0.5] [-soBakislar a,b,c] [-soBinaListe 1]
public static class SehirOnizleme
{
    static string cikti, sahne, sec;
    static int kare, adim;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static float gunduz = 12.5f, gece = 0.5f;
    static List<(string ad, Vector3 p, Vector3 hedef)> bakislar = new List<(string, Vector3, Vector3)>();
    static Vector3 oyuncuKonum;
    static Bounds sinir;
    static int geceAsama, geceKare;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-soOut");
        sahne = Arg("-soSahne") ?? "Assets/Scenes/SampleScene.unity";
        sec = Arg("-soBakislar");
        gunduz = float.Parse(Arg("-soGunduz") ?? "12.5", System.Globalization.CultureInfo.InvariantCulture);
        gece = float.Parse(Arg("-soGece") ?? "0.5", System.Globalization.CultureInfo.InvariantCulture);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Saat(float s)
    {
        var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null) typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static void Cek(Camera c, string ad, int w = 1600, int h = 900)
    {
        if (rt == null || rt.width != w || rt.height != h)
        {
            rt = new RenderTexture(w, h, 24);
            tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        }
        c.targetTexture = rt;
        c.Render();
        c.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static float ZeminY(Vector3 p)
    {
        if (Physics.Raycast(new Vector3(p.x, 60f, p.z), Vector3.down, out RaycastHit h, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return h.point.y;
        return 0.4f;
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
                var go = new GameObject("OnizlemeKamera");
                cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.nearClipPlane = 0.08f; cam.farClipPlane = 900f; cam.fieldOfView = 60f;
                var ek = cam.GetUniversalAdditionalCameraData();
                ek.renderPostProcessing = true;
                ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                Saat(gunduz);
                return;
            }
            if (kare == 5)
            {
                var gm = GameManager.Instance;
                gm.StopAllCoroutines();   // zombi dogmasin
                var fpc = UnityEngine.Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                oyuncuKonum = fpc.transform.position;
                var oyuncuKam = gm.benimCam;
                sb.AppendLine($"oyuncu {oyuncuKonum.ToString("F1")} yaw {fpc.transform.eulerAngles.y:F0} kamera {oyuncuKam.transform.position.ToString("F1")} fov {oyuncuKam.fieldOfView}");
                var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>().Where(r => !(r is ParticleSystemRenderer) && r.enabled && r.gameObject.activeInHierarchy && r.bounds.size.magnitude < 400f).ToArray();
                sinir = new Bounds(oyuncuKonum, Vector3.zero);
                foreach (var r in renderers) sinir.Encapsulate(r.bounds);
                sb.AppendLine($"sahne siniri merkez {sinir.center.ToString("F1")} boyut {sinir.size.ToString("F1")} ({renderers.Length} renderer)");
                if (Arg("-soListe") != null)
                {
                    var liste = new StringBuilder();
                    foreach (var r in renderers.OrderBy(r => r.transform.root.name).ThenBy(r => r.name))
                    {
                        var b = r.bounds;
                        if (b.size.x < 5f && b.size.z < 5f && b.size.y < 5f) continue;
                        string yol = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name;
                        liste.AppendLine($"{yol,-60} c=({b.center.x,6:F1},{b.center.y,5:F1},{b.center.z,6:F1}) s=({b.size.x,5:F1},{b.size.y,4:F1},{b.size.z,5:F1}) mat={string.Join("|", r.sharedMaterials.Where(m => m != null).Select(m => m.name).Take(2))}");
                    }
                    File.WriteAllText(Path.Combine(cikti, "liste.txt"), liste.ToString(), Encoding.UTF8);
                }
                foreach (var ap in gm.EnemyAttackPoint) sb.AppendLine($"saldiri {ap.name} {ap.transform.position.ToString("F1")}");
                foreach (var sp in gm.EnemySpawnPoint) sb.AppendLine($"dogma {sp.name} {sp.transform.position.ToString("F1")}");

                bakislar.Clear();
                Vector3 g = oyuncuKonum + Vector3.up * 1.2f;
                bakislar.Add(("g01_baslangic_K", g, g + Vector3.forward * 20f));
                bakislar.Add(("g02_baslangic_D", g, g + Vector3.right * 20f));
                bakislar.Add(("g03_baslangic_G", g, g + Vector3.back * 20f));
                bakislar.Add(("g04_baslangic_B", g, g + Vector3.left * 20f));
                foreach (var ap in gm.EnemyAttackPoint)
                {
                    Vector3 p = ap.transform.position + new Vector3(0f, 1.2f, 6f);
                    bakislar.Add(("g_savunma_" + ap.name.Replace(" ", ""), p, ap.transform.position + Vector3.up * 1.2f));
                }
                if (!string.IsNullOrEmpty(Arg("-soEk")))
                {
                    foreach (var tk in Arg("-soEk").Split(';'))
                    {
                        // ad,px,pz,hx,hz  (yukseklik zemin + 1.7)
                        var v = tk.Split(',');
                        float px = float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture), pz = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture);
                        float hx = float.Parse(v[3], System.Globalization.CultureInfo.InvariantCulture), hz = float.Parse(v[4], System.Globalization.CultureInfo.InvariantCulture);
                        float hy = v.Length > 5 ? float.Parse(v[5], System.Globalization.CultureInfo.InvariantCulture) : 1.5f;
                        bakislar.Add((v[0], new Vector3(px, ZeminY(new Vector3(px, 0, pz)) + 1.7f, pz), new Vector3(hx, ZeminY(new Vector3(hx, 0, hz)) + hy, hz)));
                    }
                }
                return;
            }
            if (kare < 8) return;

            if (kare == 8) Tepeden("t_gunduz");
            if (kare == 10) { Saat(gece); }
            if (kare == 14) Tepeden("t_gece");
            if (kare == 16) { Saat(gunduz); }
            if (kare >= 20 && adim < bakislar.Count && kare % 2 == 0)
            {
                var b = bakislar[adim];
                if (sec == null || sec.Split(',').Any(s => b.ad.StartsWith(s)))
                {
                    cam.orthographic = false;
                    cam.fieldOfView = 70f;
                    cam.transform.position = b.p;
                    cam.transform.rotation = Quaternion.LookRotation(b.hedef - b.p);
                    Cek(cam, b.ad + "_gunduz");
                }
                adim++;
            }
            // gece gecisi: saati ayarla, lambalar / post-processing birkac kare guncellensin, sonra gece goruntuleri
            if (adim >= bakislar.Count && geceAsama == 0 && Arg("-soGeceBakis") != null) { Saat(gece); geceAsama = 1; geceKare = kare; }
            if (geceAsama == 1 && kare >= geceKare + 6)
            {
                string geceSec = Arg("-soGeceBakis");
                cam.orthographic = false; cam.fieldOfView = 70f;
                foreach (var b in bakislar)
                    if (geceSec.Split(',').Any(s => b.ad.StartsWith(s)))
                    {
                        cam.transform.position = b.p;
                        cam.transform.rotation = Quaternion.LookRotation(b.hedef - b.p);
                        Cek(cam, b.ad + "_gece");
                    }
                geceAsama = 2;
            }
            if (adim >= bakislar.Count && kare > 20 + bakislar.Count * 2 + 4 && (Arg("-soGeceBakis") == null || geceAsama == 2))
            {
                File.WriteAllText(Path.Combine(cikti, "onizleme.txt"), sb.ToString(), Encoding.UTF8);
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

    // ortografik tepeden: tum harita + 4 parca (daha ayrintili)
    static void Tepeden(string ad)
    {
        bool sis = RenderSettings.fog;
        RenderSettings.fog = false;
        TepedenCiz(ad);
        RenderSettings.fog = sis;
    }

    static void TepedenCiz(string ad)
    {
        cam.orthographic = true;
        Vector3 m = sinir.center;
        float boyX = sinir.size.x, boyZ = sinir.size.z;
        cam.transform.position = new Vector3(m.x, 220f, m.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.farClipPlane = 600f;
        // 16:9 -> yatay kapsam = orthoSize * 2 * 16/9
        float orthoZ = Mathf.Max(boyZ * 0.5f, boyX * 0.5f * 9f / 16f) * 1.04f;
        cam.orthographicSize = orthoZ;
        Cek(cam, ad + "_tum", 2400, 1350);
        // 3x2 parca
        float pw = boyX / 3f, pz = boyZ / 2f;
        cam.orthographicSize = Mathf.Max(pz * 0.5f, pw * 0.5f * 9f / 16f) * 1.05f + 2f;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 2; j++)
            {
                cam.transform.position = new Vector3(m.x - boyX / 2f + pw * (i + 0.5f), 220f, m.z - boyZ / 2f + pz * (j + 0.5f));
                Cek(cam, $"{ad}_parca_{i}{j}", 1920, 1080);
            }
    }
}
