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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 16.11 turu - jenerator destegi (+%15), dolu kutu uyarisi, yanki mudahalesi / boss odagi (Karantina),
// sonra Sehir: kucultme citleri / kapilari, lamba sayisi, polis sireni, farlar, sebeke sonme / donus, kapida oyuncu / zombi. -thOut <klasor>
public static class TurHTest
{
    static string cikti;
    static int kare, adim, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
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

    public static void Run()
    {
        cikti = Arg("-thOut") ?? "E:/ptz_out/turh";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; }
            Adimlar();
            if (kare > 30000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;
    static void Sonraki() { adim++; adimBas = kare; }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata == 0 ? 0 : 1);
    }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
        if (disKam == null)
        {
            disKam = new GameObject("DisKamera").AddComponent<Camera>();
            Object.DontDestroyOnLoad(disKam.gameObject);
            disKam.enabled = false;
            disKam.fieldOfView = 60f;
            disKam.nearClipPlane = 0.1f;
            disKam.farClipPlane = 400f;
        }
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        var ek = disKam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (ek == null) ek = disKam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        ek.renderPostProcessing = true;
    }

    static void Cek(Camera c)
    {
        if (c == null) { L("kamera yok: " + etiket); return; }
        var hedef = c.targetTexture;
        bool acik = c.enabled;
        c.enabled = true;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        c.enabled = acik;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(88));
        L("kare: " + etiket);
    }

    static void DisBak(Vector3 nereden, Vector3 nereye) { disKam.transform.position = nereden; disKam.transform.LookAt(nereye); }

    static void Git(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 d = nokta - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Vector3 Nav(Vector3 p, float r = 6f) => NavMesh.SamplePosition(p, out NavMeshHit h, r, NavMesh.AllAreas) ? h.position : p;

    static GameObject Kalip(Func<string, bool> sec)
    {
        foreach (var s in gm.Stages) foreach (var t in s.turler) if (t != null && t.prefab != null && sec(t.prefab.name)) return t.prefab;
        return gm.Stages[0].turler[0].prefab;
    }

    static Dusman ZombiKoy(GameObject kalip, Vector3 nokta, float can = -1f, bool durdur = true)
    {
        nokta = Nav(nokta);
        var z = Object.Instantiate(kalip, nokta, Quaternion.identity).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        if (can > 0f) z.heal = can;
        if (durdur) { var a = z.GetComponent<NavMeshAgent>(); if (a != null) { a.enabled = true; } }
        return z;
    }

    static void Dur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
    }

    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); }

    static string IpucuMetni()
    {
        var etkin = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);
        if (etkin == null) return "";
        var y = Al<TMPro.TextMeshProUGUI>(etkin, "ipucuYazi");
        return y != null ? y.text : "";
    }

    // ---------------- durum ----------------
    static SavunmaNoktasi jenA;
    static Dusman hedef, saldirgan, boss;
    static GameObject kalipNormal;
    static float can0, isabetAni = -1f, mudahaleAni = -1f, vurusAni = -1f, duraklama0;
    static int atisIndeks0;
    static Yanki yanki;
    static SilahTemel keles;
    static GameObject kutu;
    static Vector3 oyuncuBas;

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 40)
                {
                    Bagla();
                    Temizle();
                    Cagir(gm, "LoadStage", 0, 0f, false);
                    gm.StopAllCoroutines();
                    keles = gm.Weapons[0].GetComponent<SilahTemel>();
                    kalipNormal = Kalip(n => !n.Contains("Polis") && !n.Contains("Police") && !n.Contains("Asker") && !n.Contains("Hulk") && !n.Contains("Boss"));
                    L("zombi kalibi: " + kalipNormal.name + "; savunma noktalari: " + string.Join(", ", SavunmaNoktasi.Hepsi.Select(s => s.name + " " + s.transform.position.ToString("F1") + " gorev " + s.GorevKisa)));
                    jenA = SavunmaNoktasi.Gorevli(SavunmaNoktasi.Gorev.Isik) ?? SavunmaNoktasi.Hepsi[0];
                    oyuncuBas = fpc.transform.position;
                    Sonraki();
                }
                break;

            case 1:
                // jeneratör desteği: dibine git -> açılır; 7 m öndeki zombiye keleş: hasar x1.15
                if (G == 1)
                {
                    Bounds b = jenA.GovdeSiniri;
                    Vector3 p = Nav(new Vector3(b.center.x, b.min.y, b.max.z + 2.2f));
                    Git(p);
                    Bak(b.center);
                    Kontrol(JeneratorDestegi.Instance != null, "JeneratorDestegi bileşeni var");
                }
                if (G == 12)
                {
                    Vector3 yuzey = jenA.YuzeyNoktasi(fpc.transform.position + Vector3.up * 0.9f);
                    float d = new Vector2(yuzey.x - fpc.transform.position.x, yuzey.z - fpc.transform.position.z).magnitude;
                    Kontrol(JeneratorDestegi.Etkin, $"jeneratore {d:F1} m: destek acik {JeneratorDestegi.Etkin}, carpan {JeneratorDestegi.HasarCarpani:F2} (1.15), icerde {JeneratorDestegi.Instance.Icerde}");
                    Vector3 on = fpc.transform.position + fpc.transform.forward * 7f;
                    // zombi jeneratörün önünde değil, oyuncunun bakış yönünde açık alanda
                    Vector3 ileri = Vector3.ProjectOnPlane(-(jenA.GovdeSiniri.center - fpc.transform.position), Vector3.up).normalized;
                    hedef = ZombiKoy(kalipNormal, fpc.transform.position + ileri * 7f, 600f);
                }
                if (G > 12 && G < 40 && hedef != null) Dur(hedef);
                // kamera bir kare geç dönüyor (Cinemachine): önce bak, iki kare sonra ateş
                if (G == 18) Bak(hedef.GovdeSiniri.center);
                if (G == 20) { Yaz(keles, "kalanMermi", 30); can0 = hedef.heal; keles.AtesEt(); }
                if (G == 22)
                {
                    float fark = can0 - hedef.heal;
                    Kontrol(Mathf.Abs(fark - 23f) < 0.6f || Mathf.Abs(fark - 46f) < 0.6f, $"destekli keles isabeti: {fark:F1} hasar (23 govde / 46 kafa; carpan {fark / 20f:F2})");
                    etiket = "destek_cip"; Cek(cam);
                }
                if (G == 24)
                {
                    // halka + çip dıştan
                    Bounds b = jenA.GovdeSiniri;
                    DisBak(b.center + new Vector3(-9f, 5f, 9f), b.center);
                    etiket = "destek_halka"; Cek(disKam);
                    // uzaklaş: süre işler
                    Git(Nav(fpc.transform.position + Vector3.ProjectOnPlane(fpc.transform.position - b.center, Vector3.up).normalized * 22f));
                }
                if (G == 34) Kontrol(JeneratorDestegi.Etkin && !JeneratorDestegi.Instance.Icerde && JeneratorDestegi.Instance.Kalan > 3f, $"uzaklasinca destek surer: kalan {JeneratorDestegi.Instance.Kalan:F1} sn (5 sn'den az, 3'ten cok)");
                if (G == 36) { etiket = "destek_sayac"; Cek(cam); }
                if (G == 34 + 30 * 6) { Kontrol(!JeneratorDestegi.Etkin, "6 sn sonra destek kapandi: " + JeneratorDestegi.Etkin); Bak(hedef.GovdeSiniri.center); }
                if (G == 34 + 30 * 6 + 2) { Yaz(keles, "kalanMermi", 30); can0 = hedef.heal; keles.AtesEt(); }
                if (G == 34 + 30 * 6 + 4)
                {
                    float fark = can0 - hedef.heal;
                    Kontrol(Mathf.Abs(fark - 20f) < 0.6f || Mathf.Abs(fark - 40f) < 0.6f, $"desteksiz keles isabeti: {fark:F1} (20 / 40)");
                    if (hedef != null) Object.Destroy(hedef.gameObject);
                    Sonraki();
                }
                break;

            case 2:
                // dolu kutu: keleş yedeği 300 -> mermi kutusu alınmaz, uyarı; yedek 10 -> alınır
                if (G == 1)
                {
                    keles.MermiEkle(1000, 300);
                    L("keles yedek: " + keles.YedekMermi + " (300)");
                    kutu = Object.Instantiate(gm.AmmoBox.OlusanObje, fpc.transform.position + fpc.transform.forward * 1.2f, Quaternion.identity);
                }
                if (G == 4)
                {
                    var mk = kutu.GetComponentInChildren<MermiKutusu>();
                    mk.Olusan_Silah = "Keles";
                    var col = kutu.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.isTrigger) ?? kutu.GetComponentInChildren<Collider>(true);
                    keles.KutuTemasi(col);
                }
                if (G == 6)
                {
                    var onemli = typeof(SesCalar).GetField("onemli", SO).GetValue(null) as AudioSource;
                    string ip = IpucuMetni();
                    Kontrol(kutu != null && kutu.activeInHierarchy && keles.YedekMermi == 300, "dolu mermi kutusu alinmadi: aktif " + (kutu != null && kutu.activeInHierarchy) + ", yedek " + keles.YedekMermi);
                    Kontrol(onemli != null && onemli.priority == 0, "oncelikli 2B ses kanali kuruldu (oncelik 0): " + (onemli != null ? onemli.priority.ToString() : "yok"));
                    Kontrol(ip.Contains("DOLU"), "alt seritte neden: '" + ip + "'");
                    etiket = "kutu_dolu"; Cek(cam);
                    Yaz(keles, "toplamMermi", 10);
                    Cagir(keles, "Kaydet");
                    var col = kutu.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.isTrigger) ?? kutu.GetComponentInChildren<Collider>(true);
                    keles.KutuTemasi(col);
                }
                if (G == 8)
                {
                    // kutunun miktarı doğarken rastgele silaha göre seçildi (silah adını sonradan değiştirdim): 10'dan fazla olması yeter
                    Kontrol((kutu == null || !kutu.activeInHierarchy) && keles.YedekMermi > 10, "yedek 10 iken kutu alindi: yedek " + keles.YedekMermi + " (>10)");
                    Kaynaklar.Ayarla(Kaynaklar.Saglik, gm.azamiSaglikKiti);
                    kutu = Object.Instantiate(gm.HealthBox.HealBox, fpc.transform.position + fpc.transform.forward * 1.2f, Quaternion.identity);
                }
                // dolu uyarısı 0.4 sn'de bir: önceki uyarıdan yeterince sonra
                if (G == 30)
                {
                    var col = kutu.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.isTrigger) ?? kutu.GetComponentInChildren<Collider>(true);
                    keles.KutuTemasi(col);
                }
                if (G == 32)
                {
                    string ip = IpucuMetni();
                    Kontrol(kutu != null && kutu.activeInHierarchy && Kaynaklar.Al(Kaynaklar.Saglik) == gm.azamiSaglikKiti && ip.Contains("KİT"), "dolu kit alinmadi, uyari: '" + ip + "'");
                    if (kutu != null) Object.Destroy(kutu);
                    Sonraki();
                }
                break;

            case 3:
                // yankı müdahalesi: kayıt 14 m kuzeyde durup jeneratöre bakıyor; zombi jeneratöre vurmaya başlayınca yankı ona döner
                if (G == 1)
                {
                    Temizle();
                    Bounds b = jenA.GovdeSiniri;
                    Vector3 yankiYeri = Nav(b.center + Vector3.forward * 14f + Vector3.right * 2f);
                    yankiYeri.y = Nav(yankiYeri).y;
                    var kayit = new YankiProtokolu.Kayit { dalga = 0 };
                    float yaw = Mathf.Atan2(b.center.x - yankiYeri.x, b.center.z - yankiYeri.z) * Mathf.Rad2Deg;
                    for (float t = 0f; t <= 90f; t += 1f / 15f)
                        kayit.kareler.Add(new YankiProtokolu.Kare { t = t, konum = yankiYeri, yaw = yaw, pitch = -5f, silah = 0 });
                    // kayıttaki atışlar ıska (yankı da ıskalar): müdahale atışlarıyla karışmasın
                    for (float t = 2f; t < 90f; t += 2f)
                        kayit.atislar.Add(new YankiProtokolu.Atis { t = t, yon = Quaternion.Euler(0f, yaw + 40f, 0f) * Vector3.forward, hasar = 20f, menzil = 60f, verilen = 0f, sacma = 1, silah = 0 });
                    yanki = Yanki.Olustur(kayit, gm);
                    // oyuncu uzakta (rezonans olmasın), jeneratörü ve yankıyı gören yerde
                    Git(Nav(b.center + Vector3.forward * 9f - Vector3.right * 10f));
                    Bak(b.center);
                    saldirgan = ZombiKoy(kalipNormal, b.center + Vector3.forward * 6f + Vector3.right * 1f, 180f, false);
                    L($"yanki {yankiYeri.ToString("F1")}, saldirgan {saldirgan.transform.position.ToString("F1")} -> jenerator {b.center.ToString("F1")}");
                }
                if (G > 1 && saldirgan != null && !saldirgan.OlduMu)
                {
                    if (vurusAni < 0f && (saldirgan.VuruyorMu || saldirgan.SaldiriyorMu)) { vurusAni = Time.time; atisIndeks0 = Al<int>(yanki, "atisIndeks"); L("saldirgan jeneratore vuruyor"); }
                    if (vurusAni >= 0f && mudahaleAni < 0f && yanki.Mudahalede)
                    {
                        mudahaleAni = Time.time;
                        can0 = saldirgan.heal;
                        Kontrol(yanki.MudahaleHedefi == saldirgan, $"yanki mudahaleye basladi: vurustan {mudahaleAni - vurusAni:F2} sn sonra, hedef dogru {yanki.MudahaleHedefi == saldirgan}");
                    }
                    if (mudahaleAni >= 0f && G % 10 == 0 && Time.time - mudahaleAni < 1.2f)
                    {
                        Bounds b = jenA.GovdeSiniri;
                        DisBak(yanki.transform.position + new Vector3(4f, 2.6f, 3f), (saldirgan.transform.position + Vector3.up * 1f + yanki.transform.position + Vector3.up * 1.4f) * 0.5f);
                        etiket = "yanki_mudahale"; Cek(disKam);
                    }
                    if (mudahaleAni >= 0f && Time.time - mudahaleAni > 1.5f && Time.time - mudahaleAni < 1.6f)
                        Kontrol(saldirgan.heal < can0 - 10f, $"mudahale atislari zombiye isliyor: can {can0:F0} -> {saldirgan.heal:F0}; kayit atis indeksi {Al<int>(yanki, "atisIndeks")} (duruyor, {atisIndeks0})");
                }
                if (G > 1 && saldirgan != null && saldirgan.OlduMu && mudahaleAni >= 0f && isabetAni < 0f)
                {
                    isabetAni = Time.time;
                    duraklama0 = yanki.Duraklama;
                    L($"saldirgan oldu; mudahale suresi {isabetAni - mudahaleAni:F2} sn, duraklama {duraklama0:F2}");
                }
                if (isabetAni >= 0f && Time.time - isabetAni > 0.6f && Time.time - isabetAni < 0.7f)
                {
                    Kontrol(!yanki.Mudahalede, "mudahale bitti, kayit kaldigi yerden: mudahalede " + yanki.Mudahalede + ", duraklama " + yanki.Duraklama.ToString("F2") + " (sabit kaldi: " + (Mathf.Abs(yanki.Duraklama - duraklama0) < 0.15f) + "), kalan sure " + yanki.KalanSure.ToString("F1"));
                    Kontrol(Mathf.Abs(yanki.Duraklama - duraklama0) < 0.15f, "duraklama sayaci mudahale bitince durdu");
                    Sonraki();
                }
                if (G > 30 * 45) { Kontrol(false, $"mudahale olmadi: vurusAni {vurusAni}, mudahale {yanki.Mudahalede}, saldirgan vuruyor {(saldirgan != null ? saldirgan.VuruyorMu.ToString() : "yok")}"); Sonraki(); }
                break;

            case 4:
                // boss odağı: boss 18 m ötede, görünür; kayıttaki isabetli atış bossa gider
                if (G == 1)
                {
                    var bossKalip = gm.Stages.Select(s => s.bossPrefab).FirstOrDefault(p => p != null);
                    Bounds b = jenA.GovdeSiniri;
                    Vector3 p = Nav(yanki.transform.position + Vector3.right * 16f + Vector3.forward * 4f, 8f);
                    boss = Object.Instantiate(bossKalip, p, Quaternion.identity).GetComponent<Dusman>();
                    boss.DusmanBelirtec(gm.EnemyAttackPoint[0]);
                    L($"boss {boss.name} {p.ToString("F1")}, yanki {yanki.transform.position.ToString("F1")}");
                }
                if (G > 1 && G < 400 && boss != null) boss.Durdur(true);
                if (G == 30)
                {
                    Kontrol(yanki.Odak == boss, "yanki boss odagi: " + (yanki.Odak != null ? yanki.Odak.name : "yok"));
                    can0 = boss.heal;
                    // kayıttaki isabetli atış: yön bossa değil, 50 derece sapmış; odak varsa bossa gitmeli
                    var ates = yanki.GetType().GetMethod("Ates", O);
                    var a = new YankiProtokolu.Atis { t = 0f, yon = Quaternion.Euler(0f, 50f, 0f) * (boss.transform.position - yanki.transform.position).normalized, hasar = 30f, menzil = 60f, verilen = 30f, sacma = 1, silah = 0 };
                    ates.Invoke(yanki, new object[] { a, null });
                }
                if (G == 32)
                {
                    float fark = can0 - boss.heal;
                    Kontrol(fark > 5f && fark < 20f, $"odakli kayit atisi bossa gitti: boss cani {can0:F0} -> {boss.heal:F0} (fark {fark:F1}; 30 x 0.33 = 9.9)");
                    DisBak(yanki.transform.position + new Vector3(-3f, 2.4f, -5f), boss.transform.position + Vector3.up * 1.5f);
                    etiket = "yanki_boss"; Cek(disKam);
                    L("yanki etiketi: '" + yanki.GetComponentInChildren<TMPro.TextMeshPro>().text + "'");
                }
                if (G == 40)
                {
                    Temizle();
                    if (yanki != null) yanki.Son();
                    GameManager.YeniOyunHazirla();
                    typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
                    L("Sehir yukleniyor");
                    SceneManager.LoadScene("SampleScene");
                    Sonraki();
                }
                break;

            case 5:
                // Şehir: kurulumun sayımı
                if (G > 60 && GameManager.Instance != null && GameManager.Instance != gm && !GirisSahnesi.Oynuyor && Object.FindObjectOfType<FirstPersonController>() != null)
                {
                    typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
                    Bagla();
                    Temizle();
                    Cagir(gm, "LoadStage", 0, 0f, false);
                    gm.StopAllCoroutines();
                    Sonraki();
                }
                if (G > 30 * 120) { Kontrol(false, "Sehir yuklenemedi"); Bitir(); }
                break;

            case 6:
                if (G == 20)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    var aracIsiklari = Object.FindObjectsOfType<AracIsigi>();
                    var citKok = GameObject.Find("Kucultme_Citler");
                    int sinir = Object.FindObjectsOfType<BoxCollider>().Count(c => c.name.StartsWith("Sinir_"));
                    var lambalar = Object.FindObjectsOfType<SokakLambasi>();
                    int citSayisi = citKok != null ? citKok.transform.childCount : -1;
                    L($"sebeke: {(seb != null ? seb.AcikSayisi + "/" + seb.Toplam : "yok")}; SokakLambasi {lambalar.Length}; AracIsigi {aracIsiklari.Length} ({string.Join(", ", aracIsiklari.Select(a => a.name + ":" + a.tur))}); cit parcasi {citSayisi}; sinir {sinir}; isik {Object.FindObjectsOfType<Light>().Length}");
                    Kontrol(aracIsiklari.Length == 4, "polis sireni + 3 far");
                    Kontrol(citSayisi >= 12 && sinir == 5, "citler ve 5 kapi siniri");
                    Kontrol(seb != null && seb.Toplam >= 30, "sebekede 30+ tuketici");
                    foreach (var sp in gm.EnemySpawnPoint)
                    {
                        foreach (var ap in gm.EnemyAttackPoint)
                        {
                            NavMesh.SamplePosition(sp.transform.position, out NavMeshHit sh, 6f, NavMesh.AllAreas);
                            NavMesh.SamplePosition(ap.transform.position, out NavMeshHit ah, 6f, NavMesh.AllAreas);
                            var yol = new NavMeshPath();
                            NavMesh.CalculatePath(sh.position, ah.position, NavMesh.AllAreas, yol);
                            float u = 0f; for (int i = 1; i < yol.corners.Length; i++) u += Vector3.Distance(yol.corners[i - 1], yol.corners[i]);
                            Kontrol(yol.status == NavMeshPathStatus.PathComplete, $"yol {sp.name} {sp.transform.position.ToString("F0")} -> {ap.name}: {yol.status} {u:F0} m");
                            if (u > 150f) L("  koseler: " + string.Join(" > ", yol.corners.Select(c => $"({c.x:F0},{c.z:F0})")));
                        }
                    }
                    var polis = Object.FindObjectsOfType<Transform>().FirstOrDefault(t => t.name.StartsWith("Police_car"));
                    L("polis arabasi: " + (polis != null ? polis.position.ToString("F1") : "yok"));
                }
                if (G == 30)
                {
                    // üsten kuzeye bakış: polis sireni, lambalar
                    Git(Nav(new Vector3(8f, 0f, -63f)));
                    Bak(new Vector3(-11.5f, 1.5f, -45f));
                    etiket = "sehir_us_polis"; Cek(cam);
                    // ekranın ortasındaki dev kapsül: kameraya 20 m içinde, 3 m'den yüksek çiziciler
                    foreach (var r in Object.FindObjectsOfType<Renderer>())
                    {
                        if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                        Bounds b = r.bounds;
                        if (b.size.y < 3f || Vector3.Distance(b.center, cam.transform.position) > 20f) continue;
                        if (r is ParticleSystemRenderer) continue;
                        L($"buyuk cizici: {r.transform.root.name}/{r.name} merkez {b.center.ToString("F1")} boyut {b.size.ToString("F1")} mesh {(r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null ? r.GetComponent<MeshFilter>().sharedMesh.name : "-")} malzeme {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")} katman {r.gameObject.layer}");
                    }
                    foreach (var ps in Object.FindObjectsOfType<ParticleSystem>())
                    {
                        if (ps.particleCount == 0) continue;
                        var pr = ps.GetComponent<ParticleSystemRenderer>();
                        if (pr == null || !pr.enabled || Vector3.Distance(pr.bounds.center, cam.transform.position) > 20f || pr.bounds.size.y < 3f) continue;
                        L($"buyuk parcacik: {ps.transform.root.name}/{ps.name} merkez {pr.bounds.center.ToString("F1")} boyut {pr.bounds.size.ToString("F1")} adet {ps.particleCount} malzeme {(pr.sharedMaterial != null ? pr.sharedMaterial.name : "-")}");
                    }
                }
                if (G == 33) { etiket = "sehir_us_polis_b"; Cek(cam); }
                if (G == 40) { Bak(new Vector3(8f, 1.2f, -20f)); etiket = "sehir_us_kuzey"; Cek(cam); }
                if (G == 45)
                {
                    DisBak(new Vector3(-16f, 3.2f, -38f), new Vector3(-11.5f, 1.4f, -45f));
                    etiket = "sehir_polis_yakin"; Cek(disKam);
                }
                if (G == 50)
                {
                    int n = 0;
                    foreach (var ai in Object.FindObjectsOfType<AracIsigi>().Where(a => a.tur == AracIsigi.Tur.Far))
                    {
                        var l = ai.GetComponent<SokakLambasi>().isiklar[0];
                        if (l == null) continue;
                        // farın 10 m önünden arabaya doğru, yerdeki ışık gölünü görmek için yandan
                        Vector3 ileri = l.transform.forward;
                        DisBak(l.transform.position + ileri * 6f + Vector3.up * 3f + Vector3.Cross(Vector3.up, ileri) * 5f, l.transform.position + ileri * 4f);
                        etiket = "sehir_far_" + (++n); Cek(disKam);
                    }
                }
                if (G == 60)
                {
                    DisBak(new Vector3(36f, 2.2f, 14f), new Vector3(36f, 1f, 26f));
                    etiket = "sehir_kuzey_kapi"; Cek(disKam);
                    DisBak(new Vector3(56f, 2.2f, -27f), new Vector3(68f, 1f, -27f));
                    etiket = "sehir_dogu_kapi"; Cek(disKam);
                    DisBak(new Vector3(8f, 95f, -30f), new Vector3(8f, 0f, -29f));
                    etiket = "sehir_ustten"; Cek(disKam);
                }
                if (G == 70)
                {
                    // jeneratör A ağır hasar: şebekenin yarısından çoğu söner (siren / farlar dahil); onarınca döner
                    var isik = SavunmaNoktasi.Gorevli(SavunmaNoktasi.Gorev.Isik);
                    isik.HasarEkle(0.42f);
                    Cagir(gm, "BarYenile");
                    ElektrikSebekesi.Aktif.HemenUygula();
                }
                if (G == 100)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    var siren = Object.FindObjectsOfType<AracIsigi>().First(a => a.tur == AracIsigi.Tur.Siren).GetComponent<SokakLambasi>();
                    var farlar = Object.FindObjectsOfType<AracIsigi>().Where(a => a.tur == AracIsigi.Tur.Far).Select(a => a.GetComponent<SokakLambasi>()).ToList();
                    L($"hasar sonrasi sebeke {seb.AcikSayisi}/{seb.Toplam}; siren parlaklik {siren.Parlaklik:F2}; farlar {string.Join(", ", farlar.Select(f => f.Parlaklik.ToString("F2")))}");
                    Kontrol(seb.AcikSayisi < seb.Toplam * 0.6f, "sebekenin cogu sondu");
                    Kontrol(farlar.All(f => f.Parlaklik < 0.05f), "farlar erken sondu");
                    Git(Nav(new Vector3(8f, 0f, -63f))); Bak(new Vector3(-11.5f, 1.5f, -45f));
                    etiket = "sehir_hasar"; Cek(cam);
                    var isik = SavunmaNoktasi.Gorevli(SavunmaNoktasi.Gorev.Isik);
                    isik.Onar(1f);
                    Cagir(gm, "BarYenile");
                    seb.HemenUygula();
                }
                if (G == 140)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    Kontrol(seb.AcikSayisi == seb.Toplam, $"onarim sonrasi sebeke {seb.AcikSayisi}/{seb.Toplam}");
                    etiket = "sehir_onarim"; Cek(cam);
                }
                if (G == 150)
                {
                    // oyuncu kuzey kapısından geçemez
                    Git(Nav(new Vector3(36f, 0f, 20f)));
                    fpc.transform.rotation = Quaternion.identity;
                }
                if (G > 150 && G <= 240) fpc.GetComponent<CharacterController>().Move(Vector3.forward * 0.08f + Vector3.down * 0.02f);
                if (G == 242)
                {
                    Kontrol(fpc.transform.position.z < 24.3f, $"oyuncu kuzey kapisinda durdu: z {fpc.transform.position.z:F2} (cit 24)");
                    // zombi kapıdan geçer: 2. doğma noktasından (36, 30.5)
                    saldirgan = ZombiKoy(Kalip(n => true), gm.EnemySpawnPoint[1].transform.position, -1f, false);
                    L("kapi zombisi " + saldirgan.transform.position.ToString("F1"));
                }
                if (G > 242 && G < 242 + 30 * 25 && saldirgan != null && G % 60 == 0)
                {
                    var a = saldirgan.GetComponent<NavMeshAgent>();
                    L($"kapi zombisi {saldirgan.transform.position.ToString("F1")} hiz {a.velocity.magnitude:F2}/{a.speed:F2} yol {a.pathStatus} kalan {a.remainingDistance:F0} durdu {a.isStopped} agda {a.isOnNavMesh} hedef {a.destination.ToString("F0")} anim {saldirgan.GetComponent<Animator>().speed:F2}");
                }
                if (G == 242 + 30 * 25)
                {
                    Kontrol(saldirgan != null && saldirgan.transform.position.z < 20f, $"zombi kuzey kapisindan gecti: z {(saldirgan != null ? saldirgan.transform.position.z.ToString("F1") : "yok")}");
                    Bitir();
                }
                break;
        }
    }
}
