using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): durbun zoom olcumu + silah alanlari. -hoOut <klasor> -hoSahne <yol>
public static class HisOlcum
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Sniper sniper;
    static Camera kam;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, Path.GetFileNameWithoutExtension(sahne) + "_olcum.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-hoOut") ?? "X:/his";
        sahne = Arg("-hoSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static string Kamera(string ad)
    {
        var p = kam.projectionMatrix;
        float dikey = 2f * Mathf.Atan(1f / p[1, 1]) * Mathf.Rad2Deg;
        float yatay = 2f * Mathf.Atan(1f / p[0, 0]) * Mathf.Rad2Deg;
        return $"{ad}: fov {kam.fieldOfView:F2} fiziksel {kam.usePhysicalProperties} sensor {kam.sensorSize} gate {kam.gateFit} odak {kam.focalLength:F2} | projeksiyondan dikey {dikey:F2} yatay {yatay:F2} (P11 {p[1, 1]:F4} P00 {p[0, 0]:F4}) ekran {kam.pixelWidth}x{kam.pixelHeight}";
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 5)
            {
                var gm = GameManager.Instance;
                kam = gm.benimCam != null ? gm.benimCam : Camera.main;
                L($"SAHNE {sahne}; kam {kam.name}, Camera.main {Camera.main?.name}, brain {(kam.GetComponents<Behaviour>().Any(b => b.GetType().Name == "CinemachineBrain"))}");
                var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                L($"FPC RotationSpeed {fpc.RotationSpeed}, mouseSensitivity {SettingsManager.mouseSensitivity}");
                foreach (var w in gm.Weapons)
                {
                    var s = w.GetComponent<SilahTemel>();
                    var alanlar = s.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                        .Where(f => f.FieldType == typeof(float) || f.FieldType == typeof(int) || f.FieldType == typeof(bool) || f.FieldType == typeof(Vector2))
                        .Select(f => f.Name + "=" + f.GetValue(s));
                    L($"SILAH {w.name} ({s.GetType().Name}): " + string.Join(", ", alanlar));
                    var t = s.GetType().GetField("tepme")?.GetValue(s) as GeriTepme;
                    if (t != null) L($"   tepme: dikey {t.dikey} yatay {t.yatay} toparlanma {t.toparlanma} darbe {t.darbe} geri {t.geri} aci {t.aci} vurus {t.vurusSuresi} oturma {t.oturmaSuresi} merkez {t.merkez}");
                    var an = s.Animatorum;
                    if (an != null && an.runtimeAnimatorController != null)
                        L($"   animator {an.runtimeAnimatorController.name}: " + string.Join(", ", an.runtimeAnimatorController.animationClips.Select(c => c.name + " " + c.length.ToString("F2"))));
                    if (s.AtesParticle != null) L($"   AtesParticle {s.AtesParticle.name} kamera uzayi {kam.transform.InverseTransformPoint(s.AtesParticle.transform.position):F3}");
                    L($"   kok {w.transform.name} kamera uzayi {kam.transform.InverseTransformPoint(w.transform.position):F3}, katman {LayerMask.LayerToName(w.layer)}, ebeveyn {w.transform.parent?.name}, yerel {w.transform.localPosition:F3} olcek {w.transform.lossyScale:F3}");
                    var kemikler = w.GetComponentsInChildren<Transform>(true);
                    foreach (var ad in new[] { "hand_r", "hand_l", "lowerarm_r", "upperarm_r", "clavicle_r", "lowerarm_l", "thumb_01_r", "index_01_l" })
                    {
                        var k = kemikler.FirstOrDefault(x => x.name == ad);
                        if (k != null) L($"      {ad} kamera uzayi {kam.transform.InverseTransformPoint(k.position):F3}");
                    }
                    var rs = w.GetComponentsInChildren<MeshRenderer>(true);
                    if (rs.Length > 0)
                    {
                        Bounds b = rs[0].bounds;
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        L($"      silah govdesi (MeshRenderer) kamera uzayi merkez {kam.transform.InverseTransformPoint(b.center):F3} boyut {b.size:F3}");
                    }
                }
                // magnum parçaları: horoz ve tambur pivotları
                var mg = gm.Weapons.Select(w => w.GetComponent<Magnum>()).FirstOrDefault(x => x != null);
                if (mg != null)
                    foreach (var t in mg.GetComponentsInChildren<Transform>(true).Where(x => new[] { "hammer", "chamber", "group5", "popper", "trigger", "barel", "mainbody", "handle", "aim_back", "aim_front" }.Contains(x.name)))
                    {
                        var mf = t.GetComponent<MeshFilter>();
                        string sinir = "";
                        if (mf != null && mf.sharedMesh != null)
                        {
                            var b = mf.sharedMesh.bounds;
                            sinir = $" mesh merkez(yerel) {b.center:F4} boyut(yerel) {b.size:F4} | merkez kamera {kam.transform.InverseTransformPoint(t.TransformPoint(b.center)):F4} min kamera {kam.transform.InverseTransformPoint(t.TransformPoint(b.min)):F4} max kamera {kam.transform.InverseTransformPoint(t.TransformPoint(b.max)):F4}";
                        }
                        L($"   MAGNUM {t.name}: ebeveyn {t.parent.name}, pivot kamera {kam.transform.InverseTransformPoint(t.position):F4}, yerel ileri->kamera {kam.transform.InverseTransformDirection(t.forward):F3} yukari->kamera {kam.transform.InverseTransformDirection(t.up):F3} sag->kamera {kam.transform.InverseTransformDirection(t.right):F3}, olcek {t.lossyScale.x:F4}{sinir}");
                    }
                sniper = gm.Weapons.Select(w => w.GetComponent<Sniper>()).FirstOrDefault(x => x != null);
                L(Kamera("normal (kare 5)"));
                return;
            }
            if (kare == 8)
            {
                L(Kamera("normal (kare 8)"));
                typeof(Sniper).GetMethod("Nisan", Ozel).Invoke(sniper, new object[] { true });
                L(Kamera("Nisan(true) hemen sonra"));
                L($"Scope {sniper.Scope?.name} aktif {sniper.Scope?.activeSelf}; cullingMask {kam.cullingMask}");
                return;
            }
            if (kare == 12) { L(Kamera("durbun (4 kare sonra, Cinemachine dahil)")); return; }
            if (kare == 14)
            {
                typeof(Sniper).GetMethod("Nisan", Ozel).Invoke(sniper, new object[] { false });
                return;
            }
            if (kare == 18)
            {
                L(Kamera("durbun kapali (4 kare sonra)"));
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }
}
