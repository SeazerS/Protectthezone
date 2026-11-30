using TMPro;
using UnityEngine;

// yazının harfleri sırayla büyükten çarparak iner, inerken beyaz parlar; üst / alt renk geçişi (seri vurgusu, oyun sonu başlığı)
[RequireComponent(typeof(TMP_Text))]
public class HarfSlam : MonoBehaviour
{
    public Color32 ust = new Color32(255, 224, 146, 255), alt = new Color32(232, 150, 46, 255);
    public Color flas = new Color(1f, 0.97f, 0.88f);
    [Tooltip("Her harfin inis suresi (sn) ve harfler arasi gecikme (sn).")]
    public float inis = 0.16f, gecikme = 0.028f;
    [Tooltip("Baslangic olcegi ve yukaridan gelis (piksel).")]
    public float baslangicOlcegi = 2.3f, yukari = 26f;
    [Tooltip("Oyun saati durmusken de oynasin.")]
    public bool olceksiz = true;
    public float alfa = 1f;
    // dışarıdan saat (son mermi kamerası kendi saatini verir); boşsa olceksiz'e göre
    public System.Func<float> saat;

    TMP_Text yazi;
    Vector3[][] taban;
    float bas = -1f;
    bool kirli = true;

    float Simdi => saat != null ? saat() : olceksiz ? Time.unscaledTime : Time.time;
    public float Gecen => bas < 0f ? 999f : Simdi - bas;
    public bool Bitti => Gecen > Sure;
    public float Sure { get; private set; } = 1f;

    void Awake()
    {
        yazi = GetComponent<TMP_Text>();
        yazi.OnPreRenderText += ti => { if (!icerde) kirli = true; };
    }

    bool icerde;

    public void Oynat(string metin)
    {
        if (yazi == null) yazi = GetComponent<TMP_Text>();
        yazi.text = metin;
        kirli = true;
        durgunCizildi = false;
        bas = Simdi;
        int n = 0;
        foreach (char c in metin) if (!char.IsWhiteSpace(c)) n++;
        Sure = inis + gecikme * Mathf.Max(0, n - 1) + 0.3f;
        Ciz();
    }

    float sonAlfa = -1f;
    bool durgunCizildi;

    void LateUpdate()
    {
        if (bas < 0f || !yazi.isActiveAndEnabled) return;
        // 25.11: harfler oturduktan sonra (metin / alfa değişmedikçe) yeniden çizilmez; seri yazısı gizliyken de maç boyu her karede çiziliyordu
        bool durgun = Gecen > Sure + 1f;
        if (durgun && durgunCizildi && !kirli && alfa == sonAlfa) return;
        Ciz();
        sonAlfa = alfa;
        durgunCizildi = durgun;
    }

    void Ciz()
    {
        if (kirli)
        {
            icerde = true;
            yazi.ForceMeshUpdate();
            icerde = false;
            var mi0 = yazi.textInfo.meshInfo;
            taban = new Vector3[mi0.Length][];
            for (int i = 0; i < mi0.Length; i++) taban[i] = (Vector3[])mi0[i].vertices.Clone();
            kirli = false;
        }
        var ti = yazi.textInfo;
        if (taban == null || ti.characterCount == 0) return;
        float t = Gecen;
        int gorunen = 0;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int m = ci.materialReferenceIndex, v = ci.vertexIndex;
            if (m >= taban.Length || v + 3 >= taban[m].Length) continue;
            var kay = taban[m];
            var hedef = ti.meshInfo[m].vertices;
            var renk = ti.meshInfo[m].colors32;
            float h0 = gorunen * gecikme;
            float p = Mathf.Clamp01((t - h0) / inis);
            float e = p * p * p;
            float sonra = t - h0 - inis;
            float olcek = Mathf.Lerp(baslangicOlcegi, 1f, e);
            // oturunca kısa bir zıplama
            if (sonra > 0f) olcek *= 1f - 0.07f * Mathf.Exp(-sonra * 12f) * Mathf.Cos(sonra * 38f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            for (int j = 0; j < 4; j++) hedef[v + j] = merkez + (kay[v + j] - merkez) * olcek + Vector3.up * ((1f - e) * yukari);
            float parla = sonra >= 0f ? Mathf.Exp(-sonra * 6f) : 1f;
            for (int j = 0; j < 4; j++)
            {
                Color c = j == 1 || j == 2 ? (Color)ust : (Color)alt;
                c = Color.Lerp(c, flas, Mathf.Clamp01(parla * 0.85f));
                c.a = Mathf.Clamp01(p * 3f) * alfa;
                renk[v + j] = c;
            }
            gorunen++;
        }
        icerde = true;
        yazi.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        icerde = false;
    }
}
