using System;
using System.IO;
using UnityEngine;

// F12: ekran görüntüsü (Resimler\Protect The Zone); oyundaysa altta kısa bildirim, menüde / duraklatmada onay sesi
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
        bool resimlerde = true;
        try
        {
            klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Protect The Zone");
            Directory.CreateDirectory(klasor);
        }
        catch (Exception)
        {
            klasor = Path.Combine(Application.persistentDataPath, "EkranGoruntuleri");
            Directory.CreateDirectory(klasor);
            resimlerde = false;
        }
        // milisaniye: aynı saniyede alınan iki görüntü birbirinin üstüne yazmasın
        ScreenCapture.CaptureScreenshot(Path.Combine(klasor, "PTZ_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png"));
        // yazı bu karede görünmüyor (soluk başlıyor), görüntüye girmez; yedek klasöre yazıldıysa onu söyler
        GeriBildirimHUD.Bildir("F12", Dil.F("EKRAN GÖRÜNTÜSÜ KAYDEDİLDİ  ·  {0}", resimlerde ? Dil.T("Resimler > Protect The Zone") : Dil.T("oyunun kayıt klasörü > EkranGoruntuleri")));
        // menüde alt şerit yok, duraklatmada / bitiş panelinde gizli: en azından onay sesi duyulsun
        if (GameManager.Instance == null || GameManager.isGamePaused) AnaMenu.Ses(true);
    }
}
