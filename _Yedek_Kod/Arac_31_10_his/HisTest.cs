using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): silah hissi olcumu. -htOut <klasor> -htSahne <yol>
// her silah: havaya seri (egri) + duran zombiye atis (tepki); sniper: durbun, surtunme, delip gecme; hud ve ayar paneli goruntusu
public static class HisTest
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder egri = new StringBuilder();
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static CinemachineVirtualCamera vcam;
    static GameObject zombiKalip;
    const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIsKaresi;
    static int silah = -1;
    static string etiket = "";

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-htOut") ?? "X:/his";
        sahne = Arg("-htSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // kare sırasıyla iş kuyruğu
    static void Sonra(int bekle, Action a) { sonIsKaresi += bekle; isler.Add((sonIsKaresi, a)); }
    // şu andan itibaren (sıradaki planı kaydırmadan)
    static void Simdi(int bekle, Action a) => isler.Add((kare + bekle, a));

    static float Egim() => (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).GetValue(fpc);
    static void EgimYaz(float e) => typeof(FirstPersonController).GetField("_cinemachineTargetPitch", Ozel).SetValue(fpc, e);

    static void Bak(Vector3 nokta)
    {
        Vector3 goz = cam.transform.position;
        Vector3 d = nokta - goz;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        EgimYaz(pitch);
    }

    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();

    static void Ates(int i)
    {
        var s = Silah(i);
        typeof(SilahTemel).GetField("kalanMermi", Ozel).SetValue(s, 5);
        s.AtesEt();
        typeof(SilahTemel).GetMethod("AtesSonrasi", Ozel).Invoke(s, null);
        typeof(SilahTemel).GetMethod("GeriTep", Ozel).Invoke(s, null);
    }

    static Dusman ZombiKoy(Vector3 nokta)
    {
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(zombiKalip, nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
    }

    static Vector3 Govde(Dusman z) => z.GovdeSiniri.center + Vector3.up * 0.15f;
    static Vector3 Kafa(Dusman z)
    {
        var an = z.GetComponent<Animator>();
        var k = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
        return k != null ? k.position + Vector3.up * 0.06f : z.GovdeSiniri.max - Vector3.up * 0.15f;
    }

    static RenderTexture rt;
    static Texture2D tex;
    static void Cek(string ad, Camera c = null, bool hud = false)
    {
        c = c ?? cam;
        Canvas kanvas = hud && gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas : null;
        RenderMode eskiMod = RenderMode.ScreenSpaceOverlay;
        if (kanvas != null) { eskiMod = kanvas.renderMode; kanvas.renderMode = RenderMode.ScreenSpaceCamera; kanvas.worldCamera = c; kanvas.planeDistance = 0.5f; Canvas.ForceUpdateCanvases(); }
        int eskiMaske = c.cullingMask;
        // dürbünde kamera arayüz katmanını çizmiyor; oyunda arayüz zaten üstten (overlay) çiziliyor
        if (kanvas != null) c.cullingMask |= 1 << 5;
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        c.cullingMask = eskiMaske;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        if (kanvas != null) kanvas.renderMode = eskiMod;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static Camera disKam;
    static void DisaridanCek(string ad, Dusman z, Vector3 yan)
    {
        if (disKam == null)
        {
            disKam = new GameObject("DisKamera").AddComponent<Camera>();
            disKam.enabled = false;
            disKam.fieldOfView = 45f;
            disKam.nearClipPlane = 0.05f;
        }
        Vector3 merkez = z != null ? z.transform.position + Vector3.up * 1.2f : cam.transform.position + cam.transform.forward * 5f;
        disKam.transform.position = merkez + yan * 3.2f + Vector3.up * 0.4f;
        disKam.transform.rotation = Quaternion.LookRotation(merkez - disKam.transform.position);
        Cek(ad, disKam);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 60;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                return;
            }
            if (kare == 40) { Kur(); return; }
            if (kare < 40) return;

            if (silah >= 0)
            {
                var s = gm.Weapons[silah];
                var tepki = KameraTepmesi.Instance;
                Vector3 ofset = tepki != null ? tepki.KonumOfseti : Vector3.zero;
                float fov = vcam != null ? vcam.m_Lens.FieldOfView : 0f;
                float yaklasim = cam.focalLength;
                egri.AppendLine($"{kare}\t{etiket}\t{Egim():F3}\t{(tepki != null ? tepki.Darbe.x : 0f):F3}\t{(tepki != null ? tepki.Darbe.z : 0f):F3}\t{fov:F3}\t{ofset.z:F4}\t{s.transform.localEulerAngles.x:F3}\t{s.transform.localPosition.z:F4}\t{Sniper.ZoomOrani:F3}\t{(NisanYardimi.Instance != null ? NisanYardimi.Instance.Carpan(Vector2.zero) : 1f):F4}\t{Time.timeScale:F3}\t{yaklasim:F2}");
            }

            // vakti gelenler eklenme sırasıyla
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i);
                i--;
                a();
            }
            if (isler.Count == 0) Bitir(0);
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        vcam = Object.FindObjectOfType<CinemachineVirtualCamera>();
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        zombiKalip = gm.Stages.SelectMany(st => st.turler).Select(t => t.prefab).FirstOrDefault(p => p != null && p.name.StartsWith("Warzombie"))
                     ?? gm.Stages[0].turler[0].prefab;
        var gurultu = vcam != null ? vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>() : null;
        L($"kur: zombi {zombiKalip.name}, vcam fov {vcam?.m_Lens.FieldOfView}, gurultu {gurultu?.m_AmplitudeGain}, ses kutuphanesi tik {(SesKutuphanesi.Al()?.vurusTik != null)}");
        for (int w = 0; w < 4; w++)
        {
            var s = Silah(w);
            var t = s.GetType().GetField("tepme")?.GetValue(s) as GeriTepme;
            var v = s.Vurus;
            if (t != null) L($"  {s.name}: dikey {t.dikey} aci {t.aci} merkez {t.merkez} | yeni alanlar: sekme {t.sekme} fov {t.fovVurus} konum {t.konumVurus} sars {t.sarsinti} kVurus {t.kameraVurusSuresi} kDonus {t.kameraToparlanmaSuresi} | vurus {(v != null ? v.savrulma + "/" + v.itme + "/" + v.isaretAgirligi : "yok")}");
        }
        sonIsKaresi = kare;

        int[] seri = { 12, 3, 4, 2 };
        float[] uzak = { 14f, 6f, 11f, 28f };
        for (int w = 0; w < 4; w++)
        {
            int ww = w;
            // 1) havaya seri: tepme eğrisi
            Sonra(5, () =>
            {
                silah = ww;
                typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { ww });
                fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                EgimYaz(-8f);
                etiket = "seri" + ww;
            });
            Sonra(45, () => Cek($"{ww}_{gm.Weapons[ww].name}_00_once"));
            int aralik = Mathf.Max(1, Mathf.RoundToInt(Silah(ww).dısarıdaAtesSıklıgı * 60f));
            for (int i = 0; i < seri[ww]; i++)
            {
                int ii = i;
                Sonra(i == 0 ? 2 : aralik, () => { Ates(ww); L($"{gm.Weapons[ww].name} seri atis {ii + 1} egim {Egim():F2}"); });
                if (i == 0)
                {
                    foreach (int f in new[] { 1, 2, 3, 5, 8, 14 })
                    {
                        int ff = f;
                        Sonra(ff == 1 ? 1 : ff - (ff == 2 ? 1 : ff == 3 ? 2 : ff == 5 ? 3 : ff == 8 ? 5 : 8), () => Cek($"{ww}_{gm.Weapons[ww].name}_ilk_{ff:00}"));
                    }
                    sonIsKaresi -= 14;
                }
            }
            Sonra(90, () => { L($"{gm.Weapons[ww].name} seri sonrasi egim {Egim():F2}"); etiket = "tepki" + ww; });

            // 2) duran zombiye: tepki ve öldürme
            Dusman z = null;
            Sonra(5, () =>
            {
                fpc.transform.rotation = Quaternion.identity;
                EgimYaz(0f);
                // nişan testinde el sallantısı kapalı (isabet kararı net görülsün)
                var g = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
                if (g != null) g.m_AmplitudeGain = 0f;
            });
            Sonra(3, () =>
            {
                Vector3 ileri = fpc.transform.forward;
                z = ZombiKoy(cam.transform.position + ileri * uzak[ww]);
            });
            Sonra(20, () => { Durdur(z); Bak(Govde(z)); L($"zombi {z.name} {Vector3.Distance(cam.transform.position, z.transform.position):F1} m can {z.heal:F0}"); });
            for (int i = 0; i < 8; i++)
            {
                int ii = i;
                // önce nişan al: kamera yeni yöne bir sonraki karede döner
                Sonra(i == 0 ? 3 : Mathf.Max(aralik, 30) - 3, () =>
                {
                    if (z == null || z.OlduMu) return;
                    Durdur(z);
                    Bak(ii == 1 ? Kafa(z) : Govde(z));
                });
                Sonra(3, () =>
                {
                    if (z == null || z.OlduMu) return;
                    Vector3 once = z.transform.position;
                    float can = z.heal;
                    if (ii == 1)
                    {
                        // kafa kararını ayrıntılı kaydet
                        bool bulundu = DusmanYuzeyi.Bul(z.gameObject, cam.transform.position, cam.transform.forward, 0f, 200f, out Vector3 p, out Vector3 nrm, out Transform kemik);
                        var col = z.GetComponent<Collider>();
                        bool capsulKurali = Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit ch, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                                            && ch.collider == col && ch.point.y >= col.bounds.max.y - Silah(ww).kafaBolgesi;
                        L($"   kafa nisani: govde {bulundu}, kemik {(kemik != null ? kemik.name : "-")}, nokta y {p.y:F2}, kemik karari {z.Tepki?.KafaMi(kemik, p)}, eski kapsul kurali {capsulKurali}, kapsul ust {col.bounds.max.y:F2}");
                    }
                    Ates(ww);
                    if (z.OlduMu)
                        foreach (int f in new[] { 3, 8, 16, 30 }) { int ff = f; Simdi(ff, () => { if (z != null) DisaridanCek($"{ww}_{gm.Weapons[ww].name}_olum_{ff:00}", z, fpc.transform.right); }); }
                    else Simdi(3, () => { if (z != null) DisaridanCek($"{ww}_{gm.Weapons[ww].name}_vurus{ii + 1}_03", z, fpc.transform.right); });
                    var vt = z.Tepki;
                    var eg = vt != null ? (Vector3)typeof(VurusTepkisi).GetField("egilmeHiz", Ozel).GetValue(vt) : Vector3.zero;
                    L($"{gm.Weapons[ww].name} zombiye atis {ii + 1} ({(ii == 1 ? "kafa" : "govde")}): can {can:F0} -> {z.heal:F0}, oldu {z.OlduMu}, egilme hizi {eg.magnitude:F0}, timeScale {Time.timeScale:F2}");
                });
                if (i == 0)
                {
                    Sonra(4, () => { if (z != null) DisaridanCek($"{ww}_{gm.Weapons[ww].name}_tepki_04", z, fpc.transform.right); });
                    Sonra(1, () => Cek($"{ww}_{gm.Weapons[ww].name}_isaret", null, true));
                    sonIsKaresi -= 5;
                }
            }
            Sonra(40, () => { if (z != null) L($"zombi son: oldu {z.OlduMu}, konum {z.transform.position:F2}"); });
            Sonra(10, () =>
            {
                if (z != null) Object.Destroy(z.gameObject);
                var g = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
                if (g != null) g.m_AmplitudeGain = 0.5f;
            });
        }

        // 2b) magnum yakın plan: horoz düşüp kuruluyor, tambur dönüyor
        Camera yakin = null;
        Sonra(10, () =>
        {
            silah = 2; etiket = "horoz";
            typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { 2 });
            fpc.transform.rotation = Quaternion.identity;
            EgimYaz(0f);
            yakin = new GameObject("YakinKamera").AddComponent<Camera>();
            yakin.enabled = false;
            yakin.fieldOfView = 30f;
            yakin.nearClipPlane = 0.01f;
        });
        Action yakinKur = () =>
        {
            Transform k = cam.transform;
            Vector3 hedef = k.TransformPoint(new Vector3(0.241f, -0.13f, 0.76f));
            yakin.transform.position = k.TransformPoint(new Vector3(0.52f, 0.0f, 0.62f));
            yakin.transform.rotation = Quaternion.LookRotation(hedef - yakin.transform.position, k.up);
        };
        Sonra(60, () => { yakinKur(); Cek("2_horoz_00_hazir", yakin); });
        Sonra(1, () => Ates(2));
        foreach (int f in new[] { 1, 6, 9, 11, 13, 16, 24 })
        {
            int ff = f;
            Sonra(ff == 1 ? 1 : ff == 6 ? 5 : ff == 9 ? 3 : ff == 11 ? 2 : ff == 13 ? 2 : ff == 16 ? 3 : 8, () => { yakinKur(); Cek($"2_horoz_{ff:00}", yakin); });
        }

        // 3) dürbün: zoom, hassasiyet, sürtünme, sürgü, delip geçme
        var sn = gm.Weapons[3].GetComponent<Sniper>();
        List<Dusman> sira = new List<Dusman>();
        Sonra(10, () =>
        {
            silah = 3; etiket = "durbun";
            typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { 3 });
            fpc.transform.rotation = Quaternion.identity;
            EgimYaz(0f);
        });
        Sonra(30, () =>
        {
            Vector3 ileri = fpc.transform.forward;
            for (int i = 0; i < 3; i++) sira.Add(ZombiKoy(cam.transform.position + ileri * (22f + i * 2.2f)));
        });
        Sonra(20, () => { foreach (var d in sira) Durdur(d); Bak(Govde(sira[0])); });
        Sonra(2, () => { Sniper.TestNisan = true; L("durbun ac"); });
        foreach (int f in new[] { 2, 5, 9, 30 })
        {
            int ff = f;
            Sonra(ff == 2 ? 2 : ff == 5 ? 3 : ff == 9 ? 4 : 21, () =>
            {
                var g = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
                L($"durbun +{ff}: zoom {Sniper.ZoomOrani:F2}, carpan {NisanYardimi.Instance.Carpan(Vector2.zero):F3} (surtunme {NisanYardimi.Instance.Surtunmede:F2}), sallanti {g?.m_AmplitudeGain:F3}, odak {cam.focalLength:F1}");
            });
        }
        Sonra(2, () =>
        {
            foreach (var d in sira) Durdur(d);
            Bak(Govde(sira[0]));
        });
        Sonra(2, () => L($"nisan zombide: carpan {NisanYardimi.Instance.Carpan(Vector2.zero):F3}, surtunme {NisanYardimi.Instance.Surtunmede:F2}"));
        Sonra(1, () => { Bak(Govde(sira[0]) + fpc.transform.right * 1.6f); });
        Sonra(2, () => L($"nisan 1.6 m yanda: carpan {NisanYardimi.Instance.Carpan(Vector2.zero):F3}, surtunme {NisanYardimi.Instance.Surtunmede:F2}"));
        Sonra(1, () => { Bak(Govde(sira[0]) + fpc.transform.right * 0.45f); });
        Sonra(2, () => L($"nisan 0.45 m yanda: carpan {NisanYardimi.Instance.Carpan(Vector2.zero):F3}, surtunme {NisanYardimi.Instance.Surtunmede:F2}"));
        Sonra(1, () => { foreach (var d in sira) Durdur(d); Bak(Govde(sira[0])); });
        Sonra(20, () => Cek("3_durbun_00_once", null, true));
        Sonra(1, () =>
        {
            var canlar = string.Join(", ", sira.Select(d => d.heal.ToString("F0")));
            var hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, 250f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(5);
            L("   isin: " + string.Join(" | ", hits.Select(h => $"{h.collider.name} {h.distance:F1}m")));
            Ates(3);
            L($"durbun atis (3 zombi sirada): canlar {canlar} -> {string.Join(", ", sira.Select(d => d == null ? "yok" : d.heal.ToString("F0") + (d.OlduMu ? " OLDU" : "")))}, timeScale {Time.timeScale:F2}");
        });
        foreach (int f in new[] { 1, 3, 6, 12, 24, 33, 40, 60 })
        {
            int ff = f;
            Sonra(ff == 1 ? 1 : ff == 3 ? 2 : ff == 6 ? 3 : ff == 12 ? 6 : ff == 24 ? 12 : ff == 33 ? 9 : ff == 40 ? 7 : 20, () => Cek($"3_durbun_atis_{ff:00}", null, true));
        }
        Sonra(5, () => { Sniper.TestNisan = false; });
        Sonra(20, () => L($"durbun kapandi: zoom {Sniper.ZoomOrani:F2}, sallanti {vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>()?.m_AmplitudeGain:F3}"));

        // 4) ayarlar paneli
        Sonra(5, () =>
        {
            etiket = "ayar";
            if (gm.SettingsPanel != null) gm.SettingsPanel.SetActive(true);
        });
        Sonra(5, () => { Cek("ayarlar_paneli", null, true); if (gm.SettingsPanel != null) gm.SettingsPanel.SetActive(false); });
        Sonra(5, () => L("bitti"));
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "egri.tsv"), "kare\tetiket\tegim\tdarbeX\tdarbeZ\tfov\tkonumZ\tsilahDonusX\tsilahZ\tzoom\tcarpan\ttimeScale\todak\n" + egri, Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(kod);
    }
}
