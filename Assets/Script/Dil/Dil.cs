using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// 05.12: oyun dili (Türkçe / İngilizce). Yazılar kodda Türkçe kalır, ekrana basılırken Dil.T ile çevrilir; çeviriler
// Resources/Dil/*.txt (satır: türkçe<TAB>ingilizce, \n = alt satır). Seçim ayarlarda, "Dil" anahtarında saklanır.
public static class Dil
{
    public enum Kod { TR = 0, EN = 1 }

    const string Anahtar = "Dil";
    static bool yuklendi;
    static Kod aktif;
    static Dictionary<string, string> trEn, enTr;
    static readonly HashSet<string> eksik = new HashSet<string>();

    // dil değişince (ayarlarda ok düğmesi ya da kaydet) açık yazılar yenilensin
    public static event Action Degisti;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { yuklendi = false; Degisti = null; eksik.Clear(); }

    public static Kod Aktif { get { Yukle(); return aktif; } }
    public static bool Ingilizce => Aktif == Kod.EN;

    // ilk açılışta sistem dili Türkçe ise Türkçe, değilse İngilizce; testte "-dil en" / "-dil tr" ile zorlanır
    static void Yukle()
    {
        if (yuklendi) return;
        yuklendi = true;
        string[] arg = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(arg, "-dil");
        if (i >= 0 && i + 1 < arg.Length) aktif = arg[i + 1].Trim().ToLowerInvariant() == "en" ? Kod.EN : Kod.TR;
        else if (PlayerPrefs.HasKey(Anahtar)) aktif = PlayerPrefs.GetInt(Anahtar, 0) == 1 ? Kod.EN : Kod.TR;
        else aktif = Application.systemLanguage == SystemLanguage.Turkish ? Kod.TR : Kod.EN;
    }

    public static string Ad(Kod k) => k == Kod.EN ? "ENGLISH" : "TÜRKÇE";

    // dili değiştirir (kaydet = kalıcı); yazılar Degisti ile yenilenir
    public static void Ayarla(Kod k, bool kaydet)
    {
        Yukle();
        if (kaydet) { PlayerPrefs.SetInt(Anahtar, k == Kod.EN ? 1 : 0); PlayerPrefs.Save(); }
        if (aktif == k) return;
        aktif = k;
        Degisti?.Invoke();
    }

    // kayıtlı dil (ayarlarda kapat'a basınca geri dönülecek olan)
    public static Kod Kayitli
    {
        get
        {
            Yukle();
            return PlayerPrefs.HasKey(Anahtar) ? (PlayerPrefs.GetInt(Anahtar, 0) == 1 ? Kod.EN : Kod.TR) : aktif;
        }
    }

    // Türkçe yazının etkin dildeki karşılığı; tabloda yoksa Türkçesi
    public static string T(string tr)
    {
        if (string.IsNullOrEmpty(tr) || !Ingilizce) return tr;
        TabloYukle();
        if (trEn.TryGetValue(tr, out string en)) return en;
        // zaten çevrilmiş gelen yazı (iki kez sarılmış) eksik sayılmasın
        if ((Application.isEditor || Debug.isDebugBuild) && !enTr.ContainsKey(tr)) eksik.Add(tr);
        return tr;
    }

    // biçimli yazı: anahtar {0} {1} yer tutuculu Türkçe kalıp ("DALGA {0}")
    public static string F(string trKalip, params object[] degerler)
    {
        string k = T(trKalip);
        try { return string.Format(Ingilizce ? CultureInfo.InvariantCulture : CultureInfo.CurrentCulture, k, degerler); }
        catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, trKalip, degerler); }
    }

    // ekrandaki yazıyı hedef dile çevirir (tablodaki birebir yazılar; sayılı yazılar kodda yeniden kurulur)
    public static bool Cevir(string metin, Kod hedef, out string sonuc)
    {
        sonuc = metin;
        if (string.IsNullOrEmpty(metin)) return false;
        TabloYukle();
        if (hedef == Kod.EN) return trEn.TryGetValue(metin, out sonuc) && sonuc != metin;
        return enTr.TryGetValue(metin, out sonuc) && sonuc != metin;
    }

    // testler için: İngilizcede tabloda bulunamayan yazılar
    public static IEnumerable<string> Eksikler => eksik;
    public static int TabloBoyu { get { TabloYukle(); return trEn.Count; } }

    static void TabloYukle()
    {
        if (trEn != null) return;
        trEn = new Dictionary<string, string>(1024);
        enTr = new Dictionary<string, string>(1024);
        foreach (var dosya in Resources.LoadAll<TextAsset>("Dil"))
        {
            if (dosya == null) continue;
            foreach (string satir in dosya.text.Split('\n'))
            {
                string s = satir.TrimEnd('\r');
                if (s.Length == 0 || s[0] == '#') continue;
                int sekme = s.IndexOf('\t');
                if (sekme <= 0) continue;
                string tr = Coz(s.Substring(0, sekme)), en = Coz(s.Substring(sekme + 1));
                if (en.Length == 0) continue;
                if (trEn.TryGetValue(tr, out string eski))
                {
                    if (eski != en && (Application.isEditor || Debug.isDebugBuild)) Debug.LogWarning("Dil: '" + tr + "' iki farklı çeviri (" + dosya.name + "): '" + eski + "' / '" + en + "'");
                    continue;
                }
                trEn[tr] = en;
                if (!enTr.ContainsKey(en)) enTr[en] = tr;
            }
        }
    }

    static string Coz(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var b = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length)
            {
                char n = s[++i];
                b.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
            }
            else b.Append(c);
        }
        return b.ToString();
    }
}
