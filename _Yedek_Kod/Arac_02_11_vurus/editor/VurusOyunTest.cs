using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): gercek dalgada zombiler savunmaya gelip hangi vurusla vuruyor, darbe ne zaman, olay mi yedek mi.
// -voOut <klasor> -voSahne <yol> [-voSure 160] [-voKamera x,y,z -voBak x,y,z]
public static class VurusOyunTest
{
    static string cikti;
    static int kare;
    static float sure = 160f, sonrakiCekim;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "vurus_oyun.txt"), sb.ToString()); }
    static Vector3 V(string s) { var p = s.Split(',').Select(x => float.Parse(x, C)).ToArray(); return new Vector3(p[0], p[1], p[2]); }

    class Iz { public float vurusBas = -1f, olum = -1f, darbe = -1f; public int tur; public string durum = "", ad; public bool yedek; }
    static readonly Dictionary<Dusman, Iz> izler = new Dictionary<Dusman, Iz>();
    static readonly FieldInfo fVuruyor = typeof(Dusman).GetField("vuruyor", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo fTur = typeof(Dusman).GetField("vurusTuru", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo fBekliyor = typeof(Dusman).GetField("tekVurusBekliyor", BindingFlags.Instance | BindingFlags.NonPublic);

    // editörde PlayerPrefs gerçek projeyle ortak: test bunlara dokunmasın
    static readonly string[] Anahtarlar =
    {
        "Toplam_Oldurme", "Toplam_Zafer", "YankiAnlatimi",
        "Rekor_KarantinaSokagi_Dalga", "Rekor_KarantinaSokagi_Sure", "Rekor_KarantinaSokagi_Zafer",
        "Rekor_SampleScene_Dalga", "Rekor_SampleScene_Sure", "Rekor_SampleScene_Zafer",
    };
    static readonly Dictionary<string, int?> eski = new Dictionary<string, int?>();

    static void Cikis(int kod)
    {
        foreach (var e in eski) { if (e.Value.HasValue) PlayerPrefs.SetInt(e.Key, e.Value.Value); else PlayerPrefs.DeleteKey(e.Key); }
        PlayerPrefs.Save();
        L("PlayerPrefs geri: " + string.Join(", ", eski.Select(e => e.Key + "=" + (PlayerPrefs.HasKey(e.Key) ? PlayerPrefs.GetInt(e.Key).ToString() : "yok"))));
        EditorApplication.Exit(kod);
    }

    public static void Run()
    {
        cikti = Arg("-voOut") ?? "X:/vurus/oyun";
        Directory.CreateDirectory(cikti);
        foreach (var a in Anahtarlar) eski[a] = PlayerPrefs.HasKey(a) ? PlayerPrefs.GetInt(a) : (int?)null;
        sure = float.Parse(Arg("-voSure") ?? "160", C);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-voSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        Object.FindObjectOfType<GameManager>().girisSahnesi = false;
        Application.logMessageReceived += (m, st, t) => { if (t != LogType.Log) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; rt = new RenderTexture(960, 540, 24); tex = new Texture2D(960, 540, TextureFormat.RGB24, false); return; }
            if (kare == 10)
            {
                cam = Camera.main;
                var brain = cam.GetComponent<CinemachineBrain>();
                if (brain != null) brain.enabled = false;
                foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
                var oyuncu = Object.FindObjectOfType<FirstPersonController>();
                if (oyuncu != null) foreach (var r in oyuncu.GetComponentsInChildren<Renderer>()) r.enabled = false;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var g = Object.FindObjectOfType<GeceGunduzSistemi>();
                if (g != null) g.Saat = 12f;
            }
            if (kare < 10) return;
            if (Arg("-voKamera") != null)
            {
                cam.transform.position = V(Arg("-voKamera"));
                cam.transform.rotation = Quaternion.LookRotation(V(Arg("-voBak")) - cam.transform.position);
                cam.fieldOfView = 46f;
            }

            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null) continue;
                if (!izler.TryGetValue(d, out var iz)) izler[d] = iz = new Iz { ad = d.name.Replace("(Clone)", "") };
                bool vuruyor = (bool)fVuruyor.GetValue(d);
                if (vuruyor && iz.vurusBas < 0f)
                {
                    iz.vurusBas = Time.time;
                    iz.tur = (int)fTur.GetValue(d);
                }
                if (iz.vurusBas >= 0f && iz.durum == "" && Time.time - iz.vurusBas > 0.3f)
                {
                    var an = d.GetComponent<Animator>();
                    var s = an.GetCurrentAnimatorStateInfo(0);
                    iz.durum = s.IsName("Saldiri") ? "Saldiri" : s.IsName("Saldiri2") ? "Saldiri2" : s.IsName("Death") ? "Death" : "diger";
                }
                // TekVurus bekleme bayrağını indirir: darbe anı
                if (iz.vurusBas >= 0f && iz.darbe < 0f && !(bool)fBekliyor.GetValue(d))
                {
                    iz.darbe = Time.time;
                    iz.yedek = Time.time - iz.vurusBas > (iz.tur == 1 ? d.ikinciVurusAni : d.vurusAni) + 0.25f;
                }
                if (d.OlduMu && iz.olum < 0f) iz.olum = Time.time;
            }

            if (Time.time >= sonrakiCekim && izler.Values.Any(i => i.vurusBas >= 0f && Time.time - i.vurusBas < 1.6f))
            {
                Cek("v_" + Time.time.ToString("000.0", C).Replace('.', '_'));
                sonrakiCekim = Time.time + 0.2f;
            }
            if (Time.time > sure)
            {
                var vuranlar = izler.Values.Where(i => i.vurusBas >= 0f).ToList();
                foreach (var i in vuranlar)
                    L($"{i.ad,-34} tur={i.tur} durum={i.durum,-9} darbe={(i.darbe >= 0 ? (i.darbe - i.vurusBas).ToString("F2", C) : "-")} sn{(i.yedek ? " (YEDEK)" : "")} olum={(i.olum >= 0 ? (i.olum - i.vurusBas).ToString("F2", C) : "-")}");
                L($"OZET: vuran {vuranlar.Count}, pence {vuranlar.Count(i => i.tur == 1)}, iki el {vuranlar.Count(i => i.tur == 0)}, durum uyusmayan {vuranlar.Count(i => (i.tur == 1) != (i.durum == "Saldiri2") && i.durum != "Death")}, yedekle vuran {vuranlar.Count(i => i.yedek)}, savunma %{GameManager.Instance.AttackHeal * 100f:F0}");
                Cikis(0);
            }
        }
        catch (Exception e) { L("HATA " + e); Cikis(3); }
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }
}
