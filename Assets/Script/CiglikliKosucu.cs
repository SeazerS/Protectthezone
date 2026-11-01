using UnityEngine;

// canı düşünce çığlık atıp koşmaya başlayan zombi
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
        dusman.zararGormezMi = true;

        if (ciglikSesi != null) ciglikSesi.Play();
        if (animator != null) animator.SetTrigger(ciglikTetikleyici);

        Invoke(nameof(GuvenlikIcinBitir), azamiCiglikSuresi);
    }

    // çığlık animasyonunun sonundaki event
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
            animator.speed = 1f;
        }
    }
}