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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 11.11 balta cani - asinma, kirilma, otomatik silah donusu, kirik secilemez, kutu onarimi, HUD. -bcOut <klasor>
public static class BaltaCanTest
{
    static string cikti;
    static int kare, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Balta balta;
    static int vurulduSayisi, kirildiSayisi;
    static float onceki;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-bcOut") ?? "X:/balta_can_test";
        Directory.CreateDirectory(cikti);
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
        SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => { if (s is Balta) vurulduSayisi++; };
        Balta.Kirildi += b => kirildiSayisi++;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static bool adimda;
    static int eklemeYeri;
    static void Ekle((int, Func<bool>, Action) x) { if (adimda) isler.Insert(eklemeYeri++, x); else isler.Add(x); }
    static void Sonra(int bekle, Action a) { Ekle((bekle, null, a)); }
    static void Kosulla(int bekle, Func<bool> k, Action a) { Ekle((bekle, k, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { adimBas = 40; Kur(); return; }
            if (kare < 40) return;
            if (isler.Count == 0) { Bitir(hata == 0 ? 0 : 1); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 300) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adimda = true;
            eklemeYeri = 0;
            adim.is_();
            adimda = false;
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
    static GameObject Kalip() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari <= 0f)
        .OrderBy(p => Mathf.Abs(p.GetComponent<Dusman>().heal - 100f)).First();
    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject); }
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static string Ipucu()
    {
        var h = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);
        var y = h != null ? Al<TextMeshProUGUI>(h, "ipucuYazi") : null;
        return y != null ? y.text : "";
    }
    static Transform CanKok() => balta.KalanMermi != null ? balta.KalanMermi.transform.parent.Find("BaltaCani") : null;
    static string CanYazisi() { var k = CanKok(); var y = k != null ? k.Find("Yuzde") : null; return y != null ? y.GetComponent<TextMeshProUGUI>().text : "-"; }
    static void CanAyarla(float c) => Yaz(balta, "can", c);

    static void Cek(string ad)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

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
        // arayüz silahın önünde kalsın
        kanvas.planeDistance = cam.nearClipPlane * 1.5f;
        cam.cullingMask |= 1 << 5;
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Cagir(gm, "LoadStage", 0, 2f, false);
        gm.StopAllCoroutines();

        balta = gm.Balta;
        baslangic = fpc.transform.position;
        Kontrol(balta != null && gm.Weapons.Last() == balta.gameObject, "GameManager.Balta = son silah");
        Kontrol(balta.azamiCan == 100f && balta.Can == 100f && !balta.Kirik, $"can dolu baslar ({balta.Can:F0}/{balta.azamiCan:F0}), asinma {balta.hafifAsinma}/{balta.agirAsinma}/{balta.ekHedefAsinma}/{balta.duvarAsinma}, kutu %{balta.kutuOnarimi * 100f:F0}");

        AcikYoneDon();
        Sonra(10, () => Cagir(gm, "WeaponsChanged", 4));
        Kosulla(5, () => !SilahDegistirme.Suruyor && balta.silahAktif, () =>
        {
            var kok = CanKok();
            Kontrol(kok != null && kok.gameObject.activeInHierarchy, "balta elde: can paneli acik");
            Kontrol(!balta.KalanMermi.gameObject.activeSelf, "mermi sayilari gizli");
            Kontrol(CanYazisi() == "%100", "can yazisi %100: " + CanYazisi());
            Kontrol(Al<int>(gm, "baltadanOnce") == 0, "baltadan once keles (" + Al<int>(gm, "baltadanOnce") + ")");
            Cek("00_can_dolu");
        });
        Sonra(5, AgirTesti);
    }

    static void AcikYoneDon()
    {
        float enIyi = -1f; float yaw = 0f;
        for (int i = 0; i < 24; i++)
        {
            float a = i * 15f;
            Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            float m = Physics.Raycast(cam.transform.position, d, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 12f;
            if (m > enIyi) { enIyi = m; yaw = a; }
        }
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", 0f);
    }

    static void Istek(bool agir)
    {
        var tur = typeof(Balta).GetNestedType("Istek", BindingFlags.NonPublic);
        Yaz(balta, "istek", Enum.Parse(tur, agir ? "Agir" : "Hafif"));
        Yaz(balta, "istekZamani", Time.time);
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

    static Dusman ZombiKoy(float mesafe, float yan)
    {
        Vector3 nokta = cam.transform.position + Ileri() * mesafe + Vector3.Cross(Vector3.up, Ileri()) * yan;
        nokta.y = fpc.transform.position.y;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 2f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(Kalip(), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        z.heal = 5000f;
        return z;
    }

    static void Durdur(params Dusman[] zs)
    {
        foreach (var z in zs)
        {
            var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
            if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        }
    }

    static void BasaBak(Dusman z, float yukseklik)
    {
        Vector3 p = z.transform.position + Vector3.up * yukseklik;
        Vector3 d = p - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    // savur, bitene kadar bekle, sonra kontrol
    static void Savur(bool agir, Action sonra)
    {
        onceki = balta.Can;
        vurulduSayisi = 0;
        Istek(agir);
        Kosulla(3, () => !balta.Savuruyor, sonra);
    }

    static Dusman z1, z2, z3;

    static void AgirTesti()
    {
        Temizle();
        AcikYoneDon();
        z1 = ZombiKoy(1.6f, 0f);
        Sonra(8, () => { Durdur(z1); BasaBak(z1, 1.2f); Savur(true, () =>
        {
            Kontrol(vurulduSayisi == 1 && Mathf.Approximately(onceki - balta.Can, balta.agirAsinma), $"agir isabet: {vurulduSayisi} isabet, can {onceki:F0} -> {balta.Can:F0} (-{balta.agirAsinma})");
            Kontrol(CanYazisi() == "%" + Mathf.RoundToInt(balta.CanOrani * 100f), "panel guncel: " + CanYazisi());
        }); });
        Sonra(3, () => { Durdur(z1); BasaBak(z1, 1.2f); Savur(false, () =>
        {
            Kontrol(vurulduSayisi == 1 && Mathf.Approximately(onceki - balta.Can, balta.hafifAsinma), $"hafif isabet: {vurulduSayisi} isabet, can {onceki:F0} -> {balta.Can:F0} (-{balta.hafifAsinma})");
        }); });
        // bos savurus can yemez
        Sonra(3, () => { Temizle(); AcikYoneDon(); Yaz(fpc, "_cinemachineTargetPitch", -25f); Savur(false, () =>
        {
            Kontrol(vurulduSayisi == 0 && Mathf.Approximately(onceki, balta.Can), $"bosa savurus can yemez ({onceki:F0} -> {balta.Can:F0})");
        }); });
        // üç zombi: ilk -2, sonrakiler -1
        Sonra(5, () =>
        {
            Temizle();
            AcikYoneDon();
            z1 = ZombiKoy(1.5f, -0.6f); z2 = ZombiKoy(1.5f, 0f); z3 = ZombiKoy(1.5f, 0.6f);
        });
        Sonra(8, () => { Durdur(z1, z2, z3); BasaBak(z2, 1.2f); Savur(false, () =>
        {
            float beklenen = vurulduSayisi > 0 ? balta.hafifAsinma + (vurulduSayisi - 1) * balta.ekHedefAsinma : 0f;
            Kontrol(vurulduSayisi >= 2 && Mathf.Approximately(onceki - balta.Can, beklenen), $"tek savurusta {vurulduSayisi} zombi: can -{onceki - balta.Can:F0} (beklenen -{beklenen:F0})");
        }); });
        Sonra(5, DuvarTesti);
    }

    static void DuvarTesti()
    {
        Temizle();
        Vector3 bas = cam.transform.position;
        for (int i = 0; i < 72; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
            if (!Physics.Raycast(bas, d, out RaycastHit h, 40f, ~0, QueryTriggerInteraction.Ignore) || h.rigidbody != null || h.collider.GetComponentInParent<Dusman>() != null) continue;
            if (Mathf.Abs(h.normal.y) > 0.3f) continue;
            var cc = fpc.GetComponent<CharacterController>();
            cc.enabled = false;
            fpc.transform.position += d * (h.distance - 0.85f);
            cc.enabled = true;
            fpc.transform.rotation = Quaternion.Euler(0f, i * 5f, 0f);
            Yaz(fpc, "_cinemachineTargetPitch", 0f);
            L($"duvar {h.collider.name} {h.distance:F1} m -> 0.85 m");
            break;
        }
        Sonra(5, () =>
        {
            onceki = balta.Can;
            Istek(false);
        });
        Kosulla(2, () => balta.DarbeAdi == "sekme" || !balta.Savuruyor && kare - adimBas > 40, () =>
        {
            Kontrol(balta.DarbeAdi == "sekme" && Mathf.Approximately(onceki - balta.Can, balta.duvarAsinma), $"duvar: can {onceki:F0} -> {balta.Can:F0} (-{balta.duvarAsinma})");
        });
        Kosulla(2, () => !balta.Savuruyor, () =>
        {
            // yarıya indir: panel rengi / yazısı
            CanAyarla(38f);
            Cagir(balta, "CanYaz");
            Kontrol(CanYazisi() == "%38", "%38 yazisi: " + CanYazisi());
            Cek("01_can_38");
            CanAyarla(14f);
            Cagir(balta, "CanYaz");
            Cek("02_can_14");
        });
        Sonra(3, KirilmaTesti);
    }

    static Vector3 baslangic;

    static void KirilmaTesti()
    {
        Temizle();
        // duvar dibinden başlangıca dön (yoksa savuruş duvara da çarpıyor)
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = baslangic;
        cc.enabled = true;
        AcikYoneDon();
        // kamera ışınlanmayı birkaç kare geç izliyor
        Sonra(12, () =>
        {
            z1 = ZombiKoy(1.6f, 0f);
            CanAyarla(3f);
            Cagir(balta, "CanYaz");
            kirildiSayisi = 0;
        });
        Sonra(8, () => { Durdur(z1); BasaBak(z1, 1.2f); Savur(false, () =>
        {
            Kontrol(Mathf.Approximately(balta.Can, 1f) && !balta.Kirik, $"can 3 -> {balta.Can:F0}, kirik degil");
        }); });
        Sonra(3, () =>
        {
            Durdur(z1); BasaBak(z1, 1.2f);
            onceki = balta.Can; vurulduSayisi = 0;
            Istek(false);
        });
        // isabet anı: kırıldı, savuruş bitene kadar elde
        Kosulla(1, () => balta.Kirik, () =>
        {
            Kontrol(balta.Kirik && balta.Can == 0f && kirildiSayisi == 1, $"son isabette kirildi (can {balta.Can:F0}, olay {kirildiSayisi})");
            Kontrol(Ipucu().Contains("KIRILDI"), "HUD: " + Ipucu());
            Kontrol(CanYazisi() == "KIRIK", "panel: " + CanYazisi());
            Kontrol(balta.silahAktif, "kirildigi savurus bitene kadar elde");
            Cek("03_kirildi");
        });
        Kosulla(3, () => !balta.silahAktif && !SilahDegistirme.Suruyor, () =>
        {
            Kontrol(!balta.silahAktif && Silah(0).silahAktif, "kirilinca keles'e donuldu");
            Kontrol(balta.KalanMermi.gameObject.activeSelf && (CanKok() == null || !CanKok().gameObject.activeSelf), "mermi sayilari geri geldi, can paneli kapandi");
            Cek("04_kelese_donus");
            // tekrar seçmeye çalış: reddedilir
            Cagir(gm, "WeaponsChanged", 4);
        });
        Sonra(20, () =>
        {
            Kontrol(!balta.silahAktif && Silah(0).silahAktif && !SilahDegistirme.Suruyor, "kirik balta secilemedi (4)");
            Kontrol(Ipucu().Contains("KIRIK"), "uyari: " + Ipucu());
            Kontrol((bool)Cagir(gm, "KirikBaltaMi", 4) && !(bool)Cagir(gm, "KirikBaltaMi", 0), "tekerlek kirik baltayi atlar (KirikBaltaMi)");
        });
        Sonra(3, KutuTesti);
    }

    static void KutuTesti()
    {
        Temizle();
        Kosulla(1, () => MermiKutusu.Hepsi.Any(k => k != null && k.gameObject.activeInHierarchy && !string.IsNullOrEmpty(k.Olusan_Silah)), () =>
        {
            var k1 = MermiKutusu.Hepsi.First(k => k != null && k.gameObject.activeInHierarchy && !string.IsNullOrEmpty(k.Olusan_Silah));
            L("kutu: " + k1.Olusan_Silah);
            gm.MermiEkle(k1.Olusan_Silah, 9999);
            Kontrol(gm.MermiDolu(k1.Olusan_Silah), k1.Olusan_Silah + " yedegi dolu");
            // önce: balta dolu + yedek dolu -> kutu yerde kalır
            CanAyarla(balta.azamiCan);
            Silah(0).KutuTemasi(Carp(k1));
            Kontrol(k1.gameObject.activeInHierarchy, "balta dolu + yedek dolu: kutu yerde kaldi");
            // balta kırık: yedek dolu olsa da alınır (onarım için)
            CanAyarla(0f);
            Silah(0).KutuTemasi(Carp(k1));
            Kontrol(!k1.gameObject.activeInHierarchy, "yedek dolu ama balta kirik: kutu alindi");
            Kontrol(!balta.Kirik && Mathf.Approximately(balta.Can, balta.azamiCan * balta.kutuOnarimi), $"kutu onardi: can {balta.Can:F0} (%{balta.kutuOnarimi * 100f:F0})");
            Kontrol(Ipucu().Contains("ONARILDI"), "HUD: " + Ipucu());
            Cagir(gm, "WeaponsChanged", 4);
        });
        Kosulla(5, () => balta.silahAktif && !SilahDegistirme.Suruyor, () =>
        {
            Kontrol(balta.silahAktif, "onarilan balta secildi");
            Kontrol(CanYazisi() == "%30", "panel %30: " + CanYazisi());
            Cek("05_onarildi_elde");
            Cagir(gm, "WeaponsChanged", 2);
        });
        Kosulla(5, () => !balta.silahAktif && !SilahDegistirme.Suruyor, () =>
        {
            Kontrol(Silah(2).silahAktif && balta.KalanMermi.gameObject.activeSelf, "magnuma gecis: mermi sayilari geri");
            Kontrol(Al<int>(gm, "baltadanOnce") == 0, "baltadanOnce baltaya gecerken yazildi (" + Al<int>(gm, "baltadanOnce") + ")");
            Cek("06_magnum");
        });
    }

    static Collider Carp(MermiKutusu k)
    {
        var c = k.GetComponentInChildren<Collider>(true);
        if (c == null) { c = k.gameObject.AddComponent<BoxCollider>(); c.isTrigger = true; }
        return c;
    }
}
