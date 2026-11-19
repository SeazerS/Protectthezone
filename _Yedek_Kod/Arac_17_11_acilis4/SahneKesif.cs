using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): 7. surum sinematigi icin kesif - Karantina lambalari / jeneratorler / zombi animator durumlari / URP golge ayarlari. -skOut <klasor>
public static class SahneKesif
{
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) => sb.AppendLine(s);

    public static void Run()
    {
        string cikti = Arg("-skOut") ?? "E:/ptz_out/kesif";
        Directory.CreateDirectory(cikti);
        int kod = 0;
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
            L("== URP ==");
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) L($"ekIsikGolge {urp.supportsAdditionalLightShadows} cozunurluk {urp.additionalLightsShadowmapResolution} enFazlaEkIsik {urp.maxAdditionalLightsCount} anaGolge {urp.supportsMainLightShadows} golgeMesafe {urp.shadowDistance} softShadows {urp.supportsSoftShadows} hdr {urp.supportsHDR}");
            L($"sis {RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogDensity} renk {RenderSettings.fogColor} ortam {RenderSettings.ambientMode} {RenderSettings.ambientLight} skybox {(RenderSettings.skybox != null ? RenderSettings.skybox.name : "yok")}");

            L("== LAMBALAR (SokakLambasi) ==");
            foreach (var l in Object.FindObjectsOfType<SokakLambasi>(true).OrderBy(x => x.transform.position.z))
            {
                var isik = l.GetComponentInChildren<Light>(true);
                string isikS = isik != null ? $"{isik.type} yog {isik.intensity:F1} menzil {isik.range:F1} aci {isik.spotAngle:F0} renk {isik.color} golge {isik.shadows} yon {isik.transform.forward} pos {isik.transform.position}" : "isik yok";
                var ren = l.GetComponentsInChildren<Renderer>(true);
                string emis = string.Join("|", ren.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.IsKeywordEnabled("_EMISSION")).Select(m => m.name + ":" + m.GetColor("_EmissionColor")).Distinct());
                L($"{l.name} pos {l.transform.position} aktif {l.gameObject.activeInHierarchy} projektor {l.Projektor} titrek {l.titrek} kablosuz {l.kablosuz} oncelik {l.sebekeOnceligi} ampul {(l.AmpulNoktasi)} | {isikS} | emis {emis}");
            }
            L("== DIGER ISIKLAR ==");
            foreach (var i in Object.FindObjectsOfType<Light>(true))
                if (i.GetComponentInParent<SokakLambasi>() == null) L($"{i.name} {i.type} yog {i.intensity:F1} menzil {i.range:F1} pos {i.transform.position} aktif {i.gameObject.activeInHierarchy} ust {(i.transform.parent != null ? i.transform.parent.name : "-")}");
            L("== JENERATORLER (SavunmaNoktasi) ==");
            foreach (var s in Object.FindObjectsOfType<SavunmaNoktasi>(true))
            {
                var rs = s.GetComponentsInChildren<Renderer>(true);
                string sinir = rs.Length > 0 ? rs.Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; }).ToString() : "renderer yok";
                L($"{s.name} pos {s.transform.position} rot {s.transform.eulerAngles} sinir {sinir} cocuklar {string.Join(",", rs.Take(12).Select(r => r.name + "[" + string.Join("/", r.sharedMaterials.Where(m => m != null).Select(m => m.name)) + "]"))}");
            }
            foreach (var j in Object.FindObjectsOfType<JeneratorDestegi>(true)) L($"JeneratorDestegi {j.name} pos {j.transform.position}");
            foreach (var t in Object.FindObjectsOfType<Transform>(true)) if (t.name.Contains("Trafo") || t.name.Contains("AttackPoint") || t.name.Contains("Jenerator")) L($"nesne {t.name} pos {t.position} ust {(t.parent != null ? t.parent.name : "-")}");
            L("== OYUNCU ==");
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>(true);
            if (fpc != null) L($"oyuncu pos {fpc.transform.position} rot {fpc.transform.eulerAngles}");
            var kam = Camera.main; if (kam != null) L($"kamera pos {kam.transform.position} fov {kam.fieldOfView} near {kam.nearClipPlane}");
            L("== KABLOLAR ==");
            foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) L($"{lr.name} nokta {lr.positionCount} ust {(lr.transform.parent != null ? lr.transform.parent.name : "-")} mat {(lr.sharedMaterial != null ? lr.sharedMaterial.shader.name : "-")}");
            L("== SOKAK ZEMIN TARAMASI (x=-6..6, z=-60..60) ==");
            for (int z = -60; z <= 70; z += 10)
            {
                var satir = new StringBuilder($"z {z,4}: ");
                for (int x = -12; x <= 12; x += 3)
                {
                    bool v = Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out RaycastHit h, 60f, ~0, QueryTriggerInteraction.Ignore);
                    satir.Append(v ? (h.point.y > 1.5f ? "#" : (h.point.y > 0.3f ? "+" : ".")) : " ");
                }
                L(satir.ToString());
            }
            L("== ZOMBI PREFABLARI ==");
            foreach (var yol in Directory.GetFiles("Assets/Prefab/Zombies", "*.prefab"))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol.Replace('\\', '/'));
                var an = p.GetComponentInChildren<Animator>(true);
                var smr = p.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                float boy = smr.Length > 0 ? smr.Max(s => s.localBounds.max.y * s.transform.lossyScale.y) : 0f;
                L($"-- {Path.GetFileNameWithoutExtension(yol)} olcek {p.transform.localScale} animator {(an != null ? an.runtimeAnimatorController?.name : "yok")} insansi {(an != null && an.isHuman)} smr {smr.Length} boy~{boy:F2}");
                var ac = an != null ? an.runtimeAnimatorController as AnimatorController : null;
                if (ac == null && an != null && an.runtimeAnimatorController is AnimatorOverrideController aoc) ac = aoc.runtimeAnimatorController as AnimatorController;
                if (ac != null)
                {
                    foreach (var st in ac.layers[0].stateMachine.states)
                    {
                        var m = st.state.motion;
                        string klip = m is AnimationClip c ? $"{c.name} {c.length:F2} sn dongu {c.isLooping}" : (m is BlendTree bt ? "blendtree " + bt.name : "yok");
                        L($"   durum {st.state.name}: {klip}");
                    }
                    L("   parametreler: " + string.Join(", ", ac.parameters.Select(q => q.name + ":" + q.type)));
                }
                if (an != null && an.isHuman)
                {
                    var kafa = an.GetBoneTransform(HumanBodyBones.Head);
                    L($"   kafa {(kafa != null ? kafa.name : "yok")} yukseklik {(kafa != null ? (kafa.position.y - p.transform.position.y) : 0f):F2}");
                }
            }
            L("== BITTI ==");
        }
        catch (Exception e) { L("ISTISNA " + e); kod = 1; }
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        EditorApplication.Exit(kod);
    }
}
