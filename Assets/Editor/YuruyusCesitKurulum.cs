using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// zombi yürüyüş çeşitleri (21.11, kullanıcı: "zombilerin yürüyüşlerini farklılaştır"): Cop / Soldier / Woman / Girl'ün Walk durumu üç klipli
// 1B karışım ağacı olur (Yuruyus 0 = Walking, 1 = Injured Walk, 2 = Mutant Walking; aradaki değerler iki klibin karışımı, adımlar senkron) +
// ayna (YurumeAyna). Klip hızları türün kendi klibinin adım temposuna göre (döngü süresi eşit). Seçimi ZombiYuruyus doğarken yapar.
// Batch: -executeMethod YuruyusCesitKurulum.Batch
public static class YuruyusCesitKurulum
{
    const string Walking = "Assets/Animasyon/Enemy_Animation/Walking.fbx";
    const string Injured = "Assets/Animasyon/Enemy_Animation/Injured Walk.fbx";
    const string Mutant = "Assets/Animasyon/Enemy_Animation/Mutant Walking.fbx";
    static readonly string[] Kontrolcular =
    {
        "Assets/Animasyon/Cop/Cop.controller", "Assets/Animasyon/Soldier/Soldier.controller",
        "Assets/Animasyon/Woman/Woman.controller", "Assets/Animasyon/LilGirl/Girl.controller",
    };

    [MenuItem("Oyun/Bakim (29.10)/Zombi yuruyus cesitleri (karisim agaci + ayna)")]
    public static void Uygula() => Isle();

    public static void Batch()
    {
        try { Isle(); EditorApplication.Exit(0); }
        catch (System.Exception e) { Debug.LogError(e); EditorApplication.Exit(2); }
    }

    static AnimationClip Klip(string yol) => AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

    static void Isle()
    {
        var klipler = new[] { Klip(Walking), Klip(Injured), Klip(Mutant) };
        if (klipler.Any(k => k == null)) { Debug.LogError("yuruyus klipleri eksik"); return; }
        int sayac = 0;
        foreach (var yol in Kontrolcular)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(yol);
            if (c == null) { Debug.LogWarning("animator yok " + yol); continue; }
            if (!c.parameters.Any(p => p.name == "Yuruyus")) c.AddParameter("Yuruyus", AnimatorControllerParameterType.Float);
            if (!c.parameters.Any(p => p.name == "YurumeAyna")) c.AddParameter("YurumeAyna", AnimatorControllerParameterType.Bool);
            var walk = c.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Walk");
            if (walk == null) { Debug.LogWarning("Walk durumu yok " + yol); continue; }
            walk.mirrorParameterActive = true;
            walk.mirrorParameter = "YurumeAyna";
            if (walk.motion is BlendTree) { Debug.Log("zaten karisim agaci: " + yol); EditorUtility.SetDirty(c); continue; }
            var taban = walk.motion as AnimationClip;
            float tabanDongu = taban != null ? taban.length : klipler[0].length;
            var bt = new BlendTree
            {
                name = "Yuruyus", blendType = BlendTreeType.Simple1D, blendParameter = "Yuruyus", useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            for (int i = 0; i < 3; i++) bt.AddChild(klipler[i], i);
            var cocuklar = bt.children;
            // her klibin döngü süresi türün kendi klibiyle aynı olsun: adım temposu değişmez, kaymasın
            for (int i = 0; i < cocuklar.Length; i++) cocuklar[i].timeScale = klipler[i].length / tabanDongu;
            bt.children = cocuklar;
            AssetDatabase.AddObjectToAsset(bt, c);
            walk.motion = bt;
            EditorUtility.SetDirty(c);
            sayac++;
            Debug.Log($"yuruyus cesitleri: {Path.GetFileName(yol)} taban {(taban ? taban.name : "-")} dongu {tabanDongu:F2} hizlar {string.Join("/", cocuklar.Select(x => x.timeScale.ToString("F2")))}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("yuruyus cesitleri kuruldu, durum sayisi " + sayac);
    }
}
