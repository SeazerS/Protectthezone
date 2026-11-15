using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// hulk'un kendi vuruşu: mutant zıplama saldırısı yerinde oynasın (öne 3.6 m atılma ve 3.7 m zıplama çıkarılır),
// iki yumruk yere iner. klip, animatör ve prefab buradan kurulur
public static class HulkSaldiriKurulum
{
    const string Kaynak = "Assets/Animasyon/Enemy_Animation/Mutant Jump Attack.fbx";
    const string Hedef = "Assets/Animasyon/Hulk/Hulk_YereVurus.anim";
    const string Kontrolcu = "Assets/Animasyon/Hulk/Hulk.controller";
    const string Kalip = "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab";

    // kaynak klipte: 0.1 dik duruş, 0.3-0.5 çömelme, 1.0 tepe (kollar yukarıda), 1.70 yumruklar iner, 3.3 yine dik
    const float Bas = 0.1f, Kirilma = 1.75f, Son = 3.3f;
    // kalkış + vuruş biraz hızlı, yerden kalkış daha hızlı
    const float Hiz1 = 1.35f, Hiz2 = 1.9f;
    const float DarbeKaynak = 1.70f;
    // havadayken bacaklar dik duruşa karışır (dizler karına çekili havada asılı kalıyordu), ayaklar hep yerde, ufak sıçrama payı
    const float Sicrama = 0.1f, Atilma = 0.05f;
    const float Kare = 30f;

    // kaynak zamanına göre: bacak karışımı ve sıçrama (yerel birim)
    static float BacakAgirligi(float ts) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.62f, ts)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.42f, 1.62f, ts)));
    static float SicramaPayi(float ts) => Sicrama * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.85f, ts)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.15f, 1.5f, ts)));

    static bool BacakKasi(string ad) => (ad.StartsWith("Left ") || ad.StartsWith("Right ")) && (ad.Contains("Leg") || ad.Contains("Foot") || ad.Contains("Toes"));

    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    [MenuItem("Oyun/Zombiler/Hulk yere vurus klibini kur")]
    public static void Kur() => Debug.Log(Uygula());

    // batch: -hulkOut <rapor dosyasi>
    public static void Batch()
    {
        string cikti = Arg("-hulkOut") ?? "hulk_rapor.txt";
        string rapor;
        int kod = 0;
        try { rapor = Uygula(); }
        catch (System.Exception e) { rapor = "HATA " + e; kod = 2; }
        File.WriteAllText(cikti, rapor);
        EditorApplication.Exit(kod);
    }

    static string Arg(string ad)
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == ad) return a[i + 1];
        return null;
    }

    static float KaynakZamani(float t)
    {
        float t1 = (Kirilma - Bas) / Hiz1;
        return t <= t1 ? Bas + t * Hiz1 : Mathf.Min(Son, Kirilma + (t - t1) * Hiz2);
    }

    public static float Uzunluk => (Kirilma - Bas) / Hiz1 + (Son - Kirilma) / Hiz2;
    public static float DarbeAni => (DarbeKaynak - Bas) / Hiz1;

    public static string Uygula()
    {
        var sb = new StringBuilder();
        var kaynak = AssetDatabase.LoadAllAssetsAtPath(Kaynak).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>(Kalip);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kalip);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var an = go.GetComponent<Animator>();
        Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        Transform[] taban = { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot),
                              an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
        taban = taban.Where(t => t != null).ToArray();

        var baglar = AnimationUtility.GetCurveBindings(kaynak);
        AnimationCurve EgriAl(string ad) => AnimationUtility.GetEditorCurve(kaynak, baglar.First(b => b.propertyName == ad));
        AnimationCurve kokY = EgriAl("RootT.y"), kokX = EgriAl("RootT.x"), kokZ = EgriAl("RootT.z");

        // kaynak pozdan: ayak tabanının yerden yüksekliği ve kalça yüksekliği (köke göre, ölçeksiz)
        float Taban() => taban.Min(t => go.transform.InverseTransformPoint(t.position).y);
        float KalcaY() => go.transform.InverseTransformPoint(kalca.position).y;
        void Ornekle(AnimationClip c, float t)
        {
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(go, c, t);
            AnimationMode.EndSampling();
        }

        // yürüyüşün en alt tabanı (oyundaki gibi animatörle, ayak IK'sı dahil): vururken ayaklar aynı çizgiye bassın
        foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = false;
        an.Rebind();
        an.Play("Walk", 0, 0f);
        an.Update(0f);
        float zemin = float.MaxValue;
        for (int i = 0; i < 45; i++) { an.Update(1f / Kare); zemin = Mathf.Min(zemin, Taban()); }
        an.Rebind();

        AnimationMode.StartAnimationMode();

        Ornekle(kaynak, Bas);
        float kalca0 = KalcaY(), kok0 = kokY.Evaluate(Bas);
        Ornekle(kaynak, 1.0f);
        float kalca1 = KalcaY(), kok1 = kokY.Evaluate(1.0f);
        // kök birimi -> yerel metre
        float k = Mathf.Abs(kok1 - kok0) > 1e-4f ? (kalca1 - kalca0) / (kok1 - kok0) : 1f;
        sb.AppendLine($"kaynak {kaynak.length:F2} sn, bag {baglar.Length}, kalca {kalca0:F2}->{kalca1:F2}, kok {kok0:F3}->{kok1:F3}, k {k:F3}, yuruyus tabani {zemin:F3}");

        int n = Mathf.CeilToInt(Uzunluk * Kare);
        var zamanlar = new float[n + 1];
        for (int i = 0; i <= n; i++) zamanlar[i] = Mathf.Min(Uzunluk, i / Kare);

        float x0 = kokX.Evaluate(Bas), z0 = kokZ.Evaluate(Bas);
        var degerler = new Dictionary<EditorCurveBinding, float[]>();
        foreach (var b in baglar)
        {
            AnimationCurve e = AnimationUtility.GetEditorCurve(kaynak, b);
            float dik = e.Evaluate(Bas);
            bool bacak = BacakKasi(b.propertyName);
            var d = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float ts = KaynakZamani(zamanlar[i]);
                float v = e.Evaluate(ts);
                if (bacak) v = Mathf.Lerp(v, dik, BacakAgirligi(ts));
                if (b.propertyName == "RootT.x") v = x0;
                // öne atılmanın küçük payı kalır, kalkarken geri çekilir
                else if (b.propertyName == "RootT.z") v = z0 + (v - z0) * Atilma * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.2f, 3.1f, ts)));
                d[i] = v;
            }
            degerler[b] = d;
        }

        // ayak tabanı her karede yürüyüş çizgisine (+ sıçrama) otursun: ölç, gövdeyi kaydır, yeniden ölç
        var kokYBag = baglar.First(b => b.propertyName == "RootT.y");
        sb.Append("zemine oturtma, en buyuk sapma:");
        for (int tur = 0; tur < 4; tur++)
        {
            var deneme = KlipYap(baglar, degerler, zamanlar);
            float enCok = 0f;
            for (int i = 0; i <= n; i++)
            {
                Ornekle(deneme, zamanlar[i]);
                float fark = Taban() - (zemin + SicramaPayi(KaynakZamani(zamanlar[i])));
                enCok = Mathf.Max(enCok, Mathf.Abs(fark));
                degerler[kokYBag][i] -= fark / k;
            }
            Object.DestroyImmediate(deneme);
            sb.Append($" {enCok:F3}");
        }
        sb.AppendLine();
        AnimationMode.StopAnimationMode();

        var klip = KlipYap(baglar, degerler, zamanlar);
        klip.name = "Hulk_YereVurus";
        AnimationUtility.SetAnimationEvents(klip, new[] { new AnimationEvent { functionName = "SaldiriVurusu", time = DarbeAni } });

        // var olan klibin GUID'i korunsun
        var eski = AssetDatabase.LoadAssetAtPath<AnimationClip>(Hedef);
        if (eski != null)
        {
            EditorUtility.CopySerialized(klip, eski);
            klip = eski;
            EditorUtility.SetDirty(eski);
        }
        else AssetDatabase.CreateAsset(klip, Hedef);
        AssetDatabase.SaveAssets();
        sb.AppendLine($"klip {Hedef}: {klip.length:F2} sn, darbe {DarbeAni:F2} sn, insansi {klip.humanMotion}");

        // animatör: iki vuruş durumu da bu klip, ayaklar IK'sız (yoksa kayar)
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Kontrolcu);
        foreach (var d in ac.layers[0].stateMachine.states)
        {
            if (d.state.name != "Saldiri" && d.state.name != "Saldiri2") continue;
            d.state.motion = klip;
            d.state.iKOnFeet = false;
            sb.AppendLine($"durum {d.state.name}: motion={klip.name}, ikOnFeet=false, ayna={d.state.mirrorParameter}, hiz={d.state.speedParameter}");
        }
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();

        // prefab: vuruş süresi + darbe anı, yere vuruş efekti
        var kok = PrefabUtility.LoadPrefabContents(Kalip);
        var dus = kok.GetComponent<Dusman>();
        dus.ozelVurusSuresi = (float)System.Math.Round(klip.length, 3);
        dus.ozelVurusAni = (float)System.Math.Round(DarbeAni, 3);
        if (kok.GetComponent<YereVurus>() == null) kok.AddComponent<YereVurus>();
        PrefabUtility.SaveAsPrefabAsset(kok, Kalip);
        PrefabUtility.UnloadPrefabContents(kok);
        sb.AppendLine($"prefab: ozelVurusSuresi {dus.ozelVurusSuresi}, ozelVurusAni {dus.ozelVurusAni}, YereVurus eklendi");

        Object.DestroyImmediate(go);
        sb.Append(Dogrula());
        return sb.ToString();
    }

    // gövde yürüyüşteki gibi köke bağlı: dönüş / yükseklik / yatay hepsi pozda
    static AnimationClip KlipYap(EditorCurveBinding[] baglar, Dictionary<EditorCurveBinding, float[]> degerler, float[] zamanlar)
    {
        var klip = new AnimationClip { frameRate = Kare };
        int n = zamanlar.Length - 1;
        foreach (var b in baglar)
        {
            float[] d = degerler[b];
            var anahtarlar = new Keyframe[n + 1];
            for (int i = 0; i <= n; i++) anahtarlar[i] = new Keyframe(zamanlar[i], d[i]);
            var egri = new AnimationCurve(anahtarlar);
            for (int i = 0; i <= n; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(egri, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(egri, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(klip, b, egri);
        }
        var ayar = AnimationUtility.GetAnimationClipSettings(klip);
        ayar.loopTime = false;
        ayar.loopBlend = false;
        ayar.loopBlendOrientation = true;
        ayar.loopBlendPositionY = true;
        ayar.loopBlendPositionXZ = true;
        ayar.keepOriginalOrientation = false;
        ayar.keepOriginalPositionY = true;
        ayar.keepOriginalPositionXZ = true;
        ayar.heightFromFeet = false;
        ayar.mirror = false;
        ayar.startTime = 0f;
        ayar.stopTime = zamanlar[n];
        AnimationUtility.SetAnimationClipSettings(klip, ayar);
        return klip;
    }

    // gerçek animatörle: kalça / ayak tabanı / el yüksekliği ve yatay kayma
    public static string Dogrula()
    {
        var sb = new StringBuilder("dogrulama (animator, Saldiri durumu, kok olcegi 1.9 haric yerel):\n");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kalip));
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var an = go.GetComponent<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = false;
        Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips), sol = an.GetBoneTransform(HumanBodyBones.LeftHand), sag = an.GetBoneTransform(HumanBodyBones.RightHand);
        Transform[] taban = { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot),
                              an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
        taban = taban.Where(t => t != null).ToArray();
        Vector3 Y(Transform t) => go.transform.InverseTransformPoint(t.position);

        // yürüyüşün taban çizgisi
        an.Rebind();
        an.Play("Walk", 0, 0f);
        an.Update(0f);
        float yurTaban = float.MaxValue;
        for (int i = 0; i < 40; i++) { an.Update(1f / 30f); yurTaban = Mathf.Min(yurTaban, taban.Min(t => Y(t).y)); }
        sb.AppendLine($"  yuruyus en alt taban {yurTaban:F3}");

        float sure = Uzunluk;
        an.Rebind();
        an.Play("Saldiri", 0, 0f);
        an.Update(0f);
        float enAltTaban = float.MaxValue, enUstTaban = float.MinValue, enAltEl = float.MaxValue, enAltElT = 0f, enUstKalca = float.MinValue;
        Vector3 k0 = Y(kalca);
        float enKayma = 0f;
        for (int i = 0; i <= Mathf.CeilToInt(sure * 30f); i++)
        {
            if (i > 0) an.Update(1f / 30f);
            float t = i / 30f;
            Vector3 k = Y(kalca);
            float tb = taban.Min(x => Y(x).y);
            float el = (Y(sol).y + Y(sag).y) * 0.5f;
            enAltTaban = Mathf.Min(enAltTaban, tb);
            enUstTaban = Mathf.Max(enUstTaban, tb);
            enUstKalca = Mathf.Max(enUstKalca, k.y);
            if (el < enAltEl) { enAltEl = el; enAltElT = t; }
            enKayma = Mathf.Max(enKayma, new Vector2(k.x - k0.x, k.z - k0.z).magnitude);
            if (i % 3 == 0)
            {
                Vector3 ileri = go.transform.InverseTransformDirection(kalca.forward);
                sb.AppendLine(string.Format(C, "  {0:F2}: kalca ({1:F2},{2:F2},{3:F2}) taban {4:F2} el {5:F2} elOn {6:F2} kalcaYonu {7:F0}",
                    t, k.x, k.y, k.z, tb, el, (Y(sol).z + Y(sag).z) * 0.5f, Mathf.Atan2(ileri.x, ileri.z) * Mathf.Rad2Deg));
            }
        }
        sb.AppendLine(string.Format(C, "  taban en alt {0:F3} (yuruyus {1:F3}), en ust {2:F3}; kalca en ust {3:F2}; ellerin en alti {4:F2} @ {5:F2} sn; kalca yatay kayma en cok {6:F2}",
            enAltTaban, yurTaban, enUstTaban, enUstKalca, enAltEl, enAltElT, enKayma));
        Object.DestroyImmediate(go);
        return sb.ToString();
    }
}
