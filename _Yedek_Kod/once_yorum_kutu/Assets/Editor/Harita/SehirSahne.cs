using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// SEHIR HARITASI (Assets/Scenes/SampleScene.unity - oyunun ilk haritasi) duzenlemesi, 30.10.2026.
// Karantina Sokagi'nin Poly Haven bina kitleri / esyalari / atmosferi kullanilarak: gercekci hava + isik, bina cepheleri
// (cevre duvarlarinin onune ve duz renkli low-poly dukkan / apartmanlarin yerine), siperler, barikatlar, esya kumeleri,
// yer yamalari, bitkiler, atesler, oyuncunun baslangic ussu ve NavMesh'in yeniden pisirilmesi.
// Eski low-poly binalar SILINMEZ, sadece kapatilir (Sehir_Dolgu altindaki her sey + kapali binalar geri alinabilir).
// Tekrar calistirilabilir: once onceki ciktiyi siler. Menu: Oyun > Sehir Haritasi > Duzenle.
public static partial class KarantinaSahne
{
    const string SehirSahneYolu = "Assets/Scenes/SampleScene.unity";
    // Sehir haritasinin urettigi varliklar (30.10.2026 duzeni): malzemeler Material/Sehir, mesh + atmosfer profilleri Scenes/SampleScene.
    const string SehirMatKlasor = "Assets/Material/Sehir";
    const string SehirSahneKlasor = "Assets/Scenes/SampleScene";
    const string SehirMeshKlasor = SehirSahneKlasor + "/Mesh";
    const string SehirKokAdi = "Sehir_Dolgu";
    static readonly string[] SehirGizlenenler = { "Building_C1_prefab", "Building_D1_prefab", "Building_Q_prefab", "Shop_A_prefab", "Shop_B_prefab", "Supermaket_prefab" };
    static readonly Vector3 SehirOyuncuBaslangic = new Vector3(8f, 0f, -60f);
    static Transform sehirDinamik;
    static readonly List<(Vector3 p, Vector3 n, float boy)> sehirCepheler = new List<(Vector3, Vector3, float)>();

    [MenuItem("Oyun/Sehir Haritasi/Duzenle (gercekci + dolu)")]
    public static void SehriDuzenleMenu()
    {
        if (!EditorUtility.DisplayDialog("Sehir haritasi",
            "SampleScene (Sehir) duzenlenecek: gercekci hava, cepheler, esyalar, siperler, baslangic noktasi, NavMesh yeniden pisirilecek.\n" +
            "Eski low-poly binalar silinmez, kapatilir. Acik sahnedeki kaydedilmemis degisiklikler kaybolur.\nYedek: _Yedek_Kod/once_sehir_haritasi",
            "Duzenle", "Vazgec")) return;
        SehriDuzenle();
    }

    // batchmode: -sehirOut <klasor>
    public static void SehriDuzenleBatch()
    {
        string cikti = KarantinaKurulum.Arg("-sehirOut") ?? "SehirRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            SehriDuzenle();
            File.WriteAllText(Path.Combine(cikti, "sehir_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static void SehriDuzenle()
    {
        log.Clear();
        rnd = new System.Random(30102026);
        kitler.Clear();
        sehirCepheler.Clear();
        var sahne = EditorSceneManager.OpenScene(SehirSahneYolu, OpenSceneMode.Single);

        // onceki calistirmanin ciktisini sil, kapatilan eski binalari geri ac (yeniden kurulum temiz baslasin)
        var eskiKok = KokNesne(SehirKokAdi);
        if (eskiKok != null) Object.DestroyImmediate(eskiKok);
        foreach (var ad in SehirGizlenenler) foreach (var g in SahneNesneleri(ad)) g.SetActive(true);
        Physics.SyncTransforms();

        cevre = new GameObject(SehirKokAdi).transform;
        grpZemin = Alt("Zemin"); grpBina = Alt("Binalar"); grpEsya = Alt("Esyalar"); grpIsik = Alt("Isiklar");
        grpBitki = Alt("Bitkiler"); grpYama = Alt("Yamalar"); grpSinir = Alt("GorunmezSinirlar"); grpDinamik = Alt("Devrilenler");
        sehirDinamik = grpDinamik;
        KarantinaKurulum.Klasor(SehirMatKlasor);
        KarantinaKurulum.Klasor(SehirMeshKlasor);

        // Karantina'nin ortak varliklari (yama karosu, kum torbasi) varsa YENIDEN URETILMESIN: Duzlem() / TorbaMesh() her
        // oturumda varligi silip yeniden olusturuyor, bu da Karantina sahnesindeki baglantilari (yeni GUID) koparirdi.
        if (duzlem == null) duzlem = AssetDatabase.LoadAssetAtPath<Mesh>(KarantinaKurulum.MatKlasor + "/Uretilen/Karantina_Duzlem.asset");
        if (torbaMesh == null) torbaMesh = AssetDatabase.LoadAssetAtPath<Mesh>(KarantinaKurulum.ModelKlasor + "/Uretilen/KumTorbasi.asset");

        SehirMalzemeleri();
        AtmosferMalzemeleri();
        duvarFeneriYerleri.Clear(); guvenlikIsigiYerleri.Clear(); kepenkOnleri.Clear(); acikOdalar.Clear(); kurulanBinalar.Clear();
        pencereler.Clear(); duzDuvarlar.Clear(); dukkanUstleri.Clear(); atesYerleri.Clear(); kursunHedefleri.Clear(); yanacakArac = null;

        // eski low-poly dukkan / apartmanlari kapat; yerlerine gercekci bloklar gelir
        int kapatilan = 0;
        foreach (var ad in SehirGizlenenler) foreach (var g in SahneNesneleri(ad)) { g.SetActive(false); kapatilan++; }
        L("Kapatilan eski bina: " + kapatilan + " (" + string.Join(", ", SehirGizlenenler) + ")");
        Physics.SyncTransforms();

        SehirBinalari();
        SehirAraclariEskit();
        SehirBaslangicUssu();
        SehirNooklari();
        SehirLambalari();
        SehirKumeleri();
        SehirBitkileri();
        SehirYamalari();
        SehirAtesleri();
        SehirAtmosferi();
        SehirOyunNoktalari();
        SehirNavigasyon();
        SehirSesleri();
        SehirIstatistik();

        // NavMesh yenilendi: mermi / saglik / bomba noktalari haritaya yeniden esit dagitilir (yeni nesnelerin icine dusen nokta kalmasin).
        KutuNoktalari.SahneyiDagit(sahne);
        L("Kutu noktalari haritaya esit dagitildi (KutuNoktalari)");

        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();

        // Sahne degisti: occlusion culling verisi eski kalirsa bazi bakislarda sokaklar / binalar CIZILMEZ (yaklasinca duzelir). Yeniden hesapla.
        OklusyonYenile.Yenile(sahne);
        L("Occlusion culling verisi sahnenin simdiki haline gore yeniden hesaplandi");
    }

    // ---------------------------------------------------------------- yardimcilar
    static List<GameObject> SahneNesneleri(string ad)
    {
        var sonuc = new List<GameObject>();
        void Gez(Transform t) { if (t.name == ad) sonuc.Add(t.gameObject); foreach (Transform c in t) Gez(c); }
        foreach (var k in SceneManager.GetActiveScene().GetRootGameObjects()) Gez(k.transform);
        return sonuc;
    }

    static void SehirMalzemeleri()
    {
        string z = KarantinaKurulum.MatKlasor + "/Zemin/";
        mAsfalt = MatYukle(z + "asphalt_02.mat"); mKaldirim = MatYukle(z + "concrete_pavement.mat");
        mBeton = MatYukle(z + "concrete_floor_worn_001.mat"); mToprak = MatYukle(z + "brown_mud_leaves_01.mat"); mMoloz = MatYukle(z + "concrete_debris.mat");
        mIc = MatYukle(UretilenMat + "/Ic_Karanlik.mat"); mCam = MatYukle(UretilenMat + "/Cam_Kirli.mat");
        mBoyaBeyaz = MatYukle(UretilenMat + "/Yol_Boyasi_Beyaz.mat"); mBoyaSari = MatYukle(UretilenMat + "/Yol_Boyasi_Sari.mat");
        mMolozYama = MatYukle(UretilenMat + "/Moloz_Yama.mat"); mYaprakYama = MatYukle(UretilenMat + "/Yaprak_Yama.mat"); mLeke = MatYukle(UretilenMat + "/Leke.mat");
        mAmpul = MatYukle(UretilenMat + "/Ampul_Gece.mat");
        mSivaSoluk = MatYukle(UretilenMat + "/Siva_Soluk.mat"); mSivaKirli = MatYukle(UretilenMat + "/Siva_Kirli.mat");
        mSivaHardal = MatYukle(UretilenMat + "/Siva_Hardal.mat"); mTuglaIsli = MatYukle(UretilenMat + "/Tugla_Isli.mat");
        mTel = MatYukle(KarantinaKurulum.MatKlasor + "/modular_chainlink_fence/modular_chainlink_fence_wire.mat");
    }

    // zemin yuksekligi: yol / kaldirim / cimlik (Yollar grubu) uzerindeki en yuksek yukari bakan yuzey. Araba, esya, kaldirimdaki
    // direk gibi seylerin tepesi zemin sayilmaz (ustune dogan esya havada kaliyordu).
    static float SY(float x, float z)
    {
        Physics.SyncTransforms();
        float enYuksek = float.NegativeInfinity, genel = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 3f, z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (cevre != null && h.collider.transform.IsChildOf(cevre)) continue;
            if (h.normal.y < 0.6f) continue;
            genel = Mathf.Max(genel, h.point.y);
            if (h.collider.transform.root.name == "Yollar") enYuksek = Mathf.Max(enYuksek, h.point.y);
        }
        if (!float.IsNegativeInfinity(enYuksek)) return enYuksek;
        return float.IsNegativeInfinity(genel) ? 0.3f : genel;
    }

    static Vector3 SZ(float x, float z) => new Vector3(x, SY(x, z), z);

    // p (zemin noktasi) cevresinde r yaricapli bos yer var mi (zemin disinda carpistirici yok)
    static bool Bos(Vector3 p, float r)
    {
        Physics.SyncTransforms();
        return Physics.OverlapSphere(p + Vector3.up * (r + 0.45f), r, ~0, QueryTriggerInteraction.Ignore).Length == 0;
    }

    static GameObject SKoy(string tur, float x, float z, float yaw)
    {
        var p = SZ(x, z);
        switch (tur)
        {
            case "varil":
                if (!Bos(p, 0.45f)) return null;
                return Esya(Sec("Barrel_01", "barrel_03", "Barrel_02"), p, yaw, null, null, 1f, true, true, 30f);
            case "cop":
                if (!Bos(p, 0.45f)) return null;
                bool devrik = Sans(0.35f);
                return Esya("metal_trash_can", p, yaw, null, Sans(0.5f) ? CopKutusu : CopKutusuPas, 1f, true, true, 12f, true, devrik ? new Vector3(0, 0, 90f) : default);
            case "sandik":
                if (!Bos(p, 0.55f)) return null;
                return Esya(Sec("wooden_crate_01", "wooden_crate_02"), p, yaw, null, null, 1f, true, true, 18f);
            case "karton":
                if (!Bos(p, 0.4f)) return null;
                return Esya("cardboard_box_01", p, yaw, null, null, R(0.9f, 1.3f), true, true, 4f);
            case "lastik":
                if (!Bos(p, 0.5f)) return null;
                return Esya("old_tyre", p, yaw, null, null, 1f, true, true, 9f, true, Sans(0.6f) ? new Vector3(90f, 0, 0) : new Vector3(0, 0, R(-10, 10)));
            case "jant":
                if (!Bos(p, 0.35f)) return null;
                return Esya("rusted_wheel_rim_01", p, yaw, null, null, 1f, true, true, 7f, true, new Vector3(90f, 0, 0));
            case "bidon":
                if (!Bos(p, 0.25f)) return null;
                return Esya("metal_jerrycan", p, yaw, null, null, 1f, true, true, 6f);
            case "tup":
                if (!Bos(p, 0.35f)) return null;
                return Esya("propane_tank", p, yaw, null, null, 1f, true, true, 10f);
            case "bariyer":
                if (!Bos(p, 1.4f)) return null;
                return Esya(Sec("concrete_road_barrier", "concrete_road_barrier_02"), p, yaw);
            case "arac":
                if (!Bos(p, 2.3f)) return null;
                return Esya("covered_car", p, yaw);
        }
        return null;
    }

    // merkez cevresine kume: bir cipa (bariyer / arac) + kucuk esyalar
    static void SKume(float cx, float cz, string capa, int kucuk, float yaricap)
    {
        float yaw0 = R(0, 360);
        if (capa != null) SKoy(capa, cx, cz, yaw0);
        string[] palet = { "varil", "varil", "cop", "sandik", "sandik", "karton", "lastik", "jant", "bidon", "tup" };
        for (int i = 0; i < kucuk; i++)
        {
            float a = R(0, Mathf.PI * 2f), d = R(1.0f, yaricap);
            SKoy(Sec(palet), cx + Mathf.Cos(a) * d, cz + Mathf.Sin(a) * d, R(0, 360));
        }
    }

    // ---------------------------------------------------------------- binalar
    static void SBina(string ad, string tur, Vector3 a, Vector3 b, Vector3 n, int kat, Material siva, float derinlik, int[] yangin = null)
    {
        Vector3 orta = (a + b) * 0.5f;                       // cephe duzleminin ortasi
        Vector3 onu = orta + n * 1.3f;                       // caddeye / kaldirima 1.3 m: zemin yuksekligi buradan
        float y = SY(onu.x, onu.z);
        a.y = y; b.y = y; orta.y = y;
        var bn = new Bina { ad = ad, tur = tur, A = a, B = b, n = n, kat = kat, siva = siva, derinlik = derinlik, yanginMerdiveni = yangin };
        BinaKur(bn);
        kurulanBinalar.Add(bn);
        sehirCepheler.Add((orta, n, Vector3.Distance(a, b)));
    }

    // iceri dolgu: cephelerin arkasini kapatan tek kutle (carpistiricili, yurunmez)
    static void SBlok(string ad, float x0, float x1, float z0, float z1, int kat, Material siva)
    {
        float y = SY((x0 + x1) * 0.5f, z0 - 1.5f);
        var go = Kutu(ad, new Vector3(x0, -0.4f, z0), new Vector3(x1, y + 3f * kat + 0.45f, z1), mBeton, siva, 3f, grpBina, true);
        Yurunmez(go);
    }

    static void SehirBinalari()
    {
        Vector3 X = Vector3.right, Zv = Vector3.forward;
        // ---- cevre duvarlarinin onune: kuzey (z=74.7, caddeye / guneye bakar), dogu (x=86.3, batiya), bati (x=-53.4, doguya)
        float yK = 74.7f, xD = 86.3f, xB = -53.4f;
        var kuzey = new (float x0, float x1, string tur, int kat, Material siva, int[] yg)[]
        {
            (-52f, -28f, "apt", 5, mSivaSoluk, null), (-28f, -4f, "fab", 4, mTuglaIsli, null), (-4f, 20f, "apt", 5, mSivaKirli, new[] { 3 }),
            (20f, 44f, "apt", 4, mSivaHardal, null), (44f, 65f, "fab", 3, null, null), (65f, 86f, "apt", 5, mSivaSoluk, null),
        };
        int i = 0;
        foreach (var k in kuzey) SBina("S_Kuzey_" + (++i), k.tur, new Vector3(k.x0, 0, yK), new Vector3(k.x1, 0, yK), -Zv, k.kat, k.siva, 4f, k.yg);
        var dogu = new (float z0, float z1, string tur, int kat, Material siva, int[] yg)[]
        {
            (-54f, -30f, "apt", 4, mSivaHardal, null), (-30f, -6f, "fab", 3, mTuglaIsli, null), (-6f, 18f, "apt", 5, mSivaSoluk, new[] { 3 }),
            (18f, 42f, "fab", 4, null, null), (42f, 66f, "apt", 4, mSivaKirli, null),
        };
        i = 0;
        foreach (var k in dogu) SBina("S_Dogu_" + (++i), k.tur, new Vector3(xD, 0, k.z0), new Vector3(xD, 0, k.z1), -X, k.kat, k.siva, 4f, k.yg);
        var bati = new (float z0, float z1, string tur, int kat, Material siva, int[] yg)[]
        {
            (-62f, -38f, "apt", 4, mSivaKirli, null), (-38f, -14f, "fab", 3, null, null), (-14f, 10f, "apt", 5, mSivaHardal, new[] { 3 }),
            (10f, 34f, "fab", 4, mTuglaIsli, null), (34f, 56f, "apt", 4, mSivaSoluk, null),
        };
        i = 0;
        foreach (var k in bati) SBina("S_Bati_" + (++i), k.tur, new Vector3(xB, 0, k.z0), new Vector3(xB, 0, k.z1), X, k.kat, k.siva, 4f, k.yg);

        // ---- guney: jenerator cukurlarinin ve ortadaki cimlik aralarinin duz tugla duvarlari (z=-79.6, kuzeye bakar)
        SBina("S_BatiCukur_Bati", "apt", new Vector3(xB, 0, -79.5f), new Vector3(xB, 0, -62f), X, 3, mSivaKirli, 3f);
        SBina("S_BatiCukur_Guney", "fab", new Vector3(-53f, 0, -79.6f), new Vector3(-39f, 0, -79.6f), Zv, 3, null, 3f);
        SBina("S_OrtaCimen_Guney", "apt", new Vector3(3.2f, 0, -79.6f), new Vector3(13.4f, 0, -79.6f), Zv, 3, mSivaSoluk, 3f);
        SBina("S_DoguCukur_Guney", "fab", new Vector3(49.8f, 0, -79.6f), new Vector3(60.4f, 0, -79.6f), Zv, 3, mTuglaIsli, 3f);

        // ---- benzinligin duz yesil dukkani: modelin sinirlari x -29.0..(canopy), z 35.95..59.85 - cepheler sinirin 0.1-0.4 m disinda
        SBina("S_Market_Guney", "fab", new Vector3(-29.2f, 0, 35.6f), new Vector3(-15f, 0, 35.6f), -Zv, 2, null, 1.2f);
        SBina("S_Market_Kuzey", "fab", new Vector3(-29.2f, 0, 60.15f), new Vector3(-15f, 0, 60.15f), Zv, 2, null, 1.2f);
        SBina("S_Market_Bati", "fab", new Vector3(-29.35f, 0, 36f), new Vector3(-29.35f, 0, 59.8f), -X, 2, null, 1.2f);
        SBina("S_Market_Dogu", "fab", new Vector3(-14.7f, 0, 36f), new Vector3(-14.7f, 0, 59.8f), X, 2, null, 1.2f);

        // ---- eski dukkan / apartmanlarin yerine bloklar (iki yan cephe + gerektiginde ucuncu)
        // kuzey-orta: supermarket + Shop_B
        SBlok("Blok_KuzeyOrta", 25f, 60f, 37f, 58.6f, 4, mSivaHardal);
        SBina("S_KO_Bati", "apt", new Vector3(25f, 0, 37f), new Vector3(25f, 0, 58.6f), -X, 4, mSivaHardal, 3f);
        SBina("S_KO_Guney", "fab", new Vector3(25f, 0, 37f), new Vector3(60f, 0, 37f), -Zv, 4, mTuglaIsli, 3f);
        SBina("S_KO_Kuzey", "apt", new Vector3(25f, 0, 58.6f), new Vector3(60f, 0, 58.6f), Zv, 4, mSivaKirli, 3f);
        SBina("S_KO_Dogu", "apt", new Vector3(60f, 0, 37f), new Vector3(60f, 0, 58.6f), X, 4, mSivaSoluk, 3f);
        // dogu: Building_C1
        SBlok("Blok_Dogu", 63f, 86.3f, 23f, 43f, 5, mSivaKirli);
        SBina("S_D1_Bati", "apt", new Vector3(63f, 0, 23f), new Vector3(63f, 0, 43f), -X, 5, mSivaKirli, 3f, new[] { 3 });
        SBina("S_D1_Guney", "fab", new Vector3(63f, 0, 23f), new Vector3(86f, 0, 23f), -Zv, 5, mTuglaIsli, 3f);
        // kuzeydogu kose: Building_Q
        SBlok("Blok_KuzeyDogu", 63f, 86.3f, 59f, 74.7f, 4, mSivaHardal);
        SBina("S_KD_Bati", "apt", new Vector3(63f, 0, 59f), new Vector3(63f, 0, 74.7f), -X, 4, mSivaHardal, 3f);
        SBina("S_KD_Guney", "fab", new Vector3(63f, 0, 59f), new Vector3(86f, 0, 59f), -Zv, 4, null, 3f);
        // bati: Building_D1
        SBlok("Blok_Bati", -53.4f, -28f, 17f, 45f, 5, mSivaSoluk);
        SBina("S_B1_Dogu", "apt", new Vector3(-28f, 0, 17f), new Vector3(-28f, 0, 45f), X, 5, mSivaSoluk, 3f, new[] { 4 });
        SBina("S_B1_Guney", "fab", new Vector3(-53f, 0, 17f), new Vector3(-28f, 0, 17f), -Zv, 4, null, 3f);
        SBina("S_B1_Kuzey", "apt", new Vector3(-53f, 0, 45f), new Vector3(-28f, 0, 45f), Zv, 4, mSivaKirli, 3f);
        L("Bina cephesi: " + kurulanBinalar.Count + ", cephe modulu ~" + kurulanBinalar.Sum(b => Mathf.RoundToInt(Vector3.Distance(b.A, b.B) / 3f)));

        L("Cephe yuzey carpistiricisi: " + CepheYuzeyKolaylariEkle(grpBina) + " bina");

        // cephe donatilari: gece icerden yanan pencereler, dukkan tabelalari / tenteler, grafiti ve afisler
        var gr = Alt("CepheDetay", cevre);
        SehirDukkanTabelalari(Alt("Dukkanlar", gr));
        Grafitiler(Alt("Grafiti_Afis", gr));
        SehirPencereIsiklari(Alt("YananPencereler", gr));

        SehirKoseDolgusu();
        SehirBosZemin();
    }

    // BEYAZ ZEMIN (30.10): haritanin tum zemini olan "Yollar/Plane" dokusuz duz beyaz malzemeliydi (Assets/Material/Zemin.mat). Yol / kaldirim
    // karolarinin kaplamadigi yerler - ozellikle oyuncunun baslangic plazasi (x -24..5, z -65..-55) ve kuzeybati kose seridi - atmosferden
    // kopuk, bos beyaz bir yuzey gibi gorunuyordu. Plane'e Karantina'nin eskimis beton malzemesi dunya olcekli doseniyor (collider / NavMesh
    // ayni kalir) + gorunen iki alana moloz / yaprak / leke yamalari. Eski gorunum: Plane malzemesini Assets/Material/Zemin.mat yapmak yeter.
    // (Baslangic plazasi karolarla ortulu; tarama ilk basta orayi da "Plane" saniyordu - tepeden macenta render ile elendi.)
    static void SehirBosZemin()
    {
        var plane = SahneNesneleri("Plane").FirstOrDefault(g => g.transform.parent != null && g.transform.parent.name == "Yollar");
        var mr = plane != null ? plane.GetComponent<MeshRenderer>() : null;
        if (mr == null) { L("UYARI: Yollar/Plane bulunamadi, beyaz zemin dolgusu atlandi"); return; }

        string yol = SehirMatKlasor + "/Sehir_Zemin.mat";
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null) { k = new Material(mBeton); AssetDatabase.CreateAsset(k, yol); }
        else k.CopyPropertiesFromMaterial(mBeton);
        foreach (string ad in new[] { "_BaseColor", "_Color" })
            if (k.HasProperty(ad)) { Color c = k.GetColor(ad); k.SetColor(ad, new Color(c.r * 0.85f, c.g * 0.82f, c.b * 0.78f, c.a)); }
        foreach (string ad in new[] { "_Smoothness", "_Glossiness" }) if (k.HasProperty(ad)) k.SetFloat(ad, 0.15f);
        if (k.HasProperty("_Metallic")) k.SetFloat("_Metallic", 0f);
        // Plane'in UV'si 0..1 (tum harita boyunca): 3 m'de bir tekrar (Kutu ile ayni doku olcegi)
        Vector3 boyut = mr.bounds.size;
        foreach (string ad in k.GetTexturePropertyNames())
            if (k.GetTexture(ad) != null) k.SetTextureScale(ad, new Vector2(boyut.x / 3f, boyut.z / 3f));
        EditorUtility.SetDirty(k);
        mr.sharedMaterial = k;

        var onceki = rnd;
        rnd = new System.Random(30105576);
        try
        {
            var yama = Alt("Yamalar_BosZemin", grpYama);
            int say = 0;
            void Yamala(Material m, int adet, float x0, float x1, float z0, float z1, float s0, float s1, string ad)
            {
                for (int i = 0; i < adet; i++)
                {
                    float x = R(x0, x1), z = R(z0, z1), s = R(s0, s1);
                    Karo(ad, new Vector3(x, SY(x, z) + 0.013f + (say++ % 200) * 0.00004f, z), new Vector2(s, s * R(0.6f, 1.15f)), R(0, 360), m, yama);
                }
            }
            // Plane'in karolarla ortulmeden gorundugu iki alan (tepeden macenta render ile bulundu): kuzeybati seridi (x -53.4..-49.5,
            // z 53..75) ve guneydogu kose (x 73.7..87.5, z -80..-75)
            Yamala(mMolozYama, 5, -52.4f, -49.8f, 54f, 74f, 1.2f, 2.6f, "Moloz");
            Yamala(mYaprakYama, 4, -52.4f, -49.8f, 54f, 74f, 0.9f, 2.0f, "Yaprak");
            Yamala(mLeke, 3, -52.4f, -49.8f, 54f, 74f, 0.8f, 1.8f, "Leke");
            Yamala(mMolozYama, 4, 74f, 87f, -80f, -75f, 1.4f, 3.2f, "Moloz");
            Yamala(mYaprakYama, 3, 74f, 87f, -80f, -75f, 1.0f, 2.4f, "Yaprak");
            Yamala(mLeke, 3, 74f, 87f, -80f, -75f, 0.9f, 2.0f, "Leke");
            L("Beyaz zemin dolgusu: Plane -> Sehir_Zemin.mat (beton, " + boyut.x.ToString("F0") + "x" + boyut.z.ToString("F0") + " m), " + say + " yama");
        }
        finally { rnd = onceki; }
    }

    // KUZEYBATI KOSE (30.10 bosluk taramasi): bati cephe sirasi z=56'da bitiyor, kuzey sirasi x=-52'de basliyor, bati cevre duvari da
    // z=55.8'de bitiyordu; zemin (Plane) x=-55'te biter -> oyuncu x=-55.3, z 56..75 seridinden harita disina yuruyup dusuyordu.
    // Digerleriyle ayni bati sirasinin son cephesi + arkasini kapatan kutle. Kendi rastgele ureteciyle kurulur, boylece ardindan
    // gelen esya / bitki yerlesimi (rnd akisi) degismez; dekor listeleri de bu adimdan once kullanildi.
    static void SehirKoseDolgusu()
    {
        var onceki = rnd;
        rnd = new System.Random(30105575);
        try
        {
            SBlok("Blok_KuzeyBati", -58f, -53.4f, 56f, 75.3f, 5, mSivaKirli);
            SBina("S_Bati_6", "apt", new Vector3(-53.4f, 0, 56f), new Vector3(-53.4f, 0, 74.7f), Vector3.right, 5, mSivaKirli, 3f, new[] { 3 });
            sehirCepheler.RemoveAt(sehirCepheler.Count - 1);     // cephe dibi bitki dongusu (SehirBitkileri) rnd akisini kaydirmasin; asagida elle
            L("Kuzeybati kose dolgusu: Blok_KuzeyBati + S_Bati_6; cephe yuzey carpistiricisi " + CepheYuzeyKolaylariEkle(grpBina) + " bina");

            // cephe dibi: ote yandaki cephelerdeki gibi yabani ot + birkac esya (kuzey yol ile bati duvar arasindaki kose bos kalmasin)
            for (float t = R(0f, 1.5f); t < 18.5f; t += R(1.4f, 3.4f))
            {
                if (!Sans(0.6f)) continue;
                Vector3 p = new Vector3(-53.4f + R(0.25f, 0.7f), 0f, 56.1f + t);
                p.y = SY(p.x, p.z);
                Bitki(p);
            }
            SKume(-49.5f, 62f, null, 4, 2.2f);
            SKume(-49.5f, 70f, "bariyer", 3, 2.0f);
        }
        finally { rnd = onceki; }
    }

    // DukkanTabelalari'nin sehir surumu: tente mesh'leri Sehir klasorune ve Sehir_ onekiyle (Karantina'nin Tente_n varliklari ezilmesin)
    static void SehirDukkanTabelalari(Transform grp)
    {
        int t = 0, te = 0;
        foreach (var d in dukkanUstleri.OrderBy(_ => rnd.Next()))
        {
            Vector3 yan = Vector3.Cross(Vector3.up, d.n);
            float gen = Mathf.Clamp(d.g + 0.9f, 1.8f, 2.6f);
            if (te < 6 && Sans(0.4f))
            {
                SehirTente("Sehir_Tente_" + (++te), d.p + Vector3.up * 0.62f, d.n, gen, mTente[te % mTente.Length], grp);
                continue;
            }
            if (t >= mDukkan.Length) continue;
            Vector3 merkez = d.p + Vector3.up * 0.33f;
            Vector3 k1 = merkez - yan * gen * 0.5f - Vector3.up * 0.25f, k2 = merkez + yan * gen * 0.5f + Vector3.up * 0.25f + d.n * 0.06f;
            Kutu("Dukkan_Pano_" + (t + 1), Vector3.Min(k1, k2), Vector3.Max(k1, k2), mDirek, mDirek, 1f, grp, false);
            var tabela = DuvarKarosu("Dukkan_Tabela_" + (t + 1), merkez + d.n * 0.055f, d.n, new Vector2(gen - 0.06f, 0.46f), mDukkan[t], grp, 0f, true);
            tabela.transform.position = merkez + d.n * 0.063f;
            t++;
        }
        L($"Dukkan tabelasi: {t}, tente: {te}");
    }

    static void SehirTente(string ad, Vector3 ustKenar, Vector3 n, float gen, Material m, Transform grp)
    {
        Vector3 yan = Vector3.Cross(Vector3.up, n);
        Vector3 a = ustKenar, b = ustKenar + n * 1.1f - Vector3.up * 0.45f;
        var v = new List<Vector3> { a - yan * gen * 0.5f, a + yan * gen * 0.5f, b + yan * gen * 0.5f, b - yan * gen * 0.5f,
                                    b - yan * gen * 0.5f - Vector3.up * 0.22f, b + yan * gen * 0.5f - Vector3.up * 0.22f };
        var uv = new List<Vector2> { new Vector2(0, 1), new Vector2(gen / 1.6f, 1), new Vector2(gen / 1.6f, 0.2f), new Vector2(0, 0.2f), new Vector2(0, 0), new Vector2(gen / 1.6f, 0) };
        var tri = new List<int> { 0, 1, 2, 0, 2, 3, 3, 2, 5, 3, 5, 4 };
        var mesh = new Mesh { name = ad };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string yol = SehirMeshKlasor + "/" + ad + ".asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(mesh, yol);
        var go = new GameObject(ad);
        go.transform.SetParent(grp, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        Statik(go);
    }

    // YanmisArac'in sehir surumu: duman malzemesi (Duman_Koyu.mat) YENIDEN URETILMEZ, var olan kullanilir
    static void SehirYanmisArac(Transform grp)
    {
        if (yanacakArac == null) { L("UYARI: yanacak arac yok"); return; }
        foreach (var mr in yanacakArac.GetComponentsInChildren<MeshRenderer>())
            mr.sharedMaterials = mr.sharedMaterials.Select(_ => mYanik).ToArray();
        Vector3 p = yanacakArac.transform.position;
        Karo("Yanik_Iz", p + Vector3.up * 0.012f, new Vector2(5.5f, 4.2f), yanacakArac.transform.eulerAngles.y, mLeke, grp);
        Karo("Moloz", p + new Vector3(1.2f, 0.011f, -1.4f), new Vector2(3.2f, 2.6f), R(0, 360), mMolozYama, grp);
        var duman = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab");
        if (duman != null)
        {
            var d = (GameObject)PrefabUtility.InstantiatePrefab(duman);
            d.transform.SetParent(grp, false);
            d.transform.position = p + Vector3.up * 1.0f;
            SehirDumanSutunu(d);
        }
        var alev = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/TinyFlames.prefab");
        if (alev != null)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(alev);
            a.transform.SetParent(grp, false);
            a.transform.position = p + yanacakArac.transform.forward * 1.2f + Vector3.up * 0.95f;
        }
        var lg = new GameObject("Kor_Isik");
        lg.transform.SetParent(grp, false);
        lg.transform.position = p + Vector3.up * 1.2f;
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.range = 7f; l.intensity = 2.2f; l.color = new Color(1f, 0.45f, 0.18f); l.shadows = LightShadows.None;
        var ai = lg.AddComponent<AtesIsigi>();
        ai.temelYogunluk = 2.2f; ai.oynama = 1.2f; ai.hiz = 5f;
    }

    // DumanSutunu ile ayni ayarlar; malzeme mevcut Duman_Koyu.mat
    static void SehirDumanSutunu(GameObject d)
    {
        d.transform.rotation = Quaternion.identity;
        d.transform.localScale = Vector3.one;
        var ps = d.GetComponent<ParticleSystem>();
        if (ps == null) return;
        var ana = ps.main;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
        ana.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.4f, 0.38f, 0.85f), new Color(0.56f, 0.54f, 0.5f, 0.7f));
        ana.maxParticles = 160;
        ana.prewarm = true;
        var em = ps.emission; em.rateOverTime = 12f;
        var sekil = ps.shape; sekil.enabled = true; sekil.shapeType = ParticleSystemShapeType.Cone; sekil.angle = 8f; sekil.radius = 0.6f;
        sekil.rotation = new Vector3(-90f, 0f, 0f);
        var buyu = ps.sizeOverLifetime; buyu.enabled = true;
        buyu.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.6f)));
        var don = ps.rotationOverLifetime; don.enabled = true; don.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        var sayfa = ps.textureSheetAnimation; sayfa.enabled = false;
        var renk = ps.colorOverLifetime; renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.78f, 0.76f, 0.73f), 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        renk.color = new ParticleSystem.MinMaxGradient(g);
        var hiz = ps.velocityOverLifetime; hiz.enabled = true; hiz.space = ParticleSystemSimulationSpace.World;
        hiz.x = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); hiz.y = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); hiz.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var gurultu = ps.noise; gurultu.enabled = true; gurultu.strength = 0.3f; gurultu.frequency = 0.3f; gurultu.scrollSpeed = 0.15f; gurultu.quality = ParticleSystemNoiseQuality.Medium;
        var carp = ps.collision; carp.enabled = false;
        var koyu = AssetDatabase.LoadAssetAtPath<Material>(AtmMat + "/Duman_Koyu.mat");
        var pr = d.GetComponent<ParticleSystemRenderer>();
        if (koyu != null && pr != null) pr.sharedMaterial = koyu;
        if (pr != null) { pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; }
        PrefabUtility.RecordPrefabInstancePropertyModifications(d.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
        if (pr != null) PrefabUtility.RecordPrefabInstancePropertyModifications(pr);
    }

    // YananPencereler'in sehir surumu: z araligi yok, her cephede en fazla bir
    static void SehirPencereIsiklari(Transform grp)
    {
        var adaylar = pencereler.Where(w => w.p.y > 4f && w.p.y < 15f).OrderBy(_ => rnd.Next()).ToList();
        var kullanilan = new HashSet<string>();
        int i = 0;
        foreach (var w in adaylar)
        {
            if (i >= 9) break;
            string anahtar = Mathf.RoundToInt(w.p.x / 12f) + "_" + Mathf.RoundToInt(w.p.z / 12f);
            if (!kullanilan.Add(anahtar)) continue;
            foreach (var mr in w.go.GetComponentsInChildren<MeshRenderer>())
                mr.sharedMaterials = mr.sharedMaterials.Select(x => x == mCam || x == mCamKirik ? mCamAydinlik : x).ToArray();
            var q = DuvarKarosu("Pencere_Isik_" + (i + 1), w.p - w.n * 0.4f, w.n, new Vector2(w.g * 0.95f, w.h * 0.95f), mPencereIsik[i % 3], grp);
            var sl = q.AddComponent<SokakLambasi>();
            sl.parlayanlar = new[] { q.GetComponent<MeshRenderer>() };
            sl.parlayanSira = new[] { 0 };
            sl.parlamaRengi = new Color(1f, 0.85f, 0.7f);
            sl.parlamaGucu = 1.7f;
            sl.yanmaEsigi = 0.35f;
            if (i < 3)
            {
                var lg = new GameObject("Pencere_Isigi");
                lg.transform.SetParent(q.transform, true);
                lg.transform.position = w.p + w.n * 0.25f;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 5.5f; l.intensity = 2.2f; l.color = new Color(1f, 0.66f, 0.38f); l.shadows = LightShadows.None;
                sl.isiklar = new[] { l };
            }
            else sl.isiklar = new Light[0];
            i++;
        }
        L("Yanan pencere: " + i);
    }

    // ---------------------------------------------------------------- cephe yuzey carpistiricisi
    // Cephe modulleri carpistiricisizdi: kurşun, 0.6 m arkadaki bina kutlesine carpiyor, kivilcim / toz / kursun izi duvarin
    // ICINDE kaliyordu (gorunmuyordu). Cephe duzleminin hemen arkasina ince bir kutu: isabet gorunen yuzeyde olur.
    // Acik odali binalar (zombi cikisi) atlanir: kapi acikligini kapatmasin. Kapi / pencere aciklari da vurulabilir sayilir (cam).
    public static int CepheYuzeyKolaylariEkle(Transform binalar)
    {
        int adet = 0;
        foreach (Transform bina in binalar)
        {
            var cephe = bina.Find("Cephe");
            if (cephe == null || cephe.Find("Cephe_YuzeyKolayi") != null) continue;
            if (bina.Find(bina.name + "_Oda_Zemin") != null) continue;
            float x0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            var merdiven = cephe.Find("YanginMerdiveni");
            foreach (var r in cephe.GetComponentsInChildren<Renderer>())
            {
                if (merdiven != null && r.transform.IsChildOf(merdiven)) continue;
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? wb.min.x : wb.max.x, (i & 2) == 0 ? wb.min.y : wb.max.y, (i & 4) == 0 ? wb.min.z : wb.max.z);
                    Vector3 l = cephe.InverseTransformPoint(c);
                    x0 = Mathf.Min(x0, l.x); x1 = Mathf.Max(x1, l.x); y1 = Mathf.Max(y1, l.y);
                }
            }
            if (x1 <= x0 || y1 <= 0f) continue;
            var go = new GameObject("Cephe_YuzeyKolayi");
            go.transform.SetParent(cephe, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3((x0 + x1) * 0.5f, y1 * 0.5f, 0.04f);
            bc.size = new Vector3(x1 - x0, y1, 0.08f);
            adet++;
        }
        return adet;
    }

    [MenuItem("Oyun/Karantina Sokagi/3 - Cephe yuzey carpistiricilari (kursun izi)")]
    public static void KarantinaCepheKolaylari()
    {
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        var kok = KokNesne("KarantinaSokagi_Cevre");
        var binalar = kok != null ? kok.transform.Find("Binalar") : null;
        int adet = binalar != null ? CepheYuzeyKolaylariEkle(binalar) : -1;
        Debug.Log("[Karantina] cephe yuzey carpistiricisi eklenen bina: " + adet);
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
    }

    public static void KarantinaCepheKolaylariBatch()
    {
        try { KarantinaCepheKolaylari(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogError(e); EditorApplication.Exit(2); }
    }

    // ---------------------------------------------------------------- araclar
    static void SehirAraclariEskit()
    {
        var araclar = new List<GameObject>();
        foreach (string onEk in new[] { "Car_", "Bus_", "Taxi", "Police_car" })
            foreach (var t in Object.FindObjectsOfType<Transform>(true))
                if (t.name.StartsWith(onEk) && t.parent != null && !t.IsChildOf(cevre) && t.GetComponentsInChildren<MeshRenderer>(true).Length > 0 && !araclar.Contains(t.gameObject))
                    araclar.Add(t.gameObject);
        var gaz = SahneNesneleri("Gas_station_A");
        var degisen = new Dictionary<Material, Material>();
        int adet = 0;
        foreach (var go in araclar.Concat(gaz))
        {
            bool benzinlik = gaz.Contains(go);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = mr.sharedMaterials;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (ms[k] == null) continue;
                    var org = OrijinalMalzeme(ms[k]);   // onceki calistirmada eskitilmisse orijinalinden yeniden uret (ust uste carpilmasin)
                    if (!degisen.TryGetValue(org, out var yeni)) { yeni = Eskimis(org, benzinlik); degisen[org] = yeni; }
                    ms[k] = yeni;
                }
                mr.sharedMaterials = ms;
            }
            adet++;
            // altinda yag / kir lekesi
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0 && !benzinlik)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float zy = SY(b.center.x, b.center.z);
                Karo("Arac_Leke", new Vector3(b.center.x, zy + 0.013f, b.center.z), new Vector2(b.size.x * 1.15f, b.size.z * 1.1f), 0f, mLeke, grpYama);
            }
        }
        L("Eskitilen arac / benzinlik: " + adet + " nesne, " + degisen.Count + " malzeme");
    }

    static Material OrijinalMalzeme(Material m)
    {
        string n = m.name;
        if (!n.EndsWith("_Eskimis") && !n.EndsWith("_BenzinlikEskimis")) return m;
        string temiz = n.Replace("_BenzinlikEskimis", "").Replace("_Eskimis", "");
        string yol = AssetDatabase.FindAssets(temiz + " t:Material").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == temiz && !p.StartsWith(SehirMatKlasor));
        return yol != null ? AssetDatabase.LoadAssetAtPath<Material>(yol) : m;
    }

    // parlak oyuncak renkleri: mat, kirli, soluk (renk carpani + dusuk parlaklik); orijinal malzeme degismez
    static Material Eskimis(Material m, bool benzinlik)
    {
        string yol = SehirMatKlasor + "/" + m.name + (benzinlik ? "_BenzinlikEskimis" : "_Eskimis") + ".mat";
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null) { k = new Material(m); AssetDatabase.CreateAsset(k, yol); }
        else k.CopyPropertiesFromMaterial(m);
        Color carpan = benzinlik ? new Color(0.62f, 0.58f, 0.55f, 1f) : new Color(0.50f, 0.47f, 0.43f, 1f);
        foreach (string ad in new[] { "_BaseColor", "_Color" })
            if (m.HasProperty(ad)) { Color c = m.GetColor(ad); k.SetColor(ad, new Color(c.r * carpan.r, c.g * carpan.g, c.b * carpan.b, c.a)); }
        foreach (string ad in new[] { "_Smoothness", "_Glossiness" }) if (m.HasProperty(ad)) k.SetFloat(ad, 0.18f);
        if (m.HasProperty("_Metallic")) k.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(k);
        return k;
    }

    // ---------------------------------------------------------------- baslangic ussu
    static void SehirBaslangicUssu()
    {
        var grp = Alt("BaslangicUssu", grpEsya);
        float bx = SehirOyuncuBaslangic.x, bz = SehirOyuncuBaslangic.z;
        // on siper (ortada 3.4 m'lik gecit) ve yan kanatlar
        Siper("Sehir_Siper_On_Bati", SZ(bx - 5.5f, bz + 4.0f), SZ(bx - 1.7f, bz + 3.4f), 4, grp);
        Siper("Sehir_Siper_On_Dogu", SZ(bx + 1.7f, bz + 3.4f), SZ(bx + 5.5f, bz + 4.0f), 4, grp);
        Siper("Sehir_Siper_Yan_Bati", SZ(bx - 6.2f, bz + 1.5f), SZ(bx - 6.0f, bz - 1.8f), 3, grp);
        Siper("Sehir_Siper_Yan_Dogu", SZ(bx + 6.0f, bz - 1.8f), SZ(bx + 6.2f, bz + 1.5f), 3, grp);
        // ikmal: askeri sandiklar + cephane kutulari
        var s1 = Esya("wooden_military_crate", SZ(bx - 3.2f, bz - 2.4f), 8f, grp);
        var s2 = Esya("old_military_crate", SZ(bx + 3.0f, bz - 2.6f), -10f, grp, AskeriSandikA);
        Esya("old_military_crate", SZ(bx + 4.2f, bz - 1.6f), 12f, grp, AskeriSandikB);
        if (s1 != null) { Esya("ammo_box", new Vector3(bx - 3.4f, Ust(s1), bz - 2.4f), 80f, grp, null, 1f, false); Esya("ammo_box", new Vector3(bx - 2.95f, Ust(s1), bz - 2.3f), 95f, grp, null, 1f, false); }
        if (s2 != null) Esya("ammo_box", new Vector3(bx + 3.1f, Ust(s2), bz - 2.6f), 10f, grp, null, 1f, false);
        Esya("wooden_military_crate", SZ(bx - 4.6f, bz - 0.4f), 90f, grp);
        // varil atesi (isinmak icin) ve arkada park etmis arac
        var soba = Esya("barrel_stove", SZ(bx + 0.4f, bz - 3.0f), 0f, grp);
        if (soba != null) atesYerleri.Add(soba.transform.position + Vector3.up * 0.86f);
        SKoy("arac", bx - 11f, bz + 1f, 100f);
        Esya("Barrel_02", SZ(bx + 5.2f, bz - 3.6f), 0f, grp);
        // on hatta dagilmis barikatlar (dogrudan hucumu kirar)
        foreach (var (x, z, yaw) in new[] { (-9f, 11f, 18f), (-2f, 13f, -12f), (4f, 12f, 80f), (11f, 10.5f, -20f), (18f, 12f, 8f) })
            SKoy("bariyer", bx + x, bz + z, yaw);
        // sokak lambalari (gece oyuncunun ussu aydinlik)
        foreach (var (x, z, yaw) in new[] { (-7f, 0.5f, 90f), (7f, 0.5f, -90f) })
        {
            var p = SZ(bx + x, bz + z);
            if (!Bos(p, 0.3f)) continue;
            var lamba = Esya("street_lamp_01", p, yaw, grpIsik);
            if (lamba == null) continue;
            var bc = lamba.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = new Vector3(0.3f, bc.size.y, 0.3f); bc.center = new Vector3(0, bc.size.y * 0.5f, 0); }
            LambaYap(lamba, 14f, 20f, new Color(1f, 0.77f, 0.5f), false, LightType.Point, false);
        }
        // tabela: oyuncunun sag onunde, gelenlere (kuzeye) degil oyuncuya bakar ama gorusu kapatmaz
        Tabela("Sehir_Tabela_Karantina", mTabela["tabela_karantina"], SZ(bx + 9.5f, bz + 2.5f), (Vector3.back + Vector3.left * 0.6f).normalized, new Vector2(1.35f, 0.84f), 1.15f, grp);
        L("Baslangic ussu: " + SehirOyuncuBaslangic.ToString("F1") + " (kuzeye bakar)");
    }

    // jenerator cukurlari: yan korumalar + esya
    static void SehirNooklari()
    {
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm == null) return;
        var grp = Alt("JeneratorKorumalari", grpEsya);
        foreach (var ap in gm.EnemyAttackPoint.Where(a => a != null))
        {
            Vector3 p = ap.transform.position; p.y = SY(p.x, p.z);
            float s = p.x < 0f ? 1f : -1f;   // duvara yakin yan: merkeze dogru degil, disariya
            // onden gelen zombilere acik koridor: iki yanda alcak siper, 7 m onde
            Siper("Sehir_Siper_Jen_" + (p.x < 0 ? "Bati" : "Dogu") + "_A", SZ(p.x - 3.4f, p.z + 6.5f), SZ(p.x - 2.0f, p.z + 8.4f), 3, grp);
            Siper("Sehir_Siper_Jen_" + (p.x < 0 ? "Bati" : "Dogu") + "_B", SZ(p.x + 2.0f, p.z + 8.4f), SZ(p.x + 3.4f, p.z + 6.5f), 3, grp);
            foreach (var (dx, dz, tur) in new[] { (2.8f, 3.0f, "varil"), (-3.2f, 2.0f, "bidon"), (3.6f, 4.4f, "tup"), (-2.6f, 4.8f, "sandik"), (-3.8f, 3.6f, "karton"), (4.4f, 2.0f, "varil") })
                SKoy(tur, p.x + dx, p.z + dz, R(0, 360));

            // jeneratorun arkasindaki (guney) duvara projektor: gece jeneratoru ve onundeki zombileri aydinlatir
            const float duvarZ = -79.55f;
            Vector3 mp = new Vector3(p.x, SY(p.x, duvarZ + 1f) + 5.2f, duvarZ);
            var g = DuvaraAs("security_light", mp, Vector3.forward, null, 1.6f, grpIsik);
            if (g != null)
            {
                var lg = new GameObject("Projektor_Isik");
                lg.transform.SetParent(g.transform, false);
                lg.transform.position = mp + Vector3.forward * 0.45f + Vector3.down * 0.35f;
                lg.transform.rotation = Quaternion.LookRotation(new Vector3(p.x, p.y + 0.6f, p.z + 3f) - lg.transform.position);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Spot; l.range = 34f; l.spotAngle = 72f; l.innerSpotAngle = 30f;
                l.intensity = 160f; l.color = new Color(0.93f, 0.95f, 1f);
                l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                var sl = g.AddComponent<SokakLambasi>();
                sl.isiklar = new[] { l };
                sl.yanmaEsigi = 0.3f;
                AmpulBagla(g, sl);
            }
        }
    }

    // sokak aydinlatmasi: haritanin kendi park lambalari (zayif, hep yanik) gece yanan guclu isiklara cevrilir; ring / plaza / kuzey
    // yolu boyunca yeni sokak lambalari eklenir
    static void SehirLambalari()
    {
        int eski = 0;
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (!t.name.StartsWith("ParkLamp") || t.IsChildOf(cevre)) continue;
            var isiklar = t.GetComponentsInChildren<Light>(true).Where(l => l.range > 1f).ToArray();
            if (isiklar.Length == 0 || t.GetComponent<SokakLambasi>() != null) continue;
            foreach (var l in isiklar) { l.intensity = 12f; l.range = 14f; l.shadows = LightShadows.None; }
            var sl = t.gameObject.AddComponent<SokakLambasi>();
            sl.isiklar = isiklar;
            sl.yanmaEsigi = 0.4f;
            sl.parlayanlar = new Renderer[0]; sl.parlayanSira = new int[0]; sl.parlamaGucu = 0f;
            eski++;
        }
        int yeni = 0;
        foreach (var (x, z, yaw) in new[] {
            (-18f, -59.5f, 0f), (-34f, -59.5f, 0f), (30f, -59.5f, 0f), (46f, -59.5f, 0f),
            (-20f, 72.3f, 180f), (0f, 72.3f, 180f), (20f, 72.3f, 180f), (40f, 72.3f, 180f),
            (-51.2f, -40f, 90f), (-51.2f, -10f, 90f), (-51.2f, 20f, 90f), (84.1f, -40f, -90f), (84.1f, -5f, -90f), (84.1f, 25f, -90f) })
        {
            var p = SZ(x, z);
            if (!Bos(p, 0.3f)) continue;
            var lamba = Esya("street_lamp_01", p, yaw, grpIsik);
            if (lamba == null) continue;
            var bc = lamba.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = new Vector3(0.3f, bc.size.y, 0.3f); bc.center = new Vector3(0, bc.size.y * 0.5f, 0); }
            LambaYap(lamba, 14f, 20f, new Color(1f, 0.77f, 0.5f), yeni == 5, LightType.Point, false);
            yeni++;
        }
        L("Lamba: " + eski + " park lambasi gece yanar, " + yeni + " yeni sokak lambasi");
    }

    // ---------------------------------------------------------------- esya kumeleri
    static void SehirKumeleri()
    {
        // otopark (ic alan) - dagilmis barikat + esya kumeleri, terk edilmis araclar
        var otopark = new (float x0, float x1, float z0, float z1)[] { (-26f, -6f, -42f, 20f), (-4f, 4f, -42f, -22f), (30f, 62f, -42f, 20f), (-4f, 12f, 4f, 20f), (24f, 30f, -42f, 20f) };
        int kume = 0;
        for (int i = 0; i < 70 && kume < 22; i++)
        {
            var a = Sec(otopark);
            float x = R(a.x0, a.x1), z = R(a.z0, a.z1);
            if (!Bos(SZ(x, z), 1.5f)) continue;
            SKume(x, z, Sans(0.5f) ? "bariyer" : null, Ri(3, 7), 3.2f);
            kume++;
        }
        // yarim kalmis arac bariyeri (terk edilmis arabalar)
        int araba = 0;
        for (int i = 0; i < 60 && araba < 9; i++)
        {
            float x = R(-24f, 60f), z = R(-40f, 18f);
            var g = SKoy("arac", x, z, R(0, 360));
            if (g != null) araba++;
        }
        // halka yolu + plaza: kenarlarda daha seyrek kumeler
        var halka = new (float x0, float x1, float z0, float z1)[] { (-44f, -30f, -50f, 30f), (70f, 80f, -50f, 30f), (-40f, 80f, -56f, -48f), (-30f, 70f, 28f, 34f), (14f, 24f, 36f, 62f) };
        int h = 0;
        for (int i = 0; i < 70 && h < 18; i++)
        {
            var a = Sec(halka);
            float x = R(a.x0, a.x1), z = R(a.z0, a.z1);
            if (!Bos(SZ(x, z), 1.2f)) continue;
            SKume(x, z, Sans(0.25f) ? "bariyer" : null, Ri(2, 5), 2.6f);
            h++;
        }
        // kuzey yol: zombi cikis agzi cevresinde barikat kalintilari
        foreach (var (x, z, yaw) in new[] { (-10f, 61f, 80f), (-16f, 69f, 10f), (30f, 61f, 95f), (38f, 69f, -12f), (6f, 66f, 100f), (22f, 54f, 0f) })
            SKoy("bariyer", x, z, yaw);
        // plaza koselerinde cop kutulari
        foreach (var (x, z) in new[] { (-50f, -45f), (-50f, 5f), (84f, -45f), (84f, 10f), (-35f, 72f), (20f, 72f), (62f, 70f), (-45f, 60f) })
            SKume(x, z, null, Ri(2, 4), 2.2f);
        L("Esya: " + grpEsya.GetComponentsInChildren<YuzeySesi>().Length + " yuzey-sesli nesne, dinamik " + grpDinamik.childCount);
    }

    // ---------------------------------------------------------------- bitkiler
    static void SehirBitkileri()
    {
        int adet = 0;
        // cephe diplerinde
        foreach (var c in sehirCepheler)
        {
            Vector3 yan = Vector3.Cross(Vector3.up, c.n).normalized;
            for (float t = R(0, 2); t < c.boy; t += R(1.4f, 3.8f))
            {
                if (!Sans(0.55f)) continue;
                Vector3 p = c.p + yan * (t - c.boy * 0.5f) + c.n * R(0.25f, 0.7f);
                p.y = SY(p.x, p.z);
                Bitki(p); adet++;
            }
        }
        // asfalt catlaklari ve kaldirim araliklari
        for (int i = 0; i < 90; i++)
        {
            float x = R(-50f, 84f), z = R(-62f, 72f);
            var p = SZ(x, z);
            if (!Bos(p, 0.3f)) continue;
            Esya("weed_plant_02", p, R(0, 360), grpBitki, new[] { Sec(Yabani) }, R(2.2f, 3.4f), false, false, 0, false);
            adet++;
        }
        // bakimsiz cim yamalari (Park_Center cimlikleri) ve calilar
        foreach (var (cx, cz) in new[] { (-50f, -74f), (9f, -73f), (52f, -72f) })
            for (int i = 0; i < 26; i++)
            {
                var p = SZ(cx + R(-11f, 11f), cz + R(-5f, 5f));
                if (!Bos(p, 0.3f)) continue;
                Bitki(p); adet++;
            }
        foreach (var (x, z) in new[] { (-52f, -62f), (-8f, 50f), (84f, -52f), (84f, 56f), (-30f, 70f), (60f, 70f), (-40f, 44f), (18f, -62f), (-20f, -62f) })
        {
            var p = SZ(x, z);
            if (!Bos(p, 0.5f)) continue;
            Esya("shrub_02", p, R(0, 360), grpBitki, new[] { Sec(Calilar) }, R(0.8f, 1.15f), false, false, 0, true, default, 0.1f);
            adet++;
        }
        L("Bitki: " + adet);
    }

    // ---------------------------------------------------------------- yer yamalari
    static void SehirYamalari()
    {
        var yama = Alt("Yamalar_Zemin", grpYama);
        var alanlar = new (float x0, float x1, float z0, float z1)[] {
            (-26f, 62f, -42f, 20f), (-46f, 82f, -56f, 34f), (-52f, 85f, -66f, 73f) };
        int say = 0;
        void Yamala(Material m, int adet, float s0, float s1, float yOfs, string ad)
        {
            for (int i = 0; i < adet; i++)
            {
                var a = Sec(alanlar);
                float x = R(a.x0, a.x1), z = R(a.z0, a.z1);
                float s = R(s0, s1);
                Karo(ad, new Vector3(x, SY(x, z) + yOfs + (say++ % 200) * 0.00004f, z), new Vector2(s, s * R(0.6f, 1.15f)), R(0, 360), m, yama);
            }
        }
        Yamala(mMolozYama, 55, 1.4f, 3.8f, 0.009f, "Moloz");
        Yamala(mYaprakYama, 45, 1.0f, 3.0f, 0.010f, "Yaprak");
        Yamala(mLeke, 38, 0.9f, 2.6f, 0.012f, "Leke");
        L("Yer yamasi: " + say);
    }

    // ---------------------------------------------------------------- atesler / dumanli arac
    static void SehirAtesleri()
    {
        // yanmis arac + duman sutunu (otoparkin ortasi, oyuncunun goruş hattinda ama yolu kesmeden)
        for (int i = 0; i < 30 && yanacakArac == null; i++)
            yanacakArac = SKoy("arac", R(24f, 52f), R(-30f, 10f), R(0, 360));
        if (yanacakArac != null) SehirYanmisArac(Alt("YanmisArac", grpEsya));
        foreach (var (x, z) in new[] { (-36f, -30f), (74f, -12f), (-12f, 56f) })
        {
            var p = SZ(x, z);
            if (!Bos(p, 0.5f)) continue;
            Esya("barrel_stove", p, R(0, 360), grpEsya);
            atesYerleri.Add(p + Vector3.up * 0.86f);
        }
        var alevPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab");
        foreach (var a in atesYerleri)
        {
            if (alevPf != null)
            {
                var alev = (GameObject)PrefabUtility.InstantiatePrefab(alevPf);
                alev.transform.SetParent(grpIsik, false);
                alev.transform.position = a + Vector3.down * 0.06f;
                alev.transform.localScale = Vector3.one * 0.34f;
                var ps = alev.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var sekil = ps.shape; sekil.radius = 0.25f;
                    var ana = ps.main; ana.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
                }
            }
            var lg = new GameObject("Ates_Isik");
            lg.transform.SetParent(grpIsik, false);
            lg.transform.position = a + Vector3.up * 0.55f;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.range = 11f; l.intensity = 6f; l.color = new Color(1f, 0.55f, 0.22f);
            l.shadows = LightShadows.None;
            var ai = lg.AddComponent<AtesIsigi>();
            ai.temelYogunluk = 6f; ai.oynama = 2f;
        }
        L("Ates: " + atesYerleri.Count + ", yanmis arac " + (yanacakArac != null ? yanacakArac.transform.position.ToString("F1") : "yok"));
    }

    // ---------------------------------------------------------------- atmosfer (Karantina ile ayni hava, ayri profiller)
    static void SehirAtmosferi()
    {
        var gokGunduz = GunduzGokMalzemesi(UretilenMat + "/Gokyuzu_Gunduz.mat");
        var gokGece = GokMalzemesi(UretilenMat + "/Gokyuzu_Gece.mat", "kloppenheim_07_puresky", 0.45f);   // mGeceKup'u da doldurur
        var kupGunduz = AssetDatabase.LoadAssetAtPath<Cubemap>(UretilenMat + "/Gokyuzu_Gunduz_Yansima.cubemap");
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null)
        {
            gg.gunduzSkybox = gokGunduz; gg.aksamSkybox = gokGece;
            gg.gunduzYogunluk = 1.35f; gg.geceYogunluk = 0.22f;
            gg.gunduzIsigiRengi = new Color(1f, 0.92f, 0.80f); gg.ufukIsigiRengi = new Color(1f, 0.58f, 0.32f); gg.geceIsigiRengi = new Color(0.42f, 0.5f, 0.78f);
            gg.gunduzAmbient = new Color(0.60f, 0.63f, 0.70f); gg.geceAmbient = new Color(0.30f, 0.34f, 0.47f);
            gg.gunduzFog = new Color(0.66f, 0.64f, 0.60f); gg.geceFog = new Color(0.055f, 0.07f, 0.10f);
            gg.gunduzFogYog = 0.0085f; gg.geceFogYog = 0.015f;
            gg.gunduzParlaklik = 1f; gg.aksamParlaklik = 1f;
            var ou = gg.GetComponent<OrtamIsigiUyumu>() ?? gg.gameObject.AddComponent<OrtamIsigiUyumu>();
            ou.gunduzYansima = kupGunduz; ou.geceYansima = mGeceKup;
            EditorUtility.SetDirty(ou);
            var gs = gg.GetComponent<GokyuzuGunesi>() ?? gg.gameObject.AddComponent<GokyuzuGunesi>();
            gs.gunes = gg.gunes;
            EditorUtility.SetDirty(gs);
            EditorUtility.SetDirty(gg);
        }
        else L("UYARI: GeceGunduzSistemi yok");

        RenderSettings.skybox = gokGunduz;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.66f, 0.64f, 0.60f);
        RenderSettings.fogDensity = 0.0085f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        var amb = new Color(0.60f, 0.63f, 0.70f);
        RenderSettings.ambientSkyColor = amb * 1.15f; RenderSettings.ambientEquatorColor = amb * 0.85f; RenderSettings.ambientGroundColor = amb * 0.5f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = kupGunduz;
        var gunes = gg != null ? gg.gunes : Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (gunes != null)
        {
            RenderSettings.sun = gunes;
            gunes.transform.rotation = Quaternion.Euler(52f, 160f, 0f);
            gunes.intensity = 1.35f; gunes.color = new Color(1f, 0.92f, 0.80f); gunes.shadows = LightShadows.Soft;
        }
        SehirKul();

        // post-processing profilleri (Karantina'nin dosyalarina dokunmadan, bu haritaya ozel)
        string pYol = SehirSahneKlasor + "/Sehir_Atmosfer.asset";
        AssetDatabase.DeleteAsset(pYol);
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profil, pYol);
        var tm = profil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = profil.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.3f); ca.contrast.Override(12f); ca.saturation.Override(-12f); ca.colorFilter.Override(new Color(1f, 0.98f, 0.95f));
        var wb = profil.Add<WhiteBalance>(true); wb.temperature.Override(2f); wb.tint.Override(1f);
        var bl = profil.Add<Bloom>(true); bl.threshold.Override(1.1f); bl.intensity.Override(0.35f); bl.scatter.Override(0.6f);
        var vg = profil.Add<Vignette>(true); vg.intensity.Override(0.26f); vg.smoothness.Override(0.45f);
        var fg = profil.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.15f); fg.response.Override(0.8f);
        foreach (var bilesen in profil.components) AssetDatabase.AddObjectToAsset(bilesen, profil);
        EditorUtility.SetDirty(profil);
        var vgo = new GameObject("Sehir_Atmosfer");
        vgo.transform.SetParent(cevre, false);
        var vol = vgo.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 1f; vol.sharedProfile = profil;

        string gYol = SehirSahneKlasor + "/Sehir_GeceAtmosfer.asset";
        AssetDatabase.DeleteAsset(gYol);
        var gece = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(gece, gYol);
        var gca = gece.Add<ColorAdjustments>(true);
        gca.postExposure.Override(1.15f); gca.contrast.Override(6f); gca.saturation.Override(-36f); gca.colorFilter.Override(new Color(0.84f, 0.91f, 1f));
        var gwb = gece.Add<WhiteBalance>(true); gwb.temperature.Override(-16f); gwb.tint.Override(4f);
        var gbl = gece.Add<Bloom>(true); gbl.threshold.Override(0.85f); gbl.intensity.Override(0.65f); gbl.scatter.Override(0.68f);
        var gvg = gece.Add<Vignette>(true); gvg.intensity.Override(0.34f); gvg.smoothness.Override(0.5f);
        foreach (var bilesen in gece.components) AssetDatabase.AddObjectToAsset(bilesen, gece);
        EditorUtility.SetDirty(gece);
        var ggo = new GameObject("Sehir_GeceAtmosfer");
        ggo.transform.SetParent(cevre, false);
        var gvol = ggo.AddComponent<Volume>();
        gvol.isGlobal = true; gvol.priority = 2f; gvol.weight = 0f; gvol.sharedProfile = gece;
        ggo.AddComponent<GeceAtmosferi>();

        foreach (var cam in Object.FindObjectsOfType<Camera>(true))
        {
            if (!cam.CompareTag("MainCamera")) continue;
            var ek = cam.GetUniversalAdditionalCameraData();
            ek.renderPostProcessing = true;
            EditorUtility.SetDirty(ek);
        }
        L("Atmosfer: Karantina gokyuzu / isik / sis / post-processing (Sehir_Atmosfer, Sehir_GeceAtmosfer)");
    }

    // havada kul / toz (Kul.mat Karantina'dan; yeniden olusturulmaz)
    static void SehirKul()
    {
        var kam = Object.FindObjectsOfType<Camera>(true).FirstOrDefault(c => c.CompareTag("MainCamera"));
        var mat = AssetDatabase.LoadAssetAtPath<Material>(AtmMat + "/Kul.mat");
        if (kam == null || mat == null) { L("UYARI: kul icin kamera / malzeme yok"); return; }
        var eski = kam.transform.Find("Kul_Zerrecikleri");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        var go = new GameObject("Kul_Zerrecikleri");
        go.transform.SetParent(kam.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var ana = ps.main;
        ana.loop = true; ana.prewarm = true;
        ana.simulationSpace = ParticleSystemSimulationSpace.World; ana.scalingMode = ParticleSystemScalingMode.Local;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f); ana.startSpeed = 0f;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.032f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.82f, 0.8f, 0.76f, 0.75f), new Color(0.55f, 0.53f, 0.5f, 0.55f));
        ana.maxParticles = 600;
        var em = ps.emission; em.rateOverTime = 40f;
        var sekil = ps.shape; sekil.enabled = true; sekil.shapeType = ParticleSystemShapeType.Box; sekil.scale = new Vector3(26f, 9f, 26f); sekil.position = new Vector3(0f, 1.5f, 4f);
        var hiz = ps.velocityOverLifetime; hiz.enabled = true; hiz.space = ParticleSystemSimulationSpace.World;
        hiz.x = new ParticleSystem.MinMaxCurve(0.2f, 0.55f); hiz.y = new ParticleSystem.MinMaxCurve(-0.16f, -0.04f); hiz.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        var gurultu = ps.noise; gurultu.enabled = true; gurultu.strength = 0.25f; gurultu.frequency = 0.35f; gurultu.scrollSpeed = 0.1f; gurultu.quality = ParticleSystemNoiseQuality.Low;
        var renk = ps.colorOverLifetime; renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        renk.color = new ParticleSystem.MinMaxGradient(g);
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Billboard; pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; pr.minParticleSize = 0f; pr.maxParticleSize = 0.012f;
    }

    // ---------------------------------------------------------------- oyun noktalari
    static void SehirOyunNoktalari()
    {
        // oyuncu: yeni baslangic noktasi + gercekci hizlar (Karantina ile ayni 5.5 / 9 m/s)
        var cc = Object.FindObjectsOfType<CharacterController>().FirstOrDefault(c => c.GetComponent<Dusman>() == null && c.GetComponentInParent<Dusman>() == null);
        if (cc != null)
        {
            var kok = cc.transform.root;
            Vector3 s = cc.transform.lossyScale;
            float alt = cc.transform.position.y + cc.center.y * s.y - cc.height * 0.5f * s.y;
            Vector3 hedef = new Vector3(SehirOyuncuBaslangic.x, SY(SehirOyuncuBaslangic.x, SehirOyuncuBaslangic.z) + 0.08f, SehirOyuncuBaslangic.z);
            kok.position += new Vector3(hedef.x - cc.transform.position.x, hedef.y - alt, hedef.z - cc.transform.position.z);
            cc.transform.rotation = Quaternion.identity;
            L("Oyuncu: " + kok.name + " -> " + cc.transform.position.ToString("F2") + " (kuzeye bakar)");
        }
        else L("UYARI: oyuncu CharacterController yok");
        OyuncuAyarlari();   // 5.5 / 9 m/s, ayak sesi, el feneri

        // kutu noktalari: yeni nesnelerin icine dustuyse en yakin bos yere
        foreach (var kokAd in new[] { "MermiYerleri", "HealBoxPoint", "GranatePoint" })
        {
            var k = KokNesne(kokAd);
            if (k == null) continue;
            foreach (Transform c in k.transform)
            {
                Vector3 p = c.position;
                float ofset = p.y - SY(p.x, p.z);
                if (Bos(new Vector3(p.x, p.y - ofset, p.z), 0.55f)) continue;
                bool bulundu = false;
                for (float r = 1.2f; r <= 10f && !bulundu; r += 1.2f)
                    for (int a = 0; a < 16 && !bulundu; a++)
                    {
                        float x = p.x + Mathf.Cos(a * Mathf.PI / 8f) * r, z = p.z + Mathf.Sin(a * Mathf.PI / 8f) * r;
                        var q = SZ(x, z);
                        if (!Bos(q, 0.55f)) continue;
                        c.position = new Vector3(x, q.y + ofset, z);
                        L($"Kutu noktasi {kokAd}/{c.name}: {p.ToString("F1")} -> {c.position.ToString("F1")}");
                        bulundu = true;
                    }
                if (!bulundu) L("UYARI: kutu noktasi bos yer bulamadi: " + kokAd + "/" + c.name + " " + p.ToString("F1"));
            }
        }
    }

    // ---------------------------------------------------------------- NavMesh
    static void SehirNavigasyon()
    {
        // yalniz carpistiricili (engel / bina) nesneler pisirmeye girer; yamalar, bitkiler, tabela karolari girmez
        int bayrakli = 0;
        foreach (var mr in cevre.GetComponentsInChildren<MeshRenderer>(true))
        {
            var go = mr.gameObject;
            if (go.transform.IsChildOf(grpDinamik) || go.transform.IsChildOf(grpBitki) || go.transform.IsChildOf(grpYama)) continue;
            var col = go.GetComponentInParent<Collider>();
            if (col == null || col.isTrigger || !col.transform.IsChildOf(cevre)) continue;
            var f = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go, f | StaticEditorFlags.NavigationStatic);
            if (go.name.Contains("Kutle") || go.name.StartsWith("Blok_")) GameObjectUtility.SetNavMeshArea(go, 1);   // catilar yurunmez
            bayrakli++;
        }
        L("NavMesh'e giren nesne: " + bayrakli);
        Physics.SyncTransforms();
#pragma warning disable 618
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
#pragma warning restore 618
        var tri = NavMesh.CalculateTriangulation();
        L("NavMesh: " + tri.vertices.Length + " kose, " + tri.indices.Length / 3 + " ucgen");

        // dogma -> saldiri noktasi yollari
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm == null) return;
        foreach (var sp in gm.EnemySpawnPoint)
            foreach (var ap in gm.EnemyAttackPoint)
            {
                NavMesh.SamplePosition(sp.transform.position, out NavMeshHit sh, 10f, NavMesh.AllAreas);
                NavMesh.SamplePosition(ap.transform.position, out NavMeshHit ah, 10f, NavMesh.AllAreas);
                var yol = new NavMeshPath();
                NavMesh.CalculatePath(sh.position, ah.position, NavMesh.AllAreas, yol);
                float u = 0f; for (int i = 1; i < yol.corners.Length; i++) u += Vector3.Distance(yol.corners[i - 1], yol.corners[i]);
                L($"Yol {sp.name} -> {ap.name}: {yol.status} uzunluk {u:F0} m, hedefe {Vector3.Distance(ah.position, ap.transform.position):F1} m");
                if (yol.status != NavMeshPathStatus.PathComplete) L("UYARI: yol TAM DEGIL");
            }
    }

    static void SehirSesleri()
    {
        var kok = new GameObject("Sehir_Sesler");
        kok.transform.SetParent(cevre, false);
        var ortam = kok.AddComponent<OrtamSesleri>();
        ortam.gunduzRuzgar = YatakSesi(kok, "Ruzgar_Gunduz", SahneSesi("ruzgar_gunduz"));
        ortam.geceRuzgar = YatakSesi(kok, "Ruzgar_Gece", SahneSesi("ruzgar_gece"));
        ortam.geceBocekleri = YatakSesi(kok, "Gece_Bocekleri", SahneSesi("gece_bocekleri"));
        var telsiz = new GameObject("Telsiz_Hoparlor").transform;
        telsiz.SetParent(kok.transform, false);
        telsiz.position = new Vector3(SehirOyuncuBaslangic.x - 3.2f, SY(SehirOyuncuBaslangic.x - 3.2f, SehirOyuncuBaslangic.z - 2.4f) + 1.05f, SehirOyuncuBaslangic.z - 2.4f);
        ortam.olaylar = new[]
        {
            Olay("Gok gurultusu", SahneSesleri("uzak_gok_gurultusu_"), 45f, 110f, 0.8f, 0.3f, 70f, 130f),
            Olay("Uzak siren", SahneSesleri("uzak_siren_"), 50f, 130f, 0.5f, 0.6f, 70f, 140f),
            Olay("Zombi inlemesi", SahneSesleri("uzak_inleme_"), 12f, 32f, 0.6f, 0.65f, 45f, 90f, kuzeyden: true),
            Olay("Metal gicirtisi", SahneSesleri("metal_gicirti_"), 25f, 70f, 0.45f, 0.5f, 15f, 35f),
            Olay("Uzak silah", SahneSesleri("uzak_silah_"), 60f, 150f, 0.5f, 0.55f, 100f, 200f),
            Olay("Helikopter", SahneSesleri("uzak_helikopter"), 140f, 260f, 0.6f, 0.4f, 90f, 160f),
            Olay("Telsiz", SahneSesleri("telsiz_"), 16f, 40f, 0.55f, 0.5f, 0f, 0f, sabit: new[] { telsiz }),
        };
        foreach (var ai in grpIsik.GetComponentsInChildren<AtesIsigi>())
            DonguSesi(ai.gameObject, SahneSesi("ates_citirti"), 0.7f, 1.2f, 16f, R(0.92f, 1.08f));
        var cizirtilar = SahneSesleri("lamba_cizirti_");
        foreach (var sl in cevre.GetComponentsInChildren<SokakLambasi>())
        {
            if (sl.isiklar == null || sl.isiklar.Length == 0 || sl.isiklar[0] == null) continue;
            var k = DonguSesi(sl.isiklar[0].gameObject, SahneSesi("lamba_vizilti"), 0.25f, 0.8f, 7f);
            if (k != null) { k.playOnAwake = false; sl.vizilti = k; }
            if (sl.titrek) sl.cizirtilar = cizirtilar;
            EditorUtility.SetDirty(sl);
        }
    }

    static void SehirIstatistik()
    {
        foreach (var g in new[] { grpBina, grpEsya, grpIsik, grpBitki, grpYama, grpDinamik })
        {
            long tri = 0; int rend = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                rend++;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) tri += mf.sharedMesh.GetIndexCount(i) / 3;
            }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture, "Grup {0}: {1} cizici, {2:N0} ucgen", g.name, rend, tri));
        }
        L("Isik sayisi: " + Object.FindObjectsOfType<Light>().Length);
    }
}
