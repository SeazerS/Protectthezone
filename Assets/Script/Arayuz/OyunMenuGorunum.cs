using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 21.11: oyun içi duraklatma paneli ana menünün diliyle: DEVAM ET amber levha, ANA MENÜ / ÇIKIŞ koyu çelik levha (sıra numarası, simge, ok),
// sağ üstteki dişli pahlı küçük düğme. Sahne değişmedi, GameManager.Start çağırır; ayar paneli SettingsManager.GorunumuGiydir'de giyinir
public static class OyunMenuGorunum
{
    public static void Kur(GameManager gm)
    {
        if (gm == null || gm.PausePanel == null) return;
        Transform p = gm.PausePanel.transform;
        var baslik = p.Find("Stopped") != null ? p.Find("Stopped").GetComponent<TextMeshProUGUI>() : null;
        TMP_FontAsset font = baslik != null ? baslik.font : null;
        if (baslik != null) baslik.characterSpacing = 6f;
        var devam = Dugme(p, "Continue", "DEVAM ET", MenuDugmesi.Tur.Birincil, MenuDugmesi.Simge.Oyna, 0, font);
        // DEVAM ET'in tık sesini ResumePanel çalıyor (ESC ile aynı ses): levha ikincisini çalmasın
        if (devam != null) devam.tikSesi = false;
        Dugme(p, "AnaMenu", "ANA MENÜ", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Menu, 1, font);
        Dugme(p, "Cıkıs", "ÇIKIŞ", MenuDugmesi.Tur.Ana, MenuDugmesi.Simge.Cikis, 2, font);
        // dişli: eski simge kapanır, pahlı küçük düğme kendi dişlisini ortaya çizer
        Transform ayar = p.Find("Settings");
        if (ayar != null)
        {
            Transform eskiIkon = ayar.Find("Ikon");
            if (eskiIkon != null) eskiIkon.gameObject.SetActive(false);
            if (ayar.TryGetComponent(out Button b)) MenuDugmesi.Kur(b, MenuDugmesi.Tur.Kucuk, MenuDugmesi.Simge.Ayarlar, 0, font);
        }
    }

    // adıyla, bulunamazsa yazısıyla (sahne yazısı İngilizceye çevrilmiş olabilir)
    static MenuDugmesi Dugme(Transform p, string ad, string yazi, MenuDugmesi.Tur tur, MenuDugmesi.Simge simge, int sira, TMP_FontAsset font)
    {
        Transform t = p.Find(ad);
        if (t == null)
        {
            foreach (var b in p.GetComponentsInChildren<Button>(true))
            {
                var y = b.GetComponentInChildren<TextMeshProUGUI>(true);
                if (y != null && (y.text == yazi || y.text == Dil.T(yazi))) { t = b.transform; break; }
            }
        }
        return t != null && t.TryGetComponent(out Button dugme) ? MenuDugmesi.Kur(dugme, tur, simge, sira, font) : null;
    }
}
