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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali) 17.12: baltada sol el parmak pozu adaylari (SolElPozu). Her aday icin sayfa (4x4 karo):
// oyun karesinden yumrugun yakin kesiti + elin yalniz goruntusu 7 acidan (eldivenli ve parmaklar renkli: isaret kirmizi, orta yesil,
// yuzuk mavi, serce sari, bas beyaz; boğumdan uca koyulasir) + olcum (komsu aralik, bas parmak, uc-avuc, eklem acilari)
// -executeMethod ParmakPozTest.Run -ppOut <klasor> -ppAday <aday.txt> [-ppSahne <sahne>]
// aday dosyasi: "@ad" satiri yeni aday; "taban=mevcut" prefabdaki poz; "isaret|orta|yuzuk|serce=mcp,pip,dip[,yan[,burgu]]";
// "yanOto=i,o,y,s" (yan = -bind yayilmasi + deger); "bas=serceye,avuca,burgu,yon,bukme2,bukme3"; "basOto=on|yan"
public static class ParmakPozTest
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string cikti;
    static int kare, adimBas, bekleme, sira = -1, evre;
    static GameManager gm;
    static Camera cam, iso;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder quat = new StringBuilder();
    static List<(string ad, Dictionary<string, string> kv)> adaylar;
    static BaltaKollari bk;
    static Transform kok, sagUstKol;
    static SkinnedMeshRenderer smr, renkSmr;
    static SolElPozu.El el;
    static Quaternion[][] orijinal;
    static Light isik1, isik2;
    static Texture2D sayfa;
    const int KW = 600, KH = 480, SUT = 4, SAT = 4;
    static Vector3 sagEskiOlcek;
    static Color32[] bosSayfa;
    static List<Renderer> baltaR;
    static int hata;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static string F(float v, string f = "F3") => v.ToString(f, IC);
    static float[] Sayilar(string s) => s.Split(',').Select(x => float.Parse(x.Trim(), IC)).ToArray();

    public static void Run()
    {
        cikti = Arg("-ppOut") ?? "E:/ptz_out/p11_12/parmak";
        string sahne = Arg("-ppSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        // -ppKur 1: Balta.prefab'a anatomik sol yumruk yazilir (SolYumrukKurulum.AnatomikKur, kopyada; sonra calisma kopyasina tasinir)
        if (Arg("-ppKur") == "1")
        {
            SolYumrukKurulum.AnatomikKur();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(cikti, "kur.txt"), SolYumrukKurulum.SonRapor);
        }
        adaylar = AdayOku(Arg("-ppAday"));
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static List<(string, Dictionary<string, string>)> AdayOku(string yol)
    {
        var l = new List<(string, Dictionary<string, string>)>();
        if (yol == null) { l.Add(("mevcut", new Dictionary<string, string> { { "taban", "mevcut" } })); return l; }
        Dictionary<string, string> cur = null;
        foreach (var s0 in File.ReadAllLines(yol))
        {
            var s = s0.Trim();
            if (s.Length == 0 || s.StartsWith("#")) continue;
            if (s.StartsWith("@")) { cur = new Dictionary<string, string>(); l.Add((s.Substring(1).Trim(), cur)); continue; }
            int i = s.IndexOf('=');
            if (i > 0 && cur != null) cur[s.Substring(0, i).Trim()] = s.Substring(i + 1).Trim();
        }
        return l;
    }

    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 40) return;
            if (kare == 40)
            {
                gm = Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                cam = gm.benimCam;
                var kanvas = gm.EnemyCounter.canvas.rootCanvas;
                kanvas.renderMode = RenderMode.ScreenSpaceCamera; kanvas.worldCamera = cam; kanvas.planeDistance = 0.5f;
                cam.cullingMask |= 1 << 5;
                Cagir(gm, "LoadStage", 0, 2f, false);
                gm.StopAllCoroutines();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                Cagir(gm, "WeaponsChanged", 4);
                adimBas = kare; bekleme = 60;
                return;
            }
            if (kare - adimBas < bekleme || SilahDegistirme.Suruyor) return;
            if (sira == -1) { Hazirla(); if (adaylar.Count == 0) { Bitir(); return; } sira = 0; evre = 0; Kur(); adimBas = kare; bekleme = 4; return; }
            if (evre == 0)
            {
                OyunCek();
                // kollari dondur, balta ve sag kol cekilir: el yalniz cekilsin
                bk.enabled = false;
                foreach (var r in baltaR) r.enabled = false;
                sagEskiOlcek = sagUstKol.localScale;
                sagUstKol.localScale = Vector3.zero;
                isik1.enabled = isik2.enabled = true;
                evre = 1; adimBas = kare; bekleme = 2; return;
            }
            if (evre == 1)
            {
                IsoCek(false);
                smr.enabled = false; renkSmr.enabled = true;
                evre = 2; adimBas = kare; bekleme = 2; return;
            }
            IsoCek(true);
            renkSmr.enabled = false; smr.enabled = true;
            sagUstKol.localScale = sagEskiOlcek;
            foreach (var r in baltaR) r.enabled = true;
            isik1.enabled = isik2.enabled = false;
            bk.enabled = true;
            File.WriteAllBytes(Path.Combine(cikti, $"sayfa_{adaylar[sira].ad}.png"), sayfa.EncodeToPNG());
            sira++;
            if (sira >= adaylar.Count) { Bitir(); return; }
            evre = 0; Kur(); adimBas = kare; bekleme = 4;
        }
        catch (Exception e) { L("ISTISNA " + e); File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    static void Bitir()
    {
        File.WriteAllText(Path.Combine(cikti, "donus.txt"), quat.ToString());
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    static Transform Bul(string ad) => kok.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    static void Hazirla()
    {
        kok = SilahTemel.Eldeki.transform;
        bk = kok.GetComponent<BaltaKollari>();
        smr = kok.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        smr.updateWhenOffscreen = true;
        var elT = Bul("hand_l");
        sagUstKol = Bul("upperarm_r");
        el = SolElPozu.Hazirla(smr, elT);
        if (el == null) throw new Exception("SolElPozu.Hazirla basarisiz");
        L(el.rapor);
        orijinal = el.z.Select(c => c.Take(3).Select(t => t.localRotation).ToArray()).ToArray();
        SolElPozu.DeriOlc(el, smr);
        L($"olcek {F(SolElPozu.Olcek(el))}, yaricap (8 cm avuca gore mm) {string.Join(" ", Enumerable.Range(0, 5).Select(c => SolElPozu.Zincirler[c] + " " + string.Join("/", el.r[c].Select(r => F(r / SolElPozu.Olcek(el) * 1000f, "F1")))))}, avuc yuzeyi {F(el.avucYuzey / SolElPozu.Olcek(el) * 1000f, "F1")} mm");
        L($"mevcut poz: {SolElPozu.Olc(el)}");
        L($"bind yayilma (isaret..serce) {string.Join(" / ", el.yayilma.Select(x => F(x, "F1")))}");
        // mevcut pozun bind'e gore donusu (eklem basina aci)
        for (int c = 0; c < 5; c++)
            L($"  mevcut-bind {SolElPozu.Zincirler[c]}: {string.Join(" / ", Enumerable.Range(0, 3).Select(j => F(Quaternion.Angle(el.bindYerel[c][j], orijinal[c][j]), "F1")))} derece");
        baltaR = bk.balta != null ? bk.balta.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToList() : new List<Renderer>();

        // renkli kopya: her kose agirliklarla karisik parmak rengi
        var renk = new Dictionary<string, Color> { { "thumb", new Color(0.95f, 0.95f, 0.95f) }, { "index", new Color(0.92f, 0.18f, 0.15f) }, { "middle", new Color(0.2f, 0.8f, 0.25f) }, { "ring", new Color(0.25f, 0.45f, 1f) }, { "pinky", new Color(1f, 0.85f, 0.1f) } };
        Color KemikRengi(Transform b)
        {
            if (b == null) return new Color(0.3f, 0.3f, 0.3f);
            if (b.name == "hand_l") return new Color(0.6f, 0.42f, 0.3f);
            foreach (var kv in renk)
                if (b.name.StartsWith(kv.Key + "_") && (b.name.EndsWith("_l") || b.name.EndsWith("_l_end")))
                {
                    float k = b.name.Contains("_01_") ? 1f : b.name.Contains("_02_") ? 0.7f : 0.45f;
                    return kv.Value * k;
                }
            return new Color(0.32f, 0.32f, 0.34f);
        }
        var kr = smr.bones.Select(KemikRengi).ToArray();
        var mesh = Object.Instantiate(smr.sharedMesh);
        var bw = mesh.boneWeights;
        mesh.colors = bw.Select(w => kr[w.boneIndex0] * w.weight0 + kr[w.boneIndex1] * w.weight1 + kr[w.boneIndex2] * w.weight2 + kr[w.boneIndex3] * w.weight3).Select(c => new Color(c.r, c.g, c.b, 1f)).ToArray();
        var go = new GameObject("ParmakRenkKopya");
        go.layer = smr.gameObject.layer;
        go.transform.SetParent(smr.transform.parent, false);
        go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
        renkSmr = go.AddComponent<SkinnedMeshRenderer>();
        renkSmr.sharedMesh = mesh; renkSmr.bones = smr.bones; renkSmr.rootBone = smr.rootBone; renkSmr.updateWhenOffscreen = true;
        var sh = Shader.Find("Hidden/ParmakRenk");
        if (sh == null) L("UYARI Hidden/ParmakRenk yok");
        var mat = new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Unlit"));
        renkSmr.sharedMaterials = Enumerable.Repeat(mat, mesh.subMeshCount).ToArray();
        renkSmr.enabled = false;

        iso = new GameObject("ParmakIsoKamera").AddComponent<Camera>();
        iso.enabled = false; iso.fieldOfView = 26f; iso.nearClipPlane = 0.01f; iso.farClipPlane = 5f;
        iso.cullingMask = 1 << smr.gameObject.layer;
        iso.clearFlags = CameraClearFlags.SolidColor; iso.backgroundColor = new Color(0.33f, 0.34f, 0.37f);
        isik1 = new GameObject("ParmakIsik1").AddComponent<Light>();
        isik1.type = LightType.Point; isik1.range = 1.5f; isik1.intensity = 0.9f; isik1.shadows = LightShadows.None; isik1.renderMode = LightRenderMode.ForcePixel;
        isik2 = new GameObject("ParmakIsik2").AddComponent<Light>();
        isik2.type = LightType.Point; isik2.range = 1.5f; isik2.intensity = 0.35f; isik2.shadows = LightShadows.None; isik2.renderMode = LightRenderMode.ForcePixel;
        isik1.enabled = isik2.enabled = false;
        sayfa = new Texture2D(KW * SUT, KH * SAT, TextureFormat.RGB24, false);
        L("karolar (soldan saga, ustten alta): oyun_kesit, iso_oyun, iso_sirt, iso_on | renk_oyun, renk_sirt, renk_on, renk_bas_yan | iso_bas_yan, iso_serce_yan, iso_avuc, iso_34 | renk_serce_yan, renk_avuc, renk_34, oyun_tam");
    }

    static void Kur()
    {
        var (ad, kv) = adaylar[sira];
        for (int c = 0; c < 5; c++) for (int j = 0; j < 3; j++) el.z[c][j].localRotation = orijinal[c][j];
        string not = "";
        if (!(kv.TryGetValue("taban", out var tb) && tb == "mevcut" && kv.Count == 1))
        {
            var p = new SolElPozu.Poz();
            string[] adl = { "isaret", "orta", "yuzuk", "serce" };
            float[] yanOto = kv.TryGetValue("yanOto", out var yo) ? Sayilar(yo) : null;
            for (int f = 0; f < 4; f++)
            {
                if (kv.TryGetValue(adl[f], out var v))
                {
                    var a = Sayilar(v);
                    p.bukme[f] = new Vector3(a[0], a[1], a[2]);
                    if (a.Length > 3) p.yan[f] = a[3];
                    if (a.Length > 4) p.burgu[f] = a[4];
                }
                if (yanOto != null) p.yan[f] += -el.yayilma[f] + yanOto[f];
            }
            if (kv.TryGetValue("bas", out var bs))
            {
                var a = Sayilar(bs);
                p.basKok = new Vector3(a[0], a[1], a[2]); p.basYon = a[3]; p.bas2 = a[4]; p.bas3 = a[5];
            }
            SolElPozu.Uygula(el, p);
            if (kv.TryGetValue("parmakOto", out var po)) not = SolElPozu.ParmakOto(el, p, float.Parse(po, IC)) + "\n    ";
            SolElPozu.BasMcpAlt = kv.TryGetValue("basMcpAlt", out var ba) ? float.Parse(ba, IC) : 15f;
            SolElPozu.BasIpUst = kv.TryGetValue("basIpUst", out var bu) ? float.Parse(bu, IC) : 50f;
            if (kv.TryGetValue("basOto", out var bo)) not += SolElPozu.OtoBas(el, p, bo);
            if (kv.TryGetValue("basMevcut", out var bm) && bm == "1") for (int j = 0; j < 3; j++) el.z[0][j].localRotation = orijinal[0][j];
            L($"aday {ad}: yan {string.Join("/", p.yan.Select(x => F(x, "F1")))} bas {F(p.basKok.x, "F1")}/{F(p.basKok.y, "F1")}/{F(p.basKok.z, "F1")} yon {F(p.basYon, "F1")} {F(p.bas2, "F1")}/{F(p.bas3, "F1")}");
        }
        else L($"aday {ad}: prefabdaki poz");
        if (not != "") L("    " + not);
        L($"    {SolElPozu.Olc(el)}");
        for (int c = 0; c < 5; c++) for (int j = 0; j < 3; j++)
            {
                var q = el.z[c][j].localRotation;
                quat.AppendLine($"{ad}|{el.z[c][j].name}|{F(q.x, "R")},{F(q.y, "R")},{F(q.z, "R")},{F(q.w, "R")}");
            }
        bk.KistirKur();
        if (bosSayfa == null) bosSayfa = Enumerable.Repeat(new Color32(26, 26, 28, 255), sayfa.width * sayfa.height).ToArray();
        sayfa.SetPixels32(bosSayfa);
    }

    static Texture2D Yakala(Camera c, int w, int h)
    {
        var r = RenderTexture.GetTemporary(w, h, 24);
        var eski = c.targetTexture;
        c.targetTexture = r; c.aspect = w / (float)h;
        c.Render();
        RenderTexture.active = r;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        RenderTexture.ReleaseTemporary(r);
        return t;
    }

    // karoya olcekleyerek yapistir (en-boy korunur, ustten hizali)
    static void Yapistir(Texture2D t, int karo)
    {
        int col = karo % SUT, row = karo / SUT;
        float k = Mathf.Min(KW / (float)t.width, KH / (float)t.height);
        int w = Mathf.RoundToInt(t.width * k), h = Mathf.RoundToInt(t.height * k);
        int x0 = col * KW + (KW - w) / 2, y0 = (SAT - 1 - row) * KH + (KH - h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = t.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
        sayfa.SetPixels(x0, y0, w, h, px);
    }

    static void OyunCek()
    {
        var ad = adaylar[sira].ad;
        cam.aspect = 16f / 9f;
        var tam = Yakala(cam, 1280, 720);
        File.WriteAllBytes(Path.Combine(cikti, $"{ad}_oyun.png"), tam.EncodeToPNG());
        // yakin kesit: parmak eklemlerinin ekrandaki kutusu
        var noktalar = el.z.SelectMany(c => c).Select(t => cam.WorldToViewportPoint(t.position)).Append(cam.WorldToViewportPoint(el.el.position)).ToArray();
        float minX = noktalar.Min(q => q.x), maxX = noktalar.Max(q => q.x), minY = noktalar.Min(q => q.y), maxY = noktalar.Max(q => q.y);
        var buyuk = Yakala(cam, 2560, 1440);
        cam.aspect = 16f / 9f;
        float cx = Mathf.Clamp01((minX + maxX) * 0.5f) * 2560f, cy = Mathf.Clamp01((minY + maxY) * 0.5f) * 1440f;
        int x0 = (int)Mathf.Clamp(cx - 450f, 0f, 2560f - 900f), y0 = (int)Mathf.Clamp(cy - 350f, 0f, 1440f - 700f);
        var kes = new Texture2D(900, 700, TextureFormat.RGB24, false);
        kes.SetPixels(buyuk.GetPixels(x0, y0, 900, 700)); kes.Apply();
        File.WriteAllBytes(Path.Combine(cikti, $"{ad}_yakin.png"), kes.EncodeToPNG());
        Yapistir(kes, 0);
        Yapistir(tam, 15);
        Object.DestroyImmediate(tam); Object.DestroyImmediate(buyuk); Object.DestroyImmediate(kes);
        L($"    yumruk ekranda x {F(minX)}-{F(maxX)} y {F(minY)}-{F(maxY)}");
    }

    static void IsoCek(bool renkli)
    {
        float o = SolElPozu.Olcek(el);
        Vector3 Kw = SolElPozu.Kd(el), Fw = (Kw - el.el.position).normalized, Lw = SolElPozu.Yon(el, el.Lat), Nw = SolElPozu.Yon(el, el.N);
        // merkez: elin ve parmak eklemlerinin ortasi
        var pts = el.z.SelectMany(c => c).Select(t => t.position).Append(el.el.position).ToList();
        Vector3 C = pts.Aggregate(Vector3.zero, (s, p) => s + p) / pts.Count;
        float D = 0.36f * o;
        Vector3 oyunYon = (cam.transform.position - C).normalized;
        var gorunum = new List<(string ad, Vector3 yon, Vector3 ust, int karo)>();
        if (!renkli)
        {
            gorunum.Add(("iso_oyun", oyunYon, cam.transform.up, 1));
            gorunum.Add(("iso_sirt", -Nw, Fw, 2));
            gorunum.Add(("iso_on", Fw, -Nw, 3));
            gorunum.Add(("iso_bas_yan", -Lw, Fw, 8));
            gorunum.Add(("iso_serce_yan", Lw, Fw, 9));
            gorunum.Add(("iso_avuc", Nw, Fw, 10));
            gorunum.Add(("iso_34", (-Nw + 0.8f * Fw - 0.8f * Lw).normalized, Fw - Nw, 11));
        }
        else
        {
            gorunum.Add(("renk_oyun", oyunYon, cam.transform.up, 4));
            gorunum.Add(("renk_sirt", -Nw, Fw, 5));
            gorunum.Add(("renk_on", Fw, -Nw, 6));
            gorunum.Add(("renk_bas_yan", -Lw, Fw, 7));
            gorunum.Add(("renk_serce_yan", Lw, Fw, 12));
            gorunum.Add(("renk_avuc", Nw, Fw, 13));
            gorunum.Add(("renk_34", (-Nw + 0.8f * Fw - 0.8f * Lw).normalized, Fw - Nw, 14));
        }
        foreach (var g in gorunum)
        {
            Vector3 ust = (g.ust - Vector3.Dot(g.ust, g.yon) * g.yon).normalized;
            iso.transform.position = C + g.yon * D;
            iso.transform.rotation = Quaternion.LookRotation(-g.yon, ust);
            Vector3 sag = iso.transform.right;
            isik1.transform.position = iso.transform.position + ust * 0.18f * o - sag * 0.12f * o;
            isik2.transform.position = C - g.yon * 0.2f * o + sag * 0.25f * o + ust * 0.1f * o;
            var t = Yakala(iso, KW, KH);
            if (g.ad == "iso_oyun" || g.ad == "renk_oyun" || g.ad == "renk_sirt" || g.ad == "iso_34" || g.ad == "renk_34")
                File.WriteAllBytes(Path.Combine(cikti, $"{adaylar[sira].ad}_{g.ad}.png"), t.EncodeToPNG());
            Yapistir(t, g.karo);
            Object.DestroyImmediate(t);
        }
    }
}
