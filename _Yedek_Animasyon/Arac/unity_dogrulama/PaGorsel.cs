// Gecici dogrulama araci - SADECE proje KOPYASINDA calisir (gercek projeye eklenmez).
// Sahneyi acar, silahin Animator'ini edit modunda adim adim calistirir (nefes -> "R" -> sarjor gibi),
// her karede el/silah konumunu (kamera uzayinda, mm) CSV'ye yazar ve istenen anlarda PNG alir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PaGorsel
{
    [Serializable] public class Ev { public float t; public string play; }
    [Serializable] public class Job
    {
        public string id;
        public string weapon;          // sahnedeki kok adi (FPS-AK47 / Pompalı)
        public string[] nodes;         // kok altindaki yollar (konum CSV'ye yazilir)
        public string[] ovFrom;        // klip adi -> asset yolu
        public string[] ovTo;
        public Ev[] events;
        public float duration;
        public float[] shots;
        public string startState;      // bos: controller varsayilani
        public float fov;              // 0: kameranin kendi degeri
    }
    [Serializable] public class Config { public string outDir; public int width = 960; public int height = 540; public Job[] jobs; public string scene = "Assets/Scenes/SampleScene.unity"; }

    static readonly string[] Weapons = { "Magnum", "Sniper", "Pompalı", "FPS-AK47" };

    public static void Run()
    {
        string cfgPath = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-pagorselConfig") cfgPath = args[i + 1];
        Config cfg = JsonUtility.FromJson<Config>(File.ReadAllText(cfgPath, Encoding.UTF8));
        Directory.CreateDirectory(cfg.outDir);
        try { Execute(cfg); }
        catch (Exception e) { Debug.LogError("PaGorsel HATA: " + e); EditorApplication.Exit(2); return; }
        EditorApplication.Exit(0);
    }

    static void Execute(Config cfg)
    {
        EditorSceneManager.OpenScene(cfg.scene, OpenSceneMode.Single);

        // Silah kokleri (kamera cocugu)
        var roots = new Dictionary<string, GameObject>();
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            foreach (var n in Weapons)
                if (go.name == n && go.GetComponent<Animator>() != null && !roots.ContainsKey(n)) roots[n] = go;
        foreach (var kv in roots) Debug.Log("PaGorsel silah bulundu: " + kv.Key + " -> " + GetPath(kv.Value.transform));

        // Sahne durumunu (tum silah hiyerarsileri) yedekle: her isten once geri yuklenir
        var snap = new List<(Transform t, Vector3 p, Quaternion r, Vector3 s)>();
        foreach (var kv in roots)
            foreach (var t in kv.Value.GetComponentsInChildren<Transform>(true)) snap.Add((t, t.localPosition, t.localRotation, t.localScale));

        Camera cam = null;
        foreach (var kv in roots) { cam = kv.Value.GetComponentInParent<Camera>(); if (cam != null) break; }
        if (cam == null) throw new Exception("kamera bulunamadi");
        Debug.Log("PaGorsel kamera: " + GetPath(cam.transform) + " fov=" + cam.fieldOfView);

        // Temiz arka plan + isik
        var lightGo = new GameObject("PaGorselIsik");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.62f, 0.64f, 0.68f);
        cam.cullingMask = 1 << 31;
        cam.nearClipPlane = 0.02f;
        float defaultFov = cam.fieldOfView;

        var rt = new RenderTexture(cfg.width, cfg.height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(cfg.width, cfg.height, TextureFormat.RGB24, false);

        foreach (Job job in cfg.jobs)
        {
            foreach (var s in snap) { s.t.localPosition = s.p; s.t.localRotation = s.r; s.t.localScale = s.s; }
            cam.fieldOfView = job.fov > 0f ? job.fov : defaultFov;
            if (!roots.TryGetValue(job.weapon, out GameObject w)) throw new Exception("silah yok: " + job.weapon);

            // yalniz bu silah gorunsun
            foreach (var kv in roots) kv.Value.SetActive(kv.Value == w);
            foreach (var t in w.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
            foreach (var r in w.GetComponentsInChildren<Renderer>(true)) r.enabled = true;

            Animator anim = w.GetComponent<Animator>();
            RuntimeAnimatorController ctrl = anim.runtimeAnimatorController;
            if (job.ovFrom != null && job.ovFrom.Length > 0)
            {
                var aoc = new AnimatorOverrideController(ctrl);
                for (int i = 0; i < job.ovFrom.Length; i++)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(job.ovTo[i]);
                    if (clip == null) throw new Exception("klip yuklenemedi: " + job.ovTo[i]);
                    aoc[job.ovFrom[i]] = clip;
                }
                ctrl = aoc;
            }
            anim.runtimeAnimatorController = ctrl;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.applyRootMotion = false;
            anim.Rebind();
            anim.Update(0f);
            if (!string.IsNullOrEmpty(job.startState)) { anim.Play(job.startState, 0, 0f); anim.Update(0f); }

            var sb = new StringBuilder();
            sb.Append("t,state,norm");
            foreach (string n in job.nodes) sb.Append("," + n + ".x," + n + ".y," + n + ".z");
            sb.AppendLine();

            float dt = 1f / 60f;
            int steps = Mathf.RoundToInt(job.duration / dt);
            int evIdx = 0;
            var evs = new List<Ev>(job.events ?? new Ev[0]);
            evs.Sort((a, b) => a.t.CompareTo(b.t));
            var shots = new List<float>(job.shots ?? new float[0]);
            for (int i = 0; i <= steps; i++)
            {
                float t = i * dt;
                while (evIdx < evs.Count && evs[evIdx].t <= t + 1e-4f)
                {
                    anim.Play(evs[evIdx].play, 0, 0f); anim.Update(0f);
                    evIdx++;
                }
                if (i > 0) anim.Update(dt);

                var st = anim.GetCurrentAnimatorStateInfo(0);
                string stName = "?";
                foreach (var e in evs) if (st.IsName(e.play)) stName = e.play;
                if (st.IsName("NefesAl")) stName = "NefesAl";
                sb.Append(t.ToString("F4", CultureInfo.InvariantCulture) + "," + stName + "," + st.normalizedTime.ToString("F3", CultureInfo.InvariantCulture));
                foreach (string n in job.nodes)
                {
                    Transform node = n == "." ? w.transform : w.transform.Find(n);
                    if (node == null) throw new Exception("dugum yok: " + n);
                    Vector3 p = cam.transform.InverseTransformPoint(node.position) * 1000f;
                    sb.Append("," + p.x.ToString("F2", CultureInfo.InvariantCulture) + "," + p.y.ToString("F2", CultureInfo.InvariantCulture) + "," + p.z.ToString("F2", CultureInfo.InvariantCulture));
                }
                sb.AppendLine();

                for (int k = 0; k < shots.Count; k++)
                {
                    if (Mathf.Abs(shots[k] - t) < dt * 0.5f)
                    {
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, cfg.width, cfg.height), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        cam.targetTexture = null;
                        File.WriteAllBytes(Path.Combine(cfg.outDir, job.id + "_t" + Mathf.RoundToInt(shots[k] * 1000f).ToString("D4") + ".png"), tex.EncodeToPNG());
                    }
                }
            }
            File.WriteAllText(Path.Combine(cfg.outDir, job.id + ".csv"), sb.ToString(), Encoding.UTF8);
            Debug.Log("PaGorsel is tamam: " + job.id);
        }
    }

    static string GetPath(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
