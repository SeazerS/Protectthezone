using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// 21.11 (kopya, Play, sessiz): her kutu turunu her dogma noktasina koy, oturunca modelin alt kenari zemine gore nerede? -kzOut <klasor>
public static class KutuZeminTest
{
    static string cikti; static int kare, adim, adimBas, hata; static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm; static string sahne = "KarantinaSokagi";
    class Is { public GameObject prefab; public Vector3 pos; public string ad; }
    static readonly List<Is> isler = new List<Is>(); static int sira; static GameObject ornek; static int ornekKare;
    static int batik, toplam;
    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-kzOut") ?? "E:/ptz_out/kutuzemin"; Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++; if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; }
            Adimlar(); if (kare > 20000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }
    static int G => kare - adimBas;

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != sahne) { if (G > 9000) { L("yuklenmedi"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                if (G == 30 && GirisSahnesi.Oynuyor && GirisSahnesi.Aktif != null) GirisSahnesi.Aktif.GetType().GetMethod("Sonlandir", O).Invoke(GirisSahnesi.Aktif, null);
                if (GirisSahnesi.Oynuyor) return;
                if (G < 60) return;
                isler.Clear(); sira = 0;
                foreach (var mp in Object.FindObjectsOfType<MermiPoint>()) for (int i = 0; i < mp.Point.Count; i++) if (mp.Point[i]) isler.Add(new Is { prefab = mp.OlusanObje, pos = mp.Point[i].transform.position, ad = "mermi " + mp.Point[i].name });
                foreach (var gp in Object.FindObjectsOfType<GranatePoint>()) for (int i = 0; i < gp.GranateBoxPoint.Length; i++) if (gp.GranateBoxPoint[i]) isler.Add(new Is { prefab = gp.GranateBox, pos = gp.GranateBoxPoint[i].transform.position, ad = "bomba " + gp.GranateBoxPoint[i].name });
                foreach (var hp in Object.FindObjectsOfType<Health>()) for (int i = 0; i < hp.HealBoxPoint.Length; i++) if (hp.HealBoxPoint[i]) isler.Add(new Is { prefab = hp.HealBox, pos = hp.HealBoxPoint[i].transform.position, ad = "kit " + hp.HealBoxPoint[i].name });
                L("=== " + sahne + " nokta " + isler.Count);
                adim = 1; adimBas = kare; ornek = null;
                break;
            case 1:
                if (ornek == null)
                {
                    if (sira >= isler.Count) { adim = 2; adimBas = kare; return; }
                    var w = isler[sira]; if (w.prefab == null) { sira++; return; }
                    ornek = Object.Instantiate(w.prefab, w.pos, Quaternion.identity); ornekKare = kare; return;
                }
                if (kare - ornekKare < 36) return;
                Olc(isler[sira], ornek); Object.Destroy(ornek); ornek = null; sira++;
                break;
            case 2:
                L("BOLUM " + sahne + " batik " + batik + " / " + toplam);
                if (sahne == "KarantinaSokagi") { sahne = "SampleScene"; gm = null; GameManager.YeniOyunHazirla(); SceneManager.LoadScene("SampleScene"); adim = 0; adimBas = kare; return; }
                L("BITTI hata=" + hata); Bitir();
                break;
        }
    }

    static void Olc(Is w, GameObject o)
    {
        // modelin alt kenari: parcacik / isik sutunu haric mesh renderer'lar
        bool var = false; Bounds b = new Bounds();
        foreach (var r in o.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || !r.enabled || r.name.Contains("Sutun")) continue;
            if (!var) { b = r.bounds; var = true; } else b.Encapsulate(r.bounds);
        }
        float zy = float.NegativeInfinity; string zad = "YOK";
        foreach (var h in Physics.RaycastAll(w.pos + Vector3.up * 3f, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(o.transform) || h.collider.attachedRigidbody != null || h.collider is CharacterController) continue;
            if (h.collider.GetComponentInParent<SavunmaNoktasi>() != null) continue;
            if (h.point.y > zy) { zy = h.point.y; zad = h.collider.name; }
        }
        float fark = var && !float.IsNegativeInfinity(zy) ? b.min.y - zy : 0f;
        toplam++; if (Mathf.Abs(fark) > 0.03f) batik++;
        L($"{w.ad,-18} nokta y={w.pos.y:F2} zemin={zy:F2} ({zad}) kok y={o.transform.position.y:F2} model alt={(var ? b.min.y.ToString("F2") : "-")} ust={(var ? b.max.y.ToString("F2") : "-")} FARK={fark:F2}{(Mathf.Abs(fark) > 0.03f ? " <-- " + (fark < 0 ? "BATIK" : "HAVADA") : "")}");
    }

    static void Bitir() { EditorApplication.update -= Tick; EditorApplication.Exit(0); }
}
