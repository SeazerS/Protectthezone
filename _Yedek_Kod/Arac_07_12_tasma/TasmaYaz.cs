using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada) 07.12 gece: yazi tasmasi tarayicisi. Kullanici: "ingilizce olan rutbe isimleri kutudan disari tasmis gibi duruyor ...
// bunun gibi seylerin olmasini engelle ve oyun icindeki her yerde var mi yok mu bak".
// TasmaOlcer.Tara(): sahnedeki her etkin TextMeshProUGUI icin harflerin gercekte kapladigi alan (characterInfo) olculur:
//   KUTU       : yazinin durdugu levhanin (ust zincirde yazinin ortasini iceren, yazidan buyuk en kucuk Image / RawImage) disina yatay tasma
//   KUTU_DIKEY : ayni levhanin ustune / altina tasma
//   EKRAN      : kok tuvalin (ekranin) disina tasma (dunya uzayindaki tuvaller haric)
//   BINME      : gorunur iki yazinin harfleri ust uste (ayni metinli hayalet kopyalar, araya giren opak levha haric)
// Gizli (alfa 0) yazilar da KUTU / EKRAN icin olculur (kart acilmadan once kurulmus olur); BINME yalniz gorunurlerde.
// TasmaYaz: -tasmaOut <dosya> verilirse Play'de her 6 karede bir Tara, bulgulari tekillestirip 5 sn'de bir dosyaya yazar.
//   OLCEK      : kok tuvalin olcekleyicisi Expand degil (07.12 gece: hepsi Expand)
//   KUCUK      : sigmak icin en buyugunun %75'inin ya da 9'un altina kuculmus gorunur yazi; KESIK: "..." ile kesilmis (Fable)
//   ORTU / BINME: ustte acilan pencere (Settings / Pause) altindakini ortuyorsa sayilmaz; pencerenin ustundeki HUD sayilir
// -uzunTus: oyuncu tuslari bellekte uzun adli tuslara (ORTA TIK, PAGEDOWN, SOL CTRL, FARE 4, SAG CTRL, INSERT)
// -tasmaOran 1920x1080: batch ekrani 1024x768 (4:3); ekran tuvalleri gizli bir kameranin o boydaki dokusuna baglanir, HUD gercek 16:9'da taranir
//   (dunyaya bagli isaretlerin yeri kayar: onlar zaten yalniz kendi levhalarina gore olculuyor)
public static class TasmaOlcer
{
    public sealed class Bulgu { public string tur, yol, metin, kutu, dil, tuval, etiket; public float miktar; public int sayi; public bool gorunur; }
    public static readonly Dictionary<string, Bulgu> Bulgular = new Dictionary<string, Bulgu>();
    public static readonly HashSet<string> Gorulen = new HashSet<string>();
    public static readonly HashSet<string> Atlanan = new HashSet<string>(), Olculen = new HashSet<string>();
    public static string Etiket = "";
    public static int TaramaSayisi, HataSayisi;
    public static string SonHata;

    static readonly Vector3[] kose = new Vector3[4];

    public static string Yol(Transform t)
    {
        var l = new List<string>();
        for (; t != null; t = t.parent) l.Add(t.name.Replace("(Clone)", ""));
        l.Reverse();
        return string.Join("/", l);
    }

    // ekrandaki etkin saydamlik (CanvasGroup zinciri)
    public static float Alfa(Graphic g)
    {
        if (g == null || !g.enabled || !g.gameObject.activeInHierarchy) return 0f;
        float a = g.color.a;
        for (var t = g.transform; t != null; t = t.parent)
        {
            var cg = t.GetComponent<CanvasGroup>();
            if (cg != null && cg.enabled) { a *= cg.alpha; if (cg.ignoreParentGroups) break; }
        }
        var cv = g.canvas;
        if (cv == null || !cv.isActiveAndEnabled) return 0f;
        return a;
    }

    // harflerin kapladigi alan, yazinin kendi uzayinda
    public static bool HarfAlani(TMP_Text t, out Rect r)
    {
        r = default;
        if (string.IsNullOrEmpty(t.text)) return false;
        var ti = t.textInfo;
        if (ti == null || ti.characterCount == 0 || t.havePropertiesChanged) { t.ForceMeshUpdate(); ti = t.textInfo; }
        if (ti == null || ti.characterCount == 0) return false;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        bool var = false;
        int n = Mathf.Min(ti.characterCount, ti.characterInfo.Length);
        for (int i = 0; i < n; i++)
        {
            var c = ti.characterInfo[i];
            if (!c.isVisible || char.IsWhiteSpace(c.character)) continue;
            x0 = Mathf.Min(x0, c.bottomLeft.x); x1 = Mathf.Max(x1, c.topRight.x);
            y0 = Mathf.Min(y0, c.bottomLeft.y); y1 = Mathf.Max(y1, c.topRight.y);
            var = true;
        }
        if (!var) return false;
        r = Rect.MinMaxRect(x0, y0, x1, y1);
        return true;
    }

    // bir RectTransform'un dikdortgeni, hedefin yerel uzayinda
    public static Rect Uzayda(RectTransform rt, Transform hedef)
    {
        rt.GetWorldCorners(kose);
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = hedef.InverseTransformPoint(kose[i]);
            x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static Rect Donustur(Rect r, Transform kaynak, Transform hedef)
    {
        Vector3 a = hedef.InverseTransformPoint(kaynak.TransformPoint(new Vector3(r.xMin, r.yMin, 0f)));
        Vector3 b = hedef.InverseTransformPoint(kaynak.TransformPoint(new Vector3(r.xMax, r.yMax, 0f)));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // parilti / vinyet / isik gibi yumusak sus resimleri kutu ya da ortu sayilmaz (07.12: boss adinin arkasindaki kizil parilti yanlis bulgu verdi)
    static bool Sus(string ad)
    {
        ad = ad.ToLowerInvariant();
        return ad.Contains("parilti") || ad.Contains("parlama") || ad.Contains("glow") || ad.Contains("vinyet") || ad.Contains("golge") || ad.Contains("isik")
            || ad.Contains("hale") || ad.Contains("band") || ad.Contains("perde") || ad.Contains("gren") || ad.Contains("tarama") || ad.Contains("karartma")
            || ad == "dalga" || ad == "halka";   // isaretlerin buyuyup sonen halkasi (DalgaMolasi paneli degil)
    }

    // yumusak gecisli zemin (duyuru kartinin golgesi gibi): o noktadaki sprite alfasi; okunamayan / dilimli dokular opak sayilir
    static float NoktaAlfa(Graphic g, Rect r, Vector2 p)
    {
        if (!(g is Image im) || im.sprite == null || im.type != Image.Type.Simple) return 1f;
        var tex = im.sprite.texture;
        if (tex == null || !tex.isReadable) return 1f;
        var tr = im.sprite.textureRect;
        float u = Mathf.InverseLerp(r.xMin, r.xMax, p.x), v = Mathf.InverseLerp(r.yMin, r.yMax, p.y);
        try { return tex.GetPixelBilinear((tr.x + u * tr.width) / tex.width, (tr.y + v * tr.height) / tex.height).a; }
        catch { return 1f; }
    }

    // kenar halkasi gibi ortasi bos resimler ortu sayilmaz
    static bool Halka(string ad)
    {
        ad = ad.ToLowerInvariant();
        return ad.Contains("kenar") || ad.Contains("cerceve") || ad.Contains("frame") || ad.Contains("border") || ad.Contains("outline") || ad.Contains("kose");
    }

    static bool Donuk(Transform t)
    {
        for (; t != null; t = t.parent) { float z = Mathf.DeltaAngle(0f, t.localEulerAngles.z); if (Mathf.Abs(z) > 0.5f) return true; }
        return false;
    }

    static bool KutuAdayi(Transform x, TMP_Text t, Vector2 merkez, out Rect r)
    {
        r = default;
        if (x == null || !x.gameObject.activeInHierarchy || !(x is RectTransform rt)) return false;
        var g = x.GetComponent<Graphic>();
        if (g == null || g is TMP_Text || !g.enabled || !(g is Image || g is RawImage)) return false;
        if (g.color.a < 0.08f) return false;
        if (Sus(x.name)) return false;
        r = Uzayda(rt, t.transform);
        if (!r.Contains(merkez)) return false;
        float boy = t.fontSize;
        return r.height >= boy * 0.8f && r.width >= boy * 1.5f;
    }

    static bool Simge(string ad)
    {
        string k = ad.ToLowerInvariant();
        return ad == "Ok" || k.Contains("ikon") || k.Contains("icon") || k.Contains("simge") || k.Contains("elmas") || k.Contains("rozet") || k.Contains("nokta")
            || k.Contains("crosshair") || k.Contains("flas") || k.Contains("cubuk") || k.Contains("dolgu") || k.Contains("cizgi");
    }

    static bool ZeminAdi(string ad)
    {
        string k = ad.ToLowerInvariant();
        return k.Contains("levha") || k.Contains("zemin") || k.Contains("arka") || k.Contains("plaka") || k.Contains("background") || k == "bg" || k.Contains("taban");
    }

    // yazinin durdugu levha: ust zincirdeki resimli ata (en cok 4 basamak) ya da yazidan / atasindan ONCE cizilen kardes levha
    // (ilk basamakta yaprak resim, ustlerde yalniz zemin adli: "Levha", "Zemin"...). Baska bir aracin paneli kutu sayilmaz.
    static Transform KutuBul(TMP_Text t, out Rect kutu)
    {
        kutu = default;
        Vector2 merkez = t.rectTransform.rect.center;
        Transform yol = t.transform, a = yol.parent;
        for (int s = 0; a != null && s < 4; s++)
        {
            Transform enIyi = null;
            float enAlan = float.MaxValue;
            if (!Simge(a.name) && KutuAdayi(a, t, merkez, out Rect r0)) { enIyi = a; enAlan = r0.width * r0.height; kutu = r0; }
            int sinir = yol.GetSiblingIndex();
            for (int i = 0; i < sinir; i++)
            {
                var c = a.GetChild(i);
                if (Simge(c.name)) continue;
                if (s == 0 ? c.childCount > 0 && !ZeminAdi(c.name) : !ZeminAdi(c.name)) continue;
                if (KutuAdayi(c, t, merkez, out Rect r1) && r1.width * r1.height < enAlan) { enIyi = c; enAlan = r1.width * r1.height; kutu = r1; }
            }
            if (enIyi != null) return enIyi;
            var cv = a.GetComponent<Canvas>();
            if (cv != null && cv.isRootCanvas) break;
            yol = a; a = a.parent;
        }
        return null;
    }

    static string Kisalt(string s)
    {
        s = (s ?? "").Replace("\n", " / ").Replace("\t", " ");
        s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "");
        return s.Length > 70 ? s.Substring(0, 70) + "..." : s;
    }

    static string TuvalBoyu(Canvas kok)
    {
        if (kok == null) return "?";
        var r = ((RectTransform)kok.transform).rect;
        return Mathf.RoundToInt(r.width) + "x" + Mathf.RoundToInt(r.height);
    }

    // dunyadaki bir noktaya bagli, kayan / gecici yazilar (hasar sayisi, oldurme etiketi, kutu / varil / saldiri isareti): birbirine binmeleri
    // ve ekran disina cikmalari dogal; yalniz kendi levhalarina sigmalari olculur
    public static bool Dinamik(string yol) =>
        yol.Contains("HasarSayilari/") || yol.Contains("OldurmeEtiketleri/") || yol.Contains("KutuIsaretleri/") || yol.Contains("VarilIsaretleri/") || yol.Contains("/Isaret_")
        || yol.Contains("BossIsareti/") || yol.Contains("YankiIsaretleri/");

    static void Ekle(string tur, string yol, string metin, float miktar, string kutu, Canvas kok, bool gorunur)
    {
        // sayilar ayni bulguyu cogaltmasin ("29 m" / "30 m")
        string anahtar = tur + "|" + yol + "|" + System.Text.RegularExpressions.Regex.Replace(metin, "[0-9]+", "#");
        if (!Bulgular.TryGetValue(anahtar, out var b))
        {
            b = new Bulgu { tur = tur, yol = yol, metin = metin, kutu = kutu, dil = Dil.Ingilizce ? "EN" : "TR", tuval = TuvalBoyu(kok), etiket = Etiket };
            Bulgular[anahtar] = b;
        }
        b.sayi++;
        if (gorunur) b.gorunur = true;
        if (miktar > b.miktar) { b.miktar = miktar; b.tuval = TuvalBoyu(kok); b.etiket = Etiket; }
    }

    sealed class Olcu { public TextMeshProUGUI t; public Rect r; public Canvas kok; public int sira; public string yol; }

    static readonly List<Olcu> isaretler = new List<Olcu>();

    // isaret yazisi baska bir isaret yazisinin ya da sabit bir yazinin harflerine biniyor mu (ayni kok tuval)
    static void IsaretBinmeleri(List<Olcu> sabitler)
    {
        for (int i = 0; i < isaretler.Count; i++)
        {
            var a = isaretler[i];
            for (int j = i + 1; j < isaretler.Count + sabitler.Count; j++)
            {
                var b = j < isaretler.Count ? isaretler[j] : sabitler[j - isaretler.Count];
                if (a.kok != b.kok || !a.r.Overlaps(b.r) || a.t.transform.IsChildOf(b.t.transform) || b.t.transform.IsChildOf(a.t.transform)) continue;
                var k = Rect.MinMaxRect(Mathf.Max(a.r.xMin, b.r.xMin), Mathf.Max(a.r.yMin, b.r.yMin), Mathf.Min(a.r.xMax, b.r.xMax), Mathf.Min(a.r.yMax, b.r.yMax));
                if (k.width < 3f || k.height < 3f) continue;
                if (k.width * k.height < 0.15f * Mathf.Min(a.r.width * a.r.height, b.r.width * b.r.height)) continue;
                string ya = a.yol, yb = b.yol;
                if (string.CompareOrdinal(ya, yb) > 0) { var g = ya; ya = yb; yb = g; }
                Ekle("ISARET_BINME", ya + "  <>  " + yb, Kisalt(a.t.text) + "  <>  " + Kisalt(b.t.text), Mathf.Min(k.width, k.height), "", a.kok, true);
            }
        }
    }

    // tek tarama: KUTU / KUTU_DIKEY / EKRAN hepsinde, BINME gorunurlerde
    public static void Tara()
    {
        TaramaSayisi++;
        isaretler.Clear();
        var gorunurler = new List<Olcu>();
        foreach (var t in Object.FindObjectsOfType<TextMeshProUGUI>())
        {
            if (!t.enabled || !t.gameObject.activeInHierarchy || t.canvas == null) continue;
            // olcegi 0'dan buyuyen yazi (oyun sonu kutulari, seri vurgusu): ilk karede ters donusum bozuk, ekran alani tek noktaya iner.
            // atlanan yazi baska bir karede olculmus olmali (Yaz'da hic olculmeyen OLCULMEDI olur)
            var ls = t.transform.lossyScale;
            if (Mathf.Abs(ls.x) < 1e-4f || Mathf.Abs(ls.y) < 1e-4f) { if (!string.IsNullOrEmpty(t.text)) Atlanan.Add(Yol(t.transform)); continue; }
            if (!HarfAlani(t, out Rect harf)) continue;
            Olculen.Add(Yol(t.transform));
            var kok = t.canvas.rootCanvas;
            string yol = Yol(t.transform), metin = Kisalt(t.text);
            float alfa = Alfa(t);
            bool gorunur = alfa > 0.05f;
            if (gorunur) Gorulen.Add(yol);
            float tol = Mathf.Max(2f, t.fontSize * 0.1f);

            var kutuT = KutuBul(t, out Rect kutu);
            if (kutuT != null)
            {
                float yatay = Mathf.Max(kutu.xMin - harf.xMin, harf.xMax - kutu.xMax);
                float dikey = Mathf.Max(kutu.yMin - harf.yMin, harf.yMax - kutu.yMax);
                if (yatay > tol) Ekle("KUTU", yol, metin, yatay, Yol(kutuT), kok, gorunur);
                else if (dikey > tol * 1.5f) Ekle("KUTU_DIKEY", yol, metin, dikey, Yol(kutuT), kok, gorunur);
                // kenara yapisik: harfle kutu kenari arasinda 4 birimden az (pahli levhanin cizgisine deger)
                else if (yatay > -4f) Ekle("KUTU_SIKI", yol, metin, yatay + 4f, Yol(kutuT), kok, gorunur);
            }
            bool dinamik = Dinamik(yol);
            // 07.12 (Fable): sigdi ama okunmuyor. KUCUK: kendini en buyugunun %75'inin ya da 9'un altina kucultmus (miktar = kuculme %),
            // KESIK: sigmayip "..." ile kesilmis
            if (gorunur && !dinamik)
            {
                if (t.enableAutoSizing && t.fontSize < t.fontSizeMax - 0.05f && (t.fontSize < t.fontSizeMax * 0.75f || t.fontSize < 9f))
                    Ekle("KUCUK", yol, metin, 100f * (1f - t.fontSize / Mathf.Max(0.01f, t.fontSizeMax)), "en buyuk " + t.fontSizeMax.ToString("F1") + " simdi " + t.fontSize.ToString("F1"), kok, true);
                if (t.isTextTruncated) Ekle("KESIK", yol, metin, 1f, t.overflowMode.ToString(), kok, true);
            }
            if (kok != null && kok.renderMode != RenderMode.WorldSpace && !dinamik)
            {
                Rect ekran = Uzayda((RectTransform)kok.transform, t.transform);
                float tas = Mathf.Max(Mathf.Max(ekran.xMin - harf.xMin, harf.xMax - ekran.xMax), Mathf.Max(ekran.yMin - harf.yMin, harf.yMax - ekran.yMax));
                if (tas > tol) Ekle("EKRAN", yol, metin, tas, kok.name, kok, gorunur);
            }
            if (alfa > 0.35f && kok != null && kok.renderMode != RenderMode.WorldSpace && !dinamik)
                gorunurler.Add(new Olcu { t = t, r = Donustur(harf, t.transform, kok.transform), kok = kok, yol = yol });
            // 07.12 gece (Fable B2 / B3a): savunma ve kutu isaretleri dunyaya bagli ama kenara sikisinca ekrandan tasabilir / birbirine binebilir;
            // ayri turde yazilir (once / sonra olcusu), oteki bulgulara karismaz
            bool isaret = yol.Contains("KutuIsaretleri/") || yol.Contains("/Isaret_");
            if (isaret && alfa > 0.35f && kok != null && kok.renderMode != RenderMode.WorldSpace)
            {
                Rect ekran = Uzayda((RectTransform)kok.transform, t.transform);
                float tas = Mathf.Max(Mathf.Max(ekran.xMin - harf.xMin, harf.xMax - ekran.xMax), Mathf.Max(ekran.yMin - harf.yMin, harf.yMax - ekran.yMax));
                if (tas > tol) Ekle("ISARET_EKRAN", yol, metin, tas, kok.name, kok, true);
                isaretler.Add(new Olcu { t = t, r = Donustur(harf, t.transform, kok.transform), kok = kok, yol = yol });
            }
        }
        Binmeler(gorunurler);
        IsaretBinmeleri(gorunurler);
        // 07.12 gece: butun kok tuvaller Expand (her oranda en az 1920x1080); eski ayarla kurulan yeni tuval bulgu
        foreach (var s in Object.FindObjectsOfType<CanvasScaler>())
        {
            var c = s.GetComponent<Canvas>();
            if (!s.isActiveAndEnabled || c == null || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (s.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && s.screenMatchMode != CanvasScaler.ScreenMatchMode.Expand)
                Ekle("OLCEK", Yol(s.transform), s.screenMatchMode + " " + s.matchWidthOrHeight.ToString("F1"), 1f, "", c, true);
        }
    }

    static bool Hayalet(string ad)
    {
        ad = ad.ToLowerInvariant();
        return ad.Contains("hayalet") || ad.Contains("golge") || ad.Contains("shadow") || ad.Contains("parlama") || ad.Contains("glow");
    }

    // ustune acilan pencere (ayarlar / duraklatma) arkadaki HUD'u ya da menuyu kismen orter: pencere katmani, tasma degil
    static Transform Pencere(Transform x)
    {
        for (; x != null; x = x.parent) if (x.name == "Settings" || x.name == "Pause") return x;
        return null;
    }
    // yonlu (Fable): yalniz SONRA cizilen ust, bir pencerenin icindeyse ve alttaki o pencerede degilse atlanir; pencerenin ustunde kalan HUD sayilir
    static bool BaskaPencere(Transform alt, Transform ust)
    {
        var pu = Pencere(ust);
        return pu != null && pu != Pencere(alt);
    }

    // ayni kok tuvaldeki gorunur yazilar ust uste mi; aradaki opak levha ortuyorsa sayilmaz
    static void Binmeler(List<Olcu> l)
    {
        foreach (var grup in l.GroupBy(o => o.kok))
        {
            var liste = grup.ToList();
            if (liste.Count < 2) continue;
            var kok = grup.Key;
            // cizim sirasi (derinlik oncelikli) + opak levhalar
            var sira = new Dictionary<Transform, int>();
            var ortuler = new List<(int sira, Rect r, Transform tr)>();
            int n = 0;
            void Gez(Transform x)
            {
                if (!x.gameObject.activeInHierarchy) return;
                sira[x] = n++;
                var g = x.GetComponent<Graphic>();
                if (g != null && g.enabled && !(g is TMP_Text) && (g is Image || g is RawImage) && Alfa(g) > 0.6f && !Sus(x.name) && !Halka(x.name) && !Donuk(x) && !Dinamik(Yol(x) + "/"))
                    ortuler.Add((sira[x], Uzayda((RectTransform)x, kok.transform), x));
                for (int i = 0; i < x.childCount; i++) Gez(x.GetChild(i));
            }
            Gez(kok.transform);
            foreach (var o in liste) o.sira = sira.TryGetValue(o.t.transform, out int s) ? s : -1;
            // ustune acilan bir panelin (ayarlar, duraklatma) altinda tamamen kalan yazi gorunmuyor: ORTU / BINME sayilmaz
            liste.RemoveAll(o => o.sira >= 0 && ortuler.Any(ort => ort.sira > o.sira
                && ort.r.xMin <= o.r.xMin + 1f && ort.r.xMax >= o.r.xMax - 1f && ort.r.yMin <= o.r.yMin + 1f && ort.r.yMax >= o.r.yMax - 1f
                && NoktaAlfa(ort.tr.GetComponent<Graphic>(), ort.r, o.r.center) >= 0.5f));
            // ORTU: yazinin bir kismi sonradan cizilen opak bir resmin altinda (rozet, simge, cizgi); tamamini ortenler (panel, karartma) sayilmaz
            foreach (var o in liste)
            {
                if (o.sira < 0 || Donuk(o.t.transform)) continue;
                float alan = o.r.width * o.r.height;
                if (alan <= 1f) continue;
                foreach (var ort in ortuler)
                {
                    if (ort.sira <= o.sira || !ort.r.Overlaps(o.r)) continue;
                    if (BaskaPencere(o.t.transform, ort.tr)) continue;
                    var k = Rect.MinMaxRect(Mathf.Max(ort.r.xMin, o.r.xMin), Mathf.Max(ort.r.yMin, o.r.yMin), Mathf.Min(ort.r.xMax, o.r.xMax), Mathf.Min(ort.r.yMax, o.r.yMax));
                    float f = k.width * k.height / alan;
                    if (f < 0.06f || f > 0.94f || k.width < 3f || k.height < 3f) continue;
                    if (NoktaAlfa(ort.tr.GetComponent<Graphic>(), ort.r, k.center) < 0.5f) continue;
                    Ekle("ORTU", o.yol, Kisalt(o.t.text), f * 100f, Yol(ort.tr), kok, true);
                }
            }
            for (int i = 0; i < liste.Count; i++)
                for (int j = i + 1; j < liste.Count; j++)
                {
                    var a = liste[i]; var b = liste[j];
                    if (!a.r.Overlaps(b.r)) continue;
                    if (a.t.text == b.t.text || Hayalet(a.t.name) || Hayalet(b.t.name)) continue;
                    if (Donuk(a.t.transform) || Donuk(b.t.transform)) continue;
                    if (a.t.transform.IsChildOf(b.t.transform) || b.t.transform.IsChildOf(a.t.transform)) continue;
                    if (a.sira <= b.sira ? BaskaPencere(a.t.transform, b.t.transform) : BaskaPencere(b.t.transform, a.t.transform)) continue;
                    var k = Rect.MinMaxRect(Mathf.Max(a.r.xMin, b.r.xMin), Mathf.Max(a.r.yMin, b.r.yMin), Mathf.Min(a.r.xMax, b.r.xMax), Mathf.Min(a.r.yMax, b.r.yMax));
                    if (k.width < 3f || k.height < 3f) continue;
                    float kucuk = Mathf.Min(a.r.width * a.r.height, b.r.width * b.r.height);
                    if (k.width * k.height < 0.15f * kucuk) continue;
                    int s0 = Mathf.Min(a.sira, b.sira), s1 = Mathf.Max(a.sira, b.sira);
                    bool ortulu = false;
                    foreach (var ort in ortuler)
                        if (ort.sira > s0 && ort.sira < s1 && ort.r.xMin <= k.xMin + 1f && ort.r.xMax >= k.xMax - 1f && ort.r.yMin <= k.yMin + 1f && ort.r.yMax >= k.yMax - 1f) { ortulu = true; break; }
                    if (ortulu) continue;
                    string ya = a.yol, yb = b.yol;
                    if (string.CompareOrdinal(ya, yb) > 0) { var g = ya; ya = yb; yb = g; }
                    Ekle("BINME", ya + "  <>  " + yb, Kisalt(a.t.text) + "  <>  " + Kisalt(b.t.text), Mathf.Min(k.width, k.height), "", kok, true);
                }
        }
    }

    public static void Yaz(string dosya)
    {
        if (string.IsNullOrEmpty(dosya)) return;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# tarama {TaramaSayisi}, gorunur farkli yazi {Gorulen.Count}, bulgu {Bulgular.Count}, tarayici hatasi {HataSayisi} {SonHata}");
            sb.AppendLine("# tur\tmiktar\tsayi\tgorunur\tdil\ttuval\tetiket\tyol\tmetin\tkutu");
            foreach (var b in Bulgular.Values.OrderBy(b => b.tur).ThenByDescending(b => b.miktar))
                sb.AppendLine($"{b.tur}\t{b.miktar:F1}\t{b.sayi}\t{(b.gorunur ? 1 : 0)}\t{b.dil}\t{b.tuval}\t{b.etiket}\t{b.yol}\t{b.metin}\t{b.kutu}");
            // olcek 0 yuzunden atlanip hicbir karede tam olculemeyen yazi: kor nokta
            foreach (var y in Atlanan.Where(y => !Olculen.Contains(y)).OrderBy(y => y))
                sb.AppendLine($"OLCULMEDI\t0.0\t1\t0\t{(Dil.Ingilizce ? "EN" : "TR")}\t-\t{Etiket}\t{y}\t-\t");
            sb.AppendLine($"# olcek 0 atlanan {Atlanan.Count}, sonra olculen {Atlanan.Count(y => Olculen.Contains(y))}");
            // ozet testler arasi capraz bakar: bir testte olculmeyen, baska testte olculduyse kor nokta degil
            foreach (var y in Atlanan.Where(y => Olculen.Contains(y)).OrderBy(y => y)) sb.AppendLine("# olculdu\t" + y);
            Directory.CreateDirectory(Path.GetDirectoryName(dosya));
            File.WriteAllText(dosya, sb.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }
}

[InitializeOnLoad]
public static class TasmaYaz
{
    static string yol;
    static double son;
    static int sayac;

    static int oranW, oranH;
    static Camera oranKamera;

    static TasmaYaz()
    {
        var a = Environment.GetCommandLineArgs();
        // TasmaTest -tasmaOut'suz kosar: uzun tus kancasi ondan bagimsiz
        uzunTus = Array.IndexOf(a, "-uzunTus") >= 0;
        if (uzunTus)
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                try { UzunTusUygula(); } catch (Exception e) { TasmaOlcer.HataSayisi++; TasmaOlcer.SonHata = "uzunTus " + e.Message; }
            };
        int i = Array.IndexOf(a, "-tasmaOut");
        if (i < 0 || i + 1 >= a.Length) return;
        yol = a[i + 1];
        int j = Array.IndexOf(a, "-tasmaOran");
        if (j >= 0 && j + 1 < a.Length)
        {
            var p = a[j + 1].Split('x');
            if (p.Length == 2) { int.TryParse(p[0], out oranW); int.TryParse(p[1], out oranH); }
        }
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            if (++sayac % 6 == 0)
            {
                try { OranBagla(); TasmaOlcer.Etiket = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; TasmaOlcer.Tara(); }
                catch (Exception e) { TasmaOlcer.HataSayisi++; TasmaOlcer.SonHata = e.GetType().Name + ": " + e.Message; }
            }
            if (EditorApplication.timeSinceStartup - son < 5.0) return;
            son = EditorApplication.timeSinceStartup;
            TasmaOlcer.Yaz(yol);
        };
        EditorApplication.quitting += () => TasmaOlcer.Yaz(yol);
    }

    // -uzunTus (Fable): oyuncu tuslari uzun adli tuslara atanmis gibi (yalniz bellekte, PlayerPrefs'e yazilmaz): rozet / ipucu / istem / ayarlar
    static bool uzunTus;
    // son yuva (Fable): KeypadMultiply "KEYPADMULTIPLY" (14 harf) Nasil Oynanir cipinden tasti -> Tuslar.Yazi'ya "NUM *" kisa adlari eklendi;
    // simdi atanabilen en uzun KeyCode adi ScrollLock "SCROLLLOCK" (10 harf; ok / shift / windows yasak)
    static readonly KeyCode[] UzunTuslar = { KeyCode.Mouse2, KeyCode.PageDown, KeyCode.LeftControl, KeyCode.Mouse3, KeyCode.RightControl, KeyCode.ScrollLock };
    static void UzunTusUygula()
    {
        if (!uzunTus || Tuslar.Al(Tuslar.Eylem.Fener) == UzunTuslar[0]) return;
        var bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var tus = typeof(Tuslar).GetField("tuslar", bf)?.GetValue(null) as KeyCode[];
        var kay = typeof(Tuslar).GetField("kayitli", bf)?.GetValue(null) as KeyCode[];
        if (tus == null) return;
        for (int k = 0; k < tus.Length && k < UzunTuslar.Length; k++) { tus[k] = UzunTuslar[k]; if (kay != null) kay[k] = UzunTuslar[k]; }
        (typeof(Tuslar).GetField("Degisti", bf)?.GetValue(null) as Action)?.Invoke();
    }

    static readonly System.Reflection.MethodInfo olcekle =typeof(CanvasScaler).GetMethod("Handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    // ekran tuvallerini oranW x oranH dokuya cizen gizli kameraya bagla (yeni kurulan tuvaller de sonraki taramada)
    static void OranBagla()
    {
        if (oranW <= 0 || oranH <= 0) return;
        GirisArayuzu.testOrani = oranW / (float)oranH;
        if (oranKamera == null)
        {
            var go = new GameObject("TasmaOranKamera");
            Object.DontDestroyOnLoad(go);
            oranKamera = go.AddComponent<Camera>();
            oranKamera.cullingMask = 0;
            oranKamera.clearFlags = CameraClearFlags.SolidColor;
            oranKamera.backgroundColor = Color.black;
            oranKamera.depth = -100;
            oranKamera.farClipPlane = 50f;
            go.transform.position = new Vector3(0f, -5000f, 0f);
            oranKamera.targetTexture = new RenderTexture(oranW, oranH, 24);
        }
        foreach (var c in Object.FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = oranKamera;
            c.planeDistance = 1f;
            var s = c.GetComponent<CanvasScaler>();
            if (s != null && olcekle != null) olcekle.Invoke(s, null);
        }
    }
}
