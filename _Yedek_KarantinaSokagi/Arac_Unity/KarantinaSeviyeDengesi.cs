using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Assets/Data/Stage_1..5 asamalarina zorluk egrisini yazar.
// Asamalar ilerledikce: daha cok zombi, daha sik dogum, ayni anda daha cok zombi, can/hiz/hasar carpani artar,
// guclu turler (Parazit, Balkabagi dev) sirayla eklenir ve listede tekrarlanarak sıklasir; 5. asamada boss.
public static class KarantinaSeviyeDengesi
{
    const string Z = "Assets/Prefab/Zombies/";

    class Asama
    {
        public int toplam, ayniAnda, grup; public float aralik, can, hiz, hasar, bossCan = 1f, bossHasar = 1f, mermiCarpani = 1f;
        public (string ad, int agirlik)[] turler; public string boss; public int saglik, bomba; public float mermi; public string duyuru;
    }

    // 29.10 egrisi: denge simulasyonuyla secildi (_Yedek_Kod/once_13_madde/OKU, Arac: denge_sim.py). Ortalama oyuncu ~%63,
    // zayif ~%44, iyi ~%72 kazaniyor; mermi son dalgaya kadar yetiyor. Eski egride (14 -> 52 zombi, can x1.55) 4-5. dalgada
    // gereken oldurme hizi ortalama oyuncunun 2 katiydi.
    static readonly Asama[] Egri =
    {
        new Asama { toplam = 12, aralik = 4.8f, grup = 1, ayniAnda = 7, can = 1.00f, hiz = 1.00f, hasar = 1.00f, mermiCarpani = 1.0f,
            turler = new[] { ("Girlscout T Masuyama", 3), ("copzombie_l_actisdato", 2), ("Warzombie F Pedroso", 1) },
            saglik = 18, mermi = 12f, bomba = 26, duyuru = "Sürü yaklaşıyor - savunma hattını tut" },
        new Asama { toplam = 18, aralik = 4.0f, grup = 1, ayniAnda = 9, can = 1.06f, hiz = 1.02f, hasar = 1.06f, mermiCarpani = 1.1f,
            turler = new[] { ("Girlscout T Masuyama", 2), ("copzombie_l_actisdato", 2), ("Warzombie F Pedroso", 2), ("Zombiegirl W Kurniawan", 2) },
            saglik = 20, mermi = 12f, bomba = 24, duyuru = "Daha kalabalıklar ve daha hızlılar" },
        new Asama { toplam = 24, aralik = 4.0f, grup = 2, ayniAnda = 12, can = 1.12f, hiz = 1.05f, hasar = 1.12f, mermiCarpani = 1.2f,
            turler = new[] { ("Girlscout T Masuyama", 2), ("copzombie_l_actisdato", 2), ("Warzombie F Pedroso", 2), ("Zombiegirl W Kurniawan", 2), ("Parasite L Starkie", 1) },
            saglik = 20, mermi = 11f, bomba = 22, duyuru = "Yeni tehdit: Parazitler - çok hızlı koşarlar" },
        new Asama { toplam = 30, aralik = 4.0f, grup = 2, ayniAnda = 14, can = 1.20f, hiz = 1.08f, hasar = 1.18f, mermiCarpani = 1.35f,
            turler = new[] { ("Girlscout T Masuyama", 2), ("copzombie_l_actisdato", 2), ("Warzombie F Pedroso", 2), ("Zombiegirl W Kurniawan", 2), ("Parasite L Starkie", 1), ("Pumpkinhulk L Shaw", 1) },
            saglik = 22, mermi = 10f, bomba = 18, duyuru = "Yeni tehdit: Balkabağı dev - el bombası kullan" },
        new Asama { toplam = 36, aralik = 3.8f, grup = 2, ayniAnda = 17, can = 1.28f, hiz = 1.10f, hasar = 1.25f, mermiCarpani = 1.5f,
            bossCan = 0.7f, bossHasar = 0.9f,
            turler = new[] { ("Girlscout T Masuyama", 2), ("copzombie_l_actisdato", 2), ("Warzombie F Pedroso", 2), ("Zombiegirl W Kurniawan", 2), ("Parasite L Starkie", 1), ("Pumpkinhulk L Shaw", 1) },
            boss = "enes_baba", saglik = 22, mermi = 9f, bomba = 15, duyuru = "SON DALGA: enes_baba geliyor!" },
    };

    public static void UygulaBatch()
    {
        try { Uygula(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogError(e); EditorApplication.Exit(2); }
    }

    public static void Uygula()
    {
        for (int i = 0; i < Egri.Length; i++)
        {
            string yol = "Assets/Data/Stage_" + (i + 1) + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<StageData>(yol);
            if (s == null) throw new Exception("Asama yok: " + yol);
            var a = Egri[i];
            s.totalEnemyCount = a.toplam; s.spawnInterval = a.aralik; s.enemiesPerSpawn = a.grup; s.azamiCanli = a.ayniAnda;
            s.canCarpani = a.can; s.hizCarpani = a.hiz; s.hasarCarpani = a.hasar;
            s.enemyPrefabs = a.turler.SelectMany(t => Enumerable.Repeat(Prefab(t.ad), t.agirlik)).ToArray();
            s.bossPrefab = a.boss != null ? Prefab(a.boss) : null;
            s.bossSpawnOrani = 0.5f; s.bossCanCarpani = a.bossCan; s.bossHasarCarpani = a.bossHasar;
            s.healBoxInterval = a.saglik; s.ammoBoxInterval = a.mermi; s.granateBoxInterval = a.bomba;
            s.mermiCarpani = a.mermiCarpani;
            s.duyuru = a.duyuru;
            EditorUtility.SetDirty(s);
        }
        AssetDatabase.SaveAssets();
    }

    static GameObject Prefab(string ad)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Z + ad + ".prefab");
        if (p == null) throw new Exception("Zombi prefabi yok: " + ad);
        return p;
    }

    // batchmode: egriyi uygula + sahneyi yeniden kur + Play modunda onizle
    public static void UygulaKurOynat()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try { Uygula(); }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); return; }
        KarantinaOyunOnizleme.KurVeOynat();
    }
}
