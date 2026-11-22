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

// 21.11 (kopya, Play, sessiz): her dusman prefabini ilk dogma noktalarina koy, 1.5 sn sonra en alcak kemik zemine gore nerede? -zzOut <klasor>
public static class ZombiZeminTest
{
    static string cikti; static int kare, adim, adimBas, hata; static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm; static string sahne = "KarantinaSokagi";
    class Is { public GameObject prefab; public Vector3 pos; public string ad; }
    static readonly List<Is> isler = new List<Is>(); static int sira; static GameObject ornek; static int ornekKare; static int kotu, toplam;
    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-zzOut") ?? "E:/ptz_out/zombizemin"; Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        try { if (!EditorApplication.isPlaying) return; kare++; if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; } Adimlar(); if (kare > 20000) { L("ZAMAN ASIMI"); Bitir(); } }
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
                // dogum dursun: dalga zamani cok ileriye
                var dbf = typeof(GameManager).GetField("dalgaBaslangic", O); if (dbf != null) dbf.SetValue(gm, Time.time + 100000f);
                isler.Clear(); sira = 0;
                var prefablar = new List<GameObject>();
                foreach (var st in gm.Stages)
                {
                    if (st == null) continue;
                    foreach (var f in st.GetType().GetFields(O))
                    {
                        var v = f.GetValue(st);
                        if (v is GameObject[] ag) foreach (var g in ag) if (g && !prefablar.Contains(g)) prefablar.Add(g);
                        if (v is GameObject g1 && g1 != null && f.Name.ToLower().Contains("boss") && !prefablar.Contains(g1)) prefablar.Add(g1);
                    }
                }
                int n = Mathf.Min(4, gm.EnemySpawnPoint != null ? gm.EnemySpawnPoint.Length : 0);
                foreach (var p in prefablar) for (int i = 0; i < n; i++) if (gm.EnemySpawnPoint[i]) isler.Add(new Is { prefab = p, pos = gm.EnemySpawnPoint[i].transform.position, ad = p.name + " @" + gm.EnemySpawnPoint[i].name });
                L("=== " + sahne + " prefab " + prefablar.Count + " nokta " + n + " is " + isler.Count);
                adim = 1; adimBas = kare; ornek = null;
                break;
            case 1:
                if (ornek == null)
                {
                    if (sira >= isler.Count) { adim = 2; return; }
                    var w = isler[sira];
                    ornek = Object.Instantiate(w.prefab, w.pos, Quaternion.identity); ornekKare = kare; return;
                }
                if (kare - ornekKare < 45) return;
                Olc(isler[sira], ornek); Object.Destroy(ornek); ornek = null; sira++;
                break;
            case 2:
                L("BOLUM " + sahne + " sorunlu " + kotu + " / " + toplam);
                if (sahne == "KarantinaSokagi") { sahne = "SampleScene"; gm = null; GameManager.YeniOyunHazirla(); SceneManager.LoadScene("SampleScene"); adim = 0; adimBas = kare; return; }
                L("BITTI hata=" + hata); Bitir();
                break;
        }
    }

    static void Olc(Is w, GameObject o)
    {
        float enAlcak = float.PositiveInfinity; string kemik = "-";
        foreach (var t in o.GetComponentsInChildren<Transform>())
        {
            if (t.GetComponent<ParticleSystem>() != null || t.GetComponent<Light>() != null || t.GetComponent<Canvas>() != null) continue;
            if (t.position.y < enAlcak) { enAlcak = t.position.y; kemik = t.name; }
        }
        Vector3 kokP = o.transform.position;
        float zy = float.NegativeInfinity; string zad = "YOK";
        foreach (var h in Physics.RaycastAll(kokP + Vector3.up * 1.5f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(o.transform) || h.collider.attachedRigidbody != null || h.collider is CharacterController) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            if (h.point.y > zy) { zy = h.point.y; zad = h.collider.name; }
        }
        float fark = float.IsNegativeInfinity(zy) ? 0f : enAlcak - zy;
        toplam++; bool sorun = fark < -0.06f || fark > 0.3f; if (sorun) kotu++;
        L($"{w.ad,-40} kok y={kokP.y:F2} zemin={zy:F2} ({zad}) en alcak={enAlcak:F2} ({kemik}) FARK={fark:F2}{(sorun ? (fark < 0 ? " <-- BATIK" : " <-- HAVADA") : "")}");
    }
    static void Bitir() { EditorApplication.update -= Tick; EditorApplication.Exit(0); }
}

