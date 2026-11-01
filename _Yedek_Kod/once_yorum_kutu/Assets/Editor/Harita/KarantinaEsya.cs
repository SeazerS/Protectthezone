using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Karantina Sokagi: kontrol noktasi, sokak esyalari, bitkiler, zemin yamalari, isiklar.
public static partial class KarantinaSahne
{
    // Bir modelin tamami (dugumler == null) ya da secili dugumleri; sarmalayici kokun altinda, tabani zemine oturur.
    static GameObject Esya(string model, Vector3 konum, float yaw, Transform ebeveyn = null, string[] dugumler = null, float olcek = 1f,
        bool carpisma = true, bool dinamik = false, float kutle = 25f, bool golge = true, Vector3 egim = default, float gomme = 0f,
        bool zemineOturt = true)
    {
        var kit = KitAl(model);
        var parcalar = dugumler == null ? kit.p.Values.ToList() : dugumler.Select(d => kit.Al(d)).Where(x => x != null).ToList();
        if (parcalar.Count == 0) { L("eksik esya: " + model + " " + (dugumler != null ? string.Join(",", dugumler) : "")); return null; }
        var sar = new GameObject(dugumler != null ? dugumler[0] : model);
        Vector3 referans = dugumler != null ? parcalar[0].poz : Vector3.zero;
        foreach (var p in parcalar)
        {
            var c = ParcaKoy(p, sar.transform, p.poz - referans, golge);
            if (dinamik) GameObjectUtility.SetStaticEditorFlags(c, 0);
        }
        // yerel sinir: taban ortasi orijine
        var rs = sar.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        Vector3 kay = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        foreach (Transform c in sar.transform) c.localPosition += kay;
        b.center += kay;
        if (carpisma)
        {
            var bc = sar.AddComponent<BoxCollider>();
            bc.center = b.center; bc.size = b.size;
        }
        sar.transform.SetParent(ebeveyn != null ? ebeveyn : (dinamik ? grpDinamik : grpEsya), false);
        sar.transform.position = konum;
        sar.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(egim);
        sar.transform.localScale = Vector3.one * olcek;
        if (zemineOturt && egim != default)
        {
            var rs2 = sar.GetComponentsInChildren<Renderer>();
            Bounds w = rs2[0].bounds; foreach (var r in rs2) w.Encapsulate(r.bounds);
            sar.transform.position += Vector3.up * (konum.y - w.min.y);
        }
        sar.transform.position += Vector3.down * gomme;
        if (dinamik)
        {
            sar.tag = "DevrilenObje";
            var rb = sar.AddComponent<Rigidbody>();
            rb.mass = kutle;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var ob = sar.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box;
            ob.center = b.center; ob.size = b.size;
            ob.carving = true; ob.carveOnlyStationary = true;
        }
        else
        {
            Statik(sar);
            if (carpisma) Yurunmez(sar);
        }
        if (carpisma) YuzeyAta(sar, model + " " + (dugumler != null ? dugumler[0] : ""));
        return sar;
    }

    // Mermi isabet sesi / devrilince carpma sesi icin malzeme (YuzeySesi). Listede olmayan = beton (varsayilan).
    static void YuzeyAta(GameObject g, string ad)
    {
        ad = ad.ToLowerInvariant();
        YuzeySesi.Tur? tur = null;
        if (ad.Contains("crate")) tur = YuzeySesi.Tur.Ahsap;
        else if (ad.Contains("cardboard")) tur = YuzeySesi.Tur.Karton;
        else if (ad.Contains("tyre")) tur = YuzeySesi.Tur.Plastik;
        else if (new[] { "barrel", "trash_can", "jerrycan", "propane", "rim", "utility_box", "power_box", "hydrant", "street_lamp",
                         "security_light", "generator", "chainlink", "manhole", "aircon", "covered_car", "ammo_box" }.Any(ad.Contains))
            tur = YuzeySesi.Tur.Metal;
        if (tur == null) return;
        var y = g.GetComponent<YuzeySesi>();
        if (y == null) y = g.AddComponent<YuzeySesi>();
        y.tur = tur.Value;
    }

    // Duvara asilan esya: arka yuzu duvar duzlemine (n'nin tersine) dayanir, -z ekseni disari bakar.
    static GameObject DuvaraAs(string model, Vector3 duvarNoktasi, Vector3 n, string[] dugumler = null, float olcek = 1f, Transform ebeveyn = null, bool golge = true)
    {
        var kit = KitAl(model);
        var parcalar = dugumler == null ? kit.p.Values.ToList() : dugumler.Select(d => kit.Al(d)).Where(x => x != null).ToList();
        if (parcalar.Count == 0) { L("eksik duvar esyasi: " + model); return null; }
        var sar = new GameObject((dugumler != null ? dugumler[0] : model) + "_Duvar");
        Vector3 referans = dugumler != null ? parcalar[0].poz : Vector3.zero;
        foreach (var p in parcalar) ParcaKoy(p, sar.transform, p.poz - referans, golge);
        var rs = sar.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        Vector3 kay = new Vector3(-b.center.x, -b.center.y, -b.max.z);
        foreach (Transform c in sar.transform) c.localPosition += kay;
        sar.transform.SetParent(ebeveyn != null ? ebeveyn : grpEsya, false);
        sar.transform.position = duvarNoktasi + n * 0.005f;
        sar.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
        sar.transform.localScale = Vector3.one * olcek;
        Statik(sar);
        return sar;
    }

    static Vector3 Z(float x, float z) => new Vector3(x, ZeminY(new Vector3(x, 0, z)), z);
    static float Ust(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.max.y;
    }

    static readonly string[] CopKutusu = { "metal_trash_can", "metal_trash_can_handle_left", "metal_trash_can_handle_right" };
    static readonly string[] CopKutusuPas = { "metal_trash_can_rust", "metal_trash_can_rust_handle_left", "metal_trash_can_rust_handle_right" };
    static readonly string[] Hidrant = { "fire_hydrant", "fire_hydrant_cap_01", "fire_hydrant_cap_02", "fire_hydrant_cap_03", "fire_hydrant_chain" };
    static readonly string[] HidrantEski = { "fire_hydrant_aged", "fire_hydrant_cap_01_aged", "fire_hydrant_cap_02_aged", "fire_hydrant_cap_03_aged", "fire_hydrant_chain_aged" };
    static readonly string[] AskeriSandikA = { "old_military_crate_a", "old_military_crate_cloth_a", "old_military_crate_latch_a", "old_military_crate_lid_a", "old_military_crate_loop_a" };
    static readonly string[] AskeriSandikB = { "old_military_crate_b", "old_military_crate_cloth_b", "old_military_crate_latch_b", "old_military_crate_lid_b", "old_military_crate_loop_b" };

    // ---- esyalar -------------------------------------------------------------------------------------------
    static void Esyalar()
    {
        KontrolNoktasi();

        // tenteli (ortulu) arabalar: serit kenarlarinda park etmis, kavsakta bir kaza (o arac yanmis - KarantinaAtmosfer)
        yanacakArac = null;
        foreach (var (p, yaw) in new[] {
            (Z(-3.3f, -25f), 182f), (Z(-3.3f, 18f), -3f), (Z(-3.4f, 64f), 176f),
            (Z(3.3f, -8f), 2f), (Z(3.3f, 27f), 185f), (Z(3.4f, 78f), 3f),
            (Z(1.2f, 41.5f), 38f), (Z(-24f, 41.5f), 95f), (Z(26f, 43f), 268f), (Z(-38f, 40.5f), 84f) })
        {
            var araba = Esya("covered_car", p, yaw);
            if (Mathf.Abs(p.x - 1.2f) < 0.01f && Mathf.Abs(p.z - 41.5f) < 0.01f) yanacakArac = araba;
        }

        // kavsak ve kuzeyde dagilmis barikat kalintilari
        foreach (var (p, yaw, m) in new[] {
            (Z(-2.5f, 33.5f), 12f, "concrete_road_barrier"), (Z(-0.6f, 34.6f), -28f, "concrete_road_barrier_02"), (Z(3.6f, 33.2f), 72f, "concrete_road_barrier"),
            (Z(-1.8f, 81f), 8f, "concrete_road_barrier_02"), (Z(1.6f, 82.5f), -15f, "concrete_road_barrier"), (Z(-36f, 44.5f), 85f, "concrete_road_barrier"),
            (Z(4f, 58f), 90f, "concrete_road_barrier_02") })
            Esya(m, p, yaw);

        // cop kutulari (bir kismi devrik, vurulunca/bombayla hareket eder)
        foreach (var (p, yaw, devrik) in new[] {
            (Z(-8.3f, -28f), 10f, false), (Z(8.3f, -2f), 200f, true), (Z(8.4f, 20.5f), 30f, false), (Z(-8.3f, 52f), 75f, false),
            (Z(8.3f, 75f), 160f, true), (Z(-35f, 47.4f), 0f, false), (Z(33f, 36.6f), 90f, true), (Z(-8.3f, 86f), 5f, false) })
            Esya("metal_trash_can", p, yaw, null, Sans(0.5f) ? CopKutusu : CopKutusuPas, 1f, true, true, 12f, true, devrik ? new Vector3(0, 0, 90f) : default);

        // variller
        foreach (var (p, m) in new[] {
            (Z(-8.2f, 4.5f), "Barrel_01"), (Z(-7.6f, 5.3f), "barrel_03"), (Z(-8.3f, 6.1f), "Barrel_02"),
            (Z(8.2f, 56f), "barrel_03"), (Z(7.7f, 56.6f), "barrel_03"), (Z(42.6f, 37.6f), "Barrel_01"), (Z(43.3f, 38.3f), "Barrel_02"),
            (Z(42.8f, 46.8f), "barrel_03"), (Z(-2.8f, 86.5f), "Barrel_01"), (Z(8.2f, 33.2f), "Barrel_02") })
            Esya(m, p, R(0, 360), null, null, 1f, true, true, 30f);

        // sandiklar ve kutular (kepenkli dukkan onlerine, fabrika kapilarina)
        int i = 0;
        foreach (var (p, n) in kepenkOnleri)
        {
            if (i++ % 2 != 0) continue;
            Vector3 q = p + new Vector3(R(-0.6f, 0.6f), 0, R(-0.6f, 0.6f)) * 0.5f;
            q.y = ZeminY(q);
            if (Sans(0.5f)) Esya("cardboard_box_01", q, R(0, 360), null, null, R(0.9f, 1.3f), true, true, 4f);
            else Esya(Sec("wooden_crate_01", "wooden_crate_02"), q, R(0, 360), null, null, 1f, true, true, 18f);
        }
        foreach (var (p, yaw) in new[] { (Z(-8.2f, -6f), 0f), (Z(8.3f, 24.5f), 90f), (Z(-30f, 47.3f), 10f), (Z(30.5f, 36.8f), 95f) })
        {
            var a = Esya("wooden_crate_02", p, yaw, null, null, 1f, true, true, 20f);
            if (a != null) Esya("wooden_crate_01", new Vector3(p.x, Ust(a), p.z), yaw + R(-12, 12), null, null, 1f, true, true, 15f);
        }

        // elektrik dolaplari kaldirimda (onu caddeye bakar), pano duvarda
        foreach (var (p, n, m) in new[] {
            (Z(-8.55f, -12f), Vector3.right, "utility_box_01"), (Z(8.55f, 9f), Vector3.left, "utility_box_02"),
            (Z(-8.55f, 60f), Vector3.right, "utility_box_02"), (Z(20f, 47.55f), Vector3.back, "utility_box_01") })
            Esya(m, p, Quaternion.LookRotation(-n).eulerAngles.y, null, null, 1f);   // kit on yuzu -z: n'ye doner
        foreach (var (p, n) in new[] { (new Vector3(-9f, 1.55f, -16f), Vector3.right), (new Vector3(9f, 1.55f, 4f), Vector3.left), (new Vector3(-9f, 1.55f, 66f), Vector3.right) })
            DuvaraAs("power_box_01", p, n);

        // yangin musluklari bordure yakin
        foreach (var (p, yaw) in new[] { (Z(-5.9f, -10f), 90f), (Z(5.9f, 30f), -90f), (Z(-5.9f, 64f), 90f), (Z(20f, 37.1f), 0f) })
            Esya("fire_hydrant", p, yaw, null, Sans(0.5f) ? Hidrant : HidrantEski);

        // rogar kapaklari (yola gomulu)
        foreach (var p in new[] { Z(1.5f, -20f), Z(-2f, 12f), Z(2.2f, 52f), Z(-1.5f, 76f), Z(-20f, 42f), Z(1f, -33f) })
            Esya("water_manhole_cover", p, R(0, 360), null, null, 1f, false, false, 0f, false, default, 0.05f);

        // lastikler / jantlar
        foreach (var (p, yat) in new[] { (Z(-4.3f, -23.5f), true), (Z(4.5f, 30.5f), false), (Z(-3f, 83.6f), true), (Z(-2.2f, 84f), true), (Z(26.5f, 40.8f), true) })
            Esya("old_tyre", p, R(0, 360), null, null, 1f, true, true, 9f, true, yat ? new Vector3(90f, 0, 0) : new Vector3(0, 0, R(-10, 10)));
        foreach (var p in new[] { Z(-4f, -22.3f), Z(-24.8f, 39.3f), Z(2.6f, 86f) })
            Esya("rusted_wheel_rim_01", p, R(0, 360), null, null, 1f, true, true, 7f, true, new Vector3(90f, 0, 0));

        // bidon ve tupler
        foreach (var p in new[] { Z(-7.9f, 5.9f), Z(41.9f, 38.7f), Z(-37.5f, 46.2f) })
            Esya("metal_jerrycan", p, R(0, 360), null, null, 1f, true, true, 6f);

        // ara sokagin dogu ucu: tel orgu + gorunmez duvar; ortadaki kanat sokulup yere dusmus (avludaki fabrikanin
        // acik garajindan cikan zombiler buradan gecer); avluda birkac esya
        Cit("Cit_AraDogu_Guney", new Vector3(45f, 0f, 35.8f), new Vector3(45f, 0f, 40.3f), grpEsya);
        Cit("Cit_AraDogu_Kuzey", new Vector3(45f, 0f, 43.7f), new Vector3(45f, 0f, 48.2f), grpEsya);
        GorunmezDuvar("Sinir_AraDogu_Guney", new Vector3(45.05f, 0, 35f), new Vector3(45.6f, 7f, 40.3f));
        GorunmezDuvar("Sinir_AraDogu_Kuzey", new Vector3(45.05f, 0, 43.7f), new Vector3(45.6f, 7f, 49f));
        {
            var kit = KitAl("modular_chainlink_fence");
            var panel = kit.Al("modular_chainlink_fence_double");
            var kanat = new GameObject("Cit_DusmusKanat").transform;
            kanat.SetParent(grpEsya, false);
            kanat.position = new Vector3(46.4f, 0.04f, 43.4f);
            // tel orgu cercevesi (yerel -x = cit boyu, +y = yukari) 90 derece yatirilip hafif carpik birakildi
            kanat.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up) * Quaternion.Euler(86f, 0f, 0f) * Quaternion.Euler(0f, 0f, -7f);
            if (panel != null) ParcaKoy(panel, kanat, Vector3.zero, true);
        }
        Esya("covered_car", new Vector3(52f, 0, 44f), 20f);
        Esya("covered_car", new Vector3(57f, 0, 33f), 130f);
        Esya("concrete_road_barrier_02", new Vector3(49f, 0, 38f), 60f);
        Esya("Barrel_01", new Vector3(50.5f, 0, 51f), 0f);
        Esya("barrel_03", new Vector3(51.2f, 0, 51.7f), 40f);

        // kuzey garaj icinde birkac sandik (zombiler aradan cikar)
        Esya("wooden_military_crate", new Vector3(-1.15f, 0, 100.4f), 92f);
        Esya("cardboard_box_01", new Vector3(1.2f, 0, 100.8f), 30f, null, null, 1.2f);
    }

    static void GorunmezDuvar(string ad, Vector3 min, Vector3 max)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(grpSinir, false);
        go.transform.position = (min + max) * 0.5f;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = max - min;
        Yurunmez(go);
    }

    // Tel orgu a'dan b'ye: 2 m'lik paneller + direkler, tek ince carpistirici.
    static void Cit(string ad, Vector3 a, Vector3 b, Transform ebeveyn)
    {
        var kit = KitAl("modular_chainlink_fence");
        var panel = kit.Al("modular_chainlink_fence_double");
        var direk = kit.Al("modular_chainlink_fence_post");
        float L = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
        int n = Mathf.Max(1, Mathf.RoundToInt(L / 2f));
        Vector3 d = new Vector3(b.x - a.x, 0, b.z - a.z).normalized;
        var g = new GameObject(ad).transform;
        g.SetParent(ebeveyn, false);
        g.position = a;
        g.rotation = Quaternion.LookRotation(Vector3.Cross(-d, Vector3.up), Vector3.up);   // yerel -x = d
        float adim = L / n;
        for (int i = 0; i < n; i++)
        {
            var pg = ParcaKoy(panel, g, new Vector3(-adim * i, 0, 0), true);
            pg.transform.localScale = Vector3.Scale(pg.transform.localScale, new Vector3(adim / 2f, 1f, 1f)); // panel kit ekseni x
        }
        for (int i = 0; i <= n; i++) ParcaKoy(direk, g, new Vector3(-adim * i, 0, 0), true);
        var bc = g.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(-L * 0.5f, 1.25f, 0f);
        bc.size = new Vector3(L, 2.5f, 0.12f);
        Statik(g.gameObject);
        Yurunmez(g.gameObject);
        g.gameObject.AddComponent<YuzeySesi>().tur = YuzeySesi.Tur.Metal;
    }

    // ---- kontrol noktasi (savunma hatti) -----------------------------------------------------------------
    static readonly List<Vector3> atesYerleri = new List<Vector3>();
    static readonly List<(Vector3 p, Vector3 hedef)> projektorler = new List<(Vector3, Vector3)>();
    static readonly List<GameObject> jeneratorler = new List<GameObject>();

    static void KontrolNoktasi()
    {
        atesYerleri.Clear(); projektorler.Clear(); jeneratorler.Clear(); kursunHedefleri.Clear();
        var grp = Alt("KontrolNoktasi", grpEsya);
        // On hat: yol uzerinde beton bariyerler, iki gecit (x = -3.43..-1.55 ve 1.55..3.43) - kuzey yuzlerinde kursun izleri
        foreach (var (x, m) in new[] { (-4.2f, "concrete_road_barrier"), (-0.78f, "concrete_road_barrier_02"), (0.78f, "concrete_road_barrier"), (4.2f, "concrete_road_barrier_02") })
            kursunHedefleri.Add(Esya(m, Z(x, -40f), R(-3f, 3f), grp));
        // kaldirimlari tel orgu kapatir
        Cit("Cit_KontrolBati", new Vector3(-5.25f, 0.15f, -40.6f), new Vector3(-8.9f, 0.15f, -40.6f), grp);
        Cit("Cit_KontrolDogu", new Vector3(5.25f, 0.15f, -40.6f), new Vector3(8.9f, 0.15f, -40.6f), grp);
        // onde capraz ikinci sira (dogrudan hucumu kirar)
        Esya("concrete_road_barrier", Z(-3.1f, -36.2f), 24f, grp);
        Esya("concrete_road_barrier_02", Z(3.3f, -35.6f), -20f, grp);
        Esya("concrete_road_barrier", Z(0.2f, -33.4f), 88f, grp);

        // Jeneratorler (saldiri noktalari): kontrol panelleri oyuncuya (guneye) bakar
        foreach (var s in new[] { SaldiriSol, SaldiriSag })
        {
            float yon = s.x < 0 ? -1f : 1f;
            jeneratorler.Add(Esya("portable_generator", new Vector3(s.x, 0, s.z - 0.8f), 0f, grp, null, 1.6f));
            Esya("utility_box_02", new Vector3(s.x + yon * 1.7f, 0, s.z - 1.6f), 0f, grp);
            Esya("Barrel_01", new Vector3(s.x + yon * 2.1f, 0, s.z + 0.6f), R(0, 360), null, null, 1f, true, true, 35f);
            Esya("metal_jerrycan", new Vector3(s.x - yon * 1.0f, 0, s.z - 1.1f), R(0, 360), null, null, 1f, true, true, 6f);
            Esya("propane_tank", new Vector3(s.x + yon * 1.0f, 0, s.z - 2.2f), R(0, 360), null, null, 1f, true, true, 10f);
        }
        // ikmal: askeri sandiklar, cephane kutulari
        var s1 = Esya("wooden_military_crate", Z(-1.3f, -52.6f), 6f, grp);
        var s2 = Esya("old_military_crate", Z(1.5f, -53.4f), -8f, grp, AskeriSandikA);
        Esya("old_military_crate", Z(1.3f, -54.4f), 4f, grp, AskeriSandikB);
        if (s1 != null) Esya("ammo_box", new Vector3(-1.5f, Ust(s1), -52.6f), 80f, grp, null, 1f, false);
        if (s1 != null) Esya("ammo_box", new Vector3(-1.05f, Ust(s1), -52.5f), 95f, grp, null, 1f, false);
        if (s2 != null) Esya("ammo_box", new Vector3(1.6f, Ust(s2), -53.4f), 10f, grp, null, 1f, false);
        Esya("wooden_military_crate", Z(-6.8f, -46.5f), 90f, grp);
        Esya("wooden_military_crate", Z(6.9f, -47.5f), 88f, grp);
        Esya("old_military_crate", Z(-7.2f, -50f), 92f, grp, AskeriSandikB);
        // varil atesi (isinmak icin) ve geride enine park edilmis arac
        Esya("barrel_stove", Z(0f, -57.5f), 0f, grp);
        atesYerleri.Add(new Vector3(0f, 0.86f, -57.5f));
        Esya("covered_car", Z(-1.5f, -61f), 92f, grp);
        Esya("Barrel_02", Z(6.8f, -58f), 0f, grp);
        // projektorler: iki yan duvarda, caddenin kuzeyine dogru
        projektorler.Add((new Vector3(-9f, 5.4f, -43.5f), new Vector3(-1f, 0f, -18f)));
        projektorler.Add((new Vector3(9f, 5.4f, -43.5f), new Vector3(1f, 0f, -18f)));
    }

    // ---- bitkiler -------------------------------------------------------------------------------------------
    static readonly string[] Otlar = { "grass_medium_01_mid_a_LOD0", "grass_medium_01_mid_b_LOD0", "grass_medium_01_mid_c_LOD0", "grass_medium_01_small_a_LOD0",
        "grass_medium_01_small_b_LOD0", "grass_medium_01_tall_a_LOD0", "grass_medium_01_tall_b_LOD0", "grass_medium_01_tall_c_LOD0", "grass_medium_01_large_b_LOD0" };
    static readonly string[] Yabani = { "weed_plant_02_a_LOD0", "weed_plant_02_b_LOD0", "weed_plant_02_c_LOD0", "weed_plant_02_d_LOD0" };
    static readonly string[] Isirgan = { "nettle_plant_medium_a_LOD0", "nettle_plant_medium_b_LOD0", "nettle_plant_tall_a_LOD0", "nettle_plant_tall_b_LOD0" };
    static readonly string[] Calilar = { "shrub_02_a_LOD0", "shrub_02_b_LOD0", "shrub_02_c_LOD0", "shrub_02_d_LOD0" };

    static void Bitki(Vector3 p)
    {
        double r = rnd.NextDouble();
        if (r < 0.55) Esya("grass_medium_01", p, R(0, 360), grpBitki, new[] { Sec(Otlar) }, R(1.6f, 2.6f), false, false, 0, false);
        else if (r < 0.85) Esya("weed_plant_02", p, R(0, 360), grpBitki, new[] { Sec(Yabani) }, R(2.6f, 4f), false, false, 0, false);
        else Esya("nettle_plant", p, R(0, 360), grpBitki, new[] { Sec(Isirgan) }, R(2.6f, 3.6f), false, false, 0, false);
    }

    static void Bitkiler()
    {
        // cephe diplerine (cizgi: baslangic, bitis, cadde yonu)
        var cizgiler = new List<(Vector3 a, Vector3 b, Vector3 n)>
        {
            (new Vector3(-9, 0, -62), new Vector3(-9, 0, 35.5f), Vector3.right), (new Vector3(-9, 0, 48.5f), new Vector3(-9, 0, 92), Vector3.right),
            (new Vector3(9, 0, -62), new Vector3(9, 0, 35.5f), Vector3.left), (new Vector3(9, 0, 48.5f), new Vector3(9, 0, 92), Vector3.left),
            (new Vector3(-44.5f, 0, 36), new Vector3(-9.5f, 0, 36), Vector3.forward), (new Vector3(-44.5f, 0, 48), new Vector3(-9.5f, 0, 48), Vector3.back),
            (new Vector3(9.5f, 0, 36), new Vector3(44.5f, 0, 36), Vector3.forward), (new Vector3(9.5f, 0, 48), new Vector3(44.5f, 0, 48), Vector3.back),
        };
        int adet = 0;
        foreach (var (a, b, n) in cizgiler)
        {
            float L = Vector3.Distance(a, b);
            for (float t = R(0, 2); t < L; t += R(1.3f, 3.6f))
            {
                if (!Sans(0.6f)) continue;
                Vector3 p = Vector3.Lerp(a, b, t / L) + n * R(0.14f, 0.5f);
                if (p.z < -38f && p.z > -64f && Mathf.Abs(p.x) < 9.1f && Mathf.Abs(p.x) > 8f && Sans(0.5f)) continue; // kontrol noktasi biraz temiz
                p.y = ZeminY(p);
                Bitki(p); adet++;
            }
        }
        // bordur dipleri (yol tarafinda)
        foreach (var (a, b, n) in new[] {
            (new Vector3(-5f, 0, -60), new Vector3(-5f, 0, 37.5f), Vector3.right), (new Vector3(5f, 0, -60), new Vector3(5f, 0, 37.5f), Vector3.left),
            (new Vector3(-5f, 0, 46.5f), new Vector3(-5f, 0, 92), Vector3.right), (new Vector3(5f, 0, 46.5f), new Vector3(5f, 0, 92), Vector3.left),
            (new Vector3(-44f, 0, 38f), new Vector3(-5.5f, 0, 38f), Vector3.back), (new Vector3(5.5f, 0, 46f), new Vector3(44f, 0, 46f), Vector3.forward) })
        {
            float L = Vector3.Distance(a, b);
            for (float t = R(0, 3); t < L; t += R(3f, 7f))
            {
                if (!Sans(0.5f)) continue;
                Vector3 p = Vector3.Lerp(a, b, t / L) + n * R(0.05f, 0.25f);
                p.y = 0f;
                Bitki(p); adet++;
            }
        }
        // asfalt catlaklarinda tek tuk
        for (int i = 0; i < 26; i++)
        {
            Vector3 p = Sans(0.75f) ? new Vector3(R(-4.6f, 4.6f), 0, R(-36f, 92f)) : new Vector3(R(-44f, 44f), 0, R(38.5f, 45.5f));
            if (p.z > 36f && p.z < 48f && Mathf.Abs(p.x) < 5f) continue;
            Esya("weed_plant_02", p, R(0, 360), grpBitki, new[] { Sec(Yabani) }, R(2.2f, 3.4f), false, false, 0, false);
            adet++;
        }
        // calilar: ara sokak uclari, kuzey, avlu
        foreach (var p in new[] { Z(-43.2f, 46.9f), Z(-43.6f, 37f), Z(-7.6f, 91.8f), Z(7.8f, 91.5f), Z(55f, 29f), Z(59f, 50f), Z(47.5f, 55f), Z(-8.1f, 47.2f), Z(43.5f, 47f) })
        {
            Esya("shrub_02", p, R(0, 360), grpBitki, new[] { Sec(Calilar) }, R(0.8f, 1.15f), false, false, 0, true, default, 0.1f);
            adet++;
        }
        L("Bitki: " + adet);
    }

    // ---- zemin yamalari / yol cizgileri -----------------------------------------------------------------
    static void Yamalar()
    {
        var cizgi = Alt("YolCizgileri", grpYama);
        // orta kesik cizgi
        foreach (var (z0, z1) in new[] { (-38f, 33f), (50f, 90f) })
            for (float z = z0; z < z1; z += 9f)
                Karo("OrtaCizgi", new Vector3(0, 0.006f, z + 1.5f), new Vector2(0.15f, 3f), R(-0.3f, 0.3f), mBoyaBeyaz, cizgi);
        // kenar cizgileri (yer yer silinmis)
        foreach (float x in new[] { -4.65f, 4.65f })
            foreach (var (z0, z1) in new[] { (-60f, 34f), (50f, 91f) })
                for (float z = z0; z < z1; z += 6f)
                    if (Sans(0.8f)) Karo("KenarCizgi", new Vector3(x, 0.006f, z + 3f), new Vector2(0.12f, R(4.5f, 6f)), 0f, mBoyaBeyaz, cizgi);
        // yaya gecitleri (zebra)
        foreach (float zc in new[] { 32f, 52f })
            for (int i = 0; i < 9; i++)
                Karo("Zebra", new Vector3(-4f + i, 0.007f, zc), new Vector2(0.5f, 3.6f), 0f, mBoyaBeyaz, cizgi);
        foreach (float xc in new[] { -13f, 13f })
            for (int i = 0; i < 7; i++)
                Karo("Zebra", new Vector3(xc, 0.007f, 39f + i * 1.0f), new Vector2(3.6f, 0.5f), 0f, mBoyaBeyaz, cizgi);
        // kontrol noktasi dur cizgisi (sari)
        Karo("DurCizgisi", new Vector3(0, 0.007f, -38.6f), new Vector2(9.6f, 0.35f), 0f, mBoyaSari, cizgi);

        // moloz, yaprak, leke yamalari
        var yama = Alt("Yamalar_Zemin", grpYama);
        Vector3 RastgeleNokta(bool kenaraYakin)
        {
            if (Sans(0.22f)) return new Vector3(R(-44f, 44f), 0, kenaraYakin ? Sec(R(36.2f, 38.5f), R(45.5f, 47.8f)) : R(38.3f, 45.7f));
            float x = kenaraYakin ? Sec(R(-8.9f, -4.4f), R(4.4f, 8.9f)) : R(-4.8f, 4.8f);
            return new Vector3(x, 0, R(-62f, 92f));
        }
        for (int i = 0; i < 34; i++)
        {
            var p = RastgeleNokta(Sans(0.7f)); p.y = ZeminY(p) + 0.008f + i * 0.00005f;
            float s = R(1.4f, 3.6f);
            Karo("Moloz", p, new Vector2(s, s * R(0.7f, 1.2f)), R(0, 360), mMolozYama, yama);
        }
        // kuzey uc ve barikatlarin cevresi daha cok moloz
        foreach (var p in new[] { new Vector3(-1f, 0, 84f), new Vector3(2.5f, 0, 80f), new Vector3(-3f, 0, 34f), new Vector3(2f, 0, 35.5f), new Vector3(0f, 0, 96f), new Vector3(-2.8f, 0, -37f) })
            Karo("Moloz", p + Vector3.up * 0.0095f, new Vector2(R(2.5f, 4f), R(2.5f, 4f)), R(0, 360), mMolozYama, yama);
        for (int i = 0; i < 32; i++)
        {
            var p = RastgeleNokta(true); p.y = ZeminY(p) + 0.010f + i * 0.00005f;
            float s = R(1.0f, 2.8f);
            Karo("Yaprak", p, new Vector2(s, s * R(0.6f, 1.1f)), R(0, 360), mYaprakYama, yama);
        }
        for (int i = 0; i < 18; i++)
        {
            var p = RastgeleNokta(false); p.y = ZeminY(p) + 0.012f;
            float s = R(0.9f, 2.4f);
            Karo("Leke", p, new Vector2(s, s * R(0.5f, 1f)), R(0, 360), mLeke, yama);
        }
    }

    // ---- isiklar --------------------------------------------------------------------------------------------
    static void Isiklar()
    {
        // sokak lambalari (bordure yakin): biri titrek, biri olu
        var lambalar = new[] {
            (Z(-5.75f, -55f), 90f), (Z(-5.75f, -20f), 90f), (Z(-5.75f, 15f), 90f), (Z(-5.75f, 58f), 90f), (Z(-5.75f, 88f), 90f),
            (Z(5.75f, -38f), -90f), (Z(5.75f, -3f), -90f), (Z(5.75f, 26f), -90f), (Z(5.75f, 62f), -90f), (Z(5.75f, 80f), -90f),
            (Z(-20f, 37.1f), 0f), (Z(24f, 47.1f), 180f) };
        for (int i = 0; i < lambalar.Length; i++)
        {
            var (p, yaw) = lambalar[i];
            bool olu = i == 3, titrek = i == 6 || i == 10;
            var lamba = Esya("street_lamp_01", p, yaw, grpIsik);
            if (lamba == null) continue;
            var bc = lamba.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = new Vector3(0.3f, bc.size.y, 0.3f); bc.center = new Vector3(0, bc.size.y * 0.5f, 0); }
            // URP noktasal isiklari ters-kare azalir: 3.5 m'deki zemine ~1 aydinlik icin ~14
            LambaYap(lamba, olu ? 0f : 14f, 20f, new Color(1f, 0.77f, 0.5f), titrek, LightType.Point, false);
        }
        // kapi fenerleri (apartman ana kapilarinin yaninda), en fazla 7 tane
        int f = 0;
        foreach (var (p, n) in duvarFeneriYerleri)
        {
            if (f >= 7) break;
            var fen = DuvaraAs("street_lamp_02", p, n, null, 1f, grpIsik);
            if (fen == null) continue;
            f++;
            LambaYap(fen, 4.5f, 10f, new Color(1f, 0.72f, 0.45f), f == 3, LightType.Point, false);
        }
        // guvenlik lambalari (fabrika cepheleri)
        foreach (var (p, n, kontrol) in guvenlikIsigiYerleri)
        {
            var g = DuvaraAs("security_light", p, n, null, 1.3f, grpIsik);
            if (g == null) continue;
            LambaYap(g, kontrol ? 0f : 7f, 14f, new Color(0.9f, 0.93f, 1f), false, LightType.Point, false);
        }
        // kontrol noktasi projektorleri: golgeli spotlar
        foreach (var (p, hedef) in projektorler)
        {
            Vector3 n = p.x < 0 ? Vector3.right : Vector3.left;
            var g = DuvaraAs("security_light", p, n, null, 1.6f, grpIsik);
            if (g == null) continue;
            var lg = new GameObject("Projektor_Isik");
            lg.transform.SetParent(g.transform, false);
            lg.transform.position = p + n * 0.45f + Vector3.down * 0.35f;
            lg.transform.rotation = Quaternion.LookRotation(hedef - lg.transform.position);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 46f; l.spotAngle = 64f; l.innerSpotAngle = 28f;
            l.intensity = 160f; l.color = new Color(0.93f, 0.95f, 1f);
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
            var sl = g.AddComponent<SokakLambasi>();
            sl.isiklar = new[] { l };
            sl.yanmaEsigi = 0.3f;
            AmpulBagla(g, sl);
        }
        // varil atesleri: ara sokagin bati ucu, kuzeydeki barikat (gece zombilerin geldigi uc gorunsun), kavsak
        foreach (var p in new[] { Z(-38.6f, 45.7f), Z(3.4f, 84.5f), Z(7.2f, 50.5f) })
        {
            atesYerleri.Add(p + Vector3.up * 0.86f);
            Esya("barrel_stove", p, R(0, 360), grpEsya);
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
                    // MediumFlames yere yayilan ates: parcaciklar hareket etmez, 1-2 m'lik alev kareleri yerinde buyur.
                    // Varilin ~0.55 m'lik agzina sigsin diye kareler 0.2-0.34 m, dogdugu daire 0.085 m (olcek 0.34 ile):
                    // toplam genislik ~0.52 m - alevler varilin icinden yukselir, kenardan tasmaz.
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
        // garajin icinde titreyen zayif ampul (zombiler karanliktan cikarken gorunsun)
        if (garajMerkez != Vector3.zero)
        {
            var lg = new GameObject("Garaj_Ampul");
            lg.transform.SetParent(grpIsik, false);
            lg.transform.position = garajMerkez + new Vector3(0, 2.45f, 4.5f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.range = 8f; l.intensity = 3f; l.color = new Color(1f, 0.62f, 0.35f);
            var sl = lg.AddComponent<SokakLambasi>();
            sl.isiklar = new[] { l }; sl.titrek = true; sl.hepYanik = true;
        }
    }

    static SokakLambasi LambaYap(GameObject lamba, float yogunluk, float menzil, Color renk, bool titrek, LightType tur, bool golge)
    {
        var sl = lamba.AddComponent<SokakLambasi>();
        var ampulMerkez = AmpulBagla(lamba, sl);
        if (yogunluk > 0f)
        {
            var lg = new GameObject("Lamba_Isik");
            lg.transform.SetParent(lamba.transform, false);
            lg.transform.position = ampulMerkez + Vector3.down * 0.12f;
            var l = lg.AddComponent<Light>();
            l.type = tur; l.range = menzil; l.intensity = yogunluk; l.color = renk;
            l.shadows = golge ? LightShadows.Soft : LightShadows.None;
            sl.isiklar = new[] { l };
        }
        else { sl.isiklar = new Light[0]; sl.parlamaGucu = 0f; }
        sl.titrek = titrek;
        sl.parlamaRengi = renk;
        return sl;
    }

    // Lambanin "bulb" malzemesini gece parlayan malzemeyle degistirir; ampulun dunya merkezini dondurur.
    static Vector3 AmpulBagla(GameObject lamba, SokakLambasi sl)
    {
        var parlayan = new List<Renderer>(); var sira = new List<int>();
        Vector3 merkez = Vector3.zero; int say = 0;
        foreach (var r in lamba.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            var mf = r.GetComponent<MeshFilter>();
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.ToLowerInvariant().Contains("bulb")) continue;
                mats[i] = mAmpul;
                parlayan.Add(r); sira.Add(i);
                if (mf != null && i < mf.sharedMesh.subMeshCount)
                {
                    merkez += r.transform.TransformPoint(mf.sharedMesh.GetSubMesh(i).bounds.center); say++;
                }
            }
            r.sharedMaterials = mats;
        }
        sl.parlayanlar = parlayan.ToArray();
        sl.parlayanSira = sira.ToArray();
        if (say > 0) return merkez / say;
        var rs = lamba.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return new Vector3(b.center.x, b.max.y - 0.3f, b.center.z);
    }

    static void KlimaKoy(Cerceve f, Vector3 yerel)
    {
        Vector3 w = f.t.TransformPoint(yerel);
        DuvaraAs("exterior_aircon_unit", w, f.n, new[] { Sans(0.5f) ? "exterior_aircon_unit" : "exterior_aircon_unit_rusted" }, 1f, grpEsya);
    }
}
