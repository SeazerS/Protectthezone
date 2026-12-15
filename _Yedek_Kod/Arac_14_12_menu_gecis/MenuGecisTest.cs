using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): oyundan ana menuye donus takilmasi (14.12, kullanici: "main menu butonuna basinca ufak bir takilma, sonra menu").
// Oyun duraklatilir, ANA MENU iki kez basilir (cift tik). Her kare gercek sure olculur: 50 ms'den uzun (takilan) her karede bir onceki gorunen kare tam siyah
// olmali (takilma perdenin arkasinda), tek gecis, menu gelir, perde kalkar. -mgOut klasor [-mgSahne ...]
public static class MenuGecisTest
{
    static string cikti, sahne;
    static int kare, hata, tikKare = -1, bitisKare = -1;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static float oncekiGercek, oncekiKoyuluk, tikGercek, enUzun, siyahBas = -1f, siyahSon = -1f;
    static int uzunKare, gorunenUzun, enCokGecis;
    static string menuAdi, gorunenAd = "";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} g{Time.realtimeSinceStartup:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-mgOut") ?? "E:/ptz_out/menu_gecis";
        sahne = Arg("-mgSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            float simdi = Time.realtimeSinceStartup;
            float dt = simdi - oncekiGercek;
            if (kare == 150)
            {
                var gm = GameManager.Instance;
                menuAdi = (string)typeof(GameManager).GetField("anaMenuSahnesi", O).GetValue(gm);
                gm.GetType().GetMethod("PauseGame", O).Invoke(gm, null);
                L($"oyun duraklatildi: timeScale {Time.timeScale}, menu sahnesi '{menuAdi}'");
            }
            if (kare == 170)
            {
                var gm = GameManager.Instance;
                tikKare = kare; tikGercek = simdi;
                gm.AnaMenuyeDon();
                // cift tik: ikinci basis yok sayilmali
                gm.AnaMenuyeDon();
                L($"ANA MENU iki kez basildi: SahneGecisi.Suruyor {SahneGecisi.Suruyor}");
            }
            if (tikKare > 0 && kare > tikKare && bitisKare < 0)
            {
                int n = Object.FindObjectsOfType<SahneGecisi>().Length;
                enCokGecis = Math.Max(enCokGecis, n);
                // uzun kare: bir onceki gorunen kare tam siyah degilse takilma gorundu
                if (dt > 0.05f)
                {
                    uzunKare++;
                    enUzun = Mathf.Max(enUzun, dt);
                    if (oncekiKoyuluk < 0.99f) { gorunenUzun++; if (gorunenAd == "") gorunenAd = $"k{kare - tikKare} {dt * 1000f:F0} ms, onceki perde {oncekiKoyuluk:F2}, sahne {SceneManager.GetActiveScene().name}"; }
                }
                if (SahneGecisi.Koyuluk >= 0.99f) { if (siyahBas < 0f) siyahBas = simdi; siyahSon = simdi; }
                bool menude = SceneManager.GetActiveScene().name == menuAdi;
                if (menude && !SahneGecisi.Suruyor && n == 0)
                {
                    bitisKare = kare;
                    L($"menu geldi ve perde kalkti: tiktan {simdi - tikGercek:F2} sn, {kare - tikKare} kare");
                    Kontrol(enCokGecis == 1, $"cift tikta tek gecis (ayni anda en cok {enCokGecis} SahneGecisi; kapi 1)");
                    Kontrol(gorunenUzun == 0, $"takilma gorunmedi: 50 ms'den uzun {uzunKare} kare (en uzun {enUzun * 1000f:F0} ms), onceki kare siyah olmayan {gorunenUzun} (kapi 0; ilk: {gorunenAd})");
                    Kontrol(siyahBas > 0f, $"siyah perde {(siyahSon - siyahBas):F2} sn tuttu (kararma {SahneGecisi.Kararma} + acilma {SahneGecisi.Acilma} sn)");
                    Kontrol(simdi - tikGercek < 15f, $"menu 15 sn icinde geldi ({simdi - tikGercek:F2} sn)");
                }
                else if (simdi - tikGercek > 30f) { Kontrol(false, $"30 sn'de menu gelmedi (sahne {SceneManager.GetActiveScene().name}, Suruyor {SahneGecisi.Suruyor}, nesne {n})"); Bitir(); return; }
            }
            if (bitisKare > 0 && kare - bitisKare >= 30)
            {
                Kontrol(Object.FindObjectsOfType<SahneGecisi>().Length == 0 && !SahneGecisi.Suruyor && SahneGecisi.Koyuluk == 0f, "menude perde nesnesi kalmadi");
                Bitir();
                return;
            }
            oncekiGercek = simdi;
            oncekiKoyuluk = SahneGecisi.Koyuluk;
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }
}
