using TMPro;
using UnityEngine;

// tuş rozeti / ipucundaki tuş yazısı: atama değişince kendini günceller (HUD kaynak satırları, nasıl oynanır, ayarlar)
public class TusRozeti : MonoBehaviour
{
    public Tuslar.Eylem eylem;
    public string onEk = "", sonEk = "";
    // 05.12: tuşlu cümle "{0}" yer tutuculu Türkçe kalıp; her yazışta Dil.F ile seçili dile çevrilir (söz dizimi dile göre değişiyor)
    public string kalip = "";
    TextMeshProUGUI yazi;

    public static TusRozeti Bagla(TextMeshProUGUI t, Tuslar.Eylem e, string onEk = "", string sonEk = "")
    {
        if (t == null) return null;
        var r = t.GetComponent<TusRozeti>();
        if (r == null) r = t.gameObject.AddComponent<TusRozeti>();
        r.eylem = e; r.onEk = onEk; r.sonEk = sonEk; r.kalip = ""; r.yazi = t;
        r.Yaz();
        return r;
    }

    public static TusRozeti BaglaKalip(TextMeshProUGUI t, Tuslar.Eylem e, string kalip)
    {
        var r = Bagla(t, e);
        if (r == null) return null;
        r.kalip = kalip ?? "";
        r.Yaz();
        return r;
    }

    void OnEnable() { Tuslar.Degisti += Yaz; Dil.Degisti += Yaz; Yaz(); }
    void OnDisable() { Tuslar.Degisti -= Yaz; Dil.Degisti -= Yaz; }

    void Yaz()
    {
        if (yazi == null) yazi = GetComponent<TextMeshProUGUI>();
        if (yazi == null) return;
        yazi.text = string.IsNullOrEmpty(kalip) ? onEk + Tuslar.Ad(eylem) + sonEk : Dil.F(kalip, Tuslar.Ad(eylem));
    }
}
