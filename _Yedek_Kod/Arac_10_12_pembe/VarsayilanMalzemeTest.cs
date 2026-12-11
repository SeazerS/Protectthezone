using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// GECICI (kopyada): 10.12 kodla olusturulan nesnelerin malzeme atanmazsa hangi YERLESIK varsayilani aldigi (editorde / oyuncuda farkli olabilir):
// CreatePrimitive (6 tur), AddComponent<MeshRenderer / ParticleSystem / LineRenderer / TrailRenderer / SpriteRenderer>. -vmOut <klasor>
public static class VarsayilanMalzemeTest
{
    public static void Run()
    {
        var x = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(x, "-vmOut");
        string cikti = i >= 0 && i + 1 < x.Length ? x[i + 1] : "E:/ptz_out/varsayilan_malzeme";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine("renderPipeline: " + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "yok"));
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (rp != null)
            {
                sb.AppendLine($"  defaultMaterial = {Ad(rp.defaultMaterial)}; defaultParticleMaterial = {Ad(rp.defaultParticleMaterial)}; defaultLineMaterial = {Ad(rp.defaultLineMaterial)}; defaultTerrainMaterial = {Ad(rp.defaultTerrainMaterial)}; defaultUIMaterial = {Ad(rp.defaultUIMaterial)}");
            }
            foreach (PrimitiveType t in Enum.GetValues(typeof(PrimitiveType)))
            {
                var g = GameObject.CreatePrimitive(t);
                sb.AppendLine($"CreatePrimitive({t}): {Ad(g.GetComponent<Renderer>().sharedMaterial)}");
                UnityEngine.Object.DestroyImmediate(g);
            }
            var go = new GameObject("t");
            sb.AppendLine("AddComponent<MeshRenderer>: " + Ad(go.AddComponent<MeshRenderer>().sharedMaterial));
            UnityEngine.Object.DestroyImmediate(go);
            go = new GameObject("t");
            sb.AppendLine("AddComponent<ParticleSystem>: " + Ad(go.AddComponent<ParticleSystem>().GetComponent<ParticleSystemRenderer>().sharedMaterial));
            UnityEngine.Object.DestroyImmediate(go);
            go = new GameObject("t");
            sb.AppendLine("AddComponent<LineRenderer>: " + Ad(go.AddComponent<LineRenderer>().sharedMaterial));
            UnityEngine.Object.DestroyImmediate(go);
            go = new GameObject("t");
            sb.AppendLine("AddComponent<TrailRenderer>: " + Ad(go.AddComponent<TrailRenderer>().sharedMaterial));
            UnityEngine.Object.DestroyImmediate(go);
            go = new GameObject("t");
            sb.AppendLine("AddComponent<SpriteRenderer>: " + Ad(go.AddComponent<SpriteRenderer>().sharedMaterial));
            UnityEngine.Object.DestroyImmediate(go);
        }
        catch (Exception e) { sb.AppendLine("ISTISNA " + e); }
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    static string Ad(Material m) => m == null ? "NULL" : $"{m.name} ({(m.shader != null ? m.shader.name : "shader yok")})";
}
