using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): son mermi kamerasi - son dalgada tek zombi birakir, secilen silahla vurur, evreleri olcer, kareleri ceker, paneli bekler.
// -smOut klasor  -smMod tam|video  -smSilah Ak47|Magnum|Sniper|Pompali  -smHedef kafa|govde  -smSahne KarantinaSokagi|SampleScene  (runner -sonMermiGoster verir)
public static class SonMermiTest
{
    static string cikti, mod, silahAdi, hedefBolge, sahne;
    static int kare, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Dusman zombi;
    static SilahTemel silah;
    static RenderTexture rt;
    static Texture2D tex;
    static int anaMaske0 = -1, atisKaresi = -1, bitisKaresi = -1, sonrakiOrnek;
    static float hudAlfa0 = -1f, carpmaSaati = -1f, zaferSaati = -1f;
    static bool ucusKontrol, olumKontrol, zaferKontrol, bitisKontrol, filtreVardi;
    static Vector3 oncekiMermi;
    static string oncekiEvre = "";
    static readonly List<string> sesOlaylari = new List<string>();
    static readonly float[] Ornekler = { 0.05f, 0.3f, 0.55f, 0.75f, 1.0f, 1.3f, 1.6f, 1.75f, 1.95f, 2.15f, 2.35f, 2.5f };
    static readonly float[] OlumOrnek = { 0.03f, 0.15f, 0.4f, 0.8f, 1.2f, 1.6f, 2.0f, 2.4f, 2.8f, 3.2f, 3.6f, 4.0f, 4.4f };
    static bool gizliKontrol, isabetYazildi, ucusSesi, stingSesi;
    // ses olayi: video kipinde videodaki saniye (cekilecek karenin sirasi / 30), yoksa mermi kamerasi saati
    static void Olay(string ad, string ek = "")
    {
        float z = mod == "video" ? vKare / 30f : Mathf.Max(0f, SonVurusKamerasi.Saat);
        sesOlaylari.Add(ad + " " + z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + (ek != "" ? " " + ek : ""));
    }
    static int olumSirasi;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static string Arg(string ad, string varsayilan) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : varsayilan; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-smOut", "E:/ptz_out/sonmermi");
        mod = Arg("-smMod", "tam");
        silahAdi = Arg("-smSilah", "Ak47");
        hedefBolge = Arg("-smHedef", "kafa");
        sahne = Arg("-smSahne", "KarantinaSokagi");
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg").Concat(Directory.GetFiles(cikti, "*.png"))) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/" + sahne + ".unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && (m.Contains("Son mermi") || m.Contains("Zafer"))) L("[uyari] " + m.Split('\n')[0]);
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
        File.WriteAllLines(Path.Combine(cikti, "ses_olaylari.txt"), sesOlaylari);
        EditorApplication.update -= Tick;
        Time.timeScale = 1f;
        EditorApplication.Exit(kod);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 2) SonVurusKamerasi.TestAdimi = 1f / 30f;
            if (kare > 2400) { Kontrol(false, "zaman asimi"); Bitir(2); return; }
            if (kare < 90) return;
            if (kare == 90) { Kur(); return; }
            if (kare == 96 && zombi != null) { zombi.heal = 1f; L($"zombi cani 1 (oldurucu), konum {zombi.transform.position}"); }
            // nisan her kare tazelenir (video: oyuncu bakisi zombiyi izler)
            if (kare >= 92 && kare <= 103) Nisan();
            if (kare >= 101 && kare <= 103) PozYaz("ates oncesi k" + kare);
            if (mod == "video" && kare >= 92 && kare <= 103) { var ak = gm.benimCam != null ? gm.benimCam : Camera.main; Ciz(ak, $"f_{vKare:0000}", false, true); }
            if (kare == 104) { PozYaz("ates ani"); Ates(); return; }
            if (atisKaresi < 0) return;
            Izle();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        Kontrol(gm != null, "GameManager var");
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        var stages = (StageData[])typeof(GameManager).GetField("Stages", O).GetValue(gm);
        typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, stages.Length - 1);
        typeof(GameManager).GetField("remainingEnemy", O).SetValue(gm, 1);
        L($"son dalgaya gecildi: {stages.Length}. dalga, kalan 1");
        // silah
        // oyunun kendi aninda degistirmesiyle (SetActive ile acinca keles disindaki silahlarin modeli gorunmuyordu)
        string ara = silahAdi == "Pompali" ? "Pompalı" : silahAdi;
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            if (s == null || s.GetType().Name != ara) continue;
            silah = s;
            gm.SilahiAnindaDegistir(i);
        }
        Kontrol(silah != null && silah.silahAktif, "silah secildi: " + (silah != null ? silah.GetType().Name : "yok"));
        // zombi: oyuncunun 19 m onunde, sokagin ortasi
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        Vector3 ileri = Vector3.ProjectOnPlane(fpc.transform.forward, Vector3.up).normalized;
        Vector3 yer = fpc.transform.position + ileri * 19f + Vector3.Cross(Vector3.up, ileri) * 0.4f;
        if (NavMesh.SamplePosition(yer, out NavMeshHit nh, 4f, NavMesh.AllAreas)) yer = nh.position;
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + Arg("-smZombi", "copzombie_l_actisdato") + ".prefab");
        // -smYuz geri: zombi oyuncuya sirtini donmus (arkadan vurus)
        var go = Object.Instantiate(p, yer, Quaternion.LookRotation(Arg("-smYuz", "on") == "geri" ? ileri : -ileri));
        zombi = go.GetComponent<Dusman>();
        // batch'te kamera her kare cizmiyor: gorunmeyen animator kemikleri yazmiyor, poz ates aninda bayat kaliyordu (oyunda zombi her kare ciziliyor)
        foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        L($"zombi kondu {yer}, oyuncu {fpc.transform.position}");
        var kam = gm.benimCam != null ? gm.benimCam : Camera.main;
        anaMaske0 = kam.cullingMask;
        var dinleyici = Object.FindObjectOfType<AudioListener>();
        filtreVardi = dinleyici != null && dinleyici.GetComponent<AudioLowPassFilter>() != null;
        if (gm.EnemyCounter != null)
        {
            var g = gm.EnemyCounter.canvas.rootCanvas.GetComponent<CanvasGroup>();
            hudAlfa0 = g != null ? g.alpha : 1f;
        }
    }

    static Vector3 HedefNokta()
    {
        var an = zombi.GetComponentInChildren<Animator>();
        if (an == null || !an.isHuman) return zombi.transform.position + Vector3.up * 1.4f;
        Vector3 K(HumanBodyBones b) => an.GetBoneTransform(b).position;
        switch (hedefBolge)
        {
            case "kafa": return K(HumanBodyBones.Head) + Vector3.up * 0.04f;
            case "bacak": return Vector3.Lerp(K(HumanBodyBones.LeftUpperLeg), K(HumanBodyBones.LeftLowerLeg), 0.6f);
            case "kol": return Vector3.Lerp(K(HumanBodyBones.RightUpperArm), K(HumanBodyBones.RightLowerArm), 0.6f);
            default: return K(HumanBodyBones.Chest);
        }
    }

    static void Nisan()
    {
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        var kam = gm.benimCam != null ? gm.benimCam : Camera.main;
        Vector3 fark = HedefNokta() - kam.transform.position;
        float yatay = new Vector2(fark.x, fark.z).magnitude;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg, 0f);
        fpc.Egim = -Mathf.Atan2(fark.y, yatay) * Mathf.Rad2Deg;
        if (kare == 92) L($"nisan: mesafe {fark.magnitude:F1} m");
    }

    static void Ates()
    {
        var kam = gm.benimCam != null ? gm.benimCam : Camera.main;
        Vector3 yon = (HedefNokta() - kam.transform.position).normalized;
        // olcu: animator kafa kemigi, gorunen ag, isabet kutusu
        var an = zombi.GetComponentInChildren<Animator>();
        var kafaK = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
        L($"olcu: zombi olcek {zombi.transform.lossyScale} animator {an?.name} kafa kemigi {(kafaK != null ? kafaK.name + " " + kafaK.position : "-")}");
        foreach (var smr in zombi.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var kemikler = smr.bones;
            var bas = kemikler.FirstOrDefault(k => k != null && k.name.ToLowerInvariant().Contains("head"));
            L($"olcu: ag {smr.name} okunur {smr.sharedMesh != null && smr.sharedMesh.isReadable} sinir max y {smr.bounds.max.y:F2} min y {smr.bounds.min.y:F2} kok {smr.rootBone?.name} ag kafa kemigi {(bas != null ? bas.name + " " + bas.position + " ayni=" + (bas == kafaK) : "-")}");
        }
        foreach (var c in zombi.GetComponentsInChildren<Collider>()) if (c.name.Contains("Kafa") || c is CharacterController) L($"olcu: carpistirici {c.name} {c.GetType().Name} sinir {c.bounds.min} - {c.bounds.max}");
        var zo = zombi.GetComponent<ZeminOturtma>();
        if (zo != null) L($"olcu: ZeminOturtma kaldirma {typeof(ZeminOturtma).GetField("kaldirma", O)?.GetValue(zo)}");
        bool bulundu = DusmanYuzeyi.Bul(zombi.gameObject, kam.transform.position, yon, 0f, 40f, out Vector3 yp, out _, out Transform yk);
        L($"olcu: gorunen yuzey {(bulundu ? yp + " kemik " + yk?.name + " kafa=" + (zombi.Tepki != null && yk != null ? zombi.Tepki.KafaMi(yk, yp)?.ToString() : "?") : "BULUNAMADI")}; govde siniri ust {zombi.GovdeSiniri.max.y:F2}");
        Ciz(kam, "a_00_oncesi", false);
        if (Arg("-smNamluOlcu", "0") == "1") NamluOlcu(kam, yon);
        if (silah is Pompalı) silah.AtesEt();
        else typeof(SilahTemel).GetMethod("TekAtis", O).Invoke(silah, new object[] { yon });
        atisKaresi = kare;
        bool suruyor = SonVurusKamerasi.Suruyor;
        Kontrol(suruyor, "son mermi kamerasi basladi");
        Kontrol(zombi != null && !zombi.OlduMu, "isabet ertelendi: zombi henuz olmedi");
        Kontrol(!gm.OyunBitti, "oyun henuz bitmedi (zafer mermi varinca)");
        Kontrol(Time.timeScale == 0f, $"zaman dondu ({Time.timeScale})");
        Kontrol(ZaferSahnesi.Aktif, "oyuncu kilitli (ZaferSahnesi.Aktif)");
        if (!suruyor) { Bitir(1); return; }
        var kaynak = typeof(SilahTemel).GetField("silahSesi", O)?.GetValue(silah) as AudioSource;
        string atesKlibi = kaynak != null && kaynak.clip != null ? AssetDatabase.GetAssetPath(kaynak.clip) : "";
        Olay("ates", atesKlibi);
        Olay("donma");
    }

    // cesedin kemikleri (kafa, gogus, kalca, bacaklar) yatay bir engele ne kadar girmis (zemin sayilmaz)
    static SphereCollider olcuKure;
    static float CesetGirisi(Animator an)
    {
        if (an == null || !an.isHuman || zombi == null) return 0f;
        if (olcuKure == null) { var go = new GameObject("TestOlcuKure") { layer = 2 }; go.transform.position = new Vector3(0, -6000, 0); olcuKure = go.AddComponent<SphereCollider>(); olcuKure.isTrigger = true; }
        int maske = Physics.DefaultRaycastLayers & ~(1 << zombi.gameObject.layer) & ~(1 << 8) & ~(1 << 9) & ~(1 << 2);
        float en = 0f;
        foreach (var kb in new[] { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
        {
            var k = an.GetBoneTransform(kb); if (k == null) continue;
            olcuKure.radius = 0.1f;
            foreach (var c in Physics.OverlapSphere(k.position, 0.1f, maske, QueryTriggerInteraction.Ignore))
            {
                if (c == olcuKure || c.transform.IsChildOf(zombi.transform)) continue;
                if (Physics.ComputePenetration(olcuKure, k.position, Quaternion.identity, c, c.transform.position, c.transform.rotation, out Vector3 d, out float m))
                {
                    Vector3 it = d * m; Vector3 yatay = new Vector3(it.x, 0, it.z);
                    if (yatay.magnitude < 0.6f * it.magnitude) continue;
                    if (yatay.magnitude > en) { en = yatay.magnitude; L($"  giris: {kb} -> {c.name} {yatay.magnitude:F3} m"); }
                }
            }
            // carpistiricisiz dekor: kemik merkezi kucuk bir nesnenin sinir kutusunun icinde mi
            foreach (var mr in Object.FindObjectsOfType<MeshRenderer>())
            {
                if (!mr.enabled || mr.transform.IsChildOf(zombi.transform)) continue;
                Bounds b = mr.bounds;
                if (b.size.x > 4f || b.size.z > 4f || b.size.y > 4f || b.size.y < 0.15f) continue;
                if (mr.name.StartsWith("Sacma") || mr.name == "Govde" || mr.name.StartsWith("Halka") || mr.name.StartsWith("Carpma") || mr.name.StartsWith("Namlu") || mr.name == "Sicaklik") continue;
                if (!b.Contains(k.position)) continue;
                float ic = Mathf.Min(Mathf.Min(b.max.x - k.position.x, k.position.x - b.min.x), Mathf.Min(b.max.z - k.position.z, k.position.z - b.min.z));
                if (ic > en) { en = ic; L($"  giris (dekor kutusu): {kb} -> {mr.name} {ic:F3} m, collider {(mr.GetComponent<Collider>() != null)}"); }
            }
        }
        return en;
    }

    static void PozYaz(string not)
    {
        if (zombi == null) return;
        var an = zombi.GetComponentInChildren<Animator>();
        if (an == null || !an.isHuman) return;
        var st = an.GetCurrentAnimatorStateInfo(0);
        var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        L($"poz {not}: kafa {an.GetBoneTransform(HumanBodyBones.Head).position} kalca yerel {kalca.localPosition} durum {st.shortNameHash} t {st.normalizedTime:F3} hiz {an.speed} gecis {an.IsInTransition(0)} kok {zombi.transform.position} dt {Time.deltaTime}");
    }

    // namlu olcusu: namlu noktasi kamera uzayinda, silah sinirlari, eksen acilari; namlunun yanindan aday cekimler (silah gorunur)
    static void NamluOlcu(Camera kam, Vector3 yon)
    {
        Transform k = kam.transform;
        Vector3 n = silah.NamluNoktasi;
        L($"namlu: kamera uzayinda {k.InverseTransformPoint(n):F3} silah olcek {silah.transform.lossyScale:F3} AtesParticle ileri-kamera ileri aci {(silah.AtesParticle != null ? Vector3.Angle(silah.AtesParticle.transform.forward, k.forward) : -1f):F1}");
        Vector3 h = HedefNokta();
        L($"namlu->hedef ile kamera ileri arasi aci {Vector3.Angle(h - n, k.forward):F2} derece; silah kok ileri-kamera ileri {Vector3.Angle(silah.transform.forward, k.forward):F1}");
        Bounds b = default; bool ilk = true;
        foreach (var r in silah.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            var c = r.bounds.center; var e = r.bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = k.InverseTransformPoint(c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (ilk) { b = new Bounds(p, Vector3.zero); ilk = false; } else b.Encapsulate(p);
            }
            L($"  silah parcasi {r.name} kamera uzayi sinir {k.InverseTransformPoint(r.bounds.min):F2} - {k.InverseTransformPoint(r.bounds.max):F2}");
        }
        L($"silah toplam kamera uzayi sinir {b.min:F3} - {b.max:F3}");
        Vector3 ileri = (h - n).normalized, sag = Vector3.Cross(Vector3.up, ileri).normalized, ust = Vector3.Cross(ileri, sag);
        var go = new GameObject("NamluProbe"); var pk = go.AddComponent<Camera>(); pk.CopyFrom(kam); pk.nearClipPlane = 0.01f; pk.enabled = false;
        int sayac = 0;
        foreach (var (ad, pos, bak, fov) in new[] {
            ("p_sol_arka", n - ileri * 0.35f - sag * 0.12f + ust * 0.06f, n + ileri * 0.6f, 50f),
            ("p_sag_arka", n - ileri * 0.35f + sag * 0.12f + ust * 0.06f, n + ileri * 0.6f, 50f),
            ("p_ust_arka", n - ileri * 0.30f + ust * 0.12f, n + ileri * 0.6f, 50f),
            ("p_sol_yakin", n - ileri * 0.18f - sag * 0.09f + ust * 0.03f, n + ileri * 0.3f, 55f),
            ("p_sol_genis", n - ileri * 0.6f - sag * 0.25f + ust * 0.1f, n + ileri * 1.0f, 45f),
            ("p_on_yan", n + ileri * 0.25f - sag * 0.2f + ust * 0.02f, n - ileri * 0.1f, 50f) })
        {
            pk.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(bak - pos, Vector3.up));
            pk.fieldOfView = fov;
            Ciz(pk, ad, false);
            sayac++;
        }
        Object.DestroyImmediate(go);
    }

    static void Izle()
    {
        float s = SonVurusKamerasi.Saat;
        string evre = SonVurusKamerasi.Evre;
        if (kare - atisKaresi is 0 or 1 or 2 or 3 or 6 or 15 or 40) PozYaz("atistan " + (kare - atisKaresi) + " kare sonra");
        if (SonVurusKamerasi.Suruyor)
        {
            var kam = SonVurusKamerasi.Kamera;
            if (evre != oncekiEvre)
            {
                L($"evre {oncekiEvre} -> {evre} saat {s:F2} timeScale {Time.timeScale:F2}");
                if (evre == "karartma" && zombi != null)
                {
                    var an = zombi.GetComponentInChildren<Animator>();
                    if (an != null) { var st = an.GetCurrentAnimatorStateInfo(0); L($"karartmada zombi animasyonu: Death={st.IsName("Death")} normalizedTime {st.normalizedTime:F2} uzunluk {st.length:F2} klip {(an.GetCurrentAnimatorClipInfo(0).Length > 0 ? an.GetCurrentAnimatorClipInfo(0)[0].clip.length.ToString("F2") : "-")} kontrolcu {an.runtimeAnimatorController.name}"); }
                    L($"ceset itmesi toplam {SonVurusKamerasi.CesetItmesi:F2} m");
                    Kontrol(CesetGirisi(an) < 0.07f, $"ceset bir engelin icine girmedi (en derin {CesetGirisi(an):F3} m)");
                }
                oncekiEvre = evre;
            }
            if (!isabetYazildi)
            {
                isabetYazildi = true;
                var etkin = typeof(SonVurusKamerasi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                var liste = (System.Collections.IList)typeof(SonVurusKamerasi).GetField("isabetler", O).GetValue(etkin);
                foreach (SonVurusKamerasi.Isabet i in liste)
                    L($"isabet: carpistirici {i.hit.collider.name} (katman {i.hit.collider.gameObject.layer}) mesafe {i.hit.distance:F2} nokta {i.nokta} hit {i.hit.point} kafa {i.kafa}");
                L($"secim: bolge {typeof(SonVurusKamerasi).GetField("bolge", O).GetValue(etkin)} arkadan {typeof(SonVurusKamerasi).GetField("arkadan", O).GetValue(etkin)} one dusuyor {typeof(SonVurusKamerasi).GetField("oneDusuyor", O).GetValue(etkin)} zombi dokunulmaz {zombi.zararGormezMi}");
                L($"yol: mesafe {(float)typeof(SonVurusKamerasi).GetField("mesafe", O).GetValue(etkin):F2} tHizli {(float)typeof(SonVurusKamerasi).GetField("tHizli", O).GetValue(etkin):F2} tSon {(float)typeof(SonVurusKamerasi).GetField("tSon", O).GetValue(etkin):F2} tanik {typeof(SonVurusKamerasi).GetField("tanikPos", O).GetValue(etkin)} yan {typeof(SonVurusKamerasi).GetField("yorungeYon", O).GetValue(etkin)}");
            }
            var mermi = GameObject.Find("SonMermi");
            if (evre == "ucus" && !ucusKontrol)
            {
                var halka = Object.FindObjectsOfType<MeshRenderer>().Count(r => r.name == "Halka" && r.enabled);
                Kontrol(mermi != null && mermi.activeInHierarchy || GameObject.Find("Sacma0") != null, "mermi gorunur");
                Kontrol(Time.timeScale < 0.1f && zombi != null && !zombi.OlduMu, "ucusta zaman cok agir, zombi canli");
                Kontrol(kam != null && kam.enabled, "mermi kamerasi acik");
                Kontrol(Object.FindObjectsOfType<Camera>().Count(c => c.enabled) >= 2 && (gm.benimCam ?? Camera.main).cullingMask == 0, "oyuncu kamerasi hicbir sey cizmiyor (maske 0)");
                ucusKontrol = true;
            }
            if (!ucusSesi && s >= 0.48f) { ucusSesi = true; Olay("ucus"); }
            if (!stingSesi && SonVurusKamerasi.Tuval != null && SonVurusKamerasi.Tuval.GetComponentsInChildren<TextMeshProUGUI>().Any(y => y.name == "Baslik" && y.text == "ZAFER")) { stingSesi = true; Olay("sting"); }
            if (evre == "ucus" && mermi != null)
            {
                Vector3 mp = mermi.transform.position;
                if (oncekiMermi != Vector3.zero && Vector3.Distance(mp, zombi != null ? zombi.transform.position : mp) > Vector3.Distance(oncekiMermi, zombi != null ? zombi.transform.position : mp) + 0.01f)
                    Kontrol(false, "mermi zombiden uzaklasiyor");
                oncekiMermi = mp;
            }
            if ((evre == "isabet" || evre == "olum") && carpmaSaati < 0f)
            {
                carpmaSaati = s;
                Olay("isabet");
                L($"isabet saati {s:F2}");
            }
            if (evre == "olum" && !olumKontrol)
            {
                Kontrol(zombi == null || zombi.OlduMu, "mermi girince zombi oldu");
                Kontrol(gm.OyunBitti, "oyun bitti (WinGame)");
                olumKontrol = true;
            }
            if (!gizliKontrol && evre == "olum" && s - carpmaSaati > 0.2f)
            {
                gizliKontrol = true;
                bool gorunen = (mermi != null && mermi.activeInHierarchy) || Object.FindObjectsOfType<MeshRenderer>().Any(r => r.name.StartsWith("Sacma") && r.gameObject.activeInHierarchy);
                Kontrol(!gorunen, "mermi govdeye girip gizlendi");
            }
            float dusme = SonVurusKamerasi.Suruyor ? (float)typeof(SonVurusKamerasi).GetField("dusmeU", O).GetValue(typeof(SonVurusKamerasi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)) : -1f;
            if (dusme >= 0f && zaferSaati < 0f) { zaferSaati = carpmaSaati + dusme; L($"govde yere indi: carpmadan {dusme:F2} sn sonra"); }
            if (!zaferKontrol && zaferSaati > 0f && s - zaferSaati > 1.0f)
            {
                var baslik = SonVurusKamerasi.Tuval.GetComponentsInChildren<TextMeshProUGUI>().FirstOrDefault(y => y.name == "Baslik");
                var bilgi = SonVurusKamerasi.Tuval.GetComponentsInChildren<TextMeshProUGUI>().FirstOrDefault(y => y.name == "Bilgi");
                Kontrol(baslik != null && baslik.text == "ZAFER", "ZAFER yazisi carpti");
                L("bilgi satiri: " + (bilgi != null ? bilgi.text : "-"));
                Kontrol(bilgi != null && bilgi.text.Contains(" M"), "bilgi satiri (mesafe / silah)");
                if (hedefBolge == "kafa" && !(silah is Pompalı)) Kontrol(bilgi != null && (bilgi.text.Contains("KAFADAN") || bilgi.text.Contains("ENSES")), "kafadan vurus yazdi");
                if (hedefBolge == "bacak") Kontrol(bilgi != null && bilgi.text.Contains("BACAKTAN"), "bacaktan vurus yazdi");
                zaferKontrol = true;
            }
            // kareler
            bool cek = mod == "video";
            if (!cek)
            {
                if (carpmaSaati < 0f && sonrakiOrnek < Ornekler.Length && s >= Ornekler[sonrakiOrnek]) { cek = true; sonrakiOrnek++; }
                if (carpmaSaati >= 0f && olumSirasi < OlumOrnek.Length && s - carpmaSaati >= OlumOrnek[olumSirasi]) { cek = true; olumSirasi++; }
            }
            if (cek && kam != null) Ciz(kam, mod == "video" ? $"f_{vKare:0000}" : ("s_" + s.ToString("00.00")).Replace(',', '_').Replace('.', '_'), true);
            return;
        }
        // bitti: panel
        if (bitisKaresi < 0)
        {
            bitisKaresi = kare;
            L($"mermi kamerasi bitti, saat {s:F2}");
        }
        var anaKam = gm.benimCam != null ? gm.benimCam : Camera.main;
        if (mod == "video" && kare - bitisKaresi <= 40) Ciz(anaKam, $"f_{vKare:0000}", false, true);
        if (!bitisKontrol && kare - bitisKaresi >= 40)
        {
            bitisKontrol = true;
            Kontrol(Time.timeScale == 0f && GameManager.isGamePaused, "zafer paneli acildi (zaman durdu)");
            bool panel = (gm.WinPanel != null && gm.WinPanel.activeInHierarchy) || Object.FindObjectsOfType<BitisPaneli>().Length > 0;
            Kontrol(panel, "kazandi paneli gorunur");
            Kontrol(anaKam.cullingMask == anaMaske0, "oyuncu kamerasi geri geldi");
            Kontrol(GameObject.Find("SonMermiKamera") == null && GameObject.Find("SonMermi") == null && GameObject.Find("SonMermiArayuz") == null, "mermi kamerasi nesneleri silindi");
            var dinleyici = Object.FindObjectOfType<AudioListener>();
            Kontrol(dinleyici == null || (dinleyici.GetComponent<AudioLowPassFilter>() != null) == filtreVardi, "dinleyici suzgeci kaldirildi");
            if (gm.EnemyCounter != null)
            {
                var g = gm.EnemyCounter.canvas.rootCanvas.GetComponent<CanvasGroup>();
                Kontrol(g == null || Mathf.Abs(g.alpha - hudAlfa0) < 0.01f, "HUD tuvali geri geldi");
            }
            Kontrol(!ZaferSahnesi.Aktif, "oyuncu kilidi kalkti");
            Ciz(anaKam, "z_panel", false, true);
            Bitir(hata == 0 ? 0 : 1);
        }
    }

    // kamera RT'ye cizilir. mermi kamerasi: sahne (kendi post'uyla) + ustune arayuz ayri cizilip bindirilir (oyunda overlay, alan derinligi yazilari bulandirmasin)
    // panel: butun overlay tuvaller oyuncu kamerasina
    static void Ciz(Camera kam, string ad, bool mermiKamerasi, bool hepsi = false)
    {
        var eskiHedef = kam.targetTexture;
        kam.targetTexture = rt;
        var cevrilen = new List<(Canvas c, RenderMode m, Camera w, float p)>();
        if (!mermiKamerasi)
            foreach (var c in Object.FindObjectsOfType<Canvas>())
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (c.name != "SonMermiArayuz" && !hepsi) continue;
                cevrilen.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = kam; c.planeDistance = 0.5f;
            }
        int maske0 = kam.cullingMask;
        if (!mermiKamerasi && kam.cullingMask == 0) kam.cullingMask = anaMaske0;
        if (!mermiKamerasi) kam.cullingMask |= 1 << 5;
        Canvas.ForceUpdateCanvases();
        kam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
        kam.cullingMask = maske0;
        kam.targetTexture = eskiHedef;
        foreach (var x in cevrilen) { if (x.c == null) continue; x.c.renderMode = x.m; x.c.worldCamera = x.w; x.c.planeDistance = x.p; }
        if (mermiKamerasi && SonVurusKamerasi.Tuval != null) ArayuzBindir(SonVurusKamerasi.Tuval);
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(94));
        if (ad.StartsWith("f_")) vKare++;
    }

    static Camera uiKam;
    static RenderTexture uiRt;
    static Texture2D uiSiyah, uiBeyaz;
    static float[] srgbDogrusal;
    // arayuz siyah ve beyaz zemine iki kez cizilir: alfa = 1 - (beyaz - siyah) (dogrusal), renk = siyah; sonra sahnenin ustune
    static void ArayuzBindir(Canvas c)
    {
        if (uiKam == null)
        {
            var go = new GameObject("TestArayuzKamerasi");
            uiKam = go.AddComponent<Camera>();
            uiKam.enabled = false;
            uiKam.cullingMask = 1 << 31;
            uiKam.clearFlags = CameraClearFlags.SolidColor;
            var v = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(uiKam);
            v.renderPostProcessing = false;
            v.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
            uiRt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            uiSiyah = new Texture2D(1920, 1080, TextureFormat.RGB24, false, true);
            uiBeyaz = new Texture2D(1920, 1080, TextureFormat.RGB24, false, true);
            srgbDogrusal = new float[256];
            for (int i = 0; i < 256; i++) srgbDogrusal[i] = Mathf.GammaToLinearSpace(i / 255f);
        }
        var katmanlar = new List<(Transform t, int k)>();
        foreach (var tr in c.GetComponentsInChildren<Transform>(true)) { katmanlar.Add((tr, tr.gameObject.layer)); tr.gameObject.layer = 31; }
        var m0 = c.renderMode; var w0 = c.worldCamera; float p0 = c.planeDistance;
        c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = uiKam; c.planeDistance = 1f;
        uiKam.targetTexture = uiRt;
        Canvas.ForceUpdateCanvases();
        foreach (var (zemin, hedefTex) in new[] { (Color.black, uiSiyah), (Color.white, uiBeyaz) })
        {
            uiKam.backgroundColor = zemin;
            uiKam.Render();
            RenderTexture.active = uiRt; hedefTex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); hedefTex.Apply(); RenderTexture.active = null;
        }
        uiKam.targetTexture = null;
        c.renderMode = m0; c.worldCamera = w0; c.planeDistance = p0;
        foreach (var (t, k) in katmanlar) if (t != null) t.gameObject.layer = k;
        var sahne = tex.GetPixels32();
        var s = uiSiyah.GetPixels32();
        var b = uiBeyaz.GetPixels32();
        for (int i = 0; i < sahne.Length; i++)
        {
            float a = 1f - ((b[i].r - s[i].r) + (b[i].g - s[i].g) + (b[i].b - s[i].b)) / (3f * 255f);
            if (a <= 0.002f) continue;
            a = Mathf.Clamp01(a);
            float R = srgbDogrusal[sahne[i].r] * (1f - a) + s[i].r / 255f;
            float G = srgbDogrusal[sahne[i].g] * (1f - a) + s[i].g / 255f;
            float B = srgbDogrusal[sahne[i].b] * (1f - a) + s[i].b / 255f;
            sahne[i] = new Color32((byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(R)) * 255f), (byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(G)) * 255f), (byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(B)) * 255f), 255);
        }
        tex.SetPixels32(sahne);
        tex.Apply();
    }
}
