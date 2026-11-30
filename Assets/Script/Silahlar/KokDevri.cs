using UnityEngine;

// 24.11 akşam 3: silah incelemesi bomba / silah değişimi / onarımla kesilince kök (SilahKoku) yeni hareketin pozuna tek karede sıçrıyordu
// (ya da ikisi aynı kökü sürüp kolları kameraya sokuyordu). Kesildiği andaki poz burada 0.18 sn'de sönerek yeni hareketin üstüne biner.
// Herkes kökü her karede baştan yazıyor: bu bileşen en son çalışır, bir sonraki karenin başında yazdığını geri alır (birikmez)
[DefaultExecutionOrder(200)]
public class KokDevri : MonoBehaviour
{
    const float Sure = 0.18f;
    static KokDevri ornek;
    Transform kok;
    Vector3 artikKonum, tabanKonum;
    Quaternion artikDonus = Quaternion.identity, tabanDonus = Quaternion.identity;
    float bas = -1f;
    bool uygulandi;

    public static bool Suruyor => ornek != null && ornek.bas >= 0f;

    public static void Baslat(Transform kok, Vector3 konum, Quaternion donus)
    {
        if (kok == null) return;
        // 25.11: "GetComponent ?? AddComponent" editörde sahte null döndürüp hiç eklemiyordu (devir editörde çalışmıyordu)
        if (ornek == null || ornek.kok != kok) { if (!kok.TryGetComponent(out ornek)) ornek = kok.gameObject.AddComponent<KokDevri>(); }
        ornek.kok = kok;
        ornek.artikKonum = konum;
        ornek.artikDonus = donus;
        ornek.bas = Time.time;
    }

    void OnDestroy() { if (ornek == this) ornek = null; }

    void Update()
    {
        if (uygulandi && kok != null) { kok.localPosition = tabanKonum; kok.localRotation = tabanDonus; }
        uygulandi = false;
    }

    void LateUpdate()
    {
        if (bas < 0f || kok == null) return;
        float u = (Time.time - bas) / Sure;
        if (u >= 1f) { bas = -1f; return; }
        float w = 1f - u * u * (3f - 2f * u);
        tabanKonum = kok.localPosition;
        tabanDonus = kok.localRotation;
        kok.localRotation = Quaternion.Slerp(Quaternion.identity, artikDonus, w) * tabanDonus;
        kok.localPosition = tabanKonum + artikKonum * w;
        uygulandi = true;
    }
}
