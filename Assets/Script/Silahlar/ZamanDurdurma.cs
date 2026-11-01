using UnityEngine;

// ağır öldürücü vuruşta zaman bir anlığına ağırlaşıyor; duraklatma / oyun sonu zamanı ele alınca karışmıyor
public class ZamanDurdurma : MonoBehaviour
{
    static ZamanDurdurma ornek;
    static float sonBitis = -10f;
    float bitis, toplam, olcek = 1f, yazilan = 1f;
    bool aktif;

    public static void Baslat(float sure, float olcek = 0.12f)
    {
        if (sure <= 0f || GameManager.isGamePaused) return;
        bool bizde = ornek != null && ornek.aktif;
        // art arda takılma gibi hissettirmesin
        if (!bizde && Time.unscaledTime - sonBitis < 0.25f) return;
        // başkası zamanı oynatıyorsa (duraklatma vb.) dokunma
        if (!bizde && !Mathf.Approximately(Time.timeScale, 1f)) return;
        if (ornek == null) ornek = new GameObject("ZamanDurdurma").AddComponent<ZamanDurdurma>();
        float yeniBitis = Time.unscaledTime + sure;
        if (bizde && yeniBitis <= ornek.bitis) return;
        ornek.bitis = yeniBitis;
        ornek.toplam = sure;
        ornek.olcek = Mathf.Clamp(olcek, 0.02f, 1f);
        ornek.aktif = true;
        ornek.Yaz(ornek.olcek);
    }

    void Yaz(float deger)
    {
        yazilan = deger;
        Time.timeScale = deger;
    }

    void Update()
    {
        if (!aktif) return;
        // duraklatma ya da oyun sonu zamanı aldı: ona bırak
        if (GameManager.isGamePaused || !Mathf.Approximately(Time.timeScale, yazilan)) { aktif = false; return; }
        float kalan = bitis - Time.unscaledTime;
        if (kalan <= 0f)
        {
            Yaz(1f);
            aktif = false;
            sonBitis = Time.unscaledTime;
            return;
        }
        // son üçte birde yumuşakça normale dönüyor
        float donus = toplam * 0.35f;
        Yaz(kalan < donus ? Mathf.Lerp(1f, olcek, kalan / donus) : olcek);
    }

    void OnDestroy()
    {
        if (aktif && !GameManager.isGamePaused && Mathf.Approximately(Time.timeScale, yazilan)) Time.timeScale = 1f;
        if (ornek == this) ornek = null;
    }
}
