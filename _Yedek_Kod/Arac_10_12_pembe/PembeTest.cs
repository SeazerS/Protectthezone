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
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 10.12 kullanici "zeminde bazi objeler pembe kaliyor (doku yuklenmiyor), zombi parcalari yere dusunce pembe oluyor".
// 1) Sahnedeki butun cizicilerin malzemeleri (yok edilmis / bos / hata shader'i / desteklenmeyen shader) taranir, oynamadan once ve 8 sn sonra.
// 2) Her zombi turu oldurulup patlamayla parcalanir; parcalarin malzemeleri zombi silinmeden (1 sn) ve silindikten sonra (6.5 sn) denetlenir,
//    kareler alinip macenta / pembe piksel orani olculur. -pbOut <klasor> [-pbSahne <yol>]
public static class PembeTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static int adimBas;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    public static void Run()
    {
        cikti = Arg("-pbOut") ?? "E:/ptz_out/pembe";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-pbSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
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

    // ------------------------------------------------------------ malzeme sagligi
    static string Yol(Transform t)
    {
        var l = new List<string>();
        for (int i = 0; t != null && i < 5; i++, t = t.parent) l.Add(t.name);
        l.Reverse();
        return string.Join("/", l);
    }

    // 0 saglam; 1 yok edilmis / bos; 2 shader yok ya da hata shader'i; 3 desteklenmiyor
    static int Durum(Material m, out string neden)
    {
        neden = "";
        if (ReferenceEquals(m, null)) { neden = "bos"; return 1; }
        if (m == null) { neden = "YOK EDILMIS"; return 1; }
        var sh = m.shader;
        if (sh == null) { neden = "shader yok"; return 2; }
        if (sh.name.Contains("InternalError") || sh.name == "Hidden/InternalErrorShader") { neden = "hata shader'i"; return 2; }
        if (!sh.isSupported) { neden = "shader desteklenmiyor: " + sh.name; return 3; }
        if (!UrpUyumlu(m)) { neden = "URP'de cizilmeyen shader (pembe): " + sh.name; return 4; }
        return 0;
    }

    static readonly UnityEngine.Rendering.ShaderTagId[] uygunEtiket =
    {
        new UnityEngine.Rendering.ShaderTagId("UniversalForward"), new UnityEngine.Rendering.ShaderTagId("UniversalForwardOnly"),
        new UnityEngine.Rendering.ShaderTagId("SRPDefaultUnlit"), new UnityEngine.Rendering.ShaderTagId("UniversalGBuffer"),
        new UnityEngine.Rendering.ShaderTagId("Universal2D"), new UnityEngine.Rendering.ShaderTagId("Unlit"), default,
    };
    static readonly UnityEngine.Rendering.ShaderTagId lightMode = new UnityEngine.Rendering.ShaderTagId("LightMode");
    static readonly Dictionary<Shader, bool> uyumOnbellek = new Dictionary<Shader, bool>();
    static bool UrpUyumlu(Material m)
    {
        var sh = m.shader;
        if (uyumOnbellek.TryGetValue(sh, out bool v)) return v;
        bool uyumlu = false;
        int n = m.passCount;
        for (int i = 0; i < n && !uyumlu; i++)
        {
            var t = sh.FindPassTagValue(i, lightMode);
            foreach (var u in uygunEtiket) if (t == u) { uyumlu = true; break; }
        }
        // gecis yoksa (ornegin yalniz alt shader / yedek) zararsiz say
        if (n == 0) uyumlu = true;
        uyumOnbellek[sh] = uyumlu;
        return uyumlu;
    }

    static void Tara(string etiket)
    {
        int cizici = 0, sorunlu = 0;
        var gruplar = new Dictionary<string, List<string>>();
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (r is ParticleSystemRenderer psr && psr.renderMode == ParticleSystemRenderMode.None) continue;
            cizici++;
            var ms = r.sharedMaterials;
            if (ms.Length == 0) continue;
            for (int i = 0; i < ms.Length; i++)
            {
                int d = Durum(ms[i], out string neden);
                if (d == 0) continue;
                // bos yuva: render edilen alt ag yoksa zararsiz
                if (d == 1 && neden == "bos")
                {
                    var mf = r.GetComponent<MeshFilter>(); var smr = r as SkinnedMeshRenderer;
                    int alt = smr != null && smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 0;
                    if (i >= alt) continue;
                }
                sorunlu++;
                string anahtar = neden + (ms[i] != null && !ReferenceEquals(ms[i], null) ? " | " + ms[i].name : "");
                if (!gruplar.TryGetValue(anahtar, out var l)) gruplar[anahtar] = l = new List<string>();
                l.Add(Yol(r.transform) + (r.gameObject.activeInHierarchy ? "" : " (kapali)"));
            }
        }
        L($"TARAMA {etiket}: {cizici} cizici, sorunlu malzeme yuvasi {sorunlu}, ayri sorun {gruplar.Count}");
        foreach (var kv in gruplar.OrderByDescending(x => x.Value.Count).Take(25))
            L($"   {kv.Value.Count} x {kv.Key}  ornek: {string.Join(" ; ", kv.Value.Distinct().Take(3))}");
    }

    // ------------------------------------------------------------ goruntu
    static float PembeOrani(Texture2D t)
    {
        var px = t.GetPixels32();
        int n = 0;
        foreach (var p in px)
            if (p.r > 150 && p.b > 150 && p.g < p.r - 70 && p.g < p.b - 70 && Mathf.Abs(p.r - p.b) < 90) n++;
        return n / (float)px.Length;
    }

    static float Cek(string ad, Vector3 hedef, Vector3 yon, float uzak)
    {
        var go = new GameObject("TestKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.02f; c.fieldOfView = 35f;
        go.transform.position = hedef - yon.normalized * uzak;
        go.transform.rotation = Quaternion.LookRotation(yon, Vector3.up);
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        float oran = PembeOrani(tex);
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(84));
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        return oran;
    }

    // ------------------------------------------------------------ akis
    class Deneme { public string ad; public Dusman d; public GameObject hedef; public Vector3 yer; public float oldurZaman; public List<GameObject> parcalar = new List<GameObject>(); }
    static readonly List<Deneme> denemeler = new List<Deneme>();

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        rt = new RenderTexture(960, 540, 24);
        L("sahne " + (Arg("-pbSahne") ?? "KarantinaSokagi") + ", oyuncu " + (FirstPersonController.Aktif != null ? FirstPersonController.Aktif.transform.position.ToString("F1") : "-"));
        if (Environment.GetCommandLineArgs().Contains("-pbGezi"))
        {
            Sonra(60, () => Tara("gezi oncesi (2 sn)"));
            Sonra(1, GeziKur);
            return;
        }
        Sonra(60, () => Tara("oynamadan once (2 sn)"));
        Sonra(1, ZombileriDogur);
        Sonra(45, Oldur);
        Sonra(30, () => Denetle("1.0 sn", 1));
        Sonra(150, () => Denetle("5.5 sn (zombi silindikten sonra)", 2));
        Sonra(1, () => Tara("parcalanmadan sonra"));
    }

    // ------------------------------------------------------------ gezi
    static List<Vector3> geziNoktalari;
    static int geziIndeks, geziBulunan, geziKare;
    static readonly Dictionary<string, int> geziKaynaklar = new Dictionary<string, int>();

    static void GeziKur()
    {
        gm.StopAllCoroutines();
        foreach (var dz in Object.FindObjectsOfType<Dusman>()) Object.Destroy(dz.gameObject);
        var tri = NavMesh.CalculateTriangulation();
        var b = new Bounds(tri.vertices[0], Vector3.zero);
        foreach (var v in tri.vertices) b.Encapsulate(v);
        float adim = float.Parse(Arg("-pbAdim") ?? "6", IC);
        geziNoktalari = new List<Vector3>();
        for (float x = b.min.x; x <= b.max.x; x += adim)
            for (float z = b.min.z; z <= b.max.z; z += adim)
                if (NavMesh.SamplePosition(new Vector3(x, b.center.y, z), out var h, Mathf.Max(1.2f, b.extents.y + 2f), NavMesh.AllAreas) && !geziNoktalari.Any(q => (q - h.position).sqrMagnitude < adim * adim * 0.5f)) geziNoktalari.Add(h.position);
        // oyuncunun kendi cevresi de
        L($"gezi: yurume agi {b.size.x:F0} x {b.size.z:F0} m, {geziNoktalari.Count} nokta x 4 yon, adim {adim} m");
        geziIndeks = 0;
        Sonra(1, GeziAdimi);
    }

    // -pbLod: butun LOD gruplari sirayla 0 / 1 / 2. seviyeye ZORLANIR (dusuk kalitede uzak olmayan nesneler de LOD1 / LOD2 cizer)
    static LODGroup[] lodGruplari;
    static string lodEtiket = "";
    static void LodZorla(int seviye)
    {
        lodEtiket = seviye < 0 ? "" : "L" + seviye + " ";
        if (lodGruplari == null) return;
        foreach (var g in lodGruplari)
        {
            if (g == null) continue;
            g.ForceLOD(seviye < 0 ? -1 : Mathf.Min(seviye, g.lodCount - 1));
        }
    }

    static void GeziAdimi()
    {
        int son = Mathf.Min(geziNoktalari.Count, geziIndeks + 25);
        bool lodModu = Environment.GetCommandLineArgs().Contains("-pbLod");
        if (lodModu && lodGruplari == null) lodGruplari = Object.FindObjectsOfType<LODGroup>();
        int[] seviyeler = lodModu ? new[] { 0, 1, 2 } : new[] { -1 };
        for (; geziIndeks < son; geziIndeks++)
        {
            Vector3 p = geziNoktalari[geziIndeks] + Vector3.up * 1.6f;
            foreach (int lv in seviyeler)
            {
                if (lodModu) LodZorla(lv);
                for (int e = 0; e < 2; e++)
                    for (int y = 0; y < 4; y++)
                    {
                        Quaternion rot = Quaternion.Euler(e == 0 ? 12f : 38f, y * 90f + 45f, 0f);
                        float oran = GeziKarePembe(p, rot, out Vector2 orta);
                        geziKare++;
                        if (oran > 0.0003f) GeziBulgu(p, rot, oran, orta);
                        // dogrulama: her 40. kare kaydedilir, parlaklik izlenir
                        if (geziKare % 40 == 1) { var ornek = lastOrnek; if (ornek != null) { File.WriteAllBytes(Path.Combine(cikti, $"ornek_{geziKare:0000}.jpg"), ornek.EncodeToJPG(70)); } }
                    }
            }
        }
        if (lodModu) LodZorla(-1);
        if (geziIndeks < geziNoktalari.Count) Sonra(1, GeziAdimi);
        else
        {
            L($"GEZI BITTI: {geziKare} kare, pembe iceren {geziBulunan}; parlaklik ort {(geziParlaklikToplam / Mathf.Max(1, geziKare)).ToString("F1", IC)} (en az {geziParlakMin.ToString("F1", IC)}, en cok {geziParlakMax.ToString("F1", IC)})");
            foreach (var kv in geziKaynaklar.OrderByDescending(x => x.Value)) L($"   {kv.Value} kare: {kv.Key}");
            Kontrol(geziBulunan == 0, $"gezide pembe goruntu {geziBulunan} (kapi 0)");
        }
    }

    static float GeziKarePembe(Vector3 p, Quaternion rot, out Vector2 orta)
    {
        var go = new GameObject("GeziKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.05f; c.fieldOfView = 80f;
        go.transform.SetPositionAndRotation(p, rot);
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        var px = tex.GetPixels32();
        int n = 0; long sx = 0, sy = 0;
        for (int i = 0; i < px.Length; i++)
        {
            var q = px[i];
            if (q.r > 150 && q.b > 150 && q.g < q.r - 70 && q.g < q.b - 70 && Mathf.Abs(q.r - q.b) < 90) { n++; sx += i % rt.width; sy += i / rt.width; }
        }
        orta = n > 0 ? new Vector2(sx / (float)n / rt.width, sy / (float)n / rt.height) : Vector2.zero;
        float par = 0f; for (int i = 0; i < px.Length; i += 97) par += (px[i].r + px[i].g + px[i].b) / 3f; par /= (px.Length / 97f);
        geziParlaklikToplam += par; geziParlakMin = Mathf.Min(geziParlakMin, par); geziParlakMax = Mathf.Max(geziParlakMax, par);
        lastOrnek = geziKare % 40 == 0 ? tex : null;
        lastTex = n > 0 ? tex : null;
        if (n == 0 && lastOrnek != tex) Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        return n / (float)px.Length;
    }
    static Texture2D lastTex, lastOrnek;
    static float geziParlaklikToplam, geziParlakMin = 999f, geziParlakMax;

    static void GeziBulgu(Vector3 p, Quaternion rot, float oran, Vector2 orta)
    {
        geziBulunan++;
        string ad = $"gezi_{geziBulunan:000}";
        if (lastTex != null) { File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), lastTex.EncodeToJPG(84)); Object.DestroyImmediate(lastTex); lastTex = null; }
        // pembe piksel agirlik merkezinden isin: hangi nesne
        var go = new GameObject("GeziIsin");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam); c.fieldOfView = 80f;
        go.transform.SetPositionAndRotation(p, rot);
        c.aspect = rt.width / (float)rt.height;
        Ray ray = c.ViewportPointToRay(new Vector3(orta.x, orta.y, 0f));
        Object.DestroyImmediate(go);
        string kaynak = lodEtiket + "isin bir seye degmedi";
        if (Physics.Raycast(ray, out var h, 120f, ~0, QueryTriggerInteraction.Ignore))
        {
            var r = h.collider.GetComponentInChildren<Renderer>() ?? h.collider.GetComponentInParent<Renderer>();
            string mal = r != null ? string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "BOS")) : "-";
            kaynak = $"{lodEtiket}{Yol(h.collider.transform)} [{(r != null ? r.GetType().Name : "-")}] malzeme {mal} uzak {h.distance:F1} m";
        }
        L($"PEMBE {ad}: konum {p.ToString("F1")}, yon {rot.eulerAngles.y:F0}, oran {(oran * 100f).ToString("F3", IC)}% -> {kaynak}");
        geziKaynaklar.TryGetValue(kaynak, out int say);
        geziKaynaklar[kaynak] = say + 1;
    }

    static void ZombileriDogur()
    {
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        var prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null && p.GetComponent<Dusman>() != null).OrderBy(p => p.name).ToList();
        var oyuncu = FirstPersonController.Aktif != null ? FirstPersonController.Aktif.transform : cam.transform;
        Vector3 ileri = Vector3.ProjectOnPlane(oyuncu.forward, Vector3.up).normalized;
        Vector3 yan = Vector3.Cross(Vector3.up, ileri);
        for (int i = 0; i < prefablar.Count; i++)
        {
            Vector3 p = oyuncu.position + ileri * 7f + yan * ((i - (prefablar.Count - 1) * 0.5f) * 2.6f);
            if (NavMesh.SamplePosition(p, out var h, 6f, NavMesh.AllAreas)) p = h.position;
            var go = Object.Instantiate(prefablar[i], p, Quaternion.LookRotation(-ileri));
            var d = go.GetComponent<Dusman>();
            var hedef = new GameObject("_pb_hedef"); hedef.transform.position = p + ileri * 30f;
            d.DusmanBelirtec(hedef);
            denemeler.Add(new Deneme { ad = prefablar[i].name, d = d, hedef = hedef, yer = p });
        }
        L($"zombi turleri {denemeler.Count}: {string.Join(", ", denemeler.Select(x => x.ad))}");
    }

    static void Oldur()
    {
        foreach (var t in denemeler)
        {
            if (t.d == null) continue;
            var oncekiler = new HashSet<GameObject>(Object.FindObjectsOfType<KopanParca>().Select(k => k.gameObject));
            t.oldurZaman = Time.time;
            Vector3 merkez = t.d.transform.position + Vector3.up * 1.0f;
            t.d.Death();
            Parcalanma.Patlama(t.d, merkez, 3f);
            t.parcalar = Object.FindObjectsOfType<KopanParca>().Select(k => k.gameObject).Where(g => !oncekiler.Contains(g)).ToList();
            L($"{t.ad}: oldu, kopan parca {t.parcalar.Count}, GolgeZombi {(t.d.GetComponent<GolgeZombi>() != null ? "var" : "yok")}, ZirhliZombi {(t.d.GetComponent<ZirhliZombi>() != null ? "var" : "yok")}");
        }
    }

    static void Denetle(string etiket, int tur)
    {
        L($"---- parca denetimi {etiket}");
        foreach (var t in denemeler)
        {
            if (t.parcalar.Count == 0) continue;
            int sorun = 0, toplam = 0; string ornek = "";
            Vector3 merkez = Vector3.zero; int say = 0;
            foreach (var g in t.parcalar)
            {
                if (g == null) continue;
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        toplam++;
                        int d = Durum(ms[i], out string neden);
                        if (d != 0) { sorun++; if (ornek == "") ornek = $"{Yol(r.transform)}: {neden}"; }
                    }
                    merkez += r.bounds.center; say++;
                }
            }
            bool zombiVar = t.d != null;
            string durum = $"{t.ad}: zombi {(zombiVar ? "duruyor" : "silindi")}, parca malzeme yuvasi {toplam}, sorunlu {sorun}{(ornek != "" ? "  ornek " + ornek : "")}";
            // goruntu: parcalarin ortasindan, yandan
            float oran = -1f;
            if (say > 0)
            {
                merkez /= say;
                oran = Cek($"parca_{t.ad.Replace(' ', '_')}_{tur}", merkez, new Vector3(0.3f, -0.25f, 1f), 1.3f);
            }
            Kontrol(sorun == 0 && (oran < 0f || oran < 0.004f), durum + $"; pembe piksel orani {(oran * 100f).ToString("F2", IC)}%");
        }
    }
}
