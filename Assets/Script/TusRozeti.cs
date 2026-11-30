using TMPro;
using UnityEngine;

// tuş rozeti / ipucundaki tuş yazısı: atama değişince kendini günceller (HUD kaynak satırları, nasıl oynanır, ayarlar)
public class TusRozeti : MonoBehaviour
{
    public Tuslar.Eylem eylem;
    public string onEk = "", sonEk = "";
    TextMeshProUGUI yazi;

    public static TusRozeti Bagla(TextMeshProUGUI t, Tuslar.Eylem e, string onEk = "", string sonEk = "")
    {
        if (t == null) return null;
        var r = t.GetComponent<TusRozeti>();
        if (r == null) r = t.gameObject.AddComponent<TusRozeti>();
        r.eylem = e; r.onEk = onEk; r.sonEk = sonEk; r.yazi = t;
        r.Yaz();
        return r;
    }

    void OnEnable() { Tuslar.Degisti += Yaz; Yaz(); }
    void OnDisable() { Tuslar.Degisti -= Yaz; }

    void Yaz()
    {
        if (yazi == null) yazi = GetComponent<TextMeshProUGUI>();
        if (yazi != null) yazi.text = onEk + Tuslar.Ad(eylem) + sonEk;
    }
}
