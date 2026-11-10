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

// GECICI (sadece kopyada, ses kapali): oyuncuyu ev / arabalara itip durdugu yeri ve goz isinlarini olcer
// -cdOut <klasor> [-cdSahne <sahne>]
public static class CarpistiriciTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly string[] Kontrol = { "S_Kuzey_1", "S_Dogu_4" };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    // yeni MeshCollider'ların yüklemede pişirme süresi (bakeCollisionMeshes kapalı)
    public static void PisirmeSuresi()
    {
        var s = EditorSceneManager.OpenScene(SehirCarpistirici.SehirSahnesi, OpenSceneMode.Single);
        var mcs = SehirCarpistirici.Hedefler(s).SelectMany(h => h.kok.GetComponentsInChildren<MeshCollider>()).Where(m => m.sharedMesh != null).ToList();
        var ayri = mcs.Select(m => (m.sharedMesh, m.convex)).Distinct().ToList();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (m, c) in ayri) Physics.BakeMesh(m.GetInstanceID(), c);
        double ayriMs = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        foreach (var mc in mcs) Physics.BakeMesh(mc.sharedMesh.GetInstanceID(), mc.convex);
        File.WriteAllText(Arg("-cdOut") ?? "X:/carpistirici/pisirme.txt", $"MeshCollider {mcs.Count} (convex {mcs.Count(m => m.convex)}), ayri mesh {ayri.Count}: ayri pisirme {ayriMs:F1} ms, hepsi tek tek {sw.Elapsed.TotalMilliseconds:F1} ms");
        EditorApplication.Exit(0);
    }

    // temiz deneme için üretilen çarpışma mesh klasörünü siler
    public static void KlasorSil() { AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene/Mesh/Carpistirici"); AssetDatabase.Refresh(); EditorApplication.Exit(0); }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    // oyun modunda statik birleştirme MeshFilter'ları ortak mesh'e çeviriyor: hedefler ve görünen mesh'ler edit modunda alınır
    class Hazir { public SehirCarpistirici.Hedef h; public List<(Transform t, Mesh m)> gorsel; }
    static List<Hazir> hazir;

    public static void Run()
    {
        cikti = Arg("-cdOut") ?? "X:/carpistirici/test";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        var sahneE = EditorSceneManager.OpenScene(Arg("-cdSahne") ?? SehirCarpistirici.SehirSahnesi, OpenSceneMode.Single);
        var hepsi = SehirCarpistirici.Hedefler(sahneE);
        var secim = hepsi.Where(h => h.kaynak == "Houses_Pack" || h.kaynak == "Simple Vehicle Pack").ToList();
        secim.AddRange(hepsi.Where(h => h.kaynak.StartsWith("Poly Haven")).Take(3));
        secim.AddRange(hepsi.Where(h => Kontrol.Contains(h.kok.name)));
        hazir = secim.Select(h => new Hazir { h = h, gorsel = SehirCarpistirici.Gorseller(h.kok).Select(r => (r.transform, r.GetComponent<MeshFilter>().sharedMesh)).ToList() }).ToList();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        kare++;
        if (kare == 1) { Time.captureFramerate = 30; return; }
        if (kare < 40) return;
        EditorApplication.update -= Tick;
        int kod = 0;
        try { Olc(); }
        catch (Exception e) { L("ISTISNA " + e); kod = 3; }
        L("BITTI hata=" + hata);
        EditorApplication.Exit(kod);
    }

    class Ozet { public int hat, engel, dolu, durdu, baska; public readonly List<float> bosluk = new List<float>(), carpBosluk = new List<float>(); public int isin, isinTamam, isinErken, isinGec, isinGecti, isinEngel, isinBoyuncaTamam; public readonly List<float> isinFark = new List<float>(); }

    static void Olc()
    {
        var gm = GameManager.Instance;
        if (gm != null) gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.DestroyImmediate(d.gameObject);
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        var cc = fpc.GetComponent<CharacterController>();
        Transform goz = fpc.CinemachineCameraTarget != null ? fpc.CinemachineCameraTarget.transform : fpc.transform;
        int oyuncuKatman = fpc.gameObject.layer;
        Physics.IgnoreLayerCollision(oyuncuKatman, CarpistiriciTarama.ProbKatmani, true);
        // silahların maskesi (DefaultRaycastLayers), oyuncunun kendisi ve ölçüm katmanı hariç
        int oyunMaske = Physics.DefaultRaycastLayers & ~(1 << CarpistiriciTarama.ProbKatmani) & ~(1 << oyuncuKatman);
        int engelMaske = oyunMaske;
        float r = cc.radius, boy = cc.height;
        float gozYuk = goz.position.y - (fpc.transform.position.y + cc.center.y - boy * 0.5f);
        L($"Sahne {UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}; oyuncu katman {oyuncuKatman} yaricap {r} boy {boy} skin {cc.skinWidth} step {cc.stepOffset} goz {gozYuk:F2} m");

        var genel = new Dictionary<string, Ozet>();

        foreach (var hz in hazir)
        {
            var h = hz.h;
            var o = new Ozet();
            var kok = h.kok.transform;
            Quaternion q = Quaternion.Euler(0f, kok.eulerAngles.y, 0f), qi = Quaternion.Inverse(q);
            Vector3 org = kok.position;
            var nok = hz.gorsel.SelectMany(x => { var m = x.t.localToWorldMatrix; return x.m.vertices.Select(v => qi * (m.MultiplyPoint3x4(v) - org)); }).ToList();
            var gb = new Bounds(nok[0], Vector3.zero); foreach (var p in nok) gb.Encapsulate(p);
            var carp = h.kok.GetComponentsInChildren<Collider>(false).Where(CarpistiriciTarama.Etkin).ToList();
            bool Bizim(Collider c) => c.transform.IsChildOf(kok);
            var prob = new List<GameObject>();
            foreach (var (gt, gm2) in hz.gorsel)
            {
                var pg = new GameObject("__gorsel_prob") { hideFlags = HideFlags.HideAndDontSave, layer = CarpistiriciTarama.ProbKatmani };
                pg.transform.SetParent(gt, false);
                pg.AddComponent<MeshCollider>().sharedMesh = gm2;
                prob.Add(pg);
            }
            Physics.SyncTransforms();
            int neden = 0;
            bool ev = h.tur == "ev";
            float[] oranlar = ev ? new[] { -0.4f, -0.2f, 0f, 0.2f, 0.4f } : new[] { -0.3f, 0f, 0.3f };
            var satirlar = new List<string>();
            for (int k = 0; k < 4; k++)
            {
                Vector3 n = k == 0 ? Vector3.left : k == 1 ? Vector3.right : k == 2 ? Vector3.back : Vector3.forward;
                Vector3 la = k < 2 ? Vector3.forward : Vector3.right;
                float ext = Mathf.Abs(Vector3.Dot(gb.extents, n)), yar = Mathf.Abs(Vector3.Dot(gb.extents, la));
                Vector3 dir = q * -n;
                foreach (float u in oranlar)
                {
                    o.hat++;
                    Vector3 f = gb.center + la * (u * yar) + n * (ext + 1.6f);
                    Vector3 s = org + q * f;
                    // başlangıç zemini
                    string Kisa(Collider c) => c == null ? "-" : (c.transform.parent != null ? c.transform.parent.name + "/" : "") + c.name;
                    if (!Physics.Raycast(new Vector3(s.x, org.y + gb.min.y + 2.5f, s.z), Vector3.down, out RaycastHit zh, 6f, engelMaske, QueryTriggerInteraction.Ignore) || zh.normal.y < 0.6f)
                    {
                        o.dolu++;
                        if (neden++ < 3) satirlar.Add($"    baslangic zemini yok/egik: {s:F1} ilk isabet {Kisa(zh.collider)} n.y {zh.normal.y:F2}");
                        continue;
                    }
                    Vector3 ayak = zh.point + Vector3.up * 0.03f;
                    var dolu = Physics.OverlapCapsule(ayak + Vector3.up * (r + 0.05f), ayak + Vector3.up * (boy - r), r - 0.03f, engelMaske, QueryTriggerInteraction.Ignore);
                    if (dolu.Length > 0)
                    {
                        o.dolu++;
                        if (neden++ < 3) satirlar.Add($"    baslangic dolu: {ayak:F1} {string.Join(", ", dolu.Take(3).Select(Kisa))}");
                        continue;
                    }
                    // yol başka bir şeyle kapalı mı (hedefin görseline varmadan)
                    Vector3 a1 = ayak + Vector3.up * (r + cc.stepOffset + 0.02f), a2 = ayak + Vector3.up * (boy - r);
                    float dGorsel = Physics.CapsuleCast(a1, a2, r - 0.03f, dir, out RaycastHit gh, 12f, 1 << CarpistiriciTarama.ProbKatmani, QueryTriggerInteraction.Collide) ? gh.distance : 12f;
                    float dBaska = Physics.CapsuleCastAll(a1, a2, r - 0.03f, dir, 12f, engelMaske, QueryTriggerInteraction.Ignore).Where(x => !Bizim(x.collider)).Select(x => x.distance).DefaultIfEmpty(99f).Min();
                    if (dBaska < dGorsel - 0.05f) { o.engel++; continue; }
                    // ışınla, it
                    cc.enabled = false;
                    fpc.transform.position += ayak - new Vector3(fpc.transform.position.x, fpc.transform.position.y + cc.center.y - boy * 0.5f, fpc.transform.position.z);
                    fpc.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                    cc.enabled = true;
                    Physics.SyncTransforms();
                    var isinS = GozIsinlari(goz.position, dir, kok, oyunMaske, ev);
                    int dur = 0;
                    for (int i = 0; i < 500 && dur < 3; i++)
                    {
                        Vector3 once = fpc.transform.position;
                        cc.Move(dir * 0.03f + Vector3.down * 0.02f);
                        dur = Vector3.Dot(fpc.transform.position - once, dir) < 0.001f ? dur + 1 : 0;
                    }
                    Physics.SyncTransforms();
                    o.durdu++;
                    Vector3 alt = fpc.transform.position + cc.center - Vector3.up * (boy * 0.5f);
                    float gB = Bosluk(alt, dir, r, boy, 1 << CarpistiriciTarama.ProbKatmani, null);
                    float cB = Bosluk(alt, dir, r, boy, 0, carp);
                    float bB = Bosluk(alt, dir, r, boy, engelMaske, null, x => !Bizim(x));
                    if (bB < cB - 0.02f) { o.baska++; satirlar.Add($"    {"-x+x-z+z".Substring(k * 2, 2)} u={u:+0.0;-0.0;0.0}: baska engel durdurdu ({bB:F2} < {cB:F2})"); continue; }
                    o.bosluk.Add(gB); o.carpBosluk.Add(cB);
                    var isinP = GozIsinlari(goz.position, dir, kok, oyunMaske, ev);
                    foreach (var (fark, boyunca, tur) in isinS.Concat(isinP))
                    {
                        o.isin++;
                        if (tur <= 2 && Mathf.Abs(boyunca) <= 0.05f) o.isinBoyuncaTamam++;
                        if (tur == 0) { o.isinTamam++; o.isinFark.Add(fark); }
                        else if (tur == 1) { o.isinErken++; o.isinFark.Add(fark); }
                        else if (tur == 2) { o.isinGec++; o.isinFark.Add(fark); }
                        else if (tur == 3) o.isinGecti++;
                        else o.isinEngel++;
                    }
                    if (gB > 0.15f || gB < -0.03f) satirlar.Add($"    {"-x+x-z+z".Substring(k * 2, 2)} u={u:+0.0;-0.0;0.0}: gorsele bosluk {gB:F2} m (carpistiriciya {cB:F2})");
                }
            }
            CarpistiriciTarama.ProbSil(prob);
            string Ist(List<float> l) => l.Count == 0 ? "-" : $"min {l.Min():F2} medyan {l.OrderBy(x => x).ElementAt(l.Count / 2):F2} max {l.Max():F2}";
            L($"-- [{h.tur}] {SehirCarpistirici.Yol(kok)} ({h.kaynak}): hat {o.hat}, olculen {o.bosluk.Count}, yol kapali {o.engel}, baslangic dolu {o.dolu}, baska engel {o.baska}");
            L($"   durunca kapsul yuzeyi -> GORUNEN yuzey: {Ist(o.bosluk)} | -> carpistirici: {Ist(o.carpBosluk)}");
            L($"   goz isinlari {o.isin}: yuzeye dik 5 cm icinde {o.isinTamam} (isin boyunca 5 cm icinde {o.isinBoyuncaTamam}), carpistirici once (gorunmez) {o.isinErken}, gorsel once (mermi gorsele gomulur) {o.isinGec}, icinden gecti {o.isinGecti}, baska nesne once {o.isinEngel}; dik fark {Ist(o.isinFark)}");
            foreach (var s in satirlar) L(s);
            string g = h.tur + " / " + h.kaynak;
            if (!genel.TryGetValue(g, out var t)) genel[g] = t = new Ozet();
            t.hat += o.hat; t.engel += o.engel; t.dolu += o.dolu; t.durdu += o.durdu; t.baska += o.baska; t.bosluk.AddRange(o.bosluk); t.carpBosluk.AddRange(o.carpBosluk);
            t.isin += o.isin; t.isinTamam += o.isinTamam; t.isinErken += o.isinErken; t.isinGec += o.isinGec; t.isinGecti += o.isinGecti; t.isinEngel += o.isinEngel; t.isinFark.AddRange(o.isinFark); t.isinBoyuncaTamam += o.isinBoyuncaTamam;
        }
        // koşarak zıplayıp aracın üstüne çıkılabiliyor mu (eski ve yeni sahne karşılaştırması için)
        L("\n== ZIPLAMA (kosu 9 m/sn, ziplama 1.2 m; arac yuzune 0.5 / 1.0 / 1.5 m kala zipla; ayak baslangictan 0.5 m yukarida kalirsa 'cikti')");
        int zDene = 0, zCikti = 0;
        foreach (var hz in hazir.Where(x => x.h.tur == "arac"))
        {
            var kok = hz.h.kok.transform;
            Quaternion q = Quaternion.Euler(0f, kok.eulerAngles.y, 0f), qi = Quaternion.Inverse(q);
            Vector3 org = kok.position;
            var nok = hz.gorsel.SelectMany(x => { var m = x.t.localToWorldMatrix; return x.m.vertices.Select(v => qi * (m.MultiplyPoint3x4(v) - org)); }).ToList();
            var gb = new Bounds(nok[0], Vector3.zero); foreach (var p in nok) gb.Encapsulate(p);
            var cikilan = new List<string>();
            for (int k = 0; k < 4; k++)
            {
                Vector3 n = k == 0 ? Vector3.left : k == 1 ? Vector3.right : k == 2 ? Vector3.back : Vector3.forward;
                float ext = Mathf.Abs(Vector3.Dot(gb.extents, n));
                Vector3 dir = q * -n;
                foreach (float zip in new[] { 0.5f, 1.0f, 1.5f })
                {
                    Vector3 s = org + q * (gb.center + n * (ext + r + 3.0f));
                    if (!Physics.Raycast(new Vector3(s.x, org.y + gb.min.y + 2.5f, s.z), Vector3.down, out RaycastHit zh, 6f, engelMaske, QueryTriggerInteraction.Ignore) || zh.normal.y < 0.6f) continue;
                    Vector3 ayak = zh.point + Vector3.up * 0.03f;
                    if (Physics.CheckCapsule(ayak + Vector3.up * (r + 0.05f), ayak + Vector3.up * (boy - r), r - 0.03f, engelMaske, QueryTriggerInteraction.Ignore)) continue;
                    cc.enabled = false;
                    fpc.transform.position += ayak - new Vector3(fpc.transform.position.x, fpc.transform.position.y + cc.center.y - boy * 0.5f, fpc.transform.position.z);
                    cc.enabled = true;
                    Physics.SyncTransforms();
                    zDene++;
                    float vy = -2f, dt = 1f / 60f;
                    bool zipladi = false;
                    for (int i = 0; i < 150; i++)
                    {
                        float kalan = 3.0f - Vector3.Dot(fpc.transform.position - (ayak + Vector3.up * (fpc.transform.position.y - ayak.y)), dir);
                        if (!zipladi && kalan <= zip) { vy = Mathf.Sqrt(2f * 15f * 1.2f); zipladi = true; }
                        cc.Move((dir * 9f + Vector3.up * vy) * dt);
                        vy = cc.isGrounded && vy < 0f ? -2f : vy - 15f * dt;
                    }
                    float yuk = fpc.transform.position.y + cc.center.y - boy * 0.5f - ayak.y;
                    if (yuk > 0.5f) { zCikti++; cikilan.Add($"{"-x+x-z+z".Substring(k * 2, 2)}@{zip:F1}: {yuk:F2} m"); }
                }
            }
            if (cikilan.Count > 0) L($"   {SehirCarpistirici.Yol(kok)} ustune cikildi: {string.Join(", ", cikilan)}");
        }
        L($"   toplam deneme {zDene}, ustune cikilan {zCikti}");

        if (kotuIsin.Count > 0) { L("\n== en kotu goz isinlari (dik < -0.30 m, ilk 40; konumlar hedefin yerel cercevesinde)"); foreach (var s in kotuIsin) L(s); }
        L("\n== OZET (bosluk: oyuncu kapsulunun yuzeyi ile en yakin GORUNEN yuzey arasi; ideal ~ skinWidth 0.02)");
        foreach (var kv in genel)
        {
            var t = kv.Value;
            int buyuk = t.bosluk.Count(x => x > 0.15f), giren = t.bosluk.Count(x => x < -0.03f);
            string Ist(List<float> l) => l.Count == 0 ? "-" : $"min {l.Min():F2} medyan {l.OrderBy(x => x).ElementAt(l.Count / 2):F2} p90 {l.OrderBy(x => x).ElementAt((int)(0.9f * (l.Count - 1))):F2} max {l.Max():F2}";
            L($"{kv.Key}: hat {t.hat}, olculen {t.bosluk.Count} (yol kapali {t.engel}, dolu {t.dolu}, baska engel {t.baska})");
            L($"   gorunen yuzeye bosluk {Ist(t.bosluk)}; >15 cm gorunmez duvar {buyuk}, <-3 cm gorsele girme {giren}");
            int gecerli = t.isin - t.isinEngel;
            L($"   goz isinlari {t.isin}: yuzeye dik 5 cm icinde {t.isinTamam} (%{(gecerli > 0 ? 100f * t.isinTamam / gecerli : 0):F0}; isin boyunca %{(gecerli > 0 ? 100f * t.isinBoyuncaTamam / gecerli : 0):F0}), carpistirici once {t.isinErken}, gorsel once {t.isinGec}, icinden gecti {t.isinGecti}, baska nesne once {t.isinEngel}; dik fark {Ist(t.isinFark)}");
            var hepsiFark = t.isinFark;
            if (hepsiFark.Count > 0) L($"   (5 cm disindaki isinlarin dik farki: erken p90 {Yuzde(hepsiFark.Where(x => x < -0.05f).ToList(), 0.1f)} / gec p90 {Yuzde(hepsiFark.Where(x => x > 0.05f).ToList(), 0.9f)})");
        }
    }

    static readonly List<string> kotuIsin = new List<string>();

    static string Yuzde(List<float> l, float p) => l.Count == 0 ? "-" : l.OrderBy(x => x).ElementAt(Mathf.Clamp((int)(p * (l.Count - 1)), 0, l.Count - 1)).ToString("F2");

    // kapsülün yüzeyinden önündeki yüzeye en kısa yatay mesafe (ileri yönün ±60°'si, bütün boy)
    static float Bosluk(Vector3 alt, Vector3 dir, float r, float boy, int maske, List<Collider> liste, Func<Collider, bool> suz = null)
    {
        float en = float.PositiveInfinity;
        for (float y = 0.05f; y <= boy - 0.05f; y += 0.1f)
        {
            float dy = y < r ? r - y : y > boy - r ? y - (boy - r) : 0f;
            float rEtkin = Mathf.Sqrt(Mathf.Max(0f, r * r - dy * dy));
            Vector3 p = alt + Vector3.up * y;
            for (int a = -60; a <= 60; a += 5)
            {
                Vector3 d = Quaternion.AngleAxis(a, Vector3.up) * dir;
                float mesafe = float.PositiveInfinity;
                if (liste != null) { foreach (var c in liste) if (c.Raycast(new Ray(p, d), out RaycastHit hc, 5f)) mesafe = Mathf.Min(mesafe, hc.distance); }
                else
                    foreach (var hh in Physics.RaycastAll(p, d, 5f, maske, QueryTriggerInteraction.Collide))
                        if (suz == null || suz(hh.collider)) mesafe = Mathf.Min(mesafe, hh.distance);
                en = Mathf.Min(en, mesafe - rEtkin);
            }
        }
        return en;
    }

    // gözden hedefe ışınlar: ilk oyun isabeti görünen yüzeyden ne kadar uzakta (yüzey normali yönünde; sıyırarak giden ışında
    // boyunca fark abartılı çıkıyor) -> 0 tamam (5 cm içi), 1 çarpıştırıcı önde, 2 görsel önde, 3 içinden geçti, 4 başka nesne önde
    static List<(float, float, int)> GozIsinlari(Vector3 goz, Vector3 dir, Transform kok, int oyunMaske, bool ev)
    {
        var l = new List<(float, float, int)>();
        Vector3 sag = Vector3.Cross(Vector3.up, dir);
        foreach (float pitch in ev ? new[] { -30f, -12f, 0f, 15f, 35f, 55f } : new[] { -40f, -25f, -12f, 0f, 10f })
            foreach (float yaw in new[] { -25f, -12f, 0f, 12f, 25f })
            {
                Vector3 d = Quaternion.AngleAxis(yaw, Vector3.up) * (Quaternion.AngleAxis(-pitch, sag) * dir);
                if (!Physics.Raycast(goz, d, out RaycastHit hv, 60f, 1 << CarpistiriciTarama.ProbKatmani, QueryTriggerInteraction.Collide)) continue;
                if (!Physics.Raycast(goz, d, out RaycastHit hg, 60f, oyunMaske, QueryTriggerInteraction.Ignore)) { l.Add((0f, 0f, 3)); continue; }
                if (hg.collider.transform.IsChildOf(kok))
                {
                    float boyunca = hg.distance - hv.distance;
                    float dik = boyunca * Mathf.Abs(Vector3.Dot(d, hv.normal));
                    l.Add((dik, boyunca, Mathf.Abs(dik) <= 0.05f ? 0 : dik < 0f ? 1 : 2));
                    if (dik < -0.3f && kotuIsin.Count < 40)
                        kotuIsin.Add($"      {kok.name}: dik {dik:F2} boyunca {boyunca:F2} pitch {pitch} yaw {yaw}; carp {hg.collider.name}/{(hg.collider is MeshCollider mc2 && mc2.sharedMesh != null ? mc2.sharedMesh.name : hg.collider.GetType().Name)} {kok.InverseTransformPoint(hg.point):F2} | gorsel {hv.collider.transform.parent.name} {kok.InverseTransformPoint(hv.point):F2} n {kok.InverseTransformDirection(hv.normal):F2}");
                }
                else l.Add((0f, 0f, hg.distance < hv.distance - 0.05f ? 4 : 3));
            }
        return l;
    }
}
