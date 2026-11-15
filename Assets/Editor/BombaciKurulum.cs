using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// asker zombisini bombacı yapar: Soldier.controller'a Kos durumu + IK, prefaba BombaciAsker
public static class BombaciKurulum
{
    const string AskerYolu = "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab";
    const string KizYolu = "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab";
    const string AskerDenetleyici = "Assets/Animasyon/Soldier/Soldier.controller";
    const string KizDenetleyici = "Assets/Animasyon/LilGirl/Girl.controller";

    [MenuItem("Oyun/Zombi/Bombaci asker kur")]
    public static void Menu()
    {
        string s = Kur();
        Debug.Log("[Bombaci] " + s);
        EditorUtility.DisplayDialog("Bombaci asker", s, "Tamam");
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-bombaciOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "BombaciRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            File.WriteAllText(Path.Combine(cikti, "kurulum.txt"), Kur(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString(), Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    public static string Kur()
    {
        var sb = new StringBuilder();
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AskerDenetleyici);
        var kiz = AssetDatabase.LoadAssetAtPath<AnimatorController>(KizDenetleyici);
        if (ac == null || kiz == null) throw new Exception("denetleyici yok");

        // koşu klibi izci kızınkiyle aynı (Zombie Run)
        Motion kosu = kiz.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Run").motion;
        if (!ac.parameters.Any(p => p.name == "Kos")) { ac.AddParameter("Kos", AnimatorControllerParameterType.Bool); sb.AppendLine("Kos parametresi eklendi"); }

        var sm = ac.layers[0].stateMachine;
        AnimatorState Durum(string ad) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == ad);
        var yuru = Durum("Walk");
        var olum = Durum("Death");
        if (yuru == null || olum == null) throw new Exception("Walk / Death durumu yok");
        var kos = Durum("Kos");
        if (kos == null) { kos = sm.AddState("Kos", new Vector3(650f, 145f, 0f)); sb.AppendLine("Kos durumu eklendi"); }
        kos.motion = kosu;
        kos.writeDefaultValues = true;

        if (!yuru.transitions.Any(t => t.destinationState == kos))
        {
            var t = yuru.AddTransition(kos);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0.2f;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Kos");
        }
        if (!kos.transitions.Any(t => t.destinationState == yuru))
        {
            var t = kos.AddTransition(yuru);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0.2f;
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Kos");
        }
        if (!kos.transitions.Any(t => t.destinationState == olum))
        {
            var t = kos.AddTransition(olum);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0.1f;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Death");
        }

        // bombayı kaldıran kol için IK
        var katmanlar = ac.layers;
        katmanlar[0].iKPass = true;
        ac.layers = katmanlar;
        EditorUtility.SetDirty(ac);
        sb.AppendLine($"Soldier.controller: Kos <- {kosu.name}, IK acik");

        var kok = PrefabUtility.LoadPrefabContents(AskerYolu);
        try
        {
            var b = kok.GetComponent<BombaciAsker>();
            if (b == null) { b = kok.AddComponent<BombaciAsker>(); sb.AppendLine("BombaciAsker eklendi"); }
            var kizP = AssetDatabase.LoadAssetAtPath<GameObject>(KizYolu);
            var ck = kizP != null ? kizP.GetComponent<CiglikliKosucu>() : null;
            b.kukreme = ck != null && ck.ciglikSesi != null ? ck.ciglikSesi.clip : null;
            sb.AppendLine("kukreme: " + (b.kukreme != null ? b.kukreme.name : "yok"));
            PrefabUtility.SaveAsPrefabAsset(kok, AskerYolu);
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}
