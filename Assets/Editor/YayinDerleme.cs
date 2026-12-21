using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

// 18.12 kullanıcı: "build alma işlemini uygun bir şekilde tasarla ve al; simgeyi kendine özgü tasarla; marka olarak WinterAp kullan".
// Oyun > Derleme > Windows yayın derlemesi: ön denetim -> Windows 64 bit derleme -> exe künyesi (WinterAp) -> exe doğrulaması ->
// zip (DoNotShip hariç, açılıp sha1 karşılaştırılır) -> rapor. Çıktı proje klasörünün yanındaki Derlemeler\ klasörüne.
// Komut satırı: -executeMethod YayinDerleme.Komut [-ydKok <klasör>]
public static class YayinDerleme
{
    public const string Sirket = "WinterAp", Urun = "Protect The Zone", Surum = "1.0";
    public const string SimgeYolu = "Assets/Images/Simge/oyun_simgesi.png";
    static readonly string[] Sahneler = { "Assets/Scenes/AnaMenu.unity", "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" };

    public sealed class Sonuc
    {
        public bool basarili;
        public string klasor, zip, rapor;
        public readonly List<string> satirlar = new List<string>();
        public int hata;
        public void Yaz(bool tamam, string s) { satirlar.Add((tamam ? "TAMAM " : "HATA  ") + s); if (!tamam) hata++; }
        public void Bilgi(string s) => satirlar.Add("BILGI " + s);
    }

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    // proje klasörünün yanında: ...\Protectthezone\Derlemeler
    public static string VarsayilanKok() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Derlemeler"));

    [MenuItem("Oyun/Derleme/Windows yayın derlemesi")]
    public static void MenudenDerle()
    {
        var s = Derle(VarsayilanKok());
        EditorUtility.DisplayDialog("Yayın derlemesi", s.basarili ? $"Derleme hazır:\n{s.zip}\n\nRapor: {s.rapor}" : $"Derleme durdu ({s.hata} hata).\nRapor: {s.rapor}", "Tamam");
        if (s.basarili) EditorUtility.RevealInFinder(s.zip);
    }

    [MenuItem("Oyun/Derleme/Yalnız ön denetim")]
    public static void MenudenDenetle()
    {
        var s = new Sonuc();
        Denetle(s, false);
        Debug.Log("YayinDerleme ön denetim:\n" + string.Join("\n", s.satirlar));
        EditorUtility.DisplayDialog("Ön denetim", s.hata == 0 ? "Sorun yok, derlemeye hazır." : $"{s.hata} sorun var, ayrıntı Console'da.", "Tamam");
    }

    public static void Komut()
    {
        var s = Derle(Arg("-ydKok") ?? VarsayilanKok());
        EditorApplication.Exit(s.basarili ? 0 : 2);
    }

    public static Sonuc Derle(string kok)
    {
        var s = new Sonuc();
        string damga = DateTime.Now.ToString("yyyy-MM-dd_HHmm");
        s.klasor = Path.Combine(kok, $"ProtectTheZone_v{Surum}_{damga}");
        Directory.CreateDirectory(s.klasor);
        s.rapor = Path.Combine(s.klasor, "derleme_raporu.txt");
        s.Bilgi($"{Urun} v{Surum} - {Sirket} - {DateTime.Now:yyyy-MM-dd HH:mm} - Unity {Application.unityVersion}");
        try
        {
            Denetle(s, true);
            if (s.hata > 0) { s.Bilgi("ön denetim geçmedi, derleme yapılmadı"); return Bitir(s); }

            string oyun = Path.Combine(s.klasor, Urun);
            string exe = Path.Combine(oyun, Urun + ".exe");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Sahneler, locationPathName = exe, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            var o = r.summary;
            s.Yaz(o.result == BuildResult.Succeeded && o.totalErrors == 0, $"derleme {o.result}, {o.totalTime.TotalSeconds:F0} sn, {o.totalSize / 1048576} MB, hata {o.totalErrors}, uyarı {o.totalWarnings}");
            foreach (var adim in r.steps)
                foreach (var m in adim.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Warning)
                        s.Bilgi($"[{m.type}] {adim.name}: {m.content.Split('\n')[0]}");
            if (o.result != BuildResult.Succeeded) return Bitir(s);

            ExeKunyesi(exe, s);
            ExeDenetle(exe, s);
            if (s.hata > 0) return Bitir(s);
            s.zip = Path.Combine(s.klasor, $"ProtectTheZone_v{Surum}_Windows.zip");
            Paketle(oyun, s.zip, s);
        }
        catch (Exception e) { s.Yaz(false, "beklenmeyen hata: " + e); }
        return Bitir(s);
    }

    static Sonuc Bitir(Sonuc s)
    {
        s.basarili = s.hata == 0 && s.zip != null && File.Exists(s.zip);
        s.satirlar.Add(s.basarili ? "BITTI hata=0" : $"BITTI hata={s.hata}");
        File.WriteAllText(s.rapor, string.Join("\r\n", s.satirlar) + "\r\n", new UTF8Encoding(true));
        Debug.Log("YayinDerleme: " + (s.basarili ? s.zip : "durdu, rapor " + s.rapor));
        return s;
    }

    // ---------------------------------------------------------------- ön denetim
    static void Denetle(Sonuc s, bool duzelt)
    {
        // marka, ürün, sürüm: farklıysa düzeltilir (yazılır)
        if (duzelt)
        {
            if (PlayerSettings.companyName != Sirket) { s.Bilgi($"şirket adı '{PlayerSettings.companyName}' -> {Sirket}"); PlayerSettings.companyName = Sirket; }
            if (PlayerSettings.productName != Urun) { s.Bilgi($"ürün adı '{PlayerSettings.productName}' -> {Urun}"); PlayerSettings.productName = Urun; }
            if (PlayerSettings.bundleVersion != Surum) { s.Bilgi($"sürüm '{PlayerSettings.bundleVersion}' -> {Surum}"); PlayerSettings.bundleVersion = Surum; }
        }
        s.Yaz(PlayerSettings.companyName == Sirket && PlayerSettings.productName == Urun && PlayerSettings.bundleVersion == Surum,
            $"künye: şirket {PlayerSettings.companyName}, ürün {PlayerSettings.productName}, sürüm {PlayerSettings.bundleVersion}");

        // simge: varsayılan simge oyunun simgesi; içe aktarma kayıpsız, saydam kenar temiz
        var simge = AssetDatabase.LoadAssetAtPath<Texture2D>(SimgeYolu);
        if (simge != null && duzelt)
        {
            var ti = AssetImporter.GetAtPath(SimgeYolu) as TextureImporter;
            if (ti != null && (ti.textureCompression != TextureImporterCompression.Uncompressed || !ti.alphaIsTransparency || ti.mipmapEnabled))
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                ti.SaveAndReimport();
                s.Bilgi("simge içe aktarma: sıkıştırmasız, saydam kenar, mipmap yok");
            }
            var simdiki = PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown);
            if (simdiki == null || simdiki.Length == 0 || simdiki[0] != simge) { PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { simge }); s.Bilgi("varsayılan simge ayarlandı"); }
        }
        var ikon = PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown);
        s.Yaz(simge != null && ikon != null && ikon.Length > 0 && ikon[0] == simge, $"simge {SimgeYolu} ({(simge != null ? simge.width + "x" + simge.height : "yok")})");

        // sahneler: üçü de var, sırası AnaMenu ilk
        var eksik = Sahneler.Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) == null).ToList();
        s.Yaz(eksik.Count == 0, "sahneler: " + string.Join(", ", Sahneler.Select(Path.GetFileNameWithoutExtension)) + (eksik.Count > 0 ? " EKSİK " + string.Join(",", eksik) : ""));

        // test kodu oyuna girmesin
        var testTur = new[] { "OtoTest07", "PembeIzleyici07" }.Where(t => AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "Assembly-CSharp").Any(a => a.GetType(t) != null)).ToList();
        s.Yaz(testTur.Count == 0 && !AssetDatabase.IsValidFolder("Assets/Script/_OtoTest"), "oyun kodunda test kancası yok" + (testTur.Count > 0 ? ": " + string.Join(",", testTur) : ""));

        // URP kalite varlıkları: LOD geçiş titreşim dokuları boşsa player'da her karede hata (07.12'de Low / Very Low siyah ekran)
        var bos = new List<string>();
        var urp = Directory.Exists("Assets/Settings") ? Directory.GetFiles("Assets/Settings", "*_PipelineAsset.asset") : new string[0];
        foreach (var p in urp)
        {
            string t = File.ReadAllText(p);
            foreach (var alan in new[] { "blueNoise64LTex", "bayerMatrixTex" })
            {
                int i = t.IndexOf(alan + ": {fileID: ", StringComparison.Ordinal);
                if (i < 0 || t.Substring(i + alan.Length + 11).StartsWith("0}")) bos.Add(Path.GetFileName(p) + ":" + alan);
            }
        }
        s.Yaz(urp.Length > 0 && bos.Count == 0, $"URP kalite varlıkları {urp.Length}: boş doku {bos.Count} {string.Join(",", bos)}");

        // ses açık (kopyalardaki test ayarı kapatır), geliştirme derlemesi ve katı varyant kapalı
        var am = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset").FirstOrDefault();
        bool sesKapali = am != null && new SerializedObject(am).FindProperty("m_DisableAudio")?.boolValue == true;
        s.Yaz(!sesKapali, "ses açık");
        if (duzelt)
        {
            EditorUserBuildSettings.development = false;
            var sp = typeof(PlayerSettings).GetProperty("strictShaderVariantMatching");
            if (sp != null && (bool)sp.GetValue(null)) sp.SetValue(null, false);
        }
        s.Yaz(!EditorUserBuildSettings.development, "geliştirme derlemesi kapalı");
        s.Bilgi($"betik {PlayerSettings.GetScriptingBackend(BuildTargetGroup.Standalone)}, renk uzayı {PlayerSettings.colorSpace}, tam ekran {PlayerSettings.fullScreenMode} {PlayerSettings.defaultScreenWidth}x{PlayerSettings.defaultScreenHeight}, tek kopya {PlayerSettings.forceSingleInstance}");
    }

    // ---------------------------------------------------------------- exe künyesi (Unity Mono derlemesinde exe'nin sürüm bilgisi boş kalıyor)
    const ushort Dil = 0x0409, KodSayfa = 0x04B0;
    static readonly IntPtr RT_VERSION = (IntPtr)16, RT_GROUP_ICON = (IntPtr)14;

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr BeginUpdateResource(string dosya, bool hepsiniSil);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool UpdateResource(IntPtr h, IntPtr tur, IntPtr ad, ushort dil, byte[] veri, uint boy);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool EndUpdateResource(IntPtr h, bool vazgec);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string dosya, IntPtr h, uint bayrak);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool FreeLibrary(IntPtr h);
    delegate bool DilGeri(IntPtr m, IntPtr tur, IntPtr ad, ushort dil, IntPtr p);
    delegate bool AdGeri(IntPtr m, IntPtr tur, IntPtr ad, IntPtr p);
    [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "EnumResourceLanguagesW")] static extern bool EnumResourceLanguages(IntPtr m, IntPtr tur, IntPtr ad, DilGeri g, IntPtr p);
    [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "EnumResourceNamesW")] static extern bool EnumResourceNames(IntPtr m, IntPtr tur, AdGeri g, IntPtr p);
    const uint DataFile = 0x2;

    static void ExeKunyesi(string exe, Sonuc s)
    {
        var t = DateTime.Now;
        ushort ana = 1, alt = 0;
        var p = Surum.Split('.');
        if (p.Length > 0) ushort.TryParse(p[0], out ana);
        if (p.Length > 1) ushort.TryParse(p[1], out alt);
        // dosya sürümü: ana.alt.yıl.ayGün (aynı gün iki derleme aynı numarayı alır)
        ushort yil = (ushort)t.Year, ayGun = (ushort)(t.Month * 100 + t.Day);
        string dosyaSurum = $"{ana}.{alt}.{yil}.{ayGun}";
        var dizgi = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("CompanyName", Sirket),
            new KeyValuePair<string, string>("FileDescription", Urun),
            new KeyValuePair<string, string>("FileVersion", dosyaSurum),
            new KeyValuePair<string, string>("InternalName", Urun),
            new KeyValuePair<string, string>("LegalCopyright", $"© {t.Year} {Sirket}. Tüm hakları saklıdır."),
            new KeyValuePair<string, string>("OriginalFilename", Urun + ".exe"),
            new KeyValuePair<string, string>("ProductName", Urun),
            new KeyValuePair<string, string>("ProductVersion", Surum),
        };
        byte[] veri = SurumBilgisi(ana, alt, yil, ayGun, dizgi);

        // eski sürüm bilgisini (Unity'ninki) sil, yenisini yaz
        var diller = new List<ushort>();
        IntPtr m = LoadLibraryEx(exe, IntPtr.Zero, DataFile);
        if (m != IntPtr.Zero)
        {
            EnumResourceLanguages(m, RT_VERSION, (IntPtr)1, (a, b, c, d, e) => { diller.Add(d); return true; }, IntPtr.Zero);
            FreeLibrary(m);
        }
        IntPtr h = BeginUpdateResource(exe, false);
        if (h == IntPtr.Zero) { s.Yaz(false, "exe künyesi: dosya açılamadı (" + Marshal.GetLastWin32Error() + ")"); return; }
        bool ok = true;
        foreach (var d in diller) ok &= UpdateResource(h, RT_VERSION, (IntPtr)1, d, null, 0);
        ok &= UpdateResource(h, RT_VERSION, (IntPtr)1, Dil, veri, (uint)veri.Length);
        ok &= EndUpdateResource(h, !ok);
        s.Yaz(ok, $"exe künyesi yazıldı: {Sirket} / {Urun} / {dosyaSurum} (eski {diller.Count} kayıt silindi)");
    }

    static void Hizala(BinaryWriter w) { while (w.BaseStream.Position % 4 != 0) w.Write((byte)0); }

    static void Blok(BinaryWriter w, string anahtar, ushort degerBoyu, ushort tur, Action deger, Action cocuklar)
    {
        Hizala(w);
        long bas = w.BaseStream.Position;
        w.Write((ushort)0);
        w.Write(degerBoyu);
        w.Write(tur);
        w.Write(Encoding.Unicode.GetBytes(anahtar + "\0"));
        Hizala(w);
        deger?.Invoke();
        cocuklar?.Invoke();
        long son = w.BaseStream.Position;
        w.BaseStream.Position = bas;
        w.Write((ushort)(son - bas));
        w.BaseStream.Position = son;
    }

    static byte[] SurumBilgisi(ushort ana, ushort alt, ushort yil, ushort ayGun, List<KeyValuePair<string, string>> dizgi)
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        uint ms1 = (uint)(ana << 16 | alt), ls1 = (uint)(yil << 16 | ayGun);
        Blok(w, "VS_VERSION_INFO", 52, 0, () =>
        {
            w.Write(0xFEEF04BDu); w.Write(0x00010000u);
            w.Write(ms1); w.Write(ls1);   // dosya sürümü
            w.Write(ms1); w.Write(0u);    // ürün sürümü ana.alt
            w.Write(0x3Fu); w.Write(0u);  // bayrak maskesi, bayraklar
            w.Write(0x00040004u);         // VOS_NT_WINDOWS32
            w.Write(1u); w.Write(0u);     // VFT_APP
            w.Write(0u); w.Write(0u);     // tarih
        }, () =>
        {
            Blok(w, "StringFileInfo", 0, 1, null, () =>
                Blok(w, $"{Dil:X4}{KodSayfa:X4}", 0, 1, null, () =>
                {
                    foreach (var kv in dizgi)
                        Blok(w, kv.Key, (ushort)(kv.Value.Length + 1), 1, () => w.Write(Encoding.Unicode.GetBytes(kv.Value + "\0")), null);
                }));
            Blok(w, "VarFileInfo", 0, 1, null, () =>
                Blok(w, "Translation", 4, 0, () => { w.Write(Dil); w.Write(KodSayfa); }, null));
        });
        return ms.ToArray();
    }

    static void ExeDenetle(string exe, Sonuc s)
    {
        var v = FileVersionInfo.GetVersionInfo(exe);
        s.Yaz(v.CompanyName == Sirket && v.ProductName == Urun && v.ProductVersion == Surum && v.LegalCopyright != null && v.LegalCopyright.Contains(Sirket),
            $"exe künyesi okundu: şirket '{v.CompanyName}', ürün '{v.ProductName}', sürüm {v.ProductVersion} / {v.FileVersion}, telif '{v.LegalCopyright}'");
        int simge = 0;
        IntPtr m = LoadLibraryEx(exe, IntPtr.Zero, DataFile);
        if (m != IntPtr.Zero) { EnumResourceNames(m, RT_GROUP_ICON, (a, b, c, d) => { simge++; return true; }, IntPtr.Zero); FreeLibrary(m); }
        s.Yaz(simge > 0, $"exe simgesi: {simge} simge grubu");
    }

    // ---------------------------------------------------------------- paket
    static string Ozet(Stream st) { using (var h = SHA1.Create()) return BitConverter.ToString(h.ComputeHash(st)).Replace("-", ""); }

    static void Paketle(string oyun, string zip, Sonuc s)
    {
        var dosyalar = Directory.GetFiles(oyun, "*", SearchOption.AllDirectories)
            .Where(f => !f.Substring(oyun.Length).Split(Path.DirectorySeparatorChar).Any(p => p.EndsWith("_DoNotShip", StringComparison.Ordinal)))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
        int disarida = Directory.GetFiles(oyun, "*", SearchOption.AllDirectories).Length - dosyalar.Count;
        var liste = new StringBuilder();
        var kaynak = new Dictionary<string, string>();
        if (File.Exists(zip)) File.Delete(zip);
        using (var za = ZipFile.Open(zip, ZipArchiveMode.Create))
            foreach (var f in dosyalar)
            {
                string ad = Urun + "/" + f.Substring(oyun.Length + 1).Replace('\\', '/');
                string oz; using (var st = File.OpenRead(f)) oz = Ozet(st);
                kaynak[ad] = oz;
                liste.Append(oz).Append("  ").Append(ad).Append("\r\n");
                var e = za.CreateEntry(ad, System.IO.Compression.CompressionLevel.Optimal);
                using (var giris = File.OpenRead(f)) using (var cikis = e.Open()) giris.CopyTo(cikis);
            }
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(zip), "SHA1SUMS.txt"), liste.ToString());
        // doğrulama: zip'teki her dosya açılıp kaynakla karşılaştırılır
        int fark = 0, sayi = 0;
        using (var za = ZipFile.OpenRead(zip))
            foreach (var e in za.Entries)
            {
                sayi++;
                string oz; using (var st = e.Open()) oz = Ozet(st);
                if (!kaynak.TryGetValue(e.FullName, out var k) || k != oz) fark++;
            }
        long boy = new FileInfo(zip).Length;
        s.Yaz(fark == 0 && sayi == dosyalar.Count, $"zip {Path.GetFileName(zip)}: {sayi} dosya, {boy / 1048576f:F1} MB, sha1 farkı {fark}, dışarıda bırakılan (DoNotShip) {disarida}");
        s.Yaz(boy < 1000L * 1000 * 1000, "zip itch'in 1 GB sınırının altında");
    }
}
