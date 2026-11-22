using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, duzenleme modu, ses kapali): 22.11 denetim saglik taramasi. -stOut <klasor>
// Sahneler (AnaMenu / Karantina / Sehir): kopuk script, kopuk referans, kayip prefab, pembe / eski shader, bos malzeme / mesh, mikser grubu olmayan ses
// kaynagi, kontrolcusu olmayan animator, Turkce harfi eksik statik TMP font, birden cok AudioListener / EventSystem, GameManager bos alanlari,
// NavMesh: dogma noktasi -> jenerator yolu, kutu noktasi -> oyuncu yolu. Prefablar (Prefab / Resources / sahnelerin kullandiklari), StageData,
// SesKutuphanesi bos klipleri, AudioMixer acik parametreleri, ses ithal ayarlari, animator kontrolculeri, kalite seviyeleri, build sahneleri.
// Satirlar: "HATA ..." kesin sorun, "UYARI ..." supheli, "BILGI ..." sayim. Sonda "BITTI hata=N uyari=M".
public static class SaglikTaramasi
{
    static readonly StringBuilder sb = new StringBuilder();
    static string cikti;
    static int hata, uyari;
    static readonly HashSet<string> tekrar = new HashSet<string>();

    static void Yaz(string s) { sb.AppendLine(s); }
    static void H(string s) { if (tekrar.Add("H" + s)) { hata++; sb.AppendLine("HATA  " + s); } }
    static void U(string s) { if (tekrar.Add("U" + s)) { uyari++; sb.AppendLine("UYARI " + s); } }
    static void B(string s) { sb.AppendLine("BILGI " + s); }
    static void Kaydet() { File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), new UTF8Encoding(false)); }

    static readonly string[] Sahneler = { "Assets/Scenes/AnaMenu.unity", "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" };
    static readonly string TurkceHarfler = "çğıöşüÇĞİÖŞÜ";

    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-stOut");
        cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "E:/ptz_out/saglik";
        Directory.CreateDirectory(cikti);
        try
        {
            Yaz("=== 22.11 SAGLIK TARAMASI");
            BuildSahneleri();
            KaliteSeviyeleri();
            Mikserler();
            SesKutuphanesiTara();
            SesIthalAyarlari();
            AnimatorKontrolculeri();
            StageDataTara();
            var kullanilanPrefablar = new HashSet<string>();
            foreach (var s in Sahneler) { SahneTara(s, kullanilanPrefablar); Kaydet(); }
            PrefablariTara(kullanilanPrefablar);
            Yaz($"BITTI hata={hata} uyari={uyari}");
        }
        catch (Exception e) { Yaz("ISTISNA " + e); Yaz($"BITTI hata={hata} uyari={uyari}"); }
        Kaydet();
        EditorApplication.Exit(0);
    }

    // ---------------------------------------------------------------- proje
    static void BuildSahneleri()
    {
        Yaz("--- build sahneleri");
        var liste = EditorBuildSettings.scenes;
        foreach (var s in liste) B($"build: {s.path} acik={s.enabled} var={File.Exists(s.path)}");
        foreach (var s in Sahneler)
        {
            var b = liste.FirstOrDefault(x => x.path == s);
            if (b == null) H($"build ayarlarinda yok: {s}");
            else if (!b.enabled) H($"build ayarlarinda kapali: {s}");
        }
        foreach (var s in liste) if (s.enabled && !File.Exists(s.path)) H($"build sahnesi dosyasi yok: {s.path}");
        if (liste.Length > 0 && liste[0].path != "Assets/Scenes/AnaMenu.unity") U($"build'de ilk sahne AnaMenu degil: {liste[0].path} (oyun menuden baslamaz)");
    }

    static void KaliteSeviyeleri()
    {
        Yaz("--- kalite seviyeleri");
        var adlar = QualitySettings.names;
        B($"kalite seviyeleri ({adlar.Length}): {string.Join(", ", adlar)}");
        if (adlar.Length != 6) U($"kalite seviyesi sayisi {adlar.Length}: SettingsManager.KaliteAdlari 6 ad bekliyor (farkliysa Ingilizce ad gosterilir)");
    }

    static void Mikserler()
    {
        Yaz("--- ses mikserleri");
        foreach (var guid in AssetDatabase.FindAssets("t:AudioMixer", new[] { "Assets" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(yol);
            if (m == null) continue;
            var so = new SerializedObject(m);
            var ep = so.FindProperty("m_ExposedParameters");
            var adlar = new List<string>();
            if (ep != null && ep.isArray) for (int k = 0; k < ep.arraySize; k++) { var n = ep.GetArrayElementAtIndex(k).FindPropertyRelative("name"); if (n != null) adlar.Add(n.stringValue); }
            B($"mikser {yol}: acik parametreler [{string.Join(", ", adlar)}], gruplar [{string.Join(", ", m.FindMatchingGroups("").Select(g => g.name))}]");
            foreach (var gerek in new[] { "MasterVolume", "MusicVolume", "SFXVolume" })
                if (!adlar.Contains(gerek)) H($"mikser {yol}: SettingsManager'in kullandigi '{gerek}' parametresi acik (exposed) degil: o ses kaydiricisi hicbir sey yapmaz");
        }
    }

    static void SesKutuphanesiTara()
    {
        Yaz("--- ses kutuphanesi");
        var guidler = AssetDatabase.FindAssets("t:SesKutuphanesi");
        if (guidler.Length == 0) { H("SesKutuphanesi varligi bulunamadi"); return; }
        foreach (var guid in guidler)
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadMainAssetAtPath(yol);
            var so = new SerializedObject(obj);
            var sp = so.GetIterator();
            int toplam = 0, bos = 0;
            var bosAlanlar = new List<string>();
            bool gir = true;
            while (sp.NextVisible(gir))
            {
                gir = true;
                if (sp.propertyType == SerializedPropertyType.ObjectReference && sp.type.Contains("AudioClip"))
                {
                    toplam++;
                    if (sp.objectReferenceValue == null) { bos++; bosAlanlar.Add(sp.propertyPath + (sp.objectReferenceInstanceIDValue != 0 ? " (KOPUK)" : "")); }
                }
                if (sp.propertyType == SerializedPropertyType.ObjectReference && sp.type.Contains("AudioMixerGroup") && sp.objectReferenceValue == null)
                    U($"{yol}: mikser grubu alani bos: {sp.propertyPath}");
            }
            B($"{yol}: {toplam} klip alani, {bos} bos");
            foreach (var b in bosAlanlar) U($"{yol}: bos ses klibi alani {b}");
        }
    }

    static void SesIthalAyarlari()
    {
        Yaz("--- ses ithal ayarlari");
        int say = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            if (yol.StartsWith("Assets/_") || yol.Contains("/Editor/")) continue;
            var imp = AssetImporter.GetAtPath(yol) as AudioImporter;
            var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
            if (imp == null || klip == null) continue;
            say++;
            var ay = imp.defaultSampleSettings;
            if (klip.length <= 0.01f) H($"ses klibi bos / sifir uzunlukta: {yol}");
            if (klip.length > 20f && ay.loadType == AudioClipLoadType.DecompressOnLoad) U($"uzun klip ({klip.length:F0} sn) DecompressOnLoad: bellekte acik durur, Streaming / CompressedInMemory daha uygun: {yol}");
            if (klip.length < 0.5f && ay.loadType == AudioClipLoadType.Streaming) U($"kisa klip Streaming: her calista gecikme: {yol}");
        }
        B($"{say} ses klibi tarandi");
    }

    static void AnimatorKontrolculeri()
    {
        Yaz("--- animator kontrolculeri");
        foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/Animasyon" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(yol);
            if (c == null) continue;
            var parametreler = new HashSet<string>(c.parameters.Select(p => p.name));
            foreach (var katman in c.layers) DurumMakinesi(yol, katman.stateMachine, parametreler);
        }
    }

    static void DurumMakinesi(string yol, AnimatorStateMachine sm, HashSet<string> parametreler)
    {
        if (sm == null) return;
        foreach (var cs in sm.states)
        {
            var s = cs.state;
            if (s.motion == null) U($"{yol}: '{s.name}' durumunun klibi yok");
            if (s.motion is BlendTree bt) foreach (var ch in bt.children) if (ch.motion == null) H($"{yol}: '{s.name}' karisim agacinda bos klip");
            if (s.speedParameterActive && !parametreler.Contains(s.speedParameter)) H($"{yol}: '{s.name}' hiz parametresi '{s.speedParameter}' yok");
            if (s.mirrorParameterActive && !parametreler.Contains(s.mirrorParameter)) H($"{yol}: '{s.name}' ayna parametresi '{s.mirrorParameter}' yok");
            foreach (var t in s.transitions)
            {
                if (t.destinationState == null && t.destinationStateMachine == null && !t.isExit) H($"{yol}: '{s.name}' gecisinin hedefi yok");
                foreach (var k in t.conditions) if (!parametreler.Contains(k.parameter)) H($"{yol}: '{s.name}' gecis kosulu parametresi '{k.parameter}' yok");
            }
        }
        foreach (var t in sm.anyStateTransitions) foreach (var k in t.conditions) if (!parametreler.Contains(k.parameter)) H($"{yol}: AnyState gecis kosulu parametresi '{k.parameter}' yok");
        foreach (var alt in sm.stateMachines) DurumMakinesi(yol, alt.stateMachine, parametreler);
    }

    static void StageDataTara()
    {
        Yaz("--- dalga verisi (StageData)");
        foreach (var guid in AssetDatabase.FindAssets("t:StageData", new[] { "Assets/Data" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadMainAssetAtPath(yol);
            if (obj == null) continue;
            var so = new SerializedObject(obj);
            var sp = so.GetIterator();
            bool gir = true;
            while (sp.NextVisible(gir))
            {
                gir = true;
                if (sp.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (sp.objectReferenceValue == null && sp.objectReferenceInstanceIDValue != 0) H($"{yol}: kopuk referans {sp.propertyPath}");
                else if (sp.objectReferenceValue == null && sp.propertyPath.Contains("Array.data")) H($"{yol}: bos dizi elemani {sp.propertyPath}");
            }
            var tot = so.FindProperty("totalEnemyCount");
            var ara = so.FindProperty("spawnInterval");
            B($"{yol}: toplam {(tot != null ? tot.intValue : -1)}, aralik {(ara != null ? ara.floatValue : -1f)}");
            if (ara != null && ara.floatValue <= 0.05f) H($"{yol}: dogum araligi {ara.floatValue}");
        }
    }

    // ---------------------------------------------------------------- sahne
    static void SahneTara(string sahneYolu, HashSet<string> kullanilanPrefablar)
    {
        Yaz($"--- SAHNE {sahneYolu}");
        var sahne = EditorSceneManager.OpenScene(sahneYolu, OpenSceneMode.Single);
        var kokler = sahne.GetRootGameObjects();
        var hepsi = new List<GameObject>();
        foreach (var k in kokler) foreach (var t in k.GetComponentsInChildren<Transform>(true)) hepsi.Add(t.gameObject);
        B($"{hepsi.Count} nesne");
        string ad = Path.GetFileNameWithoutExtension(sahneYolu);
        int kopukScript = 0, kopukRef = 0, sesMiksersiz = 0;
        var miksersizOrnek = new List<string>();
        var eskiShader = new Dictionary<string, int>();
        foreach (var go in hepsi)
        {
            int ks = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (ks > 0) { kopukScript++; if (kopukScript <= 25) H($"{ad}: kopuk script ({ks}) {Yol(go)}"); }
            var durum = PrefabUtility.GetPrefabInstanceStatus(go);
            if (durum == PrefabInstanceStatus.MissingAsset) H($"{ad}: prefab varligi kayip {Yol(go)}");
            var kaynak = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
            if (kaynak != null) { string py = AssetDatabase.GetAssetPath(kaynak); if (!string.IsNullOrEmpty(py)) kullanilanPrefablar.Add(py); }
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                kopukRef += KopukReferanslar(c, ad, go);
                if (c is AudioSource src)
                {
                    if (src.outputAudioMixerGroup == null) { sesMiksersiz++; if (miksersizOrnek.Count < 12) miksersizOrnek.Add(Yol(go) + (src.clip != null ? " [" + src.clip.name + "]" : "")); }
                    if (src.playOnAwake && src.clip == null && go.activeInHierarchy && src.enabled) U($"{ad}: playOnAwake ses kaynaginin klibi yok {Yol(go)}");
                }
                if (c is Animator an && an.runtimeAnimatorController == null && go.activeInHierarchy && an.enabled) U($"{ad}: Animator kontrolcusu yok {Yol(go)}");
                if (c is Renderer r && r.enabled && go.activeInHierarchy) RendererKontrol(r, ad, go, eskiShader);
                if (c is MeshFilter mf && mf.sharedMesh == null && go.GetComponent<MeshRenderer>() != null && go.GetComponent<MeshRenderer>().enabled && go.activeInHierarchy) U($"{ad}: MeshFilter mesh'i bos (gorunmez) {Yol(go)}");
                if (c is TMP_Text tmp) TmpKontrol(tmp, ad, go);
            }
        }
        if (kopukScript > 25) H($"{ad}: toplam {kopukScript} nesnede kopuk script (ilk 25 yazildi)");
        B($"{ad}: kopuk script {kopukScript}, kopuk referans {kopukRef}");
        foreach (var kv in eskiShader) H($"{ad}: URP'de pembe gorunen eski shader '{kv.Key}' kullanan {kv.Value} gorunur renderer");
        if (sesMiksersiz > 0) U($"{ad}: {sesMiksersiz} AudioSource mikser grubuna bagli degil (ses ayar kaydiricilarindan etkilenmez; SesCalar calma aninda baglamiyorsa): {string.Join(" ; ", miksersizOrnek)}");

        var dinleyici = Object.FindObjectsOfType<AudioListener>(false).Where(x => x.enabled).ToArray();
        if (dinleyici.Length != 1) U($"{ad}: aktif AudioListener sayisi {dinleyici.Length} ({string.Join(", ", dinleyici.Select(x => Yol(x.gameObject)))})");
        var es = Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>(false);
        if (es.Length != 1 && ad != "AnaMenu") U($"{ad}: EventSystem sayisi {es.Length}");
        if (ad == "AnaMenu" && es.Length != 1) U($"{ad}: EventSystem sayisi {es.Length}");
        var kameralar = Object.FindObjectsOfType<Camera>(false).Where(x => x.enabled).ToArray();
        B($"{ad}: aktif kamera {kameralar.Length}: {string.Join(", ", kameralar.Select(x => x.name))}");
        var isiklar = Object.FindObjectsOfType<Light>(false).Where(x => x.enabled).ToArray();
        int golgeli = isiklar.Count(l => l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked);
        B($"{ad}: aktif isik {isiklar.Length} (gercek zamanli golgeli {golgeli})");
        if (golgeli > 12) U($"{ad}: {golgeli} gercek zamanli golgeli isik (performans)");

        GameManagerKontrol(ad);
        if (ad != "AnaMenu") NavMeshKontrol(ad);
    }

    static string Yol(GameObject go)
    {
        var s = go.name;
        var t = go.transform.parent;
        int n = 0;
        while (t != null && n < 6) { s = t.name + "/" + s; t = t.parent; n++; }
        return s;
    }

    static int KopukReferanslar(Component c, string ad, GameObject go)
    {
        int say = 0;
        SerializedObject so;
        try { so = new SerializedObject(c); } catch { return 0; }
        var sp = so.GetIterator();
        bool gir = true;
        int guvenlik = 0;
        while (sp.NextVisible(gir) && guvenlik++ < 4000)
        {
            gir = sp.propertyType != SerializedPropertyType.String;
            if (sp.propertyType != SerializedPropertyType.ObjectReference) continue;
            if (sp.objectReferenceValue == null && sp.objectReferenceInstanceIDValue != 0)
            {
                say++;
                H($"{ad}: kopuk referans {Yol(go)} [{c.GetType().Name}.{sp.propertyPath}]");
            }
        }
        return say;
    }

    static readonly string[] EskiShaderOnek = { "Standard", "Legacy Shaders/", "Mobile/", "Nature/", "Particles/Standard", "Particles/Alpha", "Particles/Additive", "Particles/Multiply", "Unlit/" };

    static void RendererKontrol(Renderer r, string ad, GameObject go, Dictionary<string, int> eskiShader)
    {
        var mats = r.sharedMaterials;
        if (mats == null || mats.Length == 0) { if (!(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)) U($"{ad}: malzemesiz renderer {Yol(go)}"); return; }
        for (int k = 0; k < mats.Length; k++)
        {
            var m = mats[k];
            if (m == null)
            {
                // parcacik / cizgi kodla malzeme alabilir
                if (!(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)) H($"{ad}: bos malzeme yuvasi {k} {Yol(go)}");
                continue;
            }
            if (m.shader == null || m.shader.name == "Hidden/InternalErrorShader") { H($"{ad}: shader hatali malzeme '{m.name}' {Yol(go)}"); continue; }
            string sn = m.shader.name;
            if (sn == "Unlit/Texture" || sn == "Unlit/Color" || sn == "Unlit/Transparent" || sn == "Unlit/Transparent Cutout") { Say(eskiShader, sn); continue; }
            if (sn.StartsWith("Unlit/")) continue;
            foreach (var on in EskiShaderOnek) if (on != "Unlit/" && sn.StartsWith(on)) { Say(eskiShader, sn); break; }
        }
    }

    static void Say(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int v); d[k] = v + 1; }

    static readonly Regex Etiket = new Regex("<[^>]*>");

    static void TmpKontrol(TMP_Text tmp, string ad, GameObject go)
    {
        if (tmp.font == null) { H($"{ad}: TMP yazinin fontu yok {Yol(go)}"); return; }
        string metin = Etiket.Replace(tmp.text ?? "", "");
        var f = tmp.font;
        var istenen = new string(metin.Where(ch => !char.IsWhiteSpace(ch) && !char.IsControl(ch)).Distinct().ToArray());
        FontHarfKontrol(f, istenen, $"{ad}: '{Kisa(metin)}' {Yol(go)}");
    }

    static readonly Dictionary<TMP_FontAsset, bool> turkceRaporlandi = new Dictionary<TMP_FontAsset, bool>();

    static void FontHarfKontrol(TMP_FontAsset f, string harfler, string yer)
    {
        bool dinamik = f.atlasPopulationMode == AtlasPopulationMode.Dynamic;
        if (!turkceRaporlandi.ContainsKey(f))
        {
            turkceRaporlandi[f] = true;
            var eksik = TurkceHarfler.Where(ch => !FontVeYedekleriVar(f, ch)).ToArray();
            B($"font '{f.name}': {(dinamik ? "dinamik" : "statik")}, kaynak font {(f.sourceFontFile != null ? f.sourceFontFile.name : "yok")}, Turkce harf eksigi [{new string(eksik)}]");
            if (eksik.Length > 0 && !dinamik) U($"font '{f.name}' statik atlasinda Turkce harf eksik: {new string(eksik)} (yedek fontlarda da yok)");
            if (dinamik && f.sourceFontFile == null) U($"font '{f.name}' dinamik ama kaynak fontu yok: yeni harf eklenemez");
        }
        if (dinamik) return;
        var yok = harfler.Where(ch => !FontVeYedekleriVar(f, ch)).ToArray();
        if (yok.Length > 0) H($"statik font '{f.name}' su harfleri cizemez [{new string(yok)}]: {yer}");
    }

    static bool FontVeYedekleriVar(TMP_FontAsset f, char ch)
    {
        if (f.HasCharacter(ch)) return true;
        if (f.fallbackFontAssetTable != null) foreach (var y in f.fallbackFontAssetTable) if (y != null && (y.HasCharacter(ch) || ((y.atlasPopulationMode != AtlasPopulationMode.Static) && y.sourceFontFile != null))) return true;
        var genel = TMP_Settings.fallbackFontAssets;
        if (genel != null) foreach (var y in genel) if (y != null && (y.HasCharacter(ch) || ((y.atlasPopulationMode != AtlasPopulationMode.Static) && y.sourceFontFile != null))) return true;
        return false;
    }

    static string Kisa(string s) { s = s.Replace("\n", " "); return s.Length > 40 ? s.Substring(0, 40) + "..." : s; }

    static void GameManagerKontrol(string ad)
    {
        var gm = Object.FindObjectOfType<GameManager>(true);
        if (gm == null) { if (ad != "AnaMenu") H($"{ad}: GameManager yok"); return; }
        var so = new SerializedObject(gm);
        var sp = so.GetIterator();
        bool gir = true;
        var bos = new List<string>();
        while (sp.NextVisible(gir))
        {
            gir = sp.propertyType != SerializedPropertyType.String;
            if (sp.propertyType != SerializedPropertyType.ObjectReference) continue;
            if (sp.objectReferenceValue == null) bos.Add(sp.propertyPath);
        }
        B($"{ad}: GameManager bos referans alanlari: {(bos.Count == 0 ? "-" : string.Join(", ", bos))}");
        foreach (var b in bos)
        {
            if (b.Contains("Array.data")) H($"{ad}: GameManager dizisinde bos eleman {b}");
            else if (b == "PausePanel" || b == "SettingsPanel" || b == "HealtBar" || b == "EnemyCounter" || b == "benimCam" || b.StartsWith("Stages") || b.StartsWith("Weapons")) H($"{ad}: GameManager.{b} bos");
        }
        if (gm.Stages == null || gm.Stages.Length == 0) H($"{ad}: GameManager.Stages bos");
        B($"{ad}: dalga {gm.Stages?.Length}, dogma noktasi {gm.EnemySpawnPoint?.Length}, savunmaHasarCarpani {gm.savunmaHasarCarpani}, dogumAralikCarpani {gm.dogumAralikCarpani}");
    }

    static void NavMeshKontrol(string ad)
    {
        var tri = NavMesh.CalculateTriangulation();
        B($"{ad}: NavMesh ucgen {tri.indices.Length / 3}, kose {tri.vertices.Length}");
        if (tri.vertices.Length == 0) { H($"{ad}: NavMesh yok (duzenleme modunda yuklenmedi ya da pisirilmemis)"); return; }
        var gm = Object.FindObjectOfType<GameManager>(true);
        var hedefler = Object.FindObjectsOfType<SavunmaNoktasi>(true);
        var yol = new NavMeshPath();
        var dogmalar = new List<(string ad, Vector3 p)>();
        if (gm != null && gm.EnemySpawnPoint != null) foreach (var d in gm.EnemySpawnPoint) if (d != null) dogmalar.Add((d.name, d.transform.position));
        if (gm != null && gm.bossDogmaNoktasi != null) dogmalar.Add(("BOSS " + gm.bossDogmaNoktasi.name, gm.bossDogmaNoktasi.position));
        foreach (var (dad, p) in dogmalar)
        {
            if (!NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) { H($"{ad}: dogma noktasi NavMesh'e 3 m'den uzak: {dad} {p:F1}"); continue; }
            foreach (var sn in hedefler)
            {
                Bounds gb = sn.GovdeSiniri;
                Vector3 hedef = gb.center;
                if (!NavMesh.SamplePosition(hedef, out NavMeshHit hh, Mathf.Max(4f, gb.extents.magnitude + 3f), NavMesh.AllAreas)) { H($"{ad}: jenerator {sn.name} cevresinde NavMesh yok"); continue; }
                bool ok = NavMesh.CalculatePath(h.position, hh.position, NavMesh.AllAreas, yol);
                float uzunluk = 0f; for (int k = 1; k < yol.corners.Length; k++) uzunluk += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
                if (!ok || yol.status != NavMeshPathStatus.PathComplete) H($"{ad}: {dad} -> {sn.name} yolu {yol.status} (zombi oraya varamaz)");
                else B($"{ad}: {dad} -> {sn.name} {uzunluk:F0} m");
            }
        }
        // kutu noktalari oyuncunun basladigi yerden yurunerek ulasilabilir mi
        var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>(true);
        if (fpc == null) return;
        if (!NavMesh.SamplePosition(fpc.transform.position, out NavMeshHit oh, 4f, NavMesh.AllAreas)) { U($"{ad}: oyuncunun baslangici NavMesh'e uzak, kutu yolu olculmedi"); return; }
        var noktalar = new List<(string, Vector3)>();
        foreach (var mp in Object.FindObjectsOfType<MermiPoint>(true)) foreach (var n in mp.Point) if (n != null) noktalar.Add(("mermi " + n.name, n.transform.position));
        foreach (var gp in Object.FindObjectsOfType<GranatePoint>(true)) foreach (var n in gp.GranateBoxPoint) if (n != null) noktalar.Add(("bomba " + n.name, n.transform.position));
        foreach (var hp in Object.FindObjectsOfType<Health>(true)) foreach (var n in hp.HealBoxPoint) if (n != null) noktalar.Add(("kit " + n.name, n.transform.position));
        int ulasilamaz = 0;
        foreach (var (nad, p) in noktalar)
        {
            if (!NavMesh.SamplePosition(p, out NavMeshHit kh, 2.5f, NavMesh.AllAreas)) { U($"{ad}: kutu noktasi NavMesh'e 2.5 m'den uzak (oyuncu ulasamayabilir): {nad} {p:F1}"); ulasilamaz++; continue; }
            bool ok = NavMesh.CalculatePath(oh.position, kh.position, NavMesh.AllAreas, yol);
            if (!ok || yol.status != NavMeshPathStatus.PathComplete) { U($"{ad}: kutu noktasina yol {yol.status}: {nad} {p:F1}"); ulasilamaz++; }
        }
        B($"{ad}: {noktalar.Count} kutu noktasi, ulasilamayan {ulasilamaz}");
    }

    // ---------------------------------------------------------------- prefablar
    static void PrefablariTara(HashSet<string> kullanilan)
    {
        Yaz("--- PREFABLAR");
        var yollar = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab", "Assets/Resources" })) yollar.Add(AssetDatabase.GUIDToAssetPath(guid));
        foreach (var p in kullanilan) if (p.EndsWith(".prefab")) yollar.Add(p);
        int kopuk = 0;
        var eskiShader = new Dictionary<string, int>();
        int miksersiz = 0;
        var miksersizOrnek = new List<string>();
        foreach (var yol in yollar.OrderBy(x => x))
        {
            var kok = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (kok == null) continue;
            string ad = Path.GetFileNameWithoutExtension(yol);
            foreach (var t in kok.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                int ks = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (ks > 0) { kopuk++; H($"prefab {yol}: kopuk script ({ks}) {Yol(go)}"); }
                foreach (var c in go.GetComponents<Component>())
                {
                    if (c == null || c is Transform) continue;
                    KopukReferanslar(c, "prefab " + ad, go);
                    if (c is AudioSource src && src.outputAudioMixerGroup == null) { miksersiz++; if (miksersizOrnek.Count < 15) miksersizOrnek.Add(ad + "/" + go.name); }
                    if (c is Animator an && an.runtimeAnimatorController == null && an.enabled) U($"prefab {yol}: Animator kontrolcusu yok {Yol(go)}");
                    if (c is Renderer r && r.enabled) RendererKontrol(r, "prefab " + ad, go, eskiShader);
                }
            }
        }
        B($"{yollar.Count} prefab tarandi, kopuk script {kopuk}");
        foreach (var kv in eskiShader) U($"prefablarda URP'de pembe gorunebilecek eski shader '{kv.Key}': {kv.Value} renderer");
        if (miksersiz > 0) U($"prefablarda {miksersiz} AudioSource mikser grubuna bagli degil: {string.Join(" ; ", miksersizOrnek)}");
    }
}
