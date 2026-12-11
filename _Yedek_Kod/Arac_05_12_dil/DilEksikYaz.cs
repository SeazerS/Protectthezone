using System;
using System.IO;
using System.Linq;
using UnityEditor;

// GECICI (sadece kopyada): -dilEksikOut <dosya> verilirse oyun calisirken Ingilizce tabloda bulunamayan yazilari (Dil.Eksikler) 5 sn'de bir dosyaya yazar
[InitializeOnLoad]
public static class DilEksikYaz
{
    static string yol;
    static double son;

    static DilEksikYaz()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dilEksikOut");
        if (i < 0 || i + 1 >= a.Length) return;
        yol = a[i + 1];
        EditorApplication.update += () =>
        {
            if (EditorApplication.timeSinceStartup - son < 5.0) return;
            son = EditorApplication.timeSinceStartup;
            Yaz();
        };
        EditorApplication.quitting += Yaz;
    }

    static void Yaz()
    {
        try
        {
            var liste = Dil.Eksikler.OrderBy(s => s).ToList();
            if (liste.Count == 0 && File.Exists(yol)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(yol));
            File.WriteAllLines(yol, liste.Select(s => s.Replace("\n", "\\n")));
        }
        catch { }
    }
}
