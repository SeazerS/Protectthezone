using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (kopyada, sessiz) 07.12 Fable F2: Low / Very Low'da ana isik kapali. Sahneyi oynatir, giris sinematigi bitince ayni kameradan
// kalite 0 / 1 / 2 / 5 karelerini 1280x720 ceker ve ortalama parlakligi (Rec.709 luma, 0-255) yazar. Low, Medium'un ~%60'inin altindaysa
// ya da zombi / yol secilmiyorsa Low ve Very Low'da m_MainLightRenderingMode: 1 yapilacak. -kkOut <klasor> -kkSahne <sahne yolu>
public static class KaliteKare
{
    static string cikti, sahne;
    static int kare, hazirKare = -1;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly int[] Duzeyler = { 0, 1, 2, 5 };
    static int sira = -1, bekle;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-kkOut") ?? "E:/ptz_out/kalite_kare";
        sahne = Arg("-kkSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static double Cek(int q)
    {
        var kam = Camera.main;
        if (kam == null) { L("kamera yok"); return -1; }
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        var e = kam.targetTexture; kam.targetTexture = rt; kam.Render(); kam.targetTexture = e;
        var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var onceki = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = onceki;
        var px = t.GetPixels32();
        double top = 0; int karanlik = 0;
        foreach (var c in px) { double y = 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b; top += y; if (y < 8) karanlik++; }
        File.WriteAllBytes(Path.Combine(cikti, $"kalite_{q}_{QualitySettings.names[q].Replace(' ', '_')}.jpg"), t.EncodeToJPG(88));
        UnityEngine.Object.DestroyImmediate(t);
        rt.Release();
        double ort = top / px.Length;
        L($"kalite {q} {QualitySettings.names[q],-10} ortalama parlaklik {ort:F2} / 255, cok karanlik (<8) piksel %{100.0 * karanlik / px.Length:F1}; zombi {Dusman.Hepsi.Count}; kamera {kam.name} {kam.transform.position}");
        return ort;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (hazirKare < 0)
            {
                if ((kare > 60 && !GirisSahnesi.Oynuyor) || kare > 3000) { hazirKare = kare; L($"giris bitti (oynuyor={GirisSahnesi.Oynuyor}), 6 sn oyun bekleniyor"); }
                return;
            }
            if (kare < hazirKare + 180) return;
            if (bekle > 0) { bekle--; return; }
            if (sira >= 0 && sira < Duzeyler.Length) Cek(Duzeyler[sira]);
            sira++;
            if (sira >= Duzeyler.Length) { L("BITTI"); EditorApplication.Exit(0); return; }
            QualitySettings.SetQualityLevel(Duzeyler[sira], true);
            bekle = 6;
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.Exit(3); }
    }
}
