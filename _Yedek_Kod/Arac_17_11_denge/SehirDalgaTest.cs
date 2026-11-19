using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada, ses kapali): Sehir'in 5. ve 6. dalgasini GERCEK oyun koduyla oynatir. Zombileri dogar dogmaz oldurur (savunma hasar almaz),
// her dalgada kac zombi hangi turden dogdu, boss kac zombiden sonra geldi (bossSpawnOrani), dalga / oyun bitisi dogru mu olcer. -sdOut <klasor> [-sdSeviye 0..3]
public static class SehirDalgaTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(string ad) => gm.GetType().GetField(ad, O).GetValue(gm);
    static void S(string ad, object v) => gm.GetType().GetField(ad, O).SetValue(gm, v);

    static readonly HashSet<Dusman> goruldu = new HashSet<Dusman>();
    static readonly Dictionary<string, int> tur = new Dictionary<string, int>();
    static int dalga = -1, boslukKare;
    static bool bossGoruldu, bitti;
    static int bossOncesi, hedefDalga;

    public static void Run()
    {
        cikti = Arg("-sdOut") ?? "E:/ptz_out/sehirdalga";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = (Zorluk.Seviye)int.Parse(Arg("-sdSeviye") ?? "1");
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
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
            if (kare < 45) return;
            if (gm == null)
            {
                gm = GameManager.Instance;
                L($"seviye {Zorluk.Simdiki.ad}, dalga sayisi {gm.Stages.Length}");
                hedefDalga = 4;
                Yukle(hedefDalga);
                return;
            }
            if (GirisSahnesi.Oynuyor) { if (kare > 400) { L("giris bitmedi"); Bitir(); } return; }
            if (Time.timeScale > 0f && Time.timeScale < 6f && !BossGirisi.Oynuyor) Time.timeScale = 6f;

            // her yeni zombiyi kaydet, hemen oldur
            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null || goruldu.Contains(d)) continue;
                goruldu.Add(d);
                string ad = d.name.Replace("(Clone)", "").Trim().Split(' ')[0];
                bool boss = d.GetComponent<BossZombi>() != null;
                if (boss)
                {
                    bossGoruldu = true;
                    int dogan = Convert.ToInt32(F("dalgadaSpawnlanan")), toplam = Convert.ToInt32(F("dalgaToplam"));
                    int simdikiDalga = Convert.ToInt32(F("currentStageIndex"));
                    L($"BOSS geldi: dalgada o ana dek {dogan} zombi dogmustu, dalga toplami {toplam} (oran {(float)dogan / toplam:F2}; beklenen en az {gm.Stages[simdikiDalga].bossSpawnOrani}), kalan {F("remainingEnemy")}");
                    bossOncesi = dogan;
                    continue;
                }
                tur[ad] = tur.TryGetValue(ad, out int c) ? c + 1 : 1;
            }
            // boss disindakileri oldur (savunma dokunulmaz kalsin)
            foreach (var d in Dusman.Hepsi.ToArray())
                if (d != null && d.GetComponent<BossZombi>() == null && d.heal > 0f) d.Death(true);

            // boss geldiyse biraz sonra onu da oldur
            if (bossGoruldu && !bitti)
            {
                boslukKare++;
                if (boslukKare > 90)
                {
                    foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) d.Death(true);
                    boslukKare = -100000;
                }
            }
            int simdiki = Convert.ToInt32(F("currentStageIndex"));
            if (simdiki != dalga)
            {
                if (dalga >= 0) Ozet(dalga);
                dalga = simdiki;
                L($"--- dalga {dalga + 1} basladi ({gm.Stages[dalga].asamaAdi}), toplam {gm.Stages[dalga].ToplamZombi}, boss {(gm.Stages[dalga].bossPrefab != null)}");
            }
            if ((bool)F("oyunBittiMi")) { Ozet(dalga); L("OYUN BITTI (zafer bekleniyor): " + (Convert.ToBoolean(F("oyunBittiMi")))); Bitir(); }
            if (kare > 20000) { L("ZAMAN ASIMI"); Ozet(dalga); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Yukle(int i)
    {
        gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { i, 0.5f, false });
        S("currentStageIndex", i);
        dalga = i;
        tur.Clear();
        L($"--- dalga {i + 1} yuklendi ({gm.Stages[i].asamaAdi}), toplam {gm.Stages[i].ToplamZombi}");
    }

    static void Ozet(int d)
    {
        L($"dalga {d + 1} dogan turler: " + string.Join(" ", tur.OrderBy(k => k.Key).Select(k => k.Key + "x" + k.Value)) + $" (toplam {tur.Values.Sum()})");
        tur.Clear();
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
