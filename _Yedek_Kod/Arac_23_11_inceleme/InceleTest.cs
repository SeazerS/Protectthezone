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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 23.11 aksam silah inceleme (G). Her silahta incelemeyi baslatip belli anlarda kare ceker;
// magnumda ayrica parmak acma eksenini dener (-itParmak 1: dort eksen karesi). -itOut <klasor>
public static class InceleTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-itOut") ?? "E:/ptz_out/incele_23_11";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
        // sağ alt çeyrek (silah + el) 2x büyütülmüş kesit
        const int x0 = 1180, y0 = 0, w = 740, h = 620;
        var kesit = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
        var p = tex.GetPixels(x0, y0, w, h);
        var buyuk = new Color[w * 2 * h * 2];
        for (int y = 0; y < h * 2; y++) for (int x = 0; x < w * 2; x++) buyuk[y * w * 2 + x] = p[(y / 2) * w + x / 2];
        kesit.SetPixels(buyuk); kesit.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + "_el.jpg"), kesit.EncodeToJPG(88));
        Object.DestroyImmediate(kesit);
        Object.DestroyImmediate(tex);
        var si = SilahInceleme.Instance;
        var kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        var s = SilahTemel.Eldeki;
        Transform silahNode = s != null ? s.transform.Find("Silah") : null;
        Transform govde = silahNode != null ? silahNode.Find("gun_complete_v2") : null;
        L($"kare {ad}: inceleme t {(si != null ? si.Zaman : -1f):F2}, cevirme {(si != null ? si.CevirmeAcisi : 0f):F0}; kok {(kok != null ? kok.localEulerAngles.ToString("F0") : "-")} " +
          $"silah {(silahNode != null ? silahNode.localEulerAngles.ToString("F0") : "-")} govde {(govde != null ? govde.localEulerAngles.ToString("F0") : "-")} kokSilah {(s != null ? s.transform.localEulerAngles.ToString("F0") : "-")}");
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        Kontrol(SilahInceleme.Instance != null, "SilahInceleme var");
        bool parmakProbe = Arg("-itParmak") == "1";

        // her silah: sec, bekle, incele, kareler (t = 0.3 .. 2.1)
        string[] adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
        int[] sira = parmakProbe ? new[] { 2 } : new[] { 0, 1, 2, 3, 4 };
        foreach (int i in sira)
        {
            int ix = i;
            Sonra(10, () => gm.SilahiAnindaDegistir(ix));
            if (!parmakProbe)
                Sonra(40, () =>
                {
                    bool ok = SilahInceleme.Instance.Baslat();
                    Kontrol(ok, $"{adlar[ix]}: inceleme basladi (eldeki {SilahTemel.Eldeki?.SilahAdı})");
                });
            if (parmakProbe)
            {
                // inceleme YOK: silah dururken sadece parmak açma (eksen bükülmeden hesaplanıyor): kapalı / yarım / tam
                Sonra(40, () => Cek($"{adlar[ix]}_probe_kapali"));
                foreach (var (ad, oran) in new[] { ("yarim", 0.5f), ("tam", 1f) })
                {
                    string a = ad; float o = oran;
                    Sonra(2, () => SilahInceleme.TestParmakAcik = o);
                    Sonra(2, () => Cek($"{adlar[ix]}_probe_{a}"));
                }
                Sonra(2, () => SilahInceleme.TestParmakAcik = 0f);
                continue;
            }
            // 9 kare: 0.1 .. 2.3 sn (30 fps: her 8 kare 0.27 sn)
            for (int k = 0; k < 9; k++)
            {
                int kk = k;
                Sonra(k == 0 ? 3 : 8, () => Cek($"{adlar[ix]}_{kk + 1:00}"));
            }
            // 08.12 bitis kontrolu silahin kendi suresinden 0.2 sn sonra: eskiden 2.57 sn'de sabitti, 2.65 / 3.0 / 3.2 sn suren magnum / sniper / baltada
            // inceleme surerken bakip HATA veriyordu (gevsetme degil: sure SilahInceleme.Sure'den, payi 6 kare)
            var silahKomp = gm.Weapons != null && ix < gm.Weapons.Length && gm.Weapons[ix] != null ? gm.Weapons[ix].GetComponent<SilahTemel>() : null;
            // 08.12 gece: yedek sure bayat 2.4 (eski balta) yerine en uzun guncel inceleme suresi 3.55 (dugmeli sniper); bilesen varsa silahin kendi suresi
            float kendiSure = silahKomp != null ? SilahInceleme.Sure(silahKomp) : 3.55f;
            Sonra(Mathf.Max(10, Mathf.CeilToInt(kendiSure * 30f) + 6 - 67), () => Kontrol(!SilahInceleme.Suruyor, $"{adlar[ix]}: inceleme bitti (kendi suresi {kendiSure:F2} sn)"));
        }
        // iptal: inceleme sırasında ateş tuşu
        if (!parmakProbe)
        {
            Sonra(10, () => gm.SilahiAnindaDegistir(0));
            Sonra(30, () => SilahInceleme.Instance.Baslat());
            Sonra(12, () => { Cek("iptal_once"); SilahInceleme.Instance.Iptal(); });
            Sonra(3, () => Cek("iptal_orta"));
            Sonra(9, () =>
            {
                Cek("iptal_sonra");
                var kok = BombaAtici.Instance.SilahKoku;
                Kontrol(!SilahInceleme.Suruyor, "iptalden 0.4 sn sonra inceleme bitti");
                L($"iptal sonrasi kok konum {kok.localPosition} donus {kok.localRotation.eulerAngles}");
            });
            // mesgulken baslamaz: sarjor degisirken
            Sonra(10, () =>
            {
                var s = SilahTemel.Eldeki;
                typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 0);
                typeof(SilahTemel).GetMethod("SarjorDegistirBaslat", O).Invoke(s, null);
            });
            Sonra(6, () => Kontrol(!SilahInceleme.Instance.Baslat(), "sarjor degisirken inceleme baslamaz"));
            Sonra(90, () =>
            {
                var kok = BombaAtici.Instance.SilahKoku;
                Kontrol(kok.localPosition.magnitude < 0.001f && Quaternion.Angle(kok.localRotation, Quaternion.identity) < 0.1f, $"kok yerinde ({kok.localPosition}, {kok.localRotation.eulerAngles})");
            });
        }
    }
}
