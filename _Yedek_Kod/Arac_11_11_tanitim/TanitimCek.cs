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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): tanitim videosu icin kare kare kayit + olay gunlugu
// -tcOut <klasor> -tcMod menu|karantina|sehir [-tcBoyut 1920x1080]
// cikti: f_00000.jpg.. (30 fps), zaman.txt (oyun zamani), olaylar.txt (kare|tip|detay)
public static class TanitimCek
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
        cikti = Arg("-tcOut") ?? "X:/tanitim";
        mod = Arg("-tcMod") ?? "menu";
        string b = Arg("-tcBoyut");
        if (b != null) { var p = b.Split('x'); boyut = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        string sahne = mod == "menu" ? "Assets/Scenes/AnaMenu.unity" : mod == "sehir" ? "Assets/Scenes/SampleScene.unity" : "Assets/Scenes/KarantinaSokagi.unity";
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GirisArayuzu.testOrani = boyut.x / (float)boyut.y;
        if (mod != "menu") GameManager.YeniOyunHazirla();
        // klipler: giris yok, dogrudan oynanis
        if (mod == "klipler" || mod == "yanki") typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        SilahTemel.AtesEdildi += s => Olay("ates", s.GetType().Name + "|" + (s.silahSesi != null && s.silahSesi.clip != null ? s.silahSesi.clip.name : "-") + "|" + (s.silahSesi != null ? s.silahSesi.volume.ToString("F2") : "0"));
        SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => Olay("vurus", s.GetType().Name + "|" + (kafa ? "kafa" : "govde") + "|" + (oldu ? "oldu" : "") + "|" + mes.ToString("F1"));
        BombaAtici.Atildi += (k, h) => Olay("bomba_atildi");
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
            if (kare == 3) { Kamera(); if (mod == "menu") MenuKur(); kayit = true; }
            if (kare < 3) return;
            if (kare > 6000) { L("zaman asimi"); Bitir(2); return; }

            if (mod != "menu") OyunAkisi();
            if (mod == "menu" && Object.FindObjectOfType<AnaMenu>() == null && isler.Count == 0) { L("menu sahnesi degisti"); Bitir(0); return; }

            // adimlar (FIFO)
            if (isler.Count > 0)
            {
                var adim = isler[0];
                bool zamani = kare - adimBas >= adim.bekle;
                if (zamani && (adim.kosul == null || adim.kosul() || kare - adimBas > adim.bekle + 240))
                {
                    isler.RemoveAt(0);
                    adimBas = kare;
                    adimda = true; eklemeYeri = 0;
                    adim.is_();
                    adimda = false;
                }
            }
            else if (oyunKuruldu) { Bitir(hata == 0 ? 0 : 1); return; }

            if (oyunKuruldu) { BakisGuncelle(); Animatorler(); }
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
        if (mod == "menu")
        {
            var go = new GameObject("KayitKamerasi");
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = ~0;
            cam.nearClipPlane = 0.05f;
        }
        else cam = Camera.main;
        cam.targetTexture = rt;
    }

    static void KanvasCevir()
    {
        Camera c = mod == "menu" ? cam : (Camera.main != null ? Camera.main : cam);
        if (c != cam) { cam.targetTexture = null; cam = c; cam.targetTexture = rt; L("kamera degisti: " + cam.name); }
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = mod == "menu" ? 5f : cam.nearClipPlane * 1.5f;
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

    // ------------------------------------------------------------ menu
    static void MenuKur()
    {
        var m = Object.FindObjectOfType<AnaMenu>();
        Olay("seg", "menu");
        Sonra(90, () => { m.Oyna(); Olay("seg", "harita"); Olay("ui", "onay"); });
        Sonra(55, () =>
        {
            // zorluk: ORTA -> ZOR tiklamasi
            var d = m.haritaPanel.transform.Find("Zorluk/Zorluk_2");
            if (d != null) { d.GetComponent<Button>().onClick.Invoke(); Olay("ui", "onay"); }
        });
        Sonra(50, () =>
        {
            Button dugme = null;
            foreach (var bt in m.haritaPanel.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < bt.onClick.GetPersistentEventCount(); i++)
                    if (bt.onClick.GetPersistentMethodName(i) == "HaritaSec" && bt.name.Contains("Karantina")) dugme = bt;
            if (dugme != null) dugme.onClick.Invoke(); else m.HaritaSec("KarantinaSokagi");
            Olay("seg", "yukleme"); Olay("ui", "onay");
        });
        Sonra(50, () => { L("menu kaydi bitti"); Bitir(hata == 0 ? 0 : 1); });
    }

    // ------------------------------------------------------------ oyun akisi: giris -> oynanis
    static void OyunAkisi()
    {
        if (GirisSahnesi.Oynuyor)
        {
            if (!girisGoruldu) { girisGoruldu = true; Olay("seg", "giris"); L("giris basladi"); }
            return;
        }
        if (oyunKuruldu) return;
        if (!girisGoruldu && kare < 90) return;
        if (!girisGoruldu) L("giris oynamadi");
        oyunKuruldu = true;
        Olay("seg", "dalga1");
        L("giris bitti, oynanis kuruluyor");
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
        Kaynaklar.Ayarla(Kaynaklar.Bomba, 3);
        if (gm.GranadeCounter != null) gm.GranadeCounter.text = "3";
        // kendi koydugum zombiler dalgayi bitirmesin / kazandirmasin
        Yaz(gm, "remainingEnemy", 34);
        gm.EnemyCounter.text = "34";
        // sniper durbunu kamera maskesini basa sarar: UI katmani kalsin
        foreach (var sn in Object.FindObjectsOfType<Sniper>(true)) { var f = Alan(typeof(Sniper), "kameraMaskesi"); if (f != null) f.SetValue(sn, (int)f.GetValue(sn) | (1 << 5)); }
        hedefYaw = fpc.transform.eulerAngles.y; hedefPitch = 0f;
        if (mod == "sehir") SehirPlani(); else if (mod == "klipler") KlipPlani(); else if (mod == "yanki") YankiPlani(); else KarantinaPlani();
    }

    // ------------------------------------------------------------ bakis (yumusak)
    static float hedefYaw, hedefPitch;
    static Transform bakHedef;
    static float bakYukseklik;
    static float donusHizi = 220f;

    static void Bak(float yaw, float pitch) { bakHedef = null; hedefYaw = yaw; hedefPitch = pitch; }
    static void BakNesne(Transform t, float yukseklik) { bakHedef = t; bakYukseklik = yukseklik; }

    static void BakisGuncelle()
    {
        if (fpc == null) return;
        float dt = 1f / 30f;
        float yaw = fpc.transform.eulerAngles.y;
        float pitch = Al<float>(fpc, "_cinemachineTargetPitch");
        float iy = hedefYaw, ip = hedefPitch;
        if (bakHedef != null)
        {
            Vector3 p = bakHedef.position + Vector3.up * bakYukseklik;
            Vector3 d = p - cam.transform.position;
            iy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            ip = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            hedefYaw = iy; hedefPitch = ip;
        }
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

    // en acik yon (uzun gorus)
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

    static GameObject Kalip() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f)
        .OrderBy(p => Mathf.Abs(p.GetComponent<Dusman>().heal - 100f)).First();
    static GameObject Kosucu() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f)
        .OrderByDescending(p => p.GetComponent<Dusman>().heal).First();
    static GameObject Dev() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .FirstOrDefault(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari > 0f);
    static GameObject Boss() => gm.Stages.Select(s => s.bossPrefab).FirstOrDefault(p => p != null);

    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject); }

    // zombi: bakis yonunde mesafe/yan; oyuncuya dogru yurur (yem hedef kameranin onunde)
    static Dusman ZombiKoy(float mesafe, float yan, GameObject kalip = null, float yaw = float.NaN, float can = -1f)
    {
        Vector3 ileri = float.IsNaN(yaw) ? Ileri() : IleriYaw(yaw);
        Vector3 nokta = cam.transform.position + ileri * mesafe + Vector3.Cross(Vector3.up, ileri) * yan;
        nokta.y = fpc.transform.position.y;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 3f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(kalip ?? Kalip(), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        yemHedef.transform.position = fpc.transform.position + ileri * 1.2f;
        z.DusmanBelirtec(yemHedef);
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

    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static int Secili() { for (int i = 0; i < gm.Weapons.Length; i++) if (Silah(i).silahAktif) return i; return -1; }

    static void SilahSec(int i)
    {
        Cagir(gm, "WeaponsChanged", i);
        Olay("silah", i.ToString());
    }

    static void SarjorDoldur(int i)
    {
        var s = Silah(i);
        int sarjor = Al<int>(s, "sarjorMermi");
        Yaz(s, "kalanMermi", sarjor);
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

    // ------------------------------------------------------------ KARANTINA plani
    static Dusman z1, z2, z3, z4;
    static Vector3 baslangic;
    static float anaYaw;

    static void KarantinaPlani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 2f);
        // dalga karti: yuru, bak
        Sonra(10, () => { Yuru(false); });
        Sonra(60, () => { Bak(anaYaw + 25f, 0f); });
        Sonra(45, () => { Bak(anaYaw, 0f); Dur(); });
        // KELES: 4 zombi uzaktan geliyor
        Sonra(20, () =>
        {
            Olay("seg", "keles");
            SilahSec(0);
            z1 = ZombiKoy(13f, -1.2f, null, anaYaw);
            z2 = ZombiKoy(16f, 1.4f, null, anaYaw);
            z3 = ZombiKoy(19f, 0.2f, Kosucu(), anaYaw);
            z4 = ZombiKoy(22f, -2.2f, null, anaYaw);
            SarjorDoldur(0);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { BakNesne(z1.transform, 1.25f); });
        AtesSerisi(0, 10, 5, () => z1);
        Sonra(12, () => { BakNesne(z2.transform, 1.3f); });
        AtesSerisi(0, 12, 4, () => z2);
        Sonra(10, () => { if (z3 != null && !z3.OlduMu) BakNesne(z3.transform, 1.55f); else BakNesne(z4.transform, 1.3f); });
        AtesSerisi(0, 10, 6, () => z3 != null && !z3.OlduMu ? z3 : z4);
        Sonra(8, () => { BakNesne(z4.transform, 1.3f); });
        AtesSerisi(0, 10, 5, () => z4);
        // POMPALI: yakin, cift namlu
        Sonra(25, () =>
        {
            Olay("seg", "pompali");
            Temizle();
            Bak(anaYaw, 0f);
            SilahSec(1);
            SarjorDoldur(1);
        });
        Sonra(20, () =>
        {
            z1 = ZombiKoy(5f, -0.9f, null, anaYaw);
            z2 = ZombiKoy(6.5f, 1.1f, null, anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakNesne(z1.transform, 1.2f));
        Sonra(14, () => Ates(1));
        Sonra(8, () => BakNesne(z2.transform, 1.2f));
        Sonra(22, () => Ates(1));
        Sonra(20, () =>
        {
            z3 = ZombiKoy(4.5f, -0.5f, null, anaYaw);
            z4 = ZombiKoy(5f, 0.6f, Kosucu(), anaYaw);
            BakNesne(z3.transform, 1.1f);
        });
        Sonra(40, () => { Yaz(Silah(1), "ciftIstek", true); Ates(1); Olay("cift", ""); });
        // MAGNUM: nisan + 3 atis
        Sonra(45, () =>
        {
            Olay("seg", "magnum");
            Temizle();
            Bak(anaYaw, 0f);
            SilahSec(2);
            SarjorDoldur(2);
        });
        Sonra(20, () =>
        {
            z1 = ZombiKoy(8f, -1.5f, null, anaYaw);
            z2 = ZombiKoy(10f, 1.2f, null, anaYaw);
            z3 = ZombiKoy(12f, -0.2f, null, anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Magnum.TestNisan = true; BakNesne(z1.transform, 1.45f); });
        Sonra(22, () => Ates(2));
        Sonra(6, () => BakNesne(z2.transform, 1.45f));
        Sonra(14, () => Ates(2));
        Sonra(6, () => BakNesne(z3.transform, 1.45f));
        Sonra(14, () => Ates(2));
        Sonra(12, () => Ates(2));
        Sonra(15, () => { Magnum.TestNisan = false; });
        // SNIPER: durbun, uzak kafa
        Sonra(20, () =>
        {
            Olay("seg", "sniper");
            Temizle();
            Bak(anaYaw, 0f);
            SilahSec(3);
            SarjorDoldur(3);
        });
        Sonra(20, () =>
        {
            z1 = ZombiKoy(28f, 0.5f, null, anaYaw);
            z2 = ZombiKoy(34f, -1.5f, null, anaYaw);
            BakNesne(z1.transform, 1.5f);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakNesne(z1.transform, 1.62f); });
        Sonra(32, () => Ates(3));
        Sonra(10, () => BakNesne(z2.transform, 1.62f));
        Sonra(38, () => Ates(3));
        Sonra(30, () => { Sniper.TestNisan = false; });
        // BALTA: hafif + agir
        Sonra(15, () =>
        {
            Olay("seg", "balta");
            Temizle();
            Bak(anaYaw, 0f);
            SilahSec(4);
        });
        Sonra(20, () => { z1 = ZombiKoy(3.2f, 0f, null, anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta.silahAktif, () => BakNesne(z1.transform, 1.2f));
        Kosulla(5, () => z1 == null || Vector3.Distance(z1.transform.position, fpc.transform.position) < 1.9f, () => { Durdur(z1); Istek(false); });
        Kosulla(5, () => !gm.Balta.Savuruyor, () => { Istek(false); });
        Kosulla(5, () => !gm.Balta.Savuruyor, () => { z2 = ZombiKoy(3.4f, 0.4f, Kosucu(), anaYaw); BakNesne(z2.transform, 1.25f); });
        Kosulla(5, () => z2 == null || Vector3.Distance(z2.transform.position, fpc.transform.position) < 2.0f, () => { Durdur(z2); Istek(true); });
        Kosulla(5, () => !gm.Balta.Savuruyor, () => { });
        // BOMBA: keles'e don, 3 zombi kumesi, firlat
        Sonra(20, () =>
        {
            Olay("seg", "bomba");
            Temizle();
            SilahSec(0);
            SarjorDoldur(0);
            Bak(anaYaw, 0f);
        });
        Sonra(20, () =>
        {
            z1 = ZombiKoy(11f, -1f, null, anaYaw);
            z2 = ZombiKoy(12f, 0.8f, null, anaYaw);
            z3 = ZombiKoy(13.5f, -0.2f, null, anaYaw);
            z4 = ZombiKoy(12.5f, 2f, null, anaYaw);
            Bak(anaYaw, -9f);
        });
        Kosulla(15, () => !SilahDegistirme.Suruyor, () => { Cagir(BombaAtici.Instance, "Baslat"); Olay("bomba_baslat"); });
        Sonra(140, () => { });
        // BOSS
        Sonra(10, () =>
        {
            Olay("seg", "boss");
            Temizle();
            Bak(anaYaw, 0f);
            var b = Boss();
            if (b != null) { z1 = ZombiKoy(14f, 0f, b, anaYaw); BakNesne(z1.transform, 2.2f); L("boss kondu: " + b.name); }
            var dev = Dev();
            if (dev != null) { z2 = ZombiKoy(17f, -3f, dev, anaYaw); }
            SarjorDoldur(0);
        });
        AtesSerisi(0, 35, 6, () => z1);
        AtesSerisi(0, 10, 6, () => z1);
        Sonra(10, () => { Cagir(BombaAtici.Instance, "Baslat"); Olay("bomba_baslat"); });
        Sonra(90, () => { });
        AtesSerisi(0, 5, 8, () => z1);
        Sonra(30, () => { Olay("seg", "son"); L("karantina plani bitti"); });
    }

    // keles serisi: n atis, aralikla; hedefe bak
    static void AtesSerisi(int silah, int baslangicBekle, int adet, Func<Dusman> hedef)
    {
        for (int i = 0; i < adet; i++)
        {
            int bekle = i == 0 ? baslangicBekle : 4;
            Sonra(bekle, () =>
            {
                var h = hedef();
                if (h != null && !h.OlduMu) BakNesne(h.transform, 1.3f);
                Ates(silah);
            });
        }
    }

    // ------------------------------------------------------------ KLIPLER: sarjor, yerden mermi kutusu alma, silah degistirme, kosu
    static GameObject kutu;
    static void KlipPlani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 2f);
        Sonra(20, () =>
        {
            Olay("seg", "sarjor");
            SilahSec(0);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () =>
        {
            Yaz(Silah(0), "kalanMermi", 3);
            Cagir(Silah(0), "YaziGuncelle");
            z1 = ZombiKoy(14f, 0.5f, null, anaYaw, 400f);
            BakNesne(z1.transform, 1.3f);
        });
        AtesSerisi(0, 12, 3, () => z1);
        Sonra(6, () => { Cagir(Silah(0), "SarjorDegistirBaslat"); Olay("sarjor", ""); });
        Kosulla(10, () => Silah(0).atesEdebilirMi, () => { });
        AtesSerisi(0, 5, 4, () => z1);
        // yerden mermi kutusu
        Sonra(15, () =>
        {
            Olay("seg", "kutu");
            Temizle();
            Bak(anaYaw, 4f);
            Yaz(Silah(0), "toplamMermi", 30);
            Cagir(Silah(0), "YaziGuncelle");
            // jeneratorlerin onunde degil, 3.2 m ileride (jeneratore takiliyordu)
            Vector3 nokta = fpc.transform.position + IleriYaw(anaYaw) * 3.2f + Vector3.Cross(Vector3.up, IleriYaw(anaYaw)) * -0.6f;
            if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 3f, NavMesh.AllAreas)) nokta = h.position;
            kutu = Object.Instantiate(gm.AmmoBox.OlusanObje, nokta + Vector3.up * 0.05f, Quaternion.Euler(0f, anaYaw + 30f, 0f));
            L("kutu kondu " + nokta);
        });
        Sonra(10, () => { BakNesne(kutu.transform, 0.35f); });
        Sonra(20, () => { Yuru(false); });
        Kosulla(5, () => kutu == null || !kutu.activeInHierarchy || Vector3.Distance(fpc.transform.position, kutu.transform.position) < 1.6f, () =>
        {
            Dur();
            if (kutu != null && kutu.activeInHierarchy)
            {
                // E ile alma
                var c = kutu.GetComponentInChildren<Collider>(true);
                if (c != null) Silah(0).KutuTemasi(c);
            }
            Olay("kutu_alindi", "");
            L("kutu alindi, mesafe " + (kutu != null ? Vector3.Distance(fpc.transform.position, kutu.transform.position).ToString("F1") : "-"));
        });
        Sonra(10, () => { Dur(); Bak(anaYaw, 0f); });
        // silah degistirme
        Sonra(20, () => { Olay("seg", "silah_degis"); SilahSec(1); });
        Kosulla(8, () => !SilahDegistirme.Suruyor, () => { });
        Sonra(14, () => SilahSec(2));
        Kosulla(8, () => !SilahDegistirme.Suruyor, () => { });
        Sonra(14, () => SilahSec(3));
        Kosulla(8, () => !SilahDegistirme.Suruyor, () => { });
        Sonra(14, () => SilahSec(0));
        Kosulla(8, () => !SilahDegistirme.Suruyor, () => { });
        // kosu
        Sonra(10, () => { Olay("seg", "kosu"); Bak(anaYaw + 10f, 0f); Yuru(true); });
        Sonra(40, () => { Bak(anaYaw - 12f, -2f); });
        Sonra(40, () => { Dur(); Olay("seg", "son"); L("klip plani bitti"); });
    }

    // ------------------------------------------------------------ YANKI: onceki dalgadaki sen (hologram klon) yaninda savasiyor
    static Yanki yanki;
    static void YankiPlani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 2f);
        Sonra(10, () => { SilahSec(0); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () =>
        {
            Olay("seg", "yanki");
            SarjorDoldur(0);
            Vector3 ileri = IleriYaw(anaYaw), sag = Vector3.Cross(Vector3.up, ileri);
            z1 = ZombiKoy(15f, -1.5f, null, anaYaw, 160f);
            z2 = ZombiKoy(18f, 1.5f, Kosucu(), anaYaw, 220f);
            z3 = ZombiKoy(21f, 0f, null, anaYaw, 160f);
            // elle kurulmus kayit: 3.5 m ileri solda dogar, 4 sn ileri yurur, durup zombilere ates eder
            var k = new YankiProtokolu.Kayit { dalga = 0 };
            Vector3 p0 = fpc.transform.position + ileri * 3.5f + sag * -1.8f;
            if (NavMesh.SamplePosition(p0, out NavMeshHit h0, 3f, NavMesh.AllAreas)) p0 = h0.position;
            Vector3 p1 = p0 + ileri * 4.5f;
            if (NavMesh.SamplePosition(p1, out NavMeshHit h1, 3f, NavMesh.AllAreas)) p1 = h1.position;
            for (float t = 0f; t <= 14f; t += 1f / 15f)
            {
                float u = Mathf.Clamp01((t - 0.8f) / 4f);
                k.kareler.Add(new YankiProtokolu.Kare { t = t, konum = Vector3.Lerp(p0, p1, u * u * (3f - 2f * u)), yaw = anaYaw, pitch = 0f, silah = 0 });
            }
            float[] atis = { 5.2f, 5.5f, 5.8f, 6.4f, 6.7f, 7.0f, 7.3f, 8.2f, 8.5f, 8.8f, 9.4f, 9.7f, 10.0f, 10.6f, 10.9f };
            foreach (var t in atis) k.atislar.Add(new YankiProtokolu.Atis { t = t, yon = ileri, hasar = 40f, menzil = 40f, verilen = 40f, sacma = 1, silah = 0 });
            k.sarjorlar.Add(7.6f);
            yanki = Yanki.Olustur(k, gm);
            BakNesne(yanki.transform, 1.0f);
            L("yanki kondu " + p0 + " -> " + p1);
        });
        Sonra(50, () => { BakNesne(yanki.transform, 1.3f); });
        Sonra(60, () => { BakNesne(z1.transform, 1.3f); });
        AtesSerisi(0, 25, 5, () => z1);
        Sonra(8, () => { if (yanki != null) BakNesne(yanki.transform, 1.3f); });
        Sonra(45, () => { BakNesne(z2.transform, 1.4f); });
        AtesSerisi(0, 12, 6, () => z2 != null && !z2.OlduMu ? z2 : z3);
        Sonra(10, () => { if (yanki != null) BakNesne(yanki.transform, 1.3f); });
        Sonra(50, () => { Olay("seg", "son"); L("yanki plani bitti"); });
    }

    // ------------------------------------------------------------ SEHIR plani: gece, fener, yagmurda zombiler
    static void SehirPlani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 2f);
        // gece: saat ilerlemesin
        if (gm.gunSistemi != null) { gm.gunSistemi.Saat = 0.6f; gm.gunSistemi.enabled = false; }
        Sonra(10, () => { Yuru(false); });
        Sonra(50, () =>
        {
            Dur();
            var f = Object.FindObjectOfType<ElFeneri>();
            if (f != null) { Cagir(f, "Ac", true); Olay("fener", "ac"); }
        });
        Sonra(25, () =>
        {
            Olay("seg", "sehir_keles");
            SilahSec(0);
            SarjorDoldur(0);
            z1 = ZombiKoy(9f, -1f, null, anaYaw, 90f);
            z2 = ZombiKoy(12f, 1.5f, Kosucu(), anaYaw, 140f);
            z3 = ZombiKoy(15f, -2f, null, anaYaw, 90f);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakNesne(z1.transform, 1.3f));
        AtesSerisi(0, 15, 5, () => z1);
        Sonra(10, () => BakNesne(z2.transform, 1.5f));
        AtesSerisi(0, 10, 6, () => z2);
        Sonra(10, () => BakNesne(z3.transform, 1.3f));
        AtesSerisi(0, 10, 5, () => z3);
        Sonra(40, () => { Olay("seg", "son"); L("sehir plani bitti"); });
    }
}
