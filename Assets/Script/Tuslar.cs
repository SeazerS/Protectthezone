using System;
using UnityEngine;

// 24.11 (kullanıcı: "fener G tuşunda, silah gösterimi F tuşunda olsun; ayarlar sekmesini güncelle"): oyunun kendi tuşları tek yerden okunur,
// Ayarlar > TUŞLAR'dan değiştirilir (PlayerPrefs "Tus_<eylem>"). Hareket / zıplama / koşu / ateş / nişan / silah seçimi Input System'de ve
// sabit, onlar atanamaz. Bir tuş başka eyleme verilirse iki eylem yer değiştirir
public static class Tuslar
{
    public enum Eylem { Fener, Incele, Bomba, Etkilesim, Sarjor, Alarm }
    public static readonly string[] Adlar = { "El feneri", "Silahı incele", "Bomba", "Kutu al / onar", "Şarjör", "Alarmı sustur" };
    static readonly KeyCode[] Varsayilan = { KeyCode.G, KeyCode.F, KeyCode.T, KeyCode.E, KeyCode.R, KeyCode.M };
    // hareket, menü, silah seçimi, ateş / nişan, mola, ekran görüntüsü
    static readonly KeyCode[] Yasak =
    {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Space, KeyCode.LeftShift, KeyCode.RightShift, KeyCode.Escape, KeyCode.Return,
        KeyCode.KeypadEnter, KeyCode.F12, KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.LeftWindows, KeyCode.RightWindows,
    };

    static KeyCode[] tuslar;
    // ayarlar "KAYDET"le kaydedilmiş hali: KAPAT / ESC atamaları buna geri alır (25.11: tuşlar vazgeçilse de kalıyordu)
    static KeyCode[] kayitli;
    public static event Action Degisti;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Temizle() { tuslar = null; kayitli = null; Degisti = null; }

    static void Yukle()
    {
        if (tuslar != null) return;
        tuslar = new KeyCode[Varsayilan.Length];
        for (int i = 0; i < tuslar.Length; i++)
        {
            int v = PlayerPrefs.GetInt("Tus_" + (Eylem)i, (int)Varsayilan[i]);
            tuslar[i] = Enum.IsDefined(typeof(KeyCode), v) && Uygun((KeyCode)v) ? (KeyCode)v : Varsayilan[i];
        }
        if (kayitli == null) kayitli = (KeyCode[])tuslar.Clone();
    }

    // ayarlar kaydedildi: şimdiki atamalar kalıcı
    public static void Kaydet() { Yukle(); kayitli = (KeyCode[])tuslar.Clone(); }

    // ayarlardan kaydetmeden çıkıldı: son kaydedilene dön
    public static void GeriAl()
    {
        Yukle();
        if (kayitli == null) return;
        bool degisti = false;
        for (int i = 0; i < tuslar.Length; i++)
        {
            if (tuslar[i] == kayitli[i]) continue;
            tuslar[i] = kayitli[i];
            PlayerPrefs.SetInt("Tus_" + (Eylem)i, (int)tuslar[i]);
            degisti = true;
        }
        if (!degisti) return;
        PlayerPrefs.Save();
        Degisti?.Invoke();
    }

    public static KeyCode Al(Eylem e) { Yukle(); return tuslar[(int)e]; }
    public static KeyCode Fener => Al(Eylem.Fener);
    public static KeyCode Incele => Al(Eylem.Incele);
    public static KeyCode Bomba => Al(Eylem.Bomba);
    public static KeyCode Etkilesim => Al(Eylem.Etkilesim);
    public static KeyCode Sarjor => Al(Eylem.Sarjor);
    public static KeyCode Alarm => Al(Eylem.Alarm);
    public static KeyCode VarsayilanTus(Eylem e) => Varsayilan[(int)e];

    // eylemin ekrandaki adı, seçili dilde (Adlar Türkçe kalır)
    public static string EylemAdi(Eylem e) => Dil.T(Adlar[(int)e]);

    // ekranda gösterilen ad ("G", "SOL ALT", "FARE 4"), seçili dilde
    public static string Ad(Eylem e) => Yazi(Al(e));

    public static string Yazi(KeyCode k)
    {
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((int)(k - KeyCode.Alpha0)).ToString();
        if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return "NUM " + (int)(k - KeyCode.Keypad0);
        switch (k)
        {
            case KeyCode.LeftControl: return Dil.T("SOL CTRL");
            case KeyCode.RightControl: return Dil.T("SAĞ CTRL");
            case KeyCode.LeftAlt: return Dil.T("SOL ALT");
            case KeyCode.RightAlt: case KeyCode.AltGr: return "ALT GR";
            case KeyCode.Tab: return "TAB";
            case KeyCode.CapsLock: return "CAPS";
            case KeyCode.Backspace: return Dil.T("SİL");
            case KeyCode.BackQuote: return "\"";
            case KeyCode.Mouse2: return Dil.T("ORTA TIK");
            case KeyCode.Mouse3: return Dil.T("FARE 4");
            case KeyCode.Mouse4: return Dil.T("FARE 5");
            case KeyCode.Mouse5: return Dil.T("FARE 6");
            case KeyCode.Mouse6: return Dil.T("FARE 7");
            // KeyCode adı aynen basılınca "KEYPADMULTIPLY" tuş çipinden taşıyordu
            case KeyCode.KeypadMultiply: return "NUM *";
            case KeyCode.KeypadDivide: return "NUM /";
            case KeyCode.KeypadMinus: return "NUM -";
            case KeyCode.KeypadPlus: return "NUM +";
            case KeyCode.KeypadPeriod: return "NUM .";
            case KeyCode.KeypadEquals: return "NUM =";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.RightBracket: return "]";
            default: return k.ToString().ToUpperInvariant();
        }
    }

    public static bool Uygun(KeyCode k)
    {
        if (k == KeyCode.None || k >= KeyCode.JoystickButton0) return false;
        return Array.IndexOf(Yasak, k) < 0;
    }

    // atar; tuş başka eylemdeyse ikisi yer değiştirir. Atanamayan tuşta false
    public static bool Ata(Eylem e, KeyCode k)
    {
        Yukle();
        if (!Uygun(k)) return false;
        int i = (int)e;
        if (tuslar[i] == k) return true;
        for (int j = 0; j < tuslar.Length; j++)
            if (j != i && tuslar[j] == k) { tuslar[j] = tuslar[i]; PlayerPrefs.SetInt("Tus_" + (Eylem)j, (int)tuslar[j]); }
        tuslar[i] = k;
        PlayerPrefs.SetInt("Tus_" + e, (int)k);
        PlayerPrefs.Save();
        Degisti?.Invoke();
        return true;
    }

    public static void Sifirla()
    {
        Yukle();
        for (int i = 0; i < tuslar.Length; i++) { tuslar[i] = Varsayilan[i]; PlayerPrefs.DeleteKey("Tus_" + (Eylem)i); }
        PlayerPrefs.Save();
        Degisti?.Invoke();
    }

    // test: kayıttan yeniden oku
    public static void YenidenOku() { tuslar = null; Degisti?.Invoke(); }
}
