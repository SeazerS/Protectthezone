using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): boss giris videosunda oteki zombiler kamera ile boss arasina girerse gizleniyor mu.
// Son dalga: 7 zombi uzaga, sonra boss (BatchtaOyna). Video baslar baslamaz 5 zombi cekim cizgilerine (genis / yakin / kukreme), 2 kontrol zombisi
// boss'un arkasina ve yanina isinlanir. Her kare: gorunur zombi kamera -> boss noktalari isinini kesmesin, kamera zombinin icinde olmasin.
// -bkOut <klasor> [-bkSahne ...]
public static class BossKapatanTest
{
    static string cikti, sahne;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Dusman boss;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static object Alan(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);
    static Vector3 V(object o, string ad) => (Vector3)Alan(o, ad);

    public static void Run()
    {
        cikti = Arg("-bkOut") ?? "E:/ptz_out/boss_kapatan";
        sahne = Arg("-bkSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = true;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            Izle();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 1500) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static readonly List<Dusman> yedi = new List<Dusman>();

    static void Kur()
    {
        gm = GameManager.Instance;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        S("currentStageIndex", son);
        L($"sahne {sahne}, dalga {son + 1}, boss {gm.Stages[son].bossPrefab?.name}");
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Kosulla(10, () => GirisSahnesi.Oynuyor == false, () => S("dalgaBaslangic", Time.time));
        Sonra(20, () =>
        {
            var kalip = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f).ToArray();
            var hedef = gm.EnemyAttackPoint[0].transform.position;
            for (int i = 0; i < 7; i++)
            {
                Cagir(gm, "DusmanOlustur", kalip[i % kalip.Length]);
                var d = Dusman.Hepsi.Last();
                yedi.Add(d);
                var ajan = d.GetComponent<NavMeshAgent>();
                Vector3 yon = Quaternion.Euler(0f, i * 51f, 0f) * Vector3.forward;
                Vector3 p = hedef + yon * (30f + i * 4f);
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 8f, NavMesh.AllAreas)) ajan.Warp(h.position);
            }
            // gölge kadın (saydam malzeme kopyaları, ışığa göre alfa) da halkada olsun: kurtarma malzemeyi / saydamlığı bozmamalı
            var kiz = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab");
            if (kiz != null)
            {
                Vector3 p = hedef + Quaternion.Euler(0f, 200f, 0f) * Vector3.forward * 33f;
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 8f, NavMesh.AllAreas)) p = h.position;
                var go = Object.Instantiate(kiz, p, Quaternion.identity);
                var d = go.GetComponent<Dusman>();
                if (d != null) yedi.Insert(0, d);
            }
            L($"yerlestirildi: {Dusman.Hepsi.Count} zombi, golge kadin {(kiz != null)}");
        });
        Sonra(5, () =>
        {
            // yapışık kan: halkadaki ikinci zombinin göğsüne yara (kemiğe çocuk), zombiyle birlikte gizlenip geri gelmeli
            var d = yedi.Count > 1 ? yedi[1] : null;
            var an = d != null ? d.GetComponentInChildren<Animator>() : null;
            var gk = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (gk != null)
            {
                bool ok = KanEfekti.Isabet(d, gk.position + d.transform.forward * 0.12f, d.transform.forward, gk, -d.transform.forward, 90f, false);
                kanli = d;
                L($"kan: {d.name} gogus yarasi {ok}, cocuk cizici {d.GetComponentsInChildren<Renderer>(true).Count(r => r.name.StartsWith("Yara") || r.name.StartsWith("Kan") || r.name.StartsWith("Akinti"))}");
            }
        });
        Sonra(20, () =>
        {
            Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab);
            boss = Dusman.Hepsi.First(d => d.GetComponent<BossZombi>() != null);
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            L("boss dogdu: " + boss.name + " " + boss.transform.position.ToString("F1"));
        });
        Kosulla(5, () => BossGirisi.Oynuyor, () => { });
        Kosulla(5, () => videoBitti, () => L("video bitti"));
        Sonra(30, () => Karsilastir("devirden 1 sn sonra"));
    }

    static Dusman kanli;

    // bir çizicinin durumu: açık mı, gölge kipi, malzeme kimlikleri, malzeme saydamlığı (_BaseColor alfa)
    class Durum { public bool acik; public UnityEngine.Rendering.ShadowCastingMode golge; public string malzeme; public float[] alfa; }
    static Durum DurumAl(Renderer r)
    {
        var ms = r.sharedMaterials;
        return new Durum
        {
            acik = r.enabled, golge = r.shadowCastingMode,
            malzeme = string.Join(",", ms.Select(m => m != null ? m.GetInstanceID().ToString() : "-")),
            alfa = ms.Select(m => m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").a : -1f).ToArray(),
        };
    }

    // video öncesiyle bire bir: açık / gölge / malzeme aynı, saydamlık 0.001 içinde (gölge kadının kendi ışık güncellemesi durduruldu)
    static void Karsilastir(string ne)
    {
        int toplam = 0, ayni = 0, fark = 0; string ilk = "";
        float enAlfa = 0f;
        foreach (var z in yerlesen)
        {
            if (z.d == null || z.d.OlduMu) continue;
            for (int i = 0; i < z.hepsi.Length; i++)
            {
                var r = z.hepsi[i];
                if (r == null) continue;
                toplam++;
                var s = DurumAl(r); var o = z.once[i];
                float da = 0f;
                for (int k = 0; k < Mathf.Min(s.alfa.Length, o.alfa.Length); k++) da = Mathf.Max(da, Mathf.Abs(s.alfa[k] - o.alfa[k]));
                enAlfa = Mathf.Max(enAlfa, da);
                bool ok = s.acik == o.acik && s.golge == o.golge && s.malzeme == o.malzeme && s.alfa.Length == o.alfa.Length && da <= 0.001f;
                if (ok) ayni++; else { fark++; if (ilk == "") ilk = $"{z.ad}/{r.name}: acik {o.acik}->{s.acik} golge {o.golge}->{s.golge} malzeme ayni {s.malzeme == o.malzeme} alfa farki {da:F3}"; }
            }
        }
        Kontrol(toplam > 0 && fark == 0, $"{ne}: isinlanan zombilerin butun cizicileri (yara / kan dahil) video oncesiyle ayni {ayni}/{toplam} (acik, golge kipi, malzeme, alfa farki en cok {enAlfa:F3}; ilk fark: {ilk})");
    }

    class Yer { public Dusman d; public string ad; public bool kontrol; public Renderer[] rs; public bool[] ilk; public bool gizlendi; public int gizlenmeKaresi = -1; public Renderer[] hepsi; public Durum[] once; }
    static int gizliAcik; static string gizliAcikAd = "";
    static readonly List<Yer> yerlesen = new List<Yer>();
    static bool videoBasladi, videoBitti;
    static int videoKare, ihlalKare, olcumKare, kameraIcinde;
    static string ilkIhlal = "";
    static float abas = 0.25f;

    static Vector3 Zemin(Vector3 p, Vector3 yedek)
    {
        if (NavMesh.SamplePosition(new Vector3(p.x, yedek.y, p.z), out NavMeshHit h, 2.0f, NavMesh.AllAreas)) return h.position;
        return new Vector3(p.x, yedek.y, p.z);
    }

    static void Yerlestir(Dusman d, Vector3 p, string ad, bool kontrol, Vector3 bakis)
    {
        var ajan = d.GetComponent<NavMeshAgent>();
        if (ajan != null && ajan.isOnNavMesh) ajan.Warp(p); else d.transform.position = p;
        Vector3 y = bakis - p; y.y = 0f;
        if (y.sqrMagnitude > 0.01f) d.transform.rotation = Quaternion.LookRotation(y);
        // gölge kadın alfasını ışığa göre kendisi değiştiriyor (boss girişinde lambalar söner, sonra yanar): karşılaştırma süresince durur,
        // fark çıkarsa yalnız gizleme / geri yüklemeden gelir
        var gz = d.GetComponent<GolgeZombi>();
        if (gz != null) { gz.enabled = false; L($"golge kadin {d.name}: GolgeZombi karsilastirma icin durduruldu (malzeme {gz.MalzemeSayisi})"); }
        var rs = d.GetComponentsInChildren<Renderer>(true).Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
        var hepsi = d.GetComponentsInChildren<Renderer>(true);
        yerlesen.Add(new Yer { d = d, ad = ad, kontrol = kontrol, rs = rs, ilk = rs.Select(r => r.enabled).ToArray(), hepsi = hepsi, once = hepsi.Select(DurumAl).ToArray() });
        L($"isinlandi {ad} ({d.name}): {p:F2} (kontrol {kontrol}), cizici {hepsi.Length} (yara / kan {hepsi.Count(r => r.name.StartsWith("Yara") || r.name.StartsWith("Kan") || r.name.StartsWith("Akinti"))})");
    }

    static void VideoBasi()
    {
        var g = BossGirisi.Aktif;
        object genis = Alan(g, "genis"), yakin = Alan(g, "yakin");
        Vector3 gk0 = V(genis, "k0"), gk1 = V(genis, "k1"), yk0 = V(yakin, "k0"), yk1 = V(yakin, "k1"), kuk = V(g, "kukremeKonum");
        Vector3 bp = boss.transform.position;
        Vector3 gov = (Vector3)Cagir(g, "GenisHedef");
        L($"cekimler: genis {gk0:F2} -> {gk1:F2}, yakin {yk0:F2} -> {yk1:F2}, kukreme {kuk:F2}, boss {bp:F2}; rapor: {g.Rapor}");
        var z = yedi.Where(d => d != null && !d.OlduMu).ToList();
        if (z.Count < 7) { Kontrol(false, $"7 zombi yok ({z.Count})"); return; }
        Vector3 gOrta = Vector3.Lerp(gk0, gk1, 0.3f);
        Yerlestir(z[0], Zemin(Vector3.Lerp(gk0, gov, 0.45f), bp), "genis_k0_govde", false, gk0);
        Yerlestir(z[1], Zemin(Vector3.Lerp(gOrta, bp, 0.65f), bp), "genis_orta_ayak", false, gOrta);
        Yerlestir(z[2], Zemin(Vector3.Lerp(yk0, bp, 0.5f), bp), "yakin_k0", false, yk0);
        Yerlestir(z[3], Zemin(Vector3.Lerp(kuk, bp, 0.35f), bp), "kukreme", false, kuk);
        Yerlestir(z[4], Zemin(gk1, bp), "genis_k1_kamera_icinde", false, bp);
        // kontrol: boss'un arkasinda ve yakin kameranin ters yaninda; kapatmaz, gizlenmemeli
        Vector3 arka = bp - gk0; arka.y = 0f; arka = arka.normalized;
        Yerlestir(z[5], Zemin(bp + arka * 3.2f, bp), "kontrol_arka", true, bp);
        Vector3 sag = Vector3.Cross(Vector3.up, arka);
        if (Vector3.Dot(sag, yk0 - bp) > 0f) sag = -sag;
        Yerlestir(z[6], Zemin(bp + sag * 5.5f + arka * 0.5f, bp), "kontrol_yan", true, bp);
    }

    // her kare: gorunur zombi kamera -> boss noktalari isinini kesmesin
    static void Izle()
    {
        if (!videoBasladi && !BossGirisi.Oynuyor && gm != null && gm.AttackHeal < 0.95f)
        {
            SavunmaNoktasi.HasarSifirla();
            typeof(GameManager).GetMethod("BarYenile", O).Invoke(gm, null);
        }
        if (!videoBasladi && BossGirisi.Oynuyor)
        {
            videoBasladi = true;
            videoKare = kare;
            Kontrol(Dusman.DunyaDonuk, "video basinda dunya donuk");
            VideoBasi();
            return;
        }
        if (!videoBasladi || videoBitti) return;
        var g = BossGirisi.Aktif;
        if (!BossGirisi.Oynuyor || g == null)
        {
            videoBitti = true;
            int gizli = g != null ? g.GizlenenZombi : -1;
            L($"VIDEO BITTI: {(kare - videoKare) / 30f:F1} sn, olculen {olcumKare} kare");
            var kap = yerlesen.Where(y => !y.kontrol).ToList();
            Kontrol(kap.Count(y => y.gizlendi) >= 4, $"cizgiye konan 5 zombiden gizlenen {kap.Count(y => y.gizlendi)} ({string.Join(", ", kap.Select(y => y.ad + ":" + (y.gizlendi ? "gizli" : "acik")))}) (kapi >= 4)");
            Kontrol(yerlesen.Where(y => y.kontrol).All(y => !y.gizlendi), $"kontrol zombileri gizlenmedi ({string.Join(", ", yerlesen.Where(y => y.kontrol).Select(y => y.ad + ":" + (y.gizlendi ? "GIZLI" : "acik")))})");
            Kontrol(olcumKare >= 150 && ihlalKare == 0, $"videoda gorunur zombi boss'u kapatan kare {ihlalKare} / {olcumKare} (kapi 0; ilk: {ilkIhlal})");
            Kontrol(kameraIcinde == 0, $"kamera gorunur zombinin icinde {kameraIcinde} kare (kapi 0)");
            Kontrol(gizliAcik == 0, $"gizlenen zombilerin alt cizicileri (yara / kan / parca) de kapaliydi: acik kalan {gizliAcik} cizici-kare (kapi 0; ilk: {gizliAcikAd})");
            var ky = yerlesen.FirstOrDefault(y => y.d == kanli);
            Kontrol(ky != null && ky.gizlendi && ky.hepsi.Any(r => r != null && r.name.StartsWith("Yara")), $"kanli zombi ({(ky != null ? ky.ad : "-")}) gizlendi {(ky != null && ky.gizlendi)}, yarasi cizici listesinde {(ky != null && ky.hepsi.Any(r => r != null && r.name.StartsWith("Yara")))}");
            var kiz = yerlesen.FirstOrDefault(y => y.d != null && y.d.GetComponent<GolgeZombi>() != null);
            Kontrol(kiz != null && kiz.gizlendi, $"golge kadin halkada ({(kiz != null ? kiz.ad : "-")}) ve gizlendi {(kiz != null && kiz.gizlendi)}");
            var gKare = yerlesen.Where(y => y.gizlendi).Select(y => y.gizlenmeKaresi).Distinct().ToList();
            Kontrol(gKare.Count == 1, $"gizleme tek karede, ilk kesmede (cekim ortasinda zombi kaybolmaz): video karesi {string.Join(" ", gKare)} (kapi tek kare)");
            Karsilastir("devir karesi");
            return;
        }
        float zaman = (float)Alan(g, "zaman");
        foreach (var y in yerlesen)
        {
            if (!y.gizlendi && y.rs.All(r => r == null || !r.enabled)) { y.gizlendi = true; y.gizlenmeKaresi = kare - videoKare; }
            if (y.gizlendi)
                foreach (var r in y.hepsi)
                    if (r != null && r.enabled && !(r is ParticleSystemRenderer)) { gizliAcik++; if (gizliAcikAd == "") gizliAcikAd = $"k{kare - videoKare} {y.ad}/{r.name}"; }
        }
        if (zaman < abas + 0.05f) return;
        olcumKare++;
        Vector3 kam = Camera.main.transform.position;
        var hedefler = new List<Vector3> { (Vector3)Cagir(g, "YuzNoktasi"), (Vector3)Cagir(g, "GenisHedef"), (Vector3)Cagir(g, "BasNoktasi") };
        var kal = (Transform)Alan(g, "kalca");
        if (kal != null) hedefler.Add(kal.position);
        bool ihlal = false;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d == boss) continue;
            var rs = d.GetComponentsInChildren<Renderer>().Where(r => (r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled).ToArray();
            if (rs.Length == 0) continue;
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.Contains(kam)) { kameraIcinde++; ihlal = true; if (ilkIhlal == "") ilkIhlal = $"k{kare - videoKare} kamera {d.name} icinde"; continue; }
            foreach (var h in hedefler)
            {
                Vector3 yon = h - kam; float u = yon.magnitude;
                if (b.IntersectRay(new Ray(kam, yon / u), out float t) && t < u * 0.97f)
                {
                    ihlal = true;
                    if (ilkIhlal == "") ilkIhlal = $"k{kare - videoKare} {d.name} {h:F1} isininda t {t:F2}/{u:F2}";
                    break;
                }
            }
        }
        if (ihlal) ihlalKare++;
        int gk = kare - videoKare;
        if (gk == 20 || gk == 90 || gk == 130 || gk == 200) Cek($"v{gk:000}");
    }

    static RenderTexture rt;
    static Texture2D tex;
    static void Cek(string ad)
    {
        var c = Camera.main;
        if (c == null) return;
        if (rt == null) { rt = new RenderTexture(960, 540, 24); tex = new Texture2D(960, 540, TextureFormat.RGB24, false); }
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }
}
