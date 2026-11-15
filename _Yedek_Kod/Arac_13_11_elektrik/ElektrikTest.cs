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

// GECICI (sadece kopyada, ses kapali): sebeke kesintisi + jenerator onarimi + dalga molasi
// -etOut <klasor> -etSahne <sahne yolu>
public static class ElektrikTest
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
    static readonly float[] onarimAnlari = { 0.12f, 0.3f, 0.45f, 0.62f, 0.8f, 1.0f, 1.25f, 1.5f, 1.9f, 2.4f, 2.9f, 3.15f };
    static int onarimSira;
    static float barOnce;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-etOut") ?? "X:/elektrik/test";
        sahne = Arg("-etSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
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
            if (gm == null) Kur();
            // dalgadan gelen zombiler testi bozmasın
            if (adim < 9) foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static readonly List<Dusman> benim = new List<Dusman>();

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 500);
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        if (gm.gunSistemi != null) { gm.gunSistemi.Saat = 23.4f; L("saat " + gm.gunSistemi.SaatiAl() + " gece agirligi " + gm.gunSistemi.GeceAgirligi.ToString("F2")); }
        var s = ElektrikSebekesi.Aktif;
        var kablo = GameObject.Find("SebekeKablolari");
        L($"sebeke: {(s != null ? s.AcikSayisi + "/" + s.Toplam : "YOK")} tuketici, kablo {(kablo != null ? kablo.transform.childCount : 0)}; onarim {(JeneratorOnarim.Instance != null)}; kollar {(GameObject.Find("TamirKollari") != null)}; zorluk {Zorluk.Simdiki.ad} mola {Zorluk.Simdiki.dalgaArasi} onarim %{Zorluk.Simdiki.onarimMiktari * 100f:0} {Zorluk.Simdiki.onarimSuresi} sn");
        L($"oyuncu {fpc.transform.position:F1}; jeneratorler {string.Join(" ", gm.EnemyAttackPoint.Select(a => a.name + a.transform.position.ToString("F1")))}");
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

    static Vector3 Orta()
    {
        Vector3 o = Vector3.zero;
        foreach (var a in gm.EnemyAttackPoint) o += a.transform.position;
        return o / gm.EnemyAttackPoint.Length;
    }

    static string Sebeke()
    {
        var s = ElektrikSebekesi.Aktif;
        int yanan = 0, toplam = 0;
        foreach (var l in Object.FindObjectsOfType<SokakLambasi>()) { toplam++; if (l.Parlaklik > 0.3f) yanan++; }
        string jen = "";
        var sn = SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).ToList();
        for (int j = 0; j < sn.Count; j++) jen += $" {sn[j].harf}:hasar%{sn[j].Hasar * 100f:0}/can%{sn[j].KendiCan * 100f:0}/lamba{(s != null ? s.JeneratorDurumu(j) : "-")}";
        return $"bar %{gm.AttackHeal * 100f:0} sebeke {(s != null ? s.AcikSayisi + "/" + s.Toplam : "-")} yanan lamba {yanan}/{toplam} |{jen}";
    }

    static SavunmaNoktasi Nokta(int i) => SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).ElementAtOrDefault(i);
    static YankiProtokolu Yanki => (YankiProtokolu)gm.GetType().GetField("yanki", O).GetValue(gm);
    static string YankiDurum() => Yanki != null ? $"yanki sahada {Yanki.YankiSayisi}, kayit {Yanki.KayitSuruyor}" : "yanki yok";

    static void Adimlar()
    {
        var jo = JeneratorOnarim.Instance;
        switch (adim)
        {
            case 0:
                if (G == 1) { Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); }
                if (G == 40) { etiket = "guc_100"; Cek(cam); L("baslangic: " + Sebeke()); Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, 16f)); Bak(180f, 2f); }
                if (G == 55) { etiket = "guc_100_kuzeyden"; Cek(cam); Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); Sonraki(); }
                break;
            case 1:
                // hasar sadece A'ya: B'nin lambalari yanik kalmali
                if (G == 1) { L("baslangic " + YankiDurum()); gm.AttackHealtBar(0.30f, Nokta(0)); }
                if (G == 75) { etiket = "guc_70_A"; Cek(cam); L("A'ya 0.30 hasar: " + Sebeke()); gm.AttackHealtBar(0.15f, Nokta(1)); }
                if (G == 150) { etiket = "guc_55_AB"; Cek(cam); L("B'ye 0.15 hasar: " + Sebeke()); gm.AttackHealtBar(0.30f, Nokta(0)); }
                if (G == 225) { etiket = "guc_25"; Cek(cam); L("A'ya 0.30 daha: " + Sebeke()); Bak(-70f, -4f); }
                if (G == 235) { etiket = "guc_10_bati"; Cek(cam); Bak(70f, -4f); }
                if (G == 245) { etiket = "guc_10_dogu"; Cek(cam); Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, 16f)); Bak(180f, 2f); }
                if (G == 260) { etiket = "guc_10_kuzeyden"; Cek(cam); Sonraki(); }
                break;
            case 2:
                // onarim: A jeneratorunun onunde (kuzeyinde), guneye bakarak
                if (G == 1)
                {
                    var ap = gm.EnemyAttackPoint[0].transform.position;
                    // oyuncu jeneratörün dibine kadar gelir (küçük jeneratörde aşağı bakar)
                    bool kucuk = sahne.Contains("Karantina");
                    Tasi(ap + new Vector3(0f, 0f, kucuk ? 1.5f : 2.1f));
                    Bak(180f, kucuk ? 38f : 14f);
                }
                if (G == 20) { etiket = "istem"; Cek(cam); }
                if (G == 22)
                {
                    barOnce = gm.AttackHeal;
                    bool ok = jo != null && jo.TestBaslat();
                    L($"onarim basladi {ok}; bar once %{barOnce * 100f:0}");
                    if (!ok) { Sonraki(); break; }
                    onarimSira = 0;
                    Sonraki();
                }
                break;
            case 3:
                if (jo != null && jo.Onariyor && onarimSira < onarimAnlari.Length && jo.TestZaman >= onarimAnlari[onarimSira])
                {
                    etiket = "onarim_" + onarimAnlari[onarimSira].ToString("0.00");
                    Cek(cam);
                    L($"onarim t{jo.TestZaman:F2} kol {jo.TestKolZamani:F2} onarilan +%{jo.OturumOnarilan * 100f:0} bar %{gm.AttackHeal * 100f:0} A hasar %{Nokta(0).Hasar * 100f:0} silahMesgul {JeneratorOnarim.Mesgul} hareketKilidi {JeneratorOnarim.HareketKilidi}");
                    onarimSira++;
                }
                if (jo != null && !JeneratorOnarim.Mesgul && G > 30)
                {
                    L($"onarim bitti: bar %{barOnce * 100f:0} -> %{gm.AttackHeal * 100f:0}; {Sebeke()}");
                    Sonraki();
                }
                if (G > 400) { L("onarim bitmedi? " + Sebeke()); Sonraki(); }
                break;
            case 4:
                if (G == 10) { etiket = "onarim_sonra_istem"; Cek(cam); }
                if (G == 60) { L("onarimdan 2 sn sonra: " + Sebeke()); Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); }
                if (G == 75) { etiket = "onarim_sonra_genel"; Cek(cam); Sonraki(); }
                break;
            case 5:
                // ikinci kez A: sogumada olmali; sonra B: hasari %15, %15'te SAGLAM diye erken bitmeli
                if (G == 1) { var ap = gm.EnemyAttackPoint[0].transform.position; Tasi(ap + new Vector3(0f, 0f, 1.8f)); Bak(180f, 24f); }
                if (G == 15) { bool ok = jo != null && jo.TestBaslat(); L("ikinci onarim denemesi A (sogumada olmali) basladi mi: " + ok); etiket = "istem_soguyor"; Cek(cam); }
                if (G == 20) { if (JeneratorOnarim.Mesgul) L("UYARI: sogumada onarim basladi"); var ap = gm.EnemyAttackPoint[1].transform.position; Tasi(ap + new Vector3(0f, 0f, 1.8f)); Bak(180f, 24f); }
                if (G == 35) { bool ok = jo != null && jo.TestBaslat(); L($"B onarimi basladi {ok} (B hasar %{Nokta(1).Hasar * 100f:0}); " + Sebeke()); }
                if (G > 35 && G < 400 && jo != null && !JeneratorOnarim.Mesgul) { L($"B onarimi bitti: {Sebeke()}"); etiket = "B_saglam"; Cek(cam); Sonraki(); }
                if (G >= 400) { L("B onarimi bitmedi? " + Sebeke()); Sonraki(); }
                break;
            case 6:
                // dalga molasi: son zombi olunce
                if (G == 1)
                {
                    gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 1);
                    var kalip = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(x => x != null);
                    gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
                    var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
                    benim.Add(d);
                    d.Death();
                    Vector3 o = Orta(); Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f);
                }
                if (G == 30) { etiket = "mola_1s"; Cek(cam); L($"mola acik {(DalgaMolasi.Aktif != null && DalgaMolasi.Aktif.Acik)} kalan {(DalgaMolasi.Aktif != null ? DalgaMolasi.Aktif.Kalan : -1f):F1}; {YankiDurum()} (molada yanki OLMAMALI, kayit DURMALI)"); }
                if (G == 250) { etiket = "mola_8s"; Cek(cam); L($"mola 8 sn: acik {(DalgaMolasi.Aktif != null && DalgaMolasi.Aktif.Acik)} kalan {(DalgaMolasi.Aktif != null ? DalgaMolasi.Aktif.Kalan : -1f):F1}; {YankiDurum()}"); }
                if (G == 252) { if (DalgaMolasi.Aktif != null) DalgaMolasi.Aktif.TestAtla(); }
                if (G == 262) { L($"ENTER sonrasi: mola acik {(DalgaMolasi.Aktif != null && DalgaMolasi.Aktif.Acik)} dalgaBaslangic {(float)gm.GetType().GetField("dalgaBaslangic", O).GetValue(gm):F1} simdi {Time.time:F1}; {YankiDurum()} (dalga basladi: yanki sahada, kayit suruyor)"); etiket = "mola_atlandi"; Cek(cam); Sonraki(); }
                break;
            case 7:
                if (G == 60) { L("zombiler dogdu mu: " + Dusman.Hepsi.Count(d => d != null && !benim.Contains(d))); L("son: " + Sebeke() + "; " + YankiDurum()); etiket = "yanki"; Cek(cam); Bitir(); }
                break;
        }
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
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(90));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
