using System;
using System.IO;
using UnityEditor;

// GECICI (sadece kopyada): Denge_Tablosu.txt'yi DengeKurulum'dan yeniden uretir ve -tyOut klasorune kopyalar (gercek projeye elle tasinir).
// Unity -batchmode -projectPath <kopya> -executeMethod TabloYaz.Run -tyOut <klasor>
public static class TabloYaz
{
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-tyOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "E:/ptz_out/tablo";
        Directory.CreateDirectory(cikti);
        int hata = 0;
        string not = "";
        try
        {
            DengeKurulum.TabloMenu();
            const string yol = "Assets/Data/Denge_Tablosu.txt";
            if (File.Exists(yol)) { File.Copy(yol, Path.Combine(cikti, "Denge_Tablosu.txt"), true); not = "TAMAM tablo yazildi: " + new FileInfo(yol).Length + " bayt"; }
            else { hata++; not = "HATA tablo dosyasi yok"; }
        }
        catch (Exception e) { hata++; not = "ISTISNA " + e; }
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), not + "\nBITTI hata=" + hata + "\n");
        EditorApplication.Exit(hata);
    }
}
