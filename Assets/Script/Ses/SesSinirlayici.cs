using UnityEngine;

// ana çıkışın son halkası (dinleyicinin üstünde): pompalı çift namlu + patlama + kükreme üst üste gelince karışım 0 dB'yi aşıp çatlıyordu.
// Hızlı tepe sınırlayıcı -1 dB'de tutar, kaçan ilk örnekleri yumuşak keser (27.11)
[DisallowMultipleComponent]
public class SesSinirlayici : MonoBehaviour
{
    const float Esik = 0.891f;   // -1 dBFS
    const float Diz = 0.95f;
    // 48 kHz'e göre: 0.8 ms atak, 180 ms bırakma (44.1 kHz'de %9 fark önemsiz; AudioSettings.outputSampleRate ses kapalıyken hata yazıyor)
    static readonly float atak = 1f - Mathf.Exp(-1f / (0.0008f * 48000f));
    static readonly float birakma = 1f - Mathf.Exp(-1f / (0.18f * 48000f));
    float kazanc = 1f;

    // test ve ölçüm için: sıfırlanandan beri girişin tepesi ve en çok kısma (dB)
    public static float TepeGiris, EnCokKisma;
    public static void Sifirla() { TepeGiris = 0f; EnCokKisma = 0f; }

    void OnAudioFilterRead(float[] veri, int kanal)
    {
        float g = kazanc, enAz = 1f, giris = 0f;
        for (int i = 0; i < veri.Length; i += kanal)
        {
            float tepe = 0f;
            for (int c = 0; c < kanal; c++)
            {
                float a = veri[i + c];
                if (a < 0f) a = -a;
                if (a > tepe) tepe = a;
            }
            if (tepe > giris) giris = tepe;
            float hedef = tepe > Esik ? Esik / tepe : 1f;
            g += (hedef - g) * (hedef < g ? atak : birakma);
            if (g < enAz) enAz = g;
            for (int c = 0; c < kanal; c++)
            {
                float y = veri[i + c] * g;
                float a = y < 0f ? -y : y;
                if (a > Diz)
                {
                    float d = a - Diz;
                    a = Diz + (1f - Diz) * (d / (d + (1f - Diz)));
                    y = y < 0f ? -a : a;
                }
                veri[i + c] = y;
            }
        }
        kazanc = g;
        if (giris > TepeGiris) TepeGiris = giris;
        if (enAz < 0.999f) EnCokKisma = Mathf.Min(EnCokKisma, 20f * Mathf.Log10(enAz));
    }
}
