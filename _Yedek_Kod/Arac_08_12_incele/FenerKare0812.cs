using System;
using System.Collections;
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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable B - fener gorunurluk kareleri. Oyuncu jeneratorun dibinden dogma yoluna bakar; yollarin en karanlik
// kolunda 8 / 15 / 25 m'de uc zombi durur. Fener kapali / acik x parlaklik varsayilan (0.5) / en ust (1.0) = dort kare; sonra karartmada ayni dort kare.
// Her karede zombi basina kutu ici / cevre parlakligi (kontrast). -fkOut <klasor>  -fkSahne KarantinaSokagi | SampleScene
public static class FenerKare0812
{
    static string cikti, sahne;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static ElFeneri fener;
    static RenderTexture rt;
    static Texture2D tex;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-fkOut") ?? "E:/ptz_out/fener_08_12";
        sahne = Arg("-fkSahne") ?? "KarantinaSokagi";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene($"Assets/Scenes/{sahne}.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
            if (kare < 60) return;
            if (akis == null) akis = Akis();
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Parlaklik.Uygula(Parlaklik.Varsayilan);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - (fpc.transform.position + Vector3.up * 1.5f);
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // ZombiOzellikleri.IsikOlc ile ayni yaklasim (gece agirligi + noktasal / spot isiklar), fener haric
    static Light[] isiklar;
    static float IsikOlc(Vector3 p)
    {
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        float t = gun != null ? 1f - gun.GeceAgirligi : 0f;
        foreach (var l in isiklar)
        {
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.01f || l.type == LightType.Directional) continue;
            if (fener != null && l.transform.IsChildOf(fener.transform)) continue;
            Vector3 fark = p - l.transform.position;
            float uzak = fark.magnitude;
            if (uzak > l.range || uzak < 0.001f) continue;
            float att = 1f - uzak / l.range; att *= att;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, fark / uzak), yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            t += l.intensity * att * 0.09f;
        }
        return t;
    }

    static bool Gorulur(Vector3 goz, Vector3 hedef)
    {
        Vector3 f = hedef - goz;
        return !Physics.Raycast(goz, f.normalized, f.magnitude - 0.3f, Physics.DefaultRaycastLayers & ~(1 << 8), QueryTriggerInteraction.Ignore);
    }

    // ---------------------------------------------------------------- kontrast: zombinin ekran kutusu ici / cevresi (sRGB luma)
    static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    static string Kontrast(Dusman d)
    {
        var rs = d.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer)).ToArray();
        if (rs.Length == 0) return "orgu yok";
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float x0 = 9999, y0 = 9999, x1 = -9999, y1 = -9999;
        for (int c = 0; c < 8; c++)
        {
            Vector3 p = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            Vector3 v = cam.WorldToViewportPoint(p);
            if (v.z <= 0f) return "kamera arkasinda";
            x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
        }
        int W = tex.width, H = tex.height;
        // kutunun ortadaki %60'i govde (kenarlar arka plan karisir), cevre halka kutunun 1.6 kati
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hw = (x1 - x0) * 0.5f, hh = (y1 - y0) * 0.5f;
        int ix0 = Mathf.Clamp((int)((cx - hw * 0.3f) * W), 0, W - 1), ix1 = Mathf.Clamp((int)((cx + hw * 0.3f) * W), 0, W - 1);
        int iy0 = Mathf.Clamp((int)((cy - hh * 0.6f) * H), 0, H - 1), iy1 = Mathf.Clamp((int)((cy + hh * 0.6f) * H), 0, H - 1);
        int ox0 = Mathf.Clamp((int)((cx - hw * 1.6f) * W), 0, W - 1), ox1 = Mathf.Clamp((int)((cx + hw * 1.6f) * W), 0, W - 1);
        int oy0 = Mathf.Clamp((int)((cy - hh * 1.3f) * H), 0, H - 1), oy1 = Mathf.Clamp((int)((cy + hh * 1.3f) * H), 0, H - 1);
        double ic = 0, cevre = 0; int nIc = 0, nCevre = 0;
        var ici = new List<float>();
        var px = tex.GetPixels(ox0, oy0, ox1 - ox0 + 1, oy1 - oy0 + 1);
        int w = ox1 - ox0 + 1;
        for (int y = oy0; y <= oy1; y++)
            for (int x = ox0; x <= ox1; x++)
            {
                float l = Luma(px[(y - oy0) * w + (x - ox0)]);
                bool icinde = x >= ix0 && x <= ix1 && y >= iy0 && y <= iy1;
                bool kutuda = x >= (int)(x0 * W) && x <= (int)(x1 * W) && y >= (int)(y0 * H) && y <= (int)(y1 * H);
                if (icinde) { ic += l; nIc++; ici.Add(l); }
                else if (!kutuda) { cevre += l; nCevre++; }
            }
        if (nIc == 0 || nCevre == 0) return $"kutu ekran disi ({x0:F2}-{x1:F2}, {y0:F2}-{y1:F2})";
        float mi = (float)(ic / nIc), mc = (float)(cevre / nCevre);
        ici.Sort();
        float p90 = ici[Mathf.Clamp((int)(ici.Count * 0.9f), 0, ici.Count - 1)];
        return $"ic {mi:F3} cevre {mc:F3} fark {mi - mc:+0.000;-0.000} weber {(mi - mc) / Mathf.Max(0.01f, mc):+0.00;-0.00} ic_p90 {p90:F3} kutu {(x1 - x0) * W:F0}x{(y1 - y0) * H:F0} px";
    }

    // ---------------------------------------------------------------- akis
    static readonly List<Dusman> zombiler = new List<Dusman>();
    static readonly float[] Mesafe = { 8f, 15f, 25f };

    static IEnumerator Akis()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        fener = ElFeneri.Aktif;
        cam = gm.benimCam;
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Kontrol(fener != null, $"{sahne}: ElFeneri.Aktif dolu");
        if (fener == null) yield break;
        isiklar = Object.FindObjectsOfType<Light>();
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        L($"{sahne}: isik {isiklar.Length}, gece agirligi {(gun != null ? gun.GeceAgirligi : -1f):F2}, sebeke acik {ElektrikSebekesi.Aktif?.AcikSayisi}/{ElektrikSebekesi.Aktif?.Toplam}, " +
          $"ortam {RenderSettings.ambientMode} {RenderSettings.ambientLight} x{RenderSettings.ambientIntensity:F2}, parlaklik {Parlaklik.Deger:F2}");
        yield return 10;

        // yol secimi: her dogma noktasindan jeneratorlerin ortasina yol; oyuncu hedefe 3 m kala, 8 / 15 / 25 m'deki noktalar gorulur ve en karanlik
        Vector3 hedef = gm.EnemyAttackPoint.Aggregate(Vector3.zero, (s, g) => s + g.transform.position) / gm.EnemyAttackPoint.Length;
        var baslar = gm.EnemySpawnPoint.Select(g => g.transform.position).ToList();
        var yol = new NavMeshPath();
        float enIyi = 999f; Vector3 enOyuncu = hedef; Vector3[] enNokta = null; string enAd = "-";
        for (int bi = 0; bi < baslar.Count; bi++)
        {
            if (!NavMesh.CalculatePath(baslar[bi], hedef, NavMesh.AllAreas, yol) || yol.corners.Length < 2) continue;
            // yolu ince orneklere ayir (ters: hedeften basa)
            var ornek = new List<Vector3>();
            for (int c = yol.corners.Length - 1; c > 0; c--)
            {
                Vector3 a = yol.corners[c], z = yol.corners[c - 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, z) / 0.5f));
                for (int i = 0; i < n; i++) ornek.Add(Vector3.Lerp(a, z, i / (float)n));
            }
            float yolBoy = 0f; int oi = 0;
            for (; oi < ornek.Count - 1 && yolBoy < 3f; oi++) yolBoy += Vector3.Distance(ornek[oi], ornek[oi + 1]);
            Vector3 oyuncu = ornek[oi];
            var noktalar = new Vector3[3]; bool tamam = true; float isikTop = 0f; int gorunen = 0;
            for (int m = 0; m < 3; m++)
            {
                int j = oi;
                while (j < ornek.Count - 1 && Vector3.Distance(ornek[j], oyuncu) < Mesafe[m]) j++;
                if (Vector3.Distance(ornek[j], oyuncu) < Mesafe[m] - 1.5f) { tamam = false; break; }
                noktalar[m] = ornek[j];
                isikTop += IsikOlc(ornek[j] + Vector3.up * 1.2f);
                if (Gorulur(oyuncu + Vector3.up * 1.55f, ornek[j] + Vector3.up * 1.2f)) gorunen++;
            }
            if (!tamam) continue;
            float puan = isikTop + (3 - gorunen) * 2f;
            L($"   yol {bi}: oyuncu {oyuncu:F1}, isik toplam {isikTop:F2}, gorunen {gorunen}/3, puan {puan:F2}");
            if (puan < enIyi) { enIyi = puan; enOyuncu = oyuncu; enNokta = noktalar; enAd = "yol" + bi; }
        }
        Kontrol(enNokta != null, $"{sahne}: karanlik yol secildi ({enAd}, puan {enIyi:F2})");
        if (enNokta == null) yield break;

        var son = gm.Stages.Length - 1;
        var kalip = gm.Stages[son].turler.Select(t => t.prefab).First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f && !p.name.StartsWith("Zombiegirl") && !p.name.StartsWith("copzombie"));
        Isinla(enOyuncu);
        yield return 5;
        for (int m = 0; m < 3; m++)
        {
            Cagir(gm, "DusmanOlustur", kalip);
            var d = Dusman.Hepsi.Last();
            var ajan = d.GetComponent<NavMeshAgent>();
            if (NavMesh.SamplePosition(enNokta[m], out NavMeshHit h, 4f, NavMesh.AllAreas)) ajan.Warp(h.position);
            ajan.isStopped = true; ajan.velocity = Vector3.zero;
            Vector3 y = fpc.transform.position - d.transform.position; y.y = 0f;
            if (y.sqrMagnitude > 0.01f) d.transform.rotation = Quaternion.LookRotation(y);
            zombiler.Add(d);
        }
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return 3;
        // 15 m'deki zombinin gogsune bak
        Bak(zombiler[1].transform.position + Vector3.up * 1.2f);
        yield return 30;
        for (int m = 0; m < 3; m++)
            L($"   zombi {Mesafe[m]:F0} m: {zombiler[m].name} konum {zombiler[m].transform.position:F1}, oyuncuya {Vector3.Distance(zombiler[m].transform.position, fpc.transform.position):F1} m, isik {IsikOlc(zombiler[m].transform.position + Vector3.up * 1.2f):F2}");

        foreach (bool karartma in new[] { false, true })
        {
            if (karartma)
            {
                if (ElektrikSebekesi.Aktif == null) { L($"{sahne}: sebeke yok, karartma atlandi"); break; }
                ElektrikSebekesi.Aktif.Karartma(true);
                yield return 90;
                isiklar = Object.FindObjectsOfType<Light>();
                L($"{sahne} KARARTMA: sebeke acik {ElektrikSebekesi.Aktif.AcikSayisi}/{ElektrikSebekesi.Aktif.Toplam}");
                for (int m = 0; m < 3; m++) L($"   zombi {Mesafe[m]:F0} m isik (karartma) {IsikOlc(zombiler[m].transform.position + Vector3.up * 1.2f):F2}");
            }
            foreach (float par in new[] { Parlaklik.Varsayilan, 1f })
                foreach (bool acik in new[] { false, true })
                {
                    fener.TestPil(1f);
                    fener.TestAc(acik);
                    Parlaklik.Uygula(par);
                    Bak(zombiler[1].transform.position + Vector3.up * 1.2f);
                    yield return 20;
                    string ad = $"{sahne}_{(karartma ? "karartma" : "normal")}_parlak{(par > 0.75f ? "ust" : "var")}_fener{(acik ? "acik" : "kapali")}";
                    Cek(ad);
                    L($"KARE {ad}: fener {(fener.Acik ? "acik" : "kapali")} pil {fener.Pil:F2}, parlaklik {Parlaklik.Deger:F2} (gama ofset {Parlaklik.Ofset:+0.000;-0.000})");
                    for (int m = 0; m < 3; m++) L($"   {Mesafe[m]:F0} m: {Kontrast(zombiler[m])}");
                }
            fener.TestAc(false);
        }
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        Parlaklik.Uygula(Parlaklik.Varsayilan);
        yield return 5;
    }
}
