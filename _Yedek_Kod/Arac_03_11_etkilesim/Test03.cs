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
        EditorSceneManager.OpenScene(mod == "trafo" || mod == "etki" ? "Assets/Scenes/SampleScene.unity" : "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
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
            if (mod == "trafo") Trafo(); else if (mod == "etki" || mod == "etkiK") Etki(); else Tel();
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

    // ------------------------------------------------------------------ etkileşim: itme, mermiyle sarsma, patlayan varil
    static PatlayanVaril varil, es;
    static Rigidbody itilen, vurulan;
    static Vector3 itilenIlk, vurulanIlk, itmeYon;
    static Quaternion vurulanDonus;
    static readonly List<Dusman> kurbanlar = new List<Dusman>();
    static Camera gk;
    static int atesKare;

    static bool Acik(Vector3 p, Rigidbody kendi, float r)
    {
        return Physics.OverlapSphere(p + Vector3.up * 0.7f, r, ~0, QueryTriggerInteraction.Ignore)
            .All(c => c.attachedRigidbody == kendi || c.bounds.max.y < p.y + 0.15f);
    }

    static void ZombiKoy(Dusman d, Vector3 p)
    {
        var ajan = d.GetComponent<NavMeshAgent>();
        if (NavMesh.SamplePosition(p, out NavMeshHit nh, 2f, NavMesh.AllAreas)) p = nh.position;
        if (ajan != null && ajan.enabled) { ajan.Warp(p); ajan.isStopped = true; }
        var zcc = d.GetComponent<CharacterController>();
        if (zcc != null) zcc.enabled = false;
        d.transform.position = p;
        if (zcc != null) zcc.enabled = true;
    }

    static void Cek(string ad, Vector3 hedef)
    {
        if (gk == null)
        {
            gk = new GameObject("TestKamera").AddComponent<Camera>();
            gk.fieldOfView = 55f;
            gk.nearClipPlane = 0.1f;
            gk.farClipPlane = 400f;
            var veri = gk.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            veri.renderPostProcessing = true;
            if (Camera.main != null) { gk.cullingMask = Camera.main.cullingMask; gk.clearFlags = Camera.main.clearFlags; }
            gk.enabled = false;
        }
        Vector3 goz = hedef + itmeYon * -6.5f + Vector3.up * 2.4f + Vector3.Cross(Vector3.up, itmeYon) * 2.5f;
        gk.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(hedef + Vector3.up * 0.6f - goz));
        var rt = new RenderTexture(1280, 720, 24);
        gk.targetTexture = rt;
        gk.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        gk.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, $"etki_{ad}.jpg"), tex.EncodeToJPG(88));
        rt.Release();
    }

    static void Etki()
    {
        var silah = gm.Weapons.Select(w => w.GetComponent<SilahTemel>()).First(x => x != null && x.silahAktif);
        var tekAtis = typeof(SilahTemel).GetMethod("TekAtis", O);
        if (mod == "etkiK")
        {
            // Karantina: statik (Rigidbody'siz) kırmızı varil de patlasın
            if (adim == 1 && K == 20)
            {
                L($"Karantina patlayan: varil {PatlayanVaril.Hepsi.Count(v => !v.tup)} (statik {PatlayanVaril.Hepsi.Count(v => !v.tup && v.GetComponent<Rigidbody>() == null)}), tup {PatlayanVaril.Hepsi.Count(v => v.tup)}");
                varil = PatlayanVaril.Hepsi.FirstOrDefault(v => !v.tup && v.GetComponent<Rigidbody>() == null);
                if (varil == null) { L("statik varil yok"); Bitir(); return; }
                Vector3 vp = varil.Sinir().center;
                Vector3 goz = vp + new Vector3(-6f, 1.2f, 0f);
                Vector3 y = (vp - goz).normalized;
                gm.benimCam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(y));
                string ilk = Physics.Raycast(goz, y, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.collider.name : "yok";
                for (int i = 0; i < 3; i++) tekAtis.Invoke(silah, new object[] { y });
                L($"statik varil {varil.name} {vp}: isin ilk {ilk}, can {varil.can:F0}, yaniyor {varil.Yaniyor}");
                Gec(9);
            }
            if (adim == 9 && K == 70) { L($"statik varil patladi {varil == null || varil.Patladi}"); Bitir(); }
            return;
        }
        switch (adim)
        {
            case 1:
            {
                if (K < 20) return;
                var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
                if (gg != null) { gg.Saat = 13f; gg.gununSuresi = 100000f; }
                L($"patlayan: varil {PatlayanVaril.Hepsi.Count(v => !v.tup)}, tup {PatlayanVaril.Hepsi.Count(v => v.tup)}; oyuncuda itme {oyuncu.GetComponent<OyuncuItme>() != null}; silah {silah.GetType().Name} guc {silah.power}");
                var adaylar = Object.FindObjectsOfType<Rigidbody>().Where(r => r.CompareTag("DevrilenObje") && !r.isKinematic && r.GetComponent<PatlayanVaril>() == null).ToList();
                itilen = adaylar.Where(r => r.name.StartsWith("Barrel_02") && Acik(r.position, r, 2.2f)).OrderBy(r => (r.position - oyuncu.transform.position).sqrMagnitude).FirstOrDefault();
                vurulan = adaylar.Where(r => r.name.StartsWith("cardboard") && Acik(r.position, r, 1.2f)).OrderBy(r => (r.position - oyuncu.transform.position).sqrMagnitude).FirstOrDefault();
                L($"itilecek {(itilen != null ? itilen.name + " " + itilen.mass + " kg " + itilen.position + " egim " + Vector3.Angle(itilen.transform.up, Vector3.up).ToString("F0") : "YOK")}; vurulacak {(vurulan != null ? vurulan.name + " " + vurulan.mass + " kg " + vurulan.position : "YOK")}");
                if (itilen != null)
                {
                    itmeYon = Vector3.forward;
                    itilenIlk = itilen.position;
                    Isinla(new Vector3(itilen.position.x, itilen.position.y + 0.2f, itilen.position.z) - itmeYon * 1.6f);
                }
                Gec(2);
                return;
            }
            case 2:
                // 1.5 sn boyunca 4 m/sn ile varile doğru yürü
                if (itilen != null && K <= 45) oyuncu.Move(itmeYon * 4f * Time.deltaTime + Vector3.down * 0.1f * Time.deltaTime);
                if (itilen != null && K <= 60 && K % 5 == 0)
                    L($"  itme k{K}: yol {Vector3.Distance(itilenIlk, itilen.position):F2} hiz {itilen.velocity.magnitude:F2} egim {Vector3.Angle(itilen.transform.up, Vector3.up):F0} oyuncu-varil {Vector3.Distance(oyuncu.transform.position, itilen.position):F2}");
                if (vurulan != null && K > 75 && K <= 82)
                    L($"  karton k{K}: hiz {vurulan.velocity.magnitude:F2} acisal {vurulan.angularVelocity.magnitude:F2} uyuyor {vurulan.IsSleeping()} kinematik {vurulan.isKinematic} surtunme {vurulan.drag}");
                if (K == 75)
                {
                    if (itilen != null) L($"ITME: {itilen.name} {Vector3.Distance(itilenIlk, itilen.position):F2} m gitti, dik kaldi {Vector3.Dot(itilen.transform.up, Vector3.up) > 0.8f}");
                    if (vurulan != null)
                    {
                        vurulanIlk = vurulan.position;
                        Vector3 goz = vurulan.worldCenterOfMass + new Vector3(0f, 0.8f, -5f);
                        Vector3 y = (vurulan.worldCenterOfMass - goz).normalized;
                        gm.benimCam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(y));
                        vurulanDonus = vurulan.rotation;
                        string isabet = Physics.Raycast(goz, y, out RaycastHit vh, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? vh.collider.name : "yok";
                        tekAtis.Invoke(silah, new object[] { y });
                        L($"  mermi isini ilk isabet: {isabet}");
                    }
                }
                if (K == 105)
                {
                    if (vurulan != null) L($"MERMI: {vurulan.name} {Vector3.Distance(vurulanIlk, vurulan.position):F2} m gitti / dondu {Quaternion.Angle(vurulanDonus, vurulan.rotation):F0} derece");
                    Gec(3);
                }
                return;
            case 3:
            {
                // patlayan varil: açıkta, dinamik bir kırmızı varil
                if (Dusman.Hepsi.Count(d => d != null && !d.OlduMu) < 3) { if (K > 900) { L("zombi gelmedi"); Bitir(); } return; }
                // en açıkta duran kırmızı varil: 2.5 m içinde en az engel
                varil = PatlayanVaril.Hepsi.Where(v => !v.tup && v.GetComponent<Rigidbody>() != null && NavMesh.SamplePosition(v.transform.position, out NavMeshHit _, 1.5f, NavMesh.AllAreas))
                    .OrderBy(v => Physics.OverlapSphere(v.transform.position + Vector3.up * 0.7f, 2.5f, ~0, QueryTriggerInteraction.Ignore)
                        .Count(c => c.attachedRigidbody != v.GetComponent<Rigidbody>() && c.bounds.max.y > v.transform.position.y + 0.15f && c.GetComponentInParent<Dusman>() == null))
                    .FirstOrDefault();
                if (varil == null) { L("acikta varil yok"); Bitir(); return; }
                Vector3 vp = varil.Sinir().center;
                itmeYon = Vector3.forward;
                // yanına bir gaz tüpü getir: zincirleme
                es = PatlayanVaril.Hepsi.Where(v => v.tup && v.GetComponent<Rigidbody>() != null).OrderBy(v => (v.transform.position - vp).sqrMagnitude).FirstOrDefault();
                if (es != null)
                {
                    var erb = es.GetComponent<Rigidbody>();
                    erb.position = es.transform.position = new Vector3(vp.x + 2.2f, varil.transform.position.y + 0.02f, vp.z);
                    erb.velocity = Vector3.zero;
                }
                kurbanlar.Clear();
                var canli = Dusman.Hepsi.Where(d => d != null && !d.OlduMu).Take(4).ToList();
                Vector3[] ofset = { new Vector3(-1.6f, 0, 0.8f), new Vector3(0.5f, 0, 2.2f), new Vector3(-0.8f, 0, -3.4f), new Vector3(3.6f, 0, 1.5f) };
                for (int i = 0; i < canli.Count; i++) { ZombiKoy(canli[i], new Vector3(vp.x, varil.transform.position.y, vp.z) + ofset[i]); kurbanlar.Add(canli[i]); }
                Physics.SyncTransforms();
                L($"varil {varil.name} {vp}, es tup {(es != null ? es.name : "yok")}, zombi {kurbanlar.Count}: " + string.Join(", ", kurbanlar.Select(d => $"{d.name.Split(' ')[0]} {Vector3.Distance(d.transform.position, vp):F1} m bomba {d.bombaHasari}")));
                Gec(4);
                return;
            }
            case 4:
                if (K == 3) Cek("0_once", varil.Sinir().center);
                if (K == 5 || K == 8 || K == 11)
                {
                    Vector3 vp = varil.Sinir().center;
                    Vector3 goz = vp + new Vector3(0f, 1.2f, -7f);
                    Vector3 y = (vp - goz).normalized;
                    gm.benimCam.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(y));
                    tekAtis.Invoke(silah, new object[] { y });
                    L($"  atis {(K - 2) / 3}: varil cani {varil.can:F0} yaniyor {varil.Yaniyor}");
                    if (K == 11) atesKare = kare;
                }
                if (atesKare > 0)
                {
                    int s = kare - atesKare;
                    if (s == 24) Cek("1_yaniyor", varil.Sinir().center);
                    if (s == 50) Cek("2_patlama", varil.Sinir().center);
                    if (s == 62) Cek("3_patlama2", varil.Sinir().center);
                    if (s == 140) Cek("4_zemin_atesi", varil.Sinir().center);
                    if (s == 150)
                    {
                        L($"PATLAMA: varil patladi {varil == null || varil.Patladi}, zincir tup patladi {(es == null ? "yok" : (es == null || es.Patladi).ToString())}");
                        L($"  zombiler: " + string.Join(", ", kurbanlar.Select(d => d == null ? "yok edildi" : $"{d.name.Split(' ')[0]} {(d.OlduMu ? "OLDU" : "sag can " + d.heal.ToString("F0"))}")));
                        L($"  kalan patlayan {PatlayanVaril.Hepsi.Count}");
                    }
                    if (s == 400) { L($"  sonra: varil nesnesi silindi {varil == null}, yanik izi {GameObject.Find("YanikIzi") != null}"); Bitir(); }
                }
                return;
        }
    }
}
