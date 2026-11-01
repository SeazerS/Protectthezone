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

// OYUN DENGESI - tek kaynak (30.10.2026).
// Silah gucleri / sarjorlari / baslangic mermisi, zombi canlari / hasarlari, her dalganin bilesimi (hangi zombiden kac
// tane), dogum temposu, kutu araliklari ve miktarlari BURADAKI tablolardan hesaplanip ilgili varliklara yazilir:
//   Oyun > Denge > Uygula   ->  Assets/Data/Stage_1..5.asset, zombi prefablari (Dusman.heal / dusmanPower / bombaHasari),
//                               silah prefablari + iki sahnedeki silah ornekleri (power / sarjorMermi),
//                               iki sahnedeki GameManager (gece carpanlari, dogum araligi carpani, baslangic / sinirlar),
//                               Assets/Data/Denge_Tablosu.txt (okunur ozet).
// Degistirmek icin: buradaki sayilari degistir, tekrar Uygula. (Tek tek asset'i elle degistirmek de mumkun; bir sonraki
// Uygula onu ezer.)
//
// MATEMATIK (tasarim birimi: "standart zombi" = 100 can; keles mermisi = 20 can):
//  - Silah hasari dalgaya gore DEGISMEZ; zorluk zombi tarafindan gelir (sayi, can carpani, hasar carpani, tempo).
//    Keles 20 (sarjor 30, 10 atis/sn), Pompali 6 sacma x 25 (yakinda tek atis), Magnum 60 (2 atis / kafadan 1),
//    Sniper 160 (siradan zombiyi tek atis, parazit 2). Kafa vurusu her silahta x2.
//  - Dalga carpanlari: can x1.00 -> x1.30, hasar x1.00 -> x1.30 (5 dalgada dogrusal); hiz x1.00 -> x1.12.
//    Gece dogan zombi: can x1.15, hiz x1.10 (GameManager; boss haric).
//  - Dalga bilesimi kesin sayi (StageData.turler): parazit 3. dalgadan (dalganin ilk %20'sinde gelmez), balkabagi dev
//    4. dalgadan (ilk %40'ta gelmez), boss 5. dalganin SONUNDA (son normal zombiyle birlikte dogar).
//  - Mermi kutusu: miktar dalgayla artar (x1.0 -> x1.6, zombiler dayaniklilasiyor), aralik kisalir (12 -> 8 sn);
//    hangi silahin kutusu cikacagi oyuncunun yedegine gore (agirlik 0.15 + eksik^2: yedegi bos silah ~8 kat daha olasi).
//  - Saglik kiti: dalgayla daha sik ve biraz daha guclu (22 sn / %15 -> 14 sn / %20; eskiden %25-35 fazlaydi); elde en fazla 3.
//    Dalga gecisinde cubuk tam dolmaz: yariyi gecmemisse +%20, saglamsa +%10 (GameManager.asamaIyilesme*).
//  - Dalga adlari (Asama.ad): Ilk Temas / Karantina Ihlali / Parazit Salgini / Kizil Alarm / Son Savunma; boss: CELLAT.
//  - Bomba: baslangic 3, elde en fazla 5; kutu araligi 24 -> 12 sn. Bomba 5 m icindeki normal zombileri oldurur, bossa 1000.
//  - Zorluk sabiti: asama can ve hasar carpanlariyla carpilir (0.85 daha kolay, 1 orta-zor, 1.15 zor).
// Dogrulama: Monte Carlo simulasyonu (_Yedek_Kod/Arac_30_10_denge/denge_sim2.py) + kopyada Play modunda oynayan bot (DengeTest).
public static class DengeKurulum
{
    public const float Zorluk = 1.0f;

    const string ZombiKlasoru = "Assets/Prefab/Zombies/";
    const string TabloYolu = "Assets/Data/Denge_Tablosu.txt";
    static readonly string[] Sahneler = { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" };
    // Sahneye ozel dogum araligi carpani (GameManager.dogumAralikCarpani). Iki haritada dogma -> savunma yolu ~140-150 m
    // (NavMesh olcumu); Sehir'de oyuncu cok hizli (kosu 50) ama iki savunma noktasi 100 m arayla. Simdilik ikisi de 1;
    // bir harita belirgin kolay / zor gelirse burayi degistir (0.85 = zombiler %15 daha sik dogar).
    static readonly float[] SahneDogumCarpani = { 1f, 1f };

    // ---------------- ZOMBILER (prefab degerleri) ----------------
    // can: Dusman.heal, hasar: savunma cubugundan dusen oran (0.1 = %10), bomba: bombanin verdigi hasar (0 = tek bombada olur)
    class Zombi { public string prefab, ad; public float can, hasar, bomba; public float enErken; public Zombi(string p, string a, float c, float h, float b = 0f, float e = 0f) { prefab = p; ad = a; can = c; hasar = h; bomba = b; enErken = e; } }
    static readonly Zombi[] Zombiler =
    {
        new Zombi("Girlscout T Masuyama",   "Izci kiz (ciglik + kosu)", 80,   0.06f),
        new Zombi("Zombiegirl W Kurniawan", "Kadin (hizli yurur)",      100,  0.08f),
        new Zombi("copzombie_l_actisdato",  "Polis",                    120,  0.08f),
        new Zombi("Warzombie F Pedroso",    "Asker (dayanikli)",        160,  0.10f),
        new Zombi("Parasite L Starkie",     "Parazit (kosucu)",         300,  0.12f, 0f, 0.2f),
        new Zombi("Pumpkinhulk L Shaw",     "Balkabagi dev",            1500, 0.25f, 0f, 0.4f),
    };
    // Boss: prefab adi "enes_baba" (dosya adi, degismedi); oyunda gorunen adi BossAdi (can bari + duyurular + BossZombi.bossAdi).
    const string BossAdi = "CELLAT";
    static readonly Zombi Boss = new Zombi("enes_baba", "CELLAT (boss, 1.6 sn'de bir yumruk)", 3000, 0.05f, 1000f);

    // ---------------- SILAHLAR (GameManager.Weapons sirasi) ----------------
    class Silah { public string ad; public float guc; public int sarjor, baslangic, kutu, azami; public Silah(string a, float g, int s, int b, int k, int z) { ad = a; guc = g; sarjor = s; baslangic = b; kutu = k; azami = z; } }
    // Kutu miktarlari "kutu basina hasar" dengeli olsun diye: keles 60 x 20 x ~%50 isabet ~ 600 can, pompali 6 x ~130 ~ 800,
    // magnum 15 x 60 x ~%60 ~ 540, sniper 5 x 160 x ~%80 ~ 640. (Keles 10 atis/sn yedigi icin kutusu buyuk.)
    static readonly Silah[] Silahlar =
    {
        new Silah("Keles",   20f,  30, 150, 60, 300),
        new Silah("Pompali", 25f,  6,  18,  6,  36),   // sacma basina; 6 sacma
        new Silah("Magnum",  60f,  6,  18,  15, 48),
        new Silah("Sniper",  160f, 5,  10,  5,  25),
    };
    const int BaslangicSaglikKiti = 1, BaslangicBomba = 3, AzamiSaglikKiti = 3, AzamiBomba = 5;
    const float GeceCan = 1.15f, GeceHiz = 1.10f;

    // ---------------- DALGALAR ----------------
    class Asama
    {
        public int[] adet;            // Zombiler sirasiyla: izci, kadin, polis, asker, parazit, dev
        public float aralik;          // dogum araligi (sn)
        public int grup, sinir;       // her dogumda kac zombi, ayni anda en fazla
        public float can, hiz, hasar; // zombi carpanlari
        public float mermiAralik, kutuCarpani; public int saglikAralik; public float iyilesme; public int bombaAralik;
        public bool boss; public float bossOran = 1f; public string ad, duyuru;
    }
    // iyilesme = saglik kitinin (Y) savunma cubugundan doldurdugu oran. Eskiden %25-35'ti (bir zombi gecince %6-10 dususe
    // karsi 3-4 zombilik can: fazla); simdi %15-20 (2 zombilik can). Dalga gecisindeki otomatik onarim (+%10 / dusuk canda
    // +%20) GameManager'da (asamaIyilesmeNormal / asamaIyilesmeDusukCan / dusukCanEsigi).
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
        new Asama { ad = "SON SAVUNMA", adet = new[] { 4, 6, 6, 6, 4, 3 }, aralik = 4.2f, grup = 2, sinir = 18, can = 1.30f, hiz = 1.12f, hasar = 1.30f,
                    mermiAralik = 8f, kutuCarpani = 1.60f, saglikAralik = 14, iyilesme = 0.20f, bombaAralik = 12,
                    boss = true, bossOran = 1f, duyuru = "SON DALGA: " + BossAdi + " geliyor!" },
    };
    // Dalga gecisinde savunma cubugunun onarimi (GameManager): cubuk yariyi gecmemisse +%20, saglamsa +%10; tam dolmaz.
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

    // batchmode: -dengeOut <klasor>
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

    // Sahnelerdeki silah ornekleri prefab degerlerini ezer (override); prefab da ayni degere getirilir ki ikisi uyusun.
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
            // Rastgele dagilma: en fazla 3 derece (x dagilmaCarpani 0.45 = 1.35), atis basina 0.45, toparlanma 4 derece/sn.
            // Eski 4 / 0.6 / 3 ile 30 m'de govdeye isabet ~%30'du (bot olcumu); zombi oyununda keles 30-40 m'de ise yaramali.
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

    // Okunur ozet: her dalgada hangi zombiden kac tane, canlari / hasarlari (carpanlar uygulanmis), tempo, kutular, silahlar.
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
        sb.AppendLine($"  Bomba: baslangic {BaslangicBomba}, elde en fazla {AzamiBomba}; 5 m icindeki normal zombileri oldurur, bossa {Boss.bomba}.");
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
