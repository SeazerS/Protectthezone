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

// GECICI (sadece kopyada, ses kapali): 24.11 silah inceleme (F; 23.11 testinin surumu: silaha ozgu izler, magnum kapanisi). Her silahta incelemeyi baslatip belli anlarda kare ceker;
// magnumda ayrica parmak acma eksenini dener (-itParmak 1: dort eksen karesi). -itOut <klasor>
public static class InceleTest24b
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-itOut") ?? "E:/ptz_out/incele_24_11b";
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

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (SilahInceleme.Instance != null && SilahInceleme.Suruyor && SilahTemel.Eldeki is Magnum) magnumTum.Add(SilahInceleme.Instance.CevirmeAcisi);
            if (SilahInceleme.Instance != null && SilahInceleme.Suruyor && SilahTemel.Eldeki != null) YakinlikOlc();
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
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
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
        // sağ alt çeyrek (silah + el) 2x büyütülmüş kesit
        const int x0 = 1180, y0 = 0, w = 740, h = 620;
        var kesit = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
        var p = tex.GetPixels(x0, y0, w, h);
        var buyuk = new Color[w * 2 * h * 2];
        for (int y = 0; y < h * 2; y++) for (int x = 0; x < w * 2; x++) buyuk[y * w * 2 + x] = p[(y / 2) * w + x / 2];
        kesit.SetPixels(buyuk); kesit.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + "_el.jpg"), kesit.EncodeToJPG(88));
        Object.DestroyImmediate(kesit);
        Object.DestroyImmediate(tex);
        var si = SilahInceleme.Instance;
        var kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        var s = SilahTemel.Eldeki;
        Transform silahNode = s != null ? s.transform.Find("Silah") : null;
        Transform govde = silahNode != null ? silahNode.Find("gun_complete_v2") : null;
        L($"kare {ad}: inceleme t {(si != null ? si.Zaman : -1f):F2}, cevirme {(si != null ? si.CevirmeAcisi : 0f):F0}; kok {(kok != null ? kok.localEulerAngles.ToString("F0") : "-")} " +
          $"silah {(silahNode != null ? silahNode.localEulerAngles.ToString("F0") : "-")} govde {(govde != null ? govde.localEulerAngles.ToString("F0") : "-")} kokSilah {(s != null ? s.transform.localEulerAngles.ToString("F0") : "-")}");
    }

    static readonly List<float> magnumTum = new List<float>();
    // 24.11b: incelemede el / parmak kemiklerinin kameraya en yakin mesafesi (yakin kesme duzlemi 0.2 m), silah adina gore
    static readonly Dictionary<string, (float z, string kemik, float t)> enYakin = new Dictionary<string, (float, string, float)>();
    static float dugmeEnIyi = 9f, dugmeAgirlikEnCok;
    static void YakinlikOlc()
    {
        var s = SilahTemel.Eldeki; var c = gm.benimCam;
        string ad = s.SilahAdı;
        foreach (var tr in s.GetComponentsInChildren<Transform>())
        {
            string n = tr.name;
            // el ve parmak kemikleri (dirsek / önkol kökü görüş dışında kameraya yakın durur, sayılmaz), ekranda görünenler
            if (!(n.StartsWith("hand_") || n.Contains("_01_") || n.Contains("_02_") || n.Contains("_03_"))) continue;
            Vector3 vp = c.WorldToViewportPoint(tr.position);
            if (vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f) continue;
            float z = c.transform.InverseTransformPoint(tr.position).z;
            if (!enYakin.TryGetValue(ad, out var e) || z < e.z) enYakin[ad] = (z, n, SilahInceleme.Instance.Zaman);
        }
        // 08.12 gece (Fable A1B): dugme geri geldi, el kapagi parmak uclariyla kistirir; olcu bas parmak ve isaret ucunun dugme ortasina uzakligi
        if (s is Sniper && SilahInceleme.Instance.DugmeBulundu)
        {
            float w = SilahInceleme.Instance.DugmeAgirligi;
            if (w > 0.95f)
            {
                var bas = s.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "thumb_03_l_end");
                var isr = s.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "index_03_l_end");
                if (bas != null && isr != null) dugmeEnIyi = Mathf.Min(dugmeEnIyi, Mathf.Max(Vector3.Distance(bas.position, SilahInceleme.Instance.DugmeDunya), Vector3.Distance(isr.position, SilahInceleme.Instance.DugmeDunya)));
            }
            dugmeAgirlikEnCok = Mathf.Max(dugmeAgirlikEnCok, w);
        }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        Kontrol(SilahInceleme.Instance != null, "SilahInceleme var");
        Kontrol(Tuslar.Incele == KeyCode.F && Tuslar.Fener == KeyCode.G, $"inceleme tusu F, fener G ({Tuslar.Incele} / {Tuslar.Fener})");

        // her silah: sec, bekle, incele, 0.2 sn'de bir kare (kendi suresi boyunca)
        string[] adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
        // 08.12 gece sniper yine 3.55 sn (Fable A1B: dugme cevirmesi geri geldi); balta 10.12'de 3.2 -> 2.6 sn (iki parmakla kistirma, BaltaKollari.IncelemeSuresi)
        float[] sureler = { 1.95f, 2.5f, 2.65f, 3.55f, BaltaKollari.IncelemeSuresi };
        var magnumAcilar = new List<float>();
        float horozBas = 0f, horozIndi = 0f;
        for (int i = 0; i < adlar.Length; i++)
        {
            int ix = i;
            Sonra(10, () => gm.SilahiAnindaDegistir(ix));
            Sonra(40, () =>
            {
                bool ok = SilahInceleme.Instance.Baslat();
                Kontrol(ok, $"{adlar[ix]}: inceleme basladi (eldeki {SilahTemel.Eldeki?.SilahAdı}, sure {SilahInceleme.Sure(SilahTemel.Eldeki):F2})");
                Kontrol(Mathf.Abs(SilahInceleme.Sure(SilahTemel.Eldeki) - sureler[ix]) < 0.01f, $"{adlar[ix]}: kendi suresi {sureler[ix]}");
                if (ix == 1) horozBas = HorozAcisi();
            });
            int n = Mathf.CeilToInt(sureler[i] / 0.2f) + 1;
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                Sonra(k == 0 ? 3 : 6, () =>
                {
                    Cek($"{adlar[ix]}_{kk * 0.2f + 0.1f:0.0}".Replace(',', '_').Replace('.', '_'));
                    if (ix == 2) magnumAcilar.Add(SilahInceleme.Instance.CevirmeAcisi);
                    if (ix == 1 && Mathf.Abs(kk * 0.2f + 0.1f - 1.3f) < 0.05f) horozIndi = HorozAcisi();
                });
            }
            Sonra(14, () =>
            {
                Kontrol(!SilahInceleme.Suruyor, $"{adlar[ix]}: inceleme bitti");
                var s = SilahTemel.Eldeki;
                if (s != null && enYakin.TryGetValue(s.SilahAdı, out var e)) Kontrol(e.z > 0.215f, $"{adlar[ix]}: el kameraya en cok {e.z:F3} m yaklasti ({e.kemik}, t {e.t:F2}; yakin kesme 0.2)");
                // 08.12 gece (Fable A1B): dugme geri geldi; el dugmeye gider, bas parmak ve isaret ucu dugme ortasina 3 cm icinde (kapak yaricapi + parmak yastigi)
                if (ix == 3) Kontrol(SilahInceleme.Instance.DugmeBulundu && dugmeAgirlikEnCok > 0.99f && dugmeEnIyi < 0.03f, $"sniper: sol el durbun dugmesine gitti (dugme bulundu {SilahInceleme.Instance.DugmeBulundu}, agirlik {dugmeAgirlikEnCok:F2}, bas / isaret ucunun dugme ortasina uzakligi {dugmeEnIyi * 100f:F1} cm, kapi < 3)");
            });
            if (ix == 1) Sonra(1, () =>
            {
                float son = HorozAcisi();
                Kontrol(Mathf.Abs(horozIndi - horozBas) > 8f && Mathf.Abs(son - horozBas) < 2f, $"pompali: horozlar inip geri kuruldu (bas {horozBas:F1}, 1.3 sn {horozIndi:F1}, son {son:F1} derece)");
            });
            if (ix == 2) Sonra(1, () =>
            {
                float enCok = magnumTum.Count > 0 ? magnumTum.Max() : 0f;
                L("   magnum cevirme: " + string.Join(" ", magnumAcilar.Select(a => a.ToString("F0"))));
                Kontrol(enCok > 722f && enCok < 735f, $"magnum yakalaninca birkac derece tasiyor (en cok {enCok:F1})");
                int sonIdx = magnumTum.FindLastIndex(a => a > 1f);
                Kontrol(sonIdx >= 0 && Mathf.Abs(magnumTum[sonIdx] - 720f) < 1.5f, $"magnum 720'ye oturdu (son {(sonIdx >= 0 ? magnumTum[sonIdx] : 0f):F1}, {magnumTum.Count} kare)");
            });
        }
        // iptal: inceleme sırasında
        Sonra(10, () => gm.SilahiAnindaDegistir(1));
        Sonra(30, () => SilahInceleme.Instance.Baslat());
        Sonra(33, () => { Cek("iptal_once"); SilahInceleme.Instance.Iptal(); });
        Sonra(3, () => Cek("iptal_orta"));
        Sonra(9, () =>
        {
            Cek("iptal_sonra");
            var kok = BombaAtici.Instance.SilahKoku;
            Kontrol(!SilahInceleme.Suruyor, "iptalden 0.4 sn sonra inceleme bitti");
            Kontrol(Mathf.Abs(HorozAcisi() - horozBas) < 2f, $"pompali iptalde horozlar geri kuruldu ({HorozAcisi():F1})");
            L($"iptal sonrasi kok konum {kok.localPosition} donus {kok.localRotation.eulerAngles}");
        });
        // mesgulken baslamaz: sarjor degisirken
        Sonra(10, () =>
        {
            var s = SilahTemel.Eldeki;
            typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 0);
            typeof(SilahTemel).GetMethod("SarjorDegistirBaslat", O).Invoke(s, null);
        });
        Sonra(6, () => Kontrol(!SilahInceleme.Instance.Baslat(), "sarjor degisirken inceleme baslamaz"));
        Sonra(110, () =>
        {
            var kok = BombaAtici.Instance.SilahKoku;
            Kontrol(kok.localPosition.magnitude < 0.001f && Quaternion.Angle(kok.localRotation, Quaternion.identity) < 0.1f, $"kok yerinde ({kok.localPosition}, {kok.localRotation.eulerAngles})");
        });
    }

    // pompalinin sol horozunun yerel acisi (indirilince degisir)
    static float HorozAcisi()
    {
        var s = SilahTemel.Eldeki;
        if (s == null) return 0f;
        var h = s.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "HorozSol");
        return h != null ? Quaternion.Angle(Quaternion.identity, h.localRotation) : 0f;
    }
}
