using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// oyun dengesi tek yerden: burayı değiştir, Oyun > Denge > Uygula
public static class DengeKurulum
{
    public const float Zorluk = 1.0f;

    const string ZombiKlasoru = "Assets/Prefab/Zombies/";
    const string TabloYolu = "Assets/Data/Denge_Tablosu.txt";
    static readonly string[] Sahneler = { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" };
    static readonly float[] SahneDogumCarpani = { 1f, 1f };

    class Zombi { public string prefab, ad; public float can, hasar, bomba; public float enErken; public Zombi(string p, string a, float c, float h, float b = 0f, float e = 0f) { prefab = p; ad = a; can = c; hasar = h; bomba = b; enErken = e; } }
    static readonly Zombi[] Zombiler =
    {
        new Zombi("Girlscout T Masuyama",   "Izci kiz (ciglik + kosu)", 80,   0.06f),
        new Zombi("Zombiegirl W Kurniawan", "Kadin (hizli yurur)",      100,  0.08f),
        new Zombi("copzombie_l_actisdato",  "Polis",                    120,  0.08f),
        new Zombi("Warzombie F Pedroso",    "Asker (dayanikli)",        160,  0.10f),
        new Zombi("Parasite L Starkie",     "Parazit (kosucu)",         300,  0.12f, 0f, 0.2f),
        // dev tek bombada ölmesin: 5. dalgada 1950 can, iki bomba + biraz ateş; savunmaya ulaşırsa %15 (%25'te 4-5. dalga duvardı)
        new Zombi("Pumpkinhulk L Shaw",     "Balkabagi dev",            1500, 0.15f, 800f, 0.4f),
    };
    const string BossAdi = "CELLAT";
    static readonly Zombi Boss = new Zombi("enes_baba", "CELLAT (boss, 1.6 sn'de bir yumruk)", 3000, 0.05f, 1000f);

    class Silah { public string ad; public float guc; public int sarjor, baslangic, kutu, azami; public Silah(string a, float g, int s, int b, int k, int z) { ad = a; guc = g; sarjor = s; baslangic = b; kutu = k; azami = z; } }
    static readonly Silah[] Silahlar =
    {
        new Silah("Keles",   20f,  30, 150, 60, 300),
        new Silah("Pompali", 25f,  6,  18,  6,  36),
        new Silah("Magnum",  60f,  6,  18,  15, 48),
        new Silah("Sniper",  160f, 5,  10,  5,  25),
    };
    const int BaslangicSaglikKiti = 1, BaslangicBomba = 3, AzamiSaglikKiti = 3, AzamiBomba = 5;
    const float GeceCan = 1.15f, GeceHiz = 1.10f;

    class Asama
    {
        public int[] adet;
        public float aralik;
        public int grup, sinir;
        public float can, hiz, hasar;
        public float mermiAralik, kutuCarpani; public int saglikAralik; public float iyilesme; public int bombaAralik;
        public bool boss; public float bossOran = 1f; public string ad, duyuru;
    }
    // dalgalar: adı, zombi sayıları, kit oranı, kutu aralıkları
    static readonly Asama[] Asamalar =
    {
        new Asama { ad = "İLK TEMAS", adet = new[] { 6, 0, 4, 2, 0, 0 }, aralik = 5.0f, grup = 1, sinir = 10, can = 1.00f, hiz = 1.00f, hasar = 1.00f,
                    mermiAralik = 12f, kutuCarpani = 1.00f, saglikAralik = 22, iyilesme = 0.15f, bombaAralik = 24,
                    duyuru = "Sürü yaklaşıyor - savunma hattını tut" },
        new Asama { ad = "KARANTİNA İHLALİ", adet = new[] { 5, 5, 5, 3, 0, 0 }, aralik = 4.4f, grup = 1, sinir = 12, can = 1.08f, hiz = 1.03f, hasar = 1.08f,
                    mermiAralik = 11f, kutuCarpani = 1.15f, saglikAralik = 22, iyilesme = 0.15f, bombaAralik = 22,
                    duyuru = "Daha kalabalıklar ve daha hızlılar" },
        new Asama { ad = "PARAZİT SALGINI", adet = new[] { 5, 6, 5, 4, 2, 0 }, aralik = 6.0f, grup = 2, sinir = 14, can = 1.15f, hiz = 1.06f, hasar = 1.15f,
                    mermiAralik = 10f, kutuCarpani = 1.30f, saglikAralik = 20, iyilesme = 0.18f, bombaAralik = 20,
                    duyuru = "Yeni tehdit: Parazitler - çok hızlı koşarlar" },
        new Asama { ad = "KIZIL ALARM", adet = new[] { 5, 6, 6, 5, 4, 2 }, aralik = 4.8f, grup = 2, sinir = 16, can = 1.22f, hiz = 1.09f, hasar = 1.22f,
                    mermiAralik = 9f, kutuCarpani = 1.45f, saglikAralik = 18, iyilesme = 0.18f, bombaAralik = 16,
                    duyuru = "Yeni tehdit: Balkabağı dev - el bombası kullan" },
        // son dalgada boss da var: iki dev yeter
        new Asama { ad = "SON SAVUNMA", adet = new[] { 4, 6, 6, 6, 4, 2 }, aralik = 4.2f, grup = 2, sinir = 18, can = 1.30f, hiz = 1.12f, hasar = 1.30f,
                    mermiAralik = 8f, kutuCarpani = 1.60f, saglikAralik = 14, iyilesme = 0.20f, bombaAralik = 12,
                    boss = true, bossOran = 1f, duyuru = "SON DALGA: " + BossAdi + " geliyor!" },
    };
    // dalga geçişinde can artışı
    const float AsamaIyilesmeNormal = 0.10f, AsamaIyilesmeDusukCan = 0.20f, DusukCanEsigi = 0.5f;

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Denge] " + s); }
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    [MenuItem("Oyun/Denge/Uygula (asamalar + zombiler + silahlar + sahneler)")]
    public static void UygulaMenu()
    {
        if (!EditorUtility.DisplayDialog("Denge",
            "Stage_1..5, zombi ve silah prefablari, SampleScene ve KarantinaSokagi sahneleri (silah degerleri, GameManager) " +
            "DengeKurulum.cs tablolarindan yeniden yazilacak. Acik sahnedeki kaydedilmemis degisiklikler kaybolur.\n" +
            "Yedek: _Yedek_Kod/once_denge", "Uygula", "Vazgec")) return;
        Uygula();
        EditorUtility.DisplayDialog("Denge", "Uygulandi. Ozet: " + TabloYolu, "Tamam");
    }

    [MenuItem("Oyun/Denge/Sadece tabloyu yaz (Denge_Tablosu.txt)")]
    public static void TabloMenu()
    {
        TabloyuYaz();
        AssetDatabase.Refresh();
    }

    public static void UygulaBatch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dengeOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "DengeRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            Uygula();
            File.WriteAllText(Path.Combine(cikti, "denge_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    public static void Uygula()
    {
        log.Clear();
        ZombiPrefablari();
        Asamalari();
        SilahPrefablari();
        Sahneleri();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static GameObject Prefab(string ad)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiKlasoru + ad + ".prefab");
        if (p == null) throw new Exception("Zombi prefabi yok: " + ad);
        return p;
    }

    static void ZombiPrefablari()
    {
        foreach (Zombi z in Zombiler.Concat(new[] { Boss }))
        {
            var p = Prefab(z.prefab);
            var d = p.GetComponent<Dusman>();
            if (d == null) throw new Exception("Dusman bileseni yok: " + z.prefab);
            var so = new SerializedObject(d);
            so.FindProperty("heal").floatValue = z.can;
            so.FindProperty("dusmanPower").floatValue = z.hasar;
            so.FindProperty("bombaHasari").floatValue = z.bomba;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (z == Boss)
            {
                var boss = p.GetComponent<BossZombi>();
                if (boss != null)
                {
                    var bso = new SerializedObject(boss);
                    bso.FindProperty("bossAdi").stringValue = BossAdi;
                    bso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            EditorUtility.SetDirty(p);
            L($"zombi {z.prefab}: can {z.can} hasar {z.hasar} bomba {z.bomba}");
        }
    }

    static void Asamalari()
    {
        for (int i = 0; i < Asamalar.Length; i++)
        {
            string yol = "Assets/Data/Stage_" + (i + 1) + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<StageData>(yol);
            if (s == null) throw new Exception("Asama yok: " + yol);
            Asama a = Asamalar[i];

            var turler = new List<StageData.TurSayisi>();
            var liste = new List<GameObject>();
            for (int k = 0; k < Zombiler.Length; k++)
            {
                if (a.adet[k] <= 0) continue;
                var p = Prefab(Zombiler[k].prefab);
                turler.Add(new StageData.TurSayisi { prefab = p, adet = a.adet[k], enErkenOran = Zombiler[k].enErken });
                liste.Add(p);
            }
            s.turler = turler.ToArray();
            s.enemyPrefabs = liste.ToArray();
            s.totalEnemyCount = a.adet.Sum();
            s.spawnInterval = a.aralik;
            s.enemiesPerSpawn = a.grup;
            s.azamiCanli = a.sinir;
            s.canCarpani = Yuvarla(a.can * Zorluk);
            s.hizCarpani = a.hiz;
            s.hasarCarpani = Yuvarla(a.hasar * Zorluk);
            s.bossPrefab = a.boss ? Prefab(Boss.prefab) : null;
            s.bossSpawnOrani = a.bossOran;
            s.bossCanCarpani = 1f;
            s.bossHasarCarpani = 1f;
            s.asamaAdi = a.ad;
            s.duyuru = a.duyuru;
            s.healBoxInterval = a.saglikAralik;
            s.ammoBoxInterval = a.mermiAralik;
            s.granateBoxInterval = a.bombaAralik;
            s.kutuMermi = Silahlar.Select(w => Mathf.Max(1, Mathf.RoundToInt(w.kutu * a.kutuCarpani))).ToArray();
            s.saglikKitiOrani = a.iyilesme;
            EditorUtility.SetDirty(s);
            L($"asama {i + 1}: {s.totalEnemyCount} zombi [{string.Join(",", a.adet)}] aralik {a.aralik} grup {a.grup} sinir {a.sinir} " +
              $"can x{s.canCarpani} hiz x{a.hiz} hasar x{s.hasarCarpani} kutu [{string.Join(",", s.kutuMermi)}] boss {a.boss}");
        }
    }

    static float Yuvarla(float f) => Mathf.Round(f * 100f) / 100f;

    static void SilahPrefablari()
    {
        var rehber = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Weapons" });
        foreach (string guid in rehber)
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            var silah = p != null ? p.GetComponent<SilahTemel>() : null;
            if (silah == null) continue;
            int i = SilahIndeksi(silah);
            if (i < 0) continue;
            SilahYaz(silah, Silahlar[i]);
            EditorUtility.SetDirty(p);
            L($"silah prefabi {yol}: {Silahlar[i].ad} guc {Silahlar[i].guc} sarjor {Silahlar[i].sarjor}");
        }
    }

    static int SilahIndeksi(SilahTemel s)
    {
        if (s is Ak47) return 0;
        if (s is Pompalı) return 1;
        if (s is Magnum) return 2;
        if (s is Sniper) return 3;
        return -1;
    }

    static void SilahYaz(SilahTemel s, Silah d)
    {
        var so = new SerializedObject(s);
        so.FindProperty("power").floatValue = d.guc;
        so.FindProperty("sarjorMermi").intValue = d.sarjor;
        if (s is Pompalı) so.FindProperty("pelletCount").intValue = 6;
        if (s is Ak47)
        {
            so.FindProperty("maxSpread").floatValue = 3f;
            so.FindProperty("spreadPerShot").floatValue = 0.45f;
            so.FindProperty("spreadRecoverySpeed").floatValue = 4f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Sahneleri()
    {
        string acik = SceneManager_AktifYol();
        for (int si = 0; si < Sahneler.Length; si++)
        {
            string yol = Sahneler[si];
            if (!File.Exists(yol)) { L("sahne yok, atlandi: " + yol); continue; }
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>(true);
            if (gm == null) { L("GameManager yok: " + yol); continue; }

            var so = new SerializedObject(gm);
            so.FindProperty("geceCanCarpani").floatValue = GeceCan;
            so.FindProperty("geceHizCarpani").floatValue = GeceHiz;
            so.FindProperty("dogumAralikCarpani").floatValue = SahneDogumCarpani[si];
            DiziYaz(so.FindProperty("baslangicMermi"), Silahlar.Select(w => w.baslangic).ToArray());
            DiziYaz(so.FindProperty("azamiMermi"), Silahlar.Select(w => w.azami).ToArray());
            so.FindProperty("baslangicSaglikKiti").intValue = BaslangicSaglikKiti;
            so.FindProperty("baslangicBomba").intValue = BaslangicBomba;
            so.FindProperty("azamiSaglikKiti").intValue = AzamiSaglikKiti;
            so.FindProperty("azamiBomba").intValue = AzamiBomba;
            so.FindProperty("asamaIyilesmeNormal").floatValue = AsamaIyilesmeNormal;
            so.FindProperty("asamaIyilesmeDusukCan").floatValue = AsamaIyilesmeDusukCan;
            so.FindProperty("dusukCanEsigi").floatValue = DusukCanEsigi;
            so.ApplyModifiedPropertiesWithoutUndo();

            int yazilan = 0;
            for (int i = 0; i < gm.Weapons.Length && i < Silahlar.Length; i++)
            {
                var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
                if (s == null) continue;
                int k = SilahIndeksi(s);
                if (k < 0) k = i;
                SilahYaz(s, Silahlar[k]);
                yazilan++;
            }
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            L($"sahne {yol}: {yazilan} silah, gece can x{GeceCan} hiz x{GeceHiz}, dogum araligi x{SahneDogumCarpani[si]}");
        }
        if (!string.IsNullOrEmpty(acik) && acik != Sahneler.Last() && File.Exists(acik)) EditorSceneManager.OpenScene(acik, OpenSceneMode.Single);
    }

    static string SceneManager_AktifYol()
    {
        var s = EditorSceneManager.GetActiveScene();
        return s.IsValid() ? s.path : null;
    }

    static void DiziYaz(SerializedProperty p, int[] degerler)
    {
        p.arraySize = degerler.Length;
        for (int i = 0; i < degerler.Length; i++) p.GetArrayElementAtIndex(i).intValue = degerler[i];
    }

    static void TabloyuYaz()
    {
        var sb = new StringBuilder();
        sb.AppendLine("PROTECT THE ZONE - DENGE TABLOSU (DengeKurulum.cs ile uretildi, " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") + ")");
        sb.AppendLine("Zorluk sabiti: " + Zorluk.ToString(C) + "  (zombi can ve hasar carpanlariyla carpilir)");
        sb.AppendLine();
        sb.AppendLine("SILAHLAR (dalgadan bagimsiz)");
        sb.AppendLine("  silah     hasar   sarjor  baslangic  kutu  azami yedek   not");
        string[] notlar = { "10 atis/sn, kafa x2", "6 sacma x 25 = 150 (yakinda)", "2 atis / kafadan 1", "siradan zombi tek atis" };
        for (int i = 0; i < Silahlar.Length; i++)
        {
            var w = Silahlar[i];
            sb.AppendLine($"  {w.ad,-9} {w.guc,5}   {w.sarjor,4}   {w.baslangic,6}     {w.kutu,4}   {w.azami,5}         {notlar[i]}");
        }
        sb.AppendLine($"  Bomba: baslangic {BaslangicBomba}, elde en fazla {AzamiBomba}; 5 m icindeki normal zombileri oldurur, balkabagi deve {Zombiler[5].bomba}, bossa {Boss.bomba} hasar verir.");
        sb.AppendLine($"  Saglik kiti: baslangic {BaslangicSaglikKiti}, elde en fazla {AzamiSaglikKiti}; iyilestirme orani dalgaya gore (%{Asamalar[0].iyilesme * 100f:0} -> %{Asamalar[Asamalar.Length - 1].iyilesme * 100f:0}).");
        sb.AppendLine($"  Dalga gecisi: savunma cubugu TAM dolmaz; cubuk %{DusukCanEsigi * 100f:0}'in altindaysa +%{AsamaIyilesmeDusukCan * 100f:0}, degilse +%{AsamaIyilesmeNormal * 100f:0} eklenir (ilk dalgada ve kaybedince tekrar oynarken dolu baslar).");
        sb.AppendLine($"  Gece dogan zombi: can x{GeceCan.ToString(C)}, hiz x{GeceHiz.ToString(C)} (boss haric).");
        sb.AppendLine();
        sb.AppendLine("ZOMBILER (prefab taban degerleri; dalgada can x canCarpani, hasar x hasarCarpani)");
        sb.AppendLine("  zombi                         can   savunma hasari   keles mermisi (govde/kafa)   en erken");
        foreach (var z in Zombiler.Concat(new[] { Boss }))
            sb.AppendLine($"  {z.ad,-28} {z.can,5}      %{z.hasar * 100f,4:0}           {Mathf.CeilToInt(z.can / 20f),3} / {Mathf.CeilToInt(z.can / 40f),-3}              {(z.enErken > 0 ? "dalganin %" + (z.enErken * 100f).ToString("0") + "'inden sonra" : "-")}");
        sb.AppendLine();
        sb.AppendLine("DALGALAR");
        for (int i = 0; i < Asamalar.Length; i++)
        {
            var a = Asamalar[i];
            float can = Yuvarla(a.can * Zorluk), hasar = Yuvarla(a.hasar * Zorluk);
            int toplam = a.adet.Sum();
            sb.AppendLine($"  DALGA {i + 1} - {a.ad}: {toplam} zombi{(a.boss ? " + BOSS " + BossAdi + " (son zombiyle birlikte)" : "")}; her {a.aralik.ToString(C)} sn {a.grup} zombi, ayni anda en fazla {a.sinir}; " +
                          $"can x{can.ToString(C)} hiz x{a.hiz.ToString(C)} hasar x{hasar.ToString(C)}");
            float toplamCan = 0f, toplamHasar = 0f;
            for (int k = 0; k < Zombiler.Length; k++)
            {
                if (a.adet[k] <= 0) continue;
                var z = Zombiler[k];
                float c = z.can * can, h = z.hasar * hasar;
                toplamCan += a.adet[k] * c; toplamHasar += a.adet[k] * h;
                sb.AppendLine($"      {a.adet[k],2} x {z.ad,-28} can {c,6:0}  hasar %{h * 100f,4:0.0}  (keles {Mathf.CeilToInt(c / 20f)} mermi)");
            }
            if (a.boss) { sb.AppendLine($"       1 x {Boss.ad,-28} can {Boss.can,6:0}  hasar %{Boss.hasar * 100f,4:0.0} / yumruk (1.6 sn)  bomba {Boss.bomba}"); toplamCan += Boss.can; }
            sb.AppendLine($"      toplam can {toplamCan:0} (~{toplamCan / 20f:0} keles mermisi isabet); hepsi gecerse savunma %{toplamHasar * 100f:0} dusurur -> " +
                          $"{Mathf.CeilToInt(1f / Mathf.Max(0.001f, toplamHasar / toplam))} siradan zombi gecerse kayip (kit yoksa)");
            sb.AppendLine($"      dogum suresi ~{Mathf.CeilToInt((float)toplam / a.grup) * a.aralik:0} sn; mermi kutusu {a.mermiAralik.ToString(C)} sn, miktar x{a.kutuCarpani.ToString(C)} " +
                          $"[{string.Join(", ", Silahlar.Select(w => w.ad + " " + Mathf.Max(1, Mathf.RoundToInt(w.kutu * a.kutuCarpani))))}]; " +
                          $"saglik kiti {a.saglikAralik} sn / %{a.iyilesme * 100f:0}; bomba kutusu {a.bombaAralik} sn");
        }
        sb.AppendLine();
        sb.AppendLine("HARITA: dogum araligi carpani Sehir (SampleScene) x" + SahneDogumCarpani[0].ToString(C) + ", Karantina Sokagi x" + SahneDogumCarpani[1].ToString(C) + " (GameManager.dogumAralikCarpani).");
        sb.AppendLine("Oyun kaybedilince ayni dalga, kaynaklar bastan (baslangic degerleri) ile tekrar oynanir.");
        File.WriteAllText(TabloYolu, sb.ToString(), new UTF8Encoding(false));
        L("tablo yazildi: " + TabloYolu);
    }
}
