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

// GECICI (kopyada, sessiz): 24.11 aksam inceleme duzeltmeleri. (1) kollar: omuz sabitleme kapali (eski) / acik her silahta; kol kemik
// kapsulleri (ust kol, on kol) gorus konisine giriyor mu, kameraya en yakin (yakin kesme 0.2). (2) sniper: el dugmede iken parmak uclari
// dugmenin cevresinde mi. (3) balta: iki parmak ucu agiz kenarinda mi, sol bilek acisi. Kareler. -i5Out <klasor>
public static class InceleTest25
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
        cikti = Arg("-i5Out") ?? "E:/ptz_out/incele25";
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
            if (olc && SilahTemel.Eldeki != null) Olc();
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

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(86));
        Object.DestroyImmediate(tex);
    }

    // yakin cekim: hedef noktaya kameranin yanindan (oyuncu gozune yakin, 25 cm geride) dar acili
    static void Yakin(string ad, Vector3 hedef, Vector3 bakisYonu, float uzak = 0.32f)
    {
        var go = new GameObject("TestKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.01f; c.fieldOfView = 32f;
        go.transform.position = hedef - bakisYonu.normalized * uzak;
        go.transform.rotation = Quaternion.LookRotation(bakisYonu, cam.transform.up);
        Cek(ad, c);
        Object.DestroyImmediate(go);
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    // ---- olcum
    static bool olc;
    static string anahtar;
    class Kayit { public float enYakin = 9f, enYakinT; public int ustGorunur, kare; public float ustGorunurEnYakin = 9f; }
    static readonly Dictionary<string, Kayit> kayit = new Dictionary<string, Kayit>();
    static float dugmeUcEnKotu, dugmeKareSayisi, baltaUcEnKotu, baltaUcToplam, baltaKareSayisi, baltaBilekEnCok, bileKKareT;
    // cevirme koreografisi: ucus olcum kareleri, en buyuk takla acisi
    static int baltaUcusKare; static float baltaTaklaEnCok;
    static float sniperBilekEnCok;

    static bool Gorunur(Vector3 p, float r, out float z)
    {
        Vector3 c = cam.transform.InverseTransformPoint(p);
        z = c.z;
        if (c.z < 0.02f) return false;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect;
        return Mathf.Abs(c.x) < c.z * tanH + r && Mathf.Abs(c.y) < c.z * tanV + r;
    }

    // 18.11 / 24.11 dogrulanmis olcu (BaltaIncelemeBilek.Bukulme): onkol = dirsek -> el, el = el -> orta parmak koku
    static float BilekAcisi(Transform kok, string y)
    {
        Transform alt = Bul(kok, "lowerarm_" + y), el = Bul(kok, "hand_" + y), orta = Bul(kok, "middle_01_" + y);
        if (alt == null || el == null || orta == null) return 0f;
        return Vector3.Angle((el.position - alt.position).normalized, (orta.position - el.position).normalized);
    }
    static readonly Dictionary<float, float> paySonuc = new Dictionary<float, float>();
    static readonly Dictionary<float, float> payUc = new Dictionary<float, float>();
    static float simdikiPay = -1f, bostaSolBilek = -1f;

    static void Olc()
    {
        var s = SilahTemel.Eldeki;
        if (!kayit.TryGetValue(anahtar, out var k)) kayit[anahtar] = k = new Kayit();
        k.kare++;
        float zt = SilahInceleme.Suruyor ? SilahInceleme.Instance.Zaman : -1f;
        bool ustVar = false; float ustZ = 9f;
        foreach (var y in new[] { "l", "r" })
        {
            Transform u = Bul(s.transform, "upperarm_" + y), a = Bul(s.transform, "lowerarm_" + y), e = Bul(s.transform, "hand_" + y);
            if (u == null || a == null || e == null) continue;
            for (int i = 0; i <= 10; i++)
            {
                // ust kol (omuz ucu dahil)
                if (Gorunur(Vector3.Lerp(u.position, a.position, i / 10f), 0.03f, out float z1))
                {
                    // 08.12 tani: sniperda ust kolun hangi anda ve hangi kolda gorundugunu yaz (olcu degismez)
                    if (!ustVar && anahtar.StartsWith("sniper")) L($"UST {anahtar} t {zt:F2} kol {y} nokta {i} z {z1:F3}");
                    ustVar = true; ustZ = Mathf.Min(ustZ, z1);
                }
                if (Gorunur(Vector3.Lerp(a.position, e.position, i / 10f), 0.03f, out float z2) && z2 < k.enYakin) { k.enYakin = z2; k.enYakinT = zt; }
            }
        }
        if (ustVar) { k.ustGorunur++; k.ustGorunurEnYakin = Mathf.Min(k.ustGorunurEnYakin, ustZ); }
        var si = SilahInceleme.Instance;
        if (s is Sniper && si.DugmeAgirligi > 0.99f)
        {
            // parmak uclari: dugme ekseninden yatay uzaklik ve dugme merkezine gore yukseklik
            Vector3 d = si.DugmeDunya, eksen = BombaAtici.Instance.SilahKoku.up;
            float enKotu = 0f;
            foreach (var n in new[] { "index_03_l_end", "middle_03_l_end", "thumb_03_l_end" })
            {
                var t = Bul(s.transform, n); if (t == null) continue;
                Vector3 v = t.position - d;
                float yatay = Vector3.ProjectOnPlane(v, eksen).magnitude, dik = Vector3.Dot(v, eksen);
                float hata_ = Mathf.Max(0f, yatay - 0.04f) + Mathf.Max(0f, dik - 0.015f) + Mathf.Max(0f, -0.045f - dik);
                enKotu = Mathf.Max(enKotu, hata_);
            }
            dugmeUcEnKotu = Mathf.Max(dugmeUcEnKotu, enKotu); dugmeKareSayisi++;
            sniperBilekEnCok = Mathf.Max(sniperBilekEnCok, BilekAcisi(s.transform, "l"));
        }
        if (s is Balta)
        {
            var bk = s.GetComponent<BaltaKollari>();
            // 11.12: cevirme koreografisi (2): kistirma yok; ucus kareleri + takla + sol bilek (tum inceleme) olculur
            if (bk != null && BaltaKollari.Koreografi == 2)
            {
                if (bk.SonCevirme > 1f) { baltaUcusKare++; baltaTaklaEnCok = Mathf.Max(baltaTaklaEnCok, bk.SonCevirme); }
                float b2 = BilekAcisi(s.transform, "l");
                if (b2 > baltaBilekEnCok) { baltaBilekEnCok = b2; bileKKareT = zt; }
                paySonuc[simdikiPay] = Mathf.Max(paySonuc.TryGetValue(simdikiPay, out var eb2) ? eb2 : 0f, b2);
            }
            else if (bk != null && bk.KistirAgirligi > 0.99f)
            {
                float u = Vector3.Distance(bk.SonParmakUcu, bk.SonKenarNoktasi);
                baltaUcEnKotu = Mathf.Max(baltaUcEnKotu, u); baltaUcToplam += u; baltaKareSayisi++;
                float b = BilekAcisi(s.transform, "l");
                if (b > baltaBilekEnCok) { baltaBilekEnCok = b; bileKKareT = zt; }
                paySonuc[simdikiPay] = Mathf.Max(paySonuc.TryGetValue(simdikiPay, out var eb) ? eb : 0f, b);
                payUc[simdikiPay] = Mathf.Max(payUc.TryGetValue(simdikiPay, out var eu) ? eu : 0f, u);
            }
        }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);

        string[] adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
        float[] sureler = { 1.95f, 2.5f, 2.65f, 3.55f, 3.2f };
        for (int i = 0; i < adlar.Length; i++)
        {
            int ix = i;
            Sonra(10, () => gm.SilahiAnindaDegistir(ix));
            // bosta taban
            Sonra(25, () => { anahtar = adlar[ix] + "_bosta"; olc = true; });
            Sonra(15, () => olc = false);
            if (ix == 4) Sonra(1, () => { var bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>(); bostaSolBilek = BilekAcisi(SilahTemel.Eldeki.transform, "l"); L($"balta bosta sol bilek {bostaSolBilek:F0}, sag bilek {BilekAcisi(SilahTemel.Eldeki.transform, "r"):F0}"); });
            var kosular = ix == 4 ? new[] { (false, 0.8f) } : ix == 2 ? new[] { (false, 0f) } : new[] { (true, 0f), (false, 0f) };
            foreach (var (kapali, pay) in kosular)
            {
                bool kp = kapali;
                float py = pay;
                string ek = kp ? "eski" : ix == 4 ? $"pay{py:0.0}".Replace('.', '_').Replace(',', '_') : "yeni";
                Sonra(5, () => { SilahInceleme.TestGovdeSabitKapali = kp; if (ix == 4) { simdikiPay = py; } anahtar = adlar[ix] + "_" + ek; olc = true; Kontrol(SilahInceleme.Instance.Baslat(), $"{adlar[ix]} ({ek}) inceleme basladi, kol koku {SilahInceleme.Instance.GovdeKokAdi}"); });
                int n = Mathf.CeilToInt(sureler[i] / 0.2f);
                for (int k = 0; k < n; k++)
                {
                    int kk = k;
                    Sonra(k == 0 ? 3 : 6, () =>
                    {
                        float zt = kk * 0.2f + 0.1f;
                        // eski / yeni karsilastirma: keleste her kare, digerlerinde seyrek
                        if (!kp || ix == 0 || kk % 3 == 1) Cek($"{adlar[ix]}_{ek}_{zt:0.0}".Replace('.', '_').Replace(',', '_'));
                        if (!kp && ix == 3 && (Mathf.Abs(zt - 2.9f) < 0.05f || Mathf.Abs(zt - 3.1f) < 0.05f))
                        {
                            var si = SilahInceleme.Instance; var kok = BombaAtici.Instance.SilahKoku;
                            Yakin($"sniper_dugme_{zt:0.0}_ust".Replace('.', '_').Replace(',', '_'), si.DugmeDunya, (si.DugmeDunya - cam.transform.position).normalized);
                            Yakin($"sniper_dugme_{zt:0.0}_yan".Replace('.', '_').Replace(',', '_'), si.DugmeDunya, kok.right);
                        }
                        if (ix == 4 && BaltaKollari.Koreografi == 2 && (Mathf.Abs(zt - 1.1f) < 0.05f || Mathf.Abs(zt - 1.7f) < 0.05f))
                        {
                            var bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
                            L($"balta {ek} t {zt:F1}: takla {bk.SonCevirme:F0}, yukseklik {bk.SonFirlatma * 100f:F1} cm, sol bilek {BilekAcisi(SilahTemel.Eldeki.transform, "l"):F0}, sag bilek {BilekAcisi(SilahTemel.Eldeki.transform, "r"):F0}");
                        }
                        else if (ix == 4 && (Mathf.Abs(zt - 0.9f) < 0.05f || Mathf.Abs(zt - 1.1f) < 0.05f || Mathf.Abs(zt - 1.3f) < 0.05f))
                        {
                            var bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
                            Yakin($"balta_{ek}_parmak_{zt:0.0}".Replace('.', '_').Replace(',', '_'), bk.SonKenarNoktasi, (bk.SonKenarNoktasi - cam.transform.position).normalized, 0.28f);
                            L($"balta {ek} t {zt:F1}: kistirma agirlik {bk.KistirAgirligi:F2}, parmak ucu - kenar {Vector3.Distance(bk.SonParmakUcu, bk.SonKenarNoktasi) * 100f:F1} cm, sol bilek {BilekAcisi(SilahTemel.Eldeki.transform, "l"):F0}");
                        }
                    });
                }
                Sonra(20, () =>
                {
                    olc = false;
                    Kontrol(!SilahInceleme.Suruyor, $"{adlar[ix]} ({ek}) inceleme bitti");
                });
            }
        }
        SilahInceleme.TestGovdeSabitKapali = false;
        Sonra(5, () =>
        {
            SilahInceleme.TestGovdeSabitKapali = false;
            foreach (var kv in kayit) L($"KOL {kv.Key,-16}: on kol / el en yakin {kv.Value.enYakin:F3} m (t {kv.Value.enYakinT:F2}), ust kol gorunen kare {kv.Value.ustGorunur}/{kv.Value.kare} (en yakin {kv.Value.ustGorunurEnYakin:F3})");
            foreach (var ad in new[] { "keles", "pompali", "sniper" })
            {
                if (!kayit.TryGetValue(ad + "_yeni", out var y) || !kayit.TryGetValue(ad + "_bosta", out var b) || !kayit.TryGetValue(ad + "_eski", out var es)) continue;
                // ust kol bosta da gorunuyorsa (pompali) bostadan fazla degil; gorunmuyorsa eskinin en cok 1/5'i (kapsul payi ekran kenarinda isaret verir)
                bool bostaGorunur = b.ustGorunur * 2 > b.kare;
                Kontrol(bostaGorunur ? y.ustGorunurEnYakin >= b.ustGorunurEnYakin - 0.01f : y.ustGorunur * 5 <= Math.Max(5, es.ustGorunur), $"{ad}: incelemede ust kol (omuz ucu) gorus disinda ({y.ustGorunur}/{y.kare} kare, en yakin {y.ustGorunurEnYakin:F2}; eski {es.ustGorunur}/{es.kare} en yakin {es.ustGorunurEnYakin:F2}; bosta {b.ustGorunur}/{b.kare})");
                Kontrol(y.enYakin > 0.215f, $"{ad}: on kol / el kameraya en cok {y.enYakin:F3} m (yakin kesme 0.2)");
            }
            Kontrol(dugmeKareSayisi > 5 && dugmeUcEnKotu < 0.012f, $"sniper: parmak uclari dugmenin cevresinde ({dugmeKareSayisi} kare, en kotu tasma {dugmeUcEnKotu * 100f:F1} cm); sol bilek en cok {sniperBilekEnCok:F0}");
            if (BaltaKollari.Koreografi == 2)
            {
                // olcum 0.2 sn'de bir: 0.35 sn ucusta 1-2 kare dusmesi beklenir
                Kontrol(baltaUcusKare >= 1 && baltaTaklaEnCok >= 100f, $"balta: cevirme ucusu goruldu ({baltaUcusKare} olcum karesi, takla en cok {baltaTaklaEnCok:F0} derece)");
                Kontrol(baltaBilekEnCok <= 45f, $"balta: sol bilek en cok {baltaBilekEnCok:F0} derece (t {bileKKareT:F1}; bosta {bostaSolBilek:F0}; kapi <= 45)");
            }
            else
            {
                Kontrol(baltaKareSayisi > 5 && baltaUcEnKotu < 0.015f, $"balta: iki parmak ucu agiz kenarinda ({baltaKareSayisi} kare, ort {baltaUcToplam / Mathf.Max(1, baltaKareSayisi) * 100f:F1} cm, en kotu {baltaUcEnKotu * 100f:F1} cm)");
                foreach (var kv in paySonuc) L($"BALTA pay {kv.Key:F1}: sol bilek en cok {kv.Value:F0} (bosta {bostaSolBilek:F0}), parmak ucu - kenar en kotu {(payUc.TryGetValue(kv.Key, out var uu) ? uu * 100f : -1f):F1} cm");
                float enIyi = paySonuc.Count > 0 ? paySonuc.Values.Min() : 999f;
                Kontrol(enIyi < Mathf.Max(50f, bostaSolBilek + 20f), $"balta: en iyi payda sol bilek {enIyi:F0} derece (bosta {bostaSolBilek:F0})");
            }
        });
    }
}
