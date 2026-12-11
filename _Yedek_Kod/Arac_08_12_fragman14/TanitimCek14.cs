using System;
using System.Collections.Generic;
using System.Globalization;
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

// GECICI (sadece kopyada, ses kapali): 26.11 aksam fragman 5. surum = TanitimCek6 + yanki7 (Karantina acik sokak, ayni kayit uc aci,
// kayip yanki, mudahale, bossa ates eden yanki; HUD sade). Asagisi TanitimCek6'nin aciklamasi:
// 26.11 fragman 4. surum cekimleri = TanitimCek5 (19.11, 3. surum) + 20-26.11 eklentileri:
// yeni_k  (Karantina gece): magnum + balta incelemesi (F), bomba 2.0 (pisirme, yorunge, hava patlamasi), patlayici FIRSAT + zincir,
//         jenerator destegi SOK; gece  (helikopter isildagi, lamba basi + guveler, ufuk catismasi); sersem (Karantina boss: centik ->
//         SERSEMLEDI + FIRSAT, magnumla kafa); arayuz (GOREV brifing karti, terfi damgasi).
// Yeni modlarda kare basina en az 1/30 sn gercek zaman beklenir (DuyuruKarti / terfi / sersem sayaci gercek saatle akiyor).
// -tcOut <klasor> -tcMod karantina6|sehir5|boss2|yanki6|yeni_k|gece|sersem|arayuz|yanki7|yeni_k2|sehir6 [-tcBoyut 1920x1080]
// yeni_k2 / sehir6: yeni_k / sehir5'in HUD sade + zemin hizali zombi tekrari (5. surum)
// yanki7 ayarlari: -tcPay / -tcYan (P0 baslangictan ileri / saga m), -tcYaw, -tcProfilAci / -tcProfilUzak / -tcProfilFov, -tcYanSag / -tcYanArka
// cikti: f_00000.jpg.. (30 fps), zaman.txt (oyun zamani), olaylar.txt (kare|tip|detay)
public static partial class TanitimCek14
{
    static string cikti, mod;
    static int kare, hata, adimBas, vKare;
    static Vector2Int boyut = new Vector2Int(1920, 1080);
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<string> olaylar = new List<string>();
    static readonly List<float> zamanlar = new List<float>();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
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
    static string seg = "-";
    static readonly Dictionary<string, int[]> isabet = new Dictionary<string, int[]>();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} v{vKare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Olay(string tip, string detay = "") { olaylar.Add($"{vKare}|{tip}|{detay}"); }
    static string F(float v) => v.ToString("F3", IC);

    public static void Run()
    {
        cikti = Arg("-tcOut") ?? "E:/ptz_out/fragman5";
        mod = Arg("-tcMod") ?? "karantina6";
        string b = Arg("-tcBoyut");
        if (b != null) { var p = b.Split('x'); boyut = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        yeniMod = mod == "yeni_k" || mod == "gece" || mod == "sersem" || mod == "arayuz" || mod == "yanki7" || mod == "yeni_k2" || mod == "sehir6" || mod == "yanki7boss"
            || mod == "sinema8" || mod == "yanki8" || mod == "boss8" || mod == "his8" || mod == "sniper8" || mod == "keles" || mod == "his9"
            || mod == "golge_fener" || mod == "bombaci_sersem" || mod == "incele14";
        string sahne = mod == "sehir6" || mod == "boss8" || mod == "golge_fener" || mod == "bombaci_sersem" || mod == "incele14" ? "Assets/Scenes/SampleScene.unity"
            : mod == "karantina6" || yeniMod ? "Assets/Scenes/KarantinaSokagi.unity" : "Assets/Scenes/SampleScene.unity";
        BossGirisi.BatchtaOyna = mod == "boss8";
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GirisArayuzu.testOrani = boyut.x / (float)boyut.y;
        GameManager.YeniOyunHazirla();
        YankiProtokolu.Sifirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        SilahTemel.AtesEdildi += s => Olay("ates", s.GetType().Name + "|" + (s.silahSesi != null && s.silahSesi.clip != null ? s.silahSesi.clip.name : "-") + "|" + (s.silahSesi != null ? s.silahSesi.volume.ToString("F2") : "0"));
        SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) =>
        {
            Olay("vurus", s.GetType().Name + "|" + (kafa ? "kafa" : "govde") + "|" + (oldu ? "oldu" : "") + "|" + mes.ToString("F1"));
            if (!isabet.TryGetValue(seg, out var n)) isabet[seg] = n = new int[2];
            n[kafa ? 0 : 1]++;
        };
        BombaAtici.Atildi += (k, h) => { Olay("bomba_atildi"); bombaAt = Time.time; };
        BossGirisi.SesOlayi += (ad, g) => Olay("bossses", ad + "|" + g.ToString("F2", IC));
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // yeni modlar: arayüz animasyonları (unscaled) oyun zamanıyla aynı hızda aksın diye kare başına en az 1/30 sn gerçek zaman
    static bool yeniMod;
    static readonly System.Diagnostics.Stopwatch saat = new System.Diagnostics.Stopwatch();
    static void GercekZamanBekle()
    {
        if (!saat.IsRunning) { saat.Start(); return; }
        double hedef = 1.0 / 30.0;
        while (saat.Elapsed.TotalSeconds < hedef) System.Threading.Thread.Sleep(1);
        saat.Restart();
    }

    static bool adimda;
    static int eklemeYeri;
    static void Ekle((int, Func<bool>, Action) x) { if (adimda) isler.Insert(eklemeYeri++, x); else isler.Add(x); }
    static void Sonra(int bekle, Action a) { Ekle((bekle, null, a)); }
    static void Kosulla(int bekle, Func<bool> k, Action a) { Ekle((bekle, k, a)); }
    // kosul ya da en fazla n kare (300 karelik genel bekleme baltada cok uzun kaliyordu)
    static Func<bool> EnFazla(Func<bool> k, int n) { int bas = -1; return () => { if (bas < 0) bas = kare; return k() || kare - bas >= n; }; }
    static float GozMesafe(Dusman z) => z == null || cam == null ? 0f : Vector3.Distance(cam.transform.position, Nokta(z, 'G'));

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
            CizelgeIsle();

            if (isler.Count > 0)
            {
                var adim = isler[0];
                bool zamani = kare - adimBas >= adim.bekle;
                if (zamani && (adim.kosul == null || adim.kosul() || kare - adimBas > adim.bekle + 300))
                {
                    if (adim.kosul != null && !adim.kosul()) L("kosul zaman asimi");
                    isler.RemoveAt(0);
                    adimBas = kare;
                    adimda = true; eklemeYeri = 0;
                    adim.is_();
                    adimda = false;
                }
            }
            else if (oyunKuruldu) { Bitir(hata == 0 ? 0 : 1); return; }

            if (oyunKuruldu) { RampaGuncelle(); BakisGuncelle(); SinemaGuncelle(); Animatorler(); EvreIzle(); SavunmaKoru(); HudSadeUygula(); }
            HavuzIzle();
            if (kayit && yeniMod && !perfOlcum) GercekZamanBekle();
            if ((mod == "keles" || mod == "his9") && oyunKuruldu) KelesKare();
            if (kayit) KareCek();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        File.WriteAllLines(Path.Combine(cikti, "zaman.txt"), zamanlar.Select(x => x.ToString("F4", IC)));
        File.WriteAllLines(Path.Combine(cikti, "olaylar.txt"), olaylar);
        foreach (var kv in isabet) L($"isabet {kv.Key}: kafa {kv.Value[0]} govde {kv.Value[1]}");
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

    // yanki6 / boss2: jeneratorler dusmesin (ilk denemede bombaci jeneratoru patlatti, SAVUNMA DUSTU paneli her seyi kapladi)
    static bool savunmaKoru;
    static void SavunmaKoru()
    {
        if (!savunmaKoru || SavunmaNoktasi.ToplamHasar <= 0.0005f) return;
        SavunmaNoktasi.HasarSifirla();
        Cagir(gm, "BarYenile");
        Cagir(gm, "AlarmGuncelle");
    }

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
        gm.StopAllCoroutines();
        Temizle();
        Kaynaklar.Ayarla(Kaynaklar.Bomba, 4);
        if (gm.GranadeCounter != null) gm.GranadeCounter.text = "4";
        Kaynaklar.Ayarla(Kaynaklar.Saglik, 3);
        if (gm.HealthCounter != null) gm.HealthCounter.text = "3";
        Yaz(gm, "remainingEnemy", 34);
        gm.EnemyCounter.text = "34";
        foreach (var sn in Object.FindObjectsOfType<Sniper>(true)) { var f = Alan(typeof(Sniper), "kameraMaskesi"); if (f != null) f.SetValue(sn, (int)f.GetValue(sn) | (1 << 5)); }
        if (mod != "keles") SapmaSifirla();
        // silah hologramlari silahlar dinlenirken (yanki sablonu)
        Yanki.SablonHazirla(gm);
        hedefYaw = fpc.transform.eulerAngles.y; hedefPitch = 0f;
        L($"oyuncu {fpc.transform.position} yaw {hedefYaw:F0}");
        if (mod == "sehir5" || mod == "sehir6") Sehir5Plani();
        else if (mod == "golge_fener") GolgeFenerPlani();
        else if (mod == "bombaci_sersem") BombaciSersemPlani();
        else if (mod == "incele14") Incele14Plani();
        else if (mod == "boss2") Boss2Plani();
        else if (mod == "yanki6") Yanki6Plani();
        else if (mod == "kukreme") KukremePlani();
        else if (mod == "kukreme2") KukremeOnizlemePlani();
        else if (mod == "yeni_k" || mod == "yeni_k2") YeniKarantinaPlani();
        else if (mod == "gece") GecePlani();
        else if (mod == "sersem") SersemPlani();
        else if (mod == "arayuz") ArayuzPlani();
        else if (mod == "yanki7") Yanki7Plani();
        else if (mod == "yanki7boss") Yanki7BossPlani();
        else if (mod == "sinema8") Sinema8Plani();
        else if (mod == "yanki8") Yanki8Plani();
        else if (mod == "boss8") Boss8Plani();
        else if (mod == "his8") His8Plani();
        else if (mod == "sniper8") Sniper8Plani();
        else if (mod == "keles") KelesPlani();
        else if (mod == "his9") His9Plani();
        else Karantina6Plani();
    }

    // fragman: atislar dagilmasin (sadece bu oturumdaki silah ornekleri; pompalinin sacma deseni kalir)
    static void SapmaSifirla()
    {
        string[] adlar = { "minSpread", "maxSpread", "spreadPerShot", "movementSpreadBonus", "spreadAngle", "nisanSapmasi", "yelpazeSapmasi", "unscopedSpread", "scopedSpread" };
        foreach (var w in gm.Weapons)
        {
            var s = w != null ? w.GetComponent<SilahTemel>() : null;
            if (s == null || s is Pompalı) continue;
            foreach (var ad in adlar)
            {
                var f = s.GetType().GetField(ad, O);
                if (f != null && f.FieldType == typeof(float)) f.SetValue(s, 0f);
            }
        }
    }

    // ------------------------------------------------------------ bakis (yumusak) + kemige kilitli nisan
    static float hedefYaw, hedefPitch;
    static Transform bakHedef;
    static float bakYukseklik;
    static Dusman bakZombi;
    static char bakTur = 'G';
    static Func<Vector3> bakFunc;
    static float donusHizi = 220f;
    static float pitchEnAz = -89f, pitchEnCok = 89f;

    static void Bak(float yaw, float pitch) { bakHedef = null; bakZombi = null; bakFunc = null; hedefYaw = yaw; hedefPitch = pitch; }
    static void BakNesne(Transform t, float yukseklik) { bakHedef = t; bakYukseklik = yukseklik; bakZombi = null; bakFunc = null; }
    static void BakZombi(Dusman d, char tur) { bakZombi = d; bakTur = tur; bakHedef = null; bakFunc = null; }
    static void BakNokta(Func<Vector3> f) { bakFunc = f; bakZombi = null; bakHedef = null; }
    static void BakSabitle() { bakHedef = null; bakZombi = null; bakFunc = null; }

    // K kafa (kafa kemiginin biraz ustu), G gogus, B boyun (pompali: saçma kafa + gövdeye)
    static Vector3 Nokta(Dusman d, char tur)
    {
        float olcek = Mathf.Abs(d.transform.lossyScale.y);
        var an = d.GetComponentInChildren<Animator>();
        Transform kafa = null, gogus = null;
        if (an != null && an.isHuman)
        {
            kafa = an.GetBoneTransform(HumanBodyBones.Head);
            gogus = an.GetBoneTransform(HumanBodyBones.UpperChest);
            if (gogus == null) gogus = an.GetBoneTransform(HumanBodyBones.Chest);
        }
        Vector3 k = kafa != null ? kafa.position + Vector3.up * 0.08f * olcek : d.KafaUstu - Vector3.up * 0.28f * olcek;
        Vector3 g = gogus != null ? gogus.position : d.transform.position + Vector3.up * 1.3f * olcek;
        return tur == 'K' ? k : tur == 'B' ? Vector3.Lerp(g, k, 0.5f) : g;
    }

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
        if (bakZombi != null && bakZombi.OlduMu) bakZombi = null;
        Vector3? p = null;
        if (bakFunc != null) p = bakFunc();
        else if (bakZombi != null) p = Nokta(bakZombi, bakTur);
        else if (bakHedef != null) p = bakHedef.position + Vector3.up * bakYukseklik;
        if (p.HasValue)
        {
            Vector3 d = p.Value - cam.transform.position;
            iy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            ip = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            hedefYaw = iy; hedefPitch = ip;
        }
        ip = Mathf.Clamp(ip, pitchEnAz, pitchEnCok);
        hedefPitch = Mathf.Clamp(hedefPitch, pitchEnAz, pitchEnCok);
        float fy = Mathf.DeltaAngle(yaw, iy), fp = Mathf.DeltaAngle(pitch, ip);
        bool siki = bakZombi != null;
        float k = 1f - Mathf.Exp(-(siki ? 12f : 7f) * dt);
        float sinir = (siki ? 320f : donusHizi) * dt;
        yaw += Mathf.Clamp(fy * k, -sinir, sinir);
        pitch += Mathf.Clamp(fp * k, -sinir, sinir);
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", pitch);
        Yaz(fpc, "_rotationVelocity", 0f);
    }

    // atis ani: kamera tam noktaya (sonraki kareler buradan devam eder)
    static void NisanKilit(Vector3 p)
    {
        Vector3 d = (p - cam.transform.position).normalized;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", pitch);
        hedefYaw = yaw; hedefPitch = pitch;
        cam.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
    static Vector3 IleriYaw(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    static Vector3 SagYaw(float yaw) => Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward;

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

    // iki nokta arasi acik mi (oyuncu, zombi, tetik ve yanki parcalari sayilmaz; jenGec: hedefin kendi jeneratoru de)
    static bool Acik(Vector3 a, Vector3 b, bool jenGec = false)
    {
        Vector3 d = b - a; float m = d.magnitude;
        if (m < 0.01f) return true;
        foreach (var h in Physics.RaycastAll(a, d / m, m, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<FirstPersonController>() != null) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            if (h.collider.GetComponentInParent<Yanki>() != null) continue;
            if (jenGec && h.distance > m - 2.5f) continue;
            return false;
        }
        return true;
    }

    static float Isin(Vector3 goz, float yaw, float azami = 40f) => Physics.Raycast(goz, IleriYaw(yaw), out RaycastHit r, azami, ~0, QueryTriggerInteraction.Ignore) ? r.distance : azami;

    // yanki cekimi icin yer: jeneratorlerden uzak, onu 26 m acik dumduz bir serit, saga 2.8 m adim, arkada-solda 8.5 m'den gorus acik
    static bool YerSec(Vector3 S, out Vector3 p0, out float yaw0)
    {
        var jen = SavunmaNoktasi.Hepsi.Where(s => s != null).Select(s => s.transform.position).ToList();
        float enIyi = -1f; p0 = S; yaw0 = 0f;
        int aday = 0;
        for (int ai = 0; ai < 8; ai++)
            for (float d = 0f; d <= 22f; d += 4.5f)
            {
                if (d == 0f && ai > 0) continue;
                Vector3 c = S + IleriYaw(ai * 45f) * d;
                if (!NavMesh.SamplePosition(c, out NavMeshHit h, 1.2f, NavMesh.AllAreas)) continue;
                c = h.position;
                if (jen.Any(j => Vector3.Distance(j, c) < 13f)) continue;
                Vector3 goz = c + Vector3.up * 1.5f;
                for (int yi = 0; yi < 16; yi++)
                {
                    float yaw = yi * 22.5f;
                    float on = Isin(goz, yaw), sol = Isin(goz, yaw - 14f), sagI = Isin(goz, yaw + 14f);
                    if (on < 26f || Mathf.Min(sol, sagI) < 18f) continue;
                    Vector3 alan = c + IleriYaw(yaw) * 16f;
                    if (!NavMesh.SamplePosition(alan, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) continue;
                    if (jen.Any(j => Vector3.Distance(j, alan) < 15f)) continue;
                    Vector3 sp = c + SagYaw(yaw) * 2.8f;
                    if (!NavMesh.SamplePosition(sp, out NavMeshHit hs, 0.5f, NavMesh.AllAreas) || !Acik(goz, sp + Vector3.up * 1.5f)) continue;
                    Vector3 g = c + IleriYaw(yaw + 215f) * 8.5f;
                    if (!NavMesh.SamplePosition(g, out NavMeshHit hg, 1.0f, NavMesh.AllAreas)) continue;
                    Vector3 gg = hg.position + Vector3.up * 1.6f;
                    if (Mathf.Abs(hg.position.y - c.y) > 0.6f || !Acik(gg, c + Vector3.up * 1.2f) || !Acik(gg, alan + Vector3.up * 1.2f)) continue;
                    aday++;
                    float puan = on + Mathf.Min(sol, sagI) - d * 0.4f;
                    if (puan > enIyi) { enIyi = puan; p0 = c; yaw0 = yaw; }
                }
            }
        L($"yer secimi: {aday} aday, en iyi {p0} yaw {yaw0} puan {enIyi:F0}");
        return enIyi > 0f;
    }

    // yanki cekiminin zombileri: polis (yelek) ve asker (bombaci) yok
    static GameObject Sivil(int i) { switch (i % 3) { case 0: return Kadin(); case 1: return Izci(); default: return Parazit(); } }

    // merkezin cevresinde (yaw yonunde, +-60 derece) gorusu acik, yurunur bir izleme yeri
    static Vector3 GozYeri(Vector3 merkez, float yaw, float mesafe, Vector3 bakilan)
    {
        float[] acilar = { 0f, 12f, -12f, 25f, -25f, 40f, -40f, 55f, -55f };
        float[] uzak = { mesafe, mesafe + 1.5f, mesafe - 1.2f, mesafe + 3f };
        foreach (float da in acilar)
            foreach (float m in uzak)
            {
                Vector3 p = merkez + IleriYaw(yaw + da) * m;
                if (!NavMesh.SamplePosition(p, out NavMeshHit h, 1.2f, NavMesh.AllAreas)) continue;
                p = h.position;
                if (Mathf.Abs(p.y - merkez.y) > 0.8f) continue;
                Vector3 goz = p + Vector3.up * 1.6f;
                if (!Acik(goz, merkez + Vector3.up * 1.2f) || !Acik(goz, bakilan)) continue;
                L($"izleme yeri {p} (aci {yaw + da:F0}, {m:F1} m)");
                return p;
            }
        L("izleme yeri bulunamadi, varsayilan");
        return merkez + IleriYaw(yaw) * mesafe;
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
        yemHedef.transform.position = fpc.transform.position + ileri * 1.2f;
        return ZombiKoyMutlak(nokta, cam.transform.position, kalip, hedef ?? yemHedef, can);
    }

    // 26.11 aksam: Sehir'de bir zombi arabanin tavanina dogmustu (NavMesh tavani da yurunur sayiyor, 3 m arama onu buluyordu):
    // oyuncunun ayak hizasina yakin (0.45 m) en yakin zemin noktasi aranir, bulunamazsa eski davranis
    static Vector3 ZeminNokta(Vector3 p)
    {
        float yer = fpc != null ? fpc.transform.position.y : p.y;
        for (int i = 0; i < 33; i++)
        {
            float r = i == 0 ? 0f : 0.7f * ((i + 7) / 8);
            Vector3 q = p + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * r;
            if (NavMesh.SamplePosition(q, out NavMeshHit h, 0.9f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - yer) < 0.45f) return h.position;
        }
        return NavMesh.SamplePosition(p, out NavMeshHit h2, 3f, NavMesh.AllAreas) ? h2.position : p;
    }

    static Dusman ZombiKoyMutlak(Vector3 nokta, Vector3 bakilan, GameObject kalip, GameObject hedef, float can = -1f)
    {
        nokta = ZeminNokta(nokta);
        Vector3 bakis = bakilan - nokta; bakis.y = 0f;
        var z = Object.Instantiate(kalip ?? Kalip(), nokta, Quaternion.LookRotation(bakis.sqrMagnitude > 0.01f ? bakis : Vector3.forward)).GetComponent<Dusman>();
        z.DusmanBelirtec(hedef);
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

    // nisanin en yakininda (aci + mesafe) gorunen canli zombi
    static Dusman EnYakinCanli()
    {
        Dusman en = null; float enIyi = float.MaxValue;
        Vector3 goz = cam.transform.position, ileri = cam.transform.forward;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu || d.zararGormezMi) continue;
            Vector3 p = Nokta(d, 'G'); Vector3 f = p - goz; float m = f.magnitude;
            if (m > 45f || m < 1f) continue;
            float aci = Vector3.Angle(ileri, f);
            if (aci > 70f || !Acik(goz, p)) continue;
            float puan = aci + m * 0.6f;
            if (puan < enIyi) { enIyi = puan; en = d; }
        }
        return en;
    }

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

    static void Ates(int i, Dusman h = null, char tur = 'G')
    {
        var s = Silah(i);
        if (!s.atesEdebilirMi || !s.silahAktif) { L("ates edemedi " + i + " atesEdebilirMi=" + s.atesEdebilirMi); return; }
        if (Al<int>(s, "kalanMermi") <= 0) SarjorDoldur(i);
        if (h != null && !h.OlduMu) { Physics.SyncTransforms(); NisanKilit(Nokta(h, tur)); }
        s.AtesEt();
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
    }

    // desen: her atisin hedef noktasi (K kafa, G gogus, B boyun); hedef olduyse nisana en yakin canli
    static void AtesSerisi(int silah, int baslangicBekle, int adet, Func<Dusman> hedef, string desen = "GGK", int ara = 4)
    {
        for (int i = 0; i < adet; i++)
        {
            int bekle = i == 0 ? baslangicBekle : ara;
            char tur = desen[i % desen.Length];
            Sonra(bekle, () =>
            {
                var h = hedef != null ? hedef() : null;
                if (h == null || h.OlduMu) h = EnYakinCanli();
                if (h == null) return;
                BakZombi(h, tur);
                Ates(silah, h, tur);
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
    static void Yavas(float s) { Time.timeScale = s; Olay("yavas", s.ToString("F2", IC)); }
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
    static void Seg(string ad) { seg = ad; Olay("seg", ad); L("seg " + ad); }

    static Dusman z1, z2, z3, z4;
    static Vector3 baslangic;
    static float anaYaw;
    static Yanki yanki;

    // ------------------------------------------------------------ yanki yardimcilari
    static YankiProtokolu yp;
    static void YankiListeyeEkle(Yanki y)
    {
        if (yp == null || y == null) return;
        var f = Alan(typeof(YankiProtokolu), "yankilar");
        if (f != null) ((List<Yanki>)f.GetValue(yp)).Add(y);
    }

    // sentetik kayit: a -> b yurur (yuruBas..yuruSon sn), atislar verilen anlarda yon'e
    static YankiProtokolu.Kayit SentetikKayit(int dalga, bool kayip, Vector3 a, Vector3 b, float yaw, float sure, float yuruBas, float yuruSon, IEnumerable<float> atislar, Func<float, Vector3> yon, float verilen, int silah = 0)
    {
        var k = new YankiProtokolu.Kayit { dalga = dalga, kayip = kayip };
        for (float t = 0f; t <= sure; t += 1f / 15f)
        {
            float u = Mathf.Clamp01((t - yuruBas) / Mathf.Max(0.01f, yuruSon - yuruBas));
            k.kareler.Add(new YankiProtokolu.Kare { t = t, konum = Vector3.Lerp(a, b, u * u * (3f - 2f * u)), yaw = yaw, pitch = 0f, silah = silah });
        }
        foreach (var t in atislar) k.atislar.Add(new YankiProtokolu.Atis { t = t, yon = yon(t), hasar = verilen, menzil = 45f, verilen = verilen, sacma = 1, silah = silah, kafa = ((int)(t * 7f)) % 3 == 2 });
        return k;
    }

    static Vector3 Navda(Vector3 p) => NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas) ? h.position : p;

    // tele plan: sanal kameranin gorus acisi (derece; <0 eski haline)
    static float tabanFov = -1f;
    static void Fov(float derece)
    {
        var vk = Object.FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
        if (vk == null) return;
        if (tabanFov < 0f) tabanFov = vk.m_Lens.FieldOfView;
        vk.m_Lens.FieldOfView = derece > 0f ? derece : tabanFov;
        Olay("fov", vk.m_Lens.FieldOfView.ToString("F0", IC));
    }

    // gizlerken sadece acik olanlar kapanir, geri acarken sadece onlar (namlu alevi vb. kapali kalmali)
    static readonly List<Renderer> gizlenen = new List<Renderer>();
    static void SilahGorunur(bool g)
    {
        if (g) { foreach (var r in gizlenen) if (r != null) r.enabled = true; gizlenen.Clear(); return; }
        var kokler = gm.Weapons.Where(w => w != null).Select(w => w.transform).ToList();
        if (gm.Balta != null) kokler.Add(gm.Balta.transform);
        foreach (var k in kokler) foreach (var r in k.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { r.enabled = false; gizlenen.Add(r); }
    }

    // ============================================================ KARANTINA (bolum 1)
    static void Karantina6Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 0f);
        Hud(false);
        pitchEnAz = -10f; pitchEnCok = 10f;
        savunmaKoru = true;
        // G1 keles: suru + kosucu (gogus, gogus, kafa)
        Sonra(10, () =>
        {
            Seg("keles");
            SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(12f, -1.5f, Polis(), anaYaw);
            z2 = ZombiKoy(15f, 1.6f, Kadin(), anaYaw);
            z3 = ZombiKoy(18f, 0.3f, Parazit(), anaYaw);
            z4 = ZombiKoy(21f, -2.4f, Asker(), anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'G'));
        AtesSerisi(0, 20, 6, () => z1, "GGKGGK");
        Sonra(8, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'G'); });
        AtesSerisi(0, 10, 5, () => z2, "GKGKK");
        Sonra(8, () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'G'); });
        AtesSerisi(0, 10, 7, () => z3 != null && !z3.OlduMu ? z3 : z4, "GKGKGKK");
        // G2 pompali cift namlu: boyuna (saçma kafa + gövde), patlama aninda agir cekim
        Sonra(20, () => { Seg("pompali"); Temizle(); Bak(anaYaw, 0f); SilahSec(1); SarjorDoldur(1); });
        Sonra(15, () => { z1 = ZombiKoy(6.5f, -0.3f, Polis(), anaYaw); z2 = ZombiKoy(8f, 1.1f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'B'));
        Kosulla(5, () => z1 == null || Uzak(z1) < 4.6f, () => { Yaz(Silah(1), "ciftIstek", true); Ates(1, z1, 'B'); Olay("cift", ""); Yavas(0.2f); });
        Sonra(80, () => Yavas(1f));
        // G3 magnum: uc hizli kafa
        Sonra(20, () => { Seg("magnum"); Temizle(); Bak(anaYaw, 0f); SilahSec(2); SarjorDoldur(2); });
        Sonra(15, () => { z1 = ZombiKoy(7f, -1.6f, Izci(), anaYaw); z2 = ZombiKoy(9f, 1.0f, Polis(), anaYaw); z3 = ZombiKoy(11f, -0.3f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Magnum.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(20, () => Ates(2, z1, 'K'));
        Sonra(5, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(10, () => Ates(2, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(5, () => { if (z3 != null) BakZombi(z3, 'K'); });
        Sonra(10, () => Ates(2, z3 != null && !z3.OlduMu ? z3 : EnYakinCanli(), 'K'));
        Sonra(15, () => Magnum.TestNisan = false);
        // G3b sniper: durbun (HUD acik), uzak kafa
        Sonra(15, () => { Seg("sniper"); Temizle(); Bak(anaYaw, 0f); SilahSec(3); SarjorDoldur(3); Hud(true); });
        Sonra(15, () => { z1 = ZombiKoy(26f, 0.4f, Asker(), anaYaw); z2 = ZombiKoy(32f, -1.6f, Polis(), anaYaw); BakZombi(z1, 'K'); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(34, () => Ates(3, z1, 'K'));
        Sonra(10, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(34, () => Ates(3, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(25, () => { Sniper.TestNisan = false; Hud(false); });
        // G4 balta: hafif + agir (18.11 pozu), agir savurus boyunca agir cekim
        Sonra(15, () => { Seg("balta"); Temizle(); Bak(anaYaw, 0f); SilahSec(4); });
        Sonra(15, () => { z1 = ZombiKoy(4.5f, 0.15f, Polis(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta.silahAktif, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 2.3f || GozMesafe(z1) < 2.5f, 60), () => { L("balta agir: uzak " + Uzak(z1).ToString("F2") + " goz " + GozMesafe(z1).ToString("F2")); BakSabitle(); Durdur(z1); Istek(true); });
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Yavas(0.25f));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Yavas(1f));
        Sonra(10, () => { z2 = ZombiKoy(3.6f, -0.3f, Kadin(), anaYaw); BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || Uzak(z2) < 2.2f || GozMesafe(z2) < 2.4f, 60), () => { BakSabitle(); Durdur(z2); Istek(false); });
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
        // G6 jeneratore saldiri (HUD acik) + onarim (E)
        Sonra(5, () =>
        {
            Seg("jenerator");
            Temizle();
            savunmaKoru = false;
            Hud(true);
            var ap = gm.EnemyAttackPoint[0];
            for (int i = 0; i < 3; i++) ZombiKoy(9f + i * 2.5f, -2f + i * 2f, i == 1 ? Parazit() : Polis(), anaYaw, -1f, ap);
            BakNesne(ap.transform, 0.9f);
        });
        Sonra(150, () =>
        {
            Seg("onarim");
            Temizle();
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
        Sonra(90, () => { var jo = JeneratorOnarim.Instance; if (jo != null) Yaz(jo, "testBasili", false); pitchEnAz = -10f; });
        Sonra(30, () => { Isinla(baslangic); Bak(anaYaw, 0f); Hud(false); savunmaKoru = true; });
        // G8 suru: kalabalik ustune gelir, keles kafa / gogus (12.11 suru planindaki atislar hep govdeydi)
        Sonra(5, () =>
        {
            Seg("suru");
            Temizle();
            SilahSec(0); SarjorDoldur(0);
            Bak(anaYaw, 0f);
            for (int i = 0; i < 10; i++) ZombiKoy(10f + (i % 5) * 2.2f + (i / 5) * 3.2f, -4.4f + (i % 5) * 2.1f + (i / 5) * 1.0f, i % 4 == 3 ? Parazit() : Karisik(i), anaYaw);
        });
        Sonra(20, () => { });
        AtesSerisi(0, 0, 18, () => EnYakinCanli(), "GKKGK");
        Sonra(15, () => { });
        // G9 kosu (shift): suruye dogru
        Sonra(5, () =>
        {
            Seg("kosu");
            Temizle();
            for (int i = 0; i < 6; i++) ZombiKoy(16f + i * 2.4f, -3f + i * 1.2f, i % 3 == 2 ? Parazit() : Karisik(i), anaYaw);
            Bak(anaYaw + 6f, 0f);
            Yuru(true);
        });
        Sonra(45, () => Bak(anaYaw - 8f, -1f));
        Sonra(35, () => { Dur(); Bak(anaYaw, 0f); });
        AtesSerisi(0, 12, 8, () => EnYakinCanli(), "GKGKKK");
        Sonra(20, () => { Seg("son"); L("karantina6 bitti"); });
    }

    // ============================================================ SEHIR (bolum 2)
    static void Sehir5Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(false);
        // 26.11 aksam (sehir6): HUD sade (isaretler / ipucu / destek cipi yok, kart seridin altinda), zombiler zemin hizasinda
        if (mod == "sehir6") { hudSade = true; DestekKapat(); }
        pitchEnAz = -10f; pitchEnCok = 10f;
        savunmaKoru = true;
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        Sonra(10, () => { Seg("sokak"); SilahSec(0); SarjorDoldur(0); Yuru(false); Bak(anaYaw - 10f, 2f); });
        Sonra(45, () => Bak(anaYaw + 8f, 0f));
        Sonra(45, () => { Dur(); Bak(anaYaw, 0f); });
        Sonra(10, () =>
        {
            Seg("karartma");
            if (hudSade) HudSeviye(1, true); else Hud(true);
            for (int i = 0; i < 5; i++) ZombiKoy(22f + i * 4f, -4f + i * 2f, Karisik(i), anaYaw);
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            if (gm.Hud != null) gm.Hud.Duyur("WARNING", "GRID DOWN", "The lights run on the generators · search the dark with your flashlight", "", 3.2f, true);
            Bak(anaYaw - 14f, 3f);
        });
        Sonra(60, () => Bak(anaYaw + 12f, 1f));
        Sonra(70, () => { if (hudSade) HudSeviye(0); else Hud(false); Bak(anaYaw, 0f); });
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
        Sonra(10, () => BakZombi(z1, 'G'));
        AtesSerisi(0, 35, 7, () => z1 != null && !z1.OlduMu ? z1 : z2, "GGKGK");
        Sonra(10, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'G'); });
        AtesSerisi(0, 8, 6, () => z2, "GKGK");
        // S3 polis yelegi: gövdeye kivilcim, sonra kafa
        Sonra(10, () =>
        {
            Seg("polis");
            Temizle();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            z1 = ZombiKoy(8f, 0.3f, Polis(), anaYaw);
            z2 = ZombiKoy(11f, -1.8f, Polis(), anaYaw);
            BakZombi(z1, 'G');
        });
        Sonra(45, () => Fener(false));
        AtesSerisi(0, 10, 5, () => z1, "G");
        Sonra(4, () => { if (z1 != null && !z1.OlduMu) BakZombi(z1, 'K'); });
        AtesSerisi(0, 8, 4, () => z1 != null && !z1.OlduMu ? z1 : z2, "K");
        AtesSerisi(0, 6, 5, () => z2, "GK");
        // S4 bombaci asker: pimi disiyle ceker, jeneratore kosar, dibine birakir
        Sonra(10, () =>
        {
            Seg("bombaci");
            Temizle();
            Bak(anaYaw, 0f);
            z1 = ZombiKoy(13f, 0.6f, Asker(), anaYaw, -1f, gm.EnemyAttackPoint[0]);
            z2 = ZombiKoy(17f, -3f, Polis(), anaYaw);
            z3 = ZombiKoy(19f, 3f, Kadin(), anaYaw);
            BakZombi(z1, 'G');
        });
        Sonra(3, () => { if (z1 != null) z1.EnemyHeal(z1.MaxCan * 0.5f); Olay("pim_istek"); });
        AtesSerisi(0, 20, 3, () => z1, "G");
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
            BakZombi(z1, 'G');
            Simsek(1f);
        });
        Sonra(20, () => Simsek(0.7f));
        AtesSerisi(0, 10, 8, () => z1, "GGK");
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
        AtesSerisi(0, 10, 8, () => EnYakinCanli(), "GKGKKK");
        Sonra(20, () => { Seg("son"); L("sehir5 bitti"); });
    }

    // ============================================================ BOSS: sinematiksiz HUD'lu dovus + bossa ates eden yanki (YANKI · BOSS)
    static void Boss2Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -14f; pitchEnCok = 14f;
        savunmaKoru = true;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        yp = gm.GetComponent<YankiProtokolu>();
        Sonra(10, () =>
        {
            Seg("dovus");
            Temizle();
            Bak(anaYaw, 0f);
            SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(13f, 0f, Boss(), anaYaw, 2000f);
            izlenenBoss = z1; sonEvre = -1;
            var dev = Dev();
            if (dev != null) z2 = ZombiKoy(19f, -4f, dev, anaYaw);
            z3 = ZombiKoy(17f, 3.5f, Polis(), anaYaw);
            BakZombi(z1, 'G');
            // onceki dalganin yankisi sagda: kayittaki isabetli atislar bossa gider
            Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
            // trafo kutularinin arasinda acikta, 7 m'den uzak (rezonansa girip beyazlamasin)
            Vector3 a = Navda(fpc.transform.position + ileri * 7.2f + sag * 2.4f);
            Vector3 b = Navda(a + sag * 1.0f);
            var atis = new List<float>();
            for (float t = 1.2f; t < 22f; t += 1.1f) for (int i = 0; i < 4; i++) atis.Add(t + i * 0.13f);
            var k = SentetikKayit(son - 1, false, a, b, anaYaw, 24f, 3f, 6f, atis, t => ileri, 12f);
            yanki = Yanki.Olustur(k, gm);
            YankiListeyeEkle(yanki);
            Olay("yanki_dogus", "boss");
            L($"boss yankisi {a} -> {b}");
        });
        Sonra(60, () => { });
        AtesSerisi(0, 5, 10, () => z1, "GKK");
        Sonra(6, () => { Olay("bomba_baslat"); Cagir(BombaAtici.Instance, "Baslat"); });
        Sonra(50, () => { if (yanki != null) BakNokta(() => Vector3.Lerp(yanki.transform.position + Vector3.up * 1.4f, z1 != null ? Nokta(z1, 'G') : yanki.transform.position, 0.45f)); Seg("yanki_boss"); });
        Sonra(55, () => { if (z1 != null) BakZombi(z1, 'G'); });
        AtesSerisi(0, 5, 16, () => z1, "GKK");
        Kosulla(5, () => izlenenBoss == null || sonEvre >= 2, () => { Yavas(0.5f); Seg("ofke"); });
        Sonra(70, () => Yavas(1f));
        AtesSerisi(0, 5, 10, () => z1, "KKG");
        Sonra(30, () => { Seg("son"); L("boss2 bitti"); });
    }

    // ============================================================ BOSS KUKREMESI (20.11): onden tam kukreme (korku + kudurma olcumu), susturma, yandan
    static BossKukremesi KK => z1 != null ? z1.GetComponent<BossKukremesi>() : null;
    static float hizOnce;

    static string KorkuDurumu()
    {
        var a = z2 != null ? z2.GetComponent<NavMeshAgent>() : null;
        return $"sapma {KorkuEtkisi.EkSapma:F2} siddet {KorkuEtkisi.Siddet:F2} nefes {StarterAssets.FirstPersonController.DayaniklilikOrani:F2} yorgun {StarterAssets.FirstPersonController.YorgunMu}"
               + $" | z2 hiz {(a != null ? a.speed : -1f):F2} (once {hizOnce:F2}) kudurmus {(z2 != null && z2.Kudurmus)}";
    }

    static void KukremePlani()
    {
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -16f; pitchEnCok = 14f;
        savunmaKoru = true;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        BossKukremesi.Kukredi += (k, sus) =>
        {
            Olay("kukreme", sus ? "sus" : "tam");
            L($"kukreme #{k.Sayi} susturuldu={sus} korku {k.SonKorku:F2} kudurma {k.SonKudurma} | {KorkuDurumu()}");
        };
        Sonra(10, () =>
        {
            Seg("hazirlik");
            Temizle();
            SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(15f, 0.4f, Boss(), anaYaw, 3000f);
            izlenenBoss = z1;
            z2 = ZombiKoy(20f, -3.5f, Kadin(), anaYaw);
            z3 = ZombiKoy(21f, 3.5f, Izci(), anaYaw);
            z4 = ZombiKoy(24f, 0.5f, Parazit(), anaYaw);
            BakZombi(z1, 'G');
            Fener(true);
        });
        Kosulla(5, EnFazla(() => z1 != null && z1.GetComponent<BossZombi>().Serbest && KK != null, 240), () =>
        {
            Seg("kukreme1");
            var a = z2 != null ? z2.GetComponent<NavMeshAgent>() : null;
            hizOnce = a != null ? a.speed : -1f;
            L("boss serbest, kukreme 0.5 sn sonra | " + KorkuDurumu());
            KK.Zamanla(0.5f);
        });
        Kosulla(5, EnFazla(() => KK != null && KK.Kukruyor, 60), () => { L("kukruyor"); BakZombi(z1, 'K'); });
        Kosulla(5, EnFazla(() => KK == null || !KK.Kukruyor, 150), () => L("kukreme bitti | " + KorkuDurumu()));
        Sonra(45, () => L("1.5 sn sonra | " + KorkuDurumu()));
        Sonra(75, () => L("4 sn sonra | " + KorkuDurumu()));
        // susturma: kukreme acilirken kafaya seri
        Sonra(10, () => { Seg("susturma"); if (KK != null) KK.Zamanla(0.2f); });
        Kosulla(1, EnFazla(() => KK != null && KK.Kukruyor, 60), () => L("susturma denemesi basladi"));
        AtesSerisi(0, 2, 12, () => z1, "K", 3);
        Sonra(45, () => L($"susturma sayisi {(KK != null ? KK.SusturmaSayisi : -1)} | {KorkuDurumu()}"));
        // yandan: profil kukreme
        Sonra(20, () =>
        {
            Seg("yan");
            Vector3 bp = z1.transform.position;
            float bYaw = z1.transform.eulerAngles.y;
            Vector3 g = GozYeri(bp, bYaw + 75f, 9f, bp + Vector3.up * 2.2f);
            Isinla(g);
            BakZombi(z1, 'G');
            Fener(true);
            if (KK != null) KK.Zamanla(1.0f);
        });
        Kosulla(5, EnFazla(() => KK != null && KK.Kukruyor, 90), () => { L("yan kukreme"); BakZombi(z1, 'K'); });
        Kosulla(5, EnFazla(() => KK == null || !KK.Kukruyor, 150), () => L("yan bitti | " + KorkuDurumu()));
        Sonra(60, () => { Seg("son"); L("kukreme bitti, toplam " + (KK != null ? KK.Sayi : -1)); });
    }

    // onizleme: bos onde 10 m, zombiler yanlarda (onunu kapatmasin), fener acik, tek kukreme
    static void KukremeOnizlemePlani()
    {
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -20f; pitchEnCok = 14f;
        savunmaKoru = true;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        BossKukremesi.Kukredi += (k, sus) => { Olay("kukreme", sus ? "sus" : "tam"); L($"kukreme #{k.Sayi} | {KorkuDurumu()}"); };
        Sonra(10, () =>
        {
            Seg("hazirlik");
            Temizle();
            SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(10.5f, 0.2f, Boss(), anaYaw, 3000f);
            izlenenBoss = z1;
            Durdur(z1);
            z2 = ZombiKoy(15f, -5.5f, Kadin(), anaYaw);
            z3 = ZombiKoy(16f, 5.5f, Izci(), anaYaw);
            z4 = ZombiKoy(19f, -7f, Parazit(), anaYaw);
            BakZombi(z1, 'B');
            Fener(true);
        });
        Kosulla(5, EnFazla(() => z1 != null && z1.GetComponent<BossZombi>().Serbest && KK != null, 240), () =>
        {
            Seg("kukreme");
            var a = z2 != null ? z2.GetComponent<NavMeshAgent>() : null;
            hizOnce = a != null ? a.speed : -1f;
            Durdur(z1);
            KK.Zamanla(0.8f);
        });
        Kosulla(5, EnFazla(() => KK != null && KK.Kukruyor, 60), () => { Olay("kukreme_bas"); L("kukruyor"); });
        Kosulla(5, EnFazla(() => KK == null || !KK.Kukruyor, 150), () => L("bitti | " + KorkuDurumu()));
        Sonra(100, () => { Seg("son"); L("onizleme bitti"); });
    }

    // ============================================================ YANKI PROTOKOLU: dalga 1 kaydi -> dalga 2'de yanki ayni yolu / atislari oynatir
    static Vector3 P0;
    static float t1, t2;
    static GameObject yemSabit;
    static readonly List<(float t, Vector3 p, GameObject kalip, float can)> d1Zombiler = new List<(float, Vector3, GameObject, float)>();
    static readonly List<Dusman> d1Liste = new List<Dusman>();

    // dalga 1'de zombi koy ve kaydet (dalga 2'de ayni an, ayni yer)
    static Dusman D1Zombi(float mesafe, float yan, GameObject kalip, float can = -1f)
    {
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        Vector3 p = Navda(P0 + ileri * mesafe + sag * yan);
        var z = ZombiKoyMutlak(p, P0, kalip, yemSabit, can);
        d1Zombiler.Add((Time.time - t1, p, kalip, can > 0f ? can : z.heal));
        d1Liste.Add(z);
        return z;
    }

    static Dusman D1(int i) => i < d1Liste.Count ? d1Liste[i] : null;

    static void Zamanla(Func<float> taban, float t, Action a) => Kosulla(0, () => Time.time - taban() >= t, a);

    static void Yanki6Plani()
    {
        yp = gm.GetComponent<YankiProtokolu>();
        if (yp == null) { L("YankiProtokolu yok"); Bitir(4); return; }
        savunmaKoru = true;
        baslangic = fpc.transform.position;
        if (!YerSec(baslangic, out P0, out anaYaw)) { P0 = baslangic; anaYaw = 180f; }
        Isinla(P0);
        Bak(anaYaw, 0f);
        fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f);
        Hud(true);
        pitchEnAz = -14f; pitchEnCok = 14f;
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        yemSabit = new GameObject("YankiYem");
        yemSabit.transform.position = P0 + ileri * 1.5f;
        L("P0 " + P0 + " yaw " + anaYaw);
        const float CAN1 = 55f;

        // ---------------- Y1 dalga 1: kayit (oyuncu gozu, HUD: YANKI PROTOKOLU · KAYIT)
        Sonra(10, () =>
        {
            Seg("kayit_hazir");
            SilahSec(0); SarjorDoldur(0);
            if (gm.Hud != null) gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 1, gm.Stages.Length), Dil.T(gm.Stages[0].asamaAdi), "", "<color=#6FE3FF>ECHO PROTOCOL  ·  RECORDING THIS WAVE  ·  AT YOUR SIDE NEXT WAVE</color>", 2.6f);
        });
        Sonra(50, () =>
        {
            Seg("kayit");
            t1 = Time.time;
            yp.DalgaBasladi(0);
            yp.DalgaBaslat();
            Olay("kayit_bas", F(Time.time));
            D1Zombi(14f, -1.2f, Kadin(), CAN1);
            D1Zombi(16f, 1.8f, Izci(), CAN1);
            D1Zombi(18.5f, -2.8f, Parazit(), CAN1);
        });
        Zamanla(() => t1, 0.5f, () => { Yuru(false, 1f, 0f); BakZombi(D1(0), 'G'); });
        Zamanla(() => t1, 1.15f, () => Dur());
        Zamanla(() => t1, 1.4f, () => AtesSerisi(0, 0, 3, () => D1(0), "GGK"));
        Zamanla(() => t1, 2.0f, () => { if (D1(1) != null && !D1(1).OlduMu) BakZombi(D1(1), 'K'); AtesSerisi(0, 6, 2, () => D1(1), "KK"); });
        Zamanla(() => t1, 2.7f, () => { if (D1(2) != null && !D1(2).OlduMu) BakZombi(D1(2), 'G'); AtesSerisi(0, 6, 2, () => D1(2), "GK"); });
        Zamanla(() => t1, 3.1f, () => { D1Zombi(15f, 3.0f, Izci(), CAN1); D1Zombi(17f, 0.6f, Kadin(), CAN1); D1Zombi(19.5f, -2.0f, Parazit(), CAN1); });
        Zamanla(() => t1, 3.6f, () => { Yuru(false, -0.7f, 0.7f); Bak(anaYaw + 6f, 0f); });
        Zamanla(() => t1, 4.1f, () => { Dur(); if (D1(3) != null) BakZombi(D1(3), 'G'); });
        Zamanla(() => t1, 4.7f, () => AtesSerisi(0, 0, 3, () => D1(3), "GGK"));
        Zamanla(() => t1, 5.4f, () => { if (D1(4) != null && !D1(4).OlduMu) BakZombi(D1(4), 'K'); AtesSerisi(0, 6, 2, () => D1(4), "GK"); });
        Zamanla(() => t1, 6.1f, () => { if (D1(5) != null && !D1(5).OlduMu) BakZombi(D1(5), 'K'); AtesSerisi(0, 6, 2, () => D1(5), "KK"); });
        // son: kalanlar
        Zamanla(() => t1, 6.9f, () => { Bak(anaYaw, 0f); });
        Zamanla(() => t1, 7.2f, () => AtesSerisi(0, 0, 4, () => EnYakinCanli(), "GK"));
        Zamanla(() => t1, 8.6f, () =>
        {
            Seg("kayit_son");
            L($"dalga 1 bitti: {d1Zombiler.Count} zombi, kayit {(Time.time - t1):F1} sn, canli {d1Liste.Count(d => d != null && !d.OlduMu)}");
        });

        // ---------------- Y2 dalga 2: yanki dogar, ayni yolu yurur, ayni anlarda ateslar; oyuncu arkada-solda izler, sonra yanina gelir (rezonans)
        Sonra(5, () =>
        {
            Seg("oynat_hazir");
            Temizle();
            Dur();
            int secilen = yp.DalgaBasladi(1);
            L("dalga 2 yanki: " + secilen + " | " + yp.SonOzet);
            Vector3 bakilan = P0 + ileri * 7f + Vector3.up * 1.4f;
            Vector3 g = GozYeri(P0, anaYaw + 215f, 8.5f, bakilan);
            Isinla(g);
            // dogus yakin plan: dar aci (tele), silah gizli
            Fov(34f); SilahGorunur(false);
            BakNokta(() => P0 + ileri * 0.6f + sag * 0.8f + Vector3.up * 1.15f);
            if (gm.Hud != null) gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 2, gm.Stages.Length), gm.Stages.Length > 1 ? Dil.T(gm.Stages[1].asamaAdi) : "WAVE 2", "",
                "<color=#6FE3FF>ECHO PROTOCOL  ·  " + yp.SonOzet + "</color>", 2.4f);
        });
        Sonra(80, () =>
        {
            Seg("oynat");
            t2 = Time.time;
            Yavas(0.35f);
            yp.DalgaBaslat();
            Olay("oynat_bas", F(Time.time));
            var f = Alan(typeof(YankiProtokolu), "yankilar");
            var liste = f != null ? (List<Yanki>)f.GetValue(yp) : null;
            yanki = liste != null && liste.Count > 0 ? liste[liste.Count - 1] : null;
            L("yanki " + (yanki != null ? yanki.name + " " + yanki.transform.position : "YOK"));
            d1Liste.Clear();
            // dalga 1'in zombileri ayni anda ayni yerde (yanki oyuncunun %35'iyle vurur: canlari dusuk)
            D2Zamanla();
        });
        Zamanla(() => t2, 0.9f, () => Yavas(1f));
        Zamanla(() => t2, 1.0f, () => BakNokta(() => (yanki != null ? yanki.transform.position : P0) + ileri * 0.8f + Vector3.up * 1.15f));
        // genis plan: yanki kayittaki yolu yurur, ayni anlarda ates eder
        Zamanla(() => t2, 2.3f, () =>
        {
            Seg("oynat_genis");
            Fov(-1f); SilahGorunur(true);
            BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 12f + Vector3.up * 1.2f, 0.4f) : P0 + ileri * 8f);
        });
        // rezonans: yankinin yanina yuru, birlikte ates
        Zamanla(() => t2, 3.4f, () => { Seg("rezonans"); BakNokta(() => yanki != null ? yanki.transform.position + ileri * 9f + Vector3.up * 1.2f : P0 + ileri * 10f); });
        Zamanla(() => t2, 3.6f, () => Yuru(false, 0.35f, 1f));
        Zamanla(() => t2, 4.7f, () => { Dur(); L("rezonans: " + (yanki != null && yanki.Rezonans) + " mesafe " + (yanki != null ? Vector3.Distance(yanki.transform.position, fpc.transform.position) : -1f).ToString("F1")); });
        Zamanla(() => t2, 4.9f, () => AtesSerisi(0, 0, 3, () => D2Hedef(4), "GK"));
        Zamanla(() => t2, 5.6f, () => AtesSerisi(0, 0, 3, () => D2Hedef(5), "KGK"));
        Zamanla(() => t2, 6.4f, () => AtesSerisi(0, 0, 6, () => EnYakinCanli(), "GK"));
        // sonme: kayit biter, yanki parcaciklara dagilir
        Zamanla(() => t2, 7.8f, () => { Seg("sonme"); if (yanki != null) BakNokta(() => yanki != null ? yanki.transform.position + Vector3.up * 1.1f : P0); });
        Zamanla(() => t2, 11.4f, () => { Seg("oynat_son"); L($"dalga 2: yanki isabet {(yanki != null ? yanki.Isabet : -1)} oldurme {(yanki != null ? yanki.Oldurme : -1)} | toplam {Yanki.ToplamIsabet}/{Yanki.ToplamOldurme}"); });

        // ---------------- Y3 kayip yanki (kirmizi): sebeke cokuk, karanlikta kaybedilen deneme savasir
        Sonra(5, () =>
        {
            Seg("kayip");
            Temizle();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            Fener(true);
            Vector3 a = P0;
            Vector3 b = Navda(a + ileri * 3.2f);
            var atis = new List<float>();
            for (float t = 1.6f; t < 7.5f; t += 0.42f) atis.Add(t);
            var k = SentetikKayit(0, true, a, b, anaYaw, 9f, 0.8f, 5.5f, atis, t => ileri, 40f);
            var y = Yanki.Olustur(k, gm);
            YankiListeyeEkle(y);
            yanki = y;
            Olay("yanki_dogus", "kayip");
            for (int i = 0; i < 4; i++) ZombiKoyMutlak(Navda(a + ileri * (13f + i * 2.2f) + sag * (-2.4f + i * 1.6f)), a, Sivil(i), yemSabit, 45f);
            Vector3 g = GozYeri(a, anaYaw + 215f, 8.5f, a + ileri * 8f + Vector3.up * 1.2f);
            Isinla(g);
            Fov(44f); SilahGorunur(false);
            BakNokta(() => (yanki != null ? yanki.transform.position : a) + ileri * 3f + Vector3.up * 1.2f);
            if (gm.Hud != null) gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 1, gm.Stages.Length), Dil.T(gm.Stages[0].asamaAdi), "",
                "<color=#FF8A7A>ECHO PROTOCOL  ·  YOUR LOST ATTEMPT FIGHTS BESIDE YOU AS A RED ECHO  ·  0:09 REC</color>", 2.2f);
            Simsek(0.6f);
        });
        Sonra(240, () => { });

        // ---------------- Y4 mudahale: jeneratore vuran zombiye yanki doner
        Sonra(5, () =>
        {
            Seg("mudahale");
            Temizle();
            if (yanki != null) Object.Destroy(yanki.gameObject);
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            Fener(false);
            Fov(-1f); SilahGorunur(true);
            var ap = gm.EnemyAttackPoint[0];
            Vector3 apP = ap.transform.position;
            Vector3 up = Vector3.up;
            // jeneratorun en acik yuzu: oyuncu o yondan bakar
            float enYaw = 0f, enAcik = -1f;
            for (int yi = 0; yi < 24; yi++)
            {
                float yw = yi * 15f;
                Vector3 q = apP + IleriYaw(yw) * 11f;
                if (!NavMesh.SamplePosition(q, out NavMeshHit hq, 1f, NavMesh.AllAreas)) continue;
                if (!Acik(hq.position + up * 1.6f, apP + up * 1.0f, true)) continue;
                float acik = Isin(apP + IleriYaw(yw) * 1.5f + up * 1.2f, yw, 14f);
                if (acik > enAcik) { enAcik = acik; enYaw = yw; }
            }
            Vector3 yon = IleriYaw(enYaw), yan = SagYaw(enYaw);
            float taraf = 1f;
            Vector3 ya = Navda(apP + yon * 3.5f + yan * 5f);
            if (!Acik(ya + up * 1.5f, apP + up * 1.0f, true)) { taraf = -1f; ya = Navda(apP + yon * 3.5f - yan * 5f); }
            float yYaw = Mathf.Atan2(apP.x - ya.x, apP.z - ya.z) * Mathf.Rad2Deg;
            var k = SentetikKayit(2, false, ya, ya + yan * 0.01f, yYaw, 16f, 0f, 1f, new float[0], t => (apP - ya).normalized, 30f);
            var y = Yanki.Olustur(k, gm);
            YankiListeyeEkle(y);
            yanki = y;
            Olay("yanki_dogus", "mudahale");
            Vector3 g = Navda(apP + yon * 11f - yan * 2f * taraf);
            Isinla(g);
            BakNokta(() => Vector3.Lerp(apP, yanki != null ? yanki.transform.position : apP, 0.45f) + Vector3.up * 1.0f);
            Vector3 zp = Navda(apP - yan * 4.5f * taraf + yon * 1.5f);
            if (!Acik(ya + up * 1.5f, zp + up * 1.1f)) zp = Navda(apP + yon * 4.5f - yan * 1.5f * taraf);
            z1 = ZombiKoyMutlak(zp, apP, Kadin(), ap.gameObject, 90f);
            L($"mudahale: ap {apP} yuz {enYaw} ({enAcik:F0} m) yanki {ya} oyuncu {g} zombi {zp}");
        });
        Kosulla(10, () => yanki == null || yanki.Mudahalede, () => { Olay("mudahale_bas"); L("mudahale basladi: " + (yanki != null && yanki.Mudahalede) + " zombi vuruyor " + (z1 != null && z1.VuruyorMu)); });
        Sonra(110, () => { Seg("son"); L("yanki6 bitti"); });
    }


    // dalga 2: dalga 1'in zombilerini kayittaki anlarda koy (is sirasindan bagimsiz cizelge)
    static readonly List<(float t, Action a)> cizelge = new List<(float, Action)>();
    static float cizelgeTaban = -1f;

    static void CizelgeIsle()
    {
        if (cizelgeTaban < 0f) return;
        for (int i = 0; i < cizelge.Count; i++)
        {
            if (Time.time - cizelgeTaban < cizelge[i].t) continue;
            var a = cizelge[i].a;
            cizelge.RemoveAt(i--);
            a();
        }
    }

    static void D2Zamanla()
    {
        cizelgeTaban = t2;
        for (int i = 0; i < d1Zombiler.Count; i++)
        {
            var z = d1Zombiler[i];
            int ii = i;
            cizelge.Add((Mathf.Max(0f, z.t - 0.05f), () =>
            {
                var d = ZombiKoyMutlak(z.p, P0, z.kalip, yemSabit, Mathf.Max(12f, z.can * 0.33f));
                while (d1Liste.Count <= ii) d1Liste.Add(null);
                d1Liste[ii] = d;
                Olay("d2_zombi", ii.ToString());
            }));
        }
    }

    static Dusman D2Hedef(int i)
    {
        var d = i < d1Liste.Count ? d1Liste[i] : null;
        return d != null && !d.OlduMu ? d : EnYakinCanli();
    }

    // ============================================================ 26.11 YENI CEKIMLER (20-26.11 eklentileri, Karantina gece)
    static void Gece()
    {
        if (gm.gunSistemi != null) { gm.gunSistemi.saatDursun = true; gm.gunSistemi.Saat = 23f; }
    }

    // ortam yönetmeninin kendi zamanlayıcıları çekimi bölmesin (helikopter / ufuk / rüzgâr elle tetiklenir)
    static void OrtamErtele()
    {
        var o = OrtamYonetmeni.Aktif;
        if (o == null) { L("OrtamYonetmeni yok"); return; }
        foreach (var ad in new[] { "sonrakiHeli", "sonrakiUfuk", "sonrakiHamle" })
        {
            var f = Alan(typeof(OrtamYonetmeni), ad);
            if (f != null) f.SetValue(o, Time.time + 99999f); else L("alan yok: " + ad);
        }
    }

    static readonly List<Dusman> kume = new List<Dusman>();
    static Vector3 kumeMerkezi;
    static int eskiOldurme = int.MinValue;

    static Dusman Dondur(Dusman d) { if (d != null) d.Durdur(true); return d; }

    static void KumeKur(float mesafe, int adet)
    {
        kume.Clear();
        kumeMerkezi = Navda(fpc.transform.position + IleriYaw(anaYaw) * mesafe);
        Vector2[] k = { new Vector2(0f, 0f), new Vector2(1.5f, 0.7f), new Vector2(-1.4f, 1.0f), new Vector2(0.6f, -1.4f), new Vector2(-1.1f, -1.2f), new Vector2(2.4f, -0.4f) };
        for (int i = 0; i < Mathf.Min(adet, k.Length); i++)
        {
            Vector3 p = Navda(kumeMerkezi + SagYaw(anaYaw) * k[i].x + IleriYaw(anaYaw) * k[i].y);
            kume.Add(Dondur(ZombiKoyMutlak(p, cam.transform.position, Karisik(i), yemHedef)));
        }
        L($"kume {kumeMerkezi} ({kume.Count})");
    }

    static PatlayanVaril Varil(string ad)
    {
        var py = PatlayiciYerlesim.Instance;
        if (py == null) return null;
        foreach (var n in py.Noktalar) if (n.ad == ad) return n.v;
        return null;
    }

    // varile nişan al, keleşle iki atış; tutuşmadıysa ateş al (fitil 1.6 sn)
    static void VarilVur(PatlayanVaril v)
    {
        if (v == null) { L("varil yok"); return; }
        Vector3 c = v.Sinir().center;
        Physics.SyncTransforms();
        NisanKilit(c);
        var s = Silah(0);
        if (Al<int>(s, "kalanMermi") <= 0) SarjorDoldur(0);
        s.AtesEt(); Cagir(s, "AtesSonrasi"); Cagir(s, "GeriTep");
        if (!v.Patladi) v.Hasar(999f, c);
        Olay("varil", v.name);
    }

    static void YeniKarantinaPlani()
    {
        Gece(); OrtamErtele();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 0f);
        Hud(false);
        // 26.11 aksam (yeni_k2): HUD sade; 4. surumde ogretici satir / destek cipi / patlayici isaretleri fragman yazisina biniyordu
        if (mod == "yeni_k2") { hudSade = true; DestekKapat(); }
        pitchEnAz = -30f; pitchEnCok = 25f;
        savunmaKoru = true;
        // A) magnum incelemesi (F): iki tur çevirme, yakalama, tambur gösterme (ses: magnum_cevir)
        Sonra(10, () => { Seg("inceleme_magnum"); SilahSec(2); SarjorDoldur(2); Bak(anaYaw, 4f); });
        Kosulla(25, () => !SilahDegistirme.Suruyor, () => { bool b = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat(); Olay("inceleme", "magnum|" + b); L("magnum inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 120), () => { });
        // B) balta incelemesi: keskin kenar parmak uçlarından geçer
        Sonra(10, () => { Seg("inceleme_balta"); SilahSec(4); });
        Kosulla(25, () => !SilahDegistirme.Suruyor && gm.Balta != null && gm.Balta.silahAktif, () => { bool b = SilahInceleme.Instance.Baslat(); Olay("inceleme", "balta|" + b); L("balta inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 140), () => { });
        // C) patlayıcı FIRSAT: barikat önü varilinin dibinde 4 zombi, keleşle vur, sonra zincir (varil -> tüp)
        Sonra(10, () =>
        {
            Seg("firsat"); Temizle(); SilahSec(0); SarjorDoldur(0); if (hudSade) HudSeviye(1, false); else Hud(true);
            var v = Varil("barikat_onu");
            if (v == null) { L("barikat_onu yok"); return; }
            Vector3 c = v.Sinir().center;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Navda(c + Quaternion.Euler(0f, i * 90f + 20f, 0f) * Vector3.forward * 1.4f);
                Dondur(ZombiKoyMutlak(p, cam.transform.position, Karisik(i), yemHedef));
            }
            BakNokta(() => c + Vector3.up * 0.6f);
        });
        Sonra(45, () => VarilVur(Varil("barikat_onu")));
        Sonra(75, () => { Seg("zincir"); var v = Varil("zincir1_varil"); if (v != null) { Vector3 c = v.Sinir().center; BakNokta(() => c + Vector3.up * 0.4f); } });
        Sonra(30, () => VarilVur(Varil("zincir1_varil")));
        Sonra(100, () => { });
        // D) jeneratör desteği ŞOK: dibinde şarj dolar, gelen zombi vurulunca şok yer
        Sonra(5, () =>
        {
            Seg("sok"); Temizle();
            var n = SavunmaNoktasi.Hepsi.FirstOrDefault(x => x != null);
            if (n == null) { L("jenerator yok"); return; }
            Vector3 c = n.GovdeSiniri.center;
            Vector3 yon = baslangic - c; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Isinla(Navda(new Vector3(c.x, fpc.transform.position.y, c.z) + yon * 2.2f));
            Bak(Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg, 2f);
        });
        Sonra(75, () => { float yaw = fpc.transform.eulerAngles.y; z1 = ZombiKoy(7f, 0.4f, Polis(), yaw); z2 = ZombiKoy(9f, -1.6f, Kadin(), yaw); BakZombi(z1, 'G'); L("sok: destek " + JeneratorDestegi.Etkin); });
        AtesSerisi(0, 20, 6, () => z1, "GGG", 5);
        AtesSerisi(0, 6, 5, () => z2, "GGK", 5);
        Sonra(30, () => { });
        // E) bomba 2.0: pişir (fitil halkası + yörünge), kümeye at; sonra hava patlaması
        Sonra(5, () => { Seg("bomba_pisir"); Temizle(); Isinla(baslangic); Bak(anaYaw, 0f); SilahSec(0); KumeKur(13f, 6); });
        Sonra(20, () => { BakNokta(() => kumeMerkezi + Vector3.up * 0.4f); });
        Sonra(15, () => { BakSabitle(); BombaAtici.TestBasili = true; BombaAtici.Instance.TestBaslat(); Olay("bomba_pisir"); });
        Kosulla(2, EnFazla(() => BombaAtici.Instance.Kurulu, 40), () => L("bomba kurulu " + BombaAtici.Instance.Kurulu));
        for (int i = 0; i < 30; i++) Sonra(1, () =>
        {
            var ba = BombaAtici.Instance;
            if (!ba.Kurulu) return;
            float h = Vector3.Dot(ba.TahminiDusus - kumeMerkezi, IleriYaw(anaYaw));
            if (Mathf.Abs(h) > 0.3f) hedefPitch = Mathf.Clamp(hedefPitch + Mathf.Sign(h) * Mathf.Clamp(Mathf.Abs(h) * 0.5f, 0.2f, 1.2f), -30f, 20f);
        });
        Sonra(2, () => { var ba = BombaAtici.Instance; L($"bomba nisan: dusus kumeye {Vector3.Distance(Vector3.ProjectOnPlane(ba.TahminiDusus - kumeMerkezi, Vector3.up), Vector3.zero):F2} m"); ba.TestFitilIleriSar(0.55f); });
        Sonra(4, () => { BombaAtici.TestBasili = false; Olay("bomba_birak"); });
        Sonra(95, () => { L("kumede olen " + kume.Count(d => d == null || d.OlduMu) + " / " + kume.Count); });
        Sonra(10, () => { Seg("bomba_hava"); Temizle(); Bak(anaYaw, 2f); KumeKur(9f, 5); });
        Sonra(25, () => { BombaAtici.TestBasili = true; BombaAtici.Instance.TestBaslat(); Olay("bomba_hava_bas"); });
        Kosulla(2, EnFazla(() => BombaAtici.Instance.Kurulu, 40), () => { var ba = BombaAtici.Instance; ba.TestFitilIleriSar(Mathf.Max(0f, ba.FitilKalan - 0.6f)); });
        Sonra(4, () => { L("hava: tahmini havada " + BombaAtici.Instance.TahminiHavada); BombaAtici.TestBasili = false; Olay("bomba_hava"); });
        Sonra(80, () => { L("havada olen " + kume.Count(d => d == null || d.OlduMu) + " / " + kume.Count); Seg("son"); });
    }

    static void GecePlani()
    {
        Gece(); OrtamErtele();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, -10f);
        Hud(false);
        pitchEnAz = -75f; pitchEnCok = 20f;
        savunmaKoru = true;
        SilahSec(0);
        Sonra(20, () => SilahGorunur(false));
        // 1) arama helikopteri: 1. çekimde rastgele rota bina arkasından geçti (duvar + gökte nokta). Şimdi rota elle: sokağın ucundan kameraya
        //    doğru 46 m'de; ışıldak önündeki sokağı tarar, 60 m'de oyuncuyu bulup izler, üstünden geçer. Kadraj sokak ile makine arası
        // 2. çekimde kamera helikopteri izleyip gökyüzüne kalktı, kilit 60 m'de (makine kadraj dışındayken) geldi: şimdi kamera sabit,
        // makine 36 m'de 14 m/s; 95 m'de ışıldak oyuncuya kilitlenir (huzme sokağı tarar, sonra kameraya döner ve göz alır)
        Sonra(5, () =>
        {
            Seg("heli");
            Bak(anaYaw, -12f);
            var o = OrtamYonetmeni.Aktif;
            o.HelikopterBaslat(4f);
            var h = Alan(typeof(OrtamYonetmeni), "heli").GetValue(o);
            Vector3 m = baslangic, ileri = IleriYaw(anaYaw), yan = SagYaw(anaYaw);
            Yaz(h, "merkez", m);
            Yaz(h, "yon", -ileri);
            Yaz(h, "yan", Vector3.Cross(Vector3.up, -ileri));
            // 3. çekim: 36 m / 14 m/s'de makine sokak sonundaki binaların arkasından ancak 70 m'de çıktı, parlama küçük kaldı -> 26 m, 10 m/s, 110 m'den
            Yaz(h, "bas", m + ileri * 110f + yan * 3f + Vector3.up * 26f);
            Yaz(h, "bit", m - ileri * 110f + yan * 3f + Vector3.up * 26f);
            Yaz(h, "sure", 220f / 10f);
            Yaz(h, "t0", Time.time);
            Yaz(h, "nisan", m + ileri * 140f);
            Yaz(h, "nisanHiz", Vector3.zero);
            Yaz(h, "kilit", 0);
            Olay("heli");
        });
        Kosulla(5, EnFazla(() => { Vector3 d = OrtamYonetmeni.Aktif.HelikopterKonumu - baslangic; d.y = 0f; return d.magnitude < 85f; }, 420), () =>
        {
            var h = Alan(typeof(OrtamYonetmeni), "heli").GetValue(OrtamYonetmeni.Aktif);
            Yaz(h, "kilit", 1); Yaz(h, "kilitT", Time.time); Yaz(h, "kilitSure", 6f);
            Olay("heli_kilit"); L("helikopter kilit (85 m)");
        });
        // ışık kameraya dönerken kamera da ışığa bakar: mercek parlaması tam açılır
        Sonra(20, () => { donusHizi = 60f; BakNokta(() => OrtamYonetmeni.Aktif.HelikopterKonumu); });
        Sonra(150, () => { donusHizi = 220f; BakSabitle(); L("helikopter: kilit " + OrtamYonetmeni.Aktif.HelikopterKilidi); });
        // 2) lamba başı: sodyum ışığı, cam parlıyor, güveler dönüyor
        Sonra(5, () =>
        {
            Seg("lamba");
            SokakLambasi en = null; float enU = float.MaxValue;
            foreach (var l in Object.FindObjectsOfType<SokakLambasi>())
            {
                if (l.isiklar == null || l.isiklar.Length == 0 || l.isiklar[0] == null || l.isiklar[0].type != LightType.Point) continue;
                float u = Vector3.Distance(baslangic, l.transform.position);
                if (u < enU) { enU = u; en = l; }
            }
            if (en == null) { L("lamba yok"); return; }
            Vector3 lp = en.isiklar[0].transform.position;
            Vector3 yon = baslangic - lp; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Isinla(Navda(new Vector3(lp.x, fpc.transform.position.y, lp.z) + yon * 3.0f));
            BakNokta(() => lp + Vector3.down * 0.25f);
            L($"lamba {en.name} {lp}");
        });
        // ufuk çatışması / rüzgâr hamlesi 1. çekimde karede okunmadı (uzak ışık zayıf, kâğıtlar kadraj dışı): fragmanda yalnız sesleri
        Sonra(110, () => Seg("son"));
    }

    static void Indir(Dusman b, float oran)
    {
        if (b == null) return;
        float h = b.heal - b.MaxCan * oran;
        if (h > 0f) b.EnemyHeal(h);
        L($"boss can %{b.CanOrani * 100f:F0} sersem {b.Sersem}");
    }

    static void SersemPlani()
    {
        Gece(); OrtamErtele();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -20f; pitchEnCok = 16f;
        savunmaKoru = true;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        // 1. çekimde magnum nişan pozu bossun önünü kapattı, boss gecede kara siluetti: kalçadan atış, boss 11 m'de hafif yanda, fener açık
        Sonra(20, () =>
        {
            Seg("boss_gel"); Temizle(); SilahSec(2); SarjorDoldur(2);
            var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) { f.TestPil(1f); f.TestAc(true); }
            z1 = ZombiKoy(11f, 1.3f, Boss(), anaYaw);
            izlenenBoss = z1; sonEvre = -1;
            BakZombi(z1, 'B');
            L("boss " + (z1 != null ? z1.name + " can " + z1.MaxCan.ToString("F0") : "-"));
        });
        Sonra(45, () => { });
        AtesSerisi(2, 5, 3, () => z1, "KKK", 14);
        // çentik: %75'in altına iner -> SERSEMLEDİ sayacı + FIRSAT kartı
        Sonra(10, () => { Seg("sersem"); Indir(z1, 0.74f); Olay("sersem", z1 != null && z1.Sersem ? "1" : "0"); });
        Sonra(8, () => { if (z1 != null) BakZombi(z1, 'B'); });
        AtesSerisi(2, 25, 6, () => z1, "KKKKKK", 16);
        Sonra(40, () => { Seg("son"); L("sersem bitti: sersem " + (z1 != null && z1.Sersem)); });
    }

    static void ArayuzPlani()
    {
        Gece(); OrtamErtele();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        Bak(anaYaw, 0f);
        Hud(true);
        savunmaKoru = true;
        SilahSec(0);
        // görev kartı: ilk dalganın brifing tablosu (DALGA / YANKI / HEDEF)
        Sonra(15, () => { Seg("gorev"); Yaz(gm, "ilkDuyuru", true); Cagir(gm, "LoadStage", 0, 3f, false); gm.StopAllCoroutines(); });
        Sonra(230, () => { });
        // terfi: oyun sonu paneli, yeni rütbe rozeti damga gibi iner (kopyanın tecrübesi sonda geri)
        Sonra(10, () =>
        {
            Seg("terfi");
            var k = Object.FindObjectOfType<DuyuruKarti>(); if (k != null) k.Gizli = true;
            eskiOldurme = PlayerPrefs.HasKey("Toplam_Oldurme") ? PlayerPrefs.GetInt("Toplam_Oldurme") : int.MinValue;
            int zaferPayi = Rutbe.Tecrube - Rekorlar.ToplamOldurme;
            PlayerPrefs.SetInt("Toplam_Oldurme", Mathf.Max(0, 3720 - zaferPayi));
            L($"terfi: tecrube {Rutbe.Tecrube} -> {Rutbe.Ad(Rutbe.Simdiki)}");
            BitisPaneli.Goster(gm, true, 5, 5, 312, 655, 14, Dil.T("EN İYİ SÜRE"), "10:55", false, 82, Dil.F("YENİ RÜTBE: {0}", Rutbe.Ad(Rutbe.Simdiki)));
            Olay("terfi", Rutbe.Ad(Rutbe.Simdiki));
        });
        Sonra(150, () =>
        {
            if (eskiOldurme == int.MinValue) PlayerPrefs.DeleteKey("Toplam_Oldurme"); else PlayerPrefs.SetInt("Toplam_Oldurme", eskiOldurme);
            PlayerPrefs.Save();
            Seg("son");
        });
    }

    // ============================================================ 26.11 aksam: YANKI 7 (Karantina gece, acik sokak)
    // 19.11 yanki6 Sehir'de sutunlu kirmizi cephenin dibinde cekilmisti; kullanici "bazi zombileri binanin icinde oldurmussun" dedi.
    // Simdi Karantina sokaginda: dalga 1 kaydi (oyuncu gozu), sonra AYNI kayit dort aciyla yeniden oynatilir (yan profil = dogus agir cekim /
    // tele = sag-arkadan dar aci / omuz ustu = bolunmus ekranin sag yarisi + sonme / arkadan yan yana = rezonans); sonra kirmizi
    // kayip yanki, mudahale (jeneratore vuran zombi), bossa ates eden yanki.
    // 1. tur: HUD kalabalikti (destek cipi, ipuclari, KAMASTI, patlayici isaretleri), kayip / mudahale cok karanlik, boss cekiminde yanki
    // kadraj kenarinda kesildi. 2. tur: cekim basina HUD seviyesi, destek cipi kapali, kutu isik sutunlari gizli, kayipta sebeke acik.
    // 3. tur: dalga karti 2.39 seridinin altina (capa 0.85), karsi aci yerine tele, kayipta kamera 7 m disi, mudahale sol-arkadan.
    // HUD seviyesi: 0 kapali (sinematik), 1 sade (yalniz geri bildirim katmani: kart, vurgu, hasar sayilari + yanki paneli), 2 tam.
    // Her seviyede jenerator / kutu / varil / boss isaretleri, yildiz hedefleri, ipucu, silah seridi, alt ikmal satiri gizli.
    static bool hudSade;
    static int hudSeviye = 2;
    static bool etiketGizli;
    static readonly Dictionary<Transform, Vector3> gizliOlcek = new Dictionary<Transform, Vector3>();
    static readonly List<string> kokAdlari = new List<string>();
    static HudGorunum hgOnbellek;
    static DuyuruKarti kartIndir;
    static float sutunArama = -1f;

    // 4. tur (27.11): cekim basina ek gizleme: yanki paneli (kayitta fragmanin KAYIT cercevesine biniyordu), seri vurgusu / sayaci
    // (ÇİFTE yazilari aksiyonu ortuyordu), nisangah (ucuncu sahis mudahale planinda)
    static bool panelGizli, vurguGizli, seriGizli, nisangahGizli;
    static void HudSeviye(int s, bool etiketGizle = false, bool panel = false, bool vurgu = false, bool seri = false, bool nisangah = false)
    {
        panelGizli = panel; vurguGizli = vurgu; seriGizli = seri; nisangahGizli = nisangah;
        hudSeviye = s; etiketGizli = etiketGizle;
        foreach (var kv in gizliOlcek) if (kv.Key != null) kv.Key.localScale = kv.Value;
        gizliOlcek.Clear();
        Hud(s > 0);
        Olay("hud_seviye", s.ToString());
    }

    static void Gizle(Transform t)
    {
        if (t == null) return;
        if (!gizliOlcek.ContainsKey(t)) gizliOlcek[t] = t.localScale;
        if (t.localScale != Vector3.zero) t.localScale = Vector3.zero;
    }

    static Transform AlanT(object o, Type tip, string ad)
    {
        if (o == null) return null;
        var f = Alan(tip, ad);
        var c = f != null ? f.GetValue(o) as Component : null;
        return c != null ? c.transform : null;
    }

    static void HudSadeUygula()
    {
        if (!hudSade) return;
        foreach (var ad in new[] { "SavunmaIsaretleri", "DalgaHedefleri", "KutuIsaretleri", "VarilIsaretleri", "BossIsareti", "SilahSeridi", "KritikNabiz", "HasarFlasi" })
        {
            var go = GameObject.Find(ad);
            if (go != null) Gizle(go.transform);
        }
        // dalga karti ekranin en ustunde: fragmanin 2.39 seridi basligini kesiyordu (4. surum gorev karti); cekimde serit altina iner
        if (kartIndir == null) kartIndir = Object.FindObjectOfType<DuyuruKarti>();
        if (kartIndir != null)
        {
            var krt = (RectTransform)kartIndir.transform;
            var capa = new Vector2(0.5f, 0.85f);
            if (krt.anchorMin != capa) { krt.anchorMin = krt.anchorMax = capa; L("dalga karti seridin altina indi"); }
        }
        if (hgOnbellek == null) hgOnbellek = Object.FindObjectOfType<HudGorunum>();
        Gizle(AlanT(hgOnbellek, typeof(HudGorunum), "ikmalYazi"));
        Gizle(AlanT(hgOnbellek, typeof(HudGorunum), "ikmalZemin"));
        var gb = gm != null ? gm.Hud : null;
        Gizle(AlanT(gb, typeof(GeriBildirimHUD), "ipucuKok"));
        if (etiketGizli) Gizle(AlanT(gb, typeof(GeriBildirimHUD), "etiketKatmani"));
        if (vurguGizli) Gizle(AlanT(gb, typeof(GeriBildirimHUD), "vurguKok"));
        if (seriGizli) Gizle(AlanT(gb, typeof(GeriBildirimHUD), "seriKok"));
        if (panelGizli) { var p = GameObject.Find("YankiPaneli"); if (p != null) Gizle(p.transform); }
        if (nisangahGizli) { var c = GameObject.Find("Crosshair"); if (c != null) Gizle(c.transform); }
        if (hudSeviye == 1 && gm != null && gm.EnemyCounter != null)
        {
            var kok = gm.EnemyCounter.canvas.rootCanvas.transform;
            for (int i = 0; i < kok.childCount; i++)
            {
                var c = kok.GetChild(i);
                string n = c.name;
                if (!kokAdlari.Contains(n)) { kokAdlari.Add(n); L("hud koku: " + n); }
                bool kalsin = n.StartsWith("GeriBildirim") || n.StartsWith("Yanki") || n.Contains("Crosshair") || n.Contains("Nisan") || n.Contains("Imlec") || n.Contains("Arti");
                if (!kalsin) Gizle(c);
            }
        }
        // kutularin isik sutunlari (yesil / mavi) kadraja dikilmesin
        if (Time.unscaledTime >= sutunArama)
        {
            sutunArama = Time.unscaledTime + 0.25f;
            foreach (var kg in Object.FindObjectsOfType<KutuGorseli>())
            {
                var s = kg.transform.Find("IsikSutunu");
                if (s != null && s.gameObject.activeSelf) s.gameObject.SetActive(false);
            }
        }
    }

    // 27.11: ikmal kutulari dogus noktasina dusuyordu (3. turda yanki cephane sandiginin icinde dogdu; oyuncu tetikten gecebildigi icin
    // kayitta fark edilmedi): ureticiler durur, sahadakiler silinir
    static void KutulariKaldir()
    {
        foreach (var mb in new MonoBehaviour[] { gm.AmmoBox, gm.HealthBox, gm.GranateBoxSpawner })
            if (mb != null) { mb.StopAllCoroutines(); mb.enabled = false; }
        int n = 0;
        foreach (var kg in Object.FindObjectsOfType<KutuGorseli>()) { Object.Destroy(kg.gameObject); n++; }
        if (n > 0) L("kutu silindi: " + n);
    }

    // jenerator destegi: cip (alt orta) ve sok efektleri cekimi bolmesin
    static void DestekKapat()
    {
        foreach (var jd in Object.FindObjectsOfType<JeneratorDestegi>())
        {
            var f = Alan(typeof(JeneratorDestegi), "grup");
            var g = f != null ? f.GetValue(jd) as CanvasGroup : null;
            if (g != null) g.alpha = 0f;
            jd.enabled = false;
        }
    }

    static float ArgF(string ad, float vars) { var s = Arg(ad); return s != null ? float.Parse(s, IC) : vars; }

    static YankiProtokolu.Kayit Kayit0()
    {
        var f = typeof(YankiProtokolu).GetField("kayitlar", SO);
        var d = f != null ? f.GetValue(null) as Dictionary<int, YankiProtokolu.Kayit> : null;
        return d != null && d.TryGetValue(0, out var k) ? k : null;
    }

    static YankiProtokolu.Kayit kayit1;

    static void YankiKaldir()
    {
        if (yanki != null) { Object.Destroy(yanki.gameObject); yanki = null; }
    }

    // ayni kaydi yeniden oynat: dalga 1'in zombileri kayittaki anlarda ayni yerlerde (D2Zamanla), yanki dogar
    static void Oynat(string ad, bool agir)
    {
        KutulariKaldir();
        Temizle();
        cizelge.Clear();
        d1Liste.Clear();
        YankiKaldir();
        if (kayit1 == null) { L("kayit yok: " + ad); return; }
        t2 = Time.time;
        if (agir) Yavas(0.35f);
        yanki = Yanki.Olustur(kayit1, gm);
        YankiListeyeEkle(yanki);
        Olay("oynat_bas_" + ad, F(Time.time));
        Seg("oynat_" + ad);
        D2Zamanla();
        L($"oynat {ad}: yanki {yanki.transform.position} oyuncu {fpc.transform.position} mesafe {Vector3.Distance(yanki.transform.position, fpc.transform.position):F1}");
    }

    static string YankiDurum() => yanki != null ? $"isabet {yanki.Isabet} oldurme {yanki.Oldurme} rezonans {yanki.Rezonans} aktif {yanki.Aktif}" : "yanki yok";

    static void Yanki7Plani()
    {
        Gece(); OrtamErtele();
        yp = gm.GetComponent<YankiProtokolu>();
        if (yp == null) { L("YankiProtokolu yok"); Bitir(4); return; }
        // oyunun kendi anlatim kartlari (sag ust, uzun maddeler) fragmanda kalabalik; ilk duyuru (GOREV + kontroller) da istenmiyor
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true;
        hudSade = true;
        DestekKapat();
        KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        P0 = Navda(baslangic + ileri * ArgF("-tcPay", 0f) + sag * ArgF("-tcYan", 0f));
        Isinla(P0);
        fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f);
        Bak(anaYaw, 0f);
        // kart + kayit: sag ustteki yanki paneli, seri vurgusu / sayaci ve olum etiketleri gizli (fragman KAYIT cercevesini kendi ciziyor)
        HudSeviye(1, true, panel: true, vurgu: true, seri: true);
        pitchEnAz = -14f; pitchEnCok = 14f;
        yemSabit = new GameObject("YankiYem");
        yemSabit.transform.position = P0 + ileri * 1.5f;
        Vector3 goz0 = P0 + Vector3.up * 1.5f;
        L($"baslangic {baslangic} P0 {P0} yaw {anaYaw:F0} | sol {Isin(goz0, anaYaw - 90f):F1} sag {Isin(goz0, anaYaw + 90f):F1} on {Isin(goz0, anaYaw, 90f):F1} arka {Isin(goz0, anaYaw + 180f):F1}");
        foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null) L($"jenerator {sn.name} {sn.transform.position} uzak {Vector3.Distance(sn.transform.position, P0):F1}");
        for (int i = 0; i < gm.EnemyAttackPoint.Length; i++) if (gm.EnemyAttackPoint[i] != null) L($"saldiri noktasi {i} {gm.EnemyAttackPoint[i].transform.position}");
        const float CAN1 = 55f;

        // 1) dalga 1 karti: oyunun kendi brifingi (YANKI · BU DALGA KAYDEDILIYOR · SONRAKI DALGADA YANINDA)
        Sonra(20, () =>
        {
            Seg("kart1");
            SilahSec(0); SarjorDoldur(0);
            Fener(true);
            Cagir(gm, "LoadStage", 0, 2.5f, false);
            gm.StopAllCoroutines();
        });

        // 2) KAYIT: dalga 1, oyuncu gozu (sag ustte YANKI PROTOKOLU · KAYIT; KAMASTI etiketleri gizli)
        Sonra(95, () =>
        {
            Seg("kayit");
            t1 = Time.time;
            yp.DalgaBaslat();
            Olay("kayit_bas", F(Time.time));
            D1Zombi(14f, -1.2f, Kadin(), CAN1);
            D1Zombi(16f, 1.8f, Izci(), CAN1);
            D1Zombi(18.5f, -2.8f, Parazit(), CAN1);
        });
        Zamanla(() => t1, 0.5f, () => { Yuru(false, 1f, 0f); BakZombi(D1(0), 'G'); });
        Zamanla(() => t1, 1.15f, () => Dur());
        Zamanla(() => t1, 1.4f, () => AtesSerisi(0, 0, 3, () => D1(0), "GGK"));
        Zamanla(() => t1, 2.0f, () => { if (D1(1) != null && !D1(1).OlduMu) BakZombi(D1(1), 'K'); AtesSerisi(0, 6, 2, () => D1(1), "KK"); });
        Zamanla(() => t1, 2.7f, () => { if (D1(2) != null && !D1(2).OlduMu) BakZombi(D1(2), 'G'); AtesSerisi(0, 6, 2, () => D1(2), "GK"); });
        Zamanla(() => t1, 3.1f, () => { D1Zombi(15f, 3.0f, Izci(), CAN1); D1Zombi(17f, 0.6f, Kadin(), CAN1); D1Zombi(19.5f, -2.0f, Parazit(), CAN1); });
        Zamanla(() => t1, 3.6f, () => { Yuru(false, -0.7f, 0.7f); Bak(anaYaw + 6f, 0f); });
        Zamanla(() => t1, 4.1f, () => { Dur(); if (D1(3) != null) BakZombi(D1(3), 'G'); });
        Zamanla(() => t1, 4.7f, () => AtesSerisi(0, 0, 3, () => D1(3), "GGK"));
        Zamanla(() => t1, 5.4f, () => { if (D1(4) != null && !D1(4).OlduMu) BakZombi(D1(4), 'K'); AtesSerisi(0, 6, 2, () => D1(4), "GK"); });
        Zamanla(() => t1, 6.1f, () => { if (D1(5) != null && !D1(5).OlduMu) BakZombi(D1(5), 'K'); AtesSerisi(0, 6, 2, () => D1(5), "KK"); });
        Zamanla(() => t1, 6.9f, () => Bak(anaYaw, 0f));
        Zamanla(() => t1, 7.2f, () => AtesSerisi(0, 0, 4, () => EnYakinCanli(), "GK"));
        Zamanla(() => t1, 8.6f, () =>
        {
            Seg("kayit_son");
            L($"dalga 1 bitti: {d1Zombiler.Count} zombi, kayit {(Time.time - t1):F1} sn, canli {d1Liste.Count(d => d != null && !d.OlduMu)}");
        });
        // 4. tur: dalga karti "0:09 KAYIT" diyordu (gercek bir dalga icin inandirici degil): kayit bos sokakta ~55 sn daha surer (10x hizli)
        Sonra(5, () => { Seg("kayit_bekle"); Dur(); Bak(anaYaw, 0f); Yavas(ArgF("-tcBekleHiz", 10f)); });
        Sonra((int)ArgF("-tcBekleKare", 165f), () => { Yavas(1f); L($"bekleme bitti: kayit {(Time.time - t1):F1} sn"); });

        // 3) dalga 2 karti: oyunun kendi dalga gecisi (kayit kapanir; YANKI · ONCEKI DALGADAKI SEN YANINDA · sure · isabet)
        Sonra(5, () =>
        {
            Seg("kart2");
            Temizle(); Dur();
            Bak(anaYaw, 0f);
            HudSeviye(1, true);
            Cagir(gm, "LoadStage", 1, 2.5f, true);
            gm.StopAllCoroutines();
            kayit1 = Kayit0();
            L("dalga 2: " + yp.SonOzet + " | kayit " + (kayit1 != null ? kayit1.kareler.Count + " kare, " + kayit1.atislar.Count + " atis, " + kayit1.IsabetliAtis + " isabet, " + kayit1.Sure.ToString("F1") + " sn" : "YOK"));
        });

        // 4) cekim A: yan profil (sol-on, tele, HUD ve silah gizli): dogus agir cekim
        Sonra(110, () =>
        {
            Seg("profil_hazir");
            HudSeviye(0);
            Fov(ArgF("-tcProfilFov", 40f)); SilahGorunur(false);
            Vector3 bak = P0 + ileri * 6f + Vector3.up * 1.2f;
            Vector3 g = GozYeri(P0, anaYaw - ArgF("-tcProfilAci", 55f), ArgF("-tcProfilUzak", 9.5f), bak);
            Isinla(g);
            BakNokta(() => P0 + ileri * 1.2f + Vector3.up * 1.1f);
            L($"profil yeri {g} P0 uzak {Vector3.Distance(g, P0):F1}");
        });
        Sonra(20, () => Oynat("profil", true));
        Zamanla(() => t2, 0.9f, () => Yavas(1f));
        Zamanla(() => t2, 1.6f, () => BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 10f + Vector3.up * 1.2f, 0.25f) : P0 + ileri * 6f));
        Zamanla(() => t2, 4.5f, () => L("profil bitti: " + YankiDurum()));

        // 5) cekim B: tele (sag-arka 9 m, dar aci): yanki buyuk, arkasinda sokaktan gelen zombiler sikisir (2. turdaki karsi aci zayifti:
        //    yanki kucuk kaldi, onde jenerator baskindi)
        Sonra(5, () =>
        {
            Seg("tele_hazir");
            Temizle(); YankiKaldir();
            HudSeviye(0);
            Fov(ArgF("-tcTeleFov", 30f)); SilahGorunur(false);
            Vector3 bakilan = P0 + ileri * 8f + Vector3.up * 1.3f;
            Vector3 g = GozYeri(P0, anaYaw + ArgF("-tcTeleAci", 158f), ArgF("-tcTeleUzak", 9f), bakilan);
            Isinla(g);
            BakNokta(() => P0 + ileri * 3f + Vector3.up * 1.25f);
            L($"tele yeri {g} P0 uzak {Vector3.Distance(g, P0):F1}");
        });
        Sonra(20, () => Oynat("tele", false));
        Zamanla(() => t2, 0.3f, () => BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 12f + Vector3.up * 1.1f, 0.3f) : P0 + ileri * 6f));
        Zamanla(() => t2, 9.0f, () => L("tele bitti: " + YankiDurum()));

        // 6) cekim C: omuz ustu (arka-sol 8.5 m; bolunmus ekranin sag yarisi; HUD ve silah gizli), kayit bitince sonme
        Sonra(5, () =>
        {
            Seg("omuz_hazir");
            Temizle(); YankiKaldir();
            HudSeviye(0); Fov(-1f); SilahGorunur(false);
            Vector3 bakilan = P0 + ileri * 7f + Vector3.up * 1.4f;
            Vector3 g = GozYeri(P0, anaYaw + 215f, 8.5f, bakilan);
            Isinla(g);
            BakNokta(() => P0 + ileri * 6f + Vector3.up * 1.2f);
            L($"omuz yeri {g}");
        });
        Sonra(30, () => Oynat("omuz", false));
        Zamanla(() => t2, 0.3f, () => BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 12f + Vector3.up * 1.2f, 0.4f) : P0 + ileri * 8f));
        Kosulla(10, EnFazla(() => yanki == null || !yanki.Aktif, 420), () =>
        {
            Seg("sonme");
            L("omuz: kayit bitti " + YankiDurum());
            Vector3 son = yanki != null ? yanki.transform.position : P0;
            BakNokta(() => son + Vector3.up * 1.1f);
        });
        Sonra(75, () => { });

        // 7) cekim D: arkadan yan yana (oyuncu yankinin 4.6 m arkasinda, 1.3 m saginda: rezonans, ikisi birlikte ates; fener kapali: KAMASTI yok)
        Sonra(5, () =>
        {
            Seg("yanyana_hazir");
            Temizle(); YankiKaldir();
            // 3. turda REZONANS, ZIRH, KAFADAN, hasar ve ÇİFTE yazilari ortada ust uste yigildi: olum etiketleri ve seri gizli, REZONANS bandi kalir
            HudSeviye(1, true, seri: true); Fov(-1f); SilahGorunur(true);
            Fener(false);
            SilahSec(0); SarjorDoldur(0);
            Isinla(Navda(P0 + sag * ArgF("-tcYanSag", 1.3f) - ileri * ArgF("-tcYanArka", 4.6f)));
            Bak(anaYaw - 9f, 0f);
        });
        Sonra(25, () => Oynat("yanyana", false));
        Zamanla(() => t2, 0.6f, () =>
        {
            Vector3 o = fpc.transform.position;
            z1 = ZombiKoyMutlak(Navda(o + ileri * 16f - sag * 1.0f), o, Polis(), yemSabit, 60f);
            z2 = ZombiKoyMutlak(Navda(o + ileri * 18.5f - sag * 2.4f), o, Kadin(), yemSabit, 60f);
        });
        Zamanla(() => t2, 2.4f, () => BakZombi(z1, 'G'));
        Zamanla(() => t2, 2.8f, () => AtesSerisi(0, 0, 4, () => z1, "GGKK"));
        Zamanla(() => t2, 3.9f, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'G'); AtesSerisi(0, 4, 4, () => z2, "GKGK"); });
        Zamanla(() => t2, 5.3f, () => Bak(anaYaw - 9f, 0f));
        Zamanla(() => t2, 5.8f, () => AtesSerisi(0, 0, 6, () => EnYakinCanli(), "GK"));
        Zamanla(() => t2, 8.6f, () => L("yanyana bitti: " + YankiDurum()));

        // 8) kayip yanki (kirmizi): sebeke acik (1. turda karartmada hicbir sey okunmadi), fener, kamera yakin; kaybedilen deneme savasir
        Sonra(5, () =>
        {
            Seg("kayip");
            Temizle(); YankiKaldir();
            HudSeviye(0);
            Fener(true);
            Vector3 a = P0;
            Vector3 b = Navda(a + ileri * 3.2f);
            var atis = new List<float>();
            for (float t = 1.6f; t < 7.5f; t += 0.42f) atis.Add(t);
            var k = SentetikKayit(0, true, a, b, anaYaw, 9f, 0.8f, 5.5f, atis, t => ileri, 40f);
            yanki = Yanki.Olustur(k, gm);
            YankiListeyeEkle(yanki);
            Olay("yanki_dogus", "kayip");
            // 3. turda bir zombi kirmizi yankinin icine yurudu (hedefleri yankinin yolundaydi): canlari dusuk, yankiya varmadan duserler
            for (int i = 0; i < 4; i++) ZombiKoyMutlak(Navda(a + ileri * (14f + i * 1.8f) + sag * (-2.0f + i * 1.4f)), a, Sivil(i), yemSabit, 20f);
            // 2. turda kamera 6.5 m'deydi: rezonansa girdi, kirmizi yanki beyaza caldi -> 7 m disi + dar aci
            Vector3 g = GozYeri(a, anaYaw + 205f, ArgF("-tcKayipUzak", 8.6f), a + ileri * 6f + Vector3.up * 1.2f);
            if (Vector3.Distance(g, a) < 7.6f) g = Navda(a + IleriYaw(anaYaw + 200f) * 8.6f);
            Isinla(g);
            Fov(ArgF("-tcKayipFov", 36f)); SilahGorunur(false);
            BakNokta(() => (yanki != null ? yanki.transform.position : a) + ileri * 2.5f + Vector3.up * 1.2f);
            L($"kayip yeri {g}");
        });
        Sonra(240, () => L("kayip bitti: " + YankiDurum()));

        // 9) mudahale: kamera cikmaz sokak tarafinda sokaga bakar; zombi A jeneratorune vurur, B'nin saginda duran yanki ona doner
        Sonra(5, () =>
        {
            Seg("mudahale");
            Temizle(); YankiKaldir(); KutulariKaldir();
            // 3. turda saldiran zombi kadrajin sol kenarinin disindaydi: kamera cikmaz sokagin sol-arkasinda (yankiya 7 m'den uzak, rezonans yok),
            // jenerator, zombi ve yanki ayni karede; ucuncu sahis planda nisangah gizli
            HudSeviye(1, false, seri: true, nisangah: true);
            Fener(true);
            Fov(ArgF("-tcMudFov", 42f)); SilahGorunur(false);
            var ap = gm.EnemyAttackPoint[0];
            Vector3 apP = ap.transform.position;
            Vector3 ya = Navda(P0 + sag * 3.5f + ileri * 3.0f);
            float yYaw = Mathf.Atan2(apP.x - ya.x, apP.z - ya.z) * Mathf.Rad2Deg;
            var k = SentetikKayit(2, false, ya, ya + sag * 0.01f, yYaw, 16f, 0f, 1f, new float[0], t => (apP - ya).normalized, 30f);
            yanki = Yanki.Olustur(k, gm);
            YankiListeyeEkle(yanki);
            Olay("yanki_dogus", "mudahale");
            // 2. turda kamera P0'in hemen arkasindaydi: yanki kadrajin sagindan tasti, zombi kutunun arkasinda kaldi -> sol-arkadan, ikisi de icerde
            Vector3 g = Navda(P0 - ileri * ArgF("-tcMudArka", 6.5f) - sag * ArgF("-tcMudSol", 6f));
            Isinla(g);
            Vector3 zp = Navda(apP + ileri * 1.6f - sag * 0.6f);
            z1 = ZombiKoyMutlak(zp, apP, Kadin(), ap.gameObject, 90f);
            BakNokta(() => Vector3.Lerp(z1 != null && !z1.OlduMu ? z1.transform.position + Vector3.up * 1.1f : apP + Vector3.up * 1.0f,
                                        yanki != null ? yanki.transform.position + Vector3.up * 1.2f : apP, 0.5f));
            L($"mudahale: ap {apP} yanki {ya} oyuncu {g} zombi {zp} acik {Acik(ya + Vector3.up * 1.5f, zp + Vector3.up * 1.1f)}");
        });
        Kosulla(10, () => yanki == null || yanki.Mudahalede, () => { Olay("mudahale_bas"); L("mudahale basladi: " + (yanki != null && yanki.Mudahalede) + " zombi vuruyor " + (z1 != null && z1.VuruyorMu)); });
        Sonra(110, () => L("mudahale bitti: " + YankiDurum()));

        BossCekimi(ileri, sag);
    }

    // 27.11 (yanki7boss): bossun kukremesi (kollar yana acik, T-poz gibi) ve nisan kilidinin atis basi kamera ziplamalari fragmani bozdu:
    // kukreme kapali, oyuncu kilitsiz (yumusak takip) ates eder. -tcMod yanki7boss yalniz bu cekimi alir.
    static void Yanki7BossPlani()
    {
        Gece(); OrtamErtele();
        yp = gm.GetComponent<YankiProtokolu>();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        P0 = Navda(baslangic);
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        pitchEnAz = -14f; pitchEnCok = 14f;
        yemSabit = new GameObject("YankiYem"); yemSabit.transform.position = P0 + IleriYaw(anaYaw) * 1.5f;
        BossCekimi(IleriYaw(anaYaw), SagYaw(anaYaw));
    }

    static void BossCekimi(Vector3 ileri, Vector3 sag)
    {
        bool yeni = mod == "yanki7boss";
        // 10) boss: yanki solda-onde kadrajin icinde (7 m disinda: mavi kalsin), kayittaki isabetli atislar bossa; oyuncu da ates eder, fener
        Sonra(5, () =>
        {
            Seg("boss_hazir");
            Temizle(); YankiKaldir();
            HudSeviye(0);
            Isinla(P0); Bak(anaYaw - 4f, 0f);
            Fov(-1f); SilahGorunur(true);
            int son = gm.Stages.Length - 1;
            Cagir(gm, "LoadStage", son, 0.5f, false);
            Yaz(gm, "currentStageIndex", son);
            gm.StopAllCoroutines();
            Fener(true);
        });
        Sonra(20, () =>
        {
            Seg("boss_yanki");
            SilahSec(0); SarjorDoldur(0);
            int son = gm.Stages.Length - 1;
            z1 = ZombiKoy(ArgF("-tcBossUzak", 12f), 1.0f, Boss(), anaYaw, 3000f);
            izlenenBoss = z1; sonEvre = -1;
            Vector3 a = Navda(P0 - sag * ArgF("-tcBossYanSol", 2.0f) + ileri * ArgF("-tcBossYanOn", 7.5f));
            Vector3 b = Navda(a + ileri * 0.6f);
            var atis = new List<float>();
            for (float t = 1.0f; t < 14f; t += 0.9f) for (int i = 0; i < 3; i++) atis.Add(t + i * 0.12f);
            var k = SentetikKayit(son - 1, false, a, b, anaYaw, 16f, 2f, 5f, atis, t => ileri, 14f);
            yanki = Yanki.Olustur(k, gm);
            YankiListeyeEkle(yanki);
            Olay("yanki_dogus", "boss");
            BakNokta(() => z1 != null && !z1.OlduMu ? Vector3.Lerp(Nokta(z1, 'G'), yanki != null ? yanki.transform.position + Vector3.up * 1.3f : P0, 0.35f) : P0 + ileri * 8f);
            L($"boss yankisi {a} -> {b}, oyuncu uzak {Vector3.Distance(a, P0):F1}");
        });
        if (yeni)
        {
            // kukreme yok; kamera bossla yanki arasinda yumusak kalir, oyuncu kilitsiz ates eder (yalniz silahin kendi tepmesi)
            Sonra(2, () => { var kk = z1 != null ? z1.GetComponent<BossKukremesi>() : null; if (kk != null) kk.enabled = false; L("kukreme kapali: " + (kk != null)); });
            Sonra(40, () => { if (z1 != null) BakNokta(() => z1 != null && !z1.OlduMu ? Vector3.Lerp(Nokta(z1, 'G'), yanki != null ? yanki.transform.position + Vector3.up * 1.3f : P0, 0.22f) : P0 + ileri * 8f); });
            for (int i = 0; i < 14; i++) Sonra(i == 0 ? 6 : 7, () =>
            {
                var s = Silah(0);
                if (!s.atesEdebilirMi || !s.silahAktif) return;
                if (Al<int>(s, "kalanMermi") <= 0) SarjorDoldur(0);
                s.AtesEt(); Cagir(s, "AtesSonrasi"); Cagir(s, "GeriTep");
            });
            Sonra(20, () => { Seg("son"); L("yanki7boss bitti: " + YankiDurum()); });
            return;
        }
        Sonra(45, () => { if (z1 != null) BakNokta(() => z1 != null && !z1.OlduMu ? Vector3.Lerp(Nokta(z1, 'G'), yanki != null ? yanki.transform.position + Vector3.up * 1.3f : P0, 0.2f) : P0 + ileri * 8f); });
        AtesSerisi(0, 5, 12, () => z1, "GKK");
        Sonra(30, () => { Seg("son"); L("yanki7 bitti: " + YankiDurum()); });
    }
    // ============================================================ 30.11 FRAGMAN 7: SINEMATIK KAMERA
    // Oyuncu kontrolcusu ve karakter kontrolcusu kapanir: kamera kokunun yuksekligi, dolly (a -> b), dar aci; egim (pitch) kamera hedefine
    // elle yazilir (FirstPersonController.CameraRotation calismaz). Eski cekimlerde kamera hep goz hizasinda ve sabitti.
    static bool sinema;
    static Vector3 dollyA, dollyB, hedefKonumVarsayilan;
    static float dollyT0 = -1f, dollySure = 1f;
    static bool hedefKonumAlindi;

    static void Sinema(bool ac)
    {
        if (sinema == ac) return;
        sinema = ac;
        var cc = fpc.GetComponent<CharacterController>();
        var kt = fpc.CinemachineCameraTarget.transform;
        if (ac)
        {
            if (!hedefKonumAlindi) { hedefKonumVarsayilan = kt.localPosition; hedefKonumAlindi = true; }
            Dur();
            fpc.enabled = false; cc.enabled = false;
        }
        else
        {
            dollyT0 = -1f;
            kt.localPosition = hedefKonumVarsayilan;
            kt.localRotation = Quaternion.identity;
            cc.enabled = true; fpc.enabled = true;
            Fov(-1f);
        }
        Olay("sinema", ac ? "ac" : "kapa");
        L("sinema " + (ac ? "acik" : "kapali") + " kamera koku " + kt.localPosition);
    }

    // kamera kokunun yerden yuksekligi (oyuncu koku ayakta)
    static void KameraYukseklik(float h)
    {
        // oyuncu koku olcekli olabilir (kamera koku yerel 2.18 = ~1.5 m): metre cinsinden
        var kt = fpc.CinemachineCameraTarget.transform;
        float olcek = Mathf.Max(0.01f, Mathf.Abs(fpc.transform.lossyScale.y));
        kt.localPosition = new Vector3(hedefKonumVarsayilan.x, h / olcek, hedefKonumVarsayilan.z);
    }

    static void Dolly(Vector3 a, Vector3 b, float sure)
    {
        dollyA = a; dollyB = b; dollySure = Mathf.Max(0.01f, sure); dollyT0 = Time.time;
        fpc.transform.position = a;
        Physics.SyncTransforms();
    }

    static void SinemaGuncelle()
    {
        if (!sinema || fpc == null) return;
        if (dollyT0 >= 0f)
        {
            float u = Mathf.Clamp01((Time.time - dollyT0) / dollySure);
            u = u * u * (3f - 2f * u);
            fpc.transform.position = Vector3.Lerp(dollyA, dollyB, u);
        }
        float pitch = Al<float>(fpc, "_cinemachineTargetPitch");
        fpc.CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // zombi oldugu yerde kameraya hamle eder (vurus animasyonu dogrudan)
    static void Saldir(Dusman z)
    {
        if (z == null || z.OlduMu) return;
        z.Durdur(true);
        var an = z.GetComponentInChildren<Animator>();
        if (an != null) { an.speed = 1.1f; an.CrossFadeInFixedTime("Saldiri", 0.1f, 0, 0f); }
        Olay("saldiri", z.name.Replace("(Clone)", ""));
    }

    static Vector3 ZeminY(Vector3 p) => Navda(p);

    // ------------------------------------------------------------ sinema8: Karantina gece, bes sinematik plan
    static void Sinema8Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        HudSeviye(0);
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        P0 = Navda(baslangic + ileri * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        pitchEnAz = -45f; pitchEnCok = 45f;
        yemHedef.transform.position = P0 + ileri * 0.5f;
        SilahSec(0);
        L($"sinema8 P0 {P0} yaw {anaYaw:F0} on {Isin(P0 + Vector3.up * 1.5f, anaYaw, 90f):F0} m");
        Sonra(12, () => SilahGorunur(false));
        // 1) sokak: bos sokakta yavas ilerleyen alcak kamera; uzakta siluetler lambanin altina girer
        Sonra(5, () =>
        {
            Seg("sokak_dolly");
            Sinema(true); KameraYukseklik(1.2f); Fov(ArgF("-tcDollyFov", 46f));
            Bak(anaYaw, 1.5f);
            Dolly(P0 - ileri * 1.0f, P0 + ileri * 5.5f, 8f);
        });
        Sonra(60, () => { for (int i = 0; i < 5; i++) ZombiKoyMutlak(Navda(P0 + ileri * (26f + (i % 3) * 3f) + sag * (-4f + i * 2f)), P0, i == 2 ? Parazit() : Sivil(i), yemHedef); Olay("siluet_dogdu"); });
        Sonra(175, () => { });
        // 2) siluet: yere yakin kamera, kalabalik lambanin altindan gelir
        Sonra(5, () =>
        {
            Seg("siluet"); Temizle();
            Dolly(P0, P0 + ileri * 0.3f, 5f); KameraYukseklik(0.5f); Fov(40f); Bak(anaYaw, -5f);
            for (int i = 0; i < 8; i++) ZombiKoyMutlak(Navda(P0 + ileri * (14f + (i % 4) * 2.6f + (i / 4) * 3.2f) + sag * (-4f + i * 1.15f)), P0, i % 3 == 0 ? Parazit() : Sivil(i), yemHedef);
        });
        Sonra(140, () => { });
        // 3) fener: sebeke cokuk, fener suzerek yuzu bulur, zombi kameraya hamle eder
        Sonra(5, () =>
        {
            Seg("fener_hazir"); Temizle();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            Dolly(P0, P0, 1f); KameraYukseklik(ArgF("-tcFenerYuk", 1.95f)); Fov(50f);
            Bak(anaYaw - 42f, 6f);
            z1 = Dondur(ZombiKoyMutlak(Navda(P0 + ileri * ArgF("-tcFenerUzak", 3.3f) + sag * 0.35f), P0, Kadin(), yemHedef));
            Fener(true);
        });
        Sonra(22, () => { Seg("fener_yuz"); donusHizi = 80f; if (z1 != null) BakZombi(z1, 'K'); });
        Sonra(38, () => Saldir(z1));
        Sonra(16, () => Yavas(0.45f));
        Sonra(34, () => { Yavas(1f); donusHizi = 220f; Fener(false); if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false); });
        // 4) jenerator yakin plan: alcak kamera, zombi vurur, kivilcim
        Sonra(5, () =>
        {
            Seg("jen_yakin"); Temizle();
            var ap = gm.EnemyAttackPoint[0]; Vector3 apP = ap.transform.position;
            Vector3 g = GozYeri(apP, anaYaw + ArgF("-tcJenAci", 135f), ArgF("-tcJenUzak", 4.8f), apP + Vector3.up * 1.0f);
            Vector3 yon = apP - g; yon.y = 0f; yon.Normalize();
            Dolly(g, g + yon * 0.7f, 6f); KameraYukseklik(ArgF("-tcJenYuk", 1.35f)); Fov(40f);
            BakNokta(() => apP + Vector3.up * 1.0f);
            Vector3 dik = Vector3.Cross(Vector3.up, yon);
            Vector3 zp = Navda(apP + dik * 7f + yon * -0.5f);
            if (!Acik(g + Vector3.up * 1.3f, zp + Vector3.up * 1.2f)) zp = Navda(apP - dik * 7f + yon * -0.5f);
            z1 = ZombiKoyMutlak(zp, apP, Polis(), ap.gameObject, 600f);
            L($"jen yakin: kamera {g} zombi {zp} ap {apP}");
        });
        Sonra(165, () => { });
        // 5) suru kosusu: yere yakin genis aci, 18 zombi ustune kosar, yaklasinca agir cekim
        Sonra(5, () =>
        {
            Seg("suru_kosu"); Temizle();
            Isinla(P0);
            Dolly(P0, P0, 1f); KameraYukseklik(0.55f); Fov(58f); Bak(anaYaw, -7f);
            yemHedef.transform.position = P0 + ileri * 0.4f;
            for (int i = 0; i < 18; i++)
                ZombiKoyMutlak(Navda(P0 + ileri * (19f + (i % 6) * 2.2f + (i / 6) * 2.8f) + sag * (-5f + (i % 6) * 2f + (i / 6) * 0.7f)), P0, i % 2 == 0 ? Parazit() : Sivil(i), yemHedef);
        });
        Kosulla(10, EnFazla(() => Dusman.Hepsi.Any(d => d != null && !d.OlduMu && Vector3.Distance(d.transform.position, P0) < 4.2f), 420), () => { Yavas(0.3f); Olay("suru_yavas"); });
        Sonra(75, () => { Yavas(1f); Seg("son"); Sinema(false); L("sinema8 bitti"); });
    }

    // ------------------------------------------------------------ yanki8: dalga 1 kaydi (yanki7 ile ayni), sonra iki yeni aci
    // Rezonans 7 m sabit: kamera (oyuncu) yankiya 7 m'den yakin olursa yanki beyazlar. Yakin plan dar aciyla (tele) alinir.
    static void Yanki8Plani()
    {
        Gece(); OrtamErtele();
        yp = gm.GetComponent<YankiProtokolu>();
        if (yp == null) { L("YankiProtokolu yok"); Bitir(4); return; }
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        P0 = Navda(baslangic + ileri * ArgF("-tcPay", 2f) + sag * ArgF("-tcYan", 0f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        HudSeviye(1, true, panel: true, vurgu: true, seri: true);
        pitchEnAz = -45f; pitchEnCok = 45f;
        yemSabit = new GameObject("YankiYem"); yemSabit.transform.position = P0 + ileri * 1.5f;
        const float CAN1 = 55f;
        Sonra(20, () => { Seg("kart1"); SilahSec(0); SarjorDoldur(0); Fener(true); Cagir(gm, "LoadStage", 0, 2.5f, false); gm.StopAllCoroutines(); });
        Sonra(95, () =>
        {
            Seg("kayit"); t1 = Time.time; yp.DalgaBaslat(); Olay("kayit_bas", F(Time.time));
            D1Zombi(14f, -1.2f, Kadin(), CAN1); D1Zombi(16f, 1.8f, Izci(), CAN1); D1Zombi(18.5f, -2.8f, Parazit(), CAN1);
        });
        Zamanla(() => t1, 0.5f, () => { Yuru(false, 1f, 0f); BakZombi(D1(0), 'G'); });
        Zamanla(() => t1, 1.15f, () => Dur());
        Zamanla(() => t1, 1.4f, () => AtesSerisi(0, 0, 3, () => D1(0), "GGK"));
        Zamanla(() => t1, 2.0f, () => { if (D1(1) != null && !D1(1).OlduMu) BakZombi(D1(1), 'K'); AtesSerisi(0, 6, 2, () => D1(1), "KK"); });
        Zamanla(() => t1, 2.7f, () => { if (D1(2) != null && !D1(2).OlduMu) BakZombi(D1(2), 'G'); AtesSerisi(0, 6, 2, () => D1(2), "GK"); });
        Zamanla(() => t1, 3.1f, () => { D1Zombi(15f, 3.0f, Izci(), CAN1); D1Zombi(17f, 0.6f, Kadin(), CAN1); D1Zombi(19.5f, -2.0f, Parazit(), CAN1); });
        Zamanla(() => t1, 3.6f, () => { Yuru(false, -0.7f, 0.7f); Bak(anaYaw + 6f, 0f); });
        Zamanla(() => t1, 4.1f, () => { Dur(); if (D1(3) != null) BakZombi(D1(3), 'G'); });
        Zamanla(() => t1, 4.7f, () => AtesSerisi(0, 0, 3, () => D1(3), "GGK"));
        Zamanla(() => t1, 5.4f, () => { if (D1(4) != null && !D1(4).OlduMu) BakZombi(D1(4), 'K'); AtesSerisi(0, 6, 2, () => D1(4), "GK"); });
        Zamanla(() => t1, 6.1f, () => { if (D1(5) != null && !D1(5).OlduMu) BakZombi(D1(5), 'K'); AtesSerisi(0, 6, 2, () => D1(5), "KK"); });
        Zamanla(() => t1, 6.9f, () => Bak(anaYaw, 0f));
        Zamanla(() => t1, 7.2f, () => AtesSerisi(0, 0, 4, () => EnYakinCanli(), "GK"));
        Zamanla(() => t1, 8.6f, () => { Seg("kayit_son"); L($"dalga 1 bitti: {d1Zombiler.Count} zombi, kayit {(Time.time - t1):F1} sn"); });
        Sonra(5, () => { Seg("kayit_bekle"); Dur(); Bak(anaYaw, 0f); Yavas(ArgF("-tcBekleHiz", 10f)); });
        Sonra((int)ArgF("-tcBekleKare", 165f), () => { Yavas(1f); L($"bekleme bitti: kayit {(Time.time - t1):F1} sn"); });
        Sonra(5, () =>
        {
            Seg("kart2"); Temizle(); Dur(); Bak(anaYaw, 0f); HudSeviye(1, true);
            Cagir(gm, "LoadStage", 1, 2.5f, true); gm.StopAllCoroutines();
            kayit1 = Kayit0();
            L("dalga 2: " + yp.SonOzet + " | kayit " + (kayit1 != null ? kayit1.kareler.Count + " kare, " + kayit1.atislar.Count + " atis, " + kayit1.Sure.ToString("F1") + " sn" : "YOK"));
        });
        // A) dusuk aci dogus: kamera on-sagda 8 m, yere yakin, dar aci; yanki dogar ve kameraya dogru yurur (agir cekim)
        Sonra(110, () =>
        {
            Seg("dusuk_hazir"); HudSeviye(0); SilahGorunur(false);
            Sinema(true);
            Vector3 g = Navda(P0 + ileri * ArgF("-tcDusukOn", 8.2f) + sag * ArgF("-tcDusukYan", 2.4f));
            Dolly(g, g - ileri * 0.5f, 6f); KameraYukseklik(0.5f); Fov(ArgF("-tcDusukFov", 27f));
            BakNokta(() => P0 + Vector3.up * 1.05f);
            L($"dusuk yeri {g} P0 uzak {Vector3.Distance(g, P0):F1}");
        });
        Sonra(20, () => Oynat("dusuk", true));
        Zamanla(() => t2, 0.9f, () => Yavas(1f));
        Zamanla(() => t2, 1.2f, () => BakNokta(() => yanki != null ? yanki.transform.position + Vector3.up * 1.1f : P0 + Vector3.up));
        Zamanla(() => t2, 5.5f, () => L("dusuk bitti: " + YankiDurum()));
        // B) tele yakin: kamera arka-sagda 8 m, dar aci, yankinin ust govdesi ve namlu alevleri; dolly ileri
        Sonra(5, () =>
        {
            Seg("teleyakin_hazir"); Temizle(); YankiKaldir();
            Vector3 g = Navda(P0 - ileri * ArgF("-tcTeleArka", 7.6f) + sag * ArgF("-tcTeleYan", 3.0f));
            Dolly(g, g + ileri * 1.2f, 10f); KameraYukseklik(1.45f); Fov(ArgF("-tcTeleYakinFov", 23f));
            BakNokta(() => P0 + ileri * 1f + Vector3.up * 1.2f);
            L($"tele yakin yeri {g}");
        });
        Sonra(20, () => Oynat("teleyakin", false));
        Zamanla(() => t2, 0.2f, () => BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 12f + Vector3.up * 1.2f, 0.2f) : P0 + ileri * 8f));
        Zamanla(() => t2, 9.5f, () => { Seg("son"); Sinema(false); L("yanki8 bitti: " + YankiDurum()); });
    }

    // ------------------------------------------------------------ boss8: Sehir, oyunun kendi boss sinematigi (yeni soz), sonra yuz yakin plani
    static void Boss8Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -8f; pitchEnCok = 14f;
        savunmaKoru = true;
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
        Kosulla(5, () => !BossGirisi.Oynuyor, () => { Seg("devir"); if (izlenenBoss != null) BakNesne(izlenenBoss.transform, 2.6f); });
        // 1. cekimde yuz plani kapkaranlikti: lambalar devirden 3.4 sn sonra geri yanar, o yuzden beklenir; fener de acik
        Sonra((int)ArgF("-tcYuzBekle", 115f), () => { });
        // yuz: boss durur, kamera yuzunun onunde alcak aci; kukreme hemen
        Sonra(5, () =>
        {
            Seg("yuz");
            BossGirisi.BatchtaOyna = false;
            var b = izlenenBoss;
            if (b == null) { L("boss yok"); return; }
            Temizle_Bossuz(b);
            b.Durdur(true);
            Hud(false); SilahGorunur(false);
            Sinema(true);
            var fn = Object.FindObjectOfType<ElFeneri>(); if (fn != null) { fn.TestPil(1f); fn.TestAc(true); }
            Vector3 kafa = Nokta(b, 'K');
            Vector3 one = b.transform.forward; one.y = 0f; one.Normalize();
            Vector3 g = ZeminY(kafa + one * ArgF("-tcYuzUzak", 3.2f));
            Dolly(g + one * 0.5f, g, 5f);
            KameraYukseklik(Mathf.Max(0.4f, kafa.y - g.y - 0.5f));
            Fov(ArgF("-tcYuzFov", 30f));
            BakZombi(b, 'K');
            var kk = b.GetComponent<BossKukremesi>();
            if (kk != null) { kk.Zamanla(0.6f); Olay("kukreme_istek"); }
            L($"yuz: kafa {kafa} kamera {g} uzak {Vector3.Distance(g, kafa):F1}");
        });
        Sonra(150, () => { Seg("son"); Sinema(false); L("boss8 bitti"); });
    }

    static void Temizle_Bossuz(Dusman b)
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && d != b) Object.Destroy(d.gameObject);
    }
    // ------------------------------------------------------------ his8: silah / vurus hissiyati (HUD geri bildirimi acik, zombiler yakin, vurus ani agir cekim)
    static void His8Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        P0 = Navda(baslangic + IleriYaw(anaYaw) * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        // hasar sayilari, KAFADAN etiketleri ve seri vurgusu gorunur; yanki paneli gizli
        HudSeviye(1, false, panel: true);
        pitchEnAz = -22f; pitchEnCok = 16f;
        Fener(true);
        // 1) keles: yakin kalabalik, govde -> kafa; kosucu kafadan, son olum agir cekim
        Sonra(10, () =>
        {
            Seg("keles"); SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(8f, -1.2f, Polis(), anaYaw); z2 = ZombiKoy(10f, 1.5f, Kadin(), anaYaw); z3 = ZombiKoy(14f, 0.2f, Parazit(), anaYaw); z4 = ZombiKoy(15f, -2.4f, Izci(), anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'G'));
        AtesSerisi(0, 12, 5, () => z1, "GGKKK", 4);
        Sonra(6, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'G'); });
        AtesSerisi(0, 8, 5, () => z2, "GKKKK", 4);
        Sonra(6, () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'K'); });
        AtesSerisi(0, 8, 3, () => z3, "KKK", 4);
        Sonra(2, () => Yavas(0.3f));
        AtesSerisi(0, 4, 2, () => z3, "KK", 6);
        Sonra(20, () => Yavas(1f));
        AtesSerisi(0, 6, 6, () => z4, "GGKKKK", 4);
        // 2) pompali cift namlu: 4.8 m'de iki namlu, agir cekimde ucar
        Sonra(20, () => { Seg("pompali"); Temizle(); Bak(anaYaw, 0f); SilahSec(1); SarjorDoldur(1); });
        Sonra(15, () => { z1 = ZombiKoy(7.5f, -0.2f, Polis(), anaYaw); z2 = ZombiKoy(9.5f, 1.3f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 4.8f, 150), () => { Yaz(Silah(1), "ciftIstek", true); Ates(1, z1, 'B'); Olay("cift", ""); Yavas(0.2f); });
        Sonra(70, () => Yavas(1f));
        Sonra(5, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || z2.OlduMu || Uzak(z2) < 5.2f, 120), () => Ates(1, z2, 'B'));
        Sonra(14, () => Ates(1, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'B'));
        // 3) magnum: uc hizli kafa, sonuncusu agir cekim
        Sonra(25, () => { Seg("magnum"); Temizle(); Bak(anaYaw, 0f); SilahSec(2); SarjorDoldur(2); });
        Sonra(15, () => { z1 = ZombiKoy(6f, -1.4f, Izci(), anaYaw); z2 = ZombiKoy(8f, 1.0f, Polis(), anaYaw); z3 = ZombiKoy(10f, -0.2f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Magnum.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(18, () => Ates(2, z1, 'K'));
        Sonra(5, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(9, () => Ates(2, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(5, () => { if (z3 != null) BakZombi(z3, 'K'); });
        Sonra(8, () => Yavas(0.3f));
        Sonra(10, () => Ates(2, z3 != null && !z3.OlduMu ? z3 : EnYakinCanli(), 'K'));
        Sonra(30, () => { Yavas(1f); Magnum.TestNisan = false; });
        // 4) balta: agir kafa kesme (agir cekim), iki hafif, tekrar agir (agir cekim)
        Sonra(15, () => { Seg("balta"); Temizle(); Bak(anaYaw, 0f); SilahSec(4); });
        Sonra(15, () => { z1 = ZombiKoy(5f, 0.15f, Polis(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta != null && gm.Balta.silahAktif, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 2.3f || GozMesafe(z1) < 2.5f, 90), () => { L("balta agir 1: uzak " + Uzak(z1).ToString("F2")); BakSabitle(); Durdur(z1); Istek(true); });
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Yavas(0.25f));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Yavas(1f));
        Sonra(8, () => { z2 = ZombiKoy(4.2f, -0.4f, Kadin(), anaYaw); z3 = ZombiKoy(5.8f, 1.1f, Izci(), anaYaw); BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || Uzak(z2) < 2.2f || GozMesafe(z2) < 2.4f, 90), () => { BakSabitle(); Durdur(z2); Istek(false); });
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Istek(false));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'B'); });
        Kosulla(5, EnFazla(() => z3 == null || z3.OlduMu || Uzak(z3) < 2.3f || GozMesafe(z3) < 2.5f, 90), () => { L("balta agir 2"); BakSabitle(); Durdur(z3); Istek(true); });
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Yavas(0.3f));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Yavas(1f));
        Sonra(10, () => { });
        // 5) sniper: durbun, uzak kafa
        Sonra(10, () => { Seg("sniper"); Temizle(); Bak(anaYaw, 0f); SilahSec(3); SarjorDoldur(3); });
        Sonra(15, () => { z1 = ZombiKoy(24f, 0.6f, Polis(), anaYaw); z2 = ZombiKoy(30f, -1.8f, Kadin(), anaYaw); BakZombi(z1, 'K'); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(34, () => Ates(3, z1, 'K'));
        Sonra(8, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(30, () => Ates(3, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(20, () => { Sniper.TestNisan = false; });
        // 6) seri: bes zombi yakinda, kelesle hizli: CIFTE / UCLU vurgusu
        Sonra(10, () =>
        {
            Seg("seri"); Temizle(); SilahSec(0); SarjorDoldur(0); Bak(anaYaw, 0f);
            for (int i = 0; i < 5; i++) ZombiKoy(7f + i * 1.6f, -2.5f + i * 1.3f, Sivil(i), anaYaw, 40f);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { });
        AtesSerisi(0, 5, 14, () => EnYakinCanli(), "KGK", 3);
        Sonra(30, () => { Seg("son"); L("his8 bitti"); });
    }
    // ------------------------------------------------------------ sniper8: durbun (HUD tam), uzak kafa atislari agir cekimde
    static void Sniper8Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        P0 = Navda(baslangic + IleriYaw(anaYaw) * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        HudSeviye(2, false, panel: true);
        pitchEnAz = -20f; pitchEnCok = 16f;
        Sonra(10, () => { Seg("hazir"); SilahSec(3); SarjorDoldur(3); });
        Sonra(15, () =>
        {
            Seg("sniper");
            z1 = ZombiKoy(ArgF("-tcSnUzak", 22f), 0.8f, Polis(), anaYaw); z2 = ZombiKoy(27f, -2.0f, Kadin(), anaYaw); z3 = ZombiKoy(31f, 1.6f, Parazit(), anaYaw);
            BakZombi(z1, 'K');
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakZombi(z1, 'K'); Olay("durbun", "ac"); });
        Sonra(36, () => Yavas(0.3f));
        Sonra(6, () => Ates(3, z1, 'K'));
        Sonra(24, () => Yavas(1f));
        Sonra(8, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'K'); });
        Sonra(34, () => Ates(3, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(8, () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'K'); });
        Sonra(30, () => Yavas(0.3f));
        Sonra(6, () => Ates(3, z3 != null && !z3.OlduMu ? z3 : EnYakinCanli(), 'K'));
        Sonra(24, () => Yavas(1f));
        Sonra(20, () => { Sniper.TestNisan = false; Seg("son"); L("sniper8 bitti"); });
    }
    // ============================================================ 02.12 KELES HISSI OLCUMU
    static Ak47 ak;
    static bool tetik, perfOlcum, zombiAtes;
    static int atisSayisi, hedefAtis;
    static Func<Vector3> nisanNoktasi;
    static Vector3 duvarNokta, duvarNormal, baslangicK;
    static float baslangicYaw;
    static readonly List<string> olcum = new List<string>();
    static readonly List<double> perfAtes = new List<double>(), perfBos = new List<double>();
    static readonly System.Diagnostics.Stopwatch perfSaat = new System.Diagnostics.Stopwatch();
    static ParticleSystem dumanPs;

    static Type TipBul(string ad) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(ad)).FirstOrDefault(t => t != null);
    static int Sayac(string tip, string ozellik)
    {
        var t = TipBul(tip);
        var p = t != null ? t.GetProperty(ozellik, BindingFlags.Static | BindingFlags.Public) : null;
        return p != null ? (int)p.GetValue(null) : -1;
    }

    static void KelesPlani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true;
        DestekKapat(); KutulariKaldir();
        HudSeviye(2, false, panel: true);
        baslangicK = fpc.transform.position;
        baslangicYaw = fpc.transform.eulerAngles.y;
        Sonra(10, () => { SilahSec(0); SarjorDoldur(0); ak = Silah(0) as Ak47; });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Tani(); Seg("hazir"); });
        Sonra(5, () => { if (!DuvarBul()) { L("HATA duvar bulunamadi"); hata++; } });
        // (1) dik duvar
        Sonra(20, () => { Seg("dik"); BakNokta(() => duvarNokta + Vector3.up * 0.25f); });
        Sonra(15, () => Tetik(30));
        Kosulla(0, () => !tetik, () =>
        {
            L($"dik bitti: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")}");
            var hepsi = Object.FindObjectsOfType<AudioSource>(true);
            var ks = hepsi.Where(a => a.name.StartsWith("KelesAtis")).ToList();
            L($"atis kaynaklari: {ks.Count} (klip atanmis {ks.Count(a => a.clip != null)}), katman {hepsi.Count(a => a.name.StartsWith("KelesKatman"))}, yanki kaynagi {hepsi.Count(a => a.name == "KelesYanki")}, ates sesi nesnesi {(ak.silahSesi != null ? ak.silahSesi.name : "-")}");
        });
        Sonra(40, () =>
        {
            var yerde = ak.Kovan_Prefab.Where(k => k != null && k.activeInHierarchy).Select(k => Vector3.Distance(new Vector3(k.transform.position.x, 0f, k.transform.position.z), new Vector3(fpc.transform.position.x, 0f, fpc.transform.position.z))).OrderBy(m => m).ToList();
            L($"dik + 1.3 sn: yerde kovan {olcum.Last().Split('\t')[11]}, aktif {olcum.Last().Split('\t')[10]}, oyuncuya yatay uzaklik medyan {(yerde.Count > 0 ? yerde[yerde.Count / 2] : -1):F1} m (en az {(yerde.Count > 0 ? yerde[0] : -1):F1}, en cok {(yerde.Count > 0 ? yerde[yerde.Count - 1] : -1):F1})");
        });
        Sonra(45, () => Seg("dik_sonu"));
        // (2) sıyırma
        Sonra(5, () => { if (!SiyirmaYeri()) L("siyirma yeri bulunamadi"); });
        Sonra(20, () => { Seg("siyirma"); });
        Sonra(10, () => Tetik(30));
        Kosulla(0, () => !tetik, () => L($"siyirma bitti: sekme {Sayac("Sekme", "Sayac")}"));
        Sonra(45, () => Seg("siyirma_sonu"));
        // (3) zombiler
        Sonra(5, () =>
        {
            Seg("zombi");
            Isinla(baslangicK);
            float yaw = AcikYaw(20f);
            fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f); Bak(yaw, 2f);
            ZombiKoy(10f, -1.6f, Polis(), yaw); ZombiKoy(11.5f, 1.4f, Kadin(), yaw); ZombiKoy(12.5f, -0.2f, Parazit(), yaw); ZombiKoy(13.5f, 2.6f, Izci(), yaw);
        });
        Sonra(20, () => { nisanNoktasi = ZombiNisan; zombiAtes = true; Tetik(90); });
        Kosulla(0, () => !tetik, () => L($"zombi bitti: seri sarsma {Sayac("SilahTemel", "SeriSarsmaSayisi")} canli {Dusman.Hepsi.Count(d => d != null && !d.OlduMu)}"));
        // (4) bekleme: yankı + duman
        Sonra(1, () => Seg("bekle"));
        Sonra(100, () => L($"bekleme sonu: yanki {Sayac("Ak47", "KuyrukSayisi")} duman parcacik {DumanSay()}"));
        // (5) kare kaydı olmadan ölçüm
        Sonra(5, () =>
        {
            Seg("perf"); kayit = false; perfOlcum = true; Temizle();
            float yaw = fpc.transform.eulerAngles.y;
            for (int i = 0; i < 5; i++) ZombiKoy(10f + i * 1.3f, -2f + i, Karisik(i), yaw);
        });
        Sonra(60, () => { perfSaat.Restart(); nisanNoktasi = ZombiNisan; zombiAtes = true; Tetik(60); });
        Kosulla(0, () => !tetik, () => { });
        Sonra(60, () =>
        {
            L($"PERF kare (ms) ates medyan {Medyan(perfAtes):F2} %90 {Yuzde(perfAtes, 0.9):F2} (n {perfAtes.Count}) | bos medyan {Medyan(perfBos):F2} %90 {Yuzde(perfBos, 0.9):F2} (n {perfBos.Count})");
            File.WriteAllLines(Path.Combine(cikti, "olcum.tsv"), olcum);
            Ozet();
        });
    }

    static double Medyan(List<double> x) { if (x.Count == 0) return -1; var y = x.OrderBy(v => v).ToList(); return y[y.Count / 2]; }
    static double Yuzde(List<double> x, double q) { if (x.Count == 0) return -1; var y = x.OrderBy(v => v).ToList(); return y[Math.Min(y.Count - 1, (int)(y.Count * q))]; }

    static Vector3 ZombiNisan()
    {
        var h = EnYakinCanli();
        return h != null ? Nokta(h, 'G') : cam.transform.position + cam.transform.forward * 10f;
    }

    static void Tetik(int n) { tetik = true; hedefAtis = atisSayisi + n; Olay("tetik", n.ToString()); }

    static void Tani()
    {
        if (ak == null) { L("HATA keles yok"); hata++; return; }
        L($"keles: aralik {ak.dısarıdaAtesSıklıgı} guc {ak.power} sarjor {ak.sarjorMermi} kovan havuzu {ak.Kovan_Prefab?.Length}");
        var k0 = ak.Kovan_Prefab != null && ak.Kovan_Prefab.Length > 0 ? ak.Kovan_Prefab[0] : null;
        if (k0 != null)
        {
            var rb = k0.GetComponent<Rigidbody>();
            L($"kovan ornek: {k0.name} bilesenler [{string.Join(", ", k0.GetComponents<Component>().Select(c => c.GetType().Name))}] kutle {(rb != null ? rb.mass : -1):F3} carpisma {(rb != null ? rb.collisionDetectionMode.ToString() : "-")} olcek {k0.transform.lossyScale.x:F3}");
        }
        foreach (var r in k0 != null ? k0.GetComponentsInChildren<Renderer>(true) : new Renderer[0]) L($"kovan malzeme: {string.Join(", ", r.sharedMaterials.Where(m => m != null).Select(m => m.name))}");
        L($"atis sesi: {(ak.silahSesi != null && ak.silahSesi.clip != null ? ak.silahSesi.clip.name : "-")} ses {ak.silahSesi?.volume:F2} 2B/3B {ak.silahSesi?.spatialBlend:F1} yanki {ak.silahSesi?.reverbZoneMix:F1} oncelik {ak.silahSesi?.priority}");
        var kut = SesKutuphanesi.Al();
        foreach (var ad in new[] { "kelesMekanik", "kelesGovde", "kelesKuyruk", "kovanDusme", "sekme" })
        {
            var f = typeof(SesKutuphanesi).GetField(ad);
            object v = f != null ? f.GetValue(kut) : null;
            string d = v == null ? "YOK" : v is AudioClip c ? c.name + " " + c.length.ToString("F2") + " sn" : v is AudioClip[] a ? a.Length + " klip (" + string.Join(", ", a.Where(x => x != null).Select(x => x.name)) + ")" : "?";
            L($"kutuphane {ad}: {d}");
        }
    }

    // göz hizasında dik bakan, 6-14 m'de sert bir cephe
    static bool DuvarBul()
    {
        Vector3 goz = cam.transform.position;
        float enIyi = float.MaxValue;
        for (int i = 0; i < 72; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
            if (!Physics.Raycast(goz, d, out RaycastHit h, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (h.distance < 6f || h.distance > 14f || Mathf.Abs(h.normal.y) > 0.2f || Vector3.Dot(-d, h.normal) < 0.92f) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            var y = h.collider.GetComponentInParent<YuzeySesi>();
            if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
            float puan = Mathf.Abs(h.distance - 9f);
            if (puan < enIyi) { enIyi = puan; duvarNokta = h.point; duvarNormal = h.normal; }
        }
        if (enIyi == float.MaxValue) return false;
        L($"duvar {duvarNokta} normal {duvarNormal} uzaklik {Vector3.Distance(goz, duvarNokta):F1}");
        return true;
    }

    // aynı yerden sokak boyunca bakınca yan cepheye 66-80 derece sıyırarak gelen nokta (6-18 m)
    static bool SiyirmaYeri()
    {
        Vector3 goz = cam.transform.position;
        float enIyi = float.MaxValue; Vector3 nokta = Vector3.zero; float aci0 = 0f;
        for (int i = 0; i < 180; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 2f, 0f) * Quaternion.Euler(-4f, 0f, 0f) * Vector3.forward;
            if (!Physics.Raycast(goz, d, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (h.distance < 6f || h.distance > 18f || Mathf.Abs(h.normal.y) > 0.25f) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            var y = h.collider.GetComponentInParent<YuzeySesi>();
            if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
            float aci = Vector3.Angle(-d, h.normal);
            if (aci < 66f || aci > 80f) continue;
            float puan = Mathf.Abs(aci - 74f) + Mathf.Abs(h.distance - 10f) * 0.5f;
            if (puan < enIyi) { enIyi = puan; nokta = h.point; aci0 = aci; }
        }
        if (enIyi == float.MaxValue) return false;
        siyirmaNokta = nokta;
        BakNokta(() => siyirmaNokta);
        L($"siyirma noktasi {nokta}, gelis acisi {aci0:F0} derece, {Vector3.Distance(goz, nokta):F1} m");
        return true;
    }
    static Vector3 siyirmaNokta;

    // her kare: tetik basılıysa atış aralığına göre ateş; ölçüm satırı
    static void KelesKare()
    {
        if (ak == null) return;
        if (perfOlcum)
        {
            double ms = perfSaat.Elapsed.TotalMilliseconds; perfSaat.Restart();
            if (seg == "perf" && ms > 0 && ms < 2000) (tetik ? perfAtes : perfBos).Add(ms);
        }
        if (tetik)
        {
            if (nisanNoktasi != null) { var p = nisanNoktasi(); BakNokta(() => p); }
            if (Al<int>(ak, "kalanMermi") <= 0) SarjorDoldur(0);
            if (Time.time > Al<float>(ak, "ıcerideAtesSıklıgı") && ak.atesEdebilirMi)
            {
                Cagir(ak, "TetikCek");
                atisSayisi++;
            }
            bool zombiBitti = zombiAtes && !Dusman.Hepsi.Any(d => d != null && !d.OlduMu);
            if (atisSayisi >= hedefAtis || zombiBitti) { tetik = false; zombiAtes = false; nisanNoktasi = null; Olay("tetik", "birak"); }
        }
        Olcum();
    }

    static int DumanSay()
    {
        if (dumanPs == null && ak != null) { var t = ak.AtesParticle != null ? ak.AtesParticle.transform.Find("NamluDumani") : null; if (t != null) dumanPs = t.GetComponent<ParticleSystem>(); }
        return dumanPs != null ? dumanPs.particleCount : -1;
    }

    static void Olcum()
    {
        int calan = 0;
        foreach (var a in ak.GetComponentsInChildren<AudioSource>(true))
            if (a.isPlaying && a.clip != null && ak.silahSesi != null && a.clip == ak.silahSesi.clip) calan++;
        int kovanAktif = 0, kovanYerde = 0;
        float yer = fpc.transform.position.y;
        if (ak.Kovan_Prefab != null)
            foreach (var k in ak.Kovan_Prefab)
            {
                if (k == null || !k.activeInHierarchy) continue;
                kovanAktif++;
                var rb = k.GetComponent<Rigidbody>();
                if ((rb == null || rb.velocity.magnitude < 0.25f) && Physics.Raycast(k.transform.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit zh, 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore)) kovanYerde++;
            }
        var kam = KameraTepmesi.Instance;
        var vk = Object.FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
        int isik = 0;
        var ik = GameObject.Find("KivilcimIsiklari");
        if (ik != null) foreach (var l in ik.GetComponentsInChildren<Light>()) if (l.enabled) isik++;
        olcum.Add(string.Join("\t", vKare, kare, seg, Time.time.ToString("F3", IC), atisSayisi, tetik ? 1 : 0, calan,
            kam != null ? kam.Darbe.magnitude.ToString("F3", IC) : "-", vk != null ? vk.m_Lens.FieldOfView.ToString("F2", IC) : "-",
            Al<float>(fpc, "_cinemachineTargetPitch").ToString("F2", IC), kovanAktif, kovanYerde,
            Sayac("Sekme", "Sayac"), Sayac("KovanSesi", "Sayac"), Sayac("Ak47", "KuyrukSayisi"), Sayac("SilahTemel", "SeriSarsmaSayisi"), DumanSay(), isik,
            Dusman.Hepsi.Count(d => d != null && !d.OlduMu)));
    }

    static void Ozet()
    {
        // ateş sırasında üst üste çalan atış sesi, kovanların yere inişi, kamera titremesinin seriyle büyümesi
        var satir = olcum.Select(l => l.Split('\t')).Where(p => p.Length > 18).ToList();
        foreach (var sg in new[] { "dik", "siyirma", "zombi" })
        {
            var a = satir.Where(p => p[2] == sg && p[5] == "1").ToList();
            if (a.Count == 0) continue;
            double ortCalan = a.Average(p => int.Parse(p[6]));
            int enCokCalan = a.Max(p => int.Parse(p[6]));
            var darbe = a.Select(p => double.Parse(p[7], IC)).ToList();
            int yarim = darbe.Count / 2;
            double ilk = darbe.Take(Math.Max(1, yarim)).Average(), son = darbe.Skip(yarim).DefaultIfEmpty(0).Average();
            int kovanEnCok = a.Max(p => int.Parse(p[10])), yerdeEnCok = satir.Where(p => p[2] == sg || p[2] == sg + "_sonu").Max(p => int.Parse(p[11]));
            L($"OZET {sg}: ust uste calan atis sesi ort {ortCalan:F2} en cok {enCokCalan} | kamera darbe ilk yari {ilk:F3} son yari {son:F3} | aktif kovan en cok {kovanEnCok}, yerde en cok {yerdeEnCok}");
        }
        L($"OZET sayaclar: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")} yanki {Sayac("Ak47", "KuyrukSayisi")} seri sarsma {Sayac("SilahTemel", "SeriSarsmaSayisi")}");
    }
    // ============================================================ 03.12 FRAGMAN 9: his9
    // keles yeni hissiyle (gercek seri: kovan havuzu, sekme, namlu dumani, seri sarsma), TAM sag tik (agir cekim kaldirista degil;
    // inis + darbe + savrulmada, toparlanma gercek hizda), hafif zincir, mermi kutusu etiketi (+ alma). -tcYaw / -tcPay his8 gibi.
    static float rampaHedef = -1f, rampaAdim;
    static void YavasRampa(float hedef, int kareSayisi)
    {
        rampaHedef = hedef;
        rampaAdim = Mathf.Abs(Time.timeScale - hedef) / Mathf.Max(1, kareSayisi);
        if (rampaAdim < 1e-4f) { Yavas(hedef); rampaHedef = -1f; }
    }

    // gorev karti (serit icine iniyordu) ve jenerator istemi ("B BOLGESI · SAGLAM") his9'da hic gorunmesin
    static bool his9Gizle;
    static void RampaGuncelle()
    {
        KutuIcerikYaz();
        if (his9Gizle)
        {
            var dk = Object.FindObjectOfType<DuyuruKarti>(); if (dk != null) Gizle(dk.transform);
            var jo = JeneratorOnarim.Instance; if (jo != null) Gizle(AlanT(jo, typeof(JeneratorOnarim), "istem"));
        }
        if (rampaHedef < 0f) return;
        float s = Mathf.MoveTowards(Time.timeScale, rampaHedef, rampaAdim);
        Yavas(s);
        if (Mathf.Abs(s - rampaHedef) < 1e-4f) rampaHedef = -1f;
    }

    // agir savurus: kaldiris gercek hizda (balta goruş disinda), inis-darbe-savrulma agir cekimde, toparlanma gercek hizda
    static void AgirSavurus(string ad)
    {
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Olay("agir_bas", ad));
        Kosulla(0, EnFazla(() => !gm.Balta.Savuruyor || gm.Balta.DarbeZamani >= 0.31f, 40), () => { Olay("agir_inis", ad); YavasRampa(0.3f, 3); });
        Kosulla(0, EnFazla(() => !gm.Balta.Savuruyor || gm.Balta.DarbeZamani >= 0.70f, 150), () => { Olay("agir_toparla", ad); YavasRampa(1f, 6); });
        Kosulla(0, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Olay("agir_bitti", ad));
    }

    static readonly List<(MermiKutusu k, int s, int adet)> bekleyenKutu = new List<(MermiKutusu, int, int)>();
    static MermiKutusu KutuKoy(Vector3 yer, int silah, int adet)
    {
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/Mermiler 1.prefab");
        if (kalip == null) { L("HATA mermi kutusu kalibi yok"); hata++; return null; }
        var go = Object.Instantiate(kalip, Navda(yer), Quaternion.Euler(0f, anaYaw + 20f + 50f * silah, 0f));
        var k = go.GetComponentInChildren<MermiKutusu>();
        if (k == null) { L("HATA MermiKutusu yok"); hata++; return null; }
        k.noktasi = -99;
        bekleyenKutu.Add((k, silah, adet));
        Olay("kutu", silah + "|" + adet);
        return k;
    }

    // Start'tan sonra icerik (Start rastgele secer)
    static void KutuIcerikYaz()
    {
        for (int i = bekleyenKutu.Count - 1; i >= 0; i--)
        {
            var (k, s, a) = bekleyenKutu[i];
            if (k == null) { bekleyenKutu.RemoveAt(i); continue; }
            if (string.IsNullOrEmpty(k.Olusan_Silah)) continue;
            typeof(MermiKutusu).GetMethod("IcerikAyarla", O).Invoke(k, new object[] { s, a });
            bekleyenKutu.RemoveAt(i);
            L($"kutu icerik {s} +{a} -> {k.Olusan_Silah}");
        }
    }

    // sekme icin duvarin 2.6-3.8 m yanina gec, cephe boyunca 14-28 derece acıyla bak: mermi 5.5-12 m'de 60-78 derece sıyırır
    static bool SiyirmaYakin()
    {
        if (!DuvarBul()) return false;
        Vector3 n = duvarNormal; n.y = 0f; n.Normalize();
        Vector3 boy = Vector3.Cross(Vector3.up, n).normalized;
        Vector3 gozFark = cam.transform.position - fpc.transform.position;
        float enIyi = float.MaxValue; Vector3 enQ = Vector3.zero, enH = Vector3.zero; float enAci = 0f, enUzak = 0f;
        foreach (float yon in new[] { 1f, -1f })
            for (int o = -3; o <= 3; o++)
                foreach (float ara in new[] { 2.6f, 3.2f, 3.8f })
                    for (int a = 14; a <= 28; a += 2)
                    {
                        Vector3 q = duvarNokta + n * ara + boy * (o * 1.5f); q.y = fpc.transform.position.y;
                        if (!NavMesh.SamplePosition(q, out NavMeshHit nh, 0.6f, NavMesh.AllAreas)) continue;
                        q = nh.position;
                        Vector3 goz = q + gozFark;
                        Vector3 d = boy * yon * Mathf.Cos(a * Mathf.Deg2Rad) - n * Mathf.Sin(a * Mathf.Deg2Rad);
                        d.y = -0.03f; d.Normalize();
                        if (!Physics.Raycast(goz, d, out RaycastHit h, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        if (h.distance < 5.5f || h.distance > 12f || Mathf.Abs(h.normal.y) > 0.25f) continue;
                        if (h.collider.GetComponentInParent<Dusman>() != null) continue;
                        var y = h.collider.GetComponentInParent<YuzeySesi>();
                        if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
                        float aci = Vector3.Angle(-d, h.normal);
                        if (aci < 60f || aci > 78f) continue;
                        float puan = Mathf.Abs(h.distance - 8f) + Mathf.Abs(aci - 70f) * 0.3f + Mathf.Abs(o) * 0.4f + (yon < 0f ? 1f : 0f);
                        if (puan < enIyi) { enIyi = puan; enQ = q; enH = h.point; enAci = aci; enUzak = h.distance; }
                    }
        if (enIyi == float.MaxValue) return false;
        Isinla(enQ);
        Vector3 f = enH - (enQ + gozFark); f.y = 0f;
        fpc.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        siyirmaNokta = enH; BakNokta(() => siyirmaNokta);
        L($"siyirma yakin: duvar {duvarNokta} oyuncu {enQ} nokta {enH} gelis {enAci:F0} derece {enUzak:F1} m");
        return true;
    }

    static void Yurut(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) a.isStopped = false;
    }

    static Vector3 kutuBak;

    // -tcZincir: yalniz balta zinciri (hafif + hafif + agir, can 120: agir oldurur), iki cekim: polis, izci.
    // kadin zombi cok yavas yuruyordu (2. cekimde 200 karede 6.5 -> 4.1 m), zincire gelmiyordu
    static void ZincirPlani()
    {
        Sonra(10, () => { Seg("balta"); SilahSec(4); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta != null && gm.Balta.silahAktif, () => { });
        foreach (var (ad, yaw) in new[] { ("zincir1", 0f), ("zincir2", 18f) })
        {
            Sonra(15, () =>
            {
                Seg(ad + "_hazir"); Temizle(); Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw + yaw, 0f); Bak(anaYaw + yaw, 0f);
                z2 = ZombiKoy(6.2f, 0.1f, ad == "zincir1" ? Polis() : Izci(), anaYaw + yaw, 120f); BakZombi(z2, 'B');
            });
            Kosulla(5, EnFazla(() => z2 == null || Uzak(z2) < 2.1f || GozMesafe(z2) < 2.3f, 200), () => { Seg(ad); L(ad + " uzak " + Uzak(z2).ToString("F2")); BakSabitle(); Durdur(z2); Istek(false); });
            Kosulla(3, EnFazla(() => !gm.Balta.Savuruyor || gm.Balta.DarbeZamani >= 0.16f, 30), () => Istek(false));
            Kosulla(3, EnFazla(() => !gm.Balta.Savuruyor, 60), () => { if (z2 != null && !z2.OlduMu) { Yurut(z2); BakZombi(z2, 'B'); } });
            Kosulla(0, EnFazla(() => z2 == null || z2.OlduMu || Uzak(z2) < 2.4f, 45), () => { L(ad + " agir uzak " + Uzak(z2).ToString("F2")); BakSabitle(); Durdur(z2); Istek(true); });
            AgirSavurus(ad + "_agir");
            Sonra(25, () => L($"{ad} bitti: zombi {(z2 == null || z2.OlduMu ? "oldu" : "canli")}"));
        }
        Sonra(10, () => { Seg("son"); L("his9 zincir bitti"); });
    }

    static void His9Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        P0 = Navda(baslangic + IleriYaw(anaYaw) * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        // hasar sayilari, KAFADAN ve seri vurgusu gorunur; yanki paneli gizli
        HudSeviye(1, false, panel: true);
        pitchEnAz = -40f; pitchEnCok = 30f;
        Fener(true);
        // fener aydinlatsin ama kamastirmasin: kamasan zombi duruyor, baltaya hic gelmiyordu (1. cekim)
        var fe = Object.FindObjectOfType<ElFeneri>(); if (fe != null) fe.kamastirmaMenzili = 0f;
        his9Gizle = true;
        if (Arg("-tcZincir") != null) { ZincirPlani(); return; }
        // 1) keles: dort zombi 9-13.5 m, tetik basili (gercek seri); ilk mermilerden sonra kisa agir cekim (kovan, kan, sarsilma)
        Sonra(10, () =>
        {
            Seg("keles"); SilahSec(0); SarjorDoldur(0); ak = Silah(0) as Ak47;
            z1 = ZombiKoy(9f, -1.3f, Polis(), anaYaw); z2 = ZombiKoy(10.5f, 1.3f, Kadin(), anaYaw); z3 = ZombiKoy(12f, -0.1f, Parazit(), anaYaw); z4 = ZombiKoy(13.5f, 2.3f, Izci(), anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'G'));
        Sonra(18, () => { Olay("keles_tetik"); nisanNoktasi = ZombiNisan; zombiAtes = true; Tetik(90); });
        Sonra(16, () => { Olay("keles_yavas"); YavasRampa(0.3f, 4); });
        Sonra(55, () => YavasRampa(1f, 5));
        Kosulla(0, EnFazla(() => !tetik, 240), () => { tetik = false; Olay("keles_bitti"); L($"keles bitti: canli {Dusman.Hepsi.Count(d => d != null && !d.OlduMu)} sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")}"); });
        // 2) sekme: duvarin 3 m yanindan cephe boyunca seri, agir cekimde kivilcim; bitince ayni kadrajda namlu dumani
        Sonra(12, () => { Seg("sekme_hazir"); Temizle(); if (!SiyirmaYakin()) L("siyirma yakin yok"); });
        Sonra(24, () => { Seg("sekme"); Tetik(22); });
        Sonra(6, () => YavasRampa(0.35f, 4));
        Kosulla(0, EnFazla(() => !tetik, 200), () => { YavasRampa(1f, 6); Olay("sekme_bitti"); L($"sekme bitti: {Sayac("Sekme", "Sayac")}"); });
        Sonra(8, () => Seg("duman"));
        Sonra(50, () => { });
        // 4) balta: agir (tam) polise; sonra ayni zombiye hafif + hafif + agir (can 120: son darbe oldurur)
        Sonra(10, () => { Seg("balta"); Temizle(); Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f); SilahSec(4); });
        Sonra(15, () => { z1 = ZombiKoy(6f, 0.1f, Polis(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta != null && gm.Balta.silahAktif, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 2.35f || GozMesafe(z1) < 2.5f, 150), () => { L("agir1 uzak " + Uzak(z1).ToString("F2")); BakSabitle(); Durdur(z1); Istek(true); });
        AgirSavurus("agir1");
        Sonra(20, () => { Seg("zincir_hazir"); z2 = ZombiKoy(6.5f, -0.3f, Kadin(), anaYaw + 15f, 120f); BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || Uzak(z2) < 2.1f || GozMesafe(z2) < 2.3f, 200), () => { Seg("zincir"); L("zincir uzak " + Uzak(z2).ToString("F2")); BakSabitle(); Durdur(z2); Istek(false); });
        Kosulla(3, EnFazla(() => !gm.Balta.Savuruyor || gm.Balta.DarbeZamani >= 0.16f, 30), () => Istek(false));
        Kosulla(3, EnFazla(() => !gm.Balta.Savuruyor, 60), () => { if (z2 != null && !z2.OlduMu) { Yurut(z2); BakZombi(z2, 'B'); } });
        Kosulla(0, EnFazla(() => z2 == null || z2.OlduMu || Uzak(z2) < 2.4f, 45), () => { L("zincir agir uzak " + Uzak(z2).ToString("F2")); BakSabitle(); Durdur(z2); Istek(true); });
        AgirSavurus("agir2");
        // 5) mermi kutusu: tek keles kutusu iner, levhada siluet boyanir, yurunup alinir
        Sonra(20, () =>
        {
            Seg("etiket_hazir"); Temizle(); SilahSec(0); SarjorDoldur(0); Yaz(Silah(0), "toplamMermi", 30);
            Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 14f);
        });
        Sonra(20, () =>
        {
            Seg("etiket");
            var k = KutuKoy(P0 + IleriYaw(anaYaw) * 3.4f + SagYaw(anaYaw) * 0.25f, 0, 60);
            kutuBak = (k != null ? k.transform.position : P0 + IleriYaw(anaYaw) * 3.4f) + Vector3.up * 0.8f;
            BakNokta(() => kutuBak);
        });
        Sonra(80, () => { Seg("etiket_al"); BakSabitle(); Yuru(false, 0f, 1f); });
        Sonra(40, () => Dur());
        Sonra(30, () => { Seg("son"); L("his9 bitti"); });
    }
}

// ============================================================ 08.12 fragman 14 ek modlari (yama14.py TanitimCek14.cs'nin sonuna ekler)
// golge_fener: Sehir, sebeke cokuk; jeneratorun calisma lambasi golge kadini gostermez, fener gosterir (kamasir, magnumla kafadan)
// bombaci_sersem: Sehir; pimi cekilmis bombaci oyuncuya kosar, dibinde indirilir, dusen bomba patlar, oyuncu sersemler
// her iki modda olaylar.txt'ye: sersem|siddet|kesim|vinyet (kurguda ses bogulsun), golge|alfa|fenerde|isik
public static partial class TanitimCek14
{
    static string sonSersem = "", sonGolge = "";
    static Dusman gfKadin;
    static bool gfTut;

    // her kare: sersemlik / golge durumu olaya; golge_fener'de kadin fener yanana kadar yerinde, destek cipi gizli
    static void EkGuncelle()
    {
        if (!EditorApplication.isPlaying || !kayit || cikti == null) return;
        try
        {
            string s = SersemEtkisi.Suruyor
                ? SersemEtkisi.Siddet.ToString("F3", IC) + "|" + SersemEtkisi.SuzgecKesimi.ToString("F0", IC) + "|" + SersemEtkisi.VinyetAlfa.ToString("F3", IC)
                : "";
            if (s != sonSersem) { olaylar.Add((vKare - 1) + "|sersem|" + (s == "" ? "bitti" : s)); sonSersem = s; }
            if (gfKadin != null)
            {
                var gz = gfKadin.GetComponent<GolgeZombi>();
                if (gz != null)
                {
                    string g = Al<float>(gz, "alfa").ToString("F2", IC) + "|" + (gz.Fenerde ? 1 : 0) + "|" + gz.IsikDegeri.ToString("F2", IC);
                    if (g != sonGolge) { olaylar.Add((vKare - 1) + "|golge|" + g); sonGolge = g; }
                }
                if (gfTut && !gfKadin.OlduMu) Durdur(gfKadin);
            }
            if (mod == "golge_fener")
                foreach (var jd in Object.FindObjectsOfType<JeneratorDestegi>())
                {
                    var f = Alan(typeof(JeneratorDestegi), "grup");
                    var cg = f != null ? f.GetValue(jd) as CanvasGroup : null;
                    if (cg != null) cg.alpha = 0f;
                }
        }
        catch (Exception e) { L("EkGuncelle " + e.Message); EditorApplication.update -= EkGuncelle; }
    }

    // GolgeZombi.IsikOlc'un jenerator disi kismi (nokta / spot, menzil + koni)
    static float SokakIsigi(Vector3 p)
    {
        float t = 0f;
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional || OyuncuIsigi(l)) continue;
            Vector3 fark = p - l.transform.position; float u = fark.magnitude;
            if (u > l.range || u < 0.001f) continue;
            float att = 1f - u / l.range; att *= att;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, fark / u), yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            t += l.intensity * att * 0.09f;
        }
        return t;
    }

    // golge kadinin uzerine dusen isiklar (GolgeZombi.IsikOlc ile ayni kaba hesap) + gece agirligi + sebeke durumu
    static void IsikTani(Vector3 p)
    {
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        L($"isik tani: gece {(gun != null ? gun.GeceAgirligi.ToString("F2") : "-")} sebeke {(ElektrikSebekesi.Aktif != null ? ElektrikSebekesi.Aktif.name : "-")}");
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional) continue;
            float u = Vector3.Distance(p, l.transform.position);
            if (u > l.range) continue;
            float att = 1f - u / l.range; att *= att;
            if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, (p - l.transform.position).normalized) > l.spotAngle * 0.5f) continue;
            string yol = l.name; for (var t = l.transform.parent; t != null && yol.Length < 90; t = t.parent) yol = t.name + "/" + yol;
            L($"  isik {yol} {l.type} guc {l.intensity:F2} menzil {l.range:F1} uzak {u:F1} katki {l.intensity * att * 0.09f:F3}");
        }
    }

    static void TekAtes(int silah, Func<Dusman> hedef, char tur)
    {
        var h = hedef();
        if (h == null || h.OlduMu) return;
        BakZombi(h, tur);
        Ates(silah, h, tur);
    }

    static void GolgeFenerPlani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -14f; pitchEnCok = 14f;
        SilahSec(2); SarjorDoldur(2);
        Fener(false);
        Vector3 kadinYer = Vector3.zero;
        Sonra(20, () =>
        {
            // sebeke oyun kurulunca coker (ilk denemede plan basinda cagrildi, sokak lambalari yanik kaldi)
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            // 3. deneme (Fable, 09.12): trafolarin yaninda sokak lambalari jeneratorden yanmaya devam ediyor ve golgeyi zaten aciyor
            // (calisma lambasi konisinde en karanlik nokta bile 1.07, esik 0.9): lambasiz karanlik nokta (isik < 0.12, gorunurluk <= 0.2)
            var jen = SavunmaNoktasi.Hepsi.Where(s => s != null).Select(s => s.transform.position).ToList();
            Vector3 bas = fpc.transform.position, goz = bas; float enIyi = float.MaxValue, isikDeger = -1f; bool bulundu = false;
            for (float r = 8f; r <= 44f && !bulundu; r += 4f)
                for (int ai = 0; ai < 24; ai++)
                {
                    Vector3 q = bas + IleriYaw(ai * 15f) * r;
                    if (!NavMesh.SamplePosition(q, out NavMeshHit hq, 1.0f, NavMesh.AllAreas) || Mathf.Abs(hq.position.y - bas.y) > 0.6f) continue;
                    if (jen.Any(j => Vector3.Distance(j, hq.position) < 12f)) continue;
                    float isik = SokakIsigi(hq.position + Vector3.up * 1.2f);
                    if (isik >= 0.12f) continue;
                    Vector3 yon = bas - hq.position; yon.y = 0f;
                    Vector3 g = GozYeri(hq.position, Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg, 9.5f, hq.position + Vector3.up * 1.3f);
                    if (Vector3.Distance(g, hq.position) < 7f || !Acik(g + Vector3.up * 1.6f, hq.position + Vector3.up * 1.3f)) continue;
                    // 4. deneme: harita kenarinda arkasi bos gokyuzuydu: kadinin 3-18 m arkasinda bina / duvar olsun, iki yaninda da yapi
                    Vector3 ileriK = hq.position - g; ileriK.y = 0f; ileriK.Normalize();
                    Vector3 kg = hq.position + Vector3.up * 1.5f;
                    if (!Physics.Raycast(kg, ileriK, out RaycastHit hArka, 18f, ~0, QueryTriggerInteraction.Ignore) || hArka.distance < 3f) continue;
                    Vector3 yanK = Vector3.Cross(Vector3.up, ileriK);
                    if (!Physics.Raycast(kg, yanK, 14f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(kg, -yanK, 14f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float puan = isik + r * 0.002f;
                    if (puan < enIyi) { enIyi = puan; kadinYer = hq.position; goz = g; isikDeger = isik; bulundu = true; }
                }
            if (!bulundu) { L("HATA lambasiz karanlik nokta bulunamadi"); hata++; return; }
            Isinla(goz);
            Vector3 bak = kadinYer - goz; bak.y = 0f;
            float y0 = Mathf.Atan2(bak.x, bak.z) * Mathf.Rad2Deg;
            fpc.transform.rotation = Quaternion.Euler(0f, y0, 0f);
            Bak(y0, 3f);
            L($"golge_fener: karanlik nokta isik {isikDeger:F2} kadin {kadinYer} goz {goz} uzak {Vector3.Distance(goz, kadinYer):F1}, en yakin jenerator {jen.Min(j => Vector3.Distance(j, kadinYer)):F1} m");
        });
        Sonra(90, () =>
        {
            Seg("golge_fener");
            Temizle();
            yemHedef.transform.position = fpc.transform.position + (kadinYer - fpc.transform.position).normalized * 1.2f;
            gfKadin = ZombiKoyMutlak(kadinYer, cam.transform.position, Kadin(), yemHedef);
            gfTut = true;
            BakZombi(gfKadin, 'G');
            IsikTani(kadinYer + Vector3.up * 1.2f);
        });
        Sonra(20, () => IsikTani(kadinYer + Vector3.up * 1.2f));
        // karanlikta lambanin altinda: neredeyse gorunmez
        Sonra(30, () => { Olay("gf_fener"); Fener(true); gfTut = false; });
        Sonra(30, () => TekAtes(2, () => gfKadin, 'K'));
        Sonra(14, () => TekAtes(2, () => gfKadin, 'K'));
        Sonra(14, () => TekAtes(2, () => gfKadin, 'G'));
        Sonra(45, () => { Seg("son"); L("golge_fener bitti"); });
    }

    // incele14: Sehir, sokak lambasinin hemen onunde (lamba arkada-ustte, silahin bize donuk yuzu aydinlik), destek bolgesi disinda,
    // gorev karti kapandiktan sonra magnum cevirme (mc_bas), sonra sniper dugme ayari (sa_bas); goruş acisi oyunun kendisi
    static bool OyuncuIsigi(Light l)
    {
        for (Transform t = l.transform; t != null; t = t.parent)
            if (t.name.StartsWith("CalismaLambasi_") || t.name.StartsWith("UyariLambasi_")) return true;
        return l.GetComponentInParent<SavunmaNoktasi>() != null || l.GetComponentInParent<JeneratorDestegi>() != null
            || l.GetComponentInParent<ElFeneri>() != null || l.GetComponentInParent<SilahGucEfekti>() != null
            || l.GetComponentInParent<FirstPersonController>() != null;
    }

    static void Incele14Plani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        DestekKapat();
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -20f; pitchEnCok = 20f;
        SilahSec(0); SarjorDoldur(0);
        Sonra(10, () =>
        {
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            Temizle();
            var jen = SavunmaNoktasi.Hepsi.Where(s => s != null).Select(s => s.transform.position).ToList();
            Vector3 bas = fpc.transform.position;
            Light enIyi = null; float enIyiU = float.MaxValue; Vector3 yer = bas;
            foreach (var l in Object.FindObjectsOfType<Light>())
            {
                if (l == null || !l.enabled || l.intensity < 0.3f || l.type == LightType.Directional || OyuncuIsigi(l)) continue;
                Vector3 lp = l.transform.position;
                if (lp.y < bas.y + 2.5f || lp.y > bas.y + 7f) continue;
                if (!NavMesh.SamplePosition(new Vector3(lp.x, bas.y, lp.z), out NavMeshHit h, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(h.position.y - bas.y) > 0.6f || jen.Any(j => Vector3.Distance(j, h.position) < 13f)) continue;
                float u = Vector3.Distance(h.position, bas);
                if (u < enIyiU) { enIyiU = u; enIyi = l; yer = h.position; }
            }
            if (enIyi == null) { L("HATA uygun sokak lambasi yok"); hata++; return; }
            // lambanin dibinden en acik yone 1.1 m adim, yuz o yone: lamba arkada
            Vector3 goz0 = yer + Vector3.up * 1.5f;
            float yaw = 0f, enUzun = -1f;
            for (int i = 0; i < 24; i++) { float a = i * 15f, m = Isin(goz0, a, 30f); if (m > enUzun) { enUzun = m; yaw = a; } }
            Vector3 p = yer + IleriYaw(yaw) * 1.1f;
            if (NavMesh.SamplePosition(p, out NavMeshHit hp, 1.0f, NavMesh.AllAreas)) p = hp.position;
            Isinla(p);
            fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bak(yaw, 4f);
            L($"incele14: lamba {enIyi.name} {enIyi.type} guc {enIyi.intensity:F2} yer {yer} oyuncu {p} yaw {yaw} acik {enUzun:F0} m, jenerator en yakin {jen.Min(j => Vector3.Distance(j, p)):F1} m");
        });
        // gorev karti kapansin (oyun basinda ~4 sn)
        Sonra(170, () => { Seg("magnum_cevir"); SilahSec(2); SarjorDoldur(2); });
        Kosulla(25, () => !SilahDegistirme.Suruyor, () => { bool b = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat(); Olay("mc_bas", b.ToString()); L("magnum inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 150), () => Olay("mc_son"));
        Sonra(15, () => { Seg("sniper_ayar"); SilahSec(3); SarjorDoldur(3); });
        Kosulla(25, () => !SilahDegistirme.Suruyor, () => { bool b = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat(); Olay("sa_bas", b.ToString()); L("sniper inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 160), () => Olay("sa_son"));
        Sonra(20, () => { Seg("son"); L("incele14 bitti"); });
    }

    static void BombaciSersemPlani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        DestekKapat();
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -14f; pitchEnCok = 12f;
        anaYaw = 0f; Bak(anaYaw, 0f);
        SilahSec(0); SarjorDoldur(0);
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        Dusman z = null;
        Sonra(40, () =>
        {
            Seg("bombaci_sersem");
            Temizle();
            z = ZombiKoy(10f, 0.3f, Asker(), anaYaw);
            ZombiKoy(11.5f, -1.5f, Polis(), anaYaw);
            ZombiKoy(12f, 1.6f, Kadin(), anaYaw);
            BakZombi(z, 'G');
        });
        Sonra(4, () => { if (z != null) z.EnemyHeal(z.MaxCan * 0.5f); Olay("pim_istek"); });
        Kosulla(10, () => z == null || z.OlduMu || (z.GetComponent<BombaciAsker>() != null && z.GetComponent<BombaciAsker>().PimCekildi),
            () => { if (z != null && !z.OlduMu) z.heal = Mathf.Min(z.heal, 20f); Olay("pim_cekildi"); });
        // dibine gelince (2.8 m) kafadan indirilir; bombasi dustugu yerde patlar
        Kosulla(1, () => z == null || z.OlduMu || Uzak(z) < 2.8f, () => Olay("bs_atis", Uzak(z).ToString("F2", IC)));
        Sonra(0, () => TekAtes(0, () => z, 'K'));
        Sonra(3, () => TekAtes(0, () => z, 'K'));
        Sonra(3, () => TekAtes(0, () => z, 'G'));
        Sonra(4, () => { BakSabitle(); Bak(fpc.transform.eulerAngles.y, 7f); });
        Kosulla(1, () => SersemEtkisi.Suruyor, () => { Olay("bs_sersem", SersemEtkisi.Siddet.ToString("F2", IC)); L("sersem basladi " + SersemEtkisi.Siddet.ToString("F2", IC)); });
        Sonra(70, () => { Seg("son"); L("bombaci_sersem bitti sayac " + SersemEtkisi.Sayac + " son " + SersemEtkisi.SonSiddet.ToString("F2", IC)); });
    }
}
