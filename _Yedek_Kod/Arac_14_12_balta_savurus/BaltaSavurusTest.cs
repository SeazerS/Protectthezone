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

// GECICI (sadece kopyada, ses kapali): balta saldirilarinda sol yumruk (14.12, Fable): uc savurus da sol alta iniyor, sap gard yumrugunun icinden geciyordu.
// Senaryolar: hafif (sagdan), zincir (sagdan -> soldan -> sagdan), agir (sag tik, ustten), savurus + bomba. Her kare: sol el derisi - balta derisi >= -0.3 cm,
// sol kol eklem sicramasi <= 12 derece (30 fps; kare hizina olcekli), savurus bitince sol el bostaki yerine <= 2 mm. -bsOut klasor [-bsFps 30|60|144]
public static class BaltaSavurusTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static int fps = 30;
    static float KS => 30f / fps;
    static int KareSay(float sn) => Mathf.Max(1, Mathf.RoundToInt(sn * fps));
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));
    static string F(float v, string f = "F2") => v.ToString(f, IC);

    public static void Run()
    {
        cikti = Arg("-bsOut") ?? "E:/ptz_out/p11_12/balta_savurus";
        fps = int.TryParse(Arg("-bsFps"), NumberStyles.Integer, IC, out int f0) && f0 >= 10 ? f0 : 30;
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        csv.AppendLine("tur,kare,gecme_l_cm,gecme_l_kemik,sicrama_l,sic_eklem,cekilme,el_l_kam_x,el_l_kam_y,el_l_kam_z,savuruyor,bomba");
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
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        BombaAtici.TestBasili = false;
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    // ---- balta orgusu balta uzayinda 1 cm izgara (isaretli uzaklik, +-2 cm; BaltaCevirTest ile ayni)
    static Vector3[] tL; static Vector3[] tNl; static Dictionary<long, List<int>> izg;
    const float GH = 0.01f;
    static long Anahtar(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000);

    static void BaltaHazirla()
    {
        var tl = new List<Vector3>(); var nl = new List<Vector3>();
        izg = new Dictionary<long, List<int>>();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var v = mf.sharedMesh.vertices; var tr = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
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
        L($"balta {tNl.Length} ucgen");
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

    // ---- sol el derisi (el + parmak koseleri)
    static SkinnedMeshRenderer deriSmr; static Vector3[] deriV; static BoneWeight[] deriBw; static Matrix4x4[] deriBp, kemikM;
    static int[] deriL; static string[] adL;
    static void DeriHazirla()
    {
        deriSmr = SilahTemel.Eldeki.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        if (deriSmr == null) { Kontrol(false, "kol derisi yok"); return; }
        var bw = deriSmr.sharedMesh.boneWeights;
        var l = new List<int>(); var al = new List<string>();
        string[] eller = { "hand_", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        for (int i = 0; i < bw.Length; i++)
        {
            var b = deriSmr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f || !eller.Any(e => b.name.StartsWith(e))) continue;
            if (b.name.EndsWith("_l") || b.name.EndsWith("_l_end")) { l.Add(i); al.Add(b.name); }
        }
        deriL = l.ToArray(); adL = al.ToArray();
        deriV = deriSmr.sharedMesh.vertices; deriBw = bw; deriBp = deriSmr.sharedMesh.bindposes; kemikM = new Matrix4x4[deriSmr.bones.Length];
        L($"sol el derisi {deriL.Length} kose");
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
    static float SolGecme(out string kemik)
    {
        var bones = deriSmr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        float en = 99f; kemik = "-";
        for (int k = 0; k < deriL.Length; k += 2) { float d = IsaretliUzaklik(Deri(deriL[k])) * 100f; if (d < en) { en = d; kemik = adL[k]; } }
        return en;
    }

    // ---- olcum
    static bool olc;
    static BaltaKollari bk;
    static Balta balta;
    static Transform[] solEklem;
    static Quaternion[] onceki;
    static Transform solEl;
    static string tur = "-";
    class Tur { public string ad; public float enGecme = 99f, enSic, enCekilme; public string gecmeAd = "-", sicAd = "-"; public int kareSay; }
    static readonly List<Tur> turlar = new List<Tur>();
    static Tur simdiki;
    static Vector3 bostaEl, bostaKam;
    static Quaternion bostaKamKok = Quaternion.identity;
    static float bostaGecme = 99f;

    static void Olc()
    {
        if (bk == null || simdiki == null) return;
        float sic = 0f; string sad = "-";
        // ilk karede onceki yok (Unity'de default(Quaternion) != default(Quaternion) dogru cikiyor, 180 derece okunuyordu)
        bool ilk = simdiki.kareSay == 0;
        for (int i = 0; i < solEklem.Length; i++)
        {
            if (solEklem[i] == null) continue;
            if (!ilk) { float a = Quaternion.Angle(onceki[i], solEklem[i].localRotation); if (a > sic) { sic = a; sad = solEklem[i].name; } }
            onceki[i] = solEklem[i].localRotation;
        }
        float g = SolGecme(out string gk);
        Vector3 elK = SilahTemel.Eldeki.transform.InverseTransformPoint(solEl.position);
        simdiki.kareSay++;
        if (g < simdiki.enGecme) { simdiki.enGecme = g; simdiki.gecmeAd = $"{gk} k{simdiki.kareSay}"; }
        if (sic > simdiki.enSic) { simdiki.enSic = sic; simdiki.sicAd = $"{sad} k{simdiki.kareSay}"; }
        simdiki.enCekilme = Mathf.Max(simdiki.enCekilme, bk.SolKacisAgirligi);
        csv.AppendLine(string.Join(",", tur, simdiki.kareSay, F(g), gk, F(sic, "F1"), sad, F(bk.SolKacisAgirligi, "F3"), F(elK.x, "F4"), F(elK.y, "F4"), F(elK.z, "F4"), balta != null && balta.Savuruyor ? "1" : "0", BombaAtici.Mesgul ? "1" : "0"));
    }

    static void Istek(string ne)
    {
        var fi = typeof(Balta).GetField("istek", O); var fz = typeof(Balta).GetField("istekZamani", O);
        fi.SetValue(balta, Enum.Parse(fi.FieldType, ne));
        fz.SetValue(balta, Time.time);
    }

    static void TurBasla(string ad)
    {
        tur = ad;
        onceki = new Quaternion[solEklem.Length];
        simdiki = new Tur { ad = ad };
        turlar.Add(simdiki);
        L($"==== {ad}");
    }

    // savurus bitip 1 sn gectikten sonra (sag kol da yerlesir): sol el bostaki yerinde mi
    static void TurBitir()
    {
        var t = simdiki;
        Vector3 elK = SilahTemel.Eldeki.transform.InverseTransformPoint(solEl.position);
        float fark = Vector3.Distance(elK, bostaEl) * 1000f;
        Kontrol(t.enGecme >= -0.3f, $"{t.ad} ({fps} fps): sol el derisi - balta en az {F(t.enGecme)} cm ({t.gecmeAd}; kapi >= -0.30)");
        Kontrol(t.enSic <= 12f * KS, $"{t.ad} ({fps} fps): sol kol eklem sicramasi en cok {F(t.enSic, "F1")} derece / kare ({t.sicAd}; kapi {F(12f * KS, "F1")})");
        // 16.12: gard kamera uzayinda kurulur; kapi kamera uzayinda. Kok uzayi (eski kapi) kosudan kosuya 0.5-2.3 mm oynuyor (kamera uzayi 0.01-0.17), bilgi
        float kamFark = Vector3.Distance(cam.transform.InverseTransformPoint(solEl.position), bostaKam) * 1000f;
        float kokAci = Quaternion.Angle(Quaternion.Inverse(SilahTemel.Eldeki.transform.rotation) * cam.transform.rotation, bostaKamKok);
        Kontrol(kamFark <= 2f, $"{t.ad} ({fps} fps): savurustan sonra sol el bostaki yerine kamera uzayinda {F(kamFark)} mm (kapi <= 2), cekilme en cok {F(t.enCekilme)}");
        L($"BILGI {t.ad}: silah koku uzayinda bostaki yerine {F(fark)} mm, kamera-silah koku acisi bostadan {F(kokAci, "F3")} derece");
        simdiki = null;
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        L($"kare hizi {fps} (kare basi sicrama esigi {F(12f * KS, "F1")})");
        Sonra(10, () => gm.SilahiAnindaDegistir(4));
        Sonra(KareSay(1.3f), () =>
        {
            balta = SilahTemel.Eldeki as Balta;
            bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
            var kok = SilahTemel.Eldeki.transform;
            solEklem = new[] { "upperarm_l", "lowerarm_l", "hand_l" }.Select(n => Bul(kok, n)).ToArray();
            solEl = Bul(kok, "hand_l");
            BaltaHazirla();
            DeriHazirla();
            bostaEl = SilahTemel.Eldeki.transform.InverseTransformPoint(solEl.position);
            bostaKam = cam.transform.InverseTransformPoint(solEl.position);
            bostaKamKok = Quaternion.Inverse(SilahTemel.Eldeki.transform.rotation) * cam.transform.rotation;
            bostaGecme = SolGecme(out string bg);
            L($"bostada sol el silah koku uzayinda (salinimdan bagimsiz) {bostaEl.ToString("F4")}, sol el derisi - balta {F(bostaGecme)} cm ({bg})");
            olc = true;
        });
        // hafif (sagdan)
        Sonra(5, () => { TurBasla("hafif"); Istek("Hafif"); });
        Sonra(KareSay(0.6f + 1.0f), TurBitir);
        // zincir: sagdan -> soldan -> sagdan (girdi anindan sonra tiklanir)
        Sonra(KareSay(0.3f), () => { TurBasla("zincir"); Istek("Hafif"); });
        Sonra(KareSay(0.22f), () => Istek("Hafif"));
        Sonra(KareSay(0.30f), () => Istek("Hafif"));
        Sonra(KareSay(0.6f + 1.0f), TurBitir);
        // agir (sag tik, ustten)
        Sonra(KareSay(0.3f), () => { TurBasla("agir"); Istek("Agir"); });
        Sonra(KareSay(1.0f + 1.0f), TurBitir);
        // savurus + bomba: savurus basladiktan 0.08 sn sonra bomba (T basili), 0.4 sn sonra birakilir
        Sonra(KareSay(0.3f), () =>
        {
            Kaynaklar.Ayarla(Kaynaklar.Bomba, Mathf.Max(1, Kaynaklar.Al(Kaynaklar.Bomba)));
            TurBasla("bomba"); Istek("Hafif");
        });
        Sonra(KareSay(0.08f), () =>
        {
            BombaAtici.TestBasili = true;
            var ba = BombaAtici.Instance;
            if (ba != null) typeof(BombaAtici).GetMethod("Baslat", O).Invoke(ba, null);
            L($"bomba basladi: Mesgul {BombaAtici.Mesgul}");
        });
        Sonra(KareSay(0.4f), () => { BombaAtici.TestBasili = false; });
        Sonra(KareSay(3.0f), () => { L($"bomba bitti: Mesgul {BombaAtici.Mesgul}"); TurBitir(); });
    }
}
