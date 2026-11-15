using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// zombi vurus cesitleri (12.11): Saldiri / Saldiri2 durumlarina ayna (Ayna) ve tempo (VurusHizi) parametresi;
// Dusman ve GirisAktor her vurusta rastgele ayna + hiz verir, hepsi ayni anda ayni kolla vurmasin
public static class VurusCesitKurulum
{
    static readonly string[] ZombiAnimatorleri =
    {
        "Assets/Animasyon/Cop/Cop.controller", "Assets/Animasyon/Soldier/Soldier.controller", "Assets/Animasyon/Woman/Woman.controller",
        "Assets/Animasyon/LilGirl/Girl.controller", "Assets/Animasyon/Ghost/Ghost.controller", "Assets/Animasyon/Hulk/Hulk.controller",
    };

    [MenuItem("Oyun/Bakim (29.10)/Zombi vurus cesitleri (ayna + hiz)")]
    public static void Uygula()
    {
        int sayac = 0;
        foreach (var yol in ZombiAnimatorleri)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(yol);
            if (c == null) { Debug.LogWarning("animator yok " + yol); continue; }
            if (!c.parameters.Any(p => p.name == "Ayna")) c.AddParameter("Ayna", AnimatorControllerParameterType.Bool);
            if (!c.parameters.Any(p => p.name == "VurusHizi"))
            {
                c.AddParameter("VurusHizi", AnimatorControllerParameterType.Float);
                var ps = c.parameters;
                ps[ps.Length - 1].defaultFloat = 1f;
                c.parameters = ps;
            }
            foreach (var s in c.layers[0].stateMachine.states.Select(x => x.state))
            {
                if (s.name != "Saldiri" && s.name != "Saldiri2") continue;
                s.mirrorParameterActive = true;
                s.mirrorParameter = "Ayna";
                s.speedParameterActive = true;
                s.speedParameter = "VurusHizi";
                sayac++;
            }
            EditorUtility.SetDirty(c);
            Debug.Log("vurus cesitleri: " + Path.GetFileName(yol));
        }
        AssetDatabase.SaveAssets();
        Debug.Log("vurus cesitleri kuruldu, durum sayisi " + sayac);
    }
}
