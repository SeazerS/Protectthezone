using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Play modunda gercek FirstPersonController ile
//  1) kuzeybati koseye (-48, 66) isinlanip bati yone (-X) 6 sn sprint kosar -> en dusuk y ve son konum
//  2) harita disinda havaya (-62, 6, 66) isinlanir -> DusmeKorumasi geri koyuyor mu
//  3) kosenin goruntusunu alir.
// -dtOut <klasor> -dtSahne <yol>
public static class DusmeTest
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static StarterAssets.FirstPersonController fpc;
    static StarterAssets.StarterAssetsInputs girdi;
    static CharacterController cc;
    static float enDusuk = 999f;
    static Material yeniMal;
    static Vector3 testBasi;
    static RenderTexture rt; static Texture2D tex;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-dtOut"); sahne = Arg("-dtSahne");
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur != LogType.Log) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[k{kare}] {s}");

    static void Isinla(Vector3 p, float yaw)
    {
        cc.enabled = false;
        fpc.transform.position = p;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cc.enabled = true;
    }

    static void Cek(Vector3 konum, Vector3 hedef, string ad)
    {
        var go = new GameObject("TestKamera");
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 60f; c.nearClipPlane = 0.1f; c.farClipPlane = 400f;
        go.transform.position = konum; go.transform.LookAt(hedef);
        c.targetTexture = rt; c.Render(); c.targetTexture = null;
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.Destroy(go);
    }

    static void Bitir(int kod) { File.WriteAllText(Path.Combine(cikti, "dusme_test.txt"), sb.ToString()); EditorApplication.Exit(kod); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 60; rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); return; }
            if (kare == 40)
            {
                var gm = Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                girdi = fpc.GetComponent<StarterAssets.StarterAssetsInputs>();
                cc = fpc.GetComponent<CharacterController>();
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                L("DusmeKorumasi bileseni: " + (fpc.GetComponent<DusmeKorumasi>() != null ? "VAR" : "YOK") + "  oyuncu " + fpc.transform.position.ToString("F2"));
                // 1) kuzeybati kose: bati yone sprint
                Isinla(new Vector3(-48f, 0.6f, 66f), 270f);
                testBasi = fpc.transform.position;
                return;
            }
            if (kare > 40 && kare <= 40 + 360)
            {
                girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
                enDusuk = Mathf.Min(enDusuk, fpc.transform.position.y);
                return;
            }
            if (kare == 40 + 361)
            {
                girdi.move = Vector2.zero; girdi.sprint = false;
                L($"TEST 1 (kuzeybati kose, 6 sn bati yone sprint): baslangic {testBasi.ToString("F2")} -> son konum {fpc.transform.position.ToString("F2")}, en dusuk y {enDusuk:F2}  => {(enDusuk > -1f && fpc.transform.position.x > -54.5f ? "GECTI (dusmedi, duvarda durdu)" : "KALDI (dustu / disari cikti)")}");
                return;
            }
            // goruntu: oyuncunun gercek kamerasi (post-processing acik); isinlandiktan sonra kamera birkac kare gec takip eder
            int g0 = 40 + 361 + 1;
            var gorunumler = new[] { (new Vector3(-40f, 0.6f, 62f), 270f, "kose_oyuncu_a"), (new Vector3(-8f, 0.6f, -50f), 180f, "plaza_guney"), (new Vector3(-8f, 0.6f, -50f), 180f, "plaza_guney_ESKI_beyaz"), (new Vector3(8f, 0.6f, -60f), 0f, "baslangic_kuzey") };
            for (int gi = 0; gi < gorunumler.Length; gi++)
            {
                if (kare == g0 + gi * 16)
                {
                    Isinla(gorunumler[gi].Item1, gorunumler[gi].Item2);
                    if (gorunumler[gi].Item3.Contains("ESKI"))
                    {
                        var pl = GameObject.Find("Yollar/Plane").GetComponent<MeshRenderer>();
                        yeniMal = pl.sharedMaterial;
                        pl.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Zemin.mat");
                    }
                    return;
                }
                if (kare == g0 + gi * 16 + 10)
                {
                    var pk = Object.FindObjectOfType<GameManager>().benimCam;
                    pk.targetTexture = rt; pk.Render(); pk.targetTexture = null;
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(cikti, gorunumler[gi].Item3 + ".png"), tex.EncodeToPNG());
                    L($"goruntu {gorunumler[gi].Item3}: oyuncu {fpc.transform.position.ToString("F1")}, kamera {pk.transform.position.ToString("F1")}");
                    if (gorunumler[gi].Item3.Contains("ESKI")) GameObject.Find("Yollar/Plane").GetComponent<MeshRenderer>().sharedMaterial = yeniMal;
                    return;
                }
            }
            // 2) harita disinda havada: geri koyuyor mu
            if (kare == g0 + 70) { Isinla(new Vector3(-62f, 6f, 66f), 270f); return; }
            if (kare == g0 + 70 + 150)
            {
                Vector3 p = fpc.transform.position;
                bool iceride = p.y > -1f && p.x > -53.5f;
                L($"TEST 2 (haritanin disinda havada: (-62, 6, 66)): 2.5 sn sonra konum {p.ToString("F2")} => {(iceride ? "GECTI (geri konuldu)" : "KALDI (hala disarida / dusuyor)")}");
                Bitir(0);
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); Bitir(3); }
    }
}
