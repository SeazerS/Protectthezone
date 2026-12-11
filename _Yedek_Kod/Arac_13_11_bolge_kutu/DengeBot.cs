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

// GECICI (sadece kopyada, ses kapali): 13.11 denge botu (30.10 DengeTest'ten, guncel koda uyarlandi).
// Oyuncu botu gercek silahlarla (AtesEt, sarjor animasyonu) ates eder, bomba atar, kutuya "gider" (yol suresi kadar ates yok), kit kullanir;
// 5 dalga + boss sonuna kadar. Hedef: jeneratore vuran / en yakin zombi. -dbOut <k> -dbSahne <yol> -dbZorluk 0|1|2 [-dbIsabet 1] [-dbVerim 0.72] [-dbTohum 1]
// 08.12 (Fable B, fener): -dbFener 0|1 (0 = fener hep kapali, 1 = hep acik ve hedefe / en yakin saldirgana donuk, pil biterse dolana kadar bekler;
// verilmezse fenere dokunmaz). Dalga basina FENER satiri: kamasma, kamasik sure, jeneratore inen vurus / cubuk kaybi, atis, golge kadin sayisi,
// isikta / karanlikta / fenerde sure, golgeye atis ve o anki hasar carpani, fener acik sure, pil. Isabet modeli ve tohum aynen (fener rnd cekmez).
public static class DengeBot
{
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    static string cikti, sahne;
    static float isabetCarpani = 1f, verim = 0.72f, azamiSn = 2700f, tepki = 0.45f;
    static int tohum = 1, zorluk = 1;
    static bool bombacisiz, eskiDogma;
    // fener (08.12)
    static int fenerKip = -1;
    static ElFeneri fener;
    static bool bakildi, oncekiBitti;
    static float sonTik = -1f, pilDongusuBas = -1f;
    static readonly List<float> pilDonguleri = new List<float>();
    static System.Random rnd;
    static readonly StringBuilder sb = new StringBuilder();
    static int kare;
    static bool hazir, bitti;

    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static Transform oyuncu;
    static float kosu = 6f;
    static Vector3[] saldiriNoktalari;

    // silah isabet modeli: taban isabet (<=15 m), kafa olasiligi, etkili menzil
    static readonly float[] Isabet = { 0.50f, 1f, 0.62f, 0.80f };
    static readonly float[] Kafa = { 0.12f, 0.10f, 0.20f, 0.35f };
    static readonly float[] Menzil = { 70f, 22f, 50f, 150f };
    static readonly string[] SilahAdi = { "Keles", "Pompali", "Magnum", "Sniper" };

    static int silah;
    static float gecisBitis = -1f, yolculukBitis = -1f, sonrakiAtis, dolumBaslangic = -1f, hedefTepki, sonKutuKarari;
    static int seriSayac;
    static Collider yolculukKutu;
    static string yolculukTur;
    static Dusman hedef;
    static Vector3 bombaNisan; static bool bombaNisanVar; static float bombaBaslangic;
    static readonly List<Vector3> yerler = new List<Vector3>();
    static int yerIndeksi; static float sonYerKarari; static int yerDegisimi;

    class Dalga
    {
        public int no; public float bas, bitis = -1f, enDusukBar = 1f, kayip, onarim; public int dogan, olen, duvar, kutu, kit, bombaKutu, kitKullanim, bomba;
        public int[] atis = new int[4]; public float bossGelis = -1f, bossOlum = -1f;
        // fener (08.12)
        public int kamasmaBas, kamasma, jenVurus, golgeDogan, golgeAtis, golgeCarpanSay;
        public float kamasikSn, golgeIsikSn, golgeKaranlikSn, golgeFenerSn, golgeCarpanTop, fenerAcikSn, pilEnDusuk = 1f;
        public int ToplamAtis => atis.Sum();
    }
    static readonly List<Dalga> dalgalar = new List<Dalga>();
    static Dalga su;
    static int sonAsama = -1;
    static float sonBar = 1f;
    static readonly HashSet<Dusman> bilinen = new HashSet<Dusman>(), duvardaki = new HashSet<Dusman>();
    static readonly List<Dusman> canli = new List<Dusman>();

    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-dbOut") ?? "X:/denge/bot";
        sahne = Arg("-dbSahne") ?? "Assets/Scenes/SampleScene.unity";
        isabetCarpani = float.Parse(Arg("-dbIsabet") ?? "1", C);
        verim = float.Parse(Arg("-dbVerim") ?? "0.72", C);
        tepki = float.Parse(Arg("-dbTepki") ?? "0.45", C);
        tohum = int.Parse(Arg("-dbTohum") ?? "1", C);
        zorluk = int.Parse(Arg("-dbZorluk") ?? "1", C);
        azamiSn = float.Parse(Arg("-dbAzamiSn") ?? "2700", C);
        bombacisiz = a.Contains("-dbBombacisiz");
        eskiDogma = a.Contains("-dbEskiDogma");
        fenerKip = int.Parse(Arg("-dbFener") ?? "-1", C);
        rnd = new System.Random(tohum);
        UnityEngine.Random.InitState(tohum);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        // 23.11: KABUS kilitliyse Secili ZOR doner; bot icin kilidi ac
        if (zorluk >= 3) { PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1); PlayerPrefs.SetInt("ZorlukKurallar", 0); }
        Zorluk.Secili = (Zorluk.Seviye)zorluk;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        sb.AppendLine($"SAHNE {sahne} ZORLUK {Zorluk.Simdiki.ad} isabet x{isabetCarpani} verim {verim} tepki {tepki} tohum {tohum} fener {fenerKip}");
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[{Time.time,7:F1}] {s}");
    static object Al(object o, string ad) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, Ozel); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
    static void Ver(object o, string ad, object d) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, Ozel); if (f != null) { f.SetValue(o, d); return; } t = t.BaseType; } }
    static object Cagir(object o, string ad, params object[] p)
    {
        var t = o.GetType();
        while (t != null) { var m = t.GetMethods(Ozel).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == p.Length); if (m != null) return m.Invoke(o, p); t = t.BaseType; }
        throw new Exception("metot yok " + ad);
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

    static float Yatay(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    static float JenUzak(Vector3 p) => saldiriNoktalari.Min(s => Yatay(p, s));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || bitti) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (!hazir)
            {
                if (kare < 30 || GameManager.Instance == null || GirisSahnesi.Oynuyor) return;
                hazir = true;
                gm = GameManager.Instance;
                fpc = Object.FindObjectOfType<FirstPersonController>();
                cam = gm.benimCam;
                oyuncu = fpc.transform;
                kosu = Mathf.Min(fpc.SprintSpeed, 9f) * 0.8f;
                saldiriNoktalari = gm.EnemyAttackPoint.Select(p => p.transform.position).ToArray();
                foreach (var w in gm.Weapons) foreach (var an in w.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // hiz: cizim yok (oyun mantigi ayni), yagmur kapali
                foreach (var c in Object.FindObjectsOfType<Camera>()) c.cullingMask = 0;
                var yh = Object.FindObjectOfType<YagmurluHava>();
                if (yh != null) foreach (var ps in yh.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                // karsilastirma: Sehir'in eski iki dogma noktasi (kuzey yol uclari)
                if (eskiDogma && gm.EnemySpawnPoint.Length > 2) gm.EnemySpawnPoint = gm.EnemySpawnPoint.Take(2).ToArray();
                Cagir(gm, "WeaponsChanged", 0);
                silah = 0;
                YerleriKur();
                L($"basladi: mermi {string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)} kosu {kosu:F1}; yer {yerler.Count}");
                fener = ElFeneri.Aktif;
                if (fener != null)
                    L($"fener kip {fenerKip}: pil {fener.pilSuresi} sn / sarj {fener.sarjSuresi} sn, kamastirma {fener.kamastirmaMenzili} m / {fener.kamastirmaAcisi} derece / {fener.kamasmaEsigi} sn -> {fener.kamasmaSuresi} sn, bagisiklik {fener.kamasmaBagisikligi}, pil {fener.kamastirmaPili}");
                else L("fener YOK");
                sonTik = Time.time;
                return;
            }
            float dt = Mathf.Max(0f, Time.time - sonTik);
            sonTik = Time.time;
            bakildi = false;

            if ((bool)Al(gm, "oyunBittiMi")) { Bitir((bool)Al(gm, "kaybedildi") ? "KAYBETTI" : "KAZANDI"); return; }
            if (Time.time > azamiSn) { Bitir("ZAMAN ASIMI"); return; }

            int asama = (int)Al(gm, "currentStageIndex");
            if (asama != sonAsama)
            {
                if (su != null) { su.onarim = gm.HealtBar.fillAmount - sonBar; DalgaKapat(); }
                sonAsama = asama;
                su = new Dalga { no = asama + 1, bas = Time.time, kamasmaBas = ElFeneri.KamastirmaSayisi };
                dalgalar.Add(su);
                var sd = gm.Stages[asama];
                L($"===== DALGA {su.no} {sd.asamaAdi}: kalan {gm.EnemyCounter.text}, aralik {Al(gm, "enemyOutTime")} sn, sinir {sd.azamiCanli}, can x{sd.canCarpani}, hasar x{sd.hasarCarpani}, boss {(sd.bossPrefab != null)}; cubuk {gm.HealtBar.fillAmount:F2}");
                sonBar = gm.HealtBar.fillAmount;
            }

            float bar = gm.HealtBar.fillAmount;
            if (bar < sonBar - 1e-5f) su.kayip += sonBar - bar;
            su.enDusukBar = Mathf.Min(su.enDusukBar, bar);
            sonBar = bar;

            canli.Clear();
            foreach (var d in Dusman.Hepsi)
            {
                if (d == null) continue;
                if (bilinen.Add(d))
                {
                    su.dogan++;
                    if (bombacisiz) { var ba = d.GetComponent<BombaciAsker>(); if (ba != null) Object.Destroy(ba); }
                    if (Tur(d) == "BOSS") { su.bossGelis = Time.time; L("boss geldi"); }
                    if (Tur(d) == "Kadin") su.golgeDogan++;
                    var dd = d; var dl = su;
                    d.Oldu += () => { dl.olen++; if (Tur(dd) == "BOSS") { dl.bossOlum = Time.time; L($"BOSS OLDU ({Time.time - dl.bossGelis:F0} sn)"); } };
                    // jeneratöre inen her vuruş o anki dalgaya
                    d.Vurdu += () => { if (su != null) su.jenVurus++; };
                }
                if (d.OlduMu) continue;
                canli.Add(d);
                if ((d.VuruyorMu || d.SaldiriyorMu) && duvardaki.Add(d)) su.duvar++;
                if (d.Kamasik) su.kamasikSn += dt;
                if (Tur(d) == "Kadin")
                {
                    var gz = d.GetComponent<GolgeZombi>();
                    if (gz != null)
                    {
                        if (gz.HasarCarpani(false) >= 0.95f) su.golgeIsikSn += dt; else su.golgeKaranlikSn += dt;
                        if (gz.Fenerde) su.golgeFenerSn += dt;
                    }
                }
            }
            FenerYonet(dt);

            // kamera isinlanan oyuncuyu izlemiyordu (Sehir'de bot hic gormuyordu): goz hep oyuncunun kamera noktasinda
            if (fpc.CinemachineCameraTarget != null) cam.transform.position = fpc.CinemachineCameraTarget.transform.position;
            if (kare % 300 == 0)
            {
                int gor = canli.Count(d => Gorunuyor(d, out _));
                var en = canli.OrderBy(Tehdit).FirstOrDefault();
                L($"tani: canli {canli.Count} gorunen {gor}, en tehlikeli {(en != null ? Tur(en) + " " + Tehdit(en).ToString("F0") + " m gorunur " + Gorunuyor(en, out _) : "-")}, kam-oyuncu {Vector3.Distance(cam.transform.position, oyuncu.position):F1} m, yer {yerIndeksi}, yolculuk {yolculukBitis >= 0f}, gecis {Time.time < gecisBitis}, silah {SilahAdi[silah]}, cubuk {gm.HealtBar.fillAmount:F2}");
            }
            // kit: cubuk %45 alti
            // 22.11: kit artık jeneratörün yanında E ile (JeneratorOnarim); eski SaglikKitiKullan yok, bot kit kullanmıyor (hata avı için yeterli)
            if (false && bar < 0.45f && Kaynaklar.Al(Kaynaklar.Saglik) > 0) { su.kitKullanim++; sonBar = gm.HealtBar.fillAmount; }

            Oyuncu();
            // ateş / bomba için bakmadığı karede fener hedefe ya da en yakın saldırgana döner (ateşin nişanı ve rnd değişmez)
            if (fenerKip == 1 && !bakildi && !BombaAtici.Mesgul) FenerBak();
        }
        catch (Exception e) { sb.AppendLine("ISTISNA " + e); Bitir("HATA"); }
    }

    static void YerleriKur()
    {
        Vector3 taban = oyuncu.position;
        Vector3 dogmaOrta = gm.EnemySpawnPoint.Aggregate(Vector3.zero, (s, p) => s + p.transform.position) / gm.EnemySpawnPoint.Length;
        var adaylar = new List<Vector3> { taban };
        foreach (var sp in saldiriNoktalari)
        {
            Vector3 f = dogmaOrta - sp; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            adaylar.Add(sp + f * 6f); adaylar.Add(sp + f * 6f + r * 5f); adaylar.Add(sp + f * 6f - r * 5f); adaylar.Add(sp + f * 12f);
        }
        if (saldiriNoktalari.Length > 1)
        {
            Vector3 orta = saldiriNoktalari.Aggregate(Vector3.zero, (s, p) => s + p) / saldiriNoktalari.Length;
            Vector3 f = dogmaOrta - orta; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            adaylar.Add(orta + f * 6f); adaylar.Add(orta + f * 16f);
            // iki jeneratörü de görebilen ara yerler (insan oyuncu ortada durur)
            foreach (var sp in saldiriNoktalari) { adaylar.Add(Vector3.Lerp(taban, sp, 0.5f)); adaylar.Add(Vector3.Lerp(taban, sp, 0.5f) + f * 8f); }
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

    static Vector3 Merkez(Dusman d) => d.GovdeSiniri.center;
    static float Tepe(Dusman d) => d.KafaUstu.y - 0.3f;

    static bool GorunurMu(Vector3 goz, Dusman d)
    {
        Vector3 m = Merkez(d), fark = m - goz;
        if (Physics.Raycast(goz, fark.normalized, out RaycastHit h, fark.magnitude + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return h.transform == d.transform || h.transform.IsChildOf(d.transform);
        return false;
    }

    // tehdit: jeneratore vuran en once, sonra jeneratore yakin olan
    static float Tehdit(Dusman d) => (d.VuruyorMu || d.SaldiriyorMu) ? 0f : JenUzak(d.transform.position);

    // gorus olmayan tehdit varsa daha iyi goren yere gec (isinlanma; yol suresi kadar ates yok)
    static bool YerSec()
    {
        if (Time.time - sonYerKarari < 1f || yerler.Count < 2) return false;
        sonYerKarari = Time.time;
        // bolge uyarisi: jeneratore vuran zombiyi goremiyorsa oraya kosar (insan oyuncu seridi gorup kosuyor)
        var vuran = canli.Where(d => d.VuruyorMu || d.SaldiriyorMu).OrderBy(d => Vector3.Distance(oyuncu.position, d.transform.position)).FirstOrDefault();
        if (vuran != null && (Vector3.Distance(cam.transform.position, Merkez(vuran)) > 45f || !GorunurMu(cam.transform.position, vuran)))
        {
            Vector3 yon = oyuncu.position - vuran.transform.position; yon.y = 0f;
            Vector3 hedefYer = vuran.transform.position + (yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back) * 7f;
            if (RotaKur(hedefYer)) { yerDegisimi++; return false; }
        }
        var yakin = canli.Where(d => JenUzak(d.transform.position) < 60f).ToList();
        if (yakin.Count == 0) return false;
        var enTehlikeli = yakin.OrderBy(Tehdit).First();
        // puan: gorunen tehdit (vuran 50, jeneratore 20 m'den yakin 30, digeri 10), en tehlikeli gorunmuyorsa -25; 70 m otesi atisa uzak
        float Puan(Vector3 yer)
        {
            Vector3 goz = yer + Vector3.up * 1.6f;
            float p = 0f;
            foreach (var d in yakin)
            {
                if (Vector3.Distance(goz, Merkez(d)) > 70f || !GorunurMu(goz, d)) continue;
                p += (d.VuruyorMu || d.SaldiriyorMu) ? 50f : Tehdit(d) < 20f ? 30f : 10f;
            }
            if (Vector3.Distance(goz, Merkez(enTehlikeli)) > 70f || !GorunurMu(goz, enTehlikeli)) p -= 25f;
            return p;
        }
        float simdi = Puan(oyuncu.position);
        // en tehlikeliyi buradan goruyorsa yerinden oynamaz
        if (simdi > 0f && Vector3.Distance(cam.transform.position, Merkez(enTehlikeli)) < 70f && GorunurMu(cam.transform.position, enTehlikeli)) return false;
        int enIyi = -1; float enIyiPuan = simdi;
        for (int i = 0; i < yerler.Count; i++)
        {
            // yol cezasi (kosarken de ates ediyor, hafif)
            float p = Puan(yerler[i]) - 2f * Vector3.Distance(oyuncu.position, yerler[i]) / kosu;
            if (p > enIyiPuan + 10f) { enIyi = i; enIyiPuan = p; }
        }
        if (enIyi < 0) return false;
        RotaKur(yerler[enIyi]);
        yerIndeksi = enIyi; yerDegisimi++;
        return false;
    }

    // ---------------------------------------------------------------- yurume: navmesh yolu boyunca, yururken ates
    static readonly List<Vector3> rota = new List<Vector3>();
    static int rotaIndeksi;
    static Collider rotaKutu;
    static bool rotaAcil;

    static bool RotaKur(Vector3 hedefYer, Collider kutu = null)
    {
        var yol = new NavMeshPath();
        if (!NavMesh.SamplePosition(oyuncu.position, out NavMeshHit bas, 3f, NavMesh.AllAreas)) return false;
        if (!NavMesh.SamplePosition(hedefYer, out NavMeshHit son, 3f, NavMesh.AllAreas)) return false;
        if (!NavMesh.CalculatePath(bas.position, son.position, NavMesh.AllAreas, yol) || yol.status == NavMeshPathStatus.PathInvalid) return false;
        rota.Clear();
        rota.AddRange(yol.corners);
        rotaIndeksi = 1;
        rotaKutu = kutu;
        return true;
    }

    static bool Yuruyor => rotaIndeksi < rota.Count;

    static void Yuru()
    {
        if (!Yuruyor) return;
        float adim = kosu * Time.deltaTime;
        Vector3 p = oyuncu.position;
        while (adim > 0f && rotaIndeksi < rota.Count)
        {
            Vector3 h = rota[rotaIndeksi];
            Vector3 fark = h - p; fark.y = 0f;
            float m = fark.magnitude;
            if (m <= adim) { p = new Vector3(h.x, p.y, h.z); adim -= m; rotaIndeksi++; }
            else { p += fark / m * adim; adim = 0f; }
        }
        if (NavMesh.SamplePosition(p, out NavMeshHit zh, 2f, NavMesh.AllAreas)) p.y = zh.position.y + 0.08f;
        Isinla(p);
        if (!Yuruyor && rotaKutu != null)
        {
            // kutuya vardi
            var c = rotaKutu; rotaKutu = null;
            if (c != null && c.gameObject.activeInHierarchy)
            {
                int onceKit = Kaynaklar.Al(Kaynaklar.Saglik), onceBomba = Kaynaklar.Al(Kaynaklar.Bomba), onceMermi = ToplamMermi();
                gm.Weapons[silah].GetComponent<SilahTemel>().KutuTemasi(c);
                if (ToplamMermi() > onceMermi) su.kutu++;
                if (Kaynaklar.Al(Kaynaklar.Saglik) > onceKit) su.kit++;
                if (Kaynaklar.Al(Kaynaklar.Bomba) > onceBomba) su.bombaKutu++;
            }
        }
    }

    static void Isinla(Vector3 p)
    {
        var cc = oyuncu.GetComponent<CharacterController>();
        cc.enabled = false; oyuncu.position = p; cc.enabled = true;
    }

    static bool Gorunuyor(Dusman d, out float mesafe)
    {
        Vector3 m = Merkez(d), fark = m - cam.transform.position;
        mesafe = fark.magnitude;
        if (Physics.Raycast(cam.transform.position, fark.normalized, out RaycastHit h, mesafe + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return h.transform == d.transform || h.transform.IsChildOf(d.transform);
        return false;
    }

    // 08.12: fener kipi. 0: hep kapalı. 1: hep açık; pil biterse dolana kadar bekler (dolu pilin ömrü ölçülsün)
    static void FenerYonet(float dt)
    {
        if (fener == null || fenerKip < 0 || su == null) return;
        if (fenerKip == 0) { if (fener.Acik) fener.TestAc(false); return; }
        bool bitti = fener.PilBitti;
        if (bitti && !oncekiBitti && pilDongusuBas >= 0f)
        {
            float sure = Time.time - pilDongusuBas;
            pilDonguleri.Add(sure);
            L($"fener pili bitti: dolu pil {sure:F0} sn surdu (dalga {su.no})");
            pilDongusuBas = -1f;
        }
        oncekiBitti = bitti;
        if (!fener.Acik && !bitti && fener.Pil >= 0.999f)
        {
            fener.TestAc(true);
            if (fener.Acik) pilDongusuBas = Time.time;
        }
        if (fener.Acik) su.fenerAcikSn += dt;
        su.pilEnDusuk = Mathf.Min(su.pilEnDusuk, fener.Pil);
    }

    static void FenerBak()
    {
        Dusman y = hedef != null && !hedef.OlduMu && canli.Contains(hedef) ? hedef : null;
        if (y == null)
        {
            float en = float.MaxValue;
            foreach (var d in canli)
            {
                if (!(d.VuruyorMu || d.SaldiriyorMu)) continue;
                float m = Vector3.Distance(cam.transform.position, Merkez(d));
                if (m < en) { en = m; y = d; }
            }
        }
        if (y == null) return;
        Vector3 m0 = Merkez(y);
        Bak(new Vector3(m0.x, Tepe(y), m0.z));
    }

    static void Bak(Vector3 nokta)
    {
        bakildi = true;
        Vector3 dir = (nokta - cam.transform.position).normalized;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        oyuncu.rotation = Quaternion.Euler(0f, yaw, 0f);
        Ver(fpc, "_cinemachineTargetPitch", pitch);
        Ver(fpc, "_rotationVelocity", 0f);
        cam.transform.rotation = Quaternion.LookRotation(dir);
    }

    static int ToplamMermi() => gm.Weapons.Sum(w => w.GetComponent<SilahTemel>().YedekMermi + (int)Al(w.GetComponent<SilahTemel>(), "kalanMermi"));

    static void Oyuncu()
    {
        float t = Time.time;
        Yuru();
        cam.transform.position = fpc.CinemachineCameraTarget.transform.position;
        if (BombaAtici.Mesgul)
        {
            if (bombaNisanVar) Bak(bombaNisan);
            if (t - bombaBaslangic > 4f) bombaNisanVar = false;
            return;
        }
        bombaNisanVar = false;
        if (t < gecisBitis) return;
        // jeneratore vuran varken kutu yolundan don
        if (rotaKutu != null && !rotaAcil && canli.Any(d => d.VuruyorMu || d.SaldiriyorMu)) { rota.Clear(); rotaIndeksi = 0; rotaKutu = null; }
        if (!Yuruyor) YerSec();

        var gorunen = new List<(Dusman d, float m)>();
        foreach (var d in canli) if (Gorunuyor(d, out float m) && m < 90f) gorunen.Add((d, m));

        // kutu karari (saniyede bir): sakinken, mermi azalinca ya da acilde; kutuya yururken de ates eder
        int toplamMermi = ToplamMermi();
        if (t - sonKutuKarari >= 1f && rotaKutu == null)
        {
            sonKutuKarari = t;
            bool sakin = !canli.Any(d => Tehdit(d) < 30f);
            bool firsat = toplamMermi < 120 && !canli.Any(d => Tehdit(d) < 15f);
            bool acil = toplamMermi < 50 || (Kaynaklar.Al(Kaynaklar.Saglik) == 0 && gm.HealtBar.fillAmount < 0.6f) || Kaynaklar.Al(Kaynaklar.Bomba) == 0;
            if ((sakin && rnd.NextDouble() < 0.3) || (firsat && rnd.NextDouble() < 0.3) || (acil && rnd.NextDouble() < 0.4))
            {
                var kutu = KutuSec(acil);
                if (kutu != null && RotaKur(kutu.transform.position, kutu)) rotaAcil = acil;
            }
        }
        if (gorunen.Count == 0) { hedef = null; return; }

        var yeni = gorunen.OrderBy(x => Tur(x.d) == "BOSS" && x.m < 40f ? 0 : 1).ThenBy(x => Tehdit(x.d) + 0.25f * x.m).First().d;
        if (yeni != hedef) { hedef = yeni; hedefTepki = t + tepki; }
        if (t < hedefTepki) return;
        if (rnd.NextDouble() > verim) return;

        float d0 = gorunen.First(x => x.d == hedef).m;
        string tur = Tur(hedef);

        // bomba: dev / boss 6-35 m, ya da 4 m cevresinde 4+ zombi (8-30 m)
        if (Kaynaklar.Al(Kaynaklar.Bomba) > 0 && rnd.NextDouble() < 0.8)
        {
            Dusman bombaHedefi = null;
            foreach (var x in gorunen)
            {
                string xt = Tur(x.d);
                if ((xt == "Dev" || xt == "BOSS") && x.m < 35f && x.m > 6f) { bombaHedefi = x.d; break; }
                if (x.m > 8f && x.m < 32f && gorunen.Count(y => Vector3.Distance(Merkez(y.d), Merkez(x.d)) < 4.5f) >= 3) bombaHedefi = x.d;
                // ayni jeneratore vuran iki zombi: bomba (bomba jeneratore zarar vermiyor)
                if (bombaHedefi == null && x.d.VuruyorMu && x.m > 8f && x.m < 32f && gorunen.Count(y => y.d.VuruyorMu && Vector3.Distance(Merkez(y.d), Merkez(x.d)) < 4.5f) >= 2) bombaHedefi = x.d;
            }
            if (bombaHedefi != null) { hedef = bombaHedefi; BombaAt(Merkez(bombaHedefi)); return; }
        }

        int secim = -1;
        var aday = new List<int>();
        var keles = gm.Weapons[0].GetComponent<SilahTemel>();
        bool kelesBos = keles.YedekMermi + (int)Al(keles, "kalanMermi") <= 0;
        if (d0 < (kelesBos ? 18f : 15f)) aday.Add(1);
        if ((hedef.heal > 250f && d0 > 25f) || d0 > 45f) aday.Add(3);
        aday.AddRange(new[] { 0, 2, 3, 1 });
        float[] enFazla = { 50f, 18f, 40f, 150f };
        foreach (int i in aday)
        {
            var w = gm.Weapons[i].GetComponent<SilahTemel>();
            if (w.YedekMermi + (int)Al(w, "kalanMermi") > 0 && d0 <= enFazla[i]) { secim = i; break; }
        }
        if (secim < 0) return;
        if (secim != silah) { Cagir(gm, "WeaponsChanged", secim); silah = secim; gecisBitis = t + 0.5f; return; }

        var s = gm.Weapons[silah].GetComponent<SilahTemel>();
        int kalan = (int)Al(s, "kalanMermi");
        if (!s.atesEdebilirMi)
        {
            if (dolumBaslangic < 0f) dolumBaslangic = t;
            if (t - dolumBaslangic > 6f) { s.SarjorSound(); if (s is Magnum mg) mg.SarjorSoundForMagnum(); s.atesEdebilirMi = true; dolumBaslangic = -1f; L("sarjor zorla bitti " + SilahAdi[silah]); }
            return;
        }
        dolumBaslangic = -1f;
        if (kalan <= 0)
        {
            if (s.YedekMermi > 0) { Cagir(s, "SarjorDegistirBaslat"); dolumBaslangic = t; }
            return;
        }
        if (t < sonrakiAtis) return;
        if (silah == 0 && ++seriSayac % 6 == 0) sonrakiAtis = t + 0.5f;

        float fall = Mathf.Max(0.4f, 1f - 0.5f * d0 / Menzil[silah]);
        float p = silah == 1 ? 1f : Mathf.Min(0.95f, Isabet[silah] * isabetCarpani * fall);
        if (Yuruyor) p *= 0.75f;
        Vector3 nokta = Merkez(hedef);
        if (rnd.NextDouble() < p)
        {
            if (rnd.NextDouble() < Kafa[silah] * (silah == 1 ? 1f : isabetCarpani)) nokta = new Vector3(nokta.x, Tepe(hedef) - 0.12f, nokta.z);
        }
        else nokta += cam.transform.right * (rnd.NextDouble() < 0.5 ? -1.2f : 1.2f) + Vector3.up * (float)(rnd.NextDouble() * 0.6 - 0.3);
        // gölgeye atış: o anki mermi çarpanı (karanlıkta 0.4, ışıkta / fenerde 1)
        float golgeCarpani = -1f;
        if (tur == "Kadin") { var gz = hedef.GetComponent<GolgeZombi>(); if (gz != null) golgeCarpani = gz.HasarCarpani(false); }
        Bak(nokta);
        s.AtesEt();
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
        su.atis[silah]++;
        if (tur == "Kadin")
        {
            su.golgeAtis++;
            if (golgeCarpani >= 0f) { su.golgeCarpanTop += golgeCarpani; su.golgeCarpanSay++; }
        }
        sonrakiAtis = t + s.dısarıdaAtesSıklıgı;
    }

    static Collider KutuSec(bool acil)
    {
        var adaylar = new List<(Collider c, string tur, float oncelik)>();
        foreach (var k in MermiKutusu.Hepsi)
        {
            if (k == null || !k.gameObject.activeInHierarchy) continue;
            var c = k.GetComponentInChildren<Collider>();
            if (c != null && !gm.MermiDolu(k.Olusan_Silah)) adaylar.Add((c, "mermi", 1f));
        }
        var hb = gm.HealthBox != null ? gm.HealthBox.AktifKutu : null;
        if (hb != null && hb.activeInHierarchy && Kaynaklar.Al(Kaynaklar.Saglik) < gm.azamiSaglikKiti)
            adaylar.Add((hb.GetComponentInChildren<Collider>(), "saglik", Kaynaklar.Al(Kaynaklar.Saglik) == 0 ? 0f : 1.5f));
        var gb = gm.GranateBoxSpawner != null ? gm.GranateBoxSpawner.AktifKutu : null;
        if (gb != null && gb.activeInHierarchy && Kaynaklar.Al(Kaynaklar.Bomba) < gm.azamiBomba)
            adaylar.Add((gb.GetComponentInChildren<Collider>(), "bomba", Kaynaklar.Al(Kaynaklar.Bomba) == 0 ? 0f : 1.2f));
        adaylar.RemoveAll(x => x.c == null);
        if (adaylar.Count == 0) return null;
        // cok uzaktakine acil degilse gitme
        var sec = adaylar.OrderBy(x => x.oncelik).ThenBy(x => Vector3.Distance(oyuncu.position, x.c.transform.position)).First();
        if (!acil && Vector3.Distance(oyuncu.position, sec.c.transform.position) > 70f) return null;
        yolculukTur = sec.tur;
        return sec.c;
    }

    static void BombaAt(Vector3 hedefNokta)
    {
        var ba = BombaAtici.Instance;
        if (ba == null) return;
        float d = Yatay(hedefNokta, cam.transform.position);
        float v2 = ba.atisHizi * ba.atisHizi;
        float aci = 0.5f * Mathf.Asin(Mathf.Clamp(d * 9.81f / v2, 0f, 1f)) * Mathf.Rad2Deg;
        float egim = aci - ba.yukariAci;
        Vector3 yatay = hedefNokta - cam.transform.position; yatay.y = 0f; yatay.Normalize();
        bombaNisan = cam.transform.position + (yatay * Mathf.Cos(egim * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(egim * Mathf.Deg2Rad)) * 20f;
        bombaNisanVar = true; bombaBaslangic = Time.time;
        Bak(bombaNisan);
        Cagir(ba, "Baslat");
        su.bomba++;
    }

    static void DalgaKapat()
    {
        su.bitis = Time.time;
        su.kamasma = ElFeneri.KamastirmaSayisi - su.kamasmaBas;
        var w = gm.Weapons.Select(x => x.GetComponent<SilahTemel>()).ToArray();
        L($"----- DALGA {su.no} bitti: {(su.bitis - su.bas) / 60f:F1} dk, dogan {su.dogan}, olen {su.olen}, jeneratore ulasan {su.duvar}, cubuk kaybi {su.kayip:F2}, " +
          $"en dusuk {su.enDusukBar:F2}; atis K/P/M/S {string.Join("/", su.atis)}; bomba {su.bomba}; kutu m/k/b {su.kutu}/{su.kit}/{su.bombaKutu}; kit {su.kitKullanim}; " +
          $"yedek {string.Join("/", w.Select(x => x.YedekMermi))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)}" +
          (su.bossGelis >= 0f ? $"; boss {(su.bossOlum >= 0 ? (su.bossOlum - su.bossGelis).ToString("F0") + " sn'de oldu" : "olmedi")}" : ""));
        L($"      fener: kamasma {su.kamasma}, kamasik {su.kamasikSn:F1} zombi-sn, jeneratore vurus {su.jenVurus}, golge {su.golgeDogan} (isikta {su.golgeIsikSn:F0} / karanlikta {su.golgeKaranlikSn:F0} / fenerde {su.golgeFenerSn:F0} sn), " +
          $"golgeye atis {su.golgeAtis} (carpan ort {(su.golgeCarpanSay > 0 ? su.golgeCarpanTop / su.golgeCarpanSay : 0f):F2}), fener acik {su.fenerAcikSn:F0} sn, pil en dusuk {su.pilEnDusuk:F2}, dolu pil omru {PilOmru(su):F0} sn");
    }

    // bu dalganın açık kalma ve kamaştırma hızıyla dolu pil kaç sn yeter (açık değilse 0)
    static float PilOmru(Dalga d)
    {
        if (fener == null || d.fenerAcikSn < 1f) return 0f;
        float harcama = d.fenerAcikSn / Mathf.Max(1f, fener.pilSuresi) + fener.kamastirmaPili * d.kamasma;
        return harcama > 0f ? d.fenerAcikSn / harcama : 0f;
    }

    static void Bitir(string sonuc)
    {
        if (bitti) return;
        bitti = true;
        if (su != null && su.bitis < 0f) DalgaKapat();
        L($"SONUC: {sonuc} (dalga {(su != null ? su.no : 0)}, {Time.time / 60f:F1} dk, cubuk {gm.HealtBar.fillAmount:F2}, yer degisimi {yerDegisimi})");
        sb.AppendLine("OZET\tdalga\tsure\tdogan\tolen\tulasan\tkayip\tenDusuk\tatis\tbomba\tkutu\tkit");
        foreach (var d in dalgalar)
            sb.AppendLine($"OZET\t{d.no}\t{(Mathf.Max(d.bitis, Time.time) - d.bas) / 60f:F1}\t{d.dogan}\t{d.olen}\t{d.duvar}\t{d.kayip:F2}\t{d.enDusukBar:F2}\t{string.Join("/", d.atis)}\t{d.bomba}\t{d.kutu}/{d.kit}/{d.bombaKutu}\t{d.kitKullanim}");
        sb.AppendLine($"SONUC\t{Zorluk.Simdiki.ad}\t{isabetCarpani}\t{verim}\t{sonuc}\t{(su != null ? su.no : 0)}\t{gm.HealtBar.fillAmount:F2}");
        // 08.12 fener satırları (ayrıştırma: Arac_08_12_fener\bot_ozet.py)
        sb.AppendLine("FENER\tdalga\tsure_sn\tkamasma\tkamasik_sn\tjen_vurus\tkayip\tatis\tgolge\tgolge_isik_sn\tgolge_karanlik_sn\tgolge_fener_sn\tgolge_atis\tgolge_carpan\tfener_acik_sn\tpil_en_dusuk\tpil_omru_sn");
        foreach (var d in dalgalar)
            sb.AppendLine(string.Format(C, "FENER\t{0}\t{1:F0}\t{2}\t{3:F1}\t{4}\t{5:F3}\t{6}\t{7}\t{8:F0}\t{9:F0}\t{10:F0}\t{11}\t{12:F2}\t{13:F0}\t{14:F2}\t{15:F0}",
                d.no, (d.bitis >= 0f ? d.bitis : Time.time) - d.bas, d.kamasma, d.kamasikSn, d.jenVurus, d.kayip, d.ToplamAtis, d.golgeDogan, d.golgeIsikSn, d.golgeKaranlikSn, d.golgeFenerSn,
                d.golgeAtis, d.golgeCarpanSay > 0 ? d.golgeCarpanTop / d.golgeCarpanSay : 0f, d.fenerAcikSn, d.pilEnDusuk, PilOmru(d)));
        sb.AppendLine(string.Format(C, "FENERSONUC\tkip\t{0}\tsonuc\t{1}\tdalga\t{2}\tsure_sn\t{3:F0}\tkayip\t{4:F3}\tjen_vurus\t{5}\tkamasma\t{6}\tgolge_atis\t{7}\tatis\t{8}\tpil_donguleri\t{9}",
            fenerKip, sonuc, su != null ? su.no : 0, Time.time, dalgalar.Sum(d => d.kayip), dalgalar.Sum(d => d.jenVurus), dalgalar.Sum(d => d.kamasma), dalgalar.Sum(d => d.golgeAtis),
            dalgalar.Sum(d => d.ToplamAtis), string.Join("/", pilDonguleri.Select(x => x.ToString("F0", C)))));
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
