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

// GECICI (sadece kopyada, ses kapali): 19.11 kosu yorgunlugu + sarjor kilidi + Sehir varilleri + balta asinmasi. -kvOut <klasor>
// 1) kuzey caddesinde shift: ~7 sn'de tukenir (Kosuyor false, Yorgun), shift basiliyken ~4.7 sn sonra geri gelir, birakinca ~11 sn'de dolar; HUD cubugu kareleri
// 2) kosarken R sarjor baslatmaz (uyari yazisi), durunca baslar, sarjor surerken shift kosturmaz, bitince kosar
// 3) variller orta seritte mi, isaretler gorunuyor mu, nisanlayinca PATLAYICI, tutusunca PATLIYOR! ve patlayinca dibindeki zombi olur
// 4) balta prefabinda asinma degerleri
public static class KosuVarilTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);
    static float Hiz => (float)typeof(FirstPersonController).GetField("_olculenYatayHiz", O).GetValue(fpc);

    public static void Run()
    {
        cikti = Arg("-kvOut") ?? "E:/ptz_out/kosu_varil/test";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = true;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            Izle();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 900) return;
            if (adim.kosul != null && !adim.kosul()) L("UYARI: kosul 30 sn'de saglanmadi, adim yine de islendi");
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }

    static void Bak(Vector3 hedef)
    {
        // kamera ışınlanmadan sonra bir kare geride kalıyor: oyuncunun gövdesinden hesapla
        Vector3 d = hedef - (fpc.transform.position + Vector3.up * 1.5f);
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // koşu alanı: kuzey caddesi (19, 26..62); ucuna gelince başa ışınla (shift bırakılmaz)
    static bool kosuAlani;
    static bool kosuyordu;
    static float kosuBas = -1f, tukenmeAni = -1f, geriGelisAni = -1f, enYuksekHiz, yorgunEnYuksekHiz;
    static int sonLog;

    static void Izle()
    {
        // şarjör sürerken koşu görüldü mü
        if (sarjorBas > 0f && SilahTemel.SarjorDegisiyorMu) { if (fpc.Kosuyor) kosuGorulmedi = false; sarjordaHiz = Mathf.Max(sarjordaHiz, Hiz); }
        if (!kosuAlani) return;
        if (fpc.transform.position.z > 62f) Isinla(new Vector3(19f, 1f, 26f));
        bool k = fpc.Kosuyor;
        if (k && !kosuyordu && kosuBas < 0f) kosuBas = Time.time;
        if (k) enYuksekHiz = Mathf.Max(enYuksekHiz, Hiz);
        if (!k && kosuyordu && tukenmeAni < 0f && fpc.Yorgun) tukenmeAni = Time.time;
        if (k && !kosuyordu && tukenmeAni > 0f && geriGelisAni < 0f) geriGelisAni = Time.time;
        // tükenince hız yarım saniyede 5.5'e iner, ondan sonra ölç
        if (fpc.Yorgun && tukenmeAni > 0f && Time.time > tukenmeAni + 0.6f) yorgunEnYuksekHiz = Mathf.Max(yorgunEnYuksekHiz, Hiz);
        kosuyordu = k;
        if (kare - sonLog >= 30) { sonLog = kare; L($"  nefes {fpc.Dayaniklilik:F2} yorgun {fpc.Yorgun} kosuyor {k} hiz {Hiz:F1} z {fpc.transform.position.z:F0} cubuk {(HudGorunum.Aktif != null && HudGorunum.Aktif.KosuCubuguGorunur)}"); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc.GetComponent<StarterAssetsInputs>();
        cam = gm.benimCam;
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        S("currentStageIndex", son);
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        L($"oyuncu {fpc.transform.position:F1}, MoveSpeed {fpc.MoveSpeed} SprintSpeed {fpc.SprintSpeed}, KosuSuresi {fpc.KosuSuresi} Toparlanma {fpc.ToparlanmaSuresi} gecikme {fpc.ToparlanmaGecikmesi} esik {fpc.YorgunEsigi}");
        Kontrol(FirstPersonController.Aktif == fpc, "FirstPersonController.Aktif dolu");
        Kontrol(HudGorunum.Aktif != null, "HudGorunum kurulu");

        // ---- 4) balta prefabı (DengeKurulum -dengeSadeceBalta sonrası)
        var baltaPrefab = Resources.Load<GameObject>("Balta");
        var balta = baltaPrefab != null ? baltaPrefab.GetComponent<Balta>() : null;
        if (balta != null)
        {
            L($"balta prefabi: can {balta.azamiCan} hafif -{balta.hafifAsinma} agir -{balta.agirAsinma} ek -{balta.ekHedefAsinma} duvar -{balta.duvarAsinma} kutu +{balta.kutuOnarimi} kirilma {balta.kirilmaSansi}");
            Kontrol(Mathf.Approximately(balta.hafifAsinma, 3.5f) && Mathf.Approximately(balta.agirAsinma, 6f) && Mathf.Approximately(balta.kirilmaSansi, 0.08f),
                $"balta asinmasi prefabta 3.5 / 6, kirilma 0.08 (~{Mathf.FloorToInt(balta.azamiCan / balta.hafifAsinma)} sol / {Mathf.FloorToInt(balta.azamiCan / balta.agirAsinma)} sag tik)");
        }
        else Kontrol(false, "Resources/Balta prefabi bulunamadi");

        // ---- 1) koşu yorgunluğu: kuzey caddesinde kesintisiz shift
        Sonra(5, () =>
        {
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.5f, 80f));
            kosuAlani = true;
            girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
            L("kosu basladi (kuzey caddesi, z 26 -> 62, ucunda basa isinlanir)");
        });
        Kosulla(30, () => fpc.Kosuyor, () => L($"kosuyor; nefes {fpc.Dayaniklilik:F2}"));
        Sonra(75, () =>
        {
            Cek("1_kosu_cubugu");
            var h = HudGorunum.Aktif;
            Kontrol(h.KosuCubuguGorunur && h.KosuCubuguDoluluk > 0.45f && h.KosuCubuguDoluluk < 0.75f, $"kosarken HUD kosu cubugu gorunur, doluluk {h.KosuCubuguDoluluk:F2} (nefes {fpc.Dayaniklilik:F2})");
        });
        Kosulla(1, () => tukenmeAni > 0f, () =>
        {
            Kontrol(fpc.Yorgun && !fpc.Kosuyor && fpc.Dayaniklilik <= 0.05f, $"tukendi: yorgun {fpc.Yorgun}, kosuyor {fpc.Kosuyor}, nefes {fpc.Dayaniklilik:F2}");
            float sure = tukenmeAni - kosuBas;
            Kontrol(sure > 6.3f && sure < 8.2f, $"kesintisiz kosu {sure:F1} sn surdu (hedef ~7)");
            Kontrol(enYuksekHiz > 9.6f, $"kosu hizi {enYuksekHiz:F1} m/sn");
        });
        Sonra(30, () =>
        {
            Cek("1_yorgun");
            var h = HudGorunum.Aktif;
            Kontrol(h.KosuCubuguGorunur, "yorgunken cubuk gorunur (kizil nabiz + YORGUN)");
            Kontrol(!fpc.Kosuyor && Hiz < 6.3f, $"shift basiliyken yorgun: kosmuyor, hiz {Hiz:F1}");
        });
        Kosulla(1, () => geriGelisAni > 0f, () =>
        {
            float bekleme = geriGelisAni - tukenmeAni;
            Kontrol(bekleme > 3.8f && bekleme < 6.2f, $"shift basili tutulunca kosu {bekleme:F1} sn sonra geri geldi (gecikme 0.8 + esik 0.35 x 11 = ~4.7)");
            Kontrol(yorgunEnYuksekHiz < 6.3f, $"yorgunken en yuksek hiz {yorgunEnYuksekHiz:F1} m/sn");
            girdi.move = Vector2.zero; girdi.sprint = false;
            kosuAlani = false;
            L($"birakildi; nefes {fpc.Dayaniklilik:F2}");
            doldurmaBas = Time.time; doldurmaNefes = fpc.Dayaniklilik;
        });
        Kosulla(1, () => fpc.Dayaniklilik >= 0.995f, () =>
        {
            float sure = Time.time - doldurmaBas, beklenen = fpc.ToparlanmaGecikmesi + (1f - doldurmaNefes) * fpc.ToparlanmaSuresi;
            Kontrol(Mathf.Abs(sure - beklenen) < 1.2f, $"dururken {doldurmaNefes:F2} -> 1.00 doldu: {sure:F1} sn (beklenen ~{beklenen:F1})");
        });
        Sonra(45, () =>
        {
            var h = HudGorunum.Aktif;
            Kontrol(!h.KosuCubuguGorunur, "nefes dolunca cubuk sondu");
            Cek("1_dolu_cubuk_yok");
        });

        // ---- 2) şarjör kilidi (keleş)
        Sonra(5, () =>
        {
            gm.SilahiAnindaDegistir(0);
            var s = SilahTemel.Eldeki;
            L("eldeki silah: " + (s != null ? s.SilahAdı + " / " + s.GetType().Name : "YOK"));
        });
        Sonra(20, () =>
        {
            var s = SilahTemel.Eldeki;
            typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, Mathf.Max(1, s.SarjorKapasitesi / 2));
            typeof(SilahTemel).GetField("toplamMermi", O).SetValue(s, 90);
            L($"sarjor {s.SarjordakiMermi}/{s.SarjorKapasitesi}, yedek 90; kosuya basla");
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.5f, 80f));
            kosuBas = -1f; tukenmeAni = -1f; geriGelisAni = -1f; kosuyordu = false;
            kosuAlani = true;
            girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        });
        Kosulla(20, () => fpc.Kosuyor, () => { SilahTemel.TestSarjorIstegi = true; L("kosarken R istegi"); });
        Sonra(6, () =>
        {
            Kontrol(!SilahTemel.SarjorDegisiyorMu && fpc.Kosuyor, $"kosarken R sarjor baslatmadi (degisiyor {SilahTemel.SarjorDegisiyorMu}, kosuyor {fpc.Kosuyor})");
            var hud = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);
            var yazi = hud != null ? (TMPro.TextMeshProUGUI)typeof(GeriBildirimHUD).GetField("ipucuYazi", O).GetValue(hud) : null;
            Kontrol(yazi != null && yazi.text.Contains("şarjör"), "uyari yazisi: " + (yazi != null ? yazi.text : "-"));
            Cek("2_kosarken_R");
            girdi.sprint = false;
        });
        Sonra(15, () => { Kontrol(!fpc.Kosuyor, "shift birakildi, kosmuyor"); SilahTemel.TestSarjorIstegi = true; L("dururken R istegi"); });
        Sonra(6, () =>
        {
            Kontrol(SilahTemel.SarjorDegisiyorMu, $"dururken R sarjor baslatti (degisiyor {SilahTemel.SarjorDegisiyorMu})");
            girdi.sprint = true;
            sarjorBas = Time.time; kosuGorulmedi = true;
        });
        Kosulla(1, () => !SilahTemel.SarjorDegisiyorMu, () =>
        {
            Kontrol(kosuGorulmedi, $"sarjor degisirken ({Time.time - sarjorBas:F1} sn) shift basiliyken kosmadi (en yuksek hiz {sarjordaHiz:F1})");
            Cek("2_sarjorde_kosu_yok");
        });
        Kosulla(5, () => fpc.Kosuyor, () => Kontrol(fpc.Kosuyor, "sarjor bitince shift ile kosu geri geldi"));
        Sonra(5, () => { girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false; });

        // ---- 3) variller
        Sonra(10, () =>
        {
            Isinla(new Vector3(8f, 1f, -68.5f));
            Bak(new Vector3(8f, 1.2f, -38f));
            var hepsi = PatlayanVaril.Hepsi.Where(v => v != null).ToList();
            int ortadaVaril = hepsi.Count(v => !v.tup && Ortada(v.transform.position)), ortadaTup = hepsi.Count(v => v.tup && Ortada(v.transform.position));
            L($"PatlayanVaril: {hepsi.Count(v => !v.tup)} varil + {hepsi.Count(v => v.tup)} tup; orta seritte {ortadaVaril} varil + {ortadaTup} tup");
            Kontrol(ortadaVaril >= 10 && ortadaTup >= 8, "orta seritte en az 10 varil + 8 tup");
            foreach (var v in hepsi.Where(v => Ortada(v.transform.position)).OrderBy(v => v.transform.position.z))
                L($"  {(v.tup ? "tup  " : "varil")} {v.transform.position.x,6:F1} {v.transform.position.y,5:F2} {v.transform.position.z,6:F1}");
        });
        // 07.12 U4: gorev / dalga karti acikken isaretler gizlenir, sayim kart kapaninca
        Kosulla(15, () => !GeriBildirimHUD.DuyuruKartiAcik, () =>
        {
            var isaret = Object.FindObjectOfType<VarilIsaretleri>();
            L($"kart acik {GeriBildirimHUD.DuyuruKartiAcik}; VarilIsaretleri sayisi {Object.FindObjectsOfType<VarilIsaretleri>().Length}; {(isaret != null ? isaret.Durum : "-")}");
            Kontrol(isaret != null && isaret.GorunenSayisi >= 3, $"avludan kuzeye bakinca varil isaretleri gorunur ({(isaret != null ? isaret.GorunenSayisi : -1)})");
            Cek("3_varil_isaretleri");
            // en yakın öndeki varile nişan
            hedefVaril = PatlayanVaril.Hepsi.Where(v => v != null && !v.tup && Ortada(v.transform.position)).OrderBy(v => Vector3.Distance(v.transform.position, fpc.transform.position)).FirstOrDefault();
            if (hedefVaril != null) Bak(hedefVaril.Sinir().center);
        });
        Kosulla(6, () => !GeriBildirimHUD.DuyuruKartiAcik, () =>
        {
            var isaret = Object.FindObjectOfType<VarilIsaretleri>();
            string y = isaret != null ? isaret.NisanlananYazi : "";
            Kontrol(y.StartsWith("PATLAYICI"), $"nisanlayinca yazi: '{y}' (varil {(hedefVaril != null ? hedefVaril.transform.position.ToString("F1") : "-")})");
            Cek("3_varil_nisan");
        });
        Sonra(3, () =>
        {
            if (hedefVaril == null) { Kontrol(false, "ortada varil yok"); return; }
            // dibine iki zombi, sonra tutuştur
            var kalip = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f).ToArray();
            Vector3 m = hedefVaril.Sinir().center;
            for (int i = 0; i < 2; i++)
            {
                Cagir(gm, "DusmanOlustur", kalip[i % kalip.Length]);
                var d = Dusman.Hepsi.Last();
                var ajan = d.GetComponent<NavMeshAgent>();
                Vector3 p = m + (i == 0 ? Vector3.left : Vector3.right) * 1.6f;
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) ajan.Warp(h.position);
                zombiler.Add(d);
            }
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            hedefVaril.Tutustur(1.2f);
            L($"varil {m:F1} tutusturuldu, dibinde {zombiler.Count} zombi");
        });
        Sonra(12, () =>
        {
            var isaret = Object.FindObjectOfType<VarilIsaretleri>();
            L("kart acik " + GeriBildirimHUD.DuyuruKartiAcik);
            Kontrol(hedefVaril != null && hedefVaril.Yaniyor, "varil yaniyor");
            Kontrol(isaret != null && isaret.NisanlananYazi == "PATLIYOR!", $"isaret 'PATLIYOR!' ({(isaret != null ? isaret.NisanlananYazi : "-")})");
            Cek("3_varil_yaniyor");
        });
        Kosulla(1, () => hedefVaril == null || hedefVaril.Patladi, () => { L("patladi"); });
        Sonra(20, () =>
        {
            int olen = zombiler.Count(d => d == null || d.OlduMu);
            Kontrol(hedefVaril == null || hedefVaril.Patladi, "varil patladi");
            Kontrol(olen >= 1, $"dibindeki zombilerden {olen}/{zombiler.Count} oldu");
            Cek("3_varil_patlama");
        });
    }

    static float doldurmaBas, doldurmaNefes, sarjorBas, sarjordaHiz;
    static bool kosuGorulmedi;
    static PatlayanVaril hedefVaril;
    static readonly List<Dusman> zombiler = new List<Dusman>();
    static bool Ortada(Vector3 p) => p.x >= -16f && p.x <= 46f && p.z >= -48f && p.z <= -22f;
}
