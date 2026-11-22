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

// GECICI (sadece kopyada, ses kapali): 21.11 hareket hissi (kamera adim salinimi, basis, kosu dalisi, durus, donus yatmasi, inis) ve
// zombi yuruyus cesitleri (karisim agaci + ayna + govde katmani). -htOut <klasor>
public static class HareketHisTest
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
        cikti = Arg("-htOut") ?? "E:/ptz_out/hareket_21_11";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = false;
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
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
    }

    static void Bak(Vector3 hedef)
    {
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

    // ölçüm penceresi
    static bool olcuyor, kosuAlani;
    static float enDusukY, enYuksekYatma, olcumBas; static int olcumAdimBas;

    static void OlcumBaslat() { var h = HareketHissi.Etkin; olcuyor = true; enDusukY = 0f; enYuksekYatma = 0f; olcumBas = Time.time; olcumAdimBas = h != null ? h.AdimSayisi : 0; }

    static void Izle()
    {
        if (kosuAlani && fpc.transform.position.z > 62f) Isinla(new Vector3(19f, 1f, 26f));
        var h = HareketHissi.Etkin;
        if (olcuyor && h != null)
        {
            enDusukY = Mathf.Min(enDusukY, h.SonKonum.y);
            enYuksekYatma = Mathf.Max(enYuksekYatma, Mathf.Abs(h.SonAci.z));
        }
    }

    static readonly List<Dusman> zombiler = new List<Dusman>();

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
        var hh = fpc.GetComponent<HareketHissi>();
        Kontrol(hh != null && HareketHissi.Etkin == hh, "HareketHissi oyuncuda");
        L($"MoveSpeed {fpc.MoveSpeed} SprintSpeed {fpc.SprintSpeed}; frekans yurume {(hh != null ? hh.yurumeFrekansi : 0f)} kosu {(hh != null ? hh.kosuFrekansi : 0f)}");

        // ---- 1) yürüme
        Sonra(5, () =>
        {
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.5f, 80f));
            kosuAlani = true;
            girdi.move = new Vector2(0f, 1f);
        });
        Sonra(20, OlcumBaslat);
        Sonra(90, () =>
        {
            olcuyor = false;
            var h = HareketHissi.Etkin;
            int adim = h.AdimSayisi - olcumAdimBas; float sure = Time.time - olcumBas;
            Kontrol(adim >= 6 && adim <= 11, $"yururken 3 sn'de {adim} adim ({adim / sure:F1} adim/sn; hiz {Hiz:F1})");
            Kontrol(enDusukY < -0.012f && enDusukY > -0.06f, $"yurume salinimi en dusuk {enDusukY * 1000f:F1} mm");
            Kontrol(enYuksekYatma > 0.25f && enYuksekYatma < 2f, $"yurume yatmasi en yuksek {enYuksekYatma:F2} derece");
            Cek("1_yurume");
        });
        // ---- 2) koşu
        Sonra(1, () => { girdi.sprint = true; });
        Kosulla(10, () => fpc.Kosuyor, OlcumBaslat);
        Sonra(90, () =>
        {
            olcuyor = false;
            var h = HareketHissi.Etkin;
            int adim = h.AdimSayisi - olcumAdimBas; float sure = Time.time - olcumBas;
            Kontrol(adim >= 9 && adim <= 15, $"kosarken 3 sn'de {adim} adim ({adim / sure:F1} adim/sn; hiz {Hiz:F1})");
            Kontrol(enDusukY < -0.03f, $"kosu salinimi en dusuk {enDusukY * 1000f:F1} mm");
            Kontrol(enYuksekYatma > 0.8f, $"kosu yatmasi en yuksek {enYuksekYatma:F2} derece");
            Cek("2_kosu");
        });
        // ---- 3) durma
        Sonra(1, () => { girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false; OlcumBaslat(); });
        Sonra(15, () =>
        {
            olcuyor = false;
            Kontrol(enDusukY < -0.008f, $"durunca oturma: en dusuk {enDusukY * 1000f:F1} mm");
        });
        Sonra(30, () =>
        {
            var h = HareketHissi.Etkin;
            Kontrol(Mathf.Abs(h.SonKonum.y) < 0.006f && Mathf.Abs(h.SonAci.z) < 0.3f, $"dururken sakin: y {h.SonKonum.y * 1000f:F1} mm, yatma {h.SonAci.z:F2}");
        });
        // ---- 4) dönüş yatması
        // batch'te fare semasi yok: look deltaTime ile carpiliyor -> 120 = 120 derece/sn
        Sonra(1, () => { girdi.look = new Vector2(120f, 0f); });
        Sonra(12, () =>
        {
            var h = HareketHissi.Etkin;
            Kontrol(h.SonAci.z < -0.2f, $"saga donerken yatma {h.SonAci.z:F2} derece");
            girdi.look = Vector2.zero;
        });
        // ---- 5) zıplama + iniş
        Sonra(15, () => { L($"ziplama: JumpHeight {fpc.JumpHeight} Gravity {fpc.Gravity} GroundedOffset {fpc.GroundedOffset} yaricap {fpc.GroundedRadius}"); girdi.jump = true; OlcumBaslat(); });
        Kosulla(1, () => !fpc.Grounded, () => { girdi.jump = false; L($"havada; y {fpc.transform.position.y:F2} dikey hiz {(float)typeof(FirstPersonController).GetField("_verticalVelocity", O).GetValue(fpc):F2}"); });
        Kosulla(1, () => fpc.Grounded, () => { });
        Sonra(10, () =>
        {
            olcuyor = false;
            var h = HareketHissi.Etkin;
            L($"inis: havada {h.SonHavadaSure:F2} sn, guc {h.SonInisGucu:F2}");
            Kontrol(enDusukY < -0.012f, $"iniste cokus: en dusuk {enDusukY * 1000f:F1} mm");
        });

        // ---- 6) zombiler: 4 tür x 6, oyuncunun önünde sıra
        Sonra(10, () =>
        {
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.2f, 50f));
            var kalip = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null).ToList();
            string[] onekler = { "copzombie", "Warzombie", "Zombiegirl", "Girlscout" };
            int sira = 0;
            foreach (var on in onekler)
            {
                var p = kalip.FirstOrDefault(x => x.name.StartsWith(on));
                if (p == null) { L("prefab yok: " + on); continue; }
                for (int i = 0; i < 6; i++)
                {
                    Cagir(gm, "DusmanOlustur", p);
                    var d = Dusman.Hepsi.Last();
                    var ajan = d.GetComponent<NavMeshAgent>();
                    Vector3 yer = new Vector3(19f - 7f + (sira % 8) * 2f, 1f, 40f + (sira / 8) * 3f);
                    if (NavMesh.SamplePosition(yer, out NavMeshHit h, 3f, NavMesh.AllAreas)) ajan.Warp(h.position);
                    zombiler.Add(d);
                    sira++;
                }
            }
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            L($"{zombiler.Count} zombi kuruldu");
        });
        Sonra(45, () =>
        {
            var liste = zombiler.Where(d => d != null && !d.OlduMu).ToList();
            var yur = liste.Select(d => d.GetComponent<ZombiYuruyus>()).ToList();
            int var_ = yur.Count(y => y != null && y.enabled), secili = yur.Count(y => y != null && y.Yuruyus >= 0f);
            Kontrol(var_ == liste.Count, $"ZombiYuruyus hepsinde ({var_}/{liste.Count})");
            Kontrol(secili == liste.Count, $"karisim agaci parametresi hepsinde secildi ({secili}/{liste.Count})");
            var degerler = yur.Where(y => y != null).Select(y => Mathf.Round(y.Yuruyus * 10f) / 10f).Distinct().Count();
            int ayna = yur.Count(y => y != null && y.Ayna), sarkik = yur.Count(y => y != null && y.SarkikKol);
            Kontrol(degerler >= 6, $"farkli yuruyus degeri {degerler}, ayna {ayna}, sarkik kol {sarkik}");
            foreach (var y in yur.Where(y => y != null).Take(24))
                L($"  {y.name,-32} yuruyus {y.Yuruyus:F2} ayna {y.Ayna} kambur {y.Kambur:F1} bas {y.BasYatma:F1} sarkik {y.SarkikKol}");
            // baş yatması gerçekten farklı mı: kafa kemiğinin dünya 'up' vektörleri arası açı (aynı tür içinde)
            var polisler = liste.Where(d => d.name.StartsWith("copzombie")).Select(d => d.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head)).Where(t => t != null).ToList();
            float enBuyuk = 0f;
            for (int i = 0; i < polisler.Count; i++) for (int j = i + 1; j < polisler.Count; j++) enBuyuk = Mathf.Max(enBuyuk, Vector3.Angle(polisler[i].up, polisler[j].up));
            Kontrol(enBuyuk > 6f, $"polisler arasi en buyuk bas farki {enBuyuk:F1} derece");
            // yürüyor mu (Walk durumu, hız > 0)
            int yuruyen = liste.Count(d => d.GetComponent<NavMeshAgent>().velocity.magnitude > 0.3f);
            L($"yuruyen {yuruyen}/{liste.Count}");
            Cek("3_zombiler_a");
        });
        Sonra(30, () => Cek("3_zombiler_b"));
        Sonra(30, () =>
        {
            Cek("3_zombiler_c");
            foreach (var d in zombiler) if (d != null) Object.Destroy(d.gameObject);
        });
    }
}
