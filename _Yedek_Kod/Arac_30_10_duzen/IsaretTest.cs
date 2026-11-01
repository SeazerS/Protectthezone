using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): Play modunda mermi kutusu isaretleri + dev zombinin bombaya dayanmasi.
// -itOut <klasor> -itSahne <yol>
public static class IsaretTest
{
    static string cikti, sahne;
    static int kare;
    static float bas;
    static readonly StringBuilder sb = new StringBuilder();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, Path.GetFileNameWithoutExtension(sahne) + ".txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-itOut") ?? "X:/isaret";
        sahne = Arg("-itSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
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
            var gm = GameManager.Instance;
            if (kare == 3)
            {
                L("SAHNE " + sahne + "  KutuIsaretleri var=" + (Object.FindObjectOfType<KutuIsaretleri>() != null));
                // hata sesi: zombiler sahnedeyken (onlarda da AudioManager var, Error bos)
                var hepsi = Object.FindObjectsOfType<AudioManager>();
                L($"AudioManager sayisi {hepsi.Length} (Error bos olan {hepsi.Count(a => a.Error == null)}); Ana = {(AudioManager.Ana != null ? AudioManager.Ana.name : "YOK")}");
                foreach (var a in hepsi) a.ErrorSound();
                if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
                L("ErrorSound hepsinde cagrildi: hata yok");
                gm.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                Time.timeScale = 5f;
                bas = Time.time;
                DevTesti(gm);
                return;
            }
            if (kare < 3 || Time.time - bas < 45f) return;

            var isaret = Object.FindObjectOfType<KutuIsaretleri>();
            var cam = gm.benimCam != null ? gm.benimCam : Camera.main;
            if (asama == 0)
            {
                var kutular = MermiKutusu.Hepsi.Select(k => k.gameObject).ToList();
                int Say(string ad) => isaret != null ? isaret.GetComponentsInChildren<RectTransform>(true).Count(r => r.name == ad) : 0;
                L($"45 sn sonra: mermi kutusu {kutular.Count} -> isaret {Say("MermiIsareti")}; kit kutusu {(gm.HealthBox.AktifKutu != null ? 1 : 0)} -> isaret {Say("KitIsareti")}; " +
                  $"bomba kutusu {(gm.GranateBoxSpawner.AktifKutu != null ? 1 : 0)} -> isaret {Say("BombaIsareti")}");
                if (gm.HealthBox.AktifKutu != null) kutular.Add(gm.HealthBox.AktifKutu);
                if (gm.GranateBoxSpawner.AktifKutu != null) kutular.Add(gm.GranateBoxSpawner.AktifKutu);
                if (isaret == null || kutular.Count == 0) { Bitir(); return; }
                var canvas = isaret.GetComponentInParent<Canvas>().rootCanvas;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
                foreach (var b in cam.GetComponents<Behaviour>()) if (b.GetType().Name == "CinemachineBrain") b.enabled = false;
                Vector3 goz = cam.transform.position;
                var hedef = (gm.HealthBox.AktifKutu != null ? gm.HealthBox.AktifKutu : kutular.OrderBy(k => Vector3.Distance(k.transform.position, goz)).First()).transform.position;
                yon = hedef - goz; yon.y = 0f; yon.Normalize();
                cam.transform.rotation = Quaternion.LookRotation(yon, Vector3.up);
                asama = 1; bekle = kare + 4; return;
            }
            if (kare < bekle) return;
            if (asama == 1) { Cek(cam, "isaret_ileri"); cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 150f, 0f) * yon, Vector3.up); asama = 2; bekle = kare + 4; return; }
            if (asama == 2) { Cek(cam, "isaret_arka"); Bitir(); }
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }

    static int asama, bekle;
    static Vector3 yon;

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }

    static void DevTesti(GameManager gm)
    {
        var son = gm.Stages[gm.Stages.Length - 1];
        var tur = son.turler.First(t => t.prefab.name.StartsWith("Pumpkinhulk"));
        var dev = Object.Instantiate(tur.prefab, new Vector3(0f, -200f, 0f), Quaternion.identity).GetComponent<Dusman>();
        float can = dev.heal * son.canCarpani;
        dev.heal = can;
        L($"DEV (5. dalga): can {can:F0}, bombaHasari {dev.bombaHasari}");
        int bomba = 0;
        while (!dev.OlduMu && bomba < 2) { bomba++; if (dev.bombaHasari > 0f) dev.EnemyHeal(dev.bombaHasari); else dev.Death(); L($"   bomba {bomba}: kalan can {Mathf.Max(0f, dev.heal):F0} oldu={dev.OlduMu}"); }
        Object.Destroy(dev.gameObject);
    }

    static void Cek(Camera cam, string ad)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1920, 1080, 24);
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, Path.GetFileNameWithoutExtension(sahne) + "_" + ad + ".png"), tex.EncodeToPNG());
    }
}
