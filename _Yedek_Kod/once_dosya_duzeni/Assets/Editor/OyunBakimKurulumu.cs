using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

// 29.10.2026 bakim turu - ortak varliklari kurar (her adim tekrar calistirilabilir):
//  1) Zombi vurus animasyonu: insansi (Humanoid) kas egrileriyle uretilen Zombi_Vurus klibi + 6 zombi Animator'una
//     "Vur" tetikleyicisi / "Saldiri" durumu. Zombi savunma noktasina ulasinca once vurur, sonra olur.
//  2) Ses kutuphanesi (Assets/Resources/SesKutuphanesi.asset) + uretilen seslerin ice aktarma ayarlari.
//  3) Jenerator kivilcim efekti (Assets/Prefab/Other/JeneratorKivilcimi.prefab).
//  4) AttackPoint.prefab: SavunmaNoktasi (kivilcim, elektrik ugultusu) - SampleScene'deki iki elektrik kutusu.
//  5) Zombi prefablarinin seslerini SFX mixer grubuna baglar.
//  6) Mermi kutusu ziplamasi: Mermi_Kutusu_Anim'dan kok konum egrisi silinir (ustteki simge donmeye devam eder).
//  7) SampleScene: Pompali/Magnum namlu efektini prefaba alir (prefablardaki kayip ic ice prefab temizlenir),
//     kutu noktalarini zemine indirir, oyuncuya ayak sesi ekler, sahne seslerini mixer'a baglar.
public static class OyunBakimKurulumu
{
    const string UretilenSes = "Assets/Audio/Uretilen";
    const string KutuphaneYolu = "Assets/Resources/SesKutuphanesi.asset";
    const string VurusKlibiYolu = "Assets/Animasyon/Ortak/Zombi_Vurus.anim";
    const string KivilcimYolu = "Assets/Prefab/Other/JeneratorKivilcimi.prefab";
    const string SampleScene = "Assets/Scenes/SampleScene.unity";
    static readonly string[] ZombiAnimatorleri =
    {
        "Assets/Animasyon/Cop/Cop.controller", "Assets/Animasyon/Soldier/Soldier.controller", "Assets/Animasyon/Woman/Woman.controller",
        "Assets/Animasyon/LilGirl/Girl.controller", "Assets/Animasyon/Ghost/Ghost.controller", "Assets/Animasyon/Hulk/Hulk.controller",
    };

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Bakim] " + s); }

    [MenuItem("Oyun/Bakim (29.10)/Hepsini kur")]
    public static void HepsiniKurMenu()
    {
        if (!EditorUtility.DisplayDialog("Bakim kurulumu",
            "Zombi animatorleri, ses kutuphanesi, AttackPoint / silah / mermi kutusu prefablari ve SampleScene guncellenecek.\n" +
            "Yedek: proje kokunde _Yedek_Kod/once_13_madde", "Kur", "Vazgec")) return;
        HepsiniKur();
    }

    public static void HepsiniKurBatch()
    {
        string cikti = Arg("-bakimOut") ?? "BakimRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            HepsiniKur();
            File.WriteAllText(Path.Combine(cikti, "bakim_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static string Arg(string ad)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, ad);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    public static void HepsiniKur()
    {
        log.Clear();
        ZombiVurusAnimasyonu();
        SesIceAktarmaAyarlari();
        var kutuphane = SesKutuphanesiKur();
        var kivilcim = KivilcimEfekti();
        AttackPointKur(kivilcim, kutuphane);
        ZombiSesleriniBagla(kutuphane);
        MermiKutusuZiplamasiniKaldir();
        SampleSceneDuzenle(kutuphane);
        AssetDatabase.SaveAssets();
        L("TAMAM");
    }

    // ================================================================ 1) zombi vurus animasyonu
    // Klip, Cop yurume dongusunun govdenin en dik/ortali oldugu karesinden baslar. Iki anahtar poz SAYISAL OLARAK
    // aranir (HumanPoseHandler): hazirlik (0.34 sn): eller basin ustunde; darbe (0.56 sn): eller onde ve asagida
    // (jeneratorun ustu). Neden arama: bu kas sisteminde kol kaslarinin yonu sezgisel degil, ve insansi sistem govde
    // yonunu sabit tuttugu icin omurga bukulunce kalca ters doner (ayaklar havaya kalkiyordu). Arama bacak kaslarini da
    // ayarlayip ayaklari yerinde tutar; govde kok egrileri (RootT/RootQ) yurume karesindeki gibi sabit kalir - boylece
    // aranan poz ile oyundaki poz birebir ayni olur. Ara kareler bu pozlar arasinda gecis.
    static readonly float[] Zamanlar = { 0f, 0.18f, 0.34f, 0.46f, 0.56f, 0.66f, 0.9f, 1.15f };
    // her anahtarda poz karisimi: 0 = yurume, 1 = hazirlik, 2 = darbe -> (a, b, oran)
    static readonly (int a, int b, float t)[] Karisim =
        { (0, 0, 0f), (0, 1, 0.6f), (1, 1, 0f), (1, 2, 0.55f), (2, 2, 0f), (2, 0, 0.2f), (2, 0, 0.45f), (2, 0, 0.6f) };
    static readonly string[] AranacakKaslar =
    {
        "Left Arm Down-Up", "Left Arm Front-Back", "Left Forearm Stretch",
        "Right Arm Down-Up", "Right Arm Front-Back", "Right Forearm Stretch",
        "Spine Front-Back", "Chest Front-Back", "Spine Left-Right", "Spine Twist Left-Right",
        "Left Upper Leg Front-Back", "Left Lower Leg Stretch", "Left Foot Up-Down",
        "Right Upper Leg Front-Back", "Right Lower Leg Stretch", "Right Foot Up-Down",
    };
    // ifade icin taban pozun ustune sabit farklar (bas, boyun, omuz, cene)
    static readonly Dictionary<string, float[]> Farklar = new Dictionary<string, float[]>
    {
        { "Shoulder Down-Up", new[] { 0f, 0.35f, 0.55f, 0.20f, 0f, 0f, 0f, 0f } },
        { "Neck Nod Down-Up", new[] { 0f, 0.10f, 0.15f, -0.05f, -0.15f, -0.12f, -0.05f, 0f } },
        { "Head Nod Down-Up", new[] { 0f, 0.15f, 0.25f, -0.05f, -0.20f, -0.15f, -0.08f, 0f } },
        { "Jaw Close",        new[] { 0f, -0.40f, -0.60f, -0.80f, -0.80f, -0.50f, -0.30f, -0.20f } },
    };

    static float Sq(float x) => x * x;
    static float tabanZamani;   // yurume klibinde taban pozun alindigi an (sn)

    // Kas degerleri (sadece AranacakKaslar degisir). Maliyet: eller hedefe + ayaklar taban pozdaki yerinde (agir)
    // + govde kaslari hedefe + kucuk duzenlileme.
    static float[] PozAra(HumanPoseHandler h, HumanPose taban, Transform kok, Animator an, Vector3 solHedef, Vector3 sagHedef,
                          float omurgaHedef, float gogusHedef, out float elHata, out float ayakHata)
    {
        var adlar = HumanTrait.MuscleName;
        int[] idx = AranacakKaslar.Select(k => Array.IndexOf(adlar, k)).ToArray();
        int iOmurga = Array.IndexOf(adlar, "Spine Front-Back"), iGogus = Array.IndexOf(adlar, "Chest Front-Back");
        Transform solEl = an.GetBoneTransform(HumanBodyBones.LeftHand), sagEl = an.GetBoneTransform(HumanBodyBones.RightHand);
        Transform solAyak = an.GetBoneTransform(HumanBodyBones.LeftFoot), sagAyak = an.GetBoneTransform(HumanBodyBones.RightFoot);
        h.SetHumanPose(ref taban);
        Vector3 solAyak0 = kok.InverseTransformPoint(solAyak.position), sagAyak0 = kok.InverseTransformPoint(sagAyak.position);

        var poz = taban;
        poz.muscles = (float[])taban.muscles.Clone();
        float ElH() => (kok.InverseTransformPoint(solEl.position) - solHedef).sqrMagnitude + (kok.InverseTransformPoint(sagEl.position) - sagHedef).sqrMagnitude;
        float AyakH() => (kok.InverseTransformPoint(solAyak.position) - solAyak0).sqrMagnitude + (kok.InverseTransformPoint(sagAyak.position) - sagAyak0).sqrMagnitude;
        float Hata(float[] m)
        {
            poz.muscles = m;
            h.SetHumanPose(ref poz);
            float e = ElH() + 8f * AyakH();
            e += 0.04f * (Sq(m[iOmurga] - omurgaHedef) + Sq(m[iGogus] - gogusHedef));
            foreach (int i in idx) e += 0.004f * Sq(m[i] - taban.muscles[i]);
            return e;
        }

        var en = (float[])taban.muscles.Clone();
        float enHata = Hata(en);
        for (float adim = 0.25f; adim > 0.003f; adim *= 0.5f)
        {
            for (int tur = 0; tur < 80; tur++)
            {
                bool iyilesti = false;
                foreach (int i in idx)
                {
                    foreach (float yon in new[] { 1f, -1f })
                    {
                        var dene = (float[])en.Clone();
                        dene[i] = Mathf.Clamp(dene[i] + yon * adim, -1f, 1f);
                        float e = Hata(dene);
                        if (e < enHata) { enHata = e; en = dene; iyilesti = true; }
                    }
                }
                if (!iyilesti) break;
            }
        }
        poz.muscles = en;
        h.SetHumanPose(ref poz);
        elHata = Mathf.Sqrt(ElH());
        ayakHata = Mathf.Sqrt(AyakH());
        return en;
    }

    // Cop zombisinde taban pozu (yurume dongusunun en dik karesi), hazirlik ve darbe pozlarini bulur (tam kas dizileri).
    static float[][] AnahtarPozlar(AnimationClip yurume)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/copzombie_l_actisdato.prefab");
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        try
        {
            z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
            var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (ajan != null) ajan.enabled = false;
            var an = z.GetComponent<Animator>();
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.applyRootMotion = false;
            Transform k = z.transform;

            // Yurume dongusunde basin govde eksenine en yakin oldugu ve iki ayagin da yerde oldugu kare.
            float enIyi = float.MaxValue, enIyiNt = 0f;
            for (int s = 0; s < 48; s++)
            {
                float nt = s / 48f;
                an.Rebind();
                an.Play("Walk", 0, nt);
                an.Update(0f);
                Vector3 bas0 = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position);
                Vector3 kalca0 = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position);
                float ay1 = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.LeftFoot).position).y;
                float ay2 = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightFoot).position).y;
                float puan = Mathf.Abs(bas0.x - kalca0.x) + Mathf.Abs(bas0.x) + 3f * Mathf.Max(0f, Mathf.Max(ay1, ay2) - Mathf.Min(ay1, ay2) - 0.05f);
                if (puan < enIyi) { enIyi = puan; enIyiNt = nt; }
            }
            tabanZamani = enIyiNt * yurume.length;
            an.Rebind();
            an.Play("Walk", 0, enIyiNt);
            an.Update(0f);
            var h = new HumanPoseHandler(an.avatar, z.transform);
            var taban = new HumanPose();
            h.GetHumanPose(ref taban);

            Vector3 solOmuz = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.LeftUpperArm).position);
            Vector3 sagOmuz = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightUpperArm).position);
            Vector3 bas = k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position);
            float omuzY = (solOmuz.y + sagOmuz.y) * 0.5f;
            L($"Vurus taban pozu: yurume klibinin {tabanZamani:F2}. saniyesi (dongu %{enIyiNt * 100:F0}), bas {bas:F2}");
            // Hedefler zombinin baktigi eksene (yerel x = 0) ortali - zombi vurmadan once jeneratore doner.
            // hazirlik: eller basin ~30 cm ustunde, biraz onde; darbe: eller omuz yuksekliginin ~%62'sinde, kol boyu kadar onde
            var hazirlik = PozAra(h, taban, k, an, new Vector3(-0.24f, bas.y + 0.30f, 0.18f), new Vector3(0.24f, bas.y + 0.30f, 0.18f),
                                  -0.2f, -0.15f, out float e1, out float a1);
            var darbe = PozAra(h, taban, k, an, new Vector3(-0.2f, omuzY * 0.62f, 0.85f), new Vector3(0.2f, omuzY * 0.62f, 0.85f),
                               0.35f, 0.3f, out float e2, out float a2);
            L($"Vurus pozlari: omuz y {omuzY:F2}, bas y {bas.y:F2}; hazirlik el/ayak hatasi {e1:F3}/{a1:F3}, darbe {e2:F3}/{a2:F3} (yerel birim)");
            return new[] { taban.muscles, hazirlik, darbe };
        }
        finally { Object.DestroyImmediate(z); }
    }

    // Gelistirme / ince ayar icin: sadece vurus klibini ve animatorleri yeniden kurar.
    public static void SadeceVurusKlibi()
    {
        log.Clear();
        ZombiVurusAnimasyonu();
        AssetDatabase.SaveAssets();
    }
    const float VurusAni = 0.56f;

    static AnimationClip VurusKlibi()
    {
        var cop = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animasyon/Cop/Cop.controller");
        var yurume = cop.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Walk").motion as AnimationClip;
        if (yurume == null || !yurume.humanMotion) throw new Exception("Referans yurume klibi (Cop/Walk) insansi degil");

        KlasorHazirla(Path.GetDirectoryName(VurusKlibiYolu).Replace('\\', '/'));
        var klip = AssetDatabase.LoadAssetAtPath<AnimationClip>(VurusKlibiYolu);
        if (klip == null)
        {
            klip = new AnimationClip { name = "Zombi_Vurus" };
            AssetDatabase.CreateAsset(klip, VurusKlibiYolu);
        }
        klip.ClearCurves();
        klip.frameRate = 30f;

        var pozlar = AnahtarPozlar(yurume);
        var kasAdlari = HumanTrait.MuscleName;
        int egri = 0, farkli = 0;
        foreach (var b in AnimationUtility.GetCurveBindings(yurume))
        {
            var kaynak = AnimationUtility.GetEditorCurve(yurume, b);
            if (kaynak == null) continue;
            float taban = kaynak.Evaluate(tabanZamani);
            float[] fark = null;
            string ad = b.propertyName;
            int aranan = Array.IndexOf(AranacakKaslar, ad) >= 0 ? Array.IndexOf(kasAdlari, ad) : -1;
            if (aranan < 0)
            {
                // "Left Shoulder Down-Up" -> "Shoulder Down-Up"; bas/cene kaslarinda on ek yok
                string kisa = ad.StartsWith("Left ") ? ad.Substring(5) : ad.StartsWith("Right ") ? ad.Substring(6) : ad;
                Farklar.TryGetValue(kisa, out fark);
            }
            var anahtarlar = new Keyframe[Zamanlar.Length];
            for (int i = 0; i < Zamanlar.Length; i++)
            {
                float deger;
                if (aranan >= 0)
                {
                    var (pa, pb, oran) = Karisim[i];
                    deger = Mathf.Lerp(pa == 0 ? taban : pozlar[pa][aranan], pb == 0 ? taban : pozlar[pb][aranan], oran);
                }
                else deger = taban + (fark != null ? fark[i] : 0f);
                anahtarlar[i] = new Keyframe(Zamanlar[i], deger);
            }
            var yeni = new AnimationCurve(anahtarlar);
            for (int i = 0; i < yeni.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(yeni, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(yeni, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(klip, b, yeni);
            egri++;
            if (aranan >= 0 || fark != null) farkli++;
        }
        // Kok ayarlari yurume klibinden: taban kare oyunda yurumedekiyle ayni yone/yukseklige otursun.
        var kaynakAyar = AnimationUtility.GetAnimationClipSettings(yurume);
        var ayar = AnimationUtility.GetAnimationClipSettings(klip);
        ayar.loopTime = false;
        ayar.loopBlendOrientation = kaynakAyar.loopBlendOrientation; ayar.keepOriginalOrientation = kaynakAyar.keepOriginalOrientation;
        ayar.loopBlendPositionY = kaynakAyar.loopBlendPositionY; ayar.keepOriginalPositionY = kaynakAyar.keepOriginalPositionY;
        ayar.loopBlendPositionXZ = kaynakAyar.loopBlendPositionXZ; ayar.keepOriginalPositionXZ = kaynakAyar.keepOriginalPositionXZ;
        ayar.heightFromFeet = kaynakAyar.heightFromFeet;
        ayar.orientationOffsetY = kaynakAyar.orientationOffsetY;
        ayar.level = kaynakAyar.level;
        ayar.mirror = false;
        AnimationUtility.SetAnimationClipSettings(klip, ayar);
        AnimationUtility.SetAnimationEvents(klip, new[] { new AnimationEvent { time = VurusAni, functionName = "SaldiriVurusu" } });
        EditorUtility.SetDirty(klip);
        L($"Vurus klibi: {egri} egri ({farkli} tanesi hareketli), referans {AssetDatabase.GetAssetPath(yurume)} @ {tabanZamani:F2} sn, darbe {VurusAni} sn " +
          $"(kok ayari: bakeY={ayar.loopBlendPositionY} bakeXZ={ayar.loopBlendPositionXZ} bakeRot={ayar.loopBlendOrientation} orijinalRot={ayar.keepOriginalOrientation} ofset={ayar.orientationOffsetY:F1})");
        return klip;
    }

    static void ZombiVurusAnimasyonu()
    {
        var klip = VurusKlibi();
        foreach (var yol in ZombiAnimatorleri)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(yol);
            if (c == null) { L("UYARI: animator yok " + yol); continue; }
            if (!c.parameters.Any(p => p.name == "Vur")) c.AddParameter("Vur", AnimatorControllerParameterType.Trigger);
            var sm = c.layers[0].stateMachine;
            var hareket = sm.defaultState;
            var olum = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Death");
            var durum = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Saldiri");
            if (durum == null)
            {
                var p0 = sm.states.First(s => s.state == hareket).position;
                durum = sm.AddState("Saldiri", p0 + new Vector3(0f, 110f, 0f));
            }
            durum.motion = klip;
            durum.speed = 1f;
            // Foot IK kapali: klipteki ayak hedefleri yurume klibinin kok ayarlarina gore; uretilen klipte ayaklari
            // yanlis yere cekip bacaklari havaya kaldiriyordu. Bacak kaslari sabit oldugu icin ayaklar zaten yerinde.
            durum.iKOnFeet = false;
            durum.writeDefaultValues = hareket != null && hareket.writeDefaultValues;
            foreach (var t in durum.transitions.ToArray()) durum.RemoveTransition(t);
            foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == durum).ToArray()) sm.RemoveAnyStateTransition(t);

            var gir = sm.AddAnyStateTransition(durum);
            gir.canTransitionToSelf = false;
            gir.hasExitTime = false;
            gir.duration = 0.12f;
            gir.AddCondition(AnimatorConditionMode.If, 0f, "Vur");

            bool herYerdenOlum = olum != null && sm.anyStateTransitions.Any(t => t.destinationState == olum);
            if (olum != null && !herYerdenOlum)
            {
                var o = durum.AddTransition(olum);
                o.hasExitTime = false;
                o.duration = 0.1f;
                o.AddCondition(AnimatorConditionMode.If, 0f, "Death");
            }
            if (hareket != null)
            {
                // Vurustan sonra olmeyen (olmamali ama) zombi yurumeye doner.
                var geri = durum.AddTransition(hareket);
                geri.hasExitTime = true;
                geri.exitTime = 1f;
                geri.duration = 0.2f;
            }
            EditorUtility.SetDirty(c);
            L($"Animator {Path.GetFileName(yol)}: Saldiri durumu (hareket={hareket?.name}, olum={(herYerdenOlum ? "AnyState" : olum?.name)})");
        }
    }

    // ================================================================ 2) ses kutuphanesi
    static AudioClip[] Klipler(string onEk)
    {
        return AssetDatabase.FindAssets("t:AudioClip", new[] { UretilenSes })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith(onEk))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
            .ToArray();
    }

    static AudioClip Klip(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>(UretilenSes + "/" + ad + ".wav");

    public static AudioMixerGroup MixerGrubu(string ad)
    {
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mix/MainMixer.mixer");
        var g = mixer != null ? mixer.FindMatchingGroups(ad) : null;
        return g != null && g.Length > 0 ? g[0] : null;
    }

    static void SesIceAktarmaAyarlari()
    {
        int degisen = 0;
        foreach (var klasor in new[] { UretilenSes, "Assets/KarantinaSokagi/Ses" })
        {
            if (!AssetDatabase.IsValidFolder(klasor)) continue;
            foreach (var yol in AssetDatabase.FindAssets("t:AudioClip", new[] { klasor }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var ai = AssetImporter.GetAtPath(yol) as AudioImporter;
                var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
                if (ai == null || klip == null) continue;
                bool uzun = klip.length > 6f;
                var s = ai.defaultSampleSettings;
                var hedefYukleme = uzun ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                var hedefBicim = uzun ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                if (s.loadType == hedefYukleme && s.compressionFormat == hedefBicim && ai.loadInBackground == uzun) continue;
                s.loadType = hedefYukleme;
                s.compressionFormat = hedefBicim;
                s.quality = 0.6f;
                ai.defaultSampleSettings = s;
                ai.loadInBackground = uzun;
                ai.SaveAndReimport();
                degisen++;
            }
        }
        L("Ses ice aktarma ayari degisen: " + degisen);
    }

    static SesKutuphanesi SesKutuphanesiKur()
    {
        KlasorHazirla("Assets/Resources");
        var k = AssetDatabase.LoadAssetAtPath<SesKutuphanesi>(KutuphaneYolu);
        if (k == null)
        {
            k = ScriptableObject.CreateInstance<SesKutuphanesi>();
            AssetDatabase.CreateAsset(k, KutuphaneYolu);
        }
        k.efektGrubu = MixerGrubu("SFX");
        k.muzikGrubu = MixerGrubu("Music");
        k.isabetBeton = Klipler("isabet_beton_");
        k.isabetMetal = Klipler("isabet_metal_");
        k.isabetAhsap = Klipler("isabet_ahsap_");
        k.isabetEt = Klipler("isabet_et_");
        k.sekme = Klipler("sekme_");
        k.bombaPatlamasi = Klipler("bomba_patlama_");
        k.jeneratorVurus = Klipler("jenerator_vurus_");
        k.elektrikCarpmasi = Klipler("elektrik_carpma_");
        k.savunmaAlarmi = Klip("savunma_alarmi");
        k.dalgaSireni = Klip("dalga_sireni");
        k.bossGeliyor = Klip("boss_geliyor");
        k.dalgaTemizlendi = Klip("dalga_temizlendi");
        k.carpmaMetal = Klipler("carpma_metal_");
        k.carpmaPlastik = Klipler("carpma_plastik_");
        k.carpmaAhsap = Klipler("carpma_ahsap_");
        k.carpmaKarton = Klipler("carpma_karton_");
        const string adim = "Assets/Standard Assets/Characters/FirstPersonCharacter/Audio/";
        k.adimlar = new[] { "Footstep01", "Footstep02", "Footstep03", "Footstep04" }
            .Select(a => AssetDatabase.LoadAssetAtPath<AudioClip>(adim + a + ".wav")).Where(a => a != null).ToArray();
        k.inis = AssetDatabase.LoadAssetAtPath<AudioClip>(adim + "Land.wav");
        k.fenerAc = Klip("fener_ac");
        k.fenerKapa = Klip("fener_kapa");
        EditorUtility.SetDirty(k);
        int bos = typeof(SesKutuphanesi).GetFields().Count(f =>
            (f.FieldType == typeof(AudioClip) && f.GetValue(k) == null) ||
            (f.FieldType == typeof(AudioClip[]) && ((AudioClip[])f.GetValue(k)).Length == 0));
        L($"Ses kutuphanesi: {KutuphaneYolu} (SFX={(k.efektGrubu != null)}, Music={(k.muzikGrubu != null)}, bos alan {bos}, adim {k.adimlar.Length})");
        return k;
    }

    // ================================================================ 3) kivilcim efekti
    static ParticleSystem KivilcimEfekti()
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/ElectricalSparks.prefab");
        if (kaynak == null) { L("UYARI: ElectricalSparks yok"); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "JeneratorKivilcimi";
        go.transform.localScale = Vector3.one;
        var ps = go.GetComponent<ParticleSystem>();
        var ana = ps.main;
        ana.loop = false;
        ana.duration = 0.5f;
        ana.playOnAwake = false;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7.5f);
        ana.gravityModifier = 1.4f;
        ana.maxParticles = 160;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.rateOverDistance = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40, 60), new ParticleSystem.Burst(0.08f, 12, 22) });
        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 38f;
        sh.radius = 0.05f;
        sh.rotation = Vector3.zero;
        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.bounce = 0.35f;
        col.dampen = 0.3f;
        col.lifetimeLoss = 0.25f;
        col.quality = ParticleSystemCollisionQuality.Low;
        PrefabUtility.SaveAsPrefabAsset(go, KivilcimYolu);
        Object.DestroyImmediate(go);
        L("Kivilcim efekti: " + KivilcimYolu);
        return AssetDatabase.LoadAssetAtPath<GameObject>(KivilcimYolu).GetComponent<ParticleSystem>();
    }

    // ================================================================ 4) AttackPoint (SampleScene'in elektrik kutulari)
    static void AttackPointKur(ParticleSystem kivilcim, SesKutuphanesi k)
    {
        const string yol = "Assets/Prefab/Other/AttackPoint.prefab";
        var kok = PrefabUtility.LoadPrefabContents(yol);
        try
        {
            // (editorde GetComponent yoksa "sahte null" donebilir: ?? yerine acik kontrol)
            var sn = kok.GetComponent<SavunmaNoktasi>();
            if (sn == null) sn = kok.AddComponent<SavunmaNoktasi>();
            var kutu = kok.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.Contains("ElectricalBox")) ??
                       kok.GetComponentInChildren<MeshRenderer>(true);
            sn.govde = kutu;
            sn.govdeCarpistirici = null;
            sn.kivilcimEfekti = kivilcim;
            var ugultu = kok.GetComponent<AudioSource>();
            if (ugultu == null) ugultu = kok.AddComponent<AudioSource>();
            ugultu.clip = Klip("elektrik_kutusu_ugultu");
            ugultu.loop = true;
            ugultu.playOnAwake = true;
            ugultu.volume = 0.35f;
            ugultu.spatialBlend = 1f;
            ugultu.rolloffMode = AudioRolloffMode.Logarithmic;
            ugultu.minDistance = 1.5f;
            ugultu.maxDistance = 16f;
            ugultu.dopplerLevel = 0f;
            ugultu.outputAudioMixerGroup = k != null ? k.efektGrubu : null;
            sn.ugultu = ugultu;
            PrefabUtility.SaveAsPrefabAsset(kok, yol);
            L("AttackPoint.prefab: SavunmaNoktasi (govde=" + (kutu != null ? kutu.name : "yok") + ") + elektrik ugultusu");
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); }
    }

    // ================================================================ 5) zombi sesleri -> SFX
    static void ZombiSesleriniBagla(SesKutuphanesi k)
    {
        if (k == null || k.efektGrubu == null) return;
        foreach (var yol in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var kok = PrefabUtility.LoadPrefabContents(yol);
            try
            {
                int n = 0;
                foreach (var a in kok.GetComponentsInChildren<AudioSource>(true))
                {
                    if (a.outputAudioMixerGroup != null) continue;
                    a.outputAudioMixerGroup = k.efektGrubu;
                    n++;
                }
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(kok, yol);
                L($"Zombi {Path.GetFileNameWithoutExtension(yol)}: {n} ses SFX'e baglandi");
            }
            finally { PrefabUtility.UnloadPrefabContents(kok); }
        }
    }

    // ================================================================ 6) mermi kutusu ziplamasi
    static void MermiKutusuZiplamasiniKaldir()
    {
        const string yol = "Assets/Animasyon/MermiKutu/Mermi_Kutusu_Anim.anim";
        var klip = AssetDatabase.LoadAssetAtPath<AnimationClip>(yol);
        if (klip == null) { L("UYARI: " + yol + " yok"); return; }
        int silinen = 0;
        foreach (var b in AnimationUtility.GetCurveBindings(klip))
        {
            if (b.path == "" && b.propertyName.StartsWith("m_LocalPosition"))
            {
                AnimationUtility.SetEditorCurve(klip, b, null);
                silinen++;
            }
        }
        EditorUtility.SetDirty(klip);
        var kalan = AnimationUtility.GetCurveBindings(klip).Select(b => (b.path == "" ? "(kok)" : b.path) + "." + b.propertyName);
        L($"Mermi kutusu klibi: {silinen} kok konum egrisi silindi; kalan: {string.Join(", ", kalan)}");
    }

    // ================================================================ 7) SampleScene
    static void SampleSceneDuzenle(SesKutuphanesi k)
    {
        var sahne = EditorSceneManager.OpenScene(SampleScene, OpenSceneMode.Single);
        NamluEfektleriniPrefabaAl();
        KutuNoktalariniZemineIndir();
        var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>(true);
        if (fpc != null && fpc.GetComponent<OyuncuAdimSesi>() == null)
        {
            fpc.gameObject.AddComponent<OyuncuAdimSesi>();
            L("SampleScene: oyuncuya ayak sesi (OyuncuAdimSesi) eklendi: " + fpc.name);
        }
        if (k != null)
        {
            foreach (var a in Object.FindObjectsOfType<AudioSource>(true))
            {
                if (a.outputAudioMixerGroup != null) continue;
                bool muzik = a.name.StartsWith("Atmospheric");
                a.outputAudioMixerGroup = muzik ? k.muzikGrubu : k.efektGrubu;
                EditorUtility.SetDirty(a);
                L($"SampleScene: {a.name} sesi {(muzik ? "Music" : "SFX")} grubuna baglandi");
            }
        }
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
    }

    // Sahnede silaha elle eklenmis "...AtesMuzzleEfekt" (calisan namlu alevi) prefaba alinir; prefabin kendi
    // icindeki, dosyasi silinmis eski ic ice namlu prefabi ("Missing Prefab") kaldirilir.
    static void NamluEfektleriniPrefabaAl()
    {
        foreach (var (yol, efekt) in new[] { ("Assets/Prefab/Weapons/Pompalı.prefab", "PompalıAtesMuzzleEfekt"), ("Assets/Prefab/Weapons/Magnum.prefab", "MagnumAtesMuzzleEfekt") })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (prefab == null) { L("UYARI: " + yol + " yok"); continue; }
            foreach (var kok in PrefabUtility.FindAllInstancesOfPrefab(prefab))
            {
                var eklenenler = PrefabUtility.GetAddedGameObjects(kok).Select(a => a.instanceGameObject)
                    .Where(g => g != null && g.name.Trim() == efekt).ToList();
                foreach (var g in eklenenler)
                {
                    PrefabUtility.ApplyAddedGameObject(g, yol, InteractionMode.AutomatedAction);
                    L($"{Path.GetFileName(yol)}: sahnedeki '{efekt}' prefaba alindi (ebeveyn {g.transform.parent.name})");
                }
                var silah = kok.GetComponentInChildren<SilahTemel>(true);
                if (silah != null)
                {
                    var so = new SerializedObject(silah);
                    var ates = so.FindProperty("AtesParticle");
                    if (ates != null && ates.prefabOverride)
                    {
                        PrefabUtility.ApplyPropertyOverride(ates, yol, InteractionMode.AutomatedAction);
                        L($"{Path.GetFileName(yol)}: AtesParticle -> {(ates.objectReferenceValue != null ? ates.objectReferenceValue.name : "bos")} (prefaba yazildi)");
                    }
                }
            }

            var icerik = PrefabUtility.LoadPrefabContents(yol);
            try
            {
                var kayiplar = icerik.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject)
                    .Where(g => PrefabUtility.IsPrefabAssetMissing(g) && (g.transform.parent == null || !PrefabUtility.IsPrefabAssetMissing(g.transform.parent.gameObject)))
                    .ToList();
                foreach (var g in kayiplar)
                {
                    L($"{Path.GetFileName(yol)}: kayip ic ice prefab silindi: '{g.name}'");
                    Object.DestroyImmediate(g);
                }
                var silah = icerik.GetComponentInChildren<SilahTemel>(true);
                L($"{Path.GetFileName(yol)}: prefabda AtesParticle = {(silah != null && silah.AtesParticle != null ? silah.AtesParticle.name : "BOS")}");
                PrefabUtility.SaveAsPrefabAsset(icerik, yol);
            }
            finally { PrefabUtility.UnloadPrefabContents(icerik); }
        }
    }

    // Kutu noktalarini altlarindaki zemine indirir: nokta = zemin + kutunun (dogdugu donusle) taban ofseti.
    static void KutuNoktalariniZemineIndir()
    {
        var mp = Object.FindObjectOfType<MermiPoint>(true);
        var hb = Object.FindObjectOfType<Health>(true);
        var gp = Object.FindObjectOfType<GranatePoint>(true);
        Physics.SyncTransforms();
        if (mp != null) Zemine("MermiYerleri", mp.Point, mp.OlusanObje, true);
        if (hb != null) Zemine("HealBoxPoint", hb.HealBoxPoint, hb.HealBox, false);
        if (gp != null) Zemine("GranatePoint", gp.GranateBoxPoint, gp.GranateBox, false);
    }

    static void Zemine(string ad, IEnumerable<GameObject> noktalar, GameObject prefab, bool noktaDonusuyle)
    {
        if (prefab == null) { L("UYARI: " + ad + " prefabi yok"); return; }
        foreach (var n in noktalar.Where(x => x != null).Distinct())
        {
            Vector3 p = n.transform.position;
            Quaternion donus = noktaDonusuyle ? n.transform.rotation : Quaternion.identity;
            var isabet = Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponentInParent<Dusman>() == null && h.collider.GetComponentInParent<CharacterController>() == null)
                .OrderBy(h => h.distance).FirstOrDefault();
            if (isabet.collider == null) { L($"UYARI: {ad}/{n.name} altinda zemin bulunamadi ({p:F2})"); continue; }
            float ofset = TabanOfseti(prefab, donus);
            float yeniY = isabet.point.y + ofset;
            L($"{ad}/{n.name}: y {p.y:F3} -> {yeniY:F3} (zemin {isabet.collider.name} {isabet.point.y:F3}, taban ofseti {ofset:F3})");
            n.transform.position = new Vector3(p.x, yeniY, p.z);
            EditorUtility.SetDirty(n.transform);
        }
    }

    static float TabanOfseti(GameObject prefab, Quaternion donus)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.transform.SetPositionAndRotation(Vector3.zero, donus);
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer) && r.enabled).ToArray();
        float ofset = rs.Length > 0 ? -rs.Min(r => r.bounds.min.y) + 0.005f : 0.5f;
        Object.DestroyImmediate(g);
        return ofset;
    }

    static void KlasorHazirla(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        KlasorHazirla(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }
}
