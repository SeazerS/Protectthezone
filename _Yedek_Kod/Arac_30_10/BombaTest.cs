using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Gelistirme araci (sadece kopyada). Play modunda bomba atisini dener:
//  1) nisan durumu (kurulu kol + yorunge + halkalar) goruntusu, tahmini dusus noktasi
//  2) birakinca gercek bombanin yolu (tahminle karsilastirma), animasyon kareleri, patlama, oldurme
//  3) kisa basis: elden cikis suresi, bitis, silahlarin geri gelmesi, bomba sayaci
// -btOut <klasor> [-btSahne <yol>]
public static class BombaTest
{
    static string cikti, sahne;
    static int kare, nisanKaresi = 600, ikinciKare = -1;
    static StringBuilder sb = new StringBuilder();
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Vector3 tahmin;
    static bool tahminVar;
    static readonly List<Vector3> yol = new List<Vector3>();
    static Granate izlenen;
    static int dogumKaresi = -1, patlamaKaresi = -1;
    static Vector3 sonKonum;
    static Dusman tasinan;
    static int bombaOnce;
    static int baslatKaresi;

    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-btOut");
        sahne = Arg("-btSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception || tur == LogType.Warning) sb.AppendLine($"[{tur}] {m}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static object Al(object o, string ad) => o.GetType().GetField(ad, Ozel).GetValue(o);
    static void Ver(object o, string ad, object d) => o.GetType().GetField(ad, Ozel).SetValue(o, d);
    static void Cagir(object o, string ad) => o.GetType().GetMethod(ad, Ozel).Invoke(o, null);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 60;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                return;
            }
            var ba = BombaAtici.Instance;
            if (kare == 60)
            {
                L($"BombaAtici {(ba != null)} enabled {(ba != null && ba.enabled)} Mesgul {BombaAtici.Mesgul}");
                cam = GameManager.Instance.benimCam;
                var kok = cam.transform.Find("SilahKoku");
                L($"SilahKoku {(kok != null)} cocuk {(kok != null ? string.Join(",", kok.Cast<Transform>().Select(t => t.name)) : "-")}");
                var kollar = Object.FindObjectsOfType<BombaKollari>(true).FirstOrDefault();
                L($"kollar {(kollar != null)} aktif {(kollar != null && kollar.gameObject.activeSelf)} ebeveyn {(kollar != null ? kollar.transform.parent.name : "-")}");
                L($"birakma konumu (kamera) {((Vector3)Al(ba, "birakmaKonumu")).ToString("F3")} olcek {(float)Al(ba, "bombaOlcegi"):F3} yaricap {(float)Al(ba, "bombaYaricapi"):F3}");
                foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var kut = SesKutuphanesi.Al();
                L($"sesler pim {kut.bombaPim != null} firlatma {kut.bombaFirlatma != null} sekme {kut.bombaSekme?.Length}");
                Cek("00_once");
            }

            // 1) nisan: Baslat + kurulu duruma atla, LateUpdate'i elle calistir, ciz
            if (kare == nisanKaresi)
            {
                bombaOnce = Kaynaklar.Al(Kaynaklar.Bomba);
                Cagir(ba, "Baslat");
                var kollar = (BombaKollari)Al(ba, "kollar");
                Ver(ba, "kolZamani", kollar.kurmaAni);
                Ver(ba, "silahInis", 1f);
                Ver(ba, "kuruluSure", 1f);
                var durumTur = ba.GetType().GetNestedType("Durum", BindingFlags.NonPublic);
                Ver(ba, "durum", System.Enum.Parse(durumTur, "Kurulu"));
                Cagir(ba, "LateUpdate");
                var cizgi = ba.GetComponentsInChildren<LineRenderer>(true).First(l => l.name == "BombaYorungesi");
                var hedef = ba.GetComponentsInChildren<LineRenderer>(true).First(l => l.name == "BombaHedefi");
                tahminVar = hedef.enabled;
                if (cizgi.positionCount > 0) tahmin = cizgi.GetPosition(cizgi.positionCount - 1);
                L($"NISAN cizgi {cizgi.enabled} nokta {cizgi.positionCount} hedef halkasi {hedef.enabled} tahmini dusus {tahmin.ToString("F2")} uzaklik {Vector3.Distance(tahmin, cam.transform.position):F1} m Mesgul {BombaAtici.Mesgul}");
                Cek("01_nisan");
                baslatKaresi = kare;
            }

            // 2) birakildi (T basili degil) -> atis; animasyon kareleri
            if (kare > nisanKaresi && kare <= nisanKaresi + 54 && (kare - nisanKaresi) % 3 == 0) Cek($"02_atis_{kare - nisanKaresi:000}");

            var bomba = Object.FindObjectsOfType<Granate>().FirstOrDefault();
            if (bomba != null && izlenen == null && ikinciKare < 0)
            {
                izlenen = bomba;
                dogumKaresi = kare;
                var rb = bomba.GetComponent<Rigidbody>();
                L($"BOMBA DOGDU {(kare - baslatKaresi) / 60f:F2} sn sonra, konum (kamera) {cam.transform.InverseTransformPoint(bomba.transform.position).ToString("F3")} hiz {rb.velocity.magnitude:F1} m/s yon {rb.velocity.normalized.ToString("F2")} olcek {bomba.transform.localScale.x:F2} cd {rb.collisionDetectionMode} sayac {Kaynaklar.Al(Kaynaklar.Bomba)} (once {bombaOnce})");
            }
            if (izlenen != null && patlamaKaresi < 0)
            {
                var r = izlenen.GetComponent<Renderer>();
                if (r != null && r.enabled)
                {
                    sonKonum = izlenen.transform.position;
                    yol.Add(sonKonum);
                }
                else
                {
                    patlamaKaresi = kare;
                    float enYakin = yol.Count > 0 ? yol.Min(p => Vector3.Distance(p, tahmin)) : -1f;
                    L($"PATLADI {(kare - dogumKaresi) / 60f:F2} sn sonra, konum {sonKonum.ToString("F2")}, tahmini dusus noktasina yolun en yakin uzakligi {enYakin:F2} m, patlama noktasinin tahmine uzakligi {Vector3.Distance(sonKonum, tahmin):F2} m (tahmin var {tahminVar})");
                    if (tasinan != null) L($"bombanin yanina tasinan zombi oldu mu: {tasinan.OlduMu}");
                    Cek("03_patlama");
                }
                // patlamadan 0.4 sn once en yakin canli zombiyi bombanin 2 m yanina tasi
                if (tasinan == null && kare - dogumKaresi == Mathf.RoundToInt((izlenen.fitilSuresi - 0.4f) * 60f))
                {
                    tasinan = Object.FindObjectsOfType<Dusman>().Where(d => !d.OlduMu).OrderBy(d => Vector3.Distance(d.transform.position, sonKonum)).FirstOrDefault();
                    if (tasinan != null && tasinan.TryGetComponent(out NavMeshAgent ag) && NavMesh.SamplePosition(sonKonum + new Vector3(1.5f, 0f, 1.5f), out NavMeshHit h, 4f, NavMesh.AllAreas))
                    {
                        ag.Warp(h.position);
                        L($"zombi {tasinan.name} bombanin {Vector3.Distance(h.position, sonKonum):F1} m yanina tasindi");
                    }
                    else L("tasinacak zombi yok / navmesh yok");
                }
            }
            if (dogumKaresi > 0 && kare == dogumKaresi + 50)
            {
                L($"atis sonrasi: Mesgul {BombaAtici.Mesgul} SilahKoku donus {cam.transform.Find("SilahKoku").localEulerAngles.ToString("F1")}");
            }

            // 3) kisa basis
            if (patlamaKaresi > 0 && ikinciKare < 0 && kare == patlamaKaresi + 60)
            {
                ikinciKare = kare;
                izlenen = null;
                Cagir(ba, "Baslat");
                L($"KISA BASIS basladi, Mesgul {BombaAtici.Mesgul}");
            }
            if (ikinciKare > 0)
            {
                var b2 = Object.FindObjectsOfType<Granate>().FirstOrDefault(g => g.GetComponent<Renderer>().enabled);
                if (b2 != null && izlenen == null)
                {
                    izlenen = b2;
                    L($"kisa basis: bomba {(kare - ikinciKare) / 60f:F2} sn sonra elden cikti");
                }
                if (izlenen != null && !BombaAtici.Mesgul && kare > ikinciKare + 5)
                {
                    var kok = cam.transform.Find("SilahKoku");
                    L($"kisa basis: bitti {(kare - ikinciKare) / 60f:F2} sn sonra; SilahKoku {kok.localPosition.ToString("F3")} {kok.localEulerAngles.ToString("F1")}; kollar aktif {Object.FindObjectsOfType<BombaKollari>(true).First().gameObject.activeSelf}; sayac {Kaynaklar.Al(Kaynaklar.Bomba)} yazi {GameManager.Instance.GranadeCounter.text}");
                    Cek("04_sonra");
                    Bitir(0);
                }
            }
            if (kare > 1500) { L("ZAMAN ASIMI"); Bitir(1); }
        }
        catch (System.Exception e)
        {
            L("HATA " + e);
            Bitir(1);
        }
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

    // Ana menu sahnesindeki bir paneli (varsayilan NasilPanel) 1920x1080 cizer. -btOut <klasor> [-btPanel ad]
    public static void MenuPaneli()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-btOut");
        string panel = Arg("-btPanel") ?? "NasilPanel";
        Directory.CreateDirectory(cikti);
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        var canvas = Object.FindObjectsOfType<Canvas>(true).First(c => c.isRootCanvas);
        var kam = Object.FindObjectsOfType<Camera>(true).First();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = kam;
        canvas.planeDistance = 0.3f;
        kam.nearClipPlane = 0.05f;
        kam.cullingMask |= 1 << 5 | 1 << canvas.gameObject.layer;
        foreach (Transform t in canvas.transform)
            if (t.name.EndsWith("Panel")) t.gameObject.SetActive(t.name == panel);
        Canvas.ForceUpdateCanvases();
        foreach (var tm in canvas.GetComponentsInChildren<TMP_Text>(true)) if (tm.isActiveAndEnabled) tm.ForceMeshUpdate();
        Canvas.ForceUpdateCanvases();
        cam = kam;
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Cek(panel);
        var muzik = Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(s => s.name == "Muzik");
        File.WriteAllText(Path.Combine(cikti, panel + ".txt"), $"muzik klibi {(muzik != null && muzik.clip != null ? muzik.clip.name + " " + muzik.clip.length.ToString("F1") + " sn loadType " + muzik.clip.loadType : "-")}\n");
        EditorApplication.Exit(0);
    }
}
