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

// GECICI (sadece kopyada, ses kapali): Sehir dogma noktalari + kutu yerleri + sniper dolum sesi testi
public static class DogmaKutuTest
{
    static string cikti = "X:/kutu_dogma/test";
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static StarterAssets.FirstPersonController fpc;
    static bool kuruldu;
    static float bas;
    static int asama;
    static readonly Dictionary<Dusman, (float t, int nokta, float oyuncuUzak, bool gorur)> dogan = new Dictionary<Dusman, (float, int, float, bool)>();
    static readonly Dictionary<Dusman, float> varis = new Dictionary<Dusman, float>();
    static readonly int[,] sayac = new int[4, 8];

    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null) { var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length); if (m != null) return m.Invoke(o, a); t = t.BaseType; }
        throw new Exception("metot yok " + ad);
    }

    public static void Run()
    {
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Isinla(Vector3 p, float yaw)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        cc.enabled = true;
        Alan(fpc.GetType(), "_cinemachineTargetPitch").SetValue(fpc, 0f);
    }

    static int EnYakinNokta(Vector3 p)
    {
        int en = -1; float d = 1e9f;
        for (int i = 0; i < gm.EnemySpawnPoint.Length; i++)
        {
            float x = (gm.EnemySpawnPoint[i].transform.position - p).sqrMagnitude;
            if (x < d) { d = x; en = i; }
        }
        return d < 25f ? en : -1;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare > 9000) { L("zaman asimi"); Bitir(2); return; }
            if (!kuruldu)
            {
                if (GirisSahnesi.Oynuyor || kare < 40 || GameManager.Instance == null) return;
                kuruldu = true;
                gm = GameManager.Instance;
                fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                Alan(gm.GetType(), "remainingEnemy").SetValue(gm, 999);
                Alan(gm.GetType(), "enemyNumber").SetValue(gm, 400);
                bas = Time.time;
                L($"kuruldu; dogma noktasi {gm.EnemySpawnPoint.Length}; oyuncu {fpc.transform.position}");
                foreach (var m in Object.FindObjectsOfType<MermiKutusu>()) L($"mermi kutusu {m.transform.position} ortaya {Vector2.Distance(new Vector2(m.transform.position.x, m.transform.position.z), new Vector2(18f, -10f)):F0} m");
                asama = 0;
                return;
            }
            float t = Time.time - bas;
            // asamalar: 0 baslangicta kuzeye bak (75 sn), 1 bati noktasinin 7 m dibinde (40 sn), 2 dogu noktasina 35 m'den bakar (40 sn), 3 sniper dolum
            int yeni = t < 100f ? 0 : t < 140f ? 1 : t < 180f ? 2 : 3;
            if (yeni != asama || (asama == 0 && kare == 41))
            {
                asama = yeni;
                if (asama == 1) { Vector3 p = gm.EnemySpawnPoint[4].transform.position; Isinla(p + new Vector3(7f, 0.1f, 0f), -90f); L("asama 1: bati noktasinin 7 m dibinde, ona bakiyor"); }
                if (asama == 2) { Vector3 p = gm.EnemySpawnPoint[5].transform.position; Vector3 o = p + new Vector3(-35f, 0.1f, 0f); Isinla(o, 90f); L($"asama 2: dogu noktasina 35 m'den bakiyor, gorus: {!Physics.Linecast(o + Vector3.up * 1.5f, p + Vector3.up * 1.2f)}"); }
                if (asama == 3) SniperBasla();
            }
            if (asama == 0 && kare == 42) Isinla(new Vector3(8f, fpc.transform.position.y, -60f), 0f);

            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null) continue;
                if (!dogan.ContainsKey(d))
                {
                    int n = EnYakinNokta(d.transform.position);
                    float u = Vector3.Distance(d.transform.position, fpc.transform.position);
                    bool gorur = n >= 0 && (bool)Cagir(gm, "OyuncuGoruyor", gm.EnemySpawnPoint[n].transform.position);
                    dogan[d] = (Time.time, n, u, gorur);
                    if (n >= 0 && asama < 3) sayac[asama, n]++;
                    if (u < 22f) L($"UYARI oyuncuya {u:F0} m'de dogdu: {d.name} nokta {n}");
                }
                if (d.VuruyorMu && !varis.ContainsKey(d)) varis[d] = Time.time - dogan[d].t;
                // 1-2. asamada dogum aksin: 15 sn'lik zombi kaldirilir
                if ((asama == 1 || asama == 2) && !d.OlduMu && Time.time - dogan[d].t > 15f) Object.Destroy(d.gameObject);
            }
            // jeneratore varanlari oldur (bar bitmesin)
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && d.VuruyorMu && !d.OlduMu) d.Death(false);
            if (gm.AttackHeal < 0.5f) gm.HealHealtBar(1f);
            if (asama == 3) SniperIzle();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static SilahTemel sn;
    static float snBas = -1f;
    static int snAdim;
    static void SniperBasla()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Ozet();
        int i = Array.FindIndex(gm.Weapons, w => w != null && w.GetComponent<Sniper>() != null);
        Cagir(gm, "WeaponsChanged", i);
        sn = gm.Weapons[i].GetComponent<SilahTemel>();
        L("sniper secildi, eski dolum klibi: " + (sn.sarjorSesi.clip != null ? sn.sarjorSesi.clip.name : "-"));
    }

    static void SniperIzle()
    {
        if (snAdim == 0 && sn.silahAktif && sn.atesEdebilirMi)
        {
            snAdim = 1;
            Alan(sn.GetType(), "kalanMermi").SetValue(sn, 1);
            Alan(sn.GetType(), "toplamMermi").SetValue(sn, 10);
            Cagir(sn, "SarjorDegistirBaslat");
            snBas = Time.time;
            L($"dolum basladi; klip {(sn.sarjorSesi.clip != null ? sn.sarjorSesi.clip.name : "-")} ({(sn.sarjorSesi.clip != null ? sn.sarjorSesi.clip.length : 0f):F2} sn)");
        }
        if (snAdim == 1)
        {
            var an = (Animator)Alan(sn.GetType(), "Animatorum").GetValue(sn);
            var st = an.GetCurrentAnimatorStateInfo(0);
            if (!st.IsName("MermiDegistirme") && Time.time - snBas > 0.3f)
            {
                snAdim = 2;
                L($"dolum bitti: {Time.time - snBas:F2} sn (ses 3.45 sn); ates edebilir={sn.atesEdebilirMi}, kalan mermi {Alan(sn.GetType(), "kalanMermi").GetValue(sn)}");
                Bitir(hata == 0 ? 0 : 1);
            }
            else if (Time.time - snBas > 8f) { L("dolum bitmedi"); Bitir(1); }
        }
    }

    static void Ozet()
    {
        string[] ad = { "baslangic, kuzeye bakar", "bati noktasinin dibinde", "doguya 35 m'den bakar" };
        for (int a = 0; a < 3; a++)
            L($"asama {a} ({ad[a]}): nokta sayilari " + string.Join(" ", Enumerable.Range(0, gm.EnemySpawnPoint.Length).Select(n => $"N{n + 1}:{sayac[a, n]}")));
        var v = varis.Values.ToList();
        L($"dogan {dogan.Count}, jeneratore varan {v.Count}; varis suresi ort {(v.Count > 0 ? v.Average() : 0f):F0} sn (en kisa {(v.Count > 0 ? v.Min() : 0f):F0}, en uzun {(v.Count > 0 ? v.Max() : 0f):F0})");
        L($"oyuncunun gordugu noktada dogan: {dogan.Values.Count(x => x.gorur)}; 22 m'den yakin dogan: {dogan.Values.Count(x => x.oyuncuUzak < 22f)}");
    }

    static void Bitir(int kod)
    {
        L($"BITTI kod={kod} hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
