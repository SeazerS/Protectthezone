using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// GECICI (sadece kopyada): hangi varlik build'e giriyor, doku / ses / model ayarlari, sahne istatistikleri.
public static class ProjeDenetim
{
    static string[] Sahneler = { "Assets/Scenes/AnaMenu.unity", "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" };

    public static void Calistir()
    {
        string cikti = "X:/denetim";
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-denetimOut") cikti = args[i + 1];
        Directory.CreateDirectory(cikti);

        // 1) Kullanilan varliklar: sahneler + Resources altindaki her sey (build'e hep girer)
        var kullanilan = new Dictionary<string, HashSet<string>>(); // yol -> hangi kaynaklardan
        void Ekle(string kaynak, string kok)
        {
            foreach (string d in AssetDatabase.GetDependencies(kok, true))
            {
                if (!kullanilan.TryGetValue(d, out var set)) kullanilan[d] = set = new HashSet<string>();
                set.Add(kaynak);
            }
        }
        foreach (string s in Sahneler) Ekle(Path.GetFileNameWithoutExtension(s), s);
        foreach (string g in AssetDatabase.FindAssets("", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p)) Ekle("Resources", p);
        }
        // ProjectSettings'te baglananlar (URP asset'leri, ses mixer...) - GraphicsSettings / QualitySettings
        foreach (string p in Directory.GetFiles("Assets/Settings", "*.asset")) Ekle("Ayarlar", p.Replace('\\', '/'));

        var sb = new StringBuilder();
        // 2) Ust klasor bazinda toplam / kullanilan
        var tumDosyalar = AssetDatabase.FindAssets("", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".cs")).Distinct().ToList();
        sb.AppendLine("== UST KLASOR: toplam dosya / kullanilan dosya / toplam MB / kullanilan MB (cs haric)");
        foreach (var grup in tumDosyalar.GroupBy(p => p.Split('/').Length > 2 ? p.Split('/')[1] : "(kok)").OrderByDescending(g => g.Sum(Boyut)))
        {
            long top = grup.Sum(Boyut), kul = grup.Where(kullanilan.ContainsKey).Sum(Boyut);
            sb.AppendLine($"{grup.Key,-34} {grup.Count(),6} / {grup.Count(kullanilan.ContainsKey),6}   {top / 1048576f,8:F1} MB / {kul / 1048576f,8:F1} MB");
        }

        // 3) Kullanilan dokular
        sb.AppendLine();
        sb.AppendLine("== KULLANILAN DOKULAR (yol | yukleme boyutu | max | sikistirma | okunabilir | mip | bellek MB | kaynak)");
        long dokuToplam = 0;
        var dokular = kullanilan.Keys.Where(p => AssetImporter.GetAtPath(p) is TextureImporter).OrderBy(p => p).ToList();
        var kaynakBoyutlari = new List<string>();
        foreach (string p in dokular)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            var t = AssetDatabase.LoadAssetAtPath<Texture>(p);
            long bellek = t != null ? Profiler.GetRuntimeMemorySizeLong(t) : 0;
            dokuToplam += bellek;
            string kay = string.Join(",", kullanilan[p].OrderBy(x => x));
            sb.AppendLine($"{p} | {(t != null ? t.width + "x" + t.height : "?")} | max {ti.maxTextureSize} | {ti.textureCompression} | R/W {ti.isReadable} | mip {ti.mipmapEnabled} | {bellek / 1048576f:F2} | {kay}");
        }
        sb.AppendLine($"TOPLAM kullanilan doku bellegi (editor olcumu): {dokuToplam / 1048576f:F1} MB, {dokular.Count} doku");

        // 4) Kullanilan sesler
        sb.AppendLine();
        sb.AppendLine("== KULLANILAN SESLER (yol | sure sn | kanal | loadType | sikistirma | preload | dosya MB | kaynak)");
        foreach (string p in kullanilan.Keys.Where(p => AssetImporter.GetAtPath(p) is AudioImporter).OrderBy(p => p))
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(p);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            var ayar = ai.defaultSampleSettings;
            sb.AppendLine($"{p} | {(clip != null ? clip.length.ToString("F1") : "?")} | {(clip != null ? clip.channels : 0)} | {ayar.loadType} | {ayar.compressionFormat} q{ayar.quality:F2} | mono {ai.forceToMono} | {Boyut(p) / 1048576f:F2} | {string.Join(",", kullanilan[p].OrderBy(x => x))}");
        }

        // 5) Kullanilan modeller (mesh)
        sb.AppendLine();
        sb.AppendLine("== KULLANILAN MODELLER (yol | uc sayisi | okunabilir | mesh sikistirma | kaynak)");
        foreach (string p in kullanilan.Keys.Where(p => AssetImporter.GetAtPath(p) is ModelImporter).OrderBy(p => p))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            int uc = 0;
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) uc += (int)(m.GetIndexCount(0) / 3) + (m.subMeshCount > 1 ? 0 : 0);
            sb.AppendLine($"{p} | tri~{uc} | R/W {mi.isReadable} | {mi.meshCompression} | {string.Join(",", kullanilan[p].OrderBy(x => x))}");
        }

        // 6) Kullanilmayan ust klasorler (hicbir dosyasi build'e girmiyor)
        sb.AppendLine();
        sb.AppendLine("== HIC KULLANILMAYAN UST KLASORLER");
        foreach (var grup in tumDosyalar.GroupBy(p => p.Split('/').Length > 2 ? p.Split('/')[1] : "(kok)"))
            if (!grup.Any(kullanilan.ContainsKey)) sb.AppendLine(grup.Key + "  " + (grup.Sum(Boyut) / 1048576f).ToString("F1") + " MB");
        File.WriteAllText(Path.Combine(cikti, "denetim.txt"), sb.ToString(), Encoding.UTF8);

        // 7) Sahne istatistikleri
        var sc = new StringBuilder();
        foreach (string yol in Sahneler)
        {
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            sc.AppendLine("==== " + yol);
            var renderers = Object.FindObjectsOfType<Renderer>(true);
            int smr = renderers.Count(r => r is SkinnedMeshRenderer), mr = renderers.Count(r => r is MeshRenderer);
            int bstat = renderers.Count(r => GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.BatchingStatic));
            int golge = renderers.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
            var matSet = new HashSet<Material>(renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null));
            int inst = matSet.Count(m => m.enableInstancing);
            sc.AppendLine($"Renderer {renderers.Length} (MeshRenderer {mr}, Skinned {smr}); BatchingStatic {bstat}; golge dusuren {golge}; benzersiz malzeme {matSet.Count} (instancing {inst}); SRP-batcher uyumsuz kabaca: {matSet.Count(m => m.shader != null && m.shader.name == "Standard")} Standard");
            var isiklar = Object.FindObjectsOfType<Light>(true);
            sc.AppendLine($"Isik {isiklar.Length}: yonlu {isiklar.Count(l => l.type == LightType.Directional)}, nokta {isiklar.Count(l => l.type == LightType.Point)}, spot {isiklar.Count(l => l.type == LightType.Spot)}; golgeli {isiklar.Count(l => l.shadows != LightShadows.None)}; mod Realtime {isiklar.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime)} Baked {isiklar.Count(l => l.lightmapBakeType == LightmapBakeType.Baked)} Mixed {isiklar.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed)}");
            foreach (var l in isiklar.Where(l => l.type != LightType.Directional).OrderByDescending(l => l.range).Take(6)) sc.AppendLine($"   {l.name} {l.type} aralik {l.range:F0} sinir yogunluk {l.intensity:F1} golge {l.shadows} aktif {l.gameObject.activeInHierarchy}");
            var ps = Object.FindObjectsOfType<ParticleSystem>(true);
            sc.AppendLine($"ParticleSystem {ps.Length}, hepsi loop+playOnAwake: {ps.Count(p => p.main.loop && p.main.playOnAwake)}, max parcacik toplami {ps.Sum(p => p.main.maxParticles)}");
            var ses = Object.FindObjectsOfType<AudioSource>(true);
            sc.AppendLine($"AudioSource {ses.Length}; loop {ses.Count(a => a.loop)}; playOnAwake {ses.Count(a => a.playOnAwake)}");
            sc.AppendLine($"Reflection probe {Object.FindObjectsOfType<ReflectionProbe>(true).Length}; Collider {Object.FindObjectsOfType<Collider>(true).Length} (MeshCollider {Object.FindObjectsOfType<MeshCollider>(true).Length}, cekirdek disi tetikleyici {Object.FindObjectsOfType<Collider>(true).Count(c => c.isTrigger)}); Rigidbody {Object.FindObjectsOfType<Rigidbody>(true).Length}");
            sc.AppendLine($"Canvas {Object.FindObjectsOfType<Canvas>(true).Length}, UI Graphic {Object.FindObjectsOfType<UnityEngine.UI.Graphic>(true).Length}, raycastTarget acik {Object.FindObjectsOfType<UnityEngine.UI.Graphic>(true).Count(g => g.raycastTarget)}");
            sc.AppendLine($"MonoBehaviour {Object.FindObjectsOfType<MonoBehaviour>(true).Length}; Animator {Object.FindObjectsOfType<Animator>(true).Length}; NavMeshAgent {Object.FindObjectsOfType<UnityEngine.AI.NavMeshAgent>(true).Length}");
            var camera = Camera.main;
            if (camera != null) sc.AppendLine($"Ana kamera: far {camera.farClipPlane}, near {camera.nearClipPlane}, occlusion {camera.useOcclusionCulling}, HDR {camera.allowHDR}, MSAA {camera.allowMSAA}");
            var hacimler = Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true);
            sc.AppendLine("Volume " + hacimler.Length + ": " + string.Join(", ", hacimler.Select(v => v.name + (v.sharedProfile != null ? "(" + string.Join("/", v.sharedProfile.components.Select(c => c.GetType().Name)) + ")" : ""))));
            var yaz = new HashSet<string>();
            foreach (var g in Object.FindObjectsOfType<MonoBehaviour>(true)) if (g != null) yaz.Add(g.GetType().Name);
            sc.AppendLine("Bilesen turleri: " + string.Join(", ", yaz.OrderBy(x => x)));
            sc.AppendLine($"Fizik: fixedDeltaTime {Time.fixedDeltaTime}, kalite {QualitySettings.GetQualityLevel()} {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        }
        File.WriteAllText(Path.Combine(cikti, "sahne.txt"), sc.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static long Boyut(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
}

