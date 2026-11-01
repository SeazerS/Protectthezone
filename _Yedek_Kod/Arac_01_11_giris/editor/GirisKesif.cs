using System;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): giris sahnesi icin harita kesfi. -gkSahne <yol> -gkOut <klasor>
public static class GirisKesif
{
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s = "") { sb.AppendLine(s); }
    static string V(Vector3 v) => $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
    static string Yol(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    public static void Run()
    {
        string sahne = Arg("-gkSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        string cikti = Arg("-gkOut") ?? "X:/giris";
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            Kesfet();
        }
        catch (Exception e) { L("HATA " + e); }
        File.WriteAllText(Path.Combine(cikti, "kesif_" + Path.GetFileNameWithoutExtension(sahne) + ".txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    static void Kesfet()
    {
        var gm = Object.FindObjectOfType<GameManager>();
        L("== GameManager == " + (gm != null ? Yol(gm.transform) : "YOK"));
        if (gm == null) return;

        L("-- EnemySpawnPoint (" + gm.EnemySpawnPoint.Length + ")");
        foreach (var o in gm.EnemySpawnPoint)
        {
            var dn = o.GetComponent<DogmaNoktasi>();
            L($"  {Yol(o.transform)} {V(o.transform.position)} azamiBoy={(dn != null ? dn.azamiBoy.ToString("F2") : "-")}");
        }
        L("-- EnemyAttackPoint (" + gm.EnemyAttackPoint.Length + ")");
        foreach (var o in gm.EnemyAttackPoint)
        {
            var bc = o.GetComponent<BoxCollider>();
            var sn = o.GetComponentInParent<SavunmaNoktasi>();
            L($"  {Yol(o.transform)} {V(o.transform.position)} tag={o.tag} box={(bc != null ? V(bc.size) + " lossy=" + V(o.transform.lossyScale) : "-")} savunma={(sn != null ? Yol(sn.transform) : "-")}");
        }

        L("-- SavunmaNoktasi");
        foreach (var s in Object.FindObjectsOfType<SavunmaNoktasi>())
        {
            Bounds b = s.GovdeSiniri;
            L($"  {Yol(s.transform)} pos={V(s.transform.position)} govde={(s.govde != null ? Yol(s.govde.transform) : "-")} carp={(s.govdeCarpistirici != null ? s.govdeCarpistirici.GetType().Name + " " + Yol(s.govdeCarpistirici.transform) : "-")} sinir merkez={V(b.center)} boyut={V(b.size)} ad={s.ad}");
        }

        L("-- Stages");
        for (int i = 0; i < gm.Stages.Length; i++)
        {
            var st = gm.Stages[i];
            string turler = st.turler != null ? string.Join(", ", st.turler.Where(t => t != null && t.prefab != null).Select(t => t.prefab.name + "x" + t.adet)) : "-";
            L($"  [{i}] {st.name} adi='{st.asamaAdi}' aralik={st.spawnInterval} boss={(st.bossPrefab != null ? st.bossPrefab.name : "-")} | {turler}");
        }

        L();
        L("== Kamera / oyuncu ==");
        var cam = Camera.main;
        if (cam != null)
        {
            L($"MainCamera: {Yol(cam.transform)} pos={V(cam.transform.position)} euler={V(cam.transform.eulerAngles)} fov={cam.fieldOfView:F1} physical={cam.usePhysicalProperties} focal={cam.focalLength:F1} sensor=({cam.sensorSize.x:F1},{cam.sensorSize.y:F1}) near={cam.nearClipPlane} far={cam.farClipPlane} mask={cam.cullingMask} depth={cam.depth}");
            foreach (var c in cam.GetComponents<Component>()) L("   bilesen: " + (c != null ? c.GetType().Name : "null"));
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null) L($"   brain: enabled={brain.enabled} blend={brain.m_DefaultBlend.m_Style}/{brain.m_DefaultBlend.m_Time} update={brain.m_UpdateMethod}");
            var rend = cam.GetComponentsInChildren<Renderer>(true);
            L($"   cocuk renderer: {rend.Length}  (katmanlar: {string.Join(",", rend.Select(r => r.gameObject.layer).Distinct())})");
            foreach (Transform ch in cam.transform) L($"   cocuk: {ch.name} active={ch.gameObject.activeSelf} pos={V(ch.localPosition)} renderer={ch.GetComponentsInChildren<Renderer>(true).Length}");
        }
        var vcam = Object.FindObjectOfType<CinemachineVirtualCamera>();
        if (vcam != null)
        {
            L($"VCam: {Yol(vcam.transform)} pos={V(vcam.transform.position)} fov={vcam.m_Lens.FieldOfView} sensor={vcam.m_Lens.SensorSize} physical={vcam.m_Lens.ModeOverride} follow={(vcam.Follow != null ? Yol(vcam.Follow) : "-")} priority={vcam.Priority}");
            var gur = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            if (gur != null) L($"   gurultu: genlik={gur.m_AmplitudeGain} frekans={gur.m_FrequencyGain}");
        }
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        if (fpc != null)
        {
            var cc = fpc.GetComponent<CharacterController>();
            L($"Oyuncu: {Yol(fpc.transform)} pos={V(fpc.transform.position)} euler={V(fpc.transform.eulerAngles)} cc h={cc.height} r={cc.radius} center={V(cc.center)}");
            if (fpc.CinemachineCameraTarget != null) L($"   kamera hedefi: {Yol(fpc.CinemachineCameraTarget.transform)} pos={V(fpc.CinemachineCameraTarget.transform.position)} euler={V(fpc.CinemachineCameraTarget.transform.eulerAngles)}");
            var rr = fpc.GetComponentsInChildren<Renderer>(true);
            L($"   oyuncu cocuk renderer: {rr.Length} {string.Join(", ", rr.Select(r => r.name + (r.enabled ? "" : "(kapali)")))}");
            var mr = fpc.GetComponent<Renderer>();
            L($"   oyuncu kok renderer: {(mr != null ? mr.name + " enabled=" + mr.enabled : "yok")}");
        }

        L();
        L("== Canvas ==");
        foreach (var c in Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas))
            L($"  {Yol(c.transform)} mod={c.renderMode} sira={c.sortingOrder} aktif={c.gameObject.activeSelf} altIcerik={c.transform.childCount}");

        L();
        L("== Isik / atmosfer ==");
        foreach (var l in Object.FindObjectsOfType<Light>().Where(l => l.type == LightType.Directional))
            L($"  directional {Yol(l.transform)} euler={V(l.transform.eulerAngles)} renk={l.color} guc={l.intensity} golge={l.shadows}");
        int nokta = Object.FindObjectsOfType<Light>().Count(l => l.type != LightType.Directional);
        L($"  diger isik sayisi: {nokta}");
        L($"  fog={RenderSettings.fog} mod={RenderSettings.fogMode} yog={RenderSettings.fogDensity} renk={RenderSettings.fogColor} ambient={RenderSettings.ambientMode}/{RenderSettings.ambientLight} skybox={(RenderSettings.skybox != null ? RenderSettings.skybox.name : "-")}");
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg != null) L($"  GeceGunduz: baslangicSaati={gg.baslangicSaati} gununSuresi={gg.gununSuresi} gunDogumu={gg.gunDogumu} gunBatimi={gg.gunBatimi}");
        foreach (var v in Object.FindObjectsOfType<Volume>())
        {
            L($"  Volume {Yol(v.transform)} global={v.isGlobal} oncelik={v.priority} agirlik={v.weight} profil={(v.sharedProfile != null ? v.sharedProfile.name : "-")}");
            if (v.sharedProfile != null) foreach (var c in v.sharedProfile.components) L($"      {c.GetType().Name} aktif={c.active}");
        }

        L();
        L("== NavMesh yollari (her dogma noktasi -> ilk saldiri noktasi) ==");
        var hedef = gm.EnemyAttackPoint[0].transform.position;
        foreach (var sp in gm.EnemySpawnPoint)
        {
            var p = new NavMeshPath();
            Vector3 bas = sp.transform.position;
            if (NavMesh.SamplePosition(bas, out NavMeshHit h0, 3f, NavMesh.AllAreas)) bas = h0.position;
            Vector3 son = hedef;
            if (NavMesh.SamplePosition(hedef, out NavMeshHit h1, 5f, NavMesh.AllAreas)) son = h1.position;
            bool ok = NavMesh.CalculatePath(bas, son, NavMesh.AllAreas, p);
            float uz = 0f;
            for (int i = 1; i < p.corners.Length; i++) uz += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            L($"  {sp.name}: ok={ok} durum={p.status} uzunluk={uz:F1} dogrudan={Vector3.Distance(bas, son):F1} kose={p.corners.Length}  " + string.Join(" > ", p.corners.Select(c => $"({c.x:F0},{c.z:F0})")));
        }

        L();
        L("== Zombi prefablari ==");
        var prefablar = gm.Stages.SelectMany(s => (s.turler ?? new StageData.TurSayisi[0]).Select(t => t.prefab).Concat(new[] { s.bossPrefab })).Where(p => p != null).Distinct();
        foreach (var pf in prefablar)
        {
            var ag = pf.GetComponent<NavMeshAgent>();
            var an = pf.GetComponent<Animator>();
            var cc = pf.GetComponent<CharacterController>();
            L($"  {pf.name}: olcek={V(pf.transform.localScale)} ajan hiz={(ag != null ? ag.speed.ToString("F2") : "-")} r={(ag != null ? ag.radius.ToString("F2") : "-")} h={(ag != null ? ag.height.ToString("F2") : "-")} cc h={(cc != null ? cc.height.ToString("F2") : "-")} insansi={(an != null && an.avatar != null ? an.avatar.isHuman.ToString() : "-")} denetleyici={(an != null && an.runtimeAnimatorController != null ? an.runtimeAnimatorController.name : "-")}");
            L("      bilesenler: " + string.Join(", ", pf.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "null")));
            if (an != null) L("      parametreler: " + string.Join(", ", an.parameters.Select(p => p.name + ":" + p.type)));
            var ctrl = an != null ? an.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
            if (ctrl != null && ctrl.layers.Length > 0)
            {
                var sm = ctrl.layers[0].stateMachine;
                L("      durumlar: " + string.Join(", ", sm.states.Select(s => s.state.name + (sm.defaultState == s.state ? "*" : "") + "[" + (s.state.motion != null ? s.state.motion.name : "-") + "]")));
            }
        }
    }
}
