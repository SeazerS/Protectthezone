using System;
using System.IO;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, ses kapali): SilahSalinim + SilahMekanik olcumu. -stOut <klasor>
public static class SalinimTest
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Transform salinim;
    static float yaw;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "salinim.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-stOut") ?? "X:/silah/salinim";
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
            if (kare == 40)
            {
                gm = GameManager.Instance;
                gm.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                fpc = Object.FindObjectOfType<FirstPersonController>();
                salinim = gm.benimCam.transform.Find("SilahSalinim");
                L("SilahSalinim dugumu: " + (salinim != null) + (salinim != null ? " bilesen " + (salinim.GetComponent<SilahSalinim>() != null) + " cocuk " + salinim.childCount : ""));
                var ba = BombaAtici.Instance;
                L("SilahKoku ustu: " + (ba != null && ba.SilahKoku != null ? ba.SilahKoku.parent.name : "yok"));
                foreach (GameObject w in gm.Weapons)
                {
                    var mk = w.GetComponent<SilahMekanik>();
                    L(w.name + ": SilahMekanik " + (mk != null) + " Surgu " + (w.transform.GetComponentInChildren<Transform>(true) != null && Bul(w.transform, "Surgu") != null) + " HorozSol " + (Bul(w.transform, "HorozSol") != null));
                }
                yaw = fpc.transform.eulerAngles.y;
                return;
            }
            if (kare < 40) return;
            // 40-100: bakışı hızla sağa çevir (kamera döndürme: _cinemachineTargetPitch ve gövde yaw)
            if (kare >= 45 && kare < 75)
            {
                fpc.transform.rotation = Quaternion.Euler(0f, yaw + (kare - 45) * 4f, 0f);
                if (kare == 50 || kare == 60 || kare == 74) L($"donus: salinim konum {salinim.localPosition.ToString("F4")} aci {salinim.localEulerAngles.ToString("F2")}");
            }
            if (kare == 90) L($"durus: salinim konum {salinim.localPosition.ToString("F4")} aci {salinim.localEulerAngles.ToString("F2")}");
            // 100-160: ileri yürü (girdi)
            var girdi = fpc.GetComponent<StarterAssetsInputs>();
            if (kare >= 100 && kare < 160)
            {
                girdi.MoveInput(new Vector2(0f, 1f));
                if (kare % 10 == 0) L($"yurume: hiz {fpc.GetComponent<CharacterController>().velocity.magnitude:F2} salinim konum {salinim.localPosition.ToString("F4")} aci {salinim.localEulerAngles.ToString("F2")}");
            }
            if (kare == 160) girdi.MoveInput(Vector2.zero);
            if (kare == 190) L($"durus2: salinim konum {salinim.localPosition.ToString("F4")}");
            // 200: keleş sürgü ölçümü
            if (kare == 200)
            {
                gm.SilahiAnindaDegistir(0);
            }
            if (kare >= 230 && kare <= 236)
            {
                var s = gm.Weapons[0].GetComponent<SilahTemel>();
                var surgu = Bul(gm.Weapons[0].transform, "Surgu");
                if (kare == 230) { typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 5); s.AtesEt(); }
                if (surgu != null) L($"surgu yerel {surgu.localPosition.ToString("F4")}");
            }
            if (kare == 250) { L("BITTI"); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.update -= Tick; EditorApplication.Exit(3); }
    }

    static Transform Bul(Transform k, string ad)
    {
        foreach (Transform t in k.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
        return null;
    }
}
