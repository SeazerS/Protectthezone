using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// menü düğmesi sesi, üzerine gelince parlıyor; seçili düğme (zorluk) hep parlak
public class MenuDugmeSesi : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Tooltip("Uzerine gelince renklenen cerceve (bos = \"Cerceve\" adli cocuk).")]
    public Image cerceve;
    public Color normal = new Color(1f, 1f, 1f, 0.14f);
    public Color vurgulu = new Color(1f, 0.69f, 0.13f, 0.95f);

    // true dönerse tıkta onay sesi çalmaz (kilitli bölüm / zorluk: hata sesini menü çalıyor)
    public System.Func<bool> kilitli;

    bool secili;

    public bool Secili
    {
        get => secili;
        set { secili = value; if (cerceve != null) cerceve.color = secili ? vurgulu : normal; }
    }

    void Awake()
    {
        if (cerceve == null)
        {
            Transform t = transform.Find("Cerceve");
            if (t != null) cerceve = t.GetComponent<Image>();
        }
        if (cerceve != null) cerceve.color = secili ? vurgulu : normal;
    }

    void OnDisable()
    {
        if (cerceve != null) cerceve.color = secili ? vurgulu : normal;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (cerceve != null) cerceve.color = vurgulu;
        // ilk tık / üzerine gelme sesi oyunda da (bitiş kartı): ana menü yoksa kütüphaneden
        AnaMenu.Ses(false);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (cerceve != null) cerceve.color = secili ? vurgulu : normal;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (kilitli != null && kilitli()) return;
        AnaMenu.Ses(true);
    }
}
