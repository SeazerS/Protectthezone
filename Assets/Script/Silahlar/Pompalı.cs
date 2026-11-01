using UnityEngine;

// pompalıya özel: saçma deseni, yakından ağır vuruş
public class Pompalı : SilahTemel
{
    [Header("Sacma (Pellet)")]
    public int pelletCount = 6;
    public float pelletSpreadAngle = 3f;
    [Tooltip("Sacmalar diske esit yayilir (desen her atista doner); kapali = eski kare icinde rastgele.")]
    public bool desenliSacma = true;
    [Tooltip("Desendeki her sacmaya eklenen kucuk rastgele sapma (derece).")]
    public float desenSapmasi = 0.35f;

    [Header("Pompali")]
    public GameObject Olu_Kovan_Point2;

    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 3.6f, dikeyRastgele = 0.5f, yatay = 0.3f, toparlanma = 0.82f, darbe = 1.2f, darbeYatma = 1.3f,
        kameraVurusSuresi = 0.025f, kameraToparlanmaSuresi = 0.075f, kameraGecikme = 0.07f, fovVurus = 2.4f, konumVurus = 0.045f, sarsinti = 0.12f,
        geri = 0.09f, yukari = 0.014f, aci = 8.5f, yanAci = 0.6f, yatma = 1.6f, vurusSuresi = 0.032f, oturmaSuresi = 0.48f, sekme = 0.15f,
        merkez = new Vector3(0.248f, -0.214f, 0.298f),
        namluBoyu = 1.45f, izAraligi = 3, izBoyu = 0.3f,
    };
    protected override GeriTepme Tepme => tepme;
    protected override float SesPerdeSapmasi => 0.015f;
    protected override float SesPerdesi => namlu > 0 ? 1.015f : 0.97f;
    protected override float YansimaSesi => 0.28f;
    // ateşlenen namlu gövdenin yanında: o yana sapıp yatıyor
    protected override float YatmaYonu => namlu;
    protected override float IzHizi => 420f;
    protected override float AtesTamponu => 0.15f;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 20f, kafaSavrulma = 16f, itme = 0.4f, olumItmesi = 0.9f, olumSavrulma = 24f,
        sendeleme = 0.3f, sendelemeHizi = 0.35f, mesafe = new Vector2(4f, 15f), uzaktaPay = 0.3f,
        donma = 0.05f, isaretAgirligi = 1f,
    };
    public override VurusHissi Vurus => vurus;

    // +1 sağ namlu, -1 sol; atışın başında seçiliyor (ses, tepme ve yatma aynı namludan), şarjör değişince sağdan başlar
    int namlu = -1;

    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        return new Vector2(t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele), namlu * 0.35f + Random.Range(-t.yatay, t.yatay));
    }

    public override void SarjorSound()
    {
        base.SarjorSound();
        namlu = -1;
    }

    public override void AtesEt()
    {
        namlu = -namlu;
        AtesBaslat(true);

        GameObject kovanNoktasi = (kalanMermi / 2 >= 1) ? Olu_Kovan_Point : Olu_Kovan_Point2;

        Transform kam = benimCam.transform;
        Vector3 kaynak = kam.position;
        // ±açılı kareyle aynı alanda disk; ayçiçeği dizilişi, her atışta rastgele döner
        float yaricap = pelletSpreadAngle * 2f / Mathf.Sqrt(Mathf.PI);
        float donus = Random.value * 360f;
        vurusPayi = 1f / Mathf.Max(1, pelletCount);
        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 sacmaYonu;
            if (desenliSacma)
            {
                float r = yaricap * Mathf.Sqrt((i + 0.5f) / pelletCount);
                float a = (donus + i * 137.508f) * Mathf.Deg2Rad;
                float yatay = r * Mathf.Cos(a) + Random.Range(-desenSapmasi, desenSapmasi);
                float dikey = r * Mathf.Sin(a) + Random.Range(-desenSapmasi, desenSapmasi);
                sacmaYonu = Quaternion.AngleAxis(dikey, kam.right) * (Quaternion.AngleAxis(yatay, kam.up) * kam.forward);
            }
            else sacmaYonu = SapmaliYon(pelletSpreadAngle);

            if (Physics.Raycast(kaynak, sacmaYonu, out RaycastHit hit, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                IsabetIsle(hit, kaynak, sacmaYonu);
                IzCiz(hit.point);
            }
            else IzCiz(kaynak + sacmaYonu * menzil);
        }
        vurusPayi = 1f;
        // her zombiye kaç saçma geldiyse ona göre tek tepki
        TopluUygula(pelletCount);

        KovanCikar(kovanNoktasi, benimCam.transform.forward);
    }
}
