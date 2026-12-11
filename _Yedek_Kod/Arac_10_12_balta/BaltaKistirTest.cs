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

// GECICI (kopyada, sessiz): 10.12 balta incelemesi - baş parmak yakın yüzde, işaret arka yüzde ağzı kıstırır, üstten alta kayar, bırakır,
// sürter, garda döner; balta bekleme pozuna iner (2.6 sn). Fable kapıları her karede (30 fps): uç yastıkları bıçak yüzüne 0-0.5 cm, batma
// <= 0.3 cm, uçlar karşı yüzlerde ve kenar aralarında; temas %10 -> %90 tekdüze; sol bilek <= 45, parmak boğumları 0-100, karede eklem
// sıçraması <= 12; kayma karelerinin >= %70'inde baş parmak ucu + ağız görüşte; bitişte bekleme pozuna <= 2 mm ve son 0.2 sn'de karede
// <= 2 mm; sesler. -bkOut <klasor> [-bkTarama aci;aci;...] (KistirAvucAci taraması: her açıda bir inceleme, kare yalnız ilkinde)
public static class BaltaKistirTest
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

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));
    static string F(float v, string f = "F2") => v.ToString(f, IC);

    public static void Run()
    {
        cikti = Arg("-bkOut") ?? "E:/ptz_out/p10_12b/balta_kistir";
        // kontrol vakası (Fable): -bkYastik -0.003 -> yastık bilerek 1 cm içeri gömülür; bağımsız deri ölçümü (baş / işaret ucu derisi - balta) ~1 cm göstermeli
        string kyas = Arg("-bkYastik");
        if (kyas != null) BaltaKollari.KistirYastik = float.Parse(kyas, IC);
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        csv.AppendLine("tur,t,w,s,bas_cm,isaret_cm,bas_taraf,isaret_taraf,arada,bilek,parmak_max,sicrama,bas_gorus,kenar_gorus");
        // sesler inceleme olayından (havuzdaki kaynak eski klibi tutuyordu)
        SilahInceleme.SesOlayi += (ad, zt) =>
        {
            if (ad == "balta_suzme" && !suzmeSesi) { suzmeSesi = true; suzmeT = zt; }
            if (ad.StartsWith("balta_savur") && zt > 1.9f && !savurSesi) { savurSesi = true; savurT = zt; }
        };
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
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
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

    static void Yakin(string ad, Vector3 hedef, Vector3 bakisYonu, float uzak = 0.25f)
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

    // ---- balta örgüsü: uç kemiğinin en yakın yüzeye uzaklığı (dünya, m)
    static readonly List<Vector3[]> baltaUcgen = new List<Vector3[]>();
    static void BaltaAgi(BaltaKollari bk)
    {
        baltaUcgen.Clear();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < t.Length; i += 3) baltaUcgen.Add(new[] { m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]) });
        }
    }
    // balta yerinde duruyor ama kök kayabilir: üçgenler her karede baltanın o anki dönüşüne göre
    static Matrix4x4 agBas;
    static float YuzeyUzakligi(BaltaKollari bk, Vector3 p)
    {
        var m = bk.balta.localToWorldMatrix * agBas.inverse;
        float en = float.MaxValue;
        foreach (var u in baltaUcgen)
        {
            Vector3 q = NoktaUcgen(p, m.MultiplyPoint3x4(u[0]), m.MultiplyPoint3x4(u[1]), m.MultiplyPoint3x4(u[2]));
            en = Mathf.Min(en, (q - p).sqrMagnitude);
        }
        return Mathf.Sqrt(en);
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

    static readonly Vector3[] YeniParmak = { new Vector3(55f, 65f, 60f), new Vector3(65f, 75f, 70f), new Vector3(70f, 80f, 75f) };
    static readonly Vector3[] EskiParmak = { new Vector3(35f, 45f, 25f), new Vector3(40f, 50f, 30f), new Vector3(45f, 50f, 30f) };
    static float enGecme = 99f, gecmeT = -1f; static string gecmeAd = "-";
    static SkinnedMeshRenderer deriSmr; static int[] deriSecili, deriTemas; static string[] deriAd; static Mesh deriPisir;
    static float temasEn = 99f;
    static Vector3[] deriV; static BoneWeight[] deriBw; static Matrix4x4[] deriBp, kemikM;
    static Vector3[] tL; static Vector3[] tNl; static Dictionary<long, List<int>> izg;
    const float GH = 0.01f;
    static long Anahtar(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000);

    // kolların derisi: baskın kemiği orta / yüzük / serçe (sol) olan köşeler; balta üçgenleri balta uzayında 1 cm ızgarada
    static void DeriHazirla()
    {
        deriSmr = SilahTemel.Eldeki.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        if (deriSmr == null) { L("UYARI: kol derisi yok"); return; }
        var bw = deriSmr.sharedMesh.boneWeights;
        var l = new List<int>(); var ad = new List<string>(); var tm = new List<int>();
        for (int i = 0; i < bw.Length; i++)
        {
            var b = deriSmr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f) continue;
            // ölçüm doğrulaması: baş / işaret ucu derisi bıçağa değmeli
            if ((b.name.StartsWith("thumb_03") || b.name.StartsWith("index_03")) && b.name.Contains("_l")) tm.Add(i);
            if (b.name.StartsWith("middle_") || b.name.StartsWith("ring_") || b.name.StartsWith("pinky_")) { if (b.name.EndsWith("_l") || b.name.EndsWith("_l_end")) { l.Add(i); ad.Add(b.name); } }
        }
        deriSecili = l.ToArray(); deriAd = ad.ToArray(); deriTemas = tm.ToArray();
        deriV = deriSmr.sharedMesh.vertices; deriBw = bw; deriBp = deriSmr.sharedMesh.bindposes; kemikM = new Matrix4x4[deriSmr.bones.Length];
        deriPisir = new Mesh();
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
        L($"orta / yuzuk / serce derisi {deriSecili.Length} kose, balta {tNl.Length} ucgen (olcek {bk.balta.lossyScale.ToString("F3")})");
        // kontrol vakası (Fable): sapın yüzeyinden 1 cm içeri / dışarı nokta: ölçü ~ -1.0 / +1.0 cm göstermeli (işaretli mi)
        int enIyi = -1; float enD = float.MaxValue;
        for (int i = 0; i < tNl.Length; i++)
        {
            Vector3 c = (tL[i * 3] + tL[i * 3 + 1] + tL[i * 3 + 2]) / 3f;
            float dd = (c - new Vector3(0f, 0.06f, 0f)).sqrMagnitude;
            if (dd < enD) { enD = dd; enIyi = i; }
        }
        if (enIyi >= 0)
        {
            Vector3 c = (tL[enIyi * 3] + tL[enIyi * 3 + 1] + tL[enIyi * 3 + 2]) / 3f, n = tNl[enIyi];
            float ic = IsaretliUzaklik(bk.balta.TransformPoint(c - n * 0.01f)), dis = IsaretliUzaklik(bk.balta.TransformPoint(c + n * 0.01f));
            L($"KONTROL olcu isaretli mi: sap yuzeyinin 1 cm icindeki nokta {F(ic * 100f)} cm, 1 cm disindaki {F(dis * 100f)} cm (beklenen ~ -1.0 / +1.0)");
            Kontrol(ic < -0.007f && dis > 0.007f, $"kontrol vakasi: icerideki nokta eksi ({F(ic * 100f)}), disaridaki arti ({F(dis * 100f)})");
        }
    }

    // balta uzayında işaretli uzaklık (- = içinde; 2 cm ötesi 0.02)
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
        return Mathf.Sqrt(en) * (Vector3.Dot(p - enQ, tNl[enId]) < -1e-5f ? -1f : 1f);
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

    static void Gecme(float t)
    {
        if (deriSmr == null || deriSecili == null) return;
        // deri: kemik matrisi x bağlama pozu, ağırlıklı (BakeMesh bu kolda ölçeği yanlış veriyordu)
        var bones = deriSmr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        for (int k = 0; k < deriSecili.Length; k += 2)
        {
            float dd = IsaretliUzaklik(Deri(deriSecili[k]));
            if (dd < enGecme) { enGecme = dd; gecmeAd = deriAd[k]; gecmeT = t; }
        }
        if (bk.KistirAgirligi > 0.999f)
            foreach (int i in deriTemas) temasEn = Mathf.Min(temasEn, Mathf.Abs(IsaretliUzaklik(Deri(i))));
    }

    static float BilekAcisi(Transform kok)
    {
        Transform alt = Bul(kok, "lowerarm_l"), el = Bul(kok, "hand_l"), orta = Bul(kok, "middle_01_l");
        if (alt == null || el == null || orta == null) return 0f;
        return Vector3.Angle((el.position - alt.position).normalized, (orta.position - el.position).normalized);
    }

    // ---- ölçüm
    static bool olc;
    static BaltaKollari bk;
    static Transform[] eklemler;
    static Quaternion[] oncekiDonus;
    static Transform[][] parmakZ;
    class Kayit { public float t, w, s, bas, isr, bilek, parmakMax, sicrama, burulma; public int basTaraf, isrTaraf; public bool arada, basGorus, kenarGorus; public Vector3 balta; public string sicAd; }
    static string sicAd = "";
    static readonly List<Kayit> kayit = new List<Kayit>();
    static string tur = "0";
    static bool suzmeSesi, savurSesi; static float suzmeT = -1f, savurT = -1f;

    static void Olc()
    {
        if (bk == null) return;
        bool sur = SilahInceleme.Suruyor;
        if (!sur && kayit.Count == 0) return;
        var r = new Kayit { t = sur ? SilahInceleme.Instance.Zaman : -1f, w = bk.KistirAgirligi, s = bk.KenarKonumu, balta = bk.balta.position };
        // eklem sıçraması: sol kol + parmaklar
        float sic = 0f;
        for (int i = 0; i < eklemler.Length; i++)
        {
            if (eklemler[i] == null) continue;
            if (oncekiDonus[i] != default(Quaternion)) { float a0 = Quaternion.Angle(oncekiDonus[i], eklemler[i].localRotation); if (a0 > sic) { sic = a0; sicAd = eklemler[i].name; } }
            oncekiDonus[i] = eklemler[i].localRotation;
        }
        r.sicrama = kayit.Count == 0 ? 0f : sic; r.sicAd = sicAd; sicAd = "";
        r.bilek = BilekAcisi(SilahTemel.Eldeki.transform); r.burulma = bk.SolBurulma;
        float pm = 0f;
        foreach (var z in parmakZ)
            for (int j = 1; j <= 3; j++) pm = Mathf.Max(pm, Vector3.Angle(z[j].position - z[j - 1].position, z[j + 1].position - z[j].position));
        r.parmakMax = pm;
        if (SilahInceleme.Suruyor) Gecme(r.t);
        if (r.w > 0.999f)
        {
            Vector3 bu = bk.BasUcu.position, iu = bk.IsaretUcu.position, E = bk.SonKenarNoktasi;
            r.bas = YuzeyUzakligi(bk, bu) - BaltaKollari.KistirYastik;
            r.isr = YuzeyUzakligi(bk, iu) - BaltaKollari.KistirYastik;
            Vector3 n = bk.balta.right;
            Vector3 orta = E - bk.balta.forward * BaltaKollari.KistirDerinlik;
            r.basTaraf = Vector3.Dot(bu - orta, n) >= 0f ? 1 : -1;
            r.isrTaraf = Vector3.Dot(iu - orta, n) >= 0f ? 1 : -1;
            Vector3 c = iu - bu;
            float k = Vector3.Dot(orta - bu, c) / Mathf.Max(1e-8f, c.sqrMagnitude);
            r.arada = k > 0f && k < 1f;
            Vector3 vb = cam.WorldToViewportPoint(bu), ve = cam.WorldToViewportPoint(E);
            r.basGorus = vb.z > 0f && vb.x > 0.02f && vb.x < 0.98f && vb.y > 0.02f && vb.y < 0.98f;
            r.kenarGorus = ve.z > 0f && ve.x > 0.02f && ve.x < 0.98f && ve.y > 0.02f && ve.y < 0.98f;
        }
        kayit.Add(r);
        csv.AppendLine(string.Join(",", tur, F(r.t, "F3"), F(r.w, "F3"), F(r.s, "F3"), F(r.bas * 100f), F(r.isr * 100f), r.basTaraf, r.isrTaraf, r.arada ? 1 : 0, F(r.bilek, "F1"), F(r.parmakMax, "F1"), F(r.sicrama, "F1"), r.basGorus ? 1 : 0, r.kenarGorus ? 1 : 0));
    }

    // 10.12 akşam poz adayları (kamera uzayı): g = sag el kavrayisi, s = sap yonu, yaw = agzin kameraya donusu, dirsek = sol dirsek kutbu, u / a = kayma araligi
    class Poz
    {
        public string ad; public Vector3 g, s, dirsek; public float yaw, u, a, erisim = 0.85f;
        public void Uygula()
        {
            BaltaKollari.IlkKonum = g; BaltaKollari.IlkSap = s; BaltaKollari.KameraDonus = yaw;
            BaltaKollari.KistirDirsek = dirsek; BaltaKollari.KistirUst = u; BaltaKollari.KistirAlt = a; BaltaKollari.KistirErisim = erisim;
        }
    }
    static readonly Vector3 DirsekVars = new Vector3(-1f, -1f, 0f), DirsekAlt = new Vector3(-0.6f, -1f, 0.3f);
    static readonly Poz[] pozlar =
    {
        new Poz { ad = "P0", g = new Vector3(0.12f, -0.16f, 0.50f), s = new Vector3(-0.35f, 0.90f, 0.25f), yaw = -45f, dirsek = DirsekVars, u = 0.08f, a = 0.92f },
        new Poz { ad = "P1", g = new Vector3(0.20f, -0.20f, 0.42f), s = new Vector3(-0.30f, 0.92f, 0.20f), yaw = -30f, dirsek = DirsekVars, u = 0.12f, a = 0.88f },
        new Poz { ad = "P2", g = new Vector3(0.22f, -0.22f, 0.40f), s = new Vector3(-0.25f, 0.94f, 0.15f), yaw = -15f, dirsek = DirsekAlt, u = 0.12f, a = 0.88f },
        new Poz { ad = "P3", g = new Vector3(0.16f, -0.18f, 0.44f), s = new Vector3(-0.45f, 0.86f, 0.20f), yaw = -35f, dirsek = DirsekAlt, u = 0.12f, a = 0.88f },
        new Poz { ad = "P4", g = new Vector3(0.24f, -0.20f, 0.40f), s = new Vector3(-0.55f, 0.80f, 0.15f), yaw = -20f, dirsek = DirsekAlt, u = 0.12f, a = 0.88f },
        new Poz { ad = "P5", g = new Vector3(0.18f, -0.26f, 0.42f), s = new Vector3(-0.20f, 0.95f, 0.20f), yaw = -50f, dirsek = DirsekAlt, u = 0.12f, a = 0.88f },
    };

    // "G:gx,gy,gz,sx,sy,sz,yaw,px,py,pz,u,a" (kamera uzayi)
    static Poz PozCoz(string spec, int sira)
    {
        var v = spec.Substring(2).Split(',').Select(x => float.Parse(x, IC)).ToArray();
        return new Poz { ad = "G" + sira, g = new Vector3(v[0], v[1], v[2]), s = new Vector3(v[3], v[4], v[5]), yaw = v[6], dirsek = new Vector3(v[7], v[8], v[9]), u = v[10], a = v[11], erisim = v.Length > 12 ? v[12] : 0.85f };
    }

    static void Baslangic()
    {
        var kok = SilahTemel.Eldeki.transform;
        eklemler = new[] { "upperarm_l", "lowerarm_l", "hand_l" }.Select(n => Bul(kok, n))
            .Concat(new[] { "thumb", "index", "middle", "ring", "pinky" }.SelectMany(f => new[] { f + "_01_l", f + "_02_l", f + "_03_l" }).Select(n => Bul(kok, n))).ToArray();
        parmakZ = new[] { "thumb", "index" }.Select(f => new[] { Bul(kok, "hand_l"), Bul(kok, f + "_01_l"), Bul(kok, f + "_02_l"), Bul(kok, f + "_03_l"), Bul(kok, f + "_03_l_end") }).ToArray();
        BaltaAgi(bk);
        agBas = bk.balta.localToWorldMatrix;
        L($"balta orgusu {baltaUcgen.Count} ucgen, bicak kalinligi {F(bk.BicakKalinligi * 1000f, "F1")} mm, uclar {(bk.BasUcu != null ? "var" : "YOK")}");
        DeriHazirla();
    }

    static string KamV(Vector3 dunya) => cam.transform.InverseTransformPoint(dunya).ToString("F3");

    static void PozlariKur(string[] adlar)
    {
        Sonra(10, () =>
        {
            gm.SilahiAnindaDegistir(4);
            // saat sabit ve gunduz (adaylar ayni isikta karsilastirilsin)
            var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
            if (gun != null)
            {
                gun.saatDursun = true;
                var f = typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (f != null) f.SetValue(gun, 12f);
            }
        });
        for (int i = 0; i < adlar.Length; i++)
        {
            var poz = adlar[i].StartsWith("G:") ? PozCoz(adlar[i], i) : pozlar.First(x => x.ad == adlar[i]); int ix = i;
            Sonra(ix == 0 ? 40 : 30, () =>
            {
                poz.Uygula();
                BaltaKollari.KistirAvucAci = 0f; BaltaKollari.KistirParmak = YeniParmak;
                tur = poz.ad;
                bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
                if (ix == 0) Baslangic();
                bk.KistirKur();
                oncekiDonus = new Quaternion[eklemler.Length];
                kayit.Clear(); suzmeSesi = savurSesi = false; enGecme = 99f; gecmeAd = "-"; gecmeT = -1f; temasEn = 99f;
                L($"==== POZ {poz.ad}: kavrayis {poz.g.ToString("F2")}, sap {poz.s.ToString("F2")}, donus {poz.yaw:F0}, dirsek {poz.dirsek.ToString("F1")}, kayma {poz.u:F2}-{poz.a:F2}, erisim {poz.erisim:F2}");
                Kontrol(SilahInceleme.Instance.Baslat(), "balta incelemesi basladi");
                olc = true;
            });
            float[] anlar = { 0.7f, 0.88f, 1.15f, 1.44f, 1.85f };
            float onceki = 0f;
            foreach (float an in anlar)
            {
                float bekle = an - onceki; onceki = an; float ann = an;
                Sonra(Mathf.RoundToInt(bekle * 30f), () =>
                {
                    Cek($"p_{poz.ad}_{ann:0.00}".Replace('.', '_').Replace(',', '_'));
                    var kok = SilahTemel.Eldeki.transform;
                    L($"   {poz.ad} t {ann:F2}: kenar {KamV(bk.SonKenarNoktasi)} sol omuz {KamV(Bul(kok, "upperarm_l").position)} dirsek {KamV(Bul(kok, "lowerarm_l").position)} el {KamV(Bul(kok, "hand_l").position)} sol bilek {BilekAcisi(kok):F0}");
                });
            }
            Sonra(Mathf.RoundToInt((2.75f - onceki) * 30f), () => Degerlendir());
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
        var ham = Arg("-bkPoz") ?? ""; var pozAdlari = (ham.Contains("G:") ? ham.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries) : ham.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        if (pozAdlari.Length > 0) { PozlariKur(pozAdlari); return; }
        // takim: "avuc" ya da "avuc/donus" (KameraDonus)
        var takimlar = (Arg("-bkTarama") ?? F(BaltaKollari.KistirAvucAci, "F1")).Split(';').ToList();
        var acilar = takimlar.Select(x => float.Parse(x.Split('/')[0], IC)).ToList();
        var donusler = takimlar.Select(x => x.Contains("/") ? float.Parse(x.Split('/')[1], IC) : BaltaKollari.KameraDonus).ToList();
        var parmaklar = takimlar.Select(x => x.Split('/').Length > 2 ? int.Parse(x.Split('/')[2]) : 1).ToList();
        Sonra(10, () => gm.SilahiAnindaDegistir(4));
        for (int ai = 0; ai < acilar.Count; ai++)
        {
            int a = ai; float aci = acilar[ai], donus = donusler[ai]; int pk = parmaklar[ai];
            Sonra(a == 0 ? 40 : 30, () =>
            {
                BaltaKollari.KistirAvucAci = aci; BaltaKollari.KameraDonus = donus;
                BaltaKollari.KistirParmak = pk == 1 ? YeniParmak : EskiParmak;
                tur = F(aci, "F0") + "/" + F(donus, "F0") + "/" + pk;
                bk = SilahTemel.Eldeki.GetComponent<BaltaKollari>();
                if (a == 0)
                {
                    var kok = SilahTemel.Eldeki.transform;
                    eklemler = new[] { "upperarm_l", "lowerarm_l", "hand_l" }.Select(n => Bul(kok, n))
                        .Concat(new[] { "thumb", "index", "middle", "ring", "pinky" }.SelectMany(f => new[] { f + "_01_l", f + "_02_l", f + "_03_l" }).Select(n => Bul(kok, n))).ToArray();
                    parmakZ = new[] { "thumb", "index" }.Select(f => new[] { Bul(kok, "hand_l"), Bul(kok, f + "_01_l"), Bul(kok, f + "_02_l"), Bul(kok, f + "_03_l"), Bul(kok, f + "_03_l_end") }).ToArray();
                    BaltaAgi(bk);
                    agBas = bk.balta.localToWorldMatrix;
                    L($"balta orgusu {baltaUcgen.Count} ucgen, bicak kalinligi {F(bk.BicakKalinligi * 1000f, "F1")} mm, uclar {(bk.BasUcu != null ? "var" : "YOK")}");
                }
                bk.KistirKur();
                if (a == 0) DeriHazirla();
                oncekiDonus = new Quaternion[eklemler.Length];
                kayit.Clear(); suzmeSesi = savurSesi = false; enGecme = 99f; gecmeAd = "-"; gecmeT = -1f; temasEn = 99f;
                L($"==== avuc acisi {F(aci, "F0")}, balta kameraya {F(donus, "F0")} derece, parmaklar {(pk == 1 ? "kademeli kivrik (orta 55-65, yuzuk 65-75, serce 70-80)" : "eski yari acik (35-50)")}");
                Kontrol(bk != null && SilahInceleme.Instance.Baslat(), "balta incelemesi basladi");
                olc = true;
            });
            if (a == 0)
            {
                // kareler (inceleme saatiyle): geliş, kıstırma, kayma ortası, alt uç, sürtme, dönüş, iniş; kayma ortasında yandan yakın
                float[] anlar = { 0.7f, 0.88f, 1.15f, 1.44f, 1.56f, 1.85f, 2.3f };
                float onceki = 0f;
                foreach (float an in anlar)
                {
                    float bekle = an - onceki; onceki = an;
                    float ann = an;
                    Sonra(Mathf.RoundToInt(bekle * 30f), () =>
                    {
                        string ad = $"balta_{ann:0.00}".Replace('.', '_').Replace(',', '_');
                        Cek(ad);
                        if (Mathf.Abs(ann - 1.15f) < 0.01f)
                        {
                            Yakin("yakin_" + ad, bk.SonKenarNoktasi, (bk.SonKenarNoktasi - cam.transform.position).normalized, 0.24f);
                            Yakin("yan_" + ad, bk.SonKenarNoktasi, -bk.balta.forward, 0.22f);
                        }
                    });
                }
                Sonra(Mathf.RoundToInt((2.75f - onceki) * 30f), () => Degerlendir());
            }
            else Sonra(Mathf.RoundToInt(2.75f * 30f), () => Degerlendir());
        }
        // iptal (eski balta_suzme / incele25 denetimi): kaymanın ortasında iptal -> kol sıçramadan, 0.5 sn içinde bekleme pozunda
        Sonra(30, () =>
        {
            kayit.Clear(); oncekiDonus = new Quaternion[eklemler.Length]; tur = "iptal";
            BaltaKollari.KistirParmak = YeniParmak; bk.KistirKur();
            L("==== iptal (1.10 sn)");
            Kontrol(SilahInceleme.Instance.Baslat(), "iptal turu basladi");
            olc = true;
        });
        Sonra(33, () => { SilahInceleme.Instance.Iptal(); iptalKare = kayit.Count; iptalT = kayit.Count > 0 ? kayit.Last().t : -1f; });
        Sonra(23, () =>
        {
            olc = false;
            var sonra = kayit.Skip(Mathf.Max(1, iptalKare)).ToList();
            float sic = sonra.Count > 0 ? sonra.Max(r => r.sicrama) : 99f;
            string sad = sonra.Count > 0 ? sonra.OrderByDescending(r => r.sicrama).First().sicAd : "-";
            float fark = Vector3.Distance(bk.SonPoz.konum, BaltaKollari.PozAl(BaltaKollari.Bosta).konum) * 1000f;
            float ib = sonra.Count > 0 ? sonra.Max(r => r.bilek) : 99f;
            L($"BILGI iptalde sol bilek en cok {F(ib, "F1")} derece");
            Kontrol(!SilahInceleme.Suruyor && bk.KistirAgirligi <= 0.01f && fark <= 2f && sic <= 12f && ib <= 45f,
                $"iptal {F(iptalT)} sn: 0.77 sn sonra inceleme bitti {!SilahInceleme.Suruyor}, kistirma {F(bk.KistirAgirligi)}, bekleme pozuna {F(fark)} mm, karede en buyuk eklem sicramasi {F(sic, "F1")} derece ({sad})");
        });
    }
    static int iptalKare; static float iptalT;

    static void Degerlendir()
    {
        olc = false;
        var inc = kayit.Where(r => r.t >= 0f).ToList();
        var kis = inc.Where(r => r.w > 0.999f && r.t >= BaltaKollari.KistirBas && r.t <= BaltaKollari.KistirSon).ToList();
        Kontrol(!SilahInceleme.Suruyor && inc.Count > 0 && Mathf.Abs(inc.Last().t - BaltaKollari.IncelemeSuresi) < 0.07f, $"inceleme {F(inc.Count > 0 ? inc.Last().t : -1f)} sn'de bitti ({F(BaltaKollari.IncelemeSuresi)})");
        if (kis.Count == 0) { Kontrol(false, "kistirma karesi yok"); return; }
        float basMin = kis.Min(r => r.bas), basMax = kis.Max(r => r.bas), isrMin = kis.Min(r => r.isr), isrMax = kis.Max(r => r.isr);
        Kontrol(basMin >= -0.003f && basMax <= 0.005f && isrMin >= -0.003f && isrMax <= 0.005f,
            $"yastiklar bicak yuzune: bas {F(basMin * 100f)}..{F(basMax * 100f)} cm, isaret {F(isrMin * 100f)}..{F(isrMax * 100f)} cm (kapi 0..0.5, batma <= 0.3; {kis.Count} kare)");
        int karsi = kis.Count(r => r.basTaraf != r.isrTaraf), arada = kis.Count(r => r.arada);
        Kontrol(karsi == kis.Count && arada == kis.Count, $"bas ve isaret karsi yuzlerde {karsi}/{kis.Count}, kenar aralarinda {arada}/{kis.Count}");
        bool tekduze = true;
        for (int i = 1; i < kis.Count; i++) if (kis[i].s < kis[i - 1].s - 1e-4f) tekduze = false;
        Kontrol(tekduze && kis.First().s <= 0.10f && kis.Last().s >= 0.90f, $"temas ustten alta tekduze: {F(kis.First().s, "F3")} -> {F(kis.Last().s, "F3")}");
        float bilek = inc.Max(r => r.bilek), pm = inc.Max(r => r.parmakMax), sic = inc.Skip(1).Max(r => r.sicrama);
        var bk1 = inc.OrderByDescending(r => r.bilek).First();
        Kontrol(bilek <= 45f, $"sol bilek en cok {F(bilek, "F1")} derece (t {F(bk1.t)}; kapi <= 45); bostada {F(inc.First().bilek, "F1")}");
        Kontrol(pm <= 100f, $"bas / isaret bogumlari en cok {F(pm, "F1")} derece (kapi 0-100)");
        L($"BILGI olcum dogrulamasi: kistirmada bas / isaret ucu derisinin baltaya en yakini {F(temasEn * 100f)} cm (temas beklenir, ~0)");
        Kontrol(temasEn < 0.004f && enGecme >= -0.003f, $"orta / yuzuk / serce derisi - balta (agiz, bas, sap) en kisa {F(enGecme * 100f, "F3")} cm ({gecmeAd}, t {F(gecmeT)}; kapi: gecme <= 0.3 cm, her karede)");
        var s1 = inc.Skip(1).OrderByDescending(r => r.sicrama).First();
        {
            bool tekduze0 = true;
            for (int i = 1; i < kis.Count; i++) if (kis[i].s < kis[i - 1].s - 1e-4f) tekduze0 = false;
            int gor0 = kis.Count(r => r.basGorus && r.kenarGorus);
            L($"OZET {tur}: burulma {F(inc.Max(r => Mathf.Abs(r.burulma)), "F0")} bilek {F(inc.Max(r => r.bilek), "F0")} sicrama {F(inc.Skip(1).Max(r => r.sicrama), "F0")} ({s1.sicAd}) gecme {F(enGecme * 100f)} cm gorus {gor0}/{kis.Count} tekduze {tekduze0} yastik {F(kis.Min(r => Mathf.Min(r.bas, r.isr)) * 100f)}..{F(kis.Max(r => Mathf.Max(r.bas, r.isr)) * 100f)} cm");
        }
        Kontrol(sic <= 12f, $"karede en buyuk eklem sicramasi {F(sic, "F1")} derece ({s1.sicAd}, t {F(s1.t)}; kapi <= 12)");
        int gor = kis.Count(r => r.basGorus && r.kenarGorus);
        Kontrol(gor >= 0.7f * kis.Count, $"kaymada bas ucu + agiz goruste {gor}/{kis.Count} (kapi >= %70)");
        // bitiş: bekleme pozu ve son 0.2 sn'de karede kayma
        var son = kayit.Where(r => r.t < 0f).ToList();
        var bosta = BaltaKollari.PozAl(BaltaKollari.Bosta);
        float fark = Vector3.Distance(bk.SonPoz.konum, bosta.konum) * 1000f;
        // hız sürekliliği: son 0.15 sn'de karedeki kayma azalarak biter, son karede <= 1.5 mm (sert duruş yok)
        var sonInc = inc.Where(r => r.t >= BaltaKollari.IncelemeSuresi - 0.15f).ToList();
        var kay = new List<float>();
        for (int i = 1; i < sonInc.Count; i++) kay.Add(Vector3.Distance(sonInc[i].balta, sonInc[i - 1].balta) * 1000f);
        bool azalan = true;
        for (int i = 1; i < kay.Count; i++) if (kay[i] > kay[i - 1] + 0.2f) azalan = false;
        float sonK = kay.Count > 0 ? kay.Last() : 99f;
        Kontrol(fark <= 2f && azalan && sonK <= 1.5f, $"bitis: bekleme pozuna {F(fark)} mm (kapi <= 2), son 0.15 sn kare kaymalari {string.Join(" ", kay.Select(x => F(x, "F1")))} mm (azalan, son <= 1.5)");
        Kontrol(suzmeSesi && suzmeT > 0.75f && suzmeT < 0.95f, $"balta_suzme sesi {F(suzmeT)} sn'de");
        Kontrol(savurSesi, $"donuste hafif savrulus {F(savurT)} sn'de");
        L($"BILGI bilek seyri: {string.Join(" ", inc.Where((r, i) => i % 3 == 0).Select(r => F(r.t, "F2") + ":" + F(r.bilek, "F0")))}");
    }
}
