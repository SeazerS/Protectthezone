using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// tüm silahların elleri: taktik eldiven. 15.12 kullanıcı: "sol eldeki parmaklar hiç belli olmuyor; eldiven düz siyah, belirgin çizgi ve renk kullan".
// Eskisi tek renk koyu gri (taban rengi x0.64 ile ekranda ~siyah), normal haritası yok, malzemede parlama kapalıydı: parmaklar gölgede tek kütle.
// Şimdi kemik ağırlıklarından el haritası: boğum sırası (bilek -1, avuç 0, parmak 1-3), avuç / sırt yönü, bilekten uzaklık. Bölgeler:
//   sırt antrasit kumaş (ince ripstop), boğumda açık gri kabarık kauçuk koruma (kan kızılı dikişli), parmak sırtında boğum boğum ped (arası oluk),
//   avuç sıcak gri sentetik deri, parmak uçları bir ton açık, avuç / sırt sınırında oluk + dikiş, bilekte nervürlü manşet ve haki cırt bant.
// Üç doku: renk (kol derisinin kopyası, yalnız eller boyanır), normal (oluk / ped / dikiş derinliği), parlaklık (kauçuk > deri > kumaş; deri kol parlamaz).
// Oyun > Eldiven > Kur: dokuları üretir, silah prefablarının kol malzemesini değiştirir (sahnelere dokunmaz, örnekler prefabı izler)
public static class EldivenKurulum
{
    const string Klasor = "Assets/Model/Eldiven/";
    const string DokuYol = Klasor + "Eldiven_Renk.png", NormalYol = Klasor + "Eldiven_Normal.png", ParlakYol = Klasor + "Eldiven_Parlak.png";
    const string MalYol = Klasor + "Eldiven_Kol_Malzeme.mat";
    const string KaynakPrefab = "Assets/Prefab/Weapons/Pompalı.prefab";
    const string DeriMalYol = "Assets/Character/3rd Party Assets/FPS/Materials/young_lightskinned_male_diffuse2.mat";
    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Weapons/FPS-AK47.prefab", "Assets/Prefab/Weapons/Magnum.prefab", "Assets/Prefab/Weapons/Pompalı.prefab",
        "Assets/Prefab/Weapons/Sniper.prefab", "Assets/Resources/Balta.prefab",
    };
    static readonly string[] ParmakAdlari = { "thumb", "index", "middle", "ring", "pinky" };
    enum Tur { Yok, Avuc, Bilek, Parmak, Kol }

    // ekranda görünen renkler (sRGB; malzemenin taban rengi çarpanı dokuda telafi edilir). Avuç ten rengine kaçmasın: kum rengi deri
    // karanlıkta çıplak el gibi duruyordu (keleşin ön kabzasındaki sol el); renk vurgusu kan kızılı dikiş ve haki bantla
    // gölgedeki sol yumrukta parmakları komşu yüzeylerin ton farkı ayırır: koruma ve pedler kumaştan belirgin açık (doğrusalda 2-3 kat);
    // 104 / 140'ta gün ışığında eldiven beyaza dönüyordu, orta-koyu aralıkta kalır
    static readonly Color32 Kumas = new Color32(56, 58, 62, 255), Ped = new Color32(88, 90, 94, 255), Koruma = new Color32(114, 114, 110, 255);
    static readonly Color32 Deri = new Color32(80, 78, 75, 255), ParmakUcu = new Color32(98, 96, 92, 255), Manset = new Color32(42, 43, 46, 255);
    static readonly Color32 CirtBant = new Color32(78, 80, 66, 255), Dikis = new Color32(156, 56, 46, 255);
    // bitiş: bilekten ön kol boyunun %17'si yukarı, manşet şeridi %8, cırt bant %7. Derinin kırışık / kıl izi eldivende neredeyse yok
    const float Kesim = -0.17f, MansetBoyu = 0.08f, BantBoyu = 0.07f, KirisikPayi = 0.08f, NormalGucu = 2.2f;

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
        Color taban = deri.HasProperty("_BaseColor") ? deri.GetColor("_BaseColor") : Color.white;
        Directory.CreateDirectory(Klasor);
        Boya(smr, tex, taban);
        Ice(DokuYol, TextureImporterType.Default, true);
        Ice(NormalYol, TextureImporterType.NormalMap, false);
        Ice(ParlakYol, TextureImporterType.Default, false);
        if (m == null) { m = new Material(deri); AssetDatabase.CreateAsset(m, MalYol); }
        else m.CopyPropertiesFromMaterial(deri);
        var renk = AssetDatabase.LoadAssetAtPath<Texture2D>(DokuYol);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", renk);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", renk);
        // normal: oluk / ped / dikiş ışıkta okunsun
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalYol));
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        // parlama açık (SimpleLit: 0 = doku + renk), parlaklık dokunun alfasında; renk beyaz, düzgünlük 1 (doku tam söz sahibi)
        m.SetFloat("_SpecularHighlights", 0f);
        m.SetFloat("_SmoothnessSource", 0f);
        m.SetTexture("_SpecGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ParlakYol));
        m.SetColor("_SpecColor", Color.white);
        m.SetFloat("_Smoothness", 1f);
        m.EnableKeyword("_SPECGLOSSMAP");
        m.DisableKeyword("_SPECULAR_COLOR");
        m.DisableKeyword("_GLOSSINESS_FROM_BASE_ALPHA");
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        Debug.Log($"EldivenKurulum: malzeme {m.shader.name}, anahtarlar {string.Join(" ", m.shaderKeywords)}, taban rengi {taban}");
        return m;
    }

    static void Ice(string yol, TextureImporterType tip, bool srgb)
    {
        AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti)
        {
            ti.textureType = tip; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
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

    // ekranda hedef renk görünsün: doku = hedef / taban rengi (doğrusal uzayda; malzemenin 0.64'ü doğrusalda 0.37, eski eldiveni karartan buydu)
    static Color Telafi(Color32 hedef, Color taban)
    {
        Color h = ((Color)hedef).linear, t = QualitySettings.activeColorSpace == ColorSpace.Linear ? taban.linear : taban;
        return new Color(Mathf.Clamp01(h.r / Mathf.Max(0.05f, t.r)), Mathf.Clamp01(h.g / Mathf.Max(0.05f, t.g)), Mathf.Clamp01(h.b / Mathf.Max(0.05f, t.b)), 1f).gamma;
    }

    static float Kaydir(float x, float a, float b) => Mathf.Clamp01((x - a) / (b - a));
    // [a, b] bandı, kenar 1 piksel yumuşak (g: değerin piksel başına değişimi)
    static float Bant(float s, float a, float b, float g) => Mathf.Clamp01((s - a) / g + 0.5f) * Mathf.Clamp01((b - s) / g + 0.5f);
    // c değerinde genişliği 'gen' piksel çizgi (gauss)
    static float Cizgi(float s, float c, float g, float gen) { float d = (s - c) / g / Mathf.Max(0.5f, gen * 0.5f); return Mathf.Exp(-0.5f * d * d * 2.8f); }
    static float Kirp(float x) => Mathf.Clamp01(x);

    static float Gurultu(int x, int y, int t)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + t * 2246822519u);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    static void Boya(SkinnedMeshRenderer smr, Texture2D tex, Color taban)
    {
        Mesh ag = smr.sharedMesh;
        var kemikler = smr.bones;
        var bind = ag.bindposes;
        int nb = kemikler.Length;
        var tur = new Tur[nb]; var taraf = new char[nb]; var sira = new float[nb]; var basP = new bool[nb];
        for (int i = 0; i < nb; i++)
        {
            string ad = kemikler[i] != null ? kemikler[i].name : "";
            taraf[i] = ad.EndsWith("_r") || ad.Contains("_r.") || ad.Contains("_r_") ? 'r' : (ad.EndsWith("_l") || ad.Contains("_l.") || ad.Contains("_l_") ? 'l' : ' ');
            if (ad.StartsWith("hand_")) { tur[i] = Tur.Avuc; sira[i] = 0f; }
            else if (ad.EndsWith(".001")) { tur[i] = Tur.Bilek; sira[i] = -0.5f; }
            else if (ParmakAdlari.Any(p => ad.StartsWith(p + "_")))
            {
                tur[i] = Tur.Parmak;
                basP[i] = ad.StartsWith("thumb_");
                // index_02_l -> 2; uç kemiği (04) 3 sayılır
                string[] p = ad.Split('_');
                sira[i] = p.Length > 1 && int.TryParse(p[1], out int s) ? Mathf.Clamp(s, 1, 3) : 2f;
            }
            else if (ad.StartsWith("lowerarm_") || ad.StartsWith("upperarm_") || ad.StartsWith("clavicle") || ad.StartsWith("spine") || ad.StartsWith("neck")) { tur[i] = Tur.Kol; sira[i] = -1f; }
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
        // 15.12 parmak kolonları (bağlama pozunda parmaklar düz): boğum hattında işaret -> serçe yanal konumu, komşu parmak kökleri arası sınırlar.
        // yumrukta dört parmağın sırtı / tek parça koruma tek blok gibi duruyordu; sınırlarda oluk her parmağı ayırır
        var kolK = new Dictionary<char, Vector3>(); var kolLat = new Dictionary<char, Vector3>(); var kolSinir = new Dictionary<char, float[]>();
        var kolMerkez = new Dictionary<char, float[]>();
        foreach (char t in "rl")
        {
            int[] kok = { Bul("index_01_" + t), Bul("middle_01_" + t), Bul("ring_01_" + t), Bul("pinky_01_" + t) };
            if (kok.Any(i => i < 0)) continue;
            Vector3 k0 = KemikYeri(kok[0]), k3 = KemikYeri(kok[3]);
            float gen = (k3 - k0).magnitude;
            kolK[t] = k0; kolLat[t] = (k3 - k0) / Mathf.Max(1e-6f, gen * gen);   // dot(v - k0, kolLat) = 0 işaret, 1 serçe
            kolSinir[t] = new float[3];
            for (int i = 0; i < 3; i++) kolSinir[t][i] = Vector3.Dot((KemikYeri(kok[i]) + KemikYeri(kok[i + 1])) * 0.5f - k0, kolLat[t]);
            kolMerkez[t] = kok.Select(i => Vector3.Dot(KemikYeri(i) - k0, kolLat[t])).ToArray();
        }
        var bw = ag.boneWeights; var nrm = ag.normals; var uv = ag.uv; var tris = ag.triangles; var kon = ag.vertices;
        int V = ag.vertexCount;
        // ileri: bilekten parmaklara mesafe (ön kol boyu birimi); avuc: normal . avuç yönü; srA: boğum sırası; bp: baş parmak payı; kolA: parmak kolonu
        var ileri = new float[V]; var avuc = new float[V]; var kolMu = new bool[V]; var srA = new float[V]; var bp = new float[V]; var kolA = new float[V];
        var yanV = new char[V];
        for (int v = 0; v < V; v++)
        {
            var b = bw[v];
            var agirlik = new[] { (b.boneIndex0, b.weight0), (b.boneIndex1, b.weight1), (b.boneIndex2, b.weight2), (b.boneIndex3, b.weight3) };
            char t = ' '; float enb = 0f, kol = 0f, sw = 0f, s = 0f, tw = 0f;
            foreach (var (idx, w) in agirlik)
            {
                if (w <= 0f) continue;
                if (tur[idx] != Tur.Yok) { kol += w; sw += w; s += w * sira[idx]; }
                if (basP[idx]) tw += w;
                if (w > enb && taraf[idx] != ' ') { enb = w; t = taraf[idx]; }
            }
            kolMu[v] = t != ' ' && bilek.ContainsKey(t) && kol > 0.5f;
            ileri[v] = kolMu[v] ? Vector3.Dot(kon[v] - bilek[t], eksen[t]) / onkol[t] : -9f;
            avuc[v] = t != ' ' && avucN.ContainsKey(t) && nrm != null && nrm.Length == V ? Vector3.Dot(nrm[v], avucN[t]) : 0f;
            srA[v] = sw > 0f ? s / sw : -1f;
            bp[v] = tw;
            yanV[v] = t;
            kolA[v] = t != ' ' && kolK.ContainsKey(t) ? Vector3.Dot(kon[v] - kolK[t], kolLat[t]) : -9f;
        }
        // parmağın kendi ekseninden yanal uzaklık (parmak kalınlığı birimi; işaret -> serçe yönü +): sırtta iki kenar oluğu için
        var parYan = new float[V];
        {
            int Cocuk(int i)
            {
                string ad = kemikler[i] != null ? kemikler[i].name : "";
                foreach (string p in ParmakAdlari.Skip(1))
                    for (int s = 1; s <= 3; s++)
                        foreach (char t in "rl")
                            if (ad == $"{p}_0{s}_{t}") return Bul(s < 3 ? $"{p}_0{s + 1}_{t}" : $"{p}_03_{t}_end");
                return -1;
            }
            var cocuk = Enumerable.Range(0, nb).Select(Cocuk).ToArray();
            int Baskin(BoneWeight b) => b.weight0 >= b.weight1 && b.weight0 >= b.weight2 && b.weight0 >= b.weight3 ? b.boneIndex0 : b.weight1 >= b.weight2 && b.weight1 >= b.weight3 ? b.boneIndex1 : b.weight2 >= b.weight3 ? b.boneIndex2 : b.boneIndex3;
            var bas0 = new int[V]; var yanHam = new float[V]; var uzak = new float[V];
            for (int v = 0; v < V; v++)
            {
                int bi = Baskin(bw[v]); bas0[v] = bi;
                if (bi < 0 || cocuk[bi] < 0 || !kolLat.ContainsKey(taraf[bi])) { bas0[v] = -1; continue; }
                Vector3 a = KemikYeri(bi), b = KemikYeri(cocuk[bi]), ab = b - a;
                Vector3 yak = a + ab * Mathf.Clamp01(Vector3.Dot(kon[v] - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                Vector3 latN = kolLat[taraf[bi]].normalized;
                latN = (latN - Vector3.Project(latN, ab)).normalized;
                yanHam[v] = Vector3.Dot(kon[v] - yak, latN);
                uzak[v] = (kon[v] - yak).magnitude;
            }
            var yaricap = new Dictionary<int, float>();
            foreach (var g in Enumerable.Range(0, V).Where(v => bas0[v] >= 0).GroupBy(v => bas0[v]))
            {
                var l = g.Select(v => uzak[v]).OrderBy(x => x).ToList();
                yaricap[g.Key] = Mathf.Max(1e-5f, l[l.Count / 2]);
            }
            for (int v = 0; v < V; v++) parYan[v] = bas0[v] >= 0 ? yanHam[v] / yaricap[bas0[v]] : 0f;
        }
        bool teget = ag.tangents != null && ag.tangents.Length == V;

        var kopya = DokuKopyasi(tex);
        var px = kopya.GetPixels32();
        int W = tex.width, H = tex.height, boyanan = 0;
        int N = W * H;
        // piksel başına: kapsama (kenar yumuşak), aradeğerli el haritası ve piksel başına değişimleri (çizgi kalınlığı için)
        var kapli = new bool[N]; var kapsama = new float[N];
        var pIl = new float[N]; var pAv = new float[N]; var pSr = new float[N]; var pBp = new float[N];
        var gIl = new float[N]; var gAv = new float[N]; var gSr = new float[N];
        var pKol = new float[N]; var gKol = new float[N]; var pPy = new float[N]; var gPy = new float[N]; var pYan = new char[N];
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
            bool eldiven = kolMu[ia] && kolMu[ib] && kolMu[ic] && Mathf.Max(ileri[ia], ileri[ib], ileri[ic]) > Kesim - 0.05f;
            Vector2 pa = Vector2.Scale(uv[ia], new Vector2(W, H)), pb = Vector2.Scale(uv[ib], new Vector2(W, H)), pc = Vector2.Scale(uv[ic], new Vector2(W, H));
            float det = (pb.x - pa.x) * (pc.y - pa.y) - (pc.x - pa.x) * (pb.y - pa.y);
            if (Mathf.Abs(det) < 1e-6f) continue;
            float dvx = (pc.y - pa.y) / det, dvy = -(pc.x - pa.x) / det, dwx = -(pb.y - pa.y) / det, dwy = (pb.x - pa.x) / det;
            float Egim(float[] f)
            {
                float gx = (f[ib] - f[ia]) * dvx + (f[ic] - f[ia]) * dwx, gy = (f[ib] - f[ia]) * dvy + (f[ic] - f[ia]) * dwy;
                return Mathf.Max(1e-5f, Mathf.Sqrt(gx * gx + gy * gy));
            }
            float eIl = eldiven ? Egim(ileri) : 1f, eAv = eldiven ? Egim(avuc) : 1f, eSr = eldiven ? Egim(srA) : 1f;
            float eKol = eldiven ? Egim(kolA) : 1f, ePy = eldiven ? Egim(parYan) : 1f;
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
                    float c = Mathf.Clamp01((ilr - Kesim) / eIl + 0.5f);
                    if (c <= kapsama[k]) continue;
                    kapsama[k] = c;
                    pIl[k] = ilr; gIl[k] = eIl;
                    pAv[k] = u * avuc[ia] + v * avuc[ib] + w * avuc[ic]; gAv[k] = eAv;
                    pSr[k] = u * srA[ia] + v * srA[ib] + w * srA[ic]; gSr[k] = eSr;
                    pBp[k] = u * bp[ia] + v * bp[ib] + w * bp[ic];
                    pKol[k] = u * kolA[ia] + v * kolA[ib] + w * kolA[ic]; gKol[k] = eKol;
                    pPy[k] = u * parYan[ia] + v * parYan[ib] + w * parYan[ic]; gPy[k] = ePy;
                    pYan[k] = yanV[ia];
                }
        }

        double toplam = 0; int sayi = 0;
        for (int k = 0; k < N; k++)
            if (kapsama[k] > 0.5f) { toplam += Parlak(px[k]); sayi++; }
        float ort = sayi > 0 ? (float)(toplam / sayi) : 0.5f;

        Color cKumas = Telafi(Kumas, taban), cPed = Telafi(Ped, taban), cKoruma = Telafi(Koruma, taban), cDeri = Telafi(Deri, taban), cUc = Telafi(ParmakUcu, taban);
        Color cManset = Telafi(Manset, taban), cBant = Telafi(CirtBant, taban), cDikis = Telafi(Dikis, taban);
        var yuk = new float[N];        // yükseklik (normal haritası için)
        var par = new Color32[N];      // parlaklık: rgb parlama rengi, a düzgünlük
        var dolu = new bool[N];
        float bantA = Kesim + MansetBoyu, bantB = bantA + BantBoyu;
        for (int k = 0; k < N; k++)
        {
            if (kapsama[k] <= 0f) continue;
            int x = k % W, y = k / W;
            float il = pIl[k], av = pAv[k], sr = pSr[k], th = Kirp(pBp[k]);
            float gi = gIl[k], ga = gAv[k], gs = gSr[k];
            float el = Kaydir(sr, -0.45f, -0.2f);                      // el / parmak (bilek ve kol değil)
            float avucY = Mathf.SmoothStep(0f, 1f, Kaydir(av, 0.05f, 0.30f)) * el;   // avuç yüzü
            float sirt = 1f - Mathf.SmoothStep(0f, 1f, Kaydir(av, -0.30f, 0.02f));   // sırt yüzü
            float uc = Mathf.SmoothStep(0f, 1f, Kaydir(sr, 2.40f, 2.62f));           // parmak ucu (deri sarılı)

            // taban: kumaş + çok ince ripstop (3 piksellik ızgara; 7'lik pul pul görünüyordu)
            Color renk = cKumas; float h = 0f, spec = 0.05f, duz = 0.25f;
            bool izgara = (x % 3 == 0) || (y % 3 == 0);
            if (izgara) { renk *= 0.96f; h -= 0.04f; }
            // parmak sırtı pedleri: 1. ve 2. boğum, arası oluk
            float ped = sirt * (1f - uc) * Mathf.Max(Bant(sr, 1.08f, 1.44f, gs), Bant(sr, 1.58f, 2.40f, gs));
            renk = Color.Lerp(renk, cPed, ped); h += 0.40f * ped; spec = Mathf.Lerp(spec, 0.06f, ped); duz = Mathf.Lerp(duz, 0.32f, ped);
            // boğum koruması: dört boğumun üstünde kabarık kauçuk (baş parmakta yok)
            float kor = sirt * (1f - th) * Bant(sr, 0.30f, 0.94f, gs);
            renk = Color.Lerp(renk, cKoruma, kor); h += 0.95f * kor; spec = Mathf.Lerp(spec, 0.13f, kor); duz = Mathf.Lerp(duz, 0.52f, kor);
            // avuç: sıcak gri sentetik deri, ince kabarcıklı; parmak uçları bir ton açık (yumrukta uçlar ayrı okunsun)
            float deri = Mathf.Max(avucY, uc * el);
            float kab = (Gurultu(x >> 1, y >> 1, 3) - 0.5f) * 0.16f;
            Color deriRenk = Color.Lerp(cDeri, cUc, uc);
            renk = Color.Lerp(renk, deriRenk * (1f + kab * 0.5f), deri); h = Mathf.Lerp(h, kab, deri); spec = Mathf.Lerp(spec, 0.08f, deri); duz = Mathf.Lerp(duz, 0.40f, deri);

            // oluklar: boğum araları (sırt ve yanlar), parmak ucu dikiş yeri (her yüz), koruma kenarı, avuç / sırt sınırı
            float oluk = 0f;
            oluk = Mathf.Max(oluk, (1f - avucY) * Mathf.Max(Cizgi(sr, 1.51f, gs, 2.2f), Cizgi(sr, 0.97f, gs, 1.6f) * (1f - th)));
            oluk = Mathf.Max(oluk, el * Cizgi(sr, 2.44f, gs, 2.2f));
            oluk = Mathf.Max(oluk, sirt * (1f - th) * Mathf.Max(Cizgi(sr, 0.30f, gs, 2.4f), Cizgi(sr, 0.94f, gs, 2.4f)));
            oluk = Mathf.Max(oluk, el * (1f - uc) * Cizgi(av, 0.08f, ga, 2.4f));
            // 15.12 parmaklar birbirinden ayrılsın: boğum korumasını dörde bölen kolon sınırları (elin sırtında) ve her parmağın sırtında iki kenar
            // oluğu (yumrukta parmaklar yan yana tek blok gibi duruyordu); avuçta ve baş parmakta yok
            // el adaları dokuda küçük (parmak ~30 px): çizgi tek başına uzaktan kayboluyor, parmak / boğum kubbe gibi gölgelenir
            float ayir = 0f, ayirBolge = (1f - avucY) * (1f - th) * Kaydir(sr, 0.2f, 0.32f);
            float parmakB = Kaydir(sr, 0.9f, 1.1f);
            if (kolSinir.TryGetValue(pYan[k], out var sinirlar))
                foreach (float b in sinirlar) ayir = Mathf.Max(ayir, Cizgi(pKol[k], b, gKol[k], 3.5f) * (1f - parmakB));
            float py = Mathf.Abs(pPy[k]);
            ayir = Mathf.Max(ayir, Cizgi(py, 0.80f, gPy[k], 3.0f) * parmakB);
            ayir *= ayirBolge;
            // parmak sırtı kubbe: ortası kabarık, kenara doğru koyu
            float kub = parmakB * ayirBolge;
            h += 0.55f * kub * Mathf.Clamp01(1f - py * py);
            renk *= 1f - 0.30f * kub * Mathf.SmoothStep(0f, 1f, Kaydir(py, 0.5f, 0.95f));
            // boğum koruması: her boğum ayrı kubbe
            if (kolMerkez.TryGetValue(pYan[k], out var merkezler))
            {
                float yari = 0.5f * (merkezler[1] - merkezler[0]);
                float cd = merkezler.Min(m => Mathf.Abs(pKol[k] - m)) / Mathf.Max(1e-4f, yari);
                float kb = kor * (1f - parmakB) * (1f - th);
                h += 0.5f * kb * Mathf.Clamp01(1f - cd * cd);
                renk *= 1f - 0.22f * kb * Mathf.SmoothStep(0f, 1f, Kaydir(cd, 0.6f, 1.0f));
            }
            renk = Color.Lerp(renk, renk * 0.40f, ayir);
            h -= 0.6f * ayir;
            oluk = Mathf.Max(oluk, ayir);
            // dikiş: oluğun yanında açık ince çizgi (koruma içi, avuç / sırt sınırının sırt tarafı)
            float dikis = 0f;
            dikis = Mathf.Max(dikis, sirt * (1f - th) * Mathf.Max(Cizgi(sr, 0.36f, gs, 1.1f), Cizgi(sr, 0.88f, gs, 1.1f)));
            dikis = Mathf.Max(dikis, el * (1f - uc) * Cizgi(av, -0.02f, ga, 1.1f));
            dikis *= ((x + y) / 3) % 2 == 0 ? 1f : 0.35f;   // kesik kesik dikiş

            // bilek: cırt bant (sırt yüzünde, kum rengi, kenarı oluklu) ve nervürlü manşet
            float bant = Bant(il, bantA, bantB, gi) * (1f - Mathf.SmoothStep(0f, 1f, Kaydir(av, -0.10f, 0.25f)));
            renk = Color.Lerp(renk, cBant, bant); h += 0.45f * bant; spec = Mathf.Lerp(spec, 0.06f, bant); duz = Mathf.Lerp(duz, 0.30f, bant);
            oluk = Mathf.Max(oluk, Mathf.Max(Cizgi(il, bantA, gi, 2.0f), Cizgi(il, bantB, gi, 2.0f) * (1f - Mathf.SmoothStep(0f, 1f, Kaydir(av, -0.10f, 0.25f)))));
            float man = Kirp((bantA - il) / gi + 0.5f);
            float nerv = Mathf.Sin(il / 0.011f * Mathf.PI * 2f);
            renk = Color.Lerp(renk, cManset * (1f + 0.06f * nerv), man); h = Mathf.Lerp(h, 0.25f * nerv, man); spec = Mathf.Lerp(spec, 0.03f, man); duz = Mathf.Lerp(duz, 0.20f, man);

            renk = Color.Lerp(renk, renk * 0.50f, oluk); h -= 1.0f * oluk; spec *= 1f - 0.5f * oluk;
            renk = Color.Lerp(renk, cDikis, dikis * (1f - oluk) * 0.85f); h += 0.20f * dikis;
            // derinin kırışık gölgesi hafifçe kalsın (organik değişim)
            float ton = Mathf.Clamp(1f + KirisikPayi * (Parlak(px[k]) - ort) / Mathf.Max(0.05f, ort), 0.85f, 1.12f);
            renk *= ton;
            renk.a = 1f;
            float c = kapsama[k];
            px[k] = Color32.Lerp(px[k], renk, c);
            yuk[k] = h * c;
            byte sb = (byte)Mathf.RoundToInt(Mathf.Clamp01(spec * c) * 255f);
            par[k] = new Color32(sb, sb, sb, (byte)Mathf.RoundToInt(Mathf.Clamp01(duz) * 255f));
            dolu[k] = c > 0.5f;
            boyanan++;
        }

        // normal: yükseklikten (UV piksel uzayı = teğet uzayı), komşu eldiven dışındaysa kendi değeri
        var nPx = new Color32[N];
        for (int k = 0; k < N; k++) nPx[k] = new Color32(128, 128, 255, 255);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int k = y * W + x;
                if (kapsama[k] <= 0f) continue;
                float hc = yuk[k];
                float hl = x > 0 && kapsama[k - 1] > 0f ? yuk[k - 1] : hc, hr = x < W - 1 && kapsama[k + 1] > 0f ? yuk[k + 1] : hc;
                float hd = y > 0 && kapsama[k - W] > 0f ? yuk[k - W] : hc, hu = y < H - 1 && kapsama[k + W] > 0f ? yuk[k + W] : hc;
                Vector3 n = new Vector3(-(hr - hl) * 0.5f * NormalGucu, -(hu - hd) * 0.5f * NormalGucu, 1f).normalized;
                nPx[k] = new Color32((byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 255);
            }
        // UV adalarının dışındaki boşluğa eldiven taşsın: yoksa uzaktan (mip) parmak kenarlarında deri çizgisi kalıyor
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
                    px[k] = px[kom]; nPx[k] = nPx[kom]; par[k] = par[kom];
                    yeni.Add(k);
                }
            foreach (int k in yeni) dolu[k] = true;
        }
        kopya.SetPixels32(px);
        kopya.Apply();
        File.WriteAllBytes(DokuYol, kopya.EncodeToPNG());
        var nt = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
        nt.SetPixels32(nPx); nt.Apply();
        File.WriteAllBytes(NormalYol, nt.EncodeToPNG());
        var pt = new Texture2D(W, H, TextureFormat.RGBA32, false, false);
        pt.SetPixels32(par); pt.Apply();
        File.WriteAllBytes(ParlakYol, pt.EncodeToPNG());
        Object.DestroyImmediate(kopya); Object.DestroyImmediate(nt); Object.DestroyImmediate(pt);
        Debug.Log($"EldivenKurulum: {boyanan} piksel boyandi ({W}x{H}), avuc yonu {string.Join(",", avucN.Keys)}, bilek ekseni {string.Join(",", onkol.Select(o => o.Key + " " + o.Value.ToString("F3")))}, teget {teget}");
    }

    static float Parlak(Color32 e) => (0.30f * e.r + 0.59f * e.g + 0.11f * e.b) / 255f;
}
