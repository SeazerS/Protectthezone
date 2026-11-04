using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, ses kapali): magnum sarjor degisimi kare kare (oyuncu gozu, yakin plan, yandan) + kovan durumlari. -mtOut <klasor>
public static class MagnumTest
{
    static string cikti;
    static int kare, asama;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static SilahTemel magnum;
    static Transform tambur;
    static readonly float[] hedefler = { 0.5f, 0.95f, 1.1f, 1.2f, 1.3f, 1.5f, 1.66f, 1.72f, 1.8f, 1.9f, 2.1f, 2.5f };
    static int hedefNo;
    static int bekle;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "magnum.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-mtOut") ?? "X:/silah/magnum";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0]); };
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
            if (kare < 40) return;
            if (kare == 40)
            {
                gm = GameManager.Instance;
                gm.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                cam = gm.benimCam;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                disKam = new GameObject("DisKamera").AddComponent<Camera>();
                disKam.enabled = false;
                disKam.nearClipPlane = 0.01f;
                disKam.cullingMask = cam.cullingMask & ~(1 << 5);
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                gm.SilahiAnindaDegistir(2);
                return;
            }
            if (bekle > 0) { bekle--; return; }
            switch (asama)
            {
                case 0:
                    magnum = gm.Weapons[2].GetComponent<SilahTemel>();
                    L("silah: " + magnum.GetType().Name);
                    tambur = magnum.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "chamber");
                    var kovanlar = magnum.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Kovan").ToList();
                    L($"Kovan cocuk sayisi {kovanlar.Count}; tambur {(tambur != null)}");
                    // tambur aginda kovan dibi kaldi mi: tambur agindaki pirinc renkli ucgen yok, sadece boyut bilgisi
                    var mf = tambur != null ? tambur.GetComponent<MeshFilter>() : null;
                    L("tambur agi: " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "yok"));
                    Cek("00_dolu");
                    asama = 1; bekle = 20;
                    break;
                case 1:
                    typeof(SilahTemel).GetField("kalanMermi", O).SetValue(magnum, 6);
                    magnum.AtesEt();
                    asama = 2; bekle = 25;
                    break;
                case 2:
                    typeof(SilahTemel).GetField("kalanMermi", O).SetValue(magnum, 2);
                    typeof(SilahTemel).GetField("toplamMermi", O).SetValue(magnum, 30);
                    typeof(SilahTemel).GetMethod("SarjorDegistirBaslat", O).Invoke(magnum, null);
                    L("sarjor basladi");
                    asama = 3;
                    break;
                case 3:
                {
                    var st = magnum.Animatorum.GetCurrentAnimatorStateInfo(0);
                    if (!st.IsName("MermiDegistirme")) { L("sarjor durumu bitti / yok"); asama = 4; bekle = 10; break; }
                    float t = st.normalizedTime * 2.75f;
                    if (hedefNo < hedefler.Length && t >= hedefler[hedefNo])
                    {
                        string ad = $"{hedefNo + 1:00}_t{t:F2}";
                        Cek(ad);
                        Durum(t);
                        hedefNo++;
                    }
                    break;
                }
                case 4:
                    Cek("99_son");
                    Durum(-1f);
                    L("BITTI");
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.update -= Tick; EditorApplication.Exit(3); }
    }

    static void Durum(float t)
    {
        var kv = magnum.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Kovan").ToList();
        var parca = new List<string>();
        foreach (var k in kv)
        {
            var r = k.GetComponent<Renderer>();
            parca.Add($"{k.parent.name.Replace("Magnum_Bos_Kovan", "K")}:{(k.gameObject.activeInHierarchy ? "A" : "-")}{(r != null && r.enabled ? "G" : "x")} {cam.transform.InverseTransformPoint(k.position).ToString("F3")}");
        }
        var popper = magnum.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "popper");
        L($"t={t:F2} popper lp {popper.localPosition.ToString("F4")} | " + string.Join(" | ", parca));
    }

    static void Cek(string ad)
    {
        Render(cam, ad + "_goz");
        if (tambur == null) return;
        // yakin plan: oyuncu gozunden dar acik
        disKam.transform.position = cam.transform.position;
        disKam.transform.rotation = Quaternion.LookRotation(tambur.position - cam.transform.position, cam.transform.up);
        disKam.fieldOfView = 16f;
        Render(disKam, ad + "_yakin");
        // yandan-arkadan (sol arka ust)
        Vector3 p = tambur.position - cam.transform.right * 0.16f + cam.transform.up * 0.08f - cam.transform.forward * 0.12f;
        disKam.transform.position = p;
        disKam.transform.rotation = Quaternion.LookRotation(tambur.position - p, Vector3.up);
        disKam.fieldOfView = 40f;
        Render(disKam, ad + "_yan");
    }

    static void Render(Camera c, string ad)
    {
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }
}
