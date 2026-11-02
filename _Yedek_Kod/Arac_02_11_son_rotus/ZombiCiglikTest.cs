using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): izci zombi - pompali tek atista olur mu, ciglikta durur mu, kosu animasyon hizi
// -zcOut <dosya>
public static class ZombiCiglikTest
{
    static string cikti;
    static readonly StringBuilder sb = new StringBuilder();
    static int kare, adim;
    static float adimBas;
    static GameManager gm;
    static GameObject izciPrefab;
    static Dusman a, b;
    static bool bCiglik; static float bCiglikBas = -1f, bKosuBas = -1f;
    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[t{Time.time:F2}] {s}"); File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false)); }

    public static void Run()
    {
        cikti = Arg("-zcOut") ?? "X:/zombi_ciglik.txt";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}\n{st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static Dusman Dogur(int sp, int at)
    {
        var go = Object.Instantiate(izciPrefab, gm.EnemySpawnPoint[sp].transform.position, Quaternion.identity);
        var d = go.GetComponent<Dusman>();
        d.DusmanBelirtec(gm.EnemyAttackPoint[at]);
        go.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return d;
    }

    static string Durum(Dusman d)
    {
        var ag = d.GetComponent<NavMeshAgent>(); var an = d.GetComponent<Animator>();
        var st = an.GetCurrentAnimatorStateInfo(0);
        string ad = st.IsName("Scream") ? "Scream" : st.IsName("Run") ? "Run" : st.IsName("Walk") ? "Walk" : st.IsName("Death") ? "Death" : st.shortNameHash.ToString();
        return $"can {d.heal:F0} oldu {d.OlduMu} bagisik {d.zararGormezMi} isStopped {(ag.enabled ? ag.isStopped.ToString() : "-")} hiz {ag.velocity.magnitude:F2} ajanHiz {ag.speed:F2} anim {ad} animHiz {an.speed:F2}";
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (gm == null)
            {
                if (kare < 40 || GameManager.Instance == null) return;
                gm = GameManager.Instance;
                foreach (var t in gm.Stages[0].turler) if (t.prefab != null && t.prefab.name.Contains("Girlscout")) izciPrefab = t.prefab;
                L("izci prefab: " + (izciPrefab != null ? izciPrefab.name : "YOK"));
                // dalganin kendi zombileri karismasin
                gm.StopAllCoroutines();
                adim = 1; adimBas = Time.time;
                return;
            }
            foreach (var d in Dusman.Hepsi.ToList()) if (d != null && d != a && d != b && !d.OlduMu) Object.Destroy(d.gameObject);
            float T = Time.time - adimBas;
            switch (adim)
            {
                case 1:
                    a = Dogur(0, 0); L("A dogdu (pompali tek atis testi)"); adim = 2; adimBas = Time.time; break;
                case 2:
                    if (T < 2f) return;
                    L("A once: " + Durum(a));
                    // pompali gibi: ayni karede 6 sacma x 25
                    for (int i = 0; i < 6; i++) a.EnemyHeal(25f);
                    L("A 6 sacma sonra: " + Durum(a));
                    L(a.OlduMu ? "SONUC A: tek atista oldu (tamam)" : "SONUC A: !!! bagisiklik atisi kesti");
                    adim = 3; adimBas = Time.time; break;
                case 3:
                    if (T < 1f) return;
                    b = Dogur(0, 0); L("B dogdu (ciglik testi)"); adim = 4; adimBas = Time.time; break;
                case 4:
                    if (T < 2.5f) return;
                    L("B once: " + Durum(b));
                    b.EnemyHeal(40f);
                    L("B 40 hasar (ayni kare): " + Durum(b));
                    adim = 5; adimBas = Time.time; break;
                case 5:
                    if (b == null) { L("B yok oldu?"); adim = 9; return; }
                    if (!bCiglik && b.zararGormezMi) { bCiglik = true; bCiglikBas = Time.time; L("B ciglik basladi: " + Durum(b)); }
                    if (bCiglik && bKosuBas < 0f && (int)(T * 30) % 15 == 0) L("  ciglikta: " + Durum(b));
                    if (bCiglik && !b.zararGormezMi && bKosuBas < 0f) { bKosuBas = Time.time; L($"B ciglik bitti ({Time.time - bCiglikBas:F2} sn): " + Durum(b)); }
                    if (bKosuBas > 0f && Time.time - bKosuBas > 1.5f)
                    {
                        L("B kosuda +1.5 sn: " + Durum(b));
                        var ag = b.GetComponent<NavMeshAgent>(); var an = b.GetComponent<Animator>();
                        L((ag.velocity.magnitude > 2.5f && an.speed < 1.6f && an.GetCurrentAnimatorStateInfo(0).IsName("Run")) ? "SONUC B: kosuyor, animasyon hizi makul (tamam)" : "SONUC B: !!! beklenmeyen durum");
                        adim = 9;
                    }
                    if (T > 12f) { L("B zaman asimi: " + Durum(b)); adim = 9; }
                    break;
                default:
                    L("BITTI");
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception e) { L("TEST HATASI " + e); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
    }
}
