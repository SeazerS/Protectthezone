using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// 15.12 kullanıcı: "balta tutuşunda sol elin parmakları hiç belirgin değil, birleşik gibi duruyor". Sol yumruk sağ elin pompalı kavrayışından
// kopyaydı (BaltaKurulum.SolYumruk): içinde sap yokken parmaklar fazla kapanıyor, uçları avuçtan dışarı çıkıyor, parmaklar arasında hiç aralık yok.
// Burada mevcut pozdan küçük düzeltmelerle gerçek kapalı yumruk kurulur: parmak boğum kalınlıkları ve avuç yüzeyi derinin kendisinden ölçülür,
// uçlar avuca değer ama girmez, komşu parmaklar arasında ince aralık kalır, baş parmak parmakların içinden geçmez. Balta / gard yeri değişmez.
// Oyun > Balta > Sol yumruk: Resources/Balta.prefab'daki sol parmak kemiklerini yazar
public static class SolYumrukKurulum
{
    const string Hedef = "Assets/Resources/Balta.prefab";
    static readonly string[] Adlar = { "index", "middle", "ring", "pinky" };
    // parmak / parmak aralığı (m), uç ile avuç arası en çok (m), avuçtan pay (m)
    const float Aralik = 0.0012f, UcBosluk = 0.004f, AvucPay = 0.0005f;

    [MenuItem("Oyun/Balta/Sol yumruk")]
    public static void Kur()
    {
        var go = PrefabUtility.LoadPrefabContents(Hedef);
        string rapor = Duzelt(go);
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        PrefabUtility.UnloadPrefabContents(go);
        AssetDatabase.SaveAssets();
        Debug.Log("SolYumrukKurulum:\n" + rapor);
    }

    public static string SonRapor { get; private set; } = "";

    // 17.12 kullanıcı: "parmakların görünümü yanlış": yumruk eski pozdan yamanmaz, bind pozundan gerçek eklem açılarıyla kurulur (SolElPozu).
    // parmak uçları avuca değer, yüzük ve serçe yanındakine yaslanır, baş parmak işaretin orta boğumu üstünden sarılır; bir kez çalıştır
    public static SolElPozu.Poz AnatomikPoz() => new SolElPozu.Poz
    {
        bukme = new[] { new Vector3(70f, 86.0f, 40.8f), new Vector3(76f, 77.1f, 37.6f), new Vector3(82f, 67.1f, 33.5f), new Vector3(88f, 60.4f, 28.1f) },
        yan = new[] { 0f, 0f, -2f, -6f },
        burgu = new float[4],
        basKok = new Vector3(-7.5f, 10.3f, 5.0f), basYon = 79.3f, bas2 = 31.8f, bas3 = 43.0f
    };

    [MenuItem("Oyun/Balta/Sol yumruk anatomik")]
    public static void AnatomikKur()
    {
        var go = PrefabUtility.LoadPrefabContents(Hedef);
        var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.bones != null && r.bones.Any(b => b != null && b.name == "hand_l"));
        Transform el = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "hand_l");
        var e = smr != null && el != null ? SolElPozu.Hazirla(smr, el) : null;
        if (e == null) SonRapor = "anatomik yumruk kurulamadi: " + (smr == null || el == null ? "kol / hand_l yok" : "bind pozu okunamadi");
        else
        {
            SolElPozu.Uygula(e, AnatomikPoz());
            SolElPozu.DeriOlc(e, smr);
            SonRapor = "anatomik yumruk: " + SolElPozu.Olc(e);
            PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        }
        PrefabUtility.UnloadPrefabContents(go);
        AssetDatabase.SaveAssets();
        Debug.Log("SolYumrukKurulum " + SonRapor);
    }

    // gard eli: sıkı yumruk karanlıkta tek kütle gibiydi, parmaklar biraz açılır ve aralanır (serçeye doğru daha kapalı); bir kez çalıştır
    public const float GardMcp = 12f, GardPip = 22f, GardDip = 18f, GardYayilma = 5f;

    [MenuItem("Oyun/Balta/Sol gard eli")]
    public static void GardEliKur()
    {
        var go = PrefabUtility.LoadPrefabContents(Hedef);
        string rapor = GardEli(go, GardMcp, GardPip, GardDip, GardYayilma);
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        PrefabUtility.UnloadPrefabContents(go);
        AssetDatabase.SaveAssets();
        Debug.Log("SolYumrukKurulum gard eli: " + rapor);
    }

    // parmak hizası: işaret biraz önde, yüzük ve serçe avuca doğru kıvrık, parmaklar birbirine yaklaşır (gard elinin üstüne bir kez)
    public static readonly float[] HizaMcp = { 4f, 0f, -4f, -9f }, HizaPip = { 0f, -3f, -8f, -16f }, HizaDip = { -2f, -3f, -5f, -10f };
    public const float HizaYayilma = -9f;

    [MenuItem("Oyun/Balta/Sol gard eli hizala")]
    public static void GardEliHizalaKur()
    {
        var go = PrefabUtility.LoadPrefabContents(Hedef);
        string rapor = GardEliParmak(go, HizaMcp, HizaPip, HizaDip, HizaYayilma);
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        PrefabUtility.UnloadPrefabContents(go);
        AssetDatabase.SaveAssets();
        Debug.Log("SolYumrukKurulum gard eli hizala: " + rapor);
    }

    public static string GardEli(GameObject go, float mcp, float pip, float dip, float yay)
    {
        var k = Enumerable.Range(0, 4).Select(f => 1f - 0.1f * f).ToArray();
        return GardEliParmak(go, k.Select(x => mcp * x).ToArray(), k.Select(x => pip * x).ToArray(), k.Select(x => dip * x).ToArray(), yay);
    }

    // baş parmak parmakların önüne sarılınca parmak gibi görünüp karışıyordu: işaret parmağının yanına yatar, ucu orta boğumun yanında
    // (boy: işaretin orta boğumundan uç boğumuna, yan: işaretin ekseninden baş parmak tarafına, sirt: elin sırtına doğru; metre)
    public const float BasBoy = 0.5f, BasYan = 0.017f, BasSirt = 0.004f;

    [MenuItem("Oyun/Balta/Sol gard bas parmak")]
    public static void GardBasParmakKur()
    {
        var go = PrefabUtility.LoadPrefabContents(Hedef);
        Transform el = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "hand_l");
        string rapor = el != null ? BasParmakYan(el, BasBoy, BasYan, BasSirt) : "hand_l yok";
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        PrefabUtility.UnloadPrefabContents(go);
        AssetDatabase.SaveAssets();
        Debug.Log("SolYumrukKurulum bas parmak: " + rapor);
    }

    public static string BasParmakYan(Transform el, float boy, float yan, float sirt)
    {
        Transform Bul(string ad) => el.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
        var z = new[] { Bul("thumb_01_l"), Bul("thumb_02_l"), Bul("thumb_03_l"), Bul("thumb_03_l_end") };
        var p = Adlar.Select(a => new[] { Bul(a + "_01_l"), Bul(a + "_02_l"), Bul(a + "_03_l"), Bul(a + "_03_l_end") }).ToArray();
        if (z.Any(t => t == null) || p.Any(c => c.Any(t => t == null))) return SonRapor = "bas / parmak kemigi eksik";
        Vector3 K = (p[0][0].position + p[3][0].position) * 0.5f, F = (K - el.position).normalized, Lat = (p[3][0].position - p[0][0].position).normalized;
        Vector3 n = Vector3.Cross(F, Lat).normalized;
        if (p.Average(c => Vector3.Dot(c[3].position - K, n)) < 0f) n = -n;
        // ölçüler 8 cm'lik avuca göre: oyunda kollar ölçekli, prefabda değil; ikisinde aynı duruş çıksın
        float o = (K - el.position).magnitude / 0.08f;
        yan *= o; sirt *= o;
        float kalin = 0.0155f * o, pay = 0.001f * o;
        Vector3 hedef = Vector3.Lerp(p[0][1].position, p[0][2].position, boy) - Lat * yan - n * sirt;
        Quaternion[] ilk = { z[0].rotation, z[1].rotation, z[2].rotation };
        float Seg(Vector3 q, Vector3 a, Vector3 b) { Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude)); return (q - (a + ab * t)).magnitude; }
        void Uygula(float[] q)
        {
            for (int j = 0; j < 3; j++)
            {
                var v = new Vector3(q[3 * j], q[3 * j + 1], q[3 * j + 2]);
                z[j].rotation = (v.sqrMagnitude > 1e-12f ? Quaternion.AngleAxis(v.magnitude * Mathf.Rad2Deg, v.normalized) : Quaternion.identity) * ilk[j];
            }
        }
        float enAz = 0f;
        float Maliyet(float[] q, bool olc = false)
        {
            Uygula(q);
            float c = (z[3].position - hedef).sqrMagnitude / (0.003f * o * 0.003f * o), mn = 9f;
            // baş parmağın orta ve uç boğumu parmakların içinden geçmesin (kalınlıklar toplamı ~1.6 cm)
            for (int s = 2; s <= 6; s++)
            {
                Vector3 q0 = s < 4 ? Vector3.Lerp(z[1].position, z[2].position, (s - 2) / 2f) : Vector3.Lerp(z[2].position, z[3].position, (s - 4) / 2f);
                foreach (var cz in p)
                    for (int j = 0; j < 3; j++)
                    {
                        float d = Seg(q0, cz[j].position, cz[j + 1].position) - kalin;
                        mn = Mathf.Min(mn, d);
                        if (d < pay) c += ((pay - d) / pay) * ((pay - d) / pay);
                    }
            }
            for (int i = 0; i < q.Length; i++) c += 0.5f * q[i] * q[i];
            if (olc) enAz = mn;
            return c;
        }
        var en = new float[9];
        float enM = Maliyet(en, true), m0 = enAz, adim = 0.25f;
        float uc0 = (z[3].position - hedef).magnitude;
        while (adim > 0.002f)
        {
            bool iyi = false;
            for (int i = 0; i < 9; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    var q = (float[])en.Clone();
                    q[i] += s * adim;
                    float m = Maliyet(q);
                    if (m < enM) { enM = m; en = q; iyi = true; }
                }
            if (!iyi) adim *= 0.6f;
        }
        Maliyet(en, true);
        return SonRapor = $"bas parmak (avuc {(K - el.position).magnitude * 1000f:F0} mm): uc hedefe {uc0 * 1000f:F1} -> {(z[3].position - hedef).magnitude * 1000f:F1} mm, parmaklara en yakin {m0 * 1000f:F1} -> {enAz * 1000f:F1} mm, donus {string.Join("/", Enumerable.Range(0, 3).Select(j => (new Vector3(en[3 * j], en[3 * j + 1], en[3 * j + 2]).magnitude * Mathf.Rad2Deg).ToString("F0")))} derece";
    }

    // parmak başına açma (derece, + açar; işaretten serçeye) ve yayılma (işaret / serçe dışa)
    public static string GardEliParmak(GameObject go, float[] mcp, float[] pip, float[] dip, float yay)
    {
        Transform Bul(string ad) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
        Transform el = Bul("hand_l");
        var z = Adlar.Select(a => new[] { Bul(a + "_01_l"), Bul(a + "_02_l"), Bul(a + "_03_l"), Bul(a + "_03_l_end") }).ToArray();
        if (el == null || z.Any(p => p.Any(t => t == null))) return SonRapor = "sol parmak kemigi eksik";
        Vector3 K = (z[0][0].position + z[3][0].position) * 0.5f, F = (K - el.position).normalized, Lat = (z[3][0].position - z[0][0].position).normalized;
        Vector3 n = Vector3.Cross(F, Lat).normalized;
        if (z.Average(p => Vector3.Dot(p[3].position - K, n)) < 0f) n = -n;
        var ilk = z.Select(p => p.Take(3).Select(t => t.localRotation).ToArray()).ToArray();
        var eks = z.Select(p => p.Take(3).Select(t => Quaternion.Inverse(t.rotation) * Lat).ToArray()).ToArray();
        var abd = z.Select(p => Quaternion.Inverse(p[0].rotation) * n).ToArray();
        float ucOnce = z.Average(p => Vector3.Dot(p[3].position - K, n));
        // bükme yönü: +açı ucu avuca götürür
        float a0 = Vector3.Dot(z[1][3].position - K, -F);
        z[1][1].localRotation = ilk[1][1] * Quaternion.AngleAxis(5f, eks[1][1]);
        float isaret = Vector3.Dot(z[1][3].position - K, -F) >= a0 ? 1f : -1f;
        z[1][1].localRotation = ilk[1][1];
        for (int f = 0; f < z.Length; f++)
        {
            float y = yay * (f - 1.5f) / 1.5f;
            z[f][0].localRotation = ilk[f][0] * Quaternion.AngleAxis(y, abd[f]) * Quaternion.AngleAxis(-isaret * mcp[f], eks[f][0]);
            z[f][1].localRotation = ilk[f][1] * Quaternion.AngleAxis(-isaret * pip[f], eks[f][1]);
            z[f][2].localRotation = ilk[f][2] * Quaternion.AngleAxis(-isaret * dip[f], eks[f][2]);
        }
        float ucSonra = z.Average(p => Vector3.Dot(p[3].position - K, n));
        return SonRapor = $"gard eli: acma {string.Join(" ", Enumerable.Range(0, 4).Select(f => $"{mcp[f]:F1}/{pip[f]:F1}/{dip[f]:F1}"))}, yayilma {yay}; uc-avuc ort {ucOnce * 1000f:F1} -> {ucSonra * 1000f:F1} mm";
    }

    sealed class Zincir { public string ad; public Transform[] z; public float[] r; public Quaternion[] ilk; public Vector3[] eks; public Vector3 abd; }

    public static string Duzelt(GameObject go)
    {
        var sb = new StringBuilder();
        Transform Bul(string ad) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
        var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.bones != null && r.bones.Length > 10 && r.sharedMesh != null);
        Transform el = Bul("hand_l");
        if (smr == null || el == null) return SonRapor = "kol / hand_l yok";
        var parmak = Adlar.Select(a => new Zincir { ad = a, z = new[] { Bul(a + "_01_l"), Bul(a + "_02_l"), Bul(a + "_03_l"), Bul(a + "_03_l_end") } }).ToArray();
        var bas = new Zincir { ad = "thumb", z = new[] { Bul("thumb_01_l"), Bul("thumb_02_l"), Bul("thumb_03_l"), Bul("thumb_03_l_end") } };
        if (parmak.Any(p => p.z.Any(t => t == null)) || bas.z.Any(t => t == null)) return SonRapor = "sol parmak kemigi eksik";

        // avuç çerçevesi: K boğum hattı ortası, F bilekten boğumlara, Lat işaretten serçeye, n avuç yönü (yumrukta uçların olduğu taraf)
        Vector3 K = (parmak[0].z[0].position + parmak[3].z[0].position) * 0.5f;
        Vector3 F = (K - el.position).normalized;
        Vector3 Lat = (parmak[3].z[0].position - parmak[0].z[0].position).normalized;
        Vector3 n = Vector3.Cross(F, Lat).normalized;
        if (parmak.Average(p => Vector3.Dot(p.z[3].position - K, n)) < 0f) n = -n;
        float avucBoy = (K - el.position).magnitude;

        // deri: kemiklerin bu pozdaki köşe yerleri (BakeMesh; ölçekli / ölçeksiz hangisi kemiğe oturuyorsa)
        var kemikler = smr.bones; var bw = smr.sharedMesh.boneWeights;
        var bake = new Mesh();
        smr.BakeMesh(bake, true);
        var yerel = bake.vertices;
        Vector3[] Dunya(bool olcekli) => yerel.Select(v => olcekli ? smr.transform.TransformPoint(v) : smr.transform.position + smr.transform.rotation * v).ToArray();
        int elIdx = System.Array.IndexOf(kemikler, el);
        int[] baskin = bw.Select(b => b.weight0 >= b.weight1 && b.weight0 >= b.weight2 && b.weight0 >= b.weight3 ? b.boneIndex0 : b.weight1 >= b.weight2 && b.weight1 >= b.weight3 ? b.boneIndex1 : b.weight2 >= b.weight3 ? b.boneIndex2 : b.boneIndex3).ToArray();
        float Uyum(Vector3[] w) { var d = Enumerable.Range(0, w.Length).Where(i => baskin[i] == elIdx).Select(i => (w[i] - el.position).magnitude).OrderBy(x => x).ToList(); return d.Count > 0 ? d[d.Count / 2] : 9f; }
        var wA = Dunya(true); var wB = Dunya(false);
        var dunya = Uyum(wA) <= Uyum(wB) ? wA : wB;
        Object.DestroyImmediate(bake);

        float Seg(Vector3 p, Vector3 a, Vector3 b) { Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude)); return (p - (a + ab * t)).magnitude; }
        float Medyan(IEnumerable<float> x) { var l = x.OrderBy(v => v).ToList(); return l.Count > 0 ? l[l.Count / 2] : 0.008f; }
        foreach (var c in parmak.Append(bas))
        {
            c.r = new float[3];
            for (int j = 0; j < 3; j++)
            {
                int bi = System.Array.IndexOf(kemikler, c.z[j]);
                Vector3 a = c.z[j].position, b = c.z[j + 1].position;
                // ortanca şişkin çıkıyordu (boğum / perde derisi de kemiğe bağlı, 12 mm): alt %35 parmağın kendi kalınlığı
                var dl = Enumerable.Range(0, dunya.Length).Where(i => baskin[i] == bi).Select(i => Seg(dunya[i], a, b)).OrderBy(v => v).ToList();
                c.r[j] = Mathf.Clamp(dl.Count > 0 ? dl[(int)(dl.Count * 0.35f)] : 0.008f, 0.004f, 0.010f);
            }
        }
        var avucK = Enumerable.Range(0, dunya.Length).Where(i => baskin[i] == elIdx).Select(i => dunya[i]).ToList();
        float avucYuzey = avucK.Select(v => Vector3.Dot(v - K, n)).OrderBy(x => x).ElementAt((int)(avucK.Count * 0.92f));
        float latA = avucK.Min(v => Vector3.Dot(v - K, Lat)), latB = avucK.Max(v => Vector3.Dot(v - K, Lat));

        // derinin avuca gömülen parmak köşeleri (sayım): avuç alanında (boğumdan bileğe), avuç yüzeyinin 1 mm içinde
        var parmakIdx = new HashSet<int>(parmak.SelectMany(c => c.z.Take(3)).Select(t => System.Array.IndexOf(kemikler, t)));
        var basIdx = new HashSet<int>(bas.z.Take(3).Select(t => System.Array.IndexOf(kemikler, t)));
        int Gomulen(Vector3[] w) => Enumerable.Range(0, w.Length).Count(i =>
        {
            if (!parmakIdx.Contains(baskin[i])) return false;
            Vector3 d = w[i] - K; float al = Vector3.Dot(d, -F), lt = Vector3.Dot(d, Lat), h = Vector3.Dot(d, n);
            return al > 0.15f * avucBoy && al < avucBoy && lt > latA && lt < latB && h < avucYuzey - 0.001f;
        });
        int gomOnce = Gomulen(dunya);

        // dönüş eksenleri (kemiğin kendi uzayında): bükme avuç yanal ekseni, açma (MCP) avuç normali
        foreach (var c in parmak.Append(bas))
        {
            c.ilk = c.z.Take(3).Select(t => t.localRotation).ToArray();
            c.eks = c.z.Take(3).Select(t => Quaternion.Inverse(t.rotation) * Lat).ToArray();
            c.abd = Quaternion.Inverse(c.z[0].rotation) * n;
        }
        // bükme yönü: +açı ucu avuca doğru götürsün
        var orta = parmak[1];
        float alOnce = Vector3.Dot(orta.z[3].position - K, -F);
        orta.z[1].localRotation = orta.ilk[1] * Quaternion.AngleAxis(5f, orta.eks[1]);
        float alSonra = Vector3.Dot(orta.z[3].position - K, -F);
        orta.z[1].localRotation = orta.ilk[1];
        // yumrukta orta boğum büküldükçe uç bileğe doğru gider (al artar)
        float isaret = alSonra >= alOnce ? 1f : -1f;

        // değişkenler: parmak başına 3 bükme + 1 açma (derece); baş parmak 3 eklem x 3 dönüş vektörü (radyan)
        int NP = parmak.Length * 4, NB = 9;
        var x = new float[NP + NB];
        void Uygula(float[] q)
        {
            for (int f = 0; f < parmak.Length; f++)
            {
                var c = parmak[f];
                c.z[0].localRotation = c.ilk[0] * Quaternion.AngleAxis(q[f * 4 + 3], c.abd) * Quaternion.AngleAxis(isaret * q[f * 4], c.eks[0]);
                c.z[1].localRotation = c.ilk[1] * Quaternion.AngleAxis(isaret * q[f * 4 + 1], c.eks[1]);
                c.z[2].localRotation = c.ilk[2] * Quaternion.AngleAxis(isaret * q[f * 4 + 2], c.eks[2]);
            }
            for (int j = 0; j < 3; j++)
            {
                var v = new Vector3(q[NP + 3 * j], q[NP + 3 * j + 1], q[NP + 3 * j + 2]);
                bas.z[j].localRotation = bas.ilk[j] * (v.sqrMagnitude > 1e-12f ? Quaternion.AngleAxis(v.magnitude * Mathf.Rad2Deg, v.normalized) : Quaternion.identity);
            }
        }
        float SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
        {
            float best = float.MaxValue;
            for (int i = 0; i <= 6; i++)
            {
                Vector3 a = Vector3.Lerp(p1, q1, i / 6f);
                best = Mathf.Min(best, Seg(a, p2, q2));
                Vector3 b = Vector3.Lerp(p2, q2, i / 6f);
                best = Mathf.Min(best, Seg(b, p1, q1));
            }
            return best;
        }
        float enAzAralik = 0f, enCokGomme = 0f, ucOrt = 0f;
        float Maliyet(float[] q, bool olc = false)
        {
            Uygula(q);
            float c = 0f, minAr = float.MaxValue, maxGom = 0f, ucT = 0f;
            foreach (var p in parmak)
            {
                // orta ve uç boğum + uç: avuca girmesin
                for (int j = 1; j < 3; j++)
                    for (int s = 0; s <= 2; s++)
                    {
                        Vector3 pt = Vector3.Lerp(p.z[j].position, p.z[j + 1].position, s / 2f) - K;
                        float al = Vector3.Dot(pt, -F), lt = Vector3.Dot(pt, Lat), h = Vector3.Dot(pt, n);
                        if (al < 0.1f * avucBoy || al > 1.05f * avucBoy || lt < latA - 0.005f || lt > latB + 0.005f) continue;
                        float gir = avucYuzey + p.r[j] + AvucPay - h;
                        if (gir > 0f) { c += (gir / 0.001f) * (gir / 0.001f); maxGom = Mathf.Max(maxGom, gir); }
                    }
                // uç avuca yakın dursun (yumruk kapalı), boğum hattından bileğe doğru makul yerde
                Vector3 u = p.z[3].position - K;
                float ucH = Vector3.Dot(u, n) - (avucYuzey + p.r[2]), ucAl = Vector3.Dot(u, -F);
                ucT += ucH;
                // yumruk kapalı kalsın: uç avuç yüzeyine değsin (ilk denemede parmaklar pençe gibi açılmıştı)
                if (ucH > UcBosluk) c += ((ucH - UcBosluk) / 0.0015f) * ((ucH - UcBosluk) / 0.0015f);
                if (ucAl < 0.12f * avucBoy) c += ((0.12f * avucBoy - ucAl) / 0.003f) * ((0.12f * avucBoy - ucAl) / 0.003f);
                if (ucAl > 0.55f * avucBoy) c += ((ucAl - 0.55f * avucBoy) / 0.003f) * ((ucAl - 0.55f * avucBoy) / 0.003f);
            }
            // komşu parmaklar arasında aralık (kalınlık iki boğum arasının %47'sini geçmez: düz parmaklar yan yana sığsın)
            for (int f = 0; f + 1 < parmak.Length; f++)
                for (int a = 0; a < 3; a++)
                    for (int b = 0; b < 3; b++)
                    {
                        var A = parmak[f]; var B = parmak[f + 1];
                        float sinir = 0.47f * (A.z[0].position - B.z[0].position).magnitude;
                        float d = SegSeg(A.z[a].position, A.z[a + 1].position, B.z[b].position, B.z[b + 1].position) - Mathf.Min(A.r[a], sinir) - Mathf.Min(B.r[b], sinir);
                        minAr = Mathf.Min(minAr, d);
                        if (d < Aralik) c += ((Aralik - d) / 0.001f) * ((Aralik - d) / 0.001f);
                    }
            // baş parmak parmakların içinden geçmesin
            foreach (var p in parmak)
                for (int a = 0; a < 3; a++)
                    for (int b = 1; b < 3; b++)
                    {
                        float d = SegSeg(p.z[a].position, p.z[a + 1].position, bas.z[b].position, bas.z[b + 1].position) - p.r[a] - bas.r[b];
                        if (d < 0.0008f) c += ((0.0008f - d) / 0.001f) * ((0.0008f - d) / 0.001f);
                    }
            // küçük değişiklik: poz tanınır kalsın; açma az
            for (int f = 0; f < parmak.Length; f++)
            {
                for (int j = 0; j < 3; j++)
                {
                    float d = q[f * 4 + j];
                    c += 0.002f * d * d;
                    if (Mathf.Abs(d) > 40f) c += 100f * (Mathf.Abs(d) - 40f) * (Mathf.Abs(d) - 40f);
                }
                float ab = q[f * 4 + 3];
                c += 0.02f * ab * ab;
                if (Mathf.Abs(ab) > 8f) c += 100f * (Mathf.Abs(ab) - 8f) * (Mathf.Abs(ab) - 8f);
            }
            for (int i = NP; i < q.Length; i++) c += 2f * q[i] * q[i];
            if (olc) { enAzAralik = minAr; enCokGomme = maxGom; ucOrt = ucT / parmak.Length; }
            return c;
        }

        float m0 = Maliyet(x, true);
        sb.AppendLine($"once: maliyet {m0:F1}, en az parmak araligi {enAzAralik * 1000f:F1} mm, en cok avuca gomme {enCokGomme * 1000f:F1} mm, uc-avuc ort {ucOrt * 1000f:F1} mm, deri gomulen kose {gomOnce}");
        sb.AppendLine($"olcu: avuc boyu {avucBoy * 1000f:F0} mm, avuc yuzeyi {avucYuzey * 1000f:F1} mm, yaricap {string.Join(" ", parmak.Select(p => p.ad + " " + string.Join("/", p.r.Select(r => (r * 1000f).ToString("F1")))))} bas {string.Join("/", bas.r.Select(r => (r * 1000f).ToString("F1")))}, bukme isareti {isaret}");
        var en = (float[])x.Clone();
        float enM = m0;
        float[] adimlar = { 8f, 4f, 2f, 1f, 0.5f, 0.25f };
        foreach (float adimD in adimlar)
        {
            for (int tur = 0; tur < 60; tur++)
            {
                bool iyi = false;
                for (int i = 0; i < en.Length; i++)
                {
                    float ad = i < NP ? adimD : adimD * Mathf.Deg2Rad;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var q = (float[])en.Clone();
                        q[i] += s * ad;
                        float m = Maliyet(q);
                        if (m < enM) { enM = m; en = q; iyi = true; }
                    }
                }
                if (!iyi) break;
            }
        }
        float m1 = Maliyet(en, true);
        // son durum deride
        var bake2 = new Mesh();
        smr.BakeMesh(bake2, true);
        var y2 = bake2.vertices;
        var d2 = ReferenceEquals(dunya, wA) ? y2.Select(v => smr.transform.TransformPoint(v)).ToArray() : y2.Select(v => smr.transform.position + smr.transform.rotation * v).ToArray();
        Object.DestroyImmediate(bake2);
        int gomSonra = Gomulen(d2);
        sb.AppendLine($"sonra: maliyet {m1:F1}, en az parmak araligi {enAzAralik * 1000f:F1} mm, en cok avuca gomme {enCokGomme * 1000f:F1} mm, uc-avuc ort {ucOrt * 1000f:F1} mm, deri gomulen kose {gomSonra}");
        sb.AppendLine("acilar (bukme MCP/PIP/DIP, acma): " + string.Join("; ", parmak.Select((p, f) => $"{p.ad} {en[f * 4]:F1}/{en[f * 4 + 1]:F1}/{en[f * 4 + 2]:F1}, {en[f * 4 + 3]:F1}")) +
                      $"; bas {string.Join("/", Enumerable.Range(0, 3).Select(j => (new Vector3(en[NP + 3 * j], en[NP + 3 * j + 1], en[NP + 3 * j + 2]).magnitude * Mathf.Rad2Deg).ToString("F1")))} derece");
        return SonRapor = sb.ToString();
    }
}
