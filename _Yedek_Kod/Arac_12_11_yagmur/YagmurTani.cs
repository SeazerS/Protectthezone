using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// kopya: sehir sahnesinin zemin malzemeleri, hacimler, isiklar
public static class YagmurTani
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var sahne = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        foreach (var k in sahne.GetRootGameObjects())
            sb.AppendLine("KOK " + k.name + " aktif=" + k.activeSelf + " cocuk=" + k.transform.childCount + " rend=" + k.GetComponentsInChildren<Renderer>(true).Length);
        foreach (var ad in new[] { "Yollar", "Zemin" })
        {
            var gl = Object.FindObjectsOfType<Transform>(true).Where(t => t.name == ad).ToList();
            foreach (var g in gl)
            {
                sb.AppendLine("== " + Yol(g));
                var rs = g.GetComponentsInChildren<Renderer>(true);
                var gruplar = rs.SelectMany(r => r.sharedMaterials.Where(m => m != null).Select(m => (r, m))).GroupBy(x => x.m);
                foreach (var gr in gruplar.OrderByDescending(x => x.Count()))
                {
                    var m = gr.Key;
                    string s = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("0.00") : "-";
                    string met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("0.00") : "-";
                    string gm = m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") != null ? "mgmap" : "";
                    string bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "";
                    var b = gr.First().r.bounds;
                    sb.AppendLine($"  {gr.Count(),4} {m.name} | {m.shader.name} | sm={s} met={met} {gm} | {bc} | {AssetDatabase.GetAssetPath(m)} | ornek {gr.First().r.name} y={b.center.y:0.0}");
                }
            }
        }
        foreach (var v in Object.FindObjectsOfType<Volume>(true))
            sb.AppendLine("HACIM " + Yol(v.transform) + " pri=" + v.priority + " w=" + v.weight + " global=" + v.isGlobal + " profil=" + (v.sharedProfile != null ? v.sharedProfile.name + ":" + string.Join(",", v.sharedProfile.components.Select(c => c.GetType().Name)) : "yok"));
        var isiklar = Object.FindObjectsOfType<Light>(true);
        foreach (var g in isiklar.GroupBy(l => l.type)) sb.AppendLine("ISIK " + g.Key + " " + g.Count() + " golgeli=" + g.Count(l => l.shadows != LightShadows.None));
        sb.AppendLine("SokakLambasi " + Object.FindObjectsOfType<SokakLambasi>(true).Length + " UzakIsik " + Object.FindObjectsOfType<UzakIsik>(true).Length);
        foreach (var c in Object.FindObjectsOfType<Camera>(true)) sb.AppendLine("KAMERA " + Yol(c.transform) + " tag=" + c.tag + " far=" + c.farClipPlane + " aktif=" + c.isActiveAndEnabled);
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        sb.AppendLine("GGS " + (gg != null ? Yol(gg.transform) + " bilesenler: " + string.Join(",", gg.GetComponents<Component>().Select(c => c.GetType().Name)) : "yok"));
        sb.AppendLine("Ortam " + RenderSettings.ambientMode + " sis " + RenderSettings.fogMode + " " + RenderSettings.fogDensity + " gok " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "yok"));
        File.WriteAllText("X:/yagmur/tani.txt", sb.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;
}
