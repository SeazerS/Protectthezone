using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 25.11 OrtamYonetmeni (kul zerresi, pervane, nefes, arama helikopteri, ufuk catismasi, ruzgar hamlesi).
// Her parca zorla tetiklenir, kareler + isik / parcacik / ortam isigi olculur; Karantina gecesi sonra Sehir (yagmur); acik / kapali kare suresi.
// -otOut <klasor> [-otKalite High]
public static class OrtamTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static GameManager oncekiGm;
    static string harita = "k";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static T Alan<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);

    public static void Run()
    {
        cikti = Arg("-otOut") ?? "E:/ptz_out/ortam_25_11";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        int hi = Array.IndexOf(QualitySettings.names, Arg("-otKalite") ?? "High");
        if (hi >= 0) QualitySettings.SetQualityLevel(hi, true);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));
    // bekleyen adımların önüne ekler (yoklama döngüleri için)
    static void Once(int bekle, Action a) => isler.Insert(0, (bekle, a));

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
            if (kare > 12000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        if (rt == null) rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        typeof(GameManager).GetMethod("LoadStage", O).Invoke(gm, new object[] { 0, 0f, false });
        gm.StopAllCoroutines();
        if (gm.gunSistemi != null) { gm.gunSistemi.saatDursun = true; gm.gunSistemi.Saat = YagmurluHava.Aktif != null ? gm.gunSistemi.Saat : 23f; }
    }

    static float Cek(string ad)
    {
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, harita + "_" + ad + ".jpg"), tex.EncodeToJPG(90));
        var px = tex.GetPixels32();
        double top = 0; int parlak = 0;
        for (int i = 0; i < px.Length; i += 7) { float l = (0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b) / 255f; top += l; if (l > 0.9f) parlak++; }
        int n = (px.Length + 6) / 7;
        Object.DestroyImmediate(tex);
        float ort = (float)(top / n);
        L($"kare {harita}_{ad}: ort parlaklik {ort:F3}, patlak %{100.0 * parlak / n:F1}");
        return ort;
    }

    static void Bak(float yaw, float pitch = 0f)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // bu oyunda artı eğim aşağı
    static void Nisan(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        Bak(yaw, Mathf.Clamp(pitch, -85f, 85f));
    }

    static SokakLambasi YakinLamba(Vector3 p, float enAz = 0f)
    {
        SokakLambasi en = null; float enU = float.MaxValue;
        foreach (var l in Object.FindObjectsOfType<SokakLambasi>())
        {
            if (l.isiklar == null || l.isiklar.Length == 0 || l.isiklar[0] == null || l.isiklar[0].type != LightType.Point || l.kablosuz) continue;
            float u = Vector3.Distance(p, l.transform.position);
            if (u < enU && u >= enAz) { enU = u; en = l; }
        }
        return en;
    }

    static OrtamYonetmeni Oy => OrtamYonetmeni.Aktif;
    static ParticleSystem Ps(string alan) => Oy != null ? Alan<ParticleSystem>(Oy, alan) : null;
    static int Sayi(string alan) { var p = Ps(alan); return p != null ? p.particleCount : -1; }

    static int PervaneSayisi()
    {
        var dizi = Oy != null ? Alan<Array>(Oy, "pervaneler") : null;
        if (dizi == null) return -1;
        int n = 0;
        foreach (var p in dizi) { var ps = (ParticleSystem)p.GetType().GetField("ps", O).GetValue(p); if (ps != null) n += ps.particleCount; }
        return n;
    }

    static Color ortamOnce;
    static int heliKilitGoruldu, heliKare0;
    static float heliEnYakin = float.MaxValue;
    static Vector3 heliIlk;

    static void Kur()
    {
        Bagla();
        harita = "k";
        Kontrol(Oy != null, "OrtamYonetmeni kuruldu");
        if (Oy == null) return;
        LambaBaslari();
        Ertele();
        Sonra(20, () => { Bak(0f, -4f); });
        Sonra(4, () => Cek("00_sokak_lambalar"));
        Sonra(2, () => { Bak(180f, -4f); });
        Sonra(4, () => Cek("00b_sokak_lambalar_arka"));
        Sonra(40, () =>
        {
            Kontrol(Sayi("zerreSistem") > 50, $"kul zerresi doldu: {Sayi("zerreSistem")}");
            var l = YakinLamba(fpc.transform.position);
            if (l == null) { L("lamba yok"); return; }
            Vector3 lp = l.isiklar[0].transform.position;
            Vector3 yon = fpc.transform.position - lp; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Isinla(new Vector3(lp.x, fpc.transform.position.y, lp.z) + yon * 4.5f);
            Nisan(lp + Vector3.down * 1.2f);
            L($"lamba {l.name}: parlaklik {l.Parlaklik:F2}, yukseklik {lp.y - fpc.transform.position.y:F1} m");
            var mb = new MaterialPropertyBlock();
            for (int i = 0; i < l.parlayanlar.Length; i++)
            {
                var r = l.parlayanlar[i];
                if (r == null) continue;
                int s = i < l.parlayanSira.Length ? l.parlayanSira[i] : 0;
                r.GetPropertyBlock(mb, s);
                var mf = r.GetComponent<MeshFilter>();
                L($"  parlayan {r.name}: acik {r.enabled}/{r.gameObject.activeInHierarchy}, gorunur {r.isVisible}, sira {s}, malzemeler [{string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name + (m.IsKeywordEnabled("_EMISSION") ? "+E" : "") : "-"))}], altmesh {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : -1)}, statik {r.isPartOfStaticBatch}, mpb emisyon {mb.GetColor("_EmissionColor")}, lod {(r.GetComponentInParent<LODGroup>() != null)}, uzaklik {Vector3.Distance(cam.transform.position, r.bounds.center):F1}");
            }
        });
        Sonra(60, () => { Cek("01_lamba_zerre"); Kontrol(PervaneSayisi() > 0, $"lambanin cevresinde pervane: {PervaneSayisi()}"); });
        Sonra(2, () => { var l = YakinLamba(fpc.transform.position); if (l != null) Nisan(l.isiklar[0].transform.position); });
        Sonra(4, () => Cek("02_pervane_yakin"));
        // nefes: bekle, buhar görününce kare
        Sonra(2, () => { Bak(fpc.transform.eulerAngles.y + 180f, 6f); NefesBekle(0); });
        // helikopter
        Sonra(5, () =>
        {
            ortamOnce = RenderSettings.ambientSkyColor;
            Oy.HelikopterBaslat(10f);
            heliKare0 = kare;
            heliIlk = Oy.HelikopterKonumu;
            Kontrol(OrtamYonetmeni.HelikopterUcuyor, "helikopter kalkti");
            var isik = Oy.HelikopterIsigi;
            Kontrol(isik != null && isik.enabled && isik.type == LightType.Spot, "isildak acik");
            var ses = Alan<AudioSource>(Oy, "heliSes");
            Kontrol(ses != null && ses.clip != null, $"helikopter sesi: {(ses != null && ses.clip != null ? ses.clip.name : "YOK")}");
            HeliIzle();
        });
        Sonra(2, () => L($"helikopter: en yakin yatay {heliEnYakin:F0} m, kilit goruldu {heliKilitGoruldu} kare"));
        Sonra(2, () =>
        {
            Kontrol(heliKilitGoruldu > 30, $"isildak oyuncuyu izledi ({heliKilitGoruldu} kare)");
            Kontrol(!OrtamYonetmeni.HelikopterUcuyor && !Oy.HelikopterIsigi.enabled, "gecis bitti, isik sondu");
            Kontrol(Oy.HamleSayisi >= 1, $"yakin geciste pervane ruzgari: hamle {Oy.HamleSayisi}");
        });
        // ufuk
        Sonra(4, () =>
        {
            Bak(fpc.transform.eulerAngles.y, -8f);
            Cek("10_ufuk_once");
            ortamOnce = RenderSettings.ambientSkyColor;
            Oy.UfukBaslat();
        });
        Sonra(2, () =>
        {
            Color simdi = RenderSettings.ambientSkyColor;
            Kontrol(Oy.UfukParlakligi > 0.4f, $"ufuk cakti: parlaklik {Oy.UfukParlakligi:F2}, isik {Alan<Light>(Oy, "ufukIsik").intensity:F0}");
            Kontrol(simdi.r > ortamOnce.r + 0.003f, $"ortam isigi turuncuya kaydi: {ortamOnce} -> {simdi}");
            Cek("11_ufuk_cakis");
        });
        Sonra(60, () =>
        {
            Kontrol(!Alan<Light>(Oy, "ufukIsik").enabled || Oy.UfukParlakligi < 0.01f, "ufuk isigi sondu");
            Kontrol((RenderSettings.ambientSkyColor - ortamOnce).maxColorComponent < 0.003f, $"ortam isigi geri dondu (birikme yok): {RenderSettings.ambientSkyColor}");
        });
        // rüzgâr
        Sonra(4, () => { Oy.HamleBaslat(); Bak(fpc.transform.eulerAngles.y + 90f, 4f); });
        Sonra(30, () =>
        {
            Kontrol(Sayi("copSistem") > 0, $"kagit savruluyor: {Sayi("copSistem")}");
            Kontrol(OrtamSesleri.HamleCarpani > 1.2f, $"ruzgar sesi kabardi: x{OrtamSesleri.HamleCarpani:F2}");
            Cek("12_hamle");
        });
        Sonra(25, () => Cek("13_hamle2"));
        Sonra(220, () => Kontrol(Mathf.Abs(OrtamSesleri.HamleCarpani - 1f) < 0.01f, $"hamle bitti, ruzgar sesi normal: x{OrtamSesleri.HamleCarpani:F2}"));
        // duraklatma: helikopter durur
        Sonra(2, () =>
        {
            Oy.HelikopterBaslat(30f);
            Time.timeScale = 0f;
        });
        Sonra(2, () => heliIlk = Oy.HelikopterKonumu);
        Sonra(20, () =>
        {
            Kontrol((Oy.HelikopterKonumu - heliIlk).magnitude < 0.5f, $"duraklatmada helikopter durdu ({(Oy.HelikopterKonumu - heliIlk).magnitude:F2} m)");
            Time.timeScale = 1f;
        });
        // kare süresi: açık / kapalı (gürültülü, bilgi); helikopter indirilir, ölçüm sürekli parçalar arasında
        Sonra(2, () => { typeof(OrtamYonetmeni).GetMethod("HeliBitir", O).Invoke(Oy, null); Olc("acik", true); });
        Sonra(2, () => { Kontrol(true, "olcum alindi"); SehireGec(); });
    }

    // 25.11: ampul malzemesinde emisyon anahtarı açık mı, özellik bloğu parlıyor mu (lambanın başı ölü duruyordu)
    static void LambaBaslari()
    {
        int lamba = 0, yanik = 0, parca = 0;
        var mpb = new MaterialPropertyBlock();
        foreach (var l in Object.FindObjectsOfType<SokakLambasi>())
        {
            if (l.parlayanlar == null || l.parlayanlar.Length == 0) continue;
            lamba++;
            bool hepsi = true;
            for (int i = 0; i < l.parlayanlar.Length; i++)
            {
                var r = l.parlayanlar[i];
                if (r == null) continue;
                parca++;
                int s = i < l.parlayanSira.Length ? l.parlayanSira[i] : 0;
                var m = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                r.GetPropertyBlock(mpb, s);
                bool ok = m != null && m.IsKeywordEnabled("_EMISSION");
                if (!ok) hepsi = false;
            }
            if (hepsi) yanik++;
        }
        L($"lamba baslari: {lamba} lamba, {parca} parlayan parca (LOD dahil)");
        Kontrol(lamba > 0 && yanik == lamba, $"butun lamba baslarinda emisyon acik: {yanik} / {lamba}");
    }

    // testte kendiliğinden gelen helikopter / ufuk / hamle karışmasın
    static void Ertele()
    {
        foreach (var ad in new[] { "sonrakiHeli", "sonrakiUfuk", "sonrakiHamle" })
            typeof(OrtamYonetmeni).GetField(ad, O).SetValue(Oy, Time.time + 100000f);
    }

    static void NefesBekle(int deneme)
    {
        if (Sayi("nefesSistem") >= 4)
        {
            Cek("03_nefes");
            Kontrol(true, $"nefes buhari: {Sayi("nefesSistem")} parcacik ({deneme} kare beklendi)");
            return;
        }
        if (deneme > 200) { Kontrol(false, "nefes buhari gorulmedi"); return; }
        Once(1, () => NefesBekle(deneme + 1));
    }

    static void HeliIzle()
    {
        if (!OrtamYonetmeni.HelikopterUcuyor || kare - heliKare0 > 1200) return;
        Vector3 h = Oy.HelikopterKonumu, o = fpc.transform.position;
        float yatay = Vector2.Distance(new Vector2(h.x, h.z), new Vector2(o.x, o.z));
        heliEnYakin = Mathf.Min(heliEnYakin, yatay);
        if (Oy.HelikopterKilidi == 2) heliKilitGoruldu++;
        int g = kare - heliKare0;
        // kamera yönü FPC'nin LateUpdate'inde uygulanıyor: bak, iki kare sonra çek
        if (g == 118) Nisan(h);
        if (g == 120) Cek("04_heli_yaklasiyor");
        if (g == 248) Nisan(h);
        if (g == 250) Cek("04b_heli_yandan");
        if (Oy.HelikopterKilidi == 2 && heliKilitGoruldu == 23) Nisan(h);
        if (Oy.HelikopterKilidi == 2 && heliKilitGoruldu == 25) Cek("05_heli_kilit_isiga_bak");
        if (Oy.HelikopterKilidi == 2 && heliKilitGoruldu == 27) { Vector3 ileri = (h - o); ileri.y = 0f; Bak(Mathf.Atan2(-ileri.x, -ileri.z) * Mathf.Rad2Deg, 28f); }
        if (Oy.HelikopterKilidi == 2 && heliKilitGoruldu == 29) { Cek("06_heli_kilit_yere_bak"); { var li = Oy.HelikopterIsigi; Vector3 hedefY = o + Vector3.up * 1.3f - li.transform.position; bool gorus = !Physics.Raycast(li.transform.position, hedefY.normalized, hedefY.magnitude - 0.5f, Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore); L($"  isildak -> oyuncu: gorus {gorus}, aci {Vector3.Angle(li.transform.forward, hedefY):F1} (yarim koni {li.spotAngle * 0.5f:F1}), uzaklik {hedefY.magnitude:F0} m, menzil {li.range:F0}"); Kontrol(gorus && Vector3.Angle(li.transform.forward, hedefY) < li.spotAngle * 0.5f, "isildak oyuncuyu aydinlatiyor"); } Kontrol(Oy.HelikopterIsigi.intensity > 1000f, $"isildak gucu {Oy.HelikopterIsigi.intensity:F0}, golge {Oy.HelikopterIsigi.shadows}"); }
        if (g == 518) Nisan(h);
        if (g == 520) Cek("07_heli_uzaklasiyor");
        Once(1, HeliIzle);
    }

    static void Olc(string etiket, bool acik)
    {
        if (Oy == null) return;
        Bak(0f, 2f);
        var sw = new Stopwatch();
        var sureler = new List<double>();
        int n = 0;
        Action adim = null;
        adim = () =>
        {
            if (n > 0) sureler.Add(sw.Elapsed.TotalMilliseconds);
            sw.Restart();
            n++;
            if (n < 150) { Once(1, adim); return; }
            sureler.Sort();
            L($"kare suresi ({etiket}): medyan {sureler[sureler.Count / 2]:F2} ms, %90 {sureler[(int)(sureler.Count * 0.9f)]:F2} ms");
            if (acik)
            {
                Oy.enabled = false;
                foreach (var ps in Oy.GetComponentsInChildren<ParticleSystem>()) ps.gameObject.SetActive(false);
                Once(2, () => Olc("kapali", false));
            }
            else
            {
                foreach (Transform t in Oy.transform) if (t.name.StartsWith("Ortam_") && !t.name.Contains("Helikopter")) t.gameObject.SetActive(true);
                Oy.enabled = true;
            }
        };
        Once(1, adim);
    }

    static void SehireGec()
    {
        Sonra(5, () =>
        {
            oncekiGm = GameManager.Instance;
            GameManager.YeniOyunHazirla();
            typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
            SceneManager.LoadScene("SampleScene");
        });
        Sonra(5, SehirBekle);
    }

    static void SehirBekle()
    {
        if (GameManager.Instance == null || GameManager.Instance == oncekiGm)
        {
            if (kare > 11000) { L("Sehir yuklenmedi"); hata++; return; }
            Once(5, SehirBekle);
            return;
        }
        Sonra(40, () => { Bagla(); harita = "s"; Bak(0f); });
        Sonra(30, () =>
        {
            Kontrol(Oy != null, "Sehir: OrtamYonetmeni");
            Kontrol(Ps("zerreSistem") == null, "Sehir: yagmurda kul zerresi yok");
            LambaBaslari();
            Ertele();
            Cek("01_sokak");
            heliKilitGoruldu = 0; heliEnYakin = float.MaxValue;
            Oy.HelikopterBaslat(10f);
            heliKare0 = kare;
            HeliIzle();
        });
        Sonra(2, () => Kontrol(heliKilitGoruldu > 30, $"Sehir: isildak oyuncuyu izledi ({heliKilitGoruldu} kare)"));
        Sonra(2, () => { Bak(fpc.transform.eulerAngles.y, -8f); Oy.UfukBaslat(); });
        Sonra(2, () => { Cek("11_ufuk_cakis"); Kontrol(Oy.UfukParlakligi > 0.3f, $"Sehir: ufuk cakti {Oy.UfukParlakligi:F2}"); });
        Sonra(5, () => { Oy.HamleBaslat(); Bak(fpc.transform.eulerAngles.y + 90f, 4f); });
        Sonra(30, () => { Cek("12_hamle"); Kontrol(Sayi("copSistem") > 0, $"Sehir: kagit savruluyor {Sayi("copSistem")}"); });
        Sonra(2, () => NefesBekle(0));
        Sonra(5, () => L("tamamlandi"));
    }
}
