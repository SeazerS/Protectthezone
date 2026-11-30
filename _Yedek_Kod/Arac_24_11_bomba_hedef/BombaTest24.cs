using System;
using System.Collections.Generic;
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
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 24.11 aksam bomba 2.0. Karantina; zombiler oyuncunun onune dizilir (kume 5 + halka 2 + uzak 1):
// (1) nisan: pisirme ile fitil halkasi, yorunge sekme uzantisi, patlama halkasi fitil noktasinda; tahmin / gercek dusus ve patlama noktasi
// (2) hasar modeli: kumede olum, halkada yara + yanma, uzaktaki sag (3) hava patlamasi (4) otomatik atis (5) kisa atis (6) sersem boss x1.5
// -b4Out <klasor>
public static class BombaTest24
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static BombaAtici ba;
    static readonly List<Dusman> sabit = new List<Dusman>();
    static Granate izlenen;
    static bool izlenenYerde, izlenenPatladi;
    static Vector3 izlenenDusus, izlenenPatlama, izlenenHiz;
    static float izlenenDogum, izlenenPatlamaZamani, birakmaZamani;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-b4Out") ?? "E:/ptz_out/bomba24";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 60) { adimBas = kare; Kur(); return; }
            if (kare < 60) return;
            foreach (var d in sabit) if (d != null && !d.OlduMu) d.Durdur(true);
            Izle();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 450) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 12000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        BombaAtici.TestBasili = BombaAtici.TestKisa = false;
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    // atılan bombayı izle: doğum, ilk yere değme (drag yerde), patlama
    static void Izle()
    {
        if (izlenen == null)
        {
            var g = Object.FindObjectsOfType<Granate>().FirstOrDefault(x => !x.Patladi);
            if (g == null) return;
            izlenen = g; izlenenYerde = izlenenPatladi = false; izlenenDogum = Time.time;
            var rb = g.GetComponent<Rigidbody>();
            izlenenHiz = rb != null ? rb.velocity : Vector3.zero;
            L($"bomba dogdu: {Time.time - birakmaZamani:F2} sn sonra, hiz {izlenenHiz.magnitude:F1} m/s");
            return;
        }
        if (!izlenenYerde)
        {
            var rb = izlenen.GetComponent<Rigidbody>();
            if (rb != null && rb.drag > 1f) { izlenenYerde = true; izlenenDusus = izlenen.transform.position; L($"bomba yere degdi {Time.time - izlenenDogum:F2} sn, {izlenenDusus:F2}"); }
        }
        if (!izlenenPatladi && izlenen.Patladi)
        {
            izlenenPatladi = true; izlenenPatlama = izlenen.transform.position; izlenenPatlamaZamani = Time.time;
            L($"bomba patladi {Time.time - izlenenDogum:F2} sn sonra (dogum), {Time.time - birakmaZamani:F2} sn (birakma); {izlenenPatlama:F2} havada {izlenen.HavadaPatladi}");
        }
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

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static float Pitch
    {
        get => (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc);
        set => typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, value);
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
    }

    static Vector3 Ileri => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
    static Vector3 Sag => Vector3.Cross(Vector3.up, Ileri);

    static Dusman Dogur(GameObject prefab, Vector3 p)
    {
        int once = Dusman.Hepsi.Count;
        Cagir(gm, "DusmanOlustur", prefab);
        var d = Dusman.Hepsi.Count > once ? Dusman.Hepsi[Dusman.Hepsi.Count - 1] : Object.FindObjectsOfType<Dusman>().OrderBy(x => x.GetInstanceID()).Last();
        Yerlestir(d, p);
        return d;
    }

    static void Yerlestir(Dusman d, Vector3 p)
    {
        var ag = d.GetComponent<NavMeshAgent>();
        if (ag != null && NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) ag.Warp(h.position); else d.transform.position = p;
        sabit.Add(d);
    }

    static TextMeshProUGUI Etiket(string icerik) => Object.FindObjectsOfType<TextMeshProUGUI>().FirstOrDefault(t => t.text != null && t.text.Contains(icerik) && t.gameObject.activeInHierarchy);

    static List<Dusman> kume = new List<Dusman>(), halka = new List<Dusman>();
    static Dusman uzak;
    static Vector3 kumeMerkezi, tahminDusus, tahminPatlama;
    static float kalanBirakmada;

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.identity;
        Pitch = 0f;
        ba = BombaAtici.Instance;
        Kontrol(ba != null, "BombaAtici var");
        var gr = gm.Granate.GetComponent<Granate>();
        L($"bomba: fitil {gr.fitilSuresi} olum {gr.OlumYaricapi:F2} dis {gr.DisYaricap:F2} hasar {gr.hasarIc}/{gr.hasarDis} yanma {gr.yanmaSuresi}; bomba sayisi {Kaynaklar.Al(Kaynaklar.Bomba)}");
        GameObject prefab = gm.Stages[0].turler[0].prefab;
        L("zombi prefab " + prefab.name);

        // ---- 1-2) pişirme ile atış: küme 12 m önde
        Sonra(5, () =>
        {
            Vector3 p0 = fpc.transform.position;
            kumeMerkezi = p0 + Ileri * 12f;
            kume.Clear(); halka.Clear();
            Vector2[] k = { new Vector2(0f, 0f), new Vector2(1.6f, 0.8f), new Vector2(-1.5f, 1.2f), new Vector2(0.6f, -1.6f), new Vector2(-1.2f, -1.3f) };
            foreach (var o in k) kume.Add(Dogur(prefab, kumeMerkezi + Sag * o.x + Ileri * o.y));
            halka.Add(Dogur(prefab, kumeMerkezi + Sag * 4.6f));
            halka.Add(Dogur(prefab, kumeMerkezi - Sag * 4.6f + Ileri * 0.5f));
            uzak = Dogur(prefab, kumeMerkezi + Ileri * 9f);
        });
        Sonra(10, () =>
        {
            L($"kume {string.Join(" ", kume.Select(d => Vector3.Distance(d.transform.position, kumeMerkezi).ToString("F1")))} halka {string.Join(" ", halka.Select(d => Vector3.Distance(d.transform.position, kumeMerkezi).ToString("F1")))} uzak {Vector3.Distance(uzak.transform.position, kumeMerkezi):F1}");
            Bak(kumeMerkezi + Vector3.up * 0.3f);
            Cek("00_once");
            BombaAtici.TestBasili = true;
            ba.TestBaslat();
        });
        Kosulla(2, () => ba.Kurulu, () =>
        {
            Kontrol(ba.Kurulu, $"kurulu (nisan); fitil kalan {ba.FitilKalan:F2} (pim cekilince yanmaya basladi)");
            var halkaUi = GameObject.Find("BombaFitili");
            Kontrol(halkaUi != null && halkaUi.activeInHierarchy, "nisangahin altinda fitil halkasi var");
        });
        // nişanı kümeye oturt: düşüş tahmini kümenin ortasına gelene kadar eğim (fitil yandığı için kısa: 24 kare)
        for (int i = 0; i < 24; i++) Sonra(1, () =>
        {
            float hata_ = Vector3.Dot(ba.TahminiDusus - kumeMerkezi, Ileri);
            if (Mathf.Abs(hata_) > 0.3f) Pitch = Mathf.Clamp(Pitch + Mathf.Sign(hata_) * Mathf.Clamp(Mathf.Abs(hata_) * 0.6f, 0.3f, 1.5f), -45f, 15f);
        });
        Sonra(2, () =>
        {
            float hata_ = Vector3.Distance(Vector3.ProjectOnPlane(ba.TahminiDusus - kumeMerkezi, Vector3.up), Vector3.zero);
            L($"nisan: egim {Pitch:F1}, tahmini dusus kume merkezine {hata_:F2} m");
            // düşer düşmez patlasın: ~1.4 sn kalsın
            ba.TestFitilIleriSar(0.5f);
        });
        Sonra(3, () =>
        {
            var cizgi = ba.GetComponentsInChildren<LineRenderer>(true).First(l => l.name == "BombaYorungesi");
            L($"pisirme: fitil kalan {ba.FitilKalan:F2}; yorunge {cizgi.positionCount} nokta; tahmini patlama {ba.TahminiPatlama:F2} havada {ba.TahminiHavada}; dusus {ba.TahminiDusus:F2}");
            Kontrol(cizgi.enabled && cizgi.positionCount > 20, "yorunge cizgisi cizildi (sekme uzantisiyla)");
            Kontrol(Vector3.Distance(ba.TahminiPatlama, ba.TahminiDusus) < 6f, "patlama halkasi dususun yakininda (pisirildi: yerde / dususe yakin)");
            tahminDusus = ba.TahminiDusus; tahminPatlama = ba.TahminiPatlama;
            Cek("01_nisan_pisirme");
            kalanBirakmada = ba.FitilKalan;
            birakmaZamani = Time.time;
            BombaAtici.TestBasili = false;
        });
        Kosulla(5, () => izlenenPatladi, () =>
        {
            Kontrol(izlenenPatladi, "bomba patladi");
            float sure = izlenenPatlamaZamani - birakmaZamani;
            Kontrol(Mathf.Abs(sure - kalanBirakmada) < 0.25f, $"patlama birakmada kalan fitile uydu (kalan {kalanBirakmada:F2}, gecen {sure:F2})");
            float dP = Vector3.Distance(izlenenPatlama, tahminPatlama), dD = izlenenYerde ? Vector3.Distance(izlenenDusus, tahminDusus) : -1f;
            Kontrol(dP < 2.0f, $"gercek patlama noktasi tahmine {dP:F2} m");
            Kontrol(dD >= 0f && dD < 1.6f, $"ilk dusus tahmine {dD:F2} m");
        });
        Sonra(4, () =>
        {
            Cek("02_patlama");
            int olen = kume.Count(d => d == null || d.OlduMu);
            Kontrol(olen >= 4, $"kumede {olen}/5 oldu (olum yaricapi)");
            foreach (var d in halka)
            {
                if (d == null) { Kontrol(false, "halka zombisi yok oldu"); continue; }
                bool yara = d.OlduMu || d.heal < d.MaxCan - 1f;
                Kontrol(yara, $"halkadaki ({Vector3.Distance(d.transform.position, izlenenPatlama):F1} m) yaralandi: {d.heal:F0}/{d.MaxCan:F0} oldu {d.OlduMu} yaniyor {d.GetComponent<Yanma>() != null}");
            }
            Kontrol(uzak != null && !uzak.OlduMu && uzak.heal >= uzak.MaxCan - 1f, $"uzaktaki ({(uzak != null ? Vector3.Distance(uzak.transform.position, izlenenPatlama) : -1f):F1} m) sag ve tam ({(uzak != null ? uzak.heal : 0f):F0})");
            foreach (var d in kume.Concat(halka).Append(uzak)) if (d != null) Object.Destroy(d.gameObject);
            sabit.Clear(); izlenen = null;
        });

        // ---- 3) hava patlaması: küme 9 m önde, düz nişan, 0.6 sn kalana kadar pişir
        Sonra(20, () =>
        {
            kume.Clear();
            kumeMerkezi = fpc.transform.position + Ileri * 9f;
            Vector2[] k = { new Vector2(0f, 0f), new Vector2(1.3f, 0.6f), new Vector2(-1.2f, 0.9f), new Vector2(0.4f, -1.3f), new Vector2(-0.9f, -1.1f) };
            foreach (var o in k) kume.Add(Dogur(prefab, kumeMerkezi + Sag * o.x + Ileri * o.y));
            fpc.transform.rotation = Quaternion.LookRotation(Ileri);
            Pitch = 0f;
            BombaAtici.TestBasili = true;
            ba.TestBaslat();
        });
        Kosulla(2, () => ba.Kurulu, () => { ba.TestFitilIleriSar(ba.FitilKalan - 0.6f); });
        Sonra(3, () =>
        {
            L($"hava: fitil kalan {ba.FitilKalan:F2}, tahmini patlama {ba.TahminiPatlama:F2} havada {ba.TahminiHavada}, kume {kumeMerkezi:F2}");
            Kontrol(ba.TahminiHavada, "nisan patlamayi havada gosteriyor (kirmizi halka)");
            tahminPatlama = ba.TahminiPatlama;
            Cek("03_hava_nisan");
            birakmaZamani = Time.time;
            BombaAtici.TestBasili = false;
        });
        Kosulla(5, () => izlenenPatladi, () =>
        {
            Kontrol(izlenenPatladi && izlenen != null && izlenen.HavadaPatladi, $"HAVADA patladi (yukseklik {izlenenPatlama.y - kumeMerkezi.y:F2} m)");
            Kontrol(Vector3.Distance(izlenenPatlama, tahminPatlama) < 1.2f, $"hava patlamasi tahmine {Vector3.Distance(izlenenPatlama, tahminPatlama):F2} m (birakma gecikmesi hesapta)");
        });
        Sonra(3, () =>
        {
            Cek("04_hava_patlama");
            int olen = kume.Count(d => d == null || d.OlduMu);
            Kontrol(olen >= 2, $"hava patlamasi kumede {olen}/5 oldurdu (genis alan)");
            var e = Etiket("HAVA PATLAMASI");
            Kontrol(e != null, "HAVA PATLAMASI etiketi");
            foreach (var d in kume) if (d != null) Object.Destroy(d.gameObject);
            sabit.Clear(); izlenen = null;
        });

        // ---- 4) otomatik atış: fitil 0.45 sn kalınca el atar
        Sonra(20, () => { BombaAtici.TestBasili = true; ba.TestBaslat(); });
        Kosulla(2, () => ba.Kurulu, () => { ba.TestFitilIleriSar(ba.FitilKalan - 0.3f); birakmaZamani = Time.time; L($"otomatik: fitil kalan {ba.FitilKalan:F2} (tus hala basili)"); });
        Kosulla(1, () => izlenen != null, () => Kontrol(izlenen != null && Time.time - birakmaZamani < 0.6f, $"fitil bitmeden el kendiliginden atti ({Time.time - birakmaZamani:F2} sn)"));
        Kosulla(1, () => izlenenPatladi, () => { Kontrol(izlenenPatladi, $"patladi ({izlenenPatlamaZamani - izlenenDogum:F2} sn dogumdan sonra)"); BombaAtici.TestBasili = false; izlenen = null; });

        // ---- 5) kısa atış (sağ tık)
        Sonra(20, () => { Pitch = 0f; BombaAtici.TestKisa = true; BombaAtici.TestBasili = true; ba.TestBaslat(); });
        Kosulla(2, () => ba.Kurulu, () => { });
        Sonra(3, () =>
        {
            float uzaklik = Vector3.ProjectOnPlane(ba.TahminiDusus - fpc.transform.position, Vector3.up).magnitude;
            Kontrol(ba.KisaAtis && uzaklik < 10f, $"kisa atis: tahmini dusus {uzaklik:F1} m (normal ~16)");
            Cek("05_kisa_nisan");
            birakmaZamani = Time.time;
            BombaAtici.TestBasili = false;
        });
        Kosulla(1, () => izlenen != null, () => { Kontrol(izlenenHiz.magnitude < 11f, $"kisa atis hizi {izlenenHiz.magnitude:F1} m/s"); BombaAtici.TestKisa = false; });
        Kosulla(1, () => izlenenPatladi, () => { izlenen = null; });

        // ---- 6) sersem boss x1.5
        Sonra(20, () => Cagir(gm, "DusmanOlustur", gm.Stages[gm.Stages.Length - 1].bossPrefab));
        Kosulla(5, () => Object.FindObjectOfType<BossZombi>() != null && Object.FindObjectOfType<BossZombi>().Serbest, () =>
        {
            var bz = Object.FindObjectOfType<BossZombi>();
            var boss = bz.GetComponent<Dusman>();
            Yerlestir(boss, fpc.transform.position + Ileri * 7f);
            boss.Sersemlet(8f, 0.3f);
            L($"boss {boss.name} can {boss.heal:F0} bombaHasari {boss.bombaHasari:F0} sersem {boss.Sersem}");
        });
        Sonra(3, () =>
        {
            var boss = Object.FindObjectOfType<BossZombi>().GetComponent<Dusman>();
            Bak(boss.GovdeSiniri.center);
            float once = boss.heal;
            var go = Object.Instantiate(gm.Granate, boss.GovdeSiniri.ClosestPoint(boss.transform.position + Ileri * -0.5f) + Vector3.up * 0.25f, Quaternion.identity);
            go.GetComponent<Granate>().Firlat(Vector3.zero, Vector3.zero, null, 0.05f);
            bossOnce = once;
        });
        Sonra(4, () =>
        {
            var boss = Object.FindObjectOfType<BossZombi>().GetComponent<Dusman>();
            float h = bossOnce - boss.heal;
            float beklenen = boss.bombaHasari * Patlama.SersemCarpani;
            Kontrol(h > beklenen * 0.85f && h < beklenen * 1.05f, $"sersem bossa bomba {h:F0} hasar (bombaHasari {boss.bombaHasari:F0} x1.5 = {beklenen:F0})");
            Kontrol(Etiket("SERSEM VURUŞU") != null, "SERSEM VURUSU etiketi");
            Cek("06_boss_sersem");
        });
        Kosulla(5, () => !Object.FindObjectOfType<BossZombi>().GetComponent<Dusman>().Sersem, () =>
        {
            var boss = Object.FindObjectOfType<BossZombi>().GetComponent<Dusman>();
            bossOnce = boss.heal;
            var go = Object.Instantiate(gm.Granate, boss.GovdeSiniri.ClosestPoint(boss.transform.position + Ileri * -0.5f) + Vector3.up * 0.25f, Quaternion.identity);
            go.GetComponent<Granate>().Firlat(Vector3.zero, Vector3.zero, null, 0.05f);
        });
        Sonra(4, () =>
        {
            var boss = Object.FindObjectOfType<BossZombi>().GetComponent<Dusman>();
            float h = bossOnce - boss.heal;
            Kontrol(h > boss.bombaHasari * 0.85f && h < boss.bombaHasari * 1.05f, $"sersem degilken bomba {h:F0} hasar (= bombaHasari {boss.bombaHasari:F0})");
        });
    }

    static float bossOnce;
}
