using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): boss giris videosu surerken boss disindaki zombiler donuyor mu, video bitince kaldiklari yerden suruyor mu.
// SampleScene son dalga: jeneratorun dibine 3 zombi (vuruyor), yolda 4 zombi (yuruyor), sonra boss (BatchtaOyna). -bdOut <klasor> [-bdSahne ...]
public static class BossDonmaTest
{
    static string cikti, sahne;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Dusman boss;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2} saat{Dusman.Saat:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object F(string ad) => typeof(GameManager).GetField(ad, O).GetValue(gm);
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-bdOut") ?? "E:/ptz_out/boss_donma";
        sahne = Arg("-bdSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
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
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 1500) return;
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

    class Iz { public Dusman d; public Vector3 konum; public float animT; public int durum; public bool vuruyor; }
    static readonly List<Iz> izler = new List<Iz>();
    static float barBas, barVideo;
    static int sayiBas, dogmaBas;
    static bool videoBasladi, videoBitti;
    static int videoKare, videoBitisKare;
    static float enCokKayma, enCokAnim, barFark;
    static int yeniZombi;
    static float saatBas;
    static int vurusSayisi;

    static void Kur()
    {
        gm = GameManager.Instance;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        S("currentStageIndex", son);
        L($"sahne {sahne}, dalga {son + 1} ({gm.Stages[son].asamaAdi}), boss {gm.Stages[son].bossPrefab?.name}");
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // dalga başlasın (mola atlansın)
        Kosulla(10, () => GirisSahnesi.Oynuyor == false, () => S("dalgaBaslangic", Time.time));
        Sonra(20, () =>
        {
            // normal zombiler: 3'ü jeneratörün dibine, 4'ü 25-40 m uzağa
            var kalip = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f).ToArray();
            var hedef = gm.EnemyAttackPoint[0].transform.position;
            for (int i = 0; i < 7; i++)
            {
                Cagir(gm, "DusmanOlustur", kalip[i % kalip.Length]);
                var d = Dusman.Hepsi.Last();
                var ajan = d.GetComponent<NavMeshAgent>();
                Vector3 yon = Quaternion.Euler(0f, i * 51f, 0f) * Vector3.forward;
                Vector3 p = hedef + yon * (i < 3 ? 2.5f : 25f + i * 4f);
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 6f, NavMesh.AllAreas)) ajan.Warp(h.position);
            }
            L($"yerlestirildi: {Dusman.Hepsi.Count} zombi; jenerator {hedef:F1}");
        });
        // dibe konanlar vurmaya başlasın, yoldakiler yürüsün
        Kosulla(30, () => Dusman.Hepsi.Count(d => d != null && d.VuruyorMu) >= 2, () =>
        {
            L($"vuranlar {Dusman.Hepsi.Count(d => d != null && d.VuruyorMu)}, bar {gm.AttackHeal:F3}");
            Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab);
            boss = Dusman.Hepsi.First(d => d.GetComponent<BossZombi>() != null);
            // batch'te görünmeyen animatör kemik yazmaz (T pozu): testte hep canlı
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            L("boss dogdu: " + boss.name + " " + boss.transform.position.ToString("F1"));
        });
        Kosulla(5, () => BossGirisi.Oynuyor, () => { });
        Kosulla(5, () => videoBitti, () => L("video bitti"));
        Sonra(150, () =>
        {
            // video bitince: yürüyenler ilerledi mi, vuranlar vuruyor mu, bar iniyor mu, doğma sürüyor mu
            float yol = 0f; int yuruyen = 0, ilerleyen = 0;
            foreach (var iz in izler)
            {
                if (iz.d == null || iz.d.OlduMu) continue;
                if (!iz.vuruyor)
                {
                    yuruyen++;
                    float m = Vector3.Distance(iz.d.transform.position, iz.konum);
                    yol += m;
                    if (m > 0.5f) ilerleyen++;
                }
            }
            Kontrol(!Dusman.DunyaDonuk, "video sonrasi dunya donuk degil");
            Kontrol(yuruyen == 0 || ilerleyen >= yuruyen - 1, $"video sonrasi 5 sn'de yuruyenler ilerledi ({ilerleyen}/{yuruyen}, toplam {yol:F1} m)");
            Kontrol(gm.AttackHeal < barVideo - 0.001f, $"video sonrasi vuranlar yine vuruyor: bar {barVideo:F3} -> {gm.AttackHeal:F3}");
            Kontrol(Dusman.Saat > saatBas + 2f, $"zombi saati yine akiyor ({saatBas:F2} -> {Dusman.Saat:F2})");
            int dogan = Convert.ToInt32(F("dalgadaSpawnlanan"));
            L($"video sonrasi dalgada dogan {dogan} (videoda {dogmaBas}), canli {Dusman.Hepsi.Count}");
        });
    }

    // her kare: video başlayınca izleri al, sürerken kayma / animasyon / bar / doğma ölç
    static void Izle()
    {
        // video başlayana kadar jeneratör tam kalsın (Karantina'da boss açığa çıkana dek dibe konan zombiler çubuğu bitiriyordu)
        if (!videoBasladi && !BossGirisi.Oynuyor && gm != null && gm.AttackHeal < 0.95f)
        {
            SavunmaNoktasi.HasarSifirla();
            typeof(GameManager).GetMethod("BarYenile", O).Invoke(gm, null);
        }
        if (!videoBasladi && BossGirisi.Oynuyor)
        {
            videoBasladi = true;
            videoKare = kare;
            barBas = gm.AttackHeal;
            sayiBas = Dusman.Hepsi.Count;
            dogmaBas = Convert.ToInt32(F("dalgadaSpawnlanan"));
            saatBas = Dusman.Saat;
            foreach (var d in Dusman.Hepsi)
            {
                if (d == null || d == boss || d.OlduMu) continue;
                var an = d.GetComponent<Animator>();
                var st = an.GetCurrentAnimatorStateInfo(0);
                izler.Add(new Iz { d = d, konum = d.transform.position, animT = st.normalizedTime, durum = st.fullPathHash, vuruyor = d.VuruyorMu });
            }
            L($"VIDEO BASLADI: timeScale {Time.timeScale:F2}, dunya donuk {Dusman.DunyaDonuk}, {izler.Count} zombi izleniyor ({izler.Count(i => i.vuruyor)} vuruyor), bar {barBas:F3}, dogan {dogmaBas}");
            Kontrol(Dusman.DunyaDonuk, "video basinda dunya donuk");
            Kontrol(!boss.Donuk, "boss donuk degil");
            Cek("v0_basi");
            return;
        }
        if (videoBasladi && !videoBitti)
        {
            if (BossGirisi.Oynuyor)
            {
                // ilk karede donma uygulanıyor: bir kare sonrasından ölç
                if (kare <= videoKare + 1) return;
                foreach (var iz in izler)
                {
                    if (iz.d == null || iz.d.OlduMu) continue;
                    enCokKayma = Mathf.Max(enCokKayma, Vector3.Distance(iz.d.transform.position, iz.konum));
                    var st = iz.d.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
                    if (st.fullPathHash == iz.durum) enCokAnim = Mathf.Max(enCokAnim, Mathf.Abs(st.normalizedTime - iz.animT));
                    else enCokAnim = Mathf.Max(enCokAnim, 1f);
                }
                barFark = Mathf.Max(barFark, Mathf.Abs(gm.AttackHeal - barBas));
                yeniZombi = Mathf.Max(yeniZombi, Convert.ToInt32(F("dalgadaSpawnlanan")) - dogmaBas);
                int g = kare - videoKare;
                if (g == 60 || g == 150 || g == 240) Cek($"v{g:000}");
                return;
            }
            videoBitti = true;
            videoBitisKare = kare;
            barVideo = gm.AttackHeal;
            L($"VIDEO BITTI: {(kare - videoKare) / 30f:F1} sn surdu, timeScale {Time.timeScale:F2}, dunya donuk {Dusman.DunyaDonuk}");
            Kontrol(enCokKayma < 0.03f, $"videoda zombiler yerinden oynamadi (en cok {enCokKayma * 100f:F1} cm)");
            Kontrol(enCokAnim < 0.02f, $"videoda zombi animasyonu durdu (normalize zaman farki en cok {enCokAnim:F3})");
            Kontrol(barFark < 1e-4f, $"videoda jenerator hasar almadi (fark {barFark:F4})");
            Kontrol(yeniZombi == 0, $"videoda yeni zombi dogmadi ({yeniZombi})");
            foreach (var iz in izler) if (iz.d != null && !iz.d.OlduMu) iz.konum = iz.d.transform.position;
        }
    }

    static RenderTexture rt;
    static Texture2D tex;
    static void Cek(string ad)
    {
        var c = Camera.main;
        if (c == null) return;
        if (rt == null) { rt = new RenderTexture(960, 540, 24); tex = new Texture2D(960, 540, TextureFormat.RGB24, false); }
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }
}
