using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada, ses kapali): giris yazilarini kare kare cek
// -gyOut <klasor> -gySahne <yol> -gyAnlar "t1,t2,..." [-gyG 1280 -gyY 720] [-gyAtla sn]
public static class GirisYaziTest
{
    static string cikti;
    static int kare, gen = 1280, yuk = 720;
    static List<float> anlar;
    static float atla = -1f;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kuruldu, gordu;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-gyOut") ?? "X:/yazi";
        anlar = (Arg("-gyAnlar") ?? "1,2,3").Split(',').Select(s => float.Parse(s.Trim(), C)).ToList();
        if (Arg("-gyG") != null) gen = int.Parse(Arg("-gyG"));
        if (Arg("-gyY") != null) yuk = int.Parse(Arg("-gyY"));
        if (Arg("-gyAtla") != null) atla = float.Parse(Arg("-gyAtla"), C);
        GirisArayuzu.testOrani = gen / (float)yuk;
        GirisSahnesi.Sifirla();
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-gySahne") ?? "Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Warning) sb.AppendLine("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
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
                rt = new RenderTexture(gen, yuk, 24);
                tex = new Texture2D(gen, yuk, TextureFormat.RGB24, false);
                return;
            }
            var g = GirisSahnesi.Aktif;
            if (g == null)
            {
                if ((gordu || kare > 90)) Bitir(gordu ? 0 : 2);
                return;
            }
            gordu = true;
            var cam = Camera.main;
            // tuval bastan kamerada ve sabit boyda: cekerken TMP agi yeniden uretilmesin (harf hareketleri silinirdi)
            if (!kuruldu && g.ArayuzTuvali != null)
            {
                kuruldu = true;
                cam.targetTexture = rt;
                var tv = g.ArayuzTuvali;
                tv.renderMode = RenderMode.ScreenSpaceCamera;
                tv.worldCamera = cam;
                tv.planeDistance = 0.5f;
                if (Arg("-gyIz") != null)
                    TMPro.TMPro_EventManager.TEXT_CHANGED_EVENT.Add(o =>
                    {
                        var tt = o as TMPro.TMP_Text;
                        if (tt == null || tt.name != "Yazi" || tt.transform.parent == null || tt.transform.parent.name != "Vurgu") return;
                        var st = Environment.StackTrace.Split('\n').Skip(2).Take(9).Select(s => s.Trim());
                        sb.AppendLine($"  [degisti] kare {Time.frameCount} t={GirisSahnesi.Aktif?.Zaman:F2}  " + string.Join(" <- ", st));
                    });
                return;
            }
            if (atla >= 0f && g.Zaman >= atla)
            {
                typeof(GirisSahnesi).GetField("atlandi", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, true);
                typeof(GirisSahnesi).GetField("atlaZamani", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, g.Zaman);
                atla = -1f;
            }
            if (anlar.Count > 0 && g.Zaman >= anlar[0])
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, gen, yuk), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(cikti, "y_" + g.Zaman.ToString("00.00", C) + ".png"), tex.EncodeToPNG());
                var vy = g.ArayuzTuvali.transform.Find("Vurgu/Yazi");
                if (vy != null && vy.gameObject.activeInHierarchy)
                {
                    var tmp = vy.GetComponent<TMPro.TextMeshProUGUI>();
                    var mi = tmp.textInfo.meshInfo[0];
                    float top = 0; int n = 0;
                    for (int i = 0; i < tmp.textInfo.characterCount; i++) { var ci = tmp.textInfo.characterInfo[i]; if (!ci.isVisible) continue; top += mi.colors32[ci.vertexIndex].a; n++; }
                    var mesh = tmp.mesh;
                    var mc = mesh != null ? mesh.colors32 : null;
                    float top2 = 0; if (mc != null) foreach (var c in mc) top2 += c.a;
                    sb.AppendLine($"t={g.Zaman:F2} vurgu '{tmp.text}' textInfo alfa ort {(n > 0 ? top / n : -1):F0}  mesh alfa ort {(mc != null && mc.Length > 0 ? top2 / mc.Length : -1):F0}  chars {tmp.textInfo.characterCount} olcek {tmp.rectTransform.lossyScale.y:F5}");
                }
                anlar.RemoveAt(0);
            }
            if (anlar.Count == 0) Bitir(0);
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
