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

// GECICI (kopyada, sessiz): 08.12 Fable bomba sersemligi kapilari. Karantina, zombisiz.
// (1) siddet = 1 - uzaklik / yaricap, sure 0.6 + 0.9 s (tavan 1.5); yaricap disi yok (2) salinim tepe <= 1.5, vinyet <= 0.35, bogukluk var,
// zaman olcegi 1 (3) bitiste salinim 0, nisan kaymasi 0, vinyet / bogukluk sure + 0.3 sn icinde tam geri (4) ust uste: zayif yok sayilir,
// guclu yeniler (5) duraklatma / boss girisi (DunyaDonuk) / oyun sonu: yok (6) duvar arkasi: yok (7) durbunde kucuk (8) gercek bomba. -ssOut <klasor>
public static class SersemTest0812
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static CharacterController cc;
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));

    public static void Run()
    {
        cikti = Arg("-ssOut") ?? "E:/ptz_out/sersem";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
            if (kare == 60) { adimBas = kare; Kur(); return; }
            if (kare < 60) return;
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
            Olc();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 450) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 12000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        GameManager.isGamePaused = false;
        Sniper.ZoomOrani = 1f;
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        // sonradan doğan kaplamalar (sersemlik vinyeti) da kareye girsin
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.45f;
        }
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static float Pitch => (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc);

    // her karede: salinim / vinyet / suzgec / zaman olcegi / darbe
    static bool olcAcik;
    static float enSalinim, enVinyet, enDusukKesim, enDarbe, enKameraSapma;
    static bool zamanBozuldu, nanVar;
    static Vector3 olcBasIleri;
    static void OlcBasla()
    {
        olcAcik = true; enSalinim = enVinyet = enDarbe = enKameraSapma = 0f; enDusukKesim = 99999f; zamanBozuldu = nanVar = false;
        olcBasIleri = cam.transform.forward;
    }
    static void Olc()
    {
        if (!olcAcik) return;
        var s = SersemEtkisi.Salinim;
        enSalinim = Mathf.Max(enSalinim, new Vector2(s.x, s.y).magnitude);
        enVinyet = Mathf.Max(enVinyet, SersemEtkisi.VinyetAlfa);
        enDusukKesim = Mathf.Min(enDusukKesim, SersemEtkisi.SuzgecKesimi);
        if (!Mathf.Approximately(Time.timeScale, 1f)) zamanBozuldu = true;
        var kt = KameraTepmesi.Instance;
        if (kt != null)
        {
            var d = kt.Darbe;
            if (float.IsNaN(d.x) || float.IsNaN(d.y) || float.IsNaN(d.z)) nanVar = true;
            enDarbe = Mathf.Max(enDarbe, new Vector2(d.x, d.y).magnitude);
        }
        if (float.IsNaN(cam.fieldOfView)) nanVar = true;
        enKameraSapma = Mathf.Max(enKameraSapma, Vector3.Angle(olcBasIleri, cam.transform.forward));
    }

    // oyuncunun kapsülünden d metre önde (göğüs hizası) patlama merkezi
    static Vector3 Merkez(float d)
    {
        var b = cc.bounds;
        Vector3 ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        return b.center + ileri * (Mathf.Max(b.extents.x, b.extents.z) + d);
    }

    static float pitch0, yaw0;
    static int sayac0;

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        cc = fpc.GetComponent<CharacterController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        fpc.transform.rotation = Quaternion.identity;
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        L($"oyuncu {fpc.transform.position:F2}, kapsul {cc.bounds.center:F2} / {cc.bounds.extents:F2}");

        const float R = 5f;
        // ---- 1) formul + 2) tepeler + 3) bitis, uc uzaklikta
        foreach (float d in new[] { 1f, 2.5f, 4f })
        {
            float dd = d;
            Sonra(20, () =>
            {
                pitch0 = Pitch; yaw0 = fpc.transform.eulerAngles.y; sayac0 = SersemEtkisi.Sayac;
                OlcBasla();
                Patlama.OyuncuSersem(Merkez(dd), R, false);
                float s = 1f - dd / R, sure = Mathf.Min(1.5f, 0.6f + 0.9f * s);
                Kontrol(SersemEtkisi.Sayac == sayac0 + 1 && Mathf.Abs(SersemEtkisi.SonSiddet - s) < 0.02f && Mathf.Abs(SersemEtkisi.SonSure - sure) < 0.02f,
                    $"{dd} m: siddet {SersemEtkisi.SonSiddet:F3} (beklenen {s:F3}), sure {SersemEtkisi.SonSure:F2} (beklenen {sure:F2})");
            });
            if (dd == 1f) Sonra(8, () => Cek("sersem_tepe_1m"));
            Sonra(dd == 1f ? 1 : 9, () => { });
            // süre bitti mi (kare = 1/30 sn)
            Sonra(Mathf.CeilToInt((Mathf.Min(1.5f, 0.6f + 0.9f * (1f - dd / R))) * 30f) - 9 + 1, () =>
            {
                Kontrol(SersemEtkisi.Salinim == Vector3.zero && !SersemEtkisi.Suruyor, $"{dd} m: sure bitince salinim tam 0 ({SersemEtkisi.Salinim:F4})");
            });
            Sonra(9, () =>
            {
                Kontrol(SersemEtkisi.VinyetAlfa == 0f && SersemEtkisi.SuzgecKesimi >= SersemEtkisi.AcikKesim - 0.5f,
                    $"{dd} m: sure + 0.3 sn icinde vinyet {SersemEtkisi.VinyetAlfa:F3} / suzgec {SersemEtkisi.SuzgecKesimi:F0} Hz tam geri");
            });
            Sonra(12, () =>
            {
                olcAcik = false;
                float dp = Mathf.Abs(Mathf.DeltaAngle(pitch0, Pitch)), dy = Mathf.Abs(Mathf.DeltaAngle(yaw0, fpc.transform.eulerAngles.y));
                var kt = KameraTepmesi.Instance;
                float kalan = kt != null ? kt.Darbe.magnitude : 0f;
                Kontrol(dp < 0.001f && dy < 0.001f && kalan < 0.01f, $"{dd} m: bitiste nisan kaymasi egim {dp:F4} / donus {dy:F4} derece, kalan darbe {kalan:F4}");
                Kontrol(enSalinim <= 1.5f + 1e-3f, $"{dd} m: nisan salinimi tepesi {enSalinim:F3} derece (<= 1.5)");
                Kontrol(enVinyet <= SersemEtkisi.VinyetTepe + 1e-3f && enVinyet > 0.05f, $"{dd} m: vinyet tepesi {enVinyet:F3} (<= 0.35, > 0)");
                // boğukluk şiddetle orantılı: kesim = 22000 -> 1100, şiddetin 0.6 üssüyle
                float bekKesim = Mathf.Lerp(SersemEtkisi.AcikKesim, SersemEtkisi.BogukKesim, Mathf.Pow(1f - dd / R, 0.6f));
                Kontrol(enDusukKesim <= bekKesim * 1.05f, $"{dd} m: bogukluk en dusuk kesim {enDusukKesim:F0} Hz (beklenen ~{bekKesim:F0})");
                Kontrol(!zamanBozuldu && !nanVar, $"{dd} m: zaman olcegi hep 1 ({!zamanBozuldu}), darbe / gorus acisi NaN yok ({!nanVar})");
                L($"BILGI {dd} m: kamera en cok {enKameraSapma:F2} derece sapti (salinim + titreme), darbe tepesi {enDarbe:F2}");
            });
        }
        // yarıçap dışı
        Sonra(10, () =>
        {
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(5.2f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 && !SersemEtkisi.Suruyor, "5.2 m (yaricap 5 disi): sersemlik yok");
        });
        // tavan: dibinde süre 1.5
        Sonra(10, () =>
        {
            Patlama.OyuncuSersem(Merkez(0f), R, false);
            Kontrol(SersemEtkisi.SonSure <= 1.5f + 1e-4f && SersemEtkisi.SonSiddet > 0.98f, $"dibinde: siddet {SersemEtkisi.SonSiddet:F2}, sure {SersemEtkisi.SonSure:F2} (tavan 1.5)");
        });
        Sonra(60, () => { });

        // ---- 4) üst üste
        Sonra(10, () =>
        {
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(1f), R, false);
        });
        Sonra(6, () =>
        {
            float once = SersemEtkisi.Siddet;
            Patlama.OyuncuSersem(Merkez(3.5f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 + 1 && SersemEtkisi.SonSiddet > 0.75f, $"ust uste: gucluyken gelen zayif patlama yok sayildi (sayac +{SersemEtkisi.Sayac - sayac0}, siddet {once:F2})");
        });
        Sonra(60, () => { });
        Sonra(10, () =>
        {
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(3.5f), R, false);
        });
        Sonra(6, () =>
        {
            Patlama.OyuncuSersem(Merkez(0.5f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 + 2 && SersemEtkisi.SonSiddet > 0.85f && SersemEtkisi.SonSure <= 1.5f, $"ust uste: zayifken gelen guclu yeniledi (siddet {SersemEtkisi.SonSiddet:F2}, sure {SersemEtkisi.SonSure:F2}, toplanmadi)");
        });
        Sonra(60, () => { });

        // ---- 5) duraklatma
        Sonra(10, () => Patlama.OyuncuSersem(Merkez(1f), R, false));
        Sonra(6, () => { GameManager.isGamePaused = true; });
        Sonra(2, () =>
        {
            Kontrol(SersemEtkisi.Salinim == Vector3.zero && SersemEtkisi.VinyetAlfa == 0f && SersemEtkisi.SuzgecKesimi >= SersemEtkisi.AcikKesim - 0.5f,
                $"duraklatmada: salinim {SersemEtkisi.Salinim.magnitude:F3}, vinyet {SersemEtkisi.VinyetAlfa:F3}, suzgec {SersemEtkisi.SuzgecKesimi:F0}");
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(1f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0, "duraklatmada gelen patlama sersemletmez");
            GameManager.isGamePaused = false;
        });
        Sonra(60, () => { });
        // boss girişi / video (dünya donuk)
        Sonra(10, () =>
        {
            Dusman.DunyayiDondur(true);
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(1f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 && !SersemEtkisi.Suruyor, "dunya donukken (boss girisi / video) sersemlik yok");
            Dusman.DunyayiDondur(false);
        });
        // oyun sonu
        Sonra(10, () =>
        {
            var f = typeof(GameManager).GetField("oyunBittiMi", O);
            f.SetValue(gm, true);
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(Merkez(1f), R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 && !SersemEtkisi.Suruyor, "oyun bitince (zafer / kayip) sersemlik yok");
            f.SetValue(gm, false);
        });

        // ---- 6) duvar arkası
        GameObject duvar = null;
        Sonra(10, () =>
        {
            Vector3 m = Merkez(2.5f);
            duvar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            duvar.transform.position = Vector3.Lerp(m, cc.bounds.center, 0.5f);
            duvar.transform.rotation = Quaternion.LookRotation(cc.bounds.center - m);
            duvar.transform.localScale = new Vector3(3f, 3f, 0.2f);
            Physics.SyncTransforms();
            sayac0 = SersemEtkisi.Sayac;
            Patlama.OyuncuSersem(m, R, true);
            Kontrol(SersemEtkisi.Sayac == sayac0, "duvar arkasindaki patlama sersemletmez (zombi kuraliyla ayni)");
            Patlama.OyuncuSersem(m, R, false);
            Kontrol(SersemEtkisi.Sayac == sayac0 + 1, "havada patlayan (gorus gerekmez) duvar arkasinda da sersemletir");
            Object.Destroy(duvar);
        });
        Sonra(60, () => { });

        // ---- 7) dürbün: salınım zoom'a bölünür
        float zoom1 = 0f;
        Sonra(10, () => { OlcBasla(); Patlama.OyuncuSersem(Merkez(1f), R, false); });
        Sonra(40, () => { zoom1 = enDarbe; olcAcik = false; });
        Sonra(40, () => { Sniper.ZoomOrani = 4f; OlcBasla(); Patlama.OyuncuSersem(Merkez(1f), R, false); });
        Sonra(40, () =>
        {
            olcAcik = false;
            Kontrol(enDarbe < zoom1 * 0.6f, $"durbunde (zoom 4) darbe tepesi {enDarbe:F3} < zoom 1'in %60'i ({zoom1:F3})");
            Sniper.ZoomOrani = 1f;
        });
        Sonra(40, () => { });

        // ---- 8) gerçek bomba (oyuncunun 2 m önü)
        Sonra(10, () =>
        {
            sayac0 = SersemEtkisi.Sayac;
            Vector3 p = fpc.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 2f + Vector3.up * 0.2f;
            var g = Object.Instantiate(gm.Granate, p, Quaternion.identity);
            var gr = g.GetComponent<Granate>();
            var rb = g.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            OlcBasla();
            // tanı: yarıçap, havada mı, oyuncuya uzaklık, aradaki ışın engelleri
            Physics.SyncTransforms();
            bool havada = Patlama.Havada(p, gr.havaYuksekligi);
            float yar = gr.DisYaricap * (havada ? gr.havaCarpani : 1f);
            float uz = Vector3.Distance(p, cc.bounds.ClosestPoint(p));
            Vector3 bas = p + Vector3.up * 0.3f, fark = cc.bounds.center - bas;
            string engel = string.Join("; ", Physics.RaycastAll(bas, fark.normalized, fark.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Select(h => $"{h.collider.name} (katman {h.collider.gameObject.layer}, rb {h.collider.attachedRigidbody != null}, cc {h.collider is CharacterController}, {h.distance:F2} m)"));
            L($"gercek bomba tani: yaricap {yar:F2}, havada {havada}, uzaklik {uz:F2}, isin engelleri: {(engel.Length > 0 ? engel : "-")}");
            typeof(Granate).GetMethod("Patla", O).Invoke(gr, null);
            Kontrol(SersemEtkisi.Sayac == sayac0 + 1 && SersemEtkisi.SonSiddet > 0.3f, $"gercek bomba 2 m: sersemledi, siddet {SersemEtkisi.SonSiddet:F2}, sure {SersemEtkisi.SonSure:F2}");
        });
        Sonra(10, () => Cek("sersem_gercek_bomba"));
        Sonra(60, () =>
        {
            olcAcik = false;
            Kontrol(!nanVar && !zamanBozuldu, $"gercek bomba: NaN yok, zaman olcegi 1; kamera en cok {enKameraSapma:F2} derece");
            Kontrol(SersemEtkisi.Salinim == Vector3.zero && SersemEtkisi.VinyetAlfa == 0f && SersemEtkisi.SuzgecKesimi >= SersemEtkisi.AcikKesim - 0.5f, "gercek bomba: hepsi geri");
        });
    }
}
