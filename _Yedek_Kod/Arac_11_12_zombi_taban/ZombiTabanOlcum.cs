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

// GECICI (sadece kopyada, ses kapali): 11.12 Fable buyuk zombi taban egrisi P1-P3 OLCUM (10.12 ZombiZeminOlcum'un genisletilmisi; kod karari sonra).
// Noktalar 10.12'deki gibi (basamak / egim / duz, gorunen zemin 2.5 cm izgara, gecici ag carpistiricilari). Her noktada bir zombi 4 m geriden
// noktaya yurur (yuruyus evresi, nokta bandinda +-2 m her karede), cizgiyi gecince DURUR ve saldiri klibini iki cevrim oynar (saldiri evresi;
// Dusman kapatilir, ajan durur, saldiri bool'u elle), sonra olur (olu poz ceset kapilari). Her karede: basan ayak derisinin en alcak kosesi -
// gorunen zemin (P1), sol / sag ayak ayri, kalca - zemin, ZeminOturtma kaldirmasi, ajan taban ofseti, carpistirici zemini - gorunen (P2),
// klip adi + evre zamani; en kotu kare yandan cekilir. Kapilar (Fable P4): evre basina ortanca +-2 cm, en cok <= 4 cm havada, en az >= -3 cm.
// -ztOut <klasor> [-ztSahne <yol>] [-ztPrefab <ad parcasi>] [-ztTaban b,p] [-ztSadeceDuz] [-ztSaldiriYok]
public static class ZombiTabanOlcum
{
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string cikti;
    static int hata, kare;
    const float IzHucre = 0.025f, IzYari = 4.5f;
    static readonly RaycastHit[] isinlar = new RaycastHit[16];
    static int carpMaske;
    static bool saldiriVar = true;
    static readonly FieldInfo kaldirmaAlan = typeof(ZeminOturtma).GetField("kaldirma", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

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
        public Transform kalca; public ZeminOturtma zo; public NavMeshAgent agent;
        public readonly List<float> basan = new List<float>(), saldiri = new List<float>(), bilekH = new List<float>(), parmakH = new List<float>();
        public float bacak;
        public float oncekiIleri = float.NaN; public int olumKare = -1, dogumKare; public bool bitti; public string not = "";
        public string evre = "yuruyus"; public int saldiriBas, saldiriKare, saldiriTetik; public float saldiriT; public bool saldiriGoruldu, saldiriBitti;
        public float enKotu = float.NegativeInfinity, enKotuT; public int enKotuCek; public string enKotuEvre = "-", enKotuKlip = "-";
        // egri: kare basi degisim (ZeminOturtma.Egri), durum gecisinde ayri; sicrama fazindaki saldiri kareleri kapi disi (bilgi)
        public float oncekiEgri = float.NaN, egriFark, egriGecisFark; public int oncekiKare = -9; public string oncekiDurum = "";
        public readonly List<float> saldiriSicrama = new List<float>();
        public readonly HashSet<int> seritler = new HashSet<int>();
    }
    static int seritNokta = -1;
    static readonly List<Nokta> noktalar = new List<Nokta>();

    public static void Run()
    {
        cikti = Arg("-ztOut") ?? "E:/ptz_out/zombi_taban_11_12";
        Directory.CreateDirectory(cikti);
        saldiriVar = !Environment.GetCommandLineArgs().Contains("-ztSaldiriYok");
        try
        {
            string sahne = Arg("-ztSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
            L("sahne " + sahne + (Arg("-ztTaban") != null ? " taban " + Arg("-ztTaban") : " taban varsayilan") + (saldiriVar ? " saldiri evresi var" : ""));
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
        csv.AppendLine("nokta,tur,zombi,t,ileri_m,evre,klip,klip_t,basan_cm,sol_cm,sag_cm,kalca_cm,oturtma_cm,ajan_ofset_cm,carp_fark_cm,egri_cm,sicrama");
        if (Arg("-ztSerit") != null) seritNokta = int.Parse(Arg("-ztSerit"), IC);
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
        // 11.12: Sehir'de yurume agi catilara da cikiyor (11-21 m): sokak seviyesinin 2.5 m ustundeki adaylar disarida (catida 35 derece "egim" 1.5 m "havada" okuyordu)
        float sokak = adaylar.Count > 0 ? adaylar.Min(a => a.p.y) : 0f;
        int cati = adaylar.RemoveAll(a => a.p.y > sokak + 2.5f);
        L($"aday: basamak {adaylar.Count(a => a.tur == "basamak")}, egim {adaylar.Count(a => a.tur == "egim")}, duz {adaylar.Count(a => a.tur == "duz")}; sokak seviyesi {F(sokak)} m, cati adaylari atildi {cati}");
        var gm = Object.FindObjectOfType<GameManager>();
        var saldiri = gm != null && gm.EnemyAttackPoint != null ? gm.EnemyAttackPoint.Where(g => g != null).Select(g => g.transform.position).ToList() : new List<Vector3>();
        bool Uygun(Nokta a) => saldiri.All(s => Vector3.Distance(s, a.p) > (a.tur == "egim" ? 3f : 6f)) && noktalar.All(n => Vector3.Distance(n.p, a.p) > (a.tur == "egim" ? 3f : 8f));
        void Sec(string tur, int adet, Func<Nokta, float> sira)
        {
            foreach (var a in adaylar.Where(x => x.tur == tur).OrderBy(sira)) { if (noktalar.Count(x => x.tur == tur) >= adet) break; if (Uygun(a)) noktalar.Add(a); }
        }
        bool sadeceDuz = Environment.GetCommandLineArgs().Contains("-ztSadeceDuz");
        if (!sadeceDuz)
        {
            Sec("basamak", 2, a => -Mathf.Min(a.deger, 0.2f));
            Sec("egim", 2, a => -a.deger);
            int eksik = 4 - noktalar.Count;
            if (eksik > 0) Sec("basamak", 2 + eksik, a => -Mathf.Min(a.deger, 0.2f));
        }
        var duzler = adaylar.Where(x => x.tur == "duz").ToList();
        if (duzler.Count > 0)
        {
            float med = duzler.Select(x => x.p.y).OrderBy(x => x).ElementAt(duzler.Count / 2);
            foreach (var a in duzler.OrderBy(x => x.p.y)) if (Uygun(a)) { noktalar.Add(a); break; }
            foreach (var a in duzler.OrderByDescending(x => x.p.y)) if (a.p.y > med + 0.05f && Uygun(a)) { noktalar.Add(a); break; }
            while (noktalar.Count < 6) { var a = duzler.FirstOrDefault(Uygun); if (a == null) break; noktalar.Add(a); }
        }
        carpMaske = ~((1 << 8) | (1 << Parcalanma.IsabetKatmani) | (1 << CesetOlcum.Katman));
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
            L($"nokta {noktalar.IndexOf(n)} {n.tur} {n.p.ToString("F2")} yon {n.yon.ToString("F0")} deger {F(n.deger, "F3")}; carpistirici zemini - gorunen (+-1.5 m) ort {F(n.carpFarkOrt * 100f)} cm, en {F(n.carpFarkEn * 100f)} cm ({say} isin)");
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
            if (noktalar.All(n => n.bitti) || kare > 45 + 30 * 90) { Ozet(); EditorApplication.Exit(0); }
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
            .Where(p => Arg("-ztPrefab") == null || p.name.IndexOf(Arg("-ztPrefab"), StringComparison.OrdinalIgnoreCase) >= 0)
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
            // aday taban oranlari (P3): Dusman.Start bilesen varsa yenisini eklemez
            if (Arg("-ztTaban") != null)
            {
                var o = Arg("-ztTaban").Split(',');
                var zo = go.GetComponent<ZeminOturtma>() ?? go.AddComponent<ZeminOturtma>();
                // 12.12: ozel taban alanlari gercek ZeminOturtma'da yok (B denemesi geri alindi); varsa yansimayla kurulur, yoksa uyari
                var tz = zo.GetType(); var fo = tz.GetField("ozelTaban");
                if (fo != null) { fo.SetValue(zo, true); tz.GetField("bilekOrani").SetValue(zo, float.Parse(o[0], IC)); tz.GetField("parmakOrani").SetValue(zo, float.Parse(o[1], IC)); }
                else L("UYARI: ZeminOturtma'da ozelTaban / bilekOrani / parmakOrani yok; -ztTaban etkisiz (varsayilan 0.085 / 0.025)");
                n.zo = zo;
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
                n.kalca = n.an.GetBoneTransform(HumanBodyBones.Hips);
            }
            if (n.kalca == null) n.kalca = go.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Hips");
            n.agent = go.GetComponent<NavMeshAgent>();
            n.dogumKare = kare;
            L($"nokta {i} ({n.tur}): {pf.name} {s.ToString("F1")} -> {t.ToString("F1")}, ayak kemikleri {n.ayakL.Length}/{n.ayakR.Length}, ajan ofset {F(n.agent != null ? n.agent.baseOffset * 100f : float.NaN)} cm");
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

    // bir karelik olcum: basan ayak + P2 sutunlari; en kotu kare yandan cekilir
    static void Olc(Nokta n, float ileri)
    {
        var deri = Deri(n.d);
        float olcek = Mathf.Abs(n.d.transform.lossyScale.y);
        float bl = AyakBoslugu(n, deri, n.ayakL, olcek, out float yl), br = AyakBoslugu(n, deri, n.ayakR, olcek, out float yr);
        var ba = float.IsNaN(br) || (!float.IsNaN(bl) && bl <= br) ? n.ayakL : n.ayakR;
        float by = ReferenceEquals(ba, n.ayakL) ? yl : yr;
        if (n.evre == "yuruyus" && !float.IsNaN(by) && ba.Length > 0) { n.bilekH.Add(ba[0].position.y - by); if (ba.Length > 1) n.parmakH.Add(ba[1].position.y - by); }
        float basan = float.IsNaN(bl) ? br : float.IsNaN(br) ? bl : Mathf.Min(bl, br);
        if (float.IsNaN(basan)) return;
        if (n.zo == null) n.zo = n.d.GetComponent<ZeminOturtma>();
        float kalca = float.NaN;
        if (n.kalca != null) { float z = n.Zemin(n.kalca.position); if (!float.IsNaN(z)) kalca = n.kalca.position.y - z; }
        float otur = n.zo != null && kaldirmaAlan != null ? (float)kaldirmaAlan.GetValue(n.zo) : float.NaN;
        float ajan = n.agent != null ? n.agent.baseOffset : float.NaN;
        float carp = float.NaN;
        if (ba.Length > 0)
        {
            Vector3 fp = ba[0].position; float g = n.Zemin(fp);
            if (!float.IsNaN(g) && Physics.Raycast(new Vector3(fp.x, fp.y + 0.6f, fp.z), Vector3.down, out var ch, 3f, carpMaske, QueryTriggerInteraction.Ignore)) carp = ch.point.y - g;
        }
        string klip = "-"; float kt = float.NaN;
        if (n.an != null)
        {
            // Mixamo klipleri hep "mixamo.com": durum adi (Walk / Saldiri / Saldiri2 / Death)
            var st = n.an.GetCurrentAnimatorStateInfo(0);
            klip = st.IsName("Walk") ? "Walk" : st.IsName("Saldiri") ? "Saldiri" : st.IsName("Saldiri2") ? "Saldiri2" : st.IsName("Death") ? "Death" : "?";
            kt = st.normalizedTime % 1f;
        }
        // yere vurusun sicrama fazi (0.17-0.45) tasarim geregi havada: kapi disi, ayri listede
        bool sicrama = n.evre == "saldiri" && kt >= 0.17f && kt <= 0.45f;
        (sicrama ? n.saldiriSicrama : n.evre == "saldiri" ? n.saldiri : n.basan).Add(basan);
        var pEgri = n.zo != null ? n.zo.GetType().GetProperty("Egri") : null;
        float egri = pEgri != null ? (float)pEgri.GetValue(n.zo) : float.NaN;
        if (!float.IsNaN(egri) && !float.IsNaN(n.oncekiEgri) && kare == n.oncekiKare + 1)
        {
            float fark = Mathf.Abs(egri - n.oncekiEgri);
            if (klip != n.oncekiDurum) n.egriGecisFark = Mathf.Max(n.egriGecisFark, fark); else n.egriFark = Mathf.Max(n.egriFark, fark);
        }
        n.oncekiEgri = egri; n.oncekiKare = kare; n.oncekiDurum = klip;
        float t = (kare - n.dogumKare) / 30f;
        csv.AppendLine(string.Join(",", noktalar.IndexOf(n), n.tur, n.ad, F(t), F(ileri, "F3"), n.evre, klip, F(kt, "F3"), F(basan * 100f), F(bl * 100f), F(br * 100f), F(kalca * 100f), F(otur * 100f), F(ajan * 100f), F(carp * 100f), F(egri * 100f), sicrama ? "1" : "0"));
        // faz seridi (-ztSerit <nokta>): yuruyuste her 0.1 fazda bir kare yandan
        if (seritNokta == noktalar.IndexOf(n) && n.evre == "yuruyus" && klip == "Walk" && !float.IsNaN(kt))
        {
            int kova = Mathf.Clamp(Mathf.FloorToInt(kt * 10f), 0, 9);
            if (n.seritler.Add(kova)) CesetOlcum.Cek(cikti, $"serit_{kova}", n.d.transform.position + Vector3.up * 0.3f, 0, q => n.Zemin(q));
        }
        if (basan > n.enKotu + 0.01f && n.enKotuCek < 8)
        {
            n.enKotu = basan; n.enKotuCek++; n.enKotuT = t; n.enKotuEvre = n.evre; n.enKotuKlip = klip + " " + F(kt);
            CesetOlcum.Cek(cikti, $"nokta{noktalar.IndexOf(n)}_enkotu", n.d.transform.position + Vector3.up * 0.3f, 0, q => n.Zemin(q));
        }
    }

    static void Izle(Nokta n)
    {
        if (n.d == null) { n.bitti = true; n.not = "zombi yok oldu"; return; }
        int i = noktalar.IndexOf(n);
        float ileri = Vector3.Dot(n.d.transform.position - n.p, n.yon);
        if (n.olumKare < 0)
        {
            if (n.evre == "yuruyus")
            {
                if (Mathf.Abs(ileri) < 2f) Olc(n, ileri);
                bool gecti = !float.IsNaN(n.oncekiIleri) && n.oncekiIleri < 0f && ileri >= 0f;
                if (gecti || kare - n.dogumKare > 30 * 25)
                {
                    if (!gecti) n.not = $"cizgiyi gecmedi (ileri {F(ileri)} m)";
                    CesetOlcum.Cek(cikti, $"nokta{i}_yuru", n.d.transform.position + Vector3.up * 0.3f, 0, q => n.Zemin(q));
                    if (saldiriVar && n.an != null)
                    {
                        // saldiri evresi: Dusman kapali, ajan durur; Hulk denetleyicisinde Walk -> Saldiri gecisi "Vur" tetigi + VurusTuru 0
                        // (Saldiri2: 1), cikis zamaniyla Walk'a doner: iki kez tetiklenir, iki cevrim olculur; ya da 10 sn
                        n.evre = "saldiri"; n.saldiriBas = kare;
                        n.d.enabled = false;
                        if (n.agent != null && n.agent.enabled && n.agent.isOnNavMesh) { n.agent.isStopped = true; n.agent.velocity = Vector3.zero; }
                        n.an.SetInteger("VurusTuru", 0);
                        n.an.SetTrigger("Vur");
                        n.saldiriTetik = 1;
                    }
                    else { n.d.Death(); n.olumKare = kare; }
                }
                n.oncekiIleri = ileri;
                return;
            }
            var st = n.an.GetCurrentAnimatorStateInfo(0);
            bool saldiriDurumu = (st.IsName("Saldiri") || st.IsName("Saldiri2")) && !n.an.IsInTransition(0);
            if (saldiriDurumu)
            {
                n.saldiriKare++; n.saldiriGoruldu = true;
                Olc(n, ileri);
                n.saldiriT = Mathf.Max(n.saldiriT, st.normalizedTime);
                if (n.saldiriKare == 12) CesetOlcum.Cek(cikti, $"nokta{i}_saldiri", n.d.transform.position + Vector3.up * 0.3f, 0, q => n.Zemin(q));
            }
            else if (n.saldiriGoruldu && st.IsName("Walk") && !n.an.IsInTransition(0))
            {
                // birinci cevrim bitti: ikinci tetik; ikinci de bitti: olum
                if (n.saldiriTetik < 2) { n.an.SetTrigger("Vur"); n.saldiriTetik++; n.saldiriGoruldu = false; }
                else n.saldiriBitti = true;
            }
            if (n.saldiriBitti || kare - n.saldiriBas > 30 * 10)
            {
                n.d.enabled = true;
                n.d.Death();
                n.olumKare = kare;
                n.not += n.saldiriKare == 0 ? " saldiri durumu gorulmedi" : $" saldiri {n.saldiriKare} kare, {n.saldiriTetik} tetik";
            }
            return;
        }
        if (kare - n.olumKare >= 99)
        {
            var deri = Deri(n.d);
            var o = CesetOlcum.OlcNoktalar(deri, q => n.Zemin(q));
            L($"nokta {i} ({n.tur}) {n.ad} olu poz: alt yuz {o.hucre} hucre, en alcak {F(o.enAz * 100f)} cm, alt %15 {F(o.alt15 * 100f)} cm, destek {F(o.destek, "F3")}, batma {F(o.batma * 100f)} cm {n.not}");
            Kontrol(o.enAz <= 0.005f && o.alt15 <= 0.015f && o.batma <= 0.02f, $"nokta {i} ({n.tur}) oldurulen {n.ad}: olu poz zemine oturuyor (en alcak <= 0.5, alt %15 <= 1.5, batma <= 2 cm)");
            CesetOlcum.Cek(cikti, $"nokta{i}_olu_a", o.merkez, 0, q => n.Zemin(q));
            n.bitti = true;
        }
    }

    static void EvreOzet(Nokta n, string evre, List<float> l)
    {
        int i = noktalar.IndexOf(n);
        if (l.Count == 0) { Kontrol(false, $"nokta {i} ({n.tur}) {n.ad} {evre}: olcum yok {n.not}"); return; }
        var s = l.OrderBy(x => x).ToList();
        float enCok = s[s.Count - 1], enAz = s[0], med = s[s.Count / 2], p95 = s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.95f))];
        L($"nokta {i} ({n.tur}, {F(n.deger, "F3")}) {n.ad} {evre}: {s.Count} olcum, ortanca {F(med * 100f)} cm, en cok {F(enCok * 100f)}, %95 {F(p95 * 100f)}, en az (batma) {F(enAz * 100f)} cm");
        Kontrol(Mathf.Abs(med) <= 0.02f && enCok <= 0.04f && enAz >= -0.03f, $"nokta {i} ({n.tur}) {n.ad} {evre}: ayak tabani - gorunen zemin ortanca {F(med * 100f)} (kapi +-2), en cok {F(enCok * 100f)} (<= 4), en az {F(enAz * 100f)} cm (>= -3)");
    }

    static void Ozet()
    {
        L("---- P1: basan ayak derisinin en alcak kosesi - gorunen zemin (yuruyus: nokta bandi +-2 m; saldiri: noktada iki cevrim)");
        foreach (var n in noktalar)
        {
            int i = noktalar.IndexOf(n);
            EvreOzet(n, "yuruyus", n.basan);
            if (saldiriVar) EvreOzet(n, "saldiri", n.saldiri);
            if (n.bilekH.Count > 0 && n.bacak > 0f)
            {
                var bh = n.bilekH.OrderBy(x => x).ToList(); var ph = n.parmakH.OrderBy(x => x).ToList();
                float bm = bh[bh.Count / 2], pm = ph.Count > 0 ? ph[ph.Count / 2] : float.NaN;
                L($"   yuruyuste basan ayak: bilek tabandan ortanca {F(bm * 100f)} cm (en az {F(bh[0] * 100f)}), parmak {F(pm * 100f)} cm (en az {F(ph.Count > 0 ? ph[0] * 100f : float.NaN)}); bacak {F(n.bacak, "F3")} m -> oran bilek {F(bm / n.bacak, "F3")}, parmak {F(pm / n.bacak, "F3")} (kural 0.085 / 0.025)");
            }
            L($"   en kotu kare: {F(n.enKotu * 100f)} cm havada, t {F(n.enKotuT)}, evre {n.enKotuEvre}, klip {n.enKotuKlip} -> nokta{i}_enkotu.jpg; carpistirici - gorunen zemin ort {F(n.carpFarkOrt * 100f)} cm; sicrama fazi {n.saldiriSicrama.Count} kare (kapi disi{(n.saldiriSicrama.Count > 0 ? ", en cok " + F(n.saldiriSicrama.Max() * 100f) + " cm" : "")}) {n.not}");
            if (n.zo != null && !float.IsNaN(n.oncekiEgri)) Kontrol(n.egriFark <= 0.0101f && n.egriGecisFark <= 0.0201f, $"nokta {i} ({n.tur}) {n.ad}: egri kare basi degisim en cok {F(n.egriFark * 100f)} cm (kapi <= 1), durum gecisinde {F(n.egriGecisFark * 100f)} cm (kapi <= 2)");
        }
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        L($"BITTI hata={hata}");
    }
}
