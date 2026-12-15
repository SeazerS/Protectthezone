using System;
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

// GECICI (kopyada, sessiz): 11.12 gece balta incelemesi FIRLATMA koreografisi (BaltaKollari.Koreografi 2); 12.12 his turu (B_BALTA sentezi).
// Her karede (30 fps; -bcFps 60'ta kare basi esikler x0.5, kare sayilari x2; uzaysal esikler ayni):
//  eski kapilar: iki bilek <= 45, eklem sicramasi <= 12, 1. evrede sag ust kol asagidan <= 60, kavrayis evrelerinde deri bostakinden en cok
//   0.3 derin, sol el gardda, balta kameraya >= 8 cm, ucus ortasinda sag el derisi baltaya >= 8 cm + atis / yakalama kenari, kafa kadrajda
//   >= %90, takla (olculen - uygulanan <= 2, yakalama sonrasi sap yonu - |tepki| <= 2), bitiste Bosta <= 2 mm hiz azalarak
//  yeni kapilar: B1 agirlik cokusu, B2 akis (durak yok), B3 kimildayan bekleme, B4a-f avucta donus, B5 parmak freni, G-R1..4 birakis,
//   G-Y1..5 yakalama, A1..3 emilim, D-kenar (bilgi), B12a titremeler asagi, B12b bakis, B13 sesler (P1 + P4 ayri), B14 nefes istekleri
//  iptal turlari: 0.30 0.70 1.00 1.20 1.45 1.52 1.58 1.77 2.30 (bitti, Bosta <= 2 mm, sicrama <= 12, deri, balta elde; donus ileri; ucusta
//   iptalde yakalanir) + saldiri_ucus (1.70'te iptal + hafif savurus) + hizli_iptal (1.70'te kok devri, 3 kat saat)
//  -bcProbe 4: firlatma agiz burgusu taramasi; -bcProbe 5: G-F (analitik ucus), G-Y6 (temas surekliligi), B12c (bakis eli oynatmaz)
// -bcOut <klasor> [-bcSerit] (0.0-2.6 her 0.1 sn kare) [-bcIptalYok] [-bcProbe 4|5] [-bcFps 60] [-bcGece] (saat 23) [-bcFener]
public static class BaltaCevirTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static readonly List<(string tur, string ad, float t)> sesler = new List<(string, string, float)>();
    static readonly List<(string tur, string ad, float egim, float t)> titremeler = new List<(string, string, float, float)>();
    static readonly List<(string tur, SilahInceleme.NefesIstegi n, float t)> nefesler = new List<(string, SilahInceleme.NefesIstegi, float)>();
    // 12.12: kare hizi (-bcFps); kare basi esikler KS ile carpilir, 30 fps'deki kare sayilari KareSay ile cevrilir
    static int fps = 30;
    static float KS => 30f / fps;
    static int KareSay(int n30) => Mathf.Max(1, Mathf.RoundToInt(n30 * fps / 30f));
    static int Kare(float sn) => Mathf.RoundToInt(sn * fps);

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static bool Var(string ad) => Environment.GetCommandLineArgs().Contains(ad);
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));
    static string F(float v, string f = "F2") => v.ToString(f, IC);

    public static void Run()
    {
        cikti = Arg("-bcOut") ?? "E:/ptz_out/p11_12/balta_cevir";
        fps = int.TryParse(Arg("-bcFps"), NumberStyles.Integer, IC, out int f0) && f0 >= 10 ? f0 : 30;
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        csv.AppendLine("tur,t,evre,bilek_l,bilek_r,sicrama,sic_eklem,abd_r,gecme_l_cm,gecme_l_kemik,gecme_r_cm,gecme_r_kemik,sag_el_balta_cm,kamera_cm,kafa_kadraj,takla,el_acik,balta_kam_x,balta_kam_y,balta_kam_z,burulma_r,el_balta_kemik,el_balta_kose,sol_w,sap_cevirme,bas_el_cm,bas_el_kemik,sap_toplam,tepki,el_kam_x,el_kam_y,el_kam_z,kutle_kam_x,kutle_kam_y,kutle_kam_z,bakis,savuruyor");
        SilahInceleme.SesOlayi += (ad, zt) => sesler.Add((tur, ad, zt));
        SilahInceleme.TitretOlayi += (ad, egim, yatma, zt) => titremeler.Add((tur, ad, egim, zt));
        SilahInceleme.NefesIstekOlayi += (istek, zt) => nefesler.Add((tur, istek, zt));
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
            if (kare == 1) { Time.captureFramerate = fps; return; }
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
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        File.WriteAllText(Path.Combine(cikti, "sesler.csv"), "tur,ad,t\n" + string.Join("\n", sesler.Select(s => s.tur + "," + s.ad + "," + F(s.t, "F3"))));
        File.WriteAllText(Path.Combine(cikti, "titreme.csv"), "tur,ad,egim,t\n" + string.Join("\n", titremeler.Select(s => s.tur + "," + s.ad + "," + F(s.egim, "F3") + "," + F(s.t, "F3"))));
        File.WriteAllText(Path.Combine(cikti, "nefes.csv"), "tur,istek,t\n" + string.Join("\n", nefesler.Select(s => s.tur + "," + s.n + "," + F(s.t, "F3"))));
        SilahInceleme.TestSabitZaman = -1f; SilahInceleme.TestKokDevri = false; SilahInceleme.BaltaBakis = 0.45f;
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

    static void Yakin(string ad, Vector3 hedef, Vector3 bakisYonu, float uzak = 0.3f, float fov = 34f, Vector3? yukari = null, bool govdeGizle = false)
    {
        var go = new GameObject("TestKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.01f; c.fieldOfView = fov;
        go.transform.position = hedef - bakisYonu.normalized * uzak;
        go.transform.rotation = Quaternion.LookRotation(bakisYonu, yukari ?? cam.transform.up);
        // dis kameralar: oyuncunun 0.8 m icindeki govde orguleri (kapsul vb.; ana kamera gormez) gizlenir, adlari yazilir
        var gizli = new List<MeshRenderer>();
        if (govdeGizle)
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
                if (r.enabled && bk != null && !r.transform.IsChildOf(bk.balta) && Vector3.Distance(r.bounds.center, cam.transform.position) < 0.8f) { r.enabled = false; gizli.Add(r); }
        Cek(ad, c);
        foreach (var r in gizli) r.enabled = true;
        if (gizli.Count > 0) L($"BILGI {ad}: gizlenen govde orguleri: " + string.Join(", ", gizli.Select(r => r.name).Distinct().Take(8)));
        Object.DestroyImmediate(go);
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    // ---- balta orgusu balta uzayinda 1 cm izgara (isaretli uzaklik, +-2 cm; BaltaKistirTest ile ayni), kafa koseleri (y > 0.12)
    static Vector3[] tL; static Vector3[] tNl; static Dictionary<long, List<int>> izg;
    static Vector3[] baltaKose, kafaKose, basKose;
    const float GH = 0.01f;
    static long Anahtar(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000);

    static void BaltaHazirla()
    {
        var tl = new List<Vector3>(); var nl = new List<Vector3>(); var kl = new List<Vector3>();
        izg = new Dictionary<long, List<int>>();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var v = mf.sharedMesh.vertices; var tr = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
            foreach (var vv in v) kl.Add(bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(vv)));
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                Vector3 a = bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(v[tr[i]])), b = bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(v[tr[i + 1]])), c = bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(v[tr[i + 2]]));
                int id = tl.Count / 3;
                tl.Add(a); tl.Add(b); tl.Add(c);
                nl.Add(Vector3.Cross(b - a, c - a).normalized);
                Vector3 mn = Vector3.Min(a, Vector3.Min(b, c)), mx = Vector3.Max(a, Vector3.Max(b, c));
                for (int x = Mathf.FloorToInt(mn.x / GH); x <= Mathf.FloorToInt(mx.x / GH); x++)
                    for (int y = Mathf.FloorToInt(mn.y / GH); y <= Mathf.FloorToInt(mx.y / GH); y++)
                        for (int z = Mathf.FloorToInt(mn.z / GH); z <= Mathf.FloorToInt(mx.z / GH); z++)
                        {
                            long k = Anahtar(x, y, z);
                            if (!izg.TryGetValue(k, out var li)) izg[k] = li = new List<int>();
                            li.Add(id);
                        }
            }
        }
        tL = tl.ToArray(); tNl = nl.ToArray();
        // koseler seyreltilmis (kamera uzakligi, kadraj)
        baltaKose = kl.Where((p, i) => i % 7 == 0).ToArray();
        kafaKose = kl.Where((p, i) => i % 5 == 0 && p.y > 0.12f).ToArray();
        // bas (sapin disi: agiz, sirt ucu; sap yaricapi 1.9 cm): avucta sap cevirmede ele uzaklik
        basKose = kl.Where((p, i) => i % 4 == 0 && Mathf.Abs(p.z) > 0.03f).ToArray();
        L($"bas koseleri (|z| > 3 cm) {basKose.Length}, y {F(basKose.Length > 0 ? basKose.Min(p => p.y) : 0f, "F3")} .. {F(basKose.Length > 0 ? basKose.Max(p => p.y) : 0f, "F3")} m");
        Vector3 kMin = kl.Aggregate(Vector3.Min), kMax = kl.Aggregate(Vector3.Max);
        L($"balta {tNl.Length} ucgen, {baltaKose.Length} kose (olcum), kafa {kafaKose.Length} kose; olcek {bk.balta.lossyScale.ToString("F3")}; yerel sinirlar {kMin.ToString("F3")} .. {kMax.ToString("F3")} (y sap boyunca, kavrama 0)");
        // kontrol: sap yuzeyinin 1 cm icindeki / disindaki nokta
        int enIyi = -1; float enD = float.MaxValue;
        for (int i = 0; i < tNl.Length; i++) { Vector3 c = (tL[i * 3] + tL[i * 3 + 1] + tL[i * 3 + 2]) / 3f; float dd = (c - new Vector3(0f, 0.06f, 0f)).sqrMagnitude; if (dd < enD) { enD = dd; enIyi = i; } }
        if (enIyi >= 0)
        {
            Vector3 c = (tL[enIyi * 3] + tL[enIyi * 3 + 1] + tL[enIyi * 3 + 2]) / 3f, n = tNl[enIyi];
            float ic = IsaretliUzaklik(bk.balta.TransformPoint(c - n * 0.01f)), dis = IsaretliUzaklik(bk.balta.TransformPoint(c + n * 0.01f));
            Kontrol(ic < -0.007f && dis > 0.007f, $"kontrol: sap yuzeyinin 1 cm icindeki nokta {F(ic * 100f)} cm, disindaki {F(dis * 100f)} cm (beklenen -1.0 / +1.0)");
        }
    }

    static float IsaretliUzaklik(Vector3 dunya)
    {
        Vector3 p = bk.balta.InverseTransformPoint(dunya);
        int cx = Mathf.FloorToInt(p.x / GH), cy = Mathf.FloorToInt(p.y / GH), cz = Mathf.FloorToInt(p.z / GH);
        float en = 0.02f * 0.02f; int enId = -1; Vector3 enQ = p;
        for (int x = cx - 2; x <= cx + 2; x++) for (int y = cy - 2; y <= cy + 2; y++) for (int z = cz - 2; z <= cz + 2; z++)
        {
            if (!izg.TryGetValue(Anahtar(x, y, z), out var li)) continue;
            foreach (int id in li)
            {
                Vector3 q = NoktaUcgen(p, tL[id * 3], tL[id * 3 + 1], tL[id * 3 + 2]);
                float dd = (q - p).sqrMagnitude;
                if (dd < en) { en = dd; enId = id; enQ = q; }
            }
        }
        if (enId < 0) return 0.02f;
        // iceride sayilmasi icin normal boyunca girmis olmali (kemik testindeki kural)
        float d = Mathf.Sqrt(en);
        return d * (Vector3.Dot(p - enQ, tNl[enId]) < -0.5f * d - 1e-5f ? -1f : 1f);
    }

    static Vector3 NoktaUcgen(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float den = 1f / (va + vb + vc);
        return a + ab * (vb * den) + ac * (vc * den);
    }

    // ---- kol derisi: el + parmak koseleri (baskin kemik), yan ayrimli
    static SkinnedMeshRenderer deriSmr; static Vector3[] deriV; static BoneWeight[] deriBw; static Matrix4x4[] deriBp, kemikM;
    static int[] deriL, deriR; static string[] adL, adR;
    static void DeriHazirla()
    {
        deriSmr = SilahTemel.Eldeki.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        if (deriSmr == null) { L("UYARI: kol derisi yok"); return; }
        var bw = deriSmr.sharedMesh.boneWeights;
        var l = new List<int>(); var r = new List<int>(); var al = new List<string>(); var ar = new List<string>();
        string[] eller = { "hand_", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        for (int i = 0; i < bw.Length; i++)
        {
            var b = deriSmr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f || !eller.Any(e => b.name.StartsWith(e))) continue;
            if (b.name.EndsWith("_l") || b.name.EndsWith("_l_end")) { l.Add(i); al.Add(b.name); }
            else if (b.name.EndsWith("_r") || b.name.EndsWith("_r_end")) { r.Add(i); ar.Add(b.name); }
        }
        deriL = l.ToArray(); deriR = r.ToArray(); adL = al.ToArray(); adR = ar.ToArray();
        deriV = deriSmr.sharedMesh.vertices; deriBw = bw; deriBp = deriSmr.sharedMesh.bindposes; kemikM = new Matrix4x4[deriSmr.bones.Length];
        L($"el derisi: sol {deriL.Length}, sag {deriR.Length} kose");
    }
    static Vector3 Deri(int i)
    {
        var w = deriBw[i]; var v = deriV[i];
        Vector3 p = kemikM[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
        if (w.weight1 > 0f) p += kemikM[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
        if (w.weight2 > 0f) p += kemikM[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
        if (w.weight3 > 0f) p += kemikM[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
        return p;
    }
    static void DeriPisir()
    {
        var bones = deriSmr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
    }
    // el derisinin baltaya en kisa isaretli uzakligi (cm) ve kemigi
    static float ElGecme(int[] ix, string[] ad, out string kemik)
    {
        float en = 99f; kemik = "-";
        for (int k = 0; k < ix.Length; k += 2) { float d = IsaretliUzaklik(Deri(ix[k])) * 100f; if (d < en) { en = d; kemik = ad[k]; } }
        return en;
    }

    static float BilekAcisi(Transform kok, string y)
    {
        Transform alt = Bul(kok, "lowerarm_" + y), el = Bul(kok, "hand_" + y), orta = Bul(kok, "middle_01_" + y);
        if (alt == null || el == null || orta == null) return 0f;
        return Vector3.Angle((el.position - alt.position).normalized, (orta.position - el.position).normalized);
    }

    // ---- olcum
    static bool olc;
    static BaltaKollari bk;
    static Transform[] eklemler;
    static Quaternion[] oncekiDonus;
    static Transform[] sagParmakEklem; static Quaternion[] sagParmakBosta;
    static Vector3 oncekiYonL, oncekiYonR, oncekiElR; static Quaternion oncekiElDonusR;
    class Kayit
    {
        public float t, bilekL, bilekL2 = -1f, bilekR, sicrama, abd, gecmeL, gecmeR, sagElBalta, kamera, takla, elAcik, kafaKadraj, burulmaR, solW, salinimL, salinimR, elHizR, elDonusR, sapCevirme, basEl = float.NaN;
        // 12.12: avuctaki toplam sap donusu, yakalama burgusu, gorunen bakis; kamera uzayinda el anahtari ve kutle merkezi (dunya)
        public float sapToplam, tepki, bakis;
        public Vector3 elKam, kutle, kutleKam, baltaYerelK;
        public Quaternion baltaYerelD;
        public bool savuruyor;
        public Vector3 dirsekL, dirsekR;
        public string sicAd = "-", gecmeLAd = "-", gecmeRAd = "-", evre = "-", elBaltaAd = "-", basElAd = "-";
        public Vector3 balta, baltaKam, elBaltaKose;
        public Quaternion baltaDonus;
        public Vector3 sap;
        public bool ucusta;
    }
    static readonly List<Kayit> kayit = new List<Kayit>();
    static string tur = "ana";
    static Quaternion oncekiBalta; static bool oncekiUcus; static float taklaToplam;
    // iptal: inceleme zamani bu ana gelince (Olc'ta, kare kaydindan sonra) iptal eylemi calisir
    static float iptalHedef = -1f, iptalZamani = -1f;
    static Action iptalEylem;
    static int iptalKare;

    // 12.12 his: kalkis (Bosta -> sunum), cevir (fiske + avucta donus), tutma (donus yakalanir, sikma), acilma (yatis + kurma), ucus, yakalama, donus
    static string Evre(float t) => t < 0.36f ? "kalkis" : t < BaltaKollari.SapCevirSon ? "cevir" : t < BaltaKollari.YatisBas ? "tutma" : t < BaltaKollari.CevirBas ? "acilma" : t < BaltaKollari.CevirSon ? "ucus" : t < 2.10f ? "yakalama" : "donus";

    static void Olc()
    {
        if (bk == null) return;
        bool sur = SilahInceleme.Suruyor;
        if (!sur && kayit.Count == 0) return;
        var kok = SilahTemel.Eldeki.transform;
        var r = new Kayit { t = sur ? SilahInceleme.Instance.Zaman : -1f, balta = bk.balta.position, baltaDonus = bk.balta.rotation, sap = bk.balta.up, baltaKam = cam.transform.InverseTransformPoint(bk.balta.position) };
        r.evre = r.t >= 0f ? Evre(r.t) : "-";
        float sic = 0f; string sad = "-";
        for (int i = 0; i < eklemler.Length; i++)
        {
            if (eklemler[i] == null) continue;
            if (oncekiDonus[i] != default(Quaternion)) { float a0 = Quaternion.Angle(oncekiDonus[i], eklemler[i].localRotation); if (a0 > sic) { sic = a0; sad = eklemler[i].name; } }
            oncekiDonus[i] = eklemler[i].localRotation;
        }
        r.sicrama = kayit.Count == 0 ? 0f : sic; r.sicAd = sad;
        // sol ust kolun yon degisimi (salinim; yerel donus farki burulmayi da icerir)
        if (bk.sol != null && bk.sol.ustKol != null && bk.sol.altKol != null)
        {
            Vector3 yonL = (bk.sol.altKol.position - bk.sol.ustKol.position).normalized;
            r.salinimL = oncekiYonL == Vector3.zero ? 0f : Vector3.Angle(oncekiYonL, yonL);
            oncekiYonL = yonL;
            Vector3 dirsekL = cam.transform.InverseTransformPoint(bk.sol.altKol.position);
            r.dirsekL = dirsekL;
        }
        if (bk.sag != null && bk.sag.ustKol != null && bk.sag.altKol != null && bk.sag.bilek != null)
        {
            Vector3 yonR = (bk.sag.altKol.position - bk.sag.ustKol.position).normalized;
            r.salinimR = oncekiYonR == Vector3.zero ? 0f : Vector3.Angle(oncekiYonR, yonR);
            oncekiYonR = yonR;
            r.elHizR = oncekiElR == Vector3.zero ? 0f : Vector3.Distance(oncekiElR, bk.sag.bilek.position) * 100f;
            r.elDonusR = oncekiElDonusR == default(Quaternion) ? 0f : Quaternion.Angle(oncekiElDonusR, bk.sag.bilek.rotation);
            oncekiElR = bk.sag.bilek.position; oncekiElDonusR = bk.sag.bilek.rotation;
            r.dirsekR = cam.transform.InverseTransformPoint(bk.sag.altKol.position);
        }
        r.bilekL = BilekAcisi(kok, "l"); r.bilekR = BilekAcisi(kok, "r");
        // dogrulama: IK'nin surdugu kemiklerden (bk.sol) ayni aci; ad eslesmesi yanlis kemigi bulursa fark cikar
        if (bk.sol != null && bk.sol.bilek != null && bk.sol.altKol != null)
        {
            var o2 = bk.sol.bilek.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "middle_01_l");
            if (o2 != null) r.bilekL2 = Vector3.Angle((bk.sol.bilek.position - bk.sol.altKol.position).normalized, (o2.position - bk.sol.bilek.position).normalized);
        }
        Transform uR = Bul(kok, "upperarm_r"), aR = Bul(kok, "lowerarm_r");
        r.abd = uR != null && aR != null ? Vector3.Angle(cam.transform.InverseTransformDirection(aR.position - uR.position), Vector3.down) : 0f;
        r.elAcik = BaltaKollari.Koreografi == 2 && r.t >= 0f ? BaltaKollari.ElAcilma(r.t) : 0f;
        r.burulmaR = bk.SagBurulma; r.solW = bk.SolAgirlik;
        r.takla = bk.SonCevirme;
        r.sapCevirme = bk.SonSapCevirme;
        r.sapToplam = bk.SonSapToplam; r.tepki = bk.SonTepkiBurgu;
        r.elKam = bk.SonPoz.konum;
        r.kutle = bk.balta.position + bk.balta.up * BaltaKollari.FirlatKutle;
        r.kutleKam = cam.transform.InverseTransformPoint(r.kutle);
        r.bakis = KameraTepmesi.Instance != null ? KameraTepmesi.Instance.IncelemeBakis.x : 0f;
        var bb = SilahTemel.Eldeki as Balta;
        r.savuruyor = bb != null && bb.Savuruyor;
        r.baltaYerelK = bk.balta.localPosition; r.baltaYerelD = bk.balta.localRotation;
        r.ucusta = r.takla > 0.01f && r.takla < 359.99f;
        if (deriSmr != null)
        {
            DeriPisir();
            r.gecmeL = ElGecme(deriL, adL, out r.gecmeLAd);
            r.gecmeR = ElGecme(deriR, adR, out r.gecmeRAd);
            // avucta sap cevirme: sag el derisi - bas (agiz / sirt ucu) en kisa kose uzakligi
            if (r.sapCevirme > 0.01f || r.evre == "cevir" || r.evre == "tutma")
            {
                float en = 99f;
                for (int k = 0; k < deriR.Length; k += 3) { Vector3 p = Deri(deriR[k]); foreach (var v in basKose) { float d = (bk.balta.TransformPoint(v) - p).sqrMagnitude; if (d < en) { en = d; r.basElAd = adR[k]; } } }
                r.basEl = Mathf.Sqrt(en) * 100f;
            }
            // ucusta sag el derisi - balta (uzak: izgara +-2 cm doyuyor, kose - kose uzaklik)
            if (r.ucusta || r.evre == "acilma" || r.evre == "yakalama")
            {
                float en = 99f;
                for (int k = 0; k < deriR.Length; k += 6) { Vector3 p = Deri(deriR[k]); foreach (var v in baltaKose) { float d = (bk.balta.TransformPoint(v) - p).sqrMagnitude; if (d < en) { en = d; r.elBaltaAd = adR[k]; r.elBaltaKose = v; } } }
                r.sagElBalta = Mathf.Sqrt(en) * 100f;
            }
            else r.sagElBalta = float.NaN;
        }
        // balta - kamera (kose), kafa kadrajda payi
        float enK = 99f; int icinde = 0;
        Vector3 kp = cam.transform.position;
        foreach (var v in baltaKose) enK = Mathf.Min(enK, (bk.balta.TransformPoint(v) - kp).sqrMagnitude);
        r.kamera = Mathf.Sqrt(enK) * 100f;
        foreach (var v in kafaKose) { var vp = cam.WorldToViewportPoint(bk.balta.TransformPoint(v)); if (vp.z > 0f && vp.x > 0.01f && vp.x < 0.99f && vp.y > 0.01f && vp.y < 0.99f) icinde++; }
        r.kafaKadraj = kafaKose.Length > 0 ? icinde / (float)kafaKose.Length : 1f;
        // takla toplami: ucus karelerinde ardisik balta donus farklari
        if (r.ucusta && oncekiUcus) taklaToplam += Quaternion.Angle(oncekiBalta, r.baltaDonus);
        oncekiBalta = r.baltaDonus; oncekiUcus = r.ucusta;
        kayit.Add(r);
        csv.AppendLine(string.Join(",", tur, F(r.t, "F3"), r.evre, F(r.bilekL, "F1"), F(r.bilekR, "F1"), F(r.sicrama, "F1"), r.sicAd, F(r.abd, "F1"), F(r.gecmeL), r.gecmeLAd, F(r.gecmeR), r.gecmeRAd, F(r.sagElBalta, "F1"), F(r.kamera, "F1"), F(r.kafaKadraj), F(r.takla, "F1"), F(r.elAcik), F(r.baltaKam.x, "F3"), F(r.baltaKam.y, "F3"), F(r.baltaKam.z, "F3"), F(r.burulmaR, "F1"), r.elBaltaAd, r.elBaltaKose.ToString("F3").Replace(",", ";"), F(r.solW), F(r.sapCevirme, "F1"), F(r.basEl, "F2"), r.basElAd,
            F(r.sapToplam, "F2"), F(r.tepki, "F2"), F(r.elKam.x, "F4"), F(r.elKam.y, "F4"), F(r.elKam.z, "F4"), F(r.kutleKam.x, "F4"), F(r.kutleKam.y, "F4"), F(r.kutleKam.z, "F4"), F(r.bakis, "F3"), r.savuruyor ? "1" : "0"));
        // iptal ani geldi: kare kaydindan sonra (bir sonraki kayit iptalden sonraki ilk kare)
        if (iptalHedef >= 0f && sur && SilahInceleme.Instance.Zaman >= iptalHedef - 0.005f)
        {
            iptalHedef = -1f; iptalZamani = SilahInceleme.Instance.Zaman;
            var eylem = iptalEylem; iptalEylem = null;
            if (eylem != null) eylem(); else SilahInceleme.Instance.Iptal();
            iptalKare = kayit.Count;
            L($"iptal t {F(iptalZamani, "F3")} ({Evre(iptalZamani)})");
        }
    }

    static float bostaGecmeR = 99f, bostaGecmeL = 99f;
    static Vector3 bostaYerelK; static Quaternion bostaYerelD = Quaternion.identity;

    // 14.12 (Fable): bakis takibi en cok 3 derece, kare basi 0.5; inceleme bitince / iptalde nisan (pitch / yaw) baslangica 0.1 icinde, kalan bakis 0.1 icinde
    static float basPitch, basYaw;
    static void NisanKaydet()
    {
        basPitch = (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc);
        basYaw = fpc.transform.eulerAngles.y;
    }
    static void BakisKapisi(string ad, List<Kayit> l, bool nisanOlc = true)
    {
        float en = l.Count > 0 ? l.Max(r => Mathf.Abs(r.bakis)) : 0f, adim = 0f;
        for (int i = 1; i < l.Count; i++) adim = Mathf.Max(adim, Mathf.Abs(l[i].bakis - l[i - 1].bakis));
        float pitch = (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc);
        float nisan = Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(basPitch, pitch)), Mathf.Abs(Mathf.DeltaAngle(basYaw, fpc.transform.eulerAngles.y)));
        float kalan = KameraTepmesi.Instance != null ? KameraTepmesi.Instance.IncelemeBakis.magnitude : 0f;
        string nisanYazi = nisanOlc ? $"{F(nisan, "F3")} derece (kapi 0.1)" : $"{F(nisan, "F3")} derece (BILGI: savurusun kendi tepmesi)";
        if (!nisanOlc) nisan = 0f;
        Kontrol(en <= 3f && adim <= 0.5f && nisan <= 0.1f && kalan <= 0.1f, $"{ad}: bakis takibi en cok {F(en, "F3")} derece (kapi 3), kare basi {F(adim, "F3")} (kapi 0.5), bitiste nisan farki {nisanYazi}, kalan bakis {F(kalan, "F3")} (kapi 0.1)");
    }

    static void TurBasla(string ad)
    {
        kayit.Clear(); oncekiDonus = new Quaternion[eklemler.Length]; tur = ad; taklaToplam = 0f; oncekiUcus = false;
        NisanKaydet();
        L($"==== {ad}");
        Kontrol(SilahInceleme.Instance.Baslat(), ad + " basladi");
        olc = true;
    }
    static List<(string tur, string ad, float t)> TurSesleri(string ad) => sesler.Where(s => s.tur == ad).ToList();
    static int NefesSay(string ad, SilahInceleme.NefesIstegi n) => nefesler.Count(x => x.tur == ad && x.n == n);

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
        // gunduz (ya da -bcGece ile 23), saat sabit (agiz parlakligi / kareler)
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        float saat = Var("-bcGece") ? 23f : 12f;
        if (gun != null) { gun.saatDursun = true; var f = typeof(GeceGunduzSistemi).GetField("mevcutSaat", O); if (f != null) f.SetValue(gun, saat); }
        L($"kare hizi {fps} (kare basi esikler x{F(KS)}), saat {F(saat, "F0")}");
        Sonra(10, () => gm.SilahiAnindaDegistir(4));
        if (Var("-bcFener")) Sonra(5, () => { var fe = Object.FindObjectOfType<ElFeneri>(); if (fe != null) fe.TestAc(true); L("BILGI fener " + (fe != null && fe.Acik ? "acik" : "yok / kapali")); });
        if (Arg("-bcProbe") != null) { ProbeKur(); return; }
        Sonra(40, () =>
        {
            BaltaKollari.Koreografi = 2;
            bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
            var kok = SilahTemel.Eldeki.transform;
            eklemler = new[] { "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r" }.Select(n => Bul(kok, n))
                .Concat(new[] { "thumb", "index", "middle", "ring", "pinky" }.SelectMany(f => new[] { f + "_01_l", f + "_02_l", f + "_03_l", f + "_01_r", f + "_02_r", f + "_03_r" }).Select(n => Bul(kok, n))).ToArray();
            sagParmakEklem = new[] { "thumb", "index", "middle", "ring", "pinky" }.SelectMany(f => new[] { f + "_01_r", f + "_02_r", f + "_03_r" }).Select(n => Bul(kok, n)).Where(x => x != null).ToArray();
            sagParmakBosta = sagParmakEklem.Select(x => x.localRotation).ToArray();
            BaltaHazirla();
            DeriHazirla();
            var rb = bk.balta.GetComponentsInChildren<Rigidbody>(true); var col = bk.balta.GetComponentsInChildren<Collider>(true).Where(c => c.enabled).ToArray();
            Kontrol(rb.Length == 0, $"balta kinematik: Rigidbody {rb.Length}, etkin carpistirici {col.Length} (duvar / zombi ile etkilesmez)");
            // bostaki kavrayis gecmesi (referans)
            if (deriSmr != null) { DeriPisir(); bostaGecmeR = ElGecme(deriR, adR, out string kr); bostaGecmeL = ElGecme(deriL, adL, out string kl); L($"bostada el derisi - balta: sag {F(bostaGecmeR)} cm ({kr}), sol {F(bostaGecmeL)} cm ({kl}); kavrayis pozunun kendi gomulmesi, kapi buna gore"); }
            oncekiDonus = new Quaternion[eklemler.Length];
            kayit.Clear(); taklaToplam = 0f; oncekiUcus = false;
            L($"==== ana tur (Koreografi {BaltaKollari.Koreografi}, sure {F(BaltaKollari.IncelemeSuresi)}, ucus {F(BaltaKollari.CevirBas)}-{F(BaltaKollari.CevirSon)}, bilek pivotu balta uzayinda {bk.BilekPivotBalta.ToString("F3")})");
            tur = "ana";
            NisanKaydet();
            Kontrol(bk != null && SilahInceleme.Instance.Baslat(), "balta incelemesi basladi");
            olc = true;
        });
        // kareler: serit (0.0-2.6, 0.1) ya da yeni vuruslar; donus ortasinda ustten / yakin, isikta yakin, ucusta ustten / yandan
        float[] anlar = Var("-bcSerit") ? Enumerable.Range(0, 27).Select(i => i * 0.1f).ToArray() : new[] { 0.10f, 0.36f, 0.45f, 0.62f, 0.80f, 1.00f, 1.07f, 1.30f, 1.45f, 1.60f, 1.75f, 1.90f, 1.97f, 2.20f, 2.50f };
        float onceki = 0f;
        string onEk = Var("-bcGece") ? "gece_" : "";
        foreach (float an in anlar)
        {
            float bekle = an - onceki; onceki = an; float ann = an;
            Sonra(Mathf.RoundToInt(bekle * fps), () =>
            {
                string ad = $"{onEk}balta_{ann:0.00}".Replace('.', '_').Replace(',', '_');
                Cek(ad);
                if (Mathf.Abs(ann - 1.0f) < 0.01f) Yakin(onEk + "yakin_isik", bk.balta.position + bk.balta.up * 0.15f, (bk.balta.position + bk.balta.up * 0.15f - cam.transform.position).normalized, 0.25f);
                // sap cevirme (avucta donus): ustten (bas ele / yuze yaklasiyor mu) ve yakin
                if (Mathf.Abs(ann - 0.62f) < 0.01f || Mathf.Abs(ann - 0.80f) < 0.01f)
                {
                    Vector3 h = bk.balta.position + bk.balta.up * 0.10f;
                    Yakin($"{onEk}ust_cevir_{ann:0.00}".Replace('.', '_').Replace(',', '_'), h, -cam.transform.up, 0.6f, 30f, cam.transform.forward, true);
                    Yakin($"{onEk}yakin_cevir_{ann:0.00}".Replace('.', '_').Replace(',', '_'), h, (h - cam.transform.position).normalized, 0.3f);
                }
                // dis gorunumler (takla duzlemi kameraya dik x-y): ustten (derinlik: balta ele / yuze yaklasiyor mu) ve soldan; govde orguleri gizli
                if (Mathf.Abs(ann - 1.75f) < 0.01f)
                {
                    Vector3 h = bk.balta.position + bk.balta.up * 0.12f;
                    Yakin(onEk + "ust_ucus", h, -cam.transform.up, 0.8f, 30f, cam.transform.forward, true);
                    Yakin(onEk + "yan_ucus", h, cam.transform.right, 0.9f, 30f, null, true);
                }
            });
        }
        Sonra(Mathf.RoundToInt((2.8f - onceki) * fps), () => Degerlendir());
        if (Var("-bcIptalYok")) return;
        // iptal turlari: donus ortasi, donusun yakalanmasi, sikma, kurma, nefes tutulurken, ucus basi (en uzun), ucus sonu, donus
        foreach (float ip in new[] { 0.30f, 0.70f, 1.00f, 1.20f, 1.45f, 1.52f, 1.58f, 1.77f, 2.30f })
        {
            float ipt = ip;
            Sonra(KareSay(20), () => { TurBasla("iptal" + F(ipt, "F2")); iptalHedef = ipt; iptalEylem = null; });
            Sonra(Kare(ipt) + KareSay(27), () => IptalDegerlendir(ipt));
        }
        // ucustayken saldiri: 1.70'te iptal + hafif savurus istegi (Balta.istek yansima ile); havadaki balta 0.06 sn'de ele kapilir
        Sonra(KareSay(20), () =>
        {
            bostaYerelK = bk.balta.localPosition; bostaYerelD = bk.balta.localRotation;
            TurBasla("saldiri_ucus"); iptalHedef = 1.70f;
            iptalEylem = () => { SilahInceleme.Instance.Iptal(); SaldiriIstegi(); };
        });
        Sonra(Kare(1.70f) + KareSay(40), () => SaldiriDegerlendir());
        // kok devri ucusta: 3 kat saatle yakalanir
        Sonra(KareSay(30), () =>
        {
            TurBasla("hizli_iptal"); iptalHedef = 1.70f;
            iptalEylem = () => { SilahInceleme.TestKokDevri = true; SilahInceleme.Instance.Iptal(); SilahInceleme.TestKokDevri = false; };
        });
        Sonra(Kare(1.70f) + KareSay(27), () => HizliDegerlendir());
    }

    static void SaldiriIstegi()
    {
        var b = SilahTemel.Eldeki as Balta;
        if (b == null) { L("UYARI saldiri: eldeki balta degil"); return; }
        var fi = typeof(Balta).GetField("istek", O); var fz = typeof(Balta).GetField("istekZamani", O);
        if (fi == null || fz == null) { L("UYARI saldiri: Balta.istek / istekZamani alani yok"); return; }
        fi.SetValue(b, Enum.Parse(fi.FieldType, "Hafif"));
        fz.SetValue(b, Time.time);
    }

    static float solTutGecme = 0f;

    // ortak iptal kapisi: bitti, Bosta <= 2 mm, sicrama <= 12, deri, balta elde (saldiri turunda savurusun kendi hizi sicramaya sayilmaz)
    static List<Kayit> IptalOrtak(string ad, out float fark, bool saldiri = false)
    {
        olc = false;
        // saldiri turunda savurusun kendi tepmesi nisani oynatabilir: orada nisan bilgi
        BakisKapisi(ad + " (iptal)", kayit, !saldiri);
        var sonra = kayit.Skip(Mathf.Max(1, iptalKare)).ToList();
        float sic = sonra.Count > 0 ? sonra.Max(r => r.sicrama) : 99f;
        string sad = sonra.Count > 0 ? sonra.OrderByDescending(r => r.sicrama).First().sicAd : "-";
        fark = Vector3.Distance(bk.SonPoz.konum, BaltaKollari.PozAl(BaltaKollari.Bosta).konum) * 1000f;
        float gR = sonra.Count > 0 ? sonra.Min(r => r.gecmeR) : 99f, gL = sonra.Count > 0 ? sonra.Min(r => r.gecmeL) : 99f;
        // sol el sapi birakirken (agirlik > 0) ana turdaki iki el kavrayisinin derinligi - 0.3, birakinca serbest el kapisi
        float solKapi = Mathf.Min(solTutGecme, bostaGecmeR) - 0.3f;
        float gLPay = sonra.Count > 0 ? sonra.Min(r => r.gecmeL - (r.solW > 0.01f ? solKapi : Mathf.Min(bostaGecmeL, 0f) - 0.3f)) : 99f;
        float gLSerbest = sonra.Where(r => r.solW <= 0.01f).Select(r => r.gecmeL).DefaultIfEmpty(99f).Min();
        float sonTakla = sonra.Count > 0 ? sonra.Last().takla : 0f;
        Kontrol(!SilahInceleme.Suruyor && fark <= 2f && (saldiri || sic <= 12f * KS) && gR >= bostaGecmeR - 0.3f && gLPay >= 0f && sonTakla <= 0.01f,
            $"{ad} (iptal t {F(iptalZamani, "F3")}, {Evre(iptalZamani)}): sonra inceleme bitti {!SilahInceleme.Suruyor}, bekleme pozuna {F(fark)} mm, sicrama {F(sic, "F1")} ({sad}; kapi {F(12f * KS, "F1")}), el derisi - balta sag {F(gR)} / sol {F(gL)} cm (sol serbestken {F(gLSerbest)}; kapi sag bostakinden -0.3, sol tutarken {F(solKapi)} serbestken -0.3), balta elde (takla {F(sonTakla, "F0")})");
        return sonra;
    }
    // iptalden sonra kac karede bitti (sn)
    static float BitisSuresi(List<Kayit> sonra) { int i = sonra.FindIndex(r => r.t < 0f); return i < 0 ? 99f : (i + 1) / (float)fps; }

    static void IptalDegerlendir(float ipt)
    {
        string ad = tur;
        var sonra = IptalOrtak(ad, out _);
        float bitis = BitisSuresi(sonra);
        bool ucusta = iptalZamani > BaltaKollari.CevirBas && iptalZamani < BaltaKollari.CevirSon;
        // avucta donus geri donmez: iptalden once son kare + sonrasi, ikisi de donusteyken fark >= -0.01
        var zincir = kayit.Skip(Mathf.Max(0, iptalKare - 1)).ToList();
        float geri = 0f;
        for (int i = 1; i < zincir.Count; i++) if (zincir[i].sapCevirme > 0.01f && zincir[i - 1].sapCevirme > 0.01f) geri = Mathf.Min(geri, zincir[i].sapCevirme - zincir[i - 1].sapCevirme);
        if (ipt > 0.6f && ipt < 1.1f)
            Kontrol(geri >= -0.01f, $"{ad}: avuctaki donus iptalde ileri tamamlanir (kare basi en kucuk fark {F(geri, "F2")} >= -0.01), bitis {F(bitis)} sn");
        if (ucusta)
        {
            // ucus kesilmez: takla yakalamaya kadar azalmaz, yakalanmis kare var, en cok 0.74 sn (+1 kare)
            float dus = 0f; bool ucusGordu = false; Kayit tutulan = null;
            for (int i = 0; i < zincir.Count; i++)
            {
                if (zincir[i].t < 0f) break;
                if (zincir[i].ucusta) { ucusGordu = true; if (i > 0 && zincir[i - 1].ucusta) dus = Mathf.Min(dus, zincir[i].takla - zincir[i - 1].takla); }
                else if (ucusGordu && tutulan == null) tutulan = zincir[i];
            }
            Kontrol(dus >= -0.01f && tutulan != null && tutulan.t >= BaltaKollari.CevirSon - 1e-3f && bitis <= 0.74f + 1f / fps,
                $"{ad}: havadaki balta yakalanir (takla en kucuk adim {F(dus, "F2")}, yakalanan kare t {(tutulan != null ? F(tutulan.t, "F3") : "-")} >= {F(BaltaKollari.CevirSon)}), bitis {F(bitis)} sn (<= 0.74)");
        }
        else Kontrol(bitis <= SilahInceleme.BaltaIptalSuresi + 1.5f / fps, $"{ad}: bitis {F(bitis)} sn (<= {F(SilahInceleme.BaltaIptalSuresi)})");
        // B14: nefes tutulurken (Tut 1.50 - ucus) iptal -> bir Birak; ucusta iptal -> Birak yok, yakalamada Ver; oncesinde hic Birak yok
        int birak = NefesSay(ad, SilahInceleme.NefesIstegi.Birak), ver = NefesSay(ad, SilahInceleme.NefesIstegi.Ver);
        bool tutuluyordu = iptalZamani >= 1.50f && !ucusta && iptalZamani < BaltaKollari.CevirBas;
        bool sonraVer = ucusta;
        bool n14 = tutuluyordu ? birak == 1 && ver == 0 : sonraVer ? birak == 0 && ver == 1 : iptalZamani < 1.50f ? birak == 0 && ver == 0 : birak == 0;
        Kontrol(n14, $"B14 {ad}: nefes Birak {birak}, Ver {ver} (beklenen {(tutuluyordu ? "Birak 1, Ver 0" : sonraVer ? "Birak 0, Ver 1" : iptalZamani < 1.50f ? "Birak 0, Ver 0" : "Birak 0")}); istekler: {string.Join(" ", nefesler.Where(x => x.tur == ad).Select(x => x.n + "@" + F(x.t)))}");
    }

    static void SaldiriDegerlendir()
    {
        const string ad = "saldiri_ucus";
        var sonra = IptalOrtak(ad, out float fark, true);
        float bitis = BitisSuresi(sonra);
        int savK = sonra.FindIndex(r => r.savuruyor);
        int yerelK = sonra.FindIndex(r => (r.baltaYerelK - bostaYerelK).magnitude < 1e-4f && Quaternion.Angle(r.baltaYerelD, bostaYerelD) < 0.1f);
        // kapma: iptalden onceki son kare + ilk 3 kare kavrama adimi
        var zincir = kayit.Skip(Mathf.Max(0, iptalKare - 1)).Take(KareSay(3) + 1).ToList();
        // 12.12: kapma, baltanin bilege gore yerel konum adimiyla olculur (dunya adimi savurusun kendi hizini da iceriyordu)
        float kapAdim = 0f;
        for (int i = 1; i < zincir.Count; i++) kapAdim = Mathf.Max(kapAdim, Vector3.Distance(zincir[i].baltaYerelK, zincir[i - 1].baltaYerelK) * 1000f);
        var cekGec = TurSesleri(ad).Where(s => s.ad == "balta_cek" && s.t >= 1.80f).ToList();
        // savurus bitince 10 kare: kavrama adimi <= 3 mm (inceleme pozuna sicramaz)
        int savBit = savK < 0 ? -1 : sonra.FindIndex(savK, r => !r.savuruyor);
        float sonAdim = 0f;
        // savurusun son adimi (savurus -> bosta gecis karesi) sayilmaz; ikisi de savurussuz ardisik kareler
        if (savBit > 0) for (int i = savBit + 1; i < Mathf.Min(sonra.Count, savBit + 1 + KareSay(10)); i++) sonAdim = Mathf.Max(sonAdim, Vector3.Distance(sonra[i].balta, sonra[i - 1].balta) * 1000f);
        int birak = NefesSay(ad, SilahInceleme.NefesIstegi.Birak);
        Kontrol(savK == 0, $"{ad}: savurus iptalden sonraki {(savK < 0 ? "-" : (savK + 1).ToString())}. karede basladi (kapi 1)");
        // kapma suresi (KapmaSuresi) + 1 kare icinde bilekteki yerine
        int kapKare = KareSay(Mathf.CeilToInt(BaltaKollari.KapmaSuresi * 30f) + 1);
        Kontrol(yerelK >= 0 && yerelK < kapKare, $"{ad}: balta {(yerelK < 0 ? "-" : (yerelK + 1).ToString())}. karede bilekteki bosta yerine dondu (kapi <= {kapKare})");
        Kontrol(kapAdim <= 110f * KS, $"{ad}: kapmada kavrama adimi en cok {F(kapAdim, "F1")} mm/kare (kapi {F(110f * KS, "F0")})");
        Kontrol(cekGec.Count == 0, $"{ad}: 1.80'den sonra balta_cek yok ({cekGec.Count}; yakalama olaylari savurusta durur)");
        Kontrol(savBit > 0 && sonAdim <= 3f * KS, $"{ad}: savurus bitince {KareSay(10)} kare kavrama adimi en cok {F(sonAdim, "F2")} mm/kare (kapi {F(3f * KS, "F1")}; inceleme pozuna sicramaz){(savBit <= 0 ? " - savurus bitisi olculemedi" : "")}");
        Kontrol(bitis <= 0.75f, $"{ad}: inceleme iptalden {F(bitis)} sn sonra bitti (kapi <= 0.75)");
        Kontrol(birak == 1, $"B14 {ad}: nefes Birak {birak} (1); istekler: {string.Join(" ", nefesler.Where(x => x.tur == ad).Select(x => x.n + "@" + F(x.t)))}");
    }

    static void HizliDegerlendir()
    {
        const string ad = "hizli_iptal";
        var sonra = IptalOrtak(ad, out float fark);
        int yak = sonra.FindIndex(r => r.t >= 0f && !r.ucusta);
        int bit = sonra.FindIndex(r => r.t < 0f);
        float yakSure = yak < 0 ? 99f : (yak + 1) / (float)fps;
        float sonrasi = yak < 0 || bit < 0 ? 99f : (bit - yak) / (float)fps;
        int ver = NefesSay(ad, SilahInceleme.NefesIstegi.Ver), birak = NefesSay(ad, SilahInceleme.NefesIstegi.Birak);
        Kontrol(yak >= 0 && yak < KareSay(3), $"{ad}: kok devrinde havadaki balta {(yak < 0 ? "-" : (yak + 1).ToString())}. karede yakalandi ({F(yakSure, "F3")} sn; kapi <= {KareSay(3)} kare, ongoru 0.073 sn)");
        Kontrol(sonrasi <= SilahInceleme.BaltaIptalDonus + 1f / fps + 1e-3f && fark <= 2f, $"{ad}: yakalamadan {F(sonrasi)} sn sonra bitti (kapi <= {F(SilahInceleme.BaltaIptalDonus)} + 1 kare), Bosta {F(fark)} mm");
        L($"BILGI {ad}: nefes Ver {ver}, Birak {birak} (ucusta iptal: Ver yakalamada)");
    }

    // -bcProbe: 4 = agiz / kavrama burgusu adaylari sabit zamanda (TestSabitZaman) bilek acilariyla taranir; 5 = G-F, G-Y6, B12c
    static void Statik(string ad, object v) { var f = typeof(SilahInceleme).GetField(ad, SO); if (f != null) f.SetValue(null, v); }
    static (Vector3 k, Quaternion q, Vector3 el) KamPoz()
    {
        Transform c = cam.transform;
        var el = Bul(SilahTemel.Eldeki.transform, "hand_r");
        return (c.InverseTransformPoint(bk.balta.position), Quaternion.Inverse(c.rotation) * bk.balta.rotation, el != null ? c.InverseTransformPoint(el.position) : Vector3.zero);
    }
    // testin kendi analitik ucusu: atis anahtarindan (CevirBas), kameranin yukarisiyla
    static (Vector3 k, Quaternion q) AnalitikUcus(float t)
    {
        var b = BaltaKollari.PozAl(BaltaKollari.Cevirme.First(a => Mathf.Abs(a.t - BaltaKollari.CevirBas) < 1e-3f));
        Vector3 up = cam.transform.InverseTransformDirection(Vector3.up);
        Vector3 sapY = b.donus * Vector3.up;
        Vector3 e = Vector3.Cross(up, sapY).normalized;
        Vector3 k0 = b.konum + sapY * BaltaKollari.FirlatKutle;
        Quaternion R = Quaternion.AngleAxis(BaltaKollari.CevirmeAcisi(t), e);
        return (k0 + up * BaltaKollari.FirlatYukseklik(t) + R * (b.konum - k0), R * b.donus);
    }
    static void ProbeKur()
    {
        int asama = int.TryParse(Arg("-bcProbe"), out int asm) ? asm : 0;
        Sonra(40, () => { BaltaKollari.Koreografi = 2; bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>(); L($"==== PROBE (asama {asama}): 4 = firlatma pozu (t {F(BaltaKollari.CevirBas)}): FirlatAgizBurgu -> sag bilek; 5 = G-F / G-Y6 / B12c"); });
        if (asama == 4)
        {
            // 4. asama: FirlatAgizBurgu -> kapali (2.12) / acik (1.70) sag bilek, el kemigi donus farki (acik -> kapali; yakalamada el bu kadar doner), burulma;
            // isik kavrayisi (1.20) -> acik (CevirBas + 0.03) el donus farki. 12.12: 1.70'te iptal ucusta (yakalanip 2.32'de biter): bekleme 24 kare
            var sonuc4 = new List<(float a, float t, float br, Quaternion el, float bur)>();
            foreach (float a in new[] { -180f, -150f, -120f, -90f, -60f, -30f, 0f, 30f, 60f, 90f, 120f, 150f })
                foreach (float t in new[] { 1.70f, 2.12f })
                {
                    float aa = a, tt = t;
                    Sonra(2, () => { BaltaKollari.FirlatAgizBurgu = aa; SilahInceleme.Instance.Baslat(); Statik("TestSabitZaman", tt); });
                    Sonra(KareSay(4), () => { var kok = SilahTemel.Eldeki.transform; sonuc4.Add((aa, tt, BilekAcisi(kok, "r"), Bul(kok, "hand_r").rotation, bk.SagBurulma)); Statik("TestSabitZaman", -1f); SilahInceleme.Instance.Iptal(); });
                    Sonra(KareSay(24), () => { });
                }
            var sonuc5 = new List<(float t, Quaternion el, float br)>();
            foreach (float t in new[] { 1.20f, BaltaKollari.CevirBas + 0.03f })
            {
                float tt = t;
                Sonra(2, () => { BaltaKollari.FirlatAgizBurgu = -120f; SilahInceleme.Instance.Baslat(); Statik("TestSabitZaman", tt); });
                Sonra(KareSay(4), () => { var kok = SilahTemel.Eldeki.transform; sonuc5.Add((tt, Bul(kok, "hand_r").rotation, BilekAcisi(kok, "r"))); Statik("TestSabitZaman", -1f); SilahInceleme.Instance.Iptal(); });
                Sonra(KareSay(24), () => { });
            }
            Sonra(5, () =>
            {
                foreach (var g in sonuc4.GroupBy(x => x.a).OrderBy(g => g.Key))
                {
                    var ac = g.First(x => x.t < 2f); var ka = g.First(x => x.t > 2f);
                    L($"PROBE firlatma agiz {F(g.Key, "F0")}: kapali sag bilek {F(ka.br, "F1")} burulma {F(ka.bur, "F0")}, acik bilek {F(ac.br, "F1")} burulma {F(ac.bur, "F0")}, el donusu acik->kapali {F(Quaternion.Angle(ac.el, ka.el), "F0")} derece");
                }
                if (sonuc5.Count == 2) L($"PROBE isik kavrayisi (1.20, sag bilek {F(sonuc5[0].br, "F1")}) -> acik el ({F(sonuc5[1].t)}, {F(sonuc5[1].br, "F1")}): el donusu {F(Quaternion.Angle(sonuc5[0].el, sonuc5[1].el), "F0")} derece");
                BaltaKollari.FirlatAgizBurgu = -120f;
            });
            return;
        }
        if (asama == 5)
        {
            // G-F: once 1.70 sonra 1.585 (1.57'ye hic ugramadan): ucus testin kendi analitik ucusuna <= 0.5 mm / 0.3 derece (taban durumsuz,
            // katmanlar birakista 0). G-Y6: 1.921 ile 1.919 arasi <= 3 mm / 2.5 derece. B12c: 1.75'te bakis 0.45 -> 0: el <= 0.5 mm, balta <= 1.5 mm
            var p = new Dictionary<string, (Vector3 k, Quaternion q, Vector3 el)>();
            var analitik = new Dictionary<string, (Vector3 k, Quaternion q)>();
            var bakisOlc = new Dictionary<string, float>();
            Sonra(2, () => { L($"BILGI bilek pivotu (balta uzayi) {bk.BilekPivotBalta.ToString("F4")}, BilekPivotPay {F(BaltaKollari.BilekPivotPay)}"); SilahInceleme.BaltaBakis = 0f; Kontrol(SilahInceleme.Instance.Baslat(), "probe 5 inceleme basladi"); Statik("TestSabitZaman", 1.70f); });
            Sonra(KareSay(12), () => { p["1.700"] = KamPoz(); analitik["1.700"] = AnalitikUcus(1.70f); Statik("TestSabitZaman", 1.585f); });
            Sonra(KareSay(4), () => { p["1.585"] = KamPoz(); analitik["1.585"] = AnalitikUcus(1.585f); Statik("TestSabitZaman", 1.921f); });
            Sonra(KareSay(12), () => { p["1.921"] = KamPoz(); Statik("TestSabitZaman", 1.919f); });
            Sonra(KareSay(4), () => { p["1.919"] = KamPoz(); Statik("TestSabitZaman", 1.75f); SilahInceleme.BaltaBakis = 0.45f; });
            Sonra(KareSay(12), () => { p["b045"] = KamPoz(); bakisOlc["b045"] = KameraTepmesi.Instance != null ? KameraTepmesi.Instance.IncelemeBakis.x : -1f; SilahInceleme.BaltaBakis = 0f; });
            Sonra(KareSay(12), () => { p["b0"] = KamPoz(); bakisOlc["b0"] = KameraTepmesi.Instance != null ? KameraTepmesi.Instance.IncelemeBakis.x : -1f; SilahInceleme.BaltaBakis = 0.45f; Statik("TestSabitZaman", -1f); SilahInceleme.Instance.Iptal(); });
            Sonra(KareSay(30), () =>
            {
                foreach (var an in new[] { ("1.700", 1.70f), ("1.585", 1.585f) })
                {
                    var (ak, aq) = analitik[an.Item1];
                    var m = p[an.Item1];
                    float dk = (m.k - ak).magnitude * 1000f, dq = Quaternion.Angle(m.q, aq);
                    Kontrol(dk <= 0.5f && dq <= 0.3f, $"G-F {an.Item1}: ucus analitik ucustan {F(dk, "F2")} mm / {F(dq, "F2")} derece (kapi 0.5 / 0.3); olculen {m.k.ToString("F4")}, analitik {ak.ToString("F4")}");
                }
                var a1 = p["1.919"]; var a2 = p["1.921"];
                float yk = (a1.k - a2.k).magnitude * 1000f, yq = Quaternion.Angle(a1.q, a2.q);
                Kontrol(yk <= 3f && yq <= 2.5f, $"G-Y6 temas: 1.919 / 1.921 farki {F(yk, "F2")} mm / {F(yq, "F2")} derece (kapi 3 / 2.5; ongoru 0.86 / 1.30)");
                var c1 = p["b045"]; var c0 = p["b0"];
                float de = (c1.el - c0.el).magnitude * 1000f, dbk = (c1.k - c0.k).magnitude * 1000f;
                Kontrol(de <= 0.5f && dbk <= 1.5f && bakisOlc["b045"] > 0.3f, $"B12c bakis {F(bakisOlc["b045"], "F3")} -> {F(bakisOlc["b0"], "F3")}: sag el kamera uzayinda {F(de, "F2")} mm (<= 0.5), balta kavrama {F(dbk, "F2")} mm (<= 1.5; dunya-yukari parabol)");
            });
            return;
        }
        L("PROBE: yalniz asama 4 (firlatma agiz burgusu) ve 5 (G-F / G-Y6 / B12c)");
    }

    static float Adim(Kayit a, Kayit b) => Vector3.Distance(a.balta, b.balta) * 1000f;
    static float DonAdim(Kayit a, Kayit b) => Quaternion.Angle(a.baltaDonus, b.baltaDonus);

    static void Degerlendir()
    {
        olc = false;
        BakisKapisi("ana tur", kayit);
        var inc = kayit.Where(r => r.t >= 0f).ToList();
        Kontrol(!SilahInceleme.Suruyor && inc.Count > 0 && Mathf.Abs(inc.Last().t - BaltaKollari.IncelemeSuresi) < 0.07f, $"inceleme {F(inc.Count > 0 ? inc.Last().t : -1f)} sn'de bitti ({F(BaltaKollari.IncelemeSuresi)})");
        if (inc.Count == 0) return;
        float ks = KS; int nx = KareSay(2);
        var bl = inc.OrderByDescending(r => r.bilekL).First(); var br = inc.OrderByDescending(r => r.bilekR).First();
        Kontrol(bl.bilekL <= 45f && br.bilekR <= 45f, $"bilek: sol en cok {F(bl.bilekL, "F1")} (t {F(bl.t)}, {bl.evre}; IK kemiklerinden {F(bl.bilekL2, "F1")}), sag en cok {F(br.bilekR, "F1")} (t {F(br.t)}, {br.evre}); kapi <= 45; bostada sol {F(inc.First().bilekL, "F1")} / sag {F(inc.First().bilekR, "F1")}");
        var s1 = inc.Skip(1).OrderByDescending(r => r.sicrama).First();
        Kontrol(s1.sicrama <= 12f * ks, $"karede en buyuk eklem sicramasi {F(s1.sicrama, "F1")} derece ({s1.sicAd}, t {F(s1.t)}, {s1.evre}; kapi <= {F(12f * ks, "F1")})");
        L("BILGI sicrama > 8 kareler (t: sicrama eklem | sol ust kol salinim, sol dirsek kam | sag ust kol salinim, sag el hiz cm/kare, sag el donus derece/kare, sag dirsek kam): " + string.Join(" | ", inc.Skip(1).Where(r => r.sicrama > 8f * ks).Select(r => $"{F(r.t)}: {F(r.sicrama, "F1")} {r.sicAd} solSal {F(r.salinimL, "F1")} solDirsek {r.dirsekL.ToString("F2")} sagSal {F(r.salinimR, "F1")} elHiz {F(r.elHizR, "F1")} elDonus {F(r.elDonusR, "F1")} sagDirsek {r.dirsekR.ToString("F2")}")));
        var om = inc.Where(r => r.evre == "kalkis" || r.evre == "cevir" || r.evre == "tutma").ToList();
        float abd = om.Count > 0 ? om.Max(r => r.abd) : 0f;
        Kontrol(abd <= 60f, $"kalkis / sap cevirme evresinde sag ust kol asagidan en cok {F(abd, "F0")} derece (kapi <= 60)");
        // gecme: kavrayis evrelerinde bostakinden en cok 0.3 derin; acik elde temas / uzaklik
        var kavR = inc.Where(r => r.evre != "ucus" && r.evre != "acilma" && r.evre != "yakalama").ToList();
        var kavRmin = kavR.OrderBy(r => r.gecmeR).First();
        Kontrol(kavRmin.gecmeR >= bostaGecmeR - 0.3f, $"sag el derisi - balta (kavrayis evreleri) en kisa {F(kavRmin.gecmeR)} cm ({kavRmin.gecmeRAd}, t {F(kavRmin.t)}, {kavRmin.evre}); bostada {F(bostaGecmeR)}, kapi bostakinden en cok 0.3 derin");
        // 12.12: sol el hic tutmaz, butun incelemede gardda: agirlik 0 ve deri - balta >= -0.3
        var ssMin = inc.OrderBy(r => r.gecmeL).First();
        float solWmax = inc.Max(r => r.solW);
        solTutGecme = bostaGecmeR;
        Kontrol(solWmax <= 0.001f && ssMin.gecmeL >= -0.3f, $"sol el gardda: sap agirligi en cok {F(solWmax)} (0), deri - balta en kisa {F(ssMin.gecmeL)} cm ({ssMin.gecmeLAd}, t {F(ssMin.t)}; kapi >= -0.3)");

        // ---- B1 agirlik cokusu: 0.03-0.14'te el anahtari Bosta'dan >= 6 mm iner, balta donmez (toplam <= 0.5 derece)
        Vector3 bostaK = BaltaKollari.PozAl(BaltaKollari.Bosta).konum;
        var heft = inc.Where(r => r.t >= 0.03f && r.t <= 0.14f).ToList();
        float heftDy = heft.Count > 0 ? (heft.Min(r => r.elKam.y) - bostaK.y) * 1000f : 99f;
        float heftDon = heft.Count > 0 ? heft.Max(r => Quaternion.Angle(inc[0].baltaDonus, r.baltaDonus)) : 99f;
        Kontrol(heftDy <= -6f && heftDon <= 0.5f, $"B1 agirlik cokusu: el anahtari Bosta'dan en cok {F(heftDy, "F1")} mm (<= -6; ongoru -10), balta donusu toplam {F(heftDon, "F2")} derece (<= 0.5)");
        // ---- B2 akis: kalkis / yatis / donus acikliklarinda ic kare donus adimi komsularinin en buyugunun >= 0.35'i (bastan / sondan 2 kare haric)
        foreach (var (adA, a0, a1, ong) in new[] { ("kalkis", 0.16f, 0.46f, "0.57"), ("yatis", 1.16f, BaltaKollari.CevirBas, "0.80"), ("donus", 2.10f, 2.60f, "0.80") })
        {
            var ix = new List<int>();
            for (int i = 1; i < inc.Count; i++) if (inc[i].t > a0 && inc[i].t <= a1 + 1e-4f) ix.Add(i);
            var rs = ix.Select(i => DonAdim(inc[i - 1], inc[i])).ToList();
            var ic = rs.Count > 2 * nx ? rs.Skip(nx).Take(rs.Count - 2 * nx).ToList() : new List<float>();
            float dip = 1f; float dipT = -1f;
            for (int j = 1; j < ic.Count - 1; j++) { float o = ic[j] / Mathf.Max(1e-4f, Mathf.Max(ic[j - 1], ic[j + 1])); if (o < dip) { dip = o; dipT = inc[ix[j + nx]].t; } }
            Kontrol(ic.Count >= 3 && dip >= 0.35f, $"B2 akis {adA} ({F(a0)}-{F(a1)}): ic karelerde en kucuk oran {F(dip)} (t {F(dipT, "F3")}; kapi >= 0.35, ongoru {ong}); adimlar {string.Join(" ", rs.Select(x => F(x, "F1")))}");
        }
        // ---- B3 kimildayan bekleme: 0.37-0.53 donus adimlari 0.3-3.5
        var hold = new List<float>();
        for (int i = 1; i < inc.Count; i++) if (inc[i].t >= 0.37f && inc[i].t <= 0.53f) hold.Add(DonAdim(inc[i - 1], inc[i]));
        Kontrol(hold.Count > 0 && hold.Min() >= 0.3f * ks && hold.Max() <= 3.5f * ks, $"B3 kimildayan bekleme: donus adimlari {string.Join(" ", hold.Select(x => F(x, "F2")))} (kapi {F(0.3f * ks)}-{F(3.5f * ks)}; ongoru 0.9-3.2)");

        // ---- avucta sap cevirme (eski kapi: kare sayisi, bas - el, sap yonu) + B4a-f, B5
        var cev = inc.Where(r => r.sapCevirme > 0.01f && r.sapCevirme < 359.99f).ToList();
        var basEl = inc.Where(r => !float.IsNaN(r.basEl)).ToList();
        var basElMin = basEl.Count > 0 ? basEl.OrderBy(r => r.basEl).First() : null;
        float cevSapma = 0f, cevKareBasi = 0f, cevGeri = 0f;
        for (int i = 1; i < cev.Count; i++)
        {
            float olcA = Quaternion.Angle(cev[i - 1].baltaDonus, cev[i].baltaDonus), uygA = cev[i].sapToplam - cev[i - 1].sapToplam;
            if (Mathf.Abs(uygA) <= 180f) cevSapma = Mathf.Max(cevSapma, Mathf.Abs(olcA - Mathf.Abs(uygA)));
            float dphi = cev[i].sapCevirme - cev[i - 1].sapCevirme;
            cevKareBasi = Mathf.Max(cevKareBasi, dphi); cevGeri = Mathf.Min(cevGeri, dphi);
        }
        var cevSonra = inc.FirstOrDefault(r => r.t >= BaltaKollari.SapCevirSon);
        Vector3 sunumSap = cam.transform.TransformDirection(BaltaKollari.PozAl(BaltaKollari.Cevirme.First(a => Mathf.Abs(a.t - BaltaKollari.SapCevirSon) < 1e-3f)).donus * Vector3.up);
        float cevSapFark = cevSonra != null ? Vector3.Angle(sunumSap, cevSonra.sap) : 99f;
        Kontrol(cev.Count >= KareSay(10) && basElMin != null && basElMin.basEl >= 0.5f && cevSapFark <= 3f,
            $"sap cevirme: {cev.Count} kare, bas - el en az {(basElMin != null ? F(basElMin.basEl) : "-")} cm (t {(basElMin != null ? F(basElMin.t) : "-")}, {(basElMin != null ? basElMin.basElAd : "-")}; kapi >= 0.5), {F(BaltaKollari.SapCevirSon)}'de sap anahtara gore {F(cevSapFark, "F1")} derece (<= 3)");
        Kontrol(cevKareBasi <= 38f * ks, $"B4a avucta donus kare basi en cok {F(cevKareBasi, "F1")} derece (kapi {F(38f * ks, "F1")}; ongoru 34.2)");
        Kontrol(cevSapma <= 2f, $"B4b olculen donus - uygulanan (cevirme + yuvarlanma) en cok {F(cevSapma, "F2")} derece (kapi 2; yalpa)");
        Kontrol(cevGeri >= -0.01f, $"B4c avucta donus hic geri gitmez (kare basi en kucuk {F(cevGeri, "F3")})");
        var dl = new List<(float t, float d)>();
        for (int i = 1; i < inc.Count; i++) if (inc[i].sapCevirme > 0.01f && inc[i - 1].sapCevirme > 0.01f) dl.Add((inc[i].t, inc[i].sapCevirme - inc[i - 1].sapCevirme));
        int tepeI = dl.Count > 0 ? dl.IndexOf(dl.OrderByDescending(x => x.d).First()) : -1;
        bool sonen = tepeI >= 0;
        float sonenHata = 0f;
        for (int j = Mathf.Max(1, tepeI + 1); tepeI >= 0 && j < dl.Count && dl[j].t <= 0.94f + 1e-3f; j++) if (dl[j].d > dl[j - 1].d + 0.3f * ks) { sonen = false; sonenHata = Mathf.Max(sonenHata, dl[j].d - dl[j - 1].d); }
        float tepeT = tepeI >= 0 ? dl[tepeI].t : -1f;
        Kontrol(tepeT >= 0.63f && tepeT <= 0.74f && sonen, $"B4d en hizli kare t {F(tepeT, "F3")} (0.63-0.74; ongoru 0.700), sonra 0.94'e kadar azalir {sonen} (en buyuk artis {F(sonenHata, "F2")}); kare basi: {string.Join(" ", dl.Select(x => F(x.t) + ":" + F(x.d, "F1")))}");
        var yuv = inc.Where(r => r.t > 1.00f && r.t <= 1.30f + 1e-3f).ToList();
        var yuvTepe = yuv.Count > 0 ? yuv.OrderByDescending(r => r.sapToplam - r.sapCevirme).First() : null;
        float yuvMax = yuvTepe != null ? yuvTepe.sapToplam - yuvTepe.sapCevirme : 0f;
        Kontrol(yuvMax >= 3.0f && yuvMax <= 6.5f, $"B4e yakalanan donusun avuc tepkisi tepe {F(yuvMax)} derece (t {(yuvTepe != null ? F(yuvTepe.t, "F3") : "-")}; 3.0-6.5, ongoru 4.16)");
        var r130 = inc.FirstOrDefault(r => r.t >= 1.30f - 1e-3f);
        float sonCev = inc.Where(r => r.sapCevirme > 0.01f).Select(r => r.sapCevirme).DefaultIfEmpty(0f).Last();
        Kontrol(r130 != null && Mathf.Abs(r130.sapToplam - r130.sapCevirme) <= 0.01f && sonCev >= 355f, $"B4f 1.30'da yuvarlanma {(r130 != null ? F(r130.sapToplam - r130.sapCevirme, "F3") : "-")} (0), son donus karesi {F(sonCev, "F1")} (>= 355)");
        var d933 = dl.Where(x => x.t <= 0.94f + 1e-3f).Select(x => x.d).DefaultIfEmpty(0f).Last();
        var b5 = dl.FirstOrDefault(x => x.t > 0.94f + 1e-3f && x.d < 0.3f * d933);
        float b5El = b5.t > 0f ? (1f - BaltaKollari.ElAcilma(b5.t)) / 0.70f : -1f;
        Kontrol(b5.t > 0f && b5El >= 0.50f, $"B5 parmak freni: donus {F(b5.t, "F3")}'te %30'un altina dustu, parmaklar o an {F(b5El)} kapali (kapi >= 0.50; ongoru 0.86)");

        // ---- ucus: ortasinda el - balta >= 8 cm, atis / yakalama kenarinda gecme
        var ucus = inc.Where(r => r.ucusta).ToList();
        var ucusIc = ucus.Where(r => r.t > BaltaKollari.CevirBas + 0.05f && r.t < BaltaKollari.CevirSon - 0.145f).ToList();
        var ucusKenar = inc.Where(r => (r.evre == "ucus" || r.evre == "yakalama" || r.evre == "acilma") && !ucusIc.Contains(r)).ToList();
        float ucusEl = ucusIc.Count > 0 ? ucusIc.Min(r => r.sagElBalta) : -1f, kenarGecme = ucusKenar.Count > 0 ? ucusKenar.Min(r => r.gecmeR) : 99f;
        var ucusElK = ucusIc.Count > 0 ? ucusIc.OrderBy(r => r.sagElBalta).First() : null;
        Kontrol(ucusIc.Count >= KareSay(4) && ucusEl >= 8f && kenarGecme >= bostaGecmeR - 0.3f, $"ucus: {ucus.Count} kare ({ucusIc.Count} ortada), ortasinda sag el derisi - balta en az {F(ucusEl, "F1")} cm (t {(ucusElK != null ? F(ucusElK.t) : "-")}, takla {(ucusElK != null ? F(ucusElK.takla, "F0") : "-")}, el {(ucusElK != null ? ucusElK.elBaltaAd : "-")}, balta yerel {(ucusElK != null ? ucusElK.elBaltaKose.ToString("F3") : "-")}; kapi >= 8, ongoru 9.39), atis / yakalama kenarinda gecme en kisa {F(kenarGecme)} cm (kapi bostaki kavrayis {F(bostaGecmeR)} - 0.3)");
        if (ucusIc.Count > 0) L("BILGI ucus kare kare el - balta cm: " + string.Join(" ", ucusIc.Select(r => F(r.t) + ":" + F(r.sagElBalta, "F1") + "(" + r.elBaltaAd + ")")));
        // D-kenar (bilgi): 1.80-1.95 en yakin sag deri kemigi ve agiz tarafinda mi (balta yerel z > 0)
        L("BILGI D-kenar 1.80-1.95 (t: el-balta cm, gecme cm, kemik, agiz tarafi): " + string.Join(" | ", inc.Where(r => r.t >= 1.80f && r.t <= 1.95f).Select(r => $"{F(r.t, "F3")}: {F(r.sagElBalta, "F1")} {F(r.gecmeR)} {r.elBaltaAd} {(r.elBaltaKose.z > 0f ? "agiz" : "sap/arka")}")));
        var kam = inc.OrderBy(r => r.kamera).First();
        Kontrol(kam.kamera >= 8f, $"balta kameraya en yakin {F(kam.kamera, "F1")} cm (t {F(kam.t)}, {kam.evre}; kapi >= 8)");
        var kad = inc.Where(r => r.t >= 0.30f && r.t < BaltaKollari.CevirSon).ToList();
        int kadOk = kad.Count(r => r.kafaKadraj >= 0.999f);
        Kontrol(kad.Count > 0 && kadOk >= 0.9f * kad.Count, $"sap cevirme + ucus evrelerinde kafa kadrajda {kadOk}/{kad.Count} kare (kapi >= %90; ongoru tamami); en dusuk pay {F(kad.Min(r => r.kafaKadraj))}");
        // takla: butun ucus karelerinde olculen kare basi donus = uygulanan; yakalama sonrasi sap yonu anahtardan yalniz emilim burgusu kadar
        var sonU = ucus.LastOrDefault();
        var sonraU = inc.FirstOrDefault(r => r.t >= BaltaKollari.CevirSon);
        Vector3 anahtarSap = cam.transform.TransformDirection(BaltaKollari.PozAl(BaltaKollari.Cevirme.First(a => Mathf.Abs(a.t - BaltaKollari.CevirBas) < 1e-3f)).donus * Vector3.up);
        float sapFark = sonraU != null ? Vector3.Angle(anahtarSap, sonraU.sap) : 99f;
        float sapTepki = sonraU != null ? Mathf.Abs(sonraU.tepki) : 0f;
        float ucusKare = ucus.Count > 0 ? 360f / Mathf.Max(1, ucus.Count) : 0f;
        float enSapma = 0f;
        for (int i = 1; i < ucus.Count; i++)
        {
            float olcU = DonAdim(ucus[i - 1], ucus[i]), uygU = ucus[i].takla - ucus[i - 1].takla;
            enSapma = Mathf.Max(enSapma, Mathf.Abs(olcU - uygU));
        }
        Kontrol(ucus.Count > 0 && enSapma <= 2f && Mathf.Abs(sapFark - sapTepki) <= 2f && Mathf.Abs(ucus.Last().takla + ucusKare - 360f) <= ucusKare + 2f,
            $"takla: ucus karelerinde olculen donus - uygulanan fark en cok {F(enSapma, "F1")} derece (kapi <= 2), toplam {F(taklaToplam, "F1")} ({ucus.Count} kare, kare basi {F(ucusKare, "F0")} derece, son kare {F(ucus.Count > 0 ? ucus.Last().takla : 0f, "F0")}), yakalama sonrasi sap yonu anahtara gore {F(sapFark, "F1")} derece, emilim burgusu {F(sapTepki, "F1")} (fark <= 2)");

        // ---- birakis G-R1..4
        int iR = inc.FindLastIndex(r => r.t < BaltaKollari.CevirBas - 1e-4f);
        float dyR = iR > 0 ? (inc[iR].elKam.y - inc[iR - 1].elKam.y) * 1000f : -99f;
        float dyKurma = 99f;
        for (int i = 1; i < inc.Count; i++) if (inc[i].t >= 1.395f && inc[i].t <= 1.44f) dyKurma = Mathf.Min(dyKurma, (inc[i].elKam.y - inc[i - 1].elKam.y) * 1000f);
        Kontrol(dyR >= 8f * ks && dyKurma <= -5f * ks, $"G-R1 birakis: el anahtari son tutma karesinde (t {(iR >= 0 ? F(inc[iR].t, "F3") : "-")}) {F(dyR, "F1")} mm yukari (>= {F(8f * ks, "F1")}; ongoru 11.0), kurmada en cok {F(dyKurma, "F1")} mm (<= {F(-5f * ks, "F1")}; ongoru -9.2)");
        var tutHeld = inc.FirstOrDefault(r => r.t >= BaltaKollari.CevirSon);
        float bR1 = iR >= 0 ? inc[iR].bilekR : 99f, bR2 = tutHeld != null ? tutHeld.bilekR : 99f;
        Kontrol(bR1 < 26f && bR2 < 26f, $"G-R2 sag bilek birakista {F(bR1, "F1")}, yakalamada {F(bR2, "F1")} (< 26: BilekGevset devrede degil, taban tam)");
        float minUcusY = ucus.Count > 0 ? (ucus.Min(r => r.elKam.y) - BaltaKollari.FirlatKonum.y) * 1000f : -99f;
        Kontrol(minUcusY >= -40f, $"G-R3 ucusta el yakalama pozundan en cok {F(minUcusY, "F1")} mm asagi (>= -40; ongoru -29.9)");
        int f1 = inc.FindIndex(r => r.ucusta);
        float gr4 = f1 > 0 && f1 + 1 < inc.Count ? Adim(inc[f1 - 1], inc[f1]) / Mathf.Max(1e-3f, Adim(inc[f1], inc[f1 + 1])) : 99f;
        Kontrol(gr4 <= 1.15f, $"G-R4 ilk ucus adimi / ikinci {F(gr4)} (<= 1.15; birakista sicrama yok; ongoru 1.04)");

        // ---- yakalama G-Y1..5
        int lf = inc.FindLastIndex(r => r.ucusta), h1 = lf + 1;
        bool yakVar = lf > 0 && h1 + 2 < inc.Count;
        float gy1 = yakVar ? Adim(inc[lf], inc[h1]) : 99f, gy1On = yakVar ? Adim(inc[lf - 1], inc[lf]) : 0f;
        Kontrol(yakVar && gy1 <= 1.15f * gy1On, $"G-Y1 temas adimi {F(gy1, "F1")} mm (<= 1.15 x son ucus adimi {F(gy1On, "F1")}; ongoru 25.0 / 72.1)");
        float km1 = yakVar ? Vector3.Distance(inc[lf].kutle, inc[h1].kutle) * 1000f : 99f, km2 = yakVar ? Vector3.Distance(inc[h1].kutle, inc[h1 + 1].kutle) * 1000f : 99f;
        Kontrol(km1 <= 65.6f * ks && km2 <= 30f * ks, $"G-Y2 kutle merkezi temasta {F(km1, "F1")} mm (<= {F(65.6f * ks, "F1")}), sonra {F(km2, "F1")} (<= {F(30f * ks, "F1")}; ongoru 47.4 / 19.1)");
        float r1 = yakVar ? DonAdim(inc[lf], inc[h1]) : 99f, r2 = yakVar ? DonAdim(inc[h1], inc[h1 + 1]) : 99f, r3 = yakVar ? DonAdim(inc[h1 + 1], inc[h1 + 2]) : 99f;
        Kontrol(r1 <= 37.7f * ks && r2 < r1 && r3 < r2, $"G-Y3 temasta donus {F(r1, "F1")} (<= {F(37.7f * ks, "F1")}) -> {F(r2, "F1")} -> {F(r3, "F1")} (azalir; ongoru 23.6 / 3.5 / 0.7)");
        int gw = KareSay(1);
        float yUst = yakVar && lf - gw >= 0 ? (inc[lf].elKam.y - inc[lf - gw].elKam.y) * 1000f : -99f;
        float yA1 = yakVar ? (inc[h1].elKam.y - inc[lf].elKam.y) * 1000f : 99f, yA2 = yakVar ? (inc[h1 + 1].elKam.y - inc[h1].elKam.y) * 1000f : 99f;
        Kontrol(yUst >= 2f && yA1 < 0f && yA2 < 0f, $"G-Y4 el son ucus karesinde (1/30 sn) {F(yUst, "F1")} mm yukari (>= 2; ongoru 5.3), temastan sonra {F(yA1, "F1")}, {F(yA2, "F1")} (< 0)");
        var kapali = inc.FirstOrDefault(r => r.t >= 2.10f);
        float elTemas = yakVar ? inc[h1].elAcik : -1f;
        float parmakFark = 0f;
        if (kapali != null) for (int i = 0; i < sagParmakEklem.Length; i++) parmakFark = Mathf.Max(parmakFark, Quaternion.Angle(sagParmakEklem[i].localRotation, sagParmakBosta[i]));
        Kontrol(elTemas >= 0.50f && elTemas <= 0.70f && kapali != null && kapali.elAcik <= 0.001f, $"G-Y5 temasta el acikligi {F(elTemas)} (0.50-0.70), 2.10'da {F(kapali != null ? kapali.elAcik : 1f)} (0); parmak bogumlari bostaya {F(parmakFark, "F1")} derece (bilgi, olcum ani)");
        // ---- emilim A1..3
        var em = inc.Where(r => r.t > BaltaKollari.CevirSon && r.t < 2.45f).ToList();
        var emT = em.Count > 0 ? em.OrderByDescending(r => r.tepki).First() : null;
        Kontrol(emT != null && emT.t >= 1.94f && emT.t <= 2.01f && emT.tepki >= 5f && emT.tepki <= 8.5f, $"A1 emilim burgusu tepe {(emT != null ? F(emT.tepki) : "-")} derece (t {(emT != null ? F(emT.t, "F3") : "-")}; 5-8.5 ve 1.94-2.01, ongoru 6.59 / 1.967)");
        var dipK = inc.Where(r => r.t >= 1.96f && r.t <= 2.04f).ToList();
        float dipMm = dipK.Count > 0 ? (BaltaKollari.FirlatKonum.y - dipK.Min(r => r.elKam.y)) * 1000f : -1f;
        Kontrol(dipMm >= 12f && dipMm <= 20f, $"A2 emilim cokmesi {F(dipMm, "F1")} mm (12-20; ongoru 16.6)");
        var art = inc.Where(r => r.t >= 2.45f).ToList();
        float artMax = art.Count > 0 ? art.Max(r => Mathf.Abs(r.tepki)) : -1f;
        Kontrol(art.Count > 0 && artMax == 0f, $"A3 2.45'ten sonra emilim burgusu tam {F(artMax, "F4")} (0; cokme ayni kosulla sifir)");

        // ---- bitis
        var son = inc.Where(r => r.t >= BaltaKollari.IncelemeSuresi - 0.15f).ToList();
        var kay = new List<float>();
        for (int i = 1; i < son.Count; i++) kay.Add(Vector3.Distance(son[i].balta, son[i - 1].balta) * 1000f);
        bool azalan = true; for (int i = 1; i < kay.Count; i++) if (kay[i] > kay[i - 1] + 0.3f * ks) azalan = false;
        float fark = Vector3.Distance(bk.SonPoz.konum, BaltaKollari.PozAl(BaltaKollari.Bosta).konum) * 1000f;
        Kontrol(fark <= 2f && azalan && (kay.Count == 0 || kay.Last() <= 1.5f * ks), $"bitis: bekleme pozuna {F(fark)} mm (kapi <= 2), son 0.15 sn kare kaymalari {string.Join(" ", kay.Select(x => F(x, "F1")))} mm (azalan, son <= {F(1.5f * ks, "F1")})");

        // ---- B12a titremeler asagi, B12b bakis
        var tit = titremeler.Where(x => x.tur == "ana").ToList();
        var tk = tit.Where(x => x.ad == "kavrama").ToList(); var ty = tit.Where(x => x.ad == "balta_yakalama").ToList();
        Kontrol(tk.Count == 1 && ty.Count == 1 && tk[0].egim < 0f && ty[0].egim < 0f, $"B12a titremeler: kavrama egim {(tk.Count > 0 ? F(tk[0].egim) : "-")}, balta_yakalama {(ty.Count > 0 ? F(ty[0].egim) : "-")} (ikisi de < 0: asagi); hepsi {string.Join(" ", tit.Select(x => x.ad + "@" + F(x.t) + ":" + F(x.egim)))}");
        var bkTepe = inc.OrderByDescending(r => r.bakis).First();
        float bakisDis = inc.Where(r => r.t < 1.55f - 1e-3f || r.t > 2.00f + 1e-3f).Select(r => Mathf.Abs(r.bakis)).DefaultIfEmpty(0f).Max();
        Kontrol(bkTepe.bakis >= 0.40f && bkTepe.bakis <= 0.50f && bkTepe.t >= 1.74f && bkTepe.t <= 1.81f && bakisDis < 0.01f, $"B12b bakis tepe {F(bkTepe.bakis, "F3")} derece (t {F(bkTepe.t, "F3")}; 0.40-0.50 ve 1.74-1.81, ongoru 0.449 / 1.767), 1.55-2.00 disinda en cok {F(bakisDis, "F4")} (< 0.01)");

        // ---- B13 sesler (P1 + P4)
        var ss = TurSesleri("ana");
        var cek = ss.Where(s => s.ad == "balta_cek").Select(s => s.t).ToList();
        var sav = ss.Where(s => s.ad.StartsWith("balta_savur")).Select(s => s.t).ToList();
        int suz = ss.Count(s => s.ad.StartsWith("balta_suzme"));
        bool Yakin3(List<float> l, float[] hedef) => l.Count == hedef.Length && hedef.Select((h, i) => Mathf.Abs(l[i] - h) < 0.06f).All(x => x);
        Kontrol(Yakin3(cek, new[] { BaltaKollari.SapCevirSon, BaltaKollari.CevirSon }) && Yakin3(sav, new[] { 0.56f, 0.80f, BaltaKollari.CevirBas }) && suz == 0,
            $"B13 sesler (P1): balta_cek {string.Join(" ", cek.Select(x => F(x)))} ({F(BaltaKollari.SapCevirSon)}, {F(BaltaKollari.CevirSon)}), balta_savur {string.Join(" ", sav.Select(x => F(x)))} (0.56, 0.80, {F(BaltaKollari.CevirBas)}), balta_suzme {suz} (0); hepsi: {string.Join(" ", ss.Select(s => s.ad + "@" + F(s.t)))}");
        var eld = ss.Where(s => s.ad.StartsWith("balta_eldiven")).Select(s => s.t).ToList();
        var otr = ss.Where(s => s.ad.StartsWith("balta_oturma")).Select(s => s.t).ToList();
        Kontrol(Yakin3(eld, new[] { 0.04f, 1.12f, 1.38f }) && Yakin3(otr, new[] { 1.99f }), $"B13 sesler (P4, yeni klipler; SES DINLENMEDI): balta_eldiven {string.Join(" ", eld.Select(x => F(x)))} (0.04, 1.12, 1.38), balta_oturma {string.Join(" ", otr.Select(x => F(x)))} (1.99)");
        // ---- B14 nefes istekleri: Al / Tut / Ver birer kez, Birak yok
        var nf = nefesler.Where(x => x.tur == "ana").ToList();
        bool Bir(SilahInceleme.NefesIstegi n, float a, float b) => nf.Count(x => x.n == n) == 1 && nf.Where(x => x.n == n).All(x => x.t >= a - 1e-3f && x.t <= b + 1e-3f);
        Kontrol(Bir(SilahInceleme.NefesIstegi.Al, 1.28f, 1.32f + 1f / fps) && Bir(SilahInceleme.NefesIstegi.Tut, 1.50f, 1.54f + 1f / fps) && Bir(SilahInceleme.NefesIstegi.Ver, 1.99f, 2.03f + 1f / fps) && nf.Count(x => x.n == SilahInceleme.NefesIstegi.Birak) == 0,
            $"B14 nefes istekleri (ana): {string.Join(" ", nf.Select(x => x.n + "@" + F(x.t, "F3")))} (Al 1.28-1.32, Tut 1.50-1.54, Ver 1.99-2.03 birer kez, Birak yok)");

        L($"OZET: bilek sol {F(inc.Max(r => r.bilekL), "F0")} sag {F(inc.Max(r => r.bilekR), "F0")}, sicrama {F(s1.sicrama, "F0")}, ust kol {F(abd, "F0")}, sag gecme {F(kavRmin.gecmeR)} (bosta {F(bostaGecmeR)}), sap cevirme bas-el {(basElMin != null ? F(basElMin.basEl) : "-")} cm, donus kare basi {F(cevKareBasi, "F1")}, ucus el {F(ucusEl, "F1")} cm, kamera {F(kam.kamera, "F1")} cm, kadraj {kadOk}/{kad.Count}, takla {F(taklaToplam, "F0")}, temas {F(gy1, "F1")} mm / {F(r1, "F1")} derece, emilim {(emT != null ? F(emT.tepki, "F1") : "-")} derece / {F(dipMm, "F1")} mm, bakis {F(bkTepe.bakis, "F3")}, bitis {F(fark)} mm");
    }
}
