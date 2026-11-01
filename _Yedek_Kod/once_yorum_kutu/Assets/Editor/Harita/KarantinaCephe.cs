using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Karantina Sokagi: zemin (yol/kaldirim/bordur) ve Poly Haven modul kitlerinden bina cepheleri.
// Kit uzayi (FBX koku): duvar duzlemi z=0, on yuz -z, modul pivottan -x yonune 3 m uzanir, kat 3 m.
public static partial class KarantinaSahne
{
    static string ModelYolu(string ad) => KarantinaKurulum.ModelKlasor + "/" + ad + "/" + ad + ".fbx";

    class Parca { public string ad; public Mesh mesh; public Material[] mats; public Quaternion rot; public Vector3 olcek; public Vector3 poz; public Bounds sinir; }
    class Kit
    {
        public string ad;
        public readonly Dictionary<string, Parca> p = new Dictionary<string, Parca>();
        public Parca Al(string n) { p.TryGetValue(n, out var x); return x; }
    }
    static readonly Dictionary<string, Kit> kitler = new Dictionary<string, Kit>();

    // Kit parcalari: "kit uzayi" = prefab varliginin kendi dunya uzayi (kok, kendi yerel donus/olcegiyle orijinde).
    // Tek parcali modellerde (lamba, varil...) kokun kendisi 90 derece donuk / 100 olcekli mesh - bu korunmali.
    static Kit KitAl(string model)
    {
        if (kitler.TryGetValue(model, out var k)) return k;
        k = new Kit { ad = model };
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelYolu(model));
        if (pf == null) throw new Exception("Model yok: " + model);
        foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var t = mf.transform;
            var par = new Parca
            {
                ad = t.name, mesh = mf.sharedMesh, mats = mf.GetComponent<MeshRenderer>().sharedMaterials,
                rot = t.rotation, olcek = t.lossyScale, poz = t.position,
            };
            par.sinir = Donustur(mf.sharedMesh.bounds, Matrix4x4.TRS(Vector3.zero, par.rot, par.olcek));
            k.p[t.name] = par;
        }
        kitler[model] = k;
        return k;
    }

    static Bounds Donustur(Bounds b, Matrix4x4 m)
    {
        Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            var w = m.MultiplyPoint3x4(c);
            mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w);
        }
        var s = new Bounds(); s.SetMinMax(mn, mx); return s;
    }

    static GameObject ParcaKoy(Parca p, Transform ebeveyn, Vector3 yerel, bool golge, Dictionary<Material, Material> degistir = null,
        float dikeyOlcek = 1f)
    {
        var go = new GameObject(p.ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.localPosition = yerel;
        go.transform.localRotation = p.rot;
        Vector3 s = p.olcek;
        if (!Mathf.Approximately(dikeyOlcek, 1f))
        {
            // kit uzayinda yukari bakan yerel ekseni bul, onu olcekle
            for (int i = 0; i < 3; i++)
            {
                var e = Vector3.zero; e[i] = 1f;
                if (Mathf.Abs(Vector3.Dot(p.rot * e, Vector3.up)) > 0.9f) s[i] *= dikeyOlcek;
            }
        }
        go.transform.localScale = s;
        go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = degistir == null ? p.mats : p.mats.Select(m => m != null && degistir.TryGetValue(m, out var d) ? d : m).ToArray();
        mr.shadowCastingMode = golge ? ShadowCastingMode.On : ShadowCastingMode.Off;
        Statik(go);
        return go;
    }

    class Cerceve { public Transform t; public Vector3 u, n; public float L; }

    // Cephe cercevesi: yerel -x boyunca uzanir, yerel -z = disari (n). Baslangic ucu, modullerin u yonunde dizilecegi uc.
    static Cerceve CepheCercevesi(string ad, Vector3 A, Vector3 B, Vector3 n, Transform ebeveyn)
    {
        Vector3 u = Vector3.Cross(Vector3.up, n).normalized;
        Vector3 S = Vector3.Dot(B - A, u) >= 0 ? A : B;
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.position = S;
        go.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
        return new Cerceve { t = go.transform, u = u, n = n, L = Vector3.Distance(new Vector3(A.x, 0, A.z), new Vector3(B.x, 0, B.z)) };
    }

    class Bina
    {
        public string ad, tur; // "apt" / "fab"
        public Vector3 A, B, n;
        public int kat;
        public float derinlik = 12f;
        public Material siva;          // null = kitin orijinali
        public int[] yanginMerdiveni;   // fire escape'in ortalanacagi modul siniri (slot indeksi)
        public string[] zemin, sutun;  // istege bagli elle verilmis zemin kat / ust kat sutun tipleri
        // Zemin kattaki bu moduldeki kapi/garaj kanatsiz (acik) birakilir, arkasina karanlik oda acilir; zombiler
        // buradan cikar (-1 = yok). Acikligin cephe yerel x merkezi, genisligi, yuksekligi kurulumda doldurulur.
        public int acikSlot = -1;
        public float odaDerinligi = 6f;
        public bool acikVar; public float acikX, acikG, acikH;
        public bool guvenlikIsigi;
    }

    static List<(Vector3 p, Vector3 n)> duvarFeneriYerleri = new List<(Vector3, Vector3)>();
    static List<(Vector3 p, Vector3 n, bool kontrol)> guvenlikIsigiYerleri = new List<(Vector3, Vector3, bool)>();
    static List<(Vector3 p, Vector3 n)> kepenkOnleri = new List<(Vector3, Vector3)>();
    // Acik kapilarin arkasindaki karanlik odalar: (oda ici dogma noktasi, kapi ortasi, cephe normali, bina adi, kapi yuksekligi)
    static readonly List<(Vector3 dogma, Vector3 kapi, Vector3 n, string bina, float boy)> acikOdalar = new List<(Vector3, Vector3, Vector3, string, float)>();
    // Ust kat pencereleri (nesne, dunya merkezi, cephe normali, genislik, yukseklik) - gece birkaci icerden yanar (KarantinaAtmosfer)
    static readonly List<(GameObject go, Vector3 p, Vector3 n, float g, float h)> pencereler = new List<(GameObject, Vector3, Vector3, float, float)>();
    // Zemin kattaki duz duvar modullerinin ortasi (grafiti/afis icin) ve kepenkli dukkanlarin ust kenari (tabela/tente icin)
    static readonly List<(Vector3 p, Vector3 n, string bina)> duzDuvarlar = new List<(Vector3, Vector3, string)>();
    static readonly List<(Vector3 p, Vector3 n, float g, string bina)> dukkanUstleri = new List<(Vector3, Vector3, float, string)>();
    static readonly List<Bina> kurulanBinalar = new List<Bina>();
    static Vector3 garajMerkez;

    static void Binalar()
    {
        duvarFeneriYerleri.Clear(); guvenlikIsigiYerleri.Clear(); kepenkOnleri.Clear(); acikOdalar.Clear(); kurulanBinalar.Clear(); pencereler.Clear();
        duzDuvarlar.Clear(); dukkanUstleri.Clear();
        garajMerkez = Vector3.zero;
        const float K = 0.15f; // kaldirim ustu
        Vector3 X = Vector3.right, Zv = Vector3.forward;
        var liste = new List<Bina>
        {
            // ana cadde bati (cadde +x'e bakar). Kuzeydeki gomme kapi acik: zombi cikisi.
            new Bina { ad = "B01_BatiKuzey_Fabrika", tur = "fab", A = new Vector3(-9, K, 72), B = new Vector3(-9, K, 93), n = X, kat = 4, siva = mTuglaIsli,
                zemin = new[] { "duz", "kapi_k", "kapi_gomme_b", "duz", "garaj2k", "", "duz" }, acikSlot = 2, odaDerinligi = 6f },
            new Bina { ad = "B02_BatiKuzey_Apt", tur = "apt", A = new Vector3(-9, K, 48), B = new Vector3(-9, K, 72), n = X, kat = 5, siva = mSivaSoluk, yanginMerdiveni = new[] { 3 } },
            new Bina { ad = "B03_BatiKose_Apt", tur = "apt", A = new Vector3(-9, K, 12), B = new Vector3(-9, K, 36), n = X, kat = 4, siva = mSivaHardal },
            new Bina { ad = "B04_BatiOrta_Fabrika", tur = "fab", A = new Vector3(-9, K, -21), B = new Vector3(-9, K, 12), n = X, kat = 3 },
            new Bina { ad = "B05_BatiGuney_Apt", tur = "apt", A = new Vector3(-9, K, -42), B = new Vector3(-9, K, -21), n = X, kat = 5, siva = mSivaKirli, yanginMerdiveni = new[] { 3 } },
            new Bina { ad = "B06_BatiKontrol_Apt", tur = "apt", A = new Vector3(-9, K, -63), B = new Vector3(-9, K, -42), n = X, kat = 4 },
            // ana cadde dogu (cadde -x'e bakar)
            new Bina { ad = "B07_DoguKontrol_Fabrika", tur = "fab", A = new Vector3(9, K, -63), B = new Vector3(9, K, -39), n = -X, kat = 3, siva = mTuglaIsli, guvenlikIsigi = true },
            new Bina { ad = "B08_DoguGuney_Apt", tur = "apt", A = new Vector3(9, K, -39), B = new Vector3(9, K, -12), n = -X, kat = 5, siva = mSivaSoluk, yanginMerdiveni = new[] { 5 } },
            new Bina { ad = "B09_DoguOrta_Apt", tur = "apt", A = new Vector3(9, K, -12), B = new Vector3(9, K, 15), n = -X, kat = 4 },
            new Bina { ad = "B10_DoguKose_Fabrika", tur = "fab", A = new Vector3(9, K, 15), B = new Vector3(9, K, 36), n = -X, kat = 4, guvenlikIsigi = true },
            new Bina { ad = "B11_DoguKuzeyKose_Apt", tur = "apt", A = new Vector3(9, K, 48), B = new Vector3(9, K, 69), n = -X, kat = 4, siva = mSivaKirli },
            new Bina { ad = "B12_DoguKuzey_Apt", tur = "apt", A = new Vector3(9, K, 69), B = new Vector3(9, K, 93), n = -X, kat = 5, siva = mSivaHardal,
                zemin = new[] { "pencere", "kapi_kucuk2", "duz", "pencere", "kapi_kucuk1", "kapi_buyuk", "pencere", "kapi_kaydir1" }, acikSlot = 5, odaDerinligi = 5f },
            // ara sokak kuzey yuzu (cadde -z'ye bakar)
            new Bina { ad = "B13_AraKuzeyBati_Apt", tur = "apt", A = new Vector3(-27, K, 48), B = new Vector3(-9, K, 48), n = -Zv,kat = 5, siva = mSivaSoluk },
            new Bina { ad = "B14_AraKuzeyBati_Fabrika", tur = "fab", A = new Vector3(-45, K, 48), B = new Vector3(-27, K, 48), n = -Zv,kat = 3 },
            new Bina { ad = "B15_AraKuzeyDogu_Apt", tur = "apt", A = new Vector3(9, K, 48), B = new Vector3(27, K, 48), n = -Zv,kat = 4, siva = mSivaKirli },
            new Bina { ad = "B16_AraKuzeyDogu_Fabrika", tur = "fab", A = new Vector3(27, K, 48), B = new Vector3(45, K, 48), n = -Zv,kat = 3, siva = mTuglaIsli },
            // ara sokak guney yuzu (cadde +z'ye bakar)
            new Bina { ad = "B17_AraGuneyBati_Apt", tur = "apt", A = new Vector3(-27, K, 36), B = new Vector3(-9, K, 36), n = Zv,kat = 4, siva = mSivaHardal },
            new Bina { ad = "B18_AraGuneyBati_Apt2", tur = "apt", A = new Vector3(-45, K, 36), B = new Vector3(-27, K, 36), n = Zv,kat = 3, siva = mSivaKirli },
            new Bina { ad = "B19_AraGuneyDogu_Fabrika", tur = "fab", A = new Vector3(9, K, 36), B = new Vector3(27, K, 36), n = Zv,kat = 4 },
            new Bina { ad = "B20_AraGuneyDogu_Apt", tur = "apt", A = new Vector3(27, K, 36), B = new Vector3(45, K, 36), n = Zv,kat = 4, siva = mSivaSoluk },
            // uclar
            new Bina { ad = "B21_AraBatiUc_Apt", tur = "apt", A = new Vector3(-45, 0, 36), B = new Vector3(-45, 0, 48), n = X, kat = 5,
                zemin = new[] { "pencere", "kapi_kucuk2", "kapi_buyuk", "pencere" }, acikSlot = 2, odaDerinligi = 5f },
            new Bina { ad = "B22_KuzeyDepo", tur = "fab", A = new Vector3(-12, 0, 93), B = new Vector3(12, 0, 93), n = -Zv,kat = 4, siva = mTuglaIsli,
                zemin = new[] { "duz", "duz", "kapi_gomme_k", "garaj2o", "", "kapi_gomme_b", "duz", "duz" }, acikSlot = 3, odaDerinligi = 8.5f },
            new Bina { ad = "B23_GuneyUc_Apt", tur = "apt", A = new Vector3(-12, 0, -63), B = new Vector3(12, 0, -63), n = Zv,kat = 5, siva = mSivaKirli },
            // avlunun dibindeki fabrika: ortadaki garaj acik (zombiler avludan, tel orgu kapisindan gecer)
            new Bina { ad = "B24_AvluUzak_Fabrika", tur = "fab", A = new Vector3(62, 0, 27), B = new Vector3(62, 0, 57), n = -X, kat = 3, siva = mTuglaIsli,
                zemin = new[] { "duz", "kapi_k", "garaj2k", "", "garaj2o", "", "kapi_gomme_b", "duz", "garaj2k", "" }, acikSlot = 4, odaDerinligi = 8f },
        };
        foreach (var b in liste) BinaKur(b);
        kurulanBinalar.AddRange(liste);
        L("Bina: " + liste.Count + ", acik kapi (zombi cikisi): " + acikOdalar.Count + " - " + string.Join(", ", acikOdalar.Select(o => o.bina + " " + o.dogma.ToString("F1"))));
    }

    // Acik birakilan kapi/garaj: kanadi takilmaz, aciklik olculeri kanadin sinir kutusundan alinir (cephe yerel uzayi).
    static bool AcikMi(Bina b, int s, Parca kanat, float x)
    {
        if (s != b.acikSlot || kanat == null) return false;
        b.acikVar = true;
        b.acikX = x + kanat.sinir.center.x;
        b.acikG = kanat.sinir.size.x;
        b.acikH = kanat.sinir.max.y;
        return true;
    }

    static void BinaKur(Bina b)
    {
        var kit = KitAl(b.tur == "apt" ? "modular_urban_apartments_facade" : "modular_factory_facade");
        var grp = Alt(b.ad, grpBina);
        var f = CepheCercevesi("Cephe", b.A, b.B, b.n, grp);
        int N = Mathf.RoundToInt(f.L / 3f);
        var deg = new Dictionary<Material, Material>();
        Material duvar;
        if (b.tur == "apt")
        {
            var orj = MatYukle(KarantinaKurulum.MatKlasor + "/modular_urban_apartments_facade/modular_urban_apartments_facade_plaster.mat");
            if (b.siva != null) deg[orj] = b.siva;
            duvar = b.siva != null ? b.siva : orj;
            deg[MatYukle(KarantinaKurulum.MatKlasor + "/modular_urban_apartments_facade/modular_urban_apartments_facade_glass.mat")] = mCam;
        }
        else
        {
            var orj = MatYukle(KarantinaKurulum.MatKlasor + "/modular_factory_facade/modular_factory_facade_brick.mat");
            if (b.siva != null) deg[orj] = b.siva;
            duvar = b.siva != null ? b.siva : orj;
            deg[MatYukle(KarantinaKurulum.MatKlasor + "/modular_factory_facade/modular_factory_facade_windows_glass.mat")] = mCam;
        }

        string[] zemin = b.zemin ?? (b.tur == "apt" ? AptZemin(N) : FabZemin(N));
        string[] sutun = b.sutun ?? (b.tur == "apt" ? AptSutunlar(N, b.yanginMerdiveni) : FabSutunlar(N));

        for (int s = 0; s < N; s++)
        {
            float x = -3f * s;
            if (!string.IsNullOrEmpty(zemin[s])) ZeminModul(b, kit, f, s, x, zemin[s], deg);
            for (int k = 1; k < b.kat; k++) UstModul(b, kit, f, s, x, k, sutun[s], deg);
            // tepe taci ve kat kornisi
            if (b.tur == "apt")
            {
                Koy(kit, "cornice_standard_standard_01", f, new Vector3(x, 2.92f, 0), true, deg);
                Koy(kit, "crown_standard_standard_01", f, new Vector3(x, 3f * b.kat, 0), true, deg);
            }
            else
            {
                Koy(kit, "cornice03_standard_standard_01", f, new Vector3(x, 2.96f, 0), true, deg);
                Koy(kit, "cornice01_standard_standard_01", f, new Vector3(x, 3f * b.kat - 0.2f, 0), true, deg);
                Koy(kit, "crown_standard_standard_01", f, new Vector3(x, 3f * b.kat, 0), true, deg);
            }
        }
        Koy(kit, "crown_end_01", f, new Vector3(0, 3f * b.kat, 0), true, deg);
        Koy(kit, "crown_end_02", f, new Vector3(-f.L, 3f * b.kat, 0), true, deg);

        if (b.yanginMerdiveni != null)
            foreach (int s in b.yanginMerdiveni) YanginMerdiveni(f, s, b.kat, grp);

        float H = 3f * b.kat;
        Kutle(b, f, duvar, H, grp);
    }

    static GameObject Koy(Kit kit, string parca, Cerceve f, Vector3 yerel, bool golge, Dictionary<Material, Material> deg, float dikey = 1f)
    {
        var p = kit.Al(parca);
        if (p == null) { L("  eksik parca: " + kit.ad + "/" + parca); return null; }
        return ParcaKoy(p, f.t, yerel, golge, deg, dikey);
    }

    // ---- apartman ---------------------------------------------------------------------------------------
    static string[] AptZemin(int N)
    {
        var z = new string[N];
        int giris = N / 2;
        for (int s = 0; s < N; s++)
        {
            if (s == giris) z[s] = "kapi_buyuk";
            else if (s % 3 == 1) z[s] = Sec("kapi_kucuk2", "kapi_kaydir1", "kapi_kaydir2", "kapi_kucuk1");
            else z[s] = Sans(0.75f) ? "pencere" : "duz";
        }
        return z;
    }

    static string[] AptSutunlar(int N, int[] yangin)
    {
        var desen = Sec(new[] { "buyuk", "cift" }, new[] { "kucuk", "buyuk" }, new[] { "kaydirSol", "buyuk", "kaydirSag" }, new[] { "cift", "kucuk", "cift" });
        var s = new string[N];
        for (int i = 0; i < N; i++) s[i] = desen[i % desen.Length];
        if (N > 4 && Sans(0.5f)) s[0] = "duz";
        if (yangin != null) foreach (int y in yangin) { if (y - 1 >= 0) s[y - 1] = "balkon"; if (y < N) s[y] = "buyuk"; }
        return s;
    }

    static void ZeminModul(Bina b, Kit kit, Cerceve f, int s, float x, string tip, Dictionary<Material, Material> deg)
    {
        if (b.tur == "fab") { FabZeminModul(b, kit, f, s, x, tip, deg); return; }
        string duvar, ek = null, dado = null;
        switch (tip)
        {
            case "kapi_buyuk": duvar = "wall_door_centered_large_01"; ek = "door_centered_large_01"; dado = "dado_door_centered_large_01"; break;
            case "kapi_kucuk1": duvar = "wall_door_centered_small_01"; ek = "door_centered_small_01"; dado = "dado_door_centered_small_01"; break;
            case "kapi_kucuk2": duvar = "wall_door_centered_small_02"; ek = "door_centered_small_02"; dado = "dado_door_centered_small_02"; break;
            case "kapi_kaydir1": duvar = "wall_door_offset_small_01"; ek = "door_offset_small_01"; dado = "dado_door_offset_small_01"; break;
            case "kapi_kaydir2": duvar = "wall_door_offset_small_02"; ek = "door_offset_small_02"; dado = "dado_door_offset_small_02"; break;
            case "pencere": duvar = "wall_window_centered_large_01"; ek = "window_centered_large_01"; break;
            default: duvar = "wall_standard_standard_01"; dado = "dado_standard_standard_01"; break;
        }
        Koy(kit, duvar, f, new Vector3(x, 0, 0), false, deg);
        if (dado != null) Koy(kit, dado, f, new Vector3(x, 0, 0), true, deg);
        if (ek == null) { duzDuvarlar.Add((f.t.TransformPoint(new Vector3(x - 1.5f, 0f, 0f)), f.n, b.ad)); return; }
        var ekP = kit.Al(ek);
        if (AcikMi(b, s, ekP, x))
        {
            if (tip == "kapi_buyuk") duvarFeneriYerleri.Add((f.t.TransformPoint(new Vector3(x - 0.2f, 2.35f, 0)), f.n));
            return;
        }
        bool kucukKapi = tip == "kapi_kucuk2" || tip == "kapi_kaydir1" || tip == "kapi_kaydir2";
        if (kucukKapi && Sans(0.6f) && ekP != null)
        {
            // kapali dukkan: kapi yerine kepenk (ustune tabela / tente gelebilir)
            float cx = x + ekP.sinir.center.x;
            Kepenk("rollershutter_door", f, new Vector3(cx, 0f, -0.01f));
            kepenkOnleri.Add((f.t.TransformPoint(new Vector3(cx, 0, -0.8f)), f.n));
            dukkanUstleri.Add((f.t.TransformPoint(new Vector3(cx, ekP.sinir.max.y, 0f)), f.n, ekP.sinir.size.x, b.ad));
            return;
        }
        if (tip == "pencere" && Sans(0.45f) && ekP != null)
        {
            Kepenk("rollershutter_window_01", f, new Vector3(x + ekP.sinir.center.x, 0.42f, -0.01f));
            kepenkOnleri.Add((f.t.TransformPoint(new Vector3(x + ekP.sinir.center.x, 0, -0.8f)), f.n));
            return;
        }
        Koy(kit, ek, f, new Vector3(x, 0, 0), false, deg);
        if (tip == "kapi_buyuk") duvarFeneriYerleri.Add((f.t.TransformPoint(new Vector3(x - 0.2f, 2.35f, 0)), f.n));
    }

    static void Kepenk(string model, Cerceve f, Vector3 yerel)
    {
        var kit = KitAl(model);
        string ad = Sans(0.5f) ? model + "_graffiti" : model;
        var p = kit.Al(ad) ?? kit.Al(model);
        ParcaKoy(p, f.t, yerel, true);
    }

    static void UstModul(Bina b, Kit kit, Cerceve f, int s, float x, int k, string tip, Dictionary<Material, Material> deg)
    {
        float y = 3f * k;
        string duvar, ek = null;
        if (b.tur == "apt")
        {
            int r = (k == b.kat - 1 && b.kat >= 3) ? 3 : (k == 1 ? 1 : 2);
            switch (tip)
            {
                case "buyuk": duvar = "wall_window_centered_large_0" + r; ek = "window_centered_large_0" + r; break;
                case "kucuk": duvar = "wall_window_centered_small_0" + r; ek = "window_centered_small_0" + r; break;
                case "cift": duvar = "wall_window_centered_double_0" + r; ek = "window_centered_double_0" + r; break;
                case "kaydirSol": duvar = "wall_window_offset_small_0" + (2 * r - 1); ek = "window_offset_small_0" + (2 * r - 1); break;
                case "kaydirSag": duvar = "wall_window_offset_small_0" + (2 * r); ek = "window_offset_small_0" + (2 * r); break;
                case "balkon": { int i = 4 * (r - 1) + 1; string sx = i < 10 ? "0" + i : i.ToString(); duvar = "wall_door_window_small_" + sx; ek = "door_window_small_" + sx; break; }
                default: duvar = "wall_standard_standard_01"; break;
            }
        }
        else
        {
            int kk = Mathf.Clamp(k, 1, 4);
            switch (tip)
            {
                case "fl": duvar = "wall_window_centered_large_0" + kk; ek = "window_centered_large_0" + kk; break;
                case "fm": duvar = "wall_window_centered_medium_0" + kk; ek = "window_centered_medium_0" + kk; break;
                case "fs": duvar = "wall_window_centered_small_0" + kk; ek = "window_centered_small_0" + kk; break;
                case "fd": duvar = "wall_window_centered_double_0" + kk; ek = "window_centered_double_0" + kk; break;
                case "fo": duvar = "wall_window_offset_small_0" + (2 * kk - 1); ek = "window_offset_small_0" + (2 * kk - 1); break;
                case "ftl":
                case "fts":
                {
                    string boy = tip == "ftl" ? "large" : "small";
                    int satir = k == 1 ? 1 : (k == b.kat - 1 ? 5 : (k % 2 == 0 ? 2 : 3));
                    duvar = "wall_window_tall_" + boy + "_0" + satir; ek = "window_tall_" + boy + "_0" + satir; break;
                }
                default: duvar = "wall_standard_standard_01"; break;
            }
        }
        Koy(kit, duvar, f, new Vector3(x, y, 0), false, deg);
        if (ek != null)
        {
            // Pencerelerin bir kismi kirik cam (catlak + delik): cephelerin tekrari kirilsin, terk edilmislik hissi.
            var pen = Koy(kit, ek, f, new Vector3(x, y, 0), false, Sans(0.18f) ? KirikCamli(deg) : deg);
            var ekP = kit.Al(ek);
            if (pen != null && ekP != null && !tip.StartsWith("balkon") && ekP.sinir.size.x > 0.6f)
                pencereler.Add((pen, f.t.TransformPoint(new Vector3(x + ekP.sinir.center.x, y + ekP.sinir.center.y, 0f)), f.n, ekP.sinir.size.x, ekP.sinir.size.y));
        }
        // dis unite klimalar (apartman, duz veya kaydirmali modullerin bos tarafina)
        if (b.tur == "apt" && (tip == "duz" || tip.StartsWith("kaydir")) && Sans(0.35f))
        {
            float yan = tip == "kaydirSol" ? -2.2f : tip == "kaydirSag" ? -0.8f : -1.5f;
            KlimaKoy(f, new Vector3(x + yan, y + 0.9f, 0f));
        }
        if (b.guvenlikIsigi && k == 1 && s % 3 == 1)
            guvenlikIsigiYerleri.Add((f.t.TransformPoint(new Vector3(x - 1.5f, y + 0.6f, 0)), f.n, b.ad.StartsWith("B07")));
    }

    // ---- fabrika ----------------------------------------------------------------------------------------
    static string[] FabZemin(int N)
    {
        var z = new string[N];
        int s = 0;
        while (s < N)
        {
            int kalan = N - s;
            double r = rnd.NextDouble();
            if (kalan >= 3 && r < 0.25) { z[s] = "garaj3"; z[s + 1] = ""; z[s + 2] = ""; s += 3; }
            else if (kalan >= 2 && r < 0.45) { z[s] = Sec("garaj2k", "garaj2o"); z[s + 1] = ""; s += 2; }
            else { z[s] = Sec("kapi_gomme_b", "kapi_gomme_k", "kapi_k", "duz", "duz"); s += 1; }
        }
        return z;
    }

    static string[] FabSutunlar(int N)
    {
        var desen = Sec(new[] { "fl", "fl", "fd" }, new[] { "ftl", "duz", "ftl" }, new[] { "fm", "fs", "fm" }, new[] { "fd", "fo" }, new[] { "fts", "fm" });
        var s = new string[N];
        for (int i = 0; i < N; i++) s[i] = desen[i % desen.Length];
        return s;
    }

    static void FabZeminModul(Bina b, Kit kit, Cerceve f, int s, float x, string tip, Dictionary<Material, Material> deg)
    {
        string duvar, ek = null;
        switch (tip)
        {
            case "garaj3": duvar = "wall_door_garage_double_01"; ek = "door_garage_double_01"; break;
            case "garaj2k": duvar = "wall_door_garage_door_01"; ek = "door_garage_door_01"; break;
            case "garaj2o": duvar = "wall_door_garage_centered_01"; ek = "door_garage_centered_01"; break;
            case "kapi_gomme_b": duvar = "wall_door_recessed_large_01"; ek = "door_recessed_large_01"; break;
            case "kapi_gomme_k": duvar = "wall_door_recessed_small_01"; ek = "door_recessed_small_01"; break;
            case "kapi_k": duvar = "wall_door_centered_small_01"; ek = "door_centered_small_01"; break;
            default: duvar = "wall_standard_standard_01"; break;
        }
        Koy(kit, duvar, f, new Vector3(x, 0, 0), false, deg);
        if (ek == null) duzDuvarlar.Add((f.t.TransformPoint(new Vector3(x - 1.5f, 0f, 0f)), f.n, b.ad));
        string dado = "dado_" + duvar.Substring(5);
        if (kit.Al(dado) == null) dado = dado.Replace("door_garage", "garage");
        if (kit.Al(dado) != null) Koy(kit, dado, f, new Vector3(x, 0, 0), true, deg);
        if (ek == null) return;
        if (AcikMi(b, s, kit.Al(ek), x))
        {
            if (b.ad.StartsWith("B22")) garajMerkez = f.t.TransformPoint(new Vector3(b.acikX, 0, 0));   // garajdaki titrek ampul icin
            return;   // kapi acik: zombiler buradan cikar
        }
        Koy(kit, ek, f, new Vector3(x, 0, 0), false, deg);
    }

    // ---- bina kutlesi ------------------------------------------------------------------------------------
    // Cephe duzleminin 0.6 m arkasindan baslayan kutu: golgeyi o dusurur, pencerelerden karanlik ic gorunur.
    static void Kutle(Bina b, Cerceve f, Material duvar, float H, Transform grp)
    {
        float tepe = H + 0.45f;
        if (b.acikVar)
        {
            // acik kapi/garaj: acikligin iki yani ve ustu kutle, arkasinda karanlik oda (zemin, tavan, arka duvar).
            // Oda acikliktan biraz genis: zombiler karanliktan cikarken kapi kenarina takilmasin.
            float g0 = b.acikX - b.acikG * 0.5f, g1 = b.acikX + b.acikG * 0.5f, kapiUst = b.acikH;
            float o0 = g0 - 0.6f, o1 = g1 + 0.6f, odaDerin = Mathf.Min(b.odaDerinligi, b.derinlik - 0.5f), odaUst = kapiUst + 0.4f;
            const float duvarK = 1.2f;   // cephe duzleminden on duvarin arka yuzune
            Vector3 sag = f.t.right;      // cephe yerel +x (dunyada)
            // on duvar: acikligin iki yani ve lentosu
            KutleParca(b.ad + "_Kutle_OnA", f, new Vector3(-f.L, 0, 0.6f), new Vector3(g0, tepe, duvarK), duvar, grp, true);
            KutleParca(b.ad + "_Kutle_OnB", f, new Vector3(g1, 0, 0.6f), new Vector3(0, tepe, duvarK), duvar, grp, true);
            KutleParca(b.ad + "_Kutle_Lento", f, new Vector3(g0, kapiUst, 0.6f), new Vector3(g1, tepe, duvarK), duvar, grp, true, altYuz: true);
            // odanin iki yanindaki ve ustundeki kutle (odaya bakan yuzleri karanlik)
            KutleParca(b.ad + "_Kutle_A", f, new Vector3(-f.L, 0, duvarK), new Vector3(o0, tepe, b.derinlik), duvar, grp, true, karanlikYuz: sag);
            KutleParca(b.ad + "_Kutle_B", f, new Vector3(o1, 0, duvarK), new Vector3(0, tepe, b.derinlik), duvar, grp, true, karanlikYuz: -sag);
            KutleParca(b.ad + "_Kutle_OdaUstu", f, new Vector3(o0, odaUst, duvarK), new Vector3(o1, tepe, b.derinlik), mIc, grp, false, altYuz: true);
            KutleParca(b.ad + "_Kutle_OdaArkasi", f, new Vector3(o0, 0, odaDerin), new Vector3(o1, odaUst, b.derinlik), mIc, grp, false);
            // yurunebilir oda zemini (kaldirim/yol hizasinda), cephe duzleminin hemen onunden baslar
            float tabanY = f.t.position.y;
            Vector3 za = f.t.TransformPoint(new Vector3(o0, 0, -0.05f)), zb = f.t.TransformPoint(new Vector3(o1, 0, odaDerin));
            var zemin = Kutu(b.ad + "_Oda_Zemin", new Vector3(Mathf.Min(za.x, zb.x), tabanY - 0.5f, Mathf.Min(za.z, zb.z)),
                             new Vector3(Mathf.Max(za.x, zb.x), tabanY, Mathf.Max(za.z, zb.z)), mBeton, mBeton, 2f, grp);
            zemin.tag = "Yol";
            // dogma noktasi odanin ortasinda, karanligin icinde (kapidan derinligin ~%60'i kadar iceride)
            Vector3 dogma = f.t.TransformPoint(new Vector3(b.acikX, 0.2f, Mathf.Min(odaDerin * 0.6f, odaDerin - 1.2f)));
            Vector3 kapi = f.t.TransformPoint(new Vector3(b.acikX, 0f, 0f));
            acikOdalar.Add((dogma, kapi, f.n, b.ad, b.acikH));
        }
        else KutleParca(b.ad + "_Kutle", f, new Vector3(-f.L, 0, 0.6f), new Vector3(0, tepe, b.derinlik), duvar, grp, true);
        // uc kapaklari: cephe duzlemi ile kutle arasindaki 0.6 m'lik boslugu kapatir
        KutleParca(b.ad + "_Kapak_0", f, new Vector3(-0.3f, 0, 0.02f), new Vector3(0, H + 0.3f, 0.62f), duvar, grp, false);
        KutleParca(b.ad + "_Kapak_1", f, new Vector3(-f.L, 0, 0.02f), new Vector3(-f.L + 0.3f, H + 0.3f, 0.62f), duvar, grp, false);
    }

    // karanlikYuz verilirse karanlik ic malzeme o yondeki yuze (acik odaya bakan yan duvar) uygulanir; yoksa onKaranlik
    // ile caddeye bakan yuze (pencerelerin arkasi).
    static void KutleParca(string ad, Cerceve f, Vector3 yerelMin, Vector3 yerelMax, Material m, Transform grp, bool onKaranlik, bool altYuz = false,
                           Vector3? karanlikYuz = null)
    {
        Vector3 a = f.t.TransformPoint(yerelMin), c = f.t.TransformPoint(yerelMax);
        Vector3 mn = Vector3.Min(a, c), mx = Vector3.Max(a, c);
        mn.y = Mathf.Min(a.y, c.y) - (yerelMin.y <= 0.001f ? f.t.position.y : 0f); // kutleler yere kadar insin
        var go = karanlikYuz.HasValue
            ? Kutu(ad, mn, mx, m, m, 3f, grp, true, mIc, karanlikYuz.Value, altYuz)
            : Kutu(ad, mn, mx, m, m, 3f, grp, true, onKaranlik ? mIc : null, f.n, altYuz);
        Yurunmez(go);
    }

    // ---- yangin merdiveni --------------------------------------------------------------------------------
    static void YanginMerdiveni(Cerceve f, int sinirSlot, int kat, Transform grp)
    {
        var kit = KitAl("modular_fire_escape");
        var g = new GameObject("YanginMerdiveni").transform;
        g.SetParent(f.t, false);
        g.localPosition = new Vector3(-3f * sinirSlot, 0, -0.80f);   // arka kenari duvara (z=0) dayanir
        g.localRotation = Quaternion.identity;
        float D = 3f;                       // kat yuksekligi; kit merdiveni 4 m, 0.75 ile basilir
        for (int k = 1; k < kat; k++)
        {
            float y = D * k + 0.0f;
            bool alt = k == 1;
            var plat = kit.Al(alt ? "modular_fire_escape_platform_bottom" : "modular_fire_escape_platform_middle");
            var kor = kit.Al(alt ? "modular_fire_escape_railing_bottom" : "modular_fire_escape_railing_middle");
            ParcaKoy(plat, g, new Vector3(plat.poz.x, y - plat.sinir.max.y, plat.poz.z), true);
            ParcaKoy(kor, g, new Vector3(kor.poz.x, y - kor.sinir.min.y, kor.poz.z), true);
            if (k < kat - 1)
            {
                var mer = kit.Al("modular_fire_escape_stairs");
                float olc = D / mer.sinir.size.y;
                ParcaKoy(mer, g, new Vector3(mer.poz.x, y - mer.sinir.min.y * olc, mer.poz.z), true, null, olc);
            }
        }
    }

    // ---- zemin ----------------------------------------------------------------------------------------
    static void Zemin()
    {
        // gorsel taban: binalarin arkasi / bosluklar (carpismasiz, NavMesh'e girmez)
        Kutu("Taban", new Vector3(-75, -0.8f, -90), new Vector3(80, -0.04f, 120), mToprak, mToprak, 1.3f, grpZemin, false, golge: false);
        Yol("AnaYol", -5f, 5f, -63f, 93f, mAsfalt);
        Yol("AraYol_Bati", -45f, -5f, 38f, 46f, mAsfalt);
        Yol("AraYol_Dogu", 5f, 45f, 38f, 46f, mAsfalt);
        Yol("Avlu_Zemin", 45f, 62f, 27f, 57f, mMoloz, 2f);
        const float B = 0.25f; // bordur genisligi
        // kaldirimlar (bordur tarafi iceriden kesik)
        Kaldirim("Kaldirim_BatiGuney", -9f, -5f - B, -63f, 38f - B);
        Kaldirim("Kaldirim_BatiKuzey", -9f, -5f - B, 46f + B, 93f);
        Kaldirim("Kaldirim_DoguGuney", 5f + B, 9f, -63f, 38f - B);
        Kaldirim("Kaldirim_DoguKuzey", 5f + B, 9f, 46f + B, 93f);
        Kaldirim("Kaldirim_AraGB", -45f, -9f, 36f, 38f - B);
        Kaldirim("Kaldirim_AraKB", -45f, -9f, 46f + B, 48f);
        Kaldirim("Kaldirim_AraGD", 9f, 45f, 36f, 38f - B);
        Kaldirim("Kaldirim_AraKD", 9f, 45f, 46f + B, 48f);
        // bordurler
        Bordur("Bordur_B1", -5f - B, -5f, -63f, 38f); Bordur("Bordur_B2", -5f - B, -5f, 46f, 93f);
        Bordur("Bordur_D1", 5f, 5f + B, -63f, 38f); Bordur("Bordur_D2", 5f, 5f + B, 46f, 93f);
        Bordur("Bordur_GB", -45f, -5f - B, 38f - B, 38f); Bordur("Bordur_KB", -45f, -5f - B, 46f, 46f + B);
        Bordur("Bordur_GD", 5f + B, 45f, 38f - B, 38f); Bordur("Bordur_KD", 5f + B, 45f, 46f, 46f + B);
        // avlu yan duvarlari (tel orgunun arkasindan bakinca bosluk gorunmesin)
        var tugla = mTuglaIsli;
        Kutu("Avlu_Duvar_G", new Vector3(45f, 0, 26.6f), new Vector3(62f, 4.2f, 27f), tugla, tugla, 3f, grpZemin);
        Kutu("Avlu_Duvar_K", new Vector3(45f, 0, 57f), new Vector3(62f, 4.2f, 57.4f), tugla, tugla, 3f, grpZemin);
    }

    static void Yol(string ad, float x0, float x1, float z0, float z1, Material m, float doku = 3f)
    {
        var go = Kutu(ad, new Vector3(x0, -0.5f, z0), new Vector3(x1, 0f, z1), m, m, doku, grpZemin);
        go.tag = "Yol";
    }

    static void Kaldirim(string ad, float x0, float x1, float z0, float z1)
    {
        var go = Kutu(ad, new Vector3(x0, -0.5f, z0), new Vector3(x1, 0.15f, z1), mKaldirim, mBeton, 1.8f, grpZemin);
        go.tag = "Yol";
    }

    static void Bordur(string ad, float x0, float x1, float z0, float z1)
    {
        var go = Kutu(ad, new Vector3(x0, -0.5f, z0), new Vector3(x1, 0.17f, z1), mBeton, mBeton, 1.5f, grpZemin);
        go.tag = "Yol";
    }
}
