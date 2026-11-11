using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// tüm silahların elleri: siyah taktik eldiven (deri sırt, kumaş parmaklar, boğum pedleri, açık deri avuç, dikişler); kol deri kalır, sadece el boyanır.
// kol derisinin dokusu kopyalanıp kemik ağırlıklarına ve avuç yönüne göre boyanır; derinin kırışıklık gölgesi kalır.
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
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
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
        var tur = new Tur[nb]; var taraf = new char[nb]; var bogum = new int[nb];
        for (int i = 0; i < nb; i++)
        {
            string ad = kemikler[i] != null ? kemikler[i].name : "";
            taraf[i] = ad.EndsWith("_r") || ad.Contains("_r.") || ad.Contains("_r_") ? 'r' : (ad.EndsWith("_l") || ad.Contains("_l.") || ad.Contains("_l_") ? 'l' : ' ');
            if (ad.StartsWith("hand_")) tur[i] = Tur.Avuc;
            else if (ad.EndsWith(".001")) tur[i] = Tur.Bilek;
            else if (ParmakAdlari.Any(p => ad.StartsWith(p + "_"))) { tur[i] = Tur.Parmak; bogum[i] = ad.Contains("_01") ? 1 : ad.Contains("_02") ? 2 : 3; }
            else if (ad.StartsWith("lowerarm_") || ad.StartsWith("upperarm_") || ad.StartsWith("clavicle") || ad.StartsWith("spine") || ad.StartsWith("neck")) tur[i] = Tur.Kol;
        }
        // bağlama pozunda kemik yerleri (ağ uzayı) -> avuç yönü: işaret-serçe-el düzleminin baş parmak kökü tarafı
        Vector3 KemikYeri(int i) => bind[i].inverse.GetColumn(3);
        int Bul(string ad) => System.Array.FindIndex(kemikler, k => k != null && k.name == ad);
        var avucN = new Dictionary<char, Vector3>();
        foreach (char t in "rl")
        {
            int h = Bul("hand_" + t), ix = Bul("index_01_" + t), pk = Bul("pinky_01_" + t), th = Bul("thumb_02_" + t);
            if (h < 0 || ix < 0 || pk < 0 || th < 0) continue;
            Vector3 n = Vector3.Cross(KemikYeri(ix) - KemikYeri(h), KemikYeri(pk) - KemikYeri(h)).normalized;
            if (Vector3.Dot(KemikYeri(th) - KemikYeri(h), n) < 0f) n = -n;
            avucN[t] = n;
        }
        var bw = ag.boneWeights; var nrm = ag.normals; var uv = ag.uv; var tris = ag.triangles;
        int V = ag.vertexCount;
        var wEl = new float[V]; var wKol = new float[V]; var wParmak = new float[V]; var wKok = new float[V]; var avuc = new float[V];
        var agirlik = new (int idx, float w)[V][];
        for (int v = 0; v < V; v++)
        {
            var b = bw[v];
            agirlik[v] = new[] { (b.boneIndex0, b.weight0), (b.boneIndex1, b.weight1), (b.boneIndex2, b.weight2), (b.boneIndex3, b.weight3) };
            char t = ' '; float enb = 0f;
            foreach (var (idx, w) in agirlik[v])
            {
                if (w <= 0f) continue;
                switch (tur[idx])
                {
                    case Tur.Avuc: case Tur.Bilek: wEl[v] += w; break;
                    case Tur.Parmak: wEl[v] += w; wParmak[v] += w; if (bogum[idx] == 1) wKok[v] += w; break;
                    case Tur.Kol: wKol[v] += w; break;
                }
                if (w > enb && taraf[idx] != ' ') { enb = w; t = taraf[idx]; }
            }
            avuc[v] = t != ' ' && avucN.ContainsKey(t) && nrm != null && nrm.Length == V ? Vector3.Dot(nrm[v], avucN[t]) : 0f;
        }

        var kopya = DokuKopyasi(tex);
        var px = kopya.GetPixels32();
        int W = tex.width, H = tex.height, boyanan = 0;
        const float esik = 0.45f;
        var kemikSeti = new List<int>(12);
        var kw = new float[12];
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
            if (wEl[ia] < esik && wEl[ib] < esik && wEl[ic] < esik) continue;
            kemikSeti.Clear();
            foreach (int vi in new[] { ia, ib, ic }) foreach (var (idx, w) in agirlik[vi]) if (w > 0f && tur[idx] != Tur.Yok && !kemikSeti.Contains(idx)) kemikSeti.Add(idx);
            Vector2 pa = Vector2.Scale(uv[ia], new Vector2(W, H)), pb = Vector2.Scale(uv[ib], new Vector2(W, H)), pc = Vector2.Scale(uv[ic], new Vector2(W, H));
            float det = (pb.x - pa.x) * (pc.y - pa.y) - (pc.x - pa.x) * (pb.y - pa.y);
            if (Mathf.Abs(det) < 1e-6f) continue;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.x, pb.x, pc.x)) - 1), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(pa.x, pb.x, pc.x)) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, pb.y, pc.y)) - 1), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(pa.y, pb.y, pc.y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float qx = x + 0.5f, qy = y + 0.5f;
                    float v = ((qx - pa.x) * (pc.y - pa.y) - (pc.x - pa.x) * (qy - pa.y)) / det;
                    float w = ((pb.x - pa.x) * (qy - pa.y) - (qx - pa.x) * (pb.y - pa.y)) / det;
                    float u = 1f - v - w;
                    const float pay = -0.04f;    // dikiş kalmasın diye kenardan bir piksel taşar
                    if (u < pay || v < pay || w < pay) continue;
                    float el = u * wEl[ia] + v * wEl[ib] + w * wEl[ic];
                    // sadece el: kol / beden deri kalir (kol boyasi istenmedi)
                    if (el < esik) continue;
                    // dikiş: iki en büyük kemik ağırlığı birbirine yakın (eklem / boğum / bilek sınırı)
                    float en1 = 0f, en2 = 0f;
                    for (int s = 0; s < kemikSeti.Count; s++)
                    {
                        int idx = kemikSeti[s];
                        float wb = 0f;
                        foreach (var (j, wj) in agirlik[ia]) if (j == idx) wb += u * wj;
                        foreach (var (j, wj) in agirlik[ib]) if (j == idx) wb += v * wj;
                        foreach (var (j, wj) in agirlik[ic]) if (j == idx) wb += w * wj;
                        if (wb > en1) { en2 = en1; en1 = wb; } else if (wb > en2) en2 = wb;
                    }
                    bool dikis = en1 > 0.3f && en2 > 0.3f * en1 && en1 - en2 < 0.14f;
                    int k = y * W + x;
                    Color32 e = px[k];
                    float lum = (0.30f * e.r + 0.59f * e.g + 0.11f * e.b) / 255f;
                    float ton = (0.30f + 1.30f * lum) * (0.92f + 0.16f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f));
                    float r, g, b;
                    {
                        float av = u * avuc[ia] + v * avuc[ib] + w * avuc[ic];
                        float par = u * wParmak[ia] + v * wParmak[ib] + w * wParmak[ic];
                        float kok = u * wKok[ia] + v * wKok[ib] + w * wKok[ic];
                        if (av > 0.35f) { r = 150f; g = 110f; b = 78f; if (par > 0.5f) { r *= 0.92f; g *= 0.92f; b *= 0.92f; } }   // avuç: açık deri
                        else if (par > 0.5f)
                        {
                            float orgu = 0.86f + 0.28f * Mathf.PerlinNoise(x * 0.9f, y * 0.9f);                           // parmaklar: kumaş
                            r = 108f * orgu; g = 110f * orgu; b = 114f * orgu;
                        }
                        else if (av < -0.35f && kok > 0.12f && kok < 0.65f) { r = 128f; g = 130f; b = 134f; }          // boğum pedleri
                        else { r = 74f; g = 72f; b = 76f; }                                                              // sırt / bilek: siyah deri
                        if (dikis) { r = 165f; g = 163f; b = 160f; ton *= 0.9f; }
                    }
                    px[k] = new Color32((byte)Mathf.Clamp(r * ton, 0, 255), (byte)Mathf.Clamp(g * ton, 0, 255), (byte)Mathf.Clamp(b * ton, 0, 255), 255);
                    boyanan++;
                }
        }
        kopya.SetPixels32(px);
        kopya.Apply();
        File.WriteAllBytes(DokuYol, kopya.EncodeToPNG());
        Object.DestroyImmediate(kopya);
        Debug.Log($"EldivenKurulum: {boyanan} piksel boyandi ({W}x{H}), avuc yonu {string.Join(",", avucN.Keys)}");
    }
}
