using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): savunma noktalarinin belirginligi - Play modunda oyuncu kamerasindan HUD'li
// goruntuler (ilk duyuru + ekran isaretleri, arkaya bakinca kenar oklari, uzaktan ad + uzaklik, kritik hasar) ve
// jeneratorun yakin plani (doner lamba, tehlike seridi), gunduz ve gece.
public static class KarantinaSavunmaTest
{
    static string cikti;
    static int kare;
    static Camera oyuncu, yakin;
    static Vector3 basKonum;
    static Quaternion basDonus;
    static readonly StringBuilder log = new StringBuilder();

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-kvOut") ?? "SavunmaTest";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaKurulum.Arg("-kvSahne") ?? KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Saat(float s)
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null) typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static void Cek(Camera c, string ad) => KarantinaOnizleme.Cek(c, 1600, 900, Path.Combine(cikti, ad + ".png"));

    static void Kamera(Vector3 p, Vector3 hedef)
    {
        oyuncu.transform.position = p;
        oyuncu.transform.rotation = Quaternion.LookRotation(hedef - p);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; Saat(12.5f); return; }
            if (kare == 50)
            {
                oyuncu = Camera.main;
                var beyin = oyuncu.GetComponent("CinemachineBrain") as Behaviour;
                if (beyin != null) beyin.enabled = false;
                basKonum = oyuncu.transform.position;
                basDonus = oyuncu.transform.rotation;
                foreach (var c in Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas))
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = oyuncu;
                    c.planeDistance = Mathf.Max(oyuncu.nearClipPlane + 0.05f, 0.35f);
                }
                yakin = new GameObject("YakinKamera").AddComponent<Camera>();
                yakin.enabled = false;
                yakin.fieldOfView = 55f;
                var ek = yakin.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? yakin.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                ek.renderPostProcessing = true;
                log.AppendLine("savunma noktasi: " + SavunmaNoktasi.Hepsi.Count + " (" + string.Join(", ", SavunmaNoktasi.Hepsi.Select(s => s.ad + " " + s.GovdeSiniri.center.ToString("F1"))) + ")");
                log.AppendLine("uyari lambasi: " + Object.FindObjectsOfType<Transform>().Count(t => t.name.StartsWith("UyariLambasi_")) +
                               ", tehlike seridi: " + Object.FindObjectsOfType<Transform>().Count(t => t.name.StartsWith("TehlikeSeridi_")));
                var etiket = GameManager.Instance.HealtBar.transform.parent.Find("Etiket").GetComponent<TMPro.TMP_Text>();
                log.AppendLine("cubuk etiketi: " + etiket.text + " / ikon: " + GameManager.Instance.HealtBar.transform.parent.Find("Image").GetComponent<UnityEngine.UI.Image>().sprite?.name);
            }
            if (kare == 66) Cek(oyuncu, "1_baslangic_gunduz");
            if (kare == 70) oyuncu.transform.rotation = basDonus * Quaternion.Euler(0f, 160f, 0f);
            if (kare == 74) Cek(oyuncu, "2_arkaya_bakis");
            if (kare == 78) Kamera(new Vector3(1.5f, 1.75f, -14f), new Vector3(0f, 1f, -48f));
            if (kare == 82) Cek(oyuncu, "3_uzaktan");
            if (kare == 86)
            {
                GameManager.Instance.AttackHealtBar(0.78f);
                var s = SavunmaNoktasi.Hepsi[0];
                s.Vuruldu(s.YuzeyNoktasi(s.GovdeSiniri.center + Vector3.forward * 3f), null);
                oyuncu.transform.SetPositionAndRotation(basKonum, basDonus);
            }
            if (kare == 90) Cek(oyuncu, "4_hasar_kritik");
            if (kare == 94)
            {
                var b = SavunmaNoktasi.Hepsi.OrderBy(s => s.GovdeSiniri.center.x).First().GovdeSiniri;
                yakin.transform.position = b.center + new Vector3(-3.2f, 1.6f, -3.6f);
                yakin.transform.LookAt(b.center + Vector3.up * 0.1f);
                Cek(yakin, "5_jenerator_yakin_gunduz");
                var g = GameManager.Instance;
                g.HealtBar.fillAmount = 1f;
                g.AttackHeal = 1f;
                Saat(0.5f);
            }
            if (kare == 130)
            {
                oyuncu.transform.SetPositionAndRotation(basKonum, basDonus);
            }
            if (kare == 134)
            {
                Cek(oyuncu, "6_baslangic_gece");
                Cek(yakin, "7_jenerator_yakin_gece");
            }
            if (kare == 136)
            {
                File.WriteAllText(Path.Combine(cikti, "savunma_log.txt"), log.ToString(), Encoding.UTF8);
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            log.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(cikti, "savunma_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(3);
        }
    }
}
