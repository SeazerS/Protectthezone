using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): yanmis arac dumani Play modunda gercekten var mi, nerede, ne renkte;
// birkac renk secenegini ayni karede yan yana goruntuler (parcacik renkleri SetParticles ile degistirilir).
public static class KarantinaDumanTest
{
    static string cikti;
    static int kare;
    static Camera cam;
    static readonly StringBuilder log = new StringBuilder();
    static ParticleSystem duman;
    static Material mat;
    static Color tabanRenk;
    static bool sadece;

    // (ad, parcacik rengi min, max, malzeme taban rengi)
    static readonly (string ad, Color a, Color b, Color taban)[] secenekler =
    {
        ("A_mevcut", new Color(0.16f, 0.15f, 0.14f, 0.65f), new Color(0.3f, 0.29f, 0.27f, 0.5f), new Color(0.2f, 0.19f, 0.18f, 0.75f)),
        ("B_orta_gri", new Color(0.42f, 0.4f, 0.38f, 0.6f), new Color(0.58f, 0.56f, 0.53f, 0.45f), new Color(0.62f, 0.6f, 0.57f, 0.8f)),
        ("C_acik_gri", new Color(0.55f, 0.53f, 0.5f, 0.55f), new Color(0.72f, 0.7f, 0.67f, 0.4f), new Color(0.75f, 0.73f, 0.7f, 0.8f)),
    };

    static readonly (string ad, Vector3 p, Vector3 hedef)[] bakislar =
    {
        ("16_yanmis_arac", new Vector3(-3.5f, 1.75f, 31.5f), new Vector3(1.2f, 1.2f, 41.5f)),
        ("yan_gokyuzu", new Vector3(-9f, 1.6f, 36f), new Vector3(1.2f, 6f, 42f)),
        ("kontrolden", new Vector3(0.5f, 1.75f, -22f), new Vector3(1.2f, 4f, 41.5f)),
    };

    // Sahnedeki mevcut duman nesnesine kurucunun ayni fonksiyonunu uygular (sahneyi bastan kurmadan).
    public static void Duzelt()
    {
        string c = KarantinaKurulum.Arg("-kdOut") ?? "DumanTest";
        Directory.CreateDirectory(c);
        var sahne = EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        var grp = GameObject.Find("KarantinaSokagi_Cevre/Atmosfer/YanmisArac");
        var d = grp != null ? grp.transform.Find("SmokeEffect") : null;
        if (d == null) { File.WriteAllText(Path.Combine(c, "duzelt.txt"), "SmokeEffect bulunamadi"); EditorApplication.Exit(4); return; }
        KarantinaSahne.DumanSutunu(d.gameObject);
        EditorSceneManager.MarkSceneDirty(sahne);
        bool ok = EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(c, "duzelt.txt"), $"kaydedildi={ok} donus={d.eulerAngles:F0} konum={d.position:F2}");
        EditorApplication.Exit(ok ? 0 : 5);
    }

    // Arac etrafinda hangi yonde ne kadar bos alan var (duman sutunu cepheye girmesin diye ruzgar yonu secimi).
    public static void Cevre()
    {
        string c = KarantinaKurulum.Arg("-kdOut") ?? "DumanTest";
        Directory.CreateDirectory(c);
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var grp = GameObject.Find("KarantinaSokagi_Cevre/Atmosfer/YanmisArac/SmokeEffect");
        Vector3 o = grp != null ? grp.transform.position : new Vector3(1.2f, 1f, 41.5f);
        sb.AppendLine("kaynak " + o.ToString("F2"));
        foreach (float h in new[] { 3f, 6f, 9f, 12f, 15f })
        {
            sb.Append($"h={h,4:F0}:");
            for (int a = 0; a < 360; a += 30)
            {
                var yon = Quaternion.Euler(0f, a, 0f) * Vector3.forward;   // a=0 +z (kuzey), 90 +x (dogu)
                var p = new Vector3(o.x, h, o.z);
                string m = Physics.Raycast(p, yon, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance.ToString("F1") : ">40";
                sb.Append($" {a:000}:{m,5}");
            }
            sb.AppendLine();
        }
        File.WriteAllText(Path.Combine(c, "cevre.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-kdOut") ?? "DumanTest";
        sadece = KarantinaKurulum.Arg("-kdSadece") != null;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Saat(float s)
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null) typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static void Yaz() => File.WriteAllText(Path.Combine(cikti, "duman_log.txt"), log.ToString(), Encoding.UTF8);

    static void Rapor()
    {
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>().Where(p => p.name.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var m = ps.main;
            log.AppendLine($"{ps.name} yol={Yol(ps.transform)} calisiyor={ps.isPlaying} parcacik={ps.particleCount} uzay={m.simulationSpace} " +
                           $"donus={ps.transform.eulerAngles:F0} olcek={ps.transform.lossyScale:F2} sekilDonus={ps.shape.rotation:F0}");
            if (r != null)
                log.AppendLine($"   renderer acik={r.enabled} sinir={r.bounds.center:F1} boyut={r.bounds.size:F1} malzeme={(r.sharedMaterial != null ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "-")} " +
                               $"mod={r.renderMode} sirala={r.sortingFudge}");
            var dizi = new ParticleSystem.Particle[ps.particleCount];
            int n = ps.GetParticles(dizi);
            if (n > 0)
            {
                float ymin = dizi.Take(n).Min(p => p.position.y), ymax = dizi.Take(n).Max(p => p.position.y);
                log.AppendLine($"   parcacik y araligi (sim uzayi) {ymin:F1}..{ymax:F1}, ornek renk {dizi[0].GetCurrentColor(ps)} boyut {dizi[0].GetCurrentSize(ps):F2}");
            }
        }
        Yaz();
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;

    static void Boya(int i)
    {
        var s = secenekler[i];
        var dizi = new ParticleSystem.Particle[duman.particleCount];
        int n = duman.GetParticles(dizi);
        var rnd = new System.Random(7);
        for (int k = 0; k < n; k++) dizi[k].startColor = Color.Lerp(s.a, s.b, (float)rnd.NextDouble());
        duman.SetParticles(dizi, n);
        if (mat != null) mat.SetColor("_BaseColor", s.taban);
    }

    static void Cek(string ek)
    {
        foreach (var b in bakislar)
        {
            cam.transform.position = b.p;
            cam.transform.rotation = Quaternion.LookRotation(b.hedef - b.p);
            KarantinaOnizleme.Cek(cam, 1280, 720, Path.Combine(cikti, b.ad + "_" + ek + ".png"));
        }
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                var go = new GameObject("DumanKamera");
                cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 60f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 600f;
                var ek = cam.GetUniversalAdditionalCameraData();
                ek.renderPostProcessing = true;
                ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                Saat(12.5f);
                return;
            }
            if (kare == 60)
            {
                Rapor();
                duman = Object.FindObjectsOfType<ParticleSystem>().FirstOrDefault(p => p.name.StartsWith("SmokeEffect"));
                if (duman == null) { log.AppendLine("SmokeEffect yok"); Yaz(); EditorApplication.Exit(4); return; }
                var r = duman.GetComponent<ParticleSystemRenderer>();
                mat = r.sharedMaterial;
                tabanRenk = mat.GetColor("_BaseColor");
                duman.Pause();   // ayni parcaciklar uzerinde renk karsilastirmasi
            }
            if (sadece)
            {
                // renk denemesi yok: sahnedeki ayarin kendisi, gunduz ve gece (10 sn sonra)
                if (kare == 61) { duman.Play(); Cek("yeni_gunduz"); }
                if (kare == 62)
                {
                    // ayirt etme: duman kirmiziyken serit beyaz kalirsa onundeki bir geometridir
                    mat.SetColor("_BaseColor", new Color(1f, 0f, 0f, 1f));
                    Cek("yeni_kirmizi");
                    mat.SetColor("_BaseColor", tabanRenk);
                    var r = duman.GetComponent<ParticleSystemRenderer>();
                    r.enabled = false;
                    Cek("yeni_dumansiz");
                    r.enabled = true;
                    Saat(0.5f);
                }
                if (kare == 360) { Rapor(); Cek("yeni_gece"); }
                if (kare == 361)
                {
                    Yaz();
                    EditorApplication.update -= Tick;
                    EditorApplication.isPlaying = false;
                    EditorApplication.Exit(0);
                }
                return;
            }
            if (kare >= 61 && kare <= 63)
            {
                int i = kare - 61;
                Boya(i);
                Cek(secenekler[i].ad + "_gunduz");
            }
            if (kare == 64) { mat.SetColor("_BaseColor", tabanRenk); duman.Play(); Saat(0.5f); }
            if (kare >= 90 && kare <= 92)
            {
                if (kare == 90) duman.Pause();
                int i = kare - 90;
                Boya(i);
                Cek(secenekler[i].ad + "_gece");
            }
            if (kare == 93)
            {
                mat.SetColor("_BaseColor", tabanRenk);   // malzeme asset'ini degistirmis olmayalim
                Yaz();
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            log.AppendLine("HATA " + e);
            Yaz();
            if (mat != null) mat.SetColor("_BaseColor", tabanRenk);
            EditorApplication.Exit(3);
        }
    }
}
