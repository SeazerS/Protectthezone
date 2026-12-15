using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 14.12 oyundan ana menüye dönüşte takılma görünmesin: ekran kısa sürede kararır, menü arkada yüklenir, hazır olunca karartma açılır
public class SahneGecisi : MonoBehaviour
{
    public static bool Suruyor { get; private set; }
    // test okuyor: perdenin o anki koyuluğu (0-1)
    public static float Koyuluk { get; private set; }
    public const float Kararma = 0.18f, Acilma = 0.3f;

    Image perde;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { Suruyor = false; Koyuluk = 0f; }

    // geçiş başladıysa true; sürerken ikinci istek yok sayılır
    public static bool Yukle(string sahne)
    {
        if (Suruyor) return false;
        var go = new GameObject("SahneGecisi");
        DontDestroyOnLoad(go);
        var g = go.AddComponent<SahneGecisi>();
        g.Kur();
        g.StartCoroutine(g.Akis(sahne));
        return true;
    }

    void Kur()
    {
        Suruyor = true;
        var c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32000;
        // perde tıklamaları tutar: geçiş sürerken arkadaki düğmeler ikinci kez basılmasın
        gameObject.AddComponent<GraphicRaycaster>();
        var pg = new GameObject("Perde", typeof(RectTransform));
        pg.transform.SetParent(transform, false);
        var rt = (RectTransform)pg.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        perde = pg.AddComponent<Image>();
        perde.raycastTarget = true;
        Alfa(0f);
    }

    IEnumerator Akis(string sahne)
    {
        // duraklatmada zaman durur: gerçek saatle kararır
        for (float t = 0f; t < Kararma; t += Time.unscaledDeltaTime) { Alfa(t / Kararma); yield return null; }
        Alfa(1f);
        // tam siyah kare ekrana çıksın, yükleme onun arkasında
        yield return null;
        var op = SceneManager.LoadSceneAsync(sahne);
        while (op != null && !op.isDone) yield return null;
        // yeni sahnenin ilk kareleri (Awake / Start, ilk çizim) siyahın arkasında geçsin
        yield return null;
        yield return null;
        for (float t = 0f; t < Acilma; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { Alfa(1f - t / Acilma); yield return null; }
        Alfa(0f);
        Destroy(gameObject);
    }

    void Alfa(float a)
    {
        Koyuluk = Mathf.Clamp01(a);
        if (perde != null) perde.color = new Color(0f, 0f, 0f, Koyuluk);
    }

    void OnDestroy()
    {
        Suruyor = false;
        Koyuluk = 0f;
    }
}
