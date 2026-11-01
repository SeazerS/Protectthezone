using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Savunma noktasi can cubugu: GameManager sadece fillAmount'u degistiriyor; bu bilesen doluluga gore
// rengi (yesil -> amber -> kirmizi, kesintisiz gecis) ve yuzde yazisini gunceller. Cubugun yanindaki simge
// (savunulan seyin simgesi) ayni renge boyanir, darbede irkilir, kritik seviyede yanip soner.
[RequireComponent(typeof(Image))]
public class SavunmaBariRenk : MonoBehaviour
{
    public TextMeshProUGUI yuzde;
    [Tooltip("Cubugun yanindaki simge. Bos = kardes objelerde \"Image\" adli simge aranir.")]
    public Image ikon;
    public Color iyi = new Color(0.24f, 0.86f, 0.52f);
    public Color orta = new Color(1f, 0.69f, 0.13f);
    public Color kritik = new Color(1f, 0.35f, 0.30f);
    [Range(0f, 1f)] public float ortaEsik = 0.5f;
    [Range(0f, 1f)] public float kritikEsik = 0.25f;

    Image resim;
    float onceki = -1f;
    Color renk;
    float darbe;

    void Awake()
    {
        resim = GetComponent<Image>();
        if (ikon == null && transform.parent != null)
        {
            Transform t = transform.parent.Find("Image");
            if (t != null) ikon = t.GetComponent<Image>();
        }
    }

    void LateUpdate()
    {
        if (resim == null) return;
        float f = resim.fillAmount;
        if (!Mathf.Approximately(f, onceki))
        {
            if (onceki >= 0f && f < onceki) darbe = 1f;
            onceki = f;

            if (f >= ortaEsik) renk = Color.Lerp(orta, iyi, Mathf.InverseLerp(ortaEsik, 1f, f));
            else if (f >= kritikEsik) renk = Color.Lerp(kritik, orta, Mathf.InverseLerp(kritikEsik, ortaEsik, f));
            else renk = kritik;
            resim.color = renk;

            if (yuzde != null) yuzde.text = Mathf.CeilToInt(f * 100f) + "%";
        }

        if (ikon != null)
        {
            darbe = Mathf.Max(0f, darbe - Time.unscaledDeltaTime * 3f);
            Color c = Color.Lerp(renk, Color.white, darbe * 0.5f);
            if (f > 0f && f < kritikEsik) c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            ikon.color = c;
            ikon.rectTransform.localScale = Vector3.one * (1f + 0.25f * darbe);
        }
    }
}
