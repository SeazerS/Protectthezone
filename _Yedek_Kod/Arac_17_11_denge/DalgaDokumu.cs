using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): iki sahnedeki GameManager.Stages dalga verisini (zombi turleri, carpanlar, boss, kutu / kit / bomba) metne dokar.
// -ddOut <klasor>  -> Karantina.txt, Sehir.txt. Unity batch: -executeMethod DalgaDokumu.Run
public static class DalgaDokumu
{
    public static void Run()
    {
        string cikti = Environment.GetCommandLineArgs().SkipWhile(x => x != "-ddOut").Skip(1).FirstOrDefault() ?? "E:/ptz_out/dalga";
        Directory.CreateDirectory(cikti);
        try
        {
            foreach (var (sahne, ad) in new[] { ("Assets/Scenes/KarantinaSokagi.unity", "Karantina"), ("Assets/Scenes/SampleScene.unity", "Sehir") })
            {
                EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
                var gm = UnityEngine.Object.FindObjectOfType<GameManager>(true);
                var sb = new StringBuilder();
                sb.AppendLine($"{ad}: dalga {gm.Stages.Length}, dogum carpani {gm.dogumAralikCarpani}, savunma hasar carpani {gm.savunmaHasarCarpani}");
                for (int i = 0; i < gm.Stages.Length; i++)
                {
                    var s = gm.Stages[i];
                    string turler = s.turler == null ? "-" : string.Join(" ", s.turler.Select(t => (t.prefab != null ? t.prefab.name.Split(' ')[0].Replace("copzombie_l_actisdato", "Polis") : "?") + "x" + t.adet + (t.enErkenOran > 0 ? "@" + t.enErkenOran : "")));
                    sb.AppendLine($"  {i + 1}. {s.asamaAdi,-15} zombi {s.ToplamZombi,3} [{turler}] aralik {s.spawnInterval} grup {s.enemiesPerSpawn} sinir {s.azamiCanli} " +
                                  $"can x{s.canCarpani} hiz x{s.hizCarpani} hasar x{s.hasarCarpani} | mermi {s.ammoBoxInterval}s kit {s.healBoxInterval}s %{s.saglikKitiOrani} bomba {s.granateBoxInterval}s kutu [{string.Join(",", s.kutuMermi)}] | " +
                                  $"boss {(s.bossPrefab != null ? "evet @" + s.bossSpawnOrani : "-")} karartma {s.karartma}");
                }
                File.WriteAllText(Path.Combine(cikti, ad + ".txt"), sb.ToString(), Encoding.UTF8);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }
}
