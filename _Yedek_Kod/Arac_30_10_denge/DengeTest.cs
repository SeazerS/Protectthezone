using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Gelistirme araci (SADECE kopyada): denge dogrulamasi. Sahneyi Play modunda acar, "oyuncu botu" gercek silahlarla
// (AtesEt / sarjor animasyonu / kamera tepmesi) zombilere ates eder, bomba atar (BombaAtici), kutulara "gider"
// (yol suresi kadar bekleyip alir), Y ile iyilesir; 5 dalga + boss sonuna kadar oynar. Her dalga icin sure, sizinti,
// en dusuk cubuk, atis / mermi / bomba / kit sayilari ve zombilerin yuruyus sureleri kaydedilir.
// -dtOut <klasor> -dtSahne <yol> [-dtIsabet 1.0] [-dtVerim 0.72] [-dtTohum 1] [-dtAzamiSn 2400]
public static class DengeTest
{
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    static string cikti, sahne;
    static float isabetCarpani = 1f, verim = 0.72f, azamiSn = 2400f;
    static int tohum = 1;
    static System.Random rnd;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder zombiTsv = new StringBuilder();
    static int kare;
    static bool hazir;

    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static Transform oyuncu;
    static float kosu = 9f;
    static Vector3[] saldiriNoktalari;

    // silah isabet modeli: taban isabet (<=15 m), kafa olasiligi, etkili menzil (bu mesafede isabet %50'ye iner)
    static readonly float[] Isabet = { 0.50f, 1f, 0.62f, 0.80f };
    static readonly float[] Kafa = { 0.12f, 0.10f, 0.20f, 0.35f };
    static readonly float[] Menzil = { 70f, 22f, 50f, 150f };
    static readonly string[] SilahAdi = { "Keles", "Pompali", "Magnum", "Sniper" };

    // bot durumu
    static int silah;
    static float gecisBitis = -1f, yolculukBitis = -1f, sonrakiAtis, dolumBaslangic = -1f, hedefTepki, sonKutuKarari;
    static int seriSayac;
    static Collider yolculukKutu;
    static string yolculukTur;
    static Dusman hedef;
    static Vector3 bombaNisan; static bool bombaNisanVar; static float bombaBaslangic;
    // durma yerleri: baslangic + yanlar + savunma noktalarinin onu (jeneratorun arkasindan duvardaki zombi gorunmuyor;
    // oyuncu gorus almak icin yer degistirir)
    static readonly List<Vector3> yerler = new List<Vector3>();
    static int yerIndeksi; static float sonYerKarari; static int yerDegisimi;

    class Kayit { public string ad; public float dogum, olum = -1f; public bool duvar; public int dalga; }
    static readonly Dictionary<Dusman, Kayit> kayitlar = new Dictionary<Dusman, Kayit>();
    static readonly List<Dusman> gecici = new List<Dusman>();

    class Dalga
    {
        public int no; public float bas, bitis = -1f, enDusukBar = 1f; public int dogan, oldurulen, duvar, darbe, kutu, kit, bombaKutu, kitKullanim, bomba;
        public int[] atis = new int[4]; public float bossGelis = -1f, bossOlum = -1f; public float bossDuvar = -1f;
    }
    static readonly List<Dalga> dalgalar = new List<Dalga>();
    static Dalga su;
    static int sonAsama = -1;
    static float sonBar = 1f;

    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-dtOut") ?? "DengeTest";
        sahne = Arg("-dtSahne") ?? "Assets/KarantinaSokagi/KarantinaSokagi.unity";
        isabetCarpani = float.Parse(Arg("-dtIsabet") ?? "1", C);
        verim = float.Parse(Arg("-dtVerim") ?? "0.72", C);
        tohum = int.Parse(Arg("-dtTohum") ?? "1", C);
        azamiSn = float.Parse(Arg("-dtAzamiSn") ?? "2400", C);
        rnd = new System.Random(tohum);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Statik();
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[{Time.time,7:F1}] {s}");

    static void Statik()
    {
        var g = Object.FindObjectOfType<GameManager>();
        sb.AppendLine($"SAHNE {sahne}  isabet x{isabetCarpani} verim {verim} tohum {tohum}");
        foreach (var ap in g.EnemyAttackPoint)
        {
            var uz = new List<float>();
            for (int s = 0; s < g.EnemySpawnPoint.Length; s++)
            {
                var path = new NavMeshPath();
                Vector3 sp = g.EnemySpawnPoint[s].transform.position;
                NavMesh.SamplePosition(sp, out NavMeshHit sh, 10f, NavMesh.AllAreas);
                NavMesh.SamplePosition(ap.transform.position, out NavMeshHit ah, 10f, NavMesh.AllAreas);
                NavMesh.CalculatePath(sh.position, ah.position, NavMesh.AllAreas, path);
                float u = 0f; for (int i = 1; i < path.corners.Length; i++) u += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                uz.Add(u);
            }
            sb.AppendLine($"yol -> {ap.name}: " + string.Join(" ", uz.Select(u => u.ToString("F0", C))) + $" m (ort {uz.Average():F0})");
        }
        var fp = Object.FindObjectOfType<FirstPersonController>();
        if (fp != null) sb.AppendLine($"oyuncu {fp.transform.position.ToString("F1")} yurume {fp.MoveSpeed} kosu {fp.SprintSpeed}");
    }

    static object Al(object o, string ad) => o.GetType().GetField(ad, Ozel)?.GetValue(o) ?? o.GetType().BaseType.GetField(ad, Ozel).GetValue(o);
    static void Ver(object o, string ad, object d) { var f = o.GetType().GetField(ad, Ozel) ?? o.GetType().BaseType.GetField(ad, Ozel); f.SetValue(o, d); }
    static object Cagir(object o, string ad, params object[] p)
    {
        var t = o.GetType();
        MethodInfo m = null;
        while (t != null && m == null) { m = t.GetMethod(ad, Ozel); t = t.BaseType; }
        return m.Invoke(o, p);
    }

    static string Tur(Dusman d)
    {
        string n = d.name;
        if (n.Contains("Girlscout")) return "Izci";
        if (n.Contains("Zombiegirl")) return "Kadin";
        if (n.Contains("copzombie")) return "Polis";
        if (n.Contains("Warzombie")) return "Asker";
        if (n.Contains("Parasite")) return "Parazit";
        if (n.Contains("Pumpkinhulk")) return "Dev";
        if (n.Contains("enes_baba")) return "BOSS";
        return n.Replace("(Clone)", "");
    }

    static float EnYakinSaldiriNoktasi(Vector3 p) => saldiriNoktalari.Min(s => Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(s.x, 0, s.z)));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 50; return; }
            if (!hazir)
            {
                if (kare < 30 || GameManager.Instance == null) return;
                hazir = true;
                gm = GameManager.Instance;
                fpc = Object.FindObjectOfType<FirstPersonController>();
                cam = gm.benimCam;
                oyuncu = fpc.transform;
                kosu = Mathf.Min(fpc.SprintSpeed, 30f) * 0.75f;   // donusler / engeller
                saldiriNoktalari = gm.EnemyAttackPoint.Select(p => p.transform.position).ToArray();
                foreach (var w in gm.Weapons) foreach (var an in w.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Cagir(gm, "WeaponsChanged", 0);
                silah = 0;
                YerleriKur();
                L($"basladi: baslangic mermi {string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)} kosu(etkin) {kosu:F1}; durma yerleri {yerler.Count}: {string.Join(" ", yerler.Select(y => y.ToString("F0")))}");
                return;
            }

            if (gm.WinPanel.activeSelf || gm.GameOverPanel.activeSelf) { Bitir(gm.WinPanel.activeSelf ? "KAZANDI" : "KAYBETTI"); return; }
            if (Time.time > azamiSn) { Bitir("ZAMAN ASIMI"); return; }

            // dalga degisimi
            int asama = (int)Al(gm, "currentStageIndex");
            if (asama != sonAsama)
            {
                if (su != null) DalgaKapat();
                sonAsama = asama;
                su = new Dalga { no = asama + 1, bas = Time.time };
                dalgalar.Add(su);
                var sd = gm.Stages[asama];
                L($"===== DALGA {su.no}: {sd.ToplamZombi} zombi, aralik {sd.spawnInterval}x{gm.dogumAralikCarpani} grup {sd.enemiesPerSpawn} sinir {sd.azamiCanli} can x{sd.canCarpani} hasar x{sd.hasarCarpani} boss {(sd.bossPrefab != null)} kutu [{string.Join(",", sd.kutuMermi)}] kit %{sd.saglikKitiOrani * 100:0}");
            }

            // cubuk
            float bar = gm.HealtBar.fillAmount;
            if (bar < sonBar - 0.0001f) su.darbe++;
            su.enDusukBar = Mathf.Min(su.enDusukBar, bar);
            sonBar = bar;

            // zombiler
            gecici.Clear();
            gecici.AddRange(Object.FindObjectsOfType<Dusman>());
            foreach (var d in gecici)
            {
                if (kayitlar.ContainsKey(d)) continue;
                var k = new Kayit { ad = Tur(d), dogum = Time.time, dalga = su.no };
                kayitlar[d] = k; su.dogan++;
                if (k.ad == "BOSS") su.bossGelis = Time.time;
                Dusman dd = d;
                d.Oldu += () =>
                {
                    k.olum = Time.time;
                    k.duvar = dd.heal > 0f && EnYakinSaldiriNoktasi(dd.transform.position) < 4.5f;
                    var dl = dalgalar.LastOrDefault(x => x.no == k.dalga) ?? su;
                    if (k.duvar) dl.duvar++; else dl.oldurulen++;
                    if (k.ad == "BOSS") dl.bossOlum = Time.time;
                    zombiTsv.AppendLine($"{k.dalga}\t{k.ad}\t{k.dogum.ToString("F1", C)}\t{k.olum.ToString("F1", C)}\t{(k.olum - k.dogum).ToString("F1", C)}\t{(k.duvar ? "DUVAR" : "OLDU")}");
                };
            }
            // boss duvara vardi mi
            if (su.bossGelis >= 0f && su.bossDuvar < 0f)
            {
                var boss = gecici.FirstOrDefault(d => Tur(d) == "BOSS" && !d.OlduMu);
                if (boss != null && boss.SaldiriyorMu) { su.bossDuvar = Time.time; L($"boss duvarda ({Time.time - su.bossGelis:F0} sn yurudu), can {boss.heal:F0}"); }
            }

            // iyilesme: cubuk %50 alti
            if (bar < 0.5f && Kaynaklar.Al(Kaynaklar.Saglik) > 0 && gm.SaglikKitiKullan()) { su.kitKullanim++; L($"kit kullanildi: cubuk {bar:F2} -> {gm.HealtBar.fillAmount:F2}"); }

            Oyuncu();
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); Bitir("HATA"); }
    }

    static void YerleriKur()
    {
        Vector3 taban = oyuncu.position;
        // dogma noktalarinin ortasi -> her savunma noktasinin "onu" (zombilerin geldigi yon)
        Vector3 dogmaOrta = gm.EnemySpawnPoint.Aggregate(Vector3.zero, (s, p) => s + p.transform.position) / gm.EnemySpawnPoint.Length;
        var adaylar = new List<Vector3> { taban };
        foreach (var sp in saldiriNoktalari)
        {
            Vector3 f = dogmaOrta - sp; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            adaylar.Add(sp + f * 6f); adaylar.Add(sp + f * 6f + r * 5f); adaylar.Add(sp + f * 6f - r * 5f); adaylar.Add(sp + f * 11f);
        }
        if (saldiriNoktalari.Length > 1)
        {
            Vector3 orta = saldiriNoktalari.Aggregate(Vector3.zero, (s, p) => s + p) / saldiriNoktalari.Length;
            Vector3 f = dogmaOrta - orta; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            adaylar.Add(orta + f * 6f);
        }
        foreach (var a in adaylar)
        {
            if (!NavMesh.SamplePosition(a, out NavMeshHit h, 3f, NavMesh.AllAreas)) continue;
            Vector3 p = h.position;
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit zemin, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = zemin.point.y + 0.05f;
            if (yerler.All(y => Vector3.Distance(y, p) > 1.5f)) yerler.Add(p);
        }
        if (yerler.Count == 0) yerler.Add(taban);
    }

    static bool GorunurMu(Vector3 goz, Dusman d)
    {
        Vector3 m = Merkez(d);
        Vector3 fark = m - goz;
        if (Physics.Raycast(goz, fark.normalized, out RaycastHit h, fark.magnitude + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return h.transform == d.transform || h.transform.IsChildOf(d.transform);
        return false;
    }

    // Gorusu olmayan zombi varsa daha iyi goren yere gec (isinlanma; yol suresi kadar ates yok).
    static bool YerSec(List<Dusman> canli)
    {
        if (Time.time - sonYerKarari < 1f || yerler.Count < 2) return false;
        sonYerKarari = Time.time;
        var yakin = canli.Where(d => EnYakinSaldiriNoktasi(d.transform.position) < 70f).ToList();
        if (yakin.Count == 0) return false;
        // puan: gorunen zombi basina 10 (savunmaya 20 m'den yakin olanlar 30), en yakin zombi gorunmuyorsa -15
        int Puan(Vector3 yer)
        {
            Vector3 goz = yer + Vector3.up * 1.6f;
            int p = 0;
            foreach (var d in yakin) if (GorunurMu(goz, d)) p += EnYakinSaldiriNoktasi(d.transform.position) < 20f ? 30 : 10;
            if (!GorunurMu(goz, yakin.OrderBy(d => EnYakinSaldiriNoktasi(d.transform.position)).First())) p -= 15;
            return p;
        }
        int simdi = Puan(yerler[yerIndeksi]);
        int enIyi = yerIndeksi, enIyiPuan = simdi;
        for (int i = 0; i < yerler.Count; i++)
        {
            if (i == yerIndeksi) continue;
            int p = Puan(yerler[i]);
            if (p > enIyiPuan + 5) { enIyi = i; enIyiPuan = p; }
        }
        if (enIyi == yerIndeksi) return false;
        var cc = oyuncu.GetComponent<CharacterController>();
        float mesafe = Vector3.Distance(oyuncu.position, yerler[enIyi]);
        cc.enabled = false; oyuncu.position = yerler[enIyi]; cc.enabled = true;
        yerIndeksi = enIyi; yerDegisimi++;
        gecisBitis = Time.time + mesafe / kosu + 0.3f;
        return true;
    }

    static Vector3 Merkez(Dusman d)
    {
        var cc = d.GetComponent<CharacterController>();
        return cc != null ? cc.bounds.center : d.transform.position + Vector3.up;
    }

    static float Tepe(Dusman d)
    {
        var cc = d.GetComponent<CharacterController>();
        return cc != null ? cc.bounds.max.y : d.transform.position.y + 1.8f;
    }

    static bool Gorunuyor(Dusman d, out float mesafe)
    {
        Vector3 m = Merkez(d);
        Vector3 fark = m - cam.transform.position;
        mesafe = fark.magnitude;
        if (Physics.Raycast(cam.transform.position, fark.normalized, out RaycastHit h, mesafe + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return h.transform == d.transform || h.transform.IsChildOf(d.transform);
        return false;
    }

    // kamera hedefini (FPC egim + oyuncu yaw) verilen noktaya cevirir
    static void Bak(Vector3 nokta)
    {
        Vector3 dir = (nokta - cam.transform.position).normalized;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        oyuncu.rotation = Quaternion.Euler(0f, yaw, 0f);
        Ver(fpc, "_cinemachineTargetPitch", pitch);
        Ver(fpc, "_rotationVelocity", 0f);
        cam.transform.rotation = Quaternion.LookRotation(dir);
    }

    static void Oyuncu()
    {
        float t = Time.time;
        // kutuya gidis: suresi dolunca alir
        if (yolculukBitis >= 0f)
        {
            if (t < yolculukBitis) return;
            yolculukBitis = -1f;
            if (yolculukKutu != null && yolculukKutu.gameObject.activeInHierarchy)
            {
                var aktif = gm.Weapons[silah].GetComponent<SilahTemel>();
                int onceMermi = gm.Weapons.Sum(w => w.GetComponent<SilahTemel>().YedekMermi);
                int onceKit = Kaynaklar.Al(Kaynaklar.Saglik), onceBomba = Kaynaklar.Al(Kaynaklar.Bomba);
                aktif.KutuTemasi(yolculukKutu);
                if (yolculukTur == "mermi") { su.kutu++; L($"mermi kutusu alindi: yedek {onceMermi} -> {gm.Weapons.Sum(w => w.GetComponent<SilahTemel>().YedekMermi)} ({string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi))})"); }
                else if (yolculukTur == "saglik") { if (Kaynaklar.Al(Kaynaklar.Saglik) > onceKit) su.kit++; L($"saglik kiti kutusu: {onceKit} -> {Kaynaklar.Al(Kaynaklar.Saglik)}"); }
                else { if (Kaynaklar.Al(Kaynaklar.Bomba) > onceBomba) su.bombaKutu++; L($"bomba kutusu: {onceBomba} -> {Kaynaklar.Al(Kaynaklar.Bomba)}"); }
            }
            yolculukKutu = null;
            return;
        }
        // bomba atiliyor: nisani tut
        if (BombaAtici.Mesgul)
        {
            if (bombaNisanVar) Bak(bombaNisan);
            if (t - bombaBaslangic > 4f) bombaNisanVar = false;
            return;
        }
        bombaNisanVar = false;
        if (t < gecisBitis) return;

        // gorunen zombiler
        var canli = gecici.Where(d => !d.OlduMu).ToList();
        if (YerSec(canli)) return;
        var gorunen = new List<(Dusman d, float m)>();
        float enYakin = 999f;
        foreach (var d in canli)
        {
            float yatay = EnYakinSaldiriNoktasi(d.transform.position);
            enYakin = Mathf.Min(enYakin, yatay);
            if (Gorunuyor(d, out float m) && m < 90f) gorunen.Add((d, m));
        }

        // kutu karari (saniyede bir): bos anda ya da acil
        int toplamMermi = gm.Weapons.Sum(w => w.GetComponent<SilahTemel>().YedekMermi + (int)Al(w.GetComponent<SilahTemel>(), "kalanMermi"));
        if (t - sonKutuKarari >= 1f)
        {
            sonKutuKarari = t;
            bool bos = gorunen.Count == 0 || gorunen.Min(x => x.m) > 45f;
            bool firsat = toplamMermi < 90 && (gorunen.Count == 0 || gorunen.Min(x => x.m) > 25f);   // ara verince kutuya kos
            bool acil = toplamMermi < 40 || (Kaynaklar.Al(Kaynaklar.Saglik) == 0 && gm.HealtBar.fillAmount < 0.6f) || Kaynaklar.Al(Kaynaklar.Bomba) == 0;
            if ((bos && rnd.NextDouble() < 0.05) || (firsat && rnd.NextDouble() < 0.2) || (acil && rnd.NextDouble() < 0.3))
            {
                var kutu = KutuSec(acil);
                if (kutu != null)
                {
                    float mesafe = Vector3.Distance(oyuncu.position, kutu.transform.position);
                    yolculukKutu = kutu; yolculukBitis = t + 2f * mesafe / kosu + 1f;
                    return;
                }
            }
        }
        if (gorunen.Count == 0) { hedef = null; return; }

        // hedef: 40 m icindeki boss oncelikli, sonra en yakin
        var yeni = gorunen.OrderBy(x => Tur(x.d) == "BOSS" && x.m < 40f ? 0 : 1).ThenBy(x => x.m).First().d;
        if (yeni != hedef) { hedef = yeni; hedefTepki = t + 0.45f * (verim < 0.7f ? 1.5f : 1f); }
        if (t < hedefTepki) return;
        if (rnd.NextDouble() > verim) return;   // etrafa bakma / panik: bu karede ates yok

        float d0 = gorunen.First(x => x.d == hedef).m;
        string tur = Tur(hedef);

        // bomba: gorunen bir dev / boss 6-35 m'de, ya da bir zombinin 4 m cevresinde 4+ zombi (8-30 m)
        if (Kaynaklar.Al(Kaynaklar.Bomba) > 0 && rnd.NextDouble() < 0.8)
        {
            Dusman bombaHedefi = null;
            foreach (var x in gorunen)
            {
                string xt = Tur(x.d);
                if ((xt == "Dev" || xt == "BOSS") && x.m < 35f && x.m > 6f) { bombaHedefi = x.d; break; }
                if (x.m > 8f && x.m < 30f && gorunen.Count(y => Vector3.Distance(Merkez(y.d), Merkez(x.d)) < 4f) >= 4) bombaHedefi = x.d;
            }
            if (bombaHedefi != null)
            {
                hedef = bombaHedefi;
                BombaAt(Merkez(bombaHedefi));
                return;
            }
        }

        // silah secimi: pompali 15 m (keles bossa 18 m), keles 45 m, magnum 35 m icinde; uzaktaki dayanikli hedefe sniper
        int secim = -1;
        var aday = new List<int>();
        var keles = gm.Weapons[0].GetComponent<SilahTemel>();
        bool kelesBos = keles.YedekMermi + (int)Al(keles, "kalanMermi") <= 0;
        if (d0 < (kelesBos ? 18f : 15f)) aday.Add(1);
        if (hedef.heal > 250f && d0 > 25f) aday.Add(3);
        aday.AddRange(new[] { 0, 2, 3, 1 });
        float[] enFazla = { 45f, 18f, 35f, 150f };
        foreach (int i in aday)
        {
            var w = gm.Weapons[i].GetComponent<SilahTemel>();
            if (w.YedekMermi + (int)Al(w, "kalanMermi") > 0 && d0 <= enFazla[i]) { secim = i; break; }
        }
        if (secim < 0) return;
        if (secim != silah) { Cagir(gm, "WeaponsChanged", secim); silah = secim; gecisBitis = t + 0.4f; return; }

        var s = gm.Weapons[silah].GetComponent<SilahTemel>();
        int kalan = (int)Al(s, "kalanMermi");
        if (!s.atesEdebilirMi)
        {
            // sarjor animasyonu suruyor; takilirsa zorla bitir
            if (dolumBaslangic < 0f) dolumBaslangic = t;
            if (t - dolumBaslangic > 6f)
            {
                var an = s.Animatorum; var st = an.GetCurrentAnimatorStateInfo(0);
                L($"sarjor zorla bitirildi {SilahAdi[silah]}: animator durum {st.shortNameHash} MermiDegistirme={st.IsName("MermiDegistirme")} norm {st.normalizedTime:F2} hiz {an.speed} enabled {an.enabled} init {an.isInitialized} kalan {kalan} yedek {s.YedekMermi}");
                s.SarjorSound(); if (s is Magnum mg) mg.SarjorSoundForMagnum(); s.atesEdebilirMi = true; dolumBaslangic = -1f;
            }
            return;
        }
        dolumBaslangic = -1f;
        if (kalan <= 0)
        {
            if (s.YedekMermi > 0) { Cagir(s, "SarjorDegistirBaslat"); dolumBaslangic = t; }
            return;
        }
        if (t < sonrakiAtis) return;
        // keles seri: 6 mermide bir 0.5 sn ara (dagilma / tirmanis toparlansin - oyuncu kisa seriler atar)
        if (silah == 0 && ++seriSayac % 6 == 0) sonrakiAtis = t + 0.5f;

        // nisan: isabet modeli -> govde / kafa / iska
        float fall = Mathf.Max(0.4f, 1f - 0.5f * d0 / Menzil[silah]);
        float p = silah == 1 ? 1f : Mathf.Min(0.95f, Isabet[silah] * isabetCarpani * fall);
        Vector3 nokta = Merkez(hedef);
        if (rnd.NextDouble() < p)
        {
            if (rnd.NextDouble() < Kafa[silah] * (silah == 1 ? 1f : isabetCarpani)) nokta = new Vector3(nokta.x, Tepe(hedef) - 0.12f, nokta.z);
        }
        else nokta += cam.transform.right * (rnd.NextDouble() < 0.5 ? -1.2f : 1.2f) + Vector3.up * (float)(rnd.NextDouble() * 0.6 - 0.3);
        Bak(nokta);
        s.AtesEt();
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
        su.atis[silah]++;
        sonrakiAtis = t + s.dısarıdaAtesSıklıgı;
    }

    static Collider KutuSec(bool acil)
    {
        var adaylar = new List<(Collider c, string tur, float oncelik)>();
        foreach (var k in Object.FindObjectsOfType<MermiKutusu>())
        {
            var c = k.GetComponentInChildren<Collider>();
            if (c != null && k.gameObject.activeInHierarchy) adaylar.Add((c, "mermi", 1f));
        }
        foreach (var c in Object.FindObjectsOfType<Collider>())
        {
            if (!c.gameObject.activeInHierarchy) continue;
            if ((c.CompareTag("Saglık") || c.GetComponentInParent<Health>() != null) && c.GetComponentInParent<MermiKutusu>() == null && Kaynaklar.Al(Kaynaklar.Saglik) < gm.azamiSaglikKiti)
                adaylar.Add((c, "saglik", Kaynaklar.Al(Kaynaklar.Saglik) == 0 ? 0f : 1.5f));
            else if (c.CompareTag("Granate") && c.GetComponentInParent<Granate>() == null && Kaynaklar.Al(Kaynaklar.Bomba) < gm.azamiBomba)
                adaylar.Add((c, "bomba", Kaynaklar.Al(Kaynaklar.Bomba) == 0 ? 0f : 1.2f));
        }
        if (adaylar.Count == 0) return null;
        var sec = adaylar.OrderBy(x => x.oncelik).ThenBy(x => Vector3.Distance(oyuncu.position, x.c.transform.position)).First();
        yolculukTur = sec.tur;
        return sec.c;
    }

    static void BombaAt(Vector3 hedefNokta)
    {
        var ba = BombaAtici.Instance;
        if (ba == null) return;
        // menzil: v=atisHizi, aci = bakis + yukariAci; R = v^2 sin(2a)/g -> a = asin(R g / v^2)/2
        float d = Vector3.Distance(new Vector3(hedefNokta.x, 0, hedefNokta.z), new Vector3(cam.transform.position.x, 0, cam.transform.position.z));
        float v2 = ba.atisHizi * ba.atisHizi;
        float aci = 0.5f * Mathf.Asin(Mathf.Clamp(d * 9.81f / v2, 0f, 1f)) * Mathf.Rad2Deg;
        float egim = aci - ba.yukariAci;   // kameranin yukari bakma acisi
        Vector3 yatay = (hedefNokta - cam.transform.position); yatay.y = 0f; yatay.Normalize();
        bombaNisan = cam.transform.position + Quaternion.AngleAxis(-egim, Vector3.Cross(Vector3.up, yatay).normalized * -1f) * yatay * 20f;
        // basit: yukari egim icin noktayi yukari kaldir
        bombaNisan = cam.transform.position + (yatay * Mathf.Cos(egim * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(egim * Mathf.Deg2Rad)) * 20f;
        bombaNisanVar = true; bombaBaslangic = Time.time;
        Bak(bombaNisan);
        Cagir(ba, "Baslat");
        su.bomba++;
        L($"bomba: hedef {Tur(hedef)} {d:F0} m, egim {egim:F0}, elde {Kaynaklar.Al(Kaynaklar.Bomba)}");
    }

    static void DalgaKapat()
    {
        su.bitis = Time.time;
        var w = gm.Weapons.Select(x => x.GetComponent<SilahTemel>()).ToArray();
        L($"----- DALGA {su.no} bitti: {(su.bitis - su.bas) / 60f:F1} dk, dogan {su.dogan}, oldurulen {su.oldurulen}, duvara ulasan {su.duvar}, savunma darbesi {su.darbe}, " +
          $"cubuk en dusuk {su.enDusukBar:F2} son {gm.HealtBar.fillAmount:F2}; atis K/P/M/S {string.Join("/", su.atis)}; bomba {su.bomba}; kutu mermi {su.kutu} kit {su.kit} bomba {su.bombaKutu}; kit kullanim {su.kitKullanim}; " +
          $"kalan yedek {string.Join("/", w.Select(x => x.YedekMermi))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)}" +
          (su.bossGelis >= 0f ? $"; boss: geldi {su.bossGelis - su.bas:F0} sn, duvarda {(su.bossDuvar >= 0 ? (su.bossDuvar - su.bossGelis).ToString("F0") : "-")} sn sonra, oldu {(su.bossOlum >= 0 ? (su.bossOlum - su.bossGelis).ToString("F0") : "-")} sn sonra" : ""));
    }

    static void Bitir(string sonuc)
    {
        if (su != null && su.bitis < 0f) DalgaKapat();
        L($"SONUC: {sonuc} (dalga {(su != null ? su.no : 0)}, toplam {Time.time / 60f:F1} dk, yer degisimi {yerDegisimi})");
        // yuruyus sureleri (duvara ulasanlar) tur bazinda
        var duvar = zombiTsv.ToString().Split('\n').Select(l => l.Trim()).Where(l => l.EndsWith("DUVAR")).Select(l => l.Split('\t')).GroupBy(p => p[1]);
        foreach (var g in duvar)
            sb.AppendLine($"yuruyus {g.Key}: {g.Count()} adet, ort {g.Average(p => float.Parse(p[4], C)):F0} sn (min {g.Min(p => float.Parse(p[4], C)):F0} max {g.Max(p => float.Parse(p[4], C)):F0})");
        sb.AppendLine("OZET dalga\tsure(dk)\tdogan\toldurulen\tduvar\tdarbe\tenDusukBar\tatisK/P/M/S\tbomba\tkutu\tkit\tkitKullanim");
        foreach (var d in dalgalar)
            sb.AppendLine($"OZET {d.no}\t{(Mathf.Max(d.bitis, Time.time) - d.bas) / 60f:F1}\t{d.dogan}\t{d.oldurulen}\t{d.duvar}\t{d.darbe}\t{d.enDusukBar:F2}\t{string.Join("/", d.atis)}\t{d.bomba}\t{d.kutu}\t{d.kit}\t{d.kitKullanim}");
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(cikti, "zombiler.tsv"), "dalga\ttur\tdogum\tolum\tsure\tson\n" + zombiTsv, Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
