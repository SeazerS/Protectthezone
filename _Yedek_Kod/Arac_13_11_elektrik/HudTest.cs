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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): yeni HUD kareleri (savunma paneli + jenerator cubuklari, dalga seridi, mermi paneli, kaynak
// satirlari, kitsiz onarim istemi, balta paneli) ve ana menu NASIL OYNANIR sayfasi
// -htOut <klasor> -htSahne <sahne> [-htMenu]
public static class HudTest
{
    static string cikti, sahne;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";
    static bool menu;
    static readonly List<Dusman> benim = new List<Dusman>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-htOut") ?? "X:/elektrik/hud";
        sahne = Arg("-htSahne") ?? "Assets/Scenes/SampleScene.unity";
        menu = Environment.GetCommandLineArgs().Contains("-htMenu");
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        if (!menu)
        {
            GameManager.YeniOyunHazirla();
            typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        }
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 45) return;
            if (menu) { MenuAdimlari(); return; }
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 18);
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        if (gm.gunSistemi != null) gm.gunSistemi.Saat = 23.4f;
        L($"hud {(HudGorunum.Kuruldu)}; kit {gm.OnarimKiti}; sebeke {(ElektrikSebekesi.Aktif != null ? ElektrikSebekesi.Aktif.Toplam : 0)}");
        adimBas = kare;
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Bak(float yaw, float pitch)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Tasi(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f;
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static SavunmaNoktasi Nokta(int i) => SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).ElementAtOrDefault(i);
    static void Silah(int i) => gm.GetType().GetMethod("SilahiAnindaDegistir", O).Invoke(gm, new object[] { i });

    static void Adimlar()
    {
        var jo = JeneratorOnarim.Instance;
        switch (adim)
        {
            case 0:
                if (G == 1) { Vector3 o = Vector3.zero; foreach (var a in gm.EnemyAttackPoint) o += a.transform.position; o /= gm.EnemyAttackPoint.Length; Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); }
                if (G == 50) { etiket = "hud_baslangic"; Cek(cam); gm.AttackHealtBar(0.30f, Nokta(0)); }
                if (G == 110) { etiket = "hud_A_hasar"; Cek(cam); gm.AttackHealtBar(0.12f, Nokta(1)); Silah(1); }
                if (G == 150) { etiket = "hud_pompali"; Cek(cam); Silah(3); }
                if (G == 180) { etiket = "hud_sniper"; Cek(cam); Silah(gm.Weapons.Length - 1); }
                if (G == 210) { etiket = "hud_balta"; Cek(cam); Silah(0); Sonraki(); }
                break;
            case 1:
                // onarim: kit harcanir; sonra kitsiz istem
                if (G == 1) { var ap = gm.EnemyAttackPoint[0].transform.position; Tasi(ap + new Vector3(0f, 0f, 2.1f)); Bak(180f, 14f); }
                if (G == 20) { etiket = "istem_kitli"; Cek(cam); L($"kit once {gm.OnarimKiti}"); bool ok = jo != null && jo.TestBaslat(); L($"onarim basladi {ok}, kit simdi {gm.OnarimKiti}"); }
                if (G == 50) { etiket = "onariyor"; Cek(cam); }
                if (G > 50 && jo != null && !JeneratorOnarim.Mesgul) { L($"onarim bitti: bar %{gm.AttackHeal * 100f:0} A hasar %{Nokta(0).Hasar * 100f:0} kit {gm.OnarimKiti}"); Sonraki(); }
                if (G > 400) { L("onarim bitmedi?"); Sonraki(); }
                break;
            case 2:
                if (G == 1) { Kaynaklar.Ayarla(Kaynaklar.Saglik, 0); gm.HealthCounter.text = "0"; }
                if (G == 15) { bool ok = jo != null && jo.TestBaslat(); L($"kitsiz onarim denemesi basladi mi: {ok} (false olmali)"); etiket = "istem_kitsiz"; Cek(cam); }
                if (G == 20) { Kaynaklar.Ayarla(Kaynaklar.Saglik, 2); gm.HealthCounter.text = "2"; Sonraki(); }
                break;
            case 3:
                // mola + sayac + fener
                if (G == 1)
                {
                    gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 1);
                    var kalip = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(x => x != null);
                    gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
                    var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
                    benim.Add(d);
                    d.Death();
                    Vector3 o = Vector3.zero; foreach (var a in gm.EnemyAttackPoint) o += a.transform.position; o /= gm.EnemyAttackPoint.Length; Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f);
                    var fener = Object.FindObjectOfType<ElFeneri>();
                    if (fener != null) fener.GetType().GetMethod("Ac", O).Invoke(fener, new object[] { true });
                }
                if (G == 260) { etiket = "hud_mola_fener"; Cek(cam); L("son: hata " + hata); Bitir(); }
                break;
        }
    }

    static void MenuAdimlari()
    {
        var m = Object.FindObjectOfType<AnaMenu>();
        var c = Camera.main;
        if (m == null || c == null) { if (kare > 200) { L("menu yok"); Bitir(); } return; }
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = c;
            cv.planeDistance = c.nearClipPlane * 1.5f;
        }
        if (kare == 60) { etiket = "menu_ana"; Cek(c); m.NasilOynanir(); }
        if (kare == 80) { etiket = "menu_nasil"; Cek(c); L("menu kareleri alindi, hata " + hata); Bitir(); }
    }

    static void Cek(Camera c)
    {
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(92));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
