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

// GECICI (sadece kopyada, ses kapali) 16.12: baltada sol gard pozu adaylari. Her aday icin oyun karesi (arayuzle) + sol elin 2 kat yakin kesiti,
// olcum: yumrugun (parmaklar) ekrandaki yeri / boyu, ekran disi ve arayuzun altinda kalan pay, elin sirtinin kameraya acisi, bilek kirilmasi, eldiven lumasi.
// -executeMethod SolGardTest.Run -sgOut <klasor> -sgAday <aday.txt> [-sgSahne <sahne>] [-sgKod 1: SolBosta'ya dokunma, kodun kendi gardini olc]
// aday satiri: ad|ndcX,ndcY|derinlik|agiz x,y,z (kamera uzayi, bilekten boguma)|sirt (0 elin sirti yukari, 1 kameraya)|dirsek x,y,z|
//   parmak acma mcp,pip,dip,yayilma (derece, - = mevcut)|duz (0 agiz = onkol yonu, 1 = verilen; - = 1)|isik (-, golgesiz, kapsul, dolgu:siddet)
public static class SolGardTest
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string cikti;
    static int kare, adimBas, bekleme, sira = -1, evre;
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt, rt2;
    static Texture2D tex, tex2;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder csv = new StringBuilder();
    static List<string[]> adaylar;
    static BaltaKollari bk;
    static Transform kok;
    static int hata;
    static bool kodGardi;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static string F(float v, string f = "F3") => v.ToString(f, IC);
    static Vector3 V(string s) { var p = s.Split(',').Select(x => float.Parse(x.Trim(), IC)).ToArray(); return new Vector3(p[0], p[1], p.Length > 2 ? p[2] : 0f); }
    static string A(string[] a, int i) => a.Length > i ? a[i].Trim() : "-";

    public static void Run()
    {
        cikti = Arg("-sgOut") ?? "E:/ptz_out/p11_12/sol_gard";
        string sahne = Arg("-sgSahne") ?? "Assets/Scenes/SampleScene.unity";
        kodGardi = Arg("-sgKod") == "1";
        if (Arg("-sgYerAc") != null) BaltaKollari.SolYerAc = V(Arg("-sgYerAc"));
        // kosu kolu anahtarlari: "konum;agiz;avuc normali" (kamera uzayi), sap = agiz x avuc
        BaltaKollari.Anahtar KosAnahtar(string s, BaltaKollari.Anahtar eski)
        {
            var p = s.Split(';'); Vector3 ag = V(p[1]).normalized, av = V(p[2]); av = (av - Vector3.Dot(av, ag) * ag).normalized;
            return new BaltaKollari.Anahtar(0f, V(p[0]), Vector3.Cross(ag, av).normalized, ag, p.Length > 3 ? V(p[3]) : eski.dirsek);
        }
        if (Arg("-sgKosOn") != null) BaltaKollari.SolKosuOn = KosAnahtar(Arg("-sgKosOn"), BaltaKollari.SolKosuOn);
        if (Arg("-sgKosArka") != null) BaltaKollari.SolKosuArka = KosAnahtar(Arg("-sgKosArka"), BaltaKollari.SolKosuArka);
        if (Arg("-sgKosFaz") != null) BaltaKollari.SolKosuFaz = float.Parse(Arg("-sgKosFaz"), IC);
        // -sgBosta "konum;agiz;avuc normali;dirsek": kod gardini degistir
        if (Arg("-sgBosta") != null) BaltaKollari.SolBosta = KosAnahtar(Arg("-sgBosta"), BaltaKollari.SolBosta);
        Directory.CreateDirectory(cikti);
        // -sgKurEl 1: Balta.prefab'da sol parmaklar gard eline acilir (SolYumrukKurulum.GardEliKur, kopyada; sonra calisma kopyasina tasinir)
        if (Arg("-sgKurEl") == "1")
        {
            SolYumrukKurulum.GardEliKur();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(cikti, "gard_eli.txt"), SolYumrukKurulum.SonRapor);
        }
        // -sgKurBas 1: bas parmak isaretin yanina (SolYumrukKurulum.GardBasParmakKur, kopyada; sonra calisma kopyasina tasinir)
        if (Arg("-sgKurBas") == "1")
        {
            SolYumrukKurulum.GardBasParmakKur();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(cikti, "gard_bas.txt"), SolYumrukKurulum.SonRapor);
        }
        // -sgKurHiza 1: gard elinin parmak hizasi (SolYumrukKurulum.GardEliHizalaKur, kopyada; sonra calisma kopyasina tasinir)
        if (Arg("-sgKurHiza") == "1")
        {
            SolYumrukKurulum.GardEliHizalaKur();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(cikti, "gard_hiza.txt"), SolYumrukKurulum.SonRapor);
        }
        string ad = Arg("-sgAday");
        adaylar = ad != null ? File.ReadAllLines(ad).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('|')).ToList() : new List<string[]>();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0]); } };
        csv.AppendLine("ad,ndc_x,ndc_y,genis,yuksek,ekran_ici,arayuz_alti,sirt_kamera,bilek_kirik,dirsek_aci,sag_bilek,uc_avuc_mm,avuc_dogru,el_luma,sag_luma");
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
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

    static Transform Bul(string ad) => kok.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (taraBas > 0 && kare > taraBas && kare <= taraBas + 3 * Time.captureFramerate) Tara(kare - taraBas);
            if (kosSim && HareketHissi.Etkin != null)
            {
                SilahSalinim.TestKosu = Mathf.MoveTowards(SilahSalinim.TestKosu, 1f, Time.deltaTime * 4.5f);
                var pf = typeof(HareketHissi).GetProperty("Faz");
                pf.SetValue(HareketHissi.Etkin, HareketHissi.Etkin.Faz + Time.deltaTime * Mathf.PI * 2f * 1.95f);
            }
            if (kosTakip) KosOlc();
            if (kare == 1) { Time.captureFramerate = int.TryParse(Arg("-sgFps"), out int fp) && fp >= 10 ? fp : 30; return; }
            if (kare < 40) return;
            if (kare == 40)
            {
                gm = Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                cam = gm.benimCam;
                rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                rt2 = new RenderTexture(2560, 1440, 24); tex2 = new Texture2D(900, 700, TextureFormat.RGB24, false);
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
            if (sira == -1)
            {
                kok = SilahTemel.Eldeki.transform;
                bk = kok.GetComponent<BaltaKollari>();
                Hazirla();
                var gs = Object.FindObjectOfType<GeceGunduzSistemi>();
                L($"kamera fov {F(cam.fieldOfView, "F1")}, gece agirligi {(gs != null ? F(gs.GeceAgirligi, "F2") : "-")}, kod gardi {kodGardi}");
                // -sgIsaret 1: sol parmak eklemlerine renkli kucuk toplar (isaret kirmizi, orta yesil, yuzuk mavi, serce sari, bas beyaz)
                if (Arg("-sgIsaret") == "1")
                {
                    var sh = Shader.Find("Universal Render Pipeline/Unlit");
                    var renk = new Dictionary<string, Color> { { "index", Color.red }, { "middle", Color.green }, { "ring", new Color(0.2f, 0.4f, 1f) }, { "pinky", Color.yellow }, { "thumb", Color.white } };
                    foreach (var kv in renk)
                        for (int j = 1; j <= 4; j++)
                        {
                            var t = Bul(j < 4 ? $"{kv.Key}_0{j}_l" : $"{kv.Key}_03_l_end");
                            if (t == null) continue;
                            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            Object.DestroyImmediate(top.GetComponent<Collider>());
                            top.layer = t.gameObject.layer;
                            top.transform.SetParent(t, false);
                            Vector3 ls = t.lossyScale; float r = j == 4 ? 0.006f : 0.0045f;
                            top.transform.localScale = new Vector3(r / ls.x, r / ls.y, r / ls.z);
                            var m = new Material(sh); m.SetColor("_BaseColor", kv.Value);
                            top.GetComponent<MeshRenderer>().sharedMaterial = m;
                        }
                }
                var s = BaltaKollari.SolBosta;
                L($"SolBosta konum {s.konum.ToString("F3")} sap {s.sap.ToString("F3")} agiz {s.agiz.ToString("F3")} dirsek {s.dirsek.ToString("F2")}");
                Olc(kodGardi ? "kod" : "mevcut");
                if (adaylar.Count == 0) { Bitir(); return; }
                sira = 0; evre = 0;
                Kur(adaylar[0]);
                adimBas = kare; bekleme = 15;
                return;
            }
            if (evre == 0 && kodGardi)
            {
                evre = 1; adimBas = kare; bekleme = int.Parse(adaylar[sira][1], IC);
                return;
            }
            if (evre == 0)
            {
                // ikinci evre: agizi onkol yonune yaklastir (bilek duz)
                Duzle(adaylar[sira]);
                evre = 1; adimBas = kare; bekleme = 20;
                return;
            }
            Olc(adaylar[sira][0]);
            sira++;
            if (sira >= adaylar.Count) { Bitir(); return; }
            Kur(adaylar[sira]);
            evre = 0; adimBas = kare; bekleme = 15;
        }
        catch (Exception e) { L("ISTISNA " + e); File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    static void Bitir()
    {
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    // ---- parmaklar
    static Transform[][] parmak; static Quaternion[][] ilk; static Vector3[][] eks; static Vector3[] abd; static float isaret = 1f;
    static Transform el, solUst, solAlt, solAltUc, sagAlt, sagAltUc, sagEl;
    static SkinnedMeshRenderer smr; static Vector3[] deriV; static BoneWeight[] deriBw; static Matrix4x4[] deriBp, kemikM;
    static int[] parK, sagParK, bilekK;
    static Transform[] basZ; static Quaternion[] basIlk;

    static void Hazirla()
    {
        string[] adlar = { "index", "middle", "ring", "pinky" };
        parmak = adlar.Select(a => new[] { Bul(a + "_01_l"), Bul(a + "_02_l"), Bul(a + "_03_l"), Bul(a + "_03_l_end") }).ToArray();
        el = Bul("hand_l"); solUst = Bul("upperarm_l"); solAlt = Bul("lowerarm_l"); solAltUc = Bul("lowerarm_l_end");
        sagAlt = Bul("lowerarm_r"); sagAltUc = Bul("lowerarm_r_end"); sagEl = Bul("hand_r");
        ilk = parmak.Select(z => z.Take(3).Select(t => t.localRotation).ToArray()).ToArray();
        basZ = new[] { Bul("thumb_01_l"), Bul("thumb_02_l"), Bul("thumb_03_l") };
        basIlk = basZ.Select(t => t.localRotation).ToArray();
        Vector3 K = (parmak[0][0].position + parmak[3][0].position) * 0.5f, Fv = (K - el.position).normalized, Lat = (parmak[3][0].position - parmak[0][0].position).normalized;
        Vector3 n = Vector3.Cross(Fv, Lat).normalized;
        if (parmak.Average(p => Vector3.Dot(p[3].position - K, n)) < 0f) n = -n;
        eks = parmak.Select(z => z.Take(3).Select(t => Quaternion.Inverse(t.rotation) * Lat).ToArray()).ToArray();
        abd = parmak.Select(z => Quaternion.Inverse(z[0].rotation) * n).ToArray();
        var orta = parmak[1];
        float a0 = Vector3.Dot(orta[3].position - K, -Fv);
        orta[1].localRotation = ilk[1][1] * Quaternion.AngleAxis(5f, eks[1][1]);
        float a1 = Vector3.Dot(orta[3].position - K, -Fv);
        orta[1].localRotation = ilk[1][1];
        isaret = a1 >= a0 ? 1f : -1f;

        smr = kok.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.bones != null && x.bones.Any(b => b != null && b.name == "hand_l"));
        var bw = smr.sharedMesh.boneWeights;
        var e = new List<int>(); var r = new List<int>();
        string[] parmakAd = { "thumb_", "index_", "middle_", "ring_", "pinky_" };
        for (int i = 0; i < bw.Length; i++)
        {
            var b = smr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f || !parmakAd.Any(x => b.name.StartsWith(x))) continue;
            if (b.name.EndsWith("_l") || b.name.EndsWith("_l_end")) e.Add(i);
            else if (b.name.EndsWith("_r") || b.name.EndsWith("_r_end")) r.Add(i);
        }
        parK = e.ToArray(); sagParK = r.ToArray();
        // bilek / onkol koseleri (ekranda ne kadar gorunuyor)
        bilekK = Enumerable.Range(0, bw.Length).Where(i => { var b = smr.bones[bw[i].boneIndex0]; return b != null && bw[i].weight0 >= 0.35f && (b.name == "lowerarm_l" || b.name == "lowerarm_l.001"); }).ToArray();
        deriV = smr.sharedMesh.vertices; deriBw = bw; deriBp = smr.sharedMesh.bindposes; kemikM = new Matrix4x4[smr.bones.Length];
        L($"sol parmak {parK.Length} kose, sag parmak {sagParK.Length}, bukme isareti {isaret}");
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

    static void Parmak(string s)
    {
        for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) parmak[f][j].localRotation = ilk[f][j];
        if (!string.IsNullOrEmpty(s) && s != "-")
        {
            var a = s.Split(',').Select(x => float.Parse(x, IC)).ToArray();
            // acma: + parmagi acar; 4 deger: isaret parmagindan serceye kademeli (serce %30 daha kapali kalir), yayilma isaret / serce disa;
            // 13 deger: parmak basina mcp,pip,dip (isaret..serce) + yayilma
            for (int f = 0; f < 4; f++)
            {
                bool tek = a.Length >= 13;
                float kad = tek ? 1f : 1f - 0.1f * f;
                float y0 = tek ? a[12] : a.Length > 3 ? a[3] : 0f;
                float yay = y0 * (f - 1.5f) / 1.5f;
                float m = tek ? a[f * 3] : a[0], p = tek ? a[f * 3 + 1] : a[1], d = tek ? a[f * 3 + 2] : a[2];
                parmak[f][0].localRotation = ilk[f][0] * Quaternion.AngleAxis(yay, abd[f]) * Quaternion.AngleAxis(-isaret * m * kad, eks[f][0]);
                parmak[f][1].localRotation = ilk[f][1] * Quaternion.AngleAxis(-isaret * p * kad, eks[f][1]);
                parmak[f][2].localRotation = ilk[f][2] * Quaternion.AngleAxis(-isaret * d * kad, eks[f][2]);
            }
        }
        bk.KistirKur();
    }

    // ---- isik denemeleri (sonraki adayda geri alinir)
    static readonly List<(Renderer r, UnityEngine.Rendering.ShadowCastingMode m)> golgeEski = new List<(Renderer, UnityEngine.Rendering.ShadowCastingMode)>();
    static Light dolgu;
    static void IsikGeriAl()
    {
        foreach (var (r, m) in golgeEski) if (r != null) r.shadowCastingMode = m;
        golgeEski.Clear();
        if (kok != null) foreach (var r in kok.GetComponentsInChildren<Renderer>(true)) r.receiveShadows = true;
        if (dolgu != null) dolgu.enabled = false;
    }
    static void Isik(string s)
    {
        IsikGeriAl();
        if (s == "golgesiz") { foreach (var r in kok.GetComponentsInChildren<Renderer>(true)) r.receiveShadows = false; }
        else if (s == "kapsul")
        {
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            foreach (var r in fpc.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(kok)) continue;
                golgeEski.Add((r, r.shadowCastingMode));
                L($"    oyuncu cizicisi {r.name} golge {r.shadowCastingMode} acik {r.enabled}");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        else if (s.StartsWith("dolgu:"))
        {
            if (dolgu == null)
            {
                dolgu = new GameObject("TestSolDolgu").AddComponent<Light>();
                dolgu.type = LightType.Spot; dolgu.spotAngle = 40f; dolgu.innerSpotAngle = 18f; dolgu.range = 0.55f;
                dolgu.shadows = LightShadows.None; dolgu.color = new Color(1f, 0.88f, 0.74f); dolgu.renderMode = LightRenderMode.ForcePixel;
            }
            dolgu.enabled = true;
            dolgu.intensity = float.Parse(s.Substring(6), IC);
        }
    }
    static void DolguYer()
    {
        if (dolgu == null || !dolgu.enabled) return;
        Vector3 hedef = (parmak[1][1].position + el.position) * 0.5f;
        dolgu.transform.position = hedef + cam.transform.rotation * new Vector3(0.05f, 0.10f, -0.17f);
        dolgu.transform.rotation = Quaternion.LookRotation(hedef - dolgu.transform.position, cam.transform.up);
    }

    static Vector3 Hedef(string[] a, out Vector3 ag)
    {
        Vector3 ndc = V(a[1]);
        float d = float.Parse(a[2], IC);
        ag = V(a[3]).normalized;
        cam.aspect = 16f / 9f;
        float tv = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), th = tv * cam.aspect;
        return new Vector3(ndc.x * th * d, ndc.y * tv * d, d);
    }

    static void Yaz(string[] a, Vector3 H, Vector3 ag)
    {
        float sirt = float.Parse(a[4], IC);
        Vector3 dirsek = V(a[5]);
        Vector3 c = (-H).normalized;
        Vector3 bKam = (c - Vector3.Dot(c, ag) * ag).normalized;
        Vector3 bUst = (Vector3.up - Vector3.Dot(Vector3.up, ag) * ag).normalized;
        Vector3 b = Vector3.Slerp(bUst, bKam, sirt).normalized;
        // 10. alan: elin sirti dogrudan (kamera uzayi), agiza dik yapilir
        if (A(a, 9) != "-") { Vector3 bv = V(A(a, 9)); b = (bv - Vector3.Dot(bv, ag) * ag).normalized; }
        Vector3 p = -b;
        Vector3 sap = Vector3.Cross(ag, p).normalized;
        BaltaKollari.SolBosta = new BaltaKollari.Anahtar(0f, H, sap, ag, dirsek);
    }

    static void Kur(string[] a)
    {
        if (kodGardi)
        {
            // kod gardi: ad|bekleme kare|eylem (-, Hafif, Agir, incele)
            string e = A(a, 2);
            if (e == "Hafif" || e == "Agir")
            {
                var b = SilahTemel.Eldeki as Balta;
                var fi = typeof(Balta).GetField("istek", O); var fz = typeof(Balta).GetField("istekZamani", O);
                fi.SetValue(b, Enum.Parse(fi.FieldType, e)); fz.SetValue(b, Time.time);
            }
            else if (e == "incele" && SilahInceleme.Instance != null) Cagir(SilahInceleme.Instance, "Baslat");
            else if (e == "tara" && SilahInceleme.Instance != null) { Cagir(SilahInceleme.Instance, "Baslat"); taraBas = kare; TaraHazirla(); }
            else if (e == "kossim")
            {
                // yerinde kosu: kosu agirligi oyundaki gibi 4.5 / sn artar, adim fazi elle (kosu frekansi 1.95 dongu / sn)
                SilahSalinim.TestKosu = 0f; kosSim = true;
                if (baltaV == null) TaraHazirla();
                kosTakip = true; kosEn = 99f; kosSic = 0f; kosKare = 0; oncekiEklem = null;
            }
            else if (e == "kos" || e == "yuru" || e == "dur")
            {
                if (e == "dur") { SilahSalinim.TestKosu = -1f; kosSim = false; }
                var girdi = Object.FindObjectOfType<StarterAssets.StarterAssetsInputs>();
                girdi.move = e == "dur" ? Vector2.zero : new Vector2(0f, 1f);
                girdi.sprint = e == "kos";
                if (e == "kos" && baltaV == null) TaraHazirla();
                kosTakip = e == "kos"; if (kosTakip) { kosEn = 99f; kosSic = 0f; kosKare = 0; oncekiEklem = null; }
                else if (e == "dur") L($"  kosu ozeti: {kosKare} kare, sol el - balta kose arasi en az {F(kosEn, "F2")} cm ({kosEnAd}), sol kol eklem sicramasi en cok {F(kosSic, "F1")} derece / kare ({kosSicAd})");
            }
            L($"aday {a[0]} (kod gardi) eylem {e}, {A(a, 1)} kare sonra");
            return;
        }
        Vector3 H = Hedef(a, out Vector3 ag);
        Yaz(a, H, ag);
        Parmak(A(a, 6));
        // 11. alan: bas parmak isaretin yanina "boy,yan,sirt" (SolYumrukKurulum.BasParmakYan)
        for (int j = 0; j < 3; j++) basZ[j].localRotation = basIlk[j];
        if (A(a, 10) != "-")
        {
            var b = A(a, 10).Split(',').Select(x => float.Parse(x, IC)).ToArray();
            L($"    {SolYumrukKurulum.BasParmakYan(el, b[0], b[1], b[2])}");
        }
        bk.KistirKur();
        Isik(A(a, 8));
    }

    static void Duzle(string[] a)
    {
        if (kodGardi) return;
        string dz = A(a, 7);
        Vector3 H = Hedef(a, out Vector3 ag);
        if (dz != "-")
        {
            float k = float.Parse(dz, IC);
            Vector3 onkol = cam.transform.InverseTransformDirection(solAltUc.position - solAlt.position).normalized;
            ag = Vector3.Slerp(onkol, ag, k).normalized;
        }
        Yaz(a, H, ag);
        var s = BaltaKollari.SolBosta;
        L($"aday {a[0]}: konum {s.konum.ToString("F3")} sap {s.sap.ToString("F3")} agiz {s.agiz.ToString("F3")} dirsek {s.dirsek.ToString("F2")} parmak {A(a, 6)} duz {dz} isik {A(a, 8)}");
    }

    // inceleme boyunca her kare: sol el derisi ile balta koseleri arasi en kisa uzaklik, o noktalar kamera uzayinda ve baltanin kendi uzayinda
    static int taraBas = -1;
    static Vector3[] baltaV;
    static int[] elTum;
    static void TaraHazirla()
    {
        var l = new List<Vector3>();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) l.Add(bk.balta.InverseTransformPoint(m.MultiplyPoint3x4(v)));
        }
        baltaV = l.ToArray();
        var bw = smr.sharedMesh.boneWeights; var e = new List<int>();
        string[] eller = { "hand_l", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        for (int i = 0; i < bw.Length; i++)
        {
            var b = smr.bones[bw[i].boneIndex0];
            if (b == null || bw[i].weight0 < 0.35f) continue;
            if ((b.name.EndsWith("_l") || b.name.EndsWith("_l_end")) && eller.Any(x => b.name.StartsWith(x))) e.Add(i);
        }
        elTum = e.ToArray();
        L($"tara: balta {baltaV.Length} kose, sol el {elTum.Length} kose");
    }
    static void Tara(int k)
    {
        var bones = smr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        var el2 = elTum.Select(i => Deri(i)).ToArray();
        float en = float.MaxValue; int ei = -1, bi = -1;
        for (int j = 0; j < baltaV.Length; j++)
        {
            Vector3 w = bk.balta.TransformPoint(baltaV[j]);
            for (int i = 0; i < el2.Length; i++) { float d = (el2[i] - w).sqrMagnitude; if (d < en) { en = d; ei = i; bi = j; } }
        }
        Vector3 ew = el2[ei], bw2 = bk.balta.TransformPoint(baltaV[bi]);
        var kt = cam.transform;
        L($"  tara k{k} t{F(k / (float)Time.captureFramerate, "F3")}: en kisa {F(Mathf.Sqrt(en) * 100f, "F2")} cm, el {smr.bones[deriBw[elTum[ei]].boneIndex0].name} kam {kt.InverseTransformPoint(ew).ToString("F3")}, balta kam {kt.InverseTransformPoint(bw2).ToString("F3")} yerel {baltaV[bi].ToString("F3")}, yer ac {F(bk.SolYerAcAgirligi, "F2")}");
    }

    // kosarken her kare: sol el derisi - balta koseleri en kisa (2'de bir kose), sol kol eklem sicramasi
    static bool kosTakip, kosSim; static float kosEn = 99f, kosSic; static int kosKare; static string kosEnAd = "-", kosSicAd = "-"; static Quaternion[] oncekiEklem;
    static void KosOlc()
    {
        if (bk == null || baltaV == null) return;
        kosKare++;
        var bones = smr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        var el2 = elTum.Where((x, i) => i % 2 == 0).Select(i => Deri(i)).ToArray();
        float en = float.MaxValue;
        for (int j = 0; j < baltaV.Length; j += 2)
        {
            Vector3 w = bk.balta.TransformPoint(baltaV[j]);
            for (int i = 0; i < el2.Length; i++) { float d = (el2[i] - w).sqrMagnitude; if (d < en) en = d; }
        }
        en = Mathf.Sqrt(en) * 100f;
        if (en < kosEn) { kosEn = en; kosEnAd = $"k{kosKare} faz {F(HareketHissi.Etkin != null ? HareketHissi.Etkin.Faz % (2f * Mathf.PI) : -1f, "F2")}"; }
        var eklem = new[] { solUst, solAlt, el };
        if (oncekiEklem != null)
            for (int i = 0; i < eklem.Length; i++)
            {
                float a = Quaternion.Angle(oncekiEklem[i], eklem[i].localRotation);
                if (a > kosSic) { kosSic = a; kosSicAd = $"{eklem[i].name} k{kosKare}"; }
                if (a > 8f)
                {
                    var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                    var cc = fpc != null ? fpc.GetComponent<CharacterController>() : null;
                    L($"    SICRAMA k{kosKare} {eklem[i].name} {F(a, "F1")} derece: kosu agirligi {F(SilahSalinim.KosuAgirligi, "F2")}, sol kosu {F(bk.SolKosuAgirligi, "F2")}, faz {F(HareketHissi.Etkin != null ? HareketHissi.Etkin.Faz : -1f, "F2")}, " +
                      $"kosuyor {(fpc != null && fpc.Kosuyor)}, hiz {F(cc != null ? new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude : -1f, "F2")}, el kam {cam.transform.InverseTransformPoint(el.position).ToString("F3")}");
                }
            }
        oncekiEklem = eklem.Select(t => t.localRotation).ToArray();
    }

    static float BilekKirik(Transform alt, Transform altUc, Transform eli, string orta)
    {
        var m = Bul(orta);
        Vector3 onkol = (altUc.position - alt.position).normalized, e = (m.position - eli.position).normalized;
        return Vector3.Angle(onkol, e);
    }

    static float Luma(Vector3[] vp, List<Rect> rects)
    {
        double t = 0; int n = 0;
        foreach (var q in vp)
        {
            if (q.z <= 0f || q.x < 0f || q.x > 1f || q.y < 0f || q.y > 1f || rects.Any(r => r.Contains(new Vector2(q.x, q.y)))) continue;
            var c = tex.GetPixel(Mathf.Clamp((int)(q.x * 1280f), 0, 1279), Mathf.Clamp((int)(q.y * 720f), 0, 719));
            t += 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b; n++;
        }
        return n > 0 ? (float)(t / n) : -1f;
    }

    static void Olc(string ad)
    {
        cam.aspect = 16f / 9f;
        DolguYer();
        var bones = smr.bones;
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deriBp[b] : Matrix4x4.identity;
        // arayuz dikdortgenleri (ekranin %20'sinden kucuk, gorunur)
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        var rects = new List<Rect>();
        foreach (var g in kanvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
        {
            if (!g.enabled || !g.gameObject.activeInHierarchy || g.color.a < 0.15f || g.canvasRenderer.GetAlpha() < 0.15f) continue;
            var cg = g.GetComponentsInParent<CanvasGroup>().Aggregate(1f, (x, y) => x * y.alpha);
            if (cg < 0.15f) continue;
            var k = new Vector3[4]; g.rectTransform.GetWorldCorners(k);
            var v = k.Select(x => cam.WorldToViewportPoint(x)).ToArray();
            float x0 = v.Min(q => q.x), x1 = v.Max(q => q.x), y0 = v.Min(q => q.y), y1 = v.Max(q => q.y);
            if ((x1 - x0) * (y1 - y0) > 0.2f || x1 < 0f || x0 > 1f || y1 < 0f || y0 > 1f) continue;
            rects.Add(new Rect(x0, y0, x1 - x0, y1 - y0));
        }
        var vp = parK.Select(i => cam.WorldToViewportPoint(Deri(i))).ToArray();
        var vpR = sagParK.Select(i => cam.WorldToViewportPoint(Deri(i))).ToArray();
        float minX = vp.Min(q => q.x), maxX = vp.Max(q => q.x), minY = vp.Min(q => q.y), maxY = vp.Max(q => q.y);
        int ici = vp.Count(q => q.x >= 0f && q.x <= 1f && q.y >= 0f && q.y <= 1f && q.z > 0f);
        int alti = vp.Count(q => q.x >= 0f && q.x <= 1f && q.y >= 0f && q.y <= 1f && rects.Any(r => r.Contains(new Vector2(q.x, q.y))));
        Vector3 ort = vp.Aggregate(Vector3.zero, (s, q) => s + q) / vp.Length;
        Vector3 K = (parmak[0][0].position + parmak[3][0].position) * 0.5f, Fv = (K - el.position).normalized, Lat = (parmak[3][0].position - parmak[0][0].position).normalized;
        Vector3 n = Vector3.Cross(Fv, Lat).normalized;
        if (parmak.Average(p => Vector3.Dot(p[3].position - K, n)) < 0f) n = -n;
        var hp = BaltaKollari.PozAl(BaltaKollari.SolBosta);
        float avucDogru = Vector3.Dot(cam.transform.rotation * (hp.donus * Vector3.right), n);
        float sirtKam = Vector3.Angle(-n, (cam.transform.position - K).normalized);
        float ucAvuc = parmak.Average(p => Vector3.Dot(p[3].position - K, n)) * 1000f;
        float bilek = BilekKirik(solAlt, solAltUc, el, "middle_01_l");
        float sagBilek = BilekKirik(sagAlt, sagAltUc, sagEl, "middle_01_r");
        float dirsekAci = Vector3.Angle(solUst.position - solAlt.position, solAltUc.position - solAlt.position);
        Cek(ad, minX, maxX, minY, maxY);
        float luma = Luma(vp, rects), lumaR = Luma(vpR, rects);
        var bp = bilekK.Select(i => cam.WorldToViewportPoint(Deri(i))).ToArray();
        float bilekEkran = bp.Length > 0 ? (float)bp.Count(q => q.z > 0f && q.x >= 0f && q.x <= 1f && q.y >= 0f && q.y <= 1f) / bp.Length : 0f;
        L($"    bilek / onkol ekranda %{F(100f * bilekEkran, "F0")}");
        L($"  {ad}: yumruk ekranda merkez ({F(ort.x)}, {F(ort.y)}) kutu x {F(minX)}-{F(maxX)} y {F(minY)}-{F(maxY)}, ekran ici %{F(100f * ici / vp.Length, "F0")}, arayuz alti %{F(100f * alti / vp.Length, "F0")}; " +
          $"elin sirti kameraya {F(sirtKam, "F0")} derece, sol bilek {F(bilek, "F0")} (sag {F(sagBilek, "F0")}), dirsek {F(dirsekAci, "F0")}, uc-avuc ort {F(ucAvuc, "F1")} mm, avuc cos {F(avucDogru, "F2")}, " +
          $"luma sol {F(luma)} sag {F(lumaR)}, gard dolgusu {F(bk.GardDolguSiddeti, "F4")}");
        csv.AppendLine(string.Join(",", ad, F(ort.x), F(ort.y), F(maxX - minX), F(maxY - minY), F((float)ici / vp.Length), F((float)alti / vp.Length), F(sirtKam, "F1"), F(bilek, "F1"), F(dirsekAci, "F1"), F(sagBilek, "F1"), F(ucAvuc, "F1"), F(avucDogru, "F2"), F(luma), F(lumaR)));
    }

    static void Cek(string ad, float minX, float maxX, float minY, float maxY)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        // 2 kat yakin kesit: yumrugun cevresi (ekran disina tasarsa kenara yaslanir)
        cam.targetTexture = rt2; cam.aspect = 16f / 9f;
        cam.Render();
        RenderTexture.active = rt2;
        float cx = Mathf.Clamp01((minX + maxX) * 0.5f) * 2560f, cy = Mathf.Clamp01((minY + maxY) * 0.5f) * 1440f;
        float x0 = Mathf.Clamp(cx - 450f, 0f, 2560f - 900f), y0 = Mathf.Clamp(cy - 350f, 0f, 1440f - 700f);
        tex2.ReadPixels(new Rect(x0, y0, 900, 700), 0, 0); tex2.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + "_yakin.png"), tex2.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = eski;
        // olcumde luma icin tam kare tekrar (yakin kesit tex'i degistirmedi; tex tam kare)
    }
}
