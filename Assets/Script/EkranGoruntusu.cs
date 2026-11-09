using System;
using System.IO;
using UnityEngine;

// F12: ekran görüntüsü (Resimler\Protect The Zone); oyundaysa altta kısa bildirim
public class EkranGoruntusu : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        if (Application.isBatchMode) return;
        var go = new GameObject("EkranGoruntusu");
        DontDestroyOnLoad(go);
        go.AddComponent<EkranGoruntusu>();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.F12)) return;
        string klasor;
        try
        {
            klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Protect The Zone");
            Directory.CreateDirectory(klasor);
        }
        catch (Exception)
        {
            klasor = Path.Combine(Application.persistentDataPath, "EkranGoruntuleri");
            Directory.CreateDirectory(klasor);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(klasor, "PTZ_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"));
        // yazı bu karede görünmüyor (soluk başlıyor), görüntüye girmez
        GeriBildirimHUD.Bildir("F12", "EKRAN GÖRÜNTÜSÜ KAYDEDİLDİ  ·  Resimler > Protect The Zone");
    }
}
