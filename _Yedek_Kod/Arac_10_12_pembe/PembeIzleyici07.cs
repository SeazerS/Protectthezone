using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada derlenen TEST oyununa girer, gercek projeye / yayin build'ine konmaz): 10.12 "zeminde bazi objeler pembe kaliyor".
// OtoTest07 baslayinca eklenir ("-otoTest <klasor>"). Oyuncu surumunde (gercek golgelendirici varyantlariyla) her 1 sn: butun aktif ciziciler malzeme
// sagligi icin taranir (bos / yok edilmis / hata shader'i / desteklenmeyen / URP'de cizilmeyen), her 1.5 sn ana kameranin gordugu kucuk bir kare
// macenta piksel orani icin olculur (yuksekse jpg + isinla kaynak nesne). Sonuc: <klasor>\pembe_izle.txt (+ pembe_izle_NNN.jpg).
public class PembeIzleyici07 : MonoBehaviour
{
    string klasor, dosya;
    float sonTara, sonKare, sonYazma;
    int taramaSayisi, kareSayisi, pembeKare, cizici;
    bool yazilmali;
    RenderTexture rt;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    readonly StringBuilder sb = new StringBuilder();
    readonly Dictionary<string, int> bulunan = new Dictionary<string, int>();
    readonly HashSet<string> shaderlar = new HashSet<string>();
    readonly List<Material> gecici = new List<Material>();
    readonly Dictionary<Shader, bool> uyumOnbellek = new Dictionary<Shader, bool>();
    readonly HashSet<int> dokuTarandi = new HashSet<int>();

    public static PembeIzleyici07 Ornek;

    public static void Ekle(string klasor)
    {
        var go = new GameObject("PembeIzleyici07");
        DontDestroyOnLoad(go);
        var p = go.AddComponent<PembeIzleyici07>();
        p.klasor = klasor; p.dosya = Path.Combine(klasor, "pembe_izle.txt");
        Ornek = p;
    }

    // oyuncu surumunde zombi parcalari: parcalarin malzeme sagligi + parcalarin ortasindan yakin karede macenta orani (kopan parcalar yoksa "parca yok")
    public string ParcaDenetle(string etiket, out float oran, out int sorun, out int parcaSayisi)
    {
        oran = 0f; sorun = 0; parcaSayisi = 0;
        var parcalar = Object.FindObjectsOfType<KopanParca>();
        parcaSayisi = parcalar.Length;
        if (parcalar.Length == 0) return "parca yok";
        Vector3 merkez = Vector3.zero; int say = 0, toplam = 0; string ornek = "";
        foreach (var pc in parcalar)
            foreach (var r in pc.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(gecici);
                foreach (var m in gecici)
                {
                    toplam++;
                    string n = Durum(m);
                    if (n != null) { sorun++; if (ornek == "") ornek = $"{Yol(r.transform)}: {n}"; }
                }
                merkez += r.bounds.center; say++;
            }
        if (say > 0) merkez /= say;
        var ana = AnaKamera();
        if (ana != null)
        {
            if (rt == null) rt = new RenderTexture(640, 360, 24);
            var go = new GameObject("PembeIzleyiciKamera") { hideFlags = HideFlags.HideAndDontSave };
            Texture2D tex = null;
            try
            {
                var c = go.AddComponent<Camera>();
                c.CopyFrom(ana);
                c.nearClipPlane = 0.02f; c.fieldOfView = 35f;
                Vector3 yon = new Vector3(0.3f, -0.25f, 1f).normalized;
                c.transform.SetPositionAndRotation(merkez - yon * 1.6f, Quaternion.LookRotation(yon, Vector3.up));
                c.targetTexture = rt;
                c.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                var px = tex.GetPixels32();
                int n = 0;
                for (int i = 0; i < px.Length; i++)
                {
                    var q = px[i];
                    if (q.r > 150 && q.b > 150 && q.g < q.r - 70 && q.g < q.b - 70 && Mathf.Abs(q.r - q.b) < 90) n++;
                }
                oran = n / (float)px.Length;
                File.WriteAllBytes(Path.Combine(klasor, "parca_" + etiket.Replace(' ', '_') + ".jpg"), tex.EncodeToJPG(84));
            }
            finally
            {
                if (tex != null) Object.Destroy(tex);
                Object.Destroy(go);
            }
        }
        string s = $"{etiket}: parca {parcalar.Length}, malzeme yuvasi {toplam}, sorunlu {sorun}{(ornek != "" ? " ornek " + ornek : "")}, macenta {(oran * 100f).ToString("F3", IC)}%";
        L("PARCA " + s);
        return s;
    }

    void L(string s) { sb.AppendLine($"[{Time.realtimeSinceStartup,7:F1} {SahneAdi()} k{Time.frameCount}] {s}"); yazilmali = true; }
    static string SahneAdi() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

    void Update()
    {
        float t = Time.realtimeSinceStartup;
        if (t - sonTara >= 1f) { sonTara = t; try { Tara(); } catch (Exception e) { L("ISTISNA tara " + e.Message); } }
        if (t - sonKare >= 1.5f) { sonKare = t; try { Kare(); } catch (Exception e) { L("ISTISNA kare " + e.Message); } }
        Yaz(false);
    }

    void OnApplicationQuit() { Yaz(true); }

    void Yaz(bool zorla)
    {
        float t = Time.realtimeSinceStartup;
        bool vakit = yazilmali ? t - sonYazma >= 2f : t - sonYazma >= 10f;
        if (!zorla && !vakit) return;
        sonYazma = t; yazilmali = false;
        try
        {
            var o = new StringBuilder();
            o.AppendLine($"PEMBE IZLEYICI: tarama {taramaSayisi}, son cizici {cizici}, kare {kareSayisi}, pembe kare {pembeKare}, ayri sorun {bulunan.Count}, shader cesidi {shaderlar.Count}");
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
        return System.Text.RegularExpressions.Regex.Replace(a, @"\(Clone\)|\s*\(\d+\)|\s*\d+$", "");
    }

    static readonly UnityEngine.Rendering.ShaderTagId lightMode = new UnityEngine.Rendering.ShaderTagId("LightMode");
    static readonly UnityEngine.Rendering.ShaderTagId[] uygunEtiket =
    {
        new UnityEngine.Rendering.ShaderTagId("UniversalForward"), new UnityEngine.Rendering.ShaderTagId("UniversalForwardOnly"),
        new UnityEngine.Rendering.ShaderTagId("SRPDefaultUnlit"), new UnityEngine.Rendering.ShaderTagId("UniversalGBuffer"),
        new UnityEngine.Rendering.ShaderTagId("Universal2D"), new UnityEngine.Rendering.ShaderTagId("Unlit"), default,
    };

    bool UrpUyumlu(Shader sh, Material m)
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

    string Durum(Material m)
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

    void Bildir(Renderer r, string neden, Material m, int yuva)
    {
        string mal = m == null ? "-" : m.name;
        string anahtar = $"{neden} | {Kok(r)} | yuva{yuva} | {mal}";
        bulunan.TryGetValue(anahtar, out int n);
        bulunan[anahtar] = n + 1;
        if (n == 0) L($"YENI SORUN {anahtar} ({(r.isVisible ? "gorunur" : "gorunmuyor")}; yol {Yol(r.transform)}; konum {r.bounds.center.ToString("F1")})");
    }

    void Tara()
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
        }
    }

    void DokuDene(Material m, Renderer r)
    {
        if (m == null || !dokuTarandi.Add(m.GetInstanceID())) return;
        foreach (var ad in m.GetTexturePropertyNames())
        {
            var d = m.GetTexture(ad);
            if (d == null && !ReferenceEquals(d, null)) Bildir(r, "DOKU_YOK_EDILMIS:" + ad, m, 0);
        }
    }

    // ------------------------------------------------------------ goruntu
    static Camera AnaKamera()
    {
        var c = Camera.main;
        if (c != null && c.isActiveAndEnabled && c.targetTexture == null) return c;
        foreach (var k in Camera.allCameras) if (k != null && k.isActiveAndEnabled && k.targetTexture == null && k.name != "PembeIzleyiciKamera") return k;
        return null;
    }

    void Kare()
    {
        var ana = AnaKamera();
        if (ana == null) return;
        kareSayisi++;
        if (rt == null) rt = new RenderTexture(640, 360, 24);
        var go = new GameObject("PembeIzleyiciKamera") { hideFlags = HideFlags.HideAndDontSave };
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
                string ad = $"pembe_izle_{pembeKare:000}.jpg";
                if (pembeKare <= 30) File.WriteAllBytes(Path.Combine(klasor, ad), tex.EncodeToJPG(84));
                var isin = c.ViewportPointToRay(new Vector3(orta.x, orta.y, 0f));
                L($"PEMBE KARE {ad}: oran {(oran * 100f).ToString("F3", IC)}%, merkez ({orta.x:F2},{orta.y:F2}), kamera {ana.transform.position.ToString("F1")} -> {Kaynak(isin)}");
            }
        }
        finally
        {
            if (tex != null) Object.Destroy(tex);
            Object.Destroy(go);
        }
    }

    string Kaynak(Ray isin)
    {
        var s = new StringBuilder();
        if (Physics.Raycast(isin, out var h, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            var r = h.collider.GetComponentInChildren<Renderer>() ?? h.collider.GetComponentInParent<Renderer>();
            string mal = r != null ? string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "BOS")) : "-";
            s.Append($"isin: {Yol(h.collider.transform)} malzeme {mal} uzak {h.distance:F1} m");
        }
        else s.Append("isin bir collider'a degmedi");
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
