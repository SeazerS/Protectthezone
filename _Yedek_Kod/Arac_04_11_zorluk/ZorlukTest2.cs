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
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 04.11 aksam turu - savunmada surekli vurus, serit dagilimi, pompali boyut / his,
// oldurme yazisi + seri vurgusu, boss evreleri, oyun sonu paneli. -zt2Out <klasor> [-zt2Sahne yol]
public static class ZorlukTest2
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
    // gercek zaman beklemesi (batch'te unscaledTime kare icinde ilerlemez, karelerle bekle)
    static DateTime bekleBitis = DateTime.MinValue;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc2.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-zt2Out") ?? "X:/zorluk_test/t2";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-zt2Sahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
                // bekleme kurulduysa ayni karede devam etme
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

    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethod(ad, O).Invoke(o, a);
    static T Al<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);
    static void Yaz(object o, string ad, object v) => o.GetType().GetField(ad, O).SetValue(o, v);
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));
    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); }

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
        disKam.nearClipPlane = 0.1f;
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var s in gm.Weapons.Select(w => w.GetComponent<SilahTemel>()))
            foreach (string ad in new[] { "unscopedSpread", "unscopedHareketCezasi", "spreadAngle", "maxSpread", "spreadPerShot", "baseSpread" })
            {
                var f = s.GetType().GetField(ad, O);
                if (f != null && f.FieldType == typeof(float)) f.SetValue(s, 0f);
            }
        var kut = SesKutuphanesi.Al();
        Kontrol(kut != null && kut.bombaYok != null && kut.seriBasamak != null && kut.pompaliGumleme != null,
            $"ses kutuphanesi: bombaYok {(kut?.bombaYok != null ? kut.bombaYok.length.ToString("F2") : "YOK")} sn, seriBasamak {(kut?.seriBasamak != null ? kut.seriBasamak.length.ToString("F2") : "YOK")}, gumleme {(kut?.pompaliGumleme != null ? kut.pompaliGumleme.length.ToString("F2") : "YOK")}");
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        if (Arg("-zt2Bolum") == "panel") { Sonra(5, PanelTesti); return; }
        Sonra(5, PompaliTesti);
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

    static Dusman ZombiKoy(GameObject kalip, Vector3 nokta, int hedef = 0)
    {
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(kalip, nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[hedef]);
        // dalga carpanlari (DusmanOlustur gibi): yoksa prefab tabani eski tek vurus degeri, cubuk 16 sn'de bitiyordu
        var st = Al<StageData>(gm, "currentStage");
        var zz = Zorluk.Simdiki;
        if (st != null) z.ZorlukAyarla(st.canCarpani * zz.can, st.hizCarpani * zz.hiz, st.hasarCarpani * zz.hasar);
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
    }

    static Vector3 Kafa(Dusman z)
    {
        var an = z.GetComponent<Animator>();
        var k = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
        return k != null ? k.position + Vector3.up * 0.05f : z.GovdeSiniri.max - Vector3.up * 0.15f;
    }

    static void Ates(int i)
    {
        var s = Silah(i);
        typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 5);
        s.AtesEt();
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

    static string EtiketDurumu()
    {
        var kok = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "OldurmeEtiketleri");
        if (kok == null) return "katman yok";
        var acik = new List<string>();
        foreach (Transform c in kok)
        {
            if (!c.gameObject.activeSelf || !c.name.StartsWith("Etiket")) continue;
            var y = c.GetComponentInChildren<TextMeshProUGUI>(true);
            acik.Add($"'{System.Text.RegularExpressions.Regex.Replace(y.text, "<[^>]+>", "")}' @{((RectTransform)c).anchoredPosition} acik={y.enabled} olcek={c.localScale.x:F2}");
        }
        return string.Join(" | ", acik);
    }

    // ---------------- pompalı: boyut ve his ----------------
    static void PompaliTesti()
    {
        var p = gm.Weapons[1].GetComponent<Pompalı>();
        Kontrol(p != null && Mathf.Abs(p.transform.localScale.x - p.boyut) < 0.001f, $"pompali olcek {p?.transform.localScale.x:F3} (boyut {p?.boyut}), konum {p?.transform.localPosition}");
        L($"pompali tepme: dikey {p.tepme.dikey} fov {p.tepme.fovVurus} sarsinti {p.tepme.sarsinti} namlu {p.tepme.namluBoyu} | vurus savrulma {p.vurus.savrulma} itme {p.vurus.itme}");
        gm.SilahiAnindaDegistir(1);
        Sonra(3, () => { Bak(cam.transform.position + Ileri() * 20f + Vector3.up * 1.2f); });
        Sonra(8, () => Cek("pompali_buyuk"));
        // karşılaştırma: ölçeği geçici 1'e çek
        Vector3 konum = Vector3.zero;
        Sonra(2, () =>
        {
            konum = p.transform.localPosition;
            Vector3 m = p.tepme.merkez;
            p.transform.localScale = Vector3.one;
            p.transform.localPosition = m + (konum - m) / p.boyut;
            typeof(SilahTemel).GetField("kokKonum", O).SetValue(p, p.transform.localPosition);
        });
        Sonra(3, () => Cek("pompali_eski_boyut"));
        Sonra(2, () =>
        {
            p.transform.localScale = Vector3.one * p.boyut;
            p.transform.localPosition = konum;
            typeof(SilahTemel).GetField("kokKonum", O).SetValue(p, konum);
        });
        // ateş: alev ve gümleme
        Sonra(3, () =>
        {
            Ates(1);
            var kut = SesKutuphanesi.Al();
            // kopyada ses kapali: isPlaying hep false, havuzdaki kaynaga klip atanmis mi bakiyoruz
            bool gumleme = Object.FindObjectsOfType<AudioSource>().Any(a => a.clip != null && kut != null && a.clip == kut.pompaliGumleme);
            Kontrol(gumleme, "pompali atisinda gumleme kaynagi hazirlandi");
        });
        Sonra(1, () => Cek("pompali_ates"));
        Sonra(12, () => { gm.SilahiAnindaDegistir(0); });
        Sonra(5, SaldiriTesti);
    }

    // ---------------- savunmada sürekli vuruş ----------------
    static void SaldiriTesti()
    {
        Temizle();
        gm.HealtBar.fillAmount = 1f;
        gm.AttackHeal = 1f;
        var hedefNokta = gm.EnemyAttackPoint[0].transform;
        Vector3 yon = (gm.EnemySpawnPoint[0].transform.position - hedefNokta.position); yon.y = 0f; yon.Normalize();
        var zombiler = new List<Dusman>();
        for (int i = 0; i < 2; i++) zombiler.Add(ZombiKoy(Kalip(i == 0 ? "Warzombie" : "copzombie"), hedefNokta.position + yon * 7f + Vector3.Cross(Vector3.up, yon) * (i - 0.5f) * 1.6f));
        int kalan0 = Al<int>(gm, "remainingEnemy");
        var vuruslar = new List<float>();
        float sonBar = 1f;
        // 16 sn boyunca her kare çubuğu izle
        for (int k = 0; k < 480; k++)
        {
            Sonra(1, () =>
            {
                float b = gm.HealtBar.fillAmount;
                if (b < sonBar - 0.0005f) vuruslar.Add(Time.time);
                // oyun bitmesin
                if (b < 0.3f) { gm.HealtBar.fillAmount = 1f; gm.AttackHeal = 1f; b = 1f; }
                sonBar = b;
            });
            if (k == 150) Sonra(0, () =>
            {
                var z = zombiler[0];
                disKam.transform.position = z.transform.position + Vector3.Cross(Vector3.up, yon) * 4.5f + Vector3.up * 1.6f - yon * 1f;
                disKam.transform.rotation = Quaternion.LookRotation(z.GovdeSiniri.center - disKam.transform.position);
                Cek("savunma_vurus_yandan", disKam);
            });
        }
        Sonra(1, () =>
        {
            bool sag = zombiler.All(z => z != null && !z.OlduMu);
            var aralik = new List<float>();
            for (int i = 1; i < vuruslar.Count; i++) aralik.Add(vuruslar[i] - vuruslar[i - 1]);
            Kontrol(sag && vuruslar.Count >= 6, $"16 sn'de {vuruslar.Count} vurus (iki zombi), ikisi de sag {sag}, cubuk {gm.HealtBar.fillAmount:F3}, sayac {Al<int>(gm, "remainingEnemy")} (basta {kalan0}); " +
                $"araliklar: {string.Join(" ", aralik.Select(a => a.ToString("F1")))}");
            Kontrol(Al<int>(gm, "remainingEnemy") == kalan0, "savunmaya varan zombi sayactan dusmedi");
            Kontrol(zombiler.All(z => z.VuruyorMu), $"ikisi de vuruyor: {string.Join(",", zombiler.Select(z => z.VuruyorMu))}");
            zombiler[0].EnemyHeal(100000f);
        });
        Sonra(3, () =>
        {
            Kontrol(Al<int>(gm, "remainingEnemy") == kalan0 - 1 && zombiler[0].OlduMu, $"oldurulen zombi sayaci dusurdu: {Al<int>(gm, "remainingEnemy")}");
            zombiler[1].EnemyHeal(100000f);
        });
        Sonra(5, SeritTesti);
    }

    // ---------------- şerit dağılımı ----------------
    static readonly List<float>[] yanlar = { new List<float>(), new List<float>() };

    static void SeritTesti()
    {
        Temizle();
        Vector3 bas = gm.EnemySpawnPoint[0].transform.position, son = gm.EnemyAttackPoint[0].transform.position;
        Vector3 eksen = son - bas; eksen.y = 0f; float boy = eksen.magnitude; eksen /= boy;
        Vector3 dik = Vector3.Cross(Vector3.up, eksen);
        L($"serit: dogum {bas} -> hedef {son}, kus ucusu {boy:F0} m");
        for (int tur = 0; tur < 2; tur++)
        {
            int t = tur;
            var liste = new List<Dusman>();
            Sonra(5, () =>
            {
                Temizle();
                liste.Clear();
            });
            for (int i = 0; i < 12; i++)
            {
                int k = i;
                Sonra(12, () =>
                {
                    var z = ZombiKoy(Kalip(k % 3 == 0 ? "copzombie" : k % 3 == 1 ? "Warzombie" : "Zombiegirl"), bas);
                    z.hedefGuncellemeAraligi = 0.3f;
                    // 0: şeritsiz (eski davranış), 1: şeritli
                    if (t == 0) Yaz(z, "seritKuruldu", true);
                    liste.Add(z);
                });
            }
            for (int s = 0; s < 40; s++)
            {
                Sonra(15, () =>
                {
                    foreach (var z in liste)
                    {
                        if (z == null || z.OlduMu) continue;
                        Vector3 f = z.transform.position - bas;
                        float ilerleme = Vector3.Dot(f, eksen) / boy;
                        if (ilerleme > 0.2f && ilerleme < 0.8f) yanlar[t].Add(Vector3.Dot(f, dik));
                    }
                });
                if (s == 24) Sonra(0, () =>
                {
                    Vector3 orta = (bas + son) * 0.5f + Vector3.up * 55f;
                    disKam.transform.position = orta;
                    disKam.transform.rotation = Quaternion.LookRotation(Vector3.down, eksen);
                    disKam.fieldOfView = 70f;
                    Cek(t == 0 ? "serit_kapali_ustten" : "serit_acik_ustten", disKam);
                    var canli = liste.Where(z => z != null && !z.OlduMu).ToList();
                    L($"tur {t} t=15: {canli.Count} zombi yolda; vuran {canli.Count(z => z.VuruyorMu)}");
                });
            }
            Sonra(1, () =>
            {
                var y = yanlar[t];
                float ort = y.Count > 0 ? y.Average() : 0f;
                float sd = y.Count > 1 ? Mathf.Sqrt(y.Sum(v => (v - ort) * (v - ort)) / (y.Count - 1)) : 0f;
                int disarda = y.Count(v => Mathf.Abs(v - ort) > 1.5f);
                L($"tur {t} ({(t == 0 ? "seritsiz" : "seritli")}): {y.Count} olcum, yana sapma std {sd:F2} m, en {y.DefaultIfEmpty(0f).Min():F1}..{y.DefaultIfEmpty(0f).Max():F1}, ortadan 1.5 m+ uzak %{(y.Count > 0 ? 100 * disarda / y.Count : 0)}");
            });
        }
        Sonra(1, () =>
        {
            float Sd(List<float> y) { float o = y.Count > 0 ? y.Average() : 0f; return y.Count > 1 ? Mathf.Sqrt(y.Sum(v => (v - o) * (v - o)) / (y.Count - 1)) : 0f; }
            Kontrol(Sd(yanlar[1]) > Sd(yanlar[0]) * 1.3f, $"seritli dagilim daha genis: {Sd(yanlar[1]):F2} > {Sd(yanlar[0]):F2}");
            Temizle();
        });
        Sonra(5, YaziTesti);
    }

    // ---------------- öldürme yazısı + seri vurgusu ----------------
    static void YaziTesti()
    {
        gm.HealtBar.fillAmount = 1f;
        var hedefler = new List<Dusman>();
        Vector3 goz = cam.transform.position, ileri = Ileri(), sag = Vector3.Cross(Vector3.up, ileri);
        float[] mesafe = { 8f, 10f, 12f, 14f, 16f };
        for (int i = 0; i < mesafe.Length; i++) hedefler.Add(ZombiKoy(Kalip("Warzombie"), goz + ileri * mesafe[i] + sag * ((i % 2 == 0) ? -1.3f : 1.3f)));
        Sonra(20, () => { foreach (var h in hedefler) { Durdur(h); h.heal = 100f; } });
        for (int i = 0; i < hedefler.Count; i++)
        {
            int k = i;
            // ilk ikisi kafadan sniper, kalanlar govdeye magnum (50 can: tek atis)
            Sonra(2, () => { Durdur(hedefler[k]); hedefler[k].heal = 50f; Bak(k < 2 ? Kafa(hedefler[k]) : hedefler[k].GovdeSiniri.center); });
            Sonra(4, () => { Ates(k < 2 ? 3 : 2); L($"atis {k}: oldu {hedefler[k].OlduMu}, etiketler: {EtiketDurumu()}"); });
            if (k == 0) { Sonra(2, () => Cek("yazi_kafadan_a")); Sonra(5, () => Cek("yazi_kafadan_b")); }
            if (k == 1) Sonra(3, () => Cek("vurgu_cifte"));
            if (k == 4) { Sonra(4, () => Cek("vurgu_katliam_a")); Sonra(10, () => Cek("vurgu_katliam_b")); }
        }
        Sonra(2, () =>
        {
            int seri = Al<int>(gm.Hud, "seri");
            var vurgu = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "SeriVurgusu");
            var slam = vurgu != null ? vurgu.GetComponentInChildren<HarfSlam>() : null;
            Kontrol(seri == hedefler.Count(h => h.OlduMu) && vurgu != null && slam != null, $"seri {seri}, olen {hedefler.Count(h => h.OlduMu)}, vurgu '{slam?.GetComponent<TextMeshProUGUI>().text}'");
        });
        Sonra(5, () => { Temizle(); });
        Sonra(5, BossTesti);
    }

    // ---------------- boss evreleri ----------------
    static void BossTesti()
    {
        Zorluk.Secili = Zorluk.Seviye.Zor;
        Cagir(gm, "LoadStage", 4, 0f, true);
        gm.StopAllCoroutines();
        Temizle();
        Dusman boss = null; BossZombi bz = null;
        float taban = 0f; int kalan0 = 0;
        Sonra(3, () =>
        {
            Cagir(gm, "DusmanOlustur", gm.Stages[4].bossPrefab);
            boss = Dusman.Hepsi.First(d => d.GetComponent<BossZombi>() != null);
            bz = boss.GetComponent<BossZombi>();
        });
        Sonra(5, () =>
        {
            taban = boss.dusmanPower;
            kalan0 = Al<int>(gm, "remainingEnemy");
            L($"boss ZOR: can {boss.heal:F0}, yumruk {taban:F4}, bomba {boss.bombaHasari:F0}");
            boss.EnemyHeal(Al<float>(boss, "maxHeal") * 0.52f);
        });
        Sonra(5, () =>
        {
            var c = Zorluk.Simdiki.bossCagri;
            Kontrol(Mathf.Abs(boss.dusmanPower - taban * bz.ofkeHasari) < 1e-4f && Mathf.Abs(boss.saldiriHizi - bz.ofkeHizi) < 1e-4f && Al<int>(gm, "remainingEnemy") == kalan0 + c[0],
                $"ofke: yumruk {boss.dusmanPower:F4} (x{boss.dusmanPower / taban:F2}), hiz {boss.saldiriHizi}, sayac +{Al<int>(gm, "remainingEnemy") - kalan0} (bekl {c[0]})");
        });
        Sonra(90, () =>
        {
            boss.zararGormezMi = false;
            boss.EnemyHeal(boss.heal - Al<float>(boss, "maxHeal") * 0.2f);
        });
        Sonra(5, () =>
        {
            var c = Zorluk.Simdiki.bossCagri;
            Kontrol(Mathf.Abs(boss.dusmanPower - taban * bz.sonGucHasari) < 1e-4f && Mathf.Abs(boss.saldiriHizi - bz.sonGucHizi) < 1e-4f && Al<int>(gm, "remainingEnemy") == kalan0 + c[0] + c[1],
                $"son guc: yumruk x{boss.dusmanPower / taban:F2}, hiz {boss.saldiriHizi}, sayac +{Al<int>(gm, "remainingEnemy") - kalan0} (bekl {c[0] + c[1]})");
        });
        Sonra(16 * 30 + 10, () =>
        {
            var c = Zorluk.Simdiki.bossCagri;
            Kontrol(Al<int>(gm, "remainingEnemy") == kalan0 + c[0] + c[1] + c[2], $"15 sn sonra periyodik cagri: sayac +{Al<int>(gm, "remainingEnemy") - kalan0} (bekl {c[0] + c[1] + c[2]}), parazit var mi {Dusman.Hepsi.Any(d => d.name.StartsWith("Parasite"))}");
            Zorluk.Secili = Zorluk.Seviye.Orta;
            Temizle();
        });
        Sonra(5, PanelTesti);
    }

    // ---------------- oyun sonu paneli ----------------
    static void PanelTesti()
    {
        typeof(GameManager).GetField("enUzunSeri", SO).SetValue(null, 7);
        Cagir(gm, "GameOver");
        Sonra(8, () => Cek("panel_kaybetme_a"));
        // batch'te unscaledTime yavas akar: panel hareketleri bitene kadar gercek zamanda bekle
        Sonra(1, () => { bekleBitis = DateTime.Now.AddSeconds(2.6); });
        Sonra(3, () =>
        {
            Cek("panel_kaybetme_b");
            var p = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "BitisPaneli");
            Kontrol(p != null && !gm.GameOverPanel.activeSelf, "yeni kaybetme paneli kuruldu, eski panel kapali");
            if (p == null) return;
            var yazilar = p.GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.name == "Deger").Select(t => t.text);
            L("kutular: " + string.Join(" | ", yazilar) + " | baslik '" + p.GetComponentInChildren<HarfSlam>()?.GetComponent<TextMeshProUGUI>().text + "' | alt '" + p.GetComponentsInChildren<TextMeshProUGUI>().First(t => t.name == "AltBilgi").text + "'");
            var dugmeler = p.GetComponentsInChildren<Button>();
            Kontrol(dugmeler.Length == 4 && dugmeler.All(b => b.interactable), $"dugme sayisi {dugmeler.Length}");
            var ayar = dugmeler.FirstOrDefault(b => b.name.Contains("AYARLAR"));
            ayar?.onClick.Invoke();
            Kontrol(gm.SettingsPanel.activeSelf, "AYARLAR dugmesi ayar panelini acti");
            gm.CloseSettings();
            Object.Destroy(p.gameObject);
            Yaz(gm, "oyunBittiMi", false);
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
            Cagir(gm, "WinGame");
        });
        Sonra(8, () => Cek("panel_kazanma_a"));
        Sonra(1, () => { bekleBitis = DateTime.Now.AddSeconds(2.6); });
        Sonra(3, () =>
        {
            Cek("panel_kazanma_b");
            var p = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "BitisPaneli");
            Kontrol(p != null && !gm.WinPanel.activeSelf, "yeni kazanma paneli kuruldu, eski panel kapali");
            if (p != null) L("kutular: " + string.Join(" | ", p.GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.name == "Deger").Select(t => t.text)) + " rozet " + (p.GetComponentsInChildren<RectTransform>(true).Any(r => r.name == "Rozet")));
        });
    }
}
