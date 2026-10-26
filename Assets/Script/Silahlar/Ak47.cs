using UnityEngine;
using StarterAssets;

// Ortak davranis SilahTemel'de. Burada sadece taramaliya ozel kisimlar:
// birikerek artan sekme, prosedurel geri tepme ve havuzlu kovanlar.
public class Ak47 : SilahTemel
{
    int kovanSırası;

    [Header("Sekme (Spread)")]
    public FirstPersonController playerController;
    public float minSpread = 0f;
    public float maxSpread = 4f;
    public float spreadPerShot = 0.6f;
    public float spreadRecoverySpeed = 3f;
    public float movementSpreadBonus = 2.5f;
    float currentSpread;

    [Header("Prosedürel Geri Tepme")]
    public float recoilKickDistance = 0.1f;
    public float maxRecoilOffset = 0.4f;
    public float recoilRecoverySpeed = 1f;
    float currentRecoilOffset;
    float lastAppliedRecoilOffset;

    [Header("Geri Tepme Yumuşatma (sadece görüntü)")]
    [Tooltip("Silah/eller hedef geri tepme payını bu sürede (sn) kritik sönümle takip eder: ani ışınlanma yok, yumuşak vuruş ve yumuşak oturma. 0 = eski davranış.")]
    public float recoilSmoothTime = 0.025f;
    [Tooltip("Her atışta eklenen çok kısa 'tak' darbesi (metre, geriye). Seri atışta silah canlı titrer. 0 = kapalı.")]
    public float shotPulse = 0.006f;
    [Tooltip("Darbenin sönme süresi (sn).")]
    public float shotPulseDecay = 0.05f;
    float recoilVelocity;
    float pulse;

    [Header("Silah (geri tepen obje)")]
    public Transform recoilTarget;
    public Vector3 recoilTargetAxis = new Vector3(0f, 0f, -1f);

    [Header("El (kemik kökü - eksen/ölçek farklı olabilir, dene ayarla)")]
    public Transform recoilHands;
    public Vector3 recoilHandsAxis = new Vector3(0f, 0f, -1f);
    public float recoilHandsScale = 1f;

    [Header("Kovan")]
    public GameObject Kovan_Point;
    public GameObject[] Kovan_Prefab;

    protected override void EkGirdi(bool durdu)
    {
        currentRecoilOffset = Mathf.MoveTowards(currentRecoilOffset, 0f, recoilRecoverySpeed * Time.deltaTime);

        if (!Input.GetKey(KeyCode.Mouse0) && !durdu)
        {
            currentSpread = Mathf.Max(currentSpread - spreadRecoverySpeed * Time.deltaTime, minSpread);
        }
    }

    // Havuzdaki kovanlari sirayla kullan.
    protected override void AtesSonrasi()
    {
        if (Kovan_Prefab == null || Kovan_Prefab.Length == 0) return;

        GameObject kovan = Kovan_Prefab[kovanSırası];
        kovan.SetActive(true);
        kovan.transform.position = Kovan_Point.transform.position;
        Rigidbody rb = kovan.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.AddRelativeForce(new Vector3(10f, 5f, 1f) * 60f);
        kovanSırası = (kovanSırası + 1) % Kovan_Prefab.Length;
    }

    void LateUpdate()
    {
        if (!silahAktif) return;

        // Hedef pay (currentRecoilOffset) atışta bir karede zıplıyor, sonra doğrusal iniyor. Ekranda
        // gördüğümüz pay ise ona kritik sönümle yetişir (+ her atışın kısa darbesi): vuruş birkaç karede
        // oturur, bitişte köşe yuvarlanır. Hedefin kendisi ve Inspector değerleri aynı.
        float dt = Time.deltaTime;
        pulse *= Mathf.Exp(-dt / Mathf.Max(0.001f, shotPulseDecay));
        float hedef = currentRecoilOffset + pulse;
        float gorunen = recoilSmoothTime > 0f
            ? KritikYay(lastAppliedRecoilOffset, hedef, ref recoilVelocity, recoilSmoothTime, dt)
            : hedef;
        float delta = gorunen - lastAppliedRecoilOffset;

        // Silah: Animator pozisyonuna dokunmuyor, o yüzden fark biriktirmek doğru çalışıyor.
        if (recoilTarget != null)
        {
            recoilTarget.localPosition += recoilTargetAxis.normalized * delta;
        }

        // Eller: NefesAI bu objenin pozisyonunu her karede kendi mutlak değerine sıfırlıyor
        // (nefes sallanması buradan geliyor). Fark eklemek yerine, o karede Animator'ın
        // bıraktığı temiz zemine, TOPLAM geri tepme payını direkt ekliyoruz.
        if (recoilHands != null)
        {
            recoilHands.localPosition += recoilHandsAxis.normalized * gorunen * recoilHandsScale;
        }

        lastAppliedRecoilOffset = gorunen;
    }

    // Kritik sönümlü yay (tam çözüm, aşma yok). Mathf.SmoothDamp yerine: deltaTime = 0 iken (oyun duraklatılınca)
    // SmoothDamp 0/0 = NaN üretebiliyor, burada dt <= 0 hiçbir şeyi değiştirmez.
    static float KritikYay(float x, float hedef, ref float v, float smoothTime, float dt)
    {
        if (dt <= 0f) return x;
        float w = 2f / Mathf.Max(0.0001f, smoothTime);
        float e = Mathf.Exp(-w * dt);
        float fark = x - hedef;
        float t = (v + w * fark) * dt;
        v = (v - w * t) * e;
        return hedef + (fark + t) * e;
    }

    public override void AtesEt()
    {
        AtesBaslat(false);

        bool hareketli = playerController == null || playerController.IsMoving;
        float effectiveSpread = currentSpread + (hareketli ? movementSpreadBonus : 0f);
        Vector3 atesYonu = SapmaliYon(effectiveSpread);

        currentSpread = Mathf.Min(currentSpread + spreadPerShot, maxSpread);
        currentRecoilOffset = Mathf.Min(currentRecoilOffset + recoilKickDistance, maxRecoilOffset);
        pulse = Mathf.Min(pulse + shotPulse, shotPulse * 2f);

        TekAtis(atesYonu);
    }
}
