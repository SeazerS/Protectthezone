using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): silah degistirme animasyonu - kare kare poz, gorunen silah, mesgul; film seridi
// -sgOut <klasor> [-sgGiris]
public static class SilahGecisTest
{
    static string cikti;
    static bool girisli;
    static int kare, adim, adimKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Transform kok;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D kucuk, serit;
    static int seritSayac = -1, seritAdi;
    static int sonGorunen = -1;
    static int ihlal;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "gecis.txt"), sb.ToString(), new UTF8Encoding(false)); }

    public static void Run()
    {
        cikti = Arg("-sgOut") ?? "X:/silah_gecis";
        girisli = Array.IndexOf(Environment.GetCommandLineArgs(), "-sgGiris") >= 0;
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, !girisli);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}\n{st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Degistir(int i) => typeof(GameManager).GetMethod("WeaponsChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gm, new object[] { i });

    static List<int> Gorunen() => Enumerable.Range(0, gm.Weapons.Length).Where(i => gm.Weapons[i].GetComponentsInChildren<Renderer>(true).Any(r => r.enabled)).ToList();
    static int Aktif() => Enumerable.Range(0, gm.Weapons.Length).FirstOrDefault(i => gm.Weapons[i].GetComponent<SilahTemel>().silahAktif);

    static void Kaydet(string not)
    {
        float aci = kok.localEulerAngles.x; if (aci > 180f) aci -= 360f;
        var g = Gorunen();
        L($"  {not,-10} aci {aci,6:F1} y {kok.localPosition.y,6:F3} gorunen [{string.Join(",", g)}] aktif {Aktif()} mesgul {SilahDegistirme.Mesgul}");
        if (g.Count > 1) { ihlal++; L("  !!! iki silah birden gorunuyor"); }
        int tek = g.Count == 1 ? g[0] : -1;
        if (tek != sonGorunen && sonGorunen >= 0 && tek >= 0 && aci < 30f) { ihlal++; L($"  !!! silah gorus icindeyken degisti (aci {aci:F1})"); }
        if (tek >= 0) sonGorunen = tek;
    }

    static void SeritBaslat(int ad) { seritSayac = 0; seritAdi = ad; for (int i = 0; i < serit.width * serit.height; i++) { } }

    static void SeritKare()
    {
        if (seritSayac < 0) return;
        if (seritSayac % 2 == 0 && seritSayac / 2 < 10)
        {
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; kucuk.ReadPixels(new Rect(0, 0, 384, 216), 0, 0); kucuk.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            int n = seritSayac / 2;
            serit.SetPixels((n % 5) * 384, (1 - n / 5) * 216, 384, 216, kucuk.GetPixels());
        }
        seritSayac++;
        if (seritSayac >= 20)
        {
            serit.Apply();
            File.WriteAllBytes(Path.Combine(cikti, $"serit_{seritAdi}.jpg"), serit.EncodeToJPG(85));
            seritSayac = -1;
        }
    }

    static void Gec(int yeni) { adim = yeni; adimKare = kare; }
    static int K => kare - adimKare;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (gm == null)
            {
                if (kare < 10 || GameManager.Instance == null) return;
                gm = GameManager.Instance;
                foreach (var w in gm.Weapons) foreach (var an in w.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                cam = gm.benimCam;
                rt = new RenderTexture(384, 216, 24);
                kucuk = new Texture2D(384, 216, TextureFormat.RGB24, false);
                serit = new Texture2D(384 * 5, 216 * 2, TextureFormat.RGB24, false);
                L($"basladi girisli {girisli} degistirme {(SilahDegistirme.Instance != null)}");
                Gec(girisli ? 100 : 1);
                return;
            }
            if (kok == null && BombaAtici.Instance != null) kok = BombaAtici.Instance.SilahKoku;
            if (kok == null) return;
            // zombiler karismasin
            foreach (var d in Dusman.Hepsi.ToList()) if (d != null) Object.Destroy(d.gameObject);
            if (adim < 100) cam.transform.parent.rotation = Quaternion.Euler(0f, 180f, 0f);

            switch (adim)
            {
                case 1: // sahne basi: ele alma
                    if (K == 1) { L("== A sahne basi ElineAl (0.25 sn bekle + kalkis)"); }
                    Kaydet("basi");
                    if (K > 30 && !SilahDegistirme.Suruyor) Gec(2);
                    break;
                case 2: // keles -> pompali
                    if (K == 5) { L("== B keles -> pompali"); Degistir(1); SeritBaslat(1); }
                    if (K >= 5) { Kaydet("K->P"); SeritKare(); }
                    if (K > 40) { L($"  son: aci sifir {Mathf.Abs(kok.localEulerAngles.x) < 0.01f} konum sifir {kok.localPosition == Vector3.zero}"); Gec(3); }
                    break;
                case 3: // pompali -> sniper, inerken geri pompali
                    if (K == 5) { L("== C pompali -> sniper, 3 kare sonra geri pompali"); Degistir(3); }
                    if (K == 8) Degistir(1);
                    if (K >= 5) Kaydet("P-S-P");
                    if (K > 35) Gec(4);
                    break;
                case 4: // pompali -> sniper, kalkarken magnum
                    if (K == 5) { L("== D pompali -> sniper; sniper kalkarken magnum"); Degistir(3); }
                    if (K == 12) Degistir(2);
                    if (K >= 5) Kaydet("P-S-M");
                    if (K > 45) Gec(5);
                    break;
                case 5: // magnum -> sniper (yavas kalkis) serit
                    if (K == 5) { L("== E magnum -> sniper"); Degistir(3); SeritBaslat(2); }
                    if (K >= 5) { Kaydet("M->S"); SeritKare(); }
                    if (K > 40) Gec(6);
                    break;
                case 6: // ayni tusa basma
                    if (K == 5) { L("== F sniper elde, tekrar sniper tusu"); Degistir(3); }
                    if (K == 6) L($"  suruyor {SilahDegistirme.Suruyor} (false olmali)");
                    if (K > 10) Gec(7);
                    break;
                case 7: // tekerlek hizli: 3 kez
                    if (K == 5) { L("== G hizli uc degisim (keles, pompali, magnum) 2 kare arayla"); Degistir(0); }
                    if (K == 7) Degistir(1);
                    if (K == 9) Degistir(2);
                    if (K >= 5) Kaydet("hizli");
                    if (K > 45) { L($"  son aktif {Aktif()} (2 olmali), gorunen [{string.Join(",", Gorunen())}]"); Gec(99); }
                    break;
                case 100: // giris: atla, devri izle
                    var gs = Object.FindObjectOfType<GirisSahnesi>();
                    if (gs != null && GirisSahnesi.Oynuyor && gs.Zaman > 2f && !(bool)typeof(GirisSahnesi).GetField("atlandi", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gs))
                    {
                        typeof(GirisSahnesi).GetField("atlandi", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gs, true);
                        typeof(GirisSahnesi).GetField("atlaZamani", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gs, gs.Zaman);
                        L("== H giris atlandi");
                    }
                    if (!GirisSahnesi.Oynuyor && K > 5) { if (seritSayac < 0 && adimKare >= 0) { SeritBaslat(3); adimKare = -999999; } Kaydet("devir"); SeritKare(); }
                    if (kare > 900) Gec(99);
                    if (adimKare < 0 && !SilahDegistirme.Suruyor && seritSayac < 0) Gec(99);
                    break;
                default:
                    L($"BITTI ihlal {ihlal}");
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception e) { L("TEST HATASI " + e); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
    }
}
