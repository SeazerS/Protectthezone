using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): giris zombileri teshis
// Prefab: zombi prefablarinin klip / collider bilgisi.  Run: giris boyunca kare kare aktor kaydi.
// -gdOut <klasor> -gdSahne <yol>
public static class GirisTani
{
    static string cikti, sahne;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static void Prefab()
    {
        cikti = Arg("-gdOut") ?? "X:/giris/tani";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        var yollar = AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath).ToList();
        foreach (var y in yollar)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(y);
            if (go == null || go.GetComponent<Dusman>() == null) continue;
            var an = go.GetComponentInChildren<Animator>();
            var ag = go.GetComponent<NavMeshAgent>();
            sb.AppendLine($"=== {go.name}  ({y})");
            sb.AppendLine($"  agent speed={(ag != null ? ag.speed : -1):F2} radius={(ag != null ? ag.radius : -1):F2} scale={go.transform.localScale}");
            if (an != null)
            {
                sb.AppendLine($"  animator: avatar={(an.avatar != null ? an.avatar.name : "-")} human={(an.avatar != null && an.avatar.isHuman)} rootMotion={an.applyRootMotion} ctrl={(an.runtimeAnimatorController != null ? an.runtimeAnimatorController.name : "-")}");
                var ac = an.runtimeAnimatorController as AnimatorController;
                if (ac == null && an.runtimeAnimatorController is AnimatorOverrideController ov) sb.AppendLine("  override controller: " + ov.runtimeAnimatorController.name);
                if (ac != null)
                {
                    sb.AppendLine("  parametreler: " + string.Join(", ", ac.parameters.Select(p => p.name + ":" + p.type)));
                    foreach (var l in ac.layers)
                    {
                        sb.AppendLine($"  katman {l.name} varsayilan={l.stateMachine.defaultState?.name}");
                        foreach (var s in l.stateMachine.states)
                        {
                            var st = s.state;
                            sb.AppendLine($"    durum {st.name} hiz={st.speed} motion={(st.motion != null ? st.motion.name : "-")} footIK={st.iKOnFeet}");
                            foreach (var t in st.transitions)
                                sb.AppendLine($"      -> {(t.destinationState != null ? t.destinationState.name : "?")} exit={t.hasExitTime}@{t.exitTime:F2} sure={t.duration:F2} kosul=[{string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold))}]");
                        }
                        foreach (var t in l.stateMachine.anyStateTransitions)
                            sb.AppendLine($"    ANY -> {(t.destinationState != null ? t.destinationState.name : "?")} sure={t.duration:F2} kosul=[{string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold))}]");
                    }
                    foreach (var c in ac.animationClips.Distinct())
                    {
                        string yol = AssetDatabase.GetAssetPath(c);
                        var mi = AssetImporter.GetAtPath(yol) as ModelImporter;
                        string ayar = "";
                        if (mi != null)
                        {
                            var ca = mi.clipAnimations.FirstOrDefault(k => k.name == c.name) ?? mi.defaultClipAnimations.FirstOrDefault(k => k.name == c.name);
                            if (ca != null) ayar = $" loop={ca.loopTime} bakeXZ={ca.lockRootPositionXZ} origXZ={ca.keepOriginalPositionXZ} bakeY={ca.lockRootHeightY} origY={ca.keepOriginalPositionY} feetY={ca.heightFromFeet} bakeRot={ca.lockRootRotation} origRot={ca.keepOriginalOrientation} mirror={ca.mirror}";
                            ayar += $" tip={mi.animationType}";
                        }
                        sb.AppendLine($"    klip {c.name} uzunluk={c.length:F2} ort={c.averageSpeed:F3} gorunen={c.apparentSpeed:F3} insan={c.isHumanMotion} loop={c.isLooping} genelKok={c.hasGenericRootTransform} egriler={c.hasMotionCurves}/{c.hasRootCurves}{ayar}  [{yol}]");
                    }
                }
            }
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
            {
                string yol = col.transform == go.transform ? "(kok)" : AnimationUtility.CalculateTransformPath(col.transform, go.transform);
                string ek = col is CapsuleCollider cc ? $" r={cc.radius:F2} h={cc.height:F2} c={cc.center}" : col is BoxCollider bc ? $" boy={bc.size} c={bc.center}" : col is SphereCollider sc ? $" r={sc.radius:F2}" : "";
                sb.AppendLine($"  collider {col.GetType().Name} {yol} trigger={col.isTrigger} katman={LayerMask.LayerToName(col.gameObject.layer)} aktif={col.enabled}{ek}");
            }
        }
        File.WriteAllText(Path.Combine(cikti, "prefablar.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    // ------------------------------------------------------------ giris kaydi
    static int kare;
    static StreamWriter yaz;
    static readonly Dictionary<GirisAktor, (Vector3 kok, Vector3 kalca, Vector3 sol, Vector3 sag)> onceki = new Dictionary<GirisAktor, (Vector3, Vector3, Vector3, Vector3)>();
    static System.Diagnostics.Stopwatch saat = new System.Diagnostics.Stopwatch();
    static StringBuilder ozet = new StringBuilder();

    public static void Run()
    {
        cikti = Arg("-gdOut") ?? "X:/giris/tani";
        sahne = Arg("-gdSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        yaz = new StreamWriter(Path.Combine(cikti, "kayit.csv"));
        yaz.WriteLine("kare;t;i;ad;x;y;z;kalcaY;kaldirma;dKok;dKalcaYatay;solY;sagY;solHiz;sagHiz;govdeHiz;animHiz;durum;norm;gecis;gorunur");
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Warning) ozet.AppendLine("[" + t + "] " + m.Split('\n')[0]);
        };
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
            long ms = saat.ElapsedMilliseconds;
            saat.Restart();
            var g = GirisSahnesi.Aktif;
            if (g == null)
            {
                if (kare > 60) Bitir();
                return;
            }
            if (ms > 60) ozet.AppendLine($"YAVAS KARE k{kare} t{g.Zaman:F2} {ms} ms");
            var cam = Camera.main;
            for (int i = 0; ; i++)
            {
                var a = g.AktorAl(i);
                if (a == null) { if (i > 40) break; continue; }
                Kaydet(g, i, a, cam);
            }
            if (g.Zaman > 19.5f) Bitir();
        }
        catch (Exception e) { ozet.AppendLine("HATA " + e); Bitir(); }
    }

    static void Kaydet(GirisSahnesi g, int i, GirisAktor a, Camera cam)
    {
        var an = a.animator;
        Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips), sol = an.GetBoneTransform(HumanBodyBones.LeftFoot), sag = an.GetBoneTransform(HumanBodyBones.RightFoot);
        var zo = a.GetComponent<ZeminOturtma>();
        float kaldirma = zo != null ? (float)typeof(ZeminOturtma).GetField("kaldirma", Ozel).GetValue(zo) : 0f;
        Vector3 kok = a.transform.position;
        var simdi = (kok, kalca.position, sol.position, sag.position);
        float dKok = 0, dKalca = 0, solHiz = 0, sagHiz = 0, govde = 0;
        float dt = Time.deltaTime > 0 ? Time.deltaTime : 1f / 30f;
        if (onceki.TryGetValue(a, out var o))
        {
            dKok = Vector3.Distance(kok, o.kok);
            Vector3 dk = kalca.position - o.kalca; dk.y = 0; dKalca = dk.magnitude;
            Vector3 ds = sol.position - o.sol; ds.y = 0; solHiz = ds.magnitude / dt;
            Vector3 dr = sag.position - o.sag; dr.y = 0; sagHiz = dr.magnitude / dt;
            govde = dKalca / dt;
        }
        onceki[a] = simdi;
        var st = an.GetCurrentAnimatorStateInfo(0);
        string durum = st.IsName("Walk") ? "Walk" : st.IsName("Scream") ? "Scream" : st.IsName("Saldiri") ? "Saldiri" : st.IsName("Run") ? "Run" : st.IsName("Death") ? "Death" : st.shortNameHash.ToString();
        durum += "|" + a.Hiz.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "|" + (a.vardi ? "V" : "") + (a.oldu ? "O" : "") + "|" + a.sikisma.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        bool gorunur = a.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.isVisible);
        var c = System.Globalization.CultureInfo.InvariantCulture;
        yaz.WriteLine(string.Join(";", new object[] { kare, g.Zaman.ToString("F3", c), i, a.name, kok.x.ToString("F3", c), kok.y.ToString("F3", c), kok.z.ToString("F3", c), kalca.position.y.ToString("F3", c), kaldirma.ToString("F3", c),
            dKok.ToString("F3", c), dKalca.ToString("F3", c), (sol.position.y - kok.y).ToString("F3", c), (sag.position.y - kok.y).ToString("F3", c), solHiz.ToString("F3", c), sagHiz.ToString("F3", c), govde.ToString("F3", c),
            an.speed.ToString("F2", c), durum, st.normalizedTime.ToString("F3", c), an.IsInTransition(0), gorunur }));
    }

    static void Bitir()
    {
        yaz?.Flush();
        yaz?.Close();
        File.WriteAllText(Path.Combine(cikti, "ozet.txt"), ozet.ToString());
        EditorApplication.Exit(0);
    }
}
