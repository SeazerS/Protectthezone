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

// GECICI (sadece kopyada, ses kapali): balta vuruslarinda sol kol (17.12; kullanici: "vururken sol elin islevini arttir, gercekte o el o pozisyonda olmaz").
// Her aday icin uc vurus (hafif = sagdan, zincir = sagdan -> soldan, agir = ustten) kare kare cekilir (serit png, satir satir soldan saga),
// her kare: sol el kamera uzayinda, ekranda gorunen pay, sol kol eklem sicramasi, sol el/onkol derisi - balta ve - sag kol, sol bilek, dirsek.
// -svOut klasor [-svFps 60] [-svAralik 0.05] [-svSahne yol] [-svAday dosya: "@ad" yeni aday, "Alan=deger" ya da "Alan|t|konum|sap|agiz|dirsek[|sol]"]
public static class SolVurusTest
{
    static string cikti;
    static int kare, hata, hazirKare = int.MaxValue;
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static int fps = 60;
    static float aralik = 0.05f;
    static Balta balta;
    static BaltaKollari bk;
    static Transform kok;
    static FieldInfo fT, fDarbe, fIstek, fIstekZ;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F3}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static string F(float v, string f = "F2") => v.ToString(f, IC);
    static string V3(Vector3 v) => $"({F(v.x, "F3")}, {F(v.y, "F3")}, {F(v.z, "F3")})";
    static Vector3 V(string s) { var a = s.Split(',').Select(x => float.Parse(x.Trim(), IC)).ToArray(); return new Vector3(a[0], a[1], a[2]); }

    // ---- adaylar
    class Aday { public string ad; public List<string> satir = new List<string>(); }
    static readonly List<Aday> adaylar = new List<Aday>();
    static readonly Dictionary<string, object> varsayilan = new Dictionary<string, object>();

    public static void Run()
    {
        cikti = Arg("-svOut") ?? "E:/ptz_out/p11_12/sol_vurus";
        fps = int.TryParse(Arg("-svFps"), NumberStyles.Integer, IC, out int f0) && f0 >= 10 ? f0 : 60;
        aralik = float.TryParse(Arg("-svAralik"), NumberStyles.Float, IC, out float a0) && a0 > 0.005f ? a0 : 0.05f;
        Directory.CreateDirectory(cikti);
        string ad = Arg("-svAday");
        if (ad != null)
        {
            Aday s = null;
            foreach (var l0 in File.ReadAllLines(ad))
            {
                string l = l0.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                if (l.StartsWith("@")) { s = new Aday { ad = l.Substring(1).Trim() }; adaylar.Add(s); continue; }
                if (s == null) { s = new Aday { ad = "a" }; adaylar.Add(s); }
                s.satir.Add(l);
            }
        }
        if (adaylar.Count == 0) adaylar.Add(new Aday { ad = "kod" });
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-svSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        csv.AppendLine("aday,senaryo,saat,darbe,t,el_kam_x,el_kam_y,el_kam_z,el_ekranda,onkol_ekranda,balta_cm,sag_kol_cm,sicrama,sic_eklem,bilek,dirsek");
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Uygula(Aday a)
    {
        var tip = typeof(BaltaKollari);
        // once varsayilana don (yalniz degistirilen alanlar)
        foreach (var kv in varsayilan)
        {
            var f = tip.GetField(kv.Key, SO);
            f.SetValue(null, kv.Value is BaltaKollari.Anahtar[] d ? (object)d.ToArray() : kv.Value);
        }
        var diziler = new Dictionary<string, List<BaltaKollari.Anahtar>>();
        foreach (var l in a.satir)
        {
            if (l.Contains("|"))
            {
                var p = l.Split('|');
                if (!diziler.ContainsKey(p[0])) diziler[p[0]] = new List<BaltaKollari.Anahtar>();
                diziler[p[0]].Add(new BaltaKollari.Anahtar(float.Parse(p[1], IC), V(p[2]), V(p[3]), V(p[4]), V(p[5]), p.Length > 6 ? float.Parse(p[6], IC) : 0f));
                continue;
            }
            var q = l.Split('=');
            var fi = tip.GetField(q[0].Trim(), SO);
            if (fi == null || fi.IsInitOnly || fi.IsLiteral) { L($"UYARI alan yok / salt okunur: {q[0]}"); continue; }
            if (!varsayilan.ContainsKey(fi.Name)) varsayilan[fi.Name] = fi.GetValue(null);
            object v = fi.FieldType == typeof(float) ? (object)float.Parse(q[1], IC) : fi.FieldType == typeof(int) ? (object)int.Parse(q[1], IC) : fi.FieldType == typeof(Vector3) ? (object)V(q[1]) : null;
            if (v == null) { L($"UYARI tip desteklenmiyor: {q[0]}"); continue; }
            fi.SetValue(null, v);
        }
        foreach (var kv in diziler)
        {
            var fi = tip.GetField(kv.Key, SO);
            if (fi == null || fi.IsInitOnly || fi.FieldType != typeof(BaltaKollari.Anahtar[])) { L($"UYARI dizi alani yok / salt okunur: {kv.Key}"); continue; }
            if (!varsayilan.ContainsKey(fi.Name)) varsayilan[fi.Name] = ((BaltaKollari.Anahtar[])fi.GetValue(null))?.ToArray();
            fi.SetValue(null, kv.Value.ToArray());
        }
        L($"==== aday {a.ad}: {a.satir.Count} satir");
        foreach (var l in a.satir) L("    " + l);
    }

    // ---- akis
    static Transform Bul(string ad) => kok.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static Transform solUst, solAlt, solAltUc, solEl, solOrta, sagUst, sagAlt, sagEl;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = fps; return; }
            if (kare < 45) return;
            if (kare == 45) { Kur(); return; }
            if (kare < hazirKare) return;
            if (bk == null) { Hazirla(); return; }
            Senaryo();
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera; kanvas.worldCamera = cam; kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        gm.SilahiAnindaDegistir(4);
        hazirKare = kare + Mathf.RoundToInt(1.3f * fps);
        L($"kare hizi {fps}, cekim araligi {F(aralik, "F3")} sn, aday {adaylar.Count}");
    }

    static void Hazirla()
    {
        balta = SilahTemel.Eldeki as Balta;
        bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
        kok = SilahTemel.Eldeki.transform;
        fT = typeof(Balta).GetField("t", O); fDarbe = typeof(Balta).GetField("darbe", O);
        fIstek = typeof(Balta).GetField("istek", O); fIstekZ = typeof(Balta).GetField("istekZamani", O);
        solUst = Bul("upperarm_l"); solAlt = Bul("lowerarm_l"); solAltUc = Bul("lowerarm_l_end"); solEl = Bul("hand_l"); solOrta = Bul("middle_01_l");
        sagUst = Bul("upperarm_r"); sagAlt = Bul("lowerarm_r"); sagEl = Bul("hand_r");
        DeriHazirla();
        var kt = cam.transform;
        L($"kamera fov {F(cam.fieldOfView, "F1")}; omuz sol {V3(kt.InverseTransformPoint(solUst.position))} sag {V3(kt.InverseTransformPoint(sagUst.position))}; " +
          $"sol ust kol {F(Vector3.Distance(solUst.position, solAlt.position) * 100f, "F1")} cm, on kol {F(Vector3.Distance(solAlt.position, solEl.position) * 100f, "F1")} cm, " +
          $"sag ust kol {F(Vector3.Distance(sagUst.position, sagAlt.position) * 100f, "F1")} cm, on kol {F(Vector3.Distance(sagAlt.position, sagEl.position) * 100f, "F1")} cm");
        L($"bostada sol el kam {V3(kt.InverseTransformPoint(solEl.position))}, sol dirsek kam {V3(kt.InverseTransformPoint(solAlt.position))}, sag el kam {V3(kt.InverseTransformPoint(sagEl.position))}");
        var bv = baltaV.Select(v => v).ToArray();
        Vector3 mn = bv.Aggregate(Vector3.Min), mx = bv.Aggregate(Vector3.Max);
        L($"balta yerel kutu {V3(mn)} - {V3(mx)}; tutus (sag bilege gore) {V3(bk.sagTutusKonum)}");
        rt = new RenderTexture(1280, 720, 24); rtK = new RenderTexture(KG, KY, 0);
        Cek("bosta_tam", true);
        senIdx = -1;
        Sonraki();
    }

    // ---- senaryolar
    static readonly string[] senAd = { "hafif", "zincir", "agir" };
    static readonly float[] senSure = { 0.85f, 1.45f, 1.25f };
    static int senIdx, adayIdx, capSay, capN;
    static float senBas, vurBas, sonrakiCap;
    static bool tetik, ikinci, ucuncu;
    static Texture2D serit;
    class Ozet { public float enBalta = 99f, enSag = 99f, enSic, enSicR, enBilek; public string baltaAd = "-", sagAd = "-", sicAd = "-", sicRAd = "-", bilekAd = "-"; }
    static Ozet oz;
    static Quaternion[] onceki;

    static void Sonraki()
    {
        senIdx++;
        if (senIdx >= senAd.Length) { senIdx = 0; adayIdx++; }
        if (adayIdx >= adaylar.Count) { Bitir(); return; }
        if (senIdx == 0) Uygula(adaylar[adayIdx]);
        senBas = Time.time + 0.5f;
        tetik = false; ikinci = false; ucuncu = false; vurBas = -1f;
        capN = Mathf.FloorToInt(senSure[senIdx] / aralik + 1e-3f) + 1; capSay = 0; sonrakiCap = 0f;
        int satir = (capN + SUT - 1) / SUT;
        serit = new Texture2D(SUT * KG, satir * KY, TextureFormat.RGB24, false);
        var bos = Enumerable.Repeat(new Color32(20, 20, 20, 255), serit.width * serit.height).ToArray(); serit.SetPixels32(bos);
        oz = new Ozet(); onceki = null;
        L($"== {adaylar[adayIdx].ad} / {senAd[senIdx]}: {capN} cekim");
    }

    static void Istek(string ne)
    {
        fIstek.SetValue(balta, Enum.Parse(fIstek.FieldType, ne));
        fIstekZ.SetValue(balta, Time.time);
    }

    static void Senaryo()
    {
        if (Time.time < senBas) return;
        string sad = senAd[senIdx];
        if (!tetik) { tetik = true; Istek(sad == "agir" ? "Agir" : "Hafif"); return; }
        object darbe = fDarbe.GetValue(balta);
        float t = (float)fT.GetValue(balta);
        string dAd = darbe != null ? (string)darbe.GetType().GetField("ad").GetValue(darbe) : "-";
        if (vurBas < 0f) { if (darbe == null) return; vurBas = Time.time - t; }
        float saat = Time.time - vurBas;
        if (sad == "zincir" && !ikinci && dAd == "sagdan" && t >= 0.2f) { ikinci = true; Istek("Hafif"); }
        if (sad == "zincir" && ikinci && !ucuncu && dAd == "soldan" && t >= 0.2f) { ucuncu = true; Istek("Hafif"); }
        Olc(sad, saat, dAd, t);
        if (capSay < capN && saat >= sonrakiCap - 0.5f / fps)
        {
            Kucuk(capSay);
            L($"  c{capSay} saat {F(saat, "F3")} {dAd} t {F(t, "F3")}: sol el kam {V3(cam.transform.InverseTransformPoint(solEl.position))} ekranda %{F(sonEkran * 100f, "F0")} (onkol %{F(sonOnkol * 100f, "F0")}), " +
              $"balta {F(sonBalta, "F1")} cm, sag kol {F(sonSag, "F1")} cm, bilek {F(sonBilek, "F0")}, dirsek {F(sonDirsek, "F0")}");
            // -svTam "agir:6,hafif:1": o cekimler tam boy da kaydedilir
            string tam = Arg("-svTam");
            if (tam != null && tam.Split(',').Contains($"{sad}:{capSay}")) Cek($"{adaylar[adayIdx].ad}_{sad}_c{capSay}", true);
            capSay++; sonrakiCap = capSay * aralik;
        }
        if (saat >= senSure[senIdx] + 0.001f && capSay >= capN)
        {
            string ad = $"{adaylar[adayIdx].ad}_{sad}";
            File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), serit.EncodeToPNG());
            Object.Destroy(serit);
            L($"  OZET {ad}: sol el/onkol - balta en az {F(oz.enBalta, "F1")} cm ({oz.baltaAd}), - sag kol en az {F(oz.enSag, "F1")} cm ({oz.sagAd}), " +
              $"sol kol sicrama en cok {F(oz.enSic, "F1")} derece / kare ({oz.sicAd}; 30 fps kapisi {F(12f * 30f / fps, "F1")}), sag kol {F(oz.enSicR, "F1")} ({oz.sicRAd}), sol bilek en cok {F(oz.enBilek, "F0")} ({oz.bilekAd})");
            Sonraki();
        }
    }

    // ---- olcum
    static SkinnedMeshRenderer smr; static Vector3[] deriV; static BoneWeight[] deriBw; static Matrix4x4[] deriBp, kemikM;
    static int[] solElK, solOnkolK, sagK;
    static Vector3[] baltaV;
    static float sonEkran, sonOnkol, sonBalta, sonSag, sonBilek, sonDirsek;

    static void DeriHazirla()
    {
        smr = kok.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        var bw = smr.sharedMesh.boneWeights;
        string[] el = { "hand_", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        var e = new List<int>(); var o = new List<int>(); var r = new List<int>();
        for (int i = 0; i < bw.Length; i++)
        {
            var b = smr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f) continue;
            bool sol = b.name.EndsWith("_l") || b.name.EndsWith("_l_end") || b.name.EndsWith("_l.001");
            bool sag = b.name.EndsWith("_r") || b.name.EndsWith("_r_end") || b.name.EndsWith("_r.001");
            bool elMi = el.Any(x => b.name.StartsWith(x)), onkol = b.name.StartsWith("lowerarm_");
            if (sol && elMi) e.Add(i);
            else if (sol && onkol) o.Add(i);
            else if (sag && (elMi || onkol)) r.Add(i);
        }
        solElK = Seyrelt(e, 500); solOnkolK = Seyrelt(o, 300); sagK = Seyrelt(r, 700);
        deriV = smr.sharedMesh.vertices; deriBw = bw; deriBp = smr.sharedMesh.bindposes; kemikM = new Matrix4x4[smr.bones.Length];
        var l = new List<Vector3>();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) l.Add(bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(v)));
        }
        baltaV = Seyrelt(Enumerable.Range(0, l.Count).ToList(), 900).Select(i => l[i]).ToArray();
        L($"deri: sol el {e.Count} (seyrek {solElK.Length}), sol onkol {o.Count} ({solOnkolK.Length}), sag kol {r.Count} ({sagK.Length}); balta {l.Count} kose ({baltaV.Length})");
    }
    static int[] Seyrelt(List<int> l, int n) { int a = Mathf.Max(1, l.Count / n); return l.Where((x, i) => i % a == 0).ToArray(); }

    static Vector3 Deri(int i)
    {
        var w = deriBw[i]; var v = deriV[i];
        Vector3 p = kemikM[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
        if (w.weight1 > 0f) p += kemikM[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
        if (w.weight2 > 0f) p += kemikM[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
        if (w.weight3 > 0f) p += kemikM[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
        return p;
    }

    static float EnKisa(Vector3[] a, Vector3[] b)
    {
        float en = float.MaxValue;
        foreach (var x in a) foreach (var y in b) { float d = (x - y).sqrMagnitude; if (d < en) en = d; }
        return Mathf.Sqrt(en) * 100f;
    }

    static void Olc(string sad, float saat, string dAd, float t)
    {
        var bones = smr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        var el = solElK.Select(Deri).ToArray();
        var onk = solOnkolK.Select(Deri).ToArray();
        var sol = el.Concat(onk).ToArray();
        var sag = sagK.Select(Deri).ToArray();
        var bw = baltaV.Select(v => bk.balta.TransformPoint(v)).ToArray();
        sonBalta = EnKisa(sol, bw);
        sonSag = EnKisa(sol, sag);
        sonEkran = Ekranda(el); sonOnkol = Ekranda(onk);
        sonBilek = Vector3.Angle(solAltUc.position - solAlt.position, solOrta.position - solEl.position);
        sonDirsek = Vector3.Angle(solUst.position - solAlt.position, solAltUc.position - solAlt.position);
        var ek = new[] { solUst, solAlt, solEl, sagUst, sagAlt, sagEl };
        float sic = 0f, sicR = 0f; string sicAd = "-", sicRAd = "-";
        if (onceki != null) for (int i = 0; i < 6; i++)
        {
            float a = Quaternion.Angle(onceki[i], ek[i].localRotation);
            if (i < 3 && a > sic) { sic = a; sicAd = ek[i].name; }
            if (i >= 3 && a > sicR) { sicR = a; sicRAd = ek[i].name; }
        }
        onceki = ek.Select(x => x.localRotation).ToArray();
        if (sicR > oz.enSicR) { oz.enSicR = sicR; oz.sicRAd = $"{sicRAd} saat {F(saat, "F3")} {dAd} t {F(t, "F3")}"; }
        string an = $"saat {F(saat, "F3")} {dAd} t {F(t, "F3")}";
        if (sonBalta < oz.enBalta) { oz.enBalta = sonBalta; oz.baltaAd = an; }
        if (sonSag < oz.enSag) { oz.enSag = sonSag; oz.sagAd = an; }
        if (sic > oz.enSic) { oz.enSic = sic; oz.sicAd = $"{sicAd} {an}"; }
        if (sonBilek > oz.enBilek) { oz.enBilek = sonBilek; oz.bilekAd = an; }
        Vector3 k = cam.transform.InverseTransformPoint(solEl.position);
        csv.AppendLine(string.Join(",", adaylar[adayIdx].ad, sad, F(saat, "F3"), dAd, F(t, "F3"), F(k.x, "F3"), F(k.y, "F3"), F(k.z, "F3"), F(sonEkran), F(sonOnkol), F(sonBalta, "F1"), F(sonSag, "F1"), F(sic, "F1"), sicAd, F(sonBilek, "F0"), F(sonDirsek, "F0")));
    }

    static float Ekranda(Vector3[] p)
    {
        if (p.Length == 0) return 0f;
        cam.aspect = 16f / 9f;
        int n = 0;
        foreach (var w in p) { var q = cam.WorldToViewportPoint(w); if (q.z > 0f && q.x >= 0f && q.x <= 1f && q.y >= 0f && q.y <= 1f) n++; }
        return (float)n / p.Length;
    }

    // ---- cekim
    const int KG = 480, KY = 270, SUT = 5;
    static RenderTexture rt, rtK;

    static void Kucuk(int i)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        cam.Render();
        Graphics.Blit(rt, rtK);
        RenderTexture.active = rtK;
        int satir = serit.height / KY;
        int sx = (i % SUT) * KG, sy = (satir - 1 - i / SUT) * KY;
        serit.ReadPixels(new Rect(0, 0, KG, KY), sx, sy);
        serit.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
    }

    static void Cek(string ad, bool tam)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
        RenderTexture.active = null;
        cam.targetTexture = eski;
    }

    static void Bitir()
    {
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
