using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Oge = IcIceTarama.Oge;

// SampleScene'de (Şehir) iç içe geçmiş nesneleri düzeltir (17.11). Tekrar çalışsa aynı sonucu verir; SehriDuzenle sonunda da çağrılır.
//  1) Houses_Pack evleri: House_N altındaki _lod_0 / _lod_1 / _lod_2 üç kopya aynı anda çiziliyordu (üst üste üç ev) -> tek LODGroup (yakında lod_0)
//  2) tel çit parçaları evin içinden geçiyordu (güneydoğu House_1) -> evin içindeki parçalar kalkar; üst üste duran çift çit direkleri tek olur
//  3) otobüs çite, direk park arabasına, koniler bariyere, siper eve gömülüydü -> en kısa mesafede ayrılıyor (ölçüyle, her yeri kontrol ederek)
//  4) duvarlara 0.3 m'den fazla gömülen otlar / çalılar kalkar
// Ölçüm: IcIceTarama (köşe noktalarının karşı ağa işaretli mesafesi). Menü: Oyun > Sehir Haritasi > Ic ice nesneleri duzelt
// batch: -executeMethod SehirIcIce.Batch [-icOut <klasor>] [-icKaydet 0]
public static class SehirIcIce
{
    public const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const float Esik = 0.12f;          // bundan az batma iç içe sayılmaz
    const float BitkiEsigi = 0.3f;     // ot / çalı duvara bu kadar gömülürse kalkar
    const float CitEvEsigi = 0.6f;     // çit parçası evin içine bu kadar girmişse kalkar

    [MenuItem("Oyun/Sehir Haritasi/Ic ice nesneleri duzelt")]
    static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        var log = Duzelt(sahne);
        if (log.Count > 0) { EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne); AssetDatabase.SaveAssets(); }
        Debug.Log("[SehirIcIce] " + (log.Count == 0 ? "degisiklik yok (zaten duzgun)" : string.Join("\n", log)));
    }

    public static void Batch()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-icOut") ?? "SehirIcIce";
        bool kaydet = (Arg("-icKaydet") ?? "1") != "0";
        Directory.CreateDirectory(cikti);
        try
        {
            var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            var log = Duzelt(sahne);
            if (log.Count > 0 && kaydet)
            {
                EditorSceneManager.MarkSceneDirty(sahne);
                EditorSceneManager.SaveScene(sahne);
                AssetDatabase.SaveAssets();
                // taşınan / kalkan nesneler occlusion verisini eskitir
                OklusyonYenile.Yenile(sahne);
                log.Add("Occlusion culling verisi yeniden hesaplandi");
            }
            File.WriteAllText(Path.Combine(cikti, "ic_ice_duzeltme.txt"), log.Count == 0 ? "degisiklik yok\n" : string.Join("\n", log) + "\n", new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    static GameObject Bul(string yol) => GameObject.Find(yol);

    // sahnede değişiklik yapıldıysa satırlar döner (boş = zaten düzgün)
    public static List<string> Duzelt(Scene sahne)
    {
        var log = new List<string>();
        int lodSayisi = EvLodlari(log);
        if (lodSayisi > 0)
        {
            // artık LOD0 dışındakilerin çarpıştırıcısı gerekmez (üç kopyanın üçü de çarpışıyordu, yer yer 40 cm taşıyordu)
            foreach (var s in SehirCarpistirici.Duzelt(sahne)) log.Add(s);
        }
        Physics.SyncTransforms();

        var dunya = IcIceTarama.Topla().Where(o => !IcIceTarama.Zemin(o)).ToList();
        CitlariTemizle(dunya, log);
        Physics.SyncTransforms();

        // ayrılacaklar: yol, denenecek yönler, en fazla kaydırma
        Ayir("Çevre_Elemanları/Bus_2", new[] { Vector3.forward }, 8f, dunya, log);
        Ayir("Çevre_Elemanları/ParkLamp (6)", new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }, 4f, dunya, log);
        Ayir("Çevre_Elemanları/RoadCone_A", new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }, 2f, dunya, log);
        Ayir("Çevre_Elemanları/RoadCone_A (1)", new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }, 2f, dunya, log);
        Ayir("Sehir_Dolgu/Esyalar/BaslangicUssu/Sehir_Siper_Arka_Bati", new[] { Vector3.forward, Vector3.back }, 3f, dunya, log);
        Ayir("Çevre_Elemanları/RoadBlock_D (1)", new[] { Vector3.back, Vector3.forward }, 2f, dunya, log);
        Physics.SyncTransforms();

        Bitkiler(dunya, log);
        return log;
    }

    // ------------------------------------------------------------------ 1) evlerin LOD'ları
    static int EvLodlari(List<string> log)
    {
        int degisen = 0;
        var kok = Bul("Çevre_Elemanları");
        if (kok == null) { log.Add("! Çevre_Elemanları bulunamadi"); return 0; }
        foreach (Transform ev in kok.transform)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(ev.name, @"^House_\d+$")) continue;
            Renderer Lod(int n)
            {
                var t = ev.Find(ev.name + "_lod_" + n);
                return t != null ? t.GetComponent<MeshRenderer>() : null;
            }
            Renderer r0 = Lod(0), r1 = Lod(1), r2 = Lod(2);
            var seviyeler = new List<Renderer> { r0, r1, r2 }.Where(r => r != null).ToList();
            if (r0 == null || seviyeler.Count < 2) continue;
            var mevcut = ev.GetComponent<LODGroup>();
            if (mevcut != null && mevcut.lodCount == seviyeler.Count && mevcut.GetLODs()[0].renderers.Contains(r0)) continue;

            // çocuklardaki tek seviyeli eski gruplar (lod_0 ve lod_1 ayri ayri) kalkar
            int silinen = 0, kapatilan = 0;
            foreach (var lg in ev.GetComponentsInChildren<LODGroup>(true))
            {
                if (lg.transform == ev) continue;
                try { Undo.DestroyObjectImmediate(lg); silinen++; }
                catch (Exception) { lg.enabled = false; kapatilan++; }
            }
            var yeni = mevcut != null ? mevcut : Undo.AddComponent<LODGroup>(ev.gameObject);
            // yakında / orta mesafede lod_0 (ev ekranin %20'sinden buyukken), uzakta sirayla sadeleri, %0.6'nin altinda kes
            float[] gecis = seviyeler.Count == 3 ? new[] { 0.20f, 0.08f, 0.006f } : new[] { 0.12f, 0.006f };
            var lods = new LOD[seviyeler.Count];
            for (int i = 0; i < lods.Length; i++) lods[i] = new LOD(gecis[i], new[] { seviyeler[i] });
            yeni.SetLODs(lods);
            yeni.fadeMode = LODFadeMode.None;
            yeni.RecalculateBounds();
            degisen++;
            string uc = string.Join(", ", seviyeler.Select(r => r.name + " " + r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 + " ucgen"));
            log.Add($"+ {ev.name}: {seviyeler.Count} ust uste cizilen LOD ({uc}) tek LODGroup oldu (gecis {string.Join(" / ", gecis.Select(g => g.ToString("0.###")))}); eski grup silinen {silinen}, kapatilan {kapatilan}");
        }
        return degisen;
    }

    // ------------------------------------------------------------------ 2) çit parçaları
    static void CitlariTemizle(List<Oge> dunya, List<string> log)
    {
        var citler = dunya.Where(o => o.yol.Contains("/Kucultme_Citler/")).ToList();
        var evler = dunya.Where(o => o.yol.StartsWith("Çevre_Elemanları/House_") && o.ad.EndsWith("_lod_0")).ToList();
        var gidecek = new List<Oge>();
        foreach (var c in citler)
            foreach (var e in evler)
            {
                var k = IcIceTarama.KesisimBoyut(c.b, e.b);
                if (k[0] <= 0.04f || k[1] <= 0.04f || k[2] <= 0.04f) continue;
                float d = IcIceTarama.Derinlik(c, e, out Vector3 yer);
                if (d >= CitEvEsigi) { gidecek.Add(c); log.Add($"- cit parcasi {c.yol} evin icinden geciyordu ({e.birimAdi}, batma {d:F2} m, yer {IcIceTarama.F(yer)})"); break; }
            }
        // ust uste duran direkler (iki cit parcasinin ortak ucu): ikincisi kalkar
        var sirali = citler.Where(c => !gidecek.Contains(c)).OrderBy(c => c.b.center.x).ToList();
        for (int i = 0; i < sirali.Count; i++)
            for (int j = i + 1; j < sirali.Count && sirali[j].b.center.x - sirali[i].b.center.x < 0.06f; j++)
            {
                var a = sirali[i]; var b = sirali[j];
                if (a.mesh != b.mesh || gidecek.Contains(b) || gidecek.Contains(a)) continue;
                if (Vector3.Distance(a.b.center, b.b.center) > 0.06f || Vector3.Distance(a.b.size, b.b.size) > 0.05f) continue;
                gidecek.Add(b);
                log.Add($"- cit diregi {b.yol} ayni yerde ikinci kopya (ilki {a.yol})");
            }
        foreach (var g in gidecek.Distinct())
        {
            if (g.t == null) continue;
            Undo.DestroyObjectImmediate(g.t.gameObject);
        }
        foreach (var g in gidecek) dunya.Remove(g);
    }

    // ------------------------------------------------------------------ 3) ayırma
    static float Ceza(List<Oge> benim, List<Oge> digerler)
    {
        float en = 0f;
        foreach (var a in benim)
        {
            IcIceTarama.Sifirla(a);
            foreach (var o in digerler)
            {
                var k = IcIceTarama.KesisimBoyut(a.b, o.b);
                if (k[0] <= 0f || k[1] <= 0f || k[2] <= 0f) continue;
                float d = IcIceTarama.Derinlik(a, o, out _);
                if (d > en) en = d;
            }
        }
        return en;
    }

    // nesneyi verilen yönlerde en kısa mesafede, hiçbir şeye batmayacak yere taşır (yatay; yükseklik aynı)
    static bool Ayir(string yol, Vector3[] yonler, float azami, List<Oge> dunya, List<string> log)
    {
        var go = Bul(yol);
        if (go == null) { log.Add("! bulunamadi (atlandi): " + yol); return false; }
        var t = go.transform;
        var benimBirim = IcIceTarama.Birim(t);
        var benimT = new HashSet<Transform>(t.GetComponentsInChildren<Transform>(true));
        var benim = t.GetComponentsInChildren<MeshRenderer>(false)
            .Where(r => r.enabled && r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null).Select(IcIceTarama.Yeni).ToList();
        if (benim.Count == 0) return false;
        // yakin cevre: nesnenin birlesik kutusunun azami kadar genisletilmisi
        var kutu = benim[0].r.bounds; foreach (var o in benim) kutu.Encapsulate(o.r.bounds);
        kutu.Expand(azami * 2f + 2f);
        var digerler = dunya.Where(o => o.t != null && !benimT.Contains(o.t) && IcIceTarama.Birim(o.t) != benimBirim && o.b.Intersects(kutu)).ToList();
        Vector3 ilk = t.position;
        float d0 = Ceza(benim, digerler);
        if (d0 < Esik) { return false; }

        Vector3 enYon = Vector3.zero; float enD = float.MaxValue;
        foreach (var y in yonler)
        {
            for (float d = 0.2f; d <= azami + 1e-3f && d < enD; d += 0.2f)
            {
                t.position = ilk + y * d;
                if (Ceza(benim, digerler) < 0.03f) { enYon = y; enD = d; break; }
            }
        }
        t.position = ilk;
        if (enD == float.MaxValue) { Ceza(benim, digerler); log.Add($"! {yol}: {azami} m icinde ayrilmadi, yerinde birakildi (batma {d0:F2} m)"); return false; }
        // payi: 15 cm daha, yine temizse
        Undo.RecordObject(t, "Ic ice ayir");
        t.position = ilk + enYon * (enD + 0.15f);
        float d1 = Ceza(benim, digerler);
        if (d1 >= 0.03f) { t.position = ilk + enYon * enD; d1 = Ceza(benim, digerler); }
        log.Add($"~ {yol}: {IcIceTarama.F(enYon)} yonunde {(t.position - ilk).magnitude:F2} m kaydirildi (batma {d0:F2} -> {d1:F2} m)");
        return true;
    }

    // ------------------------------------------------------------------ 4) bitkiler
    static void Bitkiler(List<Oge> dunya, List<string> log)
    {
        // duvara, eve, kutuya, varile, saksıya gömülen otlar kalkar (çit ve lambalar otun içinden geçebilir)
        var bitkiAdi = new System.Text.RegularExpressions.Regex("plant|bush|tree|flower|shrub|grass|weed|nettle", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        bool Yapi(Oge o)
        {
            if (o.kategori == "Sehir_Dolgu/Binalar" || o.kategori == "Sehir_Dolgu/Devrilenler") return true;
            if (o.kategori == "Sehir_Dolgu/Esyalar") return !o.yol.Contains("Kucultme_Citler");
            if (!o.yol.StartsWith("Çevre_Elemanları/")) return false;
            // saksının kendisi sayılır, içindeki çalı / ağaç sayılmaz
            if (o.mesh.StartsWith("PlantPot")) return true;
            return !bitkiAdi.IsMatch(o.birimAdi.Substring(o.birimAdi.LastIndexOf('/') + 1)) && !bitkiAdi.IsMatch(o.mesh);
        }
        var yapilar = dunya.Where(Yapi).ToList();
        var bitkiler = dunya.Where(o => o.kategori == "Sehir_Dolgu/Bitkiler").ToList();
        var gidecek = new HashSet<Transform>();
        foreach (var b in bitkiler)
        {
            float en = 0f; string kim = null;
            foreach (var y in yapilar)
            {
                var k = IcIceTarama.KesisimBoyut(b.b, y.b);
                if (k[0] <= 0.04f || k[1] <= 0.04f || k[2] <= 0.04f) continue;
                float d = IcIceTarama.Derinlik(b, y, out _);
                if (d > en) { en = d; kim = y.birimAdi; }
            }
            if (en >= BitkiEsigi && gidecek.Add(b.birim)) log.Add($"- {b.birimAdi} {IcIceTarama.F(b.b.center)} duvara {en:F2} m gomuluydu ({kim})");
        }
        foreach (var t in gidecek) if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
    }
}
