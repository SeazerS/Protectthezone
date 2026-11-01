// Gecici dogrulama araci - SADECE proje KOPYASINDA calisir. (ZombiTest.cs'in Karantina Sokagi sahnesine uyarlanmis hali)
// Sahneyi acar, Play moduna girer (domain reload kapali), Time.captureFramerate ile oyunu hizli calistirir,
// zombileri izler: hedefe ulasan/olen/takilan zombileri, NavMesh ve tetikleyici geometrisini kaydeder, PNG alir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class KarantinaZombiTest
{
    static string outDir, sahneYolu;
    static float sure = 240f;
    static int fps = 50;
    static float hiz = 1f;
    static string sonAsama = "";
    static int azamiCanliGorulen;
    static StringBuilder log = new StringBuilder();
    static bool basladi;
    static int kare;
    static GameManager gm;
    static float sonFill = -1f;

    class Iz
    {
        public Dusman d;
        public int id;
        public string ad;
        public float dogum;
        public List<(float t, Vector3 p)> yol = new List<(float, Vector3)>();
        public bool takildiYazildi;
        public float sonLog;
        public bool oldu;
        public Queue<string> tampon = new Queue<string>();
        public int elleIzle; // elle SetDestination sonrasi kac kare daha yazilacak
        public bool vurusYazildi;
    }
    static int vurusSayisi, saldiriDurumundaOlen;
    static readonly List<float> vurusMesafeleri = new List<float>();
    static Dictionary<Dusman, Iz> izler = new Dictionary<Dusman, Iz>();
    static int sayac;
    static List<BoxCollider> hedefler = new List<BoxCollider>();

    static CultureInfo C => CultureInfo.InvariantCulture;
    static string V(Vector3 v) => "(" + v.x.ToString("F2", C) + "," + v.y.ToString("F2", C) + "," + v.z.ToString("F2", C) + ")";
    static string F(float f) => f.ToString("F3", C);

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-ztOut") outDir = args[i + 1];
            if (args[i] == "-ztSure") sure = float.Parse(args[i + 1], C);
            if (args[i] == "-ztFps") fps = int.Parse(args[i + 1], C);
            if (args[i] == "-ztHiz") hiz = float.Parse(args[i + 1], C);
            if (args[i] == "-ztSahne") sahneYolu = args[i + 1];
        }
        Directory.CreateDirectory(outDir);
        try
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorSceneManager.OpenScene(sahneYolu ?? KarantinaSahne.SahneYolu, OpenSceneMode.Single);
            Statik();
            Yaz();
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { L("HATA " + e); Yaz(); EditorApplication.Exit(2); }
    }

    static void L(string s) { log.AppendLine(s); }
    static void Yaz() { File.WriteAllText(Path.Combine(outDir, "log.txt"), log.ToString(), Encoding.UTF8); }

    // Oyun baslamadan: hedef tetikleyicileri, NavMesh'in hedef cevresindeki durumu, spawn -> hedef yollari.
    static void Statik()
    {
        var g = UnityEngine.Object.FindObjectOfType<GameManager>();
        L("=== STATIK");
        foreach (var ap in g.EnemyAttackPoint)
        {
            var bc = ap.GetComponent<BoxCollider>();
            L($"Hedef {ap.name} pos={V(ap.transform.position)} rot={V(ap.transform.eulerAngles)} lossyScale={V(ap.transform.lossyScale)} trig={bc.isTrigger} center={V(bc.center)} size={V(bc.size)} worldBounds min={V(bc.bounds.min)} max={V(bc.bounds.max)} tag={ap.tag} layer={ap.layer}");
            bool ok = NavMesh.SamplePosition(ap.transform.position, out NavMeshHit h, 10f, NavMesh.AllAreas);
            L($"  NavMesh en yakin nokta: {ok} {V(h.position)} mesafe={F(h.distance)}  icinde={Icinde(bc, h.position, 0.3f)}");
            // hedef ofset diski
            int icinde = 0, toplam = 0;
            for (float r = 0; r <= 0.35f; r += 0.175f)
                for (int a = 0; a < 12; a++)
                {
                    Vector3 o = new Vector3(Mathf.Cos(a * 30 * Mathf.Deg2Rad) * r, 0, Mathf.Sin(a * 30 * Mathf.Deg2Rad) * r);
                    if (NavMesh.SamplePosition(ap.transform.position + o, out NavMeshHit hh, 10f, NavMesh.AllAreas))
                    {
                        toplam++;
                        if (Icinde(bc, hh.position, 0.3f)) icinde++;
                    }
                }
            L($"  ofset diski: {icinde}/{toplam} nokta tetikleyiciyle kesisiyor (r=0.3 kapsul)");
            // tetikleyicinin icinde NavMesh var mi? kutu tabaninda izgara
            int nm = 0, nmTop = 0;
            for (float x = -0.5f; x <= 0.5f; x += 0.1f)
                for (float z = -0.5f; z <= 0.5f; z += 0.1f)
                {
                    Vector3 p = bc.transform.TransformPoint(bc.center + Vector3.Scale(new Vector3(x, -0.5f, z), bc.size));
                    nmTop++;
                    if (NavMesh.SamplePosition(p, out NavMeshHit hh, 3f, NavMesh.AllAreas) && Icinde(bc, hh.position, 0.0f)) nm++;
                }
            L($"  tetikleyici tabanindaki izgaranin {nm}/{nmTop} noktasinin yakininda kutunun ICINDE NavMesh var");
            hedefler.Add(bc);
        }
        for (int s = 0; s < g.EnemySpawnPoint.Length; s++)
            foreach (var ap in g.EnemyAttackPoint)
            {
                var path = new NavMeshPath();
                Vector3 sp = g.EnemySpawnPoint[s].transform.position;
                NavMesh.SamplePosition(sp, out NavMeshHit sh, 10f, NavMesh.AllAreas);
                NavMesh.CalculatePath(sh.position, ap.transform.position, NavMesh.AllAreas, path);
                Vector3 son = path.corners.Length > 0 ? path.corners[path.corners.Length - 1] : Vector3.zero;
                float uz = 0; for (int i = 1; i < path.corners.Length; i++) uz += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                L($"Yol spawn{s} {V(sp)} -> {ap.name}: {path.status} kose={path.corners.Length} uzunluk={F(uz)} son={V(son)} hedefe={F(Vector3.Distance(son, ap.transform.position))} sonIcinde={Icinde(ap.GetComponent<BoxCollider>(), son, 0.3f)}");
            }
    }

    // Tabanı p'de duran r yaricapli 2 m'lik kapsul kutuyla kesisiyor mu (kutunun yerel uzayinda, yaklasik).
    static bool Icinde(BoxCollider bc, Vector3 p, float r)
    {
        Vector3 yerel = bc.transform.InverseTransformPoint(p) - bc.center;
        Vector3 yarim = bc.size * 0.5f;
        float sc = Mathf.Max(0.0001f, bc.transform.lossyScale.x);
        float rr = r / sc;
        bool xz = Mathf.Abs(yerel.x) <= yarim.x + rr && Mathf.Abs(yerel.z) <= yarim.z + rr;
        bool y = yerel.y + 2f / sc >= -yarim.y && yerel.y <= yarim.y;
        return xz && y;
    }

    static float KutuyaMesafe(BoxCollider bc, Vector3 p)
    {
        Vector3 yerel = bc.transform.InverseTransformPoint(p) - bc.center;
        Vector3 yarim = bc.size * 0.5f;
        float dx = Mathf.Max(0, Mathf.Abs(yerel.x) - yarim.x);
        float dz = Mathf.Max(0, Mathf.Abs(yerel.z) - yarim.z);
        return Mathf.Sqrt(dx * dx + dz * dz) * bc.transform.lossyScale.x;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            if (!basladi)
            {
                basladi = true;
                Time.captureFramerate = fps;
                Time.timeScale = hiz;
                gm = UnityEngine.Object.FindObjectOfType<GameManager>();
                hedefler.Clear();
                foreach (var ap in gm.EnemyAttackPoint) hedefler.Add(ap.GetComponent<BoxCollider>());
                L("=== PLAY basladi fixedDelta=" + F(Time.fixedDeltaTime) + " autoSync=" + Physics.autoSyncTransforms);
                foreach (var cam in Camera.allCameras) L("kamera " + cam.name + " " + V(cam.transform.position));
            }
            kare++;
            float t = Time.time;

            float fill = gm.HealtBar.fillAmount;
            if (sonFill >= 0 && !Mathf.Approximately(fill, sonFill))
                L($"[{F(t)}] CUBUK {F(sonFill)} -> {F(fill)}");
            if (fill < 0.3f)
            {
                gm.HealtBar.fillAmount = 1f;
                L($"[{F(t)}] TEST: cubuk {F(fill)} -> 1 (oyun bitmesin diye)");
                fill = 1f;
            }
            sonFill = fill;
            if (Time.timeScale == 0f) { L("TimeScale 0 - oyun bitti? (kazanma ya da kayip)"); Yaz(); EditorApplication.Exit(4); return; }
            string asama = gm.StageCounter != null ? gm.StageCounter.text : "?";
            if (asama != sonAsama)
            {
                var sd = gm.Stages[Mathf.Clamp((int)Alan(gm, "currentStageIndex"), 0, gm.Stages.Length - 1)];
                L($"[{F(t)}] ===== ASAMA {asama}  toplam={sd.totalEnemyCount} aralik={F(sd.spawnInterval)} grup={sd.enemiesPerSpawn} ayniAnda={sd.azamiCanli} can={F(sd.canCarpani)} hiz={F(sd.hizCarpani)} hasar={F(sd.hasarCarpani)} boss={(sd.bossPrefab != null ? sd.bossPrefab.name : "-")} (onceki asamada en cok ayni anda canli: {azamiCanliGorulen})");
                sonAsama = asama; azamiCanliGorulen = 0;
            }
            int canliSimdi = izler.Values.Count(x => !x.oldu);
            if (canliSimdi > azamiCanliGorulen) azamiCanliGorulen = canliSimdi;

            foreach (var d in UnityEngine.Object.FindObjectsOfType<Dusman>())
            {
                if (!izler.TryGetValue(d, out Iz iz))
                {
                    iz = new Iz { d = d, id = ++sayac, ad = d.name.Replace("(Clone)", ""), dogum = t };
                    izler[d] = iz;
                    var ag0 = d.GetComponent<NavMeshAgent>();
                    L($"[{F(t)}] DOGDU #{iz.id} {iz.ad} pos={V(d.transform.position)} power={F(d.dusmanPower)}");
                    Iz kopya = iz;
                    d.Oldu += () =>
                    {
                        kopya.oldu = true;
                        var cc = kopya.d.GetComponent<CharacterController>();
                        string hd = string.Join(" ", hedefler.Select(h => h.name + ":" + F(KutuyaMesafe(h, kopya.d.transform.position))));
                        var ajan = kopya.d.GetComponent<NavMeshAgent>();
                        var an = kopya.d.GetComponent<Animator>();
                        bool saldiri = an != null && (an.GetCurrentAnimatorStateInfo(0).IsName("Saldiri") || an.GetNextAnimatorStateInfo(0).IsName("Saldiri"));
                        if (saldiri) saldiriDurumundaOlen++;
                        L($"[{F(Time.time)}] OLDU #{kopya.id} {kopya.ad} pos={V(kopya.d.transform.position)} sure={F(Time.time - kopya.dogum)} can={F(kopya.d.heal)} guc={F(kopya.d.dusmanPower)} hiz={F(ajan != null ? ajan.speed : -1)} saldiriAnimasyonunda={saldiri} kutuMesafe {hd}");
                    };
                }
                if (iz.oldu || d.OlduMu) continue;
                iz.yol.Add((t, d.transform.position));

                // vurus basladi mi (Dusman.vuruyor / saldiriyor): jenerator yuzeyine mesafe
                bool vuruyor = (bool)(Alan(d, "vuruyor") ?? false) || d.SaldiriyorMu;
                if (vuruyor && !iz.vurusYazildi)
                {
                    iz.vurusYazildi = true;
                    vurusSayisi++;
                    var sn = (SavunmaNoktasi)Alan(d, "savunma");
                    float m = sn != null ? Vector3.Distance(Vector3.ProjectOnPlane(sn.YuzeyNoktasi(d.transform.position) - d.transform.position, Vector3.up), Vector3.zero) : -1f;
                    vurusMesafeleri.Add(m);
                    L($"[{F(t)}] VURUS #{iz.id} {iz.ad} pos={V(d.transform.position)} jeneratorYuzeyine={F(m)} savunma={(sn != null ? sn.name : "yok")}");
                }

                var agz = d.GetComponent<NavMeshAgent>();
                float enYakin = hedefler.Min(h => KutuyaMesafe(h, d.transform.position));
                if (enYakin < 4f && agz != null && agz.isOnNavMesh)
                {
                    string satir = $"      [{F(t)}] pos={V(d.transform.position)} hasPath={agz.hasPath} pend={agz.pathPending} st={agz.pathStatus} kalan={F(agz.remainingDistance)} dest={V(agz.destination)} vel={V(agz.velocity)} desVel={V(agz.desiredVelocity)} steer={V(agz.steeringTarget)} corners={agz.path.corners.Length} kutuya={F(enYakin)} sonrakiGunc={F((float)Alan(d, "sonrakiHedefGuncelleme"))}";
                    if (iz.elleIzle > 0) { iz.elleIzle--; L("   ELLE" + satir); }
                    iz.tampon.Enqueue(satir);
                    while (iz.tampon.Count > 200) iz.tampon.Dequeue();
                }

                // son 3 sn'de yer degistirme
                float bas = t - 3f;
                Vector3 eski = iz.yol.FirstOrDefault(y => y.t >= bas).p;
                float yerDeg = Vector3.Distance(new Vector3(eski.x, 0, eski.z), new Vector3(d.transform.position.x, 0, d.transform.position.z));
                bool takili = t - iz.dogum > 6f && yerDeg < 0.4f;
                if (takili && (!iz.takildiYazildi || t - iz.sonLog > 10f))
                {
                    bool ilk = !iz.takildiYazildi;
                    iz.takildiYazildi = true;
                    iz.sonLog = t;
                    Detay("TAKILDI", iz, t, yerDeg);
                    if (ilk)
                    {
                        L("    --- son kareler (her 4. kare):");
                        int k = 0;
                        foreach (var s in iz.tampon) { if (k++ % 4 == 0) L(s); }
                        Teshis(iz);
                    }
                }
            }

            if (kare % (fps * 10) == 0)
            {
                int canli = izler.Values.Count(i => !i.oldu);
                L($"[{F(t)}] durum canli={canli} toplam={izler.Count} fill={F(fill)}");
                Yaz();
            }

            if (t >= sure)
            {
                L("=== BITTI");
                L($"OZET: dogan={izler.Count} olen={izler.Values.Count(i => i.oldu)} vurus={vurusSayisi} saldiriAnimasyonundaOlen={saldiriDurumundaOlen} " +
                  $"vurus mesafesi ort={F(vurusMesafeleri.Count > 0 ? vurusMesafeleri.Average() : -1)} min={F(vurusMesafeleri.Count > 0 ? vurusMesafeleri.Min() : -1)} max={F(vurusMesafeleri.Count > 0 ? vurusMesafeleri.Max() : -1)} takilan={izler.Values.Count(i => i.takildiYazildi)}");
                foreach (var iz in izler.Values.Where(i => !i.oldu)) Detay("SONDA_CANLI", iz, t, -1);
                Yaz();
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            L("HATA " + e);
            Yaz();
            EditorApplication.Exit(3);
        }
    }

    static object Alan(object o, string ad)
    {
        var f = o.GetType().GetField(ad, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        return f != null ? f.GetValue(o) : null;
    }

    // Takilan zombinin hedefi NavMesh'e izdusuruluyor mu, yol hesaplanabiliyor mu, elle SetDestination ne yapiyor.
    static void Teshis(Iz iz)
    {
        var d = iz.d;
        var ag = d.GetComponent<NavMeshAgent>();
        var hedef = (GameObject)Alan(d, "hedef");
        Vector3 ofset = (Vector3)Alan(d, "hedefOfset");
        Vector3 istek = hedef.transform.position + ofset;
        L($"    TESHIS hedef={hedef.name} ofset={V(ofset)} istek={V(istek)} Time.time={F(Time.time)} sonrakiGunc={F((float)Alan(d, "sonrakiHedefGuncelleme"))} dusman.enabled={d.enabled} agentType={ag.agentTypeID} baseOffset={F(ag.baseOffset)} height={F(ag.height)} autoBraking={ag.autoBraking} autoRepath={ag.autoRepath} updatePos={ag.updatePosition} areaMask={ag.areaMask}");
        foreach (float r in new[] { 0.1f, 0.5f, 0.8f, 1.0f, 2.0f })
        {
            bool ok = NavMesh.SamplePosition(istek, out NavMeshHit h, r, NavMesh.AllAreas);
            L($"      SamplePosition(istek, r={F(r)}) = {ok} {V(h.position)}");
        }
        var path = new NavMeshPath();
        bool cp = ag.CalculatePath(istek, path);
        L($"      agent.CalculatePath(istek) = {cp} status={path.status} corners={string.Join(" ", path.corners.Select(V))}");
        var path2 = new NavMeshPath();
        bool cp2 = ag.CalculatePath(new Vector3(istek.x, d.transform.position.y, istek.z), path2);
        L($"      agent.CalculatePath(istek, y=zemin) = {cp2} status={path2.status} corners={string.Join(" ", path2.corners.Select(V))}");
        bool sd = ag.SetDestination(istek);
        L($"      ELLE agent.SetDestination(istek) = {sd} -> hasPath={ag.hasPath} pend={ag.pathPending} dest={V(ag.destination)}");
        iz.elleIzle = 40;
    }

    static void Detay(string etiket, Iz iz, float t, float yerDeg)
    {
        var d = iz.d;
        var ag = d.GetComponent<NavMeshAgent>();
        var cc = d.GetComponent<CharacterController>();
        var anim = d.GetComponent<Animator>();
        L($"[{F(t)}] {etiket} #{iz.id} {iz.ad} pos={V(d.transform.position)} yerDeg3s={F(yerDeg)}");
        if (ag != null)
            L($"    agent en={ag.enabled} onNav={ag.isOnNavMesh} stopped={(ag.isOnNavMesh ? ag.isStopped.ToString() : "-")} hasPath={ag.hasPath} pending={ag.pathPending} status={ag.pathStatus} dest={V(ag.destination)} kalan={F(ag.remainingDistance)} vel={V(ag.velocity)} desVel={V(ag.desiredVelocity)} next={V(ag.nextPosition)} speed={F(ag.speed)} r={F(ag.radius)} steer={V(ag.steeringTarget)} corners={ag.path.corners.Length}");
        if (cc != null)
            L($"    cc en={cc.enabled} center={V(cc.center)} r={F(cc.radius)} h={F(cc.height)} worldCenter={V(d.transform.TransformPoint(cc.center))}");
        if (anim != null)
        {
            var st = anim.GetCurrentAnimatorStateInfo(0);
            L($"    anim speed={F(anim.speed)} stateHash={st.shortNameHash} norm={F(st.normalizedTime)} rootMotion={anim.applyRootMotion}");
        }
        foreach (var h in hedefler)
            L($"    {h.name}: kutuyaYatayMesafe={F(KutuyaMesafe(h, d.transform.position))} icinde(r=cc)={Icinde(h, d.transform.position, cc != null ? cc.radius : 0.3f)}");
        var yakin = Physics.OverlapSphere(d.transform.position + Vector3.up, 1.6f, ~0, QueryTriggerInteraction.Collide)
            .Where(c => c.transform.root != d.transform.root).Select(c => c.name + (c.isTrigger ? "[T]" : "") + "@" + V(c.ClosestPoint(d.transform.position + Vector3.up)));
        L("    yakin colliderlar: " + string.Join(", ", yakin));
        if (NavMesh.FindClosestEdge(d.transform.position, out NavMeshHit e, NavMesh.AllAreas))
            L($"    NavMesh kenari: {V(e.position)} mesafe={F(e.distance)} normal={V(e.normal)}");
        Yaz();
    }
}
