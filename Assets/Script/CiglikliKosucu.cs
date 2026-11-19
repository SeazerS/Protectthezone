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
    [Tooltip("Animator ciglik bitince kendiliginden kosu klibine geciyorsa (bool yok) animator hizi bu olur; 0 = yurume klibi hizlandirilir.")]
    public float kosuKlibiAnimHizi = 0f;

    [Header("Ses ve Animasyon")]
    public AudioSource ciglikSesi;
    [Tooltip("Animator'daki ciglik state'ine gecisi tetikleyen Trigger parametresinin adi.")]
    public string ciglikTetikleyici = "Ciglik";

    [Header("Guvenlik")]
    [Tooltip("Animation Event bir sebeple calismazsa, zarar gormezlik en fazla bu kadar sure sonra kendiliginden kalkar.")]
    public float azamiCiglikSuresi = 4f;

    Dusman dusman;
    Animator animator;
    bool tetiklendiMi, bekliyor;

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
        if (tetiklendiMi || bekliyor) return;
        if (maksimumCan <= 0f || guncelCan <= 0f || dusman.OlduMu) return;

        // hemen değil, kare sonunda: pompalının aynı atıştaki saçmaları boşa gitmesin
        if (guncelCan / maksimumCan < esikYuzde) bekliyor = true;
    }

    void LateUpdate()
    {
        if (!bekliyor) return;
        bekliyor = false;
        if (dusman.OlduMu || tetiklendiMi) return;
        tetiklendiMi = true;
        CiglikBaslat();
    }

    void CiglikBaslat()
    {
        dusman.zararGormezMi = true;
        // çığlık atarken yerinde dursun, kayarak yürümesin
        dusman.Durdur(true);

        if (ciglikSesi != null) ciglikSesi.Play();
        if (animator != null) animator.SetTrigger(ciglikTetikleyici);

        Invoke(nameof(GuvenlikIcinBitir), azamiCiglikSuresi);
    }

    // çığlık animasyonunun sonundaki event
    public void CiglikBitti()
    {
        // boss girişindeki kükreme de bu olayı yolluyor: kendi çığlığımız değilse koşuya geçme
        if (!tetiklendiMi) return;
        CancelInvoke(nameof(GuvenlikIcinBitir));
        KosuyaGec();
    }

    void GuvenlikIcinBitir()
    {
        // boss videosunda donmuşken çığlık yarıda kesilmesin
        if (dusman.Donuk) { Invoke(nameof(GuvenlikIcinBitir), 0.1f); return; }
        KosuyaGec();
    }

    void KosuyaGec()
    {
        dusman.zararGormezMi = false;
        if (dusman.OlduMu) return;
        bool kendiKlibi = !string.IsNullOrEmpty(kosmaBoolu) && animator != null;
        if (!kendiKlibi && kosuKlibiAnimHizi > 0f) dusman.sabitAnimHizi = kosuKlibiAnimHizi;
        dusman.DisaridanHizUygula(kosmaHizCarpani);
        if (!dusman.SaldiriyorMu && !dusman.VuruyorMu) dusman.Durdur(false);

        if (kendiKlibi)
        {
            // vururken çığlık attıysa koşu durumuna geçmesin (yerinde koşuyordu)
            animator.SetBool(kosmaBoolu, !dusman.SaldiriyorMu && !dusman.VuruyorMu);
            // boss vururken öfkelendiyse vuruş hızı (1.25 / 1.5) çığlıktan sonra 1'e düşmesin
            dusman.AnimHiziAyarla(dusman.SaldiriyorMu || dusman.VuruyorMu ? dusman.saldiriHizi : 1f);
        }
    }
}
