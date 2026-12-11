using TMPro;
using UnityEngine;

// 07.12: sabit kutudaki tek satırlık yazı (İngilizcesi uzun gelen rütbe, zorluk, kural adı...) kutusundan taşmasın: sığmazsa küçülür, sığıyorsa boyu aynı kalır
public static class YaziSigdir
{
    // altOran: yazı en çok bu orana kadar küçülür; yanBosluk: kutunun iki yanında bırakılacak pay
    public static TMP_Text Sigdir(TMP_Text t, float altOran = 0.55f, float yanBosluk = 0f)
    {
        if (t == null) return t;
        float boy = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.fontSizeMax = boy;
        t.fontSizeMin = Mathf.Max(6f, boy * altOran);
        t.enableAutoSizing = true;
        if (yanBosluk > 0f) t.margin = new Vector4(yanBosluk, t.margin.y, yanBosluk, t.margin.w);
        // TMP dikeyde sığmayınca da küçültür: kısa kutu Türkçe yazıyı da ufaltmasın diye kutu, yazının durduğu yer kaymadan satır boyuna açılır
        var rt = t.rectTransform;
        float gerek = boy * 1.7f, h = rt.rect.height;
        if (h < gerek)
        {
            float d = gerek - h;
            var v = t.verticalAlignment;
            if (v == VerticalAlignmentOptions.Top) rt.offsetMin -= new Vector2(0f, d);
            else if (v == VerticalAlignmentOptions.Bottom) rt.offsetMax += new Vector2(0f, d);
            else { rt.offsetMin -= new Vector2(0f, d * 0.5f); rt.offsetMax += new Vector2(0f, d * 0.5f); }
        }
        return t;
    }
}
