using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 09.11 pompali cift namlu, hasar sayilari, uzuv tepkisi, parcalanma.
// -ptOut <klasor> [-ptSahne yol]
public static class ParcalanmaTest
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIs, hata;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static DateTime bekleBitis = DateTime.MinValue;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-ptOut") ?? "X:/parcalanma_test";
        Directory.CreateDirectory(cikti);
        ParcalanmaKurulum.Kur();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-ptSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && !m.StartsWith("[")) L("[uyari] " + m.Split('\n')[0]);
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) { sonIs += bekle; isler.Add((sonIs, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { sonIs = 40; Kur(); return; }
            if (kare < 40) return;
            if (DateTime.Now < bekleBitis) return;
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i); i--;
                a();
                if (DateTime.Now < bekleBitis) break;
            }
            if (isler.Count == 0) Bitir(hata == 0 ? 0 : 1);
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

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
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));
    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        Temizle();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        disKam = new GameObject("DisKamera").AddComponent<Camera>();
        disKam.enabled = false;
        disKam.fieldOfView = 45f;
        disKam.nearClipPlane = 0.05f;
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        Kontrol((cam.cullingMask & (1 << 2)) != 0, "ana kamera Ignore Raycast katmanini ciziyor (kopan parcalar gorunur): maske " + cam.cullingMask);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var kut = SesKutuphanesi.Al();
        Kontrol(kut != null && kut.uzuvKopma != null && kut.uzuvKopma.Length == 2 && kut.kafaPatlama != null && kut.etDusme != null && kut.etDusme.Length == 2
                && kut.yankiDogus != null && kut.yankiRezonans != null && kut.yankiSonme != null && kut.yankiOldurme != null && kut.uiOnay != null,
                "ses kutuphanesi: parcalanma + yanki + ui klipleri bagli");
        Kontrol(Resources.Load<Material>("Efektler/Malzeme/Kan_Et") != null && Resources.Load<Material>("Efektler/Malzeme/Kemik") != null, "et / kemik malzemeleri var");
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        Sonra(5, CiftNamluTesti);
    }

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 d = nokta - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

    static Dusman ZombiKoy(string ad, float mesafe, float yan, float can = -1f)
    {
        Vector3 nokta = cam.transform.position + Ileri() * mesafe + Vector3.Cross(Vector3.up, Ileri()) * yan;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(Kalip(ad), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        if (can > 0f) z.heal = can;
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        if (z != null && !z.OlduMu)
        {
            Vector3 bakis = cam.transform.position - z.transform.position; bakis.y = 0f;
            z.transform.rotation = Quaternion.LookRotation(bakis);
        }
    }

    static Transform Kemik(Dusman z, HumanBodyBones b) => z.GetComponent<Animator>().GetBoneTransform(b);

    // kameradan kemiğin ortasına mermi: gerçek isabet işlemi (IsabetIsle) zombinin kapsülüne çarpınca
    static bool Vur(int silah, Dusman z, Vector3 hedef, out string not)
    {
        var s = Silah(silah);
        Vector3 kaynak = cam.transform.position;
        Vector3 yon = (hedef - kaynak).normalized;
        not = "";
        if (!Physics.Raycast(kaynak, yon, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { not = "isin bir sey vurmadi"; return false; }
        if (hit.collider.GetComponentInParent<Dusman>() != z)
        {
            not = $"isin baska seye carpti: {hit.collider.name} @ {hit.point} d {hit.distance:F2} (hedef {hedef}, kamera {kaynak}, zombi {z.transform.position}, kapsul {z.GovdeSiniri.min}-{z.GovdeSiniri.max})";
            return false;
        }
        Cagir(s, "IsabetIsle", hit, kaynak, yon, 1f);
        return true;
    }

    // görünen gövde araması neden kemik bulamıyor: ışın, çarpışan, deri sınırları, geniş pencerede deneme
    static void Teshis(string ad, Dusman z, Vector3 hedef)
    {
        Vector3 kaynak = cam.transform.position, yon = (hedef - kaynak).normalized;
        var satir = new StringBuilder($"TESHIS {ad}: ");
        if (Physics.Raycast(kaynak, yon, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            satir.Append($"carpan {hit.collider.name} (katman {hit.collider.gameObject.layer}) d {hit.distance:F2}, hedefe {Vector3.Distance(kaynak, hedef):F2}; ");
        bool dar = DusmanYuzeyi.Bul(z.gameObject, kaynak, yon, Mathf.Max(0f, hit.distance - 0.7f), hit.distance + 2.5f, out Vector3 n1, out _, out Transform k1);
        bool genis = DusmanYuzeyi.Bul(z.gameObject, kaynak, yon, 0f, 100f, out Vector3 n2, out _, out Transform k2);
        satir.Append($"dar {dar} {(k1 != null ? k1.name : "-")} @{(dar ? Vector3.Distance(kaynak, n1).ToString("F2") : "-")}, genis {genis} {(k2 != null ? k2.name : "-")} @{(genis ? Vector3.Distance(kaynak, n2).ToString("F2") : "-")}; ");
        bool gogus = DusmanYuzeyi.Bul(z.gameObject, kaynak, (z.GovdeSiniri.center - kaynak).normalized, 0f, 100f, out _, out _, out Transform k3);
        satir.Append($"gogus {gogus} {(k3 != null ? k3.name : "-")}; ");
        foreach (var r in z.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var b = r.bounds;
            var m = new Mesh();
            r.BakeMesh(m);
            m.RecalculateBounds();
            Bounds yerel = m.bounds;
            Vector3 ol = r.transform.localToWorldMatrix.MultiplyPoint3x4(yerel.center);
            Vector3 os = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one).MultiplyPoint3x4(yerel.center);
            satir.Append($"[{r.name} sinir {b.center:F2} {b.size:F2} | pisik yerel {yerel.center:F2} {yerel.size:F2} -> olcekli {ol:F2} olceksiz {os:F2} | olcek {r.transform.lossyScale:F3} kok {(r.rootBone != null ? r.rootBone.name : "-")}] ");
            Object.Destroy(m);
        }
        var ys = z.GetComponent<DusmanYuzeyi>();
        if (ys != null)
        {
            var parcalar = (Array)typeof(DusmanYuzeyi).GetField("parcalar", O).GetValue(ys);
            foreach (var p in parcalar) satir.Append($"(olcekliMi {Alan(p.GetType(), "olcekliMi").GetValue(p)}) ");
        }
        L(satir.ToString());
    }

    static Parcalanma P(Dusman z) => z.GetComponent<Parcalanma>();
    static int KopanSayisi() => Object.FindObjectsOfType<KopanParca>().Length;

    static void YandanCek(string ad, Dusman z, float uzak = 2.6f, float yukseklik = 1.2f)
    {
        Vector3 merkez = z.transform.position + Vector3.up * yukseklik;
        Vector3 yan = Vector3.Cross(Vector3.up, Ileri());
        disKam.transform.position = merkez + yan * uzak - Ileri() * 1.2f + Vector3.up * 0.4f;
        disKam.transform.rotation = Quaternion.LookRotation(merkez - disKam.transform.position);
        Cek(ad, disKam);
    }

    // ---------------- 1) çift namlu ----------------
    static void CiftNamluTesti()
    {
        var p = (Pompalı)Silah(1);
        gm.SilahiAnindaDegistir(1);
        Dusman tek = null, cift = null;
        float tekHasar = 0f, ciftHasar = 0f;
        Sonra(5, () =>
        {
            tek = ZombiKoy("Warzombie", 5f, 0f, 5000f);
            p.atesEdebilirMi = true;
            Yaz(p, "kalanMermi", 6);
        });
        Sonra(4, () => { Durdur(tek); Bak(tek.GovdeSiniri.center); });
        Sonra(4, () =>
        {
            float once = tek.heal;
            int mermi = Al<int>(p, "kalanMermi");
            Yaz(p, "ıcerideAtesSıklıgı", 0f);
            Cagir(p, "TetikCek");
            tekHasar = once - tek.heal;
            Kontrol(!p.CiftAtis && p.SonSacma == p.pelletCount && Al<int>(p, "kalanMermi") == mermi - 1, $"tek atis: cift {p.CiftAtis}, sacma {p.SonSacma}, fisek {mermi}->{Al<int>(p, "kalanMermi")}, hasar {tekHasar:F0}");
        });
        Sonra(1, () => Cek("pompali_tek_atis"));
        Sonra(30, () =>
        {
            Object.Destroy(tek.gameObject);
            cift = ZombiKoy("Warzombie", 5f, 0f, 5000f);
        });
        Sonra(4, () => { Durdur(cift); Bak(cift.GovdeSiniri.center); });
        Sonra(4, () =>
        {
            float once = cift.heal;
            int mermi = Al<int>(p, "kalanMermi");
            float bekleme = p.dısarıdaAtesSıklıgı;
            Yaz(p, "ıcerideAtesSıklıgı", 0f);
            Yaz(p, "ciftIstek", true);
            Cagir(p, "TetikCek");
            Yaz(p, "ciftIstek", false);
            ciftHasar = once - cift.heal;
            float sonraki = Al<float>(p, "ıcerideAtesSıklıgı") - Time.time;
            Kontrol(p.CiftAtis && p.SonSacma == p.pelletCount * 2 && Al<int>(p, "kalanMermi") == mermi - 2,
                $"cift atis: cift {p.CiftAtis}, sacma {p.SonSacma}, fisek {mermi}->{Al<int>(p, "kalanMermi")}, hasar {ciftHasar:F0} (tek {tekHasar:F0}, oran {ciftHasar / Mathf.Max(1f, tekHasar):F2})");
            Kontrol(ciftHasar > tekHasar * 1.6f, "cift namlu hasari tek atisin ~2 kati");
            Kontrol(sonraki > bekleme * 1.4f, $"cift atistan sonra bekleme {sonraki:F2} sn (tek {bekleme:F2})");
            var tepki = cift.Tepki;
            L($"cift atis tepki: egilme hizi {Al<Vector3>(tepki, "egilmeHiz").magnitude:F0}, itme {Al<Vector3>(tepki, "itme").magnitude:F2}");
        });
        Sonra(1, () => Cek("pompali_cift_atis"));
        Sonra(2, () => Cek("pompali_cift_atis_b"));
        Sonra(3, () =>
        {
            // hasar sayısı ve can çubuğu açık mı
            var sayilar = Object.FindObjectsOfType<RectTransform>(true).Where(r => r.name.StartsWith("Sayi") && r.parent != null && r.parent.name == "HasarSayilari" && r.gameObject.activeSelf).ToList();
            var cubuk = Object.FindObjectsOfType<RectTransform>(true).Where(r => r.name.StartsWith("CanCubugu") && r.gameObject.activeSelf).ToList();
            Kontrol(sayilar.Count >= 1 && cubuk.Count >= 1, $"hasar sayisi {sayilar.Count} ('{string.Join(",", sayilar.Select(s => s.GetComponent<TextMeshProUGUI>().text))}'), can cubugu {cubuk.Count}");
            Cek("hasar_sayisi_ve_cubuk");
        });
        // tek fişek kaldıysa sağ tık tek atar
        Sonra(5, () =>
        {
            Yaz(p, "kalanMermi", 1);
            Yaz(p, "ıcerideAtesSıklıgı", 0f);
            Yaz(p, "ciftIstek", true);
            Cagir(p, "TetikCek");
            Yaz(p, "ciftIstek", false);
            Kontrol(!p.CiftAtis && Al<int>(p, "kalanMermi") == 0, $"tek fisekle sag tik: cift {p.CiftAtis}, kalan {Al<int>(p, "kalanMermi")}");
            Object.Destroy(cift.gameObject);
        });
        Sonra(20, () => { gm.SilahiAnindaDegistir(0); Temizle(); });
        Sonra(5, UzuvTepkiTesti);
    }

    // ---------------- 2) uzva göre vuruş tepkisi ----------------
    static void UzuvTepkiTesti()
    {
        Dusman z = null;
        Sonra(3, () => z = ZombiKoy("Warzombie", 4f, 0f, 5000f));
        Sonra(4, () => Durdur(z));
        Sonra(2, () =>
        {
            Transform sol = Kemik(z, HumanBodyBones.LeftLowerLeg);
            Teshis("bacak", z, Vector3.Lerp(sol.position, Kemik(z, HumanBodyBones.LeftFoot).position, 0.25f));
            bool ok = Vur(0, z, Vector3.Lerp(sol.position, Kemik(z, HumanBodyBones.LeftFoot).position, 0.25f), out string not);
            var t = z.Tepki;
            float diz = Al<float[]>(t, "dizHiz")[0];
            Kontrol(ok && diz > 20f, $"keles bacak vurusu: isabet {ok} {not}, diz yay hizi {diz:F0}");
        });
        Sonra(3, () =>
        {
            float diz = Al<float[]>(z.Tepki, "dizAci")[0];
            Kontrol(diz > 4f, $"diz 0.1 sn sonra {diz:F1} derece bukulu");
            YandanCek("tepki_diz", z, 2.4f, 0.8f);
            Cek("can_cubugu_fps");
        });
        Sonra(15, () =>
        {
            Durdur(z);
            Transform kol = Kemik(z, HumanBodyBones.RightLowerArm);
            bool ok = Vur(0, z, kol.position, out string not);
            var k = Al<Vector3[]>(z.Tepki, "kolHiz")[1];
            L($"keles kol vurusu (sag onkol): isabet {ok} {not}, kol yay hizi {k.magnitude:F0}");
        });
        Sonra(3, () => YandanCek("tepki_kol", z));
        Sonra(10, () => { Temizle(); });
        Sonra(3, KolKopmaTesti);
    }

    // ---------------- 3) kol: keleşle birikim, magnumla tek atış ----------------
    static void KolKopmaTesti()
    {
        Dusman z = null, m = null;
        float guc0 = 0f;
        Sonra(3, () => { z = ZombiKoy("Warzombie", 4.5f, -1.1f); m = ZombiKoy("copzombie", 4.5f, 1.2f); });
        Sonra(4, () => { Durdur(z); Durdur(m); });
        Sonra(1, () =>
        {
            guc0 = z.dusmanPower;
            L($"keles hedefi can {z.heal:F0} / {z.MaxCan:F0}, parcalanma {(P(z) != null)}");
        });
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            Sonra(3, () =>
            {
                Durdur(z);
                if (z.OlduMu || P(z).KopanSayisi > 0) return;
                Transform ust = Kemik(z, HumanBodyBones.LeftUpperArm), alt = Kemik(z, HumanBodyBones.LeftLowerArm);
                Vector3 hedef = Vector3.Lerp(ust.position, alt.position, 0.6f);
                // görünen gövdede hangi kemik bulunuyor (teşhis)
                Vector3 kay = cam.transform.position, yon = (hedef - kay).normalized;
                string kemikAdi = "-";
                if (Physics.Raycast(kay, yon, out RaycastHit h, 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && DusmanYuzeyi.Bul(z.gameObject, kay, yon, Mathf.Max(0f, h.distance - 0.7f), h.distance + 2.5f, out _, out _, out Transform km) && km != null)
                    kemikAdi = km.name + " -> bolge " + Cagir(P(z), "Bolge", km);
                bool ok = Vur(0, z, hedef, out string not);
                L($"keles kol atis {k}: isabet {ok} {not}, kemik {kemikAdi}, can {z.heal:F0}, kopan {P(z).KopanSayisi}, birikim [{string.Join(",", Al<float[]>(P(z), "birikim").Select(x => x.ToString("F0")))}]");
            });
        }
        Sonra(2, () =>
        {
            Kontrol(P(z).KopanSayisi == 1 && !z.OlduMu, $"keles: kola yigilan hasarla kol koptu (kopan {P(z).KopanSayisi}), zombi sag {!z.OlduMu}, parca sayisi {KopanSayisi()}");
            Kontrol(z.dusmanPower < guc0 * 0.7f, $"kolu kopan zombi daha zayif vuruyor: {guc0:F4} -> {z.dusmanPower:F4}");
            var olcek = Kemik(z, HumanBodyBones.LeftUpperArm).localScale.x;
            var olcekAlt = Kemik(z, HumanBodyBones.LeftLowerArm).localScale.x;
            L($"sonuk kemik olcekleri: ust kol {olcek:F4}, on kol {olcekAlt:F4}");
            YandanCek("kol_keles_a", z);
            Cek("kol_keles_fps");
        });
        Sonra(20, () => YandanCek("kol_keles_b", z));
        // magnum: tek atışta kol
        Sonra(3, () =>
        {
            Durdur(m);
            Transform alt = Kemik(m, HumanBodyBones.RightLowerArm), el = Kemik(m, HumanBodyBones.RightHand);
            Teshis("magnum onkol", m, Vector3.Lerp(alt.position, el.position, 0.3f));
            var sw = Stopwatch.StartNew();
            bool ok = Vur(2, m, Vector3.Lerp(alt.position, el.position, 0.3f), out string not);
            L($"magnum on kol: isabet {ok} {not} ({sw.ElapsedMilliseconds} ms), can {m.heal:F0}");
        });
        Sonra(1, () =>
        {
            Kontrol(P(m).KopanSayisi == 1, $"magnum tek atista on kolu kopardi: kopan {P(m).KopanSayisi}, sag {!m.OlduMu}");
            YandanCek("kol_magnum_a", m);
        });
        Sonra(10, () => { YandanCek("kol_magnum_b", m); Durdur(m); Bak(m.GovdeSiniri.center); });
        Sonra(3, () =>
        {
            // kart kapandı: can çubuğu ve kopuk kol FPS'ten
            Vur(0, m, m.GovdeSiniri.center, out _);
            var cubuk = Object.FindObjectsOfType<RectTransform>(true).Where(r => r.name.StartsWith("CanCubugu") && r.gameObject.activeSelf).ToList();
            L($"FPS can cubugu: {cubuk.Count} acik, alfa {(cubuk.Count > 0 ? cubuk[0].GetComponent<CanvasGroup>().alpha : -1f):F2}, konum {(cubuk.Count > 0 ? cubuk[0].anchoredPosition.ToString() : "-")}");
        });
        Sonra(1, () => Cek("kol_magnum_fps"));
        // kesik yakından
        Sonra(2, () =>
        {
            var kesik = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "KesikYeri");
            Kontrol(kesik != null, "govdede kesik (et + kemik) var");
            if (kesik != null)
            {
                disKam.transform.position = kesik.position + kesik.forward * 0.45f + Vector3.up * 0.15f;
                disKam.transform.rotation = Quaternion.LookRotation(kesik.position - disKam.transform.position);
                Cek("kesik_yakin", disKam);
            }
            var parca = Object.FindObjectsOfType<KopanParca>().OrderBy(k => Vector3.Distance(k.transform.position, m.transform.position)).FirstOrDefault();
            if (parca != null)
            {
                var b = parca.GetComponentInChildren<MeshRenderer>().bounds;
                disKam.transform.position = b.center + new Vector3(0.5f, 0.45f, 0.5f);
                disKam.transform.rotation = Quaternion.LookRotation(b.center - disKam.transform.position);
                Cek("kopan_kol_yakin", disKam);
                L($"kopan kol: konum {parca.transform.position}, sinir {b.size}, rb hiz {parca.GetComponent<Rigidbody>().velocity.magnitude:F1}, uyuyor {parca.GetComponent<Rigidbody>().IsSleeping()}");
            }
        });
        Sonra(5, () => { Temizle(); });
        Sonra(3, OlumTesti);
    }

    // ---------------- 4) öldüren vuruş: kafa patlama, bacak, çift namlu yakından ----------------
    static void OlumTesti()
    {
        Dusman k = null, b = null, c = null;
        Sonra(3, () =>
        {
            k = ZombiKoy("Zombiegirl", 5f, -1.3f);
            b = ZombiKoy("copzombie", 4.5f, 1.3f, 30f);
        });
        Sonra(4, () => { Durdur(k); Durdur(b); });
        Sonra(2, () =>
        {
            var sw = Stopwatch.StartNew();
            bool ok = Vur(3, k, Kemik(k, HumanBodyBones.Head).position + Vector3.up * 0.06f, out string not);
            L($"sniper kafa: isabet {ok} {not}, {sw.ElapsedMilliseconds} ms");
        });
        Sonra(1, () =>
        {
            Kontrol(k.OlduMu && P(k).KafaPatladi, $"sniper kafadan oldurunce kafa patladi: oldu {k.OlduMu}, patladi {P(k).KafaPatladi}, parca {Object.FindObjectsOfType<KopanParca>().Count(x => x.name == "KafaParcasi" || x.name == "EtParcasi")}");
            YandanCek("kafa_patlama_a", k, 2.6f, 1.5f);
            Cek("kafa_patlama_fps");
        });
        Sonra(4, () => YandanCek("kafa_patlama_b", k, 2.6f, 1.2f));
        Sonra(25, () => YandanCek("kafa_patlama_c", k, 2.8f, 0.6f));
        Sonra(2, () =>
        {
            Durdur(b);
            Transform alt = Kemik(b, HumanBodyBones.LeftLowerLeg), ayak = Kemik(b, HumanBodyBones.LeftFoot);
            bool ok = Vur(2, b, Vector3.Lerp(alt.position, ayak.position, 0.25f), out string not);
            L($"magnum bacak (can 30): isabet {ok} {not}");
        });
        Sonra(1, () =>
        {
            Kontrol(b.OlduMu && P(b).KopanSayisi >= 1, $"oldurulen zombinin bacagi koptu: oldu {b.OlduMu}, kopan {P(b).KopanSayisi}");
            YandanCek("bacak_a", b, 2.8f, 0.7f);
        });
        Sonra(30, () => YandanCek("bacak_b", b, 3f, 0.5f));
        // çift namlu yakından: gerçek atış yolu (saçmalar)
        Sonra(3, () =>
        {
            Temizle();
            c = ZombiKoy("Warzombie", 4f, 0f);
        });
        Sonra(4, () => { Durdur(c); Bak(c.GovdeSiniri.center + Vector3.up * 0.25f); gm.SilahiAnindaDegistir(1); });
        Sonra(4, () =>
        {
            var p = (Pompalı)Silah(1);
            p.atesEdebilirMi = true;
            Yaz(p, "kalanMermi", 6);
            Yaz(p, "ıcerideAtesSıklıgı", 0f);
            Yaz(p, "ciftIstek", true);
            Cagir(p, "TetikCek");
            Yaz(p, "ciftIstek", false);
            L($"cift namlu 4 m: oldu {c.OlduMu}, kopan {P(c).KopanSayisi}, kafa {P(c).KafaPatladi}");
        });
        Sonra(2, () => Cek("cift_namlu_yakin_fps"));
        Sonra(6, () => YandanCek("cift_namlu_yakin_yan", c, 3f, 1f));
        Sonra(5, () => { gm.SilahiAnindaDegistir(0); Temizle(); });
        Sonra(3, BombaTesti);
    }

    // ---------------- 5) bomba ----------------
    static void BombaTesti()
    {
        var liste = new List<Dusman>();
        Vector3 merkez = Vector3.zero;
        Sonra(3, () =>
        {
            for (int i = 0; i < 4; i++) liste.Add(ZombiKoy(i % 2 == 0 ? "Warzombie" : "Zombiegirl", 9f + (i / 2) * 1.2f, (i % 2 == 0 ? -1f : 1f) * 1.1f));
        });
        Sonra(4, () =>
        {
            foreach (var d in liste) Durdur(d);
            merkez = liste.Aggregate(Vector3.zero, (a, d) => a + d.transform.position) / liste.Count + Vector3.up * 0.3f;
            var b = Object.Instantiate(gm.Granate, merkez, Quaternion.identity);
            var g = b.GetComponent<Granate>();
            int once = KopanSayisi();
            Cagir(g, "Patla");
            int olen = liste.Count(d => d.OlduMu);
            L($"bomba: olen {olen}/{liste.Count}, kopan parca {KopanSayisi() - once}, zombi basi kopan {string.Join(",", liste.Select(d => P(d) != null ? P(d).KopanSayisi : -1))}");
            Kontrol(olen == liste.Count && liste.Sum(d => P(d).KopanSayisi) >= 2, "bomba dibindeki zombilerin uzuvlari savruldu");
        });
        Sonra(2, () => Cek("bomba_fps_a"));
        Sonra(8, () =>
        {
            disKam.transform.position = merkez + Vector3.up * 3.2f - Ileri() * 5f;
            disKam.transform.rotation = Quaternion.LookRotation(merkez - disKam.transform.position);
            Cek("bomba_ustten", disKam);
        });
        Sonra(30, () =>
        {
            disKam.transform.position = merkez + Vector3.up * 3.2f - Ileri() * 5f;
            disKam.transform.rotation = Quaternion.LookRotation(merkez - disKam.transform.position);
            Cek("bomba_ustten_1sn", disKam);
            var parcalar = Object.FindObjectsOfType<KopanParca>();
            float enAlt = parcalar.Length > 0 ? parcalar.Min(p => p.transform.position.y) : 0f;
            L($"1 sn sonra {parcalar.Length} parca, en alcak y {enAlt:F2} (zemin ~{merkez.y - 0.3f:F2}), hareketli {parcalar.Count(p => p.GetComponent<Rigidbody>().velocity.magnitude > 0.5f)}");
            Kontrol(parcalar.All(p => p.transform.position.y > merkez.y - 1.5f), "hicbir parca zeminin altina dusmedi");
        });
        // 11 sn sonra gömülüp silinmeli
        Sonra(1, () => { bekleBitis = DateTime.Now; });
        Sonra(30 * 12, () =>
        {
            int kalan = KopanSayisi();
            Kontrol(kalan == 0, $"12 sn sonra kopan parca kalmadi: {kalan}");
        });
        Sonra(3, () => { Temizle(); });
        Sonra(3, KalabalikTesti);
    }

    // ---------------- 6) yük: çok parça birikince sınır ----------------
    static void KalabalikTesti()
    {
        var sw = new Stopwatch();
        long enUzun = 0;
        for (int i = 0; i < 8; i++)
        {
            int k = i;
            Dusman z = null;
            Sonra(2, () => z = ZombiKoy(k % 3 == 0 ? "copzombie" : k % 3 == 1 ? "Warzombie" : "Zombiegirl", 7f + (k % 4), (k % 2 == 0 ? -1f : 1f) * (0.8f + k * 0.2f), 20f));
            Sonra(3, () =>
            {
                Durdur(z);
                sw.Restart();
                var pc = P(z);
                // doğrudan: dört uzuv + kafa (en ağır durum)
                z.Death();
                for (int u = 0; u < 4; u++) Cagir(pc, "UzuvKes", u, false, Ileri(), 1.2f);
                Cagir(pc, "KafaPatlat", Ileri(), 1f);
                enUzun = Math.Max(enUzun, sw.ElapsedMilliseconds);
            });
        }
        Sonra(5, () =>
        {
            int n = KopanSayisi();
            L($"8 zombi x (4 uzuv + kafa): en uzun parcalama {enUzun} ms, sahnedeki parca {n}");
            Kontrol(enUzun < 120, "bir zombiyi tamamen parcalamak 120 ms'den kisa");
            Cek("kalabalik_fps");
        });
        Sonra(40, () =>
        {
            int batan = Object.FindObjectsOfType<KopanParca>().Count(p => Al<float>(p, "batma") >= 0f);
            L($"sinir: {KopanSayisi()} parca, batan {batan}");
            Temizle();
        });
    }
}
