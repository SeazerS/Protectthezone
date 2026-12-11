using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 10.12 "zeminde bazi objeler pembe kaliyor". Baska bir testle BIRLIKTE calisir (-pbBekci <dosya>):
// oyun boyunca her 0.5 sn butun aktif ciziciler (parcacik / iz dahil) malzeme saglig icin taranir (bos, yok edilmis, hata shader'i, desteklenmeyen,
// URP'de cizilmeyen shader, yok edilmis doku); her yeni sorun bir kez yazilir. Ek olarak her 1.5 sn ana kameranin gordugu kucuk bir kare macenta
// piksel orani icin olculur; yuksekse jpg kaydedilir ve pembe merkezden isin atilip kaynak nesne yazilir. Kayit dosyasi surekli guncellenir.
[InitializeOnLoad]
public static class PembeBekci
{
    static string dosya, klasor;
    static double sonTara, sonKare;
    static int taramaSayisi, kareSayisi, pembeKare, cizici;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly Dictionary<string, int> bulunan = new Dictionary<string, int>();
    static readonly Dictionary<string, int> mesajlar = new Dictionary<string, int>();
    static readonly HashSet<int> dokuTarandi = new HashSet<int>();
    static readonly HashSet<string> shaderlar = new HashSet<string>();
    static readonly List<Material> gecici = new List<Material>();
    static RenderTexture rt;
    static bool yazilmali;
    static double sonYazma;

    static PembeBekci()
    {
        var x = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(x, "-pbBekci");
        if (i < 0 || i + 1 >= x.Length) return;
        dosya = x[i + 1];
        klasor = Path.GetDirectoryName(dosya);
        if (!string.IsNullOrEmpty(klasor)) Directory.CreateDirectory(klasor);
        foreach (var f in Directory.GetFiles(klasor, Path.GetFileNameWithoutExtension(dosya) + "_*.jpg")) File.Delete(f);
        EditorApplication.update += Tick;
        Application.logMessageReceived += LogGeldi;
    }

    static string Sahne()
    {
        var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        return s.name;
    }

    static void L(string s) { sb.AppendLine($"[{EditorApplication.timeSinceStartup,7:F1} t{Time.time,7:F1} {Sahne()} k{Time.frameCount}] {s}"); yazilmali = true; }

    static void LogGeldi(string m, string st, LogType t)
    {
        if (t == LogType.Log) return;
        string ilk = (m ?? "").Split('\n')[0];
        string k = ilk.ToLowerInvariant();
        if (!(k.Contains("shader") || k.Contains("material") || k.Contains("texture") || k.Contains("malzeme") || k.Contains("pink") || k.Contains("variant") || k.Contains("missing"))) return;
        mesajlar.TryGetValue(ilk, out int n);
        mesajlar[ilk] = n + 1;
        if (n == 0) L("LOG[" + t + "] " + ilk);
    }

    static void Tick()
    {
        if (!Application.isPlaying) { Yaz(false); return; }
        double t = EditorApplication.timeSinceStartup;
        if (t - sonTara >= 0.5) { sonTara = t; try { Tara(); } catch (Exception e) { L("ISTISNA tara " + e.Message); } }
        if (t - sonKare >= 1.5) { sonKare = t; try { Kare(); } catch (Exception e) { L("ISTISNA kare " + e.Message); } }
        Yaz(false);
    }

    static void Yaz(bool zorla)
    {
        double t = EditorApplication.timeSinceStartup;
        bool vakit = yazilmali ? t - sonYazma >= 2.0 : t - sonYazma >= 10.0; // sorun yokken de 10 sn'de bir "calisiyorum" satiri
        if (!zorla && !vakit) return;
        sonYazma = t; yazilmali = false;
        try
        {
            var o = new StringBuilder();
            o.AppendLine($"PEMBE BEKCI: tarama {taramaSayisi}, son cizici {cizici}, kare {kareSayisi}, pembe kare {pembeKare}, ayri sorun {bulunan.Count}, shader cesidi {shaderlar.Count}");
            foreach (var kv in bulunan.OrderByDescending(q => q.Value)) o.AppendLine($"SORUN x{kv.Value}  {kv.Key}");
            o.AppendLine("---- olaylar");
            o.Append(sb);
            o.AppendLine("---- shader listesi: " + string.Join(", ", shaderlar.OrderBy(q => q)));
            File.WriteAllText(dosya, o.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }

    // ------------------------------------------------------------ malzeme sagligi
    static string Yol(Transform t)
    {
        var l = new List<string>();
        for (int i = 0; t != null && i < 5; i++, t = t.parent) l.Insert(0, t.name);
        return string.Join("/", l);
    }

    static string Kok(Renderer r)
    {
        string a = r.transform.root.name + "/" + r.name;
        a = System.Text.RegularExpressions.Regex.Replace(a, @"\(Clone\)|\s*\(\d+\)|\s*\d+$", "");
        return a;
    }

    static readonly UnityEngine.Rendering.ShaderTagId lightMode = new UnityEngine.Rendering.ShaderTagId("LightMode");
    static readonly UnityEngine.Rendering.ShaderTagId[] uygunEtiket =
    {
        new UnityEngine.Rendering.ShaderTagId("UniversalForward"), new UnityEngine.Rendering.ShaderTagId("UniversalForwardOnly"),
        new UnityEngine.Rendering.ShaderTagId("SRPDefaultUnlit"), new UnityEngine.Rendering.ShaderTagId("UniversalGBuffer"),
        new UnityEngine.Rendering.ShaderTagId("Universal2D"), new UnityEngine.Rendering.ShaderTagId("Unlit"), default,
    };
    static readonly Dictionary<Shader, bool> uyumOnbellek = new Dictionary<Shader, bool>();
    static bool UrpUyumlu(Shader sh, Material m)
    {
        if (uyumOnbellek.TryGetValue(sh, out bool v)) return v;
        bool uyumlu = false;
        int n = m.passCount;
        for (int i = 0; i < n && !uyumlu; i++)
        {
            var t = sh.FindPassTagValue(i, lightMode);
            foreach (var u in uygunEtiket) if (t == u) { uyumlu = true; break; }
        }
        if (n == 0) uyumlu = true;
        uyumOnbellek[sh] = uyumlu;
        return uyumlu;
    }

    // 0 saglam; aksi halde neden
    static string Durum(Material m)
    {
        if (ReferenceEquals(m, null)) return "BOS";
        if (m == null) return "YOK_EDILMIS";
        var sh = m.shader;
        if (sh == null) return "SHADER_YOK";
        shaderlar.Add(sh.name);
        if (sh.name.Contains("InternalError")) return "HATA_SHADER";
        if (!sh.isSupported) return "DESTEKLENMIYOR:" + sh.name;
        if (!UrpUyumlu(sh, m)) return "URP_DISI:" + sh.name;
        return null;
    }

    static void DokuDene(Material m, Renderer r)
    {
        if (m == null || !dokuTarandi.Add(m.GetInstanceID())) return;
        foreach (var ad in m.GetTexturePropertyNames())
        {
            var d = m.GetTexture(ad);
            // GetTexture yok edilmis dokuyu "sahte null" dondurur; atanmis ama yok olan doku icin ayri yol yok: yalniz isaret
            if (d == null && !ReferenceEquals(d, null)) Bildir(r, "DOKU_YOK_EDILMIS:" + ad, m, 0);
        }
    }

    static void Bildir(Renderer r, string neden, Material m, int yuva)
    {
        string mal = m == null ? "-" : ReferenceEquals(m, null) ? "-" : m.name;
        string anahtar = $"{neden} | {Kok(r)} | yuva{yuva} | {mal}";
        bulunan.TryGetValue(anahtar, out int n);
        bulunan[anahtar] = n + 1;
        if (n == 0)
        {
            string g = r.isVisible ? "gorunur" : "gorunmuyor";
            L($"YENI SORUN {anahtar} ({g}; yol {Yol(r.transform)}; konum {r.bounds.center.ToString("F1")})");
        }
    }

    static void Tara()
    {
        taramaSayisi++;
        var rs = Object.FindObjectsOfType<Renderer>();
        cizici = rs.Length;
        foreach (var r in rs)
        {
            if (r == null || !r.enabled) continue;
            var psr = r as ParticleSystemRenderer;
            if (psr != null && psr.renderMode == ParticleSystemRenderMode.None) continue;
            r.GetSharedMaterials(gecici);
            int alt = -1;
            if (psr != null)
            {
                var ps = psr.GetComponent<ParticleSystem>();
                alt = ps != null && ps.trails.enabled ? 2 : 1;
            }
            else
            {
                var smr = r as SkinnedMeshRenderer;
                if (smr != null) alt = smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : 0;
                else if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); alt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 0; }
            }
            for (int i = 0; i < gecici.Count; i++)
            {
                if (alt >= 0 && i >= alt) continue;
                string neden = Durum(gecici[i]);
                if (neden != null) { Bildir(r, neden, gecici[i], i); continue; }
                DokuDene(gecici[i], r);
            }
            if (r is MeshRenderer && alt == 0 && gecici.Count > 0) { /* mesh yok: cizilecek bir sey yok */ }
        }
    }

    // ------------------------------------------------------------ goruntu
    static Camera AnaKamera()
    {
        var c = Camera.main;
        if (c != null && c.isActiveAndEnabled && c.targetTexture == null) return c;
        foreach (var k in Camera.allCameras) if (k != null && k.isActiveAndEnabled && k.targetTexture == null && k.name != "PembeBekciKamera") return k;
        return null;
    }

    static void Kare()
    {
        var ana = AnaKamera();
        if (ana == null) return;
        kareSayisi++;
        if (rt == null) rt = new RenderTexture(640, 360, 24);
        var go = new GameObject("PembeBekciKamera") { hideFlags = HideFlags.HideAndDontSave };
        Texture2D tex = null;
        try
        {
            var c = go.AddComponent<Camera>();
            c.CopyFrom(ana);
            c.transform.SetPositionAndRotation(ana.transform.position, ana.transform.rotation);
            c.targetTexture = rt;
            c.Render();
            RenderTexture.active = rt;
            tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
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
            float oran = n / (float)px.Length;
            if (oran > 0.0003f)
            {
                pembeKare++;
                var orta = new Vector2(sx / (float)n / rt.width, sy / (float)n / rt.height);
                string ad = Path.GetFileNameWithoutExtension(dosya) + $"_{pembeKare:000}.jpg";
                if (pembeKare <= 40) File.WriteAllBytes(Path.Combine(klasor, ad), tex.EncodeToJPG(84));
                var isin = c.ViewportPointToRay(new Vector3(orta.x, orta.y, 0f));
                L($"PEMBE KARE {ad}: oran {(oran * 100f).ToString("F3", IC)}%, merkez ({orta.x:F2},{orta.y:F2}), kamera {ana.transform.position.ToString("F1")} -> {Kaynak(isin)}");
            }
        }
        finally
        {
            if (tex != null) Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }

    static string Kaynak(Ray isin)
    {
        var s = new StringBuilder();
        if (Physics.Raycast(isin, out var h, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            var r = h.collider.GetComponentInChildren<Renderer>() ?? h.collider.GetComponentInParent<Renderer>();
            string mal = r != null ? string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "BOS")) : "-";
            s.Append($"isin: {Yol(h.collider.transform)} malzeme {mal} uzak {h.distance:F1} m");
        }
        else s.Append("isin bir collider'a degmedi");
        // collider'siz cizicilerden isina en yakin kesisenler
        var aday = new List<(float d, Renderer r)>();
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            if (r == null || !r.enabled || !r.isVisible) continue;
            if (r.bounds.IntersectRay(isin, out float d) && d < 200f) aday.Add((d, r));
        }
        foreach (var a in aday.OrderBy(q => q.d).Take(4))
            s.Append($"; [{a.d:F1} m] {Yol(a.r.transform)} ({string.Join(",", a.r.sharedMaterials.Select(m => m != null ? m.name : "BOS"))})");
        return s.ToString();
    }
}
