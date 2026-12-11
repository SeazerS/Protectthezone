using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 10.12 Fable c) canli zombiler YALNIZ OLCUM. KarantinaSokagi'nda yurume agi uzerinde gorunen zeminden
// kaldirim (basamak), egim ve duz noktalar bulunur (6 nokta). Gorunen zemin edit modunda (Play'de okunamayan meshler carpistirici olamiyor)
// 2.5 cm izgarada her sutundaki butun yuzeylerle (en cok 4) saklanir; sorgu: noktanin 10 cm ustunun altindaki en ust yuzey (23-29 cm kaldirim tepesi zemin sayilmasin). Play: her noktada bir zombi 4 m geriden noktanin 4 m ilerisine yurur; nokta bandinda (+-1.5 m) basan
// ayagin (iki ayaktan alcak olani) tabani ile gorunen zemin arasi; kenar cizgisini gecerken oldurulur, olu poz ceset kapilariyla olculur.
// ZeminOturtma'nin kullandigi carpistirici zemini ile gorunen zemin farki da yazilir. -zzOut <klasor> [-zzSahne <yol>] [-zzPrefab <ad parcasi>] [-zzTaban b,p;b,p;... (nokta basina)] [-zzSadeceDuz]
public static class ZombiZeminOlcum
{
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string cikti;
    static int hata, kare;
    const float IzHucre = 0.025f, IzYari = 4.5f;
    static readonly RaycastHit[] isinlar = new RaycastHit[16];

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float v, string f = "F2") => v.ToString(f, IC);

    class Nokta
    {
        public string tur; public Vector3 p, yon; public float deger;
        public float carpFarkOrt, carpFarkEn;
        public Vector2 min; public int n; public float[] y;
        public float Zemin(Vector3 q)
        {
            int i = Mathf.FloorToInt((q.x - min.x) / IzHucre), j = Mathf.FloorToInt((q.z - min.y) / IzHucre);
            if (i < 0 || j < 0 || i >= n || j >= n) return float.NaN;
            int b = (i * n + j) * 4;
            for (int k = 0; k < 4; k++) { float h = y[b + k]; if (!float.IsNaN(h) && h <= q.y + 0.10f) return h; }
            return float.NaN;
        }
        // olcum
        public Dusman d; public Animator an; public Transform[] ayakL, ayakR; public string ad; public GameObject hedef;
        public readonly List<float> basan = new List<float>(), bilekH = new List<float>(), parmakH = new List<float>();
        public float bacak;
        public float oncekiIleri = float.NaN; public int olumKare = -1, dogumKare; public bool bitti; public string not = "";
    }
    static readonly List<Nokta> noktalar = new List<Nokta>();

    public static void Run()
    {
        cikti = Arg("-zzOut") ?? "E:/ptz_out/zombi_zemin_10_12";
        Directory.CreateDirectory(cikti);
        try
        {
            string sahne = Arg("-zzSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
            L("sahne " + sahne);
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            NoktalariBul();
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); L($"BITTI hata={hata}"); EditorApplication.Exit(0); return; }
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        GameManager.YeniOyunHazirla();
        var gs = typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (gs != null) gs.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        csv.AppendLine("nokta,tur,zombi,t,ileri_m,basan_cm");
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // yurume aginin kapsadigi alanda +-x / +-z cizgileri boyunca gorunen zemin: basamak (> 6 cm), egim (1 m'de > 4 derece), duz
    static void NoktalariBul()
    {
        var tri = NavMesh.CalculateTriangulation();
        if (tri.vertices.Length == 0) throw new Exception("yurume agi yok");
        Bounds ab = new Bounds(tri.vertices[0], Vector3.zero);
        foreach (var v in tri.vertices) ab.Encapsulate(v);
        L($"yurume agi sinirlari {ab.min.ToString("F1")} .. {ab.max.ToString("F1")}");
        // carpistirici zemini (ZeminOturtma'nin gordugu) gecici carpistiricilar eklenmeden once
        var gecici = CesetOlcum.GorunenZemin(b => b.min.y < ab.max.y + 0.5f && b.max.x > ab.min.x && b.min.x < ab.max.x && b.max.z > ab.min.z && b.min.z < ab.max.z, t => { for (var a = t; a != null; a = a.parent) if (a.name == "Cesetler") return true; return false; });
        L($"gecici MeshCollider {gecici.Count}");
        var adaylar = new List<Nokta>();
        const float A = 0.02f;
        for (int eksen = 0; eksen < 2; eksen++)
        {
            Vector3 yon = eksen == 0 ? Vector3.right : Vector3.forward;
            float bas = eksen == 0 ? ab.min.z : ab.min.x, son = eksen == 0 ? ab.max.z : ab.max.x;
            float ubas = eksen == 0 ? ab.min.x : ab.min.z, uson = eksen == 0 ? ab.max.x : ab.max.z;
            for (float c = bas + 1f; c < son; c += 3f)
            {
                int m = Mathf.FloorToInt((uson - ubas) / A);
                var h = new float[m]; var ag = new bool[m]; var pt = new Vector3[m];
                for (int i = 0; i < m; i++)
                {
                    float u = ubas + i * A;
                    pt[i] = eksen == 0 ? new Vector3(u, 0f, c) : new Vector3(c, 0f, u);
                    h[i] = CesetOlcum.ZeminAl(new Vector3(pt[i].x, ab.min.y - 1f, pt[i].z), ab.max.y + 2f);
                    ag[i] = !float.IsNaN(h[i]) && NavMesh.SamplePosition(new Vector3(pt[i].x, h[i], pt[i].z), out var nh, 0.2f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - h[i]) < 0.25f;
                    pt[i].y = h[i];
                }
                for (int i = 15; i < m - 15; i++)
                {
                    if (!ag[i - 15] || !ag[i + 15] || float.IsNaN(h[i]) || float.IsNaN(h[i + 1])) continue;
                    float dh = h[i + 1] - h[i];
                    if (Mathf.Abs(dh) > 0.06f && Mathf.Abs(dh) < 0.3f) adaylar.Add(new Nokta { tur = "basamak", p = (pt[i] + pt[i + 1]) * 0.5f, yon = dh > 0 ? yon : -yon, deger = Mathf.Abs(dh) });
                }
                for (int i = 0; i + 50 < m; i += 10)
                {
                    if (!ag[i] || !ag[i + 50] || !ag[i + 25]) continue;
                    bool duzgun = true;
                    for (int k = i; k < i + 50 && duzgun; k++) if (float.IsNaN(h[k]) || float.IsNaN(h[k + 1]) || Mathf.Abs(h[k + 1] - h[k]) > 0.015f) duzgun = false;
                    if (!duzgun) continue;
                    float egim = Mathf.Atan2(Mathf.Abs(h[i + 50] - h[i]), 1f) * Mathf.Rad2Deg;
                    if (egim > 4f) adaylar.Add(new Nokta { tur = "egim", p = pt[i + 25], yon = h[i + 50] > h[i] ? yon : -yon, deger = egim });
                    else if (egim < 0.6f) adaylar.Add(new Nokta { tur = "duz", p = pt[i + 25], yon = yon, deger = egim });
                }
            }
        }
        L($"aday: basamak {adaylar.Count(a => a.tur == "basamak")}, egim {adaylar.Count(a => a.tur == "egim")}, duz {adaylar.Count(a => a.tur == "duz")}");
        // jenerator / saldiri noktasinin 6 m yakini disinda, birbirinden 8 m uzak
        var gm = Object.FindObjectOfType<GameManager>();
        var saldiri = gm != null && gm.EnemyAttackPoint != null ? gm.EnemyAttackPoint.Where(g => g != null).Select(g => g.transform.position).ToList() : new List<Vector3>();
        bool Uygun(Nokta a) => saldiri.All(s => Vector3.Distance(s, a.p) > (a.tur == "egim" ? 3f : 6f)) && noktalar.All(n => Vector3.Distance(n.p, a.p) > (a.tur == "egim" ? 3f : 8f));
        void Sec(string tur, int adet, Func<Nokta, float> sira)
        {
            foreach (var a in adaylar.Where(x => x.tur == tur).OrderBy(sira)) { if (noktalar.Count(x => x.tur == tur) >= adet) break; if (Uygun(a)) noktalar.Add(a); }
        }
        bool sadeceDuz = Environment.GetCommandLineArgs().Contains("-zzSadeceDuz");
        if (!sadeceDuz)
        {
            Sec("basamak", 2, a => -Mathf.Min(a.deger, 0.2f));
            Sec("egim", 2, a => -a.deger);
            int eksik = 4 - noktalar.Count;
            if (eksik > 0) Sec("basamak", 2 + eksik, a => -Mathf.Min(a.deger, 0.2f));
        }
        // duz: biri alt seviye (yol), biri ust seviye (kaldirim) olsun
        var duzler = adaylar.Where(x => x.tur == "duz").ToList();
        if (duzler.Count > 0)
        {
            float med = duzler.Select(x => x.p.y).OrderBy(x => x).ElementAt(duzler.Count / 2);
            foreach (var a in duzler.OrderBy(x => x.p.y)) if (Uygun(a)) { noktalar.Add(a); break; }
            foreach (var a in duzler.OrderByDescending(x => x.p.y)) if (a.p.y > med + 0.05f && Uygun(a)) { noktalar.Add(a); break; }
            while (noktalar.Count < 6) { var a = duzler.FirstOrDefault(Uygun); if (a == null) break; noktalar.Add(a); }
        }
        // carpistirici zemini (ZeminOturtma maskesi: 8 ve isabet katmani haric, gecici katman haric) - gorunen zemin, +-1.5 m, 8 cm adim
        int carpMaske = ~((1 << 8) | (1 << Parcalanma.IsabetKatmani) | (1 << CesetOlcum.Katman));
        foreach (var n in noktalar)
        {
            float top = 0f, en = 0f; int say = 0;
            for (float dx = -1.5f; dx <= 1.5f; dx += 0.08f)
                for (float dz = -1.5f; dz <= 1.5f; dz += 0.08f)
                {
                    var q = new Vector3(n.p.x + dx, n.p.y, n.p.z + dz);
                    float g = CesetOlcum.ZeminAl(q - Vector3.up * 0.5f, n.p.y + 0.6f);
                    if (float.IsNaN(g)) continue;
                    if (!Physics.Raycast(new Vector3(q.x, n.p.y + 0.6f, q.z), Vector3.down, out var ch, 2f, carpMaske, QueryTriggerInteraction.Ignore)) continue;
                    float df = ch.point.y - g;
                    top += df; say++;
                    if (Mathf.Abs(df) > Mathf.Abs(en)) en = df;
                }
            n.carpFarkOrt = say > 0 ? top / say : float.NaN; n.carpFarkEn = en;
            L($"nokta {noktalar.IndexOf(n)} {n.tur} {n.p.ToString("F2")} yon {n.yon.ToString("F0")} deger {F(n.deger, "F3")}; carpistirici zemini - gorunen (+-1.5 m, nokta+60 cm'den) ort {F(n.carpFarkOrt * 100f)} cm, en {F(n.carpFarkEn * 100f)} cm ({say} isin)");
        }
        foreach (var n in noktalar)
        {
            n.n = Mathf.CeilToInt(2f * IzYari / IzHucre);
            n.min = new Vector2(n.p.x - IzYari, n.p.z - IzYari);
            n.y = new float[n.n * n.n * 4];
            var ys = new List<float>();
            for (int i = 0; i < n.n; i++)
                for (int j = 0; j < n.n; j++)
                {
                    var q = new Vector3(n.min.x + (i + 0.5f) * IzHucre, n.p.y + 2.5f, n.min.y + (j + 0.5f) * IzHucre);
                    int k = Physics.RaycastNonAlloc(q, Vector3.down, isinlar, 4f, 1 << CesetOlcum.Katman, QueryTriggerInteraction.Collide);
                    ys.Clear();
                    for (int a = 0; a < k; a++) ys.Add(isinlar[a].point.y);
                    ys.Sort((x1, x2) => x2.CompareTo(x1));
                    int b = (i * n.n + j) * 4;
                    for (int a = 0; a < 4; a++) n.y[b + a] = a < ys.Count ? ys[a] : float.NaN;
                }
        }
        foreach (var g in gecici) if (g != null) Object.DestroyImmediate(g.gameObject);
        Physics.SyncTransforms();
        if (noktalar.Count < 6) L($"BILGI yalniz {noktalar.Count} nokta bulundu");
    }

    static GameManager gm;
    static List<GameObject> prefablar;
    static readonly FieldInfo olduAlan = typeof(Dusman).GetField("olduMu", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    static bool Olu(Dusman d) => d == null || (olduAlan != null && (bool)olduAlan.GetValue(d));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 45) return;
            if (kare == 45) { Dogur(); return; }
            foreach (var n in noktalar) if (!n.bitti) Izle(n);
            if (noktalar.All(n => n.bitti) || kare > 45 + 30 * 70) { Ozet(); EditorApplication.Exit(0); }
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); Ozet(); EditorApplication.Exit(0); }
    }

    static void Dogur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null && p.GetComponent<Dusman>() != null && p.name.IndexOf("boss", StringComparison.OrdinalIgnoreCase) < 0)
            .Where(p => Arg("-zzPrefab") == null || p.name.IndexOf(Arg("-zzPrefab"), StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(p => p.name).ToList();
        L($"zombi prefablari {prefablar.Count}: {string.Join(", ", prefablar.Select(p => p.name))}");
        for (int i = 0; i < noktalar.Count; i++)
        {
            var n = noktalar[i];
            var pf = prefablar[i % prefablar.Count];
            Vector3 s = n.p - n.yon * 4f, t = n.p + n.yon * 4f;
            if (NavMesh.SamplePosition(s, out var sh, 2f, NavMesh.AllAreas)) s = sh.position;
            if (NavMesh.SamplePosition(t, out var th, 2f, NavMesh.AllAreas)) t = th.position;
            var go = Object.Instantiate(pf, s, Quaternion.LookRotation(new Vector3(n.yon.x, 0f, n.yon.z)));
            n.d = go.GetComponent<Dusman>();
            // aday taban oranlari: Dusman.Start bilesen varsa yenisini eklemez
            if (Arg("-zzTaban") != null)
            {
                var takimlar = Arg("-zzTaban").Split(';');
                var o = takimlar[i % takimlar.Length].Split(',');
                var zo = go.GetComponent<ZeminOturtma>() ?? go.AddComponent<ZeminOturtma>();
                zo.ozelTaban = true;
                zo.bilekOrani = float.Parse(o[0], IC); zo.parmakOrani = float.Parse(o[1], IC);
                L($"nokta {i} aday taban: bilek {o[0]}, parmak {o[1]}");
            }
            n.hedef = new GameObject("_hedef_" + i);
            n.hedef.transform.position = t;
            n.d.DusmanBelirtec(n.hedef);
            n.an = go.GetComponent<Animator>() ?? go.GetComponentInChildren<Animator>();
            if (n.an != null) n.an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;
            n.ad = pf.name;
            n.ayakL = Ayak(go, n.an, true); n.ayakR = Ayak(go, n.an, false);
            if (n.an != null && n.an.isHuman)
            {
                Transform u = n.an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), dz = n.an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), ay = n.an.GetBoneTransform(HumanBodyBones.LeftFoot);
                if (u != null && dz != null && ay != null) n.bacak = Vector3.Distance(u.position, dz.position) + Vector3.Distance(dz.position, ay.position);
            }
            n.dogumKare = kare;
            L($"nokta {i} ({n.tur}): {pf.name} {s.ToString("F1")} -> {t.ToString("F1")}, ayak kemikleri {n.ayakL.Length}/{n.ayakR.Length}");
        }
    }

    static Transform[] Ayak(GameObject go, Animator an, bool sol)
    {
        if (an != null && an.isHuman)
            return new[] { an.GetBoneTransform(sol ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), an.GetBoneTransform(sol ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes) }.Where(t => t != null).ToArray();
        var tumu = go.GetComponentsInChildren<Transform>();
        return tumu.Where(t => t.name == (sol ? "Foot.L" : "Foot.R") || t.name == (sol ? "Toe.L" : "Toe.R")).ToArray();
    }

    static Mesh pisir;
    static List<Vector3> Deri(Dusman d)
    {
        var l = new List<Vector3>();
        if (pisir == null) pisir = new Mesh { hideFlags = HideFlags.DontSave };
        foreach (var smr in d.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || !smr.gameObject.activeInHierarchy) continue;
            smr.BakeMesh(pisir, false);
            var m = smr.transform.localToWorldMatrix;
            foreach (var v in pisir.vertices) l.Add(m.MultiplyPoint3x4(v));
        }
        return l;
    }

    // ayak tabani: ayak / parmak kemiginin 16 cm (olcekli) yakininda ve bilegin 4 cm ustunden asagidaki deri; her noktanin altindaki zemine gore en az
    static float AyakBoslugu(Nokta n, List<Vector3> deri, Transform[] ayak, float olcek) => AyakBoslugu(n, deri, ayak, olcek, out _);
    static float AyakBoslugu(Nokta n, List<Vector3> deri, Transform[] ayak, float olcek, out float altY)
    {
        altY = float.NaN;
        if (ayak.Length == 0) return float.NaN;
        float r = 0.16f * olcek, bilekY = ayak[0].position.y + 0.04f * olcek, en = float.MaxValue, enY = float.MaxValue;
        foreach (var v in deri)
        {
            if (v.y > bilekY) continue;
            bool yakin = false;
            foreach (var a in ayak) if ((v - a.position).sqrMagnitude < r * r) { yakin = true; break; }
            if (!yakin) continue;
            float z = n.Zemin(v);
            if (float.IsNaN(z)) continue;
            if (v.y - z < en) { en = v.y - z; }
            enY = Mathf.Min(enY, v.y);
        }
        if (enY != float.MaxValue) altY = enY;
        return en == float.MaxValue ? float.NaN : en;
    }

    static void Izle(Nokta n)
    {
        if (n.d == null) { n.bitti = true; n.not = "zombi yok oldu"; return; }
        float ileri = Vector3.Dot(n.d.transform.position - n.p, n.yon);
        if (n.olumKare < 0)
        {
            if (Mathf.Abs(ileri) < 2f)
            {
                var deri = Deri(n.d);
                float olcek = n.d.transform.lossyScale.y;
                float bl = AyakBoslugu(n, deri, n.ayakL, olcek, out float yl), br = AyakBoslugu(n, deri, n.ayakR, olcek, out float yr);
                // basan ayak (bosluk kucuk olan): bilek / parmak kemiginin o ayagin en alt deri noktasindan yuksekligi
                var ba = float.IsNaN(br) || (!float.IsNaN(bl) && bl <= br) ? n.ayakL : n.ayakR;
                float by = ReferenceEquals(ba, n.ayakL) ? yl : yr;
                if (!float.IsNaN(by) && ba.Length > 0) { n.bilekH.Add(ba[0].position.y - by); if (ba.Length > 1) n.parmakH.Add(ba[1].position.y - by); }
                float basan = float.IsNaN(bl) ? br : float.IsNaN(br) ? bl : Mathf.Min(bl, br);
                if (!float.IsNaN(basan)) { n.basan.Add(basan); csv.AppendLine(string.Join(",", noktalar.IndexOf(n), n.tur, n.ad, F((kare - n.dogumKare) / 30f), F(ileri, "F3"), F(basan * 100f))); }
            }
            // kenar cizgisini gecerken (ileri 0'dan gecis) ya da 25 sn'de oldur
            bool gecti = !float.IsNaN(n.oncekiIleri) && n.oncekiIleri < 0f && ileri >= 0f;
            if (gecti || kare - n.dogumKare > 30 * 25)
            {
                if (!gecti) n.not = $"cizgiyi gecmedi (ileri {F(ileri)} m)";
                CesetOlcum.Cek(cikti, $"nokta{noktalar.IndexOf(n)}_yuru", n.d.transform.position + Vector3.up * 0.3f, 0, q => n.Zemin(q));
                n.d.Death();
                n.olumKare = kare;
            }
            n.oncekiIleri = ileri;
            return;
        }
        if (kare - n.olumKare >= 99)
        {
            var deri = Deri(n.d);
            var o = CesetOlcum.OlcNoktalar(deri, q => n.Zemin(q));
            int i = noktalar.IndexOf(n);
            L($"nokta {i} ({n.tur}) {n.ad} olu poz: alt yuz {o.hucre} hucre, en alcak {F(o.enAz * 100f)} cm, alt %15 {F(o.alt15 * 100f)} cm, destek {F(o.destek, "F3")}, batma {F(o.batma * 100f)} cm {n.not}");
            Kontrol(o.enAz <= 0.005f && o.alt15 <= 0.015f && o.batma <= 0.02f, $"nokta {i} ({n.tur}) oldurulen {n.ad}: olu poz zemine oturuyor (en alcak <= 0.5, alt %15 <= 1.5, batma <= 2 cm)");
            CesetOlcum.Cek(cikti, $"nokta{i}_olu_a", o.merkez, 0, q => n.Zemin(q));
            CesetOlcum.Cek(cikti, $"nokta{i}_olu_b", o.merkez, 1, q => n.Zemin(q));
            n.bitti = true;
        }
    }

    static void Ozet()
    {
        L("---- canli: basan ayak tabani - gorunen zemin (nokta bandinda +-2 m, her karede)");
        foreach (var n in noktalar)
        {
            int i = noktalar.IndexOf(n);
            if (n.basan.Count == 0) { Kontrol(false, $"nokta {i} ({n.tur}) {n.ad}: olcum yok {n.not}"); continue; }
            var s = n.basan.OrderBy(x => x).ToList();
            float enCok = s[s.Count - 1], enAz = s[0], med = s[s.Count / 2], p95 = s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.95f))];
            L($"nokta {i} ({n.tur}, {F(n.deger, "F3")}) {n.ad}: {s.Count} olcum, en cok {F(enCok * 100f)} cm, %95 {F(p95 * 100f)}, ortanca {F(med * 100f)}, en az (batma) {F(enAz * 100f)} cm");
            Kontrol(enCok <= 0.02f, $"nokta {i} ({n.tur}) {n.ad}: basan ayak gorunen zeminden en cok {F(enCok * 100f)} cm yukarida (kapi <= 2)");
            if (n.bilekH.Count > 0 && n.bacak > 0f)
            {
                var bh = n.bilekH.OrderBy(x => x).ToList(); var ph = n.parmakH.OrderBy(x => x).ToList();
                float bm = bh[bh.Count / 2], pm = ph.Count > 0 ? ph[ph.Count / 2] : float.NaN;
                L($"   yuruyuste basan ayak: bilek tabandan ortanca {F(bm * 100f)} cm (en az {F(bh[0] * 100f)}), parmak {F(pm * 100f)} cm (en az {F(ph.Count > 0 ? ph[0] * 100f : float.NaN)}); bacak {F(n.bacak, "F3")} m -> oran bilek {F(bm / n.bacak, "F3")}, parmak {F(pm / n.bacak, "F3")} (kural 0.085 / 0.025)");
            }
        }
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        L($"BITTI hata={hata}");
    }
}
