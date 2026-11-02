using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): giris sahnesi kare alma + devir kontrolu
// -gtOut <klasor> -gtSahne <yol> -gtAralik <sn> [-gtAtla <sn>] [-gtBas <sn>] [-gtSon <sn>]
public static class GirisTest
{
    static string cikti, sahne;
    static int kare;
    static RenderTexture rt;
    static Texture2D tex;
    static float aralik = 0.5f, sonraki, atlaAni = -1f, bas = 0f, son = 999f;
    static int gen = 1280, yuk = 720;
    static bool girisGordu, bitisLogu, iptalEdildi;
    static int bitisKaresi;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static float F(string s, float yoksa) => s != null ? float.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : yoksa;
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-gtOut") ?? "X:/giris/test";
        sahne = Arg("-gtSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        aralik = F(Arg("-gtAralik"), 0.5f);
        atlaAni = F(Arg("-gtAtla"), -1f);
        bas = F(Arg("-gtBas"), 0f);
        son = F(Arg("-gtSon"), 999f);
        sonraki = bas;
        gen = (int)F(Arg("-gtG"), 1280f);
        yuk = (int)F(Arg("-gtY"), 720f);
        GirisArayuzu.testOrani = gen / (float)yuk;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Warning) L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault());
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                rt = new RenderTexture(gen, yuk, 24);
                tex = new Texture2D(gen, yuk, TextureFormat.RGB24, false);
                return;
            }
            var g = GirisSahnesi.Aktif;
            if (g != null)
            {
                girisGordu = true;
                if (atlaAni >= 0f && g.Zaman >= atlaAni)
                {
                    typeof(GirisSahnesi).GetField("atlandi", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(g, true);
                    typeof(GirisSahnesi).GetField("atlaZamani", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(g, g.Zaman);
                    L("ATLA istendi t=" + g.Zaman.ToString("F2"));
                    atlaAni = -1f;
                }
                float iptal = F(Arg("-gtIptal"), -1f);
                if (iptal >= 0f && g.Zaman >= iptal && !iptalEdildi)
                {
                    iptalEdildi = true;
                    L("IPTAL (Sonlandir) t=" + g.Zaman.ToString("F2"));
                    typeof(GirisSahnesi).GetMethod("Sonlandir", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(g, null);
                    return;
                }
                if (g.Zaman >= sonraki && g.Zaman <= son)
                {
                    Cek("g_" + g.Zaman.ToString("00.00").Replace(',', '.'), g);
                    sonraki += aralik;
                    var a0 = g.AktorAl(0);
                    if (a0 != null && g.Zaman > 12f)
                    {
                        var st = a0.animator.GetCurrentAnimatorStateInfo(0);
                        L($"  aktor0: hiz={a0.Hiz:F2} kalan={a0.Kalan:F2} konum={a0.transform.position:F2} animHiz={a0.animator.speed:F2} walk={st.IsName("Walk")} scream={st.IsName("Scream")} saldiri={st.IsName("Saldiri")} norm={st.normalizedTime:F2} gecis={a0.animator.IsInTransition(0)}");
                    }
                }
                return;
            }
            if (!girisGordu && kare > 60) { L("giris hic baslamadi"); Bitir(2); return; }
            if (!girisGordu) return;

            // giris bitti: devir sonrasi durumu yaz
            if (!bitisLogu)
            {
                bitisLogu = true;
                bitisKaresi = kare;
                Durum("giris bitti");
            }
            if (kare - bitisKaresi == 30 || kare - bitisKaresi == 120 || kare - bitisKaresi == 300) { Durum("+" + (kare - bitisKaresi) / 30f + " sn"); Cek("devir_" + (kare - bitisKaresi), null); }
            if (Arg("-gtYeniden") != null)
            {
                if (kare - bitisKaresi == 100) { L("RestartGame cagriliyor"); GameManager.Instance.RestartGame(); }
                if (kare - bitisKaresi == 101) L("yeniden: Aktif=" + (GirisSahnesi.Aktif != null) + " Oynuyor=" + GirisSahnesi.Oynuyor);
                if (kare - bitisKaresi == 160) { Durum("yeniden yuklenmis sahne +2 sn"); Cek("yeniden_160", null); }
                if (kare - bitisKaresi > 320) { L("yeniden: giris tekrar oynadi mi? Aktif=" + (GirisSahnesi.Aktif != null)); Bitir(0); }
                return;
            }
            if (kare - bitisKaresi > 300) Bitir(0);
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    static void Durum(string etiket)
    {
        var gm = GameManager.Instance;
        var cam = Camera.main;
        var brain = cam.GetComponent<CinemachineBrain>();
        var vcam = Object.FindObjectOfType<CinemachineVirtualCamera>();
        int silahGorunen = gm.Weapons.Sum(w => w.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled));
        var tuvaller = Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas).Select(c => c.name + ":" + c.enabled);
        L($"DURUM {etiket}: Oynuyor={GirisSahnesi.Oynuyor} Sure={GirisSahnesi.Sure:F2} paused={GameManager.isGamePaused} timeScale={Time.timeScale} imlec={Cursor.lockState} " +
          $"brain={(brain != null && brain.enabled)} kamera={cam.transform.position:F2} don={cam.transform.eulerAngles:F1} fov={cam.fieldOfView:F1} focal={cam.focalLength:F1} sensor={cam.sensorSize} fizik={cam.usePhysicalProperties} " +
          $"vcamPoz={(vcam != null ? vcam.State.FinalPosition.ToString("F2") : "-")} silahGorunen={silahGorunen} tuvaller=[{string.Join(", ", tuvaller)}] " +
          $"dusman={Dusman.Hepsi.Count} sayac='{gm.EnemyCounter.text}' cubuk={gm.HealtBar.fillAmount:F2} kutu(H/A/G)={gm.HealthBox.enabled}/{gm.AmmoBox.enabled}/{gm.GranateBoxSpawner.enabled} " +
          $"gece={(gm.gunSistemi != null ? gm.gunSistemi.SaatiAl() : "-")} giris-aktor={Object.FindObjectsOfType<GirisAktor>().Length} efekt={(GameObject.Find("GirisEfekti") != null)} " +
          $"lambaKisik={Object.FindObjectsOfType<SokakLambasi>().Count(l => l.disCarpan != 1f)} uyariLambasi={SavunmaNoktasi.Hepsi.Count(s => GameObject.Find("UyariLambasi_" + s.name) != null)}/{SavunmaNoktasi.Hepsi.Count} " +
          $"yagmur={(GameObject.Find("GirisYagmur") != null)} girisEfektleri={(GameObject.Find("GirisEfektleri") != null)} girisIsigi={Object.FindObjectsOfType<Light>().Count(l => l.name.StartsWith("Giris"))}");
    }

    static void Cek(string ad, GirisSahnesi g)
    {
        var cam = Camera.main;
        Canvas tuval = g != null ? g.ArayuzTuvali : null;
        if (tuval != null)
        {
            tuval.renderMode = RenderMode.ScreenSpaceCamera;
            tuval.worldCamera = cam;
            tuval.planeDistance = 0.5f;
            Canvas.ForceUpdateCanvases();
        }
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        if (tuval != null) tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        if (g != null) L($"kare {ad}: kamera={cam.transform.position:F2} fov={cam.fieldOfView:F1} aktor={Object.FindObjectsOfType<GirisAktor>().Length}");
    }

    static void Bitir(int kod)
    {
        L("bitti kod=" + kod);
        EditorApplication.Exit(kod);
    }
}
