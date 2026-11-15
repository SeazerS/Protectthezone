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

// oyun dengesi tek yerden: burayı değiştir, Oyun > Denge > Uygula. Buradaki sayılar ORTA; kolay / zor çarpanları Script/Zorluk.cs
public static class DengeKurulum
{
    public const float ZorlukSabiti = 1.0f;

    const string ZombiKlasoru = "Assets/Prefab/Zombies/";
    const string TabloYolu = "Assets/Data/Denge_Tablosu.txt";
    static readonly string[] Sahneler = { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" };
    // Şehir: zombi üç yönden (batı, kuzey, doğu) tek kapıya geliyor, Karantina'da tek yönden. 13.11 gece jeneratörler 11 m'ye yaklaştı;
    // bu çarpanlarla bot iki haritada aynı dalgaya ulaşıyor (ORTA usta Şehir 4 / Karantina 3-5, ZOR usta 3 / 2-3), değiştirilmedi
    static readonly float[] SahneDogumCarpani = { 1.1f, 1f };
    static readonly float[] SahneHasarCarpani = { 0.6f, 1f };

    class Zombi { public string prefab, ad; public float can, hasar, bomba; public float enErken; public Zombi(string p, string a, float c, float h, float b = 0f, float e = 0f) { prefab = p; ad = a; can = c; hasar = h; bomba = b; enErken = e; } }
    // hasar: savunmaya HER VURUŞTA (04.11 akşam: zombi savunmaya varınca ölmüyor, öldürülene kadar ~1.8 sn'de bir vuruyor; dalga çarpanı ~0.5)
    static readonly Zombi[] Zombiler =
    {
        new Zombi("Girlscout T Masuyama",   "Izci kiz (ciglik + kosu)", 80,   0.06f),
        new Zombi("Zombiegirl W Kurniawan", "Kadin (hizli yurur)",      100,  0.08f),
        new Zombi("copzombie_l_actisdato",  "Polis",                    120,  0.08f),
        new Zombi("Warzombie F Pedroso",    "Asker (dayanikli, bombaci)", 160,  0.10f),
        new Zombi("Parasite L Starkie",     "Parazit (kosucu)",         300,  0.12f, 0f, 0.2f),
        // dev tek bombada ölmesin: 5. dalgada 1980 can, iki bomba + ateş; savunmaya ulaşırsa %15 (%25'te 4-5. dalga duvardı)
        new Zombi("Pumpkinhulk L Shaw",     "Balkabagi dev",            1500, 0.15f, 700f, 0.4f),
    };
    const string BossAdi = "CELLAT";
    // boss üç bombayla ölüyordu: can 3000 -> 6000, bomba 1000 -> 450; yarıda öfkelenir (hızlı + sert), çeyrekte azar, sürü çağırır (BossZombi)
    static readonly Zombi Boss = new Zombi("enes_baba", "CELLAT (boss, 1.6 sn'de bir yumruk)", 6000, 0.05f, 450f);

    class Silah { public string ad; public float guc; public int sarjor, baslangic, kutu, azami; public Silah(string a, float g, int s, int b, int k, int z) { ad = a; guc = g; sarjor = s; baslangic = b; kutu = k; azami = z; } }
    static readonly Silah[] Silahlar =
    {
        new Silah("Keles",   20f,  30, 150, 60, 300),
        new Silah("Pompali", 25f,  6,  18,  6,  36),
        new Silah("Magnum",  60f,  6,  18,  15, 48),
        new Silah("Sniper",  160f, 5,  10,  5,  25),
    };
    const int BaslangicSaglikKiti = 1, BaslangicBomba = 2, AzamiSaglikKiti = 3, AzamiBomba = 5;
    const float GeceCan = 1.15f, GeceHiz = 1.10f;

    // balta (5. silah, mermisiz): darbe hasarları Script/Silahlar/Balta.cs'te (sol tık 34, sağ tık 110, kafa x1.6 / x2); buradaki çarpan hepsine,
    // iri çarpanı bombayla ölen dev + bossa; zorluk çarpanı Script/Zorluk.cs. 11.11 sim: balta ateşli silahlardan zayıf, geç dalgayı tek başına taşımıyor
    const string BaltaYolu = "Assets/Resources/Balta.prefab";
    const float BaltaHasarCarpani = 1.0f, BaltaIriCarpani = 0.6f;
    // balta canı: her isabette azalır, 0'da kırılır (seçilemez), her mermi kutusu %30 onarır
    const float BaltaCan = 100f, BaltaHafifAsinma = 2f, BaltaAgirAsinma = 4f, BaltaEkHedefAsinma = 1f, BaltaDuvarAsinma = 3f, BaltaEsyaAsinma = 1f, BaltaKutuOnarimi = 0.3f;

    class Asama
    {
        public int[] adet;
        public float aralik;
        public int grup, sinir;
        public float can, hiz, hasar;
        public float mermiAralik, kutuCarpani; public int saglikAralik; public float iyilesme; public int bombaAralik;
        public bool boss; public float bossOran = 1f; public string ad, duyuru;
    }
    // dalgalar: adı, zombi sayıları, kit oranı, kutu aralıkları. 04.11 akşam: ZOR bile rahat geçildi -> bu ORTA eski ZOR'dan ağır;
    // hasar çarpanı artık VURUŞ BAŞINA (zombi savunmada kalıp öldürülene kadar vuruyor), o yüzden ~0.5
    static readonly Asama[] Asamalar =
    {
        new Asama { ad = "İLK TEMAS", adet = new[] { 8, 3, 5, 2, 0, 0 }, aralik = 3.8f, grup = 1, sinir = 13, can = 1.10f, hiz = 1.04f, hasar = 0.47f,
                    mermiAralik = 14f, kutuCarpani = 0.85f, saglikAralik = 27, iyilesme = 0.14f, bombaAralik = 31,
                    duyuru = "Sürü yaklaşıyor - savunma hattını tut" },
        new Asama { ad = "KARANTİNA İHLALİ", adet = new[] { 7, 6, 7, 5, 1, 0 }, aralik = 3.3f, grup = 1, sinir = 16, can = 1.20f, hiz = 1.08f, hasar = 0.50f,
                    mermiAralik = 13f, kutuCarpani = 1.00f, saglikAralik = 27, iyilesme = 0.14f, bombaAralik = 29,
                    duyuru = "Daha kalabalıklar ve daha hızlılar" },
        new Asama { ad = "PARAZİT SALGINI", adet = new[] { 7, 7, 7, 5, 3, 0 }, aralik = 4.6f, grup = 2, sinir = 18, can = 1.28f, hiz = 1.11f, hasar = 0.53f,
                    mermiAralik = 12f, kutuCarpani = 1.12f, saglikAralik = 25, iyilesme = 0.15f, bombaAralik = 26,
                    duyuru = "Yeni tehdit: Parazitler - çok hızlı koşarlar" },
        new Asama { ad = "KIZIL ALARM", adet = new[] { 6, 8, 7, 7, 5, 2 }, aralik = 3.8f, grup = 2, sinir = 20, can = 1.36f, hiz = 1.14f, hasar = 0.56f,
                    mermiAralik = 11f, kutuCarpani = 1.26f, saglikAralik = 23, iyilesme = 0.15f, bombaAralik = 22,
                    duyuru = "Yeni tehdit: Balkabağı dev - el bombası kullan" },
        new Asama { ad = "SON SAVUNMA", adet = new[] { 5, 7, 7, 7, 5, 3 }, aralik = 3.4f, grup = 2, sinir = 22, can = 1.42f, hiz = 1.17f, hasar = 0.60f,
                    mermiAralik = 10f, kutuCarpani = 1.40f, saglikAralik = 20, iyilesme = 0.17f, bombaAralik = 17,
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

    [MenuItem("Oyun/Denge/Sadece balta + tablo (sahnelere dokunmaz)")]
    public static void SadeceBaltaMenu()
    {
        SadeceBalta();
    }

    // sahnelere / zombilere / dalgalara dokunmadan: balta prefabı + tablo
    public static void SadeceBalta()
    {
        log.Clear();
        BaltaPrefabi();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static void UygulaBatch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dengeOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "DengeRapor";
        bool sadeceBalta = Array.IndexOf(a, "-dengeSadeceBalta") >= 0;
        Directory.CreateDirectory(cikti);
        try
        {
            if (sadeceBalta) SadeceBalta(); else Uygula();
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
        BaltaPrefabi();
        Sahneleri();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void BaltaPrefabi()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(BaltaYolu);
        var b = p != null ? p.GetComponent<Balta>() : null;
        if (b == null) { L("balta prefabi yok, atlandi: " + BaltaYolu); return; }
        var so = new SerializedObject(b);
        so.FindProperty("hasarCarpani").floatValue = BaltaHasarCarpani;
        so.FindProperty("irilereCarpani").floatValue = BaltaIriCarpani;
        so.FindProperty("azamiCan").floatValue = BaltaCan;
        so.FindProperty("hafifAsinma").floatValue = BaltaHafifAsinma;
        so.FindProperty("agirAsinma").floatValue = BaltaAgirAsinma;
        so.FindProperty("ekHedefAsinma").floatValue = BaltaEkHedefAsinma;
        so.FindProperty("duvarAsinma").floatValue = BaltaDuvarAsinma;
        so.FindProperty("esyaAsinma").floatValue = BaltaEsyaAsinma;
        so.FindProperty("kutuOnarimi").floatValue = BaltaKutuOnarimi;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(p);
        L($"balta: hasar x{BaltaHasarCarpani.ToString(C)} (hafif {Balta.Sagdan.hasar}, agir {Balta.Ustten.hasar}), iri hedef x{BaltaIriCarpani.ToString(C)}, " +
          $"can {BaltaCan:0} (hafif -{BaltaHafifAsinma:0}, agir -{BaltaAgirAsinma:0}, ek zombi -{BaltaEkHedefAsinma:0}, duvar -{BaltaDuvarAsinma:0}), kutu +%{BaltaKutuOnarimi * 100f:0}");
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
                turler.Add(new StageData.TurSayisi { prefab = p, adet = a.adet[k], enErkenOran = Zombiler[k].enErken, guclu = Zombiler[k].enErken > 0f });
                liste.Add(p);
            }
            s.turler = turler.ToArray();
            s.enemyPrefabs = liste.ToArray();
            s.totalEnemyCount = a.adet.Sum();
            s.spawnInterval = a.aralik;
            s.enemiesPerSpawn = a.grup;
            s.azamiCanli = a.sinir;
            s.canCarpani = Yuvarla(a.can * ZorlukSabiti);
            s.hizCarpani = a.hiz;
            s.hasarCarpani = Yuvarla(a.hasar * ZorlukSabiti);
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

    // ORTA'da bir zombiyi kaç balta vuruşu (gövde, tek hedef) öldürür
    static int BaltaVurus(float can, bool iri, bool agir) =>
        Mathf.CeilToInt(can / ((agir ? Balta.Ustten.hasar : Balta.Sagdan.hasar) * BaltaHasarCarpani * (iri ? BaltaIriCarpani : 1f)));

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
            so.FindProperty("savunmaHasarCarpani").floatValue = SahneHasarCarpani[si];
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
            L($"sahne {yol}: {yazilan} silah, gece can x{GeceCan} hiz x{GeceHiz}, dogum araligi x{SahneDogumCarpani[si]}, savunma hasari x{SahneHasarCarpani[si]}");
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
        sb.AppendLine("Zorluk sabiti: " + ZorlukSabiti.ToString(C) + "  (zombi can ve hasar carpanlariyla carpilir)");
        sb.AppendLine();
        sb.AppendLine("SILAHLAR (dalgadan bagimsiz)");
        sb.AppendLine("  silah     hasar   sarjor  baslangic  kutu  azami yedek   not");
        string[] notlar = { "10 atis/sn, kafa x2", "6 sacma x 25 = 150 (yakinda)", "2 atis / kafadan 1", "siradan zombi tek atis" };
        for (int i = 0; i < Silahlar.Length; i++)
        {
            var w = Silahlar[i];
            sb.AppendLine($"  {w.ad,-9} {w.guc,5}   {w.sarjor,4}   {w.baslangic,6}     {w.kutu,4}   {w.azami,5}         {notlar[i]}");
        }
        sb.AppendLine($"  Balta      sol tik {Balta.Sagdan.hasar * BaltaHasarCarpani:0} / sag tik {Balta.Ustten.hasar * BaltaHasarCarpani:0} (kafa x{Balta.Sagdan.kafaCarpani.ToString(C)} / x{Balta.Ustten.kafaCarpani.ToString(C)}), " +
                      $"mermisiz, menzil {Balta.Sagdan.menzil.ToString(C)} / {Balta.Ustten.menzil.ToString(C)} m, bir savurusta {Balta.Sagdan.azamiHedef} / {Balta.Ustten.azamiHedef} zombi (ikincisi daha az hasar);");
        sb.AppendLine($"             dev + boss x{BaltaIriCarpani.ToString(C)} (bomba ister); zorluk KOLAY x{Zorluk.Al(Zorluk.Seviye.Kolay).balta.ToString(C)} / ORTA x{Zorluk.Al(Zorluk.Seviye.Orta).balta.ToString(C)} / ZOR x{Zorluk.Al(Zorluk.Seviye.Zor).balta.ToString(C)};");
        sb.AppendLine($"             can {BaltaCan:0}: her isabet -{BaltaHafifAsinma:0} (sag tik -{BaltaAgirAsinma:0}, ayni savurustaki ek zombi -{BaltaEkHedefAsinma:0}, duvar -{BaltaDuvarAsinma:0}), " +
                      $"~{Mathf.FloorToInt(BaltaCan / BaltaHafifAsinma)} sol tik / {Mathf.FloorToInt(BaltaCan / BaltaAgirAsinma)} sag tik isabette kirilir; her mermi kutusu +%{BaltaKutuOnarimi * 100f:0} onarir.");
        sb.AppendLine("             11.11 simulasyonu: balta ates silahlarindan zayif; tek basina ORTA / ZOR'da 1-2. dalgayi gecmez, ates silahlariyla birlikte sonucu pek degistirmez");
        sb.AppendLine("             (orta dalgalarda biraz yardim, dev / boss dalgasinda yuk) -> dalga, mermi ve kutu sayilari bu yuzden degismedi.");
        sb.AppendLine($"  Bomba: baslangic {BaslangicBomba}, elde en fazla {AzamiBomba}; 5 m icindeki normal zombileri oldurur, balkabagi deve {Zombiler[5].bomba}, bossa {Boss.bomba} hasar verir.");
        sb.AppendLine($"  Saglik kiti: baslangic {BaslangicSaglikKiti}, elde en fazla {AzamiSaglikKiti}; iyilestirme orani dalgaya gore (%{Asamalar[0].iyilesme * 100f:0} -> %{Asamalar[Asamalar.Length - 1].iyilesme * 100f:0}).");
        sb.AppendLine($"  Dalga gecisi: savunma cubugu TAM dolmaz; cubuk %{DusukCanEsigi * 100f:0}'in altindaysa +%{AsamaIyilesmeDusukCan * 100f:0}, degilse +%{AsamaIyilesmeNormal * 100f:0} eklenir (ilk dalgada ve kaybedince tekrar oynarken dolu baslar).");
        sb.AppendLine($"  Gece dogan zombi: can x{GeceCan.ToString(C)}, hiz x{GeceHiz.ToString(C)} (boss haric).");
        sb.AppendLine();
        sb.AppendLine("ZOMBILER (prefab taban degerleri; dalgada can x canCarpani, hasar x hasarCarpani)");
        sb.AppendLine("  Savunmaya varan zombi OLMEZ: oldurulene kadar ~1.8 sn'de bir vurur, her vurus 'savunma hasari x dalga carpani'.");
        sb.AppendLine("  zombi                         can   savunma hasari   keles mermisi (govde/kafa)   en erken");
        foreach (var z in Zombiler.Concat(new[] { Boss }))
            sb.AppendLine($"  {z.ad,-28} {z.can,5}      %{z.hasar * 100f,4:0}           {Mathf.CeilToInt(z.can / 20f),3} / {Mathf.CeilToInt(z.can / 40f),-3}              {(z.enErken > 0 ? "dalganin %" + (z.enErken * 100f).ToString("0") + "'inden sonra" : "-")}");
        sb.AppendLine();
        sb.AppendLine("DALGALAR");
        for (int i = 0; i < Asamalar.Length; i++)
        {
            var a = Asamalar[i];
            float can = Yuvarla(a.can * ZorlukSabiti), hasar = Yuvarla(a.hasar * ZorlukSabiti);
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
                sb.AppendLine($"      {a.adet[k],2} x {z.ad,-28} can {c,6:0}  hasar %{h * 100f,4:0.0}  (keles {Mathf.CeilToInt(c / 20f)} mermi, balta {BaltaVurus(c, z.bomba > 0f, false)} / {BaltaVurus(c, z.bomba > 0f, true)} vurus)");
            }
            if (a.boss) { sb.AppendLine($"       1 x {Boss.ad,-28} can {Boss.can,6:0}  hasar %{Boss.hasar * 100f,4:0.0} / yumruk (1.6 sn)  bomba {Boss.bomba}  (balta {BaltaVurus(Boss.can, true, false)} / {BaltaVurus(Boss.can, true, true)} vurus)"); toplamCan += Boss.can; }
            sb.AppendLine($"      toplam can {toplamCan:0} (~{toplamCan / 20f:0} keles mermisi isabet); savunmaya varan ortalama zombi her vurusta %{toplamHasar / toplam * 100f:0.0} " +
                          $"-> 10 sn basibos kalan zombi ~%{toplamHasar / toplam * 100f * 6f:0} dusurur");
            sb.AppendLine($"      dogum suresi ~{Mathf.CeilToInt((float)toplam / a.grup) * a.aralik:0} sn; mermi kutusu {a.mermiAralik.ToString(C)} sn, miktar x{a.kutuCarpani.ToString(C)} " +
                          $"[{string.Join(", ", Silahlar.Select(w => w.ad + " " + Mathf.Max(1, Mathf.RoundToInt(w.kutu * a.kutuCarpani))))}]; " +
                          $"saglik kiti {a.saglikAralik} sn / %{a.iyilesme * 100f:0}; bomba kutusu {a.bombaAralik} sn");
        }
        sb.AppendLine();
        sb.AppendLine("HARITA: dogum araligi carpani Sehir (SampleScene) x" + SahneDogumCarpani[0].ToString(C) + ", Karantina Sokagi x" + SahneDogumCarpani[1].ToString(C) + " (GameManager.dogumAralikCarpani).");
        sb.AppendLine("HARITA: savunmaya vurus hasari Sehir x" + SahneHasarCarpani[0].ToString(C) + " (uc yonden tek kapiya), Karantina x" + SahneHasarCarpani[1].ToString(C) + " (GameManager.savunmaHasarCarpani).");
        sb.AppendLine("Oyun kaybedilince ayni dalga, kaynaklar bastan (baslangic degerleri) ile tekrar oynanir.");
        sb.AppendLine($"BOSS: canin yarisinda OFKE (kukrer, kosar, yumruk x1.25 hiz / x1.3 hasar, suru cagirir), ceyreginde SON GUC (x1.5 / x1.6, bir daha cagirir; " +
                      $"ZOR'da 15 sn'de bir yine). ORTA {Zorluk.Al(Zorluk.Seviye.Orta).bossCagri[0]} + {Zorluk.Al(Zorluk.Seviye.Orta).bossCagri[1]} zombi.");
        sb.AppendLine("YANKI: kayittaki atis isabet ettiyse o hasarin payini vurur, iskaladiysa o da iskalar.");
        sb.AppendLine();
        // kolay / zor: yukaridaki her sey ORTA, digerleri bu carpanlarla (Script/Zorluk.cs)
        sb.AppendLine("ZORLUK (menude Harita Sec ekraninda; carpanlar ORTA'ya gore, Script/Zorluk.cs)");
        var sv = new[] { Zorluk.Seviye.Kolay, Zorluk.Seviye.Orta, Zorluk.Seviye.Zor };
        string S(Func<Zorluk.Ayar, string> f) => string.Join("", sv.Select(s => $"{f(Zorluk.Al(s)),12}"));
        string X(float f) => "x" + f.ToString("0.##", C);
        sb.AppendLine($"  {"",-34}{S(z => z.ad)}");
        sb.AppendLine($"  {"siradan zombi sayisi",-34}{S(z => X(z.adet))}");
        sb.AppendLine($"  {"parazit / dev sayisi",-34}{S(z => X(z.gucluAdet))}");
        sb.AppendLine($"  {"dogum araligi",-34}{S(z => X(z.dogumAraligi))}");
        sb.AppendLine($"  {"ayni anda en fazla",-34}{S(z => X(z.azamiCanli))}");
        sb.AppendLine($"  {"zombi cani / hizi",-34}{S(z => X(z.can) + "/" + X(z.hiz))}");
        sb.AppendLine($"  {"savunmaya hasar",-34}{S(z => X(z.hasar))}");
        sb.AppendLine($"  {"mermi kutusu miktar / aralik",-34}{S(z => X(z.kutuMermi) + "/" + X(z.kutuAraligi))}");
        sb.AppendLine($"  {"can kiti aralik / onarim",-34}{S(z => X(z.kitAraligi) + "/" + X(z.kitOnarimi))}");
        sb.AppendLine($"  {"bomba kutusu araligi",-34}{S(z => X(z.bombaAraligi))}");
        sb.AppendLine($"  {"baslangic mermi / bomba",-34}{S(z => X(z.baslangicMermi) + "/" + (BaslangicBomba + z.baslangicBomba))}");
        sb.AppendLine($"  {"boss cani",-34}{S(z => (Boss.can * z.bossCan).ToString("0", C))}");
        sb.AppendLine($"  {"bombanin bossa / deve hasari",-34}{S(z => (Boss.bomba * z.bossBomba).ToString("0", C) + "/" + (Zombiler[5].bomba * z.devBomba).ToString("0", C))}");
        sb.AppendLine($"  {"boss cagrisi (%50 / %25 / 15 sn)",-34}{S(z => z.bossCagri[0] + " / " + z.bossCagri[1] + " / " + (z.bossCagri.Length > 2 ? z.bossCagri[2] : 0))}");
        sb.AppendLine($"  {"yanki gucu",-34}{S(z => "%" + (z.yanki * 100f).ToString("0", C))}");
        sb.AppendLine($"  {"dalga gecisi onarimi",-34}{S(z => X(z.onarim))}");
        sb.AppendLine($"  {"balta hasar carpani",-34}{S(z => X(z.balta))}");
        // 13.11 gece: dalga arasi mola + jenerator onarimi (E, jeneratorun yaninda; ElektrikSebekesi / JeneratorOnarim)
        sb.AppendLine($"  {"dalga arasi mola (sn)",-34}{S(z => z.dalgaArasi.ToString("0", C))}");
        sb.AppendLine($"  {"onarim: +cubuk / sure / bekleme",-34}{S(z => "%" + (z.onarimMiktari * 100f).ToString("0", C) + "/" + z.onarimSuresi.ToString("0.#", C) + "s/" + z.onarimBeklemesi.ToString("0", C) + "s")}");
        sb.AppendLine("  ONARIM: Y ile her yerden kit yok (13.11 gece 3); jeneratorun yaninda E basili = 1 onarim kiti, az az dolar, sadece o jeneratorun hasari kadar.");
        sb.AppendLine("  SEBEKE: lambalar / projektorler jeneratore bagli; jenerator hasar aldikca onun lambalari uzaktan yakina sirayla soner (projektorler en son), onarilinca geri gelir.");
        File.WriteAllText(TabloYolu, sb.ToString(), new UTF8Encoding(false));
        L("tablo yazildi: " + TabloYolu);
    }
}
