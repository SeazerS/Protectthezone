using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): iki sahnede GameManager.savunmaHasarCarpani + dogumAralikCarpani (DengeKurulum Sahne* ile ayni)
public static class SahneHasarYaz
{
    public static void Run()
    {
        var log = new System.Text.StringBuilder();
        foreach (var (yol, hasar, dogum) in new[] { ("Assets/Scenes/SampleScene.unity", 0.6f, 1.1f), ("Assets/Scenes/KarantinaSokagi.unity", 1f, 1f) })
        {
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>(true);
            var so = new SerializedObject(gm);
            so.FindProperty("savunmaHasarCarpani").floatValue = hasar;
            so.FindProperty("dogumAralikCarpani").floatValue = dogum;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            log.AppendLine($"{yol} hasar {hasar} dogum {dogum}");
        }
        File.WriteAllText("X:/denge/sahne_hasar.txt", log.ToString());
        EditorApplication.Exit(0);
    }
}
