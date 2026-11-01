using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): Play modunda gunduz ve gece hangi ses kaynaklari caliyor, sesleri, mixer
// gruplari; siren / bomba / alarm / isabet sesleri havuzdan calabiliyor mu.
public static class KarantinaSesTesti
{
    static string cikti;
    static int kare;
    static readonly StringBuilder log = new StringBuilder();

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "SesTesti";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaKurulum.Arg("-ksSahne") ?? KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Saat(float s)
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null) typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static void Durum(string ad)
    {
        var hepsi = Object.FindObjectsOfType<AudioSource>();
        var calan = hepsi.Where(a => a.isPlaying).ToList();
        log.AppendLine($"== {ad}: {hepsi.Length} kaynak, {calan.Count} caliyor, mixer'siz: {hepsi.Count(a => a.outputAudioMixerGroup == null)}");
        foreach (var g in calan.GroupBy(a => a.clip != null ? a.clip.name : "(klip yok)").OrderBy(g => g.Key))
            log.AppendLine($"   {g.Key,-26} x{g.Count(),-3} ses {g.Average(a => a.volume):F2}  3B {g.Average(a => a.spatialBlend):F1}  grup {string.Join("/", g.Select(a => a.outputAudioMixerGroup != null ? a.outputAudioMixerGroup.name : "-").Distinct())}");
        foreach (var a in hepsi.Where(a => a.outputAudioMixerGroup == null)) log.AppendLine("   mixer'siz: " + a.name + " (" + (a.clip != null ? a.clip.name : "-") + ")");
        File.WriteAllText(Path.Combine(cikti, "ses_log.txt"), log.ToString(), Encoding.UTF8);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; Saat(12.5f); return; }
            if (kare == 150) { Durum("gunduz (5 sn)"); Saat(0.5f); }
            if (kare == 300)
            {
                Durum("gece (10 sn)");
                var k = SesKutuphanesi.Al();
                log.AppendLine($"kutuphane: {(k != null)} siren={k?.dalgaSireni} boss={k?.bossGeliyor} alarm={k?.savunmaAlarmi} bomba={k?.bombaPatlamasi?.Length} adim={k?.adimlar?.Length}");
                SesCalar.Cal2B(k.dalgaSireni, 0.55f);
                SesCalar.Cal(k.bombaPatlamasi, new Vector3(0, 0.5f, -20f), 1f);
                SesCalar.Cal(k.isabetMetal, new Vector3(2, 1f, -45f), 0.8f);
                var gm = Object.FindObjectOfType<GameManager>();
                gm.AttackHealtBar(0.75f);   // alarm esigi alti
            }
            if (kare == 306) Durum("siren + bomba + isabet + alarm");
            if (kare == 320)
            {
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            log.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(cikti, "ses_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(3);
        }
    }
}
