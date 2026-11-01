using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): Yanki Protokolu uctan uca. -ytOut <klasor> -ytSahne <yol>
// 1. dalga 20 sn "oynanir": yuru + keles, sarjor, magnuma gec, bomba at, yana yuru + keles. 2. dalgada yanki tekrarlar.
public static class YankiTest
{
    static string cikti, sahne;
    static int kare, asama;
    static float asamaBas;
    static GameManager gm;
    static StarterAssets.FirstPersonController fpc;
    static Camera kam;
    static Vector3 bas, yon, yan;
    static float sonAtis;
    static readonly HashSet<string> yapildi = new HashSet<string>();
    static readonly StringBuilder sb = new StringBuilder();
    static readonly BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[{Time.time,6:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, Path.GetFileNameWithoutExtension(sahne) + ".txt"), sb.ToString()); }
    static bool Bir(string ad) => yapildi.Add(ad);

    public static void Run()
    {
        cikti = Arg("-ytOut") ?? "X:/yanki";
        sahne = Arg("-ytSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir() { EditorApplication.update -= Tick; EditorApplication.isPlaying = false; EditorApplication.Exit(0); }

    static SilahTemel Aktif() => gm.Weapons.Select(w => w.GetComponent<SilahTemel>()).FirstOrDefault(s => s != null && s.silahAktif) ?? gm.Weapons[0].GetComponent<SilahTemel>();

    static void Ates()
    {
        var s = Aktif();
        typeof(SilahTemel).GetField("kalanMermi", Ozel).SetValue(s, 5);
        s.AtesEt();
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 3)
            {
                gm = GameManager.Instance;
                fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                kam = gm.benimCam != null ? gm.benimCam : Camera.main;
                L($"kam == Camera.main: {kam == Camera.main}");
                foreach (var b in kam.GetComponents<Behaviour>()) if (b.GetType().Name == "CinemachineBrain") b.enabled = false;
                gm.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                bas = fpc.transform.position;
                Vector3 dogma = gm.EnemySpawnPoint.Aggregate(Vector3.zero, (t, g) => t + g.transform.position) / gm.EnemySpawnPoint.Length;
                yon = dogma - bas; yon.y = 0f; yon.Normalize();
                yan = Vector3.Cross(Vector3.up, yon);
                L($"SAHNE {sahne}; yon {yon:F2}");
                asama = 1; asamaBas = Time.time;
                return;
            }
            if (kare < 3) return;
            float t = Time.time - asamaBas;
            var cc = fpc.GetComponent<CharacterController>();

            if (asama == 1)
            {
                // kayit: 0-6 yuru + keles, 6.5 sarjor, 9 magnum, 13 bomba, 15 keles + yana yuru
                Vector3 p = bas + yon * Mathf.Min(t, 6f) * 1.2f + (t > 14f ? yan * (t - 14f) * 1.0f : Vector3.zero);
                cc.enabled = false; fpc.transform.position = p; cc.enabled = true;
                Vector3 bakis = Quaternion.AngleAxis(Mathf.Sin(t * 0.7f) * 18f, Vector3.up) * yon;
                kam.transform.SetPositionAndRotation(p + Vector3.up * 1.6f, Quaternion.LookRotation(bakis + Vector3.up * 0.04f));
                bool ates = (t > 1.5f && t < 6f) || (t > 9.5f && t < 12f) || t > 15.5f;
                float aralik = t > 9f && t < 13f ? 0.5f : 0.15f;
                if (ates && Time.time - sonAtis > aralik) { sonAtis = Time.time; Ates(); }
                if (t > 6.5f && Bir("sarjor")) typeof(SilahTemel).GetMethod("SarjorDegistirBaslat", Ozel).Invoke(Aktif(), null);
                if (t > 9f && Bir("magnum")) typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { 2 });
                if (t > 13f && Bir("bomba")) typeof(BombaAtici).GetMethod("Birak", Ozel).Invoke(BombaAtici.Instance, null);
                if (t > 15f && Bir("keles")) typeof(GameManager).GetMethod("WeaponsChanged", Ozel).Invoke(gm, new object[] { 0 });
                if (t >= 20f)
                {
                    typeof(GameManager).GetField("remainingEnemy", Ozel).SetValue(gm, 1);
                    gm.EnemyCounterUpdate();
                    gm.StopAllCoroutines();
                    var kay = typeof(YankiProtokolu).GetField("kayitlar", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) as System.Collections.IDictionary;
                    var k0 = kay != null && kay.Contains(0) ? (YankiProtokolu.Kayit)kay[0] : null;
                    L(k0 != null ? $"kayit: {k0.kareler.Count} kare, {k0.atislar.Count} atis, {k0.bombalar.Count} bomba, {k0.sarjorlar.Count} sarjor, silahlar {string.Join(",", k0.kareler.Select(x => x.silah).Distinct())}" : "kayit YOK");
                    var y = Object.FindObjectsOfType<Yanki>();
                    L($"2. dalga: yanki {y.Length}");
                    var yy = y.FirstOrDefault();
                    if (yy != null)
                    {
                        var silah = yy.transform.Find("Silah");
                        var beden = yy.transform.Find("Beden");
                        L($"yanki bedeni: {(beden != null ? beden.GetComponentsInChildren<MeshRenderer>(true).Length : -1)} parca, deri {yy.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length}, silah modeli {(silah != null ? silah.childCount - 1 : -1)}");
                    }
                    // oyuncu geride, yerde (rezonans menzili disinda)
                    Vector3 geri = bas - yon * 12f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(geri, out var gh, 5f, UnityEngine.AI.NavMesh.AllAreas)) geri = gh.position;
                    cc.enabled = false; fpc.transform.position = geri; cc.enabled = true;
                    var prefab = gm.Stages[0].turler[0].prefab;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 zp = bas + yon * (35f + i * 9f) + yan * (i - 1.5f) * 2.5f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(zp, out var h, 6f, UnityEngine.AI.NavMesh.AllAreas)) zp = h.position;
                        var z = Object.Instantiate(prefab, zp, Quaternion.LookRotation(-yon)).GetComponent<Dusman>();
                        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
                    }
                    Yanki.ToplamIsabet = 0; Yanki.ToplamOldurme = 0;
                    yapildi.Clear();
                    asama = 2; asamaBas = Time.time;
                }
                return;
            }
            if (asama == 2)
            {
                var y = Object.FindObjectOfType<Yanki>();
                if (cekilecek != null && kare >= cekKare) { Cek(cekilecek); cekilecek = null; }
                if (y != null && cekilecek == null)
                {
                    if (t >= 0.45f && Bir("1")) Hazirla(y, "1_belirme", 1f);
                    else if (t >= 3f && Bir("2")) Hazirla(y, "2_keles_ates", 1f);
                    else if (t >= 4f && Bir("2b")) Yandan(y, "2b_keles_yan");
                    else if (t >= 5f && Bir("2c")) Yandan(y, "2c_keles_sag", true);
                    else if (t >= 7.1f && Bir("3")) Hazirla(y, "3_sarjor", 1f);
                    else if (t >= 10.6f && Bir("4")) Hazirla(y, "4_magnum", 1f);
                    else if (t >= 11.4f && Bir("4b")) Yandan(y, "4b_magnum_yan");
                    else if (t >= 13.25f && Bir("5")) Hazirla(y, "5_bomba_atis", 1f);
                    else if (t >= 15.12f && Bir("6"))
                    {
                        var hb = GameObject.Find("YankiBombasi");
                        L("bomba nesnesi: " + (hb != null ? hb.transform.position.ToString("F1") : "YOK"));
                        Vector3 hedef = hb != null ? hb.transform.position : y.transform.position + y.transform.forward * 12f;
                        Vector3 goz = y.transform.position - y.transform.forward * 1.5f + y.transform.right * 1.2f + Vector3.up * 2.4f;
                        var r = Quaternion.LookRotation(hedef + Vector3.up * 0.6f - goz);
                        kam.transform.SetPositionAndRotation(goz, r);
                        cekilecek = "6_bomba_patlama"; cekKare = kare + 2;
                    }
                    else if (t >= 16.6f && Bir("7"))
                    {
                        // rezonans: oyuncu yankinin yanina
                        cc.enabled = false; fpc.transform.position = y.transform.position - y.transform.forward * 3f + y.transform.right * 2f; cc.enabled = true;
                        Hazirla(y, "7_rezonans", 1.3f);
                    }
                    else if (t >= 18f && Bir("8"))
                    {
                        L($"rezonans: {y.Rezonans}");
                        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
                        var f = typeof(GeceGunduzSistemi).GetField("mevcutSaat", Ozel);
                        if (gg != null && f != null) f.SetValue(gg, 23f);
                        Hazirla(y, "8_gece", 1.2f);
                    }
                }
                if (t >= 22f)
                {
                    int canli = Dusman.Hepsi.Count(d => d != null && !d.OlduMu);
                    L($"yanki 22 sn: isabet {Yanki.ToplamIsabet}, oldurme {Yanki.ToplamOldurme}, kalan canli zombi {canli}/4");
                    // 3. dalga: sadece 2. dalganin yankisi olmali
                    typeof(GameManager).GetField("remainingEnemy", Ozel).SetValue(gm, 1);
                    gm.EnemyCounterUpdate();
                    gm.StopAllCoroutines();
                    asama = 3; asamaBas = Time.time;
                }
                return;
            }
            if (asama == 3 && t >= 2.5f)
            {
                var aktif = Object.FindObjectsOfType<Yanki>().Where(x => x.Aktif).ToArray();
                L($"3. dalga: aktif yanki {aktif.Length} ({string.Join(",", aktif.Select(x => "kayit dalga " + (x.Dalga + 1)))}), toplam nesne {Object.FindObjectsOfType<Yanki>().Length}");
                gm.AttackHealtBar(5f);
                var kayip = typeof(YankiProtokolu).GetField("kayipKayit", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                L("GameOver sonrasi kayip yanki kaydi: " + (kayip != null));
                Bitir();
            }
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }

    static string cekilecek;
    static int cekKare;

    static void Hazirla(Yanki y, string ad, float uzaklik)
    {
        // yankiyi capraz onden goren kamera (ana kamera da ayni yerde: etiket ona doner)
        Vector3 ileri = y.transform.forward;
        Vector3 goz = y.transform.position + (ileri * 3.2f + y.transform.right * 1.9f) * uzaklik + Vector3.up * (1.5f + 0.4f * (uzaklik - 1f));
        Quaternion r = Quaternion.LookRotation(y.transform.position + Vector3.up * 1.1f - goz);
        kam.transform.SetPositionAndRotation(goz, r);
        if (Camera.main != null && Camera.main != kam) Camera.main.transform.SetPositionAndRotation(goz, r);
        cekilecek = ad;
        cekKare = kare + 2;
    }

    // tutusu gormek icin yandan yakin kare (varsayilan sol yan)
    static void Yandan(Yanki y, string ad, bool sag = false)
    {
        // olcum: gorunen silah siniri ve eller silah uzayinda
        var sk = y.transform.Find("Silah");
        var rs = sk.GetComponentsInChildren<MeshRenderer>(false);
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var mr in rs) b.Encapsulate(mr.bounds);
            Vector3 Y(string n) { var t = y.transform.Find("Beden/" + n); return t != null ? sk.InverseTransformPoint(t.position) : Vector3.zero; }
            L($"  {ad}: gorunen merkez (silah uzayi) {sk.InverseTransformPoint(b.center):F3}, boyut {b.size:F2}; sagEl {Y("SagEl"):F3} solEl {Y("SolEl"):F3} sagOmuz {Y("SagOmuz"):F3} kafa {Y("Kafa"):F3}");
            if (ad == "2b_keles_yan" || ad == "4b_magnum_yan")
                foreach (var mr in rs)
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    L($"    parca {mr.name}: merkez {sk.InverseTransformPoint(mr.bounds.center):F3} boyut {mr.bounds.size:F3} mesh {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-")} malzeme {(mr.sharedMaterial != null ? mr.sharedMaterial.shader.name : "-")}");
                }
            L($"  {ad}: silah y {sk.position.y - y.transform.position.y:F2}, kafa y {y.transform.Find("Beden/Kafa").position.y - y.transform.position.y:F2}, ileri {sk.forward:F2}, govde ileri {y.transform.forward:F2}");
        }
        Vector3 goz = y.transform.position + y.transform.right * (sag ? 2.1f : -2.1f) + y.transform.forward * 0.5f + Vector3.up * 1.5f;
        Quaternion r = Quaternion.LookRotation(y.transform.position + y.transform.forward * 0.25f + Vector3.up * 1.25f - goz);
        kam.transform.SetPositionAndRotation(goz, r);
        if (Camera.main != null && Camera.main != kam) Camera.main.transform.SetPositionAndRotation(goz, r);
        cekilecek = ad;
        cekKare = kare + 2;
    }

    static void Cek(string ad)
    {
        var rt = new RenderTexture(1280, 720, 24);
        var eski = kam.targetTexture;
        kam.targetTexture = rt;
        kam.Render();
        // ekran noktalari (resmin ustune isaret koymak icin)
        var yk = Object.FindObjectOfType<Yanki>();
        if (yk != null && (ad.Contains("_yan") || ad.Contains("_sag") || ad.Contains("keles_ates")))
        {
            var sb2 = new StringBuilder("  NOKTA " + ad);
            var sk = yk.transform.Find("Silah");
            void N(string ism, Vector3 w) { var s = kam.WorldToScreenPoint(w); sb2.Append($" {ism}={s.x:F0},{720 - s.y:F0}"); }
            N("silah", sk.position);
            N("dipcik", sk.position - sk.forward * 0.44f);
            N("namlu", sk.position + sk.forward * 0.44f);
            foreach (var n in new[] { "SagOmuz", "SolOmuz", "SagDirsek", "SolDirsek", "SagEl", "SolEl", "Kafa" })
            { var t = yk.transform.Find("Beden/" + n); if (t != null) N(n, t.position); }
            L(sb2.ToString());
        }
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, Path.GetFileNameWithoutExtension(sahne) + "_" + ad + ".png"), tex.EncodeToPNG());
        L("goruntu " + ad);
    }
}
