using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

// enes_baba boss zombisini sifirdan kurar: FBX import ayarlari, URP
// malzemeleri + uretilmis dokular, Animator Controller, prefab ve Stage_5'e
// boss olarak atama. Model degisirse (BlenderKaynak/enes_baba.py yeniden
// calistirilirsa) menuden tekrar calistirmak yeter: Oyun > enes_baba > Kur
//
// Komut satirindan: Unity -batchmode -projectPath . -executeMethod EnesBabaKurulum.BatchKur
public static class EnesBabaKurulum
{
    const string Klasor = "Assets/Character/EnesBaba";
    const string FbxYolu = Klasor + "/enes_baba.fbx";
    const string MalzemeKlasoru = Klasor + "/Materials";
    const string DokuKlasoru = Klasor + "/Textures";
    const string ControllerYolu = "Assets/Animasyon/EnesBaba/EnesBaba.controller";
    const string PrefabYolu = "Assets/Prefab/Zombies/enes_baba.prefab";
    const string ReferansZombi = "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab";
    const string CiglikSesi = "Assets/Audio/Enemy/Scream.mp3";
    const string BossAsamasi = "Assets/Data/Stage_5.asset";

    [MenuItem("Oyun/enes_baba/Kur")]
    public static void Kur()
    {
        AssetDatabase.Refresh();
        KlasorHazirla(MalzemeKlasoru);
        KlasorHazirla(DokuKlasoru);
        KlasorHazirla(Path.GetDirectoryName(ControllerYolu).Replace('\\', '/'));

        var malzemeler = MalzemeleriOlustur();
        ModeliAyarla(malzemeler);
        AnimatorController controller = ControllerOlustur();
        GameObject prefab = PrefabOlustur(controller);
        AsamayaAta(prefab);

        AssetDatabase.SaveAssets();
        Debug.Log("[enes_baba] Kurulum tamam: " + PrefabYolu);
    }

    public static void BatchKur()
    {
        try
        {
            Kur();
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // ------------------------------------------------------------ malzemeler
    // Blender tum karakter icin TEK bir UV'ye uc doku pisiriyor (Renk / Normal /
    // AO: damarlar, morluklar, pas, cizikler, kenar asinmasi, girinti kirleri).
    // Her malzeme ayni dokulari kullanir; farki metaliklik/puruzsuzluk/isima.

    const string RenkDokusu = DokuKlasoru + "/enes_baba_Renk.png";
    const string NormalDokusu = DokuKlasoru + "/enes_baba_Normal.png";
    const string AODokusu = DokuKlasoru + "/enes_baba_AO.png";
    // R = metaliklik, A = puruzsuzluk (Blender'da piksel piksel pisirildi:
    // pasli yerler mat, cizikler parlak, yara islak...)
    const string MetalDokusu = DokuKlasoru + "/enes_baba_MetalPuruz.png";

    static System.Collections.Generic.Dictionary<string, Material> MalzemeleriOlustur()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Texture2D renk = DokuAyarla(RenkDokusu, TextureImporterType.Default, true);
        Texture2D normal = DokuAyarla(NormalDokusu, TextureImporterType.NormalMap, false);
        Texture2D ao = DokuAyarla(AODokusu, TextureImporterType.Default, false);
        Texture2D metal = DokuAyarla(MetalDokusu, TextureImporterType.Default, false);

        var sonuc = new System.Collections.Generic.Dictionary<string, Material>();
        // Metaliklik ve puruzsuzluk artik dokudan; burada sadece isima ve iki tarafli cizim farkli.
        foreach (string ad in new[] { "EB_Deri", "EB_Kemer", "EB_Metal", "EB_Pas", "EB_Dis", "EB_Zincir", "EB_Yara", "EB_Iplik" })
        {
            sonuc[ad] = Malzeme(lit, ad, null, false, renk, normal, ao, metal);
        }
        sonuc["EB_Kumas"] = Malzeme(lit, "EB_Kumas", null, true, renk, normal, ao, metal);
        sonuc["EB_Goz"] = Malzeme(lit, "EB_Goz", new Color(4f, 1.5f, 0.1f), false, renk, normal, ao, metal);

        // Onceki surumun gurultu dokulari artik kullanilmiyor.
        foreach (string eski in new[] { "EB_Deri", "EB_Kemer", "EB_Metal", "EB_Pas", "EB_Kumas" })
        {
            string yol = DokuKlasoru + "/" + eski + ".png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(yol) != null) AssetDatabase.DeleteAsset(yol);
        }
        return sonuc;
    }

    static Texture2D DokuAyarla(string yol, TextureImporterType tur, bool srgb)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
        if (imp == null) throw new System.Exception("Doku bulunamadi: " + yol + " (once BlenderKaynak/enes_baba.py calistirilmali)");
        imp.textureType = tur;
        imp.sRGBTexture = srgb;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = false;
        imp.maxTextureSize = 2048;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Malzeme(Shader shader, string ad, Color? isima, bool ikiTarafli,
                            Texture2D renk, Texture2D normal, Texture2D ao, Texture2D metalPuruz)
    {
        string yol = MalzemeKlasoru + "/" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, yol);
        }
        m.shader = shader;

        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_Color", Color.white);
        m.SetTexture("_BaseMap", renk);
        m.SetTexture("_MainTex", renk);
        // URP: metallic haritasi varken _Smoothness dokunun alfasini olcekler (1 = aynen).
        m.SetTexture("_MetallicGlossMap", metalPuruz);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_SmoothnessTextureChannel", 0f); // 0 = metallic haritasinin alfasi
        m.SetFloat("_Metallic", 1f);
        m.SetFloat("_Smoothness", 1f);
        m.SetFloat("_Glossiness", 1f);

        m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");

        m.SetTexture("_OcclusionMap", ao);
        m.SetFloat("_OcclusionStrength", 1f);
        m.EnableKeyword("_OCCLUSIONMAP");

        // Yirtik pestamal tek kat - arkadan da gorunsun.
        m.SetFloat("_Cull", ikiTarafli ? 0f : 2f);
        m.doubleSidedGI = ikiTarafli;

        if (isima.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", isima.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }


    // ------------------------------------------------------------ model

    // Klip adi -> (dongu mu, Animation Event'ler: fonksiyon @ normalize zaman)
    static readonly (string ad, bool dongu, (string fn, float zaman)[] olaylar)[] KlipTanimlari =
    {
        // Ayak basislari: dongunun basi (sol) ve ortasi (sag) - BossZombi.AdimAt.
        ("Walk", true, new[] { ("AdimAt", 0.02f), ("AdimAt", 0.52f) }),
        ("Run", true, new[] { ("AdimAt", 0.02f), ("AdimAt", 0.52f) }),
        // Kukreme bitince CiglikliKosucu kosuya gecirir.
        ("Roar", false, new[] { ("CiglikBitti", 0.97f) }),
        // Blender'da kare 22 / 84: yumruklar yere carpiyor.
        ("Intro", false, new[] { ("YereVur", 21f / 83f) }),
        // Blender'da kare 22 / 49: yumruklarin yere indigi an.
        ("Attack", true, new[] { ("SaldiriVurusu", 21f / 48f) }),
        ("Flinch", false, new (string, float)[0]),
        // Blender'da kare 40 / 66: govde yere carpiyor.
        ("Death", false, new[] { ("Dusus", 39f / 65f) }),
    };

    static void ModeliAyarla(System.Collections.Generic.Dictionary<string, Material> malzemeler)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxYolu);
        if (imp == null) throw new System.Exception("FBX bulunamadi: " + FbxYolu + " (once BlenderKaynak/enes_baba.py calistirilmali)");

        imp.globalScale = 1f;
        // Eksen donusumu Blender'da (bake_space_transform) veriye isleniyor;
        // burada ikinci kez cevrilmesin.
        imp.bakeAxisConversion = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = true;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        foreach (var cift in malzemeler)
        {
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), cift.Key), cift.Value);
        }
        // Eksen ayari degisince take listesi yeniden okunmali.
        imp.SaveAndReimport();

        var klipler = imp.defaultClipAnimations.ToList();
        var sonuc = new System.Collections.Generic.List<ModelImporterClipAnimation>();
        foreach (var k in klipler)
        {
            var tanim = KlipTanimlari.FirstOrDefault(t => KlipTuru(k.takeName) == t.ad);
            if (tanim.ad == null) continue;
            k.name = tanim.ad;
            k.loopTime = tanim.dongu;
            k.loopPose = tanim.dongu;
            k.lockRootRotation = true;
            k.keepOriginalOrientation = true;
            k.keepOriginalPositionY = true;
            k.keepOriginalPositionXZ = true;
            k.events = tanim.olaylar.Select(o => new AnimationEvent { functionName = o.fn, time = o.zaman }).ToArray();
            sonuc.Add(k);
        }
        foreach (var t in KlipTanimlari)
        {
            if (!sonuc.Any(k => k.name == t.ad)) Debug.LogWarning("[enes_baba] FBX'te klip yok: " + t.ad);
        }
        imp.clipAnimations = sonuc.ToArray();
        imp.SaveAndReimport();
    }

    static string KlipTuru(string takeAdi)
    {
        // Take adi "Iskelet|Walk" gibi geliyor.
        string son = takeAdi.Contains("|") ? takeAdi.Substring(takeAdi.LastIndexOf('|') + 1) : takeAdi;
        return KlipTanimlari.Any(t => t.ad == son) ? son : null;
    }

    static AnimationClip Klip(string ad)
    {
        return AssetDatabase.LoadAllAssetsAtPath(FbxYolu).OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == ad);
    }

    // ------------------------------------------------------------ animator

    const string MaskeYolu = "Assets/Animasyon/EnesBaba/EnesBaba_UstGovde.mask";

    static AnimatorController ControllerOlustur()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerYolu) != null)
            AssetDatabase.DeleteAsset(ControllerYolu);
        if (AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskeYolu) != null)
            AssetDatabase.DeleteAsset(MaskeYolu);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerYolu);
        ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);  // Dusman.Death()
        ctrl.AddParameter("Ciglik", AnimatorControllerParameterType.Trigger); // CiglikliKosucu (ofke)
        ctrl.AddParameter("Kos", AnimatorControllerParameterType.Bool);       // CiglikliKosucu.kosmaBoolu
        ctrl.AddParameter("Saldiri", AnimatorControllerParameterType.Bool);   // Dusman.saldiriBoolu
        ctrl.AddParameter("Giris", AnimatorControllerParameterType.Trigger);  // BossZombi
        ctrl.AddParameter("Darbe", AnimatorControllerParameterType.Trigger);  // BossZombi

        // --- Taban katman: tum vucut
        var sm = ctrl.layers[0].stateMachine;
        var yurume = Durum(sm, "Walk", 300, 0);
        var kosu = Durum(sm, "Run", 300, 140);
        var kukreme = Durum(sm, "Roar", 580, 70);
        var giris = Durum(sm, "Intro", 40, -110);
        var saldiri = Durum(sm, "Attack", 40, 140);
        var olum = Durum(sm, "Death", 580, -110);
        sm.defaultState = yurume;

        Gecis(yurume, kosu, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Kos");
        Gecis(kosu, yurume, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Kos");

        Gecis(yurume, kukreme, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Ciglik");
        Gecis(kosu, kukreme, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Ciglik");
        Gecis(saldiri, kukreme, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Ciglik");
        Gecis(kukreme, yurume, 0.2f, 0.95f); // Kos acildiysa Walk -> Run hemen gecer

        Gecis(yurume, saldiri, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Saldiri");
        Gecis(kosu, saldiri, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Saldiri");

        var g = sm.AddAnyStateTransition(giris);
        g.AddCondition(AnimatorConditionMode.If, 0, "Giris");
        g.hasExitTime = false;
        g.duration = 0.1f;
        g.canTransitionToSelf = false;
        Gecis(giris, yurume, 0.25f, 0.92f);

        var o = sm.AddAnyStateTransition(olum);
        o.AddCondition(AnimatorConditionMode.If, 0, "Death");
        o.hasExitTime = false;
        o.duration = 0.1f;
        o.canTransitionToSelf = false;

        // --- Ust govde katmani: darbe tepkisi bacaklar yururken oynasin
        var maske = new AvatarMask();
        maske.AddTransformPath(AssetDatabase.LoadAssetAtPath<GameObject>(FbxYolu).transform, true);
        for (int i = 0; i < maske.transformCount; i++)
        {
            maske.SetTransformActive(i, maske.GetTransformPath(i).Contains("/Spine"));
        }
        AssetDatabase.CreateAsset(maske, MaskeYolu);

        var ustSm = new AnimatorStateMachine { name = "UstGovde", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(ustSm, ctrl);
        // Write Defaults KAPALI: bos durumdayken katman taban animasyona dokunmasin.
        var bos = ustSm.AddState("Bos", new Vector3(300, 0));
        bos.writeDefaultValues = false;
        var darbe = ustSm.AddState("Darbe", new Vector3(300, 120));
        darbe.motion = Klip("Flinch");
        darbe.writeDefaultValues = false;
        ustSm.defaultState = bos;
        Gecis(bos, darbe, 0.06f).AddCondition(AnimatorConditionMode.If, 0, "Darbe");
        Gecis(darbe, bos, 0.2f, 0.8f);

        ctrl.AddLayer(new AnimatorControllerLayer
        {
            name = "UstGovde",
            stateMachine = ustSm,
            avatarMask = maske,
            blendingMode = AnimatorLayerBlendingMode.Override,
            defaultWeight = 1f,
        });

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static AnimatorState Durum(AnimatorStateMachine sm, string ad, float x, float y)
    {
        var d = sm.AddState(ad, new Vector3(x, y));
        d.motion = Klip(ad);
        return d;
    }

    // cikisZamani < 0: kosula bagli, aninda gecis. Aksi halde klibin o noktasinda kendiliginden.
    static AnimatorStateTransition Gecis(AnimatorState a, AnimatorState b, float sure, float cikisZamani = -1f)
    {
        var t = a.AddTransition(b);
        t.duration = sure;
        t.hasExitTime = cikisZamani >= 0f;
        if (t.hasExitTime) t.exitTime = cikisZamani;
        return t;
    }

    // ------------------------------------------------------------ prefab

    static GameObject PrefabOlustur(AnimatorController controller)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxYolu);
        GameObject referans = AssetDatabase.LoadAssetAtPath<GameObject>(ReferansZombi);

        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        PrefabUtility.UnpackPrefabInstance(boss, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        boss.name = "enes_baba";
        boss.tag = "Dusman";
        boss.transform.position = Vector3.zero;

        YonVeBoyutKontrol(boss);

        Animator animator = boss.GetComponent<Animator>();
        if (animator == null) animator = boss.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        foreach (var r in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.updateWhenOffscreen = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // Diger zombilerle ayni bilesen dizilimi (ses mikser grubu vb. referanstan).
        Dusman dusman = Kopyala<Dusman>(referans, boss);
        dusman.heal = 6000f;          // Hulk 2000; AK47 ~300, sniper ~60 isabet
        // Savunmaya ulasinca olmuyor, orada durup yumrukluyor: her vurus %6
        // (1.6 sn'de bir, ofkeliyken daha sik) - durdurulmazsa ~25 sn'de savunma duser.
        dusman.hedefteSaldirir = true;
        dusman.saldiriBoolu = "Saldiri";
        dusman.dusmanPower = 0.06f;
        dusman.minHizCarpani = 0.95f;
        dusman.maxHizCarpani = 1.05f;
        dusman.hedefRastgeleYaricap = 0.3f;
        dusman.bombaHasari = 600f;    // bomba tek seferde oldurmez

        Kopyala<AudioManager>(referans, boss);

        Rigidbody rb = Kopyala<Rigidbody>(referans, boss);
        rb.isKinematic = true;

        CharacterController cc = Kopyala<CharacterController>(referans, boss);
        cc.height = 2.6f;
        cc.radius = 0.6f;
        cc.center = new Vector3(0f, 1.3f, 0f);
        cc.stepOffset = 0.4f;

        NavMeshAgent ajan = Kopyala<NavMeshAgent>(referans, boss);
        ajan.speed = 1.3f;            // yurume dongusunun adim uzunluguna gore (kayma olmasin)
        ajan.radius = 0.7f;
        ajan.height = 2.7f;
        ajan.baseOffset = 0f;
        ajan.angularSpeed = 90f;
        ajan.avoidancePriority = 30;  // diger zombiler ondan kacsin

        // 1. AudioSource: olum sesi (AudioManager GetComponent ile ilkini alir).
        AudioSource referansSes = referans.GetComponent<AudioSource>();
        AudioSource olumSesi = boss.AddComponent<AudioSource>();
        if (referansSes != null) EditorUtility.CopySerialized(referansSes, olumSesi);
        olumSesi.pitch = 0.7f;        // daha kalin, dev sesi
        olumSesi.maxDistance = 35f;

        AudioSource kukremeSesi = boss.AddComponent<AudioSource>();
        if (referansSes != null) EditorUtility.CopySerialized(referansSes, kukremeSesi);
        kukremeSesi.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CiglikSesi);
        kukremeSesi.pitch = 0.6f;
        kukremeSesi.volume = 1f;
        kukremeSesi.maxDistance = 45f;
        kukremeSesi.playOnAwake = false;

        // Can yariya inince: kukreme (zarar gormez) -> ayri kosu klibiyle 2x hiz.
        // (Kosu klibinin adim uzunlugu ~2.6 m/sn'ye gore yapildi: 1.3 x 2.)
        CiglikliKosucu ofke = boss.AddComponent<CiglikliKosucu>();
        ofke.esikYuzde = 0.5f;
        ofke.kosmaHizCarpani = 2f;
        ofke.kosmaBoolu = "Kos";
        ofke.ciglikSesi = kukremeSesi;
        ofke.ciglikTetikleyici = "Ciglik";
        ofke.azamiCiglikSuresi = 3f;

        BossZombi bossBileseni = boss.AddComponent<BossZombi>();
        bossBileseni.bossAdi = "CELLAT";   // oyunda gorunen ad (prefab / dosya adi enes_baba kaldi); kaynak: DengeKurulum.BossAdi
        bossBileseni.girisTetikleyici = "Giris";
        bossBileseni.girisSuresi = 2.8f;   // Intro klibi 84 kare / 30 fps
        bossBileseni.darbeTetikleyici = "Darbe";
        bossBileseni.darbeEsigi = 350f;

        // Agirlik hissi: 3B efekt sesi + koddan uretilmis kalin ayak/darbe sesleri + toz
        AudioSource efekt = boss.AddComponent<AudioSource>();
        if (referansSes != null) EditorUtility.CopySerialized(referansSes, efekt);
        efekt.clip = null;
        efekt.playOnAwake = false;
        efekt.loop = false;
        efekt.spatialBlend = 1f;
        efekt.rolloffMode = AudioRolloffMode.Linear;
        efekt.minDistance = 4f;
        efekt.maxDistance = 55f;
        bossBileseni.efektSesi = efekt;
        bossBileseni.adimKlibi = SesUret("enes_baba_adim", 0.5f, 52f, 0.55f, 8f, 0f);
        bossBileseni.darbeKlibi = SesUret("enes_baba_darbe", 1.2f, 40f, 0.9f, 4.5f, 0.18f);
        bossBileseni.toz = TozOlustur(boss.transform);

        // Pestamal, zincir ve kafatasi sallansin.
        SarkacKemikler sarkac = boss.AddComponent<SarkacKemikler>();
        Transform Bul(string ad) => boss.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == ad);
        sarkac.zincirler = new[]
        {
            new SarkacKemikler.Zincir { kok = Bul("Pestamal.On.1"), sertlik = 0.10f, sonum = 0.18f, yercekimi = 3f, azamiAci = 55f },
            new SarkacKemikler.Zincir { kok = Bul("Pestamal.Arka.1"), sertlik = 0.10f, sonum = 0.18f, yercekimi = 3f, azamiAci = 55f },
            new SarkacKemikler.Zincir { kok = Bul("Zincir.1"), sertlik = 0.06f, sonum = 0.10f, yercekimi = 6f, azamiAci = 60f },
            new SarkacKemikler.Zincir { kok = Bul("Kafatasi"), sertlik = 0.06f, sonum = 0.10f, yercekimi = 5f, azamiAci = 70f },
        }.Where(z => z.kok != null).ToArray();
        if (sarkac.zincirler.Length < 4) Debug.LogWarning("[enes_baba] bazi sarkac kemikleri bulunamadi: " + sarkac.zincirler.Length + "/4");

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(boss, PrefabYolu);
        Object.DestroyImmediate(boss);
        return prefab;
    }

    // ------------------------------------------------------------ ses + toz

    const string SesKlasoru = Klasor + "/Sesler";

    // Kalin, yere yayilan bir "gumm": perdesi dusen alcak sinus + kisa gurultu
    // patlamasi (+ istege bagli metal cinlamasi). 16-bit mono WAV olarak kaydedilir.
    static AudioClip SesUret(string ad, float sure, float frekans, float gurultu, float sonme, float metal)
    {
        KlasorHazirla(SesKlasoru);
        const int ornekHizi = 44100;
        int n = (int)(ornekHizi * sure);
        var veri = new short[n];
        var rnd = new System.Random(ad.GetHashCode());
        float faz = 0f, alcakGecis = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)ornekHizi;
            float f = frekans * (1.6f - 0.8f * Mathf.Clamp01(t / 0.25f));   // perde iner
            faz += 2f * Mathf.PI * f / ornekHizi;
            float govde = Mathf.Sin(faz) * Mathf.Exp(-t * sonme);
            alcakGecis += ((float)rnd.NextDouble() * 2f - 1f - alcakGecis) * 0.08f; // bogulmus gurultu
            float carpma = alcakGecis * gurultu * Mathf.Exp(-t * 22f) * 3f;
            float cinlama = metal * Mathf.Sin(2f * Mathf.PI * 760f * t) * Mathf.Sin(2f * Mathf.PI * 1130f * t) * Mathf.Exp(-t * 9f);
            float s = Mathf.Clamp(govde * 0.9f + carpma + cinlama, -1f, 1f) * Mathf.Clamp01(t / 0.003f);
            veri[i] = (short)(s * 30000);
        }

        string yol = SesKlasoru + "/" + ad + ".wav";
        using (var fs = new FileStream(yol, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + n * 2);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(ornekHizi); w.Write(ornekHizi * 2); w.Write((short)2); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(n * 2);
            foreach (short v in veri) w.Write(v);
        }
        AssetDatabase.ImportAsset(yol);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
    }

    // Ayak basisi / yumruk / dusus aninda BossZombi'nin Emit ettigi toz bulutu.
    static ParticleSystem TozOlustur(Transform ebeveyn)
    {
        var obj = new GameObject("Toz");
        obj.transform.SetParent(ebeveyn, false);
        var ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var ana = ps.main;
        ana.playOnAwake = false;
        ana.loop = false;
        ana.duration = 1f;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 2.2f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.38f, 0.32f, 0.55f), new Color(0.30f, 0.27f, 0.22f, 0.40f));
        ana.gravityModifier = -0.03f;
        ana.maxParticles = 400;

        var yayim = ps.emission;
        yayim.rateOverTime = 0f;

        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Hemisphere;
        sekil.radius = 0.35f;
        sekil.rotation = new Vector3(-90f, 0f, 0f);

        var surtunme = ps.limitVelocityOverLifetime;
        surtunme.enabled = true;
        surtunme.drag = 2.5f;

        var boy = ps.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.2f));

        var renk = ps.colorOverLifetime;
        renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        renk.color = g;

        var cizici = obj.GetComponent<ParticleSystemRenderer>();
        Material mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        if (mat == null) mat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        cizici.sharedMaterial = mat;
        cizici.renderMode = ParticleSystemRenderMode.Billboard;
        cizici.sortingFudge = 10f;
        return ps;
    }

    // Blender'dan gelen modelin Unity'de +Z'ye baktigini ve boyunu dogrular.
    static void YonVeBoyutKontrol(GameObject boss)
    {
        Transform kafa = boss.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
        Transform kalca = boss.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hips");
        if (kafa != null && kalca != null)
        {
            Vector3 fark = boss.transform.InverseTransformPoint(kafa.position) - boss.transform.InverseTransformPoint(kalca.position);
            Debug.Log("[enes_baba] kalca->kafa (yerel): " + fark.ToString("F3") + (fark.z > 0 ? "  YON: +Z (dogru)" : "  YON: -Z (TERS!)"));
        }
        var r = boss.GetComponentInChildren<SkinnedMeshRenderer>();
        if (r != null) Debug.Log("[enes_baba] boy: " + r.bounds.size.ToString("F2") + "  taban y: " + r.bounds.min.y.ToString("F3"));
        foreach (Transform cocuk in boss.transform)
        {
            Debug.Log("[enes_baba] cocuk " + cocuk.name + " donus=" + cocuk.localEulerAngles.ToString("F1") + " olcek=" + cocuk.localScale.ToString("F2"));
        }
    }

    static T Kopyala<T>(GameObject kaynak, GameObject hedef) where T : Component
    {
        T yeni = hedef.GetComponent<T>();
        if (yeni == null) yeni = hedef.AddComponent<T>();
        T eski = kaynak != null ? kaynak.GetComponent<T>() : null;
        if (eski != null) EditorUtility.CopySerialized(eski, yeni);
        return yeni;
    }

    // ------------------------------------------------------------ asama

    static void AsamayaAta(GameObject prefab)
    {
        StageData asama = AssetDatabase.LoadAssetAtPath<StageData>(BossAsamasi);
        if (asama == null)
        {
            Debug.LogWarning("[enes_baba] " + BossAsamasi + " bulunamadi, boss bir asamaya atanmadi.");
            return;
        }
        asama.bossPrefab = prefab;
        asama.bossSpawnOrani = 0.5f;
        EditorUtility.SetDirty(asama);
    }

    // Komut satiri: -executeMethod EnesBabaKurulum.BatchOnizleme -onizleme <klasor>
    // Prefabi bos bir sahnede URP ile render edip PNG kaydeder (malzeme kontrolu icin).
    public static void BatchOnizleme()
    {
        try
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-onizleme");
            string klasor = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp";
            Directory.CreateDirectory(klasor);

            UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);

            GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabYolu));
            var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane);
            zemin.transform.localScale = Vector3.one * 2f;

            var isik = new GameObject("Gunes").AddComponent<Light>();
            isik.type = LightType.Directional;
            isik.intensity = 1.3f;
            isik.shadows = LightShadows.Soft;
            isik.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            // Oyundaki gibi gokyuzu + yansima probu: metal yansitacak bir sey
            // bulamazsa siyah gorunur (oyun sahnesinde gokyuzu var).
            Material gok = AssetDatabase.LoadAssetAtPath<Material>("Assets/AllSkyFree/Cold Sunset/Cold Sunset Equirect.mat");
            if (gok != null) RenderSettings.skybox = gok;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.55f);
            var prob = new GameObject("Yansima").AddComponent<ReflectionProbe>();
            prob.transform.position = new Vector3(0f, 1.5f, 0f);
            prob.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            prob.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            prob.size = new Vector3(40f, 20f, 40f);
            prob.RenderProbe();

            var kamera = new GameObject("Kamera").AddComponent<Camera>();
            kamera.clearFlags = gok != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            kamera.backgroundColor = new Color(0.35f, 0.4f, 0.48f);
            kamera.fieldOfView = 35f;

            void Cek(string ad, string klipAdi, float zaman, Vector3 konum, Vector3 hedef)
            {
                // Oyundaki gibi Animator Controller uzerinden: durum adi = klip adi.
                // (Ayni zamanda controller'daki durumlarin varligini da dogrular.)
                Animator an = boss.GetComponent<Animator>();
                an.Rebind();
                an.Play(klipAdi, 0, 0f);
                an.Update(0f);
                an.Update(zaman);
                Debug.Log("[enes_baba] onizleme " + ad + ": durum " + klipAdi + " = " + an.GetCurrentAnimatorStateInfo(0).IsName(klipAdi));
                kamera.transform.position = konum;
                kamera.transform.LookAt(hedef);
                var rt = new RenderTexture(640, 800, 24);
                kamera.targetTexture = rt;
                kamera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(640, 800, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 800), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tex.EncodeToPNG());
                RenderTexture.active = null;
                kamera.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }

            Cek("unity_on", "Walk", 0f, new Vector3(2.4f, 1.9f, 5.0f), new Vector3(0f, 1.35f, 0f));
            Cek("unity_kafa", "Walk", 0f, new Vector3(0.7f, 2.3f, 1.9f), new Vector3(0f, 2.2f, 0.35f));
            Cek("unity_saldiri", "Attack", 0.7f, new Vector3(4.5f, 1.8f, 2.0f), new Vector3(0f, 1.1f, 0.3f));
            Cek("unity_kosu", "Run", 0.2f, new Vector3(4.5f, 1.8f, 2.0f), new Vector3(0f, 1.2f, 0f));
            Cek("unity_olum", "Death", 1.75f, new Vector3(4.0f, 2.2f, 2.5f), new Vector3(0f, 0.3f, 1.3f));
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static void KlasorHazirla(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        KlasorHazirla(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }
}
