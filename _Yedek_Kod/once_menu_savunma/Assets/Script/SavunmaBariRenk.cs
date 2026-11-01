using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Savunma noktasi can cubugu: GameManager sadece fillAmount'u degistiriyor; bu bilesen doluluga gore
// rengi (yesil -> amber -> kirmizi, kesintisiz gecis) ve yuzde yazisini gunceller.
[RequireComponent(typeof(Image))]
public class SavunmaBariRenk : MonoBehaviour
{
    public TextMeshProUGUI yuzde;
    public Color iyi = new Color(0.24f, 0.86f, 0.52f);
    public Color orta = new Color(1f, 0.69f, 0.13f);
    public Color kritik = new Color(1f, 0.35f, 0.30f);
    [Range(0f, 1f)] public float ortaEsik = 0.5f;
    [Range(0f, 1f)] public float kritikEsik = 0.25f;

    Image resim;
    float onceki = -1f;

    void Awake()
    {
        resim = GetComponent<Image>();
    }

    void LateUpdate()
    {
        if (resim == null) return;
        float f = resim.fillAmount;
        if (Mathf.Approximately(f, onceki)) return;
        onceki = f;

        Color c;
        if (f >= ortaEsik) c = Color.Lerp(orta, iyi, Mathf.InverseLerp(ortaEsik, 1f, f));
        else if (f >= kritikEsik) c = Color.Lerp(kritik, orta, Mathf.InverseLerp(kritikEsik, ortaEsik, f));
        else c = kritik;
        resim.color = c;

        if (yuzde != null) yuzde.text = Mathf.CeilToInt(f * 100f) + "%";
    }
}
