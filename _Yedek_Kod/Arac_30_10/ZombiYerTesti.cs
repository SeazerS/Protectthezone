using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Gelistirme araci (sadece kopyada): her zombi prefab'ini yan yana dogurup yurutur, sonra oldurur.
// Yururken ayak kemiklerinin, olurken / oldukten sonra govde kemiklerinin zemine gore yuksekligini olcer,
// her zombiyi yandan cizer, ajan / CharacterController / olum klibi ayarlarini dokumler.
// -zyOut <klasor> [-zySahne <yol>] [-zyYuru sn] [-zyOlum sn]
public static class ZombiYerTesti
{
    class Iz
    {
        public Dusman d;
        public string ad;
        public Animator an;
        public Transform kalca, bas;
        public Transform[] ayaklar, govde;
        public readonly List<float> ayak = new List<float>(), kok = new List<float>(), kokNav = new List<float>();
        public float olumMinKemik = 99f, olumMinKalca = 99f, sonKalca, sonBas, sonMin;
        public string olumMinAd = "", sonMinAd = "";
    }

    static string cikti, sahne;
    static int kare, dogum = 60, olum, son, cizimYuru, cizimOlu;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<Iz> izler = new List<Iz>();
    static RenderTexture rt;
    static Texture2D tex;
    static Camera kam;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-zyOut");
        sahne = Arg("-zySahne") ?? "Assets/Scenes/SampleScene.unity";
        float yuru = float.Parse(Arg("-zyYuru") ?? "6", System.Globalization.CultureInfo.InvariantCulture);
        float olumSure = float.Parse(Arg("-zyOlum") ?? "3.8", System.Globalization.CultureInfo.InvariantCulture);
        olum = dogum + Mathf.RoundToInt(yuru * 60f);
        son = olum + Mathf.RoundToInt(olumSure * 60f);
        cizimYuru = dogum + Mathf.RoundToInt(yuru * 0.6f * 60f);
        cizimOlu = olum + Mathf.RoundToInt(Mathf.Min(2.8f, olumSure - 0.3f) * 60f);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) sb.AppendLine($"[{tur}] {m}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine(s);

    // Kemik / noktanin altindaki zemin (zombilerin kendi carpistiricilari ve tetikleyiciler haric).
    static float Zemin(Vector3 p, float yukari = 1.2f)
    {
        var vuruslar = Physics.RaycastAll(p + Vector3.up * yukari, Vector3.down, yukari + 5f, ~0, QueryTriggerInteraction.Ignore);
        float enIyi = float.NaN, enYakin = float.MaxValue;
        foreach (var v in vuruslar)
        {
            if (v.collider.GetComponentInParent<Dusman>() != null) continue;
            if (v.distance < enYakin) { enYakin = v.distance; enIyi = v.point.y; }
        }
        if (float.IsNaN(enIyi))
        {
            yedekSayisi++;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas)) enIyi = h.position.y;
        }
        return enIyi;
    }

    static Transform Kemik(Animator an, HumanBodyBones b, string yedek)
    {
        if (an != null && an.isHuman) { var t = an.GetBoneTransform(b); if (t != null) return t; }
        return an != null ? an.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLower().Contains(yedek)) : null;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 60;
                rt = new RenderTexture(960, 720, 24);
                tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
                kam = new GameObject("ZyKamera").AddComponent<Camera>();
                kam.fieldOfView = 40f;
                kam.enabled = false;
                return;
            }
            if (kare == dogum) Dogur();
            if (kare > dogum && kare < olum && kare % 3 == 0) foreach (var iz in izler) YuruOlc(iz);
            if (kare == cizimYuru) foreach (var iz in izler) Ciz(iz, "yuru");
            if (kare == olum) foreach (var iz in izler) if (iz.d != null) iz.d.Death();
            if (kare > olum && kare < son && kare % 3 == 0) foreach (var iz in izler) OlumOlc(iz);
            if (kare == cizimOlu) foreach (var iz in izler) Ciz(iz, "olu");
            if (kare == son) { Ozet(); Bitir(0); }
        }
        catch (System.Exception e) { L("HATA " + e); Bitir(1); }
    }

    static void Dogur()
    {
        var gm = GameManager.Instance;
        gm.StopAllCoroutines();   // oyunun kendi dogurmasi durur
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);

        var prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p.GetComponent<Dusman>() != null).ToList();
        Vector3 bas = gm.EnemySpawnPoint[0].transform.position;
        Vector3 hedef = gm.EnemyAttackPoint[0].transform.position;
        Vector3 ileri = hedef - bas; ileri.y = 0f; ileri.Normalize();
        Vector3 yan = Vector3.Cross(Vector3.up, ileri);
        L($"sahne {sahne}  dogma {bas.ToString("F1")} hedef {hedef.ToString("F1")}");
        for (int i = 0; i < prefablar.Count; i++)
        {
            var p = prefablar[i];
            Vector3 nokta = bas + ileri * 4f + yan * ((i - (prefablar.Count - 1) * 0.5f) * 3.2f);
            if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 6f, NavMesh.AllAreas)) nokta = h.position;
            var go = Object.Instantiate(p, nokta, Quaternion.LookRotation(ileri));
            var d = go.GetComponent<Dusman>();
            d.DusmanBelirtec(gm.EnemyAttackPoint[0]);
            var an = go.GetComponent<Animator>() ?? go.GetComponentInChildren<Animator>();
            var iz = new Iz { d = d, ad = p.name, an = an };
            iz.kalca = Kemik(an, HumanBodyBones.Hips, "hips");
            iz.bas = Kemik(an, HumanBodyBones.Head, "head");
            iz.ayaklar = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }
                .Select(b => an != null && an.isHuman ? an.GetBoneTransform(b) : null).Where(t => t != null).ToArray();
            iz.govde = new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
                               HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
                               HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                               HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }
                .Select(b => an != null && an.isHuman ? an.GetBoneTransform(b) : null).Where(t => t != null).ToArray();
            if (an != null && !an.isHuman)
            {
                var tumu = go.GetComponentsInChildren<Transform>();
                Transform A(string ad) => tumu.FirstOrDefault(t => t.name == ad);
                iz.ayaklar = new[] { A("Foot.L"), A("Foot.R") }.Where(t => t != null).ToArray();
                iz.govde = new[] { "Hips", "Spine", "Chest", "Neck", "Head", "UpperArm.L", "UpperArm.R", "Forearm.L", "Forearm.R", "Hand.L", "Hand.R",
                                   "Thigh.L", "Thigh.R", "Shin.L", "Shin.R", "Foot.L", "Foot.R" }.Select(A).Where(t => t != null).ToArray();
            }
            if (an != null) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            izler.Add(iz);
            Ayarlar(p, go, an);
        }
    }

    static void Ayarlar(GameObject p, GameObject go, Animator an)
    {
        var ag = p.GetComponent<NavMeshAgent>();
        var cc = p.GetComponent<CharacterController>();
        L($"== {p.name}: olcek {p.transform.localScale.y:F2}" +
          (ag != null ? $" ajan baseOffset {ag.baseOffset:F3} boy {ag.height:F2} yaricap {ag.radius:F2}" : " ajan YOK") +
          (cc != null ? $" CC merkez {cc.center.ToString("F3")} boy {cc.height:F2} yaricap {cc.radius:F2} skin {cc.skinWidth:F3}" : " CC YOK") +
          (an != null ? $" animator rootMotion {an.applyRootMotion} insansi {an.isHuman} avatar {(an.avatar != null ? an.avatar.name : "-")} kontrolcu {(an.runtimeAnimatorController != null ? an.runtimeAnimatorController.name : "-")} anim-obje {AnimationUtility.CalculateTransformPath(an.transform, go.transform)}" : " animator YOK"));
        var ac = an != null ? an.runtimeAnimatorController as AnimatorController : null;
        if (ac == null) return;
        foreach (var katman in ac.layers)
            foreach (var cs in katman.stateMachine.states)
            {
                var klip = cs.state.motion as AnimationClip;
                if (klip == null) continue;
                string yol = AssetDatabase.GetAssetPath(klip);
                var mi = AssetImporter.GetAtPath(yol) as ModelImporter;
                var ayar = mi != null ? mi.clipAnimations.Concat(mi.defaultClipAnimations).FirstOrDefault(c => c.name == klip.name) : null;
                L($"   durum {cs.state.name,-14} klip {klip.name,-22} {Path.GetFileName(yol),-26}" +
                  (ayar != null ? $" Y-bake {ayar.lockRootHeightY} Y-orijinal {ayar.keepOriginalPositionY} ayaktan {ayar.heightFromFeet} Y-ofset {ayar.heightOffset:F3} XZ-bake {ayar.lockRootPositionXZ} don-bake {ayar.lockRootRotation} dongu {ayar.loopTime}" : $" (anim dosyasi, hasRootCurves {klip.hasRootCurves} hasMotionCurves {klip.hasMotionCurves})") +
                  $" apparentSpeed {klip.apparentSpeed:F2} averageSpeed {klip.averageSpeed.ToString("F2")}");
            }
    }

    static void YuruOlc(Iz iz)
    {
        if (iz.d == null || iz.d.OlduMu) return;
        Vector3 kp = iz.d.transform.position;
        float z = Zemin(kp);
        if (float.IsNaN(z)) return;
        iz.kok.Add(kp.y - z);
        if (NavMesh.SamplePosition(kp, out NavMeshHit h, 1f, NavMesh.AllAreas)) iz.kokNav.Add(h.position.y - z);
        if (iz.ayaklar.Length > 0) iz.ayak.Add(iz.ayaklar.Min(t => t.position.y - Zemin(t.position)));
    }

    static void OlumOlc(Iz iz)
    {
        if (iz.d == null || iz.govde.Length == 0) return;
        float minF = 99f; string minAd = "";
        foreach (var t in iz.govde)
        {
            float z = Zemin(t.position, 1.5f);
            if (float.IsNaN(z)) continue;
            float f = t.position.y - z;
            if (f < minF) { minF = f; minAd = t.name; }
        }
        float kalca = iz.kalca.position.y - Zemin(iz.kalca.position, 1.5f);
        if (minF < iz.olumMinKemik) { iz.olumMinKemik = minF; iz.olumMinAd = minAd; }
        iz.olumMinKalca = Mathf.Min(iz.olumMinKalca, kalca);
        iz.sonKalca = kalca;
        iz.sonBas = iz.bas.position.y - Zemin(iz.bas.position, 1.5f);
        iz.sonMin = minF;
        iz.sonMinAd = minAd;
    }

    static string Yuzde(List<float> l, float q)
    {
        if (l.Count == 0) return "-";
        var s = l.OrderBy(x => x).ToList();
        return s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Count - 1)), 0, s.Count - 1)].ToString("F3");
    }

    static int yedekSayisi;

    static void Ozet()
    {
        L("");
        L($"carpistiricisiz zemin (NavMesh yedegi) olcum sayisi: {yedekSayisi}");
        L("YURURKEN (metre, zemine gore): kok = obje konumu, kokNav = NavMesh yuzeyi, ayak = en alttaki ayak/parmak kemigi");
        foreach (var iz in izler)
            L($"  {iz.ad,-30} kok med {Yuzde(iz.kok, 0.5f)}  kokNav med {Yuzde(iz.kokNav, 0.5f)}  ayak min {Yuzde(iz.ayak, 0f)} %10 {Yuzde(iz.ayak, 0.1f)} med {Yuzde(iz.ayak, 0.5f)}  (n {iz.ayak.Count})");
        L("OLURKEN / OLU (metre, her kemigin kendi altindaki zemine gore; eklem merkezi - govde yuzeyi ~0.1 m disarida)");
        foreach (var iz in izler)
            L($"  {iz.ad,-30} en dusuk kemik {iz.olumMinKemik:F3} ({iz.olumMinAd})  kalca min {iz.olumMinKalca:F3}  SON: kalca {iz.sonKalca:F3} bas {iz.sonBas:F3} en dusuk {iz.sonMin:F3} ({iz.sonMinAd})");
    }

    static void Ciz(Iz iz, string ek)
    {
        if (iz.d == null) return;
        // yandan, alcaktan: ayak / govde ile zeminin temasi gorunsun
        float boy = Mathf.Abs(iz.d.transform.lossyScale.y);
        Vector3 merkez = ek == "olu" && iz.kalca != null ? iz.kalca.position : iz.d.transform.position + Vector3.up * 0.45f * boy;
        float mesafe = 3.6f * Mathf.Max(1f, boy * 0.8f);
        // dort yandan engelsiz olani (duvar / direk araya girmesin)
        Vector3 yan = iz.d.transform.right;
        float enIyi = -1f;
        foreach (var y in new[] { iz.d.transform.right, -iz.d.transform.right, iz.d.transform.forward, -iz.d.transform.forward })
        {
            float bos = Physics.Raycast(merkez, y, out RaycastHit h, mesafe + 0.5f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : mesafe + 1f;
            if (bos > enIyi) { enIyi = bos; yan = y; }
        }
        kam.fieldOfView = 30f;
        kam.nearClipPlane = 0.05f;
        Vector3 kp = merkez + yan * mesafe;
        float zemin = Zemin(kp, 1.5f);
        kp.y = Mathf.Max(merkez.y + 0.15f, float.IsNaN(zemin) ? kp.y : zemin + 0.35f);
        kam.transform.position = kp;
        kam.transform.rotation = Quaternion.LookRotation(merkez - kam.transform.position);
        kam.targetTexture = rt;
        kam.Render();
        kam.targetTexture = null;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{ek}_{iz.ad.Split(' ')[0]}.png"), tex.EncodeToPNG());
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
