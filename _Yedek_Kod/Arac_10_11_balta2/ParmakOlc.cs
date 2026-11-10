using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// kopyada tani: balta prefabinda parmak kemikleri kavrama cercevesinde nerede (y sap, z bogum yonu), metre
public static class ParmakOlc
{
    public static void Run()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Balta.prefab");
        var go = (GameObject)Object.Instantiate(p);
        var kb = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "KaraBalta");
        var sb = new StringBuilder();
        sb.AppendLine($"KaraBalta lossy {kb.lossyScale:F4}");
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            if (!(t.name.StartsWith("thumb") || t.name.StartsWith("index") || t.name.StartsWith("middle") || t.name.StartsWith("ring") || t.name.StartsWith("pinky") || t.name.StartsWith("hand"))) continue;
            if (!t.name.Contains("_r")) continue;
            Vector3 v = kb.InverseTransformPoint(t.position);
            float yaricap = new Vector2(v.x, v.z).magnitude;
            sb.AppendLine($"{t.name,-16} {v.x,8:F4} {v.y,8:F4} {v.z,8:F4}   eksenden {yaricap:F4}");
        }
        File.WriteAllText("X:/parmak_olc.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
