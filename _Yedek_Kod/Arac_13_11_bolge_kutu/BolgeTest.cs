using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): A / B bolge uyarisi - oyuncu kamerasindan arayuzle kare
// -btOut <klasor> -btSahne <yol>
public static class BolgeTest
{
    static string cikti;
    static int kare, adim, adimBas, vKare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<Dusman> benim = new List<Dusman>();
    static SavunmaNoktasi a, b;
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-btOut") ?? "X:/bolge/test";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-btSahne") ?? "Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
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
            if (kare < 45 || GirisSahnesi.Oynuyor) return;
            if (gm == null) Kur();
            // dalganin kendi zombileri karismasin
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (cam != null) Cek();
            if (kare > 2400) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        var liste = SavunmaNoktasi.Hepsi.Where(s => s != null).OrderBy(s => s.transform.position.x).ToList();
        a = liste[0]; b = liste[liste.Count - 1];
        L($"bolgeler: {a.name} harf '{a.harf}' ad '{a.ad}' / {b.name} harf '{b.harf}' ad '{b.ad}'");
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam = gm.benimCam;
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        adimBas = kare;
    }

    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));

    static void Koy(SavunmaNoktasi s, int n)
    {
        var hedef = gm.EnemyAttackPoint.OrderBy(p => Vector3.Distance(p.transform.position, s.GovdeSiniri.center)).First();
        Vector3 y = s.YuzeyNoktasi(fpc.transform.position);
        for (int i = 0; i < n; i++)
        {
            gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { Kalip(i % 2 == 0 ? "copzombie" : "Zombiegirl") });
            var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
            benim.Add(d);
            Vector3 p = y + Quaternion.Euler(0f, i * 40f - 40f, 0f) * (fpc.transform.position - y).normalized * 2.2f;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position;
            d.transform.position = p;
            var ag = d.GetComponent<NavMeshAgent>();
            if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p);
            d.DusmanBelirtec(hedef);
            d.dusmanPower = 0.001f;
        }
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 dir = (nokta - cam.transform.position).normalized;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, Mathf.Clamp(-Mathf.Asin(dir.y) * Mathf.Rad2Deg, -20f, 20f));
    }

    static void Adimlar()
    {
        int g = kare - adimBas;
        switch (adim)
        {
            case 0: Koy(b, 3); fpc.transform.rotation = Quaternion.identity; etiket = "kuzey"; L("B'ye 3 zombi; oyuncu kuzeye bakiyor"); Sonraki(); break;
            case 1:
                if (b.SaldiranSayisi > 0 && g > 20) { L("B saldiri altinda: " + Durum()); etiket = "B_kuzey"; Sonraki(); }
                else if (g > 600) { L("B'ye ulasamadi: " + Durum()); Sonraki(); }
                break;
            case 2: if (g > 45) { L("serit: " + Durum()); Bak(b.GovdeSiniri.center); etiket = "B_bakis"; Sonraki(); } break;
            case 3: if (g > 50) { L("B'ye bakarken: " + Durum()); Koy(a, 2); Bak(new Vector3(fpc.transform.position.x, 1.5f, fpc.transform.position.z + 30f)); etiket = "AB"; Sonraki(); } break;
            case 4:
                if (a.SaldiranSayisi > 0 && g > 20) { L("iki bolge: " + Durum()); Sonraki(); }
                else if (g > 600) { L("A'ya ulasamadi: " + Durum()); Sonraki(); }
                break;
            case 5: if (g > 50) { L("son: " + Durum()); Bitir(); } break;
        }
    }

    static void Sonraki() { adim++; adimBas = kare; }

    static string Durum()
    {
        var serit = Object.FindObjectsOfType<TextMeshProUGUI>(true).FirstOrDefault(t => t.transform.parent != null && t.transform.parent.name == "SaldiriSeridi");
        var grup = serit != null ? serit.GetComponentInParent<CanvasGroup>() : null;
        var isaretler = Object.FindObjectsOfType<TextMeshProUGUI>(true).Where(t => t.transform.parent != null && t.transform.parent.name == "Govde" && t.name == "Yazi").Select(t => t.text);
        int zombiIsareti = Object.FindObjectsOfType<UnityEngine.UI.Image>().Count(i => i.name == "ZombiIsareti" && i.gameObject.activeInHierarchy);
        return $"A {a.SaldiranSayisi} B {b.SaldiranSayisi}; serit '{(serit != null ? serit.text : "-")}' alfa {(grup != null ? grup.alpha : -1f):F2}; isaretler [{string.Join(" | ", isaretler)}]; zombi isareti {zombiIsareti}";
    }

    static void Cek()
    {
        if (kare % 6 != 0) return;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{etiket}_{vKare++:0000}.jpg"), tex.EncodeToJPG(88));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
