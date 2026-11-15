using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): Sniper dolum animasyonunda hangi parca ne zaman oynuyor (ses zamanlamasi icin)
public static class SniperDolumOlc
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Run()
    {
        var sb = new StringBuilder();
        string cikti = "X:/kutu_dogma/sniper_dolum.txt";
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>();
            var sn = gm.Weapons.Select(w => w != null ? w.GetComponent<Sniper>() : null).First(s => s != null);
            var an = sn.GetComponent<Animator>() ?? sn.GetComponentInChildren<Animator>();
            var klip = an.runtimeAnimatorController.animationClips.First(c => c.name == "MermiDegistirme_Gercekci");
            Transform kok = an.transform;
            var hepsi = kok.GetComponentsInChildren<Transform>(true);
            sb.AppendLine("animator koku: " + kok.name + ", klip " + klip.length.ToString("F2", C) + " sn, parca " + hepsi.Length);
            foreach (var t in hepsi)
            {
                string ad = t.name.ToLowerInvariant();
                if (ad.Contains("sarj") || ad.Contains("mag") || ad.Contains("surg") || ad.Contains("bolt") || ad.Contains("mermi") || ad.Contains("kol") || ad.Contains("hand") || ad.Contains("kabza") || ad.Contains("govde"))
                    sb.AppendLine("  parca: " + Yol(t, kok));
            }
            int n = Mathf.CeilToInt(klip.length * 60f);
            var konum = new Dictionary<Transform, Vector3[]>();
            var don = new Dictionary<Transform, Quaternion[]>();
            foreach (var t in hepsi) { konum[t] = new Vector3[n + 1]; don[t] = new Quaternion[n + 1]; }
            AnimationMode.StartAnimationMode();
            for (int i = 0; i <= n; i++)
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(kok.gameObject, klip, Mathf.Min(klip.length, i / 60f));
                AnimationMode.EndSampling();
                foreach (var t in hepsi)
                {
                    konum[t][i] = kok.InverseTransformPoint(t.position);
                    don[t][i] = Quaternion.Inverse(kok.rotation) * t.rotation;
                }
            }
            AnimationMode.StopAnimationMode();
            // silah govdesine gore hareket eden parcalar (govde = en buyuk MeshRenderer'in sahibi)
            var govdeR = kok.GetComponentsInChildren<Renderer>(true).OrderByDescending(r => r.bounds.size.sqrMagnitude).First();
            Transform govde = govdeR.transform;
            sb.AppendLine("govde: " + Yol(govde, kok));
            var hareket = new List<(Transform t, float top, float[] hiz)>();
            foreach (var t in hepsi)
            {
                if (t.GetComponent<Renderer>() == null && !t.name.ToLowerInvariant().Contains("hand")) continue;
                var hiz = new float[n + 1];
                float top = 0f;
                for (int i = 1; i <= n; i++)
                {
                    // govdeye gore konum
                    Vector3 a = Quaternion.Inverse(don[govde][i - 1]) * (konum[t][i - 1] - konum[govde][i - 1]);
                    Vector3 b = Quaternion.Inverse(don[govde][i]) * (konum[t][i] - konum[govde][i]);
                    float aci = Quaternion.Angle(Quaternion.Inverse(don[govde][i - 1]) * don[t][i - 1], Quaternion.Inverse(don[govde][i]) * don[t][i]);
                    hiz[i] = (b - a).magnitude * 60f + aci * 0.01f * 60f;
                    top += hiz[i];
                }
                hareket.Add((t, top, hiz));
            }
            foreach (var h in hareket.OrderByDescending(x => x.top).Take(14))
            {
                sb.AppendLine($"== {Yol(h.t, kok)} toplam {h.top.ToString("F2", C)}");
                var satir = new StringBuilder("   ");
                for (int i = 0; i <= n; i += 6) satir.Append($"{(i / 60f).ToString("F1", C)}:{h.hiz[i].ToString("F2", C)} ");
                sb.AppendLine(satir.ToString());
            }
            // govdenin kendi hareketi (silah egilip kalkiyor mu)
            var gh = new StringBuilder("govde (kok uzayinda) aci: ");
            for (int i = 0; i <= n; i += 12) gh.Append($"{(i / 60f).ToString("F1", C)}:{Quaternion.Angle(don[govde][0], don[govde][i]).ToString("F0", C)} ");
            sb.AppendLine(gh.ToString());
            File.WriteAllText(cikti, sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(cikti, e + "\n\n" + sb);
            EditorApplication.Exit(2);
        }
    }

    static string Yol(Transform t, Transform kok)
    {
        var s = t.name;
        while (t.parent != null && t != kok) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
