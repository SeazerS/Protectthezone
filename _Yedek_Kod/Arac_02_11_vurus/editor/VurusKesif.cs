using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): saldiri kliplerini zombilere uygulayip el / kalca / ayak olcumu + yandan kare kare goruntu.
// -vkOut <klasor> [-vkKlip <yol;yol>] [-vkAralik 0.1]
public static class VurusKesif
{
    static readonly string[] Zombiler =
    {
        "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab",
        "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab",
        "Assets/Prefab/Zombies/Parasite L Starkie.prefab",
    };
    static string[] klipYollari =
    {
        "Assets/Animasyon/Ortak/Zombi_Vurus.anim",
        "Assets/Animasyon/Enemy_Animation/Zombie Attack.fbx",
        "Assets/Animasyon/Enemy_Animation/Mutant Jump Attack.fbx",
    };

    static string cikti;
    static int kare;
    static float aralik = 0.1f;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "vurus.txt"), sb.ToString()); }

    class Is { public AnimationClip klip; public string klipAd; public List<Animator> zombiler = new List<Animator>(); public float bas; }
    static readonly List<Is> isler = new List<Is>();
    static int sira = -1;
    static float isBas;
    static readonly List<Vector3> yerler = new List<Vector3>();
    static readonly Dictionary<Animator, (Vector3 kok, StringBuilder csv)> kayit = new Dictionary<Animator, (Vector3, StringBuilder)>();

    public static AnimationClip Klip(string yol)
    {
        if (yol.EndsWith(".anim")) return AssetDatabase.LoadAssetAtPath<AnimationClip>(yol);
        return AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    public static void Run()
    {
        cikti = Arg("-vkOut") ?? "X:/vurus";
        Directory.CreateDirectory(cikti);
        if (Arg("-vkKlip") != null) klipYollari = Arg("-vkKlip").Split(';');
        aralik = float.Parse(Arg("-vkAralik") ?? "0.1", C);
        foreach (var y in klipYollari)
        {
            var k = Klip(y);
            if (k == null) { L("KLIP YOK " + y); continue; }
            var ayar = AnimationUtility.GetAnimationClipSettings(k);
            L($"KLIP {y} ad={k.name} sure={k.length:F2} kare/sn={k.frameRate} insansi={k.humanMotion} dongu={ayar.loopTime} kokXZ_gomulu={ayar.loopBlendPositionXZ} kokY_gomulu={ayar.loopBlendPositionY} kokDon_gomulu={ayar.loopBlendOrientation} ayaktan={ayar.heightFromFeet} " +
              $"olaylar=[{string.Join(", ", AnimationUtility.GetAnimationEvents(k).Select(e => e.functionName + "@" + e.time.ToString("F2", C)))}] ortalamaHiz={k.averageSpeed:F2} apparentSpeed={k.apparentSpeed:F2}");
        }
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        Object.FindObjectOfType<GameManager>().girisSahnesi = false;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; rt = new RenderTexture(900, 600, 24); tex = new Texture2D(900, 600, TextureFormat.RGB24, false); return; }
            if (kare <= 20) foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
            if (kare < 20) return;
            if (kare == 20) { Hazirla(); return; }
            if (sira < 0 || sira >= isler.Count) return;
            var i = isler[sira];
            float t = Time.time - isBas;
            // kemikleri kaydet
            foreach (var a in i.zombiler) Olc(a, t);
            // görüntü
            if (t >= sonrakiCekim - 1e-4f)
            {
                Cek(i.klipAd + "_" + t.ToString("0.00", C).Replace('.', '_'));
                sonrakiCekim += aralik;
            }
            if (t > i.klip.length + 0.25f) IsBitir();
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }

    static float sonrakiCekim;

    static void Hazirla()
    {
        GameManager.Instance.StopAllCoroutines();
        cam = Camera.main;
        var brain = cam.GetComponent<CinemachineBrain>();
        if (brain != null) brain.enabled = false;
        foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var oyuncu = Object.FindObjectOfType<FirstPersonController>();
        if (oyuncu != null) foreach (var r in oyuncu.GetComponentsInChildren<Renderer>()) r.enabled = false;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.fieldOfView = 40f;
        var g = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (g != null) g.Saat = 12f;

        // her klip + zombi ayrı iş: tek zombi, yandan yakın
        int n = 0;
        foreach (var y in klipYollari)
        for (int z = 0; z < Zombiler.Length; z++)
        {
            var k = Klip(y);
            if (k == null) continue;
            var ctrl = new AnimatorController();
            ctrl.AddLayer("Base");
            var st = ctrl.layers[0].stateMachine.AddState("Vurus");
            st.motion = k;
            st.iKOnFeet = false;
            var isim = new Is { klip = k, klipAd = Path.GetFileNameWithoutExtension(y).Replace(" ", "") + "_" + Path.GetFileNameWithoutExtension(Zombiler[z]).Split(' ', '_')[0] };
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Zombiler[z]);
                if (pf == null) { L("PREFAB YOK " + Zombiler[z]); continue; }
                Vector3 p = new Vector3(-1f, 0f, -36f + n * 7f);
                if (NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas)) p = h.position;
                var go = Object.Instantiate(pf, p, Quaternion.LookRotation(Vector3.back));
                // zombi kodu kapalı (Dusman / ses / tepki), sadece zemine oturtma çalışır
                foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (!(c is ZeminOturtma)) c.enabled = false;
                foreach (var c in go.GetComponentsInChildren<NavMeshAgent>()) c.enabled = false;
                foreach (var c in go.GetComponentsInChildren<CharacterController>()) c.enabled = false;
                if (go.GetComponent<ZeminOturtma>() == null) go.AddComponent<ZeminOturtma>();
                var an = go.GetComponent<Animator>();
                an.runtimeAnimatorController = ctrl;
                an.applyRootMotion = false;
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                an.enabled = false;
                isim.zombiler.Add(an);
            }
            isler.Add(isim);
            n++;
        }
        L("is " + isler.Count);
        Sonraki();
    }

    static void Sonraki()
    {
        sira++;
        if (sira >= isler.Count) { L("bitti"); EditorApplication.Exit(0); return; }
        var i = isler[sira];
        foreach (var a in i.zombiler)
        {
            a.enabled = true;
            a.Play("Vurus", 0, 0f);
            kayit[a] = (a.transform.position, new StringBuilder("t;sagEl_ileri;sagEl_yuk;solEl_ileri;solEl_yuk;kalca_ileri;kalca_yuk;kalca_yan;sagAyak_yuk;solAyak_yuk;sagAyak_ileri;solAyak_ileri\n"));
        }
        // yandan (zombinin solundan, biraz önden) kamera; boyuna göre uzaklık
        Vector3 orta = i.zombiler.Aggregate(Vector3.zero, (s, a) => s + a.transform.position) / Mathf.Max(1, i.zombiler.Count);
        float boy = i.klipAd.Contains("Pumpkinhulk") ? 1.8f : 1f;
        cam.transform.position = orta + new Vector3(4.2f * boy, 1.15f * boy, -1.6f * boy);
        cam.transform.rotation = Quaternion.LookRotation(orta + Vector3.up * 0.95f * boy - cam.transform.position);
        cam.fieldOfView = 42f;
        isBas = Time.time;
        sonrakiCekim = 0f;
    }

    static void Olc(Animator a, float t)
    {
        if (!kayit.TryGetValue(a, out var k) || !a.isHuman) return;
        Transform tr = a.transform;
        Vector3 Y(HumanBodyBones b) { var x = a.GetBoneTransform(b); return x != null ? tr.InverseTransformPoint(x.position) : Vector3.zero; }
        float s = Mathf.Abs(tr.lossyScale.y);
        Vector3 se = Y(HumanBodyBones.RightHand) * s, so = Y(HumanBodyBones.LeftHand) * s, ka = Y(HumanBodyBones.Hips) * s,
                sa = Y(HumanBodyBones.RightFoot) * s, sl = Y(HumanBodyBones.LeftFoot) * s;
        k.csv.AppendLine(string.Join(";", new[] { t, se.z, se.y, so.z, so.y, ka.z, ka.y, ka.x, sa.y, sl.y, sa.z, sl.z }.Select(v => v.ToString("F3", C))));
    }

    static void IsBitir()
    {
        var i = isler[sira];
        foreach (var a in i.zombiler)
        {
            if (kayit.TryGetValue(a, out var k))
                File.WriteAllText(Path.Combine(cikti, i.klipAd + "_" + a.name.Replace("(Clone)", "").Replace(" ", "_") + ".csv"), k.csv.ToString());
            a.enabled = false;
            a.gameObject.SetActive(false);
        }
        Sonraki();
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }
}
