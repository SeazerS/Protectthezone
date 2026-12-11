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
    BossKukremesi kukreme;
    bool tetiklendiMi, bekliyor;
    float beklemeBas;
    // BossZombi: çığlık sırada bekliyorsa ayrıca kükretme
    public bool Bekliyor => bekliyor;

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
        if (guncelCan / maksimumCan < esikYuzde)
        {
            bekliyor = true;
            beklemeBas = Time.time;
            kukreme = GetComponent<BossKukremesi>();
        }
    }

    void LateUpdate()
    {
        if (!bekliyor) return;
        // 08.12 boss girişinde dünya donukken çığlık başlamasın, giriş bitince atsın
        if (dusman.Donuk && !dusman.OlduMu) return;
        // boss düzenli kükremesinin ortasındaysa bitmesini bekle (en çok 5 sn): aynı Roar durumu ve tetik, öfke çığlığı ikinci kez kayarak oynuyordu
        if (kukreme != null && !dusman.OlduMu && Time.time - beklemeBas < 5f
            && (kukreme.Kukruyor || (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Roar")))) return;
        // 24.11: evre çentiğinde sersemliyse öfke çığlığı sersemlik bitince (en çok 9 sn)
        if (!dusman.OlduMu && dusman.Sersem && Time.time - beklemeBas < 9f) return;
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

        // izci kızın çığlığı 2B'ydi: haritanın her yerinden kulağın dibindeymiş gibi geliyordu. Artık yönü belli, 10 m içinde yine tam (27.11)
        if (ciglikSesi != null && ciglikSesi.spatialBlend < 0.5f)
        {
            ciglikSesi.spatialBlend = 1f;
            ciglikSesi.rolloffMode = AudioRolloffMode.Logarithmic;
            ciglikSesi.minDistance = 10f;
            ciglikSesi.maxDistance = 120f;
            ciglikSesi.dopplerLevel = 0f;
        }
        if (ciglikSesi != null) ciglikSesi.Play();
        if (animator != null) animator.SetTrigger(ciglikTetikleyici);

        Invoke(nameof(GuvenlikIcinBitir), azamiCiglikSuresi);
    }

    // çığlık animasyonunun sonundaki event
    public void CiglikBitti()
    {
        // boss girişindeki kükreme de bu olayı yolluyor: kendi çığlığımız değilse koşuya geçme.
        // 25.11: düzenli kükremeler de aynı olayı yolluyor; koşuya bir kez geçilir (her kükremede sersemliği / son mermi korumasını bozuyordu)
        if (!tetiklendiMi || kostu) return;
        CancelInvoke(nameof(GuvenlikIcinBitir));
        KosuyaGec();
    }

    void GuvenlikIcinBitir()
    {
        if (kostu) return;
        // boss videosunda donmuşken çığlık yarıda kesilmesin
        if (dusman.Donuk) { Invoke(nameof(GuvenlikIcinBitir), 0.1f); return; }
        KosuyaGec();
    }

    bool kostu;

    void KosuyaGec()
    {
        kostu = true;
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
