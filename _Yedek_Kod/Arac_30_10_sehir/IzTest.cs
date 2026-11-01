using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Play modunda bir DUVARA nisan alip silahla atar; oyuncu kamerasindan ve
// isabet noktasina yakin ikinci bir kameradan kareler alir, havuzdaki isabet efektlerinin durumunu yazar.
// -izOut <klasor> -izSahne <yol> [-izSilah 0] [-izAtis 6] [-izMin 6] [-izMaks 25]
public static class IzTest
{
    static string cikti, sahne;
    static int silahNo = 0, atisSayisi = 6;
    static float enAz = 6f, enCok = 25f;
    static int kare, atisKaresi = -1;
    static readonly StringBuilder sb = new StringBuilder();
    static RenderTexture rt;
    static Texture2D tex;
    static Camera cam, yakin;
    static GameManager gm;
    static StarterAssets.FirstPersonController fpc;
    static Vector3 nokta, normal;
    static string hedefAd;
    static bool bulundu;
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-izOut");
        sahne = Arg("-izSahne") ?? "Assets/KarantinaSokagi/KarantinaSokagi.unity";
        silahNo = int.Parse(Arg("-izSilah") ?? "0");
        atisSayisi = int.Parse(Arg("-izAtis") ?? "6");
        enAz = float.Parse(Arg("-izMin") ?? "6", System.Globalization.CultureInfo.InvariantCulture);
        enCok = float.Parse(Arg("-izMaks") ?? "25", System.Globalization.CultureInfo.InvariantCulture);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur != LogType.Log) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}");

    static void Cek(Camera c, string ad)
    {
        c.targetTexture = rt;
        c.Render();
        c.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 dir = (hedef - cam.transform.position).normalized;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).SetValue(fpc, pitch);
        cam.transform.rotation = Quaternion.LookRotation(dir);
    }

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
                gm.StopAllCoroutines();
                cam = gm.benimCam;
                fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { silahNo });

                // en yakin uygun duvari bul: 5 derece adimla yatay isinlar
                float enIyi = float.MaxValue;
                Vector3 o = cam.transform.position;
                for (int yaw = 0; yaw < 360; yaw += 5)
                    foreach (float egim in new[] { 0f, -6f, 6f })
                    {
                        Vector3 d = Quaternion.Euler(egim, yaw, 0f) * Vector3.forward;
                        if (!Physics.Raycast(o, d, out RaycastHit h, enCok, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        if (h.distance < enAz || Mathf.Abs(h.normal.y) > 0.15f) continue;
                        if (h.collider.GetComponentInParent<Dusman>() != null) continue;
                        if (h.distance < enIyi) { enIyi = h.distance; nokta = h.point; normal = h.normal; hedefAd = h.collider.name; bulundu = true; }
                    }
                L(bulundu ? $"duvar bulundu: {hedefAd} {nokta.ToString("F2")} normal {normal.ToString("F2")} mesafe {enIyi:F1}" : "DUVAR BULUNAMADI");
                if (!bulundu) { Bitir(1); return; }

                var hh = Physics.RaycastAll(o, (nokta - o).normalized, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).First();
                var col = hh.collider;
                var rend = col.GetComponentInParent<Renderer>() ?? col.GetComponentInChildren<Renderer>();
                L($"collider {col.GetType().Name} '{col.name}' layer {LayerMask.LayerToName(col.gameObject.layer)} static {col.gameObject.isStatic} ebeveyn '{(col.transform.parent != null ? col.transform.parent.name : "-")}' " +
                  $"renderer {(rend != null ? rend.name + " mat " + string.Join("/", rend.sharedMaterials.Select(m => m != null ? m.name + ":" + m.shader.name : "null")) : "yok")} " +
                  $"YuzeySesi {(col.GetComponentInParent<YuzeySesi>() != null ? col.GetComponentInParent<YuzeySesi>().tur.ToString() : "yok -> Beton")}");

                Bak(nokta);
                yakin = new GameObject("YakinKamera").AddComponent<Camera>();
                yakin.enabled = false;
                yakin.fieldOfView = 50f;
                yakin.nearClipPlane = 0.02f;
                yakin.farClipPlane = 200f;
                Vector3 yan = Vector3.Cross(normal, Vector3.up).normalized;
                yakin.transform.position = nokta + normal * 1.1f + yan * 0.45f + Vector3.up * 0.1f;
                yakin.transform.rotation = Quaternion.LookRotation(nokta - yakin.transform.position);
                Cek(cam, "00_once_oyuncu");
                Cek(yakin, "00_once_yakin");
                atisKaresi = kare + 20;
                return;
            }
            if (atisKaresi < 0) return;

            if (kare >= atisKaresi && kare < atisKaresi + atisSayisi * 6 && (kare - atisKaresi) % 6 == 0)
            {
                Bak(nokta);
                var s = gm.Weapons[silahNo].GetComponent<SilahTemel>();
                var kalan = typeof(SilahTemel).GetField("kalanMermi", Ozel);
                if ((int)kalan.GetValue(s) <= 0) kalan.SetValue(s, 30);
                s.AtesEt();
                typeof(SilahTemel).GetMethod("AtesSonrasi", Ozel).Invoke(s, null);
            }
            int son = atisKaresi + atisSayisi * 6;
            foreach (int f in new[] { 2, 20, 60, 150, 300, 480 })
                if (kare == son + f)
                {
                    Cek(yakin, $"01_yakin_{f:000}");
                    if (f == 20 || f == 150) Cek(cam, $"01_oyuncu_{f:000}");
                    Havuz($"+{f}");
                }
            if (kare > son + 481) Bitir(0);
        }
        catch (System.Exception e) { L("HATA " + e); Bitir(1); }
    }

    static void Havuz(string ek)
    {
        var havuzlu = Object.FindObjectsOfType<HavuzluEfekt>(true);
        int aktif = 0, decalVar = 0, decalParcacik = 0;
        foreach (var h in havuzlu)
        {
            if (!h.gameObject.activeInHierarchy) continue;
            aktif++;
            foreach (var ps in h.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.name != "Decal") continue;
                decalVar++;
                decalParcacik += ps.particleCount;
            }
        }
        L($"havuz {ek}: aktif efekt {aktif}, decal sistemi {decalVar}, decal parcacigi {decalParcacik}");
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
