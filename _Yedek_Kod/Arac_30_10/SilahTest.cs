using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Play modunda her silaha gecip gercek atis akisini (AtesEt, AtesSonrasi, GeriTep)
// calistirir; kamera egimini her karede kaydeder (tepme egrisi), atis anlarinda kare ceker.
// -stOut <klasor> [-stSahne <yol>] [-stEgim 12]
public static class SilahTest
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder egri = new StringBuilder();
    static RenderTexture rt;
    static Texture2D tex;
    static Camera cam;
    static GameManager gm;
    static FirstPersonController fpc;
    static float egim;
    static int silah = -1, atis, silahKaresi, sonrakiAtisKaresi;
    static readonly int[] atisSayisi = { 15, 3, 3, 2 };
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-stOut");
        sahne = Arg("-stSahne") ?? "Assets/Scenes/SampleScene.unity";
        egim = float.Parse(Arg("-stEgim") ?? "12", System.Globalization.CultureInfo.InvariantCulture);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur != LogType.Log) sb.AppendLine($"[{tur}] {m}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[k{kare}] {s}");

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static float Egim() => (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).GetValue(fpc);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 60;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                return;
            }
            if (kare == 40)
            {
                gm = GameManager.Instance;
                gm.StopAllCoroutines();   // zombi dogmasin
                cam = gm.benimCam;
                fpc = Object.FindObjectOfType<FirstPersonController>();
                typeof(FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).SetValue(fpc, egim);
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                L($"KameraTepmesi {(KameraTepmesi.Instance != null)}; namlu efektleri: " +
                  string.Join(", ", gm.Weapons.Select(w => w.name + "=" + (w.GetComponentInChildren<NamluEfekti>(true) != null))));
                silahKaresi = kare + 30;
                silah = -1;
            }
            if (kare < 41) return;

            egri.AppendLine($"{kare}\t{silah}\t{Egim():F3}\t{cam.transform.eulerAngles.x:F3}\t{(silah >= 0 ? gm.Weapons[silah].transform.localEulerAngles.x : 0f):F3}\t{(silah >= 0 ? gm.Weapons[silah].transform.localPosition.z : 0f):F4}");

            if (kare == silahKaresi)
            {
                silah++;
                if (silah >= gm.Weapons.Length) { Bitir(0); return; }
                typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { silah });
                typeof(FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).SetValue(fpc, egim);
                atis = 0;
                sonrakiAtisKaresi = kare + 40;
                Cek($"{silah}_{gm.Weapons[silah].name}_00_once");
                return;
            }
            if (silah < 0) return;
            var s = gm.Weapons[silah].GetComponent<SilahTemel>();
            int adet = atisSayisi[Mathf.Min(silah, atisSayisi.Length - 1)];
            if (kare == sonrakiAtisKaresi && atis < adet)
            {
                var kalan = typeof(SilahTemel).GetField("kalanMermi", Ozel);
                if ((int)kalan.GetValue(s) <= 0) kalan.SetValue(s, 30);
                s.AtesEt();
                typeof(SilahTemel).GetMethod("AtesSonrasi", Ozel).Invoke(s, null);
                typeof(SilahTemel).GetMethod("GeriTep", Ozel).Invoke(s, null);
                atis++;
                int aralik = Mathf.Max(1, Mathf.RoundToInt(s.dısarıdaAtesSıklıgı * 60f));
                sonrakiAtisKaresi = atis < adet ? kare + aralik : -1;
                if (atis == adet) silahKaresi = kare + 120;   // 2 sn toparlanma izle
                L($"{gm.Weapons[silah].name} atis {atis} egim {Egim():F2}");
            }
            // kareler: ilk atistan sonra 1, 2, 4, 8, 16; taramalida 10. atistan sonra 1
            int ilkAtis = silahKaresi - 120 - (adet - 1) * Mathf.Max(1, Mathf.RoundToInt(s.dısarıdaAtesSıklıgı * 60f));
            if (atis >= 1)
            {
                int ilkAtisKaresi = SonIlk(silah);
                foreach (int f in new[] { 1, 2, 4, 8, 16 })
                    if (kare == ilkAtisKaresi + f) Cek($"{silah}_{gm.Weapons[silah].name}_ilk_{f:00}");
                if (kare == ilkAtisKaresi)
                {
                    yakinVar = Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit h, 60f, ~0, QueryTriggerInteraction.Ignore);
                    if (yakinVar) { yakinNokta = h.point; yakinNormal = h.normal; }
                }
                foreach (int f in new[] { 3, 12, 60 })
                    if (yakinVar && kare == ilkAtisKaresi + f) YakinCek($"{silah}_{gm.Weapons[silah].name}_yakin_{f:00}");
                if (silah == 0 && kare == ilkAtisKaresi + 9 * 6 + 1) Cek($"{silah}_{gm.Weapons[silah].name}_seri10");
                if (kare == silahKaresi - 1) Cek($"{silah}_{gm.Weapons[silah].name}_99_sonra");
            }
        }
        catch (System.Exception e) { L("HATA " + e); Bitir(1); }
    }

    static bool yakinVar;
    static Vector3 yakinNokta, yakinNormal;
    static Camera yakinKam;

    // Isabet noktasina ~1 m'den, hafif yandan bakan kamera.
    static void YakinCek(string ad)
    {
        if (yakinKam == null)
        {
            yakinKam = new GameObject("YakinKamera").AddComponent<Camera>();
            yakinKam.enabled = false;
            yakinKam.fieldOfView = 50f;
            yakinKam.nearClipPlane = 0.02f;
        }
        Vector3 yan = Vector3.Cross(yakinNormal, Vector3.up);
        if (yan.sqrMagnitude < 0.01f) yan = cam.transform.right;
        yakinKam.transform.position = yakinNokta + yakinNormal * 0.9f + yan.normalized * 0.35f + Vector3.up * 0.15f;
        yakinKam.transform.rotation = Quaternion.LookRotation(yakinNokta - yakinKam.transform.position);
        var eski = cam;
        cam = yakinKam;
        Cek(ad);
        cam = eski;
    }

    static int ilkKare = -1, ilkSilah = -1;
    static int SonIlk(int s)
    {
        if (ilkSilah != s) { ilkSilah = s; ilkKare = kare; }
        return ilkKare;
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(cikti, "egri.tsv"), "kare\tsilah\tegim\tkameraX\tsilahDonusX\tsilahZ\n" + egri, Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
