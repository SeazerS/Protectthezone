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

// GECICI (kopyada, sessiz): 24.11 aksam 2 balta incelemesi: parmaklar yerinde, balta cekilir, kenar parmak uclarinin ustunden gecer; sesler
// (balta_suzme kutuphanede ve 0.85'te caliyor, 1.82'de savrulus). Olcumler: temas - parmak ucu uzakligi, balta kaymasi >= 5 cm, parmak ucu
// kaymasi < balta kaymasi, kenar uzerindeki temas alttan uste ilerliyor, kafa gorusun icinde, sol bilek. Kareler + yakin cekim. -bsOut <klasor>
public static class BaltaSuzmeTest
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
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    public static void Run()
    {
        cikti = Arg("-bsOut") ?? "E:/ptz_out/balta_suzme";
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
            if (olc) Olc();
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

    static void Yakin(string ad, Vector3 hedef, Vector3 bakisYonu, float uzak = 0.3f)
    {
        var go = new GameObject("TestKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.01f; c.fieldOfView = 30f;
        go.transform.position = hedef - bakisYonu.normalized * uzak;
        go.transform.rotation = Quaternion.LookRotation(bakisYonu, cam.transform.up);
        Cek(ad, c);
        Object.DestroyImmediate(go);
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    static float BilekAcisi(Transform kok, string y)
    {
        Transform alt = Bul(kok, "lowerarm_" + y), el = Bul(kok, "hand_" + y), orta = Bul(kok, "middle_01_" + y);
        if (alt == null || el == null || orta == null) return 0f;
        return Vector3.Angle((el.position - alt.position).normalized, (orta.position - el.position).normalized);
    }

    // ---- olcum
    static bool olc;
    static BaltaKollari bk;
    static Vector3 ilkBalta, ilkParmak, ilkTemasYerel;
    static float enKotuTemas, toplamTemas, enBalta, enParmak, enBilek, sonTemasY, ilkTemasY, enKafaVp;
    static int n;
    static bool suzmeSesi, savurSesi;
    static float suzmeSesiT = -1f;

    static void Olc()
    {
        if (bk == null || !SilahInceleme.Suruyor) return;
        float zt = SilahInceleme.Instance.Zaman;
        // sesler: 2B kaynaklar (kopyada ses kapali: isPlaying guvenilmez, klibin kaynaga verilmesine bakilir)
        foreach (var a in Object.FindObjectsOfType<AudioSource>())
        {
            if (a.clip == null) continue;
            if (a.clip.name == "balta_suzme" && !suzmeSesi) { suzmeSesi = true; suzmeSesiT = zt; }
            if (a.clip.name.StartsWith("balta_savur") && zt > 1.6f && zt < 2.3f) savurSesi = true;
        }
        if (bk.SuzmeAgirligi < 0.99f) return;
        var s = SilahTemel.Eldeki;
        Vector3 balta = bk.balta.position, parmak = bk.SonParmakUcu, temas = bk.SonKenarNoktasi;
        float u = Vector3.Distance(parmak, temas);
        float temasY = bk.balta.InverseTransformPoint(temas).y * bk.balta.lossyScale.y;
        if (n == 0) { ilkBalta = balta; ilkParmak = parmak; ilkTemasY = temasY; }
        n++;
        enKotuTemas = Mathf.Max(enKotuTemas, u); toplamTemas += u;
        enBalta = Mathf.Max(enBalta, Vector3.Distance(balta, ilkBalta));
        enParmak = Mathf.Max(enParmak, Vector3.Distance(parmak, ilkParmak));
        enBilek = Mathf.Max(enBilek, BilekAcisi(s.transform, "l"));
        sonTemasY = temasY;
        // kafa (kenarin ust ucu) goruste mi
        Vector3 vp = cam.WorldToViewportPoint(bk.balta.TransformPoint(new Vector3(0f, 0.26f / bk.balta.lossyScale.y, 0.05f / bk.balta.lossyScale.z)));
        enKafaVp = Mathf.Max(enKafaVp, vp.y);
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
        var kut = SesKutuphanesi.Al();
        Kontrol(kut != null && kut.baltaSuzme != null, "kutuphanede baltaSuzme klibi: " + (kut != null && kut.baltaSuzme != null ? kut.baltaSuzme.name + " " + kut.baltaSuzme.length.ToString("F2") + " sn" : "-"));

        Sonra(10, () => gm.SilahiAnindaDegistir(4));
        Sonra(40, () =>
        {
            bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
            Kontrol(bk != null && SilahInceleme.Instance.Baslat(), "balta incelemesi basladi");
            olc = true;
        });
        // 0.1 sn'de bir kare (0.5 - 1.9), uc yakin cekim
        for (int k = 0; k < 15; k++)
        {
            int kk = k;
            Sonra(k == 0 ? 15 : 3, () =>
            {
                float zt = 0.5f + kk * 0.1f;
                Cek($"balta_{zt:0.0}".Replace('.', '_').Replace(',', '_'));
                if (kk == 4 || kk == 7 || kk == 9)
                {
                    Yakin($"yakin_{zt:0.0}".Replace('.', '_').Replace(',', '_'), bk.SonKenarNoktasi, (bk.SonKenarNoktasi - cam.transform.position).normalized, 0.26f);
                    L($"t {zt:F1}: suzme {bk.SuzmeAgirligi:F2} kayma {bk.SuzmeKayma.magnitude * 100f:F1} cm, temas - parmak ucu {Vector3.Distance(bk.SonParmakUcu, bk.SonKenarNoktasi) * 100f:F1} cm, temas y (balta) {bk.balta.InverseTransformPoint(bk.SonKenarNoktasi).y * bk.balta.lossyScale.y * 100f:F1} cm, sol bilek {BilekAcisi(SilahTemel.Eldeki.transform, "l"):F0}");
                }
            });
        }
        Sonra(45, () =>
        {
            olc = false;
            Kontrol(!SilahInceleme.Suruyor, "inceleme bitti (3.2 sn)");
            Kontrol(n > 10 && enKotuTemas < 0.015f, $"parmak uclari kenarda ({n} kare, ort {toplamTemas / Mathf.Max(1, n) * 100f:F1} cm, en kotu {enKotuTemas * 100f:F1} cm)");
            Kontrol(enBalta >= 0.05f, $"balta cekildi: kavrama {enBalta * 100f:F1} cm yer degistirdi");
            Kontrol(enParmak < enBalta, $"parmak ucu baltadan az kipirdadi ({enParmak * 100f:F1} cm)");
            Kontrol(sonTemasY > ilkTemasY + 0.08f, $"kenar temasi alttan uste ilerledi (balta y {ilkTemasY * 100f:F1} -> {sonTemasY * 100f:F1} cm)");
            Kontrol(enKafaVp < 0.98f, $"kafa gorusun icinde kaldi (en ust vp y {enKafaVp:F2})");
            Kontrol(enBilek < 55f, $"sol bilek en cok {enBilek:F0} derece");
            Kontrol(suzmeSesi && suzmeSesiT > 0.7f && suzmeSesiT < 1.05f, $"balta_suzme sesi caldi (t {suzmeSesiT:F2})");
            Kontrol(savurSesi, "ikinci yuze cevirirken hafif savrulus sesi");
        });
    }
}
