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

// GECICI (sadece kopyada, ses kapali): zorluk / oldurme yazisi / seri / boss surusu / yanki iska / menu secici
// -ztOut <klasor> -ztMod oyun|menu [-ztSahne yol]
public static class ZorlukTest
{
    static string cikti, mod;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIs;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static int hata;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc_" + mod + ".txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static bool Yakin(float a, float b, float tol = 0.02f) => Mathf.Abs(a - b) <= tol * Mathf.Max(1f, Mathf.Abs(b));

    public static void Run()
    {
        cikti = Arg("-ztOut") ?? "X:/zorluk_test/cikti";
        mod = Arg("-ztMod") ?? "oyun";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        string sahne = Arg("-ztSahne") ?? (mod == "menu" ? "Assets/Scenes/AnaMenu.unity" : "Assets/Scenes/KarantinaSokagi.unity");
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        // giriş sinematiği oynamasın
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
            if (kare == 40) { sonIs = 40; if (mod == "menu") MenuKur(); else OyunKur(); return; }
            if (kare < 40) return;
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i); i--;
                a();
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

    // ---------------- oyun ----------------
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethod(ad, O).Invoke(o, a);
    static T Al<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);
    static void Yaz(object o, string ad, object v) => o.GetType().GetField(ad, O).SetValue(o, v);
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));

    static void OyunKur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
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
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // test nişanı: silah sapması sıfır
        foreach (var s in gm.Weapons.Select(w => w.GetComponent<SilahTemel>()))
            foreach (string ad in new[] { "unscopedSpread", "unscopedHareketCezasi", "spreadAngle", "maxSpread", "spreadPerShot", "baseSpread" })
            {
                var f = s.GetType().GetField(ad, O);
                if (f != null && f.FieldType == typeof(float)) f.SetValue(s, 0f);
            }
        L($"kur: kanvas {kanvas.name}, kutuphane {(SesKutuphanesi.Al() != null)}");

        foreach (Zorluk.Seviye z in new[] { Zorluk.Seviye.Kolay, Zorluk.Seviye.Orta, Zorluk.Seviye.Zor }) ZorlukOlc(z);
        Sonra(5, () => { Zorluk.Secili = Zorluk.Seviye.Orta; Cagir(gm, "LoadStage", 0, 0f, false); gm.StopAllCoroutines(); Temizle(); });
        Sonra(10, OldurmeTesti);
    }

    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
    }

    // her zorlukta: kaynaklar, 1. ve 5. dalga, doğan zombinin değerleri
    static void ZorlukOlc(Zorluk.Seviye seviye)
    {
        Sonra(3, () =>
        {
            Zorluk.Secili = seviye;
            var z = Zorluk.Simdiki;
            Cagir(gm, "ResetPlayerResources");
            int bomba = Kaynaklar.Al(Kaynaklar.Bomba);
            int keles = Kaynaklar.Al(Kaynaklar.MermiAnahtari(Silah(0).SilahAdı));
            Kontrol(bomba == gm.baslangicBomba + z.baslangicBomba, $"{z.ad} baslangic bomba {bomba} (sahne {gm.baslangicBomba} + {z.baslangicBomba})");
            Kontrol(keles == Mathf.RoundToInt(gm.baslangicMermi[0] * z.baslangicMermi), $"{z.ad} baslangic keles {keles}");
            foreach (int d in new[] { 0, 4 })
            {
                Cagir(gm, "LoadStage", d, 0f, false);
                gm.StopAllCoroutines();
                var st = gm.Stages[d];
                var sira = Al<List<GameObject>>(gm, "dogumSirasi");
                int bekl = st.turler.Sum(t => Zorluk.Adet(t.adet, t.guclu));
                string turlar = string.Join(" ", st.turler.Select(t => t.prefab.name.Split(' ')[0] + ":" + t.adet + "->" + sira.Count(p => p == t.prefab) + (t.guclu ? "G" : "")));
                Kontrol(sira.Count == bekl, $"{z.ad} dalga {d + 1}: {sira.Count} zombi (taban {st.turler.Sum(t => t.adet)}) [{turlar}]");
                float aralik = Al<float>(gm, "enemyOutTime");
                Kontrol(Yakin(aralik, st.spawnInterval * gm.dogumAralikCarpani * z.dogumAraligi), $"{z.ad} dalga {d + 1}: dogum araligi {aralik:F2} sn (taban {st.spawnInterval})");
                L($"   kutu: mermi {gm.AmmoBox.spawnInterval:F1} sn (taban {st.ammoBoxInterval}), kit {gm.HealthBox.HealtBoxTime} sn (taban {st.healBoxInterval}), bomba {gm.GranateBoxSpawner.GranatetBoxTime} sn (taban {st.granateBoxInterval}); ayni anda {Mathf.RoundToInt(st.azamiCanli * z.azamiCanli)}");
                var adetler = new Dictionary<int, int>();
                for (int i = 0; i < 200; i++) { gm.MermiKutusuIcerigi(out int si, out int ad); adetler[si] = ad; }
                L("   kutu icerigi: " + string.Join(", ", adetler.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value + " (taban " + st.kutuMermi[k.Key] + ")")));
            }
            // 5. dalgada doğanlar: asker, dev, boss
            foreach (string ad in new[] { "Warzombie", "Pumpkinhulk", "enes_baba" })
            {
                var kalip = ad == "enes_baba" ? gm.Stages[4].bossPrefab : Kalip(ad);
                Cagir(gm, "DusmanOlustur", kalip);
            }
        });
        Sonra(4, () =>
        {
            var z = Zorluk.Simdiki;
            var st = gm.Stages[4];
            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null) continue;
                bool boss = d.GetComponent<BossZombi>() != null;
                var kalip = boss ? st.bossPrefab : Kalip(d.name.Split(' ')[0]);
                var kd = kalip.GetComponent<Dusman>();
                float gece = gm.gunSistemi != null ? gm.gunSistemi.GeceAgirligi : 0f;
                float beklCan = boss ? kd.heal * st.bossCanCarpani * z.bossCan : kd.heal * st.canCarpani * z.can * Mathf.Lerp(1f, gm.geceCanCarpani, gece);
                float beklBomba = kd.bombaHasari * (boss ? z.bossBomba : z.devBomba);
                Kontrol(Yakin(d.heal, beklCan, 0.01f) && Yakin(d.bombaHasari, beklBomba, 0.01f),
                    $"{z.ad} dogan {kalip.name}: can {d.heal:F0} (bekl {beklCan:F0}), savunma hasari {d.dusmanPower:F3}, bomba hasari {d.bombaHasari:F0} (bekl {beklBomba:F0}), gece {gece:F2}");
                Object.Destroy(d.gameObject);
            }
        });
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 d = nokta - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Dusman ZombiKoy(GameObject kalip, Vector3 nokta)
    {
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(kalip, nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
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

    static void Cek(string ad)
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static string EtiketDurumu()
    {
        var kok = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "OldurmeEtiketleri");
        if (kok == null) return "etiket katmani yok";
        var acik = kok.GetComponentsInChildren<TextMeshProUGUI>(false).Where(t => t.enabled);
        return string.Join(" | ", acik.Select(t => $"'{System.Text.RegularExpressions.Regex.Replace(t.text, "<[^>]+>", "")}' @{t.rectTransform.anchoredPosition}"));
    }

    static int Seri() => Al<int>(gm.Hud, "seri");

    static readonly List<Dusman> hedefler = new List<Dusman>();

    static void OldurmeTesti()
    {
        Vector3 goz = cam.transform.position;
        Vector3 ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        Vector3 sag = Vector3.Cross(Vector3.up, ileri);
        var asker = Kalip("Warzombie");
        float[] mesafe = { 9f, 16f, 24f, 33f };
        for (int i = 0; i < mesafe.Length; i++) hedefler.Add(ZombiKoy(asker, goz + ileri * mesafe[i] + sag * (i - 1.5f) * 2.2f));
        L("zombiler: " + string.Join(", ", hedefler.Select(h => Vector3.Distance(goz, h.transform.position).ToString("F1") + " m")));
        Sonra(20, () => { foreach (var h in hedefler) Durdur(h); });
        // her birini sniperla kafadan, aralarında 0.5 sn: seri büyür
        for (int i = 0; i < hedefler.Count; i++)
        {
            int k = i;
            Sonra(3, () => { Durdur(hedefler[k]); hedefler[k].heal = 100f; Bak(Kafa(hedefler[k])); });
            Sonra(10, () =>
            {
                Ates(3);
                L($"sniper {k}: hedef oldu {hedefler[k].OlduMu}, seri {Seri()}, etiketler: {EtiketDurumu()}");
            });
            if (k == 1 || k == 3) Sonra(4, () => Cek("oldurme_" + k));
        }
        Sonra(2, () => Kontrol(Seri() == hedefler.Count(h => h.OlduMu) && hedefler.All(h => h.OlduMu), $"4 kafadan oldurme, seri {Seri()}"));
        // gövdeye magnum: kafa yazmaz
        Dusman govdeHedef = null;
        Sonra(3, () =>
        {
            govdeHedef = ZombiKoy(Kalip("Girlscout"), cam.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 12f);
        });
        Sonra(14, () => { Durdur(govdeHedef); govdeHedef.heal = 50f; Bak(govdeHedef.GovdeSiniri.center); });
        Sonra(10, () => { Ates(2); L($"magnum govde: oldu {govdeHedef.OlduMu}, seri {Seri()}, etiketler: {EtiketDurumu()}"); });
        Sonra(3, () => Cek("oldurme_magnum_govde"));
        // bomba: üç zombi bir arada
        var kume = new List<Dusman>();
        Sonra(5, () =>
        {
            Vector3 p = cam.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 14f;
            for (int i = 0; i < 3; i++) kume.Add(ZombiKoy(Kalip("copzombie"), p + new Vector3(i - 1f, 0f, (i % 2) * 0.8f)));
        });
        Sonra(14, () =>
        {
            foreach (var d in kume) Durdur(d);
            int once = Seri();
            Vector3 p = kume[1].transform.position + Vector3.up * 0.3f;
            Bak(p);
            var b = Object.Instantiate(gm.Granate, p, Quaternion.identity);
            var g = b.GetComponent<Granate>();
            typeof(Granate).GetMethod("Patla", O).Invoke(g, null);
            Kontrol(kume.All(d => d.OlduMu) && Seri() == once + 3, $"bomba: 3 zombi oldu {kume.Count(d => d.OlduMu)}, seri {once} -> {Seri()}, etiketler: {EtiketDurumu()}");
        });
        Sonra(10, () => Cek("oldurme_bomba"));
        // seri süresi dolunca kayda geçer
        Sonra(115, () =>
        {
            int enUzun = (int)typeof(GameManager).GetField("enUzunSeri", SO).GetValue(null);
            Kontrol(Seri() == 0 && enUzun >= 8, $"seri bitti: simdi {Seri()}, en uzun {enUzun}");
        });
        Sonra(2, YankiTesti);
    }

    // kayıt: isabet eden atışın hasarı tutuluyor, ıskalayan 0; oynatma: ıska vurmaz, isabet payını vurur
    static void YankiTesti()
    {
        Temizle();
        var yp = gm.GetComponent<YankiProtokolu>();
        Kontrol(yp != null, "yanki protokolu var");
        if (yp == null) { Sonra(1, BossTesti); return; }
        // öldürme testindeki kayıt yankı olarak çıkıp test zombisine ateş etmesin
        Yaz(yp, "simdiki", null);
        YankiProtokolu.Sifirla();
        Cagir(gm, "LoadStage", 1, 0f, true);
        gm.StopAllCoroutines();
        Dusman h = null;
        Sonra(3, () => { h = ZombiKoy(Kalip("Warzombie"), cam.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 14f); });
        Sonra(14, () => { Durdur(h); h.heal = 5000f; Bak(h.GovdeSiniri.center); });
        Sonra(10, () => Ates(3));
        Sonra(20, () => { Bak(cam.transform.position + Vector3.up * 30f + cam.transform.forward * 10f); });
        Sonra(10, () =>
        {
            Ates(3);
            var simdiki = Al<YankiProtokolu.Kayit>(yp, "simdiki");
            var son = simdiki.atislar.Skip(Math.Max(0, simdiki.atislar.Count - 2)).ToList();
            Kontrol(son.Count == 2 && son[0].verilen > 0f && son[1].verilen == 0f, $"kayit: isabet verilen {son.ElementAtOrDefault(0)?.verilen:F0}, iska verilen {son.ElementAtOrDefault(1)?.verilen:F0}");
        });
        // elle kayıt: oyuncunun yerinde, önce ıska (0.5 sn) sonra 100 hasarlı isabet (1.2 sn)
        float onceCan = 0f;
        Yanki y = null;
        Sonra(3, () =>
        {
            Durdur(h);
            gm.AttackHeal = 1f;
            Vector3 o = fpc.transform.position;
            Vector3 yon = (h.transform.position + Vector3.up * 1.1f - (o + Vector3.up * 1.5f)).normalized;
            var k = new YankiProtokolu.Kayit { dalga = 0 };
            for (int i = 0; i <= 45; i++) k.kareler.Add(new YankiProtokolu.Kare { t = i / 15f, konum = o, yaw = Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg, pitch = 0f, silah = 0 });
            k.atislar.Add(new YankiProtokolu.Atis { t = 0.5f, yon = yon, hasar = 20f, menzil = 70f, verilen = 0f, sacma = 1, silah = 0 });
            k.atislar.Add(new YankiProtokolu.Atis { t = 1.2f, yon = yon, hasar = 20f, menzil = 70f, verilen = 100f, sacma = 1, silah = 0 });
            onceCan = h.heal;
            y = Yanki.Olustur(k, gm);
        });
        Sonra(27, () => Kontrol(Yakin(h.heal, onceCan), $"yanki iskasi: can {onceCan:F1} -> {h.heal:F1} (degismemeli)"));
        Sonra(15, () =>
        {
            float bekl = 100f * YankiProtokolu.HasarCarpani * YankiProtokolu.Guc() * YankiProtokolu.RezonansCarpani;
            Kontrol(Yakin(onceCan - h.heal, bekl, 0.03f), $"yanki isabeti: hasar {onceCan - h.heal:F1} (bekl {bekl:F1}, rezonans {y != null && y.Rezonans})");
        });
        Sonra(5, BossTesti);
    }

    static void BossTesti()
    {
        Temizle();
        Cagir(gm, "LoadStage", 4, 0f, true);
        gm.StopAllCoroutines();
        Dusman boss = null;
        int kalan0 = 0, sayi0 = 0;
        Sonra(3, () =>
        {
            Cagir(gm, "DusmanOlustur", gm.Stages[4].bossPrefab);
            boss = Dusman.Hepsi.First(d => d.GetComponent<BossZombi>() != null);
        });
        Sonra(5, () =>
        {
            // boss oyuncunun 25 m önünde dursun ki çekimde görünsün
            Vector3 p = cam.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 25f;
            if (NavMesh.SamplePosition(p, out NavMeshHit nh, 4f, NavMesh.AllAreas)) boss.GetComponent<NavMeshAgent>().Warp(nh.position);
            Durdur(boss);
            Bak(boss.GovdeSiniri.center);
            kalan0 = Al<int>(gm, "remainingEnemy");
            sayi0 = Dusman.Hepsi.Count;
            float azami = Al<float>(boss, "maxHeal");
            L($"boss: can {boss.heal:F0}/{azami:F0}, bomba {boss.bombaHasari:F0}, kalan sayac {kalan0}");
            boss.EnemyHeal(azami * 0.52f);
        });
        Sonra(10, () =>
        {
            int cagri = Zorluk.Simdiki.bossCagri[0];
            Kontrol(Dusman.Hepsi.Count == sayi0 + cagri && Al<int>(gm, "remainingEnemy") == kalan0 + cagri,
                $"boss %48: zombi {sayi0} -> {Dusman.Hepsi.Count}, sayac {kalan0} -> {Al<int>(gm, "remainingEnemy")} (bekl +{cagri})");
            Cek("boss_ofke");
        });
        Sonra(100, () =>
        {
            float azami = Al<float>(boss, "maxHeal");
            boss.zararGormezMi = false;
            boss.EnemyHeal(boss.heal - azami * 0.2f);
        });
        Sonra(5, () =>
        {
            int cagri = Zorluk.Simdiki.bossCagri[0] + Zorluk.Simdiki.bossCagri[1];
            Kontrol(Al<int>(gm, "remainingEnemy") == kalan0 + cagri, $"boss %20: sayac {Al<int>(gm, "remainingEnemy")} (bekl {kalan0 + cagri}), can {boss.heal:F0}");
            Cek("boss_ceyrek");
        });
        Sonra(5, PanelTesti);
    }

    static void PanelTesti()
    {
        typeof(GameManager).GetField("enUzunSeri", SO).SetValue(null, 9);
        Cagir(gm, "GameOver");
        Sonra(4, () =>
        {
            var p = gm.GameOverPanel.transform;
            L("kaybetme paneli: " + string.Join(" | ", new[] { "EnemyDeathCounter", "Time", "EnIyi", "EnUzunSeri" }.Select(n => n + "=" + System.Text.RegularExpressions.Regex.Replace(p.Find(n)?.GetComponent<TextMeshProUGUI>()?.text ?? "YOK", "<[^>]+>", "") + " y" + (p.Find(n) as RectTransform)?.anchoredPosition.y)));
            Cek("panel_kaybetme");
            gm.GameOverPanel.SetActive(false);
            Yaz(gm, "oyunBittiMi", false);
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
            Cagir(gm, "WinGame");
        });
        Sonra(4, () =>
        {
            var p = gm.WinPanel.transform;
            L("kazanma paneli: " + string.Join(" | ", new[] { "EnemyDeathCounter", "Time", "EnIyi", "EnUzunSeri" }.Select(n => n + "=" + System.Text.RegularExpressions.Regex.Replace(p.Find(n)?.GetComponent<TextMeshProUGUI>()?.text ?? "YOK", "<[^>]+>", ""))));
            Kontrol(p.Find("EnUzunSeri") != null, "kazanma panelinde EN UZUN SERI satiri");
            Cek("panel_kazanma");
        });
    }

    // ---------------- menü ----------------
    static void MenuKur()
    {
        var menu = Object.FindObjectOfType<AnaMenu>();
        menu.Oyna();
        var kanvas = menu.haritaPanel.GetComponentInParent<Canvas>().rootCanvas;
        var kam = new GameObject("TestKamera").AddComponent<Camera>();
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = Color.black;
        kam.enabled = false;
        int[][] boylar = { new[] { 1920, 1080 }, new[] { 1920, 1200 }, new[] { 1280, 1024 }, new[] { 2560, 1080 } };
        string[] seviyeler = { "Kolay", "Orta", "Zor" };
        for (int s = 0; s < 3; s++)
        {
            int si = s;
            Sonra(3, () =>
            {
                typeof(AnaMenu).GetMethod("ZorlukSec", O).Invoke(menu, new object[] { (Zorluk.Seviye)si });
                var rozetler = menu.haritaPanel.GetComponentsInChildren<TextMeshProUGUI>(false).Where(t => t.transform.parent != null && t.transform.parent.name == "Rekor");
                L($"{seviyeler[si]}: secili {Zorluk.Secili}, aciklama '{menu.haritaPanel.transform.Find("ZorlukAciklama")?.GetComponent<TextMeshProUGUI>().text}', rozetler: " +
                  string.Join(" | ", rozetler.Select(r => System.Text.RegularExpressions.Regex.Replace(r.text, "<[^>]+>", ""))));
            });
            foreach (var b in boylar)
            {
                int g = b[0], y = b[1];
                Sonra(3, () =>
                {
                    var r = new RenderTexture(g, y, 24);
                    kam.targetTexture = r;
                    kanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    kanvas.worldCamera = kam;
                    kanvas.planeDistance = 1f;
                    Canvas.ForceUpdateCanvases();
                });
                Sonra(3, () =>
                {
                    Canvas.ForceUpdateCanvases();
                    kam.Render();
                    var r = kam.targetTexture;
                    var t = new Texture2D(g, y, TextureFormat.RGB24, false);
                    RenderTexture.active = r;
                    t.ReadPixels(new Rect(0, 0, g, y), 0, 0);
                    t.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(cikti, $"menu_{seviyeler[si]}_{g}x{y}.png"), t.EncodeToPNG());
                    Cakisma(menu.haritaPanel.transform, kam, g, y);
                });
            }
        }
        // nasıl oynanır > yankı sayfası: değişen satır sığıyor mu
        Sonra(3, () =>
        {
            menu.NasilOynanir();
            var ys = menu.nasilPanel.GetComponent<YankiMenuSayfasi>();
            if (ys != null) typeof(YankiMenuSayfasi).GetMethod("Degistir", O).Invoke(ys, null);
            var r = new RenderTexture(1920, 1080, 24);
            kam.targetTexture = r;
            Canvas.ForceUpdateCanvases();
        });
        Sonra(3, () =>
        {
            Canvas.ForceUpdateCanvases();
            kam.Render();
            var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            RenderTexture.active = kam.targetTexture;
            t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, "menu_yanki_sayfasi.png"), t.EncodeToPNG());
            var satir = menu.nasilPanel.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(x => x.name == "Madde_4");
            if (satir != null)
            {
                satir.ForceMeshUpdate();
                Kontrol(satir.preferredWidth <= satir.rectTransform.rect.width + 1f, $"yanki sayfasi madde 4: genislik {satir.preferredWidth:F0} / {satir.rectTransform.rect.width:F0} '{satir.text}'");
            }
            else Kontrol(false, "Madde_4 yok");
        });
    }

    // kartlar, zorluk düğmeleri, açıklama, GERİ, başlık: birbirine binmesin, ekranda kalsın, yazı taşmasın
    static void Cakisma(Transform panel, Camera kam, int g, int y)
    {
        var adlar = new[] { "Baslik", "Kart_Karantina", "Kart_Sehir", "Zorluk/Etiket", "Zorluk/Zorluk_0", "Zorluk/Zorluk_1", "Zorluk/Zorluk_2", "ZorlukAciklama", "Geri", "Govde" };
        var dik = new Dictionary<string, Rect>();
        foreach (var ad in adlar)
        {
            var rtf = panel.Find(ad) as RectTransform;
            if (rtf == null) { Kontrol(false, $"{g}x{y}: {ad} yok"); continue; }
            var c = new Vector3[4];
            rtf.GetWorldCorners(c);
            Vector2 a = kam.WorldToScreenPoint(c[0]), b = kam.WorldToScreenPoint(c[2]);
            var r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            var tmp = rtf.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.ForceMeshUpdate();
                float olcek = r.width / Mathf.Max(1f, rtf.rect.width);
                float w = tmp.preferredWidth * olcek;
                if (w > r.width + 1f) Kontrol(false, $"{g}x{y}: {ad} yazi tasiyor {w:F0} > {r.width:F0}");
                // gerçek yazı genişliği
                if (tmp.alignment == TextAlignmentOptions.Center) r = new Rect(r.center.x - w / 2f, r.y, w, r.height);
                else if (tmp.alignment == TextAlignmentOptions.MidlineRight) r = new Rect(r.xMax - w, r.y, w, r.height);
            }
            dik[ad] = r;
            if (r.xMin < -1 || r.yMin < -1 || r.xMax > g + 1 || r.yMax > y + 1) Kontrol(false, $"{g}x{y}: {ad} ekran disinda {r}");
        }
        var liste = dik.Keys.Where(k => k != "Govde").ToList();
        int cak = 0;
        for (int i = 0; i < liste.Count; i++)
            for (int j = i + 1; j < liste.Count; j++)
                if (dik[liste[i]].Overlaps(dik[liste[j]])) { cak++; Kontrol(false, $"{g}x{y}: {liste[i]} ile {liste[j]} cakisiyor"); }
        if (dik.ContainsKey("Govde"))
        {
            Rect gv = dik["Govde"];
            gv = Rect.MinMaxRect(gv.xMin - 2f, gv.yMin - 2f, gv.xMax + 2f, gv.yMax + 2f);
            foreach (var k in liste)
                if (!(gv.Contains(dik[k].min) && gv.Contains(dik[k].max))) Kontrol(false, $"{g}x{y}: {k} govdenin disinda");
        }
        float bosluk = dik.ContainsKey("Kart_Karantina") && dik.ContainsKey("Zorluk/Zorluk_1") ? dik["Kart_Karantina"].yMin - dik["Zorluk/Zorluk_1"].yMax : -1;
        L($"{g}x{y}: cakisma {cak}, kart-dugme boslugu {bosluk:F0} px");
    }
}
