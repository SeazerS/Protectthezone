using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 03.11 testleri. -tOut <klasor> -tMod trafo|tel [-tSure 200]
public static class Test03
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string cikti, mod;
    static float sure = 200f;
    static int kare, adim, adimKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static CharacterController oyuncu;
    static int hata;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, mod + "_test.txt"), sb.ToString(), new UTF8Encoding(false)); }

    public static void Run()
    {
        cikti = Arg("-tOut") ?? "X:/gorsel03";
        mod = Arg("-tMod") ?? "trafo";
        if (float.TryParse(Arg("-tSure") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)) sure = s;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(mod == "trafo" ? "Assets/Scenes/SampleScene.unity" : "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) { hata++; if (hata < 15) L($"[{tur}] {m}\n{st}"); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir()
    {
        L($"BITTI hata {hata}");
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }

    static void Gec(int a) { adim = a; adimKare = kare; }
    static int K => kare - adimKare;

    static void Isinla(Vector3 p)
    {
        oyuncu.enabled = false;
        oyuncu.transform.position = p;
        oyuncu.enabled = true;
        Physics.SyncTransforms();
    }

    // oyuncuyu engele doğru it, nerede durdu
    static Vector3 It(Vector3 bas, Vector3 yon, int kareSayisi)
    {
        Isinla(bas);
        for (int i = 0; i < kareSayisi; i++) oyuncu.Move(yon * 0.1f + Vector3.down * 0.05f);
        return oyuncu.transform.position;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (gm == null)
            {
                if (kare < 10 || GameManager.Instance == null) return;
                gm = GameManager.Instance;
                var dk = Object.FindObjectOfType<DusmeKorumasi>();
                oyuncu = dk != null ? dk.GetComponent<CharacterController>() : null;
                L($"basladi oyuncu {(oyuncu != null)} radius {(oyuncu != null ? oyuncu.radius : 0f):F2}");
                Gec(1);
                return;
            }
            if (mod == "trafo") Trafo(); else Tel();
        }
        catch (Exception e) { L("TEST HATASI " + e); Bitir(); }
    }

    // ------------------------------------------------------------------ Şehir: trafo
    static readonly Dictionary<SavunmaNoktasi, float> sonVurus = new Dictionary<SavunmaNoktasi, float>();
    static readonly Dictionary<SavunmaNoktasi, int> vurusSay = new Dictionary<SavunmaNoktasi, int>();
    static readonly Dictionary<Dusman, (Vector3 p, float t, float takili)> izle = new Dictionary<Dusman, (Vector3, float, float)>();
    static readonly List<float> vurusMesafe = new List<float>();
    static int giren, takilan;
    static readonly HashSet<Dusman> girenler = new HashSet<Dusman>();
    static float enDerin;
    static float simBas;
    static List<Bounds> katilar;

    static void Trafo()
    {
        var aps = SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).ToList();
        switch (adim)
        {
            case 1:
                if (K < 5) return;
                foreach (var sn in aps)
                {
                    var tr = sn.transform;
                    float gy = tr.position.y - 0.829f;
                    L($"{sn.name}: lamba {GameObject.Find("UyariLambasi_" + sn.name)?.transform.position} govde {sn.GovdeSiniri.center} {sn.GovdeSiniri.size}");
                    // önden, dolapların önünden, yandan, arkadan yürü
                    foreach (var (ad, bas, yon) in new[] {
                        ("on_trafo", tr.TransformPoint(new Vector3(0f, -0.829f + 0.1f, 3.5f)), Vector3.back),
                        ("on_OG", tr.TransformPoint(new Vector3(1.9f, -0.829f + 0.1f, 3.5f)), Vector3.back),
                        ("on_AG", tr.TransformPoint(new Vector3(-1.9f, -0.829f + 0.1f, 3.5f)), Vector3.back),
                        ("yan_sag", tr.TransformPoint(new Vector3(5f, -0.829f + 0.1f, -0.2f)), Vector3.left),
                        ("arka", tr.TransformPoint(new Vector3(0f, -0.829f + 0.1f, -4f)), Vector3.forward) })
                    {
                        Vector3 son = It(bas, yon, 60);
                        Vector3 yerel = tr.InverseTransformPoint(son);
                        L($"  it {ad}: durdu yerel ({yerel.x:F2}, {yerel.y + 0.829f:F2} zeminden, {yerel.z:F2})");
                    }
                    // mermi trafoya değiyor mu
                    Vector3 goz = tr.TransformPoint(new Vector3(0f, 1.0f, 6f));
                    if (Physics.Raycast(goz, (tr.TransformPoint(new Vector3(0f, 0.2f, 0f)) - goz).normalized, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        L($"  mermi isini: {h.collider.name} ({h.distance:F2} m)");
                    // pad'in içine düşen sahne nesneleri
                    Bounds pad = tr.Find("Trafo/Carpisma_Beton").GetComponent<Collider>().bounds;
                    pad.Expand(new Vector3(0f, 3f, 0f));
                    var ici = Object.FindObjectsOfType<Renderer>().Where(r => !r.transform.IsChildOf(tr) && r.bounds.Intersects(pad) && !r.name.StartsWith("UyariLambasi") && !r.name.StartsWith("TehlikeSeridi") && r.bounds.size.magnitude > 0.05f)
                        .Select(r => $"{r.name} {r.bounds.size.x:F1}x{r.bounds.size.y:F1}x{r.bounds.size.z:F1}").Distinct().ToList();
                    L($"  zemin alaninda baska nesne {ici.Count}: {string.Join(" | ", ici.Take(25))}");
                }
                Isinla(new Vector3(8f, 1f, -60f));
                katilar = aps.SelectMany(sn => sn.transform.Find("Trafo").GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger && !b.name.Contains("Beton")).Select(b => b.bounds)).ToList();
                foreach (var sn in aps) { sonVurus[sn] = sn.SonVurus; vurusSay[sn] = 0; }
                simBas = Time.time;
                Gec(2);
                return;
            case 2:
                // savunma ölmesin, test sürsün
                gm.HealtBar.fillAmount = 1f;
                gm.AttackHeal = 1f;
                foreach (var sn in aps)
                    if (sn.SonVurus != sonVurus[sn]) { sonVurus[sn] = sn.SonVurus; vurusSay[sn]++; }
                foreach (var d in Dusman.Hepsi.ToList())
                {
                    if (d == null || d.OlduMu) continue;
                    Vector3 p = d.transform.position;
                    foreach (var b in katilar)
                    {
                        float dx = Mathf.Min(p.x - b.min.x, b.max.x - p.x), dz = Mathf.Min(p.z - b.min.z, b.max.z - p.z);
                        float derin = Mathf.Min(dx, dz);
                        if (derin > 0f && p.y < b.max.y)
                        {
                            if (girenler.Add(d)) giren++;
                            enDerin = Mathf.Max(enDerin, derin);
                        }
                    }
                    bool vuruyor = (bool)typeof(Dusman).GetField("vuruyor", O).GetValue(d) || (bool)typeof(Dusman).GetField("saldiriyor", O).GetValue(d);
                    if (vuruyor)
                    {
                        var sn = aps.OrderBy(a => (a.transform.position - p).sqrMagnitude).First();
                        Vector3 y = sn.YuzeyNoktasi(p); y.y = p.y;
                        vurusMesafe.Add((y - p).magnitude);
                    }
                    if (!izle.TryGetValue(d, out var iz)) { izle[d] = (p, Time.time, 0f); continue; }
                    if (Time.time - iz.t >= 1f)
                    {
                        float yol = (p - iz.p).magnitude;
                        float takili = yol < 0.25f && !vuruyor ? iz.takili + (Time.time - iz.t) : 0f;
                        if (takili >= 6f && iz.takili < 6f)
                        {
                            takilan++;
                            var sn = aps.OrderBy(a => (a.transform.position - p).sqrMagnitude).First();
                            L($"  !!! takilan zombi {d.name} konum {p} en yakin savunmaya yerel {sn.transform.InverseTransformPoint(p)}");
                        }
                        izle[d] = (p, Time.time, takili);
                    }
                }
                if (Time.time - simBas >= sure)
                {
                    L($"sim {sure} sn: vurus " + string.Join(", ", aps.Select(a => $"{a.name} {vurusSay[a]}")) + $"; izlenen zombi {izle.Count}, takilan (6 sn) {takilan}");
                    L($"  katı kutuya giren zombi merkezi {giren}, en derin {enDerin:F2} m");
                    if (vurusMesafe.Count > 0)
                        L($"  vururken yuzeye uzaklik: en az {vurusMesafe.Min():F2} ort {vurusMesafe.Average():F2} en cok {vurusMesafe.Max():F2} ({vurusMesafe.Count} kare)");
                    Bitir();
                }
                return;
        }
    }

    // ------------------------------------------------------------------ Karantina: tel çit
    static Dusman hedefZombi;

    static void Tel()
    {
        switch (adim)
        {
            case 1:
                if (Dusman.Hepsi.Count(d => d != null && !d.OlduMu) == 0) { if (K > 900) { L("zombi gelmedi"); Bitir(); } return; }
                foreach (var t in new[] { "Cit_KontrolBati", "Cit_KontrolDogu", "Cit_AraDogu_Guney", "Sinir_AraDogu_Guney" })
                {
                    var go = GameObject.Find(t);
                    L($"{t}: katman {go?.layer} ({LayerMask.LayerToName(go != null ? go.layer : 0)})");
                }
                hedefZombi = Dusman.Hepsi.First(d => d != null && !d.OlduMu);
                Gec(2);
                return;
            case 2:
                if (K != 2) return;
                foreach (var (ad, zombi, goz) in new[] {
                    ("KontrolDogu", new Vector3(8.3f, 0f, -37.5f), new Vector3(8.0f, 1.6f, -44f)),
                    ("KontrolBati", new Vector3(-7f, 0f, -37.5f), new Vector3(-6.5f, 1.6f, -45f)),
                    ("AraDogu", new Vector3(48.5f, 0f, 37f), new Vector3(42f, 1.6f, 36.8f)) })
                    Dene(ad, zombi, goz);
                // oyuncu çitten geçemiyor
                Vector3 son = It(new Vector3(7f, 0.3f, -43f), Vector3.forward, 60);
                L($"oyuncu KontrolDogu citine yurudu: z {son.z:F2} (cit z -40.6)");
                son = It(new Vector3(42f, 0.3f, 36.6f), Vector3.right, 60);
                L($"oyuncu AraDogu citine yurudu: x {son.x:F2} (cit x 45)");
                Bitir();
                return;
        }
    }

    static void Dene(string ad, Vector3 zombiYeri, Vector3 goz)
    {
        var ajan = hedefZombi.GetComponent<NavMeshAgent>();
        if (NavMesh.SamplePosition(zombiYeri, out NavMeshHit nh, 3f, NavMesh.AllAreas)) zombiYeri = nh.position;
        ajan.Warp(zombiYeri);
        ajan.isStopped = true;
        hedefZombi.zararGormezMi = false;
        hedefZombi.heal = 100000f;
        // CharacterController ışınlanınca fizikte eski yerinde kalıyor: kapat-aç
        var zcc = hedefZombi.GetComponent<CharacterController>();
        if (zcc != null) zcc.enabled = false;
        hedefZombi.transform.position = zombiYeri;
        if (zcc != null) zcc.enabled = true;
        Physics.SyncTransforms();
        var gc = hedefZombi.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.transform.CompareTag("Dusman")).ToList();
        Vector3 hedef = gc.Count > 0 ? gc[0].bounds.center : zombiYeri + Vector3.up * 1.2f;
        L($"  {ad}: zombi {hedefZombi.name} konum {hedefZombi.transform.position} carpistirici {gc.Count} {(gc.Count > 0 ? gc[0].GetType().Name + " " + gc[0].bounds.center : "")}");
        Vector3 yon = (hedef - goz).normalized;
        if (gc.Count > 0)
        {
            bool kendi = gc[0].Raycast(new Ray(goz, yon), out RaycastHit kh, 100f);
            var hepsi = Physics.RaycastAll(goz, yon, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).Select(x => $"{x.collider.name}@{x.distance:F1}(k{x.collider.gameObject.layer})");
            L($"  tani: carpistirici kendi isini {kendi} {(kendi ? kh.distance.ToString("F1") : "")}, katman {hedefZombi.gameObject.layer}, aktif {hedefZombi.gameObject.activeInHierarchy}, tum isabetler: {string.Join(" ", hepsi)}");
        }
        string ilk = Physics.Raycast(goz, yon, out RaycastHit h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.collider.name + $" (katman {h.collider.gameObject.layer})" : "yok";
        string silah = Physics.Raycast(goz, yon, out RaycastHit h2, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h2.collider.name + (h2.transform.CompareTag("Dusman") ? " [ZOMBI]" : "") : "yok";
        // gerçek atış: elde ne varsa onun TekAtis'i
        var kam = gm.benimCam.transform;
        kam.SetPositionAndRotation(goz, Quaternion.LookRotation(yon));
        var s = gm.Weapons.Select(w => w.GetComponent<SilahTemel>()).First(x => x != null && x.silahAktif);
        float once = hedefZombi.heal;
        typeof(SilahTemel).GetMethod("TekAtis", O).Invoke(s, new object[] { yon });
        L($"{ad}: tum katmanlar ilk -> {ilk}; silah isini -> {silah}; {s.GetType().Name} atisi zombi cani {once:F0} -> {hedefZombi.heal:F0} {(hedefZombi.heal < once ? "VURULDU" : "!!! VURULMADI")}");
    }
}
