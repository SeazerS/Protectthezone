using UnityEngine;

// Dusman.cs'in YANINA, sadece bu davranisi istedigin zombi prefablarina
// EKLENECEK ayri bir component. Normal zombilerde bu script hic olmaz.
//
// Akis: can, esigin ALTINA dusunce -> ciglik sesi + ciglik animasyonu oynar
// -> animasyon BITTIGINDE (Animation Event ile, asagidaki CiglikBitti()
// cagrilarak) zombi hedefe dogru kosmaya baslar.
[RequireComponent(typeof(Dusman))]
public class CiglikliKosucu : MonoBehaviour
{
    [Header("Esik")]
    [Tooltip("Can, maksimumun bu yuzdesinin ALTINA dustugunde ciglik tetiklenir.")]
    public float esikYuzde = 0.6f;

    [Header("Kosma")]
    [Tooltip("Ciglik bittiginde zombinin KENDI normal hizina gore kac kat hizlanacagi.")]
    public float kosmaHizCarpani = 1.8f;
    [Tooltip("Opsiyonel: Animator'da ayri bir kosu klibine gecen bool parametre (orn. \"Kos\"). " +
             "Bos birakilirsa yurume animasyonu hizlandirilarak kosu yapilir.")]
    public string kosmaBoolu = "";

    [Header("Ses ve Animasyon")]
    public AudioSource ciglikSesi;
    [Tooltip("Animator'daki ciglik state'ine gecisi tetikleyen Trigger parametresinin adi.")]
    public string ciglikTetikleyici = "Ciglik";

    [Header("Guvenlik")]
    [Tooltip("Animation Event bir sebeple calismazsa, zarar gormezlik en fazla bu kadar sure sonra kendiliginden kalkar.")]
    public float azamiCiglikSuresi = 4f;

    Dusman dusman;
    Animator animator;
    bool tetiklendiMi;

    void Awake()
    {
        dusman = GetComponent<Dusman>();
        animator = GetComponent<Animator>();
    }

    void OnEnable()
    {
        dusman.CanDegisti += CanDegistiginde;
    }

    void OnDisable()
    {
        dusman.CanDegisti -= CanDegistiginde;
    }

    void CanDegistiginde(float guncelCan, float maksimumCan)
    {
        if (tetiklendiMi) return;
        if (maksimumCan <= 0f) return;

        if (guncelCan / maksimumCan < esikYuzde)
        {
            tetiklendiMi = true;
            CiglikBaslat();
        }
    }

    void CiglikBaslat()
    {
        // Ciglik sirasinda oldurulup kosma anina hic gecememesi tutarsiz
        // duruyordu - bu sure boyunca hasar tamamen yok sayilir.
        dusman.zararGormezMi = true;

        if (ciglikSesi != null) ciglikSesi.Play();
        if (animator != null) animator.SetTrigger(ciglikTetikleyici);

        // Kosma, ciglik animasyonu BITTIGINDE baslamali - o yuzden burada
        // hemen baslatmiyoruz. Ciglik klibinin SONUNA, CiglikBitti()'yi
        // cagiran bir Animation Event eklemen gerekiyor (SarjorSound() icin
        // silahlara eklediğin event gibi).

        // Event bir sebeple calismazsa zombi kalici olarak olumsuz kalmasin diye.
        Invoke(nameof(GuvenlikIcinBitir), azamiCiglikSuresi);
    }

    // Ciglik animasyon klibinin EN SONUNA Animation Event olarak ekle.
    public void CiglikBitti()
    {
        CancelInvoke(nameof(GuvenlikIcinBitir));
        KosuyaGec();
    }

    void GuvenlikIcinBitir()
    {
        KosuyaGec();
    }

    void KosuyaGec()
    {
        dusman.zararGormezMi = false;
        dusman.DisaridanHizUygula(kosmaHizCarpani);

        if (!string.IsNullOrEmpty(kosmaBoolu) && animator != null)
        {
            animator.SetBool(kosmaBoolu, true);
            // Ayri kosu klibi zaten kosu hizina gore yapildi - yurume gibi
            // hizlandirilirsa bacaklar yerde kayar gibi cok hizli oynar.
            animator.speed = 1f;
        }
    }
}