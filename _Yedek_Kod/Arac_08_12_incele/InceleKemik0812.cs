using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable A1B kemik / gorunum kapilari. Sniper durbun dugmesi (taret) cevirmesi ve magnum tek el
// cevirmesi her karede (30 fps) olculur: eklem acilari (bilek bukulme / sapma, onkol donmesi, dirsek, parmak bogumlari), karede eklem sicramasi,
// parmak uclarinin taret yuzeyine uzakligi, avuc merkezi, deri - silah agi, izdusumler (durbun / govde dikdortgeni, taret tepesi), tiklar,
// magnumda isaret parmagi - korkuluk merkezi, oteki parmaklar - dönen silah, sol el, bilek hareketi. -kmOut <klasor>, -kmTani (geometri dokumu)
// Ciktilar: sonuc.txt, olcum.csv (pafta0812.py: seri,i,inc_t,isaret), kareler sniper_kemik_NNN / magnum_kemik_NNN, tam / yan kareler
public static class InceleKemik0812
{
    static string cikti;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static bool tani;
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D okuma;
    static readonly List<(string ad, float t, int kare)> sesler = new List<(string, float, int)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float v, string f = "F2") => v.ToString(f, IC);
    static string V(Vector3 v, string f = "F3") => $"({F(v.x, f)}, {F(v.y, f)}, {F(v.z, f)})";

    public static void Run()
    {
        cikti = Arg("-kmOut") ?? "E:/ptz_out/a1b_08_12/kemik";
        tani = Environment.GetCommandLineArgs().Contains("-kmTani");
        ara = Environment.GetCommandLineArgs().Contains("-kmAra");
        // 11.12 (10-12c P2 taramasi): -kmElKayma <cm> -kmElDonus <derece> (SilahInceleme.TestMagnumElKayma / TestMagnumElDonus)
        if (Arg("-kmElKayma") != null) Statik("TestMagnumElKayma", float.Parse(Arg("-kmElKayma"), IC) / 100f);
        if (Arg("-kmElDonus") != null) Statik("TestMagnumElDonus", float.Parse(Arg("-kmElDonus"), IC));
        if (Arg("-kmBasDis") != null) Statik("TestBasParmakDis", float.Parse(Arg("-kmBasDis"), IC));
        if (Arg("-kmKivrim") != null) Statik("TestParmakKivrim", float.Parse(Arg("-kmKivrim"), IC));
        if (Arg("-kmKayma") != null) Statik("TestMagnumKayma", float.Parse(Arg("-kmKayma"), IC) / 100f);
        if (Arg("-kmElIleri") != null) Statik("TestMagnumElIleri", float.Parse(Arg("-kmElIleri"), IC) / 100f);
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        SilahInceleme.SesOlayi += (ad, zt) => sesler.Add((ad, zt, kare));
        csv.AppendLine("seri,i,inc_t,isaret,agirlik,dirsek,bilek_buk,bilek_sap,onkol_don,parmak_min,parmak_max,sicrama_der,sicrama_kemik,el_sicrama_cm,bas_uc_cm,isaret_uc_cm,orta_uc_cm,avuc_taret_cm,el_ag_cm,onkol_ag_cm,parmak_ag_cm,diger_parmak_ag_cm,durbun_ortu,govde_onkol,taret_tepe,donus_der,korkuluk_cm,sag_gor,sol_piksel,eksen_hata,kadraj,panel,cevirme,bilek_itis,diger_kemik,isaret_ag_cm,avuc_ag3_cm,onkol_ag3_cm,el_onkol_der");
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
            if (akis == null) { Kur(); akis = Akis(); }
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        File.WriteAllText(Path.Combine(cikti, "sesler.csv"), "ad,inc_t,kare\n" + string.Join("\n", sesler.Select(s => $"{s.ad},{F(s.t, "F3")},{s.kare}")));
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        okuma = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.205f;
        }
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        var g = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (g != null) { g.saatDursun = true; g.Saat = 23f; }
        L($"kamera yakin kesme {F(cam.nearClipPlane, "F3")}, fov {F(cam.fieldOfView, "F1")}, en-boy {F(cam.aspect, "F3")}, saat sabit 23");
    }

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        okuma.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        okuma.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), okuma.EncodeToJPG(90));
    }

    // silahin solundan yakin kamera (ana kameranin bir kopyasi, HUD'suz)
    static void YanCek(string ad, Vector3 hedef, Vector3 bakis, float uzak = 0.32f, float fov = 34f)
    {
        var go = new GameObject("yan_kamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.cullingMask = cam.cullingMask & ~(1 << 5);
        c.nearClipPlane = 0.01f; c.fieldOfView = fov;
        go.transform.position = hedef - bakis.normalized * uzak;
        go.transform.rotation = Quaternion.LookRotation(bakis, cam.transform.up);
        Cek(ad, c);
        Object.DestroyImmediate(go);
    }

    // ---------------------------------------------------------------- silah / kemik
    static Transform Bul(Transform k, string ad) => k == null ? null : k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static SilahTemel S => SilahTemel.Eldeki;
    static Transform Dugum => S != null ? (S.transform.Find("Silah") ?? S.transform) : null;
    static Transform Kok => BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
    static readonly Dictionary<string, Transform> kemik = new Dictionary<string, Transform>();
    static readonly string[] Parmaklar = { "thumb", "index", "middle", "ring", "pinky" };
    static Transform K(string ad) { if (!kemik.TryGetValue(ad, out var t)) kemik[ad] = t = Bul(S.transform, ad); return t; }

    // ---------------------------------------------------------------- eklem acilari
    class Aci { public float dirsek, buk, sap, burgu, pMin = 999f, pMax = -999f; public string pMinAd = "", pMaxAd = ""; }
    static float isaretSol = 1f, isaretSag = 1f;
    static readonly Dictionary<string, Vector3> basEksenEl = new Dictionary<string, Vector3>();
    static readonly Dictionary<string, float> burguBosta = new Dictionary<string, float>();

    static Vector3 Yanal(string y) => (K("index_01_" + y).position - K("pinky_01_" + y).position).normalized;

    // bostada: parmak bukulme isareti (kavrayista bogumlar avuca dogru +), bas parmak ekseni (el uzayi), onkol donmesi tabani
    static void AciTabanAl(string y)
    {
        kemik.Clear();
        Vector3 l = Yanal(y);
        float top = 0f;
        foreach (var p in Parmaklar.Skip(1))
        {
            Vector3 a = K(p + "_02_" + y).position - K(p + "_01_" + y).position, b = K(p + "_03_" + y).position - K(p + "_02_" + y).position;
            top += Isaretli(a, b, l);
        }
        if (y == "l") isaretSol = top >= 0f ? 1f : -1f; else isaretSag = top >= 0f ? 1f : -1f;
        Vector3 t1 = K("thumb_01_" + y).position, t2 = K("thumb_02_" + y).position, t3 = K("thumb_03_" + y).position, te = K("thumb_03_" + y + "_end").position;
        Vector3 e = Vector3.Cross(t2 - t1, te - t2);
        if (e.magnitude < 1e-6f || Vector3.Angle(t2 - t1, te - t2) < 8f) e = Vector3.Cross(t2 - t1, Vector3.Cross(K("middle_01_" + y).position - K("hand_" + y).position, l));
        basEksenEl[y] = K("hand_" + y).InverseTransformDirection(e.normalized);
        var a0 = Acilar(y, false);
        burguBosta[y] = a0.burgu;
        L($"BILGI aci tabani {y}: parmak isareti {(y == "l" ? isaretSol : isaretSag)} (PIP toplami {F(top, "F0")}), bosta dirsek {F(a0.dirsek, "F0")}, bilek bukulme {F(a0.buk, "F1")}, sapma {F(a0.sap, "F1")}, parmak {F(a0.pMin, "F0")} ({a0.pMinAd}) .. {F(a0.pMax, "F0")} ({a0.pMaxAd})");
    }

    static float Isaretli(Vector3 a, Vector3 b, Vector3 eksen) => Vector3.SignedAngle(Vector3.ProjectOnPlane(a, eksen), Vector3.ProjectOnPlane(b, eksen), eksen);

    static Aci Acilar(string y, bool fark = true)
    {
        var r = new Aci();
        Vector3 s = K("upperarm_" + y).position, e = K("lowerarm_" + y).position, w = K("hand_" + y).position;
        r.dirsek = Vector3.Angle(s - e, w - e);
        Vector3 f = (w - e).normalized, h = (K("middle_01_" + y).position - w).normalized;
        Vector3 l = Yanal(y);
        Vector3 lp = Vector3.ProjectOnPlane(l, f).normalized, n = Vector3.Cross(f, lp);
        r.buk = Mathf.Atan2(Vector3.Dot(h, n), Vector3.Dot(h, f)) * Mathf.Rad2Deg;
        r.sap = Mathf.Atan2(Vector3.Dot(h, lp), Vector3.Dot(h, f)) * Mathf.Rad2Deg;
        Vector3 en = Vector3.Cross(s - e, w - e).normalized;
        float burgu = Vector3.SignedAngle(en, lp, f);
        r.burgu = fark && burguBosta.TryGetValue(y, out var b0) ? Mathf.DeltaAngle(b0, burgu) : burgu;
        float isr = y == "l" ? isaretSol : isaretSag;
        foreach (var p in Parmaklar.Skip(1))
        {
            Vector3[] P = { w, K(p + "_01_" + y).position, K(p + "_02_" + y).position, K(p + "_03_" + y).position, K(p + "_03_" + y + "_end").position };
            for (int j = 1; j <= 3; j++)
            {
                float a = isr * Isaretli(P[j] - P[j - 1], P[j + 1] - P[j], l);
                if (a < r.pMin) { r.pMin = a; r.pMinAd = p + j; }
                if (a > r.pMax) { r.pMax = a; r.pMaxAd = p + j; }
            }
        }
        if (basEksenEl.TryGetValue(y, out var be))
        {
            Vector3 ex = K("hand_" + y).TransformDirection(be);
            Vector3[] T = { K("thumb_01_" + y).position, K("thumb_02_" + y).position, K("thumb_03_" + y).position, K("thumb_03_" + y + "_end").position };
            for (int j = 1; j <= 2; j++)
            {
                float a = Isaretli(T[j] - T[j - 1], T[j + 1] - T[j], ex);
                if (a < r.pMin) { r.pMin = a; r.pMinAd = "thumb" + (j + 1); }
                if (a > r.pMax) { r.pMax = a; r.pMaxAd = "thumb" + (j + 1); }
            }
        }
        return r;
    }

    // karede eklem sicramasi: kol + el + parmak kemiklerinin yerel donus farki
    static readonly Dictionary<Transform, Quaternion> oncekiYerel = new Dictionary<Transform, Quaternion>();
    static List<Transform> kolKemikleri = new List<Transform>();
    static void KolKemikleriAl(string y)
    {
        kolKemikleri = new List<Transform> { K("upperarm_" + y), K("lowerarm_" + y), K("lowerarm_" + y + ".001"), K("hand_" + y) };
        foreach (var p in Parmaklar) for (int j = 1; j <= 3; j++) kolKemikleri.Add(K($"{p}_0{j}_{y}"));
        kolKemikleri.RemoveAll(x => x == null);
        oncekiYerel.Clear();
        oncekiEklem.Clear();
    }
    // 08.12 gece 2. tur: eklem = anatomik ust kemige gore (lowerarm_x.001 kokun cocugu ama on kolun burgu kemigi: lowerarm_x'e gore);
    // eski olcu (yerel donus, 08-12 ile karsilastirma icin) sicramaEski'de
    static readonly Dictionary<Transform, Quaternion> oncekiEklem = new Dictionary<Transform, Quaternion>();
    static float sicramaEski;
    static string sicramaEskiAd = "-";
    static float Sicrama(out string ad)
    {
        float en = 0f; ad = "-"; sicramaEski = 0f; sicramaEskiAd = "-";
        foreach (var t in kolKemikleri)
        {
            if (oncekiYerel.TryGetValue(t, out var q)) { float a = Quaternion.Angle(q, t.localRotation); if (a > sicramaEski) { sicramaEski = a; sicramaEskiAd = t.name; } }
            oncekiYerel[t] = t.localRotation;
            Transform ust = t.name.EndsWith(".001") ? K(t.name.Substring(0, t.name.Length - 4)) : t.parent;
            Quaternion e = Quaternion.Inverse(ust != null ? ust.rotation : Quaternion.identity) * t.rotation;
            if (oncekiEklem.TryGetValue(t, out var qe)) { float a = Quaternion.Angle(qe, e); if (a > en) { en = a; ad = t.name; } }
            oncekiEklem[t] = e;
        }
        return en;
    }

    // ---------------------------------------------------------------- taret (durbun ustundeki dugme): orgu ustunden bagimsiz bulunur
    static MeshFilter durbunMf, govdeMf;
    static Vector3 taretMerkezK, taretEksenK; // kok uzayi: eksen uzerindeki kapak tepesi, eksen
    static float taretR, taretYuk;           // kapak yaricapi, kapak boyu (tepeden asagi)
    static bool taretVar;

    static void TaretBul()
    {
        taretVar = false;
        durbunMf = null; govdeMf = null;
        foreach (var mf in Dugum.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            string ad = mf.sharedMesh.name.ToLowerInvariant();
            if (durbunMf == null && ad.Contains("scope")) durbunMf = mf;
            if (ad.Contains("rifle") && (govdeMf == null || mf.sharedMesh.vertexCount > govdeMf.sharedMesh.vertexCount)) govdeMf = mf;
        }
        if (durbunMf == null) { L("BILGI durbun orgusu yok"); return; }
        var kok = Kok;
        // eksen: durbunun kendi eksenlerinden kok yukarisina en yakini
        Vector3 en = Vector3.up; float enA = 999f;
        foreach (var e in new[] { durbunMf.transform.up, -durbunMf.transform.up, durbunMf.transform.right, -durbunMf.transform.right, durbunMf.transform.forward, -durbunMf.transform.forward })
        {
            float a = Vector3.Angle(kok.InverseTransformDirection(e), Vector3.up);
            if (a < enA) { enA = a; en = kok.InverseTransformDirection(e).normalized; }
        }
        taretEksenK = en;
        var v = durbunMf.sharedMesh.vertices;
        var m = durbunMf.transform.localToWorldMatrix;
        var p = v.Select(x => kok.InverseTransformPoint(m.MultiplyPoint3x4(x))).ToArray();
        float ust = p.Max(x => Vector3.Dot(x, en));
        Vector3 tepe = p.First(x => Vector3.Dot(x, en) >= ust - 1e-6f);
        var ustler = p.Where(x => Vector3.Dot(x, en) > ust - 0.003f && Vector3.ProjectOnPlane(x - tepe, en).magnitude < 0.035f).ToList();
        Vector3 orta = ustler.Aggregate(Vector3.zero, (a, b) => a + b) / ustler.Count;
        Vector3 eks0 = orta - en * Vector3.Dot(orta, en);
        // profil: 1 mm dilimlerde eksenden en buyuk yaricap
        var prof = new List<(float h, float r)>();
        for (int i = 0; i < 40; i++)
        {
            float h0 = ust - (i + 1) * 0.001f, h1 = ust - i * 0.001f;
            float r = 0f;
            foreach (var x in p)
            {
                float h = Vector3.Dot(x, en);
                if (h < h0 || h > h1) continue;
                float rr = Vector3.ProjectOnPlane(x - eks0, en).magnitude;
                if (rr < 0.04f) r = Mathf.Max(r, rr);
            }
            prof.Add((i * 0.001f, r));
        }
        L("BILGI taret profili (tepeden mm: yaricap mm): " + string.Join(" ", prof.Select(x => F(x.h * 1000f, "F0") + ":" + F(x.r * 1000f, "F1"))));
        // kapak: tepeden asagi, kose olmayan (yan duvar) dilimler atlanir; yaricap kapagin %90'inin altina inen ilk dilim boyun
        float rKapak = prof.Take(3).Max(x => x.r); int alt = 0;
        for (int i = 3; i < prof.Count; i++)
        {
            if (prof[i].r <= 0f) continue;
            if (prof[i].r < 0.9f * rKapak) { alt = i; break; }
            rKapak = Mathf.Max(rKapak, prof[i].r);
        }
        // boyun ust kenari kapagin alt pahi: kapak boyu son genis dilimden 1 mm asagi
        int sonGenis = prof.FindLastIndex(x => x.h < alt * 0.001f && x.r >= 0.9f * rKapak);
        taretR = rKapak; taretYuk = (sonGenis + 1.5f) * 0.001f;
        taretMerkezK = eks0 + en * ust;
        taretVar = true;
        L($"BILGI taret (kok uzayi): tepe {V(taretMerkezK)}, eksen {V(taretEksenK)} (kok yukarisina {F(enA, "F1")} derece), kapak yaricapi {F(taretR * 100f)} cm, kapak boyu {F(taretYuk * 100f)} cm; durbun {durbunMf.name}, govde {(govdeMf != null ? govdeMf.name : "-")}");
    }

    static Vector3 TaretTepeDunya => Kok.TransformPoint(taretMerkezK);
    static Vector3 TaretEksenDunya => Kok.TransformDirection(taretEksenK).normalized;

    // noktanin kapak silindirine uzakligi (cm; - = icinde)
    static float TaretUzak(Vector3 p)
    {
        Vector3 a = TaretEksenDunya, tp = TaretTepeDunya;
        Vector3 d = p - tp;
        float h = Vector3.Dot(d, a);           // tepeye gore yukseklik (+ yukari)
        float r = Vector3.ProjectOnPlane(d, a).magnitude;
        float dy = h > 0f ? h : (h < -taretYuk ? -taretYuk - h : 0f);
        float dr = Mathf.Max(0f, r - taretR);
        if (dy == 0f && dr == 0f) return -Mathf.Min(taretR - r, Mathf.Min(-h, taretYuk + h)) * 100f;
        return Mathf.Sqrt(dy * dy + dr * dr) * 100f;
    }

    // elin taret ekseni cevresindeki acisi (avuc merkezinin eksen etrafindaki yonu, kok uzayinda)
    static float TaretAzimut(Vector3 p)
    {
        Vector3 a = taretEksenK, d = Vector3.ProjectOnPlane(Kok.InverseTransformPoint(p) - taretMerkezK, a);
        Vector3 x = Vector3.ProjectOnPlane(Vector3.right, a).normalized, z = Vector3.Cross(x, a);
        return Mathf.Atan2(Vector3.Dot(d, z), Vector3.Dot(d, x)) * Mathf.Rad2Deg;
    }

    static Vector3 AvucMerkezi(string y) => (K("hand_" + y).position + K("index_01_" + y).position + K("middle_01_" + y).position + K("ring_01_" + y).position + K("pinky_01_" + y).position) / 5f;

    // ---------------------------------------------------------------- kol derisi ve silah agi (A1 InceleKapi0812 ile ayni yontem, taraf / parmak ayrimli)
    // 11.12: bolge = 0 avuc (hand + magnumda thumb_01), 1 onkol, 2 bas, 3 isaret, 4 orta, 5 yuzuk, 6 serce
    class Deri { public SkinnedMeshRenderer smr; public Vector3[] v; public BoneWeight[] bw; public Matrix4x4[] bp; public int[] taraf, tur, ucgen, bolge; public bool[] isaretP; public int[] secili; }
    static Deri deri;
    static Vector3[] deriDunya = new Vector3[0];
    static Matrix4x4[] kemikM = new Matrix4x4[0];
    static readonly List<(MeshFilter mf, Vector3[] v, int[] t, bool durbun, bool govde)> silahAg = new List<(MeshFilter, Vector3[], int[], bool, bool)>();
    static string taraf = "l";

    static void AgHazirla(string y)
    {
        taraf = y;
        deri = null; silahAg.Clear(); izgaralar.Clear(); agMenzil = 1;
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var m = smr.sharedMesh;
            if (m == null || !m.isReadable || smr.bones == null || !smr.bones.Any(b => b != null && b.name == "hand_" + y)) continue;
            var bw = m.boneWeights;
            if (bw == null || bw.Length != m.vertexCount) continue;
            var d = new Deri { smr = smr, v = m.vertices, bw = bw, bp = m.bindposes, ucgen = m.triangles };
            int n = bw.Length;
            d.taraf = new int[n]; d.tur = new int[n]; d.isaretP = new bool[n]; d.bolge = new int[n];
            for (int i = 0; i < n; i++)
            {
                var b = smr.bones[bw[i].boneIndex0];
                if (b == null || bw[i].weight0 < 0.35f) continue;
                string a = b.name;
                // magnumda bas parmagin kok kemigi (thumb_01) avucun parcasi (tenar): parmak sayilmaz; sniperda A1 G-S3 ile ayni siniflama
                bool parmak = Parmaklar.Any(pp => a.StartsWith(pp)) && !(y == "r" && a.StartsWith("thumb_01"));
                bool el = a.StartsWith("hand_") || parmak, onkol = a.StartsWith("lowerarm");
                if (!el && !onkol) continue;
                bool sol = a.EndsWith("_l") || a.Contains("_l.") || a.EndsWith("_l_end");
                d.taraf[i] = sol ? 1 : 2;
                d.tur[i] = parmak ? 1 : onkol ? 2 : 0;
                d.isaretP[i] = a.StartsWith("index");
                d.bolge[i] = onkol ? 1 : !parmak ? 0 : a.StartsWith("thumb") ? 2 : a.StartsWith("index") ? 3 : a.StartsWith("middle") ? 4 : a.StartsWith("ring") ? 5 : 6;
            }
            int ist = y == "l" ? 1 : 2;
            d.secili = Enumerable.Range(0, n).Where(i => d.taraf[i] == ist).ToArray();
            deri = d;
            break;
        }
        foreach (var mf in Dugum.GetComponentsInChildren<MeshFilter>(false))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            string ad = (mf.name + " " + mf.sharedMesh.name).ToLowerInvariant();
            if (ad.Contains("kovan") || ad.Contains("muzzle") || ad.Contains("mermi")) continue;
            silahAg.Add((mf, mf.sharedMesh.vertices, mf.sharedMesh.triangles, ad.Contains("scope"), ad.Contains("rifle")));
        }
        L($"ag ({y}): deri {(deri != null ? deri.smr.name + " " + deri.secili.Length + " kose" : "YOK")}, silah orgusu {string.Join(" ", silahAg.Select(x => x.mf.name + ":" + x.t.Length / 3))}");
    }

    static void DeriPisir()
    {
        if (deri == null) return;
        var bones = deri.smr.bones;
        if (kemikM.Length != bones.Length) kemikM = new Matrix4x4[bones.Length];
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deri.bp[b] : Matrix4x4.identity;
        if (deriDunya.Length != deri.v.Length) deriDunya = new Vector3[deri.v.Length];
        for (int i = 0; i < deri.v.Length; i++)
        {
            var w = deri.bw[i]; var v = deri.v[i];
            Vector3 p = kemikM[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
            if (w.weight1 > 0f) p += kemikM[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
            if (w.weight2 > 0f) p += kemikM[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
            if (w.weight3 > 0f) p += kemikM[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
            deriDunya[i] = p;
        }
    }

    // hiz icin: her orgunun izgarasi bir kez, orgunun kendi (olcekli) uzayinda kurulur; nokta oraya tasinip yalniz komsu hucrelerde aranir
    // (1 cm'ye kadar tam; otesi "uzak" = 1)
    const float Hucre = 0.01f;
    static long Anahtar(int x, int y, int z) => ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (long)(z & 0x1FFFFF);
    class AgIzgara { public Transform tr; public Vector3 olcek; public Vector3[] u; public Vector3[] n; public Bounds sinir; public Dictionary<long, List<int>> iz = new Dictionary<long, List<int>>(); }
    static readonly List<AgIzgara> izgaralar = new List<AgIzgara>();

    static void AgDunya()
    {
        if (izgaralar.Count == silahAg.Count) return;
        izgaralar.Clear();
        foreach (var (mf, v, t, _, _) in silahAg)
        {
            var g = new AgIzgara { tr = mf.transform, olcek = mf.transform.lossyScale };
            g.u = new Vector3[t.Length]; g.n = new Vector3[t.Length / 3];
            g.sinir = new Bounds(Vector3.Scale(v[t[0]], g.olcek), Vector3.zero);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = Vector3.Scale(v[t[i]], g.olcek), b = Vector3.Scale(v[t[i + 1]], g.olcek), c = Vector3.Scale(v[t[i + 2]], g.olcek);
                g.u[i] = a; g.u[i + 1] = b; g.u[i + 2] = c;
                var n = Vector3.Cross(b - a, c - a);
                g.n[i / 3] = n.sqrMagnitude > 1e-14f ? n.normalized : Vector3.zero;
                g.sinir.Encapsulate(a); g.sinir.Encapsulate(b); g.sinir.Encapsulate(c);
                Vector3 mn = Vector3.Min(a, Vector3.Min(b, c)), mx = Vector3.Max(a, Vector3.Max(b, c));
                int x0 = Mathf.FloorToInt(mn.x / Hucre), x1 = Mathf.FloorToInt(mx.x / Hucre), y0 = Mathf.FloorToInt(mn.y / Hucre), y1 = Mathf.FloorToInt(mx.y / Hucre);
                int z0 = Mathf.FloorToInt(mn.z / Hucre), z1 = Mathf.FloorToInt(mx.z / Hucre);
                if ((x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 4000) continue;
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
                {
                    long k = Anahtar(x, y, z);
                    if (!g.iz.TryGetValue(k, out var l)) g.iz[k] = l = new List<int>();
                    l.Add(i / 3);
                }
            }
            g.sinir.Expand(2f * agMenzil * Hucre);
            izgaralar.Add(g);
        }
    }

    // 11.12 (Fable 10-12c): arama yaricapi hucre sayisiyla (agMenzil 1 = +-1 cm, sniper; magnumda 3 = +-3 cm, 1 cm'de doyan olcu yok);
    // en yakin orgunun sirasi agSonOrgu'da kalir (hangi parca: handle / chamber / hammer ...)
    static int agMenzil = 1, agSonOrgu = -1;
    static float AgUzaklik(Vector3 pd)
    {
        float doy = agMenzil * Hucre;
        float en = doy * doy, isaret = 1f; bool bulundu = false; agSonOrgu = -1;
        for (int gi = 0; gi < izgaralar.Count; gi++)
        {
            var g = izgaralar[gi];
            Vector3 p = Vector3.Scale(g.tr.InverseTransformPoint(pd), g.olcek);
            if (!g.sinir.Contains(p)) continue;
            int cx = Mathf.FloorToInt(p.x / Hucre), cy = Mathf.FloorToInt(p.y / Hucre), cz = Mathf.FloorToInt(p.z / Hucre);
            for (int x = cx - agMenzil; x <= cx + agMenzil; x++) for (int y = cy - agMenzil; y <= cy + agMenzil; y++) for (int z = cz - agMenzil; z <= cz + agMenzil; z++)
            {
                if (!g.iz.TryGetValue(Anahtar(x, y, z), out var l)) continue;
                foreach (int id in l)
                {
                    Vector3 q = NoktaUcgen(p, g.u[id * 3], g.u[id * 3 + 1], g.u[id * 3 + 2]);
                    float d = (q - p).sqrMagnitude;
                    // 11.12: iceride sayilmasi icin en yakin yuzeye normal boyunca girmis olmali (tambur yuvalarinin ic yuzleri disaridaki
                    // noktayi yalancidan "3 cm iceride" gosteriyordu: tek kare -2.9 sicramalari)
                    if (d < en) { en = d; bulundu = true; isaret = Vector3.Dot(p - q, g.n[id]) < -0.5f * Mathf.Sqrt(d) - 1e-5f ? -1f : 1f; agSonOrgu = gi; }
                }
            }
        }
        return bulundu ? Mathf.Sqrt(en) * isaret : doy;
    }

    static Vector3 NoktaUcgen(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float den = 1f / (va + vb + vc);
        return a + ab * (vb * den) + ac * (vc * den);
    }

    // secili taraf: avuc, onkol, parmak, (isaret disi) oteki parmaklar - silah agi en kisa (cm)
    static float isaretAgSon, onkolOrtuSon, durbunOrtuSon, durbunOndeSon;
    static int onkolGorSon;
    static string digerAdSon = "-";
    static int agAdim = 2;
    // 11.12: bolge basina en kisa uzaklik + en yakin silah parcasi (P1 tablosu, K-M11)
    static readonly string[] BolgeAd = { "avuc", "onkol", "bas", "isaret", "orta", "yuzuk", "serce" };
    static readonly float[] bolgeDSon = new float[7];
    static readonly string[] bolgeParcaSon = new string[7];
    static void KolAgUzakligi(out float el, out float onkol, out float parmak, out float diger)
    {
        float doy = agMenzil * Hucre * 100f;
        el = onkol = parmak = diger = isaretAgSon = doy;
        digerAdSon = "-";
        for (int b = 0; b < 7; b++) { bolgeDSon[b] = doy; bolgeParcaSon[b] = "-"; }
        if (deri == null || silahAg.Count == 0) return;
        for (int k = 0; k < deri.secili.Length; k += agAdim)
        {
            int i = deri.secili[k];
            float d = AgUzaklik(deriDunya[i]) * 100f;
            int bg = deri.bolge[i];
            if (d < bolgeDSon[bg]) { bolgeDSon[bg] = d; bolgeParcaSon[bg] = agSonOrgu >= 0 ? silahAg[agSonOrgu].mf.name : "-"; }
            if (deri.tur[i] == 1)
            {
                parmak = Mathf.Min(parmak, d);
                if (deri.isaretP[i]) isaretAgSon = Mathf.Min(isaretAgSon, d);
                else if (d < diger) { diger = d; digerAdSon = deri.smr.bones[deri.bw[i].boneIndex0].name; }
            }
            else if (deri.tur[i] == 2) onkol = Mathf.Min(onkol, d);
            else el = Mathf.Min(el, d);
        }
    }

    // izdusum: 480x270 derinlik izgarasi
    const int GW = 480, GH = 270;
    static readonly float[] zSilah = new float[GW * GH], zKol = new float[GW * GH], zOnkol = new float[GW * GH], zObur = new float[GW * GH];
    static readonly bool[] durbunPiksel = new bool[GW * GH], govdePiksel = new bool[GW * GH];

    // durbun dikdortgeninde gorunen kol (el + onkol) payi, govde dikdortgeninde gorunen onkol payi, taret tepesi gorunur mu, obur kolun gorunen pikseli
    static void Izdusum(out float durbun, out float govde, out float tepe, out int oburPiksel)
    {
        durbun = govde = 0f; tepe = -1f; oburPiksel = 0;
        if (deri == null) return;
        for (int i = 0; i < zSilah.Length; i++) { zSilah[i] = zKol[i] = zOnkol[i] = zObur[i] = float.MaxValue; durbunPiksel[i] = govdePiksel[i] = false; }
        foreach (var (mf, v, t, d, g) in silahAg)
        {
            var m = mf.transform.localToWorldMatrix;
            bool[] isr = d ? durbunPiksel : g ? govdePiksel : null;
            for (int i = 0; i + 2 < t.Length; i += 3) Ciz(m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), zSilah, isr);
        }
        var u = deri.ucgen;
        int ist = taraf == "l" ? 1 : 2, obur = 3 - ist;
        for (int i = 0; i + 2 < u.Length; i += 3)
        {
            int a = u[i], b = u[i + 1], c = u[i + 2];
            if (deri.taraf[a] == ist || deri.taraf[b] == ist || deri.taraf[c] == ist)
            {
                Ciz(deriDunya[a], deriDunya[b], deriDunya[c], zKol, null);
                if (deri.tur[a] == 2 && deri.tur[b] == 2 && deri.tur[c] == 2) Ciz(deriDunya[a], deriDunya[b], deriDunya[c], zOnkol, null);
            }
            else if (S is Magnum && deri.taraf[a] == obur && deri.taraf[b] == obur && deri.taraf[c] == obur) Ciz(deriDunya[a], deriDunya[b], deriDunya[c], zObur, null);
        }
        for (int i = 0; i < zObur.Length; i++) if (zObur[i] < zSilah[i] && zObur[i] < float.MaxValue) oburPiksel++;
        durbun = Pay(durbunPiksel, zKol);
        govde = Pay(govdePiksel, zOnkol);
        // silahin kendi pikselleri: onkol onunde (silahin onunden gecis) ve kol durbunun ustunde
        int silahP = 0, onkolOnde = 0, durbunP = 0, kolDurbunde = 0, onkolGor = 0;
        int bxa = GW, bxb = -1, bya = GH, byb = -1;
        for (int i = 0; i < zSilah.Length; i++)
        {
            if (zOnkol[i] < float.MaxValue && zOnkol[i] < zSilah[i]) onkolGor++;
            if (zSilah[i] >= float.MaxValue) continue;
            silahP++;
            if (zOnkol[i] < zSilah[i]) onkolOnde++;
            if (durbunPiksel[i])
            {
                durbunP++; if (zKol[i] < zSilah[i]) kolDurbunde++;
                int px = i % GW, py = i / GW;
                bxa = Math.Min(bxa, px); bxb = Math.Max(bxb, px); bya = Math.Min(bya, py); byb = Math.Max(byb, py);
            }
        }
        onkolOrtuSon = silahP > 0 ? onkolOnde / (float)silahP : 0f;
        durbunOrtuSon = durbunP > 0 ? kolDurbunde / (float)durbunP : 0f;
        // 08.12 gece 2. tur (Fable): K-S3 derinlikli: yalniz durbunun ONUNDE (kameraya yakin) kalan kol pikselleri / durbun dikdortgeni
        durbunOndeSon = bxb >= 0 ? kolDurbunde / (float)((bxb - bxa + 1) * (byb - bya + 1)) : 0f;
        onkolGorSon = onkolGor;
        if (taretVar && S is Sniper)
        {
            // tepe: kapak ustunde merkez + 6 nokta (0.6 R); kameraya bakiyor ve kol onunde degilse gorunur
            Vector3 a = TaretEksenDunya, tp = TaretTepeDunya;
            Vector3 x = Vector3.ProjectOnPlane(cam.transform.right, a).normalized, z = Vector3.Cross(a, x);
            int gor = 0, top = 0;
            bool bakar = Vector3.Dot(a, cam.transform.position - tp) > 0f;
            for (int k = -1; k < 6; k++)
            {
                Vector3 q = k < 0 ? tp : tp + (x * Mathf.Cos(k * Mathf.PI / 3f) + z * Mathf.Sin(k * Mathf.PI / 3f)) * taretR * 0.6f;
                top++;
                Vector3 vp = cam.WorldToViewportPoint(q);
                if (!bakar || vp.z < cam.nearClipPlane || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
                int px = Mathf.Clamp((int)(vp.x * GW), 0, GW - 1), py = Mathf.Clamp((int)(vp.y * GH), 0, GH - 1);
                if (zKol[py * GW + px] < vp.z - 0.002f) continue;
                gor++;
            }
            tepe = gor / (float)top;
        }
    }

    static float Pay(bool[] isaret, float[] z)
    {
        int xa = GW, xb = -1, ya = GH, yb = -1;
        for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++) if (isaret[y * GW + x]) { xa = Math.Min(xa, x); xb = Math.Max(xb, x); ya = Math.Min(ya, y); yb = Math.Max(yb, y); }
        if (xb < 0) return 0f;
        int alan = (xb - xa + 1) * (yb - ya + 1), say = 0;
        for (int y = ya; y <= yb; y++) for (int x = xa; x <= xb; x++) { int i = y * GW + x; if (z[i] < zSilah[i] && z[i] < float.MaxValue) say++; }
        return say / (float)alan;
    }

    static void Ciz(Vector3 a, Vector3 b, Vector3 c, float[] z, bool[] isaret)
    {
        Vector3 pa = cam.WorldToViewportPoint(a), pb = cam.WorldToViewportPoint(b), pc = cam.WorldToViewportPoint(c);
        if (pa.z < cam.nearClipPlane || pb.z < cam.nearClipPlane || pc.z < cam.nearClipPlane) return;
        float ax = pa.x * GW, ay = pa.y * GH, bx = pb.x * GW, by = pb.y * GH, cx = pc.x * GW, cy = pc.y * GH;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx)))), x1 = Mathf.Min(GW - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy)))), y1 = Mathf.Min(GH - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));
        if (x0 > x1 || y0 > y1) return;
        float alan = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
        if (Mathf.Abs(alan) < 1e-6f) return;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) / alan;
                float w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) / alan;
                float w2 = 1f - w0 - w1;
                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                float zz = w0 * pa.z + w1 * pb.z + w2 * pc.z;
                int i = y * GW + x;
                if (zz < z[i]) z[i] = zz;
                if (isaret != null) isaret[i] = true;
            }
    }

    // ---------------------------------------------------------------- magnum: korkuluk merkezi (incelemenin donme merkezi), eksen, kadraj, panel
    static Transform govdeT;
    static Quaternion govdeTabanDonus;
    static Vector3 modelEksen = Vector3.right;

    static void MagnumTabanAl()
    {
        govdeT = Dugum != null ? Dugum.Find("gun_complete_v2") : null;
        if (govdeT == null) return;
        govdeTabanDonus = govdeT.localRotation;
        var tambur = Bul(govdeT, "chamber");
        var agiz = S.AtesParticle != null ? S.AtesParticle.transform : null;
        Vector3 namlu = tambur != null && agiz != null ? govdeT.InverseTransformDirection(agiz.position - tambur.position).normalized : Vector3.forward;
        modelEksen = Mathf.Abs(namlu.z) > 0.9f ? Vector3.right : Vector3.forward;
    }

    static Vector3 KorkulukMerkezi()
    {
        var si = SilahInceleme.Instance;
        var g = typeof(SilahInceleme).GetField("govde", O)?.GetValue(si) as Transform;
        var pv = typeof(SilahInceleme).GetField("pivotYerel", O)?.GetValue(si);
        if (g != null && pv is Vector3 p && p != Vector3.zero) return g.TransformPoint(p);
        var tr = Bul(govdeT, "trigger");
        var r = tr != null ? tr.GetComponent<Renderer>() : null;
        return r != null ? r.bounds.center : (tr != null ? tr.position : Vector3.zero);
    }

    // korkuluk haritasi: govdenin yan duzleminde (yukari x ileri) 2 mm hucreler; T tetik orgusu, M govde orgusu (orta duzleme 6 mm), F isaret
    // parmagi, C tetik orgusu sinir ortasi; sol el kemiklerinin ekran yeri
    static void KorkulukDok()
    {
        if (govdeT == null) return;
        var tr = Bul(govdeT, "trigger"); var mb = Bul(govdeT, "mainbody");
        var mfT = tr != null ? tr.GetComponent<MeshFilter>() : null; var mfM = mb != null ? mb.GetComponent<MeshFilter>() : null;
        if (mfT == null) return;
        Vector3 c = mfT.GetComponent<Renderer>().bounds.center;
        Vector3 ex = govdeT.TransformDirection(modelEksen).normalized, yk = govdeT.up, il = Vector3.Cross(ex, yk).normalized;
        yk = Vector3.Cross(il, ex).normalized;
        const int N = 36; const float H = 0.002f;
        var g = new char[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) g[i, j] = '.';
        void Koy(Vector3 w, char ch, float yan)
        {
            Vector3 d = w - c;
            if (Mathf.Abs(Vector3.Dot(d, ex)) > yan) return;
            int x = Mathf.FloorToInt(Vector3.Dot(d, il) / H) + N / 2, y = N / 2 - 1 - Mathf.FloorToInt(Vector3.Dot(d, yk) / H);
            if (x < 0 || y < 0 || x >= N || y >= N) return;
            if (g[y, x] == '.' || ch == 'F' || ch == 'C') g[y, x] = ch;
        }
        if (mfM != null) foreach (var v in mfM.sharedMesh.vertices) Koy(mfM.transform.TransformPoint(v), 'M', 0.006f);
        foreach (var v in mfT.sharedMesh.vertices) Koy(mfT.transform.TransformPoint(v), 'T', 0.01f);
        Vector3[] P = { K("index_01_r").position, K("index_02_r").position, K("index_03_r").position, K("index_03_r_end").position };
        for (int i = 0; i < 3; i++) for (int k = 0; k <= 20; k++) Koy(Vector3.Lerp(P[i], P[i + 1], k / 20f), 'F', 1f);
        Koy(c, 'C', 1f);
        var sb2 = new StringBuilder();
        for (int i = 0; i < N; i++) { for (int j = 0; j < N; j++) sb2.Append(g[i, j]); sb2.Append('\n'); }
        L($"TANI korkuluk haritasi (2 mm; sag = {V(cam.transform.InverseTransformDirection(il), "F2")}, ust = {V(cam.transform.InverseTransformDirection(yk), "F2")}; C = tetik sinir ortasi {V(cam.transform.InverseTransformPoint(c))}):\n" + sb2);
        float ud = 9f; for (int i = 0; i < 3; i++) ud = Mathf.Min(ud, DoguUzak(c, P[i], P[i + 1]));
        L($"TANI isaret parmagi - tetik sinir ortasi {F(ud * 100f)} cm; tetik sinir yari boy {V(mfT.sharedMesh.bounds.extents, "F4")} (yerel), olcek {V(tr.lossyScale)}");
        foreach (var ad in new[] { "upperarm_l", "lowerarm_l", "hand_l", "middle_01_l" })
        {
            var t = K(ad);
            if (t != null) L($"TANI magnum {ad} ekran {V(cam.WorldToViewportPoint(t.position))}");
        }
    }

    // tetik orgusu sinir ortasinin isaret parmagina uzakligi (cm; bilgi)
    static float TetikOrtaUzak()
    {
        var tr = govdeT != null ? Bul(govdeT, "trigger") : null;
        var r = tr != null ? tr.GetComponent<Renderer>() : null;
        if (r == null) return -1f;
        Vector3 c = r.bounds.center;
        Vector3[] P = { K("index_01_r").position, K("index_02_r").position, K("index_03_r").position, K("index_03_r_end").position };
        float en = 9f;
        for (int i = 0; i < 3; i++) en = Mathf.Min(en, DoguUzak(c, P[i], P[i + 1]));
        return en * 100f;
    }

    static float DoguUzak(Vector3 p, Vector3 a, Vector3 b) { Vector3 ab = b - a; float s = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude)); return (a + ab * s - p).magnitude; }

    static float IsaretKorkuluk()
    {
        Vector3 c = KorkulukMerkezi();
        Vector3[] P = { K("index_01_r").position, K("index_02_r").position, K("index_03_r").position, K("index_03_r_end").position };
        float en = 9f;
        for (int i = 0; i < 3; i++) en = Mathf.Min(en, DoguUzak(c, P[i], P[i + 1]));
        return en * 100f;
    }

    static Rect panelRect;
    static bool panelVar;
    static void PanelBul()
    {
        var kt = gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas.transform : null;
        var p = kt != null ? kt.Find("Panel") as RectTransform : null;
        if (p == null) { L("BILGI mermi paneli bulunamadi"); return; }
        Canvas.ForceUpdateCanvases();
        var k = new Vector3[4];
        p.GetWorldCorners(k);
        float xa = float.MaxValue, xb = float.MinValue, ya = float.MaxValue, yb = float.MinValue;
        foreach (var c in k) { var s = cam.WorldToScreenPoint(c); xa = Mathf.Min(xa, s.x); xb = Mathf.Max(xb, s.x); ya = Mathf.Min(ya, s.y); yb = Mathf.Max(yb, s.y); }
        panelRect = Rect.MinMaxRect(xa, ya, xb, yb);
        panelVar = panelRect.width > 10 && panelRect.height > 10;
    }

    static float ElGorunur(string y)
    {
        var noktalar = S.GetComponentsInChildren<Transform>().Where(x => x.name == "hand_" + y || (x.name.EndsWith("_" + y) && Parmaklar.Any(p => x.name.StartsWith(p)))).ToList();
        if (noktalar.Count == 0) return 0f;
        int gor = 0;
        foreach (var n in noktalar)
        {
            Vector3 v = cam.WorldToViewportPoint(n.position);
            if (v.z < cam.nearClipPlane || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
            if (panelVar && panelRect.Contains(new Vector2(v.x * 1920f, v.y * 1080f))) continue;
            gor++;
        }
        return gor / (float)noktalar.Count;
    }

    static Rect sonEkran;
    static float Kadraj()
    {
        int icA = 0, top = 0;
        float xa = float.MaxValue, xb = float.MinValue, ya = float.MaxValue, yb = float.MinValue;
        var w = new Vector3[8];
        foreach (var rd in Dugum.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && r is MeshRenderer && !r.name.ToLowerInvariant().Contains("kovan") && !r.name.ToLowerInvariant().Contains("muzzle") && !r.name.ToLowerInvariant().Contains("ates")))
        {
            var mf = rd.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds lb = mf.sharedMesh.bounds;
            Vector3 mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), mx = -mn;
            for (int c = 0; c < 8; c++)
            {
                w[c] = rd.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                mn = Vector3.Min(mn, w[c]); mx = Vector3.Max(mx, w[c]);
            }
            for (int c = 0; c < 8; c++)
            {
                Vector3 vo = cam.WorldToViewportPoint(w[c]);
                Vector3 va = cam.WorldToViewportPoint(new Vector3((c & 1) == 0 ? mn.x : mx.x, (c & 2) == 0 ? mn.y : mx.y, (c & 4) == 0 ? mn.z : mx.z));
                top++;
                if (va.z > 0f && va.x >= 0f && va.x <= 1f && va.y >= 0f && va.y <= 1f) icA++;
                if (vo.z > 0f) { xa = Mathf.Min(xa, vo.x); xb = Mathf.Max(xb, vo.x); ya = Mathf.Min(ya, vo.y); yb = Mathf.Max(yb, vo.y); }
            }
        }
        sonEkran = xa < xb ? Rect.MinMaxRect(Mathf.Clamp01(xa) * 1920f, Mathf.Clamp01(ya) * 1080f, Mathf.Clamp01(xb) * 1920f, Mathf.Clamp01(yb) * 1080f) : new Rect();
        return top > 0 ? icA / (float)top : 1f;
    }

    static float EksenHata()
    {
        if (govdeT == null) return 0f;
        Quaternion fark = Quaternion.Inverse(govdeTabanDonus) * govdeT.localRotation;
        fark.ToAngleAxis(out float a, out Vector3 eks);
        if (a > 180f) { a = 360f - a; eks = -eks; }
        float isaretli = Vector3.Dot(eks, modelEksen) >= 0f ? a : -a;
        return Quaternion.Angle(govdeT.localRotation, govdeTabanDonus * Quaternion.AngleAxis(isaretli, modelEksen));
    }

    // ---------------------------------------------------------------- olcum satiri
    class Satir
    {
        public string seri, isaret = ""; public int i; public float incT, w, sic, elSic, bas = 99f, isr = 99f, orta = 99f, avuc = 99f, elAg = 4.5f, onkolAg = 4.5f, parmakAg = 4.5f, digerAg = 4.5f;
        public float durbun, govde, tepe = -1f, donus, korkuluk = -1f, sagGor = -1f, eksen, kadraj = -1f, cevirme, itis, isaretAg = 1f, tetikOrta = -1f, onkolOrtu, durbunOrtu, durbunOnde, avucAlti, avucSol, dirsekY; public int solPiksel, onkolGor, ustKol; public bool panel;
        public string sicAd = "-", digerAd = "-"; public Aci a; public Vector3 elKam, silahKam; public float sicEski;
        // 11.12: bolge basina deri - silah agi (cm) + parca; el - onkol acisi (derece)
        public float[] bolgeD; public string[] bolgeParca; public float elOnkol;
    }
    static readonly List<Satir> seri = new List<Satir>();
    static string seriAd;
    static bool karede;

    static Satir Olc(bool tam = true)
    {
        var si = SilahInceleme.Instance;
        var r = new Satir { seri = seriAd, i = seri.Count, incT = SilahInceleme.Suruyor ? si.Zaman : -1f, w = si.DugmeAgirligi, cevirme = si.CevirmeAcisi };
        r.a = Acilar(taraf);
        r.elOnkol = Vector3.Angle(K("middle_01_" + taraf).position - K("hand_" + taraf).position, K("hand_" + taraf).position - K("lowerarm_" + taraf).position);
        r.sic = Sicrama(out r.sicAd); r.sicEski = sicramaEski;
        r.elKam = cam.transform.InverseTransformPoint(K("hand_" + taraf).position);
        r.silahKam = Dugum != null ? cam.transform.InverseTransformPoint(Dugum.position) : Vector3.zero;
        if (seri.Count > 0) r.elSic = (r.elKam - seri[seri.Count - 1].elKam).magnitude * 100f;
        if (tam)
        {
            DeriPisir();
            AgDunya();
            KolAgUzakligi(out r.elAg, out r.onkolAg, out r.parmakAg, out r.digerAg);
            r.bolgeD = (float[])bolgeDSon.Clone(); r.bolgeParca = (string[])bolgeParcaSon.Clone();
            Izdusum(out r.durbun, out r.govde, out r.tepe, out r.solPiksel);
            r.onkolOrtu = onkolOrtuSon; r.durbunOrtu = durbunOrtuSon; r.durbunOnde = durbunOndeSon; r.onkolGor = onkolGorSon;
        }
        if (S is Sniper && taretVar)
        {
            r.bas = TaretUzak(K("thumb_03_l_end").position);
            r.isr = TaretUzak(K("index_03_l_end").position);
            r.orta = TaretUzak(K("middle_03_l_end").position);
            r.avuc = TaretUzak(AvucMerkezi("l"));
            r.donus = TaretAzimut(AvucMerkezi("l"));
            // ekranda: avucun durbun ekseni cizgisinin altinda kalma payi ve taretin solunda kalma payi (ekran payi; + = alt / sol)
            Vector3 pv = cam.WorldToViewportPoint(AvucMerkezi("l")), tv = cam.WorldToViewportPoint(TaretTepeDunya);
            r.avucSol = tv.x - pv.x;
            if (durbunMf != null)
            {
                var b = durbunMf.sharedMesh.bounds; Vector3 e = b.extents;
                Vector3 ex = e.x >= e.y && e.x >= e.z ? new Vector3(e.x, 0, 0) : e.y >= e.z ? new Vector3(0, e.y, 0) : new Vector3(0, 0, e.z);
                Vector3 a1 = cam.WorldToViewportPoint(durbunMf.transform.TransformPoint(b.center - ex)), a2 = cam.WorldToViewportPoint(durbunMf.transform.TransformPoint(b.center + ex));
                // dikey: avucun x'inde durbun cizgisinin y'si eksi avucun y'si (cizgi ucunun disinda en yakin uc)
                float u = Mathf.Abs(a2.x - a1.x) > 1e-4f ? Mathf.Clamp01((pv.x - a1.x) / (a2.x - a1.x)) : 0f;
                r.avucAlti = Mathf.Lerp(a1.y, a2.y, u) - pv.y;
            }
            var dv = cam.WorldToViewportPoint(K("lowerarm_l").position);
            r.dirsekY = dv.z > 0f ? dv.y : -1f;
            // ust kol (omuz ucu dahil) gorus konisinde mi (InceleTest25 ile ayni: 11 nokta, 3 cm pay)
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect;
            r.ustKol = 0;
            for (int i = 0; i <= 10; i++)
            {
                Vector3 c = cam.transform.InverseTransformPoint(Vector3.Lerp(K("upperarm_l").position, K("lowerarm_l").position, i / 10f));
                if (c.z >= 0.02f && Mathf.Abs(c.x) < c.z * tanH + 0.03f && Mathf.Abs(c.y) < c.z * tanV + 0.03f) r.ustKol++;
            }
        }
        if (S is Magnum)
        {
            r.isaretAg = isaretAgSon;
            r.digerAd = digerAdSon;
            r.tetikOrta = TetikOrtaUzak();
            r.korkuluk = IsaretKorkuluk();
            r.sagGor = ElGorunur("r");
            r.eksen = EksenHata();
            r.kadraj = Kadraj();
            r.panel = panelVar && sonEkran.Overlaps(panelRect);
            var p = typeof(SilahInceleme).GetProperty("MagnumBilek", O);
            r.itis = p != null ? (float)p.GetValue(si) : 0f;
        }
        if (karede) Cek($"{seriAd}_{r.i:000}");
        seri.Add(r);
        return r;
    }

    static void SeriYaz()
    {
        foreach (var r in seri)
        {
            csv.AppendLine(string.Join(",", r.seri, r.i.ToString(IC), F(r.incT, "F3"), r.isaret, F(r.w), F(r.a.dirsek, "F1"), F(r.a.buk, "F1"), F(r.a.sap, "F1"), F(r.a.burgu, "F1"),
                F(r.a.pMin, "F1"), F(r.a.pMax, "F1"), F(r.sic, "F1"), r.sicAd, F(r.elSic), F(r.bas), F(r.isr), F(r.orta), F(r.avuc), F(r.elAg), F(r.onkolAg), F(r.parmakAg), F(r.digerAg),
                F(r.durbun, "F3"), F(r.govde, "F3"), F(r.tepe), F(r.donus), F(r.korkuluk), F(r.sagGor), r.solPiksel.ToString(IC), F(r.eksen), F(r.kadraj), r.panel ? "1" : "0", F(r.cevirme, "F1"), F(r.itis), r.digerAd, F(r.isaretAg),
                F(r.bolgeD != null ? r.bolgeD[0] : -9f), F(r.bolgeD != null ? r.bolgeD[1] : -9f), F(r.elOnkol, "F1")));
        }
    }

    // ---------------------------------------------------------------- akis
    static IEnumerable Sec(int w, int bekleKare = 40)
    {
        gm.SilahiAnindaDegistir(w);
        yield return bekleKare;
    }
    static void Doldur() { var s = S; typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, s.sarjorMermi); s.atesEdebilirMi = true; }
    static (float yaw, float pitch) Nisan() => (fpc.transform.eulerAngles.y, (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc));

    static IEnumerator Akis()
    {
        Kontrol(SilahInceleme.Instance != null, "SilahInceleme var");
        PanelBul();
        if (Environment.GetCommandLineArgs().Contains("-kmOnay")) { var eo = OnayAkis(); while (eo.MoveNext()) yield return eo.Current; yield break; }
        // 08.12 gece: once magnum (kisa), sonra sniper (arama uzun surebilir)
        if (!tani && !Environment.GetCommandLineArgs().Contains("-kmSadeceSniper")) { var e = MagnumAkis(); while (e.MoveNext()) yield return e.Current; }
        if (!Environment.GetCommandLineArgs().Contains("-kmSadeceMagnum")) { var e1 = SniperAkis(); while (e1.MoveNext()) yield return e1.Current; }
    }

    // ---------------------------------------------------------------- onay kareleri (-kmOnay): jenerator destek bolgesinin disinda (destek
    // cipi eldiveni yamali gosteriyor); bir sniper karesi bolgenin icinde (bilgi)
    static IEnumerator InceleBekle(float zt)
    {
        int guv = 0;
        while (SilahInceleme.Suruyor && SilahInceleme.Instance.Zaman < zt && guv++ < 300) yield return 1;
    }

    static IEnumerator OnayAkis()
    {
        var si = SilahInceleme.Instance;
        foreach (var x in Sec(3)) yield return x;
        foreach (var an in S.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        TaretBul();
        Kontrol(si.Baslat(), "onay: sniper (destek bolgesinde) basladi");
        var e = InceleBekle(2.97f); while (e.MoveNext()) yield return e.Current;
        Cek("sniper_destek_ici");
        L($"BILGI destek bolgesinde: etkin {JeneratorDestegi.Etkin}, sarj {F(JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.Sarj : -1f)}");
        int guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) yield return 1;
        // oyuncuyu jeneratorlerden uzaga tasi (yaricap 6 m; 9 m'den uzak ilk bos nokta)
        var cc = fpc.GetComponent<CharacterController>();
        Vector3 p0 = fpc.transform.position, enIyi = p0; float enIyiD = -1f;
        foreach (float aci in new[] { 180f, 0f, 90f, -90f, 135f, -135f, 45f, -45f })
            foreach (float m in new[] { 8f, 11f, 14f, 18f })
            {
                Vector3 p = p0 + Quaternion.Euler(0f, aci, 0f) * fpc.transform.forward * m;
                float d = float.MaxValue;
                foreach (var sn in SavunmaNoktasi.Hepsi) { if (sn == null) continue; Vector3 yy = sn.YuzeyNoktasi(p + Vector3.up * 0.9f); d = Mathf.Min(d, new Vector2(yy.x - p.x, yy.z - p.z).magnitude); }
                if (d > 9f && enIyiD < 0f && !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) { enIyi = p; enIyiD = d; }
            }
        if (cc != null) cc.enabled = false;
        fpc.transform.position = enIyi;
        if (cc != null) cc.enabled = true;
        guv = 0;
        while (JeneratorDestegi.Instance != null && (JeneratorDestegi.Instance.Sarj > 0f || JeneratorDestegi.Etkin) && guv++ < 600) yield return 1;
        yield return 30;
        // karanlik sokakta eldiven secilsin: el feneri acik (oyunun kendi feneri, pil dolu)
        var fe = Object.FindObjectOfType<ElFeneri>();
        if (fe != null) { fe.TestPil(1f); fe.TestAc(true); }
        yield return 10;
        L($"BILGI onay yeri {V(enIyi)} (jeneratore {F(enIyiD)} m), destek etkin {JeneratorDestegi.Etkin}, sarj {F(JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.Sarj : -1f)}");
        Kontrol(si.Baslat(), "onay: sniper (destek disinda) basladi");
        e = InceleBekle(2.80f); while (e.MoveNext()) yield return e.Current;
        Cek("sniper_tam_1");
        e = InceleBekle(3.03f); while (e.MoveNext()) yield return e.Current;
        Cek("sniper_tam_2");
        // yan kamera: silahin solundan, biraz arkadan ve ustten (el kameranin onune gecmesin)
        if (taretVar) YanCek("sniper_yan_sol", TaretTepeDunya - TaretEksenDunya * 0.01f, (Kok.right + Kok.forward * 0.35f - Kok.up * 0.35f).normalized, 0.45f);
        guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) yield return 1;
        foreach (var x in Sec(2)) yield return x;
        MagnumTabanAl();
        Kontrol(si.Baslat(), "onay: magnum (destek disinda) basladi");
        e = InceleBekle(0.85f); while (e.MoveNext()) yield return e.Current;
        Cek("magnum_cevirme");
        e = InceleBekle(1.36f); while (e.MoveNext()) yield return e.Current;
        Cek("magnum_yakalama");
        guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) yield return 1;
        yield return 10;
    }

    static void TaniDok(string y)
    {
        var kok = Kok;
        L($"TANI {S.SilahAdı} kok {kok.name}, kok konum {V(cam.transform.InverseTransformPoint(kok.position))}");
        foreach (var ad in new[] { "upperarm_", "lowerarm_", "hand_" }.Select(x => x + y).Concat(new[] { "lowerarm_" + y + ".001" }).Concat(Parmaklar.SelectMany(p => new[] { p + "_01_" + y, p + "_02_" + y, p + "_03_" + y, p + "_03_" + y + "_end" })))
        {
            var t = K(ad);
            if (t == null) { L($"   {ad} YOK"); continue; }
            L($"   {ad,-18} kok {V(kok.InverseTransformPoint(t.position))} ebeveyn {t.parent.name} sag {V(kok.InverseTransformDirection(t.right), "F2")} yukari {V(kok.InverseTransformDirection(t.up), "F2")} ileri {V(kok.InverseTransformDirection(t.forward), "F2")} olcek {F(t.lossyScale.x, "F3")}");
        }
        Vector3 s = K("upperarm_" + y).position, el = K("lowerarm_" + y).position, w = K("hand_" + y).position;
        L($"   uzunluk ust kol {F((el - s).magnitude * 100f)} cm, on kol {F((w - el).magnitude * 100f)} cm, el - orta kok {F((K("middle_01_" + y).position - w).magnitude * 100f)} cm, isaret {F(((K("index_02_" + y).position - K("index_01_" + y).position).magnitude + (K("index_03_" + y).position - K("index_02_" + y).position).magnitude + (K("index_03_" + y + "_end").position - K("index_03_" + y).position).magnitude) * 100f)} cm, bas {F(((K("thumb_02_" + y).position - K("thumb_01_" + y).position).magnitude + (K("thumb_03_" + y).position - K("thumb_02_" + y).position).magnitude + (K("thumb_03_" + y + "_end").position - K("thumb_03_" + y).position).magnitude) * 100f)} cm");
        foreach (var mf in Dugum.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var b = mf.sharedMesh.bounds;
            Vector3 c = kok.InverseTransformPoint(mf.transform.TransformPoint(b.center));
            L($"   orgu {mf.name} ({mf.sharedMesh.name}) kok merkez {V(c)} yari boy {V(Vector3.Scale(b.extents, mf.transform.lossyScale))} sag {V(kok.InverseTransformDirection(mf.transform.right), "F2")} yukari {V(kok.InverseTransformDirection(mf.transform.up), "F2")}");
        }
    }

    static IEnumerator SniperAkis()
    {
        foreach (var x in Sec(3)) yield return x;
        var si = SilahInceleme.Instance;
        kemik.Clear();
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
        foreach (var an in S.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return 2;
        TaretBul();
        AciTabanAl("l");
        AgHazirla("l");
        KolKemikleriAl("l");
        TaniDok("l");
        if (ara)
        {
            var ea = Ara(); while (ea.MoveNext()) yield return ea.Current;
            yield break;
        }
        // bostada kareler + tam kare
        seriAd = "sniper_kemik"; seri.Clear(); karede = true;
        for (int j = 0; j < 3; j++) { Olc(); yield return 1; }
        var b0 = seri[0];
        var n0 = Nisan();
        sesler.Clear();
        Kontrol(si.Baslat(), $"sniper: inceleme basladi (sure {F(SilahInceleme.Sure(S))} sn)");
        int bas = seri.Count, guv = 0;
        bool tamCekildi = false, yanCekildi = false;
        while (SilahInceleme.Suruyor && guv++ < 200)
        {
            var r = Olc();
            if (!tamCekildi && r.w >= 0.99f && r.incT >= 2.78f) { tamCekildi = true; Cek("sniper_tam_1"); }
            if (!yanCekildi && r.w >= 0.99f && r.incT >= 2.95f)
            {
                yanCekildi = true; Cek("sniper_tam_2");
                if (taretVar) YanCek("sniper_yan_sol", TaretTepeDunya - TaretEksenDunya * 0.01f, Kok.right, 0.34f);
            }
            if (Mathf.Abs(r.incT - 2.133f) < 0.016f) TaniDok("l");
            yield return 1;
        }
        int son = seri.Count;
        for (int j = 0; j < 6; j++) { Olc(); yield return 1; }
        var bn = seri[seri.Count - 1];
        var n1 = Nisan();
        var inc = seri.Skip(bas).Take(son - bas).ToList();
        L($"BILGI sniper sesleri: {string.Join(", ", sesler.Select(s => s.ad + "@" + F(s.t, "F3") + "/k" + s.kare))}");
        if (!tani) SniperKapilari(b0, bn, inc, n0, n1);
        foreach (var r in seri) { var isr = new List<string>(); if (r.w >= 0.99f) isr.Add("TARET"); if (r.i == bas) isr.Add("BAS"); if (r.i == son) isr.Add("SON"); r.isaret = string.Join("|", isr); }
        SeriYaz();
        yield return 20;
        if (tani) yield break;
        // taretteyken iptal ve nisan: el 0.2 sn'de kundaga, sicramasiz
        foreach (var (ad, tur) in new[] { ("sniper_taret_iptal", 0), ("sniper_taret_nisan", 1) })
        {
            var e = Iptal(ad, tur, 2.95f); while (e.MoveNext()) yield return e.Current;
        }
    }

    // ---------------------------------------------------------------- arama (-kmAra): inceleme 2.9 sn'de sabit, kistirma yerlesimi ve tufegin
    // dugme pozu rastgele + yerel arama; her aday bir karede uygulanip butun olculerle puanlanir (0 = butun kapilar payli gecer)
    // 08.12 gece: dugme / arama uyelerine yansimayla erisilir (kalem geri alininca da derlensin)
    static void Statik(string ad, object v) { var f = typeof(SilahInceleme).GetField(ad, SO); if (f != null) f.SetValue(null, v); }
    static float Ozellik(string ad) { var pr = typeof(SilahInceleme).GetProperty(ad, O); return pr != null ? (float)pr.GetValue(SilahInceleme.Instance) : -1f; }
    static bool ara;
    static float bostaEl;
    static float Ceza(float x, float s) => x > 0f ? x / s : 0f;
    static float TaretAci() => Vector3.Angle(TaretEksenDunya, cam.transform.position - TaretTepeDunya);

    static float Puan(Satir r, out string ozet, bool yolda = false)
    {
        float k = 0f;
        // 08.12 gece 2. tur (Fable gorunumu): avuc durbun cizgisinin altinda ve taretin solunda, onkol sol alttan gorunur
        if (!yolda)
        {
            k += Ceza(r.bas - 0.9f, 0.1f) + Ceza(r.isr - 0.9f, 0.1f) + Ceza(-0.2f - r.bas, 0.1f) + Ceza(-0.2f - r.isr, 0.1f);
            k += Ceza(3.3f - r.avuc, 0.3f) + Ceza(0.72f - r.tepe, 0.5f);
            k += Ceza(0.035f - r.avucAlti, 0.01f) + Ceza(0.005f - r.avucSol, 0.01f) + Ceza(1500f - r.onkolGor, 500f) + Ceza(r.onkolGor - 6000f, 1000f);
            // onkol ekranin sol altindan: dirsek ekranin alt kenarinin altinda / yakininda
            k += Ceza(r.dirsekY - 0.12f, 0.04f);
        }
        // ust kol gorus disinda (InceleTest25: omuz ucu gorunmesin); yolda da
        k += r.ustKol * 1.5f;
        k += Ceza(r.durbunOnde - 0.12f, 0.01f) + Ceza(r.govde - 0.10f, 0.03f) + Ceza(r.onkolOrtu - 0.03f, 0.02f);
        // avuc: A1 G-S3 (bostakinden en cok 0.2 cm derin); onkol hedef > 0 (kabul 08-12 -0.77'den en cok 0.2 kotu)
        k += Ceza(0.05f - r.onkolAg, 0.3f) + Ceza(bostaEl - 0.15f - r.elAg, 0.1f) + Ceza(-0.3f - r.parmakAg, 0.3f);
        k += Ceza(Mathf.Abs(r.a.buk) - 42f, 3f) + Ceza(Mathf.Abs(r.a.sap) - 23f, 2f) + Ceza(Mathf.Abs(r.a.burgu) - 80f, 10f);
        k += Ceza(35f - r.a.dirsek, 5f) + Ceza(r.a.dirsek - 145f, 5f) + Ceza(2f - r.a.pMin, 2f) + Ceza(r.a.pMax - 97f, 2f);
        float ta = TaretAci();
        if (!yolda) k += Ceza(ta - 75f, 5f);
        float tercih = 0.01f * (Mathf.Abs(r.a.buk) + Mathf.Abs(r.a.sap)) + 1.5f * r.durbunOnde + 0.5f * r.govde + 0.005f * ta;
        ozet = $"bas {F(r.bas)} isr {F(r.isr)} avuc {F(r.avuc)} durbunOnde {F(r.durbunOnde, "F3")} (dikd {F(r.durbun, "F3")}) govde {F(r.govde, "F3")} onkolOnde {F(r.onkolOrtu, "F3")} onkolGor {r.onkolGor} avucAlti {F(r.avucAlti, "F3")} avucSol {F(r.avucSol, "F3")} dirsekY {F(r.dirsekY)} ustKol {r.ustKol} tepe {F(r.tepe)} onkolAg {F(r.onkolAg)} elAg {F(r.elAg)} parmakAg {F(r.parmakAg)} buk {F(r.a.buk, "F1")} sap {F(r.a.sap, "F1")} don {F(r.a.burgu, "F1")} dirsek {F(r.a.dirsek, "F0")} parmak {F(r.a.pMin, "F0")}..{F(r.a.pMax, "F0")} taretAci {F(ta, "F0")}";
        return k + tercih;
    }

    static IEnumerator Ara()
    {
        var si = SilahInceleme.Instance;
        seriAd = "ara"; seri.Clear(); karede = false;
        bostaEl = Olc().elAg; yield return 1;
        L($"BILGI arama: bostada avuc - ag {F(bostaEl)} cm");
        Kontrol(si.Baslat(), "arama: inceleme basladi");
        // ikinci tikin ortasi: burgu 10.5 derece (0-21 araliginin ortasi)
        Statik("TestSabitZaman", 89f / 30f);
        agAdim = 2;
        yield return 3;
        Kontrol(si.DugmeBulundu && si.DugmeAgirligi > 0.99f, $"arama: dugme bulundu {si.DugmeBulundu}, agirlik {F(si.DugmeAgirligi)}, yaricap {F(Ozellik("DugmeYaricap") * 100f)} cm, kapama {F(Ozellik("DugmeKapama"))}, bas - isaret ucu {F(Ozellik("DugmeUcAraligi") * 100f)} cm (hedef {F((Ozellik("DugmeYaricap") + 0.008f) * 200f)})");
        // azimut, avuc, yukseklik, egim, yon, yatma, kayma x / y / z, dirsek yonu (sol 0, yukari 90), yol yayi x / y
        // egim - = namlu kalkar (tepe kameraya doner), yatma + = ust / sol yuz kameraya
        float[] alt = { -130f, -130f, -0.003f, -25f, -16f, -4f, -0.06f, -0.01f, -0.03f, -120f, -0.10f, -0.04f };
        float[] ust = { -50f, 10f, 0.005f, 0f, -2f, 28f, 0f, 0.06f, 0.03f, -30f, -0.01f, 0.04f };
        var rnd = new System.Random(812);
        float[] enIyi = null; float enIyiPuan = float.MaxValue; string enIyiOzet = "";
        var adaylar = new List<(float pu, float[] p)>();
        int N = 1000, rast = 250;
        // k4'un en iyisinden de baslanir (ilk aday)
        var tohum = new[] { -101.2477f, -119.4476f, -0.0001f, -20.071f, -13.5096f, 16.1938f, -0.0359f, 0.003f, -0.0298f, -30f, -0.0855f, 0.0158f };
        float t0 = Time.realtimeSinceStartup;
        for (int i = 0; i < N && SilahInceleme.Suruyor; i++)
        {
            if (i % 100 == 0) L($"BILGI arama {i}/{N}, gecen {F(Time.realtimeSinceStartup - t0, "F0")} sn");
            var p = new float[12];
            for (int j = 0; j < 12; j++)
            {
                if (i == 0) p[j] = tohum[j];
                else if (i < rast || enIyi == null) p[j] = alt[j] + (float)rnd.NextDouble() * (ust[j] - alt[j]);
                else
                {
                    float olcek = (ust[j] - alt[j]) * 0.18f * Mathf.Pow(0.996f, i - rast);
                    float g = (float)(rnd.NextDouble() + rnd.NextDouble() + rnd.NextDouble() - 1.5) * olcek;
                    p[j] = Mathf.Clamp(enIyi[j] + g, alt[j], ust[j]);
                }
            }
            Statik("TestDugme", p);
            yield return 2;
            var r = Olc();
            float pu = Puan(r, out string oz);
            adaylar.Add((pu, p));
            if (pu < enIyiPuan) { enIyiPuan = pu; enIyi = p; enIyiOzet = oz; L($"BILGI arama {i}: puan {F(pu, "F3")} p [{string.Join(", ", p.Select(x => F(x, "F4")))}] {oz}"); }
        }
        // en iyi 8 farkli aday bes anda (gidis ortasi, tik basi / ortasi / sonu, donus ortasi) yeniden puanlanir
        var secilen = new List<float[]>();
        foreach (var (pu, p) in adaylar.OrderBy(x => x.pu))
        {
            if (secilen.All(q => Enumerable.Range(0, 12).Sum(j => Mathf.Abs(q[j] - p[j]) / (ust[j] - alt[j])) > 0.12f)) secilen.Add(p);
            if (secilen.Count >= 8) break;
        }
        float enIyiToplam = float.MaxValue;
        foreach (var p in secilen)
        {
            float top = 0f; var oz = new StringBuilder();
            foreach (float tz in new[] { 2.35f, 2.60f, 89f / 30f, 3.10f, 3.33f })
            {
                Statik("TestDugme", p);
                Statik("TestSabitZaman", tz);
                yield return 2;
                var rr = Olc();
                bool yolda = tz < 2.55f || tz > 3.12f;
                float pp = Puan(rr, out string o2, yolda);
                top += pp;
                oz.Append($" | t {F(tz)} w {F(rr.w)} puan {F(pp, "F2")}: {o2}");
            }
            L($"BILGI aday [{string.Join(", ", p.Select(x => F(x, "F4")))}] toplam {F(top, "F2")}{oz}");
            if (top < enIyiToplam) { enIyiToplam = top; enIyi = p; }
        }
        Statik("TestDugme", enIyi);
        Statik("TestSabitZaman", 89f / 30f);
        yield return 2;
        var rs = Olc();
        enIyiPuan = Puan(rs, out enIyiOzet);
        L($"SONUC arama en iyi (bes an toplami {F(enIyiToplam, "F2")}) puan {F(enIyiPuan, "F3")} p [{string.Join(", ", enIyi.Select(x => F(x, "F4")))}] {enIyiOzet}");
        Cek("ara_tam");
        if (taretVar) YanCek("ara_yan_sol", TaretTepeDunya - TaretEksenDunya * 0.01f, Kok.right, 0.34f);
        YanCek("ara_ust", TaretTepeDunya, (TaretTepeDunya - cam.transform.position).normalized, 0.3f);
        // ikinci ve ucuncu en iyi bolge icin: avuc acisi +-60 komsulari
        foreach (float d in new[] { -45f, 45f })
        {
            var p = (float[])enIyi.Clone(); p[1] += d;
            Statik("TestDugme", p);
            yield return 2;
            var r = Olc();
            L($"BILGI komsu avuc {F(p[1], "F0")}: puan {F(Puan(r, out string oz), "F3")} {oz}");
            Cek($"ara_tam_avuc{F(p[1], "F0")}");
        }
        Statik("TestDugme", (float[])null);
        Statik("TestSabitZaman", -1f);
        si.Iptal();
        yield return 20;
    }

    static void SniperKapilari(Satir b0, Satir bn, List<Satir> inc, (float, float) n0, (float, float) n1)
    {
        var tw = inc.Where(r => r.w >= 0.99f).ToList();
        Kontrol(tw.Count >= 10, $"K-S0 taret penceresi {tw.Count} kare (agirlik 1; {(tw.Count > 0 ? F(tw.First().incT, "F3") + "-" + F(tw.Last().incT, "F3") : "-")} sn), sure {F(SilahInceleme.Sure(S))} sn");
        if (tw.Count == 0) return;
        int ucOk = tw.Count(r => r.bas <= 1f && r.isr <= 1f);
        Kontrol(ucOk >= 0.9f * tw.Count, $"K-S1 bas parmak + isaret ucu taret yuzeyine <= 1 cm: {ucOk}/{tw.Count} kare (%{F(100f * ucOk / tw.Count, "F0")}; kapi >= %90); bas en cok {F(tw.Max(r => r.bas))} / en az {F(tw.Min(r => r.bas))} cm, isaret en cok {F(tw.Max(r => r.isr))} / en az {F(tw.Min(r => r.isr))} cm, orta en cok {F(tw.Max(r => r.orta))} cm (bilgi)");
        Kontrol(tw.Min(r => r.avuc) >= 3f, $"K-S2 avuc merkezi tarete en az {F(tw.Min(r => r.avuc))} cm (kapi >= 3)");
        // 08.12 gece 2. tur (Fable): derinlikli; yalniz durbunun ONUNDE kalan el + onkol sayilir (eski dikdortgen payi bilgi)
        var od = inc.OrderByDescending(r => r.durbunOnde).First();
        Kontrol(od.durbunOnde <= 0.15f, $"K-S3 el + onkol durbunun onunde, dikdortgenin en cok %{F(od.durbunOnde * 100f, "F1")}'i (t {F(od.incT, "F2")}; kapi <= %15; bostada %{F(b0.durbunOnde * 100f, "F1")}); derinliksiz dikdortgen payi en cok %{F(inc.Max(r => r.durbun) * 100f, "F1")} (bilgi)");
        int tepe = tw.Count(r => r.tepe >= 5f / 7f - 1e-4f);
        Kontrol(tepe >= 0.7f * tw.Count, $"K-S4 taret tepesi gorunur {tepe}/{tw.Count} kare (%{F(100f * tepe / tw.Count, "F0")}; kapi >= %70; en dusuk pay {F(tw.Min(r => r.tepe))})");
        var og = inc.OrderByDescending(r => r.govde).First();
        Kontrol(og.govde <= 0.10f, $"K-S5 onkol izdusumu govde / kundak dikdortgeninin en cok %{F(og.govde * 100f, "F1")}'i (t {F(og.incT, "F2")}; kapi <= %10; bostada %{F(b0.govde * 100f, "F1")})");
        float avucDerin = b0.elAg - inc.Min(r => r.elAg);
        var oa = inc.OrderBy(r => r.onkolAg).First();
        // 08.12 gece 2. tur (Fable): K-S6 08-12'ye goreli, en cok 0.2 cm kotu (onkol -0.77, avuc derinligi 0.29); mutlak degerler hedef
        Kontrol(oa.onkolAg >= -0.97f && avucDerin <= 0.49f, $"K-S6 onkol - silah agi en kisa {F(oa.onkolAg)} cm (t {F(oa.incT, "F2")}; kapi >= -0.97 = 08-12 -0.77 - 0.2; hedef > 0); avuc bostakinden en cok {F(avucDerin)} cm derin (kapi <= 0.49 = 08-12 0.29 + 0.2; hedef <= 0.2; bostada {F(b0.elAg)}); taretteyken avuc - ag en kisa {F(tw.Min(r => r.elAg))} cm; parmak - ag en kisa {F(tw.Min(r => r.parmakAg))} cm (taret, bilgi)");
        // eklem kapilari dugme bolumunde (2.15 anahtarindan sonra: tufek dugme pozuna doner, el gider / gelir); A1'in surgu / profil bolumu bilgi
        var dug = inc.Where(r => r.incT >= 2.15f).ToList();
        var onceki = inc.Where(r => r.incT < 2.15f).ToList();
        if (onceki.Count > 0) L($"BILGI K-S7 A1 bolumu (0-2.15): bilek bukulme en cok {F(onceki.Max(r => Mathf.Abs(r.a.buk)), "F1")}, sapma en cok {F(onceki.Max(r => Mathf.Abs(r.a.sap)), "F1")} (t {F(onceki.OrderByDescending(r => Mathf.Abs(r.a.sap)).First().incT, "F2")}), onkol donmesi {F(onceki.Max(r => Mathf.Abs(r.a.burgu)), "F1")}, dirsek {F(onceki.Min(r => r.a.dirsek), "F0")}-{F(onceki.Max(r => r.a.dirsek), "F0")}");
        AciKapilari("K-S7 sniper sol (dugme bolumu 2.15-3.55)", dug, b0, 45f, 25f, true);
        var ss = inc.Skip(1).OrderByDescending(r => r.sic).First();
        Kontrol(ss.sic <= 12f, $"K-S8 karede en buyuk eklem sicramasi {F(ss.sic, "F1")} derece ({ss.sicAd}, t {F(ss.incT, "F2")}; kapi <= 12); eski olcu (yerel donus, 08-12 ile ayni) {F(inc.Skip(1).Max(r => r.sicEski), "F1")}");
        // ele gidis / donus
        int g0 = inc.FindIndex(r => r.w > 0.005f), g1 = inc.FindIndex(r => r.w >= 0.99f), d0 = inc.FindLastIndex(r => r.w >= 0.99f), d1 = inc.FindLastIndex(r => r.w > 0.005f);
        float gidis = g0 >= 0 && g1 >= 0 ? inc[g1].incT - inc[Math.Max(0, g0 - 1)].incT : 0f, donus = d0 >= 0 && d1 >= 0 ? inc[Math.Min(inc.Count - 1, d1 + 1)].incT - inc[d0].incT : 0f;
        var es = inc.Skip(1).OrderByDescending(r => r.elSic).First();
        Kontrol(gidis >= 0.3f - 1e-3f && donus >= 0.3f - 1e-3f && es.elSic <= 6f, $"K-S9 ele gidis {F(gidis, "F3")} sn, donus {F(donus, "F3")} sn (kapi >= 0.3); sol el karede en cok {F(es.elSic)} cm (t {F(es.incT, "F2")}; kapi <= 6)");
        // tiklar: avuc merkezinin taret ekseni cevresindeki donusu
        // tiklar yalniz el tam taretteyken (agirlik 1; gidisin son kuyrugu sayilmaz)
        var ac = inc.Where(r => r.w >= 0.9995f).ToList();
        var adimlar = new List<(int bas, int son, float aci)>();
        for (int i = 1; i < ac.Count; i++)
        {
            float d = Mathf.Abs(Mathf.DeltaAngle(ac[i - 1].donus, ac[i].donus));
            if (d < 0.1f) continue;
            if (adimlar.Count > 0 && adimlar[adimlar.Count - 1].son == i - 1) { var a = adimlar[adimlar.Count - 1]; adimlar[adimlar.Count - 1] = (a.bas, i, a.aci + d); }
            else adimlar.Add((i - 1, i, d));
        }
        var tikSes = sesler.Where(s => s.ad == "magnum_horoz").ToList();
        string tikYazi = string.Join("; ", adimlar.Select(a => $"{F(ac[a.bas].incT, "F3")}-{F(ac[a.son].incT, "F3")} sn ({F(ac[a.son].incT - ac[a.bas].incT, "F3")} sn, {F(a.aci, "F1")} der)"));
        bool tikOk = adimlar.Count == 3 && adimlar.All(a => { float d = ac[a.son].incT - ac[a.bas].incT; return d >= 0.12f - 1e-3f && d <= 0.15f + 1e-3f && a.aci >= 6f && a.aci <= 8f; });
        var sesFark = new List<int>();
        if (adimlar.Count == 3 && tikSes.Count == 3)
            for (int i = 0; i < 3; i++) { int sonKare = seri.First(r => r == ac[adimlar[i].son]).i; int sk = seri.FindIndex(r => r.incT >= tikSes[i].t - 1e-4f); sesFark.Add(sk - sonKare); }
        tikOk &= sesFark.Count == 3 && sesFark.All(x => Math.Abs(x) <= 1);
        Kontrol(tikOk, $"K-S10 tiklar {adimlar.Count} (kapi 3; her biri 0.12-0.15 sn, 6-8 der): {tikYazi}; tik sesi {tikSes.Count} ({string.Join(" ", tikSes.Select(s => F(s.t, "F3")))}), adimin sonuna fark {string.Join(" ", sesFark)} kare (kapi +-1)");
        // A1 G-B5 tanimi: silah dugumunun kameraya gore yeri; sol el kemigi bilgi (bosta animasyonu birkac mm oynatir)
        float dp = (bn.silahKam - b0.silahKam).magnitude * 1000f, de = (bn.elKam - b0.elKam).magnitude * 1000f;
        Kontrol(dp <= 2f, $"K-S11 sniper bosta yerine donus {F(dp)} mm (silah dugumu; kapi <= 2); sol el kemigi {F(de)} mm (bilgi)");
        float dy = Mathf.Abs(Mathf.DeltaAngle(n0.Item1, n1.Item1)), dpi = Mathf.Abs(n1.Item2 - n0.Item2);
        Kontrol(dy < 0.001f && dpi < 0.001f, $"K-S12 sniper nisan kaymasi yaw {F(dy, "F4")} / egim {F(dpi, "F4")} derece (kapi 0)");
    }

    static void AciKapilari(string ad, List<Satir> inc, Satir b0, float bukS, float sapS, bool dirsekVar)
    {
        var mb = inc.OrderByDescending(r => Mathf.Abs(r.a.buk)).First();
        var ms = inc.OrderByDescending(r => Mathf.Abs(r.a.sap)).First();
        Kontrol(Mathf.Abs(mb.a.buk) <= bukS && Mathf.Abs(ms.a.sap) <= sapS, $"{ad} bilek bukulme en cok {F(mb.a.buk, "F1")} (t {F(mb.incT, "F2")}; kapi <= {F(bukS, "F0")}), sapma en cok {F(ms.a.sap, "F1")} (t {F(ms.incT, "F2")}; kapi <= {F(sapS, "F0")}); bostada {F(b0.a.buk, "F1")} / {F(b0.a.sap, "F1")}");
        if (dirsekVar)
        {
            var mo = inc.OrderByDescending(r => Mathf.Abs(r.a.burgu)).First();
            Kontrol(Mathf.Abs(mo.a.burgu) <= 80f, $"{ad} onkol donmesi (bostaya gore) en cok {F(mo.a.burgu, "F1")} derece (t {F(mo.incT, "F2")}; kapi <= 80)");
            float dmin = inc.Min(r => r.a.dirsek), dmax = inc.Max(r => r.a.dirsek);
            Kontrol(dmin >= 30f && dmax <= 150f, $"{ad} dirsek {F(dmin, "F0")}-{F(dmax, "F0")} derece (kapi 30-150; bostada {F(b0.a.dirsek, "F0")})");
        }
        var pmin = inc.OrderBy(r => r.a.pMin).First();
        var pmax = inc.OrderByDescending(r => r.a.pMax).First();
        Kontrol(pmin.a.pMin >= 0f && pmax.a.pMax <= 100f, $"{ad} parmak bogumlari {F(pmin.a.pMin, "F1")} ({pmin.a.pMinAd}, t {F(pmin.incT, "F2")}) .. {F(pmax.a.pMax, "F1")} ({pmax.a.pMaxAd}, t {F(pmax.incT, "F2")}) derece (kapi 0-100, geri bukulme yok; bostada {F(b0.a.pMin, "F1")} .. {F(b0.a.pMax, "F1")})");
    }

    // tur: 0 Iptal, 1 nisan
    static IEnumerator Iptal(string ad, int tur, float an)
    {
        var si = SilahInceleme.Instance;
        Doldur();
        yield return 2;
        seriAd = ad; seri.Clear(); karede = false;
        KolKemikleriAl(taraf);
        Olc(false); yield return 1;
        var b0 = seri[0];
        si.Baslat();
        int guv = 0;
        while (SilahInceleme.Suruyor && si.Zaman < an && guv++ < 200) { Olc(false); yield return 1; }
        int i0 = seri.Count;
        float w0 = si.DugmeAgirligi;
        if (tur == 0) si.Iptal(); else Sniper.TestNisan = true;
        int bitis = -1;
        for (int j = 1; j <= 12; j++)
        {
            yield return 1;
            Olc(false);
            if (bitis < 0 && !SilahInceleme.Suruyor) bitis = j;
        }
        Sniper.TestNisan = false;
        var son = seri.Skip(i0).ToList();
        var es = son.OrderByDescending(r => r.elSic).First();
        var ss = son.OrderByDescending(r => r.sic).First();
        Kontrol(w0 >= 0.99f && bitis >= 0 && bitis <= 7 && es.elSic <= 6f && ss.sic <= 12f, $"K-S13 {ad} (taret agirligi {F(w0)}): {bitis} karede bitti (kapi <= 0.2 sn: 6 kare + olcum karesi); sol el karede en cok {F(es.elSic)} cm (kapi <= 6), eklem en cok {F(ss.sic, "F1")} derece ({ss.sicAd}; kapi <= 12; eski olcu {F(son.Max(r => r.sicEski), "F1")})");
        guv = 0;
        while ((SilahTemel.SarjorDegisiyorMu || SilahInceleme.Suruyor) && guv++ < 300) yield return 1;
        yield return 30;
        Olc(false);
        float dp = (seri[seri.Count - 1].silahKam - b0.silahKam).magnitude * 1000f, de = (seri[seri.Count - 1].elKam - b0.elKam).magnitude * 1000f;
        Kontrol(dp <= 2f, $"K-S14 {ad}: bosta yerine donus {F(dp)} mm (silah dugumu; kapi <= 2); sol el kemigi {F(de)} mm (bilgi)");
        foreach (var r in seri) r.isaret = r.i == i0 ? "IPTAL" : "";
        SeriYaz();
        yield return 10;
    }

    // 11.12 (Fable 10-12c P1): cevirme 0..720 adim 10, dogal poz (TestSabitZaman: inceleme o anda durur, parmaklar acik, bilek itisi dahil):
    // bolge basina deri - silah agi en kisa (+-3 cm) ve en yakin parca; magnum_tablo.csv + TABLO satirlari
    static readonly StringBuilder tablo = new StringBuilder();
    static IEnumerator MagnumTablo()
    {
        var si = SilahInceleme.Instance;
        seriAd = "magnum_tablo"; seri.Clear(); karede = false;
        float cb = si.magnumCevirmeBasi, cs = si.magnumCevirmeSuresi, h = si.magnumSonHiz, S = Mathf.Abs(si.magnumYon * 360f * si.magnumTur);
        Kontrol(si.Baslat(), $"magnum tablo: inceleme basladi (cevirme {F(cb)}-{F(cb + cs)} sn, {F(S, "F0")} derece, son hiz payi {F(h)})");
        tablo.Clear(); tablo.AppendLine("aci,inc_t,cevirme," + string.Join(",", BolgeAd.Select(b => b + "_cm," + b + "_parca")));
        var enKotu = new float[7]; var enKotuAci = new float[7]; var enKotuParca = new string[7];
        for (int b = 0; b < 7; b++) { enKotu[b] = 99f; enKotuParca[b] = "-"; }
        var kotuAci = new List<string>();
        for (int aci = 0; aci <= 720 && SilahInceleme.Suruyor; aci += 10)
        {
            // S egrisinin tersi: aci(u) = S ((1 - h) u^2 (3 - 2u) + h u), u ikiye bolmeyle
            float lo = 0f, hi = 1f;
            for (int k = 0; k < 40; k++) { float m = (lo + hi) * 0.5f; float a = S * ((1f - h) * m * m * (3f - 2f * m) + h * m); if (a < aci) lo = m; else hi = m; }
            float u = aci >= S ? 1f : (lo + hi) * 0.5f;
            Statik("TestSabitZaman", cb + u * cs);
            yield return 2;
            var r = Olc();
            tablo.Append(aci.ToString(IC)).Append(',').Append(F(r.incT, "F3")).Append(',').Append(F(r.cevirme, "F0"));
            var par = new List<string>();
            for (int b = 0; b < 7; b++)
            {
                tablo.Append(',').Append(F(r.bolgeD[b])).Append(',').Append(r.bolgeParca[b]);
                par.Add($"{BolgeAd[b]} {F(r.bolgeD[b], "F1")} {r.bolgeParca[b]}");
                if (r.bolgeD[b] < enKotu[b]) { enKotu[b] = r.bolgeD[b]; enKotuAci[b] = aci; enKotuParca[b] = r.bolgeParca[b]; }
            }
            tablo.AppendLine();
            if (Enumerable.Range(0, 7).Any(b => b != 3 && r.bolgeD[b] < -0.2f)) kotuAci.Add(aci.ToString(IC));
            L($"TABLO {aci,3} (t {F(r.incT, "F2")}, cevirme {F(r.cevirme, "F0")}): {string.Join(" | ", par)}");
        }
        File.WriteAllText(Path.Combine(cikti, "magnum_tablo.csv"), tablo.ToString());
        L($"TABLO OZET en kotu (cm @ aci, parca): {string.Join("; ", Enumerable.Range(0, 7).Select(b => $"{BolgeAd[b]} {F(enKotu[b])} @ {F(enKotuAci[b], "F0")} {enKotuParca[b]}"))}; -0.2'nin altinda (isaret haric) {kotuAci.Count}/73 aci: {string.Join(" ", kotuAci)}");
        Statik("TestSabitZaman", -1f);
        si.Iptal();
        int guv = 0; while (SilahInceleme.Suruyor && guv++ < 100) yield return 1;
        yield return 15;
    }

    // 11.12 (Fable): olcu kor degil kontrolu (-kmKontrol): kabza orgusunun koseleri kendi normali boyunca 1 cm iceri / disari tasinir
    // (beklenen -1.0 / +1.0), serce parmak kemigi kabzaya dogru 1 cm daha gomulur (serce - ag ~1 cm daha eksi okumali)
    static float SerceAg(Satir r) => r.bolgeD != null ? r.bolgeD[6] : 99f;
    // ilk deneme (kabza koselerini normal boyunca 1 cm iceri tasimak) gecersiz cikti: kabza orgusunun icinde cerceve govdesi var, 1 cm icerideki
    // nokta o yuzeyin disinda kaliyor (ort +0.07). Simdi: (a) kapali 10 cm kup ile islev kontrolu, (b) el avuc tarafina 1 cm adimlarla
    // cekilince avuc - ag okumasi adim basi ~1 cm artmali ve bostada eksi olmali (isaret degisimi)
    static IEnumerator PozitifKontrol()
    {
        seriAd = "kontrol"; seri.Clear(); karede = false;
        Olc(); yield return 1;
        var kupGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        kupGo.name = "kontrol_kup"; kupGo.transform.position = cam.transform.position + cam.transform.forward * 5f; kupGo.transform.localScale = Vector3.one * 0.10f;
        var kupMf = kupGo.GetComponent<MeshFilter>();
        silahAg.Add((kupMf, kupMf.sharedMesh.vertices, kupMf.sharedMesh.triangles, false, false));
        izgaralar.Clear(); AgDunya();
        Vector3 c = kupGo.transform.position;
        float[] bek = { -2f, -1f, -0.5f, 0.5f, 1f, 2f };
        var ok = new List<string>(); int tut = 0;
        foreach (float b in bek)
        {
            float d = AgUzaklik(c + new Vector3(0.05f + b * 0.01f, 0.01f, -0.005f)) * 100f;
            if (Mathf.Abs(d - b) <= 0.2f) tut++;
            ok.Add($"{F(b, "F1")}->{F(d)}");
        }
        silahAg.RemoveAt(silahAg.Count - 1); izgaralar.Clear(); AgDunya(); Object.DestroyImmediate(kupGo);
        Kontrol(tut == bek.Length, $"KONTROL kup (10 cm, kapali): +x yuzeyinden beklenen -> okunan cm: {string.Join(" ", ok)} ({tut}/{bek.Length} +-0.2 icinde)");
        Vector3 yan = govdeT != null ? govdeT.TransformDirection(modelEksen).normalized : cam.transform.right;
        Vector3 avucYon = Vector3.Dot(K("hand_r").position - KorkulukMerkezi(), yan) >= 0f ? yan : -yan;
        var el = K("hand_r"); Vector3 eski = el.position;
        var serceS = new List<float>(); var avucS = new List<float>(); var parcaS = new List<string>();
        for (int k = 0; k <= 3; k++)
        {
            el.position = eski + avucYon * (0.01f * k);
            var rr = Olc();
            serceS.Add(SerceAg(rr)); avucS.Add(rr.bolgeD != null ? rr.bolgeD[0] : 99f); parcaS.Add(rr.bolgeParca != null ? rr.bolgeParca[0] : "-");
        }
        el.position = eski;
        // avuc okumasi avucun butun koselerinin en kucugu: ilk adimda en yakin kose degisebilir (0.35 olctu), ondan sonra adim basi ~1.0;
        // kapi: her adim artar, bostada eksi / 2 cm'de arti (isaret degisir), 3 cm'lik toplam artis 2.0-3.5
        bool artan = true;
        for (int k = 1; k < 4; k++) if (avucS[k] - avucS[k - 1] < 0.2f) artan = false;
        float toplam = avucS[3] - avucS[0];
        Kontrol(artan && avucS[0] < 0f && avucS[2] > 0f && toplam >= 2.0f && toplam <= 3.5f, $"KONTROL el avuc tarafina 0/1/2/3 cm cekildi: avuc - ag {string.Join(" ", avucS.Select(x => F(x)))} cm (parca {string.Join("/", parcaS)}; kapi: her adim artar, bostada eksi, 2 cm'de arti, toplam artis 2.0-3.5 = {F(toplam)}); serce - ag {string.Join(" ", serceS.Select(x => F(x)))} (bilgi: serce kabzanin onunu sariyor, yana cekmek az degistirir)");
        // (c) Fable ek sarti: secilen cevirme pozunda (t 0.73, K-M11'in en kisa ani) el kaymasi 1 cm azaltilinca avuc okumasi dusmeli
        var si = SilahInceleme.Instance;
        Kontrol(si.Baslat(), "KONTROL secilen poz icin inceleme basladi");
        Statik("TestSabitZaman", 0.73f);
        yield return 3;
        var p0 = Olc(); float a0 = p0.bolgeD != null ? p0.bolgeD[0] : 99f;
        float kay0 = si.magnumElKayma;
        Statik("TestMagnumElKayma", Mathf.Max(0f, kay0 - 0.01f));
        yield return 3;
        var p1 = Olc(); float a1 = p1.bolgeD != null ? p1.bolgeD[0] : 99f;
        Statik("TestMagnumElKayma", -1f);
        Statik("TestSabitZaman", -1f);
        si.Iptal();
        int guv = 0; while (SilahInceleme.Suruyor && guv++ < 100) yield return 1;
        Kontrol(a1 < 0f || a1 - a0 <= -0.7f, $"KONTROL secilen pozda (t 0.73, el kaymasi {F(kay0 * 100f, "F1")} cm) el 1 cm silaha dogru cekildi: avuc - ag {F(a0)} -> {F(a1)} cm (fark {F(a1 - a0)}; parca {p1.bolgeParca?[0]}; kapi: eksiye duser ya da >= 0.7 azalir)");
        seri.Clear();
        yield return 15;
    }

    static IEnumerator MagnumAkis()
    {
        foreach (var x in Sec(2)) yield return x;
        var si = SilahInceleme.Instance;
        kemik.Clear();
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
        foreach (var an in S.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return 2;
        MagnumTabanAl();
        AciTabanAl("r");
        AgHazirla("r");
        // 11.12 (Fable 10-12c): magnumda deri - silah agi +-3 cm aralikla (1 cm'de doyan olcu yok); sniper +-1 (AgHazirla sifirlar)
        agMenzil = 3;
        L($"BILGI magnum deri - silah agi arama araligi +-{agMenzil} cm; el kaymasi {F(((float)typeof(SilahInceleme).GetField("TestMagnumElKayma", SO).GetValue(null) >= 0f ? (float)typeof(SilahInceleme).GetField("TestMagnumElKayma", SO).GetValue(null) : si.magnumElKayma) * 100f, "F1")} cm, onkol donusu {F((float)typeof(SilahInceleme).GetField("TestMagnumElDonus", SO).GetValue(null) > -900f ? (float)typeof(SilahInceleme).GetField("TestMagnumElDonus", SO).GetValue(null) : si.magnumElDonus, "F0")} derece");
        KolKemikleriAl("r");
        TaniDok("r");
        KorkulukDok();
        if (Environment.GetCommandLineArgs().Contains("-kmKontrol")) { var ekK = PozitifKontrol(); while (ekK.MoveNext()) yield return ekK.Current; }
        { var et = MagnumTablo(); while (et.MoveNext()) yield return et.Current; }
        seriAd = "magnum_kemik"; seri.Clear(); karede = true;
        for (int j = 0; j < 3; j++) { Olc(); yield return 1; }
        var b0 = seri[0];
        var n0 = Nisan();
        sesler.Clear();
        Kontrol(si.Baslat(), $"magnum: inceleme basladi (sure {F(SilahInceleme.Sure(S))} sn)");
        int bas = seri.Count, guv = 0;
        bool c1 = false, c2 = false, cBas = false, c360 = false, cYak = false;
        while (SilahInceleme.Suruyor && guv++ < 200)
        {
            var r = Olc();
            // 11.12 (Fable): uc an, oyuncu kamerasi + yandan: cevirme basi, 360, yakalama
            if (!cBas && r.incT >= 0.4f) { cBas = true; Cek("magnum_an_bas"); YanCek("magnum_an_bas_yan", KorkulukMerkezi(), cam.transform.right, 0.36f); }
            if (!c360 && Mathf.Abs(r.cevirme) >= 360f) { c360 = true; Cek("magnum_an_360"); YanCek("magnum_an_360_yan", KorkulukMerkezi(), cam.transform.right, 0.36f); }
            if (!cYak && r.incT >= 1.3f) { cYak = true; Cek("magnum_an_yak"); YanCek("magnum_an_yak_yan", KorkulukMerkezi(), cam.transform.right, 0.36f); }
            if (!c1 && r.incT >= 0.85f) { c1 = true; Cek("magnum_tam_1"); YanCek("magnum_yan_sol", KorkulukMerkezi(), cam.transform.right, 0.36f); }
            if (!c2 && r.incT >= 1.34f) { c2 = true; Cek("magnum_tam_2"); }
            yield return 1;
        }
        int son = seri.Count;
        for (int j = 0; j < 6; j++) { Olc(); yield return 1; }
        var inc = seri.Skip(bas).Take(son - bas).ToList();
        var n1 = Nisan();
        L($"BILGI magnum sesleri: {string.Join(", ", sesler.Select(s => s.ad + "@" + F(s.t, "F3")))}; bilek itisi (der): {string.Join(" ", inc.Where((r, k) => k % 2 == 0).Select(r => F(r.incT, "F2") + ":" + F(r.itis, "F1")))}");
        var spin = inc.Where(r => r.incT >= 0.4f && r.incT < 1.3f).ToList();
        var yak = inc.Where(r => r.incT >= 1.3f && r.incT <= 1.5f).ToList();
        var sy = spin.Concat(yak).ToList();
        int solMax = sy.Max(r => r.solPiksel);
        var solIlk = inc.FirstOrDefault(r => r.solPiksel == 0); var solSon = inc.LastOrDefault(r => r.solPiksel == 0);
        Kontrol(solMax == 0, $"K-M1 cevirme + yakalamada sol el gorunen piksel en cok {solMax} (480x270 izgara; kapi 0); butun incelemede en cok {inc.Max(r => r.solPiksel)}, bostada {b0.solPiksel}; sol el gorunmez {(solIlk != null ? F(solIlk.incT) : "-")}-{(solSon != null ? F(solSon.incT) : "-")} sn");
        // korkuluk merkezi = silahin dondugu nokta (korkulugun icinde); ek olarak isaret parmagi derisi silaha bostakinden derin girmez
        var kk = sy.OrderByDescending(r => r.korkuluk).First();
        float isDerin = b0.isaretAg - sy.Min(r => r.isaretAg);
        L($"BILGI K-M2 pencereleri: cevirmede (0.4-1.3) isaret - merkez en cok {F(spin.Max(r => r.korkuluk))} cm (t {F(spin.OrderByDescending(r => r.korkuluk).First().incT, "F2")}), yakalamada (1.3-1.5) {F(yak.Max(r => r.korkuluk))} cm; el kaymasi {F(((float)typeof(SilahInceleme).GetField("TestMagnumElKayma", SO).GetValue(null) >= 0f ? (float)typeof(SilahInceleme).GetField("TestMagnumElKayma", SO).GetValue(null) : si.magnumElKayma) * 100f, "F1")} cm, bas parmak disa {F((float)typeof(SilahInceleme).GetField("TestBasParmakDis", SO).GetValue(null) >= 0f ? (float)typeof(SilahInceleme).GetField("TestBasParmakDis", SO).GetValue(null) : si.basParmakDis, "F0")}, kivrim {F((float)typeof(SilahInceleme).GetField("TestParmakKivrim", SO).GetValue(null) >= 0f ? (float)typeof(SilahInceleme).GetField("TestParmakKivrim", SO).GetValue(null) : si.parmakKivrim, "F0")}");
        Kontrol(kk.korkuluk <= 1f && isDerin <= 0.2f, $"K-M2 isaret parmagi korkuluk (donme) merkezine en cok {F(kk.korkuluk)} cm (t {F(kk.incT, "F2")}; cevirme + yakalama; kapi <= 1); isaret derisi silaha bostakinden en cok {F(isDerin)} cm derin (kapi <= 0.2; bostada {F(b0.isaretAg)}, en kisa {F(sy.Min(r => r.isaretAg))}); tetik orgusu ortasina {F(sy.Min(r => r.tetikOrta))}..{F(sy.Max(r => r.tetikOrta))} cm (bostada {F(b0.tetikOrta)}; bilgi)");
        // donen silah: parmaklar acikken (0.4-1.2); kavrayista parmaklar kabzaya bostaki kadar gomulu (bilgi)
        var acikP = inc.Where(r => r.incT >= 0.4f && r.incT < 1.2f).ToList();
        var dg = acikP.OrderBy(r => r.digerAg).First();
        // 08.12 gece 2. tur (Fable): 08-12 degerinden (-1.00) en cok 0.2 cm kotu; > 0 hedef
        // 11.12 (Fable 10-12c): kapi >= -0.2 (+-3 cm aralik), hedef > 0
        var acikB = acikP.Where(r => r.bolgeD != null).ToList();
        Kontrol(dg.digerAg >= -0.2f, $"K-M3 oteki parmaklar - donen silah agi en kisa {F(dg.digerAg)} cm ({dg.digerAd}, t {F(dg.incT, "F2")}, cevirme {F(dg.cevirme, "F0")}; parmaklar acik 0.4-1.2; kapi >= -0.2 (11.12 Fable; 08-12 -1.00); hedef > 0); parmak basina en kisa: bas {F(acikB.Count > 0 ? acikB.Min(r => r.bolgeD[2]) : 99f)}, orta {F(acikB.Count > 0 ? acikB.Min(r => r.bolgeD[4]) : 99f)}, yuzuk {F(acikB.Count > 0 ? acikB.Min(r => r.bolgeD[5]) : 99f)}, serce {F(acikB.Count > 0 ? acikB.Min(r => r.bolgeD[6]) : 99f)}; yakalamada {F(yak.Min(r => r.digerAg))}, bostada {F(b0.digerAg)} (kabza kavrayisi, bilgi)");
        // 11.12 (Fable 10-12c) K-M11: avuc / bilek / onkol derisi (isaret parmagi haric) donen silaha, cevirme karelerinde, +-3 cm aralik; -0.2 cm'den derin girmez
        var spinB = spin.Where(r => r.bolgeD != null).ToList();
        var k11 = spinB.OrderBy(r => Mathf.Min(r.bolgeD[0], r.bolgeD[1])).First();
        int k11b = k11.bolgeD[0] <= k11.bolgeD[1] ? 0 : 1;
        Kontrol(k11.bolgeD[k11b] >= -0.2f, $"K-M11 avuc / onkol derisi - donen silah agi en kisa {F(k11.bolgeD[k11b])} cm ({BolgeAd[k11b]}, parca {k11.bolgeParca[k11b]}, t {F(k11.incT, "F2")}, cevirme {F(k11.cevirme, "F0")}; cevirme 0.4-1.3; +-3 cm aralik; kapi >= -0.2); avuc en kisa {F(spinB.Min(r => r.bolgeD[0]))}, onkol {F(spinB.Min(r => r.bolgeD[1]))}; yakalamada avuc {F(yak.Where(r => r.bolgeD != null).Min(r => r.bolgeD[0]))}, bostada avuc {F(b0.bolgeD[0])} / onkol {F(b0.bolgeD[1])} (kavrayis, bilgi)");
        // 11.12 (Fable 10-12c) K-M12: el silah duzleminden onkol donusuyle cikar, bilek sapmasiyla degil: onkol burulmasi bostaya gore <= 30, el - onkol acisi bostakinden <= 20
        var mo12 = inc.OrderByDescending(r => Mathf.Abs(r.a.burgu)).First();
        var eo12 = inc.OrderByDescending(r => Mathf.Abs(r.elOnkol - b0.elOnkol)).First();
        Kontrol(Mathf.Abs(mo12.a.burgu) <= 30f && Mathf.Abs(eo12.elOnkol - b0.elOnkol) <= 20f, $"K-M12 sag onkol burulmasi bostaya gore en cok {F(mo12.a.burgu, "F1")} derece (t {F(mo12.incT, "F2")}; kapi <= 30), el - onkol acisi bostakinden en cok {F(eo12.elOnkol - b0.elOnkol, "F1")} derece (t {F(eo12.incT, "F2")}; kapi <= 20; bostada {F(b0.elOnkol, "F1")})");
        // magnum kavrayisi bostada bilegi zaten -68 derece bukuk tutuyor (animasyon pozu): bilek kapisi bostaya gore fark, mutlak deger bilgi
        var fb = inc.OrderByDescending(r => Mathf.Abs(Mathf.DeltaAngle(b0.a.buk, r.a.buk))).First();
        var fs = inc.OrderByDescending(r => Mathf.Abs(Mathf.DeltaAngle(b0.a.sap, r.a.sap))).First();
        float fbv = Mathf.DeltaAngle(b0.a.buk, fb.a.buk), fsv = Mathf.DeltaAngle(b0.a.sap, fs.a.sap);
        Kontrol(Mathf.Abs(fbv) <= 40f && Mathf.Abs(fsv) <= 20f, $"K-M4a magnum sag bilek bukulme bostaya gore en cok {F(fbv, "F1")} (t {F(fb.incT, "F2")}; kapi <= 40), sapma {F(fsv, "F1")} (t {F(fs.incT, "F2")}; kapi <= 20); mutlak bukulme {F(inc.Min(r => r.a.buk), "F1")}..{F(inc.Max(r => r.a.buk), "F1")}, sapma {F(inc.Min(r => r.a.sap), "F1")}..{F(inc.Max(r => r.a.sap), "F1")} (bostada {F(b0.a.buk, "F1")} / {F(b0.a.sap, "F1")}; bilgi)");
        var pmn = inc.OrderBy(r => r.a.pMin).First(); var pmx = inc.OrderByDescending(r => r.a.pMax).First();
        Kontrol(pmn.a.pMin >= 0f && pmx.a.pMax <= 100f, $"K-M4b magnum sag parmak bogumlari {F(pmn.a.pMin, "F1")} ({pmn.a.pMinAd}, t {F(pmn.incT, "F2")}) .. {F(pmx.a.pMax, "F1")} ({pmx.a.pMaxAd}, t {F(pmx.incT, "F2")}) (kapi 0-100; bostada {F(b0.a.pMin, "F1")} .. {F(b0.a.pMax, "F1")}); bitiste {F(seri[seri.Count - 1].a.pMin, "F1")} .. {F(seri[seri.Count - 1].a.pMax, "F1")}");
        var ss = inc.Skip(1).OrderByDescending(r => r.sic).First();
        Kontrol(ss.sic <= 12f, $"K-M5 karede en buyuk eklem sicramasi {F(ss.sic, "F1")} derece ({ss.sicAd}, t {F(ss.incT, "F2")}; kapi <= 12); eski olcu {F(inc.Skip(1).Max(r => r.sicEski), "F1")}");
        var gg = sy.OrderBy(r => r.sagGor).First();
        Kontrol(gg.sagGor >= 0.6f, $"K-M6 cevirme + yakalamada sag el gorunur payi en az {F(gg.sagGor)} (t {F(gg.incT, "F2")}; kapi >= 0.6)");
        var ek = inc.OrderByDescending(r => r.eksen).First();
        Kontrol(ek.eksen < 2f && inc.Max(r => Mathf.Abs(r.cevirme)) > 700f, $"K-M7 eksen hatasi en cok {F(ek.eksen)} derece (t {F(ek.incT, "F2")}; kapi < 2); en buyuk cevirme {F(inc.Max(r => Mathf.Abs(r.cevirme)), "F0")}");
        Kontrol(spin.Min(r => r.kadraj) >= 0.70f && yak.Min(r => r.kadraj) >= 0.90f && yak.Count(r => r.panel) == 0, $"K-M8 kadraj cevirmede en az {F(spin.Min(r => r.kadraj))} (>= 0.70), yakalamada {F(yak.Min(r => r.kadraj))} (>= 0.90); yakalamada panelle kesisen {yak.Count(r => r.panel)} kare (0)");
        float dp = (seri[seri.Count - 1].silahKam - b0.silahKam).magnitude * 1000f, de = (seri[seri.Count - 1].elKam - b0.elKam).magnitude * 1000f;
        float dy = Mathf.Abs(Mathf.DeltaAngle(n0.yaw, n1.yaw)), dpi = Mathf.Abs(n1.pitch - n0.pitch);
        Kontrol(dp <= 2f && dy < 0.001f && dpi < 0.001f, $"K-M9 magnum bosta yerine {F(dp)} mm (silah dugumu; kapi <= 2; sag el kemigi {F(de)} mm, bilgi), nisan kaymasi {F(dy, "F4")} / {F(dpi, "F4")} (kapi 0)");
        Kontrol(Mathf.Abs(SilahInceleme.Sure(S) - 2.65f) < 0.01f && sesler.Count(s => s.ad == "magnum_cevir") == 1, $"K-M10 sure {F(SilahInceleme.Sure(S))} sn (2.65), cevirme sesi {sesler.Count(s => s.ad == "magnum_cevir")} kez @ {string.Join(" ", sesler.Where(s => s.ad == "magnum_cevir").Select(s => F(s.t, "F3")))}");
        foreach (var r in seri) { var isr = new List<string>(); if (r.incT >= 0.4f && r.incT < 1.3f) isr.Add("CEVIRME"); else if (r.incT >= 1.3f && r.incT <= 1.5f) isr.Add("YAKALAMA"); if (r.i == bas) isr.Add("BAS"); if (r.i == son) isr.Add("SON"); r.isaret = string.Join("|", isr); }
        SeriYaz();
        yield return 20;
    }
}
