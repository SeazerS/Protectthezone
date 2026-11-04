using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (kopyada, ses kapali): varil patlamasi hasari + zombide yanma + yerdeki ates. -yOut <klasor> -ySahne <yol>
public static class YanmaTest
{
    static string cikti;
    static int kare, adim, adimKare;
    static readonly List<string> log = new List<string>();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.Add($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllLines(Path.Combine(cikti, "log.txt"), log); }

    public static void Run()
    {
        cikti = Arg("-yOut") ?? "X:/yanma";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-ySahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m} {st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir()
    {
        L("BITTI");
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }

    static void Gec(int a) { adim = a; adimKare = kare; }
    static int K => kare - adimKare;
    static Camera kam;
    static PatlayanVaril varil;
    static Vector3 vMerkez;
    static readonly List<(Dusman d, float mesafe, float can0)> dizi = new List<(Dusman, float, float)>();
    static Dusman yuruyen;
    static float patlamaZamani;
    static int oldurme0;
    static readonly float[] Mesafeler = { 0.9f, 1.7f, 2.5f, 3.3f, 4.1f, 5.4f };

    static int Oldurme() => (int)typeof(GameManager).GetField("toplamOldurme", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(GameManager.Instance);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (GameManager.Instance == null || kare < 10) return;
            GameManager.Instance.HealtBar.fillAmount = 1f;
            GameManager.Instance.AttackHeal = 1f;
            switch (adim)
            {
                case 0:
                    if (Dusman.Hepsi.Count(d => d != null && !d.OlduMu) < Mesafeler.Length + 3 && K < 2400) return;
                    // açıkta, etrafı düz bir varil
                    varil = PatlayanVaril.Hepsi.Where(v => !v.tup && !v.Patladi).OrderBy(Engel).FirstOrDefault();
                    if (varil == null) { L("varil yok"); Bitir(); return; }
                    vMerkez = varil.Sinir().center;
                    L($"varil {varil.name} {vMerkez} engel {Engel(varil)}  toplam varil {PatlayanVaril.Hepsi.Count}");
                    Diz();
                    oldurme0 = Oldurme();
                    Cek("0_once");
                    varil.Tutustur(0.02f);
                    Gec(1);
                    return;
                case 1:
                    if (!varil.Patladi) { if (K > 30) { L("patlamadi"); Bitir(); } return; }
                    patlamaZamani = Time.time;
                    Rapor("patlama sonrasi");
                    Gec(2);
                    return;
                case 2:
                    if (K == 6) Cek("1_patlama_0.2sn");
                    if (K == 24) { Cek("2_yanan_0.8sn"); }
                    if (K == 30)
                    {
                        // sağ kalan / yeni bir zombi yerdeki ateşin içinden geçsin
                        yuruyen = Dusman.Hepsi.FirstOrDefault(d => d != null && !d.OlduMu && !dizi.Any(x => x.d == d));
                        if (yuruyen != null)
                        {
                            Koy(yuruyen, vMerkez + Vector3.right * 2.6f);
                            L($"yuruyen {yuruyen.name} can {yuruyen.heal:F0} ateşe 2.6 m");
                        }
                    }
                    if (K > 30 && K < 75 && yuruyen != null && !yuruyen.OlduMu)
                    {
                        // ateşin içinden geçir
                        var ajan = yuruyen.GetComponent<NavMeshAgent>();
                        if (ajan != null && ajan.enabled && ajan.isOnNavMesh) ajan.SetDestination(vMerkez - Vector3.right * 4f);
                    }
                    if (K == 45) Cek("3_yanan_1.5sn");
                    if (K == 60) Rapor("2 sn");
                    if (K == 50)
                    {
                        // görünüş için: canı yüksek iki zombi ateşe girip yanarak yürüsün
                        int n = 0;
                        foreach (var d in Dusman.Hepsi.Where(z => z != null && !z.OlduMu && z != yuruyen).Take(2))
                        {
                            d.heal = 2000f;
                            Koy(d, vMerkez + Quaternion.Euler(0f, 120f * n++, 0f) * Vector3.forward * 0.8f);
                            izle.Add(d);
                        }
                        L($"izlenen {izle.Count}");
                    }
                    if (K == 62 || K == 75 || K == 105 || K == 135 || K == 165) foreach (var d in izle) YakinCek(d, K);
                    if (K == 90) { Rapor("3 sn"); Cek("4_3sn"); }
                    if (K == 150) Rapor("5 sn");
                    if (K == 240) { Rapor("8 sn"); Cek("5_8sn"); }
                    if (K == 330) { Rapor("11 sn"); L($"oldurme farki {Oldurme() - oldurme0}"); Bitir(); }
                    return;
            }
        }
        catch (Exception e) { L("HATA " + e); Bitir(); }
    }

    // varilin çevresinde 5 m'de kaç engel var (az olan iyi)
    static int Engel(PatlayanVaril v)
    {
        Vector3 c = v.Sinir().center + Vector3.up * 0.3f;
        int n = 0;
        for (int i = 0; i < 12; i++)
        {
            Vector3 y = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
            if (Physics.Raycast(c, y, 5.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) n++;
            if (!NavMesh.SamplePosition(v.Sinir().center + y * 3f, out _, 0.6f, NavMesh.AllAreas)) n++;
        }
        return n;
    }

    static void Diz()
    {
        var canli = Dusman.Hepsi.Where(d => d != null && !d.OlduMu).ToList();
        for (int i = 0; i < Mesafeler.Length && i < canli.Count; i++)
        {
            var d = canli[i];
            float aci = 40f + i * 52f;
            Vector3 yer = vMerkez + Quaternion.Euler(0f, aci, 0f) * Vector3.forward * (Mesafeler[i] + 0.3f);
            Koy(d, yer);
            d.zararGormezMi = false;
            dizi.Add((d, Mesafeler[i], d.heal));
        }
        Physics.SyncTransforms();
        foreach (var x in dizi)
            L($"  {x.d.name} hedef {x.mesafe} m gercek {Vector3.Distance(vMerkez, x.d.GovdeSiniri.ClosestPoint(vMerkez)):F2} can {x.can0:F0} bomba {x.d.bombaHasari}");
    }

    static void Koy(Dusman d, Vector3 yer)
    {
        if (NavMesh.SamplePosition(yer, out NavMeshHit nh, 1.5f, NavMesh.AllAreas)) yer = nh.position;
        var ajan = d.GetComponent<NavMeshAgent>();
        var cc = d.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        if (ajan != null && ajan.enabled) ajan.Warp(yer);
        d.transform.position = yer;
        if (cc != null) cc.enabled = true;
    }

    static void Rapor(string ne)
    {
        L($"--- {ne}");
        var hepsi = new List<(Dusman d, float mesafe, float can0)>(dizi);
        if (yuruyen != null) hepsi.Add((yuruyen, -1f, 0f));
        foreach (var x in hepsi)
        {
            if (x.d == null) { L($"  ({x.mesafe} m) silindi"); continue; }
            var y = x.d.GetComponent<Yanma>();
            int ates = Object.FindObjectsOfType<Transform>().Count(t => t.name == "ZombiAlevi" && (t.position - x.d.transform.position).sqrMagnitude < 9f);
            L($"  {x.d.name} ({x.mesafe} m) can {x.d.heal:F0}/{x.can0:F0} oldu {x.d.OlduMu} yanma {(y != null ? y.Yaniyor.ToString() : "-")} alev {ates}");
        }
        L($"  sahnedeki ZombiAlevi {Object.FindObjectsOfType<Transform>().Count(t => t.name == "ZombiAlevi")} YanmaIsigi {Object.FindObjectsOfType<Light>().Count(l => l.name == "YanmaIsigi")} AtesAlani {Object.FindObjectsOfType<AtesAlani>().Count(a => a.enabled)}");
    }

    static void KamHazir()
    {
        if (kam != null) return;
        var ana = Camera.main;
        kam = new GameObject("TestKamerasi").AddComponent<Camera>();
        kam.nearClipPlane = 0.05f;
        kam.farClipPlane = 400f;
        var v = kam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        v.renderPostProcessing = true;
        v.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (ana != null) { kam.cullingMask = ana.cullingMask & ~(1 << 5); kam.clearFlags = ana.clearFlags; kam.backgroundColor = ana.backgroundColor; }
        kam.enabled = false;
    }

    static RenderTexture rt;
    static void Cek(string ad)
    {
        KamHazir();
        // varile çapraz yukarıdan, bütün halka görünsün; önü açık yönü seç
        Vector3 goz = vMerkez + new Vector3(-6.5f, 4.2f, -6.5f);
        float enIyi = -1f;
        for (int i = 0; i < 16; i++)
        {
            Vector3 g = vMerkez + Quaternion.Euler(0f, i * 22.5f, 0f) * new Vector3(0f, 3.8f, -8f);
            Vector3 f = vMerkez + Vector3.up * 0.5f - g;
            float acik = Physics.Raycast(g, f.normalized, out RaycastHit h, f.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.distance : f.magnitude + 1f;
            if (Physics.CheckSphere(g, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) acik = 0f;
            if (acik > enIyi) { enIyi = acik; goz = g; }
        }
        kam.fieldOfView = 55f;
        kam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(vMerkez + Vector3.up * 0.5f - goz));
        Kaydet(ad, 1280, 720);
    }

    static readonly List<Dusman> izle = new List<Dusman>();

    // yanan zombiye önden yakın çekim
    static void YakinCek(Dusman y, int k)
    {
        if (y == null) return;
        KamHazir();
        Vector3 c = y.OlduMu ? y.transform.position + Vector3.up * 0.5f : y.GovdeSiniri.center;
        Vector3 goz = c + y.transform.forward * 2.6f + Vector3.up * 0.35f + y.transform.right * 0.7f;
        kam.fieldOfView = 45f;
        kam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(c - goz));
        var yan = y.GetComponent<Yanma>();
        Kaydet($"6_yakin_{izle.IndexOf(y)}_k{k}", 1280, 720);
        // yandan: alev havada mı, derinin üstünde mi
        Vector3 yg = c + y.transform.right * 2.4f + Vector3.up * 0.2f;
        kam.transform.SetPositionAndRotation(yg, Quaternion.LookRotation(c - yg));
        Kaydet($"7_yan_{izle.IndexOf(y)}_k{k}", 1280, 720);
        kam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(c - goz));
        L($"yakin {izle.IndexOf(y)} k{k} can {y.heal:F0} yanma {(yan != null && yan.Yaniyor)} insan {y.GetComponent<Animator>()?.isHuman}");
        foreach (var t in Object.FindObjectsOfType<Transform>().Where(z => z.name == "ZombiAlevi" && (z.position - c).sqrMagnitude < 2.5f))
        {
            var alevR = t.GetComponentsInChildren<ParticleSystemRenderer>().FirstOrDefault(p => p.name == "Alev");
            L($"   alev yerel {y.transform.InverseTransformPoint(t.position)} olcek {t.localScale.x:F2} alevSinir {(alevR != null ? y.transform.InverseTransformPoint(alevR.bounds.center) + " boy " + alevR.bounds.size : "-")} kamUzak {(t.position - kam.transform.position).magnitude:F2}");
        }
        var an = y.GetComponent<Animator>();
        if (an != null && an.isHuman)
            foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.Head })
            {
                var bt = an.GetBoneTransform(b);
                if (bt != null) L($"   kemik {b} yerel {y.transform.InverseTransformPoint(bt.position)} olcek {bt.lossyScale.x:F3}");
            }
    }

    static void Kaydet(string ad, int W, int H)
    {
        if (rt == null) rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
    }
}
