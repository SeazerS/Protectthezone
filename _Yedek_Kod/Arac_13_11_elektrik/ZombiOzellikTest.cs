using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): polis yelegi (govde / kafa / kol hasari, kirilma) + kadin golgesi (karanlik / fener / lamba)
// -zoOut <klasor>
public static class ZombiOzellikTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";
    static readonly List<Dusman> benim = new List<Dusman>();
    static Dusman polis, kadin;
    static ElFeneri fener;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-zoOut") ?? "X:/elektrik/zombi";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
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
            if (kare < 45) return;
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        cam = gm.benimCam;
        fener = Object.FindObjectOfType<ElFeneri>();
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        adimBas = kare;
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Bak(float yaw, float pitch)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Tasi(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f;
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static Dusman Koy(string tur, Vector3 p)
    {
        var kalip = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(x => x != null && x.name.StartsWith(tur));
        gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
        var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
        benim.Add(d);
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
        d.transform.position = p;
        var ag = d.GetComponent<NavMeshAgent>();
        if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p);
        d.dusmanPower = 0f;
        d.Durdur(true);
        return d;
    }

    static Transform Kemik(Dusman d, HumanBodyBones b) => d.GetComponent<Animator>().GetBoneTransform(b);

    static void FeneriAc(bool ac)
    {
        if (fener == null) return;
        fener.GetType().GetMethod("Ac", O).Invoke(fener, new object[] { ac });
    }

    static float Alfa(Dusman d) { var g = d != null ? d.GetComponent<GolgeZombi>() : null; return g != null ? g.Alfa : -1f; }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                // kuzey yolun ortası, lambalardan uzak: oyuncu (8,-14)'te güneye bakar, zombiler 7 m önünde
                if (G == 1)
                {
                    Tasi(new Vector3(8f, 0.3f, -14f)); Bak(180f, 2f);
                    polis = Koy("copzombie", new Vector3(5f, 0.3f, -21f));
                    kadin = Koy("Zombiegirl", new Vector3(11f, 0.3f, -21f));
                    polis.Durdur(true); kadin.Durdur(true);
                }
                if (G == 3) L($"polis zirh {(polis.GetComponent<ZirhliZombi>() != null)}, kadin golge {(kadin.GetComponent<GolgeZombi>() != null)}, golge malzeme {kadin.GetComponent<GolgeZombi>()?.MalzemeSayisi}, isik olcumu {kadin.GetComponent<GolgeZombi>()?.TestIsik():F2}");
                if (G > 1 && G < 200) { polis.Durdur(true); kadin.Durdur(true); }
                if (G == 40)
                {
                    // zırh: gövde / kafa / kol hasarı
                    var z = polis.GetComponent<ZirhliZombi>();
                    float g1 = polis.HasarSuz(30f, Kemik(polis, HumanBodyBones.Spine), false, polis.transform.position + Vector3.up, false);
                    float k1 = polis.HasarSuz(30f, Kemik(polis, HumanBodyBones.Head), true, polis.transform.position + Vector3.up * 1.6f, false);
                    float a1 = polis.HasarSuz(30f, Kemik(polis, HumanBodyBones.LeftLowerArm), false, polis.transform.position + Vector3.up, false);
                    L($"polis: govde 30 -> {g1:F1} (9 olmali), kafa 30 -> {k1:F1} (30), kol 30 -> {a1:F1} (30); zirh orani {z.ZirhOrani:F2}");
                    float toplam = 0f; int vurus = 0;
                    while (!z.Kirik && vurus < 20) { toplam += polis.HasarSuz(20f, Kemik(polis, HumanBodyBones.Chest), false, polis.transform.position + Vector3.up * 1.2f, false); vurus++; }
                    L($"zirh {vurus} govde vurusunda (20'lik) kirildi mi: {z.Kirik}; gecen toplam {toplam:F0}; sonra govde 30 -> {polis.HasarSuz(30f, Kemik(polis, HumanBodyBones.Spine), false, polis.transform.position + Vector3.up, false):F0} (30)");
                }
                if (G == 50) { etiket = "polis_zirh_kirildi"; Cek(cam); }
                // gölge: karanlıkta alfa, fenerle, yakın lamba
                if (G == 60) Bak(157f, 2f);
                if (G == 90) L($"golge karanlikta alfa {Alfa(kadin):F2} (0.27 civari olmali; gece {gm.gunSistemi.GeceAgirligi:F2}, isik {kadin.GetComponent<GolgeZombi>().TestIsik():F2})");
                if (G == 95) { etiket = "golge_karanlik"; Cek(cam); kadin.GetComponent<GolgeZombi>().TestZorla(0.15f, 1.5f); }
                if (G == 110) { etiket = "golge_zorla015"; Cek(cam); FeneriAc(true); }
                if (G == 150) { L($"fener acik, alfa {Alfa(kadin):F2} (1'e yakin olmali, isik {kadin.GetComponent<GolgeZombi>().TestIsik():F2})"); etiket = "golge_fener"; Cek(cam); FeneriAc(false); }
                if (G == 200)
                {
                    // lambanın dibine: A jeneratörünün projektörü / avlu lambası (bx-4.6, bz-5.6)
                    var ag = kadin.GetComponent<NavMeshAgent>();
                    Vector3 p = new Vector3(3.4f, 0.3f, -72f);
                    if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
                    if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p); else kadin.transform.position = p;
                    kadin.Durdur(true);
                    Tasi(new Vector3(8f, 0.3f, -68f)); Bak(-130f, 4f);
                }
                if (G > 200 && G < 260) kadin.Durdur(true);
                if (G == 250) { L($"lamba dibinde alfa {Alfa(kadin):F2} (yuksek olmali)"); etiket = "golge_lamba"; Cek(cam); }
                if (G == 260) { L("BITTI hata=" + hata); Bitir(); }
                break;
        }
    }

    static void Cek(Camera c)
    {
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(92));
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
