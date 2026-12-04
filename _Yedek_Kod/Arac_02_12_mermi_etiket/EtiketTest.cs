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
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): mermi kutusunun ustunde cikan silah resmi / etiketi - oyuncu kamerasindan arayuzlu kare + olcum.
// -etOut <klasor> -etSahne <sahne yolu>. Eski / yeni kodda ayni senaryo (yeni kodda MermiKutusu.IcerikAyarla varsa onu kullanir).
public static class EtiketTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, sira;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder tsv = new StringBuilder("etiket\tkare\tkutu\tsilah\tetkin\tsprite\tuzaklik\tekran_en\tekran_boy\talfa\tbakis_aci\tyatma\tdonus_y\tadet\n");
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Vector3 p0, ileri, sag, merkez;
    static readonly List<MermiKutusu> kutular = new List<MermiKutusu>();
    static readonly Dictionary<MermiKutusu, float> sonDonus = new Dictionary<MermiKutusu, float>();
    static readonly Dictionary<MermiKutusu, float> sonZaman = new Dictionary<MermiKutusu, float>();
    static string etiket = "x";
    static readonly string[] Adlar = { "Keles", "Pompali", "Magnum", "Sniper" };

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-etOut") ?? "X:/etiket/test";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-etSahne") ?? "Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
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
            if (kare < 45 || GirisSahnesi.Oynuyor) return;
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 3000) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        var f = gm.GetType().GetField("remainingEnemy", O);
        if (f != null) f.SetValue(gm, 500);
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam = gm.benimCam;
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        p0 = fpc.transform.position;
        // en acik yon: 1 m yukseklikte yatay isin
        float enUzun = -1f;
        for (int i = 0; i < 16; i++)
        {
            Vector3 y = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
            float u = 22f;
            foreach (float yan in new[] { -2.5f, 0f, 2.5f })
            {
                Vector3 s = Vector3.Cross(Vector3.up, y).normalized;
                if (Physics.Raycast(p0 + Vector3.up * 1f + s * yan, y, out RaycastHit h, 22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) u = Mathf.Min(u, h.distance);
            }
            if (u > enUzun + 0.01f) { enUzun = u; ileri = y; }
        }
        sag = Vector3.Cross(Vector3.up, ileri).normalized;
        merkez = Zemin(p0 + ileri * 6f);
        L($"sahne {EditorSceneManager.GetActiveScene().name}; oyuncu {p0}; yon {ileri} acik {enUzun:F1} m; sis {RenderSettings.fog} {RenderSettings.fogMode} yog {RenderSettings.fogDensity:F4} bas {RenderSettings.fogStartDistance:F0} son {RenderSettings.fogEndDistance:F0} renk {RenderSettings.fogColor}");
        L("yeni kod: " + (typeof(MermiKutusu).GetMethod("IcerikAyarla", O) != null));
        adimBas = kare;
    }

    static Vector3 Zemin(Vector3 p)
    {
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 2.5f, NavMesh.AllAreas)) return h.position;
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit r, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return r.point;
        return p;
    }

    static MermiKutusu Koy(Vector3 yer, int silah)
    {
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/Mermiler 1.prefab");
        var go = Object.Instantiate(kalip, Zemin(yer), Quaternion.Euler(0f, 20f + 50f * silah, 0f));
        var k = go.GetComponentInChildren<MermiKutusu>();
        k.noktasi = -99;
        kutular.Add(k);
        bekleyen.Add((k, silah));
        return k;
    }

    // Start'tan sonra icerik: yeni kodda IcerikAyarla, eskide alanlar
    static readonly List<(MermiKutusu k, int s)> bekleyen = new List<(MermiKutusu, int)>();
    static void IcerikleriYaz()
    {
        for (int i = bekleyen.Count - 1; i >= 0; i--)
        {
            var (k, s) = bekleyen[i];
            if (k == null) { bekleyen.RemoveAt(i); continue; }
            if (string.IsNullOrEmpty(k.Olusan_Silah)) continue; // Start daha calismadi
            int[] adet = { 60, 6, 15, 5 };
            var m = typeof(MermiKutusu).GetMethod("IcerikAyarla", O);
            if (m != null) m.Invoke(k, new object[] { s, adet[s] });
            else
            {
                typeof(MermiKutusu).GetField("gelenDeger", O).SetValue(k, s);
                k.Olusan_Silah = Adlar[s];
                k.Olusan_Mermisi = adet[s];
                k.Olusan_Silah_Resmi = k.Silah_Resimleri[s];
            }
            bekleyen.RemoveAt(i);
        }
    }

    static void Git(Vector3 yer, Vector3 bakilan)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        fpc.transform.position = Zemin(yer);
        if (cc != null) cc.enabled = true;
        Vector3 goz = fpc.transform.position + Vector3.up * 1.6f;
        Vector3 dir = (bakilan - goz).normalized;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        var pf = fpc.GetType().GetField("_cinemachineTargetPitch", O);
        if (pf != null) pf.SetValue(fpc, Mathf.Clamp(-Mathf.Asin(dir.y) * Mathf.Rad2Deg, -30f, 30f));
    }

    static void Temizle()
    {
        foreach (var k in kutular) if (k != null) Object.Destroy(k.transform.root.gameObject);
        kutular.Clear();
        sonDonus.Clear();
        sonZaman.Clear();
    }

    static void Adimlar()
    {
        IcerikleriYaz();
        int g = kare - adimBas;
        Vector3 yukari = Vector3.up * 0.9f;
        switch (adim)
        {
            case 0:
            {
                var k = Koy(p0 + ileri * 4f + sag * 0.5f, 0);
                Git(p0, k.transform.position + yukari);
                etiket = "dogus"; L("dogus: tek keles kutusu 4 m"); Sonraki();
                break;
            }
            case 1:
                if (g % 3 == 0) Cek(true);
                if (g >= 108) { Temizle(); Sonraki(); }
                break;
            case 2:
                for (int i = 0; i < 4; i++) Koy(merkez + sag * (i - 1.5f) * 1.5f, i);
                Git(p0, merkez + yukari);
                etiket = "dort"; L("dort kutu 6 m, 1.5 m arayla (keles, pompali, magnum, sniper)"); Sonraki();
                break;
            case 3:
                if (g >= 100 && g % 4 == 0) Cek(true);
                if (g >= 124) { Sonraki(); }
                break;
            default:
            {
                // sabit bakislar: isinlan, 24 kare bekle, 3 kare cek
                var bakis = new (string ad, Vector3 yer, Vector3 bak)[]
                {
                    ("yakin", kutular[1].transform.position - ileri * 1.7f, kutular[1].transform.position + Vector3.up * 1f),
                    ("orta", merkez - ileri * 3.2f, merkez + yukari),
                    ("uzak", merkez - ileri * 14f, merkez + yukari),
                    ("yan", merkez + (sag * 0.7f - ileri * 0.7f).normalized * 5f, merkez + yukari),
                    ("arka", merkez + ileri * 4.5f, merkez + yukari),
                };
                int b = adim - 4;
                if (b >= bakis.Length) { Bitir(); return; }
                if (g == 1)
                {
                    Git(bakis[b].yer, bakis[b].bak); etiket = bakis[b].ad; L("bakis " + etiket);
                    // orta bakista keles yedegi dolu: etiket "DOLU" demeli (yeni kod)
                    if (etiket == "orta") { gm.MermiEkle("Keles", 9999); L("keles yedegi dolduruldu, MermiDolu=" + gm.MermiDolu("Keles")); }
                }
                if (g >= 30 && (g - 30) % 6 == 0) Cek(true);
                if (g >= 42) Sonraki();
                break;
            }
        }
    }

    static void Sonraki() { adim++; adimBas = kare; }

    static void Olc()
    {
        Vector3 goz = cam.transform.position;
        Vector3[] c = new Vector3[4];
        for (int i = 0; i < kutular.Count; i++)
        {
            var k = kutular[i];
            if (k == null) continue;
            var im = k.Olusan_Silah_Image;
            if (im == null) { tsv.AppendLine($"{etiket}\t{kare}\t{i}\t{k.Olusan_Silah}\tresim_yok"); continue; }
            bool etkin = im.isActiveAndEnabled;
            var kok = im.canvas != null ? (RectTransform)im.canvas.rootCanvas.transform : (RectTransform)im.transform;
            kok.GetWorldCorners(c);
            float xmin = 1e9f, xmax = -1e9f, ymin = 1e9f, ymax = -1e9f;
            foreach (var w in c)
            {
                Vector3 e = cam.WorldToScreenPoint(w);
                xmin = Mathf.Min(xmin, e.x); xmax = Mathf.Max(xmax, e.x); ymin = Mathf.Min(ymin, e.y); ymax = Mathf.Max(ymax, e.y);
            }
            float alfa = im.color.a * im.canvasRenderer.GetInheritedAlpha();
            Vector3 orta = (c[0] + c[2]) * 0.5f;
            float aci = Vector3.Angle(-kok.forward, goz - orta);
            float yatma = Vector3.Angle(kok.up, Vector3.up);
            float dy = kok.eulerAngles.y;
            string donus = "";
            if (sonDonus.TryGetValue(k, out float onceki) && Time.time > sonZaman[k])
                donus = (Mathf.Abs(Mathf.DeltaAngle(onceki, dy)) / (Time.time - sonZaman[k])).ToString("F0");
            sonDonus[k] = dy; sonZaman[k] = Time.time;
            var adetT = kok.Find("Adet");
            string adet = adetT != null ? adetT.GetComponent<TMPro.TMP_Text>().text : "-";
            tsv.AppendLine($"{etiket}\t{kare}\t{i}\t{k.Olusan_Silah}\t{(etkin ? 1 : 0)}\t{(im.sprite != null ? im.sprite.name : "-")}\t{Vector3.Distance(goz, orta):F1}\t{xmax - xmin:F0}\t{ymax - ymin:F0}\t{alfa:F2}\t{aci:F0}\t{yatma:F0}\t{donus}\t{adet}");
        }
        File.WriteAllText(Path.Combine(cikti, "olcum.tsv"), tsv.ToString());
    }

    static void Cek(bool olc)
    {
        if (olc) Olc();
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{etiket}_{sira++:000}.jpg"), tex.EncodeToJPG(90));
    }

    static void Bitir()
    {
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
