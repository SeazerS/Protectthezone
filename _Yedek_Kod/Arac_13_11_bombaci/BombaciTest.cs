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
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): bombaci asker testi, kare kare kayit + olcum
// -btOut <klasor> [-btSahne sehir|karantina] [-btIsik] [-btSenaryo A,B,C,D,E]
public static class BombaciTest
{
    static string cikti, senaryoAdi = "hazir";
    static int kare, hata, adimBas, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder csv = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static GameManager gm;
    static Camera kam;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kayit, kuruldu, isikli, girisli, girisGoruldu;
    static readonly HashSet<Dusman> benim = new HashSet<Dusman>();
    static Func<Vector3> kamKonum, kamBak;
    static SavunmaNoktasi jen;
    static GameObject hedefNokta;
    static Vector3 jenYuzey;
    static HashSet<string> secili;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} {senaryoAdi} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-btOut") ?? "X:/bombaci/test";
        isikli = Environment.GetCommandLineArgs().Contains("-btIsik");
        secili = new HashSet<string>((Arg("-btSenaryo") ?? "A,B,C,D,E").Split(','));
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        string sahne = Arg("-btSahne") == "karantina" ? "Assets/Scenes/KarantinaSokagi.unity" : "Assets/Scenes/SampleScene.unity";
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        // -btGiris: giris sinematigi oynasin (girisin askerlerinde bomba gogste, hata yok mu)
        girisli = Environment.GetCommandLineArgs().Contains("-btGiris");
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, !girisli);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static bool adimda;
    static int eklemeYeri;
    static void Ekle((int, Func<bool>, Action) x) { if (adimda) isler.Insert(eklemeYeri++, x); else isler.Add(x); }
    static void Sonra(int bekle, Action a) { Ekle((bekle, null, a)); }
    static void Kosulla(int bekle, Func<bool> k, Action a) { Ekle((bekle, k, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare > 5000) { L("zaman asimi"); Bitir(2); return; }
            if (girisli && GirisSahnesi.Oynuyor && kare % 60 == 0)
            {
                var gb = Object.FindObjectsOfType<Transform>().Where(t => t.name == "AskerBombasi").ToList();
                var ak = Object.FindObjectsOfType<BombaciAsker>().Length;
                L($"giris: bombaci {ak}, gogus bombasi {gb.Count}" + (gb.Count > 0 ? " (" + gb[0].parent?.name + ")" : ""));
                girisGoruldu = true;
            }
            if (!kuruldu)
            {
                if (GirisSahnesi.Oynuyor || kare < 40 || GameManager.Instance == null) return;
                if (girisli) L("giris bitti, goruldu=" + girisGoruldu);
                kuruldu = true;
                Kur();
            }
            // dalganin kendi zombileri karismasin
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            foreach (var ps in Object.FindObjectsOfType<ParticleSystem>()) { var m = ps.main; if (m.cullingMode != ParticleSystemCullingMode.AlwaysSimulate) m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; }
            foreach (var d in benim) if (d != null) { var an = d.GetComponent<Animator>(); if (an != null) an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }

            if (isler.Count > 0)
            {
                var adim = isler[0];
                bool zamani = kare - adimBas >= adim.bekle;
                if (zamani && (adim.kosul == null || adim.kosul() || kare - adimBas > adim.bekle + 300))
                {
                    if (adim.kosul != null && !adim.kosul()) L("KOSUL ZAMAN ASIMI");
                    isler.RemoveAt(0);
                    adimBas = kare;
                    adimda = true; eklemeYeri = 0;
                    adim.is_();
                    adimda = false;
                }
            }
            else { Bitir(hata == 0 ? 0 : 1); return; }
            Izle();
            if (kayit) KareCek();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "durum.csv"), csv.ToString());
        L($"BITTI kod={kod} hata={hata}");
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    // ------------------------------------------------------------ kamera
    static void Kamera()
    {
        rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var go = new GameObject("BtKamera");
        kam = go.AddComponent<Camera>();
        kam.fieldOfView = 50f;
        kam.nearClipPlane = 0.05f;
        kam.farClipPlane = 400f;
        var ek = go.AddComponent<UniversalAdditionalCameraData>();
        ek.renderPostProcessing = true;
        kam.targetTexture = rt;
        kam.enabled = false;
        var mg = new GameObject("BtMikro");
        mikro = mg.AddComponent<Camera>();
        mikro.fieldOfView = 40f;
        mikro.nearClipPlane = 0.02f;
        mikro.farClipPlane = 200f;
        mg.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        mikro.enabled = false;
        if (isikli)
        {
            var l = new GameObject("BtIsik").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Spot;
            l.spotAngle = 60f;
            l.range = 30f;
            l.intensity = 8f;
            l.shadows = LightShadows.None;
        }
    }

    static void KareCek()
    {
        if (kamKonum != null)
        {
            Vector3 p = kamKonum(), b = kamBak();
            kam.transform.position = Vector3.Lerp(kam.transform.position, p, 0.3f);
            kam.transform.rotation = Quaternion.Slerp(kam.transform.rotation, Quaternion.LookRotation(b - kam.transform.position), 0.4f);
        }
        Canvas.ForceUpdateCanvases();
        kam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{senaryoAdi}_{vKare:00000}.jpg"), tex.EncodeToJPG(90));
        if (mikroKonum != null)
        {
            Vector3 p = mikroKonum(), b = mikroBak();
            mikro.transform.SetPositionAndRotation(p, Quaternion.LookRotation(b - p));
            mikro.targetTexture = rt;
            mikro.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, $"M{senaryoAdi}_{vKare:00000}.jpg"), tex.EncodeToJPG(90));
        }
        vKare++;
    }

    static Camera mikro;
    static Func<Vector3> mikroKonum, mikroBak;

    static void KamSabit(Vector3 p, Vector3 b) { kamKonum = () => p; kamBak = () => b; kam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(b - p)); }

    // ------------------------------------------------------------ kurulum
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).FirstOrDefault(p => p != null && p.name.StartsWith(bas));

    static void Kur()
    {
        gm = GameManager.Instance;
        Kamera();
        Yaz(gm, "remainingEnemy", 500);
        jen = SavunmaNoktasi.Hepsi.FirstOrDefault(s => s != null);
        var noktalar = gm.EnemyAttackPoint;
        hedefNokta = noktalar.OrderBy(n => jen != null ? Vector3.Distance(n.transform.position, jen.GovdeSiniri.center) : 0f).First();
        jenYuzey = jen.YuzeyNoktasi(hedefNokta.transform.position);
        L($"jenerator {jen.name} merkez {jen.GovdeSiniri.center} hedef {hedefNokta.name} {hedefNokta.transform.position}; bar {gm.AttackHeal:F3}");
        var asker = Kalip("Warzombie");
        var b = asker.GetComponent<BombaciAsker>();
        L($"asker kalibi {asker.name} bombaci={(b != null)} kukreme={(b != null && b.kukreme != null ? b.kukreme.name : "-")}");

        if (secili.Contains("A")) SenaryoA();
        if (secili.Contains("B")) SenaryoB();
        if (secili.Contains("C")) SenaryoC();
        if (secili.Contains("D")) SenaryoD();
        if (secili.Contains("E")) SenaryoE();
        if (secili.Contains("F")) SenaryoF();
    }

    // ------------------------------------------------------------ F: oyuncunun kamerasindan, arayuzle (PIM CEKILDI yazisi + ipucu)
    static Dusman f1;
    static GameObject yem;
    static void SenaryoF()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("F");
            var c = gm.benimCam;
            Vector3 ileri = Vector3.ProjectOnPlane(c.transform.forward, Vector3.up).normalized;
            Vector3 p = c.transform.position + ileri * 11f;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
            f1 = Koy(Kalip("Warzombie"), p, -ileri);
            yem = new GameObject("BtYem");
            yem.transform.position = c.transform.position + ileri * 1.5f;
            f1.DusmanBelirtec(yem);
            izlenen = f1; izBas = Time.time;
            // oyun kamerasi + arayuz (TanitimCek gibi)
            kamKonum = null;
            mikroKonum = null;
            kam = c;
            kam.targetTexture = rt;
            kam.cullingMask |= 1 << 5;
            foreach (var cv in Object.FindObjectsOfType<Canvas>())
            {
                if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                cv.renderMode = RenderMode.ScreenSpaceCamera;
                cv.worldCamera = c;
                cv.planeDistance = c.nearClipPlane * 1.5f;
            }
            L($"F asker oyuncunun {Vector3.Distance(p, c.transform.position):F1} m onunde");
        });
        Sonra(20, () => { f1.EnemyHeal(f1.MaxCan * 0.55f); });
        Sonra(75, () => { f1.EnemyHeal(99999f); });
        Kosulla(5, () => Fitiller().Count == 0, () => L("F patladi"));
        Sonra(30, () => { L("F bitti"); izlenen = null; });
    }

    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject);
        benim.Clear();
    }

    // jeneratorden mesafe kadar uzakta, yolu duz ve acik nokta
    static Vector3 Nokta(float mesafe, int sira = 0)
    {
        var adaylar = new List<(float puan, Vector3 p)>();
        for (int i = 0; i < 24; i++)
        {
            Vector3 yon = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
            Vector3 p = jenYuzey + yon * mesafe;
            if (!NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas)) continue;
            var yol = new NavMeshPath();
            if (!NavMesh.CalculatePath(h.position, hedefNokta.transform.position, NavMesh.AllAreas, yol) || yol.status != NavMeshPathStatus.PathComplete) continue;
            float uz = 0f;
            for (int k = 1; k < yol.corners.Length; k++) uz += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
            Vector3 a = h.position + Vector3.up * 1.2f, c = jenYuzey + Vector3.up * 1.2f;
            bool acik = !Physics.Linecast(a, c, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float puan = (acik ? 0f : 100f) + (uz - mesafe);
            adaylar.Add((puan, h.position));
        }
        var s = adaylar.OrderBy(x => x.puan).ToList();
        if (s.Count == 0) throw new Exception("nokta yok");
        return s[Mathf.Min(sira, s.Count - 1)].p;
    }

    static Dusman Koy(GameObject kalip, Vector3 p, Vector3 bakis)
    {
        Cagir(gm, "DusmanOlustur", kalip);
        var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
        benim.Add(d);
        bakis.y = 0f;
        d.transform.SetPositionAndRotation(p, Quaternion.LookRotation(bakis.sqrMagnitude > 0.01f ? bakis : Vector3.forward));
        var a = d.GetComponent<NavMeshAgent>();
        if (a != null && a.enabled && a.isOnNavMesh) a.Warp(p);
        d.DusmanBelirtec(hedefNokta);
        return d;
    }

    static List<MonoBehaviour> Fitiller() => Object.FindObjectsOfType<MonoBehaviour>().Where(m => m != null && m.GetType().Name == "Fitil").ToList();
    static int Oldurme() => Al<int>(gm, "toplamOldurme");

    // her karede secili askerin durumu
    static Dusman izlenen;
    static float izBas;
    static void Izle()
    {
        if (izlenen == null) return;
        var b = izlenen.GetComponent<BombaciAsker>();
        if (b == null) return;
        var an = izlenen.GetComponent<Animator>();
        string ad = "?";
        foreach (var n in new[] { "Walk", "Kos", "Saldiri", "Saldiri2", "Death" }) if (an.GetCurrentAnimatorStateInfo(0).IsName(n)) ad = n;
        var bomba = Al<Transform>(b, "bomba");
        Transform kafa = an.GetBoneTransform(HumanBodyBones.Head), el = an.GetBoneTransform(HumanBodyBones.RightHand);
        float kafaUz = bomba != null && kafa != null ? Vector3.Distance(bomba.position, kafa.position) : -1f;
        float kafaUst = bomba != null && kafa != null ? bomba.position.y - kafa.position.y : -9f;
        float elUz = bomba != null && el != null ? Vector3.Distance(bomba.position, el.position) : -1f;
        var ag = izlenen.GetComponent<NavMeshAgent>();
        float hiz = ag != null && ag.enabled ? ag.velocity.magnitude : 0f;
        float jUz = Vector3.Distance(izlenen.transform.position, jen.YuzeyNoktasi(izlenen.transform.position));
        csv.AppendLine(string.Join(";", senaryoAdi, (Time.time - izBas).ToString("F3"), Al<object>(b, "durum"), Al<float>(b, "ikAgirlik").ToString("F2"),
            ad, hiz.ToString("F2"), kafaUz.ToString("F3"), kafaUst.ToString("F3"), elUz.ToString("F3"), jUz.ToString("F2"), izlenen.OlduMu ? 1 : 0, an.speed.ToString("F2"),
            bomba != null && bomba.parent != null ? bomba.parent.name : "-"));
    }

    static void Basla(string ad) { senaryoAdi = ad; vKare = 0; kayit = true; L("=== senaryo " + ad); }

    // ------------------------------------------------------------ A: pimi ceker, kalabalikla kosar, vurulur, dusen bomba yanindakileri goturur
    static Dusman a1;
    static readonly List<Dusman> komsu = new List<Dusman>();
    static float bar0; static int old0;
    static void SenaryoA()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("A");
            Vector3 p = Nokta(16f);
            Vector3 ileri = (jenYuzey - p); ileri.y = 0f; ileri.Normalize();
            Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            a1 = Koy(Kalip("Warzombie"), p, ileri);
            komsu.Clear();
            komsu.Add(Koy(Kalip("copzombie"), p + sag * 1.7f - ileri * 0.4f, ileri));
            komsu.Add(Koy(Kalip("copzombie"), p - sag * 1.7f - ileri * 0.6f, ileri));
            komsu.Add(Koy(Kalip("Zombiegirl"), p - ileri * 2.0f + sag * 0.3f, ileri));
            izlenen = a1; izBas = Time.time;
            kamKonum = () => a1.transform.position + a1.transform.forward * 2.7f + a1.transform.right * 0.9f + Vector3.up * 1.55f;
            kamBak = () => a1.transform.position + Vector3.up * 1.45f;
            kam.transform.SetPositionAndRotation(kamKonum(), Quaternion.LookRotation(kamBak() - kamKonum()));
            var an = a1.GetComponent<Animator>();
            mikroKonum = () => { var k = an.GetBoneTransform(HumanBodyBones.Head); return k.position + a1.transform.forward * 1.1f + a1.transform.right * 0.45f + Vector3.up * 0.1f; };
            mikroBak = () => { var k = an.GetBoneTransform(HumanBodyBones.Head); var e = an.GetBoneTransform(HumanBodyBones.RightHand); return (k.position + e.position) * 0.5f; };
            L($"A asker {p} jenerator uzakligi {Vector3.Distance(p, jenYuzey):F1}");
        });
        Sonra(30, () =>
        {
            bar0 = gm.AttackHeal; old0 = Oldurme();
            izBas = Time.time;
            a1.EnemyHeal(a1.MaxCan * 0.55f);
            L($"A hasar: can {a1.heal:F0}/{a1.MaxCan:F0}");
        });
        Sonra(16, () => L("A t0.53 pim=" + a1.GetComponent<BombaciAsker>().PimCekildi));
        Sonra(50, () =>
        {
            // genis cekim: bomba duser, patlar
            Vector3 p = a1.transform.position, f = a1.transform.forward, r = a1.transform.right;
            // binanin icine dusmesin: acik taraf
            Vector3 k1 = p + r * 7.5f + Vector3.up * 2.6f - f * 1.5f, k2 = p - r * 7.5f + Vector3.up * 2.6f - f * 1.5f;
            bool bos1 = !Physics.Linecast(p + Vector3.up * 1.2f, k1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            KamSabit(bos1 ? k1 : k2, p + f * 1.5f + Vector3.up * 0.8f);
            mikroKonum = null;
            string k = string.Join(", ", komsu.Select(z => $"{z.name.Replace("(Clone)", "")} {Vector3.Distance(z.transform.position, p):F1}m"));
            L($"A olduruluyor; komsular: {k}; jenerator {Vector3.Distance(p, jen.YuzeyNoktasi(p)):F1} m");
            a1.EnemyHeal(99999f);
        });
        Kosulla(2, () => Fitiller().Count > 0, () =>
        {
            var f = Fitiller()[0];
            var l = f.GetComponentInChildren<Light>();
            L($"A bomba yerde, fitil: {Fitiller().Count}, kivilcim={(f.transform.Find("FitilKivilcimi") != null)}, isik={(l != null ? l.range.ToString("F1") : "yok")}, asker {Vector3.Distance(f.transform.position, a1.transform.position):F2} m");
        });
        Sonra(40, () => { var f = Fitiller(); if (f.Count > 0) L($"A bomba yuvarlandi: askere {Vector3.Distance(f[0].transform.position, a1.transform.position):F2} m, kivilcim={(f[0].transform.Find("FitilKivilcimi") != null)}, parcacik={(f[0].GetComponentInChildren<ParticleSystem>() != null ? f[0].GetComponentInChildren<ParticleSystem>().particleCount : -1)}"); });
        Sonra(1, () =>
        {
            // yerdeki bombanin yakin cekimi
            var f = Fitiller();
            if (f.Count == 0) return;
            Vector3 tp = f[0].transform.position;
            Vector3 geri = Vector3.ProjectOnPlane(tp - kam.transform.position, Vector3.up).normalized;
            Vector3 yan = Vector3.Cross(Vector3.up, geri);
            Vector3 mp = tp + yan * 1.0f + Vector3.up * 0.7f - geri * 0.6f;
            mikroKonum = () => mp;
            mikroBak = () => tp;
        });
        Kosulla(10, () => Fitiller().Count == 0, () => L("A patladi"));
        Sonra(40, () =>
        {
            L($"A sonuc: komsu olen {komsu.Count(z => z == null || z.OlduMu)}/{komsu.Count}, oldurme +{Oldurme() - old0}, bar {bar0:F3} -> {gm.AttackHeal:F3}");
            izlenen = null;
            mikroKonum = null;
        });
    }

    // ------------------------------------------------------------ B: jeneratore kosar, dibine birakir
    static Dusman b1;
    static void SenaryoB()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("B");
            Vector3 p = Nokta(11f, 1);
            Vector3 ileri = (jenYuzey - p); ileri.y = 0f; ileri.Normalize();
            Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            b1 = Koy(Kalip("Warzombie"), p, ileri);
            // jeneratore vuran iki zombi (hasarsiz): patlama onlari da goturmeli
            Vector3 on = jen.YuzeyNoktasi(p) - ileri * 0.9f;
            var z1 = Koy(Kalip("copzombie"), on + sag * 1.4f, ileri);
            var z2 = Koy(Kalip("Zombiegirl"), on - sag * 1.4f, ileri);
            z1.dusmanPower = 0f; z2.dusmanPower = 0f;
            komsu.Clear(); komsu.Add(z1); komsu.Add(z2);
            izlenen = b1; izBas = Time.time;
            Vector3 orta = (p + jenYuzey) * 0.5f;
            KamSabit(orta + sag * 9f + Vector3.up * 3.2f - ileri * 1f, orta + Vector3.up * 0.6f + ileri * 1f);
            Vector3 jy = jenYuzey;
            mikroKonum = () => jy - ileri * 2.6f + sag * 2.2f + Vector3.up * 1.3f;
            mikroBak = () => jy - ileri * 0.4f + Vector3.up * 0.6f;
            L($"B asker {p} jenerator uzakligi {Vector3.Distance(p, jenYuzey):F1}; vuruc {b1.dusmanPower:F3}");
        });
        Sonra(15, () =>
        {
            bar0 = gm.AttackHeal; old0 = Oldurme();
            izBas = Time.time;
            b1.EnemyHeal(b1.MaxCan * 0.55f);
        });
        Kosulla(5, () => Fitiller().Count > 0, () => L($"B birakti: jenerator {Vector3.Distance(b1.transform.position, jen.YuzeyNoktasi(b1.transform.position)):F2} m, vuruyor={b1.VuruyorMu}, bar {gm.AttackHeal:F3}"));
        Sonra(20, () =>
        {
            var f = Fitiller();
            Vector3 bp = f.Count > 0 ? f[0].transform.position : Vector3.zero;
            L($"B bomba yeri {bp}, jenerator yuzeyine {Vector3.Distance(bp, jen.YuzeyNoktasi(bp)):F2} m; vuranlar: " +
              string.Join(", ", komsu.Select(z => z == null ? "yok" : $"{z.name.Replace("(Clone)", "")} bombaya {Vector3.Distance(z.GovdeSiniri.ClosestPoint(bp), bp):F2} m vuruyor={z.VuruyorMu}")));
        });
        Kosulla(5, () => Fitiller().Count == 0, () => L("B patladi"));
        Sonra(45, () =>
        {
            L($"B sonuc: asker oldu={b1 == null || b1.OlduMu}, vuranlar olen {komsu.Count(z => z == null || z.OlduMu)}/2, oldurme +{Oldurme() - old0} (0 olmali), bar {bar0:F3} -> {gm.AttackHeal:F3} (fark {bar0 - gm.AttackHeal:F3}, beklenen ~{(b1 != null ? b1.dusmanPower * 3f : 0f):F3})");
            izlenen = null;
            mikroKonum = null;
        });
    }

    // ------------------------------------------------------------ C: kosarken sag kolu kopar, bomba duser
    static Dusman c1;
    static void SenaryoC()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("C");
            Vector3 p = Nokta(17f, 4);
            Vector3 ileri = (jenYuzey - p); ileri.y = 0f; ileri.Normalize();
            c1 = Koy(Kalip("Warzombie"), p, ileri);
            izlenen = c1; izBas = Time.time;
            kamKonum = () => c1.transform.position + c1.transform.right * 4.2f + c1.transform.forward * 1.2f + Vector3.up * 1.9f;
            kamBak = () => c1.transform.position + Vector3.up * 1.2f;
            kam.transform.SetPositionAndRotation(kamKonum(), Quaternion.LookRotation(kamBak() - kamKonum()));
        });
        Sonra(10, () => { old0 = Oldurme(); izBas = Time.time; c1.EnemyHeal(c1.MaxCan * 0.55f); });
        Sonra(45, () =>
        {
            var p = c1.GetComponent<Parcalanma>();
            L("C kol kesiliyor, parcalanma=" + (p != null));
            Vector3 p0 = c1.transform.position;
            KamSabit(kam.transform.position, p0 + c1.transform.forward * 2f + Vector3.up * 0.9f);
            Cagir(p, "UzuvKes", 1, false, c1.transform.right, 1f);
        });
        Kosulla(2, () => Fitiller().Count > 0, () => L("C bomba dustu"));
        Kosulla(5, () => Fitiller().Count == 0, () => L("C patladi"));
        Sonra(35, () => { L($"C sonuc: asker oldu={c1 == null || c1.OlduMu}, oldurme +{Oldurme() - old0}"); izlenen = null; });
    }

    // ------------------------------------------------------------ D: pim cekmeden olur, patlama yok
    static Dusman d1;
    static void SenaryoD()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("D");
            Vector3 p = Nokta(14f, 0);
            Vector3 ileri = (jenYuzey - p); ileri.y = 0f; ileri.Normalize();
            d1 = Koy(Kalip("Warzombie"), p, ileri);
            izlenen = d1; izBas = Time.time;
            kamKonum = () => d1.transform.position + d1.transform.forward * 3.2f + d1.transform.right * 1.4f + Vector3.up * 1.6f;
            kamBak = () => d1.transform.position + Vector3.up * 1.3f;
            kam.transform.SetPositionAndRotation(kamKonum(), Quaternion.LookRotation(kamBak() - kamKonum()));
        });
        Sonra(25, () => { var b = d1.GetComponent<BombaciAsker>(); var bo = Al<Transform>(b, "bomba"); L("D gogus bombasi: " + (bo != null ? bo.parent.name + " " + bo.position : "yok")); d1.EnemyHeal(99999f); KamSabit(kam.transform.position, d1.transform.position + Vector3.up * 0.8f); });
        Sonra(60, () => { L($"D sonuc: fitil {Fitiller().Count} (0 olmali), asker oldu={d1.OlduMu}"); izlenen = null; });
    }

    // ------------------------------------------------------------ E: jeneratore vururken esige iner
    static Dusman e1;
    static void SenaryoE()
    {
        Sonra(1, () =>
        {
            Temizle();
            Basla("E");
            Vector3 p = Nokta(3f, 0);
            Vector3 ileri = (jenYuzey - p); ileri.y = 0f; ileri.Normalize();
            Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            e1 = Koy(Kalip("Warzombie"), p, ileri);
            izlenen = e1; izBas = Time.time;
            KamSabit(p + sag * 6f + Vector3.up * 2.4f - ileri * 2.5f, p + ileri * 1.2f + Vector3.up * 1.0f);
        });
        Kosulla(10, () => e1.VuruyorMu, () => { bar0 = gm.AttackHeal; old0 = Oldurme(); izBas = Time.time; L("E vuruyor, esige indiriliyor; bar " + bar0.ToString("F3")); e1.EnemyHeal(e1.MaxCan * 0.55f); });
        Kosulla(5, () => Fitiller().Count > 0, () => L($"E birakti, bar {gm.AttackHeal:F3}"));
        Kosulla(5, () => Fitiller().Count == 0, () => L("E patladi"));
        Sonra(40, () => { L($"E sonuc: asker oldu={e1 == null || e1.OlduMu}, oldurme +{Oldurme() - old0}, bar {bar0:F3} -> {gm.AttackHeal:F3}"); izlenen = null; });
    }
}
