using System;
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

// GECICI (sadece kopyada, ses kapali): son mermi kamerasi her pozisyonda duzgun mu (14.12, kullanici: "kamera cok ice girdi, merminin yonunu goremedim").
// Son dalgada tek zombi, secilen silah / bolge / mesafe; istenirse duvar dibine (-skDuvar 1) ya da cesetlerin arasina (-skCeset 1) konur, sirti donuk (-skYuz geri).
// Her kare (donmadan karartmaya): kamera bir carpistiricinin / cesedin icinde degil, vurulanin kemik eksenlerine uzak; ucusta mermi kadrajda ve gorunur,
// tanikta giris kadrajda ve gorunur, olumde govde kadrajda. Kareler jpg. Runner -sonMermiGoster verir.
// -skOut klasor -skSilah Ak47|Magnum|Sniper|Pompali -skHedef kafa|govde|bacak|kol -skSahne KarantinaSokagi|SampleScene -skMesafe 19 -skDuvar 0|1 -skCeset 0|1 -skYuz on|geri
public static class SonMermiKameraTest
{
    static string cikti, silahAdi, hedefBolge, sahne, yuz;
    static float mesafeIstek;
    static bool duvar, ceset, adayYok;
    static float atisGercek = -1f;
    static int tamN, tamOk; static string tamKotu = "";
    static int kare, hata, atisKaresi = -1, bitisKaresi = -1, kurKaresi = -1;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Dusman zombi;
    static SilahTemel silah;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<Dusman> cesetler = new List<Dusman>();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static string Arg(string ad, string v) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : v; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float x, string f = "F2") => x.ToString(f, System.Globalization.CultureInfo.InvariantCulture);

    public static void Run()
    {
        cikti = Arg("-skOut", "E:/ptz_out/sonmermi_kamera");
        silahAdi = Arg("-skSilah", "Ak47");
        hedefBolge = Arg("-skHedef", "govde");
        sahne = Arg("-skSahne", "KarantinaSokagi");
        mesafeIstek = float.Parse(Arg("-skMesafe", "19"), System.Globalization.CultureInfo.InvariantCulture);
        duvar = Arg("-skDuvar", "0") == "1";
        ceset = Arg("-skCeset", "0") == "1";
        yuz = Arg("-skYuz", "on");
        adayYok = Arg("-skAdayYok", "0") == "1";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/" + sahne + ".unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && m.Contains("Son mermi")) { hata++; L("[uyari] " + m.Split('\n')[0]); }
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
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
            if (kare > 2600) { Kontrol(false, "zaman asimi"); Bitir(2); return; }
            if (kare < 90) return;
            if (kare == 90) { Kur(); return; }
            // cesetler dusup yerlessin
            int ates = kurKaresi + (ceset ? 100 : 14);
            if (kare == kurKaresi + 6 && zombi != null) { zombi.heal = 1f; }
            if (kare >= kurKaresi + 2 && kare < ates) Nisan();
            if (kare == ates) { Ates(); return; }
            if (atisKaresi < 0) return;
            Izle();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static GameObject Kalip() => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/copzombie_l_actisdato.prefab");

    static void Kur()
    {
        kurKaresi = kare;
        gm = GameManager.Instance;
        rt = new RenderTexture(960, 540, 24);
        tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        var stages = (StageData[])typeof(GameManager).GetField("Stages", O).GetValue(gm);
        typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, stages.Length - 1);
        string ara = silahAdi == "Pompali" ? "Pompalı" : silahAdi;
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            if (s == null || s.GetType().Name != ara) continue;
            silah = s;
            gm.SilahiAnindaDegistir(i);
        }
        Kontrol(silah != null && silah.silahAktif, "silah secildi: " + (silah != null ? silah.GetType().Name : "yok"));
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        Vector3 ileri = Vector3.ProjectOnPlane(fpc.transform.forward, Vector3.up).normalized;
        Vector3 sagY = Vector3.Cross(Vector3.up, ileri);
        Vector3 yer = fpc.transform.position + ileri * mesafeIstek + sagY * 0.4f;
        if (NavMesh.SamplePosition(yer, out NavMeshHit nh, 4f, NavMesh.AllAreas)) yer = nh.position;
        if (duvar)
        {
            // yana en yakin duvar: zombi ona 0.45 m kala
            int m = Physics.DefaultRaycastLayers & ~(1 << 8) & ~(1 << 9) & ~(1 << 2);
            RaycastHit enH = default; float enU = 99f;
            foreach (Vector3 y in new[] { sagY, -sagY })
                if (Physics.Raycast(yer + Vector3.up * 1.0f, y, out RaycastHit h, 9f, m, QueryTriggerInteraction.Ignore) && h.distance < enU) { enU = h.distance; enH = h; }
            if (enU < 99f)
            {
                Vector3 p = enH.point + Vector3.ProjectOnPlane(enH.normal, Vector3.up).normalized * 0.45f;
                p.y = yer.y;
                if (NavMesh.SamplePosition(p, out NavMeshHit nh2, 1.0f, NavMesh.AllAreas)) p = nh2.position;
                L($"duvar: {enH.collider.name} {F(enU)} m yanda; zombi duvara {F(Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(enH.point.x, 0, enH.point.z)))} m");
                yer = p;
            }
            else L("UYARI duvar bulunamadi, sokak ortasi");
        }
        var kalip = Kalip();
        Vector3 bakis = fpc.transform.position - yer; bakis.y = 0f;
        var go = Object.Instantiate(kalip, yer, Quaternion.LookRotation(yuz == "geri" ? -bakis : bakis));
        zombi = go.GetComponent<Dusman>();
        foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        int kalan = 1;
        if (ceset)
        {
            // hedefin cevresinde 4 zombi oldurulur (yere duser, cesetler kalir)
            Vector3 b = bakis.normalized, s = Vector3.Cross(Vector3.up, b);
            foreach (Vector3 o in new[] { s * 1.0f, -s * 1.1f, -b * 1.3f, b * 0.9f + s * 0.6f })
            {
                Vector3 p = yer + o;
                if (NavMesh.SamplePosition(p, out NavMeshHit h3, 1.5f, NavMesh.AllAreas)) p = h3.position;
                var c = Object.Instantiate(kalip, p, Quaternion.LookRotation(-o.normalized)).GetComponent<Dusman>();
                foreach (var an in c.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                cesetler.Add(c);
            }
            kalan += cesetler.Count;
        }
        typeof(GameManager).GetField("remainingEnemy", O).SetValue(gm, kalan);
        L($"sahne {sahne} silah {silahAdi} hedef {hedefBolge} istek {mesafeIstek} m duvar {duvar} ceset {ceset} yuz {yuz}; zombi {yer}, oyuncu {fpc.transform.position}");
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
        if (ceset && kare == kurKaresi + 8)
        {
            foreach (var c in cesetler) if (c != null && !c.OlduMu) { c.heal = 1f; c.EnemyHeal(1000f); }
            L($"cesetler: {cesetler.Count(c => c != null && c.OlduMu)} oldu, kalan {typeof(GameManager).GetField("remainingEnemy", O).GetValue(gm)}");
        }
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        var kam = gm.benimCam != null ? gm.benimCam : Camera.main;
        Vector3 fark = HedefNokta() - kam.transform.position;
        float yatay = new Vector2(fark.x, fark.z).magnitude;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg, 0f);
        fpc.Egim = -Mathf.Atan2(fark.y, yatay) * Mathf.Rad2Deg;
    }

    static void Ates()
    {
        var kam = gm.benimCam != null ? gm.benimCam : Camera.main;
        Vector3 yon = (HedefNokta() - kam.transform.position).normalized;
        L($"ates: mesafe {F(Vector3.Distance(HedefNokta(), kam.transform.position))} m, kalan {typeof(GameManager).GetField("remainingEnemy", O).GetValue(gm)}");
        Ciz(kam, "a_00_oncesi");
        // zorla: hicbir tanik yeri gecerli degil -> sinematik atlanir, isabet hemen, dogrudan ZAFER
        SonVurusKamerasi.TestAdayYok = adayYok;
        if (silah is Pompalı) silah.AtesEt();
        else typeof(SilahTemel).GetMethod("TekAtis", O).Invoke(silah, new object[] { yon });
        SonVurusKamerasi.TestAdayYok = false;
        atisKaresi = kare;
        if (adayYok)
        {
            Kontrol(!SonVurusKamerasi.Suruyor, "gecerli aday yok: son mermi kamerasi baslamadi");
            Kontrol(zombi == null || zombi.OlduMu, $"isabet hemen islendi, zombi oldu {(zombi == null || zombi.OlduMu)}");
            Kontrol(Time.timeScale > 0f, $"zaman donmadi ({Time.timeScale})");
            return;
        }
        Kontrol(SonVurusKamerasi.Suruyor, "son mermi kamerasi basladi");
        if (!SonVurusKamerasi.Suruyor) { Bitir(1); return; }
        var e = Etkin();
        L($"yol: mesafe {F((float)Alan(e, "mesafe"))} tHizli {F((float)Alan(e, "tHizli"))} tanik {(Vector3)Alan(e, "tanikPos")} hedef {(Vector3)Alan(e, "hedef")} yan {Alan(e, "yorungeYon")}");
    }

    static object Etkin() => typeof(SonVurusKamerasi).GetField("etkin", SO).GetValue(null);
    static object Alan(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);

    // olcumler
    static int ucusN, ucusMermiOk, tanikN, tanikGirisOk, tanikMermiOk, olumN, olumGovdeOk, icCarp, icCeset, govdeYakin;
    static float enYakinGovde = 99f, enYakinMermi = 99f;
    static string icCarpAd = "", govdeAn = "", mermiKotu = "", girisKotu = "", olumKotu = "";
    static bool cekTanik;
    static int olumCek;
    static float carpmaSaati = -1f;
    static string oncekiEvre = "";
    static readonly float[] UcusCek = { 0.3f, 0.75f, 1.1f };
    static int ucusCek;

    static bool Kadrajda(Camera c, Vector3 p, float pay = 0.02f)
    {
        Vector3 v = c.WorldToViewportPoint(p);
        return v.z > c.nearClipPlane && v.x > pay && v.x < 1f - pay && v.y > pay && v.y < 1f - pay;
    }

    static int Maske => Physics.DefaultRaycastLayers & ~(1 << 8) & ~(1 << 2);

    static bool Gorunur(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float u = d.magnitude;
        if (u < 1e-3f) return true;
        foreach (var h in Physics.RaycastAll(a, d / u, u - 0.02f, Maske, QueryTriggerInteraction.Ignore))
        {
            if (zombi != null && h.collider.transform.IsChildOf(zombi.transform)) continue;
            return false;
        }
        return true;
    }

    static float KemikEksenUzak(Vector3 p)
    {
        var an = zombi != null ? zombi.GetComponentInChildren<Animator>() : null;
        if (an == null || !an.isHuman) return 99f;
        HumanBodyBones[,] parca = {
            { HumanBodyBones.Hips, HumanBodyBones.Spine }, { HumanBodyBones.Spine, HumanBodyBones.Chest }, { HumanBodyBones.Chest, HumanBodyBones.Neck }, { HumanBodyBones.Neck, HumanBodyBones.Head },
            { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm }, { HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand }, { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm }, { HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand },
            { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg }, { HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot }, { HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg }, { HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot } };
        float en = 99f;
        for (int i = 0; i < parca.GetLength(0); i++)
        {
            Transform a = an.GetBoneTransform(parca[i, 0]), b = an.GetBoneTransform(parca[i, 1]);
            if (a == null || b == null) continue;
            Vector3 ab = b.position - a.position; float l = ab.sqrMagnitude;
            float t = l > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a.position, ab) / l) : 0f;
            float d = Vector3.Distance(p, a.position + ab * t);
            if (d < en) { en = d; govdeAnAday = parca[i, 0] + "-" + parca[i, 1]; }
        }
        var kafa = an.GetBoneTransform(HumanBodyBones.Head);
        if (kafa != null) { float d = Vector3.Distance(p, kafa.position + Vector3.up * 0.09f) - 0.04f; if (d < en) { en = d; govdeAnAday = "kafa"; } }
        return en;
    }
    static string govdeAnAday = "";

    static Vector3 Gogus()
    {
        var an = zombi != null ? zombi.GetComponentInChildren<Animator>() : null;
        if (an == null || !an.isHuman) return zombi != null ? zombi.transform.position + Vector3.up : Vector3.zero;
        var c = an.GetBoneTransform(HumanBodyBones.Chest) ?? an.GetBoneTransform(HumanBodyBones.Spine);
        var h = an.GetBoneTransform(HumanBodyBones.Hips);
        return Vector3.Lerp(h.position, c.position, 0.6f);
    }

    // kamera kare sicramasi, yon okunurlugu, gorunur ag
    static int aciN, aciOk, izN, izOk, hedefOk, agIc, sicrama;
    static float aciEnAz = 999f, aciEnCok = -1f, enDon, enKay;
    static string agIcAd = "", sicramaAd = "", aciKotu = "", izKotu = "";
    static string oncekiFaz = "";
    static Vector3 oncekiKp, oncekiMp;
    static Quaternion oncekiRot;
    static List<Renderer> dekor;

    static List<Renderer> DekorTopla()
    {
        // carpistiricisiz gorunur aglar: kucuk / orta (<= 4 m) MeshRenderer'lar; bizim efektler, oyuncu ve vurulan haric (onu kemiklerle olcuyoruz)
        var l = new List<Renderer>();
        string[] bizim = { "SonMermi", "Sacma", "Halka", "Carpma", "Namlu", "Sicaklik", "Govde" };
        var oy = Object.FindObjectOfType<FirstPersonController>();
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            if (r == null || bizim.Any(b => r.name.StartsWith(b))) continue;
            if (zombi != null && r.transform.IsChildOf(zombi.transform)) continue;
            if (oy != null && r.transform.IsChildOf(oy.transform)) continue;
            if (gm.Weapons != null && gm.Weapons.Any(w => w != null && r.transform.IsChildOf(w.transform))) continue;
            Bounds b = r.bounds;
            if (b.size.x > 4f || b.size.y > 4f || b.size.z > 4f) continue;
            l.Add(r);
        }
        return l;
    }

    static void Izle()
    {
        if (adayYok)
        {
            if (kare - atisKaresi == 3) Kontrol(ZaferSahnesi.Aktif || gm.OyunBitti, $"eski zafer akisi basladi (ZaferSahnesi.Aktif {ZaferSahnesi.Aktif}, OyunBitti {gm.OyunBitti})");
            bool p = (gm.WinPanel != null && gm.WinPanel.activeInHierarchy) || Object.FindObjectsOfType<BitisPaneli>().Length > 0;
            if (kare - atisKaresi == 20) Ciz(gm.benimCam != null ? gm.benimCam : Camera.main, "z_atlandi");
            // eski zafer sahnesi gercek saatle (unscaledTime) 4.85 sn; batch kareleri gercek zamandan hizli: bekleme gercek saatle
            if (atisGercek < 0f) atisGercek = Time.realtimeSinceStartup;
            if (p || Time.realtimeSinceStartup - atisGercek > 20f) { Kontrol(p, $"kazandi paneli gorunur ({kare - atisKaresi} kare, {F(Time.realtimeSinceStartup - atisGercek, "F1")} sn sonra)"); Bitir(hata == 0 ? 0 : 1); }
            return;
        }
        if (!SonVurusKamerasi.Suruyor)
        {
            if (bitisKaresi < 0) { bitisKaresi = kare; Degerlendir(); }
            if (kare - bitisKaresi >= 30)
            {
                bool panel = (gm.WinPanel != null && gm.WinPanel.activeInHierarchy) || Object.FindObjectsOfType<BitisPaneli>().Length > 0;
                Kontrol(panel, "kazandi paneli gorunur");
                Bitir(hata == 0 ? 0 : 1);
            }
            return;
        }
        var kam = SonVurusKamerasi.Kamera;
        float s = SonVurusKamerasi.Saat;
        string evre = SonVurusKamerasi.Evre;
        if (evre != oncekiEvre) { L($"evre {oncekiEvre} -> {evre} saat {F(s)}"); oncekiEvre = evre; }
        if (kam == null || evre == "donma" || evre == "karartma") return;
        var e = Etkin();
        float tHizli = (float)Alan(e, "tHizli");
        bool tanik = evre == "ucus" && s >= 0.6f + tHizli;
        Vector3 kp = kam.transform.position;
        Vector3 yonV = (Vector3)Alan(e, "yon"), hedefV = (Vector3)Alan(e, "hedef");
        float hx = (s - 0.6f) / tHizli;
        // namlu cekiminden takibe karisim (hx < 0.15) ayri bir cekim; yon kapisi takip ve tanikta
        // namludan takibe gecis suresi SonVurusKamerasi.NamluGecis (0.35 sn)
        string faz = evre == "ucus" ? (tanik ? "tanik" : s - 0.6f >= SonVurusKamerasi.NamluGecis ? "takip" : "takip0") : evre == "isabet" || evre == "olum" ? "olum" : evre;
        // pompalida gorunen mermi saçmalar (SonMermi koku yerinde kalir)
        var mermiG = GameObject.Find("Sacma0");
        if (mermiG == null || !mermiG.activeInHierarchy) mermiG = GameObject.Find("SonMermi");
        Vector3 mpos = mermiG != null ? mermiG.transform.position : oncekiMp;
        // pompali: tek tane saçma bulutun kenarinda kalabiliyor; kamera bulutun ortasini cerceveler, olcu de ortasi
        if (mermiG != null && mermiG.name == "Sacma0")
        {
            var sac = Object.FindObjectsOfType<MeshRenderer>().Where(r => r.name.StartsWith("Sacma") && r.gameObject.activeInHierarchy).Select(r => r.transform.position).ToList();
            if (sac.Count > 0) mpos = sac.Aggregate(Vector3.zero, (a, b) => a + b) / sac.Count;
        }
        if (faz == "takip" || faz == "tanik")
        {
            float aci = Vector3.Angle(kam.transform.forward, yonV);
            aciN++; aciEnAz = Mathf.Min(aciEnAz, aci); aciEnCok = Mathf.Max(aciEnCok, aci);
            if (aci >= 25f && aci <= 75f) aciOk++; else if (aciKotu == "") aciKotu = $"{faz} s {F(s)} {F(aci, "F1")} derece";
            if (mermiG != null)
            {
                izN++;
                bool iz = Kadrajda(kam, mpos) || Kadrajda(kam, mpos - yonV * 0.25f) || Kadrajda(kam, mpos - yonV * 0.5f);
                bool hk = Kadrajda(kam, hedefV);
                if (iz) izOk++;
                if (hk) hedefOk++;
                if ((!iz || !hk) && izKotu == "") izKotu = $"{faz} s {F(s)} iz {iz} hedef {hk} vp hedef {kam.WorldToViewportPoint(hedefV)}";
            }
        }
        // carpistiricisiz gorunur aglarin icinde mi (near plane payi 3 cm)
        if (dekor == null) { dekor = DekorTopla(); L($"BILGI dekor (carpistiricisiz olabilen gorunur ag) {dekor.Count}"); }
        foreach (var r in dekor)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r.bounds.SqrDistance(kp) < 0.03f * 0.03f) { agIc++; if (agIcAd == "") agIcAd = $"{faz} s {F(s)} {r.name} (carpistirici {(r.GetComponent<Collider>() != null)})"; break; }
        }
        // kare sicramasi (kesme: takipten tanige)
        if (oncekiFaz != "" && !(oncekiFaz.StartsWith("takip") && faz == "tanik"))
        {
            float don = Quaternion.Angle(oncekiRot, kam.transform.rotation);
            float kay = faz == "takip" ? ((kp - oncekiKp) - (mpos - oncekiMp)).magnitude : faz == "takip0" ? 0f : (kp - oncekiKp).magnitude;
            enDon = Mathf.Max(enDon, don); enKay = Mathf.Max(enKay, kay);
            if (don > 6f || kay > (faz == "takip" ? 0.10f : 0.15f)) { sicrama++; if (sicramaAd == "") sicramaAd = $"{oncekiFaz}->{faz} s {F(s)} donus {F(don, "F1")} kayma {F(kay, "F3")}"; }
        }
        oncekiFaz = faz; oncekiKp = kp; oncekiRot = kam.transform.rotation; oncekiMp = mpos;

        // kamera bir carpistiricinin icinde mi (vurulan haric; onu kemik eksenleriyle olcuyoruz)
        foreach (var c in Physics.OverlapSphere(kp, 0.03f, Maske, QueryTriggerInteraction.Ignore))
        {
            if (zombi != null && c.transform.IsChildOf(zombi.transform)) continue;
            if (c.name == "SonMermiYoklayici") continue;
            icCarp++; if (icCarpAd == "") icCarpAd = $"{evre} s {F(s)} {c.name} L{c.gameObject.layer}";
            break;
        }
        // ceset kemiklerden (yatan cesedin cizici kutusu ayaktaki boyda kaliyor): kemik eksenine 0.12 m'den yakin = icinde
        foreach (var c in cesetler)
        {
            var anC = c != null ? c.GetComponentInChildren<Animator>() : null;
            if (anC == null || !anC.isHuman) continue;
            bool ic = false;
            foreach (var (x, y) in new[] { (HumanBodyBones.Hips, HumanBodyBones.Head), (HumanBodyBones.Hips, HumanBodyBones.LeftFoot), (HumanBodyBones.Hips, HumanBodyBones.RightFoot), (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand) })
            {
                Transform ta = anC.GetBoneTransform(x), tb = anC.GetBoneTransform(y);
                if (ta == null || tb == null) continue;
                Vector3 ab = tb.position - ta.position; float l = ab.sqrMagnitude;
                float tt = l > 1e-8f ? Mathf.Clamp01(Vector3.Dot(kp - ta.position, ab) / l) : 0f;
                if (Vector3.Distance(kp, ta.position + ab * tt) < 0.12f) { ic = true; break; }
            }
            if (ic) { icCeset++; break; }
        }
        float g = KemikEksenUzak(kp);
        float esik = evre == "ucus" && !tanik ? 0.12f : 0.25f;
        if (g < esik) { govdeYakin++; if (govdeAn == "") govdeAn = $"{evre}{(tanik ? "/tanik" : "")} s {F(s)} {govdeAnAday} {F(g)} m"; }
        if (evre != "ucus" || tanik) enYakinGovde = Mathf.Min(enYakinGovde, g);

        var mermi = GameObject.Find("SonMermi");
        if (mermi == null || !mermi.activeInHierarchy) mermi = GameObject.Find("Sacma0");
        if (evre == "ucus" && s >= 0.65f && mermi != null)
        {
            Vector3 mp = mermi.transform.position;
            bool ok = Kadrajda(kam, mp) && Gorunur(kp, mp);
            if (!tanik)
            {
                ucusN++; if (ok) ucusMermiOk++; else if (mermiKotu == "") mermiKotu = $"s {F(s)} kadraj {Kadrajda(kam, mp)} gorunur {Gorunur(kp, mp)} vp {kam.WorldToViewportPoint(mp)}";
                enYakinMermi = Mathf.Min(enYakinMermi, Vector3.Distance(kp, mp));
            }
            else
            {
                tanikN++; if (ok) tanikMermiOk++;
                Vector3 h = (Vector3)Alan(e, "hedef"), yon = (Vector3)Alan(e, "yon");
                Vector3 giris = h - yon * 0.06f;
                bool gk = Kadrajda(kam, giris, 0.05f) && Gorunur(kp, giris);
                if (gk) tanikGirisOk++; else if (girisKotu == "") girisKotu = $"s {F(s)} kadraj {Kadrajda(kam, giris, 0.05f)} gorunur {Gorunur(kp, giris)}";
            }
        }
        if (evre == "isabet" || evre == "olum")
        {
            if (carpmaSaati < 0f) carpmaSaati = s;
            olumN++;
            Vector3 gg = Gogus();
            bool ok = Kadrajda(kam, gg, 0.04f) && Gorunur(kp, gg);
            if (ok) olumGovdeOk++; else if (olumKotu == "") olumKotu = $"s {F(s - carpmaSaati)} kadraj {Kadrajda(kam, gg, 0.04f)} gorunur {Gorunur(kp, gg)}";
            // 14.12 (kullanici: "olum animasyonunu tam goremiyorum"): donuk carpmadan sonra butun beden (bas tepesi, kalca, eller, ayaklar) kadrajda
            var anB = zombi != null ? zombi.GetComponentInChildren<Animator>() : null;
            // carpmanin donuk yakin cekimi (zaman 0.03-0.25) bilerek yakin; zaman normale donunce (1.3 sn) dusus tam kadrajda olmali
            if (anB != null && anB.isHuman && s - carpmaSaati >= 1.3f)
            {
                tamN++;
                bool hepsi = true; string disari = "";
                foreach (var kb in new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                {
                    var tr = anB.GetBoneTransform(kb); if (tr == null) continue;
                    Vector3 pp = kb == HumanBodyBones.Head ? tr.position + Vector3.up * 0.12f : tr.position;
                    if (!Kadrajda(kam, pp, 0.01f)) { hepsi = false; disari += kb + " "; }
                }
                if (hepsi) tamOk++; else if (tamKotu == "") tamKotu = $"s {F(s - carpmaSaati)} disarida {disari}";
            }
        }
        // kareler
        if (evre == "ucus" && !tanik && ucusCek < UcusCek.Length && s >= UcusCek[ucusCek]) { Ciz(kam, $"u_{ucusCek}_{F(s).Replace('.', '_')}"); ucusCek++; }
        if (tanik && !cekTanik && s >= 0.6f + tHizli + 0.3f) { Ciz(kam, "t_tanik"); cekTanik = true; }
        float[] oc = { 0.3f, 1.2f, 2.2f, 3.2f };
        if (carpmaSaati >= 0f && olumCek < oc.Length && s - carpmaSaati >= oc[olumCek]) { Ciz(kam, $"o_{olumCek}_{F(s - carpmaSaati).Replace('.', '_')}"); olumCek++; }
    }

    static void Degerlendir()
    {
        L($"kamera bitti; ucus {ucusN} kare, tanik {tanikN}, olum {olumN}");
        Kontrol(zombi == null || zombi.OlduMu, "zombi oldu");
        Kontrol(icCarp == 0, $"kamera bir carpistiricinin icinde {icCarp} kare (kapi 0; ilk: {icCarpAd})");
        Kontrol(icCeset == 0, $"kamera bir cesedin icinde {icCeset} kare (kapi 0)");
        Kontrol(govdeYakin == 0, $"kamera vurulanin kemik eksenine ucusta < 0.12 m, tanik / olumde < 0.25 m: {govdeYakin} kare (kapi 0; ilk: {govdeAn}); tanik / olumde en yakin {F(enYakinGovde)} m");
        float um = ucusN > 0 ? ucusMermiOk / (float)ucusN : 0f;
        Kontrol(ucusN >= 5 && um >= 0.95f, $"ucusta mermi kadrajda ve gorunur {ucusMermiOk}/{ucusN} = {F(um)} (kapi >= 0.95; ilk kotu: {mermiKotu})");
        Kontrol(enYakinMermi >= 0.15f, $"takipte kamera mermiye en cok {F(enYakinMermi)} m yaklasti (kapi >= 0.15; eskiden 0.13 x olcek, duvar dibinde 0.05)");
        float tg = tanikN > 0 ? tanikGirisOk / (float)tanikN : 0f;
        Kontrol(tanikN >= 5 && tg >= 0.95f, $"tanikta giris kadrajda ve gorunur {tanikGirisOk}/{tanikN} = {F(tg)} (kapi >= 0.95; ilk kotu: {girisKotu})");
        L($"BILGI tanikta mermi kadrajda {tanikMermiOk}/{tanikN}");
        float og = olumN > 0 ? olumGovdeOk / (float)olumN : 0f;
        Kontrol(olumN >= 20 && og >= 0.9f, $"olumde govde kadrajda ve gorunur {olumGovdeOk}/{olumN} = {F(og)} (kapi >= 0.90; ilk kotu: {olumKotu})");
        float to = tamN > 0 ? tamOk / (float)tamN : 0f;
        Kontrol(tamN >= 20 && to >= 0.9f, $"olum animasyonu tam kadrajda (bas tepesi, kalca, eller, ayaklar; carpmadan 1.3 sn sonra) {tamOk}/{tamN} = {F(to)} (kapi >= 0.90; ilk kotu: {tamKotu})");
        // Fable 14.12 ekleri
        Kontrol(aciN >= 10 && aciOk == aciN, $"yon okunurlugu: takip + tanikta bakis ile mermi yolu arasi {F(aciEnAz, "F1")}-{F(aciEnCok, "F1")} derece, kapida {aciOk}/{aciN} (kapi hepsi 25-75; ilk kotu: {aciKotu})");
        float io = izN > 0 ? izOk / (float)izN : 0f, ho = izN > 0 ? hedefOk / (float)izN : 0f;
        Kontrol(izN >= 10 && io >= 0.95f && ho >= 0.95f, $"takip + tanikta mermi izi kadrajda {F(io)}, hedef kadrajda {F(ho)} ({izN} kare; kapi ikisi de >= 0.95; ilk kotu: {izKotu})");
        Kontrol(agIc == 0, $"kamera carpistiricisiz gorunur agin (<= 4 m dekor) 3 cm yakininda / icinde {agIc} kare (kapi 0; ilk: {agIcAd})");
        Kontrol(sicrama == 0, $"kesmeler disinda kare basi sicrama: en cok donus {F(enDon, "F1")} derece (kapi 6), kayma {F(enKay, "F3")} m (takipte mermiye gore 0.10, digerleri 0.15): asan {sicrama} kare (ilk: {sicramaAd})");
    }

    static void Ciz(Camera kam, string ad)
    {
        var eski = kam.targetTexture;
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
        kam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
    }
}
