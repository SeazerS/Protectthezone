using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): silahlarin sahnedeki ayarlari, efektleri, ates kliplerinin kok egrileri,
// Particle Pack silah efektleri, bomba modelinin bagli parcalari. -sdOut <dosya>
public static class SilahDokum
{
    static readonly StringBuilder sb = new StringBuilder();

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string cikti = a[System.Array.IndexOf(a, "-sdOut") + 1];
        foreach (string sahne in new[] { "Assets/Scenes/SampleScene.unity", "Assets/KarantinaSokagi/KarantinaSokagi.unity" })
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            sb.AppendLine("################ " + sahne);
            var gm = Object.FindObjectOfType<GameManager>();
            var cam = gm.benimCam.transform;
            foreach (var w in gm.Weapons)
            {
                var s = w.GetComponent<SilahTemel>();
                sb.AppendLine($"=== {w.name} ({s.GetType().Name}) kamera-uzayi {cam.InverseTransformPoint(w.transform.position).ToString("F3")}");
                string json = EditorJsonUtility.ToJson(s, false);
                sb.AppendLine("  alanlar: " + System.Text.RegularExpressions.Regex.Replace(json, "\\{\"instanceID\":\\d+\\}", "#"));
                Efekt("AtesParticle", s.AtesParticle, cam);
                Efekt("Mermiİzi", s.Mermiİzi, cam);
                Efekt("KanEfekct", s.KanEfekct, cam);
                if (s.Animatorum != null && s.Animatorum.runtimeAnimatorController != null)
                    foreach (var klip in s.Animatorum.runtimeAnimatorController.animationClips.Distinct())
                    {
                        var b = AnimationUtility.GetCurveBindings(klip);
                        var yollar = b.Select(x => x.path).Distinct().ToList();
                        sb.AppendLine($"  klip {klip.name,-28} {klip.length:F2} sn  egri {b.Length}  kok-egri {b.Count(x => x.path == "")}  yollar {yollar.Count}: {string.Join(" | ", yollar.Take(8))}");
                    }
            }
        }
        sb.AppendLine("################ Particle Pack silah efektleri");
        foreach (var yol in new[] { "MuzzleFlash01", "StoneImpacts", "MetalImpacts", "WoodImpacts", "FleshImpacts", "SandImpacts" })
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/UnityTechnologies/ParticlePack/EffectExamples/Weapon Effects/Prefabs/{yol}.prefab");
            if (p == null) { sb.AppendLine(yol + " YOK"); continue; }
            Efekt(yol, p.GetComponent<ParticleSystem>() ?? p.GetComponentInChildren<ParticleSystem>(), null, p);
        }
        var sae = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/SilahEfektleri/Prefabs/SilahAtesMuzzleEfekt.prefab");
        if (sae != null) Efekt("SilahAtesMuzzleEfekt", sae.GetComponentInChildren<ParticleSystem>(), null, sae);

        // bomba modeli: bagli parcalar (pim halkasi ayri mi?)
        var bomba = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/granate - Copy.prefab");
        var mesh = bomba.GetComponent<MeshFilter>().sharedMesh;
        sb.AppendLine($"################ bomba mesh {mesh.name} tepe {mesh.vertexCount} ucgen {mesh.triangles.Length / 3} altmesh {mesh.subMeshCount} sinir {mesh.bounds}");
        Parcalar(mesh);
        File.WriteAllText(cikti, sb.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static void Efekt(string ad, ParticleSystem ps, Transform cam, GameObject kok = null)
    {
        if (ps == null) { sb.AppendLine($"  {ad}: yok"); return; }
        var go = kok != null ? kok : ps.gameObject;
        string kaynak = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
        sb.AppendLine($"  {ad}: {go.name} kaynak {(string.IsNullOrEmpty(kaynak) ? AssetDatabase.GetAssetPath(go) : kaynak)}" +
                      (cam != null ? $" kamera {cam.InverseTransformPoint(ps.transform.position).ToString("F3")} olcek {ps.transform.lossyScale.x:F3}" : ""));
        foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var m = p.main;
            var r = p.GetComponent<ParticleSystemRenderer>();
            var em = p.emission;
            string patlama = string.Join(",", Enumerable.Range(0, em.burstCount).Select(i => em.GetBurst(i).count.constant.ToString("F0")));
            var mat = r != null ? r.sharedMaterial : null;
            sb.AppendLine($"     - {p.name,-22} sure {m.duration:F2} omur {m.startLifetime.constantMax:F2} boy {m.startSize.constantMin:F2}-{m.startSize.constantMax:F2} hiz {m.startSpeed.constantMax:F1} " +
                          $"oran {em.rateOverTime.constantMax:F0} patlama [{patlama}] uzay {m.simulationSpace} olcekMod {m.scalingMode} " +
                          $"mod {(r != null ? r.renderMode.ToString() : "-")} malzeme {(mat != null ? mat.name + " / " + mat.shader.name : "-")} doku {(mat != null && mat.mainTexture != null ? mat.mainTexture.name : "-")} isik {(p.lights.enabled)}");
        }
        foreach (var l in go.GetComponentsInChildren<Light>(true)) sb.AppendLine($"     - isik {l.name} {l.type} siddet {l.intensity} menzil {l.range}");
    }

    // Ucgen komsulugundan bagli parcalar (tepe konumlari birlestirilerek): boyut ve merkez.
    static void Parcalar(Mesh mesh)
    {
        var v = mesh.vertices;
        var t = mesh.triangles;
        var anahtar = v.Select(p => new Vector3Int(Mathf.RoundToInt(p.x * 1e5f), Mathf.RoundToInt(p.y * 1e5f), Mathf.RoundToInt(p.z * 1e5f))).ToArray();
        var esle = new System.Collections.Generic.Dictionary<Vector3Int, int>();
        var kok = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { if (!esle.TryGetValue(anahtar[i], out int k)) { k = i; esle[anahtar[i]] = i; } kok[i] = k; }
        var ata = Enumerable.Range(0, v.Length).ToArray();
        int Bul(int x) { while (ata[x] != x) { ata[x] = ata[ata[x]]; x = ata[x]; } return x; }
        void Birles(int x, int y) { x = Bul(x); y = Bul(y); if (x != y) ata[x] = y; }
        for (int i = 0; i < v.Length; i++) Birles(i, kok[i]);
        for (int i = 0; i < t.Length; i += 3) { Birles(t[i], t[i + 1]); Birles(t[i], t[i + 2]); }
        var gruplar = Enumerable.Range(0, v.Length).GroupBy(Bul).OrderByDescending(g => g.Count()).ToList();
        sb.AppendLine($"  bagli parca sayisi {gruplar.Count}");
        foreach (var g in gruplar.Take(25))
        {
            var b = new Bounds(v[g.First()], Vector3.zero);
            foreach (int i in g) b.Encapsulate(v[i]);
            sb.AppendLine($"   parca tepe {g.Count(),6} merkez {b.center.ToString("F4")} boyut {b.size.ToString("F4")}");
        }
    }
}
