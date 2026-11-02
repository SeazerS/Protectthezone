using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): build sahneleri + prefablar + malzemeler butunluk taramasi
// kayip script, kirik referans, pembe / desteklenmeyen shader, bos mesh, bos animator, olu dugme baglantisi, eksik etiket
// -stOut <dosya>
public static class SahneTarama
{
    static readonly StringBuilder sb = new StringBuilder();
    static readonly Dictionary<string, int> sayac = new Dictionary<string, int>();

    static void B(string tur, string s)
    {
        sayac[tur] = sayac.TryGetValue(tur, out int n) ? n + 1 : 1;
        if (sayac[tur] <= 60) sb.AppendLine($"[{tur}] {s}");
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;

    public static void Run()
    {
        string cikti = "X:/sahne_tarama.txt";
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-stOut");
        if (i0 >= 0 && i0 + 1 < a.Length) cikti = a[i0 + 1];
        try
        {
            Etiketler();
            foreach (var s in EditorBuildSettings.scenes)
            {
                sb.AppendLine($"== SAHNE {s.path} (etkin {s.enabled}, var {File.Exists(s.path)})");
                if (!File.Exists(s.path)) { B("sahne-yok", s.path); continue; }
                var sahne = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
                foreach (var kok in sahne.GetRootGameObjects())
                    foreach (var t in kok.GetComponentsInChildren<Transform>(true))
                        Nesne(t.gameObject, sahne.name);
            }
            foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab", "Assets/Resources" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                GameObject kok = null;
                try { kok = PrefabUtility.LoadPrefabContents(p); }
                catch (Exception e) { B("prefab-acilmadi", p + " " + e.Message); continue; }
                foreach (var t in kok.GetComponentsInChildren<Transform>(true)) Nesne(t.gameObject, p);
                PrefabUtility.UnloadPrefabContents(kok);
            }
            foreach (string g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.Contains("/Particlecollection_Free") || p.Contains("/TextMesh Pro/")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;
                if (m.shader == null || m.shader.name == "Hidden/InternalErrorShader") B("pembe-malzeme", p);
                else if (!m.shader.isSupported) B("desteklenmeyen-shader", p + " " + m.shader.name);
                else if (ShaderUtil.ShaderHasError(m.shader)) B("shader-hatasi", p + " " + m.shader.name);
                else if (m.shader.name.StartsWith("Standard") || m.shader.name.StartsWith("Legacy Shaders"))
                    B("urp-disi-shader", p + " " + m.shader.name);
            }
        }
        catch (Exception e) { sb.AppendLine("TARAMA HATASI " + e); }
        sb.AppendLine("== OZET");
        foreach (var kv in sayac.OrderBy(k => k.Key)) sb.AppendLine($"{kv.Key}: {kv.Value}");
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }

    static void Etiketler()
    {
        var tanimli = new HashSet<string>(UnityEditorInternal.InternalEditorUtility.tags);
        foreach (string dosya in Directory.GetFiles("Assets/Script", "*.cs", SearchOption.AllDirectories))
        {
            string metin = File.ReadAllText(dosya);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(metin, "(CompareTag|FindWithTag|FindGameObjectsWithTag)\\(\"([^\"]+)\"\\)"))
                if (!tanimli.Contains(m.Groups[2].Value)) B("etiket-yok", dosya + " " + m.Groups[2].Value);
        }
    }

    static void Nesne(GameObject go, string yer)
    {
        int kayip = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (kayip > 0) B("kayip-script", $"{yer} :: {Yol(go.transform)} ({kayip})");

        foreach (var c in go.GetComponents<Component>())
        {
            if (c == null) continue;
            if (c is Transform) continue;
            var so = new SerializedObject(c);
            var it = so.GetIterator();
            bool ilk = true;
            while (it.Next(ilk))
            {
                ilk = false;
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                    B("kirik-referans", $"{yer} :: {Yol(go.transform)} [{c.GetType().Name}.{it.propertyPath}]");
            }

            if (c is Renderer r && !(c is ParticleSystemRenderer) && !(c is TrailRenderer) && !(c is LineRenderer))
            {
                if (r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => m == null)) B("bos-malzeme", $"{yer} :: {Yol(go.transform)} ({r.GetType().Name})");
                foreach (var m in r.sharedMaterials)
                    if (m != null && (m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported))
                        B("pembe-renderer", $"{yer} :: {Yol(go.transform)} {m.name}");
            }
            if (c is MeshFilter mf && mf.sharedMesh == null && go.GetComponent<MeshRenderer>() != null) B("bos-mesh", $"{yer} :: {Yol(go.transform)}");
            if (c is SkinnedMeshRenderer smr && smr.sharedMesh == null) B("bos-mesh", $"{yer} :: {Yol(go.transform)} (skinned)");
            if (c is Animator an && an.runtimeAnimatorController == null && an.enabled) B("bos-animator", $"{yer} :: {Yol(go.transform)}");
            if (c is AudioSource au && au.clip == null && au.playOnAwake && au.enabled) B("bos-ses-playOnAwake", $"{yer} :: {Yol(go.transform)}");
            if (c is MeshCollider mc && mc.sharedMesh == null && mc.enabled) B("bos-meshcollider", $"{yer} :: {Yol(go.transform)}");
            if (c is ParticleSystemRenderer pr && pr.enabled && pr.sharedMaterial == null && pr.renderMode != ParticleSystemRenderMode.None)
                B("parcacik-malzemesiz", $"{yer} :: {Yol(go.transform)}");
            if (c is ParticleSystemRenderer pr2 && pr2.sharedMaterial != null && (pr2.sharedMaterial.shader == null || pr2.sharedMaterial.shader.name == "Hidden/InternalErrorShader" || !pr2.sharedMaterial.shader.isSupported))
                B("pembe-parcacik", $"{yer} :: {Yol(go.transform)} {pr2.sharedMaterial.name}");

            // olu UI baglantisi (Button.onClick, Slider.onValueChanged, Toggle...)
            foreach (var f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!typeof(UnityEventBase).IsAssignableFrom(f.FieldType)) continue;
                var olay = f.GetValue(c) as UnityEventBase;
                if (olay == null) continue;
                for (int i = 0; i < olay.GetPersistentEventCount(); i++)
                {
                    var hedef = olay.GetPersistentTarget(i);
                    string metot = olay.GetPersistentMethodName(i);
                    if (hedef == null) { B("olu-olay-hedef", $"{yer} :: {Yol(go.transform)} [{c.GetType().Name}.{f.Name}] -> {metot}"); continue; }
                    if (string.IsNullOrEmpty(metot)) { B("olu-olay-metot", $"{yer} :: {Yol(go.transform)} [{c.GetType().Name}.{f.Name}] bos metot"); continue; }
                    bool var = hedef.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Any(m => m.Name == metot)
                               || hedef.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Any(p => "set_" + p.Name == metot);
                    if (!var) B("olu-olay-metot", $"{yer} :: {Yol(go.transform)} [{c.GetType().Name}.{f.Name}] -> {hedef.GetType().Name}.{metot} YOK");
                }
            }
        }
    }
}
