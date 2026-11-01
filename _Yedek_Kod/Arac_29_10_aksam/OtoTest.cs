using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gelistirme araci (SADECE KOPYADA, gercek projeye konmaz): build edilmis oyunu "-otoTest <klasor>" ile acinca
// menu -> Karantina (25 sn) -> ANA MENU -> Sehir (25 sn) -> cikis akisini kendisi yurutur, ekran goruntusu alir,
// hata loglarini yazar. Arguman yoksa hicbir sey yapmaz.
public class OtoTest : MonoBehaviour
{
    static string klasor;
    static int hata;
    static System.Text.StringBuilder log = new System.Text.StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-otoTest");
        if (i < 0 || i + 1 >= a.Length) return;
        klasor = a[i + 1];
        Directory.CreateDirectory(klasor);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; log.AppendLine($"!! {t}: {m.Split('\n')[0]}"); }
        };
        var go = new GameObject("OtoTest");
        DontDestroyOnLoad(go);
        go.AddComponent<OtoTest>();
    }

    void L(string s) { log.AppendLine($"[{Time.realtimeSinceStartup:F1}] {s}"); File.WriteAllText(Path.Combine(klasor, "oto_test.txt"), log + $"\nHATA: {hata}\n"); }

    IEnumerator Cek(string ad)
    {
        // Basliksiz (-batchmode) calisirken ekran yok: ana kamerayi bir RenderTexture'a cizip PNG yazar (UI haric).
        yield return new WaitForEndOfFrame();
        Camera cam = Camera.main;
        if (cam == null) { L("goruntu " + ad + ": kamera yok"); yield break; }
        var rt = new RenderTexture(1280, 720, 24);
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = eski;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tex.EncodeToPNG());
        rt.Release();
        L("goruntu " + ad + " (kalite " + QualitySettings.names[QualitySettings.GetQualityLevel()] + ", " + SystemInfo.graphicsDeviceType + ")");
    }

    IEnumerator Start()
    {
        L("baslangic sahne=" + SceneManager.GetActiveScene().name);
        yield return new WaitForSecondsRealtime(4f);
        yield return Cek("1_menu");
        foreach (string harita in new[] { "KarantinaSokagi", "SampleScene" })
        {
            var menu = FindObjectOfType<AnaMenu>();
            if (menu == null) { L("menu yok!"); break; }
            menu.HaritaSec(harita);
            while (SceneManager.GetActiveScene().name != harita || GameManager.Instance == null) yield return null;
            L(harita + " yuklendi; imlec=" + Cursor.lockState + " fener=" + (FindObjectOfType<ElFeneri>() != null) + " ses klibi=" + (GameManager.Instance.ChangeWeaponSound.clip != null));
            yield return new WaitForSecondsRealtime(6f);
            yield return Cek("2_" + harita + "_basla");
            yield return new WaitForSecondsRealtime(20f);
            int zombi = FindObjectsOfType<Dusman>().Length;
            L(harita + " 26 sn: zombi " + zombi + ", fps ~" + (1f / Time.smoothDeltaTime).ToString("F0"));
            yield return Cek("3_" + harita + "_oyun");
            GameManager.Instance.AnaMenuyeDon();
            while (SceneManager.GetActiveScene().name != "AnaMenu") yield return null;
            yield return new WaitForSecondsRealtime(2f);
        }
        L("BITTI");
        Application.Quit();
    }
}
