using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): Play modunda kare suresi + gorunen renderer / alt mesh (~draw call) / ucgen sayimi;
// varyantlar: simdiki, LOD yok sayilir (lodBias 1000), lamba mesafe kirpmasi kapali, kalite High. Her gorus ayri karede.
// -csOut <dosya> -csSahne <yol> -csNokta "x,y,z;..." [-csGece]
public static class CizimSayac
{
    static string cikti, sahne, noktaArg;
    static bool gece;
    static int kare, varyant = -1, gorus;
    static readonly StringBuilder sb = new StringBuilder();
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Vector3[] noktalar;
    static MeshRenderer[] renderlar;
    static Dictionary<MeshRenderer, int> ucgen;
    static Dictionary<int, int> ucgenId;
    static string resimKlasor;
    static Texture2D tam;
    static double msT, enKotu; static long gorunenT, altMeshT, ucgenT, golgeT; static int n;
    static readonly string[] VaryantAdi = { "SIMDIKI", "SIMDIKI tekrar", "LOD yok sayilir (lodBias 1000)", "lamba/sus isigi kirpma KAPALI", "kalite High" };
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-csOut") ?? "X:/cizim.txt";
        sahne = Arg("-csSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        noktaArg = Arg("-csNokta") ?? "0,0,-54;2,0,-22;7,0,4;-3,0,30;-30,0,40";
        gece = Array.IndexOf(Environment.GetCommandLineArgs(), "-csGece") >= 0;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        // ucgen sayisi edit modunda: oyunda statik batching mesh'i birlesik mesh'e ceviriyor
        ucgenId = new Dictionary<int, int>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            int u = 0;
            if (mf != null && mf.sharedMesh != null) for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) u += (int)mf.sharedMesh.GetIndexCount(s) / 3;
            ucgenId[r.GetInstanceID()] = u;
        }
        resimKlasor = Path.Combine(Path.GetDirectoryName(cikti), Path.GetFileNameWithoutExtension(cikti) + "_kareler");
        Directory.CreateDirectory(resimKlasor);
        typeof(GirisSahnesi).GetField("oynandi", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Ciz()
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
    }

    static void VaryantKur(int v)
    {
        QualitySettings.SetQualityLevel(v == 4 ? 3 : 5, true);
        QualitySettings.lodBias = v == 2 ? 1000f : (v == 4 ? 1f : 2f);
        SokakLambasi.mesafeKirpma = v != 3;
        msT = enKotu = 0; gorunenT = altMeshT = ucgenT = golgeT = 0; n = 0;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (gece && kare >= 20)
            {
                var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
                if (gg != null) { gg.gununSuresi = 100000f; if (kare == 20) gg.Saat = 23.5f; }
            }
            if (kare < 90) return;
            if (varyant < 0)
            {
                cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.CompareTag("MainCamera"));
                rt = new RenderTexture(1920, 1080, 24);
                tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
                noktalar = noktaArg.Split(';').Select(s => { var p = s.Split(','); return new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); }).ToArray();
                renderlar = UnityEngine.Object.FindObjectsOfType<MeshRenderer>();
                ucgen = new Dictionary<MeshRenderer, int>();
                foreach (var r in renderlar) ucgen[r] = ucgenId.TryGetValue(r.GetInstanceID(), out int u) ? u : 0;
                tam = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                sb.AppendLine($"== {sahne}  1080p  {(gece ? "GECE 23:30" : "gunduz")}  FOV {cam.fieldOfView:F0}  LODGroup {UnityEngine.Object.FindObjectsOfType<LODGroup>().Length}  UzakIsik {UnityEngine.Object.FindObjectsOfType<UzakIsik>().Length}  MeshRenderer {renderlar.Length}");
                sb.AppendLine("   (gorunen = kameranin cizdigi MeshRenderer, alt mesh ~ draw call, golge = gorunen golge atan)");
                varyant = 0; gorus = 0; VaryantKur(0);
                return;
            }
            int toplamGorus = noktalar.Length * 4;
            int ni = gorus / 4, yi = gorus % 4;
            cam.transform.SetPositionAndRotation(noktalar[ni] + Vector3.up * 1.7f, Quaternion.Euler(0f, yi * 90f, 0f));
            for (int i = 0; i < 3; i++) Ciz();
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 6; i++) Ciz();
            sw.Stop();
            double ms = sw.Elapsed.TotalMilliseconds / 6;
            // karsilastirma kareleri: simdiki ve LOD yok sayilir, her noktanin 0 ve 180 yonu
            if ((varyant == 0 || varyant == 2) && (yi == 0 || yi == 2))
            {
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; tam.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tam.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(resimKlasor, $"n{ni}_y{yi * 90}_{(varyant == 0 ? "lod" : "lodsuz")}.jpg"), tam.EncodeToJPG(88));
            }
            msT += ms; enKotu = Math.Max(enKotu, ms);
            foreach (var r in renderlar)
            {
                if (r == null || !r.isVisible) continue;
                gorunenT++;
                altMeshT += r.sharedMaterials.Length;
                ucgenT += ucgen[r];
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) golgeT++;
            }
            n++;
            gorus++;
            if (gorus >= toplamGorus)
            {
                int acikIsik = UnityEngine.Object.FindObjectsOfType<Light>().Count(l => l.enabled && l.type != LightType.Directional);
                sb.AppendLine($"  {VaryantAdi[varyant],-32} {msT / n,6:F2} ms (en kotu {enKotu,5:F1})  gorunen {gorunenT / n,5}  alt mesh {altMeshT / n,5}  ucgen {ucgenT / n / 1000,5} K  golge {golgeT / n,5}  acik isik {acikIsik}");
                File.WriteAllText(cikti, sb.ToString());
                varyant++; gorus = 0;
                if (varyant >= VaryantAdi.Length) { Bitir(); return; }
                VaryantKur(varyant);
            }
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); Bitir(); }
    }

    static void Bitir()
    {
        File.WriteAllText(cikti, sb.ToString());
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
