using System;
using System.Collections.Generic;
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

// GECICI (sadece kopyada, ses kapali): balta - kare kare darbe goruntuleri, isabet / oldurme / kafa kesme, sira vurusu, sekme, degistirme, yanki kaydi
public static class BaltaDengeTest
{
    static string cikti, sahne;
    static int kare, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static Balta balta;
    static int vurulduSayisi, olduSayisi;
    static readonly List<string> olaylar = new List<string>();
    static bool sadeceGoruntu;
    static float sonHasar; static bool sonKafa;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-btOut") ?? "X:/balta_test";
        sahne = Arg("-btSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        sadeceGoruntu = Arg("-btGoruntu") == "1";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => { sonHasar = has; sonKafa = kafa; vurulduSayisi++; if (oldu) olduSayisi++; olaylar.Add($"{s.GetType().Name} {d.name} kafa={kafa} oldu={oldu} hasar={has:F0} m={mes:F2}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // adım içinde eklenen adımlar sıranın başına (yazıldıkları sırayla) girer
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
            if (kare == 40) { adimBas = 40; Kur(); return; }
            if (kare < 40) return;
            if (isler.Count == 0) { Bitir(hata == 0 ? 0 : 1); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 300) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adimda = true;
            eklemeYeri = 0;
            adim.is_();
            adimda = false;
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
    // 100 cana en yakın sıradan zombi
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f)
        .OrderBy(p => Mathf.Abs(p.GetComponent<Dusman>().heal - 100f)).First();
    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject); }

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
        disKam.fieldOfView = 50f;
        disKam.nearClipPlane = 0.05f;
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Cagir(gm, "LoadStage", 0, 2f, false);
        gm.StopAllCoroutines();

        Kontrol(gm.Weapons.Length == 5, "silah listesi 5 (balta eklendi): " + string.Join(",", gm.Weapons.Select(w => w != null ? w.name : "null")));
        balta = gm.Weapons.Last().GetComponent<Balta>();
        Kontrol(balta != null, "son silah Balta");
        Kontrol(balta.transform.parent != null && balta.transform.parent.name == "SilahKoku", "balta SilahKoku altinda: " + (balta.transform.parent != null ? balta.transform.parent.name : "-"));
        {
            var kl0 = balta.GetComponent<BaltaKollari>();
            L($"ilk durum: hazir {Al<bool>(kl0, "hazir")}, bilek-onkol ucu {Vector3.Distance(kl0.sag.bilek.position, kl0.sag.altKolUc.position):F4} m, bilekOfset {kl0.sag.bilekOfset:F4}, " +
              $"kok olcek {kl0.transform.localScale:F3} lossy {kl0.transform.lossyScale:F3}");
        }
        var k = SesKutuphanesi.Al();
        L($"sesler: savur {k.baltaSavur?.Length ?? 0}, agir {k.baltaAgirSavur != null}, et {k.baltaEt?.Length ?? 0}, kemik {k.baltaKemik != null}, duvar {k.baltaDuvar?.Length ?? 0}, cek {k.baltaCek != null}");

        // açık bir yere bak: önü 4 m boş olan yön
        AcikYoneDon();
        Sonra(10, () => Cagir(gm, "WeaponsChanged", 4));
        Kosulla(5, () => !SilahDegistirme.Suruyor, () =>
        {
            var kl = balta.GetComponent<BaltaKollari>();
            Transform ust = kl.transform.parent;
            L($"omuz sag {ust.InverseTransformPoint(kl.sag.ustKol.position):F3} sol {ust.InverseTransformPoint(kl.sol.ustKol.position):F3} " +
              $"kol a {Vector3.Distance(kl.sag.ustKol.position, kl.sag.altKol.position):F3} b {Vector3.Distance(kl.sag.altKol.position, kl.sag.altKolUc.position):F3}");
            Kontrol(balta.silahAktif, "balta elde (5 / tekerlek)");
            Kontrol(balta.GetComponentsInChildren<Renderer>().All(r => r.enabled), "balta ve kollar gorunur");
            Vector3 vp = cam.WorldToViewportPoint(kl.balta.TransformPoint(new Vector3(0f, 0.405f, 0.045f)));
            L($"bosta kafa ekran ({vp.x:F2},{1f - vp.y:F2}) z={vp.z:F2}, kavrama yerel {ust.InverseTransformPoint(kl.balta.position):F3}, fov {cam.fieldOfView:F1} oran {cam.aspect:F3}");
            string zincir = "";
            for (Transform t = kl.balta; t != null && t != kl.transform; t = t.parent) zincir = t.name + " <- " + zincir;
            L("balta zinciri: " + zincir + " | bilek " + kl.sag.bilek.name + " ebeveyn " + kl.sag.bilek.parent.name + " | altKolUc ebeveyn " + kl.sag.altKolUc.parent.name);
            var hp = BaltaKollari.PozAl(BaltaKollari.Bosta);
            Quaternion gercek = Quaternion.Inverse(ust.rotation) * kl.balta.rotation;
            L($"hedef kavrama {hp.konum:F3} gercek {ust.InverseTransformPoint(kl.balta.position):F3}, donus farki {Quaternion.Angle(hp.donus, gercek):F1} derece; " +
              $"bilek hedef? bilek gercek {ust.InverseTransformPoint(kl.sag.bilek.position):F3}, altKolUc {ust.InverseTransformPoint(kl.sag.altKolUc.position):F3}, " +
              $"tutus {kl.sagTutusKonum:F4} lossy bilek {kl.sag.bilek.lossyScale:F3} el {kl.balta.parent.lossyScale:F3} balta {kl.balta.lossyScale:F3}");
            Cek("00_bosta");
        });
        Sonra(5, DengeTesti);
    }

    static void AcikYoneDon()
    {
        float enIyi = -1f; float yaw = 0f;
        for (int i = 0; i < 24; i++)
        {
            float a = i * 15f;
            Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            float m = Physics.Raycast(cam.transform.position, d, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 12f;
            if (m > enIyi) { enIyi = m; yaw = a; }
        }
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", 0f);
        L($"acik yon {yaw} derece, onu {enIyi:F1} m");
    }

    static void Istek(bool agir)
    {
        var tur = typeof(Balta).GetNestedType("Istek", BindingFlags.NonPublic);
        Yaz(balta, "istek", Enum.Parse(tur, agir ? "Agir" : "Hafif"));
        Yaz(balta, "istekZamani", Time.time);
    }

    // darbe başlat (ya da süreni izle), bitene kadar her kare görüntü; sonrakiniIste: savuruş ortasında sol tık (zincir)
    static void Darbe(bool agir, string ad, bool baslat = true, bool sonrakiniIste = false)
    {
        if (baslat) Istek(agir);
        int no = 0;
        bool istendi = false;
        Kosulla(1, () =>
        {
            if (balta.Savuruyor && balta.DarbeAdi == ad)
            {
                var kl = balta.GetComponent<BaltaKollari>();
                Vector3 vp = cam.WorldToViewportPoint(kl.balta.TransformPoint(new Vector3(0f, 0.405f, 0.045f)));
                Vector3 kp = cam.WorldToViewportPoint(kl.balta.position);
                L($"  {ad} {no:00} t={balta.DarbeZamani:F3} kafa ekran ({vp.x:F2},{1f - vp.y:F2}) z={vp.z:F2} kavrama ({kp.x:F2},{1f - kp.y:F2}) yerel {kl.transform.parent.InverseTransformPoint(kl.balta.position):F3}");
                if (no < 40) Cek($"{ad}_{no:00}");
                no++;
                if (sonrakiniIste && !istendi && balta.DarbeZamani >= 0.2f) { Istek(false); istendi = true; }
            }
            return !balta.Savuruyor || (balta.DarbeAdi != ad && no > 0);
        }, () => L($"{ad}: {no} kare, simdiki {balta.DarbeAdi}"));
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

    static Dusman ZombiKoy(string ad, float mesafe, float yan)
    {
        Vector3 nokta = cam.transform.position + Ileri() * mesafe + Vector3.Cross(Vector3.up, Ileri()) * yan;
        nokta.y = fpc.transform.position.y;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 2f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(Kalip(ad), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        if (z != null && !z.OlduMu) { Vector3 bakis = cam.transform.position - z.transform.position; bakis.y = 0f; z.transform.rotation = Quaternion.LookRotation(bakis); }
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

    static void BasaBak(Dusman z, float yukseklik)
    {
        Vector3 p = z.transform.position + Vector3.up * yukseklik;
        Vector3 d = p - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    // ---------------- isabet ----------------
    static Dusman z1, z2, z3;
    static float can1;

    static void IsabetTesti()
    {
        Temizle();
        AcikYoneDon();
        z1 = ZombiKoy("Zombie", 1.6f, 0f);
        Sonra(8, () =>
        {
            Durdur(z1);
            can1 = z1.heal;
            L($"zombi {z1.name} can {can1:F0}, kafa ustu {z1.KafaUstu.y - z1.transform.position.y:F2} m");
            BasaBak(z1, 1.25f);
            vurulduSayisi = olduSayisi = 0;
            Darbe(false, "sagdan");
        });
        Sonra(2, () =>
        {
            Durdur(z1);
            Kontrol(vurulduSayisi >= 1, $"hafif savurus govdeye isabet ({vurulduSayisi}); can {can1:F0} -> {z1.heal:F0}");
            Kontrol(z1.heal < can1 - 30f, "hafif darbe ~40 hasar");
            L(string.Join("\n", olaylar)); olaylar.Clear();
            BasaBak(z1, 1.62f);
            Darbe(true, "ustten");
        });
        Sonra(2, () =>
        {
            var p = z1.GetComponent<Parcalanma>();
            Kontrol(z1.OlduMu, $"ust darbe kafaya: oldu ({z1.heal:F0})");
            Kontrol(p != null && p.KafaPatladi, "kafa kesildi (Parcalanma)");
            L(string.Join("\n", olaylar)); olaylar.Clear();
            Cek("10_kafa_kesildi");
            disKam.transform.position = z1.transform.position + Ileri() * -0.5f + Vector3.Cross(Vector3.up, Ileri()) * 1.6f + Vector3.up * 1.4f;
            disKam.transform.LookAt(z1.transform.position + Vector3.up * 1.0f);
            Cek("11_kafa_disaridan", disKam);
        });
        // üç zombi yan yana: tek savuruş birden fazlasını keser
        Sonra(20, () =>
        {
            Temizle();
            AcikYoneDon();
            z1 = ZombiKoy("Zombie", 1.5f, -0.6f); z2 = ZombiKoy("Zombie", 1.5f, 0f); z3 = ZombiKoy("Zombie", 1.5f, 0.6f);
        });
        Sonra(8, () =>
        {
            Durdur(z1); Durdur(z2); Durdur(z3);
            BasaBak(z2, 1.2f);
            vurulduSayisi = 0;
            Darbe(false, "sagdan");
        });
        Sonra(2, () =>
        {
            Kontrol(vurulduSayisi >= 2, "tek savurus birden fazla zombi (" + vurulduSayisi + ")");
            L(string.Join("\n", olaylar)); olaylar.Clear();
        });
        // duvar: 0.8 m önünde duvar, balta seker
        Sonra(10, DuvarTesti);
    }

    static void DuvarTesti()
    {
        Temizle();
        Vector3 bas = cam.transform.position;
        Transform mp = balta.KalanMermi != null ? balta.KalanMermi.transform : null;
        string yol = "";
        for (Transform t = mp; t != null; t = t.parent) yol = t.name + (yol.Length > 0 ? "/" : "") + yol;
        L("mermi yazisi yolu: " + yol + " | kardesler: " + (mp != null ? string.Join(",", mp.parent.Cast<Transform>().Select(c => c.name)) : "-"));
        for (int i = 0; i < 72; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
            if (!Physics.Raycast(bas, d, out RaycastHit h, 40f, ~0, QueryTriggerInteraction.Ignore) || h.rigidbody != null || h.collider.GetComponentInParent<Dusman>() != null) continue;
            if (Mathf.Abs(h.normal.y) > 0.3f) continue;
            var cc = fpc.GetComponent<CharacterController>();
            cc.enabled = false;
            fpc.transform.position += d * (h.distance - 0.85f);
            cc.enabled = true;
            fpc.transform.rotation = Quaternion.Euler(0f, i * 5f, 0f);
            Yaz(fpc, "_cinemachineTargetPitch", 0f);
            L($"duvar {h.collider.name} {h.distance:F1} m -> 0.85 m");
            break;
        }
        Sonra(5, () =>
        {
            vurulduSayisi = 0;
            Istek(false);
        });
        Kosulla(2, () => balta.DarbeAdi == "sekme" || !balta.Savuruyor && kare - adimBas > 40, () =>
        {
            Kontrol(balta.DarbeAdi == "sekme", "duvara carpinca balta sekti");
            Cek("20_duvar_sekme");
        });
        Sonra(20, DegistirmeTesti);
    }

    static void DegistirmeTesti()
    {
        Cagir(gm, "WeaponsChanged", 0);
        Kosulla(5, () => !SilahDegistirme.Suruyor, () =>
        {
            Kontrol(!balta.silahAktif && gm.Weapons[0].GetComponent<SilahTemel>().silahAktif, "baltadan keles'e gecis");
            Kontrol(balta.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "balta gizlendi");
            Cagir(gm, "WeaponsChanged", 4);
        });
        Kosulla(5, () => !SilahDegistirme.Suruyor, () =>
        {
            Kontrol(balta.silahAktif, "keles'ten baltaya donus");
            var yp = gm.GetComponent<YankiProtokolu>();
            var simdi = yp != null ? Al<object>(yp, "simdiki") : null;
            if (simdi != null)
            {
                var atislar = (System.Collections.IList)Alan(simdi.GetType(), "atislar").GetValue(simdi);
                int yakin = 0; float verilen = 0f;
                foreach (var a in atislar) { if ((bool)Alan(a.GetType(), "yakin").GetValue(a)) { yakin++; verilen += (float)Alan(a.GetType(), "verilen").GetValue(a); } }
                Kontrol(yakin >= 3, $"yanki kaydi balta savuruslarini tutuyor ({yakin}, verilen hasar {verilen:F0})");
                Kontrol(verilen > 0f, "yanki kaydinda balta isabeti var");
            }
            else L("yanki kaydi yok (protokol kapali?)");
            Yanki.SablonHazirla(gm);
            var sablon = (GameObject[])typeof(Yanki).GetField("sablonlar", SO).GetValue(null);
            Kontrol(sablon != null && sablon.Length == 5 && sablon[4] != null, "yanki balta sablonu");
        });
    }

    // ---------------- denge ----------------
    // kolay / orta / zor: hafif savurus govdeye (pay 1.0) -> hasar = 34 x zorluk carpani; iri hedefte (dev) x0.6
    static GameObject IriKalip() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari > 0f);

    static void DengeTesti()
    {
        var seviyeler = new[] { (Zorluk.Seviye.Kolay, 1.25f), (Zorluk.Seviye.Orta, 1.0f), (Zorluk.Seviye.Zor, 0.85f) };
        foreach (var (sv, beklenen) in seviyeler)
        {
            var s = sv; var b = beklenen;
            // siradan zombi: govde
            Sonra(10, () =>
            {
                Zorluk.Secili = s;
                Kontrol(Mathf.Approximately(Zorluk.Simdiki.balta, b), $"{s}: Zorluk.balta {Zorluk.Simdiki.balta} (beklenen {b})");
                Temizle(); AcikYoneDon();
                z1 = ZombiKoy("Zombie", 1.6f, 0f);
            });
            Sonra(8, () =>
            {
                Durdur(z1); can1 = z1.heal; BasaBak(z1, 1.0f);
                sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
                Darbe(false, "sagdan");
            });
            Sonra(3, () =>
            {
                float tam = 34f * b;
                Kontrol(vurulduSayisi >= 1 && !sonKafa, $"{s}: hafif savurus govdeye isabet (kafa={sonKafa}, {vurulduSayisi} isabet)");
                Kontrol(Mathf.Abs(sonHasar - tam) < 0.6f, $"{s}: hafif govde hasari {sonHasar:F1} (beklenen {tam:F1}); can {can1:F0} -> {z1.heal:F0}");
            });
            // iri hedef: dev
            Sonra(15, () =>
            {
                Temizle(); AcikYoneDon();
                Vector3 nokta = cam.transform.position + Ileri() * 1.9f; nokta.y = fpc.transform.position.y;
                if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 2f, NavMesh.AllAreas)) nokta = h.position;
                Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
                var dev = Object.Instantiate(IriKalip(), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
                dev.DusmanBelirtec(gm.EnemyAttackPoint[0]);
                z2 = dev;
            });
            Sonra(8, () =>
            {
                Durdur(z2); can1 = z2.heal; BasaBak(z2, 1.0f);
                sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
                L($"{s}: iri hedef {z2.name} can {can1:F0} bombaHasari {z2.bombaHasari}");
                Darbe(false, "sagdan");
            });
            Sonra(3, () =>
            {
                float tam = 34f * b * 0.6f;
                Kontrol(vurulduSayisi >= 1, $"{s}: dev'e isabet ({vurulduSayisi}) kafa={sonKafa}");
                float beklenenSon = sonKafa ? tam * 1.6f : tam;
                Kontrol(Mathf.Abs(sonHasar - beklenenSon) < 0.6f, $"{s}: dev'e hafif hasar {sonHasar:F1} (beklenen {beklenenSon:F1}); can {can1:F0} -> {z2.heal:F0}");
            });
        }
        // agir darbe: orta, siradan zombi govde 110
        Sonra(10, () =>
        {
            Zorluk.Secili = Zorluk.Seviye.Orta;
            Temizle(); AcikYoneDon();
            z1 = ZombiKoy("Zombie", 1.6f, 0f);
        });
        Sonra(8, () =>
        {
            Durdur(z1); can1 = z1.heal; BasaBak(z1, 1.0f);
            sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
            Darbe(true, "ustten");
        });
        Sonra(3, () =>
        {
            float beklenenA = sonKafa ? 220f : 110f;
            Kontrol(vurulduSayisi >= 1 && Mathf.Abs(sonHasar - beklenenA) < 0.6f, $"ORTA: agir darbe hasari {sonHasar:F1} (beklenen {beklenenA:F1}, kafa={sonKafa}); can {can1:F0} -> {z1.heal:F0}");
        });
    }
}
