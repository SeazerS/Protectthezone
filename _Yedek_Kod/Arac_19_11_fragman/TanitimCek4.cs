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

// GECICI (sadece kopyada, ses kapali): 19.11 fragmani icin kare kare kayit + olay gunlugu (11.11 TanitimCek'in guncel koda uyarlanmisi)
// -tcOut <klasor> -tcMod karantina5|sehir4|bosskuzey [-tcBoyut 1920x1080]
// cikti: f_00000.jpg.. (30 fps), zaman.txt (oyun zamani), olaylar.txt (kare|tip|detay)
public static class TanitimCek4
{
    static string cikti, mod;
    static int kare, hata, adimBas, vKare;
    static Vector2Int boyut = new Vector2Int(1920, 1080);
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<string> olaylar = new List<string>();
    static readonly List<float> zamanlar = new List<float>();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kayit, oyunKuruldu, girisGoruldu;
    static float[] havuzOnceki;
    static readonly HashSet<Dusman> bilinen = new HashSet<Dusman>();
    static GameObject yemHedef;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} v{vKare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Olay(string tip, string detay = "") { olaylar.Add($"{vKare}|{tip}|{detay}"); }

    public static void Run()
    {
        cikti = Arg("-tcOut") ?? "E:/ptz_out/fragman4";
        mod = Arg("-tcMod") ?? "karantina5";
        string b = Arg("-tcBoyut");
        if (b != null) { var p = b.Split('x'); boyut = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        string sahne = mod == "sehir4" || mod == "bosskuzey" ? "Assets/Scenes/SampleScene.unity" : "Assets/Scenes/KarantinaSokagi.unity";
        if (mod == "bosskuzey") BossGirisi.BatchtaOyna = true;
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GirisArayuzu.testOrani = boyut.x / (float)boyut.y;
        GameManager.YeniOyunHazirla();
        // giris sinematigi yok, dogrudan oynanis
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        SilahTemel.AtesEdildi += s => Olay("ates", s.GetType().Name + "|" + (s.silahSesi != null && s.silahSesi.clip != null ? s.silahSesi.clip.name : "-") + "|" + (s.silahSesi != null ? s.silahSesi.volume.ToString("F2") : "0"));
        SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => Olay("vurus", s.GetType().Name + "|" + (kafa ? "kafa" : "govde") + "|" + (oldu ? "oldu" : "") + "|" + mes.ToString("F1"));
        BombaAtici.Atildi += (k, h) => { Olay("bomba_atildi"); bombaAt = Time.time; };
        // boss sinematiginin sesleri (ad, siddet) kurguda gercek sesle calinir
        BossGirisi.SesOlayi += (ad, g) => Olay("bossses", ad + "|" + g.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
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
            if (kare == 3) { Kamera(); kayit = true; }
            if (kare < 3) return;
            if (kare > 9000) { L("zaman asimi"); Bitir(2); return; }

            OyunAkisi();

            if (isler.Count > 0)
            {
                var adim = isler[0];
                bool zamani = kare - adimBas >= adim.bekle;
                if (zamani && (adim.kosul == null || adim.kosul() || kare - adimBas > adim.bekle + 300))
                {
                    isler.RemoveAt(0);
                    adimBas = kare;
                    adimda = true; eklemeYeri = 0;
                    adim.is_();
                    adimda = false;
                }
            }
            else if (oyunKuruldu) { Bitir(hata == 0 ? 0 : 1); return; }

            if (oyunKuruldu) { BakisGuncelle(); Animatorler(); EvreIzle(); }
            HavuzIzle();
            if (kayit) KareCek();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        File.WriteAllLines(Path.Combine(cikti, "zaman.txt"), zamanlar.Select(x => x.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)));
        File.WriteAllLines(Path.Combine(cikti, "olaylar.txt"), olaylar);
        L($"BITTI kod={kod} hata={hata} kare={vKare}");
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

    // ------------------------------------------------------------ yansima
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

    // ------------------------------------------------------------ kamera / kare
    static void Kamera()
    {
        rt = new RenderTexture(boyut.x, boyut.y, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(boyut.x, boyut.y, TextureFormat.RGB24, false);
        cam = Camera.main;
        cam.targetTexture = rt;
    }

    static void KanvasCevir()
    {
        Camera c = Camera.main != null ? Camera.main : cam;
        if (c != cam) { cam.targetTexture = null; cam = c; cam.targetTexture = rt; L("kamera degisti: " + cam.name); }
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
    }

    static void KareCek()
    {
        KanvasCevir();
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{vKare:00000}.jpg"), tex.EncodeToJPG(92));
        zamanlar.Add(Time.time);
        vKare++;
    }

    // ses havuzu: klip atanan kaynak = calan ses (ses kapaliyken isPlaying hep false)
    static void HavuzIzle()
    {
        var kaynaklar = (AudioSource[])typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null);
        var bitisler = (float[])typeof(SesCalar).GetField("bitisler", SO).GetValue(null);
        if (kaynaklar == null || bitisler == null) return;
        if (havuzOnceki == null || havuzOnceki.Length != bitisler.Length) havuzOnceki = new float[bitisler.Length];
        for (int j = 0; j < bitisler.Length; j++)
        {
            if (bitisler[j] == havuzOnceki[j]) continue;
            havuzOnceki[j] = bitisler[j];
            var k = kaynaklar[j];
            if (k == null || k.clip == null) continue;
            float mesafe = cam != null && k.spatialBlend > 0.5f ? Vector3.Distance(cam.transform.position, k.transform.position) : 0f;
            Olay("havuz", $"{k.clip.name}|{k.volume:F2}|{k.pitch:F2}|{k.spatialBlend:F1}|{mesafe:F1}|{k.minDistance:F0}|{k.maxDistance:F0}|{k.time:F2}");
        }
    }

    static void Animatorler()
    {
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || bilinen.Contains(d)) continue;
            bilinen.Add(d);
            foreach (var an in d.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Dusman dd = d;
            d.Oldu += () => Olay("oldu", dd.name.Replace("(Clone)", "") + "|" + (cam != null ? Vector3.Distance(cam.transform.position, dd.transform.position).ToString("F1") : "0"));
        }
    }

    // boss evreleri gunluge
    static int sonEvre = -1;
    static Dusman izlenenBoss;
    static void EvreIzle()
    {
        if (izlenenBoss == null) return;
        var bz = izlenenBoss.GetComponent<BossZombi>();
        if (bz == null) return;
        if (bz.Evre != sonEvre) { sonEvre = bz.Evre; Olay("evre", sonEvre.ToString()); L("boss evre " + sonEvre); }
    }

    // ------------------------------------------------------------ oyun akisi
    static void OyunAkisi()
    {
        if (GirisSahnesi.Oynuyor) { if (!girisGoruldu) { girisGoruldu = true; L("giris basladi?"); } return; }
        if (oyunKuruldu) return;
        if (kare < 30) return;
        oyunKuruldu = true;
        L("oynanis kuruluyor");
        OyunKur();
    }

    static void OyunKur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = Object.FindObjectOfType<StarterAssetsInputs>();
        cam = gm.benimCam != null ? gm.benimCam : Camera.main;
        cam.targetTexture = rt;
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yemHedef = new GameObject("TanitimYem");
        // dalga akisi durur: zombileri biz koyariz
        gm.StopAllCoroutines();
        Temizle();
        Kaynaklar.Ayarla(Kaynaklar.Bomba, 4);
        if (gm.GranadeCounter != null) gm.GranadeCounter.text = "4";
        Kaynaklar.Ayarla(Kaynaklar.Saglik, 3);
        if (gm.HealthCounter != null) gm.HealthCounter.text = "3";
        Yaz(gm, "remainingEnemy", 34);
        gm.EnemyCounter.text = "34";
        foreach (var sn in Object.FindObjectsOfType<Sniper>(true)) { var f = Alan(typeof(Sniper), "kameraMaskesi"); if (f != null) f.SetValue(sn, (int)f.GetValue(sn) | (1 << 5)); }
        hedefYaw = fpc.transform.eulerAngles.y; hedefPitch = 0f;
        if (mod == "sehir4") Sehir4Plani(); else if (mod == "bosskuzey") BossKuzeyPlani(); else Karantina5Plani();
    }

    // ------------------------------------------------------------ bakis (yumusak)
    static float hedefYaw, hedefPitch;
    static Transform bakHedef;
    static float bakYukseklik;
    static float donusHizi = 220f;
    static float pitchEnAz = -89f, pitchEnCok = 89f;

    static void Bak(float yaw, float pitch) { bakHedef = null; hedefYaw = yaw; hedefPitch = pitch; }
    static void BakNesne(Transform t, float yukseklik) { bakHedef = t; bakYukseklik = yukseklik; }
    static void BakSabitle() { bakHedef = null; }

    static void BakisGuncelle()
    {
        if (fpc == null) return;
        float dt = 1f / 30f;
        float yaw = fpc.transform.eulerAngles.y;
        float pitch = Al<float>(fpc, "_cinemachineTargetPitch");
        float iy = hedefYaw, ip = hedefPitch;
        if (bakHedef != null)
        {
            var dz = bakHedef.GetComponentInParent<Dusman>();
            if (dz != null && dz.OlduMu) bakHedef = null;
        }
        if (bakHedef != null)
        {
            Vector3 p = bakHedef.position + Vector3.up * bakYukseklik;
            Vector3 d = p - cam.transform.position;
            iy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            ip = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            hedefYaw = iy; hedefPitch = ip;
        }
        ip = Mathf.Clamp(ip, pitchEnAz, pitchEnCok);
        hedefPitch = Mathf.Clamp(hedefPitch, pitchEnAz, pitchEnCok);
        float fy = Mathf.DeltaAngle(yaw, iy), fp = Mathf.DeltaAngle(pitch, ip);
        float k = 1f - Mathf.Exp(-7f * dt);
        float sinir = donusHizi * dt;
        yaw += Mathf.Clamp(fy * k, -sinir, sinir);
        pitch += Mathf.Clamp(fp * k, -sinir, sinir);
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", pitch);
        Yaz(fpc, "_rotationVelocity", 0f);
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
    static Vector3 IleriYaw(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

    static float AcikYaw(float enAz)
    {
        float enIyi = -1f; float yaw = fpc.transform.eulerAngles.y;
        for (int i = 0; i < 36; i++)
        {
            float a = i * 10f;
            Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            float m = Physics.Raycast(cam.transform.position, d, out RaycastHit h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 60f;
            if (m > enIyi) { enIyi = m; yaw = a; }
        }
        L($"acik yon {yaw} ({enIyi:F0} m)");
        return yaw;
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // ------------------------------------------------------------ zombiler
    static IEnumerable<GameObject> Prefablar() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null).Distinct();
    static GameObject Prefab(string onek) => Prefablar().FirstOrDefault(p => p.name.StartsWith(onek, StringComparison.OrdinalIgnoreCase));
    static GameObject Kalip() => Prefablar().Where(p => p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f).OrderBy(p => Mathf.Abs(p.GetComponent<Dusman>().heal - 100f)).First();
    static GameObject Polis() => Prefab("copzombie") ?? Kalip();
    static GameObject Kadin() => Prefab("Zombiegirl") ?? Kalip();
    static GameObject Asker() => Prefab("Warzombie") ?? Kalip();
    static GameObject Izci() => Prefab("Girlscout") ?? Kalip();
    static GameObject Parazit() => Prefab("Parasite") ?? Kalip();
    static GameObject Dev() => Prefablar().FirstOrDefault(p => p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari > 0f);
    static GameObject Boss() => gm.Stages.Select(s => s.bossPrefab).FirstOrDefault(p => p != null);
    static GameObject Karisik(int i) { switch (i % 4) { case 0: return Polis(); case 1: return Kadin(); case 2: return Izci(); default: return Asker(); } }

    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject); }

    static Dusman ZombiKoy(float mesafe, float yan, GameObject kalip = null, float yaw = float.NaN, float can = -1f, GameObject hedef = null)
    {
        Vector3 ileri = float.IsNaN(yaw) ? Ileri() : IleriYaw(yaw);
        Vector3 nokta = cam.transform.position + ileri * mesafe + Vector3.Cross(Vector3.up, ileri) * yan;
        nokta.y = fpc.transform.position.y;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 3f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(kalip ?? Kalip(), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        yemHedef.transform.position = fpc.transform.position + ileri * 1.2f;
        z.DusmanBelirtec(hedef ?? yemHedef);
        if (can > 0f) z.heal = can;
        return z;
    }

    static void Durdur(params Dusman[] zs)
    {
        foreach (var z in zs)
        {
            var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
            if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        }
    }

    static float Uzak(Dusman z) => z == null ? 999f : Vector3.Distance(z.transform.position, fpc.transform.position);

    // ------------------------------------------------------------ silahlar
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static void SilahSec(int i) { Cagir(gm, "WeaponsChanged", i); Olay("silah", i.ToString()); }

    static void SarjorDoldur(int i)
    {
        var s = Silah(i);
        int sarjor = Al<int>(s, "sarjorMermi");
        Yaz(s, "kalanMermi", sarjor);
        Yaz(s, "toplamMermi", 120);
        if (s.KalanMermi != null) Cagir(s, "YaziGuncelle");
    }

    static void Ates(int i)
    {
        var s = Silah(i);
        if (!s.atesEdebilirMi || !s.silahAktif) { L("ates edemedi " + i + " atesEdebilirMi=" + s.atesEdebilirMi); return; }
        if (Al<int>(s, "kalanMermi") <= 0) SarjorDoldur(i);
        s.AtesEt();
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
    }

    static void AtesSerisi(int silah, int baslangicBekle, int adet, Func<Dusman> hedef, float yukseklik = 1.3f)
    {
        for (int i = 0; i < adet; i++)
        {
            int bekle = i == 0 ? baslangicBekle : 4;
            Sonra(bekle, () =>
            {
                var h = hedef();
                if (h != null && !h.OlduMu) BakNesne(h.transform, yukseklik);
                Ates(silah);
            });
        }
    }

    static void Istek(bool agir)
    {
        var balta = gm.Balta;
        var tur = typeof(Balta).GetNestedType("Istek", BindingFlags.NonPublic);
        Yaz(balta, "istek", Enum.Parse(tur, agir ? "Agir" : "Hafif"));
        Yaz(balta, "istekZamani", Time.time);
        Olay("balta_istek", agir ? "agir" : "hafif");
    }

    static void Yuru(bool kos, float x = 0f, float y = 1f) { if (girdi != null) { girdi.move = new Vector2(x, y); girdi.sprint = kos; } }
    static void Dur() { if (girdi != null) { girdi.move = Vector2.zero; girdi.sprint = false; } }

    static float bombaAt = -1f;
    static void Yavas(float s) { Time.timeScale = s; Olay("yavas", s.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)); }
    static void Hud(bool goster)
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas) continue;
            var g = cv.GetComponent<CanvasGroup>();
            if (g == null) g = cv.gameObject.AddComponent<CanvasGroup>();
            g.alpha = goster ? 1f : 0f;
        }
        Olay("hud", goster ? "ac" : "kapa");
    }
    static void Fener(bool ac) { var f = Object.FindObjectOfType<ElFeneri>(); if (f != null && f.Acik != ac) { Cagir(f, "Ac", ac); Olay("fener", ac ? "ac" : "kapa"); } }
    static void Simsek(float guc) { if (YagmurluHava.Aktif != null) { YagmurluHava.Aktif.Cak(guc, true); Olay("simsek", guc.ToString("F1")); } }
    static void Seg(string ad) { Olay("seg", ad); L("seg " + ad); }

    static Dusman z1, z2, z3, z4;
    static Vector3 baslangic;
    static float anaYaw;
    static Yanki yanki;

    // ============================================================ KARANTINA (bolum 1): silahlar, jenerator, onarim, yanki, kosu
    static void Karantina5Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 0f);
        Hud(false);
        pitchEnAz = -6f; pitchEnCok = 10f;
        // G1 keles: suru + kosucu
        Sonra(10, () =>
        {
            Seg("keles");
            SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(12f, -1.5f, Polis(), anaYaw);
            z2 = ZombiKoy(15f, 1.6f, Kadin(), anaYaw);
            z3 = ZombiKoy(18f, 0.3f, Parazit(), anaYaw);
            z4 = ZombiKoy(21f, -2.4f, Asker(), anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakNesne(z1.transform, 1.45f));
        AtesSerisi(0, 20, 6, () => z1, 1.45f);
        Sonra(8, () => BakNesne(z2.transform, 1.45f));
        AtesSerisi(0, 10, 5, () => z2, 1.45f);
        Sonra(8, () => BakNesne(z3.transform, 1.4f));
        AtesSerisi(0, 10, 7, () => z3 != null && !z3.OlduMu ? z3 : z4, 1.4f);
        // G2 pompali cift namlu: kafaya, patlama aninda agir cekim
        Sonra(20, () => { Seg("pompali"); Temizle(); Bak(anaYaw, 0f); SilahSec(1); SarjorDoldur(1); });
        Sonra(15, () => { z1 = ZombiKoy(6.5f, -0.3f, Polis(), anaYaw); z2 = ZombiKoy(8f, 1.1f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakNesne(z1.transform, 1.5f));
        Kosulla(5, () => z1 == null || Uzak(z1) < 4.6f, () => { BakSabitle(); Yaz(Silah(1), "ciftIstek", true); Ates(1); Olay("cift", ""); Yavas(0.2f); });
        Sonra(80, () => Yavas(1f));
        // G3 magnum: uc hizli atis
        Sonra(20, () => { Seg("magnum"); Temizle(); Bak(anaYaw, 0f); SilahSec(2); SarjorDoldur(2); });
        Sonra(15, () => { z1 = ZombiKoy(7f, -1.6f, Izci(), anaYaw); z2 = ZombiKoy(9f, 1.0f, Polis(), anaYaw); z3 = ZombiKoy(11f, -0.3f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Magnum.TestNisan = true; BakNesne(z1.transform, 1.5f); });
        Sonra(20, () => { BakSabitle(); Ates(2); });
        Sonra(5, () => BakNesne(z2.transform, 1.5f));
        Sonra(10, () => { BakSabitle(); Ates(2); });
        Sonra(5, () => BakNesne(z3.transform, 1.5f));
        Sonra(10, () => { BakSabitle(); Ates(2); });
        Sonra(15, () => Magnum.TestNisan = false);
        // G3b sniper: durbun (HUD acik: durbun kaplamasi), uzak kafa
        Sonra(15, () => { Seg("sniper"); Temizle(); Bak(anaYaw, 0f); SilahSec(3); SarjorDoldur(3); Hud(true); });
        Sonra(15, () => { z1 = ZombiKoy(26f, 0.4f, Asker(), anaYaw); z2 = ZombiKoy(32f, -1.6f, Polis(), anaYaw); BakNesne(z1.transform, 1.6f); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakNesne(z1.transform, 1.62f); });
        Sonra(34, () => { BakSabitle(); Ates(3); });
        Sonra(10, () => BakNesne(z2.transform, 1.62f));
        Sonra(34, () => { BakSabitle(); Ates(3); });
        Sonra(25, () => { Sniper.TestNisan = false; Hud(false); });
        // G4 balta: hafif + agir (18.11 pozu), agir savurus boyunca agir cekim
        Sonra(15, () => { Seg("balta"); Temizle(); Bak(anaYaw, 0f); SilahSec(4); });
        Sonra(15, () => { z1 = ZombiKoy(4.5f, 0.15f, Polis(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta.silahAktif, () => BakNesne(z1.transform, 1.5f));
        Kosulla(5, () => z1 == null || Uzak(z1) < 2.3f, () => { BakSabitle(); Durdur(z1); Istek(true); });
        Kosulla(1, () => gm.Balta.Savuruyor, () => Yavas(0.25f));
        Kosulla(5, () => !gm.Balta.Savuruyor, () => Yavas(1f));
        Sonra(10, () => { z2 = ZombiKoy(3.6f, -0.3f, Kadin(), anaYaw); BakNesne(z2.transform, 1.4f); });
        Kosulla(5, () => z2 == null || Uzak(z2) < 2.2f, () => { BakSabitle(); Durdur(z2); Istek(false); });
        Kosulla(5, () => !gm.Balta.Savuruyor, () => Istek(false));
        Kosulla(5, () => !gm.Balta.Savuruyor, () => { });
        // G5 bomba: fitilin sonunda agir cekim
        Sonra(15, () => { Seg("bomba"); Temizle(); SilahSec(0); SarjorDoldur(0); Bak(anaYaw, 0f); });
        Sonra(20, () =>
        {
            z1 = ZombiKoy(10.5f, -1f, Polis(), anaYaw);
            z2 = ZombiKoy(11.5f, 0.9f, Kadin(), anaYaw);
            z3 = ZombiKoy(13f, -0.3f, Parazit(), anaYaw);
            z4 = ZombiKoy(12f, 2.1f, Izci(), anaYaw);
            Bak(anaYaw, -8f);
        });
        Kosulla(15, () => !SilahDegistirme.Suruyor, () => { bombaAt = -1f; Cagir(BombaAtici.Instance, "Baslat"); Olay("bomba_baslat"); });
        Kosulla(5, () => bombaAt > 0f && Time.time >= bombaAt + 2.8f, () => Yavas(0.25f));
        Sonra(105, () => Yavas(1f));
        Sonra(20, () => { });
        // G6 jeneratore saldiri (HUD acik: saldiri seridi, bolge isareti) + onarim (E)
        Sonra(5, () =>
        {
            Seg("jenerator");
            Temizle();
            Hud(true);
            var ap = gm.EnemyAttackPoint[0];
            for (int i = 0; i < 3; i++) ZombiKoy(9f + i * 2.5f, -2f + i * 2f, i == 1 ? Parazit() : Polis(), anaYaw, -1f, ap);
            BakNesne(ap.transform, 0.9f);
        });
        Sonra(150, () =>
        {
            Seg("onarim");
            Temizle();
            // jenerator hasarli: yanina git, E ile onar
            var sn = SavunmaNoktasi.Hepsi.FirstOrDefault(s => s != null);
            if (sn != null)
            {
                gm.AttackHealtBar(0.32f, sn);
                Vector3 p = sn.GovdeSiniri.center;
                Vector3 yon = (fpc.transform.position - p); yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : -IleriYaw(anaYaw);
                Vector3 hedef = p + yon * 2.0f;
                if (NavMesh.SamplePosition(hedef, out NavMeshHit h, 2f, NavMesh.AllAreas)) hedef = h.position;
                Isinla(hedef);
                pitchEnAz = -30f;
                BakNesne(sn.transform, 0.9f);
            }
        });
        Sonra(25, () =>
        {
            var jo = JeneratorOnarim.Instance;
            var sn = SavunmaNoktasi.Hepsi.FirstOrDefault(s => s != null && s.Hasar > 0.01f);
            if (jo != null && sn != null) { Cagir(jo, "Baslat", sn); Yaz(jo, "testBasili", true); Olay("onarim_basla"); L("onarim basladi"); }
        });
        Sonra(90, () => { var jo = JeneratorOnarim.Instance; if (jo != null) Yaz(jo, "testBasili", false); pitchEnAz = -6f; });
        Sonra(30, () => { Isinla(baslangic); Bak(anaYaw, 0f); Hud(false); });
        // G8 yanki: hologram dogusu agir cekim, sonra birlikte savas
        Sonra(20, () =>
        {
            Seg("yanki");
            Temizle();
            SilahSec(0); SarjorDoldur(0);
            Bak(anaYaw, 2f);
            Vector3 ileri = IleriYaw(anaYaw), sag = Vector3.Cross(Vector3.up, ileri);
            z1 = ZombiKoy(16f, -1.5f, Polis(), anaYaw, 160f);
            z2 = ZombiKoy(19f, 1.5f, Parazit(), anaYaw, 220f);
            z3 = ZombiKoy(22f, 0f, Kadin(), anaYaw, 160f);
            var k = new YankiProtokolu.Kayit { dalga = 0 };
            Vector3 p0 = fpc.transform.position + ileri * 4.0f + sag * -1.7f;
            if (NavMesh.SamplePosition(p0, out NavMeshHit h0, 3f, NavMesh.AllAreas)) p0 = h0.position;
            Vector3 p1 = p0 + ileri * 4.5f;
            if (NavMesh.SamplePosition(p1, out NavMeshHit h1, 3f, NavMesh.AllAreas)) p1 = h1.position;
            for (float t = 0f; t <= 14f; t += 1f / 15f)
            {
                float u = Mathf.Clamp01((t - 1.2f) / 4f);
                k.kareler.Add(new YankiProtokolu.Kare { t = t, konum = Vector3.Lerp(p0, p1, u * u * (3f - 2f * u)), yaw = anaYaw, pitch = 0f, silah = 0 });
            }
            float[] atis = { 5.6f, 5.9f, 6.2f, 6.8f, 7.1f, 7.4f, 7.7f, 8.6f, 8.9f, 9.2f, 9.8f, 10.1f, 10.4f, 11.0f, 11.3f };
            foreach (var t in atis) k.atislar.Add(new YankiProtokolu.Atis { t = t, yon = ileri, hasar = 40f, menzil = 40f, verilen = 40f, sacma = 1, silah = 0 });
            yanki = Yanki.Olustur(k, gm);
            BakNesne(yanki.transform, 1.0f);
            Yavas(0.35f);
        });
        Sonra(70, () => Yavas(1f));
        Sonra(40, () => { if (yanki != null) BakNesne(yanki.transform, 1.3f); });
        Sonra(50, () => BakNesne(z1.transform, 1.3f));
        AtesSerisi(0, 15, 5, () => z1);
        Sonra(10, () => { if (yanki != null) BakNesne(yanki.transform, 1.3f); });
        Sonra(60, () => { });
        // G9 kosu (shift): suruye dogru
        Sonra(5, () =>
        {
            Seg("kosu");
            Temizle();
            if (yanki != null) Object.Destroy(yanki.gameObject);
            for (int i = 0; i < 6; i++) ZombiKoy(16f + i * 2.4f, -3f + i * 1.2f, i % 3 == 2 ? Parazit() : Karisik(i), anaYaw);
            Bak(anaYaw + 6f, 0f);
            Yuru(true);
        });
        Sonra(45, () => Bak(anaYaw - 8f, -1f));
        Sonra(35, () => { Dur(); Bak(anaYaw, 0f); });
        AtesSerisi(0, 12, 6, () => Dusman.Hepsi.Where(d => d != null && !d.OlduMu).OrderBy(Uzak).FirstOrDefault());
        Sonra(20, () => { Seg("son"); L("karantina5 bitti"); });
    }

    // ============================================================ SEHIR (bolum 2): yagmur, karartma, golge, polis yelegi, bombaci, dev + simsek, kosu
    static void Sehir4Plani()
    {
        baslangic = fpc.transform.position;
        // kuzeye bak: jeneratorler onde, ic meydan arkasinda
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(false);
        pitchEnAz = -8f; pitchEnCok = 10f;
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        // S0 sokak: yurume, siren, yagmur
        Sonra(10, () => { Seg("sokak"); SilahSec(0); SarjorDoldur(0); Yuru(false); Bak(anaYaw - 10f, 2f); });
        Sonra(45, () => Bak(anaYaw + 8f, 0f));
        Sonra(45, () => { Dur(); Bak(anaYaw, 0f); });
        // S1 karartma: sebeke coker, lambalar birer birer soner (HUD acik: SEBEKE COKTU)
        Sonra(10, () =>
        {
            Seg("karartma");
            Hud(true);
            for (int i = 0; i < 5; i++) ZombiKoy(22f + i * 4f, -4f + i * 2f, Karisik(i), anaYaw);
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            if (gm.Hud != null) gm.Hud.Duyur("UYARI", "ŞEBEKE ÇÖKTÜ", "Lambalar jeneratöre bağlı · karanlıkta fenerle ara", "", 3.2f, true);
            Bak(anaYaw - 14f, 3f);
        });
        Sonra(60, () => Bak(anaYaw + 12f, 1f));
        Sonra(70, () => { Hud(false); Bak(anaYaw, 0f); });
        // S2 golge: karanlikta kadin zombi, fener acilinca belirir
        Sonra(10, () =>
        {
            Seg("golge");
            Temizle();
            z1 = ZombiKoy(9f, 0.4f, Kadin(), anaYaw);
            z2 = ZombiKoy(13f, -2.2f, Kadin(), anaYaw);
            Bak(anaYaw + 20f, 0f);
        });
        Sonra(30, () => { Fener(true); });
        Sonra(10, () => BakNesne(z1.transform, 1.35f));
        AtesSerisi(0, 35, 7, () => z1 != null && !z1.OlduMu ? z1 : z2, 1.35f);
        Sonra(10, () => BakNesne(z2.transform, 1.35f));
        AtesSerisi(0, 8, 6, () => z2, 1.35f);
        // S3 polis yelegi: govdeye kivilcim, sonra kafa
        Sonra(10, () =>
        {
            Seg("polis");
            Temizle();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            z1 = ZombiKoy(8f, 0.3f, Polis(), anaYaw);
            z2 = ZombiKoy(11f, -1.8f, Polis(), anaYaw);
            BakNesne(z1.transform, 1.15f);
        });
        Sonra(45, () => Fener(false));
        AtesSerisi(0, 10, 5, () => z1, 1.15f);
        Sonra(4, () => BakNesne(z1.transform, 1.62f));
        AtesSerisi(0, 8, 4, () => z1 != null && !z1.OlduMu ? z1 : z2, 1.62f);
        AtesSerisi(0, 6, 5, () => z2, 1.15f);
        // S4 bombaci asker: pimi diisle ceker, jeneratore kosar, dibine birakir, patlama agir cekim
        Sonra(10, () =>
        {
            Seg("bombaci");
            Temizle();
            Bak(anaYaw, 0f);
            z1 = ZombiKoy(13f, 0.6f, Asker(), anaYaw, -1f, gm.EnemyAttackPoint[0]);
            z2 = ZombiKoy(17f, -3f, Polis(), anaYaw);
            z3 = ZombiKoy(19f, 3f, Kadin(), anaYaw);
            BakNesne(z1.transform, 1.3f);
        });
        Sonra(3, () => { if (z1 != null) z1.EnemyHeal(z1.MaxCan * 0.5f); Olay("pim_istek"); });
        AtesSerisi(0, 20, 3, () => z1, 1.3f);
        Kosulla(5, () => z1 == null || z1.OlduMu || z1.VuruyorMu || Vector3.Distance(z1.transform.position, gm.EnemyAttackPoint[0].transform.position) < 2.6f, () => { Olay("bombaci_vardi"); Yavas(0.35f); });
        Sonra(75, () => { Yavas(1f); Bak(anaYaw, 0f); });
        // S5 dev + simsek
        Sonra(15, () =>
        {
            Seg("dev");
            Temizle();
            var dev = Dev();
            z1 = ZombiKoy(14f, 0.3f, dev, anaYaw);
            z2 = ZombiKoy(11f, -3f, Polis(), anaYaw);
            z3 = ZombiKoy(12f, 2.8f, Asker(), anaYaw);
            BakNesne(z1.transform, 2.2f);
            Simsek(1f);
        });
        Sonra(20, () => Simsek(0.7f));
        AtesSerisi(0, 10, 8, () => z1, 2.0f);
        Sonra(8, () => { Olay("bomba_baslat"); Cagir(BombaAtici.Instance, "Baslat"); });
        Sonra(60, () => Simsek(1f));
        Sonra(40, () => { });
        // S6 kosu (shift): yagmurda suruye dogru
        Sonra(5, () =>
        {
            Seg("kosu");
            Temizle();
            Bak(anaYaw + 5f, 0f);
            for (int i = 0; i < 7; i++) ZombiKoy(18f + i * 2.2f, -3.5f + i * 1.2f, i % 3 == 1 ? Parazit() : Karisik(i), anaYaw);
            Yuru(true);
        });
        Sonra(40, () => Bak(anaYaw - 7f, -1f));
        Sonra(35, () => { Dur(); Bak(anaYaw, 0f); });
        AtesSerisi(0, 10, 6, () => Dusman.Hepsi.Where(d => d != null && !d.OlduMu).OrderBy(Uzak).FirstOrDefault());
        Sonra(20, () => { Seg("son"); L("sehir4 bitti"); });
    }

    // ============================================================ BOSS kuzeyden: oyunun kendi giris sinematigi, sonra isaret, sonra HUD'lu dovus (evreler)
    static void BossKuzeyPlani()
    {
        baslangic = fpc.transform.position;
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -8f; pitchEnCok = 14f;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        Sonra(10, () =>
        {
            Seg("hazirlik");
            SilahSec(0); SarjorDoldur(0);
            for (int i = 0; i < 6; i++) ZombiKoy(24f + i * 5f, -5f + i * 2f, Karisik(i), anaYaw);
            Bak(anaYaw + 6f, 2f);
        });
        Sonra(40, () =>
        {
            Seg("boss_dogdu");
            Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab);
            izlenenBoss = Dusman.Hepsi.FirstOrDefault(d => d != null && d.GetComponent<BossZombi>() != null);
            L("boss " + (izlenenBoss != null ? izlenenBoss.transform.position.ToString("F1") : "YOK"));
            Bak(anaYaw, 2f);
        });
        Kosulla(5, () => BossGirisi.Oynuyor, () => { Seg("basla"); L("sinematik: " + (BossGirisi.Aktif != null ? BossGirisi.Aktif.Rapor : "-")); });
        Kosulla(5, () => !BossGirisi.Oynuyor, () =>
        {
            Seg("devir");
            if (izlenenBoss != null) BakNesne(izlenenBoss.transform, 2.6f);
        });
        Sonra(75, () => { Seg("isaret_son"); });
        // dovus: bossu yakina koy (sinematiksiz), bar + evreler
        Sonra(5, () =>
        {
            Seg("dovus");
            BossGirisi.BatchtaOyna = false;
            Temizle();
            Bak(anaYaw, 0f);
            SarjorDoldur(0);
            z1 = ZombiKoy(13f, 0f, Boss(), anaYaw, 2000f);
            izlenenBoss = z1; sonEvre = -1;
            var dev = Dev();
            if (dev != null) z2 = ZombiKoy(19f, -4f, dev, anaYaw);
            z3 = ZombiKoy(17f, 3.5f, Polis(), anaYaw);
            BakNesne(z1.transform, 2.4f);
        });
        Sonra(95, () => { });
        AtesSerisi(0, 5, 10, () => z1, 2.3f);
        Sonra(6, () => { Olay("bomba_baslat"); Cagir(BombaAtici.Instance, "Baslat"); });
        Sonra(90, () => { });
        AtesSerisi(0, 5, 16, () => z1, 2.3f);
        Kosulla(5, () => izlenenBoss == null || sonEvre >= 2, () => { Yavas(0.5f); Seg("ofke"); });
        Sonra(70, () => Yavas(1f));
        AtesSerisi(0, 5, 10, () => z1, 2.3f);
        Sonra(30, () => { Seg("son"); L("bosskuzey bitti"); });
    }
}
