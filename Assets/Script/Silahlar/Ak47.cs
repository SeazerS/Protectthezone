using UnityEngine;
using StarterAssets;

// keleşe özel: seri atış deseni, sekme, kovanlar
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
    [Tooltip("Rastgele dagilmanin carpani. Seri atisin asil zorlugu artik kamera kalkisi (namlu tirmanir, fareyle " +
             "asagi cekerek telafi edilir); rastgele dagilma eskisinin bu kadari.")]
    [Range(0f, 1f)] public float dagilmaCarpani = 0.45f;
    float currentSpread;

    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 0.8f, dikeyRastgele = 0.12f, yatay = 0.45f, toparlanma = 0.65f, darbe = 0.12f, darbeYatma = 0.08f,
        geri = 0.018f, yukari = 0.003f, aci = 1.2f, yanAci = 0.2f, yatma = 0.4f, vurusSuresi = 0.035f, oturmaSuresi = 0.11f,
        birikimArtisi = 0.12f, birikimGeri = 0.02f, birikimAci = 1.6f,
        namluBoyu = 1f, izAraligi = 2, izBoyu = 0.38f,
    };
    protected override GeriTepme Tepme => tepme;
    float desenTohumu;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 4f, kafaSavrulma = 9f, olumItmesi = 0.3f, olumSavrulma = 12f, isaretAgirligi = 0.25f,
    };
    public override VurusHissi Vurus => vurus;
    public override float GorunenSapma => (currentSpread + (playerController == null || playerController.IsMoving ? movementSpreadBonus : 0f)) * dagilmaCarpani;

    [Header("Kovan")]
    public GameObject Kovan_Point;
    public GameObject[] Kovan_Prefab;

    protected override void EkGirdi(bool durdu)
    {
        if (!Input.GetKey(KeyCode.Mouse0) && !durdu)
        {
            currentSpread = Mathf.Max(currentSpread - spreadRecoverySpeed * Time.deltaTime, minSpread);
        }
    }

    protected override void AtesSonrasi()
    {
        if (Kovan_Prefab == null || Kovan_Prefab.Length == 0) return;

        GameObject kovan = Kovan_Prefab[kovanSırası];
        kovan.SetActive(true);
        // dönüşü sıfırla: yere düşmüş kovan eski dönüşüyle rastgele yöne fırlıyordu; mermi ışını da kovana takılmasın
        kovan.transform.SetPositionAndRotation(Kovan_Point.transform.position, Kovan_Point.transform.rotation);
        kovan.layer = 2;
        Rigidbody rb = kovan.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.AddRelativeForce(new Vector3(10f, 5f, 1f) * 60f);
        kovanSırası = (kovanSırası + 1) % Kovan_Prefab.Length;
    }

    // uzun seride namlu bir yöne kaçıyor
    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        if (seri == 0) desenTohumu = Random.value * 100f;
        float dikeyCarpan = seri == 0 ? 0.55f : seri == 1 ? 0.8f : seri < 10 ? 1f : 0.65f;
        float desen = (Mathf.PerlinNoise(desenTohumu, seri * 0.33f) * 2f - 1f) * 1.6f * Mathf.Clamp01(seri / 5f);
        return new Vector2(t.dikey * dikeyCarpan + Random.Range(-t.dikeyRastgele, t.dikeyRastgele),
                           t.yatay * (desen + Random.Range(-0.15f, 0.15f)));
    }

    public override void AtesEt()
    {
        AtesBaslat(false);

        bool hareketli = playerController == null || playerController.IsMoving;
        float effectiveSpread = (currentSpread + (hareketli ? movementSpreadBonus : 0f)) * dagilmaCarpani;
        Vector3 atesYonu = SapmaliYon(effectiveSpread);

        currentSpread = Mathf.Min(currentSpread + spreadPerShot, maxSpread);

        TekAtis(atesYonu);
    }
}
