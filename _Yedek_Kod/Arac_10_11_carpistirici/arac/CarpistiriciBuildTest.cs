using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): ev / araba kopyalarini ayri sahneye alip Win64 build eder (okunamaz mesh collider build'de calisiyor mu)
// -cbOut <klasor> [-cbSadeceSahne 1]
public static class CarpistiriciBuildTest
{
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Kur()
    {
        string cikti = Arg("-cbOut") ?? "X:/carpistirici/build";
        Directory.CreateDirectory(cikti);
        try
        {
            var sehir = EditorSceneManager.OpenScene(SehirCarpistirici.SehirSahnesi, OpenSceneMode.Single);
            var hedefler = SehirCarpistirici.Hedefler(sehir);
            string[] secim = { "House_1", "House_3", "Car_4", "Bus_2", "Taxi (1)", "covered_car" };
            var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var klonlar = new List<Transform>();
            float x = 0f;
            foreach (var ad in secim)
            {
                var h = hedefler.FirstOrDefault(t => t.kok.name == ad);
                if (h == null) continue;
                var k = Object.Instantiate(h.kok);
                k.name = ad;
                SceneManager.MoveGameObjectToScene(k, test);
                k.transform.position = new Vector3(x, h.kok.transform.position.y, 0f);
                x += 80f;
                klonlar.Add(k.transform);
            }
            var tgo = new GameObject("CarpBuildTest");
            SceneManager.MoveGameObjectToScene(tgo, test);
            tgo.AddComponent<CarpBuildTest>().hedefler = klonlar.ToArray();
            EditorSceneManager.CloseScene(sehir, true);
            const string yol = "Assets/_CarpTest/CarpTest.unity";
            EditorSceneManager.SaveScene(test, yol);
            if (Arg("-cbSadeceSahne") == "1") { EditorApplication.Exit(0); return; }
            var rapor = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { yol }, locationPathName = cikti + "/CarpTest.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            File.WriteAllText(Path.Combine(cikti, "build.txt"), $"{rapor.summary.result} boyut {rapor.summary.totalSize} hata {rapor.summary.totalErrors} sure {rapor.summary.totalTime}");
            EditorApplication.Exit(rapor.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    // aynı sahneyi editör oyun modunda çalıştırır (sonuç dosyası -sonuc ile verilir)
    public static void EditordeCalistir()
    {
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/_CarpTest/CarpTest.unity", OpenSceneMode.Single);
        int kare = 0;
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            if (++kare >= 10) EditorApplication.Exit(0);
        };
        EditorApplication.isPlaying = true;
    }
}
