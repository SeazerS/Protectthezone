using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// tüm silahların elleri: düz koyu eldiven (tek renk sırt + parmak, biraz açık avuç, bilekte sade manşet); desen / dikiş yok, model detayı kaldırmıyordu.
// kol derisinin dokusu kopyalanıp kemik ağırlıklarına ve avuç yönüne göre boyanır; derinin kırışık gölgesi hafif kalır. kol deri kalır.
// Oyun > Eldiven > Kur: dokuyu üretir, silah prefablarının kol malzemesini değiştirir (sahnelere dokunmaz, örnekler prefabı izler)
public static class EldivenKurulum
{
    const string Klasor = "Assets/Model/Eldiven/";
    const string DokuYol = Klasor + "Eldiven_Renk.png", MalYol = Klasor + "Eldiven_Kol_Malzeme.mat";
    const string KaynakPrefab = "Assets/Prefab/Weapons/Pompalı.prefab";
    const string DeriMalYol = "Assets/Character/3rd Party Assets/FPS/Materials/young_lightskinned_male_diffuse2.mat";
    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Weapons/FPS-AK47.prefab", "Assets/Prefab/Weapons/Magnum.prefab", "Assets/Prefab/Weapons/Pompalı.prefab",
        "Assets/Prefab/Weapons/Sniper.prefab", "Assets/Resources/Balta.prefab",
    };
    static readonly string[] ParmakAdlari = { "thumb", "index", "middle", "ring", "pinky" };
    enum Tur { Yok, Avuc, Bilek, Parmak, Kol }

    // renkler (sRGB): sırt + parmaklar, avuç, manşet; mat deri
    static readonly Color32 SirtRengi = new Color32(72, 71, 74, 255), AvucRengi = new Color32(92, 87, 82, 255), MansetRengi = new Color32(54, 54, 57, 255);
    // bitiş: bilekten ön kol boyunun %17'si yukarı, manşet şeridi %8
    const float Parlaklik = 0.45f, KirisikPayi = 0.55f, Kesim = -0.17f, MansetBoyu = 0.08f;

    [MenuItem("Oyun/Eldiven/Kur")]
    public static void Kur()
    {
        var m = Malzeme(true);
        if (m == null) return;
        int n = 0;
        foreach (string yol in Prefablar)
        {
            if (!File.Exists(yol)) continue;
            var go = PrefabUtility.LoadPrefabContents(yol);
            bool degisti = KollaraUygula(go, m);
            if (degisti) { PrefabUtility.SaveAsPrefabAsset(go, yol); n++; }
            PrefabUtility.UnloadPrefabContents(go);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"EldivenKurulum: {n} prefaba eldiven malzemesi takildi");
    }

    public static void KurBatch() { Kur(); EditorApplication.Exit(0); }

    // derili kol SMR'lerine eldiven malzemesi (deri malzemesi / eski balta eldiveni yerine)
    public static bool KollaraUygula(GameObject go, Material m)
    {
        bool degisti = false;
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = smr.sharedMaterials;
            bool bu = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || mats[i] == m) continue;
                if (mats[i].name.Contains("lightskinned") || mats[i].name.Contains("Balta_Kol")) { mats[i] = m; bu = true; }
            }
            if (bu) { smr.sharedMaterials = mats; degisti = true; }
        }
        return degisti;
    }

    public static Material Malzeme(bool yenidenBoya)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MalYol);
        if (m != null && !yenidenBoya) return m;
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(KaynakPrefab);
        var smr = kaynak != null ? kaynak.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.sharedMesh != null && r.bones != null && r.bones.Length > 10) : null;
        if (smr == null) { Debug.LogError("EldivenKurulum: kol derisi bulunamadi: " + KaynakPrefab); return null; }
        // boya hep orijinal deriden: prefab artık eldiven malzemesini taşıyor, ondan okursak eski boyanın üstüne boyar (kol lacivert kalıyordu)
        var deri = AssetDatabase.LoadAssetAtPath<Material>(DeriMalYol) ?? smr.sharedMaterials.FirstOrDefault(x => x != null && x.name.Contains("lightskinned")) ?? smr.sharedMaterial;
        if (deri == null || deri.name.Contains("Eldiven")) { Debug.LogError("EldivenKurulum: orijinal deri malzemesi bulunamadi: " + DeriMalYol); return null; }
        var tex = deri != null ? (deri.HasProperty("_BaseMap") ? deri.GetTexture("_BaseMap") : deri.mainTexture) as Texture2D : null;
        if (tex == null) { Debug.LogError("EldivenKurulum: deri dokusu yok"); return null; }
        Directory.CreateDirectory(Klasor);
        Boya(smr, tex);
        AssetDatabase.ImportAsset(DokuYol, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(DokuYol) is TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        if (m == null) { m = new Material(deri); AssetDatabase.CreateAsset(m, MalYol); }
        else m.CopyPropertiesFromMaterial(deri);
        var yeni = AssetDatabase.LoadAssetAtPath<Texture2D>(DokuYol);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", yeni);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", yeni);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Parlaklik);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    static Texture2D DokuKopyasi(Texture2D tex)
    {
        // doku okunabilir olmasa da olsun: render dokusu üzerinden
        var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(tex, rt);
        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        var kopya = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false, false);
        kopya.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
        kopya.Apply();
        RenderTexture.active = onceki;
        RenderTexture.ReleaseTemporary(rt);
        return kopya;
    }

    static void Boya(SkinnedMeshRenderer smr, Texture2D tex)
    {
        Mesh ag = smr.sharedMesh;
        var kemikler = smr.bones;
        var bind = ag.bindposes;
        int nb = kemikler.Length;
        var tur = new Tur[nb]; var taraf = new char[nb];
        for (int i = 0; i < nb; i++)
        {
            string ad = kemikler[i] != null ? kemikler[i].name : "";
            taraf[i] = ad.EndsWith("_r") || ad.Contains("_r.") || ad.Contains("_r_") ? 'r' : (ad.EndsWith("_l") || ad.Contains("_l.") || ad.Contains("_l_") ? 'l' : ' ');
            if (ad.StartsWith("hand_")) tur[i] = Tur.Avuc;
            else if (ad.EndsWith(".001")) tur[i] = Tur.Bilek;
            else if (ParmakAdlari.Any(p => ad.StartsWith(p + "_"))) tur[i] = Tur.Parmak;
            else if (ad.StartsWith("lowerarm_") || ad.StartsWith("upperarm_") || ad.StartsWith("clavicle") || ad.StartsWith("spine") || ad.StartsWith("neck")) tur[i] = Tur.Kol;
        }
        // bağlama pozunda kemik yerleri (ağ uzayı) -> avuç yönü: işaret-serçe-el düzleminin baş parmak kökü tarafı
        Vector3 KemikYeri(int i) => bind[i].inverse.GetColumn(3);
        int Bul(string ad) => System.Array.FindIndex(kemikler, k => k != null && k.name == ad);
        var avucN = new Dictionary<char, Vector3>();
        // eldiven bileği kol ekseninde sabit mesafede biter: kemik ağırlığına göre kesince kenar yırtık gibi çıkıyordu
        var bilek = new Dictionary<char, Vector3>(); var eksen = new Dictionary<char, Vector3>(); var onkol = new Dictionary<char, float>();
        foreach (char t in "rl")
        {
            int h = Bul("hand_" + t), ix = Bul("index_01_" + t), pk = Bul("pinky_01_" + t), th = Bul("thumb_02_" + t), dirsek = Bul("lowerarm_" + t);
            if (h < 0) continue;
            if (ix >= 0 && pk >= 0 && th >= 0)
            {
                Vector3 n = Vector3.Cross(KemikYeri(ix) - KemikYeri(h), KemikYeri(pk) - KemikYeri(h)).normalized;
                if (Vector3.Dot(KemikYeri(th) - KemikYeri(h), n) < 0f) n = -n;
                avucN[t] = n;
            }
            if (dirsek >= 0)
            {
                Vector3 d = KemikYeri(h) - KemikYeri(dirsek);
                bilek[t] = KemikYeri(h); eksen[t] = d.normalized; onkol[t] = d.magnitude;
            }
        }
        var bw = ag.boneWeights; var nrm = ag.normals; var uv = ag.uv; var tris = ag.triangles; var kon = ag.vertices;
        int V = ag.vertexCount;
        // ileri: bilekten parmaklara doğru mesafe (ön kol boyu birimi), kolMu: kol / el köşesi
        var ileri = new float[V]; var avuc = new float[V]; var kolMu = new bool[V];
        for (int v = 0; v < V; v++)
        {
            var b = bw[v];
            var agirlik = new[] { (b.boneIndex0, b.weight0), (b.boneIndex1, b.weight1), (b.boneIndex2, b.weight2), (b.boneIndex3, b.weight3) };
            char t = ' '; float enb = 0f, kol = 0f;
            foreach (var (idx, w) in agirlik)
            {
                if (w <= 0f) continue;
                if (tur[idx] != Tur.Yok) kol += w;
                if (w > enb && taraf[idx] != ' ') { enb = w; t = taraf[idx]; }
            }
            kolMu[v] = t != ' ' && bilek.ContainsKey(t) && kol > 0.5f;
            ileri[v] = kolMu[v] ? Vector3.Dot(kon[v] - bilek[t], eksen[t]) / onkol[t] : -9f;
            avuc[v] = t != ' ' && avucN.ContainsKey(t) && nrm != null && nrm.Length == V ? Vector3.Dot(nrm[v], avucN[t]) : 0f;
        }

        var kopya = DokuKopyasi(tex);
        var px = kopya.GetPixels32();
        int W = tex.width, H = tex.height, boyanan = 0;
        // önce: hangi piksel ne kadar eldiven (kenar 1 piksel yumuşak), manşet, avuç; hangi piksel hiçbir üçgende değil (boşluk)
        var kapli = new bool[W * H];
        var kapsama = new float[W * H];
        var manset = new float[W * H];
        var avucPayi = new float[W * H];
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
            bool eldiven = kolMu[ia] && kolMu[ib] && kolMu[ic] && Mathf.Max(ileri[ia], ileri[ib], ileri[ic]) > Kesim - 0.05f;
            Vector2 pa = Vector2.Scale(uv[ia], new Vector2(W, H)), pb = Vector2.Scale(uv[ib], new Vector2(W, H)), pc = Vector2.Scale(uv[ic], new Vector2(W, H));
            float det = (pb.x - pa.x) * (pc.y - pa.y) - (pc.x - pa.x) * (pb.y - pa.y);
            if (Mathf.Abs(det) < 1e-6f) continue;
            // ileri değerinin piksel başına değişimi: kenar yumuşatma için
            float dvx = (pc.y - pa.y) / det, dvy = -(pc.x - pa.x) / det, dwx = -(pb.y - pa.y) / det, dwy = (pb.x - pa.x) / det;
            float gx = (ileri[ib] - ileri[ia]) * dvx + (ileri[ic] - ileri[ia]) * dwx, gy = (ileri[ib] - ileri[ia]) * dvy + (ileri[ic] - ileri[ia]) * dwy;
            float egim = Mathf.Max(1e-6f, Mathf.Sqrt(gx * gx + gy * gy));
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.x, pb.x, pc.x)) - 1), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(pa.x, pb.x, pc.x)) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, pb.y, pc.y)) - 1), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(pa.y, pb.y, pc.y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float qx = x + 0.5f, qy = y + 0.5f;
                    float v = ((qx - pa.x) * (pc.y - pa.y) - (pc.x - pa.x) * (qy - pa.y)) / det;
                    float w = ((pb.x - pa.x) * (qy - pa.y) - (qx - pa.x) * (pb.y - pa.y)) / det;
                    float u = 1f - v - w;
                    const float pay = -0.04f;
                    if (u < pay || v < pay || w < pay) continue;
                    int k = y * W + x;
                    kapli[k] = true;
                    if (!eldiven) continue;
                    float ilr = u * ileri[ia] + v * ileri[ib] + w * ileri[ic];
                    float c = Mathf.Clamp01((ilr - Kesim) / egim + 0.5f);
                    if (c <= kapsama[k]) continue;
                    kapsama[k] = c;
                    manset[k] = Mathf.Clamp01((Kesim + MansetBoyu - ilr) / egim + 0.5f);
                    float av = u * avuc[ia] + v * avuc[ib] + w * avuc[ic];
                    // avuç rengi yumuşak geçsin, bilekte avuç olmasın
                    avucPayi[k] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.5f, av)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.02f, 0.08f, ilr));
                }
        }

        double toplam = 0; int sayi = 0;
        for (int k = 0; k < px.Length; k++)
            if (kapsama[k] > 0.5f) { toplam += Parlak(px[k]); sayi++; }
        float ort = sayi > 0 ? (float)(toplam / sayi) : 0.5f;
        var dolu = new bool[W * H];
        for (int k = 0; k < px.Length; k++)
        {
            if (kapsama[k] <= 0f) continue;
            // derinin kırışık gölgesi hafifçe kalsın, desen yok
            float ton = Mathf.Clamp(1f + KirisikPayi * (Parlak(px[k]) - ort) / Mathf.Max(0.05f, ort), 0.7f, 1.25f);
            Color renk = Color.Lerp(Color.Lerp(SirtRengi, AvucRengi, avucPayi[k]), MansetRengi, manset[k]) * ton;
            renk.a = 1f;
            px[k] = Color32.Lerp(px[k], renk, kapsama[k]);
            dolu[k] = kapsama[k] > 0.5f;
            boyanan++;
        }
        // UV adalarının dışındaki boşluğa eldiven rengi taşsın: yoksa uzaktan (mip) parmak kenarlarında deri çizgisi kalıyor
        var yeni = new List<int>();
        for (int tur2 = 0; tur2 < 8; tur2++)
        {
            yeni.Clear();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int k = y * W + x;
                    if (kapli[k] || dolu[k]) continue;
                    int kom = x > 0 && dolu[k - 1] ? k - 1 : x < W - 1 && dolu[k + 1] ? k + 1 : y > 0 && dolu[k - W] ? k - W : y < H - 1 && dolu[k + W] ? k + W : -1;
                    if (kom < 0) continue;
                    px[k] = px[kom];
                    yeni.Add(k);
                }
            foreach (int k in yeni) dolu[k] = true;
        }
        kopya.SetPixels32(px);
        kopya.Apply();
        File.WriteAllBytes(DokuYol, kopya.EncodeToPNG());
        Object.DestroyImmediate(kopya);
        Debug.Log($"EldivenKurulum: {boyanan} piksel boyandi ({W}x{H}), avuc yonu {string.Join(",", avucN.Keys)}, bilek ekseni {string.Join(",", onkol.Select(o => o.Key + " " + o.Value.ToString("F3")))}");
    }

    static float Parlak(Color32 e) => (0.30f * e.r + 0.59f * e.g + 0.11f * e.b) / 255f;
}
