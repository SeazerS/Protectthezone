using System;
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

// GECICI (sadece kopyada, ses kapali): KABUS'ta KAFA AVI - kafadan olduren keles atisi 3 mermi iade eder, govdeden olduren etmez;
// iade formulu silaha gore. -kaOut <klasor>. PlayerPrefs'e yazar (Zorluk, Zafer_Zor) -> geri al.
public static class KafaAviTest
{
    static string cikti;
    static int kare, adim, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    public static void Run()
    {
        cikti = Arg("-kaOut") ?? "E:/ptz_out/kafa";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Kabus;
        PlayerPrefs.DeleteKey("Ipucu_KafaAvi");
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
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
            if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; }
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
    }

    static void Cek()
    {
        var hedef = cam.targetTexture;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        cam.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(88));
        L("kare: " + etiket);
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 d = nokta - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Vector3 Nav(Vector3 p, float r = 6f) => NavMesh.SamplePosition(p, out NavMeshHit h, r, NavMesh.AllAreas) ? h.position : p;

    static GameObject Kalip(Func<string, bool> sec)
    {
        foreach (var s in gm.Stages) foreach (var t in s.turler) if (t != null && t.prefab != null && sec(t.prefab.name)) return t.prefab;
        return gm.Stages[0].turler[0].prefab;
    }

    static Dusman ZombiKoy(GameObject kalip, Vector3 nokta, float can)
    {
        nokta = Nav(nokta);
        var z = Object.Instantiate(kalip, nokta, Quaternion.identity).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        z.heal = can;
        return z;
    }

    static void Dur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
    }

    static Transform Kafa(Dusman z)
    {
        var an = z != null ? z.GetComponent<Animator>() : null;
        return an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
    }

    static Dusman hedef, hedef2;
    static GameObject kalip;
    static SilahTemel keles;
    static int yedek0;

    static void Adimlar()
    {
        if (GameManager.Instance == null) return;
        if (G == 40)
        {
            Bagla();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
            Cagir(gm, "LoadStage", 0, 0f, false);
            gm.StopAllCoroutines();
            keles = gm.Weapons[0].GetComponent<SilahTemel>();
            kalip = Kalip(n => !n.Contains("Polis") && !n.Contains("Police") && !n.Contains("Asker") && !n.Contains("Hulk") && !n.Contains("Boss"));
            var z = Zorluk.Simdiki;
            L($"zorluk {Zorluk.Secili} (KabusAcik {Zorluk.KabusAcik}), kafaAvi {z.kafaAvi}, KafaAvi bileseni {gm.GetComponent<KafaAvi>() != null} (true); kalip {kalip.name}");
            foreach (var w in gm.Weapons)
            {
                var s = w != null ? w.GetComponent<SilahTemel>() : null;
                if (s != null) L($"  iade {s.SilahAdı} (sarjor {s.sarjorMermi}): {KafaAvi.Iade(s)}");
            }
            L($"mola {Mathf.Max(gm.asamaArasiBekleme, z.dalgaArasi)} sn, dogum araligi {Al<float>(gm, "enemyOutTime"):F2} (3.6 x 0.75 = 2.7), onarim %{z.onarimMiktari * 100f:0}, sebeke egrisi {z.sebekeEgrisi}");
        }
        if (G == 50)
        {
            Vector3 on = fpc.transform.position + fpc.transform.forward * 6f;
            hedef = ZombiKoy(kalip, on, 35f);
        }
        if (G > 50 && G < 120 && hedef != null) Dur(hedef);
        if (G == 62)
        {
            Transform k = Kafa(hedef);
            L($"hedef {hedef.name} can {hedef.heal}, kafa kemigi {(k != null ? k.position.ToString("F2") : "yok")}, oyuncu {fpc.transform.position:F2}");
            Bak(k != null ? k.position + Vector3.up * 0.02f : hedef.transform.position + Vector3.up * 1.7f);
        }
        if (G == 64) { Yaz(keles, "kalanMermi", 30); yedek0 = keles.YedekMermi; keles.AtesEt(); }
        if (G == 66)
        {
            bool oldu = hedef == null || hedef.heal <= 0f;
            int fark = keles.YedekMermi - yedek0;
            Kontrol(oldu, $"kafadan atis: zombi oldu {oldu} (kalan can {(hedef != null ? hedef.heal : 0f):F0})");
            Kontrol(fark == 3, $"kafa avi iadesi: yedek {yedek0} -> {keles.YedekMermi} (+{fark}, beklenen +3), KosuIade {KafaAvi.KosuIade}");
            etiket = "kafa_avi"; Cek();
        }
        if (G == 80)
        {
            Vector3 on = fpc.transform.position + fpc.transform.forward * 6f + fpc.transform.right * 0.6f;
            hedef2 = ZombiKoy(kalip, on, 15f);
        }
        if (G > 80 && G < 120 && hedef2 != null) Dur(hedef2);
        if (G == 92) Bak(hedef2.GovdeSiniri.center);
        if (G == 94) { Yaz(keles, "kalanMermi", 30); yedek0 = keles.YedekMermi; keles.AtesEt(); }
        if (G == 96)
        {
            bool oldu = hedef2 == null || hedef2.heal <= 0f;
            int fark = keles.YedekMermi - yedek0;
            Kontrol(oldu, $"govdeden atis: zombi oldu {oldu}");
            Kontrol(fark == 0, $"govde oldurmesi iade etmedi: yedek farki {fark} (0), KosuIade {KafaAvi.KosuIade} (3)");
            etiket = "govde"; Cek();
            Bitir();
        }
    }
}
