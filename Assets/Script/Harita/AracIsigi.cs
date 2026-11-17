using UnityEngine;

// şehirdeki araç ışıkları (16.11): polis tepe lambası kırmızı / mavi sırayla çakar, farlar sabit yanar. SokakLambasi'nın yazdığı
// yoğunluğu LateUpdate'te kendi desenine göre çarpar; böylece şebekeye (jeneratöre) bağlı kalır: jeneratör hasar aldıkça söner, onarılınca döner
[RequireComponent(typeof(SokakLambasi))]
public class AracIsigi : MonoBehaviour
{
    public enum Tur { Far, Siren }
    public Tur tur = Tur.Far;
    [Tooltip("Siren: kirmizi / mavi degisim suresi (sn).")]
    public float sirenAraligi = 0.32f;
    [Tooltip("Siren: ilk yari kirmizi isiklar, ikinci yari mavi (SokakLambasi.isiklar sirasiyla).")]
    public int kirmiziSayisi = 1;
    [Tooltip("Tepe lambasinin parlayan camlari (renderer, malzeme sirasi): 0..kirmiziSayisi-1 kirmizi, sonrasi mavi.")]
    public Renderer[] camlar = new Renderer[0];
    public Color kirmizi = new Color(1f, 0.12f, 0.08f), mavi = new Color(0.25f, 0.45f, 1f);
    public float camParlakligi = 4f;

    SokakLambasi lamba;
    MaterialPropertyBlock mpb;
    float tohum;
    static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        lamba = GetComponent<SokakLambasi>();
        mpb = new MaterialPropertyBlock();
        tohum = Random.value * 10f;
    }

    void LateUpdate()
    {
        if (lamba == null || tur != Tur.Siren) return;
        // yanıp sönme: ilk yarı kırmızı, ikinci yarı mavi; her renk kendi yarısında iki kısa çakış (polis lambası gibi)
        float faz = Mathf.Repeat(Time.time + tohum, sirenAraligi * 2f) / sirenAraligi;
        bool kirmiziYarisi = faz < 1f;
        float ic = Mathf.Repeat(faz, 1f);
        float cakis = ic < 0.18f || (ic > 0.3f && ic < 0.48f) ? 1f : 0.05f;
        float k = lamba.Parlaklik;
        for (int i = 0; i < lamba.isiklar.Length; i++)
        {
            var l = lamba.isiklar[i];
            if (l == null) continue;
            bool bununKirmizi = i < kirmiziSayisi;
            float carpan = (bununKirmizi == kirmiziYarisi ? cakis : 0f);
            l.intensity *= carpan;
            l.enabled = l.intensity > 0.01f;
        }
        for (int i = 0; i < camlar.Length; i++)
        {
            if (camlar[i] == null) continue;
            bool bununKirmizi = i < kirmiziSayisi;
            float carpan = (bununKirmizi == kirmiziYarisi ? cakis : 0.08f) * k;
            camlar[i].GetPropertyBlock(mpb);
            mpb.SetColor(EmisyonId, (bununKirmizi ? kirmizi : mavi) * (camParlakligi * carpan));
            camlar[i].SetPropertyBlock(mpb);
        }
    }
}
