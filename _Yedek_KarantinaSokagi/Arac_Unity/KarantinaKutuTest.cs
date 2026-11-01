using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Play modunda dogan mermi / saglik / bomba kutularinin dunya konumunu ve
// tabaninin altindaki zeminden yuksekligini (asagi isin) kaydeder. "Kutular havada" sikayetini olcmek icin.
public static class KarantinaKutuTest
{
    static string cikti, sahne; static float sure = 60f, hiz = 2f;
    static readonly StringBuilder log = new StringBuilder();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static float sonOrnek = -1f;
    static readonly Dictionary<int, string> ilk = new Dictionary<int, string>();

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        sahne = KarantinaKurulum.Arg("-ksSahne") ?? KarantinaSahne.SahneYolu;
        if (KarantinaKurulum.Arg("-ksSure") != null) sure = float.Parse(KarantinaKurulum.Arg("-ksSure"), C);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static string V(Vector3 v) => string.Format(C, "({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            if (sonOrnek < 0f) { Time.captureFramerate = 50; Time.timeScale = hiz; sonOrnek = 0f; }
            if (Time.time - sonOrnek < 0.5f) return;
            sonOrnek = Time.time;
            var kutular = new List<(string tur, GameObject g)>();
            foreach (var m in UnityEngine.Object.FindObjectsOfType<MermiKutusu>()) kutular.Add(("MERMI", m.transform.root.gameObject));
            foreach (var g in GameObject.FindGameObjectsWithTag("Saglık")) kutular.Add(("SAGLIK", g.transform.root.gameObject));   // oyundaki etiket: duz g + noktasiz i
            foreach (var g in GameObject.FindGameObjectsWithTag("Granate"))
                if (g.GetComponentInParent<Granate>() == null) kutular.Add(("BOMBA", g.transform.root.gameObject));
            foreach (var (tur, g) in kutular.GroupBy(k => k.g).Select(x => x.First()))
            {
                var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float zemin = float.NaN;
                var isinlar = Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 2f, b.center.z), Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in isinlar.OrderBy(h => h.distance))
                    if (!h.collider.transform.IsChildOf(g.transform)) { zemin = h.point.y; break; }
                string satir = string.Format(C, "[{0:F1}] {1} {2} kok={3} sinirMin.y={4:F3} zemin={5:F3} BOSLUK={6:F3}",
                    Time.time, tur, g.name, V(g.transform.position), b.min.y, zemin, b.min.y - zemin);
                int id = g.GetInstanceID();
                if (!ilk.ContainsKey(id)) { ilk[id] = satir; log.AppendLine("DOGDU " + satir); }
                else if (Time.time % 5f < 0.5f) log.AppendLine("      " + satir);
            }
            if (Time.time >= sure)
            {
                File.WriteAllText(Path.Combine(cikti, "kutular.txt"), log.ToString(), Encoding.UTF8);
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n" + log);
            EditorApplication.Exit(3);
        }
    }
}
