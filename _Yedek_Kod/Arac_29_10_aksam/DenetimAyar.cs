using UnityEditor;
using UnityEngine;

// Gelistirme araci (sadece kopyada): oyun adi + varsayilan simge (Player Settings) API ile ayarlanir; ProjectSettings.asset
// farki sonra gercek projeye elle aktarilir.
public static class DenetimAyar
{
    public static void Run()
    {
        AssetDatabase.ImportAsset("Assets/Images/Simge/oyun_simgesi.png", ImportAssetOptions.ForceUpdate);
        var simge = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Simge/oyun_simgesi.png");
        Debug.Log("DenetimAyar simge: " + (simge != null ? simge.width + "x" + simge.height : "YOK"));
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { simge });
        PlayerSettings.productName = "Protect The Zone";
        AssetDatabase.SaveAssets();
        EditorApplication.Exit(simge != null ? 0 : 2);
    }
}
